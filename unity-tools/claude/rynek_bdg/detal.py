"""MIASTO R1 — detal architektoniczny kamienic 1:1 ze zdjęć (9.12.2026, metoda jak w Mieście Mistrzów).

9.12, 05:34 właściciel (Długa 76, zdjęcie IMG_3101 obok podglądu gry): „zobacz ten żółty budynek… jakie on ma gzymsy, a u
ciebie nie ma nic… tekstury… szyby… tragedia”, 05:39: „stary rynek cały, osiedle, wszystko”. Dotąd gzymsy były stosem
prostopadłościanów, naczółki płaskim trójkątem, a pilastry płaskim pasem. Tu są elementy z prawdziwym przekrojem:

  • profil(): gzyms wyciągnięty z przekroju (listwa, wklęska/cavetto, wałek/ovolo, kima, płyta okapu) z gładkimi normalnymi
    na łukach, z końcami: zaślepka, ucięcie na narożu budynku (fazy 45° obu ścian się schodzą) albo ucięcie w płaszczyźnie lica
    (naczółek: gzyms skośny z poziomym);
  • naczolek(): naczółek trójkątny — gzyms poziomy, dwa skośne z tym samym przekrojem, tympanon cofnięty;
  • konsola(): wolutowy wspornik pod gzymsem nadokiennym (przekrój S, grubość wzdłuż lica);
  • pilaster(): trzon z bazą i głowicą (astragal, kosz z dwoma rzędami liści, woluty w narożach, abakus);
  • okno(): stolarka skrzynkowa — ościeże, ościeżnica 7 cm, skrzydła z profilem, słupek, ślemię, szprosy, szyba w głębi
    skrzydła; za szybą pokój (materiał okna) albo roleta;
  • rozeta(), girlanda(): ornament sztukatorski fryzów i tympanonów (relief kilka cm).

Przekrój gzymsu: lista kroków od dołu przy ścianie (w = 0) na zewnątrz i w górę: ("poz", d) — w poziomie o d, ("pion", h) — w
górę, ("wkleska", h, d) — ćwierć łuku wklęsłego, ("wypukla", h, d) — wypukłego, ("kima", h, d) — wklęsła + wypukła,
("wroc",) — górą z powrotem do ściany (spadek 1:12 od lica, woda spływa na zewnątrz). Wymiary w metrach.
"""
import math

import numpy as np
import shapely
from shapely.geometry import Point, Polygon, box

from kit import UP, nrm


# ---------------------------------------------------------------- przekroje
def przekroj(kroki, n_luk=5):
    """Kroki -> punkty (w, v) od (0, 0) do powrotu na ścianę."""
    w, v = 0.0, 0.0; pts = [(w, v)]
    for k in kroki:
        typ = k[0]
        if typ == "poz": w += k[1]; pts.append((w, v))
        elif typ == "pion": v += k[1]; pts.append((w, v))
        elif typ in ("wkleska", "wypukla"):
            h, d = k[1], k[2]
            for i in range(1, n_luk + 1):
                t = math.pi / 2 * i / n_luk
                if typ == "wkleska": pts.append((w + d - d * math.cos(t), v + h * math.sin(t)))
                else: pts.append((w + d * math.sin(t), v + h - h * math.cos(t)))
            w += d; v += h
        elif typ == "kima":                                             # cyma recta: wklęsła u dołu, wypukła u góry
            h, d = k[1], k[2]
            for i in range(1, n_luk + 1):
                t = math.pi / 2 * i / n_luk; pts.append((w + d / 2 - d / 2 * math.cos(t), v + h / 2 * math.sin(t)))
            w += d / 2; v += h / 2
            for i in range(1, n_luk + 1):
                t = math.pi / 2 * i / n_luk; pts.append((w + d / 2 * math.sin(t), v + h / 2 - h / 2 * math.cos(t)))
            w += d / 2; v += h / 2
        elif typ == "wroc":
            pts.append((0.0, v + w / 12)); w = 0.0
        else:
            raise ValueError(typ)
    if pts[-1][0] > 1e-6: pts.append((0.0, v))
    return pts


