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
        for actor, line, reply in pairs:
            expected.extend([(profile(int(actor)), line), (profile(int(actor) ^ 1), reply)])
        service = strings("ObslugaStolu")
        self.assertEqual(len(service), 12)
        expected.extend((CHEF if i % 2 == 0 else profile(0), text) for i, text in enumerate(service))
        self.assertEqual(len(strings("Wyroznieni")), 10)
        self.assertEqual(len(strings("ReakcjeWieczorne")), 10)
        expected.extend((COACH, t) for t in strings("MowaWieczorna") + strings("Wyroznieni"))
        expected.extend((profile(i), t) for i, t in enumerate(strings("ReakcjeWieczorne")))
        actual, hashes, guids = [], set(), set()
        for bank in sorted({name for name, _ in expected}):
            folder = CAMP / "Glosy" / bank
            index = folder / "spis.json"
            data = json.loads(index.read_text(encoding="utf8"))
            self.assertEqual(data["kto"], bank)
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
        self.assertCountEqual(actual, expected)
        self.assertEqual(len(actual), len(hashes))
        self.assertEqual(len(actual), len(guids))
        self.assertEqual(len(actual), 178)

    def test_editor_includes_the_separate_banks(self):
        build = (ASSETS / "Editor/Oboz/BraxObozGlosyBudowa.cs").read_text()
        self.assertIn('foreach (var id in BraxLigaTabela.Id) yield return "STOL_"+id;', build)
        self.assertIn("yield return BraxObozRozmowy.GlosKucharki;", build)
        self.assertIn("yield return BraxObozRozmowy.GlosOgniska;", build)
        self.assertIn("foreach (var kto in Banki())", build)
        self.assertIn("if (grajace && grajace.isPlaying) return;", CODE)


if __name__ == "__main__":
    unittest.main()
