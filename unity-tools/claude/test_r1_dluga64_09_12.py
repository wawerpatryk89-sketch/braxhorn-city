"""MIASTO R1 — Długa 64 1:1 z IMG_3091 (9.12.2026, właściciel 11:33: „Dawaj, pracuj dalej”; 11:10: okna jak Mistrzowie).

Sprawdzane: lico z krawędzi OSM w płaszczyźnie Długiej 66, piętra i osie z pomiaru, parter z piaskowca z gzymsem, fryz z
ząbkami, okap z ciemnym podbitkiem i ceglastobrązową obróbką, cofnięta nadbudowa, ciemnobrązowe ramy okien bez rolet,
witryna z wnętrzem, mapa zabrudzeń, wpięcie w generator.
"""
import json
import sys
import unittest
from pathlib import Path

import numpy as np

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path[:0] = [str(T), str(T / "osiedle_bdg"), str(T / "rynek_bdg")]
from repo_pliki import w_repo  # noqa: E402

SASIEDZI = ("w139710865", "w139710866", "w139710877", "w1442613573")


class Dluga64(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        from shapely.geometry import Polygon
        from shapely.ops import unary_union
        from kit import Siatka
        import dluga64 as D64
        d = json.loads((T / "rynek_bdg" / "dane" / "rynek_osm.json").read_text(encoding="utf-8"))
        P = {b["osm"]: Polygon(b["obrys"]).buffer(0) for b in d["budynki"] if b["osm"] in (D64.OSM,) + SASIEDZI}
        cls.S = Siatka(); D64.zbuduj(cls.S, P[D64.OSM], unary_union([P[k] for k in SASIEDZI]))
        cls.F = D64.lico(Siatka()); cls.D64 = D64; cls.dane = cls.S.dane(); cls.P = P[D64.OSM]

    def _pkt(self, mat):
        c = self.dane.get(("dluga64", mat)); self.assertIsNotNone(c, mat)
        v = np.array(c["v"]); r = v - self.F.o
        return r @ self.F.t, v[:, 1], r @ self.F.n

    def test_lico_na_krawedzi_osm(self):
        from shapely.geometry import Point
        for u in (0.0, self.F.L):
            p = self.F.P(u, 0, 0); self.assertLess(self.P.exterior.distance(Point(p[0], p[2])), .05)
        self.assertAlmostEqual(self.F.L, 6.233, delta=.01)

    def test_proporcje(self):
        D = self.D64
        self.assertEqual((D.P1, D.P2, D.OSIE1, D.OSIE2, D.H_OKAP), ((5.07, 6.73), (8.47, 9.73), (1.24, 3.01, 4.76), (1.08, 2.72, 4.41), 11.4))

    def test_parter_fryz_okap_nadbudowa(self):
        u, v, w = self._pkt("d64_piaskowiec")
        self.assertLess(v.max(), 4.05); self.assertTrue(((v < 1) & (u < .9)).any(), "okładzina parteru")
        u, v, w = self._pkt("d64_detal")
        self.assertTrue(((v > 10.75) & (v < 10.98) & (w > .06)).sum() > 80, "ząbki fryzu")
        self.assertGreater(w[(v > 3.95) & (v < 4.5)].max(), .15, "gzyms nad parterem")
        u, v, w = self._pkt("d64_okap"); self.assertGreater(w.max(), .7, "głęboki podbitek")
        u, v, w = self._pkt("d64_nadbudowa"); self.assertGreater(w.max(), .78); self.assertGreater(v.max(), 14.2)
        u, v, w = self._pkt("d64_tynk_bok"); self.assertTrue(((v > 13.9) & (w > -1.05) & (w < -.95)).any(), "cofnięta nadbudowa")

    def test_okna_jak_mistrzowie(self):
        self.assertIn(("dluga64", "d64_rama_okna"), self.dane)
        self.assertIn(("dluga64", "okno"), self.dane)
        self.assertFalse(any("roleta" in m for (g, m) in self.dane if g == "dluga64"), "bez rolet i treści ze zdjęć")
        for m in ("d76_szyba", "d76_wn_posadzka"): self.assertIn(("dluga64", m), self.dane, m)

    def test_mapa_generator(self):
        import paleta as PL
        self.assertEqual(PL.P["d64_tynk"]["brud_uv2"], "d64_brud.png")
        self.assertTrue(w_repo(R / "unity-city/Assets/Source/Claude/Bydgoszcz/d64_brud.png"))
        self.assertIn('(D64, "D64", "Długa 64 (parter z piaskowca, nadbudowa)")', (T / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
