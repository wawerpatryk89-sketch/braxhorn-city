"""MIASTO R1 — Stary Rynek w Bydgoszczy, pierzeja wschodnia (nr 15–27): siedem kamienic 1:1 wg zdjęć właściciela.

1.12.2026, 16:53 właściciel (10 zdjęć Street View z 06.2025, IMG_2631–2640): „to jest te całe budynki, gdzie jest balkon.
Od tego zacznij poprawki”; 17:05 „dopiero po akceptacji tego przejdziemy dalej”; 17:19 nazwy firm zmienione.
Od północy (ul. Kręta) na południe — patrząc z placu od lewej do prawej:
  B1 żółta, 6 osi parami, narożna z dachem kopertowym od Krętej i wystawką z oknem łukowym nad środkiem (szyld BURGERBUS),
  B2 niebieska, 2 osie, B3 beżowa, 3 osie (ALTOR BANK, drzwi w kamiennym obramieniu), B4 niebieska, 2 osie (ZAFIR KEBAB)
     — B1–B4 to jeden ciąg: parter boniowany pasami, gzyms kordonowy, okna I piętra z opaską, płyciną i naczółkiem,
     II piętra z opaską, gzyms koronujący, wspólny stromy dach z czerwonej dachówki, ciemne lukarny dwuspadowe,
     pasy z blachy na murach ogniowych;
  B5 wysoka kamienica z balkonem (OSM w134510002): parter z łukiem odcinkowym witryny, I piętro z trzema dużymi oknami
     między pilastrami i boniowanymi narożami, II i III w ochrze — naczółki łukowe, fryz z kroksztynami, płaski dach;
     balkon z DJ-em (balkon_dj.py) na II piętrze;
  B6 wąska: granatowy lokal w parterze, trzy okna w ochrowych opaskach, attyka z lunetą, trójkątny fronton, za nim
     wysoki szczyt własnego dachu (kalenica prostopadle do placu);
  B7 szeroka kremowa (CHUPINOS): 5 osi, pilastry 2 + 1 + 2, płyciny między piętrami, dach mansardowy (dół czerwony
     z trzema lukarnami, góra brązowa), od południa kopertowy.
Wymiary: szerokości z obrysów OSM (B5 6,9 m, B6 5,8 m, B7 13,7 m; B1–B4 = 40,5 m dzielone wg zdjęć 20,8 : 6,5 : 7,7 : 7,1),
wysokości ze zdjęć (skala z szerokości OSM): okap B1–B4 12,25 m, kalenica 18,9 m; B5 17,55 m; B6 fronton 13,2 m,
szczyt 17,3 m; B7 okap 11,85 m, kalenica 18,6 m. Tylne części działek (oficyny w podwórzu) zostają generatorowi.
Układ: s wzdłuż frontu od narożnika z Krętą na południe, t w głąb kwartału (na wschód), y w górę; metry od kotwicy.
"""
import math
import random

import numpy as np
import shapely
from shapely.geometry import Point, Polygon, box
from shapely.geometry.polygon import orient
from shapely.ops import unary_union

from kit import UP, nrm
from zabytki import szyba, rama
import szyldy3d as SZ

OSM = {"nr15": "w134510005", "nr17": "w891521271", "nr21": "w134510006", "m27": "w134510002", "b6": "w891521272", "nr27": "w134509997"}
WSZYSTKIE = tuple(OSM.values())
PODZIAL_B1_B4 = (20.5, 6.27, 7.25, 6.55)       # średnia z IMG_2633 i IMG_2634 (px), skalowana do 40,5 m z OSM
GLEB = {"B1": 12.0, "B2": 12.0, "B3": 12.0, "B4": 12.0, "B5": 12.5, "B6": 13.0, "B7": 13.0}
SPADEK_RZAD = (17.5 - 11.85) / 6.4              # dach B1–B4: okap 11,85 m (0,4 m przed licem), kalenica 17,5 m (IMG_2634, kamera dopasowana) — 41,4°
OKAP_RZAD, WYS_OKAPU = .4, 11.85               # wysięg okapu, wysokość krawędzi okapu
H_B5 = 17.4
B6_OKAP, B6_SZCZYT, B6_SZCZYT_T = 11.7, 18.0, 1.5
B7_OKAP, B7_WYS, B7_LAMANIE, B7_LAM_T, B7_KAL = 12.4, .3, 15.7, 1.5, 20.0
NAZWY = {"B1": "BURGERBUS", "B3": "ALTOR BANK", "B4": "ZAFIR KEBAB", "B6": "KAWA & BAR", "B7": "CHUPINOS"}


def _czesci(q):
    if q is None or q.is_empty: return []
    if q.geom_type == "Polygon": return [q]
    return [p for p in getattr(q, "geoms", []) if p.geom_type == "Polygon" and not p.is_empty]


class Uklad:
    """Front pierzei: A (narożnik nr 15 od Krętej) → B (narożnik nr 27 od południa), oba z obrysów OSM."""

    def __init__(self, polys):
        P15, P27 = polys[OSM["nr15"]], polys[OSM["nr27"]]
        a = min(P15.exterior.coords, key=lambda p: math.hypot(p[0] + 118.66, p[1] + 247.01))
        b = min(P27.exterior.coords, key=lambda p: math.hypot(p[0] + 135.47, p[1] + 311.70))
        self.A = np.array(a, float); es = np.array(b, float) - self.A
        self.L = float(np.linalg.norm(es)); self.es = es / self.L
        et = np.array([-self.es[1], self.es[0]])
        if np.dot(np.array(P15.centroid.coords[0]) - self.A, et) < 0: et = -et
        self.et = et
        self.S3 = np.array([self.es[0], 0., self.es[1]]); self.T3 = np.array([self.et[0], 0., self.et[1]])

    def st(self, p):
        d = np.asarray(p, float) - self.A
        return float(d @ self.es), float(d @ self.et)

    def P(self, s, y, t):
        x = self.A + self.es * s + self.et * t
        return np.array([x[0], y, x[1]])

    def plan(self, s, t):
        x = self.A + self.es * s + self.et * t
        return (float(x[0]), float(x[1]))

    def prostokat(self, s0, s1, t0, t1):
        return Polygon([self.plan(s0, t0), self.plan(s1, t0), self.plan(s1, t1), self.plan(s0, t1)])


def granice(U, polys):
    """Granice kamienic na froncie (s): B5–B7 z obrysów OSM, B1–B4 podział zdjęciowy."""
    def s_min(osm):
        pts = [U.st(p) for p in polys[osm].exterior.coords]
        return min(s for s, t in pts if abs(t) < 1.0)
    s5, s6, s7 = s_min(OSM["m27"]), s_min(OSM["b6"]), s_min(OSM["nr27"])
    w = np.array(PODZIAL_B1_B4) / sum(PODZIAL_B1_B4) * s5
    b = [0.0] + list(np.cumsum(w))
    return {"B1": (0.0, b[1]), "B2": (b[1], b[2]), "B3": (b[2], b[3]), "B4": (b[3], s5), "B5": (s5, s6), "B6": (s6, s7), "B7": (s7, U.L)}


