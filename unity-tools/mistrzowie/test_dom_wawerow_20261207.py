"""7.12.2026 (owner 17:59 "dom rodziny Wawer tak samo przenieść", "Ale bez działki. Działka tam jest tragiczna. Tam trzeba
działkę zaplanować nową"; 18:00 "ten domek też jest ładny, tylko trzeba było dać mu tekstury na ściany"; 18:01 "Dom rodzinny
Wawer gdzieś tam na wzgórzu"; 20:12 "A ten dom Wawerów ... przy drodze samej, bez podwórka, bez ogrodzenia?"): the family's
house copied from the estate without its plot, on a hill of its own with a fenced yard and a drive (BraxChampionsDomWawerow.cs)."""
import math
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SRC = (ED / "BraxChampionsDomWawerow.cs").read_text(encoding="utf-8")
GEN, CITY = SRC.split("public static class BraxChampionsDomWawerow", 1)
HOUSE = GEN.split("static void DomWawerowBezDzialki()", 1)[1].split("public static Transform WzgorzeWawerowDlaMiasta", 1)[0]
HILL = GEN.split("public static Transform WzgorzeWawerowDlaMiasta", 1)[1]
OSIEDLE = (ROOT / "unity-city/Assets/Editor/Claude/BraxClaudeOsiedle.cs").read_text(encoding="utf-8")
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

K = layout.K


def const(name, src=GEN):
    return float(re.search(r"\b%s = (-?[0-9.]+)f" % name, src).group(1))


def hill_y(z):
    a, b, h = const("WzgorzeA"), const("WzgorzeB"), const("WzgorzeH")
    return -h if z <= a else 0.0 if z >= b else -h * (b - z) / (b - a)


def house_to_hill(ex, ez):
    """the estate's (x, z) of the house in the hill's frame: a quarter turn, the door on the axis, the front at DomFrontZ"""
    return (K * (ez - const("WawerDrzwiZ")), const("DomFrontZ") - K * (ex - const("WawerFrontX")))


