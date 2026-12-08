"""Właściciel 8.12.2026 21:40-21:43: "Tu jak jest dworzec ... tam ma być las. Takie drzewa jak się na stajnie jedzie. Tylko na
stajni są blade te drzewa ... Mają wyglądać normalnie. I tak samo tu ma być las. I tą wolną działkę możesz usunąć już";
"park ma być, tak, tylko ma być między parkiem a dworcem ma być las"; "w tym lesie zrób ... kółko na ustawki ... Żeby było
jakieś ścieżki"; "ma być wyjście z parku na dworzec, mają być ścieżki i gdzieś zrób miejsce na ustawki".

Sprawdzane liczbowo (geometria przepisana z C#): las wypełnia kwartał między dworcem a parkiem, działka DB zniknęła z
fundamentu, ścieżka główna zaczyna się w bramie parku i kończy w otworze trawnika dworca przy pasażu pod torami (obok
schodów na peron 2, z dala od słupa), ścieżki boczne do X70 (przystanek U01) i X400, polana z pniami do siedzenia, żadne
drzewo na ścieżce ani na polanie; podłoże jednym kawałkiem bez nakładek; drzewa nie blade (osobny test koloru)."""
import math
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
LAS = (ED / "BraxChampionsLasDworca.cs").read_text(encoding="utf-8")
D2 = (ED / "BraxChampionsD2.cs").read_text(encoding="utf-8")
KOL = (ED / "BraxChampionsD2Kolej.cs").read_text(encoding="utf-8")
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

K = 2.33 / 1.80


def c(name, src=LAS):
    return float(re.search(r"\b%s\s*=\s*(-?[0-9.]+)f?[,;]" % name, src).group(1))


X0, Z0, X1, Z1, Y = c("X0"), c("Z0"), c("X1"), c("Z1"), c("Y")
GATE_X = 235 - 20 / 1.2944444
GATE_HALF = 6.7 / 1.2944444
DWX, SZ, SZB = c("DworzecX"), c("Szer"), c("SzerBoczna")
PX, PZ, PR = c("PolanaX"), c("PolanaZ"), c("PolanaR")


def linia(nazwa):
    body = re.search(r"%s = \{ (.*?) \};" % nazwa, LAS).group(1)
    pts = []
    for a, b in re.findall(r"new Vector2\(([^,]+), ([^)]+)\)", body):
        def v(t):
            t = t.strip()
            return eval(t.replace("f", "").replace("ParkBramaX", str(GATE_X)).replace("DworzecX", str(DWX)).replace("PolanaX", str(PX))
                        .replace("PolanaR", str(PR)).replace("X0", str(X0)).replace("X1", str(X1)).replace("Z0", str(Z0)).replace("Z1", str(Z1)))
        pts.append((v(a), v(b)))
    return pts


GL, ZA, WS, DX = linia("Glowna"), linia("Zachodnia"), linia("Wschodnia"), linia("DoX400")


def do_odcinka(p, a, b):
    ax, az = b[0] - a[0], b[1] - a[1]
    t = max(0.0, min(1.0, ((p[0] - a[0]) * ax + (p[1] - a[1]) * az) / max(1e-9, ax * ax + az * az)))
    return math.hypot(p[0] - a[0] - ax * t, p[1] - a[1] - az * t)


def do_linii(p, l):
    return min(do_odcinka(p, l[i], l[i + 1]) for i in range(len(l) - 1))


def do_sciezki(x, z):
    p = (x, z)
    d = min(do_linii(p, GL) - SZ / 2, do_linii(p, ZA) - SZB / 2, do_linii(p, WS) - SZB / 2, do_linii(p, DX) - SZB / 2)
    if z > Z1 - 6:
        d = min(d, abs(x - GATE_X) - (SZ / 2 + (GATE_HALF - SZ / 2) * (z - (Z1 - 6)) / 6))
    return d


def do_polany(x, z):
    return math.hypot(x - PX, z - PZ) - PR


def drzewo(x, z, zapas=0.0):
    if x < X0 + c("OdChodnika") + zapas or x > X1 - c("OdChodnika") - zapas or z < Z0 + c("OdDworca") + zapas or z > Z1 - c("OdParku") - zapas:
        return False
    return do_sciezki(x, z) > c("OdSciezki") + zapas and do_polany(x, z) > c("OdPolany") + zapas


