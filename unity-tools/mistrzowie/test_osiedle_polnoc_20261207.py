"""7.12.2026 (owner 17:56-18:05 "te wszystkie domki ... masz z osiedla przenieść do miasta mistrzów ... z płotami, ze
wszystkim", "to będzie online ... musi być więcej domków", "z tyłu gdzieś domki ... nie w środku", "trzeba poprowadzić drogi
też do nich", "zrób dojazd i teren zrób ... tylko perfekcyjnie zrób drogi"): OSIEDLE PÓŁNOC - 13 villas of the estate on
the estate's own street north of road Z935 (BraxChampionsZOsiedla.cs: BraxChampionsOsiedlePolnoc)."""
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SRC = (ED / "BraxChampionsZOsiedla.cs").read_text(encoding="utf-8")
CITY = SRC.split("public static class BraxChampionsOsiedlePolnoc", 1)[1]
BRIDGE = SRC.split("public static Transform OsiedleDomowDlaMiasta", 1)[1].split("/// <summary>the estate's sidewalk level in the estate's heights", 1)[0]
OSIEDLE = (ROOT / "unity-city/Assets/Editor/Claude/BraxClaudeOsiedle.cs").read_text(encoding="utf-8")
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

K = layout.K
# the estate's own layout (BraxClaudeOsiedle.cs)
X0, X1, PARK_Z0, SOUTH_Z, AXIS_X, STREET_Z = -114.0, 114.0, -150.0, -236.0, -20.0, -193.0
CARRIAGE, KERB, GREEN, WALK = 1.5*2.13*K, .2, .7, 2.3
HALF = CARRIAGE + KERB + GREEN + WALK


def const(name, src=CITY):
    return float(re.search(r"\b%s = (-?[0-9.]+)f" % name, src).group(1))


def move():
    """BraxChampionsOsiedlePolnoc.Przesuniecie: world = move - estate (x, z), half a turn"""
    return (const("DojazdX") * K + AXIS_X, const("ChodnikMiasta") * K - .14, const("RegionZ") * K + (PARK_Z0 + 2))


