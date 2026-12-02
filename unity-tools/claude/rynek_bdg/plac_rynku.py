"""MIASTO R1 — nawierzchnia Starego Rynku 1:1 wg zdjęć właściciela (1.12.2026, 20:43, IMG_2743–2752):
„Ten plac był tak samo, ta kostka, żeby tak samo szła i ten środek tak samo i te dróżki”.

Układ (OSM + zdjęcia; przebudowa 2019: „otaczające plac ulice wyłożone kamienną kostką”, „zaznaczony zarys dawnego
ratusza w centralnej części rynku”, „wzdłuż zachodniej pierzei murek z siedziskami”):
  - jezdnia dookoła płyty (OSM w923208229, ok. 5,5 m): kostka rzędowa granitowa, od strony chodników granitowy
    krawężnik i pas drobnej jasnej kostki (IMG_2750–2751);
  - płyta (OSM w923208220): od krawędzi pas długich jasnych płyt (1,8 m), ciemna rama z drobnej kostki (1,2 m),
    w środku duże jasne płyty i brązowy zarys dawnego ratusza (IMG_2743, 2745–2747), metalowa tablica w ramie (IMG_2749);
  - chodniki i strefy przed pierzejami (OSM w923208222, w923208224, w923208225, w923208221, w923208226, w923208227
    i pas przed pierzeją południową): szare płyty granitowe.
Funkcja zwraca listę (materiał, wielokąt) rozłącznych nawierzchni — rynek.teren() wycina je z płyty/chodników/trawy.
"""
import math

import numpy as np
from shapely.geometry import Point, Polygon, LineString, box
from shapely.ops import unary_union
from shapely import affinity

from kit import UP, nrm

PIERSCIEN = "w923208229"
PLYTA = "w923208220"
STREFY = ("w923208222", "w923208224", "w923208225", "w923208221", "w923208226", "w923208227")
PAS_JASNY, PAS_CIEMNY = 1.8, 1.2


def _czesci(q):
    if q is None or q.is_empty: return []
    if q.geom_type == "Polygon": return [q]
    return [p for p in getattr(q, "geoms", []) if p.geom_type == "Polygon" and not p.is_empty]


def osie_plyty(P):
    """Środek i kierunki osi płyty (najmniejszy obrócony prostokąt): (c, e_dl, e_kr, dl, kr)."""
    R = list(P.minimum_rotated_rectangle.exterior.coords)[:4]
    e0 = np.array(R[1]) - np.array(R[0]); e1 = np.array(R[2]) - np.array(R[1])
    if np.linalg.norm(e0) < np.linalg.norm(e1): e0, e1 = e1, e0
    c = np.array(P.minimum_rotated_rectangle.centroid.coords[0])
    return c, e0 / np.linalg.norm(e0), e1 / np.linalg.norm(e1), float(np.linalg.norm(e0)), float(np.linalg.norm(e1))


def zarys_ratusza(P):
    """Brązowy zarys dawnego ratusza w środku płyty (IMG_2743, 2745–2747): pas 2,4 m po obwodzie prostokąta 24 × 16 m
    z uskokiem (wieża) w narożniku — kształt schodkowy jak na zdjęciach."""
    c, a, b, dl, kr = osie_plyty(P)
    def pr(u0, v0, u1, v1):
        pts = [c + a * u + b * v for u, v in ((u0, v0), (u1, v0), (u1, v1), (u0, v1))]
        return Polygon([tuple(p) for p in pts])
    zew = unary_union([pr(-12, -8, 12, 8), pr(6, 8, 12, 12.5)])
    wew = unary_union([pr(-9.6, -5.6, 9.6, 5.6), pr(8.4, 5.6, 9.6, 10.1)])
    return zew.difference(wew).intersection(P.buffer(-(PAS_JASNY + PAS_CIEMNY + 1.5)))


def nawierzchnie(d, zajete, dodatkowe=()):
    """d: dane rynku (ulice z obszarami OSM), zajete: wielokąt już zajętych nawierzchni i budynków.
    Zwraca (lista (mat, Polygon), detale [(rodzaj, x, z, kier)])."""
    A = {u["osm"]: Polygon(u["linia"]).buffer(0) for u in d["ulice"] if u.get("obszar") and len(u["linia"]) > 3}
    if PLYTA not in A or PIERSCIEN not in A: return [], []
    out = []; taken = zajete
    def dodaj(mat, q, min_pole=.3):
        nonlocal taken
        q = q.difference(taken)
        for part in _czesci(q.buffer(0)):
            if part.area >= min_pole: out.append((mat, part))
        taken = taken.union(q)
    plyta, ring = A[PLYTA], A[PIERSCIEN].difference(A[PLYTA])
    # jezdnia: krawężnik i pas jasnej kostki po stronie chodników (nie przy płycie)
    zew = ring.exterior if ring.geom_type == "Polygon" else None
    chodniki = unary_union([A[k] for k in STREFY if k in A] + list(dodatkowe)).buffer(.05)
    kraw = ring.buffer(.25, join_style=2).difference(ring).difference(plyta.buffer(.3)).intersection(chodniki)
    pas_k = ring.buffer(.75, join_style=2).difference(ring.buffer(.25, join_style=2)).difference(plyta.buffer(.3)).intersection(chodniki)
    dodaj("rynek_bruk", ring)
    dodaj("krawoznik", kraw)
    dodaj("rynek_kostka_jasna", pas_k)
    # płyta: pas jasny, rama ciemna, środek z zarysem ratusza
    w1 = plyta.buffer(-PAS_JASNY, join_style=2); w2 = plyta.buffer(-(PAS_JASNY + PAS_CIEMNY), join_style=2)
    dodaj("rynek_pas_jasny", plyta.difference(w1))
    dodaj("pw_kostka_pas", w1.difference(w2))
    dodaj("rynek_braz", zarys_ratusza(plyta))
    dodaj("rynek_plyty", w2)
    # chodniki i strefy przed pierzejami: szare płyty granitowe
    if "w923208226" in A: dodaj("pz_plyty_ciemne", A["w923208226"].buffer(1.2, join_style=2).difference(plyta.buffer(.3)))   # wokół pomnika (IMG_2770)
    for k in STREFY:
        if k in A: dodaj("pz_plyty", A[k])
    for q in dodatkowe: dodaj("pz_plyty", q)                                   # pas przed pierzeją południową (do jezdni)
    # metalowa tablica w ciemnej ramie (IMG_2749) — po stronie zachodniej, w połowie
    det = []
    c, a, b, dl, kr = osie_plyty(plyta)
    p = Point(*(c - a * (dl / 2 - PAS_JASNY - PAS_CIEMNY / 2)))
    if plyta.contains(p): det.append(("tablica", p.x, p.y, float(math.atan2(b[1], b[0]))))
    return out, det


