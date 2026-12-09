"""MIASTO R1 — Długa 74 (kamienica z barokowym szczytem obok Długiej 76), 1:1 ze zdjęcia właściciela IMG_3101 (9.12.2026).

9.12, 05:39 właściciel: „stary rynek cały, osiedle, wszystko”; 10:22: „Pracuj dalej cały czas”. Druga kamienica metodą Miasta
Mistrzów, po Długiej 76 (06:28: „Teraz to wygląda”).

POMIAR: to samo wyprostowane zdjęcie co Długa 76 (rynek_bdg/pomiar_d76.py) — lico 74 leży w tej samej płaszczyźnie (OSM
w139710867: od u = 16,77 do 23,10 m od narożnika 76, odchyłka 4 cm), więc ten sam układ metrów. Barwy (sRGB, cień): tynk
kremowy 180/168/152, detal ochrowy (opaski, naczółek, gzymsy, obramienia szczytu) ok. 160/136/100, cokół z cegły 102/51/40,
drzwi 22/13/13, rama witryny 117/79/59, szyba witryny zaklejona mleczną folią 148/154/145, łupek dachu 71/61/59, hełm 136/129/115.

ELEMENTY (u — metry od narożnika Długiej 76 przy Podwalu, jak w dluga76.py; v — od chodnika):
  • parter: cokół z cegły 0–0,73; witryna w łuku odcinkowym 17,62–20,68 (wezgłowia 2,18, klucz 2,55) z drewnianą ramą,
    naświetlem nad ślemieniem 2,03, dużą szybą (folia) 17,7–19,6, słupkiem i drzwiami 19,78–20,55; drzwi do klatki
    21,58–22,2 do 2,1 z dwoma okienkami o łukowym zamknięciu nad nimi (2,39–2,96) w jasnym obramieniu 21,5–22,6;
  • kordon 4,0; I p.: z lewej okno dwudzielne (dwa okna 18,0–18,9 i 19,1–19,98, 4,4–6,35, kamienny słupek) w ochrowej opasce,
    nad nim fryz z ząbkami i naczółek trójkątny do 7,55; z prawej okno 21,55–22,25 z fryzem z ząbkami i gzymsem 6,6–6,85;
  • II p.: okna dwudzielne 18,0–20,0 i pojedyncze 21,57–22,42 (8,1–9,98) w opaskach, parapety 7,9, gzymsiki 10,1;
  • szczyt barokowy nad lewą częścią: ściana 17,35–20,45 od 11,3, pionowe boki do 12,35 i wypukłe łuki do 17,85 / 19,95
    na 13,1, płyta do 13,45; okienka dwudzielne 18,61–18,97 i 19,1–19,45 (11,98–12,88) w opasce, kartusz 11,06–11,92;
    gzyms 13,45, attyka 13,7–14,17, gzyms 14,17, hełm esowy z blachy do 15,3, iglica z kulą do 16,35;
  • z prawej (20,45–23,1) gzyms koronujący 10,96–11,47, dach z łupka z lukarną 20,64–21,66 (okno 20,85–21,45, 11,8–12,9,
    daszek do 13,65); dach zaczyna się za płytą szczytu (bez okapu przed szczytem).
ZAŁOŻENIA: głębokość płyty szczytu 0,45; hełm na rzucie 1,0 × 0,6; tył i boki ślepe od sąsiadów, od podwórza okna w rzędach.
"""
import math

import numpy as np
from shapely.geometry import Point, Polygon, box
from shapely.ops import unary_union

from kit import UP, nrm
from pierzeja_wsch import Lico
import brud as BR
import detal as D
import dluga76 as D76
import kamienica as K

OSM = "w139710867"
G = "dluga74"
U0, U1 = 16.77, 23.10
HB = 16.5
MAPA = (U0, U1 - U0, HB)
H_OKAP = 11.47
MAT = {"tynk": "d74_tynk", "tynk_bok": "d74_tynk_bok", "detal": "d74_detal", "cegla": "d74_cegla", "drewno": "d74_drewno",
       "drzwi": "d74_drzwi", "folia": "d74_folia", "dach": "d74_dach", "helm": "d74_helm", "rama": "d76_rama_okna",
       "szyba": "d76_szyba"}

