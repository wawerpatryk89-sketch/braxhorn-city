"""MIASTO R1 — Stary Rynek w Bydgoszczy, strona zachodnia (naprzeciw balkonu DJ): Urząd Miasta z parkiem i ulica
Niedźwiedzia, 1:1 wg zdjęć.

1.12.2026, 19:59 właściciel (20 zdjęć Street View 06.2025, IMG_2714–2734): „Tu masz następną ulicę […] wzdłuż co idzie ta
uliczka. I kolejny róg tam, gdzie jest ten posąg — ja mam ten posąg […] to jest ta ulica na wprost balkonu przeciwna […] ten
budynek musi być też dobrze odrestaurowany i z tym takim małym parkiem.”
Pomnik (Walki i Męczeństwa Ziemi Bydgoskiej, OSM (−210,1; −227,0)) dostarczy właściciel — miejsce zostaje wolne (płyty).

Urząd Miasta (OSM w88520891 + w891508550/548/549/552/551), IMG_2729–2733: trzy kondygnacje na wysokim cokole, boniowanie
parteru i I piętra, okna II piętra półkoliste, czerwone kwiaty w skrzynkach pod oknami. Od północy: pawilon z trójkątnym
naczółkiem (3 osie), cofnięte skrzydło (2 osie), środkowy blok (3 przęsła; środkowe z wejściem, balkonem nad wejściem,
oknami klatki schodowej i barokowym szczytem z zegarem), cofnięte skrzydło południowe (4 osie), wysunięty niski aneks
i skrzydło przy Niedźwiedziej z flagami. Dachy ciemne, czterospadowe.
Park (OSM ogrody w385862648 i w385862647): trawniki, granitowe murki z ławkami od strony placu, żywopłot bukszpanowy, alejka
z płyt do wejścia z drewnianymi donicami z łukami, czerwona płyta pamiątkowa, śliwy o purpurowych liściach, świerki
kłujące, cis i różanecznik przy Niedźwiedziej, tuje kolumnowe przed skrzydłem północnym, jałowce, żurawki, bluszcz
pod drzewami, niski żeliwny płotek wzdłuż Niedźwiedziej, filar bramy wjazdu na dziedziniec.
Niedźwiedzia (IMG_2714–2728), od Stefana Batorego na zachód: Stefana Batorego 2 (żółta, informacja turystyczna),
nr 3 (biała, restauracja — szyld POZYTYWKA), nr 5 (miętowa, zielone ramy), nr 7 (beżowa, 7 osi + wykusz, zakład optyczny,
przejazd bramny), nr 9 (piaskowa, czerwone ramy, lukarna).
Układy: Niedźwiedzia — s od narożnika Stefana Batorego na zachód, t na południe (w głąb), y w górę; Urząd — s od południa
na północ wzdłuż elewacji frontowej, t na zachód (w głąb).
"""
import math

import numpy as np
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

from kit import UP, nrm
from zabytki import szyba
import pierzeja_wsch as PW
import pierzeja_pld as PL
from pierzeja_wsch import Lico, polac, plaski_wielokat, sciana_profil, komin, _czesci
from pierzeja_pld import okna, boniowanie, tralki_pas, dach_dwuspad, prof_dwuspad, dach_plaski
import szyldy3d as SZ

OSM = {"s2": "w134751360", "n3": "w134751359", "n5": "w134751356", "n7": "w385866121", "n9": "w385866120",
       "ratusz": "w88520891", "r_pd": "w891508550", "r_a": "w891508548", "r_b": "w891508549", "r_aneks": "w891508552",
       "r_skrzydlo": "w891508551"}
WSZYSTKIE = tuple(OSM.values())
RZAD = ("s2", "n3", "n5", "n7", "n9")
NISKIE = ("w139613025", "w139613013")      # oficyny za nr 5–9 (na IMG_2715 i 2725 nic nie wystaje nad dachy od ulicy): 2 kondygnacje
KLUCZE = ("S2", "N3", "N5", "N7", "N9")
TERENY = {"ogrod_pn": "w385862648", "ogrod_pd": "w385862647", "klomb": "w891591309"}
OBSZARY = {"wsch": "w923208225", "pn": "w923208227", "pd": "w923208221", "pomnik": "w923208226"}
ALEJKA = "w196887964"                       # alejka z płyt od placu do wejścia urzędu
PODJAZDY = ("w196887980", "w196887962", "w196887982")   # podjazd przed urzędem: kostka granitowa jasna, nie asfalt (IMG_2723, 2730)
POMNIK_XZ = (-210.1, -227.0)                # Pomnik Walki i Męczeństwa — model właściciela (Tripo), miejsce wolne
GLEB = {"S2": 26.0, "N3": 18.0, "N5": 13.5, "N7": 13.0, "N9": 14.0}
NAZWY = {"S2": "INFORMACJA TURYSTYCZNA", "N3": "POZYTYWKA", "N5": "FLARA / W POZYTYWCE", "N7": "ZAKŁAD OPTYCZNY, FRYZJER, BIURO PODRÓŻY"}


class Rama(PW.Uklad):
    """Układ prostokątny: A (plan x, z), es wzdłuż frontu, et w głąb; P(s, y, t) jak w PW.Uklad."""

    def __init__(self, A, es, et, L):
        self.A = np.array(A, float); self.es = np.array(es, float) / np.linalg.norm(es)
        self.et = np.array(et, float) / np.linalg.norm(et); self.L = float(L)
        self.S3 = np.array([self.es[0], 0., self.es[1]]); self.T3 = np.array([self.et[0], 0., self.et[1]])

    def przesun(self, ds=0.0, dt=0.0):
        return Rama(self.A + self.es * ds + self.et * dt, self.es, self.et, self.L)

    def obrot(self):
        """Ten sam punkt A, oś s wzdłuż dawnego t (do dachów z kalenicą w głąb)."""
        return Rama(self.A, self.et, -self.es, self.L)


def rama_niedzwiedzia(polys):
    S2, N9 = polys[OSM["s2"]], polys[OSM["n9"]]
    a = min(S2.exterior.coords, key=lambda p: math.hypot(p[0] + 228.0, p[1] + 294.9))
    b = min(N9.exterior.coords, key=lambda p: math.hypot(p[0] + 274.1, p[1] + 281.0))
    es = np.array(b, float) - np.array(a, float); L = float(np.linalg.norm(es)); es /= L
    et = np.array([-es[1], es[0]])
    if np.dot(np.array(S2.centroid.coords[0]) - np.array(a), et) < 0: et = -et
    return Rama(a, es, et, L)


def granice(U, polys):
    G = {}; prev = 0.0
    for k, o in zip(KLUCZE, RZAD):
        pts = [U.st(p) for p in polys[OSM[o]].exterior.coords]
        fr = [s for s, t in pts if abs(t) < 1.5]
        G[k] = (prev, max(fr) if k != "N9" else U.L); prev = G[k][1]
    return G


# ---------------------------------------------------------------- drobne elementy
OPASKA = "pw_bialy"                        # materiał opasek okien; urząd ustawia własny (urzad())
def skrzynka(F, u, v, w, kwiaty="pz_ros_pelargonie"):
    """Skrzynka z czerwonymi kwiatami pod oknem (IMG_2730: pelargonie na wszystkich kondygnacjach urzędu)."""
    F.S.box(F.g, "pz_skrzynka", F.P(u - w / 2, v - .02, .02), F.t, UP, F.n, w, .22, .26, bez=("-z",))
    c = F.P(u, v + .18, .15)
    for k in (-1, 1):
        a = F.t * (w / 2 - .02); q = [c - a, c + a, c + a + UP * .32, c - a + UP * .32]
        F.S.tri_list(F.g, kwiaty, q, F.n * k, F.t * k, [(0, 0), (1, 0), (1, 1), (0, 1)], [(0, 0), (1, 0), (1, 1), (0, 1)],
                     [0, 1, 2, 0, 2, 3] if k > 0 else [0, 2, 1, 0, 3, 2])


def naroznik_boniowany(F, u0, u1, v0, v1, mat="pz_krem_bon", krok=.55, d=.06):
    """Narożnik ryzalitu z boniowanych ciosów na przemian dłuższych i krótszych."""
    for i, v in enumerate(np.arange(v0, v1 - .05, krok)):
        a, b = (u0, u1) if i % 2 == 0 else ((u0, u1 - (u1 - u0) * .35) if u0 > .5 else (u0 + (u1 - u0) * .35, u1))
        F.relief(mat, box(a, v + .03, b, min(v + krok - .03, v1)), d)


def bonie(F, v0, v1, otw, krok=.46, fuga=.07, d=.05, u0=0.0, u1=None, mat="pz_krem"):
    """Boniowanie pasowe urzędu (IMG_2723, 2730): pod spodem ściana w barwie spoiny, na niej pasy ciosów wysunięte o d,
    rozdzielone szerokimi bruzdami — z daleka widać wyraźne poziome linie, jak na zdjęciach."""
    F.sciana("pz_krem_fuga", v0, v1, otw, u0=u0, u1=u1)
    v = v0; u1 = F.L if u1 is None else u1
    while v + .15 < v1:
        pas = box(u0, v + fuga / 2, u1, min(v + krok - fuga / 2, v1))
        for q in otw: pas = pas.difference(q.buffer(.04))
        F.relief(mat, pas, d); v += krok


def okno_luk(F, k_nr, u, v0, v1, w, rama="pz_rama", opaska=None, gl=.22, kwiaty=True, klucz=True):
    opaska = opaska or OPASKA
    r = w / 2; vs = v1 - r
    q = Polygon([(u - r, v0), (u + r, v0)] + [(u + r * math.cos(a), vs + r * math.sin(a)) for a in np.linspace(0, math.pi, 15)][1:-1] + [(u - r, vs)]).buffer(0)
    F.okno(q, k_nr, gl=gl, mat_ramy=rama, slupki=[u], rygle=[vs], w_ramy=.08)
    F.relief(opaska, q.buffer(.15).difference(q).difference(box(u - 2, v0 - 2, u + 2, v0)), .05)
    if klucz: F.relief(opaska, Polygon([(u - .14, v1 + .02), (u + .14, v1 + .02), (u + .19, v1 + .3), (u - .19, v1 + .3)]), .09)
    F.S.box(F.g, opaska, F.P(u - r - .2, v0 - .12, 0), F.t, UP, F.n, w + .4, .12, .14, bez=("-z",))
    if kwiaty: skrzynka(F, u, v0, w + .1)
    return q, k_nr + 1


