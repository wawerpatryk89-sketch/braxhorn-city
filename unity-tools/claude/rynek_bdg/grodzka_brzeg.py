"""MIASTO R1 — lewy brzeg Brdy od Rybiego Rynku do Mostu Bernardyńskiego, 1:1 wg zdjęć właściciela (2.12.2026:
IMG_2962–2979 Pałacyk Lloyda, Nowe Spichrze, schody, pomost; IMG_2990–2991 park nad Brdą; IMG_2997–2999 z prawego
brzegu i z mostu: PZU i Grodzka 25; satelita IMG_3044–3047; właściciel 14:06: „Od mostu do mostu obie strony!”).

  • Pałacyk Lloyda (Grodzka 17, w139179589; IMG_2966–2970, 2962b–2963): czerwona cegła, detale z piaskowca (cokół,
    boniowane narożniki, opaski okien z kluczami, gzyms międzykondygnacyjny, fryz z rozetami pod okapem), okna
    półkoliste w parterze i na piętrze; narożny ryzalit od Brdy z oknami parami i wysokim szczytem z pinaklami, za nim
    łupkowy hełm; łupkowy dach z lukarnami, od zaułka szczyt-lukarna, od wschodu szczyt nad skrzydłem; od schodów okno
    w edikuli. Teren opada ku Brdzie — okna tylko tam, gdzie są nad gruntem.
  • Nowe Spichrze — bank (Grodzka 19, w216954075; IMG_2971–2979): dwa skrzydła o przekroju „pocisku” (ściany pionowe
    12 m, łuk do 21 m) — zachodnie całe ze szkła w aluminiowej siatce, wschodnie w płytach terakoty z poziomymi pasami
    okien; między nimi cofnięta ciemna klatka schodowa; cokół z szarych żaluzji; wejście z zadaszeniem przy schodach;
    napis BANK (nazwa zmieniona) na szczycie szklanego skrzydła i nad wejściem.
  • Schody między Pałacykiem a bankiem (IMG_2967, 2969, 2971–2972): z pomostu 4 stopnie, spocznik, 9 stopni na placyk,
    2 stopnie do Grodzkiej (OSM w769100608); pochwyty, murek z cegły i rabata od Pałacyku.
  • Pomost drewniany nad Brdą (IMG_2970–2973, 2976) od Pałacyku do schodów na parking i dalej ścieżką; balustrada
    stalowa (nie żeliwna generatora).
  • Schody na parking przy wschodniej ścianie banku (IMG_2976, 2978; OSM w771074980): 5 + 5 stopni w okładzinie
    z terakoty, czerwone pochwyty; mur oporowy parkingu z betonu, skarpa z jałowcami, trzy maszty flagowe.
  • Budynek PZU (w139179603; IMG_2997–2999, 2979): bladozielony tynk, 3 kondygnacje, dach czterospadowy z czerwonej
    dachówki z rzędami małych lukarn. Grodzka 25 (w139179600): parterowy, kremowy, dach dwuspadowy z dachówki.
  • Park nad Brdą do Mostu Bernardyńskiego (IMG_2990–2991, 2999, satelita): trawnik łagodnie do kamiennego nabrzeża
    bez balustrady, ścieżki ze żwiru (OSM), stare drzewa i młode drzewka na palikach, rzeźba z ram stalowych na
    drewnianym podeście z ławką.

Wysokości: pole teren_wys (bulwar −3,5 m, 0,9 m nad dolną Brdą; Grodzka przy schodach −1,2; parking −1,8; park
−3,3…−2,0). Budynki stoją na gruncie przed licem od Brdy; grupy „grodzka_brzeg*” mają własne wysokości (BEZ_ZMIAN)."""

import math

import numpy as np
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

from kit import UP, nrm
from pierzeja_wsch import Lico, polac, plaski_wielokat
from pierzeja_pn import lico, luk, stozek, dach
from plac_teatralny import szczyt
import szyldy3d as SZ

OSM = {"lloyd": "w139179589", "spichrze": "w216954075", "pzu": "w139179603", "g25": "w139179600",
       "g18": "w139710958", "g20": "w139710875", "g20b": "w139710869", "teatr": "w888741001",
       "sowa": "w139614897",                                   # 2.12 wieczór: Rezydencja (Grodzka 12, IMG_3242–3247)
       "pizzeria": "w139614952", "eljazz": "w139614929", "kreta3": "w139614918",
       "mural": "w139614956", "podwale8": "w891521266",
       "kubryk": "w139710921", "pub3": "w139710905", "podwale5": "w139710928"}            # 2.12 22:00: Podwale 3 — pawilon pubu z ogródkiem, budynek pubu         # 19:25: skrzydło z muralem za Starym Rynkiem 15, Podwale 8   # Podwale 2, Podwale 1 / Kręta 3 (IMG_3232–3244)
WSZYSTKIE = set(OSM.values())
G = "grodzka_brzeg"

# układ banku: u wzdłuż lica od Brdy (na wschód), v w głąb lądu (na południe); 0,0 = narożnik NW skrzydła szklanego
O_NS = np.array([27.77, -192.4])
T_NS = np.array([31.23, -12.37]) / math.hypot(31.23, 12.37)
N_NS = np.array([T_NS[1], -T_NS[0]])
T3 = np.array([T_NS[0], 0., T_NS[1]]); N3 = np.array([N_NS[0], 0., N_NS[1]])


def P_ns(u, v):
    p = O_NS + T_NS * u + N_NS * v
    return (float(p[0]), float(p[1]))


def P3(u, v, y):
    x, z = P_ns(u, v)
    return np.array([x, float(y), z])


def uv_ns(x, z):
    d = np.array([x, z]) - O_NS
    return float(d @ T_NS), float(d @ N_NS)


def poly_ns(pts):
    return Polygon([P_ns(u, v) for u, v in pts]).buffer(0)


# ---------------------------------------------------------------------------------------------- poziomy i schody
H_BUL = -3.5                        # pomost / bulwar (0,9 m nad wodą)
R_SCH, T_SCH = .15, .36             # schody główne: wznios, głębokość stopnia
V_S1, N_S1 = .3, 6                  # z pomostu 6 stopni na całą szerokość (IMG_2969: biegi 6 + 10, szeroki spocznik)
V_S2, N_S2 = 5.0, 10                # po spoczniku 10 stopni, bieg węższy (od strony Pałacyku murek z rabatą)
H_SPOCZ = H_BUL + N_S1 * R_SCH      # −2,88
H_GORA = H_SPOCZ + N_S2 * R_SCH     # −1,485 placyk między Pałacykiem a bankiem
U_S0, U_S1 = -7.2, -.25             # bieg górny: od murku rabaty do szklanej ściany banku
U_L0 = -10.3                        # bieg dolny i spocznik: aż do ściany skrzydła Pałacyku
V_PLAC1 = 20.9                      # koniec placyku: 2 stopnie do chodnika Grodzkiej (OSM w769100608)
N_S3, R_S3, T_S3 = 0, .14, .42           # placyk równo z chodnikiem Grodzkiej
H_GRODZKA = H_GORA + N_S3 * R_S3    # −1,205
U_E0, U_E1 = 33.85, 38.75           # schody na parking przy wschodniej ścianie banku (2.12 wieczór: IMG_2976 — bieg ~4,9 m, nie 3,35)
V_E1, N_E, R_E, T_E, V_E2 = .1, 5, .17, .33, 3.9
H_PARKING = H_BUL + 2 * N_E * R_E   # −1,8
MUR_NS = [(38.75, 4.4), (40.15, 1.4), (42.55, .1), (62.6, -.3), (109.4, 1.85)]          # mur oporowy parkingu (lico od Brdy)
DOL_NS = [(38.95, .0), (40.45, .0), (40.5, -4.0), (61.7, -3.8), (70.2, -4.4), (97.2, -2.6), (101.4, -1.9)]   # dół skarpy
H_STOPA = H_BUL + .15               # rabata z jałowcami pod murem oporowym (IMG_2976, 2978: płasko, mur ~1,8 m)


def h_schody(v):
    """Wysokość nawierzchni schodów głównych (linia nosków) w funkcji v."""
    pts = [(V_S1, H_BUL), (V_S1 + N_S1 * T_SCH, H_SPOCZ), (V_S2, H_SPOCZ), (V_S2 + N_S2 * T_SCH, H_GORA),
           (V_PLAC1, H_GORA), (V_PLAC1 + N_S3 * T_S3, H_GRODZKA)]
    if v <= pts[0][0]: return H_BUL
    for (a, ha), (b, hb) in zip(pts, pts[1:]):
        if v <= b: return ha + (hb - ha) * (v - a) / max(b - a, 1e-6)
    return H_GRODZKA


def h_schody_wsch(v):
    pts = [(V_E1, H_BUL), (V_E1 + N_E * T_E, H_BUL + N_E * R_E), (V_E2, H_BUL + N_E * R_E), (V_E2 + N_E * T_E, H_PARKING)]
    if v <= pts[0][0]: return H_BUL
    for (a, ha), (b, hb) in zip(pts, pts[1:]):
        if v <= b: return ha + (hb - ha) * (v - a) / max(b - a, 1e-6)
    return H_PARKING


def mur_linia():
    return LineString([P_ns(u, v) for u, v in MUR_NS])


def _wzdluz(pts_xz, krok):
    ln = LineString(pts_xz)
    return [ln.interpolate(s) for s in np.arange(0, ln.length + 1e-6, krok)] + [ln.interpolate(ln.length)]


def punkty_kontrolne():
    """(x, z, H) pola teren_wys dla lewego brzegu od Pałacyku Lloyda do Mostu Bernardyńskiego (zastępują dawne punkty
    tego odcinka: Grodzka −3,0…−2,0 bez schodów, zero w parku)."""
    P = []

    def ns(u, v, h):
        x, z = P_ns(u, v); P.append((round(x, 2), round(z, 2), h))

    # pomost przed Pałacykiem i bankiem
    for u in (-12.0, -6.0, 0.0, 8.0, 16.0, 24.0, 33.6):
        ns(u, -1.0, H_BUL); ns(u, -6.0, H_BUL)
    # schody główne (profil nosków na kilku liniach wzdłuż)
    for u in (-14.0, U_L0, U_S0 - .3, (U_S0 + U_S1) / 2, U_S1):
        for v in (V_S1, V_S1 + N_S1 * T_SCH, V_S2, V_S2 + N_S2 * T_SCH, V_PLAC1, V_PLAC1 + N_S3 * T_S3):
            ns(u, v, round(h_schody(v), 3))
    for u in (-4.0, 4.0, 12.0, 20.0, 28.0, 33.0):                       # chodnik Grodzkiej za bankiem
        ns(u, 26.2, round(H_GRODZKA - .006 * max(u, 0.0), 3))
    # schody wschodnie i pas przy wschodniej ścianie banku
    for u in (U_E0 - .15, U_E1):
        for v in (V_E1, V_E1 + N_E * T_E, V_E2, V_E2 + N_E * T_E, 9.0, 16.0):
            ns(u, v, round(h_schody_wsch(v), 3))
        ns(u, 22.5, -1.6)
    # mur oporowy parkingu: stopa od Brdy, wierzch parkingu za murem; dół skarpy
    ml = mur_linia()
    for p in _wzdluz(list(ml.coords), 3.0):
        u, v = uv_ns(p.x, p.y)
        ns(u, v - .35, H_STOPA); ns(u, v + .35, H_PARKING); ns(u, v + 6.0, H_PARKING)
    for p in _wzdluz([P_ns(u, v) for u, v in DOL_NS], 3.0):
        u, v = uv_ns(p.x, p.y); ns(u, v, H_BUL + .05)
    # Grodzka od Rybiego Rynku (−3,4) pod górę do schodów (−1,2) i dalej na wschód do parkingu i PZU
    gr = [((-15.8, -206.3), -3.4), ((-0.5, -212.35), -2.3), ((14.8, -218.4), H_GRODZKA), ((30.2, -224.4), -1.25),
          ((40.2, -228.8), -1.3), ((46.7, -232.1), -1.4), ((51.8, -235.7), -1.55), ((60.0, -240.8), -1.7), ((63.6, -243.5), -1.75),
          ((67.9, -246.7), -1.8), ((73.0, -250.9), -1.85), ((91.4, -264.4), -1.95), ((103.5, -272.2), -2.0), ((113.7, -277.6), -2.0),
          ((124.7, -282.4), -2.0), ((131.6, -285.7), -2.0), ((144.2, -293.2), -2.0)]
    for (x, z), h in gr:
        P.append((x, z, h))
    for ((x0, z0), h0), ((x1, z1), h1) in zip(gr, gr[1:]):              # pas ±6 m wzdłuż Grodzkiej (na południe)
        t = np.array([x1 - x0, z1 - z0]); t /= np.linalg.norm(t); n = np.array([t[1], -t[0]])
        if n[1] > 0: n = -n
        for f in (0.0, .5):
            x, z = x0 + (x1 - x0) * f, z0 + (z1 - z0) * f; h = h0 + (h1 - h0) * f
            P.append((round(x + n[0] * 7.0, 2), round(z + n[1] * 7.0, 2), round(h, 3)))
    # zaułek przy Pałacyku od Rybiego Rynku pod górę (IMG_2968, 2970) i dziedziniec za Pałacykiem
    for x, z, h in ((-2.5, -188.0, -3.45), (-8.0, -202.3, -3.3), (-4.3, -207.0, -2.95), (5.0, -212.4, -2.0), (10.0, -245.0, -1.3),
                    (40.0, -260.0, -1.5),
                    # parking, drogi serwisowe (OSM w139178316, w319177985)
                    (66.0, -217.8, -1.75), (76.4, -222.0, -1.8), (77.4, -226.7, -1.8), (77.9, -236.4, -1.85), (80.7, -247.2, -1.9),
                    (100.0, -240.0, -1.85), (105.5, -258.2, -1.95), (117.8, -261.7, -1.95), (124.2, -245.6, -1.95), (118.3, -238.3, -1.9),
                    # PZU i Grodzka 25 (IMG_2997–2999): trawnik od budynków w dół do ścieżki nad wodą
                    (133.45, -237.09, -2.3), (147.76, -243.33, -2.35), (131.52, -280.53, -2.0), (117.21, -274.29, -1.95),
                    (154.44, -247.94, -2.45), (162.28, -251.2, -2.55), (147.44, -286.87, -2.1), (135.72, -281.99, -2.0),
                    (123.2, -226.7, -3.45), (139.5, -235.4, -3.4), (155.8, -244.1, -3.4), (161.6, -248.4, -3.35),
                    # park nad Brdą (IMG_2990–2991): ścieżka nad wodą, ścieżka po przekątnej, chodnik przy Grodzkiej
                    (165.2, -251.2, -3.3), (176.6, -259.7, -3.3), (185.6, -268.0, -3.25), (194.3, -277.2, -3.2), (201.2, -284.6, -3.15),
                    (209.4, -297.9, -3.1), (202.6, -297.7, -3.0), (177.4, -290.3, -2.7), (152.1, -282.9, -2.3), (158.6, -267.0, -2.75),
                    (149.4, -289.2, -2.1), (175.3, -300.3, -1.95), (201.3, -311.4, -1.8), (203.5, -300.7, -3.0), (206.8, -311.6, -1.8),
                    (213.9, -321.7, -1.6), (190.0, -290.0, -2.9), (172.0, -275.0, -2.85), (215.0, -303.0, -3.05), (226.0, -311.0, -3.0),
                    (238.0, -318.0, -3.0), (245.0, -327.0, -2.95), (252.0, -334.0, -2.9), (236.0, -330.0, -2.4), (230.0, -340.0, -1.2),
                    (200.0, -335.0, 0.0)):
        P.append((x, z, h))
    for x, z in ((168.0, -244.4), (182.2, -256.2), (192.6, -264.7), (203.6, -274.8), (212.9, -284.1), (225.2, -296.3), (234.6, -305.6)):
        P.append((round(x - .6, 2), round(z - .6, 2), -3.4))                  # skraj nabrzeża parku (kamienny mur, bez balustrady)
        P.append((round(x + 4.8, 2), round(z + 5.0, 2), -3.5))                # w korycie: otoczka pola obejmuje cały brzeg parku (łuk Brdy)
    P += [(258.0, -318.0, -3.5), (262.0, -328.0, -3.5)]
    return P


# ------------------------------------------------------------------------------------------------ strefy dla rynek.py
def strefa_gesta():
    """Lewy brzeg na odcinku: tu nawierzchnie dzielone siatką (pole wysokości wewnątrz dużych trawników i placów)."""
    return box(-12.0, -345.0, 262.0, -172.0)


def ciecia():
    """Linie, wzdłuż których teren ma krawędź (mur oporowy parkingu — skok terenu ukryty w murze)."""
    return [mur_linia()]


def strefa_schodow():
    return unary_union([poly_ns([(U_S0 - 1.3, V_S1 - 1.2), (U_S1 + .2, V_S1 - 1.2), (U_S1 + .2, V_PLAC1 + 1.5), (U_S0 - 1.3, V_PLAC1 + 1.5)]),
                        poly_ns([(U_E0, V_E1 - .8), (U_E1 + 4.0, V_E1 - .8), (U_E1 + 4.0, V_E2 + 2.5), (U_E0, V_E2 + 2.5)])])


def obrys_schodow():
    """Obrys brył schodów (teren pod nimi wycięty — bez płyt przebijających stopnie)."""
    e = .03
    return unary_union([poly_ns([(U_L0 + e, V_S1 + e), (U_S1 - e, V_S1 + e), (U_S1 - e, V_S2 - e), (U_L0 + e, V_S2 - e)]),
                        poly_ns([(U_S0 + e, V_S2), (U_S1 - e, V_S2), (U_S1 - e, V_S2 + N_S2 * T_SCH - e), (U_S0 + e, V_S2 + N_S2 * T_SCH - e)]),
                        poly_ns([(U_S0 - 1.3 + e, V_PLAC1 + e), (U_S1 - e, V_PLAC1 + e), (U_S1 - e, V_PLAC1 + N_S3 * T_S3 - e), (U_S0 - 1.3 + e, V_PLAC1 + N_S3 * T_S3 - e)]),
                        poly_ns([(U_E0 + e, V_E1 + e), (U_E1 - e, V_E1 + e), (U_E1 - e, V_E2 + N_E * T_E - e), (U_E0 + e, V_E2 + N_E * T_E - e)])])


def strefa_bez_detali():
    """Pomost, schody, placyk i skarpa (IMG_2967, 2970–2978): bez ogródków kawiarnianych, donic i ławek generatora."""
    return unary_union([poly_ns([(-10.4, -14.0), (104.0, -14.0), (104.0, 2.5), (40.0, 2.5), (40.0, 8.0), (33.6, 8.0), (33.6, 0.0), (0.0, 0.0),
                                 (0.0, V_PLAC1 + 5.0), (-14.4, V_PLAC1 + 5.0), (-14.4, 8.6), (-10.4, 8.6)])])


def bez_balustrady():
    """Nabrzeże bez żeliwnej balustrady generatora: pomost (własna balustrada stalowa) i park (kamienny mur bez balustrady)."""
    pomost = poly_ns([(-13.0, -17.0), (104.0, -17.0), (104.0, -4.0), (-13.0, -4.0)])
    park = LineString([(126.0, -222.0), (132.8, -225.4), (156.1, -237.4), (168.0, -244.4), (182.2, -256.2), (192.6, -264.7), (203.6, -274.8),
                       (212.9, -284.1), (225.2, -296.3), (234.6, -305.6), (244.0, -314.5)]).buffer(4.0)
    return pomost.union(park)


def rabaty_lloyda(P):
    r = P.buffer(2.2, join_style=2).difference(P.buffer(.02))
    r = r.intersection(poly_ns([(-40.0, -9.0), (-10.5, -9.0), (-10.5, 1.2), (-14.4, 1.2), (-14.4, 9.0), (-40.0, 9.0)]).union(
        poly_ns([(-40.0, 9.0), (-25.0, 9.0), (-25.0, 21.0), (-40.0, 21.0)])))
    return r


def nawierzchnie(d, W, P_lloyd=None):
    """[(materiał, polygon)]: pomost z desek, rabata przy Pałacyku, skarpa z jałowcami, żwirowe ścieżki parku."""
    out = []
    pomost = poly_ns([(-10.4, -14.0), (104.0, -14.0), (104.0, -4.5), (97.2, -3.9), (70.2, -5.7), (61.7, -5.1), (40.45, -4.15),
                      (40.45, .05), (0.0, .05), (0.0, V_S1), (-10.4, V_S1)])
    out.append(("gb_deski", pomost.difference(W)))
    rabata = unary_union([poly_ns([(-10.42, V_S2 - .1), (U_S0 - .27, V_S2 - .1), (U_S0 - .27, V_PLAC1 - .3), (-10.42, V_PLAC1 - .3)]),
                          poly_ns([(-14.33, 8.66), (U_S0 - .27, 8.66), (U_S0 - .27, V_PLAC1 - .3), (-14.33, V_PLAC1 - .3)])])
    if P_lloyd is not None: rabata = rabata.difference(P_lloyd)
    out.append(("gb_rabata", rabata))
    if P_lloyd is not None:                                            # rabaty z krzewami przed Pałacykiem od Brdy i od zaułka
        out.append(("gb_jalowiec", rabaty_lloyda(P_lloyd)))
    skarpa = Polygon([P_ns(u, v) for u, v in DOL_NS] + [P_ns(u, v - .15) for u, v in MUR_NS[::-1]]).buffer(0)
    out.append(("gb_jalowiec", skarpa.difference(W)))
    park = Polygon([(165.24, -251.24), (152.06, -282.87), (149.61, -288.75), (201.26, -311.38), (207.77, -314.84), (211.21, -318.1), (213.88, -321.69),
                    (217.03, -324.92), (223.72, -326.94), (234.64, -305.55), (225.23, -296.27), (212.87, -284.14), (203.59, -274.76), (192.56, -264.66),
                    (182.23, -256.17), (167.98, -244.42), (165.24, -251.24)]).buffer(0)
    sciezki = []
    for u in d["ulice"]:
        if len(u["linia"]) < 2 or u["klasa"] not in ("footway", "path", "steps"): continue
        ln = LineString(u["linia"])
        if ln.intersects(park.buffer(1.0)) or u["osm"] in ("w1300950668",):
            sciezki.append(ln.buffer(1.35, cap_style=1, join_style=1))
    z_ = Polygon()
    if sciezki:
        z_ = unary_union(sciezki).intersection(park.buffer(1.4).union(box(118.0, -252.0, 165.0, -222.0)))
        out.append(("gb_zwir", z_.difference(W)))
    # trawnik do samego kamiennego nabrzeża w parku i przy PZU (IMG_2990, 2998–2999), bez pasa płyt generatora
    brzeg = W.buffer(6.5, join_style=2).difference(W).intersection(
        Polygon([(116.0, -214.0), (140.0, -222.0), (250.0, -300.0), (262.0, -318.0), (236.0, -338.0), (110.0, -246.0)]).buffer(0))
    out.append(("trawa", brzeg.difference(z_).difference(box(240.0, -345.0, 270.0, -300.0))))
    return [(m, q) for m, q in out if not q.is_empty]


