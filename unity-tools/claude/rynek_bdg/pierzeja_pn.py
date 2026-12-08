"""MIASTO R1 — Stary Rynek w Bydgoszczy: pierzeja północna (Stary Rynek 1–7, od uliczki Malczewskiego do Mostowej)
i Farna 2–8 za pomnikiem, 1:1 wg zdjęć.

1.12.2026, 21:17–21:20 właściciel (IMG_2771–2791): „tam za pomnikiem co jest, ten koło parku […] wąska uliczka” oraz
„masz potem tą całą tą dróżkę, co tam idzie do mostowej aż […] jeden do jednego po kolei, wszystko pamiętaj”.
Krzesła, parasole i ogródki — na końcu (21:17), tu tylko budynki.

Od zachodu (patrząc z płyty Rynku od lewej do prawej):
  SR1 Stary Rynek 1 (róg uliczki Malczewskiego): jasnożółta neorenesansowa, parter boniowany z apteką (jasnozielone ramy,
      pomarańczowy pas z napisem), 3 piętra: I p. okna z naczółkami odcinkowymi z muszlą, II p. z kartuszami nad oknami,
      III p. niższe; pilastry między osiami, fryz z płycinami, wielki gzyms; narożne balkony z kutą balustradą (I i II p.);
  SR3 Stary Rynek 3: kremowożółta, parter z czterema arkadami (ANTYKWARIAT), I p. naczółki trójkątne, II p. gzymsy
      nadokienne, attyka z małymi oknami i płycinami;
  SR5 Stary Rynek 5: różowa, parter beżowy z lokalami (PIZZA, RETRO BAR zamiast nazwy pubu), I p. dwie grupy po trzy okna
      w białych ramach pod różowym pasem, II p. okna z różowymi daszkami, attyka z małymi oknami, gzyms z ząbkami;
  SR7 Stary Rynek 7 (róg Mostowej): biała, boniowane lizeny narożne, parter przeszklony (KAWIARNIA), I p. trzy okna
      potrójne, II p. trzy okna z płycinami i naczółkiem nad środkiem, III p. trzy okna łukowe, fryz i gzyms z kostkami,
      attyka; bok od Mostowej w 9 osiach (oszklony ogród zimowy kawiarni — z ogródkami, na końcu).
Farna (od uliczki na zachód): F2 różowa z falistą granicą jasnego parteru i rokokowym kartuszem nad drzwiami, F4 szałwiowa
(ANTYKI), F6 kremowa z naczółkami, wyższa, F8 jasnoróżowa.
Przed apteką rzeźba-zegar „Czas bydgoski” (czarny słup z tarczą i łuk).
Wymiary: szerokości z obrysów OSM, wysokości ze zdjęć IMG_2783/2785 (skala z gzymsu parteru 4,6–4,8 m i szerokości OSM).
Lico: u w prawo dla patrzącego z ulicy, v w górę, w przed lico; pozostałe ściany obrysu (podwórza) — tynk z oknami,
ściany przy sąsiadach bez okien; dach płaski za attyką.
"""
import math

import numpy as np
import shapely
from shapely import affinity
from shapely.geometry import LineString, Point, Polygon, box
from shapely.geometry.polygon import orient
from shapely.ops import unary_union

from kit import UP, nrm
from pierzeja_wsch import Lico, _czesci, polac, plaski_wielokat
from zabytki import szyba
from pierzeja_pld import okna, boniowanie
import szyldy3d as SZ

OSM = {"sr1": "w134509998", "sr3": "w134510003", "sr5": "w134509999", "sr7": "w134509995",
       "f2": "w134751355", "f4": "w139613009", "f6": "w139612995", "f8": "w139612991"}
WSZYSTKIE = tuple(OSM.values())
# lica z ulicy: (budynek, nazwa, punkt, punkt) — narożniki obrysów OSM; kierunek i zwrot ustala lico()
LICA = [("sr1", "front", (-200.81, -216.61), (-186.34, -221.39)), ("sr1", "zaulek", (-195.77, -200.52), (-200.81, -216.61)),
        ("sr3", "front", (-186.34, -221.39), (-176.26, -224.58)), ("sr5", "front", (-176.26, -224.58), (-164.35, -228.1)),
        ("sr7", "front", (-164.35, -228.1), (-156.56, -230.27)), ("sr7", "mostowa", (-156.56, -230.27), (-148.58, -201.62)),
        ("f2", "front", (-217.02, -207.81), (-204.55, -212.51)), ("f2", "zaulek", (-204.55, -212.51), (-199.99, -199.53)),
        ("f4", "front", (-223.61, -205.76), (-217.02, -207.81)), ("f6", "front", (-231.6, -203.13), (-223.61, -205.76)),
        ("f8", "front", (-242.86, -198.58), (-231.6, -203.13))]
H = {"sr1": 16.8, "sr3": 15.4, "sr5": 13.6, "sr7": 15.7, "f2": 11.6, "f4": 11.8, "f6": 13.2, "f8": 12.2}
MAT = {"sr1": "pn_sr1", "sr3": "pn_sr3", "sr5": "pn_sr5", "sr7": "pn_sr7", "f2": "pn_f2", "f4": "pn_f4", "f6": "pn_f6", "f8": "pn_f8"}
ZEGAR = (-198.5, -224.8)                    # „Czas bydgoski” (OSM historic=monument) — tarcza na zachód


def lico(S, g, P, a, b):
    """Lico na krawędzi a→b obrysu P: n na zewnątrz, t w prawo dla patrzącego z zewnątrz (o = lewy koniec)."""
    a3 = np.array([a[0], 0., a[1]]); b3 = np.array([b[0], 0., b[1]]); L = float(np.linalg.norm(b3 - a3)); t = (b3 - a3) / L
    n = nrm(np.cross(UP, t))
    if P.buffer(.01).contains(Point(*((a3 + b3) / 2 + n * .4)[[0, 2]])): n = -n
    if np.dot(np.cross(n, UP), t) < 0: a3, t = b3, -t
    return Lico(S, g, a3, t, n, L)


def okno(F, k_nr, u, v0, v1, w, **kw):
    return okna(F, dict(us=[u], v0=v0, v1=v1, w=w, **kw), k_nr)


def obram(F, q, mat="pw_bialy", ow=.12, d=.05):
    """Opaska wokół otworu (bez dołu)."""
    F.relief(mat, q.buffer(ow, join_style=2).difference(q).difference(box(-1, -1, F.L + 1, q.bounds[1])), d)


def gzyms_glowny(F, v, mat="pw_bialy", zabki=True):
    """Gzyms koronujący: listwa, rząd ząbków (kostek), płyta z wysięgiem 0,42 m — wierzch ok. v + 1,0."""
    L = F.L
    F.gzyms(mat, 0, L, v, [(.1, .06), (.14, .14)])
    if zabki:
        for u in np.arange(.1, L - .05, .26): F.S.box(F.g, mat, F.P(u, v + .24, 0), F.t, UP, F.n, .13, .16, .2)
    F.gzyms(mat, 0, L, v + .4, [(.12, .24), (.22, .42), (.06, .46)])


def balkon(F, u0, u1, v, d=1.0, boki=(True, True)):
    """Balkon z kutą balustradą (IMG_2779–2782): płyta na trzech wspornikach, balustrada z przodu i na bokach."""
    S, g = F.S, F.g
    S.box(g, "pw_bialy", F.P(u0, v - .16, d), F.t, UP, -F.n, u1 - u0, .16, d)
    for u in np.linspace(u0 + .3, u1 - .3, 3):
        for k in range(3):
            dk = d * (1 - .28 * (k + 1)); S.box(g, "pw_bialy", F.P(u - .1, v - .16 - .13 * (k + 1), dk), F.t, UP, -F.n, .2, .13, dk)
    a, b, c, e = F.P(u0, v, d), F.P(u1, v, d), F.P(u1, v, .05), F.P(u0, v, .05)
    odc = [(a, b)] + ([(e, a)] if boki[0] else []) + ([(b, c)] if boki[1] else [])
    for p, q in odc:
        nn = nrm(np.cross(q - p, UP))
        S.quad(g, "balustrada_kuta", p, q, q + UP * 1.0, p + UP * 1.0, uv_o=p, kier=nn)
        S.quad(g, "balustrada_kuta", q, p, p + UP * 1.0, q + UP * 1.0, uv_o=q, kier=-nn)
        S.rura(g, "latarnia_czarna", p + UP * 1.0, q + UP * 1.0, .025, seg=5)


def lizeny(F, us, v0, v1, w=.34, mat="pw_bialy", d=.06):
    for u in us: F.relief(mat, box(u - w / 2, v0, u + w / 2, v1), d)


def luk(u, v0, r, vs):
    """Otwór łukowy: prostokąt od v0 do vs z półkolem o promieniu r nad nim."""
    return Polygon([(u - r, v0), (u + r, v0)] + [(u + r * math.cos(a), vs + r * math.sin(a)) for a in np.linspace(0, math.pi, 15)][1:-1] + [(u - r, vs)]).buffer(0)


