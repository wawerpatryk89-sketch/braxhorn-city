"""UV2 wnętrz i szkło. Źródłowe osiedle.bin, rynek.bin i stadion."""
from osiedle_bdg.warstwa_stadionu import otworz_byd2
import struct
import unittest
from pathlib import Path

import numpy as np

T = Path(__file__).resolve().parent
REGION = T.parents[1] / "unity-city/Assets/Editor/Claude/Region"


def siatki(dzielnica, materialy):
    with otworz_byd2(T / (dzielnica + "_bdg/gen/" + dzielnica + ".bin")) as f:
        def n():
            return struct.unpack("<I", f.read(4))[0]
        def pole():
            return f.read(n())
        if f.read(4) != b"BYD2":
            raise ValueError(dzielnica)
        pole()
        for _ in range(n()):
            g, m = pole().decode(), pole().decode()
            nv, ni = n(), n()
            v = np.frombuffer(f.read(56 * nv), "<f4").reshape(-1, 14)
            idx = np.frombuffer(f.read(4 * ni), "<u4").reshape(-1, 3)
            if ni and m in materialy:
                yield g, m, v, idx


def zamknieta(quad):
    p = quad[:, :, :3]
    rogi, ids, ile = np.unique(p.reshape(-1, 3), axis=0, return_inverse=True, return_counts=True)
    if len(rogi) != 8 or not np.all(ile == 3):
        return False
    ids = ids.reshape(6, 4)
    krawedzie = set(zip(ids.ravel(), np.roll(ids, -1, axis=1).ravel()))
    if len(krawedzie) != 24 or any((b, a) not in krawedzie for a, b in krawedzie):
        return False
    for tri in ([0, 1, 2], [0, 2, 3]):
        a, b, c = p[:, tri].transpose(1, 0, 2)
        n = np.cross(b - a, c - a)
        n /= np.linalg.norm(n, axis=1)[:, None]
        if not np.all(((a - rogi.mean(0)) * n).sum(1) > 0):
            return False
        if not np.all((quad[:, :, 3:6] * n[:, None]).sum(2) > .999):
            return False
    return True


def odleglosci(q, ramy):
    """Równoległe powierzchnie profili stykających się z wnętrzem tafli."""
    n = q[0, 3:6]
    baza = np.column_stack((np.cross(n, [0, 1, 0]), [0, 1, 0], n))
    srodek = q[:, :3].mean(axis=0)
    polowa = np.ptp((q[:, :3] - srodek) @ baza, axis=0)[:2] / 2
    d = (ramy[:, :, :3] - srodek) @ baza
    dl = np.minimum(polowa, d[:, :, :2].max(1)) - np.maximum(-polowa, d[:, :, :2].min(1))
    styk = (dl.min(1) > .001) & (np.ptp(d[:, :, 2], axis=1) < .001)
    return d[styk, :, 2].mean(1)


