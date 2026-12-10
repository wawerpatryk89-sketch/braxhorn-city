"""MIASTO R1 — Szpital Jurasza, budynek SOR: front, daszek, podjazd na poziomie +1 (30.11, właściciel 06:02: „Jurasza
szpital […] zamelduj się z dowodami”).

Źródła: o114 (front na wprost), o115 (od płd.-zach.: rampa, karetka na podjeździe), o116 (lotnicze), o117 (od płd.-wsch.),
Street View 10.2025: o44, o45, o46, o95; satelita o80; mapa OSM.

Co widać i jak jest zbudowane:
- Obrys OSM budynku H ma z przodu „nos” (krawędź 22,4 m ze ścięciami) — to DASZEK nad podjazdem, nie ściana. Ściana frontu
  stoi 9 m dalej i jest wklęsła w planie (satelita, lotnicze): łuk między narożnikami, 32 m, strzałka 3,5 m; górna
  krawędź w osi niższa niż przy narożnikach (o114, o117), za nią cofnięta kondygnacja z blachy.
- W łuku płaska wnęka 17 m: u góry rząd 8 okien, po bokach pionowe pasy szkła z białymi poprzeczkami, w środku szary
  panel z płyt (8 × 5) z białym napisem w trzech wierszach (napis prawdziwy — polecenie właściciela z 25.11 15:44).
- Pod panelem przeszklone wejście pod daszkiem z blachy na rąbek (trapez zwężający się do przodu, spadek do przodu).
- Wejście jest na poziomie +3,7 m: podjazd dla karetek to płyta przed wejściem i dwie rampy z murkami — zachodnia
  zakręca i schodzi do drogi przy bramie, wschodnia schodzi do drogi w stronę pawilonu łóżkowego (osie z OSM).
  Pod płytą dolny poziom: pomarańczowa ściana z ciemnymi oknami i przejazd w osi (o114, o95).
BEZ ZDJĘCIA z bliska: spód płyty i wnętrze przejazdu (ciemne), drzwi w przeszkleniu (w teksturze).
"""
import math

import numpy as np
import shapely
import shapely.geometry

from kit import UP, nrm
import blok_32a as B

STRZ = 3.5                 # strzałka wklęsłego łuku frontu
UR, SW = 11.5, 2.0         # połowa szerokości wnęki (o114: wnęka = 70 % frontu), szerokość pasa szkła
YD = 3.7                   # poziom podjazdu (płyta)
Y_WIT, Y_PAN0, Y_PAN1, Y_WN = 6.6, 7.3, 13.3, 15.3     # góra przeszklenia, panel od–do (o114: 19 × 6 m), góra wnęki
NAD_WN = 1.7               # ściana nad wnęką w osi (o114); przy narożnikach front dochodzi do attyki boków (o117, o46)
D_WIT = 1.6                # przeszklenie wejścia: głębokość za cięciwą
FW, DEPF = 11.2, 8.95      # daszek: połowa szerokości czoła, wysunięcie czoła przed cięciwę (z obrysu OSM)
DF, DL = 9.3, 8.0          # czoło płyty podjazdu i ściana dolnego poziomu (przed cięciwą)
UW, UE = 19.4, 16.45       # płyta: zasięg na zachód i wschód od osi
PRZEJAZD = (3.8, 3.0)      # połowa szerokości i wysokość przejazdu pod płytą
SZER = 6.0                 # jezdnia ramp
# osie ramp z OSM (w174084461, w1165561581, w1165561582): od płyty w dół do poziomu terenu
RAMPA_W = [(-153.6, 116.3), (-158.9, 114.4), (-162.9, 110.8), (-164.1, 106.0), (-163.8, 102.6), (-162.6, 99.5), (-157.8, 96.0), (-152.9, 95.2), (-145.3, 95.2)]
RAMPA_E = [(-120.4, 125.1), (-115.4, 126.0), (-111.2, 126.4), (-107.0, 125.1), (-103.1, 122.4), (-101.5, 116.2), (-103.6, 109.7)]
# zieleń przy podjeździe (o114, o115, o44–o46: iglaki przed dolną ścianą i w ogrodach wewnątrz pętli ramp, młode drzewa)
ZIELEN = [(-147.2, 113.2, "iglaste"), (-141.4, 114.7, "iglaste"), (-127.8, 118.1, "iglaste"), (-122.0, 119.6, "iglaste"),
          (-150.0, 104.0, "mlode"), (-144.5, 107.5, "iglaste"), (-155.0, 108.0, "mlode"),
          (-121.0, 110.0, "mlode"), (-114.5, 114.0, "iglaste"), (-117.5, 106.5, "mlode")]
