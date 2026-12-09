"""MIASTO R1 — nowy biały budynek przy pl. Kościeleckich (za parkingiem przy Długiej 76), 1:1 wg IMG_3103 i IMG_3104.

9.12, 17:09 właściciel (render IMG_3103): „ten budynek stoi na drodze […] widzisz po prawej stronie?” — po prawej stronie
zdjęcia stoi duży biały budynek, a w grze był tam pusty plac. W OSM budynek jest relacją-multipoligonem r8519501 (obrys
zewnętrzny w538588880 i świetlik w615767814), a relacje nie trafiały do listy budynków (tylko do terenów).

Pomiar z IMG_3103 (kamera: oko (−22,99; −425,06), wysokość 2,3 m, f 516 px, poziom) na linii ściany zachodniej x ≈ 2,3:
  ślepa ściana od parkingu: góra 14,2–14,7 m; biały klocek 14,6 m; kratka okien „szachownicy” 1,6–12,9 m;
  cofnięte grafitowe piętro do ok. 17,8 m, nad nim szklana balustrada tarasu (do 18,9 m);
  odcinki ściany zachodniej (od południa): ślepa do z −398,7, część z oknami do −392,7, biały klocek do −388,
  szachownica wąskich okien do −367,5; dalej na północ nic nie wystaje ponad dachy przy Podwalu (część niska, 8 m).
IMG_3104 (sąsiednia panorama): elewacja od placu w jasnym kamieniu, przeszklony parter między filarami, trzy piętra
wąskich wysokich okien, płytowe gzymsy między piętrami, grafitowe piętro cofnięte nad gzymsem.
Logo i napis hotelu na piętrze pominięte (zasada właściciela: bez nazw firm).
"""
import math

import numpy as np
from shapely.geometry import Polygon, box
from shapely.geometry.polygon import orient
from shapely.ops import unary_union

from kit import UP
from pierzeja_wsch import Lico, _czesci
import pierzeja_pn as PN

G = "pl_koscieleckich"
REL = "8519501"
H_BIALA = 14.5                   # biała bryła (ślepa ściana 14,2–14,7 m, klocek 14,6 m)
H_GORA = 17.8                    # cofnięte grafitowe piętro
H_BAL = 1.1                      # szklana balustrada tarasu na dachu piętra
H_PN = 8.0                       # niska część północna
Z_PN = -367.0                    # granica części niskiej (z)
COF = 1.5                        # cofnięcie grafitowego piętra od lic
PIETRA = (4.6, 7.9, 11.2)        # dolne krawędzie pięter nad parterem (elewacja od placu)
MAT = dict(tynk="k3_tynk", kamien="k3_kamien", grafit="k3_grafit", rama="k3_rama", dach="papa", szklo="szyba_wiata")
# ściana zachodnia (od parkingu), odcinki wg z — pomiar IMG_3103
ZACH = (("slepa", -999.0, -398.7), ("wneka", -398.7, -392.7), ("klocek", -392.7, -388.0), ("szachownica", -388.0, -300.0))


def obrys(tereny):
    """Obrys relacji (zewnętrzny, uproszczony o uskoki < 0,45 m) bez świetlika."""
    zew = [Polygon(t["linia"]).buffer(0) for t in tereny if t.get("rel") == REL and t.get("rola") == "outer" and len(t["linia"]) > 3]
    wew = [Polygon(t["linia"]).buffer(0) for t in tereny if t.get("rel") == REL and t.get("rola") == "inner" and len(t["linia"]) > 3]
    if not zew: return None
    P = unary_union(zew).simplify(.45, preserve_topology=True)
    if wew: P = P.difference(unary_union(wew))
    cz = _czesci(P)
    return max(cz, key=lambda q: q.area) if cz else None


def podziel(P):
    """(główna bryła 14,5 m, niska część północna 8 m)."""
    N = box(-60.0, Z_PN, 90.0, -300.0)
    M = max(_czesci(P.difference(N)), key=lambda q: q.area)
    pn = [q for q in _czesci(P.intersection(N)) if q.area > 2.0]
    return M, (max(pn, key=lambda q: q.area) if pn else None)


