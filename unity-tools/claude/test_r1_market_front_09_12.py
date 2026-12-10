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
    "przychodnia_gabinety", "apteka_panel", "numer_26n", "plakat_wejscie", "gsm_sciana", "gsm_szyld", "gazetka",
    "pasaz_apteka", "pasaz_rtv", "pasaz_wc", "wc_damska", "wc_meska", "wc_niepeln", "apteka_krzyz"]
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
        sz = s[((s - a) @ n) > -1.0]                                  # na elewacji (w pasażu ten sam znak nad wejściem do hali, +3)
        self.assertGreaterEqual(len(sz), 4); self.assertGreater(sz[:, 1].min(), 11.0)      # szczyt białej wieży (+13,9)
        for m, v in self.mat.items():
            u = (np.array(v) - a) @ t
            self.assertLess(float(u.max()), L + .1, m)               # 10.12 02:31: za białą wieżą nic nie ma

    def test_przychodnia_i_wschodni_koniec(self):
        a, t, n, L = self.ramka(); U = self.ogolny.market_uklad(L)
        for m in ("szyld_przychodnia", "baner_przychodnia", "przychodnia_drzwi_szyld", "przychodnia_gabinety", "apteka_panel", "rama_zielona",
                  "balustrada_biala", "market_szyba", "market_pylon", "billboard_market", "parkomat", "lastryko"):
            self.v(m)
        z = self.v("szyld_przychodnia"); self.assertGreater(z[:, 1].max(), 10.0)
        self.assertLess(float(((z - a) @ t).max()), U["uC1"]); self.assertGreater(float(((z - a) @ n).min()), 2.0)
        w = self.v("market_bialy"); self.assertGreater(w[:, 1].max(), 13.5)          # okrągła wieża i biała wieża
        g = self.v("market_szyba")                                    # przeszklona klatka (szkło przezroczyste, w środku schody)
        self.assertGreater(float(((g - a) @ t).min()), -10.6)        # nie wchodzi na uliczkę (OSM w128459452)

    def test_skany_i_pliki(self):
        import paleta
        P = paleta.P
        # 10.12 04:35 (wzór właściciela, instrukcja Mistrzów): płyty frontu z surowego skanu white_stucco, fugi z geometrii;
        # barwa zmierzona na wzorze (płyty ≈ 0,92/0,87/0,79 bieli wieży); odcień nigdy nie rozjaśnia skanu
        self.assertEqual(P["market_plytki"]["tex"], "white_stucco"); self.assertEqual(P["market_fuga"]["tex"], "white_stucco")
        self.assertEqual(P["market_bialy"]["tex"], "white_stucco"); self.assertEqual(P["market_parter"]["tex"], "white_stucco")
        for k in ("market_plytki", "market_plytki_front", "market_bialy_wieza", "market_bialy_przych", "market_fuga"):
            self.assertLessEqual(max(P[k]["tint"]), 1.0, k)
        self.assertEqual(P["market_plytki_front"]["tex"], P["market_plytki"]["tex"])
        self.assertEqual(P["market_bialy_wieza"]["tex"], "white_stucco"); self.assertEqual(P["market_bialy_przych"]["tex"], "white_stucco")
        # szkło okien jak w banku Mistrzów: przezroczyste (gra: alfa + odbicie 0,6), przeciwsłoneczne — wnętrze prześwituje
        self.assertGreater(P["market_szyba"]["przezr"], .3); self.assertLess(P["market_szyba"]["przezr"], .6); self.assertIsNone(P["market_szyba"]["tex"])
        # upływ czasu: mapy zabrudzeń (rynek_bdg/brud.py) lica frontu, białej wieży i przychodni — pliki w repo
        for k, f in (("market_plytki_front", "market_brud_front.png"), ("market_bialy_wieza", "market_brud_wieza.png"), ("market_bialy_przych", "market_brud_przych.png")):
            self.assertEqual(P[k]["brud_uv2"], f)
            self.assertTrue(w_repo(R / "unity-city/Assets/Source/Claude/Bydgoszcz" / f), f)
        fr = (T / "fetch_region.py").read_text(encoding="utf-8")
        for skan in ("white_stucco", "oak_wood_planks", "fabric_leather_02", "white_planks_clean"):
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
        for f in ("_okno_alu(S, g, P, t, n, o0, o1, OV0, OV1, 4, (V(430), V(407)), T)", "for (o0, o1), kol in ((g1, 3), (g2, 5)):",
                  "np.linspace(cv0, cv1 - .07, 4)"):
            self.assertIn(f, src)
        # instrukcja Mistrzów: rama 7 × 12 cm z głębią, osobne słupki i ślemiona, szyba przezroczysta, za nią zbudowane wnętrze
        for m in ("market_rama_okna", "market_szyba", "biuro_podloga", "biuro_biurko", "fotel_biuro", "biuro_sciana", "market_plytki_front", "market_fuga"):
            self.v(m)
        r = self.v("market_rama_okna"); s_ = self.v("market_szyba"); bi = self.v("biuro_biurko")
        self.assertGreater(len(r) // 4, 4 * (4 + 2 + 4))                            # 4 pola: obwód + słupki + ślemiona
        dn = lambda q: (q - a) @ n
        self.assertGreater(float(dn(r).max() - dn(r).min()), .1)                   # głębia ramy (od lica w ościeże)
        w_ = lambda q: q[(((q - a) @ t) > U["uC1"]) & (((q - a) @ t) < U["us0"]) & (q[:, 1] > 5.0)]
        self.assertLess(float(dn(w_(bi)).max()), float(dn(w_(s_)).min()))          # biurka biur nad parterem za szybami okien
        # płyty frontu osobnymi bryłami przed tłem fug (nie tekstura): co najmniej 150 płyt
        self.assertGreater(len(self.v("market_plytki_front")) // 4 // 5, 150)

    def test_pasaz_apteka_rtv_toalety_i_hala_bokiem(self):
        # 10.12 04:44 (właściciel: wnętrze „cały sklep z wyposażeniem… sklepik z telewizorami albo z telefonami… pusty na razie”)
        # + układ 8.12: drzwi → po lewej hala, po prawej sklepiki (apteka pierwsza), toaleta na końcu
        import re
        a, t, n, L = self.ramka(); U = self.ogolny.market_uklad(L); og = self.ogolny
        u0, u1 = U["ud"] - U["dw"], U["ud"] + U["dw"]
        for m in ("pasaz_apteka", "pasaz_rtv", "pasaz_wc", "wc_damska", "wc_meska", "wc_niepeln", "apteka_krzyz", "polka_biala", "rtv_panel",
                  "rtv_podloga", "szafki_bagaz", "lawka_drewno", "drzwi_wc"):
            self.v(m)
        uu = lambda q: (q - a) @ t; dd = lambda q: -((q - a) @ n)
        ap, rtv, wc = self.v("pasaz_apteka"), self.v("pasaz_rtv"), self.v("wc_damska")
        self.assertGreater(float(uu(ap).min()), u1 - .1); self.assertGreater(float(uu(rtv).min()), u1 - .1)     # lokale po prawej (+t)
        self.assertLess(float(dd(ap).max()), float(dd(rtv).min()))                                              # apteka pierwsza
        self.assertGreater(float(dd(wc).min()), float(dd(rtv).max()))                                           # toalety na końcu
        rp = self.v("rtv_panel")                                                                                # ściana TV pusta, w lokalu
        self.assertGreater(float(uu(rp).min()), u1); self.assertLess(float(uu(rp).max()), L)
        # hala (C#) po lewej, 2–15 cm od lewej ściany pasażu; wejście bokiem w tym samym miejscu co portal pasażu
        cs = (R / "unity-city/Assets/Editor/Claude/Region/BraxSupermarket.cs").read_text(encoding="utf-8")
        g_ = lambda k: float(re.search(r"%s = ([\d.]+)f" % k, cs).group(1))
        prawa_hali = U["ud"] - g_("HalaOsiedleWejscie") + g_("HalaOsiedleW") / 2
        self.assertTrue(.02 <= u0 - prawa_hali <= .15, u0 - prawa_hali)
        self.assertAlmostEqual(og.PASAZ_HALA_DRZWI[0] - 4.8, g_("HalaOsiedleBokZ0"), places=3)
        self.assertAlmostEqual(og.PASAZ_HALA_DRZWI[1] - 4.8, g_("HalaOsiedleBokZ1"), places=3)
        self.assertIn("wejscieBokiem = true;", cs)
        # leki z paczki (BraxSupermarket.AptekaPasazu) na blacie i półkach regału z ogolny._regal_scienny — te same wymiary
        ap_ = [x for x in og.PASAZ_SKLEPY if x[0] == "apteka"][0]
        self.assertAlmostEqual(g_("PasazAptekaD0"), ap_[1]); self.assertAlmostEqual(g_("PasazAptekaD1"), ap_[2])
        self.assertAlmostEqual(g_("PasazLokalTyl"), (L - .3) - U["ud"], places=2)
        pol = [float(x) for x in re.search(r"PasazAptekaPolki = \{ ([^}]*) \}", cs).group(1).replace("f", "").split(",")]
        self.assertEqual([round(x, 3) for x in pol], [.94, 1.275, 1.625, 1.975, 2.325])
        pb = self.v("polka_biala"); self.assertTrue(any(abs(float(y) - 2.325) < .002 for y in pb[:, 1]))
        # pasaż i lokale w obrysie uciętego marketu
        import osiedle as O
        from shapely.geometry import Point
        d = O.wczytaj(); Q = O.market_do_wiezy([b for b in d["budynki"] if "Leclerc" in (b.get("nazwa") or "")][0]["poly"])
        for m in ("lastryko", "rtv_podloga", "drzwi_wc", "polka_biala"):
            for p in self.v(m)[::7]:
                if uu(p) < u0 - .2: continue                                  # lastryko przeszklonej klatki przy przychodni — poza halą
                self.assertTrue(Q.buffer(.3).contains(Point(p[0], p[2])), m)


if __name__ == "__main__":
    unittest.main()
