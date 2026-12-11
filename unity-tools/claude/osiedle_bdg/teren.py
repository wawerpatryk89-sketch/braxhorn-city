"""MIASTO R1 — osiedle bydgoskie: teren z mapy OpenStreetMap (ODbL) — jezdnie, parkingi, chodniki, krawężniki,
oznakowanie głównej ulicy, trawniki, boiska; punkty drzew i latarni do wstawienia modelami w grze.

Szerokości jezdni ze zdjęć właściciela: Skłodowskiej-Curie 2 pasy po 3,5 m (IMG_1609, IMG_1598), uliczki osiedlowe
4,5–5 m (IMG_1427, IMG_1630), chodniki 2 m z kostki (IMG_1427), krawężnik 15 cm. Poziomy: jezdnia i parking 0,
chodnik +0,12, trawnik +0,08. Linie i przejścia są WYCIĘTE z asfaltu (nic nie leży na asfalcie — zasada migotania).
Drzewa i latarnie: szpalery i rzędy z OSM (tree_row) + rozmieszczenie wzdłuż głównej ulicy i uliczek jak na zdjęciach
(co ~8 m drzewa, co ~30 m latarnie) — położenie pojedynczych drzew jest przybliżone (lista braków).
"""
import math
import sys
from pathlib import Path

import numpy as np
import shapely
from shapely.geometry import Polygon, MultiPolygon, LineString, Point, box
from shapely.ops import unary_union

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import Siatka, UP  # noqa: E402

SCIEZKI_ASFALT = {"w165842380": (-290.0, -125.0, 2.15)}     # OSM → (x od, x do, pół szerokości): asfaltowa ścieżka przy markecie
BEZ_LINII = []        # wielokąty bez linii miejsc postojowych (budki na skraju parkingu) — wypełnia osiedle.py
ASF_EXTRA = []        # asfaltowe chodniki i dojścia wg zdjęć (np. przed blokiem 38, o19) — wypełnia osiedle.py
TRAWA_EXTRA = []      # pasy trawy przy ścianie zamiast opaski z kostki (blok 38, o19) — wypełnia osiedle.py
WYLACZ = []           # 8.12: obrysy z własną nawierzchnią (stadion.py) — bez jezdni, chodników i boisk osiedla
KOSTKA_EXTRA = []     # 30.11 (o133–o138, o141): ścieżki i dojścia z kostki przed klatkami bloków 32–40 wg zdjęć — wypełnia osiedle.py
PLAC_KOSTKA = []      # 30.11 (o134): część placu przed garażami z kostki zamiast betonu — wypełnia osiedle.py
SZESC_EXTRA = []      # 30.11 (o133): płyty sześciokątne (trylinka) na początku ścieżki przy szczycie bloku 34

GLOWNE = ("primary", "secondary", "tertiary")   # Skłodowskiej-Curie w OSM = tertiary, a to główna ulica (właściciel 15:55)
# 9.12 (właściciel 20:12: „jak jedzie auto, to nie szerokość auta, tylko 1,5 auta na pas”; dwa kierunki ≥ 5,4 m): uliczki
# osiedlowe i dojazdy dwukierunkowe 5,4 m (było 4,6 / 5,0). Jednokierunkowe zostają przy starej szerokości (≥ 3,5 m na pas).
# Poszerzenie nie wchodzi w budynki: dokładany pas jest odcięty 0,4 m od ścian (SZER_DAWNA = dotychczasowa jezdnia).
SZER = {"primary": 7.4, "secondary": 7.0, "tertiary": 7.0, "tertiary_link": 5.0, "residential": 5.5, "service": 5.4,
        "unclassified": 5.4}
SZER_DAWNA = {"service": 4.6, "unclassified": 5.0}
ZAKONCZENIA = []          # 9.12: raport zawrotek na granicy osiedla (drogi_korytarz.zakoncz)
SZER_MIN_DWA = 5.4
SZER_PIESZE = {"footway": 2.0, "path": 1.6, "pedestrian": 3.0, "steps": 2.0, "cycleway": 2.0}
# wycinek osiedla w metrach: z główną ulicą do ronda i szpitalem (23.11, 16:23). 19:55 (podłączenie do miasta): na południe
# do z −254 m (= z 180 j. gry, północna granica miasta) — pas lasu między miastem a osiedlem z wjazdami; na wschodzie do
# x 228 m (= x 150 j., brzeg morza BraxMiastoGranice.BrzegPolnoc); korytarz wjazdu 1 do z −268 m (= 162 j., działka po starym
# supermarkecie, x −152…−100 j.).
WJAZD1_X = (-126.0 + 145.9) / 1.294                  # oś alei miasta x −126 j. (BraxRegionMiastoB.AX)
ALEJA_PN_KONIEC_Z = (151.0 - 508.8) / 1.294         # 30.11: Aleja Północna miasta kończy się na z 151 j. (BraxMiastoGranice.AlejaPnKoniecZ) — przy Zamenhofa
# 30.11 (właściciel, o153): zachodnia granica z x −320 na −430 m — do ul. Kurpińskiego razem z nią (rząd Skłodowskiej 10–24,
# Golden Dragon pod 18, Jurasza 1–9, Kurpińskiego 1–5A); zakończenie za Kurpińskiego — do zaplanowania z właścicielem
# 30.11 21:01–23:28 (właściciel: Pestalozziego i ulica do Wyszyńskiego 1:1 ze zdjęć, „to będzie ostatnie 1:1”, zakończenie
# „z rękami i nogami”, dwie drogi z R1): pas na południe od z −254 m — na zachód od x −89,7 m (= −262 j., nowe dzielnice miasta
# od z 156 j.) do z −272 m, dalej do z −294 m (= 128,4 j.; miasto grywalne od z 126 j. — pętla/działka po sklepie)
POLUDNIE_X0, POLUDNIE_XC, POLUDNIE_X1 = -205.0, (-262 + 145.9) / 1.294, 135.0
POLUDNIE_ZW, POLUDNIE_ZE = (156 - 508.8) / 1.294, (126 - 508.8) / 1.294
POLUDNIE = Polygon([(POLUDNIE_X0, -254), (POLUDNIE_X1, -254), (POLUDNIE_X1, POLUDNIE_ZE), (POLUDNIE_XC, POLUDNIE_ZE), (POLUDNIE_XC, POLUDNIE_ZW),
                    (POLUDNIE_X0, POLUDNIE_ZW)])
