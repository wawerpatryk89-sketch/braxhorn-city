"""Most Staromiejski (Mostowa nad Brdą) — balustrada żeliwna, słupki, kandelabry (zdjęcia właściciela IMG_2864–2884,
2.12.2026 00:37–00:38: „barierki na moście — wypierdalaj to wszystko… zrób jak na zdjęciach”).

Wzór (IMG_2875, 2876 z bliska): granitowy cokół 0,32 × 0,15 m, na nim balustrada wys. ~1,1 m:
  • pochwyt (płaskownik) na górze, drugi pręt poziomy ~0,18 m niżej, dolny pręt nad cokołem;
  • w pasie górnym pionowe pręty z kulkami, przy wierzchołkach trójkątów pręt z parą rogów-wolut do pochwytu;
  • niżej zygzak ukośnych prętów — trójkąty o podstawie ~1,3 m z wierzchołkiem pod drugim prętem; w każdym trójkącie
    pionowa oś, u podstawy trzy wachlarze (palmety), wyżej pięciopłatkowe kwiaty wzdłuż ukośnych, małe woluty;
  • co dwa trójkąty ciężki słupek (pilaster) z piętrowymi kwiatami i zwieńczeniem nad pochwytem;
  • na końcach mostu kamienne cokoły z tablicą i wieloramiennym kandelabrem, w połowie mostu smukła latarnia.
Ornament to płaskie odlewy grubości 2,5 cm (lico + boki + tył), pręty i pochwyt to bryły."""

import math

import numpy as np
from shapely import affinity
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

from kit import UP, nrm
from pierzeja_wsch import Lico

ZEL = "zeliwo_most"            # żeliwo (grafitowo-zielonkawe, lekko metaliczne)
KAM = "most_kamien"            # piaskowiec/granit cokołów
SILL_H, SILL_W = .15, .32      # cokół granitowy pod balustradą
H_POCH = 1.1                   # wierzch pochwytu nad cokołem
JEDN = 1.3                     # podstawa trójkąta (jednostka wzoru)


def _kolo(x, y, r, q=2):
    return Point(x, y).buffer(r, quad_segs=q)


def rozeta(x, y, r):
    """Kwiat pięciopłatkowy: wielokąt 15 punktów (dwa na zaokrąglonym końcu płatka, jeden we wcięciu)."""
    pts = []
    for k in range(5):
        a = math.pi / 2 + k * 2 * math.pi / 5
        for da, rr in ((-.32, .92), (.32, .92), (.63, .48)):
            pts.append((x + r * rr * math.cos(a + da), y + r * rr * math.sin(a + da)))
    return Polygon(pts).buffer(0)


def wachlarz(x, y, r, kat=0.0):
    """Palmeta-wachlarz (muszla) u podstawy trójkąta: pięć płatów na łuku 150° (koniec i wcięcie), środek u dołu."""
    pts = [(x, y)]
    for k in range(11):
        a = math.pi / 2 + kat + (k / 10 - .5) * math.radians(150)
        rr = r if k % 2 else r * .78
        pts.append((x + rr * math.cos(a), y + rr * math.sin(a)))
    return Polygon(pts).buffer(0)


def pret(a, b, s=.026):
    return LineString([a, b]).buffer(s / 2, cap_style=2, join_style=2)


def woluta(x, y, r, znak=1.0):
    """Mała woluta (C-zawijas): łuk 270° (5 punktów) z kulką na końcu."""
    pts = [(x + znak * r * math.cos(a), y + r * math.sin(a)) for a in np.linspace(-math.pi / 2, math.pi, 5)]
    return unary_union([LineString(pts).buffer(.009, cap_style=2, join_style=2), _kolo(pts[-1][0], pts[-1][1], .016, 1)])


