"""MIASTO R1 — Długa 76 (Bydgoszcz, narożnik przy Podwalu), 1:1 ze zdjęcia właściciela IMG_3101 (Street View 04.2023).

9.12.2026, 05:34 właściciel: „Zobacz ten żółty budynek… jakie on ma gzymsy… a u ciebie nie ma nic. To jest raz. Po drugie
tekstury… szyby… tragedia”. Pierwszy budynek robiony metodą wykonawcy Miasta Mistrzów (pomiar na zdjęciu, lista elementów,
test proporcji, render z tego samego miejsca obok zdjęcia).

POMIAR (work/d76/prostuj.py): zdjęcie wyprostowane — punkt zbiegu pionów y = −1990 px (krawędzie lica), wysokości
z dwustosunku z punktem zbiegu, skala pozioma z szerokości lica 16,8 m (OSM w139710860); pion skalowany poziomą skalą
w rzędzie 2,3 m (blisko wysokości kamery) × 1,03 — ZAŁOŻENIE ±3 %. Kontrola: drzwi sklepu 2,25 m, okna I p. 1,05 × 2,29 m.
Kolory (sRGB, elewacja północna w cieniu, średnie z próbek): tynk 196/152/81 (pas nad sklepami 203/158/73), sztukateria
(kapitele, naczółki, fryzy) ok. 172/166/158 — szarobiała, granit filarów 154/151/148, drewno witryn ciemny brąz, dach
z brązowej blachy 81/49/49.

ELEMENTY (u — metry od narożnika przy Podwalu w prawo, v — od chodnika):
  • 7 osi okien symetrycznie wokół środka c = L/2: c ± 0, 2,42, 5,03, 7,18;
  • ryzalit środkowy (3 osie) c ± 3,97, wysunięty 0,12 m, od kordonu (4,3) do belkowania; pilastry c ± 1,22 i ± 3,64,
    szer. 0,45: na I p. z prostą głowicą pod fryzem, na II p. z głowicami korynckimi 11,55–11,95;
  • parter: 3 lokale — A (ATM, białe ramy PCV) 0,55–4,58, B (kawiarnia, ciemne drewno) 5,49–9,31, C (bar azjatycki,
    ciemne drewno) 10,35–16,11; filary z jasnoszarego granitu, kinkiety 2,4 m; tablice 3,0–3,56 i 3,0–3,79;
  • pas tynku 2,95–4,15, kordon 4,15–4,3;
  • I p.: okna 4,37–6,66 (szer. 1,05), parapety, gzymsy nadokienne 7,14–7,34 szer. 1,85 na wolutowych konsolach;
  • fryz ze sztukaterią w ryzalicie 7,81–8,08 i gzyms 8,08–8,32;
  • II p.: okna 8,3–9,98 (na zdjęciu rolety — 11:10 właściciel: okna jak w Mieście Mistrzów, szyba z odbiciem, bez rolet); w ryzalicie naczółki trójkątne (10,52–11,08, szer. 1,7),
    poza ryzalitem gzymsy nadokienne 10,52–10,72 szer. 1,8 na konsolach, parapety 8,13;
  • poza ryzalitem: listwa 11,2, pary okienek strychowych 0,27 × 0,32 (11,45–11,77) nad osiami, gzyms koronujący 12,02–12,39;
  • ryzalit: architraw, fryz ze sztukaterią 12,02–12,27, gzyms 12,3–12,65, tympanon z medalionem i girlandami, szczyt
    trójkątny do 14,05;
  • dach z brązowej blachy na rąbek, 35° (ZAŁOŻENIE: z ulicy widać tylko pas 0,6 m nad gzymsem — zgodne z ok. 35°);
  • ściana od Podwala: okna w rzędach (ZAŁOŻENIE — na zdjęciu niewidoczna), te same gzymsy.
Wnętrza lokali B i C za przezroczystą szybą: posadzka, ściany, sufit, lampy wiszące, lada przy oknie, stołki metalowe
żółte i czerwone (jak na zdjęciu), lada z tyłu; A: jasne wnętrze z bankomatem.
"""
import math

import numpy as np
from shapely.geometry import LineString, Point, Polygon, box
from shapely.geometry.polygon import orient
from shapely.ops import unary_union

from kit import UP, nrm
from pierzeja_wsch import Lico
import detal as D
import brud as BR

OSM = "w139710860"
FRONT = ((-46.4, -422.01), (-30.35, -426.87))      # krawędź lica od Długiej (narożniki z OSM)
G = "dluga76"

