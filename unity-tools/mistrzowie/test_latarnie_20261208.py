"""Właściciel 8.12.2026 22:03: "Na pewno trzeba uwzględnić tak, latarnie światła, znaki na ulicach."; 22:07: "Tak działające
latarnie bo noc potem też zrobimy tak samo w lesie przy ścieżkach i tam gdzie ustawki".

Sprawdzane liczbowo: latarnie stoją na każdej ulicy po obu stronach na chodniku (0.7 od krawężnika), z dala od przejść, przystanków,
zjazdów i środka skrzyżowań, wysięgnik nad jezdnię; narożne na łukach krawężników; w lesie wzdłuż ścieżek i wokół polany, nie
na ścieżce i nie w drzewie. Działające: każda latarnia ma prawdziwe światło, wyłączone w dzień, zapalane nocą przez
BraxChampionsLatarnie (Ciemnosc z cyklu nocy albo słońce), klosze w nocy świecą; to samo dla latarń promenady i latarń z osiedla
(park, oba osiedla). Nic tu nie było uruchomione w Unity ani na telefonie."""
import math
import re
import sys
import unittest
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "unity-tools/mistrzowie"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
RT = ROOT / "unity-city/Assets/Mistrzowie"
sys.path.insert(0, str(TOOLS))
import layout as L  # noqa: E402
import latarnie_ulic as LU  # noqa: E402

BUD = (ED / "BraxChampionsLatarnieBudowa.cs").read_text(encoding="utf-8")
RUN = (RT / "BraxChampionsLatarnie.cs").read_text(encoding="utf-8")
INF = (ED / "BraxChampionsInfrastructure.cs").read_text(encoding="utf-8")
LAS = (ED / "BraxChampionsLasDworca.cs").read_text(encoding="utf-8")
PROM = (ED / "BraxChampionsPromenadeFurniture.cs").read_text(encoding="utf-8")
PARK = (ED / "BraxChampionsPromenadeParking.cs").read_text(encoding="utf-8")
ZONES = (ED / "BraxChampionsPromenadeZones.cs").read_text(encoding="utf-8")
ZOS = (ED / "BraxChampionsZOsiedla.cs").read_text(encoding="utf-8")
GEN = (TOOLS / "build_infrastructure.py").read_text(encoding="utf-8")


def c(name, src):
    return float(re.search(r"\b%s\s*=\s*(-?[0-9.]+)f?[,;]" % name, src).group(1))


