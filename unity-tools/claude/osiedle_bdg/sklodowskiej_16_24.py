"""MIASTO R1 — pierzeja ul. M. Skłodowskiej-Curie 14–22A z aneksem (szkółka kickboxingu GOLDEN DRAGON), budynek 24
z warzywniakiem.

Wg zdjęć właściciela (Street View IX.2025, paczka braxhorn-zdjecia-bydgoszcz-04): o147 (wejście z furtką i szyldem),
o148 (16–18 na wprost: aneks, furtka „16”, taras pod daszkiem, pojemniki), o149 (20–22 na wprost: okrągła wieża klatki,
22 z płaskim dachem, płot z ceglanych słupków, baner na wschodniej ścianie aneksu), o150–o152 (22 od skrzyżowania: uskok
22A z balkonem i drzwiami w łuku, białe poziome linie, tablica BAR; 24 szary z pasem cegły, żółtym parterem i graffiti,
drewniany warzywniak). Obrysy z OSM (w217962120 rząd 10A–22A, w217962140 nr 24).
Właściciel 30.11: w miejscu „Centrum Sportu Grabarek” ma być szkółka kickboxingu GOLDEN DRAGON — baner i szyld z tą nazwą
(sam napis, do czasu pliku z logo od właściciela).

Układ pierzei: s — wzdłuż frontu na zachód od uskoku 22A/22 (narożnik OSM −324,7; 7,4), w — w głąb budynku (od ulicy),
front 22…14 w linii w = 0, front 22A cofnięty o 1,7 m. Podział i szerokości ze zdjęć na wprost (o148, o149): skala z wysokości
kondygnacji (3,15 m), kamera Street View na jezdni ~15–16 m od lica (ogniskowa wspólna dla obu ujęć, sprawdzona na wschodniej
ścianie aneksu widocznej w obu). Położenie spięte z OSM w uskoku 22A/22 i w osi aneksu; same szerokości z OSM są zawyżone
(22A: 5,9 m w OSM, 4,7 m na zdjęciu; aneks: 6,95 m w OSM, 5,85 m na zdjęciu) — obowiązuje zdjęcie:
22A −4,7…0 | 22 0…6,1 | wieża 6,1…9,4 | 20 9,4…17,6 | 18 17,6…23,1 | 16 23,1…28,35 | 14 28,35…39,7 | dalej 12 i 10A
(bez zdjęć — bryła z obrysu, ZAŁOŻENIE). Tylne ściany wszystkich budynków bez zdjęć (okna w zwykłym rytmie, ZAŁOŻENIE).
"""
import math
import sys
from pathlib import Path

import numpy as np
import shapely
from shapely.geometry import Polygon, Point

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import Siatka, UP, nrm  # noqa: E402
import blok_32a as B  # noqa: E402
import ogolny  # noqa: E402

O2 = np.array([-324.7, 7.4])
T2 = np.array([-16.8, -3.9]) / math.hypot(16.8, 3.9)          # wzdłuż frontu, na zachód
M2 = np.array([-T2[1], T2[0]])                                # w głąb budynku (od ulicy)
t3 = np.array([T2[0], 0., T2[1]]); m3 = np.array([M2[0], 0., M2[1]]); n3 = -m3


def P2(s, w=0.0):
    return O2 + T2 * s + M2 * w


def P3(s, y=0.0, w=0.0):
    p = P2(s, w); return np.array([p[0], y, p[1]])


def SW(p):
    """Punkt świata (x, z) → (s, w)."""
    d = np.asarray(p, float) - O2
    return float(d @ T2), float(d @ M2)


FFL = (1.10, 4.25, 7.40); KOND = 3.15                       # podłogi: parter podniesiony (okienka piwnic), piętra co 3,15 m
R0, R1, R2 = [(f + .95, f + 2.35) for f in FFL]              # okna: parapet 0,95, wysokość 1,4 m
OKAP = 11.0                                                  # okap 20–14 (o148: nad oknami II piętra)
H22, H22A, H_WIEZY, H_ANEKSU = 11.3, 9.3, 15.0, 4.4      # wieża: o152 — ok. 4 m ponad okap sąsiadów
S_WIEZY, R_WIEZY = 7.75, 1.65
SEG = {"22A": (-4.7, 0.0), "22": (0.0, S_WIEZY), "20": (S_WIEZY, 17.6), "18": (17.6, 23.1), "16": (23.1, 28.35), "14": (28.35, 39.7)}
ANEKS = (17.9, 23.75, -5.75)                                 # s0, s1, lico frontu (w) — o148: 5,85 m szerokości, 4,4 m wysokości
DRZWI16 = (24.3, 25.3)                                       # drzwi wejścia za furtką (o148: pod pionem okien klatki nr 16)
OKNO_ANEKSU = (19.0, 22.3, 1.36, 3.64); SLEMIE_ANEKSU = 2.3  # o148: okno 3,3 × 2,3 m, ślemię na 2,3 m
SPADEK = 30.0                                                # dach 20–14 (o148: nad okapem widać ~1 m połaci)
KALENICA = 3.3                                               # kalenica najwyżej 3,3 m nad okapem (oficyny nie wyrastają ponad wieżę — o152)


def _pas(s0, s1, w0=-80.0, w1=80.0):
    return Polygon([tuple(P2(s0, w0)), tuple(P2(s1, w0)), tuple(P2(s1, w1)), tuple(P2(s0, w1))])


# ---------------- elementy ----------------
def sciana(S, g, mat, s0, s1, wf, y0, y1, okna=(), obram="r14_pomarancz", gr=.13):
    """Ściana od ulicy: od s0 do s1 w licu wf, wysokość y0…y1. okna: (sa, sb, v0, v1, rodzaj, piętro[, True = obramienie]);
    rodzaj: okno | klatka | drzwi (te same okna PCV co w blokach: ościeża, parapet, rama, pokój za szybą), piwnica, pusty."""
    o = P3(s0, 0., wf); L = s1 - s0; dz = []; moje = []
    for ok in okna:
        sa, sb, v0, v1, r, p = ok[:6]; e = gr if (len(ok) > 6 and ok[6]) else 0.0
        if sb <= s0 or sa >= s1 or v1 + e <= y0 or v0 - e >= y1: continue
        dz.append((sa - s0 - e, sb - s0 + e, max(v0 - e, y0) - y0, min(v1 + e, y1) - y0)); moje.append((sa - s0, sb - s0, v0, v1, r, p, e))
    S.sciana(g, mat, o + UP * y0, t3, L, y1 - y0, dz)
    Pq = lambda u, v, d=0.0: o + t3 * u + UP * v - n3 * d
    for (u0, u1, v0, v1, r, p, e) in moje:
        if v0 < y0 - 1e-6: continue                           # okno przecięte podziałem ściany — rysuje je część, w której się zaczyna
        if e:
            for (a, b_, c, d_) in (((u0 - e, v0 - e), (u1 + e, v0 - e), (u1 + e, v0), (u0 - e, v0)), ((u0 - e, v1), (u1 + e, v1), (u1 + e, v1 + e), (u0 - e, v1 + e)),
                                   ((u0 - e, v0), (u0, v0), (u0, v1), (u0 - e, v1)), ((u1, v0), (u1 + e, v0), (u1 + e, v1), (u1, v1))):
                S.quad(g, obram, Pq(*a), Pq(*b_), Pq(*c), Pq(*d_), t=t3, kier=n3)
        if r in ("okno", "klatka", "drzwi"):
            B.okno(g, o, t3, n3, u0, u1, v0, v1, r, p)
        elif r == "szczelina":                                # wąska szczelina okienna: ościeże i szyba, bez ramy
            G = .12
            for q, kk in (((Pq(u0, v0), Pq(u0, v1), Pq(u0, v1, G), Pq(u0, v0, G)), t3), ((Pq(u1, v0), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u1, v1)), -t3),
                          ((Pq(u0, v1), Pq(u1, v1), Pq(u1, v1, G), Pq(u0, v1, G)), -UP), ((Pq(u0, v0), Pq(u1, v0), Pq(u1, v0, G), Pq(u0, v0, G)), UP)):
                S.quad(g, "opaska", *q, kier=kk)
            S.quad(g, "okno_klatka", Pq(u0, v0, G), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u0, v1, G), t=t3, kier=n3, uv1=[(0, 0), (.2, 0), (.2, .3), (0, .3)])
        elif r == "piwnica":
            G = .1
            for q, kk in (((Pq(u0, v0), Pq(u0, v1), Pq(u0, v1, G), Pq(u0, v0, G)), t3), ((Pq(u1, v0), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u1, v1)), -t3),
                          ((Pq(u0, v1), Pq(u1, v1), Pq(u1, v1, G), Pq(u0, v1, G)), -UP), ((Pq(u0, v0), Pq(u1, v0), Pq(u1, v0, G), Pq(u0, v0, G)), UP)):
                S.quad(g, "opaska", *q, kier=kk)
            S.quad(g, "szyba_piwnica", Pq(u0, v0, G), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u0, v1, G), t=t3, kier=n3)
            for u in np.arange(u0 + .1, u1 - .02, .12): S.box(g, "kratka", Pq(u - .01, v0, G - .03), t3, UP, n3, .02, v1 - v0, .02)


def rowki(S, g, mat, o, t, n, L, ys, okna=()):
    """Jasne poziome linie na elewacji 22 (o152): listwa 4 cm, 1,2 cm przed licem, przerwana przy oknach."""
    for y in ys:
        odc = [(0.0, L)]
        for (u0, u1, v0, v1) in okna:
            if not (v0 - .06 < y < v1 + .1): continue
            nowe = []
            for (a, b_) in odc:
                if u1 + .12 <= a or u0 - .12 >= b_: nowe.append((a, b_)); continue
                if u0 - .12 > a: nowe.append((a, u0 - .12))
                if u1 + .12 < b_: nowe.append((u1 + .12, b_))
            odc = nowe
        for (a, b_) in odc:
            if b_ - a > .15: S.box(g, mat, o + t * a + UP * (y - .02), t, UP, n, b_ - a, .04, .012, bez=("-z",))


