"""Owner 7.12 (APK 95, photos): "Wszystkie takie miejsca ma być listwa na dole i tylko nie ma być tak gdzie przejście",
"wszędzie dosłownie, gdzie są takie szyby, to ma być na dole listwa, tak samo na zewnątrz tego salonu też ma być listwa";
at a tower's forecourt: "tam jest chodnik, ale jakiś inny kolor jest tego chodnika, o to chodzi".

- the salon's red skirting (8 cm, 1.5 cm proud) under every glazing: the street glass north and east and the west glass
  inside and outside, the gallery's floor at them, a base rail under every glass partition; never across a door or a way
  through (the hall's old skirtings ran across the service door, through the lift and before the side entrance);
- the towers' plots and forecourts in the city's own sidewalk paving."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SALON = (ED / "BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
WIEZE = (ED / "BraxChampionsWiezowce.cs").read_text(encoding="utf-8")


def funkcja(nazwa):
    i = SALON.index("static void " + nazwa + "(")
    return SALON[i:SALON.index("\n    }\n", i)]


def stala(nazwa):
    return float(re.search(r"\b" + nazwa + r" = ([\d.]+)f", SALON).group(1))


class ListwyPodSzybami(unittest.TestCase):
    def test_the_halls_own_skirting(self):
        self.assertIn("public const float ListwaH = .08f, ListwaD = .015f;", SALON)

    def test_street_glass_inside_outside_and_on_the_gallery(self):
        f = funkcja("Szklo")
        self.assertIn("Box(ledCzerwony, u0, u1, FFL0, FFL0 + ListwaH, -.02f - ListwaD, -.02f);", f)             # inside
        self.assertIn("Box(ledCzerwony, u0 - .04f, u1 + .04f, FFL0, FFL0 + ListwaH, .02f, .02f + ListwaD);", f)  # outside
        self.assertIn("if (!wAtrium) Box(ledCzerwony, u0 - .04f, u1 + .04f, FFL1, FFL1 + ListwaH, -.25f - ListwaD, -.25f);", f)
        # the sliding doors' bay is left before the skirting is laid
        d = f[f.index("if (drzwi)"):]
        self.assertLess(d.index("continue;"), d.index("ListwaH"))

    def test_west_glass_but_not_the_side_entrance(self):
        f = funkcja("SzkloZachod")
        drzwi, reszta = f[f.index("if (drzwi)"):f.index("else\n")], f[f.index("else\n"):]
        self.assertNotIn("ListwaH", drzwi)
        self.assertIn("b.BoxMinMax(ledCzerwony, c + .02f, c + .02f + ListwaD, FFL0, FFL0 + ListwaH, u0, u1);", reszta)
        self.assertIn("b.BoxMinMax(ledCzerwony, c - .02f - ListwaD, c - .02f, FFL0, FFL0 + ListwaH, u0 - .04f, u1 + .04f);", reszta)
        self.assertIn("b.BoxMinMax(ledCzerwony, c + .25f, c + .25f + ListwaD, FFL1, FFL1 + ListwaH, WestGlassZ0, BZ1 - .25f);", f)

    def test_every_glass_partition_has_a_base_rail_and_an_open_door(self):
        f = funkcja("Przeszklenie")
        runs = f[f.index("foreach (var (u0, u1) in new[] { (a, drzwi.d0), (drzwi.d1, e) })"):f.index("if (drzwi.d1 - drzwi.d0 > .05f)")]
        self.assertIn("float pol = (bezRam ? .025f : .04f) + ListwaD;", runs)
        self.assertIn("Bx(ledCzerwony, u0, u1, -pol, pol, y0, y0 + ListwaH);", runs)
        self.assertNotIn("ListwaH", f[f.index("if (drzwi.d1 - drzwi.d0 > .05f)"):])                               # nothing in the gap
        # every partition of the salon goes through it: the handover room, the VIP offices, the gallery's room
        self.assertGreaterEqual(SALON.count("Przeszklenie(b, "), 8)

    def test_no_skirting_across_a_way_through(self):
        p = funkcja("Parter")
        self.assertIn("foreach (var (s0, s1) in new[] { (HandX1 + .2f, LiftX0), (LiftX1, SerwisX0 - .06f), (SerwisX1 + .06f, BX1 - Wall) })", p)
        self.assertIn("Sciana(b, false, BZ0, BX0 + Wall, BX1, new[] { (SerwisX0, SerwisX1, 2.2f) });", SALON)   # the same door
        self.assertIn("b.BoxMinMax(ledCzerwony, BX0 + Wall, BX0 + Wall + ListwaD, y, y + ListwaH, HandZ1 + .2f, WestGlassZ0);", p)
        self.assertNotIn("y, y + .08f, HandZ1 + .2f, BZ1 - Wall", p)                                               # (ran before the side entrance)
        # the plan agrees: the runs lie in the wall, in order, the side entrance in the glazed part
        self.assertLess(stala("HandX1") + .2, stala("LiftX0"))
        self.assertLess(stala("LiftX1"), stala("SerwisX0"))
        self.assertLess(stala("WestGlassZ0"), stala("SideZ0"))


class PlacWiezJakChodnik(unittest.TestCase):
    def test_the_citys_sidewalk_on_plots_and_forecourts(self):
        self.assertIn('plaza=AssetDatabase.LoadAssetAtPath<Material>("Assets/PlayableGenerated/Mistrzowie/Materials/paving.mat");', WIEZE)
        self.assertLess(WIEZE.index("TOWER_PLAZA_CHODNIK"), WIEZE.index('plaza=Src("plaza_granite"'))             # granite: the named fallback only
        self.assertEqual(WIEZE.count("W.MM(plaza,"), 2)
        # the sidewalks of the region are that material
        infra = (ED / "BraxChampionsInfrastructure.cs").read_text(encoding="utf-8")
        self.assertIn('AssetDatabase.LoadAssetAtPath<Material>(Out+"/Materials/paving.mat")', infra)


if __name__ == "__main__":
    unittest.main()