# ----------------------------------------------------------------- wymiary (pomiar IMG_3101, opis w nagłówku)
OSIE = (-7.18, -5.03, -2.42, 0.0, 2.42, 5.03, 7.18)
OKNO_SZ = 1.05
P1 = (4.37, 6.66)
P2 = (8.30, 9.98)
RYZ = 3.97
RYZ_W = .12
PILASTRY = (-3.64, -1.22, 1.22, 3.64)
KORDON = 4.15
FRYZ1 = (7.81, 8.08)
H_SCIANY = 12.40                                  # wierzch gzymsu koronującego = okap dachu (rynna na gzymsie)
H_MUR = 12.66                                     # ściana za gzymsem do połaci (połać przy licu: 12,40 + 0,35·tg 35°)
GZ_KOR = 12.02
ENT = (11.95, 12.30)                              # belkowanie ryzalitu: architraw + fryz do 12,27, gzyms od 12,30
SZCZYT = 14.05
SKLEPY = {"A": (0.55, 4.58), "B": (5.49, 9.31), "C": (10.35, 16.11)}
WITRYNA_H = 2.95

HB = 14.15                                        # wysokość mapy zabrudzeń (UV2 lica: brud.uv)
MAT = {"tynk_bok": "d76_tynk_bok", "tynk": "d76_tynk", "pas": "d76_tynk_pas", "szt": "d76_sztukateria", "granit": "d76_granit", "drewno": "d76_drewno",
       "pcv": "d76_pcv", "rama": "d76_rama_okna", "szyba": "d76_szyba", "roleta": "d76_roleta", "dach": "d76_dach"}


def sciana(F, mat, v0, v1, otwory=(), u0=0.0, u1=None):
    """Ściana lica z UV2 w układzie mapy zabrudzeń całej fasady (brud.uv: u/L, v/HB) — Lico.sciana normuje v do v1 każdej
    ściany osobno, a mapa musi leżeć tak samo na całej elewacji i na ryzalicie."""
    W = box(u0, v0, F.L if u1 is None else u1, v1)
    for q in otwory: W = W.difference(q)
    F.tri(mat, W, uv1=lambda u, v: BR.uv(u, v, F.L, HB))


def mapa_brudu(L):
    """Zabrudzenia Długiej 76 (opis w brud.py) w miejscach z pomiaru: pod parapetami II p. i okienek strychu, spod końców
    gzymsów nadokiennych i naczółków, pod gzymsem fryzu, pod kordonem i pod gzymsem koronującym; prawa (zachodnia) część
    ciemniejsza o ok. 12 % jak na zdjęciu (tynk 173/141/84 wobec 196/152/81)."""
    c = L / 2; B = BR.Brud(L, HB)
    B.plamy(.22, 1.6)
    sl = B._maska(L * .62, L, 0, HB); n = B.a[sl].shape
    B.dodaj(sl, np.linspace(0, .2, n[1])[None, :] * np.ones((n[0], 1)))
    for o in OSIE:
        u = c + o; w_ryz = abs(o) <= RYZ
        B.zaciek(u - .7, u + .7, 8.08 if w_ryz else 8.13, dl=1.0, sila=.6)
        for s in (-1, 1): B.zaciek(u + s * .8 - .07, u + s * .8 + .07, 6.84, dl=1.8, sila=.5, okres=.05)   # spod konsol I p.
        if w_ryz:
            B.zaciek(u - .85, u + .85, 10.52, dl=.7, sila=.45)
        else:
            for s in (-1, 1): B.zaciek(u + s * .78 - .07, u + s * .78 + .07, 10.24, dl=1.5, sila=.5, okres=.05)
            B.zaciek(u - .5, u + .5, 11.45, dl=.8, sila=.5)
        B.zaciek(u - .55, u + .55, P1[0] - .1, dl=.2, sila=.2)
    B.pas_pod(c - RYZ, c + RYZ, 7.81, .5, .22)
    B.pas_pod(0, L, KORDON, .35, .2)
    B.pas_pod(0, L, GZ_KOR, .7, .4)
    B.pas_pod(c - RYZ, c + RYZ, ENT[0], .4, .24)
    for u, dl in ((.9, 3.1), (4.3, 2.2), (12.6, 2.6), (16.2, 3.4), (10.1, 1.6)):   # zacieki od okapu (rynna)
        B.zaciek(u - .18, u + .18, GZ_KOR, dl=dl, sila=.45, okres=.04)
    B.cokol(.5, .55)
    return B


def _lico(S, P):
    import pierzeja_pn as PN
    return PN.lico(S, G, P, *FRONT)


