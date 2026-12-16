"""Asset contract for the two automatic scenes, independent of Unity playback."""
import hashlib
import json
from pathlib import Path
import re
import struct
import unittest

ASSETS = Path(__file__).resolve().parents[3] / "unity-city/Assets"
CAMP = ASSETS / "Oboz"
CODE = (CAMP / "BraxObozRozmowy.cs").read_text(encoding="utf8")
ROSTER = (CAMP / "BraxLigaTabela.cs").read_text(encoding="utf8")
IDS = re.findall(r'"([A-Z]+)"', re.search(r'Id=\{([^}]+)\}', ROSTER)[1])
CHEF = "STOL_KUCHARKA"
COACH = "OGNISKO_TRENER"
SOURCES = {"STOL_BULDOG": "STOL_BEAR", "STOL_GORYL": "STOL_DEMON"}
UNUSED = {
    (COACH, "Miś."), (COACH, "Azrak."),
    ("STOL_BULDOG", "Ile jeszcze do przerwy?"), ("STOL_NINA", "To jest przerwa, Misiu."),
}
PRAISE = {
    "WZOROWO. TAK SIĘ TRENUJE.": "05f2cca8c055c8047ad62f41bb924ca38ad5c82e342ff30f57db79d6800d0743",
    "WIDZĘ POSTĘP. JESTEM ZADOWOLONY.": "4f36069cca49cdb61c017303d5682524f1a3ca700ccb4c6652fbcfea3f43475b",
}


def strings(name):
    body = re.search(r'\b' + name + r'\s*=\s*\{(.*?)\};', CODE, re.S)[1]
    return re.findall(r'"([^"]+)"', body)


def profile(index):
    return "STOL_" + IDS[index]


class DailyVoices(unittest.TestCase):
    def test_all_scripts_resolve_to_real_individual_voices(self):
        self.assertEqual(len(IDS), 10)
        expected = []
        table = re.search(r'\bDialogiStolu\s*=\s*\{(.*?)\};', CODE, re.S)[1]
        pairs = re.findall(r'\((\d+),"([^"]+)","([^"]+)"\)', table)
        self.assertEqual(len(pairs), 7 * 3 * 3)
        self.assertEqual(len(set(pairs)), len(pairs))
        for actor, line, reply in pairs:
            expected.extend([(profile(int(actor)), line), (profile(int(actor) ^ 1), reply)])
        service = strings("ObslugaStolu")
        self.assertEqual(len(service), 12)
        expected.extend((CHEF if i % 2 == 0 else profile(0), text) for i, text in enumerate(service))
        self.assertEqual([t[:-1].upper() for t in strings("Wyroznieni")], IDS)
        self.assertEqual(len(strings("ReakcjeWieczorne")), 10)
        expected.extend((COACH, t) for t in strings("MowaWieczorna") + strings("Wyroznieni")
                        if t not in ("Buldog.", "Goryl."))
        expected.extend((profile(i), t) for i, t in enumerate(strings("ReakcjeWieczorne")))
        actual, hashes, guids = [], set(), set()
        for bank in sorted({name for name, _ in expected}):
            folder = CAMP / "Glosy" / SOURCES.get(bank, bank)
            index = folder / "spis.json"
            data = json.loads(index.read_text(encoding="utf8"))
            self.assertEqual(data["kto"], folder.name)
            self.assertTrue(Path(str(folder) + ".meta").is_file())
            self.assertTrue(Path(str(index) + ".meta").is_file())
            for entry in data["pozycje"]:
                key = (bank, entry["tekst"])
                actual.append(key)
                path = CAMP / "Glosy" / entry["plik"]
                self.assertEqual(path.parent, folder)
                raw = path.read_bytes()
                self.assertTrue(raw.startswith(b"OggS"), key)
                ident = raw.index(b"\x01vorbis")
                self.assertEqual(raw[ident+11], 1, key)
                rate = struct.unpack_from("<I", raw, ident+12)[0]
                self.assertEqual(rate, 24000, key)
                duration = struct.unpack_from("<q", raw, raw.rindex(b"OggS")+6)[0]/rate
                self.assertGreater(duration, .20, key)
                self.assertLess(duration, 7, key)
                hashes.add(hashlib.sha256(raw).hexdigest())
                meta = Path(str(path) + ".meta").read_text()
                self.assertIn("forceToMono: 1", meta)
                self.assertIn("preloadAudioData: 1", meta)
                self.assertIn("loadInBackground: 0", meta)
                guids.add(re.search(r"guid: ([0-9a-f]{32})", meta)[1])
        # Preserve the original files; the editor must bind only current lines.
        # Two neutral lines are used twice, in different exchanges.
        self.assertEqual(set(actual) - set(expected), UNUSED)
        self.assertEqual(set(expected) - set(actual), set())
        self.assertEqual(len(expected), 176)
        self.assertEqual(len(set(expected)), 174)
        self.assertEqual(len(actual), len(set(actual)))
        self.assertEqual(len(actual), len(hashes))
        self.assertEqual(len(actual), len(guids))
        self.assertEqual(len(actual), 178)

    def test_current_speakers_have_correct_recorded_lines(self):
        self.assertEqual((IDS[4], IDS[9]), ("BULDOG", "GORYL"))
        self.assertNotRegex(CODE, r"(?i)\b(miś|misiu|azrak|bear|demon)\b")
        folder = CAMP / "Glosy"
        index = json.loads((folder / "TRENER/spis.json").read_text(encoding="utf8"))
        paths = {entry["tekst"]: folder / entry["plik"] for entry in index["pozycje"]}
        for line, sha in PRAISE.items():
            self.assertIn('"' + line + '"', CODE)
            self.assertEqual(hashlib.sha256(paths[line].read_bytes()).hexdigest(), sha)
        self.assertIn('Dodaj(-1,kto,"TRENER",pochwala,karta);', CODE)
        self.assertIn('!BraxObozGlosy.MaNagranie(GlosOgniska,Wyroznieni[kto])', CODE)

    def test_editor_includes_the_separate_banks(self):
        build = (ASSETS / "Editor/Oboz/BraxObozGlosyBudowa.cs").read_text()
        self.assertIn('foreach (var id in BraxLigaTabela.Id) yield return "STOL_"+id;', build)
        self.assertIn("yield return BraxObozRozmowy.GlosKucharki;", build)
        self.assertIn("yield return BraxObozRozmowy.GlosOgniska;", build)
        self.assertIn("foreach (var kto in Banki())", build)
        for bank, source in SOURCES.items():
            self.assertIn(f'if (profil == "{bank}") return "{source}";', build)
        self.assertIn("if (!WScenariuszu(kto, p.tekst)) continue;", build)
        self.assertIn("BraxObozRozmowy.Wyroznieni.Contains(tekst)", build)
        self.assertIn("BraxObozRozmowy.ProfilStolu(d.kto ^ 1)", build)
        self.assertIn("new BraxObozGlosy.Postac { kto = kto,", build)
        self.assertIn("if (grajace && grajace.isPlaying) return;", CODE)


if __name__ == "__main__":
    unittest.main()
