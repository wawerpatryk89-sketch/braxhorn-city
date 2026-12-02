"""Plac Teatralny i Focha przy Moście Staromiejskim — 1:1 wg zdjęć właściciela IMG_2885–2897 (2.12.2026, 00:37–00:38:
„ciąg dalszy Starego Rynku, Mostowa i wszystko, co jest na zdjęciach, nic więcej”).

Budynki (OSM, obrysy bez zmian):
  • Jagiellońska 2 (IMG_2892, 2893, 2897): łukowa fasada od placu, parter i I p. z okładziny kamiennej — arkady
    z łukami, okna I p. dzielone białymi kolumnami; wyżej biały tynk, fartuchy z tralkami, poddasze w mansardzie
    z lukarnami; wielki pisany napis 3D „Savoy” na łuku (decyzja właściciela 2.12, 01:31: „tak zrób, ten napis”).
  • Plac Teatralny 4 (IMG_2892): modernistyczny, szaroniebieski — parter i I p. z dużymi oknami, wyżej cztery lizeny
    i pionowe pasma wąskich okien, środek zwieńczony łukowym szczytem.
  • Stary Port 1, kamienica Rosenthala (IMG_2885, 2886, 2892): różowa, neobarokowa — białe obramienia, naczółki,
    okna półkoliste II–III p., balkony kute, wykusz na narożniku, attyka; od Starego Portu parter z oknami
    półkolistymi i złotym napisem BANK.
  • Focha 2, kamienica Zweiningera (IMG_2890, 2895, 2896): secesyjna, szarobeżowa, zaokrąglony narożnik z arkadami
    (pasaż ze sklepami), zielony miedziany wykusz, kopułka z latarnią, miedziany szczyt od Focha.
  • Focha 4 (biała, neobarokowa, szczyt z łukiem, sklepy z czerwonymi szyldami), Focha 6 (niska, dwie kondygnacje,
    czerwona dachówka z lukarnami, witryny w ciemnoczerwonych ramach), Focha 8 (piaskowa, naczółki), Focha 10
    (szarobeżowa, dwa szczyty niderlandzkie z wolutami, wykusz) — IMG_2889–2891.
Nazwy firm zmienione (zasada właściciela). Focha 2 buduje zabytki.py (arkady, wykusze, wieżyczka) — tu tylko na zapas."""

import math

import numpy as np
from shapely import affinity
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

from kit import UP, nrm
from pierzeja_wsch import Lico, _czesci, plaski_wielokat, polac
from pierzeja_pld import okna, boniowanie, tralki_pas
from pierzeja_pn import lico, obram, gzyms_glowny, balkon, lizeny, luk, reszta_scian, dach, dach_spadzisty, stozek
import szyldy3d as SZ

OSM = {"savoy": "w139275357", "pt4": "w506545748", "sp1": "w139275366", "f2": "w139749967", "f4": "w139749972",
       "f6": "w139749959", "f8": "w139749950", "f10": "w139749916"}
WSZYSTKIE = set(OSM.values())
# lica (łamane po wierzchołkach OSM, kolejność dowolna — Ciag ustawia lewą→prawą dla patrzącego)
LICA = {
    "savoy": [(-33.2, -21.7), (-37.0, -22.5), (-40.6, -23.3), (-43.8, -24.5), (-46.0, -26.0), (-48.7, -28.4), (-50.2, -30.4),
              (-51.4, -32.3), (-52.4, -33.9), (-54.6, -37.3), (-56.8, -41.0)],
    "savoy_pn": [(-10.6, -29.1), (-33.2, -21.7)],
    "pt4": [(-66.1, -54.8), (-56.8, -41.0)],
    "sp1": [(-66.1, -54.8), (-78.6, -74.3)],
    "sp1_rog": [(-78.6, -74.3), (-77.9, -76.0)],
    "sp1_pld": [(-77.9, -76.0), (-49.3, -88.7)],
    "f2": [(-61.9, -2.9), (-48.5, -6.6)],
    "f2_rog": [(-48.5, -6.6), (-46.7, -6.9), (-44.4, -6.2), (-43.2, -5.7), (-41.7, -4.1)],
    "f2_gd": [(-41.7, -4.1), (-35.0, 7.8)],
    "f4": [(-74.4, 1.0), (-65.6, -1.7), (-61.9, -2.9)],
    "f6": [(-86.2, 3.8), (-74.5, 0.6)],
    "f8": [(-96.8, 7.0), (-86.2, 3.8)],
    "f10": [(-116.8, 12.6), (-96.8, 7.0)],
}
H = {"savoy": 20.6, "pt4": 19.8, "sp1": 18.6, "f2": 17.6, "f4": 19.2, "f6": 8.2, "f8": 15.6, "f10": 15.8}


def _snap(P, pts):
    """Punkty łamanej przyciągnięte do najbliższych wierzchołków obrysu OSM (bez szczelin między licem a ścianami)."""
    V = list(P.exterior.coords)[:-1]
    return [min(V, key=lambda v: math.hypot(v[0] - x, v[1] - z)) for x, z in pts]


class Ciag:
    """Fasada wzdłuż łamanej: lica na kolejnych odcinkach, wspólna współrzędna u (od lewej dla patrzącego z ulicy)."""

    def __init__(self, S, g, P, pts):
        pts = _snap(P, pts)
        F0 = lico(S, g, P, pts[0], pts[1])
        if math.hypot(F0.o[0] - pts[0][0], F0.o[2] - pts[0][1]) > .01: pts = pts[::-1]
        self.seg, u = [], 0.0
        for a, b in zip(pts, pts[1:]):
            if math.hypot(b[0] - a[0], b[1] - a[1]) < .05: continue
            F = lico(S, g, P, a, b); self.seg.append((u, F)); u += F.L
        self.L, self.S, self.g = u, S, g

    def gdzie(self, u):
        for us, F in self.seg:
            if us - 1e-6 <= u <= us + F.L + 1e-6: return us, F
        return self.seg[-1]

    def _lok(self, poly, us, F):
        q = affinity.translate(poly, -us).intersection(box(0, -50, F.L, 99))
        return [p for p in _czesci(q) if p.area > 1e-4]

    def sciana(self, mat, v0, v1, otw=()):
        for us, F in self.seg:
            loc = [p for q in otw for p in self._lok(q, us, F)]
            F.sciana(mat, v0, v1, loc)

    def relief(self, mat, poly, d, w0=0.0):
        for us, F in self.seg:
            for p in self._lok(poly, us, F): F.relief(mat, p, d, w0=w0)

    def gzyms(self, mat, v, profil, u0=0.0, u1=None):
        u1 = self.L if u1 is None else u1
        for us, F in self.seg:
            a, b = max(0.0, u0 - us), min(F.L, u1 - us)
            if b - a > .05: F.gzyms(mat, a, b, v, profil)

    def okna(self, k_nr, us_, v0, v1, w, **kw):
        for u in us_:
            us, F = self.gdzie(u)
            k_nr = okna(F, dict(us=[u - us], v0=v0, v1=v1, w=w, **kw), k_nr)
        return k_nr

    def lokalnie(self, u):
        us, F = self.gdzie(u); return F, u - us


def otwory(us, rzedy, w, luk_=False):
    o = []
    for v0, v1 in rzedy:
        for u in us:
            if luk_:
                r = w / 2; vs = v1 - r
                o.append(Polygon([(u - r, v0), (u + r, v0)] + [(u + r * math.cos(a), vs + r * math.sin(a)) for a in np.linspace(0, math.pi, 13)][1:-1] + [(u - r, vs)]).buffer(0))
            else:
                o.append(box(u - w / 2, v0, u + w / 2, v1))
    return o