def _szyba_sklepu(F, q, w):
    """Szyba witryny (przezroczysta), płaszczyzna w (ujemne — w głąb)."""
    D.szyba(F, q, -w, 0, MAT["szyba"])


def tablica(F, mat_obrazu, mat_ramy, u0, u1, v0, v1, d=.06, w0=0.0):
    """Tablica (kaseton) nad witryną: bryła grubości d, obraz na UV2 lica (0..1)."""
    S, g = F.S, F.g
    F.relief(mat_ramy, box(u0, v0, u1, v1), d, w0=w0)
    F.tri(mat_obrazu, box(u0 + .015, v0 + .015, u1 - .015, v1 - .015), w0 + d + .004,
          uv1=lambda u, v: ((u - u0) / (u1 - u0), (v - v0) / (v1 - v0)))


def kinkiet(F, u, v, w0=.03):
    """Kinkiet na filarze (czarny, ok. 12 × 20 cm, wysięg 14 cm) — jak na zdjęciu przy każdym filarze."""
    S, g = F.S, F.g
    S.box(g, "latarnia_czarna", F.P(u - .05, v - .08, w0), F.t, UP, F.n, .1, .16, .03)
    S.box(g, "latarnia_czarna", F.P(u - .02, v - .02, w0 + .03), F.t, UP, F.n, .04, .04, .08)
    S.box(g, "latarnia_czarna", F.P(u - .06, v - .1, w0 + .08), F.t, UP, F.n, .12, .2, .1)
    S.box(g, "d76_lampa", F.P(u - .045, v - .085, w0 + .095), F.t, UP, F.n, .09, .17, .07, bez=("-z",))


# ----------------------------------------------------------------- witryny
def witryna(F, u0, u1, uklad, mat_ramy, drzwi=(), gl=.22, w_ramy=.09, mat_osc=None):
    """Witryna w otworze (u0..u1) × (0..WITRYNA_H): ościeże z granitu, rama z ślemieniem 2,5 m (naświetla), słupki wg
    uklad (pozycje u), drzwi (u_a, u_b) przeszklone z cokołem; szyby przezroczyste 4 cm za licem ramy."""
    q = box(u0, 0.0, u1, WITRYNA_H)
    F.osciez(mat_osc or MAT["granit"], q, gl)
    wr = -gl + .1                                                 # lico ramy
    _r = lambda p, d=.08: F.relief(mat_ramy, p, d, w0=wr - d)
    _r(q.difference(box(u0 + w_ramy, .12, u1 - w_ramy, WITRYNA_H - w_ramy)))
    _r(box(u0, 2.5 - w_ramy / 2, u1, 2.5 + w_ramy / 2))
    sl = sorted(set([u0 + w_ramy / 2] + list(uklad) + [u1 - w_ramy / 2]))
    for u in uklad: _r(box(u - w_ramy / 2, .12, u + w_ramy / 2, 2.5))
    for ua, ub in zip(sl, sl[1:]):                                   # naświetla nad ślemieniem
        if ub - ua > 1.4: _r(box((ua + ub) / 2 - .035, 2.5, (ua + ub) / 2 + .035, WITRYNA_H - w_ramy))
    szyby = []
    for ua, ub in zip(sl, sl[1:]):
        a, b = ua + w_ramy / 2, ub - w_ramy / 2
        if b - a < .15: continue
        jest_drzwi = any(abs((ua + ub) / 2 - (da + db) / 2) < .2 for da, db in drzwi)
        if jest_drzwi:
            # drzwi: skrzydło z ramą 0,1 i cokołem 0,25, klamka-pochwyt
            F.relief(mat_ramy, box(a, .12, b, 2.45).difference(box(a + .1, .37, b - .1, 2.35)), .05, w0=wr - .07)
            szyby.append(box(a + .1, .37, b - .1, 2.35))
            S, g = F.S, F.g
            S.rura(g, "stal", F.P(b - .16, .95, wr - .02), F.P(b - .16, 1.45, wr - .02), .015, seg=6)
            S.box(g, MAT["granit"], F.P(a - .05, 0, 0), F.t, UP, F.n, b - a + .1, .12, .28)        # próg / stopień
        else:
            F.relief(mat_ramy, box(a, .12, b, .38), .03, w0=wr - .1)                            # płycina cokołowa
            szyby.append(box(a, .38, b, 2.5 - w_ramy / 2))
        szyby.append(box(a, 2.5 + w_ramy / 2, b, WITRYNA_H - w_ramy))
    for s in szyby:
        _szyba_sklepu(F, s, wr - .045)
    return wr