def balkon(S, g, o, t, n, u0, u1, fl, G=1.05, H=1.0):
    """Balkon (o148, o152): płyta z ciemną krawędzią, balustrada z pionowych prętów, pochwyt z płaskownika."""
    Pq = lambda u, v, d=0.0: o + t * u + UP * v + n * d
    S.box(g, "beton_balkon", Pq(u0, fl - .15, 0), t, UP, n, u1 - u0, .15, G, bez=("-z",))
    S.box(g, "r14_krawedz", Pq(u0 - .01, fl - .16, G - .01), t, UP, n, u1 - u0 + .02, .17, .025)
    for uu in (u0 + .03, u1 - .07):
        S.box(g, "stal_balustrada", Pq(uu, fl, G - .07), t, UP, n, .04, H, .04)
    S.box(g, "stal_balustrada", Pq(u0 + .03, fl + H - .03, G - .075), t, UP, n, u1 - u0 - .06, .03, .05)
    for (a, b_) in ((Pq(u0 + .05, fl + .05, .02), Pq(u0 + .05, fl + .05, G - .05)), (Pq(u1 - .05, fl + .05, G - .05), Pq(u1 - .05, fl + .05, .02))):
        S.box(g, "stal_balustrada", a + UP * (H - .08) - t * .015, nrm(b_ - a), UP, t, float(np.linalg.norm(b_ - a)), .03, .03)
    for (a, b_) in ((Pq(u0 + .05, fl + .05, G - .05), Pq(u1 - .05, fl + .05, G - .05)), (Pq(u0 + .05, fl + .05, .02), Pq(u0 + .05, fl + .05, G - .05)),
                    (Pq(u1 - .05, fl + .05, G - .05), Pq(u1 - .05, fl + .05, .02))):
        up_ = UP * (H - .1)
        S.quad(g, "balustrada_prety", a, b_, b_ + up_, a + up_)
        S.quad(g, "balustrada_prety", b_, a, a + up_, b_ + up_)


def kula(S, g, m, c, r, nl=5, nd=8):
    pts, ns, ts, uv, idx = [], [], [], [], []
    for i in range(nl + 1):
        th = math.pi * i / nl
        for j in range(nd + 1):
            ph = 2 * math.pi * j / nd
            d = np.array([math.sin(th) * math.cos(ph), math.cos(th), math.sin(th) * math.sin(ph)])
            pts.append(np.asarray(c, float) + d * r); ns.append(d); ts.append(np.array([-math.sin(ph), 0., math.cos(ph)])); uv.append((j / nd * r * 6, i / nl * r * 3))
    for i in range(nl):
        for j in range(nd):
            a = i * (nd + 1) + j; b_ = a + 1; c_ = a + nd + 1; d_ = c_ + 1
            tri = [a, b_, d_, a, d_, c_]
            if np.dot(np.cross(pts[b_] - pts[a], pts[d_] - pts[a]), ns[a] + ns[d_]) < 0: tri = [a, d_, b_, a, c_, d_]
            idx += tri
    S.tri_list(g, m, pts, ns, ts, uv, None, idx)


def dysk(S, g, m, c, r, y, f0=0.0, f1=360.0, seg=24, p=None, q=None):
    """Poziomy wycinek koła (dach wieży) — wachlarz, przodem do góry."""
    p = t3 if p is None else p; q = n3 if q is None else q
    fs = np.radians(np.linspace(f0, f1, seg + 1)); c = np.array([c[0], y, c[2]])
    pts = [c] + [c + (p * math.cos(f) + q * math.sin(f)) * r for f in fs]; idx = []
    for k in range(seg):
        tri = [0, k + 1, k + 2]
        if np.cross(pts[k + 1] - pts[0], pts[k + 2] - pts[0])[1] < 0: tri = [0, k + 2, k + 1]
        idx += tri
    S.tri_list(g, m, pts, (0., 1., 0.), (1., 0., 0.), [(x[0], x[2]) for x in pts], None, idx)


def karta(S, g, m, a, b, h, kier, dwustronna=False):
    """Karta z obrazem (naklejka albo wycinana): a — dolny lewy róg (dla patrzącego), b — dolny prawy, wysokość h."""
    a, b = np.asarray(a, float), np.asarray(b, float); uv = [(0, 0), (1, 0), (1, 1), (0, 1)]
    q = [a, b, b + UP * h, a + UP * h]
    idx = [0, 1, 2, 0, 2, 3] if np.dot(np.cross(q[1] - q[0], q[3] - q[0]), kier) > 0 else [0, 2, 1, 0, 3, 2]
    S.tri_list(g, m, q, nrm(kier), nrm(b - a), uv, uv, idx)
    if dwustronna: S.tri_list(g, m, q, -nrm(kier), nrm(b - a), uv, uv, idx[::-1])


# ---------------- szyld z liter 3D ----------------
_LITERY = {}


def _litery():
    if not _LITERY:
        import json
        _LITERY.update(json.loads((Path(__file__).resolve().parent / "dane" / "litery_bold.json").read_text(encoding="utf-8"))["litery"])
    return _LITERY


def szer_tekstu(txt):
    """Szerokość napisu w wysokościach wersalika."""
    return sum(_litery()[c]["szer"] for c in txt)


def litery_3d(S, g, mat, txt, o, n, h, gl):
    """Napis z liter przestrzennych (18:23 właściciel: „lepiej szyld 3D na wejściu”): obrysy liter (dane/litery_bold.json)
    wyciągnięte na głębokość gl przed płaszczyznę; o — środek linii bazowej na płaszczyźnie tła, n — do patrzącego, h — wysokość
    wersalika. Lico i boki liter to prawdziwa geometria (rzucają cień, widać grubość z boku)."""
    L = _litery(); r = np.array([-n[2], 0., n[0]]); x = -szer_tekstu(txt) * h / 2
    for ch in txt:
        gly = L[ch]
        if gly["obrysy"]:
            geom = None
            for ring in sorted(gly["obrysy"], key=lambda q: -Polygon(q).area):       # parzyste zagnieżdżenie = otwór (O, D, A, R…)
                pg = Polygon(ring).buffer(0); geom = pg if geom is None else geom.symmetric_difference(pg)
            for pg in getattr(geom, "geoms", [geom]):
                if pg.is_empty or pg.geom_type != "Polygon": continue
                pg = shapely.geometry.polygon.orient(pg, 1.0)
                P_ = lambda px, py, d: o + r * (x + px * h) + UP * (py * h) + n * d
                for tri in shapely.constrained_delaunay_triangles(pg).geoms:
                    c2 = list(tri.exterior.coords)[:3]; q = [P_(px, py, gl) for (px, py) in c2]
                    if np.dot(np.cross(q[1] - q[0], q[2] - q[0]), n) < 0: q = [q[0], q[2], q[1]]; c2 = [c2[0], c2[2], c2[1]]
                    S.tri_list(g, mat, q, n, r, [(px * h, py * h) for (px, py) in c2], None, [0, 1, 2])
                for ring in [pg.exterior] + list(pg.interiors):
                    cc = list(ring.coords)
                    for (ax, ay), (bx, by) in zip(cc, cc[1:]):
                        dl = math.hypot(bx - ax, by - ay)
                        if dl < 1e-5: continue
                        kk = r * ((by - ay) / dl) + UP * (-(bx - ax) / dl)                # na zewnątrz materiału (obrys CCW, otwory CW)
                        S.quad(g, mat, P_(ax, ay, 0.), P_(bx, by, 0.), P_(bx, by, gl), P_(ax, ay, gl), kier=kk)
        x += gly["szer"] * h


# ---------------- wieża klatki schodowej między 20 a 22 ----------------
def wieza(S, g="wieza"):
    """Okrągła wieża klatki (o149 na wprost, o152 z ukosa): walec ⌀ 3,3 m wysunięty przed lico, wyższy od dachów, u góry pas
    odsłoniętej cegły; od ulicy płaskie pole z pionowym pasem okien i drzwiami w obramieniu z klinkieru, daszek."""
    c = P3(S_WIEZY, 0., 0.); R = R_WIEZY; a_ = math.degrees(math.asin(.7 / R))        # płaskie pole 1,4 m
    pasy = ((-.25, .5, "r14_cokol"), (.5, H_WIEZY - 1.7, "r14_tynk_wiezy"), (H_WIEZY - 1.7, H_WIEZY, "r14_wieza_cegla"))
    for (y0, y1, m) in pasy:
        S.luk(g, m, c, t3, n3, R, 0., 90. - a_, y0, y1, seg=8)
        S.luk(g, m, c, t3, n3, R, 90. + a_, 180., y0, y1, seg=8)
        if y1 > 10.4: S.luk(g, m, c, t3, n3, R, 180., 360., max(y0, 10.4), y1, seg=16)   # tył nad dachami
    d0 = R * math.cos(math.radians(a_))                                              # płaskie pole: odległość od osi
    o = c - t3 * .7 + n3 * d0; L = 1.4
    okna = [(.35, 1.05, 2.9, 12.5)]; drz = (.2, 1.2, .18, 2.3)
    for (y0, y1, m) in pasy:
        dz = [(u0, u1, max(v0, y0) - y0, min(v1, y1) - y0) for (u0, u1, v0, v1) in okna + [drz] if v1 > y0 and v0 < y1]
        S.sciana(g, m, o + UP * y0, t3, L, y1 - y0, dz)
    Pq = lambda u, v, d=0.0: o + t3 * u + UP * v - n3 * d
    u0, u1, v0, v1 = okna[0]; G = .14
    for q, kk in (((Pq(u0, v0), Pq(u0, v1), Pq(u0, v1, G), Pq(u0, v0, G)), t3), ((Pq(u1, v0), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u1, v1)), -t3),
                  ((Pq(u0, v1), Pq(u1, v1), Pq(u1, v1, G), Pq(u0, v1, G)), -UP), ((Pq(u0, v0), Pq(u1, v0), Pq(u1, v0, G), Pq(u0, v0, G)), UP)):
        S.quad(g, "opaska", *q, kier=kk)
    S.quad(g, "okno_klatka", Pq(u0, v0, G), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u0, v1, G), t=t3, kier=n3,
           uv1=[(0, 0), (1, 0), (1, (v1 - v0) / 2.7), (0, (v1 - v0) / 2.7)])
    for u in (u0, u1 - .05): S.box(g, "pcv", Pq(u, v0, G - .03), t3, UP, n3, .05, v1 - v0, .03)
    for v in np.arange(v0, v1 + .01, .4): S.box(g, "pcv", Pq(u0, min(v, v1 - .05), G - .03), t3, UP, n3, u1 - u0, .05, .03)
    # drzwi: brązowe, obramienie z klinkieru „na zamek” (o149), płaski daszek, stopień
    u0, u1, v0, v1 = drz; G = .16
    for q, kk in (((Pq(u0, v0), Pq(u0, v1), Pq(u0, v1, G), Pq(u0, v0, G)), t3), ((Pq(u1, v0), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u1, v1)), -t3),
                  ((Pq(u0, v1), Pq(u1, v1), Pq(u1, v1, G), Pq(u0, v1, G)), -UP)):
        S.quad(g, "r14_klinkier", *q, kier=kk)
    S.quad(g, "r14_drzwi_braz", Pq(u0, v0, G), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u0, v1, G), t=t3, kier=n3)
    for (ua, ub) in ((u0, u0 + .07), (u1 - .07, u1)): S.box(g, "r14_drzwi_rama", Pq(ua, v0, G - .03), t3, UP, n3, ub - ua, v1 - v0, .03)
    S.box(g, "r14_drzwi_rama", Pq(u0, v1 - .07, G - .03), t3, UP, n3, u1 - u0, .07, .03)
    S.box(g, "r14_drzwi_rama", Pq(u0 + .12, v0 + .25, G - .025), t3, UP, n3, u1 - u0 - .24, .75, .025)       # płycina dolna
    S.quad(g, "szyba_drzwi", Pq(u0 + .22, v0 + 1.25, G - .01), Pq(u1 - .22, v0 + 1.25, G - .01), Pq(u1 - .22, v1 - .25, G - .01), Pq(u0 + .22, v1 - .25, G - .01), t=t3, kier=n3)
    S.box(g, "stal", Pq(u1 - .2, v0 + 1.0, G - .01), t3, UP, n3, .12, .03, .05)
    k = 0; v = v0
    while v < v1 - .05:                                                             # klinkier: na przemian dłuższy i krótszy
        dl = .26 if k % 2 == 0 else .15; hh = min(.19, v1 - v)
        S.box(g, "r14_klinkier", Pq(u0 - dl, v, 0), t3, UP, n3, dl, hh - .012, .025, bez=("-z",))
        S.box(g, "r14_klinkier", Pq(u1, v, 0), t3, UP, n3, dl, hh - .012, .025, bez=("-z",)); v += .19; k += 1
    S.box(g, "r14_daszek", Pq(u0 - .3, v1 + .12, 0), t3, UP, n3, u1 - u0 + .6, .07, .65)
    S.box(g, "beton_schody", Pq(u0 - .25, -.25, 0), t3, UP, n3, u1 - u0 + .5, .25 + v0, .7)
    # czapka wieży: blacha na krawędzi, dach z papy
    S.luk(g, "obrobka", c, t3, n3, R + .04, 0., 360., H_WIEZY - .02, H_WIEZY + .06, seg=24)
    dysk(S, g, "papa", c, R + .04, H_WIEZY + .06)
    return Point(c[0], c[2]).buffer(R + .05, 12)