# działka po starym sklepie (x −152…−100 j.) do z 151 j. to Aleja Północna miasta (BraxMiastoGranice.AlejaPnKoniecZ)
ALEJA_MIASTA = box((-152 + 145.9) / 1.294, -400, (-100 + 145.9) / 1.294, (151.0 - 508.8) / 1.294)
POLUDNIE = POLUDNIE.difference(ALEJA_MIASTA)
# 8.12 (właściciel 7.12 18:18: „tam musisz zrobić tor żużlowy… park maszyn ma być, wszystko”; 8.12 03:02: „zabierz się za ten
# stadion żużlowy”): pas STADIONU na zachód od Kurpińskiego — Stadion Polonii przy Sportowej (OSM w181838623) z otoczeniem do
# Sportowej (x −768 m) i od Skłodowskiej (z −64 m); na północ od z 300 m (szew ze Starym Rynkiem) tylko na zachód od okna Rynku
# (x −561,13 m = granica X0 −872 j. sprzed 8.12) — północny łuk trybun sięga z 315 m
STADION_X0, STADION_Z0, STADION_Z1, RYNEK_X0 = -768.0, -64.0, 318.0, (-872 + 145.9) / 1.294
STADION = unary_union([box(STADION_X0, STADION_Z0, -430, 300), box(STADION_X0, 300, RYNEK_X0, STADION_Z1)])
OKNO_DANYCH = unary_union([box(-430, -254, 228, 300), box((-152 + 145.9) / 1.294, -268, (-100 + 145.9) / 1.294, -250), POLUDNIE, STADION]).difference(ALEJA_MIASTA)
# Zaplecze Łużyckiej i Kurpińskiego. Granica między całymi działkami, poza
# garażami i budynkami ze zdjęć. W Unity odpowiada jej Wyciecia w BraxMiastoGranice.
SKROT = box(-430, -254, -261, -128)
OKNO = OKNO_DANYCH.difference(SKROT)
Y_JEZDNIA, Y_CHODNIK, Y_TRAWA = 0.0, 0.12, 0.08


def polys(g):
    if g.is_empty: return []
    if isinstance(g, Polygon): return [g]
    if isinstance(g, MultiPolygon): return list(g.geoms)
    return [p for p in getattr(g, "geoms", []) if isinstance(p, Polygon)]


def plaski(S, grupa, mat, geom, y, kier=1):
    """Poziome trójkąty (ograniczona triangulacja Delaunaya), UV w metrach (x, z)."""
    for p in polys(geom):
        if p.area < .05: continue
        tri = shapely.constrained_delaunay_triangles(p)
        for t in tri.geoms:
            c = list(t.exterior.coords)[:3]
            a, b, d = (np.array([x, y, z]) for x, z in c)
            if np.cross(b - a, d - a)[1] < 0: b, d = d, b
            c = S._c(grupa, mat); base = len(c["v"])
            for p3 in (a, b, d):
                c["v"].append(tuple(p3)); c["n"].append((0., 1., 0.)); c["t"].append((1., 0., 0., -1.))
                c["uv"].append((p3[0], p3[2])); c["uv1"].append((0., 0.))
            c["i"] += [base, base + 1, base + 2]


def boki(S, grupa, mat, geom, y_gora, y_dol):
    """Pionowe ścianki po obwodzie (krawężnik, obrzeże), skierowane na zewnątrz wielokąta."""
    for p in polys(geom):
        for nr, ring in enumerate([p.exterior] + list(p.interiors)):
            pts = list(ring.coords)
            ccw = ring.is_ccw
            for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
                a = np.array([x0, y_dol, z0]); b = np.array([x1, y_dol, z1])
                e = b - a; L = np.linalg.norm(e)
                if L < 1e-3: continue
                n = np.array([e[2], 0, -e[0]]) / L          # prawa normalna kierunku krawędzi (x,z)
                if (nr == 0 and not ccw) or (nr > 0 and ccw): n = -n
                S.quad(grupa, mat, a, b, b + UP * (y_gora - y_dol), a + UP * (y_gora - y_dol), kier=n)


def linie_glownej(d, jezdnie_glowne):
    """Podwójna ciągła na osi Skłodowskiej-Curie (IMG_1598, IMG_1609) i przejścia „zebra” przy skrzyżowaniach."""
    znaki = []
    for u in d["ulice"]:
        if u["klasa"] not in GLOWNE or len(u["linia"]) < 2 or u.get("jednokier") == "yes": continue
        L = LineString(u["linia"]).intersection(OKNO)
        if L.is_empty: continue
        # odcinek 3-pasowy przy markecie (o74): dwie ciągłe linie po bokach środkowego pasa; poza nim podwójna ciągła na osi
        for off in ((-1.75, 1.75) if (u.get("szer") or 0) >= 10 else (-.12, .12)):
            try: znaki.append(L.parallel_offset(off, "left").buffer(.06, cap_style=2))
            except Exception: pass
    linie = unary_union(znaki).intersection(jezdnie_glowne) if znaki else Polygon()
    return linie