# ---------------------------------------------------------------- SR1 (IMG_2782, 2783, 2779)
def sr1_front(F, k_nr):
    L, Hh = F.L, H["sr1"]; us = [1.5 + i * 2.45 for i in range(6)]
    gr = [box(.8, .7, 2.6, 3.6), box(4.2, .7, 5.4, 3.6), box(7.8, .7, 9.6, 3.6), box(11.6, .9, 13.0, 3.4)]
    dz = [box(2.9, .15, 3.9, 3.6), box(6.0, .15, 7.1, 3.6), box(10.0, .15, 11.0, 3.6), box(13.5, .15, 14.6, 3.4)]
    d1 = box(us[0] - .58, 5.15, us[0] + .58, 7.2); d2 = box(us[0] - .58, 8.55, us[0] + .58, 10.65)     # drzwi balkonowe w narożnej osi
    o1 = [box(u - .58, 5.2, u + .58, 7.2) for u in us[1:]]; o2 = [box(u - .58, 8.6, u + .58, 10.65) for u in us[1:]]
    o3 = [box(u - .52, 12.4, u + .52, 13.9) for u in us]
    otw = gr + dz + [d1, d2] + o1 + o2 + o3
    F.sciana("cokol4", 0, .6, otw); F.sciana("pn_sr1", .6, Hh, otw)
    boniowanie(F, "pn_sr1", .65, 4.65, gr + dz, krok=.5, d=.04)
    for i, q in enumerate(gr):
        F.okno(q, k_nr, gl=.2, mat_ramy="pn_rama_ziel" if i < 3 else "pw_rama_braz", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .6]); k_nr += 1
    for i, q in enumerate(dz):
        F.drzwi(q, "pn_rama_ziel" if i < 3 else "pw_rama_braz", gl=.22, szklo=box(q.bounds[0] + .15, 1.4, q.bounds[2] - .15, q.bounds[3] - .3), k_nr=k_nr); k_nr += 1
    SZ.szyld(F, "pn_szyld_apteka", .8, 7.1, 3.75, 4.42, d_tla=.06)
    F.gzyms("pn_sr1_orn", 0, L, 4.6, [(.1, .06), (.16, .16), (.08, .22)])
    for q in (d1, d2):
        F.drzwi(q, "pcv", gl=.2, szklo=q.buffer(-.1, join_style=2), k_nr=k_nr); k_nr += 1; obram(F, q, "pn_sr1_orn", .13)
    for q in o1:                                                        # I p.: naczółki odcinkowe z muszlą (do ok. 8,2 m)
        u = (q.bounds[0] + q.bounds[2]) / 2
        k_nr = okno(F, k_nr, u, 5.2, 7.2, 1.16, opaska="pn_sr1_orn", parapet="pn_sr1_orn", nad="segment", nad_mat="pn_sr1_orn")
        F.relief("pn_sr1_orn", affinity.scale(Point(u, 7.78).buffer(.22, 10), 1.0, .9), .15)
    for u in us:                                                        # II p.: kartusze z muszlą 11,0–11,9 nad oknami
        if u != us[0]: k_nr = okno(F, k_nr, u, 8.6, 10.65, 1.16, opaska="pn_sr1_orn", parapet="pn_sr1_orn", nad="gzyms", nad_mat="pn_sr1_orn")
        F.relief("pn_sr1_orn", affinity.scale(Point(u, 11.45).buffer(.45, 12), .8, 1.0), .06)
        F.relief("pn_sr1_orn", Point(u, 11.45).buffer(.18, 8), .12)
    for u in us: k_nr = okno(F, k_nr, u, 12.4, 13.9, 1.04, opaska="pn_sr1_orn", parapet="pn_sr1_orn")
    lizeny(F, [(us[i] + us[i + 1]) / 2 for i in range(5)] + [.17, L - .17], 5.0, 14.3, mat="pn_sr1_orn")
    F.gzyms("pn_sr1_orn", 0, L, 12.0, [(.08, .05), (.12, .12)])
    F.gzyms("pn_sr1_orn", 0, L, 14.2, [(.08, .05), (.12, .12)])
    for u in us: F.relief("pn_sr1_orn", box(u - .75, 14.5, u + .75, 15.1).difference(box(u - .62, 14.6, u + .62, 15.0)), .04)   # fryz
    gzyms_glowny(F, 15.3, "pn_sr1_orn"); F.gzyms("pn_sr1_orn", 0, L, Hh - .12, [(.06, .12)])
    balkon(F, .25, 2.75, 5.15); balkon(F, .25, 2.75, 8.55)           # przy narożniku z uliczką, na froncie (IMG_2779)
    return k_nr


def sr1_zaulek(F, k_nr):
    """Bok od uliczki (IMG_2779): gładka ściana z lizeną narożną, gzymsy obiegające z frontu; okna tylko w głębi uliczki
    (narożnik z Rynkiem przy u = L)."""
    L, Hh = F.L, H["sr1"]; us = [2.0, 4.6]
    o = [box(u - .4, a, u + .4, b) for u in us for (a, b) in ((5.4, 7.0), (8.8, 10.4), (12.5, 13.7))]
    dz = box(L - 2.4, .15, L - 1.2, 3.2)                                 # drzwi przy narożniku w kamiennym obramieniu
    F.sciana("cokol4", 0, .6, o + [dz]); F.sciana("pn_sr1", .6, Hh, o + [dz])
    boniowanie(F, "pn_sr1", .65, 4.55, [dz], krok=.5, d=.04)
    for q in o:
        F.okno(q, k_nr, gl=.18, slupki=[], rygle=[q.bounds[3] - .45]); k_nr += 1
        obram(F, q, "pn_sr1_orn", .1, .03)
    F.drzwi(dz, "pn_rama_ziel", gl=.22, k_nr=k_nr); k_nr += 1; obram(F, dz, "pn_sr1_orn", .18, .06)
    lizeny(F, [L - .3], 4.8, 15.3, w=.6, mat="pn_sr1_orn")
    for v in (4.6, 12.0, 14.2): F.gzyms("pn_sr1_orn", 0, L, v, [(.08, .05), (.12, .12)])
    gzyms_glowny(F, 15.3, "pn_sr1_orn"); F.gzyms("pn_sr1_orn", 0, L, Hh - .12, [(.06, .12)])
    return k_nr


# ---------------------------------------------------------------- SR3 (IMG_2783, 2784)
def sr3_front(F, k_nr):
    L, Hh = F.L, H["sr3"]; us = [1.88, 4.02, 6.64, 9.02]
    ark = [luk(u, .12, .9, 2.6) for u in us]
    o1 = [box(u - .6, 5.2, u + .6, 7.35) for u in us]; o2 = [box(u - .6, 8.7, u + .6, 10.9) for u in us]; o3 = [box(u - .45, 12.1, u + .45, 13.1) for u in us]
    otw = ark + o1 + o2 + o3
    F.sciana("cokol4", 0, .5, otw); F.sciana("pn_sr3_parter", .5, 4.6, otw); F.sciana("pn_sr3", 4.6, Hh, otw)
    for q in ark:
        u0, _, u1, _ = q.bounds
        F.okno(q, k_nr, gl=.3, mat_ramy="pn_witryna_braz", slupki=[(u0 + u1) / 2], rygle=[2.6], w_ramy=.09); k_nr += 1
        F.relief("pn_sr3", q.buffer(.2).difference(q).difference(box(-1, -1, L + 1, .12)), .07)
    SZ.szyld(F, "pn_szyld_antykw", 1.0, 9.6, 3.85, 4.38)
    F.gzyms("pn_sr3", 0, L, 4.5, [(.1, .06), (.16, .16), (.08, .22)])
    k_nr = okna(F, dict(us=us, v0=5.2, v1=7.35, w=1.2, opaska="pw_bialy", parapet="pw_bialy", nad="trojkat"), k_nr)
    k_nr = okna(F, dict(us=us, v0=8.7, v1=10.9, w=1.2, opaska="pw_bialy", parapet="pw_bialy", nad="gzyms"), k_nr)
    k_nr = okna(F, dict(us=us, v0=12.1, v1=13.1, w=.9, slupki=0, opaska="pw_bialy"), k_nr)
    for i in range(3):                                                  # płyciny między oknami attyki
        m = (us[i] + us[i + 1]) / 2; F.relief("pw_bialy", box(m - .5, 12.15, m + .5, 13.05).difference(box(m - .4, 12.25, m + .4, 12.95)), .04)
    F.gzyms("pw_bialy", 0, L, 11.75, [(.08, .05), (.12, .12)])
    F.gzyms("pw_bialy", 0, L, 13.4, [(.06, .05)])
    for u in np.arange(.4, L, .7): F.relief("pw_bialy", Point(u, 13.85).buffer(.12, 6), .04)
    gzyms_glowny(F, 14.2, "pw_bialy"); F.gzyms("pw_bialy", 0, L, Hh - .12, [(.05, .12)])
    return k_nr


# ---------------------------------------------------------------- SR5 (IMG_2785, 2786)
def sr5_front(F, k_nr):
    L, Hh = F.L, H["sr5"]; us = [1.4, 3.35, 5.3, 7.85, 9.45, 11.05]; w1 = 1.4
    lok = [box(.6, .3, 3.6, 3.5), box(4.5, .15, 5.7, 3.4), box(7.0, .3, 11.8, 3.5)]
    o1 = [box(u - w1 / 2, 4.8, u + w1 / 2, 6.8) for u in us]; o2 = [box(u - .55, 8.2, u + .55, 10.15) for u in us]
    o3 = [box(u - .28, 11.3, u + .28, 12.0) for u in us]
    otw = lok + o1 + o2 + o3
    F.sciana("cokol4", 0, .3, otw); F.sciana("pn_sr5_parter", .3, 4.5, otw); F.sciana("pn_sr5", 4.5, Hh, otw)
    F.okno(lok[0], k_nr, gl=.2, mat_ramy="pn_rama_ciemna", slupki=[1.6, 2.6], rygle=[2.8]); k_nr += 1
    F.drzwi(lok[1], "pn_witryna_braz", gl=.25, szklo=box(4.65, 1.2, 5.55, 3.2), k_nr=k_nr); k_nr += 1
    F.okno(lok[2], k_nr, gl=.2, mat_ramy="pn_rama_ciemna", slupki=[8.2, 9.4, 10.6], rygle=[2.8]); k_nr += 1
    for q in lok: obram(F, q, "pw_bialy", .14, .04)
    SZ.szyld(F, "pn_szyld_pizza", 1.2, 3.0, 3.6, 4.22); SZ.szyld(F, "pn_szyld_retro", 8.4, 10.4, 3.62, 4.22)
    F.gzyms("pn_sr5_parter", 0, L, 4.45, [(.1, .06), (.14, .14)])
    for g0, g1 in ((.58, 6.12), (7.03, 11.87)):                         # I p.: dwie grupy okien w białych ramach, nad nimi różowy pas
        F.relief("pw_bialy", box(g0, 4.68, g1, 6.92).difference(box(g0 + .12, 4.8, g1 - .12, 6.8)), .05)
        F.relief("pn_sr5_pas", box(g0 - .1, 7.05, g1 + .1, 7.42), .05)
        F.gzyms("pw_bialy", g0 - .15, g1 + .15, 7.42, [(.06, .08)])
    k_nr = okna(F, dict(us=us, v0=4.8, v1=6.8, w=w1, slupki=1, gl=.16), k_nr)
    k_nr = okna(F, dict(us=us, v0=8.2, v1=10.15, w=1.1, opaska="pw_bialy", parapet="pw_bialy"), k_nr)
    for u in us: F.relief("pn_sr5_pas", box(u - .72, 10.3, u + .72, 10.52), .07)          # różowe daszki nad oknami II p.
    k_nr = okna(F, dict(us=us, v0=11.3, v1=12.0, w=.56, slupki=0, opaska="pw_bialy"), k_nr)
    F.gzyms("pw_bialy", 0, L, 7.85, [(.06, .05)]); F.gzyms("pw_bialy", 0, L, 10.95, [(.08, .05), (.1, .1)])
    gzyms_glowny(F, 12.4, "pw_bialy"); F.gzyms("pw_bialy", 0, L, Hh - .1, [(.05, .1)])
    return k_nr


