"""MIASTO R1 — drogi osiedla (9.12.2026, właściciel 20:12: „1,5 auta na pas”, 20:33: „drogi zaokrąglone, a nie kanciate”).

Sprawdzane: uliczki dwukierunkowe ≥ 5,4 m (jednokierunkowe zostają przy dawnej szerokości ≥ 3,5 m), poszerzenie i łuki
nie wchodzą w ściany, łuki krawężnika na narożach skrzyżowań (tylko małe kliny).
"""
import importlib.util
import re
import unittest
from pathlib import Path

T = Path(__file__).resolve().parent / "osiedle_bdg/teren.py"


class OsiedleDrogi(unittest.TestCase):
    def setUp(self):
        self.t = T.read_text(encoding="utf-8")

    def test_szerokosci(self):
        szer = dict((k, float(v)) for k, v in re.findall(r'"(\w+)": ([\d.]+)', self.t.split("SZER = {")[1].split("}")[0]))
        for k in ("residential", "service", "unclassified", "tertiary", "secondary", "primary"):
            self.assertGreaterEqual(szer[k], 5.4, k)
        self.assertIn('SZER_DAWNA = {"service": 4.6, "unclassified": 5.0}', self.t)
        self.assertIn("if jedno and w0: w = w0", self.t)
        self.assertIn("g = unary_union([g0, g.difference(SCIANY)]).buffer(0)", self.t)
        self.assertIn('SCIANY = unary_union([b_["poly"] for b_ in d["budynki"] if "poly" in b_] + list(budynki_poly)).buffer(.4)', self.t)

    def test_luki_poza_scianami(self):
        self.assertIn("kliny_ = zaokraglij(J_).difference(J_).difference(SCIANY)", self.t)
        self.assertIn("ASF = JEZ.difference(LIN)", self.t)
        self.assertNotIn("jezdnie_kostka", self.t)
        self.assertIn("LUK_R = 6.0", self.t)

    @unittest.skipUnless(importlib.util.find_spec("shapely"), "brak shapely")
    def test_luk_na_skrzyzowaniu(self):
        from shapely.geometry import LineString
        from shapely.ops import unary_union
        src = self.t.split("def zaokraglij")[1].split("\ndef ")[0]
        ns = {"unary_union": unary_union, "LUK_R": 6.0}
        exec("def zaokraglij" + src, ns)
        J = unary_union([LineString([(-40, 0), (40, 0)]).buffer(2.7, cap_style=2), LineString([(0, -40), (0, 40)]).buffer(2.7, cap_style=2)])
        R = ns["zaokraglij"](J)
        dodane = R.area - J.area
        self.assertAlmostEqual(dodane, 4 * 36 * (1 - 3.14159265 / 4), delta=3.0)        # cztery łuki R 6 m
        rownolegle = unary_union([LineString([(-40, 0), (40, 0)]).buffer(2.7), LineString([(-40, 10), (40, 10)]).buffer(2.7)])
        self.assertAlmostEqual(ns["zaokraglij"](rownolegle).area, rownolegle.area, delta=1.0)  # bez płata między uliczkami


if __name__ == "__main__":
    unittest.main()
