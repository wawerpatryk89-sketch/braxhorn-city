"""MIASTO R1 — Stary Rynek w Bydgoszczy, pierzeja południowa (nr 14–24) i narożnik Jana Kazimierza × Zaułek, 1:1 wg zdjęć.

1.12.2026, 18:26 właściciel (14 zdjęć Street View 06.2025, IMG_2661–2674): „tu masz następną tą część budynku w koło […]
plus zaułek, kawałek zaułka […] żeby ten narożnik był. I tylko robisz budynki, pamiętaj, to jak są schody do budynków też,
a tam są takie figurki […] nic z tych figurek nie twórz” — figury (fontanna, rzeźby w niszach) dostarczy właściciel (Tripo);
nisze zostają puste, fontanny nie ma.
Od wschodu (Jana Kazimierza) na zachód (Stefana Batorego) — patrząc z placu od lewej do prawej:
  L1 biblioteka (nr 24): klasycystyczny pałac, 9 osi, wielkie pilastry, środkowy ryzalit z attyką tralkową i wazonami,
     cokół boniowany z oknami piwnic, dwubiegowe schody zewnętrzne z tralkami i wazonami, dach czterospadowy;
  L2 żółta (nr 22): 3 osie, okna w czerwonych ramach, naczółki, gzyms z ząbkami, czerwony lokal na podeście ze schodkami;
  L3 secesyjna (nr 20): środkowy wykusz na trzech kondygnacjach, okna trójdzielne, wielkie okna I piętra w brązowych ramach,
     mansarda z lukarnami i falisty szczyt nad wykuszem (szyld SFINKS);
  L4 różowa (nr 18): 3 osie, balkon z tralkami na I piętrze, attyka ze szczycikiem;
  L5 szaroniebieska: 6 osi i nisze w osi środkowej (puste), okna II p. półkoliste, fryz arkadowy pod gzymsem,
     parter w ciemnym kamieniu;
  L6 biała neogotycka (nr 14): wykusz na trzech kondygnacjach, dwie wielkie arkady parteru, schodkowy szczyt z sterczynami;
  L7 kremowa narożna (Stefana Batorego 1): okna II p. łukowe między pilastrami, gzyms z ząbkami.
Narożnik: Z1 — długi żółty budynek przy Jana Kazimierza (OSM w188040949): 2 kondygnacje, lizeny boniowane, cokół z granitu,
brama łukowa z wrotami w romby, drzwi z naświetlem na 5 granitowych stopniach, stromy dach z lukarnami.
Układ: s wzdłuż frontu od narożnika biblioteki (Jana Kazimierza) na zachód, t w głąb kwartału (na południe), y w górę.
"""
import math

import numpy as np
from shapely.geometry import Point, Polygon, box
from shapely.ops import unary_union

from kit import UP, nrm
from zabytki import szyba, rama
import pierzeja_wsch as PW
from pierzeja_wsch import Lico, polac, plaski_wielokat, sciana_profil, komin, _czesci
import szyldy3d as SZ

OSM = {"bib": "w134510007", "nr22": "w134751352", "nr20": "w134751357", "nr18": "w139614905", "nieb": "w134751358",
       "nr14": "w139614949", "st1": "w188039591", "zaulek": "w188040949", "brama": "w701430819"}     # brama: wąski budynek z bramą przy bibliotece
FRONT = ("bib", "nr22", "nr20", "nr18", "nieb", "nr14", "st1")
KLUCZE = ("L1", "L2", "L3", "L4", "L5", "L6", "L7")
WSZYSTKIE = tuple(OSM.values())
GLEB = {"L1": 13.5, "L2": 11.0, "L3": 12.5, "L4": 12.5, "L5": 12.5, "L6": 13.0, "L7": 13.0}
NAZWY = {"L3": "SFINKS", "L5": "BURITO", "L6": "SZPAK BISTRO"}       # nazwy lokali zmienione (zasada właściciela 17:19)


class Uklad(PW.Uklad):
    """Front od A (narożnik biblioteki przy Jana Kazimierza) do B (narożnik Stefana Batorego 1)."""

    def __init__(self, polys):
        L1, L7 = polys[OSM["bib"]], polys[OSM["st1"]]
        a = min(L1.exterior.coords, key=lambda p: math.hypot(p[0] + 142.9, p[1] + 315.99))
        b = min(L7.exterior.coords, key=lambda p: math.hypot(p[0] + 219.06, p[1] + 292.89))
        self.A = np.array(a, float); es = np.array(b, float) - self.A
        self.L = float(np.linalg.norm(es)); self.es = es / self.L
        et = np.array([-self.es[1], self.es[0]])
        if np.dot(np.array(L1.centroid.coords[0]) - self.A, et) < 0: et = -et
        self.et = et
        self.S3 = np.array([self.es[0], 0., self.es[1]]); self.T3 = np.array([self.et[0], 0., self.et[1]])


def granice(U, polys):
    G = {}; prev = 0.0
    for k, o in zip(KLUCZE, FRONT):
        pts = [U.st(p) for p in polys[OSM[o]].exterior.coords]
        fr = [s for s, t in pts if abs(t) < 1.2]
        G[k] = (prev, max(fr) if k != "L7" else U.L); prev = G[k][1]
    return G


# ---------------------------------------------------------------- wspólne elementy fasad
def okna(F, rzad, k_nr, mat_osc="opaska"):
    """rzad: dict(us, v0, v1, w, rama, slupki=1|3, luk=False, opaska=mat|None, ow=.13, nad=None|gzyms|trojkat|segment|luk,
    nad_mat, parapet=mat|None, rygiel=.3)"""
    for u in rzad["us"]:
        w, v0, v1 = rzad["w"], rzad["v0"], rzad["v1"]; u0, u1 = u - w / 2, u + w / 2
        if rzad.get("luk"):
            r = w / 2; vs = v1 - r
            q = Polygon([(u0, v0), (u1, v0)] + [(u + r * math.cos(a), vs + r * math.sin(a)) for a in np.linspace(0, math.pi, 13)][1:-1] + [(u0, vs)]).buffer(0)
        else:
            q = box(u0, v0, u1, v1)
        n_ = rzad.get("slupki", 1)
        sl = [u0 + w * i / (n_ + 1) for i in range(1, n_ + 1)] if n_ else []
        F.okno(q, k_nr, gl=rzad.get("gl", .18), mat_osc=mat_osc, mat_ramy=rzad.get("rama", "pcv"), slupki=sl,
               rygle=[(v1 - w / 2) if rzad.get("luk") else v1 - (v1 - v0) * rzad.get("rygiel", .3)], w_ramy=rzad.get("w_ramy", .07)); k_nr += 1
        ow = rzad.get("ow", .13); op = rzad.get("opaska")
        if op:
            F.relief(op, q.buffer(ow, join_style=2).difference(q).difference(box(u0 - 1, v0 - 1, u1 + 1, v0)), .04)
        if rzad.get("parapet"):
            F.S.box(F.g, rzad["parapet"], F.P(u0 - ow - .06, v0 - .1, 0), F.t, UP, F.n, w + 2 * ow + .12, .1, .1, bez=("-z",))
        nad, nm = rzad.get("nad"), rzad.get("nad_mat", op or "pw_bialy")
        top = q.bounds[3] + (ow if op else 0)
        if nad == "gzyms":
            F.gzyms(nm, u0 - ow - .12, u1 + ow + .12, top + .02, [(.07, .06), (.1, .13), (.04, .15)])
        elif nad == "trojkat":
            F.gzyms(nm, u0 - ow - .1, u1 + ow + .1, top + .02, [(.08, .1)])
            tri = Polygon([(u0 - ow - .1, top + .1), (u1 + ow + .1, top + .1), (u, top + .1 + (w + 2 * ow) * .28)])
            F.relief(nm, tri, .1)
        elif nad == "segment":
            F.gzyms(nm, u0 - ow - .1, u1 + ow + .1, top + .02, [(.08, .1)])
            rr = w / 2 + ow + .1; h_ = .32; Rn = (rr * rr + h_ * h_) / (2 * h_)
            seg = [(u + Rn * math.sin(a), top + .1 + h_ - Rn + Rn * math.cos(a)) for a in np.linspace(math.asin(rr / Rn), -math.asin(rr / Rn), 11)]
            F.relief(nm, Polygon([(u - rr, top + .1)] + seg[::-1] + [(u + rr, top + .1)]).buffer(0), .1)
        elif nad == "plycina":
            F.relief(nm, box(u0 - ow, top, u1 + ow, top + .4), .03)
            F.gzyms(nm, u0 - ow - .12, u1 + ow + .12, top + .4, [(.07, .06), (.1, .13)])
    return k_nr


def gzymsy(F, lista):
    for (v, profil, mat) in lista: F.gzyms(mat, 0, F.L, v, profil)


