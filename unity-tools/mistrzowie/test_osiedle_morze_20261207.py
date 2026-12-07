"""7.12.2026 (owner 18:03 "I domki zrób tam, gdzie masz domki. To zrób wzdłuż jeszcze te domki, wzdłuż tej willi nad morzem
... W tą stronę poleć z tymi domkami ... porób drogi. Kurwa, tylko perfekcyjnie zrób drogi"; 18:05 "żeby było tak z tych
dołków trochę więcej"): OSIEDLE NAD MORZEM - 13 more of the estate's villas east of the city, turned three quarters of a
turn (BraxChampionsZOsiedla.cs: BraxChampionsOsiedleMorze), and the turn itself."""
import math
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SRC = (ED / "BraxChampionsZOsiedla.cs").read_text(encoding="utf-8")
CITY = SRC.split("public static class BraxChampionsOsiedleMorze", 1)[1]
PASS = SRC.split("static Transform CzescDlaMiasta(string nazwa, Vector3 przesuniecie, float obrot, Action budowa)", 1)[1].split("public static Transform ParkCentralnyDlaMiasta", 1)[0]
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

K = layout.K
X0, X1, PARK_Z0, SOUTH_Z, AXIS_X = -114.0, 114.0, -150.0, -236.0, -20.0
CARRIAGE, HALF = 3.5, 6.7


def const(name, src=CITY):
    return float(re.search(r"\b%s = (-?[0-9.]+)f" % name, src).group(1))


def to_world(x, z, turn, move):
    """BraxClaudeOsiedle.NaSwiat: Unity's turn round the vertical, then the move"""
    r = math.radians(turn); c, s = math.cos(r), math.sin(r)
    return (move[0] + x * c + z * s, move[2] - x * s + z * c)


def move():
    return (const("RegionX") * K + (PARK_Z0 + 2), const("ChodnikMiasta") * K - .14, const("DojazdZ") * K - AXIS_X)


def overlap(a, b):
    return a[0] < b[0] + b[2] and b[0] < a[0] + a[2] and a[1] < b[1] + b[3] and b[1] < a[1] + a[3]


class Obrot(unittest.TestCase):
    def test_the_turn_is_unitys(self):
        self.assertIn("return new Vector2(przesuniecie.x + x * c + z * sn, przesuniecie.z - x * sn + z * c);", SRC)
        self.assertIn("czesc.SetPositionAndRotation(przesuniecie, Quaternion.Euler(0f, obrot, 0f));", PASS)
        # Quaternion.Euler(0, 90, 0) takes forward (+z) to right (+x); half a turn negates both
        for turn, want in ((0, (0, 1)), (90, (1, 0)), (180, (0, -1)), (270, (-1, 0))):
            got = to_world(0, 1, turn, (0, 0, 0))
            self.assertAlmostEqual(got[0], want[0], places=9); self.assertAlmostEqual(got[1], want[1], places=9)
        self.assertEqual(const("Obrot"), 270.0)                        # the estate's gate (its north) faces the world's west: the city

    def test_what_the_scripts_keep_in_world_coordinates_goes_too(self):
        # the villas' music box (BraxClaudeGrajek.dom: the house's box in the WORLD) - it was left on the estate's coordinates
        grajek = (ROOT / "unity-city/Assets/Claude/Runtime/BraxClaudeGrajek.cs").read_text(encoding="utf-8")
        self.assertIn("public Bounds dom;", grajek); self.assertIn("BraxClaudeMuzyka.Licz(gracz.position, dom, zrodlo,", grajek)
        self.assertIn("foreach (var g in czesc.GetComponentsInChildren<BraxClaudeGrajek>(true)) { g.dom = Przenies(g.dom); pudla++; }", PASS)
        self.assertIn("g.wnetrze = Przenies(g.wnetrze); pudla++;", PASS)
        self.assertIn("g.sale[i] = Przenies(g.sale[i]); pudla++;", PASS)
        self.assertIn("cwierc ? new Vector3(b.size.z, b.size.y, b.size.x) : b.size);", PASS)          # a quarter turn swaps the box's sides
        self.assertIn("var w = NaSwiat(k.x, k.y, obrot, przesuniecie); k.x = w.x; k.y = w.y; k.z += obrot;", PASS)   # the 3D grass
        # the soil mask is addressed along the world's own x / z: only a half turn (or none) can keep it
        self.assertIn("if (kopia && (prosto || polObrotu))", PASS)
        self.assertIn('else grassMat.SetFloat("_SoilMix", 0f);', PASS)


