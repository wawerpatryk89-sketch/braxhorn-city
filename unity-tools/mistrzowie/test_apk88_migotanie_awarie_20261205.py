"""MIASTO MISTRZÓW - 5.12.2026, APK 88 (owner): "dosłownie wszystko migota", "jak dochodzę do Club Puls albo salon
Braxhorn wywala mnie z gry", "stajnia PRL jest zasypany wjazd ... przed wjazdem do tunelu", "w stajni auta ... opony są przez
pewien czas źle narysowane, dopiero jak podejdę pod auto opona się pokazuje", "wszystkie pasy na drodze też migotają".
Static checks of what the generators do (no Unity here)."""
import pathlib
import re
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"


def src(name):
    return (ED / name).read_text(encoding="utf-8")


class PulsISalonDoczytywane(unittest.TestCase):
    def test_both_buildings_are_areas_read_on_approach(self):
        p = src("BraxChampionsPodzial.cs")
        plany = p[p.index("static readonly Plan[] Plany"):p.index("};", p.index("static readonly Plan[] Plany"))]
        self.assertIn('Strefa("Mistrzowie_PULS_Dyskoteka", "MIASTO MISTRZÓW | DYSKOTEKA ", 150f, 280f, 80000)', plany)
        self.assertIn('Strefa("Mistrzowie_Salon_BraxhornAuto", "MIASTO MISTRZÓW | SALON ", 150f, 280f, 80000)', plany)

    def test_the_prefixes_are_the_roots_the_generators_make(self):
        # the plan finds a root by the start of its name: the generators must keep these names
        self.assertIn('new GameObject("MIASTO MISTRZÓW | DYSKOTEKA " + Nazwa', src("BraxChampionsPuls.cs"))
        self.assertIn('new GameObject("MIASTO MISTRZÓW | SALON " + Nazwa', src("BraxChampionsSalonAuto.cs"))
        b = src("BraxChampionsBuildings.cs")
        self.assertIn("BraxChampionsSalonAuto.Zbuduj(null)", b)          # a root of the scene, not a child
        self.assertIn("BraxChampionsPuls.Zbuduj(null)", b)

    def test_no_other_root_takes_the_same_prefix(self):
        n = 0
        for f in ED.glob("*.cs"):
            n += len(re.findall(r'new GameObject\("MIASTO MISTRZÓW \| (?:DYSKOTEKA|SALON) ', f.read_text(encoding="utf-8")))
        self.assertEqual(n, 2)


class OponyWStajni(unittest.TestCase):
    def test_the_far_level_shows_the_full_cars_wheels(self):
        s = src("BraxChampionsStajniaAuta.cs")
        self.assertIn("poziomy.Add(new LOD(prog, KolaZPelnego(a, copy, lod)));", s)
        k = s[s.index("static Renderer[] KolaZPelnego"):s.index("static string Lista")]
        self.assertIn("ukryj.gameObject.SetActive(false)", k)               # its decimated wheels hidden
        self.assertIn(".Concat(kolaBliskie)", k)                             # the near level's wheels (they roll) shown
        self.assertIn("return wszystkie;", k)                                # a wheel missing: the level as it was
        self.assertIn("DO POPRAWKI STAJNIA_AUTO_LOD1_KOLA", k)

    def test_the_near_level_and_its_threshold_unchanged(self):
        s = src("BraxChampionsStajniaAuta.cs")
        self.assertIn("new LOD(.2f, copy.GetComponentsInChildren<Renderer>(true))", s)


class WjazdDoStajni(unittest.TestCase):
    def test_the_far_land_over_the_road_is_measured_with_the_press_set(self):
        b = src("BraxChampionsBunkier.cs")
        self.assertIn("public static int DalekiLadNadDroga(out float maks, out Vector2 gdzie)", b)
        self.assertIn("BraxChampionsHorizon.Lad(q.x, q.y)", b)
        t = src("BraxChampionsTorKladow.cs")
        i_docisk = t.index("DociskUstawiony = true;")
        i_pomiar = t.index("BraxChampionsBunkier.DalekiLadNadDroga(")
        self.assertLess(i_docisk, i_pomiar)                                  # after the press is composed
        self.assertIn("DO POPRAWKI STAJNIA_WJAZD", t)
        self.assertIn("catch (Exception e) { BraxBuildQuality.Warn(\"DO POPRAWKI STAJNIA_WJAZD check failed", t)


class Migotanie(unittest.TestCase):
    def test_shadow_bias_as_r1(self):
        self.assertIn("sun.shadowBias = .05f; sun.shadowNormalBias = .4f;", src("BraxChampionsExplorer.cs"))

    def test_near_plane_half_a_metre_in_the_open(self):
        e = src("BraxChampionsExplorer.cs")
        self.assertIn("var kameraBlisko = camera.gameObject.AddComponent<BraxClaudeKamera>(); kameraBlisko.daleko = .5f;", e)

    def test_paint_depth_offset(self):
        self.assertIn('m.SetFloat("_OffsetFactor",-1f);m.SetFloat("_OffsetUnits",-4f);', src("BraxChampionsHarbour.cs"))


if __name__ == "__main__":
    unittest.main()
