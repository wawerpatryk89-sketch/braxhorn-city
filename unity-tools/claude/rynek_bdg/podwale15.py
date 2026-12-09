"""MIASTO R1 — Podwale 15: biały narożnik Długiej i Podwala z wykuszem, 1:1 z IMG_3098 / 3103 (9.12.2026).

Właściciel 11:33: „Dawaj, pracuj dalej”; 11:10: okna jak w Mieście Mistrzów (szkło z odbiciem, bez treści ze zdjęć).
Pomiar (work/p15/pomiar_3098*.py, pomiar_3103.py; dok. MIASTO-R1-PODWALE15-POMIAR-09-12): kamera pozioma, f 516 px,
kierunek lica z punktu zbiegu okapu, głębokości z szerokości. Obrys OSM w139710873 obejmuje DWA domy: biały Podwale 15
(19,5 m od narożnika wzdłuż Podwala — wynika z wysokości kamery i linii okapu; przy całej krawędzi 30,87 m piętra
wychodziły po 6,8 m) i różowego sąsiada (reszta krawędzi: zostaje w generatorze jako osobny budynek).

Trzy lica: Podwale (19,5 m, 6 osi), ścięty narożnik (6,79 m) z dwukondygnacyjnym wykuszem (balustrady z tralkami,
3 okna na piętro, wąskie okienka w bokach), Długa (9,98 m, 3 osie). Wspólne linie: parter boniowany do 3,1, gzyms
parteru 3,1–3,4, fryz z beżowymi płycinami, okna I p. 4,2–6,3 z trójkątnymi naczółkami, okna II p. 8,2–10,3 z prostymi
gzymsikami, attyka 12,0–12,8 (okienka na osiach, żółte płyciny), ciemny okap z modylionami 12,9–13,9.
Barwy (cień): tynk 222/220/214, detal 232/230/224, płyciny attyki 196/178/128, fryz 190/170/130, okap 70/52/40,
drzwi 92/50/30, apteka w ciemnobrązowej ramie.
"""
import numpy as np
from shapely.geometry import Polygon, box
from shapely.ops import unary_union

from kit import UP, nrm
import brud as BR
import detal as D
import dluga76 as D76
import kamienica as K

OSM = "w139710873"
G = "podwale15"
C0, C1, C2, C3 = (-48.8, -381.07), (-36.01, -409.17), (-30.36, -412.94), (-20.4, -413.64)
L_BIALY = 19.5
HB = 14.0
P1, P2, ATT = (4.2, 6.3), (8.2, 10.3), (12.02, 12.75)
H_OKAP, H_TOP = 12.9, 13.9
OSIE_A = (2.1, 5.05, 8.05, 11.25, 14.45, 17.25)      # Podwale, u od różowego sąsiada
OSIE_C = (2.9, 5.55, 8.3)                            # Długa, u od wykusza
WYK = (.6, 6.0, .8)                                  # wykusz na ściętym narożniku: u0, u1, wysięg
MAT = {"a": "p15_tynk_a", "b": "p15_tynk_b", "c": "p15_tynk_c", "bok": "p15_tynk_bok", "detal": "p15_detal",
       "zolty": "p15_zolty", "bez": "p15_bez", "okap": "p15_okap", "drewno": "p15_drewno", "rama_sklepu": "p15_rama_sklepu",
       "szyld": "p15_szyld", "rama": "d76_rama_okna", "dach": "lupek"}


def punkt_granicy():
    """Granica białego domu na krawędzi Podwala: 19,5 m od narożnika C1 w stronę C0."""
    a, b = np.array(C1), np.array(C0); t = (b - a) / np.linalg.norm(b - a)
    return tuple(a + t * L_BIALY)


def podziel(P):
    """(biały, różowy): obrys OSM przecięty prostą prostopadłą do lica Podwala w punkcie granicy."""
    p = np.array(punkt_granicy()); a, b = np.array(C1), np.array(C0); t = (b - a) / np.linalg.norm(b - a)
    n = np.array([-t[1], t[0]]); R = 200.0
    pol = Polygon([tuple(p + n * R), tuple(p - n * R), tuple(p - n * R - t * R), tuple(p + n * R - t * R)])
    return P.intersection(pol).buffer(0), P.difference(pol).buffer(0)