# ---------------------------------------------------------------- SR7 (IMG_2786, 2787, 2788)
def sr7_front(F, k_nr):
    L, Hh = F.L, H["sr7"]; c = L / 2
    witr = box(1.1, .3, L - 1.1, 3.6)
    o1 = [box(u - .88, 5.16, u + .88, 6.9) for u in (c - 2.05, c, c + 2.05)]
    o2 = [box(u - .42, 8.2, u + .42, 9.6) for u in (c - 1.4, c, c + 1.4)]
    o3 = [luk(u, 11.3, .37, 12.43) for u in (c - 1.45, c, c + 1.45)]
    otw = [witr] + o1 + o2 + o3
    F.sciana("cokol4", 0, .3, otw); F.sciana("pn_sr7", .3, Hh, otw)
    F.okno(witr, k_nr, gl=.3, mat_ramy="pn_witryna_braz", slupki=[c - 1.35, c, c + 1.35], rygle=[2.9]); k_nr += 1
    for u in (c - 1.35, c + 1.35): F.relief("pw_bialy", box(u - .14, .3, u + .14, 3.6), .12)     # kolumny witryny
    F.relief("pw_bialy", box(.95, 3.95, L - .95, 4.9).difference(box(1.05, 4.05, L - 1.05, 4.8)), .04)
    SZ.szyld(F, "pn_szyld_kaw", c - 1.1, c + 1.1, 4.08, 4.76, w0=.04)
    for (u0, u1) in ((0, .95), (L - .95, L)):                           # boniowane lizeny narożne
        F.relief("pn_sr7", box(u0, .3, u1, 13.4), .06); boniowanie(F, "pn_sr7", .35, 13.3, [], krok=.45, d=.1, u0=u0, u1=u1)
    F.gzyms("pn_sr7", .95, L - .95, 4.95, [(.08, .05), (.12, .12)])
    for q in o1:
        u0, v0, u1, v1 = q.bounds; F.okno(q, k_nr, gl=.2, slupki=[u0 + (u1 - u0) / 3, u0 + 2 * (u1 - u0) / 3], rygle=[v1 - .55]); k_nr += 1
        obram(F, q, "pw_bialy", .12, .05)
        F.S.box(F.g, "pw_bialy", F.P(u0 - .15, v0 - .12, 0), F.t, UP, F.n, u1 - u0 + .3, .12, .14, bez=("-z",))
    F.gzyms("pw_bialy", 1.0, L - 1.0, 7.25, [(.08, .05), (.12, .12)])
    for u in (c - 1.4, c, c + 1.4): F.relief("pw_bialy", box(u - .62, 7.6, u + .62, 8.1).difference(box(u - .52, 7.68, u + .52, 8.02)), .04)
    k_nr = okna(F, dict(us=[c - 1.4, c, c + 1.4], v0=8.2, v1=9.6, w=.84, opaska="pw_bialy", parapet="pw_bialy"), k_nr)
    F.relief("pw_bialy", box(c - 2.05, 8.05, c + 2.05, 9.85).difference(box(c - 1.95, 8.12, c + 1.95, 9.78)), .05)
    F.gzyms("pw_bialy", c - 2.2, c + 2.2, 9.95, [(.08, .06), (.1, .14)]); F.relief("pw_bialy", Polygon([(c - 2.15, 10.13), (c + 2.15, 10.13), (c, 10.75)]), .1)
    for q in o3:
        u0, v0, u1, _ = q.bounds; F.okno(q, k_nr, gl=.2, slupki=[(u0 + u1) / 2], rygle=[12.43]); k_nr += 1
        F.relief("pw_bialy", q.buffer(.1).difference(q).difference(box(-1, -1, L + 1, v0)), .05)
    F.gzyms("pw_bialy", 1.0, L - 1.0, 11.0, [(.08, .05)])
    F.gzyms("pw_bialy", 0, L, 13.3, [(.08, .05), (.12, .12)])
    for u in np.arange(.5, L - .3, .55): F.relief("pw_bialy", box(u - .15, 13.6, u + .15, 13.95), .05)
    gzyms_glowny(F, 14.1, "pw_bialy")
    return k_nr


SR7_ODC = ((0.0, 4.6, 15.7), (4.6, 18.4, 13.1), (18.4, 23.0, 15.7), (23.0, 99.0, 12.4))   # odcinki boku od Mostowej: u0, u1, wysokość


def pas(F, u0, u1, w0=-60.0, w1=6.0):
    """Pas planu prostopadły do lica F (u0…u1), do cięcia brył na części o różnej wysokości."""
    return Polygon([tuple(F.P(u, 0, w)[[0, 2]]) for u, w in ((u0, w0), (u1, w0), (u1, w1), (u0, w1))])


def rusta(F, u0, u1, v0, v1, mat="pn_sr7"):
    F.relief(mat, box(u0, v0, u1, v1), .06); boniowanie(F, mat, v0 + .05, v1 - .1, [], krok=.45, d=.1, u0=u0, u1=u1)


def stozek(S, g, m, a, b, r0, r1, seg=16, uv1=False, v0=0.0, v1=1.0):
    """Ścięty stożek (tworzące gładkie) od a (promień r0) do b (r1); uv1: u po obwodzie 0..1, v wzdłuż v0..v1 (naklejka)."""
    a, b = np.asarray(a, float), np.asarray(b, float); ax = nrm(b - a)
    p = nrm(np.cross(ax, UP if abs(ax[1]) < .9 else np.array([1., 0, 0]))); q = np.cross(ax, p)
    sl = (r0 - r1) / max(float(np.linalg.norm(b - a)), 1e-6)
    for k in range(seg):
        f0, f1 = 2 * math.pi * k / seg, 2 * math.pi * (k + 1) / seg
        d0 = p * math.cos(f0) + q * math.sin(f0); d1 = p * math.cos(f1) + q * math.sin(f1)
        pts = [a + d0 * r0, a + d1 * r0, b + d1 * r1, b + d0 * r1]
        ns = [nrm(d0 + ax * sl), nrm(d1 + ax * sl), nrm(d1 + ax * sl), nrm(d0 + ax * sl)]
        t_ = [nrm(np.cross(ax, d0))] * 4
        uv = [(k / seg * 2 * math.pi * r0, 0), ((k + 1) / seg * 2 * math.pi * r0, 0), ((k + 1) / seg * 2 * math.pi * r1, 1), (k / seg * 2 * math.pi * r1, 1)]
        u1_ = [(k / seg, v0), ((k + 1) / seg, v0), ((k + 1) / seg, v1), (k / seg, v1)] if uv1 else None
        S.tri_list(g, m, pts, ns, t_, uv, u1_, [0, 1, 2, 0, 2, 3])


def rura_sciezka(S, g, m, pts, rr, seg=12):
    """Rura o zmiennym promieniu wzdłuż łamanej (pierścienie połączone ścianami, bez szczelin na zgięciach)."""
    pts = [np.asarray(p, float) for p in pts]; n_ = len(pts); ref = None; ringi = []
    for i, p in enumerate(pts):
        T = nrm(pts[min(i + 1, n_ - 1)] - pts[max(i - 1, 0)])
        if ref is None: ref = nrm(np.cross(T, UP if abs(T[1]) < .9 else np.array([1., 0, 0])))
        N = nrm(ref - T * np.dot(ref, T)); B = np.cross(T, N); ref = N
        ringi.append([(p + (N * math.cos(2 * math.pi * k / seg) + B * math.sin(2 * math.pi * k / seg)) * rr[i],
                       N * math.cos(2 * math.pi * k / seg) + B * math.sin(2 * math.pi * k / seg), T) for k in range(seg)])
    for i in range(n_ - 1):
        for k in range(seg):
            k2 = (k + 1) % seg; A, Bq, C, D = ringi[i][k], ringi[i][k2], ringi[i + 1][k2], ringi[i + 1][k]
            S.tri_list(g, m, [A[0], Bq[0], C[0], D[0]], [A[1], Bq[1], C[1], D[1]], [A[2]] * 4,
                       [(k / seg, i * .05), ((k + 1) / seg, i * .05), ((k + 1) / seg, (i + 1) * .05), (k / seg, (i + 1) * .05)], None, [0, 1, 2, 0, 2, 3])


def brama_kuta(F, q, gl):
    """Kuta brama dwuskrzydłowa w prostokątnym otworze przejazdu (IMG_2810, 2816): łukowe zwieńczenie skrzydeł
    sięgające nadproża, pionowe pręty co 12 cm idące za łukiem, dolny pas kraty ukośnej (romby) do 1,05 m, ramy
    skrzydeł z płaskownika, poprzeczki, zawijasy pod łukiem."""
    S, g = F.S, F.g
    u0, v0, u1, v1 = q.bounds; c = (u0 + u1) / 2; r = (u1 - u0) / 2; vs = v1 - r
    P = lambda u, v: F.P(u, v, -gl)
    gora = lambda u: vs + math.sqrt(max(r * r - (u - c) ** 2, 0.0)) - .03
    M = "latarnia_czarna"
    for u in np.arange(u0 + .08, u1 - .05, .12):                        # pręty pionowe od pasa kraty do łuku
        S.rura(g, M, P(u, 1.08), P(u, gora(u)), .011, seg=5)
    for v in (v0 + .06, 1.05, 1.11, vs - .35):                          # poprzeczki
        S.rura(g, M, P(u0 + .02, v), P(u1 - .02, v), .022, seg=6)
    for u in (u0 + .025, c - .02, c + .02, u1 - .025):                  # ramy skrzydeł
        S.rura(g, M, P(u, v0), P(u, gora(u) if abs(u - c) > .1 else v1 - .03), .028, seg=6)
    prev = None
    for a_ in np.linspace(0, math.pi, 25):                              # łuk zwieńczenia
        p = P(c + (r - .03) * math.cos(a_), vs + (r - .03) * math.sin(a_))
        if prev is not None: S.rura(g, M, prev, p, .026, seg=6)
        prev = p
    from shapely.geometry import LineString as _LS
    ramka = box(u0 + .03, v0 + .08, u1 - .03, 1.04)                     # krata ukośna (romby)
    for k in np.arange(-(1.2), (u1 - u0) + 1.2, .2):
        for sgn in (1, -1):
            ln = _LS([(u0 + k, v0), (u0 + k + sgn * 1.2, v0 + 1.2)]).intersection(ramka)
            if ln.is_empty or ln.length < .05: continue
            (x0, y0_), (x1, y1_) = list(ln.coords)[0], list(ln.coords)[-1]
            S.rura(g, M, P(x0, y0_), P(x1, y1_), .01, seg=4)
    for k in range(10):                                                 # zawijasy (półkola) pod łukiem
        uu = u0 + .2 + k * (u1 - u0 - .4) / 9; prev = None
        for a_ in np.linspace(0, math.pi, 7):
            p = P(uu + .11 * math.cos(a_), vs - .35 + .14 * math.sin(a_))
            if prev is not None: S.rura(g, M, prev, p, .009, seg=4)
            prev = p
    S.box(g, M, P(c - .05, 1.3), F.t, UP, F.n, .1, .18, .06)             # zamek


