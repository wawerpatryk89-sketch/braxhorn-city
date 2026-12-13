#!/usr/bin/env python3
"""MIASTO R1 — STADION ŻUŻLOWY przy ul. Sportowej 2 (Stadion Polonii, OSM w181838623), osiedle_bdg.

Właściciel 7.12 18:18: „Tam musisz zrobić tor żużlowy… Tekstury tak samo, wszystko ma być ładnie. Park maszyn ma być,
wszystko. Mam motory, potem ci dam.”; 18:19: „plan tego toru… zobacz na internecie”; 8.12 03:02: „zabierz się za ten stadion”.

Źródła (dokument projektu MIASTO-R1-TOR-ZUZLOWY-PLAN-07-12):
  * OSM (ODbL): wewnętrzna krawędź toru w1159341967 (orientacja i środek obiektu), boisko w128463324, trybuny
    w128527111 (główna, zachód), w128463611 (łuk północny + prosta wschodnia), w128527110 (łuk południowy),
    miniżużel w1159341968, obrys stadionu w181838623;
  * zdjęcia właściciela (paczka braxhorn-zdjecia-bydgoszcz-07): IMG_3943 z drona (owal z brązowego żużla, murawa z
    bramkami, kryta trybuna główna z zielonymi krzesełkami, biało-czerwona trybuna wschodnia, łuki niebiesko-szare,
    biało-czerwone maszty z koroną lamp, park maszyn przy łuku pd.-wsch., miniżużel na pn.-wsch.), IMG_3941/3942
    (trybuna główna: zielone krzesełka, czerwone klatki wejść, przeszklony pawilon nad rzędami, dach z kratownicy,
    biały krawężnik, banda), IMG_3945 (od parkingu: jasny budynek klubowy z przeszkloną kawiarnią pod kratownicą
    w kolorze morskim, ogrodzenie z niebieskich i żółtych paneli z prętów, plac z szarej kostki);
  * ŻKS Polonia https://www.polonia.bydgoszcz.pl/stadion/ — 348 m na linii pomiaru,
    szerokość na prostych 12 m, w szczycie łuków 14,7 m. FIM STRC 79.3.2.1 — pomiar 1 m od krawężnika.
  * https://bilety.polonia.bydgoszcz.pl/CMS?page=faq — wejście od Sportowej przed główną trybuną.
Zachowano orientację, długość prostych i proporcje półelips. Skala łuków wynika z długości pomiarowej.
Przechył 4–6,5% i przebieg dojść są założeniami modelu, bez pomiaru geodezyjnego.
Układ lokalny: v wzdłuż osi długiej (dodatnio na południe), w w poprzek (dodatnio na wschód); metry osiedla.
Nazwy klubu i sponsorów: bez prawdziwych nazw i bez rysowanych reklam (8.12 03:01 właściciel o banerach marketu:
„kto ci kazał robić samochodziki, kwadraty”) — banda w gładkich panelach w barwach biało-czerwono-granatowych.
"""
import math

import numpy as np
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

import teren
from kit import Siatka, UP, nrm

OSM_STADION, OSM_TOR, OSM_BOISKO, OSM_MINI = "w181838623", "w1159341967", "w128463324", "w1159341968"
OSM_TRYB_GL, OSM_TRYB_PN, OSM_TRYB_PLD = "w128527111", "w128463611", "w128527110"
OSM_PARK = "w129806028"
# 9.12.2026, 00:03 właściciel: „motory mają być… tyle, ile powinno być w żużlu, zapełnione w parku maszyn i numerację im
# porobić z przodu… Żeby się różniły numerami, tak jak to jest w żużlu”. Cztery kolory motorów = cztery drużyny (czwórmecz:
# w biegu po jednym zawodniku z drużyny): po 4 zawodników i rezerwowy, numery 1–16 i 17–20; 20 otwartych boksów = 20 motorów.
# Punkty [x, z, kier_x, kier_z, y, kolor, numer] → osiedle_punkty.json „zuzel_motory” (BraxR1Zuzel.cs składa motor
# właściciela z kołami i tabliczką; kolejność drużyn i numery jak w unity-tools/claude/zuzel/motory.py).
ZUZEL_DRUZYNY = ("czerwony", "niebieski", "zielony", "zolty")
ZUZEL_MOTORY = []
# 8.12, 23:49 właściciel: „tu Ci podsyłam kaski i motory żużlowe” — kask zawodnika leży na stole w jego boksie (kask w kolorze
# drużyny; żółtego kasku nie ma, drużyna żółta ma pomarańczowy; złoty poszedł do Miasta Mistrzów). Punkty [x, z, kier_x,
# kier_z, y blatu, kolor kasku] → osiedle_punkty.json „zuzel_kaski” (BraxR1Zuzel.Kaski: model właściciela w prawdziwej wielkości).
ZUZEL_KASKI = []
KASK_DRUZYNY = {"czerwony": "czerwony", "niebieski": "niebieski", "zielony": "zielony", "zolty": "pomaranczowy"}


def zuzel_numery(k):
    """Numery drużyny k (0–3): czterech zawodników i rezerwowy."""
    return [4 * k + 1, 4 * k + 2, 4 * k + 3, 4 * k + 4, 17 + k]


# 9.12.2026, 23:49 / 00:03 właściciel: „musisz zaprogramować potem taśmę do startu, prawdziwą i cały przebieg… Taśma musi
# być startowa dobrze… Wszystko jak w prawdziwym żużlu”. Start zbudowany wg norm FIM dla torów (Standards for Track Racing
# Circuits 2022, 79.7.1–79.7.5 — sprawdzone w internecie 9.12): linia startu w połowie prostej, w poprzek toru; pola startowe
# liniami 5 cm cofniętymi o 1 m; maszyna startowa = dwa słupki ok. 3 m (jeden na murawie ok. 1 m od krawężnika, osłonięty
# poduszką 60 cm × 2 m, drugi co najmniej 60 cm za bandą), 2 taśmy, dolna ok. 30 cm nad torem, suwaki stają na ok. 2,9 m;
# zielone światło startu co najmniej 10 m przed linią (drugie 10 m za linią dla kierownika startu), 6 czerwonych świateł
# przerwania biegu za bandą, pomarańczowe przy maszynie startowej, wieża świateł wykluczenia w kolorach zawodników.
START_V = -2.0             # proste mają 66 m: linia 2 m przed środkiem prostej, żeby do wejścia w pierwszy łuk było wymagane 35 m (FIM 79.7.2)
TASMA_DOL, TASMA_ODSTEP, TASMA_SZER, TASMA_PODNIESIENIE = .30, .25, .025, 2.30   # po zwolnieniu górna taśma staje ok. 2,85 m nad torem
SLUPEK_START_H, SLUPEK_ZA_BANDA, SLUPEK_OD_KRAW = 3.0, .60, 1.0
ZUZEL_TOR = []              # [cx, cz, ax, az, HS, AE, BW, SZ_PROSTA, SZ_LUK, Y_TOR, START_V, TASMA_PODNIESIENIE] → osiedle_punkty.json „zuzel_tor”
KOLORY_WYKLUCZEN = ("czerwony", "niebieski", "zielony", "zolty")      # jak ZUZEL_DRUZYNY (motory i kaski właściciela)
PRZEDPOLA_PM = []           # plac z betonu przed boksami parku maszyn (osiedle.PRZEDPOLA)                    # budynek za łukiem pd.-wsch. — park maszyn
# kształt toru (dopasowanie do OSM w1159341967, patrz wyżej)
C0 = np.array([-631.857, 199.947]); OS_A = np.array([0.040682, -0.999172]); OS_B = np.array([-OS_A[1], OS_A[0]])
HS, AE, BW = 33.0, 29.93279, 36.65318
SZ_PROSTA, SZ_LUK = 12.0, 14.7            # szerokość toru
NACH_PROSTA, NACH_LUK = .04, .065         # nachylenie poprzeczne
Y_TOR, Y_MURAWA, Y_KRAW = .06, .08, .11
BANDA_H, BANDA_GR = 1.2, .14
KRAW_SZ = .35
RZAD_GL, RZAD_H, RZAD_Y0 = .8, .42, .55  # trybuny: głębokość i wzniesienie rzędu, wysokość pierwszego stopnia

def L2(v, w):
    """Lokalne (v, w) → (x, z) osiedla."""
    return C0 + OS_A * v + OS_B * w


def lok(p):
    q = np.asarray(p, float) - C0
    return float(q @ OS_A), float(q @ OS_B)


def obwod_wewn(n=720):
    """Wewnętrzna krawędź toru: lista (v, w) przeciwnie do ruchu wskazówek zegara w układzie (x, z)."""
    pts = []
    k_l = int(n * .28); k_p = n // 2 - k_l
    for t in np.linspace(-math.pi / 2, math.pi / 2, k_l, endpoint=False):       # łuk południowy (v > 0)
        pts.append((HS + AE * math.cos(t), BW * math.sin(t)))
    for v in np.linspace(HS, -HS, k_p, endpoint=False):                          # prosta wschodnia (w = +BW), na północ
        pts.append((v, BW))
    for t in np.linspace(math.pi / 2, 3 * math.pi / 2, k_l, endpoint=False):     # łuk północny
        pts.append((-HS + AE * math.cos(t), BW * math.sin(t)))
    for v in np.linspace(-HS, HS, k_p, endpoint=False):                          # prosta zachodnia (w = −BW), na południe
        pts.append((v, -BW))
    xz = [tuple(L2(v, w)) for v, w in pts]
    if Polygon(xz).exterior.is_ccw is False: xz = xz[::-1]
    return xz


def _luk(v):
    """0 na prostej, 1 w szczycie łuku (płynnie)."""
    f = min(1.0, max(0.0, (abs(v) - HS) / AE))
    return f * f * (3 - 2 * f)


def tor_pierscienie():
    """Wewnętrzna i zewnętrzna krawędź toru (x, z), szerokość, wysokość zewnętrznej krawędzi."""
    P = obwod_wewn(); n = len(P); A = np.array(P)
    poly = Polygon(P)
    wewn, zewn, yz = [], [], []
    for i in range(n):
        t = A[(i + 1) % n] - A[i - 1]; t = t / np.linalg.norm(t)
        nn = np.array([t[1], -t[0]])
        if poly.contains(Point(*(A[i] + nn * .5))): nn = -nn
        v, _ = lok(A[i]); f = _luk(v)
        sz = SZ_PROSTA + (SZ_LUK - SZ_PROSTA) * f; nach = NACH_PROSTA + (NACH_LUK - NACH_PROSTA) * f
        wewn.append(A[i]); zewn.append(A[i] + nn * sz); yz.append(Y_TOR + sz * nach)
    return np.array(wewn), np.array(zewn), np.array(yz)


def _pas(S, g, m, A, B, yA, yB, uv_m=1.0, mats=None):
    """Pas trójkątów między pierścieniami A i B (zamknięty), wysokości yA, yB (skalary lub tablice)."""
    n = len(A)
    yA = np.full(n, yA) if np.ndim(yA) == 0 else yA; yB = np.full(n, yB) if np.ndim(yB) == 0 else yB
    for i in range(n):
        j = (i + 1) % n
        a = np.array([A[i][0], yA[i], A[i][1]]); b = np.array([A[j][0], yA[j], A[j][1]])
        c = np.array([B[j][0], yB[j], B[j][1]]); d = np.array([B[i][0], yB[i], B[i][1]])
        mm = mats(i) if mats else m
        if mm is None: continue                      # odcinek budowany osobno (pole startowe)
        S.quad(g, mm, a, b, c, d, uv_o=np.zeros(3), t=np.array([1., 0, 0]), kier=UP)


def _sciana(S, g, m, p0, p1, y0a, y1a, y0b, y1b, kier):
    a = np.array([p0[0], y0a, p0[1]]); b = np.array([p1[0], y0b, p1[1]])
    S.quad(g, m, a, b, np.array([p1[0], y1b, p1[1]]), np.array([p0[0], y1a, p0[1]]), kier=np.array([kier[0], 0, kier[1]]))


# ----------------------------------------------------------------------------------------------------------------------
def tor(S, start_v=0.0):
    """Nawierzchnia żużlowa z nachyleniem, biały krawężnik, linia startu; zwraca pierścienie."""
    W, Z, yz = tor_pierscienie(); n = len(W)
    # linia startu: na prostej zachodniej przed trybuną główną (v = start_v); pas 0,12 m bielony
    vs = np.array([lok(p)[0] for p in W]); ws = np.array([lok(p)[1] for p in W])
    start = [i for i in range(n) if ws[i] < 0 and abs(vs[i] - start_v) < .45]
    # pole startowe (od 1,3 m przed linią startu do linii): zamiast zwykłych odcinków nawierzchni siatka z wyciętymi liniami —
    # linie są częścią nawierzchni, nie nakładką (nakładka 12 mm nad torem migotała w podglądzie)
    pole = {i for i in range(n) if ws[i] < 0 and ws[(i + 1) % n] < 0 and abs(vs[i]) < HS - 5 and abs(vs[(i + 1) % n]) < HS - 5
            and max(vs[i], vs[(i + 1) % n]) > START_V - 1.3 and min(vs[i], vs[(i + 1) % n]) < START_V + .06}
    # Wytarta ścieżka i luźniejszy żużel na zewnętrznej. Jeden profil kolizji,
    # wspólne krawędzie i UV wszystkich pasów, bez nakładających się powierzchni.
    a, ya = W, Y_TOR
    falowanie = np.sin(np.arange(n) * (4 * np.pi / n)) * .028
    for f, material in ((.12, "st_zuzel"), (.18, "st_koleina"), (.31, "st_zuzel"),
                        (.34, "st_koleina"), (.77, "st_zuzel"), (1., "st_luzny")):
        r = f + falowanie if f < 1 else np.ones(n)
        b, yb = W + (Z - W) * r[:, None], Y_TOR + (yz - Y_TOR) * r
        _pas(S, "stadion_tor", material, a, b, ya, yb, mats=lambda i: None if i in pole else material)
        a, ya = b, yb
    if pole: pole_startowe(S, min(min(vs[i], vs[(i + 1) % n]) for i in pole), max(max(vs[i], vs[(i + 1) % n]) for i in pole))
    # krawężnik (IMG_3942: biały, płaski, ~0,35 m) — od wewnętrznej krawędzi do środka
    P = Polygon([tuple(p) for p in W])
    K = P.difference(P.buffer(-KRAW_SZ))
    teren.plaski(S, "stadion_tor", "st_kraweznik", K, Y_KRAW)
    teren.boki(S, "stadion_tor", "st_kraweznik", P.buffer(-KRAW_SZ), Y_KRAW, Y_MURAWA - .02)
    return W, Z, yz, start


BANDA_KOLORY = ("st_banda_biala", "st_banda_biala", "st_banda_granat", "st_banda_biala", "st_banda_czerw", "st_banda_biala", "st_banda_granat")


