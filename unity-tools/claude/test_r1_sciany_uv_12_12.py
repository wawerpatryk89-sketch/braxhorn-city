"""Lukarny i naczółki z oryginalnego rynek.bin. UV0 i osie w metrach."""
import gzip
import re
import struct
import unittest
from pathlib import Path

import numpy as np


T = Path(__file__).resolve().parent
REGION = T.parents[1] / "unity-city/Assets/Editor/Claude/Region"


def elewacje():
    with gzip.open(T / "rynek_bdg/gen/rynek.bin") as f:
        def liczba():
            return struct.unpack("<I", f.read(4))[0]
        def pole():
            return f.read(liczba())
        if f.read(4) != b"BYD2":
            raise ValueError("Brak BYD2")
        pole()
        for _ in range(liczba()):
            g, m = pole().decode(), pole().decode()
            nv, ni = liczba(), liczba()
            v = np.frombuffer(f.read(56 * nv), "<f4").reshape(-1, 14)
            i = np.frombuffer(f.read(4 * ni), "<u4").reshape(-1, 3)
            if re.fullmatch(r"k\d+#\d+", g) and (m == "opaska" or m.startswith(("k_", "dl_", "s_", "c_"))):
                yield g, m, v, i


def przypadki(m, v, i):
    jedyne = np.bincount(i.ravel(), minlength=len(v)) == 1
    warunek = jedyne & (abs(v[:, 4]) < .001) & (~v[:, 12:14].any(axis=1))
    j = np.flatnonzero(warunek[i].all(1) & (~v[i[:, 0], 10:12].any(axis=1)))
    a, b, c = v[i[j].T].astype("f8")
    p, q = b[:, :3] - a[:, :3], c[:, :3] - a[:, :3]
    ub, vb = b[:, 10:12].T
    uc, vc = c[:, 10:12].T
    def blisko(x, y):
        return abs(x-y) < .003
    def dl(d):
        return np.linalg.norm(d[:, [0, 2]], axis=1)
    bok = ((m != "opaska") & (ub == 0) & (uc > .05) & blisko(vb, 1.45) & blisko(vc, 1.45) &
           blisko(p[:, 1], 1.45) & blisko(q[:, 1], 1.45) & (dl(q) < .003) & blisko(dl(p), uc))
    szczyt = ((vb == 0) & (ub > .3) & blisko(2*uc, ub) & blisko(q[:, 1], 0) & (dl(p - q*.5) < .003))
    if m == "opaska":
        szczyt &= blisko(vc, .3) & blisko(p[:, 1], .27) & blisko(dl(q), ub-.2)
    else:
        szczyt &= blisko(vc, .5) & blisko(p[:, 1], .48) & blisko(ub, 1.3) & blisko(dl(q), 1.3)
    return j[bok], j[szczyt]


def osie(p, q, s, t):
    det = s[:, 0] * t[:, 1] - s[:, 1] * t[:, 0]
    return ((p*t[:, 1:] - q*s[:, 1:]) / det[:, None],
            (q*s[:, :1] - p*t[:, :1]) / det[:, None])


class ScianyUV(unittest.TestCase):
    def test_import(self):
        importer = (REGION / "BraxBydgoszcz.cs").read_text(encoding="utf-8")
        kod = (REGION / "BraxR1ScianyUV.cs").read_text(encoding="utf-8")
        i = importer.index("BraxR1ScianyUV.Popraw(")
        self.assertIn('przedrostek == "rynek"', importer[i-230:i])
        self.assertLess(i, importer.index("mesh.uv = uv", i))
        self.assertIn("uzycia[j] == 1", kod)
        self.assertIn("uv[b] = uv[c]", kod)
        self.assertIn("uv[c] = staryB", kod)

    def test_izolowane_trojkaty_i_kierunki_teksturowania(self):
        grupy = set()
        boki = szczyty = naczolki = 0
        pole = 0.
        for g, m, v, i in elewacje():
            bok, szczyt = przypadki(m, v, i)
            zmien = np.r_[bok, szczyt]
            if not len(zmien):
                continue
            grupy.add(g)
            boki += len(bok)
            if m == "opaska":
                naczolki += len(szczyt)
            else:
                szczyty += len(szczyt)
            a, b, c = v[i[zmien].T].astype("f8")
            p, q = b[:, :3] - a[:, :3], c[:, :3] - a[:, :3]
            n = np.cross(p, q)
            dl = np.linalg.norm(n, axis=1)
            pole += dl.sum() * .5
            self.assertTrue((((n/dl[:, None])[:, None] * v[i[zmien], 3:6]).sum(2) > .999).all())
            s, t = b[:, 10:12], c[:, 10:12]
            _, pion = osie(p, q, s, t)
            self.assertTrue((np.linalg.norm(pion[:, [0, 2]], axis=1) > .6).all())
            poziom, pion = osie(p, q, t, s)
            self.assertTrue((abs(poziom[:, 1]) < .001).all())
            self.assertTrue((np.linalg.norm(pion[:, [0, 2]], axis=1) < .001).all())
            self.assertTrue((pion[:, 1] > .89).all())
            poprawione = v.copy()
            ib, ic = i[zmien, 1], i[zmien, 2]
            poprawione[ib, 10:12], poprawione[ic, 10:12] = t, s
            self.assertFalse(any(len(x) for x in przypadki(m, poprawione, i)))
            self.assertTrue(np.array_equal(poprawione[:, 12:14], v[:, 12:14]))
        self.assertEqual((len(grupy), boki, szczyty, naczolki), (252, 620, 620, 819))
        self.assertAlmostEqual(pole, 998.716, places=2)


if __name__ == "__main__":
    unittest.main()