def stolek(S, g, mat, c, kier, h=.75):
    """Stołek barowy z blachy (typ „Tolix”, jak na zdjęciu): siedzisko r 0,17 z obrzeżem, 4 rozstawione nogi z blachy giętej,
    obręcz na 0,3 m. c — punkt na podłodze, kier — kierunek „przodu”."""
    e1 = nrm(kier); e2 = np.cross(UP, e1)
    top = c + UP * h
    S.rura(g, mat, top - UP * .035, top, .17, seg=14)
    pts = [top + (e1 * math.cos(a) + e2 * math.sin(a)) * .17 for a in np.linspace(0, 2 * math.pi, 15)[:-1]]
    from detal import _zaslepka
    _zaslepka(S, g, mat, pts, UP, e1)
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2; d = e1 * math.cos(a) + e2 * math.sin(a)
        S.rura(g, mat, top - UP * .035 + d * .13, c + d * .24, .016, seg=4)
    for k in range(4):
        a0, a1 = math.pi / 4 + k * math.pi / 2, math.pi / 4 + (k + 1) * math.pi / 2
        p0 = c + UP * .3 + (e1 * math.cos(a0) + e2 * math.sin(a0)) * .205
        p1 = c + UP * .3 + (e1 * math.cos(a1) + e2 * math.sin(a1)) * .205
        S.rura(g, mat, p0, p1, .008, seg=4)


def lampa_wiszaca(S, g, c_sufit, dl=.9):
    """Lampa wisząca: przewód, czarny klosz stożkowy, świecąca żarówka."""
    dol = c_sufit - UP * dl
    S.rura(g, "latarnia_czarna", c_sufit, dol, .006, seg=4)
    for k in range(10):
        a0, a1 = 2 * math.pi * k / 10, 2 * math.pi * (k + 1) / 10
        e0 = np.array([math.cos(a0), 0, math.sin(a0)]); e1 = np.array([math.cos(a1), 0, math.sin(a1)])
        S.quad(g, "latarnia_czarna", dol + e0 * .04, dol + e1 * .04, dol + e1 * .13 - UP * .14, dol + e0 * .13 - UP * .14, kier=nrm(e0 + e1 + UP * .6))
        S.quad(g, "latarnia_czarna", dol + e0 * .04, dol + e0 * .13 - UP * .14, dol + e1 * .13 - UP * .14, dol + e1 * .04, kier=-nrm(e0 + e1 + UP * .6))
    S.rura(g, "d76_lampa", dol - UP * .04, dol - UP * .12, .045, seg=8)


