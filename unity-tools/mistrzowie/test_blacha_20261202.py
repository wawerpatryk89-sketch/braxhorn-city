"""MIASTO MISTRZÓW - 2.12.2026 (owner 16:46 "fałdy na karoserii ... lakier musi być odnowiony"; 17:19 "To jeszcze nie to";
"Przebuduj przód"): klasyki/blacha.py straightens a classic's sheet metal and gives its paint one coat. Checked here on
small made-up meshes: a dented panel put back on its surface (and its inner layer kept 1 cm behind, never through it),
the faces behind a new pane found as the inside, the paint told from trim by hue, a boxy front's dents out - and the
pipeline calling it only for the vehicles listed in BLACHA (the method crumpled the Milicja: never all at once)."""
import ast
import importlib.util
import sys
import unittest
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
KL = ROOT / "unity-tools/mistrzowie/klasyki"
sys.dont_write_bytecode = True
spec = importlib.util.spec_from_file_location("blacha_test", KL / "blacha.py")
BL = importlib.util.module_from_spec(spec); spec.loader.exec_module(BL)


def siatka(nx, ny, f, x0=0.0, x1=1.0, y0=0.0, y1=1.0):
    """a grid sheet z = f(x, y), two triangles a cell"""
    xs = np.linspace(x0, x1, nx); ys = np.linspace(y0, y1, ny); X, Y = np.meshgrid(xs, ys)
    P = np.stack([X.ravel(), Y.ravel(), f(X.ravel(), Y.ravel())], 1)
    idx = np.arange(nx * ny).reshape(ny, nx); F = []
    for j in range(ny - 1):
        for i in range(nx - 1):
            a, b, c, d = idx[j, i], idx[j, i + 1], idx[j + 1, i + 1], idx[j + 1, i]
            F += [(a, b, c), (a, c, d)]
    return P, np.array(F)


class Panele(unittest.TestCase):
    def test_dents_out_inner_layer_behind(self):
        rng = np.random.default_rng(3)
        gladka = lambda x, y: 1.0 + .02 * x * x
        P1, F1 = siatka(41, 41, lambda x, y: gladka(x, y) + .012 * np.exp(-((x - .5) ** 2 + (y - .5) ** 2) / .01) + rng.normal(0, .002, len(x)))
        P2, F2 = siatka(41, 41, lambda x, y: gladka(x, y) - .01)                      # the inner layer, 1 cm behind
        P = np.concatenate([P1, P2]); F = np.concatenate([F1, F2[:, ::-1] + len(P1)])
        ruch = np.ones(len(P), bool)
        brzeg = (P[:, 0] < 1e-6) | (P[:, 0] > 1 - 1e-6) | (P[:, 1] < 1e-6) | (P[:, 1] > 1 - 1e-6); ruch[brzeg] = False
        lak = np.ones(len(F), bool)
        out, n, nv = BL.panele(P, F, ruch, lak, kat_reg=35.0, kat_sas=40.0, min_pole=.1, przod=True)   # (z is the front axis)
        self.assertGreaterEqual(n, 1); self.assertGreater(nv, 1000)
        zew = out[:len(P1)]; wew = out[len(P1):]
        res = zew[:, 2] - gladka(zew[:, 0], zew[:, 1])
        self.assertLess(np.abs(res[~brzeg[:len(P1)]]).max(), .004)                   # the dent and the noise gone
        # the inner layer never through the outer one
        self.assertTrue((wew[:, 2] < gladka(wew[:, 0], wew[:, 1]) - .003).all())


class ZaSzyba(unittest.TestCase):
    def test_behind_a_pane_is_inside(self):
        # a pane at z = 2 facing +z over x, y in [0, 1]; faces at z = 1.5 behind it, and at z = 1.99 its frame
        pos, tri = siatka(51, 51, lambda x, y: np.full_like(x, 2.0))
        nrm = np.tile([0, 0, 1.0], (len(pos), 1))
        Pa, Fa = siatka(5, 5, lambda x, y: np.full_like(x, 1.5), .2, .8, .2, .8)
        Pb, Fb = siatka(5, 5, lambda x, y: np.full_like(x, 1.99), .2, .8, .2, .8)
        Pc, Fc = siatka(5, 5, lambda x, y: np.full_like(x, 1.5), 3.0, 3.5, 3.0, 3.5)  # not behind the pane
        P = np.concatenate([Pa, Pb, Pc]); F = np.concatenate([Fa, Fb + len(Pa), Fc + len(Pa) + len(Pb)])
        w = BL.za_szyba(P, F, [(pos, nrm, tri)])
        self.assertTrue(w[:len(Fa)].all()); self.assertFalse(w[len(Fa):].any())


class Lakier(unittest.TestCase):
    def test_paint_by_hue_trim_and_metal_off(self):
        kol = np.zeros((8, 8, 3), np.uint8); kol[:] = (18, 124, 142)                  # the Nysa's turquoise
        kol[0:2] = (30, 140, 160)                                                       # a lighter patch of it
        kol[4, :] = (17, 17, 19)                                                        # the rubber
        kol[6:8, 0:4] = (240, 240, 236)                                                 # the white roof
        metal = np.zeros((8, 8), np.uint8); metal[6:8, 4:8] = 200                       # chrome
        farby = BL.farby_w_atlasie(kol, metal, [(18, 124, 142), (240, 240, 236), (74, 130, 156)], prog=.01)
        self.assertEqual(len(farby), 2)                                                 # the old sampled colour is gone
        p = BL.maska_lakieru(kol, metal, farby)
        self.assertTrue((p[0:2, 1:7] == 0).all())                                       # the lighter patch is the paint
        self.assertTrue((p[4] == -1).all())                                             # the rubber is not
        self.assertTrue((p[6:8, 4:8] == -1).all())                                      # nor the chrome


class Pipeline(unittest.TestCase):
    def test_only_the_listed_vehicles(self):
        src = (KL / "przygotuj_klasyki.py").read_text(encoding="utf-8")
        tree = ast.parse(src)
        blacha = next(n for n in tree.body if isinstance(n, ast.Assign) and getattr(n.targets[0], "id", "") == "BLACHA")
        nazwy = [k.value for k in blacha.value.keys]
        self.assertEqual(nazwy, ["nysa_bus"])
        self.assertIn("if name in BLACHA:", src)
        self.assertNotIn('if m["typ"] != "motor":\n        r["P"]', src)
        # the panes' outlines smoothed (no saw teeth, no shard past a pillar)
        self.assertIn("gladka=True", src)


if __name__ == "__main__":
    unittest.main()
