"""MIASTO MISTRZÓW — PULS: muzyka mocna przy głośniku, ciszej z odległością (właściciel 9.12.2026: „Przy głośniku słychać ją
mocno”). Wcześniej głośność w środku była sumą wszystkich głośników przyciętą do 1 - przy kilkunastu kolumnach pełna w całej
sali; teraz liczy się najbliższy głośnik."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MUZ = (ROOT / "unity-city/Assets/Claude/Runtime/BraxClaudeMuzyka.cs").read_text(encoding="utf-8")
PULS = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsPuls.cs").read_text(encoding="utf-8")


def glosnosc(glos, przy, odl):
    """BraxClaudeMuzyka.Licz inside with przyGlosniku > 0, one speaker `odl` m away (world)."""
    d = odl / 4.0
    return min(1.0, glos * (.45 + (przy - .45) * (1 / (1 + d * d))))


class Glosniki(unittest.TestCase):
    def test_puls_wlaczony(self):
        self.assertIn("mz.przyGlosniku = 1.8f;", PULS)
        self.assertIn("mz.utwor = klip; mz.glosnosc = .55f; mz.wygaszenie = 3f;", PULS)

    def test_inne_sale_bez_zmian(self):
        self.assertIn("public float przyGlosniku = 0f;", MUZ)                      # the gym and the casino as they were
        self.assertIn("out float cel, out float celPasmo, out float pan, float przyGlosniku = 0f)", MUZ)
        self.assertIn("cel = glos * Mathf.Clamp(s, .45f, 1f); celPasmo = 22000f;", MUZ)
        self.assertIn("if (przyGlosniku > 0f)", MUZ)
        self.assertIn("out float pan, przyGlosniku);", MUZ)

    def test_krzywa(self):
        self.assertIn("float dd = (g - p).magnitude / 4f; blisko = Mathf.Max(blisko, 1f / (1f + dd * dd));", MUZ)
        self.assertIn("cel = Mathf.Min(1f, glos * (.45f + (przyGlosniku - .45f) * blisko));", MUZ)
        przy, cztery, osiem, daleko = (glosnosc(.55, 1.8, d) for d in (.5, 4, 8, 20))
        self.assertGreater(przy, .9)                         # at the speaker: (nearly) full
        self.assertTrue(.55 < cztery < .7)                   # 4 m: half way
        self.assertTrue(.35 < osiem < .45)
        self.assertLess(daleko, .3)                          # the quiet corner
        self.assertGreater(daleko, .25)


if __name__ == "__main__":
    unittest.main()