def wzor_jednostki(P, pk=True):
    """Ornament jednej jednostki (trójkąta) długości P (u 0..P, v od wierzchu cokołu). Zwraca (odlewy płaskie, pręty, kulki):
    odlewy — wielokąt kwiatów, wachlarzy i wolut (lico i tył, bez boków — budżet telefonu), pręty — [(a, b, szer)] jako bryły,
    kulki — [(u, v)] zwieńczenia prętów pasa górnego."""
    c = P / 2; vb, v2, vt = .1, .9, H_POCH - .04
    prety = [((0, vb), (c, v2), .026), ((c, v2), (P, vb), .026), ((c, vb), (c, vt), .026)]   # zygzak i oś
    kulki = []
    for u in np.arange(.17, P - .05, .17):                                                     # pas górny: pręty z kulkami
        if abs(u - c) < .06: continue
        prety.append(((u, v2), (u, v2 + .1), .02)); kulki.append((u, v2 + .115))
    for u in (c - .39, c + .39):                                                               # pręty w trójkątach odwróconych
        prety.append(((u % P, vb), (u % P, v2), .02))
    el = [woluta(c + s * .05, v2 + .09, .04, s) for s in (-1, 1)]                              # rogi-woluty przy osi
    if pk:
        el += [wachlarz(c, vb + .03, .13), wachlarz(c - .17, vb + .02, .1, .35), wachlarz(c + .17, vb + .02, .1, -.35)]
        for (du, v, r) in ((-.3, .3, .075), (.3, .3, .075), (-.19, .47, .072), (.19, .47, .072), (0, .38, .07), (-.09, .64, .066), (.09, .64, .066)):
            el.append(rozeta(c + du, v, r))
    return unary_union(el).intersection(box(0, 0, P, H_POCH)), prety, kulki


def pret3d(F, a, b, s, d=.026, du=0.0):
    """Pręt jako bryła w płaszczyźnie lica: od (u, v) a do b, szerokość s, grubość d (wyśrodkowany na licu)."""
    a3, b3 = F.P(a[0] + du, a[1], 0), F.P(b[0] + du, b[1], 0); L = float(np.linalg.norm(b3 - a3))
    if L < 1e-4: return
    e = (b3 - a3) / L; p = nrm(np.cross(F.n, e))
    F.S.box(F.g, ZEL, a3 - p * s / 2 + F.n * d / 2, e, p, -F.n, L, s, d)


def pilaster(F, u, mat=ZEL):
    """Słupek przęsła (IMG_2875): pilaster 0,24 m z piętrowymi kwiatami i wachlarzami, zwieńczenie nad pochwytem."""
    w = .24
    rama = box(u - w / 2, 0, u + w / 2, H_POCH + .02).difference(box(u - w / 2 + .03, .06, u + w / 2 - .03, H_POCH - .05))
    orn = [rama, pret((u, .06), (u, H_POCH - .05), .02)]
    for k, v in enumerate((.24, .56, .82)):
        orn.append(wachlarz(u, v - .06, .1) if k % 2 == 0 else rozeta(u, v, .085))
    F.relief(mat, rama, .05, w0=-.025); F.tri(mat, rama, w=-.025, kier=-1.0)
    g = unary_union(orn[2:]); F.tri(mat, g, w=.03); F.tri(mat, g, w=-.03, kier=-1.0)
    pret3d(F, (u, .06), (u, H_POCH - .05), .02, d=.04)
    F.S.box(F.g, mat, F.P(u - .07, H_POCH, .05), F.t, UP, -F.n, .14, .08, .1)                 # kapitel
    F.S.rura(F.g, mat, F.P(u, H_POCH + .08, 0), F.P(u, H_POCH + .18, 0), .035, seg=8, kapsle=True)
    F.S.rura(F.g, mat, F.P(u, H_POCH + .18, 0), F.P(u, H_POCH + .24, 0), .018, seg=6, kapsle=True)


