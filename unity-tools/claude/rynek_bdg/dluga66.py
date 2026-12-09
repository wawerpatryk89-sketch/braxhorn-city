"""MIASTO R1 — Długa 66 (kremowa kamienica z fryzem sztukatorskim i ciemnym okapem), 1:1 ze zdjęcia IMG_3091 (9.12.2026).

Właściciel 11:33: „Dawaj, pracuj dalej”; 11:10: okna jak w Mieście Mistrzów. Lico za lekkim zakrętem Długiej (OSM w139710865:
krawędź (50,79; −1,2)→(57,99; −2,01) w układzie Długiej 74/76 — obrót ok. 3°), tu współrzędna x = 0…7,25 od narożnika
z Długą 68. Pomiar: wyprostowany IMG_3091 (work/d76/pomiar_3091.py: punkt zbiegu pionów z rur spustowych, szerokość z OSM,
wysokości z dwustosunku; kontrola: drzwi z naświetlem 2,92 m). Barwy (cień): tynk beżowy 170/158/146, opaski i obramienie
drzwi 175/170/166, fryz 155/146/135, okap ciemny, drzwi i rama zakładu ciemny brąz.

ELEMENTY (x od narożnika z 68, v od chodnika): zakład z dużą witryną 0,11–4,64 do 3,73 (naświetle 3,27–3,69), drzwi do
klatki 5,31–6,58 do 2,93 w obramieniu z pilastrami i gzymsem 4,84–7,18 do 3,73; kordon 4,5, gzyms parapetowy 5,45;
I p. okna (osie 1,05 / 3,54 / 5,96, szer. 0,95, 5,67–7,47) w opaskach z płyciną i gzymsem nadokiennym na konsolach 8,0;
fryz ze sztukaterią 8,2–8,87 z gzymsem; II p. okna (osie 1,15 / 3,58 / 5,93, szer. 0,8, 9,2–10,47) w opaskach z gzymsikiem;
gzyms koronujący 11,0 i ciemny drewniany okap wysunięty 0,7 m (11,3–11,45).
"""
import numpy as np
from shapely.geometry import box

from kit import UP
import brud as BR
import detal as D
import dluga74 as D74
import dluga76 as D76
import kamienica as K

OSM = "w139710865"
G = "dluga66"
A, B = (50.79, -1.2), (57.99, -2.01)
HB = 12.2
P1 = (5.67, 7.47)
P2 = (9.20, 10.47)
OSIE1 = (1.05, 3.54, 5.96)
OSIE2 = (1.15, 3.58, 5.93)
H_OKAP = 11.45
MAT = {"tynk": "d66_tynk", "tynk_bok": "d66_tynk_bok", "detal": "d66_detal", "okap": "d66_okap", "dach": "lupek",
       "rama": "d76_rama_okna", "drewno": "d66_drewno"}


def lico(S):
    return K.lico_z_punktow(S, G, D74.lico(S), A, B)


def mapa_brudu(L=7.245):
    Bm = BR.Brud(L, HB, ziarno=66)
    Bm.plamy(.2, 1.5)
    for u in OSIE1:
        Bm.zaciek(u - .55, u + .55, P1[0] - .1, dl=.6, sila=.45)
        for s in (-1, 1): Bm.zaciek(u + s * .8 - .06, u + s * .8 + .06, 7.7, dl=1.3, sila=.4, okres=.05)
    for u in OSIE2: Bm.zaciek(u - .5, u + .5, P2[0] - .1, dl=.5, sila=.4)
    Bm.pas_pod(0, L, 8.2, .5, .3); Bm.pas_pod(0, L, 11.0, .7, .45)
    Bm.pas_pod(0, L, 4.5, .3, .2)
    return Bm