def kolor_bandy(Z, k):
    """Barwa panelu bandy na odcinku k (ta sama kolejność paneli po ~3 m co w banda())."""
    s = sum(float(np.linalg.norm(Z[(i + 1) % len(Z)] - Z[i])) for i in range(k))
    return BANDA_KOLORY[int(s // 3.0) % len(BANDA_KOLORY)]


def banda(S, Z, yz, brama):
    """Banda na zewnętrznej krawędzi: płyty 1,2 m nad torem, od zewnątrz do ziemi; panele po ~3 m w barwach
    biało-granatowo-czerwonych (bez rysowanych reklam). brama = zbiór indeksów odcinków pominiętych (wjazd z parku maszyn)."""
    n = len(Z); P = Polygon([tuple(p) for p in Z]); s = 0.0
    O = []
    for i in range(n):
        t = Z[(i + 1) % n] - Z[i - 1]; t = t / np.linalg.norm(t); nn = np.array([t[1], -t[0]])
        if P.contains(Point(*(Z[i] + nn * .3))): nn = -nn
        O.append(Z[i] + nn * BANDA_GR)
    O = np.array(O)
    kolory = BANDA_KOLORY
    for i in range(n):
        j = (i + 1) % n
        if i in brama: s += float(np.linalg.norm(Z[j] - Z[i])); continue
        m = kolory[int(s // 3.0) % len(kolory)]
        v_, w_ = lok(Z[i]); wsch = w_ > 0 and -HS - 2 < v_ < HS + 9       # IMG_3943: prosta wschodnia granatowa, góra żółta
        if wsch: m = "st_banda_granat"
        top_i, top_j = yz[i] + BANDA_H, yz[j] + BANDA_H
        dIn = np.array([*(P.centroid.coords[0])]) - Z[i]
        _sciana(S, "stadion_banda", m, Z[i], Z[j], yz[i], top_i, yz[j], top_j, dIn)                 # od toru
        _sciana(S, "stadion_banda", "st_banda_tyl", O[i], O[j], Y_MURAWA - .02, top_i, Y_MURAWA - .02, top_j, -dIn)
        a, b = np.array([Z[i][0], top_i, Z[i][1]]), np.array([Z[j][0], top_j, Z[j][1]])
        S.quad("stadion_banda", "st_banda_zolta" if wsch else "st_banda_tyl", a, b, np.array([O[j][0], top_j, O[j][1]]), np.array([O[i][0], top_i, O[i][1]]), kier=UP)
        s += float(np.linalg.norm(Z[j] - Z[i]))
    # czoła przy bramie (od toru do ziemi za bandą)
    for (i0, i1) in _odcinki(sorted(brama), n):
        for k, zn in ((i0, 1.0), ((i1 + 1) % n, -1.0)):
            t = Z[(k + 1) % n] - Z[k - 1]; t = t / np.linalg.norm(t) * zn
            a = np.array([Z[k][0], yz[k] + BANDA_H, Z[k][1]]); b = np.array([O[k][0], yz[k] + BANDA_H, O[k][1]])
            S.quad("stadion_banda", "st_banda_tyl", np.array([Z[k][0], yz[k], Z[k][1]]), np.array([O[k][0], Y_MURAWA - .02, O[k][1]]), b, a,
                   kier=np.array([t[0], 0, t[1]]))
    return O


def _odcinki(idx, n):
    if not idx: return []
    out = []; a = idx[0]; p = idx[0]
    for i in idx[1:]:
        if i != p + 1: out.append((a, p)); a = i
        p = i
    out.append((a, p)); return out


def banda_dmuchana(S, Z, yz, brama):
    """Dmuchana banda na łukach (obowiązkowa na torach PZM): poduszka ~1 m przed bandą, 1,5 m wysokości, zaokrąglona
    od toru; segmenty po ~4 m w bieli i granacie. Kolizja jak banda."""
    n = len(Z); P = Polygon([tuple(p) for p in Z]); c = np.array(P.centroid.coords[0])
    prof = [(.95, 0.0), (1.02, .25), (1.0, 1.05), (.85, 1.38), (.55, 1.52), (0.0, 1.55)]
    luk = [i for i in range(n) if _luk(lok(Z[i])[0]) > .55 and i not in brama]
    s = 0.0
    for i in luk:
        j = (i + 1) % n
        if j not in luk: continue
        dIn = [nrm(c - Z[k]) for k in (i, j)]
        m = "st_banda_dmuch_b" if int(s // 4.0) % 2 == 0 else "st_banda_dmuch_g"
        for (d0, y0), (d1, y1) in zip(prof, prof[1:]):
            A = np.array([Z[i][0] + dIn[0][0] * d0, yz[i] + y0, Z[i][1] + dIn[0][1] * d0])
            B = np.array([Z[j][0] + dIn[1][0] * d0, yz[j] + y0, Z[j][1] + dIn[1][1] * d0])
            C = np.array([Z[j][0] + dIn[1][0] * d1, yz[j] + y1, Z[j][1] + dIn[1][1] * d1])
            D = np.array([Z[i][0] + dIn[0][0] * d1, yz[i] + y1, Z[i][1] + dIn[0][1] * d1])
            S.quad("stadion_banda", m, A, B, C, D, kier=np.array([dIn[0][0], .6, dIn[0][1]]))
        s += float(np.linalg.norm(Z[j] - Z[i]))
    # czoła poduszki na końcach łuków
    for (i0, i1) in _odcinki(luk, n):
        for k, zn in ((i0, -1.0), ((i1 + 1) % n if (i1 + 1) % n in luk else i1, 1.0)):
            t = Z[(k + 1) % n] - Z[k - 1]; t = t / np.linalg.norm(t) * zn; dI = nrm(c - Z[k])
            pts = [np.array([Z[k][0] + dI[0] * d, yz[k] + y, Z[k][1] + dI[1] * d]) for d, y in [(0.0, 0.0)] + prof]
            for q in range(1, len(pts) - 1):
                S.tri_list("stadion_banda", "st_banda_dmuch_b", [pts[0], pts[q], pts[q + 1]], np.array([t[0], 0, t[1]]), np.array([dI[0], 0, dI[1]]),
                           [(0, 0), (1, 0), (1, 1)], None, [0, 1, 2] if np.dot(np.cross(pts[q] - pts[0], pts[q + 1] - pts[0]), [t[0], 0, t[1]]) > 0 else [0, 2, 1])
    return len(luk)


def bramka_mala(S, v, w, zw, szer=3.0, wys=2.0, gl=1.2):
    """Przenośna bramka treningowa (IMG_3943: cztery w polu, bez linii boiska): rama z rur, siatka z prętów co 0,15 m."""
    g = "stadion_murawa"; m = "st_bramka"
    eb = np.array([OS_B[0], 0, OS_B[1]]) * zw; ea = np.array([OS_A[0], 0, OS_A[1]])
    c = L2(v, w); o = np.array([c[0], Y_MURAWA, c[1]])
    g0, g1 = o - ea * szer / 2, o + ea * szer / 2
    t0, t1 = g0 - eb * gl, g1 - eb * gl
    ht = wys * .55
    for p in (g0, g1): S.rura(g, m, p, p + UP * wys, .045, seg=8)
    S.rura(g, m, g0 + UP * wys, g1 + UP * wys, .045, seg=8)
    for p, q in ((g0, t0), (g1, t1)):
        S.rura(g, m, p + UP * wys, q + UP * ht, .022, seg=6); S.rura(g, m, q + UP * ht, q, .022, seg=6); S.rura(g, m, p, q, .022, seg=6)
    S.rura(g, m, t0, t1, .022, seg=6); S.rura(g, m, t0 + UP * ht, t1 + UP * ht, .022, seg=6)
    # siatka: pasma od poprzeczki do tylnej belki i w dół do ziemi, poziome co 0,15 m
    for s in np.arange(.15, szer - .05, .15):
        a = g0 + ea * s
        S.rura(g, "st_siatka", a + UP * wys, a - eb * gl + UP * ht, .006, seg=3)
        S.rura(g, "st_siatka", a - eb * gl + UP * ht, a - eb * gl, .006, seg=3)
    L1 = float(np.hypot(gl, wys - ht))
    for f in np.arange(.15 / L1, 1.0, .15 / L1):
        y = wys + (ht - wys) * f; d = gl * f
        S.rura(g, "st_siatka", g0 - eb * d + UP * y, g1 - eb * d + UP * y, .006, seg=3)
    for y in np.arange(.15, ht, .15):
        S.rura(g, "st_siatka", t0 + UP * y, t1 + UP * y, .006, seg=3)


# IMG_3943: bramki w polu — para po zachodniej stronie (zwrot na wschód) i para po wschodniej (zwrot na zachód)
BRAMKI_MALE = ((-1.0, -15.0, 1), (9.0, -15.0, 1), (-1.0, 20.0, -1), (9.0, 20.0, -1))


def murawa(S, W):
    """Murawa ze skanu wewnątrz krawężnika — bez linii boiska (na zdjęciu z drona ich nie ma), cztery małe bramki."""
    P = Polygon([tuple(p) for p in W]).buffer(-KRAW_SZ)
    teren.plaski(S, "stadion_murawa", "st_murawa", P, Y_MURAWA)
    for v, w, zw in BRAMKI_MALE: bramka_mala(S, v, w, zw)
    return P


# ----------------------------------------------------------------------------------------------------------------------
def front_trybuny(poly, ZP):
    """Krawędź trybuny od strony toru: odcinki obrysu, których zewnętrzna normalna patrzy na tor."""
    from shapely.geometry.polygon import orient
    from shapely.ops import linemerge
    pts = list(orient(poly.simplify(.05), 1.0).exterior.coords); odc = []
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        e = np.array([x1 - x0, z1 - z0]); L = float(np.linalg.norm(e))
        if L < .05: continue
        n_out = np.array([e[1], -e[0]]) / L
        m = np.array([(x0 + x1) / 2, (z0 + z1) / 2])
        q = np.array(ZP.exterior.interpolate(ZP.exterior.project(Point(*m))).coords[0])
        if n_out @ (q - m) > .5 * np.linalg.norm(q - m): odc.append(((x0, z0), (x1, z1)))
    if not odc: return poly.exterior
    return linemerge(odc)


def _linie(F):
    return [F] if F.geom_type == "LineString" else [g for g in getattr(F, "geoms", ()) if g.geom_type == "LineString"]


def _ciecia(F, krok=1.5, zasieg=60.0):
    """Cięcia prostopadłe do frontu co `krok` m — dzielą pasy krzesełek na odcinki (każdy w swoim kolorze)."""
    out = []
    for ln in _linie(F):
        for s in np.arange(krok, ln.length, krok):
            p = np.array(ln.interpolate(s).coords[0]); q = np.array(ln.interpolate(min(ln.length, s + .3)).coords[0])
            if np.linalg.norm(q - p) < 1e-3: q = p; p = np.array(ln.interpolate(s - .3).coords[0])
            t = nrm2(q - p); n = np.array([-t[1], t[0]])
            out.append(LineString([tuple(p - n * zasieg), tuple(p + n * zasieg)]).buffer(.012, cap_style=2))
    return unary_union(out) if out else Polygon()


def nrm2(v):
    v = np.asarray(v, float); L = float(np.linalg.norm(v)); return v / L if L > 1e-9 else v


def _indeks(F, p, krok=1.5):
    """Numer odcinka krzesełek wzdłuż frontu (do koloru)."""
    best = None
    for k, ln in enumerate(_linie(F)):
        d = ln.distance(Point(*p))
        if best is None or d < best[0]: best = (d, k, ln.project(Point(*p)))
    return best[1] * 1000 + int(best[2] // krok)


def korytarze(F, s_lista, szer=1.3):
    """Przejścia (schody) prostopadle do frontu w punktach s (m wzdłuż frontu); zwraca (wielokąt, lista (p, t, n))."""
    ln = max(_linie(F), key=lambda l: l.length); out = []; geo = []
    for s in s_lista:
        if not (1.0 < s < ln.length - 1.0): continue
        p = np.array(ln.interpolate(s).coords[0]); q = np.array(ln.interpolate(s + .5).coords[0]); t = nrm2(q - p)
        n = np.array([-t[1], t[0]])
        out.append((p, t, n)); geo.append(LineString([tuple(p - n * 2), tuple(p + n * 60)]).buffer(szer / 2, cap_style=2))
    return (unary_union(geo) if geo else Polygon()), out


def _sciana_pas(S, g, m, p0, p1, yd0, yg0, yd1, yg1, gr=.15):
    """Ścianka na odcinku p0→p1 (2D): dół yd, góra yg liniowo; obie strony, wierzch i czoła."""
    p0, p1 = np.asarray(p0, float), np.asarray(p1, float); t = nrm2(p1 - p0); n = np.array([-t[1], t[0]]) * gr / 2
    P = lambda p, d, y: np.array([p[0] + d[0], y, p[1] + d[1]])
    for d, kk in ((n, 1), (-n, -1)):
        S.quad(g, m, P(p0, d, yd0), P(p1, d, yd1), P(p1, d, yg1), P(p0, d, yg0), kier=np.array([n[0], 0, n[1]]) * kk)
    S.quad(g, m, P(p0, n, yg0), P(p1, n, yg1), P(p1, -n, yg1), P(p0, -n, yg0), kier=UP)
    for p, yd, yg, kk in ((p0, yd0, yg0, -1), (p1, yd1, yg1, 1)):
        S.quad(g, m, P(p, n, yd), P(p, -n, yd), P(p, -n, yg), P(p, n, yg), kier=np.array([t[0], 0, t[1]]) * kk)


def balustrada(S, g, m, linia, y_fn, h=1.0, krok=1.6, r=.03):
    """Balustrada z rur: słupki co `krok`, pochwyt i przeciąg; y_fn(p) = poziom podłogi w punkcie p (2D)."""
    L = linia.length; n = max(1, int(round(L / krok)))
    pts = [np.array(linia.interpolate(L * k / n).coords[0]) for k in range(n + 1)]
    P = lambda p, dy: np.array([p[0], y_fn(p) + dy, p[1]])
    for p in pts: S.rura(g, m, P(p, 0), P(p, h), r * 1.3, seg=6)
    for a, b in zip(pts, pts[1:]):
        S.rura(g, m, P(a, h), P(b, h), r * 1.4, seg=6); S.rura(g, m, P(a, h * .5), P(b, h * .5), r, seg=5)


def fotel(S, g, m, c, h, t, n):
    """Profil jednoczęściowej skorupy. Wspólne wierzchołki kolejnych załamań, bez osobnych obiektów Unity."""
    # (głębokość, wysokość, półszerokość) od przedniej krawędzi przez oparcie do spodu
    profil = [(-.21, .39, .20), (-.17, .435, .225), (.13, .403, .226), (.18, .455, .222),
              (.235, .785, .213), (.255, .83, .185), (.30, .818, .185), (.24, .415, .22),
              (.17, .35, .215), (-.175, .37, .20)]
    A = _p3(t, 0); B = _p3(n, 0); o = _p3(c, h)
    # t x góra = n, a przekrój obiegamy od przodu do tyłu.
    if np.dot(np.cross(A, UP), B) < 0: A = -A
    pkt = []; ns = []; uv = []; idx = []
    for j, (z, y, r) in enumerate(profil):
        z0, y0, _ = profil[j-1]; k = (j + 1) % len(profil); z1, y1, _ = profil[k]
        norm = nrm(nrm(UP * (z-z0) - B * (y-y0)) + nrm(UP * (z1-z) - B * (y1-y)))
        for sg in (-1, 1):
            pkt.append(o + B * z + UP * y + A * (sg * r))
            ns.append(norm); uv.append((sg * r, j * .12))
        i, l = 2*j, 2*k
        idx.extend((i, l, i+1, l, l+1, i+1))
    S.tri_list(g, m, pkt, ns, A, uv, None, idx)
    for l, sg in ((0, -1), (1, 1)):
        # Dekiel wklęsłego profilu, bez wielokąta rozpiętego nad siedziskiem.
        ids = [0,1,9, 1,2,9, 2,8,9, 2,3,8, 3,7,8, 3,4,7, 4,6,7, 4,5,6]
        S.tri_list(g, m, pkt[l::2], sg * A, B, [(z, y) for z, y, _ in profil], None, ids if sg == 1 else ids[::-1])
    # Wspornik przykręcony do stopnia
    S.box(g, "st_park_panel", o - A * .076 + B * .01, A, UP, B, .152, .38, .138, bez=("-y", "+y"))


def fotele_rzedu(S, g, k, h, linia, miejsce, F, kolor):
    ile = 0
    for ln in _linie(linia):
        szt = int(ln.length / .505)
        for j in range(szt):
            s = ln.length * (j + .5) / szt
            c = np.array(ln.interpolate(s).coords[0])
            t = nrm2(np.array(ln.interpolate(s + .21).coords[0]) - np.array(ln.interpolate(s - .21).coords[0]))
            n = np.array([-t[1], t[0]])
            if F.distance(Point(c + n * .18)) < F.distance(Point(c - n * .18)): n = -n
            rog = [c + t * x + n * z for x, z in ((-.23,-.21),(.23,-.21),(.23,.30),(-.23,.30))]
            if not miejsce.covers(Polygon(rog)): continue
            fotel(S, g + "/fotele_%02d" % k, kolor(k, j, c), c, h, t, n)
            ile += 1
    return ile


def trybuna(S, nazwa, poly, ZP, styl, przejscia=None, tyl=None, pod=None, wejscia=()):
    """Trybuna w obrysie OSM. styl: y0 (wysokość pierwszego rzędu nad terenem = ściana frontowa), rise (wzniesienie
    rzędu), kol(k, idx, p) → materiał krzesełek odcinka (k = rząd, idx = numer odcinka 1,5 m wzdłuż frontu, p = środek),
    front(p) → materiał ściany frontowej, porecz → materiał balustrady na ścianie frontowej (albo None).
    Rzędy co 0,8 m. Na prostych fotele kubełkowe, na starszych łukach odcinki ławek jak na zdjęciu.
    pod = obrys pomieszczeń pod trybuną (garaże) — tam rzędy kończą się na stropie; wejscia = [(p, t, n, k0, k1, mat)]:
    szersze przejścia schodowe z murkami po bokach w kolorze mat."""
    g = "stadion_" + nazwa
    F = front_trybuny(poly, ZP)
    if tyl is not None: poly = poly.difference(tyl)
    # Front wyznacza obrys OSM sprzed cięcia, żeby boków schodów nie obsadzić krzesłami.
    if "dojscia" in styl:
        poly = poly.difference(styl["dojscia"])
        F = F.difference(styl["dojscia"])
    poly = poly.buffer(0)
    B = lambda r: F.buffer(r, 8, cap_style=2, join_style=2) if r > 0 else Polygon()
    przejscia = przejscia if przejscia is not None else Polygon()
    fotele = nazwa in ("glowna", "wschodnia")
    CI = None if fotele else _ciecia(F)
    y0, rise = styl["y0"], styl["rise"]; H = lambda k: y0 + k * rise
    # wnęki wejść: prostokąty od rzędu k0 do k1 (włącznie)
    wn = []
    for (p, t, n, k0, k1, mw) in wejscia:
        A = lambda s, d: tuple(p + t * s + n * d)
        R = Polygon([A(-1.4, k0 * RZAD_GL), A(1.4, k0 * RZAD_GL), A(1.4, (k1 + 1) * RZAD_GL), A(-1.4, (k1 + 1) * RZAD_GL)])
        wn.append((R, p, t, n, k0, k1, mw))
    WN = unary_union([x[0] for x in wn]) if wn else Polygon()
    POD = pod.buffer(0) if pod is not None else Polygon()
    opis = {"rzedow": 0, "odcinkow_krzesel": 0}; zajete = []
    if fotele: opis["foteli"] = 0
    for k in range(styl.get("rzedow_max", 30)):
        band = B((k + 1) * RZAD_GL).difference(B(k * RZAD_GL)).intersection(poly)
        if zajete: band = band.difference(unary_union(zajete))
        band = band.buffer(0).simplify(.03)
        if band.is_empty or band.area < 1.0: break
        zajete.append(band); h = H(k)
        band_r = band.difference(WN).buffer(0)
        for czesc, dol in ((band_r.difference(POD), 0.0), (band_r.intersection(POD), styl.get("strop", 3.4))):
            czesc = czesc.buffer(0)
            if czesc.is_empty: continue
            teren.plaski(S, g, "st_beton_trybuny", czesc, h)
            teren.boki(S, g, "st_beton_trybuny", czesc, h, dol)
        if fotele:
            miejsce = band_r.difference(przejscia).buffer(0)
            linia = B(k * RZAD_GL + .31).boundary.intersection(miejsce)
            ile = fotele_rzedu(S, g, k, h, linia, miejsce, F, styl["kol"])
            opis["foteli"] += ile
            opis["odcinkow_krzesel"] += ile
        else:
            # krzesełka: siedzisko 0,05–0,45 m od przodu stopnia, oparcie 0,45–0,52 m
            siedz = band_r.intersection(B(k * RZAD_GL + .45)).difference(B(k * RZAD_GL + .05)).difference(przejscia).difference(CI)
            opar = band_r.intersection(B(k * RZAD_GL + .52)).difference(B(k * RZAD_GL + .45)).difference(przejscia).difference(CI)
            for geo, yt in ((siedz, h + .42), (opar, h + .82)):
                for q in teren.polys(geo.buffer(0)):
                    if q.area < .02: continue
                    c = q.centroid.coords[0]; m = styl["kol"](k, _indeks(F, c), c)
                    teren.plaski(S, g, m, q, yt); teren.boki(S, g, m, q, yt, h + (.30 if yt < h + .5 else .42))
                    opis["odcinkow_krzesel"] += 1
        # schodki w przejściach: połowa stopnia na tylnej połowie
        sch = band_r.intersection(przejscia).difference(B(k * RZAD_GL + .4)).buffer(0)
        if not sch.is_empty and k > 0:
            teren.plaski(S, g, "st_schody", sch, h + rise / 2); teren.boki(S, g, "st_schody", sch, h + rise / 2, h)
        opis["rzedow"] = k + 1
    hmax = H(opis["rzedow"] - 1) if opis["rzedow"] else y0
    reszta = poly.difference(unary_union(zajete)).difference(WN).buffer(-.02).buffer(.02) if zajete else Polygon()
    if "podest" in styl:
        # Wspólna płyta dochodzi do obu biegów bez kilkucentymetrowych szczelin obrysu OSM.
        reszta = styl["podest"].difference(unary_union(zajete))
    if not reszta.is_empty and reszta.area > 1.0:        # promenada za ostatnim rzędem (stare łuki na nasypie)
        teren.plaski(S, g, "st_beton_trybuny", reszta, hmax + rise)
        for cz, spod in ((reszta.difference(POD), 0.), (reszta.intersection(POD), styl.get("strop",3.4))):
            if not cz.is_empty: teren.boki(S, g, "st_beton_trybuny", cz, hmax + rise, spod)
    # Zamiast ciemnego prostokąta na ślepej ścianie poprowadź rzeczywiste schody
    # pomiędzy murkami. Szerokość i przyrost wysokości odpowiadają stopniom rzędów.
    for R, p, t, n, k0, k1, mw in wn:
        yl = H(k0 - 1) + rise / 2
        dl = (k1 + 1 - k0) * RZAD_GL
        for sg in (-1, 1):
            a = p + t * sg * 1.4 + n * (k0 * RZAD_GL)
            b = a + n * dl
            _sciana_pas(S, g, mw, a, b, yl, H(k0) + .9, yl, H(k1) + .9, gr=.2)
        for j in range(2 * (k1 + 1 - k0)):
            d = k0 * RZAD_GL + j * RZAD_GL / 2
            h = H(k0) + j * rise / 2
            a = p + n * d
            b = a + n * RZAD_GL / 2
            pol = t * 1.4
            stopien = Polygon([a - pol, a + pol, b + pol, b - pol]).intersection(poly)
            if not stopien.is_empty:
                teren.plaski(S, g, "st_schody", stopien, h)
                teren.boki(S, g, "st_schody", stopien, h, h - rise / 2)
    # ściana frontowa (od terenu do pierwszego rzędu) i balustrada na niej
    for ln in _linie(F.difference(POD)):
        pts = list(ln.coords)
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            a, b = np.array([x0, z0]), np.array([x1, z1]); L = float(np.linalg.norm(b - a))
            if L < .05: continue
            mid = (a + b) / 2; q = np.array(ZP.exterior.interpolate(ZP.exterior.project(Point(*mid))).coords[0]); nt = nrm2(q - mid)
            kk = max(1, int(L // 3.0))
            for j in range(kk):
                p0 = a + (b - a) * j / kk + nt * .03; p1 = a + (b - a) * (j + 1) / kk + nt * .03; pm = (p0 + p1) / 2
                S.quad(g, styl["front"](pm), np.array([p0[0], 0, p0[1]]), np.array([p1[0], 0, p1[1]]), np.array([p1[0], y0 + .05, p1[1]]),
                       np.array([p0[0], y0 + .05, p0[1]]), kier=np.array([nt[0], 0, nt[1]]))
    if styl.get("porecz"):
        for ln in _linie(F):
            balustrada(S, g, styl["porecz"], ln, lambda p: y0, h=1.0)
    opis["wys_m"] = round(hmax, 2); opis["front"] = F
    return opis


# ----------------------------------------------------------------------------------------------------------------------
def dach_lukowy(S, g, c_tyl, ea, eb, L, D, y_tyl, strzalka, spadek, krok=3.6, h=1.7):
    """Dach trybuny głównej (IMG_3941, IMG_3942, IMG_3943): kratownica przestrzenna wygięta w łuk wzdłuż trybuny — w środku
    najwyżej, ku końcom opada o `strzalka`; ku torowi lekko opada (`spadek` na m). Pas górny w siatce krok × krok, pas
    dolny przesunięty o pół oczka i `h` niżej, krzyżulce; pokrycie z blachy falistej nad pasem górnym (od góry jasne,
    morskie — zdjęcie z drona), od spodu ta sama blacha ciemniej. c_tyl = środek tylnej krawędzi (na terenie)."""
    nx, nz = max(2, int(round(L / krok))), max(2, int(round(D / krok))); kx, kz = L / nx, D / nz
    def Y(u, t): return y_tyl - strzalka * (2 * u / L) ** 2 - spadek * t
    def G(i, j):
        u = -L / 2 + i * kx; t = j * kz; return c_tyl + ea * u + eb * t + UP * Y(u, t)
    def Dn(i, j):
        u = -L / 2 + (i + .5) * kx; t = (j + .5) * kz; return c_tyl + ea * u + eb * t + UP * (Y(u, t) - h)
    m = "st_kratownica"
    for i in range(nx + 1):
        for j in range(nz + 1):
            if i < nx: S.rura(g, m, G(i, j), G(i + 1, j), .1, seg=6)
            if j < nz: S.rura(g, m, G(i, j), G(i, j + 1), .1, seg=6)
    for i in range(nx):
        for j in range(nz):
            if i < nx - 1: S.rura(g, m, Dn(i, j), Dn(i + 1, j), .09, seg=6)
            if j < nz - 1: S.rura(g, m, Dn(i, j), Dn(i, j + 1), .09, seg=6)
            for (a, b) in ((0, 0), (1, 0), (0, 1), (1, 1)): S.rura(g, m, Dn(i, j), G(i + a, j + b), .065, seg=5)
    # pokrycie: po 2 pasy na oczko wzdłuż łuku (gładki łuk), od góry i od spodu
    sub = 2
    def Gs(i, j):
        u = -L / 2 + i * kx / sub; t = j * kz; return c_tyl + ea * u + eb * t + UP * (Y(u, t) + .14)
    for i in range(nx * sub):
        for j in range(nz):
            a, b, c, d = Gs(i, j), Gs(i + 1, j), Gs(i + 1, j + 1), Gs(i, j + 1)
            S.quad(g, "st_dach", a, b, c, d, kier=UP)
            S.quad(g, "st_dach_spod", a - UP * .04, b - UP * .04, c - UP * .04, d - UP * .04, kier=-UP)
    # obróbka krawędzi (blacha 0,4 m) po obwodzie
    obw = [Gs(i, 0) for i in range(nx * sub + 1)] + [Gs(nx * sub, j) for j in range(1, nz + 1)] + \
          [Gs(i, nz) for i in range(nx * sub - 1, -1, -1)] + [Gs(0, j) for j in range(nz - 1, 0, -1)]
    sr = c_tyl + eb * D / 2 + UP * y_tyl
    for p, q in zip(obw, obw[1:] + obw[:1]):
        e = q - p; nn = nrm(np.cross(e, UP))
        if np.dot(nn, sr - p) > 0: nn = -nn
        S.quad(g, "st_kratownica", p - UP * .4, q - UP * .4, q + UP * .02, p + UP * .02, kier=nn)
    return G, Dn, nx, nz


def os_wejscia(v0, v1):
    # Oś kołowrotków przy Sportowej, pomiędzy słupami łukowego dachu.
    return v0 + (v1 - v0) * (.27 + .43 * 9 / 16)


def budynek_glowny(S, v0, v1, wt, gl, H1, H2):
    """Budynek od Sportowej. Zwykłe okna we wnękach, bez szklanego wejścia z parkingu."""
    g = "stadion_glowna_bud"
    ex3 = np.array([OS_A[0], 0, OS_A[1]]); ez3 = np.array([OS_B[0], 0, OS_B[1]])
    P3 = lambda v, w, y: np.array([L2(v, w)[0], y, L2(v, w)[1]])
    Lb = v1 - v0; Hb = H1 + H2
    # Zostają istniejące okna na skrzydłach. Rytm górnej i dolnej kondygnacji
    # biegnie przez dawny wykusz. W osi bramy pełny mur, bez portalu.
    osie = [3., 7.5, *np.linspace(12., 33.8, 6), *np.arange(Lb * .70 + 3., Lb - 2.5, 4.2)]
    otw = [(u, u + 1.8, y, y + 1.6) for u in osie for y in (1., H1 + .8)]
    sc = Siatka()
    sc.sciana(g, "st_tynk_klub", P3(v0, wt, 0.0), ex3, Lb, Hb + .6, otwory=otw)
    for (gg, m), cz in sc.dane().items():
        d = S._c(gg, m); b0 = len(d["v"])
        for f in ("v", "n", "t", "uv", "uv1"): d[f] += cz[f]
        d["i"] += [b0 + q for q in cz["i"]]
    # Dla frontu i obu szczytów wnęka, rama, szyba i parapet mają ten sam przekrój.
    def okno(poczatek, prawo, w_glab, otwor):
        u0, u1, y0, y1 = otwor
        def punkt(u, d, y):
            return poczatek + prawo * u + w_glab * d + UP * y
        a = punkt(u0, .12, y0)
        b = punkt(u1, .12, y0)
        hh = y1 - y0
        S.quad(g, "st_szklo", a, b, b + UP * hh, a + UP * hh, kier=-w_glab)
        for aa, bb, kk in ((a, b, UP), (a + UP * hh, b + UP * hh, -UP)):
            S.quad(g, "st_tynk_klub", aa - w_glab * .12, bb - w_glab * .12, bb, aa, kier=kk)
        for aa, kk in ((a, prawo), (b, -prawo)):
            S.quad(g, "st_tynk_klub", aa - w_glab * .12, aa, aa + UP * hh, aa - w_glab * .12 + UP * hh, kier=kk)
        for uu in (u0, (u0 + u1) / 2 - .03, u1 - .06):
            S.box(g, "st_rama_biala", punkt(uu, .06, y0), prawo, UP, w_glab, .06, hh, .06)
        for yy in (y0, y0 + hh * .62, y1 - .06):
            S.box(g, "st_rama_biala", punkt(u0, .06, yy), prawo, UP, w_glab, u1 - u0, .06, .06)
        S.box(g, "st_parapet", punkt(u0 - .05, -.12, y0 - .06), prawo, UP, w_glab, u1 - u0 + .1, .06, .2)

    for otwor in otw:
        okno(P3(v0, wt, 0.), ex3, ez3, otwor)
    # Pas cokołu i gzymsy są częścią elewacji, bez dostawionych daszków i drzwi.
    vc = os_wejscia(v0, v1)
    for y, h, d, m in ((.04,.49,.09,"st_park_sciana"), (H1-.12,.16,.12,"st_pawilon"),
                       (Hb+.37,.14,.14,"st_pawilon")):
        S.box(g, m, P3(v0+.015, wt-d, y), ex3, UP, ez3, Lb-.03, h, d, bez=("+z",))
    # Wyposażenie za zwykłymi oknami klubowymi.
    S.quad(g, "st_hol", P3(v0, wt, .072), P3(v1, wt, .072), P3(v1, wt + gl, .072), P3(v0, wt + gl, .072), kier=UP)
    S.box(g, "st_pawilon", P3(v0, wt, H1 - .16), ex3, UP, ez3, Lb, .16, gl)
    for znak in (-1, 1):
        x = vc + znak * 3.60
        S.box(g, "st_front_tryb", P3(x - .08, wt + 2, .06), ex3, UP, ez3, .16, H1 - .22, gl - 2)
        for i in range(14):
            S.box(g, "st_park_dab", P3(x - .06, wt + 2 + .17 * i, .07) - znak * ex3 * .11,
                  ex3, UP, ez3, .12, H1 - .23, .076)
        S.box(g, "lampa", P3(vc + znak * 2., wt + .48, H1 - .19), ex3, UP, ez3, .09, .03, gl - 1)
    # Tylna ściana klubu zamyka dawny prosty przelot przez całą trybunę.
    S.box(g, "st_tynk_klub", P3(v0+.02,wt+gl-.20,.07),ex3,UP,ez3,Lb-.04,Hb-.07,.19)
    for z in (2., gl - 1.5):
        oswietlenie(P3(vc, wt + z, H1 - .46), 1.2, 5.0)
    # Lady po bokach sali klubowej.
    for znak in (-1, 1):
        S.box(g, "st_pawilon", P3(vc + znak * 4.7, wt + .85, .072), ex3 * znak, UP, ez3, 5.7, 1.05, .75)
        S.box(g, "st_park_dab", P3(vc + znak * 4.64, wt + .80, 1.122), ex3 * znak, UP, ez3, 5.82, .06, .85)
    # Każda ściana biegnie pomiędzy krawędziami dachu (wt, wt + gl).
    # Siatka.sciana wyznacza zewnętrzną normalną jako UP × prawo.
    okna_boczne = [(2., 3.6, 1., 2.6), (2., 3.6, H1 + .8, H1 + 2.4),
                   (gl - 3.6, gl - 2., H1 + .8, H1 + 2.4)]
    for o, prawo, w_glab in ((P3(v0, wt + gl, 0.), -ez3, ex3),
                              (P3(v1, wt, 0.), ez3, -ex3)):
        S.sciana(g, "st_tynk_klub", o, prawo, gl, Hb + .6, otwory=okna_boczne)
        for otwor in okna_boczne:
            okno(o, prawo, w_glab, otwor)
    S.quad(g, "st_dach_plaski", P3(v0, wt, Hb + .6), P3(v1, wt, Hb + .6), P3(v1, wt + gl, Hb + .6), P3(v0, wt + gl, Hb + .6), kier=UP)
    S.box(g, "st_tynk_klub", P3(v0, wt - .05, Hb + .6), ex3, UP, ez3, Lb, .5, .3)                       # attyka
    return Hb + .6


def stanowisko_komentatora(S, g, P3, ea, eb, vk, wk, yp, dl=4.0):
    """10.12 (właściciel 05:02: „stanowisko komentatora… którego będzie zawsze słychać, jak będzie jakiś Grand Prix”; 07:27:
    „z komentatorem”): w przeszklonym pawilonie nad rzędami trybuny głównej, przy szybie od toru — czarny pulpit 4 × 0,7 m,
    dwa monitory, dwa mikrofony na wysięgnikach, dwa fotele przodem do toru. Spikera słychać przez kolumny na masztach
    (gra: BraxZuzelBieg — kwestie Assets/Claude/Audio/Zuzel). eb = w stronę toru, wk = lico pulpitu od szyby."""
    v0 = vk - dl / 2
    S.box(g, "dj_czarny", P3(v0, wk - .7, yp + .72), ea, UP, eb, dl, .05, .7)              # blat
    S.box(g, "dj_czarny", P3(v0, wk - .12, yp), ea, UP, eb, dl, .72, .06)                 # front pulpitu od szyby
    for vv in (v0, vk + dl / 2 - .06):
        S.box(g, "dj_czarny", P3(vv, wk - .7, yp), ea, UP, eb, .06, .72, .64)            # boki
    for s_ in (-1, 1):
        u = vk + s_ * 1.0
        S.box(g, "st_rama", P3(u - .1, wk - .32, yp + .77), ea, UP, eb, .2, .02, .14)      # stopa monitora
        S.box(g, "st_rama", P3(u - .025, wk - .27, yp + .79), ea, UP, eb, .05, .22, .03)   # noga
        S.box(g, "dj_czarny", P3(u - .3, wk - .29, yp + .98), ea, UP, eb, .6, .36, .03)    # ekran
        a = P3(u + .45, wk - .55, yp + .77)                                              # mikrofon na wysięgniku
        b = a + UP * .32; c = b - eb * .28 + UP * .05
        S.rura(g, "st_rama", a, b, .012); S.rura(g, "st_rama", b, c, .01)
        S.box(g, "dj_czarny", c - ea * .03 - UP * .03, ea, UP, eb, .06, .06, .06)        # kapsuła z gąbką
        w0 = wk - 1.55                                                                    # fotel przodem do toru
        S.box(g, "st_krzeslo_szare", P3(u - .26, w0, yp + .42), ea, UP, eb, .52, .07, .5)
        S.box(g, "st_krzeslo_szare", P3(u - .26, w0 - .06, yp + .42), ea, UP, eb, .52, .6, .07)
        S.box(g, "st_rama", P3(u - .03, w0 + .22, yp), ea, UP, eb, .06, .42, .06)


def trybuna_glowna(S, poly, ZP, B_osm):
    """Trybuna główna (zachód): od toru ściana frontowa 2,6 m (jasna, w południowej części czerwona — IMG_3942),
    nad nią 14 rzędów zielonych krzesełek, trzy biegi z czerwonymi murkami i schody
    z białymi balustradami; z tyłu budynek klubowy (IMG_3945); na górze przeszklony pawilon; dach łukowy z kratownicy
    na słupach od placu (IMG_3941–3943)."""
    vs = [lok(p)[0] for p in poly.exterior.coords]; ws = [lok(p)[1] for p in poly.exterior.coords]
    v0, v1, wt, wf = min(vs), max(vs), min(ws), max(ws); Lb = v1 - v0; vm = (v0 + v1) / 2
    gl_bud = 12.0
    tyl = Polygon([tuple(L2(v, w)) for v, w in ((v0 - 1, wt - 1), (v1 + 1, wt - 1), (v1 + 1, wt + gl_bud), (v0 - 1, wt + gl_bud))])
    F = front_trybuny(poly.difference(tyl).buffer(0), ZP); ln = max(_linie(F), key=lambda l: l.length)
    # przejścia co ~10 m; w trzech środkowych wejścia z czerwonymi murkami (rzędy 3–8)
    s_lista = list(np.arange(5.0, ln.length - 2.0, 10.0))
    PR, kor = korytarze(F, s_lista)
    wej = [(p, t, n, 3, 8, "st_wejscie_czerw") for (p, t, n) in kor[1:4]]
    # kierunek „w głąb” trybuny: od toru (n z korytarzy może być odwrotny)
    wej = [(p, t, (n if np.dot(n, np.array(L2(vm, wt)) - p) > 0 else -n), k0, k1, m) for (p, t, n, k0, k1, m) in wej]
    # Pod pawilonem zostaje ciąg pieszy od jednej klatki do drugiej.
    podest_w = wt + gl_bud + 3.58
    podest = _obszar(((v0-2.6,wt+gl_bud),(v1+2.6,wt+gl_bud),
                      (v1+2.6,podest_w),(v1,podest_w),(v1,podest_w+.30),
                      (v0,podest_w+.30),(v0,podest_w),(v0-2.6,podest_w)))
    styl = {"y0": 2.6, "rise": .40, "rzedow_max": 14, "podest": podest,
            "kol": lambda k, i, c: "st_krzeslo_ziel",
            "front": lambda p: "st_wejscie_czerw" if lok(p)[0] > vm + Lb * .08 else "st_front_tryb",
            "porecz": "st_porecz_biala"}
    vc = os_wejscia(v0, v1)
    op = trybuna(S, "glowna", poly, ZP, styl, przejscia=PR, tyl=tyl, wejscia=wej)
    op["wejscie"] = {"ulica": "Sportowa", "os_v": round(vc, 3), "plac_w": round(wt - 9, 3),
                     "wyjscie_w": round(wf + 4, 3), "wysokosc_m": 2.64,
                     "obejscia_v": [round(v0 - 4.35, 3), round(v1 + 4.35, 3)],
                     "rozgalezienie_w": round(wt - 4, 3)}
    podest_y = round(op["wys_m"] + styl["rise"], 3)
    n_st = round(podest_y / .2)
    op["wejscie"].update(podest_y=podest_y, podest_w=round(podest_w,3), stopni=n_st)
    # Zachowaj wysokość podłogi stanowiska komentatora i obrys dachu.
    hR = 9.80
    # balustrady wzdłuż przejść (IMG_3942: białe)
    nf = lambda p: 0.0
    for (p, t, n) in kor:
        nn = n if np.dot(n, np.array(L2(vm, wt)) - p) > 0 else -n
        for sg in (-.75, .75):
            a = p + t * sg; b = p + t * sg + nn * (op["rzedow"] * RZAD_GL)
            ln_ = LineString([tuple(a), tuple(b)])
            balustrada(S, "stadion_glowna", "st_porecz_biala", ln_, lambda q, a=a, nn=nn: 2.6 + max(0.0, float(np.dot(np.asarray(q) - a, nn))) / RZAD_GL * .40, h=.9, krok=2.4)
    # schody zewnętrzne na obu końcach (IMG_3941: z prawej, IMG_3942: z lewej — szerokie, z białymi balustradami),
    # od terenu przy torze do ostatniego rzędu; za nimi sektory z białymi i szarymi krzesełkami (sąsiednie trybuny)
    g = "stadion_glowna"
    ea = np.array([OS_A[0], 0, OS_A[1]]); eb = np.array([OS_B[0], 0, OS_B[1]])
    P3 = lambda v, w, y: np.array([L2(v, w)[0], y, L2(v, w)[1]])
    # Plac za kołowrotkami prowadzi po obu stronach klubu do schodów pod łukowym dachem.
    # Równe krawędzie płyt, bez nakładających się powierzchni.
    def plyta(x0,x1,z0,z1):
        S.quad(g, "st_hol", P3(x0,z0,.15), P3(x1,z0,.15), P3(x1,z1,.15), P3(x0,z1,.15), kier=UP)
    plyta(vc-3.6,vc+3.6,wt-8.8,wt-5.4)
    plyta(v0-5.75,v1+5.75,wt-5.4,wt-2.6)
    for x in (v0-4.35,v1+4.35):
        plyta(x-1.4,x+1.4,wt-2.6,wf+2.)
        plyta(x-1.4,x+1.4,wf+2.,wf+5.6)
    # Utwardzony zakręt wokół dolnego stopnia po obu stronach.
    plyta(v0-2.95,v0,wf,wf+5.6)
    plyta(v1,v1+2.95,wf,wf+5.6)
    # Pełne obrzeża, żeby na styku ze ścieżką nie było widać przestrzeni pod płytą.
    plac = _obszar(((vc-3.6,wt-8.8),(vc+3.6,wt-8.8),(vc+3.6,wt-5.4),
        (v1+5.75,wt-5.4),(v1+5.75,wf+5.6),(v1,wf+5.6),(v1,wf),(v1+2.95,wf),
        (v1+2.95,wt-2.6),(v0-2.95,wt-2.6),(v0-2.95,wf),(v0,wf),(v0,wf+5.6),
        (v0-5.75,wf+5.6),(v0-5.75,wt-5.4),(vc-3.6,wt-5.4)))
    teren.boki(S, g, "st_park_sciana", plac, .15, .0)
    # Na górze stopnie obu biegów dochodzą do wspólnego poziomu widowni.
    run = (wf - podest_w) / n_st
    for vs_ in (v0 - 2.6, v1):
        for k in range(n_st):
            w_ = wf - (k + 1) * run; y_ = (k + 1) * podest_y / n_st
            S.box(g, "st_schody", P3(vs_, w_, 0.0), ea, UP, eb, 2.6, y_, run, bez=("-y",))
        for vv in (vs_ + .05, vs_ + 2.55):
            z_koniec = podest_w
            balustrada(S, g, "st_porecz_biala", LineString([tuple(L2(vv, wf)), tuple(L2(vv, z_koniec))]),
                       lambda q: max(0.0, (wf - lok(q)[1]) / run * .2), h=1.0, krok=2.0)
        z0 = wt + gl_bud
        v_zew = vs_ + (.05 if vs_ < v0 else 2.55)
        naroznik = LineString([L2(v_zew,podest_w), L2(v_zew,z0+.05),
                                 L2(v0 if vs_<v0 else v1,z0+.05)])
        balustrada(S,g,"st_porecz_biala",naroznik,lambda _:podest_y,h=1.,krok=1.4)
    # budynek klubowy
    Hb = budynek_glowny(S, v0, v1, wt, gl_bud, 4.2, 3.8)
    # ściana tylna trybuny nad budynkiem (od dachu budynku do ostatniego rzędu) i pawilon
    pv0, pv1 = vm - Lb * .36, vm + Lb * .36; yp = hR + .5
    S.box("stadion_glowna_bud", "st_tynk_klub", P3(v0, wt + gl_bud - .3, Hb), ea, UP, eb, Lb, max(.2, yp - Hb), .3)
    gp = "stadion_glowna_bud"; wp0, wp1 = wt + 5.0, wt + gl_bud + 1.6
    S.box(gp, "st_tynk_klub", P3(pv0, wp0, Hb), ea, UP, eb, pv1 - pv0, yp - Hb, wp1 - wp0, bez=("-y",))
    # IMG_3941 i 3942: patrząc z toru na zachód, lewe skrzydło jest po stronie południowej (+v).
    # Odcinki ustalone z proporcji frontu na zdjęciach. Na lewo od szyldu są trzy okna.
    pn, pd = vm - Lb * .27, vm + Lb * .15
    blok = 7.0
    S.box(gp, "st_pawilon", P3(pv0, wp0, yp + 3.25), ea, UP, eb, pv1 - pv0, .24, wp1 - wp0 + .45)
    for v in (pv0, pv1 - .18):
        S.box(gp, "st_pawilon", P3(v, wp0, yp), ea, UP, eb, .18, 3.25, wp1 - wp0 + .2)
    S.box(gp, "st_pawilon", P3(pv0, wp1, yp), ea, UP, eb, pn - pv0, 3.25, .2)
    S.box(gp, "st_pawilon", P3(pd, wp1, yp), ea, UP, eb, blok, 3.25, .2)

    def witryna(v0_, v1_, w, n, ramy, dol, wys):
        szer = v1_ - v0_
        S.box(gp, ramy, P3(v0_, w, yp), ea, UP, eb, szer, dol, .18)
        S.box(gp, ramy, P3(v0_, w, yp + dol + wys), ea, UP, eb, szer, 3.25 - dol - wys, .18)
        for i in range(n + 1):
            v = v0_ + (szer - .14) * i / n
            S.box(gp, ramy, P3(v, w, yp + dol), ea, UP, eb, .14, wys, .18)
            if i < n:
                a = P3(v + .14, w + .07, yp + dol)
                b = P3(v0_ + (szer - .14) * (i + 1) / n, w + .07, yp + dol)
                S.quad(gp, "st_szklo", a, b, b + UP * wys, a + UP * wys, kier=eb)

    witryna(pn, pd, wp1, 14, "st_rama", .65, 2.37)
    witryna(pd + blok, pv1 - .18, wp1, 3, "st_pawilon", .96, 1.98)
    # Od parkingu pełne zaplecze. Przeszklenie stanowiska zostaje od toru.
    S.box(gp, "st_pawilon", P3(pv0+.18,wp0,yp), ea, UP, eb, pv1-pv0-.36, 3.25, .18)
    # Pulpit i fotele zostają w dotychczasowym punkcie.
    stanowisko_komentatora(S, gp, P3, ea, eb, (vm - Lb * .30 + blok + vm + Lb * .12) / 2, wp1 - .2, yp)
    # dach łukowy: od 2 m za tylną ścianą budynku do 3 m za pierwszym rzędem; 12 m dłuższy niż trybuna z każdej strony
    wb, wfr = wt - 2.0, wf - 3.0; Ld = Lb + 24.0; Dd = wfr - wb
    c_tyl = P3(vm, wb, 0.0)
    y_tyl = max(yp + 3.4 + 2.6 + 1.7, 17.0)
    G, Dn, nx, nz = dach_lukowy(S, "stadion_glowna_dach", c_tyl, ea, eb, Ld, Dd, y_tyl, 4.8, .06)
    # słupy (IMG_3945: dwa przed przeszkleniem, IMG_3941: za pawilonem) — morskie, z placu do pasa dolnego
    for u in (-Lb * .30, -Lb * .05, Lb * .20, Lb * .42):
        i = int(round((u + Ld / 2) / (Ld / nx) - .5)); i = min(max(i, 0), nx - 1)
        top = Dn(i, 0); bot = np.array([top[0], 0.0, top[2]])
        S.rura("stadion_glowna_dach", "st_kratownica", bot, top, .34, seg=12)
        S.box("stadion_glowna_dach", "st_beton_trybuny", bot - np.array([.6, 0, .6]), np.array([1., 0, 0]), UP, np.array([0, 0, 1.]), 1.2, .35, 1.2)
        top2 = Dn(i, 1)                                       # zastrzał kończy się przed tylną szybą pawilonu
        S.rura("stadion_glowna_dach", "st_kratownica", bot + UP * (Hb + 1.5), top2, .2, seg=10)
    # Widoczna od toru kratownica czołowa. Dolne węzły są na skraju połaci,
    # połączone z istniejącym, cofniętym o pół oczka pasem przestrzennym.
    def pret(a, b, r):
        S.rura("stadion_glowna_dach", "st_kratownica", a, b, r, seg=5)
    poprzedni = None
    for i in range(nx):
        a, b = G(i, nz), G(i + 1, nz)
        dol = (a + b) * .5 - UP * 1.7
        pret(a, dol, .073)
        pret(dol, b, .073)
        pret(dol, Dn(i, nz - 1), .075)
        if poprzedni is not None:
            pret(poprzedni, dol, .10)
        poprzedni = dol
    # 9.12, 04:55 właściciel: „Szyld BDG klub Żużlowy”. Jak na jego zdjęciu wejścia (IMG_3945): baner z PCV 16 × 2,6 m
    # na tylnej krawędzi kratownicy dachu, nad wejściem od parkingu (przodem do parkingu); drugi szyld 6,4 × 1,4 m na białym
    # bloku pawilonu od strony toru (tam na zdjęciu IMG_3942 wisi herb miasta — herbu nie rysujemy).
    def baner(m, srodek, n, w, h, segm=1, y_fn=None):
        n = nrm(np.array([n[0], 0.0, n[2]])); Rr = nrm(np.cross(UP, -n))           # „w prawo” dla patrzącego na baner (napis nie w lustrze)
        for k in range(segm):
            u0, u1 = -w / 2 + w * k / segm, -w / 2 + w * (k + 1) / segm
            y0 = (y_fn(u0) if y_fn else 0.0); y1 = (y_fn(u1) if y_fn else 0.0)
            a_ = srodek + Rr * u0 + UP * y0; b_ = srodek + Rr * u1 + UP * y1
            uv = [(k / segm, 0), ((k + 1) / segm, 0), ((k + 1) / segm, 1), (k / segm, 1)]
            S.quad("stadion_glowna_bud", m, a_ - UP * h + n * .02, b_ - UP * h + n * .02, b_ + n * .02, a_ + n * .02, kier=n, uv1=uv)
            S.quad("stadion_glowna_bud", "st_baner_tyl", a_ - UP * h, b_ - UP * h, b_, a_, kier=-n)
    sr_b = c_tyl + UP * (y_tyl - .25) - eb * .1
    baner("st_baner_klub", sr_b, -eb, 16.0, 2.6, segm=4, y_fn=lambda u: -4.8 * (2 * u / Ld) ** 2)
    for u in np.arange(-7.5, 7.51, 2.5):                                              # linki mocujące do pasa górnego
        S.rura("stadion_glowna_bud", "st_porecz_ciemna", sr_b + ea * u + UP * (.05 - 4.8 * (2 * u / Ld) ** 2), sr_b + ea * u + UP * (.25 - 4.8 * (2 * u / Ld) ** 2), .01, seg=4)
    baner("st_szyld_klub", P3(pd + blok / 2, wp1 + .21, yp + 2.6), eb, 6.4, 1.4)
    op["szyld"] = {"tekst": "BDG KLUB ŻUŻLOWY", "baner_dachu_m": [16.0, 2.6], "szyld_pawilonu_m": [6.4, 1.4]}
    op["budynek"] = {"dl": round(Lb, 1), "gl": gl_bud, "wys": round(Hb, 1), "pawilon_y": round(yp, 2), "dach_y": round(y_tyl, 1)}
    op.pop("front", None)
    return op


# ----------------------------------------------------------------------------------------------------------------------
GLOSNIKI = []        # 10.12: kolumny BRAXHORN AUDIO na masztach (punkty „glosniki”, stawia BraxR1Glosniki)


def maszt(S, p, cel, h=30.0):
    """Maszt oświetleniowy (IMG_3943, maszty z 2025 r.): rura biała, u dołu i u góry czerwona; na szczycie korona
    z okrągłymi naświetlaczami (5 × 4) na ramie nachylonej do toru, pod nią podest serwisowy."""
    g = "stadion_maszty"; b = np.array([p[0], 0.0, p[1]])
    odc = ((0.0, 5.0, "st_maszt_czerw"), (5.0, h - 2.5, "st_maszt_bialy"), (h - 2.5, h, "st_maszt_czerw"))
    for y0, y1, m in odc:
        r0, r1 = .55 - .27 * y0 / h, .55 - .27 * y1 / h
        S.rura(g, m, b + UP * y0, b + UP * y1, (r0 + r1) / 2, seg=12)
    S.box(g, "st_beton_trybuny", b - np.array([1.0, 0, 1.0]), np.array([1., 0, 0]), UP, np.array([0, 0, 1.]), 2.0, .4, 2.0)
    d = np.array([cel[0] - p[0], 0.0, cel[1] - p[1]]); d = d / np.linalg.norm(d); bok = np.cross(UP, d)
    kor = b + UP * h + d * .5
    nach = nrm(d * .94 - UP * .34)
    gora = nrm(np.cross(nach, bok)); gora = gora if gora[1] > 0 else -gora
    # rama korony: lekko wygięta (łuk w poziomie), naświetlacze okrągłe
    for j in range(4):
        for i in range(5):
            f = (i - 2) / 2.0
            c = kor + bok * (f * 2.4) + gora * (.5 + j * 1.05) - nach * (abs(f) * .45)
            S.rura(g, "st_lampa_obud", c - nach * .35, c + nach * .05, .36, seg=10, kapsle=True)
            S.rura(g, "lampa", c + nach * .05, c + nach * .08, .3, seg=10, kapsle=True)
    for j in (0, 4):
        y = .5 + j * 1.05 - .55
        S.rura(g, "st_maszt_bialy", kor + gora * y - bok * 5.0 - nach * .9, kor + gora * y + bok * 5.0 - nach * .9, .07, seg=6)
    for i in (-2, 0, 2):
        f = i / 2.0
        S.rura(g, "st_maszt_bialy", kor + bok * (f * 2.4) - nach * (abs(f) * .45 + .4), kor + bok * (f * 2.4) + gora * 4.2 - nach * (abs(f) * .45 + .4), .07, seg=6)
    S.box(g, "st_porecz_ciemna", b + UP * (h - .4) - bok * 1.6 - d * 1.3, bok, UP, d, 3.2, .1, 2.0)
    balustrada(S, g, "st_porecz_ciemna", LineString([tuple((b - bok * 1.6 - d * 1.3)[[0, 2]]), tuple((b + bok * 1.6 - d * 1.3)[[0, 2]])]),
               lambda q: h - .3, h=1.0, krok=1.0)


SWIATLA_STADIONU = []


def oswietlenie(p, moc, zasieg):
    SWIATLA_STADIONU.append([*(round(float(x), 3) for x in p), moc, zasieg])


def warsztat(S, g, o, ea, eb, szer, gl, H, kolor):
    """Oś przejazdu i dojście do kasku wolne. Wyposażenie przy obu ścianach bocznych."""
    P = lambda x, z, y: o + ea * x + eb * z + UP * y
    def element(m, x, z, y, dx, dz, dy, bez=()):
        S.box(g, m, P(x, z, y), ea, UP, eb, dx, dy, dz, bez=bez)
    panel, stal, akcent = "st_park_panel", "st_park_stal", "st_park_" + kolor
    # Lamperia, cokół odporny na zabrudzenie, pas drużyny i łączenia kasetonów.
    for x, znak in ((.1, 1), (szer - .1, -1)):
        for y, h, m, dyst in ((.06, .12, "st_opona", .033), (.18, .99, panel, .024),
                               (1.17, .10, akcent, .024), (1.27, .018, stal, .024)):
            a = P(x + znak * dyst, .03, y)
            b = P(x + znak * dyst, gl - .22, y)
            S.quad(g, m, a, b, b + UP * h, a + UP * h, kier=ea * znak, t=eb)
        for z in (1.4, 2.8, 4.2):
            element(stal, x + znak * .028 - .003, z, .18, .006, .012, .99, bez=("-y","+y"))
    element(panel, .13, 0, .06, szer - .26, .032, 1.11)
    element(akcent, .13, 0, 1.17, szer - .26, .034, .10)
    # Szafki wiszące nad blatem i wieszaki na kombinezony.
    element(panel, .19, .04, 1.80, 3.02, .37, .62)
    for j in range(4):
        x = .21 + j * .75
        element(stal, x, .415, 1.82, .728, .038, .58)
        element(panel, x + .22, .453, 1.89, .28, .038, .025)
        element(stal, .15, 2.3 + j * .52, 1.68, .11, .035, .052)
    element(stal, .115, 2.2, 1.66, .05, 1.8, .085)
    element("lampa", .32, .32, 1.765, 2.76, .075, .035)
    oswietlenie(P(1.7, 2.30, 2.73), 1.45, 3.85)
    # Siedzisko z czterech oddzielnych listew i oparcie, nogi z giętego profilu.
    for z in (2.36, 3.95):
        element(panel, .155, z, .06, .045, .05, .92)
        element(panel, .47, z, .06, .045, .05, .37)
        element(stal, .155, z, .43, .375, .05, .045)
    for i in range(4):
        element("st_park_dab", .155 + .099 * i, 2.18, .475, .09, 2.0, .039)
    for i in range(2):
        element("st_park_dab", .20, 2.18, .75 + .13 * i, .038, 2.0, .11)
    # Szafa ze szczelinami wentylacyjnymi i zamkiem. Lico skierowane do środka boksu.
    x = szer - .62
    element(panel, x, .98, .06, .47, .65, 1.94)
    element(stal, x - .018, 1., .13, .018, .61, 1.84)
    for y in (.23, 1.68):
        for j in range(4):
            a = P(x - .022, 1.1, y + .052 * j)
            S.quad(g, "st_opona", a, a + .41 * eb, a + .41 * eb + .021 * UP, a + .021 * UP, kier=-ea)
    element(akcent, x - .05, 1.48, .94, .035, .035, .18)
    # Wózek na czterech rolkach, pięć frontów z aluminiowymi uchwytami.
    x = szer - .72
    for z in (2.18, 2.73):
        for dx in (.09, .44):
            a = P(x + dx, z, .125)
            S.rura(g, "st_opona", a, a + ea * .055, .065, seg=8, kapsle=True)
    element(panel, x, 2.06, .19, .54, .8, .75)
    element(stal, x - .04, 2.04, .94, .60, .84, .04)
    for i in range(5):
        y = .215 + .143 * i
        element(akcent, x - .026, 2.08, y, .026, .76, .13, bez=("+x",))
        element(stal, x - .059, 2.16, y + .085, .033, .60, .022)
    # Mata i barwione krawędzie są płaskie, bez progów pod oponami.
    for dx, w, m in ((-.67, .04, akcent), (-.63, 1.26, "st_park_mata"), (.63, .04, akcent)):
        a = P(szer / 2 + dx, 1.96, .069)
        S.quad(g, m, a, a + ea * w, a + ea * w + eb * 2.68, a + eb * 2.68, kier=UP, t=ea)
    for z in (1.06, 4.36):
        element(panel, .62, z, H - .085, szer - 1.24, .15, .085)
        element("lampa", .66, z + .02, H - .10, szer - 1.32, .11, .015)


def garaze(S, nazwa, v0, v1, w_front, w_sciana, szer=3.4, H=3.2, zamkniete=(2, 7, 11, 16, 20)):
    """Boksy pod trybuną B. Lokalna oś głębokości biegnie od stołu ku torowi."""
    g = "stadion_" + nazwa
    ea = _p3(OS_A,0); eb = -_p3(OS_B,0)
    P3 = lambda v,w,y: _p3(L2(v,w_sciana-w),y)
    w_przod = 0.; w_tyl = gl = w_sciana-w_front
    n = int(round((v1-v0)/szer))
    obrys = _obszar(((v0,w_front),(v0+n*szer,w_front),(v0+n*szer,w_sciana),(v0,w_sciana)))
    for k in range(n + 1):                                                                  # przegrody
        S.box(g, "st_park_sciana", P3(v0 + k * szer - .1, w_przod, 0), ea, UP, eb, .2, H, gl)
    S.box(g, "st_beton_trybuny", P3(v0 - .1, w_przod, H), ea, UP, eb, n * szer + .2, .25, gl, bez=())  # strop
    teren.plaski(S, g, "st_park_posadzka", obrys, .06)
    S.box(g, "st_park_sciana", P3(v0, w_przod - .2, 0), ea, UP, eb, n * szer, H + .25, .2)        # ściana w głębi
    del ZUZEL_MOTORY[:]; del ZUZEL_KASKI[:]
    for k in range(n):
        u = v0 + k * szer
        S.box(g, "st_beton_trybuny", P3(u, w_tyl - .3, H - .5), ea, UP, eb, szer, .5, .32)       # nadproże
        # Opaska w barwie zespołu, cokół i odbojniki przy bramach.
        barwa = ("st_banda_czerw", "st_banda_granat", "st_krzeslo_ziel", "st_banda_zolta")[min(3,len(ZUZEL_MOTORY)//5)]
        S.box(g,barwa,P3(u,w_tyl+.03,H-.36),ea,UP,eb,szer,.24,.05)
        S.box(g,"st_park_belka",P3(u-.11,w_tyl-.2,.06),ea,UP,eb,.22,.75,.25)
        if k in zamkniete:
            S.quad(g, "st_brama_garaz", P3(u + .1, w_tyl - .1, 0), P3(u + szer - .1, w_tyl - .1, 0), P3(u + szer - .1, w_tyl - .1, H - .5),
                   P3(u + .1, w_tyl - .1, H - .5), kier=eb)
            continue
        S.box(g, "st_brama_garaz", P3(u + .1, w_tyl - .7, H - .5), ea, UP, eb, szer - .2, .4, .4)    # zwinięta brama
        c = P3(u + .4, w_przod + .1, 0)
        S.box(g, "st_stol", c + UP * .85, ea, UP, eb, szer - .8, .06, .7)
        for (a, b) in ((0, 0), (1, 0), (0, 1), (1, 1)):
            S.box(g, "st_park_belka", c + ea * (a * (szer - .9)) + eb * (b * .6), ea, UP, eb, .05, .85, .05)
        S.box(g, "st_skrzynka", c + ea * .2 + UP * .91, ea, UP, eb, .6, .3, .35)
        warsztat(S, g, P3(u, w_przod, 0), ea, eb, szer, gl, H, ZUZEL_DRUZYNY[len(ZUZEL_MOTORY) // 5])
        # Koło przy lewej ścianie zostawia przejście do stołu i kasku.
        a = c - ea * .12 + eb * 1.35 + UP * .4
        S.rura(g, "st_opona", a, a + ea * .12, .34, seg=16)
        S.rura(g, "st_park_stal", a + ea * .012, a + ea * .108, .233, seg=16)
        S.rura(g, "st_stol", a - ea * .01, a + ea * .14, .05, seg=10)
        for j in range(16):
            d0 = UP * math.sin(j * math.pi / 8) + eb * math.cos(j * math.pi / 8)
            d1 = UP * math.sin((j+1) * math.pi / 8) + eb * math.cos((j+1) * math.pi / 8)
            for pos, nm in ((a, -ea), (a + ea * .12, ea)):
                S.quad(g, "st_opona", pos + d0 * .34, pos + d1 * .34, pos + d1 * .255, pos + d0 * .255, kier=nm)
                S.quad(g, "st_park_stal", pos + d0 * .255, pos + d1 * .255, pos + d1 * .233, pos + d0 * .233, kier=nm)
            S.rura(g, "st_stol", a + ea * .06 + d1 * .046, a + ea * .06 + d0 * .235, .005, seg=4)
        # motor w boksie: środek boksu, 3,3 m od ściany w głębi, przodem do toru
        i_m = len(ZUZEL_MOTORY)
        if i_m < 5 * len(ZUZEL_DRUZYNY):
            pm = P3(u + szer / 2, w_przod + 3.3, .06)
            ZUZEL_MOTORY.append([round(float(pm[0]), 2), round(float(pm[2]), 2), round(float(eb[0]), 4), round(float(eb[2]), 4), .06,
                                 ZUZEL_DRUZYNY[i_m // 5], zuzel_numery(i_m // 5)[i_m % 5]])
            numer = ZUZEL_MOTORY[-1][6]
            S.box(g, "st_park_belka", P3(u + 1.35, gl + .10, 2.675), ea, UP, eb, .7, .08, .54)
            a = P3(u + 1.38, gl + .19, 2.70)
            b = a + ea * .64
            S.quad(g, "st_nr_%02d" % numer, a, b, b + UP * .49, a + UP * .49, kier=eb,
                   uv1=[(0,0),(1,0),(1,1),(0,1)])
            ph = c + ea * 1.45 + eb * .35                                    # kask na stole (blat 0,91 m), między skrzynką a wózkiem
            ZUZEL_KASKI.append([round(float(ph[0]), 2), round(float(ph[2]), 2), round(float(eb[0]), 4), round(float(eb[2]), 4), .91,
                                KASK_DRUZYNY[ZUZEL_DRUZYNY[i_m // 5]]])
    return obrys, n


def droga_boksow(S, Z, yz, brama, teren_wolny):
    """Płaska alejka między bandą a garażami, przy otworze w bandzie podjazd
    do nachylonego toru. Szczelina taśmy na przeciwległej prostej nie jest wjazdem."""
    alejka = _obszar(((-37,48),(59,48),(59,57),(-37,57))).intersection(teren_wolny)
    zjazdy = []
    for i in sorted(brama):
        a,b = Z[i], Z[(i+1)%len(Z)]
        c,d = L2(lok(b)[0],55.35), L2(lok(a)[0],55.35)
        S.quad("stadion_wjazd","st_pas_ziemia",_p3(a,yz[i]),_p3(b,yz[(i+1)%len(Z)]),
               _p3(c,Y_TOR),_p3(d,Y_TOR),kier=UP,uv_o=np.zeros(3))
        zjazdy.append(Polygon([a,b,c,d]))
    rampa = unary_union(zjazdy)
    teren.plaski(S,"stadion_wjazd","st_park_posadzka",alejka.difference(rampa),Y_TOR)
    return teren_wolny.difference(alejka.union(rampa))


def namiot(S, poly):
    """Hala łukowa z membrany w narożniku pd.-wsch. (IMG_3943: biała, z jasnozielonym odcieniem, łuki co ~3 m),
    na obrysie OSM w129806028; otwarta od strony toru (szczyt bez membrany), w środku posadzka i regały."""
    g = "stadion_namiot"
    c, a, L, W = _prost(poly); b = np.array([-a[1], a[0]])
    if np.dot(a, C0 - c) < 0: a = -a; b = -b                     # +a: do toru (szczyt otwarty)
    a3, b3 = np.array([a[0], 0, a[1]]), np.array([b[0], 0, b[1]])
    c3 = np.array([c[0], 0, c[1]]); R = W / 2; Hh = R * .95
    prof = [(R * math.cos(f), Hh * math.sin(f)) for f in np.linspace(0, math.pi, 17)]
    n_luk = max(3, int(round(L / 3.0)))
    Pt = lambda s, x, y: c3 + a3 * s + b3 * x + UP * y
    ss = np.linspace(-L / 2, L / 2, n_luk + 1)
    for s in ss:
        for (x0, y0), (x1, y1) in zip(prof, prof[1:]): S.rura(g, "st_luk_namiotu", Pt(s, x0, y0), Pt(s, x1, y1), .09, seg=6)
    for s0, s1 in zip(ss, ss[1:]):
        for (x0, y0), (x1, y1) in zip(prof, prof[1:]):
            nn = nrm(b3 * (x0 + x1) / 2 + UP * (y0 + y1) / 2 * (R / Hh))
            pa, pb, pc, pd = Pt(s0, x0, y0) + nn * .05, Pt(s1, x0, y0) + nn * .05, Pt(s1, x1, y1) + nn * .05, Pt(s0, x1, y1) + nn * .05
            S.quad(g, "st_membrana", pa, pb, pc, pd, kier=nn)
            S.quad(g, "st_membrana_spod", pa - nn * .03, pd - nn * .03, pc - nn * .03, pb - nn * .03, kier=-nn)
    # szczyt zamknięty (od strony przeciwnej do toru): membrana
    s = ss[0]; cen = Pt(s, 0, 0)
    for (x0, y0), (x1, y1) in zip(prof, prof[1:]):
        for kk in (1, -1):
            pts = [cen, Pt(s, x0, y0), Pt(s, x1, y1)] if kk > 0 else [cen, Pt(s, x1, y1), Pt(s, x0, y0)]
            nn = -a3 * kk
            S.tri_list(g, "st_membrana", pts, nn, b3, [(0, 0), (1, 0), (1, 1)], None, [0, 1, 2])
    teren.plaski(S, g, "st_park_posadzka", poly.buffer(0), .06)
    return poly.buffer(.3)


def przejscia_trybun(Z, co=13.0):
    """Klatki (przejścia) prostopadle do bandy co ~13 m po obwodzie, szer. 1,2 m."""
    n = len(Z); P = Polygon([tuple(p) for p in Z]); s = 0.0; nast = co / 2; out = []
    for i in range(n):
        j = (i + 1) % n; L = float(np.linalg.norm(Z[j] - Z[i]))
        if s + L >= nast:
            t = (Z[j] - Z[i]) / L; nn = np.array([t[1], -t[0]])
            if P.contains(Point(*(Z[i] + nn * .3))): nn = -nn
            p = Z[i] + t * (nast - s)
            out.append(LineString([tuple(p + nn * 3), tuple(p + nn * 45)]).buffer(.6, cap_style=2))
            nast += co
        s += L
    return unary_union(out)


def _p3(p, y): return np.array([p[0], y, p[1]])


def _y_prosta(d): return Y_TOR + max(0.0, min(SZ_PROSTA, d)) * NACH_PROSTA      # wysokość toru na prostej, d = odległość od krawężnika


def odcinek_startu(Z):
    """Indeks odcinka bandy (Z[k] → Z[k+1]) na prostej startowej, przez który przechodzi linia startu (szczelina na taśmy)."""
    n = len(Z)
    for k in range(n):
        (v0, w0), (v1, _) = lok(Z[k]), lok(Z[(k + 1) % n])
        if w0 < 0 and min(v0, v1) < START_V <= max(v0, v1) and abs(v1 - v0) < 2.0: return k
    return None


def pole_startowe(S, v0, v1):
    """Nawierzchnia przy linii startu z liniami wyciętymi w siatce (FIM 79.7.1–79.7.2): linia startu 10 cm w poprzek całego
    toru i trzy linie 5 cm cofnięte o 1 m — cztery równe pola startowe. Bielone jak na torze (wapno na żużlu): ten sam skan
    co nawierzchnia, jasna barwa. v0, v1 = zakres zastępowanych odcinków prostej."""
    vb = sorted({float(v0), START_V - 1.0, START_V - .05, START_V + .05, float(v1)})
    db = [0.0]
    for k in (1, 2, 3): db += [SZ_PROSTA * k / 4 - .025, SZ_PROSTA * k / 4 + .025]
    db.append(SZ_PROSTA)
    for a_, b_ in zip(vb, vb[1:]):
        linia = a_ >= START_V - .05 - 1e-9 and b_ <= START_V + .05 + 1e-9
        pola = a_ >= START_V - 1.0 - 1e-9 and b_ <= START_V - .05 + 1e-9
        for j, (d0, d1) in enumerate(zip(db, db[1:])):
            m = "st_linia_startu" if linia or (pola and j % 2 == 1) else "st_zuzel"
            pts = [_p3(L2(v, -BW - d), _y_prosta(d)) for v, d in ((a_, d0), (b_, d0), (b_, d1), (a_, d1))]
            S.quad("stadion_tor", m, *pts, uv_o=np.zeros(3), t=np.array([1., 0, 0]), kier=UP)


def maszyna_startowa(S, Z, yz, k_szcz):
    """Maszyna startowa na linii startu (FIM 79.7.3). Części stałe → grupa stadion_start; taśmy z suwakami → osobna grupa
    stadion_tasma (w grze podnosi je BraxZuzelStart). Banda ma na linii startu szczelinę 6 cm na taśmy."""
    g, gt = "stadion_start", "stadion_tasma"
    A = np.array([OS_A[0], 0.0, OS_A[1]]); Bz = np.array([-OS_B[0], 0.0, -OS_B[1]])       # A: kierunek jazdy; Bz: od murawy w stronę bandy
    d_in = -SLUPEK_OD_KRAW; d_out = SZ_PROSTA + BANDA_GR + SLUPEK_ZA_BANDA
    Pin, Pout = L2(START_V, -BW - d_in), L2(START_V, -BW - d_out)
    y_in, y_out = Y_TOR + SLUPEK_START_H, _y_prosta(SZ_PROSTA) + SLUPEK_START_H
    S.rura(g, "st_maszt_bialy", _p3(Pin, Y_MURAWA), _p3(Pin, y_in), .045, seg=8, kapsle=True)
    S.rura(g, "st_maszt_bialy", _p3(Pout, 0.0), _p3(Pout, y_out), .045, seg=8, kapsle=True)
    for P_, y_ in ((Pin, y_in), (Pout, y_out)):                                     # bloczek z gumą naciągającą na szczycie słupka
        S.box(g, "st_lampa_obud", _p3(P_, y_ - .02) - A * .08 - Bz * .08, A, UP, Bz, .16, .14, .16)
    # poduszka osłaniająca słupek na murawie: 60 × 60 cm, 2 m wysokości
    S.box(g, "st_banda_dmuch_b", _p3(Pin, Y_MURAWA) - A * .30 - Bz * .30, A, UP, Bz, .60, 2.0, .60)
    # banda: dwa wypełnienia po bokach szczeliny (odcinek k_szcz jest pominięty w banda())
    if k_szcz is not None:
        n = len(Z); k1 = (k_szcz + 1) % n
        for k, zn in ((k_szcz, 1.0), (k1, -1.0)):
            v_k, _ = lok(Z[k]); dl = abs(START_V - v_k) - .03
            if dl <= .01: continue
            kier = A * (1.0 if START_V > v_k else -1.0)
            S.box("stadion_banda", kolor_bandy(Z, k_szcz), _p3(Z[k], Y_MURAWA - .02), kier, UP, Bz, dl, yz[k] + BANDA_H - (Y_MURAWA - .02), BANDA_GR, bez=("-x",))
    # taśmy: od poduszki przy słupku na murawie do suwaka na słupku za bandą; biegną równolegle do nawierzchni (prosta ma 4 % spadku)
    d0, d1 = d_in + .30, d_out - .05
    for nr in (0, 1):
        h = TASMA_DOL + nr * TASMA_ODSTEP
        a = _p3(L2(START_V, -BW - d0), Y_TOR + d0 * NACH_PROSTA + h); b = _p3(L2(START_V, -BW - d1), Y_TOR + d1 * NACH_PROSTA + h)
        ex = nrm(b - a); ey = nrm(UP - ex * float(np.dot(UP, ex))); ez = np.cross(ex, ey)
        S.box(gt, "st_tasma", a - ey * (TASMA_SZER / 2) - ez * .002, ex, ey, ez, float(np.linalg.norm(b - a)), TASMA_SZER, .004)
        # ramię suwaka przy słupku na murawie (w dole schowane w poduszce) i zaczep przy słupku za bandą
        S.rura(gt, "st_lampa_obud", _p3(Pin, a[1]), a, .012, seg=5)
        S.rura(gt, "st_lampa_obud", b, _p3(Pout, b[1]), .012, seg=5)
    for P_, d_ in ((Pin, d_in), (Pout, d_out)):                                     # suwaki na słupkach (obejmują obie taśmy)
        yd = Y_TOR + d_ * NACH_PROSTA + TASMA_DOL - .05
        S.box(gt, "st_lampa_obud", _p3(P_, yd) - A * .06 - Bz * .06, A, UP, Bz, .12, TASMA_ODSTEP + .10, .12)
    return {"slupki_m": SLUPEK_START_H, "tasm": 2, "dolna_tasma_nad_torem_m": TASMA_DOL, "podniesienie_m": TASMA_PODNIESIENIE,
            "slupek_od_krawężnika_m": SLUPEK_OD_KRAW, "slupek_za_banda_m": SLUPEK_ZA_BANDA, "dlugosc_tasmy_m": round(d1 - d0, 2)}


def _lampa(S, c, kier, mat, r=.10):
    """Lampa sygnałowa: ciemna obudowa z daszkiem i okrągły klosz zwrócony w stronę `kier`."""
    g = "stadion_sygnaly"; k = nrm(kier); bok = nrm(np.cross(UP, k)); gora = np.cross(k, bok)
    S.box(g, "st_lampa_obud", c - bok * .14 - gora * .14 - k * .16, bok, gora, k, .28, .28, .16)
    S.box(g, "st_lampa_obud", c - bok * .14 + gora * .14 - k * .0, bok, gora, k, .28, .015, .14)          # daszek nad kloszem
    S.rura(g, mat, c, c + k * .025, r, seg=12, kapsle=True)


def sygnaly(S, Z, yz, pomin):
    """Światła wg FIM 79.7.5: zielone startu 12 m przed linią startu (widoczne dla zawodników pod taśmą) i 10 m za nią,
    pomarańczowe przy maszynie startowej, sześć czerwonych (przerwanie biegu) za bandą dookoła toru, wieża świateł
    wykluczenia na murawie przy starcie. Zapala je w grze BraxZuzelStart (emisja materiałów st_swiatlo_* / st_wykl_*)."""
    g = "stadion_sygnaly"; A = np.array([OS_A[0], 0.0, OS_A[1]]); Bz = np.array([-OS_B[0], 0.0, -OS_B[1]])
    d_out = SZ_PROSTA + BANDA_GR + SLUPEK_ZA_BANDA; y_t = _y_prosta(SZ_PROSTA)
    def slupek(p2, y0, y1): S.rura(g, "st_maszt_bialy", _p3(p2, y0), _p3(p2, y1), .04, seg=8, kapsle=True)
    # zielone: przed linią startu (zwrócone do zawodników) i za nią (do kierownika startu)
    for v, kier in ((START_V + 12.0, -A * .9 - Bz * .45), (START_V - 10.0, A * .9 - Bz * .45)):
        p2 = L2(v, -BW - d_out); slupek(p2, 0.0, y_t + 2.75)
        _lampa(S, _p3(p2, y_t + 2.55) + nrm(kier) * .05, kier, "st_swiatlo_zielone")
    # pomarańczowe (wezwanie na start) przy słupku maszyny startowej
    p2 = L2(START_V - 1.6, -BW - d_out); slupek(p2, 0.0, y_t + 2.35)
    _lampa(S, _p3(p2, y_t + 2.15) - Bz * .05, -Bz, "st_swiatlo_zolte")
    # czerwone: sześć dookoła toru, 60 cm za bandą, zwrócone do nadjeżdżających
    n = len(Z); P = Polygon([tuple(p) for p in Z]); czerw = 0
    for i in range(n // 12, n, n // 6):
        if any(abs(((i - k + n // 2) % n) - n // 2) < 8 for k in pomin): i = (i + 16) % n
        t = Z[(i + 1) % n] - Z[i - 1]; t = t / np.linalg.norm(t); nn = np.array([t[1], -t[0]])
        if P.contains(Point(*(Z[i] + nn * .3))): nn = -nn
        p2 = Z[i] + nn * (BANDA_GR + SLUPEK_ZA_BANDA); slupek(p2, 0.0, yz[i] + 2.75)
        kier = -np.array([t[0], 0.0, t[1]]) * .8 - np.array([nn[0], 0.0, nn[1]]) * .6
        _lampa(S, _p3(p2, yz[i] + 2.55) + nrm(kier) * .05, kier, "st_swiatlo_czerwone"); czerw += 1
    # wieża świateł wykluczenia: na murawie 3 m od krawężnika, 6 m za linią startu, zwrócona do prostej startowej
    p2 = L2(START_V + 6.0, -BW + 3.0); slupek(p2, Y_MURAWA, Y_MURAWA + 2.5)
    for k, kol in enumerate(KOLORY_WYKLUCZEN):
        _lampa(S, _p3(p2, Y_MURAWA + 2.3 - k * .34) + Bz * .05, Bz, "st_wykl_" + kol, r=.09)
    return {"zielone": 2, "pomaranczowe": 1, "czerwone": czerw, "wykluczenia": len(KOLORY_WYKLUCZEN)}


def miniżużel(S, poly):
    """Miniżużel (OSM w1159341968, IMG_3943 pn.-wsch.): obrys OSM = murawa, tor 5 m, niska banda 0,8 m."""
    c, a, L, W = _prost(poly)
    b = np.array([-a[1], a[0]]); R = W / 2; hs = max(0.0, L / 2 - R)
    pts = []
    for t in np.linspace(-math.pi / 2, math.pi / 2, 40, endpoint=False): pts.append(c + a * (hs + R * math.cos(t)) + b * R * math.sin(t))
    for t in np.linspace(math.pi / 2, 3 * math.pi / 2, 40, endpoint=False): pts.append(c + a * (-hs + R * math.cos(t)) + b * R * math.sin(t))
    In = Polygon([tuple(p) for p in pts])
    if not In.exterior.is_ccw: In = Polygon(list(In.exterior.coords)[::-1])
    Out = In.buffer(5.0, 32)
    g = "stadion_mini"
    teren.plaski(S, g, "st_murawa", In.buffer(-.3), Y_MURAWA)
    teren.plaski(S, g, "st_kraweznik", In.difference(In.buffer(-.3)), Y_KRAW)
    teren.plaski(S, g, "st_zuzel", Out.difference(In), Y_TOR)
    B = Out.buffer(.12, 32).difference(Out)
    teren.plaski(S, g, "st_banda_tyl", B, Y_TOR + .8)
    teren.boki(S, g, "st_banda_biala", B, Y_TOR + .8, 0.0)
    return Out.buffer(3.0, 16), Out


def _prost(poly):
    r = list(poly.minimum_rotated_rectangle.exterior.coords)[:4]
    e1 = np.subtract(r[1], r[0]); e2 = np.subtract(r[2], r[1])
    if np.linalg.norm(e1) < np.linalg.norm(e2): e1, e2 = e2, e1
    return np.mean(r, axis=0), e1 / np.linalg.norm(e1), float(np.linalg.norm(e1)), float(np.linalg.norm(e2))


def ogrodzenie(S, linia, kolor_fn, h=2.2, przes=2.5):
    """Ogrodzenie z paneli prętowych (IMG_3945): słupki co 2,5 m, ramy i pręty co 0,2 m; kolor panelu z kolor_fn(i, p)."""
    g = "stadion_plot"; L = linia.length; n = max(1, int(round(L / przes)))
    for k in range(n):
        p0 = np.array(linia.interpolate(k * L / n).coords[0]); p1 = np.array(linia.interpolate((k + 1) * L / n).coords[0])
        m = kolor_fn(k, (p0 + p1) / 2)
        if m is None: continue
        a = np.array([p0[0], 0, p0[1]]); b = np.array([p1[0], 0, p1[1]]); t = b - a; Lp = float(np.linalg.norm(t)); t = t / Lp
        nn = np.cross(t, UP)
        S.box(g, m, a - t * .04 - nn * .04, t, UP, nn, .08, h + .1, .08)
        for y in (.12, h - .05): S.box(g, m, a + UP * y - nn * .02, t, UP, nn, Lp, .05, .04)
        for u in np.arange(.2, Lp - .1, .2): S.box(g, m, a + t * u + UP * .12 - nn * .01, t, UP, nn, .02, h - .17, .02, bez=("-y", "+y"))


# ----------------------------------------------------------------------------------------------------------------------


OSM_NAMIOT = "w129806028"                  # hala łukowa z membrany w narożniku pd.-wsch. (IMG_3943)
OSM_LASY = ("w128527112", "w129986308")    # OSM landuse=forest przy stadionie (pn.-zach. i pd.-zach.)
PRZEDPOLA_PM = []                          # plac przed garażami parku maszyn (osiedle.PRZEDPOLA)
ZIELEN = []                                # drzewa wokół stadionu (x, z, rodzaj) → osiedle.ZIELEN_EXTRA


def _obszar(vw):
    return Polygon([tuple(L2(v, w)) for v, w in vw])


def _hash(*a):
    h = 2166136261
    for x in a:
        h = ((h ^ (int(x) & 0xffffffff)) * 16777619) & 0xffffffff
    return h / 4294967295.0


MIASTO = "BYDGOSZCZ"
SEKTOR, SRODEK_B = 9.55, 15.4
# Po jednym znaku na sektor, widziane od trybuny głównej. Rzędy od góry.
LITERY_B = {
    "B": (30, 17, 17, 30, 17, 17, 30), "Y": (17, 17, 10, 4, 4, 4, 4),
    "D": (30, 17, 17, 17, 17, 17, 30), "G": (15, 16, 16, 23, 17, 17, 15),
    "O": (14, 17, 17, 17, 17, 17, 14), "S": (15, 16, 16, 14, 1, 1, 30),
    "Z": (31, 1, 2, 4, 8, 16, 31), "C": (15, 16, 16, 16, 16, 16, 15),
}


def _kol_wschod(k, i, c):
    v, _ = lok(c)
    sektor = int(math.floor((v - SRODEK_B) / SEKTOR + 4.5))
    x = int(math.floor((v - SRODEK_B - (sektor - 4) * SEKTOR) / 1.47 + 2.5))
    if 9 <= k <= 15 and 0 <= sektor < len(MIASTO) and 0 <= x < 5:
        if LITERY_B[MIASTO[sektor]][15 - k] & (16 >> x): return "st_krzeslo_biale"
    if k in (1, 2) or (k in (3, 4) and _hash(k, i, 7) < .28): return "st_krzeslo_biale"
    return "st_krzeslo_czerw"


def _kol_pn(k, i, c):
    v, w = lok(c)
    if w < 0 and v > -60: return ("st_krzeslo_biale", "st_krzeslo_szare")[(i // 6) % 2]      # obok trybuny głównej (IMG_3942)
    return ("st_krzeslo_nieb", "st_krzeslo_szare")[(i // 9) % 2]


def _kol_pd_wsch(k, i, c):
    return "st_krzeslo_nieb" if k <= 2 else ("st_krzeslo_roz" if k <= 6 else ("st_krzeslo_biale", "st_krzeslo_szare")[(i // 3) % 2])


def _kol_pld(k, i, c):
    v, _ = lok(c)
    if v > 96: return ("st_krzeslo_biale", "st_krzeslo_szare", "st_krzeslo_bordo")[(i // 5) % 3]   # szczyt łuku (IMG_3943)
    if lok(c)[1] < 0 and v < 52: return ("st_krzeslo_biale", "st_krzeslo_szare")[(i // 6) % 2]    # obok trybuny głównej (IMG_3942)
    return "st_krzeslo_bordo" if k <= 4 else "st_krzeslo_nieb"


def drzewa_wokol(d, zakaz, T):
    """Drzewa wokół stadionu (IMG_3943: gęste liściaste od południa, pd.-zach. i za łukiem północnym, pojedyncze iglaste)
    — w lasach OSM i w pasie 16 m za obrysem stadionu, poza budynkami, ulicami, placami i trybunami."""
    out = []
    STAD = Polygon(T[OSM_STADION]["linia"]).buffer(0)
    pas = STAD.buffer(16.0).difference(STAD)
    sektory = unary_union([_obszar(((30, -140), (160, -140), (160, 140), (30, 140))),          # południe
                           _obszar(((-160, -140), (-60, -140), (-60, 140), (-160, 140))),      # północ
                           _obszar(((20, -140), (30, -140), (30, -40), (20, -40)))])           # pd.-zach.
    lasy = unary_union([Polygon(T[k]["linia"]).buffer(0) for k in OSM_LASY if k in T])
    obsz = unary_union([pas.intersection(sektory), lasy]).intersection(teren.OKNO).difference(zakaz)
    x0, z0, x1, z1 = obsz.bounds
    for xi, x in enumerate(np.arange(x0, x1, 7.0)):
        for zi, z in enumerate(np.arange(z0, z1, 7.0)):
            px = x + (_hash(xi, zi, 1) - .5) * 4.0; pz = z + (_hash(xi, zi, 2) - .5) * 4.0
            if not obsz.contains(Point(px, pz)): continue
            r = _hash(xi, zi, 3); rodz = "duze" if r < .55 else ("srednie" if r < .9 else "iglaste")
            out.append((round(float(px), 2), round(float(pz), 2), rodz))
    return out


def zbuduj(d):
    """Cały stadion. Zwraca (Siatka, opis, obrysy do MODELE, wyłączenia nawierzchni osiedla, plac z kostki)."""
    T = {t["osm"]: t for t in d["tereny"]}; B = {b["osm"]: b for b in d["budynki"]}
    if OSM_STADION not in T: return None
    SWIATLA_STADIONU.clear()
    ZUZEL_MOTORY.clear()
    ZUZEL_KASKI.clear()
    GLOSNIKI.clear()
    S = Siatka(); opis = {"zrodla": "OSM w181838623, w1159341967, trybuny w128527111/w128463611/w128527110, hala w129806028; "
                                    "ZDJ IMG_3941–3945; internet: trybuna B 2,5 tys. miejsc z parkiem maszyn (boksy i garaże) pod spodem",
                          "tor": {"dl_wewn_m": 0, "szer_prosta": SZ_PROSTA, "szer_luk": SZ_LUK, "nach_prosta": NACH_PROSTA, "nach_luk": NACH_LUK}}
    STAD = Polygon(T[OSM_STADION]["linia"]).buffer(0)
    W, Z, yz, start = tor(S)
    opis["tor"]["dl_wewn_m"] = round(Polygon([tuple(p) for p in W]).length, 1)
    opis["tor"]["dl_pomiarowa_m"] = round(Polygon(W).buffer(1., 64).length, 2)
    # brama wyjazdu na tor: koniec prostej wschodniej przy łuku pd. (IMG_3943: żółty koniec bandy przy trybunie B)
    BRAMA_P = np.array(L2(HS + 9.0, BW + 16.0))
    i0 = int(np.argmin(np.linalg.norm(Z - BRAMA_P, axis=1))); brama = set(); n = len(Z)
    for kier_ in (1, -1):
        s_ = 0.0; k = i0
        while s_ < 2.6:
            brama.add(k % n); k2 = (k + kier_) % n; s_ += float(np.linalg.norm(Z[k2] - Z[k % n])); k = k2
    k_szcz = odcinek_startu(Z)                 # szczelina w bandzie na taśmy maszyny startowej
    brama_wjazd = set(brama)
    if k_szcz is not None: brama.add(k_szcz)
    O = banda(S, Z, yz, brama)
    opis["banda_dmuchana_odcinkow"] = banda_dmuchana(S, Z, yz, brama)
    murawa(S, W)
    opis["maszyna_startowa"] = maszyna_startowa(S, Z, yz, k_szcz)
    opis["sygnalizacja"] = sygnaly(S, Z, yz, brama_wjazd | ({k_szcz} if k_szcz is not None else set()))
    ZUZEL_TOR.clear()
    ZUZEL_TOR.append([round(float(C0[0]), 3), round(float(C0[1]), 3), round(float(OS_A[0]), 6), round(float(OS_A[1]), 6), HS, AE, BW, SZ_PROSTA, SZ_LUK,
                      Y_TOR, START_V, TASMA_PODNIESIENIE])
    BP = Polygon([tuple(p) for p in O])
    przej = przejscia_trybun(O)
    tryb = []
    przejscia_glownej = Polygon()
    # trybuna główna (zachód)
    if OSM_TRYB_GL in B:
        opis["trybuna_glowna"] = trybuna_glowna(S, B[OSM_TRYB_GL]["poly"], BP, B); tryb.append(B[OSM_TRYB_GL]["poly"])
        granice = [lok(x)[0] for x in tryb[0].exterior.coords]
        v0, v1 = min(granice), max(granice)
        przejscia_glownej = unary_union([_obszar(((a,-95),(b,-95),(b,-55.9),(a,-55.9)))
                                           for a,b in ((v0-6.,v0), (v1,v1+6.))])
    # w128463611: łuk północny z odcinkiem zachodnim, trybuna wschodnia (B) z garażami, mała trybuna pd.-wsch.
    GAR = Polygon(); PRZEDPOLA_PM.clear()
    if OSM_TRYB_PN in B:
        PN = B[OSM_TRYB_PN]["poly"]; tryb.append(PN)
        E_reg = _obszar(((-31, 0), (62, 0), (62, 130), (-31, 130))); SE_reg = _obszar(((62, 0), (150, 0), (150, 130), (62, 130)))
        east = PN.intersection(E_reg).buffer(0); se = PN.intersection(SE_reg).buffer(0); north = PN.difference(E_reg).difference(SE_reg).buffer(0)
        ws_ = [lok(p)[1] for p in east.exterior.coords] if east.geom_type == "Polygon" else [69.3]
        w_tyl = max(ws_) - .1
        GAR, n_gar = garaze(S, "wschodnia", -27.0, 58.0, 56.1, 62.3)
        opis["park_maszyn"] = {"boksow": n_gar, "otwartych": len(ZUZEL_MOTORY), "stanowiska_z_lawka": len(ZUZEL_MOTORY), "miejsce": "pod trybuną wschodnią (B), bramy i aleja serwisowa od strony toru"}
        PRZEDPOLA_PM.append((np.array(L2(-31.0, w_tyl + .1)), np.array(L2(62.0, w_tyl + .1)), np.array(OS_B), 26.0, "plac_beton"))
        Fe = front_trybuny(east, BP); ln_e = max(_linie(Fe), key=lambda l: l.length)
        # Przejścia trafiają pomiędzy litery i na osie wejść.
        przej_e, kor_e = korytarze(Fe, [ln_e.project(Point(L2(SRODEK_B + (i - 4.5) * SEKTOR, 56.5))) for i in range(10)])
        wej_e = [(p, t, (nn if np.dot(nn, np.array(L2(0, 90)) - p) > 0 else -nn), 6, 8, "st_beton_trybuny") for (p, t, nn) in kor_e]
        styl_e = {"y0": 3.55, "rise": .40, "rzedow_max": 30, "strop": 3.45, "kol": _kol_wschod,
                  "front": lambda p: "st_front_szary", "porecz": "st_porecz_szara"}
        opis["trybuna_wschodnia"] = trybuna(S, "wschodnia", east, BP, styl_e, przejscia=przej_e, pod=GAR.buffer(.18, join_style=2), wejscia=wej_e)
        opis["trybuna_wschodnia"]["napis"] = MIASTO
        hE = opis["trybuna_wschodnia"]["wys_m"]
        balustrada(S, "stadion_wschodnia", "st_porecz_ciemna", LineString([tuple(L2(-30.0, w_tyl - .3)), tuple(L2(61.0, w_tyl - .3))]),
                   lambda q: hE + .55, h=1.1, krok=1.8)
        opis["trybuna_wschodnia"].pop("front", None)
        styl_se = {"y0": .5, "rise": .38, "rzedow_max": 24, "kol": _kol_pd_wsch, "front": lambda p: "st_front_szary", "porecz": None}
        opis["trybuna_pd_wsch"] = trybuna(S, "pd_wsch", se, BP, styl_se, przejscia=przej); opis["trybuna_pd_wsch"].pop("front", None)
        # Przejście z placu za trybuną B. W starym obrysie zamykał je ostatni rząd.
        furtka = _obszar(((-35.85,59),(-30.99,59),(-30.99,77),(-35.85,77)))
        north = north.difference(furtka)
        tryb[-1] = PN.difference(furtka)
        styl_n = {"dojscia": przejscia_glownej, "y0": .45, "rise": .34, "rzedow_max": 22, "kol": _kol_pn, "front": lambda p: "st_front_szary", "porecz": None}
        opis["trybuna_pn"] = trybuna(S, "pn", north, BP, styl_n, przejscia=przej); opis["trybuna_pn"].pop("front", None)
    if OSM_TRYB_PLD in B:
        P = B[OSM_TRYB_PLD]["poly"]; tryb.append(P)
        styl_s = {"dojscia": przejscia_glownej, "y0": .45, "rise": .34, "rzedow_max": 22, "kol": _kol_pld, "front": lambda p: "st_front_szary", "porecz": None}
        op = trybuna(S, "pld", P, BP, styl_s, przejscia=przej)
        # płot z brązowych prętów u stóp łuku południowego (IMG_3943), 2,5 m przed trybuną
        for ln in _linie(op.pop("front")):
            pts = []
            for x, z in ln.coords:
                q = np.array(BP.exterior.interpolate(BP.exterior.project(Point(x, z))).coords[0]); p = np.array([x, z])
                pts.append(tuple(p + nrm2(q - p) * 2.5))
            if len(pts) > 1 and LineString(pts).length > 3: ogrodzenie(S, LineString(pts), lambda k, p: "st_plot_braz", h=1.1, przes=2.0)
        opis["trybuna_pld"] = op
    TR = unary_union(tryb).difference(przejscia_glownej)
    # hala łukowa
    NAM = Polygon()
    if OSM_NAMIOT in B:
        NAM = namiot(S, B[OSM_NAMIOT]["poly"]); opis["hala_lukowa"] = {"osm": OSM_NAMIOT, "m2": round(B[OSM_NAMIOT]["poly"].area)}
    # maszty (sześć — decyzja o budowie 21.02.2025; położenia z IMG_3943)
    maszty = []
    for (v, w) in ((93.0, 0.0), (-117.5, 4.0), (64.0, 78.0), (-52.0, 76.0), (40.0, -92.0), (-44.0, -96.0)):
        p = np.array(L2(v, w))
        for _ in range(15):
            if not TR.buffer(1.5).contains(Point(*p)) and not NAM.contains(Point(*p)) and not GAR.buffer(1.0).contains(Point(*p)): break
            p = p + nrm2(p - C0) * 2.0
        maszt(S, p, C0); maszty.append(p)
        # 10.12 (właściciel 04:53: „na tor żużlowy… dać jakieś głośniki, żeby jakiś komentator był później”): kolumna BRAXHORN AUDIO
        # THUNDER XL na wysięgniku maszu, 8 m nad ziemią, przodem do środka toru, pochylona 12° w dół (BraxR1Glosniki, paczka
        # bydgoszcz_glosniki); uchwyt z dwóch obejm na maszcie i ramienia z rury
        d_ = np.array([C0[0] - p[0], C0[1] - p[1]]); d_ = d_ / np.linalg.norm(d_); r8 = .55 - .27 * 8.0 / 30.0
        q_ = p + d_ * (r8 + .42)
        GLOSNIKI.append(["thunder_xl", round(float(q_[0]), 2), 8.0, round(float(q_[1]), 2), round(float(d_[0]), 4), round(float(d_[1]), 4), 12.0, 1, "tor"])
        b3 = np.array([p[0], 0.0, p[1]]); d3 = np.array([d_[0], 0.0, d_[1]])
        for yy in (8.35, 9.25):
            S.rura("stadion_maszty", "st_porecz_ciemna", b3 + UP * yy + d3 * (r8 - .02), b3 + UP * yy + d3 * (r8 + .16), .035, seg=6)
    opis["masztow"] = len(maszty)
    opis["glosnikow_na_masztach"] = len(maszty)
    # podłoże: pas ziemi 4 m za bandą, od południa droga 7 m, plac z ziemi w narożniku pd.-wsch. (pojazdy, IMG_3943);
    # droga do bramy toru
    POD = STAD.difference(BP).difference(TR).difference(NAM).difference(GAR)
    if not GAR.is_empty: POD = droga_boksow(S, Z, yz, brama_wjazd, POD)
    plac_pdw = _obszar(((40, 20), (128, 20), (128, 80), (40, 80)))
    bz = [Z[k] for k in sorted(brama_wjazd)]; gm = np.mean(bz, axis=0) if bz else BRAMA_P
    DR = LineString([tuple(gm), tuple(L2(HS + 16.0, BW + 30.0)), tuple(L2(HS + 26.0, w_tyl + 6.0 if OSM_TRYB_PN in B else 76.0))]).buffer(3.0, 8)
    ZIEMIA = unary_union([BP.buffer(4.0, 24).difference(BP), BP.buffer(7.0, 24).difference(BP).intersection(_obszar(((30, -60), (140, -60), (140, 60), (30, 60)))),
                          plac_pdw, DR]).intersection(POD)
    teren.plaski(S, "stadion_podloze", "st_pas_ziemia", ZIEMIA, Y_MURAWA - .02)
    teren.plaski(S, "stadion_podloze", "trawa", POD.difference(ZIEMIA), Y_MURAWA)
    # miniżużel
    mini = None
    if OSM_MINI in T:
        mini, mini_tor = miniżużel(S, Polygon(T[OSM_MINI]["linia"]).buffer(0))
        teren.plaski(S, "stadion_mini", "trawa", mini.difference(mini_tor.buffer(.12, 32)), Y_MURAWA)
        opis["minizuzel"] = {"dl_m": round(mini_tor.length, 1)}
    # ogrodzenie po obrysie stadionu od zachodu (IMG_3945: niebieskie panele, przy wejściach żółte)
    obw = STAD.exterior.difference(TR.buffer(2.0)).difference(NAM.buffer(1.0))
    wejscie = opis.get("trybuna_glowna", {}).get("wejscie", {})
    def kolor(k, p):
        v, w = lok(p)
        if wejscie and abs(v - wejscie["os_v"]) < 3.1: return None
        if w > -30 or przejscia_glownej.buffer(1.4).contains(Point(*p)): return None
        if abs(v - 30) < 2.2 or abs(v + 34) < 2.2: return None
        if abs(v - 30) < 7 or abs(v + 34) < 7: return "st_plot_zolty"
        return "st_plot_nieb"
    n_plot = 0
    for ln in getattr(obw, "geoms", [obw]):
        if ln.geom_type == "LineString" and ln.length > 3: ogrodzenie(S, ln, kolor); n_plot += 1
    opis["ogrodzenie_odcinkow"] = n_plot
    PLAC = Polygon()
    if OSM_TRYB_GL in B:
        vs = [lok(p)[0] for p in B[OSM_TRYB_GL]["poly"].exterior.coords]; wt = min(lok(p)[1] for p in B[OSM_TRYB_GL]["poly"].exterior.coords)
        v0_, v1_ = min(vs) - 3, max(vs) + 3; vm = (v0_ + v1_) / 2
        vm = wejscie["os_v"]
        # Widok od Sportowej. Przerwa w obu ogrodzeniach, otwarte bramki
        # przed trybuną główną. Dochodzi się do schodów z obu stron bryły klubu.
        for a,b in ((v0_,vm-3.6),(vm+3.6,v1_)):
            ogrodzenie(S,LineString([L2(a,wt-8),L2(b,wt-8)]),
                       lambda k,p: "st_plot_zolty" if abs(lok(p)[0]-vm)<7 else
                       ("st_wejscie_czerw" if k%3==0 else "st_porecz_biala"))
        for v in (-3.55,-1.85,1.85,3.55):
            a,b = _p3(L2(vm+v,wt-8),0), _p3(L2(vm+v,wt-14),0)
            S.rura("stadion_plot","st_wejscie_czerw",a,a+UP*2.48,.115,seg=8,kapsle=True)
            for j in range(3):
                c = a+(b-a)*(j+1)/3
                S.rura("stadion_plot","st_wejscie_czerw",c,c+UP,.048)
            for h in (.45,1.): S.rura("stadion_plot","st_porecz_biala",a+UP*h,b+UP*h,.05)
        # Otwarte środkowe przejście i dwa boczne kołowrotki w linii ogrodzenia.
        # Ramiona skrajnych mechanizmów pozostają za poręczami środkowego pasa.
        g = "stadion_plot"
        a3 = np.array([OS_A[0],0,OS_A[1]])
        b3 = np.array([OS_B[0],0,OS_B[1]])
        P = lambda x, z, y: _p3(L2(vm+x,wt+z),y)
        for j in (-1,1):
            x = j * 3.33
            S.box(g,"st_park_stal",P(x-.16,-8.36,.15),a3,UP,b3,.32,1.025,.72)
            S.box(g,"st_porecz_biala",P(x-.17,-8.37,1.175),a3,UP,b3,.34,.045,.74)
            S.box(g,"st_rama",P(x-.11,-8.17,1.22),a3,UP,b3,.22,.035,.34)
            p = P(x-j*.17,-8.,.91)
            S.rura(g,"st_park_stal",p,p-j*a3*.16,.13,seg=12,kapsle=True)
            for k in range(3):
                kat = 2*math.pi*k/3
                S.rura(g,"st_park_stal",p-j*a3*.16,p-j*a3*.78+(b3*math.sin(kat)+UP*math.cos(kat))*.31,.026,seg=8,kapsle=True)
        for x in (-3.55,-1.85,1.85,3.55):
            S.rura(g,"st_wejscie_czerw",P(x,-8,2.46),P(x,-8,2.66),.115,seg=8)
        S.box(g,"st_rama",P(-3.7,-8.28,2.64),a3,UP,b3,7.4,.36,.56)
        S.box(g,"st_wejscie_czerw",P(-3.7,-8.30,2.93),a3,UP,b3,7.4,.09,.60)
        for x in (-2.7,0,2.7):
            S.box(g,"lampa",P(x-.54,-8.1,2.614),a3,UP,b3,1.08,.026,.20)
            oswietlenie(P(x,-8,2.5),.76,3.4)
        PLAC = Polygon([tuple(L2(v, w)) for v, w in ((v0_ - 8, wt - 22), (v1_ + 8, wt - 22), (v1_ + 8, wt), (v0_ - 8, wt))])
    # drzewa
    zakaz = [TR.buffer(2.0), BP.buffer(6.0), NAM.buffer(3.0), PLAC.buffer(2.0), STAD.buffer(1.5)]
    zakaz += [b["poly"].buffer(3.0) for b in d["budynki"]]
    szer_ = {"footway": 1.8, "path": 1.5, "steps": 1.5, "pedestrian": 3.0, "cycleway": 1.8, "service": 3.5, "track": 2.5,
             "raceway": 2.0, "living_street": 4.0, "residential": 5.5}
    zakaz += [LineString(u["linia"]).buffer(szer_.get(u.get("klasa"), 6.5)) for u in d["ulice"] if len(u["linia"]) > 1]
    zakaz += [Polygon(t["linia"]).buffer(1.0) for t in d["tereny"] if t.get("rodzaj") in ("parking", "pitch") and len(t["linia"]) > 2]
    if PRZEDPOLA_PM:
        A_, B_, n_, mk, _ = PRZEDPOLA_PM[0]
        zakaz.append(Polygon([tuple(A_), tuple(B_), tuple(B_ + n_ * mk), tuple(A_ + n_ * mk)]))
    if mini is not None: zakaz.append(mini.buffer(3.0))
    ZIELEN.clear(); ZIELEN.extend(drzewa_wokol(d, unary_union(zakaz), T))
    opis["drzew_wokol"] = len(ZIELEN)
    obrysy = [STAD, NAM] + ([mini] if mini is not None else [])
    wyl = unary_union(obrysy)
    return S, opis, obrysy, wyl, PLAC.difference(STAD)
