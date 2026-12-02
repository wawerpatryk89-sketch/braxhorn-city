"""MIASTO R1 — Stary Rynek i ul. Mostowa w Bydgoszczy: blok z marketem (róg Rynku i Mostowej) oraz Mostowa po obu stronach
aż do Grodzkiej, 1:1 wg zdjęć właściciela.

1.12.2026, 22:00 właściciel (IMG_2798–2825, Street View 06.2025): „koło Mostowa ulica […] tam Biedronka jest, tam jest u
Ciebie pusto […] tutaj zacznie poprawiać i Mostową robić”; 22:05: „robisz tylko to, co Ci wysłałem zdjęcia”.
Pusto było, bo blok (OSM: relacja-multipoligon r9751656 z podwórzem) nie był budynkiem w danych (tylko w terenach).
Nazwy firm zmienione (zasada właściciela 17:19), poza Biedronką (22:27 właściciel: „Biedronka normalnie ma być ten
market”): MODA, BANK, SALON PIĘKNA, SALON GIER, KWIACIARNIA, GSM SERWIS,
PIJALNIA CZEKOLADY, DELIKATESY, SKLEP Z ZABAWKAMI, RESTAURACJA, LODY.
Ogródki kawiarni, ogród zimowy restauracji i parasole — na końcu (21:17).

Blok przy Rynku (od Mostowej na wschód, IMG_2798, 2799, 2801, 2803, 2805–2808, 2811–2815):
  biały budynek z marketem (13 m od Rynku, 14,5 m od Mostowej): parter w beżowym kamieniu z witrynami i ciemnym pasem
  szyldów, dwa piętra w tynku (5 osi od Rynku, 4 od Mostowej), cofnięte piętro w zielonej miedzi z małymi oknami;
  szklany łącznik (5,5 m, ściana kurtynowa, szyld BANK u góry); beżowy budynek narożny przy Jatkach (4 osie, 3 piętra
  w kamieniu, SALON PIĘKNA); od Mostowej: cofnięty szklany pas (SALON GIER), dwa przęsła banku (parter + I p. w szkle),
  miedziane piętro i szklana nadbudowa, wąska wysoka KWIACIARNIA w kamieniu z trzema pionowymi pasami okien.
Mostowa zachód (IMG_2816–2822): nr 3 szarozielona z dwoma secesyjnymi szczytami (GSM SERWIS, PIJALNIA CZEKOLADY), nr 5
  ochrowa z naczółkami i gzymsem na kroksztynach (DELIKATESY), nr 7 różowa narożna z Grodzką (SKLEP Z ZABAWKAMI).
Mostowa wschód (IMG_2812, 2818, 2823–2825): wąska kremowa z balkonem, biała (LODY), czerwono-kremowa z balkonami,
  kremowa RESTAURACJA na rogu ze schodami; przed nią zegar uliczny na granitowym postumencie.
Przed blokiem na Rynku: ławki, donice z cortenu z zielenią, drzewo w żeliwnej kracie (IMG_2798, 2799, 2803, 2805).
"""
import math
import random

import numpy as np
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

from kit import UP, nrm
from pierzeja_wsch import Lico, _czesci, plaski_wielokat
from pierzeja_pld import okna, boniowanie
import pierzeja_pn as PN
import szyldy3d as SZ
from pierzeja_pn import lico, okno, obram, gzyms_glowny, balkon, lizeny, luk, pas, reszta_scian, dach

OSM = {"m3": "w139612978", "m5": "w139613011", "m7": "w139613000", "wsch": "w192146994", "jatki6": "w319178529"}
WSZYSTKIE = tuple(OSM.values())
M2_REL = "9751656"                                   # blok z marketem: relacja-multipoligon (outer w389981963, inner w701577721)
H_M2 = 14.6
DRZEWO_OSM = (-148.96, -241.95)
H_WIEZY = 19.6                                       # wąska wieża z kwiaciarnią na północnym rogu bloku (IMG_2815, 2824)
RZEDY_WIEZY = ((4.7, 7.3), (7.75, 10.35), (10.8, 13.4), (13.85, 16.2), (16.65, 18.8))
# lica bloku (punkty z obrysu relacji): nazwa, a, b
LICA_M2 = [("bied_front", (-147.7, -232.5), (-135.0, -235.3)), ("lacznik", (-134.9, -234.9), (-129.5, -236.1)),
           ("bez_front", (-129.5, -236.5), (-121.5, -238.3)), ("bez_rog", (-121.5, -238.3), (-120.4, -234.4)),
           ("bez_pld", (-120.4, -234.4), (-115.2, -235.9)), ("jatki", (-115.2, -235.9), (-106.4, -205.8)),
           ("bied_most", (-143.7, -218.6), (-147.7, -232.5)), ("gier", (-140.9, -214.8), (-142.0, -219.0)),
           ("ing", (-137.5, -197.0), (-142.5, -214.4)), ("wieza_pn", (-131.0, -198.9), (-137.5, -197.0))]
LICA_ST = [("m3", (-148.6, -201.6), (-143.9, -187.4)), ("m5", (-143.9, -187.4), (-139.8, -175.1)),
           ("m7", (-139.8, -175.1), (-135.2, -163.0)), ("m7_grodzka", (-136.2, -161.2), (-158.3, -155.2)),
           ("wsch_a", (-130.5, -198.8), (-128.8, -193.1)), ("wsch_b", (-128.8, -193.1), (-115.6, -170.3)),
           ("jatki6_zach", (-100.0, -213.4), (-104.23, -227.07)), ("jatki6_pld", (-97.4, -237.51), (-88.7, -239.7)),
           ("m7_rog", (-135.2, -163.0), (-136.2, -161.2)),
           ("wsch_grodzka", (-99.33, -177.19), (-112.88, -170.40)), ("wsch_gr_rog", (-112.88, -170.40), (-115.57, -170.32))]
H_ST = {"m3": 11.0, "m5": 12.6, "m7": 15.8, "jatki6": 13.6}
# Jatki 6 (nowoczesny, IMG_2798–2800): na zaokrąglonym narożniku wieża z ażurowej cegły do 16,2 m
JATKI6_DROGA = [(-104.23, -227.07), (-106.0, -232.8), (-105.8, -234.1), (-104.9, -235.3), (-103.2, -236.1), (-97.4, -237.51)]   # lico wieży (6 m od Jatek, łuk, 6 m od Kręta)
# wieża = obrys ∩ wielokąt cięcia: od punktu na licu od Jatek (A) przez wnętrze do punktu na licu od Kręta (B), dalej
# na zewnątrz obrysu — bez szczelin wzdłuż lic (dokładne punkty na krawędziach OSM)
JATKI6_WIEZA = Polygon([(-104.23, -227.07), (-98.5, -228.9), (-95.95, -231.7), (-97.4, -237.51), (-96.5, -243.0), (-112.0, -243.0), (-112.0, -225.2)])
H_WIEZA_J6 = 16.2
WSCH_GLEB = 14.0                                     # głębokość kamienic wschodniej strony Mostowej od lica (reszta kwartału: generator)
WSCH_ODC = (("rest", -60.0, 10.0, 14.0, "mo_rest"), ("czerw", 10.0, 17.5, 15.0, "mo_krem"), ("lody", 17.5, 26.35, 12.5, "mo_lody"),
            ("krem", 26.35, 99.0, 13.0, "mo_krem_bal"))           # wschodnia pierzeja: części wzdłuż lica B (u od rogu z Grodzką)


def m2_obrys(tereny):
    zew = [Polygon(t["linia"]).buffer(0) for t in tereny if t.get("rel") == M2_REL and t.get("rola") == "outer" and len(t["linia"]) > 3]
    wew = [Polygon(t["linia"]).buffer(0) for t in tereny if t.get("rel") == M2_REL and t.get("rola") == "inner" and len(t["linia"]) > 3]
    if not zew: return None
    P = unary_union(zew)
    if wew: P = P.difference(unary_union(wew))
    cz = _czesci(P)
    return max(cz, key=lambda q: q.area) if cz else None


# ---------------------------------------------------------------- pomocnicze
def sciana_kurtynowa(F, k_nr, q, piony, poziomy, rama="mo_rama_grafit"):
    F.okno(q, k_nr, gl=.12, mat_ramy=rama, slupki=piony, rygle=poziomy, w_ramy=.09)
    return k_nr + 1


def witryna(F, k_nr, q, szyld=None, pas_v=(2.6, 3.4), krok=1.4, rama="mo_rama_grafit", fascia="mo_fascia"):
    """Witryna z ciemną ramą i ciemny pas szyldu nad nią (sklepy w bloku)."""
    u0, v0, u1, v1 = q.bounds
    n = max(1, int((u1 - u0) / krok)); sl = [u0 + (u1 - u0) * i / n for i in range(1, n)]
    F.okno(q, k_nr, gl=.25, mat_ramy=rama, slupki=sl, rygle=[v1 - .45], w_ramy=.08)
    if szyld: SZ.szyld(F, szyld, u0 - .1, u1 + .1, pas_v[0], pas_v[1], d_tla=.12)
    else: F.relief(fascia, box(u0 - .1, pas_v[0], u1 + .1, pas_v[1]), .12)
    return k_nr + 1


def attyka(F, u0, u1, v0, v1, cof=.4, mat="mo_miedz", okna_u=(), okna_v=(12.4, 13.6), ok_w=.8, k_nr=0, wypelnij=True):
    """Cofnięte piętro w zielonej miedzi (blacha na rąbek) z małymi oknami i żebrami, listwa na górze; półka nad gzymsem."""
    S, g = F.S, F.g
    A = Lico(S, g, F.o - F.n * cof + F.t * u0, F.t, F.n, u1 - u0)
    otw = [box(u - u0 - ok_w / 2, okna_v[0], u - u0 + ok_w / 2, okna_v[1]) for u in okna_u]
    A.sciana(mat, v0, v1, otw)
    for q in otw: A.okno(q, k_nr, gl=.12, mat_ramy="mo_rama_grafit", slupki=[], rygle=[]); k_nr += 1
    for u in np.arange(.6, u1 - u0 - .3, 1.2): A.relief(mat, box(u - .04, v0, u + .04, v1 - .3), .05)
    A.gzyms(mat, 0, u1 - u0, v1 - .3, [(.3, .25)])
    if wypelnij: S.box(g, "mo_tynk_b", F.P(u0, v0 - .35, -cof), F.t, UP, F.n, u1 - u0, .35, cof)
    return k_nr


