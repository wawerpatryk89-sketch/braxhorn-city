"""MIASTO R1 — front marketu „na sztos” (9.12.2026, właściciel 22:34–22:51: „eklerek… najgorsze gówno jak na razie… ma być
sztos”; 7 zdjęć Street View z 10.2025, ul. Skłodowskiej-Curie 26).

Sprawdzane: pergola na dachu (ciągła belka, słupki w osiach pilastrów, lamele), banery na każdym przęśle i plakaty parteru
(zdjęcia towaru ze skanów Poly Haven — nie rysunki), okna 4 × 3, szyld właściciela na szczycie białej wieży, przychodnia na
wschodnim końcu (zielony szyld, niebieski baner, apteka, wejście, okna z balustradą), okrągła wieża, przeszklona klatka,
pylon z belką, billboard z parkomatem; skany zamiast listew i tynku z zaciekami; pliki naklejek w repo.

10.12 (właściciel 02:41–02:47: „tak ma z przodu wyglądać… każde okienko, każdy detal… trzymaj się tego zdjęcia”; „małych szyldów
nie dawaj… te duże idą w linii”): front wg jego wzoru — 5 dużych banerów w jednej linii przed pilastrami, bez plakatów parteru,
pergola bez lamel (niebo między słupkami), szyld sieci na szczycie białej wieży, przychodnia z jego szyldami, okrągła wieża
i przeszklona klatka na wschodzie, nic za białą wieżą; szyldy właściciela tylko w paczce szyfrowanej.
"""
import sys
import unittest
from pathlib import Path

import numpy as np

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path[:0] = [str(T), str(T / "osiedle_bdg")]
from repo_pliki import w_repo  # noqa: E402

NAKLEJKI = ["baner_f%d" % i for i in range(1, 6)] + [
    "market_witamy", "baner_przychodnia", "szyld_przychodnia", "billboard_market", "szyld_wieza", "przychodnia_drzwi_szyld",
    "przychodnia_gabinety", "apteka_panel", "numer_26n", "plakat_wejscie", "gsm_sciana", "gsm_szyld", "gazetka"]
PRYWATNE = ["baner_f1", "baner_f2", "baner_f3", "baner_f4", "baner_f5", "baner_przychodnia", "szyld_przychodnia", "szyld_wieza",
            "market_witamy", "przychodnia_drzwi_szyld", "przychodnia_gabinety"]