# ---------------------------------------------------------------- narzędzia ściany frontowej (u w prawo, v w górę, d w głąb)
class Lico:
    def __init__(self, S, g, o, t, n, L):
        self.S, self.g, self.o, self.t, self.n, self.L = S, g, np.asarray(o, float), nrm(t), nrm(n), L

    def P(self, u, v, w=0.0):                  # w > 0: przed licem (na zewnątrz)
        return self.o + self.t * u + UP * v + self.n * w

    def tri(self, mat, poly, w=0.0, kier=1.0, uv1=None):
        n = self.n * kier
        for part in _czesci(poly):
            for tr in shapely.constrained_delaunay_triangles(part).geoms:
                c = list(tr.exterior.coords)[:3]
                p = [self.P(u, v, w) for u, v in c]
                if np.dot(np.cross(p[1] - p[0], p[2] - p[0]), n) < 0: p[1], p[2] = p[2], p[1]; c[1], c[2] = c[2], c[1]
                u1 = None if uv1 is None else [uv1(u, v) for u, v in c]
                self.S.tri_list(self.g, mat, p, n, self.t * kier, [(u, v) for u, v in c], u1, [0, 1, 2])

    def sciana(self, mat, v0, v1, otwory=(), u0=0.0, u1=None):
        W = box(u0, v0, self.L if u1 is None else u1, v1)
        for q in otwory: W = W.difference(q)
        self.tri(mat, W, uv1=lambda u, v: (u / max(self.L, 1e-3), v / max(v1, 1e-3)))

    def ksztalt(self, mat, poly, v0=0.0):
        self.tri(mat, poly)

    def osciez(self, mat, q, gl):
        r = list(orient(q, 1.0).exterior.coords)
        cu, cv = q.centroid.coords[0]
        for (u0, v0), (u1, v1) in zip(r, r[1:]):
            if math.hypot(u1 - u0, v1 - v0) < 1e-4: continue
            a, b = self.P(u0, v0), self.P(u1, v1)
            e = nrm(b - a); kk = nrm(np.cross(e, self.n))
            m = (a + b) / 2
            if np.dot(kk, self.P(cu, cv) - m) < 0: kk = -kk
            self.S.quad(self.g, mat, a, b, self.P(u1, v1, -gl), self.P(u0, v0, -gl), kier=kk)

    def relief(self, mat, poly, d, w0=0.0, boki=True):
        """Kształt wysunięty z lica o d (opaski, płyciny, pilastry, boniowanie)."""
        for part in _czesci(poly):
            self.tri(mat, part, w0 + d)
            if not boki: continue
            for ring in [part.exterior] + list(part.interiors):
                pts = list(ring.coords)
                for (u0, v0), (u1, v1) in zip(pts, pts[1:]):
                    if math.hypot(u1 - u0, v1 - v0) < 1e-4: continue
                    a, b = self.P(u0, v0, w0), self.P(u1, v1, w0)
                    e = nrm(b - a); kk = nrm(np.cross(e, self.n))
                    du, dv = float(np.dot(kk, self.t)), float(kk[1])
                    if part.buffer(1e-6).contains(Point((u0 + u1) / 2 + du * .005, (v0 + v1) / 2 + dv * .005)): kk = -kk
                    self.S.quad(self.g, mat, a, b, self.P(u1, v1, w0 + d), self.P(u0, v0, w0 + d), kier=kk)

    def gzyms(self, mat, u0, u1, v, profil, w0=0.0, boki=True):
        """Gzyms: skrzynki od dołu (wysokość, wysięg); zwraca wierzch."""
        y = v
        for h, d in profil:
            self.S.box(self.g, mat, self.P(u0 - (d if boki else 0) * 0, y, w0), self.t, UP, self.n, u1 - u0, h, d, bez=("-z",))
            y += h
        return y

    def okno(self, q, k_nr, gl=.18, mat_osc="opaska", mat_ramy="pcv", slupki=None, rygle=None, szprosy=(), w_ramy=.07):
        self.osciez(mat_osc, q, gl)
        szyba(self.S, self.g, self.o, self.t, self.n, q, gl + .03, k_nr)
        u0, v0, u1, v1 = q.bounds
        rama(self.S, self.g, self.o, self.t, self.n, q, gl, w=w_ramy, mat=mat_ramy,
             slupki=[(u0 + u1) / 2] if slupki is None else slupki, rygle=[v1 - (v1 - v0) * .28] if rygle is None else rygle)
        if szprosy:
            rama(self.S, self.g, self.o, self.t, self.n, q, gl - .005, w=.03, mat=mat_ramy, rygle=szprosy)

    def drzwi(self, q, mat, gl=.25, mat_osc="opaska", szklo=None, k_nr=0):
        """Drzwi: płaszczyzna skrzydeł w głębi gl; szklo — otwór przeszklony w skrzydle (u, v)."""
        self.osciez(mat_osc, q, gl)
        u0, v0, u1, v1 = q.bounds
        o2 = self.o - self.n * gl
        L2 = Lico(self.S, self.g, o2, self.t, self.n, self.L)
        if szklo is not None:
            L2.tri(mat, q.difference(szklo))
            szyba(self.S, self.g, self.o, self.t, self.n, szklo, gl + .03, k_nr)
        else:
            L2.tri(mat, q)
        L2.relief(mat, box((u0 + u1) / 2 - .02, v0, (u0 + u1) / 2 + .02, v1), .02)

    def napis(self, mat, u0, u1, v0, v1, w=.03):
        """Szyld/litery: prostokąt z naklejką (UV1 0..1, u w prawo dla patrzącego)."""
        a, b, c, d = self.P(u0, v0, w), self.P(u1, v0, w), self.P(u1, v1, w), self.P(u0, v1, w)
        self.S.quad(self.g, mat, a, b, c, d, uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], kier=self.n)


def polac(S, g, mat, pts):
    """Wielokąt dachu (punkty 3D w kolejności), UV w metrach: u wzdłuż okapu (poziomo), v w górę połaci."""
    pts = [np.asarray(p, float) for p in pts]
    n = nrm(np.cross(pts[1] - pts[0], pts[2] - pts[0]))
    if n[1] < 0: pts = pts[::-1]; n = -n
    t = np.cross(n, UP)
    t = nrm(t) if np.linalg.norm(t) > 1e-6 else np.array([1., 0., 0.])
    bt = nrm(np.cross(t, n))
    if bt[1] < 0: t = -t; bt = -bt
    idx = []
    for k in range(1, len(pts) - 1): idx += [0, k, k + 1]
    S.tri_list(g, mat, pts, n, t, [(float(p @ t), float(p @ bt)) for p in pts], None, idx)


def plaski_wielokat(S, g, mat, pts, kier):
    """Płaski wielokąt wypukły (ściana szczytu, podsufitka) zwrócony w stronę kier."""
    pts = [np.asarray(p, float) for p in pts]
    n = nrm(np.cross(pts[1] - pts[0], pts[2] - pts[0]))
    if np.dot(n, kier) < 0: pts = pts[::-1]; n = -n
    t = np.cross(UP, n); t = nrm(t) if np.linalg.norm(t) > 1e-6 else np.array([1., 0., 0.])
    idx = []
    for k in range(1, len(pts) - 1): idx += [0, k, k + 1]
    S.tri_list(g, mat, pts, n, t, [(float(p @ t), float(p[1])) for p in pts], None, idx)


def sciana_profil(S, g, U, mat, s, kier, prof, okna=()):
    """Ściana boczna w płaszczyźnie s = const: wielokąt prof w (t, y) (shapely), zwrócona w stronę kier·S; okna (t0,t1,y0,y1)."""
    n = U.S3 * kier
    W = prof
    for (t0, t1, y0, y1) in okna: W = W.difference(box(t0, y0, t1, y1))
    for part in _czesci(W):
        for tr in shapely.constrained_delaunay_triangles(part).geoms:
            c = list(tr.exterior.coords)[:3]
            p = [U.P(s, y, t) for t, y in c]
            if np.dot(np.cross(p[1] - p[0], p[2] - p[0]), n) < 0: p[1], p[2] = p[2], p[1]; c[1], c[2] = c[2], c[1]
            S.tri_list(g, mat, p, n, U.T3 * kier, [(t * kier, y) for t, y in c], None, [0, 1, 2])


# ---------------------------------------------------------------- B1–B4: wspólny ciąg
RZAD = {
    "B1": dict(kol="pw_zolty", opaska="pw_opaska_ziel", plycina="pw_plycina_ziel", boniowanie="pw_zolty"),
    "B2": dict(kol="pw_niebieski", opaska="pw_opaska_nieb", plycina="pw_plycina_nieb", boniowanie="pw_niebieski"),
    "B3": dict(kol="pw_bez", opaska="pw_opaska_nieb", plycina="pw_plycina_nieb", boniowanie="pw_bez"),
    "B4": dict(kol="pw_niebieski", opaska="pw_opaska_nieb", plycina="pw_plycina_nieb", boniowanie="pw_niebieski"),
}
V_COKOL, V_KORD, V_KORD_TOP = .6, 4.0, 4.3      # IMG_2634: gzyms kordonowy 4,0–4,3 m; okna I p. 5,2–7,1; II p. 8,6–10,35
OKNO1 = (5.2, 7.1); OKNO2 = (8.6, 10.35); W_OKNA = 1.22; V_GZYMS = 11.05


def osie_rzad(k, L):
    if k == "B1":
        c = L / 2; return [c - 7.85, c - 5.2, c - 1.4, c + 1.4, c + 5.2, c + 7.85]
    if k == "B3":
        c = L / 2; return [c - 2.3, c, c + 2.3]
    c = L / 2; return [c - 1.2, c + 1.2] if k == "B2" else [c - 1.3, c + 1.3]


def parter_rzad(k, L, osie):
    """Otwory parteru (u0, u1, v0, v1, rodzaj) wg IMG_2637–2638."""
    o = []
    if k == "B1":                     # okna lokalu przy osiach 1, 2, 5, 6 i drzwi pośrodku (szyld nad nimi)
        for i in (0, 1, 4, 5): o.append((osie[i] - .72, osie[i] + .72, .85, 3.3, "witryna"))
        o.append((L / 2 - .7, L / 2 + .7, .12, 3.3, "drzwi_lokal"))
    elif k == "B2":
        o.append((osie[0] - .6, osie[0] + .6, .8, 3.25, "okno"))
        o.append((osie[1] - .55, osie[1] + .55, .12, 3.2, "drzwi_szklo"))
    elif k == "B3":
        o.append((osie[0] - .55, osie[0] + .55, .8, 3.2, "okno"))
        o.append((osie[1] - .6, osie[1] + .6, .12, 2.75, "drzwi_bank"))
        o.append((osie[2] - .55, osie[2] + .55, .8, 3.2, "okno"))
    elif k == "B4":
        o.append((.9, L - .9, .42, 2.95, "witryna_braz"))
    return o