def wnetrze(F, u0, u1, wr, rodzaj, glebokosc=5.6, h=3.3):
    """Lokal za witryną: posadzka, ściany, sufit (normalne do środka), lada przy oknie ze stołkami, lampy, lada z tyłu."""
    S, g = F.S, F.g
    w_a, w_b = wr - .12, -glebokosc
    v0 = .12
    sc = "d76_wn_sciana" if rodzaj != "A" else "d76_wn_biala"
    P = lambda u, v, w: F.P(u, v, w)
    S.quad(g, "d76_wn_posadzka", P(u0, v0, w_a), P(u1, v0, w_a), P(u1, v0, w_b), P(u0, v0, w_b), kier=UP)
    S.quad(g, "d76_wn_sufit", P(u0, h, w_a), P(u1, h, w_a), P(u1, h, w_b), P(u0, h, w_b), kier=-UP)
    S.quad(g, sc, P(u0, v0, w_b), P(u1, v0, w_b), P(u1, h, w_b), P(u0, h, w_b), kier=F.n)
    S.quad(g, sc, P(u0, v0, w_a), P(u0, v0, w_b), P(u0, h, w_b), P(u0, h, w_a), kier=F.t)
    S.quad(g, sc, P(u1, v0, w_a), P(u1, v0, w_b), P(u1, h, w_b), P(u1, h, w_a), kier=-F.t)
    if rodzaj == "A":                                               # bankomat przy ścianie bocznej
        S.box(g, "d76_atm", P(u1 - .9, v0, w_a - 1.2), F.t, UP, -F.n, .6, 1.75, .55)
        S.box(g, "d76_lampa", P(u1 - .82, v0 + 1.25, w_a - 1.205), F.t, UP, F.n, .44, .3, .005)
        for k in range(3): S.box(g, "d76_lampa", P(u0 + .6 + k * 1.2, h - .03, w_a - 1.5), F.t, UP, -F.n, .6, .03, 1.2)
        return
    # lada przy witrynie (blat 1,05 m, 0,35 głęb.) i stołki — żółte i czerwone na przemian (zdjęcie: B i C)
    S.box(g, "d76_blat", P(u0 + .15, 1.02, w_a - .02), F.t, UP, -F.n, u1 - u0 - .3, .04, .36)
    for u in np.arange(u0 + .5, u1 - .4, 1.2): S.box(g, "latarnia_czarna", P(u, .9, w_a - .04), F.t, UP, -F.n, .03, .12, .3)
    for i, u in enumerate(np.arange(u0 + .45, u1 - .3, .62)):
        stolek(S, g, "d76_stolek_zolty" if i % 2 == 0 else "d76_stolek_czerwony", P(u, v0, w_a - .62), F.n)
    for u in np.arange(u0 + .7, u1 - .4, 1.25): lampa_wiszaca(S, g, P(u, h, w_a - .55), .95)
    for u in np.arange(u0 + 1.0, u1 - .6, 2.0): lampa_wiszaca(S, g, P(u, h, -2.8), .8)
    for u in np.arange(u0 + 1.2, u1 - .8, 2.4):                       # oprawy w suficie (wnętrze widać przez szybę w dzień)
        for w in (-2.0, -4.2):
            S.box(g, "d76_lampa", P(u - .3, h - .02, w - .3), F.t, UP, F.n, .6, .02, .6, bez=("+y",))
    # lada z tyłu: front z drewna, blat, półki z butelkami/słoikami na ścianie (ciemne), tablica menu
    S.box(g, MAT["drewno"], P(u0 + .6, v0, w_b + 1.6), F.t, UP, -F.n, u1 - u0 - 1.2, 1.0, .6)
    S.box(g, "d76_blat", P(u0 + .55, v0 + 1.0, w_b + 1.65), F.t, UP, -F.n, u1 - u0 - 1.1, .05, .7)
    for v in (1.55, 1.95):
        S.box(g, "d76_blat", P(u0 + .6, v, w_b + .25), F.t, UP, -F.n, u1 - u0 - 1.2, .03, .25)
    S.box(g, "d76_menu", P(u0 + .8, 2.25, w_b + .02), F.t, UP, F.n, min(2.4, u1 - u0 - 1.6), .7, .02)