def boniowanie(F, mat, v0, v1, otw, krok=.4, d=.03, u0=0.0, u1=None):
    v = v0; u1 = F.L if u1 is None else u1
    while v + .2 < v1:
        pas = box(u0, v, u1, min(v + krok - .035, v1))
        for q in otw: pas = pas.difference(q.buffer(.03))
        F.relief(mat, pas, d); v += krok


def tralki_pas(S, g, o, t, n, L, h=.95, mat="pw_bialy", krok=.24, gr=.3):
    """Balustrada tralkowa wzdłuż t od o (podstawa, pochwyt, tralki) — n: w stronę widza."""
    S.box(g, mat, o - n * gr / 2, t, UP, n, L, .12, gr)
    S.box(g, mat, o - n * gr / 2 + UP * (h - .12), t, UP, n, L, .12, gr)
    for u in np.arange(krok / 2 + .08, L - .08, krok):
        c = o + t * u + UP * .12
        S.rura(g, mat, c, c + UP * (h - .24), .06, seg=6)


def wazon(S, g, c, h=.6, mat="pw_bialy"):
    """Wazon na słupku (attyka, schody biblioteki) — prosty kielich z rur."""
    S.rura(g, mat, c, c + UP * .12, .14, seg=8)
    S.rura(g, mat, c + UP * .12, c + UP * .22, .07, seg=8)
    S.rura(g, mat, c + UP * .22, c + UP * h * .75, .2, seg=8)
    S.rura(g, mat, c + UP * h * .75, c + UP * h, .25, seg=8)


# ---------------------------------------------------------------- L1 biblioteka
def biblioteka(S, g, U, s0, s1, k_nr):
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L)
    c = L / 2; osie = [c + k * 2.95 for k in (-4, -3, -2, -1, 0, 1, 2, 3, 4)]
    o0 = [Polygon([(u - .45, .8)] + [(u + .45 * math.cos(a), 1.5 + .2 * math.sin(a)) for a in np.linspace(0, math.pi, 9)] + [(u - .45, .8)]).buffer(0)
          for u in osie if abs(u - c) > .5]                                                     # okna piwnic
    dz = box(c - .7, 2.85, c + .7, 5.45)                                                           # drzwi główne (na spoczniku)
    o1 = [box(u - .62, 3.35, u + .62, 5.5) for u in osie if abs(u - c) > .5]
    o2 = [box(u - .62, 7.1, u + .62, 9.0) for u in osie]
    otw = o0 + o1 + o2 + [dz]
    F.sciana("cokol4", 0, .45, otw); F.sciana("pl_bib_cokol", .45, 2.8, otw); F.sciana("pl_bib", 2.8, 11.3, otw)
    boniowanie(F, "pl_bib_cokol", .45, 2.75, otw, krok=.46, d=.035)
    for q in o0:
        F.okno(q, k_nr, gl=.25, mat_ramy="pw_rama_braz", slupki=[], rygle=[]); k_nr += 1
    F.gzyms("pw_bialy", 0, L, 2.75, [(.1, .06), (.12, .14)])
    k_nr = okna(F, dict(us=[u for u in osie if abs(u - c) > .5], v0=3.35, v1=5.5, w=1.24, opaska="pw_bialy", parapet="pw_bialy", nad="gzyms", rygiel=.27), k_nr)
    k_nr = okna(F, dict(us=osie, v0=7.1, v1=9.0, w=1.24, opaska="pw_bialy", parapet="pw_bialy", rygiel=.27), k_nr)
    F.drzwi(dz, "pw_rama_braz", gl=.3, szklo=box(c - .5, 4.5, c + .5, 5.3), k_nr=k_nr); k_nr += 1
    F.relief("pw_bialy", dz.buffer(.18, join_style=2).difference(dz).difference(box(0, 0, L, 2.86)), .05)
    SZ.szyld(F, "pl_szyld_bib", c - 1.0, c + 1.0, 5.72, 6.14, w0=.03)
    # wielkie pilastry: między osiami, podwójne na krawędziach ryzalitu i na narożnikach
    pil = [osie[i] + 1.475 for i in range(8)]
    pil = [p for p in pil if abs(abs(p - c) - 4.43) > .3] + [c - 4.3, c - 4.6, c + 4.3, c + 4.6, .35, L - .35, .75, L - .75]
    for p in pil:
        F.relief("pw_bialy", box(p - .17, 2.85, p + .17, 9.75), .1)
        F.gzyms("pw_bialy", p - .26, p + .26, 9.05, [(.15, .14), (.12, .2), (.25, .17), (.12, .22)])     # kapitel
    # ryzalit (cała środkowa część wysunięta 0,4 m — tu jako płaskorzeźba ścian) i belkowanie
    F.relief("pl_bib", box(c - 4.8, 2.8, c + 4.8, 11.3).difference(unary_union(o1 + o2 + [dz])), .02, boki=False)
    F.gzyms("pw_bialy", 0, L, 9.8, [(.3, .06), (.2, .14), (.12, .3), (.3, .5), (.1, .56)])
    # attyka nad ryzalitem: cokół, płyciny, tralki między słupkami, wazony
    a0, a1 = c - 4.85, c + 4.85; ya = 10.82
    F.S.box(g, "pl_bib", F.P(a0, ya, 0), F.t, UP, -F.n, a1 - a0, .95, .45)
    for k in range(6):
        u = a0 + (a1 - a0) * k / 5
        S.box(g, "pw_bialy", F.P(u - .3, ya, .1), F.t, UP, -F.n, .6, 1.15, .6)
        wazon(S, g, F.P(u, ya + 1.15, -.2), .55)
        if k < 5:
            tralki_pas(S, g, F.P(u + .3, ya + .1, -.05), F.t, F.n, (a1 - a0) / 5 - .6, h=.85, mat="pw_bialy")
    # schody dwubiegowe: spocznik przed drzwiami (y 2,8), biegi wzdłuż elewacji w lewo i w prawo, tralki, wazony
    yl, tz = 2.8, -1.7
    ld0, ld1 = c - 1.6, c + 1.6
    S.box(g, "pl_kamien", U.P(s0 + ld0, 0, tz), U.S3, UP, U.T3, ld1 - ld0, yl, -tz)
    n_st = 16; h_st = yl / n_st; r_st = .3; bieg = n_st * r_st
    for su in (-1, 1):
        u_s = ld0 if su < 0 else ld1
        for k in range(n_st):
            ua = u_s + su * (k * r_st); ub = ua + su * r_st
            S.box(g, "pl_kamien", U.P(s0 + min(ua, ub), 0, tz + .05), U.S3, UP, U.T3, r_st + .01, yl - (k + 1) * h_st + h_st, -tz - .05)
        # balustrada biegu (zewnętrzna krawędź), słupki z płycinami i wazonami
        u_end = u_s + su * bieg
        for k in range(8):
            f0, f1 = k / 8, (k + 1) / 8
            ua, ub = u_s + su * bieg * f0, u_s + su * bieg * f1
            ya_, yb_ = yl - yl * f0, yl - yl * f1
            pa, pb = U.P(s0 + ua, ya_, tz + .15), U.P(s0 + ub, yb_, tz + .15)
            dd = pb - pa; Ld = float(np.linalg.norm(dd)); e = dd / Ld
            for j in range(3):
                cc = pa + e * Ld * (j + .5) / 3
                S.rura(g, "pw_bialy", cc, cc + UP * .78, .055, seg=6)
            S.rura(g, "pw_bialy", pa + UP * .84, pb + UP * .84, .08, seg=6)
        for (u_p, y_p) in ((u_end, 0.0), (u_s, yl)):
            S.box(g, "pw_bialy", U.P(s0 + u_p - .3, y_p, tz - .1), U.S3, UP, U.T3, .6, 1.0, .6)
            wazon(S, g, U.P(s0 + u_p, y_p + 1.0, tz + .2), .6)
    tralki_pas(S, g, U.P(s0 + ld0 + .3, yl, tz + .15), U.S3, -U.T3, ld1 - ld0 - .6, h=.9)
    Fl = Lico(S, g, U.P(s0, 0, tz - .01), U.S3, -U.T3, L)                                          # drzwi pod spocznikiem
    Fl.relief("pw_rama_braz", box(c - .6, .12, c + .6, 2.2), .03)
    Fl.relief("pw_bialy", box(c - .75, 2.2, c + .75, 2.35), .05)
    return k_nr