def przejazd(F, q, gl=3.6):
    """Przejazd za bramą (IMG_2810: przez kratę widać ciemnoczerwone ściany, schody w głębi, kolorowe plakaty
    lodziarni): ościeże, ściany, sufit, posadzka z granitu, 6 stopni na tyle, plakaty na ścianie bocznej."""
    S, g = F.S, F.g
    u0, v0, u1, v1 = q.bounds
    F.osciez("mo_przejazd", q, gl)
    Lico(S, g, F.o - F.n * gl, F.t, F.n, F.L).tri("mo_przejazd", q)
    a, b = F.P(u0, .02, 0), F.P(u1, .02, 0)
    from pierzeja_wsch import plaski_wielokat as _pw
    _pw(S, g, "pl_granit_jasny", [a, b, b - F.n * gl, a - F.n * gl], UP)
    for k in range(6):                                                  # schody w głębi
        S.box(g, "pl_granit_jasny", F.P(u0 + .2, 0, -(gl - .3 * (6 - k))), F.t, UP, -F.n, u1 - u0 - .4, .17 * (k + 1), .3)
    Fb = Lico(S, g, F.o - F.n * .4 + F.t * u0, -F.n, F.t, gl)           # ściana boczna (lewa, patrząc w przejazd) z plakatami
    Fb.napis("mo_lody_plakaty", .6, 2.6, .9, 2.4, w=.02)


SWIATLA = []            # światła wnętrz Rynku: [x, y, z, moc, zasięg] (rynek_punkty.json „swiatla” → BraxBydgoszcz.Swiatla)
AKCJE = []              # punkty akcji Rynku (rynek_akcje.json → BraxBydgoszcz.Akcje): kupno, miejsce sprzedawcy


def kopiec(S, g, m, base, r, h, fala=0.0, seg=14):
    """Kopiec lodów w kuwecie (gelato): rura o promieniu malejącym ku górze, z lekkim przesunięciem osi (fala) — wygląda
    jak lody nakładane szpatułą; zamknięty u góry (promień ~0)."""
    prof = [(0, 1.0), (.18, 1.04), (.4, .96), (.6, .82), (.78, .6), (.92, .32), (1.0, .02)]
    a = np.asarray(base, float); off = np.array([math.cos(fala), 0, math.sin(fala)]) * r * .18
    pts = [a + UP * (h * f) + off * math.sin(f * math.pi) for f, _ in prof]
    rura_sciezka(S, g, m, pts, [r * k for _, k in prof], seg=seg)