class Plan(unittest.TestCase):
    def test_the_estates_layout_read_here_is_the_estates(self):
        for line in ("const float X0 = -114f, X1 = 114f;", "const float ParkZ0 = -150f;", "const float SouthZ = -236f;", "const float AxisX = -20f;",
                     "const float StreetZ = -193f;", "const float Carriage = 3.5f, Kerb = .2f, Green = .7f, Walk = 2.3f;"):
            self.assertIn(line, OSIEDLE)
        self.assertIn("public static Vector3 Przesuniecie => new Vector3(DojazdX * K + BraxClaudeOsiedle.OsiedleAxisX, ChodnikMiasta * K - BraxClaudeOsiedle.ChodnikPrzystanku, RegionZ * K + BraxClaudeOsiedle.LaczeOsiedla);", CITY)
        self.assertIn("public const float LaczeOsiedla = ParkZ0 + 2f;", SRC)
        self.assertIn("public const float OsiedlePolUlicy = Carriage + Kerb + Green + Walk;", SRC)

    def test_behind_the_city_not_in_its_middle(self):
        px, _, pz = move()
        # the fences in plan units: north of the region's edge (z 1000), east of the villa's hill (its land to x 830)
        x0, x1 = (px - X1) / K, (px - X0) / K
        z0, z1 = (pz - PARK_Z0) / K, (pz - SOUTH_Z) / K
        self.assertGreater(z0, 1000)                                   # wholly beyond the street grid
        self.assertLess(z0, 1003)                                      # and right behind it: 2 m past the region's edge
        self.assertGreater(x0, 830 + 30)
        self.assertLess(x1, 1200)
        self.assertAlmostEqual(z1 - z0, 86 / K, places=3)
        self.assertAlmostEqual(x1 - x0, 228 / K, places=3)
        # the lawn past the fences does not reach the hill's land; the press stops short of it
        self.assertGreaterEqual((px - const("PolTerenu")) / K, 830)
        self.assertGreater((px - X1 - const("DociskZapas")) / K, 830 + 5)

    def test_the_way_in_matches_the_layout(self):
        self.assertEqual(layout.OSIEDLE_POLNOC_X, const("DojazdX"))
        j = CARRIAGE / K + const("ObrzezeWjazdu")
        u = HALF / K
        (mx, mz, mw, md), (cx, cz, cw, cd) = layout.OSIEDLE_POLNOC_STRIPS
        self.assertAlmostEqual(mx, 980 - j, places=9); self.assertAlmostEqual(mw, 2 * j, places=9)
        self.assertEqual((mz, md), (const("KrawedzZ935"), const("ChodnikZ") - const("KrawedzZ935")))
        self.assertAlmostEqual(cx, 980 - u, places=9); self.assertAlmostEqual(cw, 2 * u, places=9)
        self.assertEqual((cz, cz + cd), (const("ChodnikZ"), const("RegionZ")))
        for r in layout.OSIEDLE_POLNOC_STRIPS + layout.OSIEDLE_POLNOC_CORNERS:
            self.assertIn(r, layout.MOUTH_CUTS)
        self.assertIn(layout.OSIEDLE_POLNOC_MOUTHS[0], layout.DRIVE_MOUTHS)
        self.assertEqual(layout.OSIEDLE_POLNOC_MOUTHS[0][0], "OSIEDLE_POLNOC")
        self.assertIn("public static float PolWjazdu => BraxClaudeOsiedle.PasPolnoc / K + ObrzezeWjazdu;", CITY)
        self.assertIn("u0 = DojazdX - PolWjazdu, u1 = DojazdX + PolWjazdu, R = 3f, depth = ChodnikZ - KrawedzZ935, topEnd = AsfaltY / K, unit = K", CITY)
        mouth = (ED / "BraxChampionsDriveMouth.cs").read_text(encoding="utf-8")
        self.assertIn("Edging=.25f", mouth)
        self.assertIn("float trim=s.ciagly?0f:Edging;", mouth)
        self.assertIn("float a=s.u0+trim,b=s.u1-trim;", mouth)
        self.assertNotIn("ciagly = true", CITY.split("id = \"OSIEDLE PÓŁNOC street mouth", 1)[1].split("}, asfalt", 1)[0])
        self.assertAlmostEqual((mw - 2 * const("ObrzezeWjazdu")) * K, 2*CARRIAGE)

    def test_clear_of_the_other_mouths_and_stops_on_z935(self):
        m = layout.OSIEDLE_POLNOC_MOUTHS[0]
        for other in layout.DRIVE_MOUTHS:
            if other[0] == m[0] or other[2] != 945.0 or other[4] != 945.0:
                continue
            self.assertTrue(other[3] < m[1] - 20 or other[1] > m[3] + 20, other)
        for _, x, z, axis in layout.BUS_STOPS + layout.TRAM_STOPS:
            if axis == "x" and z == 935:
                self.assertGreater(abs(x - 980), 60)
        self.assertGreater(1130 - 17 - m[3], 100)                      # far from the junction with X1130

    def test_the_street_meets_the_citys_levels(self):
        _, py, _ = move()
        self.assertAlmostEqual(py + .14, layout.PAVING_Y * K, places=6)       # the estate's sidewalks on the city's sidewalk level
        self.assertIn("BoxMinMax(Pavers, wx - Walk * .5f, wx + Walk * .5f, 0, .14f, z0, z1);", OSIEDLE)
        self.assertIn("Top(Asphalt, xc - Carriage, xc + Carriage, z0, z1, .03f);", OSIEDLE)
        self.assertIn("public const float OsiedleAsfalt = .03f;", SRC)
        self.assertIn("public static float AsfaltY => Przesuniecie.y + BraxClaudeOsiedle.OsiedleAsfalt;", CITY)
        # the street starts at the far edge of the city's sidewalk and is long enough to reach the gate
        brama = move()[2] - const("ChodnikZ") * K
        self.assertAlmostEqual(brama, 48 * K - 148, places=4)
        self.assertGreater(brama, PARK_Z0 + 50)
        self.assertIn("public static float BramaOsiedla => Przesuniecie.z - ChodnikZ * K;", CITY)
        self.assertIn("StreetNS(zBrama, StreetZ + Carriage, AxisX);", BRIDGE)