class Teren(unittest.TestCase):
    def test_kwartal_miedzy_dworcem_a_parkiem(self):
        self.assertEqual(layout.LAS_DWORCA_SITE, (X0, Z0, X1 - X0, round(Z1 - Z0, 1)))
        self.assertEqual(Z0, layout.D2_SITE[1] + layout.D2_SITE[3])                      # the station's site ends at z 204
        self.assertEqual(Z1, layout.PARK_SITE[1])                                        # the park's starts at 273.9
        self.assertEqual((X0, X1), (87.0, 383.0))                                        # the sidewalks of X70 and X400 end here
        self.assertIn(layout.LAS_DWORCA_SITE, layout.MOUTH_CUTS)
        self.assertEqual(layout.LAS_DWORCA_REPLACES, ("DB",))
        lf = (ROOT / "unity-tools/mistrzowie/legacy_foundation.py").read_text(encoding="utf-8")
        self.assertIn("PARK_REPLACES+STACJA_REPLACES+ARENA2_REPLACES+LAS_DWORCA_REPLACES+BANK_REPLACES]", lf)
        self.assertNotIn('"DB"', (ROOT / "unity-tools/mistrzowie/mapa_miasta.py").read_text(encoding="utf-8").split("WOLNE = [", 1)[1].split("]", 1)[0])
        self.assertIn('BraxChampionsFoundation.Optional("las między parkiem a dworcem (ścieżki, polana na ustawki)",()=>BraxChampionsLasDworca.Zbuduj(null));',
                      (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8"))
        # the park itself stays (owner 21:42 "park ma być")
        self.assertIn("BraxChampionsParkCentralny.Zbuduj(null)", (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8"))

    def test_podloze_jednym_kawalkiem(self):
        # the quadtree: 4 m cells from X0, Z0; a cell near an edge splits to 0.25; one quad per leaf, its material by its middle
        self.assertIn("for (float z = Z0; z < Z1 - 1e-3f; z += 4f) for (float x = X0; x < X1 - 1e-3f; x += 4f) Komorka(b, mats, x, z, 4f);", LAS)
        self.assertIn("if (brzeg && s > .33f)", LAS)
        self.assertAlmostEqual((X1 - X0) / 4, 74.0)
        # the ground at the city's level; a collider under all of it (the site is cut out of the foundation)
        self.assertEqual(Y, layout.PAVING_Y)
        self.assertIn('BraxChampionsMeshBatch.Collider(cols, "podłoga lasu"', LAS)
        for slug in ("forrest_ground_03", "brown_mud_02", "pine_bark"):
            self.assertIn('"%s"' % slug, LAS)
            self.assertIn("'%s'" % slug, (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8"))
        # the station's lawn stands 10 cm higher: granite along the edge, open at the path
        self.assertIn("foreach (var (a, e) in new[] { (95f, DworzecX - Szer * .5f), (DworzecX + Szer * .5f, 375f) })", LAS)


class Sciezki(unittest.TestCase):
    def test_z_parku_na_dworzec(self):
        self.assertEqual(GL[0], (GATE_X, Z1)); self.assertEqual(GL[-1], (DWX, Z0))
        # at the park's edge the path is the gate's whole width; at the station's edge it is the opening in its lawn
        for x in (GATE_X - GATE_HALF + .05, GATE_X, GATE_X + GATE_HALF - .05):
            self.assertLess(do_sciezki(x, Z1 - .01), 0)
        self.assertGreater(do_sciezki(GATE_X - GATE_HALF - .3, Z1 - .01), 0)
        x0 = 235 + c("LasPrzejscieX0", D2); x1 = 235 + c("LasPrzejscieX1", D2)
        self.assertEqual((x0, x1), (DWX - SZ / 2, DWX + SZ / 2))
        for x in (x0 + .05, DWX, x1 - .05):
            self.assertLess(do_sciezki(x, Z0 + .01), 0)
        # no break: every 0.5 m along the main path is path
        for (a, b) in zip(GL, GL[1:]):
            n = int(math.hypot(b[0] - a[0], b[1] - a[1]) / .5) + 1
            for i in range(n + 1):
                t = i / n; self.assertLess(do_sciezki(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t), 0)
        # in the station: the walk from the arcade (.30) down to the forest (.16), west of platform 2's stair, clear of the column
        self.assertIn("Q(walk,new Vector3(LasPrzejscieX0,WalkY,DeckZ1+.6f),new Vector3(LasPrzejscieX1,WalkY,DeckZ1+.6f),new Vector3(LasPrzejscieX1,LasY,SiteZ1),new Vector3(LasPrzejscieX0,LasY,SiteZ1),Vector3.up);", D2)
        self.assertIn("Flat(lawn,PlatX0,LasPrzejscieX0,DeckZ1+.6f,SiteZ1,LawnY);Flat(lawn,LasPrzejscieX1,TermX1,DeckZ1+.6f,SiteZ1,LawnY);", D2)
        self.assertNotIn("Flat(lawn,PlatX0,TermX1,DeckZ1+.6f,SiteZ1,LawnY);", D2)
        self.assertEqual(c("LasY", D2), Y)
        self.assertIn("float xb=xa-7f;", KOL)                                           # the stair's foot at x -7
        self.assertLess(c("LasPrzejscieX1", D2), -7.0)
        # the frames' columns (D 1.0): the one at -8 (moved out of the access zone) is not in the walk's way
        self.assertIn("foreach(float xa in Accesses){float a=xa-8f,b=xa+11f;if(x>a&&x<b)x=x-a<b-x?a:b;}", KOL)
        self.assertTrue(c("LasPrzejscieX1", D2) < -8 - .5 or c("LasPrzejscieX0", D2) > -8 + .5)
        # the arcade's walk reaches the deck's north edge + .6 there
        self.assertIn('Ground(walk,-ArmX-LaneHalf,BusX0,DeckZ0-2.1f,DeckZ1+.6f,WalkY,"pasaż pod torami");', D2)
        self.assertGreater(c("LasPrzejscieX0", D2), -c("ArmX", D2) - c("LaneHalf", D2))
        # the slope: 14 cm over 4 m
        self.assertLess((.30 - .16) / 4, .05)

    def test_boczne_do_ulic_i_polana(self):
        self.assertEqual(ZA[0][0], X0); self.assertEqual(DX[-1][0], X1)
        self.assertLess(abs(ZA[0][1] - 240), 6)                                          # beside the bus stop U01 (X70, z 240)
        self.assertIn('("U01", 70, 240, \'z\')', (ED / "BraxChampionsZOsiedla.cs").read_text(encoding="utf-8"))
        # the side paths join the main one; the east one reaches the clearing, the clearing the X400 path
        self.assertLess(do_linii(ZA[-1], GL) - SZ / 2, 0); self.assertLess(do_linii(WS[0], GL) - SZ / 2, 0)
        self.assertLess(do_polany(*WS[-1]), 0); self.assertLess(do_polany(*DX[0]), 0)
        # the clearing: 31 m across in the world, in the forest (clear of the site's edges by its trees)
        self.assertGreater(2 * PR * K, 30)
        self.assertGreater(PX - PR, 222 + 20); self.assertLess(PX + PR, X1 - 20)
        self.assertGreater(PZ - PR, Z0 + 15); self.assertLess(PZ + PR, Z1 - 15)


class Drzewa(unittest.TestCase):
    def test_rozstaw(self):
        import random
        rnd = random.Random(1); n = 0; on_path = 0
        g = c("Oczko")
        gx = X0 + 1
        while gx < X1:
            gz = Z0 + 1
            while gz < Z1:
                x, z = gx + rnd.uniform(-.42, .42) * g, gz + rnd.uniform(-.42, .42) * g
                if drzewo(x, z) and rnd.random() < c("Gestosc"):
                    n += 1
                    if do_sciezki(x, z) < 0 or do_polany(x, z) < 0: on_path += 1
                gz += g
            gx += g
        self.assertEqual(on_path, 0)
        # a real forest: some 650-800 grown trees on 2.07 ha of plan (3.5 ha of the world)
        self.assertGreater(n, 600); self.assertLess(n, 900)
        # the same cards, atlas and (not pale) material as the way to the stable
        self.assertIn("var mat = L.Wspolny();", LAS)
        self.assertIn("var ka = L.Karty[d.karta];", LAS)
        self.assertIn("cc.radius = Mathf.Max(.14f, .22f * d.skala) * K;", LAS)

    def test_pnie_na_polanie(self):
        self.assertEqual(c("Pnie"), 8)
        seats = 0
        for i in range(8):
            a = (i + .5) * math.pi * 2 / 8
            x, z = PX + math.cos(a) * (PR - 1.4), PZ + math.sin(a) * (PR - 1.4)
            if abs(do_sciezki(x, z)) < 2.2 or do_sciezki(x, z) < 0: continue
            seats += 1
            # the log (3.2 m) inside the ring and on the clearing's earth
            for s in (-1, 1):
                ex, ez = x - math.sin(a) * 1.6 * s, z + math.cos(a) * 1.6 * s
                self.assertLess(do_polany(ex, ez), -.3)
        self.assertGreaterEqual(seats, 6)
        self.assertIn('var bs = s.AddComponent<BraxSeat>(); bs.label = "PIEŃ";', LAS)
        self.assertIn('var s = new GameObject("Siedzisko: PIEŃ");', LAS)


if __name__ == "__main__":
    unittest.main()
