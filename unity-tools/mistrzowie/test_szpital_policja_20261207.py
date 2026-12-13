"""7.12.2026 (owner 18:25-18:26 "Szpital skopiował z miasta R1. Tam jest fajny szpital", "Bierz komisariat i szpital z miasta
R1. Znaczy ... skopiuj, bo tam zostaw ... Tylko coś tam trochę zmieni, żeby troszeczkę inaczej to było"; 18:56 "Zrób to, co
masz. Stację, szpital, policję"): Original Osiedle A pair at Z935, keeping the 7.12 R1 generation as a fallback."""
import json
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SRC = (ED / "BraxChampionsSzpitalPolicja.cs").read_text(encoding="utf-8")
R1 = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxRegionTylyB.cs").read_text(encoding="utf-8")
R1B = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxRegionMiastoB.cs").read_text(encoding="utf-8")
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

K = layout.K


def const(name):
    return float(re.search(r"\b%s = (-?[0-9.]+)f" % name, SRC).group(1))


def overlap(a, b):
    return a[0] < b[0] + b[2] and b[0] < a[0] + a[2] and a[1] < b[1] + b[3] and b[1] < a[1] + a[3]


class ZR1(unittest.TestCase):
    def test_r1s_own_generator_builds_them_and_r1_keeps_its_own(self):
        self.assertIn("try { BraxRegionTylyB.BudynkiZachodu(null, g, Policja, Szpital); }", SRC)
        self.assertIn("public static void BudynkiZachodu(BraxCityWorld world, Transform cityRoot, Rect kom, Rect szp)", R1)
        self.assertIn('nazwa = "SZPITAL MIEJSKI", korona = "SZPITAL"', R1); self.assertIn('nazwa = "KOMISARIAT POLICJI", korona = "POLICJA"', R1)
        self.assertIn("BraxRegionTylyB.BudynkiZachodu(world, cityRoot, Komisariat, Szpital)", R1B)       # R1 still builds its two
        # the generator works without R1's world (its points are R1's) and takes any parent for its root
        self.assertIn("if (!swiat) return;", R1)
        self.assertIn('root = BraxRegion.Root(cityRoot, "CLAUDE miasto B obszar: ul. Zachodnia — komisariat i szpital");', R1)
        self.assertIn('var T = new GameObject("Wieżowiec " + d.nazwa).transform; T.SetParent(root, false);', R1)
        self.assertIn('t.name.StartsWith("Wieżowiec ")', SRC)

    def test_not_the_same_as_in_r1(self):
        # R1: both 28 m wide; fins light grey (hospital) and navy (police)
        self.assertIn("Rect.MinMaxRect(-214f, -1f, -186f, RZ - 12f)", R1B); self.assertIn("Rect.MinMaxRect(-184f, -1f, -156f, RZ - 12f)", R1B)
        self.assertEqual((const("SzpitalSzer"), const("SzpitalGleb"), const("PolicjaSzer"), const("PolicjaGleb")), (40.0, 22.0, 34.0, 20.0))
        self.assertNotEqual(const("SzpitalSzer"), 28.0); self.assertNotEqual(const("PolicjaSzer"), 28.0)
        self.assertIn("lizena = new Color(.86f, .87f, .88f)", R1); self.assertIn("lizena = new Color(.10f, .18f, .36f)", R1)
        self.assertIn("LizenySzpitala = new Color(.84f, .92f, .88f), LizenyPolicji = new Color(.13f, .15f, .19f);", SRC)
        self.assertIn('var lizenaM = BraxCityMaterials.Surface("Wieżowiec: lizeny " + d.nazwa, d.lizena, .4f, .7f);', R1)   # a material of the building's own
        self.assertIn('if (!m || !m.name.Contains("lizeny")) continue;', SRC)