class Domy(unittest.TestCase):
    def test_thirteen_finished_villas_by_the_estates_own_code(self):
        self.assertIn("Guard(dom, () => Villa(index, u0, u0 + w, front, dir, label: dom, forSale: true, leftFence: k == 0, wjazdyPolnocy: wjazdy));", BRIDGE)
        self.assertIn("if (rep.villas == przed + 1) domy.Add(gt);", BRIDGE)
        self.assertLess(CITY.index("domy[i].name = NazwaDomu"), CITY.index("domy.RemoveAll(t => !t)"))
        rows = re.findall(r"Rzad\(([^;]+), (\d), (north|south), (-?1)f\);", BRIDGE)
        self.assertEqual([(int(n), side) for _, n, side, _ in rows], [(3, "north"), (4, "north"), (6, "south")])
        self.assertEqual(sum(int(n) for _, n, _, _ in rows), int(const("Domow", CITY.replace("public const int Domow = 13", "Domow = 13f"))))
        self.assertIn("static void Villa(int index, float u0, float u1, float front, float dir, bool swap = false, float depthOverride = 0f,", OSIEDLE)
        self.assertIn("int saleNo = forSale ? rep.forSale % 3 : -1;", OSIEDLE)            # the three finished kinds in turn
        self.assertIn("StreetX(X0 + .6f, X1 - .6f, StreetZ, AxisX);", BRIDGE)
        self.assertIn("FenceZ(SouthZ, ParkZ0 - .3f, X0 + .25f, 1.6f); FenceZ(SouthZ, ParkZ0 - .3f, X1 - .25f, 1.6f); FenceX(X0, X1, SouthZ + .25f, 1.6f);", BRIDGE)

    def test_plots_wide_enough_and_neighbours_share_one_fence_line(self):
        z = const("ZakladkaDzialek", SRC)
        self.assertEqual(z, .5)
        self.assertIn("if (!przenosinyDoMiasta || leftFence) FenceZ(Z(.6f), Z(depth - .3f), u0 + .25f, 1.8f);", OSIEDLE)
        self.assertIn("FenceZ(Z(.6f), Z(depth - .3f), u1 - .25f, 1.8f);", OSIEDLE)
        for a, b, n in ((X0 + .6, AXIS_X - HALF, 3), (AXIS_X + HALF, X1 - .6, 4), (X0 + .6, X1 - .6, 6)):
            w = (b - a + (n - 1) * z) / n
            fences = [a + .25] + [a + k * (w - z) + w - .25 for k in range(n)]
            self.assertEqual(len(set(round(x, 4) for x in fences)), n + 1)
            self.assertGreaterEqual(w, 28.9)                           # the estate's own narrowest plots (its north-west row)
            self.assertAlmostEqual(a + (n - 1) * (w - z) + w, b, places=6)
            # plot k's east fence (u1 - .25) = plot k+1's west fence (u0 + .25)
            self.assertAlmostEqual((a + w) - .25, (a + (w - z)) + .25, places=6)
        self.assertIn("float w = (b - a + (ile - 1) * ZakladkaDzialek) / ile;", BRIDGE)
        self.assertIn("float u0 = a + k * (w - ZakladkaDzialek); int index = pierwszyDom + nr++;", BRIDGE)

    def test_every_house_its_own_colliders_and_its_own_area(self):
        self.assertIn('var gt = Group(dom); colliders = new GameObject("kolizje").transform; colliders.SetParent(gt, false);', BRIDGE)
        self.assertIn("colliders = wspolne;", BRIDGE)
        self.assertIn('domy[i].name = NazwaDomu + (i + 1).ToString("00") + " | willa z osiedla, wykończona w środku";', CITY)
        p = (ED / "BraxChampionsPodzial.cs").read_text(encoding="utf-8")
        for i in range(1, 14):
            self.assertIn('Strefa("Mistrzowie_Dom_Polnoc_%02d", "MIASTO MISTRZÓW | DOM PÓŁNOC %02d ", 90f, 170f, 15000),' % (i, i), p)
        self.assertIn('Strefa("Mistrzowie_Osiedle_Polnoc", "MIASTO MISTRZÓW | OSIEDLE PÓŁNOC", 150f, 280f, 60000),', p)
        # the street mouth is the city's: it never leaves with an area
        self.assertFalse('WJAZD NA OSIEDLE PÓŁNOC'.startswith('OSIEDLE PÓŁNOC'))
        self.assertIn('NazwaWjazdu = "MIASTO MISTRZÓW | WJAZD NA OSIEDLE PÓŁNOC"', CITY)


class Telewizory(unittest.TestCase):
    def test_the_citys_own_tv_instead_of_the_estates_two_boxes(self):
        # owner 7.12 18:05: "telewizory nasze dać, musisz tam to wyjebać"
        self.assertIn('BoxL(Plain("telewizor ramka", new Color(.02f, .02f, .022f), .6f), h1 - wt - .09f, h1 - wt - .05f, 1.13f, 2.07f, lw - .82f, lw + .82f, false);', OSIEDLE)
        self.assertIn('BoxL(Plain("telewizor ekran", new Color(.012f, .016f, .024f), .95f), h1 - wt - .1f, h1 - wt - .09f, 1.16f, 2.04f, lw - .79f, lw + .79f, false);', OSIEDLE)
        self.assertIn('var m = new Material(Shader.Find("Standard")) { name = "Osiedle: " + key, color = c, enableInstancing = true };', OSIEDLE)
        self.assertIn('EkranOsiedla = "Osiedle: telewizor ekran", RamkaOsiedla = "Osiedle: telewizor ramka";', CITY)
        # one mesh per house and material (the estate batches by group, each house is a group): nothing else goes with it
        self.assertIn("var g = new GameObject(kv.Key.Item2.name); g.transform.SetParent(parent, false);", OSIEDLE)
        self.assertIn('group = label ?? (forSale ? "Osiedle B / willa na sprzedaż " : "Osiedle B / willa ") + (index + 1);', OSIEDLE)
        self.assertIn("UnityEngine.Object.DestroyImmediate(ekran.gameObject); UnityEngine.Object.DestroyImmediate(ramka.gameObject);", CITY)
        self.assertIn("BraxKatalog.Tv(c, dom.InverseTransformPoint(sciana) / K, dom.InverseTransformDirection(przod), TelewizorCale, nr % 4, false,", CITY)
        # same place: the frame hung 5 cm off the wall, the screen on the room's side of it; same size (the estate's screen 1.58 m)
        self.assertIn("- przod * ((wzdluzX ? f.extents.x : f.extents.z) + .05f);", CITY)
        self.assertAlmostEqual(const("TelewizorCale") * .0254 * .8716 * K, 2 * .79, delta=.03)
        kat = (ED / "BraxKatalog.cs").read_text(encoding="utf-8")
        self.assertIn("public static void Tv(Ctx c, Vector3 p, Vector3 f, float inches, int picture, bool onStand = true, string label = \"telewizor\", Material photo = null)", kat)
        self.assertIn("float W = inches * .0254f * .8716f, H = inches * .0254f * .4903f;", kat)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI OSIEDLE_POLNOC telewizory miasta w "', CITY)