def okno_prost(F, k_nr, u, v0, v1, w, rama="pz_rama", opaska=None, nad="gzyms", kwiaty=True, gl=.22):
    opaska = opaska or OPASKA
    q = box(u - w / 2, v0, u + w / 2, v1)
    F.okno(q, k_nr, gl=gl, mat_ramy=rama, slupki=[u], rygle=[v1 - (v1 - v0) * .28], w_ramy=.08)
    F.relief(opaska, q.buffer(.14, join_style=2).difference(q).difference(box(u - 2, v0 - 2, u + 2, v0)), .05)
    F.S.box(F.g, opaska, F.P(u - w / 2 - .2, v0 - .12, 0), F.t, UP, F.n, w + .4, .12, .14, bez=("-z",))
    if nad == "gzyms": F.gzyms(opaska, u - w / 2 - .3, u + w / 2 + .3, v1 + .16, [(.08, .06), (.12, .14), (.05, .17)])
    elif nad == "trojkat":
        F.gzyms(opaska, u - w / 2 - .3, u + w / 2 + .3, v1 + .16, [(.08, .1)])
        F.relief(opaska, Polygon([(u - w / 2 - .3, v1 + .26), (u + w / 2 + .3, v1 + .26), (u, v1 + .26 + (w + .6) * .26)]), .1)
    if kwiaty: skrzynka(F, u, v0, w + .1)
    return q, k_nr + 1


# ================================================================ URZĄD MIASTA
N0 = (-246.7, -208.7)                      # NE narożnik pawilonu północnego (OSM w88520891)
D_TOT = 53.6                               # od pawilonu do końca skrzydła południowego wzdłuż elewacji
D_GL = 18.6                                # głębokość bryły (do elewacji od Jezuickiej)
H_GZ, H_PAW, H_SZCZYT = 13.6, 15.0, 19.3   # gzyms główny, gzyms pawilonu, szczyt naczółka
V_COK, V_KORD1, V_KORD2 = 1.2, 4.95, 9.3   # cokół, gzymsy kordonowe nad parterem i I piętrem
OKNA_R = ((1.9, 4.2, "prost"), (5.9, 8.3, "prost"), (10.1, 12.6, "luk"))
# odcinki elewacji frontowej (s od południa): (nazwa, s0, s1, t lica, osie)
ODCINKI = [("skrzydlo_pd", 0.0, 16.7, 7.0, 4), ("przeslo_pd", 16.7, 23.0, 0.0, 1), ("srodek", 23.0, 29.0, 1.5, 0),
           ("przeslo_pn", 29.0, 35.2, 0.0, 1), ("skrzydlo_pn", 35.2, 42.1, 7.0, 2), ("pawilon", 42.1, D_TOT, 0.0, 3)]


def rama_urzedu():
    u = np.array([-12.4, -34.8]); u /= np.linalg.norm(u)                    # na południe wzdłuż elewacji (OSM)
    A = np.array(N0) + u * D_TOT
    return Rama(A, -u, np.array([-u[1], u[0]]) * (1 if np.array([-u[1], u[0]])[0] < 0 else -1), D_TOT)


def lico_odcinka(S, g, U, s0, s1, t, h0=0.0):
    return Lico(S, g, U.P(s0, h0, t), U.S3, -U.T3, s1 - s0)


def elewacja_odcinka(S, g, U, nazwa, s0, s1, t, osie, k_nr):
    L = s1 - s0; F = lico_odcinka(S, g, U, s0, s1, t)
    H = H_PAW if nazwa == "pawilon" else H_GZ
    us = [L * (i + .5) / osie for i in range(osie)] if osie else []
    otw = []
    if nazwa == "srodek":
        c = L / 2
        drzwi = Polygon([(c - .9, 0), (c + .9, 0)] + [(c + .9 * math.cos(a), 2.0 + .9 * math.sin(a)) for a in np.linspace(0, math.pi, 13)][1:-1] + [(c - .9, 2.0)]).buffer(0)
        boczne = [Polygon([(u - .28, .9), (u + .28, .9)] + [(u + .28 * math.cos(a), 2.6 + .28 * math.sin(a)) for a in np.linspace(0, math.pi, 9)][1:-1] + [(u - .28, 2.6)]).buffer(0) for u in (c - 1.55, c + 1.55)]
        bal = Polygon([(c - .7, 3.45), (c + .7, 3.45)] + [(c + .7 * math.cos(a), 6.2 + .7 * math.sin(a)) for a in np.linspace(0, math.pi, 13)][1:-1] + [(c - .7, 6.2)]).buffer(0)
        duze = Polygon([(c - .85, 8.6), (c + .85, 8.6)] + [(c + .85 * math.cos(a), 11.5 + .85 * math.sin(a)) for a in np.linspace(0, math.pi, 15)][1:-1] + [(c - .85, 11.5)]).buffer(0)
        otw = [drzwi, bal, duze] + boczne
    else:
        for (v0, v1, rodz) in OKNA_R:
            for u in us:
                w = 1.3 if rodz == "luk" else 1.25
                if rodz == "luk":
                    r = w / 2; otw.append(Polygon([(u - r, v0), (u + r, v0)] + [(u + r * math.cos(a), v1 - r + r * math.sin(a)) for a in np.linspace(0, math.pi, 15)][1:-1] + [(u - r, v1 - r)]).buffer(0))
                else: otw.append(box(u - w / 2, v0, u + w / 2, v1))
    F.sciana("pz_cokol", 0, V_COK, otw); F.sciana("pz_krem", V_KORD2, H, otw)
    bonie(F, V_COK, V_KORD2, otw)
    F.gzyms("pz_krem_bon", 0, L, V_COK, [(.06, .08), (.1, .16)])
    F.gzyms("pz_bialy_urz", 0, L, V_KORD1, [(.08, .06), (.12, .14), (.06, .18)])
    F.gzyms("pz_bialy_urz", 0, L, V_KORD2, [(.1, .06), (.14, .16), (.06, .2)])
    if nazwa == "srodek":
        c = L / 2
        F.drzwi(drzwi, "pz_rama", gl=.45, szklo=Polygon([(c - .6, 2.1)] + [(c + .6 * math.cos(a), 2.1 + .6 * math.sin(a)) for a in np.linspace(0, math.pi, 9)] + [(c - .6, 2.1)]).buffer(0), k_nr=k_nr); k_nr += 1
        F.relief("pz_bialy_urz", drzwi.buffer(.22).difference(drzwi).difference(box(0, -1, L, 0)), .08)
        for q in boczne:
            F.okno(q, k_nr, gl=.25, mat_ramy="pz_rama", slupki=[], rygle=[]); k_nr += 1
            F.relief("pz_bialy_urz", q.buffer(.1).difference(q).difference(box(0, -1, L, .9)), .05)
        F.drzwi(bal, "pz_rama", gl=.3, szklo=bal.buffer(-.12), k_nr=k_nr); k_nr += 1
        F.relief("pz_bialy_urz", bal.buffer(.18).difference(bal).difference(box(0, -1, L, 3.45)), .06)
        F.okno(duze, k_nr, gl=.25, mat_ramy="pz_rama", slupki=[c - .3, c + .3], rygle=[10.2, 11.5], w_ramy=.08); k_nr += 1
        F.relief("pz_bialy_urz", duze.buffer(.24).difference(duze).difference(box(0, -1, L, 8.6)), .07)
        F.S.box(g, "pz_bialy_urz", F.P(c - 1.1, 8.48, 0), F.t, UP, F.n, 2.2, .12, .16, bez=("-z",)); skrzynka(F, c, 8.6, 1.8)
        # balkon nad wejściem (płyta z fasetą, tralki, kwiaty na balustradzie) — wysunięty do lica przęseł
        bd = 1.55; b0, b1 = c - 2.35, c + 2.35
        S.box(g, "pz_bialy_urz", F.P(b0, 3.05, bd), F.t, UP, -F.n, b1 - b0, .4, bd + .02)
        for k in range(3):
            S.box(g, "pz_bialy_urz", F.P(b0 + .25 + k * .25, 2.65 - k * .12, bd - .25 - k * .35), F.t, UP, -F.n, b1 - b0 - .5 - k * .5, .4, .3)
        tralki_pas(S, g, F.P(b0 + .08, 3.45, bd - .1), F.t, F.n, b1 - b0 - .16, h=.9, mat="pz_bialy_urz")
        for su, uu in ((-1, b0 + .1), (1, b1 - .1)):
            tralki_pas(S, g, F.P(uu, 3.45, bd - .1), -F.n, F.t * su, bd - .2, h=.9, mat="pz_bialy_urz")
        Fb = Lico(S, g, F.P(b0, 0, bd + .02), F.t, F.n, b1 - b0)
        for uu in np.arange(.6, b1 - b0 - .3, 1.15): skrzynka(Fb, uu, 4.38, 1.0)
        Fb.relief("pz_bialy_urz", box(1.6, 3.12, b1 - b0 - 1.6, 3.4), .03)
        naroznik_boniowany(F, 0, .55, V_COK, H, d=.08); naroznik_boniowany(F, L - .55, L, V_COK, H, d=.08)
    else:
        k_ok = 0
        for (v0, v1, rodz) in OKNA_R:
            for u in us:
                q = otw[k_ok]; k_ok += 1
                if rodz == "luk": _, k_nr = okno_luk(F, k_nr, u, v0, v1, 1.3)
                else: _, k_nr = okno_prost(F, k_nr, u, v0, v1, 1.25, nad="gzyms" if v0 > 5 else None)
        if nazwa in ("przeslo_pd", "przeslo_pn", "pawilon"):
            naroznik_boniowany(F, 0, .6, V_COK, H, d=.08); naroznik_boniowany(F, L - .6, L, V_COK, H, d=.08)
    # gzyms koronujący (pawilon wyżej, z fryzem)
    if nazwa == "pawilon":
        F.gzyms("pz_bialy_urz", 0, L, H_GZ, [(.08, .05), (.12, .12)])
        for u in np.arange(1.2, L - 1.0, 1.8): F.relief("pz_bialy_urz", box(u - .5, H_GZ + .35, u + .5, H_GZ + 1.0), .04)
    F.gzyms("pz_bialy_urz", 0, L, H, [(.12, .06), (.18, .16), (.3, .3), (.36, .42), (.1, .48)])
    return k_nr


