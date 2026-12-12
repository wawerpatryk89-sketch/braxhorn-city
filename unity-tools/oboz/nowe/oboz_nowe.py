"""OBÓZ — nowe części obozu (właściciel 30.11.2026, 23:18–23:31): byk z płotem na rondzie, trzy areny, domki urządzone
po wojskowemu, stanowiska zadań. Podgląd i gra czytają te same trójkąty (GLB do podglądu, BYD2 do Unity).

Układ = układ generatora obozu (CampusLayout.json, BraxObozCampus.cs): metry rzeczywiste, x wschód, z północ,
brama na z = −125, rondo w (0, −94). Gra mnoży cały obóz przez K = 1,294 (P() w BraxObozEnvironment.cs).
Grupy zaczynające się od „_kontekst/” to obrysy istniejących budowli z kodu — tylko do podglądu, gra ich nie stawia.

Użycie: python3 oboz_nowe.py <katalog_wyjścia> [części: byk,arena1,domek,kontekst]
"""
import json
import math
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import Siatka, UP, nrm, zapisz_bin, zapisz_glb, trojkaty, scal_wg_budynku  # noqa: E402
from geo import bx, bx_dol, walec, stozek, wielokat, graniastoslup, poduszka, bal, obrot, osie, obrotowa, szwy, torus, linka  # noqa: E402
import paleta  # noqa: E402

PUNKTY = {"modele": [], "akcje": [], "ruchome": []}


# paczka biblioteki -> katalog w Assets/Source/Prywatne/Miasto (pole "target" w manifeście paczki na gałęzi R1)
CEL_PACZKI = {"braxhorn-sklep-walka-01": "sklep_walka_01", "braxhorn-sklep-sprzet-01": "sklep_sprzet_01",
              "braxhorn-sklep-boks-01": "silownia_boks_01", "braxhorn-sklep-boks-02": "silownia_boks_02"}


def model(plik, pakiet, pos, yaw=0.0, skala=1.0, opis=""):
    """Model z biblioteki właściciela (wydanie oboz-owner-remodel albo paczka braxhorn-sklep-*)."""
    PUNKTY["modele"].append({"plik": plik, "pakiet": pakiet, "cel": CEL_PACZKI.get(pakiet, ""),
                             "pos": [round(float(v), 3) for v in pos], "yaw": yaw, "skala": skala, "opis": opis})


# =====================================================================================================================
# BYK NA RONDZIE — płot dookoła cokołu (właściciel 23:25: „mój byk … ma być z płotem taki duży”)
# =====================================================================================================================
RONDO = np.array([0., 0., -94.])
WYSPA_R = 6.0                                  # zielona wyspa (BraxObozCampus.cs: Disc r = 6)
COKOL = (3.4, .80, 5.4)                        # cokół kamienny, środek y = .53 (od .13 do .93)


def byk_plot(s):
    g = "byk/plot"
    r = 4.55                                   # płot: 1,36 m od narożnika cokołu, 1,45 m trawy do krawędzi wyspy
    n_slup = 12
    y0 = .16                                   # wyspa .16 (Disc y .16)
    # podmurówka: pierścień z kamienia 0,30 × 0,25
    seg = 48
    for k in range(seg):
        a0, a1 = 2 * math.pi * k / seg, 2 * math.pi * (k + 1) / seg
        pts = []
        for rr in (r - .15, r + .15):
            pts.append((rr * math.cos(a0), rr * math.sin(a0)))
            pts.append((rr * math.cos(a1), rr * math.sin(a1)))
        quad = [pts[0], pts[2], pts[3], pts[1]]
        graniastoslup(s, g + "/podmurowka", "kamien", [(x + RONDO[0], z + RONDO[2]) for x, z in quad], y0 - .05, y0 + .25,
                      m_gora="kamien_plyta")
    # słupy kamienne z czapą
    for k in range(n_slup):
        a = 2 * math.pi * (k + .5) / n_slup
        c = RONDO + np.array([r * math.cos(a), 0, r * math.sin(a)])
        yaw = -math.degrees(a)
        bx_dol(s, g + "/slupy", "kamien", c + UP * (y0 + .25), (.42, 1.05, .42), yaw)
        poduszka(s, g + "/slupy", "kamien_plyta", c + UP * (y0 + 1.30), (.54, .10, .54), yaw, .03)
        stozek(s, g + "/slupy", "mosiadz", c + UP * (y0 + 1.40), c + UP * (y0 + 1.62), .09, 8)
    # przęsła: czarna stal kuta — dwie poprzeczki, pręty co 11 cm z grotami
    for k in range(n_slup):
        a0 = 2 * math.pi * (k + .5) / n_slup + .055; a1 = 2 * math.pi * (k + 1.5) / n_slup - .055
        p0 = RONDO + np.array([r * math.cos(a0), 0, r * math.sin(a0)]); p1 = RONDO + np.array([r * math.cos(a1), 0, r * math.sin(a1)])
        for h in (.42, 1.12):
            walec(s, g + "/przesla", "stal_czarna", p0 + UP * (y0 + h), p1 + UP * (y0 + h), .022, 8)
        L = float(np.linalg.norm(p1 - p0)); n = max(2, int(L / .11))
        for i in range(1, n):
            p = p0 + (p1 - p0) * i / n
            walec(s, g + "/przesla", "stal_czarna", p + UP * (y0 + .25), p + UP * (y0 + 1.22), .011, 6, kapsle=False)
            stozek(s, g + "/przesla", "mosiadz", p + UP * (y0 + 1.22), p + UP * (y0 + 1.34), .022, 6)


def byk_kontekst(s):
    """Podgląd: rondo, wyspa i cokół z kodu obozu (w grze stoją już w BraxObozCampus.cs)."""
    g = "_kontekst/rondo"
    pts = [(RONDO[0] + 18 * math.cos(2 * math.pi * k / 64), RONDO[2] + 18 * math.sin(2 * math.pi * k / 64)) for k in range(64)]
    graniastoslup(s, g, "zwir", pts, -.05, .095)
    pts = [(RONDO[0] + WYSPA_R * math.cos(2 * math.pi * k / 64), RONDO[2] + WYSPA_R * math.sin(2 * math.pi * k / 64)) for k in range(64)]
    graniastoslup(s, g, "kamien", pts, .05, .16, m_gora="trawa_wyspy")
    bx(s, g, "kamien", RONDO + UP * .53, COKOL)
    model("A_charging_bull_statu_0725030443_refine.glb", "oboz-owner-remodel-20261105", RONDO + UP * .93, 180, 4.0,
          "byk właściciela ×4 (BraxObozCampus.RondoBull)")


# =====================================================================================================================
# ARENA 1 — KLATKA pod wiatą z bali (miejsce dzisiejszego oktagonu w (0, −5))
# =====================================================================================================================
A1 = np.array([0., 0., -6.])


def oktagon_pts(c, R, faza=22.5):
    return [(c[0] + R * math.cos(math.radians(faza + 45 * k)), c[2] + R * math.sin(math.radians(faza + 45 * k))) for k in range(8)]


def klatka(s, g, c, apot=4.5, podest=.9):
    R = apot / math.cos(math.radians(22.5))
    # podest: boki obite czarną skórą, płyta z desek, mata w klatce, fartuch poza siatką
    graniastoslup(s, g + "/podest", "skora_czarna", oktagon_pts(c, R + .75), 0, podest - .06, m_gora="deski_podest")
    graniastoslup(s, g + "/podest", "plotno_klatki", oktagon_pts(c, R + .70), podest - .06, podest)
    yb = podest
    wierz = oktagon_pts(c, R)
    for k in range(8):
        x0, z0 = wierz[k]; x1, z1 = wierz[(k + 1) % 8]
        a = np.array([x0, yb, z0]); b = np.array([x1, yb, z1])
        # słupek stalowy w piance, poręcz górna w piance
        walec(s, g + "/slupki", "stal_czarna", a, a + UP * 1.95, .05, 10)
        walec(s, g + "/slupki", "skora_czarna", a + UP * .02, a + UP * 1.80, .13, 14)
        walec(s, g + "/poreczka", "skora_czarna", a + UP * 1.80, b + UP * 1.80, .075, 12)
        walec(s, g + "/poreczka", "stal_czarna", a + UP * .05, b + UP * .05, .03, 8)
        # siatka: dwie strony (wycinana maska, widoczna z obu stron)
        d = (b - a) / np.linalg.norm(b - a); n = np.cross(UP, d)
        cen = np.array([c[0], 0, c[2]])
        if np.dot(n, (a + b) / 2 - cen) < 0: n = -n
        a2, b2 = a + d * .12, b - d * .12
        for kier in (n, -n):
            s.quad(g + "/siatka", "siatka_klatki", a2 + UP * .08 + kier * .005, b2 + UP * .08 + kier * .005,
                   b2 + UP * 1.74 + kier * .005, a2 + UP * 1.74 + kier * .005, kier=kier)
    # drzwi (dwie ściany: N i S) — rama z rurek
    for k in (1, 5):
        x0, z0 = wierz[k]; x1, z1 = wierz[(k + 1) % 8]
        a = np.array([x0, yb, z0]); b = np.array([x1, yb, z1]); m_ = (a + b) / 2; d = (b - a) / np.linalg.norm(b - a)
        for e in (-.55, .55):
            walec(s, g + "/drzwi", "stal_czarna", m_ + d * e + UP * .05, m_ + d * e + UP * 1.75, .028, 8)
        walec(s, g + "/drzwi", "stal_czarna", m_ - d * .55 + UP * 1.0, m_ + d * .55 + UP * 1.0, .02, 8)
    # schody na podest (od południa — od wejścia zawodników)
    for i in range(5):
        h = podest * (i + 1) / 5
        bx_dol(s, g + "/schody", "deski_podest", c + np.array([0, 0, -(R + .75) - .32 * (4 - i) - .16]), (1.6, h, .32))
    for e in (-.85, .85):
        walec(s, g + "/schody", "stal_czarna", c + np.array([e, .2, -(R + .75) - 1.6]), c + np.array([e, podest + .9, -(R + .75) - .05]), .025, 8)
    # stołki narożników (czerwony / niebieski) przy fartuchu
    for kol, k in (("skora_czerwona", 2), ("skora_niebieska", 6)):
        x, z = oktagon_pts(c, R + .42)[k]
        stolek_naroznika(s, g + "/narozniki", kol, np.array([x, podest, z]))


def stolek_naroznika(s, g, kol, p):
    """Stołek narożnika: trzy stalowe nogi z obręczą, okrągłe siedzisko obite skórą w kolorze narożnika."""
    for k in range(3):
        a = 2 * math.pi * k / 3
        walec(s, g, "stal_czarna", p + np.array([.17 * math.cos(a), 0, .17 * math.sin(a)]), p + np.array([.12 * math.cos(a), .44, .12 * math.sin(a)]), .014, 6)
    for k in range(12):
        a0, a1 = 2 * math.pi * k / 12, 2 * math.pi * (k + 1) / 12
        walec(s, g, "stal_czarna", p + np.array([.155 * math.cos(a0), .2, .155 * math.sin(a0)]), p + np.array([.155 * math.cos(a1), .2, .155 * math.sin(a1)]), .009, 5, kapsle=False)
    walec(s, g, kol, p + UP * .44, p + UP * .52, .19, 18, m_kaps=kol)


def trybuny(s, g, c, d0=7.4, rzedy=5, dl0=12.0, strony=(0, 90, 270)):
    """Ławy widowni z desek na konstrukcji z bali, siedziska obite skórą (właściciel 23:31). Strona 180 (południe)
    zostaje wolna na wejście zawodników i widzów."""
    for yaw in strony:
        ex, ez = osie(yaw)                     # ez = kierunek „od środka” dla danej strony
        for i in range(rzedy):
            d = d0 + .95 * i; h = .42 * i; L = dl0 + 1.9 * i
            sr = np.asarray(c, float) + ez * (d + .475)
            # stopień: podest z desek (gdzie stoją stopy) i czoło z desek
            bx_dol(s, g + "/stopnie", "deski_podest", sr + UP * 0, (L, h + .06, .95), yaw) if i else None
            # siedzisko: deska 0,05 na wysokości h + 0,42, obicie skórzane na wierzchu
            ys = h + .40
            for e in np.linspace(-L / 2 + .3, L / 2 - .3, max(2, int(L / 1.6) + 1)):
                p = sr + ex * e + ez * .18
                bx_dol(s, g + "/nogi", "belka", p + UP * h, (.1, .40, .30), yaw)
            bx_dol(s, g + "/siedziska", "deski_podest", sr + ez * .18 + UP * ys, (L, .05, .36), yaw)
            poduszka(s, g + "/obicia", "skora_brazowa", sr + ez * .18 + UP * (ys + .05), (L - .1, .07, .34), yaw, .025)
        # tylna balustrada z bali
        dz = d0 + .95 * rzedy; hz = .42 * (rzedy - 1) + .06
        Lb = dl0 + 1.9 * (rzedy - 1)
        for e in np.linspace(-Lb / 2, Lb / 2, 6):
            p = np.asarray(c, float) + ex * e + ez * (dz - .08)
            bal(s, g + "/balustrada", p + UP * hz, p + UP * (hz + 1.05), .07, 10)
        a = np.asarray(c, float) + ex * (-Lb / 2) + ez * (dz - .08); b = np.asarray(c, float) + ex * (Lb / 2) + ez * (dz - .08)
        bal(s, g + "/balustrada", a + UP * (hz + 1.0), b + UP * (hz + 1.0), .06, 10)


def wiata(s, g, c, szer=32.0, dl=32.0, okap=5.2, kalenica=8.4, rozstaw=6.4):
    """Wiata z bali: słupy na obwodzie, kratownice z bali co 6,4 m, płatwie, dach z blachy na rąbek (owner list)."""
    c = np.asarray(c, float); hx, hz = szer / 2, dl / 2
    zs = np.arange(-hz, hz + .01, rozstaw)
    for z in zs:
        for x in (-hx, hx):
            p = c + np.array([x, 0, z])
            bx_dol(s, g + "/stopy", "kamien", p, (.7, .35, .7))
            bal(s, g + "/slupy", p + UP * .35, p + UP * okap, .2, 14)
            # zastrzały
            for e in (1, -1):
                if (z == zs[0] and e < 0) or (z == zs[-1] and e > 0):
                    continue
                bal(s, g + "/zastrzaly", p + UP * (okap - 1.4), p + UP * (okap - .1) + np.array([0, 0, e * 1.3]), .08, 8)
            bal(s, g + "/zastrzaly", p + UP * (okap - 1.4), p + UP * (okap - .1) + np.array([-np.sign(x) * 1.3, 0, 0]), .08, 8)
        # kratownica: pas dolny, krokwie, słupek środkowy, krzyżulce
        L_ = c + np.array([-hx, okap, z]); P_ = c + np.array([hx, okap, z]); K_ = c + np.array([0, kalenica, z])
        bal(s, g + "/kratownice", L_, P_, .16, 12)
        bal(s, g + "/kratownice", L_ + UP * .1, K_, .15, 12)
        bal(s, g + "/kratownice", P_ + UP * .1, K_, .15, 12)
        bal(s, g + "/kratownice", c + np.array([0, okap, z]), K_, .12, 10)
        for e in (-1, 1):
            bal(s, g + "/kratownice", c + np.array([0, okap, z]), c + np.array([e * hx / 2, okap + (kalenica - okap) / 2, z]), .09, 8)
            bal(s, g + "/kratownice", c + np.array([e * hx / 2, okap, z]), c + np.array([e * hx / 2, okap + (kalenica - okap) / 2, z]), .09, 8)
    # oczepy wzdłuż (na słupach)
    for x in (-hx, hx):
        bal(s, g + "/oczepy", c + np.array([x, okap, -hz - .3]), c + np.array([x, okap, hz + .3]), .17, 12)
    # płatwie i dach
    nach = math.atan2(kalenica - okap, hx)
    for t in np.linspace(.08, .95, 6):
        for e in (-1, 1):
            p = c + np.array([e * hx * (1 - t), okap + (kalenica - okap) * t + .2, 0])
            bx(s, g + "/platwie", "belka", p, (.14, .18, dl + .6))
    for e in (-1, 1):
        a = c + np.array([e * (hx + .9), okap - .9 * math.tan(nach) + .35, -hz - .8])
        b = c + np.array([e * (hx + .9), okap - .9 * math.tan(nach) + .35, hz + .8])
        kk = c + np.array([0, kalenica + .35, hz + .8]); kp = c + np.array([0, kalenica + .35, -hz - .8])
        s.quad(g + "/dach", "blacha_dach", a, b, kk, kp, kier=np.array([e * math.sin(nach), math.cos(nach), 0]))
        s.quad(g + "/dach", "deski_podest", a - UP * .04, b - UP * .04, kk - UP * .04, kp - UP * .04,
               kier=-np.array([e * math.sin(nach), math.cos(nach), 0]))
    # gąsior
    walec(s, g + "/dach", "blacha_dach", c + np.array([0, kalenica + .38, -hz - .8]), c + np.array([0, kalenica + .38, hz + .8]), .12, 10)