def biblioteka_bok(S, g, U, s0, D, k_nr):
    """Wschodni bok biblioteki przy Jana Kazimierza (IMG_2661–2663, 2666): cokół boniowany z oknami piwnic, 3 osie okien,
    pilastry na narożnikach i w środku, belkowanie."""
    F = Lico(S, g, U.P(s0, 0, D), -U.T3, -U.S3, D)
    us = [2.5, D / 2, D - 2.5]
    o0 = [box(u - .45, .8, u + .45, 1.7) for u in us]
    o1 = [box(u - .62, 3.35, u + .62, 5.5) for u in us]; o2 = [box(u - .62, 7.1, u + .62, 9.0) for u in us]
    otw = o0 + o1 + o2
    F.sciana("cokol4", 0, .45, otw); F.sciana("pl_bib_cokol", .45, 2.8, otw); F.sciana("pl_bib", 2.8, 11.3, otw)
    boniowanie(F, "pl_bib_cokol", .45, 2.75, otw, krok=.46, d=.035)
    for q in o0: F.okno(q, k_nr, gl=.25, mat_ramy="pw_rama_braz", slupki=[], rygle=[]); k_nr += 1
    k_nr = okna(F, dict(us=us, v0=3.35, v1=5.5, w=1.24, opaska="pw_bialy", parapet="pw_bialy", nad="gzyms"), k_nr)
    k_nr = okna(F, dict(us=us, v0=7.1, v1=9.0, w=1.24, opaska="pw_bialy", parapet="pw_bialy"), k_nr)
    for p in (.35, .75, (us[0] + us[1]) / 2, (us[1] + us[2]) / 2, D - .4):
        F.relief("pw_bialy", box(p - .17, 2.85, p + .17, 9.75), .1)
        F.gzyms("pw_bialy", p - .26, p + .26, 9.05, [(.15, .14), (.12, .2), (.25, .17), (.12, .22)])
    F.gzyms("pw_bialy", 0, D, 2.75, [(.1, .06), (.12, .14)])
    F.gzyms("pw_bialy", -.56, D, 9.8, [(.3, .06), (.2, .14), (.12, .3), (.3, .5), (.1, .56)])
    return k_nr


# ---------------------------------------------------------------- L2–L7
def zolta_l2(S, g, U, s0, s1, k_nr):
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L); us = [L / 2 - 1.9, L / 2, L / 2 + 1.9]
    wit = box(.55, .75, 3.6, 3.9); dr = box(L - 1.55, .45, L - .6, 3.9)
    o = [wit, dr] + [box(u - .5, a, u + .5, b) for u in us for (a, b) in ((5.45, 7.35), (8.9, 10.6), (11.95, 13.4))]
    F.sciana("pl_czerwien", 0, 4.75, o); F.sciana("pl_zolta2", 4.75, 15.1, o)
    F.okno(wit, k_nr, gl=.2, mat_osc="pl_czerwien", mat_ramy="pl_czerwien", slupki=[1.55, 2.6], rygle=[3.2], w_ramy=.09); k_nr += 1
    F.drzwi(dr, "pl_czerwien", gl=.2, szklo=box(L - 1.4, 1.2, L - .75, 3.7), k_nr=k_nr); k_nr += 1
    F.relief("pl_czerwien", box(0, 4.0, L, 4.75), .08)
    F.gzyms("pw_bialy", 0, L, 4.75, [(.1, .06), (.3, .04), (.1, .12)])
    for (a, b, nad) in ((5.45, 7.35, "plycina"), (8.9, 10.6, "plycina"), (11.95, 13.4, None)):
        k_nr = okna(F, dict(us=us, v0=a, v1=b, w=1.0, rama="pl_rama_czerw", opaska="pw_bialy", parapet="pw_bialy", nad=nad, rygiel=.3), k_nr)
    F.gzyms("pw_bialy", 0, L, 13.85, [(.1, .05), (.12, .12)])
    for u in np.arange(.15, L - .1, .28): S.box(g, "pw_bialy", F.P(u, 14.05, 0), F.t, UP, F.n, .14, .16, .16)      # ząbki
    F.gzyms("pw_bialy", 0, L, 14.21, [(.1, .2), (.18, .38), (.06, .42)])
    # podest przed lokalem: 3 stopnie i poręcz ze stali (IMG_2668–2671)
    for k in range(3):
        S.box(g, "pl_kamien", U.P(s0 + .1, 0, -1.8 + k * .45), U.S3, UP, U.T3, L - .2, .16 * (k + 1), 1.8 - k * .45)
    for tt in (-1.75,):
        S.rura(g, "stal", U.P(s0 + .2, .9, tt), U.P(s0 + L - 1.8, .9, tt), .025, seg=6)
        for u in np.arange(.2, L - 1.7, 1.2): S.rura(g, "stal", U.P(s0 + u, .48, tt), U.P(s0 + u, .9, tt), .02, seg=5)
    return k_nr


def sfinks_l3(S, g, U, s0, s1, k_nr):
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L); c = L / 2
    b1 = [(.75, 3.85), (c - 1.9, c + 1.9), (L - 3.85, L - .75)]
    lok = [box(a, .3, b, 3.6) for a, b in b1]
    p1 = [box(a, 5.0, b, 7.1) for a, b in b1]
    side = [(.95, 3.65), (L - 3.65, L - .95)]
    p23 = [box(a, v0, b, v1) for a, b in side for (v0, v1) in ((8.6, 10.4), (11.5, 13.3))]
    otw = lok + p1 + p23
    F.sciana("cokol4", 0, .3, otw); F.sciana("pl_krem_sf", .3, 15.6, otw)
    for q in lok:
        u0, v0, u1, v1 = q.bounds
        F.okno(q, k_nr, gl=.25, mat_ramy="pw_rama_braz", slupki=[(u0 + u1) / 2], rygle=[2.8], w_ramy=.1); k_nr += 1
    F.relief("pw_rama_braz", box(.6, 3.65, L - .6, 4.35), .05)
    SZ.szyld(F, "pl_szyld_sfinks", 1.0, 5.0, 3.7, 4.3, w0=.03, d_tla=.06)
    for q in p1:
        u0, v0, u1, v1 = q.bounds; n_ = 3
        F.okno(q, k_nr, gl=.22, mat_ramy="pw_rama_braz", slupki=[u0 + (u1 - u0) * i / n_ for i in range(1, n_)], rygle=[v1 - .55], w_ramy=.09); k_nr += 1
    F.gzyms("pw_bialy", 0, L, 4.6, [(.1, .05), (.15, .12)]); F.gzyms("pw_bialy", 0, L, 7.25, [(.1, .05), (.15, .12)])
    for q in p23:
        u0, v0, u1, v1 = q.bounds
        F.okno(q, k_nr, gl=.2, slupki=[u0 + (u1 - u0) / 3, u0 + 2 * (u1 - u0) / 3], rygle=[v1 - .45]); k_nr += 1
        F.relief("pw_bialy", q.buffer(.14, join_style=2).difference(q), .05)
    for a, b in side: F.relief("pl_krem_sf2", box(a, 10.55, b, 11.35), .06)                     # płyciny z ornamentem
    for p in (.35, 4.2, L - 4.2, L - .35):
        F.relief("pw_bialy", box(p - .22, 7.4, p + .22, 14.6), .08)
    # wykusz: owalny w rzucie, od wspornika (7,4) do 14,5, balkonik na górze
    wu0, wu1, d_ = c - 1.95, c + 1.95, 1.0
    n_seg = 10; y0w, y1w = 8.0, 14.4
    pts = [(wu0 + (wu1 - wu0) * (.5 - .5 * math.cos(math.pi * k / n_seg)), d_ * math.sin(math.pi * k / n_seg)) for k in range(n_seg + 1)]
    for k in range(n_seg):
        (ua, da), (ub, db) = pts[k], pts[k + 1]
        a3 = U.P(s0 + ua, y0w, -da); b3 = U.P(s0 + ub, y0w, -db)
        nn = nrm(np.cross(b3 - a3, UP)); nn = nn if np.dot(nn, -U.T3) > 0 else -nn
        um = (ua + ub) / 2
        okn = [(8.6, 10.4), (11.5, 13.3)]
        Lseg = float(np.linalg.norm(b3 - a3))
        Fw = Lico(S, g, a3, nrm(b3 - a3), nn, Lseg)
        qs = [box(.1, v0 - y0w, Lseg - .1, v1 - y0w) for v0, v1 in okn] if 1 <= k <= n_seg - 2 else []
        Fw.sciana("pl_krem_sf", 0, y1w - y0w, qs)
        for q in qs:
            Fw.okno(q, k_nr, gl=.12, slupki=[], rygle=[q.bounds[3] - .4]); k_nr += 1
    obrys = Polygon([U.plan(s0 + u, -d) for u, d in pts] + [U.plan(s0 + wu1, 0), U.plan(s0 + wu0, 0)]).buffer(0)
    for (yy, mat_, kier) in ((y0w, "pw_bialy", -1), (y1w, "pw_bialy", 1)):
        P_ = [np.array([x, yy, z]) for x, z in list(obrys.exterior.coords)[:-1]]
        cc = np.mean(P_, 0)
        for k in range(len(P_)):
            a3, b3 = P_[k], P_[(k + 1) % len(P_)]
            S.tri_list(g, mat_, [cc, a3, b3] if np.dot(np.cross(a3 - cc, b3 - cc), UP * kier) > 0 else [cc, b3, a3], UP * kier, U.S3, [(0, 0), (1, 0), (0, 1)], None, [0, 1, 2])
    # wspornik pod wykuszem (stożkowo zwężany)
    for k in range(4):
        f = k / 4; yy = y0w - .15 * (k + 1)
        S.box(g, "pw_bialy", U.P(s0 + wu0 + .3 + f * .9, yy, -(d_ - .15) * (1 - f)), U.S3, UP, U.T3, (wu1 - wu0) - .6 - f * 1.8, .15, (d_ - .15) * (1 - f) + .02)
    for v in (10.45, 11.25): F.gzyms("pw_bialy", 0, L, v, [(.06, .05)])
    # balkonik na wykuszu i szczyt falisty nad nim, mansarda
    F.gzyms("pw_bialy", 0, L, 14.6, [(.12, .06), (.16, .14), (.12, .32), (.06, .36)])
    tralki_pas(S, g, U.P(s0 + wu0 + .2, y1w + .05, -d_ + .25), U.S3, -U.T3, wu1 - wu0 - .4, h=.85)
    Fg = Lico(S, g, U.P(s0, 15.06, -.02), U.S3, -U.T3, L)
    sz = [(c - 2.1, 0)] + [(c - 2.1 + .5 * math.sin(a), 1.4 * a / math.pi) for a in np.linspace(0, math.pi, 7)][1:] + \
         [(c + 1.6 * math.cos(a), 2.3 + 1.6 * math.sin(a) * .9) for a in np.linspace(math.pi * .92, math.pi * .08, 13)] + \
         [(c + 2.1 - .5 * math.sin(a), 1.4 * (1 - a / math.pi)) for a in np.linspace(0, math.pi, 7)][1:] + [(c + 2.1, 0)]
    szczyt = Polygon(sz).buffer(0); okr = Point(c, 2.15).buffer(.45, 16)
    Fg.tri("pl_krem_sf", szczyt.difference(okr))
    Bg = Lico(S, g, U.P(s0, 15.06, .3), U.S3, -U.T3, L); Bg.tri("pl_krem_sf", szczyt, kier=-1)
    szyba(S, g, Fg.o, Fg.t, Fg.n, okr, .2, 7)
    Fg.relief("pw_bialy", szczyt.difference(szczyt.buffer(-.14)), .06)
    return k_nr