def portal_lody(F, u0, u1, H=3.5):
    """Lodziarnia „Lody” przy bramie (IMG_2810, 2816; w spisie firm: lodziarnia, Stary Rynek 7) — DZIAŁAJĄCY punkt sprzedaży
    przez okienko (właściciel 2.12 00:16–00:24: „gdzie okienko, gdzie pomieszczenie, kto robi lody… to ma działać”):
    mahoniowy portal z kolumnami i złoconymi kapitelami, czarna owalna tablica „Lody / rzemieślnicze”, obraz z deserami.
    Okienko OTWARTE: dwie okiennice z plakatem lodów (zamknięte = to, co na zdjęciu) odchylone na ulicę, lada z mahoniu
    na wspornikach. Za okienkiem pracownia: witryna gelato z gięta szybą i podświetleniem, 10 smaków w kuwetach
    (kopce lodów z etykietami), za nią miejsce sprzedawcy, z tyłu blat ze stali z maszyną do lodów włoskich, frizer do
    lodów rzemieślniczych, cennik, lampa. W grze: punkt „KUP LODY” przed ladą i miejsce sprzedawcy (rynek_akcje.json)."""
    S, g = F.S, F.g; W = u1 - u0; c = (u0 + u1) / 2
    ok = box(u0 + .17, .98, u1 - .17, 1.8)                                                   # okienko sprzedaży
    S.box(g, "mo_drewno_czerw", F.P(u0, 0, .06), F.t, UP, -F.n, W, H, .31, bez=("-z", "+z"))
    B = Lico(S, g, F.o + F.n * .06, F.t, F.n, F.L)
    B.sciana("mo_drewno_czerw", 0, H, [ok], u0=u0, u1=u1)
    B.osciez("mo_drewno_czerw", ok, .31)
    B.relief("mo_drewno_ciemne", box(u0, 0, u1, .28), .03)                                   # cokół
    B.relief("mo_drewno_czerw", box(u0 - .04, H - .3, u1 + .04, H), .1)                       # belkowanie
    B.relief("mo_zloto", box(u0 - .04, H - .32, u1 + .04, H - .29), .11)
    for u in (u0 + .1, u1 - .1):                                                              # kolumny
        S.rura(g, "mo_drewno_czerw", B.P(u, .38, .08), B.P(u, H - .5, .08), .065, seg=12)
        for v, r_, h_ in ((.28, .09, .1), (H - .5, .085, .08), (H - .42, .1, .1)):
            S.rura(g, "mo_zloto", B.P(u, v, .08), B.P(u, v + h_, .08), r_, seg=12, kapsle=True)
    ow = affinity.scale(Point(c, H - .72).buffer(1.0, 32), (W - .42) / 2, .3)                # owalna tablica
    B.relief("mo_czarny_lak", ow, .05); B.relief("mo_zloto", ow.difference(ow.buffer(-.035)), .02, w0=.05)
    SZ.litery(B, "Lody", c - .38, c + .38, H - .78, H - .5, "mo_litery_zlote", d=.02, w0=.05, font="kursywa")
    SZ.litery(B, "rzemieślnicze", c - .3, c + .3, H - .92, H - .83, "mo_litery_zlote", d=.012, w0=.05, font="kursywa")
    q = box(u0 + .26, 2.04, u1 - .26, 2.5)                                                   # obraz z deserami
    B.relief("mo_zloto", q.buffer(.05, join_style=2).difference(q), .04); B.napis("mo_lody_obraz", u0 + .26, u1 - .26, 2.04, 2.5, w=.012)
    B.relief("mo_drewno_ciemne", ok.buffer(.05, join_style=2).difference(ok), .03)            # rama okienka
    SZ.litery(B, "OTWARTE", c - .3, c + .3, 1.88, 1.96, "mo_litery_zlote", d=.01, font="sans")
    q = box(u0 + .26, .38, u1 - .26, .86)                                                    # dolna płycina
    B.relief("mo_drewno_czerw", q.difference(q.buffer(-.07, join_style=2)), .03)
    # lada na ulicę (blat z mahoniu na wspornikach)
    S.box(g, "mo_drewno_ciemne", F.P(u0 + .12, .95, .42), F.t, UP, -F.n, W - .24, .06, .62)
    for u in (u0 + .3, u1 - .36):
        for k in range(3): S.box(g, "mo_drewno_czerw", F.P(u, .95 - .1 * (k + 1), .42 - .1 * k), F.t, UP, -F.n, .06, .1, .34 - .1 * k)
    # okiennice otwarte na ulicę (odchylone o 100°): od ulicy (gdy zamknięte) plakat lodów — po otwarciu widać go z boku;
    # od środka (po otwarciu widać z przodu) karta smaków z cenami
    wo, vo0, vo1 = (ok.bounds[2] - ok.bounds[0]) / 2, 1.03, 1.8
    for zawias, znak, karta in ((ok.bounds[0], 1.0, "mo_lody_karta1"), (ok.bounds[2], -1.0, "mo_lody_karta2")):
        kier = F.t * znak * math.cos(math.radians(100)) + F.n * math.sin(math.radians(100))   # kierunek skrzydła od zawiasu
        bok_ = nrm(np.cross(UP, kier))
        o_ = B.P(zawias, 0, .02)
        S.box(g, "mo_drewno_czerw", o_ + UP * vo0 - bok_ * .0175, kier, UP, bok_, wo, vo1 - vo0, .035, bez=())
        for nn in (bok_, -bok_):
            t_ = nrm(np.cross(nn, UP)); oo = o_ if np.dot(t_, kier) > 0 else o_ + kier * wo
            Lf = Lico(S, g, oo + nn * .0185, t_, nn, wo)
            if np.dot(nn, F.t * znak) > 0:                                                    # strona wewnętrzna: karta
                Lf.napis(karta, .05, wo - .05, vo0 + .05, vo1 - .05, w=.002)
                Lf.relief("mo_zloto", box(.03, vo0 + .03, wo - .03, vo1 - .03).difference(box(.05, vo0 + .05, wo - .05, vo1 - .05)), .008)
                uk = wo - .06 if oo is not o_ else .06                                            # gałka przy wolnym końcu
                S.rura(g, "mo_zloto", Lf.P(uk, 1.4, 0), Lf.P(uk, 1.4, .04), .012, seg=6, kapsle=True)
            else:                                                                              # strona uliczna: plakat
                Lf.napis("mo_lody_foto", .06, wo - .06, vo0 + .08, vo1 - .08, w=.002)
                Lf.relief("mo_zloto", box(.04, vo0 + .06, wo - .04, vo1 - .06).difference(box(.06, vo0 + .08, wo - .06, vo1 - .08)), .008)
                uz = .0 if oo is o_ else wo - .18
                for v in (vo0 + .12, vo1 - .14):                                               # zawiasy pasowe
                    Lf.relief("mo_czarny_lak", box(uz, v, uz + .18, v + .03), .006)
    # szyba przesuwna zsunięta na lewy bok okienka (od środka)
    _sz = box(ok.bounds[0] + .02, 1.0, ok.bounds[0] + .4, 1.78)
    for kk in (1, -1): Lico(S, g, B.o - B.n * .27, B.t, B.n, B.L).tri("mo_szyba_lodziarnia", _sz, kier=kk)
    # ---- pracownia lodów za okienkiem (1,5 × 1,85 m, wys. 2,7 m)
    R0, R1, Dg, Hr = u0 + .02, u1 - .02, 1.85, 2.7
    P_ = lambda u, v, w: F.P(u, v, -w)
    from pierzeja_wsch import plaski_wielokat as _pw
    _pw(S, g, "mo_lodziarnia_kafle", [P_(R0, 0, Dg), P_(R1, 0, Dg), P_(R1, Hr, Dg), P_(R0, Hr, Dg)], F.n)                  # tył
    _pw(S, g, "mo_lodziarnia_kafle", [P_(R0, 0, .25), P_(R0, 0, Dg), P_(R0, Hr, Dg), P_(R0, Hr, .25)], F.t)                # bok lewy
    _pw(S, g, "mo_lodziarnia_kafle", [P_(R1, 0, .25), P_(R1, 0, Dg), P_(R1, Hr, Dg), P_(R1, Hr, .25)], -F.t)               # bok prawy
    _pw(S, g, "pl_granit_jasny", [P_(R0, .01, .25), P_(R1, .01, .25), P_(R1, .01, Dg), P_(R0, .01, Dg)], UP)              # podłoga
    _pw(S, g, "mo_lodziarnia_sufit", [P_(R0, Hr, .25), P_(R1, Hr, .25), P_(R1, Hr, Dg), P_(R0, Hr, Dg)], -UP)           # sufit
    for w_ in (.55, 1.35):                                                                                                # dwie lampy
        _pw(S, g, "mo_lampa", [P_(c - .4, Hr - .02, w_), P_(c + .4, Hr - .02, w_), P_(c + .4, Hr - .02, w_ + .22), P_(c - .4, Hr - .02, w_ + .22)], -UP)
    Lico(S, g, F.o - F.n * (Dg - .01), F.t, F.n, F.L).napis("mo_lody_menu", c - .68, c + .68, 1.56, 2.28, w=0)             # cennik
    # witryna gelato: korpus, wanna ze stali, 2 × 5 kuwet z kopcami, etykiety, gięta szyba, półka, podświetlenie
    S.box(g, "mo_chlodziarka", P_(R0 + .03, 0, .27), F.t, UP, -F.n, R1 - R0 - .06, .92, .62)
    S.box(g, "stal", P_(R0 + .03, .92, .27), F.t, UP, -F.n, R1 - R0 - .06, .04, .62)
    S.box(g, "mo_rama_grafit", P_(R0 + .03, .06, .262), F.t, UP, -F.n, R1 - R0 - .06, .1, .01)                     # kratka wentylacji
    smaki = [("mo_lody_sm", "śmietankowe"), ("mo_lody_cz", "czekoladowe"), ("mo_lody_tr", "truskawkowe"), ("mo_lody_pi", "pistacjowe"),
             ("mo_lody_ma", "mango"), ("mo_lody_ja", "jagodowe"), ("mo_lody_cy", "cytrynowe"), ("mo_lody_ml", "malinowe"),
             ("mo_lody_ka", "słony karmel"), ("mo_lody_st", "stracciatella")]
    n_k = 5; kw = (R1 - R0 - .14) / n_k
    for r in range(2):
        for k in range(n_k):
            uu = R0 + .07 + kw * (k + .5); ww = .4 + r * .25; m_ = smaki[r * n_k + k][0]
            S.box(g, "stal", P_(uu - kw / 2 + .01, .9, ww - .11), F.t, UP, -F.n, kw - .02, .07, .22)
            kopiec(S, g, m_, P_(uu, .965, ww), min(kw / 2 - .015, .112), .13 + .015 * ((k + r) % 3), fala=k * 1.3 + r)
            if m_ == "mo_lody_st":                                                                  # kawałki czekolady
                for j in range(9):
                    p_ = P_(uu + .05 * math.cos(j * 2.4), .99 + .01 * (j % 4), ww + .05 * math.sin(j * 2.4))
                    S.box(g, "mo_lody_cz", p_, F.t, UP, -F.n, .014, .01, .012)
            if m_ in ("mo_lody_tr", "mo_lody_ml", "mo_lody_ja", "mo_lody_ma", "mo_lody_cy", "mo_lody_pi"):   # owoc na kopcu
                S.rura(g, m_, P_(uu + .02, 1.04, ww - .02), P_(uu + .02, 1.075, ww - .02), .022, seg=8, kapsle=True)
            et = P_(uu - .045, .99, ww - .1)                                                       # etykieta smaku
            S.box(g, "pw_bialy", et, F.t, UP, -F.n, .09, .055, .004)
            S.box(g, m_, et + UP * .043 - F.n * .0045, F.t, UP, -F.n, .09, .012, .002)
    for i in range(6):                                                                                 # gięta szyba
        a0, a1 = math.radians(90 * i / 6), math.radians(90 * (i + 1) / 6)
        A = lambda a, u: P_(u, .96 + .4 * math.sin(a), .64 - .37 * math.cos(a))
        quad = [A(a0, R0 + .05), A(a0, R1 - .05), A(a1, R1 - .05), A(a1, R0 + .05)]
        nn = F.n * math.cos((a0 + a1) / 2) + UP * math.sin((a0 + a1) / 2)
        _pw(S, g, "mo_szyba_lodziarnia", quad, nn); _pw(S, g, "mo_szyba_lodziarnia", quad[::-1], -nn)
    S.box(g, "stal", P_(R0 + .03, 1.36, .62), F.t, UP, -F.n, R1 - R0 - .06, .025, .24)                             # półka sprzedawcy
    _pw(S, g, "mo_lampa", [P_(R0 + .06, 1.355, .63), P_(R1 - .06, 1.355, .63), P_(R1 - .06, 1.355, .7), P_(R0 + .06, 1.355, .7)], -UP)
    for u in (R0 + .04, R1 - .07):                                                                       # boczne szyby witryny
        _pw(S, g, "mo_szyba_lodziarnia", [P_(u + .015, .96, .27), P_(u + .015, .96, .64), P_(u + .015, 1.36, .64), P_(u + .015, 1.36, .62)], F.t)
    # na półce: rożki w stojaku, kubki, szpatułki, kasa
    for k in range(5):
        tip = P_(R1 - .14 - k * .075, 1.39, .72); stozek(S, g, "mo_wafel_brzeg", tip, tip + UP * .15, .008, .032, seg=8)
    for k in range(4): S.rura(g, "pw_bialy", P_(R0 + .12, 1.385 + k * .02, .72), P_(R0 + .12, 1.405 + k * .02, .72), .04 - k * .001, seg=10)
    S.rura(g, "stal", P_(R0 + .3, 1.385, .73), P_(R0 + .3, 1.5, .73), .045, seg=10)
    for k in range(3): S.rura(g, "stal", P_(R0 + .28 + k * .03, 1.42, .73), P_(R0 + .27 + k * .05, 1.62, .73), .007, seg=4)
    S.box(g, "mo_rama_grafit", P_(c - .05, 1.385, .66), F.t, UP, -F.n, .26, .13, .2)                                # kasa
    S.box(g, "mo_czarny_lak", P_(c - .02, 1.52, .7), F.t, UP, -F.n, .2, .1, .015)
    # tył pracowni: blat ze stali z maszyną do lodów włoskich, obok frizer do lodów rzemieślniczych, zlew
    S.box(g, "stal", P_(R0, 0, Dg - .46), F.t, UP, -F.n, c - R0, .9, .46)
    mx = P_(R0 + .08, .9, Dg - .42)                                                                       # maszyna (lody włoskie)
    S.box(g, "stal", mx, F.t, UP, -F.n, .5, .62, .4)
    S.box(g, "mo_rama_grafit", mx + UP * .32 + F.n * .002, F.t, UP, F.n, .5, .22, .002)
    for k in range(3):
        d_ = mx + F.t * (.12 + k * .13) + UP * .3 + F.n * .03
        S.rura(g, "stal", d_, d_ - UP * .07, .02, seg=8, kapsle=True)
        S.box(g, "mo_czarny_lak", d_ + UP * .02 + F.n * .01 - F.t * .01, F.t, UP, F.n, .02, .12, .02)
    S.box(g, "stal", mx + F.n * .1 + UP * .1, F.t, UP, -F.n, .5, .02, .12)                                # ociekacz
    S.box(g, "mo_rama_grafit", P_(c - .3, .9, Dg - .3), F.t, UP, -F.n, .2, .015, .2)                          # zlew
    fz = P_(c + .04, 0, Dg - .5)                                                                           # frizer
    S.box(g, "stal", fz, F.t, UP, -F.n, R1 - c - .08, 1.12, .48)
    dr = fz + F.t * ((R1 - c - .08) / 2) + UP * .72 + F.n * .002
    S.rura(g, "mo_rama_grafit", dr, dr + F.n * .03, .15, seg=16, kapsle=True)
    S.rura(g, "mo_szyba_lodziarnia", dr + F.n * .03, dr + F.n * .035, .12, seg=16, kapsle=True)
    S.box(g, "stal", dr - UP * .3 - F.t * .1 + F.n * .002, F.t, UP, F.n, .2, .04, .16)                        # rynna wylotu
    S.box(g, "mo_czarny_lak", fz + UP * .98 + F.n * .003 + F.t * .06, F.t, UP, F.n, R1 - c - .2, .08, .002)   # panel
    sw = P_(c, Hr - .2, 1.0); SWIATLA.append([round(float(sw[0]), 2), round(float(sw[1]), 2), round(float(sw[2]), 2), 1.3, 3.0])   # ciepłe światło pracowni
    # w grze (BraxPunktAkcji): klient przed ladą, sprzedawca za witryną twarzą do okienka
    kl, sp = F.P(c, 0, 1.0), P_(c, 0, 1.12)
    AKCJE.append({"id": "lody_kup", "etykieta": "KUP LODY",
                  "odpowiedz": "Sprzedawca: Dzień dobry! Gałka 7 zł, pistacjowe i słony karmel 8 zł, wafel +1 zł, kubek +1 zł. Mamy "
                               "śmietankowe, czekoladowe, truskawkowe, pistacjowe, mango, jagodowe, cytrynowe, malinowe, słony karmel i stracciatellę. Co podać?",
                  "x": round(float(kl[0]), 2), "y": round(float(kl[1]), 2), "z": round(float(kl[2]), 2), "promien": 1.6, "mowca": "lody_sprzedawca"})
    AKCJE.append({"id": "lody_sprzedawca", "etykieta": "MIEJSCE SPRZEDAWCY", "odpowiedz": "Za witryną lodziarni na Starym Rynku 7 — tu stoi sprzedawca.",
                  "x": round(float(sp[0]), 2), "y": round(float(sp[1]), 2), "z": round(float(sp[2]), 2), "promien": .7,
                  "kier_x": round(float(F.n[0]), 4), "kier_z": round(float(F.n[2]), 4)})