def szczyt_zegara(S, g, U, s0, s1, t):
    """Barokowy szczyt nad środkowym przęsłem z zegarem (IMG_2730): wolutowy obrys 14,1 → 16,8 m."""
    L = s1 - s0; c = L / 2; y0 = H_GZ + .48
    F = Lico(S, g, U.P(s0, y0, t - .02), U.S3, -U.T3, L)
    pts = [(0.3, 0), (L - .3, 0), (L - .3, .7)]
    for a in np.linspace(0, math.pi / 2, 7): pts.append((L - .3 - .9 + .9 * math.cos(a), .7 + .9 * math.sin(a)))
    pts += [(L - 1.5, 1.6), (c + .9, 2.0)]
    for a in np.linspace(0, math.pi, 11): pts.append((c + .9 * math.cos(a), 2.0 + .5 * math.sin(a)))
    pts += [(1.5, 1.6)]
    for a in np.linspace(math.pi / 2, math.pi, 7): pts.append((.3 + .9 + .9 * math.cos(a), .7 + .9 * math.sin(a)))
    pts += [(.3, .7)]
    szczyt = Polygon(pts).buffer(0)
    zeg = Point(c, 1.25).buffer(.62, 24)
    F.tri("pz_krem", szczyt.difference(zeg))
    Lico(S, g, U.P(s0, y0, t + .4), U.S3, -U.T3, L).tri("pz_krem", szczyt, kier=-1)
    F.relief("pz_bialy_urz", szczyt.difference(szczyt.buffer(-.18)), .08)
    F.relief("pz_bialy_urz", zeg.buffer(.12).difference(zeg), .06)
    # tarcza zegara (naklejka na kwadracie wpisanym w otwór; poza kołem tło = barwa ściany)
    F.napis("pz_zegar", c - .62, c + .62, .63, 1.87, w=.02)
    S.rura(g, "pz_bialy_urz", F.P(c, 2.5, -.1), F.P(c, 3.0, -.1), .09, seg=6)


def dach_czterospadowy(S, g, U, s0, s1, t0, t1, okap, kal, mat="pz_dach", o=.35):
    """Dach czterospadowy nad prostokątem (s0..s1) × (t0..t1) — kalenica wzdłuż dłuższego boku."""
    Ls, Lt = s1 - s0, t1 - t0
    if Ls >= Lt:
        Ur = U.przesun(0, t0)
        dach_dwuspad(S, g, Ur, s0, s1, Lt, okap, kal, mat, o, (True, True))
    else:
        Ur = Rama(np.array(U.plan(s1, t0)), U.et, -U.es, Lt)                 # s' wzdłuż t od t0, t' od s1 do s0
        dach_dwuspad(S, g, Ur, 0, Lt, Ls, okap, kal, mat, o, (True, True))


def dach_pawilonu(S, g, U, s0, s1, D):
    """Pawilon: dach dwuspadowy z kalenicą w głąb, od frontu naczółek (trójkąt), od tyłu połać czterospadowa."""
    L = s1 - s0; c = s0 + L / 2; yk = H_SZCZYT - .3; o = .35; y0 = H_PAW + .48
    E = lambda s, t: U.P(s, y0, t); K = lambda t: U.P(c, yk, t)
    polac(S, g, "pz_dach", [E(s0 - o, -o), E(s0 - o, D + o), K(D + o - L / 2), K(-o)])
    polac(S, g, "pz_dach", [E(s1 + o, D + o), E(s1 + o, -o), K(-o), K(D + o - L / 2)])
    polac(S, g, "pz_dach", [E(s0 - o, D + o), E(s1 + o, D + o), K(D + o - L / 2)])
    # naczółek z gzymsem i ozdobnym kartuszem w tympanonie
    F = Lico(S, g, U.P(s0, y0, -.02), U.S3, -U.T3, L)
    tymp = Polygon([(0, 0), (L, 0), (L / 2, H_SZCZYT - y0)])
    F.tri("pz_krem", tymp)
    Lico(S, g, U.P(s0, y0, .4), U.S3, -U.T3, L).tri("pz_krem", tymp, kier=-1)
    F.relief("pz_bialy_urz", tymp.difference(tymp.buffer(-.35)), .22)
    F.relief("pz_bialy_urz", Point(L / 2, 1.35).buffer(.75, 16).difference(Point(L / 2, 1.35).buffer(.55, 16)), .08)
    F.relief("pz_bialy_urz", Polygon([(L / 2 - 1.6, 1.25), (L / 2 - .75, 1.05), (L / 2 - .75, 1.65), (L / 2 - 1.4, 1.5)]), .05)
    F.relief("pz_bialy_urz", Polygon([(L / 2 + 1.6, 1.25), (L / 2 + .75, 1.05), (L / 2 + .75, 1.65), (L / 2 + 1.4, 1.5)]), .05)
    S.box(g, "pz_bialy_urz", U.P(c - .2, H_SZCZYT - .1, -.25), U.S3, UP, U.T3, .4, .45, .45)