def przedpole(A, B, n, maks, jezdnie):
    """Kostka od ściany do jezdni: głębokość = mediana odległości do jezdni wzdłuż normalnej (z 7 promieni), najwyżej maks."""
    A, B, n = np.asarray(A, float), np.asarray(B, float), np.asarray(n, float)
    gl = []
    for t in np.linspace(.05, .95, 7):
        p = A + (B - A) * t
        ray = LineString([tuple(p), tuple(p + n * maks)])
        x = ray.intersection(jezdnie)
        gl.append(maks if x.is_empty else max(1.2, shapely.geometry.Point(*p).distance(x) + .3))
    d = float(np.median(gl))
    return Polygon([tuple(A - (B - A) * .02), tuple(B + (B - A) * .02), tuple(B + n * d), tuple(A + n * d)])


def boisko(S, p):
    """Małe boisko na asfalcie: prostokąt w obrysie, linie (wycięte z asfaltu), bramki 3 x 2 m z rur ocynkowanych."""
    r = p.buffer(-1.0).minimum_rotated_rectangle
    pts = list(r.exterior.coords)[:4]
    e1 = np.subtract(pts[1], pts[0]); e2 = np.subtract(pts[2], pts[1])
    if np.linalg.norm(e1) < np.linalg.norm(e2): pts = pts[1:] + pts[:1]; e1, e2 = e2, e1
    L, W = float(np.linalg.norm(e1)), float(np.linalg.norm(e2)); a = e1 / L; b = e2 / W; o = np.array(pts[0])
    Q = lambda u, v: tuple(o + a * u + b * v)
    pole = Polygon([Q(0, 0), Q(L, 0), Q(L, W), Q(0, W)])
    lw = .08; m = .5
    linie = [Polygon([Q(m, m), Q(L - m, m), Q(L - m, W - m), Q(m, W - m)]).exterior.buffer(lw / 2, cap_style=2, join_style=2),
             LineString([Q(L / 2, m), Q(L / 2, W - m)]).buffer(lw / 2, cap_style=2),
             shapely.geometry.Point(*Q(L / 2, W / 2)).buffer(min(3.0, W / 5)).exterior.buffer(lw / 2)]
    pk = min(6.0, L / 6)
    for x0, x1 in ((m, m + pk), (L - m, L - m - pk)):
        y0, y1 = W / 2 - min(5.0, W / 3), W / 2 + min(5.0, W / 3)
        linie.append(LineString([Q(x0, y0), Q(x1, y0), Q(x1, y1), Q(x0, y1)]).buffer(lw / 2, cap_style=2, join_style=2))
    LIN = unary_union(linie).intersection(pole)
    bramki = []
    for x, kier_ in ((m, 1), (L - m, -1)):
        bramki.append((np.array(Q(x, W / 2 - 1.5)), np.array(Q(x, W / 2 + 1.5)), a * -kier_))
    return pole, LIN, bramki


def bramka(S, A, B, wstecz, y0):
    """Bramka 3 x 2 m: słupki i poprzeczka (rura 8 cm), tylne łuki/rozpory 1 m w głąb."""
    A3 = np.array([A[0], y0, A[1]]); B3 = np.array([B[0], y0, B[1]]); w = np.array([wstecz[0], 0, wstecz[1]]); h = UP * 2.0
    for p0, p1 in ((A3, A3 + h), (B3, B3 + h), (A3 + h, B3 + h), (A3, A3 + w), (B3, B3 + w), (A3 + w, B3 + w),
                   (A3 + h, A3 + w + UP * .4), (B3 + h, B3 + w + UP * .4), (A3 + w, A3 + w + UP * .4), (B3 + w, B3 + w + UP * .4)):
        S.rura("boisko", "stal_ocynk", p0, p1, .04 if np.linalg.norm(p1 - p0) > 1.2 else .03, seg=8)


LUK_R = 6.0                     # 9.12: promień łuku krawężnika na skrzyżowaniach uliczek (m)


def zaokraglij(J, r=LUK_R, maks=24.0):
    """Łuki na narożach skrzyżowań: domknięcie morfologiczne o promieniu r; dokładane tylko małe kliny w narożach (do maks
    m²), nie płaty między równoległymi uliczkami."""
    if J.is_empty: return J
    D = J.buffer(r, 16, join_style=1).buffer(-r, 16, join_style=1).difference(J)
    kliny = [q for q in getattr(D, "geoms", [D]) if q.geom_type == "Polygon" and q.area <= maks]
    return unary_union([J] + kliny) if kliny else J