def lampy_nad_klatka(s, g, c, y_belki, y=4.6):
    for dx, dz in ((-2.4, -3.2), (2.4, -3.2), (-2.4, 3.2), (2.4, 3.2)):     # pod kratownicami z = ±3,2
        p = np.asarray(c, float) + np.array([dx, y, dz])
        bx(s, g, "stal_czarna", p, (.62, .22, .42))
        bx(s, g, "stal_ocynk", p + UP * .14, (.5, .06, .3))
        for e in (-.25, .25):
            walec(s, g, "stal_czarna", p + np.array([e, .11, 0]), np.array([p[0] + e, y_belki, p[2]]), .008, 5, kapsle=False)
        # rama z żeberkami chłodzącymi
        for e in np.linspace(-.24, .24, 7):
            bx(s, g, "stal_czarna", p + np.array([e, .14, 0]), (.012, .06, .40))


def flagi(s, g, c, y_belki):
    for x, z in ((-9.6, -16), (9.6, -16), (-9.6, 16), (9.6, 16), (0, 16)):
        p = np.asarray(c, float) + np.array([x, y_belki - .2, z])
        walec(s, g, "belka", p + np.array([-1.0, 0, 0]), p + np.array([1.0, 0, 0]), .035, 8)
        a, b = p + np.array([-.95, -.05, 0]), p + np.array([.95, -.05, 0])
        for kier in (np.array([0, 0, 1.]), np.array([0, 0, -1.])):
            s.quad(g, "flaga_bordo", a + kier * .004, b + kier * .004, b - UP * 2.8 + kier * .004, a - UP * 2.8 + kier * .004, kier=kier)


def arena1(s):
    g = "arena1"
    c = A1
    # posadzka: pokład z desek pod całą wiatą (na palach 0,15)
    bx_dol(s, g + "/poklad", "deski_podloga", c, (31.0, .15, 31.0))
    klatka(s, g + "/klatka", c + UP * .15)
    trybuny(s, g + "/trybuny", c + UP * .15)
    wiata(s, g + "/wiata", c + UP * .15)
    lampy_nad_klatka(s, g + "/lampy", c + UP * .15, 5.2 + .15)
    flagi(s, g + "/flagi", c, 5.2 + .15)
    # wejście zawodników od południa: brama z bali z belką
    for x in (-3.2, 3.2):
        p = c + np.array([x, .15, -15.2])
        bal(s, g + "/brama", p, p + UP * 3.6, .18, 12)
    bal(s, g + "/brama", c + np.array([-3.6, 3.55, -15.2]), c + np.array([3.6, 3.55, -15.2]), .16, 12)
    PUNKTY["akcje"].append({"id": "arena1_walka", "pos": (c + np.array([0, 1.05, 0])).tolist(), "opis": "ARENA 1 — KLATKA: walka"})


# =====================================================================================================================
# ARENA 2 — RING (boks / kickboxing) w hali z bali i desek, wschód obozu (46, −75), wejście od północy (od obozu)
# =====================================================================================================================
A2 = np.array([44., 0., -74.])