# ---------------- aneks: szkółka kickboxingu GOLDEN DRAGON ----------------
def aneks(S, g="aneks"):
    """Parterowy aneks przed nr 18 (o148 na wprost, o149/o150 od wschodu): ochrowy tynk, cokół w trzy pasy klinkieru,
    zaokrąglone naroża od ulicy, trójdzielne okno z plakatami w dolnych polach, na wschodniej ścianie baner. Nazwa wg
    decyzji właściciela (30.11): GOLDEN DRAGON — szkółka kickboxingu (było: Centrum Sportu Grabarek)."""
    s0, s1, wf = ANEKS; H = H_ANEKSU; rE, rW = .4, .9; mat = "r14_tynk_aneks"
    PASY = ((.24, .39), (.56, .71), (.9, 1.05))
    okno = OKNO_ANEKSU
    # ściany: wschodnia (patrzy na wschód), front, zachodnia; łuki w narożach
    oE = P3(s0, 0., 0.); LE = -wf - rE                              # wschodnia: od lica budynku na północ
    S.sciana(g, mat, oE + UP * -.25, n3, LE, H + .25)
    oN = P3(s0 + rE, 0., wf); LN = s1 - rW - (s0 + rE)
    S.sciana(g, mat, oN + UP * -.25, t3, LN, H + .25, [(okno[0] - s0 - rE, okno[1] - s0 - rE, okno[2] + .25, okno[3] + .25)])
    oW = P3(s1, 0., wf + rW); LW = -(wf + rW)                       # zachodnia: od narożnika na południe do lica budynku
    S.sciana(g, mat, oW + UP * -.25, m3, LW, H + .25)
    cE = P3(s0 + rE, 0., wf + rE); cW = P3(s1 - rW, 0., wf + rW)
    S.luk(g, mat, cE, -t3, n3, rE, 0., 90., -.25, H, seg=8)
    S.luk(g, mat, cW, n3, t3, rW, 0., 90., -.25, H, seg=10)
    for (y0, y1) in PASY:                                           # pasy klinkieru 1,5 cm przed licem, dookoła
        e = .015
        S.box(g, "r14_klinkier", oE + UP * y0, n3, UP, -t3, LE, y1 - y0, e, bez=("-z",))
        S.box(g, "r14_klinkier", oN + UP * y0, t3, UP, n3, LN, y1 - y0, e, bez=("-z",))
        S.box(g, "r14_klinkier", oW + UP * y0, m3, UP, t3, LW, y1 - y0, e, bez=("-z",))
        S.luk(g, "r14_klinkier", cE, -t3, n3, rE + e, 0., 90., y0, y1, seg=8)
        S.luk(g, "r14_klinkier", cW, n3, t3, rW + e, 0., 90., y0, y1, seg=10)
    # attyka z obróbką i dach z papy
    obr = [P2(s0, 0.)] + [P2(s0 + rE - rE * math.cos(f), wf + rE - rE * math.sin(f)) for f in np.radians(np.linspace(0, 90, 7))] + \
          [P2(s1 - rW + rW * math.sin(f), wf + rW - rW * math.cos(f)) for f in np.radians(np.linspace(0, 90, 9))] + [P2(s1, 0.)]
    Pa = Polygon([tuple(p) for p in obr]).buffer(0)
    ogolny.dach_plaski(S, g, shapely.geometry.polygon.orient(Pa, 1.0), H - .35, .35, "papa")
    # okno: ościeża, białe ramy, trzy pola; góra — szkło z wnętrzem sali, dół — plakaty szkółki
    o = P3(0., 0., wf); Pq = lambda s, v, d=0.0: o + t3 * s + UP * v - n3 * d
    u0, u1, v0, v1 = okno; G = .14; vs = SLEMIE_ANEKSU
    for q, kk in (((Pq(u0, v0), Pq(u0, v1), Pq(u0, v1, G), Pq(u0, v0, G)), t3), ((Pq(u1, v0), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u1, v1)), -t3),
                  ((Pq(u0, v1), Pq(u1, v1), Pq(u1, v1, G), Pq(u0, v1, G)), -UP)):
        S.quad(g, "opaska", *q, kier=kk)
    S.box(g, "parapet", Pq(u0 - .04, v0 - .03, G + .005), t3, UP, n3, u1 - u0 + .08, .03, G + .06)
    us = [u0, u0 + (u1 - u0) * .335, u0 + (u1 - u0) * .665, u1]
    for u in us: S.box(g, "pcv", Pq(min(max(u - .04, u0), u1 - .08), v0, G - .04), t3, UP, n3, .08, v1 - v0, .05)
    for v in (v0, vs - .04, v1 - .08): S.box(g, "pcv", Pq(u0, v, G - .04), t3, UP, n3, u1 - u0, .08, .05)
    for i, (ua, ub) in enumerate(zip(us, us[1:])):                  # 30.11 17:36: górne pola — prawdziwe szkło (za nim sala worków)
        a_, b_ = ua + .04, ub - .04
        S.quad(g, "gd_szyba", Pq(a_, vs + .04, G), Pq(b_, vs + .04, G), Pq(b_, v1 - .08, G), Pq(a_, v1 - .08, G), t=t3, kier=n3)
        S.quad(g, "gd_szyba", Pq(a_, vs + .04, G + .004), Pq(b_, vs + .04, G + .004), Pq(b_, v1 - .08, G + .004), Pq(a_, v1 - .08, G + .004), t=-t3, kier=-n3)
        S.quad(g, "gd_plakaty", Pq(a_, v0 + .08, G), Pq(b_, v0 + .08, G), Pq(b_, vs - .04, G), Pq(a_, vs - .04, G), t=t3, kier=n3,
               uv1=[(i / 3 + .01, 0), ((i + 1) / 3 - .01, 0), ((i + 1) / 3 - .01, 1), (i / 3 + .01, 1)])
    # baner na wschodniej ścianie (o149, o150): prawie cała ściana nad pasami klinkieru
    bw0, bw1 = -.35, wf + rE + .15
    a = P3(s0, 1.2, bw0) - t3 * .03; b_ = P3(s0, 1.2, bw1) - t3 * .03
    S.box(g, "r14_listwa", a - UP * .04 - n3 * .04 + t3 * .01, n3, UP, -t3, float(np.linalg.norm(b_ - a)) + .08, 2.9 + .08, .02, bez=("-z",))
    karta(S, g, "gd_baner", a - t3 * .012, b_ - t3 * .012, 2.9, -t3)
    S.box(g, "lampa", Pq(22.65, 3.05, -.02), t3, UP, n3, .12, .12, .1)
    # 30.11 18:23 (właściciel: „lepiej szyld 3D na wejściu”): nad oknem czarna listwa na całą szerokość lica i złote litery
    # przestrzenne GOLDEN DRAGON (5 cm grubości, 3 cm przed listwą)
    f0, f1 = s0 + rE + .1, s1 - rW - .1; sc_ = (f0 + f1) / 2
    S.box(g, "r14_listwa", P3(f0, 3.74, wf), t3, UP, n3, f1 - f0, .54, .03, bez=("-z",))
    hl = min(.34, (f1 - f0 - .3) / szer_tekstu("GOLDEN DRAGON"))
    litery_3d(S, g, "gd_zloto", "GOLDEN DRAGON", P3(sc_, 4.01 - hl / 2, wf - .03), n3, hl, .05)                       # mała oprawa nad oknem (o148)
    return Pa


