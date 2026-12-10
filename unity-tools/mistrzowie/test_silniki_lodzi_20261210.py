"""MIASTO MISTRZÓW - every marina motorboat its own engine (owner 9.12.2026 21:31: "I daje im takie zajebiste dźwięki, nie? Pod
te konie. Każda inne"). Reads files only; never starts Unity, a build or a workflow."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
AUDIO = ROOT / "unity-city/Assets/Source/Mistrzowie/Audio/Motorowki"
NARZ = (ROOT / "unity-tools/mistrzowie/motorowki/silniki_lodzi.py").read_text(encoding="utf-8")
VES = (ROOT / "unity-city/Assets/Claude/BraxVessel.cs").read_text(encoding="utf-8")
HARB = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsHarbour.cs").read_text(encoding="utf-8")
KARTY = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsMotorowkiKarty.cs").read_text(encoding="utf-8")


class Silniki(unittest.TestCase):
    def test_kazda_inna_pod_konie(self):
        blok = NARZ[NARZ.index("LODZIE = ["):NARZ.index("]\nNAZWY")]
        lodzie = re.findall(r"dict\(cyl=(\d+), cross=(\w+), pipe=(\d+), mokry=([\d.]+), swist=([\d.]+), drive=([\d.]+), rpm=\((\d+), (\d+), (\d+)\)\)", blok)
        self.assertEqual(len(lodzie), 10)
        self.assertEqual(len(set(lodzie)), 10)                                                     # every one different
        karty = re.findall(r'\("([^"]+)", (\d), (\d+), (\d+), ([\d.]+)f\)', KARTY)
        moc = [int(s) * int(km) for _, s, km, _, _ in karty]
        top = [int(l[8]) for l in lodzie]
        # the strongest boats rev the highest (the catamaran's V12s), the weakest classic the lowest
        self.assertEqual(top.index(max(top)), moc.index(max(moc)))
        self.assertEqual(top.index(min(top)), moc.index(min(moc)))

    def test_petle_i_lodzie(self):
        for i in range(1, 11):
            for p in ("bieg", "sredni", "pelny"):
                f = AUDIO / ("lodz_%02d_%s.ogg" % (i, p))
                self.assertEqual(f.read_bytes()[:4], b"OggS", f)
        self.assertIn("public AudioClip silnikBieg, silnikSredni, silnikPelny;", VES)
        self.assertIn("if (silnikBieg && silnikSredni && silnikPelny) { DzwiekWlasny(plynie); return; }", VES)
        self.assertIn("BraxChampionsSilnikiLodzi.Ustaw(v,i);", HARB)
        self.assertEqual(HARB.count("Karta(vessel,bay);"), 2)                                      # the Riva's and the new boats'
        self.assertTrue((ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsSilnikiLodzi.cs.meta").exists())


if __name__ == "__main__":
    unittest.main()