def skala(kroki, sv, sw):
    out = []
    for k in kroki:
        if k[0] == "poz": out.append(("poz", k[1] * sw))
        elif k[0] == "pion": out.append(("pion", k[1] * sv))
        elif k[0] in ("wkleska", "wypukla", "kima"): out.append((k[0], k[1] * sv, k[2] * sw))
        else: out.append(k)
    return out


def wymiar(kroki):
    p = przekroj(kroki); return max(v for _, v in p), max(w for w, _ in p)


# Gotowe przekroje (wysokość × wysięg w komentarzu); proporcje klasycznych gzymsów kamienic z ok. 1890 r.
GZ_KORONUJACY = [("poz", .03), ("pion", .03), ("wkleska", .07, .08), ("poz", .015), ("pion", .025), ("wypukla", .045, .045),
                 ("poz", .14), ("pion", .085), ("poz", .015), ("kima", .065, .06), ("pion", .02), ("wroc",)]       # .34 × .39
GZ_KORDON = [("poz", .02), ("pion", .03), ("wkleska", .035, .035), ("pion", .05), ("poz", .01), ("wypukla", .025, .02),
             ("wroc",)]                                                                                            # .14 × .085
GZ_NADOKIENNY = [("poz", .015), ("pion", .02), ("wkleska", .045, .045), ("pion", .05), ("poz", .012), ("kima", .055, .05),
                 ("pion", .015), ("wroc",)]                                                                        # .19 × .12
GZ_FRYZU = [("poz", .02), ("pion", .025), ("wypukla", .035, .035), ("wkleska", .05, .06), ("pion", .06), ("poz", .012),
            ("kima", .045, .045), ("pion", .015), ("wroc",)]                                                       # .23 × .17
PARAPET = [("poz", .045), ("pion", .02), ("wypukla", .03, .025), ("pion", .035), ("wroc",)]                       # .09 × .07
LISTWA = [("poz", .01), ("wypukla", .025, .02), ("pion", .01), ("wroc",)]                                          # .045 × .03
# lekki gzyms nadokienny dla setek kamienic ogólnych (n_luk=1: wklęska jako faza) — ok. 26 trójkątów z zaślepkami
GZ_NADOKIENNY_LEKKI = [("poz", .015), ("pion", .03), ("wkleska", .04, .05), ("pion", .045), ("poz", .012), ("pion", .02), ("wroc",)]  # .135 × .077


# ---------------------------------------------------------------- wyciąganie przekroju
def _normalne_2d(pts):
    """Normalne odcinków w (w, v): na zewnątrz bryły (bryła między ścieżką a ścianą — po lewej stronie kierunku)."""
    ns = []
    for (w0, v0), (w1, v1) in zip(pts, pts[1:]):
        dw, dv = w1 - w0, v1 - v0; L = math.hypot(dw, dv)
        ns.append((dv / L, -dw / L) if L > 1e-9 else (0.0, 0.0))
    return ns


def _pas(S, g, mat, P0, P1, sek, n3, t3, s_uv, u_uv, gladko=40.0):
    """Wstęga przekroju: P0[i], P1[i] — punkty 3D przekroju na obu końcach; n3[i] — normalne odcinków (3D)."""
    m = len(sek) - 1
    for i in range(m):
        if np.linalg.norm(sek[i + 1] - sek[i]) < 1e-7: continue
        na = nb = n3[i]
        if i > 0 and math.degrees(math.acos(np.clip(np.dot(n3[i], n3[i - 1]), -1, 1))) < gladko: na = nrm(n3[i] + n3[i - 1])
        if i < m - 1 and math.degrees(math.acos(np.clip(np.dot(n3[i], n3[i + 1]), -1, 1))) < gladko: nb = nrm(n3[i] + n3[i + 1])
        p = [P0[i], P1[i], P1[i + 1], P0[i + 1]]
        uv = [(u_uv[0], s_uv[i]), (u_uv[1], s_uv[i]), (u_uv[1], s_uv[i + 1]), (u_uv[0], s_uv[i + 1])]
        idx = [0, 1, 2, 0, 2, 3]
        if np.dot(np.cross(p[1] - p[0], p[3] - p[0]), n3[i]) < 0: idx = [0, 2, 1, 0, 3, 2]
        S.tri_list(g, mat, p, [na, na, nb, nb], t3, uv, None, idx)


