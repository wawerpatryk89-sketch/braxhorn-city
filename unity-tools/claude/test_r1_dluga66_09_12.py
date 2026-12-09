"""MIASTO R1 — Długa 66 1:1 z IMG_3091 (9.12.2026, właściciel 11:33: „Dawaj, pracuj dalej”).

Sprawdzane: lico z krawędzi OSM za zakrętem (kamienica.lico_z_punktow), piętra i osie z pomiaru, fryz sztukatorski z gzymsem,
okap drewniany, obramienie drzwi z pilastrami, witryna z wnętrzem, mapa zabrudzeń, wpięcie w generator.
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


class Dluga66(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        from shapely.geometry import Polygon
        from kit import Siatka
        import dluga66 as D66
        d = json.loads((T / "rynek_bdg" / "dane" / "rynek_osm.json").read_text(encoding="utf-8"))
        P = {b["osm"]: Polygon(b["obrys"]).buffer(0) for b in d["budynki"] if b["osm"] in (D66.OSM, "w139710940", "w1296717724")}
        cls.S = Siatka(); D66.zbuduj(cls.S, P[D66.OSM], P["w139710940"].union(P["w1296717724"]))
        cls.F = D66.lico(Siatka()); cls.D66 = D66; cls.dane = cls.S.dane(); cls.P = P[D66.OSM]

    def _pkt(self, mat):
        c = self.dane.get(("dluga66", mat)); self.assertIsNotNone(c, mat)
        v = np.array(c["v"]); r = v - self.F.o
        return r @ self.F.t, v[:, 1], r @ self.F.n

    def test_lico_na_krawedzi_osm(self):
        from shapely.geometry import Point
        for u in (0.0, self.F.L):
            p = self.F.P(u, 0, 0); self.assertLess(self.P.exterior.distance(Point(p[0], p[2])), .05)
        self.assertAlmostEqual(self.F.L, 7.245, delta=.01)

    def test_proporcje(self):
        D = self.D66
        self.assertEqual((D.P1, D.P2, D.OSIE1, D.OSIE2, D.H_OKAP), ((5.67, 7.47), (9.20, 10.47), (1.05, 3.54, 5.96), (1.15, 3.58, 5.93), 11.45))

    def test_fryz_okap_drzwi(self):
        u, v, w = self._pkt("d66_detal")
        self.assertTrue(((v > 8.3) & (v < 8.8) & (w > .03)).sum() > 100, "sztukateria fryzu")
        self.assertGreater(w[(v > 8.87) & (v < 9.15)].max(), .15, "gzyms fryzu")
        self.assertTrue(((np.abs(u - 4.94) < .12) & (v < 3.3) & (w > .06)).any(), "pilaster obramienia drzwi")
        u, v, w = self._pkt("d66_okap")
        self.assertGreater(w.max(), .65)
        for m in ("d76_szyba", "d76_wn_posadzka", "okno"): self.assertIn(("dluga66", m), self.dane, m)

    def test_mapa_generator(self):
        import paleta as PL
        self.assertEqual(PL.P["d66_tynk"]["brud_uv2"], "d66_brud.png")
        self.assertTrue(w_repo(R / "unity-city/Assets/Source/Claude/Bydgoszcz/d66_brud.png"))
        self.assertIn('(D66, "D66", "Długa 66 (fryz sztukatorski)")', (T / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