def zbuduj(S, P, inne=None, k_nr=0):
    F = lico(S); L = F.L; dt = MAT["detal"]; mapa = (0.0, L, HB)
    otw = []
    for u in OSIE1:
        q = box(u - .475, P1[0], u + .475, P1[1]); otw.append(q)
        k_nr = D.okno(F, q, k_nr, MAT["rama"], MAT["tynk"], gl=.2, slemie=.3)
        F.relief(dt, q.buffer(.12, join_style=2).difference(q), .04)
        for s in (-1, 1): F.relief(dt, box(u + s * .6 - .06, P1[0] + .2, u + s * .6 + .06, P1[1] + .5), .05)   # pilasterki opaski
        F.relief(dt, box(u - .55, P1[1] + .1, u + .55, 7.95), .03)                                         # płycina
        for s in (-1, 1): D.konsola(F, dt, u + s * .7, 8.0, h=.32, d=.12, szer=.1)
        D.gzyms(F, dt, u - .85, u + .85, 8.0, D.GZ_NADOKIENNY)
    for u in OSIE2:
        q = box(u - .4, P2[0], u + .4, P2[1]); otw.append(q)
        k_nr = D.okno(F, q, k_nr, MAT["rama"], MAT["tynk"], gl=.18, slemie=.3)
        F.relief(dt, q.buffer(.1, join_style=2).difference(q), .035)
        D.gzyms(F, dt, u - .55, u + .55, P2[0] - .1, D.PARAPET)
        D.gzyms(F, dt, u - .6, u + .6, P2[1] + .1, D.skala(D.GZ_NADOKIENNY, .7, .8))
    # parter: zakład z dużą witryną, drzwi do klatki w obramieniu z pilastrami
    wit = box(.11, 0, 4.64, 2.95); otw.append(wit)
    wr = D76.witryna(F, .11, 4.64, (1.84, 2.98), MAT["drewno"], drzwi=((2.98, 4.6),), mat_osc=MAT["tynk"])
    D76.wnetrze(F, .16, 4.59, wr, "B", glebokosc=5.0)
    F.relief(MAT["drewno"], box(.11, 2.95, 4.64, 3.73).difference(box(.2, 3.03, 4.55, 3.65)), .05)            # naświetle
    D.szyba(F, box(.2, 3.03, 4.55, 3.65), .02, 0, "d76_szyba")
    otw.append(box(.11, 2.95, 4.64, 3.73))
    dz = box(5.31, 0, 6.58, 2.93); otw.append(dz)
    F.osciez(MAT["tynk"], dz, .24); F.relief(MAT["drewno"], dz, .04, w0=-.22)
    for x0, x1 in ((5.4, 5.9), (5.99, 6.49)):
        for v0, v1 in ((.3, 1.2), (1.4, 2.3)): F.relief(MAT["drewno"], box(x0, v0, x1, v1), .02, w0=-.18)
        F.relief(MAT["drewno"], box(x0, 2.45, x1, 2.85), .015, w0=-.18)
    for s, x in ((-1, 4.94), (1, 7.08)): F.relief(dt, box(x - .1, 0, x + .1, 3.4), .07)                        # pilastry obramienia
    F.relief(dt, box(4.84, 2.93, 7.18, 3.4).difference(dz), .05)
    D.gzyms(F, dt, 4.8, 7.22, 3.4, D.GZ_NADOKIENNY)
    # ściany, kordony, fryz, gzyms koronujący, okap
    K.sciana(F, MAT["tynk"], 0, H_OKAP + .2, otw, u0=0, u1=L, mapa=mapa)
    D.gzyms(F, dt, 0, L, 4.5, D.GZ_KORDON)
    D.gzyms(F, dt, 0, L, 5.45, D.skala(D.PARAPET, 1.0, 1.2))
    F.relief(dt, box(.2, 8.2, L - .15, 8.87), .02)
    for u in np.linspace(.5, L - .45, 9): D.rozeta(F, dt, u, 8.53, r=.1, w0=.02, d=.04)
    for a_, b_ in zip(np.linspace(.5, L - .45, 9), np.linspace(.5, L - .45, 9)[1:]): D.girlanda(F, dt, a_ + .12, b_ - .12, 8.68, zwis=.18, w0=.02, r=.022, n=7)
    D.gzyms(F, dt, 0, L, 8.87, D.GZ_FRYZU)
    D.gzyms(F, dt, 0, L, 11.0, D.skala(D.GZ_KORONUJACY, .8, .8))
    S.box(G, MAT["okap"], F.P(-.05, 11.3, -.05), F.t, UP, F.n, L + .1, .15, .75)                              # okap drewniany
    S.box(G, MAT["okap"], F.P(-.05, 11.3, .62), F.t, UP, F.n, L + .1, .32, .08)
    import pierzeja_pn as PN
    front = ((float(F.P(L, 0, 0)[0]), float(F.P(L, 0, 0)[2])), (float(F.P(0, 0, 0)[0]), float(F.P(0, 0, 0)[2])))
    k_nr = PN.reszta_scian(S, G, P, [front], H_OKAP + .2, k_nr, [], inne, mat=MAT["tynk_bok"], okna=True, gz=11.0,
                           kordon=4.5, mat_gz=MAT["tynk_bok"])
    K.dach(S, G, P, F, inne, H_OKAP + .3, MAT["dach"], MAT["tynk_bok"], w_ciecia=(-12.9,))
    return k_nr