def lica(S, Pw):
    import pierzeja_pn as PN
    return (PN.lico(S, G, Pw, punkt_granicy(), C1), PN.lico(S, G, Pw, C1, C2), PN.lico(S, G, Pw, C2, C3))


def mapa_brudu(L, osie, ziarno):
    Bm = BR.Brud(L, HB, ziarno=ziarno)
    Bm.plamy(.18, 1.6); Bm.cokol(.55, .22)
    for u in osie:
        Bm.zaciek(u - .55, u + .55, P1[0] - .1, dl=.7, sila=.3)
        Bm.zaciek(u - .5, u + .5, P2[0] - .15, dl=.6, sila=.28)
        Bm.zaciek(u - .35, u + .35, ATT[0] - .05, dl=.5, sila=.25)
    Bm.pas_pod(0, L, 3.1, .35, .2); Bm.pas_pod(0, L, H_OKAP, .7, .35)
    return Bm


def _balustrada(F, mat, u0, u1, v0, v1):
    """Balustrada z tralkami w płaszczyźnie lica (płycina pod oknami wykusza)."""
    F.relief(mat, box(u0, v0, u1, v0 + .08), .06); F.relief(mat, box(u0, v1 - .08, u1, v1), .07)
    n = max(3, int((u1 - u0) / .16))
    for i in range(n):
        u = u0 + (i + .5) * (u1 - u0) / n
        F.relief(mat, box(u - .035, v0 + .08, u + .035, v1 - .08), .045)
        F.relief(mat, box(u - .05, v0 + .2, u + .05, v0 + .3), .05)           # brzuściec tralki


def _okna_osi(F, u, k_nr, dt, mat_bez):
    otw = []
    q = box(u - .47, P1[0], u + .47, P1[1]); otw.append(q)
    k_nr = D.okno(F, q, k_nr, MAT["rama"], F._tynk, gl=.18, slemie=.28)
    F.relief(dt, q.buffer(.12, join_style=2).difference(q), .04)
    F.relief(dt, box(u - .6, 6.42, u + .6, 6.72), .02)
    D.naczolek(F, dt, u, 6.78, 1.95, .5)
    F.relief(mat_bez, box(u - .6, 3.52, u + .6, 3.92), .02)
    q = box(u - .47, P2[0], u + .47, P2[1]); otw.append(q)
    k_nr = D.okno(F, q, k_nr, MAT["rama"], F._tynk, gl=.18, slemie=.28)
    F.relief(dt, q.buffer(.12, join_style=2).difference(q), .04)
    D.gzyms(F, dt, u - .66, u + .66, 7.95, D.PARAPET)
    for s in (-1, 1): D.konsola(F, dt, u + s * .5, 7.95, h=.22, d=.09, szer=.08)
    F.relief(dt, box(u - .6, 10.42, u + .6, 10.72), .02)
    D.gzyms(F, dt, u - .72, u + .72, 10.8, D.GZ_NADOKIENNY)
    q = box(u - .33, ATT[0], u + .33, ATT[1]); otw.append(q)
    k_nr = D.okno(F, q, k_nr, MAT["rama"], F._tynk, gl=.14, slupek=False, slemie=0)
    return otw, k_nr


def _attyka(F, osie, dt):
    gr = [0.0] + [v for u in osie for v in (u - .55, u + .55)] + [F.L]
    for j in range(0, len(gr), 2):
        if gr[j + 1] - gr[j] > .5: F.relief(MAT["zolty"], box(gr[j] + .12, ATT[0] + .03, gr[j + 1] - .12, ATT[1] - .03), .02)
    D.gzyms(F, dt, 0, F.L, 11.65, D.GZ_KORDON)


def _okap(F, dt):
    S, g = F.S, F.g; L = F.L
    F.relief(MAT["okap"], box(0, H_OKAP, L, 13.25), .02)
    u = .2
    while u < L - .1:
        D.konsola(F, MAT["okap"], u, 13.25, h=.3, d=.34, szer=.12); u += .55
    S.box(g, MAT["okap"], F.P(-.05, 13.25, -.05), F.t, UP, F.n, L + .1, .14, .65)
    S.box(g, MAT["okap"], F.P(-.05, 13.39, .5), F.t, UP, F.n, L + .1, .5, .12)