def balustrada(S, g, a, t, n, L, y0):
    """Balustrada od punktu a (na krawędzi pomostu, wysokość y0) wzdłuż t na długości L; n — na zewnątrz (nad wodę).
    Zwraca liczbę przęseł."""
    a = np.asarray(a, float); a[1] = y0; t = nrm(t); n = nrm(n)
    # cokół granitowy (oś balustrady 0,16 m od krawędzi)
    S.box(g, KAM, a - n * SILL_W, t, UP, n, L, SILL_H, SILL_W + .02)
    o = a - n * (SILL_W / 2) + UP * SILL_H
    F = Lico(S, g, o, t, -n, L)                       # lico zwrócone ku chodnikowi (u wzdłuż t)
    if np.dot(np.cross(F.n, UP), F.t) < 0:            # u w prawo dla patrzącego z chodnika
        F = Lico(S, g, o + t * L, -t, -n, L)
    nj = max(1, int(round(L / JEDN))); P = L / nj
    wz = wzor_jednostki(P); g0 = F.g
    for k in range(nj):                                                    # odcinki po 8 jednostek — osobne siatki (culling)
        F.g = "%s_%d" % (g0, k // 6)
        g_k = affinity.translate(wz[0], xoff=k * P)
        F.tri(ZEL, g_k, w=.0125); F.tri(ZEL, g_k, w=-.0125, kier=-1.0)
        for a_, b_, s_ in wz[1]: pret3d(F, a_, b_, s_, du=k * P)
        for u_, v_ in wz[2]: F.S.box(F.g, ZEL, F.P(k * P + u_ - .018, v_ - .018, .018), F.t, UP, -F.n, .036, .036, .036)
    F.g = g0
    for v0_, h_, d_ in ((.06, .045, .05), (.88, .04, .045)):                                   # pręty poziome
        S.box(g, ZEL, F.P(0, v0_, d_ / 2), F.t, UP, -F.n, L, h_, d_)
    S.box(g, ZEL, F.P(0, H_POCH - .04, .045), F.t, UP, -F.n, L, .05, .09)                       # pochwyt
    for k in range(0, nj + 1, 2):                                                              # słupki co 2 jednostki
        pilaster(F, min(max(k * P, .12), L - .12))
    for u in np.arange(P / 2, L, P):                                                           # stopki (śruby do cokołu)
        S.box(g, ZEL, F.P(u - .03, 0, .03), F.t, UP, -F.n, .06, .06, .06)
    return nj


def latarnia_szklana(S, g, c, t, n, r=.16, h=.5, mat_kl="klosz"):
    """Latarnia z kloszem (jak latarnie Rynku): klosz zwężany u dołu, daszek ostrosłupowy, kulka na szczycie."""
    rog = lambda rr, hh: [c + UP * hh + (t * i + n * j) * rr for (i, j) in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    d0, d1, d2 = rog(r * .55, 0), rog(r, h * .92), rog(r * 1.3, h)
    for k in range(4):
        a0, a1 = d0[k], d0[(k + 1) % 4]; b0, b1 = d1[k], d1[(k + 1) % 4]; kk = nrm((a0 + a1) / 2 - c - UP * (a0[1] - c[1]))
        S.quad(g, mat_kl, a0, a1, b1, b0, kier=kk)
        S.box(g, ZEL, a0 - (t + n) * .012, t, UP, n, .024, h * .95, .024)
    S.quad(g, ZEL, *d0[::-1], kier=-UP)
    top = c + UP * (h + .28)
    for k in range(4):
        a0, a1 = d2[k], d2[(k + 1) % 4]; kk = nrm((a0 + a1) / 2 - c - UP * h) + UP
        tri = [a0, a1, top] if np.dot(np.cross(a1 - a0, top - a0), kk) > 0 else [a0, top, a1]
        S.tri_list(g, ZEL, tri, nrm(kk), nrm(a1 - a0), [(0, 0), (.4, 0), (.2, .3)], None, [0, 1, 2])
    S.quad(g, ZEL, *d2[::-1], kier=-UP)
    S.rura(g, ZEL, top - UP * .02, top + UP * .08, .03, seg=6, kapsle=True)


def cokol_kamienny(S, g, p, t, n, h=1.25, a=.72):
    """Kamienny cokół na końcu balustrady (IMG_2867, 2884): blok z gzymsem i ciemną tablicą od strony chodnika."""
    o = p - t * a / 2 - n * a / 2
    S.box(g, KAM, o, t, UP, n, a, .25, a)
    S.box(g, KAM, o + t * .04 + n * .04 + UP * .25, t, UP, n, a - .08, h - .4, a - .08)
    S.box(g, KAM, o - t * .03 - n * .03 + UP * (h - .15), t, UP, n, a + .06, .15, a + .06)
    S.box(g, "mo_tablica_brazowa", p - t * .2 - n * (a / 2 - .04 + .012) + UP * .55, t, UP, -n, .4, .3, .012)


def kandelabr(S, g, p, t, n, y0):
    """Kandelabr żeliwny na końcu mostu (IMG_2864, 2869, 2884): profilowana kolumna z pierścieniami i liśćmi, cztery
    wygięte ramiona z latarniami na ~4,3 m i piąta latarnia na szczycie ~5,6 m."""
    p = np.asarray(p, float) + UP * y0
    prof = ((0, .2), (.15, .2), (.2, .15), (.5, .13), (.62, .17), (.7, .1), (1.6, .085), (1.7, .12), (1.78, .075), (3.2, .065),
            (3.3, .11), (3.38, .06), (3.9, .055), (4.0, .1), (4.08, .05))
    for (h0, r0), (h1, r1) in zip(prof, prof[1:]):
        S.rura(g, ZEL, p + UP * h0, p + UP * h1, max(r0, r1) if h1 - h0 < .12 else (r0 + r1) / 2, seg=10, kapsle=h1 - h0 < .12)
    for k in range(4):                                                                         # liście u nasady ramion
        d = t * math.cos(k * math.pi / 2 + math.pi / 4) + n * math.sin(k * math.pi / 2 + math.pi / 4)
        S.rura(g, ZEL, p + UP * 3.3 + d * .06, p + UP * 3.62 + d * .2, .025, seg=5, kapsle=True)
    import pierzeja_pn as PN
    for k in range(4):
        d = t * math.cos(k * math.pi / 2) + n * math.sin(k * math.pi / 2); dd = np.cross(UP, d)
        sc = [p + UP * 3.85 + d * .05, p + UP * 3.95 + d * .32, p + UP * 4.1 + d * .55, p + UP * 4.18 + d * .66]
        PN.rura_sciezka(S, g, ZEL, sc, [.035, .03, .028, .028], seg=6)
        S.rura(g, ZEL, sc[-1] - UP * .04, sc[-1] + UP * .04, .06, seg=8, kapsle=True)
        latarnia_szklana(S, g, sc[-1] + UP * .04, d, dd, r=.14, h=.42)
    S.rura(g, ZEL, p + UP * 4.08, p + UP * 4.9, .045, seg=8)
    S.rura(g, ZEL, p + UP * 4.9, p + UP * 4.98, .08, seg=8, kapsle=True)
    latarnia_szklana(S, g, p + UP * 4.98, t, n, r=.15, h=.46)


def latarnia_przesla(S, g, p, t, n, y0):
    """Smukła latarnia w linii balustrady w połowie mostu (IMG_2875, 2879): ozdobny słup-obelisk z pierścieniami
    i jedna latarnia na szczycie ~4,2 m."""
    p = np.asarray(p, float) + UP * y0
    prof = ((0, .16), (.12, .16), (.18, .11), (1.1, .09), (1.18, .13), (1.26, .07), (2.6, .055), (2.68, .09), (2.74, .05),
            (3.6, .045), (3.68, .08), (3.74, .04))
    for (h0, r0), (h1, r1) in zip(prof, prof[1:]):
        S.rura(g, ZEL, p + UP * h0, p + UP * h1, max(r0, r1) if h1 - h0 < .12 else (r0 + r1) / 2, seg=10, kapsle=h1 - h0 < .12)
    latarnia_szklana(S, g, p + UP * 3.74, t, n, r=.15, h=.46)


def balustrady_mostu(S, g, odcinki, y0):
    """odcinki: [(a, b, n)] — krawędzie pomostu nad wodą (punkty 3D, n na zewnątrz). Balustrady, słupki, cokoły z kandelabrami
    na końcach i latarnia w połowie każdej strony. Zwraca (przęseł, długość)."""
    nj = 0; dl = 0.0
    for i_, (a, b, n) in enumerate(odcinki):
        g_ = "%s%d" % (g, i_)                                              # każda strona mostu — osobne siatki
        a, b = np.asarray(a, float), np.asarray(b, float); L = float(np.linalg.norm(b - a))
        if L < 2.5: continue
        t = (b - a) / L
        # cokoły kamienne z kandelabrami zajmują po 0,75 m na końcach
        a2, L2 = a + t * .75, L - 1.5
        nj += balustrada(S, g_, a2, t, n, L2, y0); dl += L2
        for p_, s in ((a, 1), (b, -1)):
            c = p_ + t * s * .37 - n * .2
            cokol_kamienny(S, g_, np.array([c[0], y0, c[2]]), t, n)
            kandelabr(S, g_, np.array([c[0], 0., c[2]]), t, n, y0 + 1.25)
        if L > 14:
            m = (a + b) / 2 - n * (SILL_W / 2)
            latarnia_przesla(S, g_, np.array([m[0], 0., m[2]]), t, n, y0 + SILL_H)
    return nj, round(dl, 1)