def nadbudowa(F, u0, u1, gl, v0, v1, mat="mo_kamien", dach_mat="papa"):
    """Bryła za licem (od u0 do u1, w głąb gl) ponad dachem bloku: boki, tył, dach (lico robi fasada)."""
    S, g = F.S, F.g
    o = F.P(u0, v0, -gl)
    S.box(g, mat, o, F.t, UP, F.n, u1 - u0, v1 - v0, gl - .02, bez=("+z", "-y"))
    a, b = F.P(u0, v1, 0), F.P(u1, v1, 0)
    plaski_wielokat(S, g, dach_mat, [a, b, b - F.n * gl, a - F.n * gl], UP)


# ---------------------------------------------------------------- blok z marketem
def bied_front(F, k_nr):
    """Biały budynek od Rynku (13 m, IMG_2798): parter w kamieniu z dwiema witrynami (Biedronka, MODA), 5 osi, miedziane piętro."""
    L = F.L; us = [1.87, 4.43, 6.89, 9.35, 11.71]
    sk = [box(.55, .25, 6.0, 2.6), box(6.95, .25, 12.45, 2.6)]
    o1 = [box(u - .55, 4.9, u + .55, 6.9) for u in us]; o2 = [box(u - .55, 8.0, u + .55, 10.0) for u in us]
    F.sciana("mo_kamien", 0, 4.4, sk); F.sciana("mo_tynk_b", 4.4, 11.8, o1 + o2)
    k_nr = witryna(F, k_nr, sk[0], "mo_szyld_market"); k_nr = witryna(F, k_nr, sk[1], "mo_szyld_moda")
    F.gzyms("mo_kamien", 0, L, 3.85, [(.12, .08), (.3, .2), (.12, .12)])
    for q in o1 + o2:
        F.okno(q, k_nr, gl=.18, mat_ramy="mo_rama_grafit", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .55]); k_nr += 1
        F.S.box(F.g, "mo_kamien", F.P(q.bounds[0] - .08, q.bounds[1] - .08, 0), F.t, UP, F.n, q.bounds[2] - q.bounds[0] + .16, .08, .08, bez=("-z",))
    lizeny(F, [(us[i] + us[i + 1]) / 2 for i in range(4)] + [.22, L - .22], 4.6, 10.9, w=.22, mat="mo_tynk_b", d=.04)
    for u in us: F.relief("mo_tynk_b", box(u - .75, 7.2, u + .75, 7.7), .02)
    gzyms_glowny(F, 10.9, "mo_tynk_b", zabki=False)
    return attyka(F, 0, L, 11.8, H_M2, okna_u=[.9 + i * (L - 1.8) / 6 for i in range(7)], k_nr=k_nr)


def bied_most(F, k_nr):
    """Ten sam budynek od Mostowej (14,5 m, IMG_2805, 2806): róg z Rynkiem przy u = L, 4 osie, witryna marketu."""
    L = F.L; us = [L - 2.2, L - 5.4, L - 8.6, L - 11.8]
    sk = [box(L - 9.2, .25, L - .75, 2.6), box(.6, .25, 4.0, 2.6)]
    o1 = [box(u - .6, 4.9, u + .6, 6.9) for u in us]; o2 = [box(u - .6, 8.0, u + .6, 10.0) for u in us]
    F.sciana("mo_kamien", 0, 4.4, sk); F.sciana("mo_tynk_b", 4.4, 11.8, o1 + o2)
    k_nr = witryna(F, k_nr, sk[0], "mo_szyld_market"); k_nr = witryna(F, k_nr, sk[1])
    F.gzyms("mo_kamien", 0, L, 3.85, [(.12, .08), (.3, .2), (.12, .12)])
    for q in o1 + o2:
        F.okno(q, k_nr, gl=.18, mat_ramy="mo_rama_grafit", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .55]); k_nr += 1
    lizeny(F, [(us[i] + us[i + 1]) / 2 for i in range(3)] + [L - .22], 4.6, 10.9, w=.22, mat="mo_tynk_b", d=.04)
    gzyms_glowny(F, 10.9, "mo_tynk_b", zabki=False)
    return attyka(F, 0, L, 11.8, H_M2, okna_u=[1.0 + i * (L - 2.0) / 7 for i in range(8)], k_nr=k_nr)


def lacznik(F, k_nr):
    """Szklany łącznik od Rynku (5,5 m): ściana kurtynowa do 15,6 m, szyld banku u góry, wejście w parterze."""
    L = F.L; q = box(.15, .3, L - .15, 15.4)
    F.sciana("mo_kamien", 0, 15.6, [q])
    k_nr = sciana_kurtynowa(F, k_nr, q, [L / 3, 2 * L / 3], [2.6, 4.4, 7.5, 10.6, 13.0])
    SZ.szyld(F, "mo_szyld_bank", .5, L - .5, 13.4, 14.6, w0=.12)
    nadbudowa(F, 0, L, 6.0, H_M2, 15.6)
    return k_nr


def kamien_okna(F, k_nr, us, rzedy=((4.9, 6.7), (8.1, 9.9), (11.3, 13.1)), w=1.1, otw_dod=(), H=H_M2, mat="mo_kamien"):
    """Elewacja z płyt piaskowca (beżowy budynek, boki bloku, podwórze): okna w głębokich ościeżach z kamiennym
    obramieniem, parapetem i nadprożem, pilastry między osiami, gzymsy międzypiętrowe, cokół z granitu, gzyms koronujący."""
    o = [box(u - w / 2, a, u + w / 2, b) for u in us for a, b in rzedy]
    F.sciana(mat, 0, H, list(o) + list(otw_dod))
    nie_otw = unary_union(list(otw_dod)).buffer(.12) if otw_dod else Polygon()
    F.relief("pl_granit_jasny", box(0, 0, F.L, .55).difference(nie_otw), .04)                 # cokół
    for q in o:
        F.okno(q, k_nr, gl=.28, mat_ramy="mo_rama_grafit", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .55]); k_nr += 1
        u0_, v0_, u1_, v1_ = q.bounds
        F.relief(mat, q.buffer(.13, join_style=2).difference(q), .05)                       # obramienie
        F.S.box(F.g, mat, F.P(u0_ - .2, v0_ - .09, 0), F.t, UP, F.n, u1_ - u0_ + .4, .09, .12, bez=("-z",))   # parapet
        F.gzyms(mat, u0_ - .2, u1_ + .2, v1_ + .13, [(.06, .07), (.06, .1)])               # nadproże
    if len(us) > 1:                                                                          # pilastry między osiami
        for i in range(len(us) - 1):
            m = (us[i] + us[i + 1]) / 2
            if (us[i + 1] - us[i]) > w + .7: F.relief(mat, box(m - .16, rzedy[0][0] - .5, m + .16, H - .5).difference(nie_otw), .035)
    for a, b in rzedy[1:]: F.gzyms(mat, 0, F.L, a - .55, [(.06, .04), (.1, .08)])
    F.gzyms(mat, 0, F.L, H - .45, [(.12, .1), (.2, .25), (.13, .3)])
    return k_nr


def bez_front(F, k_nr):
    """Beżowy budynek narożny od Rynku (8,2 m, IMG_2798, 2801): 4 osie w 3 piętrach, witryna i pas szyldu."""
    sk = box(.45, .25, F.L - .25, 3.0)
    k_nr = kamien_okna(F, k_nr, [1.2, 3.1, 5.1, 7.0], otw_dod=[sk])
    k_nr = witryna(F, k_nr, sk, "mo_szyld_piekno", pas_v=(3.0, 3.9))
    F.gzyms("mo_kamien", 0, F.L, 4.15, [(.1, .08), (.2, .16)])
    return k_nr


def bez_boki(F, k_nr, szyld=None):
    n = max(1, int(F.L / 2.2)); us = [F.L * (i + .5) / n for i in range(n)]
    sk = box(.3, .25, F.L - .3, 3.0) if F.L > 2.5 else None
    k_nr = kamien_okna(F, k_nr, us, otw_dod=[sk] if sk else [])
    if sk: k_nr = witryna(F, k_nr, sk, szyld, pas_v=(3.0, 3.9))
    F.gzyms("mo_kamien", 0, F.L, 4.15, [(.1, .08), (.2, .16)])
    return k_nr


def jatki(F, k_nr):
    """Bok od Jatek (31 m): ten sam kamień, okna co 2,6 m, witryny w parterze (zdjęcie tylko z daleka — IMG_2800)."""
    n = int(F.L / 2.6); us = [F.L * (i + .5) / n for i in range(n)]
    sk = [box(a, .25, b, 3.0) for a, b in ((.6, 8.0), (9.2, 17.0), (18.2, 26.0), (27.0, F.L - .6))]
    k_nr = kamien_okna(F, k_nr, us, otw_dod=sk)
    for q in sk: k_nr = witryna(F, k_nr, q, pas_v=(3.0, 3.9))
    F.gzyms("mo_kamien", 0, F.L, 4.15, [(.1, .08), (.2, .16)])
    return k_nr


def gier(F, k_nr):
    """Cofnięty szklany pas od Mostowej (4,3 m, IMG_2807, 2808): ściana kurtynowa do 16 m, SALON GIER w parterze."""
    L = F.L; q = box(.15, .3, L - .15, 15.8)
    F.sciana("mo_kamien", 0, 16.0, [q])
    k_nr = sciana_kurtynowa(F, k_nr, q, [L / 3, 2 * L / 3], [2.0, 3.5, 4.6, 7.6, 10.6, 13.6])
    SZ.szyld(F, "mo_szyld_gier", .15, L - .15, 3.5, 4.6, d_tla=.1)
    nadbudowa(F, 0, L, 5.0, H_M2, 16.0)
    return k_nr