class Dom(unittest.TestCase):
    def test_the_estates_house_word_for_word_without_its_plot(self):
        lines = OSIEDLE.split("\n")
        i0 = next(i for i, l in enumerate(lines) if 'var peach = Pbr("tynk brzoskwiniowy (dom Wawerów)"' in l)
        i1 = next(i for i, l in enumerate(lines) if "// płot od ulicy (x −16.5)" in l)
        self.assertGreater(i1 - i0, 80)
        changed = ('var peach = Pbr(', 'var bars = Plain("przęsła płotu czarne"', 'var pillar = Pbr("słupy płotu tynk jasny"', 'Sign("poznanska_2"', 'Sign("rodzina_wawer", new Vector3(fx + .02f',
                   # 8.12 (owner 20:26 "zrób użytkowy dom Wawrów", 20:36 "Prawdziwe tekstury miało być"): the flat colours became
                   # Poly Haven scans, the solid block hollow walls, the painted room behind the glass clear glass in real frames,
                   # the closed leaf a door that opens, the soffit a ring under the eaves, the chimney's foot in the roof
                   # (test_dom_wawerow_wnetrze_20261208)
                   'var brown = Plain(', 'var glass = Glass;', 'var sill = Plain(', 'var soffit = Plain(', 'var brick = Plain(', 'var timber = Plain(',
                   'var canvas = Plain(', 'BoxMinMax(Plain("cokół brązowy"', 'BoxMinMax(peach, x0, x1, yb + .1f, yE, z0, z1, true);',
                   'OBox(brown, c + n * .02f, new Vector3(w + .14f', 'OBox(glass, c + n * .05f', 'OBox(brown, c + n * .055f',
                   'BoxMinMax(brown, fx, fx + .06f, yb + .1f, yb + .1f + 2.6f', 'BoxMinMax(sill, fx + .06f, fx + .08f, 1.3f, 1.36f',
                   'BoxMinMax(soffit, rx0, rx1, yE - .06f, yE, rz0, rz1, false, true);', 'BoxMinMax(brick, -31.9f, -31.2f, yE + 1.0f',
                   'var postGrey = Plain(', 'var steelA = Plain(')
        for l in lines[i0:i1]:
            if any(c in l for c in changed):
                continue
            self.assertIn(l, HOUSE, l.strip()[:80])
        # the plot's part is not here: the street fence, its gate, the drive, the hedge, the old signs' cut-outs
        for gone in ("fxp", "Span(", "posts", "CutVolumes", "Herring", "poznanska_2", "skrzydła bramy"):
            self.assertNotIn(gone, HOUSE, gone)
        self.assertIn("ElewacjaWawer();", HOUSE)                                   # the estate's own surrounds, lanterns, balcony
        self.assertIn("static void ElewacjaWawer()", (ROOT / "unity-city/Assets/Editor/Claude/BraxClaudeOsiedleElewacje.cs").read_text(encoding="utf-8"))

    def test_plaster_one_can_see_the_same_colour(self):
        self.assertIn('var peach = Pbr("tynk brzoskwiniowy (dom Wawerów)", "white_stucco_02", 2.5f, new Color(.96f, .79f, .64f));', OSIEDLE)
        self.assertIn('var peach = Pbr("tynk malowany brzoskwiniowy (dom Wawerów w mieście)", "painted_plaster_wall", 1.6f, new Color(.96f, .79f, .64f));', HOUSE)
        self.assertIn('"painted_plaster_wall"', (ROOT / "unity-tools/claude/fetch_osiedle.py").read_text(encoding="utf-8"))   # fetched for the build
        self.assertIn('peach.SetFloat("_BumpScale", 1.6f);', HOUSE)

    def test_no_blank_plate_by_the_door(self):
        self.assertIn('if (File.Exists("Assets/Source/Claude/Osiedle/signs/rodzina_wawer.png")) Sign("rodzina_wawer",', HOUSE)
        self.assertIn('else Napis3D("WAWEROWIE",', HOUSE)
        self.assertIn('if (!imp) { rep.notes.Add("brak szyldu " + id); return Frame; }', OSIEDLE)   # what a missing picture would give

    def test_front_to_the_city_door_on_the_drive(self):
        self.assertEqual(const("ObrotDomu", CITY), 90.0)
        # Unity's quarter turn: world x = move.x + estate z, world z = move.z - estate x: the estate's front (+x) faces -z, the south
        r = math.radians(90)
        self.assertAlmostEqual(1 * math.cos(r) + 0 * math.sin(r), 0, places=9); self.assertAlmostEqual(-1 * math.sin(r), -1, places=9)
        self.assertIn("const float x0 = -35.5f, x1 = -25.5f, z0 = 52f, z1 = 66f, yb = .3f, yE = 5.6f, ov = .55f;", HOUSE)
        # the door (8.12: a real one in its opening - test_dom_wawerow_wnetrze_20261208): its middle on the drive's axis
        WN = (ED / "BraxChampionsDomWawerowWnetrze.cs").read_text(encoding="utf-8")
        self.assertIn("public static readonly Vector4 WawDrzwiFront = new Vector4(61.55f, 1.2f, WawSciana0 + 1.3f, 2.6f);", WN)
        self.assertIn("BoxMinMax(brown, fx, fx + .08f, yb + .1f, yb + .1f + 2.68f, 60.87f, 60.95f, false);", HOUSE)    # its casing stays
        self.assertAlmostEqual((60.95 + 62.15) / 2, const("WawerDrzwiZ")); self.assertEqual(const("WawerFrontX"), -25.5)
        self.assertEqual(house_to_hill(-25.5, 61.55), (0.0, const("DomFrontZ")))
        self.assertIn("public static Vector3 Dom => new Vector3(Wzgorze.x - K * BraxClaudeOsiedle.WawerDrzwiZ, Wzgorze.y, Wzgorze.z + BraxClaudeOsiedle.DomFrontZ + K * BraxClaudeOsiedle.WawerFrontX);", CITY)

        self.assertIn("dom.localScale = Vector3.one * K;", CITY)
        self.assertIn("dom.SetParent(g, true);", CITY)
        self.assertAlmostEqual(K, 2.33/1.8, places=5)
        self.assertAlmostEqual((3.20-.412)*K/K, 2.788)
        self.assertGreater((3.20-.412)*K, 1.65+3.6*math.sin(math.radians(19)))
        self.assertLess(.15*K, .36)
        self.assertGreater(1.20*K, 2*(.35+.035))
        self.assertIn("wzory.TryGetValue(wzor, out var parts)", (ED / "BraxKatalogTowar.cs").read_text(encoding="utf-8"))

    def test_the_house_and_its_plants_stand_in_the_yard_not_on_paving(self):
        dx, z0y, z1y = const("DzialkaX"), const("DzialkaZ0"), const("DzialkaZ1")
        corners = [house_to_hill(x, z) for x in (-35.5 - 1.25, -23.6) for z in (52 - .55, 66 + .55)]     # with the balcony, the porch, the eaves
        for x, z in corners:
            self.assertTrue(-dx + 8 < x < dx - 8 and z0y + 8 < z < z1y - 8, (x, z))
        # the porch's steps end where the walk from the forecourt ends
        self.assertIn("GanekZ => DomFrontZ - 1.5f * K;", GEN)
        ganek = const("DomFrontZ") - 1.5*K
        self.assertAlmostEqual(house_to_hill(-25.5 + 1.5, 61.55)[1], ganek)
        self.assertLess(max(z for _,z in corners), 123.5)
        self.assertLess(max(x for x,_ in corners), 7.)
        paved = [(-const("PlacPol"), const("PlacPol"), const("PlacZ0"), const("PlacZ1")), (-const("DojsciePol"), const("DojsciePol"), const("PlacZ1"), ganek),
                 (7., 9., const("PlacZ1"), 123.5), (-6., 9., 123.5, 127.5)]
        plants = [(-10.6,105.9,.6), (-3.75,106.1,.55), (4.6,105.95,.65), (-6.8,105.,1.7), (-18.8,116.9,.3), (-10.5,127.25,.3)]
        for x, z, r in plants:
            self.assertIn("(%gf, %gf," % (x,z), HILL)
            for a, b, c, d in paved:
                self.assertFalse(a - r < x < b + r and c - r < z < d + r, (x, z, (a, b, c, d)))
        self.assertIn("Top(Herring, -PlacPol, PlacPol, PlacZ0, PlacZ1, .045f);", HILL)
        self.assertIn("Top(Herring, -DojsciePol, DojsciePol, PlacZ1, GanekZ, .045f);", HILL)
        self.assertIn("Top(Pavers, 7f, 9f, PlacZ1, 123.5f, .04f);", HILL); self.assertIn("Top(Pavers, -6f, 9f, 123.5f, 127.5f, .04f);", HILL)


