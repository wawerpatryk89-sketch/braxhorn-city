"""MIASTO R1 — wyposażenie ulicy przy skrzyżowaniu Długiej, Podwala i pl. Kościeleckich ze zdjęć (9.12.2026).

Właściciel 17:01 na renderze z IMG_3103: „Naprawdę tyle czasu robiłeś i nic nie zrobiłeś… dodaj sobie na drodze…”, „Analizuj
pracę i ustalaj sobie, co masz zrobić”. Na zdjęciach IMG_3098/3103 ta część ulicy jest pełna: czarne żeliwne słupki wzdłuż
krawędzi chodnika i parkingu, stojak rowerowy z rurek, kosz na śmieci, słup ze znakami (zakaz skrętu w lewo, jednokierunkowa),
czarne ogrodzenie z prętów wokół parkingu przy Podwalu. Położenia: rzut punktów zdjęcia na jezdnię z pozy kamery
(work/drogi/rzut.py — ta sama poza co w pomiarze Podwala 15), linie słupków i ogrodzeń wzdłuż krawędzi parkingów OSM.
Bez aut (zasada: Claude nie robi samochodów) i bez hulajnóg z logo.
"""
import numpy as np
from shapely.geometry import LineString, Point

# 18:07 (właściciel: „słupki stoją rozjebane, byle gdzie”): słupki w równym rzędzie wzdłuż krawężnika placyku przed
# parkingiem (na IMG_3103/3104 stoją przy krawędzi jezdni co ok. 1,8 m), 0,45 m od krawężnika, nie przy domach
# i nie od strony parkingu (tam stojaki i płot); dawne punkty z rzutu zdjęcia i rząd wzdłuż parkingu usunięte
# placyk przed parkingiem i chodnik przy nowym budynku (bez chodnika przy Długiej 76 i trójkąta zieleni na południu)
STREFA_SLUPKOW = ((-30.0, -413.5), (-2.0, -413.5), (-2.0, -421.0), (-11.0, -421.0), (-15.0, -427.5), (-26.0, -427.5), (-30.0, -421.0))
KROK_SLUPKOW = 1.8
KOSZ = (-25.16, -420.03)
STOJAK = ((-18.85, -420.3), (-15.0, -421.3))                 # rząd 5 pałąków (na zdjęciu dalej poza kadrem)
ZNAK_KIER = (.74, -.67)                                       # lico znaków: ku narożnikowi pl. Kościeleckich
ZNAK = (-29.2, -415.6)                                        # słup ze znakami przy narożniku Podwala 15 (IMG_3103, 3098)
# krawędzie parkingów (OSM) z rzędem słupków / ogrodzeniem
PARKING_PODWALE_PLOT = [(-52.1, -396.4), (-55.4, -408.1), (-67.4, -404.7)]   # w216952914 od placyku: płot z prętów (IMG_3098)


def _slupek(S, up, x, z, y=.12):
    p = np.array([x, y, z])
    S.rura("slupki", "latarnia_czarna", p, p + up * .82, .055, seg=8)
    S.rura("slupki", "latarnia_czarna", p + up * .82, p + up * .9, .075, seg=8)
    S.rura("slupki", "latarnia_czarna", p + up * .9, p + up * .97, .04, seg=6, kapsle=True)