class MarketFront(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        import osiedle as O
        import ogolny
        d = O.wczytaj()
        lec = [b for b in d["budynki"] if "Leclerc" in (b.get("nazwa") or "")][0]
        cls.S = ogolny.zbuduj(O.market_do_wiezy(lec["poly"]), dict(O.spec(lec), dojscia=None), "m")
        cls.mat = {}
        for (g, m), c in cls.S.dane().items():
            cls.mat.setdefault(m, []).extend(c["v"])
        cls.ogolny = ogolny

    def v(self, m):
        self.assertIn(m, self.mat, m)
        return np.array(self.mat[m])

    def ramka(self):
        a = np.array([-174.53, 0, 10.24]); bw = np.array([-208.09, 0, 1.31]); L = np.linalg.norm(bw - a); t = (bw - a) / L
        n = np.array([-t[2], 0, t[0]]); n = n if n[2] > 0 else -n
        return a, t, n, L

    def test_pergola_bez_lamel(self):
        a, t, n, L = self.ramka()
        self.assertNotIn("market_lamela", self.mat)                   # wzór: między słupkami niebo
        per = self.v("market_pergola")
        self.assertGreater(per[:, 1].max(), 12.0)                    # belka nad szczytem ściany (+10,6)
        u = (per - a) @ t
        self.assertGreater(float(np.ptp(u)), 28.0)                   # ciągła od okrągłej wieży do szarej części nad klatką
        self.assertGreaterEqual(len(self.v("stal_ocynk")), 6)        # maszty na dachu

    def test_banery_w_linii_bez_plakatow(self):
        a, t, n, L = self.ramka(); U = self.ogolny.market_uklad(L)
        lo, hi, us = [], [], []
        for i in range(1, 6):
            b = self.v("baner_f%d" % i); lo.append(b[:, 1].min()); hi.append(b[:, 1].max()); us.append(float(((b - a) @ t).mean()))
            self.assertGreater(float(((b - a) @ n).min()), .15)      # przed pilastrami (lico pilastra 0,1 m przed ścianą)
        self.assertLess(np.ptp(lo), .01); self.assertLess(np.ptp(hi), .01)                  # jedna linia
        self.assertEqual(us, sorted(us))                                                       # kolejność ze wzoru
        self.assertLess(max(hi), U["V"](450)); self.assertGreater(min(lo), U["V"](598))       # między pasem nad parterem a oknami
        self.assertFalse([m for m in self.mat if m.startswith("plakat_m")])                   # 02:47: małych szyldów nie dawaj
        for m in ("market_witamy", "plakat_wejscie", "numer_26n", "market_kontener", "bankomat"):
            self.v(m)

    def test_szyld_na_wiezy_i_nic_za_wieza(self):
        a, t, n, L = self.ramka()
        s = self.v("szyld_wieza")
        self.assertGreater(s[:, 1].min(), 11.0)                      # szczyt białej wieży (+13,9)
        for m, v in self.mat.items():
            u = (np.array(v) - a) @ t
            self.assertLess(float(u.max()), L + .1, m)               # 10.12 02:31: za białą wieżą nic nie ma

    def test_przychodnia_i_wschodni_koniec(self):
        a, t, n, L = self.ramka(); U = self.ogolny.market_uklad(L)
        for m in ("szyld_przychodnia", "baner_przychodnia", "przychodnia_drzwi_szyld", "przychodnia_gabinety", "apteka_panel", "rama_zielona",
                  "balustrada_biala", "market_szklo_klatka", "market_pylon", "billboard_market", "parkomat"):
            self.v(m)
        z = self.v("szyld_przychodnia"); self.assertGreater(z[:, 1].max(), 10.0)
        self.assertLess(float(((z - a) @ t).max()), U["uC1"]); self.assertGreater(float(((z - a) @ n).min()), 2.0)
        w = self.v("market_bialy"); self.assertGreater(w[:, 1].max(), 13.5)          # okrągła wieża i biała wieża
        g = self.v("market_szklo_klatka")
        self.assertGreater(float(((g - a) @ t).min()), -10.6)        # nie wchodzi na uliczkę (OSM w128459452)

    def test_skany_i_pliki(self):
        import paleta
        P = paleta.P
        # 10.12 03:34–03:36 („za szary… nie płaskie… tekstury jak na Starym Rynku”): surowe skany, bez przeróbek; szyby jak na Rynku
        self.assertEqual(P["market_plytki"]["tex"], "sandstone_blocks_08")
        self.assertEqual(P["market_bialy"]["tex"], "white_stucco"); self.assertEqual(P["market_parter"]["tex"], "white_stucco")
        self.assertTrue(P["market_szklo"].get("okno") and P["market_szklo_klatka"].get("okno"))
        fr = (T / "fetch_region.py").read_text(encoding="utf-8")
        for skan in ("sandstone_blocks_08", "white_stucco"):
            self.assertIn('"%s"' % skan, fr)
        for k in NAKLEJKI:
            self.assertEqual(P[k]["nakl"], k + ".png")
            self.assertTrue(w_repo(R / "unity-city/Assets/Source/Claude/Bydgoszcz" / (k + ".png")), k)
        # pliki właściciela: tylko paczka szyfrowana; jawnie zamienniki bez nazw sieci i firm (także w nazwach plików)
        import json
        man = json.loads((R / "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-market-01/manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(man["target"], "bydgoszcz_market")
        for k in PRYWATNE:
            self.assertIn("bydgoszcz_market/%s.png" % k, man["files"])
        cs = (R / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertIn('PrywatneMarket = "Assets/Source/Prywatne/Miasto/bydgoszcz_market/"', cs)
        for k in PRYWATNE:
            self.assertIn('"%s"' % k, cs)
        for p_ in (R / "unity-city/Assets/Source/Claude/Bydgoszcz").iterdir():
            self.assertNotRegex(p_.name.lower(), "leclerc|fontes|asklepios|szpital")
        src = (T / "osiedle_bdg/market_szyldy_wzor.py").read_text(encoding="utf-8").lower()
        for z_ in ("asklepios", "fontes", "leclerc"):
            self.assertNotIn(z_, src)

    def test_przedsionek_wg_ukladu_wlasciciela(self):
        # 8.12 21:07–21:15: lastryko, sufit kasetonowy z kwadratowymi lampami, GSM po prawej, gazetka po lewej, rozsuwane drzwi
        for m in ("lastryko", "mk_oprawa", "gsm_sciana", "gsm_szyld", "gazetka", "mk_szyba", "mk_sciana"):
            self.v(m)
        import ogolny
        a = np.array([-174.53, 0, 10.24]); bw = np.array([-208.09, 0, 1.31]); L = np.linalg.norm(bw - a); t = (bw - a) / L
        ud = ogolny.market_uklad(L)["ud"]
        u_gsm = float(((self.v("gsm_szyld") - a) @ t).mean()); u_gaz = float(((self.v("gazetka") - a) @ t).mean())
        self.assertGreater(u_gsm, ud + 1.2); self.assertLess(u_gaz, ud - 1.2)   # wchodzącemu: GSM po prawej (+t), gazetka po lewej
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
            if m not in NAKLEJKI and m not in ("lastryko", "mk_oprawa"): continue
            e1 = (p[1] - p[0]) / np.linalg.norm(p[1] - p[0]); e2 = np.cross(n, e1)
            A = Polygon([(q @ e1, q @ e2) for q in p])
            bl = np.where((N @ n > .999) & (np.abs((P0 @ n) - p[0] @ n).max(axis=1) < .02))[0]
            for j in bl:
                m2, q, _ = tr[j]
                if m2 == m: continue
                B = Polygon([(x @ e1, x @ e2) for x in q])
                if B.is_valid and A.intersection(B).area > .001:
                    self.fail("migotanie: %s na %s" % (m, m2))

    def test_koniec_na_bialej_wiezy_i_hala_w_srodku(self):
        # 10.12 02:31: za białą wieżą nie ma budynku (m2, m4) — obrys ucięty; hala sklepu (C#) mieści się w uciętym obrysie
        import re
        import osiedle as O
        d = O.wczytaj(); lec = [b for b in d["budynki"] if "Leclerc" in (b.get("nazwa") or "")][0]
        Q = O.market_do_wiezy(lec["poly"])
        a = np.array([-174.53, 10.24]); bw = np.array([-208.09, 1.31]); L = np.linalg.norm(bw - a); t = (bw - a) / L
        n = np.array([-t[1], t[0]]); n = n if n[1] > 0 else -n
        self.assertLess(max(float((np.array(p) - a) @ t) for p in Q.exterior.coords), L + .05)
        self.assertLess(Q.area, lec["poly"].area - 800)
        cs = (R / "unity-city/Assets/Editor/Claude/Region/BraxSupermarket.cs").read_text(encoding="utf-8")
        W, D, Wj = (float(re.search(r"%s = ([\d.]+)f" % k, cs).group(1)) for k in ("HalaOsiedleW", "HalaOsiedleD", "HalaOsiedleWejscie"))
        b = (R / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
        m = re.search(r"SklepFront = new Vector3\((-?[\d.]+)f, .*?, (-?[\d.]+)f\)", b)
        f = np.array([(float(m.group(1)) + 145.9) / 1.294, (float(m.group(2)) - 508.8) / 1.294])
        c = f - t * Wj
        from shapely.geometry import Polygon
        hala = Polygon([tuple(c + t * s1 - n * s2) for (s1, s2) in ((-W / 2, 0), (W / 2, 0), (W / 2, D), (-W / 2, D))])
        self.assertTrue(Q.buffer(.05).contains(hala), "hala sklepu wystaje z marketu")

    def test_okna_wg_wzoru(self):
        # 4 pola okien marketu (4 × 3 kwatery), przychodnia 3 × 2 i 5 × 2, okno 2 × 3 w przeszklonej klatce
        a, t, n, L = self.ramka(); U = self.ogolny.market_uklad(L)
        self.assertEqual(len(U["przesla"]), 4)
        src = (T / "osiedle_bdg/ogolny.py").read_text(encoding="utf-8")
        for f in ("for v_ in (v0_, V(430) - .035, V(407) - .035, v1_ - .07):", "for (o0, o1), kol in ((g1, 3), (g2, 5)):", "np.linspace(cv0, cv1 - .07, 4)"):
            self.assertIn(f, src)


if __name__ == "__main__":
    unittest.main()