def rozek(S, g, tip, ax, side):
    """Rzeźba rożka z lodem na ścianie (IMG_2810, 2816): wafel 0,8 m w kratkę, nad nim spirala lodów śmietankowych
    (gruba rura po stożkowej linii śrubowej, 3,5 zwoju) z zawiniętym czubkiem; wspornik do muru."""
    tip, ax, side = np.asarray(tip, float), nrm(np.asarray(ax, float)), nrm(np.asarray(side, float))
    rim = tip + ax * .8
    stozek(S, g, "mo_wafel", tip, rim, .02, .2, seg=20, uv1=True)
    stozek(S, g, "mo_wafel_brzeg", rim, rim + ax * .06, .2, .22, seg=20)
    p_ = nrm(np.cross(ax, side)); q_ = np.cross(ax, p_)
    N = 120; sc = []; rr = []
    for i in range(N + 1):
        t = i / N; ang = t * 2 * math.pi * 3.5
        R = .2 * (1 - t) ** .85 + .015; h = .1 + .5 * t
        sc.append(rim + ax * h + (p_ * math.cos(ang) + q_ * math.sin(ang)) * R); rr.append(.09 * (1 - .7 * t) + .018)
    sc.append(sc[-1] + ax * .06 + side * .04); rr.append(.012)
    rura_sciezka(S, g, "mo_lody_krem", sc, rr, seg=14)
    S.rura(g, "mo_lody_krem", rim + ax * .02, rim + ax * .2, .2, seg=16, kapsle=True)


