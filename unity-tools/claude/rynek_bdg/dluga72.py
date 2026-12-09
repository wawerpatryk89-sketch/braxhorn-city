"""MIASTO R1 — Długa 72 (trzyosiowa kamienica z ciemnym granitowym parterem), 1:1 ze zdjęcia IMG_3101 (9.12.2026).

Właściciel 10:22: „Pracuj dalej cały czas” — trzecia kamienica po Długiej 76 i 74, ten sam pomiar (lico w płaszczyźnie 76:
OSM w139710879, u 23,10–30,24). Barwy (sRGB, cień): tynk jasnokremowy 194/186/175, opaski 192/177/164, gzymsiki nadokienne
i gzyms koronujący ochrowe 160/142/119, granit parteru 90/82/74, tablica czarna, dach z jasnoszarej blachy.

ELEMENTY (u — metry od narożnika Długiej 76, v — od chodnika):
  • 3 osie okien 24,50 / 26,58 / 28,73, okna 0,9 m: I p. 5,06–6,77 (parapety 4,95, gzymsiki 6,95), II p. 8,25–10,03
    (parapety 8,15, fryz 10,1–10,25 i gzymsik do 10,45); opaski 0,12;
  • parter obłożony ciemnym granitem do 3,95; witryna 24,0–29,45 do 2,9 w czarnej ramie, drzwi w środku 26,45–27,45;
    tablica 24,47–29,32 × 3,14–3,72 z okrągłym znakiem (r 0,45) — napis ogólny „CUKIERNIA · KAWIARNIA” zamiast nazwy lokalu;
    za szybą kawiarnia (lada, stołki, lampy);
  • pas z kordonem 4,3; gzyms kordonowy 7,42; gzyms koronujący 11,26–11,77 z kroksztynami; dach z blachy.
ZAŁOŻENIA: wnętrze lokalu (zdjęcie: ciemne, naklejki na szybie — bez naklejek); tył od podwórza okna w rzędach.
"""
import numpy as np
from shapely.geometry import Point, box
from shapely.ops import unary_union

from kit import UP
import brud as BR
import detal as D
import dluga74 as D74
import dluga76 as D76
import kamienica as K

OSM = "w139710879"
G = "dluga72"
U0, U1 = 23.10, 30.24
HB = 12.5
MAPA = (U0, U1 - U0, HB)
H_OKAP = 11.77
OSIE = (24.50, 26.58, 28.73)
OKNO_SZ = .9
P1 = (5.06, 6.77)
P2 = (8.25, 10.03)
MAT = {"tynk": "d72_tynk", "tynk_bok": "d72_tynk_bok", "detal": "d72_detal", "granit": "d72_granit", "dach": "d72_dach",
       "rama": "d72_rama_okna"}


def mapa_brudu():
    L = U1 - U0; B = BR.Brud(L, HB, ziarno=72)
    B.plamy(.18, 1.4)
    for u in OSIE:
        x = u - U0
        B.zaciek(x - .55, x + .55, 8.15, dl=.6, sila=.5)
        B.zaciek(x - .55, x + .55, 4.95, dl=.5, sila=.4)
        for s in (-1, 1): B.zaciek(x + s * .68 - .06, x + s * .68 + .06, 10.25, dl=1.5, sila=.4, okres=.05)
    B.pas_pod(0, L, 11.26, .6, .35); B.pas_pod(0, L, 7.42, .35, .2)
    for x, dl in ((.25, 3.0), (6.9, 2.4)): B.zaciek(x - .15, x + .15, 11.26, dl=dl, sila=.4, okres=.04)
    return B


def zbuduj(S, P, inne=None, k_nr=0):
    from pierzeja_wsch import Lico
    F0 = D74.lico(S); F = Lico(S, G, F0.o, F0.t, F0.n, U1)
    dt = MAT["detal"]
    otw = []
    for u in OSIE:
        for (v0, v1), gl in ((P1, .18), (P2, .18)):
            q = box(u - OKNO_SZ / 2, v0, u + OKNO_SZ / 2, v1); otw.append(q)
            k_nr = D.okno(F, q, k_nr, MAT["rama"], MAT["tynk"], gl=gl, slemie=.3)
            F.relief(dt, q.buffer(.12, join_style=2).difference(q), .035)
        D.gzyms(F, dt, u - .62, u + .62, P1[0] - .11, D.PARAPET)
        D.gzyms(F, dt, u - .7, u + .7, 6.95, D.GZ_NADOKIENNY)
        D.gzyms(F, dt, u - .62, u + .62, P2[0] - .1, D.PARAPET)
        F.relief(dt, box(u - .6, 10.1, u + .6, 10.25), .03)
        D.gzyms(F, dt, u - .7, u + .7, 10.25, D.GZ_NADOKIENNY)
    # parter: granit, witryna, tablica ze znakiem; wnętrze kawiarni
    wit = box(24.0, 0, 29.45, 2.95)
    F.relief(MAT["granit"], box(U0 + .05, 0, U1, 3.95).difference(wit), .04)
    wr = D76.witryna(F, 24.0, 29.45, (25.4, 26.45, 27.45, 28.5), "latarnia_czarna", drzwi=((26.45, 27.45),), mat_osc=MAT["granit"])
    D76.wnetrze(F, 24.05, 29.4, wr, "B", glebokosc=5.0)
    D76.tablica(F, "d72_szyld", "latarnia_czarna", 24.47, 29.32, 3.14, 3.72, d=.08, w0=.04)
    S.rura(G, "latarnia_czarna", F.P(27.0, 3.43, .12), F.P(27.0, 3.43, .24), .45, seg=24)
    F.tri("d72_znak", Point(27.0, 3.43).buffer(.43, 24), .245, uv1=lambda u, v: ((u - 26.57) / .86, (v - 3.0) / .86))
    # ściana, kordony, gzyms koronujący z kroksztynami
    K.sciana(F, MAT["tynk"], 3.95, H_OKAP + .25, otw, u0=U0, u1=U1, mapa=MAPA)
    D.gzyms(F, dt, U0, U1, 4.3, D.GZ_KORDON)
    D.gzyms(F, dt, U0, U1, 7.42, D.GZ_KORDON)
    F.relief(dt, box(U0, 11.0, U1, 11.26), .025)
    for u in np.arange(U0 + .35, U1 - .2, .62): D.konsola(F, dt, u, 11.26, h=.24, d=.16, szer=.1, w0=.025)
    D.gzyms(F, dt, U0, U1, 11.26, D.skala(D.GZ_KORONUJACY, 1.4, 1.05))
    import pierzeja_pn as PN
    front = ((float(F.P(U1, 0, 0)[0]), float(F.P(U1, 0, 0)[2])), (float(F.P(U0, 0, 0)[0]), float(F.P(U0, 0, 0)[2])))
    k_nr = PN.reszta_scian(S, G, P, [front], H_OKAP + .25, k_nr, [], inne, mat=MAT["tynk_bok"], okna=True, gz=11.26,
                           kordon=4.3, mat_gz=MAT["tynk_bok"])
    K.dach(S, G, P, F, inne, H_OKAP, MAT["dach"], MAT["tynk_bok"], w_ciecia=(-12.25,))
    return k_nr