def ing(F, k_nr):
    """Od Mostowej (18,1 m, u od północy, IMG_2811–2815): wąska KWIACIARNIA (u 0–5,2) w kamieniu z trzema pionowymi
    pasami okien do 16,8 m; dwa przęsła BANKU (parter i I p. w szkle, ciemne pasy), kamień do 10,6 m, miedziane piętro,
    cofnięta szklana nadbudowa."""
    L = F.L; S, g = F.S, F.g
    # kwiaciarnia
    pasy = [1.05 + i * 1.55 for i in range(3)]
    ok = [box(u - .55, a, u + .55, b) for u in pasy for a, b in RZEDY_WIEZY]
    sk = box(.4, .25, 4.8, 3.2)
    F.sciana("mo_kamien", 0, H_WIEZY, ok + [sk], u1=5.2)
    for q in ok: F.okno(q, k_nr, gl=.15, mat_ramy="mo_rama_grafit", slupki=[], rygle=[q.bounds[1] + .5]); k_nr += 1
    for u in pasy:
        for (a, b), (a2, _) in zip(RZEDY_WIEZY, RZEDY_WIEZY[1:]): F.relief("mo_fascia", box(u - .55, b, u + .55, a2), .02)
    k_nr = witryna(F, k_nr, sk, "mo_szyld_kwiaty", pas_v=(3.2, 4.4))
    Fk = Lico(S, g, F.o, F.t, F.n, 5.2); Fk.gzyms("mo_kamien", 0, 5.2, H_WIEZY - .4, [(.15, .1), (.25, .2)])
    nadbudowa(F, 0, 5.2, 6.9, H_M2, H_WIEZY)
    # bank: dwa przęsła
    przesla = [(6.4, 10.4), (11.8, 15.8)]
    otw = []
    for b0, b1 in przesla: otw += [box(b0, .25, b1, 3.3), box(b0, 4.5, b1, 7.9)]
    F.sciana("mo_kamien", 0, 10.6, otw, u0=5.2, u1=L)
    for b0, b1 in przesla:
        k_nr = witryna(F, k_nr, box(b0, .25, b1, 3.3), "mo_szyld_bank", pas_v=(3.3, 4.3))
        k_nr = sciana_kurtynowa(F, k_nr, box(b0, 4.5, b1, 7.9), [b0 + (b1 - b0) / 3, b0 + 2 * (b1 - b0) / 3], [])
        F.relief("mo_fascia", box(b0, 7.9, b1, 8.5), .06)
    Fb = Lico(S, g, F.o + F.t * 5.2, F.t, F.n, L - 5.2); Fb.gzyms("mo_kamien", 0, L - 5.2, 10.2, [(.12, .1), (.2, .2)])
    k_nr = attyka(F, 5.2, L, 10.6, H_M2, cof=.3, okna_u=[6.4 + i * 2.2 for i in range(6)], okna_v=(11.4, 13.4), ok_w=1.3, k_nr=k_nr, wypelnij=False)
    S.box(g, "mo_kamien", F.P(5.2, 10.25, -.3), F.t, UP, F.n, L - 5.2, .35, .3)
    P_ = Lico(S, g, F.o - F.n * 1.5 + F.t * 5.4, F.t, F.n, L - 5.6)
    k_nr = sciana_kurtynowa(P_, k_nr, box(0, H_M2, L - 5.6, 16.2), [i * 2.2 for i in range(1, int((L - 5.6) / 2.2) + 1)], [])
    nadbudowa(Lico(S, g, F.o - F.n * 1.5, F.t, F.n, L), 5.4, L - .2, 6.0, H_M2, 16.2, mat="mo_rama_grafit")
    return k_nr


def wieza_pn(F, k_nr):
    """Ta sama wąska wieża od północy (6,8 m, IMG_2824 — zamyka widok Mostowej od Grodzkiej): trzy pionowe pasy okien,
    witryna w parterze, szyld BIURA na górze."""
    L = F.L; pasy = [L / 2 - 1.75, L / 2, L / 2 + 1.75]
    ok = [box(u - .6, a, u + .6, b) for u in pasy for a, b in RZEDY_WIEZY]
    sk = box(.5, .25, L - .5, 3.2)
    F.sciana("mo_kamien", 0, H_WIEZY, ok + [sk])
    for q in ok: F.okno(q, k_nr, gl=.15, mat_ramy="mo_rama_grafit", slupki=[], rygle=[q.bounds[1] + .5]); k_nr += 1
    for u in pasy:
        for (a, b), (a2, _) in zip(RZEDY_WIEZY, RZEDY_WIEZY[1:]): F.relief("mo_fascia", box(u - .6, b, u + .6, a2), .02)
    k_nr = witryna(F, k_nr, sk, "mo_szyld_kwiaty", pas_v=(3.2, 4.4))
    F.gzyms("mo_kamien", 0, L, H_WIEZY - .4, [(.15, .1), (.25, .2)])
    SZ.szyld(F, "mo_szyld_biura", 1.0, L - 1.0, H_WIEZY - 1.6, H_WIEZY - .7)
    return k_nr


FASADY_M2 = {"wieza_pn": wieza_pn, "bied_front": bied_front, "bied_most": bied_most, "lacznik": lacznik, "bez_front": bez_front, "jatki": jatki,
             "gier": gier, "ing": ing}


# ---------------------------------------------------------------- Mostowa zachód
def m3(F, k_nr):
    """Mostowa 3 (15 m, IMG_2816, 2817): szarozielona, 6 osi; parter: GSM SERWIS, drzwi, PIJALNIA CZEKOLADY na granitowym
    cokole; I i II p. okna w jasnych secesyjnych obramieniach; dwa szczyty z wolutami i parami okien łukowych."""
    L = F.L; S, g = F.S, F.g; Hh = H_ST["m3"]
    us = [1.3, 3.55, 6.0, 8.5, 10.9, 13.5]
    sk1, dz, sk2 = box(.7, .55, 4.4, 3.3), box(5.6, .35, 6.6, 3.1), box(7.3, .55, 14.3, 3.3)
    o1 = [box(u - .55, 5.0, u + .55, 6.9) for u in us]; o2 = [box(u - .55, 8.1, u + .55, 9.8) for u in us]
    otw = [sk1, dz, sk2] + o1 + o2
    F.sciana("pl_granit", 0, .55, otw); F.sciana("mo_zielona", .55, Hh, otw)
    F.okno(sk1, k_nr, gl=.25, mat_ramy="pz_rama", slupki=[1.95, 3.15], rygle=[2.6]); k_nr += 1
    F.okno(sk2, k_nr, gl=.25, mat_ramy="pz_rama", slupki=[9.6, 11.9], rygle=[2.6]); k_nr += 1
    F.drzwi(dz, "pz_rama", gl=.3, k_nr=k_nr); k_nr += 1
    for q in (sk1, dz, sk2): obram(F, q, "mo_zielona_orn", .14, .05)
    SZ.szyld(F, "mo_szyld_gsm", .8, 4.3, 3.55, 4.15); SZ.szyld(F, "mo_szyld_pijalnia", 7.5, 14.1, 3.42, 4.22)
    F.gzyms("mo_zielona_orn", 0, L, 4.35, [(.1, .06), (.14, .14)])
    for q in o1 + o2:
        u0, v0, u1, v1 = q.bounds
        F.okno(q, k_nr, gl=.18, slupki=[(u0 + u1) / 2], rygle=[v1 - .5]); k_nr += 1
        F.relief("mo_zielona_orn", q.buffer(.16, join_style=2).difference(q).difference(box(-1, -1, L + 1, v0)), .05)
        F.S.box(g, "mo_zielona_orn", F.P(u0 - .25, v0 - .12, 0), F.t, UP, F.n, u1 - u0 + .5, .12, .14, bez=("-z",))
        c = (u0 + u1) / 2
        F.relief("mo_zielona_orn", Polygon([(c - .75, v1 + .2), (c - .4, v1 + .45), (c, v1 + .6), (c + .4, v1 + .45), (c + .75, v1 + .2), (c + .75, v1 + .3),
                                             (c, v1 + .72), (c - .75, v1 + .3)]).buffer(0), .06)
    F.gzyms("mo_zielona_orn", 0, L, 7.45, [(.06, .05)])
    F.gzyms("mo_zielona_orn", 0, L, Hh - .35, [(.1, .08), (.15, .18), (.1, .25)])
    for c in ((us[0] + us[1]) / 2, (us[3] + us[4]) / 2):              # szczyty z wolutami
        W = 4.6; b0 = Hh
        sz = Polygon([(c - W / 2, b0), (c - W / 2, b0 + 1.0), (c - W / 2 + .35, b0 + 1.35), (c - W / 2 + .45, b0 + 1.9), (c - 1.4, b0 + 2.3),
                      (c - 1.3, b0 + 3.2), (c - .95, b0 + 3.5), (c - .7, b0 + 4.3), (c - .3, b0 + 4.7), (c, b0 + 5.1), (c + .3, b0 + 4.7), (c + .7, b0 + 4.3),
                      (c + .95, b0 + 3.5), (c + 1.3, b0 + 3.2), (c + 1.4, b0 + 2.3), (c + W / 2 - .45, b0 + 1.9), (c + W / 2 - .35, b0 + 1.35), (c + W / 2, b0 + 1.0), (c + W / 2, b0)]).buffer(0)
        ok = [luk(c - .38, b0 + 1.7, .26, b0 + 2.7), luk(c + .38, b0 + 1.7, .26, b0 + 2.7)]
        F.tri("mo_zielona", sz.difference(unary_union(ok)))
        Lico(S, g, F.o - F.n * .4, F.t, F.n, L).tri("mo_zielona", sz, kier=-1)
        for q in ok: F.okno(q, k_nr, gl=.2, slupki=[], rygle=[b0 + 2.7]); k_nr += 1
        F.relief("mo_zielona_orn", sz.difference(sz.buffer(-.16)), .08)
        F.relief("mo_zielona_orn", box(c - .85, b0 + 1.55, c + .85, b0 + 1.68), .06)
        F.relief("mo_zielona_orn", Point(c, b0 + 3.45).buffer(.22, 10), .06)
        S.box(g, "mo_zielona", F.P(c - W / 2, b0, -.4), F.t, UP, F.n, .05, 1.0, .4)
        S.box(g, "mo_zielona", F.P(c + W / 2 - .05, b0, -.4), F.t, UP, F.n, .05, 1.0, .4)
    return k_nr


