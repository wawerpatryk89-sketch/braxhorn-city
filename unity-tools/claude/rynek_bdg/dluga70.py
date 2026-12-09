"""MIASTO R1 — Długa 70 (trzyosiowa jasna kamienica z okulusami we fryzie), 1:1 ze zdjęć IMG_3101 i IMG_3102 (9.12.2026).

Właściciel 10:22 i 11:33: „Pracuj dalej cały czas”, „Dawaj, pracuj dalej”; 11:10: okna jak w Mieście Mistrzów (odbicie,
nie zawartość ze zdjęć). Czwarta kamienica Długiej po 76, 74 i 72: lico w tej samej płaszczyźnie (OSM w139710876,
u 30,24–37,02). Pomiar pięter z wyprostowanego IMG_3101 (brzeg kadru — rozmyty, ±10 cm), układ i detal z IMG_3102.
Barwy (cień): tynk jasny szaroliliowy 172/166/166, opaski i gzymsiki białe, dach z szaroniebieskiej blachy.

ELEMENTY: 3 osie 31,33 / 33,20 / 35,07, okna 0,95 m: I p. 4,55–6,35 w białych opaskach z płyciną i gzymsikiem 6,6;
II p. 8,1–9,9 z gzymsikiem 10,1; kordon 4,2, gzyms kordonowy 7,35; fryz 10,85–11,5 z okulusami (r 0,17) nad osiami;
gzyms koronujący od 11,55. ZAŁOŻENIE (parter zasłonięty na zdjęciach): drzwi 30,9–31,9 w białym obramieniu i witryna
32,6–36,4 z wnętrzem.
"""
import math

import numpy as np
from shapely.geometry import Point, box

import brud as BR
import detal as D
import dluga74 as D74
import dluga76 as D76
import kamienica as K

OSM = "w139710876"
G = "dluga70"
U0, U1 = 30.24, 37.02
HB = 12.6
MAPA = (U0, U1 - U0, HB)
H_OKAP = 12.0
OSIE = (31.33, 33.20, 35.07)
OKNO_SZ = .95
P1 = (4.55, 6.35)
P2 = (8.10, 9.90)
MAT = {"tynk": "d70_tynk", "tynk_bok": "d70_tynk_bok", "detal": "d70_detal", "dach": "d70_dach", "rama": "d76_rama_okna"}


def mapa_brudu():
    L = U1 - U0; B = BR.Brud(L, HB, ziarno=70)
    B.plamy(.18, 1.5)
    for u in OSIE:
        x = u - U0
        B.zaciek(x - .55, x + .55, P2[0] - .1, dl=.7, sila=.5)
        B.zaciek(x - .55, x + .55, P1[0] - .1, dl=.4, sila=.35)
        for s in (-1, 1): B.zaciek(x + s * .7 - .06, x + s * .7 + .06, 6.6, dl=1.2, sila=.4, okres=.05)
        B.zaciek(x - .2, x + .2, 11.0, dl=1.0, sila=.3)
    B.pas_pod(0, L, 11.55, .6, .35); B.pas_pod(0, L, 7.35, .35, .2)
    B.cokol(.6, .45)
    return B


def zbuduj(S, P, inne=None, k_nr=0):
    from pierzeja_wsch import Lico
    F0 = D74.lico(S); F = Lico(S, G, F0.o, F0.t, F0.n, U1)
    dt = MAT["detal"]
    otw = []
    for u in OSIE:
        for (v0, v1) in (P1, P2):
            q = box(u - OKNO_SZ / 2, v0, u + OKNO_SZ / 2, v1); otw.append(q)
            k_nr = D.okno(F, q, k_nr, MAT["rama"], MAT["tynk"], gl=.18, slemie=.3)
            F.relief(dt, q.buffer(.11, join_style=2).difference(q), .04)
        D.gzyms(F, dt, u - .62, u + .62, P1[0] - .11, D.PARAPET)
        F.relief(dt, box(u - .58, 6.42, u + .58, 6.6), .03)                       # płycina nad oknem I p.
        D.gzyms(F, dt, u - .72, u + .72, 6.6, D.GZ_NADOKIENNY)
        D.gzyms(F, dt, u - .62, u + .62, P2[0] - .1, D.PARAPET)
        D.gzyms(F, dt, u - .66, u + .66, 10.1, D.skala(D.GZ_NADOKIENNY, .7, .8))
        ok = Point(u, 11.17).buffer(.17, 16); otw.append(ok)                       # okulus we fryzie
        F.osciez(MAT["tynk"], ok, .2); D.szyba(F, ok, .18, k_nr, "okno_klatka"); k_nr += 1
        F.relief(dt, ok.buffer(.07, 16).difference(ok), .04)
    # parter (ZAŁOŻENIE): drzwi w obramieniu, witryna z wnętrzem
    dz = box(30.9, 0, 31.9, 2.6); otw.append(dz)
    F.osciez(MAT["tynk"], dz, .22); F.relief("d74_drzwi", dz, .04, w0=-.2)
    for v0, v1 in ((.3, 1.1), (1.3, 2.3)): F.relief("d74_drzwi", box(31.0, v0, 31.8, v1), .02, w0=-.16)
    F.relief(dt, dz.buffer(.14, join_style=2).difference(dz).intersection(box(0, 0, 99, 3.0)), .035)
    wit = box(32.6, 0, 36.4, 2.95); otw.append(wit)
    wr = D76.witryna(F, 32.6, 36.4, (33.85, 35.1), "d74_drewno", drzwi=(), mat_osc=MAT["tynk"])
    D76.wnetrze(F, 32.65, 36.35, wr, "B", glebokosc=5.0)
    # ściany, kordony, fryz, gzyms koronujący
    K.sciana(F, MAT["tynk"], 0, H_OKAP + .25, otw, u0=U0, u1=U1, mapa=MAPA)
    D.gzyms(F, dt, U0, U1, 4.2, D.GZ_KORDON)
    D.gzyms(F, dt, U0, U1, 7.35, D.GZ_KORDON)
    F.relief(dt, box(U0, 10.85, U1, 10.92), .02); F.relief(dt, box(U0, 11.45, U1, 11.52), .02)
    D.gzyms(F, dt, U0, U1, 11.55, D.skala(D.GZ_KORONUJACY, 1.2, 1.0))
    import pierzeja_pn as PN
    front = ((float(F.P(U1, 0, 0)[0]), float(F.P(U1, 0, 0)[2])), (float(F.P(U0, 0, 0)[0]), float(F.P(U0, 0, 0)[2])))
    k_nr = PN.reszta_scian(S, G, P, [front], H_OKAP + .25, k_nr, [], inne, mat=MAT["tynk_bok"], okna=True, gz=11.55,
                           kordon=4.2, mat_gz=MAT["tynk_bok"])
    K.dach(S, G, P, F, inne, H_OKAP, MAT["dach"], MAT["tynk_bok"], w_ciecia=(-13.1, -19.7))
    return k_nr