def detale(S, det):
    """Tablica pamiątkowa w ramie (płaska metalowa płyta 2,0 × 0,7 m)."""
    for rodz, x, z, kat in det:
        if rodz == "tablica":
            t = np.array([math.cos(kat), 0., math.sin(kat)]); n = np.array([-t[2], 0., t[0]])
            o = np.array([x, .125, z]) - t * 1.0 - n * .35
            S.box("teren_detale", "rynek_metal", o, t, UP, n, 2.0, .015, .7)


# figury właściciela (1.12, 20:57: „tą fontannę i ten posąg […] dokładnie w tych samych miejscach, gdzie stoją”) — modele Tripo
# z paczki szyfrowanej braxhorn-sklep-bydgoszcz-rynek-figury-01 (BraxBydgoszcz.ModeleWlasciciela): [paczka, plik, x, z, kier_x, kier_z]
# kier = (dz, −dx) dla kierunku frontu (dx, dz): pomnik frontem na wschód wzdłuż pierzei północnej (zamyka jej perspektywę,
# ZDMiKP 2018), studzienka „Dzieci bawiące się z gęsią” przed biblioteką frontem ku płycie Rynku.
PACZKA_FIGUR = "bydgoszcz_rynek_figury"
FIGURY = [(PACZKA_FIGUR, "pomnik_walki", -210.1, -227.02, -0.291, -0.957), (PACZKA_FIGUR, "studzienka", -159.74, -303.85, 0.956, -0.290)]
WYSOKOSCI = {"pomnik_walki": 8.0, "studzienka": 3.6}    # m: pomnik ok. 7,5–8 m (z cokołem), studzienka wg IMG_2668
# cokół pomnika (21:15, IMG_2768, 2770): nowy z ciemnego polerowanego granitu — model Tripo bez swojego cokołu (rozmyty
# napis), figura od 1,448 m; wymiary jak cokół modelu (0,546 × 0,464 × 0,181 przy wysokości 8 m)
COKOL = dict(szer=4.37, gleb=3.71, wys=1.448, napis="W HOŁDZIE OFIAROM FASZYZMU 1939-1945")


def pomnik(S, g="rynek_pomnik"):
    """Cokół z napisem na froncie, cokolik cofnięty, posadzka z ciemnych płyt; po lewej tablica na granitowej podstawie,
    po prawej znicz-misa (IMG_2770, 2771). Front = kierunek modelu (+z) z FIGURY."""
    from pierzeja_wsch import Lico
    f = next(x for x in FIGURY if x[1] == "pomnik_walki"); x, z, kx, kz = f[2], f[3], f[4], f[5]
    fr = np.array([-kz, 0., kx]); fr /= np.linalg.norm(fr)              # front (dx, dz) z kier = (dz, −dx)
    r = np.cross(fr, UP); r /= np.linalg.norm(r)                         # w prawo dla patrzącego na front
    c = np.array([x, .12, z]); W, D, H = COKOL["szer"], COKOL["gleb"], COKOL["wys"]
    o = c + fr * D / 2 - r * W / 2                                       # lewy przedni narożnik (patrząc na front)
    S.box(g, "pz_pomnik_granit", o + r * .06 - fr * .06, r, UP, -fr, W - .12, .12, D - .12)
    S.box(g, "pz_pomnik_granit", o + UP * .12, r, UP, -fr, W, H - .12, D)
    F = Lico(S, g, o, r, fr, W)
    F.napis("pz_pomnik_napis", 0, W, .12, H, w=.004)
    # tablica pamiątkowa na podstawie (lewo, przed murkiem) i znicz (prawo)
    t0 = c - r * (W / 2 + 1.6) + fr * (D / 2 - .4)
    S.box(g, "pz_pomnik_granit", t0 - r * .5 - fr * .3, r, UP, fr, 1.0, .45, .6)
    a = t0 - r * .45 + UP * .5 + fr * .1; b = t0 + r * .45 + UP * .5 + fr * .1
    S.quad(g, "rynek_metal", a, b, b + UP * .35 - fr * .45, a + UP * .35 - fr * .45, kier=nrm(fr + UP * 1.2))
    m0 = c + r * (W / 2 + 1.5) + fr * (D / 2 - .6)
    S.rura(g, "latarnia_czarna", m0, m0 + UP * .45, .12, seg=10)
    S.rura(g, "latarnia_czarna", m0 + UP * .45, m0 + UP * .62, .55, seg=16)
    return Polygon([tuple((c + fr * D / 2 * a_ + r * W / 2 * b_)[[0, 2]]) for a_, b_ in ((1, 1), (1, -1), (-1, -1), (-1, 1))])

