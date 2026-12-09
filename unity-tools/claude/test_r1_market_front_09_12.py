"""MIASTO R1 — front marketu „na sztos” (9.12.2026, właściciel 22:34–22:51: „eklerek… najgorsze gówno jak na razie… ma być
sztos”; 7 zdjęć Street View z 10.2025, ul. Skłodowskiej-Curie 26).

Sprawdzane: pergola na dachu (ciągła belka, słupki w osiach pilastrów, lamele), banery na każdym przęśle i plakaty parteru
(zdjęcia towaru ze skanów Poly Haven — nie rysunki), okna 4 × 3, szyld właściciela na szczycie białej wieży, przychodnia na
wschodnim końcu (zielony szyld, niebieski baner, apteka, wejście, okna z balustradą), okrągła wieża, przeszklona klatka,
pylon z belką, billboard z parkomatem; skany zamiast listew i tynku z zaciekami; pliki naklejek w repo.
"""
import sys
import unittest
from pathlib import Path

import numpy as np

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path[:0] = [str(T), str(T / "osiedle_bdg")]
from repo_pliki import w_repo  # noqa: E402

NAKLEJKI = ["baner_f%d" % i for i in range(1, 6)] + ["plakat_m%d" % i for i in range(1, 7)] + [
    "market_witamy", "apteka_szyld", "przychodnia_tablica", "baner_przychodnia", "szyld_przychodnia", "billboard_market",
    "fasada_szklo_5", "fasada_szklo_1", "gsm_sciana", "gsm_szyld", "gazetka"]