def m5(F, k_nr):
    """Mostowa 5 (13 m, IMG_2818, 2820): ochrowa, 5 osi, okna I i II p. z naczółkami trójkątnymi w ciemniejszej ochrze,
    gzyms koronujący na kroksztynach; parter w jasnym tynku (DELIKATESY, drzwi w drewnianym portalu)."""
    L = F.L; Hh = H_ST["m5"]; us = [1.3 + i * 2.6 for i in range(5)]
    sk, dz = box(.6, .4, 4.4, 3.4), box(5.3, .3, 6.5, 3.3)
    sk2 = box(7.4, .4, 12.4, 3.4)
    o1 = [box(u - .55, 5.1, u + .55, 7.1) for u in us]; o2 = [box(u - .55, 8.3, u + .55, 10.1) for u in us]
    otw = [sk, dz, sk2] + o1 + o2
    F.sciana("cokol4", 0, .4, otw); F.sciana("mo_bialy_parter", .4, 4.6, otw); F.sciana("mo_ochra", 4.6, Hh, otw)
    F.okno(sk, k_nr, gl=.25, mat_ramy="pz_rama", slupki=[2.5], rygle=[2.7]); k_nr += 1
    F.okno(sk2, k_nr, gl=.25, mat_ramy="mo_rama_grafit", slupki=[9.0, 10.7], rygle=[2.7]); k_nr += 1
    F.drzwi(dz, "pz_rama", gl=.3, szklo=box(5.5, 1.6, 6.3, 3.0), k_nr=k_nr); k_nr += 1
    F.relief("pz_rama", dz.buffer(.18, join_style=2).difference(dz).difference(box(-1, -1, L + 1, .3)), .06)
    SZ.szyld(F, "mo_szyld_delik", 5.0, 7.0, 3.5, 4.2, d_tla=.1)
    F.gzyms("mo_ochra_orn", 0, L, 4.55, [(.1, .06), (.16, .16)])
    k_nr = okna(F, dict(us=us, v0=5.1, v1=7.1, w=1.1, rama="pz_rama", opaska="mo_ochra_orn", parapet="mo_ochra_orn", nad="trojkat", nad_mat="mo_ochra_orn"), k_nr)
    k_nr = okna(F, dict(us=us, v0=8.3, v1=10.1, w=1.1, rama="pz_rama", opaska="mo_ochra_orn", parapet="mo_ochra_orn", nad="trojkat", nad_mat="mo_ochra_orn"), k_nr)
    F.gzyms("mo_ochra_orn", 0, L, 7.75, [(.06, .05), (.1, .1)])                          # gzyms międzypiętrowy
    F.gzyms("mo_ochra_orn", 0, L, Hh - 1.55, [(.08, .05)])
    for u in np.arange(.4, L - .2, .65): F.S.box(F.g, "mo_ochra_orn", F.P(u, Hh - 1.4, 0), F.t, UP, F.n, .16, .5, .34)   # kroksztyny
    F.gzyms("mo_ochra_orn", 0, L, Hh - .9, [(.12, .4), (.2, .5), (.08, .52)])
    return k_nr


