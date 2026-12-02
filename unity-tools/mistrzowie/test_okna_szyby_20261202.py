"""MIASTO MISTRZÓW - 2.12.2026 (owner 18:01 "Wszystkie policyjne samochody są szyby zjebane. A one muszą być"; 18:03
"wycinasz szyby, całkowicie ... i wstawiasz szybę z uszczelką"; 18:12 "Jeżeli nie ma wnętrza, to masz zrobić wnętrze
samochodu"): klasyki/okna.py cuts each painted window out of the closed Tripo shell exactly along its outline (1.5 cm of
rubber left round it) and puts a new clear pane in; klasyki/szyby.py makes the cabin behind it dark, lines a single-layer
shell from inside and furnishes an empty one. Checked on small made-up meshes, and the game's glass see-through."""
import importlib.util
import sys
import unittest
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
KL = ROOT / "unity-tools/mistrzowie/klasyki"
sys.dont_write_bytecode = True


def mod(name):
    spec = importlib.util.spec_from_file_location(name + "_test", KL / (name + ".py"))
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m); return m


OK = mod("okna"); SZ = mod("szyby")
# view L: looking from +x, u = -z, v = y, depth = x (as tekstura.WIDOKI)
WIDOKI = {"L": (np.array([1.0, 0, 0]), lambda p: (-p[..., 2], p[..., 1]))}


def z_widoku(widok, u, v, dep):
    return np.stack([dep, v, -u], -1)


def bok(n=41):
    """a car's left side: the plane x = 1 over z in [-1, 1], y in [0, 2] (u = -z, v = y)"""
    zs = np.linspace(-1, 1, n); ys = np.linspace(0, 2, n); Z, Y = np.meshgrid(zs, ys)
    P = np.stack([np.ones(Z.size), Y.ravel(), Z.ravel()], 1)
    idx = np.arange(n * n).reshape(n, n); F = []
    for j in range(n - 1):
        for i in range(n - 1):
            a, b, c, d = idx[j, i], idx[j, i + 1], idx[j + 1, i + 1], idx[j + 1, i]
            F += [(a, b, c), (a, c, d)]
    return P, np.array(F)


class Wymiana(unittest.TestCase):
    def test_window_cut_along_its_outline_and_glass_in(self):
        P, I = bok()
        N = np.tile([1.0, 0, 0], (len(P), 1)); U = np.stack([P[:, 2] * .5 + .5, P[:, 1] * .5], 1)
        part = np.zeros(len(I), int)
        okno = np.array([(-.43, .62), (.47, .62), (.47, 1.38), (-.43, 1.38)])     # off the grid's lines on purpose
        geom = [dict(widok="L", box=(-.5, .5, .5, 1.5), kadluby=[okno], kp=np.array([1.0, 0, 0, 0, 0, 0]))]
        log = []
        P2, N2, U2, I2, part2, panes = OK.wymien(P, N, U, I, part, geom, 0.0, WIDOKI, z_widoku, log)
        self.assertEqual(len(panes), 1)
        zost = part2 == 0; c = P2[I2[zost]]
        u, v = -c[..., 2], c[..., 1]
        # no body face reaches into the hole (the outline 1.5 cm in), the rubber's 1.5 cm kept round it
        wew = (u > -.43 + .015 + 1e-6) & (u < .47 - .015 - 1e-6) & (v > .62 + .015 + 1e-6) & (v < 1.38 - .015 - 1e-6)
        self.assertFalse(wew.all(1).any())
        tri_c = c.mean(1); cu, cv = -tri_c[:, 2], tri_c[:, 1]
        self.assertFalse(((cu > -.41) & (cu < .45) & (cv > .64) & (cv < 1.36)).any())
        # the body's area: the whole side less exactly the hole
        def pole(PP, II):
            t = PP[II]; return float(np.linalg.norm(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), axis=1).sum() / 2)
        dziura = (.90 - .03) * (.76 - .03)
        self.assertAlmostEqual(pole(P2, I2[zost]), 4.0 - dziura, places=3)
        # the new glass: the hole's size, 4 mm in from the side, facing out
        pos, nrm, tri, area = panes[0]
        self.assertAlmostEqual(area, dziura, places=3)
        self.assertTrue(np.allclose(pos[:, 0], 1.0 - .004))
        self.assertGreater(nrm[:, 0].mean(), .99)
        # the cut faces' texture coordinates interpolated, not invented: on the side's own mapping
        self.assertTrue(np.allclose(U2[I2[zost]][..., 0], P2[I2[zost]][..., 2] * .5 + .5, atol=1e-9))


class Wnetrze(unittest.TestCase):
    def test_inner_layer_is_inside(self):
        # a closed shell of two layers 1 cm apart (Tripo's): only the outer one seen from outside
        def szescian(h, n=8):
            P, F = [], []
            for os_ in range(3):
                for sg in (-1, 1):
                    a_, b_ = [k for k in range(3) if k != os_]
                    g = np.linspace(-h, h, n + 1); A, B = np.meshgrid(g, g)
                    V = np.zeros((A.size, 3)); V[:, os_] = sg * h; V[:, a_] = A.ravel(); V[:, b_] = B.ravel()
                    idx = np.arange(A.size).reshape(n + 1, n + 1) + len(P) * 0 + sum(len(p) for p in P)
                    for j in range(n):
                        for i in range(n):
                            F += [(idx[j, i], idx[j, i + 1], idx[j + 1, i + 1]), (idx[j, i], idx[j + 1, i + 1], idx[j + 1, i])]
                    P.append(V)
            return np.concatenate(P), np.array(F)
        P1, F1 = szescian(1.0); P2, F2 = szescian(.99)
        P = np.concatenate([P1, P2]); I = np.concatenate([F1, F2 + len(P1)])
        zew = SZ.zewnetrzne(P, I, np.ones(len(I), bool))
        self.assertTrue(zew[:len(F1)].all()); self.assertFalse(zew[len(F1):].any())

    def test_lining_moved_in(self):
        P, I = bok(11)
        V, F, vn = SZ.podszycie(P, I, np.arange(len(I)), np.array([0.0, 1.0, 0.0]), cel=100)
        self.assertLessEqual(len(F), 100)
        self.assertTrue(np.allclose(V[:, 0], .98, atol=1e-6))                         # 2 cm in, toward the cabin


class Gra(unittest.TestCase):
    def test_glass_see_through_and_the_cut_on(self):
        # the see-through glass in Unity waits as a patch (klasyki/czesci/szyba_jasna_unity.patch): only with a new pack of
        # cars that have their cabins (the old pack's cars have none)
        patch = (KL / "czesci" / "szyba_jasna_unity.patch").read_text(encoding="utf-8")
        self.assertIn('Surface("klasyki_szyba", new Color(.10f, .13f, .14f, .47f), .04f, .05f, null, true)', patch)
        src = (KL / "przygotuj_klasyki.py").read_text(encoding="utf-8")
        self.assertIn("OK.wymien(", src); self.assertIn("SZ.wnetrze(", src)
        self.assertIn('r["part"][r["part"] == -1] = -9', src)                       # Tripo's painted glass gone


if __name__ == "__main__":
    unittest.main()