DOLNA_DROGA = [(-129.5, 95.2), (-133.0, 110.0), (-134.78, 118.87), (-136.0, 123.6)]     # od bramy do przejazdu pod płytą


def obrys(P, fk=(0, -1)):
    """Obrys bez „nosa” daszku: najdłuższa krawędź zwrócona do frontu to czoło daszka; ściana frontu = cięciwa DEPF za nią."""
    P = shapely.geometry.polygon.orient(P.buffer(0), 1.0); pts = list(P.exterior.coords); best = None
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        a = np.array([x0, z0]); b = np.array([x1, z1]); L = float(np.linalg.norm(b - a))
        if L < 1: continue
        t = (b - a) / L; n = np.array([t[1], -t[0]])
        if P.contains(shapely.geometry.Point(*((a + b) / 2 + n * .5))): n = -n
        if n @ np.array(fk, float) > .5 and (best is None or L > best[0]): best = (L, a, b, t, n)
    L, a, b, t, n = best; c0 = (a + b) / 2
    q = [c0 - t * (UE + .5) - n * DEPF, c0 - t * (UE + .5) + n * 3, c0 + t * (UE + 6) + n * 3, c0 + t * (UE + 6) - n * DEPF]
    return P.difference(shapely.geometry.Polygon([tuple(p) for p in q])).buffer(0)


def _szklenie(S, g, tynk, o, t, L, H, okna, rama=None, szyba=None):
    """Ściana z prawdziwymi oknami (blok_32a: ościeża, rama, skrzydło, szyba z wnętrzem za nią) — jak w reszcie budynków,
    zamiast płaskiego obrazka (właściciel 30.11 06:53: „jakby tam w ogóle tekstur nie było”). rama — materiał ram
    i ościeży zamiast białego PCV (aluminium wejścia)."""
    from kit import Siatka
    tmp = Siatka(); stare = (B.S, B.POZIOM0, B.KOND); B.S = tmp; B.POZIOM0, B.KOND = 0.0, H
    try:
        B.sciana_okna(g, tynk, o, t, L, H, okna)
    finally:
        B.S, B.POZIOM0, B.KOND = stare
    for (gg, m), cz in tmp.dane().items():
        if rama and m in ("pcv", "opaska", "parapet"): m = rama
        if szyba and m in ("okno", "okno_klatka"): m = szyba            # hol i klatki: ciemne szkło z odbiciem, nie pokój z firanką
        d = S._c(gg, m); b0 = len(d["v"])
        for f in ("v", "n", "t", "uv", "uv1"): d[f] += cz[f]
        d["i"] += [b0 + q for q in cz["i"]]


def slepe(P, fk=(0, -1)):
    """Krótkie ściany od frontu po bokach wklęsłego frontu (o115: gładka biała ściana obok przeszklonej klatki, bez okien) —
    obszar dla ogolny.zbuduj(sp["slepe"]): ściana, przed którą punkt 0,8 m leży w tym obszarze, nie dostaje okien.
    Bufor z płaskim końcem, żeby nie ślepić narożnych okien sąsiednich ścian."""
    from shapely.ops import unary_union
    ex = list(shapely.geometry.polygon.orient(P, 1.0).exterior.coords); f = np.array(fk, float); kaw = []
    for (x0, z0), (x1, z1) in zip(ex, ex[1:]):
        a, b = np.array([x0, z0]), np.array([x1, z1]); Le = float(np.linalg.norm(b - a))
        if not 2.5 < Le < 8.0: continue
        t_ = (b - a) / Le; n_ = np.array([t_[1], -t_[0]])
        if P.contains(shapely.geometry.Point(*((a + b) / 2 + n_ * .3))): n_ = -n_
        if n_ @ f > .5: kaw.append(shapely.geometry.LineString([tuple(a), tuple(b)]).buffer(1.2, cap_style=2))
    return unary_union(kaw) if kaw else None