def rozowa_l4(S, g, U, s0, s1, k_nr):
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L); us = [L / 2 - 2.05, L / 2, L / 2 + 2.05]
    par = [Polygon([(u - .75, .12), (u + .75, .12)] + [(u + .75 * math.cos(a), 2.9 + .75 * math.sin(a)) for a in np.linspace(0, math.pi, 13)][1:-1] + [(u - .75, 2.9)]).buffer(0) for u in us]
    o1 = [box(u - .55, 5.5 if i == 1 else 5.9, u + .55, 7.8) for i, u in enumerate(us)]
    otw = par + o1 + [box(u - .55, a, u + .55, b) for u in us for (a, b) in ((8.8, 10.65), (11.6, 13.25))]
    F.sciana("cokol4", 0, .35, otw); F.sciana("pl_roz_parter", .35, 4.9, otw); F.sciana("pl_rozowa", 4.9, 15.0, otw)
    boniowanie(F, "pl_roz_parter", .35, 4.8, par, krok=.42)
    for q in par:
        u0, v0, u1, v1 = q.bounds
        F.okno(q, k_nr, gl=.25, mat_ramy="pw_rama_braz", slupki=[], rygle=[2.9]); k_nr += 1
        F.relief("pw_bialy", q.buffer(.2).difference(q).difference(box(0, 0, L, 2.9)), .05)
    F.gzyms("pw_bialy", 0, L, 4.9, [(.12, .06), (.16, .14), (.08, .18)])
    k_nr = okna(F, dict(us=[us[0], us[2]], v0=5.9, v1=7.8, w=1.1, opaska="pw_bialy", parapet="pw_bialy", nad="gzyms"), k_nr)
    k_nr = okna(F, dict(us=[us[1]], v0=5.5, v1=7.8, w=1.1, opaska="pw_bialy", nad="trojkat", rygiel=.25), k_nr)
    k_nr = okna(F, dict(us=us, v0=8.8, v1=10.65, w=1.1, opaska="pw_bialy", parapet="pw_bialy", nad="gzyms"), k_nr)
    k_nr = okna(F, dict(us=us, v0=11.6, v1=13.25, w=1.1, opaska="pw_bialy", parapet="pw_bialy", nad="plycina"), k_nr)
    # balkon z tralkami na I piętrze (środkowa oś)
    bu0, bu1, bd = us[1] - 1.3, us[1] + 1.3, .85
    S.box(g, "pw_bialy", U.P(s0 + bu0, 5.32, -bd), U.S3, UP, U.T3, bu1 - bu0, .2, bd)
    for k in range(3):
        S.box(g, "pw_bialy", U.P(s0 + bu0 + .2 + k * .2, 4.9 + k * .12, -bd + .2 + k * .2), U.S3, UP, U.T3, bu1 - bu0 - .4 - k * .4, .14, bd - .2 - k * .2)
    tralki_pas(S, g, U.P(s0 + bu0 + .05, 5.52, -bd + .12), U.S3, -U.T3, bu1 - bu0 - .1, h=.9)
    for su in (-1, 1):
        u_b = bu0 + .05 if su < 0 else bu1 - .05
        tralki_pas(S, g, U.P(s0 + u_b, 5.52, -bd + .12), U.T3, U.S3 * su, bd - .12, h=.9)
    for p in (.3, L - .3): F.relief("pw_bialy", box(p - .3, 4.9, p + .3, 14.2), .06)
    for v in (8.25, 11.15): F.gzyms("pw_bialy", 0, L, v, [(.08, .05), (.1, .1)])
    F.gzyms("pw_bialy", 0, L, 14.0, [(.12, .06), (.14, .16), (.18, .4), (.06, .44)])
    # attyka ze szczycikiem i iglicą (IMG_2672–2673)
    F2 = Lico(S, g, U.P(s0, 14.5, -.01), U.S3, -U.T3, L)
    at = unary_union([box(0, 0, L, .9), Polygon([(L / 2 - 1.5, .9), (L / 2 + 1.5, .9), (L / 2 + 1.1, 2.2), (L / 2, 2.7), (L / 2 - 1.1, 2.2)])])
    F2.tri("pl_rozowa", at); Lico(S, g, U.P(s0, 14.5, .3), U.S3, -U.T3, L).tri("pl_rozowa", at, kier=-1)
    F2.relief("pw_bialy", at.difference(at.buffer(-.15)), .06)
    S.rura(g, "latarnia_czarna", U.P(s0 + L / 2, 17.2, .1), U.P(s0 + L / 2, 18.4, .1), .03, seg=5)
    return k_nr