def kamienica(F, k_nr, us, rzedy, mat, orn, Hh, parter="cokol4", nad=None, szyld=None, sklepy=(), drzwi=(), balkony=()):
    """Ogólna kamienica Mostowej: parter z witrynami i drzwiami, piętra w osiach, gzymsy."""
    L = F.L
    o = [box(u - .55, a, u + .55, b) for u in us for a, b in rzedy]
    otw = list(sklepy) + list(drzwi) + o
    F.sciana(parter, 0, .45, otw); F.sciana(mat, .45, Hh, otw)
    for q in sklepy: F.okno(q, k_nr, gl=.25, mat_ramy="pz_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .6]); k_nr += 1; obram(F, q, orn, .14, .05)
    for q in drzwi: F.drzwi(q, "pz_rama", gl=.3, k_nr=k_nr); k_nr += 1; obram(F, q, orn, .14, .05)
    for i, (a, b) in enumerate(rzedy):
        k_nr = okna(F, dict(us=us, v0=a, v1=b, w=1.1, rama="pz_rama", opaska=orn, parapet=orn, nad=(nad[i] if nad else None), nad_mat=orn), k_nr)
    F.gzyms(orn, 0, L, rzedy[0][0] - .55, [(.1, .06), (.14, .14)])
    for a, _ in rzedy[1:]: F.gzyms(orn, 0, L, a - .3, [(.06, .05), (.1, .1)])           # gzymsy międzypiętrowe pod oknami
    boniowanie(F, mat, .5, rzedy[0][0] - .6, list(sklepy) + list(drzwi), krok=.42, d=.03)    # parter boniowany
    lizeny(F, [.22, L - .22], rzedy[0][0] - .5, Hh - 1.05, w=.44, mat=orn, d=.05)            # lizeny narożne
    for u in us:                                                                                # płyciny pod oknami I p. i fryz
        F.relief(orn, box(u - .6, rzedy[0][0] - .45, u + .6, rzedy[0][0] - .12).difference(box(u - .5, rzedy[0][0] - .38, u + .5, rzedy[0][0] - .19)), .03)
        F.relief(orn, box(u - .7, Hh - 1.45, u + .7, Hh - 1.1).difference(box(u - .6, Hh - 1.38, u + .6, Hh - 1.17)), .03)
    if szyld:
        if szyld[0] == "mo_szyld_zabawki":                              # dwa kolory jak na IMG_2822
            m_ = szyld[1] + (szyld[2] - szyld[1]) * .36
            SZ.szyld(F, "mo_szyld_zabawki", szyld[1], m_ - .1, rzedy[0][0] - 1.35, rzedy[0][0] - .65)
            SZ.szyld(F, "mo_szyld_zabawki2", m_ + .1, szyld[2], rzedy[0][0] - 1.35, rzedy[0][0] - .65)
        else: SZ.szyld(F, szyld[0], szyld[1], szyld[2], rzedy[0][0] - 1.25, rzedy[0][0] - .7)
    for u, v in balkony: balkon(F, u - 1.1, u + 1.1, v, d=.9)
    gzyms_glowny(F, Hh - 1.0, orn, zabki=False)
    return k_nr


def witryna_slodycze(F, q, w=-.45):
    """Kolorowa wystawa sklepu ze słodyczami za szybą (IMG_2863–2865): słoje, lizaki, żółta maskotka."""
    a, b, c, d = q.bounds
    F.napis("mo_witryna_slodycze", a + .05, c - .05, b + .05, d - .05, w=w)


def m7(F, k_nr):
    """Mostowa 7 (12,9 m od Mostowej, IMG_2821, 2864): różowa, 4 osie, 3 piętra w jasnych obramieniach; przy rogu
    z Grodzką sklep ze słodyczami (kolorowa wystawa, szyld z kolorowymi kropkami)."""
    sk = [box(.6, .45, 3.2, 3.5), box(9.8, .45, 12.4, 3.5)]
    k_nr = kamienica(F, k_nr, [1.6, 4.8, 8.1, 11.3], ((5.0, 7.0), (8.2, 10.0), (11.3, 13.0)), "mo_roz", "mo_roz_orn", H_ST["m7"],
                     nad=("gzyms", "gzyms", None), sklepy=sk, drzwi=[box(5.9, .3, 7.1, 3.2)])
    witryna_slodycze(F, sk[1])
    szyld_slodycze(F, 9.6, F.L - .2, 3.72, 4.3)
    return k_nr


def szyld_slodycze(F, u0, u1, v0, v1):
    """Szyld sklepu ze słodyczami: morskie litery 3D „SŁODKA FABRYKA” i nad nimi kolorowe kropki (cukierki)."""
    SZ.szyld(F, "mo_szyld_slodycze", u0, u1, v0, v1)
    kol = ["mo_lody_tr", "mo_lody_ma", "mo_lody_pi", "mo_lody_ja", "mo_lody_cy", "mo_lody_ml"]
    n = max(3, int((u1 - u0) / .5)); c = (u0 + u1) / 2
    for k in range(n):
        u = c + (k - (n - 1) / 2) * .24
        if u0 < u < u1: F.relief(kol[k % len(kol)], Point(u, v1 + .12).buffer(.08, 4), .04)


def m7_rog(F, k_nr):
    """Ścięty narożnik Mostowej 7 i Grodzkiej (2 m, IMG_2863, 2865): w parterze wejście do sklepu ze słodyczami pod
    szyldem, na I i II p. drzwi balkonowe z kutymi balkonami (na I p. baner na balustradzie), III p. okno."""
    L = F.L; c = L / 2; S, g = F.S, F.g
    dz = box(.25, 0, L - .25, 3.3)
    o = [box(c - .5, 5.0, c + .5, 7.4), box(c - .5, 8.2, c + .5, 10.4), box(c - .48, 11.3, c + .48, 13.0)]
    F.sciana("cokol4", 0, .45, [dz] + o); F.sciana("mo_roz", .45, H_ST["m7"], [dz] + o)
    F.drzwi(dz, "pz_rama", gl=.3, szklo=dz.buffer(-.12, join_style=2), k_nr=k_nr); k_nr += 1
    witryna_slodycze(F, dz, w=-.55)
    szyld_slodycze(F, .05, L - .05, 3.45, 3.95)
    for q in o:
        a_, b_, c_, d_ = q.bounds
        F.okno(q, k_nr, gl=.18, mat_ramy="pw_bialy", slupki=[c], rygle=[d_ - .5]); k_nr += 1
        obram(F, q, "mo_roz_orn", .12, .05)
    F.gzyms("mo_roz_orn", 0, L, 4.45, [(.1, .06), (.14, .14)])
    for v in (7.7, 10.85): F.gzyms("mo_roz_orn", 0, L, v, [(.06, .05), (.1, .1)])
    for v in (5.0, 8.2): balkon(F, -.35, L + .35, v, d=.85)
    B = Lico(S, g, F.o + F.n * .87, F.t, F.n, L)                            # baner na balustradzie I p.
    B.relief("mo_czarny_lak", box(-.2, 5.25, L + .2, 5.85), .02)
    SZ.litery(B, "POKOJE", -.05, L + .05, 5.38, 5.72, "mo_litery_biale", d=.015, w0=.02, font="serif")
    gzyms_glowny(F, H_ST["m7"] - 1.0, "mo_roz_orn", zabki=False)
    return k_nr


def m7_grodzka(F, k_nr):
    """Ta sama od Grodzkiej (22,9 m, IMG_2822, 2863): przy rogu witryna sklepu ze słodyczami (kolorowa wystawa,
    szyld „SŁODKA FABRYKA” z kropkami — zmieniona nazwa), balkony przy rogu."""
    n = int(F.L / 2.9); us = [F.L * (i + .5) / n for i in range(n)]
    k_nr = kamienica(F, k_nr, us, ((5.0, 7.0), (8.2, 10.0), (11.3, 13.0)), "mo_roz", "mo_roz_orn", H_ST["m7"], nad=("gzyms", "gzyms", None),
                     sklepy=[box(.6, .45, 5.6, 3.5)], drzwi=[box(us[3] - .6, .3, us[3] + .6, 3.2)],
                     balkony=[(us[0], 8.15), (us[0], 11.25)])
    witryna_slodycze(F, box(.6, .45, 5.6, 3.5)); szyld_slodycze(F, .6, 5.6, 3.72, 4.3)
    return k_nr


# ---------------------------------------------------------------- Mostowa wschód (lica wzdłuż B: u od rogu z Grodzką)
def wsch_b(F, k_nr):
    """Lico B (26,35 m, IMG_2818, 2823–2825): RESTAURACJA (u 0–10), czerwono-kremowa z balkonami (10–17,5),
    biała z LODY (17,5–26,35)."""
    L = F.L; S, g = F.S, F.g
    # restauracja: kremowa, 4 osie, parter w szarobeżowym pasie, schody do drzwi
    us = [1.3, 3.5, 6.5, 8.7]
    sk = [box(.5, .9, 2.1, 3.4), box(2.7, .9, 4.3, 3.4), box(7.7, .9, 9.6, 3.4)]; dz = box(4.9, .65, 6.1, 3.4)
    o = [box(u - .55, a, u + .55, b) for u in us for a, b in ((5.3, 7.1), (8.4, 10.0), (11.2, 12.6))]
    otw = sk + [dz] + o
    F.sciana("pl_granit", 0, .5, otw, u1=10.0); F.sciana("mo_rest_parter", .5, 4.6, otw, u1=10.0); F.sciana("mo_rest", 4.6, 14.0, otw, u1=10.0)
    for q in sk: F.okno(q, k_nr, gl=.25, mat_ramy="pz_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[2.8]); k_nr += 1
    F.drzwi(dz, "pz_rama", gl=.35, szklo=box(5.1, 1.6, 5.9, 3.2), k_nr=k_nr); k_nr += 1
    for s_ in range(3): S.box(g, "pl_granit_jasny", F.P(4.3 - s_ * .25, 0, 0), F.t, UP, F.n, 2.4 + s_ * .5, .22 * (3 - s_), .3 + s_ * .3)
    for q in sk + [dz]: obram(F, q, "mo_rest", .12, .04)
    boniowanie(F, "mo_rest_parter", .55, 4.5, sk + [dz], krok=.45, d=.03, u0=0, u1=10.0)
    lizeny(F, [.25, 9.75], 4.7, 13.0, w=.5, mat="mo_rest_orn", d=.05)
    for u in us: F.relief("mo_rest_orn", box(u - .62, 4.75, u + .62, 5.15).difference(box(u - .52, 4.82, u + .52, 5.08)), .03)
    SZ.szyld(F, "mo_szyld_rest", .9, 9.1, 3.75, 4.3)
    F.gzyms("mo_rest", 0, 10.0, 4.6, [(.1, .06), (.16, .16)])
    for i, (a, b) in enumerate(((5.3, 7.1), (8.4, 10.0), (11.2, 12.6))):
        for u in us:
            k_nr = okno(F, k_nr, u, a, b, 1.1, rama="pz_rama", opaska="mo_rest_orn", parapet="mo_rest_orn", nad="gzyms" if i < 2 else None, nad_mat="mo_rest_orn")
    for v in (7.85, 10.9): F.gzyms("mo_rest_orn", 0, 10.0, v, [(.06, .05)])
    gzyms_glowny(Lico(S, g, F.o, F.t, F.n, 10.0), 13.0, "mo_rest_orn", zabki=False)
    # czerwono-kremowa: 3 osie, ciemnoczerwony tynk, kremowe obramienia, płyciny, balkony na II i III p.
    us = [11.3, 13.75, 16.2]
    sk = [box(10.5, .5, 12.6, 3.5)]; dz = [box(15.6, .35, 16.8, 3.3)]
    o = [box(u - .55, a, u + .55, b) for u in us for a, b in ((5.3, 7.2), (8.4, 10.3), (11.5, 13.3))]
    otw = sk + dz + o
    F.sciana("mo_krem", 0, 4.6, otw, u0=10.0, u1=17.5); F.sciana("mo_czerw", 4.6, 15.0, otw, u0=10.0, u1=17.5)
    for q in sk: F.okno(q, k_nr, gl=.25, mat_ramy="pz_rama", slupki=[11.55], rygle=[2.9]); k_nr += 1
    for q in dz: F.drzwi(q, "pz_rama", gl=.3, k_nr=k_nr); k_nr += 1
    for q in o:
        u0, v0, u1, v1 = q.bounds; F.okno(q, k_nr, gl=.18, mat_ramy="pz_rama", slupki=[(u0 + u1) / 2], rygle=[v1 - .55]); k_nr += 1
        F.relief("mo_krem", q.buffer(.22, join_style=2).difference(q), .05)
        F.relief("mo_krem", box(u0 - .1, v0 - .75, u1 + .1, v0 - .3).difference(box(u0, v0 - .68, u1, v0 - .37)), .04)
    lizeny(F, [10.2, 12.5, 15.0, 17.3], 4.6, 14.0, w=.3, mat="mo_krem", d=.04)
    for v in (8.25, 11.35): balkon(F, 12.5, 15.0, v, d=.85)
    F.gzyms("mo_krem", 10.0, 17.5, 4.5, [(.1, .06), (.14, .14)])
    gzyms_glowny(Lico(S, g, F.o + F.t * 10.0, F.t, F.n, 7.5), 13.9, "mo_krem", zabki=False)
    F.relief("mo_krem", Point(13.75, 14.55).buffer(.32, 12).difference(Point(13.75, 14.55).buffer(.2)), .06)
    # biała z LODY: 4 osie, łuki odcinkowe nad oknami I p.
    us = [18.7, 20.9, 23.1, 25.3]
    sk = [box(18.0, .45, 22.4, 3.4)]; dz = [box(23.0, .3, 24.2, 3.2)]
    o = [box(u - .55, a, u + .55, b) for u in us for a, b in ((5.2, 7.0), (8.3, 10.0))]
    otw = sk + dz + o
    F.sciana("cokol4", 0, .45, otw, u0=17.5); F.sciana("mo_lody", .45, 12.5, otw, u0=17.5)
    for q in sk: F.okno(q, k_nr, gl=.25, mat_ramy="mo_rama_grafit", slupki=[19.5, 20.9], rygle=[2.8]); k_nr += 1
    for q in dz: F.drzwi(q, "pz_rama", gl=.3, k_nr=k_nr); k_nr += 1
    SZ.szyld(F, "mo_szyld_lody", 18.6, 21.8, 3.6, 4.2)
    boniowanie(F, "mo_lody", .5, 3.5, sk + dz, krok=.42, d=.03, u0=17.5, u1=L)
    lizeny(F, [17.75, L - .25], 4.7, 11.5, w=.5, mat="pw_bialy", d=.05)
    for u in us:
        F.relief("pw_bialy", box(u - .62, 4.7, u + .62, 5.1).difference(box(u - .52, 4.77, u + .52, 5.03)), .03)
        F.relief("pw_bialy", box(u - .7, 10.45, u + .7, 10.85).difference(box(u - .6, 10.52, u + .6, 10.78)), .03)
    k_nr = okna(F, dict(us=us, v0=5.2, v1=7.0, w=1.1, rama="pz_rama", opaska="pw_bialy", parapet="pw_bialy", nad="segment"), k_nr)
    k_nr = okna(F, dict(us=us, v0=8.3, v1=10.0, w=1.1, rama="pz_rama", opaska="pw_bialy", parapet="pw_bialy"), k_nr)
    balkon(F, 24.2, 26.2, 8.25, d=.7)
    F.gzyms("pw_bialy", 17.5, L, 4.5, [(.1, .06), (.14, .14)])
    gzyms_glowny(Lico(S, g, F.o + F.t * 17.5, F.t, F.n, L - 17.5), 11.5, "pw_bialy", zabki=False)
    return k_nr


def wsch_grodzka(F, k_nr):
    """Restauracja na rogu Mostowej i Grodzkiej — elewacja od Grodzkiej (IMG_2860, 2861, 2.12): kremowa, parter
    w szarobeżowym pasie z dużym oknem sali i wejściem, nad nim napis RESTAURACJA z liter 3D, piętra w trzech osiach
    z obramieniami i gzymsami jak od Mostowej, przy wejściu kompozycja z dużych kwiatów. Tylko część do 11,5 m od rogu
    (dalej kwartał przy Grodzkiej z generatora)."""
    L = F.L; S, g = F.S, F.g; u0 = max(0.0, L - 12.0)
    us = [L - 1.6, L - 4.6, L - 7.6, L - 10.4]
    okno_sali = box(L - 8.9, .7, L - 3.2, 3.45); dz = box(L - 2.5, .55, L - 1.2, 3.45)
    o = [box(u - .55, a, u + .55, b) for u in us for a, b in ((5.3, 7.1), (8.4, 10.0), (11.2, 12.6))]
    witr = [box(L - 11.3, .7, L - 9.5, 3.45)]
    otw = [okno_sali, dz] + o + witr
    F.sciana("pl_granit", 0, .5, otw, u0=u0); F.sciana("mo_rest_parter", .5, 4.6, otw, u0=u0); F.sciana("mo_rest", 4.6, 14.0, otw, u0=u0)
    for q in (okno_sali, *witr):
        a_, b_, c_, d_ = q.bounds
        F.okno(q, k_nr, gl=.25, mat_ramy="pz_rama", slupki=[a_ + (c_ - a_) * k / 3 for k in (1, 2)] if c_ - a_ > 3 else [(a_ + c_) / 2], rygle=[2.8]); k_nr += 1
        obram(F, q, "mo_rest", .12, .04)
    F.drzwi(dz, "pz_rama", gl=.35, szklo=box(L - 2.35, 1.6, L - 1.35, 3.3), k_nr=k_nr); k_nr += 1; obram(F, dz, "mo_rest", .12, .04)
    for s_ in range(3): S.box(g, "pl_granit_jasny", F.P(L - 2.75 - s_ * .2, 0, 0), F.t, UP, F.n, 1.8 + s_ * .4, .19 * (3 - s_), .3 + s_ * .3)
    boniowanie(F, "mo_rest_parter", .55, 4.5, otw[:2] + witr, krok=.45, d=.03, u0=u0, u1=L)
    SZ.szyld(F, "mo_szyld_rest", L - 9.0, L - 1.0, 3.75, 4.35)
    F.gzyms("mo_rest", u0, L, 4.6, [(.1, .06), (.16, .16)])
    for i, (a_, b_) in enumerate(((5.3, 7.1), (8.4, 10.0), (11.2, 12.6))):
        for u in us:
            k_nr = okno(F, k_nr, u, a_, b_, 1.1, rama="pz_rama", opaska="mo_rest_orn", parapet="mo_rest_orn", nad="gzyms" if i < 2 else None, nad_mat="mo_rest_orn")
    for v in (7.85, 10.9): F.gzyms("mo_rest_orn", u0, L, v, [(.06, .05)])
    lizeny(F, [L - .25, u0 + .25], 4.7, 13.0, w=.5, mat="mo_rest_orn", d=.05)
    gzyms_glowny(Lico(S, g, F.o + F.t * u0, F.t, F.n, L - u0), 13.0, "mo_rest_orn", zabki=False)
    # kwiaty przy wejściu (IMG_2860): stojak z dużymi kwiatami — różowe, pomarańczowe, białe
    c = F.P(L - .6, 0, .55); R_ = random.Random(5)
    S.rura(g, "mo_rama_grafit", c, c + UP * 1.9, .03, seg=6)
    for k in range(9):
        p_ = c + UP * (.9 + R_.random() * 1.7) + F.t * (R_.random() - .5) * 1.1 + F.n * (R_.random() * .35)
        m_ = R_.choice(["mo_lody_tr", "mo_lody_ma", "pw_bialy", "mo_lody_ml", "mo_lody_ja"])
        for j in range(6):
            a = j * 2 * math.pi / 6; q_ = p_ + (F.t * math.cos(a) + UP * math.sin(a)) * .2
            S.rura(g, m_, q_ - F.n * .04, q_ + F.n * .04, .14, seg=8, kapsle=True)
        S.rura(g, "mo_lody_ma", p_ - F.n * .02, p_ + F.n * .1, .1, seg=8, kapsle=True)
    return k_nr


def wsch_gr_rog(F, k_nr):
    """Ścięty narożnik restauracji (2,7 m): jedna oś okien, parter z oknem, gzymsy jak obok."""
    L = F.L; c = L / 2
    q0 = box(c - .8, .7, c + .8, 3.45); o = [box(c - .5, a, c + .5, b) for a, b in ((5.3, 7.1), (8.4, 10.0), (11.2, 12.6))]
    F.sciana("pl_granit", 0, .5, [q0] + o); F.sciana("mo_rest_parter", .5, 4.6, [q0] + o); F.sciana("mo_rest", 4.6, 14.0, [q0] + o)
    F.okno(q0, k_nr, gl=.25, mat_ramy="pz_rama", slupki=[c], rygle=[2.8]); k_nr += 1
    for q in o: k_nr = okno(F, k_nr, c, q.bounds[1], q.bounds[3], 1.0, rama="pz_rama", opaska="mo_rest_orn", parapet="mo_rest_orn")
    F.gzyms("mo_rest", 0, L, 4.6, [(.1, .06), (.16, .16)])
    for v in (7.85, 10.9): F.gzyms("mo_rest_orn", 0, L, v, [(.06, .05)])
    gzyms_glowny(F, 13.0, "mo_rest_orn", zabki=False)
    return k_nr


def wsch_a(F, k_nr):
    """Wąska kremowa (5,95 m, IMG_2812): 2 osie, 3 piętra, balkon na I p., lokal w parterze."""
    return kamienica(F, k_nr, [1.6, 4.3], ((5.2, 7.0), (8.3, 10.0), (11.3, 12.4)), "mo_krem_bal", "pw_bialy", 13.0, nad=("trojkat", "gzyms", None),
                     sklepy=[box(.5, .45, 3.0, 3.4)], drzwi=[box(3.8, .3, 4.9, 3.2)], balkony=[(2.95, 5.15)])


def azur_wieza(F, seed, drzwi=None, szklo_do=0.0):
    """Ściana wieży z ażurowej cegły (Kręta 2, zdjęcie A02): pomarańczowa cegła licowa w prawdziwej skali (tekstura
    red_bricks_04, 1 m) i OTWORY po wyjętych cegłach w wątku pospolitym (0,26 × 0,075 m) — ciemne wnęki, gęstsze
    w pionowych pasach i w skupiskach (wzór jak na elewacji), rzadkie w parterze; w parterze od Kręta szklane wejście."""
    L, H = F.L, H_WIEZA_J6
    if szklo_do > 0:                    # 2.12 19:57 (IMG_3236, 3238): od Kręta parter i I piętro przeszklone w szarych ramach
        q = box(.15, 0, L - .15, szklo_do)
        F.sciana("mo_cegla_wieza", 0, H, [q])
        F.okno(q, 0, gl=.15, mat_ramy="mo_rama_grafit", slupki=[q.bounds[0] + (L - .3) * i / max(1, round((L - .3) / 1.5)) for i in range(1, max(1, round((L - .3) / 1.5)))],
               rygle=[3.6, 4.1], w_ramy=.09)
        F.relief("mo_rama_grafit", box(-.02, szklo_do, L + .02, szklo_do + .35), .1)
        drzwi = None
    else:
        F.sciana("mo_cegla_wieza", 0, H, [drzwi] if drzwi else [])
    if drzwi:
        F.drzwi(drzwi, "mo_rama_grafit", gl=.2, szklo=drzwi.buffer(-.1, join_style=2), k_nr=0)
        F.relief("mo_rama_grafit", drzwi.buffer(.08, join_style=2).difference(drzwi), .03)
    R = random.Random(seed); bw, bh, hw, hh = .26, .075, .21, .052
    bloby = [(R.uniform(0, L), R.uniform(3.2, H - .6), R.uniform(.45, 1.2)) for _ in range(max(2, int(L * H / 6)))]
    faza = R.uniform(0, 6.3)
    pts, uv, idx = [], [], []
    for j in range(int(.5 / bh), int((H - .35) / bh)):
        v = j * bh + .01; u = .14 + (bw / 2 if j % 2 else 0)
        while u + hw < L - .14:
            d = .05 + .3 * max(0.0, math.sin(u * 1.9 + faza)) ** 4
            for bu, bv, br in bloby:
                r2 = ((u - bu) ** 2 + (v - bv) ** 2) / (br * br)
                if r2 < 1: d += .6 * (1 - r2) ** 1.5
            if v < 3.4: d *= .25
            if v < szklo_do + .4: d = 0
            if drzwi is not None and drzwi.buffer(.25).intersects(box(u, v, u + hw, v + hh)): d = 0
            if R.random() < min(d, .72):
                b0 = len(pts)
                pts += [F.P(u, v, .004), F.P(u + hw, v, .004), F.P(u + hw, v + hh, .004), F.P(u, v + hh, .004)]
                uv += [(u, v), (u + hw, v), (u + hw, v + hh), (u, v + hh)]
                idx += [b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3]
            u += bw
    if pts:
        a_, b_, c_ = pts[0], pts[1], pts[2]
        if np.dot(np.cross(b_ - a_, c_ - a_), F.n) < 0: idx = [idx[k + q] for k in range(0, len(idx), 3) for q in (0, 2, 1)]
        F.S.tri_list(F.g, "mo_cegla_otwor", pts, F.n, F.t, uv, None, idx)


def jatki6_zach(F, k_nr):
    """Jatki 6 od Jatek (20,3 m, IMG_2798 z prawej): czerwona cegła, witryny w parterze, przeszklenia na dwa piętra
    w trzech polach, III p. okna w cegle, attyka z balustradą (taras)."""
    L = F.L; S, g = F.S, F.g; Hh = H_ST["jatki6"]
    w_ = (L - 1.6) / 3; pola = [(.6 + i * (w_ + .2), .6 + i * (w_ + .2) + w_) for i in range(3)]
    sk = [box(a, .3, b, 3.9) for a, b in pola]; gl = [box(a, 5.0, b, 9.6) for a, b in pola]
    us = [a + i * (b - a) / 2 for a, b in pola for i in (.5, 1.5)]
    o3 = [box(u - .5, 10.5, u + .5, 12.2) for u in us]
    F.sciana("mo_cegla_nowa", 0, Hh, sk + gl + o3)
    for q in sk: k_nr = witryna(F, k_nr, q, pas_v=(3.9, 4.6))
    for q in gl: k_nr = sciana_kurtynowa(F, k_nr, q, [q.bounds[0] + (q.bounds[2] - q.bounds[0]) * i / 4 for i in (1, 2, 3)], [7.3])
    for q in gl: F.relief("mo_rama_grafit", q.buffer(.1, join_style=2).difference(q), .05)
    for q in o3: F.okno(q, k_nr, gl=.2, mat_ramy="mo_rama_grafit", slupki=[], rygle=[q.bounds[3] - .4]); k_nr += 1
    for q in o3: F.S.box(g, "mo_rama_grafit", F.P(q.bounds[0] - .05, q.bounds[1] - .06, 0), F.t, UP, F.n, q.bounds[2] - q.bounds[0] + .1, .06, .08, bez=("-z",))
    F.gzyms("mo_rama_grafit", 0, L, Hh - .1, [(.1, .06)])
    for u in np.arange(.3, L - .2, 1.5): S.rura(g, "mo_rama_grafit", F.P(u, Hh, -.1), F.P(u, Hh + 1.0, -.1), .025, seg=5)
    S.rura(g, "mo_rama_grafit", F.P(.3, Hh + 1.0, -.1), F.P(L - .3, Hh + 1.0, -.1), .03, seg=6)
    Lico(S, g, F.o - F.n * .1, F.t, F.n, L).tri("balustrada_prety", box(.3, Hh, L - .3, Hh + .95), kier=1)
    Lico(S, g, F.o - F.n * .1, F.t, F.n, L).tri("balustrada_prety", box(.3, Hh, L - .3, Hh + .95), kier=-1)
    return k_nr


def jatki6_pld(F, k_nr):
    """Jatki 6 od Kręta („2 Kręta”, IMG_3237–3238, 06.2025; 2.12 19:50 — wcześniej jasny kamień wg IMG_2800 z daleka,
    właściciel: „ten budynek tam trzeba zmienić”): ciemnoczerwona cegła licowa. Parter: z lewej przeszklenie restauracji
    w szarej ramie z ciemnym pasem szyldu, z prawej wjazd do garażu podziemnego — brama z perforowanej blachy w kolorze
    miedzi pod ciemnym pasem PARKING. I p.: z lewej duże okno w trzech polach, z prawej dwa wysokie okna. II i III p.:
    po cztery okna w szarych ramach. Płaski dach, cienka obróbka attyki."""
    L = F.L; S, g = F.S, F.g; Hh = H_ST["jatki6"]
    # proporcje z IMG_3238 (fasada 550 px): restauracja 33 %, filar, brama 37 %, z prawej mur z drzwiami technicznymi
    pr = L * .33
    rest = box(.15, .3, pr, 3.4); brama = box(L * .4, 0, L * .77, 3.5)
    duze = box(.35, 4.8, pr, 7.8)
    waskie = [box(L * u0, 4.8, L * u1, 7.8) for u0, u1 in ((.41, .49), (.57, .66), (.75, .85))]
    drzwi_t = box(L * .86, 0, L * .95, 2.3)
    us = [L * (i + .5) / 4 for i in range(4)]
    o2 = [box(u - .55, 8.6, u + .55, 10.6) for u in us]
    o3 = [box(u - .5, 11.3, u + .5, 12.8) for u in us]
    F.sciana("mo_cegla_m2", 0, Hh, [rest, brama, duze, drzwi_t] + waskie + o2 + o3)
    F.drzwi(drzwi_t, "mo_rama_grafit", gl=.15)
    k_nr = witryna(F, k_nr, rest, szyld="mo_szyld_sushi", pas_v=(3.5, 4.25), krok=1.3)
    F.drzwi(brama, "mo_brama_miedz", gl=.35)
    for v in np.arange(.4, 3.4, .5):                                       # wzór perforacji: poziome pasy wnęk
        F.relief("mo_rama_grafit", box(brama.bounds[0] + .2, v, brama.bounds[2] - .2, v + .06), .01, w0=-.34)
    SZ.szyld(F, "mo_szyld_parking", brama.bounds[0] - .1, brama.bounds[2] + .1, 3.6, 4.3, d_tla=.12)
    k_nr = sciana_kurtynowa(F, k_nr, duze, [duze.bounds[0] + (duze.bounds[2] - duze.bounds[0]) * i / 3 for i in (1, 2)], [], rama="mo_rama_grafit")
    for q in waskie: F.okno(q, k_nr, gl=.25, mat_ramy="mo_rama_grafit", slupki=[], rygle=[5.9]); k_nr += 1
    for q in [duze] + waskie: F.relief("mo_rama_grafit", q.buffer(.12, join_style=2).difference(q), .08)
    for q in o2 + o3:
        F.okno(q, k_nr, gl=.2, mat_ramy="mo_rama_grafit", slupki=[], rygle=[q.bounds[3] - .4]); k_nr += 1
        F.relief("mo_rama_grafit", box(q.bounds[0] - .05, q.bounds[1] - .08, q.bounds[2] + .05, q.bounds[1]), .06)
    F.relief("mo_rama_grafit", box(-.02, Hh - .25, L + .02, Hh), .08)
    return k_nr


# gzymsy ścian bocznych (obiegają narożniki): część → (gzyms koronujący: v lub −odstęp od góry, kordon nad parterem, materiał)
GZYMSY = {"m2": (-.45 - .55, 4.15, "mo_kamien"), "m3": (-.35 - .55, 4.35, "mo_zielona_orn"), "m5": (-.9 - .1, 4.55, "mo_ochra_orn"),
          "m7": (-1.0, 4.45, "mo_roz_orn"), "wsch_rest": (13.0, 4.6, "mo_rest_orn"), "wsch_czerw": (13.9, 4.5, "mo_krem"),
          "wsch_lody": (11.5, 4.5, "pw_bialy"), "wsch_krem": (12.0, 4.4, "pw_bialy")}


FASADY_ST = {"m7_rog": m7_rog, "jatki6_zach": jatki6_zach, "jatki6_pld": jatki6_pld, "m3": m3, "m5": m5, "m7": m7, "m7_grodzka": m7_grodzka, "wsch_a": wsch_a, "wsch_b": wsch_b,
             "wsch_grodzka": wsch_grodzka, "wsch_gr_rog": wsch_gr_rog}


# ---------------------------------------------------------------- meble placu i zegar
def lawka(S, g, c, n):
    """Ławka z oparciem (IMG_2798): siedzisko i oparcie z listew, czarne łukowe boki; c środek, n — przód (w stronę siedzącego)."""
    c3 = np.array([c[0], .12, c[1]]); n3 = nrm(np.array([n[0], 0., n[1]])); t3 = np.cross(UP, n3)
    L, gl, h = 1.9, .48, .45
    o = c3 - t3 * L / 2 + n3 * gl / 2
    for k in range(5): S.box(g, "pz_deska_lawka", o - n3 * (.03 + k * .09) + UP * (h - .045), t3, UP, -n3, L, .045, .075)
    for k in range(3): S.box(g, "pz_deska_lawka", o - n3 * (gl + .02) + UP * (h + .12 + k * .13), t3, UP, -n3, L, .09, .035)
    for u in (.1, L - .1):
        p = o + t3 * u
        S.rura(g, "latarnia_czarna", p + UP * 0, p + UP * h, .025, seg=5)
        S.rura(g, "latarnia_czarna", p - n3 * gl + UP * 0, p - n3 * (gl + .05) + UP * (h + .5), .025, seg=5)
        S.rura(g, "latarnia_czarna", p + UP * h, p - n3 * gl + UP * h, .022, seg=5)


def donica_corten(S, g, c, t, R_, a=2.0, b=1.1, h=.85):
    """Donica z cortenu (rdzawa blacha) z zielenią: trawy ozdobne, krzewy, w większej drzewko (IMG_2798, 2799)."""
    import pierzeja_zach as PZ
    c3 = np.array([c[0], .12, c[1]]); t3 = nrm(np.array([t[0], 0., t[1]])); n3 = np.cross(UP, t3)
    o = c3 - t3 * a / 2 - n3 * b / 2
    S.box(g, "mo_corten", o, t3, UP, n3, a, h, b)
    plaski_wielokat(S, g, "pz_kora", [o + UP * (h - .05) + t3 * .05 + n3 * .05, o + UP * (h - .05) + t3 * (a - .05) + n3 * .05,
                                      o + UP * (h - .05) + t3 * (a - .05) + n3 * (b - .05), o + UP * (h - .05) + t3 * .05 + n3 * (b - .05)], UP)
    for k in range(3):
        p = c3 + t3 * (-a / 3 + k * a / 3) + UP * (h - .05)
        PZ.karty(S, g, R_.choice(["pw_trawa_ozd", "pz_ros_jalowiec", "pz_ros_rodo"]), p, .8, .8, 2, R_.uniform(0, 3))
    if a >= 2.0: PZ.karty(S, g, "pz_ros_cis", c3 + UP * (h - .05), 1.6, 2.2, 3, R_.uniform(0, 3))


def krata_drzewa(S, g, c, r=1.2):
    """Żeliwna okrągła krata wokół drzewa (IMG_2803)."""
    c3 = np.array([c[0], .13, c[1]]); n = 24
    pts = [c3 + np.array([math.cos(2 * math.pi * i / n), 0, math.sin(2 * math.pi * i / n)]) * r for i in range(n)]
    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]
        a2, b2 = c3 + (a - c3) * .25, c3 + (b - c3) * .25
        plaski_wielokat(S, g, "latarnia_czarna", [a2, a, b, b2], UP)
    for rr in (.45, .75, 1.0):
        for i in range(n):
            a = c3 + np.array([math.cos(2 * math.pi * i / n), 0, math.sin(2 * math.pi * i / n)]) * rr + UP * .01
            b = c3 + np.array([math.cos(2 * math.pi * (i + 1) / n), 0, math.sin(2 * math.pi * (i + 1) / n)]) * rr + UP * .01
            S.rura(g, "latarnia_czarna", a, b, .015, seg=4)


def zegar_uliczny(S, g, c, kier):
    """Zegar uliczny (IMG_2821, 2823, 2825): granitowy postument 1,0 × 1,0 × 0,45 m, żeliwna kolumna z ozdobną stopą,
    dwustronna tarcza na wysokości ok. 4 m."""
    c3 = np.array([c[0], .12, c[1]]); k3 = nrm(np.array([kier[0], 0., kier[1]])); t3 = np.cross(UP, k3)
    S.box(g, "pl_granit_jasny", c3 - k3 * .5 - t3 * .5, t3, UP, k3, 1.0, .45, 1.0)
    p = c3 + UP * .45
    for r, h in ((.32, .25), (.24, .35), (.17, .3), (.12, .4)):
        S.rura(g, "latarnia_czarna", p, p + UP * h, r, seg=10); p = p + UP * h
    S.rura(g, "latarnia_czarna", p, c3 + UP * 3.45, .075, seg=8)
    S.rura(g, "latarnia_czarna", c3 + UP * 3.45, c3 + UP * 3.62, .14, seg=8)
    cz = c3 + UP * 4.05
    S.rura(g, "latarnia_czarna", cz - k3 * .14, cz + k3 * .14, .46, seg=16)
    for s_ in (1, -1):
        o = cz + k3 * s_ * .145
        a, b, cc, d = o - t3 * s_ * .36 - UP * .36, o + t3 * s_ * .36 - UP * .36, o + t3 * s_ * .36 + UP * .36, o - t3 * s_ * .36 + UP * .36
        S.quad(g, "pn_zegar", a, b, cc, d, uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], kier=k3 * s_)
    S.rura(g, "latarnia_czarna", cz + UP * .46, cz + UP * .7, .05, seg=6)