def _zaslepka(S, g, mat, pkt3, n, t):
    """Płaski wielokąt (punkty 3D w jednej płaszczyźnie) z normalną n."""
    o = pkt3[0]; e1 = nrm(t - n * np.dot(t, n)); e2 = np.cross(n, e1)
    q = Polygon([(float(np.dot(p - o, e1)), float(np.dot(p - o, e2))) for p in pkt3]).buffer(0)
    for part in ([q] if q.geom_type == "Polygon" else list(getattr(q, "geoms", []))):
        if part.is_empty or part.area < 1e-6: continue
        for tr in shapely.constrained_delaunay_triangles(part).geoms:
            c = list(tr.exterior.coords)[:3]; p = [o + e1 * a + e2 * b for a, b in c]
            idx = [0, 1, 2] if np.dot(np.cross(p[1] - p[0], p[2] - p[0]), n) > 0 else [0, 2, 1]
            S.tri_list(g, mat, p, n, e1, c, None, idx)


def profil(F, mat, A, B, kroki, gora=None, w0=0.0, koniec_a=None, koniec_b=None, g=None, n_luk=5):
    """Gzyms o przekroju `kroki` wzdłuż odcinka A→B na licu F (A, B = (u, v)). gora — kierunek „w górę” przekroju w
    płaszczyźnie lica (domyślnie prostopadły do A→B, ku górze). Końce: None — zaślepka; ("naroze", +1/-1) — ucięcie 45° na
    narożu wypukłym (koniec wydłużony o wysięg: punkt przekroju przesunięty wzdłuż o ±w); ("ciecie", (cu, cv)) — ucięcie
    w płaszczyźnie lica wzdłuż kierunku (cu, cv) przez punkt końca (bez zaślepki: styka się z drugim gzymsem)."""
    S, g = F.S, (g or F.g)
    A = np.asarray(A, float); B = np.asarray(B, float); e = nrm(B - A)
    gora = np.array([-e[1], e[0]]) if gora is None else nrm(np.asarray(gora, float))
    pts = przekroj(kroki, n_luk); sek = np.array(pts)
    ns2 = _normalne_2d(pts)
    e3 = F.t * e[0] + UP * e[1]; g3 = F.t * gora[0] + UP * gora[1]
    n3 = [nrm(F.n * nw + g3 * nv) if (nw or nv) else F.n for nw, nv in ns2]
    s_uv = [0.0]
    for (w0_, v0_), (w1_, v1_) in zip(pts, pts[1:]): s_uv.append(s_uv[-1] + math.hypot(w1_ - w0_, v1_ - v0_))

    def koniec(E, spec, znak):
        out = []
        for w, s in pts:
            lam = 0.0
            if spec and spec[0] == "naroze": lam = znak * w
            elif spec and spec[0] == "ciecie":
                c = nrm(np.asarray(spec[1], float)); cr = e[0] * c[1] - e[1] * c[0]
                lam = -s * (gora[0] * c[1] - gora[1] * c[0]) / cr if abs(cr) > 1e-6 else 0.0
            uu, vv = E + e * lam + gora * s
            out.append(F.P(uu, vv, w0 + w))
        return out

    P0 = koniec(A, koniec_a, -1.0); P1 = koniec(B, koniec_b, +1.0)
    L = float(np.linalg.norm(B - A))
    _pas(S, g, mat, P0, P1, sek, n3, e3, s_uv, (float(np.dot(A, e)), float(np.dot(A, e)) + L))
    if koniec_a is None: _zaslepka(S, g, mat, P0, -e3, F.n)
    if koniec_b is None: _zaslepka(S, g, mat, P1, e3, F.n)
    return max(v for _, v in pts), max(w for w, _ in pts)