# ----------------------------------------------------------------- fasada
def front(S, F, k_nr):
    L = F.L; c = L / 2
    ox = [c + o for o in OSIE]
    zew = [u for u in ox if abs(u - c) > RYZ]
    w_ryz = [u for u in ox if abs(u - c) <= RYZ]
    q1 = [box(u - OKNO_SZ / 2, P1[0], u + OKNO_SZ / 2, P1[1]) for u in ox]
    q2z = [box(u - OKNO_SZ / 2, P2[0], u + OKNO_SZ / 2, P2[1]) for u in zew]
    strych = [box(u + s * .235 - .135, 11.45, u + s * .235 + .135, 11.77) for u in zew for s in (-1, 1)]
    ryz = box(c - RYZ, KORDON + .15, c + RYZ, ENT[1])
    sklepy = [box(a, 0.0, b, WITRYNA_H) for a, b in SKLEPY.values()]

    # --- parter: granit filarów, pas tynku, kordon
    F.relief(MAT["granit"], box(0, 0, L, WITRYNA_H).difference(unary_union(sklepy)), .03)
    sciana(F, MAT["pas"], WITRYNA_H, KORDON + .02)
    D.gzyms(F, MAT["tynk"], -.0, L, KORDON, D.GZ_KORDON, naroza=(True, False))
    # --- ściana poza ryzalitem
    otw = [q for q in q1 if abs((q.bounds[0] + q.bounds[2]) / 2 - c) > RYZ] + q2z + strych
    sciana(F, MAT["tynk"], KORDON + .02, H_MUR, otw + [ryz])
    for u in (5.25, 9.86, 16.45): kinkiet(F, u, 2.42)
    # --- okna poza ryzalitem
    for q in q1:
        u = (q.bounds[0] + q.bounds[2]) / 2
        if abs(u - c) <= RYZ: continue
        k_nr = D.okno(F, q, k_nr, MAT["rama"], MAT["tynk"], gl=.16, slemie=.3, szprosy=(P1[0] + (P1[1] - P1[0]) * .36,))
        D.gzyms(F, MAT["tynk"], u - .65, u + .65, P1[0] - .1, D.PARAPET)
        D.gzyms(F, MAT["tynk"], u - .925, u + .925, 7.14, D.GZ_NADOKIENNY)
        for s in (-1, 1): D.konsola(F, MAT["tynk"], u + s * .8, 7.14, h=.3, d=.11, szer=.11)
    for q in q2z:
        u = (q.bounds[0] + q.bounds[2]) / 2
        # 9.12, 11:10 właściciel: „okna zawsze rób takie jak Miasto Mistrzów… na zdjęcia z tego okna nie patrz… chodzi o odbicie
        # światła, żeby było realistyczne” — bez rolet ze zdjęcia: szyba z odbiciem nieba i pokój za nią (shader okien)
        k_nr = D.okno(F, q, k_nr, MAT["rama"], MAT["tynk"], gl=.16, slemie=.3)
        D.gzyms(F, MAT["tynk"], u - .775, u + .775, 8.13, D.PARAPET)
        D.gzyms(F, MAT["tynk"], u - .9, u + .9, 10.52, D.GZ_NADOKIENNY)
        for s in (-1, 1): D.konsola(F, MAT["tynk"], u + s * .78, 10.52, h=.28, d=.1, szer=.1)
    for q in strych:
        F.osciez(MAT["tynk"], q, .14)
        D.szyba(F, q.buffer(-.04, join_style=2), .12, k_nr, "okno_klatka"); k_nr += 1
        D._rama_pas(F, MAT["rama"], q, .04, -.1, .04)
    # listwa pod okienkami strychu i gzyms koronujący (poza ryzalitem; na narożniku od Podwala ucięte 45°)
    for a, b, nar in ((0.0, c - RYZ, (True, False)), (c + RYZ, L, (False, False))):
        D.gzyms(F, MAT["tynk"], a, b, 11.2, D.LISTWA, naroza=nar)
        D.gzyms(F, MAT["tynk"], a, b, GZ_KOR, D.GZ_KORONUJACY, naroza=nar)

    # --- ryzalit (lico wysunięte o 0,12 m)
    R = Lico(S, F.g, F.o + F.n * RYZ_W, F.t, F.n, L)
    q2r = [box(u - OKNO_SZ / 2, P2[0], u + OKNO_SZ / 2, P2[1]) for u in w_ryz]
    q1r = [box(u - OKNO_SZ / 2, P1[0], u + OKNO_SZ / 2, P1[1]) for u in w_ryz]
    sciana(R, MAT["tynk"], KORDON + .15, ENT[1], q1r + q2r, u0=c - RYZ, u1=c + RYZ)
    for s in (-1, 1):                                                 # boki ryzalitu
        u = c + s * RYZ
        S.quad(F.g, MAT["tynk"], F.P(u, KORDON + .15, 0), F.P(u, ENT[1], 0), F.P(u, ENT[1], RYZ_W), F.P(u, KORDON + .15, RYZ_W), kier=F.t * s)
    for q in q1r:
        u = (q.bounds[0] + q.bounds[2]) / 2
        k_nr = D.okno(R, q, k_nr, MAT["rama"], MAT["tynk"], gl=.16 + RYZ_W, slemie=.3, szprosy=(P1[0] + (P1[1] - P1[0]) * .36,))
        D.gzyms(R, MAT["tynk"], u - .65, u + .65, P1[0] - .1, D.PARAPET)
        D.gzyms(R, MAT["tynk"], u - .925, u + .925, 7.14, D.GZ_NADOKIENNY)
        for s in (-1, 1): D.konsola(R, MAT["tynk"], u + s * .8, 7.14, h=.3, d=.11, szer=.11)
    for q in q2r:
        u = (q.bounds[0] + q.bounds[2]) / 2
        k_nr = D.okno(R, q, k_nr, MAT["rama"], MAT["tynk"], gl=.16 + RYZ_W, slemie=.3)
        D.naczolek(R, MAT["szt"], u, 10.52, 1.7, .22, D.skala(D.GZ_NADOKIENNY, .8, .9), tympanon=MAT["szt"],
                   kroki_skos=D.skala(D.GZ_NADOKIENNY, .65, .8))
    # pilastry: I p. (od kordonu do fryzu, prosta głowica), II p. (od gzymsu fryzu do architrawu, głowica koryncka)
    for p in PILASTRY:
        D.pilaster(R, MAT["tynk"], c + p, KORDON + .15, FRYZ1[0], .45, .08, glowica="prosta")
        D.pilaster(R, MAT["tynk"], c + p, 8.32, ENT[0], .45, .08, mat_glowicy=MAT["szt"], glowica="koryncka", baza=False)
    # fryz I p.: pas sztukaterii z rozetami i girlandami, gzyms
    R.relief(MAT["szt"], box(c - RYZ, FRYZ1[0], c + RYZ, FRYZ1[1]), .02)
    _ornament_fryzu(R, c - RYZ + .2, c + RYZ - .2, FRYZ1, .02)
    D.gzyms(R, MAT["tynk"], c - RYZ - .05, c + RYZ + .05, FRYZ1[1], D.GZ_FRYZU)
    # belkowanie: architraw (listwa), fryz ze sztukaterią, gzyms = podstawa szczytu
    D.gzyms(R, MAT["tynk"], c - RYZ, c + RYZ, ENT[0], D.LISTWA)
    R.relief(MAT["szt"], box(c - RYZ, ENT[0] + .07, c + RYZ, ENT[1] - .03), .02)
    _ornament_fryzu(R, c - RYZ + .2, c + RYZ - .2, (ENT[0] + .07, ENT[1] - .03), .02)
    kroki_ent = D.skala(D.GZ_KORONUJACY, .94, .8); kroki_sk = D.skala(D.GZ_KORONUJACY, .7, .55)
    hs, ds = D.wymiar(kroki_ent); hsk = D.wymiar(kroki_sk)[0]
    szer = 2 * (RYZ + .2)
    alfa_h = SZCZYT - (ENT[1] + hs)
    h = alfa_h
    for _ in range(6):                                                  # wierzch skośnego gzymsu w kalenicy = 14,05
        a = math.atan2(h, szer / 2); h = alfa_h - hsk / math.cos(a)
    # ściana szczytu (tympanon) w licu ryzalitu i jego tył
    v_t = ENT[1] + hs
    tri = Polygon([(c - szer / 2, v_t), (c + szer / 2, v_t), (c, v_t + h)])
    R.tri(MAT["tynk"], tri, uv1=lambda u, v: BR.uv(u, v, L, HB))
    Bk = Lico(S, F.g, F.o - F.n * .35, -F.t, -F.n, L)
    Bk.tri(MAT["tynk"], Polygon([(-(c - szer / 2 + .1), v_t), (-(c + szer / 2 - .1), v_t), (-c, v_t + h)]).buffer(0))
    for s in (-1, 1):                                                   # górne krawędzie ściany szczytu (od dachu)
        pa, pb = F.P(c + s * (szer / 2 - .1), v_t, RYZ_W), F.P(c, v_t + h, RYZ_W)
        S.quad(F.g, MAT["dach"], pa, pb, pb - F.n * (.35 + RYZ_W), pa - F.n * (.35 + RYZ_W), kier=nrm(UP + F.t * s * .5))
    D.naczolek(R, MAT["tynk"], c, ENT[1], szer, h, kroki_ent, tympanon=MAT["tynk"], kroki_skos=kroki_sk)
    _ornament_tympanonu(R, c, v_t + .05, h)
    return k_nr