def zbuduj(d, budynki_poly, przedpola=(), boiska_asf=(), zebry=(), las=None):
    S = Siatka()
    jezdnie, glowne, piesze, parkingi, boiska, place, rowery = [], [], [], [], [], [], []
    import zaulek
    piesze.extend([zaulek.PLAC, zaulek.DOJSCIE])
    asf_piesze = list(ASF_EXTRA)
    parkingi_kostka = []
    parkingi_asfalt = []
    SCIANY = unary_union([b_["poly"] for b_ in d["budynki"] if "poly" in b_] + list(budynki_poly)).buffer(.4)
    for u in d["ulice"]:
        if len(u["linia"]) < 2: continue
        ln = LineString(u["linia"])
        if u["klasa"] in SZER:
            w = (u.get("szer") or SZER[u["klasa"]])
            jedno = u.get("jednokier") in ("yes", "-1")
            if jedno and (u.get("pasy") or "").isdigit(): w = int(u["pasy"]) * 3.4
            w0 = SZER_DAWNA.get(u["klasa"]) if not u.get("szer") else None
            if jedno and w0: w = w0                                       # jednokierunkowa: jeden pas wystarcza
            g = ln.buffer(w / 2, cap_style=2, join_style=1)
            if w0 and w > w0:                                             # poszerzenie tylko poza ścianami
                g0 = ln.buffer(w0 / 2, cap_style=2, join_style=1)
                g = unary_union([g0, g.difference(SCIANY)]).buffer(0)
            jezdnie.append(g)
            if u["klasa"] in GLOWNE: glowne.append(g)
        elif u["klasa"] == "cycleway":
            rowery.append(ln.buffer(1.0, cap_style=1, join_style=1))
        elif u.get("osm") in SCIEZKI_ASFALT:
            # 30.11 (o76, IMG_2192/2193): po południowej stronie Skłodowskiej przy markecie zaraz za pasem kostki przy
            # krawężniku biegnie asfaltowa ścieżka (~4 m), dopiero za nią pas trawy z młodymi drzewami
            x0_, x1_, r_ = SCIEZKI_ASFALT[u["osm"]]
            asf_piesze.append(ln.buffer(r_, cap_style=1, join_style=1).intersection(box(x0_, -9999, x1_, 9999)))
            piesze.append(ln.buffer(SZER_PIESZE[u["klasa"]] / 2, cap_style=1, join_style=1).difference(box(x0_, -9999, x1_, 9999)))
        elif u["klasa"] in SZER_PIESZE:
            piesze.append(ln.buffer(SZER_PIESZE[u["klasa"]] / 2, cap_style=1, join_style=1))
    for t in d["tereny"]:
        if len(t["linia"]) < 3: continue
        try: p = Polygon(t["linia"]).buffer(0)
        except Exception: continue
        if t["rodzaj"] == "parking":
            parkingi.append(p)
            # 25.11 18:46–18:49 (właściciel: „nie widzę poprawnego parkingu nigdzie”; satelita IMG_2164/2165, Street View
            # IMG_2128): parkingi przy blokach to szara kostka jak alejki, bez malowanych linii; asfalt z liniami tylko tam,
            # gdzie OSM mówi asphalt, i przed marketem (IMG_2141–2144: ciemny asfalt). Tył marketu: kostka (IMG_2138).
            przed_marketem = t.get("osm") == "w128459442"
            if t.get("bez_linii"): BEZ_LINII.append(p.buffer(.5))
            if t.get("nawierzchnia") != "asphalt" and not przed_marketem: parkingi_kostka.append(p)
            else: parkingi_asfalt.append(p)
            # 25.11 (właściciel 15:18/15:22: „kort tenisowy?”, „parkingi z dupy wzięte, czerwone”): bez czerwonych zatok
        elif t["rodzaj"] == "pitch": boiska.append(p)
        elif t["rodzaj"] == "playground": place.append(p)
    bud = unary_union(budynki_poly)
    # 9.12 (właściciel 20:33: „drogi zaokrąglone, a nie kanciate”): łuki krawężnika na narożach skrzyżowań (promień
    # LUK_R, tylko małe kliny w narożach — jak Stary Rynek, drogi_korytarz.zaokraglij); klin nigdy nie wchodzi w ścianę
    J_ = unary_union(jezdnie)
    kliny_ = zaokraglij(J_).difference(J_).difference(SCIANY)
    JEZ = unary_union([J_, kliny_]).difference(bud).intersection(OKNO)
    # 9.12 (właściciel 20:12: „nie może być, że droga idzie prosto i płot”): końce dróg na granicy osiedla (płot, las przy
    # mieście, brzeg morza, granica pasu stadionu) — zawrotki / zdjęte krótkie wyloty jak na Starym Rynku (drogi_korytarz.zakoncz).
    # Bez zmian: szew ze Starym Rynkiem (łączniki robi rynek.py), wjazdy 1 i 2 z miasta, Zamenhofa przy Alei Północnej, zawrotka
    # Wyszyńskiego.
    sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "rynek_bdg"))
    import drogi_korytarz as DK_
    POMIN_KONCE = unary_union([box(-562.0, 298.5, 100.0, 301.5)] + [Point(x_, z_).buffer(r_) for x_, z_, r_ in
                               ((11.0, -277.0, 10.0), (-119.0, -273.0, 10.0), (31.0, -277.0, 10.0), (159.0, -254.0, 30.0))])
    JEZ, zaw_, rap_, _ = DK_.zakoncz(JEZ, OKNO, d["ulice"], -1e9, [], SCIANY, None, glowne=True, pomin=POMIN_KONCE)
    import szew_drog
    JEZ = JEZ.union(szew_drog.pas(osiedle=True).intersection(OKNO).difference(bud))
    ZAKONCZENIA[:] = rap_
    # Uprość wspólną oś obrysu przed wyznaczeniem parkingów i krawężników.
    # Współdzielone brzegi pasują, także na łukach. Maksymalne odchylenie 3 cm.
    JEZ = JEZ.simplify(.03).intersection(OKNO).difference(bud)
    GLOW = unary_union(glowne).intersection(JEZ)
    PARK0 = unary_union(parkingi).intersection(OKNO).difference(bud)
    # Droga i jej wjazd mają jeden asfalt. Stanowiska zaczynają się poza pasem manewrowym.
    JEZ, PARK, wjazdy = DK_.dojazdy_parkingow(JEZ, PARK0, OKNO, bud.union(las) if las is not None else bud)
    # Po ostatnim czynnym zjeździe Łużycka skręca na plac do zawracania.
    # Kurpińskiego kończy się pętlą o szerokości 7,5 m wokół wyspy.
    WYSPY = Polygon()
    for u in d["ulice"]:
        if "promien_zawrotki" not in u: continue
        x, z = u["linia"][-1]
        glowa = Point(x, z).buffer(u["promien_zawrotki"], 24)
        JEZ = JEZ.union(glowa.intersection(OKNO).difference(bud))
        if u.get("wyspa"):
            WYSPY = WYSPY.union(Point(x, z).buffer(u["wyspa"], 24))
        ZAKONCZENIA.append((u["osm"], u["nazwa"], "zawrotka", x, z))
    PARK = PARK.difference(JEZ)
    JEZ = JEZ.difference(WYSPY)
    POZIOM0 = unary_union([JEZ, PARK])
    # chodnik: ścieżki z mapy + opaska 1,2 m wokół budynków (kostka pod ścianami jak na zdjęciach) + 2 m wzdłuż głównej
    opaska = bud.buffer(1.2, join_style=2).difference(bud)
    wzdluz = GLOW.buffer(2.3, join_style=2).difference(GLOW)
    # chodniki 1,8 m wzdłuż uliczek osiedlowych po obu stronach (IMG_1427, IMG_1630: kostka przy każdej uliczce)
    uliczki = [LineString(u["linia"]).buffer((u.get("szer") or SZER[u["klasa"]]) / 2 + (u.get("chodnik") or 1.8), cap_style=2, join_style=1)
               for u in d["ulice"] if u["klasa"] in ("service", "residential") and len(u["linia"]) >= 2]
    przy_uliczkach = unary_union(uliczki).difference(JEZ) if uliczki else Polygon()
    prz_k = [przedpole(A, B, n, m, POZIOM0) for (A, B, n, m, mat) in przedpola if mat == "kostka"]
    prz_g = [przedpole(A, B, n, m, POZIOM0) for (A, B, n, m, mat) in przedpola if mat == "plac_garazy"]
    PLAC_G = unary_union(prz_g).difference(POZIOM0).difference(bud).intersection(OKNO) if prz_g else Polygon()
    # 30.11 (o22): plac przed garażami 34–36 z jasnego, spękanego betonu, nie z asfaltu
    prz_b = [przedpole(A, B, n, m, POZIOM0) for (A, B, n, m, mat) in przedpola if mat == "plac_beton"]
    PLAC_B = unary_union(prz_b).difference(POZIOM0).difference(bud).difference(PLAC_G).intersection(OKNO) if prz_b else Polygon()
    PLAC_G = unary_union([PLAC_G, PLAC_B])                 # dalej (chodniki, trawa, drzewa) oba place liczą się razem
    CHOD = unary_union(piesze + [opaska, wzdluz, przy_uliczkach] + [Point(*u["linia"][-1]).buffer(u["promien_zawrotki"] + 1.8, 24) for u in d["ulice"] if "promien_zawrotki" in u] + prz_k).difference(POZIOM0).difference(bud).difference(PLAC_G).intersection(OKNO)
    BOI = unary_union(boiska).difference(POZIOM0).difference(CHOD).difference(bud).intersection(OKNO)
    ROW = unary_union(rowery).difference(POZIOM0).difference(bud).intersection(OKNO) if rowery else Polygon()
    CHOD = CHOD.difference(ROW)
    PA = unary_union(asf_piesze).difference(POZIOM0).difference(bud).intersection(OKNO) if asf_piesze else Polygon()
    CHOD = CHOD.difference(PA)
    KE = unary_union(KOSTKA_EXTRA).difference(POZIOM0).difference(bud).difference(PA).intersection(OKNO) if KOSTKA_EXTRA else Polygon()
    SZ = unary_union(SZESC_EXTRA).difference(POZIOM0).difference(bud).intersection(OKNO) if SZESC_EXTRA else Polygon()
    if not KE.is_empty: CHOD = unary_union([CHOD, KE.difference(PLAC_G)])
    if TRAWA_EXTRA: CHOD = CHOD.difference(unary_union(TRAWA_EXTRA).difference(PA).difference(KE))
    if not SZ.is_empty: CHOD = CHOD.difference(SZ)
    if las is not None:                                    # za Wyszyńskiego las: bez ulic, chodników i placów
        JEZ = JEZ.difference(las); PARK = PARK.difference(las); POZIOM0 = POZIOM0.difference(las)
        CHOD = CHOD.difference(las); BOI = BOI.difference(las); ROW = ROW.difference(las)
    if WYLACZ:                                             # 8.12: obrysy z własną nawierzchnią (stadion żużlowy, miniżużel)
        W_ = unary_union(WYLACZ)
        JEZ = JEZ.difference(W_); PARK = PARK.difference(W_); POZIOM0 = POZIOM0.difference(W_); PA = PA.difference(W_)
        CHOD = CHOD.difference(W_); BOI = BOI.difference(W_); ROW = ROW.difference(W_); GLOW = GLOW.difference(W_)
    BA = [boisko(S, p) for p in boiska_asf if OKNO.covers(p)]
    BOI_A = unary_union([x[0] for x in BA]).difference(POZIOM0).difference(bud) if BA else Polygon()
    CHOD = CHOD.difference(BOI_A); BOI = BOI.difference(BOI_A)
    place = [p.difference(unary_union(boiska_asf)) for p in place]
    PLAC = unary_union(place).difference(POZIOM0).difference(CHOD).difference(bud).difference(BOI).intersection(OKNO)
    TRAWA = OKNO.difference(unary_union([POZIOM0, CHOD, BOI, PLAC, PLAC_G, BOI_A, ROW, PA, SZ, bud]))
    # krawężnik: pas 0,15 m po stronie chodnika/trawnika wzdłuż krawędzi jezdni i parkingów
    KRAW = POZIOM0.buffer(.15, join_style=2).difference(POZIOM0).difference(bud).intersection(OKNO)
    CHOD = CHOD.difference(KRAW); TRAWA = TRAWA.difference(KRAW)
    # 25.11 (właściciel 15:16: „chodniki zarośnięte, bez krawężników”): obrzeże betonowe 6 cm wzdłuż każdego chodnika przy
    # trawniku, 2 cm nad kostką (na zdjęciach osiedla obrzeża są przy wszystkich alejkach); trawa 3D odsunięta od krawędzi (osiedle.py)
    # Płaskie powierzchnie mają wspólne krawędzie, również przy wlocie parkingu.
    CHOD = CHOD.difference(WYSPY).difference(PA).difference(ROW)
    TRAWA = TRAWA.union(WYSPY.buffer(-.15, join_style=2))
    PA = PA.difference(KRAW).difference(ROW).difference(SZ).difference(PLAC_G)
    ROW = ROW.difference(KRAW).difference(SZ).difference(PLAC_G)
    SZ = SZ.difference(KRAW).difference(PLAC_G)
    BOI = BOI.difference(KRAW).difference(ROW).difference(PA).difference(SZ).difference(PLAC_G)
    PLAC = PLAC.difference(KRAW).difference(ROW).difference(PA).difference(SZ).difference(PLAC_G)
    OBRZ = CHOD.buffer(.06, join_style=2).difference(CHOD).intersection(TRAWA).buffer(0)
    TRAWA = TRAWA.difference(OBRZ)
    LIN = linie_glownej(d, GLOW).intersection(JEZ)
    if zebry: LIN = unary_union([LIN, unary_union(zebry).intersection(JEZ)])   # przejścia z OSM, wycięte z asfaltu
    ASF = JEZ.difference(LIN)
    PARK_K = unary_union(parkingi_kostka).intersection(PARK) if parkingi_kostka else Polygon()
    # białe linie miejsc postojowych (IMG_1760–1761): co 2,5 m prostopadle do dłuższego boku, 5 m w głąb od obu brzegów;
    # wycięte z nawierzchni (żadnych nakładających się płaszczyzn)
    lp = []
    alejki = [LineString(u["linia"]) for u in d["ulice"] if u["klasa"] == "service" and len(u["linia"]) > 1]
    PARK_A = unary_union(parkingi_asfalt).intersection(PARK) if parkingi_asfalt else Polygon()
    for q in getattr(PARK_A, "geoms", [PARK_A]):                        # linie tylko na parkingach asfaltowych
        if q.is_empty or q.area < 25: continue
        moje = [a_.intersection(q.buffer(4)) for a_ in alejki if a_.distance(q) < 1.0]
        moje = [g_ for a_ in moje for g_ in getattr(a_, "geoms", [a_]) if g_.geom_type == "LineString" and g_.length > 4]
        if moje:
            # 30.11 (właściciel 01:28: „parking zjebanie wygląda” — kratki z linii; satelita IMG_2190): rzędy miejsc po obu
            # stronach alejek, ale (1) alejki dzielone na proste odcinki, najpierw krótkie łączniki (prostopadłe do frontu
            # marketu — między nimi podwójne rzędy aut), potem długie; (2) linia nie wchodzi na żadną alejkę i nie krzyżuje
            # się z linią już położoną; (3) głębokość miejsca = połowa odstępu do sąsiedniej równoległej alejki (najwyżej
            # 5 m), wspólna podziałka co 2,5 m — linie dwóch rzędów stykają się w jedną; (4) zostaje tylko linia mieszcząca
            # się w parkingu na co najmniej 3,4 m.
            odc = []
            for al in moje:
                c_ = [np.array(x_) for x_ in al.coords]; pocz = 0
                for i_ in range(1, len(c_)):
                    koniec = i_ == len(c_) - 1
                    if not koniec:
                        d0_ = c_[i_] - c_[i_ - 1]; d1_ = c_[i_ + 1] - c_[i_]
                        zal = abs(float(np.dot(d0_, d1_)) / ((np.linalg.norm(d0_) * np.linalg.norm(d1_)) or 1)) < math.cos(math.radians(25))
                    if koniec or zal:
                        if np.linalg.norm(c_[i_] - c_[pocz]) > 4: odc.append(LineString([tuple(x_) for x_ in c_[pocz:i_ + 1]]))
                        pocz = i_
            odc.sort(key=lambda o_: o_.length)
            ALJ = unary_union([o_.buffer(SZER["service"] / 2 - .2, cap_style=2) for o_ in odc])
            polozone = []
            for al in odc:
                e0_, e1_ = np.array(al.coords[0]), np.array(al.coords[-1]); tt = (e1_ - e0_) / (np.linalg.norm(e1_ - e0_) or 1)
                for strona in (1, -1):
                    nn = np.array([-tt[1], tt[0]]) * strona
                    gl_ = 5.0                                                  # połowa odstępu do równoległej alejki po tej stronie
                    for inny in odc:
                        if inny is al: continue
                        f0_, f1_ = np.array(inny.coords[0]), np.array(inny.coords[-1]); ti = (f1_ - f0_) / (np.linalg.norm(f1_ - f0_) or 1)
                        if abs(float(np.dot(ti, tt))) < .9: continue
                        odl = float(np.dot((f0_ + f1_) / 2 - (e0_ + e1_) / 2, nn))
                        if SZER["service"] + 4 < odl < SZER["service"] + 10.5: gl_ = min(gl_, (odl - SZER["service"]) / 2)
                    k0 = math.ceil((float(np.dot(e0_, tt)) + 1.0) / 2.5); k1 = math.floor((float(np.dot(e1_, tt)) - 1.0) / 2.5)
                    for k_ in range(min(k0, k1), max(k0, k1) + 1):
                        u_ = k_ * 2.5 - float(np.dot(e0_, tt))
                        if not (0 <= u_ <= al.length): continue
                        p0 = np.array(al.interpolate(u_).coords[0]) + nn * (SZER["service"] / 2)
                        ln = LineString([tuple(p0), tuple(p0 + nn * gl_)])
                        if ln.intersects(ALJ): continue
                        w_ = ln.intersection(q)
                        if w_.is_empty or w_.geom_type != "LineString" or w_.length < min(3.4, gl_ - .2): continue
                        if any(w_.distance(x_) < .3 and abs(float(np.dot(np.subtract(x_.coords[-1], x_.coords[0]), nn))) < 1.0 for x_ in polozone): continue
                        if any(w_.crosses(x_) for x_ in polozone): continue
                        polozone.append(w_); lp.append(w_.buffer(.06, cap_style=2))
            continue
        r = list(q.minimum_rotated_rectangle.exterior.coords)[:4]
        e1 = np.subtract(r[1], r[0]); e2 = np.subtract(r[2], r[1])
        if np.linalg.norm(e1) < np.linalg.norm(e2): r = r[1:] + r[:1]; e1, e2 = e2, e1
        Lr, Wr = np.linalg.norm(e1), np.linalg.norm(e2); a_, b_ = e1 / Lr, e2 / Wr; o_ = np.array(r[0])
        for brzeg, kier in ((o_, b_), (o_ + e2, -b_)):
            for u in np.arange(1.0, Lr - .9, 2.5):
                p0 = brzeg + a_ * u; lp.append(LineString([tuple(p0), tuple(p0 + kier * min(5.0, max(0.0, (Wr - 5.4) / 2)))]).buffer(.06, cap_style=2))
            if Wr < 11: break
    LINP = unary_union(lp).intersection(PARK).buffer(0) if lp else Polygon()
    if BEZ_LINII and not LINP.is_empty: LINP = LINP.difference(unary_union(BEZ_LINII)).buffer(0)
    PARK_PELNY = PARK
    PARK = PARK.difference(LINP); PARK_K = PARK_K.difference(LINP)
    plaski(S, "teren", "asfalt", ASF, Y_JEZDNIA)
    plaski(S, "teren", "linia_biala", LIN, Y_JEZDNIA)
    plaski(S, "teren", "linia_biala", LINP, Y_JEZDNIA)
    plaski(S, "teren", "asfalt_parking", PARK.difference(PARK_K), Y_JEZDNIA)
    plaski(S, "teren", "kostka_jezdnia", PARK_K, Y_JEZDNIA)
    plaski(S, "teren", "asfalt_parking", PLAC_G.difference(PLAC_B).difference(KRAW_PRE := POZIOM0.buffer(.15, join_style=2)), Y_JEZDNIA + .01)
    if not PLAC_B.is_empty:
        PK = unary_union(PLAC_KOSTKA).intersection(PLAC_B) if PLAC_KOSTKA else Polygon()
        plaski(S, "teren", "plac_beton", PLAC_B.difference(PK).difference(KRAW_PRE), Y_JEZDNIA + .01)
        if not PK.is_empty: plaski(S, "teren", "kostka_jezdnia", PK.difference(KRAW_PRE), Y_JEZDNIA + .01)
    plaski(S, "teren", "kostka", CHOD, Y_CHODNIK)
    plaski(S, "teren", "asfalt_czerwony", ROW, Y_CHODNIK)
    if not SZ.is_empty:
        plaski(S, "teren", "plyty_szesc", SZ, Y_CHODNIK); boki(S, "teren", "plyty_szesc", SZ, Y_CHODNIK, Y_TRAWA - .02)
    plaski(S, "teren", "asfalt", PA, Y_CHODNIK); boki(S, "teren", "asfalt", PA, Y_CHODNIK, Y_TRAWA - .02)
    plaski(S, "teren", "kraweznik", KRAW, Y_CHODNIK + .01)
    boki(S, "teren", "kraweznik", KRAW, Y_CHODNIK + .01, Y_JEZDNIA - .02)
    boki(S, "teren", "kostka", CHOD, Y_CHODNIK, Y_TRAWA - .02)
    plaski(S, "teren", "kraweznik", OBRZ, Y_CHODNIK + .02)
    boki(S, "teren", "kraweznik", OBRZ, Y_CHODNIK + .02, Y_TRAWA - .02)
    plaski(S, "teren", "boisko", BOI, Y_CHODNIK - .02)
    for (pole, lin, bramki) in BA:
        pl = pole.difference(POZIOM0).difference(bud)
        plaski(S, "teren", "asfalt", pl.difference(lin), Y_TRAWA + .01)
        plaski(S, "teren", "linia_biala", lin.intersection(pl), Y_TRAWA + .01)
        boki(S, "teren", "kraweznik", pl, Y_TRAWA + .01, Y_TRAWA - .03)
        for (A, B, w) in bramki: bramka(S, A, B, w, Y_TRAWA + .01)
    plaski(S, "teren", "plac_zabaw", PLAC, Y_TRAWA + .01)
    plaski(S, "trawa", "trawa", TRAWA, Y_TRAWA)
    pola = {k: round(v.area) for k, v in (("jezdnie", JEZ), ("parkingi", PARK), ("chodniki", CHOD), ("trawa", TRAWA),
                                           ("boiska", BOI), ("place_zabaw", PLAC), ("krawezniki", KRAW))}
    pola["nowe_wjazdy_parkingowe"] = len(wjazdy)
    pola["wyspa_zawrotki_m2"] = round(WYSPY.area, 1)
    pola["boiska_asfalt"] = round(BOI_A.area) if BA else 0
    return S, pola, {"LAS": las, "JEZ": JEZ, "GLOW": GLOW, "PARK": PARK_PELNY, "CHOD": CHOD, "TRAWA": TRAWA, "bud": bud,
                     "BEZ_DRZEW": unary_union([JEZ, PARK, CHOD, BOI, PLAC, PLAC_G, BOI_A, SZ, bud.buffer(3)])}