def niebieska_l5(S, g, U, s0, s1, k_nr):
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L); c = L / 2
    us = [c - 5.4, c - 3.6, c - 1.8, c + 1.8, c + 3.6, c + 5.4]
    lok = [box(.6, .35, 3.2, 3.9), box(3.7, .35, c - .7, 3.9), box(c + .7, .35, L - 3.7, 3.9), box(L - 3.2, .35, L - .6, 3.9)]
    dr = box(c - .55, .12, c + .55, 3.5)
    o1 = [box(u - .55, 6.25, u + .55, 8.35) for u in us]
    o2 = [Polygon([(u - .55, 10.0), (u + .55, 10.0)] + [(u + .55 * math.cos(a), 11.85 + .55 * math.sin(a)) for a in np.linspace(0, math.pi, 13)][1:-1] + [(u - .55, 11.85)]).buffer(0) for u in us]
    nisza = [Polygon([(c - .45, v0), (c + .45, v0)] + [(c + .45 * math.cos(a), v1 + .45 * math.sin(a)) for a in np.linspace(0, math.pi, 11)][1:-1] + [(c - .45, v1)]).buffer(0)
             for v0, v1 in ((6.2, 7.9), (10.1, 11.9))]
    fr = [Polygon([(u - .22, 13.75), (u + .22, 13.75)] + [(u + .22 * math.cos(a), 14.25 + .22 * math.sin(a)) for a in np.linspace(0, math.pi, 7)][1:-1] + [(u - .22, 14.25)]).buffer(0)
          for u in np.linspace(.6, L - .6, 17)]
    otw = lok + [dr] + o1 + o2 + nisza + fr
    F.sciana("pl_granit", 0, 5.0, otw); F.sciana("pl_nieb", 5.0, 15.6, otw)
    for q in lok:
        u0, v0, u1, v1 = q.bounds
        F.okno(q, k_nr, gl=.2, mat_osc="pl_granit", mat_ramy="pl_granit", slupki=[(u0 + u1) / 2], rygle=[3.2], w_ramy=.08); k_nr += 1
    F.drzwi(dr, "pl_granit", gl=.25, szklo=box(c - .4, .3, c + .4, 3.3), k_nr=k_nr); k_nr += 1
    F.relief("pl_granit", box(0, 4.0, L, 5.0), .06)
    SZ.szyld(F, "pl_szyld_burito", 1.0, 4.6, 4.15, 4.8, w0=.03)
    F.gzyms("pw_bialy", 0, L, 5.0, [(.12, .06), (.18, .16), (.08, .2)])
    k_nr = okna(F, dict(us=us, v0=6.25, v1=8.35, w=1.1, opaska="pw_bialy", parapet="pw_bialy", nad="trojkat"), k_nr)
    # półkoliste okna II p. z archiwoltami, pilastry między osiami
    for u, q in zip(us, o2):
        F.okno(q, k_nr, gl=.18, slupki=[u], rygle=[11.85]); k_nr += 1
        F.relief("pw_bialy", q.buffer(.14).difference(q).difference(box(0, 0, L, 10.0)), .05)
        F.S.box(g, "pw_bialy", F.P(u - .75, 9.88, 0), F.t, UP, F.n, 1.5, .12, .1, bez=("-z",))
    for p in [(us[i] + us[i + 1]) / 2 for i in range(5) if i != 2] + [.3, L - .3]:
        F.relief("pw_bialy", box(p - .18, 9.6, p + .18, 13.0), .06)
    for q in nisza:
        F.osciez("pl_nieb_ciemna", q, .35)
        Lico(S, g, F.o - F.n * .35, F.t, F.n, L).tri("pl_nieb_ciemna", q)
        u0, v0, u1, v1 = q.bounds
        F.S.box(g, "pw_bialy", F.P(u0 - .15, v0 - .2, 0), F.t, UP, F.n, u1 - u0 + .3, .2, .3, bez=("-z",))    # konsola pod rzeźbę (rzeźba — Tripo właściciela)
    for v in (5.85, 9.5): F.gzyms("pw_bialy", 0, L, v, [(.1, .05), (.12, .12)])
    F.gzyms("pw_bialy", 0, L, 13.2, [(.1, .05), (.16, .14), (.06, .18)])
    for q in fr: F.osciez("pl_nieb_ciemna", q, .25); Lico(S, g, F.o - F.n * .25, F.t, F.n, L).tri("pl_nieb_ciemna", q)
    F.gzyms("pw_bialy", 0, L, 14.65, [(.1, .06), (.14, .16), (.18, .42), (.08, .46)])
    return k_nr


YE_L6 = 15.3          # okap szczytu L6 (= wierzch L5, IMG_2673–2674)


def gotycka_l6(S, g, U, s0, s1, k_nr):
    """L6 (IMG_2673–2674): parter z witryną, I p. dwa wielkie okna łukowe, II p. okna boczne z trójkątnymi naczółkami,
    III p. okna boczne; środkiem wykusz ze skośnymi bokami od II p. z balkonem nad okapem; trójkątny szczyt ze sterczynami."""
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L); c = L / 2; YE = YE_L6
    lok = [box(.45, .35, c - .75, 3.9), box(c + .75, .35, L - .45, 3.9)]; dr = box(c - .55, .12, c + .55, 3.6)
    ark = [Polygon([(a, 5.6), (b, 5.6)] + [((a + b) / 2 + (b - a) / 2 * math.cos(t), 7.5 + (b - a) / 2 * math.sin(t)) for t in np.linspace(0, math.pi, 17)][1:-1] + [(a, 7.5)]).buffer(0)
           for a, b in ((.45, c - .15), (c + .15, L - .45))]
    us = [1.05, L - 1.05]
    boczne = [box(u - .4, a, u + .4, b) for u in us for (a, b) in ((10.0, 12.0), (13.1, 14.7))]
    otw = lok + [dr] + ark + boczne
    F.sciana("cokol4", 0, .35, otw); F.sciana("pl_bialy_got", .35, YE, otw)
    boniowanie(F, "pl_bialy_got", .35, 4.7, lok + [dr], krok=.42)
    for q in lok:
        u0, v0, u1, v1 = q.bounds
        F.okno(q, k_nr, gl=.22, mat_ramy="rama_witryny", slupki=[(u0 + u1) / 2], rygle=[3.1]); k_nr += 1
    F.drzwi(dr, "rama_witryny", gl=.22, szklo=box(c - .4, .3, c + .4, 3.4), k_nr=k_nr); k_nr += 1
    SZ.szyld(F, "pl_szyld_szpak", .6, L - .6, 4.05, 4.6, w0=.02)
    F.gzyms("pw_bialy", 0, L, 4.8, [(.12, .06), (.16, .15)])
    for q in ark:
        u0, v0, u1, v1 = q.bounds
        F.okno(q, k_nr, gl=.25, mat_ramy="pl_granit", slupki=[(u0 + u1) / 2], rygle=[7.5], w_ramy=.08); k_nr += 1
        F.relief("pw_bialy", q.buffer(.22).difference(q).difference(box(0, 0, L, 7.5)), .07)
        F.S.box(g, "pw_bialy", F.P(u0 - .1, v0 - .12, 0), F.t, UP, F.n, u1 - u0 + .2, .12, .14, bez=("-z",))
    F.gzyms("pw_bialy", 0, L, 9.25, [(.1, .05), (.14, .12), (.06, .16)])
    k_nr = okna(F, dict(us=us, v0=10.0, v1=12.0, w=.8, slupki=0, opaska="pw_bialy", parapet="pw_bialy", nad="trojkat", rygiel=.3), k_nr)
    F.gzyms("pw_bialy", 0, L, 12.85, [(.08, .05), (.1, .1)])
    k_nr = okna(F, dict(us=us, v0=13.1, v1=14.7, w=.8, slupki=0, opaska="pw_bialy", parapet="pw_bialy", rygiel=.3), k_nr)
    F.gzyms("pw_bialy", 0, L, YE - .25, [(.12, .06), (.16, .16), (.08, .22)])
    # wykusz ze skośnymi bokami: od wspornika nad łukami (9,6) do 16,2, okna w osi okien bocznych, górne łukowe
    wu0, wu1, d_ = c - 1.3, c + 1.3, .8
    pl = [(wu0, 0), (wu0 + .45, -d_), (wu1 - .45, -d_), (wu1, 0)]
    y0w, y1w = 9.6, 16.2
    for k in range(3):
        (ua, ta), (ub, tb) = pl[k], pl[k + 1]
        a3 = U.P(s0 + ua, y0w, ta); b3 = U.P(s0 + ub, y0w, tb)
        nn = nrm(np.cross(b3 - a3, UP)); nn = nn if np.dot(nn, -U.T3) > 0 else -nn
        Ls = float(np.linalg.norm(b3 - a3)); Fw = Lico(S, g, a3, nrm(b3 - a3), nn, Ls)
        if k == 1:
            r = Ls / 2 - .22
            qs = [box(.22, 10.2 - y0w, Ls - .22, 12.0 - y0w),
                  Polygon([(.22, 13.7 - y0w), (Ls - .22, 13.7 - y0w)] + [(Ls / 2 + r * math.cos(t), 15.6 - r - y0w + r * math.sin(t)) for t in np.linspace(0, math.pi, 13)][1:-1] + [(.22, 15.6 - r - y0w)]).buffer(0)]
        else:
            qs = [box(.12, 10.2 - y0w, Ls - .12, 12.0 - y0w), box(.12, 13.7 - y0w, Ls - .12, 15.2 - y0w)]
        Fw.sciana("pl_bialy_got", 0, y1w - y0w, qs)
        for q in qs: Fw.okno(q, k_nr, gl=.12, slupki=[(q.bounds[0] + q.bounds[2]) / 2] if Ls > 1.2 else [], rygle=[q.bounds[3] - .45]); k_nr += 1
        Fw.relief("pw_bialy", box(0, 0, Ls, .5), .04)
        Fw.gzyms("pw_bialy", 0, Ls, 12.4 - y0w, [(.06, .05), (.08, .1)])
    obrys = Polygon([U.plan(s0 + u, t) for u, t in pl]).buffer(0)
    for (yy, kier) in ((y0w, -1), (y1w, 1)):
        P_ = [np.array([x, yy, z]) for x, z in list(obrys.exterior.coords)[:-1]]; cc = np.mean(P_, 0)
        for k in range(len(P_)):
            a3, b3 = P_[k], P_[(k + 1) % len(P_)]
            S.tri_list(g, "pw_bialy", [cc, a3, b3] if np.dot(np.cross(a3 - cc, b3 - cc), UP * kier) > 0 else [cc, b3, a3], UP * kier, U.S3, [(0, 0), (1, 0), (0, 1)], None, [0, 1, 2])
    for k in range(3):                                                                         # wspornik schodkowy między łukami
        S.box(g, "pw_bialy", U.P(s0 + wu0 + .35 + k * .35, y0w - .22 * (k + 1), -(d_ - .1) * (1 - k / 3)), U.S3, UP, U.T3, wu1 - wu0 - .7 - k * .7, .22, (d_ - .1) * (1 - k / 3) + .02)
    tralki_pas(S, g, U.P(s0 + wu0 + .5, y1w, -d_ + .12), U.S3, -U.T3, wu1 - wu0 - 1.0, h=.8)
    # szczyt trójkątny (ok. 61°) ze sterczynami na stopkach i koroną; drzwi na balkon wykusza i okienko
    Fg = Lico(S, g, U.P(s0, YE, -.02), U.S3, -U.T3, L)
    hs = lambda u: .5 + (min(u, L - u)) * 1.84                                               # linia krawędzi szczytu
    st = [(0, 0), (0, .5), (.8, hs(.8)), (1.76, hs(1.76)), (2.65, hs(2.65)), (c - .42, 5.5), (c - .42, 6.1), (c - .16, 6.1), (c - .16, 6.8)]
    st += [(L - u, v) for (u, v) in st[::-1]]
    szczyt = Polygon(st).buffer(0)
    okn_sz = [box(c - .45, y1w - YE + .05, c + .45, y1w - YE + 2.0),
              Polygon([(c - .28, 3.7), (c + .28, 3.7)] + [(c + .28 * math.cos(a), 4.5 + .28 * math.sin(a)) for a in np.linspace(0, math.pi, 9)][1:-1] + [(c - .28, 4.5)]).buffer(0)]
    Fg.tri("pl_bialy_got", szczyt.difference(unary_union(okn_sz)))
    Lico(S, g, U.P(s0, YE, .35), U.S3, -U.T3, L).tri("pl_bialy_got", szczyt, kier=-1)
    for q in okn_sz:
        Fg.osciez("pl_bialy_got", q, .2); szyba(S, g, Fg.o, Fg.t, Fg.n, q, .23, 9)
    Fg.relief("pw_bialy", szczyt.difference(szczyt.buffer(-.15)), .07)
    for u_ in (.8, 1.76, 2.65, L - .8, L - 1.76, L - 2.65):                                 # sterczyny
        yb = hs(u_) - .1
        b0 = Fg.P(u_ - .14, yb, .07); S.box(g, "pw_bialy", b0, Fg.t, UP, Fg.n, .28, .6, .3)
        pp = Fg.P(u_, yb + .6, -.08)
        S.rura(g, "pw_bialy", pp, pp + UP * .55, .11, seg=4)
    pp = Fg.P(c, 6.8, -.08); S.rura(g, "pw_bialy", pp, pp + UP * .5, .13, seg=4)
    return k_nr


