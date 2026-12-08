"""Właściciel 8.12.2026 02:43: "zrób dogłębny audyt. Posprawdzaj wszystko. Drogi, krawężniki, pasy, wszystko ... Czy wszystko
jest dobrze, czy jest porządek, czy trzeba coś poprawić."
Audyt planu ulic i wygenerowanej infrastruktury. Znalezione i poprawione: linie pasów ruchu biegły przez wszystkie 69 przejść
dla pieszych, linia pasa nachodziła na linię każdej zatoki autobusowej, linia krawędziowa przecinała zatoki, linie osi leżały
pod peronami tramwajowymi. Reszta kontroli (zjazdy, wycięcia, kwartał wolny) jest tu przypięta, żeby porządek został."""
import itertools
import re
import sys
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import layout as L  # noqa: E402

GEN = (HERE / "build_infrastructure.py").read_text(encoding="utf-8")
XR, ZR = L.X_ROADS, L.Z_ROADS


def crossings():
    c = []
    for x in XR:
        for z in ZR:
            if z == -70 and x in [70, 1130]:
                continue
            for along, axis in [(x - 22, 'x'), (x + 22, 'x'), (z - 22, 'z'), (z + 22, 'z')]:
                xx, zz = (along, z) if axis == 'x' else (x, along)
                if 70 <= xx <= 1130 and -70 <= zz <= 935:
                    c.append((xx, zz, axis))
    for _, x, z, axis in L.TRAM_STOPS:
        c.append((x + 25 if axis == 'x' else x, z + 25 if axis == 'z' else z, axis))
    c.extend(L.EXTRA_CROSSINGS)
    return c


def rect(r):
    return (r[0], r[1], r[0] + r[2], r[1] + r[3])


def overlap(a, b):
    w = min(a[2], b[2]) - max(a[0], b[0])
    h = min(a[3], b[3]) - max(a[1], b[1])
    return w * h if w > 0 and h > 0 else 0.0