# ------------------------------------------------------------------------------------------------- pomocnicze bryły
def _murek(S, g, mat, pts_xz, y_gora, gr=.25, h_dol=1.2, krok=.5, czapa=None):
    """Murek wzdłuż łamanej (x, z): wierzch y_gora(x, z), spód o h_dol niżej; obie ściany, czoła i wierzch."""
    ln = LineString(pts_xz)
    ss = list(np.arange(0, ln.length, krok)) + [ln.length]
    for s0, s1 in zip(ss, ss[1:]):
        a, b = ln.interpolate(s0), ln.interpolate(s1)
        A = np.array([a.x, 0., a.y]); B = np.array([b.x, 0., b.y]); t = nrm(B - A); n = nrm(np.cross(UP, t))
        ya, yb = y_gora(a.x, a.y), y_gora(b.x, b.y)
        for s_ in (1, -1):
            e = n * gr / 2 * s_
            S.quad(g, mat, A + e + UP * (ya - h_dol), B + e + UP * (yb - h_dol), B + e + UP * yb, A + e + UP * ya, kier=n * s_)
        S.quad(g, czapa or mat, A - n * (gr / 2 + .02) + UP * (ya + .001), A + n * (gr / 2 + .02) + UP * (ya + .001),
               B + n * (gr / 2 + .02) + UP * (yb + .001), B - n * (gr / 2 + .02) + UP * (yb + .001), kier=UP)
    for s_, p in ((-1, ln.interpolate(0)), (1, ln.interpolate(ln.length))):
        q = ln.interpolate(min(ln.length, .1)) if s_ < 0 else ln.interpolate(max(0, ln.length - .1))
        A = np.array([p.x, 0., p.y]); t = nrm(A - np.array([q.x, 0., q.y])); n = nrm(np.cross(UP, t)); y = y_gora(p.x, p.y)
        S.quad(g, mat, A - n * gr / 2 + UP * (y - h_dol), A + n * gr / 2 + UP * (y - h_dol), A + n * gr / 2 + UP * y, A - n * gr / 2 + UP * y, kier=t)


def _porecz(S, g, mat, pts3, h=.95, krok=1.6, r=.028, slupki=True, wsporniki=None):
    """Pochwyt na słupkach: łamana 3D (punkty wierzchu nawierzchni), rura na wysokości h, słupki co krok."""
    pts3 = [np.asarray(p, float) for p in pts3]
    for a, b in zip(pts3, pts3[1:]):
        S.rura(g, mat, a + UP * h, b + UP * h, r, seg=6)
    if not slupki: return
    dl = [0.0]
    for a, b in zip(pts3, pts3[1:]): dl.append(dl[-1] + float(np.linalg.norm((b - a)[[0, 2]])))
    for s in list(np.arange(0, dl[-1], krok)) + [dl[-1]]:
        for i in range(len(pts3) - 1):
            if dl[i] - 1e-6 <= s <= dl[i + 1] + 1e-6:
                f = (s - dl[i]) / max(dl[i + 1] - dl[i], 1e-6); p = pts3[i] + (pts3[i + 1] - pts3[i]) * f
                S.rura(g, mat, p - UP * .05, p + UP * h, r * .9, seg=6)
                if wsporniki is not None:
                    S.rura(g, mat, p + UP * h * .6, p + UP * h * .6 + wsporniki * .12, r * .6, seg=4)
                break


def _stopnie(S, g, mat, u0, u1, v0, n, rise, tread, h0, gl=.7, nosek=None):
    """n stopni od v0 w głąb (+v): stopień i — wierzch h0 + (i+1)·rise; bryły sięgają gl poniżej rampy terenu."""
    for i in range(n):
        S.box(g, mat, P3(u0, v0 + i * tread, h0 + i * rise - gl), T3, UP, N3, u1 - u0, rise + gl + .004, tread)
        if nosek:
            S.box(g, nosek, P3(u0 + .05, v0 + i * tread - .005, h0 + (i + 1) * rise + .004 - .01), T3, UP, N3, u1 - u0 - .1, .012, .06)
    return h0 + n * rise


def _plyta(S, g, mat, u0, u1, v0, v1, y, gl=.7):
    S.box(g, mat, P3(u0, v0, y - gl), T3, UP, N3, u1 - u0, gl + .004, v1 - v0)


def _hf(Hf, x, z):
    return float(Hf(np.array([x]), np.array([z]))[0])


# ------------------------------------------------------------------------------------------------- schody i pomost
def schody(S, Hf, W):
    g = G + "_schody"
    # schody główne między Pałacykiem a bankiem
    _stopnie(S, g, "gb_stopnie", U_L0, U_S1, V_S1, N_S1, R_SCH, T_SCH, H_BUL, nosek="gb_nosek")
    _plyta(S, g, "gb_stopnie", U_L0, U_S1, V_S1 + N_S1 * T_SCH, V_S2, H_SPOCZ + .012)
    _stopnie(S, g, "gb_stopnie", U_S0, U_S1, V_S2, N_S2, R_SCH, T_SCH, H_SPOCZ, nosek="gb_nosek")
    _stopnie(S, g, "gb_stopnie", U_S0 - 1.3, U_S1, V_PLAC1, N_S3, R_S3, T_S3, H_GORA, nosek="gb_nosek")
    # pochwyty: przy rabacie i przy szklanej ścianie (IMG_2967, 2971)
    prof = [(V_S1 - .25, H_BUL), (V_S1 + N_S1 * T_SCH, H_SPOCZ), (V_S2, H_SPOCZ), (V_S2 + N_S2 * T_SCH, H_GORA), (V_S2 + N_S2 * T_SCH + .35, H_GORA)]
    _porecz(S, g, "gb_porecz", [P3(U_S1 - .3, v, y) for v, y in prof], krok=1.5)
    _porecz(S, g, "gb_porecz", [P3(U_S0 + .22, v, y) for v, y in prof[2:]], krok=1.5)                       # przy murku rabaty
    _porecz(S, g, "gb_porecz", [P3(U_L0 + .25, v, y) for v, y in prof[:3]], krok=1.5)                       # przy Pałacyku (bieg dolny)
    # murek z cegły z rabatą od strony Pałacyku (wierzch 0,5 m nad schodami)
    yg = lambda x, z: h_schody(uv_ns(x, z)[1] + .2) + .5
    _murek(S, g, "gb_beton", [P_ns(U_S0 - .13, V_S2 - .15), P_ns(U_S0 - .13, V_PLAC1 - .3)], yg, gr=.26, h_dol=1.8, czapa="gb_beton")   # policzek z białą czapą (IMG_2969)
    # schody wschodnie na parking (IMG_2976, 2978): stopnie, spocznik, policzek z terakoty z czerwonym pochwytem
    _stopnie(S, g, "gb_stopnie", U_E0, U_E1, V_E1, N_E, R_E, T_E, H_BUL, nosek="gb_nosek")
    _plyta(S, g, "gb_stopnie", U_E0, U_E1, V_E1 + N_E * T_E, V_E2, H_BUL + N_E * R_E + .004)
    _stopnie(S, g, "gb_stopnie", U_E0, U_E1, V_E2, N_E, R_E, T_E, H_BUL + N_E * R_E, nosek="gb_nosek")
    yp = lambda x, z: h_schody_wsch(uv_ns(x, z)[1] + .15) + .75
    _murek(S, g, "gb_terakota", [P_ns(U_E1 + .15, V_E1 - .2), P_ns(U_E1 + .15, V_E2 + N_E * T_E + .3)], yp, gr=.3, h_dol=2.2, czapa="gb_alu")
    profe = [(V_E1 - .2, H_BUL), (V_E1 + N_E * T_E, H_BUL + N_E * R_E), (V_E2, H_BUL + N_E * R_E), (V_E2 + N_E * T_E, H_PARKING), (V_E2 + N_E * T_E + .5, H_PARKING)]
    _porecz(S, g, "gb_porecz_czerw", [P3(U_E1 + .15, v, y + .75) for v, y in profe], h=.2, krok=1.2, r=.025)
    _porecz(S, g, "gb_porecz_czerw", [P3(U_E0 + .12, v, y) for v, y in profe], h=.92, krok=99, r=.025, slupki=False)
    for v, y in profe[1:-1:2] + [profe[0], profe[-1]]:                 # wsporniki pochwytu na ścianie banku
        S.rura(g, "gb_porecz_czerw", P3(U_E0 + .01, v, y + .9), P3(U_E0 + .12, v, y + .92), .018, seg=4)
    # mur oporowy parkingu (beton, wierzch 0,3 m nad parkingiem; IMG_2976, 2978)
    ml = list(mur_linia().coords)
    off = [P_ns(*np.add(uv_ns(x, z), (0.0, .12))) for x, z in ml]
    _murek(S, g, "gb_beton", off, lambda x, z: H_PARKING + .3, gr=.3, h_dol=1.75)
    # maszty flagowe na skarpie przy schodach (IMG_2978)
    for u, v in ((39.3, .9), (40.15, .5), (41.0, .35)):
        x, z = P_ns(u, v); y = _hf(Hf, x, z)
        S.rura(g, "gb_alu", np.array([x, y - .2, z]), np.array([x, y + 8.5, z]), .055, seg=8)
        S.rura(g, "gb_alu", np.array([x, y + 8.5, z]), np.array([x, y + 8.65, z]), .08, seg=8, kapsle=True)
        S.box(g, "gb_beton", np.array([x - .3, y - .3, z - .3]), np.array([1., 0, 0]), UP, np.array([0, 0, 1.]), .6, .38, .6)


def balustrada_pomostu(S, Hf, W):
    """Balustrada stalowa na krawędzi pomostu (IMG_2970–2973): słupki co 1,6 m, pochwyt, trzy pręty poziome."""
    g = G + "_balustrada"
    strefa = poly_ns([(-10.4, -17.0), (102.0, -17.0), (102.0, -4.0), (-10.4, -4.0)])
    kr = W.boundary.intersection(strefa)
    n_ = 0
    for ln in getattr(kr, "geoms", [kr]):
        if ln.is_empty or ln.geom_type != "LineString" or ln.length < 2.0: continue
        L = ln.length
        pts = [ln.interpolate(s) for s in np.arange(0, L, 1.6)] + [ln.interpolate(L)]
        P = []
        for i, p in enumerate(pts):
            q = pts[min(i + 1, len(pts) - 1)] if i + 1 < len(pts) else pts[i - 1]
            t = np.array([q.x - p.x, q.y - p.y]); t = t / max(np.linalg.norm(t), 1e-6)
            nn = np.array([t[1], -t[0]])
            if W.contains(Point(p.x + nn[0] * .3, p.y + nn[1] * .3)): nn = -nn              # nn: w stronę lądu
            x, z = p.x + nn[0] * .22, p.y + nn[1] * .22
            P.append(np.array([x, _hf(Hf, x, z) + .37, z]))
        for a, b in zip(P, P[1:]):
            for hh in (.28, .55, .82):
                S.rura(g, "gb_alu", a + UP * hh, b + UP * hh, .012, seg=4)
            S.rura(g, "gb_alu", a + UP * 1.05, b + UP * 1.05, .03, seg=6)
        for p in P:
            S.box(g, "gb_alu", p - np.array([.03, .0, .03]), np.array([1., 0, 0]), UP, np.array([0, 0, 1.]), .06, 1.07, .06)
        n_ += 1
    return n_


def rzezba_parku(S, Hf, W):
    """Rzeźba z ram stalowych na drewnianym podeście z ławką przy ścieżce nad wodą (IMG_2991)."""
    g = G + "_rzezba"
    a = np.array([176.6, -259.7]); b = np.array([185.6, -268.0]); t = (b - a) / np.linalg.norm(b - a); n = np.array([-t[1], t[0]])
    if W.distance(Point(*((a + b) / 2 + n * 4))) < W.distance(Point(*((a + b) / 2 - n * 4))): n = -n      # od wody (w głąb parku)
    c = (a + b) / 2 + n * 3.9
    y = _hf(Hf, c[0], c[1]) + .15
    t3 = np.array([t[0], 0, t[1]]); n3 = np.array([n[0], 0, n[1]]); C = np.array([c[0], y, c[1]])
    S.box(g, "gb_deski_podest", C - t3 * 3.4 - n3 * 1.7 - UP * .5, t3, UP, n3, 6.8, .5, 3.4)
    for k in range(4):                                                  # cztery ramy (prostokątne łuki) z wpisanymi pierścieniami
        o = C - t3 * 2.4 + t3 * k * 1.6 + n3 * .2
        w, h = 1.15 - .1 * (k % 2), 3.1 + .35 * (k % 3)
        pts = [o - n3 * w / 2, o - n3 * w / 2 + UP * h, o + n3 * w / 2 + UP * h, o + n3 * w / 2]
        for p, q in zip(pts, pts[1:]): S.rura(g, "latarnia_czarna", p, q, .045, seg=6)
        cc = o + UP * (h * .55)
        for j in range(12):
            f0, f1 = 2 * math.pi * j / 12, 2 * math.pi * (j + 1) / 12
            S.rura(g, "latarnia_czarna", cc + (n3 * math.cos(f0) + UP * math.sin(f0)) * .38, cc + (n3 * math.cos(f1) + UP * math.sin(f1)) * .38, .02, seg=4)
        S.rura(g, "latarnia_czarna", o - n3 * w / 2 + UP * (h * .3), o + n3 * w / 2 + UP * (h * .8), .02, seg=4)
    o = C + t3 * 1.2 - n3 * 1.2                                         # ławka na podeście, przodem do Brdy
    for dx in (0.0, 1.6):
        S.box(g, "latarnia_czarna", o + t3 * dx - n3 * .2, t3, UP, n3, .06, .45, .4)
    S.box(g, "pz_deska_lawka", o - n3 * .22 + UP * .42, t3, UP, n3, 1.66, .05, .44)
    S.box(g, "pz_deska_lawka", o + n3 * .18 + UP * .5, t3, UP, n3, 1.66, .4, .05)


def drzewa(Hf, okno, W):
    """Punkty drzew gry [x, z, typ]: świerk przy Pałacyku (IMG_2966, 2968), szpaler nad skarpą parkingu, stare drzewa
    przy PZU i w parku, młode drzewka na palikach przy ścieżce nad wodą (IMG_2990)."""
    out = []
    out += [[*P_ns(-19.2, -2.4), "iglaste"], [*P_ns(-28.3, 12.0), "iglaste"]]
    for u in np.arange(46.0, 104.0, 11.5):
        p = mur_linia().interpolate(mur_linia().project(Point(*P_ns(u, 0.0))))
        uu, vv = uv_ns(p.x, p.y); out.append([*P_ns(uu, vv - 2.0), "srednie"])
    out += [[128.0, -229.5, "duze"], [146.5, -238.0, "duze"], [158.0, -255.0, "duze"]]
    sciezka = LineString([(161.6, -248.4), (165.2, -251.2), (176.6, -259.7), (185.6, -268.0), (194.3, -277.2), (201.2, -284.6), (209.4, -297.9)])
    for s in np.arange(6.0, sciezka.length - 2.0, 9.5):
        p = sciezka.interpolate(s); q = sciezka.interpolate(min(sciezka.length, s + .5))
        t = np.array([q.x - p.x, q.y - p.y]); t /= np.linalg.norm(t); n = np.array([-t[1], t[0]])
        if W.distance(Point(p.x + n[0] * 3, p.y + n[1] * 3)) < W.distance(Point(p.x - n[0] * 3, p.y - n[1] * 3)): n = -n
        out.append([p.x + n[0] * 2.8, p.y + n[1] * 2.8, "mlode"])
    for x, z in ((156.0, -286.5), (165.0, -290.5), (174.0, -294.4), (183.0, -298.2), (192.0, -302.0), (199.0, -306.0),
                 (168.0, -268.0), (186.0, -282.0), (197.0, -291.0), (214.5, -309.0), (221.0, -318.0), (180.0, -276.5)):
        out.append([x, z, "duze"])
    wynik = []
    for x, z, typ in out:
        if okno is not None and not okno.contains(Point(x, z)): continue
        if W.buffer(1.5).contains(Point(x, z)): continue
        wynik.append([round(float(x), 2), round(float(z), 2), typ])
    return wynik


# ------------------------------------------------------------------------------------------------- Pałacyk Lloyda
H_LL = 9.1                    # wierzch gzymsu koronującego
H_T = H_LL + 3.6              # wieża narożna od Brdy: dodatkowa kondygnacja z parami okien (IMG_2966)


def _grunt(F, Hf, y0):
    def f(u):
        p = F.P(u, 0, .7)
        return _hf(Hf, p[0], p[2]) - y0
    return f


def _okno_luk(F, k_nr, u, v0, v1, w, rama="pt_rama_jasna", opaska="gb_piaskowiec", klucz=True, krata=False):
    q = luk(u, v0, w / 2, v1 - w / 2)
    F.okno(q, k_nr, gl=.22, mat_ramy="gb_krata" if krata else rama, slupki=[u], rygle=[v1 - w / 2] + ([v0 + (v1 - v0) * .33] if krata else []),
           szprosy=[v0 + (v1 - v0) * .66] if krata else ())
    F.relief(opaska, q.buffer(.17).difference(q).difference(box(u - 2, v0 - 1, u + 2, v0)), .05)
    if klucz: F.relief(opaska, Polygon([(u - .13, v1 - .08), (u + .13, v1 - .08), (u + .17, v1 + .3), (u - .17, v1 + .3)]), .09)
    F.S.box(F.g, opaska, F.P(u - w / 2 - .2, v0 - .12, 0), F.t, UP, F.n, w + .4, .12, .14, bez=("-z",))
    return q


def _lloyd_lico(F, k_nr, osie, gr, pary=False, edikula=None, narozniki=True, okna_=True, drzwi=None):
    """Lico Pałacyku (IMG_2966–2970): cokół z piaskowca do 1,3 m, cegła, okna półkoliste parteru (1,6–3,9) i piętra
    (5,2–7,7), gzyms 4,45, fryz z rozetami 8,0–8,7, gzyms koronujący; boniowane narożniki; okna tylko nad gruntem."""
    L = F.L; otw = []; wins = []
    if okna_:
        for u in osie:
            for (v0, v1, w, kl) in ((1.6, 3.9, 1.15, "p"), (5.2, 7.7, 1.1, "g")):
                if edikula is not None and kl == "g" and abs(u - edikula) < .01: continue
                if v0 < gr(u) + .4: continue
                if pary:
                    for du in (-.5, .5): wins.append((u + du, v0, v1, .78, kl))
                else:
                    wins.append((u, v0, v1, w, kl))
    if drzwi is not None and gr(drzwi) < 1.0:
        g0 = max(0.0, gr(drzwi))
        otw.append(luk(drzwi, g0, .7, g0 + 2.4))
    for (u, v0, v1, w, kl) in wins: otw.append(luk(u, v0, w / 2, v1 - w / 2))
    if edikula is not None and 5.0 > gr(edikula) + .4: otw.append(box(edikula - .8, 5.2, edikula + .8, 7.5))
    F.sciana("gb_lloyd_cegla", -.6, H_LL, otw)
    F.relief("gb_piaskowiec", box(0, -.6, L, 1.3).difference(unary_union(otw).buffer(.05) if otw else Polygon()), .06)
    for (u, v0, v1, w, kl) in wins:
        _okno_luk(F, k_nr, u, v0, v1, w, krata=(kl == "p" and edikula is not None)); k_nr += 1
    if edikula is not None and 5.0 > gr(edikula) + .4:                 # okno w edikuli od schodów (IMG_2967)
        u = edikula; q = box(u - .8, 5.2, u + .8, 7.5)
        F.okno(q, k_nr, gl=.24, mat_ramy="pt_rama_jasna", slupki=[u], rygle=[6.9]); k_nr += 1
        F.relief("gb_piaskowiec", box(u - 1.25, 4.95, u + 1.25, 7.9).difference(q).difference(box(u - .95, 5.05, u + .95, 7.65)), .1)
        for s_ in (-1, 1): F.relief("gb_piaskowiec", box(u + s_ * 1.1 - .14, 4.95, u + s_ * 1.1 + .14, 7.9), .16)
        F.gzyms("gb_piaskowiec", u - 1.4, u + 1.4, 7.9, [(.1, .12), (.12, .24)])
        F.relief("gb_piaskowiec", Polygon([(u - 1.3, 8.12), (u + 1.3, 8.12), (u, 8.6)]), .1)
        F.relief("gb_piaskowiec", box(u - .9, 4.6, u + .9, 4.95), .08)
    if drzwi is not None and gr(drzwi) < 1.0:
        g0 = max(0.0, gr(drzwi)); q = luk(drzwi, g0, .7, g0 + 2.4)
        F.drzwi(q, "r14_drzwi_braz", gl=.3, k_nr=k_nr); k_nr += 1
        F.relief("gb_piaskowiec", q.buffer(.22).difference(q).difference(box(drzwi - 2, g0 - 1, drzwi + 2, g0)), .07)
    if L > 1.4:
        F.gzyms("gb_piaskowiec", 0, L, 4.45, [(.12, .08), (.1, .16)])
        F.relief("gb_piaskowiec", box(0, 8.0, L, 8.7), .04)
        for u in np.arange(.55, L - .3, 1.05):
            F.S.rura(F.g, "gb_piaskowiec", F.P(u, 8.35, .04), F.P(u, 8.35, .11), .2, seg=10, kapsle=True)
            F.S.rura(F.g, "gb_lloyd_cegla", F.P(u, 8.35, .11), F.P(u, 8.35, .12), .09, seg=8, kapsle=True)
    F.gzyms("gb_piaskowiec", -.05, L + .05, 8.7, [(.12, .1), (.16, .28), (.08, .38)])
    if narozniki and L > 1.8:
        for k, v in enumerate(np.arange(1.3, 8.0, .45)):
            wq = .62 if k % 2 else .38
            F.relief("gb_piaskowiec", box(0, v + .02, wq, v + .43), .045)
            F.relief("gb_piaskowiec", box(L - wq, v + .02, L, v + .43), .045)
    return k_nr


