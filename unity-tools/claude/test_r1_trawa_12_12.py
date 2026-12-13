"""Geometria, odległości i kontrakt generatora R1 z shaderami trawy."""
from pathlib import Path
import gzip
import math
import os
import struct
import unittest

T = Path(__file__).resolve().parent
A = T.parents[1] / "unity-city/Assets"
M = (A / "Claude/Runtime/BraxClaudeTrawaMaskaRys.cs").read_text(encoding="utf-8")
B = (A / "Editor/Claude/Region/BraxRegionTrawa.cs").read_text(encoding="utf-8")
S = (A / "Claude/Shaders/BraxR1Kepy.shader").read_text(encoding="utf-8")
G = (A / "Claude/Shaders/BraxR1Trawa.shader").read_text(encoding="utf-8")


class TrawaR1(unittest.TestCase):
    def test_rozstaw_bez_szwu(self):
        n = round(8 / (.22 * 1.294))
        self.assertEqual(n, 28)
        self.assertIn("float krok = kawalek / n", M)
        self.assertIn("maska.wysokoscKepy = Wysokosc", B)
        self.assertIn("float skala = maska.wysokoscKepy *", M)
        self.assertNotIn(" / maska.skalaSiatki", M)
        for i in (-128, -1, 0, 190):
            for j in range(n):
                for bit in (0, 1023):
                    x = i * 8 + (j + (bit + .5) / 1024) * (8 / n)
                    self.assertEqual(math.floor(x / 8), i)

    def test_podzial_bez_duplikatow(self):
        self.assertIn("k += grupa == 2 ? 9 : 1", M)
        self.assertIn("reszta % 3 != 0", M)
        for n in (27, 28, 32):
            for start in range(9):
                wszystkie = set(range(n*n))
                dal = set(range(start, n*n, 9))
                sred = {k for k in wszystkie if (k-start) % 9 in (3, 6)}
                blisko = {k for k in wszystkie if (k-start) % 3}
                self.assertEqual(len(dal)+len(sred)+len(blisko), len(wszystkie))
                self.assertEqual(dal | sred | blisko, wszystkie)
                self.assertLessEqual(max(map(len, (dal, sred, blisko))), 1023)

    def test_strefy(self):
        self.assertIn("limit * (sredni ? 5f : 6f)", M)
        self.assertIn("limit * (sredni ? 2f : 2.4f)", M)
        self.assertIn("gameObject.layer, cam", M)
        self.assertIn("Mathf.MoveTowards", M)
        self.assertIn("noforwardadd", S)
        self.assertIn("grow * szczyt", S)
        for nazwa in ("_R1Strefa", "_R1Srodek"):
            self.assertIn(nazwa, M)
            self.assertIn(nazwa, S)
        for stop in (7.5, 9, 12, 15, 24, 36, 60, 90):
            for rank in (0, .25, .5, .75, 1):
                kres = stop + (.6*stop + 3 - stop)*rank
                self.assertLessEqual(kres, stop)
                self.assertGreaterEqual(kres-3, .6*stop-1e-6)

    def test_materialy(self):
        for nazwa, shader in (("R1Kepy", S), ("R1Trawa", G)):
            self.assertIn('Shader.Find("Braxhorn/'+nazwa+'")', B)
            self.assertIn('Shader "Braxhorn/'+nazwa+'"', shader)
        self.assertIn("Mathf.Min(6, info", B)
        self.assertIn("_C5", S)
        self.assertIn("-.565*n.x + .825*n.y", G)
        self.assertIn("step(max(mu.x,mu.y), 1)", G)
        self.assertIn("if (list.Count >= budzet) return;", B)
        self.assertIn("EditorUtility.SetDirty(maska)", B)

    def test_btm1(self):
        path = Path(os.environ.get("R1_MASKA", T / "osiedle_bdg/gen/osiedle_trawa_maska.bin"))
        if not path.exists():
            self.skipTest("Podaj R1_MASKA, aby sprawdzić gotową maskę Bydgoszczy")
        raw = gzip.decompress(path.read_bytes())
        magic, x0, z0, krok, y, w, h = struct.unpack_from("<4sffffii", raw)
        self.assertEqual(magic, b"BTM1")
        self.assertEqual(w*h, 8*(len(raw)-28))
        self.assertGreater(krok, 0)
        self.assertGreater(sum(v.bit_count() for v in raw[28:]), 10000)
        self.assertAlmostEqual(y, .08 * 1.294, places=4)
        self.assertIn("maska.Trawa(x, z)", M)


if __name__ == "__main__":
    unittest.main()
