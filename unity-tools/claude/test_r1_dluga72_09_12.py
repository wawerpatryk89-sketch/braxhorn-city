"""MIASTO R1 — Długa 72 1:1 ze zdjęcia IMG_3101, 9.12.2026 (właściciel 10:22: „Pracuj dalej cały czas”).

Sprawdzane: ten sam układ lica co Długa 76/74 (u 23,10–30,24), 3 osie okien z pomiaru, ciemny granit parteru do 3,95,
witryna z przezroczystą szybą i wnętrzem, tablica i okrągły znak bez nazwy lokalu, gzyms koronujący z kroksztynami,
mapa zabrudzeń, wpięcie w generator.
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


class Dluga72(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        from shapely.geometry import Polygon
        from kit import Siatka
        import dluga72 as D72
        d = json.loads((T / "rynek_bdg" / "dane" / "rynek_osm.json").read_text(encoding="utf-8"))
        P = {b["osm"]: Polygon(b["obrys"]).buffer(0) for b in d["budynki"] if b["osm"] in (D72.OSM, "w139710867", "w139710876")}
        cls.S = Siatka(); D72.zbuduj(cls.S, P[D72.OSM], P["w139710867"].union(P["w139710876"]))
        import dluga74 as D74
        cls.F = D74.lico(Siatka()); cls.D72 = D72; cls.dane = cls.S.dane()

    def _pkt(self, mat):
        c = self.dane.get(("dluga72", mat)); self.assertIsNotNone(c, mat)
        v = np.array(c["v"]); r = v - self.F.o
        return r @ self.F.t, v[:, 1], r @ self.F.n

    def test_wymiary(self):
        D = self.D72
        self.assertEqual((D.U0, D.U1, D.OSIE, D.OKNO_SZ, D.P1, D.P2), (23.10, 30.24, (24.50, 26.58, 28.73), .9, (5.06, 6.77), (8.25, 10.03)))

    def test_parter_granit_witryna(self):
        u, v, w = self._pkt("d72_granit")
        self.assertAlmostEqual(v.max(), 3.95, delta=.01)
        for m in ("d76_szyba", "d76_wn_posadzka", "d76_stolek_zolty", "d72_szyld", "d72_znak"): self.assertIn(("dluga72", m), self.dane, m)
        u, v, w = self._pkt("d72_znak")
        self.assertAlmostEqual(w.max(), .245, delta=.01)

    def test_gzyms_i_okna(self):
        u, v, w = self._pkt("d72_detal")
        self.assertGreater(w[(v > 11.4) & (v < 11.8)].max(), .38, "gzyms koronujący z wysięgiem")
        self.assertGreaterEqual(int(((v > 11.0) & (v < 11.27) & (w > .1)).sum()), 30, "kroksztyny pod gzymsem")
        self.assertIn(("dluga72", "okno"), self.dane)

    def test_mapa_napisy_generator(self):
        import paleta as PL
        self.assertEqual(PL.P["d72_tynk"]["brud_uv2"], "d72_brud.png")
        for nm in ("d72_brud.png", "d72_szyld.png", "d72_znak.png"):
            self.assertTrue(w_repo(R / "unity-city/Assets/Source/Claude/Bydgoszcz" / nm), nm)
        src = (T / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8")
        self.assertIn('(D72, "D72", "Długa 72 (granitowy parter)")', src)


if __name__ == "__main__":
    unittest.main()