class Miejsce(unittest.TestCase):
    def test_original_sources_are_preserved(self):
        for name, z in [("szpital", 14), ("komisariat", -42)]:
            self.assertRegex(SRC, rf'Ustaw\("{name}", \w+, {z}f\);')
        main = SRC.split("public static Transform Zbuduj(Transform parent)")[1].split("catch (Exception e)")[0]
        self.assertNotIn("BraxRegionTylyB", main)
        self.assertIn("BraxClaudeOsiedle.UslugaMistrzow(id, z, ruch, para)", main)
        self.assertIn("plac.center.x + 86f, ChodnikMiasta * K, plac.yMax - 19f - z", main)
        self.assertIn("BoxMinMax(stone,-108f,-64f,-.30f,-.008f,cz-17f,cz+19f)", SRC)
        for call in ["CivicFacades(id)", "SzyldyBudynkowA(estate, physics, id)", "PoliceInterior(estate,physics)",
                     "AddComponent<BraxCityDoor>", "pivot.SetParent(door.transform,true)", "box.size="]:
            self.assertIn(call, SRC)
        self.assertLess(main.index("SprawdzUsluge(t, plac, id)"), main.index("Zbudowane = 2"))
        self.assertIn("if (problem != null) throw new InvalidDataException(problem)", main)
        self.assertIn("BraxBuildQuality.Warn(\"MISTRZOWIE_USLUGI_R1", SRC)
        check = (ED/"BraxChampionsZOsiedla.cs").read_text()
        self.assertIn('ZOsiedla("szpital", BraxChampionsSzpitalPolicja.PlacSzpital)', check)
        self.assertIn('ZOsiedla("komisariat", BraxChampionsSzpitalPolicja.PlacPolicja)', check)
        self.assertIn('BraxBuildQuality.Issue(new InvalidOperationException', check)

    def test_fronts_face_the_street(self):
        # R1's buildings front +z: they stand south of an east-west road, their fronts on its south sidewalk's inner edge
        self.assertIn("Front (wejście) od strony +z = ulica.", R1)
        self.assertEqual(const("FrontZ"), 935 - 17)
        self.assertEqual(layout.SLUZBY_FRONT_Z, const("FrontZ"))
        self.assertIn("Rect.MinMaxRect(SzpitalX0 * K, FrontZ * K - SzpitalGleb, SzpitalX0 * K + SzpitalSzer, FrontZ * K);", SRC)
        self.assertIn("Rect.MinMaxRect(PolicjaX0 * K, FrontZ * K - PolicjaGleb, PolicjaX0 * K + PolicjaSzer, FrontZ * K);", SRC)

    def test_sites_match_the_layout_and_are_free(self):
        self.assertEqual(layout.SZPITAL_SITE, (const("SzpitalX0"), 918 - const("PlacGleb") / K, const("PlacSzer") / K, const("PlacGleb") / K))
        self.assertEqual(layout.POLICJA_SITE, (const("PolicjaX0"), 918 - const("PlacGleb") / K, const("PlacSzer") / K, const("PlacGleb") / K))
        plan = json.loads((ROOT / "unity-tools/mistrzowie/plan_inventory.json").read_text(encoding="utf-8"))["buildings"]
        block = (800 + 17, 650 + 17, (1130 - 17) - (800 + 17), (935 - 17) - (650 + 17))
        for site in layout.SLUZBY_SITES:
            self.assertIn(site, layout.MOUTH_CUTS)                         # R1's floor (0.15) lies under the city's lawn (0.207)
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

    def test_places_fit_original_footprint_and_both_fallback_lawns(self):
        self.assertEqual((const("PlacSzer"), const("PlacGleb")), (40 + 2 * 2, 30 + 2 + 4))
        for name in ("Szpital", "Policja"):
            w, d = const(name + "Szer"), const(name + "Gleb")
            W, D = const("PlacSzer"), const("PlacGleb")
            self.assertGreater(W, w)
            self.assertGreater(D, d)
            self.assertEqual(w*d + (W-w)*d + W*(D-d), W*D)
            self.assertIn('UzupelnijPlac(' + name + ', Plac' + name, SRC)

    def test_levels_said_plainly_and_never_a_hole(self):
        self.assertIn("const float YC = .15f;", R1)
        self.assertEqual(const("PoziomR1"), .15); self.assertEqual(const("ChodnikMiasta"), layout.PAVING_Y)
        self.assertIn("one steps 5.7 cm down through the doors", SRC)
        self.assertAlmostEqual(layout.PAVING_Y * K - .15, .057, places=3)
        self.assertIn('BraxChampionsParkCentralny.TrawnikMiasta(g, "szpital: sam trawnik"', SRC)
        self.assertIn('BraxChampionsParkCentralny.TrawnikMiasta(g, "komisariat: sam trawnik"', SRC)
        self.assertIn('if (brak == null && budynki.Count != 2) brak = "generator R1 postawił "', SRC)   # R1 swallows its steps' errors

    def test_in_the_build_and_streamed(self):
        b = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
        self.assertIn("()=>BraxChampionsSzpitalPolicja.Zbuduj(null));", b)
        p = (ED / "BraxChampionsPodzial.cs").read_text(encoding="utf-8")
        self.assertIn('Strefa("Mistrzowie_Szpital_Policja", "MIASTO MISTRZÓW | SZPITAL I KOMISARIAT", 150f, 280f, 60000),', p)
        self.assertIn('public const string Nazwa = "MIASTO MISTRZÓW | SZPITAL I KOMISARIAT";', SRC)


if __name__ == "__main__":
    unittest.main()
