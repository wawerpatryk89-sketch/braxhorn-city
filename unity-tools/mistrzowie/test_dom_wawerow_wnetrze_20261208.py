"""Właściciel 8.12.2026 20:26: "Domy potem sprawdź wszystkie wyposażenie i zrób użytkowy dom Wawrów wszystkie domy mają być
funkcjonalne i urzytkowe"; 20:35: "te domu mają pięknie wyglądać w środku i zewnątrz trawskiem tekstury działające telewizory";
20:36: "Prawdziwe tekstury miało być".

Dom rodziny Wawerów: pusta w środku bryła z osiedla ("pokój za szybą") staje się domem - puste ściany z otworami okien i
drzwi, parter (salon, kuchnia z jadalnią, hol, WC), schody, poddasze (kącik rodzinny, sypialnia rodziców, pokój dzieci,
łazienka), działające telewizory, łóżka do leżenia, drzwi otwierane, prawdziwe tekstury, trawa 3D na działce. Sprawdzane
liczbowo: otwory = okna osiedla, ściany wokół otworów bez dziur i nakładek, wysokość nad głową na schodach i na poddaszu,
drzwi pod skosem, sufit poddasza pod dachem, komin w dachu."""
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
WN = (ED / "BraxChampionsDomWawerowWnetrze.cs").read_text(encoding="utf-8")
DOM = (ED / "BraxChampionsDomWawerow.cs").read_text(encoding="utf-8")
HOUSE = DOM.split("static void DomWawerowBezDzialki()", 1)[1].split("public static Transform WzgorzeWawerowDlaMiasta", 1)[0]
HILL = DOM.split("public static Transform WzgorzeWawerowDlaMiasta", 1)[1].split("public static class BraxChampionsDomWawerow", 1)[0]
ELEW = (ROOT / "unity-city/Assets/Editor/Claude/BraxClaudeOsiedleElewacje.cs").read_text(encoding="utf-8")

TAN = math.tan(math.radians(25))
BRAX = 2.33                      # Brax's height (K = 2.33 / 1.80)


def c(name):
    m = re.search(r"\b%s = (-?[0-9.]+)f" % name, WN)
    return float(m.group(1))


X0, X1, Z0, Z1, T = c("WawX0"), c("WawX1"), c("WawZ0"), c("WawZ1"), c("WawT")
XI0, XI1, ZI0, ZI1, XM = X0 + T, X1 - T, Z0 + T, Z1 - T, (X0 + X1) / 2
FY, CG, FA, KN = c("WawPodloga"), c("WawSufit"), c("WawPoddasze"), c("WawKolanowa")
DH = c("WawDrzwiH")
K = BRAX / 1.80
DHS = c("WawDrzwiSkosH")
SX0, SZ0, SZ1, ST = c("WawSchodyX0"), c("WawSchodyZ0"), c("WawSchodyZ1"), c("WawStopien")
NST = int(re.search(r"public const int WawStopnie = (\d+);", WN).group(1))
SX1 = SX0 - NST * ST


def sufit(x, z):
    """SufitPoddasza"""
    return KN + TAN * max(0.0, min(x - XI0, XI1 - x, z - ZI0, ZI1 - z))


def dach(x, z):
    """the outer roof (WawerHouse: eaves at 5.6, 55 cm overhang, 25 degrees)"""
    rx0, rx1, rz0, rz1 = X0 - .55, X1 + .55, Z0 - .55, Z1 + .55
    return 5.6 + TAN * min(x - rx0, rx1 - x, z - rz0, rz1 - z)


def vecs(name):
    body = re.search(r"%s = \{(.*?)\};" % name, WN, re.S).group(1)
    return [tuple(float(v) for v in m) for m in re.findall(r"new Vector4\((-?[0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\)", body)]


