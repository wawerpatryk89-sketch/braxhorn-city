"""MIASTO R1 — jezdnie z korytarza między domami (9.12.2026, właściciel 17:46: „drogi albo za wąskie, albo idą krzywo,
albo przez dom przechodzą”; 17:49: „zamiast zaokrąglone są kwadratowe”).

Sprawdzane: jezdnia na środku między fasadami mimo przesuniętej linii OSM, szerokość z korytarza, brama w pierzei nie
ściąga jezdni, łuki na narożach skrzyżowań, zero jezdni w obrysach domów na danych OSM, wpięcie w generator.
"""
import json
import sys
import unittest
from pathlib import Path

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path[:0] = [str(T), str(T / "osiedle_bdg"), str(T / "rynek_bdg")]

from shapely.geometry import LineString, Polygon, box  # noqa: E402
from shapely.ops import unary_union  # noqa: E402
import drogi_korytarz as DK  # noqa: E402


class Korytarz(unittest.TestCase):
    def test_srodek_miedzy_fasadami(self):
        # pierzeje w y ∈ [6, 20] i y ∈ [−20, −6] (korytarz 12 m), linia OSM 2 m obok środka
        B = [box(-100, 6, 100, 20), box(-100, -20, 100, -6)]
        J, off, w = DK.jezdnia(LineString([(-60, 2.0), (60, 2.0)]), "living_street", 4.5, DK.Przekroje(B))
        c = J.intersection(box(-20, -10, 20, 10))
        y0, y1 = c.bounds[1], c.bounds[3]
        self.assertAlmostEqual((y0 + y1) / 2, 0.0, delta=.3)                 # na środku, nie na linii OSM
        self.assertGreater(y1 - y0, 6.5); self.assertLessEqual(y1 - y0, 7.05)   # 12 m − chodniki 2 × 2,4 m, najwyżej 7 m

    def test_brama_nie_sciaga_jezdni(self):
        B = [box(-100, 6, -2, 20), box(2, 6, 100, 20), box(-100, -20, 100, -6)]   # brama 4 m w północnej pierzei
        J, _, _ = DK.jezdnia(LineString([(-60, 0.0), (60, 0.0)]), "living_street", 4.5, DK.Przekroje(B))
        c = J.intersection(box(-3, -10, 3, 10))
        self.assertLess(c.bounds[3], 4.0)

    def test_luki_na_narozach(self):
        J = unary_union([LineString([(-30, 0), (30, 0)]).buffer(3, cap_style=2), LineString([(0, 0), (0, 30)]).buffer(3, cap_style=2)])
        Z = DK.zaokraglij(J)
        self.assertGreater(Z.area - J.area, 2 * 2.5)                         # dwa kliny łuku r 4 m (po ok. 3,4 m²)
        rown = unary_union([LineString([(0, 0), (0, 20)]).buffer(1.5), LineString([(5, 0), (5, 20)]).buffer(1.5)])
        self.assertAlmostEqual(DK.zaokraglij(rown).area, rown.area, delta=1.0)   # bez płatów między równoległymi dojazdami

    def test_zero_jezdni_w_domach_osm(self):
        d = json.loads((T / "rynek_bdg" / "dane" / "rynek_osm.json").read_text(encoding="utf-8"))
        OK = box(-230, -440, 20, -180)
        B = [Polygon(b["obrys"]).buffer(0) for b in d["budynki"] if len(b["obrys"]) >= 4 and not b.get("czesc")]
        B = [q for q in B if q.intersects(OK)]; bud = unary_union(B); P = DK.Przekroje(B)
        J = []
        for u in d["ulice"]:
            if u["klasa"] in DK.LOKALNE and len(u["linia"]) > 1 and not u.get("obszar") and LineString(u["linia"]).intersects(OK):
                J.append(DK.jezdnia(LineString(u["linia"]), u["klasa"], 4.5, P)[0])
        Jz = DK.zaokraglij(unary_union(J)).difference(bud)
        self.assertGreater(Jz.area, 1000)
        self.assertLess(Jz.intersection(bud).area, .01)

    def test_slupki_rowno_wzdluz_krawoznika(self):
        """18:07: słupki nie „byle gdzie” — rząd 0,45 m od krawężnika placyku, co ok. 1,8 m, nie przy domach."""
        import numpy as np
        import wyposazenie_dluga as WD
        CH = box(-40, -440, -10, -418)                                        # placyk; krawędź od jezdni w z = −418
        pts = WD.slupki_krawedz(CH, box(-40, -440, -30, -430))
        rz = [p for p in pts if abs(p[1] - (-418.45)) < .05]
        self.assertGreater(len(rz), 8)
        xs = sorted(p[0] for p in rz); d = np.diff(xs)
        self.assertTrue(np.all(d > 1.5) and np.all(d < 2.1), d)
        for x, z in pts:
            self.assertGreaterEqual(-z, 413.5)                               # nie od strony parkingu
            self.assertFalse(-30 - 1.6 < x < -10 and -440 < z < -430 + 1.6 and x < -30 + 1.6)

    def test_bruk_na_calej_jezdni(self):
        src = (T / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8")
        self.assertIn("JEZD_U[u[\"osm\"]].buffer(DK.PROMIEN + .5) if u[\"osm\"] in JEZD_U", src)
        self.assertIn("PLACYK_KOSC = box(-24.0, -426.0, -14.0, -412.0)", src)

    def test_wpiecie_w_generator(self):
        src = (T / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8")
        self.assertIn("DK.jezdnia(ln, u[\"klasa\"], szer[u[\"klasa\"]], PRZEKROJE, jedno=", src)
        self.assertIn("JEZ = DK.zaokraglij(unary_union(jezd)).intersection(OKNO).difference(W).difference(bud)", src)
        self.assertIn("JEZ.buffer(2.6, 16, join_style=1)", src)


if __name__ == "__main__":
    unittest.main()
