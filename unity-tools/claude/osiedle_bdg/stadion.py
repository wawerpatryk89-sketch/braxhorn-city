#!/usr/bin/env python3
"""MIASTO R1 — STADION ŻUŻLOWY przy ul. Sportowej 2 (Stadion Polonii, OSM w181838623), osiedle_bdg.

Właściciel 7.12 18:18: „Tam musisz zrobić tor żużlowy… Tekstury tak samo, wszystko ma być ładnie. Park maszyn ma być,
wszystko. Mam motory, potem ci dam.”; 18:19: „plan tego toru… zobacz na internecie”; 8.12 03:02: „zabierz się za ten stadion”.

Źródła (dokument projektu MIASTO-R1-TOR-ZUZLOWY-PLAN-07-12):
  * OSM (ODbL): wewnętrzna krawędź toru w1159341967 (348,4 m — długość toru 348 m), boisko w128463324, trybuny
    w128527111 (główna, zachód), w128463611 (łuk północny + prosta wschodnia), w128527110 (łuk południowy),
    miniżużel w1159341968, obrys stadionu w181838623;
  * zdjęcia właściciela (paczka braxhorn-zdjecia-bydgoszcz-07): IMG_3943 z drona (owal z brązowego żużla, murawa z
    bramkami, kryta trybuna główna z zielonymi krzesełkami, biało-czerwona trybuna wschodnia, łuki niebiesko-szare,
    biało-czerwone maszty z koroną lamp, park maszyn przy łuku pd.-wsch., miniżużel na pn.-wsch.), IMG_3941/3942
    (trybuna główna: zielone krzesełka, czerwone klatki wejść, przeszklony pawilon nad rzędami, dach z kratownicy,
    biały krawężnik, banda), IMG_3945 (od parkingu: jasny budynek klubowy z przeszkloną kawiarnią pod kratownicą
    w kolorze morskim, ogrodzenie z niebieskich i żółtych paneli z prętów, plac z szarej kostki);
  * geometria (torun.pl, Motoarena): szerokość 12 m na prostych, do 18 m na łukach; nachylenie 4 % na prostych,
    6–7 % na łukach. Tu: 13 m → 17 m, 4 % → 6,5 % (zewnętrzna krawędź do ~1,1 m nad wewnętrzną).

Kształt toru: proste ±33 m od środka, łuki eliptyczne 31 × 38 m (dopasowanie do 25 węzłów OSM: RMS 0,8 m, obwód 349 m).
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
PRZEDPOLA_PM = []           # plac z betonu przed boksami parku maszyn (osiedle.PRZEDPOLA)                    # budynek za łukiem pd.-wsch. — park maszyn
# kształt toru (dopasowanie do OSM w1159341967, patrz wyżej)
C0 = np.array([-631.857, 199.947]); OS_A = np.array([0.040682, -0.999172]); OS_B = np.array([-OS_A[1], OS_A[0]])
HS, AE, BW = 33.0, 31.0, 37.96
SZ_PROSTA, SZ_LUK = 13.0, 17.0            # szerokość toru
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
    f = min(1.0, max(0.0, (abs(v) - HS + 4.0) / (AE + 4.0)))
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
    _pas(S, "stadion_tor", "st_zuzel", W, Z, Y_TOR, yz, mats=lambda i: "st_linia_startu" if i in start[:1] else "st_zuzel")
    # krawężnik (IMG_3942: biały, płaski, ~0,35 m) — od wewnętrznej krawędzi do środka
    P = Polygon([tuple(p) for p in W])
    K = P.difference(P.buffer(-KRAW_SZ))
    teren.plaski(S, "stadion_tor", "st_kraweznik", K, Y_KRAW)
    teren.boki(S, "stadion_tor", "st_kraweznik", P.buffer(-KRAW_SZ), Y_KRAW, Y_MURAWA - .02)
    return W, Z, yz, start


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
    kolory = ("st_banda_biala", "st_banda_biala", "st_banda_granat", "st_banda_biala", "st_banda_czerw", "st_banda_biala", "st_banda_granat")
    for i in range(n):
        j = (i + 1) % n
        if i in brama: s += float(np.linalg.norm(Z[j] - Z[i])); continue
        m = kolory[int(s // 3.0) % len(kolory)]
        top_i, top_j = yz[i] + BANDA_H, yz[j] + BANDA_H
        dIn = np.array([*(P.centroid.coords[0])]) - Z[i]
        _sciana(S, "stadion_banda", m, Z[i], Z[j], yz[i], top_i, yz[j], top_j, dIn)                 # od toru
        _sciana(S, "stadion_banda", "st_banda_tyl", O[i], O[j], Y_MURAWA - .02, top_i, Y_MURAWA - .02, top_j, -dIn)
        a, b = np.array([Z[i][0], top_i, Z[i][1]]), np.array([Z[j][0], top_j, Z[j][1]])
        S.quad("stadion_banda", "st_banda_tyl", a, b, np.array([O[j][0], top_j, O[j][1]]), np.array([O[i][0], top_i, O[i][1]]), kier=UP)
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


def murawa(S, W, boisko_osm):
    """Murawa wewnątrz krawężnika z liniami boiska (wycięte z trawy, bez nakładania) i bramkami (IMG_3943: bramki w polu)."""
    P = Polygon([tuple(p) for p in W]).buffer(-KRAW_SZ)
    lin = []
    if boisko_osm is not None:
        B = boisko_osm.minimum_rotated_rectangle; r = list(B.exterior.coords)[:4]
        e1 = np.subtract(r[1], r[0]); e2 = np.subtract(r[2], r[1])
        if np.linalg.norm(e1) < np.linalg.norm(e2): r = r[1:] + r[:1]; e1, e2 = e2, e1
        Lb, Wb = float(np.linalg.norm(e1)), float(np.linalg.norm(e2)); ua, ub = e1 / Lb, e2 / Wb; o = np.array(r[0])
        Q = lambda u, w: tuple(o + ua * u + ub * w)
        ram = Polygon([Q(0, 0), Q(Lb, 0), Q(Lb, Wb), Q(0, Wb)])
        lin.append(ram.exterior.buffer(.06, cap_style=2, join_style=2))
        lin.append(LineString([Q(Lb / 2, 0), Q(Lb / 2, Wb)]).buffer(.06, cap_style=2))
        lin.append(Point(*Q(Lb / 2, Wb / 2)).buffer(9.15, 48).exterior.buffer(.06))
        lin.append(Point(*Q(Lb / 2, Wb / 2)).buffer(.2, 12))
        pk = min(16.5, Lb * .16); pw = min(40.3, Wb * .62); bk = 5.5; bw = 18.3
        for u0, sg in ((0.0, 1), (Lb, -1)):
            for gl, sz in ((pk, pw), (bk, bw)):
                lin.append(LineString([Q(u0, (Wb - sz) / 2), Q(u0 + sg * gl, (Wb - sz) / 2), Q(u0 + sg * gl, (Wb + sz) / 2), Q(u0, (Wb + sz) / 2)])
                           .buffer(.06, cap_style=2, join_style=2))
            lin.append(Point(*Q(u0 + sg * 11.0, Wb / 2)).buffer(.15, 10))
            # bramka 7,32 × 2,44 m (słupki i poprzeczka, siatka bez kolizji)
            g0, g1 = np.array(Q(u0, (Wb - 7.32) / 2)), np.array(Q(u0, (Wb + 7.32) / 2)); tyl = -ua * sg * 1.8
            p3 = lambda p, y: np.array([p[0], y, p[1]])
            for gp in (g0, g1):
                S.rura("stadion_murawa", "st_bramka", p3(gp, Y_MURAWA), p3(gp, Y_MURAWA + 2.44), .06, seg=8)
                S.rura("stadion_murawa", "st_bramka", p3(gp, Y_MURAWA + 2.44), p3(gp + tyl, Y_MURAWA + 1.2), .03, seg=6)
                S.rura("stadion_murawa", "st_bramka", p3(gp + tyl, Y_MURAWA + 1.2), p3(gp + tyl, Y_MURAWA), .03, seg=6)
            S.rura("stadion_murawa", "st_bramka", p3(g0, Y_MURAWA + 2.44), p3(g1, Y_MURAWA + 2.44), .06, seg=8)
            S.quad("stadion_murawa", "st_siatka", p3(g0 + tyl, Y_MURAWA), p3(g1 + tyl, Y_MURAWA), p3(g1, Y_MURAWA + 2.44), p3(g0, Y_MURAWA + 2.44),
                   kier=np.array([ua[0] * sg, 0, ua[1] * sg]))
    LIN = unary_union(lin).intersection(P) if lin else Polygon()
    teren.plaski(S, "stadion_murawa", "st_murawa", P.difference(LIN), Y_MURAWA)
    teren.plaski(S, "stadion_murawa", "st_linia_boiska", LIN, Y_MURAWA)
    return P


# ----------------------------------------------------------------------------------------------------------------------
KOLORY_SEKTOROW = {
    # IMG_3942: trybuna główna — zielone krzesełka, czerwone klatki wejść
    "glowna": ("st_krzeslo_ziel",),
    # IMG_3943: trybuna wschodnia (nowa) — białe krzesełka z czerwonymi polami
    "wschod": ("st_krzeslo_biale", "st_krzeslo_czerw", "st_krzeslo_biale"),
    # łuki — niebieskie i szare, przy dole łuku płd. czerwone
    "luk_pn": ("st_krzeslo_nieb", "st_krzeslo_szare"),
    "luk_pld": ("st_krzeslo_nieb", "st_krzeslo_szare", "st_krzeslo_nieb"),
    "zach_pn": ("st_krzeslo_szare", "st_krzeslo_biale"),
}


def sektor(p):
    v, w = lok(p)
    if v > HS + 4: return "luk_pld"
    if v < -HS - 4: return "luk_pn"
    if w > 0: return "wschod"
    return "glowna" if v > -26 else "zach_pn"


def front_trybuny(poly, ZP):
    """Krawędź trybuny od strony toru: odcinki obrysu, których normalna zewnętrzna patrzy na tor i które leżą bliżej
    bandy niż reszta obrysu (do 6 m od najbliższego punktu tej trybuny w danym miejscu)."""
    from shapely.geometry.polygon import orient
    from shapely.ops import linemerge
    pts = list(orient(poly.simplify(.05), 1.0).exterior.coords); odc = []
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        e = np.array([x1 - x0, z1 - z0]); L = float(np.linalg.norm(e))
        if L < .05: continue
        n_out = np.array([e[1], -e[0]]) / L                    # CCW: zewnętrzna normalna po prawej
        m = np.array([(x0 + x1) / 2, (z0 + z1) / 2])
        # od toru: zewnętrzna normalna w stronę bandy (najbliższy punkt bandy)
        q = np.array(ZP.exterior.interpolate(ZP.exterior.project(Point(*m))).coords[0])
        if n_out @ (q - m) > .5 * np.linalg.norm(q - m): odc.append(((x0, z0), (x1, z1)))
    return linemerge(odc) if odc else poly.exterior


def trybuna(S, nazwa, poly, ZP, przejscia, rzedow_max=26, tyl=None):
    """Trybuna w obrysie OSM: rzędy równoległe do przedniej krawędzi (stopnie co 0,8 m, +0,42 m), krzesełka na przedniej
    części stopnia (kolor wg sektora), przejścia (klatki) co ~13 m — w nich schodki pośrednie. tyl = obrys części tylnej
    (budynek), w której rzędów nie ma. Za ostatnim rzędem (gdy obrys głębszy) — płyta promenady na poziomie ostatniego."""
    F = front_trybuny(poly, ZP)
    if tyl is not None: poly = poly.difference(tyl)
    poly = poly.buffer(0)
    B = lambda r: F.buffer(r, 8, cap_style=2, join_style=2) if r > 0 else Polygon()
    opis = {"rzedow": 0}; zajete = []; h = RZAD_Y0
    for k in range(rzedow_max):
        band = B((k + 1) * RZAD_GL).difference(B(k * RZAD_GL)).intersection(poly).difference(unary_union(zajete) if zajete else Polygon())
        band = band.buffer(0).simplify(.05)
        if band.is_empty or band.area < 1.0: break
        zajete.append(band)
        h = RZAD_Y0 + k * RZAD_H
        teren.plaski(S, "stadion_" + nazwa, "st_beton_trybuny", band, h)
        teren.boki(S, "stadion_" + nazwa, "st_beton_trybuny", band, h, 0.0)
        # krzesełka: przednie 0,5 m stopnia, bez przejść
        siedz = band.intersection(B(k * RZAD_GL + .5)).difference(przejscia).buffer(0)
        for q in teren.polys(siedz):
            if q.area < .3: continue
            m = KOLORY_SEKTOROW[sektor(q.centroid.coords[0])]
            m = m[(k // 4 + int(abs(lok(q.centroid.coords[0])[0]) // 14)) % len(m)] if nazwa != "glowna" else m[0]
            q2 = q.buffer(-.05, join_style=2)
            if q2.is_empty: continue
            teren.plaski(S, "stadion_" + nazwa, m, q2, h + .44)
            teren.boki(S, "stadion_" + nazwa, m, q2, h + .44, h)
        # schodki w przejściach: połowa wysokości stopnia na tylnej połowie
        sch = band.intersection(przejscia).difference(B(k * RZAD_GL + .4)).buffer(0)
        if not sch.is_empty and k > 0:
            teren.plaski(S, "stadion_" + nazwa, "st_schody", sch, h + RZAD_H / 2)
            teren.boki(S, "stadion_" + nazwa, "st_schody", sch, h + RZAD_H / 2, h)
        opis["rzedow"] = k + 1
    reszta = poly.difference(unary_union(zajete)).buffer(-.01).buffer(.01) if zajete else poly
    if not reszta.is_empty and reszta.area > 1.0:            # promenada za ostatnim rzędem
        y_ = h + RZAD_H
        teren.plaski(S, "stadion_" + nazwa, "st_beton_trybuny", reszta, y_)
        teren.boki(S, "stadion_" + nazwa, "st_beton_trybuny", reszta, y_, 0.0)
        for q in teren.polys(reszta):                         # balustrada na tylnej krawędzi promenady
            pass
    opis["wys_m"] = round(RZAD_Y0 + (opis["rzedow"] - 1) * RZAD_H, 2)
    return opis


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


# ----------------------------------------------------------------------------------------------------------------------
def kratownica(S, g, rog, ex, ez, Lx, Lz, y_gora, skos, krok=3.6, h=1.5):
    """Dach z kratownicy przestrzennej (IMG_3942, IMG_3945: rury w kolorze morskim, pokrycie z blachy): pas górny w
    siatce krok × krok, pas dolny przesunięty o pół oczka i 1,5 m niżej, krzyżulce; pokrycie nad pasem górnym.
    skos = spadek dachu na metr wzdłuż ez (od tyłu ku torowi)."""
    rog = np.asarray(rog, float); nx, nz = max(2, int(round(Lx / krok))), max(2, int(round(Lz / krok)))
    kx, kz = Lx / nx, Lz / nz
    G = lambda i, j: rog + ex * (i * kx) + ez * (j * kz) + UP * (y_gora - skos * j * kz)
    D = lambda i, j: rog + ex * ((i + .5) * kx) + ez * ((j + .5) * kz) + UP * (y_gora - skos * (j + .5) * kz - h)
    m = "st_kratownica"
    for i in range(nx + 1):
        for j in range(nz + 1):
            if i < nx: S.rura(g, m, G(i, j), G(i + 1, j), .09, seg=6)
            if j < nz: S.rura(g, m, G(i, j), G(i, j + 1), .09, seg=6)
    for i in range(nx):
        for j in range(nz):
            if i < nx - 1: S.rura(g, m, D(i, j), D(i + 1, j), .08, seg=6)
            if j < nz - 1: S.rura(g, m, D(i, j), D(i, j + 1), .08, seg=6)
            for (a, b) in ((0, 0), (1, 0), (0, 1), (1, 1)):
                S.rura(g, m, D(i, j), G(i + a, j + b), .06, seg=5)
    # pokrycie: blacha trapezowa, lekko nad pasem górnym
    a, b, c, d = G(0, 0) + UP * .12, G(nx, 0) + UP * .12, G(nx, nz) + UP * .12, G(0, nz) + UP * .12
    S.quad(g, "st_dach", a, b, c, d, kier=UP)
    S.quad(g, "st_dach_spod", a - UP * .03, b - UP * .03, c - UP * .03, d - UP * .03, kier=-UP)
    for (p, q) in ((a, b), (b, c), (c, d), (d, a)):
        e = q - p; nn = np.cross(e, UP); nn = nn / np.linalg.norm(nn)
        if np.dot(nn, (a + c) / 2 - p) > 0: nn = -nn
        S.quad(g, "st_kratownica", p - UP * .35, q - UP * .35, q + UP * .02, p + UP * .02, kier=nn)
    return G, nx, nz


def trybuna_glowna(S, poly, ZP, przejscia):
    """Trybuna główna (zachód, IMG_3942/3945): z przodu rzędy zielonych krzesełek, z tyłu budynek klubowy
    (2 kondygnacje, jasny tynk, od placu przeszklona kawiarnia), nad ostatnim rzędem przeszklony pawilon,
    nad całością dach z kratownicy na słupach przy tylnej ścianie."""
    # układ: oś wzdłuż prostej (OS_A), front do toru (+OS_B, bo trybuna po zachodniej stronie)
    vs = [lok(p)[0] for p in poly.exterior.coords]; ws = [lok(p)[1] for p in poly.exterior.coords]
    v0, v1, wt, wf = min(vs), max(vs), min(ws), max(ws)
    gl_bud = 15.0                                            # budynek z tyłu (od placu)
    tyl = Polygon([tuple(L2(v, w)) for v, w in ((v0 - 1, wt - 1), (v1 + 1, wt - 1), (v1 + 1, wt + gl_bud), (v0 - 1, wt + gl_bud))])
    op = trybuna(S, "glowna", poly, ZP, przejscia, tyl=tyl)
    hR = op["wys_m"]
    g = "stadion_glowna_bud"
    ex3 = np.array([OS_A[0], 0, OS_A[1]]); ez3 = np.array([OS_B[0], 0, OS_B[1]])
    P3 = lambda v, w, y: np.array([*L2(v, w)[:1], y, L2(v, w)[1]])
    H1, H2 = 4.2, 3.6                                         # parter (kawiarnia), piętro
    Hb = H1 + H2
    o = P3(v0, wt, 0.0); Lb = v1 - v0
    # bryła: ściany z tynku (zachód: przeszklenie parteru, okna piętra), szczyty, dach płaski pod trybuną
    sc = Siatka()
    # elewacja zachodnia (od placu, IMG_3945): parter — witryna kawiarni w środkowej części, piętro — okna co 4 m
    otw = [(Lb * .28, Lb * .72, .5, H1 - .5)]
    for u in np.arange(3.0, Lb - 3.0, 4.0):
        if not (Lb * .26 < u < Lb * .74): otw.append((u, u + 1.6, 1.0, 2.6))
        otw.append((u, u + 2.2, H1 + .9, H1 + 2.5))
    sc.sciana(g, "st_tynk_klub", P3(v0, wt, 0.0), ex3, Lb, Hb, otwory=otw)
    for (u0, u1, y0, y1) in otw:
        a = P3(v0 + u0, wt + .04, y0); b = P3(v0 + u1, wt + .04, y0)
        S.quad(g, "st_szklo", a, b, b + UP * (y1 - y0), a + UP * (y1 - y0), kier=-ez3)
        for (aa, bb, kk) in ((a, b, UP), (a + UP * (y1 - y0), b + UP * (y1 - y0), -UP)):      # ościeża górne i dolne
            S.quad(g, "st_rama", aa - ez3 * .04, bb - ez3 * .04, bb, aa, kier=kk)
        for (aa, kk) in ((a, ex3), (b, -ex3)):
            S.quad(g, "st_rama", aa - ez3 * .04, aa, aa + UP * (y1 - y0), aa - ez3 * .04 + UP * (y1 - y0), kier=kk)
        if u1 - u0 > 3:                                     # podział witryny co ~2,4 m
            for u in np.arange(u0 + 2.4, u1 - .5, 2.4): S.box(g, "st_rama", P3(v0 + u - .04, wt - .02, y0), ex3, UP, ez3, .08, y1 - y0, .06)
    for (gg, m), cz in sc.dane().items():
        d = S._c(gg, m); b0 = len(d["v"])
        for f in ("v", "n", "t", "uv", "uv1"): d[f] += cz[f]
        d["i"] += [b0 + q for q in cz["i"]]
    for (vv, kk) in ((v0, -ex3), (v1, ex3)):                 # szczyty
        S.quad(g, "st_tynk_klub", P3(vv, wt, 0), P3(vv, wt + gl_bud, 0), P3(vv, wt + gl_bud, Hb), P3(vv, wt, Hb), kier=kk)
    S.quad(g, "st_tynk_klub", P3(v0, wt + gl_bud, 0), P3(v1, wt + gl_bud, 0), P3(v1, wt + gl_bud, Hb), P3(v0, wt + gl_bud, Hb), kier=ez3)
    S.quad(g, "st_dach_plaski", P3(v0, wt, Hb), P3(v1, wt, Hb), P3(v1, wt + gl_bud, Hb), P3(v0, wt + gl_bud, Hb), kier=UP)
    # wejście do kawiarni: daszek nad witryną
    S.box(g, "st_rama", P3(v0 + Lb * .28, wt - 1.6, H1 - .05), ex3, UP, ez3, Lb * .44, .15, 1.6)
    # pawilon nad ostatnim rzędem (IMG_3942: przeszklone loże, herb) — od tylnego budynku w stronę toru 4 m, szkło od toru
    pv0, pv1 = v0 + Lb * .2, v1 - Lb * .2; yp = max(Hb, hR + .6); wp = wt + gl_bud
    S.box(g, "st_tynk_klub", P3(pv0, wt + 2, Hb), ex3, UP, ez3, pv1 - pv0, max(.1, yp - Hb), gl_bud - 2, bez=("-y",))
    S.box(g, "st_tynk_klub", P3(pv0, wt + 2, yp + 3.0), ex3, UP, ez3, pv1 - pv0, .4, gl_bud + 2.2, bez=())
    for vv in (pv0, pv1): S.box(g, "st_tynk_klub", P3(vv - .2, wt + 2, yp), ex3, UP, ez3, .4, 3.0, gl_bud + 2.2)
    a = P3(pv0 + .2, wp + 2.0, yp); b = P3(pv1 - .2, wp + 2.0, yp)
    S.quad(g, "st_szklo", a, b, b + UP * 3.0, a + UP * 3.0, kier=ez3)
    for u in np.arange(pv0 + 2.2, pv1 - .5, 2.2): S.box(g, "st_rama", P3(u - .04, wp + 1.95, yp), ex3, UP, ez3, .08, 3.0, .08)
    S.quad(g, "st_tynk_klub", P3(pv0, wt + 2, yp), P3(pv1, wt + 2, yp), P3(pv1, wp + 2.0, yp), P3(pv0, wp + 2.0, yp), kier=UP)
    # czerwone klatki wejść (IMG_3942): ścianki boczne przejść przy budynku
    # dach z kratownicy: od tyłu budynku do 2,5 m przed pierwszym rzędem, 16 m nad placem, spadek ku torowi
    wfront = wf + 2.5; Lz = wfront - (wt - 1.5)
    yg = max(yp + 5.0, 15.5)
    G, nx, nz = kratownica(S, "stadion_glowna_dach", P3(v0 - 4, wt - 1.5, 0), ex3, ez3, Lb + 8, Lz, yg, .04)
    for i in range(0, nx + 1, 3):                            # słupy przy tylnej ścianie (kolor morski)
        top = G(i, 0); S.rura("stadion_glowna_dach", "st_kratownica", np.array([top[0], 0, top[2]]), top, .32, seg=12)
    for i in range(0, nx + 1, 4):
        top = G(i, nz // 2) - UP * 1.5
        bot = np.array([top[0], yp + 3.4, top[2]])
        if Polygon([tuple(L2(v, w)) for v, w in ((v0, wt), (v1, wt), (v1, wt + gl_bud + 4), (v0, wt + gl_bud + 4))]).contains(Point(top[0], top[2])):
            S.rura("stadion_glowna_dach", "st_kratownica", bot, top, .24, seg=10)
    op["budynek"] = {"dl": round(Lb, 1), "gl": gl_bud, "wys": Hb, "pawilon_y": round(yp, 2), "dach_y": round(yg, 1)}
    return op


# ----------------------------------------------------------------------------------------------------------------------
def maszt(S, p, cel, h=32.0):
    """Maszt oświetleniowy (IMG_3943): rura w biało-czerwone pasy, korona lamp nachylona do środka toru."""
    g = "stadion_maszty"; b = np.array([p[0], 0.0, p[1]])
    pasy = 7
    for k in range(pasy):
        r0, r1 = .55 - .25 * k / pasy, .55 - .25 * (k + 1) / pasy
        S.rura(g, "st_maszt_czerw" if k % 2 == 0 else "st_maszt_bialy", b + UP * (h * k / pasy), b + UP * (h * (k + 1) / pasy), (r0 + r1) / 2, seg=12)
    S.box(g, "st_beton_trybuny", b - np.array([1.0, 0, 1.0]), np.array([1., 0, 0]), UP, np.array([0, 0, 1.]), 2.0, .4, 2.0)
    d = np.array([cel[0] - p[0], 0.0, cel[1] - p[1]]); d = d / np.linalg.norm(d); bok = np.cross(UP, d)
    kor = b + UP * h + d * .4
    nach = nrm(d * .97 - UP * .26)                             # korona patrzy w dół na tor
    gora = nrm(np.cross(nach, bok)) if np.dot(np.cross(nach, bok), UP) > 0 else -nrm(np.cross(nach, bok))
    W_, H_ = 5.6, 3.6
    o = kor - bok * W_ / 2 - gora * .2
    S.box(g, "st_maszt_bialy", o, bok, gora, nach, W_, H_, .25)
    for i in range(5):
        for j in range(3):
            c = o + bok * (.35 + i * 1.12) + gora * (.35 + j * 1.15) + nach * .25
            S.box(g, "st_lampa_obud", c, bok, gora, nach, .9, .85, .32, bez=("+z",))
            S.quad(g, "lampa", c + nach * .32 + bok * .05 + gora * .05, c + nach * .32 + bok * .85 + gora * .05,
                   c + nach * .32 + bok * .85 + gora * .8, c + nach * .32 + bok * .05 + gora * .8, kier=nach)
    S.box(g, "st_maszt_bialy", b + UP * (h - .3) - bok * 1.6 - d * 1.2, bok, UP, d, 3.2, .12, 1.8)       # podest serwisowy


def park_maszyn(S, rog, ex, ez, n=12, szer=3.2, gl=6.0, H=3.0, tylna=True):
    """Park maszyn (plan właściciela 7.12: „park maszyn ma być”; Motoarena: 24 boksy): rząd boksów pod wspólnym
    daszkiem, otwarty do placu, przegrody z blachy, w każdym stół warsztatowy; plac z betonu przed boksami."""
    g = "stadion_park_maszyn"; rog = np.asarray(rog, float)
    L = n * szer
    if tylna: S.box(g, "st_park_sciana", rog + ez * (gl - .1), ex, UP, ez, L, H, .2)               # tylna ściana (wspólna)
    for k in range(n + 1):
        S.box(g, "st_park_sciana", rog + ex * (k * szer - .05), ex, UP, ez, .1, H - .3, gl)       # przegrody
    S.box(g, "st_dach", rog + UP * H - ez * 1.2, ex, UP, ez, L, .18, gl + 1.4)                     # daszek
    S.box(g, "st_park_belka", rog + UP * (H - .35) - ez * 1.2, ex, UP, ez, L, .35, .2)
    for k in range(0, n + 1, 2):
        S.rura(g, "st_park_belka", rog + ex * (k * szer) - ez * 1.0, rog + ex * (k * szer) - ez * 1.0 + UP * (H - .35), .08, seg=8)
    for k in range(n):
        c = rog + ex * (k * szer + .4) + ez * (gl - .9)
        S.box(g, "st_stol", c + UP * .85, ex, UP, ez, szer - .8, .06, .7)                           # blat
        for (a, b) in ((0, 0), (1, 0), (0, 1), (1, 1)):
            S.box(g, "st_park_belka", c + ex * (a * (szer - .9)) + ez * (b * .6), ex, UP, ez, .05, .85, .05)
        S.box(g, "st_skrzynka", c + ex * .2 + UP * .91, ex, UP, ez, .6, .3, .35)                    # skrzynka narzędziowa
        S.box(g, "st_opona", c + ex * 1.4 + ez * .1, ex, UP, ez, .25, .62, .62)                     # koło zapasowe przy ścianie
    # posadzka = obrys wyjęty z terenu osiedla (bez szczeliny między posadzką a placem)
    Pm = Polygon([tuple((rog + ex * x + ez * z)[[0, 2]]) for x, z in ((-.3, -1.4), (L + .3, -1.4), (L + .3, gl), (-.3, gl))])
    teren.plaski(S, g, "st_park_posadzka", Pm, .1)
    teren.boki(S, g, "st_park_posadzka", Pm, .1, 0.0)
    return Pm


def maszyna_startowa(S, W, Z, yz, start):
    """Maszyna startowa na linii startu (prosta zachodnia przed trybuną główną): słupki przy krawężniku i przy bandzie,
    belka górna i dwie taśmy (bez kolizji)."""
    if not start: return
    i = start[0]; a = W[i]; b = Z[i]
    g = "stadion_start"
    A = np.array([a[0], Y_KRAW, a[1]]); B = np.array([b[0], yz[i], b[1]])
    for p in (A, B):
        S.rura(g, "st_maszt_bialy", p, p + UP * 2.6, .07, seg=8)
        S.box(g, "st_lampa_obud", p + UP * 2.6 - np.array([.15, 0, .15]), np.array([1., 0, 0]), UP, np.array([0, 0, 1.]), .3, .3, .3)
    S.rura(g, "st_maszt_bialy", A + UP * 2.6, B + UP * 2.6, .05, seg=6)
    for y in (.75, 1.0): S.rura(g, "linia_biala", A + UP * y, B + UP * y, .012, seg=4)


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
def zbuduj(d):
    """Cały stadion. Zwraca (Siatka, opis, obrysy do MODELE, wyłączenia nawierzchni osiedla, plac z kostki)."""
    T = {t["osm"]: t for t in d["tereny"]}; B = {b["osm"]: b for b in d["budynki"]}
    if OSM_STADION not in T: return None
    S = Siatka(); opis = {"zrodla": "OSM w181838623, w1159341967, w128463324, trybuny w128527111/w128463611/w128527110; ZDJ IMG_3941–3945",
                          "tor": {"dl_wewn_m": 0, "szer_prosta": SZ_PROSTA, "szer_luk": SZ_LUK, "nach_prosta": NACH_PROSTA, "nach_luk": NACH_LUK}}
    STAD = Polygon(T[OSM_STADION]["linia"]).buffer(0)
    W, Z, yz, start = tor(S)
    opis["tor"]["dl_wewn_m"] = round(Polygon([tuple(p) for p in W]).length, 1)
    ZP = Polygon([tuple(p) for p in Z])
    # brama z parku maszyn (IMG_3943: park maszyn za łukiem pd.-wsch., przejście między trybuną płd. a wschodnią):
    # 5 m bandy najbliżej przejścia
    PRZEJSCIE_PD_WSCH = np.array([-586.0, 113.0])
    i0 = int(np.argmin(np.linalg.norm(Z - PRZEJSCIE_PD_WSCH, axis=1))); brama = set(); s_ = 0.0; n = len(Z)
    for kier_ in (1, -1):
        s_ = 0.0; k = i0
        while s_ < 2.6:
            brama.add(k % n); k2 = (k + kier_) % n; s_ += float(np.linalg.norm(Z[k2] - Z[k % n])); k = k2
    O = banda(S, Z, yz, brama)
    opis["banda_dmuchana_odcinkow"] = banda_dmuchana(S, Z, yz, brama)
    boisko = Polygon(T[OSM_BOISKO]["linia"]).buffer(0) if OSM_BOISKO in T else None
    murawa(S, W, boisko)
    maszyna_startowa(S, W, Z, yz, start)
    BP = Polygon([tuple(p) for p in O])
    przej = przejscia_trybun(O)
    tryb = []
    for nazwa, osm in (("glowna", OSM_TRYB_GL), ("pn_wsch", OSM_TRYB_PN), ("pld", OSM_TRYB_PLD)):
        if osm not in B: continue
        P = B[osm]["poly"]
        opis["trybuna_" + nazwa] = trybuna_glowna(S, P, BP, przej) if nazwa == "glowna" else trybuna(S, nazwa, P, BP, przej)
        tryb.append(P)
    TR = unary_union(tryb)
    # park maszyn na obrysie OSM w129806028 (za przejściem pd.-wsch., IMG_3943): boksy wzdłuż dłuższego boku, otwarte
    # w stronę stadionu; przed nimi plac z betonu, od placu do bramy w bandzie droga z ubitej ziemi
    PM = Polygon(); PM_front = None; PRZEDPOLA_PM.clear()
    if OSM_PARK in B:
        c_, a_, L_, W_ = _prost(B[OSM_PARK]["poly"]); nn_ = np.array([-a_[1], a_[0]])
        if nn_ @ (C0 - c_) < 0: nn_ = -nn_                    # front (otwarta strona) do stadionu
        # dwa rzędy plecami do siebie (Motoarena: 24 boksy): przedni otwarty do stadionu, tylny na plac za budynkiem
        szer = 3.2; nb = max(4, int(L_ // szer)); Lr = nb * szer; gl = max(4.5, W_ / 2)
        rog = c_ - a_ * Lr / 2 + nn_ * gl                        # lewy przedni narożnik (patrząc z placu)
        ex = np.array([a_[0], 0, a_[1]]); ez = np.array([-nn_[0], 0, -nn_[1]])
        PM1 = park_maszyn(S, np.array([rog[0], 0.0, rog[1]]), ex, ez, n=nb, gl=gl)
        rog2 = c_ + a_ * Lr / 2 - nn_ * gl
        PM2 = park_maszyn(S, np.array([rog2[0], 0.0, rog2[1]]), -ex, -ez, n=nb, gl=gl, tylna=False)
        PM = unary_union([PM1, PM2])
        PM_front = (rog, rog + a_ * Lr, nn_)
        PRZEDPOLA_PM.extend([(rog, rog + a_ * Lr, nn_, 10.0, "plac_beton"), (rog2, rog2 - a_ * Lr, -nn_, 8.0, "plac_beton")])
        opis["park_maszyn"] = {"boksow": 2 * nb, "dl_m": round(Lr, 1), "gl_boksu_m": round(gl, 1)}
    # maszty (IMG_3943: biało-czerwone, korona lamp) — w narożach i na osi łuków, poza trybunami
    maszty = []
    for (v, w) in ((-72, -54), (-72, 54), (74, -54), (74, 56), (96, -4), (-95, 4)):
        p = L2(v, w)
        for _ in range(12):
            if not TR.buffer(1.5).contains(Point(*p)) and not PM.contains(Point(*p)): break
            p = p + (p - C0) / np.linalg.norm(p - C0) * 2.0
        maszt(S, p, C0); maszty.append(p)
    opis["masztow"] = len(maszty)
    # podłoże stadionu (bez toru): pas ziemi 3,5 m za bandą (IMG_3943: obiegowa droga z ubitej ziemi), dalej trawa;
    # droga z ziemi od bramy przez przejście pd.-wsch. do parku maszyn
    POD = STAD.difference(BP).difference(TR).difference(PM)
    bz = [Z[k] for k in sorted(brama)]; gm = np.mean(bz, axis=0) if bz else PRZEJSCIE_PD_WSCH
    droga = [tuple(gm), tuple(PRZEJSCIE_PD_WSCH)] + ([tuple((PM_front[0] + PM_front[1]) / 2 + PM_front[2] * 6)] if PM_front else [])
    DR = LineString(droga).buffer(2.6, 8)
    PAS = unary_union([BP.buffer(3.5, 24).difference(BP), DR]).intersection(POD)
    teren.plaski(S, "stadion_podloze", "st_pas_ziemia", PAS, Y_MURAWA - .02)
    teren.plaski(S, "stadion_podloze", "trawa", POD.difference(PAS), Y_MURAWA)
    # miniżużel
    mini = None
    if OSM_MINI in T:
        mini, mini_tor = miniżużel(S, Polygon(T[OSM_MINI]["linia"]).buffer(0))
        teren.plaski(S, "stadion_mini", "trawa", mini.difference(mini_tor.buffer(.12, 32)), Y_MURAWA)
        opis["minizuzel"] = {"dl_m": round(mini_tor.length, 1)}
    # ogrodzenie: po obrysie stadionu tam, gdzie nie ma tylnych ścian trybun i budynku; od placu (zachód) panele
    # niebieskie, przy wejściach żółte (IMG_3945); wejścia: 2 bramy po 4 m od placu
    obw = STAD.exterior.difference(TR.buffer(2.0)).difference(PM.buffer(1.0))
    vg = lambda p: lok(p)
    def kolor(k, p):
        v, w = vg(p)
        if w > -30: return None                                                                    # wschód: przejścia otwarte
        if abs(v - 30) < 2.2 or abs(v + 34) < 2.2: return None                                     # bramy wejściowe
        if abs(v - 30) < 7 or abs(v + 34) < 7: return "st_plot_zolty"
        return "st_plot_nieb"
    n_plot = 0
    for ln in getattr(obw, "geoms", [obw]):
        if ln.geom_type == "LineString" and ln.length > 3: ogrodzenie(S, ln, kolor); n_plot += 1
    opis["ogrodzenie_odcinkow"] = n_plot
    # ogrodzenie przed budynkiem klubowym od placu (IMG_3945): 6 m przed elewacją, niebieskie panele, przy wejściach
    # żółte, dwa przejścia po 3,5 m
    if OSM_TRYB_GL in B:
        vs = [lok(p)[0] for p in B[OSM_TRYB_GL]["poly"].exterior.coords]; wt = min(lok(p)[1] for p in B[OSM_TRYB_GL]["poly"].exterior.coords)
        v0_, v1_ = min(vs) - 3, max(vs) + 3; vm = (v0_ + v1_) / 2
        ln = LineString([tuple(L2(v0_, wt - 6)), tuple(L2(v1_, wt - 6))])
        def kol_front(k, p):
            v, _ = lok(p)
            if abs(v - (vm - 9)) < 1.8 or abs(v - (vm + 9)) < 1.8: return None
            return "st_plot_zolty" if abs(v - vm) < 13 else "st_plot_nieb"
        ogrodzenie(S, ln, kol_front)
        for v_ in (v0_, v1_):                                   # boki do obrysu stadionu
            ogrodzenie(S, LineString([tuple(L2(v_, wt - 6)), tuple(L2(v_, wt + .5))]), lambda k, p: "st_plot_nieb")
        PLAC = Polygon([tuple(L2(v, w)) for v, w in ((v0_ - 8, wt - 22), (v1_ + 8, wt - 22), (v1_ + 8, wt), (v0_ - 8, wt))])
    else:
        PLAC = Polygon()
    obrysy = [STAD, PM] + ([mini] if mini is not None else [])    # bez zapasu: teren osiedla styka się z podłożem stadionu
    wyl = unary_union(obrysy)
    return S, opis, obrysy, wyl, PLAC.difference(STAD)