GZ_KOR74 = D.skala(D.GZ_KORONUJACY, 1.4, 1.0)                     # .51 × .39 (10,96–11,47)
SZCZYT_U = (17.35, 20.45)


def lico(S):
    """Lico w tym samym układzie co Długa 76 (u od narożnika 76, ta sama płaszczyzna)."""
    a = np.array([D76.FRONT[1][0], 0.0, D76.FRONT[1][1]]); b = np.array([D76.FRONT[0][0], 0.0, D76.FRONT[0][1]])
    t = nrm(b - a); n = np.array([t[2], 0.0, -t[0]])
    return Lico(S, G, a, t, n, U1)


def obrys_szczytu():
    """Ściana szczytu (kształt lica powyżej 11,3): pionowe boki do 12,35, ćwierćłuki do 17,85 / 19,95 na 13,1, góra 13,45."""
    a, b = SZCZYT_U
    pts = [(a, 11.3), (b, 11.3), (b, 12.35)]
    for k in range(1, 9):                                              # prawy łuk wypukły (środek (b − 0,5; 12,35))
        t = math.pi / 2 * k / 8
        pts.append((b - .5 + .5 * math.cos(t), 12.35 + .75 * math.sin(t)))
    pts += [(b - .5, 13.45), (a + .5, 13.45)]
    for k in range(0, 9):
        t = math.pi / 2 * (1 - k / 8)
        pts.append((a + .5 - .5 * math.cos(t), 12.35 + .75 * math.sin(t)))
    return Polygon(pts).buffer(0)


def okna(F, k_nr):
    """Otwory i stolarka; zwraca (otwory, k_nr)."""
    otw = []
    # I p.: dwudzielne + pojedyncze
    for q in (box(18.0, 4.4, 18.9, 6.35), box(19.1, 4.4, 19.98, 6.35), box(21.55, 4.4, 22.25, 6.35)):
        otw.append(q); k_nr = D.okno(F, q, k_nr, MAT["rama"], MAT["detal"], gl=.18, slemie=.32)
    # II p.
    for q in (box(18.0, 8.1, 18.95, 9.98), box(19.05, 8.1, 20.0, 9.98), box(21.57, 8.12, 22.42, 9.98)):
        otw.append(q); k_nr = D.okno(F, q, k_nr, MAT["rama"], MAT["detal"], gl=.18, slemie=.3)
    # szczyt: okienka dwudzielne
    for q in (box(18.61, 11.98, 18.97, 12.88), box(19.1, 11.98, 19.45, 12.88)):
        otw.append(q); k_nr = D.okno(F, q, k_nr, MAT["rama"], MAT["detal"], gl=.16, slupek=False, slemie=.0)
    return otw, k_nr


