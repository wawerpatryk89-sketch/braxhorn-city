"""OBÓZ — zasada bez przenikania (właściciel 1.12, 23:02): zapis zasady i narzędzie kontroli na siatkach.

Sam pomiar wymaga prywatnego eksportu Areny, więc nie biegnie w CI; tu pilnowane są rachunki narzędzia i zapis zasady.
"""
import importlib.util
from pathlib import Path
import sys
import unittest

MA_NUMPY = bool(importlib.util.find_spec("numpy") and importlib.util.find_spec("scipy"))
if MA_NUMPY:
    import numpy as np

R = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(R / "unity-tools/oboz/tarcze"))


class BezPrzenikania(unittest.TestCase):
    def test_zasada_zapisana_dla_wszystkich(self):
        # narzędzie kontroli niesie słowa właściciela (jest w każdym checkoucie, także w szybkim CI bez docs/)
        n = (R / "unity-tools/oboz/tarcze/bez_przenikania.py").read_text("utf-8")
        self.assertIn("nie wejdzie w ciało, tylko dojdzie do niej i dalej nie przejdzie", n)
        zasada = R / "docs/zasady/ZASADA_BEZ_PRZENIKANIA_POSTACI_20261201.md"
        if not zasada.exists():
            self.skipTest("docs/ poza zakresem szybkiego CI (sparse checkout); lokalnie test działa")
        t = zasada.read_text("utf-8")
        self.assertIn("Do każdej postaci, która będzie w grze, blokada przenikania przez ciało", t)
        self.assertIn("wszystkich wykonawców", t)
        self.assertIn("bez_przenikania.py", t)

    @unittest.skipUnless(MA_NUMPY, "pomiar wymaga numpy i scipy (szybkie CI ich nie ma); lokalnie test działa")
    def test_glebokosc_w_poduszce(self):
        import bez_przenikania as B
        M = np.eye(4)                                     # tarcza w początku układu: przód poduszki z = 0,145
        self.assertEqual(B.w_poduszce(np.array([[0, -.11, .20]]), M), 0.)              # przed tarczą
        self.assertAlmostEqual(B.w_poduszce(np.array([[0, -.11, .115]]), M), .03)       # 3 cm pod przodem
        self.assertEqual(B.w_poduszce(np.array([[.20, -.11, .10]]), M), 0.)            # obok poduszki
        self.assertEqual(B.w_poduszce(np.array([[0, .20, .10]]), M), 0.)               # nad poduszką (uchwyt)

    @unittest.skipUnless(MA_NUMPY, "pomiar wymaga numpy i scipy (szybkie CI ich nie ma); lokalnie test działa")
    def test_glebokosc_w_ciele(self):
        import bez_przenikania as B
        # „skóra”: płaszczyzna z = 0 z normalną +z; punkt 2 cm pod nią jest w ciele, 2 cm nad — nie
        xs, ys = np.meshgrid(np.linspace(-.1, .1, 21), np.linspace(-.1, .1, 21))
        VN = np.c_[xs.ravel(), ys.ravel(), np.zeros(xs.size), np.zeros(xs.size), np.zeros(xs.size), np.ones(xs.size)]
        self.assertAlmostEqual(B.w_ciele(np.array([[0, 0, -.02]]), VN), .02, places=4)
        self.assertEqual(B.w_ciele(np.array([[0, 0, .02]]), VN), 0.)
        self.assertEqual(B.w_ciele(np.array([[0, 0, .5]]), VN), 0.)                     # daleko od skóry

    @unittest.skipUnless(MA_NUMPY, "pomiar wymaga numpy i scipy (szybkie CI ich nie ma); lokalnie test działa")
    def test_prog_pieciu_milimetrow(self):
        import bez_przenikania as B
        self.assertLessEqual(B.PROG, .005)


if __name__ == "__main__":
    unittest.main()