class Farba(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        # the generator's own helpers, run on the plan's data
        m = re.search(r"LINE_CLEAR=.*?(?=paint_skipped=)", GEN, re.S)
        assert m
        ns = dict(crossings=crossings(), BUS_STOPS=L.BUS_STOPS, TRAM_STOPS=L.TRAM_STOPS)
        exec(m.group(0), ns)
        cls.ns = ns
        cls.cr = ns['crossings']

    def test_generator_uzywa_tych_kontroli(self):
        self.assertIn("if on_crossing(x,z,axis,2.0):paint_skipped['crossing']+=4;continue", GEN)
        self.assertIn("if in_bus_bay(x,z,axis,2.0):paint_skipped['busBay']+=2", GEN)
        self.assertIn("if under_platform(x,z,axis,2.0):paint_skipped['platform']+=2;continue", GEN)
        self.assertIn("if on_crossing(x,z,axis,2.4):paint_skipped['crossing']+=1;continue", GEN)
        self.assertIn("if in_bus_bay(x,z,axis,2.4):paint_skipped['busBay']+=1;continue", GEN)
        self.assertEqual(len(self.cr), 69)

    def kreski(self, krok, przes, pol):
        near = lambda x, z: min(abs(x - a) for a in XR) < 16 and min(abs(z - a) for a in ZR) < 16
        for axis, fixed, start, end in [('z', x, -70, 935) for x in XR] + [('x', z, 70, 1130) for z in ZR]:
            v = start
            while v < end:
                x, z = (fixed, v + przes) if axis == 'z' else (v + przes, fixed)
                if not near(x, z):
                    yield axis, x, z, pol
                v += krok

    def test_zadna_linia_nie_wchodzi_na_przejscie(self):
        ns = self.ns
        zostaje = pominiete = 0
        for seria in (self.kreski(9, 2, 2.0), self.kreski(5, 2.4, 2.4)):
            for axis, x, z, pol in seria:
                if ns['on_crossing'](x, z, axis, pol):
                    pominiete += 1
                    continue
                zostaje += 1
                for a, b, ax in self.cr:
                    if ax != axis:
                        continue
                    if (axis == 'x' and abs(z - b) < 1e-6) or (axis == 'z' and abs(x - a) < 1e-6):
                        d = abs(x - a) if axis == 'x' else abs(z - b)
                        self.assertGreaterEqual(d - pol, 2.0 + .5 - 1e-9, (axis, x, z, a, b))   # ends half a metre before the stripes
        self.assertGreater(pominiete, 100)
        self.assertGreater(zostaje, 1500)

    def test_zatoka_autobusowa_tylko_wlasne_linie(self):
        ns = self.ns
        for seria in (self.kreski(9, 2, 2.0), self.kreski(5, 2.4, 2.4)):
            for axis, x, z, pol in seria:
                if ns['in_bus_bay'](x, z, axis, pol):
                    continue
                for _, a, b, ax in L.BUS_STOPS:
                    if ax == axis and ((axis == 'x' and abs(z - b) < 1e-6) or (axis == 'z' and abs(x - a) < 1e-6)):
                        d = abs(x - a) if axis == 'x' else abs(z - b)
                        self.assertGreaterEqual(d - pol, 16.0, (x, z, a, b))                    # the bay's line is 32 m long

    def test_nic_pod_peronem(self):
        ns = self.ns
        self.assertTrue(all(ns['under_platform'](x, z, ax, 2.0) for _, x, z, ax in L.TRAM_STOPS))
        self.assertGreaterEqual(float(re.search(r"PLATFORM_HALF=([\d.]+)", GEN).group(1)), 25.0)  # the platform and both its ramps


class PlanUlic(unittest.TestCase):
    def test_zjazdy_leza_na_krawedzi_jezdni(self):
        for id, a, b, c, d in L.DRIVE_MOUTHS:
            if abs(b - d) < 1e-6:
                self.assertTrue(any(abs(abs(b - z) - 10) < 1e-6 for z in ZR), id)
            else:
                self.assertAlmostEqual(a, c, msg=id)
                self.assertTrue(any(abs(abs(a - x) - 10) < 1e-6 for x in XR), id)

    def test_zjazdy_nie_wchodza_w_przejscia_ani_zatoki(self):
        for id, a, b, c, d in L.DRIVE_MOUTHS:
            m = (min(a, c) - .01, min(b, d) - .01, max(a, c) + .01, max(b, d) + .01)
            for x, z, axis in crossings():
                box = (x - 2.5, z - 10.5, x + 2.5, z + 10.5) if axis == 'x' else (x - 10.5, z - 2.5, x + 10.5, z + 2.5)
                self.assertEqual(overlap(m, box), 0.0, (id, x, z))
            for sid, x, z, axis in L.BUS_STOPS:
                if abs(b - d) < 1e-6 and axis == 'x' and abs(abs(b - z) - 10) < 1e-6:
                    self.assertFalse(min(a, c) < x + 16 and max(a, c) > x - 16, (id, sid))
                if abs(a - c) < 1e-6 and axis == 'z' and abs(abs(a - x) - 10) < 1e-6:
                    self.assertFalse(min(b, d) < z + 16 and max(b, d) > z - 16, (id, sid))

    def test_wyciecia_nie_wchodza_w_jezdnie_i_nie_leza_na_sobie(self):
        jezdnie = [(x - 10, -70, x + 10, 935) for x in XR] + [(70, z - 10, 1130, z + 10) for z in ZR]
        cuts = [rect(r) for r in L.MOUTH_CUTS]
        for r in cuts:
            for j in jezdnie:
                self.assertLess(overlap(r, j), 1e-6, r)
        for a, b in itertools.combinations(cuts, 2):
            self.assertLess(overlap(a, b), 1e-4, (a, b))                     # two builders never lay ground in one place

    def test_kwartal_t17_t18_h1_h2_zostaje_wolny(self):
        wolny = (87, 667, 383, 918)
        for r in L.MOUTH_CUTS:
            self.assertEqual(overlap(rect(r), wolny), 0.0, r)

    def test_wiaty_i_rampy_przejsc_poza_wycieciami(self):
        cuts = [rect(r) for r in L.MOUTH_CUTS]
        for sid, x, z, axis in L.BUS_STOPS:
            for side in (-1, 1):
                w = (x - 4.3, z + side * 14.6 - 1.2, x + 4.3, z + side * 14.6 + 1.2) if axis == 'x' else (x + side * 14.6 - 1.2, z - 4.3, x + side * 14.6 + 1.2, z + 4.3)
                for r in cuts:
                    self.assertEqual(overlap(r, w), 0.0, (sid, r))
        for x, z, axis in crossings():
            for side in (-1, 1):
                lo, hi = (10, 14) if side > 0 else (-14, -10)
                ramp = (x - 2.5, z + lo, x + 2.5, z + hi) if axis == 'x' else (x + lo, z - 2.5, x + hi, z + 2.5)
                for r in cuts:
                    self.assertEqual(overlap(r, ramp), 0.0, ((x, z, axis), r))


if __name__ == "__main__":
    unittest.main()
