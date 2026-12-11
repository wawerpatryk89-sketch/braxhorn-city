"""MIASTO R1 — osiedle bydgoskie przy Skłodowskiej-Curie: składanie budynków na miejscach z mapy OSM i eksport.

Układ: metry, x wschód, z północ, (0,0) = punkt zerowy wycinka mapy (w grze (-145,9; 508,8), skala K = 1,294).
Położenie i kąt każdego wieżowca dopasowane do obrysu OpenStreetMap (różnica pól 9–40 m² na 517 m²). Strona wejścia
i napisu (północ) — ze zdjęć właściciela: 28a (IMG szczyt od Leclerca), 30a (IMG_1427 w tle), 34a (zdjęcie baru), 32a.
"""
import json
import math
import os
import sys
from pathlib import Path

import numpy as np
from shapely.geometry import box, LineString, Point, Polygon  # noqa: E402
from shapely.ops import unary_union  # noqa: E402

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import Siatka, UP, nrm, zapisz_bin, zapisz_glb, trojkaty  # noqa: E402
import blok_32a  # noqa: E402
import blok4  # noqa: E402
import blok40  # noqa: E402
import maly  # noqa: E402
import teren  # noqa: E402
import wyposazenie  # noqa: E402
import ogolny  # noqa: E402

# Budynki z obrysu OSM (ogolny.py). Klucz: fragment nazwy z OSM albo (nr, ulica). zr = źródło liczby kondygnacji i koloru:
# OSM (building:levels), ZDJ (zdjęcie właściciela), ZAL (założenie — lista do potwierdzenia zdjęciem).
SPEC = [
    # 25.11 (właściciel 15:41: „niebieskie gówna”, „okien nie ma”): bez niebieskiego pasa pod attyką, okna piętra od ulic
    ("E.Leclerc", dict(kond=2, h_kond=3.6, parter=6.2, tynk="market_elewacja", witryny=True, okna_kier=(0, 1), okna=(3.6, 3.0, 1.7, .9), market=True,
                       attyka=1.0, okna_ulica=True,
                       zr="ZDJ IMG_1577 (front od Skłodowskiej: witryny pasażu w parterze, pas okien piętra) i IMG_1730 (tył: biała hala, niebieski pas); bez nazwy i logo (decyzja 16:49)")),
    ("Pawilon Łóżkowy", dict(kond=6, h_kond=3.3, parter=3.8, tynk="szpital_krem", cokol="szpital_brzoskwinia", h_cokol=3.0, okna=(3.0, 1.6, 1.5, .9), zr="OSM 5 p., lotnicze IMG_1751 (kremowy, parter ceglasty)")),
    ("SOR", dict(kond=6, h_kond=3.15, parter=3.7, tynk="szpital_bialy", okna=(2.6, 1.3, 1.5, .9), ladowisko=True, sor=True, front_kier=(0, -1),
                 gora_mat="szpital_brzoskwinia", gora_okna=(1.9, 1.2), gora_bez_frontu=True,   # o115: ostatnia kondygnacja boków w brzoskwiniowym pasie, szerokie ciemne okna; ściany od frontu białe
                 zr="ZDJ o114–o117 (internet), Street View 10.2025 o44–o46, o95, satelita o80: biały, 5 kond. nad podjazdem, wklęsły front z szarym panelem i napisem, wejście na +1 pod daszkiem, rampy")),
    ("Budynek F", dict(kond=5, h_kond=3.4, tynk="szpital_krem", cokol="szpital_cegla", h_cokol=3.0, okna=(3.2, 1.6, 1.5, .9), zr="lotnicze IMG_1751 (kremowy, 5–6 kond., parter ceglasty)")),
    ("Budynek A ", dict(kond=1, h_kond=3.6, tynk="szpital_szary", zr="OSM 1 p.")),
    ("Budynek B ", dict(kond=2, h_kond=3.4, tynk="szpital_szary", zr="ZAL 2 p.")),
    ("Budynek D ", dict(kond=4, h_kond=3.4, tynk="szpital_bialy", zr="OSM 4 p.")),
    ("Budynek C ", dict(kond=2, h_kond=3.4, tynk="szpital_szary", zr="OSM 2 p.")),
    ("Biblioteka", dict(kond=2, h_kond=3.6, tynk="tynk_szary", zr="OSM 2 p.")),
    ("Patomorfologii", dict(kond=3, h_kond=3.4, tynk="tynk_szary", zr="OSM 3 p.")),
    ("Farmaceutyczny", dict(kond=3, h_kond=3.4, tynk="tynk_kremowy", zr="ZAL 3 p.")),
    ("Katedra", dict(kond=2, h_kond=3.2, tynk="tynk_kremowy", zr="ZAL 2 p.")),
    (("38b", "Marii"), dict(kond=2, h_kond=3.2, tynk="tynk_kremowy", witryny=True, zr="OSM 2 p.")),
    (("30B", "Marii"), dict(kond=1, h_kond=3.6, tynk="tynk_paw_b", witryny=True, dach="koperta", dach_mat="dachowka", zr="ZDJ IMG_1596 (czerwony dach)")),
    (("36a", "Marii"), dict(kond=2, h_kond=3.2, tynk="przedszkole", okna=(2.8, 1.5, 1.3, .9), zr="ZDJ IMG_1736–1737 (2 kond., kremowe)")),
    (("7", "Aleja"), dict(kond=12, h_kond=2.8, parter=2.8, tynk="wysz_zolty", pola_kolorow=("wysz_zolty", "wysz_losos", "wysz_lawenda", "wysz_ziel"), nadbudowki=2, okna=(3.0, 1.5, 1.35, .9), zr="ZDJ IMG_1722–1726: 12 kond., pola kolorów, 2 nadbudówki")),
    (("9", "Aleja"), dict(kond=12, h_kond=2.8, parter=2.8, tynk="wysz_zolty", pola_kolorow=("wysz_zolty", "wysz_losos", "wysz_lawenda", "wysz_ziel"), nadbudowki=2, okna=(3.0, 1.5, 1.35, .9), zr="ZDJ IMG_1722–1726: 12 kond., pola kolorów, 2 nadbudówki")),
    (("11", "Aleja"), dict(kond=12, h_kond=2.8, parter=2.8, tynk="wysz_zolty", pola_kolorow=("wysz_zolty", "wysz_losos", "wysz_lawenda", "wysz_ziel"), nadbudowki=2, okna=(3.0, 1.5, 1.35, .9), zr="ZDJ IMG_1722–1726: 12 kond., pola kolorów, 2 nadbudówki")),
    (("13", "Aleja"), dict(kond=12, h_kond=2.8, parter=2.8, tynk="wysz_zolty", pola_kolorow=("wysz_zolty", "wysz_losos", "wysz_lawenda", "wysz_ziel"), nadbudowki=2, okna=(3.0, 1.5, 1.35, .9), zr="ZDJ IMG_1722–1726: 12 kond., pola kolorów, 2 nadbudówki")),
    (("15", "Żmudzka"), dict(kond=12, h_kond=2.8, tynk="tynk_bialy", okna=(3.0, 1.4, 1.3, .9), zr="OSM 12 p.")),
    (("17", "Żmudzka"), dict(kond=12, h_kond=2.8, tynk="tynk_bialy", okna=(3.0, 1.4, 1.3, .9), zr="OSM 12 p.")),
    (("19", "Żmudzka"), dict(kond=12, h_kond=2.8, tynk="tynk_bialy", okna=(3.0, 1.4, 1.3, .9), zr="OSM 12 p.")),
]
# Za Wyszyńskiego las (właściciel 23.11, 17:05: „za główną ulicą to już będzie las… tam skończymy”): linia wschodniej
# jezdni Wyszyńskiego z mapy + 15 m; na wschód od niej żadnych budynków ani ulic, gęsty las.
LAS_LINIA = [(130, -411), (246, 33), (262, 120), (239, 287), (238, 460)]


def x_lasu(z):
    pts = LAS_LINIA
    if z <= pts[0][1]: return pts[0][0] + 15
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        if z0 <= z <= z1: return x0 + (x1 - x0) * (z - z0) / (z1 - z0) + 15
    return pts[-1][0] + 15


def w_lesie(p):
    return p.x > x_lasu(p.y)


def las_poly():
    """Las za Wyszyńskiego (17:05) + pas lasu między miastem a osiedlem (z −254…−214 m), poza korytarzami dróg (wjazdy)."""
    zs = np.linspace(-260, 360, 63)
    pts = [(x_lasu(z), z) for z in zs]
    las = Polygon(pts + [(400, 360), (400, -260)])
    # 30.11 23:30: pas lasu tylko na zachód od Pestalozziego (Łużycka bez zmian); na południe od niego ulica do Wyszyńskiego
    # i pierwsza linia 1:1 (teren.POLUDNIE); zieleń przejścia do miasta: przy drodze 2 (C0) i za zawrotką Wyszyńskiego
    # 1.12: lasek od krawędzi miasta do ul. Zamenhofa (zachód: za drogą 2; środek: między halami a Wyszyńskiego 5, poza
    # działką alei miasta) — korytarze ulic, parkingów i budynków zostają wolne
    pas = unary_union([box(-440, -270, teren.POLUDNIE_X0, -214), box(teren.POLUDNIE_X0, teren.POLUDNIE_ZW, teren.POLUDNIE_XC, -252.0),
                       box(-26.0, teren.POLUDNIE_ZE, 98.0, -266.0), box(98.0, teren.POLUDNIE_ZE, teren.POLUDNIE_X1, WYSZ_KONIEC_Z - 12.0)])
    las = las.difference(unary_union([PLAZA_PARKING.buffer(2.0), box(150, WYSZ_KONIEC_Z - 14, 186, WYSZ_KONIEC_Z + 4)]))
    kor = [LineString(u["linia"]).buffer({"primary": 16, "secondary": 14, "tertiary": 12}.get(u["klasa"], 8))
           for u in WCZYTANE.get("ulice", []) if u["klasa"] in ("primary", "secondary", "tertiary", "residential", "service")
           and len(u["linia"]) > 1 and LineString(u["linia"]).intersects(pas)]
    kor += [b["poly"].buffer(4.0) for b in WCZYTANE.get("budynki", []) if b["poly"].intersects(pas)]
    # ścieżki przez lasek zostają (przejście piesze osiedle ↔ miasto, właściciel 23:28: „jakieś przejście”)
    kor += [LineString(u["linia"]).buffer(2.5) for u in WCZYTANE.get("ulice", []) if u["klasa"] in teren.SZER_PIESZE
            and len(u["linia"]) > 1 and LineString(u["linia"]).intersects(pas)]
    for t in WCZYTANE.get("tereny", []):
        if t.get("rodzaj") == "parking" and len(t.get("linia", [])) > 2:
            q = Polygon(t["linia"]).buffer(0)
            if q.intersects(pas): kor.append(q.buffer(2.0))
    return unary_union([las, pas.difference(unary_union(kor))]) if kor else unary_union([las, pas])


WCZYTANE = {}


def wjazd1(d):
    """Wjazd 1 z miasta (właściciel 19:51–19:52): ulica z działki po starym supermarkecie (oś x −126 j.) na północ do
    najbliższej drogi osiedla; przekrój jak uliczka osiedlowa (kostka, chodniki)."""
    p0 = (teren.WJAZD1_X, teren.ALEJA_PN_KONIEC_Z)     # 30.11: koniec Alei Północnej miasta przy Zamenhofa (BraxRegionMiastoB)
    best = None
    for u in d["ulice"]:
        if u["klasa"] not in ("residential", "service", "tertiary", "living_street", "unclassified") or len(u["linia"]) < 2: continue
        L = LineString(u["linia"]).intersection(box(-330, -300, 250, 300))
        for g in getattr(L, "geoms", [L]):
            if g.is_empty or g.geom_type != "LineString": continue
            q = g.interpolate(g.project(Point(p0[0], -150)))
            dd = Point(p0).distance(q)
            if best is None or dd < best[0]: best = (dd, (q.x, q.y))
    cel = best[1] if best else (p0[0], -150)
    d["ulice"].append({"osm": "wjazd1", "klasa": "residential", "nazwa": "wjazd z miasta 1", "pasy": None, "jednokier": None,
                       "rondo": False, "nawierzchnia": "asphalt",
                       "szer": 2 * 4.5 / 1.294,   # 25.11: jezdnia jak Aleja Północna miasta (2 × AH = 9 j.), styk bez uskoku
                       "chodnik": (12.0 - 4.5) / 1.294,   # chodnik do lica alei (12 j. od osi) — przedłużenie chodników alei
                       "linia": [p0, cel] if cel[1] < -250 else [p0, (p0[0], -212.0), (cel[0] * .5 + p0[0] * .5, (cel[1] - 212) * .5), cel]})
    return cel


DOMYSLNY = dict(kond=2, h_kond=3.0, tynk="tynk_szary", zr="ZAL 2 p. (brak zdjęcia)")
DOMYSLNY_MALY = dict(kond=1, h_kond=3.0, tynk="tynk_szary", zr="ZAL 1 p. (brak zdjęcia)")


