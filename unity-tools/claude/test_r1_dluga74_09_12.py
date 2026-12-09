"""MIASTO R1 — Długa 74 (barokowy szczyt) 1:1 ze zdjęcia IMG_3101, 9.12.2026 (właściciel 10:22: „Pracuj dalej cały czas”).

Sprawdzane: lico w tej samej płaszczyźnie i układzie co Długa 76 (u 16,77–23,10), szczyt z płytą 0,45 m i hełmem do 16,35,
okna dwudzielne i pojedyncze w ochrowych opaskach, naczółek nad oknem dwudzielnym I p., witryna w łuku odcinkowym z folią,
drzwi z okienkami, cokół z cegły, dach bez okapu przed szczytem i bez spadków poniżej okapu (części wypukłe, tylne pasy
pulpitowe), mapa zabrudzeń, wpięcie w generator (obrys w przeszkodach i sąsiadach).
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


class Dluga74(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        from shapely.geometry import Polygon
        from kit import Siatka
        import dluga74 as D74
        import dluga76 as D76
        d = json.loads((T / "rynek_bdg" / "dane" / "rynek_osm.json").read_text(encoding="utf-8"))
        P = {b["osm"]: Polygon(b["obrys"]).buffer(0) for b in d["budynki"] if b["osm"] in (D74.OSM, D76.OSM)}
        cls.S = Siatka(); D74.zbuduj(cls.S, P[D74.OSM], P[D76.OSM])
        cls.F = D74.lico(Siatka()); cls.F76 = D76._lico(Siatka(), P[D76.OSM]); cls.D74 = D74
        cls.dane = cls.S.dane()

    def _pkt(self, mat):
        c = self.dane.get(("dluga74", mat)); self.assertIsNotNone(c, mat)
        v = np.array(c["v"]); r = v - self.F.o
        return r @ self.F.t, v[:, 1], r @ self.F.n

    def test_ten_sam_uklad_co_76(self):
        for a, b in ((self.F.o, self.F76.o), (self.F.t, self.F76.t), (self.F.n, self.F76.n)):
            self.assertLess(float(np.abs(np.asarray(a) - np.asarray(b)).max()), 1e-6)
        self.assertEqual((self.D74.U0, self.D74.U1), (16.77, 23.10))

    def test_szczyt_i_helm(self):
        u, v, w = self._pkt("d74_tynk")
        sz = (v > 12.5) & (u > 17.3) & (u < 20.5) & (np.abs(w) < .01)
        self.assertTrue(sz.any(), "ściana szczytu")
        self.assertAlmostEqual(v[sz].max(), 13.45, delta=.05)
        u, v, w = self._pkt("d74_tynk_bok")
        self.assertLess(w[(v > 12) & (u > 17.4) & (u < 20.4)].min(), -.44, "płyta szczytu 0,45 m")
        u, v, w = self._pkt("d74_helm")
        self.assertAlmostEqual(v.max(), 16.35, delta=.08)
        self.assertAlmostEqual(u.max() - u.min(), 1.24, delta=.1, msg="hełm 1,2 m szeroki jak na zdjęciu")

    def test_okna_opaski_naczolek(self):
        u, v, w = self._pkt("d74_detal")
        nacz = (v > 7.3) & (np.abs(u - 19.05) < .2)
        self.assertTrue(nacz.any(), "naczółek nad oknem dwudzielnym I p. (szczyt 7,55)")
        self.assertAlmostEqual(v[(np.abs(u - 19.05) < .3) & (v < 8)].max(), 7.55, delta=.15)
        self.assertIn(("dluga74", "okno"), self.dane)
        self.assertIn(("dluga74", "okno_klatka"), self.dane)

    def test_parter(self):
        u, v, w = self._pkt("d74_folia")
        self.assertTrue(((u > 17.6) & (u < 20.7)).all(), "folia tylko w witrynie w łuku")
        u, v, w = self._pkt("d74_cegla")
        self.assertAlmostEqual(v.max(), .73, delta=.01)
        u, v, w = self._pkt("d74_drzwi")
        self.assertTrue(((u > 21.5) & (u < 22.3)).all())

    def test_dach(self):
        u, v, w = self._pkt("d74_dach")
        przed = (u > 17.5) & (u < 20.0) & (w > -.4) & (v < 12.5)   # okap z prawej zachodzi ≤ 0,35 m na róg szczytu
        self.assertFalse(przed.any(), "bez okapu i połaci przed szczytem")
        self.assertGreater(v[w > -12.0].min(), 11.2, "połać bloku frontowego nie schodzi pod okap")
        n = sum(len(c["i"]) // 3 for c in self.dane.values())
        self.assertLess(n, 20000, n)

    def test_mapa_i_generator(self):
        import paleta as PL
        self.assertEqual(PL.P["d74_tynk"]["brud_uv2"], "d74_brud.png")
        for k, v_ in PL.P.items():
            if k.startswith("d74_") and v_.get("tex"): self.assertLessEqual(max(v_["tint"]), 1.0, k)
        self.assertTrue(w_repo(R / "unity-city/Assets/Source/Claude/Bydgoszcz/d74_brud.png"))
        src = (T / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8")
        self.assertIn("import dluga74 as D74", src)
        self.assertIn("D76_BRYLY[klucz] = bm[\"poly\"]", src)
        self.assertIn("(D74, \"D74\", \"Długa 74 (barokowy szczyt)\")", src)


if __name__ == "__main__":
    unittest.main()