def lampa_kula(S, g, c, kier):
    """Kinkiet z kulą na wsporniku (o147: na słupkach furtki)."""
    S.box(g, "r14_kute", c - UP * .02 - nrm(np.cross(UP, kier)) * .04, nrm(np.cross(UP, kier)), UP, kier, .08, .16, .03)
    S.rura(g, "r14_kute", c, c + kier * .22, .012, seg=5)
    S.rura(g, "r14_kute", c + kier * .22, c + kier * .22 + UP * .1, .012, seg=5)
    S.rura(g, "r14_kute", c + kier * .22 + UP * .1, c + kier * .22 + UP * .14, .05, seg=8)
    kula(S, g, "r14_klosz", c + kier * .22 + UP * .27, .14)
    S.rura(g, "r14_kute", c + kier * .22 + UP * .39, c + kier * .22 + UP * .45, .04, seg=6)


def slupek(S, g, s, w, h, a=.42, mat="r14_cegla"):
    """Ceglany słupek z czapką (środek s, w)."""
    S.box(g, mat, P3(s - a / 2, -.1, w - a / 2), t3, UP, m3, a, h + .1, a, bez=("-y",))
    S.box(g, "r14_czapka", P3(s - a / 2 - .04, h, w - a / 2 - .04), t3, UP, m3, a + .08, .07, a + .08)


def wejscie_i_taras(S, g="taras"):
    """Wejście „16” (o147, o148): dwa ceglane słupki z kinkietami, kuta furtka w łuku, nad nią szyld, w głębi szare drzwi
    w ścianie nr 16; dalej taras pod daszkiem z brązowej płyty falistej — murek z cegły, słupki, kute kraty, białe firany."""
    wF = -5.0                                                        # linia słupków (o148: cofnięte względem frontu aneksu)
    sL, sP, sT1 = 24.0, 25.6, 35.8                                   # słupki furtki (o148: lewy tuż za zachodnią ścianą aneksu), koniec tarasu
    for s in (sL, sP):
        slupek(S, g, s, wF, 2.5)
        lampa_kula(S, g, P3(s, 1.85, wF - .21), n3)
    # furtka dwuskrzydłowa w łuku (kuta, wycinana tekstura)
    # 30.11 17:36 (właściciel: „tam musi być wejście”): oba skrzydła otwarte do środka, na oścież przy słupkach
    szer_f = (sP - .21) - (sL + .21)
    for (sh, u0, u1) in ((sL + .23, 0., .5), (sP - .23, 1., .5)):                # zawias przy słupku (u tekstury 0 albo 1), wolna krawędź w głąb
        q = [P3(sh, .05, wF + .02), P3(sh, .05, wF + .02 + szer_f / 2), P3(sh, 2.5, wF + .02 + szer_f / 2), P3(sh, 2.5, wF + .02)]
        uv = [(u0, 0), (u1, 0), (u1, 1), (u0, 1)]
        S.tri_list(g, "r14_furtka", q, t3, m3, uv, uv, [0, 1, 2, 0, 2, 3]); S.tri_list(g, "r14_furtka", q, -t3, m3, uv, uv, [0, 2, 1, 0, 3, 2])
    # szyld nad furtką (o147): czarna tablica w ramie na słupkach, złoty napis
    sa, sb = 24.05, 25.55
    S.box(g, "r14_listwa", P3(sa - .05, 2.55, wF - .12), t3, UP, n3, sb - sa + .1, .86, .05)
    S.box(g, "gd_zloto", P3(sa - .07, 2.53, wF - .13), t3, UP, n3, sb - sa + .14, .9, .03)                 # złota rama za tablicą
    oc = P3((sa + sb) / 2, 0., wF - .17); szer_ = sb - sa - .12                                          # 18:23: litery wypukłe (3 cm) zamiast naklejki
    h1 = min(.2, szer_ / szer_tekstu("GOLDEN DRAGON")); h2 = min(.17, szer_ * .86 / szer_tekstu("KICKBOXING"))
    litery_3d(S, g, "gd_zloto", "GOLDEN DRAGON", oc + UP * 3.05, n3, h1, .03)
    litery_3d(S, g, "linia_biala", "KICKBOXING", oc + UP * 2.72, n3, h2, .03)
    S.box(g, "gd_zloto", oc + UP * 2.955 - t3 * szer_ * .4, t3, UP, n3, szer_ * .8, .015, .012, bez=("-z",))
    # przejście: po prawej ściana z cegły do budynku (po lewej ściana aneksu), posadzka z kostki (teren)
    S.box(g, "r14_cegla", P3(sP - .04, -.1, wF + .2), t3, UP, m3, .25, 2.6, -wF - .2, bez=("-y",))
    S.box(g, "r14_czapka", P3(sP - .08, 2.5, wF + .2), t3, UP, m3, .33, .06, -wF - .2)
    # daszek nad przejściem (za szyldem) i nad tarasem: brązowa płyta falista ze spadkiem do ulicy, belka czołowa, krokwie
    wO = wF - .35; yF, yB = 2.62, 3.45
    yR = lambda w: yF + (yB - yF) * (w - wO) / (0. - wO)
    for (sa_, sb_, wa) in ((ANEKS[1] - .05, sP + .21, wF + .15), (sP + .21, sT1 + .15, wO)):
        A, Bq, C, D = P3(sa_, yR(wa), wa), P3(sb_, yR(wa), wa), P3(sb_, yB, 0.), P3(sa_, yB, 0.)
        S.quad(g, "r14_onduline", A, Bq, C, D, kier=UP)
        S.quad(g, "r14_onduline_spod", D - UP * .03, C - UP * .03, Bq - UP * .03, A - UP * .03, kier=-UP)
    S.box(g, "r14_belka", P3(sP + .16, yF - .2, wF - .08), t3, UP, m3, sT1 - sP + .05, .2, .12)
    slupy = [sP + k * (sT1 - sP) / 5 for k in range(6)]
    for s in slupy[1:]:
        slupek(S, g, s, wF, 2.42, a=.4)
    for s in slupy:                                                  # krokwie
        A = P3(s - .05, yR(wF - .3) - .13, wF - .3); Bq = P3(s - .05, yB - .13, 0.)
        dl = float(np.linalg.norm(Bq - A)); kk = (Bq - A) / dl; gora = nrm(np.cross(t3, kk)); gora = gora if gora[1] > 0 else -gora
        S.box(g, "r14_belka", A, kk, gora, t3, dl, .1, .1)
    # murek, kraty i firany w przęsłach
    for sa_, sb_ in zip(slupy, slupy[1:]):
        a0, b0 = sa_ + .21, sb_ - .2
        S.box(g, "r14_cegla", P3(a0, -.1, wF - .12), t3, UP, m3, b0 - a0, 1.0, .24, bez=("-y",))
        S.box(g, "r14_czapka", P3(a0, .9, wF - .15), t3, UP, m3, b0 - a0, .05, .3)
        karta(S, g, "r14_krata", P3(a0, .95, wF), P3(b0, .95, wF), 1.4, n3, dwustronna=True)
        firany(S, g, a0, b0, wF + .14, .98, 2.38)
    # zachodni koniec tarasu: murek z kratą do ściany budynku
    S.box(g, "r14_cegla", P3(sT1 - .12, -.1, wF + .2), t3, UP, m3, .24, 1.0, -wF - .2, bez=("-y",))
    S.box(g, "r14_czapka", P3(sT1 - .15, .9, wF + .2), t3, UP, m3, .3, .05, -wF - .2)
    karta(S, g, "r14_krata", P3(sT1, .95, wF + .2), P3(sT1, .95, 0.), 1.4, t3, dwustronna=True)
    # drzwi wejścia (o147): szare, z małym okienkiem — w ścianie nr 16 za furtką; skrzydło otwarte do środka i ościeże na całą
    # grubość ściany rysuje golden_dragon.zbuduj, tu sama ościeżnica od zewnątrz
    u0, u1, v0, v1 = DRZWI16[0], DRZWI16[1], .12, 2.22
    o = P3(0., 0., 0.); Pq = lambda u, v, d=0.0: o + t3 * u + UP * v - n3 * d
    for (ua, ub) in ((u0 - .06, u0), (u1, u1 + .06)): S.box(g, "r14_drzwi_rama", Pq(ua, v0, 0.), t3, UP, n3, ub - ua, v1 - v0 + .06, .03, bez=("-z",))
    S.box(g, "r14_drzwi_rama", Pq(u0, v1, 0.), t3, UP, n3, u1 - u0, .06, .03, bez=("-z",))


def firany(S, g, s0, s1, w, y0, y1):
    """Białe firany tarasu upięte na boki (o147, o148): w każdym przęśle dwie połówki zebrane w połowie wysokości."""
    L = s1 - s0; ym = y0 + (y1 - y0) * .42
    for (sa, sm, sb) in ((s0, s0 + L * .2, s0 + L * .5), (s1, s1 - L * .2, s1 - L * .5)):
        A = P3(sa, y1, w); Bq = P3(sb, y1, w); C = P3(sa + (sm - sa) * .5, ym, w); D = P3(sa, y0, w); E = P3(sm, y0, w)
        for tri in ((A, Bq, C), (C, E, D), (A, C, D)):
            for kk in (n3, -n3):
                q = list(tri)
                if np.dot(np.cross(q[1] - q[0], q[2] - q[0]), kk) < 0: q = [q[0], q[2], q[1]]
                S.tri_list(g, "r14_firana", q, kk, t3, [(float(np.dot(x, t3)), x[1]) for x in q], None, [0, 1, 2])