def kremowa_l7(S, g, U, s0, s1, k_nr):
    """L7 narożnik Stefana Batorego (IMG_2674): parter z witryną, dwa wysokie piętra (I p. okna z pilastrami między,
    II p. okna z półkolistymi naczółkami), fryz z konsolami i gzyms z kostkami na ok. 14,6 m."""
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L); us = [L / 2 - 2.0, L / 2, L / 2 + 2.0]; YG = 14.4
    lok = [box(.5, .35, L - 2.0, 3.9)]; dr = box(L - 1.6, .12, L - .6, 3.6)
    otw = lok + [dr] + [box(u - .55, a, u + .55, b) for u in us for (a, b) in ((6.0, 8.3), (9.9, 12.2))]
    F.sciana("cokol4", 0, .35, otw); F.sciana("pl_krem7", .35, YG + .9, otw)
    boniowanie(F, "pl_krem7", .35, 4.7, lok + [dr], krok=.42)
    F.okno(lok[0], k_nr, gl=.22, mat_ramy="rama_witryny", slupki=[(L - 2.5) / 2 + .5], rygle=[3.1]); k_nr += 1
    F.drzwi(dr, "rama_witryny", gl=.22, szklo=box(L - 1.45, .3, L - .75, 3.4), k_nr=k_nr); k_nr += 1
    F.gzyms("pw_bialy", 0, L, 4.8, [(.12, .06), (.16, .15)])
    k_nr = okna(F, dict(us=us, v0=6.0, v1=8.3, w=1.1, opaska="pw_bialy", parapet="pw_bialy", nad="gzyms"), k_nr)
    for p in [(us[0] + us[1]) / 2, (us[1] + us[2]) / 2, .3, L - .3]:
        F.relief("pw_bialy", box(p - .2, 5.6, p + .2, 9.1), .06)
    F.gzyms("pw_bialy", 0, L + .3, 9.15, [(.1, .05), (.14, .12), (.06, .15)])
    k_nr = okna(F, dict(us=us, v0=9.9, v1=12.2, w=1.1, opaska="pw_bialy", parapet="pw_bialy"), k_nr)
    for u in us:                                                                               # półkoliste naczółki z muszlą
        r = .78; top = 12.35
        F.relief("pw_bialy", Polygon([(u + r * math.cos(a), top + r * .7 * math.sin(a)) for a in np.linspace(0, math.pi, 15)]).buffer(0), .08)
        F.relief("pl_krem7", Polygon([(u + .45 * math.cos(a), top + .05 + .4 * math.sin(a)) for a in np.linspace(0, math.pi, 11)]).buffer(0), .1)
    for u in np.arange(.4, L, .9): F.relief("pw_bialy", box(u - .09, 13.3, u + .09, YG - .02), .12)   # konsole fryzu
    F.gzyms("pw_bialy", 0, L + .45, YG, [(.1, .05), (.12, .12)])
    for u in np.arange(.15, L + .3, .28): S.box(g, "pw_bialy", F.P(u, YG + .22, 0), F.t, UP, F.n, .14, .16, .16)
    F.gzyms("pw_bialy", 0, L + .45, YG + .38, [(.1, .2), (.18, .4), (.06, .45)])
    # bok od Stefana Batorego (pierwsze 13 m): te same pasy pięter
    D = GLEB["L7"]; Fb = Lico(S, g, U.P(s1, 0, 0), U.T3, U.S3, D)
    ts = [2.2, 5.2, 8.2, 11.0]
    ob = [box(t - .55, a, t + .55, b) for t in ts for (a, b) in ((6.0, 8.3), (9.9, 12.2))] + [box(t - .7, .6, t + .7, 3.6) for t in ts]
    Fb.sciana("cokol4", 0, .35, ob); Fb.sciana("pl_krem7", .35, YG + .9, ob)
    for q in ob: Fb.okno(q, k_nr, gl=.18); k_nr += 1
    for v in (4.8, 9.15): Fb.gzyms("pw_bialy", 0, D, v, [(.08, .05), (.12, .12)])
    Fb.gzyms("pw_bialy", 0, D, YG, [(.1, .05), (.12, .12), (.18, .4), (.06, .45)])
    return k_nr