def tylna_i_boki_urzedu(S, g, U, k_nr):
    """Elewacja od Jezuickiej (t = D_GL), boki pawilonu i skrzydeł (zwroty między licami) — te same rzędy okien."""
    rzedy = [(1.9, 4.2), (5.9, 8.3), (10.1, 12.4)]
    def sciana(o, t_, n_, L, H, osie_krok=3.2, okna_=True):
        F = Lico(S, g, o, t_, n_, L)
        n = max(0, int(L // osie_krok)); us = [L * (i + .5) / n for i in range(n)] if n else []
        otw = [box(u - .62, a, u + .62, b) for (a, b) in rzedy for u in us] if okna_ else []
        F.sciana("pz_cokol", 0, V_COK, otw); F.sciana("pz_krem", min(V_KORD2, H), H, otw)
        bonie(F, V_COK, min(V_KORD2, H), otw)
        for q in otw:
            F.okno(q, k_nr_[0], gl=.2, mat_ramy="pz_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .6]); k_nr_[0] += 1
            F.S.box(F.g, "pz_bialy_urz", F.P(q.bounds[0] - .15, q.bounds[1] - .1, 0), F.t, UP, F.n, q.bounds[2] - q.bounds[0] + .3, .1, .12, bez=("-z",))
        F.gzyms("pz_bialy_urz", 0, L, V_KORD2, [(.1, .06), (.14, .16)])
        F.gzyms("pz_bialy_urz", 0, L, H, [(.12, .06), (.18, .16), (.3, .3), (.36, .42)])
    k_nr_ = [k_nr]
    # tył od Jezuickiej (patrząc z zachodu: w prawo = na południe)
    sciana(U.P(D_TOT, 0, D_GL), -U.S3, U.T3, D_TOT, H_GZ)
    # pawilon: bok północny (od Farnej) i bok południowy (od skrzydła, t 0..7)
    sciana(U.P(D_TOT, 0, 0), U.T3, U.S3, D_GL, H_PAW)
    sciana(U.P(42.1, 0, 7.0), -U.T3, -U.S3, 7.0, H_PAW, okna_=True)
    # zwroty skrzydeł do przęseł środkowego bloku
    sciana(U.P(35.2, 0, 0), U.T3, U.S3, 7.0, H_GZ)                    # bok przęsła pn (na północ)
    sciana(U.P(16.7, 0, 7.0), -U.T3, -U.S3, 7.0, H_GZ)                # bok przęsła pd (na południe)
    for F in (Lico(S, g, U.P(23.0, 0, 0), U.T3, U.S3, 1.5), Lico(S, g, U.P(29.0, 0, 1.5), -U.T3, -U.S3, 1.5)):   # wnęka środkowego przęsła
        F.sciana("pz_cokol", 0, V_COK); F.sciana("pz_krem", V_KORD2, H_GZ); bonie(F, V_COK, V_KORD2, [])
    # koniec skrzydła południowego (s = 0, t 7..D_GL) — do aneksu
    sciana(U.P(0, 0, D_GL), -U.T3, -U.S3, D_GL - 7.0, H_GZ, okna_=False)
    return k_nr_[0]


def urzad(S, polys, k_nr):
    # 8.12 (właściciel 21:37: „urząd miasta… on chyba nie wygląda podobnie”; Street View 06.2025): urząd jest kremowobiały
    # z białymi opaskami — opaski i gzymsy w jego własnym materiale (pz_bialy_urz), nie w szarawym pw_bialy reszty Rynku
    global OPASKA
    OPASKA = "pz_bialy_urz"
    try: return _urzad(S, polys, k_nr)
    finally: OPASKA = "pw_bialy"


def _urzad(S, polys, k_nr):
    U = rama_urzedu(); g = "zachod_urzad"
    for (nazwa, s0, s1, t, osie) in ODCINKI:
        k_nr = elewacja_odcinka(S, g, U, nazwa, s0, s1, t, osie, k_nr)
    szczyt_zegara(S, g, U, 23.0, 29.0, 1.5)
    k_nr = tylna_i_boki_urzedu(S, g, U, k_nr)
    # dachy: środkowy blok z wnęką (czterospadowy), skrzydła (dwuspadowe z kalenicą wzdłuż), pawilon (naczółek)
    dach_czterospadowy(S, g, U, 16.7, 35.2, 0.0, D_GL, H_GZ + .45, H_GZ + 5.2)
    dach_czterospadowy(S, g, U, 0.0, 16.7, 7.0, D_GL, H_GZ + .45, H_GZ + 4.0)
    dach_czterospadowy(S, g, U, 35.2, 42.1, 7.0, D_GL, H_GZ + .45, H_GZ + 4.0)
    dach_pawilonu(S, g, U, 42.1, D_TOT, D_GL)
    for (s_, t_) in ((19.5, 9.0), (32.5, 9.0), (8.0, 12.5), (38.6, 12.5), (26.0, 15.0)):
        komin(S, g, U, s_, t_, H_GZ + 2.0, 3.4, mat="pz_krem")
    bryly = {"U_pd": U.prostokat(0.0, 16.7, 7.0, D_GL), "U_sr": U.prostokat(16.7, 35.2, 0.0, D_GL),
             "U_pn": U.prostokat(35.2, 42.1, 7.0, D_GL), "U_paw": U.prostokat(42.1, D_TOT, 0.0, D_GL)}
    return bryly, U, k_nr


def blok_obrys(S, g, P, H, rzedy, mat, k_nr, krok=3.0, wys_dachu=3.5, kom=True, sasiedzi=None):
    """Prosty blok w stylu urzędu na obrysie OSM: ściany po krawędziach (okna w rzędach, boniowany parter),
    gzyms, dach czterospadowy nad najmniejszym prostokątem obrysu."""
    from shapely.geometry.polygon import orient
    Q = orient(P.simplify(.4), 1.0); pts = list(Q.exterior.coords)
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        L = math.hypot(x1 - x0, z1 - z0)
        if L < .3: continue
        a = np.array([x0, 0., z0]); b = np.array([x1, 0., z1]); t = (b - a) / L; n = nrm(np.cross(t, UP))
        if Q.contains(Point(*((a + b) / 2 + n * .3)[[0, 2]])): n = -n
        if np.dot(np.cross(UP, -n), t) < 0: a, t = b, -t                     # t w prawo patrząc na ścianę
        if sasiedzi is not None and sasiedzi.buffer(.3).contains(Point((x0 + x1) / 2, (z0 + z1) / 2)): continue   # ściana przy urzędzie: zakryta
        F = Lico(S, g, a, t, n, L)
        m = int(L // krok); us = [L * (i + .5) / m for i in range(m)] if m else []
        otw = [box(u - .6, v0, u + .6, v1) for (v0, v1) in rzedy for u in us]
        F.sciana("pz_cokol", 0, V_COK, otw); vb = min(V_KORD2, H - .4); F.sciana(mat, vb, H, otw)
        bonie(F, V_COK, vb, otw, mat=mat)
        for q in otw:
            F.okno(q, k_nr, gl=.2, mat_ramy="pz_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .55]); k_nr += 1
            F.S.box(g, "pw_bialy", F.P(q.bounds[0] - .15, q.bounds[1] - .1, 0), F.t, UP, F.n, q.bounds[2] - q.bounds[0] + .3, .1, .12, bez=("-z",))
            if q.bounds[1] > 4: skrzynka(F, (q.bounds[0] + q.bounds[2]) / 2, q.bounds[1], 1.3)
        if L >= 3.0: F.gzyms("pw_bialy", 0, L, H, [(.12, .06), (.18, .16), (.3, .3), (.34, .4)])     # w wąskich wnękach bez gzymsu (belki)
    R = Q.minimum_rotated_rectangle; rp = list(R.exterior.coords)[:4]
    e0 = np.array(rp[1]) - np.array(rp[0]); e1 = np.array(rp[2]) - np.array(rp[1])
    if np.linalg.norm(e0) < np.linalg.norm(e1): rp = rp[1:] + rp[:1]; e0, e1 = e1, np.array(rp[2]) - np.array(rp[1])
    Lr, Dr = float(np.linalg.norm(e0)), float(np.linalg.norm(e1))
    Ur = Rama(rp[0], e0, e1, Lr)
    dach_dwuspad(S, g, Ur, 0, Lr, Dr, H + .4, H + .4 + wys_dachu, "pz_dach", .35, (True, True))
    if kom:
        for f in (.25, .75): komin(S, g, Ur, Lr * f, Dr * .5, H + 1.5, 3.0, mat="pz_krem")
    return k_nr


def flagi(S, g, pozycje):
    """Trzy maszty z flagami przed skrzydłem południowym (IMG_2729–2730): miasto, Polska, Unia."""
    for (x, z), mat in zip(pozycje, ("pz_flaga_miasto", "pz_flaga_pl", "pz_flaga_ue")):
        a = np.array([x, .12, z]); S.rura(g, "stal", a, a + UP * 11.0, .06, seg=8)
        S.rura(g, "stal", a + UP * 11.0, a + UP * 11.15, .1, seg=8)
        F = Lico(S, g, a + UP * 9.0 + np.array([.07, 0, 0]), np.array([1., 0, 0]), np.array([0, 0, 1.]), 1.8)
        F.napis(mat, 0, 1.8, 0, 1.15, w=.0); Lico(S, g, a + UP * 9.0 + np.array([1.87, 0, 0]), np.array([-1., 0, 0]), np.array([0, 0, -1.]), 1.8).napis(mat, 0, 1.8, 0, 1.15, w=.0)


# ================================================================ NIEDŹWIEDZIA
def stefana2(S, g, U, s0, s1, k_nr):
    """Stefana Batorego 2 (IMG_2714–2717): żółta, 3 osie od Niedźwiedziej; parter — informacja turystyczna (ramy wiśniowe,
    pas szyldu z kratkami po bokach), I i II p. okna w białych opaskach z płycinami pod spodem, fryz z małymi okienkami."""
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L); c = L / 2; us = [c - 2.75, c, c + 2.75]
    lok = [box(c - 3.6, .6, c - 1.0, 3.3), box(c + 1.0, .6, c + 3.6, 3.3)]; dz = box(c - .7, .12, c + .7, 3.2)
    o1 = [box(u - .6, 5.5, u + .6, 7.5) for u in us]; o2 = [box(u - .6, 8.7, u + .6, 10.5) for u in us]
    fr = [box(u - .22, 11.75, u + .22, 12.15) for u in np.linspace(.9, L - .9, 6)]
    otw = lok + [dz] + o1 + o2 + fr
    F.sciana("pz_cokol", 0, .6, otw); F.sciana("pz_zolty_s2", .6, 13.4, otw)
    for q in lok: F.okno(q, k_nr, gl=.2, mat_ramy="pz_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[2.6]); k_nr += 1
    F.drzwi(dz, "pz_rama", gl=.22, szklo=box(c - .55, .4, c + .55, 3.0), k_nr=k_nr); k_nr += 1
    F.relief("pw_bialy", box(0, 3.45, L, 4.15).difference(box(.95, 3.5, L - .95, 4.1)), .04)
    SZ.szyld(F, "pz_szyld_info", .95, L - .95, 3.55, 4.05, w0=.01)
    for u_ in (.15, L - .75): F.relief("kratka", box(u_, 3.55, u_ + .6, 4.05), .05)
    F.gzyms("pw_bialy", 0, L, 4.3, [(.1, .06), (.14, .16), (.06, .2)])
    for rz, nad in ((o1, "gzyms"), (o2, None)):
        for q in rz:
            u = (q.bounds[0] + q.bounds[2]) / 2; v0, v1 = q.bounds[1], q.bounds[3]
            F.okno(q, k_nr, gl=.2, mat_ramy="pcv", slupki=[u], rygle=[v1 - .5]); k_nr += 1
            F.relief("pw_bialy", q.buffer(.13, join_style=2).difference(q).difference(box(u - 2, 0, u + 2, v0)), .05)
            F.S.box(g, "pw_bialy", F.P(u - .78, v0 - .12, 0), F.t, UP, F.n, 1.56, .12, .13, bez=("-z",))
            pl = box(u - .7, v0 - .85, u + .7, v0 - .25); F.relief("pw_bialy", pl.difference(pl.buffer(-.08)), .03)
            if nad: F.gzyms("pw_bialy", u - .85, u + .85, v1 + .15, [(.07, .06), (.1, .13)])
    for q in fr: F.okno(q, k_nr, gl=.12, mat_ramy="pcv", slupki=[], rygle=[]); k_nr += 1
    F.gzyms("pw_bialy", 0, L, 7.95, [(.06, .05), (.08, .1)])
    F.gzyms("pw_bialy", 0, L, 11.35, [(.06, .05), (.08, .1)])
    F.gzyms("pw_bialy", 0, L, 12.45, [(.1, .05), (.16, .15), (.26, .3), (.3, .4)])
    # bok od Stefana Batorego (wschodni, 26 m): te same pasy, okna co ok. 3 m, parter z oknami lokali
    D = GLEB["S2"]; Fb = Lico(S, g, U.P(s0, 0, D), -U.T3, -U.S3, D)
    ts = [D * (i + .5) / 8 for i in range(8)]
    ob = [box(t - .6, a, t + .6, b) for t in ts for (a, b) in ((5.5, 7.5), (8.7, 10.5))] + [box(t - .7, .9, t + .7, 3.2) for t in ts]
    Fb.sciana("pz_cokol", 0, .6, ob); Fb.sciana("pz_zolty_s2", .6, 13.4, ob)
    for q in ob:
        Fb.okno(q, k_nr, gl=.18, mat_ramy="pcv" if q.bounds[1] > 4 else "pz_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .5]); k_nr += 1
        Fb.relief("pw_bialy", q.buffer(.12, join_style=2).difference(q).difference(box(q.bounds[0] - 1, 0, q.bounds[2] + 1, q.bounds[1])), .04)
    for v in (4.3, 7.95): Fb.gzyms("pw_bialy", 0, D, v, [(.08, .05), (.12, .12)])
    Fb.gzyms("pw_bialy", 0, D, 12.45, [(.1, .05), (.16, .15), (.26, .3), (.3, .4)])
    return k_nr


def pozytywka_n3(S, g, U, s0, s1, k_nr):
    """Niedźwiedzia 3 (IMG_2715–2717): biała, parter restauracji (ramy wiśniowe, malowane płyciny), duże litery POZYTYWKA
    i podpis, I p. 3 okna z ornamentem roślinnym nad nimi, okap 8,6 m, stromy dach z dachówki z dużą lukarną i małą
    lukarną szczytową nad nią."""
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L); c = L / 2; us = [c - 2.0, c, c + 2.0]
    lok = [box(.55, .45, c - .9, 3.6), box(c + .9, .45, L - .55, 3.6)]; dz = box(c - .65, .12, c + .65, 3.4)
    o1 = [box(u - .55, 5.6, u + .55, 7.6) for u in us]
    otw = lok + [dz] + o1
    F.sciana("pz_cokol", 0, .45, otw); F.sciana("pz_bialy_n3", .45, 8.6, otw)
    for q in lok: F.okno(q, k_nr, gl=.2, mat_ramy="pz_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[2.9]); k_nr += 1
    F.drzwi(dz, "pz_rama", gl=.22, szklo=box(c - .5, .4, c + .5, 3.2), k_nr=k_nr); k_nr += 1
    for u_ in (.05, L - .5): F.relief("pw_bialy", box(u_, .6, u_ + .45, 3.5), .02)
    SZ.szyld(F, "pz_szyld_kat2", .3, L - .3, 3.85, 4.2)
    SZ.szyld(F, "pz_szyld_kat", c - 2.4, c + 2.4, 4.4, 5.1, w0=.02)
    for q in o1:
        u = (q.bounds[0] + q.bounds[2]) / 2
        F.okno(q, k_nr, gl=.2, mat_ramy="pz_rama", slupki=[u], rygle=[7.1]); k_nr += 1
        F.relief("pw_bialy", q.buffer(.1, join_style=2).difference(q).difference(box(u - 2, 0, u + 2, 5.6)), .04)
        F.S.box(g, "pw_bialy", F.P(u - .7, 5.48, 0), F.t, UP, F.n, 1.4, .12, .12, bez=("-z",))
        for k in range(5):                                                    # ornament roślinny (wić) nad oknem
            a_ = k / 4; F.relief("pw_bialy", Point(u - .8 + 1.6 * a_, 7.95 + .12 * math.sin(a_ * 6.3)).buffer(.07, 6), .02)
        F.relief("pw_bialy", box(u - .85, 7.92, u + .85, 7.97), .02)
    F.gzyms("pw_bialy", 0, L, 8.3, [(.1, .06), (.16, .16), (.24, .3)])
    return k_nr


def dach_pozytywki(S, g, U, s0, s1, D):
    """Stromy dach (kalenica wzdłuż ulicy) z dachówki; lukarna trójokienna i nad nią mała lukarna szczytowa (IMG_2716)."""
    okap, kal = 8.75, 14.6
    dach_dwuspad(S, g, U, s0, s1, D, okap, kal, "pz_dachowka", .35, (False, False))
    L = s1 - s0; c = s0 + L / 2; k = (kal - okap) / (D / 2 + .35)
    def lukarna(w, tF, h, yF, okien, szczyt):
        F = Lico(S, g, U.P(c - w / 2, yF, tF), U.S3, -U.T3, w)
        qs = [box(w * (i + .5) / okien - w / okien / 2 + .12, .25, w * (i + .5) / okien + w / okien / 2 - .12, h - .25) for i in range(okien)]
        F.sciana("pz_bialy_n3", 0, h, qs)
        for q in qs: F.okno(q, 30, gl=.08, mat_ramy="pz_rama", rygle=[q.bounds[3] - .35]);
        tB = (yF + h - okap) / k - .35
        for su in (0, 1): sciana_profil(S, g, U, "pz_dachowka", c - w / 2 + su * w, 1 if su else -1, Polygon([(tF, yF), (tF, yF + h), (tB, yF + h)]))
        if szczyt:
            yk = yF + h + w / 2 * .9
            polac(S, g, "pz_dachowka", [U.P(c - w / 2 - .15, yF + h, tF - .2), U.P(c, yk, tF - .2), U.P(c, yk, tB + .6), U.P(c - w / 2 - .15, yF + h, tB + .6)])
            polac(S, g, "pz_dachowka", [U.P(c + w / 2 + .15, yF + h, tB + .6), U.P(c, yk, tB + .6), U.P(c, yk, tF - .2), U.P(c + w / 2 + .15, yF + h, tF - .2)])
            Lico(S, g, U.P(c - w / 2, yF + h, tF), U.S3, -U.T3, w).tri("pz_bialy_n3", Polygon([(0, 0), (w, 0), (w / 2, yk - yF - h)]))
        else:
            plaski_wielokat(S, g, "obrobka", [U.P(c - w / 2 - .12, yF + h, tF - .15), U.P(c + w / 2 + .12, yF + h, tF - .15),
                                             U.P(c + w / 2 + .12, yF + h + .08, tB + .3), U.P(c - w / 2 - .12, yF + h + .08, tB + .3)], UP)
    lukarna(4.0, .5, 1.6, okap + (.5 + .35) * k - .05, 3, True)
    lukarna(1.7, 2.7, 1.25, okap + (2.7 + .35) * k - .05, 2, True)


def mietowa_n5(S, g, U, s0, s1, k_nr):
    """Niedźwiedzia 5 (IMG_2716–2717, 2725): miętowobiała, parter lokalu (agencja FLARA, szyld W POZYTYWCE), I i II p.
    po 3 okna w zielonych ramach z gzymsami nadokiennymi, fryz z parami małych okienek, gzyms z ząbkami."""
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L); c = L / 2; us = [c - 2.1, c, c + 2.1]
    lok = [box(c - .2, .5, L - .5, 3.3)]; dz = box(.6, .12, 1.8, 3.3)
    o1 = [box(u - .55, 5.4, u + .55, 7.4) for u in us]; o2 = [box(u - .55, 8.5, u + .55, 10.3) for u in us]
    fr = [box(u + d_ - .16, 10.95, u + d_ + .16, 11.4) for u in us for d_ in (-.22, .22)]
    otw = lok + [dz] + o1 + o2 + fr
    F.sciana("pz_cokol", 0, .5, otw); F.sciana("pz_mieta_n5", .5, 12.4, otw)
    F.okno(lok[0], k_nr, gl=.2, mat_ramy="pz_rama", slupki=[(lok[0].bounds[0] + lok[0].bounds[2]) / 2], rygle=[2.7]); k_nr += 1
    F.drzwi(dz, "pz_rama", gl=.22, szklo=box(.8, .4, 1.6, 3.0), k_nr=k_nr); k_nr += 1
    SZ.szyld(F, "pz_szyld_flara", .3, 2.0, 3.7, 4.2, w0=.01)
    SZ.szyld(F, "pz_szyld_kat3", c - .3, L - .2, 3.55, 4.25)
    S.rura(g, "latarnia_czarna", F.P(2.4, 3.9, 0), F.P(2.4, 3.9, .45), .03, seg=5)
    S.box(g, "latarnia_czarna", F.P(2.27, 3.45, .35), F.t, UP, F.n, .26, .5, .26)
    F.gzyms("pw_bialy", 0, L, 4.55, [(.1, .06), (.14, .16)])
    for rz in (o1, o2):
        for q in rz:
            u = (q.bounds[0] + q.bounds[2]) / 2; v0, v1 = q.bounds[1], q.bounds[3]
            F.okno(q, k_nr, gl=.2, mat_ramy="pz_rama_ziel", slupki=[u], rygle=[v1 - .5]); k_nr += 1
            F.relief("pw_bialy", q.buffer(.13, join_style=2).difference(q).difference(box(u - 2, 0, u + 2, v0)), .05)
            F.S.box(g, "pw_bialy", F.P(u - .75, v0 - .12, 0), F.t, UP, F.n, 1.5, .12, .13, bez=("-z",))
            F.gzyms("pw_bialy", u - .85, u + .85, v1 + .15, [(.08, .06), (.12, .14), (.05, .18)])
    for q in fr: F.okno(q, k_nr, gl=.12, mat_ramy="pz_rama_ziel", slupki=[], rygle=[]); k_nr += 1
    F.gzyms("pw_bialy", 0, L, 8.0, [(.06, .05), (.08, .1)])
    F.gzyms("pw_bialy", 0, L, 11.75, [(.1, .05), (.12, .12)])
    for u in np.arange(.1, L, .26): S.box(g, "pw_bialy", F.P(u, 11.9, 0), F.t, UP, F.n, .13, .15, .15)
    F.gzyms("pw_bialy", 0, L, 12.05, [(.1, .18), (.18, .36), (.06, .4)])
    return k_nr


def bezowa_n7(S, g, U, s0, s1, k_nr):
    """Niedźwiedzia 7 (IMG_2722–2728): beżowa, 7 gęstych osi okien (białe, trójdzielne) z płycinami między piętrami i wykusz
    na I–II p. od zachodu; parter: biuro podróży (witryna), drzwi, przejazd bramny (FRYZJER), zakład optyczny (3 okna
    w brązowych ramach, złote litery), okno i drzwi; na płaskim dachu 4 ciemne nadbudówki."""
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L)
    us = [2.5 + 1.52 * i for i in range(7)]
    witr = box(.25, .55, 3.0, 3.3); dz1 = box(3.8, .12, 4.75, 3.1); brama = box(5.5, .0, 7.7, 3.55)
    opt = [box(a, .55, b, 3.3) for a, b in ((8.5, 9.7), (10.2, 11.4), (11.9, 13.2))]; ok = box(13.8, .55, 15.3, 3.3); dz2 = box(15.5, .12, 16.3, 3.1)
    o1 = [box(u - .48, 5.5, u + .48, 7.05) for u in us]; o2 = [box(u - .48, 8.9, u + .48, 10.45) for u in us]
    otw = [witr, dz1, brama, ok, dz2] + opt + o1 + o2
    F.sciana("pz_cokol", 0, .55, otw); F.sciana("pz_bez_n7", .55, 11.8, otw)
    for q in [witr, ok] + opt:
        F.okno(q, k_nr, gl=.2, mat_ramy="pz_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2] if q.bounds[2] - q.bounds[0] > 1.6 else [], rygle=[2.7]); k_nr += 1
    for q in (dz1, dz2):
        F.drzwi(q, "pz_rama", gl=.22, szklo=box(q.bounds[0] + .15, 1.2, q.bounds[2] - .15, q.bounds[3] - .3), k_nr=k_nr); k_nr += 1
    # przejazd bramny: głęboka sień (ściany, strop), krata w głębi
    a0, a1 = 5.5, 7.7
    for u_ in (a0, a1):
        S.box(g, "pz_bez_n7", U.P(s0 + u_ - (.02 if u_ == a0 else 0), 0, 0), U.S3, UP, U.T3, .02, 3.55, 6.0)
    S.box(g, "pz_bez_n7", U.P(s0 + a0, 3.55, 0), U.S3, UP, U.T3, a1 - a0, .1, 6.0)
    S.box(g, "kratka", U.P(s0 + a0, 0, 6.0), U.S3, UP, U.T3, a1 - a0, 3.55, .05)
    SZ.szyld(F, "pz_szyld_fryz", 5.6, 7.6, 3.63, 4.12, w0=.01, d_tla=.06)
    SZ.szyld(F, "pz_szyld_biuro", .3, 2.95, 3.43, 3.97, w0=.01, d_tla=.06)
    SZ.szyld(F, "pz_szyld_opt", 8.0, 13.4, 3.6, 4.25, w0=.01)
    F.gzyms("pw_bialy", 0, L, 4.45, [(.08, .05), (.1, .1)])
    for rz in (o1, o2):
        for q in rz:
            u = (q.bounds[0] + q.bounds[2]) / 2
            F.okno(q, k_nr, gl=.16, mat_ramy="pcv", slupki=[u - .16, u + .16], rygle=[q.bounds[3] - .45]); k_nr += 1
            F.S.box(g, "obrobka", F.P(u - .55, q.bounds[1] - .06, 0), F.t, UP, F.n, 1.1, .06, .1, bez=("-z",))
    for u in us: F.relief("pz_bez_n7", box(u - .55, 7.6, u + .55, 8.4).difference(box(u - .5, 7.65, u + .5, 8.35)), .02)
    F.gzyms("pw_bialy", 0, L, 11.35, [(.08, .05), (.12, .12), (.06, .15)])
    # wykusz (I–II p.) od zachodu: front i boki przeszklone, wspornik, daszek
    wu0, wu1, d_ = 12.8, 16.2, .9; y0, y1 = 5.1, 11.15
    for (ua, ta), (ub, tb) in (((wu0, 0), (wu0, -d_)), ((wu0, -d_), (wu1, -d_)), ((wu1, -d_), (wu1, 0))):
        a3 = U.P(s0 + ua, y0, ta); b3 = U.P(s0 + ub, y0, tb); Ls = float(np.linalg.norm(b3 - a3))
        nn = nrm(np.cross(b3 - a3, UP)); nn = nn if np.dot(nn, -U.T3) + np.dot(nn, U.P(s0 + (ua + ub) / 2, 0, -5) - U.P(s0 + (ua + ub) / 2, 0, (ta + tb) / 2)) > 0 else -nn
        if abs(ta - tb) > .1: nn = U.S3 * (1 if ua > (wu0 + wu1) / 2 else -1)
        Fw = Lico(S, g, a3 if np.dot(np.cross(UP, -nn), nrm(b3 - a3)) > 0 else b3, nrm(b3 - a3) if np.dot(np.cross(UP, -nn), nrm(b3 - a3)) > 0 else -nrm(b3 - a3), nn, Ls)
        qs = [box(.1, v0 - y0, Ls - .1, v1 - y0) for v0, v1 in ((5.7, 7.25), (9.05, 10.6))]
        Fw.sciana("pz_bez_n7", 0, y1 - y0, qs)
        for q in qs:
            n_ = max(1, int((q.bounds[2] - q.bounds[0]) // .75))
            Fw.okno(q, k_nr, gl=.1, mat_ramy="pcv", slupki=[q.bounds[0] + (q.bounds[2] - q.bounds[0]) * (i + 1) / (n_ + 1) for i in range(n_)], rygle=[q.bounds[3] - .45]); k_nr += 1
    plaski_wielokat(S, g, "pz_bez_n7", [U.P(s0 + wu0, y0, 0), U.P(s0 + wu1, y0, 0), U.P(s0 + wu1, y0, -d_), U.P(s0 + wu0, y0, -d_)], -UP)
    plaski_wielokat(S, g, "obrobka", [U.P(s0 + wu0 - .1, y1, .0), U.P(s0 + wu1 + .1, y1, .0), U.P(s0 + wu1 + .1, y1, -d_ - .1), U.P(s0 + wu0 - .1, y1, -d_ - .1)], UP)
    for k in range(2):
        S.box(g, "pz_bez_n7", U.P(s0 + wu0 + .3 + k * .3, y0 - .25 * (k + 1), -(d_ - .1) * (1 - k / 2)), U.S3, UP, U.T3, wu1 - wu0 - .6 - k * .6, .25, (d_ - .1) * (1 - k / 2) + .02)
    return k_nr


def piaskowa_n9(S, g, U, s0, s1, k_nr):
    """Nr 9 od ulicy (OSM w385866120, IMG_2724–2725): piaskowa, I p. 3 okna w czerwonobrązowych ramach, okap ok. 8 m,
    dach z dachówki z lukarną od wschodu; parter: drzwi i lokal w drewnianym portalu."""
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L); us = [L * (i + .5) / 3 for i in range(3)]
    dz = box(.5, .12, 1.6, 3.2); lok = box(3.4, .5, L - .6, 3.3)
    o1 = [box(u - .55, 5.2, u + .55, 7.1) for u in us]
    otw = [dz, lok] + o1
    F.sciana("pz_cokol", 0, .5, otw); F.sciana("pz_n9", .5, 8.2, otw)
    F.drzwi(dz, "pz_rama", gl=.22, szklo=box(.65, 1.4, 1.45, 3.0), k_nr=k_nr); k_nr += 1
    F.okno(lok, k_nr, gl=.2, mat_ramy="pz_rama", slupki=[(lok.bounds[0] + lok.bounds[2]) / 2], rygle=[2.7]); k_nr += 1
    F.relief("pz_deska", lok.buffer(.3, join_style=2).difference(lok).difference(box(0, -1, L, .5)), .1)
    F.gzyms("pw_bialy", 0, L, 4.4, [(.08, .05), (.12, .12)])
    for q in o1:
        u = (q.bounds[0] + q.bounds[2]) / 2
        F.okno(q, k_nr, gl=.2, mat_ramy="pz_rama", slupki=[u], rygle=[6.6]); k_nr += 1
        F.relief("pw_bialy", q.buffer(.12, join_style=2).difference(q).difference(box(u - 2, 0, u + 2, 5.2)), .04)
        F.S.box(g, "pw_bialy", F.P(u - .7, 5.08, 0), F.t, UP, F.n, 1.4, .12, .12, bez=("-z",))
    F.gzyms("pw_bialy", 0, L, 7.85, [(.1, .06), (.16, .16), (.2, .28)])
    return k_nr


def niedzwiedzia(S, polys, k_nr):
    U = rama_niedzwiedzia(polys); G = granice(U, polys); g = "zachod_niedzwiedzia"
    fn = {"S2": stefana2, "N3": pozytywka_n3, "N5": mietowa_n5, "N7": bezowa_n7, "N9": piaskowa_n9}
    for k in KLUCZE:
        s0, s1 = G[k]; k_nr = fn[k](S, g, U, s0, s1, k_nr)
    PR = {"S2": box(0, 0, GLEB["S2"], 13.4), "N3": prof_dwuspad(GLEB["N3"], 8.75, 14.6, .35), "N5": box(0, 0, GLEB["N5"], 12.4),
          "N7": box(0, 0, GLEB["N7"], 11.8), "N9": prof_dwuspad(GLEB["N9"], 8.2, 13.0, .35)}
    s0, s1 = G["S2"]; dach_plaski(S, g, U, s0, s1, GLEB["S2"], 13.4, mat="pz_zolty_s2")
    s0, s1 = G["N3"]; dach_pozytywki(S, g, U, s0, s1, GLEB["N3"])
    s0, s1 = G["N5"]; dach_plaski(S, g, U, s0, s1, GLEB["N5"], 12.4, mat="pz_mieta_n5")
    s0, s1 = G["N7"]; dach_plaski(S, g, U, s0, s1, GLEB["N7"], 11.8, mat="pz_bez_n7")
    for u in (4.9, 7.1, 9.7, 12.3):                                           # nadbudówki na dachu nr 7
        S.box(g, "pz_dach", U.P(s0 + u - .6, 11.75, .6), U.S3, UP, U.T3, 1.2, .75, .9)
    s0, s1 = G["N9"]; dach_dwuspad(S, g, U, s0, s1, GLEB["N9"], 8.2, 13.0, "pz_dachowka", .35, (False, False))
    k9 = (13.0 - 8.2) / (GLEB["N9"] / 2 + .35); yF = 8.2 + (.5 + .35) * k9 - .05
    F = Lico(S, g, U.P(s0 + .4, yF, .5), U.S3, -U.T3, 2.4)
    qs = [box(.2, .2, 1.1, 1.25), box(1.3, .2, 2.2, 1.25)]; F.sciana("pz_n9", 0, 1.5, qs)
    for q in qs: F.okno(q, k_nr, gl=.08, mat_ramy="pz_rama", rygle=[1.0]); k_nr += 1
    tB = (yF + 1.5 - 8.2) / k9 - .35
    for su in (0, 1): sciana_profil(S, g, U, "pz_dachowka", s0 + .4 + su * 2.4, 1 if su else -1, Polygon([(.5, yF), (.5, yF + 1.5), (tB, yF + 1.5)]))
    plaski_wielokat(S, g, "obrobka", [U.P(s0 + .28, yF + 1.5, .35), U.P(s0 + 2.92, yF + 1.5, .35), U.P(s0 + 2.92, yF + 1.58, tB + .3), U.P(s0 + .28, yF + 1.58, tB + .3)], UP)
    mat_boku = {"S2": "pz_zolty_s2", "N3": "pz_bialy_n3", "N5": "pz_mieta_n5", "N7": "pz_bez_n7", "N9": "pz_n9"}
    for ka, kb in zip(KLUCZE, KLUCZE[1:]):
        sb = G[ka][1]
        sciana_profil(S, g, U, mat_boku[ka], sb, 1, PR[ka].difference(PR[kb]))
        sciana_profil(S, g, U, mat_boku[kb], sb, -1, PR[kb].difference(PR[ka]))
    s1 = G["N9"][1]; sciana_profil(S, g, U, mat_boku["N9"], s1, 1, PR["N9"])
    for k in KLUCZE:
        s0, s1 = G[k]; H = {"S2": 13.4, "N3": 8.75, "N5": 12.4, "N7": 11.8, "N9": 8.2}[k]
        if k != "S2": k_nr = PW.tyl(S, g, U, s0, s1, GLEB[k], H, mat_boku[k], (1.2, 5.2, 8.4) if H > 10 else (1.2, 5.2), k_nr)
    s0, s1 = G["S2"]; k_nr = PW.tyl(S, g, U, s0, s1, GLEB["S2"], 13.4, "pz_zolty_s2", (1.2, 5.5, 8.7), k_nr)
    for k, s_ in (("N3", .6), ("N5", .5), ("N9", .5)):
        komin(S, g, U, G[k][0] + s_, 5.0, {"N3": 13.6, "N5": 12.3, "N9": 12.2}[k], 1.4)
    s7 = G["N7"][0]; wolne = [(s7 + 5.3, s7 + 7.9), (s7 + 3.6, s7 + 4.9), (s7 + 15.3, s7 + 16.5)]
    for s_ in np.arange(G["N3"][0] + 1.5, G["N9"][1] - .5, 3.6):
        if any(a <= s_ <= b for a, b in wolne): continue
        p = U.P(s_, .12, -1.95); S.rura(g, "latarnia_czarna", p, p + UP * .85, .055, seg=8)
        S.rura(g, "latarnia_czarna", p + UP * .85, p + UP * .93, .035, seg=6)
    bryly = {k: U.prostokat(G[k][0], G[k][1], -.1, GLEB[k]) for k in KLUCZE}
    return bryly, U, G, k_nr


# ================================================================ PARK
def karty(S, g, mat, c, szer, h, n=3, kat=0.0, y0=0.0):
    """n skrzyżowanych kart rośliny (obie strony), środek podstawy c."""
    c = np.asarray(c, float) + UP * y0
    for k in range(n):
        a = kat + k * math.pi / n; w = np.array([math.cos(a), 0., math.sin(a)]) * szer / 2
        q = [c - w, c + w, c + w + UP * h, c - w + UP * h]; nn = nrm(np.cross(w, UP)); uv = [(0, 0), (1, 0), (1, 1), (0, 1)]
        S.tri_list(g, mat, q, nn, nrm(w), uv, uv, [0, 1, 2, 0, 2, 3])
        S.tri_list(g, mat, q, -nn, -nrm(w), uv, uv, [0, 2, 1, 0, 3, 2])


# 8.12.2026, 22:50 właściciel: „te twoje drzewa to są do wywalenia… Daj tam jakieś inne drzewa, normalne, prawdziwe”;
# 23:01: „Chodziło o drzewa koło tego urzędu”. Drzewa i krzewy parku były rysowanymi kartami (śliwa-serce, świerk-trójkąt,
# cis-lizak). Karty wyleciały — w tych samych miejscach (IMG_2716, 2720–2734) stają modele 3D: drzewa z paczki właściciela
# (iglaki Conifers BOTD, brzozy R3DWorks — BraxR1DrzewaWlasciciela) i krzewy 3D z biblioteki. Generator zapisuje tylko
# punkty [x, z, typ, y0, wysokość m, szerokość względna] do rynek_punkty.json „drzewa”; stawia je BraxBydgoszcz.Drzewa.
# W paczce właściciela nie ma śliwy o czerwonych liściach — w jej miejscach stoją brzozy (prawdziwy model liściasty).
SADZONKI = []                                                                        # punkty roślin parku (zerowane w park())
ROSLINY_3D = {"sliwa": "wl_brzoza", "swierk": "wl_swierk", "cis": "wl_cis", "tuja": "wl_tuja", "rodo": "krzew_rodo", "jalowiec": "krzew_niski"}


def sadzonka(typ, x, z, h, szer=1.0, y0=.12):
    SADZONKI.append([round(float(x), 2), round(float(z), 2), typ, y0, round(float(h), 2), round(float(szer), 2)])


def drzewo(S, g, rodzaj, x, z, R_, skala=1.0):
    """Drzewa i krzewy parku: punkty modeli 3D (bez kart). rodzaj: sliwa, swierk, cis, tuja, rodo, jalowiec; rabata
    żurawek zostaje z kęp kwiatów."""
    c = np.array([x, .12, z]); kat = R_.uniform(0, math.pi)
    if rodzaj == "sliwa":
        # jedna brzoza w każdej kępie większa (duży model), reszta średnie — różne wysokości jak na zdjęciach
        if skala >= 1.0 and not any(p[2] == "wl_brzoza_duza" and math.hypot(p[0] - x, p[1] - z) < 14 for p in SADZONKI):
            sadzonka("wl_brzoza_duza", x, z, 10.5)
        else: sadzonka("wl_brzoza", x, z, 7.5 * skala)
    elif rodzaj == "swierk": sadzonka("wl_swierk", x, z, 9.5 * skala)
    elif rodzaj == "cis": sadzonka("wl_cis", x, z, 6.5 * skala, 1.6)                 # cis: niski i szeroki
    elif rodzaj == "tuja": sadzonka("wl_tuja", x, z, 5.5 * skala, .6)                # tuja: wąska kolumna
    elif rodzaj == "rodo":                                                           # kępa 5,5 m: trzy krzewy 2,2–2,8 m
        for k in range(3):
            a_ = kat + k * 2.1; r_ = 1.5 * skala
            sadzonka("krzew_rodo", x + math.cos(a_) * r_, z + math.sin(a_) * r_, R_.uniform(2.2, 2.8) * skala)
    elif rodzaj == "jalowiec":                                                       # płożący 3,6 × 1,3 m: trzy niskie krzewy
        for k in range(3):
            a_ = kat + k * 2.1; r_ = 1.0 * skala
            sadzonka("krzew_niski", x + math.cos(a_) * r_, z + math.sin(a_) * r_, R_.uniform(.9, 1.3) * skala)
    elif rodzaj == "zurawki":                                                       # rabata: kępy kwiatów (nie jedna płaska karta)
        for k in range(int(9 * skala) + 3):
            p_ = c + np.array([R_.uniform(-1.1, 1.1), 0, R_.uniform(-.6, .6)]) * skala
            karty(S, g, R_.choice(["pz_ros_zurawki", "pz_ros_pelargonie"]), p_, R_.uniform(.45, .7), R_.uniform(.32, .48), 2, R_.uniform(0, math.pi))


def murek(S, g, a, b, h=.45, gr=.5, lawka=False):
    """Granitowy murek wzdłuż odcinka a→b (plan), grubość w lewo od kierunku; opcjonalnie drewniane siedzisko z łukami."""
    a = np.array([a[0], .12, a[1]]); b = np.array([b[0], .12, b[1]]); L = float(np.linalg.norm(b - a))
    if L < .2: return
    t = (b - a) / L; n = nrm(np.cross(UP, t))
    S.box(g, "pz_granit", a, t, UP, n, L, h, gr)
    if lawka:
        m = (a + b) / 2; Lw = min(2.2, L - .3); o = m - t * Lw / 2 + UP * h + n * .04
        for k in range(4): S.box(g, "pz_deska", o + n * (.03 + k * .11), t, UP, n, Lw, .05, .09)
        for su in (0, 1):
            p = o + t * (.05 + su * (Lw - .1))
            S.rura(g, "latarnia_czarna", p + n * .05, p + n * .05 + UP * .55, .025, seg=5)
            S.rura(g, "latarnia_czarna", p + n * .4, p + n * .4 + UP * .55, .025, seg=5)
            S.rura(g, "latarnia_czarna", p + n * .05 + UP * .55, p + n * .4 + UP * .55, .025, seg=5)


def lawka_murek(S, g, c, t, n):
    """Ławka przy murku (IMG_2731, 2734): siedzisko z 5 listew 2,0 × 0,45 m na 0,45 m, czarne łukowe boki z rury
    (od przedniej nogi łukiem nad siedziskiem do muru). c — środek przy licu murku (plan), t wzdłuż, n w stronę murku."""
    c3 = np.array([c[0], .12, c[1]]); t3 = nrm(np.array([t[0], 0., t[1]])); n3 = nrm(np.array([n[0], 0., n[1]]))
    L, gl, h = 2.0, .45, .45
    o = c3 - t3 * L / 2 - n3 * gl
    for k in range(5): S.box(g, "pz_deska_lawka", o + n3 * (.015 + k * .088) + UP * (h - .045), t3, UP, n3, L, .045, .072)
    for u in (.08, L - .08):
        prev = None
        for a_ in np.linspace(0, math.pi, 11):
            p = o + t3 * u + n3 * (gl / 2 - (gl / 2 + .02) * math.cos(a_)) + UP * (.72 * math.sin(a_))
            if prev is not None: S.rura(g, "latarnia_czarna", prev, p, .022, seg=5)
            prev = p
        S.rura(g, "latarnia_czarna", o + t3 * u + n3 * .05 + UP * (h - .05), o + t3 * u + n3 * (gl - .03) + UP * (h - .05), .02, seg=4)


def zywoplot(S, g, a, b, h=.6, gr=.7, y0=.12):
    a = np.array([a[0], y0, a[1]]); b = np.array([b[0], y0, b[1]]); L = float(np.linalg.norm(b - a))
    if L < .2: return
    t = (b - a) / L; n = nrm(np.cross(UP, t)); S.box(g, "zywoplot", a, t, UP, n, L, h, gr)


def donica_luk(S, g, c, kier, R_):
    """Drewniana donica 0,9 × 0,5 × 0,55 m (dłuższa wzdłuż alejki) z dwoma czarnymi łukami w poprzek alejki — na obu
    końcach donicy, nad roślinami (IMG_2795, 2731–2733)."""
    c = np.array([c[0], .12, c[1]]); t = np.array([kier[0], 0., kier[1]]); t = nrm(t); n = nrm(np.cross(UP, t))
    Lt, Ln, h = .9, .5, .55
    o = c - t * Lt / 2 - n * Ln / 2; S.box(g, "pz_deska", o, t, UP, n, Lt, h, Ln)
    plaski_wielokat(S, g, "zwir", [o + UP * (h - .04) + t * .04 + n * .04, o + UP * (h - .04) + t * (Lt - .04) + n * .04,
                                   o + UP * (h - .04) + t * (Lt - .04) + n * (Ln - .04), o + UP * (h - .04) + t * .04 + n * (Ln - .04)], UP)
    for su in (.06, Lt - .06):
        prev = None
        for a_ in np.linspace(0, math.pi, 11):
            p = o + t * su + n * (Ln / 2 + (Ln / 2 + .03) * math.cos(a_)) + UP * (h - .25 + .55 * math.sin(a_))
            if prev is not None: S.rura(g, "latarnia_czarna", prev, p, .02, seg=5)
            prev = p
    karty(S, g, "pw_kwiaty", c + UP * (h - .06), .75, .32, 2, R_.uniform(0, 3))


def park(S, tereny, obszary, alejka, R_, lawki_osm=()):
    """Park przed urzędem: zwraca (nawierzchnie [(mat, Polygon)], strefa parku do wykluczeń)."""
    g = "zachod_park"; naw = []
    del SADZONKI[:]
    G = [tereny[k] for k in ("ogrod_pn", "ogrod_pd") if k in tereny]
    if not G: return naw, None, []
    wsch = obszary.get("wsch"); pd = obszary.get("pd"); pn = obszary.get("pn")
    # alejka z płyt do wejścia (3,2 m) z krawężnikami
    if alejka is not None:
        SZ = 2.5                                                                       # połowa szerokości alejki (5 m, IMG_2795)
        A_ = alejka.buffer(SZ, cap_style=2); naw.append(("pz_plyty", A_))
        a0 = np.array(alejka.coords[0]); a1 = np.array(alejka.coords[-1]); dl = float(np.linalg.norm(a1 - a0)); t = (a1 - a0) / dl; n = np.array([-t[1], t[0]])
        for su in (-1, 1):
            p0 = a0 + n * su * SZ; p1 = a1 + n * su * SZ
            S.box(g, "pz_granit", np.array([p0[0], .12, p0[1]]) + (np.array([n[0], 0, n[1]]) * su * .0), np.array([t[0], 0, t[1]]), UP, np.array([n[0], 0, n[1]]) * su, dl, .22, .2)
        # donice z łukami wzdłuż krawędzi (IMG_2795): po lewej (patrząc od placu) 4 ciasno na początku, po prawej 3 co ok. 3 m
        lewo = 1                                                                       # n = (−t_z, t_x): lewa strona idącego wzdłuż t (od placu)
        for d_ in (1.3, 2.3, 3.3, 4.3): p = a0 + t * d_ + n * lewo * (SZ - .35); donica_luk(S, g, p, t, R_)
        for d_ in (2.0, 5.2, 8.4): p = a0 + t * d_ - n * lewo * (SZ - .35); donica_luk(S, g, p, t, R_)
        p = a0 + t * 3.6; m_ = [p - t * .75 - n * .6, p + t * .75 - n * .6, p + t * .75 + n * .6, p - t * .75 + n * .6]
        plaski_wielokat(S, g, "pz_plyta_czerw", [np.array([q[0], .135, q[1]]) for q in m_], UP)
        # rabaty płożących jałowców (niebieskozielone) wzdłuż alejki bliżej urzędu i krzewy na lewym trawniku (IMG_2730, 2731)
        for d_, sk in ((11.0, 1.3), (13.6, 1.1), (16.2, 1.35), (18.8, 1.2), (21.2, 1.0)):
            q_ = a0 + t * d_ - n * lewo * (SZ + 2.2 + R_.uniform(0, 1.2)); drzewo(S, g, "jalowiec", q_[0], q_[1], R_, sk)
        for d_ in (12.5, 17.5, 21.5):                                                      # niska rabata z kwiatami (IMG_2731)
            q_ = a0 + t * d_ + n * lewo * (SZ + 3.2); drzewo(S, g, "zurawki", q_[0], q_[1], R_, 1.2)
    # murki z ławkami od placu i od Farnej, żywopłot za murkiem; płotek od Niedźwiedziej z bluszczem
    lawki = []; murki = []
    for P in G:
        pts = list(P.exterior.coords)
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            L = math.hypot(x1 - x0, z1 - z0)
            if L < 1.0: continue
            m = LineString([(x0, z0), (x1, z1)])
            mid = m.interpolate(.5, normalized=True)
            if alejka is not None and alejka.buffer(2.6).contains(mid): continue
            t = np.array([x1 - x0, z1 - z0]) / L; n = np.array([-t[1], t[0]])
            if not P.contains(Point(mid.x + n[0] * .5, mid.y + n[1] * .5)): n = -n           # n do środka trawnika
            a = (x0, z0); b = (x1, z1)
            if alejka is not None:
                q = m.difference(alejka.buffer(2.6))
                segs = [q] if q.geom_type == "LineString" else list(getattr(q, "geoms", []))
            else: segs = [m]
            for sg in segs:
                if sg.length < .8: continue
                (sx0, sz0), (sx1, sz1) = sg.coords[0], sg.coords[-1]
                przy_wsch = wsch is not None and wsch.distance(Point(mid.x, mid.y)) < 2.5
                przy_pn = pn is not None and pn.distance(Point(mid.x, mid.y)) < 2.5
                przy_pd = pd is not None and pd.distance(Point(mid.x, mid.y)) < 3.0
                if przy_wsch or przy_pn:
                    td = np.array([-n[1], n[0]])                                          # murek(a, b): grubość w stronę (tz, -tx) = n
                    pa0, pb0 = np.array([sx0, sz0]), np.array([sx1, sz1])
                    if np.dot(pb0 - pa0, td) < 0: pa0, pb0 = pb0, pa0
                    Ls = float(np.linalg.norm(pb0 - pa0)); nk = int(Ls // 3.2) + 1
                    for k in range(nk):
                        f0, f1 = k / nk, (k + 1) / nk
                        pa = pa0 + (pb0 - pa0) * f0; pb = pa0 + (pb0 - pa0) * f1
                        murek(S, g, pa, pb, h=.6 if przy_wsch else .5)
                    murki.append((pa0, pb0, n))
                    zywoplot(S, g, pa0 + n * .55, pb0 + n * .55, h=.65, gr=.75)
                elif przy_pd:
                    a3 = np.array([sx0, .12, sz0]); b3 = np.array([sx1, .12, sz1]); Lp = float(np.linalg.norm(b3 - a3)); tt = (b3 - a3) / Lp; nn = nrm(np.cross(UP, tt))
                    S.quad(g, "plot_prety_czarne", a3, b3, b3 + UP * .75, a3 + UP * .75, uv_o=a3, kier=nn)
                    S.quad(g, "plot_prety_czarne", b3, a3, a3 + UP * .75, b3 + UP * .75, uv_o=b3, kier=-nn)
                    for k in np.arange(0, Lp, 2.2): S.rura(g, "latarnia_czarna", a3 + tt * k, a3 + tt * k + UP * .85, .035, seg=6)
                    S.rura(g, "latarnia_czarna", a3 + UP * .72, b3 + UP * .72, .02, seg=4)
    # ławki z OSM (amenity=bench) przy murkach: przed licem murku od strony placu, siedzący tyłem do parku
    for (x, z) in lawki_osm:
        P_ = np.array([x, z]); best = None
        for (pa, pb, n) in murki:
            L_ = float(np.linalg.norm(pb - pa)); t_ = (pb - pa) / L_; f = float(np.clip(np.dot(P_ - pa, t_), 1.1, L_ - 1.1))
            q = pa + t_ * f; dd = float(np.linalg.norm(P_ - q))
            if dd < 4.0 and (best is None or dd < best[0]): best = (dd, q, t_, n)
        if best is None: continue
        _, q, t_, n = best
        lawka_murek(S, g, q - n * .02, t_, n); lawki.append((float(q[0]), float(q[1])))
    # bluszcz pod drzewami przy Niedźwiedziej (pas 5 m przy płocie)
    if pd is not None and len(G) > 1:
        bl = G[1].intersection(pd.buffer(6.0)).difference(pd.buffer(.3))
        for part in _czesci(bl):
            if part.area > 2: naw.append(("pz_bluszcz_grunt", part))
    # klomb przed wejściem
    kl = tereny.get("klomb")
    if kl is not None:
        c = kl.centroid; pts = list(kl.exterior.coords)
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]): zywoplot(S, g, (x0, z0), (x1, z1), h=.45, gr=.35)
        for k in range(3): drzewo(S, g, "zurawki", c.x + R_.uniform(-.8, .8), c.y + R_.uniform(-.8, .8), R_, .7)
    # drzewa i krzewy (IMG_2716, 2720–2734)
    sadz = [("sliwa", -226.5, -230.8, 1.0), ("sliwa", -224.2, -233.6, .9), ("sliwa", -228.4, -234.2, .85), ("swierk", -233.5, -223.0, .9),
            ("sliwa", -230.2, -219.0, .9), ("jalowiec", -236.0, -228.0, 1.2), ("jalowiec", -237.5, -233.5, 1.0), ("zurawki", -222.0, -237.0, 1.0),
            ("tuja", -239.6, -221.5, 1.0), ("tuja", -240.2, -223.8, 1.0), ("tuja", -240.8, -226.1, 1.0),
            ("sliwa", -231.0, -255.5, 1.0), ("sliwa", -233.6, -258.6, .9), ("sliwa", -229.0, -259.0, .85), ("swierk", -225.8, -262.5, 1.0),
            ("swierk", -236.5, -250.8, .95), ("jalowiec", -243.0, -253.0, 1.3), ("jalowiec", -244.5, -262.0, 1.2), ("zurawki", -226.0, -256.0, 1.0),
            ("cis", -248.4, -275.2, 1.0), ("tuja", -244.8, -275.6, .9), ("rodo", -236.5, -276.0, 1.0), ("rodo", -230.0, -276.8, .8),
            ("zurawki", -222.5, -266.0, 1.0)]
    for (r, x, z, sk) in sadz:
        if any(P.buffer(.5).contains(Point(x, z)) for P in G):
            drzewo(S, g, r, x, z, R_, sk)
    # filar bramy wjazdu na dziedziniec (IMG_2723, 2725): granitowy cokół, trzon 0,72 m z białych boni (5 warstw na
    # przemian krótszych i dłuższych, fugi wgłębione), kapitel z granitu: listwa, gzyms z wysięgiem, płaska czapa
    for (x, z) in ((-255.9, -275.6),):
        ex, ez = np.array([1., 0, 0]), np.array([0, 0, 1.])
        c0 = np.array([x, .12, z])
        kostka = lambda s_, y0, h, mat: S.box(g, mat, c0 + UP * y0 - (ex + ez) * s_ / 2, ex, UP, ez, s_, h, s_)
        kostka(.86, 0, .32, "pz_granit")
        kostka(.66, .32, 1.86, "pz_krem_fuga")
        for k in range(5):
            y0 = .34 + k * .372; s_ = .74 if k % 2 == 0 else .72
            kostka(s_, y0, .34, "pz_krem")
        kostka(.78, 2.18, .08, "pz_granit"); kostka(.92, 2.26, .14, "pz_granit"); kostka(1.0, 2.4, .1, "pz_granit")
        kostka(.9, 2.5, .06, "pz_granit")
    strefa = unary_union(G + ([obszary["wsch"]] if "wsch" in obszary else []) + ([obszary["pn"]] if "pn" in obszary else []) +
                         ([obszary["pomnik"]] if "pomnik" in obszary else [])).buffer(1.0)
    return naw, strefa, lawki


def zywoploty_przy_podjezdzie(S, G, podjazdy):
    """Niski żywopłot bukszpanowy wzdłuż trawników od strony podjazdu urzędu (IMG_2730–2731) i kępy jałowców."""
    g = "zachod_park"; pod = unary_union([q.buffer(3.0) for q in podjazdy]) if podjazdy else None
    if pod is None: return
    for P in G:
        pts = list(P.exterior.coords)
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            L = math.hypot(x1 - x0, z1 - z0)
            if L < 1.5: continue
            mid = Point((x0 + x1) / 2, (z0 + z1) / 2)
            if pod.distance(mid) > 1.5: continue
            t = np.array([x1 - x0, z1 - z0]) / L; n = np.array([-t[1], t[0]])
            if not P.contains(Point(mid.x + n[0] * .5, mid.y + n[1] * .5)): n = -n
            td = np.array([-n[1], n[0]]); a, b = np.array([x0, z0]), np.array([x1, z1])
            if np.dot(b - a, td) < 0: a, b = b, a
            zywoplot(S, g, a + n * .3, b + n * .3, h=.75, gr=.8)


def zbuduj(S, polys, tereny=None, obszary=None, alejka=None, R_=None, podjazdy=None, lawki_osm=()):
    """Strona zachodnia: zwraca (bryły w planie {klucz: Polygon}, park {nawierzchnie, strefa, lawki})."""
    import random
    R_ = R_ or random.Random(23); k_nr = 0
    bryly = {}
    b_u, U_u, k_nr = urzad(S, polys, k_nr); bryly.update(b_u)
    for k, (h, rz, kom) in (("r_aneks", (8.4, ((1.6, 3.6), (5.0, 7.0)), False)), ("r_skrzydlo", (13.2, ((1.9, 4.2), (5.9, 8.3), (10.1, 12.3)), True))):
        if OSM[k] in polys:
            P = polys[OSM[k]].difference(unary_union(list(b_u.values())).buffer(.05))
            for part in _czesci(P):
                if part.area < 15: continue
                k_nr = blok_obrys(S, "zachod_urzad", part, h, rz, "pz_skrzydlo", k_nr, kom=kom, sasiedzi=unary_union(list(b_u.values()))); bryly[k + "_%d" % len(bryly)] = part
    b_n, U_n, G_n, k_nr = niedzwiedzia(S, polys, k_nr); bryly.update(b_n)
    flagi(S, "zachod_park", [(-249.0, -261.5), (-249.6, -264.0), (-250.2, -266.5)])
    naw, strefa, lawki = park(S, tereny or {}, obszary or {}, alejka, R_, lawki_osm)
    if podjazdy:
        zywoploty_przy_podjezdzie(S, [tereny[k] for k in ("ogrod_pn", "ogrod_pd") if k in (tereny or {})], podjazdy)
        naw.append(("pz_kostka", unary_union([q.buffer(2.8, cap_style=1) for q in podjazdy])))
    return bryly, {"nawierzchnie": naw, "strefa": strefa, "lawki": lawki, "U_urzad": U_u, "U_niedzw": U_n, "G": G_n}