def plot_22(S, g="plot22"):
    """Płot przed 22 i 22A (o149, o152): ceglane słupki z czapkami, podmurówka, przęsła z czarnych prętów; furtka na osi
    drzwi nr 22; dojście do drzwi wieży otwarte. W ogródku tablica BAR ze strzałką (o152) — bokiem do ulicy, czytelna
    z chodnika z obu stron."""
    wP = -2.6
    slupki = [(-4.8, wP), (-2.15, wP), (.15, wP), (3.0, wP), (5.85, wP), (-4.8, -.4), (-4.8, 1.75)]     # o149: słupki co ~2,3–2,9 m
    for (s, w) in slupki: slupek(S, g, s, w, 1.35, a=.38)
    odc = [((-4.8, wP), (-2.15, wP)), ((-2.15, wP), (.15, wP)), ((1.62, wP), (3.0, wP)), ((3.0, wP), (5.85, wP)),
           ((-4.8, wP), (-4.8, -.4)), ((-4.8, -.4), (-4.8, 1.75))]
    for (a, b_) in odc:
        A = P3(a[0], 0., a[1]); Bq = P3(b_[0], 0., b_[1]); L = float(np.linalg.norm(Bq - A)); t = (Bq - A) / L; n = nrm(np.cross(UP, t))
        d0 = .19 if (a in slupki) else .0; d1 = .19 if (b_ in slupki) else .0
        A2 = A + t * d0; L2 = L - d0 - d1
        S.box(g, "r14_cegla", A2 - UP * .1 - n * .11, t, UP, n, L2, .4, .22, bez=("-y",))
        S.box(g, "r14_kute", A2 + UP * 1.12 - n * .02, t, UP, n, L2, .04, .04)
        S.quad(g, "balustrada_prety", A2 + UP * .3, A2 + t * L2 + UP * .3, A2 + t * L2 + UP * 1.14, A2 + UP * 1.14)
        S.quad(g, "balustrada_prety", A2 + t * L2 + UP * .3, A2 + UP * .3, A2 + UP * 1.14, A2 + t * L2 + UP * 1.14)
    S.box(g, "r14_kute", P3(1.58, 0., wP - .03), t3, UP, m3, .06, 1.2, .06)                                  # słupek furtki
    # furtka (uchylona do środka): rama i pręty
    A = P3(.36, .08, wP); Bq = P3(.36 + 1.2 * .5, .08, wP + 1.2 * .87); t = nrm(Bq - A); n = nrm(np.cross(UP, t)); L = 1.2
    for y in (0., 1.0): S.box(g, "r14_kute", A + UP * y - n * .015, t, UP, n, L, .03, .03)
    for u in (0., L - .03): S.box(g, "r14_kute", A + t * u - n * .015, t, UP, n, .03, 1.03, .03)
    S.quad(g, "balustrada_prety", A, A + t * L, A + t * L + UP * 1.0, A + UP * 1.0); S.quad(g, "balustrada_prety", A + t * L, A, A + UP * 1.0, A + t * L + UP * 1.0)
    # tablica BAR ze strzałką na słupku (o152: między drzwiami a oknem nr 22)
    c = P3(2.9, 0., -1.6)
    S.rura(g, "stal_ocynk", c, c + UP * 2.75, .03, seg=6)
    S.box(g, "r14_listwa", c + UP * 1.33 + n3 * .38 - t3 * .035, -n3, UP, t3, .76, 1.4, .07)
    karta(S, g, "r14_tablica_bar", c + UP * 1.35 - n3 * .36 - t3 * .045, c + UP * 1.35 + n3 * .36 - t3 * .045, 1.36, -t3)   # od wschodu
    karta(S, g, "r14_tablica_bar", c + UP * 1.35 + n3 * .36 + t3 * .045, c + UP * 1.35 - n3 * .36 + t3 * .045, 1.36, t3)     # od zachodu


def krzewy(S, R):
    """Krzewy za płotem 22 (o149: hortensje przy narożniku i przy furtce, iglak przy wieży) — te same karty co żywopłoty."""
    import wyposazenie as W_
    for (s0, s1, w) in ((-4.1, -2.7, -1.7), (3.6, 4.7, -1.3), (4.9, 5.9, -1.5)):
        W_.zywoplot(S, [tuple(P2(s0, w)), tuple(P2(s1, w))], R)


def pojemnik(S, g, c, t, mat, duzy=True):
    """Pojemnik na odpady na kółkach (o148): 1100 l — skrzynia zwężona ku dołowi z listwą pod krawędzią i czopami, pokrywa
    wypukła (łuk z pięciu pasów), cztery kółka na widełkach; 240 l — wąski, z pokrywą skośną i dwoma kołami."""
    n = np.array([-t[2], 0., t[0]])
    sx, sy, sz = (1.36, 1.02, 1.06) if duzy else (.58, .92, .72)
    y0 = .2 if duzy else .06; zw = .82 if duzy else .78                     # zwężenie dna
    Pq = lambda u, y, v: c + t * u + UP * y + n * v
    dol = [(-sx / 2 * zw, -sz / 2 * zw), (sx / 2 * zw, -sz / 2 * zw), (sx / 2 * zw, sz / 2 * zw), (-sx / 2 * zw, sz / 2 * zw)]
    gora = [(-sx / 2, -sz / 2), (sx / 2, -sz / 2), (sx / 2, sz / 2), (-sx / 2, sz / 2)]
    for k in range(4):
        (a0, b0), (a1, b1) = dol[k], dol[(k + 1) % 4]; (c0, e0), (c1, e1) = gora[k], gora[(k + 1) % 4]
        mid = Pq((a0 + a1) / 2, 0, (b0 + b1) / 2) - c
        S.quad(g, mat, Pq(a0, y0, b0), Pq(a1, y0, b1), Pq(c1, y0 + sy, e1), Pq(c0, y0 + sy, e0), kier=nrm(np.array([mid[0], 0., mid[2]])))
    S.quad(g, mat, *[Pq(u, y0, v) for (u, v) in dol], kier=-UP)
    S.box(g, mat, Pq(-sx / 2 - .03, y0 + sy - .1, -sz / 2 - .03), t, UP, n, sx + .06, .07, sz + .06)       # listwa pod krawędzią
    hl = .16 if duzy else .1; seg = 5                                        # pokrywa: łuk w przekroju (oś wzdłuż t)
    for k in range(seg):
        f0, f1 = math.pi * k / seg, math.pi * (k + 1) / seg
        v0, v1 = -math.cos(f0) * (sz / 2 + .03), -math.cos(f1) * (sz / 2 + .03); h0, h1 = math.sin(f0) * hl, math.sin(f1) * hl
        fm = (f0 + f1) / 2
        S.quad(g, mat, Pq(-sx / 2 - .03, y0 + sy + h0, v0), Pq(sx / 2 + .03, y0 + sy + h0, v0), Pq(sx / 2 + .03, y0 + sy + h1, v1), Pq(-sx / 2 - .03, y0 + sy + h1, v1),
               kier=nrm(UP * math.sin(fm) * (sz / 2) - n * math.cos(fm) * hl))
    for sg in (-1, 1):                                                       # czoła pokrywy i czopy do podnoszenia
        pts = [Pq(sg * (sx / 2 + .03), y0 + sy, 0)] + [Pq(sg * (sx / 2 + .03), y0 + sy + math.sin(math.pi * k / seg) * hl, -math.cos(math.pi * k / seg) * (sz / 2 + .03)) for k in range(seg + 1)]
        for k in range(1, seg + 1):
            tri = [pts[0], pts[k], pts[k + 1]]
            if np.dot(np.cross(tri[1] - tri[0], tri[2] - tri[0]), t * sg) < 0: tri = [tri[0], tri[2], tri[1]]
            S.tri_list(g, mat, tri, t * sg, n, [(0, 0), (.1, .1), (.2, 0)], None, [0, 1, 2])
        if duzy: S.rura(g, mat, Pq(sg * (sx / 2 + .03), y0 + sy - .25, 0), Pq(sg * (sx / 2 + .12), y0 + sy - .25, 0), .035, seg=6)
    kola = ((-.42, -.38), (.42, -.38), (-.42, .38), (.42, .38)) if duzy else ((-.3, .36), (.3, .36))
    for (u, v) in kola:
        w_ = Pq(u * sx * zw, .09 if duzy else .1, v * sz * zw)
        S.rura(g, "opona", w_ - t * .03, w_ + t * .03, .09 if duzy else .1, seg=8)
        if duzy: S.box(g, "stal_ocynk", w_ - t * .045 - n * .02 + UP * .02, t, UP, n, .09, y0 - .1, .04)


def lukarna(S, g, sc, szer, tynk, dach):
    """Lukarna w połaci od ulicy (o148: nad 18 szeroka z dwudzielnym oknem, nad 20 mniejsza)."""
    tg = math.tan(math.radians(SPADEK)); ok = .35; y0 = OKAP + .02
    yr = lambda w: y0 + tg * (w + ok)
    wF = .75; yB = yr(wF) - .05; hl = 1.25; yT = yB + hl
    o = P3(sc - szer / 2, 0., wF)
    ow = min(szer - .5, 1.5)
    S.sciana(g, tynk, o + UP * yB, t3, szer, hl, [((szer - ow) / 2, (szer + ow) / 2, .3, 1.1)])
    B.okno(g, o, t3, n3, (szer - ow) / 2, (szer + ow) / 2, yB + .3, yB + 1.1, "okno", 3)
    wB = wF + (yT - yr(wF)) / tg                                        # policzki do połaci
    for u, kk in ((0., -t3), (szer, t3)):
        a = o + t3 * u + UP * yB; b_ = o + t3 * u + UP * yT; c = P3(sc - szer / 2 + u, yT, wB)
        q = [a, b_, c] if np.dot(np.cross(b_ - a, c - a), kk) > 0 else [a, c, b_]
        S.tri_list(g, tynk, q, kk, m3, [(0, 0), (0, hl), (wB - wF, hl)] if q[1] is b_ else [(0, 0), (wB - wF, hl), (0, hl)], None, [0, 1, 2])
    td = math.tan(math.radians(7)); e = .15                             # daszek pulpitowy 7°
    yD = lambda w: yT + .05 + td * (w - wF + e)
    wD = (yT + .05 + td * (e - wF) - y0 - tg * ok) / (tg - td)
    A, Bq = P3(sc - szer / 2 - e, yD(wF - e), wF - e), P3(sc + szer / 2 + e, yD(wF - e), wF - e)
    C, D = P3(sc + szer / 2 + e, yD(wD), wD), P3(sc - szer / 2 - e, yD(wD), wD)
    S.quad(g, dach, A, Bq, C, D, kier=UP)
    S.box(g, "obrobka", A - UP * .05, t3, UP, m3, szer + 2 * e, .05, .04)