def gzyms(F, mat, u0, u1, v, kroki, w0=0.0, naroza=(False, False), g=None, n_luk=5):
    """Gzyms poziomy od u0 do u1 na wysokości v (spód); naroza — końce ucięte 45° na narożach wypukłych budynku;
    n_luk — odcinki na ćwierć łuku (kamienice ogólne: 2, żeby setki gzymsów nie ważyły za dużo)."""
    return profil(F, mat, (u0, v), (u1, v), kroki, (0.0, 1.0), w0, ("naroze", 1) if naroza[0] else None,
                  ("naroze", 1) if naroza[1] else None, g=g, n_luk=n_luk)


class LicoProste:
    """Minimalne lico dla profil()/gzyms() w kodzie bez klasy Lico (ogolny.py): P(u, v, w) = a + t·u + UP·v + n·w."""
    def __init__(self, S, g, a, t, n, L):
        self.S, self.g, self.o, self.t, self.n, self.L = S, g, np.asarray(a, float), np.asarray(t, float), np.asarray(n, float), L

    def P(self, u, v, w=0.0):
        return self.o + self.t * u + UP * v + self.n * w


# ---------------------------------------------------------------- naczółek
def naczolek(F, mat, u, v, szer, h, kroki=GZ_NADOKIENNY, w0=0.0, tympanon=None, kroki_skos=None, n_luk=5):
    """Naczółek trójkątny: gzyms poziomy (spód na v, szerokość szer), nad nim dwa gzymsy skośne do wierzchołka v_góra + h
    (v_góra = wierzch gzymsu poziomego), tympanon (trójkąt w płaszczyźnie w0 + 1 cm) — materiał tympanon (domyślnie mat)."""
    hp, dp = wymiar(kroki)
    gzyms(F, mat, u - szer / 2, u + szer / 2, v, kroki, w0, n_luk=n_luk)
    ks = kroki_skos or kroki
    hs, ds = wymiar(ks)
    v0 = v + hp
    A, C, B = (u - szer / 2, v0), (u, v0 + h), (u + szer / 2, v0)
    # skośne: przekrój „w górę” prostopadle do skosu, końce: przy gzymsie poziomym — cięcie poziome, w wierzchołku — pion
    profil(F, mat, A, C, ks, None, w0, ("ciecie", (1.0, 0.0)), ("ciecie", (0.0, 1.0)), n_luk=n_luk)
    profil(F, mat, C, B, ks, None, w0, ("ciecie", (0.0, 1.0)), ("ciecie", (1.0, 0.0)), n_luk=n_luk)
    # tympanon: trójkąt pod skośnymi, cofnięty względem ich lica
    k = hs / math.cos(math.atan2(h, szer / 2))
    if F.__class__.__name__ == "LicoProste": return v0 + h + hs        # bez tympanonu (kamienice ogólne: ściana za nim)
    tri = Polygon([(A[0] + k * 1.2, v0), (B[0] - k * 1.2, v0), (u, v0 + h - k)])
    if tri.is_valid and tri.area > 1e-3: F.relief(tympanon or mat, tri, .012, w0=w0)
    return v0 + h + hs


