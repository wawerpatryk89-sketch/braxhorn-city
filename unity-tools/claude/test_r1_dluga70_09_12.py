"""MIASTO R1 — Długa 70 1:1 (IMG_3101 + IMG_3102), 9.12.2026 (właściciel 11:33: „Dawaj, pracuj dalej”).

Sprawdzane: lico w układzie Długiej 76 (u 30,24–37,02), 3 osie i piętra z pomiaru, okulusy we fryzie nad osiami, opaski
i gzymsiki, gzyms koronujący, parter (ZAŁOŻENIE: drzwi + witryna z wnętrzem), dach bez spadków pod okap, mapa zabrudzeń,
wpięcie w generator.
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


class Dluga70(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        from shapely.geometry import Polygon
        from kit import Siatka
        import dluga70 as D70
        import dluga74 as D74
        d = json.loads((T / "rynek_bdg" / "dane" / "rynek_osm.json").read_text(encoding="utf-8"))
        P = {b["osm"]: Polygon(b["obrys"]).buffer(0) for b in d["budynki"] if b["osm"] in (D70.OSM, "w139710879", "w139710940")}
        cls.S = Siatka(); D70.zbuduj(cls.S, P[D70.OSM], P["w139710879"].union(P["w139710940"]))
        cls.F = D74.lico(Siatka()); cls.D70 = D70; cls.dane = cls.S.dane()

    def _pkt(self, mat):
        c = self.dane.get(("dluga70", mat)); self.assertIsNotNone(c, mat)
        v = np.array(c["v"]); r = v - self.F.o
        return r @ self.F.t, v[:, 1], r @ self.F.n

    def test_wymiary(self):
        D = self.D70
        self.assertEqual((D.U0, D.U1, D.OSIE, D.OKNO_SZ, D.P1, D.P2), (30.24, 37.02, (31.33, 33.20, 35.07), .95, (4.55, 6.35), (8.10, 9.90)))

    def test_okulusy_i_gzyms(self):
        u, v, w = self._pkt("okno_klatka")
        for o in self.D70.OSIE:
            self.assertTrue(((np.abs(u - o) < .2) & (np.abs(v - 11.17) < .2)).any(), f"okulus nad osią {o}")
        u, v, w = self._pkt("d70_detal")
        self.assertGreater(w[(v > 11.6) & (v < 12.05)].max(), .38)

    def test_parter_dach_mapa(self):
        for m in ("d76_szyba", "d76_wn_posadzka", "d74_drzwi"): self.assertIn(("dluga70", m), self.dane, m)
        u, v, w = self._pkt("d70_dach")
        self.assertGreater(v[w > -13.0].min(), 11.7)
        import paleta as PL
        self.assertEqual(PL.P["d70_tynk"]["brud_uv2"], "d70_brud.png")
        self.assertTrue(w_repo(R / "unity-city/Assets/Source/Claude/Bydgoszcz/d70_brud.png"))
        src = (T / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8")
        self.assertIn('(D70, "D70", "Długa 70 (okulusy we fryzie)")', src)


if __name__ == "__main__":
    unittest.main()