class Teren(unittest.TestCase):
    def test_turned_to_face_the_city(self):
        self.assertIn("return CzescDlaMiasta(nazwa, przesuniecie, obrot, () =>", BRIDGE)
        self.assertIn("float obrot = 180f, int pierwszyDom = 0, bool polnoc = false)", BRIDGE)          # north uses the default half turn and explicitly enables its own houses
        self.assertIn("BraxClaudeOsiedle.ChodnikPrzystanku, domy, polnoc: true);", CITY)
        # the gate (the estate's north, z -150) is the side nearest the city (the lowest world z)
        _, _, pz = move()
        self.assertLess(pz - PARK_Z0, pz - SOUTH_Z)
        self.assertIn("var w = NaSwiat(k.x, k.y, obrot, przesuniecie); k.x = w.x; k.y = w.y; k.z += obrot;", SRC)

    def test_far_land_pressed_well_past_the_fences(self):
        px, py, pz = move()
        zapas = const("DociskZapas")
        self.assertGreaterEqual(zapas, 33 + 10)                        # the far land's triangles there are up to ~33 m
        self.assertGreater(const("ZapasTerenu"), zapas)                # the lawn's rim lies under unpressed land (>= 1.9 m)
        self.assertGreater(const("PolTerenu") - X1, zapas)
        self.assertIn("return (p.y + BraxClaudeOsiedle.DnoOsiedla - .4f) / K;", CITY)
        self.assertIn("if (Mathf.Abs(wx - p.x) >= BraxClaudeOsiedle.OsiedlePolX + DociskZapas) return float.PositiveInfinity;", CITY)
        self.assertIn("BraxChampionsHorizon.Docisk = (x, z) => Mathf.Min(poprzedni != null ? poprzedni(x, z) : float.PositiveInfinity, Docisk(x, z));", CITY)
        horizon = (ED / "BraxChampionsHorizon.cs").read_text(encoding="utf-8")
        self.assertIn("float h = -.25f + (2.2f + hills + mountains) * Smooth(0, 260, dc);", horizon)   # the land round the region: >= 1.95

    def test_the_press_reaches_the_builds_second_process(self):
        b = (ED / "BraxChampionsBuild.cs").read_text(encoding="utf-8")
        self.assertIn("public bool dociskOsiedlePolnoc,dociskDomWawerow;", b)
        self.assertIn("c.dociskOsiedlePolnoc=BraxChampionsOsiedlePolnoc.DociskUstawiony;", b)
        self.assertIn("if(c.dociskOsiedlePolnoc){var q=d;d=(x,z)=>Mathf.Min(q!=null?q(x,z):float.PositiveInfinity,BraxChampionsOsiedlePolnoc.Docisk(x,z));}", b)
        order = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
        self.assertLess(order.index("BraxChampionsTorKladow.Zbuduj(null)"), order.index("BraxChampionsOsiedlePolnoc.Zbuduj(null)"))
        self.assertLess(order.index("BraxChampionsWilleDzialki.Zbuduj(null)"), order.index("BraxChampionsOsiedlePolnoc.Zbuduj(null)"))

    def test_never_a_hole_in_the_citys_lawn(self):
        self.assertIn("return BraxChampionsParkCentralny.TrawnikMiasta(parent, Nazwa + ", CITY)
        self.assertIn("DojazdX - polUlicy, ChodnikZ, 2f * polUlicy, RegionZ - ChodnikZ);", CITY)
        self.assertLess(CITY.index("BraxChampionsDriveMouth.Build(wjazd"), CITY.index("try { return Osiedle(parent); }"))   # the mouth always


if __name__ == "__main__":
    unittest.main()