# 1.12 (zdjęcia p11, p16–p18, p43, p44 — Street View 09.2025): budynki bez numeru w OSM, rozpoznane po obrysie
SPEC_OSM = {
    "w217962112": dict(kond=2, h_kond=3.7, tynk="hala_zolta", okna=(2.9, 2.2, 2.0, .95), zr="ZDJ p16–p18, p43, p44: żółta hala, 2 kond., duże okna"),
    "w217962128": dict(kond=2, h_kond=3.7, tynk="hala_zolta", okna=(2.9, 2.2, 2.0, .95), zr="ZDJ p16–p18, p43, p44: żółta hala, 2 kond., duże okna"),
    # wille po zach. stronie Pestalozziego (p29, p31–p33): żółty tynk, 2 kond.; część z dachem kopertowym, część płaska kostka
    "w218251433": dict(kond=2, h_kond=3.0, tynk="willa_zolta", dach="koperta", dach_mat="dachowka_grafit", spadek=24, zr="ZDJ p31: willa 19, żółta, dach kopertowy"),
    "w218251423": dict(kond=2, h_kond=3.0, tynk="willa_zolta", okna=(2.6, 1.5, 1.4, .9), zr="ZDJ p32: willa 21, żółta kostka, płaski dach"),
    "w218251410": dict(kond=2, h_kond=3.0, tynk="willa_zolta", okna=(2.6, 1.5, 1.4, .9), zr="ZDJ p33: willa 23, żółta kostka, płaski dach"),
    "w218251443": dict(kond=2, h_kond=3.0, tynk="willa_zolta", dach="koperta", dach_mat="dachowka_grafit", spadek=24, zr="ZDJ p31, p33: willa 25, żółta, dach kopertowy"),
    "w218251441": dict(kond=2, h_kond=3.1, tynk="willa_szara", okna=(2.8, 1.6, 1.5, .9), zr="ZDJ p29: willa 27, nowoczesna szara, płaski dach"),
    # narożnik na końcu Pestalozziego (p38, p39): 3 kond., kremowy, dach kopertowy grafitowy
    "w218251434": dict(kond=3, h_kond=3.0, tynk="kamienica_oliwka", dach="koperta", dach_mat="dachowka_grafit", spadek=32, zr="ZDJ p38, p39: narożnik, 3 kond., oliwkowo-kremowy"),
    "w218251434_przyb": dict(kond=2, h_kond=3.0, tynk="cegla_rozowa", dach="koperta", dach_mat="dachowka_grafit", spadek=18, zr="ZDJ p38, p39: przybudówka z różowej cegły, 2 kond."),
    # nr 16 (p25–p28): nowy blok 5 kond., pola beżowe i szare, płaski dach
    "w404584802": dict(kond=6, h_kond=2.95, tynk="nowy_bez", pola_kolorow=("nowy_bez", "nowy_bez", "nowy_szary"), okna=(2.7, 1.5, 1.5, .9),
                       balkony=dict(min_L=10.0, parzystosc=0, typ="blacha_ciemna"),
                       zr="ZDJ p25–p28: Pestalozziego 16, 6 kond. (parter z bramą + 5 pięter z balkonami), beż i szare pola"),
}


def spec(b):
    if b.get("osm") in SPEC_OSM: return SPEC_OSM[b["osm"]]
    for k, v in SPEC:
        if isinstance(k, str):
            if k in (b.get("nazwa") or ""): return v
        elif b.get("nr") == k[0] and (b.get("ulica") or "").startswith(k[1]): return v
    if b.get("rodzaj") == "school" or (b.get("ulica") or "").startswith("Jana Pest") and b.get("nr") == "18":
        return dict(kond=3, h_kond=3.3, tynk="szkola_ziel", okna=(2.6, 2.0, 1.45, .9), zr="ZDJ IMG_1729–1735 (3 kond., jasnozielona, szerokie okna)")
    p = b.get("pietra")
    if p and p.isdigit(): return dict(kond=int(p), h_kond=3.0, tynk="tynk_szary", zr="OSM %s p." % p)
    return DOMYSLNY if b["pole_m2"] >= 250 else DOMYSLNY_MALY


