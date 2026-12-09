"""MIASTO R1 — nowy biały budynek przy pl. Kościeleckich (9.12.2026, właściciel 17:09: „ten budynek stoi na drodze […]
widzisz po prawej stronie?”, IMG_3103/3104) i budynki-multipoligony OSM, które były pustym miejscem.

Sprawdzane: obrys z relacji r8519501 (bez świetlika), wysokości z pomiaru (biała bryła 14,5 m, grafitowe piętro 17,8 m,
balustrada), ślepa ściana od parkingu, okna od placu, wpięcie w generator, relacje w danych OSM, znaki przy Podwalu 15.
"""
import json
import sys
import unittest
from pathlib import Path

import numpy as np

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path[:0] = [str(T), str(T / "osiedle_bdg"), str(T / "rynek_bdg")]


class PlacKoscieleckich(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        from kit import Siatka
        import pl_koscieleckich as PK
        cls.PK = PK
        cls.d = json.loads((T / "rynek_bdg" / "dane" / "rynek_osm.json").read_text(encoding="utf-8"))
        cls.P = PK.obrys(cls.d["tereny"])
        cls.S = Siatka(); cls.k = PK.zbuduj(cls.S, cls.P, None); cls.dane = cls.S.dane()

    def _v(self, mat):
        c = self.dane.get((self.PK.G, mat)); self.assertIsNotNone(c, mat)
        return np.array(c["v"])

    def test_obrys_relacji(self):
        self.assertIsNotNone(self.P)
        self.assertGreater(self.P.area, 1800); self.assertLess(self.P.area, 2100)
        self.assertEqual(len(self.P.interiors), 1)                                     # świetlik
        x0, z0, x1, z1 = self.P.bounds
        self.assertAlmostEqual(x0, -3.0, delta=.6); self.assertAlmostEqual(z0, -414.8, delta=.6)

    def test_wysokosci_z_pomiaru(self):
        self.assertAlmostEqual(self.PK.H_BIALA, 14.5, delta=.3)
        self.assertAlmostEqual(self.PK.H_GORA, 17.8, delta=.4)
        self.assertAlmostEqual(self._v("k3_tynk")[:, 1].max(), 14.5, delta=.2)
        self.assertAlmostEqual(self._v("k3_grafit")[:, 1].max(), 17.8, delta=.15)
        self.assertAlmostEqual(self._v("szyba_wiata")[:, 1].max(), 17.8 + 1.1, delta=.05)

    def test_slepa_sciana_od_parkingu(self):
        """Na IMG_3103/3104 od parkingu (x ≈ 1,5–2,4, z −413…−399) biała ściana bez okien."""
        v = self._v("okno")
        przy = (v[:, 0] < 3.5) & (v[:, 2] < -399.5) & (v[:, 2] > -412.5) & (v[:, 1] < 14.4)   # biała bryła (nie cofnięte piętro)
        self.assertEqual(int(przy.sum()), 0)
        szach = (v[:, 0] < 4.5) & (v[:, 2] > -388.0) & (v[:, 2] < -367.0)
        self.assertGreater(int(szach.sum()), 40)                                      # szachownica wąskich okien

    def test_elewacja_od_placu(self):
        v = self._v("k3_kamien")
        self.assertLess(v[:, 2].min(), -413.0)                                         # lico od pl. Kościeleckich
        o = self._v("okno"); pld = o[o[:, 2] < -412.5]
        self.assertGreater(len(np.unique(np.round(pld[:, 1], 1))), 6)                  # parter i trzy piętra okien

    def test_wpiecie_w_generator(self):
        src = (T / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8")
        self.assertIn("import pl_koscieleckich as PK", src)
        self.assertIn('D76_BRYLY["K3"] = pk_', src)
        pal = (T / "osiedle_bdg" / "paleta.py").read_text(encoding="utf-8")
        for k in ("k3_tynk", "k3_kamien", "k3_grafit", "k3_rama", "znak_b21", "znak_d3", "znak_tabl", "znak_otok"):
            self.assertIn('P["%s"]' % k, pal)

    def test_multipoligony_w_danych(self):
        ids = {b["osm"] for b in self.d["budynki"]}
        for r in ("r12128244", "r1807846", "r15461959", "r19438137", "r6477591"):
            self.assertIn(r, ids)
        self.assertNotIn("r8519501", ids)                                              # buduje go pl_koscieleckich.py
        self.assertNotIn("r9751656", ids)                                              # i mostowa.py

    def test_znaki_przy_podwalu(self):
        from kit import Siatka
        import wyposazenie_dluga as WD
        from shapely.geometry import box
        S = Siatka(); n, sl = WD.wyposazenie(S, box(-80, -440, 20, -380))
        self.assertGreater(n, 3)
        mats = {m for (g, m) in S.dane()}
        for m in ("znak_b21", "znak_d3", "znak_tabl", "znak_otok"):
            self.assertIn(m, mats)
        for p in ("znak_b21.png", "znak_d3.png", "znak_tabl_rower.png"):
            self.assertTrue((R / "unity-city/Assets/Source/Claude/Bydgoszcz" / p).exists(), p)


if __name__ == "__main__":
    unittest.main()