class Wzgorze(unittest.TestCase):
    def test_a_real_hill_a_car_can_climb(self):
        a, b, d, h = const("WzgorzeA"), const("WzgorzeB"), const("WzgorzeD"), const("WzgorzeH")
        self.assertGreaterEqual(h, 3.0)                                            # "na wzgórzu"
        self.assertLess(h / (b - a), .07)                                          # under 7 %: an easy drive
        self.assertEqual((hill_y(0), hill_y(a), hill_y(b), hill_y(d)), (-h, -h, 0.0, 0.0))
        self.assertAlmostEqual(hill_y((a + b) / 2), -h / 2)
        self.assertIn("public static float WzgorzeY(float z) => z <= WzgorzeA ? -WzgorzeH : z >= WzgorzeB ? 0f : -WzgorzeH * (WzgorzeB - z) / (WzgorzeB - WzgorzeA);", GEN)
        # the lower lawn on the level of the estates' lawns: 0.14 + 0.02 under the city's sidewalk
        self.assertIn("ChodnikMiasta * K - BraxClaudeOsiedle.ChodnikPrzystanku + BraxClaudeOsiedle.WzgorzeH, RegionZ * K);", CITY)
        self.assertIn("Top(Grass, -wW, wW, 0f, zA, -wH - .02f);", HILL)

    def test_yard_fenced_with_the_estates_fence_gate_on_the_drive(self):
        self.assertIn("FenceX(-DzialkaX, DzialkaX, DzialkaZ0, 1.6f, (-BramaPol, BramaPol)); FenceX(-DzialkaX, DzialkaX, DzialkaZ1, 1.6f);", HILL)
        self.assertIn("FenceZ(DzialkaZ0, DzialkaZ1, -DzialkaX, 1.6f, (88.85f, 92.15f)); FenceZ(DzialkaZ0, DzialkaZ1, DzialkaX, 1.6f);", HILL)
        self.assertIn("static void FenceX(float x0, float x1, float z, float h, params (float, float)[] gaps) => FenceRun(true, x0, x1, z, h, gaps);", OSIEDLE)
        self.assertGreater(const("BramaPol"), const("PodjazdPol") + .25 * K + .3)   # the drive with its kerbs through the gate
        self.assertGreater(const("DzialkaZ0"), const("WzgorzeB") + 10)             # the whole yard on the plateau
        self.assertGreaterEqual(2 * const("DzialkaX"), 70); self.assertGreaterEqual(const("DzialkaZ1") - const("DzialkaZ0"), 50)   # a yard, not a strip

    def test_the_drive_from_the_street_to_the_forecourt(self):
        self.assertIn("Top(Asphalt, -pP, pP, zUlica, zA, -wH + .03f);", HILL)
        self.assertIn("Quad(Asphalt, new Vector3(-pP, -wH + .03f, zA), new Vector3(pP, -wH + .03f, zA), new Vector3(pP, .03f, zB), new Vector3(-pP, .03f, zB), nSkarpy);", HILL)
        self.assertIn("Top(Asphalt, -pP, pP, zB, PlacZ0, .03f);", HILL)
        self.assertIn("(ChodnikZ - RegionZ) * K, PolWjazdu * K, BraxClaudeOsiedle.ChodnikPrzystanku);", CITY)
        # the floor follows the slope
        self.assertIn('Podloga("podłoga skarpy", new Vector3(0f, -wH * .5f, (zA + zB) * .5f) - nSkarpy * .15f, new Vector3(wW * 2f, .3f, wzdluz.magnitude), qS);', HILL)
        self.assertIn("var wzdluz = new Vector3(0f, wH, zB - zA); var qS = Quaternion.LookRotation(wzdluz.normalized, nSkarpy);", HILL)

    def test_far_land_under_the_hill_inside_its_rim(self):
        w, d, rant = const("WzgorzeW"), const("WzgorzeD"), const("DociskRant", CITY)
        self.assertGreaterEqual(rant, 12)
        self.assertLess(const("DzialkaX"), w - rant - 8); self.assertLess(const("DzialkaZ1"), d - rant - 4)   # the yard wholly over pressed land
        self.assertIn("return (Wzgorze.y + BraxClaudeOsiedle.WzgorzeY(lz) - .02f - 1f) / K;", CITY)
        self.assertIn("Quad(Plinth, new Vector3(-wW, dol, zD), new Vector3(wW, dol, zD), new Vector3(wW, -.02f, zD), new Vector3(-wW, -.02f, zD), Vector3.forward);", HILL)   # the skirt
        b = (ED / "BraxChampionsBuild.cs").read_text(encoding="utf-8")
        self.assertIn("c.dociskDomWawerow=BraxChampionsDomWawerow.DociskUstawiony;", b)
        self.assertIn("BraxChampionsDomWawerow.Docisk(x,z));}", b)