# ---------------------------------------------------------------- konsola (woluta)
def konsola(F, mat, u, v_gora, h=.32, d=.13, szer=.12, w0=0.0):
    """Wspornik wolutowy: przekrój boczny — u góry wysięg d, łuk w dół do 0,3 d, mały zawinięty ślimak u dołu; wyciągnięty
    na szerokość szer wzdłuż lica (u ± szer/2)."""
    S, g = F.S, F.g
    prof = [(0.0, 0.0), (d, 0.0)]
    for i in range(1, 9):                                              # S: wypukłe u góry, wklęsłe niżej
        t = i / 8; prof.append((d - (d * .62) * (1 - math.cos(math.pi * t)) / 2, -h * .78 * t))
    cx, cy, r = d * .38 * 1.0 + .0, -h * .87, h * .1
    for i in range(0, 10):                                             # ślimak u dołu
        a = math.pi * .5 - 2 * math.pi * .9 * i / 9
        prof.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    prof += [(.0, -h), (0.0, 0.0)]
    q = Polygon(prof).buffer(0)
    if q.geom_type != "Polygon": q = max(q.geoms, key=lambda p: p.area)
    from shapely.geometry.polygon import orient
    ring = list(orient(q, 1.0).exterior.coords)
    for strona, uu in ((-1, u - szer / 2), (1, u + szer / 2)):        # boki (płaskie)
        _zaslepka(S, g, mat, [F.P(uu, v_gora + y, w0 + x) for x, y in ring[:-1]], F.t * strona, F.n)
    for (x0, y0), (x1, y1) in zip(ring, ring[1:]):                     # obwód: normalna na zewnątrz (CCW → prawa strona)
        if math.hypot(x1 - x0, y1 - y0) < 1e-6: continue
        a, b = F.P(u - szer / 2, v_gora + y0, w0 + x0), F.P(u - szer / 2, v_gora + y1, w0 + x1)
        S.quad(g, mat, a, b, b + F.t * szer, a + F.t * szer, kier=nrm(F.n * (y1 - y0) - UP * (x1 - x0)))


# ---------------------------------------------------------------- pilaster z głowicą
def lisc(S, g, mat, F, u, v0, wys, szer, w0, wysiegu=.05, seg=4):
    """Liść akantu: wstęga z 4 odcinków, rozchylająca się od lica ku górze i przewieszona na końcu."""
    for i in range(seg):
        t0, t1 = i / seg, (i + 1) / seg
        f = lambda t: (wysiegu * math.sin(t * math.pi * .62) ** 1.3, szer * (1 - .55 * t) / 2)
        (w_a, s_a), (w_b, s_b) = f(t0), f(t1)
        p = [F.P(u - s_a, v0 + wys * t0, w0 + w_a), F.P(u + s_a, v0 + wys * t0, w0 + w_a),
             F.P(u + s_b, v0 + wys * t1, w0 + w_b), F.P(u - s_b, v0 + wys * t1, w0 + w_b)]
        S.quad(g, mat, *p, kier=nrm(F.n - UP * .3 * (i - 1)))


def pilaster(F, mat, u, v0, v1, szer=.45, d=.08, w0=0.0, mat_glowicy=None, glowica="koryncka", baza=True):
    """Pilaster: trzon (relief d), baza (cokolik + wałek), głowica: „koryncka” (astragal, kosz z dwoma rzędami liści, woluty,
    abakus z gzymsikiem) wysokości ok. 0,9 × szer albo „prosta” (listwa + płyta). Zwraca wysokość wierzchu głowicy."""
    mg = mat_glowicy or mat
    hg = .9 * szer if glowica == "koryncka" else .16
    v_tr0 = v0 + (.16 if baza else 0.0)
    F.relief(mat, box(u - szer / 2, v_tr0, u + szer / 2, v1 - hg), d, w0=w0)
    if baza:
        F.relief(mat, box(u - szer / 2 - .03, v0, u + szer / 2 + .03, v0 + .1), d + .03, w0=w0)
        gzyms(F, mat, u - szer / 2 - .015, u + szer / 2 + .015, v0 + .1, [("poz", .0), ("wypukla", .03, .02), ("pion", .03), ("wroc",)], w0 + d)
    vg = v1 - hg
    if glowica != "koryncka":
        gzyms(F, mg, u - szer / 2 - .02, u + szer / 2 + .02, vg, LISTWA, w0 + d)
        F.relief(mg, box(u - szer / 2 - .03, vg + .045, u + szer / 2 + .03, v1), d + .03, w0=w0)
        return v1
    S, g = F.S, F.g
    # astragal (wałek), kosz (lekko rozszerzony), liście w dwóch rzędach, woluty, abakus
    gzyms(F, mg, u - szer / 2, u + szer / 2, vg, [("wypukla", .02, .02), ("wkleska", .02, .0), ("wroc",)], w0 + d)
    F.relief(mg, Polygon([(u - szer / 2, vg + .04), (u + szer / 2, vg + .04), (u + szer / 2 + .04, v1 - .08), (u - szer / 2 - .04, v1 - .08)]), d + .005, w0=w0)
    wl = hg * .42
    for k in range(3):                                                  # dolny rząd: 3 liście
        lisc(S, g, mg, F, u + (k - 1) * szer * .33, vg + .04, wl, szer * .34, w0 + d + .005, .045)
    for k in range(2):                                                  # górny rząd: 2 liście między dolnymi
        lisc(S, g, mg, F, u + (k - .5) * szer * .33, vg + .04 + wl * .55, wl, szer * .34, w0 + d + .005, .055)
    for s in (-1, 1):                                                   # woluty w narożach
        c = F.P(u + s * (szer / 2 + .01), v1 - .13, w0 + d + .035)
        S.rura(g, mg, c - F.n * .035, c + F.n * .035, .045, seg=10)
        _zaslepka(S, g, mg, [c + F.n * .035 + (F.t * math.cos(a) + UP * math.sin(a)) * .045 for a in np.linspace(0, 2 * math.pi, 11)[:-1]], F.n, F.t)
    gzyms(F, mg, u - szer / 2 - .06, u + szer / 2 + .06, v1 - .08, [("poz", .01), ("wkleska", .03, .025), ("pion", .05), ("wroc",)], w0 + d - .005)
    return v1