def _parter(F, mat_tynk, otw, dt):
    """Parter boniowany: pasy co 0,34 m z fugą 2 cm (relief), gzyms parteru, pas parapetów I p."""
    W = box(0, 0, F.L, 3.1)
    for q in otw: W = W.difference(q.buffer(.08, join_style=2))
    for v in np.arange(.02, 3.05, .34):
        pas = W.intersection(box(0, v, F.L, min(3.08, v + .32)))
        if not pas.is_empty: F.relief(mat_tynk, pas, .02)
    D.gzyms(F, dt, 0, F.L, 3.1, D.skala(D.GZ_FRYZU, 1.2, 1.0))
    D.gzyms(F, dt, 0, F.L, 4.0, D.skala(D.GZ_KORDON, .8, .8))


def _drzwi_drewniane(F, u0, u1, h=2.2):
    dz = box(u0, 0, u1, h); F.osciez(MAT["detal"], dz, .26); F.relief(MAT["drewno"], dz, .04, w0=-.24)
    m = (u0 + u1) / 2
    for x0, x1 in ((u0 + .1, m - .05), (m + .05, u1 - .1)):
        for v0, v1 in ((.3, 1.0), (1.2, h - .15)): F.relief(MAT["drewno"], box(x0, v0, x1, v1), .02, w0=-.2)
    F.relief(MAT["detal"], box(u0 - .15, h, u1 + .15, h + .18), .05)
    return dz


def _sklep(F, u0, u1, uklad, drzwi, rodzaj, mat_ramy):
    wr = D76.witryna(F, u0, u1, uklad, mat_ramy, drzwi=drzwi, mat_osc=MAT["detal"])
    D76.wnetrze(F, u0 + .05, u1 - .05, wr, rodzaj, glebokosc=4.5)
    return box(u0, 0, u1, D76.WITRYNA_H)


def _wykusz(S, FB, k_nr, dt):
    from pierzeja_wsch import Lico
    u0, u1, gl = WYK; Lw = u1 - u0
    Fw = Lico(S, G, FB.P(u0, 0, gl), FB.t, FB.n, Lw); Fw._tynk = MAT["b"]
    otw = []
    for v0, v1 in (P1, P2):
        for a, b in ((.8, 1.4), (2.0, 3.4), (4.05, 4.65)):
            q = box(a, v0 + .1, b, v1 + .1); otw.append(q)
            k_nr = D.okno(Fw, q, k_nr, MAT["rama"], MAT["b"], gl=.16, slupek=b - a > 1.0, slemie=.28)
            Fw.relief(dt, q.buffer(.08, join_style=2).difference(q), .035)
    K.sciana(Fw, MAT["b"], 3.5, 11.9, otw, mapa=(-u0, FB.L, HB))
    for v0 in (3.62, 7.62): _balustrada(Fw, dt, .45, Lw - .45, v0, v0 + .6)
    D.gzyms(Fw, dt, 0, Lw, 3.4, D.skala(D.GZ_KORDON, 1.2, 1.2))
    D.gzyms(Fw, dt, 0, Lw, 6.95, D.skala(D.GZ_FRYZU, 1.0, 1.0))
    D.gzyms(Fw, dt, 0, Lw, 11.45, D.skala(D.GZ_KORONUJACY, .75, .7))
    # boki wykusza z wąskimi okienkami
    for uu, n in ((u0, -FB.t), (u1, FB.t)):
        A, B = FB.P(uu, 0, 0), FB.P(uu, 0, gl); t = nrm(np.cross(n, UP))
        o = A if np.dot(B - A, t) > 0 else B
        Fs = Lico(S, G, o, t, n, gl); Fs._tynk = MAT["b"]; os_ = []
        for v0, v1 in (P1, P2):
            q = box(.22, v0 + .1, .58, v1 + .1); os_.append(q); k_nr = D.okno(Fs, q, k_nr, MAT["rama"], MAT["b"], gl=.12, slupek=False, slemie=.28)
        K.sciana(Fs, MAT["b"], 3.5, 11.9, os_)
    # spód (płyta na konsolach) i daszek
    S.box(G, dt, FB.P(u0 - .05, 3.28, 0), FB.t, UP, FB.n, Lw + .1, .22, gl + .06)
    for uu in (u0 + .35, u1 - .35, (u0 + u1) / 2): D.konsola(FB, dt, uu, 3.28, h=.55, d=gl, szer=.16)
    S.box(G, MAT["okap"], FB.P(u0 - .05, 11.88, 0), FB.t, UP, FB.n, Lw + .1, .06, gl + .12)
    return k_nr