def donica_biala(S, g, F, u, w, R_):
    """Biała donica z włókna (IMG_2810): kwadratowa, zwężana ku dołowi 0,42 → 0,56 m, wys. 0,5 m, niska zieleń."""
    import pierzeja_zach as PZ
    c = F.P(u, 0, w); t, n = F.t, F.n
    for a0, a1 in ((.21, .28),):
        lo = [c + (t * sx + n * sz) * a0 for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        hi = [c + (t * sx + n * sz) * a1 + UP * .5 for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for k in range(4):
        k2 = (k + 1) % 4; mid = (lo[k] + lo[k2] + hi[k] + hi[k2]) / 4
        plaski_wielokat(S, g, "mo_donica_biala", [lo[k], lo[k2], hi[k2], hi[k]], nrm(mid - c - UP * mid[1]))
    plaski_wielokat(S, g, "pz_kora", [h - UP * .04 for h in hi], UP)
    for k in range(4):
        p = c + UP * .46 + t * R_.uniform(-.15, .15) + n * R_.uniform(-.15, .15)
        PZ.karty(S, g, R_.choice(["pz_ros_jalowiec", "pw_trawa_ozd"]), p, R_.uniform(.25, .4), R_.uniform(.2, .32), 2, R_.uniform(0, 3))


def sr7_mostowa(F, k_nr):
    """Bok Starego Rynku 7 od Mostowej (IMG_2787, 2809–2815): narożny pawilon (u 0–4,6, z boniowanymi lizenami i parą
    okien łukowych na III p.), niższy środek w 5 osiach (I p. naczółki trójkątne, II p. gzymsy, małe okna attyki),
    wieżyczka (u 18,4–23) z boniowanymi lizenami, oknem sklepu pod łukiem na granitowym cokole i parą okien łukowych,
    niska część z bramą przejazdową (krata) i budką z lodami. Parter środka i pawilonu: okna kawiarni (ogród zimowy na końcu)."""
    L = F.L; S, g = F.S, F.g
    mid = [4.6 + 1.38 + i * 2.76 for i in range(5)]
    otw = {0: [box(1.15, .5, 3.65, 3.6), box(1.85, 5.2, 2.75, 7.0), box(1.85, 8.3, 2.75, 9.9), luk(1.95, 11.3, .27, 12.53), luk(2.65, 11.3, .27, 12.53)],
           1: [box(u - .9, .5, u + .9, 3.6) for u in mid] + [box(u - .55, 5.2, u + .55, 7.0) for u in mid] + [box(u - .55, 8.3, u + .55, 9.9) for u in mid]
              + [box(u - .4, 11.0, u + .4, 11.75) for u in mid],
           2: [luk(20.7, .9, 1.0, 2.9), box(20.15, 5.2, 21.25, 7.0), box(20.15, 8.3, 21.25, 9.9), luk(20.35, 11.3, .27, 12.53), luk(21.05, 11.3, .27, 12.53)],
           3: [box(L - 4.4, 0.0, L - .05, 3.5), box(L - 4.7, 5.2, L - 3.6, 7.0), box(L - 4.7, 8.3, L - 3.6, 9.7)]}
    for i, (u0, u1, hh) in enumerate(SR7_ODC):
        u1 = min(u1, L)
        F.sciana("cokol4", 0, .3, otw[i], u0=u0, u1=u1); F.sciana("pn_sr7", .3, hh, otw[i], u0=u0, u1=u1)
    # pawilon narożny
    q = otw[0][0]; F.okno(q, k_nr, gl=.3, mat_ramy="pn_witryna_braz", slupki=[2.4], rygle=[2.9]); k_nr += 1
    k_nr = okno(F, k_nr, 2.3, 5.2, 7.0, .9, opaska="pw_bialy", parapet="pw_bialy", nad="trojkat")
    k_nr = okno(F, k_nr, 2.3, 8.3, 9.9, .9, opaska="pw_bialy", parapet="pw_bialy", nad="gzyms")
    for q in otw[0][3:]: F.okno(q, k_nr, gl=.2, slupki=[], rygle=[12.53]); k_nr += 1; F.relief("pw_bialy", q.buffer(.09).difference(q).difference(box(-1, -1, L + 1, 11.3)), .05)
    rusta(F, 0, .95, .3, 13.4); rusta(F, 3.85, 4.6, .3, 13.4)
    # środek
    for q in otw[1][:5]: F.okno(q, k_nr, gl=.3, mat_ramy="pn_witryna_braz", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[2.9]); k_nr += 1
    k_nr = okna(F, dict(us=mid, v0=5.2, v1=7.0, w=1.1, opaska="pw_bialy", parapet="pw_bialy", nad="trojkat"), k_nr)
    k_nr = okna(F, dict(us=mid, v0=8.3, v1=9.9, w=1.1, opaska="pw_bialy", parapet="pw_bialy", nad="gzyms"), k_nr)
    k_nr = okna(F, dict(us=mid, v0=11.0, v1=11.75, w=.8, slupki=1, opaska="pw_bialy"), k_nr)
    F.gzyms("pw_bialy", 4.6, 18.4, 10.6, [(.06, .05), (.1, .1)])
    # wieżyczka
    q = otw[2][0]; F.okno(q, k_nr, gl=.25, mat_ramy="pw_rama_braz", slupki=[20.2, 21.2], rygle=[2.1]); k_nr += 1
    F.S.box(g, "mo_roleta", F.P(19.82, .9, -.12), F.t, UP, F.n, 1.76, 1.15, .03)
    F.relief("pl_granit_jasny", box(18.4, 0, 23.0, .9).difference(q), .08)
    F.relief("pw_bialy", q.buffer(.16).difference(q).difference(box(-1, -1, L + 1, .9)), .05)
    k_nr = okno(F, k_nr, 20.7, 5.2, 7.0, 1.1, opaska="pw_bialy", parapet="pw_bialy", nad="gzyms")
    F.relief("pw_bialy", box(20.0, 7.5, 21.4, 7.75), .06)
    k_nr = okno(F, k_nr, 20.7, 8.3, 9.9, 1.1, opaska="pw_bialy", parapet="pw_bialy", nad="gzyms")
    for q in otw[2][3:]: F.okno(q, k_nr, gl=.2, slupki=[], rygle=[12.53]); k_nr += 1; F.relief("pw_bialy", q.buffer(.09).difference(q).difference(box(-1, -1, L + 1, 11.3)), .05)
    rusta(F, 18.4, 19.1, .9, 14.0); rusta(F, 22.3, 23.0, .9, 14.0)
    # niska część (IMG_2810, 2816): prostokątny otwór przejazdu pod gładkim nadprożem, w nim kuta brama i portal lodziarni,
    # jedna oś okien nad lewą częścią bramy, rożek z lodem na murze przy sąsiedniej kamienicy
    import random as _rnd
    q = otw[3][0]; qb = box(L - 4.4, 0.0, L - 1.55, 3.5)
    przejazd(F, qb, 3.6)
    F.osciez("pn_sr7", box(L - 1.55, 0, L - .05, 3.5), .32)
    brama_kuta(F, qb, .3)
    F.relief("pn_sr7", box(L - 4.55, 3.5, L, 3.62), .04)                                   # nadproże
    portal_lody(F, L - 1.55, L - .05)
    F.relief("pw_bialy", box(L - 5.6, 1.5, L - 5.15, 1.85), .02)                             # tablica przy bramie
    k_nr = okno(F, k_nr, L - 4.15, 5.2, 7.0, 1.1, opaska="pw_bialy", parapet="pw_bialy", nad="trojkat")
    k_nr = okno(F, k_nr, L - 4.15, 8.3, 9.7, 1.1, opaska="pw_bialy", parapet="pw_bialy")
    rozek(S, g, F.P(L + .25, 2.35, .3), UP * .82 + F.t * .38 + F.n * .42, F.t)
    S.rura(g, "latarnia_czarna", F.P(L + .3, 2.75, 0), F.P(L + .38, 2.75, .32), .02, seg=5)
    R_ = _rnd.Random(28)
    donica_biala(S, g, F, L - 1.65, .42, R_); donica_biala(S, g, F, L + .55, .42, R_)
    for u0, u1, hh in SR7_ODC:
        u1 = min(u1, L); F.gzyms("pw_bialy", u0, u1, 4.9, [(.08, .05), (.12, .12)])
        F.gzyms("pw_bialy", u0, u1, 7.85, [(.06, .05)])
        if hh > 14: continue
        Fz = Lico(S, g, F.o + F.t * u0, F.t, F.n, u1 - u0); gzyms_glowny(Fz, hh - 1.0, "pw_bialy", zabki=hh > 12.5)
    for u0, u1 in ((0, 4.6), (18.4, 23.0)):
        Fz = Lico(S, g, F.o + F.t * u0, F.t, F.n, u1 - u0); gzyms_glowny(Fz, 14.1, "pw_bialy")
    return k_nr


# ---------------------------------------------------------------- Farna (IMG_2772–2776)
def fala(L, v=4.3, a=.2, okres=1.7):
    return [(u, v + a * math.sin(u * 2 * math.pi / okres)) for u in np.linspace(0, L, max(8, int(L * 6)))]


def f2_sciana(F, otw, Hh):
    """Różowe piętra nad jasnym parterem z falistą granicą (IMG_2775)."""
    L = F.L; dol = Polygon([(0, 0)] + fala(L) + [(L, 0)]).buffer(0)
    W = unary_union(otw) if otw else Polygon()
    uv1 = lambda u, v: (u / max(L, 1e-3), v / Hh)
    F.tri("cokol4", box(0, 0, L, .45).difference(W), uv1=uv1)
    F.tri("pn_f2_parter", dol.difference(box(0, 0, L, .45)).difference(W), uv1=uv1)
    F.tri("pn_f2", box(0, 0, L, Hh).difference(dol).difference(W), uv1=uv1)


def f2_front(F, k_nr):
    L, Hh = F.L, H["f2"]; c = L / 2; us = [c - 5.1, c - 2.55, c, c + 2.55, c + 5.1]
    g = [box(u - .58, 1.0, u + .58, 2.9) for u in (c - 4.6, c - 2.4, c + 2.4, c + 4.6)]
    dz = luk(c, .15, .65, 2.45)
    o1 = [box(u - .57, 5.1, u + .57, 7.2) for u in us]; o2 = [box(u - .57, 8.2, u + .57, 9.9) for u in us]
    f2_sciana(F, g + [dz] + o1 + o2, Hh)
    for u in us: F.relief("pn_f2_parter", box(u - .85, 4.75, u + .85, 10.4).difference(unary_union(o1 + o2).buffer(.13, join_style=2)), .03)   # jasne pasy wokół osi
    for q in g:
        F.okno(q, k_nr, gl=.2, slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .55]); k_nr += 1
        obram(F, q, "pw_bialy", .13, .05)
        F.S.box(F.g, "pw_bialy", F.P(q.bounds[0] - .2, q.bounds[1] - .1, 0), F.t, UP, F.n, q.bounds[2] - q.bounds[0] + .4, .1, .12, bez=("-z",))
    F.drzwi(dz, "pn_witryna_braz", gl=.3, szklo=box(c - .4, 1.4, c + .4, 2.6), k_nr=k_nr); k_nr += 1
    F.relief("pw_bialy", dz.buffer(.18).difference(dz).difference(box(-1, -1, L + 1, .15)), .08)
    kart = Polygon([(c - 1.25, 3.2), (c - .8, 3.15), (c - .45, 3.55), (c, 3.35), (c + .45, 3.55), (c + .8, 3.15), (c + 1.25, 3.2),
                    (c + 1.0, 3.9), (c + .55, 4.3), (c, 4.55), (c - .55, 4.3), (c - 1.0, 3.9)]).buffer(0)
    F.relief("pw_bialy", kart, .1); F.relief("pw_bialy", Point(c, 3.85).buffer(.42, 16).difference(Point(c, 3.85).buffer(.3)), .16)   # rokokowy kartusz
    k_nr = okna(F, dict(us=us, v0=5.1, v1=7.2, w=1.14, opaska="pw_bialy", parapet="pw_bialy"), k_nr)
    k_nr = okna(F, dict(us=us, v0=8.2, v1=9.9, w=1.14, opaska="pw_bialy", parapet="pw_bialy"), k_nr)
    for i in range(4):                                                  # fryz z wicią między oknami II p.
        m = (us[i] + us[i + 1]) / 2
        for k in range(6): F.relief("pw_bialy", Point(m - .75 + .3 * k, 10.35 + .08 * math.sin(k * 1.6)).buffer(.07, 6), .03)
    F.gzyms("pw_bialy", 0, L, 10.75, [(.1, .06), (.14, .16), (.2, .3)]); F.gzyms("pn_f2", 0, L, Hh - .25, [(.05, .25)])
    return k_nr


def f2_zaulek(F, k_nr):
    """Bok od uliczki (IMG_2779): różowa gładka ściana nad jasnym parterem z falą, jasna lizena przy narożniku (u = 0),
    małe okna tylko w głębi."""
    L, Hh = F.L, H["f2"]
    o = [box(L - 1.9, a, L - 1.2, b) for (a, b) in ((1.2, 2.4), (5.6, 6.8), (8.6, 9.6))]
    f2_sciana(F, o, Hh)
    for q in o:
        F.okno(q, k_nr, gl=.15, slupki=[], rygle=[]); k_nr += 1; obram(F, q, "pw_bialy", .1, .03)
    F.relief("pn_f2_parter", box(0, 4.0, .5, 10.7), .04)
    F.gzyms("pw_bialy", 0, L, 10.75, [(.1, .06), (.14, .16), (.2, .3)])
    return k_nr


def kamienica_farna(F, k_nr, k):
    """F4 / F6 / F8 (IMG_2772–2776): parter boniowany z lokalem i drzwiami na schodkach, piętra w osiach."""
    L, Hh = F.L, H[k]; mat = MAT[k]
    if k == "f4":
        us = [1.3, 3.45, 5.6]; rz = [(5.1, 7.1, "gzyms"), (8.2, 9.9, "gzyms")]
        lok = [box(.4, .6, 3.3, 3.3)]; dz = [box(3.9, .5, 5.2, 3.3)]
    elif k == "f6":
        us = [1.5, 4.2, 6.9]; rz = [(5.2, 7.3, "trojkat"), (8.5, 10.4, "segment"), (11.3, 12.2, None)]
        lok = [box(.7, .9, 2.3, 3.2), box(6.1, .9, 7.7, 3.2)]; dz = [box(3.6, .5, 4.8, 3.4)]
    else:
        us = [1.5, 4.5, 7.6, 10.6]; rz = [(5.0, 7.0, "gzyms"), (8.1, 9.9, None)]
        lok = [box(u - .6, .9, u + .6, 3.0) for u in (1.5, 7.6, 10.6)]; dz = [box(3.9, .5, 5.1, 3.4)]
    o = [box(u - .55, a, u + .55, b) for u in us for (a, b, _) in rz]
    otw = lok + dz + o
    F.sciana("cokol4", 0, .5, otw); F.sciana(mat, .5, Hh, otw)
    boniowanie(F, mat, .55, 4.3, lok + dz, krok=.45, d=.035)
    for q in lok:
        F.okno(q, k_nr, gl=.2, mat_ramy="pn_rama_ciemna" if k == "f4" else "pcv", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .55]); k_nr += 1
    for q in dz:
        F.drzwi(q, "pn_witryna_braz", gl=.4, szklo=box(q.bounds[0] + .15, 1.6, q.bounds[2] - .15, q.bounds[3] - .3), k_nr=k_nr); k_nr += 1
        for s_ in range(3): F.S.box(F.g, "pl_granit_jasny", F.P(q.bounds[0] - .1, 0, 0), F.t, UP, F.n, q.bounds[2] - q.bounds[0] + .2, .17 * (s_ + 1), .9 - .3 * s_)
    if k == "f4": SZ.szyld(F, "pn_szyld_antyki", .4, 4.6, 3.55, 4.3)
    F.gzyms("pw_bialy", 0, L, 4.4, [(.1, .06), (.14, .14)])
    for (a, b, nad) in rz: k_nr = okna(F, dict(us=us, v0=a, v1=b, w=1.1, opaska="pw_bialy", parapet="pw_bialy", nad=nad), k_nr)
    for (a, b, _) in rz[1:]: F.gzyms("pw_bialy", 0, L, a - .45, [(.06, .05), (.1, .1)])
    gzyms_glowny(F, Hh - 1.05, "pw_bialy", zabki=k != "f8")
    return k_nr


def czas_bydgoski(S, g="pierzeja_pn_zegar"):
    """Rzeźba-zegar „Czas bydgoski” (IMG_2780–2781): czarny słup 0,65 × 0,4 × 2,8 m z tarczą od zachodu i smukły łuk
    z dwóch płaskowników od wierzchołka słupa do ziemi (na południe), czarna płyta u podstawy."""
    x, z = ZEGAR; c = np.array([x, .12, z]); W_ = np.array([-1., 0, 0]); Sd = np.array([0, 0, -1.])
    S.box(g, "latarnia_czarna", c - Sd * .325 - W_ * .2, Sd, UP, W_, .65, 2.8, .4)
    Lico(S, g, c - Sd * .325 + W_ * .2, Sd, W_, .65).napis("pn_zegar", .05, .6, 2.0, 2.55, w=.01)
    prev = None
    for a in np.linspace(0, math.pi / 2, 12):
        p = c + Sd * (.3 + 2.2 * math.sin(a)) + UP * (2.8 * math.cos(a))
        if prev is not None:
            for dw in (-.12, .12): S.rura(g, "stal", prev + W_ * dw, p + W_ * dw, .035, seg=5)
        prev = p
    S.box(g, "latarnia_czarna", c - Sd * .6 - W_ * .45 - UP * .1, Sd, UP, W_, 3.3, .1, .9)