def _ornament_fryzu(F, u0, u1, vv, w0):
    """Fryz sztukatorski (zdjęcie: powtarzalny wzór co ok. 0,6 m — rozety i girlandy): rozeta, girlanda, rozeta…"""
    vm = (vv[0] + vv[1]) / 2; hh = vv[1] - vv[0]
    n = max(2, int(round((u1 - u0) / .62)))
    us = np.linspace(u0, u1, n + 1)
    for i, u in enumerate(us):
        D.rozeta(F, MAT["szt"], u, vm, r=min(.075, hh * .32), w0=w0, d=.03)
        if i < n: D.girlanda(F, MAT["szt"], u + .09, us[i + 1] - .09, vm + hh * .25, zwis=hh * .38, w0=w0, r=.017, n=7)


def _ornament_tympanonu(F, c, v0, h):
    """Tympanon: medalion (pierścień + rozeta) w środku i girlandy na boki (zdjęcie: biała sztukateria 6,0–10,8 m)."""
    vm = v0 + h * .42
    F.relief(MAT["szt"], Point(c, vm).buffer(.34, 24).difference(Point(c, vm).buffer(.25, 24)), .05, w0=.0)
    D.rozeta(F, MAT["szt"], c, vm, r=.2, w0=.0, d=.06, platki=10)
    for s in (-1, 1):
        a, b = c + s * .45, c + s * 2.3
        D.girlanda(F, MAT["szt"], min(a, b), max(a, b), vm + .12, zwis=.2, w0=.0, r=.03, n=11)
        D.rozeta(F, MAT["szt"], c + s * 2.45, vm + .1, r=.08, w0=.0, d=.04)


