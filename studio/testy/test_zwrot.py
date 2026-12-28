"""Testy wymiany WAV. Dane powstają w katalogach tymczasowych, bez połączenia z Sound."""
import shutil
import tempfile
import unittest
import wave
import zipfile
from pathlib import Path

import glosy
import scena
import studio
import zwrot


class Zwrot(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.base = Path(tmp.name).resolve()
        self.writer = self.base / "Autor Ł"
        self.rec = self.base / "Studio z danymi"
        self.back = self.rec / "Dla_Claude.zip"
        for path in (self.writer, self.rec):
            path.mkdir()
            shutil.copyfile(studio.ROOT / "postacie.csv", path / "postacie.csv")
            studio.init(path)
        self.lines = [("Brax", 'Test „żółć”, pierwszy.', "żółć.wav"),
                      ("Nyxa", "Drugi test.", "test.wav")]
        self.events = [("teksty", "Brax", "żółć.wav", 0, 0),
                       ("teksty", "Nyxa", "test.wav", 50, -3)]
        self.write()
        studio.export(self.writer)
        (self.rec / "glosy.csv").write_bytes(studio.csv_data(
            ["postać", "voice_id", "opis głosu"],
            [(r, "voice_test_" + r, "lokalny test") for r in ("Brax", "Nyxa")]))
        (self.rec / "interpretacja.json").write_text("{}", encoding="utf8")
        studio.import_set(self.rec, self.writer / "Do_Sound.zip", True)
        # Tylko sygnał testowy do kontroli montażu, żadnych głosów.
        dummy = self.base / "test.wav"
        with wave.open(str(dummy), "wb") as w:
            w.setparams((1, 2, 48000, 0, "NONE", "not compressed"))
            w.writeframes(b"\x00\x10\x00\xf0" * 4800)
        for j in glosy.jobs("teksty", self.rec):
            glosy.prepare(j)
            glosy.save(j, dummy, heard=True)

    def write(self):
        (self.writer / "teksty.csv").write_bytes(studio.csv_data(studio.DIALOG, self.lines))
        (self.writer / "scena.csv").write_bytes(studio.csv_data(studio.EVENT, self.events))

    def test_complete_roundtrip(self):
        zwrot.send(self.rec)
        with zipfile.ZipFile(self.back) as z:
            self.assertEqual(set(z.namelist()), {"Nagrania/żółć.wav", "Nagrania/test.wav", "odbior.json"})
            info = z.read("odbior.json").decode()
            self.assertNotIn("voice_", info)
            self.assertNotIn(self.lines[0][1], info)
            self.assertNotIn("job", info)
        zwrot.receive(self.writer, self.back)
        self.assertFalse((self.writer / "glosy.csv").exists())
        self.assertEqual(scena.render(self.rec), scena.render(self.writer))
        for f in ["rozmowa.wav", "os_czasu.json"]:
            self.assertEqual((self.rec / "Scena" / f).read_bytes(), (self.writer / "Scena" / f).read_bytes())
        zwrot.receive(self.writer, self.back)
        self.assertEqual(list(self.writer.glob("Poprzednie-*")), [])

    def test_retime_without_synthesis(self):
        zwrot.send(self.rec)
        self.lines.reverse()
        self.events[1] = ("teksty", "Nyxa", "test.wav", 123, -2)
        self.write()
        zwrot.receive(self.writer, self.back)
        result = scena.render(self.writer)
        self.assertEqual(result["events"][1]["startSample"], 123 * 48)
        self.assertEqual(result["events"][1]["gainDb"], -2)
        self.assertEqual(result["durationSamples"], 123 * 48 + 9600)

    def test_wrong_text(self):
        zwrot.send(self.rec)
        self.lines[0] = ("Brax", "Zmiana.", "żółć.wav")
        self.write()
        with self.assertRaises(ValueError):
            zwrot.receive(self.writer, self.back)
        self.assertFalse((self.writer / "Odbior").exists())

    def test_other_actor(self):
        zwrot.send(self.rec)
        self.lines[0] = ("Nyxa", self.lines[0][1], "żółć.wav")
        self.events.clear()
        self.write()
        with self.assertRaises(ValueError):
            zwrot.receive(self.writer, self.back)

    def test_changed_after_receive(self):
        zwrot.send(self.rec)
        zwrot.receive(self.writer, self.back)
        self.lines[1] = ("Nyxa", "Zmienione.", "test.wav")
        self.write()
        with self.assertRaises(ValueError):
            scena.render(self.writer)

    def test_changed_recording(self):
        zwrot.send(self.rec)
        zwrot.receive(self.writer, self.back)
        f = self.writer / "Odbior" / "Nagrania" / "test.wav"
        f.write_bytes(b"zmiana")
        with self.assertRaises(ValueError):
            scena.render(self.writer)
        with self.assertRaises(ValueError):
            zwrot.receive(self.writer, self.back)
        zwrot.receive(self.writer, self.back, True)
        self.assertEqual(len(scena.render(self.writer)["events"]), 2)
        self.assertEqual(next(self.writer.glob("Poprzednie-*/Odbior/Nagrania/test.wav")).read_bytes(), b"zmiana")

    def test_reject_extra_file_and_keep_existing(self):
        zwrot.send(self.rec)
        zwrot.receive(self.writer, self.back)
        with zipfile.ZipFile(self.back, "a") as z:
            z.writestr("../extra.txt", b"x")
        with self.assertRaises(ValueError):
            zwrot.receive(self.writer, self.back, True)
        self.assertFalse((self.writer / "extra.txt").exists())
        self.assertEqual(len(scena.render(self.writer)["events"]), 2)

    def test_invalid_file_inside_archive(self):
        zwrot.send(self.rec)
        damaged = self.base / "bledny.zip"
        with zipfile.ZipFile(self.back) as src, zipfile.ZipFile(damaged, "w") as dst:
            for name in src.namelist():
                data = src.read(name)
                if name.endswith("test.wav"):
                    data = data[:-20]
                dst.writestr(name, data)
        with self.assertRaises(ValueError):
            zwrot.receive(self.writer, damaged)
        self.assertFalse((self.writer / "Odbior").exists())

    def test_unfinished(self):
        glosy.jobs("teksty", self.rec)[0].receipt.unlink()
        with self.assertRaises(ValueError):
            zwrot.send(self.rec)
        self.assertFalse(self.back.exists())

    def test_no_overwrite_or_private_import(self):
        zwrot.send(self.rec)
        with self.assertRaises(ValueError):
            zwrot.send(self.rec)
        with self.assertRaises(ValueError):
            zwrot.receive(self.rec, self.back, True)
        self.assertFalse((self.rec / "Odbior").exists())

    def test_no_timeline_needed_for_return(self):
        self.events.clear()
        self.write()
        zwrot.send(self.rec)
        zwrot.receive(self.writer, self.back)
        self.assertTrue((self.writer / "Odbior/Nagrania/test.wav").exists())
        with self.assertRaises(ValueError):
            scena.render(self.writer)

    def test_no_demo_pack(self):
        (self.rec / "teksty.csv").write_bytes(studio.csv_data(studio.DIALOG, []))
        (self.rec / "scena.csv").write_bytes(studio.csv_data(studio.EVENT, []))
        with self.assertRaises(ValueError):
            zwrot.send(self.rec)
        self.assertFalse(self.back.exists())


if __name__ == "__main__":
    unittest.main()