def detale(F):
    S, g = F.S, F.g
    dt = MAT["detal"]
    # opaski okien (ochra), kamienne słupki okien dwudzielnych
    for zew, wew in ((box(17.8, 4.3, 20.1, 6.45), box(18.0, 4.4, 19.98, 6.35)), (box(21.4, 4.3, 22.38, 6.45), box(21.55, 4.4, 22.25, 6.35)),
                     (box(17.88, 8.04, 20.13, 10.13), box(18.0, 8.1, 20.0, 9.98)), (box(21.47, 8.05, 22.52, 10.1), box(21.57, 8.12, 22.42, 9.98)),
                     (box(18.45, 11.92, 19.6, 12.98), box(18.61, 11.98, 19.45, 12.88))):
        F.relief(dt, zew.difference(wew), .05)
    for q in (box(18.9, 4.4, 19.1, 6.35), box(18.95, 8.1, 19.05, 9.98), box(18.97, 11.98, 19.1, 12.88)):
        F.relief(dt, q, .05)
    # kordon, parapety, fryzy z ząbkami, naczółek, gzymsy
    D.gzyms(F, dt, U0, U1, 4.0, D.GZ_KORDON)
    for a, b in ((17.75, 20.15), (21.35, 22.45)): D.gzyms(F, dt, a, b, 4.2, D.PARAPET, w0=.0)
    for a, b in ((17.75, 20.4), (21.3, 22.65)): D.gzyms(F, dt, a, b, 7.9, D.PARAPET)
    for a, b in ((17.85, 20.25), (21.4, 22.6)):                       # fryz z ząbkami pod naczółkiem / gzymsem I p.
        F.relief(dt, box(a, 6.38, b, 6.62), .03)
        for u in np.arange(a + .06, b - .04, .17):
            F.relief(dt, box(u, 6.4, u + .08, 6.6), .08)
    D.naczolek(F, dt, 19.05, 6.62, 2.6, .63, D.skala(D.GZ_NADOKIENNY, .8, .9), kroki_skos=D.skala(D.GZ_NADOKIENNY, .65, .8))
    D.rozeta(F, dt, 19.05, 6.98, r=.12, w0=.01, d=.05, platki=10)        # muszla/rozeta w tympanonie
    D.gzyms(F, dt, 21.27, 22.75, 6.62, D.GZ_NADOKIENNY)
    for a, b in ((17.82, 20.18), (21.42, 22.57)): D.gzyms(F, dt, a, b, 10.1, D.skala(D.GZ_NADOKIENNY, .55, .6))
    # gzyms koronujący poza szczytem (z prawej; z lewej krótki odcinek przy Długiej 76)
    D.gzyms(F, dt, U0, SZCZYT_U[0], 10.96, GZ_KOR74)
    D.gzyms(F, dt, SZCZYT_U[1], U1, 10.96, GZ_KOR74)
    # kartusz pod okienkami szczytu: tarcza z zaokrąglonym dołem i ramką
    kart = box(18.52, 11.42, 19.68, 11.92).union(Point(19.1, 11.42).buffer(.58, 24).intersection(box(18.52, 10.8, 19.68, 11.42)))
    kart = kart.intersection(box(18.4, 11.06, 19.8, 11.95))
    F.relief(dt, kart, .05)
    F.relief(dt, kart.buffer(-.09), .03, w0=.05)
    # obramienie szczytu (pas ochry wzdłuż boków i łuków)
    sz = obrys_szczytu()
    F.relief(dt, sz.difference(sz.buffer(-.12)).difference(box(0, 0, 40, 11.42)), .03)
    D.gzyms(F, dt, 17.65, 20.15, 13.45, D.skala(D.GZ_FRYZU, 1.1, 1.0))
    # attyka 13,7–14,17 (bryła na płycie szczytu) z narożnymi „uszami”, gzyms 14,17, hełm
    A = Lico(S, g, F.o + F.n * .05, F.t, F.n, F.L)
    S.box(g, MAT["tynk"], F.P(18.0, 13.7, -.45), F.t, UP, F.n, 1.8, .47, .5)
    for u in (18.0, 19.62): S.box(g, dt, F.P(u - .06, 13.7, .05), F.t, UP, F.n, .3, .47, .06)
    D.gzyms(A, dt, 17.9, 19.9, 14.17, D.skala(D.GZ_FRYZU, .8, .8))
    # hełm: na zdjęciu 1,2 m szeroki u dołu (18,4–19,6), wybrzuszony, esowo zwężony do 15,3, iglica z kulą do 16,35
    prof = [(0, .85), (.12, 1.0), (.3, 1.02), (.45, .95), (.58, .78), (.68, .55), (.76, .35), (.84, .22), (.94, .14)]
    K.helm(S, g, MAT["helm"], F.P(18.9, 0, -.2), F.t, F.n, .6, .36, 14.36, prof, iglica=(1.05, .05))


