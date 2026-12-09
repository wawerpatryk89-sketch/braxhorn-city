"""MIASTO R1 — Długa 64 (beżowa kamienica z parterem z piaskowca i cofniętą nadbudową), 1:1 z IMG_3091 (9.12.2026).

Właściciel 11:33: „Dawaj, pracuj dalej”; 11:10: okna jak w Mieście Mistrzów. Lico w płaszczyźnie Długiej 66 (OSM
w1296717724: krawędź (57,99; −2,01)→(64,18; −2,74) w układzie Długiej 74/76), x = X − 57,99 (0…6,23). Pomiar: ten sam
wyprostowany IMG_3091 co Długa 66 (work/d76/pomiar_3091.py). Barwy (cień): tynk 185/159/137, opaski białe 194/188/185,
okładzina parteru z piaskowca 165/148/132, stolarka ciemnobrązowa, okap ciemny, nadbudowa ceglastobrązowa 113/71/69.

ELEMENTY (x od narożnika z 66): parter obłożony płytami piaskowca do 4,0 z gzymsem 4,0–4,45; witryna z drzwiami 1,0–4,0
do 3,33 w drewnianej ramie z naświetlem, drzwi do klatki 4,48–5,88 do 3,33 (dwuskrzydłowe z naświetlem);
I p. okna (osie 1,24 / 3,01 / 4,76, szer. 0,86, 5,07–6,73) w białych opaskach z gzymsikami 7,07; gzyms parapetowy II p.
8,0–8,33; II p. okna (osie 1,08 / 2,72 / 4,41, szer. 0,78, 8,47–9,73) z gzymsikami 10,1; fryz z ząbkami 10,73–11,0, gzyms
i ciemny okap 11,0–11,4 (wysięg 0,7); nadbudowa cofnięta o 1 m (do 14,0; widać ją z chodnika ponad okapem) z ciemnym podbitkiem; obróbki czołowe okapów ceglastobrązowe, ramy okien
ciemnobrązowe (barwa ram ze zdjęcia, okna jak w Mieście Mistrzów).
"""
import numpy as np
from shapely.geometry import box

from kit import UP
import brud as BR
import detal as D
import dluga74 as D74
import dluga76 as D76
import kamienica as K

OSM = "w1296717724"
G = "dluga64"
A, B = (57.99, -2.01), (64.18, -2.74)
HB = 13.5
P1 = (5.07, 6.73)
P2 = (8.47, 9.73)
OSIE1 = (1.24, 3.01, 4.76)
OSIE2 = (1.08, 2.72, 4.41)
H_OKAP = 11.4
MAT = {"tynk": "d64_tynk", "tynk_bok": "d64_tynk_bok", "detal": "d64_detal", "kamien": "d64_piaskowiec", "okap": "d64_okap",
       "drewno": "d64_drewno", "nadbudowa": "d64_nadbudowa", "rama": "d64_rama_okna", "dach": "lupek"}


def lico(S):
    return K.lico_z_punktow(S, G, D74.lico(S), A, B)


def mapa_brudu(L=6.233):
    Bm = BR.Brud(L, HB, ziarno=64)
    Bm.plamy(.2, 1.5)
    for u in OSIE1:
        Bm.zaciek(u - .5, u + .5, P1[0] - .1, dl=.6, sila=.45)
        for s in (-1, 1): Bm.zaciek(u + s * .65 - .06, u + s * .65 + .06, 7.07, dl=.8, sila=.4, okres=.05)
    for u in OSIE2: Bm.zaciek(u - .45, u + .45, P2[0] - .1, dl=.5, sila=.35)
    Bm.pas_pod(0, L, 8.0, .45, .3); Bm.pas_pod(0, L, 10.73, .6, .4); Bm.pas_pod(0, L, 4.45, .3, .2)
    return Bm