# ---------------- pierzeja 14–22A ----------------
def pierzeja(P_osm, nazwa="pierzeja"):
    """Cały rząd z obrysu OSM w217962120. Zwraca (siatka, opis, obrys rzeczywisty do wycięcia z terenu, wielokąty kostki, trawy,
    modele właściciela i światła do sali GOLDEN DRAGON)."""
    import golden_dragon as GD
    S = Siatka(); stare = (B.S, B.okno_nr[0], B.POZIOM0, B.KOND)
    B.S = S; B.okno_nr[0] = 0; B.POZIOM0, B.KOND = FFL[0], KOND
    try:
        P = P_osm.buffer(0)
        glowny = P.intersection(_pas(-200, 200, 0.0, 80.0))            # bez aneksu (ten ma własną bryłę)
        czesci = {}
        # 30.11 17:36: parter nr 18–16 z oficyną to sala GOLDEN DRAGON — nr 18 i 16 z oficyną jako jedna bryła (bez ściany
        # w środku sali); oficyna (w > 11,8 m) odjęta od sąsiednich nr 20 i 14
        oficyna = glowny.intersection(_pas(16.5, 31.5, 11.8, 80.0)).buffer(0)
        pasma = dict(SEG); pasma["18-16"] = (SEG["18"][0], SEG["16"][1]); del pasma["18"], pasma["16"]
        for k, (sa, sb) in pasma.items():
            if k == "22A":
                q = glowny.intersection(_pas(sa, 0.0, 1.7, 80.0)).union(_pas(sa, 0.0, 1.7, 4.0))
            else:
                q = glowny.intersection(_pas(sa, sb)).union(_pas(sa, sb, 0.0, 2.5))
                q = q.union(oficyna) if k == "18-16" else q.difference(oficyna)
            q = q.buffer(0)
            czesci[k] = max(getattr(q, "geoms", [q]), key=lambda x: x.area).simplify(.05)
        zach = glowny.intersection(_pas(SEG["14"][1], 200.0)).buffer(0)
        zach = max(getattr(zach, "geoms", [zach]), key=lambda x: x.area)
        czesci["12-10A"] = zach
        pomin = lambda a, b, n: n[0] * -M2[0] + n[2] * -M2[1] > .9      # ściany od ulicy rysuje ten plik
        tyl = (float(M2[0]), float(M2[1]))
        wsp = dict(kond=3, h_kond=KOND, parter=FFL[1], h_cokol=1.0, cokol="r14_cokol", okna=(3.0, 1.2, 1.4, .95), okna_kier=tyl, pomin=pomin)
        SP = {"22A": dict(wsp, h_kond=2.15, attyka=.75, tynk="r14_tynk_22", okna=(3.0, 1.2, 1.0, .95)),
              "22": dict(wsp, attyka=.75, tynk="r14_tynk_22"),
              "20": dict(wsp, attyka=.45, tynk="r14_tynk_20", dach="kamienica", dach_mat="r14_dachowka", spadek=SPADEK, kalenica_max=KALENICA),
              "18-16": dict(wsp, attyka=.45, tynk="r14_tynk_18", dach="kamienica", dach_mat="r14_dachowka", spadek=SPADEK, kalenica_max=KALENICA),
              "14": dict(wsp, attyka=.45, tynk="r14_tynk_18", dach="kamienica", dach_mat="r14_dachowka", spadek=SPADEK, kalenica_max=KALENICA),
              # 12 i 10A: brak zdjęć — ta sama wysokość i dach co sąsiedzi (ZAŁOŻENIE), okna w zwykłym rytmie także od ulicy
              "12-10A": dict(kond=3, h_kond=KOND, parter=FFL[1], h_cokol=1.0, cokol="r14_cokol", okna=(3.0, 1.2, 1.4, .95), attyka=.45,
                             tynk="r14_tynk_20", dach="kamienica", dach_mat="r14_dachowka", spadek=SPADEK, kalenica_max=KALENICA)}
        tylne = []                                                          # tylna ściana oficyny (wspólna z w217962142): z drzwiami do szatni

        def pomin_1816(a, b, n):
            if pomin(a, b, n): return True
            if n[0] * M2[0] + n[2] * M2[1] > .9 and SW(((a + b) / 2)[[0, 2]])[1] > 19.0 and float(np.linalg.norm(b - a)) > 6:
                tylne.append((np.array(a, float), np.array(b, float), np.array(n, float))); return True
            return False
        SP["18-16"] = dict(SP["18-16"], pomin=pomin_1816)
        for k, q in czesci.items():
            inni = shapely.unary_union([x for kk, x in czesci.items() if kk != k])
            Sc = ogolny.zbuduj(q, dict(SP[k], slepe=inni), nazwa)
            for (g_, m_), cz in Sc.dane().items():
                dd = S._c("r" + k, m_); b0 = len(dd["v"])
                for f in ("v", "n", "t", "uv", "uv1"): dd[f] += cz[f]
                dd["i"] += [b0 + x for x in cz["i"]]
        B.S = S; B.POZIOM0, B.KOND = FFL[0], KOND
        for (a_, b_, n_) in tylne:                                           # ściana bez okien (za nią oficyna), otwór drzwi do szatni
            L_ = float(np.linalg.norm(b_ - a_)); t_ = (b_ - a_) / L_
            us = sorted(float(np.dot(P3(sd, 0., 20.9) - a_, t_)) for sd in (GD.DRZWI_SZATNI[0] - .04, GD.DRZWI_SZATNI[1] + .04))
            S.sciana("r18-16", "r14_tynk_18", a_ - UP * .25, t_, L_, OKAP + .25, [(us[0], us[1], GD.F + .25, 2.15 + .04 + .25)])
        # ---- 22A: front cofnięty 1,7 m, balkon w narożniku uskoku, drzwi balkonowe w łuku (o149, o152) ----
        g = "r22A"; sa, sb = SEG["22A"]; wf = 1.7
        ok = [(-3.25, -1.95, R0[0], R0[1], "okno", 0), (-3.25, -1.95, R1[0], R1[1], "okno", 1), (-3.15, -2.35, 7.45, 7.9, "klatka", 2),
              (-3.1, -2.1, .3, .7, "piwnica", 0)]
        luk = (-.8, -.2, FFL[1] + .05, FFL[1] + 1.95)                        # drzwi w łuku: prostokąt + półkole r 0,3
        r_ = (luk[1] - luk[0]) / 2
        ok2 = ok + [(luk[0], luk[1], luk[2], luk[3] + r_, "pusty", 1)]
        sciana(S, g, "r14_cokol", sa, sb, wf, -.25, 1.0, ok2)
        sciana(S, g, "r14_tynk_22", sa, sb, wf, 1.0, H22A, ok2)
        o = P3(sa, 0., wf)
        B.okno(g, o, t3, n3, luk[0] - sa, luk[1] - sa, luk[2], luk[3], "drzwi", 1)
        uc = (luk[0] + luk[1]) / 2 - sa; Pq = lambda u, v, d=0.0: o + t3 * u + UP * v - n3 * d
        fs = np.radians(np.linspace(180, 0, 9)); arc = [(uc + r_ * math.cos(f), luk[3] + r_ * math.sin(f)) for f in fs]
        for (rog, pts_) in (((luk[0] - sa, luk[3] + r_), arc[:5]), ((luk[1] - sa, luk[3] + r_), arc[4:])):       # naroża nad łukiem
            for (p_, q_) in zip(pts_, pts_[1:]):
                tri = [Pq(*rog), Pq(*p_), Pq(*q_)]
                if np.dot(np.cross(tri[1] - tri[0], tri[2] - tri[0]), n3) < 0: tri = [tri[0], tri[2], tri[1]]
                S.tri_list(g, "r14_tynk_22", tri, n3, t3, [(float(np.dot(x, t3)), x[1]) for x in tri], None, [0, 1, 2])
        for (p_, q_) in zip(arc, arc[1:]):                                                                    # ościeże łuku i szyba
            S.quad(g, "opaska", Pq(*p_), Pq(*q_), Pq(*q_, .12), Pq(*p_, .12), kier=Pq(uc, luk[3], .06) - (Pq(*p_, .06) + Pq(*q_, .06)) / 2)
            tri = [Pq(uc, luk[3], .14), Pq(*p_, .14), Pq(*q_, .14)]
            if np.dot(np.cross(tri[1] - tri[0], tri[2] - tri[0]), n3) < 0: tri = [tri[0], tri[2], tri[1]]
            S.tri_list(g, "okno_klatka", tri, n3, t3, [(0, 0), (.5, .5), (1, 0)], [(0, 0), (.5, .5), (1, 0)], [0, 1, 2])
        balkon(S, g, o, t3, n3, -1.8 - sa, 0.0 - sa, FFL[1], G=1.45)
        ys = [1.5 + k * 1.55 for k in range(6)]
        rowki(S, g, "r14_rowek", o, t3, n3, sb - sa, [y for y in ys if y < H22A - .2], [(a - sa, b - sa, v0, v1) for (a, b, v0, v1, *_r) in ok2])
        # szczyt wschodni 22A i uskok 22 (bez okien — o152): te same linie
        pts = list(shapely.geometry.polygon.orient(czesci["22A"], 1.0).exterior.coords)
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            a = np.array([x0, 0., z0]); b_ = np.array([x1, 0., z1]); L = float(np.linalg.norm(b_ - a))
            if L < 3: continue
            t = (b_ - a) / L; n = nrm(np.cross(UP, t))
            if czesci["22A"].contains(Point(*((a + b_) / 2 + n * .4)[[0, 2]])): a, b_, t, n = b_, a, -t, -n
            if n @ -t3 > .8: rowki(S, g, "r14_rowek", a, t, n, L, [y for y in ys if y < H22A - .2])
        rowki(S, "r22", "r14_rowek", P3(0., 0., 1.7), n3, -t3, 1.7, [y for y in ys if H22A < y < H22 - .2 or y < H22A - .2])
        # ---- 22: klatka z drzwiami pod daszkiem, wąskie okna klatki, okno w osi, szczeliny (o149, o152) ----
        g = "r22"; sa, sb = 0.0, S_WIEZY - R_WIEZY + .25
        ok = [(1.05, 1.65, 3.5, 6.4, "klatka", 1), (1.05, 1.65, 7.3, 9.8, "klatka", 2),
              (3.35, 3.55, 2.75, 3.45, "szczelina", 0), (3.35, 3.55, 5.9, 6.6, "szczelina", 1),
              (4.25, 5.55, R0[0], R0[1], "okno", 0), (4.25, 5.55, R1[0], R1[1], "okno", 1), (4.25, 5.55, R2[0], R2[1], "okno", 2),
              (4.4, 5.4, .3, .7, "piwnica", 0), (.85, 1.85, .3, 2.4, "pusty", 0)]
        sciana(S, g, "r14_cokol", sa, sb, 0., -.25, 1.0, ok); sciana(S, g, "r14_tynk_22", sa, sb, 0., 1.0, H22, ok)
        o = P3(0., 0., 0.); Pq = lambda u, v, d=0.0: o + t3 * u + UP * v - n3 * d
        rowki(S, g, "r14_rowek", o, t3, n3, sb - sa, [y for y in ys if y < H22 - .2], [(a, b, v0, v1) for (a, b, v0, v1, *_r) in ok])
        u0, u1, v0, v1 = .85, 1.85, .3, 2.4; G = .2                              # drzwi 22: ciemne, z szybą, płaski daszek
        for q, kk in (((Pq(u0, v0), Pq(u0, v1), Pq(u0, v1, G), Pq(u0, v0, G)), t3), ((Pq(u1, v0), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u1, v1)), -t3),
                      ((Pq(u0, v1), Pq(u1, v1), Pq(u1, v1, G), Pq(u0, v1, G)), -UP)):
            S.quad(g, "opaska", *q, kier=kk)
        S.quad(g, "r14_drzwi_ciemne", Pq(u0, v0, G), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u0, v1, G), t=t3, kier=n3)
        for (ua, ub) in ((u0, u0 + .07), (u1 - .07, u1)): S.box(g, "r14_drzwi_rama", Pq(ua, v0, G - .03), t3, UP, n3, ub - ua, v1 - v0, .03)
        S.box(g, "r14_drzwi_rama", Pq(u0, v1 - .07, G - .03), t3, UP, n3, u1 - u0, .07, .03)
        S.quad(g, "szyba_drzwi", Pq(u0 + .2, v0 + 1.0, G - .01), Pq(u1 - .2, v0 + 1.0, G - .01), Pq(u1 - .2, v1 - .3, G - .01), Pq(u0 + .2, v1 - .3, G - .01), t=t3, kier=n3)
        S.box(g, "stal", Pq(u1 - .2, v0 + 1.0, G - .01), t3, UP, n3, .12, .03, .05)
        S.box(g, "r14_daszek", Pq(u0 - .3, v1 + .12, 0), t3, UP, n3, u1 - u0 + .6, .07, .8)
        S.box(g, "beton_schody", Pq(u0 - .25, -.25, 0), t3, UP, n3, u1 - u0 + .5, .25 + v0, .9)
        S.box(g, "beton_schody", Pq(u0 - .25, -.25, -.9), t3, UP, n3, u1 - u0 + .5, .25 + v0 - .15, .3)
        S.rura(g, "obrobka", P3(-.08, .3, 1.62), P3(-.08, H22A - .1, 1.62), .05, seg=6)                    # rynna w narożniku uskoku (o152)
        # ---- wieża ----
        wyc = [wieza(S)]
        # ---- 20: jasny tynk, cokół w pasy klinkieru, dwa balkony jeden nad drugim (o148, o149) ----
        g = "r20"; sa, sb = S_WIEZY + R_WIEZY - .25, SEG["20"][1]
        ok = [(10.55, 11.35, *R0, "okno", 0), (10.55, 11.35, *R1, "okno", 1), (10.55, 11.35, *R2, "okno", 2),
              (13.65, 16.05, *R0, "okno", 0), (13.85, 16.05, *R1, "okno", 1), (13.85, 16.05, *R2, "okno", 2),
              (12.5, 13.3, FFL[1] + .05, R1[1], "drzwi", 1), (12.5, 13.3, FFL[2] + .05, R2[1], "drzwi", 2)]
        sciana(S, g, "r14_tynk_20", sa, sb, 0., -.25, 1.2, ok); sciana(S, g, "r14_tynk_20", sa, sb, 0., 1.2, OKAP, ok)
        o = P3(0., 0., 0.)
        for (y0, y1) in ((.24, .39), (.56, .71), (.9, 1.05)): S.box(g, "r14_klinkier", P3(sa, y0, 0.), t3, UP, n3, ANEKS[0] - sa, y1 - y0, .015, bez=("-z",))
        for fl in (FFL[1], FFL[2]): balkon(S, g, o, t3, n3, 12.1, 15.2, fl)
        lukarna(S, g, 14.9, 1.5, "r14_tynk_20", "r14_dachowka")
        # ---- 18: ochra, pomarańczowe lizeny i obramienia okien; parter zasłania aneks (o148) ----
        g = "r18"; sa, sb = SEG["18"]
        ok = [(18.65, 19.8, FFL[2] + .05, R2[1], "drzwi", 2, True), (21.3, 22.2, 8.45, 9.75, "klatka", 2, True), (21.3, 22.2, 6.9, 8.3, "klatka", 1, True),
              (18.3, 19.8, *R1, "okno", 1, True), (GD.PORTAL[0], GD.PORTAL[1], GD.F, GD.PORTAL[2], "pusty", 0)]   # portal aneks ↔ sala
        sciana(S, g, "r14_tynk_18", sa, sb, 0., -.25, OKAP, ok)
        for s in (sa, sb - .35): S.box(g, "r14_pomarancz", P3(s, 1.0, 0.), t3, UP, n3, .35, OKAP - 1.0 - .1, .05, bez=("-z",))
        balkon(S, g, o, t3, n3, 18.5, 20.85, FFL[2])
        lukarna(S, g, 19.7, 2.1, "r14_tynk_18", "r14_dachowka")
        # ---- 16: jasny tynk, pion okien klatki, balkon na II piętrze (o148); parter za furtką i tarasem ----
        g = "r16"; sa, sb = SEG["16"]
        ok = [(23.85, 24.7, 8.7, 9.55, "klatka", 2), (23.85, 24.7, 6.55, 8.05, "klatka", 1), (23.85, 24.7, 4.2, 5.6, "klatka", 1),
              (25.5, 26.3, FFL[2] + .05, R2[1], "drzwi", 2), (26.4, 27.25, *R2, "okno", 2), (26.2, 27.5, *R1, "okno", 1),
              (DRZWI16[0], DRZWI16[1], .12, 2.22, "pusty", 0)]
        sciana(S, g, "r14_tynk_20", sa, sb, 0., -.25, OKAP, ok)
        balkon(S, g, o, t3, n3, 25.3, 27.4, FFL[2])
        # ---- 14: ochra z pomarańczowymi obramieniami (o148 prawa krawędź, o149 prawa krawędź); zachodnia połowa bez zdjęcia ----
        g = "r14"; sa, sb = SEG["14"]
        ok = [(29.7, 31.15, *R2, "okno", 2, True), (29.7, 31.15, *R1, "okno", 1, True),
              (31.75, 32.55, FFL[2] + .05, R2[1], "drzwi", 2, True), (32.85, 34.0, *R2, "okno", 2, True)]
        sciana(S, g, "r14_tynk_18", sa, sb, 0., -.25, OKAP, ok)
        for s in (sa, sb - .35): S.box(g, "r14_pomarancz", P3(s, 1.0, 0.), t3, UP, n3, .35, OKAP - 1.0 - .1, .05, bez=("-z",))
        balkon(S, g, o, t3, n3, 31.35, 34.25, FFL[2])
        # ---- aneks GOLDEN DRAGON, wejście „16”, taras ----
        Pa_aneks = aneks(S)
        wejscie_i_taras(S)
        modele, swiatla = GD.zbuduj(S)                                                   # wnętrze: sala z ringiem, aneks z workami, drzwi otwarte
        plot_22(S)
        import random
        krzewy(S, random.Random(22))
        for k, (s, m) in enumerate(((26.3, "kontener_czarny"), (27.8, "kontener_czarny"), (29.3, "kontener_zolty"), (30.8, "kontener_niebieski"), (32.3, "kontener_niebieski"))):
            pojemnik(S, "pojemniki", P3(s, 0., -6.5 - (.15 if k % 2 else 0.)), t3, m)
        pojemnik(S, "pojemniki", P3(33.4, 0., -6.3), t3, "kontener_zielony", duzy=False)
        for (s, m) in ((9.3, "kontener_niebieski"), (9.95, "kontener_zolty")):               # przy dojściu do wieży (o149)
            pojemnik(S, "pojemniki", P3(s, 0., -1.3), m3, m, duzy=False)
    finally:
        B.S, B.okno_nr[0], B.POZIOM0, B.KOND = stare
    kostka = [Polygon([tuple(P2(ANEKS[0] - .3, -9.5)), tuple(P2(36.4, -9.5)), tuple(P2(36.4, .5)), tuple(P2(ANEKS[0] - .3, .5))]),      # przed aneksem i tarasem
              Polygon([tuple(P2(.6, -9.5)), tuple(P2(2.1, -9.5)), tuple(P2(2.1, .2)), tuple(P2(.6, .2))]),                            # dojście do drzwi 22
              Polygon([tuple(P2(6.9, -9.5)), tuple(P2(8.6, -9.5)), tuple(P2(8.6, -1.0)), tuple(P2(6.9, -1.0))]),                      # dojście do drzwi wieży
              Polygon([tuple(P2(8.6, -2.0)), tuple(P2(10.4, -2.0)), tuple(P2(10.4, -.6)), tuple(P2(8.6, -.6))])]                      # pod pojemnikami
    trawa = [Polygon([tuple(P2(-4.7, -2.5)), tuple(P2(ANEKS[0] - .3, -2.5)), tuple(P2(ANEKS[0] - .3, 1.75)), tuple(P2(-4.7, 1.75))])]  # ogródek 22 i trawnik przed 20 do ściany
    opis = {"nazwa": "M. Skłodowskiej-Curie 14–22A, aneks GOLDEN DRAGON (szkółka kickboxingu)", "kond": 3,
            "zrodlo": "ZDJ o147–o152 (Street View IX.2025): fronty 14–22A, wieża klatki, aneks, wejście 16, taras; tył i nr 12, 10A — ZAL (brak zdjęcia)",
            "trojkatow": sum(len(c["i"]) // 3 for c in S.dane().values())}
    obrys = shapely.unary_union(list(czesci.values()) + [Pa_aneks] + wyc).buffer(0)
    return S, opis, obrys, kostka, trawa, modele, swiatla


# ---------------- budynek 24 i warzywniak ----------------
def budynek_24(P_osm, nazwa="b24"):
    """Narożny budynek nr 24 (o150, o151): szary tynk nakrapiany, od Skłodowskiej — po lewej okna i żółto malowany parter,
    pionowy pas czerwonej cegły z oknami klatki, po prawej gładka ściana z graffiti; szafki, klimatyzator. Ściany od
    Łużyckiej i od podwórza bez zdjęć (okna w zwykłym rytmie, ZAŁOŻENIE). Przed ścianą drewniany warzywniak."""
    S = Siatka(); stare = (B.S, B.okno_nr[0], B.POZIOM0, B.KOND)
    B.S = S; B.okno_nr[0] = 0; B.POZIOM0, B.KOND = FFL[0], KOND
    try:
        P = shapely.geometry.polygon.orient(P_osm.buffer(0), 1.0)
        pts = list(P.exterior.coords)
        # ściana od Skłodowskiej = krawędź z normalną najbardziej na północ
        best = None
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            a = np.array([x0, 0., z0]); b_ = np.array([x1, 0., z1]); L = float(np.linalg.norm(b_ - a))
            if L < 3: continue
            t = (b_ - a) / L; n = nrm(np.cross(UP, t))
            if P.contains(Point(*((a + b_) / 2 + n * .4)[[0, 2]])): a, b_, t, n = b_, a, -t, -n
            if best is None or n[2] > best[3][2]: best = (a, b_, t, n, L)
        a, b_, t, n, L = best
        H = 10.55; att = .65
        pomin = lambda a_, b2, n_: float(np.dot(n_, n)) > .9
        Sc = ogolny.zbuduj(P, dict(kond=3, h_kond=KOND, parter=FFL[1], h_cokol=1.2, cokol="r14_tynk_24", tynk="r14_tynk_24", attyka=att,
                                   okna=(3.4, 1.4, 1.4, .95), pomin=pomin), nazwa)
        for (g_, m_), cz in Sc.dane().items():
            dd = S._c("b24", m_); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += cz[f]
            dd["i"] += [b0 + x for x in cz["i"]]
        B.S = S; B.POZIOM0, B.KOND = FFL[0], KOND
        g = "b24"; Hs = H + att
        uE, uC = L * .333, L * .538                                            # część z oknami | pas cegły | gładka z graffiti (o151)
        Pq = lambda u, v, d=0.0: a + t * u + UP * v - n * d
        okE = [(.55, 1.95, *R0, "okno", 0), (.55, 1.95, *R1, "okno", 1), (.55, 1.95, *R2, "okno", 2)]
        okC = [(uE + .55, uE + 1.45, 2.2, 3.9, "klatka", 0), (uE + .55, uE + 1.45, 5.0, 7.6, "klatka", 1)]
        piw = (.6, 1.9, .35, .95)

        def sc(mat, u0, u1, y0, y1, okna):
            dz = [(ua - u0, ub - u0, max(v0, y0) - y0, min(v1, y1) - y0) for (ua, ub, v0, v1, *_r) in okna if ub > u0 and ua < u1 and v1 > y0 and v0 < y1]
            S.sciana(g, mat, a + t * u0 + UP * y0, t, u1 - u0, y1 - y0, dz, uv1_skala=(L, Hs + .25), uv1_o=(u0, y0 + .25))
        sc("r14_tynk_24", 0., uE, -.25, 1.2, [piw]); sc("r14_zolty_24", 0., uE, 1.2, 4.9, okE); sc("r14_tynk_24", 0., uE, 4.9, Hs, okE)
        sc("r14_tynk_24", uE, uC, -.25, 1.3, okC); sc("r14_cegla_24", uE, uC, 1.3, 8.0, okC); sc("r14_tynk_24", uE, uC, 8.0, Hs, okC)
        sc("r14_tynk_24", uC, L, -.25, Hs, [])
        for (ua, ub, v0, v1, r, p) in okE + okC: B.okno(g, a, t, n, ua, ub, v0, v1, r, p)
        G = .1; u0, u1, v0, v1 = piw
        S.quad(g, "szyba_piwnica", Pq(u0, v0, G), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u0, v1, G), t=t, kier=n)
        for q, kk in (((Pq(u0, v0), Pq(u0, v1), Pq(u0, v1, G), Pq(u0, v0, G)), t), ((Pq(u1, v0), Pq(u1, v0, G), Pq(u1, v1, G), Pq(u1, v1)), -t),
                      ((Pq(u0, v1), Pq(u1, v1), Pq(u1, v1, G), Pq(u0, v1, G)), -UP), ((Pq(u0, v0), Pq(u1, v0), Pq(u1, v0, G), Pq(u0, v0, G)), UP)):
            S.quad(g, "r14_tynk_24", *q, kier=kk)
        for u in np.arange(u0 + .08, u1 - .02, .1): S.box(g, "kratka", Pq(u - .008, v0, .0), t, UP, n, .016, v1 - v0, .02)
        S.box(g, "r14_cegla_24", Pq(0., Hs - .55, 0), t, UP, n, L, .12, .03, bez=("-z",))                    # ceglany gzyms pod attyką (o151)
        # graffiti na dole gładkiej części (wycinana karta 1,5 cm przed tynkiem — tynk zostaje pod spodem)
        karta(S, g, "r14_graffiti", Pq(uC - 1.0, .25, -.015), Pq(L - .25, .25, -.015), 2.0, n)
        # klimatyzator, dwie szafki przy cokole (o150, o151)
        S.box(g, "r14_klima", Pq(uE - .65, 3.1, 0), t, UP, n, .8, .55, .3)
        S.box(g, "kratka", Pq(uE - .55, 3.17, -.3), t, UP, n, .42, .42, .01)
        S.box(g, "r14_szafka", Pq(uE - 1.05, 0., 0), t, UP, n, .9, 1.35, .35); S.box(g, "r14_szafka", Pq(uE + .05, 0., 0), t, UP, n, .6, 1.1, .3)
        S.rura(g, "obrobka", Pq(uC + .2, .2, -.07), Pq(uC + .2, Hs - .7, -.07), .05, seg=6)
        # warzywniak
        c = a + t * (L + 1.9) + n * 5.6                                         # o150/o151: przy płn.-zach. narożniku, na placu za pasem asfaltu
        stragan(S, c, t, n)
        plac = (a, b_, t, n, L)
    finally:
        B.S, B.okno_nr[0], B.POZIOM0, B.KOND = stare
    opis = {"nazwa": "M. Skłodowskiej-Curie 24 (narożnik Łużyckiej) z warzywniakiem", "kond": 3,
            "zrodlo": "ZDJ o150, o151 (ściana od Skłodowskiej, warzywniak); ściany od Łużyckiej i od podwórza — ZAL (brak zdjęcia)",
            "trojkatow": sum(len(c_["i"]) // 3 for c_ in S.dane().values())}
    return S, opis, plac


def stragan(S, c, t, n, g="stragan"):
    """Drewniany warzywniak (o150, o151): słupy i zastrzały z ciemnego drewna, dach pulpitowy z jasną blachą na krawędzi,
    tył z desek, w środku schodkowa lada ze skrzynkami owoców i warzyw. c — środek, t — wzdłuż, n — front (do ulicy)."""
    W_, D_ = 5.0, 2.2; yF, yB = 2.55, 2.3
    Pq = lambda u, v, d=0.0: c + t * u + UP * v + n * d
    for u in (-W_ / 2, -.06, W_ / 2 - .12):
        S.box(g, "r14_drewno", Pq(u, .1, D_ / 2 - .12), t, UP, n, .12, yF - .1, .12)
        S.box(g, "r14_drewno", Pq(u, .1, -D_ / 2), t, UP, n, .12, yB - .1, .12)
    S.box(g, "r14_drewno", Pq(-W_ / 2, yF - .14, D_ / 2 - .12), t, UP, n, W_, .14, .12)
    for (u, sgn) in ((-W_ / 2 + .12, 1), (W_ / 2 - .12, -1), (-.06, -1), (.06, 1)):                  # zastrzały
        A = Pq(u, yF - .75, D_ / 2 - .1); kk = nrm(t * sgn + UP)
        S.box(g, "r14_drewno", A, kk, nrm(np.cross(n, kk)), n, .85, .07, .07)
    S.box(g, "r14_drewno", Pq(-W_ / 2, .1, -D_ / 2), t, UP, n, W_, yB - .1, .03)                       # tył z desek
    for u in (-W_ / 2, W_ / 2 - .03): S.box(g, "r14_drewno", Pq(u, .1, -D_ / 2), t, UP, n, .03, 1.0, D_ - .12)
    A, Bq, C, D = Pq(-W_ / 2 - .25, yF + .05, D_ / 2 + .3), Pq(W_ / 2 + .25, yF + .05, D_ / 2 + .3), Pq(W_ / 2 + .25, yB, -D_ / 2 - .2), Pq(-W_ / 2 - .25, yB, -D_ / 2 - .2)
    S.quad(g, "r14_blacha_dach", A, Bq, C, D, kier=UP); S.quad(g, "r14_drewno", D - UP * .04, C - UP * .04, Bq - UP * .04, A - UP * .04, kier=-UP)
    S.box(g, "r14_blacha_dach", A - UP * .08, t, UP, n, W_ + .5, .09, .03)
    for k in range(3):                                               # wystawa: trzy skośne rzędy skrzynek z owocami i warzywami (o150)
        d0 = D_ / 2 - .2 - k * .58; y0 = .5 + k * .36                # przednia (niższa) krawędź rzędu
        a_, b_ = Pq(-W_ / 2 + .15, y0, d0), Pq(W_ / 2 - .15, y0, d0)
        c_, e_ = Pq(W_ / 2 - .15, y0 + .3, d0 - .5), Pq(-W_ / 2 + .15, y0 + .3, d0 - .5)
        S.quad(g, "r14_warzywa", a_, b_, c_, e_, kier=nrm(UP + n * .6), uv1=[(0, k / 3), (1, k / 3), (1, (k + 1) / 3), (0, (k + 1) / 3)])
        S.quad(g, "r14_skrzynki", Pq(-W_ / 2 + .15, .1 if k == 0 else y0 - .3, d0), Pq(W_ / 2 - .15, .1 if k == 0 else y0 - .3, d0), b_, a_, kier=n, t=t)
        for u in (-W_ / 2 + .15, W_ / 2 - .15):
            S.tri_list(g, "r14_skrzynki", [Pq(u, .1, d0), Pq(u, y0, d0), Pq(u, y0 + .3, d0 - .5), Pq(u, .1, d0 - .5)], t * (1 if u > 0 else -1), n,
                       [(0, 0), (0, y0), (.5, y0 + .3), (.5, 0)], None, [0, 1, 2, 0, 2, 3] if u < 0 else [0, 2, 1, 0, 3, 2])
    for (u, d0, m) in ((-W_ / 2 + .3, D_ / 2 + .15, "kontener_zielony"), (-W_ / 2 + .95, D_ / 2 + .15, "kontener_niebieski"), (W_ / 2 - .9, D_ / 2 + .2, "kontener_zolty")):
        for j in range(2): S.box(g, m, Pq(u, .1 + j * .32, d0), t, UP, n, .6, .3, .4)