class Plan(unittest.TestCase):
    def test_east_of_the_city_north_of_the_seafront_villa(self):
        m = move()
        corners = [to_world(x, z, 270, m) for x in (X0, X1) for z in (SOUTH_Z, PARK_Z0)]
        xs = sorted(c[0] / K for c in corners); zs = sorted(c[1] / K for c in corners)
        self.assertGreater(xs[0], 1200); self.assertLess(xs[0], 1203)       # right behind the region's edge
        self.assertAlmostEqual(xs[-1] - xs[0], 86 / K, places=6); self.assertAlmostEqual(zs[-1] - zs[0], 228 / K, places=6)
        # the gate (estate z -150) is the side nearest the city
        self.assertLess(to_world(AXIS_X, PARK_Z0, 270, m)[0], to_world(AXIS_X, SOUTH_Z, 270, m)[0])
        # the seafront villa's land: x 1200..1350, z -215..60 (BraxChampionsWilleDzialki) - the lawn and the press stay far north of it
        wille = (ED / "BraxChampionsWilleDzialki.cs").read_text(encoding="utf-8")
        self.assertIn("x0 = 1200f, x1 = 1350f, z0 = -215f, z1 = 60f, woda = true };", wille)
        self.assertGreater(m[2] / K - const("PolTerenu") / K, 60 + 40)
        self.assertGreater(m[2] / K - (X1 + const("DociskBok")) / K, 60 + 50)
        self.assertGreater(const("PolTerenu") - X1, const("DociskBok") + 10)   # the lawn's rim under unpressed land
        self.assertGreater(const("ZapasTerenu"), const("DociskZapas") + 10)

    def test_the_way_in_matches_the_layout(self):
        self.assertEqual(layout.OSIEDLE_MORZE_Z, const("DojazdZ"))
        j, u = CARRIAGE / K + const("ObrzezeWjazdu"), HALF / K
        (mx, mz, mw, md), (cx, cz, cw, cd) = layout.OSIEDLE_MORZE_STRIPS
        self.assertEqual((mx, mw), (const("KrawedzX1130"), const("ChodnikX") - const("KrawedzX1130")))
        self.assertAlmostEqual(mz, 212.5 - j, places=9); self.assertAlmostEqual(md, 2 * j, places=9)
        self.assertEqual((cx, cx + cw), (const("ChodnikX"), const("RegionX")))
        self.assertAlmostEqual(cz, 212.5 - u, places=9); self.assertAlmostEqual(cd, 2 * u, places=9)
        for r in layout.OSIEDLE_MORZE_STRIPS + layout.OSIEDLE_MORZE_CORNERS:
            self.assertIn(r, layout.MOUTH_CUTS)
        self.assertIn(layout.OSIEDLE_MORZE_MOUTHS[0], layout.DRIVE_MOUTHS)
        self.assertIn("alongX = false, edge = KrawedzX1130, dir = 1f,", CITY)
        self.assertIn("u0 = DojazdZ - PolWjazdu, u1 = DojazdZ + PolWjazdu, R = 3f, depth = ChodnikX - KrawedzX1130, topEnd = AsfaltY / K, unit = K", CITY)
        # the same shape as the seafront villa's own mouth on that kerb
        self.assertIn("('WILLA3',1140.0,0.0-DRIVE_MOUTH_R,1140.0,7.0+DRIVE_MOUTH_R)", (ROOT / "unity-tools/mistrzowie/layout.py").read_text(encoding="utf-8"))
        # the street's axis in the world is the estate's gate street
        m = move()
        self.assertAlmostEqual(to_world(AXIS_X, PARK_Z0, 270, m)[1] / K, 212.5, places=6)
        # and it starts at the far edge of the city's sidewalk
        brama = m[0] - const("ChodnikX") * K
        self.assertAlmostEqual(to_world(AXIS_X, brama, 270, m)[0] / K, 1147.0, places=6)
        self.assertIn("public static float BramaOsiedla => Przesuniecie.x - ChodnikX * K;", CITY)

    def test_clear_of_the_bus_stop_the_junction_and_other_mouths(self):
        m = layout.OSIEDLE_MORZE_MOUTHS[0]
        for _, x, z, axis in layout.BUS_STOPS + layout.TRAM_STOPS:
            if axis == "z" and x == 1130:
                self.assertTrue(z + 16 < m[2] - 8 or z - 16 > m[4] + 8, (x, z))       # a stop's bay is 32 long
        self.assertGreater((330 - 17) - m[4], 80)                                   # the junction with Z330
        for other in layout.DRIVE_MOUTHS:
            if other[0] != m[0] and other[1] == 1140.0 and other[3] == 1140.0:
                self.assertTrue(other[4] < m[2] - 20 or other[2] > m[4] + 20, other)
        for cut in layout.MOUTH_CUTS:
            if cut in layout.OSIEDLE_MORZE_STRIPS + layout.OSIEDLE_MORZE_CORNERS:
                continue
            for mine in layout.OSIEDLE_MORZE_STRIPS:
                self.assertFalse(overlap(mine, cut), cut)