def zbuduj(S, P, inne=None, k_nr=0):
    F = lico(S); L = F.L; dt = MAT["detal"]; mapa = (0.0, L, HB)
    otw = []
    for osie, (v0, v1), sz, gz in ((OSIE1, P1, .86, 7.07), (OSIE2, P2, .78, 10.1)):
        for u in osie:
            q = box(u - sz / 2, v0, u + sz / 2, v1); otw.append(q)
            k_nr = D.okno(F, q, k_nr, MAT["rama"], MAT["tynk"], gl=.2, slemie=.3)
            F.relief(dt, q.buffer(.12, join_style=2).difference(q), .04)
            F.relief(dt, box(u - sz / 2 - .12, v1 + .12, u + sz / 2 + .12, gz), .025)       # fryzik nad opaską
            D.gzyms(F, dt, u - .62, u + .62, gz, D.skala(D.GZ_NADOKIENNY, .9, .9))
            if v0 < 6: D.gzyms(F, dt, u - .55, u + .55, v0 - .1, D.PARAPET)
    # parter z piaskowca: płyty z fugami (relief rzędów), witryna z drzwiami, drzwi do klatki
    wit = box(1.0, 0, 4.0, 2.95); dz = box(4.48, 0, 5.88, 2.95)
    nasw = [box(1.0, 2.95, 4.0, 3.33), box(4.48, 2.95, 5.88, 3.33)]
    for v0 in np.arange(0, 3.95, .5):
        F.relief(MAT["kamien"], box(0, v0 + .008, L, min(4.0, v0 + .5) - .008).difference(wit).difference(dz).difference(nasw[0]).difference(nasw[1]), .05)
    wr = D76.witryna(F, 1.0, 4.0, (2.0, 3.0), MAT["drewno"], drzwi=((2.0, 3.0),), mat_osc=MAT["kamien"])
    D76.wnetrze(F, 1.05, 3.95, wr, "A", glebokosc=4.5)
    F.osciez(MAT["kamien"], dz, .24); F.relief(MAT["drewno"], dz, .04, w0=-.22)
    for x0, x1 in ((4.58, 5.13), (5.23, 5.78)):
        for v0, v1 in ((.3, 1.25), (1.45, 2.75)): F.relief(MAT["drewno"], box(x0, v0, x1, v1), .02, w0=-.18)
    for q in nasw:
        F.relief(MAT["drewno"], q.difference(q.buffer(-.07, join_style=2)), .05, w0=-.1)
        D.szyba(F, q.buffer(-.07, join_style=2), .12, 0, "d76_szyba")
    otw += [wit, dz] + nasw
    D.gzyms(F, dt, 0, L, 4.0, D.skala(D.GZ_FRYZU, 1.9, 1.0))
    # ściana, gzyms parapetowy II p., fryz z ząbkami, gzyms, okap; nadbudowa
    K.sciana(F, MAT["tynk"], 4.0, H_OKAP + .2, otw, u0=0, u1=L, mapa=mapa)
    D.gzyms(F, dt, 0, L, 8.0, D.skala(D.GZ_FRYZU, 1.4, 1.0))
    F.relief(dt, box(0, 10.73, L, 11.0), .02)
    for u in np.arange(.1, L - .05, .22): F.relief(dt, box(u, 10.76, u + .1, 10.97), .07)
    D.gzyms(F, dt, 0, L, 11.0, D.skala(D.GZ_KORONUJACY, .6, .7))
    # okap: głęboki ciemny podbitek i ceglastobrązowa obróbka czołowa w dwóch pasach (zdjęcie: miedziany kolor rynny)
    S.box(G, MAT["okap"], F.P(-.05, 11.22, -.05), F.t, UP, F.n, L + .1, .14, .8)
    S.box(G, MAT["nadbudowa"], F.P(-.08, 11.2, .7), F.t, UP, F.n, L + .16, .2, .1)
    S.box(G, MAT["nadbudowa"], F.P(-.08, 11.4, .66), F.t, UP, F.n, L + .16, .12, .1)
    # nadbudowa cofnięta o 1 m (widoczna z chodnika nad okapem → wysoka, do 14,0): beżowa ściana, pod podbitkiem pas
    # jasnych płycin przedzielonych ciemnymi wnękami, ciemny podbitek i taka sama obróbka czołowa
    S.box(G, MAT["tynk_bok"], F.P(.12, 11.36, -1.0 - 4.0), F.t, UP, F.n, L - .24, 2.64, 4.0)
    for i in range(4):
        u = .45 + i * (L - .9) / 4
        S.box(G, MAT["detal"], F.P(u + .08, 13.3, -1.0), F.t, UP, F.n, (L - .9) / 4 - .16, .5, .03)
        S.box(G, MAT["okap"], F.P(u - .08, 13.3, -1.02), F.t, UP, F.n, .16, .5, .02)
    S.box(G, MAT["okap"], F.P(.02, 14.0, -1.0 - 4.0), F.t, UP, F.n, L - .04, .12, 4.55)
    S.box(G, MAT["nadbudowa"], F.P(0, 13.98, -.5), F.t, UP, F.n, L, .26, .1)
    import pierzeja_pn as PN
    front = ((float(F.P(L, 0, 0)[0]), float(F.P(L, 0, 0)[2])), (float(F.P(0, 0, 0)[0]), float(F.P(0, 0, 0)[2])))
    k_nr = PN.reszta_scian(S, G, P, [front], H_OKAP + .2, k_nr, [], inne, mat=MAT["tynk_bok"], okna=True, gz=11.0,
                           kordon=4.0, mat_gz=MAT["tynk_bok"])
    K.dach(S, G, P, F, inne, H_OKAP + .3, MAT["dach"], MAT["tynk_bok"], spadek=12.0, w_ciecia=(-13.0, -24.0))
    return k_nr