def _szczyt_ksztalt(L, v0, h, n=3, ramie=.8):
    """Szczyt schodkowy z „ramionami” (IMG_2966): od narożników pionowo ramie, potem n uskoków do wierzchołka."""
    pts = [(0, v0), (L, v0), (L, v0 + ramie)]
    for k in range(1, n + 1):
        f = k / (n + 1); u = L - L / 2 * f; vv = v0 + ramie + (h - ramie) * f
        pts += [(u + .18, vv - .25), (u + .18, vv), (u, vv)]
    pts += [(L / 2 + .25, v0 + h), (L / 2 - .25, v0 + h)]
    for k in range(n, 0, -1):
        f = k / (n + 1); u = L / 2 * f; vv = v0 + ramie + (h - ramie) * f
        pts += [(u, vv), (u - .18, vv), (u - .18, vv - .25)]
    pts += [(0, v0 + ramie)]
    return Polygon(pts).buffer(0)


def _wieza_kond(F, k_nr, pary=True):
    """Kondygnacja wieży nad gzymsem korpusu: cegła, para okien półkolistych, okulus, narożniki boniowane, gzyms."""
    L = F.L; uc = L / 2
    otw = [luk(uc - .55, H_LL + .45, .36, H_T - 1.0), luk(uc + .55, H_LL + .45, .36, H_T - 1.0)] if pary else [luk(uc, H_LL + .45, .45, H_T - 1.1)]
    F.sciana("gb_lloyd_cegla", H_LL - .05, H_T, otw)
    for q in otw:
        u_ = (q.bounds[0] + q.bounds[2]) / 2
        F.okno(q, k_nr, gl=.2, mat_ramy="pt_rama_jasna", slupki=[u_], rygle=[q.bounds[3] - .36]); k_nr += 1
        F.relief("gb_piaskowiec", q.buffer(.14).difference(q).difference(box(-1, H_LL, L + 1, q.bounds[1])), .05)
    F.S.box(F.g, "gb_piaskowiec", F.P(uc - 1.15, H_LL + .33, 0), F.t, UP, F.n, 2.3, .12, .14, bez=("-z",))
    for k, v in enumerate(np.arange(H_LL, H_T - .3, .45)):
        wq = .62 if k % 2 else .38
        F.relief("gb_piaskowiec", box(0, v + .02, wq, v + .43), .045); F.relief("gb_piaskowiec", box(L - wq, v + .02, L, v + .43), .045)
    F.gzyms("gb_piaskowiec", -.05, L + .05, H_T - .35, [(.12, .1), (.16, .26), (.08, .34)])
    return k_nr


def _szczyt_lloyd(S, g, F, v0, h, otw, k_nr, n=3, pinakle=True):
    sz = _szczyt_ksztalt(F.L, v0, h, n=n)
    k_nr = szczyt(F, 0, F.L, v0, sz, "gb_lloyd_cegla", otw, k_nr, gr=.45)
    F.relief("gb_piaskowiec", sz.difference(sz.buffer(-.18)).difference(box(-1, v0 - 1, F.L + 1, v0 + .05)), .07)
    for q in otw: F.relief("gb_piaskowiec", q.buffer(.13).difference(q).difference(box(-1, q.bounds[1] - 1, F.L + 1, q.bounds[1])), .05)
    if pinakle:
        for u_, v_, hh in ((.2, v0 + .8, 1.5), (F.L - .2, v0 + .8, 1.5), (F.L / 2, v0 + h, 1.2)):
            p = F.P(u_, v_, -.08)
            S.box(g, "gb_piaskowiec", p - F.t * .17 + F.n * .1 - UP * .3, F.t, UP, -F.n, .34, .5, .34)
            stozek(S, g, "gb_piaskowiec", p + UP * .2, p + UP * hh, .15, .02, seg=4)
            S.rura(g, "gb_piaskowiec", p + UP * hh, p + UP * (hh + .14), .06, seg=6, kapsle=True)
    return k_nr


def _lukarna(S, g, o, a, b, s, d0, w, h, k_nr, mat="gb_lupek", mat_dach="gb_lupek", rama="pt_rama_jasna"):
    """Lukarna z daszkiem dwuspadowym na połaci: o — punkt okapu (na wysokości okapu), a — wzdłuż okapu, b — w głąb
    (poziomo), s — tangens spadku połaci; ściana czołowa w odległości d0 od okapu, szerokość w, wysokość h nad połacią."""
    yr = lambda d: o[1] + d * s
    c0 = o + b * d0; yb = yr(d0); yt = yb + h; yk = yt + w * .42
    Fl = Lico(S, g, c0 - a * w / 2 + UP * 0, a, -b, w)
    Fl.o = np.array([Fl.o[0], 0.0, Fl.o[2]])
    front = Polygon([(0, yb), (w, yb), (w, yt), (w / 2, yk), (0, yt)])
    okno = box(.22, yb + .18, w - .22, yt - .12)
    Fl.tri(mat, front.difference(okno))
    Fl.okno(okno, k_nr, gl=.1, mat_ramy=rama, slupki=[w / 2], rygle=[])
    d1 = d0 + h / s; d2 = d0 + (yk - yb) / s
    na = lambda p, y: np.array([p[0], y, p[2]])
    for sg in (-1, 1):
        e = a * (w / 2) * sg
        plaski_wielokat(S, g, mat, [na(c0 + e, yb), na(c0 + e, yt), na(o + b * d1 + e, yt)], a * sg)
        e2 = a * (w / 2 + .12) * sg
        polac(S, g, mat_dach, [c0 - b * .18 + e2 + np.array([0, yt - .06 - c0[1], 0]), c0 - b * .18 + np.array([0, yk - c0[1], 0]),
                               o + b * d2 + np.array([0, yk - o[1], 0]), o + b * (d1 + .1) + e2 + np.array([0, yt - .06 - o[1], 0])])
    return k_nr + 1


def _dach_kopertowy(S, g, mat, u0, u1, v0, v1, y, kal, okap=.45):
    """Dach czterospadowy na prostokącie w układzie NS (kalenica wzdłuż dłuższego boku)."""
    a = [P3(u0 - okap, v0 - okap, y - okap * kal / ((min(u1 - u0, v1 - v0)) / 2)), P3(u1 + okap, v0 - okap, 0), P3(u1 + okap, v1 + okap, 0), P3(u0 - okap, v1 + okap, 0)]
    ye = y - okap * kal / (min(u1 - u0, v1 - v0) / 2)
    for p in a: p[1] = ye
    Wd = min(u1 - u0, v1 - v0)
    if v1 - v0 >= u1 - u0:
        k0 = P3((u0 + u1) / 2, v0 + Wd / 2, y + kal); k1 = P3((u0 + u1) / 2, v1 - Wd / 2, y + kal)
        polac(S, g, mat, [a[0], a[3], k1, k0]); polac(S, g, mat, [a[1], k0, k1, a[2]])
        polac(S, g, mat, [a[0], k0, a[1]]); polac(S, g, mat, [a[3], a[2], k1])
    else:
        k0 = P3(u0 + Wd / 2, (v0 + v1) / 2, y + kal); k1 = P3(u1 - Wd / 2, (v0 + v1) / 2, y + kal)
        polac(S, g, mat, [a[0], a[1], k1, k0]); polac(S, g, mat, [a[3], k0, k1, a[2]])
        polac(S, g, mat, [a[0], k0, a[3]]); polac(S, g, mat, [a[1], a[2], k1])
    return ye


def lloyd(S, g, P, Hf, y0, k_nr):
    """Pałacyk Lloyda w układzie NS (lica równoległe do banku): korpus u −25,7…−14,33, v 1,1…24,0; skrzydło NE
    u −14,33…−10,42, v 1,2…8,65; ryzalit NW u −26,65…−20,5, v 0,3…6,0."""
    from shapely.geometry.polygon import orient
    P = P.simplify(.2, preserve_topology=True)                        # odcinki OSM prawie współliniowe → jedno lico
    Q = orient(P, 1.0); pts = list(Q.exterior.coords)
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        Ls = math.hypot(x1 - x0, z1 - z0)
        if Ls < .3: continue
        F = lico(S, g, P, (x0, z0), (x1, z1)); gr = _grunt(F, Hf, y0)
        um0, vm0 = uv_ns((x0 + x1) / 2, (z0 + z1) / 2)
        nloc = (round(float(F.n @ T3), 2), round(float(F.n @ N3), 2))
        if Ls < 2.2:                                                  # uskoki i fazy: cegła, cokół, gzymsy
            k_nr = _lloyd_lico(F, k_nr, [], gr, narozniki=False, okna_=False)
            continue
        if abs(vm0 - .3) < .6 and nloc[1] < -.9:                     # ryzalit od Brdy: okna parami, kondygnacja wieży, szczyt
            k_nr = _lloyd_lico(F, k_nr, [F.L * .3, F.L * .7], gr)
            k_nr = _wieza_kond(F, k_nr)
            otw = [luk(F.L * .5, H_T + .6, .32, H_T + 1.8)]
            k_nr = _szczyt_lloyd(S, g, F, H_T, 4.6, otw, k_nr, n=3)
            c = F.P(F.L * .5, H_T + 3.0, .02)
            S.rura(g, "gb_piaskowiec", c - F.n * .02, c + F.n * .08, .42, seg=14, kapsle=True)
            S.rura(g, "witraz", c + F.n * .08, c + F.n * .1, .3, seg=14, kapsle=True)
        elif nloc[1] < -.9:                                           # północ korpusu i skrzydła
            n_ = max(1, int(round(F.L / 3.1)))
            k_nr = _lloyd_lico(F, k_nr, [F.L * (i + .5) / n_ for i in range(n_)], gr)
        elif nloc[0] > .9 and um0 > -12.0:                            # wschód skrzydła NE: szczyt nad dachem poprzecznym
            k_nr = _lloyd_lico(F, k_nr, [F.L * .3, F.L * .7], gr)
            k_nr = _szczyt_lloyd(S, g, F, H_LL, 3.4, [luk(F.L * .5, H_LL + .7, .35, H_LL + 1.8)], k_nr, n=2)
        elif nloc[0] > .9:                                            # wschód korpusu, przy schodach: edikula (IMG_2967)
            n_ = max(1, int(round(F.L / 3.2))); osie = [F.L * (i + .5) / n_ for i in range(n_)]
            ed = min(osie, key=lambda u: abs(uv_ns(*F.P(u, 0, 0)[[0, 2]])[1] - 12.5))
            k_nr = _lloyd_lico(F, k_nr, osie, gr, edikula=ed)
        elif nloc[0] < -.9 and vm0 > 7.0:                             # zachód korpusu (zaułek): szczyt-lukarna, drzwi
            n_ = max(1, int(round(F.L / 3.1))); osie = [F.L * (i + .5) / n_ for i in range(n_)]
            dz = min(osie, key=lambda u: gr(u)) if min(gr(u) for u in osie) < .9 else None
            k_nr = _lloyd_lico(F, k_nr, [u for u in osie if u != dz] if dz is not None else osie, gr, drzwi=None)
            um = F.L * .5
            Fz = Lico(S, g, F.o + F.t * (um - 1.7), F.t, F.n, 3.4)
            k_nr = _szczyt_lloyd(S, g, Fz, H_LL, 3.6, [luk(1.1, H_LL + .5, .32, H_LL + 1.9), luk(2.3, H_LL + .5, .32, H_LL + 1.9)], k_nr, n=2)
            for sg in (-1, 1):                                        # daszek za szczytem do połaci
                e = F.t * (1.85 * sg)
                c0 = F.P(um, H_LL, 0) + e; c1 = F.P(um, H_LL + 3.6 - .1, 0); c2 = c1 - F.n * 4.2; c3 = c0 - F.n * 4.2
                polac(S, g, "gb_lupek", [c0 + F.n * .1, c1 + F.n * .1, c2, c3])
        elif nloc[1] > .9:                                            # południe (od Grodzkiej)
            n_ = max(1, int(round(F.L / 3.2)))
            k_nr = _lloyd_lico(F, k_nr, [F.L * (i + .5) / n_ for i in range(n_)], gr)
        else:                                                         # zachód ryzalitu: kondygnacja wieży i drugi szczyt (IMG_2966)
            k_nr = _lloyd_lico(F, k_nr, [F.L * .5], gr)
            if F.L > 4.0:
                k_nr = _wieza_kond(F, k_nr)
                k_nr = _szczyt_lloyd(S, g, F, H_T, 4.6, [luk(F.L * .5, H_T + .6, .32, H_T + 1.8)], k_nr, n=3)
    # dachy: korpus czterospadowy (łupek), skrzydło NE dwuspadowe poprzeczne, hełm ryzalitu
    ye = _dach_kopertowy(S, g, "gb_lupek", -25.7, -14.33, 1.1, 24.0, H_LL, 5.2)
    u0, u1, v0, v1 = -14.33, -10.42, 1.2, 8.65
    vc = (v0 + v1) / 2; kal2 = 3.4
    for sg, vv in ((-1, v0), (1, v1)):
        polac(S, g, "gb_lupek", [P3(-10.42 + .25, vv + sg * .4, H_LL - .3), P3(-10.42 + .25, vc, H_LL + kal2), P3(-18.2, vc, H_LL + kal2), P3(-18.2, vv + sg * .4, H_LL - .3)])
    # ryzalit: dachy dwuspadowe na krzyż za szczytami od Brdy i od zaułka, na skrzyżowaniu smukły łupkowy hełm (IMG_2966)
    ru0, ru1, rv0, rv1 = -26.65, -20.49, .3, 6.0; uc_, vc_ = (ru0 + ru1) / 2, (rv0 + rv1) / 2; kr = 3.8
    for a_, b_ in ((ru0 - .2, uc_), (ru1 + .2, uc_)):                  # kalenica N–S
        polac(S, g, "gb_lupek", [P3(a_, rv0 + .2, H_T), P3(b_, rv0 + .2, H_T + kr), P3(b_, rv1 + .2, H_T + kr), P3(a_, rv1 + .2, H_T)])
    for a_, b_ in ((rv0 - .2, vc_), (rv1 + .2, vc_)):                  # kalenica W–E
        polac(S, g, "gb_lupek", [P3(ru0 + .2, a_, H_T), P3(ru0 + .2, b_, H_T + kr), P3(ru1 - .2, b_, H_T + kr), P3(ru1 - .2, a_, H_T)])
    dach(S, g, poly_ns([(ru0, rv0), (ru1, rv0), (ru1, rv1), (ru0, rv1)]), H_T - .02, mat="gb_lupek")
    Pr = poly_ns([(ru0, rv0), (ru1, rv0), (ru1, rv1), (ru0, rv1)])
    for a_, b_ in (((ru1, rv0), (ru1, rv1)), ((ru1, rv1), (ru0, rv1))):   # ściany wieży nad dachem korpusu (wsch., płd.)
        Fw = lico(S, g, Pr, P_ns(*a_), P_ns(*b_)); Fw.sciana("gb_lloyd_cegla", H_LL - 1.0, H_T)
        Fw.gzyms("gb_piaskowiec", -.05, Fw.L + .05, H_T - .35, [(.12, .1), (.16, .26), (.08, .34)])
        k_nr = _szczyt_lloyd(S, g, Fw, H_T, 4.6, [luk(Fw.L * .5, H_T + .6, .32, H_T + 1.8)], k_nr, n=3, pinakle=False)
    hb = H_T + kr - .4; w2 = .85
    c = [P3(uc_ - w2, vc_ - w2, hb), P3(uc_ + w2, vc_ - w2, hb), P3(uc_ + w2, vc_ + w2, hb), P3(uc_ - w2, vc_ + w2, hb)]
    S.box(g, "gb_lupek", P3(uc_ - w2 + .05, vc_ - w2 + .05, hb - 1.2), T3, UP, N3, 2 * w2 - .1, 1.25, 2 * w2 - .1)
    apex = P3(uc_, vc_, hb + 4.6)
    for i in range(4): polac(S, g, "gb_lupek", [c[i], c[(i + 1) % 4], apex])
    stozek(S, g, "gb_alu", apex, apex + UP * 1.1, .06, .01, seg=6)
    S.rura(g, "gb_alu", apex + UP * .5, apex + UP * .62, .1, seg=8, kapsle=True)
    # lukarny łupkowe: połać zachodnia i wschodnia korpusu (IMG_2966, 2968)
    sp = 5.2 / ((-14.33 + 25.7) / 2)
    for v in (9.2, 19.5):
        k_nr = _lukarna(S, g, P3(-25.7 - .45, v, ye), N3, T3, sp, 1.6, 1.3, 1.25, k_nr)
    for v in (13.0, 19.0):
        k_nr = _lukarna(S, g, P3(-14.33 + .45, v, ye), -N3, -T3, sp, 1.6, 1.3, 1.25, k_nr)
    for u in (-24.0, -16.3):                                            # kominy
        S.box(g, "gb_lloyd_cegla", P3(u, 16.0, H_LL + 3.2), T3, UP, N3, .6, 3.0, .8)
        S.box(g, "gb_piaskowiec", P3(u - .08, 15.92, H_LL + 6.2), T3, UP, N3, .76, .12, .96)
    return k_nr


# ------------------------------------------------------------------------------------------------- Nowe Spichrze
NS_SKRZ = {"szklo": (0.0, 15.17, 25.0), "terakota": (18.24, 33.59, 24.84)}
NS_KLATKA = (15.17, 18.24, 1.18, 23.72)
NS_HW, NS_HT = 12.0, 21.0
NS_KOND = [4.0 + 3.3 * k for k in range(6)]


def _profil(L, n=16):
    """Przekrój skrzydła w układzie lica (u 0…L): ściany pionowe do NS_HW, półelipsa do NS_HT."""
    a = L / 2; b = NS_HT - NS_HW
    return [(0.0, 0.0)] + [(a + a * math.cos(t), NS_HW + b * math.sin(t)) for t in np.linspace(math.pi, 0, n + 1)] + [(L, 0.0)]


def _polszer(L, y):
    a = L / 2; b = NS_HT - NS_HW
    if y <= NS_HW: return a
    f = (y - NS_HW) / b
    return a * math.sqrt(max(0.0, 1 - f * f))


def _tafle(S, g, F, obszar, ub, yb, k_nr):
    """Tafle szkła ściany osłonowej: komórki siatki (granice słupków ub, rygli yb) przycięte do obszaru; każda tafla to
    szyba okna miasta (materiał okno: odbicie nieba wg Fresnela, biuro za szybą). Zwraca (k_nr, suma tafli)."""
    from zabytki import szyba
    taf = []
    for u0, u1 in zip(ub, ub[1:]):
        for y0, y1 in zip(yb, yb[1:]):
            q = box(u0, y0, u1, y1).intersection(obszar)
            for c in ([q] if q.geom_type == "Polygon" else [p for p in getattr(q, "geoms", []) if p.geom_type == "Polygon"]):
                if c.area < .15: continue
                szyba(S, g, F.o, F.t, F.n, c, .03, k_nr); k_nr += 1; taf.append(c)
    return k_nr, (unary_union(taf) if taf else Polygon())


