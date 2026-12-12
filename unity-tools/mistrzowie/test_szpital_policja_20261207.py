"""Original Osiedle A civic buildings at Z935."""
import json
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SRC = (ED / "BraxChampionsSzpitalPolicja.cs").read_text(encoding="utf-8")
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

K = layout.K


def const(name):
    return float(re.search(r"\b%s = (-?[0-9.]+)f" % name, SRC).group(1))


def overlap(a, b):
    return a[0] < b[0] + b[2] and b[0] < a[0] + a[2] and a[1] < b[1] + b[3] and b[1] < a[1] + a[3]


class Miejsce(unittest.TestCase):
    def test_original_sources_are_preserved(self):
        for name, z in [("szpital", 14), ("komisariat", -42)]:
            self.assertRegex(SRC, rf'Ustaw\("{name}", \w+, {z}f\);')
        self.assertNotIn("BraxRegionTylyB", SRC)
        for call in ["CivicFacades(id)", "SzyldyBudynkowA(estate,physics,id)", "PoliceInterior(estate,physics)",
                     "AddComponent<BraxCityDoor>", "pivot.SetParent(door.transform,true)", "box.size="]:
            self.assertIn(call, SRC)

    def test_fronts_face_the_street(self):
        self.assertEqual(const("FrontZ"), 935 - 17)
        self.assertEqual(const("ChodnikMiasta"), layout.PAVING_Y)
        for key in ["Szpital", "Policja"]:
            self.assertEqual(const(key+"Szer"), 44)
            self.assertEqual(const(key+"Gleb"), 36)
        self.assertIn("site.yMax - 19f - cz", SRC)
        self.assertIn("BoxMinMax(stone,-108f,-64f,-.30f,-.008f,cz-17f,cz+19f)", SRC)

    def test_sites_match_the_layout_and_are_free(self):
        self.assertEqual(layout.SZPITAL_SITE, (const("SzpitalX0"), 918 - const("SzpitalGleb") / K, const("SzpitalSzer") / K, const("SzpitalGleb") / K))
        self.assertEqual(layout.POLICJA_SITE, (const("PolicjaX0"), 918 - const("PolicjaGleb") / K, const("PolicjaSzer") / K, const("PolicjaGleb") / K))
        plan = json.loads((ROOT / "unity-tools/mistrzowie/plan_inventory.json").read_text(encoding="utf-8"))["buildings"]
        block = (800 + 17, 650 + 17, (1130 - 17) - (800 + 17), (935 - 17) - (650 + 17))
        for site in layout.SLUZBY_SITES:
            self.assertIn(site, layout.MOUTH_CUTS)
            self.assertTrue(block[0] < site[0] and site[0] + site[2] < block[0] + block[2] and block[1] < site[1])
            for b in plan:
                self.assertFalse(overlap(site, (b["x"] - b["w"] / 2, b["z"] - b["d"] / 2, b["w"], b["d"])), b["id"])
            for cut in layout.MOUTH_CUTS:
                if cut not in layout.SLUZBY_SITES:
                    self.assertFalse(overlap(site, cut), cut)
            for m in layout.DRIVE_MOUTHS:                                  # no street mouth in the sidewalk before their doors
                if m[2] == m[4] and abs(m[2] - 925) < 1:
                    self.assertTrue(m[3] < site[0] - 5 or m[1] > site[0] + site[2] + 5, m)
        self.assertFalse(overlap(layout.SZPITAL_SITE, layout.POLICJA_SITE))

    def test_in_the_build_and_streamed(self):
        b = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
        self.assertIn("BraxChampionsSzpitalPolicja.Zbuduj(null);", b)
        self.assertIn("if(BraxChampionsSzpitalPolicja.Zbudowane!=2) throw", b)
        p = (ED / "BraxChampionsPodzial.cs").read_text(encoding="utf-8")
        self.assertIn('Strefa("Mistrzowie_Szpital_Policja", "MIASTO MISTRZÓW | SZPITAL I KOMISARIAT", 150f, 280f, 60000),', p)
        self.assertIn('public const string Nazwa = "MIASTO MISTRZÓW | SZPITAL I KOMISARIAT";', SRC)


if __name__ == "__main__":
    unittest.main()