def front_rzad(S, g, U, k, s0, s1, k_nr):
    L = s1 - s0; c = RZAD[k]; osie = osie_rzad(k, L); ur = -.47 if k == "B1" else 0.0       # B1: gzymsy na narożniku
    F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L)
    y_top = WYS_OKAPU + OKAP_RZAD * SPADEK_RZAD                      # połać nad licem
    otw = []
    parter = parter_rzad(k, L, osie)
    for (u0, u1, v0, v1, r) in parter: otw.append(box(u0, v0, u1, v1))
    for u in osie:
        otw.append(box(u - W_OKNA / 2, OKNO1[0], u + W_OKNA / 2, OKNO1[1]))
        otw.append(box(u - W_OKNA / 2, OKNO2[0], u + W_OKNA / 2, OKNO2[1]))
    F.sciana("cokol4", 0.0, V_COKOL, otw)
    F.sciana(c["kol"], V_COKOL, y_top, otw)
    # boniowanie pasowe parteru: pasy 0,40 m, fuga 3,5 cm, wysunięte 3 cm, przerwane przy otworach
    v = V_COKOL
    while v + .3 < V_KORD:
        v1 = min(v + .365, V_KORD - .02)
        pas = box(0, v, L, v1)
        for (u0, u1, a, b, r) in parter: pas = pas.difference(box(u0 - .02, a, u1 + .02, b))
        F.relief(c["boniowanie"], pas, .03)
        v += .4
    F.gzyms("pw_gzyms", ur, L, V_KORD, [(.1, .06), (.14, .14), (.06, .19)])
    # okna pięter
    for u in osie:
        u0, u1 = u - W_OKNA / 2, u + W_OKNA / 2
        for (v0, v1), pietro in ((OKNO1, 1), (OKNO2, 2)):
            q = box(u0, v0, u1, v1)
            F.okno(q, k_nr, slupki=[u], rygle=[v1 - (v1 - v0) * .3], szprosy=[v0 + (v1 - v0) * .7 / 3, v0 + (v1 - v0) * 1.4 / 3] if pietro == 1 else [v0 + (v1 - v0) * .35])
            k_nr += 1
            F.relief(c["opaska"], box(u0 - .14, v0, u1 + .14, v1 + .14).difference(q), .035)
            F.S.box(g, c["opaska"], F.P(u0 - .2, v0 - .12, 0), F.t, UP, F.n, W_OKNA + .4, .12, .09, bez=("-z",))     # parapet
            if pietro == 1:
                F.relief(c["plycina"], box(u0 - .14, v1 + .14, u1 + .14, v1 + .48), .035)                      # płycina
                F.gzyms("pw_gzyms", u0 - .26, u1 + .26, v1 + .48, [(.07, .06), (.1, .13), (.04, .15)])            # naczółek
    # parter: otwory
    for (u0, u1, v0, v1, r) in parter:
        q = box(u0, v0, u1, v1)
        if r == "witryna":
            F.okno(q, k_nr, gl=.22, mat_ramy="rama_witryny", slupki=[], rygle=[v1 - .55]); k_nr += 1
        elif r == "witryna_braz":
            n_ = max(2, int(round((u1 - u0) / 1.3)))
            F.okno(q, k_nr, gl=.2, mat_ramy="pw_rama_braz", slupki=[u0 + (u1 - u0) * i / n_ for i in range(1, n_)], rygle=[v1 - .6], w_ramy=.09); k_nr += 1
        elif r == "okno":
            F.okno(q, k_nr, gl=.2, slupki=[(u0 + u1) / 2], rygle=[v1 - .7], szprosy=[v0 + (v1 - v0 - .7) / 2]); k_nr += 1
            F.S.box(g, c["opaska"], F.P(u0 - .1, v0 - .1, 0), F.t, UP, F.n, u1 - u0 + .2, .1, .08, bez=("-z",))
        elif r == "drzwi_lokal":
            F.drzwi(q, "rama_witryny", gl=.22, szklo=box(u0 + .12, v0 + .1, u1 - .12, v1 - .12), k_nr=k_nr); k_nr += 1
            F.gzyms("pw_gzyms", u0 - .35, u1 + .35, v1 + .08, [(.06, .08), (.1, .2)])                               # daszek nad wejściem
        elif r == "drzwi_szklo":
            F.drzwi(q, "pcv", gl=.2, szklo=box(u0 + .1, v0 + .15, u1 - .1, v1 - .1), k_nr=k_nr); k_nr += 1
        elif r == "drzwi_bank":                                       # drzwi w kamiennym obramieniu, gzyms, szyld
            F.drzwi(q, "drzwi_braz", gl=.3)
            F.relief("pw_kamien", box(u0 - .32, v0, u1 + .32, v1 + .22).difference(box(u0, v0, u1, v1)), .07)
            F.gzyms("pw_gzyms", u0 - .45, u1 + .45, v1 + .22, [(.08, .09), (.12, .2)])
    # szyldy (nazwy zmienione — właściciel 17:19)
    if k == "B1": SZ.szyld(F, "pw_szyld_b1", L / 2 - 1.25, L / 2 + 1.25, 3.56, 3.98, d_tla=.06)
    if k == "B3": SZ.szyld(F, "pw_szyld_b3", osie[1] - 1.15, osie[1] + 1.15, 3.32, 3.7, w0=.1)
    if k == "B4":
        F.relief("pw_rama_braz", box(.7, 3.02, L - .7, 3.58), .06)
        SZ.szyld(F, "pw_szyld_b4", .85, L - .85, 3.04, 3.56, w0=.02, d_tla=.06)
    F.gzyms("pw_gzyms", ur, L, V_GZYMS, [(.1, .05), (.12, .12), (.08, .2), (.22, .42), (.06, .46)])
    return k_nr


def wystawka_b1(S, g, U, s0, s1):
    """Wystawka nad środkiem B1 (IMG_2633–2635): ścianka szczytowa w licu na gzymsie, środek 3,2 m między pilastrami
    z oknem półkolistym, uszy w wolutach, obeliski, belkowanie i trójkątny fronton; za nią daszek do połaci."""
    L = s1 - s0; c = L / 2; y0 = V_GZYMS + .58; k = SPADEK_RZAD; o = OKAP_RZAD     # na wierzchu gzymsu koronującego
    F = Lico(S, g, U.P(s0, y0, -.02), U.S3, -U.T3, L)
    hw, hb, ha, sr, sk = 2.2, 3.5, 4.3, 1.75, 3.45   # uszy do 2,2 m, belkowanie do 3,5 m, fronton 4,3 m nad gzymsem; środek ±1,75, uszy ±3,45
    wing = [(c + sk - (sk - sr) * math.cos(a), hw - hw * math.sin(a)) for a in np.linspace(0, math.pi / 2, 10)]
    obrys = [(c - sr, hb), (c - sr, hw)] + [(2 * c - u, v) for u, v in wing[1:]] + [(u, v) for u, v in wing[::-1][:-1]] + [(c + sr, hw), (c + sr, hb)]
    fronton = Polygon([(c - sr - .18, hb), (c + sr + .18, hb), (c, ha)])
    sciana = unary_union([Polygon(obrys).buffer(0), fronton, box(c - sr, 0, c + sr, hb)])
    okno = Polygon([(c - .65, .15), (c + .65, .15)] + [(c + .65 * math.cos(a), 1.95 + .65 * math.sin(a)) for a in np.linspace(0, math.pi, 13)]).buffer(0)
    F.tri("pw_zolty", sciana.difference(okno))
    B = Lico(S, g, U.P(s0, y0, .3), U.S3, -U.T3, L); B.tri("pw_zolty", sciana, kier=-1)
    ex = list(orient(sciana, 1.0).exterior.coords)
    for (u0, v0), (u1, v1) in zip(ex, ex[1:]):                         # grubość ścianki 0,32 m
        a, b = F.P(u0, v0), F.P(u1, v1)
        e = nrm(b - a); kk = nrm(np.cross(e, F.n))
        if sciana.buffer(1e-6).contains(Point((u0 + u1) / 2 + float(np.dot(kk, F.t)) * .005, (v0 + v1) / 2 + kk[1] * .005)): kk = -kk
        S.quad(g, "pw_zolty", a, b, F.P(u1, v1, -.32), F.P(u0, v0, -.32), kier=kk)
    F.osciez("opaska", okno, .2)
    szyba(S, g, F.o, F.t, F.n, okno, .23, 3)
    rama(S, g, F.o, F.t, F.n, okno, .2, w=.07, mat="pcv", slupki=[c], rygle=[1.95])
    F.relief("pw_bialy", Polygon([(c - .8, .05), (c + .8, .05)] + [(c + .8 * math.cos(a), 1.95 + .8 * math.sin(a)) for a in np.linspace(0, math.pi, 13)]).buffer(0).difference(okno), .04)
    for su in (-1, 1):
        F.relief("pw_bialy", box(c + su * 1.55 - .18, 0, c + su * 1.55 + .18, hb - .3), .05)                        # pilastry
        S.box(g, "pw_bialy", F.P(c + su * 3.15 - .15, .2, .1), F.t, UP, F.n, .3, .24, .3)                               # cokolik obelisku
        S.box(g, "pw_bialy", F.P(c + su * 3.15 - .1, .44, .05), F.t, UP, F.n, .2, 1.1, .2)                              # obelisk
        S.box(g, "pw_bialy", F.P(c + su * 3.15 - .045, 1.54, .0), F.t, UP, F.n, .09, .32, .09)
    F.gzyms("pw_bialy", c - sr - .08, c + sr + .08, hb - .3, [(.1, .06), (.14, .14), (.06, .17)])                     # belkowanie
    for su in (-1, 1):                                                                                                 # gzymsy frontonu
        a = np.array([c + su * (sr + .22), hb]); b = np.array([c, ha + .05])
        d = b - a; e = d / float(np.linalg.norm(d)); pn = np.array([-e[1], e[0]]) * (1 if su < 0 else -1)
        F.relief("pw_bialy", Polygon([tuple(a), tuple(b), tuple(b - pn * .14), tuple(a - pn * .14)]).buffer(0), .1)
    # daszek za wystawką: kalenica prostopadle do frontu, od ścianki do połaci; policzki nad połacią
    yk = y0 + ha - .2; yo = y0 + hb - .1
    t_e = (yo - WYS_OKAPU) / k - o; t_r = (yk - WYS_OKAPU) / k - o
    for su in (-1, 1):
        e0 = U.P(s0 + c + su * (sr + .15), yo, .3); e1 = U.P(s0 + c + su * (sr + .15), yo, t_e + .15)
        r0 = U.P(s0 + c, yk, .3); r1 = U.P(s0 + c, yk, t_r + .15)
        polac(S, g, "pw_dachowka", [e0, e1, r1, r0])
        sciana_profil(S, g, U, "pw_zolty", s0 + c + su * sr, su, Polygon([(.3, WYS_OKAPU + (.3 + o) * k), (.3, yo), (t_e, yo)]))