def zbuduj(S, P, inne=None, k_nr=0):
    """P — obrys OSM w139710873 (cały); buduje biały dom, zwraca (k_nr, obrys różowej części dla generatora)."""
    Pw, Pr = podziel(P)
    FA, FB, FC = lica(S, Pw); dt = MAT["detal"]
    FA._tynk, FB._tynk, FC._tynk = MAT["a"], MAT["b"], MAT["c"]
    # Podwale
    otw = []
    for u in OSIE_A:
        o_, k_nr = _okna_osi(FA, u, k_nr, dt, MAT["bez"]); otw += o_
    sk = [_sklep(FA, .15, 2.25, (1.2,), (), "A", MAT["rama_sklepu"]), _sklep(FA, 3.2, 5.8, (4.1, 4.9), ((4.1, 4.9),), "B", MAT["rama_sklepu"]),
          _sklep(FA, 14.3, 18.4, (15.95, 16.75), ((15.95, 16.75),), "A", MAT["rama_sklepu"])]
    sk.append(_drzwi_drewniane(FA, 10.0, 11.3))
    D76.tablica(FA, MAT["szyld"], MAT["rama_sklepu"], 14.9, 17.8, 2.45, 2.92)
    K.sciana(FA, MAT["a"], 0, H_TOP, otw + sk, mapa=(0.0, FA.L, HB)); _parter(FA, MAT["a"], sk, dt)
    _attyka(FA, OSIE_A, dt); _okap(FA, dt)
    # ścięty narożnik z wykuszem
    sk = [_sklep(FB, 1.85, 2.75, (), ((1.85, 2.75),), "A", MAT["rama_sklepu"]), _sklep(FB, .35, 1.5, (), (), "A", MAT["rama_sklepu"])]
    D76.tablica(FB, MAT["szyld"], MAT["rama_sklepu"], 1.55, 3.05, 2.98, 3.3)
    osie_b = (1.7, 4.9); otw = []
    for u in osie_b:
        q = box(u - .33, ATT[0], u + .33, ATT[1]); otw.append(q); k_nr = D.okno(FB, q, k_nr, MAT["rama"], MAT["b"], gl=.14, slupek=False, slemie=0)
    K.sciana(FB, MAT["b"], 0, H_TOP, otw + sk, mapa=(0.0, FB.L, HB)); _parter(FB, MAT["b"], sk, dt)
    _attyka(FB, osie_b, dt); _okap(FB, dt)
    k_nr = _wykusz(S, FB, k_nr, dt)
    # Długa
    otw = []
    for u in OSIE_C:
        o_, k_nr = _okna_osi(FC, u, k_nr, dt, MAT["bez"]); otw += o_
    sk = [_sklep(FC, 2.2, 3.6, (), (), "B", MAT["rama_sklepu"]), _sklep(FC, 4.6, 6.7, (5.65,), (), "A", MAT["rama_sklepu"]),
          _drzwi_drewniane(FC, 8.0, 8.8)]
    K.sciana(FC, MAT["c"], 0, H_TOP, otw + sk, mapa=(0.0, FC.L, HB)); _parter(FC, MAT["c"], sk, dt)
    _attyka(FC, OSIE_C, dt); _okap(FC, dt)
    # pozostałe ściany, dach
    import pierzeja_pn as PN
    fronty = [((float(F.P(0, 0, 0)[0]), float(F.P(0, 0, 0)[2])), (float(F.P(F.L, 0, 0)[0]), float(F.P(F.L, 0, 0)[2]))) for F in (FA, FB, FC)]
    inne_ = unary_union([q for q in (inne, Pr) if q is not None and not q.is_empty])
    k_nr = PN.reszta_scian(S, G, Pw, fronty, H_TOP, k_nr, [], inne_, mat=MAT["bok"], okna=True, gz=12.9, kordon=3.1, mat_gz=MAT["bok"])
    K.dach(S, G, Pw, FA, inne_, H_TOP, MAT["dach"], MAT["bok"], spadek=22.0)
    return k_nr, Pr