def parter(F, k_nr):
    """Witryna w łuku, drzwi do klatki z okienkami nad nimi, cokół z cegły. Zwraca otwory parteru."""
    S, g = F.S, F.g
    # witryna: łuk odcinkowy przez wezgłowia (17,62; 2,18) i (20,68; 2,18), klucz 2,55
    a, b, vw, vk = 17.62, 20.68, 2.18, 2.55
    c = (a + b) / 2; s = vk - vw; R = ((b - a) ** 2 / 4 + s * s) / (2 * s); cy = vk - R
    luk = [(c + R * math.sin(t), cy + R * math.cos(t)) for t in np.linspace(-math.asin((b - a) / 2 / R), math.asin((b - a) / 2 / R), 17)]
    wit = Polygon([(a, .12), (b, .12)] + luk[::-1]).buffer(0)
    F.osciez(MAT["tynk"], wit, .25)
    F.relief(MAT["detal"], Polygon([(a - .14, vw - .05)] + [(c + (R + .14) * math.sin(t), cy + (R + .14) * math.cos(t))
                                                         for t in np.linspace(-math.asin((b - a) / 2 / R) - .045, math.asin((b - a) / 2 / R) + .045, 19)]
                                   + [(b + .14, vw - .05)]).buffer(0).difference(wit), .03)                     # archiwolta
    wr = -.15
    rama = wit.difference(wit.buffer(-.08, join_style=2))
    F.relief(MAT["drewno"], rama.union(box(a, 1.98, b, 2.06)).union(box(19.6, .12, 19.78, 2.0)).intersection(wit), .07, w0=wr - .07)
    naswietle = wit.buffer(-.08, join_style=2).intersection(box(a, 2.06, b, 3.0))
    D.szyba(F, naswietle, -wr + .04, 0, MAT["szyba"])
    D.szyba(F, box(a + .08, .2, 19.6, 1.98), -wr + .04, 0, MAT["folia"])
    F.relief(MAT["drewno"], box(19.78, .12, 20.6, 1.98).difference(box(19.88, .45, 20.5, 1.9)), .05, w0=wr - .1)
    D.szyba(F, box(19.88, .45, 20.5, 1.9), -wr + .06, 0, MAT["folia"])
    S.box(g, MAT["tynk"], F.P(a, .12, -2.8), F.t, UP, F.n, b - a, 2.6, .02)                           # tył lokalu za naświetlem
    # drzwi do klatki: płyciny, klamka; okienka z łukowym zamknięciem nad nimi; jasne obramienie
    dz = box(21.58, .0, 22.2, 2.1)
    F.osciez(MAT["tynk"], dz, .22)
    F.relief(MAT["drzwi"], dz, .04, w0=-.2)
    for v0, v1 in ((.25, .95), (1.1, 1.95)):
        for u0, u1 in ((21.66, 21.86), (21.92, 22.12)):
            F.relief(MAT["drzwi"], box(u0, v0, u1, v1), .02, w0=-.16)
    S.rura(g, "stal", F.P(21.66, 1.0, -.13), F.P(21.66, 1.0, -.07), .012, seg=6)
    okienka = []
    for u0, u1 in ((21.6, 21.85), (21.95, 22.2)):
        q = box(u0, 2.39, u1, 2.84).union(Point((u0 + u1) / 2, 2.84).buffer((u1 - u0) / 2, 12).intersection(box(u0, 2.84, u1, 3.0)))
        okienka.append(q); F.osciez(MAT["tynk"], q, .18)
        D.szyba(F, q, .16, k_nr, "okno_klatka"); k_nr += 1
    F.relief(MAT["detal"], box(21.5, .0, 22.6, 3.05).difference(unary_union([dz] + okienka)), .025)
    # cokół z cegły (0–0,73), z wierzchem z cegły na płask
    cok = box(U0, 0, U1, .73).difference(unary_union([wit, dz]))
    F.relief(MAT["cegla"], cok, .04)
    return [wit, dz] + okienka, k_nr