def _wygladz(pts, n=2):
    for _ in range(n):
        o = [pts[0]]
        for p, q in zip(pts, pts[1:]):
            p, q = np.array(p), np.array(q); o += [tuple(p * .75 + q * .25), tuple(p * .25 + q * .75)]
        pts = o + [pts[-1]]
    return pts


def wstega(S, g, os_, h0, h1, szer=SZER):
    """Rampa: jezdnia wzdłuż osi (x, z) ze spadkiem liniowym h0 → h1, po obu stronach mur od ziemi do 0,9 m nad jezdnię."""
    P = [np.array([x, 0., z]) for x, z in os_]
    dl = np.concatenate([[0.], np.cumsum([np.linalg.norm(q - p) for p, q in zip(P, P[1:])])])
    hs = [h0 + (h1 - h0) * d / dl[-1] for d in dl]
    T = [nrm((P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)])) for i in range(len(P))]
    N = [np.cross(UP, t_) for t_ in T]
    for i in range(len(P) - 1):
        A, Bq = P[i] + UP * hs[i], P[i + 1] + UP * hs[i + 1]; na, nb = N[i], N[i + 1]; w = szer / 2
        S.quad(g, "sor_jezdnia", A - na * w, Bq - nb * w, Bq + nb * w, A + na * w, kier=UP)
        for s in (-1, 1):
            a0, b0 = P[i] + na * (s * w), P[i + 1] + nb * (s * w); a1, b1 = P[i] + na * (s * (w + .3)), P[i + 1] + nb * (s * (w + .3))
            ya, yb = hs[i] + .9, hs[i + 1] + .9; ko = (na + nb) * s
            S.quad(g, "sor_beton", a1 - UP * .3, b1 - UP * .3, b1 + UP * yb, a1 + UP * ya, kier=ko)                    # lico zewnętrzne od ziemi
            S.quad(g, "sor_beton", a0 + UP * hs[i], b0 + UP * hs[i + 1], b0 + UP * yb, a0 + UP * ya, kier=-ko)        # lico od jezdni
            S.quad(g, "sor_korona", a0 + UP * ya, b0 + UP * yb, b1 + UP * yb, a1 + UP * ya, kier=UP)                   # korona
    for i, k in ((0, -1), (len(P) - 1, 1)):                    # czoła murków na końcach
        for s in (-1, 1):
            a0 = P[i] + N[i] * (s * szer / 2); a1 = P[i] + N[i] * (s * (szer / 2 + .3))
            S.quad(g, "sor_beton", a0 - UP * .3, a1 - UP * .3, a1 + UP * (hs[i] + .9), a0 + UP * (hs[i] + .9), kier=T[i] * k)