# ---------------------------------------------------------------- ornament
def rozeta(F, mat, u, v, r=.07, w0=0.0, d=.035, platki=8):
    """Rozeta sztukatorska: talerzyk, płatki (wypukłe kliny) i guz w środku."""
    S, g = F.S, F.g
    F.relief(mat, Point(u, v).buffer(r, 12), d * .35, w0=w0)
    for k in range(platki):
        a = 2 * math.pi * k / platki
        c = F.P(u + .55 * r * math.cos(a), v + .55 * r * math.sin(a), w0 + d * .35)
        S.rura(g, mat, c, c + F.n * d * .4, r * .3, seg=6)
    S.rura(g, mat, F.P(u, v, w0 + d * .35), F.P(u, v, w0 + d), r * .28, seg=8)
    _zaslepka(S, g, mat, [F.P(u + r * .28 * math.cos(a), v + r * .28 * math.sin(a), w0 + d) for a in np.linspace(0, 2 * math.pi, 9)[:-1]], F.n, F.t)


def girlanda(F, mat, u0, u1, v, zwis=.12, w0=0.0, r=.028, n=9):
    """Girlanda (festo): łuk z kulek od u0 do u1 zwisający o zwis, kokardki (rozety) na końcach."""
    S, g = F.S, F.g
    for i in range(n):
        t = (i + .5) / n; uu = u0 + (u1 - u0) * t; vv = v - zwis * math.sin(math.pi * t)
        rr = r * (1.0 + .45 * math.sin(math.pi * t))
        c = F.P(uu, vv, w0)
        S.rura(g, mat, c, c + F.n * rr * 1.1, rr, seg=6)
        _zaslepka(S, g, mat, [c + F.n * rr * 1.1 + (F.t * math.cos(a) + UP * math.sin(a)) * rr for a in np.linspace(0, 2 * math.pi, 7)[:-1]], F.n, F.t)


# ---------------------------------------------------------------- okno skrzynkowe
def _rama_pas(F, mat, q, w_ramy, w0, d, slupki=(), rygle=(), g=None):
    """Ramka (ościeżnica / skrzydło) o szerokości w_ramy i grubości d, lico ramy na w0 (w > 0 przed licem ściany)."""
    pas = q.difference(q.buffer(-w_ramy, join_style=2))
    u0, v0, u1, v1 = q.bounds
    for u in slupki: pas = pas.union(box(u - w_ramy / 2, v0, u + w_ramy / 2, v1))
    for v in rygle: pas = pas.union(box(u0, v - w_ramy / 2, u1, v + w_ramy / 2))
    F.relief(mat, pas.intersection(q), d, w0=w0 - d)