class Miejsce(unittest.TestCase):
    def test_way_in_matches_the_layout_and_is_clear(self):
        self.assertEqual(layout.DOM_WAWEROW_X, const("DojazdX", CITY))
        w = const("PodjazdPol") / K + const("ObrzezeWjazdu", CITY)
        (mx, mz, mw, md), (cx, cz, cw, cd) = layout.DOM_WAWEROW_STRIPS
        self.assertAlmostEqual(mx, 300 - w, places=9); self.assertAlmostEqual(mw, 2 * w, places=9)
        self.assertEqual((mz, md, cz, cz + cd), (945.0, 7.0, 952.0, 1000.0))
        self.assertEqual((cx, cw), (mx, mw))
        for r in layout.DOM_WAWEROW_STRIPS + layout.DOM_WAWEROW_CORNERS:
            self.assertIn(r, layout.MOUTH_CUTS)
        m = layout.DOM_WAWEROW_MOUTHS[0]
        self.assertIn(m, layout.DRIVE_MOUTHS)
        self.assertGreater((400 - 17) - m[3], 60); self.assertGreater(m[1] - (70 + 17), 150)       # far from both junctions
        for other in layout.DRIVE_MOUTHS:
            if other[0] != m[0] and other[2] == 945.0 and other[4] == 945.0:
                self.assertTrue(other[3] < m[1] - 20 or other[1] > m[3] + 20, other)
        for _, x, z, axis in layout.BUS_STOPS + layout.TRAM_STOPS:
            if axis == "x" and z == 935:
                self.assertGreater(abs(x - 300), 60)

    def test_clear_of_the_hill_villa_and_the_quad_park(self):
        x0, x1 = 300 - const("WzgorzeW") / K, 300 + const("WzgorzeW") / K
        self.assertGreater(470 - x1, 100)                                           # the hill villa's land from x 470
        self.assertGreater(x0, 200)                                                 # the quad park lies west of x 0

    def test_in_the_build_streamed_and_never_a_hole(self):
        b = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
        self.assertIn("()=>BraxChampionsDomWawerow.Zbuduj(null));", b)
        p = (ED / "BraxChampionsPodzial.cs").read_text(encoding="utf-8")
        self.assertIn('Strefa("Mistrzowie_Dom_Wawerow", "MIASTO MISTRZÓW | DOM RODZINY WAWERÓW", 150f, 280f, 60000),', p)
        self.assertFalse("MIASTO MISTRZÓW | WJAZD DO DOMU WAWERÓW".startswith("MIASTO MISTRZÓW | DOM RODZINY WAWERÓW"))
        self.assertIn("dom.SetParent(g, true);", CITY)                              # the house goes with the hill's area
        self.assertIn('"dom_wawerow_trawnik_zastepczy"', CITY)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI DOM_WAWEROW dom nie stanął (działka, ogrodzenie i podjazd są): "', CITY)


if __name__ == "__main__":
    unittest.main()