def spichrze(S, g, P, k_nr):
    """Nowe Spichrze w układzie NS, y = 0 na pomoście (IMG_2971–2979)."""
    for rodz, (u0, u1, Vd) in NS_SKRZ.items():
        Lw = u1 - u0; a = Lw / 2; b = NS_HT - NS_HW
        Pw = poly_ns([(u0, 0), (u1, 0), (u1, Vd), (u0, Vd)])
        prof = Polygon(_profil(Lw)).buffer(0)
        szklo = rodz == "szklo"
        mat = "gb_szklo" if szklo else "gb_terakota"
        # 7.12 (właściciel: „ze szkła ten budynek jest chujowy”, „szkło musi być takie same jak tam jest”; Street View z mostu IV 2023):
        # szkło ciemne, przydymione (ściany 45/53/64 sRGB, sklepienie odbija niebo), gęsta siatka CIEMNYCH ram (było jasne alu 7 cm)
        rama = "gb_rama_szkla" if szklo else "gb_alu"
        # czoła (od Brdy i od Grodzkiej)
        for vv in (0.0, Vd):
            F = lico(S, g, Pw, P_ns(u0, vv), P_ns(u1, vv))
            cok = box(0, -1.0, Lw, 2.3 if szklo else 2.4)
            F.relief("gb_zaluzje", cok, .03)
            F.relief("gb_kamien", box(0, -1.0, Lw, .45), .06)
            if szklo:
                # 9.12 19:22 (właściciel, IMG_4250–4254: „złe szkło”): tafle jak okna miasta — odbicie nieba (Fresnel)
                # i biuro za szybą, każda tafla osobno w siatce słupków; tło między taflami w kolorze ram
                ub_ = [0.0] + list(np.arange(1.5, Lw - .5, 1.52)) + [Lw]
                k_nr, taf_ = _tafle(S, g, F, prof.buffer(-.3).difference(cok), ub_, [2.3 + 1.2 * k for k in range(17)], k_nr)
                F.tri(rama, prof.difference(cok).difference(taf_))
                for u in np.arange(1.5, Lw - .5, 1.52):
                    q = box(u - .06, 2.3, u + .06, 30).intersection(prof.buffer(-.3))
                    if not q.is_empty: F.relief(rama, q, .06)
                for y in [2.3] + [2.3 + 1.2 * k for k in range(1, 16)]:
                    q = box(0, y - .05, Lw, y + .05).intersection(prof.buffer(-.3))
                    if not q.is_empty: F.relief(rama, q, .06)
            else:                                                       # pasy okien w czole, węższe ku górze (IMG_2973, 2977)
                okna_ = []
                for y in NS_KOND + [NS_KOND[-1] + 3.3]:
                    hw = min(_polszer(Lw, y + 2.3) - 1.4, a * .64)
                    if hw >= 1.0: okna_.append(box(a - hw, y + 1.0, a + hw, y + 2.3))
                F.tri(mat, prof.difference(cok).difference(unary_union(okna_)))
                for q in okna_:
                    F.okno(q, k_nr, gl=.12, mat_ramy="gb_alu", slupki=list(np.arange(q.bounds[0] + 1.35, q.bounds[2] - .5, 1.35)), rygle=[]); k_nr += 1
                    F.S.box(F.g, "gb_alu", F.P(q.bounds[0] - .05, q.bounds[1] - .1, 0), F.t, UP, F.n, q.bounds[2] - q.bounds[0] + .1, .1, .12, bez=("-z",))
            ob = prof.difference(prof.buffer(-.4)).difference(box(-1, -2, Lw + 1, 2.3 if szklo else 3.4))      # obróbka łuku
            F.relief(rama, ob, .14)
            if szklo and vv == 0.0:                                     # napis BANK na szczycie szklanego skrzydła
                SZ.szyld(F, "gb_szyld_bank", a - 3.4, a + 3.4, 15.4, 17.0, w0=.06)
        # ściany podłużne
        for uu in (u0, u1):
            F = lico(S, g, Pw, P_ns(uu, 0), P_ns(uu, Vd))
            zew = (uu == u0 and szklo) or (uu == u1 and not szklo)
            cok = box(0, -1.0, F.L, 2.3 if szklo else 2.4)
            if szklo:
                otw = []
                if zew:                                                 # wejście z zadaszeniem przy schodach (IMG_2967, 2971)
                    vd = 13.6; ud = vd if abs(uv_ns(*F.P(vd, 0, 0)[[0, 2]])[1] - 13.6) < .5 else F.L - vd
                    yd = H_GORA - H_BUL
                    otw = [box(ud - 1.1, yd, ud + 1.1, yd + 2.6)]
                ub_ = list(np.arange(0, F.L + .01, 1.52)) + ([F.L] if F.L % 1.52 > .2 else [])
                k_nr, taf_ = _tafle(S, g, F, box(0, 2.3, F.L, NS_HW).difference(unary_union(otw).buffer(.1) if otw else Polygon()),
                                    ub_, [2.3 + 1.2 * k for k in range(10)], k_nr)
                F.sciana(rama, 2.3, NS_HW, otw + [taf_])
                F.relief("gb_zaluzje", cok.difference(unary_union(otw).buffer(.02) if otw else Polygon()), .03)
                F.relief("gb_kamien", box(0, -1.0, F.L, .45), .06)
                for u in np.arange(0, F.L + .01, 1.52):
                    F.relief(rama, box(u - .06, 2.3, u + .06, NS_HW).difference(unary_union(otw).buffer(.1) if otw else Polygon()), .06)
                for y in [2.3] + [2.3 + 1.2 * k for k in range(1, 9)]:
                    if y < NS_HW - .1: F.relief(rama, box(0, y - .05, F.L, y + .05).difference(unary_union(otw).buffer(.1) if otw else Polygon()), .06)
                if otw:
                    q = otw[0]; ud = (q.bounds[0] + q.bounds[2]) / 2
                    F.drzwi(q, "gb_szklo", gl=.15, szklo=box(ud - 1.0, q.bounds[1] + .05, ud + 1.0, q.bounds[3] - .1), k_nr=k_nr); k_nr += 1
                    F.relief("gb_alu", q.buffer(.08).difference(q), .06)
                    yz = q.bounds[3] + .35                              # zadaszenie szklane na wspornikach
                    S.box(g, "gb_alu", F.P(ud - 2.2, yz, 0), F.t, UP, F.n, 4.4, .12, 2.3)
                    S.box(g, "gb_szklo_zadaszenie", F.P(ud - 2.15, yz + .12, .05), F.t, UP, F.n, 4.3, .02, 2.2)
                    for s_ in (-1, 1):
                        S.rura(g, "gb_alu", F.P(ud + s_ * 1.9, yz + 1.3, 0), F.P(ud + s_ * 1.9, yz + .12, 2.2), .025, seg=5)
                    SZ.szyld(F, "gb_szyld_bank_male", ud - 1.4, ud + 1.4, yz + .55, yz + 1.15, w0=.04)
            else:
                okna_ = []
                if zew:
                    for y in NS_KOND:
                        for (s0, s1) in ((2.0, 11.4), (13.4, 22.8)):
                            okna_.append(box(s0, y + 1.0, s1, y + 2.3))
                F.sciana("gb_terakota", 2.4, NS_HW, okna_)
                F.relief("gb_zaluzje", cok, .03)
                F.relief("gb_kamien", box(0, -1.0, F.L, .45), .06)
                for q in okna_:
                    F.okno(q, k_nr, gl=.12, mat_ramy="gb_alu", slupki=list(np.arange(q.bounds[0] + 1.35, q.bounds[2] - .5, 1.35)), rygle=[]); k_nr += 1
                    F.S.box(F.g, "gb_alu", F.P(q.bounds[0] - .05, q.bounds[1] - .1, 0), F.t, UP, F.n, q.bounds[2] - q.bounds[0] + .1, .1, .12, bez=("-z",))
            F.relief("gb_alu", box(-.05, NS_HW - .25, F.L + .05, NS_HW + .05), .1)
        # dach łukowy wzdłuż v
        ar = [(u0 + a + a * math.cos(t), NS_HW + b * math.sin(t), t) for t in np.linspace(math.pi, 0, 17)]
        for (ua, ya, ta), (ub, yb, tb) in zip(ar, ar[1:]):
            tm = (ta + tb) / 2; nn = nrm(T3 * (math.cos(tm) / a) + UP * (math.sin(tm) / b))
            if szklo:                                                   # sklepienie: tafle po 1,25 m jak okna (odbija niebo)
                vs_ = list(np.arange(0, Vd, 1.25)) + [Vd]
                for v0_, v1_ in zip(vs_, vs_[1:]):
                    S.quad(g, "okno", P3(ua, v0_, ya), P3(ub, v0_, yb), P3(ub, v1_, yb), P3(ua, v1_, ya), kier=nn,
                           uv1=[(.1 + k_nr, 0), (.9 + k_nr, 0), (.9 + k_nr, 1), (.1 + k_nr, 1)]); k_nr += 1
                continue
            S.quad(g, mat, P3(ua, 0, ya), P3(ub, 0, yb), P3(ub, Vd, yb), P3(ua, Vd, ya), kier=nn)
        for (ua, ya, ta) in ar[1:-1]:                                   # żebra podłużne
            nn = nrm(T3 * (math.cos(ta) / a) + UP * (math.sin(ta) / b))
            S.rura(g, rama, P3(ua, 0, ya) + nn * .04, P3(ua, Vd, ya) + nn * .04, .055 if szklo else .025, seg=5)
        for vv in (np.arange(1.25, Vd - .5, 1.25) if szklo else []):     # żebra poprzeczne szklanego dachu (co 1,25 m jak na zdjęciu)
            for (ua, ya, ta), (ub, yb, tb) in zip(ar, ar[1:]):
                na_ = nrm(T3 * (math.cos(ta) / a) + UP * (math.sin(ta) / b)); nb_ = nrm(T3 * (math.cos(tb) / a) + UP * (math.sin(tb) / b))
                S.rura(g, rama, P3(ua, vv, ya) + na_ * .04, P3(ub, vv, yb) + nb_ * .04, .05, seg=4)
    # klatka schodowa między skrzydłami (ciemna, żaluzje poziome, pionowy pas szkła)
    cu0, cu1, cv0, cv1 = NS_KLATKA; Hk = 18.5
    Pk = poly_ns([(cu0, cv0), (cu1, cv0), (cu1, cv1), (cu0, cv1)])
    for vv in (cv0, cv1):
        F = lico(S, g, Pk, P_ns(cu0, vv), P_ns(cu1, vv))
        pas = box(F.L / 2 - .45, 1.0, F.L / 2 + .45, Hk - 1.0)
        F.sciana("gb_zaluzje", -1.0, Hk, [pas])                        # szare żaluzje poziome (IMG_2973), pionowy pas szkła
        F.tri("gb_szklo", pas, w=-.25)
        for y in np.arange(.3, Hk - .2, .32):
            F.relief("gb_zaluzje", box(.05, y, F.L - .05, y + .12).difference(pas), .05)
        F.relief("gb_alu", box(0, Hk - .3, F.L, Hk), .08)
    dach(S, g, Pk, Hk, mat="papa")
    return k_nr


# ------------------------------------------------------------------------------------------------- PZU, Grodzka 25
def _okna_rzad(F, k_nr, osie, rzedy, w, gr, mat_op="gb_opaska_biala"):
    otw = []
    for u in osie:
        for v0, v1 in rzedy:
            if v0 < gr(u) + .35: continue
            otw.append(box(u - w / 2, v0, u + w / 2, v1))
    return otw


def pzu(S, g, P, Hf, y0, k_nr):
    """Budynek PZU (IMG_2997–2999, 2979): bladozielony tynk, 3 kondygnacje, okna z białymi opaskami, cokół, gzyms;
    dach czterospadowy z czerwonej dachówki z rzędami małych lukarn."""
    from shapely.geometry.polygon import orient
    from stary_port import dach_czterospadowy
    Hh = 10.6
    Q = orient(P, 1.0); pts = list(Q.exterior.coords)
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .3: continue
        F = lico(S, g, P, (x0, z0), (x1, z1)); gr = _grunt(F, Hf, y0)
        n_ = max(1, int(round(F.L / 3.35))); osie = [F.L * (i + .5) / n_ for i in range(n_)]
        otw = _okna_rzad(F, k_nr, osie, ((1.1, 2.8), (4.6, 6.3), (8.0, 9.6)), 1.2, gr)
        F.sciana("gb_pzu", -.6, Hh, otw)
        F.relief("gb_cokol_pzu", box(0, -.6, F.L, .75).difference(unary_union(otw).buffer(.05) if otw else Polygon()), .05)
        for q in otw:
            F.okno(q, k_nr, gl=.18, mat_ramy="pt_rama_jasna", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .45]); k_nr += 1
            F.relief("gb_opaska_biala", q.buffer(.12, join_style=2).difference(q).difference(box(-1, -1, F.L + 1, q.bounds[1])), .035)
            F.S.box(F.g, "gb_opaska_biala", F.P(q.bounds[0] - .14, q.bounds[1] - .09, 0), F.t, UP, F.n, q.bounds[2] - q.bounds[0] + .28, .09, .1, bez=("-z",))
        F.gzyms("gb_opaska_biala", -.05, F.L + .05, 3.75, [(.08, .05), (.06, .1)])
        F.gzyms("gb_opaska_biala", -.05, F.L + .05, Hh - .35, [(.1, .1), (.16, .26), (.09, .34)])
    o, ax, bx, L, Wd = dach_czterospadowy(S, g, P, Hh + .1, 5.0, mat="gb_dachowka")
    s = 5.0 / (Wd / 2)
    for f in np.linspace(.14, .86, 7):                                  # rzędy małych lukarn na obu połaciach dłuższych
        k_nr = _lukarna(S, g, o + ax * (L * f) + UP * 0, ax, bx, s, 1.3, 1.0, .95, k_nr, mat="gb_dachowka", mat_dach="gb_dachowka")
        k_nr = _lukarna(S, g, o + ax * (L * f) + bx * Wd, -ax, -bx, s, 1.3, 1.0, .95, k_nr, mat="gb_dachowka", mat_dach="gb_dachowka")
    return k_nr