def reszta_scian(S, g, P, lica_tu, Hh, k_nr, sas_pn, inne, mat="pn_oficyna", okna=True, gz=None, kordon=None, mat_gz=None):
    """Pozostałe ściany obrysu (podwórza, uskoki): tynk z oknami w rzędach. Przy kamienicach pierzei tylko część ponad
    sąsiadem (bez okien), przy innych budynkach ściana ślepa."""
    Q = orient(P, 1.0); pts = list(Q.exterior.coords)
    linie = [LineString([a, b]) for a, b in lica_tu]
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        L = math.hypot(x1 - x0, z1 - z0)
        if L < .3: continue
        if any(ln.distance(Point(x0, z0)) < .35 and ln.distance(Point(x1, z1)) < .35 for ln in linie): continue
        F = lico(S, g, P, (x0, z0), (x1, z1))
        mid = Point((x0 + x1) / 2, (z0 + z1) / 2)
        h_sas = max([h for q, h in sas_pn if q.buffer(.4).contains(mid)], default=None)
        if h_sas is not None:                                           # ściana wspólna z kamienicą pierzei
            if Hh > h_sas + .05:
                F.sciana(mat, h_sas, Hh)
                if gz is not None and gz > h_sas + .2: gzyms_glowny(Lico(S, g, F.o - F.t * .45, F.t, F.n, F.L + .9), gz, mat_gz or mat, zabki=False)
            continue
        if inne is not None and inne.buffer(.4).contains(mid):
            F.sciana(mat, 0, Hh); continue
        n = 0 if L < 2.2 or not okna else int(L // 3.0) or 1
        us = [F.L * (i + .5) / n for i in range(n)]
        otw = [box(u - .55, a, u + .55, a + 1.5) for u in us for a in np.arange(1.2, Hh - 2.5, 3.4)]
        F.sciana(mat, 0, Hh, otw)
        F.relief("cokol4", box(0, 0, F.L, .5).difference(unary_union(otw).buffer(.05) if otw else Polygon()), .03)   # cokół
        for q in otw:
            F.okno(q, k_nr, gl=.18); k_nr += 1
            F.relief(mat_gz or "pw_bialy", q.buffer(.1, join_style=2).difference(q).difference(box(-1, -1, F.L + 1, q.bounds[1])), .035)
        # gzymsy obiegają narożnik (22:29 właściciel: „gzymsy brakują na budynkach”): kordon nad parterem i gzyms koronujący
        # na odsłoniętych ścianach bocznych i tylnych, wysunięte poza narożnik, żeby domknąć gzyms lica
        # wysunięcie poza narożnik tylko na narożach wypukłych (na wklęsłych gzyms przeciąłby wnękę jak belka)
        e0 = .45 if wypukly(pts, (x0, z0)) else 0.0; e1 = .45 if wypukly(pts, (x1, z1)) else 0.0
        if F.o is not None and np.dot(F.t, np.array([x1 - x0, 0, z1 - z0])) < 0: e0, e1 = e1, e0      # lico() mogło odwrócić kierunek
        Fz = Lico(S, g, F.o - F.t * e0, F.t, F.n, F.L + e0 + e1)
        if L < 3.2: continue                                                # krótkie ściany we wnękach: bez gzymsów
        if kordon is not None: Fz.gzyms(mat_gz or mat, 0, F.L + e0 + e1, kordon, [(.1, .06), (.14, .14)])
        if gz is not None: gzyms_glowny(Fz, gz, mat_gz or mat, zabki=False)
        for q in otw: F.S.box(g, mat_gz or mat, F.P(q.bounds[0] - .1, q.bounds[1] - .08, 0), F.t, UP, F.n, q.bounds[2] - q.bounds[0] + .2, .08, .1, bez=("-z",))
    return k_nr


def wypukly(pts, p):
    """Czy wierzchołek p obrysu (pts — CCW, zamknięty) jest narożem wypukłym."""
    n = len(pts) - 1
    for i in range(n):
        if math.hypot(pts[i][0] - p[0], pts[i][1] - p[1]) < 1e-6:
            a, b, c = pts[i - 1] if i else pts[n - 1], pts[i], pts[(i + 1) % n]
            return (b[0] - a[0]) * (c[1] - b[1]) - (b[1] - a[1]) * (c[0] - b[0]) > 0
    return True


def gzymsy_pn(k, hh):
    """Wysokość gzymsu koronującego, kordonu i materiał gzymsów dla ścian bocznych (jak na licu)."""
    if k == "sr7": gz = 14.1 if hh > 15 else hh - 1.0
    elif k in ("sr1", "sr3", "sr5"): gz = {"sr1": 15.3, "sr3": 14.2, "sr5": 12.4}[k]
    elif k == "f2": gz = 10.75
    else: gz = hh - 1.05
    kordon = {"sr1": 4.6, "sr3": 4.5, "sr5": 4.45, "sr7": 4.95}.get(k, 4.4)
    return gz, kordon, ("pn_sr1_orn" if k == "sr1" else "pw_bialy")


def dach(S, g, P, Hh, mat="papa"):
    for tr in shapely.constrained_delaunay_triangles(P.buffer(-.02)).geoms:
        c = [np.array([x, Hh, z]) for x, z in list(tr.exterior.coords)[:3]]
        if np.cross(c[1] - c[0], c[2] - c[0])[1] < 0: c[1], c[2] = c[2], c[1]
        S.tri_list(g, mat, c, (0., 1., 0.), (1., 0., 0.), [(p[0], p[2]) for p in c], None, [0, 1, 2])


def dach_spadzisty(F, P, Hh, kal=4.5, D_max=10.0, okap=.35, mat="pz_dachowka"):
    """Dach dwuspadowy kamienic przy Farnej (IMG_2782: czerwona dachówka, kalenica równoległa do ulicy, szczyty na
    ścianach bocznych, komin): pas o głębokości D od lica, kalenica w połowie, wysokość kalenicy Hh + kal."""
    S, g, L = F.S, F.g, F.L
    gl = max(-float(np.dot(np.array([x, 0., z]) - F.o, F.n)) for x, z in P.exterior.coords)
    D = min(D_max, gl - .3); s_ = kal / (D / 2); ye = Hh - okap * s_
    R = lambda u, w, y: F.P(u, y, w)
    polac(S, g, mat, [R(-.15, okap, ye), R(L + .15, okap, ye), R(L + .15, -D / 2, Hh + kal), R(-.15, -D / 2, Hh + kal)])
    polac(S, g, mat, [R(-.15, -D - okap, ye), R(-.15, -D / 2, Hh + kal), R(L + .15, -D / 2, Hh + kal), R(L + .15, -D - okap, ye)])
    for u, kier in ((.03, -F.t), (L - .03, F.t)):                      # szczyty (odsunięte 3 cm od wspólnej ściany sąsiada)
        plaski_wielokat(S, g, "pn_oficyna", [R(u, 0, Hh), R(u, -D, Hh), R(u, -D / 2, Hh + kal)], kier)
    S.box(g, "pw_komin", R(L * .68, -D / 2 + .45, Hh + kal - 1.6), F.t, UP, -F.n, .55, 2.4, .9)
    S.box(g, "pw_bialy", R(L * .68 - .05, -D / 2 + .5, Hh + kal + .8), F.t, UP, -F.n, .65, .1, 1.0)
    # 8.12 („rynny… detale wszędzie”): rynna od ulicy i od podwórza, rura spustowa na granicy z sąsiadem (rynny.py)
    import rynny as RY
    RY.okap(S, g, F.P(0, ye, 0), F.P(L, ye, 0), F.n, okap, 0.0, klucz=g, rury="koniec", od_naroznika=.08)
    RY.okap(S, g, F.P(L, ye, -D), F.P(0, ye, -D), -F.n, okap, 0.0, klucz=g, rury="koniec", od_naroznika=.08)


FASADY = {("sr1", "front"): sr1_front, ("sr1", "zaulek"): sr1_zaulek, ("sr3", "front"): sr3_front, ("sr5", "front"): sr5_front,
          ("sr7", "front"): sr7_front, ("sr7", "mostowa"): sr7_mostowa, ("f2", "front"): f2_front, ("f2", "zaulek"): f2_zaulek}


def zbuduj(S, polys, inne=()):
    """polys: {osm: Polygon} kamienic z OSM; inne: obrysy pozostałych budynków (ściany przy nich ślepe).
    Zwraca bryły {SR1…F8: Polygon}. SR7 cięty na części wg SR7_ODC (różne wysokości wzdłuż Mostowej)."""
    k_nr = 0; bryly = {}; lica = {}
    for k, nazwa, a, b in LICA:
        if OSM[k] not in polys: continue
        F = lico(S, "pierzeja_pn_" + k, polys[OSM[k]], a, b)
        k_nr = FASADY[(k, nazwa)](F, k_nr) if (k, nazwa) in FASADY else kamienica_farna(F, k_nr, k)
        lica[(k, nazwa)] = F
    czesci = []                                                         # (klucz, część obrysu, wysokość)
    for k, o in OSM.items():
        if o not in polys: continue
        P = polys[o]; bryly[k.upper()] = P
        if k == "sr7" and ("sr7", "mostowa") in lica:
            Fm = lica[("sr7", "mostowa")]
            for i, (u0, u1, hh) in enumerate(SR7_ODC):
                cz = _czesci(P.intersection(pas(Fm, u0 if i else -60.0, u1 if i < len(SR7_ODC) - 1 else 99.0)))
                for q in cz:
                    if q.area > .5: czesci.append((k, q, hh))
        else:
            czesci.append((k, P, H[k]))
    for i, (k, P, hh) in enumerate(czesci):
        g = "pierzeja_pn_" + k
        sas_pn = [(q, h2) for j, (_, q, h2) in enumerate(czesci) if j != i]
        inne_ = unary_union([q for q in inne if q.distance(P) < 1.0]) if inne else None
        gz, kordon, mat_gz = gzymsy_pn(k, hh)
        k_nr = reszta_scian(S, g, P, [(a, b) for k2, _, a, b in LICA if k2 == k], hh, k_nr, sas_pn, inne_, gz=gz, kordon=kordon, mat_gz=mat_gz)
        dach(S, g, P, hh)
        if k.startswith("f"): dach_spadzisty(lica[(k, "front")], P, hh)
    czas_bydgoski(S)
    return bryly


def strefa():
    """Pas przed licami (bez latarń i ogólnych ogródków — ogródki właściciel zrobi na końcu)."""
    return unary_union([LineString([a, b]) for k, nm, a, b in LICA if nm == "front"]).buffer(10.0, cap_style=2, join_style=2)