def front(S, g, f, H, att=.6, P=None):
    a, b, t, n, L = f
    C = (a + b) / 2; R = L / 2; e = 1.0 if t[0] > 0 else -1.0            # e: znak u w stronę wschodu
    dep = lambda u: STRZ * (1 - (u / R) ** 2)
    ddep = lambda u: -2 * STRZ * u / R ** 2
    X = lambda u, v, d: C + t * u - n * d + UP * v
    He = H + att; Hc = Y_WN + NAD_WN
    top = lambda u: Hc + (He - Hc) * (u / R) ** 2             # górna krawędź: najniżej w osi

    def luk(mat, us, v0, v1):
        pts, nn, tt, uv, idx = [], [], [], [], []; s = 0.
        for k_, u in enumerate(us):
            if k_: s += math.hypot(u - us[k_ - 1], dep(u) - dep(us[k_ - 1]))
            N_ = nrm(n + t * ddep(u)); T_ = nrm(t - n * ddep(u))
            for v in (v0, v1(u)): pts.append(X(u, v, dep(u))); nn.append(N_); tt.append(T_); uv.append((s, v))
        for k_ in range(len(us) - 1):
            i0, i1, i2, i3 = 2 * k_, 2 * k_ + 2, 2 * k_ + 3, 2 * k_ + 1
            idx += [i0, i1, i2, i0, i2, i3] if np.dot(np.cross(pts[i1] - pts[i0], pts[i3] - pts[i0]), nn[i0]) > 0 else [i0, i3, i2, i0, i2, i1]
        S.tri_list(g, mat, pts, nn, tt, uv, None, idx)

    boki = [np.linspace(-R, -UR, 9), np.linspace(UR, R, 9)]; srodek = np.linspace(-UR, UR, 13)
    for us in boki: luk("szpital_bialy", list(us), YD, top)
    luk("szpital_bialy", list(srodek), Y_WN, top)
    us_all = list(boki[0]) + list(srodek[1:-1]) + list(boki[1])
    for p, q in zip(us_all, us_all[1:]):                       # obróbka korony łuku
        S.quad(g, "obrobka", X(p, top(p), dep(p) - .05), X(q, top(q), dep(q) - .05), X(q, top(q), dep(q) + .35), X(p, top(p), dep(p) + .35), kier=UP)
    # za obniżoną krawędzią: taras i ściana cofniętej kondygnacji z jasnej blachy (o114, o117)
    ut = R * .97; dt = STRZ + 2.0
    S.quad(g, "sor_blacha", X(-ut, Hc - .4, dt), X(ut, Hc - .4, dt), X(ut, He, dt), X(-ut, He, dt), t=t, kier=n)
    S.quad(g, "papa", X(-ut, Hc - .4, -.2), X(ut, Hc - .4, -.2), X(ut, Hc - .4, dt), X(-ut, Hc - .4, dt), kier=UP)
    for u, kk in ((-ut, t), (ut, -t)):
        S.quad(g, "sor_blacha", X(u, Hc - .4, 0), X(u, Hc - .4, dt), X(u, He, dt), X(u, He, 0), kier=kk)
    # wnęka: boki, sufit, płaszczyzna
    for u, kk in ((-UR, t), (UR, -t)):
        S.quad(g, "szpital_bialy", X(u, YD, dep(u)), X(u, YD, STRZ), X(u, Y_WN, STRZ), X(u, Y_WN, dep(u)), kier=kk)
    for p, q in zip(srodek, srodek[1:]):
        S.quad(g, "szpital_bialy", X(p, Y_WN, dep(p)), X(q, Y_WN, dep(q)), X(q, Y_WN, STRZ), X(p, Y_WN, STRZ), kier=-UP)
    o = X(-UR, 0, STRZ)
    S.sciana(g, "szpital_bialy", o + UP * Y_WIT, t, 2 * UR, Y_PAN0 - Y_WIT)
    # hol za przeszkleniem (właściciel 30.11 07:16–07:17: „czarne szyby z czego […] poprawić”): szkło jest przezroczyste
    # i przyciemnione, za nim widać hol — posadzka, białe ściany, sufit z pasami opraw (o114: światła za szybą).
    # BEZ ZDJĘCIA wnętrza: sama powłoka holu, bez mebli.
    uh = 10.5; dh = STRZ + 7.0
    for u in (-UR, uh):                                        # wnęka poza holem: ściana do poziomu przeszklenia
        S.sciana(g, "szpital_bialy", X(u, YD, STRZ), t, UR - uh, Y_WIT - YD)
    S.quad(g, "posadzka", X(-uh, YD + .01, D_WIT), X(uh, YD + .01, D_WIT), X(uh, YD + .01, dh), X(-uh, YD + .01, dh), kier=UP)
    S.quad(g, "szpital_bialy", X(-uh, Y_WIT, D_WIT), X(uh, Y_WIT, D_WIT), X(uh, Y_WIT, dh), X(-uh, Y_WIT, dh), kier=-UP)
    S.quad(g, "szpital_bialy", X(-uh, YD, dh), X(uh, YD, dh), X(uh, Y_WIT, dh), X(-uh, Y_WIT, dh), t=t, kier=n)
    for u, kk in ((-uh, t), (uh, -t)):
        S.quad(g, "szpital_bialy", X(u, YD, D_WIT), X(u, YD, dh), X(u, Y_WIT, dh), X(u, Y_WIT, D_WIT), kier=kk)
    for d_ in (D_WIT + 1.6, D_WIT + 4.4):                       # dwa rzędy opraw w suficie
        for u in np.linspace(-uh + 1.6, uh - 1.6, 7):
            S.quad(g, "sor_oprawa", X(u - .6, Y_WIT - .02, d_ - .15), X(u + .6, Y_WIT - .02, d_ - .15), X(u + .6, Y_WIT - .02, d_ + .15), X(u - .6, Y_WIT - .02, d_ + .15), kier=-UP)
    hp = (Y_WN - Y_PAN0) / 9
    tafle = [(.14, SW - .14, k * hp + .26, (k + 1) * hp - .04, "wit", 0) for k in range(9)]
    for u0 in (0.0, 2 * UR - SW):                              # pasy szkła po bokach panelu: 9 tafli w białych ramach (o114)
        _szklenie(S, g, "szpital_bialy", o + t * u0 + UP * Y_PAN0, t, SW, Y_WN - Y_PAN0, tafle, szyba="sor_szyba_pas")
    Lp = 2 * UR - 2 * SW
    # panel: prawdziwa tekstura płyt z fugami (plyty_szare), płyty 2,4 × 1,2 m (8 × 5); litery osobno, 3 cm przed płytą
    pp = [o + t * SW + UP * Y_PAN0, o + t * (SW + Lp) + UP * Y_PAN0, o + t * (SW + Lp) + UP * Y_PAN1, o + t * SW + UP * Y_PAN1]
    ku, kv = 1.1 / (Lp / 8), 1.1 / ((Y_PAN1 - Y_PAN0) / 5)
    S.tri_list(g, "sor_panel", pp, tuple(n), tuple(t), [(0, 0), (Lp * ku, 0), (Lp * ku, (Y_PAN1 - Y_PAN0) * kv), (0, (Y_PAN1 - Y_PAN0) * kv)], None,
               [0, 1, 2, 0, 2, 3] if np.dot(np.cross(pp[1] - pp[0], pp[3] - pp[0]), n) > 0 else [0, 3, 2, 0, 2, 1])
    import budki
    budki._karta(S, g, "sor_litery", X(0, Y_PAN0, STRZ - .03), n, Lp, Y_PAN1 - Y_PAN0)
    kr = Lp / 8
    okna = [((i + .5) * kr - .75, (i + .5) * kr + .75, .30, 1.75, "okno", 0) for i in range(8)]
    _szklenie(S, g, "szpital_bialy", o + t * SW + UP * Y_PAN1, t, Lp, Y_WN - Y_PAN1, okna)
    # przeszklone wejście pod daszkiem (tekstura: ciemne szkło w siatce słupków, drzwi w osi)
    uw = 10.5; nb = 14; kb = 2 * uw / nb; hw = Y_WIT - YD
    wit = [(k * kb + .09, (k + 1) * kb - .09, .06 if k in (nb // 2 - 1, nb // 2) else .45, hw - .12, "drzwi" if k in (nb // 2 - 1, nb // 2) else "wit", 0)
           for k in range(nb)]
    _szklenie(S, g, "sor_rama", X(-uw, YD, D_WIT), t, 2 * uw, hw, wit, rama="sor_rama", szyba="sor_szyba")
    for u, kk in ((-uw, -t), (uw, t)):
        S.quad(g, "szpital_bialy", X(u, YD, D_WIT), X(u, YD, dep(u) + .05), X(u, Y_WIT, dep(u) + .05), X(u, Y_WIT, D_WIT), kier=kk)
    # daszek: trapez od łuku ściany do czoła, połać ze spadkiem do przodu, podbitka, blenda
    yd = lambda d: Y_WIT + .15 + (Y_PAN0 - Y_WIT - .15) * (DEPF + d) / (DEPF + STRZ)
    obw = ([(u, dep(u)) for u in np.linspace(-R, -UR, 6)] + [(-UR, STRZ), (UR, STRZ)] + [(u, dep(u)) for u in np.linspace(UR, R, 6)]
           + [(FW, -DEPF), (-FW, -DEPF)])                      # tył daszka: po łuku ściany, we wnęce po jej płaszczyźnie
    Q = shapely.geometry.Polygon(obw)
    for tri in shapely.constrained_delaunay_triangles(Q).geoms:
        c = list(tri.exterior.coords)[:3]
        for mat, yy, kier in (("sor_daszek", None, 1), ("sor_podbitka", Y_WIT - .03, -1)):   # 10.12: podbitka 3 cm pod spodem ściany (migotanie)
            p3 = [X(u, yd(d) if yy is None else yy, d) for u, d in c]
            if np.cross(p3[1] - p3[0], p3[2] - p3[0])[1] * kier < 0: p3 = [p3[0], p3[2], p3[1]]
            S.tri_list(g, mat, p3, (0., float(kier), 0.), tuple(t), [(float(np.dot(q, t)), float(np.dot(q, n))) for q in p3], None, [0, 1, 2])
    for (u0, d0), (u1, d1) in (((-R, 0.), (-FW, -DEPF)), ((-FW, -DEPF), (FW, -DEPF)), ((FW, -DEPF), (R, 0.))):
        A_, B_ = X(u0, 0, d0), X(u1, 0, d1); kk = np.cross(nrm(B_ - A_), UP)
        if np.dot(kk, n) < 0: kk = -kk
        S.quad(g, "obrobka", A_ + UP * Y_WIT, B_ + UP * Y_WIT, B_ + UP * (yd(d1) + .04), A_ + UP * (yd(d0) + .04), kier=kk)
    # płyta podjazdu na +YD: jezdnia, czoło z murkiem, spód; pod nią ściana dolnego poziomu z przejazdem w osi
    uz, uw_ = (-UW, UE) if e > 0 else (-UE, UW)                # zasięg płyty wzdłuż t
    S.quad(g, "sor_jezdnia", X(uz, YD, -DF + .3), X(uw_, YD, -DF + .3), X(uw_, YD, STRZ), X(uz, YD, STRZ), kier=UP)
    S.quad(g, "sor_beton", X(uz, YD - .55, -DF), X(uw_, YD - .55, -DF), X(uw_, YD + .9, -DF), X(uz, YD + .9, -DF), t=t, kier=n)
    S.quad(g, "sor_beton", X(uz, YD, -DF + .3), X(uw_, YD, -DF + .3), X(uw_, YD + .9, -DF + .3), X(uz, YD + .9, -DF + .3), kier=-n)
    S.quad(g, "sor_korona", X(uz, YD + .9, -DF), X(uw_, YD + .9, -DF), X(uw_, YD + .9, -DF + .3), X(uz, YD + .9, -DF + .3), kier=UP)
    S.quad(g, "sor_beton", X(uz, YD - .55, -DF), X(uw_, YD - .55, -DF), X(uw_, YD - .55, -DL), X(uz, YD - .55, -DL), kier=-UP)
    pw, ph = PRZEJAZD; Hd = YD - .55
    od = X(uz, 0, -DL); Ld = uw_ - uz; uc = -uz                # ściana dolna: pomarańczowa, ciemne okna, przejazd w osi
    dz = [(uc - pw, uc + pw, 0, ph)] + [(uc + s * q - 1.2, uc + s * q + 1.2, 1.2, 2.3) for s in (-1, 1) for q in (7.0, 11.0)]
    S.sciana(g, "sor_dol", od, t, Ld, Hd, dz)
    for (u0, u1, v0, v1) in dz[1:]:
        S.quad(g, "szyba_piwnica", od + t * u0 + UP * v0 - n * .1, od + t * u1 + UP * v0 - n * .1, od + t * u1 + UP * v1 - n * .1, od + t * u0 + UP * v1 - n * .1, t=t, kier=n)
    for u, kk in ((-pw, t), (pw, -t)):                         # przejazd: ściany, strop, ciemne zamknięcie w głębi
        S.quad(g, "sor_dol", X(u, 0, -DL), X(u, 0, -2.0), X(u, ph, -2.0), X(u, ph, -DL), kier=kk)
    S.quad(g, "sor_beton", X(-pw, ph, -DL), X(pw, ph, -DL), X(pw, ph, -2.0), X(-pw, ph, -2.0), kier=-UP)
    S.quad(g, "szyba_piwnica", X(-pw, 0, -2.0), X(pw, 0, -2.0), X(pw, ph, -2.0), X(-pw, ph, -2.0), t=t, kier=n)
    for u, kk in ((uz, -t), (uw_, t)):                         # boki dolnego poziomu i płyty
        S.quad(g, "sor_dol", X(u, 0, -DL), X(u, 0, .2), X(u, Hd, .2), X(u, Hd, -DL), kier=kk)
        S.quad(g, "sor_beton", X(u, Hd, -DF), X(u, Hd, .2), X(u, YD, .2), X(u, YD, -DF), kier=kk)
    # latarnie (o114, o115): słup ze stożkowym daszkiem i kloszem — dwie z dolnego poziomu przed płytą, dwie na końcach płyty
    import budki
    for u, d_, y0, hh in ((-9.0, -DF - 1.4, 0., 8.0), (9.0, -DF - 1.4, 0., 8.0), (uz + 1.2, -DF + .75, YD, 5.0), (uw_ - 1.2, -DF + .75, YD, 5.0)):
        c_ = X(u, y0, d_)
        S.rura(g, "sor_rama", c_, c_ + UP * hh, .07, seg=8)
        S.rura(g, "lampa", c_ + UP * (hh - .02), c_ + UP * (hh + .26), .19, seg=10)
        budki._dysk(S, g, "lampa", c_ + UP * (hh - .02), -UP, .19, 10)
        kat = np.linspace(0, 2 * math.pi, 13)
        for f0, f1 in zip(kat, kat[1:]):                       # stożkowy daszek r 0,5 m
            p0, p1 = (c_ + UP * (hh + .26) + (t * math.cos(f) + n * math.sin(f)) * .5 for f in (f0, f1))
            S.tri_list(g, "sor_rama", [c_ + UP * (hh + .48), p0, p1], nrm(UP + (t * math.cos((f0 + f1) / 2) + n * math.sin((f0 + f1) / 2)) * .4), tuple(t), [(0, 0), (0, 1), (1, 1)], None,
                       [0, 1, 2] if np.cross(p0 - c_, p1 - c_)[1] < 0 else [0, 2, 1])
            S.tri_list(g, "sor_rama", [c_ + UP * (hh + .26), p0, p1], (0., -1., 0.), tuple(t), [(0, 0), (0, 1), (1, 1)], None, [0, 1, 2] if np.cross(p0 - c_, p1 - c_)[1] > 0 else [0, 2, 1])
    # bok zachodni (o115): w narożniku skrzydła zachodniego, na krótkiej ścianie od frontu, pionowy pas przeszklonej klatki
    # na całą wysokość — 18 tafli w białych ramach, pas wysunięty 15 cm przed ścianę
    if P is not None:
        ex = list(shapely.geometry.polygon.orient(P, 1.0).exterior.coords); best = None
        for (x0, z0), (x1, z1) in zip(ex, ex[1:]):
            p0_, p1_ = np.array([x0, 0., z0]), np.array([x1, 0., z1]); Le = float(np.linalg.norm(p1_ - p0_))
            if Le < 2.5: continue
            te = (p1_ - p0_) / Le; ne = np.cross(UP, te); m_ = (p0_ + p1_) / 2
            if P.contains(shapely.geometry.Point(*((m_ + ne * .3)[[0, 2]]))): ne = -ne
            if np.dot(ne, n) < .5 or np.linalg.norm(m_ - C) < 1.0: continue          # tylko ściany od frontu, bez cięciwy frontu
            w0, w1 = (p0_, p1_) if np.dot(p0_ - C, t) * e < np.dot(p1_ - C, t) * e else (p1_, p0_)
            if best is None or np.dot(m_ - C, t) * e < best[0]: best = (np.dot(m_ - C, t) * e, w0, w1, ne)
        if best:
            _, A_, B_, ns = best; ts = nrm(B_ - A_); ws, hs = 1.6, H + att - .3
            st = A_ + ts * .25
            S.box(g, "szpital_bialy", st, ts, UP, ns, ws, hs, .15, bez=("-z", "+z"))
            hp = hs / 18
            tafle = [(.15, ws - .15, k * hp + .18, (k + 1) * hp - .04, "wit", 0) for k in range(18)]
            ss = ts if np.dot(np.cross(UP, ts), ns) > 0 else -ts
            _szklenie(S, g, "szpital_bialy", (st if ss is ts else st + ts * ws) + ns * .15, ss, ws, hs, tafle, szyba="sor_szyba_pas")
    # rampy: od krawędzi płyty w dół (osie z OSM, wygładzone), murki po obu stronach
    for os_, strona in ((RAMPA_W, -1.0), (RAMPA_E, 1.0)):
        pts = _wygladz(os_); gran = (UW if strona < 0 else UE) - .05
        uu = [float(np.dot(np.array([x, 0., z]) - C, t)) * e for x, z in pts]          # u liczone ku wschodowi
        k0 = max(1, next(i for i, u in enumerate(uu) if (u * strona) > gran))
        f_ = (gran - uu[k0 - 1] * strona) / (uu[k0] * strona - uu[k0 - 1] * strona)
        start = tuple(np.array(pts[k0 - 1]) * (1 - f_) + np.array(pts[k0]) * f_)
        wstega(S, g, [start] + pts[k0:], YD, .03)