def dach_rzad(S, g, U, s_kon, granice_rz):
    """Dach B1–B4: połacie 46° od okapu (y 12,25, 0,4 m przed licem) do kalenicy w połowie głębokości; od Krętej
    koperta, od południa oparty o ścianę B5. Pasy z blachy na murach ogniowych, rynna, podsufitka."""
    g = "pierzeja_b1"; D = GLEB["B1"]; k = SPADEK_RZAD; o = OKAP_RZAD; y0 = WYS_OKAPU
    yk = y0 + (D / 2 + o) * k
    E = lambda s, t: U.P(s, y0, t)
    R = lambda s: U.P(s, yk, D / 2)
    polac(S, g, "pw_dachowka", [E(-o, -o), E(s_kon, -o), R(s_kon), R(D / 2)])
    polac(S, g, "pw_dachowka", [E(-o, D + o), R(D / 2), R(s_kon), E(s_kon, D + o)])
    polac(S, g, "pw_dachowka", [E(-o, -o), R(D / 2), E(-o, D + o)])
    # podsufitka i rynna
    for (sa, sb, ta, tb) in ((-o, s_kon, -o, 0), (-o, s_kon, D, D + o), (-o, 0, 0, D)):
        plaski_wielokat(S, g, "opaska", [E(sa, ta), E(sb, ta), E(sb, tb), E(sa, tb)], -UP)
    S.box(g, "obrobka", U.P(-o - .05, y0 - .14, -o - .1), U.S3, UP, U.T3, s_kon + o + .05, .16, .14)
    S.box(g, "obrobka", U.P(-o - .05, y0 - .14, D + o - .04), U.S3, UP, U.T3, s_kon + o + .05, .16, .14)
    # mury ogniowe na granicach kamienic (IMG_2634): pas blachy 0,45 m, 0,28 m nad połacią, na kalenicy komin w blasze
    for s in granice_rz:
        for (ta, tb) in ((-o, D / 2), (D + o, D / 2)):
            for ds, kier in ((-.225, -1), (.225, 1)):
                p0 = U.P(s + ds, y0, ta); p1 = U.P(s + ds, yk, tb)
                plaski_wielokat(S, g, "pw_cynk", [p0, p1, p1 + UP * .28, p0 + UP * .28], U.S3 * kier)
            polac(S, g, "pw_cynk", [U.P(s - .225, y0 + .28, ta), U.P(s + .225, y0 + .28, ta), U.P(s + .225, yk + .28, tb), U.P(s - .225, yk + .28, tb)])
            plaski_wielokat(S, g, "pw_cynk", [U.P(s - .225, y0, ta), U.P(s + .225, y0, ta), U.P(s + .225, y0 + .28, ta), U.P(s - .225, y0 + .28, ta)], U.T3 * (-1 if ta < 0 else 1))
        komin(S, g, U, s, D / 2 - .35, yk - .5, 1.5, w=.5, d=1.1, mat="pw_cynk")
    return yk


def lukarna_rzad(S, g, U, s, mat_dach="pw_dachowka"):
    """Lukarna dwuspadowa B1–B4 (IMG_2636): ciemna okładzina czoła i policzków, okno 0,85 × 1,05 białe, daszek z dachówki."""
    k = SPADEK_RZAD; o = OKAP_RZAD; y0 = WYS_OKAPU
    w, tF = 1.75, .5
    yF = y0 + (tF + o) * k - .05                     # spód czoła na połaci (IMG_2634: lukarny tuż nad rynną, okno 12,7–13,95 m)
    hF = 1.45; yE = yF + hF; yR = yE + .7
    tE = (yE - y0) / k - o; tR = (yR - y0) / k - o
    F = Lico(S, g, U.P(s - w / 2, yF, tF), U.S3, -U.T3, w)
    q = box(.37, .12, w - .37, 1.32)
    F.sciana("pw_lukarna", 0, hF, [q])
    F.tri("pw_lukarna", Polygon([(0, hF), (w, hF), (w / 2, hF + .68)]))
    F.okno(q, 5, gl=.08, mat_osc="pw_lukarna", rygle=[1.32 - .32])
    for su in (0, 1):
        sx = s - w / 2 + su * w
        sciana_profil(S, g, U, "pw_lukarna", sx, 1 if su else -1, Polygon([(tF, yF), (tF, yE), (tE, yE)]))
    for su in (-1, 1):
        e0 = U.P(s + su * (w / 2 + .12), yE - .05, tF - .15); e1 = U.P(s + su * (w / 2 + .12), yE - .05, tE + .1)
        r0 = U.P(s, yR, tF - .15); r1 = U.P(s, yR, tR)
        polac(S, g, mat_dach, [e0, e1, r1, r0])
        plaski_wielokat(S, g, "pw_lukarna", [e0, r0, r0 - UP * .1, e0 - UP * .1], -U.T3)


def komin(S, g, U, s, t, y0, h, w=.6, d=.9, mat="pw_komin"):
    S.box(g, mat, U.P(s - w / 2, y0, t - d / 2), U.S3, UP, U.T3, w, h, d)
    S.box(g, "obrobka", U.P(s - w / 2 - .06, y0 + h, t - d / 2 - .06), U.S3, UP, U.T3, w + .12, .1, d + .12)


# ---------------------------------------------------------------- B5: kamienica z balkonem
def front_b5(S, g, U, s0, s1, k_nr):
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L)
    osie = [L / 2 - 1.85, L / 2, L / 2 + 1.85]
    # otwory
    ch = 4.9; h_seg = 1.55; R_ = (ch * ch / 4 + h_seg * h_seg) / (2 * h_seg); cu = L / 2; v_sp = 3.0
    luk = [(cu + R_ * math.sin(a), v_sp + h_seg - R_ + R_ * math.cos(a)) for a in np.linspace(math.asin(ch / 2 / R_), -math.asin(ch / 2 / R_), 17)]
    arch = Polygon([(cu - ch / 2, .35), (cu + ch / 2, .35)] + luk + [(cu - ch / 2, .35)]).buffer(0)
    o1 = [box(u - .725, 5.85, u + .725, 8.3) for u in osie]
    o2 = [box(u - .55, 10.0 if i != 1 else 9.45, u + .55, 12.1) for i, u in enumerate(osie)]
    o3 = [box(u - .52, 13.75, u + .52, 15.4) for u in osie]
    otw = [arch] + o1 + o2 + o3
    F.sciana("cokol4", 0, .35, otw)
    F.sciana("pw_krem", .35, 9.4, otw)
    F.sciana("pw_ochra", 9.4, H_B5, otw)
    # boniowanie parteru i narożników I piętra (ciosy)
    v = .35
    while v < 5.0:
        pas = box(0, v, L, min(v + .34, 4.98)).difference(arch.buffer(.22))
        F.relief("pw_krem", pas, .03); v += .38
    v = 5.5
    while v < 9.0:
        for (a, b) in ((0, .75), (L - .75, L)):
            F.relief("pw_krem", box(a, v, b, min(v + .34, 9.0)), .05)
        v += .38
    # łuk witryny: archiwolta, klucz, rama brązowa ze szprosami
    F.relief("pw_bialy", arch.buffer(.22, join_style=2).difference(arch).intersection(box(0, v_sp - .05, L, 6)), .04)
    F.relief("pw_bialy", Polygon([(cu - .22, v_sp + h_seg - .05), (cu + .22, v_sp + h_seg - .05), (cu + .3, v_sp + h_seg + .45), (cu - .3, v_sp + h_seg + .45)]), .08)
    F.osciez("pw_krem", arch, .3)
    szyba(S, g, F.o, F.t, F.n, arch, .32, k_nr)
    rama(S, g, F.o, F.t, F.n, arch, .3, w=.09, mat="pw_rama_braz", slupki=[cu - ch / 2 + ch * i / 6 for i in range(1, 6)], rygle=[v_sp, 1.2])
    k_nr += 1
    F.gzyms("pw_bialy", 0, L, 5.0, [(.12, .06), (.2, .16), (.1, .22)])
    # I piętro: trzy duże okna, pilastry z kapitelami, ceglasty fartuch, nadproże
    for i, (u, q) in enumerate(zip(osie, o1)):
        F.okno(q, k_nr, gl=.2, mat_ramy="pw_rama_braz", slupki=[u], rygle=[8.3 - .6], w_ramy=.08); k_nr += 1
        F.relief("pw_fartuch", box(u - .725, 5.6, u + .725, 5.85), .02)
    for u in (L / 2 - .925, L / 2 + .925):
        F.relief("pw_bialy", box(u - .2, 5.6, u + .2, 8.55), .07)
        F.gzyms("pw_bialy", u - .26, u + .26, 8.42, [(.08, .1), (.06, .14)])
    F.gzyms("pw_bialy", 0, L, 8.7, [(.12, .05), (.16, .12), (.1, .2), (.08, .24)])                 # pod balkonem
    # II i III piętro: ochra, jasne lizeny na narożnikach, opaski, naczółki łukowe, gzyms międzypiętrowy
    for a, b in ((0, .45), (L - .45, L)): F.relief("pw_bialy", box(a, 9.4, b, 16.0), .05)
    for i, (u, q) in enumerate(zip(osie, o2)):
        v0 = q.bounds[1]
        F.okno(q, k_nr, slupki=[u], rygle=[12.1 - .55]); k_nr += 1
        F.relief("pw_bialy", box(u - .69, v0, u + .69, 12.24).difference(q), .04)
        if i != 1: F.S.box(g, "pw_bialy", F.P(u - .72, v0 - .1, 0), F.t, UP, F.n, 1.44, .1, .09, bez=("-z",))
        rr, h_ = .82, .5                                              # naczółek odcinkowy (łuk + gzyms)
        Rn = (rr * rr + h_ * h_) / (2 * h_)
        seg = [(u + Rn * math.sin(a), 12.44 + h_ - Rn + Rn * math.cos(a)) for a in np.linspace(math.asin(rr / Rn), -math.asin(rr / Rn), 13)]
        nac = Polygon([(u - rr, 12.44)] + seg[::-1] + [(u + rr, 12.44)]).buffer(0)
        F.relief("pw_bialy", nac.difference(nac.buffer(-.12)), .08)
        F.relief("pw_krem", nac.buffer(-.12), .03)
        F.gzyms("pw_bialy", u - rr - .05, u + rr + .05, 12.3, [(.06, .06), (.08, .12)])
    F.gzyms("pw_bialy", 0, L, 13.15, [(.08, .05), (.12, .12), (.05, .15)])
    for u, q in zip(osie, o3):
        F.okno(q, k_nr, slupki=[u], rygle=[15.4 - .48]); k_nr += 1
        F.relief("pw_bialy", box(u - .64, 13.75, u + .64, 15.52).difference(q), .04)
        F.S.box(g, "pw_bialy", F.P(u - .7, 13.65, 0), F.t, UP, F.n, 1.4, .1, .09, bez=("-z",))
        F.gzyms("pw_bialy", u - .74, u + .74, 15.55, [(.06, .07), (.09, .13)])
    # fryz z kroksztynami i gzyms koronujący (IMG_2634: wierzch 17,2 m)
    F.relief("pw_bialy", box(0, 16.0, L, 16.12), .04)
    for u in np.arange(.25, L - .1, .36):
        S.box(g, "pw_bialy", F.P(u, 16.15, 0), F.t, UP, F.n, .13, .32, .22)
    F.gzyms("pw_bialy", 0, L, 16.47, [(.1, .26), (.2, .5), (.08, .55)])
    return k_nr