class LatarnieUlic(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.cr = LU.crossings_from_layout()
        cls.l = [x for x in LU.street_lamps(cls.cr) if x['kind'] == 'ulica']

    def test_generator_zapisuje_latarnie(self):
        self.assertIn("street_lamp_list=street_lamps(crossings,ground.JUNCTION_CORNERS,ground.zone)", GEN)
        self.assertIn("streetLamps=street_lamp_list", GEN)
        self.assertIn("streetLamps=len(street_lamp_list)", GEN)

    def test_ta_sama_lista_przejsc(self):
        # the test's crossings are the generator's (junctions +-22, platforms +25, extra)
        self.assertIn("for _,x,z,axis in TRAM_STOPS:crossings.append((x+25 if axis=='x' else x,z+25 if axis=='z' else z,axis))", GEN)
        self.assertIn("crossings.extend(EXTRA_CROSSINGS)", GEN)
        self.assertEqual(len(self.cr), 69)                 # the 69 zebras of the 8.12 road audit

    def test_kazda_ulica_po_obu_stronach(self):
        self.assertGreater(len(self.l), 520)
        strony = defaultdict(int)
        for x in self.l:
            if x['dx']:
                strony[('z', round(x['x'] + x['dx'] * LU.LAMP_OFF), x['dx'])] += 1
            else:
                strony[('x', round(x['z'] + x['dz'] * LU.LAMP_OFF), x['dz'])] += 1
        for a in L.X_ROADS:
            for s in (-1, 1):
                self.assertGreater(strony[('z', a, s)], 25, (a, s))
        for a in L.Z_ROADS:
            for s in (-1, 1):
                self.assertGreater(strony[('x', a, s)], 25, (a, s))

    def test_na_chodniku_wysiegnik_nad_jezdnie(self):
        for x in self.l:
            if x['dx']:
                os_ = x['x'] + x['dx'] * LU.LAMP_OFF
                self.assertIn(round(os_, 3), [float(a) for a in L.X_ROADS])
                self.assertEqual(abs(x['dx']), 1)
                self.assertTrue(-70 <= x['z'] <= 935)
            else:
                os_ = x['z'] + x['dz'] * LU.LAMP_OFF
                self.assertIn(round(os_, 3), [float(a) for a in L.Z_ROADS])
                self.assertTrue(70 <= x['x'] <= 1130)
        # the foot 0.72 from the kerb's back (10.18) and far inside the 17 m sidewalk; the arm ends over the outer lane
        self.assertTrue(10.18 + .5 < LU.LAMP_OFF < 17 - 5)
        wys = c("Wysiegnik", BUD)
        self.assertTrue(LU.LAMP_OFF - wys - c("Glowa", BUD) < 10 - .3)

    def test_z_dala_od_przejsc_przystankow_zjazdow_skrzyzowan(self):
        for x in self.l:
            axis = 'z' if x['dx'] else 'x'
            fixed = round(x['x'] + x['dx'] * LU.LAMP_OFF, 3) if axis == 'z' else round(x['z'] + x['dz'] * LU.LAMP_OFF, 3)
            along = x['z'] if axis == 'z' else x['x']
            for a, b, ax in self.cr:
                if ax == axis and abs((a if axis == 'z' else b) - fixed) < 1e-6:
                    self.assertGreaterEqual(abs((b if axis == 'z' else a) - along), LU.CROSS_CLEAR - 1e-6)
            for _, a, b, ax in L.BUS_STOPS:
                if ax == axis and abs((a if axis == 'z' else b) - fixed) < 1e-6:
                    self.assertGreaterEqual(abs((b if axis == 'z' else a) - along), LU.BUS_CLEAR - 1e-6)
            for _, a, b, cc, d in L.DRIVE_MOUTHS:
                self.assertGreaterEqual(LU._segment_distance(x['x'], x['z'], a, b, cc, d), LU.MOUTH_CLEAR - 1e-6)
            cross = L.Z_ROADS if axis == 'z' else L.X_ROADS
            self.assertGreaterEqual(min(abs(along - q) for q in cross), LU.LAMP_JUNCTION - 1e-6)

    def test_odstepy_na_jednej_stronie(self):
        strony = defaultdict(list)
        for x in self.l:
            key = ('z', x['x']) if x['dx'] else ('x', x['z'])
            strony[key].append(x['z'] if x['dx'] else x['x'])
        for k, v in strony.items():
            v.sort()
            for p, q in zip(v, v[1:]):
                self.assertGreaterEqual(q - p, LU.LAMP_STEP - 2 * LU.SHIFT_MAX - 1e-6, k)
        self.assertEqual(LU.LAMP_STEP, 26.0)          # ~34 m on a side, ~17 m between lamps of both sides

    def test_naroznik_w_cwiartce_chodnika(self):
        corners = [(800, 330, 1, 1, None), (400, 650, -1, 1, None)]
        n = [x for x in LU.street_lamps(self.cr, corners) if x['kind'] == 'naroznik']
        self.assertEqual(len(n), 2)
        for x, (X, Z, sx, sz, _) in zip(n, corners):
            cx, cz = X + sx * 16, Z + sz * 16
            d = math.hypot(x['x'] - cx, x['z'] - cz)
            self.assertAlmostEqual(d, LU.CORNER_IN, places=2)
            self.assertLess(d, 6 - .18 - 1.5)            # inside the arc kerb (R 6, 18 cm stone), 1.5 clear of it
            self.assertGreater(x['dx'] * -sx, 0)          # the arm towards the junction
            self.assertGreater(x['dz'] * -sz, 0)


class Dzialajace(unittest.TestCase):
    def test_swiatlo_kazdej_latarni_nocą(self):
        self.assertIn("l.type = LightType.Point", BUD)
        self.assertIn("l.renderMode = LightRenderMode.ForceVertex", BUD)     # CityStaticPBR's four vertex-light slots
        self.assertIn("l.shadows = LightShadows.None", BUD)
        self.assertIn("o.SetActive(false); Swiatla++;", BUD)                 # dark by day
        self.assertEqual((c("ZasiegUlica", BUD), c("MocUlica", BUD)), (22.0, 2.6))
        self.assertEqual((c("ZasiegPark", BUD), c("MocPark", BUD)), (14.0, 1.7))

    def test_wlacznik_noc(self):
        self.assertIn("public static float Ciemnosc = -1f;", RUN)
        self.assertIn("if (Ciemnosc >= 0f) nocTeraz = Ciemnosc >= .5f;", RUN)
        self.assertIn("nocTeraz = s && s.isActiveAndEnabled && (s.intensity < .3f || s.transform.forward.y > -.06f);", RUN)
        self.assertIn("foreach (var s in swiatla) if (s && s.activeSelf != swieci) s.SetActive(swieci);", RUN)
        self.assertIn("Material z = swieci ? dzien : noc, na = swieci ? noc : dzien;", RUN)
        self.assertNotIn("PlayerPrefs", RUN)
        # the night LED glows, the day one does not
        self.assertRegex(BUD, r'LedDzien = BraxChampionsHarbour\.Surface\("latarnia_led_dzien", new Color\([^)]*\), \.34f, 0f\);')
        self.assertIn('LedNoc = BraxChampionsHarbour.Surface("latarnia_led_noc", new Color(1f, .97f, .90f), .34f, 0f, new Color(3.4f, 3.0f, 2.4f));', BUD)

    def test_ulice_z_infrastruktury(self):
        self.assertIn("public StreetLamp[] streetLamps;", INF)
        self.assertIn('BraxChampionsLatarnieBudowa.Ulice(root,d.streetLamps)', INF)
        self.assertIn('DO POPRAWKI LATARNIE: Infrastructure.json bez latarni ulicznych', INF)
        self.assertEqual(c("Kwadrat", BUD), 200.0)
        self.assertIn("Grupa(g.gameObject, lista, true);", BUD)

    def test_wymiary_latarni(self):
        K = 2.33 / 1.80
        self.assertAlmostEqual(c("Wys", BUD) * K, 9.06, places=1)          # 9 m street pole
        self.assertAlmostEqual(c("WysParkowa", BUD) * K, 4.66, places=1)   # 4.7 m park lamp

    def test_promenada_i_osiedle(self):
        self.assertIn('l.Add(b+Vector3.up*5.0f);', PROM)
        self.assertIn('LampLights(m,root,"Promenada");', PROM)
        self.assertIn('BraxChampionsPromenadeFurniture.LampLights(m,g,p.id);', PARK)
        self.assertIn('BraxChampionsPromenadeFurniture.LampLights(m,g,z.id);', ZONES)
        for tag in ("PARK_CENTRALNY", "OSIEDLE_POLNOC", "OSIEDLE_MORZE"):
            self.assertIn('BraxChampionsLatarnieBudowa.ZOsiedla(g, "%s")' % tag, ZOS)
        self.assertIn('t.name == "street_lamp_01"', BUD)
        self.assertIn('m.name.Contains("klosz latarni")', BUD)


class LatarnieLasu(unittest.TestCase):
    """The forest's lamps worked out as BraxChampionsLasDworca.Latarnie() does (constants and lines read from C#)."""
    @classmethod
    def setUpClass(cls):
        import test_las_dworca_20261208 as T
        cls.T = T
        GL, ZA, WS, DX = T.GL, T.ZA, T.WS, T.DX
        co, od, pr = c("LampaCo", LAS), c("LampaOdKrawedzi", LAS), T.PR + .9
        brzeg = c("LampaOdBrzegu", LAS)

        def dsc(p):
            return min(T.do_linii(p, GL) - T.SZ / 2, T.do_linii(p, ZA) - T.SZB / 2, T.do_linii(p, WS) - T.SZB / 2, T.do_linii(p, DX) - T.SZB / 2)

        def dpol(p):
            return math.hypot(p[0] - T.PX, p[1] - T.PZ) - T.PR
        cls.dsc, cls.dpol = staticmethod(dsc), staticmethod(dpol)
        l = []

        def wolne(p):
            if p[0] < T.X0 + brzeg or p[0] > T.X1 - brzeg or p[1] < T.Z0 + brzeg or p[1] > T.Z1 - brzeg:
                return False
            if dsc(p) < .35 or dpol(p) < 1:
                return False
            return all((q[0] - p[0]) ** 2 + (q[1] - p[1]) ** 2 >= 36 for q in l)
        for lin, pol in [(GL, T.SZ / 2), (ZA, T.SZB / 2), (WS, T.SZB / 2), (DX, T.SZB / 2)]:
            prz, nast, st = 0.0, co / 2, 1
            for i in range(len(lin) - 1):
                a, b = lin[i], lin[i + 1]
                d = math.dist(a, b)
                t = ((b[0] - a[0]) / d, (b[1] - a[1]) / d)
                n = (-t[1], t[0])
                while nast <= prz + d:
                    s = nast - prz
                    p = (a[0] + t[0] * s + n[0] * st * (pol + od), a[1] + t[1] * s + n[1] * st * (pol + od))
                    if wolne(p):
                        l.append(p)
                    st, nast = -st, nast + co
                prz += d
        cls.sciezki = len(l)
        for k in range(4):
            a = math.radians(45 + 90 * k)
            p = (T.PX + math.cos(a) * pr, T.PZ + math.sin(a) * pr)
            if dsc(p) > .6:
                l.append(p)
        cls.l = l

    def test_kod_jak_tu(self):
        self.assertIn("public const float LampaCo = 12f, LampaOdKrawedzi = .75f, LampaPolanaR = PolanaR + .9f, LampaOdDrzewa = 1.5f, LampaOdBrzegu = 2f;", LAS)
        self.assertIn("float a = (45f + 90f * k) * Mathf.Deg2Rad;", LAS)
        self.assertIn("&& !PrzyLatarni(x, z);", LAS)
        self.assertIn("BraxChampionsLatarnieBudowa.Parkowa(lb, cols, p.x, p.y, Y)", LAS)
        self.assertIn("BraxChampionsLatarnieBudowa.Grupa(lg.gameObject, lista, true);", LAS)

    def test_wzdluz_sciezek_i_wokol_polany(self):
        self.assertGreaterEqual(self.sciezki, 24)
        self.assertEqual(len(self.l) - self.sciezki, 4)               # the clearing for the ustawki: four round it
        for p in self.l:
            self.assertGreater(self.dsc(p), .35)                       # never on a path
        for p in self.l[:self.sciezki]:
            self.assertLess(self.dsc(p), 1.0)                          # beside its path, lighting it
        for p in self.l[self.sciezki:]:
            self.assertAlmostEqual(self.dpol(p), .9, places=3)          # just outside the clearing's ring
        for i, p in enumerate(self.l):
            for q in self.l[i + 1:]:
                self.assertGreaterEqual(math.dist(p, q), 6 - 1e-6)


if __name__ == "__main__":
    unittest.main()