def g25(S, g, P, Hf, y0, k_nr):
    """Grodzka 25 (IMG_2998–2999): parterowy, kremowy tynk, dach dwuspadowy z dachówki, szczyt od Brdy."""
    from shapely.geometry.polygon import orient
    from pierzeja_pn import dach_spadzisty
    Hh = 3.9
    Q = orient(P, 1.0); pts = list(Q.exterior.coords)
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .3: continue
        F = lico(S, g, P, (x0, z0), (x1, z1)); gr = _grunt(F, Hf, y0)
        n_ = int(F.L // 3.4) if F.L > 12 else 0
        osie = [F.L * (i + .5) / n_ for i in range(n_)] if n_ else []
        otw = _okna_rzad(F, k_nr, osie, ((1.0, 2.5),), 1.0, gr)
        F.sciana("gb_g25", -.6, Hh, otw)
        F.relief("gb_cokol_pzu", box(0, -.6, F.L, .5).difference(unary_union(otw).buffer(.05) if otw else Polygon()), .04)
        for q in otw:
            F.okno(q, k_nr, gl=.16, mat_ramy="pt_rama_jasna"); k_nr += 1
            F.relief("gb_opaska_biala", q.buffer(.1, join_style=2).difference(q).difference(box(-1, -1, F.L + 1, q.bounds[1])), .03)
        F.gzyms("gb_opaska_biala", -.05, F.L + .05, Hh - .25, [(.08, .08), (.1, .18)])
    dach(S, g, P, Hh, mat="papa")
    F = lico(S, g, P, (162.28, -251.2), (147.44, -286.87))
    dach_spadzisty(F, P, Hh, kal=3.3, D_max=8.6, okap=.4, mat="gb_dachowka")
    return k_nr


# ------------------------------------------------------------------------------------------------- drugi rząd: Grodzka 18–20, teatr
# Grodzka 18 i 20 (IMG_2962b, 2963, 2967, 2969): gmachy z czerwonej cegły, 4 kondygnacje nad wysokim parterem, okna parami
# w białych ramach, fryz z łuczków pod gzymsem, attyka z blankami; ryzality ze schodkowymi szczytami i rzędem okien
# półkolistych na najwyższej kondygnacji, w parterze arkady (3 łuki). Teatr (Grodzka 14, IMG_2962b–2964; nazwa zmieniona:
# TEATR): ciemnoszara bryła z pionowym panelem mozaiki i siatką wysokich okien, wejście z daszkiem; przed nim od Grodzkiej
# parterowe skrzydło z muru pruskiego (białe pola, ciemne belki z krzyżami), dach z czerwonej dachówki.
H_G18 = 16.2


def _blanki(S, g, F, v, h=.9, krok=1.1, mat="gb_lloyd_cegla"):
    """Attyka z blankami: pas muru i zęby co krok."""
    F.relief(mat, box(-.05, v, F.L + .05, v + .45), .05)
    for u in np.arange(.15, F.L - .4, krok):
        S.box(g, mat, F.P(u, v + .45, .05), F.t, UP, -F.n, krok * .5, h - .45, .45)


def _fryz_luczki(F, u0, u1, v, mat="gb_lloyd_cegla"):
    for u in np.arange(u0 + .1, u1 - .4, .55):
        F.relief(mat, luk(u + .25, v - .45, .22, v - .2).difference(luk(u + .25, v - .45, .12, v - .2)).union(box(u + .02, v - .2, u + .48, v)), .07)
    F.gzyms(mat, u0, u1, v, [(.12, .14), (.1, .26)])


def ceglany_gmach(S, g, P, Hf, y0, k_nr, ryzalit=(), H=H_G18):
    """Gmach ceglany Grodzkiej 18/20: lica po obrysie (bez ścian wspólnych z sąsiadem), ryzalit (x, z środka lica)."""
    from shapely.geometry.polygon import orient
    P = P.simplify(.25, preserve_topology=True)
    Q = orient(P, 1.0); pts = list(Q.exterior.coords)
    rz = [(4.4, 6.9), (6.0, 8.1), (9.7, 11.8), (13.4, 15.2)]
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .3: continue
        F = lico(S, g, P, (x0, z0), (x1, z1)); gr = _grunt(F, Hf, y0); L = F.L
        if L < 2.5:
            F.sciana("gb_cegla_gmach", -1.0, H); F.gzyms("gb_lloyd_cegla", -.05, L + .05, H - .6, [(.12, .14)]); continue
        rz_ = [p for p in ryzalit if LineString([(x0, z0), (x1, z1)]).distance(Point(*p)) < 1.0]
        jest_ryz = bool(rz_) and L > 9; rw = 7.2
        uc = min(max(float(np.dot(np.array([rz_[0][0] - F.o[0], rz_[0][1] - F.o[2]]), F.t[[0, 2]])), rw / 2 + .4), L - rw / 2 - .4) if jest_ryz else L / 2
        n_ = max(1, int(round(L / 3.6))); osie = [L * (i + .5) / n_ for i in range(n_)]
        if jest_ryz: osie = [u for u in osie if abs(u - uc) > rw / 2 + .6] + [uc - 2.2, uc, uc + 2.2]
        otw = []; okna_ = []
        for u in osie:
            w_ryz = jest_ryz and abs(u - uc) < rw / 2
            for k, (a, b) in enumerate([(1.4, 3.6)] + [(v0, v0 + 2.2) for v0 in (5.6, 9.3, 13.0)]):
                if a < gr(u) + .35: continue
                if w_ryz and k == 3:
                    q = luk(u, a - .3, .55, b + .1 - .55); okna_.append(("luk", q, u))
                elif w_ryz and k == 0:
                    q = luk(u, max(0.0, gr(u)), .75, max(0.0, gr(u)) + 2.9); okna_.append(("drzwi", q, u))
                else:
                    for du in (-.5, .5):
                        q = box(u + du - .36, a, u + du + .36, b); okna_.append(("ok", q, u))
                otw.append(q)
        F.sciana("gb_cegla_gmach", -1.0, H, otw)
        for rodz, q, u in okna_:
            if rodz == "drzwi":
                F.drzwi(q, "r14_drzwi_braz", gl=.35, k_nr=k_nr); k_nr += 1
            else:
                F.okno(q, k_nr, gl=.2, mat_ramy="pt_rama_jasna", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[q.bounds[3] - .5]); k_nr += 1
                F.S.box(F.g, "gb_piaskowiec", F.P(q.bounds[0] - .06, q.bounds[1] - .1, 0), F.t, UP, F.n, q.bounds[2] - q.bounds[0] + .12, .1, .1, bez=("-z",))
            if rodz != "ok": F.relief("gb_lloyd_cegla", q.buffer(.2).difference(q).difference(box(-1, -9, L + 1, q.bounds[1])), .06)
        F.relief("gb_cokol_pzu", box(0, -1.0, L, .9).difference(unary_union(otw).buffer(.03) if otw else Polygon()), .05)
        for v in (4.7, 8.4, 12.1): F.gzyms("gb_lloyd_cegla", -.05, L + .05, v, [(.1, .06)])
        _fryz_luczki(F, 0, L, H - .4)
        _blanki(S, g, F, H - .15)
        if jest_ryz:                                                    # ryzalit: lizeny i schodkowy szczyt (IMG_2967, 2962b)
            for u_ in (uc - rw / 2, uc + rw / 2):
                F.relief("gb_lloyd_cegla", box(u_ - .35, -1.0, u_ + .35, H + 1.8), .3)
                p = F.P(u_, H + 1.8, .3)
                S.box(g, "gb_lloyd_cegla", p - F.t * .45 - F.n * .1, F.t, UP, -F.n, .9, .9, .9)
            sz = Polygon([(uc - rw / 2, H), (uc + rw / 2, H), (uc + rw / 2, H + .8), (uc + 2.4, H + .8), (uc + 2.4, H + 1.6), (uc + 1.2, H + 1.6),
                          (uc + 1.2, H + 2.4), (uc - 1.2, H + 2.4), (uc - 1.2, H + 1.6), (uc - 2.4, H + 1.6), (uc - 2.4, H + .8), (uc - rw / 2, H + .8)])
            k_nr = szczyt(F, 0, L, H, sz, "gb_cegla_gmach", [], k_nr, gr=.45)
            F.relief("gb_piaskowiec", sz.difference(sz.buffer(-.12)).difference(box(-1, H - 1, L + 1, H + .05)), .05)
    dach(S, g, P, H - .1, mat="papa")
    return k_nr


def _mozaika(F, u0, u1, v0, v1, nu=6, nv=14):
    """Panel mozaiki na licu teatru (IMG_2962b zbliżenie): siatka ramek z ciemnego metalu, w polach płytki
    srebrne / jasnoszare / białe / grafitowe (szkło i blacha), nie kolorowe."""
    import random
    R = random.Random(14)
    F.relief("gb_mozaika_rama", box(u0 - .1, v0 - .1, u1 + .1, v1 + .1), .04)
    du, dv = (u1 - u0) / nu, (v1 - v0) / nv
    for i in range(nu):
        for j in range(nv):
            m = R.choice(["gb_mozaika_b", "gb_mozaika_s", "gb_mozaika_b", "gb_mozaika_z", "gb_mozaika_n", "gb_mozaika_s"])
            a, b = u0 + i * du, v0 + j * dv
            F.relief(m, box(a + .06, b + .06, a + du - .06, b + dv - .06), .04, w0=.04)


MOZAIKA_2025 = False        # 2.12 17:30: stan z 2023 — na licu teatru pusta płycina w ramce (mozaika dopiero w 2025)
Z_SALA = -227.0             # granica bryły frontowej (szara, 2 rzędy okien) i starej sali (biały tynk, okna łukowe; IMG_3239)
H_TEATR, H_SALA = 12.6, 9.6
# dom z muru pruskiego, Grodzka 16 (IMG_3249 z przodu): słupy (ułamki długości od wschodu), pola dolne i górne
DOM_SLUPY = [0, .072, .144, .216, .288, .360, .432, .504, .583, .693, .765, .837, .905, .951, 1.0]
DOM_DOL = "XWXWXWXDXWXWXX"
DOM_GORA = ".X.X.X.X.X.X.."
DOM_V = dict(cokol=.6, podwal=.75, rygiel=2.35, gora=2.5, oczep=3.4, gzyms=3.55, H=3.9)


def _wierzch_lica(F, mat, v0, v1, d=.08):
    F.relief(mat, box(-.03, v0, F.L + .03, v1), d)


def teatr(S, g, P, Hf, y0, k_nr):
    """Teatr (Grodzka 14) w stanie z 2023 (IMG_3244, 3249, 3275–3277, 3239; wcześniej IMG_2962b):
    • bryła frontowa (szara, Ht 12,6, do z −227): od Rybiego Rynku pusta płycina w ramce, część okienna 4 osie × 2 rzędy
      z roletami i mlecznymi panelami, przeszklony parter z pasem i napisem; narożnik NW ścięty z wejściem pod daszkiem;
      od Podwala 2 pionowe pasy wąskich okien przy narożniku; cokół z jasnych płyt;
    • stara sala (biały tynk, H 9,6): okna łukowe w opaskach z kluczem co ~3,6 m, gzyms koronujący, szary cokół;
    • dom z muru pruskiego od Grodzkiej (nr 16): 14 pól, okna i drzwi jak na zdjęciu, dach czterospadowy przy wschodzie."""
    from shapely.geometry.polygon import orient
    skrz = P.intersection(box(-39.6, -221.0, -24.0, -205.0))
    skrz = max(getattr(skrz, "geoms", [skrz]), key=lambda q: q.area)
    reszta = P.difference(skrz.buffer(.02)).buffer(-.01).buffer(.01)
    reszta = max(getattr(reszta, "geoms", [reszta]), key=lambda q: q.area)
    def _naj(q): return max(getattr(q, "geoms", [q]), key=lambda r: r.area)
    front = _naj(reszta.intersection(box(-70.0, Z_SALA, 0.0, -200.0)))
    sala = _naj(reszta.intersection(box(-70.0, -270.0, 0.0, Z_SALA)))
    Ht = H_TEATR
    for (x0, z0), (x1, z1) in zip(list(orient(front, 1.0).exterior.coords), list(orient(front, 1.0).exterior.coords)[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .3: continue
        mid = Point((x0 + x1) / 2, (z0 + z1) / 2)
        if skrz.boundary.distance(mid) < .1 or (abs(z0 - Z_SALA) < .05 and abs(z1 - Z_SALA) < .05): continue
        F = lico(S, g, front, (x0, z0), (x1, z1)); gr = _grunt(F, Hf, y0); L = F.L
        polnoc = abs(F.n[2] - 1.0) < .25 and L > 12
        faza = L < 4.0 and F.n[0] < -.3 and F.n[2] > .3
        zach = F.n[0] < -.85 and L > 6
        if polnoc:                                                    # lico od Rybiego Rynku
            uw0, uw1 = L - 8.9, L - .3
            osie = [L - 8.3 + 2.1 * i for i in range(4)]
            gorne = [box(u, 7.4, u + 1.4, 12.0) for u in osie]
            dolne = [box(u, 4.1, u + 1.4, 6.8) for u in osie]
            parter = box(uw0 + .2, max(gr(L - 4.5), 0.0), uw1 - .2, 3.15)
            F.sciana("gb_teatr", -1.0, Ht, gorne + dolne + [parter])
            F.relief("gb_teatr_ciemny", box(uw0, 3.15, uw1, Ht).difference(unary_union(gorne + dolne).buffer(.02, join_style=2)), .18)
            for q in gorne:
                F.okno(box(*q.bounds[:3], 9.9), k_nr, gl=.12, mat_ramy="gb_teatr_rama", slupki=[], rygle=[]); k_nr += 1
                F.osciez("gb_teatr_ciemny", q, .3)
                Lico(S, g, F.o - F.n * .1, F.t, F.n, L).tri("gb_mleczne", box(q.bounds[0], 9.9, q.bounds[2], 12.0))
                F.relief("gb_roleta", box(q.bounds[0] + .04, 7.45, q.bounds[2] - .04, 8.25), .02, w0=-.12)
                F.relief("gb_opaska_biala", q.buffer(.1, join_style=2).difference(q), .06, w0=.18)
            for q in dolne:
                F.okno(q, k_nr, gl=.12, mat_ramy="gb_teatr_rama", slupki=[], rygle=[]); k_nr += 1
                F.relief("gb_roleta", box(q.bounds[0] + .04, 5.4, q.bounds[2] - .04, 6.75), .02, w0=-.12)
                F.relief("gb_opaska_biala", q.buffer(.16, join_style=2).difference(q), .08, w0=.18)
            F.drzwi(parter, "gb_teatr_ciemny", gl=1.1, k_nr=k_nr,
                    szklo=box(parter.bounds[0] + .15, parter.bounds[1] + .05, parter.bounds[2] - .15, parter.bounds[3] - .2)); k_nr += 1
            for u in np.linspace(parter.bounds[0] + .15, parter.bounds[2] - .15, 6):
                S.box(g, "gb_teatr_rama", F.P(u - .04, parter.bounds[1], -1.05), F.t, UP, F.n, .08, parter.bounds[3] - parter.bounds[1], .08)
            F.relief("gb_teatr_ciemny", box(uw0, 3.15, uw1, 3.95), .35, w0=.18)
            SZ.szyld(F, "gb_szyld_teatr", uw0 + 1.0, uw0 + 4.6, 3.3, 3.85, w0=.55)
            if MOZAIKA_2025:
                _mozaika(F, 2.0, 5.3, 2.8, 10.9)
            else:                                                     # pusta płycina w jasnej ramce (IMG_3244, 3249, 3276)
                F.relief("gb_teatr_rama", box(1.7, 2.5, 5.6, 11.2).difference(box(1.82, 2.62, 5.48, 11.08)), .04)
            F.relief("gb_teatr_ciemny", box(-.05, Ht - .9, uw0, Ht), .1)
        elif faza:                                                    # ścięty narożnik NW: wejście pod daszkiem
            wej = box(.25, max(gr(L / 2), 0.0), L - .25, 3.15)
            F.sciana("gb_teatr", -1.0, Ht, [wej])
            F.drzwi(wej, "gb_teatr_ciemny", gl=.6, k_nr=k_nr, szklo=box(.35, wej.bounds[1] + .05, L - .35, 3.0)); k_nr += 1
            S.box(g, "gb_teatr_ciemny", F.P(-.4, 3.2, 0), F.t, UP, F.n, L + .8, .25, 1.6)
        elif zach:                                                    # od Podwala: 2 pasy wąskich okien przy narożniku (północ)
            okna_ = [box(u, v, u + .9, v + 2.1) for u in (L - 3.4, L - 2.0) for v in (4.3, 7.0, 9.7)]
            F.sciana("gb_teatr", -1.0, Ht, okna_)
            F.relief("gb_teatr_ciemny", box(L - 3.75, 3.9, L - .75, 12.0).difference(unary_union(okna_).buffer(.02, join_style=2)), .06)
            for q in okna_: F.okno(q, k_nr, gl=.2, mat_ramy="gb_teatr_rama", slupki=[], rygle=[]); k_nr += 1
        else:
            F.sciana("gb_teatr", -1.0, Ht, [])
        F.relief("gb_teatr_cokol", box(-.03, -1.0, L + .03, .85), .04)
        F.relief("gb_teatr_rama", box(-.05, Ht - .35, L + .05, Ht), .08)
    dach(S, g, front, Ht - .05, mat="papa")
    # 19:19 (właściciel: „ten budynek, gdzie uciąłeś”; IMG_3239, 3224, 3226): część południowa teatru —
    #  • skrzydło przy Podwalu: parter biały z oknami łukowymi w opaskach z „brwiami”, szary gzyms na 6,9 m, piętro szare
    #    z wysokimi oknami nad łukami, gzyms koronujący na 12,2 m;
    #  • wieża sceny (x ≥ −48): szara, 15,5 m, od południa szczyt do 18,5 m z rysunkiem masek (linie), wrota rozładunkowe;
    #  • przybudówka przy uskoku od Podwala (z < −251, x < −48): szara, 3,6 m.
    def _cz(q): return max(getattr(q, "geoms", [q]), key=lambda r: r.area) if not q.is_empty else q
    hala = _cz(sala.intersection(box(-70.0, -251.06, -48.0, -200.0)))
    scena = _cz(sala.intersection(box(-48.0, -270.0, 0.0, -200.0)))
    przyb = _cz(sala.intersection(box(-70.0, -270.0, -48.0, -251.06)))
    H_HALA, H_PARTER, H_SCENA, H_SZCZYT, H_PRZYB = 12.2, 6.9, 15.5, 18.5, 3.6
    for (x0, z0), (x1, z1) in zip(list(orient(hala, 1.0).exterior.coords), list(orient(hala, 1.0).exterior.coords)[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .3: continue
        mid = Point((x0 + x1) / 2, (z0 + z1) / 2)
        if scena.boundary.distance(mid) < .1 or abs((z0 + z1) / 2 - Z_SALA) < .05: continue
        F = lico(S, g, hala, (x0, z0), (x1, z1)); gr = _grunt(F, Hf, y0); L = F.L
        podwale = F.n[0] < -.8 and L > 6
        osie = [L - 5.5 - 3.3 * i for i in range(int((L - 6.5) // 3.3) + 1)] if podwale else []   # narożnik płd. bez okien
        lk = [luk(u, 2.0, .62, 5.0) for u in osie if gr(u) < 1.4]
        gora = [box(u - .45, 8.0, u + .45, 10.9) for u in osie]
        F.sciana("gb_teatr_bialy", -1.0, H_PARTER, lk)
        F.sciana("gb_teatr", H_PARTER, H_HALA, gora)
        for u in osie:
            if gr(u) < 1.4:
                _okno_luk(F, k_nr, u, 2.0, 5.62, 1.24, rama="pt_rama_jasna", opaska="gb_teatr_opaska", klucz=False); k_nr += 1
                F.relief("gb_teatr_opaska", Polygon([(u - .95, 5.95), (u, 6.45), (u + .95, 5.95), (u + .8, 5.85), (u, 6.25), (u - .8, 5.85)]), .1)
        for q in gora:
            F.okno(q, k_nr, gl=.15, mat_ramy="gb_teatr_rama", slupki=[], rygle=[9.9]); k_nr += 1
            F.relief("gb_teatr_rama", q.buffer(.08, join_style=2).difference(q), .04)
        F.relief("gb_teatr_cokol", box(-.03, -1.0, L + .03, .95), .05)
        F.gzyms("gb_teatr_opaska", -.05, L + .05, H_PARTER - .25, [(.15, .06), (.12, .14), (.1, .24)])
        F.gzyms("gb_teatr_rama", -.05, L + .05, H_HALA - .45, [(.15, .08), (.15, .2), (.15, .32)])
    dach(S, g, hala, H_HALA - .05, mat="papa")
    # wieża sceny
    for (x0, z0), (x1, z1) in zip(list(orient(scena, 1.0).exterior.coords), list(orient(scena, 1.0).exterior.coords)[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .3: continue
        mid = Point((x0 + x1) / 2, (z0 + z1) / 2)
        if hala.boundary.distance(mid) < .1 or abs((z0 + z1) / 2 - Z_SALA) < .05: continue
        F = lico(S, g, scena, (x0, z0), (x1, z1)); gr = _grunt(F, Hf, y0); L = F.L
        pd = F.n[2] < -.8 and L > 10
        wrota = [box(L * .62, max(gr(L * .62), 0.0), L * .62 + 4.2, 4.6)] if pd else []
        F.sciana("gb_teatr", -1.0, H_SCENA, wrota)
        for q in wrota:
            F.drzwi(q, "gb_zaluzje", gl=.3)
            F.relief("gb_teatr_ciemny", q.buffer(.25, join_style=2).difference(q), .08)
        F.relief("gb_teatr_cokol", box(-.03, -1.0, L + .03, .6), .04)
        if pd:                                                            # szczyt od południa i rysunek masek z listew
            szc = Polygon([(-.01, H_SCENA), (L + .01, H_SCENA), (L / 2, H_SZCZYT)])
            F.tri("gb_teatr", szc)
            F.relief("gb_teatr_rama", szc.exterior.buffer(.12).intersection(szc.buffer(.12)).difference(box(-1, -5, L + 1, H_SCENA - .01)), .1)
            for pts in ([(L * .30, 9.0), (L * .44, 12.2), (L * .58, 9.6), (L * .44, 6.6), (L * .30, 9.0)],
                        [(L * .48, 8.2), (L * .64, 11.0), (L * .74, 8.0), (L * .60, 5.6), (L * .48, 8.2)],
                        [(L * .12, 2.0), (L * .12, 13.5)], [(L * .88, 2.0), (L * .88, 13.5)]):
                F.relief("gb_teatr_opaska", LineString(pts).buffer(.06, cap_style=2), .03)
        F.gzyms("gb_teatr_rama", -.05, L + .05, H_SCENA - .4, [(.2, .1), (.2, .22)])
    x0_, z0_, x1_, z1_ = scena.bounds
    A = np.array; zk = (z0_ + z1_) / 2; xm = (x0_ + x1_) / 2
    # dach dwuspadowy z kalenicą wzdłuż z (szczyt od południa): połacie na wschód i zachód
    polac(S, g, "gb_teatr_ciemny", [A([x0_, H_SCENA, z0_]), A([xm, H_SZCZYT, z0_]), A([xm, H_SZCZYT, z1_]), A([x0_, H_SCENA, z1_])])
    polac(S, g, "gb_teatr_ciemny", [A([x1_, H_SCENA, z0_]), A([x1_, H_SCENA, z1_]), A([xm, H_SZCZYT, z1_]), A([xm, H_SZCZYT, z0_])])
    plaski_wielokat(S, g, "gb_teatr", [A([x0_, H_SCENA, z1_]), A([xm, H_SZCZYT, z1_]), A([x1_, H_SCENA, z1_])], A([0., 0., 1.]))
    dach(S, g, scena, H_SCENA - .05, mat="papa")
    if not przyb.is_empty and przyb.area > 2.0:
        for (x0, z0), (x1, z1) in zip(list(orient(przyb, 1.0).exterior.coords), list(orient(przyb, 1.0).exterior.coords)[1:]):
            if math.hypot(x1 - x0, z1 - z0) < .3: continue
            F = lico(S, g, przyb, (x0, z0), (x1, z1)); F.sciana("gb_teatr", -1.0, H_PRZYB, [])
            F.relief("gb_teatr_rama", box(-.03, H_PRZYB - .25, F.L + .03, H_PRZYB), .06)
        dach(S, g, przyb, H_PRZYB - .05, mat="papa")
    k_nr = dom_grodzka16(S, g, skrz, Hf, y0, k_nr)
    return k_nr


def dom_grodzka16(S, g, skrz, Hf, y0, k_nr):
    """Dom z muru pruskiego, Grodzka 16 (IMG_3249, 3276): biały cokół, podwalina, 14 pól — w dolnym rzędzie okna (białe
    ramy), krzyże i drzwi z ciemnego drewna, w górnym krzyże co drugie pole; biały gzyms pod okapem; dach z czerwonej
    dachówki, czterospadowy od wschodu, od zachodu przy ścianie teatru."""
    from shapely.geometry.polygon import orient
    V = DOM_V; Hs = V["H"]
    x0, z0, x1, z1 = skrz.bounds
    for (a0, b0), (a1, b1) in zip(list(orient(skrz, 1.0).exterior.coords), list(orient(skrz, 1.0).exterior.coords)[1:]):
        if math.hypot(a1 - a0, b1 - b0) < .3: continue
        if abs(a0 - x0) < .05 and abs(a1 - x0) < .05: continue          # ściana przy teatrze
        F = lico(S, g, skrz, (a0, b0), (a1, b1)); L = F.L; gr = _grunt(F, Hf, y0)
        front = F.n[2] > .8 and L > 8
        sl = [f * L for f in DOM_SLUPY] if front else list(np.linspace(0, L, max(2, int(round(L / 1.1))) + 1))
        dol = DOM_DOL if front else "".join("XW"[i % 2] if F.n[0] > .5 else "X" for i in range(len(sl) - 1))
        gora = DOM_GORA if front else "".join(".X"[i % 2] for i in range(len(sl) - 1))
        otw = []
        for i, (ua, ub) in enumerate(zip(sl, sl[1:])):
            if dol[i] == "W": otw.append(box(ua + .16, 1.0, ub - .16, 2.2))
            if dol[i] == "D": otw.append(box(ua + .1, max(gr((ua + ub) / 2), -.2), ub - .1, V["rygiel"]))
        F.sciana("gb_mur_bialy", -1.0, Hs, otw)
        for i, (ua, ub) in enumerate(zip(sl, sl[1:])):
            if dol[i] == "W":
                q = box(ua + .16, 1.0, ub - .16, 2.2)
                F.okno(q, k_nr, gl=.1, mat_ramy="pt_rama_jasna", slupki=[(ua + ub) / 2], rygle=[2.2 - .38]); k_nr += 1
            elif dol[i] == "D":
                F.drzwi(box(ua + .1, max(gr((ua + ub) / 2), -.2), ub - .1, V["rygiel"]), "gb_drzwi", gl=.08)
        F.relief("gb_dom_cokol", box(-.02, -1.0, L + .02, V["cokol"]), .05)
        for va, vb in ((V["cokol"], V["podwal"]), (V["rygiel"], V["gora"]), (V["oczep"], V["gzyms"])):
            F.relief("belka_ciemna", box(-.02, va, L + .02, vb).difference(unary_union(otw)), .04)
        for u in sl: F.relief("belka_ciemna", box(u - .09, V["podwal"], u + .09, V["oczep"]), .04)
        for i, (ua, ub) in enumerate(zip(sl, sl[1:])):
            for rz, (va, vb) in ((dol[i], (V["podwal"], V["rygiel"])), (gora[i], (V["gora"], V["oczep"]))):
                if rz != "X": continue
                for p_, q_ in (((ua + .09, va), (ub - .09, vb)), ((ub - .09, va), (ua + .09, vb))):
                    F.relief("belka_ciemna", LineString([p_, q_]).buffer(.065, cap_style=2).intersection(box(ua + .09, va, ub - .09, vb)), .035)
        F.relief("gb_opaska_biala", box(-.1, V["gzyms"], L + .1, Hs), .14)
    # dach: okap 0,4 m z północy, wschodu i południa; kalenica wzdłuż x, czterospadowy od wschodu
    kal, ok = 3.0, .4
    ye, zr = y0 * 0 + Hs, (z0 + z1) / 2
    D = (z1 - z0) + 2 * ok; xe = x1 + ok; xr = xe - D / 2
    A = np.array; N1, N2 = z1 + ok, z0 - ok
    polac(S, g, "gb_dachowka", [A([x0, ye, N1]), A([xe, ye, N1]), A([xr, ye + kal, zr]), A([x0, ye + kal, zr])])
    polac(S, g, "gb_dachowka", [A([x0, ye, N2]), A([x0, ye + kal, zr]), A([xr, ye + kal, zr]), A([xe, ye, N2])])
    polac(S, g, "gb_dachowka", [A([xe, ye, N1]), A([xe, ye, N2]), A([xr, ye + kal, zr])])
    plaski_wielokat(S, g, "gb_mur_bialy", [A([x0, ye, N1]), A([x0, ye + kal, zr]), A([x0, ye, N2])], A([1., 0., 0.]))
    plaski_wielokat(S, g, "deska_podbitka", [A([x0, ye - .01, N1]), A([xe, ye - .01, N1]), A([xe, ye - .01, N2]), A([x0, ye - .01, N2])], -UP)
    return k_nr


def sowa(S, g, P, Hf, y0, k_nr):
    """Rezydencja (Grodzka 12, hotel; nazwa zmieniona; IMG_3242–3243, 3245, 3247): jasna cegła klinkierowa, parter
    w ciemnych płytach z dużymi przeszkleniami, 3 piętra okien w ciemnych ramach parami, pas ściany kurtynowej na licu
    od Podwala, przeszklony zaokrąglony narożnik od Rybiego Rynku, ostatnie piętro z balkonami (czarne balustrady),
    attyka z balustradą dachową, napis z literami na attyce."""
    from shapely.geometry.polygon import orient
    Ht, Hp = 16.8, 4.0
    kond = [(4.0, 7.2), (7.2, 10.4), (10.4, 13.6), (13.6, 16.3)]
    Q = orient(P, 1.0); pts = list(Q.exterior.coords)
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .25: continue
        F = lico(S, g, P, (x0, z0), (x1, z1)); gr = _grunt(F, Hf, y0); L = F.L
        ulica = F.n[0] > .6 or F.n[2] > .3
        if L < 1.8 and ulica:                                         # zaokrąglony narożnik: szkło na całą wysokość
            F.sciana("gb_szklo", -1.0, Ht - .5, [])
            for v0_, _ in kond: F.relief("gb_sowa_rama", box(-.01, v0_ - .12, L + .01, v0_ + .12), .06)
            F.relief("gb_sowa_rama", box(L / 2 - .04, Hp, L / 2 + .04, Ht - .5), .05)
            F.relief("gb_sowa_parter", box(-.01, -1.0, L + .01, Hp), .02)
            F.relief("gb_alu", box(-.03, Ht - .5, L + .03, Ht), .06)
            continue
        if not ulica or L < 4.0:
            F.sciana("gb_sowa_cegla", -1.0, Ht, [])
            F.relief("gb_alu", box(-.03, Ht - .25, L + .03, Ht), .05)
            continue
        n_ = max(1, int(L // 2.9)); osie = [L * (i + .5) / n_ for i in range(n_)]
        kur = (L * .58 - 1.3, L * .58 + 1.3) if L > 10 else None              # pas ściany kurtynowej
        parter, gora = [], []
        for u in osie:
            if kur and kur[0] - .8 < u < kur[1] + .8: continue
            if gr(u) < .4: parter.append(box(u - 1.05, max(gr(u), 0.0) + .3, u + 1.05, 3.4))
            for k, (v0_, v1_) in enumerate(kond):
                gora.append(box(u - .68, v0_ + .35, u + .68, v1_ - .45))
        otw_k = [box(kur[0], Hp, kur[1], Ht - .8)] if kur else []
        F.sciana("gb_sowa_parter", -1.0, Hp, parter + ([box(kur[0], max(gr(L * .58), 0.0) + .1, kur[1], Hp)] if kur else []))
        F.sciana("gb_sowa_cegla", Hp, Ht, gora + otw_k)
        for q in parter: F.okno(q, k_nr, gl=.15, mat_ramy="gb_sowa_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[]); k_nr += 1
        for q in gora: F.okno(q, k_nr, gl=.18, mat_ramy="gb_sowa_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2], rygle=[]); k_nr += 1
        if kur:
            qk = box(kur[0], max(gr(L * .58), 0.0) + .1, kur[1], Ht - .8)
            F.okno(qk, k_nr, gl=.05, mat_ramy="gb_sowa_rama", slupki=[kur[0] + .87, kur[0] + 1.73], rygle=[v for v, _ in kond] + [Hp]); k_nr += 1
        F.relief("gb_sowa_rama", box(-.02, Hp - .25, L + .02, Hp), .1)                 # pas nad parterem
        F.relief("gb_alu", box(-.04, Ht - .3, L + .04, Ht), .06)                      # obróbka attyki
        if F.n[0] > .6:                                                                # balkony ostatniego piętra (od Podwala)
            for u in osie[::2]:
                if kur and kur[0] - .8 < u < kur[1] + .8: continue
                S.box(g, "gb_beton", F.P(u - 1.25, kond[3][0] - .22, 0), F.t, UP, F.n, 2.5, .22, 1.3)
                for w_ in np.arange(.15, 1.3, .25): pass
                b0 = kond[3][0]
                for a_, b_ in ((F.P(u - 1.2, b0 + 1.0, 1.25), F.P(u + 1.2, b0 + 1.0, 1.25)), (F.P(u - 1.2, b0 + 1.0, .02), F.P(u - 1.2, b0 + 1.0, 1.25)),
                               (F.P(u + 1.2, b0 + 1.0, .02), F.P(u + 1.2, b0 + 1.0, 1.25))):
                    S.rura(g, "gb_krata", a_, b_, .025, seg=4)
                for k in np.linspace(-1.2, 1.2, 13):
                    S.rura(g, "gb_krata", F.P(u + k, b0, 1.25), F.P(u + k, b0 + 1.0, 1.25), .012, seg=4)
            if L > 10: SZ.szyld(F, "gb_szyld_sowa", 1.0, 10.5, Ht - 1.05, Ht - .45, w0=.02)          # przy narożniku od Rybiego Rynku (IMG_3243)
    dach(S, g, P, Ht - .05, mat="papa")
    return k_nr


# ------------------------------------------------------------------------------------------------- Podwale 1–2, Kręta 3
def _okno_seg(F, k_nr, u0, u1, v0, v1, mat_luk="pd_cegla", krata=False, rama="gb_teatr_rama", kaptur=True):
    """Okno z łukiem odcinkowym z cegły (nadproże z główek) i parapetem z cegły (IMG_3233, 3240); kaptur=False — bez
    łuku nad oknem (okna poddasza Kręta 3 tuż pod okapem, okna parteru klubu pod dużym płaskim łukiem przęsła)."""
    q = box(u0, v0, u1, v1)
    F.okno(q, k_nr, gl=.2, mat_osc=mat_luk, mat_ramy=rama, slupki=[(u0 + u1) / 2] if u1 - u0 > 1.0 else [], rygle=[v1 - .45] if v1 - v0 > 1.2 else [])
    if kaptur:
        sg = Polygon([(u0 - .14, v1), (u1 + .14, v1)] + [((u0 + u1) / 2 + (u1 - u0 + .28) / 2 * math.cos(a), v1 + .12 + .22 * math.sin(a)) for a in np.linspace(0, math.pi, 9)][1:-1]).buffer(0)
        F.relief(mat_luk, sg.buffer(.1).difference(q.buffer(.01)), .05)
    F.relief(mat_luk, box(u0 - .12, v0 - .14, u1 + .12, v0), .07)
    if krata:
        for u in np.linspace(u0 + .12, u1 - .12, 6): F.relief("gb_krata", box(u - .015, v0 + .05, u + .015, v1 - .05), .12)
        for v in (v0 + (v1 - v0) * .33, v0 + (v1 - v0) * .66): F.relief("gb_krata", box(u0 + .05, v - .015, u1 - .05, v + .015), .12)
    return q


def _fryz_zabkowy(F, v, mat="pd_cegla"):
    """Fryz z cegieł ustawionych na ukos (ząbki) i pas gzymsu (IMG_3233)."""
    for u in np.arange(.2, F.L - .2, .42):
        F.relief(mat, Polygon([(u, v), (u + .21, v + .22), (u + .42, v)]), .09)
    F.relief(mat, box(-.02, v + .22, F.L + .02, v + .36), .12)


# figury muzyków (pliki właściciela, prywatne; 19:56: „tam też mają one wisieć”) — wycięte sylwetki na płycie
# odsuniętej od muru na dwóch wspornikach (IMG_3232–3235): (materiał, proporcja szer./wys. pliku)
FIGURY = {"perkusista": ("ej_perkusista", 1.5), "sax_kaszkiet": ("ej_sax_kaszkiet", 2 / 3), "wokalista": ("ej_wokalista", 2 / 3),
          "gitarzysta": ("ej_gitarzysta", 2 / 3), "sax_stojacy": ("ej_sax_stojacy", 2 / 3), "kontrabasista": ("ej_kontrabasista", 2 / 3),
          "sopranista": ("ej_sopranista", 2 / 3)}


def _figura(F, klucz, u, v0, h, w=.22):
    """Płyta z sylwetką (alfa) o środku u, dole v0, wysokości h; obie strony; dwa wsporniki do muru."""
    S, g = F.S, F.g; mat, prop = FIGURY[klucz]; wd = h * prop
    a, b, c, d = F.P(u - wd / 2, v0, w), F.P(u + wd / 2, v0, w), F.P(u + wd / 2, v0 + h, w), F.P(u - wd / 2, v0 + h, w)
    S.tri_list(g, mat, [a, b, c, d], F.n, F.t, [(0, 0), (1, 0), (1, 1), (0, 1)], None, [0, 1, 2, 0, 2, 3])
    for vv in (v0 + h * .3, v0 + h * .7):
        S.rura(g, "gb_krata", F.P(u, vv, .0), F.P(u, vv, w - .02), .015, seg=4)


# ------------------------------------------------------------------ Kręta 3 i klub jazzowy (Podwale 1) — POMIARY 2.12
# 20:29 właściciel: „Drzwi są w innym miejscu… Nic nie robisz na oko”. Wszystkie otwory, gzymsy, lizeny i figury poniżej
# są zmierzone ze zdjęć, nie rozstawione równo:
#  • IMG_3232 (06.2025): kamera dopasowana metodą najmniejszych kwadratów do naroży z obrysu OSM (róg skrzydła
#    (-87,60; -241,44), łączenie z klubem (-78,55; -243,10), róg klubu (-68,97; -243,63)), reszty 1–5 px; każdy
#    narożnik otworu rzutowany wstecz na płaszczyznę lica (work/pomiar/pomiar.py, p3232.json);
#  • kontrola: IMG_3239 (04.2023) — ta sama tabela daje reszty 1–4 px przy niezależnie dopasowanej kamerze;
#    IMG_3233 i 3238 — kolejność i liczba otworów, okno parteru zasłonięte parasolem na 3232/3233 (G0) widać na 3239;
#  • skala pionowa sprawdzona cegłą: od gzymsiku pod poddaszem do parapetu okna poddasza 6 warstw ≈ 0,46 m (pomiar 0,45).
# s — metry wzdłuż wspólnej linii lic od rogu skrzydła na wschód (skrzydło 0–9,20, klub 9,20–17,24);
# h — metry od poziomu odniesienia y = −1,22 (bruk przy łączeniu skrzydła z klubem).
KR_A = np.array([-87.6, -241.44]); KR_B = np.array([-70.64, -244.54]); KR_H0 = -1.22
KR_T = (KR_B - KR_A) / np.linalg.norm(KR_B - KR_A)
# okna parteru i drzwi skrzydła: osie jak okien I p. — na IMG_3239 (kamera prawie bez pochylenia) stoją dokładnie pod
# nimi (±0,1 m); na 3232/3233 przesunięcie w lewo o 0,3 m to zbieżność pionów przy kamerze zadartej do góry
SKRZ = {"parter": [(1.95, 2.75), (3.90, 4.70), (5.35, 6.25)], "parter_h": (1.95, 2.72),
        "drzwi": (7.61, 8.49, .45, 2.89),
        "pietro": [(1.90, 2.80), (3.90, 4.70), (5.35, 6.25), (7.55, 8.55)], "pietro_h": (4.55, 6.30),
        "poddasze": [(2.05, 2.95), (4.70, 5.70), (7.65, 8.70)], "poddasze_h": (7.85, 8.55),
        "pas": (3.45, 3.80), "gzymsik": (7.30, 7.42), "okap": (8.80, 9.20)}
KLUB = {"lizeny": [(9.20, 9.75), (11.84, 12.38), (14.52, 15.16)], "przesla": [(9.75, 11.84), (12.38, 14.52), (15.16, 17.24)],
        "drzwi": (9.87, 11.29, .66, 3.23), "parter": [(12.95, 13.95), (15.85, 16.80)], "parter_h": (1.92, 2.66),
        "pietro1": [(10.30, 11.20), (13.00, 14.05), (15.80, 16.80)], "pietro1_h": (4.50, 6.30),
        "pietro2": [(10.40, 11.20), (13.10, 14.00), (15.80, 16.70)], "pietro2_h": (7.95, 9.55),
        "poddasze": [10.89, 13.53, 16.20], "poddasze_h": (11.00, 11.30),
        "pas": (3.45, 3.80), "zygzak": (6.96, 7.33), "kroksztyny": (10.19, 10.37), "pas_attyki": (10.84, 10.95),
        "gzyms": (11.90, 13.00), "daszek": (9.80, 11.55, 3.35, 4.05)}
# figury (pliki właściciela 17:03) — obrys sylwetki z IMG_3232 rzutowany na płaszczyznę 0,25 m przed murem (paralaksa);
# stojący stoją na gzymsie nad parterem; „sax_kaszkiet” siedzi w oknie II p. klubu (IMG_3234), „sax_stojacy” widać od
# pasa w górę w oknie I p. skrzydła (IMG_3233). (klucz, s0, s1, h0, h1, odsunięcie, dół pliku ucięty do)
FIG_POZ = [("sopranista", .18, .97, 3.86, 5.64, .25, 0.0), ("kontrabasista", 2.54, 3.23, 3.90, 5.74, .25, 0.0),
           ("sax_stojacy", 5.92, 6.73, 4.42, 5.74, .25, .283), ("gitarzysta", 6.83, 8.07, 4.02, 5.73, .25, 0.0),
           ("wokalista", 9.34, 10.02, 3.86, 5.72, .25, 0.0), ("perkusista", 12.68, 14.45, 4.16, 6.52, .25, 0.0),
           ("sax_kaszkiet", 13.03, 14.00, 7.77, 9.26, .12, 0.0)]
# zawartość (alfa > 40) plików ej_*.png: u0, u1, v0, v1 (v od dołu)
FIG_BBOX = {"gitarzysta": (.031, .955, .034, .911), "kontrabasista": (.184, .811, .019, .975), "perkusista": (.195, .771, .027, .973),
            "sax_kaszkiet": (.117, .848, .107, .940), "sax_stojacy": (.213, .740, .010, .978), "sopranista": (.121, .881, .020, .947),
            "wokalista": (.168, .957, .009, .988)}


def _kr_u(F, s):
    """Współrzędna u lica F punktu s wspólnej linii lic od Kręta."""
    p = KR_A + KR_T * s
    return float((p[0] - F.o[0]) * F.t[0] + (p[1] - F.o[2]) * F.t[2])


def _kr_przedzial(F, s0, s1):
    a, b = _kr_u(F, s0), _kr_u(F, s1)
    return min(a, b), max(a, b)


def _kr_box(F, s0, s1, h0, h1, off):
    a, b = _kr_przedzial(F, s0, s1)
    return box(a, h0 + off, b, h1 + off)


def _figura_pomiar(F, klucz, s0, s1, h0, h1, w, vt0, off):
    """Sylwetka wpasowana w zmierzony obrys: skala = średnia geometryczna dopasowania wysokości i szerokości (pliki
    właściciela mają nieco inne proporcje niż wycięte płyty), środek w poziomie i dół (stopy na gzymsie) jak na zdjęciu."""
    S, g = F.S, F.g; mat, prop = FIGURY[klucz]; cu0, cu1, cv0, cv1 = FIG_BBOX[klucz]
    u0, u1 = _kr_przedzial(F, s0, s1); lo = max(cv0, vt0)
    if vt0 > 0: Hq = 1.9                                         # widoczna tylko górna część (od parapetu)
    else: Hq = math.sqrt((h1 - h0) / (cv1 - lo) * (u1 - u0) / ((cu1 - cu0) * prop))
    Wq = Hq * prop
    qu0 = (u0 + u1) / 2 - (cu0 + cu1) / 2 * Wq; qv0 = h0 + off - (lo - vt0) * Hq; qv1 = qv0 + (1 - vt0) * Hq
    a, b, c, d = F.P(qu0, qv0, w), F.P(qu0 + Wq, qv0, w), F.P(qu0 + Wq, qv1, w), F.P(qu0, qv1, w)
    # 21:16 („co z tymi ludkami?”): przednia strona trójkątów musi patrzeć jak normalna lica — przy odwrotnym
    # nawinięciu podwójna strona odwracała normalną do muru i figury były ciemne, oświetlone tylko niebem
    idx = [0, 1, 2, 0, 2, 3] if np.dot(np.cross(b - a, c - a), F.n) > 0 else [0, 2, 1, 0, 3, 2]
    S.tri_list(g, mat, [a, b, c, d], F.n, F.t, [(0, vt0), (1, vt0), (1, 1), (0, 1)], None, idx)
    uc = (u0 + u1) / 2; vb = h0 + off
    for vv in (vb + (h1 - h0) * .3, vb + (h1 - h0) * .72):
        S.rura(g, "gb_krata", F.P(uc, vv, .0), F.P(uc, vv, w - .02), .015, seg=4)


def _kr_pasy(F, off, L, okap=True, Ht=None):
    """Cokół, gzyms nad parterem (dwa uskoki), gzymsik pod poddaszem i okap skrzydła — ciągłe na licu i fazie."""
    F.relief("pd_cegla_ciemna", box(-.02, -1.5, L + .02, off + .40), .05)
    p0, p1 = SKRZ["pas"]
    F.relief("pd_cegla", box(-.02, p0 + off, L + .02, p1 + off), .08)
    F.relief("pd_cegla", box(-.02, p1 + off - .12, L + .02, p1 + off), .08, w0=.08)
    g0, g1 = SKRZ["gzymsik"]
    F.relief("pd_cegla", box(-.02, g0 + off, L + .02, g1 + off), .07)
    if okap:
        k0, k1 = SKRZ["okap"]
        for u in np.arange(.15, L - .15, .45): F.relief("pd_cegla_ciemna", box(u, k0 + off, u + .22, k0 + off + .16), .12)
        F.relief("pd_cegla", box(-.05, k0 + off + .16, L + .05, k1 + off), .22)


def kreta3_skrzydlo(S, g, P, Hf, y0, k_nr):
    """Kręta 3 — skrzydło: parter (3 okna w kratach + drzwi), I piętro (4 okna z łukiem odcinkowym), niskie II piętro
    (3 szerokie okna), okap z kroksztynami. Wszystko wg tabeli SKRZ (pomiar IMG_3232). Faza od M2: napis klubu,
    gablota z plakatami, rura spustowa; róg — sopranista (IMG_3238)."""
    from shapely.geometry.polygon import orient
    off = KR_H0 - y0; Ht = SKRZ["okap"][1] + off
    for (x0, z0), (x1, z1) in zip(list(orient(P, 1.0).exterior.coords), list(orient(P, 1.0).exterior.coords)[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .4: continue
        F = lico(S, g, P, (x0, z0), (x1, z1)); L = F.L; mid = ((x0 + x1) / 2, (z0 + z1) / 2)
        if math.hypot(mid[0] + 83.08, mid[1] + 242.27) < .6:                       # lico od Kręta
            ho = []
            for t_, k_ in (("p", "parter"), ("1", "pietro"), ("2", "poddasze")):
                for s0, s1 in SKRZ[k_]: ho.append((t_, _kr_box(F, s0, s1, *SKRZ[k_ + "_h"], off)))
            d0, d1 = _kr_przedzial(F, SKRZ["drzwi"][0], SKRZ["drzwi"][1]); qd = box(d0, SKRZ["drzwi"][2] + off, d1, SKRZ["drzwi"][3] + off)
            F.sciana("pd_cegla", -1.5, Ht, [q for _, q in ho] + [qd])
            for t_, q in ho:
                u0, v0, u1, v1 = q.bounds
                _okno_seg(F, k_nr, u0, u1, v0, v1, krata=(t_ == "p"), rama="pd_rama_drewno", kaptur=(t_ != "2")); k_nr += 1
            F.drzwi(qd, "gb_drzwi", gl=.25, mat_osc="pd_cegla", k_nr=k_nr); k_nr += 1
            F.relief("pd_cegla", box(d0 - .12, qd.bounds[3], d1 + .12, qd.bounds[3] + .14), .05)                 # nadproże
            S.box(g, "pd_cegla_ciemna", F.P(d0 - .15, SKRZ["drzwi"][2] + off - .45, 0), F.t, UP, F.n, d1 - d0 + .3, .45, .35)   # stopień
            u_nr = _kr_u(F, 7.30)                                                                             # tabliczka „3” (IMG_3233)
            F.relief("pw_tabliczka", box(u_nr - .12, 2.45 + off, u_nr + .12, 2.70 + off), .02)
            _kr_pasy(F, off, L)
            u_r = _kr_u(F, 9.0)                                                                               # rura spustowa przy klubie (IMG_3232: s 8,8–9,0)
            S.rura(g, "gb_teatr_rama", F.P(u_r, -1.0, .1), F.P(u_r, Ht - .15, .1), .055, seg=8)
            for kl, s0, s1, h0, h1, w, vt0 in FIG_POZ:
                if s1 <= 9.2: _figura_pomiar(F, kl, s0, s1, h0, h1, w, vt0, off)
        elif math.hypot(mid[0] + 88.13, mid[1] + 240.55) < .6:                    # faza od M2 (IMG_3238)
            F.sciana("pd_cegla", -1.5, Ht, [])
            _kr_pasy(F, off, L)
            S.rura(g, "gb_teatr_rama", F.P(.14, -1.0, .1), F.P(.14, Ht - .1, .1), .055, seg=8)              # rura spustowa przy M2
            ua, ub, va, vb = .40, 1.95, 2.10 + off, 3.50 + off                                                 # gablota z plakatami
            F.relief("mo_fascia", box(ua, va, ub, vb), .06)
            F.tri("kr_plakaty", box(ua + .06, va + .06, ub - .06, vb - .06), w=.075,
                  uv1=lambda u, v: ((u - ua) / (ub - ua), (v - va) / (vb - va)))
            SZ.szyld(F, "kr_szyld_klub", .25, 1.95, 7.05 + off, 7.80 + off)                                     # napis klubu (nazwa zmieniona)
            SZ.szyld(F, "kr_szyld_club", .30, .95, 6.60 + off, 6.90 + off)
        else:
            F.sciana("pd_cegla", -1.5, Ht, [])
            F.relief("pd_cegla", box(-.05, SKRZ["okap"][0] + off + .16, L + .05, Ht), .18)
    dach(S, g, P, Ht - .05, mat="papa")
    return k_nr


def eljazz_naroznik(S, g, P, Hf, y0, k_nr):
    """Podwale 1 / Kręta — klub jazzowy: lico od Kręta wg tabeli KLUB (pomiar IMG_3232, kontrola IMG_3239): trzy przęsła
    między lizenami; w lewym drzwi wejściowe na trzech stopniach pod drewnianym daszkiem z napisem, w środkowym
    i prawym okna parteru w ozdobnych kratach pod płaskimi łukami; okna I i II p. z łukiem odcinkowym (II p. białe ramy),
    fryz zygzakowy, rząd kroksztynów, pas attyki, pary okienek attyki, gzyms koronujący na kroksztynach.
    Figury: wokalista przy rurze, perkusista przed środkowym oknem I p., saksofonista w kaszkiecie w środkowym oknie II p."""
    from shapely.geometry.polygon import orient
    off = KR_H0 - y0; Ht = KLUB["gzyms"][1] + off
    for (x0, z0), (x1, z1) in zip(list(orient(P, 1.0).exterior.coords), list(orient(P, 1.0).exterior.coords)[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .3: continue
        F = lico(S, g, P, (x0, z0), (x1, z1)); L = F.L; mid = ((x0 + x1) / 2, (z0 + z1) / 2)
        if math.hypot(mid[0] + 74.6, mid[1] + 243.82) < .6:                       # lico od Kręta
            ho = []
            for t_, k_ in (("p", "parter"), ("1", "pietro1"), ("2", "pietro2")):
                for s0, s1 in KLUB[k_]: ho.append((t_, _kr_box(F, s0, s1, *KLUB[k_ + "_h"], off)))
            for sc in KLUB["poddasze"]:
                for a_, b_ in ((-.41, -.13), (.13, .41)): ho.append(("a", _kr_box(F, sc + a_, sc + b_, *KLUB["poddasze_h"], off)))
            d0, d1 = _kr_przedzial(F, KLUB["drzwi"][0], KLUB["drzwi"][1]); dv0, dv1 = KLUB["drzwi"][2] + off, KLUB["drzwi"][3] + off
            qd = Polygon([(d0, dv0), (d1, dv0), (d1, dv1 - .2)] + [((d0 + d1) / 2 + (d1 - d0) / 2 * math.cos(a), dv1 - .2 + .2 * math.sin(a)) for a in np.linspace(0, math.pi, 9)][1:-1] + [(d0, dv1 - .2)])
            F.sciana("pd_cegla", -1.5, Ht, [q for _, q in ho] + [qd])
            for t_, q in ho:
                u0, v0, u1, v1 = q.bounds
                if t_ == "a": F.okno(q, k_nr, gl=.15, mat_osc="pd_cegla", mat_ramy="pd_rama_drewno", slupki=[], rygle=[])
                else: _okno_seg(F, k_nr, u0, u1, v0, v1, krata=(t_ == "p"), rama="pt_rama_jasna" if t_ == "2" else "pd_rama_drewno", kaptur=(t_ != "p"))
                k_nr += 1
            F.drzwi(qd, "pd_drzwi_kute", gl=.3, mat_osc="pd_cegla", k_nr=k_nr); k_nr += 1
            for i in range(3):                                                                               # trzy stopnie do drzwi
                hh = (dv0 - 0.0 - off) * (i + 1) / 3 + off
                S.box(g, "pd_cegla_ciemna", F.P(d0 - .2, -1.0, 0), F.t, UP, F.n, d1 - d0 + .4, hh + 1.0, .95 - i * .3)
            # przęsła: łuki płaskie nad oknami parteru, fryz zygzakowy, kroksztyny — przerwane lizenami
            for k, (s0, s1) in enumerate(KLUB["przesla"]):
                a, b = _kr_przedzial(F, s0, s1)
                if k > 0:
                    lk = Polygon([(a + .1, 2.80 + off), (b - .1, 2.80 + off)] + [((a + b) / 2 + (b - a - .2) / 2 * math.cos(t), 2.80 + off + .45 * math.sin(t)) for t in np.linspace(0, math.pi, 13)][1:-1]).buffer(0)
                    F.relief("pd_cegla", lk.difference(lk.buffer(-.13)), .05)
                z0_, z1_ = KLUB["zygzak"]
                for u in np.arange(a + .08, b - .3, .3): F.relief("pd_cegla", Polygon([(u, z0_ + off + .06), (u + .15, z1_ + off - .1), (u + .3, z0_ + off + .06)]), .06)
                F.relief("pd_cegla", box(a, z0_ + off, b, z0_ + off + .06), .08); F.relief("pd_cegla", box(a, z1_ + off - .08, b, z1_ + off), .1)
                k0, k1 = KLUB["kroksztyny"]
                for u in np.arange(a + .1, b - .15, .32): F.relief("pd_cegla_ciemna", box(u, k0 + off, u + .14, k1 + off), .1)
            for s0, s1 in KLUB["lizeny"]:
                a, b = _kr_przedzial(F, s0, s1); F.relief("pd_cegla", box(a, .40 + off, b, KLUB["pas_attyki"][0] + off), .06)
            _kl_pasy(F, off, L)
            # daszek nad wejściem z deską i napisem (IMG_3232–3233; nazwa zmieniona)
            s0, s1, v0, v1 = KLUB["daszek"]; a, b = _kr_przedzial(F, s0, s1)
            S.box(g, "pd_skrzynka", F.P(a, v0 + off, 0), F.t, UP, F.n, b - a, .08, .75)
            F.relief("pd_skrzynka", box(a, v0 + off - .05, b, v1 + off), .05, w0=.72)
            SZ.szyld(F, "kr_szyld_wejscie", a + .1, b - .1, v0 + off + .12, v1 + off - .1, w0=.78)
            for u in (a + .12, b - .12): S.rura(g, "gb_krata", F.P(u, v1 + off, 0), F.P(u, v0 + off + .05, .74), .02, seg=4)
            for s_ in (12.90, 15.55):                                                                         # okrągłe kinkiety na gzymsie
                uu = _kr_u(F, s_); S.rura(g, "pt_rama_jasna", F.P(uu, 3.62 + off, .0), F.P(uu, 3.62 + off, .12), .1, seg=12, kapsle=True)
            # skrzynka z kwiatami pod lewym oknem II p.
            a, b = _kr_przedzial(F, *KLUB["pietro2"][0]); vv = KLUB["pietro2_h"][0] + off
            S.box(g, "pd_skrzynka", F.P(a - .05, vv - .02, 0), F.t, UP, F.n, b - a + .1, .22, .22)
            S.box(g, "pd_zielen", F.P(a, vv + .2, .03), F.t, UP, F.n, b - a, .12, .16)
            u_r = _kr_u(F, 17.15)                                                                             # rura na końcu lica (IMG_3232, x 1497–1518)
            S.rura(g, "gb_teatr_rama", F.P(u_r, -1.0, .1), F.P(u_r, KLUB["gzyms"][0] + off, .1), .055, seg=8)
            for kl, s0, s1, h0, h1, w, vt0 in FIG_POZ:
                if s0 >= 9.2: _figura_pomiar(F, kl, s0, s1, h0, h1, w, vt0, off)
        elif L < 2.0 and mid[0] > -71.5:                                                       # róg od Podwala (faza)
            F.sciana("pd_cegla", -1.5, Ht, [])
            _kl_pasy(F, off, L)
            z0_, z1_ = KLUB["zygzak"]
            for u in np.arange(.08, L - .3, .3): F.relief("pd_cegla", Polygon([(u, z0_ + off + .06), (u + .15, z1_ + off - .1), (u + .3, z0_ + off + .06)]), .06)
            F.relief("pd_cegla", box(-.02, z1_ + off - .08, L + .02, z1_ + off), .1)
        elif F.n[0] > .7 and L > 5:                                                             # lico od Podwala — DO POMIARU (IMG_3239, 3240)
            n_ = 3; osie = [L * (i + .5) / n_ for i in range(n_)]
            otw = [box(u - .45, KLUB["pietro1_h"][0] + off, u + .45, KLUB["pietro1_h"][1] + off) for u in osie] + \
                  [box(u - .42, KLUB["pietro2_h"][0] + off, u + .42, KLUB["pietro2_h"][1] + off) for u in osie]
            qd = box(osie[1] - .7, .3 + off, osie[1] + .7, 3.0 + off)
            F.sciana("pd_cegla", -1.5, Ht, otw + [qd])
            for q in otw:
                u0, v0, u1, v1 = q.bounds; _okno_seg(F, k_nr, u0, u1, v0, v1, rama="pt_rama_jasna" if v0 > 7 else "pd_rama_drewno"); k_nr += 1
            F.drzwi(qd, "pd_drzwi_kute", gl=.3, k_nr=k_nr); k_nr += 1
            _kl_pasy(F, off, L)
        else:
            F.sciana("pd_cegla", -1.5, Ht, [])
            F.relief("pd_cegla", box(-.05, KLUB["gzyms"][0] + off + .6, L + .05, Ht), .25)
    dach(S, g, P, Ht - .05, mat="papa")
    return k_nr


def _kl_pasy(F, off, L):
    """Klub: cokół, gzyms nad parterem, pas attyki, gzyms koronujący z kroksztynami (IMG_3232: 11,90–13,00)."""
    F.relief("pd_cegla_ciemna", box(-.02, -1.5, L + .02, off + .42), .06)
    p0, p1 = KLUB["pas"]
    F.relief("pd_cegla", box(-.02, p0 + off, L + .02, p1 + off), .08)
    F.relief("pd_cegla", box(-.02, p1 + off - .12, L + .02, p1 + off), .08, w0=.08)
    a0, a1 = KLUB["pas_attyki"]
    F.relief("pd_cegla", box(-.02, a0 + off, L + .02, a1 + off), .07)
    g0, g1 = KLUB["gzyms"]
    for u in np.arange(.12, L - .15, .42): F.relief("pd_cegla_ciemna", box(u, g0 + off, u + .2, g0 + off + .45), .16)
    F.relief("pd_cegla", box(-.05, g0 + off + .45, L + .05, g0 + off + .62), .22)
    F.relief("pd_cegla_ciemna", box(-.05, g0 + off + .62, L + .05, g1 + off - .2), .26)
    F.relief("pd_cegla", box(-.08, g1 + off - .2, L + .08, g1 + off), .34)


# ------------------------------------------------------------------ Kubryk (Podwale 3) — pawilon pubu i ogródek, 2.12 22:00
# Zdjęcia IMG_3219–3222 (04.2023) i satelita IMG_3307 (rejestr 11,14 px/m). Plan (gdzie co stoi) z satelity, wysokości
# ze zdjęć względem drzwi Podwala 5. Nazwa pubu PRAWDZIWA — 22:26 właściciel: „Kubryk ma być Kubryk” (wyjątek jak Biedronka i Savoy); bez marki piwa na parasolach.
#  • pawilon (OSM w139710921): jedna kondygnacja 3,2 m, ciemnografitowa ściana od Podwala z dużym napisem, płaski dach;
#    lico zachodnie na x −52,5 (satelita: ciemny dach zaczyna się 2,5 m za linią płotu; przed nim stoliki — IMG_3221);
#  • budynek pubu (OSM w139710905): parterowy 4,0 m, płaski ciemny dach ze świetlikami (satelita), jasny tynk (IMG_3222);
#  • ogródek: płyty betonowe, czarny płot z prętów 1,1 m wzdłuż Podwala (x −55,0) z furtką, od płn. wzdłuż parkingu
#    i od płd. do narożnika pawilonu przy drzwiach Podwala 5 (IMG_3219); zimowy namiot (biały, przezroczyste ściany)
#    przy płocie od ulicy (IMG_3221–3222: „ogródek zimowy już otwarty”); parasole, stoliki, krzesła.
# 22:30 poprawka z kamery dopasowanej do IMG_3221 (okna Podwala 5 + słupek furtki na linii płotu x −55,0; reszty śr. 3,5 px):
# ściana z napisem stoi w linii lica Podwala 5 (x −50,4, nie −52,5 jak odczytałem z satelity — ciemne pole na satelicie to
# parasol nad ogródkiem), przed nią ogródek głęboki na 4,6 m; furtka z −299,8…−300,7; namiot kończy się na z −299,0
KUB_PAW = [(-50.4, -298.3), (-32.5, -297.9), (-32.3, -305.1), (-38.2, -305.3), (-41.6, -305.3), (-50.3, -305.4)]
KUB_OGROD = [(-55.0, -285.6), (-33.5, -284.35), (-32.5, -297.9), (-50.4, -298.3), (-50.4, -305.35), (-55.0, -305.3)]
KUB_PLOT = [[(-33.6, -284.4), (-55.0, -285.6), (-55.0, -299.8)], [(-55.0, -300.7), (-55.0, -305.3), (-50.4, -305.35)]]   # furtka z −299,8…−300,7
KUB_NAMIOT = (-54.7, -50.6, -299.0, -286.0)          # x0, x1, z0, z1 (kalenica wzdłuż Podwala)
KUB_PARASOLE = [(-52.6, -302.4, 1.6), (-47.5, -294.6, 1.6), (-42.5, -294.6, 1.6), (-37.5, -294.6, 1.6), (-44.5, -288.4, 1.6), (-38.5, -288.4, 1.6)]


def _parasol_otwarty(S, g, c, r=1.6, h=2.7):
    """Parasol z płótna: maszt, 8-kątna czasza (spadek 0,45 m), obie strony (jak rynek.ogrodek)."""
    S.rura(g, "meble_ogrodka", c, c + UP * h, .03, seg=6)
    S.rura(g, "meble_ogrodka", c, c + UP * .06, .3, seg=10)
    for k in range(8):
        a0 = k * math.pi / 4; a1 = (k + 1) * math.pi / 4
        p0 = c + UP * (h - .45) + np.array([math.cos(a0) * r, 0, math.sin(a0) * r])
        p1 = c + UP * (h - .45) + np.array([math.cos(a1) * r, 0, math.sin(a1) * r]); tp = c + UP * h
        for kk in (UP, -UP):
            q = [p0, p1, tp] if np.dot(np.cross(p1 - p0, tp - p0), kk) > 0 else [p0, tp, p1]
            S.tri_list(g, "parasol", q, kk, nrm(p1 - p0), [(0, 0), (1.2, 0), (.6, 1.6)], None, [0, 1, 2])
    for k in range(8):                                                       # falbana
        a0 = k * math.pi / 4; a1 = (k + 1) * math.pi / 4
        p0 = c + UP * (h - .45) + np.array([math.cos(a0) * r, 0, math.sin(a0) * r])
        p1 = c + UP * (h - .45) + np.array([math.cos(a1) * r, 0, math.sin(a1) * r])
        nn = nrm(np.array([math.cos((a0 + a1) / 2), 0, math.sin((a0 + a1) / 2)]))
        for kk in (nn, -nn): S.quad(g, "parasol", p0, p1, p1 - UP * .22, p0 - UP * .22, kier=kk)


def _stolik_krzesla(S, g, c, t):
    n = np.cross(UP, t)
    S.rura(g, "meble_ogrodka", c, c + UP * .72, .03, seg=4)
    S.rura(g, "lawka_drewno", c + UP * .72, c + UP * .76, .4, seg=12, kapsle=True)            # okrągły blat z drewna (IMG_3221)
    for kk in (-1, 1):
        ch = c + n * kk * .65
        S.box(g, "lawka_drewno", ch - t * .21 - n * .21 + UP * .44, t, UP, n, .42, .04, .42)
        S.box(g, "lawka_drewno", ch - t * .21 + n * kk * .21 - n * .02 + UP * .48, t, UP, n, .42, .45, .04)
        for (du, dd) in ((-.19, -.19), (.17, -.19), (-.19, .17), (.17, .17)):
            S.box(g, "meble_ogrodka", ch + t * du + n * dd, t, UP, n, .03, .44, .03)


def _plot_pretowy(S, g, pts, y, h=1.1):
    """Czarny płot z pionowych prętów (karta alfa) z ramą i słupkami co 2,5 m (IMG_3221)."""
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        a = np.array([x0, y, z0]); b = np.array([x1, y, z1]); L = float(np.linalg.norm(b - a))
        if L < .1: continue
        tt = (b - a) / L; nn = nrm(np.cross(UP, tt))
        S.quad(g, "balustrada_prety", a + UP * .08, b + UP * .08, b + UP * (h - .05), a + UP * (h - .05), uv_o=a, kier=nn)   # karta alfa dwustronna (Cull Off) — jedna, bez migotania
        for v in (.06, h - .04): S.box(g, "meble_ogrodka", a - nn * .02 + UP * (v - .02), tt, UP, nn, L, .04, .04)
        for s in np.append(np.arange(0, L, 2.5), L):
            q = a + tt * s; S.box(g, "meble_ogrodka", q - tt * .03 - nn * .03, tt, UP, nn, .06, h + .05, .06)


def kubryk(S, g, P, Hf, y0, k_nr):
    """Pawilon pubu od Podwala + cały ogródek (patrz opis nad KUB_PAW)."""
    from shapely.geometry.polygon import orient
    Q = Polygon(KUB_PAW); Hp = 3.2
    for (x0, z0), (x1, z1) in zip(list(orient(Q, 1.0).exterior.coords), list(orient(Q, 1.0).exterior.coords)[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .3: continue
        F = lico(S, g, Q, (x0, z0), (x1, z1)); L = F.L
        F.sciana("kub_sciana", -1.5, Hp, [])
        F.relief("mo_fascia", box(-.02, Hp - .22, L + .02, Hp + .05), .06)                               # obróbka attyki
        if F.n[0] < -.7:                                                                               # od Podwala: napis (IMG_3221)
            uc = L / 2 + .2; gr = _hf(Hf, x0, z0) - y0
            SZ.szyld(F, "kub_szyld", uc - 2.0, uc + 2.0, gr + 1.45, gr + 2.35)
            SZ.szyld(F, "kub_szyld_rok", uc - .35, uc + .35, gr + 1.20, gr + 1.40)
            SZ.szyld(F, "kub_szyld_dol", uc - 2.5, uc + 2.5, gr + .88, gr + 1.12)
    dach(S, g, Q, Hp - .05, mat="papa")
    # ogródek
    gr = lambda x, z: _hf(Hf, x, z) - y0 + .12
    for pl in KUB_PLOT: _plot_pretowy(S, g, pl, gr(*pl[0]))
    x0n, x1n, z0n, z1n = KUB_NAMIOT; yb = gr((x0n + x1n) / 2, (z0n + z1n) / 2); he, hk = 2.4, 3.35
    xm = (x0n + x1n) / 2
    for z in np.linspace(z0n, z1n, 5):                                                                # słupki i krokwie
        for x in (x0n, x1n): S.box(g, "kub_rama_bial", np.array([x - .04, yb, z - .04]), np.array([1., 0, 0]), UP, np.array([0, 0, 1.]), .08, he, .08)
        for xa in (x0n, x1n): S.rura(g, "kub_rama_bial", np.array([xa, yb + he, z]), np.array([xm, yb + hk, z]), .035, seg=4)
    for xa in (x0n, x1n):                                                                             # połacie (biała plandeka)
        a = np.array([xa, yb + he, z0n]); b = np.array([xa, yb + he, z1n]); c = np.array([xm, yb + hk, z1n]); d = np.array([xm, yb + hk, z0n])
        v = np.array([xa - xm, x1n - x0n, 0.])
        for kk in (v, -v): S.quad(g, "kub_namiot", a, b, c, d, kier=kk)
    for xa in (x0n, x1n):                                                                             # ściany boczne: folia
        for kk in (1, -1):
            S.quad(g, "kub_folia", np.array([xa, yb + .1, z0n]), np.array([xa, yb + .1, z1n]), np.array([xa, yb + he, z1n]), np.array([xa, yb + he, z0n]), kier=np.array([kk, 0, 0.]))
    for z in (z0n, z1n):                                                                              # szczyty: folia + trójkąt plandeki
        for kk in (1, -1):
            S.quad(g, "kub_folia", np.array([x0n, yb + .1, z]), np.array([x1n, yb + .1, z]), np.array([x1n, yb + he, z]), np.array([x0n, yb + he, z]), kier=np.array([0, 0, kk]))
            tri = [np.array([x0n, yb + he, z]), np.array([x1n, yb + he, z]), np.array([xm, yb + hk, z])]
            kv = np.array([0, 0, kk * 1.])
            if np.dot(np.cross(tri[1] - tri[0], tri[2] - tri[0]), kv) < 0: tri = [tri[0], tri[2], tri[1]]
            S.tri_list(g, "kub_namiot", tri, kv, np.array([1., 0, 0]), [(0, 0), (x1n - x0n, 0), ((x1n - x0n) / 2, hk - he)], None, [0, 1, 2])
    for x, z in ((-53.6, -288.0), (-51.6, -288.0), (-53.6, -291.2), (-51.6, -291.2), (-53.6, -294.4), (-51.6, -294.4), (-53.6, -297.4), (-51.6, -297.4)):   # stoliki w namiocie
        _stolik_krzesla(S, g, np.array([x, gr(x, z), z]), np.array([0, 0, 1.]))
    for x, z, r in KUB_PARASOLE:
        c = np.array([x, gr(x, z), z]); _parasol_otwarty(S, g, c, r=r, h=2.75)
        for s in ((-1.0, 0), (1.0, 0)) if r > 1.55 else ((0, -1.0), (0, 1.0)):
            _stolik_krzesla(S, g, c + np.array([s[0], 0, s[1]]), np.array([0, 0, 1.]) if r > 1.55 else np.array([1., 0, 0]))
    # potykacz z plakatem przy furtce (IMG_3221)
    c = np.array([-55.6, gr(-55.6, -299.4), -299.4])
    for kk in (-1, 1):
        a = c + np.array([kk * .18, 0, -.3]); b = c + np.array([kk * .18, 0, .3])
        S.quad(g, "kub_potykacz", a, b, b + np.array([-kk * .14, .95, 0]), a + np.array([-kk * .14, .95, 0]), kier=np.array([kk, .15, 0]),
               uv1=[(0, 0), (1, 0), (1, 1), (0, 1)])
    return k_nr


def pub3(S, g, P, Hf, y0, k_nr):
    """Budynek pubu (Podwale 3, OSM w139710905): parterowy, jasny tynk, płaski dach (satelita IMG_3307, IMG_3222)."""
    from shapely.geometry.polygon import orient
    Hp = 4.0
    for (x0, z0), (x1, z1) in zip(list(orient(P, 1.0).exterior.coords), list(orient(P, 1.0).exterior.coords)[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .3: continue
        F = lico(S, g, P, (x0, z0), (x1, z1)); L = F.L
        F.sciana("pw_bialy", -1.5, Hp, [])
        F.relief("mo_fascia", box(-.02, Hp - .25, L + .02, Hp + .05), .06)
    dach(S, g, P, Hp - .05, mat="papa")
    return k_nr


# ------------------------------------------------------------------ Podwale 5 — pomiar ze zdjęć, 2.12 22:40
# IMG_3218 i IMG_3219 (04.2023): dwie kamery wyrównane razem (wiązka: wspólne okna na licu x = −50,3, naroża z obrysu
# OSM i oś wieżyczki), f = 386 px, reszty śr. 5 px (work/pomiar/p5_bundle.py). s — metry wzdłuż lica od płn. końca
# (z = −305,4) na południe; h — od cokołu (y = −1,3). Bryła: parterowa przybudówka od płn. (s 0–2,9) z tarasem,
# główna część dwukondygnacyjna (s 2,9–12,1) z dachem dwuspadowym z czerwonej dachówki, schodkowym szczytem od płn.
# i lukarną; beżowy tynk, czerwona cegła w opaskach okien, cokole i gzymsie. Wieża z okulusem, brama i wieżyczka to
# już hala targowa (etap Magdzińskiego).
P5_X = -50.3; P5_Z0 = -305.4; P5_H0 = 0.0          # 23:05: teren gry przy Podwalu 5 ma y = 0 (pomiar liczony od cokołu = bruku)
P5 = {"parter": [(4.21, 5.29), (6.44, 7.52), (9.21, 9.98), (10.12, 10.89)], "parter_h": (.45, 2.30),
      "pietro": [(4.16, 5.19), (6.48, 7.61), (9.21, 9.95), (10.06, 10.80)], "pietro_h": (3.85, 5.78),
      "okap": 6.70, "kalenica": 10.80, "lukarna": (7.20, 10.50, 8.00, 9.45), "drzwi_dobud": (1.20, 2.20, .10, 2.45),
      "dobud_h": 4.00, "tablica": (8.10, 2.70)}


def _p5_u(F, s):
    p = np.array([P5_X, P5_Z0 - s])
    return float((p[0] - F.o[0]) * F.t[0] + (p[1] - F.o[2]) * F.t[2])


def podwale5(S, g, P, Hf, y0, k_nr):
    """Podwale 5 (OSM w139710928) wg tabeli P5."""
    from shapely.geometry.polygon import orient
    off = P5_H0 - y0
    dob = Polygon([(-50.3, -305.4), (-38.2, -305.3), (-38.1, -308.4), (-50.3, -308.4)])
    glw = Polygon([(-50.3, -308.4), (-39.5, -308.4), (-39.4, -317.4), (-50.3, -317.5)])
    Hd = P5["dobud_h"] + off; He = P5["okap"] + off; Hk = P5["kalenica"] + off
    # przybudówka z tarasem
    for (x0, z0), (x1, z1) in zip(list(orient(dob, 1.0).exterior.coords), list(orient(dob, 1.0).exterior.coords)[1:]):
        F = lico(S, g, dob, (x0, z0), (x1, z1)); L = F.L
        if F.n[2] < -.7: continue                                                     # od głównej części (zakryta)
        if F.n[0] < -.7:
            s0, s1, h0, h1 = P5["drzwi_dobud"]; a, b = sorted((_p5_u(F, s0), _p5_u(F, s1)))
            qd = Polygon([(a, h0 + off), (b, h0 + off), (b, h1 + off - .3)] + [((a + b) / 2 + (b - a) / 2 * math.cos(t), h1 + off - .3 + .3 * math.sin(t)) for t in np.linspace(0, math.pi, 9)][1:-1] + [(a, h1 + off - .3)])
            F.sciana("p5_tynk", -1.5, Hd, [qd])
            F.drzwi(qd, "pt_rama_jasna", gl=.25, mat_osc="pd_cegla", k_nr=k_nr, szklo=box(a + .12, h0 + off + 1.0, b - .12, h1 + off - .35)); k_nr += 1
            F.relief("pd_cegla", qd.buffer(.18, join_style=2).difference(qd).difference(box(a - 1, -5, b + 1, h0 + off)), .05)
            S.box(g, "gd_szyba", F.P(a - .3, h1 + off + .15, 0), F.t, UP, F.n, b - a + .6, .04, .9)        # daszek szklany (IMG_3219)
        else:
            F.sciana("p5_tynk", -1.5, Hd, [])
        F.relief("pd_cegla", box(-.02, -1.5, L + .02, .5 + off), .05)
        F.relief("pd_cegla", box(-.02, Hd - .35, L + .02, Hd), .08)
        # taras: od Podwala pełna attyka w tynku z daszkiem z cegły (IMG_3218), od płn. czarna balustrada z prętów
        a3 = F.P(0, Hd, .0); b3 = F.P(L, Hd, .0)
        if F.n[0] < -.7:
            S.box(g, "p5_tynk", a3 - F.n * .2, F.t, UP, F.n, L, .9, .2)
            S.box(g, "pd_cegla", a3 - F.n * .24 - F.t * .02 + UP * .9, F.t, UP, F.n, L + .04, .1, .3)
        else:
            S.quad(g, "balustrada_prety", a3 - F.n * .1, b3 - F.n * .1, b3 - F.n * .1 + UP * 1.0, a3 - F.n * .1 + UP * 1.0, uv_o=a3, kier=F.n)   # jedna karta (Cull Off)
            S.box(g, "meble_ogrodka", a3 - F.n * .12 + UP * .98, F.t, UP, F.n, L, .04, .05)
    dach(S, g, dob, Hd - .02, mat="papa")
    # główna część
    for (x0, z0), (x1, z1) in zip(list(orient(glw, 1.0).exterior.coords), list(orient(glw, 1.0).exterior.coords)[1:]):
        F = lico(S, g, glw, (x0, z0), (x1, z1)); L = F.L
        if F.n[0] < -.7:                                                               # od Podwala
            ho = []
            for t_, k_ in (("p", "parter"), ("1", "pietro")):
                h0, h1 = P5[k_ + "_h"]
                for s0, s1 in P5[k_]:
                    a, b = sorted((_p5_u(F, s0), _p5_u(F, s1))); ho.append((t_, box(a, h0 + off, b, h1 + off)))
            F.sciana("p5_tynk", -1.5, He, [q for _, q in ho])
            for t_, q in ho:
                u0, v0, u1, v1 = q.bounds
                F.okno(q, k_nr, gl=.18, mat_osc="p5_tynk", mat_ramy="pt_rama_jasna" if t_ == "p" else "pd_rama_drewno",
                       slupki=[], rygle=[v1 - (v1 - v0) * .3]); k_nr += 1
                F.relief("pd_cegla", q.buffer(.16, join_style=2).difference(q).difference(box(u0 - 1, v0 - 1, u1 + 1, v0)), .05)   # opaska z cegły
                F.relief("pd_cegla", box(u0 - .12, v0 - .12, u1 + .12, v0), .07)                                               # parapet
                if t_ == "p":
                    for u in np.linspace(u0 + .1, u1 - .1, 6): F.relief("gb_krata", box(u - .012, v0 + .05, u + .012, v1 - .05), .1)
                    for v in (v0 + .1, v1 - .25): F.relief("gb_krata", box(u0 + .05, v - .012, u1 - .05, v + .012), .1)
            s_, h_ = P5["tablica"]; u = _p5_u(F, s_)
            S.rura(g, "pd_cegla", F.P(u, h_ + off, 0), F.P(u, h_ + off, .06), .22, seg=14, kapsle=True)
            for s_ in (2.95, 12.0):                                                    # rury spustowe
                u = _p5_u(F, s_); S.rura(g, "gb_teatr_rama", F.P(u, -1.0, .1), F.P(u, He - .1, .1), .055, seg=8)
            # lukarna „wole oko” na połaci od Podwala (IMG_3218: s 7,2–10,5, dół 8,0, wierzch łuku 9,45; cztery okienka
            # w białych ramach, dach wygięty łukiem z dachówki). Lico lukarny cofnięte 2,3 m od lica ściany (na połaci).
            s0, s1, h0, h1 = P5["lukarna"]; a, b = sorted((_p5_u(F, s0), _p5_u(F, s1)))
            gl = 2.3; hb = h0 + off; hs = 8.75 + off; ht = h1 + off; L_ = b - a
            luk_ = [(a + L_ * t, hs + (ht - hs) * math.sin(math.pi * t)) for t in np.linspace(0, 1, 13)]
            czolo = Polygon([(a, hb), (b, hb)] + luk_[::-1]).buffer(0)
            okn4 = [box(a + .35 + i * (L_ - .7) / 4 + .06, hb + .12, a + .35 + (i + 1) * (L_ - .7) / 4 - .06, hs - .08) for i in range(4)]
            Fl = Lico(S, g, F.o - F.n * gl, F.t, F.n, F.L)
            Fl.tri("p5_tynk", czolo.difference(unary_union(okn4)))
            for q in okn4: Fl.okno(q, k_nr, gl=.08, mat_osc="p5_tynk", mat_ramy="pt_rama_jasna", slupki=[], rygle=[]); k_nr += 1
            for (u0_, v0_), (u1_, v1_) in zip(luk_, luk_[1:]):                       # wygięty daszek lukarny
                polac(S, g, "dachowka_03", [Fl.P(u0_, v0_ + .02, .35), Fl.P(u1_, v1_ + .02, .35), Fl.P(u1_, v1_ + .02 + .25, -1.6), Fl.P(u0_, v0_ + .02 + .25, -1.6)])
        elif F.n[2] > .7:
            F.sciana("p5_tynk", -1.5, He, [box(1.8, 3.85 + off, 2.8, 5.78 + off)])
        else:
            F.sciana("p5_tynk", -1.5, He, [])
        F.relief("pd_cegla", box(-.02, -1.5, L + .02, .5 + off), .05)                  # cokół
        F.relief("pd_cegla", box(-.02, He - .3, L + .02, He), .1)                       # gzyms z cegły
        if F.n[2] > .7:                                                                # schodkowy szczyt od płn. (IMG_3218–3219)
            # ściana szczytu z cegły do linii dachu; nad połaciami po 4 ceglane „zęby” z daszkami (sterczyny), wystające
            # 0,7 m ponad dach, i sterczyna szczytowa — jak na IMG_3218 (wcześniej cały szczyt z ciemnej cegły jak piła)
            xm = L / 2; Hdz = He - .25
            tri_ = Polygon([(-.05, Hdz), (L + .05, Hdz), (xm, Hk)])
            F.tri("pd_cegla", tri_, w=.02); F.tri("pd_cegla", tri_, w=-.05, kier=-1.0)      # szczyt z czerwonej cegły (IMG_3221)
            for strona in (0, 1):
                for i in range(4):
                    t0 = .08 + i * .23; uc = (xm * t0) if strona == 0 else (L - xm * t0)
                    yr = Hdz + (Hk - Hdz) * t0                                          # linia dachu w osi zęba
                    zab = Polygon([(uc - .32, yr - .4), (uc + .32, yr - .4), (uc + .32, yr + .55), (uc, yr + .85), (uc - .32, yr + .55)])
                    F.relief("pd_cegla", zab, .3, w0=-.15)
            F.relief("pd_cegla", Polygon([(xm - .35, Hk - .5), (xm + .35, Hk - .5), (xm + .35, Hk + .6), (xm, Hk + 1.0), (xm - .35, Hk + .6)]), .3, w0=-.15)
            okn = box(1.8, 3.85 + off, 2.8, 5.78 + off)                                   # okno I p. nad tarasem (IMG_3218)
            F.okno(okn, k_nr, gl=.18, mat_osc="p5_tynk", mat_ramy="pd_rama_drewno", slupki=[], rygle=[5.2 + off]); k_nr += 1
    # dach dwuspadowy z kalenicą wzdłuż Podwala; okap 0,6 m z rynną na 6,3 (IMG_3218), dachówka matowa ceglasta
    xw, xe, zn, zs = -50.3 - .6, -39.4 + .6, -308.4, -317.5 - .1; xk = (-50.3 + -39.4) / 2
    ye = He - .25 - .6 * (Hk - He + .25) / (xk - -50.3)
    polac(S, g, "dachowka_03", [np.array([xw, ye, zn]), np.array([xw, ye, zs]), np.array([xk, Hk, zs]), np.array([xk, Hk, zn])])
    polac(S, g, "dachowka_03", [np.array([xe, ye, zs]), np.array([xe, ye, zn]), np.array([xk, Hk, zn]), np.array([xk, Hk, zs])])
    for xr in (xw, xe):                                                                # rynny
        S.rura(g, "gb_teatr_rama", np.array([xr, ye - .05, zn]), np.array([xr, ye - .05, zs]), .07, seg=8)
        S.box(g, "pt_rama_jasna", np.array([xr - .02, ye - .02, zs]), np.array([0, 0, 1.]), UP, np.array([-1., 0, 0]) if xr < xk else np.array([1., 0, 0]), zn - zs, .22, .03)
    plaski_wielokat(S, g, "p5_tynk", [np.array([-50.3, He, zs + .1]), np.array([-39.4, He, zs + .1]), np.array([xk, Hk, zs + .1])], np.array([0, 0, -1.]))
    return k_nr


def pizzeria(S, g, P, Hf, y0, k_nr):
    """Podwale 2 (IMG_3240–3243): dwukondygnacyjny budynek z cegły malowanej na zielono. Pilastry, opaski łuków,
    gzymsy i fryz z kostkowych wsporników są z odsłoniętej czerwonej cegły. Parter ma duże okna z łukiem odcinkowym
    i drewniane okiennice, pod nimi skrzynki z kwiatami, a w cokole małe okienka piwnic. Piętro ma po trzy okna
    w każdej części. Attyka z cegły ze schodkami nad pilastrami."""
    from shapely.geometry.polygon import orient
    Ht = 8.4
    for (x0, z0), (x1, z1) in zip(list(orient(P, 1.0).exterior.coords), list(orient(P, 1.0).exterior.coords)[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .4: continue
        F = lico(S, g, P, (x0, z0), (x1, z1)); gr = _grunt(F, Hf, y0); L = F.L
        front = F.n[0] > .7 and L > 5                                       # od Podwala
        pn = F.n[2] > .7 and L > 5                                          # od przejścia przy Rezydencji
        if not (front or pn):
            F.sciana("pd_zielona", -1.5, Ht, []); continue
        n_ = 3 if L > 7 else 2; osie = [L * (i + .5) / n_ for i in range(n_)]
        dol = [box(u - (.95 if i == n_ // 2 and front else .7), 1.35, u + (.95 if i == n_ // 2 and front else .7), 3.35) for i, u in enumerate(osie)]
        gora = [box(u - .55, 4.8, u + .55, 6.35) for u in osie]
        piw = [box(u - .45, .15, u + .45, .7) for u in osie if gr(u) < .1]
        F.sciana("pd_zielona", -1.5, Ht, dol + gora + piw)
        for q in dol + gora: _okno_seg(F, k_nr, q.bounds[0], q.bounds[2], q.bounds[1], q.bounds[3], rama="pd_rama_drewno"); k_nr += 1
        for q in piw: F.okno(q, k_nr, gl=.15, mat_ramy="gb_krata", slupki=[], rygle=[]); k_nr += 1
        for q in dol:                                                       # okiennice z desek i skrzynki z kwiatami
            u0, v0, u1, v1 = q.bounds
            if front:
                F.relief("pd_okiennica", box(u1 + .12, v0 + .1, u1 + .62, v1 - .1), .05)
                S.box(g, "pd_skrzynka", F.P(u0, v0 - .45, .02), F.t, UP, F.n, u1 - u0, .3, .3)
                S.box(g, "pd_zielen", F.P(u0 + .05, v0 - .15, .05), F.t, UP, F.n, u1 - u0 - .1, .16, .22)
        for u in (0.0, L):                                                   # pilastry z cegły na końcach części (IMG_3240)
            F.relief("pd_cegla", box(u - .3 if u > 0 else 0, -1.5, u + .3 if u < L else L, Ht - .2), .06)
        F.relief("pd_cegla", box(-.02, -1.5, L + .02, .9), .05)                # cokół
        F.relief("pd_cegla", box(-.02, 3.95, L + .02, 4.2), .07)               # gzyms nad parterem
        F.relief("pd_cegla", box(-.02, 6.95, L + .02, 7.1), .07)
        for u in np.arange(.25, L - .2, .5): F.relief("pd_cegla", box(u, 7.1, u + .25, 7.4), .1)   # fryz z wsporników
        F.relief("pd_cegla", box(-.05, 7.4, L + .05, 7.6), .14)
        for u in [0.0, L * .5, L]:                                              # schodki attyki nad pilastrami
            F.relief("pd_cegla", box(max(0.0, u - .5), Ht - .2, min(L, u + .5), Ht + .35), .06)
        if front and L > 9:
            SZ.szyld(F, "pd_szyld_pizzeria", L * .5 - 1.6, L * .5 + 1.6, 3.55, 3.9, w0=.08)
    dach(S, g, P, Ht - .05, mat="papa")
    return k_nr


# ------------------------------------------------------------------------------------------------- Podwale 6–8 (19:25)
MURAL_V = (3.6, 12.9)        # mural od 3,6 m do 12,9 m (IMG_3228: dół nad klimatyzatorami, wstęga w trójkącie szczytu)
MURAL_SZER = .88             # szerokość muralu / szerokość ściany


def mural_skrzydlo(S, g, P, Hf, y0, k_nr):
    """Skrzydło za Starym Rynkiem 15 (OSM w139614956; IMG_3226, 3228–3230): żółty tynk, ściana szczytowa od Podwala
    (prostokąt + trójkąt, jedna płaszczyzna) z muralem właściciela w obrysie ściany (nic nie wystaje ponad połacie),
    klimatyzatory pod muralem, od północy okna w jednej osi; dach dwuspadowy z dachówki na narożnikach obrysu
    (19:36 właściciel: „coś zrobiłeś niepotrzebnego na dachu” — dach z prostokąta bounds wystawał poza ściany)."""
    from shapely.geometry.polygon import orient
    He, Hk = 10.4, 14.6
    P = orient(P.simplify(.3, preserve_topology=True), 1.0)
    pts = list(P.exterior.coords)[:-1]
    # krawędzie: wschodnia (szczyt), zachodnia (przy tyłach Starego Rynku), północna i południowa (okapy)
    kr = [(pts[i], pts[(i + 1) % len(pts)]) for i in range(len(pts))]
    def nx(e):
        (a0, b0), (a1, b1) = e; t = np.array([a1 - a0, b1 - b0]); t /= np.linalg.norm(t); n = np.array([t[1], -t[0]])
        c = Point((a0 + a1) / 2 + n[0] * .3, (b0 + b1) / 2 + n[1] * .3)
        return -n if P.contains(c) else n
    wsch = max(kr, key=lambda e: nx(e)[0]); zach = min(kr, key=lambda e: nx(e)[0])
    pn = max(kr, key=lambda e: nx(e)[1]); pd = min(kr, key=lambda e: nx(e)[1])
    for e in kr:
        (a0, b0), (a1, b1) = e
        F = lico(S, g, P, (a0, b0), (a1, b1)); L = F.L
        if e is wsch:
            sciana = Polygon([(0, -1.5), (L, -1.5), (L, He), (L / 2, Hk), (0, He)])
            u0, u1 = L * (1 - MURAL_SZER) / 2, L * (1 + MURAL_SZER) / 2; v0, v1 = MURAL_V
            F.tri("pw_mural", sciana, uv1=lambda u, v: ((u - u0) / (u1 - u0), (v - v0) / (v1 - v0)))
            F.relief("cokol4", box(-.02, -1.5, L + .02, .5), .03)
            for u, v in ((L * .2, .7), (L * .42, .7), (L * .64, .7), (L * .8, 2.4), (L * .9, 2.4)):
                S.box(g, "gb_opaska_biala", F.P(u, v, 0), F.t, UP, F.n, .8, .55, .3)
        elif e is pn and L > 3:
            otw = [box(L - 1.7, v, L - .7, v + 1.5) for v in (1.2, 4.4, 7.6)]
            F.sciana("pw_zolty", -1.5, He, otw)
            for q in otw: F.okno(q, k_nr, gl=.15, mat_osc="pw_bialy", mat_ramy="pcv", rygle=[q.bounds[3] - .45]); k_nr += 1
            F.relief("cokol4", box(-.02, -1.5, L + .02, .5), .03)
        elif e is zach:
            continue                                                          # przy ścianie tylnej Starego Rynku
        else:
            F.sciana("pw_zolty", -1.5, He, [])
    A = lambda p, y: np.array([p[0], y, p[1]])
    (w0, w1), (z0_, z1_) = wsch, zach
    gw = ((w0[0] + w1[0]) / 2, (w0[1] + w1[1]) / 2); gz = ((z0_[0] + z1_[0]) / 2, (z0_[1] + z1_[1]) / 2)
    for e in (pn, pd):                                                        # połać od okapu do kalenicy
        (a, b) = e
        da = min((np.hypot(a[0] - q[0], a[1] - q[1]), q) for q in (w0, w1))[1]
        ka, kb = (gw, gz) if np.hypot(a[0] - gw[0], a[1] - gw[1]) < np.hypot(a[0] - gz[0], a[1] - gz[1]) else (gz, gw)
        polac(S, g, "pw_dachowka", [A(a, He), A(b, He), A(kb, Hk), A(ka, Hk)])
    return k_nr


def podwale8(S, g, P, Hf, y0, k_nr):
    """Podwale 8 (OSM w891521266; IMG_3227, 3229, 3230): kremowy tynk, 4 kondygnacje. Od północy (od parkingu) ślepa
    ściana szczytowa z dwoma małymi okienkami w górnej części i rurą spustową; od Podwala 4 osie okien, drzwi
    z podestem, gzyms pod okapem; dach z czerwonej dachówki."""
    from shapely.geometry.polygon import orient
    Ht = 13.2
    for (a0, b0), (a1, b1) in zip(list(orient(P, 1.0).exterior.coords), list(orient(P, 1.0).exterior.coords)[1:]):
        if math.hypot(a1 - a0, b1 - b0) < .3: continue
        F = lico(S, g, P, (a0, b0), (a1, b1)); L = F.L; gr = _grunt(F, Hf, y0)
        if F.n[2] > .7:                                                       # ślepa ściana od parkingu (IMG_3229)
            otw = [box(L * .82, 9.0, L * .82 + .6, 10.0), box(L * .82, 11.4, L * .82 + .6, 12.2)]
            F.sciana("k_kremowy2", -1.5, Ht, otw)
            for q in otw: F.okno(q, k_nr, gl=.12, mat_ramy="pcv", slupki=[], rygle=[]); k_nr += 1
            S.rura(g, "gb_alu", F.P(.25, -1.0, .12), F.P(.25, Ht - .3, .12), .05, seg=6)
            F.relief("k_kremowy2", box(-.02, Ht - 2.4, L + .02, Ht - 2.3), .02)          # ślad dachu sąsiada (IMG_3229)
        elif F.n[0] > .7 and L > 5:                                           # od Podwala (IMG_3227)
            n_ = 4; osie = [L * (i + .5) / n_ for i in range(n_)]
            otw = [box(u - .6, v, u + .6, v + 1.7) for u in osie for v in (1.4, 4.6, 7.8, 10.9)]
            drzwi = box(osie[0] - .7, max(gr(osie[0]), 0.0) + .5, osie[0] + .7, 3.2)
            otw = [q for q in otw if not q.intersects(drzwi)]
            F.sciana("k_kremowy2", -1.5, Ht, otw + [drzwi])
            for q in otw: F.okno(q, k_nr, gl=.18, mat_osc="pw_bialy", mat_ramy="pcv", rygle=[q.bounds[3] - .5]); k_nr += 1
            F.drzwi(drzwi, "gb_drzwi", gl=.2)
            S.box(g, "gb_stopnie", F.P(drzwi.bounds[0] - .3, -.3, 0), F.t, UP, F.n, drzwi.bounds[2] - drzwi.bounds[0] + .6, .8, 1.2)
            F.relief("pw_bialy", box(-.02, Ht - .5, L + .02, Ht - .2), .12)
            F.relief("cokol4", box(-.02, -1.5, L + .02, .6), .04)
        else:
            n_ = max(1, int(L // 3.0)); osie = [L * (i + .5) / n_ for i in range(n_)]
            otw = [box(u - .55, v, u + .55, v + 1.5) for u in osie for v in (4.6, 7.8, 10.9)] if L > 4 else []
            F.sciana("k_kremowy2", -1.5, Ht, otw)
            for q in otw: F.okno(q, k_nr, gl=.15, mat_ramy="pcv"); k_nr += 1
    from pierzeja_pn import dach_spadzisty
    dach(S, g, P, Ht - .05, mat="papa")
    return k_nr


# ------------------------------------------------------------------------------------------------- całość
def _y0(Hf, P, linia=None):
    if linia is not None:
        ln = LineString(linia)
        pts = [ln.interpolate(f, normalized=True) for f in np.linspace(0, 1, 9)]
        c = P.centroid
        xs, zs = [], []
        for p in pts:
            d = np.array([p.x - c.x, p.y - c.y]); d /= max(np.linalg.norm(d), 1e-6)
            q = ln.interpolate(ln.project(p)); xs.append(q.x); zs.append(q.y)
        n = np.array([T_NS[1], -T_NS[0]]) * -1                               # na północ (do Brdy)
        xs = np.array(xs) + n[0] * .8; zs = np.array(zs) + n[1] * .8
        return float(Hf(xs, zs).min())
    b = P.buffer(.8, join_style=2).exterior
    pts = [b.interpolate(s) for s in np.arange(0, b.length, 1.0)]
    return float(Hf(np.array([p.x for p in pts]), np.array([p.y for p in pts])).min())


def zbuduj(S, polys, Hf, W):
    """polys: {osm: Polygon}. Buduje budynki, schody, pomost z balustradą, mur parkingu, rzeźbę. Zwraca {klucz: Polygon}."""
    from kit import Siatka
    k_nr = 0; bryly = {}
    for k, osm in OSM.items():
        if osm not in polys: continue
        P = polys[osm]; g = G + "_" + k; T = Siatka()
        if k == "lloyd":
            y0 = _y0(Hf, P, [P_ns(-25.56, .37), P_ns(-20.49, .26), P_ns(-19.75, 1.07), P_ns(-10.42, 1.29)])
            k_nr = lloyd(T, g, P, Hf, y0, k_nr)
        elif k == "spichrze":
            y0 = H_BUL
            k_nr = spichrze(T, g, P, k_nr)
        elif k == "pzu":
            y0 = _y0(Hf, P)
            k_nr = pzu(T, g, P, Hf, y0, k_nr)
        elif k == "g25":
            y0 = _y0(Hf, P)
            k_nr = g25(T, g, P, Hf, y0, k_nr)
        elif k in ("g18", "g20", "g20b"):
            y0 = _y0(Hf, P)
            ryz = {"g18": [(-18.6, -224.2), (8.21, -223.05)]}.get(k, [])
            k_nr = ceglany_gmach(T, g, P, Hf, y0, k_nr, ryzalit=ryz)
        elif k == "sowa":
            y0 = _y0(Hf, P)
            k_nr = sowa(T, g, P, Hf, y0, k_nr)
        elif k in ("mural", "podwale8"):
            y0 = _y0(Hf, P)
            k_nr = {"mural": mural_skrzydlo, "podwale8": podwale8}[k](T, g, P, Hf, y0, k_nr)
        elif k in ("kubryk", "pub3", "podwale5"):
            y0 = _y0(Hf, P)
            k_nr = {"kubryk": kubryk, "pub3": pub3, "podwale5": podwale5}[k](T, g, P, Hf, y0, k_nr)
        elif k in ("pizzeria", "eljazz", "kreta3"):
            y0 = _y0(Hf, P)
            k_nr = {"pizzeria": pizzeria, "eljazz": eljazz_naroznik, "kreta3": kreta3_skrzydlo}[k](T, g, P, Hf, y0, k_nr)
        else:
            y0 = _y0(Hf, P.intersection(box(-61.0, -222.0, -24.0, -205.0)))
            k_nr = teatr(T, g, P, Hf, y0, k_nr)
        for key, c in T.cz.items():
            v = np.array(c["v"]); v[:, 1] += y0
            d = S._c(*key); b0 = len(d["v"])
            d["v"] += [tuple(p) for p in v]
            for f in ("n", "t", "uv", "uv1"): d[f] += c[f]
            d["i"] += [b0 + q for q in c["i"]]
        bryly[k.upper()] = P
    schody(S, Hf, W)
    if OSM["lloyd"] in polys:                                          # obrzeże rabat z cegły
        r = rabaty_lloyda(polys[OSM["lloyd"]])
        for q in getattr(r, "geoms", [r]):
            ln = q.exterior.difference(polys[OSM["lloyd"]].buffer(.3))
            for cz in getattr(ln, "geoms", [ln]):
                if cz.length > 1.0:
                    _murek(S, G + "_schody", "gb_cegla_murek", list(cz.coords), lambda x, z: _hf(Hf, x, z) + .28, gr=.22, h_dol=.8, krok=.6)
    balustrada_pomostu(S, Hf, W)
    rzezba_parku(S, Hf, W)
    return bryly


BRAK_ZDJEC = ["Grodzka 25 — tylko z daleka (IMG_2998–2999): okna i drzwi od parku wg wzoru",
              "PZU — elewacje zachodnia i południowa bez zdjęć (jak wschodnia)"]
