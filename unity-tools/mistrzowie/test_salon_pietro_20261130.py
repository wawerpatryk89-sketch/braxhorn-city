"""Owner 30.11.2026 22:41-22:46, the salon's gallery in the previews (30 m of bare floor from the stairs, teak desks, a teak
bar wall on plain plaster, camel rugs, no red line): "Co tam jeszcze na górze musisz zrobić?", "zrób tą górę, przygotuj
ładnie", "Zaraz ci dostarczę auta na górę, bo ja już generuję". The gallery in the ground floor's black, white and red;
three plinths on its open middle for the cars he is making. Static checks of BraxChampionsSalonAuto.cs (no Unity)."""
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SRC = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
PIETRO = SRC[SRC.index("static void Pietro(BraxChampionsMeshBatch b)"):SRC.index("static void Balustrada(")]


def f(x):
    return float(x.rstrip("f"))


class Pietro(unittest.TestCase):
    def test_black_white_red_no_teak_furniture_no_camel_rugs(self):
        # the rugs black (the camel wool read as orange tiles on the white stone)
        self.assertIn('Fotoskan("salon_auto_dywan", "fabric_pattern_05", 1.1f, new Color(.075f, .075f, .08f)', SRC)
        # teak only as a sample on the atelier's table: no teak desk, table top or bar wall upstairs
        self.assertEqual(re.findall(r"BoxMinMax\(drewno,", PIETRO), [])
        self.assertIn("Material[] probki = { skora, dywan, marmurCzarny, drewno, czerwien, stal };", PIETRO)
        # the counters' desk: the advisers' four and the director's
        self.assertEqual(len(re.findall(r"BiurkoCzarne\(b, ", PIETRO)), 2)   # (the advisers' loop, the director's)
        desk = SRC[SRC.index("static void BiurkoCzarne("):]
        for m in ("ledCzerwony", "marmurCzarny", "czerwien", "blatCzarny", "W.KolizjaMM("):
            self.assertIn(m, desk)
        # the bar: a black stone wall to the ceiling, a black stone back panel, black shelves lit red, a black top
        for s in ("b.BoxMinMax(marmurCzarny, bx0 - 1.2f, bx1 + 1.2f, y, yt, bz, bz + .03f);", "b.BoxMinMax(marmurCzarny, bx0, bx1, y + 1.2f, y + 3.6f, bz, bz + .3f);",
                  "b.BoxMinMax(czern, bx0 + .3f, bx1 - .3f, ysh, ysh + .03f, bz + .3f, bz + .55f);", '"SALON VIP"', 'Model(R.Butelka(rzad + gr * 2 + k), "salon VIP: butelka",'):
            self.assertIn(s, PIETRO)

    def test_the_walls_red_led_and_white_walls_lit(self):
        # the hall's band at 3.2 m, the line under the ceiling and the skirting on the south wall; the west wall's too
        self.assertIn("b.BoxMinMax(ledCzerwony, xw, BX1 - Wall, y + 3.2f, y + 3.35f, zs, zs + .05f);", PIETRO)
        self.assertIn("foreach (var (s0, s1) in new[] { (xw, LiftX0), (LiftX1, StairHoleX0), (StairX1, BX1 - Wall) })", PIETRO)   # no skirting across the voids
        self.assertEqual(len(re.findall(r"b\.BoxMinMax\(ledCzerwony, xw, xw \+ \.015f,", PIETRO)), 2)
        # the white walls take the interior light in full (ambient only: at the hall's .70 they read grey by the sunlit floor)
        m = re.search(r"public const float ScianaSwiatlo = ([0-9.]+)f;", SRC)
        self.assertTrue(m and 1.0 <= float(m.group(1)) <= 1.15)
        self.assertIn("BraxChampionsInteriorLight.Apply(sciana, ScianaSwiatlo);", SRC)
        self.assertLess(SRC.index("BraxChampionsInteriorLight.Apply(m, BraxChampionsInteriorLight.Walls);"), SRC.index("BraxChampionsInteriorLight.Apply(sciana, ScianaSwiatlo);"))

    def test_three_plinths_for_his_cars_clear_of_everything(self):
        m = re.search(r"MiejscaPietra = \{ (.+?) \};", SRC)
        miejsca = [(f(a), f(b), f(c)) for a, b, c in re.findall(r"\(([0-9.]+f), ([0-9.]+f), (-?[0-9.]+f)\)", m.group(1))]
        self.assertEqual(len(miejsca), 3)
        L = float(re.search(r"public const float MiejsceL = ([0-9.]+)f;", SRC).group(1)); W = 2.3
        self.assertGreaterEqual(L, 5.17 + .2)                                   # the longest BRAXHORN car (L8) fits
        const = lambda n: float(re.search(r"\b%s = ([0-9.]+)f" % n, SRC).group(1))
        bx0, wall, bz0 = const("BX0"), const("Wall"), const("BZ0")
        ax0 = bx0 + 14 * const("ModN")
        colx = [float(x) for x in re.search(r"ColX = \{ ([^}]+) \}", SRC).group(1).replace("f", "").split(",")]
        colz = [float(x) for x in re.search(r"ColZ = \{ ([^}]+) \}", SRC).group(1).replace("f", "").split(",")]
        boxes = []
        for x, z, yaw in miejsca:
            a = math.radians(yaw); hx = W / 2 * abs(math.cos(a)) + L / 2 * abs(math.sin(a)); hz = W / 2 * abs(math.sin(a)) + L / 2 * abs(math.cos(a))
            boxes.append((x - hx, x + hx, z - hz, z + hz))
        for x0, x1, z0, z1 in boxes:
            self.assertGreater(x0, bx0 + wall + 1.5)                            # the west wall, a way past it
            self.assertLess(x1, ax0 - 1.5)                                      # the atrium's balustrade
            self.assertGreater(z0, 276.0 + .5)                                  # the atelier's rug (tz + 2)
            self.assertGreater(z0, 269.4 + 2)                                   # the lift, the director's glass
            self.assertLess(z1, 290.5 - 1.7 - .5)                               # the west lounge's rug
            self.assertLess(z1, 295.4 - 2)                                      # the advisers' sign wall
            for cx in colx:
                for cz in colz:
                    self.assertFalse(x0 - .3 - .6 < cx < x1 + .3 + .6 and z0 - .3 - .6 < cz < z1 + .3 + .6)   # 0.6 m clear of every column
        xs = sorted(b for b in boxes)
        for (a0, a1, _, _), (b0, b1, _, _) in zip(xs, xs[1:]):
            self.assertGreaterEqual(b0 - a1, 2.0)                               # 2 m to walk between two cars
        # a car placed there (pietro) brings its own plinth: no second one under it; drawn as every car's (black, red band, collider)
        self.assertIn("if (Auta.Any(a => a.pietro && Mathf.Abs(a.x - px) < 1f && Mathf.Abs(a.z - pz) < 1f)) continue;", PIETRO)
        for s in ("b.RoundedBox(blatCzarny, new Vector3(px, y + Podest * .5f, pz), new Vector3(2.3f, Podest, MiejsceL), .06f, q, 3);",
                  "W.Kolizja(new Vector3(px, y + Podest * .5f, pz) * K, new Vector3(2.3f, Podest, MiejsceL) * K, q);"):
            self.assertIn(s, PIETRO)

    def test_his_poster_on_the_west_wall_and_in_the_directors_office(self):
        self.assertEqual(len(re.findall(r'ObrazWlasciciela\("plakat_sport_cars", PlakatyFolder, false\)', PIETRO)), 2)
        # the west wall's print keeps his picture's proportions (1672 x 941) and fits under the ceiling (4.15 m)
        self.assertIn("float h = 3.3f, w = h * 1672f / 941f, y0 = y + .5f;", PIETRO)
        self.assertLess(.5 + 3.3 + .06, 10 - .45 - 5.4)
        self.assertIn('"DYREKCJA"', PIETRO); self.assertIn('"ATELIER"', PIETRO); self.assertIn('"FINANSOWANIE / LEASING"', PIETRO)


    def test_balustrades_in_panes_between_posts_a_red_handrail(self):
        # owner 22:58-22:59 ("nie rób takiej jednej całej rampy, rób takie przedziałki … czerwoną … u góry"; a rule for
        # every balustrade): panes of at most 1.5 m, each its own box, a black post at every division, the handrail red
        bal = SRC[SRC.index("static void Balustrada("):SRC.index("the names on the fascia")]
        self.assertLessEqual(float(re.search(r"public const float BalPrzeslo = ([0-9.]+)f;", SRC).group(1)), 1.5)
        self.assertIn("int n = Mathf.Max(1, Mathf.CeilToInt((e - a) / BalPrzeslo - .001f)); float krok = (e - a) / n;", bal)
        self.assertIn("for (int i = 0; i <= n; i++) Bx(czern,", bal)            # n + 1 posts
        self.assertIn("for (int i = 0; i < n; i++) Bx(szklo, a + i * krok + .04f, a + (i + 1) * krok - .04f,", bal)   # n panes, clear of the posts
        self.assertIn("Bx(czerwien, a, e, .035f, y + 1.05f, y + 1.1f);", bal)
        self.assertNotIn("stal", bal)                                           # no plain steel rail
        self.assertEqual(len(re.findall(r"W\.KolizjaMM\(", bal)), 2)             # the whole run still collides (1.1 m)

    def test_the_review_of_2303_handover_room_cafe_stairs_corner(self):
        # owner 23:03 "Sprawdź cały salon, czy się zgadza wszystko ładnie": the handover room in the salon's language (no bare
        # grey concrete floor: the hall's white stone, a black stone wall with lit names, red LED lines, the handover plinth)
        self.assertNotIn("posadzkaSerwis", SRC); self.assertNotIn("garage_floor", SRC)
        parter = SRC[SRC.index("static void Parter(BraxChampionsMeshBatch b)"):SRC.index("// ---- the car lift:")]
        for s in ('BraxChampionsLetters3D.Text(b, ledBialy, czern, "SERWIS / ODBIÓR AUTA",', "b.BoxMinMax(marmurCzarny, xh, HandX1 - .06f, y, yh, zh, zh + .03f);",
                  "b.RoundedBox(blatCzarny, new Vector3(hx, y + Podest * .5f, hz), new Vector3(hl, Podest, hw), .06f, 3);", "hz = (GateZ0 + GateZ1) * .5f"):
            self.assertIn(s, parter)
        self.assertGreaterEqual(len(re.findall(r"b\.BoxMinMax\(ledCzerwony, x[hw]", parter)), 6)
        # the cafe's low tables by its bar (z 297.8), out of the hall's way before KOMIS, a rug under each
        stoly = re.search(r"foreach \(var \(tx, tz\) in new\[\] \{ \(([0-9.]+)f, ([0-9.]+)f\), \(([0-9.]+)f, ([0-9.]+)f\) \}\)\s*\{\s*b\.BoxMinMax\(dywan,", SRC)
        self.assertTrue(stoly); self.assertTrue(all(293.5 <= float(stoly.group(i)) <= 295.5 for i in (2, 4)))
        # the stairs' rail by the balustrades' rule: a post at every pane, the rail red
        schody = SRC[SRC.index("static void Schody("):SRC.index("static void Obrotnica(")]
        self.assertIn("b.Tube(czerwien, new Vector3(StairX0, FFL0 + 1.1f, zr), new Vector3(StairX1, FFL1 + 1.0f, zr), .025f, 8);", schody)
        self.assertIn("b.BoxMinMax(czern, x0 - .02f, x0 + .02f, y0 - Rise, y0 + 1.06f, zr - .02f, zr + .02f);", schody)
        # no white strip up the black box's south-west corner
        self.assertIn("b.BoxMinMax(okladzina, BX0 - .02f, BX0 + Wall + .02f, FFL0 - .02f, Roof, BZ0 - .045f, BZ0 - .02f);", SRC)

if __name__ == "__main__":
    unittest.main()