class Tafle(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        nazwy = {"mk_szyba", "market_szyba", "market_bialy", "st_szklo", "st_rama_biala", "st_pawilon"}
        cls.s = {(g, m): (v, idx) for g, m, v, idx in siatki("osiedle", nazwy)}

    def test_znacznik_bryly(self):
        importer = (REGION / "BraxBydgoszcz.cs").read_text(encoding="utf-8")
        kod = (REGION / "BraxR1SzybyUV.cs").read_text(encoding="utf-8")
        shader = (REGION.parents[2] / "CityRebuild/Shaders/CityStaticPBR.shader").read_text(encoding="utf-8")
        self.assertIn('mieszane: nazwa == "mk_szyba"', importer)
        self.assertLess(importer.index("mesh.vertices = v"), importer.index("BraxR1SzybyUV.Tafle("))
        self.assertIn("if (Zamknieta(v, n, f))", kod)
        self.assertIn("kolory[j].a = 0", kod)
        self.assertIn("mesh.colors32 = kolory", kod)
        self.assertIn("n[f] * (.03f * k)", kod)
        self.assertIn("_R1Bryly > .5 && i.color.a < .5 && facing < 0", shader)

    def test_gablota_dwa_skrzydla_i_szesc_tafli(self):
        v, idx = self.s["o1#0", "mk_szyba"]
        self.assertEqual(len(v), 96)
        quady = v.reshape(-1, 6, 4, 14).astype("f8")
        self.assertTrue(np.array_equal(idx.reshape(-1, 6), np.arange(24)[:, None]*4 + [0, 1, 2, 0, 2, 3]))
        self.assertEqual([zamknieta(q) for q in quady], [True, True, True, False])
        # Uszkodzenie jednej ściany musi zachować renderowanie dwustronne.
        for j in range(6):
            wadliwy = quady[0].copy()
            wadliwy[j] = wadliwy[j, ::-1].copy()
            wadliwy[j, :, 3:6] *= -1
            self.assertFalse(zamknieta(wadliwy))

    def sprawdz_ramy(self, szklo, ramy, liczba, klub):
        poprawione = 0
        for q in szklo.reshape(-1, 4, 14).astype("f8"):
            y = q[:, 1].min()
            h = np.ptp(q[:, 1])
            w = np.linalg.norm(np.ptp(q[:, [0, 2]], axis=0))
            if klub:
                cel = min(abs(y-1), abs(y-5)) < .003 and abs(h-1.6) < .003 and min(abs(w-1.6), abs(w-1.8)) < .003
            else:
                cel = abs(y-.27) < .003 and abs(h-10.6234) < .003 and abs(w-11.6648) < .003
            d = odleglosci(q, ramy)
            self.assertEqual(bool((abs(d) < .001).any()), cel)
            if cel:
                poprawione += 1
                self.assertEqual((abs(d) < .001).sum(), 12 if klub else 52)
                self.assertEqual(((d > .059) & (d < .081)).sum(), 12 if klub else 52)
                q[:, :3] += q[0, 3:6] * .03
                po = odleglosci(q, ramy)
                self.assertTrue((abs(po) > .029).all())
                self.assertTrue((po < 0).any() and (po > 0).any())
        self.assertEqual(poprawione, liczba)

    def test_ramy_i_pawilon_stadionu_w_byd2(self):
        v, i = self.s["o1#0", "market_bialy"]
        self.sprawdz_ramy(self.s["o1#0", "market_szyba"][0], v[i], 1, False)
        szklo = self.s["stadion#0", "st_szklo"][0]
        def trojkaty(m):
            v, i = self.s["stadion#0", m]
            return v[i]
        self.assertEqual(len(szklo), (28+17)*4)
        self.sprawdz_ramy(szklo, trojkaty("st_rama_biala"), 28, True)
        pawilon = trojkaty("st_pawilon")
        styki = sum((abs(odleglosci(q, pawilon)) < .001).any() for q in szklo.reshape(-1,4,14))
        self.assertEqual(styki,0)


def odwrocone(v, idx, uv):
    a, b, c = v[idx.T]
    p, q = (b-a)[:, :3], (c-a)[:, :3]
    normalne = a[:, 3:6]
    u, w, h = uv[idx.T]
    s, t = w-u, h-u
    det = s[:, 0]*t[:, 1] - s[:, 1]*t[:, 0]
    du = (p*t[:, 1:] - q*s[:, 1:]) * np.sign(det[:, None])
    dv = (q*s[:, :1] - p*t[:, :1]) * np.sign(det[:, None])
    odleglosc = uv[idx, 0] - np.floor(u[:, :1])
    kierunek = (np.cross(normalne, [0, 1, 0]) * du).sum(axis=1)
    return ((abs(normalne[:, 1]) < .001) & (abs(det) >= 1e-7)
            & (kierunek < -.99 * np.linalg.norm(du, axis=1))
            & (dv[:, 1] > .99 * np.linalg.norm(dv, axis=1))
            & (odleglosc.min(axis=1) > .001) & (odleglosc.max(axis=1) < .999))


class SzybyUV(unittest.TestCase):
    def test_zakres_importu(self):
        importer = (REGION / "BraxBydgoszcz.cs").read_text(encoding="utf-8")
        kod = (REGION / "BraxR1SzybyUV.cs").read_text(encoding="utf-8")
        i = importer.index("BraxR1SzybyUV.Popraw(")
        self.assertIn('mn == "okno" || mn == "okno_klatka"', importer[i-140:i])
        self.assertLess(i, importer.index("mesh.uv2 = uv2", i))
        self.assertIn("pok + (1f - (uv2[i].x - pok))", kod)
        self.assertIn("if (rogi != 15)", kod)

    def test_numery_pokoi_i_kondygnacje(self):
        poprawione, puste = {}, set()
        for dzielnica in ("osiedle", "rynek"):
            for g, _, v, i in siatki(dzielnica, ("okno", "okno_klatka")):
                uv = v[:, 12:14].copy()
                if not uv.any():
                    self.assertEqual(len(i), 2)
                    self.assertTrue(np.all(v[:, 3:6] @ v[0, 3:6] >= .999))
                    d = v[:, :3] - v[0, :3]
                    self.assertTrue(np.all(np.abs(d @ v[0, 3:6]) < .001))
                    xy = np.column_stack((d @ np.cross(v[0, 3:6], [0, 1, 0]), d[:, 1]))
                    self.assertTrue((np.ptp(xy, axis=0) > .01).all())
                    xy = (xy - xy.min(axis=0)) / np.ptp(xy, axis=0)
                    self.assertTrue((np.abs(xy - xy.round()) < .001).all())
                    self.assertEqual(len(np.unique(xy.round(), axis=0)), 4)
                    uv[:] = .1 + .8 * xy
                    self.assertTrue(((uv > 0) & (uv < 1)).all())
                    self.assertFalse(odwrocone(v, i, uv).any())
                    puste.add(g)
                    continue
                zle = odwrocone(v, i, uv)
                if not zle.any():
                    continue
                self.assertFalse(np.intersect1d(i[zle], i[~zle]).size)
                ids = np.unique(i[zle])
                nr = np.floor(uv[ids, 0])
                uv[ids, 0] = nr + (1 - (uv[ids, 0] - nr))
                self.assertTrue(np.array_equal(np.floor(uv), np.floor(v[:, 12:14])))
                self.assertTrue(np.array_equal(uv[:, 1], v[:, 13]))
                self.assertFalse(odwrocone(v, i, uv).any())
                poprawione[g] = int(zle.sum())
        self.assertEqual(puste, {"budki_bosna#0", "spichlerna_bud#0"})
        self.assertEqual(poprawione, {"grodzka_brzeg_pzu#0": 28, "spichrz7#0": 16,
                                      "spichrz9#0": 42, "stary_port_sp13#0": 60})


if __name__ == "__main__":
    unittest.main()