def mapa_brudu():
    L = U1 - U0; B = BR.Brud(L, HB, ziarno=74)
    B.plamy(.2, 1.4)
    loc = lambda u: u - U0
    for a, b, v in ((17.75, 20.15, 4.2), (21.35, 22.45, 4.2), (17.75, 20.4, 7.9), (21.3, 22.65, 7.9)):
        B.zaciek(loc(a) + .15, loc(b) - .15, v, dl=1.2 if v > 7 else .3, sila=.55)
    for u in (17.85, 20.25, 21.35, 22.7): B.zaciek(loc(u) - .08, loc(u) + .08, 6.62, dl=1.4, sila=.45, okres=.05)
    B.zaciek(loc(18.55), loc(19.65), 11.06, dl=1.3, sila=.4)              # spod kartusza
    B.pas_pod(0, L, 10.96, .6, .35)
    B.pas_pod(loc(17.65), loc(20.15), 13.45, .5, .3)
    for u, dl in ((.3, 2.8), (5.9, 3.2), (2.2, 1.5)): B.zaciek(u - .15, u + .15, 10.96, dl=dl, sila=.4, okres=.04)
    B.pas_pod(0, L, 4.0, .3, .2)
    B.cokol(.9, .5)
    return B


def zbuduj(S, P, inne=None, k_nr=0):
    F = lico(S)
    otw_p, k_nr = parter(F, k_nr)
    otw, k_nr = okna(F, k_nr)
    sz = obrys_szczytu()
    sciana_ks = box(U0, 0, U1, H_OKAP + .25).union(sz)
    K.sciana(F, MAT["tynk"], 0, 0, otw_p + otw, mapa=MAPA, ksztalt=sciana_ks)
    K.plyta(F, MAT["tynk"], sz.difference(box(0, 0, 40, H_OKAP + .25)), .45, mat_tyl=MAT["tynk_bok"], v_dol=H_OKAP + .25)
    detale(F)
    lukarna(F)
    import pierzeja_pn as PN
    front = ((float(F.P(U1, 0, 0)[0]), float(F.P(U1, 0, 0)[2])), (float(F.P(U0, 0, 0)[0]), float(F.P(U0, 0, 0)[2])))
    k_nr = PN.reszta_scian(S, G, P, [front], H_OKAP + .25, k_nr, [], inne, mat=MAT["tynk_bok"], okna=True, gz=10.96,
                           kordon=4.0, mat_gz=MAT["tynk_bok"])
    K.dach(S, G, P, F, inne, H_OKAP, MAT["dach"], MAT["tynk_bok"], w_ciecia=(-12.3, -15.6), wycinki=((SZCZYT_U[0], SZCZYT_U[1], .45),))
    return k_nr


def lukarna(F):
    """Lukarna na połaci z prawej: lico cofnięte 0,55 m, okno 20,85–21,45 × 11,8–12,9, daszek dwuspadowy do 13,65."""
    S, g = F.S, F.g
    Lk = Lico(S, g, F.o - F.n * .55, F.t, F.n, F.L)
    q = box(20.85, 11.8, 21.45, 12.9)
    Lk.tri(MAT["tynk_bok"], Polygon([(20.64, 11.55), (21.66, 11.55), (21.66, 13.05), (21.15, 13.62), (20.64, 13.05)]).difference(q))
    D.okno(Lk, q, 900, MAT["rama"], MAT["tynk_bok"], gl=.1, slemie=.0)
    for s, u in ((-1, 20.64), (1, 21.66)):                              # boki (łupek), trójkąty do połaci
        S.quad(g, MAT["dach"], Lk.P(u, 11.55, 0), Lk.P(u, 13.05, 0), Lk.P(u, 13.05, -1.7), Lk.P(u, 11.55, -.4), kier=F.t * s)
    for a, b in (((20.56, 13.0), (21.15, 13.65)), ((21.15, 13.65), (21.74, 13.0))):   # daszek
        pa, pb = Lk.P(a[0], a[1], .1), Lk.P(b[0], b[1], .1)
        S.quad(g, MAT["dach"], pa, pb, pb - F.n * 2.2, pa - F.n * 2.2, kier=nrm(UP + F.t * (1 if a[0] > 21 else -1) * .9))