def dach_b5(S, g, U, s0, s1):
    D = GLEB["B5"]
    plaski_wielokat(S, g, "papa", [U.P(s0, H_B5 - .1, .05), U.P(s1, H_B5 - .1, .05), U.P(s1, H_B5 - .1, D), U.P(s0, H_B5 - .1, D)], UP)
    for (sa, sb, ta, tb) in ((s0, s1, 0, .2), (s0, s1, D - .2, D), (s0, s0 + .2, 0, D), (s1 - .2, s1, 0, D)):      # attyka
        S.box(g, "pw_krem", U.P(sa, H_B5 - .1, ta), U.S3, UP, U.T3, sb - sa, .12, tb - ta)
    komin(S, g, U, s0 + .45, 3.5, H_B5 - .1, 1.3, w=.7, d=1.0)
    komin(S, g, U, s1 - .5, 8.5, H_B5 - .1, 1.1, w=.6, d=.9)


# ---------------------------------------------------------------- B6: wąska z frontonem
def front_b6(S, g, U, s0, s1, k_nr):
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L); cu = L / 2
    osie = [cu - 1.65, cu, cu + 1.65]
    lok = box(.45, .25, L - .45, 3.35)
    o1 = [box(u - .47, 5.45, u + .47, 8.0) for u in osie]
    lun = Polygon([(cu - .52, 10.3), (cu + .52, 10.3)] + [(cu + .52 * math.cos(a), 10.3 + .52 * math.sin(a)) for a in np.linspace(0, math.pi, 13)][1:-1]).buffer(0)
    otw = [lok] + o1 + [lun]
    F.sciana("pw_granat", 0, 4.25, otw)
    F.sciana("pw_krem", 4.25, B6_OKAP, otw)
    F.okno(lok, k_nr, gl=.18, mat_osc="pw_granat", mat_ramy="pw_granat", slupki=[.45 + (L - .9) / 3, .45 + 2 * (L - .9) / 3], rygle=[2.65], w_ramy=.09); k_nr += 1
    F.relief("pw_granat", box(0, 3.4, L, 4.25), .06)
    SZ.szyld(F, "pw_szyld_b6", .7, L - .7, 3.53, 4.12, w0=.02, d_tla=.06)
    F.gzyms("pw_granat", 0, L, 4.25, [(.06, .08)])
    for u, q in zip(osie, o1):
        F.okno(q, k_nr, slupki=[u], rygle=[8.0 - .65]); k_nr += 1
        F.relief("pw_opaska_ochra", box(u - .6, 5.45, u + .6, 8.13).difference(q), .04)
        F.S.box(g, "pw_ziel_ciemna", F.P(u - .62, 5.33, 0), F.t, UP, F.n, 1.24, .12, .1, bez=("-z",))
    for u in (cu - .825, cu + .825, .35, L - .35):                       # ciemne wsporniki gzymsu nad oknami
        S.box(g, "pw_wspornik", F.P(u - .07, 8.15, 0), F.t, UP, F.n, .14, .26, .16)
    F.gzyms("pw_krem", 0, L, 8.41, [(.08, .06), (.12, .16), (.05, .2)])
    F.relief("pw_opaska_ochra", box(0, 8.66, L, 8.88), .03)
    F.relief("pw_opaska_ochra", box(0, 9.75, L, 10.0), .04)
    F.gzyms("pw_krem", 0, L, 10.0, [(.06, .06), (.08, .12)])
    F.osciez("pw_krem", lun, .18)
    szyba(S, g, F.o, F.t, F.n, lun, .21, k_nr); k_nr += 1
    rama(S, g, F.o, F.t, F.n, lun, .18, w=.06, mat="pcv", slupki=[cu])
    luk_op = Polygon([(cu - .68, 10.3), (cu + .68, 10.3)] + [(cu + .68 * math.cos(a), 10.3 + .68 * math.sin(a)) for a in np.linspace(0, math.pi, 13)][1:-1]).buffer(0)
    F.relief("pw_opaska_ochra", luk_op.difference(lun), .05)
    F.relief("pw_opaska_ochra", box(0, 11.42, L, 11.62), .04)
    F.gzyms("pw_krem", 0, L, B6_OKAP - .02, [(.08, .08), (.1, .16)])
    # fronton (ścianka 0,35 m) z gzymsami ukośnymi
    yb = B6_OKAP; ya = 13.2
    tri = Polygon([(0, yb), (L, yb), (cu, ya)])
    F.tri("pw_krem", tri)
    B = Lico(S, g, U.P(s0, 0, .35), U.S3, -U.T3, L); B.tri("pw_krem", tri, kier=-1)
    for (ua, va), (ub, vb) in (((0, yb), (cu, ya)), ((cu, ya), (L, yb))):
        a, b = F.P(ua, va), F.P(ub, vb)
        nn = nrm(np.cross(b - a, F.n)); nn = nn if nn[1] > 0 else -nn
        S.quad(g, "pw_opaska_ochra", a + F.n * .08, b + F.n * .08, b - F.n * .35, a - F.n * .35, kier=nn)
    for su in (-1, 1):
        a = np.array([cu + su * cu, yb]); b = np.array([cu, ya])
        d = b - a; e = d / np.linalg.norm(d); pn = np.array([e[1], -e[0]]) * (-su)
        pas = Polygon([tuple(a), tuple(b), tuple(b + pn * .16), tuple(a + pn * .16)]).buffer(0)
        F.relief("pw_opaska_ochra", pas.intersection(tri.buffer(.01)), .08)
    return k_nr


def dach_b6(S, g, U, s0, s1):
    """Za frontonem: płaski pas do szczytu (t 0,35–1,5), szczyt własnego dachu (graffiti), połacie 62° do tyłu."""
    L = s1 - s0; D = GLEB["B6"]; cu = s0 + L / 2; y0 = B6_OKAP; yk = B6_SZCZYT
    plaski_wielokat(S, g, "papa", [U.P(s0, y0, .35), U.P(s1, y0, .35), U.P(s1, y0, B6_SZCZYT_T), U.P(s0, y0, B6_SZCZYT_T)], UP)
    for tt, kier, mat in ((B6_SZCZYT_T, -1, "pw_szczyt_graffiti"), (D, 1, "pw_krem")):
        a, b, c = U.P(s0, y0, tt), U.P(s1, y0, tt), U.P(cu, yk, tt)
        n = U.T3 * kier
        pts = [a, b, c] if np.dot(np.cross(b - a, c - a), n) > 0 else [a, c, b]
        uv1 = [(float(np.dot(p - a, U.S3) / L) if kier < 0 else 0, float((p[1] - y0) / (yk - y0))) for p in pts]
        S.tri_list(g, mat, pts, n, U.S3 * -kier, [(float(np.dot(p, U.S3)), float(p[1])) for p in pts], uv1, [0, 1, 2])
    for su, se in ((-1, s0 - .12), (1, s1 + .12)):
        e0 = U.P(se, y0 - .07, B6_SZCZYT_T - .2); e1 = U.P(se, y0 - .07, D + .2)
        r0 = U.P(cu, yk + .05, B6_SZCZYT_T - .2); r1 = U.P(cu, yk + .05, D + .2)
        polac(S, g, "pw_dachowka", [e0, e1, r1, r0])
    sciana_profil(S, g, U, "pw_krem", s0, -1, box(GLEB["B5"], 0, D, y0))


