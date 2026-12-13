"""Orientacja reliefu na oryginalnych siatkach BYD2, bez uruchamiania Unity."""
import gzip
import struct
import unittest
from pathlib import Path

import numpy as np

T = Path(__file__).resolve().parent
REGION = T.parents[1] / "unity-city/Assets/Editor/Claude/Region"


def siatki():
    with gzip.open(T / "osiedle_bdg/gen/osiedle.bin") as f:
        def liczba():
            return struct.unpack("<I", f.read(4))[0]

        def pole():
            return f.read(liczba())

        if f.read(4) != b"BYD2":
            raise ValueError("format osiedle.bin")
        pole()
        for _ in range(liczba()):
            pole()
            nazwa = pole().decode()
            nv, ni = liczba(), liczba()
            v = np.frombuffer(f.read(nv * 56), "<f4").reshape(-1, 14)
            idx = np.frombuffer(f.read(ni * 4), "<u4").reshape(-1, 3)
            if nazwa in ("market_elewacja", "market_bialy", "beton_balkon", "parapet", "tynk_szary"):
                yield nazwa, v.astype(float), idx


class StyczneOsiedla(unittest.TestCase):
    def test_korekta_po_wczytaniu_geometrii(self):
        importer = (REGION / "BraxBydgoszcz.cs").read_text(encoding="utf-8")
        kod = (REGION / "BraxR1StyczneOsiedla.cs").read_text(encoding="utf-8")
        i = importer.index("BraxR1StyczneOsiedla.Popraw(")
        self.assertLess(importer.index("mesh.SetTriangles(idx, 0)"), i)
        self.assertLess(i, importer.index("doZapisu.Add(", i))
        self.assertIn('przedrostek == "osiedle"', importer[i-260:i])
        self.assertIn('!mat.GetTexture("_BumpMap")', kod)
        self.assertIn("(strona > 0f) == (det > 0f)", kod)
        self.assertIn("w == 0 || w == 2", kod)
        self.assertIn("mesh.tangents = tg", kod)
        for nazwa in ("mesh.uv", "mesh.vertices", "mesh.normals", "mesh.triangles"):
            self.assertNotIn(nazwa, kod)

    def test_binormalna_zgodna_z_rosnacym_v(self):
        # Porównujemy znak z orientacji trójkąta z niezależną pochodną pozycji po V.
        def dot(a, b):
            return (a * b).sum(axis=1)

        pion = poziom = odwrocone = 0
        for nazwa, v, idx in siatki():
            a, b, c = v[idx.T]
            p, q = (b - a)[:, :3], (c - a)[:, :3]
            s, t = (b - a)[:, 10:12], (c - a)[:, 10:12]
            det = s[:, 0] * t[:, 1] - s[:, 1] * t[:, 0]
            n = a[:, 3:6]
            strona = dot(np.cross(p, q), n)
            dobre = (abs(det) > 1e-7) & (abs(strona) > 1e-7)
            w = np.sign(strona * det)
            v_rosnie = (q * s[:, :1] - p * t[:, :1]) * np.sign(det[:, None])
            bitangent = np.cross(n, a[:, 6:9])
            self.assertTrue(np.all((dot(bitangent, v_rosnie) * w)[dobre] > 0), nazwa)
            sciana = dobre & (abs(n[:, 1]) < .01)
            if nazwa in ("market_elewacja", "tynk_szary"):
                self.assertTrue(np.all(w[sciana] == a[sciana, 9]), nazwa)
                pion += sciana.sum()
            gora = dobre & (abs(n[:, 1]) > .99)
            poziom += gora.sum()
            odwrocone += np.sum(gora & (w != a[:, 9]))
        self.assertGreater(pion, 100)
        self.assertGreater(poziom, 100)
        self.assertGreater(odwrocone, 100)


if __name__ == "__main__":
    unittest.main()