def pelne(a0, a1, y0, y1, otw):
    """PelneCzesci"""
    cuts = sorted({a0, a1, *[min(max(o[0], a0), a1) for o in otw], *[min(max(o[1], a0), a1) for o in otw]})
    out = []
    for u0, u1 in zip(cuts, cuts[1:]):
        if u1 - u0 < .005:
            continue
        nad = sorted([o for o in otw if o[0] <= u0 + .001 and o[1] >= u1 - .001], key=lambda o: o[2])
        cur = y0
        for o in nad:
            if o[2] > cur + .005:
                out.append((u0, u1, cur, min(o[2], y1)))
            cur = max(cur, o[3])
        if y1 > cur + .005:
            out.append((u0, u1, cur, y1))
    return out


def otwory(v):
    return [(m - w / 2, m + w / 2, h - hh / 2, h + hh / 2) for m, w, h, hh in v]


class Sciany(unittest.TestCase):
    def test_otwory_to_okna_osiedla(self):
        okna = re.findall(r"\(new Vector3\((x0|x1|-?[0-9.]+f), ([0-9.]+)f, (z1|[0-9.]+f)\), [RLF], ([0-9.]+)f, ([0-9.]+)f\)", ELEW.split("static void ElewacjaWawer()", 1)[1])
        self.assertEqual(len(okna), 12)
        front, tyl, pn = vecs("WawOknaFront"), vecs("WawOknaTyl"), vecs("WawOknaPolnoc")
        for x, y, z, w, h in okna:
            y, w, h = float(y), float(w), float(h)
            if x == "x1":
                self.assertIn((float(z.rstrip("f")), w, y, h), front)
            elif x == "x0":
                self.assertIn((float(z.rstrip("f")), w, y, h), tyl)
            else:
                self.assertIn((float(x.rstrip("f")), w, y, h), pn)
        self.assertIn((64.6, 1.5, 1.75, 1.4), front)                    # the awning's window (no surround: WawerHouse only)
        self.assertEqual(len(front) + len(tyl) + len(pn), 15)
        # and every one of them gets its frame and glass in WawerHouse's Window(): the same middles
        for z in (53.6, 56.2, 58.8, 64.6, 55.8, 60.0, 64.8):
            self.assertIn("%g" % z, HOUSE)

    def test_sciany_bez_dziur_i_nakladek(self):
        for a0, a1, otw in ((Z0, Z1, otwory(vecs("WawOknaFront")) + otwory([(61.55, 1.2, 1.7, 2.6)])), (Z0, Z1, otwory(vecs("WawOknaTyl")) + [(57.75, 58.95, 3.42, 5.52)]), (XI0, XI1, otwory(vecs("WawOknaPolnoc")))):
            czesci = pelne(a0, a1, .4, 5.6, otw)
            pole = sum((u1 - u0) * (y1 - y0) for u0, u1, y0, y1 in czesci)
            dziury = sum((o[1] - o[0]) * (o[3] - o[2]) for o in otw)
            self.assertAlmostEqual(pole + dziury, (a1 - a0) * 5.2, places=6)
            for u0, u1, y0, y1 in czesci:                                 # no part covers an opening
                for o in otw:
                    self.assertFalse(u0 < o[1] - 1e-6 and u1 > o[0] + 1e-6 and y0 < o[3] - 1e-6 and y1 > o[2] + 1e-6, ((u0, u1, y0, y1), o))
        self.assertIn("ScianyWawerow(peach);", HOUSE)
        self.assertIn("WawBalkonZ0 = 57.75f, WawBalkonZ1 = 58.95f, WawBalkonY0 = 3.42f, WawBalkonY1 = 5.52f;", ELEW)
        self.assertIn("WawSciana1, WawOtworyOgrodu()", WN)
        self.assertIn("Pasy(false, WawXi0, 1f, WawZi0, WawZi1, WawOtworyOgrodu());", WN)
        self.assertIn("foreach (var o in Otwory(WawOknaTyl)) Collider(", WN)
        self.assertNotIn("foreach (var o in WawOtworyOgrodu()) Collider(", WN)
        self.assertGreater((5.52 - 3.42 - .012) * K, BRAX + .30)
        self.assertNotIn("BoxMinMax(peach, x0, x1, yb + .1f, yE, z0, z1, true);", HOUSE)
        # the door's opening: 1.2 x 2.6 m on the threshold (0.4), its middle on the drive's axis
        self.assertIn("public static readonly Vector4 WawDrzwiFront = new Vector4(61.55f, 1.2f, WawSciana0 + 1.3f, 2.6f);", WN)
        self.assertIn('BraxChampionsInteriorDoor.Single("DOM_WAWEROW_DRZWI_WEJSCIOWE", "DOM WAWERÓW | drzwi wejściowe (orzech)", false, WawX1 - WawT * .5f, drzwi.x, drzwi.y, WawSciana0, 2.6f, wOrzech, wChrom, .06f);', WN)

    def test_prawdziwe_okna_i_tekstury_bryly(self):
        self.assertIn("var glass = GlassClear;", HOUSE)
        self.assertNotIn("Glass;", HOUSE.replace("GlassClear;", ""))
        self.assertIn("OBox(glass, c - n * .06f, new Vector3(w - 2f * fw, h - 2f * fw, .012f), yaw);", HOUSE)
        # no flat colour left on the house: every Plain(...) became a scan (kept under the estate's names for ElewacjaWawer)
        self.assertNotIn("Plain(", HOUSE)
        for slug in ("smoked_walnut_veneer", "granite_tile", "medieval_red_brick", "oak_wood_planks", "hessian_230", "brushed_concrete"):
            self.assertIn('"%s"' % slug, HOUSE)
        slugs = (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8")
        for slug in ("smoked_walnut_veneer", "granite_tile", "medieval_red_brick", "oak_wood_planks", "hessian_230", "brushed_concrete",
                     "herringbone_parquet", "beige_wall_001", "large_floor_tiles_02", "long_white_tiles"):
            self.assertIn("'%s'" % slug, slugs)
        self.assertIn('Prawdziwa("okleina orzech (okna, drzwi, rynny)"', HOUSE)
        self.assertIn('var brown = Plain("okleina orzech (okna, drzwi, rynny)"', ELEW)        # the estate's facade asks by this name

    def test_podbitka_tylko_pod_okapem_komin_w_dachu(self):
        self.assertNotIn("BoxMinMax(soffit, rx0, rx1, yE - .06f, yE, rz0, rz1, false, true);", HOUSE)
        # the chimney over the roof: its foot (yE + 1.6) in the roof's thickness, never in the open air under the eaves
        stopa = 5.6 + 1.6
        for x in (-31.9, -31.2):
            for z in (55.2, 55.9):
                self.assertLess(stopa, dach(x, z))
        self.assertIn("BoxMinMax(brick, -31.9f, -31.2f, yE + 1.6f, yR + 1.0f, 55.2f, 55.9f, false);", HOUSE)
        # ... and inside it comes down through the attic to its floor as a brick stack 1 cm wider (no seam, no flicker), its
        # top just over the hipped ceiling (above the ceiling's highest point over it, under the roof's lowest)
        self.assertIn("public const float WawKominX0 = -31.9f, WawKominX1 = -31.2f, WawKominZ0 = 55.2f, WawKominZ1 = 55.9f;", WN)
        self.assertIn("W.MM(wCegla, kx0, kx1, WawPoddasze, ktop, kz0, kz1, true);", WN)
        ktop = max(sufit(x, z) for x in (-31.91, -31.19) for z in (55.19, 55.91)) + .02
        self.assertGreater(ktop, max(sufit(x, z) for x in (-31.91, -31.19) for z in (55.19, 55.91)))
        self.assertLess(ktop - min(dach(x, z) for x in (-31.9, -31.2) for z in (55.2, 55.9)), .05)
        self.assertGreater(min(dach(x, z) for x in (-31.9, -31.2) for z in (55.2, 55.9)), stopa)
        # the family corner's sofa (back at z 56.16) clear of the stack (55.91)
        self.assertIn('BraxKatalog.Sofa(wCtx, new Vector3(-31.0f, yk, 57.14f), Vector3.forward, 2.4f, 1, "sofa");', WN)
        self.assertGreater(57.14 - .98, 55.91 + .2)
        self.assertIn('BraxKatalog.CoffeeTable(wCtx, new Vector3(-31.0f, yk, 58.37f), Vector3.forward, 1.1f, .44f);', WN)
        self.assertGreater(58.37 - .44 - 57.14, .78)
        self.assertGreater(59.16 - 58.37, .78)

    def test_sufit_poddasza_pod_dachem(self):
        for i in range(41):
            for j in range(57):
                x, z = XI0 + i * (XI1 - XI0) / 40, ZI0 + j * (ZI1 - ZI0) / 56
                self.assertGreater(dach(x, z) - sufit(x, z), .25, (x, z))
        self.assertAlmostEqual(sufit(XM, 59.0), KN + 4.75 * TAN, places=6)
        self.assertGreater(KN - FA, 2.2)                                   # the knee walls


class Wnetrze(unittest.TestCase):
    def test_schody(self):
        r = (FA - FY) / (NST + 1)
        self.assertLess(r, .18); self.assertEqual(ST, .28); self.assertAlmostEqual(SX1, -34.08, places=6)
        # the slab's opening is over the whole run, so on any step the head is clear; before the first step 2.4 m
        self.assertIn("W.MM(m, WawXi0, sx0, y0, y1, sz0, sz1, kol); W.MM(m, sx1, WawXi1, y0, y1, sz0, sz1, kol);", WN)
        self.assertGreater(CG - FY, BRAX + .4)
        # at the top and on the landing beside it the hipped ceiling is over Brax's head
        for x in (SX1 - .1, SX1 - .6, XI0 + .45):
            for z in (SZ0 + .1, (SZ0 + SZ1) / 2, SZ1 - .1):
                self.assertGreater(sufit(x, z) - FA, BRAX + .1, (x, z))
        for i in range(NST):                                                # every step's head under the attic's ceiling
            x = SX0 - (i + .5) * ST
            self.assertGreater(sufit(x, (SZ0 + SZ1) / 2), FY + (i + 1) * r + BRAX + .2)
        self.assertIn("new Vector3(z1 - z0, .12f, Vector3.Distance(hi, low)), ramp);", WN)
        self.assertNotIn("new Vector3(len, 2.1f, .1f), q", WN)
        self.assertIn("W.KolizjaMM(xb - WawStopien, xb, yb, yb + rise / WawStopnie + 2.1f, z1 - .03f, z1 + .07f);", WN)
        self.assertIn("Plyta(wDeski, WawPoddasze - .02f, WawPoddasze, true);", WN)
        self.assertGreater((SX1 - XI0 - .015) * K, 1.40)
        self.assertLess(math.degrees(math.atan2(FA - FY, SX0 - SX1)), 48)
        self.assertLess(r * K, .36)

    def test_kolizje_skosow(self):
        self.assertIn("shell.AddComponent<MeshCollider>().sharedMesh = mesh;", WN)
        points = [(XI0, ZI0), (XI1, ZI0), (XI1, ZI1), (XI0, ZI1), (XM, ZI0 + 4.75), (XM, ZI1 - 4.75)]
        self.assertIn("mesh.vertices = new[] { A, B, C, D, R0, R1 };", WN)
        ii = [int(i) for i in re.search(r"mesh.triangles = new\[\] \{ ([0-9, ]+) \}", WN).group(1).split(",")]
        self.assertEqual(len(ii),18)
        area = 0
        for a,b,c in zip(ii[::3], ii[1::3], ii[2::3]):
            x,z = points[a]
            u,v = points[b]
            m,n = points[c]
            proj = (u-x)*(n-z) - (m-x)*(v-z)
            self.assertGreater(proj,0)  # interior-facing downward normal
            area += .5*proj
            self.assertAlmostEqual(sufit((x+u+m)/3,(z+v+n)/3), (sufit(x,z)+sufit(u,v)+sufit(m,n))/3)
        self.assertAlmostEqual(area, (XI1-XI0)*(ZI1-ZI0))

    def test_drzwi_poddasza_pod_skosem(self):
        body = WN.split("static void Przegrody()", 1)[1].split("static GameObject ModelMiasta", 1)[0]
        calls = re.findall(r"Przegroda\((true|false), (Waw\w+), [^;]*?, (true|false)((?:, new Vector2\(-?[0-9.]+f, -?[0-9.]+f\))*)\);", body)
        self.assertEqual(len(calls), 5)
        n = 0
        skosy = 0
        for along_x, plane, attic, doors in calls:
            p = {"WawP1Z": 63.6, "WawP2X": -29.3, "WawAZ": 59.3, "WawBX": -29.9, "WawCZ": 62.6}[plane]
            self.assertIn("const float WawP1Z = 63.6f, WawP2X = -29.3f, WawAZ = 59.3f, WawBX = -29.9f, WawCZ = 62.6f;", WN)
            for d0, d1 in re.findall(r"new Vector2\((-?[0-9.]+)f, (-?[0-9.]+)f\)", doors):
                d0, d1 = float(d0), float(d1); n += 1
                self.assertGreaterEqual(d1 - d0, 1.2 - 1e-6)
                low = (FA if attic == "true" else FY)
                is_low = (d0,d1)==(-27.47,-26.27)
                skosy += int(is_low)
                height = DHS if is_low else DH
                top = low + height + .07
                for u in (d0 - .07, d1 + .07):
                    x, z = (u, p) if along_x == "true" else (p, u)
                    ceil = sufit(x, z) if attic == "true" else CG
                    self.assertGreater(ceil, top + .03, (plane, d0, d1))
                self.assertGreater((height - .012) * K, BRAX + .3)
        self.assertEqual(n, 5)
        self.assertEqual(skosy, 2)
        self.assertIn("Futryna(alongX, plane, d.x, d.y, y0, Swiatlo(d));", WN)
        self.assertIn("dol = y0 + Swiatlo(d);", WN)
        self.assertIn("d.y, y0, Swiatlo(d), wDab", WN)

    def test_pokoje_i_rzeczy(self):
        for piece in ('BraxKatalog.MediaUnit(wCtx,', 'BraxKatalog.Kitchen(wCtx,', 'BraxKatalog.DiningSet(wCtx,', 'BraxKatalog.WcPan(wCtx,',
                      'BraxKatalog.Bed(wCtx, new Vector3(-33.05f, yk, 62.0f), Vector3.right, 1.8f, "łóżko");',
                      'BraxKatalog.Bed(wCtx, new Vector3(-27.63f, yk, 60.95f), Vector3.right, 1.6f, "łóżko");',
                      'BraxKatalog.Wardrobe(wCtx,', 'BraxChampionsMirror.Wall("DOM WAWERÓW łazienka lustro"'):
            self.assertIn(piece, WN)
        self.assertEqual(WN.count("WawPokoje++;"), 7)                        # living, kitchen, WC; landing, parents, children, bathroom
        # four working BRAXHORN TVs (BraxKatalog.Tv -> WorkingScreen -> BraxTelewizor): the living room's on the media unit, three on walls
        self.assertEqual(len(re.findall(r"\n\s+Tv\(new Vector3", WN)), 3)
        self.assertIn("BraxKatalog.Tv(wCtx, wall, f, cale, obraz, false,", WN)
        self.assertIn("tv = r.gameObject.AddComponent<BraxTelewizor>();", (ED / "BraxKatalog.cs").read_text(encoding="utf-8").replace("var tv", "tv"))
        # beds to lie on, every seat counted
        self.assertIn("seat = (p, f, l) => { W.Siedzisko(p, f, l, BraxKatalog.Lezy(l)); WawSiedziska++; }", WN)
        # the furniture under the hipped ceiling: the parents' wardrobe (2.2 m), the chests by the knee walls (0.82 m)
        for x0, x1, z0, z1, h in ((-32.6, -30.8, 59.36, 59.96, 2.2), (-33.3, -31.7, 65.265, 65.735, .82), (-26.235, -25.785, 56.1, 57.3, .82), (-26.235, -25.785, 60.45, 61.45, .82)):
            for x in (x0, x1):
                for z in (z0, z1):
                    self.assertGreater(sufit(x, z), FA + h + .02, (x, z))
        # the shower's glass (2.0 m) by the north knee wall
        self.assertGreater(sufit(-27.2, ZI1 - .015) - FA, 2.0)
        self.assertIn("W.MM(wSzklo, -28.4f, -27.36f, y, y + 2.0f, 64.52f, 64.54f, true);", WN)
        self.assertGreater((27.36 - 26.87)*K - .385, .20)
        self.assertGreater(sufit(-27.36, ZI1 - .015) - FA, 2.0)

    def test_materialy_wnetrza_prawdziwe(self):
        body = WN.split("static void WMaterialy()", 1)[1].split("static void WnetrzeWawerow()", 1)[0]
        self.assertNotIn("Plain(", body); self.assertNotIn("Surface(", body)
        for slug in ('"herringbone_parquet"', '"oak_wood_planks"', '"large_floor_tiles_02"', '"long_white_tiles"', "InteriorPaintSlug"):
            self.assertIn(slug, body)
        self.assertIn("W.Start(wn); W.Wnetrze = true;", WN)                  # interior bake marker: no sun indoors
        self.assertIn('W.Zapisz("mistrzowie_dom_wawerow");', WN)

    def test_wnetrze_wolane_z_domu_i_porazka_nie_kladzie_domu(self):
        self.assertIn("try { WnetrzeWawerow(); }", HOUSE)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI DOM_WAWEROW_WNETRZE "', HOUSE)
        self.assertIn("public static string Meshes => Folder;", DOM)
        self.assertIn('Debug.Log("MISTRZOWIE_DOM_WAWEROW_WNETRZE rooms="', WN)


class Dzialka(unittest.TestCase):
    def test_maska_i_kwiaty_na_plateau(self):
        self.assertIn('Guard("maska ziemi przy domu Wawerów", () => BuildSoilMask());', HILL)
        self.assertNotIn("GrassField(", HILL)
        self.assertIn('Guard("kwiaty na wzgórzu Wawerów", () => FlowerPatches(-wW + .4f, wW - .4f, zB + .4f, zD - .4f));', HILL)
        # the house (built as a part of its own, after the hill) is kept clear: its walls in the hill's frame
        drzwi = float(re.search(r"WawerDrzwiZ = ([0-9.]+)f", DOM).group(1)); front = float(re.search(r"DomFrontZ = ([0-9.]+)f", DOM).group(1))
        self.assertAlmostEqual(52 - drzwi, -9.55, places=6); self.assertAlmostEqual(66 - drzwi, 4.45, places=6)
        self.assertIn("public static float DomX0 => (52f - WawerDrzwiZ - .1f) * K;", DOM)
        self.assertIn("public static float DomX1 => (66f - WawerDrzwiZ + .1f) * K;", DOM)
        self.assertIn("public static float DomTylZ => DomFrontZ + 10f * K;", DOM)
        self.assertIn("Hard(DomX0, DomX1, GanekZ - .9f, DomTylZ + 1.4f * K);", HILL)
        self.assertIn("public static float GanekZ => DomFrontZ - 1.5f * K;", DOM)
        ganek = front - 1.5*K
        self.assertLess(ganek - .9, front - 1.9*K)
        self.assertGreater(front + (10 + 1.4)*K, front + (10 + 1.25)*K)


if __name__ == "__main__":
    unittest.main()
