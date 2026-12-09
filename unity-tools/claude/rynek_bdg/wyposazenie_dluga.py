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

# punkty z IMG_3103 (rzut na jezdnię): słupki przy parkingu pl. Kościeleckich, kosz, stojak rowerowy
SLUPKI_3103 = [(-23.16, -421.82), (-21.96, -422.42), (-19.79, -421.09), (-18.81, -420.35), (-19.9, -421.81), (-25.13, -420.78)]
KOSZ = (-25.16, -420.03)
STOJAK = ((-18.85, -420.3), (-15.0, -421.3))                 # rząd 5 pałąków (na zdjęciu dalej poza kadrem)
ZNAK_KIER = (.74, -.67)                                       # lico znaków: ku narożnikowi pl. Kościeleckich
ZNAK = (-29.2, -415.6)                                        # słup ze znakami przy narożniku Podwala 15 (IMG_3103, 3098)
# krawędzie parkingów (OSM) z rzędem słupków / ogrodzeniem
PARKING_KOSC_POLUDNIE = [(-17.4, -411.5), (0.3, -412.4)]      # w921843461 od strony Długiej: słupki co 1,6 m (IMG_3103)
PARKING_PODWALE_PLOT = [(-52.1, -396.4), (-55.4, -408.1), (-67.4, -404.7)]   # w216952914 od placyku: płot z prętów (IMG_3098)


def _slupek(S, up, x, z, y=.12):
    p = np.array([x, y, z])
    S.rura("slupki", "latarnia_czarna", p, p + up * .82, .055, seg=8)
    S.rura("slupki", "latarnia_czarna", p + up * .82, p + up * .9, .075, seg=8)
    S.rura("slupki", "latarnia_czarna", p + up * .9, p + up * .97, .04, seg=6, kapsle=True)


def wyposazenie(S, CHOD, JEZ=None):
    """Bryły do siatki detali (poziom chodnika +0,12; na jezdni/parkingu 0). Zwraca liczbę elementów."""
    from kit import UP
    up = np.array(UP, float); n = 0
    def y_(x, z): return .12 if CHOD.contains(Point(x, z)) else 0.0
    for x, z in SLUPKI_3103: _slupek(S, up, x, z, y_(x, z)); n += 1
    ln = LineString(PARKING_KOSC_POLUDNIE)
    for s in np.arange(.8, ln.length, 1.6):
        x, z = ln.interpolate(s).coords[0]; _slupek(S, up, x, z, y_(x, z)); n += 1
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
    return n