# ---------------------------------------------------------------- B7: szeroka z mansardą
def front_b7(S, g, U, s0, s1, k_nr):
    L = s1 - s0; F = Lico(S, g, U.P(s0, 0, 0), U.S3, -U.T3, L); c = L / 2
    osie = [2.15, 4.4, c, L - 4.4, L - 2.15]
    par = [(osie[0] - .62, osie[0] + .62, .55, 3.2, "w"), (osie[1] - .62, osie[1] + .62, .55, 3.2, "w"),
           (c - .62, c + .62, .12, 3.05, "d"), (osie[3] - .62, osie[3] + .62, .55, 3.2, "c"), (osie[4] - .62, osie[4] + .62, .55, 3.2, "c")]
    o0 = [box(a, v0, b, v1) for a, b, v0, v1, r in par]
    o1 = [box(u - .55, 5.0, u + .55, 7.45) for u in osie]
    o2 = [box(u - .52, 9.5, u + .52, 11.25) for u in osie]
    y_top = B7_OKAP + B7_WYS * (B7_LAMANIE - B7_OKAP) / (B7_LAM_T + B7_WYS)
    otw = o0 + o1 + o2
    F.sciana("cokol4", 0, .35, otw)
    F.sciana("pw_bialy", .35, 4.15, otw)
    F.sciana("pw_krem7", 4.15, y_top, otw)
    for (a, b, v0, v1, r), q in zip(par, o0):
        if r == "d": F.drzwi(q, "drzwi_czerwone", gl=.22, szklo=box(a + .14, v0 + .3, b - .14, v1 - .2), k_nr=k_nr)
        else: F.okno(q, k_nr, gl=.22, mat_ramy="drzwi_czerwone" if r == "c" else "rama_witryny", slupki=[], rygle=[v1 - .55], w_ramy=.08)
        k_nr += 1
    F.relief("pw_tabliczka", box(osie[0] - .35, 3.35, osie[0] + .35, 3.62), .04)
    SZ.szyld(F, "pw_szyld_b7", osie[3] - 1.2, osie[4] + 1.0, 3.3, 3.85)
    F.gzyms("pw_bialy", 0, L + .15, 3.85, [(.1, .05), (.15, .12), (.05, .15)])
    for a, b in ((.1, 1.0), (5.25, 5.95), (L - 5.95, L - 5.25), (L - 1.0, L - .1)):                # pilastry 2 + 1 + 2
        F.relief("pw_bialy", box(a, 4.15, b, 11.75), .07)
        F.gzyms("pw_bialy", a - .06, b + .06, 11.6, [(.08, .11)])
    for u, q in zip(osie, o1):
        F.okno(q, k_nr, slupki=[u], rygle=[7.45 - .55]); k_nr += 1
        F.relief("pw_bialy", box(u - .68, 5.0, u + .68, 7.58).difference(q).union(box(u - .78, 7.35, u + .78, 7.58)), .04)
        F.S.box(g, "pw_bialy", F.P(u - .72, 4.9, 0), F.t, UP, F.n, 1.44, .1, .09, bez=("-z",))
        F.gzyms("pw_bialy", u - .8, u + .8, 7.62, [(.06, .06), (.08, .12)])
        F.relief("pw_bialy", box(u - .5, 8.15, u + .5, 8.8).buffer(.08, join_style=1).buffer(-.08, join_style=1), .03)    # płyciny
    for u, q in zip(osie, o2):
        F.okno(q, k_nr, slupki=[u], rygle=[11.25 - .45]); k_nr += 1
        F.relief("pw_bialy", box(u - .64, 9.5, u + .64, 11.37).difference(q), .04)
        F.S.box(g, "pw_bialy", F.P(u - .68, 9.4, 0), F.t, UP, F.n, 1.36, .1, .09, bez=("-z",))
    F.gzyms("pw_bialy", 0, L + .42, 11.82, [(.1, .06), (.12, .14), (.22, .38), (.06, .42)])
    return k_nr


def dach_b7(S, g, U, s0, s1):
    """Mansarda: dolna połać 62° z czerwonej dachówki do łamania (t 1,3; y 14,9), górna brązowa do kalenicy; od
    północy ucięta murem przy B6, od południa koperta."""
    L = s1 - s0; D = GLEB["B7"]; o = B7_WYS; tl = B7_LAM_T; tk = D / 2
    yo, yl, yk = B7_OKAP, B7_LAMANIE, B7_KAL
    E = lambda s, t: U.P(s0 + s, yo, t); Lm = lambda s, t: U.P(s0 + s, yl, t); K = lambda s: U.P(s0 + s, yk, tk)
    sl = L - (tl + o) + o                                   # łamanie koperty (od południa) — tyle samo co od frontu
    sl = L - tl; sk = L - tk
    polac(S, g, "pw_dachowka", [E(0, -o), E(L + o, -o), Lm(sl, tl), Lm(0, tl)])
    polac(S, g, "pw_dachowka_braz", [Lm(0, tl), Lm(sl, tl), K(sk), K(0)])
    polac(S, g, "pw_dachowka_braz", [K(0), K(sk), Lm(sl, D - tl), Lm(0, D - tl)])
    polac(S, g, "pw_dachowka", [Lm(0, D - tl), Lm(sl, D - tl), E(L + o, D + o), E(0, D + o)])
    polac(S, g, "pw_dachowka", [E(L + o, -o), E(L + o, D + o), Lm(sl, D - tl), Lm(sl, tl)])
    polac(S, g, "pw_dachowka_braz", [Lm(sl, tl), Lm(sl, D - tl), K(sk)])
    for (sa, sb, ta, tb) in ((0, L + o, -o, 0), (0, L + o, D, D + o), (L, L + o, 0, D)):
        plaski_wielokat(S, g, "opaska", [E(sa, ta), E(sb, ta), E(sb, tb), E(sa, tb)], -UP)
    S.box(g, "obrobka", U.P(s0, yo - .14, -o - .1), U.S3, UP, U.T3, L + o, .16, .14)
    # lukarny w dolnej połaci nad osiami 1–2, 3 i 4–5 (IMG_2639): skrzynkowe, płaski daszek z gzymsem
    k = (yl - yo) / (tl + o)
    for u in (3.27, L / 2, L - 3.27):
        w, tF = 1.25, .25; yF = yo + (tF + o) * k - .05; h = 1.75
        F = Lico(S, g, U.P(s0 + u - w / 2, yF, tF), U.S3, -U.T3, w)
        q = box(.25, .3, w - .25, 1.4)
        F.sciana("pw_lukarna", 0, h, [q]); F.okno(q, 6, gl=.08, mat_osc="pw_lukarna", rygle=[1.05])
        tB = (yF + h - yo) / k - o
        for su in (0, 1):
            sciana_profil(S, g, U, "pw_dachowka", s0 + u - w / 2 + su * w, 1 if su else -1, Polygon([(tF, yF), (tF, yF + h), (tB, yF + h)]))
        plaski_wielokat(S, g, "obrobka", [U.P(s0 + u - w / 2 - .1, yF + h, tF - .12), U.P(s0 + u + w / 2 + .1, yF + h, tF - .12),
                                         U.P(s0 + u + w / 2 + .1, yF + h + .05, tl + .2), U.P(s0 + u - w / 2 - .1, yF + h + .05, tl + .2)], UP)
        F.gzyms("pw_bialy", -.1, w + .1, h - .05, [(.1, .12)])
    komin(S, g, U, s0 + 1.6, tk, yk - .4, 1.7, w=.9, d=1.5)
    komin(S, g, U, s0 + 5.2, tk, yk - .4, 1.7, w=.9, d=1.5)


def profil_b7():
    D = GLEB["B7"]; o = B7_WYS; k = (B7_LAMANIE - B7_OKAP) / (B7_LAM_T + o); y0 = B7_OKAP + o * k
    return Polygon([(0, 0), (D, 0), (D, y0), (D - B7_LAM_T, B7_LAMANIE), (D / 2, B7_KAL), (B7_LAM_T, B7_LAMANIE), (0, y0)])


def profil_rzad():
    D = GLEB["B1"]; y0 = WYS_OKAPU + OKAP_RZAD * SPADEK_RZAD; yk = WYS_OKAPU + (D / 2 + OKAP_RZAD) * SPADEK_RZAD
    return Polygon([(0, 0), (D, 0), (D, y0), (D / 2, yk), (0, y0)])


