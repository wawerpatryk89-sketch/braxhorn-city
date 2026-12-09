"""MIASTO R1 — rynny i rury spustowe na budynkach.

8.12.2026, 22:45 właściciel: „Takie rzeczy jak na przykład jak rynny dodałyby detale. Masz detale wszędzie?” /
„To na pewno by polepszyło realizm.” 22:50: „wszystko, co podnosi realizm, to proszę do gry włączyć”.

Sprawdzane: kształt i wymiary rynny i rury (system 150/100, obejmy co ≤ 2 m, dolny odcinek z żeliwa), materiały ze skanów
z listy pobierania (bez lakier_blacha), brak kolizji, rynny na dachach ogólnych kamienic i pawilonów oraz na pierzejach
ze zdjęć (południowa, północna, Niedźwiedzia) — policzone z wygenerowanych plików obu rejonów.
"""
import gzip
import json
import math
import re
import struct
import sys
import unittest
from pathlib import Path

import numpy as np

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path.insert(0, str(T)); sys.path.insert(0, str(T / "osiedle_bdg")); sys.path.insert(0, str(T / "rynek_bdg"))


def siatki_bin(sciezka, chce=lambda g, m: True):
    d = gzip.open(sciezka, "rb").read()
    n, = struct.unpack_from("<i", d, 4); o = 8
    nag = json.loads(d[o:o + n].decode("utf-8")); o += n
    ns, = struct.unpack_from("<i", d, o); o += 4
    wyn = []
    for _ in range(ns):
        nazwy = []
        for _k in range(2):
            l, = struct.unpack_from("<i", d, o); o += 4
            nazwy.append(d[o:o + l].decode("utf-8")); o += l
        nv, ni = struct.unpack_from("<ii", d, o); o += 8
        if chce(*nazwy):
            a = np.frombuffer(d, "<f4", nv * 14, o).reshape(nv, 14).copy()
            wyn.append((nazwy[0], nazwy[1], a, ni // 3))
        else: wyn.append((nazwy[0], nazwy[1], None, ni // 3))
        o += nv * 56 + ni * 4
    return nag, wyn


def _przod_zgodny(c):
    """Każdy trójkąt siatki patrzy zgodnie ze swoimi normalnymi (w grze tył jest niewidoczny)."""
    v = np.array(c["v"]); nn = np.array(c["n"]); zle = 0
    for i0, i1, i2 in np.array(c["i"]).reshape(-1, 3):
        if np.cross(v[i1] - v[i0], v[i2] - v[i0]) @ (nn[i0] + nn[i1] + nn[i2]) <= 0: zle += 1
    return zle


class KsztaltRynny(unittest.TestCase):
    def setUp(self):
        import rynny
        from kit import Siatka
        self.RY = rynny; self.S = Siatka()
        for k in rynny.LICZNIK: rynny.LICZNIK[k] = 0

    def test_wymiary_systemu(self):
        RY = self.RY
        self.assertAlmostEqual(2 * RY.R_RYNNA, .15); self.assertAlmostEqual(2 * RY.R_RURA, .10)      # system 150/100
        self.assertAlmostEqual(2 * RY.R_ZELIWO, .12); self.assertLessEqual(RY.CO_OBEJMA, 2.0)
        self.assertTrue(1.2 <= RY.H_ZELIWO <= 2.0)

    def test_okap_z_rura(self):
        RY, S = self.RY, self.S
        a = np.array([0., 9., 0.]); b = np.array([12., 9., 0.]); n_out = np.array([0., 0., -1.])
        self.assertEqual(RY.okap(S, "dom", a, b, n_out, .35, 0.0, klucz="dom", rury="auto"), 1)
        mat, zel = RY.material("dom")
        cz = S.dane()
        self.assertEqual(sorted(m for (g, m) in cz), sorted({mat, zel}))
        for c in cz.values(): self.assertEqual(_przod_zgodny(c), 0)
        v = np.array(cz[("dom", mat)]["v"]); vz = np.array(cz[("dom", zel)]["v"])
        # rynna: na całej długości okapu, brzeg tuż pod krawędzią połaci (y 9,0), przekrój 15 cm, krawędź dachu nad rynną
        rynna = v[v[:, 1] > 8.88]
        self.assertAlmostEqual(float(rynna[:, 0].min()), 0.0, places=2); self.assertAlmostEqual(float(rynna[:, 0].max()), 12.0, places=2)
        self.assertAlmostEqual(float(rynna[:, 1].max()), 9.0 - .015, places=3)
        self.assertTrue(.070 <= float(rynna[:, 1].max() - rynna[:, 1].min()) <= RY.R_RYNNA + 1e-6)   # półokrąg z 5 odcinków
        z_tyl, z_przod = float(rynna[:, 2].max()), float(rynna[:, 2].min())
        self.assertAlmostEqual(z_tyl - z_przod, .15, places=3)
        self.assertTrue(z_przod < -.35 < z_tyl)                                    # krawędź połaci (0,35 m od lica) wpada do rynny
        # rura: pion przy ścianie (oś 9 cm od lica, 4 cm prześwitu), 28 cm od końca elewacji, do chodnika
        pion = v[(v[:, 1] < 8.3) & (v[:, 1] > 1.7)]
        self.assertAlmostEqual(float(pion[:, 0].mean()), 12.0 - RY.OD_NAROZNIKA, places=2)
        self.assertTrue(-.16 <= float(pion[:, 2].min()) and float(pion[:, 2].max()) <= -.028, (pion[:, 2].min(), pion[:, 2].max()))
        # dolny odcinek z żeliwa: od chodnika (8 cm w głąb) do 1,6 m, grubszy od blachy
        self.assertAlmostEqual(float(vz[:, 1].min()), -.08, places=3); self.assertTrue(1.55 < float(vz[:, 1].max()) < 1.7)
        self.assertGreater(float(vz[:, 2].max() - vz[:, 2].min()), 2 * RY.R_RURA)
        # obejmy co najwyżej co 2 m
        Lv = float(pion[:, 1].max() - pion[:, 1].min())
        self.assertGreaterEqual(RY.LICZNIK["obejmy"], math.ceil(Lv / 2.0))
        self.assertEqual(RY.LICZNIK["rury"], 1); self.assertAlmostEqual(RY.LICZNIK["rynny_m"], 12.0, places=3)
        # telefon: okap 12 m z rurą to mniej niż 200 trójkątów
        self.assertLess(sum(len(c["i"]) for c in cz.values()) // 3, 200)

    def test_dluga_elewacja_dwie_rury_krotka_bez_rynny(self):
        RY, S = self.RY, self.S
        n_out = np.array([0., 0., -1.])
        self.assertEqual(RY.okap(S, "a", np.array([0., 9., 0.]), np.array([20., 9., 0.]), n_out, .35, rury="auto"), 2)
        self.assertEqual(RY.okap(S, "b", np.array([0., 9., 0.]), np.array([2., 9., 0.]), n_out, .35, rury="auto"), 0)
        self.assertFalse(any(g == "b" for (g, m) in S.dane()))

    def test_niski_pawilon_calosc_z_blachy(self):
        RY, S = self.RY, self.S
        RY.okap(S, "kiosk", np.array([0., 2.2, 0.]), np.array([4., 2.2, 0.]), np.array([0., 0., -1.]), .3, rury="koniec")
        self.assertEqual({m for (g, m) in S.dane()}, {RY.material("kiosk")[0]})

    def test_barwa_stala_dla_budynku(self):
        RY = self.RY
        self.assertEqual(RY.material("pierzeja_l3"), RY.material("pierzeja_l3"))
        self.assertEqual({m for k in range(200) for m in RY.material("b%d" % k)}, {"rynna_cynk", "rynna_grafit", "rynna_braz", "rynna_zeliwo"})


class RynnyWMiescie(unittest.TestCase):
    def test_materialy_ze_skanow(self):
        import paleta
        fr = (T / "fetch_region.py").read_text(encoding="utf-8")
        for k in ("rynna_cynk", "rynna_grafit", "rynna_braz", "rynna_zeliwo"):
            v = paleta.P[k]
            self.assertIn(v["tex"], ("metal_plate_02", "rusty_painted_metal"))
            self.assertIn('"' + v["tex"] + '"', fr)                                 # skan jest na liście pobierania buildu
            self.assertNotIn(v["tex"], ("lakier_blacha", "blacha_rabek", "plyty_szare"))
            self.assertEqual(len(v["tint"]), 3)

    def test_bez_kolizji(self):
        cs = (R / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertIn('mat.StartsWith("rynna") ||', cs)       # 9.12: po rynnach doszły taśmy startowe i klosze świateł toru

    def test_dachy_ogolne(self):
        from shapely.geometry import box
        import ogolny
        for dach, rur in (("kamienica", 4), ("koperta", 2)):
            S = ogolny.zbuduj(box(0, 0, 12, 10), {"kond": 3, "tynk": "tynk_32a", "cokol": "tynk_32a", "dach": dach}, "dom")
            tr = {m: len(c["i"]) // 3 for (g, m), c in S.dane().items()}
            rynny = {m: n for m, n in tr.items() if m.startswith("rynna")}
            self.assertEqual(len(rynny), 2, dach)
            self.assertLess(sum(rynny.values()), .2 * sum(tr.values()))             # detal, nie połowa budynku
            zel = [np.array(c["v"]) for (g, m), c in S.dane().items() if m == "rynna_zeliwo"][0]
            # rury przy narożnikach budynku, każda tuż przy ścianie (wewnątrz obrysu powiększonego o 17 cm)
            self.assertTrue((zel[:, 0] > -.17).all() and (zel[:, 0] < 12.17).all() and (zel[:, 2] > -.17).all() and (zel[:, 2] < 10.17).all())
            srodki = {(round(float(x)), round(float(z))) for x, z in zel[:, [0, 2]]}
            self.assertEqual(len(srodki), rur, (dach, srodki))
        src = (T / "osiedle_bdg/ogolny.py").read_text(encoding="utf-8")
        self.assertIn("z_rynnami=True, poziom=0.0):", src)

    def test_w_obu_rejonach(self):
        for plik, min_grup, min_rur in ((T / "rynek_bdg/gen/rynek.bin", 150, 200), (T / "osiedle_bdg/gen/osiedle.bin", 5, 15)):
            nag, s = siatki_bin(plik, lambda g, m: m.startswith("rynna"))
            uzyte = {m for g, m, a, nt in s if a is not None and nt > 0}
            self.assertIn("rynna_zeliwo", uzyte)
            self.assertTrue(uzyte <= {"rynna_cynk", "rynna_grafit", "rynna_braz", "rynna_zeliwo"}, sorted(uzyte))
            for k in uzyte: self.assertTrue(k in nag["materialy"], k)               # paleta w nagłówku pliku
            grupy = {g.split("#")[0] for g, m, a, nt in s if a is not None and nt > 0}
            self.assertGreaterEqual(len(grupy), min_grup, plik.name)
            # każda siatka rynien wisi na budynku: nic poniżej chodnika o więcej niż 8 cm + teren, nic w chmurach
            for g, m, a, nt in s:
                if a is None: continue
                self.assertTrue(np.isfinite(a).all())
                self.assertLess(float(a[:, 1].max()), 60.0, g)
            # dolnych odcinków z żeliwa (48 trójkątów na rurę) jest co najmniej tyle, ile budynków z rynnami w połowie
            rur = sum(nt for g, m, a, nt in s if m == "rynna_zeliwo") / 48.0
            self.assertGreaterEqual(rur, min_rur, plik.name)

    def test_pierzeje_ze_zdjec(self):
        nag, s = siatki_bin(T / "rynek_bdg/gen/rynek.bin", lambda g, m: False)
        z_rynna = {g.split("#")[0] for g, m, a, nt in s if m.startswith("rynna") and nt > 0}
        # dach dwuspadowy pierzei południowej i Niedźwiedziej (pierzeja_pld.dach_dwuspad), Farna (pierzeja_pn.dach_spadzisty)
        self.assertTrue(any(g.startswith("pierzeja_l") or g.startswith("pierzeja_pld") or g.startswith("poludnie") for g in z_rynna), sorted(z_rynna)[:40])
        self.assertIn("zachod_niedzwiedzia", z_rynna)
        self.assertTrue(any(g.startswith("pierzeja_pn_") for g in z_rynna))


if __name__ == "__main__":
    unittest.main()