def _krawedzie(ring):
    pts = list(ring.coords)
    return [(a, b) for a, b in zip(pts, pts[1:]) if math.hypot(b[0] - a[0], b[1] - a[1]) > .3]


def _u_z(F, z):
    """Pozycja u na licu F dla współrzędnej z (ściany zachodnie biegną wzdłuż z)."""
    return (z - F.o[2]) / F.t[2] if abs(F.t[2]) > 1e-6 else 0.0


def _okna(F, k_nr, qs, gl, osc, slupki=None, rygle=None):
    for q in qs:
        F.okno(q, k_nr, gl=gl, mat_osc=osc, mat_ramy=MAT["rama"], slupki=[] if slupki is None else slupki(q),
               rygle=[] if rygle is None else rygle(q), w_ramy=.07)
        k_nr += 1
    return k_nr


def sciana_zachodnia(F, k_nr):
    """Od parkingu: ślepa ściana, część z oknami, biały klocek, szachownica wąskich okien."""
    otw = []
    for rodzaj, z0, z1 in ZACH:
        ua, ub = sorted((_u_z(F, z0), _u_z(F, z1)))
        ua, ub = max(ua, 0.0), min(ub, F.L)
        if ub - ua < 1.0: continue
        if rodzaj == "wneka":
            n = max(1, int((ub - ua) // 1.5))
            us = [ua + (ub - ua) * (i + .5) / n for i in range(n)]
            otw += [box(u - .45, v0, u + .45, v0 + 2.4) for u in us for v0 in (3.2, 6.4, 9.6)]
        elif rodzaj == "szachownica":
            n = max(2, int((ub - ua - .6) // 1.25))
            for r in range(4):
                v0 = 1.6 + r * 2.83
                for i in range(n):
                    if (i + r) % 2: continue
                    u = ua + .3 + 1.25 * (i + .5)
                    if u + .45 < ub - .3: otw.append(box(u - .45, v0 + .25, u + .45, v0 + 2.55))
    F.sciana(MAT["tynk"], 0, H_BIALA, otw)
    k_nr = _okna(F, k_nr, otw, .16, MAT["tynk"])
    F.gzyms(MAT["tynk"], 0, F.L, H_BIALA - .12, [(.12, .03)])
    return k_nr


def sciana_poludniowa(F, k_nr):
    """Od placu: jasny kamień, przeszklony parter między filarami, trzy piętra wąskich wysokich okien w parach."""
    km = MAT["kamien"]; otw = []
    n = max(1, round(F.L / 4.2)); krok = F.L / n
    parter = [box(i * krok + .35, .2, (i + 1) * krok - .35, 4.0) for i in range(n)]
    gora = []
    nk = max(1, int((F.L - .6) // 1.5))
    m0 = (F.L - nk * 1.5) / 2
    for v0 in PIETRA:
        gora += [box(m0 + 1.5 * (k + .5) - .4, v0 + .35, m0 + 1.5 * (k + .5) + .4, v0 + 2.95) for k in range(nk)]
    F.sciana(km, 0, H_BIALA, parter + gora)
    k_nr = _okna(F, k_nr, parter, .45, km, slupki=lambda q: [(q.bounds[0] + q.bounds[2]) / 2], rygle=lambda q: [3.1])
    k_nr = _okna(F, k_nr, gora, .24, km, rygle=lambda q: [q.bounds[3] - .7])
    F.relief(km, box(0, 4.0, F.L, 4.6), .1)                                      # pas nad parterem
    for v0 in PIETRA[1:]: F.relief(km, box(0, v0 - .12, F.L, v0 + .12), .06)     # płytowe gzymsy między piętrami
    F.gzyms(km, 0, F.L, H_BIALA - .15, [(.15, .08)])
    return k_nr


def pietro_grafitowe(S, P5, k_nr):
    """Cofnięte piętro z grafitowych płyt z dużymi oknami, płaski dach i szklana balustrada tarasu."""
    for i_r, ring in enumerate([P5.exterior] + list(P5.interiors)):
        for a, b in _krawedzie(ring):
            F = PN.lico(S, G, P5, a, b)
            n = max(1, int(F.L // 2.4)); otw = []
            if F.L > 2.0:
                otw = [box(F.L * (i + .5) / n - .8, H_BIALA + .3, F.L * (i + .5) / n + .8, H_GORA - .5) for i in range(n)]
            F.sciana(MAT["grafit"], H_BIALA, H_GORA, otw)
            k_nr = _okna(F, k_nr, otw, .12, MAT["grafit"], slupki=lambda q: [(q.bounds[0] + q.bounds[2]) / 2])
            F.gzyms(MAT["grafit"], 0, F.L, H_GORA - .3, [(.3, .12)])
            if i_r == 0:                                                         # balustrada ze szkła na krawędzi dachu
                pa, pb = F.P(0, H_GORA, -.15), F.P(F.L, H_GORA, -.15)
                S.quad(G, MAT["szklo"], pa, pb, pb + UP * H_BAL, pa + UP * H_BAL, kier=F.n)
                S.quad(G, MAT["szklo"], pb, pa, pa + UP * H_BAL, pb + UP * H_BAL, kier=-F.n)
                S.box(G, MAT["rama"], F.P(0, H_GORA + H_BAL, -.2), F.t, UP, F.n, F.L, .05, .1)
    PN.dach(S, G, P5, H_GORA, MAT["dach"])
    return k_nr


def zbuduj(S, P, inne=None, k_nr=0):
    """P — obrys relacji r8519501 (bez świetlika). Zwraca k_nr."""
    M, Pn = podziel(P)
    Q = orient(M, 1.0)
    fronty = []
    for a, b in _krawedzie(Q.exterior):
        dx, dz = b[0] - a[0], b[1] - a[1]; L = math.hypot(dx, dz)
        nx, nz = dz / L, -dx / L                                                 # na zewnątrz (pierścień CCW)
        if nx < -.8:
            F = PN.lico(S, G, M, a, b); k_nr = sciana_zachodnia(F, k_nr); fronty.append((a, b))
        elif nz < -.8:
            F = PN.lico(S, G, M, a, b); k_nr = sciana_poludniowa(F, k_nr); fronty.append((a, b))
    sas = [(Pn, H_PN)] if Pn is not None else []
    k_nr = PN.reszta_scian(S, G, M, fronty, H_BIALA, k_nr, sas, inne, mat=MAT["tynk"], okna=True, gz=None, kordon=None, mat_gz=MAT["tynk"])
    for ring in M.interiors:                                                     # świetlik: białe ściany z oknami
        for a, b in _krawedzie(ring):
            F = PN.lico(S, G, M, a, b); n = max(1, int(F.L // 3.0))
            otw = [box(F.L * (i + .5) / n - .55, v0, F.L * (i + .5) / n + .55, v0 + 1.6) for i in range(n) for v0 in (1.2, 4.9, 8.2, 11.5)]
            F.sciana(MAT["tynk"], 0, H_BIALA, otw); k_nr = _okna(F, k_nr, otw, .16, MAT["tynk"])
    PN.dach(S, G, M, H_BIALA, MAT["dach"])
    P5 = M.buffer(-COF, join_style=2)
    for q in _czesci(P5):
        if q.area > 20.0: k_nr = pietro_grafitowe(S, q, k_nr)
    if Pn is not None:
        k_nr = PN.reszta_scian(S, G, Pn, [], H_PN, k_nr, [(M, H_BIALA)], inne, mat=MAT["tynk"], okna=True, gz=None, kordon=None, mat_gz=MAT["tynk"])
        PN.dach(S, G, Pn, H_PN, MAT["dach"])
    return k_nr