# ---------------------------------------------------------------- Z1 narożnik Jana Kazimierza × Zaułek
def zaulek_z1(S, g, P_osm, k_nr):
    """Jana Kazimierza od narożnika biblioteki na południe (IMG_2661–2665): brama z łukiem (wrota w romby, promieniste
    spoiny), boniowane lizeny, drzwi z naświetlem na 5 granitowych stopniach z latarnią, 2 kondygnacje, cokół z granitu.
    Fasada = bok obrysu zwrócony najbardziej na wschód (ku ulicy); u = 0 od strony Zaułka, u = Ld przy bibliotece."""
    from shapely.geometry.polygon import orient
    Q = orient(P_osm.simplify(.6), 1.0); pts = list(Q.exterior.coords)
    def ocena(p0, p1):
        dx, dz = p1[0] - p0[0], p1[1] - p0[1]; l_ = math.hypot(dx, dz)
        return l_ * max(0.0, dz / max(l_, 1e-6))                                               # normalna zewn. (dz, -dx)/l: składowa x = dz/l
    a, b = max(zip(pts, pts[1:]), key=lambda e: ocena(*e)); Ld = math.hypot(b[0] - a[0], b[1] - a[1])
    a3 = np.array([a[0], 0., a[1]]); b3 = np.array([b[0], 0., b[1]]); t = nrm(b3 - a3); n = nrm(np.cross(UP, t))
    if Q.contains(Point(*((a3 + b3) / 2 + n * .5)[[0, 2]])): n = -n
    if np.dot(np.cross(UP, -n), t) < 0: a3, b3, t = b3, a3, -t                                 # t w prawo patrząc z ulicy (na północ)
    F = Lico(S, g, a3, t, n, Ld)
    H = 8.2
    if Ld < 12:
        drzwi_u = 1.45; lz = [(2.75, 3.35), (Ld - .7, Ld)]
        brama_u = (3.35 + Ld - .7) / 2; rb = min(1.75, (Ld - .7 - 3.35) / 2 - .15)
        us1 = [drzwi_u, brama_u]; us0 = []
    else:
        drzwi_u, brama_u, rb = Ld * .36, Ld - 2.5, 1.75
        lz = [(0, .6), (brama_u - rb - .9, brama_u - rb - .3), (Ld - .7, Ld)]
        us0 = [u for u in np.arange(1.6, Ld - 1.0, 2.9) if abs(u - brama_u) > rb + .9 and abs(u - drzwi_u) > 1.4]; us1 = us0 + [drzwi_u, brama_u]
    ys = 2.6                                                                                   # wezgłowie łuku bramy
    br = Polygon([(brama_u - rb, .12), (brama_u + rb, .12)] + [(brama_u + rb * math.cos(x), ys + rb * math.sin(x)) for x in np.linspace(0, math.pi, 17)][1:-1] + [(brama_u - rb, ys)]).buffer(0)
    dz = box(drzwi_u - .6, .95, drzwi_u + .6, 3.55); nsw = box(drzwi_u - .6, 3.62, drzwi_u + .6, 4.05)
    o0 = [box(u - .55, 1.6, u + .55, 3.4) for u in us0]; o1 = [box(u - .55, 5.0, u + .55, 6.85) for u in us1]
    otw = o0 + o1 + [br, dz, nsw]
    F.sciana("pl_granit_jasny", 0, .95, otw); F.sciana("pl_zaulek", .95, H + .3, otw)
    for q in o0 + o1:
        F.okno(q, k_nr, gl=.2, slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .5]); k_nr += 1
        F.relief("pw_bialy", q.buffer(.1, join_style=2).difference(q).difference(box(-1, 0, Ld + 1, q.bounds[1])), .04)
        F.S.box(g, "pw_bialy", F.P(q.bounds[0] - .14, q.bounds[1] - .1, 0), F.t, UP, F.n, q.bounds[2] - q.bounds[0] + .28, .1, .12, bez=("-z",))
    # brama: wrota z płaskorzeźbą rombów, ościeże, promieniste spoiny i klucz
    F.drzwi(br, "pl_wrota", gl=.35); F.osciez("pl_zaulek", br, .35)
    Fw = Lico(S, g, F.o - F.n * .34, F.t, F.n, Ld)
    for cu in np.arange(brama_u - rb + .45, brama_u + rb - .3, .88):
        for cv in np.arange(.65, ys + rb - .3, .88):
            rom = Polygon([(cu, cv - .4), (cu + .4, cv), (cu, cv + .4), (cu - .4, cv)])
            if br.buffer(-.08).contains(rom):                                       # płycina: rama, trzy romby schodkowo (IMG_2663–2664)
                rr = lambda r_: Polygon([(cu, cv - r_), (cu + r_, cv), (cu, cv + r_), (cu - r_, cv)])
                pl_ = box(cu - .44, cv - .44, cu + .44, cv + .44).intersection(br.buffer(-.02))
                Fw.relief("pl_wrota", pl_.difference(box(cu - .37, cv - .37, cu + .37, cv + .37)), .06)
                Fw.relief("pl_wrota_cien", box(cu - .37, cv - .37, cu + .37, cv + .37), .01)   # tło płyciny ciemniejsze (cień w zagłębieniu)
                Fw.relief("pl_wrota", rr(.36).difference(rr(.28)), .045)
                Fw.relief("pl_wrota", rr(.22).difference(rr(.14)), .065)
                Fw.relief("pl_wrota", rr(.08), .085)
    Fw.relief("pl_wrota", box(brama_u - .03, .12, brama_u + .03, ys + rb - .05).intersection(br), .02)
    for k in range(13):
        a_ = math.pi * (k + .5) / 13
        p0 = (brama_u + (rb + .05) * math.cos(a_), ys + (rb + .05) * math.sin(a_)); p1 = (brama_u + (rb + .6) * math.cos(a_), ys + (rb + .6) * math.sin(a_))
        F.relief("pw_bialy", Polygon([p0, p1, (p1[0] + .03, p1[1] + .03), (p0[0] + .03, p0[1] + .03)]).buffer(.012), .02)
    F.relief("pw_bialy", box(brama_u - .22, ys + rb - .05, brama_u + .22, ys + rb + .6), .06)
    # drzwi z naświetlem, obramienie, 5 stopni z policzkami, latarnia ścienna z lewej
    F.drzwi(dz, "pl_wrota", gl=.3, szklo=box(drzwi_u - .45, 2.6, drzwi_u + .45, 3.4), k_nr=k_nr); k_nr += 1
    F.okno(nsw, k_nr, gl=.3, slupki=[drzwi_u], rygle=[]); k_nr += 1
    F.relief("pw_bialy", box(drzwi_u - .82, .95, drzwi_u + .82, 4.25).difference(box(drzwi_u - .6, .95, drzwi_u + .6, 4.05)), .1)
    F.gzyms("pw_bialy", drzwi_u - .95, drzwi_u + .95, 4.25, [(.08, .06), (.1, .14)])
    for k in range(5):
        S.box(g, "pl_granit_jasny", F.P(drzwi_u - .85, 0, 1.5 - k * .3), F.t, UP, F.n, 1.7, .19 * (k + 1), .32)
    for su in (-1, 1):
        S.box(g, "pl_granit_jasny", F.P(drzwi_u + su * .93 - .08, 0, 0), F.t, UP, F.n, .16, 1.1, 1.8)
    S.rura(g, "latarnia_czarna", F.P(drzwi_u - 1.05, 2.9, 0), F.P(drzwi_u - 1.05, 2.9, .35), .025, seg=5)
    S.box(g, "latarnia_czarna", F.P(drzwi_u - 1.17, 2.5, .25), F.t, UP, F.n, .24, .45, .24)
    # lizeny boniowane, gzymsy
    for (u0, u1) in lz:
        F.relief("pw_bialy", box(u0, .95, u1, H), .06)
        boniowanie(F, "pw_bialy", .95, H, [], krok=.5, d=.04, u0=u0, u1=u1)
    F.gzyms("pw_bialy", 0, Ld, 4.55, [(.1, .05), (.12, .1)])
    F.gzyms("pw_bialy", 0, Ld, H, [(.12, .06), (.14, .16), (.1, .3)])
    return k_nr, (a3, b3, t, n, Ld, H)


# ---------------------------------------------------------------- dachy i boki
def prof_dwuspad(D, okap, kal, o=.3):
    k = (kal - okap) / (D / 2 + o); y0 = okap + o * k
    return Polygon([(0, 0), (D, 0), (D, y0), (D / 2, kal), (0, y0)])


def dach_dwuspad(S, g, U, s0, s1, D, okap, kal, mat="pw_dachowka", o=.3, koperta=(False, False), z_rynnami=True):
    E = lambda s, t: U.P(s, okap, t); K = lambda s: U.P(s, kal, D / 2)
    h = D / 2 + o
    ka = s0 + (h if koperta[0] else 0); kb = s1 - (h if koperta[1] else 0)
    sa = s0 - (o if koperta[0] else 0); sb = s1 + (o if koperta[1] else 0)
    polac(S, g, mat, [E(sa, -o), E(sb, -o), K(kb), K(ka)])
    polac(S, g, mat, [E(sa, D + o), K(ka), K(kb), E(sb, D + o)])
    if koperta[0]: polac(S, g, mat, [E(sa, -o), K(ka), E(sa, D + o)])
    if koperta[1]: polac(S, g, mat, [E(sb, -o), E(sb, D + o), K(kb)])
    plaski_wielokat(S, g, "opaska", [E(sa, -o), E(sb, -o), E(sb, 0), E(sa, 0)], -UP)
    # 8.12 („rynny… detale wszędzie”): rynna na okapie od placu / ulicy i od podwórza, rura spustowa na granicy z sąsiednią
    # kamienicą (8 cm od końca — jak na pierzei wschodniej, IMG_2635–2640: rury na granicach kamienic)
    if z_rynnami:
        import rynny as RY
        pr = ((o + RY.R_RYNNA) if koperta[0] else 0.0, (o + RY.R_RYNNA) if koperta[1] else 0.0)
        RY.okap(S, g, U.P(s0, okap, 0), U.P(s1, okap, 0), -U.T3, o, 0.0, klucz=g + "%.0f" % s0, rury="koniec", przedluz=pr, od_naroznika=.08)
        RY.okap(S, g, U.P(s1, okap, D), U.P(s0, okap, D), U.T3, o, 0.0, klucz=g + "%.0f" % s0, rury="koniec", przedluz=(pr[1], pr[0]), od_naroznika=.08)


