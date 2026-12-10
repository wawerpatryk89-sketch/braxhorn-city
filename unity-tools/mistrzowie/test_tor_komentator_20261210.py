"""MIASTO MISTRZÓW - the quad track's speakers and commentator (10.12.2026 04:53: "możesz jakieś głośniki dać też na kładach, żeby
jakiś komentator był"; 05:07 "daj tą 2"). Reads files only; never starts Unity or a build."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
ED = (A / "Editor/Mistrzowie/BraxChampionsKomentatorToru.cs").read_text(encoding="utf-8")
RT = (A / "Mistrzowie/BraxKomentatorToru.cs").read_text(encoding="utf-8")
TOR = (A / "Editor/Mistrzowie/BraxChampionsTorKladow.cs").read_text(encoding="utf-8")
NARZ = (ROOT / "unity-tools/mistrzowie/komentator/komentator_01.py").read_text(encoding="utf-8")
KLIPY = A / "Source/Mistrzowie/Audio/Komentator"


class Nagrania(unittest.TestCase):
    def test_glos_dwojka_i_klipy(self):
        self.assertIn("pl_PL-mc_speech-medium", NARZ)                                   # the owner's voice 2
        zd = set(re.findall(r'^    "(\w+)": \[', NARZ, re.M))
        self.assertGreaterEqual(len(zd), 19)
        for z in zd:
            self.assertTrue(list(KLIPY.glob(z + "_*.ogg")), z)
        for f in KLIPY.glob("*.ogg"):
            self.assertEqual(f.read_bytes()[:4], b"OggS", f.name)
            self.assertTrue((KLIPY / (f.name + ".meta")).exists(), f.name)
        self.assertIn('NAJDLUZEJ = {"wyscig_odliczanie": 3.4}', NARZ)                    # inside the race's 3.6 s countdown


class Tor(unittest.TestCase):
    def test_glosniki_i_komentator(self):
        self.assertIn("try { BraxChampionsKomentatorToru.Zbuduj(g, czas, y, gx0, gx1, gz, my, mz, half, MetaX); }", TOR)
        self.assertEqual(len(re.findall(r'Glosnik\(root, "(?:pulse_1200|thunder_xl)"', ED)), 3)   # roof, gantry, masts
        self.assertIn("a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear;", ED)
        self.assertIn("kom.zdarzenia = zd.ToArray();", ED)

    def test_komentator_za_gra(self):
        for zd in ("powitanie", "start", "okrazenie", "rekord", "top10", "podprad", "powrot", "doping", "zapowiedz", "wyscig_odliczanie",
                   "wyscig_start", "wyscig_prowadzi", "wyscig_goni", "wyscig_okrazenie", "wyscig_ostatnie", "wyscig_wygrana",
                   "wyscig_podium", "wyscig_przegrana", "wyscig_przerwany"):
            self.assertIn('"' + zd + '"', RT, zd)
        self.assertIn("if (mowi && prio <= priorytet) return;", RT)                     # an important line cuts a cheer
        self.assertIn("powietrze.volume = (jedzie || wyscigTrwa) ? glosnoscPowietrza : 0f;", RT)
        czas = (A / "Mistrzowie/BraxChampionsTorCzas.cs").read_text(encoding="utf-8")
        wys = (A / "Mistrzowie/BraxChampionsWyscig.cs").read_text(encoding="utf-8")
        self.assertIn("public bool Jedzie => jedzie;", czas)
        self.assertIn("public int FazaNr => (int)faza;", wys)
        for k in ('"START! JEDŹ!"', '"NOWY REKORD! "', '"OKRĄŻENIE "', '"Z POWROTEM NA TORZE', '"TOR BRAXHORN'):
            self.assertIn(k, czas)                                                       # what the commentator listens for


if __name__ == "__main__":
    unittest.main()