def punkty(d, G, seed=5):
    """Drzewa i latarnie: wzdłuż głównej ulicy po obu stronach (pas zieleni, co 8 m drzewa, co 32 m latarnie — IMG_1598,
    IMG_1602), wzdłuż uliczek osiedlowych latarnie co 28 m, szpalery z OSM; drzewa w trawnikach tam, gdzie są na zdjęciach
    (gęsto przy blokach) — rozmieszczenie przybliżone, min. 4 m od ścian i 2,5 m od jezdni."""
    import random
    R = random.Random(seed)
    drzewa, latarnie = [], []
    trawa = G["TRAWA"]; bud = G["bud"]; jez = unary_union([G["JEZ"], G["PARK"]])
    for u in d["ulice"]:
        if len(u["linia"]) < 2: continue
        ln = LineString(u["linia"]).intersection(OKNO)
        if ln.is_empty or ln.geom_type != "LineString": continue
        if u["klasa"] in GLOWNE:
            for strona in ("left", "right"):
                try: lo = ln.parallel_offset((u.get("szer") or SZER[u["klasa"]]) / 2 + 3.2, strona)
                except Exception: continue
                if lo.geom_type != "LineString": continue
                s = 4.0
                while s < lo.length:
                    p = lo.interpolate(s)
                    if trawa.buffer(-.9).contains(p): drzewa.append((p.x, p.y, "mlode"))
                    s += 8.0
                s = 10.0
                while s < lo.length:
                    p = lo.interpolate(s)
                    if not bud.buffer(1).contains(p) and not jez.contains(p): latarnie.append((p.x, p.y, "ulica"))
                    s += 32.0
        elif u["klasa"] in ("service", "residential"):
            try: lo = ln.parallel_offset((u.get("szer") or SZER.get(u["klasa"], 4.6)) / 2 + .8, "left")
            except Exception: continue
            if lo.geom_type != "LineString": continue
            s = 6.0
            while s < lo.length:
                p = lo.interpolate(s)
                if not bud.buffer(.8).contains(p) and not jez.contains(p): latarnie.append((p.x, p.y, "osiedle"))
                s += 28.0
    for t in d["tereny"]:
        if t["rodzaj"] == "tree_row" and len(t["linia"]) >= 2:
            ln = LineString(t["linia"]); s = 2.0
            while s < ln.length:
                p = ln.interpolate(s)
                if trawa.contains(p): drzewa.append((p.x, p.y, "duze"))
                s += 7.0
    # drzewa w trawnikach: siatka z rozrzutem, gęstość ~1 na 180 m² w pasie 6–25 m od bloków (jak na zdjęciach)
    # gęsto jak na zdjęciach z lotu ptaka (IMG_1664–1668): pas 4,5–35 m od bloków, siatka 9 m, odstęp min. 6 m
    wszystkie = unary_union([b["poly"] for b in d["budynki"] if "poly" in b] + [bud])   # też budynki jeszcze nie postawione
    pas = wszystkie.buffer(30).difference(wszystkie.buffer(4.5)).intersection(trawa.buffer(-3.0))   # pień ≥3 m od kostki (18:28)
    minx, minz, maxx, maxz = pas.bounds; krok = 9.0
    x = minx
    while x < maxx:
        z = minz
        while z < maxz:
            px, pz = x + R.uniform(-4, 4), z + R.uniform(-4, 4)
            p = shapely.geometry.Point(px, pz)
            if pas.contains(p) and all((px - a) ** 2 + (pz - b) ** 2 > 36 for a, b, _ in drzewa):
                drzewa.append((px, pz, R.choice(["duze", "duze", "srednie", "iglaste"])))
            z += krok
        x += krok
    if G.get("LAS") is not None:                         # las za Wyszyńskiego: co ~7 m, sosny i liściaste
        L = G["LAS"].intersection(OKNO).buffer(-3)
        minx, minz, maxx, maxz = L.bounds; x = minx
        while x < maxx:
            z = minz
            while z < maxz:
                px, pz = x + R.uniform(-2.5, 2.5), z + R.uniform(-2.5, 2.5)
                if L.contains(shapely.geometry.Point(px, pz)): drzewa.append((px, pz, "iglaste" if R.random() < .4 else "duze"))
                z += 7.5
            x += 7.5
    bez = G.get("BEZ_DRZEW")
    if bez is not None:
        drzewa = [p for p in drzewa if not bez.buffer(1.2).contains(shapely.geometry.Point(p[0], p[1]))]
    return [(round(a, 2), round(b, 2), c) for a, b, c in drzewa], [(round(a, 2), round(b, 2), c) for a, b, c in latarnie]