# ---------------------------------------------------------------- tyły i boki
def tyl(S, g, U, s0, s1, D, H, mat, okna_rzedy, k_nr, detale=False):
    """Ściana od podwórza: gładki tynk, okna 1,1 × 1,5 co ok. 2,6 m w rzędach. detale: białe opaski i parapety, kraty
    w parterze, klimatyzatory, pas gzymsu pod okapem (IMG_3228)."""
    L = s1 - s0; F = Lico(S, g, U.P(s1, 0, D), -U.S3, U.T3, L)
    n_ = max(1, int(L // 2.6)); us = [L * (i + .5) / n_ for i in range(n_)]
    otw = [box(u - .55, v, u + .55, v + 1.5) for v in okna_rzedy for u in us]
    F.sciana(mat, 0, H, otw)
    for q in otw:
        F.okno(q, k_nr, gl=.15, mat_osc="pw_bialy", mat_ramy="pcv", rygle=[q.bounds[3] - .45]); k_nr += 1
        if detale:
            F.relief("pw_bialy", q.buffer(.09, join_style=2).difference(q), .03)
            F.relief("pw_bialy", box(q.bounds[0] - .12, q.bounds[1] - .1, q.bounds[2] + .12, q.bounds[1]), .07)
            if q.bounds[1] < 2.0:
                for u in np.linspace(q.bounds[0] + .1, q.bounds[2] - .1, 5): F.relief("gb_krata", box(u - .012, q.bounds[1], u + .012, q.bounds[3]), .1)
    if detale:
        F.relief("pw_bialy", box(-.02, H - .45, L + .02, H - .2), .1)
        F.relief("cokol4", box(-.02, 0, L + .02, .6), .03)
        for i, u in enumerate(us[1::2]):                                 # klimatyzatory pod oknami (IMG_3228)
            v = okna_rzedy[1 + i % (len(okna_rzedy) - 1)] - .75
            S.box(g, "gb_opaska_biala", F.P(u + .7, v, 0), F.t, UP, F.n, .8, .55, .3)
    return k_nr


def tyl_mural_b1(S, g, U, s0, s1, D, H, k_nr):
    """Żółte skrzydło B1 od Krętej (IMG_3228–3229): ściana do okapu, szczyt do H + 4,3 m z muralem (naklejka właściciela,
    plik prywatny), klimatyzatory w parterze, dach dwuspadowy z kalenicą w głąb działki."""
    L = s1 - s0; F = Lico(S, g, U.P(s1, 0, D), -U.S3, U.T3, L); hs = 4.3
    F.sciana("pw_zolty", 0, H, [])
    F.tri("pw_zolty", Polygon([(0, H - .01), (L, H - .01), (L / 2, H + hs)]))
    F.napis("pw_mural", L * .06, L * .94, 2.0, H + 2.4, w=.03)
    F.relief("cokol4", box(-.02, 0, L + .02, .6), .03)
    for u, v in ((L * .25, .9), (L * .45, .9), (L * .62, .9), (L * .8, 3.2), (L * .88, 3.2)):
        S.box(g, "gb_opaska_biala", F.P(u, v, 0), F.t, UP, F.n, .8, .55, .3)
    a, b = U.P(s0 - .3, H - .2, D + .35), U.P(s1 + .3, H - .2, D + .35)
    k = U.P((s0 + s1) / 2, H + hs + .15, D + .35)
    a2, b2, k2 = U.P(s0 - .3, H - .2, D - 7.0), U.P(s1 + .3, H - .2, D - 7.0), U.P((s0 + s1) / 2, H + hs + .15, D - 7.0)
    polac(S, g, "pw_dachowka", [a, k, k2, a2]); polac(S, g, "pw_dachowka", [b, b2, k2, k])
    return k_nr


def bok_okna(rzedy, D, n_):
    ts = [D * (i + .5) / n_ for i in range(n_)]
    return [(t - .55, t + .55, v, v + 1.6) for v in rzedy for t in ts]


def zbuduj(S, polys, publ=None):
    """Pierzeja wschodnia: zwraca (bryły w planie {klucz: Polygon} — część zajęta przez nowe kamienice, opis)."""
    U = Uklad(polys); G = granice(U, polys)
    k_nr = 0; opis = {}
    # B1–B4
    for k in ("B1", "B2", "B3", "B4"):
        s0, s1 = G[k]; g = "pierzeja_%s" % k.lower()
        k_nr = front_rzad(S, g, U, k, s0, s1, k_nr)
        # 2.12 19:25 (IMG_3228–3229, widok z Podwala): tyły B1–B4 szarobrązowe, 4 rzędy białych okien z parapetami,
        # klimatyzatory, rura wentylacyjna; przy Krętej (B1, s 0…9,4) żółte skrzydło ze szczytem i muralem
        Hr = WYS_OKAPU + OKAP_RZAD * SPADEK_RZAD
        k_nr = tyl(S, g, U, s0, s1, GLEB[k], Hr, "pw_tyl_taupe", (1.1, 4.3, 7.4, 10.3), k_nr, detale=True)   # mural: grodzka_brzeg.mural_skrzydlo
    dach_rzad(S, "pierzeja_b1", U, G["B4"][1], [G["B2"][0], G["B3"][0], G["B4"][0]])
    wystawka_b1(S, "pierzeja_b1", U, *G["B1"])
    # północny bok B1 od Krętej: okna w rzędach pięter
    sciana_profil(S, "pierzeja_b1", U, "pw_zolty", 0.0, -1, box(0, V_COKOL, GLEB["B1"], WYS_OKAPU + OKAP_RZAD * SPADEK_RZAD), bok_okna((5.2, 8.6), GLEB["B1"], 3))
    sciana_profil(S, "pierzeja_b1", U, "cokol4", 0.0, -1, box(0, 0, GLEB["B1"], V_COKOL))
    Fb = Lico(S, "pierzeja_b1", U.P(0, 0, GLEB["B1"]), -U.T3, -U.S3, GLEB["B1"])
    for (t0, t1, y0, y1) in bok_okna((5.2, 8.6), GLEB["B1"], 3):
        Fb.okno(box(GLEB["B1"] - t1, y0, GLEB["B1"] - t0, y1), k_nr); k_nr += 1
    Fb.gzyms("pw_gzyms", 0, GLEB["B1"], V_GZYMS, [(.1, .05), (.12, .12), (.08, .2), (.22, .42), (.06, .46)])
    Fb.gzyms("pw_gzyms", 0, GLEB["B1"], V_KORD, [(.1, .06), (.14, .14), (.06, .19)])
    # lukarny: B1 nad osiami 2 i 5, B2 i B4 nad osiami, B3 między osiami (IMG_2636)
    for k in ("B1", "B2", "B3", "B4"):
        s0, s1 = G[k]; os_ = osie_rzad(k, s1 - s0)
        us = [os_[1], os_[4]] if k == "B1" else ([(os_[0] + os_[1]) / 2, (os_[1] + os_[2]) / 2] if k == "B3" else os_)
        for u in us: lukarna_rzad(S, "pierzeja_%s" % k.lower(), U, s0 + u)
    yk = WYS_OKAPU + (GLEB["B1"] / 2 + OKAP_RZAD) * SPADEK_RZAD
    for s_, t_ in ((G["B1"][0] + 9.1, 4.6), (G["B1"][0] + 13.3, 4.6)):                  # IMG_2635: dwa wysokie kominy B1
        komin(S, "pierzeja_b1", U, s_, t_, WYS_OKAPU + (t_ + OKAP_RZAD) * SPADEK_RZAD - .3, 2.5, w=.6, d=.8)
    # B5
    s0, s1 = G["B5"]
    k_nr = front_b5(S, "pierzeja_b5", U, s0, s1, k_nr)
    dach_b5(S, "pierzeja_b5", U, s0, s1)
    k_nr = tyl(S, "pierzeja_b5", U, s0, s1, GLEB["B5"], H_B5, "pw_krem", (1.2, 5.9, 9.8, 13.8), k_nr)
    PB5 = box(0, 0, GLEB["B5"], H_B5 + .02)
    sciana_profil(S, "pierzeja_b5", U, "pw_krem", s0, -1, PB5.difference(profil_rzad()))
    PB6 = box(0, 0, GLEB["B6"], B6_OKAP)
    sciana_profil(S, "pierzeja_b5", U, "pw_krem", s1, 1, PB5.difference(PB6))
    sciana_profil(S, "pierzeja_b4", U, "pw_niebieski", s0, 1, profil_rzad().difference(PB5))
    # B6
    s0, s1 = G["B6"]
    k_nr = front_b6(S, "pierzeja_b6", U, s0, s1, k_nr)
    dach_b6(S, "pierzeja_b6", U, s0, s1)
    k_nr = tyl(S, "pierzeja_b6", U, s0, s1, GLEB["B6"], B6_OKAP, "pw_krem", (1.2, 5.6), k_nr)
    sciana_profil(S, "pierzeja_b7", U, "pw_krem7", s1, -1, profil_b7().difference(PB6))
    # B7
    s0, s1 = G["B7"]
    k_nr = front_b7(S, "pierzeja_b7", U, s0, s1, k_nr)
    dach_b7(S, "pierzeja_b7", U, s0, s1)
    y7 = B7_OKAP + B7_WYS * (B7_LAMANIE - B7_OKAP) / (B7_LAM_T + B7_WYS)
    k_nr = tyl(S, "pierzeja_b7", U, s0, s1, GLEB["B7"], y7, "pw_krem7", (1.2, 5.3, 9.3), k_nr)
    Fs = Lico(S, "pierzeja_b7", U.P(s1, 0, 0), U.T3, U.S3, GLEB["B7"])
    otw = [box(t - .55, v, t + .55, v + 1.75) for v in (5.3, 9.5) for t in (2.4, 5.2, 7.8, 10.6)]
    Fs.sciana("cokol4", 0, .35, otw); Fs.sciana("pw_krem7", .35, y7, otw)
    for q in otw: Fs.okno(q, k_nr); k_nr += 1
    Fs.gzyms("pw_bialy", 0, GLEB["B7"], 11.82, [(.1, .06), (.12, .14), (.22, .38), (.06, .42)])
    Fs.gzyms("pw_bialy", 0, GLEB["B7"], 3.85, [(.1, .05), (.15, .12), (.05, .15)])
    # rury spustowe (ciemne): między parami okien B1 i na granicach kamienic (IMG_2635–2640)
    c1 = (G["B1"][0] + G["B1"][1]) / 2
    for s_, y1, gr in ((c1 - 3.3, WYS_OKAPU, "pierzeja_b1"), (c1 + 3.3, WYS_OKAPU, "pierzeja_b1"), (G["B2"][0], WYS_OKAPU, "pierzeja_b2"),
                       (G["B3"][0], WYS_OKAPU, "pierzeja_b3"), (G["B4"][0] + .2, WYS_OKAPU, "pierzeja_b4"), (G["B5"][0] - .15, WYS_OKAPU, "pierzeja_b4"),
                       (G["B6"][0] + .1, B6_OKAP, "pierzeja_b6"), (G["B7"][0] + .05, B7_OKAP, "pierzeja_b7")):
        S.rura(gr, "latarnia_czarna", U.P(s_, .25, -.12), U.P(s_, y1 - .1, -.12), .055, seg=6)
    bryly = {k: U.prostokat(G[k][0], G[k][1], 0, GLEB[k]) for k in G}
    for k in G: opis["pierzeja_%s" % k.lower()] = {"s0": round(G[k][0], 2), "s1": round(G[k][1], 2), "glebokosc": GLEB[k]}
    return bryly, opis, U, G


# ---------------------------------------------------------------- przed pierzeją: chodnik, ogródki, donice (IMG_2631–2638)
T_CHODNIK, T_OGR0, T_OGR1, T_PAS0, T_PAS1 = -2.6, -2.8, -7.6, -8.2, -9.2


def karta(S, g, mat, c, szer, h, kat):
    """Dwie skrzyżowane karty rośliny (obie strony), środek podstawy c."""
    for k in range(2):
        a = kat + k * math.pi / 2; w = np.array([math.cos(a), 0., math.sin(a)]) * szer / 2
        q = [c - w, c + w, c + w + UP * h, c - w + UP * h]; n = nrm(np.cross(w, UP))
        uv1 = [(0, 0), (1, 0), (1, 1), (0, 1)]
        S.tri_list(g, mat, q, n, nrm(w), [(0, 0), (1, 0), (1, 1), (0, 1)], uv1, [0, 1, 2, 0, 2, 3])
        S.tri_list(g, mat, q, -n, -nrm(w), [(0, 0), (1, 0), (1, 1), (0, 1)], uv1, [0, 2, 1, 0, 3, 2])


def donica(S, g, U, s0, s1, t0, t1, h, mat, rosl=None, ziemia=True):
    o = U.P(s0, .12, t0)
    S.box(g, mat, o, U.S3, UP, U.T3, s1 - s0, h, t1 - t0)
    if ziemia:
        plaski_wielokat(S, g, "zwir", [U.P(s0 + .05, .12 + h - .04, t0 + .05), U.P(s1 - .05, .12 + h - .04, t0 + .05),
                                       U.P(s1 - .05, .12 + h - .04, t1 - .05), U.P(s0 + .05, .12 + h - .04, t1 - .05)], UP)
    return np.array(U.P((s0 + s1) / 2, .12 + h - .04, (t0 + t1) / 2))


def parasol_zlozony(S, g, c, h=3.3):
    """Parasol złożony (biały stożek na czarnym maszcie, IMG_2638)."""
    S.rura(g, "meble_ogrodka", c, c + UP * h, .03, seg=6)
    S.rura(g, "meble_ogrodka", c, c + UP * .06, .28, seg=10)                                       # podstawa
    for k in range(8):
        a0 = k * math.pi / 4; a1 = (k + 1) * math.pi / 4
        for (y0, r0, y1, r1) in ((1.15, .05, 1.5, .4), (1.5, .4, h - .15, .14)):
            p0 = c + UP * y0 + np.array([math.cos(a0) * r0, 0, math.sin(a0) * r0]); p1 = c + UP * y0 + np.array([math.cos(a1) * r0, 0, math.sin(a1) * r0])
            q0 = c + UP * y1 + np.array([math.cos(a0) * r1, 0, math.sin(a0) * r1]); q1 = c + UP * y1 + np.array([math.cos(a1) * r1, 0, math.sin(a1) * r1])
            kk = nrm(np.array([math.cos((a0 + a1) / 2), .2, math.sin((a0 + a1) / 2)]))
            S.quad(g, "parasol", p0, p1, q1, q0, kier=kk)
    S.rura(g, "parasol", c + UP * (h - .15), c + UP * (h + .05), .12, seg=8)


def rama_parasola(S, g, U, s, t, dl=3.0, h=3.1):
    """Czarna rama wysięgnikowa nad ogródkiem (IMG_2637–2638): słup, belka wzdłuż pierzei, dwa zastrzały."""
    c = U.P(s, .12, t)
    S.box(g, "meble_ogrodka", c - (U.S3 + U.T3) * .05, U.S3, UP, U.T3, .1, h, .1)
    S.box(g, "meble_ogrodka", c + UP * h - U.S3 * dl / 2 - U.T3 * .04, U.S3, UP, U.T3, dl, .08, .08)
    for su in (-1, 1):
        S.rura(g, "meble_ogrodka", c + UP * (h - 1.0), c + UP * h + U.S3 * su * 1.0, .03, seg=4)


def stolik(S, g, U, s, t, R_):
    c = U.P(s, .12, t)
    S.rura(g, "meble_ogrodka", c, c + UP * .72, .03, seg=4)
    S.box(g, "meble_ogrodka", c - (U.S3 + U.T3) * .35 + UP * .72, U.S3, UP, U.T3, .7, .03, .7)
    for kk in (-1, 1):
        ch = c + U.T3 * kk * .62 + U.S3 * R_.uniform(-.1, .1)
        S.box(g, "meble_ogrodka", ch - (U.S3 + U.T3) * .2 + UP * .44, U.S3, UP, U.T3, .4, .04, .4)
        S.box(g, "meble_ogrodka", ch - U.S3 * .2 + U.T3 * (kk * .2 - .02) + UP * .48, U.S3, UP, U.T3, .4, .42, .04)
        for (du, dd) in ((-.18, -.18), (.16, -.18), (-.18, .16), (.16, .16)):
            S.box(g, "meble_ogrodka", ch + U.S3 * du + U.T3 * dd, U.S3, UP, U.T3, .03, .44, .03)


def lawka_ogrodka(S, g, U, s, t):
    c = U.P(s, .12, t)
    for su in (-.8, .74):
        S.box(g, "meble_ogrodka", c + U.S3 * su - U.T3 * .22, U.S3, UP, U.T3, .06, .45, .44)
    S.box(g, "lawka_drewno", c - U.S3 * .9 - U.T3 * .23 + UP * .45, U.S3, UP, U.T3, 1.8, .05, .46)


def przed_pierzeja(S, U, G, R_):
    """Chodnik z płyt przy fasadach (0–2,6 m), ogródki kawiarni (2,8–7,6 m): złożone białe parasole, czarne ramy
    wysięgnikowe, stoliki z krzesłami, donice z kwiatami i ławki na krawędzi, bambus w czarnych donicach; pas kostki
    (8,2–9,2 m); przed lewą połową B1 dwie duże donice z cortenu z trawami i drzewkiem (IMG_2637). Bez latarń (18:17)."""
    g = "pierzeja_ogrodki"; L = U.L
    przejscia = [((G["B3"][0] + G["B3"][1]) / 2, 1.4), ((G["B7"][0] + G["B7"][1]) / 2, 1.4), ((G["B1"][0] + G["B1"][1]) / 2, 1.2)]
    wolne = lambda s, m=.9: all(abs(s - c) > w + m for c, w in przejscia)
    # 8.12 (właściciel 21:37, Street View 06.2025: „parasolki mają być otwarte, nie zamknięte — wszystkie”): zamiast złożonych
    # parasoli z 1.12 (IMG_2638) — otwarte: systemy „cztery na słupie” przed burgerem i niebieską kamienicą, kwadratowe na
    # masztach dalej; bank bez ogródka (ogrodki_rynku.wschod). Stoliki gęsto w dwóch rzędach jak dotąd (IMG_2638).
    import ogrodki_rynku as OG
    R_o = random.Random(41)                                             # własny los: układ stolików i donic z 1.12 bez zmian
    OG.wschod(S, U, G, R_o, przejscia)
    for t in (-3.6, -6.6):
        for s in np.arange(2.3 + (.8 if t < -5 else 0), L - .8, 2.3):
            if wolne(s, .4): stolik(S, g, U, s + R_.uniform(-.2, .2), t, R_)
    # krawędź ogródka: donice z kwiatami gęsto, co czwarta pozycja ławka
    for i, s in enumerate(np.arange(1.0, L - .6, 2.4)):
        if not wolne(s, .7): continue
        if i % 4 == 3:
            lawka_ogrodka(S, g, U, s, T_OGR1 + .1)
        else:
            c = donica(S, g, U, s - .6, s + .6, T_OGR1 - .15, T_OGR1 + .4, .5, "pw_donica_ciemna")
            for j in (-1, 1): karta(S, g, "pw_kwiaty", c - UP * .05 + U.S3 * j * .28, .75, .55, R_.uniform(0, 3))
    # bambus przy chodniku (B1–B3 i B7, IMG_2631 i IMG_2637)
    for s in list(np.arange(3.0, G["B3"][1], 5.2)) + list(np.arange(G["B7"][0] + 1.5, L - .5, 5.2)):
        if not wolne(s, .6): continue
        c = donica(S, g, U, s - .3, s + .3, T_OGR0 - .55, T_OGR0 + .05, .55, "pw_donica_ciemna")
        karta(S, g, "pw_bambus", c, .9, 1.9, R_.uniform(0, 3))
    # donice z cortenu przed B1 (trawy, drzewko w kwiatach)
    for k, (sa, sb) in enumerate(((5.4, 8.2), (10.5, 13.3))):                          # IMG_2637: przed lewą połową B1
        c = donica(S, g, U, sa, sb, -11.0, -9.6, .85, "pw_corten")
        for j in range(3):
            karta(S, g, "pw_trawa_ozd", c + U.S3 * (j - 1) * .85, 1.1, 1.05, R_.uniform(0, 3))
        if k == 1: karta(S, g, "pw_drzewko", c + U.S3 * .2, 2.0, 3.0, .6)
    nawierzchnie = [("pw_chodnik", U.prostokat(0, L, T_CHODNIK, 0)), ("pw_kostka_pas", U.prostokat(0, L, T_PAS1, T_PAS0))]
    strefa = U.prostokat(-1.0, L + 1.0, -14.0, .5)
    return nawierzchnie, strefa