def arkada(F, luki, gl, mat, mat_tyl, k_nr, v_sufit, witryny=()):
    """Pasaż za arkadami prostego lica F: tylna ściana z witrynami (w głębi gl), posadzka, strop, ściany końcowe.
    luki — wielokąty otworów (u, v), witryny — prostokąty na tylnej ścianie."""
    if not luki: return k_nr
    u0 = min(q.bounds[0] for q in luki) - .35; u1 = max(q.bounds[2] for q in luki) + .35
    u0, u1 = max(u0, .05), min(u1, F.L - .05)
    v_sufit = max(v_sufit, max(q.bounds[3] for q in luki) + .03)
    T = Lico(F.S, F.g, F.o - F.n * gl, F.t, F.n, F.L)
    T.sciana(mat_tyl, 0, v_sufit, list(witryny), u0=u0, u1=u1)
    for q in witryny:
        T.okno(q, k_nr, gl=.12, mat_ramy="pt_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .5]); k_nr += 1
    P = lambda u, v, w: F.P(u, v, w)
    plaski_wielokat(F.S, F.g, "pl_granit_jasny", [P(u0, .02, -.05), P(u1, .02, -.05), P(u1, .02, -gl), P(u0, .02, -gl)], UP)
    plaski_wielokat(F.S, F.g, mat, [P(u0, v_sufit, -.05), P(u1, v_sufit, -.05), P(u1, v_sufit, -gl), P(u0, v_sufit, -gl)], -UP)
    for u, kk in ((u0, F.t), (u1, -F.t)):
        plaski_wielokat(F.S, F.g, mat, [P(u, 0, -.05), P(u, 0, -gl), P(u, v_sufit, -gl), P(u, v_sufit, -.05)], kk)
    return k_nr


def kolumny(F, u0, u1, v0, v1, n, mat="pt_kolumna", r=.1, w=.12):
    """n kolumn (z bazą i głowicą) w otworze okna, przed szybą."""
    for k in range(n):
        u = u0 + (u1 - u0) * (k + 1) / (n + 1)
        F.S.rura(F.g, mat, F.P(u, v0 + .12, w), F.P(u, v1 - .14, w), r, seg=10)
        F.S.box(F.g, mat, F.P(u - r - .04, v0, w - r - .04), F.t, UP, -F.n, 2 * r + .08, .12, 2 * r + .08)
        F.S.box(F.g, mat, F.P(u - r - .05, v1 - .14, w - r - .05), F.t, UP, -F.n, 2 * r + .1, .14, 2 * r + .1)


def mansarda(F, Hh, osie, h=3.2, gl=3.0, mat="pz_dachowka", mat_luk="pw_bialy", k_nr=0, luk_w=1.0):
    """Mansarda nad gzymsem lica F: połać od lica (w −0,1) do w −gl (wys. h), płaski wierzch, lukarny w osiach."""
    S, g, L = F.S, F.g, F.L
    R = lambda u, w, y: F.P(u, y, w)
    polac(S, g, mat, [R(0, -.1, Hh), R(L, -.1, Hh), R(L, -gl, Hh + h), R(0, -gl, Hh + h)])
    polac(S, g, "papa", [R(0, -gl, Hh + h), R(L, -gl, Hh + h), R(L, -gl - 3.0, Hh + h), R(0, -gl - 3.0, Hh + h)])
    for u, kk in ((0, -F.t), (L, F.t)):
        plaski_wielokat(S, g, "pn_oficyna", [R(u, -.1, Hh), R(u, -gl - 3.0, Hh), R(u, -gl - 3.0, Hh + h), R(u, -gl, Hh + h)], kk)
    for u in osie:
        if u - luk_w / 2 - .25 < 0 or u + luk_w / 2 + .25 > L: continue
        w_ = -.75; o_ = F.o + F.n * w_ + UP * 0
        D = Lico(S, g, o_, F.t, F.n, L)
        q = box(u - luk_w / 2, Hh + .55, u + luk_w / 2, Hh + 1.75)
        D.sciana(mat_luk, Hh + .3, Hh + 2.05, [q], u0=u - luk_w / 2 - .22, u1=u + luk_w / 2 + .22)
        D.okno(q, k_nr, gl=.1, mat_ramy="pz_rama", slupki=[u], rygle=[Hh + 1.35]); k_nr += 1
        S.box(g, mat_luk, R(u - luk_w / 2 - .22, w_, Hh + .3), F.t, UP, -F.n, luk_w + .44, 1.75, 1.5, bez=("-z",))   # bryła lukarny
        a, b = R(u - luk_w / 2 - .32, w_ + .12, Hh + 2.05), R(u + luk_w / 2 + .32, w_ + .12, Hh + 2.05)       # daszek dwuspadowy
        k_ = R(u, w_ + .12, Hh + 2.5); a2, b2, k2 = a - F.n * 1.5, b - F.n * 1.5, k_ - F.n * 1.5
        polac(S, g, mat, [a, k_, k2, a2]); polac(S, g, mat, [k_, b, b2, k2])
        plaski_wielokat(S, g, mat_luk, [a, b, k_], F.n)
    return k_nr


def rotunda(S, g, P, c, R, v0, v1, rzedy, mat, orn, k_nr, n=14, w=.85, gzymsy=(), podzial=None):
    """Okrągła wieżyczka narożna: ściany wieloboku (fasety poza obrysem), okno na każdej fasecie w każdym rzędzie."""
    Pb = P.buffer(-.05)
    for i in range(n):
        a0, a1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
        p0 = np.array([c[0] + R * math.cos(a0), 0., c[1] + R * math.sin(a0)]); p1 = np.array([c[0] + R * math.cos(a1), 0., c[1] + R * math.sin(a1)])
        m = (p0 + p1) / 2
        if Pb.contains(Point(m[0], m[2])): continue
        L = float(np.linalg.norm(p1 - p0)); t = (p1 - p0) / L; nn = nrm(np.array([m[0] - c[0], 0., m[2] - c[1]]))
        o = p0
        if np.dot(np.cross(nn, UP), t) < 0: o, t = p1, -t
        F = Lico(S, g, o, t, nn, L)
        q = [box(L / 2 - w / 2, a, L / 2 + w / 2, b) for a, b in rzedy]
        if podzial:
            vp, mp = podzial
            F.sciana(mp, v0, vp, [x for x in q if x.bounds[3] <= vp]); F.sciana(mat, vp, v1, [x for x in q if x.bounds[3] > vp])
            for v in np.arange(.55, vp, .55): F.gzyms(mp, -.02, L + .02, v, [(.025, .015)])
        else:
            F.sciana(mat, v0, v1, q)
        for qq in q: F.okno(qq, k_nr, gl=.16, mat_ramy="pt_rama", slupki=[L / 2], rygle=[qq.bounds[3] - .45]); k_nr += 1
        for v, prof in gzymsy: F.gzyms(orn, -.02, L + .02, v, prof)
    return k_nr


def szczyt(F, u0, u1, v0, poly, mat, otw=(), k_nr=0, gr=.4):
    """Szczyt (ściana nad gzymsem) o kształcie poly (u, v), grubość gr, z otworami okien."""
    W = poly
    for q in otw: W = W.difference(q)
    F.tri(mat, W, w=0)
    F.tri(mat, poly, w=-gr, kier=-1.0)
    b = poly.exterior.coords
    for (a0, b0), (a1, b1) in zip(list(b), list(b)[1:]):
        if b0 < v0 + .01 and b1 < v0 + .01: continue
        p0, p1 = F.P(a0, b0, 0), F.P(a1, b1, 0)
        e = nrm(p1 - p0); kk = nrm(np.cross(e, F.n))
        if poly.buffer(1e-6).contains(Point((a0 + a1) / 2 + float(np.dot(kk, F.t)) * .01, (b0 + b1) / 2 + float(kk[1]) * .01)): kk = -kk
        F.S.quad(F.g, mat, p0, p1, F.P(a1, b1, -gr), F.P(a0, b0, -gr), kier=kk)
    for q in otw: F.okno(q, k_nr, gl=.14, mat_ramy="pz_rama"); k_nr += 1
    return k_nr


# ======================================================================= Savoy
def savoy(C, k_nr, S, g, P):
    Hh = H["savoy"]; L = C.L
    # osie: po jednej na odcinku ≥ 2,4 m (łuk), środek odcinka
    osie = [us + F.L / 2 for us, F in C.seg if F.L >= 2.4]
    wa = {round(u, 2): min(2.9, C.gdzie(u)[1].L - .7) for u in osie}
    luki = [luk(u, 0, wa[round(u, 2)] / 2, 3.0) for u in osie]
    okI = [box(u - wa[round(u, 2)] / 2 + .1, 5.2, u + wa[round(u, 2)] / 2 - .1, 7.3) for u in osie]
    rz = ((8.7, 10.5), (11.7, 13.5), (14.6, 16.3))
    o_g = otwory(osie, rz, 1.25)
    o_p = otwory(osie, ((17.6, 19.0),), 1.0)
    C.sciana("pt_kamien", 0, 8.0, luki + okI)
    C.sciana("pt_savoy", 8.0, Hh, o_g + o_p)
    for us, F in C.seg:                                                 # arkady i okna I p. z kolumnami
        lk = [affinity.translate(q, -us) for q in luki if us <= q.centroid.x <= us + F.L]
        for q in lk: F.osciez("pt_kamien", q, .45); F.relief("pt_kamien", q.buffer(.22, join_style=2).difference(q).difference(box(-1, -1, F.L + 1, .01)), .06)
        wit = [box(q.bounds[0] + .15, .3, q.bounds[2] - .15, 3.2) for q in lk]
        k_nr = arkada(F, lk, 3.0, "pt_kamien", "pt_kamien", k_nr, 4.3, wit)
        for q in okI:
            if not (us <= q.centroid.x <= us + F.L): continue
            ql = affinity.translate(q, -us); a, b, c_, d_ = ql.bounds
            F.okno(ql, k_nr, gl=.35, mat_osc="pt_kamien", mat_ramy="pt_rama", slupki=[a + (c_ - a) * k / 4 for k in (1, 2, 3)], rygle=[d_ - .6]); k_nr += 1
            kolumny(F, a, c_, b, d_, 3)
    for us, F in C.seg:
        for v in np.arange(.55, 7.8, .55): F.gzyms("pt_kamien", 0, F.L, v, [(.025, .015)])       # fugi okładziny
    C.gzyms("pt_kamien", 0.0, [(.3, .04)])
    C.gzyms("pt_kamien", 7.75, [(.1, .08), (.16, .2), (.06, .24)])
    k_nr = C.okna(k_nr, osie, rz[0][0], rz[0][1], 1.25, rama="pt_rama", opaska="pt_savoy_orn", parapet="pt_savoy_orn", nad="gzyms", nad_mat="pt_savoy_orn", gl=.2)
    k_nr = C.okna(k_nr, osie, rz[1][0], rz[1][1], 1.25, rama="pt_rama", opaska="pt_savoy_orn", parapet="pt_savoy_orn", gl=.2)
    k_nr = C.okna(k_nr, osie, rz[2][0], rz[2][1], 1.25, rama="pt_rama", opaska="pt_savoy_orn", parapet="pt_savoy_orn", gl=.2)
    k_nr = C.okna(k_nr, osie, 17.6, 19.0, 1.0, rama="pt_rama", opaska="pt_savoy_orn", gl=.18)
    for u in osie:                                                      # fartuchy z tralkami pod oknami II i IV p.
        F, ul = C.lokalnie(u)
        for v in (rz[0][0] - .95, rz[2][0] - .95):
            tralki_pas(S, g, F.P(ul - .75, v, .2), F.t, F.n, 1.5, h=.85, mat="pt_savoy_orn", krok=.2, gr=.24)
    C.gzyms("pt_savoy_orn", rz[0][0] - 1.05, [(.1, .1)])
    C.gzyms("pt_savoy_orn", rz[2][0] - 1.05, [(.1, .1)])
    C.gzyms("pt_savoy_orn", 17.0, [(.08, .06), (.12, .14)])
    for us, F in C.seg:
        gzyms_glowny(F, Hh - 1.0, "pt_savoy_orn", zabki=False)
        k_nr = mansarda(F, Hh, [F.L / 2] if F.L >= 2.4 else [], h=3.0, gl=2.6, k_nr=k_nr)
    # 2.12, 01:31 właściciel: „tam jest Savoy… na tym budynku napis — tak zrób, ten napis” (IMG_2892, 2893, 2897):
    # wielkie pisane „Savoy” od I do III p., bliżej północnego końca łuku
    napis_luk(S, g + "_napis", P, LICA["savoy"], "Savoy", 5.6, 12.8, 10.5, "pt_litery_savoy")
    return k_nr


def savoy_pn(C, k_nr):
    """Ściana od Jagiellońskiej (poza kadrem zdjęć — w tym samym układzie: arkady, kolumny I p., biały tynk)."""
    Hh = H["savoy"]; L = C.L; n = max(3, int(L // 3.4)); osie = [L * (i + .5) / n for i in range(n)]
    F = C.seg[0][1]
    luki = [luk(u, 0, 1.4, 3.0) for u in osie]; okI = [box(u - 1.3, 5.2, u + 1.3, 7.3) for u in osie]
    rz = ((8.7, 10.5), (11.7, 13.5), (14.6, 16.3), (17.6, 19.0))
    F.sciana("pt_kamien", 0, 8.0, luki + okI); F.sciana("pt_savoy", 8.0, Hh, otwory(osie, rz[:3], 1.25) + otwory(osie, rz[3:], 1.0))
    for q in luki: F.osciez("pt_kamien", q, .45)
    k_nr = arkada(F, luki, 3.0, "pt_kamien", "pt_kamien", k_nr, 4.3, [box(q.bounds[0] + .15, .3, q.bounds[2] - .15, 3.2) for q in luki])
    for q in okI:
        a, b, c_, d_ = q.bounds
        F.okno(q, k_nr, gl=.35, mat_osc="pt_kamien", mat_ramy="pt_rama", slupki=[a + (c_ - a) * k / 4 for k in (1, 2, 3)], rygle=[d_ - .6]); k_nr += 1
        kolumny(F, a, c_, b, d_, 3)
    for v in np.arange(.55, 7.8, .55): F.gzyms("pt_kamien", 0, L, v, [(.025, .015)])
    F.gzyms("pt_kamien", 0, L, 7.75, [(.1, .08), (.16, .2), (.06, .24)])
    for i, (a, b) in enumerate(rz):
        k_nr = okna(F, dict(us=osie, v0=a, v1=b, w=1.25 if i < 3 else 1.0, rama="pt_rama", opaska="pt_savoy_orn", parapet="pt_savoy_orn" if i < 3 else None,
                            nad="gzyms" if i == 0 else None, nad_mat="pt_savoy_orn", gl=.2), k_nr)
    F.gzyms("pt_savoy_orn", 0, L, 17.0, [(.08, .06), (.12, .14)])
    gzyms_glowny(F, Hh - 1.0, "pt_savoy_orn", zabki=False)
    return mansarda(F, Hh, osie, h=3.0, gl=2.6, k_nr=k_nr)


# ======================================================================= Plac Teatralny 4
def pt4(C, k_nr):
    F = C.seg[0][1]; L = F.L; Hh = H["pt4"]
    lz = [.45, L * .3, L * .7, L - .45]                                  # lizeny (osie podziału)
    parter = [box(.8, .45, L * .3 - .5, 3.9), box(L * .7 + .5, .45, L - .8, 3.9)]
    drzwi = box(L * .5 - 1.3, 0, L * .5 + 1.3, 3.7)
    okI = [box(.8, 4.9, L * .3 - .5, 7.0), box(L * .3 + .5, 4.9, L * .7 - .5, 7.0), box(L * .7 + .5, 4.9, L - .8, 7.0)]
    pasma = []
    rz = ((8.2, 10.1), (11.0, 12.9), (13.8, 15.7))
    for i in range(3):
        a, b = lz[i] + .5, lz[i + 1] - .5; n = 3
        for k in range(n):
            u = a + (b - a) * (k + .5) / n
            for v0, v1 in rz: pasma.append(box(u - .42, v0, u + .42, v1))
    gor = otwory([L * .15, L * .85], ((16.8, 18.4),), 1.1)
    F.sciana("pt_nieb_parter", 0, 4.4, parter + [drzwi])
    F.sciana("pt_nieb", 4.4, Hh, okI + pasma + gor)
    for q in parter:
        a, b, c_, d_ = q.bounds; F.okno(q, k_nr, gl=.22, mat_ramy="pt_rama_jasna", slupki=[a + (c_ - a) * k / 3 for k in (1, 2)], rygle=[d_ - .7]); k_nr += 1
    F.drzwi(drzwi, "pt_rama_jasna", gl=.4, szklo=drzwi.buffer(-.15, join_style=2), k_nr=k_nr); k_nr += 1
    for q in okI:
        a, b, c_, d_ = q.bounds; F.okno(q, k_nr, gl=.2, mat_ramy="pt_rama_jasna", slupki=[a + (c_ - a) * k / 4 for k in (1, 2, 3)], rygle=[d_ - .6]); k_nr += 1
    for q in pasma:
        a, b, c_, d_ = q.bounds; F.okno(q, k_nr, gl=.14, mat_ramy="pt_rama_jasna", slupki=[], rygle=[d_ - .5]); k_nr += 1
    for q in gor:
        a, b, c_, d_ = q.bounds; F.okno(q, k_nr, gl=.16, mat_ramy="pt_rama_jasna", slupki=[(a + c_) / 2], rygle=[d_ - .45]); k_nr += 1
    for i in range(3):                                                  # płyciny między oknami pasm (cofnięte)
        a, b = lz[i] + .5, lz[i + 1] - .5
        for v0, v1 in ((10.1, 11.0), (12.9, 13.8)):
            F.relief("pt_nieb_ciemny", box(a - .1, v0 + .08, b + .1, v1 - .08), .02, w0=-.04)
    for u in lz: F.relief("pt_nieb_jasny", box(u - .45, 7.4, u + .45, Hh - .6), .16)
    F.gzyms("pt_nieb_jasny", 0, L, 4.4, [(.12, .08), (.1, .16)])
    F.gzyms("pt_nieb_jasny", 0, L, 7.3, [(.1, .1)])
    F.gzyms("pt_nieb_jasny", 0, L, 16.1, [(.1, .1), (.08, .18)])
    for u in (L * .15, L * .85): balkon(F, u - 1.1, u + 1.1, 16.75, d=.7)
    F.gzyms("pt_nieb_jasny", 0, L, Hh - .5, [(.12, .1), (.2, .3), (.1, .34)])
    # łukowy szczyt środkowego pola z rzędem wąskich okien
    a, b = lz[1] - .45, lz[2] + .45; c_ = (a + b) / 2; r = (b - a) / 2; vt = Hh + 3.0
    pts = [(a, Hh - .5)] + [(c_ - r * math.cos(t), Hh - .5 + (vt - Hh + .5) * math.sin(t)) for t in np.linspace(0, math.pi, 17)] + [(b, Hh - .5)]
    sz = Polygon(pts).buffer(0)
    otw = [box(u - .2, Hh + .3, u + .2, Hh + 1.4 + .9 * math.sin(math.acos(max(-1, min(1, (u - c_) / r))))) for u in np.linspace(a + .9, b - .9, 7)]
    k_nr = szczyt(F, a, b, Hh - .5, sz, "pt_nieb", otw, k_nr)
    F.relief("pt_nieb_jasny", sz.difference(sz.buffer(-.25)).difference(box(a - 1, Hh - 1, b + 1, Hh - .3)), .08)
    SZ.szyld(F, "pt_szyld_bank", L * .5 - 1.8, L * .5 + 1.8, 3.85, 4.3)
    return k_nr


# ======================================================================= Stary Port 1 (różowa)
def sp1_elewacja(C, k_nr, osie, risalit=None, parter_luki=False, szyld=None, wykusz_u=None):
    """Kamienica Rosenthala: parter boniowany (witryny lub okna półkoliste), I p. z naczółkami, II p. półkoliste
    z kartuszami, III p. pary okien półkolistych, attyka z okienkami, gzymsy, balkony kute."""
    Hh = H["sp1"]; L = C.L
    rz = ((5.0, 6.9), (8.2, 10.3), (11.5, 13.3))
    if parter_luki:
        p_ = [luk(u, .55, .75, 3.0) for u in osie]
    else:
        p_ = [box(u - 1.1, .5, u + 1.1, 3.7) for u in osie]
    o1 = otwory(osie, rz[:1], 1.15); o2 = otwory(osie, rz[1:2], 1.15, luk_=True); o3 = otwory(osie, rz[2:], 1.05, luk_=True)
    o4 = otwory(osie, ((15.2, 16.2),), .9)
    C.sciana("pt_roz_parter", 0, 4.4, p_)
    C.sciana("pt_roz", 4.4, Hh, o1 + o2 + o3 + o4)
    for q in p_:
        F, _ = C.lokalnie(q.centroid.x); us = q.centroid.x - _
        ql = affinity.translate(q, -us); a, b, c_, d_ = ql.bounds
        F.okno(ql, k_nr, gl=.3, mat_ramy="pt_rama", slupki=[(a + c_) / 2], rygle=[b + (d_ - b) * .72]); k_nr += 1
    for us, F in C.seg:
        boniowanie(F, "pt_roz_parter", .5, 4.2, [affinity.translate(q, -us) for q in p_], krok=.42, d=.035)
    C.gzyms("pl_granit_jasny", 0.0, [(.5, .04)])
    C.gzyms("pt_roz_orn", 4.35, [(.12, .08), (.16, .18), (.06, .22)])
    k_nr = C.okna(k_nr, osie, rz[0][0], rz[0][1], 1.15, rama="pt_rama_jasna", opaska="pt_roz_orn", parapet="pt_roz_orn", nad="trojkat", nad_mat="pt_roz_orn", gl=.2)
    k_nr = C.okna(k_nr, osie, rz[1][0], rz[1][1], 1.15, rama="pt_rama_jasna", opaska="pt_roz_orn", parapet="pt_roz_orn", luk=True, gl=.2)
    k_nr = C.okna(k_nr, osie, rz[2][0], rz[2][1], 1.05, rama="pt_rama_jasna", opaska="pt_roz_orn", parapet="pt_roz_orn", luk=True, gl=.2)
    k_nr = C.okna(k_nr, osie, 15.2, 16.2, .9, rama="pt_rama_jasna", opaska="pt_roz_orn", gl=.16)
    for u in osie:                                                      # kartusze nad oknami II p., płyciny pod oknami
        C.relief("pt_roz_orn", Point(u, 10.95).buffer(.32, 3).union(box(u - .55, 10.75, u + .55, 10.95)), .08)
        C.relief("pt_roz_orn", box(u - .62, rz[1][0] - .7, u + .62, rz[1][0] - .15).difference(box(u - .52, rz[1][0] - .62, u + .52, rz[1][0] - .23)), .03)
        C.relief("pt_roz_orn", box(u - .55, 14.0, u + .55, 14.6).difference(box(u - .45, 14.08, u + .45, 14.52)), .03)
    for i in range(len(osie) - 1):                                      # pilastry między osiami (II–III p.)
        m = (osie[i] + osie[i + 1]) / 2
        if osie[i + 1] - osie[i] > 1.9: C.relief("pt_roz_orn", box(m - .18, 7.6, m + .18, 14.3), .05)
    C.gzyms("pt_roz_orn", 7.5, [(.1, .08), (.1, .14)])
    C.gzyms("pt_roz_orn", 14.4, [(.1, .08), (.12, .16)])
    for us, F in C.seg:
        gzyms_glowny(F, Hh - 1.6, "pt_roz_orn", zabki=True)
        F.relief("pt_roz", box(0, Hh - .6, F.L, Hh + .9), .12)          # attyka
        for u in np.arange(1.2, F.L - .8, 2.6):
            F.relief("pt_roz_orn", box(u - .5, Hh - .45, u + .5, Hh + .75).difference(box(u - .4, Hh - .35, u + .4, Hh + .65)), .04, w0=.12)
        F.gzyms("pt_roz_orn", 0, F.L, Hh + .9, [(.1, .2)])
    if risalit:
        a, b = risalit
        dziury = unary_union([q.buffer(.16, join_style=2) for q in o1 + o2 + o3 + o4 if a < q.centroid.x < b])
        C.relief("pt_roz", box(a, 4.4, b, Hh + .9).difference(dziury), .3)
        C.relief("pt_roz_orn", box(a, Hh + .9, b, Hh + 2.2).union(Point((a + b) / 2, Hh + 2.2).buffer((b - a) / 2 * .6, 6).intersection(box(a, Hh + 2.2, b, Hh + 4))), .32)
        for u in (a + .2, b - .2): C.relief("pt_roz_orn", box(u - .2, 4.4, u + .2, Hh + 1.6), .36)
    for u in osie[1:-1:2]:                                              # balkony kute I i II p.
        if risalit and risalit[0] - 1 < u < risalit[1] + 1: continue
        F, ul = C.lokalnie(u)
        if .9 < ul < F.L - .9: balkon(F, ul - 1.0, ul + 1.0, rz[0][0] - .08, d=.75); balkon(F, ul - 1.0, ul + 1.0, rz[1][0] - .08, d=.75)
    if szyld:
        F = C.seg[0][1]; SZ.szyld(F, szyld, F.L * .5 - 2.2, F.L * .5 + 2.2, 3.8, 4.3)
    return k_nr


def wykusz(S, g, F, u0, u1, v0, v1, d, mat, orn, k_nr):
    """Wykusz prostokątny wysunięty o d na wspornikach: front z oknami w rzędach, boki z wąskimi oknami, dach płaski z balustradą."""
    Wf = Lico(S, g, F.o + F.n * d, F.t, F.n, F.L)
    rz = [(v, v + 1.8) for v in np.arange(v0 + .9, v1 - 1.2, 3.25)]
    o = [box(u0 + .35, a, u1 - .35, b) for a, b in rz]
    Wf.sciana(mat, v0, v1, o, u0=u0, u1=u1)
    for q in o:
        a, b, c_, d_ = q.bounds; Wf.okno(q, k_nr, gl=.12, mat_ramy="pt_rama_jasna", slupki=[a + (c_ - a) * k / 3 for k in (1, 2)], rygle=[d_ - .5]); k_nr += 1
    for u, kk in ((u0, -F.t), (u1, F.t)):
        plaski_wielokat(S, g, mat, [F.P(u, v0, 0), F.P(u, v0, d), F.P(u, v1, d), F.P(u, v1, 0)], kk)
    plaski_wielokat(S, g, orn, [F.P(u0, v0, 0), F.P(u1, v0, 0), F.P(u1, v0, d), F.P(u0, v0, d)], -UP)
    plaski_wielokat(S, g, orn, [F.P(u0, v1, 0), F.P(u1, v1, 0), F.P(u1, v1, d), F.P(u0, v1, d)], UP)
    for v in np.arange(v0 + .9 - .25, v1, 3.25): Wf.gzyms(orn, u0 - .05, u1 + .05, v, [(.1, .06)])
    for k in range(3):
        S.box(g, orn, F.P(u0 + .2, v0 - .25 * (k + 1), 0), F.t, UP, F.n, u1 - u0 - .4, .25, d * (1 - .3 * (k + 1)))
    return k_nr


# ======================================================================= Focha 2 (Zweiningera)
def f2_fasada(C, k_nr, arkady, rog=False, gdanska=False):
    """Lico Focha 2: parter z kamienia z arkadami (pasaż) lub witrynami, piętra szarobeżowe secesyjne."""
    Hh = H["f2"]; L = C.L
    us, F = C.seg[0]
    if rog:
        osie = [us_ + F_.L / 2 for us_, F_ in C.seg if F_.L > 1.5]
    else:
        n = max(2, int(L // 3.1)); osie = [L * (i + .5) / n for i in range(n)]
    rz = ((5.3, 7.2), (8.6, 10.5), (11.9, 13.7))
    o_g = []
    for u in osie:
        F_, ul = C.lokalnie(u); w = min(1.2, F_.L - .5) if rog else 1.2
        for a, b in rz: o_g.append(box(u - w / 2, a, u + w / 2, b))
    lk = []
    for u in arkady:
        F_, ul = C.lokalnie(u); w = min(2.6, F_.L - .5); lk.append(luk(u, 0, w / 2, 3.6 - w / 2 + .3))
    wit = [box(u - 1.1, .45, u + 1.1, 3.4) for u in osie if all(abs(u - a) > 1.8 for a in arkady)] if not rog else []
    C.sciana("f2_kamien", 0, 4.6, lk + wit)
    C.sciana("f2_tynk", 4.6, Hh, o_g)
    for us_, F_ in C.seg:
        ll = [affinity.translate(q, -us_) for q in lk if us_ <= q.centroid.x <= us_ + F_.L]
        for q in ll: F_.osciez("f2_kamien", q, .6)
        k_nr = arkada(F_, ll, 3.2, "f2_kamien", "f2_tynk", k_nr, 4.0, [box(q.bounds[0] + .1, .3, q.bounds[2] - .1, 3.0) for q in ll])
        for q in [affinity.translate(q, -us_) for q in wit if us_ <= q.centroid.x <= us_ + F_.L]:
            a, b, c_, d_ = q.bounds; F_.okno(q, k_nr, gl=.3, mat_ramy="pt_rama", slupki=[(a + c_) / 2], rygle=[d_ - .6]); k_nr += 1
        for v in np.arange(.6, 4.4, .6): F_.gzyms("f2_kamien", 0, F_.L, v, [(.03, .02)])
    C.gzyms("f2_kamien", 4.5, [(.15, .1), (.12, .22)])
    for a, b in rz:
        for u in osie:
            F_, ul = C.lokalnie(u); w = min(1.2, F_.L - .5) if rog else 1.2
            k_nr = okna(F_, dict(us=[ul], v0=a, v1=b, w=w, rama="pt_rama_jasna", opaska="f2_orn", parapet="f2_orn", gl=.2), k_nr)
    C.gzyms("f2_orn", 8.0, [(.08, .06)]); C.gzyms("f2_orn", 11.3, [(.08, .06)])
    for us_, F_ in C.seg: gzyms_glowny(F_, Hh - 1.2, "f2_orn", zabki=False)
    for u in osie:                                                      # secesyjne płyciny: łuki nad oknami III p.
        F_, ul = C.lokalnie(u); w = min(1.2, F_.L - .5) if rog else 1.2
        F_.relief("f2_orn", Point(ul, 13.9).buffer(w / 2 + .18, 8).difference(Point(ul, 13.9).buffer(w / 2 + .05, 8)).intersection(box(ul - 2, 13.9, ul + 2, 16)), .05)
    return k_nr


# ======================================================================= Focha 4, 6, 8, 10
def f4(C, k_nr):
    Hh = H["f4"]; L = C.L; osie = [L * (i + .5) / 4 for i in range(4)]
    rz = ((5.2, 7.1), (8.5, 10.3), (11.7, 13.4), (14.7, 16.2))
    p_ = [luk(1.9, .4, 1.4, 2.9), luk(L * .5 - .9, .2, .5, 2.6), luk(L * .5 + .9, .2, .5, 2.6), luk(L - 1.9, .4, 1.4, 2.9)]
    C.sciana("f4_parter", 0, 4.6, p_)
    C.sciana("f4_bialy", 4.6, Hh, otwory(osie, rz, 1.15))
    for q in p_:
        F, ul = C.lokalnie(q.centroid.x); us = q.centroid.x - ul; ql = affinity.translate(q, -us); a, b, c_, d_ = ql.bounds
        if c_ - a > 2: F.okno(ql, k_nr, gl=.25, mat_ramy="pt_rama_jasna", slupki=[(a + c_) / 2], rygle=[2.6])
        else: F.drzwi(ql, "pt_rama", gl=.3, szklo=ql.buffer(-.12, join_style=2), k_nr=k_nr)
        k_nr += 1
        F.relief("f4_bialy", ql.buffer(.15, join_style=2).difference(ql).difference(box(-1, -1, F.L + 1, b)), .05)
    for us, F in C.seg: boniowanie(F, "f4_parter", .45, 4.3, [affinity.translate(q, -us) for q in p_], krok=.45, d=.03)
    C.gzyms("f4_bialy", 4.5, [(.12, .08), (.14, .18)])
    nad = ("trojkat", "segment", "gzyms", None)
    for i, (a, b) in enumerate(rz):
        k_nr = C.okna(k_nr, osie, a, b, 1.15, rama="pt_rama_jasna", opaska="f4_orn", parapet="f4_orn", nad=nad[i], nad_mat="f4_orn", gl=.2)
    for v in (7.95, 11.15, 14.25): C.gzyms("f4_orn", v, [(.07, .05)])
    F0, ul0 = C.lokalnie(L * .5)
    balkon(F0, max(.2, ul0 - 2.2), min(F0.L - .2, ul0 + 2.2), rz[1][0] - .1, d=.8)
    for us, F in C.seg: gzyms_glowny(F, Hh - 1.0, "f4_orn", zabki=True)
    # szczyt środkowy z łukiem i wazonami (IMG_2890)
    F, ul = C.lokalnie(L * .5); a, b = ul - 2.6, ul + 2.6
    sz = box(a, Hh - .1, b, Hh + 2.2).union(Point(ul, Hh + 2.2).buffer(2.6, 16).intersection(box(a, Hh + 2.2, b, Hh + 5)))
    k_nr = szczyt(F, a, b, Hh - .1, sz, "f4_bialy", [luk(ul, Hh + .5, .55, Hh + 2.0)], k_nr)
    F.relief("f4_orn", sz.difference(sz.buffer(-.2)).difference(box(a - 1, Hh - 1, b + 1, Hh + .1)), .08)
    for u in (a + .15, b - .15): F.S.rura(F.g, "f4_orn", F.P(u, Hh + 2.2, -.1), F.P(u, Hh + 2.9, -.1), .16, seg=8, kapsle=True)
    SZ.szyld(C.seg[0][1], "pt_szyld_sluch", .5, 4.2, 3.6, 4.2)
    Fl, ul2 = C.lokalnie(L - 2.4); SZ.szyld(Fl, "pt_szyld_optyk", ul2 - 2.0, ul2 + 2.0, 3.65, 4.2)
    return k_nr


def f6(C, k_nr):
    Hh = H["f6"]; F = C.seg[0][1]; L = F.L
    wit = [box(.6, .4, 3.6, 3.5), box(5.0, .4, 8.3, 3.5)]; dz = [box(4.0, 0, 4.7, 3.0), box(9.0, 0, 10.0, 3.0)]
    osie = [L * (i + .5) / 6 for i in range(6)]
    F.sciana("f6_parter", 0, 4.0, wit + dz); F.sciana("f6_krem", 4.0, Hh, otwory(osie, ((5.0, 6.8),), .95))
    for q in wit:
        a, b, c_, d_ = q.bounds; F.okno(q, k_nr, gl=.25, mat_ramy="f6_rama", slupki=[(a + c_) / 2], rygle=[d_ - .55]); k_nr += 1
        obram(F, q, "f6_rama", .1, .04)
    for q in dz: F.drzwi(q, "f6_rama", gl=.3, szklo=q.buffer(-.1, join_style=2), k_nr=k_nr); k_nr += 1
    k_nr = okna(F, dict(us=osie, v0=5.0, v1=6.8, w=.95, rama="pt_rama_jasna", opaska="pw_bialy", parapet="pw_bialy", gl=.18), k_nr)
    F.gzyms("pw_bialy", 0, L, 4.0, [(.1, .06), (.1, .14)])
    F.gzyms("pw_bialy", 0, L, Hh - .5, [(.12, .1), (.16, .26), (.08, .32)])
    SZ.szyld(F, "pt_szyld_moda", 1.0, 4.4, 3.55, 3.95)
    SZ.szyld(F, "pt_szyld_pieczatki", 9.0, 11.6, 3.5, 3.95)
    k_nr = mansarda(F, Hh, [L * (i + .5) / 3 for i in range(3)], h=3.4, gl=3.4, k_nr=k_nr, luk_w=1.1)
    return k_nr


def f8(C, k_nr):
    Hh = H["f8"]; F = C.seg[0][1]; L = F.L; osie = [L * (i + .5) / 4 for i in range(4)]
    wit = [box(.5, .4, 4.6, 3.5), box(6.4, .4, L - .5, 3.5)]; dz = [box(4.9, 0, 6.1, 3.1)]
    rz = ((5.0, 6.8), (8.2, 9.9), (11.3, 12.9))
    F.sciana("f8_piask", 0, Hh, wit + dz + otwory(osie, rz, 1.1))
    for q in wit:
        a, b, c_, d_ = q.bounds; F.okno(q, k_nr, gl=.25, mat_ramy="pt_rama", slupki=[(a + c_) / 2], rygle=[d_ - .55]); k_nr += 1
    for q in dz: F.drzwi(q, "pt_rama", gl=.3, k_nr=k_nr); k_nr += 1
    boniowanie(F, "f8_piask", .5, 4.2, wit + dz, krok=.45, d=.03)
    for i, (a, b) in enumerate(rz):
        k_nr = okna(F, dict(us=osie, v0=a, v1=b, w=1.1, rama="pt_rama_jasna", opaska="f8_orn", parapet="f8_orn", nad=("trojkat", "segment", None)[i], nad_mat="f8_orn", gl=.2), k_nr)
    F.gzyms("f8_orn", 0, L, 4.3, [(.12, .08), (.12, .16)])
    F.gzyms("f8_orn", 0, L, 7.6, [(.07, .05)]); F.gzyms("f8_orn", 0, L, 10.7, [(.07, .05)])
    gzyms_glowny(F, Hh - 1.0, "f8_orn", zabki=True)
    SZ.szyld(F, "pt_szyld_biuro", .8, 4.4, 3.6, 4.1)
    return k_nr


def f10(C, k_nr, S, g):
    Hh = H["f10"]; F = C.seg[0][1]; L = F.L; osie = [L * (i + .5) / 6 for i in range(6)]
    wit = [box(u - 1.2, .4, u + 1.2, 3.5) for u in osie[::2]] + [box(osie[3] - 1.2, .4, osie[3] + 1.2, 3.5)]
    dz = [box(osie[1] - .55, 0, osie[1] + .55, 3.1), box(osie[5] - .55, 0, osie[5] + .55, 3.1)]
    rz = ((5.0, 6.9), (8.3, 10.1), (11.5, 13.2))
    F.sciana("f10_szary", 0, Hh, wit + dz + otwory(osie, rz, 1.1))
    for q in wit:
        a, b, c_, d_ = q.bounds; F.okno(q, k_nr, gl=.25, mat_ramy="pt_rama", slupki=[(a + c_) / 2], rygle=[d_ - .55]); k_nr += 1
    for q in dz: F.drzwi(q, "pt_rama", gl=.3, k_nr=k_nr); k_nr += 1
    boniowanie(F, "f10_szary", .5, 4.2, wit + dz, krok=.45, d=.03)
    for i, (a, b) in enumerate(rz):
        k_nr = okna(F, dict(us=osie, v0=a, v1=b, w=1.1, rama="pt_rama_jasna", opaska="f10_orn", parapet="f10_orn", nad=("gzyms", "trojkat", None)[i], nad_mat="f10_orn", gl=.2), k_nr)
    F.gzyms("f10_orn", 0, L, 4.3, [(.12, .08), (.12, .16)])
    for v in (7.7, 10.9): F.gzyms("f10_orn", 0, L, v, [(.08, .06)])
    k_nr = wykusz(S, g, F, osie[2] - 1.0, osie[3] + 1.0, 4.6, 14.2, .7, "f10_szary", "f10_orn", k_nr)
    gzyms_glowny(F, Hh - 1.0, "f10_orn", zabki=True)
    for c_ in (L * .25, L * .75):                                       # szczyty niderlandzkie z wolutami
        a, b = c_ - 2.6, c_ + 2.6
        pts = [(a, Hh), (a, Hh + 1.6), (a + .7, Hh + 1.6), (a + .7, Hh + 3.0), (a + 1.5, Hh + 3.0), (a + 1.5, Hh + 4.2), (c_, Hh + 4.9),
               (b - 1.5, Hh + 4.2), (b - 1.5, Hh + 3.0), (b - .7, Hh + 3.0), (b - .7, Hh + 1.6), (b, Hh + 1.6), (b, Hh)]
        sz = Polygon(pts).buffer(0)
        k_nr = szczyt(F, a, b, Hh, sz, "f10_szary", [box(c_ - .5, Hh + .5, c_ + .5, Hh + 1.9), box(c_ - .3, Hh + 2.6, c_ + .3, Hh + 3.5)], k_nr)
        for x0, y0, s in ((a + .7, Hh + 1.6, -1), (b - .7, Hh + 1.6, 1), (a + 1.5, Hh + 3.0, -1), (b - 1.5, Hh + 3.0, 1)):   # woluty
            F.relief("f10_orn", Point(x0 + s * .35, y0 + .35).buffer(.35, 6).difference(Point(x0 + s * .35, y0 + .35).buffer(.18, 6)), .1)
        F.relief("f10_orn", sz.difference(sz.buffer(-.15)).difference(box(a - 1, Hh - 1, b + 1, Hh + .1)), .06)
        F.S.rura(F.g, "f10_orn", F.P(c_, Hh + 4.9, -.2), F.P(c_, Hh + 5.5, -.2), .1, seg=8, kapsle=True)
    return k_nr


# ======================================================================= montaż
def zbuduj(S, polys, inne=()):
    """polys: {osm: Polygon}; zwraca bryły {klucz: Polygon}."""
    k_nr = 0; bryly = {}; lica = {}
    g = lambda k: "plac_teatralny_" + k
    def C_(k, nazwa):
        return Ciag(S, g(k), polys[OSM[k]], LICA[nazwa])
    if OSM["savoy"] in polys:
        P = polys[OSM["savoy"]]; C = C_("savoy", "savoy"); lica["savoy"] = C
        k_nr = savoy(C, k_nr, S, g("savoy"), P)
        lica["savoy_pn"] = C_("savoy", "savoy_pn"); k_nr = savoy_pn(lica["savoy_pn"], k_nr)
        bryly["SAVOY"] = P
    if OSM["pt4"] in polys:
        lica["pt4"] = C_("pt4", "pt4"); k_nr = pt4(lica["pt4"], k_nr); bryly["PT4"] = polys[OSM["pt4"]]
    if OSM["sp1"] in polys:
        P = polys[OSM["sp1"]]
        C = C_("sp1", "sp1"); lica["sp1"] = C
        n = 7; osie = [C.L * (i + .5) / n for i in range(n)]
        k_nr = sp1_elewacja(C, k_nr, osie, risalit=(osie[1] - 1.1, osie[2] + 1.1))
        Cr = C_("sp1", "sp1_rog"); lica["sp1_rog"] = Cr
        k_nr = sp1_elewacja(Cr, k_nr, [Cr.L / 2]) if Cr.L > 1.4 else k_nr
        Cp = C_("sp1", "sp1_pld"); lica["sp1_pld"] = Cp
        n = 10; osie = [Cp.L * (i + .5) / n for i in range(n)]
        k_nr = sp1_elewacja(Cp, k_nr, osie, parter_luki=True, szyld="pt_szyld_bank_zloty")
        F = C.seg[-1][1]                                                # wykusz na narożniku od mostu
        k_nr = wykusz(S, g("sp1"), F, F.L - 2.8, F.L - .3, 4.8, 14.6, .8, "pt_roz", "pt_roz_orn", k_nr)
        bryly["SP1"] = P
    if OSM["f2"] in polys:
        P = polys[OSM["f2"]]
        C1 = C_("f2", "f2"); k_nr = f2_fasada(C1, k_nr, arkady=[C1.L - 5.0, C1.L - 1.6])
        Cr = C_("f2", "f2_rog"); k_nr = f2_fasada(Cr, k_nr, arkady=[us + F.L / 2 for us, F in Cr.seg if F.L > 1.7], rog=True)
        Cg = C_("f2", "f2_gd"); k_nr = f2_fasada(Cg, k_nr, arkady=[1.6], gdanska=True)
        F = C1.seg[0][1]                                                 # zielony miedziany wykusz (I p.) i szczyt od Focha
        k_nr = wykusz(S, g("f2"), F, 3.6, 8.4, 4.9, 8.2, .75, "f2_miedz", "f2_miedz", k_nr)
        a, b = 2.6, 9.4; Hh = H["f2"]
        sz = box(a, Hh - .2, b, Hh + 1.6).union(Point((a + b) / 2, Hh + 1.6).buffer((b - a) / 2, 16).intersection(box(a, Hh + 1.6, b, Hh + 6)))
        k_nr = szczyt(F, a, b, Hh - .2, sz, "f2_tynk", [luk((a + b) / 2 - 1.0, Hh + .4, .45, Hh + 1.7), luk((a + b) / 2 + 1.0, Hh + .4, .45, Hh + 1.7)], k_nr)
        F.relief("f2_miedz", sz.difference(sz.buffer(-.35)).difference(box(a - 1, Hh - 1, b + 1, Hh + 1.4)), .25)
        for us, F_ in Cr.seg[1:2]:                                       # kopułka z latarnią nad narożnikiem
            c = F_.P(F_.L / 2, 0, -2.2)
            stozek(S, g("f2"), "f2_miedz", np.array([c[0], Hh, c[2]]), np.array([c[0], Hh + 3.2, c[2]]), 2.6, .6, seg=12)
            S.rura(g("f2"), "f2_tynk", np.array([c[0], Hh + 3.2, c[2]]), np.array([c[0], Hh + 4.4, c[2]]), .55, seg=10)
            stozek(S, g("f2"), "f2_miedz", np.array([c[0], Hh + 4.4, c[2]]), np.array([c[0], Hh + 5.6, c[2]]), .75, .05, seg=10)
        lica["f2"] = C1
        bryly["F2"] = P
    for k, fn in (("f4", f4), ("f6", f6), ("f8", f8)):
        if OSM[k] in polys:
            lica[k] = C_(k, k); k_nr = fn(lica[k], k_nr); bryly[k.upper()] = polys[OSM[k]]
    if OSM["f10"] in polys:
        lica["f10"] = C_("f10", "f10"); k_nr = f10(lica["f10"], k_nr, S, g("f10")); bryly["F10"] = polys[OSM["f10"]]
    # pozostałe ściany i dachy
    mat_r = {"savoy": "pt_savoy", "pt4": "pt_nieb", "sp1": "pt_roz", "f2": "f2_tynk", "f4": "f4_bialy", "f6": "f6_krem", "f8": "f8_piask", "f10": "f10_szary"}
    czesci = [(k, polys[OSM[k]], H[k]) for k in OSM if OSM[k] in polys]
    for i, (k, P, hh) in enumerate(czesci):
        lica_tu = []
        for nz, pts in LICA.items():
            if nz.split("_")[0] == k:
                pp = _snap(P, pts); lica_tu += list(zip(pp, pp[1:]))
        sas = [(q, h2) for j, (_, q, h2) in enumerate(czesci) if j != i]
        inne_ = unary_union([q for q in inne if q.distance(P) < 1.0]) if inne else None
        k_nr = reszta_scian(S, g(k), P, lica_tu, hh, k_nr, sas, inne_, mat=mat_r[k], okna=True, gz=hh - .6, mat_gz=mat_r[k])
        dach(S, g(k), P, hh)
        if k in ("f4", "f8", "f10"):
            dach_spadzisty(lica[k].seg[0][1], P, hh, kal=3.6, D_max=10.0)
        if k == "f2": dach_spadzisty(lica["f2"].seg[0][1], P, hh, kal=4.2, D_max=10.0)
    return bryly


def strefa():
    """Pas przed fasadami placu i Focha: bez ogólnych latarń, ławek i ogródków przy licu."""
    return unary_union([LineString(p).buffer(4.0) for p in (LICA["savoy"], LICA["pt4"], LICA["sp1"], LICA["sp1_pld"], LICA["f2"], LICA["f2_rog"], LICA["f2_gd"],
                                                              LICA["f4"], LICA["f6"], LICA["f8"], LICA["f10"])])


def napis_luk(S, g, P, pts, tekst, v0, v1, u_srodek, mat, font="kursywa", w0=.45, d=.14, krok=1.2):
    """Litery 3D wzdłuż łukowej fasady: napis w skali (wysokość v0…v1) cięty na pionowe pasy ~krok m, każdy pas na licu
    odcinka łuku, nad którym leży (litery „gną się” z fasadą jak na zdjęciu), odsunięte o w0 od muru, z uchwytami."""
    C = Ciag(S, g, P, pts)
    G = SZ.glify(tekst, font)
    if G.is_empty: return 0
    x0, y0, x1, y1 = G.bounds; s = (v1 - v0) / (y1 - y0)
    G = affinity.scale(G, s, s, origin=(x0, y0)); G = affinity.translate(G, -x0, v0 - y0)
    W = G.bounds[2]; G = affinity.translate(G, u_srodek - W / 2, 0)
    n = 0
    for k in np.arange(u_srodek - W / 2, u_srodek + W / 2, krok):
        pas_ = G.intersection(box(k, v0 - 1, k + krok, v1 + 1))
        if pas_.is_empty: continue
        us, F = C.gdzie(min(max(k + krok / 2, 0), C.L))
        q = affinity.translate(pas_, -us)
        for p in _czesci(q):
            F.relief(mat, p, d, w0=w0); F.tri(mat, p, w=w0, kier=-1.0); n += 1
    for k in np.arange(u_srodek - W / 2 + .8, u_srodek + W / 2, 2.4):           # uchwyty
        us, F = C.gdzie(min(max(k, 0), C.L))
        for v in (v0 + (v1 - v0) * .3, v0 + (v1 - v0) * .7):
            S.box(g, "stal", F.P(k - us - .03, v, 0), F.t, UP, F.n, .06, .06, w0)
    return n


def napis_savoy(S, P):
    """Wielki napis „Savoy” na łuku fasady Jagiellońskiej 2 (IMG_2892, 2893, 2897: litery od I do III p.)."""
    return napis_luk(S, "plac_teatralny_napis", P, LICA["savoy"], "Savoy", 5.6, 12.8, 10.5, "pt_litery_savoy")



def _bryla(S, g, poly, h0, h1, mat_g, mat_b):
    """Bryła na rzucie poly od h0 do h1: wierzch mat_g, boki mat_b (UV w metrach)."""
    from shapely import constrained_delaunay_triangles
    for part in _czesci(poly):
        for tr in constrained_delaunay_triangles(part).geoms:
            c = [np.array([x, h1, z]) for x, z in list(tr.exterior.coords)[:3]]
            if np.cross(c[1] - c[0], c[2] - c[0])[1] < 0: c[1], c[2] = c[2], c[1]
            S.tri_list(g, mat_g, c, (0., 1., 0.), (1., 0., 0.), [(p[0], p[2]) for p in c], None, [0, 1, 2])
        from shapely.geometry.polygon import orient
        pts = list(orient(part, 1.0).exterior.coords)
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            a, b = np.array([x0, 0., z0]), np.array([x1, 0., z1]); L = float(np.linalg.norm(b - a))
            if L < .02: continue
            t = (b - a) / L; n = nrm(np.cross(UP, t))
            if part.buffer(.001).contains(Point(*(((a + b) / 2 + n * .01)[[0, 2]]))): n = -n
            S.quad(g, mat_b, a + UP * h0, b + UP * h0, b + UP * h1, a + UP * h1, kier=n)


MOSTOWA_LINIA = ((-125.4, -160.6), (-114.2, -122.4))


def trybuny(S, Q, schody=()):
    """Trybuny-schody przy Spichlernej (OSM „Amfiteatr”, IMG_2870–2873, 2.12): płyta z granitu schodzi kilkoma niskimi
    stopniami (0,15 m) w stronę Brdy i spichrzy, na stopniach rzędy długich ław z desek na niskich granitowych blokach
    (siedzisko 0,45 m), wzdłuż pasa (od rzeki w stronę Grodzkiej); między ławami przejścia. Najwyższy stopień równy
    z chodnikiem Mostowej — bez ściany oporowej (na zdjęciach ludzie wchodzą z Mostowej wprost między ławy).
    Zwraca liczbę ław."""
    g = "plac_teatralny_trybuny"
    a, b = np.array(MOSTOWA_LINIA[0]), np.array(MOSTOWA_LINIA[1]); t = (b - a) / np.linalg.norm(b - a); n = np.array([t[1], -t[0]])
    if np.dot(np.array([Q.centroid.x, Q.centroid.y]) - a, n) < 0: n = -n
    dist = lambda x, z: float(np.dot(np.array([x, z]) - a, n))
    d0 = min(dist(x, z) for x, z in Q.exterior.coords)
    # 2.12 (IMG_2944–2946, teren_wys): trybuny schodzą od chodnika Mostowej (+0,12) do dołu przy spichrzu (taras, −0,88)
    pasy, w, hk = 7, .95, 1.0 / 6
    def pas_(k0, k1):
        c0, c1 = a + n * (d0 + k0), a + n * (d0 + k1)
        return Polygon([tuple(c0 - t * 80), tuple(c0 + t * 80), tuple(c1 + t * 80), tuple(c1 - t * 80)])
    przejscia = unary_union([LineString(s_).buffer(1.0, cap_style=2) for s_ in schody]) if schody else Polygon()
    nl = 0
    for k in range(pasy):
        h = .12 - hk * k                                                # stopień przy Mostowej równy z chodnikiem (0,12 → −0,88)
        P_k = Q.intersection(pas_(k * w, (k + 1) * w if k < pasy - 1 else 40))
        if P_k.is_empty: continue
        _bryla(S, g, P_k, -.98, h, "most_kamien" if k < pasy - 1 else "pz_plyty", "pl_granit_jasny")
        lawy = P_k.intersection(pas_(k * w + .35, k * w + .85)).difference(przejscia)
        for q in _czesci(lawy):
            if q.area < .8: continue
            _bryla(S, g, q.buffer(-.04, join_style=2), h + .38, h + .46, "lawka_drewno", "lawka_drewno"); nl += 1
            L_ = LineString([tuple(p) for p in list(q.minimum_rotated_rectangle.exterior.coords)[:2]])
            pr = q.minimum_rotated_rectangle; cs = list(pr.exterior.coords)
            e1 = np.array(cs[1]) - np.array(cs[0]); e2 = np.array(cs[2]) - np.array(cs[1])
            dl, kr = (e1, e2) if np.linalg.norm(e1) > np.linalg.norm(e2) else (e2, e1)
            Lr = float(np.linalg.norm(dl)); dl /= max(Lr, 1e-6)
            c0 = np.array(q.centroid.coords[0]) - dl * Lr / 2
            for f in np.arange(.4, Lr - .2, 1.8):                      # granitowe bloki pod ławą
                c = c0 + dl * f
                blk = Polygon([tuple(c - dl * .2 - kr / 2 * .9), tuple(c + dl * .2 - kr / 2 * .9), tuple(c + dl * .2 + kr / 2 * .9), tuple(c - dl * .2 + kr / 2 * .9)])
                _bryla(S, g, blk, h, h + .38, "pl_granit_jasny", "pl_granit_jasny")
    return nl


def stary_port(S, P_sp1, W):
    """Ulica Stary Port przed kamienicą Rosenthala (IMG_2886): chodnik z płyt przy elewacji, pas jezdni i postoju z kostki,
    przy Brdzie pas z drewnianymi donicami (krzewy) i ławkami, czarne słupki. Zwraca nawierzchnie [(mat, Polygon)]."""
    pts = _snap(P_sp1, LICA["sp1_pld"]); a, b = np.array(pts[0]), np.array(pts[1])
    t = (b - a) / np.linalg.norm(b - a); n = np.array([t[1], -t[0]])
    if P_sp1.contains(Point(*(((a + b) / 2) + n * .5))): n = -n
    pas = lambda d0, d1, e=1.5: Polygon([tuple(a - t * e + n * d0), tuple(b + t * e + n * d0), tuple(b + t * e + n * d1), tuple(a - t * e + n * d1)])
    woda = W.buffer(.6) if W is not None else Polygon()
    chod = pas(0, 2.6).difference(woda); jezd = pas(2.6, 8.4).difference(woda); brzeg = pas(8.4, 10.2, 0).difference(woda)
    g = "plac_teatralny_stary_port"
    L = float(np.linalg.norm(b - a))
    for k in range(5):                                                # donice z krzewami i ławki między nimi (IMG_2886)
        u = 3.0 + k * (L - 6.0) / 4; c = a + t * u + n * 9.3
        if woda.contains(Point(*c)): continue
        o = np.array([c[0], .12, c[1]]); tt = np.array([t[0], 0, t[1]]); nn = np.array([n[0], 0, n[1]])
        S.box(g, "mo_drewno_ciemne", o - tt * .9 - nn * .45, tt, UP, nn, 1.8, .6, .9)
        for j in range(4):
            q = o + tt * (-.6 + .4 * j) + UP * .75
            S.rura(g, "zywoplot", q - UP * .1, q + UP * .25, .28, seg=7, kapsle=True)
        if k < 4:
            cl = a + t * (u + (L - 6.0) / 8) + n * 9.3
            ol = np.array([cl[0], .12, cl[1]])
            S.box(g, "latarnia_czarna", ol - tt * .8 - nn * .25, tt, UP, nn, 1.6, .42, .5)
            S.box(g, "lawka_drewno", ol - tt * .85 - nn * .27 + UP * .42, tt, UP, nn, 1.7, .05, .54)
    for u in np.arange(1.0, L, 3.2):                                   # słupki przy jezdni
        c = a + t * u + n * 2.75
        S.rura(g, "latarnia_czarna", np.array([c[0], .12, c[1]]), np.array([c[0], 1.0, c[1]]), .05, seg=8, kapsle=True)
    return [("pz_plyty", chod), ("bruk", jezd), ("rynek_bruk", brzeg)]