def ring(s, g, c, bok=6.1, podest=1.0):
    """Ring bokserski (1.12 wieczór, właściciel: „dlaczego to jest białe w środku”, „schódki chuj wie po co”): płótno
    granatowe (nie białe) z logo BRAXHORN, fartuch bordo z napisami na czterech bokach, 4 narożniki z poduszkami
    (czerwony, niebieski, dwa neutralne), 4 liny, prawdziwe schody ringowe ze stalowymi policzkami i poręczami:
    od północy na końcu chodnika z wrót (wejście Braxa) i od południa przy czerwonym narożniku (wejście Nyxy).
    Schody mają stopnie 20 cm — kapsuła gracza wchodzi po nich na fartuch ringu."""
    c = np.asarray(c, float); h = bok / 2; f = h + .6
    bx_dol(s, g + "/podest", "skora_bordo", c, (2 * f, podest - .05, 2 * f))
    bx_dol(s, g + "/podest", "plotno_ringu_granat", c + UP * (podest - .05), (2 * f, .05, 2 * f))
    naroz = {(-1, -1): "skora_czerwona", (1, 1): "skora_niebieska", (1, -1): "skora_biala", (-1, 1): "skora_biala"}
    for (sx, sz), kol in naroz.items():
        p = c + np.array([sx * (h + .05), podest, sz * (h + .05)])
        walec(s, g + "/slupki", "stal_ocynk", p, p + UP * 1.55, .055, 12)
        poduszka(s, g + "/narozniki", kol, p + np.array([-sx * .09, .25, -sz * .09]), (.24, 1.25, .24), 45, .04)
    for k, y in enumerate((.45, .8, 1.15, 1.5)):
        kol = "skora_czerwona" if k == 3 else "skora_biala"
        rog = [c + np.array([sx * (h + .05), podest + y, sz * (h + .05)]) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        for i in range(4):
            walec(s, g + "/liny", kol, rog[i], rog[(i + 1) % 4], .028, 10, kapsle=False)
    for e in (-1, 1):                                   # pionowe łączniki lin na środku boków
        for p0 in (c + np.array([e * (h + .05), podest + .45, 0]), c + np.array([0, podest + .45, e * (h + .05)])):
            bx(s, g + "/liny", "skora_biala", p0 + UP * .52, (.07, 1.1, .07))
    schody_ringu(s, g + "/schody", c, np.array([0, 0, 1.]), 0.0, f, podest)          # północ: koniec chodnika z wrót
    schody_ringu(s, g + "/schody", c, np.array([0, 0, -1.]), -2.3, f, podest)        # południe: czerwony narożnik
    stolek_naroznika(s, g + "/narozniki", "skora_niebieska", c + np.array([-1.15, 0, f + .45]))
    stolek_naroznika(s, g + "/narozniki", "skora_czerwona", c + np.array([-1.15, 0, -f - .45]))
    # napisy: logo na płótnie (czytelne od wrót) i BRAXHORN na fartuchu z każdej strony (poza schodami)
    napis("ring/logo", c + UP * podest, "BRAXHORN", 180, 3.6, .7, (.93, .89, .76), 90)
    yf = (podest - .05) / 2
    for id_, pos, yaw in (("ring/fartuch_n", c + np.array([-1.75, yf, f]), 180), ("ring/fartuch_s", c + np.array([1.2, yf, -f]), 0),
                          ("ring/fartuch_e", c + np.array([f, yf, 0]), 270), ("ring/fartuch_w", c + np.array([-f, yf, 0]), 90)):
        napis(id_, pos, "BRAXHORN", yaw, 2.2, .36)


def schody_ringu(s, g, c, d, o, f, podest, szer=.9, n=5, bieg=.3):
    """Schody ringowe: n stopni po podest/n (20 cm), głębokość stopnia 30 cm, deski na dwóch stalowych policzkach,
    poręcze z obu stron. d = kierunek od środka ringu (oś z), o = przesunięcie wzdłuż boku (oś x)."""
    a = np.array([1., 0, 0]); d = np.asarray(d, float); c = np.asarray(c, float)
    baza = c + a * o
    gl = bieg * (n - 1)                                       # n−1 stopni na zewnątrz fartucha, n-ty = fartuch
    for k in range(1, n):
        top = podest * (n - k) / n
        p = baza + d * (f + (k - .5) * bieg) + UP * (top - .025)
        bx(s, g, "deski_podest", p, (szer, .05, bieg - .01))
        for e in (-1, 1):                                     # wspornik stopnia na policzku
            bx(s, g, "stal_czarna", p + a * e * (szer / 2 - .03) - UP * .055, (.04, .06, bieg - .03))
    for e in (-1, 1):
        bok_ = a * e * (szer / 2 - .03)
        dol = baza + bok_ + d * (f + gl + .02); gora = baza + bok_ + d * (f + .05) + UP * (podest - .07)
        walec(s, g, "stal_czarna", dol, gora, .035, 8)                                    # policzek (rura)
        walec(s, g, "stal_czarna", baza + bok_ + d * (f + .05), baza + bok_ + d * (f + .05) + UP * (podest - .07), .03, 8)
        bok2 = a * e * (szer / 2 + .02)
        pd = baza + bok2 + d * (f + gl - .05); pg = baza + bok2 + d * (f + .05)
        walec(s, g, "stal_ocynk", pd, pd + UP * .95, .022, 8)                              # słupki poręczy
        walec(s, g, "stal_ocynk", pg + UP * podest, pg + UP * (podest + .95), .022, 8)
        walec(s, g, "stal_ocynk", pd + UP * .95, pg + UP * (podest + .95), .022, 8)         # poręcz
        bx_dol(s, g, "guma", pd - UP * 0, (.1, .02, .1))                                  # stopka


def hala_ringu(s, g, c, szer=24.0, dl=28.0, okap=4.4, kalenica=7.6):
    c = np.asarray(c, float); hx, hz = szer / 2, dl / 2
    bx_dol(s, g + "/posadzka", "deski_podloga", c, (szer + .6, .15, dl + .6))
    wiata(s, g + "/konstrukcja", c + UP * .15, szer, dl, okap, kalenica, dl / 6)
    y0 = .15 + .35
    # ściany z desek do 3,0 m (pas świetlika nad nimi), wzdłuż dłuższych boków
    for e in (-1, 1):
        x = e * (hx + .12)
        t = (0, 0, 1) if e < 0 else (0, 0, -1)
        o = c + np.array([x, y0, -hz if e < 0 else hz])
        s.sciana(g + "/sciany", "deski_sciana", o, np.array(t, float), dl, 2.55, [])
        o2 = c + np.array([x - e * .02, y0, hz if e < 0 else -hz])
        s.sciana(g + "/sciany", "deski_sciana", o2, -np.array(t, float), dl, 2.55, [])
    # szczyt południowy pełny, północny z wrotami 4,4 × 3,4
    for zs, wrota in ((-hz, False), (hz, True)):        # wrota od północy (+z, od strony obozu)
        otw = [(hx - 2.2, hx + 2.2, 0, 3.4)] if wrota else []
        zn = 1 if zs > 0 else -1                       # strona szczytu
        # ściana od środka (normalna −zn) i od zewnątrz (+zn); normalna = UP × t (kit.Siatka.sciana)
        t_in = np.array([1., 0, 0]) * zn
        s.sciana(g + "/sciany", "deski_sciana", c + np.array([-hx * zn, y0, zs + .10 * zn]), t_in, szer, okap - .35, otw)
        s.sciana(g + "/sciany", "deski_sciana", c + np.array([hx * zn, y0, zs + .12 * zn]), -t_in, szer, okap - .35, otw)
        P = [c + np.array([-hx, okap + .15, zs]), c + np.array([hx, okap + .15, zs]), c + np.array([0, kalenica + .15, zs])]
        for kier in (np.array([0, 0, 1.]), np.array([0, 0, -1.])):
            pts = P if np.dot(np.cross(P[1] - P[0], P[2] - P[0]), kier) > 0 else [P[1], P[0], P[2]]
            s.tri_list(g + "/sciany", "deski_sciana", [p + kier * .1 for p in pts], kier, np.array([1., 0, 0]),
                       [(0, 0), (szer, 0), (hx, kalenica - okap)], None, [0, 1, 2])
    # wrota przesuwne na szynie (dwa skrzydła odsunięte na boki)
    for e in (-1, 1):
        p = c + np.array([e * 4.4, y0, hz + .25])
        bx_dol(s, g + "/wrota", "deski_skrzynia", p, (2.3, 3.4, .08))
        for y in (.4, 1.7, 3.0):
            bx(s, g + "/wrota", "stal_czarna", p + UP * y + np.array([0, 0, .05]), (2.3, .08, .02))
    walec(s, g + "/wrota", "stal_czarna", c + np.array([-6, y0 + 3.55, hz + .3]), c + np.array([6, y0 + 3.55, hz + .3]), .03, 8)


def arena2(s):
    g = "arena2"; c = A2
    hala_ringu(s, g, c)
    ring(s, g + "/ring", c + UP * .15)
    # widownia na dłuższych bokach (wschód i zachód), 4 rzędy; przy ringu ławka sędziów
    trybuny(s, g + "/trybuny", c + UP * .15, d0=5.4, rzedy=4, dl0=16.0, strony=(90, 270))
    bx_dol(s, g + "/sedziowie", "blat", c + np.array([0, .15 + .72, -5.2]), (3.0, .05, .7))
    for e in (-1.2, 0, 1.2):
        bx_dol(s, g + "/sedziowie", "belka", c + np.array([e, .15, -5.2]), (.06, .72, .6))
    for e in (-1.0, 0, 1.0):       # sędziowie siedzą za stołem przodem do ringu (oparcie od południa)
        krzeslo(s, g + "/sedziowie", c + np.array([e, .15, -5.95]), 180)
    turniej_hala(s, g + "/turniej", c + UP * .15)
    PUNKTY["akcje"].append({"id": "arena2_walka", "pos": (c + np.array([0, 1.2, 0])).tolist(), "opis": "ARENA 2 — RING: walka"})


def napis(id_, pos, tekst, yaw, szer, wys, kolor=(.93, .89, .76), pochyl=0.0):
    """Sam napis (bez stanowiska treningu): tablice turnieju, numery podium, logo na płótnie. W grze TextMesh
    (BraxObozNowe.Napisy, gałąź „tylko”), w podglądzie płaszczyzna z tekstem. yaw/pochyl = obrót Unity (stopnie);
    pos = środek powierzchni, na której leży napis; „|” = nowy wiersz."""
    PUNKTY["akcje"].append({"id": id_, "pos": [round(float(v), 4) for v in pos], "napis": tekst, "tylko": True,
                            "yaw": yaw, "pochyl": pochyl, "szer": szer, "wys": wys, "kolor": list(kolor)})


def turniej_hala(s, g, c):
    """1.12 (właściciel 19:31: „tę arenę trzeba zrobić ładniejszą … pod obóz, w stylu, bo tam będziemy robić turnieje”):
    hala ringu jako miejsce turnieju kończącego obóz — rama świateł nad ringiem, baner turnieju na ścianie południowej
    z podium 1–2–3 i pucharem, banery na ścianach bocznych, chodnik od wrót do ringu, drabinka turnieju przy wejściu,
    logo BRAXHORN na płótnie. c = poziom posadzki hali (y 0,15)."""
    c = np.asarray(c, float); hx, hz = 12.0, 14.0; f = 3.05 + .6; y_pas = 4.4      # pas dolny kratownic nad posadzką
    # --- rama świateł nad ringiem: stalowa rama 8,4 × 9,34 m zawieszona pod kratownicami z = ±4,67 ---
    yr = 3.75; zx, zz = 4.2, 4.667
    for e in (-1, 1):
        bx(s, g + "/swiatla", "stal_czarna", c + np.array([0, yr, e * zz]), (2 * zx + .1, .1, .1))
        bx(s, g + "/swiatla", "stal_czarna", c + np.array([e * zx, yr, 0]), (.09, .09, 2 * zz))
        for ex in (-1, 1):
            walec(s, g + "/swiatla", "stal_ocynk", c + np.array([ex * zx, yr + .05, e * zz]), c + np.array([ex * zx, y_pas, e * zz]), .012, 6, kapsle=False)
    lampy = [(x, e * zz) for e in (-1, 1) for x in (-2.8, 0.0, 2.8)] + [(e * zx, z) for e in (-1, 1) for z in (-1.6, 1.6)]
    for x, z in lampy:
        p = c + np.array([x, yr - .2, z])
        bx(s, g + "/swiatla", "stal_czarna", p, (.46, .26, .36))
        bx(s, g + "/swiatla", "lampa_klosz", p - UP * .135, (.38, .02, .28))
        for e in np.linspace(-.18, .18, 5):
            bx(s, g + "/swiatla", "stal_czarna", p + np.array([e, .15, 0]), (.012, .05, .32))
    # --- baner turnieju na ścianie południowej + podium 1–2–3 pod nim ---
    zb = -hz + .15
    bx(s, g + "/baner", "flaga_bordo", c + np.array([0, 3.15, zb]), (8.0, 1.5, .02))
    for y in (2.38, 3.92):
        walec(s, g + "/baner", "belka", c + np.array([-4.1, y, zb + .02]), c + np.array([4.1, y, zb + .02]), .04, 8)
    napis("turniej/baner", c + np.array([0, 3.15, zb + .011]), "TURNIEJ OBOZU|BRAXHORN", 180, 7.4, 1.25)
    zp = -12.2
    for x, h, nr in ((0.0, .62, "1"), (1.3, .44, "2"), (-1.3, .30, "3")):     # widz od wrót: 2 po lewej, 3 po prawej
        p = c + np.array([x, 0, zp])
        bx_dol(s, g + "/podium", "deski_podest", p, (1.24, h, 1.0))
        bx_dol(s, g + "/podium", "dywan_bordo", p + UP * h, (1.24, .02, 1.0))
        napis("turniej/podium" + nr, p + np.array([0, h * .5, .5]), nr, 180, .5, min(.42, h * .8))
    # --- z zewnątrz: szyld nad wrotami i dwa maszty z flagami przy wejściu (hala widoczna z obozu jako arena turnieju) ---
    bx(s, g + "/wejscie", "flaga_bordo", c + np.array([0, 4.95, hz + .26]), (5.0, 1.0, .02))
    for y in (4.43, 5.47):
        walec(s, g + "/wejscie", "belka", c + np.array([-2.6, y, hz + .29]), c + np.array([2.6, y, hz + .29]), .035, 8)
    napis("turniej/wejscie", c + np.array([0, 4.95, hz + .271]), "HALA TURNIEJOWA", 180, 4.6, .62)
    for e in (-1, 1):
        p = c + np.array([e * 6.4, -.15, hz + 1.4])            # poza odsuniętymi skrzydłami wrót, flagi na zewnątrz
        bx_dol(s, g + "/wejscie", "kamien", p, (.6, .3, .6))
        bal(s, g + "/wejscie", p + UP * .3, p + UP * 6.2, .09, 10)
        bal(s, g + "/wejscie", p + UP * 6.0 + np.array([e * .05, 0, 0]), p + UP * 6.0 + np.array([e * 1.1, 0, 0]), .04, 8)
        bx(s, g + "/wejscie", "flaga_bordo", p + UP * 4.85 + np.array([e * .6, 0, 0]), (.96, 2.3, .02))
    # --- banery na ścianach bocznych nad trybunami (bordo i krem na zmianę) ---
    for e in (-1, 1):
        for k, z in enumerate((-11.67, -7.0, -2.33, 2.33, 7.0, 11.67)):
            m = "flaga_bordo" if (k + (e > 0)) % 2 == 0 else "brezent"      # bordo i wojskowa oliwka, bez bieli
            p = c + np.array([e * (hx - .1), 3.3, z])
            bx(s, g + "/banery", m, p, (.02, 1.9, .95))
            walec(s, g + "/banery", "belka", p + np.array([-e * .02, .98, -.55]), p + np.array([-e * .02, .98, .55]), .025, 6)
    # --- chodnik od wrót do ringu ---
    z0 = f + 1.2 + .1                                          # chodnik zaczyna się za ostatnim stopniem schodów
    bx_dol(s, g + "/chodnik", "dywan_bordo", c + np.array([0, 0, (hz - .1 + z0) / 2]), (1.6, .012, hz - .1 - z0))
    for e in (-1, 1):
        bx_dol(s, g + "/chodnik", "mosiadz", c + np.array([e * .815, 0, (hz - .1 + z0) / 2]), (.03, .016, hz - .1 - z0 - .01))
    # --- drabinka turnieju przy wejściu (od zachodu, przodem do hali): tablica, którą WYPEŁNIA GRA ---
    # 1.12 wieczór (właściciel: „ta tablica chujowa”): tablica premium — stal, orzech, pas bordo, złote litery,
    # dwie latarnie nad płytą; na posadzce hali stalowe stopy zamiast kamieni.
    t = c + np.array([-6.4, 0, hz - .95])
    front, _, _ = szyld_premium(s, g + "/drabinka", t, np.array([0, 0, -1.]), 3.1, 1.9, .8, None, "DRABINKA TURNIEJU",
                                kamien=False, lampy=True, daszek=False, id_="turniej/drabinka")
    drabinka(s, g + "/drabinka", front)
    # --- puchar na stole sędziów ---
    pu = c + np.array([1.1, .72 + .05, -5.2])
    obrotowa(s, g + "/puchar", "mosiadz", pu, [(0, 0), (.08, 0), (.08, .035), (.03, .06), (.022, .15), (.05, .18), (.085, .26),
                                                 (.095, .33), (.088, .335), (0, .335)], 18)
    for e in (-1, 1):
        torus(s, g + "/puchar", "mosiadz", pu + np.array([e * .1, .27, 0]), .035, .008, 12, 6, os_=np.array([0, 0, 1.]))


# Uczestnicy turnieju obozu — dziś Brax i Nyxa (finał). Gdy dojdzie 10 zawodników z trenerem, wystarczy dopisać ich
# tutaj: drabinka rozrysuje się sama (16 miejsc, wolne losy), a gra (BraxObozDrabinka) wpisze wyniki po walkach.
UCZESTNICY = ["BRAX", "NYXA"]
NAZWY_RUND = {1: ["FINAŁ"], 2: ["PÓŁFINAŁ", "FINAŁ"], 3: ["ĆWIERĆFINAŁ", "PÓŁFINAŁ", "FINAŁ"],
              4: ["1/8 FINAŁU", "ĆWIERĆFINAŁ", "PÓŁFINAŁ", "FINAŁ"]}


def uklad_drabinki(n, szer=2.7, wys=1.0, gora=.34):
    """Układ drabinki pucharowej dla n zawodników (wspólny dla gry i podglądu): kolumny rund od lewej, w ostatniej
    zwycięzca. Zwraca listę pól (runda, nr, u, v, w, h) i liczbę rund. u, v = środek pola na desce (m)."""
    P = 1
    while P < max(2, n):
        P *= 2
    R = int(round(math.log2(P)))
    kol = R + 1; szer_kol = szer / kol
    pola = []
    for r in range(kol):
        ile = P >> r if r < R else 1
        rzad = wys / max(1, P >> r if r < R else 1)
        w = szer_kol * .74; h = min(.26, (wys / P) * .78) if r == 0 else min(.26, rzad * .5)
        for i in range(ile):
            u = -szer / 2 + szer_kol * (r + .5) - szer_kol * .08
            v = gora - (i + .5) * (wys / ile) if r < R else gora - wys / 2
            pola.append((r, i, u, v, w, h))
    return pola, R


def drabinka(s, g, front):
    """Tablica drabinki: ramki pól i łączniki (deska), napisy pól jako akcje „turniej/drabinka/r{runda}m{nr}” —
    pierwsza runda z nazwami zawodników, dalej „?”. Gra podmienia napisy wg stanu turnieju (BraxObozDrabinka)."""
    pola, R = uklad_drabinki(len(UCZESTNICY))
    # kreski poziome wystają 8 mm z deski, pionowe 4 mm — na skrzyżowaniach nie ma wspólnej płaszczyzny (migotanie)
    L = lambda u0, v0, u1, v1: bx(s, g, "skora_biala", front + np.array([(u0 + u1) / 2, (v0 + v1) / 2,
                                  -.00225 if abs(v1 - v0) > abs(u1 - u0) else -.0075]),
                                  (abs(u1 - u0) + (.02 if abs(v1 - v0) > abs(u1 - u0) else .014),
                                   abs(v1 - v0) + (.02 if abs(v1 - v0) <= abs(u1 - u0) else .014),
                                   .0115 if abs(v1 - v0) > abs(u1 - u0) else .017))      # tył w desce: 3,5 / 1 mm
    po = {(r, i): (u, v, w, h) for r, i, u, v, w, h in pola}
    for r, i, u, v, w, h in pola:
        L(u - w / 2, v + h / 2, u + w / 2, v + h / 2); L(u - w / 2, v - h / 2, u + w / 2, v - h / 2)     # ramka pola
        L(u - w / 2, v - h / 2, u - w / 2, v + h / 2); L(u + w / 2, v - h / 2, u + w / 2, v + h / 2)
        if r == 0:
            tekst = UCZESTNICY[i] if i < len(UCZESTNICY) else "WOLNY LOS"
        else:
            tekst = "?"
        napis("turniej/drabinka/r%dm%d" % (r, i), front + np.array([u, v, 0]), tekst, 0, w * .86, h * .62)
        if r < R:                                                 # łącznik do pola następnej rundy
            un, vn, wn, hn = po[(r + 1, i // 2)]
            xm = (u + w / 2 + un - wn / 2) / 2
            L(u + w / 2, v, xm, v)
            if i % 2 == 0:
                v2 = po[(r, i + 1)][1]
                L(xm, v, xm, v2); L(xm, (v + v2) / 2, un - wn / 2, (v + v2) / 2)
    for r in range(R + 1):
        u = po[(r, 0)][0]
        napis("turniej/drabinka/naglowek%d" % r, front + np.array([u, .45, 0]), (NAZWY_RUND[R] + ["ZWYCIĘZCA"])[r], 0,
              po[(r, 0)][2], .1, ZLOTO)
    napis("turniej/drabinka/status", front + np.array([0, -.8, 0]), "TURNIEJ W 7. DNIU OBOZU", 0, 2.6, .11, ZLOTO)


def krzeslo(s, g, p, yaw):
    """Krzesło z drewna, siedzisko i oparcie obite skórą."""
    T = lambda q: obrot(q, yaw, p)
    for dx in (-.2, .2):
        for dz in (-.2, .2):
            bx_dol(s, g, "belka", T((dx, 0, dz)), (.04, .45, .04), yaw)
        bx_dol(s, g, "belka", T((dx, .48, .2)), (.04, .47, .04), yaw)      # oparcie od wierzchu siedziska
    bx_dol(s, g, "belka", T((0, .45, 0)), (.42, .03, .42), yaw)
    poduszka(s, g, "skora_czarna", T((0, .48, 0)), (.42, .05, .42), yaw, .02)
    poduszka(s, g, "skora_czarna", T((0, .6, .205)), (.4, .32, .04), yaw, .01)


# =====================================================================================================================
# ARENA 3 — LEŚNA (polana na północnym zachodzie (−54, 5)): krąg z piasku w obwodzie z bali, widownia na nasypie
# z trzech pierścieni ław z bali (siedziska obite skórą), beczki z ogniem, słupy z oświetleniem.
# =====================================================================================================================
A3 = np.array([-54., 0., 5.])


def arena3(s):
    g = "arena3"; c = A3
    R = 5.2
    pts = lambda r, n=48: [(c[0] + r * math.cos(2 * math.pi * k / n), c[2] + r * math.sin(2 * math.pi * k / n)) for k in range(n)]
    graniastoslup(s, g + "/plac", "bloto", pts(R + 9.5, 64), -.08, .02)            # leśne błoto wokół kręgu (właściciel 1.12)
    graniastoslup(s, g + "/plac", "piasek_areny", pts(R), -.05, .06)
    # obwód: dwa leżące bale na palikach, z przerwą wejścia od południa
    n = 16
    for k in range(n):
        a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        if abs(math.degrees((a0 + a1) / 2) - 270) < 12:
            continue
        p0 = c + np.array([(R + .3) * math.cos(a0), 0, (R + .3) * math.sin(a0)]); p1 = c + np.array([(R + .3) * math.cos(a1), 0, (R + .3) * math.sin(a1)])
        bal(s, g + "/obwod", p0, p0 + UP * .95, .1, 10)
        for y in (.3, .72):
            bal(s, g + "/obwod", p0 + UP * y, p1 + UP * y, .13, 12)
    # nasyp z ubitej ziemi w trzech stopniach i ławy z bali z obiciem
    for i in range(3):
        r0, r1 = R + 1.3 + 1.2 * i, R + 2.5 + 1.2 * i; h = .35 * (i + 1)
        for k in range(36):
            a0, a1 = 2 * math.pi * k / 36, 2 * math.pi * (k + 1) / 36
            if abs(math.degrees((a0 + a1) / 2) - 270) < 14:
                continue
            q = [(c[0] + r0 * math.cos(a0), c[2] + r0 * math.sin(a0)), (c[0] + r0 * math.cos(a1), c[2] + r0 * math.sin(a1)),
                 (c[0] + r1 * math.cos(a1), c[2] + r1 * math.sin(a1)), (c[0] + r1 * math.cos(a0), c[2] + r1 * math.sin(a0))]
            graniastoslup(s, g + "/nasyp", "ziemia_ubita", q, -.05, h)
        nb = 12
        for k in range(nb):
            a0, a1 = 2 * math.pi * (k + .1) / nb, 2 * math.pi * (k + .9) / nb
            if abs(math.degrees((a0 + a1) / 2) - 270) < 16:
                continue
            rr = r0 + .45
            p0 = c + np.array([rr * math.cos(a0), h + .22, rr * math.sin(a0)]); p1 = c + np.array([rr * math.cos(a1), h + .22, rr * math.sin(a1)])
            bal(s, g + "/lawy", p0, p1, .2, 14)
            for p in (p0, p1):
                bx_dol(s, g + "/lawy", "bal_ciety", p - UP * .22, (.3, .1, .3))
            d = p1 - p0; L = float(np.linalg.norm(d)); yaw = math.degrees(math.atan2(d[2], d[0]))
            poduszka(s, g + "/obicia", "skora_brazowa", (p0 + p1) / 2 + UP * .17, (L - .3, .06, .3), yaw, .02)
    # beczki z ogniem i słupy z oświetleniem
    for k in range(4):
        a = math.radians(45 + 90 * k); p = c + np.array([(R + 1.0) * math.cos(a), 0, (R + 1.0) * math.sin(a)])
        walec(s, g + "/beczki", "stal_rdza", p, p + UP * .88, .29, 18)
        for y in (.2, .68):
            walec(s, g + "/beczki", "stal_czarna", p + UP * y, p + UP * (y + .03), .30, 18)
        for j in range(4):
            aa = 2.4 * j
            bal(s, g + "/beczki", p + np.array([.14 * math.cos(aa), .84, .14 * math.sin(aa)]), p + np.array([-.06 * math.cos(aa), 1.0, -.06 * math.sin(aa)]), .04, 6)
    for k in range(4):
        a = math.radians(45 + 90 * k); p = c + np.array([(R + 5.4) * math.cos(a), 0, (R + 5.4) * math.sin(a)])
        bal(s, g + "/slupy", p, p + UP * 7.0, .16, 12)
        bx(s, g + "/slupy", "stal_czarna", p + UP * 6.6 - nrm2(p - c) * .35, (.5, .3, .4), -math.degrees(a))
    PUNKTY["akcje"].append({"id": "arena3_walka", "pos": (c + UP * .5).tolist(), "opis": "ARENA 3 — LEŚNA: walka"})


def nrm2(v):
    v = np.asarray(v, float); v[1] = 0
    return v / max(1e-9, float(np.linalg.norm(v)))


# =====================================================================================================================
# PLAC ZADAŃ — stanowiska wzdłuż bieżni 100 m (x ≈ 52, z od +24 do −46). Każde: mata gumowa z obrzeżem z bali,
# tablica na dwóch słupach (napis w grze z listy akcji), sprzęt. Właściciel 23:25/23:29: „skoki, treningi na tarczy…
# kilkanaście zadań, żeby tam było co robić”.
# =====================================================================================================================
PLAC_X = 52.0


TABLICA_Y = 2.85                                               # środek deski tablicy stanowiska (m nad gruntem)
ZLOTO = (.93, .78, .42)                                        # litery tablic premium (złote na orzechu)
KREM = (.95, .91, .80)


def wiersze(t, mx=12):
    """Ten sam podział co BraxObozNowe.Wiersze i podgląd: ≤ mx znaków — jeden wiersz, inaczej dwa wiersze o możliwie
    równej długości, a gdy nadal > 16 znaków — trzy."""
    if len(t) <= mx:
        return [t]
    w = t.split(" "); L = lambda a, b: " ".join(w[a:b])
    b2, d2 = None, 1e9
    for i in range(1, len(w)):
        d = max(len(L(0, i)), len(L(i, len(w))))
        if d < d2:
            d2, b2 = d, [L(0, i), L(i, len(w))]
    if b2 and d2 <= 16:
        return b2
    b3, d3 = b2 or [t], 1e9
    for i in range(1, len(w)):
        for j in range(i + 1, len(w)):
            d = max(len(L(0, i)), len(L(i, j)), len(L(j, len(w))))
            if d < d3:
                d3, b3 = d, [L(0, i), L(i, j), L(j, len(w))]
    return b3


def szyld_premium(s, g, c, d, szer, wys, y_dol, tekst, naglowek="BRAXHORN", kamien=True, lampy=False, daszek=True,
                  id_=None, wys_tekstu=None):
    """Tablica premium obozu (1.12 wieczór, właściciel: „szyld … zrobić bardziej premium”, „tablica chujowa”):
    stalowe słupy na kamiennych cokołach (albo na stalowych stopach w hali), płyta z ciemnego orzecha w stalowej ramie,
    pas bordo z nagłówkiem, złote litery, daszek z blachy, opcjonalnie dwie latarnie nad płytą.
    c = punkt na gruncie pod środkiem tablicy, d = kierunek do widza (poziomy), y_dol = spód płyty nad gruntem.
    Zwraca (środek przedniej ściany płyty, wektor wzdłuż płyty r, yaw napisu Unity) — do napisów i elementów płyty."""
    c = np.asarray(c, float); d = np.asarray(d, float); d = d / np.linalg.norm(d)
    f = -d; r = np.cross(UP, f); r = r / np.linalg.norm(r)
    yaw_b = math.degrees(math.atan2(r[2], r[0]))                     # osie(yaw): ex = r
    yaw_t = math.degrees(math.atan2(-d[0], -d[2])) % 360              # Unity: obrót·(0,0,−1) = d
    gora = y_dol + wys; sl = szer / 2 + .09
    for e in (-1, 1):
        q = c + r * e * sl
        if kamien:
            bx_dol(s, g, "kamien", q, (.46, .9, .46), yaw_b)
            bx_dol(s, g, "kamien_plyta", q + UP * .9, (.54, .07, .54), yaw_b)
            y0 = .97
        else:
            bx_dol(s, g, "stal_czarna", q, (.42, .025, .32), yaw_b)              # stopa na posadzce
            y0 = .025
        bx_dol(s, g, "stal_czarna", q + UP * y0, (.13, gora + .32 - y0, .13), yaw_b)
        bx_dol(s, g, "stal_czarna", q + UP * (gora + .32), (.17, .03, .17), yaw_b)   # czapka słupa
    srodek = c + UP * (y_dol + wys / 2)
    bx(s, g, "drewno_orzech", srodek, (szer, wys, .08), yaw_b)                       # płyta (przód: d·.04)
    for y in (y_dol - .035, gora + .035):                                             # rama: listwy góra i dół
        bx(s, g, "stal_czarna", c + UP * y, (szer + .05, .07, .11), yaw_b)
    for e in (-1, 1):
        bx(s, g, "stal_czarna", c + r * e * (szer / 2 + .0225) + UP * (y_dol + wys / 2), (.045, wys, .11), yaw_b)
    przod = srodek + d * .04
    h_pas = min(.34, wys * .3) if naglowek else 0
    if naglowek:                                                                       # pas bordo z nagłówkiem
        p_pas = c + UP * (gora - .05 - h_pas / 2) + d * .046
        bx(s, g, "blacha_bordo", p_pas, (szer - .16, h_pas, .012), yaw_b)
        napis((id_ or g) + "/naglowek", p_pas + d * .006, naglowek, yaw_t, szer * .6, h_pas * .62, KREM)
    if tekst:
        v_dol = y_dol + .08; v_gora = gora - .05 - h_pas - .06
        napis(id_ or g, c + UP * ((v_dol + v_gora) / 2) + d * .04, tekst, yaw_t, szer - .3,
              wys_tekstu or (v_gora - v_dol) * .9, ZLOTO)
    if daszek:                                                                         # wsporniki na czapkach słupów
        for e in (-1, 1):
            bx(s, g, "stal_czarna", c + r * e * sl + UP * (gora + .375) + d * .12, (.05, .05, .44), yaw_b)
        bx(s, g, "blacha_dach", c + UP * (gora + .415) + d * .14, (szer + .5, .035, .56), yaw_b)
    if lampy:                                                                          # latarnie na wysięgnikach z ramy
        for e in (-.3, .3):
            a = c + r * e * szer + UP * (gora + .07) + d * .05
            b = a + d * .5 + UP * .25
            walec(s, g, "stal_czarna", a, b, .018, 8)
            bx(s, g, "stal_czarna", b + UP * -.035, (.26, .07, .16), yaw_b)
            bx(s, g, "lampa_klosz", b + UP * -.076, (.22, .012, .12), yaw_b)
    return przod, r, yaw_t


def stanowisko(s, g, z, nazwa, opis, szer=10.0, gl=8.0, mata="guma", x=PLAC_X):
    c = np.array([x, 0, z])
    bx_dol(s, g + "/podloze", "kamien_plyta", c - UP * .02, (szer, .06, gl))
    bx_dol(s, g + "/podloze", mata, c + UP * .04, (szer - .5, .03, gl - .5))
    for e in (-1, 1):
        # North and south entrances open directly into the west walking lane.
        spans = [(-szer / 2 + .12, szer / 2 - .12)]
        if g == "zadania/tarcze":
            spans = [(-szer / 2 + .12, -5.3), (-2.1, szer / 2 - .12)]
        for left, right in spans:
            edge = e * (gl / 2 - .12)
            bal(s, g + "/obrzeze", c + np.array([left, .1, edge]), c + np.array([right, .1, edge]), .1, 10)
        bal(s, g + "/obrzeze", c + np.array([e * (szer / 2 - .12), .1, -gl / 2 + .12]), c + np.array([e * (szer / 2 - .12), .1, gl / 2 - .12]), .094, 10)
    # Tablica od strony obozu (zachód) — premium (1.12 wieczór): stalowe słupy na kamiennych cokołach, płyta z orzecha,
    # pas bordo „ZADANIE n”, złote litery, daszek. Spód płyty 2,4 m (nad głową Braxa 1,85 m). Napis w grze = akcja
    # „tylko” na przedniej ścianie płyty; stanowisko treningu = osobna akcja „stanowisko” na środku maty.
    nr = [k for k, *_ in ZADANIA].index(g.split("/")[-1]) + 1 if g.split("/")[-1] in [k for k, *_ in ZADANIA] else 0
    szyld_premium(s, g + "/tablica", c + np.array([-szer / 2 - .75, 0, 0]), np.array([-1., 0, 0]), 2.3, 1.05, 2.4,
                  "|".join(wiersze(nazwa, 12)), "ZADANIE %d" % nr if nr else "BRAXHORN", id_=g + "/tablica")
    PUNKTY["akcje"].append({"id": g, "pos": c.tolist(), "napis": nazwa, "opis": opis, "stanowisko": True})
    return c


def skrzynie_do_skokow(s, g, c):
    for i, (h, dz) in enumerate(((.45, -2.2), (.60, 0), (.75, 2.2))):
        p = c + np.array([1.0, .07, dz])
        bx_dol(s, g, "sklejka", p, (.75, h, .6))
        for e in (-1, 1):                                       # okucia i wycięcia na dłonie (deski z boku)
            bx(s, g, "blat", p + np.array([e * .376, h * .7, 0]), (.012, .08, .3))
        bx_dol(s, g, "guma", p + UP * h, (.7, .012, .55))
    bx_dol(s, g, "belka", c + np.array([-2.5, .07, 0]), (.4, .4, 2.2))               # ławka startowa
    for (dx, dz), r, m in (((-.8, 2.7), .17, "skora_brazowa"), ((-.3, 2.8), .15, "skora_czarna"), ((.2, 2.7), .13, "skora_czerwona")):
        pilka_lekarska(s, g, c + np.array([dx, .07 + r * .97, dz]), r, m, "skora_czarna" if m != "skora_czarna" else "skora_czerwona")
    rekwizyty(s, g, c)


def drabinka_i_plotki(s, g, c):
    for e in (-.25, .25):
        walec(s, g, "skora_czerwona", c + np.array([-4.2, .09, e]), c + np.array([4.2, .09, e]), .012, 6)
    for x in np.arange(-4.0, 4.1, .45):
        bx_dol(s, g, "skora_czerwona", c + np.array([x, .075, 0]), (.04, .012, .5))
    for i, x in enumerate(np.linspace(-3.6, 3.6, 5)):
        h = .3 + .05 * (i % 3)
        for e in (-.45, .45):
            bx_dol(s, g, "stal_czarna", c + np.array([x, .075, 2.4 + e]), (.25, .02, .05))
            walec(s, g, "stal_czarna", c + np.array([x, .095, 2.4 + e]), c + np.array([x, .075 + h, 2.4 + e]), .014, 6)
        walec(s, g, "skora_czerwona", c + np.array([x, .075 + h, 1.95]), c + np.array([x, .075 + h, 2.85]), .02, 8)
    rekwizyty(s, g, c)


def skakanki(s, g, c):
    # stojak ścienny z kołkami na skakanki (skakanki z biblioteki), ławka, zegar interwałowy
    p = c + np.array([2.6, .07, 0])
    for e in (-1.4, 1.4):
        bal(s, g, p + np.array([0, 0, e]), p + np.array([0, 2.2, e]), .08, 10)
    bx(s, g, "deski_skrzynia", p + UP * 1.6, (.06, .5, 3.0))
    for e in np.linspace(-1.2, 1.2, 6):
        walec(s, g, "belka", p + np.array([-.03, 1.7, e]), p + np.array([-.18, 1.72, e]), .018, 6)
        model("skakanka.glb", "braxhorn-sklep-sprzet-01", p + np.array([-.15, 1.0, e]), 90, 1, "skakanka na kołku")
    bx(s, g, "stal_czarna", p + UP * 2.05 + np.array([-.05, 0, 0]), (.06, .3, .7))
    bx_dol(s, g, "belka", c + np.array([-3.0, .07, 0]), (.4, .4, 2.6))
    rekwizyty(s, g, c, "recznik_bordo")


# ---------------------------------------------------------------------------------------------------------------------
# Sprzęt premium (właściciel 1.12, 00:28: „są niby jak gruszki, ale nie wygląda jak gruszki, słabo wygląda … musi być
# premium”): skórzane bryły obrotowe z panelami i szwami, metalowe ucha i obrotniki, gumy i liny jak w prawdziwej sali.
# ---------------------------------------------------------------------------------------------------------------------
def _elipsa(rx, ry, n=12):
    return [(rx * math.cos(t), ry * math.sin(t)) for t in np.linspace(-math.pi / 2, math.pi / 2, n + 1)]


KULA_PODWOJNA = _elipsa(.115, .13)                         # gruszka refleksowa (double-end): 23 × 26 cm
KROPLA = [(0, -.30), (.045, -.296), (.078, -.282), (.097, -.258), (.106, -.226), (.104, -.19), (.094, -.15), (.078, -.11),
          (.058, -.07), (.040, -.035), (.028, -.012), (.020, 0), (0, .004)]   # gruszka szybkościowa: 30 cm, szyjka u góry
KROPLA_UNIK = [(r * .78, h * .82) for r, h in KROPLA]      # gruszka do uników (slip bag), mniejsza
KOTWICA = [(0, 0), (.17, 0), (.176, .008), (.176, .036), (.165, .046), (0, .046)]    # żeliwny talerz pod gumą
DESKA_ODBICIOWA = [(0, 0), (.40, 0), (.42, .012), (.42, .048), (.40, .06), (0, .06)]
MANIERKA = [(0, 0), (.055, 0), (.066, .01), (.068, .05), (.068, .15), (.058, .18), (.03, .2), (.017, .205), (.017, .225), (0, .225)]
KAPSEL = [(0, .222), (.021, .222), (.022, .246), (0, .246)]
WIADRO = [(0, 0), (.13, 0), (.165, .30), (.158, .30), (.125, .014), (0, .014)]
BECZKA = [(0, 0), (.282, 0), (.29, .012), (.29, .868), (.282, .88), (.06, .88), (.06, .875), (0, .875)]


def _opona(a=.1, b=.15, n=12):
    """Przekrój opony: zaokrąglony prostokąt (superelipsa), a = połowa wysokości boku, b = połowa szerokości bieżnika."""
    out = []
    for k in range(n):
        t = 2 * math.pi * k / n; c, si = math.cos(t), math.sin(t)
        out.append((math.copysign(abs(c) ** .5, c) * a, math.copysign(abs(si) ** .5, si) * b))
    return out


def skorzana(s, g, m, m_szew, c, profil, szwow=4, seg=20, os_=UP, faza=0.0):
    obrotowa(s, g, m, c, profil, seg, os_)
    szwy(s, g, m_szew, c, profil, szwow, .0035, os_, faza)


def ucho(s, g, c, os_=np.array([1., 0, 0]), R=.016):
    torus(s, g, "stal_ocynk", c, R, .0035, 10, 5, os_)


def gruszka_podwojna(s, g, x, z, y_belki, y, m, m_szew, y_podlogi=.07, ident=None):
    c = np.array([x, y, z])
    moving = g if ident is None else "sprzet_" + ident
    ucho(s, g, np.array([x, y_belki - .02, z]), R=.022)                            # śruba z uchem w belce
    linka(s, moving + "_gora" if ident else g, "guma", [x, y_belki - .04, z], [x, y + .15, z], .006, 0, 1, 6)    # guma do sufitu
    ucho(s, moving, c + UP * .145, np.array([0, 0, 1.]))
    skorzana(s, moving, m, m_szew, c, KULA_PODWOJNA, 4)
    bx(s, moving, m_szew, c + UP * .128, (.03, .012, .03))                                # skórzane zakładki szwów na biegunach
    bx(s, moving, m_szew, c - UP * .128, (.03, .012, .03))
    ucho(s, moving, c - UP * .145, np.array([0, 0, 1.]))
    obrotowa(s, g, "stal_zeliwo", [x, y_podlogi, z], KOTWICA, 18)                  # kotwica w podłodze
    ucho(s, g, np.array([x, y_podlogi + .066, z]), R=.02)
    linka(s, moving + "_dol" if ident else g, "guma", [x, y - .16, z], [x, y_podlogi + .085, z], .006, 0, 1, 6)
    if ident:
        punkt_ruchomy_gruszki(ident, c, 0.)
        punkt_ruchomy_gruszki(ident + "_gora", [x, y_belki - .04, z], y_belki - .04 - y - .15)
        punkt_ruchomy_gruszki(ident + "_dol", [x, y_podlogi + .085, z], y - .16 - y_podlogi - .085)


def punkt_ruchomy_gruszki(ident, position, length):
    PUNKTY["ruchome"].append({"id": ident, "grupa": "sprzet_" + ident,
                              "pos": [float(v) for v in position], "dlugosc": length,
                              "przod": [0., 0., 1.], "gora": [0., 1., 0.]})  # guma do podłogi


def gruszka_szybka(s, g, c_deski, m="skora_brazowa", m_szew="skora_czarna", ident=None):
    """Deska odbiciowa (okrągła, drewno) na stalowych ramionach, obrotnik i gruszka szybkościowa ze skóry."""
    c = np.asarray(c_deski, float)
    obrotowa(s, g, "blat", c, DESKA_ODBICIOWA, 28)
    walec(s, g, "stal_ocynk", c, c - UP * .045, .012, 10)                         # obrotnik
    ucho(s, g, c - UP * .055, np.array([1., 0, 0]), R=.013)
    skorzana(s, "sprzet_" + ident if ident else g, m, m_szew, c - UP * .065, KROPLA, 4)
    if ident:
        punkt_ruchomy_gruszki(ident, c - UP * .065, .18)


def gruszka_unikow(s, g, x, z, y_belki, y_gora, m, m_szew):
    linka(s, g, "lina", [x, y_belki, z], [x, y_gora + .012, z], .007, 0, 1, 6)
    walec(s, g, m_szew, [x, y_gora + .012, z], [x, y_gora - .004, z], .019, 10)   # skórzany kołnierz z węzłem
    skorzana(s, g, m, m_szew, [x, y_gora, z], KROPLA_UNIK, 4)


def pilka_lekarska(s, g, c, r, m, m_szew):
    skorzana(s, g, m, m_szew, c, _elipsa(r, r * .97, 10), 6, 18)


def stos_opon(s, g, c, ile=3, R=.42):
    for k in range(ile):
        torus(s, g, "opona", np.asarray(c, float) + UP * (.15 + .3 * k) + np.array([.03 * (k % 2), 0, -.02 * k]), R, .1, 16, 12,
              UP, _opona(.1, .15))


def opona_traktor(s, g, c):
    torus(s, g, "opona", np.asarray(c, float) + UP * .22, .62, .14, 20, 12, UP, _opona(.14, .22))


def beczka(s, g, c, m="stal_oliwka", lezy=False):
    c = np.asarray(c, float)
    if lezy:
        os_ = np.array([1., 0, 0]); c0 = c + UP * .29 - os_ * .44
        obrotowa(s, g, m, c0, BECZKA, 18, os_)
        for h in (.29, .59):
            torus(s, g, m, c0 + os_ * h, .292, .009, 18, 4, os_)
    else:
        obrotowa(s, g, m, c, BECZKA, 18)
        for h in (.29, .59):
            torus(s, g, m, c + UP * h, .292, .009, 18, 4)


def skrzynia(s, g, c, size=(1.0, .55, .6), yaw=0.0):
    """Skrzynia wojskowa z desek: korpus, listwy na krawędziach, linowe uchwyty po bokach."""
    c = np.asarray(c, float); sx, sy, sz = size; ex, ez = osie(yaw)
    bx_dol(s, g, "deski_skrzynia", c, size, yaw)
    for e in (-1, 1):
        bx(s, g, "belka", c + ex * e * (sx / 2 + .006) + UP * sy / 2, (.03, sy - .02, sz - .02), yaw)
        bx(s, g, "belka", c + ez * e * (sz / 2 + .006) + UP * (sy - .05), (sx - .02, .05, .03), yaw)
        bx(s, g, "belka", c + ez * e * (sz / 2 + .006) + UP * .05, (sx - .02, .05, .03), yaw)
        torus(s, g, "lina", c + ex * e * (sx / 2 + .03) + UP * sy * .62, .06, .008, 10, 4, ez)


def mur_workow(s, g, c, dl=4, yaw=0.0, rzedy=2):
    ex, ez = osie(yaw); c = np.asarray(c, float)
    for r in range(rzedy):
        for k in range(dl - (r % 2)):
            p = c + ex * ((k - (dl - 1) / 2 + .5 * (r % 2)) * .56) + UP * (.155 * r)
            poduszka(s, g, "brezent", p, (.54, .16, .32), yaw, .05)


def lawka_skorzana(s, g, c, yaw=0.0, dl=1.4):
    """Ławka: stalowe nogi, deska, poduszka obita skórą (właściciel: „ławki obijamy skórą”)."""
    ex, ez = osie(yaw); c = np.asarray(c, float)
    for e in (-1, 1):
        for f in (-1, 1):
            walec(s, g, "stal_czarna", c + ex * e * (dl / 2 - .1) + ez * f * .13, c + ex * e * (dl / 2 - .1) + ez * f * .13 + UP * .4, .016, 8)
        walec(s, g, "stal_czarna", c + ex * e * (dl / 2 - .1) + ez * -.13 + UP * .12, c + ex * e * (dl / 2 - .1) + ez * .13 + UP * .12, .012, 6)
    bx(s, g, "deski_podest", c + UP * .42, (dl, .04, .36), yaw)
    poduszka(s, g, "skora_czarna", c + UP * .44, (dl - .02, .07, .34), yaw, .025)


def rekwizyty(s, g, c, recznik="recznik"):
    """Przy każdym stanowisku: ławka w skórze, manierka, ręcznik przewieszony przez ławkę, wiadro z wodą."""
    b = np.asarray(c, float) + np.array([3.55, .07, -3.05])
    lawka_skorzana(s, g + "/rekwizyty", b)
    for dx, dz in ((-.38, .06), (-.18, -.05)):
        obrotowa(s, g + "/rekwizyty", "stal_oliwka", b + np.array([dx, .51, dz]), MANIERKA, 12)
        obrotowa(s, g + "/rekwizyty", "stal_czarna", b + np.array([dx, .51, dz]), KAPSEL, 10)
    poduszka(s, g + "/rekwizyty", recznik, b + np.array([.5, .51, 0]), (.34, .012, .4), 0, .004)
    bx(s, g + "/rekwizyty", recznik, b + np.array([.672, .39, 0]), (.012, .24, .4))
    obrotowa(s, g + "/rekwizyty", "stal_ocynk", b + np.array([1.0, 0, 0]), WIADRO, 16)
    linka(s, g + "/rekwizyty", "stal_ocynk", b + np.array([.84, .3, 0]), b + np.array([1.16, .3, 0]), .004, -.12, 6, 4)


def wahadlo_unikow(s, g, c):
    for e in (-3.0, 3.0):
        bx_dol(s, g, "kamien", c + np.array([0, .07, e]), (.5, .25, .5))
        bal(s, g, c + np.array([0, .3, e]), c + np.array([0, 3.1, e]), .14, 12)
    bal(s, g, c + np.array([0, 3.0, -3.3]), c + np.array([0, 3.0, 3.3]), .13, 12)
    # trzy skórzane gruszki do uników na linach, każda na innej wysokości (głowa niżej / wyżej)
    for i, (z, y, m, ms) in enumerate(((-1.6, 1.78, "skora_czerwona", "skora_biala"), (0, 1.66, "skora_czarna", "skora_czerwona"),
                        (1.6, 1.72, "skora_biala", "skora_czarna"))):
        ident = f"wahadlo_{i}"
        grupa = "sprzet_" + ident
        gruszka_unikow(s, grupa, c[0], c[2] + z, 2.87, y, m, ms)
        PUNKTY["ruchome"].append({"id": ident, "grupa": grupa, "pos": [float(c[0]), 2.87, float(c[2] + z)],
                                  "przod": [0., 0., 1.], "gora": [0., 1., 0.],
                                  "dlugosc": 2.87 - y + .15})
    # lina do uników pod ciosem: przeciągnięta między słupami na wysokości barków, z taśmami co 60 cm
    linka(s, g, "lina", c + np.array([0, 1.45, -2.86]), c + np.array([0, 1.45, 2.86]), .011, .06, 10, 6)
    for z in np.arange(-2.4, 2.41, .6):
        u = 1 - (z / 2.86) ** 2
        walec(s, g, "skora_czerwona", c + np.array([0, 1.45 - .06 * u, z - .03]), c + np.array([0, 1.45 - .06 * u, z + .03]), .015, 8)
    rekwizyty(s, g, c)


def gruszki(s, g, c):
    # rama z bali: dwie gruszki refleksowe na gumach (sufit–podłoga) i deska z gruszką szybkościową
    for x in (-2.0, 2.0):
        bal(s, g, c + np.array([x, .07, -2.6]), c + np.array([x, 2.8, -2.6]), .1, 10)
    bal(s, g, c + np.array([-2.2, 2.7, -2.6]), c + np.array([2.2, 2.7, -2.6]), .09, 10)
    for i, (x, m, ms) in enumerate(((-1.0, "skora_czerwona", "skora_biala"), (1.0, "skora_czarna", "skora_czerwona"))):
        gruszka_podwojna(s, g, c[0] + x, c[2] - 2.6, 2.61, 1.55, m, ms, ident=f"refleks_{i}")
    p = c + np.array([0, 0, 2.3])
    for x in (-.9, .9):
        bal(s, g, p + np.array([x, .07, 0]), p + np.array([x, 2.62, 0]), .09, 10)      # słup ponad belką (bez wspólnej płaszczyzny)
    bal(s, g, p + np.array([-1.05, 2.02, 0]), p + np.array([1.05, 2.02, 0]), .085, 10)
    for x in (-.22, .22):                                                     # stalowe ramiona deski
        walec(s, g, "stal_czarna", p + np.array([x, 2.02, 0]), p + np.array([x, 2.02, -.62]), .02, 8)
        walec(s, g, "stal_czarna", p + np.array([x, 2.02, -.55]), p + np.array([x, 1.99, -.55]), .02, 8)
    gruszka_szybka(s, g, p + np.array([0, 1.93, -.55]), ident="szybkosciowa")
    model("gruszka_refleks_na_stojaku.glb", "braxhorn-sklep-boks-02", c + np.array([2.8, .07, 0]), 0, 1, "gruszka refleksowa")
    rekwizyty(s, g, c, "recznik_bordo")


# ---------------------------------------------------------------------------------------------------------------------
# SPRZĘT DO TARCZ (1.12 wieczór, właściciel: „tam gdzie tarcze muszą być tarcze … z prawdziwego materiału, ze skóry,
# jakieś gąbki … żeby mieli czym ćwiczyć, żeby to było funkcjonalne, można było to złapać”). Paczek sklepu z łapami
# w buildzie obozu nie ma, więc sprzęt jest z kodu: łapy bokserskie (skóra czarno-złota na piance), tarcze tajskie
# (czerwona skóra, czarny tył z uchwytami), tarcza do kopnięć, rękawice. Każdy element budowany w układzie własnym:
# początek = chwyt (dłoń), +z = strona do uderzeń, +y = palce / góra; potem obracany na hak stojaka.
# Łapy są RUCHOME (grupy „sprzet_…”): w grze Nyxa bierze je ze stojaka i trzyma Braxowi (BraxObozTarcze).
# ---------------------------------------------------------------------------------------------------------------------
Zz = np.array([0, 0, 1.])


def wstaw(s, zrodlo, R, T):
    """Kopiuje siatki z pomocniczej Siatki do s, obracając (R 3×3) i przesuwając (T): pozycje, normalne, styczne."""
    R = np.asarray(R, float); T = np.asarray(T, float)
    for (g, m), c in zrodlo.dane().items():
        d = s._c(g, m); b = len(d["v"])
        d["v"] += [tuple(R @ np.array(v) + T) for v in c["v"]]
        d["n"] += [tuple(R @ np.array(n)) for n in c["n"]]
        d["t"] += [tuple(R @ np.array(t[:3])) + (t[3],) for t in c["t"]]
        d["uv"] += list(c["uv"]); d["uv1"] += list(c["uv1"])
        d["i"] += [b + i for i in c["i"]]


def baza_obrotu(przod, gora):
    """R: kolumny = osie lokalne (x, y, z) w świecie; z = przod, y = gora (ortogonalizowana)."""
    z = nrm(przod); y = nrm(np.asarray(gora, float) - z * np.dot(gora, z)); x = np.cross(y, z)
    return np.column_stack([x, y, z])


def lapa(g, strona=1):
    """Łapa bokserska: owalna poduszka na piance (czarna skóra), złote koło celu, kieszeń na dłoń i mankiet."""
    t = Siatka()
    prof = [(0, -.035), (.10, -.035), (.12, -.015), (.126, .01), (.12, .036), (.1, .056), (.06, .066), (0, .069)]
    obrotowa(t, g, "skora_czarna", np.zeros(3), prof, 22, os_=Zz)
    for (gg, m), c in t.dane().items():                                         # owal: 0,85 szerokości
        c["v"][:] = [(v[0] * .85, v[1] * 1.05, v[2]) for v in c["v"]]
    walec(t, g, "skora_zlota", np.array([0, .01, .0655]), np.array([0, .01, .0715]), .052, 20)        # cel
    walec(t, g, "skora_czarna", np.array([0, .01, .0715]), np.array([0, .01, .0725]), .02, 14)        # środek celu
    bx(t, g, "skora_czarna", np.array([0, -.005, -.06]), (.15, .14, .05))                             # kieszeń na dłoń
    bx(t, g, "skora_zlota", np.array([0, .06, -.087]), (.15, .025, .006))                             # lamówka kieszeni
    walec(t, g, "skora_czarna", np.array([0, -.08, -.05]), np.array([0, -.16, -.05]), .045, 14)       # mankiet
    walec(t, g, "skora_zlota", np.array([0, -.155, -.05]), np.array([0, -.165, -.05]), .047, 14, kapsle=False)
    return t


RX90 = np.column_stack([[1., 0, 0], [0, 0, 1.], [0, -1., 0]])          # obrót o +90° wokół x: grubość poduszki (+y) → +z


def _obrys_zaokraglony(w, l, r, n_luk=8):
    """Obrys prostokąta w × l z zaokrąglonymi narożnikami (promień r), w kółko przeciwnie do zegara, środek (0, 0)."""
    pkt = []
    for cx, cy, a0 in ((w / 2 - r, l / 2 - r, 0), (-w / 2 + r, l / 2 - r, 90), (-w / 2 + r, -l / 2 + r, 180), (w / 2 - r, -l / 2 + r, 270)):
        for k in range(n_luk + 1):
            a = math.radians(a0 + 90 * k / n_luk)
            pkt.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pkt


def poduszka_tajska(t, g, m_przod, m_tyl, c, w=.21, l=.40, h_tyl=.03, h=.11, r=.06, pierscienie=9):
    """Poduszka tarczy tajskiej: płaski tył (czarna skóra) i wypukły przód z grubej pianki obszyty skórą — przekrój
    jak u prawdziwej tarczy (płasko na środku, mocno zaokrąglone brzegi). c = środek tyłu, grubość wzdłuż +z.
    Normalne gładkie z siatki parametrycznej, UV w metrach (rzut na płaszczyznę tarczy)."""
    c = np.asarray(c, float); ob = _obrys_zaokraglony(w, l, r); n = len(ob)
    Z = np.array([0, 0, 1.])
    def wys(lam):                                     # profil przodu: brzeg na h_tyl, środek na h
        return h_tyl + (h - h_tyl) * (1 - min(1.0, lam) ** 4) ** .4
    # przód: pierścienie od brzegu (lam = 1) do środka (lam = 0)
    lams = [1 - (k / pierscienie) ** 1.6 for k in range(pierscienie + 1)]
    P = [[c + np.array([x * lam, y * lam, wys(lam)]) for (x, y) in ob] for lam in lams]
    N = []
    for i, lam in enumerate(lams):
        rz = []
        for j in range(n):
            a = P[i][(j + 1) % n] - P[i][j - 1]                                  # wzdłuż pierścienia
            b = (P[min(i + 1, pierscienie)][j] - P[max(i - 1, 0)][j]) if lam > 0 else np.array([-ob[j][0], -ob[j][1], 0.])
            v = np.cross(a, b); v = v if v[2] >= 0 else -v
            rz.append(nrm(v) if np.linalg.norm(v) > 1e-9 else Z)            # środek (pierścień w punkt): normalna przodu
        N.append(rz)
    pts, ns, ts, uv, idx = [], [], [], [], []
    for i in range(pierscienie + 1):
        for j in range(n):
            pts.append(P[i][j]); ns.append(N[i][j]); ts.append((1., 0, 0)); uv.append((P[i][j][0] - c[0], P[i][j][1] - c[1]))
    for i in range(pierscienie):
        for j in range(n):
            a, b = i * n + j, i * n + (j + 1) % n
            a2, b2 = (i + 1) * n + j, (i + 1) * n + (j + 1) % n
            idx += [a, b, b2, a, b2, a2]
    t.tri_list(g, m_przod, pts, ns, ts, uv, None, idx)
    # bok tyłu (pas czarnej skóry od 0 do h_tyl) i płaski tył
    pts, ns, ts, uv, idx = [], [], [], [], []
    obwod = 0.
    for j in range(n + 1):
        x, y = ob[j % n]; nx, ny = x - math.copysign(min(abs(x), w / 2 - r), x), y - math.copysign(min(abs(y), l / 2 - r), y)
        nn = nrm(np.array([nx, ny, 0.]) + np.array([x, y, 0.]) * 1e-3)
        if j: obwod += math.dist(ob[j % n], ob[j - 1])
        pts += [c + np.array([x, y, 0.]), c + np.array([x, y, h_tyl])]; ns += [nn, nn]; ts += [(0, 0, 1.)] * 2; uv += [(obwod, 0), (obwod, h_tyl)]
    for j in range(n):
        idx += [2 * j, 2 * j + 2, 2 * j + 3, 2 * j, 2 * j + 3, 2 * j + 1]
    t.tri_list(g, m_tyl, pts, ns, ts, uv, None, idx)
    pts = [c] + [c + np.array([x, y, 0.]) for (x, y) in ob]
    idx = []
    for j in range(n):
        idx += [0, 1 + (j + 1) % n, 1 + j]
    t.tri_list(g, m_tyl, pts, -Z, (1., 0, 0), [(p[0] - c[0], p[1] - c[1]) for p in pts], None, idx)


def tarcza_tajska(g, kol="skora_czerwona"):
    """Tarcza tajska 40 × 21 × 11 cm: wypukła poduszka z grubej pianki obszyta skórą (kolor), czarny płaski tył,
    dwa paski na przedramię i uchwyt przy górnym końcu (jak w prawdziwych tarczach: przedramię pod paskami, dłoń
    zaciśnięta na uchwycie). Początek = środek uchwytu (punkt chwytu dłoni), +y = od łokcia do dłoni (wzdłuż
    przedramienia), +z = strona do uderzeń. Tył poduszki 3,5 cm przed uchwytem, przód 14,5 cm; środek poduszki
    11 cm pod uchwytem (y = −0,11)."""
    t = Siatka()
    poduszka_tajska(t, g, kol, "skora_czarna", np.array([0, -.11, .035]))
    for y in (-.23, -.08):                                                       # paski na przedramię (rzep)
        bx(t, g, "skora_czarna", np.array([0, y, .028]), (.18, .045, .012))
    walec(t, g, "stal_czarna", np.array([-.06, 0, 0]), np.array([.06, 0, 0]), .012, 10)             # uchwyt
    for e in (-.06, .06):
        walec(t, g, "stal_czarna", np.array([e, 0, 0]), np.array([e, 0, .034]), .008, 8)
    return t


def tarcza_kopniecia(g):
    """Tarcza do kopnięć 60 × 36 × 14 cm: czarna skóra, bordowy panel z przodu, dwa uchwyty z tyłu."""
    t = Siatka()
    tt = Siatka(); poduszka(tt, g, "skora_czarna", np.zeros(3), (.36, .14, .60), 0, .035)
    wstaw(t, tt, RX90, np.zeros(3))
    bx(t, g, "skora_bordo", np.array([0, 0, .1425]), (.26, .44, .006))
    for y in (-.12, .12):
        walec(t, g, "skora_czarna", np.array([-.1, y, -.03]), np.array([.1, y, -.03]), .016, 8)
        for e in (-.1, .1):
            walec(t, g, "skora_czarna", np.array([e, y, -.03]), np.array([e, y, -.001]), .014, 8)
    return t


def rekawica(g, kol="skora_czerwona"):
    """Rękawica bokserska: pięść (spłaszczona elipsoida), kciuk, mankiet; początek = mankiet, +y = palce."""
    t = Siatka()
    obrotowa(t, g, kol, np.array([0, .02, 0]), _elipsa(.062, .095, 10), 16)
    for (gg, m), c in t.dane().items():
        c["v"][:] = [(v[0] * .9, v[1] + .04, v[2] * 1.08) for v in c["v"]]
    obrotowa(t, g, kol, np.array([.055, .07, .02]), _elipsa(.022, .04, 6), 10)
    walec(t, g, kol, np.array([0, -.06, 0]), np.array([0, .03, 0]), .05, 14)
    walec(t, g, "skora_biala", np.array([0, -.062, 0]), np.array([0, -.045, 0]), .056, 14, kapsle=False)
    return t


def tarcze(s, g, c):
    """Stanowisko TARCZE I ŁAPY: podest z matą trenera, stalowy stojak na sprzęt z hakami (łapy, tarcze tajskie,
    tarcza do kopnięć, rękawice). Łapy wiszą najniżej — Nyxa zdejmuje je na trening z Braxem."""
    # Five independently usable 6 x 6 m surfaces with walking lanes.
    for index, (dx, dz) in enumerate(((0, 0), (-7.4, -3.7), (-7.4, 3.7), (7.4, -3.7), (7.4, 3.7))):
        centre = c + np.array([dx, 0, dz])
        bx_dol(s, g, "deski_podest", centre + UP * .07, (6.2, .12, 6.2))
        bx_dol(s, g, "mata_bordo", centre + UP * .19, (6, .03, 6))
        PUNKTY["akcje"].append({"id": "zadania/tarcze/para_" + str(index + 1),
                                "pos": (centre + UP * .22).tolist(), "punkt": True})
    p = c + np.array([11.4, .07, 0])
    W = np.array([-1., 0, 0])
    for e in (-1.25, 1.25):
        bx_dol(s, g, "stal_czarna", p + np.array([0, 0, e]), (.5, .03, .08))                 # stopa
        bx_dol(s, g, "stal_czarna", p + np.array([0, .03, e]), (.06, 1.92, .06))            # słup
    for y in (.95, 1.55):
        bx(s, g, "stal_czarna", p + np.array([0, y, 0]), (.05, .05, 2.62))                  # belka z hakami
    bx(s, g, "deski_podest", p + np.array([-.05, .45, 0]), (.4, .04, 2.5))                  # półka na rękawice
    haki = {}
    for y in (.95, 1.55):
        for z in (-.9, -.3, .3, .9):
            h = p + np.array([-.025, y, z])
            walec(s, g, "stal_ocynk", h, h + np.array([-.12, .03, 0]), .008, 6)               # hak
            haki[(y, z)] = h + np.array([-.12, .0, 0])
    # łapy (ruchome) na dolnej belce, strona do uderzeń na zachód (do maty), palce do góry
    for i, (z, id_) in enumerate(((-.3, "lapa_l"), (.3, "lapa_p"))):
        uchwyt = haki[(.95, z)] + np.array([-.04, -.14, 0])
        R = baza_obrotu(W, UP)
        wstaw(s, lapa("sprzet_" + id_ + "/lapa"), R, uchwyt)
        PUNKTY["ruchome"].append({"id": id_, "grupa": "sprzet_" + id_, "pos": [round(float(v), 4) for v in uchwyt],
                                  "przod": [float(v) for v in W], "gora": [0., 1., 0.]})
    # tarcze tajskie (ruchome, 1.12 noc — właściciel 21:36: jedna osoba trzyma tarcze, druga bije dwa ciosy rękami
    # albo nogami, w górną albo dolną tarczę) wiszą uchwytem na skrajnych hakach; punkt = uchwyt, +z = strona do uderzeń
    for z, id_ in ((-.9, "tarcza_p"), (.9, "tarcza_l")):
        uchwyt = haki[(.95, z)] + np.array([.02, .045, 0])                     # uchwyt leży na końcu haka
        wstaw(s, tarcza_tajska("sprzet_" + id_ + "/tarcza", "skora_czerwona"), baza_obrotu(W, UP), uchwyt)
        PUNKTY["ruchome"].append({"id": id_, "grupa": "sprzet_" + id_, "pos": [round(float(v), 4) for v in uchwyt],
                                  "przod": [float(v) for v in W], "gora": [0., 1., 0.]})
    wstaw(s, tarcza_kopniecia(g + "/tarcze"), baza_obrotu(W, UP), haki[(1.55, -.3)] + np.array([-.05, -.36, -.3]))
    for z, kol in ((.3, "skora_czerwona"), (.9, "skora_niebieska")):              # rękawice na górnych hakach
        wstaw(s, rekawica(g + "/rekawice", kol), baza_obrotu(W, np.array([0, -1., 0])), haki[(1.55, z)] + np.array([-.05, -.05, 0]))
    for z in (-.7, -.45):                                                         # para rękawic na półce
        wstaw(s, rekawica(g + "/rekawice", "skora_czarna"), baza_obrotu(UP, np.array([-1., 0, 0])), p + np.array([-.08, .53, z]))
    # miejsca treningu z łapami: Nyxa na wschodniej części maty przodem na zachód, Brax naprzeciw
    m = c + UP * .22
    PUNKTY["akcje"].append({"id": "zadania/tarcze/nyxa", "pos": [round(float(v), 4) for v in m + np.array([.7, 0, 0])], "punkt": True})
    PUNKTY["akcje"].append({"id": "zadania/tarcze/brax", "pos": [round(float(v), 4) for v in m + np.array([-.7, 0, 0])], "punkt": True})
    rekwizyty(s, g, c + np.array([-3.55, 0, -2.55]), "recznik_bordo")


def wspinaczka(s, g, c):
    poduszka(s, g, "mata_bordo", c + UP * .07, (3.0, .12, 2.0), 0, .03)              # materac asekuracyjny pod linami
    for x in (-2.0, 2.0):
        bx_dol(s, g, "kamien", c + np.array([x, .07, 0]), (.5, .25, .5))
        bal(s, g, c + np.array([x, .3, 0]), c + np.array([x, 5.6, 0]), .16, 12)
        bal(s, g, c + np.array([x, 4.4, 0]), c + np.array([x * .45, 5.5, 0]), .08, 8)
    bal(s, g, c + np.array([-2.3, 5.5, 0]), c + np.array([2.3, 5.5, 0]), .14, 12)
    for x in (-.8, .8):
        walec(s, g, "materac", c + np.array([x, 5.4, 0]), c + np.array([x, .3, 0]), .025, 8)
        bx(s, g, "skora_czerwona", c + np.array([x, 5.25, 0]), (.08, .05, .08))
    # lina do wspinaczki w grze (BraxObozLina): zachodnia lina, dół 0,3 m, góra 5,4 m
    PUNKTY["akcje"].append({"id": "zadania/lina/lina", "pos": [round(float(v), 4) for v in c + np.array([-.8, .3, 0])],
                            "punkt": True, "gora": 5.4})
    rekwizyty(s, g, c)


def rekwizyt_cwiczenia(ident, pos):
    grupa = "sprzet_" + ident
    PUNKTY["ruchome"].append({"id": ident, "grupa": grupa, "pos": [round(float(v), 4) for v in pos],
                              "przod": [0., 0., 1.], "gora": [0., 1., 0.], "dlugosc": 0.})
    return grupa


def noszenie_bali(s, g, c):
    for e in (-1.2, 1.2):                                                       # kozły
        for f in (-1, 1):
            bal(s, g, c + np.array([e + f * .35, .07, -2.6]), c + np.array([e - f * .1, .8, -2.6]), .06, 8)
    for k in range(3):
        p = c + np.array([0., .82 + .2 * (k == 2), -2.75 + .22 * k - (.11 if k == 2 else 0)])
        grupa = rekwizyt_cwiczenia("bal_treningowy", p) if k == 2 else g
        bal(s, grupa, p + np.array([-2., 0., 0.]), p + np.array([2., 0., 0.]), .11, 12)
    for x in (-3.8, 3.8):                                                       # paliki startu i mety
        bal(s, g, c + np.array([x, .07, 1.5]), c + np.array([x, 1.3, 1.5]), .07, 8)
        bx(s, g, "flaga_bordo", c + np.array([x, 1.15, 1.5]), (.02, .2, .35))          # chorągiewka pod czołem palika
    for k in range(3):                                                          # worki z piaskiem
        p = c + np.array([-1.2 + 1.5 * k, .26, 2.6])
        grupa = rekwizyt_cwiczenia("worek_treningowy", p) if k == 1 else g
        walec(s, grupa, "brezent", p + np.array([-.3, 0., 0.]), p + np.array([.3, 0., 0.]), .19, 12)
    stos_opon(s, g, c + np.array([-3.0, .07, -.8]))
    opona_traktor(s, g, c + np.array([2.9, .07, -.6]))
    rekwizyty(s, g, c, "recznik_bordo")


def przeciaganie_liny(s, g, c):
    # Unloaded rope on the mat. Keep the interaction origin and painted centre.
    poczatek = c + np.array([-4.2, .091, 0])
    grupa = rekwizyt_cwiczenia("lina_do_przeciagania", poczatek)
    promien = .0187
    x = np.linspace(-4.2, 4.2, 65)
    z = .095 * np.sin(np.pi*x/2.1) * (1.0 - np.cos(np.pi*x/4.2))
    # Centre the rope and distribute the slack symmetrically without stretching it.
    dx = np.sqrt((8.4 / 64)**2 - np.diff(z)**2)
    x = np.r_[0., np.cumsum(dx)] - dx.sum()*.5
    punkty = c + np.column_stack((x, np.full_like(x, .091), z))
    for i, (a, b) in enumerate(zip(punkty, punkty[1:])):
        walec(s, grupa, "materac", a, b, promien, 12, kapsle=i in (0, 63))
    walec(s, grupa, "skora_czerwona", c + np.array([-.06, .092, 0]),
          c + np.array([.06, .092, 0]), .024, 12)
    for x in (-1.5, 1.5):
        bx_dol(s, g, "skora_biala", c + np.array([x, .075, 0]), (.06, .01, 3.0))
    stos_opon(s, g, c + np.array([3.2, .07, 2.6]), 2)
    rekwizyty(s, g, c)


ZADANIA = [
    ("skoki", 24, "SKOKI NA SKRZYNIE", "dynamika nóg: kopnięcia, wyskok — Kondycja", skrzynie_do_skokow),
    ("drabinka", 15, "DRABINKA I PŁOTKI", "praca nóg, szybkość — Kondycja", drabinka_i_plotki),
    ("skakanka", 6, "SKAKANKA", "rytm i wytrzymałość — Kondycja", skakanki),
    ("wahadlo", -3, "WAHADŁO UNIKÓW", "uniki pod ciosem — Technika", wahadlo_unikow),
    ("gruszki", -12, "GRUSZKI", "szybkość rąk i refleks — Technika", gruszki),
    ("tarcze", -21, "TARCZE I ŁAPY Z TRENEREM", "kombinacje na łapach i tarczach thai — Technika", tarcze),
    ("lina", -30, "WSPINACZKA PO LINIE", "siła chwytu i ramion — Siła", wspinaczka),
    ("bale", -39, "NOSZENIE BALI I WORKÓW", "siła całego ciała — Siła", noszenie_bali),
    ("przeciaganie", -48, "PRZECIĄGANIE LINY", "zawody z zawodnikiem — Siła", przeciaganie_liny),
]


# Za placem od wschodu, poza matami (x = 59,6): opony, skrzynie, beczki, worki z piaskiem — „dużo rzeczy musi być”.
# Trawa rośnie między nimi (CampusLayout: lawnClearances tylko pod rzeczami, nie pas 12 m).
REKWIZYTY_PLAC = [(24, "opony"), (15, "skrzynie"), (6, "beczki"), (-3, "worki"), (-12, "traktor"), (-21, "skrzynie"),
                  (-30, "beczki"), (-39, "worki"), (-48, "opony")]
REKWIZYTY_X = PLAC_X + 7.6


def rekwizyty_placu(s):
    for i, (z, co) in enumerate(REKWIZYTY_PLAC):
        c = np.array([REKWIZYTY_X, 0, z]); g = "zadania/rekwizyty/%02d_%s" % (i, co)
        if co == "opony":
            stos_opon(s, g, c + np.array([-.3, 0, -.4]), 3); stos_opon(s, g, c + np.array([.55, 0, .55]), 2)
        elif co == "traktor":
            opona_traktor(s, g, c); stos_opon(s, g, c + np.array([.2, 0, 1.25]), 2, .38)
        elif co == "skrzynie":
            skrzynia(s, g, c + np.array([0, 0, -.35]), (1.0, .55, .6), 90); skrzynia(s, g, c + np.array([0, .55, -.3]), (.8, .45, .5), 84)
            skrzynia(s, g, c + np.array([.1, 0, .55]), (.8, .45, .5), 95)
        elif co == "beczki":
            beczka(s, g, c + np.array([-.2, 0, -.35])); beczka(s, g, c + np.array([.25, 0, .3]), "stal_rdza"); beczka(s, g, c + np.array([.15, 0, 1.05]), lezy=True)
        elif co == "worki":
            mur_workow(s, g, c, 4, 90, 3)


def plac_zadan(s):
    for kid, z, nazwa, opis, fn in ZADANIA:
        if kid == "tarcze":
            c = stanowisko(s, "zadania/" + kid, -54, nazwa, opis, szer=25, gl=15, x=16)
        else:
            c = stanowisko(s, "zadania/" + kid, z, nazwa, opis)
        fn(s, "zadania/" + kid + "/sprzet", c)
    rekwizyty_placu(s)


# =====================================================================================================================
# DOMEK — wnętrze wojskowe (właściciel 23:29: „wojskowe rzeczy, dużo przedmiotów, kuchenki, porządek”)
# Układ lokalny domku jak w BraxObozCampus.CabinFinish: x w poprzek (±3,0 wewnątrz), z w głąb, drzwi z = −4,05,
# okna w ścianach bocznych z −1,07..1,07, y 1,03–2,07, podłoga y = 0,16, okap 2,85, kalenica 4,0.
# =====================================================================================================================
POD = .16


def domek_shell(s, g, c, yaw):
    """Podgląd: skorupa domku z kodu (ściany z desek z otworami, podłoga, dach od spodu)."""
    T = lambda p: obrot(p, yaw, c)
    ex, ez = osie(yaw)
    bx(s, g, "deski_podloga", T((0, POD - .04, 0)), (6.3, .08, 8.3), yaw)
    def sciana(o, t, L, H, otwory):
        s.sciana(g, "deski_sciana", T(o), obrot(t, yaw), L, H, otwory)
    # ściany boczne (od środka): x = −3.0 patrzy w +x
    # normalna ściany = UP × t (kit.Siatka.sciana); od środka domku
    sciana((-3.0, POD, -4.1), (0, 0, 1), 8.2, 2.85 - POD, [(4.1 - 1.07, 4.1 + 1.07, 1.03 - POD, 2.07 - POD)])
    sciana((3.0, POD, 4.1), (0, 0, -1), 8.2, 2.85 - POD, [(4.1 - 1.07, 4.1 + 1.07, 1.03 - POD, 2.07 - POD)])
    sciana((-3.0, POD, 4.1), (1, 0, 0), 6.0, 2.85 - POD, [])
    sciana((3.0, POD, -4.1), (-1, 0, 0), 6.0, 2.85 - POD, [(3.0 - .45, 3.0 + .45, 0, 2.1)])
    # szczyty (trójkąty) i dach od spodu z deskami
    for z, kier in ((4.1, -1), (-4.1, 1)):
        P = [T((-3.0, 2.85, z)), T((3.0, 2.85, z)), T((0, 4.0, z))]
        n = obrot((0, 0, kier), yaw)
        pts = P if np.dot(np.cross(P[1] - P[0], P[2] - P[0]), n) > 0 else [P[1], P[0], P[2]]
        s.tri_list(g, "deski_sciana", pts, n, obrot((1, 0, 0), yaw), [(0, 0), (6, 0), (3, 1.15)], None, [0, 1, 2])
    for e in (-1, 1):
        a, b = T((e * 3.0, 2.85, -4.1)), T((e * 3.0, 2.85, 4.1)); k1, k0 = T((0, 4.0, 4.1)), T((0, 4.0, -4.1))
        s.quad(g, "deski_podest", a, b, k1, k0, kier=obrot((-e * .36, -.93, 0), yaw))
    # belki stropowe (jętki)
    for z in (-2.7, 0, 2.7):
        bal(s, g, T((-3.0, 2.8, z)), T((3.0, 2.8, z)), .08, 10)
    # okna: szyby
    for e in (-1, 1):
        s.quad(g, "szyba", T((e * 3.06, 1.03, -1.07)), T((e * 3.06, 1.03, 1.07)), T((e * 3.06, 2.07, 1.07)), T((e * 3.06, 2.07, -1.07)),
               kier=obrot((-e, 0, 0), yaw))


def lozko_wojskowe(s, g, T, yaw, x, z0, z1, m_koc="koc_wojskowy"):
    """Prycza: rama z rurek, siatka, materac, koc w kant, poduszka; skrzynia u stóp."""
    w = .86; h = .46; xs = (x - w / 2, x + w / 2)
    for zz, top in ((z0, .62), (z1, .90)):           # wezgłowie (z1 = przy ścianie) wyższe
        for xx in xs:
            walec(s, g, "stal_oliwka", T((xx, POD, zz)), T((xx, POD + top, zz)), .02, 8)
        walec(s, g, "stal_oliwka", T((xs[0], POD + top, zz)), T((xs[1], POD + top, zz)), .02, 8)
        walec(s, g, "stal_oliwka", T((xs[0], POD + h - .04, zz)), T((xs[1], POD + h - .04, zz)), .016, 8)
        for e in np.linspace(xs[0] + .14, xs[1] - .14, 4):
            walec(s, g, "stal_oliwka", T((e, POD + h - .04, zz)), T((e, POD + top, zz)), .01, 6, kapsle=False)
    for xx in xs:
        walec(s, g, "stal_oliwka", T((xx, POD + h - .04, z0)), T((xx, POD + h - .04, z1)), .02, 8)
    bx(s, g, "stal_ocynk", T((x, POD + h - .04, (z0 + z1) / 2)), (w - .04, .012, (z1 - z0) - .04), yaw)
    poduszka(s, g, "materac", T((x, POD + h - .03, (z0 + z1) / 2)), (w - .06, .13, (z1 - z0) - .08), yaw, .035)
    yk = POD + h + .10
    poduszka(s, g, m_koc, T((x, yk, (z0 + z1) / 2 - .18)), (w - .02, .025, (z1 - z0) - .5), yaw, .01)
    for e in (-1, 1):                                  # koc zwisa po bokach
        s.quad(g, m_koc, T((x + e * (w / 2 - .005), yk, z0 + .06)), T((x + e * (w / 2 - .005), yk, z1 - .44)),
               T((x + e * (w / 2 - .005), yk - .16, z1 - .44)), T((x + e * (w / 2 - .005), yk - .16, z0 + .06)), kier=obrot((e, 0, 0), yaw))
    poduszka(s, g, "plotno_ringu", T((x, yk, z1 - .25)), (w - .16, .12, .34), yaw, .045)
    # skrzynia u stóp (zielone deski, okucia stalowe, uchwyty)
    zc = z0 - .30
    bx_dol(s, g, "deski_skrzynia", T((x, POD, zc)), (.8, .42, .40), yaw)
    bx_dol(s, g, "deski_skrzynia", T((x, POD + .42, zc)), (.82, .04, .42), yaw)
    for xx in (x - .38, x + .38):
        bx_dol(s, g, "stal_czarna", T((xx, POD, zc)), (.045, .44, .41), yaw)
    for e in (-1, 1):
        walec(s, g, "stal_czarna", T((x + e * .42, POD + .30, zc - .07)), T((x + e * .42, POD + .30, zc + .07)), .012, 6)
    # worek marynarski pod łóżkiem
    walec(s, g, "brezent", T((x - .1, POD + .17, z0 + .35)), T((x - .1, POD + .17, z0 + 1.05)), .16, 12)


def szafka_wojskowa(s, g, T, yaw, x, z, obrot_d=0):
    """Szafka metalowa (wojskowa, oliwkowa): korpus, drzwi z przetłoczeniem, żaluzje wentylacyjne, klamka, nóżki."""
    y0 = POD + .06
    for e in (-.24, .24):
        for f in (-.2, .2):
            walec(s, g, "stal_czarna", T((x + e, POD, z + f)), T((x + e, y0, z + f)), .018, 6)
    bx_dol(s, g, "stal_oliwka", T((x, y0, z + .02)), (.58, 1.78, .46), yaw)
    zf = z - .215
    for e in (-.145, .145):                            # dwoje drzwi
        bx_dol(s, g, "stal_oliwka", T((x + e, y0 + .04, zf - .012)), (.27, 1.70, .02), yaw)
        for k in range(5):
            bx(s, g, "stal_czarna", T((x + e, y0 + 1.45 + k * .045, zf - .025)), (.17, .012, .006), yaw)
            bx(s, g, "stal_czarna", T((x + e, y0 + .18 + k * .045, zf - .025)), (.17, .012, .006), yaw)
        bx(s, g, "stal_czarna", T((x + e * .55, y0 + .95, zf - .03)), (.025, .14, .02), yaw)
        bx(s, g, "mosiadz", T((x + e, y0 + 1.30, zf - .024)), (.12, .04, .004), yaw)       # tabliczka z nazwiskiem


def kuchnia_polowa(s, g, T, yaw):
    """Aneks: blat z desek na ramie stalowej, kuchenka gazowa 2-palnikowa, czajnik, garnek, półka z puszkami i kubkami,
    zlew polowy, kanister na wodę. Lewa ściana od drzwi (x = −3,0), z −3,7..−2,0."""
    x = -2.68; z0, z1 = -3.75, -2.05; zc = (z0 + z1) / 2
    for zz in (z0 + .05, z1 - .05):
        for xx in (x - .26, x + .26):
            walec(s, g, "stal_oliwka", T((xx, POD, zz)), T((xx, POD + .86, zz)), .02, 8)
    bx_dol(s, g, "deski_skrzynia", T((x, POD + .22, zc)), (.6, .03, z1 - z0 - .06), yaw)            # półka dolna
    bx_dol(s, g, "blat", T((x, POD + .86, zc)), (.64, .05, z1 - z0), yaw)
    # skrzynki na półce
    for k, dz in enumerate((-.5, .1)):
        bx_dol(s, g, "deski_skrzynia", T((x, POD + .25, zc + dz)), (.48, .3, .42), yaw)
    # kuchenka
    yk = POD + .91
    bx_dol(s, g, "stal_czarna", T((x + .02, yk, zc - .35)), (.34, .09, .56), yaw)
    for dz in (-.13, .13):
        walec(s, g, "stal_ocynk", T((x + .02, yk + .09, zc - .35 + dz)), T((x + .02, yk + .1, zc - .35 + dz)), .07, 14)
        for a in range(4):
            aa = math.radians(45 * a)
            walec(s, g, "stal_czarna", T((x + .02 + .1 * math.cos(aa), yk + .11, zc - .35 + dz + .1 * math.sin(aa))),
                  T((x + .02 - .1 * math.cos(aa), yk + .11, zc - .35 + dz - .1 * math.sin(aa))), .006, 5)
    walec(s, g, "stal_rdza", T((x + .05, POD, z1 + .78)), T((x + .05, POD + .32, z1 + .78)), .13, 16)          # butla obok aneksu
    walec(s, g, "stal_czarna", T((x + .05, POD + .32, z1 + .78)), T((x + .05, POD + .38, z1 + .78)), .03, 8)
    # czajnik i garnek
    p = (x + .02, yk + .11, zc - .48)
    walec(s, g, "stal_ocynk", T(p), T((p[0], p[1] + .17, p[2])), .09, 16)
    stozek(s, g, "stal_ocynk", T((p[0], p[1] + .17, p[2])), T((p[0], p[1] + .23, p[2])), .07, 12)
    walec(s, g, "stal_ocynk", T((p[0] + .06, p[1] + .08, p[2])), T((p[0] + .16, p[1] + .16, p[2])), .015, 6)
    p = (x + .02, yk + .11, zc - .22)
    walec(s, g, "stal_oliwka", T(p), T((p[0], p[1] + .16, p[2])), .12, 16)
    for e in (-1, 1):
        walec(s, g, "stal_czarna", T((p[0], p[1] + .13, p[2] + e * .12)), T((p[0], p[1] + .13, p[2] + e * .17)), .012, 6)
    # zlew polowy (miska w blacie) i kanister
    walec(s, g, "stal_ocynk", T((x, yk - .12, zc + .4)), T((x, yk + .01, zc + .4)), .19, 18, kapsle=True)
    walec(s, g, "stal_ocynk", T((x - .2, yk, zc + .4)), T((x - .2, yk + .28, zc + .4)), .012, 6)
    walec(s, g, "stal_ocynk", T((x - .2, yk + .28, zc + .4)), T((x - .05, yk + .28, zc + .4)), .012, 6)
    bx_dol(s, g, "stal_oliwka", T((x + .05, POD, z1 + .32)), (.17, .47, .34), yaw)
    walec(s, g, "stal_czarna", T((x + .05, POD + .5, z1 + .22)), T((x + .05, POD + .5, z1 + .42)), .014, 6)
    # półka ścienna z puszkami i kubkami
    ys = POD + 1.55
    bx_dol(s, g, "deski_skrzynia", T((-2.86, ys, zc)), (.24, .03, 1.5), yaw)
    for zz in (zc - .65, zc + .65):
        bx(s, g, "stal_czarna", T((-2.95, ys - .1, zz)), (.03, .2, .03), yaw)
    for k, dz in enumerate(np.linspace(-.6, .6, 9)):
        h = .11 if k % 3 else .15; r = .04 if k % 3 else .05
        walec(s, g, "stal_ocynk" if k % 2 else "stal_oliwka", T((-2.86, ys + .03, zc + dz)), T((-2.86, ys + .03 + h, zc + dz)), r, 12)
    # haczyki z kubkami pod półką
    for dz in (-.4, -.15, .1, .35):
        walec(s, g, "stal_oliwka", T((-2.88, ys - .19, zc + dz)), T((-2.88, ys - .1, zc + dz)), .04, 12)


def stol_i_krzesla(s, g, T, yaw):
    x, z = 2.15, -2.75
    bx_dol(s, g, "blat", T((x, POD + .72, z)), (.75, .045, 1.2), yaw)
    for dx in (-.32, .32):
        for dz in (-.54, .54):
            bx_dol(s, g, "belka", T((x + dx, POD, z + dz)), (.06, .72, .06), yaw)
    bx(s, g, "belka", T((x, POD + .2, z)), (.04, .05, 1.08), yaw)
    for dz in (-.3, .35):                                  # taborety z siedziskiem obitym skórą
        xs = x - .62
        for dx in (-.15, .15):
            for dd in (-.15, .15):
                bx_dol(s, g, "belka", T((xs + dx, POD, z + dz + dd)), (.04, .43, .04), yaw)
        bx_dol(s, g, "belka", T((xs, POD + .43, z + dz)), (.38, .025, .38), yaw)
        poduszka(s, g, "skora_brazowa", T((xs, POD + .455, z + dz)), (.37, .05, .37), yaw, .02)
    yt = POD + .765
    # lampa naftowa
    walec(s, g, "stal_ocynk", T((x + .1, yt, z + .35)), T((x + .1, yt + .06, z + .35)), .07, 12)
    walec(s, g, "szyba", T((x + .1, yt + .06, z + .35)), T((x + .1, yt + .2, z + .35)), .045, 12)
    stozek(s, g, "stal_ocynk", T((x + .1, yt + .2, z + .35)), T((x + .1, yt + .25, z + .35)), .05, 10)
    # radio polowe z gałkami i anteną
    bx_dol(s, g, "stal_oliwka", T((x + .05, yt, z - .25)), (.32, .16, .22), yaw)
    for dz in (-.06, .02, .08):
        walec(s, g, "stal_czarna", T((x - .12, yt + .09, z - .25 + dz)), T((x - .135, yt + .09, z - .25 + dz)), .014, 8)
    walec(s, g, "stal_czarna", T((x + .15, yt + .16, z - .32)), T((x + .2, yt + .62, z - .34)), .004, 4)
    # kubki, mapa
    for dz in (-.02, .14):
        walec(s, g, "stal_oliwka", T((x - .2, yt, z + dz)), T((x - .2, yt + .09, z + dz)), .04, 12)
    bx_dol(s, g, "sklejka", T((x + .05, yt, z + .05)), (.42, .004, .3), yaw)


def koza(s, g, T, yaw):
    """Piecyk „koza” z rurą przez dach, skrzynka z drewnem, mata żaroodporna."""
    x, z = 0.0, .55
    bx_dol(s, g, "kamien_plyta", T((x, POD, z)), (.9, .03, .9), yaw)
    for dx in (-.16, .16):
        for dz in (-.16, .16):
            walec(s, g, "stal_czarna", T((x + dx, POD + .03, z + dz)), T((x + dx, POD + .15, z + dz)), .02, 6)
    walec(s, g, "stal_czarna", T((x, POD + .15, z)), T((x, POD + .75, z)), .25, 18)
    walec(s, g, "stal_czarna", T((x, POD + .75, z)), T((x, 4.15, z)), .065, 12)
    bx(s, g, "stal_rdza", T((x, POD + .4, z - .25)), (.2, .16, .02), yaw)
    walec(s, g, "stal_czarna", T((x - .06, POD + .52, z - .27)), T((x + .06, POD + .52, z - .27)), .01, 6)
    # drewno w skrzynce
    bx_dol(s, g, "deski_skrzynia", T((x + .75, POD, z)), (.5, .32, .55), yaw)
    for i in range(3):
        for j in range(3):
            bal(s, g, T((x + .58 + i * .14, POD + .34 + j * .11, z - .26)), T((x + .58 + i * .14, POD + .34 + j * .11, z + .26)), .055, 8)


def wieszaki_i_lampa(s, g, T, yaw):
    # listwa z kołkami przy drzwiach (wnętrze, prawa strona)
    bx(s, g, "belka", T((1.2, POD + 1.62, -4.0)), (1.2, .1, .03), yaw)
    for dx in np.linspace(.75, 1.65, 4):
        walec(s, g, "belka", T((dx, POD + 1.62, -3.99)), T((dx, POD + 1.66, -3.86)), .015, 6)
    # rolety zaciemniające nad oknami
    for e in (-1, 1):
        walec(s, g, "brezent", T((e * 2.94, 2.14, -1.1)), T((e * 2.94, 2.14, 1.1)), .045, 10)
    # lampa sufitowa: przewód i emaliowany klosz
    walec(s, g, "stal_czarna", T((0, 2.8, 2.2)), T((0, 2.25, 2.2)), .006, 5, kapsle=False)
    stozek(s, g, "stal_oliwka", T((0, 2.12, 2.2)), T((0, 2.26, 2.2)), .2, 16)
    # tablica z planem dnia na ścianie tylnej (sklejka w ramie z belki)
    bx(s, g, "sklejka", T((2.98, POD + 1.5, -2.75)), (.02, .6, .9), yaw)
    for dy in (-.31, .31):
        bx(s, g, "belka", T((2.97, POD + 1.5 + dy, -2.75)), (.03, .04, .96), yaw)


def porzadek_wojskowy(s, g, T, yaw):
    """Dużo rzeczy, ale w porządku (właściciel 23:29): półki nad pryczami z ubraniami w kostkę i menażkami, ręczniki
    na wezgłowiach, worki na szafkach, skrzynie z lampą, apteczka, zegar, wieszak z garnkami, chodnik, manierki."""
    for e in (-1, 1):
        x = e * 2.86
        bx(s, g, "deski_skrzynia", T((e * 2.82, POD + 1.55, 2.75)), (.32, .03, 1.6), yaw)                 # półka
        for zz in (2.1, 3.4):
            bx(s, g, "stal_czarna", T((e * 2.95, POD + 1.45, zz)), (.03, .2, .03), yaw)
        for k, zz in enumerate((2.2, 2.55, 2.9)):                                                        # ubrania w kostkę
            for j in range(3):
                poduszka(s, g, "koc_wojskowy" if (k + j) % 2 else "brezent", T((e * 2.8, POD + 1.565 + j * .055, zz)),
                         (.26, .05, .3), yaw, .012)
        walec(s, g, "stal_oliwka", T((e * 2.8, POD + 1.565, 3.3)), T((e * 2.8, POD + 1.66, 3.3)), .08, 14)    # menażka
        walec(s, g, "stal_oliwka", T((e * 2.8, POD + 1.66, 3.3)), T((e * 2.8, POD + 1.68, 3.3)), .085, 14)
        s.quad(g, "plotno_ringu", T((e * 2.5 - .3, POD + .9, 3.94)), T((e * 2.5 + .3, POD + .9, 3.94)),         # ręcznik
               T((e * 2.5 + .3, POD + .45, 3.94)), T((e * 2.5 - .3, POD + .45, 3.94)), kier=obrot((0, 0, -1), yaw))
        s.quad(g, "plotno_ringu", T((e * 2.5 - .3, POD + .9, 3.96)), T((e * 2.5 + .3, POD + .9, 3.96)),
               T((e * 2.5 + .3, POD + .45, 3.96)), T((e * 2.5 - .3, POD + .45, 3.96)), kier=obrot((0, 0, 1), yaw))
        walec(s, g, "brezent", T((e * .33 - .2, POD + 1.98, 3.78)), T((e * .33 + .2, POD + 1.98, 3.78)), .14, 12)   # worki na szafkach
    # skrzynie amunicyjne w stos przy szafkach (prawa strona) z lampą naftową na wierzchu
    for k, (dz, h) in enumerate(((0, 0), (0, .36))):
        p = (1.35, POD + h, 3.7)
        bx_dol(s, g, "deski_skrzynia", T(p), (.7, .34, .42), yaw)
        bx_dol(s, g, "stal_czarna", T((1.35, POD + h + .3, 3.7)), (.72, .035, .44), yaw)
        for e in (-1, 1):
            walec(s, g, "stal_czarna", T((1.35 + e * .37, POD + h + .2, 3.62)), T((1.35 + e * .37, POD + h + .2, 3.78)), .01, 6)
    walec(s, g, "stal_ocynk", T((1.35, POD + .72, 3.7)), T((1.35, POD + .77, 3.7)), .07, 12)
    walec(s, g, "szyba", T((1.35, POD + .77, 3.7)), T((1.35, POD + .9, 3.7)), .045, 12)
    stozek(s, g, "stal_ocynk", T((1.35, POD + .9, 3.7)), T((1.35, POD + .95, 3.7)), .05, 10)
    # apteczka przy drzwiach (lewa ściana od wejścia, wnętrze)
    bx(s, g, "skora_biala", T((-2.96, POD + 1.5, -1.6)), (.08, .34, .44), yaw)
    bx(s, g, "skora_czerwona", T((-2.915, POD + 1.5, -1.6)), (.01, .2, .06), yaw)
    bx(s, g, "skora_czerwona", T((-2.915, POD + 1.5, -1.6)), (.01, .06, .2), yaw)
    # zegar nad drzwiami
    walec(s, g, "stal_czarna", T((0, 2.45, -4.06)), T((0, 2.45, -4.02)), .16, 20)
    walec(s, g, "plotno_ringu", T((0, 2.45, -4.02)), T((0, 2.45, -4.015)), .14, 20)
    bx(s, g, "stal_czarna", T((0, 2.5, -4.01)), (.012, .1, .004), yaw)
    bx(s, g, "stal_czarna", T((.035, 2.45, -4.01)), (.07, .012, .004), yaw)
    # szyna z garnkami na ścianie frontowej, w rogu przy aneksie (z = −4,0)
    walec(s, g, "stal_czarna", T((-2.75, 1.95, -3.98)), T((-1.25, 1.95, -3.98)), .012, 6)
    for k, xx in enumerate((-2.5, -2.05, -1.55)):
        walec(s, g, "stal_czarna", T((xx, 1.95, -3.98)), T((xx, 1.84, -3.93)), .005, 4, kapsle=False)
        if k == 1:                                                                                   # patelnia
            walec(s, g, "stal_czarna", T((xx, 1.84, -3.93)), T((xx, 1.55, -3.93)), .013, 6)
            walec(s, g, "stal_czarna", T((xx, 1.36, -3.95)), T((xx, 1.36, -3.91)), .13, 16)
        else:
            walec(s, g, "stal_ocynk", T((xx, 1.62, -3.88)), T((xx, 1.82, -3.88)), .1 if k == 0 else .085, 14)
    # chodnik między pryczami (koc) i manierki na stole
    bx_dol(s, g, "koc_wojskowy", T((0, POD, 2.6)), (1.0, .01, 2.4), yaw)
    for dz in (-.45, -.35):
        walec(s, g, "stal_oliwka", T((2.4, POD + .765, -2.75 + dz)), T((2.4, POD + .93, -2.75 + dz)), .055, 12)


SX, SZ = 2.89 / 3.0, 3.89 / 4.1          # ściany z bali w grze: lico wewnętrzne x ±2,89, z ±3,89 (bal r 0,108 na ±3 / ±4)


def domek_wnetrze(s, g, c, yaw=0.0, pokaz_skorupe=True):
    c = np.asarray(c, float)
    T = lambda p: obrot((p[0] * SX, p[1], p[2] * SZ), yaw, c)
    if pokaz_skorupe:
        domek_shell(s, "_kontekst/domek", c, yaw)
    # dwie prycze przy ścianach bocznych z tyłu, skrzynie u stóp
    lozko_wojskowe(s, g + "/prycze", T, yaw, -2.5, 1.55, 3.95)
    lozko_wojskowe(s, g + "/prycze", T, yaw, 2.5, 1.55, 3.95)
    # dwie szafki przy ścianie tylnej
    for x in (-.33, .33):
        szafka_wojskowa(s, g + "/szafki", T, yaw, x, 3.78)
    kuchnia_polowa(s, g + "/kuchnia", T, yaw)
    stol_i_krzesla(s, g + "/stol", T, yaw)
    koza(s, g + "/koza", T, yaw)
    wieszaki_i_lampa(s, g + "/drobne", T, yaw)
    porzadek_wojskowy(s, g + "/porzadek", T, yaw)
    # gumowa mata przy wejściu
    bx_dol(s, g + "/drobne", "guma", T((0, POD, -3.55)), (1.2, .012, .7), yaw)
    # modele z biblioteki: rękawice na kołkach, buty pod pryczami, skakanka i kettlebell przy szafkach
    model("rekawice_bokserskie_braxhorn_czarno_zlote.glb", "braxhorn-sklep-walka-01", T((1.05, POD + 1.45, -3.9)), yaw, 1, "rękawice na kołku")
    model("buty_bokserskie_czarno_zlote.glb", "braxhorn-sklep-walka-01", T((-2.5, POD, 1.2)), yaw, 1, "buty pod pryczą")
    model("buty_treningowe_czarne_braxhorn.glb", "braxhorn-sklep-walka-01", T((2.5, POD, 1.2)), yaw, 1, "buty pod pryczą")
    model("kettlebell_16kg.glb", "braxhorn-sklep-sprzet-01", T((-.9, POD, 3.7)), yaw, 1, "kettlebell przy szafce")
    model("skakanka.glb", "braxhorn-sklep-sprzet-01", T((.95, POD + 1.62, -3.92)), yaw, 1, "skakanka na kołku")


# ------------------------------------------------------------------------------------------------------------------
# kontekst: teren i obrysy istniejących budowli (tylko podgląd)
# ------------------------------------------------------------------------------------------------------------------
def kontekst(s):
    bx_dol(s, "_kontekst/teren", "teren", np.array([0., -.2, -20.]), (260, .2, 280))


# Tablice premium dawnej części obozu (1.12 wieczór): zamiast drewnianych tablic z BraxObozCampus.Sign().
# Stanowiska = te same co Station(...) w BraxObozTrainingStations.cs (test pilnuje zgodności liczb): tablica na północnej
# krawędzi maty, przodem na południe. Napis bez dopisków technicznych („ORYGINALNY MODEL 3D” nie trafia na tablicę).
SZYLDY_STANOWISK = [
    ("Rozgrzewka i mobilność", -12, 30, 14, 8, "ROZGRZEWKA I MOBILNOŚĆ"),
    ("Drążki", 35, 34, 12, 10, "DRĄŻKI"),
    ("Poręcze", 35, 19, 12, 10, "PORĘCZE"),
    ("Stopnie treningowe", 35, 4, 12, 10, "STOPNIE TRENINGOWE"),
    ("Pchanie sań — dwa tory", 35, -18, 12, 26, "PCHANIE SAŃ"),
    ("Opony do przewracania — ORYGINALNY MODEL 3D", 35, -45, 12, 10, "OPONY DO PRZEWRACANIA"),
    ("Liny treningowe", 12, 28, 12, 10, "LINY TRENINGOWE"),
]


def szyldy(s):
    """Część gry „szyldy”: wjazd (PRZYJAZDY przy przystanku, z latarniami), bieżnia 100 M i 7 stanowisk dawnej części."""
    S = np.array([0, 0, -1.])
    szyld_premium(s, "szyldy/przyjazdy", np.array([26., 0, -84.]), S, 4.6, 1.2, 2.45, "PRZYJAZDY", "BRAXHORN",
                  lampy=True, id_="szyldy/przyjazdy")
    szyld_premium(s, "szyldy/bieznia100", np.array([61., 0, -70.]), S, 3.0, .95, 2.4, "100 M", "BIEŻNIA",
                  id_="szyldy/bieznia100")
    for i, (_, x, z, w, d, tekst) in enumerate(SZYLDY_STANOWISK):
        szyld_premium(s, "szyldy/stanowisko%d" % i, np.array([x, 0, z + d / 2 + .1]), S, 4.2, 1.05, 2.4,
                      "|".join(wiersze(tekst, 12)), "BRAXHORN", id_="szyldy/stanowisko%d" % i)


def szyld_podglad(s, label, p, szer):
    """TYLKO PODGLĄD: wierna kopia BraxObozCampus.Sign() (gra buduje tablicę w C#): 4 deski 0,16 m na 0,12 m grubości,
    dwa słupy z bali r 0,12 m od gruntu do 0,26 m nad środkiem deski, napis od południa. p = środek deski (m)."""
    p = np.asarray(p, float); g = "_szyld/" + label
    for row in range(4):
        bx(s, g, "deski_podest", p + np.array([0, -.24375 + row * .1625, 0]), (szer, .1595, .12))
    for e in (-1, 1):
        q = np.array([p[0] + e * szer * .42, 0, p[2] + .08])
        bal(s, g, q, q + UP * (p[1] + .26 - 0), .12, 12)
    napis("_szyld/" + label, p + np.array([0, 0, -.06]), label, 0, szer - .3, .38, (.9, .87, .73))


CZESCI = {
    "byk": lambda s: (byk_plot(s), byk_kontekst(s)),
    "arena1": arena1,
    "arena2": arena2,
    "arena3": arena3,
    "zadania": plac_zadan,
    "domek": lambda s: domek_wnetrze(s, "domek1", np.array([0., 0., 0.]), 0),
    "kontekst": kontekst,
    "szyldy": szyldy,
    # tylko podgląd: tablica przystanku z gry (BraxObozCampus: Sign(t,"BRAXHORN · PRZYJAZDY",(26, SignCentreY, -84), 5))
    "szyld_przystanek": lambda s: szyld_podglad(s, "BRAXHORN · PRZYJAZDY", (26, 2.75, -84), 5),
    "szyld_przystanek_stary": lambda s: szyld_podglad(s, "BRAXHORN · PRZYJAZDY", (26, 2.1, -84), 5),
    "plan": lambda s: (byk_plot(s), byk_kontekst(s), arena1(s), arena2(s), arena3(s), plac_zadan(s), kontekst(s)),
}


def maska_siatki(out):
    """Siatka ogrodzeniowa klatki (romb 5 cm, drut 3 mm) jako maska wycinania na teksturze stali Poly Haven:
    kafel 1 m = 1024 px, 20 oczek. Biały drut na przezroczystym tle (RGBA)."""
    from PIL import Image, ImageDraw
    N = 1024; n = 20; im = Image.new("RGBA", (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im); w = 7
    for k in range(-n, 2 * n + 1):
        x = k * N / n
        d.line([(x, 0), (x + N, N)], fill=(255, 255, 255, 255), width=w)
        d.line([(x, N), (x + N, 0)], fill=(255, 255, 255, 255), width=w)
    im.save(out / "siatka_klatki.png")


# Domki w grze: pozycje i obrót z BraxObozEnvironment.Prepare (Cabin("Domek n", x, z, yawUnity)); obrót Unity wokół y
# o Y odpowiada tutaj yaw = −Y (geo.osie). Wnętrza w grze wyłączone, dopóki właściciel nie zdecyduje: zamieniamy
# obecne wyposażenie (łóżka IKEA, szafki, aneks z jego modeli) czy dokładamy tylko drobiazgi.
DOMKI = [("Domek 1", -60, -18, -90), ("Domek 2", -60, -36, -90), ("Domek 3", -42, -18, 90), ("Domek 4", -42, -36, 90)]
CZESCI_GRY = {
    "byk": byk_plot, "arena1": arena1, "arena2": arena2, "arena3": arena3, "zadania": plac_zadan, "szyldy": szyldy,
    "domki": lambda s: [domek_wnetrze(s, "domek%d" % (i + 1), np.array([x, 0., z]), -y, pokaz_skorupe=False)
                        for i, (_, x, z, y) in enumerate(DOMKI)],
}


def paleta_gry(sr_plik):
    """Paleta dla Unity: do każdej tekstury dopisany mnożnik barwy (docelowa / średnia tekstury, liniowo)."""
    sr = json.loads(Path(sr_plik).read_text()) if sr_plik and Path(sr_plik).exists() else {}
    out = {}
    for k, v in paleta.P.items():
        d = dict(v)
        t = [(c / 255) ** 2.2 for c in v["kol"]]
        if v.get("tex") and v["tex"] in sr:
            a = sr[v["tex"]]
            d["tint"] = [round(min(4.0, t[i] / max(1e-4, a[i])) ** (1 / 2.2), 4) for i in range(3)]   # sRGB mnożnik
        else:
            d["tint"] = [round(c / 255, 4) for c in v["kol"]]
        out[k] = d
    return out


def gra(out, sr_plik):
    """Pliki dla Unity: gen/czesci/<część>.bin (BYD2, siatki część × materiał), gen/punkty_gra.json, gen/paleta.json."""
    global PUNKTY
    (out / "czesci").mkdir(parents=True, exist_ok=True)
    pal = paleta_gry(sr_plik)
    wszystkie = {"modele": [], "akcje": [], "ruchome": []}
    for nazwa, fn in CZESCI_GRY.items():
        PUNKTY = {"modele": [], "akcje": [], "ruchome": []}
        s = Siatka(); fn(s)
        uzyte = sorted({m for (g, m) in s.dane()})
        zapisz_bin(scal_wg_budynku(s), {m: pal[m] for m in uzyte}, out / "czesci" / (nazwa + ".bin"), [0.0, 0.0],
                   {"czesc": nazwa, "trojkaty": trojkaty(s), "uklad": "metry obozu przed K (P() w BraxObozEnvironment)"})
        for k in wszystkie:
            for e in PUNKTY[k]:
                e["czesc"] = nazwa; wszystkie[k].append(e)
        print("gra", nazwa, "trójkąty", trojkaty(s), "materiały", len(uzyte))
    (out / "punkty_gra.json").write_text(json.dumps(wszystkie, ensure_ascii=False, indent=1), encoding="utf-8")
    (out / "paleta.json").write_text(json.dumps(pal, ensure_ascii=False, indent=0), encoding="utf-8")
    maska_siatki(out)


def main():
    out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    if len(sys.argv) > 2 and sys.argv[2] == "gra":
        gra(out, sys.argv[3] if len(sys.argv) > 3 else None)
        return
    maska_siatki(out)
    czesci = sys.argv[2].split(",") if len(sys.argv) > 2 else list(CZESCI)
    s = Siatka()
    for k in czesci:
        CZESCI[k](s)
    nazwa = "_".join(czesci)
    zapisz_glb(s, out / f"oboz_{nazwa}.glb")
    (out / f"punkty_{nazwa}.json").write_text(json.dumps(PUNKTY, ensure_ascii=False, indent=1), encoding="utf-8")
    (out / "paleta.json").write_text(json.dumps(paleta.P, ensure_ascii=False), encoding="utf-8")
    print(nazwa, "trójkąty:", trojkaty(s), "części:", len(s.dane()), "modele:", len(PUNKTY["modele"]))


if __name__ == "__main__":
    main()