def meble(S, F_front, F_wsch, R_):
    """Ławki, donice i drzewo przed blokiem na Rynku; zegar przed restauracją. Zwraca drzewa [[x, z, rodzaj]]."""
    g = "mostowa_plac"; drzewa = []
    n_ = F_front.n[[0, 2]]
    for u in (2.6, 6.6, 10.6): lawka(S, g, F_front.P(u, 0, 5.8)[[0, 2]], n_)
    for u, w in ((15.0, 5.2), (18.8, 7.0), (22.6, 5.2)):
        donica_corten(S, g, F_front.P(u, 0, w)[[0, 2]], F_front.t[[0, 2]], R_, a=2.0 if u != 18.8 else 1.4, b=1.1 if u != 18.8 else .9)
    krata_drzewa(S, g, DRZEWO_OSM)                                     # lipa z OSM (natural=tree) przy rogu z Mostową — krata jak na IMG_2803
    zc = F_wsch.P(5.0, 0, 7.0)[[0, 2]]
    zegar_uliczny(S, g, zc, F_wsch.n[[0, 2]])
    return drzewa


# ---------------------------------------------------------------- całość
def zbuduj(S, polys, m2, inne=(), R_=None):
    """polys: {osm: Polygon} (Mostowa 3, 5, 7, blok wschodni), m2: obrys bloku z marketem (relacja), inne: pozostałe
    budynki w pobliżu. Zwraca (bryły {klucz: Polygon}, drzewa)."""
    R_ = R_ or random.Random(31)
    k_nr = 0; bryly = {}; czesci = []; lica = {}
    # blok z marketem
    if m2 is not None:
        g = "mostowa_m2"
        for nazwa, a, b in LICA_M2:
            F = lico(S, g, m2, a, b); lica[nazwa] = F
            k_nr = FASADY_M2[nazwa](F, k_nr) if nazwa in FASADY_M2 else bez_boki(F, k_nr, "mo_szyld_piekno" if nazwa == "bez_rog" else None)
        bryly["M2"] = m2; czesci.append(("m2", m2, H_M2, "mo_kamien", [(a, b) for _, a, b in LICA_M2]))
    # Mostowa zachód i wschód
    for nazwa, a, b in LICA_ST:
        k = nazwa.split("_")[0]
        if OSM[k] not in polys: continue
        F = lico(S, "mostowa_" + k, polys[OSM[k]], a, b); lica[nazwa] = F
        k_nr = FASADY_ST[nazwa](F, k_nr)
    if OSM["jatki6"] in polys:
        P = polys[OSM["jatki6"]]; bryly["JATKI6"] = P
        droga = list(zip(JATKI6_DROGA, JATKI6_DROGA[1:]))
        lj = [(a, b) for n_, a, b in LICA_ST if n_.startswith("jatki6")] + droga
        for i_, (a, b) in enumerate(droga):                             # wieża z ażurowej cegły (IMG_2798, 2800; Kręta 2 — A02)
            F = lico(S, "mostowa_jatki6", P, a, b)
            azur_wieza(F, 61 + i_, drzwi=box(.5, 0, 2.7, 3.1) if i_ == len(droga) - 1 and F.L > 4 else None,
                       szklo_do=7.2 if F.n[2] < -.3 else 0.0)
            F.gzyms("mo_rama_grafit", 0, F.L, H_WIEZA_J6 - .12, [(.12, .05)])
        for q in _czesci(P.difference(JATKI6_WIEZA)):
            if q.area > 1.0: czesci.append(("jatki6", q, H_ST["jatki6"], "mo_cegla_nowa", lj))
        for q in _czesci(P.intersection(JATKI6_WIEZA)):
            if q.area > .5: czesci.append(("jatki6_wieza", q, H_WIEZA_J6, "mo_cegla_wieza", lj))
    for k in ("m3", "m5", "m7"):
        if OSM[k] in polys:
            P = polys[OSM[k]]; bryly[k.upper()] = P
            czesci.append((k, P, H_ST[k], {"m3": "mo_zielona", "m5": "mo_ochra", "m7": "mo_roz"}[k], [(a, b) for n_, a, b in LICA_ST if n_.split("_")[0] == k]))
    reszta = []
    if OSM["wsch"] in polys and "wsch_b" in lica:
        # tylko kamienice od Mostowej (do 14 m w głąb); dalsza część kwartału (Grodzka ku Spichlerzom — bez zdjęć) zostaje
        # ogólnemu generatorowi miasta, jak przed 1.12
        P0 = polys[OSM["wsch"]]; Fb = lica["wsch_b"]
        P = P0.intersection(pas(Fb, -60.0, 99.0, w0=-WSCH_GLEB)).buffer(0)
        P = max(_czesci(P), key=lambda q: q.area) if _czesci(P) else P
        reszta = [q for q in _czesci(P0.difference(P.buffer(.02, join_style=2))) if q.area > 20.0]
        bryly["WSCH"] = P
        for nazwa, u0, u1, hh, mat in WSCH_ODC:
            for q in _czesci(P.intersection(pas(Fb, u0, u1))):
                if q.area > .5: czesci.append(("wsch_" + nazwa, q, hh, mat, [(a, b) for n_, a, b in LICA_ST if n_.startswith("wsch")]))
    for i, (k, P, hh, mat, lica_tu) in enumerate(czesci):
        g = "mostowa_" + k.split("_")[0]
        sas = [(q, h2) for j, (_, q, h2, _, _) in enumerate(czesci) if j != i]
        inne_ = unary_union([q for q in inne if q.distance(P) < 1.0]) if inne else None
        gz, kordon, mat_gz = GZYMSY.get(k, (None, None, None))
        if gz is not None and gz < 0: gz = hh + gz
        k_nr = reszta_scian(S, g, P, lica_tu, hh, k_nr, sas, inne_, mat=mat, okna=k != "jatki6_wieza", gz=gz, kordon=kordon, mat_gz=mat_gz)
        dach(S, g, P, hh)
        if k in ("m3", "m5"): PN.dach_spadzisty(lica[k], P, hh, kal=4.3 if k == "m3" else 3.6, D_max=9.0)
    if m2 is not None:                                                  # ściany podwórza bloku
        for ring in m2.interiors:
            pts = list(ring.coords)
            for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
                if math.hypot(x1 - x0, z1 - z0) < .5: continue
                F = lico(S, "mostowa_m2", m2, (x0, z0), (x1, z1)); n = max(1, int(F.L // 3.0))
                k_nr = kamien_okna(F, k_nr, [F.L * (i + .5) / n for i in range(n)], rzedy=((1.2, 2.8), (4.9, 6.7), (8.1, 9.9), (11.3, 13.1)))
    drzewa = meble(S, lica["bied_front"], lica["wsch_b"], R_) if m2 is not None and "wsch_b" in lica else []
    return bryly, drzewa, reszta


def strefa():
    """Pas przed blokiem z marketem na Rynku i cała Mostowa do Grodzkiej: bez ogólnych ogródków i latarń przy nich
    (ogródki, ogród zimowy i parasole 1:1 — na końcu, 21:17)."""
    return unary_union([LineString([(-150.0, -232.0), (-121.5, -238.3)]).buffer(11.0, cap_style=2),
                        LineString([(-152.0, -238.0), (-150.4, -231.9), (-142.6, -204.2), (-134.7, -183.1), (-126.0, -162.1), (-124.0, -157.0)]).buffer(12.0, cap_style=2)])
