"""MIASTO R1 — gzymsy i naczółki z przekroju w ogólnych kamienicach Rynku, bruk Starówki (9.12.2026).

Właściciel 05:34 (Długa 76): „jakie on ma gzymsy… a u ciebie nie ma nic”; 05:39: „stary rynek cały, osiedle, wszystko”;
11:10: okna jak w Mieście Mistrzów (odbicie, nie zawartość ze zdjęć). Gzymsy międzykondygnacyjne i wieńczące oraz gzymsy
nadokienne wszystkich ogólnych kamienic idą z przekroju (detal.py) zamiast prostopadłościanów; nadokienne w lekkiej wersji
(ok. 26 trójkątów), bo jest ich kilkanaście tysięcy. Bruk Starówki: drobna kostka rzędowa (brick_pavement_02) jak na IMG_3101.
"""
import sys
import unittest
from pathlib import Path

import numpy as np

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path[:0] = [str(T / "osiedle_bdg"), str(T / "rynek_bdg")]


class GzymsyOgolne(unittest.TestCase):
    def test_zrodlo(self):
        src = (T / "osiedle_bdg" / "ogolny.py").read_text(encoding="utf-8")
        self.assertIn("DT.gzyms(Fg, mg, -.25, L + .25, H + att - .55 + dz_, DT.skala(DT.GZ_KORONUJACY, 1.21, .82), n_luk=2)", src)
        self.assertIn("DT.gzyms(Fg, mg, -.06, L + .06, yk_ - .12 + dz_, DT.skala(DT.GZ_KORDON, 1.5, 1.15), n_luk=2)", src)
        self.assertIn("DT.skala(DT.GZ_NADOKIENNY_LEKKI, .96, 1.6), n_luk=1)", src)
        self.assertNotIn("L + .5, .45, .32, bez=", src, "stary prostopadłościan gzymsu wieńczącego")

    def test_przekroj_i_waga(self):
        from kit import Siatka
        import detal as DT
        S = Siatka(); F = DT.LicoProste(S, "g", np.zeros(3), np.array([1., 0, 0]), np.array([0, 0, 1.]), 6.0)
        h, d = DT.gzyms(F, "kor", -.25, 6.25, 10.0, DT.skala(DT.GZ_KORONUJACY, 1.21, .82), n_luk=2)
        self.assertAlmostEqual(h, .45, delta=.02); self.assertAlmostEqual(d, .32, delta=.01)
        DT.gzyms(F, "nad", 0, 1.3, 5.0, DT.skala(DT.GZ_NADOKIENNY_LEKKI, .96, 1.6), n_luk=1)
        tri = {m: len(c["i"]) // 3 for (g, m), c in S.dane().items()}
        self.assertLessEqual(tri["nad"], 30)
        self.assertLessEqual(tri["kor"], 70)
        v = np.array(S.dane()[("g", "kor")]["v"])
        self.assertGreater(len(np.unique(np.round(v[:, 2], 3))), 8, "przekrój z wieloma uskokami, nie prostopadłościan")

    def test_bruk(self):
        import paleta as PL
        # 14:17 („Zwróć uwagę na drogi!!!”): szara kostka granitowa w rzędach zamiast drobnej brązowej (test_r1_drogi_09_12)
        self.assertEqual((PL.P["bruk"]["tex"], PL.P["bruk"]["kol"]), ("cobblestone_pavement", [102, 100, 94]))


if __name__ == "__main__":
    unittest.main()