def parter(S, F):
    """Witryny trzech lokali z wnętrzami, tablice."""
    a0, a1 = SKLEPY["A"]; b0, b1 = SKLEPY["B"]; c0, c1 = SKLEPY["C"]
    wr = witryna(F, a0, a1, (1.78, 2.98, 4.02), MAT["pcv"], drzwi=((2.98, 4.02),))
    wnetrze(F, a0 + .05, a1 - .05, wr, "A")
    wr = witryna(F, b0, b1, (6.46, 7.6, 8.13), MAT["drewno"], drzwi=((8.13, b1 - .045),))
    wnetrze(F, b0 + .05, b1 - .05, wr, "B")
    wr = witryna(F, c0, c1, (11.6, 12.95, 14.2), MAT["drewno"], drzwi=((12.95, 14.2),))
    wnetrze(F, c0 + .05, c1 - .05, wr, "C", glebokosc=6.4)
    tablica(F, "d76_szyld_atm", "latarnia_czarna", .69, 4.56, 3.0, 3.56, d=.07)
    tablica(F, "d76_szyld_asia", "latarnia_czarna", 11.42, 15.17, 3.0, 3.79, d=.07)


def zbuduj(S, P, inne=None, k_nr=0):
    """P — obrys z OSM (shapely), inne — obrysy sąsiadów (Długa 74: ściana wspólna bez okien). Zwraca k_nr."""
    import pierzeja_pn as PN
    import ogolny
    F = _lico(S, P)
    k_nr = front(S, F, k_nr)
    parter(S, F)
    # pozostałe ściany: od Podwala okna w rzędach (ZAŁOŻENIE), tył od podwórza, przy Długiej 74 ślepa
    k_nr = PN.reszta_scian(S, G, P, [FRONT], H_MUR, k_nr, [], inne, mat=MAT["tynk_bok"], okna=True, gz=GZ_KOR, kordon=KORDON,
                           mat_gz=MAT["tynk_bok"])
    # dach: obrys wklęsły (blok frontowy głęb. 11,5 m + skrzydło tylne przy Długiej 74 do 18,6 m) — każda część osobno, bo
    # połać z krawędzi wnęki przedłużona przez skrzydło schodziła do 3 m (pierwszy render 9.12). Blok frontowy: połać od
    # ulicy, od Podwala (narożnik z okapem dookoła, jak na zdjęciu) i od podwórza; skrzydło: pulpit ku podwórzu.
    W_CIECIA = -11.52
    def _sw(u, w): p = F.o + F.t * u + F.n * w; return (float(p[0]), float(p[2]))
    przod = Polygon([_sw(-60, W_CIECIA), _sw(80, W_CIECIA), _sw(80, 40), _sw(-60, 40)])
    tyl = Polygon([_sw(-60, W_CIECIA), _sw(80, W_CIECIA), _sw(80, -80), _sw(-60, -80)])
    y_dach = H_SCIANY + .35 * math.tan(math.radians(35))
    for czesc in (P.intersection(przod), P.intersection(tyl)):
        for Qc in getattr(czesc, "geoms", [czesc]):
            if Qc.is_empty or Qc.geom_type != "Polygon" or Qc.area < 4: continue
            Q = orient(Qc.simplify(.01), 1.0); pts = list(Q.exterior.coords)[:-1]; wolne = []
            for i in range(len(pts)):
                a = np.array(pts[i]); b = np.array(pts[(i + 1) % len(pts)]); e = b - a; L_ = np.linalg.norm(e)
                m = (a + b) / 2; na = np.array([e[1], -e[0]]) / max(L_, 1e-9)            # CCW: na zewnątrz po prawej
                zew = Point(*(m + na * .3))
                wolne.append(not (P.buffer(-.01).contains(zew) or (inne is not None and inne.buffer(.4).contains(Point(*m)))))
            ogolny.dach_kamienica(S, G, Q, wolne, y_dach, MAT["dach"], 35, MAT["tynk_bok"], kal_max=6.0, ulica=None, kominy=True)
    return k_nr


def proporcje(L=16.77):
    """Liczby do testu (test_r1_dluga76_09_12.py): rozstaw osi, wysokości pięter, szczyt."""
    return {"osie": [round(L / 2 + o, 3) for o in OSIE], "P1": P1, "P2": P2, "szczyt": SZCZYT, "gzyms": H_SCIANY,
            "ryzalit": (round(L / 2 - RYZ, 3), round(L / 2 + RYZ, 3)), "sklepy": SKLEPY}