def dach_plaski(S, g, U, s0, s1, D, y, attyka=.6, mat="pl_krem7"):
    plaski_wielokat(S, g, "papa", [U.P(s0, y - .05, .1), U.P(s1, y - .05, .1), U.P(s1, y - .05, D), U.P(s0, y - .05, D)], UP)
    for (sa, sb, ta, tb) in ((s0, s1, D - .25, D),):
        S.box(g, mat, U.P(sa, y - .05, ta), U.S3, UP, U.T3, sb - sa, attyka, tb - ta)


def mansarda_l3(S, g, U, s0, s1, D):
    o = .3; yo, yl, yk, tl = 15.4, 18.0, 19.0, 1.5
    E = lambda s, t: U.P(s, yo, t); Lm = lambda s, t: U.P(s, yl, t); K = lambda s: U.P(s, yk, D / 2)
    polac(S, g, "pl_dachowka_sf", [E(s0, -o), E(s1, -o), Lm(s1, tl), Lm(s0, tl)])
    polac(S, g, "pl_dachowka_sf", [Lm(s0, tl), Lm(s1, tl), K(s1), K(s0)])
    polac(S, g, "pl_dachowka_sf", [K(s0), K(s1), Lm(s1, D - tl), Lm(s0, D - tl)])
    polac(S, g, "pl_dachowka_sf", [Lm(s0, D - tl), Lm(s1, D - tl), E(s1, D + o), E(s0, D + o)])
    k = (yl - yo) / (tl + o); L = s1 - s0
    for u in (2.3, L - 2.3):                                                               # lukarny
        w, tF = 1.2, .35; yF = yo + (tF + o) * k - .05; h = 1.5
        F = Lico(S, g, U.P(s0 + u - w / 2, yF, tF), U.S3, -U.T3, w)
        q = box(.22, .2, w - .22, 1.25); F.sciana("pl_krem_sf", 0, h, [q]); F.okno(q, 8, gl=.08, rygle=[.95])
        tB = (yF + h - yo) / k - o
        for su in (0, 1): sciana_profil(S, g, U, "pl_dachowka_sf", s0 + u - w / 2 + su * w, 1 if su else -1, Polygon([(tF, yF), (tF, yF + h), (tB, yF + h)]))
        plaski_wielokat(S, g, "obrobka", [U.P(s0 + u - w / 2 - .1, yF + h, tF - .12), U.P(s0 + u + w / 2 + .1, yF + h, tF - .12),
                                         U.P(s0 + u + w / 2 + .1, yF + h + .05, tl + .2), U.P(s0 + u - w / 2 - .1, yF + h + .05, tl + .2)], UP)


def prof_mansarda_l3(D):
    o, yo, yl, yk, tl = .3, 15.4, 18.0, 19.0, 1.5; k = (yl - yo) / (tl + o); y0 = yo + o * k
    return Polygon([(0, 0), (D, 0), (D, y0), (D - tl, yl), (D / 2, yk), (tl, yl), (0, y0)])


def zbuduj(S, polys):
    U = Uklad(polys); G = granice(U, polys); k_nr = 0
    fn = {"L1": biblioteka, "L2": zolta_l2, "L3": sfinks_l3, "L4": rozowa_l4, "L5": niebieska_l5, "L6": gotycka_l6, "L7": kremowa_l7}
    for k in KLUCZE:
        s0, s1 = G[k]; k_nr = fn[k](S, "pierzeja_%s" % k.lower(), U, s0, s1, k_nr)
    # profile przekrojów (t, y) do ścian bocznych i dachy
    PR = {"L1": prof_dwuspad(GLEB["L1"], 11.3, 15.6, .4), "L2": box(0, 0, GLEB["L2"], 15.2), "L3": prof_mansarda_l3(GLEB["L3"]),
          "L4": box(0, 0, GLEB["L4"], 15.0), "L5": box(0, 0, GLEB["L5"], 15.6), "L6": box(0, 0, GLEB["L6"], YE_L6), "L7": box(0, 0, GLEB["L7"], 15.3)}
    s0, s1 = G["L1"]; dach_dwuspad(S, "pierzeja_l1", U, s0, s1, GLEB["L1"], 11.3, 15.6, "pw_dachowka", .4, (True, False))
    k_nr = biblioteka_bok(S, "pierzeja_l1", U, s0, GLEB["L1"], k_nr)
    s0, s1 = G["L2"]; dach_plaski(S, "pierzeja_l2", U, s0, s1, GLEB["L2"], 15.2, mat="pl_zolta2")
    s0, s1 = G["L3"]; mansarda_l3(S, "pierzeja_l3", U, s0, s1, GLEB["L3"])
    s0, s1 = G["L4"]; dach_plaski(S, "pierzeja_l4", U, s0, s1, GLEB["L4"], 15.0, mat="pl_rozowa")
    s0, s1 = G["L5"]; dach_plaski(S, "pierzeja_l5", U, s0, s1, GLEB["L5"], 15.6, mat="pl_nieb")
    s0, s1 = G["L6"]; dach_plaski(S, "pierzeja_l6", U, s0, s1, GLEB["L6"], YE_L6, mat="pl_bialy_got")
    s0, s1 = G["L7"]; dach_plaski(S, "pierzeja_l7", U, s0, s1, GLEB["L7"], 15.3, mat="pl_krem7")
    mat_boku = {"L1": "pl_bib", "L2": "pl_zolta2", "L3": "pl_krem_sf", "L4": "pl_rozowa", "L5": "pl_nieb", "L6": "pl_bialy_got", "L7": "pl_krem7"}
    for ka, kb in zip(KLUCZE, KLUCZE[1:]):
        sb = G[ka][1]
        sciana_profil(S, "pierzeja_%s" % ka.lower(), U, mat_boku[ka], sb, 1, PR[ka].difference(PR[kb]))
        sciana_profil(S, "pierzeja_%s" % kb.lower(), U, mat_boku[kb], sb, -1, PR[kb].difference(PR[ka]))
    for k in KLUCZE:                                                                               # tyły od podwórza
        s0, s1 = G[k]; H = {"L1": 11.3, "L2": 15.2, "L3": 15.4, "L4": 15.0, "L5": 15.6, "L6": YE_L6, "L7": 15.3}[k]
        k_nr = PW.tyl(S, "pierzeja_%s" % k.lower(), U, s0, s1, GLEB[k], H, mat_boku[k], (1.2, 5.6, 9.2, 12.4) if H > 13 else (1.2, 5.0, 8.6), k_nr)
    for k, s_ in (("L3", .6), ("L4", .5), ("L5", .5), ("L7", .5)):
        komin(S, "pierzeja_%s" % k.lower(), U, G[k][0] + s_, 4.0, {"L3": 18.6, "L4": 14.9, "L5": 15.5, "L7": 15.2}[k], 1.4)
    bryly = {k: U.prostokat(G[k][0], G[k][1], -.1, GLEB[k]) for k in G}
    # narożnik: Z1 na obrysie OSM (cały — krótki budynek), dach dwuspadowy ze ścianami szczytowymi
    Pz = polys.get(OSM["zaulek"])
    if Pz is not None:
        if polys.get(OSM["brama"]) is not None: Pz = unary_union([Pz, polys[OSM["brama"]]]).buffer(.05, join_style=2).buffer(-.05, join_style=2)
        if Pz.geom_type != "Polygon": Pz = max(Pz.geoms, key=lambda q: q.area)
        k_nr, (a3, b3, t, n, Ld, H) = zaulek_z1(S, "pierzeja_z1", Pz, k_nr)
        from shapely.geometry.polygon import orient
        Q = orient(Pz.simplify(.3), 1.0)
        dl = 6.5                                                                               # głębokość od fasady (brama przy bibliotece ma ok. 4 m)
        A_ = a3 - n * 0; T_ = -n
        Uz = PW.Uklad.__new__(PW.Uklad); Uz.A = np.array([a3[0], a3[2]]); Uz.es = np.array([t[0], t[2]]); Uz.et = np.array([T_[0], T_[2]])
        Uz.S3 = t; Uz.T3 = T_; Uz.L = Ld
        dach_dwuspad(S, "pierzeja_z1", Uz, 0, Ld, dl, H + .3, H + 4.4, "pw_dachowka", .3, (False, False))
        for se, kier in ((0, -1), (Ld, 1)):
            sciana_profil(S, "pierzeja_z1", Uz, "pl_zaulek", se, kier, prof_dwuspad(dl, H + .3, H + 4.4, .3))
        k_nr = PW.tyl(S, "pierzeja_z1", Uz, 0, Ld, dl, H + .3, "pl_zaulek", (1.4, 5.0), k_nr)
        bryly["Z1"] = Uz.prostokat(0, Ld, 0, dl)
    return bryly, U, G