class Domy(unittest.TestCase):
    def test_thirteen_more_numbered_on_with_the_citys_tvs(self):
        self.assertIn("BraxClaudeOsiedle.ChodnikPrzystanku, domy, Obrot, PierwszyDom);", CITY)
        self.assertIn("public const int Domow = 13, PierwszyDom = 13;", CITY)
        self.assertIn("if (BraxChampionsOsiedlePolnoc.TelewizorMiasta(dom, PierwszyDom + Telewizory)) Telewizory++;", CITY)
        p = (ED / "BraxChampionsPodzial.cs").read_text(encoding="utf-8")
        for i in range(1, 14):
            self.assertIn('Strefa("Mistrzowie_Dom_Morze_%02d", "MIASTO MISTRZÓW | DOM MORZE %02d ", 90f, 170f, 15000),' % (i, i), p)
        self.assertIn('Strefa("Mistrzowie_Osiedle_Morze", "MIASTO MISTRZÓW | OSIEDLE NAD MORZEM", 150f, 280f, 60000),', p)
        self.assertFalse("MIASTO MISTRZÓW | WJAZD NA OSIEDLE NAD MORZEM".startswith("MIASTO MISTRZÓW | OSIEDLE NAD MORZEM"))

    def test_far_land_pressed_in_both_processes_and_never_a_hole(self):
        self.assertIn("if (Mathf.Abs(wz - p.z) >= BraxClaudeOsiedle.OsiedlePolX + DociskBok) return float.PositiveInfinity;", CITY)
        self.assertIn("if (wx <= RegionX * K - DociskZapas || wx >= p.x - BraxClaudeOsiedle.OsiedleSouthZ + DociskZapas) return float.PositiveInfinity;", CITY)
        b = (ED / "BraxChampionsBuild.cs").read_text(encoding="utf-8")
        self.assertIn("c.dociskOsiedleMorze=BraxChampionsOsiedleMorze.DociskUstawiony;", b)
        self.assertIn("BraxChampionsOsiedleMorze.Docisk(x,z));}", b)
        order = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
        self.assertLess(order.index("BraxChampionsOsiedlePolnoc.Zbuduj(null)"), order.index("BraxChampionsOsiedleMorze.Zbuduj(null)"))
        self.assertIn("ChodnikX, DojazdZ - polUlicy, RegionX - ChodnikX, 2f * polUlicy);", CITY)
        # the far land there stands 1.95 plan units high (north of the coast by more than 260): the estate lies in a cut, its
        # lawn's rim under the bank
        horizon = (ED / "BraxChampionsHorizon.cs").read_text(encoding="utf-8")
        self.assertIn("float dc = z - Coast(x);", horizon); self.assertIn("QuayZ = -150f", horizon)
        self.assertGreater((move()[2] - const("PolTerenu")) / K - (-150), 250)


if __name__ == "__main__":
    unittest.main()