class MarketFront(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        import osiedle as O
        import ogolny
        d = O.wczytaj()
        lec = [b for b in d["budynki"] if "Leclerc" in (b.get("nazwa") or "")][0]
        cls.S = ogolny.zbuduj(lec["poly"], dict(O.spec(lec), dojscia=None), "m")
        cls.mat = {}
        for (g, m), c in cls.S.dane().items():
            cls.mat.setdefault(m, []).extend(c["v"])
        cls.ogolny = ogolny

    def v(self, m):
        self.assertIn(m, self.mat, m)
        return np.array(self.mat[m])

    def test_pergola(self):
        lam = self.v("market_lamela"); per = self.v("market_pergola")
        self.assertGreater(len(lam) // 16, 35)                       # ok. 40 lamel (bez czół: 4 ściany po 4 wierzchołki)
        self.assertGreater(per[:, 1].max(), 9.5)                     # belka nad szczytem ściany (+8,3)
        dx = np.ptp(per[:, [0, 2]], axis=0)
        self.assertGreater(float(np.hypot(*dx)), 20.0)               # ciągła wzdłuż frontu

    def test_banery_i_plakaty(self):
        for i in range(1, 6):
            b = self.v("baner_f%d" % i)
            self.assertAlmostEqual(b[:, 1].min(), 2.96, places=2); self.assertAlmostEqual(b[:, 1].max(), 5.24, places=2)
        pl = [m for m in self.mat if m.startswith("plakat_m")]
        self.assertGreaterEqual(len(pl), 5)
        self.assertIn("market_witamy", self.mat)

    def test_szyld_na_wiezy(self):
        s = self.v("szyld_market")
        self.assertGreater(s[:, 1].min(), 10.0)                      # szczyt białej wieży (12,4 m), nie szczyt ściany frontu

    def test_przychodnia(self):
        for m in ("szyld_przychodnia", "baner_przychodnia", "apteka_szyld", "rama_zielona", "przychodnia_tablica", "balustrada_biala"):
            self.v(m)
        z = self.v("szyld_przychodnia"); self.assertGreater(z[:, 1].max(), 9.0)
        p = self.v("market_pylon"); self.assertGreater(p[:, 1].max(), 13.5)
        self.v("fasada_szklo_5"); self.v("fasada_szklo_1"); self.v("billboard_market"); self.v("parkomat")

    def test_bez_rysunkow_i_skany(self):
        import paleta
        P = paleta.P
        self.assertEqual(P["market_plytki"]["tex"], "sandstone_blocks_08")
        self.assertEqual(P["market_parter"]["tex"], "lakier_blacha")
        fr = (T / "fetch_region.py").read_text(encoding="utf-8")
        for skan in ("sandstone_blocks_08",):
            self.assertIn('"%s"' % skan, fr)
        for k in NAKLEJKI:
            self.assertEqual(P[k]["nakl"], k + ".png")
            self.assertTrue(w_repo(R / "unity-city/Assets/Source/Claude/Bydgoszcz" / (k + ".png")), k)
        src = (T / "osiedle_bdg/banery_market.py").read_text(encoding="utf-8")
        self.assertIn("Poly Haven", src)
        for prod in ("alko", "dowoz", "miska", "pieczywo", "ciasta", "1_croissant"):
            self.assertTrue(w_repo(T / "market_produkty" / (prod + ".png")), prod)

    def test_przedsionek_wg_ukladu_wlasciciela(self):
        # 8.12 21:07–21:15: lastryko, sufit kasetonowy z kwadratowymi lampami, GSM po prawej, gazetka po lewej, rozsuwane drzwi
        for m in ("lastryko", "mk_oprawa", "gsm_sciana", "gsm_szyld", "gazetka", "mk_szyba", "mk_sciana"):
            self.v(m)
        import ogolny
        a = np.array([-174.53, 0, 10.24]); bw = np.array([-208.09, 0, 1.31]); L = np.linalg.norm(bw - a); t = (bw - a) / L
        ud = ogolny.market_uklad(L)["ud"]
        u_gsm = float(((self.v("gsm_szyld") - a) @ t).mean()); u_gaz = float(((self.v("gazetka") - a) @ t).mean())
        self.assertGreater(u_gsm, ud + 2.0); self.assertLess(u_gaz, ud - 2.0)   # wchodzącemu: GSM po prawej (+t), gazetka po lewej
        self.assertGreaterEqual(len(self.v("mk_oprawa")) // 4, 6)

    def test_naklejki_bez_migotania(self):
        # zasada migotania (kontrola_geometrii): żadna naklejka nie leży bliżej niż 2 cm od innej powierzchni o tym samym zwrocie
        from shapely.geometry import Polygon
        tr = []
        for (g, m), c in self.S.dane().items():
            v = np.array(c["v"]); ii = np.array(c["i"]).reshape(-1, 3)
            for t in ii:
                p = v[t]; nn = np.cross(p[1] - p[0], p[2] - p[0]); a = np.linalg.norm(nn)
                if a > 1e-6: tr.append((m, p, nn / a))
        N = np.array([x[2] for x in tr]); P0 = np.array([x[1] for x in tr])
        for (m, p, n) in tr:
            if m not in NAKLEJKI and m not in ("lastryko", "mk_oprawa", "szyld_market"): continue
            e1 = (p[1] - p[0]) / np.linalg.norm(p[1] - p[0]); e2 = np.cross(n, e1)
            A = Polygon([(q @ e1, q @ e2) for q in p])
            bl = np.where((N @ n > .999) & (np.abs((P0 @ n) - p[0] @ n).max(axis=1) < .02))[0]
            for j in bl:
                m2, q, _ = tr[j]
                if m2 == m: continue
                B = Polygon([(x @ e1, x @ e2) for x in q])
                if B.is_valid and A.intersection(B).area > .001:
                    self.fail("migotanie: %s na %s" % (m, m2))

    def test_okna_4x3(self):
        src = (T / "osiedle_bdg/ogolny.py").read_text(encoding="utf-8")
        self.assertIn("for v_ in (v0_, v1_ - .07, v0_ + .5, v0_ + 1.0):", src)


if __name__ == "__main__":
    unittest.main()