def szyba(F, q, d, k_nr, mat, ref=None):
    """Szyba w kształcie q cofnięta o d za lico; UV2 pokoju (część całkowita = numer pokoju) liczone od prostokąta ref (całe
    okno) — wszystkie skrzydła jednego okna patrzą w ten sam pokój."""
    S, g = F.S, F.g
    u0, v0, u1, v1 = (ref or q).bounds
    for tr in shapely.constrained_delaunay_triangles(q).geoms:
        c = list(tr.exterior.coords)[:3]; p = [F.P(u, v, -d) for u, v in c]
        idx = [0, 1, 2] if np.dot(np.cross(p[1] - p[0], p[2] - p[0]), F.n) > 0 else [0, 2, 1]
        S.tri_list(g, mat, p, F.n, F.t, [(u, v) for u, v in c],
                   [((u - u0) / max(u1 - u0, .5) * .8 + .1 + k_nr, (v - v0) / max(v1 - v0, .5)) for u, v in c], idx)


def okno(F, q, k_nr, mat_ramy="pcv", mat_osc="opaska", gl=.16, slupek=True, slemie=.3, szprosy=(), wnetrze="okno",
         roleta=None, mat_szyby="szyba_okna"):
    """Okno skrzynkowe w otworze q (prostokąt): ościeże głębokości gl, ościeżnica 7 cm, skrzydła 6 cm z profilem 3 cm,
    słupek, ślemię na v1 − slemie·wysokości (górne doświetla), szprosy (wysokości v) w dolnych skrzydłach; szyba w głębi
    skrzydła. wnetrze="okno": pokój za szybą (shader okien), roleta=mat: zaciągnięta roleta tuż za szybą (szyba przezroczysta).
    Zwraca następny numer pokoju."""
    F.osciez(mat_osc, q, gl)
    u0, v0, u1, v1 = q.bounds
    us = (u0 + u1) / 2; vs = v1 - (v1 - v0) * slemie if slemie else None
    # ościeżnica: 7 cm, 6 cm grubości, lico ramy 2 cm za licem ściany - gl
    w_lic = -gl + .07
    _rama_pas(F, mat_ramy, q, .07, w_lic, .06)
    # skrzydła: dolne lewe, dolne prawe, górne (dwa doświetla)
    wn = q.buffer(-.07, join_style=2)
    wu0, wv0, wu1, wv1 = wn.bounds
    skrzydla = []
    if slupek and vs:
        skrzydla += [box(wu0, wv0, us - .03, vs - .03), box(us + .03, wv0, wu1, vs - .03), box(wu0, vs + .03, us - .03, wv1), box(us + .03, vs + .03, wu1, wv1)]
        F.relief(mat_ramy, box(us - .035, wv0, us + .035, wv1), .07, w0=w_lic - .07)          # słupek
        F.relief(mat_ramy, box(wu0, vs - .035, wu1, vs + .035), .07, w0=w_lic - .07)          # ślemię
    elif slupek:
        skrzydla += [box(wu0, wv0, us - .03, wv1), box(us + .03, wv0, wu1, wv1)]
        F.relief(mat_ramy, box(us - .035, wv0, us + .035, wv1), .07, w0=w_lic - .07)
    else:
        skrzydla += [wn]
    d_sz = gl - .07 + .045                                             # szyba: 4,5 cm w głębi od lica ościeżnicy
    for i, s in enumerate(skrzydla):
        sz = [v for v in szprosy if s.bounds[1] + .1 < v < s.bounds[3] - .1]
        _rama_pas(F, mat_ramy, s, .055, w_lic - .01, .045, rygle=())
        if sz:
            for v in sz: F.relief(mat_ramy, box(s.bounds[0], v - .018, s.bounds[2], v + .018), .025, w0=w_lic - .035)
        szk = s.buffer(-.05, join_style=2)
        if roleta:
            szyba(F, szk, d_sz, k_nr, mat_szyby, q)
            szyba(F, szk.buffer(.04, join_style=2), d_sz + .03, k_nr, roleta, q)
        else:
            szyba(F, szk, d_sz, k_nr, wnetrze, q)
    return k_nr + 1