def inne(d, dst):
    """Wszystkie pozostałe budynki w wycinku — z obrysu, wg SPEC. Garaże i szopy (< 40 m²) pomijane."""
    from shapely.ops import unary_union
    zrobione = unary_union(MODELE) if MODELE else Polygon()
    opis = {}
    for i, b in enumerate(d["budynki"]):
        P = b["poly"]
        if P.is_empty or P.area < 40 or not teren.OKNO.contains(P.centroid) or w_lesie(P.centroid): continue
        if b.get("rodzaj") in ("garages", "garage", "roof"): continue
        if P.intersection(zrobione).area > .3 * P.area: continue
        # 30.11 (właściciel 15:58–16:35: „golden Dragon szkółka kickboxing”, „gdzie jest Grabarek napisane”; o147–o152):
        # pierzeja Skłodowskiej 14–22A z aneksem GOLDEN DRAGON i narożny nr 24 z warzywniakiem — wg zdjęć (sklodowskiej_16_24.py)
        if b.get("osm") == "w217962120":
            import sklodowskiej_16_24 as R14
            S, opis["o%d" % i], obrys_, kostka_, trawa_, modele_, swiatla_ = R14.pierzeja(P, "o%d" % i)
            MODELE_WL.extend(modele_); SWIATLA.extend(swiatla_)           # ring i sprzęt właściciela w sali GOLDEN DRAGON (paczki globalne; stawia gra)
            przenies(S, dst, "o%d" % i, 0.0, 0.0, 0.0); MODELE.append(obrys_)        # obrys wg zdjęć (22A i aneks węższe niż w OSM)
            teren.KOSTKA_EXTRA.extend(kostka_); teren.TRAWA_EXTRA.extend(trawa_)
            continue
        if b.get("osm") == "w217962140":
            import sklodowskiej_16_24 as R14
            import wyposazenie as Wyp_
            S, opis["o%d" % i], (a_, b_, t_, n_, L_) = R14.budynek_24(P, "o%d" % i)
            przenies(S, dst, "o%d" % i, 0.0, 0.0, 0.0); MODELE.append(P)
            q_ = lambda u, g: tuple((a_ + t_ * u + n_ * g)[[0, 2]])
            R_ = lambda u0, u1, g0, g1: Polygon([q_(u0, g0), q_(u1, g0), q_(u1, g1), q_(u0, g1)])
            # 30.11 17:36 (właściciel: „na dolnym tam się pogubiło… brak kolorystyki, tekstur”; o150, o151 w powiększeniu):
            # ściana nr 24 jest równoległa do Skłodowskiej; od ściany: pas asfaltu (dojazd na podwórze — za narożnikiem skręca
            # wzdłuż zachodniej ściany), plac z kostki z warzywniakiem przy narożniku, przy jezdni dwa trawniki po obu stronach
            # dojścia do przejścia dla pieszych; przy krawężniku czarne słupki, przy przejściu sygnalizator dla pieszych,
            # na wschodnim trawniku betonowa latarnia; za warzywniakiem, między nr 24 a 22A, gęste drzewa i krzewy.
            ul_ = [LineString(u["linia"]) for u in d["ulice"] if (u.get("nazwa") or "").startswith("Marii") and len(u["linia"]) > 1]
            gk_ = min(l.distance(Point(*q_(L_ / 2, 0.))) for l in ul_) - teren.SZER["tertiary"] / 2        # krawężnik jezdni (g od ściany)
            teren.ASF_EXTRA.append(R_(-3.0, L_ + 3.9, .15, 3.9)); teren.ASF_EXTRA.append(R_(L_ + .2, L_ + 3.9, -14.0, 3.9))
            tr_w = Polygon([q_(13.3, 9.4), q_(12.6, 10.2), q_(12.6, gk_ - .8), q_(24.0, gk_ - .8), q_(24.0, 8.2), q_(15.0, 8.2)])   # zachodni (o150)
            tr_e = Polygon([q_(-1.0, 10.6), q_(-1.0, gk_ - .15), q_(8.2, gk_ - .15), q_(8.2, 9.6), q_(6.8, 8.8), q_(1.5, 8.8)])       # wschodni (o151)
            teren.TRAWA_EXTRA += [tr_w, tr_e]; BEZ_DRZEW.extend([tr_w, tr_e])          # na tych trawnikach nie ma drzew (o150, o151)
            teren.KOSTKA_EXTRA.append(R_(-5.0, 27.0, 3.9, gk_ - .15).difference(tr_w.buffer(.01)).difference(tr_e.buffer(.01)))
            X3_ = lambda u, g, y=.12: Wyp_.X3(q_(u, g)[0], y, q_(u, g)[1])
            t3_ = np.array([t_[0], 0., t_[2]]); n3_ = np.array([n_[0], 0., n_[2]])
            slupki_ = [X3_(u, gk_ - .45) for u in list(np.arange(-.4, 8.0, 2.1)) + [8.9, 11.7] + list(np.arange(13.4, 24.0, 2.1))]
            Wyp_.PRZED.append(("slupki_czarne_24", lambda S, pts=slupki_: [Wyp_.slupek_czarny(S, o) for o in pts]))
            Wyp_.PRZED.append(("sygnalizator_pieszy_24", lambda S, o=X3_(12.25, gk_ - .55), t=t3_, n=n3_: Wyp_.sygnalizator_pieszy(S, o, t, n)))
            Wyp_.PRZED.append(("latarnia_24", lambda S, o=X3_(6.4, gk_ - 1.3, .08), n=n3_: Wyp_.latarnia(S, o, n, True)))
            import random as _rnd
            Wyp_.PRZED.append(("krzewy_24", lambda S, pp=[[q_(L_ + 9.8, 2.6), q_(L_ + 15.5, 2.9)], [q_(L_ + 5.2, 1.4), q_(L_ + 9.2, 1.9)]]:
                             [Wyp_.zywoplot(S, x, _rnd.Random(24)) for x in pp]))
            ZIELEN_EXTRA.extend([q_(L_ + 6.6, -1.2) + ("srednie",), q_(L_ + 9.5, -3.5) + ("duze",), q_(L_ + 12.8, -.4) + ("duze",),
                                 q_(L_ + 15.6, -4.2) + ("srednie",), q_(L_ + 10.8, -8.5) + ("duze",), q_(L_ + 6.9, -9.5) + ("iglaste",),
                                 q_(L_ + 14.2, -11.0) + ("duze",)])
            continue
        sp = spec(b)
        # 25.11 (Street View IMG_2134–2137, plan OSM): o92 przyklejony od południa do hali marketu to zaplecze — biała
        # hala ok. 6 m z szarym cokołem, rampy i bramy od placu rozładunku (ogolny.market_tyl), bez okien mieszkalnych
        lec = [q_["poly"] for q_ in d["budynki"] if "Leclerc" in (q_.get("nazwa") or "")]
        if lec and not (b.get("nazwa") or "") and P.distance(lec[0]) < .5 and P.area > 1000:
            sp = dict(kond=1, h_kond=6.0, parter=6.0, tynk="market_elewacja", cokol="cokol", h_cokol=.9, okna=(30.0, 1.2, .8, 3.6),
                      okna_kier=(0, -1), attyka=.6, zaplecze=True,
                      zr="ZDJ IMG_2134–2137 (zaplecze marketu: biała hala, rampy, bramy segmentowe, schody stalowe, czarny płot)")
        if sp.get("sor"):                       # 30.11: „nos” obrysu OSM to daszek nad podjazdem, nie ściana (sor.py)
            import sor
            P = sor.obrys(P, sp.get("front_kier", (0, -1)))
            sp = dict(sp, slepe=sor.slepe(P, sp.get("front_kier", (0, -1))))   # o115: krótkie ściany przy froncie bez okien
        # 25.11: wejście od strony najbliższej drogi albo chodnika (ogolny.wejscie)
        bl = [LineString(u["linia"]) for u in d["ulice"] if len(u["linia"]) > 1 and LineString(u["linia"]).distance(P) < 60]
        sp = dict(sp, dojscia=unary_union(bl) if bl else None)
        if b.get("osm") == "w217962142":
            # 30.11 18:23 (właściciel: „szatnia jest?”): w parterze tej oficyny szatnie i prysznice GOLDEN DRAGON (golden_dragon.py);
            # ściana wspólna z salą (niewidoczna z zewnątrz — pierzeja jest wyższa) pominięta, żeby przejście było otwarte
            import sklodowskiej_16_24 as R14
            sp = dict(sp, pomin=lambda a_, b_, n_: n_[0] * -R14.M2[0] + n_[2] * -R14.M2[1] > .9 and R14.SW(((a_ + b_) / 2)[[0, 2]])[1] < 21.6
                      and 16.5 < R14.SW(((a_ + b_) / 2)[[0, 2]])[0] < 30.5)
        if (b.get("nr") or "").lower() == "38b" and (b.get("ulica") or "").startswith("Marii"):
            # 25.11 (właściciel 17:32, IMG_2152/2153): pawilon 38B wg zdjęć — pawilon38b.py, front do najbliższej drogi
            import pawilon38b
            c_, a_, L_, W_ = prostokat(P); f_ = front_do_drogi(d, c_, a_); k_, ox_, oz_, X_ = ustaw(c_, a_, L_, W_, f_)
            S = pawilon38b.zbuduj(L_, W_); przenies(S, dst, "o%d" % i, k_, ox_, oz_); MODELE.append(P)
            PRZEDPOLA.append((swiat(k_, ox_, oz_, 0, 0), swiat(k_, ox_, oz_, L_, 0), kier(k_, 0, -1), 6.0, "kostka"))
            opis["o%d" % i] = {"nazwa": "M. Skłodowskiej-Curie 38B", "kond": 2, "zrodlo": "ZDJ IMG_2152/2153 (pawilon38b.py)",
                               "trojkatow": sum(len(c["i"]) // 3 for c in S.dane().values())}
            continue
        if "Pawilon Łóżkowy" in (b.get("nazwa") or ""):
            # 30.11 (Street View 10.2025 o45, o95): od ulicy biały blok szczytowy (ok. 12 m) na całą wysokość, dalej skrzydło
            # w kremowym tynku z ostatnią kondygnacją w szarej okładzinie; w ostatniej kondygnacji małe okna z pomarańczowymi
            # roletami. Obrys z OSM dzielony w poprzek osi długiej 12 m od krawędzi południowej (dwie bryły tej samej wysokości).
            c_, a_, L_, W_ = prostokat(P); ax_ = a_ if a_[1] > 0 else -a_
            s0_ = min(float(np.dot(q_, ax_)) for q_ in P.exterior.coords); pr_ = np.array([-ax_[1], ax_[0]])
            ciecie = Polygon([tuple(ax_ * (s0_ - 5) + pr_ * 200), tuple(ax_ * (s0_ - 5) - pr_ * 200), tuple(ax_ * (s0_ + 12) - pr_ * 200), tuple(ax_ * (s0_ + 12) + pr_ * 200)])
            S = Siatka()
            for (Pc_, sp_) in ((P.intersection(ciecie), dict(sp, tynk="szpital_bialy", cokol="szpital_bialy", gora_mat="szpital_bialy", gora_okna=(.8, .9))),
                               (P.difference(ciecie), dict(sp, gora_mat="szpital_panel", gora_okna=(.8, .9)))):
                if Pc_.geom_type != "Polygon": Pc_ = max(Pc_.geoms, key=lambda q: q.area)
                Sc_ = ogolny.zbuduj(Pc_, sp_, "o%d" % i)
                for (g_, m_), cz_ in Sc_.dane().items():
                    m_ = "szpital_okno_pom" if m_ == "okno_klatka" else m_
                    dd_ = S._c(g_, m_); b0_ = len(dd_["v"])
                    for f_ in ("v", "n", "t", "uv", "uv1"): dd_[f_] += cz_[f_]
                    dd_["i"] += [b0_ + q_ for q_ in cz_["i"]]
        else:
            if sp.get("market"): P = market_do_wiezy(P)
            S = ogolny.zbuduj(P, sp, "o%d" % i)
        if sp.get("market"):        # 25.11 (IMG_2139–2141): pod podcieniem bocznym i do uliczki — kostka od ściany
            from shapely.geometry.polygon import orient as _or
            pp_ = list(_or(P.buffer(0).simplify(.15), 1.0).exterior.coords)
            for (x0_, z0_), (x1_, z1_) in zip(pp_, pp_[1:]):
                e_ = np.array([x1_ - x0_, z1_ - z0_]); L_ = float(np.linalg.norm(e_))
                if L_ < 15: continue
                n_ = np.array([e_[1], -e_[0]]) / L_
                if P.contains(Point(*((np.array([x0_ + x1_, z0_ + z1_]) / 2 + n_ * .5)))): n_ = -n_
                if n_[0] < -.7: PRZEDPOLA.append((np.array([x0_, z0_]), np.array([x1_, z1_]), n_, 10.0, "kostka"))
                # 25.11 20:29 (m21/m25): przed frontem od parkingu kostka od samej ściany (była trawa między ścianą a parkingiem)
                if n_[1] > .7: PRZEDPOLA.append((np.array([x0_, z0_]), np.array([x1_, z1_]), n_, 8.0, "kostka"))
            # 30.11 (IMG_2192/2193): utwardzenie pod budkami przy Skłodowskiej i ścieżka z kostki od asfaltowej ścieżki na
            # parking między kebabem a kawiarnią; pas trawy między ścieżką a budkami zostaje
            B0_, ts_, ns_ = rzad_budek(d); R2 = lambda s_, g_: (B0_ + ts_ * s_ + ns_ * g_)[[0, 2]]
            for (s0_, s1_, g0_, gl_) in ((-6.0, 10.3, 1.6, 6.4), (12.0, 34.7, 8.0, 2.0), (34.7, 39.7, 1.6, 9.5), (39.7, 48.6, 7.2, 3.0)):
                PRZEDPOLA.append((R2(s0_, g0_), R2(s1_, g0_), ns_[[0, 2]], gl_, "kostka"))
            # budki stoją na skraju parkingu — pod nimi i w ogródkach z palet nie ma linii miejsc postojowych
            for (s0_, s1_, g0_, g1_) in ((12.0, 23.4, 8.0, 12.0), (24.3, 34.9, 8.0, 12.2), (40.0, 48.6, 7.4, 14.6)):
                teren.BEZ_LINII.append(Polygon([R2(s0_, g0_), R2(s1_, g0_), R2(s1_, g1_), R2(s0_, g1_)]))
        if sp.get("zaplecze"):      # 25.11 (IMG_2135–2137): plac rozładunku z kostki za zapleczem — do jezdni
            c_, a_, L_, W_ = prostokat(P); nn_ = np.array([-a_[1], a_[0]]); nn_ = nn_ if nn_[1] < 0 else -nn_
            A_ = np.asarray(c_) - a_ * L_ / 2 + nn_ * W_ / 2; B_ = np.asarray(c_) + a_ * L_ / 2 + nn_ * W_ / 2
            PRZEDPOLA.append((A_, B_, nn_, 30.0, "plac_garazy"))
        przenies(S, dst, "o%d" % i, 0.0, 0.0, 0.0); MODELE.append(P)
        MODELE.extend(getattr(S, "wyciecia", []))
        opis["o%d" % i] = {"nazwa": b.get("nazwa") or ("%s %s" % (b.get("ulica") or "", b.get("nr") or "")).strip(),
                           "kond": sp["kond"], "zrodlo": sp["zr"], "trojkatow": sum(len(c["i"]) // 3 for c in S.dane().values())}
    return opis
from shapely.geometry import Polygon, LineString, Point  # noqa: E402

K = 1.294
O = np.array([-145.9, 508.8])
DANE = Path(__file__).resolve().parent / "dane" / "osiedle-sklodowskiej-32a.json"


def market_do_wiezy(P):
    """10.12 02:31 (właściciel na porównaniu MARKET_1_m4: „takiego czegoś tam nie ma w ogóle, nie istnieje… weź sobie na
    zdjęcia, popatrz”): na zdjęciach Street View 10.2025 (m2, m4) front marketu kończy się na białej wieży przy wejściu „26” —
    za nią są drzewa i parking. Część obrysu OSM na zachód od wieży (ok. 20 m: cofnięte fronty z podcieniem na słupach,
    dwie kondygnacje okien) jest ucięta prostą prostopadłą do frontu przez zachodni narożnik wieży."""
    from shapely.geometry import Polygon as _P
    a_, b_ = np.array(MARKET_FRONT[0]), np.array(MARKET_FRONT[1]); t_ = (b_ - a_) / np.linalg.norm(b_ - a_); n_ = np.array([-t_[1], t_[0]])
    pol = _P([tuple(b_ - n_ * 200 - t_ * 300), tuple(b_ + n_ * 200 - t_ * 300), tuple(b_ + n_ * 200 + t_ * .02), tuple(b_ - n_ * 200 + t_ * .02)])
    Q = P.intersection(pol)
    if Q.geom_type != "Polygon": Q = max(Q.geoms, key=lambda q: q.area)
    # 10.12 04:11 (instrukcja Miasta Mistrzów: za szybą prawdziwe wnętrze): w miejscu przeszklonej klatki przy uliczce obrys
    # wycięty (u −10,4…−6,75 od wschodniego końca frontu, od lica przychodni 7,5 m w głąb) — w środku stoją schody
    no_ = n_ if np.dot(n_, np.array([-.26, .97])) > 0 else -n_
    kl = _P([tuple(a_ + t_ * u + no_ * w) for (u, w) in ((-10.4, 4.4), (-6.75, 4.4), (-6.75, -7.5), (-10.4, -7.5))])
    Q2 = Q.difference(kl)
    if Q2.geom_type != "Polygon": Q2 = max(Q2.geoms, key=lambda q: q.area)
    return Q2


# front główny marketu z OSM (wschodni koniec przy przychodni, zachodni przy białej wieży) — m, układ osiedla
MARKET_FRONT = ((-174.53, 10.24), (-208.09, 1.31))


def rzad_budek(d):
    """Układ rzędu budek przy Skłodowskiej: B0 — punkt 9 m od osi jezdni na wysokości przystanku przed marketem (OSM
    stop_position), ts — wzdłuż ulicy na zachód, ns — od ulicy w stronę marketu. R(s, g) = B0 + ts·s + ns·g."""
    lec = [b for b in d["budynki"] if "Leclerc" in (b.get("nazwa") or "")][0]
    ul = [LineString(u["linia"]) for u in d["ulice"] if (u.get("nazwa") or "").startswith("Marii") and len(u["linia"]) > 1]
    P0 = Point(-201.2, 57.7)
    L0 = min(ul, key=lambda l: l.distance(P0)); s0 = L0.project(P0)
    q0, q1 = L0.interpolate(max(0, s0 - 2)), L0.interpolate(min(L0.length, s0 + 2))
    ts = nrm(np.array([q1.x - q0.x, 0., q1.y - q0.y])); ns = np.array([-ts[2], 0., ts[0]])
    c_m = lec["poly"].centroid
    if ns @ np.array([c_m.x - P0.x, 0., c_m.y - P0.y]) < 0: ns = -ns
    if ts[0] > 0: ts = -ts
    q = L0.interpolate(s0)
    return np.array([q.x, Y_KOSTKI, q.y]) + ns * 9.0, ts, ns


def budki_market(d, dst):
    """Budki z jedzeniem na parkingu przed frontem marketu (właściciel 18:32, zdjęcia nocne 18:47): przyczepa z
    zapiekankami przy wejściu, budka z burgerami przy słupie z szyldem i girlandą, lodziarnia z podestem — bliżej ulicy."""
    import budki
    from shapely.geometry.polygon import orient
    for b in d["budynki"]:
        if "Leclerc" not in (b.get("nazwa") or ""): continue
        P = orient(b["poly"].simplify(.15), 1.0); pts = list(P.exterior.coords); fr = []
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            a = np.array([x0, 0., z0]); bb = np.array([x1, 0., z1]); L = float(np.linalg.norm(bb - a))
            if L < 3: continue
            t = (bb - a) / L; n = np.array([-t[2], 0., t[0]])
            if P.contains(Point(*((a + bb) / 2 + n * .5)[[0, 2]])): a, bb, t, n = bb, a, -t, -n
            if n[2] > .5: fr.append((a, bb, t, n, L))
        if not fr: return 0
        a, bb, t, n, L = max(fr, key=lambda f: f[4])
        S = Siatka()
        # 25.11 (właściciel 17:06, Street View IMG_2145–2149): budki stoją w rzędzie wzdłuż Skłodowskiej, na zachód od
        # przystanku przed marketem, między chodnikiem a parkingiem — kiosk „BAR”, kosze, przyczepa z burgerami (głębiej,
        # na trawie), kontener z kebabem, drewniany pawilon kawa/lody z pergolą; girlanda żarówek, palety, hydrant, szafka.
        # (Wcześniejsze zapiekanki/kontener/lodziarnia na parkingu były ustawione na oko — usunięte.)
        # 30.11 (właściciel 25.11 20:31–20:42 i 21:10, IMG_2192/2193 z 10.2025 — oba ujęcia prostopadle do ulicy): od ulicy
        # kolejno chodnik, trawa, asfaltowa ścieżka (OSM ~9,8 m od osi jezdni), pas trawy z młodymi drzewami i dopiero budki,
        # przy krawędzi parkingu (dotąd stały na ścieżce). Od przystanku na zachód: kiosk-bar (bliżej ulicy, z koszami),
        # pawilon z burgerami z ogródkiem z palet (na utwardzeniu, nie na trawie), ciemny słup z girlandą, kontener z kebabem
        # z szafką, hydrantem i paletami, ścieżka z kostki na parking, drewniana kawiarnia frontem do ścieżki.
        B0, ts, ns = rzad_budek(d)
        R = lambda s_, g_=0.0: B0 + ts * s_ + ns * g_
        # Położenie z IMG_2192 (ujęcie prostopadłe z jezdni; skala z frontu marketu w tle: wieża z logo na osi kadru, front
        # 34,8 m): kamera ~16 m na zachód od punktu przystanku, asfaltowa ścieżka 7–12 m od osi jezdni, fronty burgerów
        # i kebabu ~18 m od osi (przy krawędzi parkingu z OSM), kiosk ~4 m bliżej ulicy (satelita IMG_2190: środki dachów).
        budki.kiosk_bar(S, R(6.9, 5.9), ts, -ns)
        budki.burger_pawilon(S, R(15.1, 9.6), ts, -ns)
        budki.kontener_kebab(S, R(27.75, 9.9), ts, -ns)
        budki.kawiarnia(S, R(46.0, 10.9), -ns, -ts)
        budki.girlanda(S, R(24.7, 8.1), R(40.6, 7.6))
        przenies(S, dst, "budki", 0.0, 0.0, 0.0)
        # 22:44 właściciel: bus z bosną (jego model Tripo, paczka szyfrowana bydgoszcz_bosna); 24.11 00:02 „postaw go na
        # parkingu” — pole E4 siatki parkingu (32 m przed frontem marketu), wzdłuż frontu, okienko (bok +z modelu) w stronę
        # wejścia do marketu (−n): kabina w stronę −t
        p_ = a + t * 11.6 + n * 31.75
        MODELE_WL.append(["bydgoszcz_bosna", "bosna_van", round(float(p_[0]), 2), round(float(p_[2]), 2), round(float(-t[0]), 4), round(float(-t[2]), 4)])
        S2 = Siatka(); budki.bosna_otwarta(S2, p_ + UP * Y_KOSTKI, -t, -n)     # otwarte okienko z daszkiem (00:03–00:04)
        przenies(S2, dst, "budki_bosna", 0.0, 0.0, 0.0)
        sp_, kl_, s_ = budki.PUNKTY["sprzedawca"], budki.PUNKTY["klient"], budki.PUNKTY["s"]
        AKCJE.append({"id": "bosna_kup", "etykieta": "KUP BOSNĘ", "odpowiedz": "Sprzedawca: Bosna klasyczna, ostra czy z serem? Z musztardą i cebulką?",
                      "x": round(float(kl_[0]), 2), "y": 0.0, "z": round(float(kl_[2]), 2), "promien": 1.8, "mowca": "bosna_sprzedawca"})
        AKCJE.append({"id": "bosna_sprzedawca", "etykieta": "MIEJSCE SPRZEDAWCY", "odpowiedz": "Za ladą busa z bosną — tu stoi sprzedawca.",
                      "x": round(float(sp_[0]), 2), "y": round(float(sp_[1]), 2), "z": round(float(sp_[2]), 2), "promien": .9,
                      "kier_x": round(float(s_[0]), 4), "kier_z": round(float(s_[2]), 4)})
        return 4
    return 0


Y_KOSTKI = 0.0
AKCJE = []              # punkty akcji (osiedle_akcje.json → BraxBydgoszcz): kupno, miejsce sprzedawcy
BEZ_DRZEW = []          # trawniki, na których zdjęcia nie pokazują drzew — punkty drzew z automatu są tam pomijane
SWIATLA = []            # światła wnętrz: [x, y, z, moc, zasięg] (metry) — osiedle_punkty.json „swiatla” (BraxBydgoszcz.Swiatla)
ZIELEN_EXTRA = []       # drzewa ze zdjęć: (x, z, rodzaj) — dopisywane do punktów drzew (stawia je gra)
MODELE_WL = []          # modele właściciela z paczek szyfrowanych: [paczka, plik, x, z, kier_x, kier_z] (metry; kier = oś kabiny)


def zapisz_maske_trawy(trawa, drzewa, plik, krok=.32):
    """Maska trawnika dla trawy 3D w grze (BraxClaudeTrawaMaska): 1 bit na krok × krok j. gry, bez pierścieni ziemi pod
    drzewami (0,8 m). Format (gzip): 'BTM1', float32 x0 z0 krok y, int32 szer wys, bity (wiersze od z0, bit = x % 8)."""
    import gzip, struct
    from PIL import Image, ImageDraw
    x0m, z0m, x1m, z1m = trawa.bounds
    gx0, gz0 = O[0] + x0m * K, O[1] + z0m * K
    W = int(math.ceil((x1m - x0m) * K / krok)) + 1; H = int(math.ceil((z1m - z0m) * K / krok)) + 1
    img = Image.new("1", (W, H), 0); dr = ImageDraw.Draw(img)
    px = lambda x, z: ((O[0] + x * K - gx0) / krok, (O[1] + z * K - gz0) / krok)
    for g in getattr(trawa, "geoms", [trawa]):
        if g.is_empty: continue
        dr.polygon([px(x, z) for x, z in g.exterior.coords], fill=1)
        for r in g.interiors: dr.polygon([px(x, z) for x, z in r.coords], fill=0)
    for (x, z, _) in drzewa:
        cx, cz = px(x, z); rr = .8 * K / krok; dr.ellipse((cx - rr, cz - rr, cx + rr, cz + rr), fill=0)
    bity = np.packbits(np.asarray(img, dtype=np.uint8), axis=1, bitorder="little")
    with gzip.open(plik, "wb") as f:
        f.write(b"BTM1" + struct.pack("<4f2i", gx0, gz0, krok, teren.Y_TRAWA * K, bity.shape[1] * 8, H)); f.write(bity.tobytes())
    return W, H


POMIN_POLUDNIE = {
    "w387020302",    # garaże przy końcu Pestalozziego: na osi drogi 2 z miasta (ul. C0 nowych dzielnic) — zakończenie „po swojemu”
}
WYSZ_KONIEC_Z = -246.0      # Wyszyńskiego kończy się zawrotką i zjazdem do morza (miasto dalej na południe — bez ślepej jezdni)
PLAZA_PARKING = box(184.0, -254.0, 206.0, -236.0)
# 1.12 (właściciel 21:03: „jeżeli coś jest dalej tam w bok, to trzeba to usunąć”; 23:28: zakończenie „z rękami i nogami”):
# Pestalozziego kończy się na skrzyżowaniu z Zamenhofa (dalej na południe w OSM — w grze tylne ściany bloków nowych dzielnic
# miasta, ślepa jezdnia); droga serwisowa za halami (tył działki przy krawędzi miasta, z ulicy niewidoczna) — usunięta
PESTALOZZIEGO_KONIEC_Z = -249.5
POMIN_ULICE_POLUDNIE = {"w217962115"}


def poludnie(d):
    """30.11 23:30 (właściciel 21:01–23:28): pas na południe od z −254 m. Ulica od bloku Pestalozziego 8 do Wyszyńskiego
    (Google: „Pestalozziego”, OSM: Zamenhofa, living_street) jako zwykła ulica osiedlowa (p23–p30, p43–p50: asfalt, parkingi);
    budynki pasa tylko w całości w oknie; Wyszyńskiego obcięte na z −246 m, zawrotka i zjazd na parking plaży; droga 2 z miasta
    (oś ul. C0 nowych dzielnic, x −300 j.) do Zamenhofa."""
    for u in d["ulice"]:
        if u.get("osm") == "w165806052": u["klasa"] = "residential"; u["nawierzchnia"] = "asphalt"
    nowe = {x["osm"] for x in json.loads((DANE.parent / "osiedle_osm_poludnie.json").read_text(encoding="utf-8"))["budynki"]} \
        if (DANE.parent / "osiedle_osm_poludnie.json").exists() else set()
    okno = teren.OKNO_DANYCH.buffer(.6)  # nie zmieniaj indeksów o*/garaży poza cięciem
    d["budynki"] = [b for b in d["budynki"] if not (b["osm"] in POMIN_POLUDNIE or (b["osm"] in nowe and not okno.contains(b["poly"])))]
    # Wyszyńskiego: obie jezdnie do z −246 m
    for u in d["ulice"]:
        if (u.get("nazwa") or "").startswith("Aleja Stefana Kardynała Wyszy") and u["klasa"] == "primary":
            L = LineString(u["linia"]).intersection(box(-1e4, WYSZ_KONIEC_Z, 1e4, 1e4))
            g = max(getattr(L, "geoms", [L]), key=lambda q: q.length) if not L.is_empty else None
            u["linia"] = [tuple(p) for p in g.coords] if g is not None and g.geom_type == "LineString" else []
        if u.get("osm") == "w46237428":
            L = LineString(u["linia"]).intersection(box(-1e4, PESTALOZZIEGO_KONIEC_Z, 1e4, 1e4))
            g = max(getattr(L, "geoms", [L]), key=lambda q: q.length) if not L.is_empty else None
            u["linia"] = [tuple(p) for p in g.coords] if g is not None and g.geom_type == "LineString" else []
    d["ulice"] = [u for u in d["ulice"] if len(u["linia"]) > 1 and u.get("osm") not in POMIN_ULICE_POLUDNIE]
    def x_na(osm, z):
        for u in d["ulice"]:
            if u.get("osm") == osm:
                L = LineString(u["linia"]); q = L.intersection(LineString([(-1e4, z), (1e4, z)]))
                if not q.is_empty: return (getattr(q, "geoms", [q])[0]).x
        return None
    xw, xe = x_na("w1095168808", WYSZ_KONIEC_Z + .01), x_na("w46237432", WYSZ_KONIEC_Z + .01)
    if xw is not None and xe is not None:
        zs = WYSZ_KONIEC_Z - 6.0
        d["ulice"].append({"osm": "wysz_zawrotka", "klasa": "residential", "nazwa": "Wyszyńskiego — zawrotka", "pasy": None, "jednokier": None, "rondo": False,
                           "nawierzchnia": "asphalt", "szer": 7.0,
                           "linia": [(xw, WYSZ_KONIEC_Z), (xw + 3.0, zs), ((xw + xe) / 2, zs - 1.0), (xe - 3.0, zs), (xe, WYSZ_KONIEC_Z)]})
        d["ulice"].append({"osm": "zjazd_plaza", "klasa": "residential", "nazwa": "zjazd na plażę", "pasy": None, "jednokier": None, "rondo": False,
                           "nawierzchnia": "asphalt", "szer": 6.0, "linia": [(xe - 3.0, zs), (xe + 8.0, zs + .5), (PLAZA_PARKING.bounds[0] + 1.0, zs + 1.0)]})
        d["tereny"].append({"rodzaj": "parking", "osm": "parking_plaza", "nawierzchnia": "asphalt", "zamkniety": True,
                            "linia": [tuple(q) for q in PLAZA_PARKING.exterior.coords]})
    # 1.12 (p38, p39): narożnik na końcu Pestalozziego — od płd. 16 m domu 3-kond. (oliwkowo-kremowy, dach grafitowy), od płn.
    # niższa przybudówka 2-kond. z różowej cegły; w OSM jeden obrys 22,8 m
    for b in list(d["budynki"]):
        if b["osm"] == "w218251434":
            A_ = np.array([-195.9, -244.4]); t_ = np.array([-201.2, -266.5]) - A_; Lc = float(np.linalg.norm(t_)); t_ = t_ / Lc
            cut = box(-1e4, -1e4, 1e4, 1e4)
            pn = Polygon([tuple(A_ - t_ * 2 + np.array([t_[1], -t_[0]]) * s_ * 40) for s_ in (-1, 1)] +
                         [tuple(A_ + t_ * 6.8 + np.array([t_[1], -t_[0]]) * s_ * 40) for s_ in (1, -1)])
            prz = b["poly"].intersection(pn); gl = b["poly"].difference(pn)
            if prz.area > 20 and gl.area > 100:
                b["poly"] = gl
                d["budynki"].append({**{k: v for k, v in b.items() if k != "poly"}, "osm": "w218251434_przyb", "poly": prz})
    # 1.12 (p07–p09, Street View 09.2025): rząd garaży z zielonymi bramami u stóp bloku Pestalozziego 16 od płd. (podwórze
    # od bloku 8) — w OSM go nie ma; 42 m wzdłuż płd. ściany 16, głębokość 6 m, bramy na południe
    A_, B_ = np.array([-136.29, -158.29]), np.array([-95.22, -168.57])
    t_ = (B_ - A_) / np.linalg.norm(B_ - A_); n_ = np.array([-t_[1], t_[0]]); n_ = n_ if n_[1] < 0 else -n_
    pg = Polygon([tuple(A_ + n_ * .3), tuple(B_ + n_ * .3), tuple(B_ + n_ * 6.3), tuple(A_ + n_ * 6.3)])
    d["budynki"].append({"osm": "zdj_garaze_16", "rodzaj": "garages", "nr": None, "ulica": None, "poly": pg, "pole_m2": round(pg.area),
                         "front": (float(n_[0]), float(n_[1])), "obrys": [list(q) for q in pg.exterior.coords]})
    # droga 2 z miasta: ul. C0 nowych dzielnic (x −300 j.) na północ do Zamenhofa
    xc = (-300.0 + 145.9) / 1.294; zt = None
    for u in d["ulice"]:
        if u.get("osm") == "w1081673692":
            q = LineString(u["linia"]).intersection(LineString([(xc, -400), (xc, -200)]))
            if not q.is_empty: zt = (getattr(q, "geoms", [q])[0]).y
    d["ulice"].append({"osm": "wjazd2", "klasa": "residential", "nazwa": "wjazd z miasta 2 (ul. C0)", "pasy": None, "jednokier": None, "rondo": False,
                       "nawierzchnia": "asphalt", "szer": 2 * 4.5 / 1.294, "chodnik": (9.75 - 4.5) / 1.294,
                       "linia": [(xc, teren.POLUDNIE_ZW), (xc, zt if zt is not None else -250.0)]})


def pas_pld_wyposazenie(d):
    """1.12 (p43–p46, Street View 09.2025): po płd. stronie Zamenhofa wzdłuż parkingu czarny płot z prętów na granicy
    terenu hal (OSM w190600126 / parking w626452239), za nim drzewa; na parkingu przy płocie wiata śmietnikowa z banerem
    w liście (OSM w626452461). Płot przerwany na działce alei miasta (wjazd 1)."""
    W_ = wyposazenie
    zl = lambda x: -264.0 - (x + 46.5) * 24.4 / 116.2                        # linia płotu za parkingiem na wschód od x −46,5
    odc = [[(-77.4, -257.5), (-56.6, -261.9), (-46.5, -264.0), (4.0, zl(4.0))], [(36.5, zl(36.5)), (69.7, -288.4)]]
    for i, pts in enumerate(odc):
        W_.PRZED.append(("plot_czarny_hale", lambda S, pts=pts: W_.plot_zielony(S, pts, "plot_rama_czarna", "plot_prety_czarne", 1.6)))
    A, B_ = np.array([-56.6, -261.9]), np.array([-46.5, -264.0])
    t = (B_ - A) / np.linalg.norm(B_ - A); n = np.array([-t[1], t[0]]); n = n if n[1] > 0 else -n
    c = (A + B_) / 2 + n * 1.45                                               # wiata przed płotem, drzwi od parkingu
    W_.PRZED.append(("wiata_smietnikowa_hale", lambda S, c=c, t=t, n=n: W_.wiata_smietnikowa(S, W_.X3(c[0], .12, c[1]), W_.X3(t[0], 0, t[1]), W_.X3(n[0], 0, n[1]))))
    # p43–p45: niebieskie znaki „P” na słupkach przy parkingu za halami (przed płotem, tarcza do ulicy)
    for (x_, z_) in ((-75.6, -257.3), (45.0, zl(45.0) + .7)):
        W_.PRZED.append(("znak_p_zamenhofa", lambda S, x_=x_, z_=z_: W_.znak_p_slup(S, W_.X3(x_, .1, z_), W_.X3(.21, 0, .98))))
    # p38, p39: przed narożnikiem płot z ciemnozielonych paneli przy chodniku (za nim żywopłot), lustro drogowe na rogu
    W_.PRZED.append(("plot_narozny_pest", lambda S: W_.plot_zielony(S, [(-176.8, -243.6), (-182.6, -268.6)], "plot_rama_ciemnoziel", "plot_prety_ciemnoziel", 1.3)))
    W_.PRZED.append(("zywoplot_narozny_pest", lambda S: W_.zywoplot(S, [(-177.9, -244.2), (-183.4, -267.4)], __import__("random").Random(91))))
    W_.PRZED.append(("lustro_drogowe_pest", lambda S: W_.lustro_drogowe(S, W_.X3(-174.6, .1, -247.2), W_.X3(.62, 0, .78))))
    # p51, p54, p55: graffiti „WKS” na płd. ścianie wieżowca Wyszyńskiego 7 nad garażami (litery na tynku, 2 cm przed licem)
    A, B_ = np.array([102.66, -204.19]), np.array([110.39, -200.71])
    t = (B_ - A) / np.linalg.norm(B_ - A); n = np.array([-t[1], t[0]]); n = n if n @ (A - np.array([101.0, -183.0])) > 0 else -n
    n3 = W_.X3(n[0], 0, n[1]); prawo = np.cross(UP, -n3)                # w prawo dla patrzącego na ścianę
    def graffiti(S, A=A, n3=n3, prawo=prawo):
        L_ = float(np.linalg.norm(B_ - A)); a0 = W_.X3(A[0], 0, A[1]) + n3 * .035
        a0 = a0 if prawo @ (W_.X3(B_[0], 0, B_[1]) - W_.X3(A[0], 0, A[1])) > 0 else W_.X3(B_[0], 0, B_[1]) + n3 * .035
        a = a0 + prawo * .6 + UP * 2.7; b = a + prawo * (L_ - 1.2); q = [a, b, b + UP * 2.65, a + UP * 2.65]   # ~7,3 × 2,65 m (p55)
        uv = [(0, 0), (1, 0), (1, 1), (0, 1)]
        idx = [0, 1, 2, 0, 2, 3] if np.dot(np.cross(q[1] - q[0], q[3] - q[0]), n3) > 0 else [0, 2, 1, 0, 3, 2]
        S.tri_list("wyposazenie", "graffiti_wks", q, nrm(n3), nrm(prawo), uv, uv, idx)
    W_.PRZED.append(("graffiti_wks_7", graffiti))


def wczytaj():
    """Mapa osiedla w metrach. Najpierw pełny wycinek (pobierz_osm.py: do ronda i szpitala), inaczej wycinek kolegi (gra)."""
    pelny = DANE.parent / "osiedle_osm.json"
    if pelny.exists():
        d = json.loads(pelny.read_text(encoding="utf-8"))
        # 30.11 (właściciel 15:58–16:13, o153: obszar 1:1 do ul. Kurpińskiego; Golden Dragon przy Skłodowskiej 18): rozszerzenie
        # na zachód — tylko obiekty OSM nowe względem osiedle_osm.json (pobranie 30.11; stare obiekty bez zmian, sprawdzone)
        zach = DANE.parent / "osiedle_osm_zachod.json"
        if zach.exists():
            z_ = json.loads(zach.read_text(encoding="utf-8")); juz = {x["osm"] for k in ("budynki", "ulice", "tereny") for x in d[k]}
            for k in ("budynki", "ulice", "tereny"): d[k] += [x for x in z_[k] if x["osm"] not in juz]
        # 30.11 23:30 (właściciel 21:01–23:28: Pestalozziego, ulica do Wyszyńskiego i Wyszyńskiego 5 ze zdjęć p01–p55): pas na
        # południe od z −254 m — tylko obiekty OSM nowe względem powyższych (pobranie 30.11)
        pol = DANE.parent / "osiedle_osm_poludnie.json"
        if pol.exists():
            z_ = json.loads(pol.read_text(encoding="utf-8")); juz = {x["osm"] for k in ("budynki", "ulice", "tereny") for x in d[k]}
            for k in ("budynki", "ulice", "tereny"): d[k] += [x for x in z_[k] if x["osm"] not in juz]
        # 8.12 (właściciel: tor żużlowy przy Sportowej): pas stadionu (teren.STADION) — tylko obiekty OSM nowe względem powyższych
        sta = DANE.parent / "osiedle_osm_stadion.json"
        if sta.exists():
            z_ = json.loads(sta.read_text(encoding="utf-8")); juz = {x["osm"] for k in ("budynki", "ulice", "tereny") for x in d[k]}
            for k in ("budynki", "ulice", "tereny"): d[k] += [x for x in z_[k] if x["osm"] not in juz]
        for b in d["budynki"]:
            b["poly"] = Polygon([tuple(p) for p in b["obrys"]]).buffer(0); b["pole_m2"] = round(b["poly"].area)
        for u in d["ulice"]: u["linia"] = [tuple(p) for p in u["linia"]]
        # 30.11 (IMG_2192, 10.2025): łącznika pieszego z OSM między ścieżką a parkingiem przed marketem nie ma — w tym
        # miejscu jest trawa i ogródek z palet przy burgerach
        d["ulice"] = [u for u in d["ulice"] if u.get("osm") != "w1368643506"]
        # 30.11 (właściciel 02:26: cała główna ulica 1 do 1; Street View 10.2025 o74/o76 przy markecie): Skłodowska między
        # skrzyżowaniami przy markecie ma 3 pasy (środkowy do skrętu, ciągłe linie po obu jego stronach), nie 2 jak przy 32a
        for u in d["ulice"]:
            if u.get("osm") == "w380056417": u["szer"] = 10.5
        # 30.11 (właściciel 06:02: szpital Jurasza; o114–o116, o95, satelita o80): podjazd SOR jest na poziomie +1 — płytę
        # i rampy buduje sor.py, więc ich osie z OSM nie są rysowane po ziemi; dochodzi dolna droga od bramy do przejazdu
        import sor as _sor
        d["ulice"] = [u for u in d["ulice"] if u.get("osm") != "w174084461"]
        for u in d["ulice"]:
            if u.get("osm") == "w1165561581": u["linia"] = [p for p in u["linia"] if p[0] >= -145.4]
            if u.get("osm") == "w1165561582": u["linia"] = [p for p in u["linia"] if tuple(round(q, 1) for q in p) != (-101.5, 116.2)]
        d["ulice"].append({"osm": "sor_dolna", "klasa": "service", "nazwa": None, "pasy": None, "jednokier": None, "rondo": False, "nawierzchnia": None,
                           "linia": list(_sor.DOLNA_DROGA)})
        # 30.11 07:25 (o16, o18–o23, Street View 09–10.2025): uliczka osiedlowa wzdłuż bloków Wyszyńskiego 9–13 do garaży
        # przy bloku 40 i dojazd między garażami a blokiem 40 są z asfaltu (łatanego), nie z kostki
        for u in d["ulice"]:
            if u.get("klasa") in ("residential", "service") and any(abs(p[0] - x_) < 1.0 and abs(p[1] - y_) < 1.0 for p in u["linia"] for (x_, y_) in ((153.8, 29.1), (160.1, 44.9))):
                u["nawierzchnia"] = "asphalt"
        # 30.11 (o19, o22 — Street View 10.2025): ulica osiedlowa w165842394 od skrzyżowania przy bloku 38 do bloku 34 jest
        # asfaltowa; dalej na zachód bez zdjęcia — zostaje jak było
        for u in list(d["ulice"]):
            if u.get("osm") == "w165842394":
                pk = [tuple(p) for p in u["linia"]]; i_ = next(i for i, p in enumerate(pk) if abs(p[0] - 21.0) < 1.0 and abs(p[1] - 25.0) < 1.0)
                u2 = dict(u, osm="w165842394_wsch", linia=pk[:i_ + 1], nawierzchnia="asphalt"); u["linia"] = pk[i_:]
                d["ulice"].append(u2)
        poludnie(d)
        for u in d["ulice"]:
            if u["osm"] == "w217962109":  # Łużycka: zostają oba zjazdy do bloków
                u["linia"] = [p for p in u["linia"] if p[1] >= -163.30]
                u["linia"] += [(-255.75, -165.5), (-254.7, -167.8), (-252.7, -170.2), (-247.5, -174.0)]
                u["promien_zawrotki"] = 6.5
            elif u["osm"] == "w184012513":  # poniżej skrzyżowania, między ścianą a granicą
                u["linia"] = [u["linia"][0], (-391.0, -115.5)]
                u.update(promien_zawrotki=9.3, wyspa=1.8)
        for t in d["tereny"]: t["linia"] = [tuple(p) for p in t["linia"]]
        # 30.11 (właściciel 25.11 19:08–19:09: „co to za kształt, co to za nachodzenie… parking do zmiany”; satelita
        # IMG_2164/2165, Street View IMG_2128 i 10.2025): parking przy uliczce ze szlabanem między barem a 32A to prosty
        # pas — uliczka środkiem, auta prostopadle po obu stronach, ciemny asfalt bez linii. Wielokąt z OSM (trapez
        # z wycięciem) zastąpiony równoległobokiem wzdłuż osi uliczki: 7,3 m w każdą stronę, długość jak w OSM.
        for t in d["tereny"]:
            if t.get("osm") != "w997347789": continue
            A_, B_ = np.array([30.8, 20.2]), np.array([41.1, -16.1]); tt_ = (B_ - A_) / np.linalg.norm(B_ - A_); nn_ = np.array([-tt_[1], tt_[0]])
            uu_ = [float((np.array(q_) - A_) @ tt_) for q_ in t["linia"]]; u0_, u1_ = min(uu_), max(uu_)
            t["linia"] = [tuple(A_ + tt_ * u0_ - nn_ * 7.3), tuple(A_ + tt_ * u1_ - nn_ * 7.3), tuple(A_ + tt_ * u1_ + nn_ * 7.3), tuple(A_ + tt_ * u0_ + nn_ * 7.3),
                          tuple(A_ + tt_ * u0_ - nn_ * 7.3)]
            t["nawierzchnia"] = "asphalt"; t["bez_linii"] = True
        return d
    d = json.loads(DANE.read_text(encoding="utf-8"))
    for b in d["budynki"]:
        b["poly"] = Polygon([((x - O[0]) / K, (z - O[1]) / K) for x, z in b["obrys_xz"]]).buffer(0)
    for u in d["ulice"]:
        u["linia"] = [((x - O[0]) / K, (z - O[1]) / K) for x, z in u["linia_xz"]]
    for t in d["tereny"]:
        t["linia"] = [((x - O[0]) / K, (z - O[1]) / K) for x, z in t["linia_xz"]]
    return d


def prostokat(poly):
    """Prostokąt najmniejszego pola: środek, oś długa (wektor jednostkowy), długość, szerokość."""
    r = list(poly.minimum_rotated_rectangle.exterior.coords)[:4]
    e1 = np.subtract(r[1], r[0]); e2 = np.subtract(r[2], r[1])
    if np.linalg.norm(e1) < np.linalg.norm(e2): e1, e2 = e2, e1
    c = np.mean(r, axis=0)
    return c, e1 / np.linalg.norm(e1), float(np.linalg.norm(e1)), float(np.linalg.norm(e2))


def kat_frontu(f):
    """Kąt obrotu (osiedle.przenies) taki, że front obiektu (ściana lokalna z = 0, patrzy na -Z) patrzy w kierunku f."""
    return math.degrees(math.atan2(-f[0], -f[1]))


def ustaw(c, a, L, W, f):
    """Z osi długiej a, kierunku frontu f: kąt i narożnik lokalny (0,0). Oś X lokalna wzdłuż ±a, Z = -f."""
    k = kat_frontu(f); cr, sr = math.cos(math.radians(k)), math.sin(math.radians(k))
    X = np.array([cr, -sr]); Zv = np.array([sr, cr])
    o = np.asarray(c) - X * L / 2 - Zv * W / 2
    return k, float(o[0]), float(o[1]), X


def front_ze_wystepow(poly, c, a):
    """Strona z występami klatek (więcej wierzchołków obrysu po jednej długiej stronie) albo None."""
    n = np.array([-a[1], a[0]])
    pts = np.array(poly.exterior.coords)[:-1] - c
    s = pts @ n
    lewo, prawo = (s > 0).sum(), (s < 0).sum()
    if abs(lewo - prawo) >= 3: return n if lewo > prawo else -n
    return None


_JEZDNE = None


def front_garazy(d, c, a, L, W):
    """25.11 (właściciel 15:19: „garaże chyba powinny być w drugą stronę […] nie ma dojazdu do garaży”): bramy na ten dłuższy bok,
    przed którym jest bliżej do jezdni albo parkingu (mediana z 5 promieni prostopadłych do boku, do 40 m); plac przed bramami
    sięga do jezdni (przedpole do 25 m) — dojazd."""
    global _JEZDNE
    if _JEZDNE is None:
        g = [LineString(u["linia"]).buffer((u.get("szer") or teren.SZER.get(u["klasa"], 4.6)) / 2) for u in d["ulice"]
             if u["klasa"] in ("service", "residential", "living_street", "unclassified", "tertiary", "secondary") and len(u["linia"]) > 1]
        for t in d["tereny"]:
            if t["rodzaj"] == "parking" and len(t["linia"]) > 2:
                try: g.append(Polygon(t["linia"]).buffer(0))
                except Exception: pass
        _JEZDNE = unary_union(g)
    n = np.array([-a[1], a[0]]); best = None
    for s_ in (1.0, -1.0):
        nn = n * s_; dl = []
        for u in np.linspace(-.4, .4, 5):
            p0 = np.asarray(c) + a * (u * L) + nn * (W / 2 + .3)
            x = LineString([tuple(p0), tuple(p0 + nn * 40)]).intersection(_JEZDNE)
            dl.append(40.0 if x.is_empty else Point(*p0).distance(x))
        m = float(np.median(dl))
        if best is None or m < best[0]: best = (m, nn)
    return best[1]


def front_do_drogi(d, c, a, klasy=("service", "residential", "tertiary")):
    n = np.array([-a[1], a[0]]); p = Point(*c); best = None
    for u in d["ulice"]:
        if u["klasa"] not in klasy or len(u["linia"]) < 2: continue
        q = LineString(u["linia"]).interpolate(LineString(u["linia"]).project(p))
        dist = p.distance(q)
        if best is None or dist < best[0]: best = (dist, np.array([q.x, q.y]) - c)
    v = best[1]
    return n if v @ n > 0 else -n

# nr: (kąt osi w stopniach na wschód od północy, przesunięcie x, z narożnika lokalnego (0,0) w metrach), ziarno balkonów
WIEZOWCE = {"28a": (11.5, -141.55, -53.05, 1), "30a": (12.25, -68.99, -33.14, 2), "32a": (11.5, -12.29, -13.70, 0),
            "34a": (11.0, 21.03, -56.82, 3)}


def przenies(src, dst, prefiks, kat, tx, tz, osobno=()):
    """osobno: nazwy grup źródła, które w grze mają być osobnymi obiektami (nie częścią `prefiks`) — np. ruchome taśmy startu."""
    c, s = math.cos(math.radians(kat)), math.sin(math.radians(kat))
    R = np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
    for (g, m), cz in src.dane().items():
        k = ((g if g in osobno else prefiks) + "/" + g, m)
        v = np.array(cz["v"]) @ R.T + np.array([tx, 0, tz]); n = np.array(cz["n"]) @ R.T
        t = np.array(cz["t"]); t3 = t[:, :3] @ R.T
        d = dst._c(*k); b = len(d["v"])
        d["v"] += [tuple(x) for x in v]; d["n"] += [tuple(x) for x in n]
        d["t"] += [tuple(a) + (w,) for a, w in zip(t3, t[:, 3])]
        d["uv"] += cz["uv"]; d["uv1"] += cz["uv1"]; d["i"] += [b + i for i in cz["i"]]


def wiezowce(dst):
    opis = {}
    for nr, (kat, tx, tz, seed) in WIEZOWCE.items():
        S, okien = blok_32a.zbuduj(nr, seed)
        przenies(S, dst, "w" + nr, kat, tx, tz)
        B = blok_32a
        # ściana wejściowa (północ połówki zachodniej) i ślepa ściana z napisem — przed nimi kostka do uliczki (IMG_1427)
        PRZEDPOLA.append((swiat(kat, tx, tz, 0, B.DL), swiat(kat, tx, tz, B.SZ_POL, B.DL), kier(kat, 0, 1), 16.0, "kostka"))
        # zejście do piwnicy przed ścianą wejściową (blok_32a.klatka, 25.11): wykop z dnem i ścianami — teren go omija
        x0_, x1_ = B.SZ_POL - B.ZEJ_U1, B.SZ_POL - B.ZEJ_U0                  # u → x lokalne (t = −X od narożnika SZ_POL)
        MODELE.append(Polygon([tuple(swiat(kat, tx, tz, x, z)) for x, z in ((x0_, B.DL), (x1_, B.DL), (x1_, B.DL + B.ZEJ_D), (x0_, B.DL + B.ZEJ_D))]))
        PRZEDPOLA.append((swiat(kat, tx, tz, B.SZ_POL, B.DL + B.USKOK), swiat(kat, tx, tz, 2 * B.SZ_POL, B.DL + B.USKOK), kier(kat, 0, 1), 14.0, "kostka"))
        opis[nr] = {"trojkatow": trojkaty(S), "okien": okien, "kat": kat, "x": tx, "z": tz}
    return opis


# bloki czterokondygnacyjne: numer -> paleta (paleta.py, ze zdjęć). Strona wejść: z występów klatek w OSM (28, 30),
# dla pozostałych — do najbliższej drogi osiedlowej (ZAŁOŻENIE, na liście do potwierdzenia przez właściciela).
BLOKI4 = {"28": 4, "30": 1, "32": 2, "34": 3, "36": 6, "38": 5}   # 36: paleta 6 — jasnoszary z beżowym pasem dołu i klatki (o22)
# 30.11 (o22): front (strona klatek) ze zdjęcia, gdy OSM nie ma występów klatek — kierunek, w który patrzy ściana z wejściami
FRONT_ZDJ = {"36": (-1.0, 0.0), "32": (1.0, 0.0), "34": (1.0, 0.0)}   # 38: paleta 5 — jasnoszary z miętowym cokołem (o18, o20)
FRONT_ZRODLO = {"36": "ZDJĘCIE (o22, o134): klatki od zachodu",
                "32": "ZDJĘCIE (o140; właściciel 30.11 14:30: „wejścia takie same jak 30”, za zielonym płotem): klatki od wschodu",
                "34": "ZDJĘCIE (o133, Street View 10.2025): klatki od wschodu, od garaży"}
# 30.11: wysokość dolnego pasa ze zdjęć (nad nadprożami okien parteru); reszta bloków — blok4.PAS_DOL
PAS_DOL_ZDJ = {"36": 3.4, "32": 3.7, "30": 3.7}   # 36: o22; 30, 32: o141, o140 — pas sięga do 40% między nadprożem parteru a parapetem 1. p.
OKNA_WASKIE = {"30", "32", "34"}          # 30.11 (o141, o140, o133): od strony wejść tylko wąskie okna parami
# 30.11 (o133): pierwsza klatka bloku 34 tuż przy szczycie południowym (środek ~4 m od narożnika); kolejne co 15,7 m jak w 30
# — ZAŁOŻENIE dla 2. i 3. klatki (brak zdjęcia północnej części frontu 34)
KLATKI_OD_PLD = {"34": [4.0, 19.7, 35.4]}
PN = np.array([0., 1.])
MODELE = []      # obrysy budynków postawionych modelem (teren je omija)
PRZEDPOLA = []   # (A, B, normalna na zewnątrz, maks. głębokość, materiał) — kostka od ściany wejściowej do jezdni


def swiat(kat, tx, tz, x, z):
    c, s_ = math.cos(math.radians(kat)), math.sin(math.radians(kat))
    return np.array([c * x + s_ * z + tx, -s_ * x + c * z + tz])


def kier(kat, x, z):
    c, s_ = math.cos(math.radians(kat)), math.sin(math.radians(kat))
    return np.array([c * x + s_ * z, -s_ * x + c * z])


def boiska_asfalt(d):
    """Plac za 32a (OSM: playground 846 m²) — właściciel 23.11, 16:26: „małe boisko na asfalcie z bramkami, placu zabaw
    nie musisz” (zdjęcia stamtąd nie ma). Wybór: plac zabaw z OSM najbliżej 32a (< 60 m)."""
    c32 = Point(*swiat(*WIEZOWCE["32a"][:3], 9.3, 15.0)); out = []
    for t in d["tereny"]:
        if t["rodzaj"] != "playground" or len(t["linia"]) < 3: continue
        p = Polygon(t["linia"]).buffer(0)
        if p.centroid.distance(c32) < 60: t["rodzaj"] = "boisko_asfalt"; out.append(p)
    return out


def _garaz_rog(d, P, maks=12.0, z_kierunkiem=False):
    """Najbliższy narożnik rzędu garaży (prostokąt obrysu OSM) do punktu P (mapa) albo None. z_kierunkiem: (narożnik,
    jednostkowy kierunek dłuższego boku od drugiego końca rzędu DO narożnika — przedłużenie lica garaży za narożnik)."""
    best = None
    for b in d["budynki"]:
        if b.get("rodzaj") != "garages": continue
        r = [np.array(q) for q in list(b["poly"].minimum_rotated_rectangle.exterior.coords)[:4]]
        for i, q in enumerate(r):
            dd = float(np.hypot(q[0] - P[0], q[1] - P[1]))
            if dd < maks and (best is None or dd < best[0]):
                sas = max((r[i - 1], r[(i + 1) % 4]), key=lambda s_: float(np.linalg.norm(s_ - q)))   # sąsiad po dłuższym boku
                best = (dd, q, (q - sas) / float(np.linalg.norm(q - sas)))
    if best is None: return None
    return (best[1], best[2]) if z_kierunkiem else best[1]


def przed_klatkami(d, nr, k, ox, oz, L, W, X, kl_x=None):
    """30.11 — teren przed ścianą z wejściami bloków 32, 34, 36, 40 ze zdjęć Street View 09–10.2025 (właściciel: osiedle 1 do 1,
    porównywać cały kadr, nie tylko budynek). Układ lokalny bloku: x wzdłuż (0..L), z = 0 ściana z wejściami, z < 0 przed nią;
    u = odległość od szczytu południowego (od ulicy osiedlowej i garaży).
    - 34 (o133): przy ścianie trawa i krzewy ~2,6 m, ścieżka z kostki 1,8 m wzdłuż całego bloku do ulicy, dojścia do klatek;
      przy szczycie płyty sześciokątne i murek oporowy z barierką (ogródek przed szczytem).
    - 36 (o134): trawa ~3 m, ścieżka z kostki 1,8 m, dojścia; przy szczycie szary płot z furtką w poprzek ścieżki, żywopłot
      wzdłuż szczytu i krzewy od strony garaży.
    - 32 (o140, właściciel 14:30): narożnik bloku — koniec garaży zamknięty zielonym płotem z bramą przesuwną (siatka osłonowa)
      i furtką; do bramy ścieżka z kostki, za płotem wzdłuż klatek ta sama kostka (za płotem nie widać — jak przy 30, o141).
    - 40 (o138): między końcem garaży a narożnikiem zielony płot z dwuskrzydłową bramą na ścieżce z kostki ~3 m, ścieżka
      wzdłuż klatek, przy ścianie pas trawy z krzewami ~2,5 m."""
    pol = bool(X @ PN > 0)                                  # x = 0 na południu
    xu = lambda u: u if pol else L - u
    Pm = lambda u, z: swiat(k, ox, oz, xu(u), z)
    R_ = lambda u0, u1, z0, z1: Polygon([tuple(Pm(u, z)) for u, z in ((u0, z0), (u1, z0), (u1, z1), (u0, z1))]).buffer(0)
    Zv = np.array([math.sin(math.radians(k)), math.cos(math.radians(k))]); o_ = np.array([ox, oz])
    lok = lambda P: (float((np.asarray(P) - o_) @ X), float((np.asarray(P) - o_) @ Zv))     # mapa -> (x, z) lokalne
    kl = [(x_ if pol else L - x_) for x_ in kl_x] if kl_x else [L * (2 * i + 1) / 6 for i in range(3)]   # u środków klatek
    W_ = wyposazenie
    if nr == "34":
        z0, z1 = -2.6, -4.4
        teren.TRAWA_EXTRA.append(R_(-.5, L + .5, z0, .5))
        teren.KOSTKA_EXTRA.append(R_(-9.0, L, z1, z0))
        for c in kl: teren.KOSTKA_EXTRA.append(R_(c - 1.0, c + 1.0, z0 - .05, -.2))
        teren.SZESC_EXTRA.append(R_(-9.0, -6.3, z1 - .7, z0 + .3))
        # o133: murek z barierką biegnie w poprzek przed szczytem (od lewej krawędzi ścieżki na zachód), nie wzdłuż ścieżki —
        # wzdłuż ścieżki po lewej są krzewy
        pts = [tuple(Pm(-6.0, z0 + .2)), tuple(Pm(-6.0, W - .5))]
        W_.PRZED.append(("murek_barierka_34", lambda S, pts=pts: W_.murek_barierka(S, pts)))
    elif nr == "36":
        z0, z1 = -3.0, -4.8
        teren.TRAWA_EXTRA.append(R_(-.5, L + .5, z0, .5))
        teren.KOSTKA_EXTRA.append(R_(-10.0, L, z1, z0))
        for c in kl: teren.KOSTKA_EXTRA.append(R_(c - 1.0, c + 1.0, z0 - .05, -.2))
        # 30.11 15:47 (właściciel: „ten płot też — tragedia”; o134 z bliska): płot jest TYLKO w poprzek ścieżki — furtka
        # z tabliczką i po ~0,8 m przęsła z każdej strony, wchodzące w krzewy; dalej krzewy, nie płot. Po prawej (do ściany)
        # gęste krzewy w linii furtki, po lewej (od garaży) jeden wysoki krzew przy furtce; wzdłuż szczytu żywopłot.
        u_ = -1.5
        W_.PRZED.append(("plot_szary_36", lambda S, a=tuple(Pm(u_, z0 + .9)), b=tuple(Pm(u_, z0 + .05)), c=tuple(Pm(u_, z1 - .05)), e=tuple(Pm(u_, z1 - .8)):
                         (W_.plot_zielony(S, [a, b], "plot_rama_szara", "plot_prety_szare", 1.25), W_.plot_zielony(S, [c, e], "plot_rama_szara", "plot_prety_szare", 1.25))))
        W_.PRZED.append(("furtka_36", lambda S, a=tuple(Pm(u_, z0 + .05)), b=tuple(Pm(u_, z1 - .05)): W_.furtka(S, a, b, "plot_rama_szara", "plot_prety_szare", 1.25)))
        W_.PRZED.append(("tabliczka_36", lambda S, o=W_.X3(*(lambda q: (q[0], .85, q[1]))(Pm(u_ - .06, (z0 + z1) / 2 + .25))), t=W_.X3(*(lambda q: (q[0], 0, q[1]))(np.array(Pm(0, 1)) - np.array(Pm(0, 0)))):
                         W_.B(S, "wyposazenie", "tablica_biala", o - t * .2, t, np.cross(UP, t), .4, .2, .015)))
        import random as _r
        W_.PRZED.append(("zywoplot_36", lambda S, p1=[tuple(Pm(-2.6, -2.3)), tuple(Pm(-2.6, W - .3))], p2=[tuple(Pm(-3.4, z1 - 1.1)), tuple(Pm(-1.4, z1 - 1.1))],
                                                  p3=[tuple(Pm(u_ - .1, -.4)), tuple(Pm(u_ - .1, z0 + 1.0))]:
                         (W_.zywoplot(S, p1, _r.Random(36)), W_.zywoplot(S, p2, _r.Random(37)), W_.zywoplot(S, p3, _r.Random(38)))))
    elif nr in ("32", "40"):
        # narożnik ściany z wejściami przy szczycie południowym; przy 40 płot idzie ~1,8 m przed szczytem i dalej wzdłuż niego
        # (o138: na prawo od bramy płot biegnie przed krzewami pod szczytem)
        rog = Pm(-.15, -.15) if nr == "32" else Pm(-1.8, -.15)
        G0 = _garaz_rog(d, rog)
        if G0 is None: print("UWAGA: przy bloku", nr, "brak garaży do płotu"); return
        xg, zg = lok(G0); ug = xg if pol else L - xg
        A = rog; B = np.array(G0); dl = float(np.linalg.norm(B - A)); t_ = (B - A) / dl
        if nr == "32":
            # 30.11 15:28 (właściciel: „płotek po skosie — ma być na wprost i iść od garaży normalnie”, o140): płot jest
            # przedłużeniem lica garaży (strona z bramami) prosto do ściany z wejściami, nie skosem do narożnika bloku.
            # Od bloku: przęsło płotu (za nim kontener), brama przesuwna z siatką, furtka przy garażu — proporcje z o140 (40/42/18 %).
            G0, kg = _garaz_rog(d, rog, z_kierunkiem=True)
            xg0, zg0 = lok(G0); dxg, dzg = float(kg @ X), float(kg @ Zv)
            tt = -zg0 / dzg if abs(dzg) > 1e-6 else 0.0                     # przecięcie z licem ściany (z lokalne = 0)
            A = np.array(swiat(k, ox, oz, xg0 + dxg * (tt - .1 / max(abs(dzg), .2)), -.1))   # 10 cm przed ścianą
            B = np.array(G0); dl = float(np.linalg.norm(B - A)); t_ = (B - A) / dl
            p1 = A + t_ * dl * .40; p2 = A + t_ * dl * .82; p3 = B
            sr = lok(p1 + (p2 - p1) / 2)[1]                    # z lokalne środka bramy
            W_.PRZED.append(("plot_zielony_32_wsch", lambda S, a=tuple(A), b=tuple(p1): W_.plot_zielony(S, [a, b])))
            W_.PRZED.append(("brama_przesuwna_32", lambda S, a=tuple(p1), b=tuple(p2): W_.brama_przesuwna(S, a, b)))
            W_.PRZED.append(("furtka_32", lambda S, a=tuple(p2), b=tuple(p3): W_.furtka(S, a, b)))
            # o140: za przęsłem płotu przy ścianie brązowy kontener 1100 l (od strony klatek)
            nk = np.array([-t_[1], t_[0]]); nk = nk if float(nk @ (np.array(Pm(L / 2, -1.0)) - A)) > 0 else -nk
            kp = A + t_ * dl * .2 + nk * 1.0
            W_.PRZED.append(("kontener_32", lambda S, o=W_.X3(kp[0], .12, kp[1]), t=W_.X3(t_[0], 0, t_[1]): W_.kontener_1100(S, o, t)))
            z0, z1 = min(-1.5, sr + .9), sr - .9
        else:
            z1 = zg + .4; z0 = z1 + 3.0                          # ścieżka ~3 m przy końcu garaży (o138)
            pm = A + t_ * (float(np.dot(np.array(Pm(ug, (z0 + z1) / 2)) - A, t_)))
            g0, g1 = pm - t_ * 1.6, pm + t_ * 1.6
            ZC = ("plot_rama_ciemnoziel", "plot_prety_ciemnoziel")          # o138: płot butelkowozielony, nie jasnozielony jak przy 32
            W_.PRZED.append(("plot_zielony_40", lambda S, a=tuple(Pm(-1.8, W + .3)), a2=tuple(A), b=tuple(g0), c=tuple(g1), e=tuple(B):
                             (W_.plot_zielony(S, [a, a2, b], *ZC, H=1.5), W_.plot_zielony(S, [c, e], *ZC, H=1.5))))
            W_.PRZED.append(("brama_40", lambda S, a=tuple(g1), b=tuple(pm), c=tuple(g0): (W_.furtka(S, a, b, *ZC, H=1.5), W_.furtka(S, c, b, *ZC, H=1.5))))
        teren.TRAWA_EXTRA.append(R_(-.5, L + .5, z0, .5))
        teren.KOSTKA_EXTRA.append(R_(-12.0 if nr == "32" else -10.0, L, z1, z0))
        for c in kl:
            teren.KOSTKA_EXTRA.append(R_(c - 1.0, c + 1.0, z0 - .05, -.2))


# 1.12 (właściciel 30.11, 21:01–23:28: ulica od Wyszyńskiego obok bloku Pestalozziego 8 „1 do 1” ze zdjęć p01–p55): bloki
# czterokondygnacyjne wzorem blok4. kol = paleta (7 jasnoszary z pomarańczowymi klatkami, 8 ochra), klatki = liczba pasów
# klatek od strony wejść, napis = napis na szczycie (strona świata), mural = szczyt z muralem; pas = (A, B, szerokość) —
# blok 8 ma obrys w kształcie „I” (głębsze końce od podwórza), model to pas wzdłuż ulicy od linii A–B na wschód
PEST4 = {
    "w165806077": dict(nr="8", kol=7, klatki=4, klatka="klatka_pest", napis=("napis_pest8", "S"), szczyt_bal="S", ogrodki=True, front_bal=1,
                       pas=((-140.53, -183.67), (-156.94, -245.59), 11.6), front=(-1.0, .26),
                       zr="ZDJ p01, p34, p35, p37: 4 kond., jasnoszary, 4 pomarańczowe pasy klatek od Pestalozziego, napis na szczycie płd."),
    "w165806065": dict(nr="8a", kol=7, klatki=3, klatka="klatka_pest", zr="ZDJ p12–p15: 4 kond., jasnoszary, pomarańczowe klatki"),
    "w165806058": dict(nr="8b", kol=8, klatki=3, klatka="klatka_ochra", zr="ZDJ p41, p42: 4 kond., ochra"),
    "w165806062": dict(nr="8c", kol=8, klatki=3, klatka="klatka_ochra", zr="ZDJ p47, p48: 4 kond., ochra"),
    "w165806073": dict(nr="8d", kol=8, klatki=3, klatka="klatka_ochra", zr="ZDJ p49, p50: 4 kond., ochra, ciemniejszy dół"),
    "w165806085": dict(nr="W5", kol=8, klatki=3, klatka="klatka_ochra", mural=("napis_mural_wysz5", "N"),
                       zr="ZDJ p52, p53, p55: Wyszyńskiego 5, 4 kond., ochra, mural na szczycie płn. (własny projekt)"),
}


def blok_pest(d, b, sp, dst):
    if "pas" in sp:
        A_, B_, W = np.array(sp["pas"][0]), np.array(sp["pas"][1]), sp["pas"][2]
        a = (B_ - A_) / np.linalg.norm(B_ - A_); L = float(np.linalg.norm(B_ - A_))
        f = np.array(sp["front"]); f = f / np.linalg.norm(f)
        n_ = np.array([-a[1], a[0]]); n_ = n_ if n_ @ f > 0 else -n_
        c = (A_ + B_) / 2 - n_ * W / 2; zrodlo = "ZDJĘCIE: klatki od ulicy"
    else:
        c, a, L, W = prostokat(b["poly"])
        f = front_ze_wystepow(b["poly"], c, a); zrodlo = "występy klatek w OSM"
        if f is None: f = front_do_drogi(d, c, a); zrodlo = "ZAŁOŻENIE: do najbliższej drogi"
    k, ox, oz, X = ustaw(c, a, L, W, f)
    pn_E = bool(X @ PN > 0)                                   # szczyt E (x = L) patrzy na północ
    strona = lambda sw: ("E" if pn_E else "W") if sw == "N" else ("W" if pn_E else "E")
    napis, nstr = (sp["napis"][0], strona(sp["napis"][1])) if "napis" in sp else (None, "W")
    mur = blok4.MURAL_SZCZYT = (strona(sp["mural"][1]), sp["mural"][0]) if "mural" in sp else None
    szb = strona(sp["szczyt_bal"]) if "szczyt_bal" in sp else None
    # p37: napis przy narożniku od ulicy, pion balkonów (brązowe płyty) przy narożniku od podwórza
    blok4.NAPIS_PRZY_FRONCIE = True; blok4.SZCZYT_BAL_TYLKO_PION = True; blok4.SZCZYT_BAL_TYP = "blacha_braz"
    blok4.FRONT_BAL = sp.get("front_bal", 0)              # p35: piony małych balkonów od ulicy (blok 8)
    kl_c = [L * (2 * i + 1) / (2 * sp["klatki"]) for i in range(sp["klatki"])]
    try:
        S, okien = blok4.zbuduj(L, W, sp["nr"], sp["kol"], klatki=sp["klatki"], seed=sum(map(ord, sp["nr"])), napis_szczyt=napis,
                                napis_strona=nstr, szczyt_bal=szb, bal_rog="tyl", kl_c=kl_c)
    finally:
        blok4.MURAL_SZCZYT = None; blok4.NAPIS_PRZY_FRONCIE = False; blok4.SZCZYT_BAL_TYLKO_PION = False; blok4.SZCZYT_BAL_TYP = "blacha_biala"
        blok4.FRONT_BAL = 0
    if sp.get("ogrodki"):
        # p01, p34, p37: przed blokiem od ulicy ogródki — niski murek z cegły przy chodniku, za nim strzyżony żywopłot;
        # przejścia do klatek wolne (2,4 m)
        Zv = np.array([math.sin(math.radians(k)), math.cos(math.radians(k))]); o2 = np.array([ox, oz])
        Pm = lambda u, z: tuple(o2 + X * u + Zv * z)
        prz = sorted([(c_ - 1.2, c_ + 1.2) for c_ in kl_c]); odc = []; u0 = .6
        for a_, b_ in prz: odc.append((u0, a_)); u0 = b_
        odc.append((u0, L - .6))
        import random as _r
        for i, (a_, b_) in enumerate(odc):
            W_ = wyposazenie
            W_.PRZED.append(("murek_cegla_p8", lambda S, p=[Pm(a_, -3.6), Pm(b_, -3.6)]: W_.murek_ceglany(S, p)))
            W_.PRZED.append(("zywoplot_p8", lambda S, p=[Pm(a_ + .3, -2.9), Pm(b_ - .3, -2.9)], i=i: W_.zywoplot(S, p, _r.Random(80 + i))))
        for c_ in kl_c:                                                   # dojścia do klatek z kostki
            teren.KOSTKA_EXTRA.append(Polygon([Pm(c_ - 1.0, 0), Pm(c_ + 1.0, 0), Pm(c_ + 1.0, -7.5), Pm(c_ - 1.0, -7.5)]))
    for (g_, m_) in [k_ for k_ in S.cz if k_[1] == "klatka4"]: S.cz[(g_, sp["klatka"])] = S.cz.pop((g_, m_))
    przenies(S, dst, "bp" + sp["nr"], k, ox, oz)
    MODELE.append(b["poly"] if "pas" not in sp else Polygon([tuple(c + a * u * L / 2 + n_ * v * W / 2) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))]))
    return {"L": round(L, 2), "W": round(W, 2), "kat": round(k, 2), "klatki": sp["klatki"], "okien": okien, "front": zrodlo, "zr": sp["zr"],
            "napis": (napis, nstr) if napis else None, "mural": mur, "trojkatow": trojkaty(S)}


def bloki(d, dst):
    opis = {}
    for b in d["budynki"]:
        nr = b.get("nr"); ul = (b.get("ulica") or "")
        if b["osm"] in PEST4 and teren.OKNO.contains(b["poly"].centroid):
            opis["pest_" + PEST4[b["osm"]]["nr"]] = blok_pest(d, b, PEST4[b["osm"]], dst); continue
        if ul.startswith("Marii") and nr == "40" and b["pole_m2"] > 300:
            # 30.11 (właściciel: bloki ze zdjęć 1 do 1; o15, o16, o18): blok 40 osobnym wzorem — 5 kondygnacji, pomarańcz
            # z łososiowymi pasami; wnęki klatek z obrysu OSM (strona z wierzchołkami wnęk = zachodnia)
            c, a, L, W = prostokat(b["poly"]); f = front_ze_wystepow(b["poly"], c, a)
            k, ox, oz, X = ustaw(c, a, L, W, f); Zv = np.array([-X[1], X[0]]) if np.array([-X[1], X[0]]) @ f < 0 else np.array([X[1], -X[0]])
            o_ = np.asarray(c) - X * L / 2 - Zv * W / 2
            xs = sorted(float((np.array(q) - o_) @ X) for q in list(b["poly"].exterior.coords)[:-1] if .4 < float((np.array(q) - o_) @ Zv) < 1.5)
            kl_c = [(xs[i] + xs[i + 1]) / 2 for i in range(0, len(xs) - 1, 2)]
            S, okien = blok40.zbuduj(L, W, kl_c, poludnie_przy_L=bool(X @ PN < 0))
            przenies(S, dst, "b40", k, ox, oz); MODELE.append(b["poly"])
            przed_klatkami(d, "40", k, ox, oz, L, W, X, kl_c)
            opis[nr] = {"L": round(L, 2), "W": round(W, 2), "kat": round(k, 2), "klatki_x": [round(x, 2) for x in kl_c], "okien": okien,
                        "poludnie_przy_L": bool(X @ PN < 0), "front": "wnęki klatek w OSM", "trojkatow": trojkaty(S)}
            continue
        if not ul.startswith("Marii") or nr not in BLOKI4 or b["pole_m2"] < 300 or w_lesie(b["poly"].centroid): continue
        c, a, L, W = prostokat(b["poly"])
        f = front_ze_wystepow(b["poly"], c, a); zrodlo = "występy klatek w OSM"
        if f is None and nr in FRONT_ZDJ:
            n_ = np.array([-a[1], a[0]]); f = n_ if n_ @ np.array(FRONT_ZDJ[nr]) > 0 else -n_; zrodlo = FRONT_ZRODLO[nr]
        if f is None: f = front_do_drogi(d, c, a); zrodlo = "ZAŁOŻENIE: do najbliższej drogi"
        k, ox, oz, X = ustaw(c, a, L, W, f)
        strona = "W" if (-X) @ PN > 0 else "E"           # napis na szczycie od głównej ulicy (północ)
        # 30.11 (o18, o20): blok 38 ma pion balkonów w szczycie południowym (od garaży) przy narożniku płd.-zach.,
        # nie z tyłu przy szczycie; lokalnie z = 0 to strona frontu (f), więc narożnik zachodni = front, gdy front patrzy na zachód
        szb = ("E" if strona == "W" else "W") if nr in ("38", "36") else None
        # 30.11 (o134): w szczycie płd. bloku 36 pion balkonów z brązowoczerwonymi płytami przy narożniku TYLNYM (wschodnim),
        # reszta szczytu ślepa, biała, w poziome rowki co ~0,45 m, cokół ceglasty; front: żółte poziome pasy na stropach,
        # żółty dół parteru i pasy klatek, jasnoszare pola
        if nr == "36":
            blok4.SZCZYT_BAL_TYLKO_PION = True; blok4.SZCZYT_BAL_TYP = "blacha_braz"; blok4.PASY_KOND = (.5, "pas_zolty_36")
        pas_stary = blok4.PAS_DOL
        if nr in PAS_DOL_ZDJ: blok4.PAS_DOL = PAS_DOL_ZDJ[nr]   # o22, o140: pas dołu sięga nad okna parteru (nadproże 3,10 m)
        blok4.SZCZYT_BEZ_PASA = nr in ("34", "36")                # o133, o134: szczyty 34 i 36 białe do cokołu
        blok4.SZCZYT_OKNA_FRONT = nr in ("32", "34")              # o140, o133: okna szczytu przy narożniku od wejść
        pol_ = bool(X @ PN > 0)
        kl_c = [u if pol_ else L - u for u in KLATKI_OD_PLD[nr]] if nr in KLATKI_OD_PLD else [L * (2 * i + 1) / 6 for i in range(3)]
        try:
            S, okien = blok4.zbuduj(L, W, nr, BLOKI4[nr], klatki=3, seed=int(nr), napis_szczyt="napis_blok_" + nr, napis_strona=strona, szczyt_bal=szb,
                                    bal_rog=("front" if f[0] < 0 else "tyl") if nr != "36" else "tyl", klatka_dol="cokol4" if nr == "38" else None,   # o19: wejście w miętowym obramieniu (cokol4 -> cokol_mieta niżej)
                                    kl_c=kl_c, waskie=nr in OKNA_WASKIE)
        finally:
            blok4.PAS_DOL = pas_stary; blok4.SZCZYT_BEZ_PASA = False; blok4.SZCZYT_OKNA_FRONT = False
            blok4.SZCZYT_BAL_TYLKO_PION = False; blok4.SZCZYT_BAL_TYP = "blacha_biala"; blok4.PASY_KOND = None
        if nr == "36":                                    # o22, o134: pasy klatek żółte jak pas dołu
            for (g_, m_) in [k_ for k_ in S.cz if k_[1] == "klatka4"]: S.cz[(g_, "klatka_bez")] = S.cz.pop((g_, m_))
            for (g_, m_) in [k_ for k_ in S.cz if k_[1] == "cokol4"]: S.cz[(g_, "cokol_36")] = S.cz.pop((g_, m_))   # o134: cokół ceglasty
            # rowki szczytu płd. (o134): listwy 3 cm w ciemniejszym tynku, 2 cm przed licem, na ślepej części (bez pionu balkonów)
            xg, nx = (-.02, -1.0) if szb == "W" else (L + .02, 1.0)
            nn = np.array([nx, 0., 0.]); tz = np.array([0., 0., 1.])
            v = blok4.COKOL + .35
            while v < blok4.ATTYKA - .3:
                a_, b_ = np.array([xg, v, .3]), np.array([xg, v, W - 3.4])
                S.quad("szczyt_" + szb, "rowek_36", a_, b_, b_ + UP * .03, a_ + UP * .03, t=tz * (-nx), kier=nn)
                v += .45
        KL_MAT = {"34": "klatka_wrzos", "30": "klatka_30", "32": "klatka_32"}   # o133, o141, o140: barwa pasów klatek ze zdjęć
        if nr in KL_MAT:
            for (g_, m_) in [k_ for k_ in S.cz if k_[1] == "klatka4"]: S.cz[(g_, KL_MAT[nr])] = S.cz.pop((g_, m_))
        if nr == "38":                                    # o18, o20: cokół bloku 38 jest miętowy, nie szary
            for (g_, m_) in [k_ for k_ in S.cz if k_[1] == "cokol4"]: S.cz[(g_, "cokol_mieta")] = S.cz.pop((g_, m_))
            # o19, o21: pasy klatek oliwkowe (okienka co pół kondygnacji, brązowe drzwi wejściowe)
            for (g_, m_) in [k_ for k_ in S.cz if k_[1] == "klatka4"]: S.cz[(g_, "klatka_oliwka")] = S.cz.pop((g_, m_))
        przenies(S, dst, "b" + nr, k, ox, oz); MODELE.append(b["poly"])
        if nr in ("32", "34", "36"):
            przed_klatkami(d, nr, k, ox, oz, L, W, X, kl_c)
        elif nr not in ("36", "38"):
            PRZEDPOLA.append((swiat(k, ox, oz, 0, 0), swiat(k, ox, oz, L, 0), kier(k, 0, -1), 12.0, "kostka"))
        else:
            # 30.11 08:23–11:00 (właściciel: „chodnik za szeroki”, potem „usunąłeś całkowicie”; o19 z bliska): przed wejściami
            # bloku 38 od ściany: pas trawy ~1,3 m, asfaltowy chodnik ~2 m wzdłuż całego bloku, krawężnik, za nim asfalt,
            # na którym przy krawężniku stoją auta (o19: dwa auta przy chodniku). Przy każdej klatce asfalt od chodnika do drzwi.
            R_ = lambda x0, x1, z0, z1: Polygon([tuple(swiat(k, ox, oz, x, z)) for x, z in ((x0, z0), (x1, z0), (x1, z1), (x0, z1))])
            teren.ASF_EXTRA.append(R_(-1.0, L + 1.0, -3.3, -1.3))
            for c_ in [L * (2 * i_ + 1) / 6 for i_ in range(3)]:
                teren.ASF_EXTRA.append(R_(c_ - 1.2, c_ + 1.2, -1.4, -.30))
            teren.TRAWA_EXTRA.append(R_(-1.0, L + 1.0, -1.3, .5))     # pas trawy przy ścianie (bez opaski z kostki), dojścia zostają
            # blok 36: przed klatkami (od garaży) BEZ ZDJĘCIA z bliska — nie stawiam placu z kostki 12 m (założenie, które przy
            # bloku 38 okazało się złe); trawa, chodnik i dojścia jak przy sąsiednim 38, bez pasa jezdni
            if nr == "38":
                pas_ = R_(-1.0, L + 1.0, -9.3, -3.3)
                d["tereny"].append({"rodzaj": "parking", "osm": "b38_pas", "nawierzchnia": "asphalt", "bez_linii": True,
                                    "linia": [tuple(q_) for q_ in pas_.exterior.coords]})
        opis[nr] = {"L": round(L, 2), "W": round(W, 2), "kat": round(k, 2), "front": zrodlo, "trojkatow": trojkaty(S)}
    return opis


def male(d, dst):
    opis = {}
    for i, b in enumerate(d["budynki"]):
        nr = b.get("nr"); rodzaj = b.get("rodzaj")
        if w_lesie(b["poly"].centroid) or not teren.OKNO.contains(b["poly"].centroid): continue
        c, a, L, W = prostokat(b["poly"])
        if rodzaj == "garages":
            f = np.array(b["front"]) if b.get("front") else front_garazy(d, c, a, L, W); k, ox, oz, X = ustaw(c, a, L, W, f)
            # 30.11 (o16, o18, o20, o22): garaże między blokami 38 i 40 — boki i tył szare, front biały, bramy brązowe i czerwone
            szare = b["poly"].centroid.distance(Point(145.0, 41.0)) < 8
            if b["osm"] == "zdj_garaze_16":          # 1.12 (p07–p09): białe pilastry, szare ściany, zielone bramy z blachy
                S = maly.garaze(L, W, seed=i, kolor="garaz_szary", kolor_front="pilaster", typy_bram=("brama_uchylna_ziel",))
                PRZEDPOLA.append((swiat(k, ox, oz, 0, 0), swiat(k, ox, oz, L, 0), kier(k, 0, -1), 9.0, "kostka"))
            elif b["osm"] == "w426763156":           # 1.12 (p54, p55): przy wieżowcu 7 — białe, bramy brązowe i rdzawe
                S = maly.garaze(L, W, seed=i, kolor="pilaster", kolor_front="pilaster", typy_bram=("brama_drewno_braz", "brama_uchylna", "brama_drewno_czerw"))
            else:
                S = maly.garaze(L, W, seed=i, kolor="garaz_szary" if szare else ("garaz_a" if i % 2 else "garaz_b"), kolor_front="pilaster" if szare else None,
                                typy_bram=("brama_drewno_braz", "brama_drewno_braz", "brama_drewno_czerw") if szare else None)
            nazwa = "garaze_%d" % i
        elif nr == "34b":
            n = np.array([-a[1], a[0]]); f = n if n @ PN > 0 else -n       # front na północ (uliczka), mural na zachód
            k, ox, oz, X = ustaw(c, a, L, W, f); S = maly.bar_mleczny(L, W); nazwa = "bar_34b"
        elif nr == "34B" or (rodzaj == "retail" and nr in ("32B",)) or (rodzaj == "retail" and b["pole_m2"] < 160 and nr is None):
            n = np.array([-a[1], a[0]]); f = n if n @ PN > 0 else -n
            k, ox, oz, X = ustaw(c, a, L, W, f)
            S = maly.pawilon(L, W, pas="pas_pomarancz" if nr == "34B" else "pas_granat", front_mat="tynk_paw_a"); nazwa = "pawilon_%s" % (nr or i)
        else:
            continue
        przenies(S, dst, nazwa, k, ox, oz); MODELE.append(b["poly"])
        if nazwa.startswith("garaze"):
            beton = b["poly"].centroid.distance(Point(48.0, 46.0)) < 8
            PRZEDPOLA.append((swiat(k, ox, oz, 0, 0), swiat(k, ox, oz, L, 0), kier(k, 0, -1), 25.0,
                              "plac_beton" if beton else "plac_garazy"))   # do jezdni; o22: przy 34–36 beton
            if beton:
                # 30.11 (o134): przy wschodnim końcu tych garaży (od bloku 36) plac jest z kostki na ~10 m, dalej beton (o22)
                e0, e1 = swiat(k, ox, oz, 0, 0), swiat(k, ox, oz, L, 0)
                u0, u1 = (L - 10.0, L + 3.0) if e1[0] > e0[0] else (-3.0, 10.0)
                teren.PLAC_KOSTKA.append(Polygon([tuple(swiat(k, ox, oz, x_, z_)) for x_, z_ in ((u0, .2), (u1, .2), (u1, -25), (u0, -25))]))
        else:   # bar i pawilony: kostka dookoła (IMG_1631–1634)
            for (a0, a1, nn) in (((0, 0), (L, 0), (0, -1)), ((L, 0), (L, W), (1, 0)), ((0, W), (0, 0), (-1, 0)), ((L, W), (0, W), (0, 1))):
                PRZEDPOLA.append((swiat(k, ox, oz, *a0), swiat(k, ox, oz, *a1), kier(k, *nn), 6.0 if nn == (0, -1) else 3.0, "kostka"))
        opis[nazwa] = {"L": round(L, 2), "W": round(W, 2), "kat": round(k, 2), "trojkatow": trojkaty(S)}
    return opis


if __name__ == "__main__":
    out = Path(sys.argv[1] if len(sys.argv) > 1 else "."); out.mkdir(parents=True, exist_ok=True)
    D = Siatka(); d = wczytaj(); WCZYTANE.update(d); wjazd1_cel = wjazd1(d)
    opis = {"wiezowce": wiezowce(D), "bloki": bloki(d, D), "male": male(d, D)}
    pas_pld_wyposazenie(d)
    for b in d["budynki"]:
        if b.get("nr") in WIEZOWCE and (b.get("ulica") or "").startswith("Marii"): MODELE.append(b["poly"])
    # 8.12 (właściciel: tor żużlowy przy Sportowej, stadion.py): stadion przed pozostałymi budynkami — trybuny i park
    # maszyn z obrysów OSM nie idą do ogólnego wzoru; ścieżki i schody z mapy w obrysie stadionu zastępuje stadion
    import stadion
    wyn_ = stadion.zbuduj(d)
    if wyn_:
        S_, opis["stadion"], obr_, wyl_, plac_ = wyn_
        # 9.12: taśmy maszyny startowej (podnosi je gra) i klosze świateł toru (zapala je gra) jako osobne grupy
        przenies(S_, D, "stadion", 0.0, 0.0, 0.0, osobno=("stadion_tasma", "stadion_sygnaly")); MODELE.extend(obr_); teren.WYLACZ.append(wyl_); PRZEDPOLA.extend(stadion.PRZEDPOLA_PM)
        SWIATLA.extend(stadion.SWIATLA_STADIONU)
        ZIELEN_EXTRA.extend(stadion.ZIELEN)                 # 8.12 wieczór: drzewa wokół stadionu (IMG_3943)
        if not plac_.is_empty: teren.KOSTKA_EXTRA.append(plac_)
        d["ulice"] = [u for u in d["ulice"] if len(u["linia"]) < 2 or LineString(u["linia"]).intersection(wyl_).length < .5 * LineString(u["linia"]).length]
        opis["stadion"]["trojkatow"] = trojkaty(S_)
    opis["inne"] = inne(d, D)
    opis["budki"] = budki_market(d, D)
    pkt_osm, _ = wyposazenie.osm()
    T, pola, G = teren.zbuduj(d, MODELE, PRZEDPOLA, boiska_asfalt(d), wyposazenie.zebry(pkt_osm, d["ulice"], teren.SZER), las=las_poly())
    if os.environ.get("DUMP_TEREN"):                          # 9.12: plan nawierzchni do przeglądu dróg (jak rynek.py)
        import pickle; pickle.dump({k_: G[k_] for k_ in ("JEZ", "PARK", "CHOD", "TRAWA", "bud")} | {"ulice": d["ulice"]}, open(os.environ["DUMP_TEREN"], "wb"))
    przenies(T, D, "teren", 0.0, 0.0, 0.0)
    drzewa, latarnie = teren.punkty(d, G)
    if BEZ_DRZEW:
        bez_ = unary_union(BEZ_DRZEW).buffer(1.0); drzewa = [x_ for x_ in drzewa if not bez_.contains(Point(x_[0], x_[1]))]
    import zaulek
    bez_lamp = zaulek.PLAC.union(zaulek.DOJSCIE).buffer(1.0)
    latarnie = [p for p in latarnie if not bez_lamp.covers(Point(*p[:2])) and teren.OKNO.covers(Point(*p[:2]))]
    import sor as _sor2                                  # 30.11: zieleń przy podjeździe SOR wg zdjęć (drzewa stawia gra z punktów)
    drzewa += [[x_, z_, r_] for (x_, z_, r_) in _sor2.ZIELEN]
    drzewa += [[round(float(x_), 2), round(float(z_), 2), r_] for (x_, z_, r_) in ZIELEN_EXTRA]      # 30.11: zieleń przy nr 24 (o150, o151)
    # 25.11 (właściciel 15:16: „chodniki zarośnięte”): trawa 3D 30 cm od krawędzi chodników, jezdni i obrzeży — kępy nie wchodzą na kostkę
    opis["teren"] = pola; opis["drzew"] = len(drzewa); opis["latarni"] = len(latarnie)
    opis["zakonczenia"] = [list(z_) for z_ in teren.ZAKONCZENIA]          # 9.12: zawrotki na granicy osiedla
    # 30.11 (IMG_2148 z 10.2025): wiata przystanku przed marketem stoi na kostce na wschód od kiosku-baru, za asfaltowym
    # pasem, tyłem do parkingu — nie przy krawężniku przed burgerami (tam na IMG_2192 jej nie ma)
    B0_, ts_, ns_ = rzad_budek(d)
    wyposazenie.WIATA_PRZESUN.append(((-212.4, 45.0), tuple((B0_ + ts_ * -1.6 + ns_ * 4.3)[[0, 2]]), tuple(ns_[[0, 2]])))
    Wy, opis["wyposazenie"] = wyposazenie.zbuduj(d, G, teren.SZER, teren.OKNO, drzewa, latarnie)
    # 25.11 (15:43: wiata „zarośnięta trawą”): kępy trawy 3D nie rosną na płycie pod wiatą
    zapisz_maske_trawy(G["TRAWA"].buffer(-.3).difference(wyposazenie.plyty_wiat()), drzewa, out / "osiedle_trawa_maska.bin")
    przenies(Wy, D, "wyposazenie", 0.0, 0.0, 0.0)
    # 9.12: motory żużlowe w boksach parku maszyn (stadion.ZUZEL_MOTORY) — na końcu pliku (parsery C# czytają listy po kluczu)
    import stadion as _st
    (out / "osiedle_punkty.json").write_text(json.dumps({"drzewa": drzewa, "latarnie": latarnie, "modele": MODELE_WL, "swiatla": SWIATLA,
                                                         "zuzel_motory": list(_st.ZUZEL_MOTORY), "zuzel_tor": list(_st.ZUZEL_TOR),
                                                         "zuzel_kaski": list(_st.ZUZEL_KASKI),
                                                         "glosniki": list(_st.GLOSNIKI)}, ensure_ascii=False), encoding="utf-8")   # 10.12: kolumny na masztach toru
    (out / "osiedle_akcje.json").write_text(json.dumps({"akcje": AKCJE}, ensure_ascii=False, indent=1), encoding="utf-8")
    from kit import scal_wg_materialu, scal_wg_budynku
    zapisz_glb(scal_wg_materialu(D), out / "osiedle.glb")
    import paleta
    G = scal_wg_budynku(D)
    uzyte = sorted({m for _, m in G.dane()})
    brak = [m for m in uzyte if m not in paleta.P and m not in ("okno", "okno_klatka")]
    if brak: raise SystemExit("materiały bez palety: " + ", ".join(brak))
    zapisz_bin(G, {m: paleta.P.get(m, {"okno": True}) for m in uzyte}, out / "osiedle.bin",
               {"punkt_zerowy_gry": [-145.9, 508.8], "K": K, "jednostka": "metr"}, "osiedle Skłodowskiej-Curie, Bydgoszcz (OSM ODbL)")
    opis["trojkatow"] = trojkaty(D)
    (out / "osiedle_opis.json").write_text(json.dumps(opis, ensure_ascii=False, indent=1), encoding="utf-8")
    print(json.dumps(opis, ensure_ascii=False))
