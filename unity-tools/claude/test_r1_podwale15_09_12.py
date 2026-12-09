"""MIASTO R1 — Podwale 15 1:1 z IMG_3098/3103 (9.12.2026, właściciel 11:33: „Dawaj, pracuj dalej”; 11:10: okna jak Mistrzowie).

Sprawdzane: podział obrysu OSM na biały dom (19,5 m od narożnika) i różową resztę dla generatora, trzy lica na krawędziach
OSM, wspólne linie pięter, naczółki I p., wykusz z balustradami przed ściętym narożnikiem, attyka i okap, okna bez rolet,
szyld apteki (słowo ogólne), mapy zabrudzeń, wpięcie w generator.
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


class Podwale15(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        from shapely.geometry import Polygon
        from shapely.ops import unary_union
        from kit import Siatka
        import podwale15 as P15
        d = json.loads((T / "rynek_bdg" / "dane" / "rynek_osm.json").read_text(encoding="utf-8"))
        B = {b["osm"]: Polygon(b["obrys"]).buffer(0) for b in d["budynki"]}
        cls.P = B[P15.OSM]; cls.P15 = P15
        cls.S = Siatka(); cls.k, cls.Pr = P15.zbuduj(cls.S, cls.P, unary_union([B[k] for k in ("w139710852", "w139710868", "w139710934")]))
        cls.dane = cls.S.dane(); cls.Pw, _ = P15.podziel(cls.P)
        cls.FA, cls.FB, cls.FC = P15.lica(Siatka(), cls.Pw)

    def _pkt(self, mat, F):
        c = self.dane.get(("podwale15", mat)); self.assertIsNotNone(c, mat)
        v = np.array(c["v"]); r = v - F.o
        return r @ F.t, v[:, 1], r @ F.n

    def test_podzial_obrysu(self):
        self.assertAlmostEqual(self.Pw.area + self.Pr.area, self.P.area, delta=.5)
        self.assertGreater(self.Pr.area, 100); self.assertGreater(self.Pw.area, 300)
        self.assertAlmostEqual(self.FA.L, 19.5, delta=.01); self.assertAlmostEqual(self.FB.L, 6.79, delta=.02)
        self.assertAlmostEqual(self.FC.L, 9.98, delta=.02)

    def test_linie_pieter(self):
        P = self.P15
        self.assertEqual((P.P1, P.P2, P.ATT, P.H_OKAP, P.H_TOP), ((4.2, 6.3), (8.2, 10.3), (12.02, 12.75), 12.9, 13.9))
        self.assertEqual(len(P.OSIE_A), 6); self.assertEqual(len(P.OSIE_C), 3)

    def test_naczolki_wykusz_okap(self):
        u, v, w = self._pkt("p15_detal", self.FA)
        for x in self.P15.OSIE_A:
            self.assertTrue(((np.abs(u - x) < .2) & (v > 7.2) & (v < 7.7) & (np.abs(w) < .4)).any(), f"naczółek osi {x}")
        u, v, w = self._pkt("p15_tynk_b", self.FB)
        self.assertGreater(w.max(), .75, "wykusz przed ściętym narożnikiem")
        u, v, w = self._pkt("p15_detal", self.FB)
        self.assertTrue(((v > 3.6) & (v < 4.3) & (w > .8)).sum() > 200, "balustrada z tralkami I p.")
        u, v, w = self._pkt("p15_okap", self.FA)
        self.assertGreater(w.max(), .6); self.assertGreater(v.max(), 13.8)
        self.assertIn(("podwale15", "p15_zolty"), self.dane)

    def test_okna_szyld(self):
        self.assertIn(("podwale15", "okno"), self.dane)
        self.assertFalse(any("roleta" in m for (g, m) in self.dane if g == "podwale15"))
        self.assertIn(("podwale15", "p15_szyld"), self.dane)
        self.assertIn(("podwale15", "d76_szyba"), self.dane)

    def test_mapy_generator(self):
        import paleta as PL
        for k in "abc":
            self.assertEqual(PL.P[f"p15_tynk_{k}"]["brud_uv2"], f"p15{k}_brud.png")
            self.assertTrue(w_repo(R / f"unity-city/Assets/Source/Claude/Bydgoszcz/p15{k}_brud.png"))
        self.assertTrue(w_repo(R / "unity-city/Assets/Source/Claude/Bydgoszcz/p15_szyld.png"))
        ry = (T / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8")
        self.assertIn('osm=P15.OSM + "_r"', ry); self.assertIn('"w139710873_r": dict(', ry)
        self.assertIn("dl_p15_r", PL.P)


if __name__ == "__main__":
    unittest.main()