def slupki_krawedz(CHOD, bud=None):
    """Punkty słupków: linia 0,45 m od krawężnika placyku (brzeg chodnika w strefie), co KROK_SLUPKOW, bez odcinków
    przy domach (1,6 m) i krótszych niż 2 m."""
    from shapely.geometry import Polygon
    Z = Polygon(STREFA_SLUPKOW)
    C = CHOD.intersection(Z.buffer(3.0))
    lin = C.buffer(-.45, join_style=2).boundary.intersection(Z)
    if bud is not None and not bud.is_empty: lin = lin.difference(bud.buffer(1.6 + .45))
    pts = []
    for g in getattr(lin, "geoms", [lin]):
        if g.geom_type != "LineString" or g.length < 2.0: continue
        n = max(1, int(g.length // KROK_SLUPKOW)); kr = g.length / n
        for i in range(n + 1):
            x, z = g.interpolate(i * kr).coords[0]
            if all(np.hypot(x - a, z - b) > 1.2 for a, b in pts): pts.append((round(x, 2), round(z, 2)))
    return pts


def wyposazenie(S, CHOD, bud=None):
    """Bryły do siatki detali (poziom chodnika +0,12; na jezdni/parkingu 0). Zwraca (liczba elementów, punkty słupków)."""
    from kit import UP
    up = np.array(UP, float); n = 0
    def y_(x, z): return .12 if CHOD.contains(Point(x, z)) else 0.0
    sl = slupki_krawedz(CHOD, bud)
    for x, z in sl: _slupek(S, up, x, z, y_(x, z)); n += 1
    x, z = KOSZ; p = np.array([x, y_(x, z), z])                               # kosz: czarny walec z daszkiem
    S.rura("detale", "latarnia_czarna", p, p + up * .85, .22, seg=12); S.rura("detale", "latarnia_czarna", p + up * .85, p + up * .92, .25, seg=12, kapsle=True); n += 1
    (x0, z0), (x1, z1) = STOJAK; a = np.array([x0, 0., z0]); b = np.array([x1, 0., z1]); L = float(np.linalg.norm(b - a)); t = (b - a) / L
    nn = np.cross(up, t)
    for k in range(5):                                                         # pałąki „U” z rurki 5 cm, co 0,8 m, w poprzek rzędu
        c = a + t * (k * L / 4); c[1] = y_(c[0], c[2])
        e0, e1 = c - nn * .35, c + nn * .35
        S.rura("detale", "latarnia_czarna", e0, e0 + up * .8, .025, seg=6); S.rura("detale", "latarnia_czarna", e1, e1 + up * .8, .025, seg=6)
        S.rura("detale", "latarnia_czarna", e0 + up * .8, e1 + up * .8, .025, seg=6); n += 1
    x, z = ZNAK; p = np.array([x, y_(x, z), z])                               # słup ze znakami B-21 (zakaz skrętu w lewo) i D-3
    S.rura("detale", "latarnia_czarna", p, p + up * 3.0, .03, seg=8)
    # tarcze zwrócone ku pl. Kościeleckich (na IMG_3104 widać lico znaków z punktu przy Długiej 76)
    nz = np.array([ZNAK_KIER[0], 0., ZNAK_KIER[1]]); nz /= np.linalg.norm(nz); pr = np.cross(nz, up)
    def tabl(mat, c, sx, sy):
        a, b, cc, d = c - pr * sx - up * sy, c + pr * sx - up * sy, c + pr * sx + up * sy, c - pr * sx + up * sy
        S.quad("detale", mat, a, b, cc, d, uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], kier=nz)
        S.quad("detale", "znak_tyl", b - nz * .02, a - nz * .02, d - nz * .02, cc - nz * .02, kier=-nz)
    c0 = p + up * 2.6 + nz * .05
    S.rura("detale", "znak_otok", c0 - nz * .015, c0 + nz * .01, .32, seg=28, kapsle=True)          # B-21: czerwony otok
    S.rura("detale", "znak_b21", c0 + nz * .01, c0 + nz * .016, .255, seg=28, kapsle=True)           # białe pole (pod naklejką)
    tabl("znak_b21", c0 + nz * .02, .18, .18)                                                          # strzałka i skos
    tabl("znak_tabl", p + up * 2.12 + nz * .05, .3, .15)                                               # tabliczka „nie dotyczy rowerów”
    tabl("znak_d3", p + up * 1.62 + nz * .05, .3, .3); n += 1                                          # D-3
    pl = PARKING_PODWALE_PLOT                                                  # płot z prętów 1,1 m, słupki co 2,4 m
    for (x0, z0), (x1, z1) in zip(pl, pl[1:]):
        a = np.array([x0, .0, z0]); b = np.array([x1, .0, z1]); Lp = float(np.linalg.norm(b - a)); t = (b - a) / Lp; nn = np.cross(up, t)
        for v in (.12, 1.05): S.box("ploty", "plot_rama_czarna", a - nn * .02 + up * v, t, up, nn, Lp, .04, .04)
        for k in np.arange(0, Lp, 2.4): S.box("ploty", "plot_rama_czarna", a + t * k - nn * .04 + up * 0, t, up, nn, .08, 1.15, .08)
        for k in np.arange(.06, Lp, .13): S.box("ploty", "plot_rama_czarna", a + t * k - nn * .01 + up * .12, t, up, nn, .018, .93, .018)
        n += 1
    return n, sl
