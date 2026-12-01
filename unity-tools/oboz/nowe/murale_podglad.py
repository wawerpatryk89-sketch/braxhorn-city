#!/usr/bin/env python3
"""OBÓZ — podgląd murali na ścianach (tylko podgląd; gra stawia je w BraxObozEnvironment.MuralBoards).

Liczby budynków przepisane z kodu gry (metry obozu, przed K = 1,294):
  domek   — BraxObozEnvironment.Cabin + BraxObozCampus.CabinFinish (bale r 0,108 co 0,19 m, szczyt 2,985 → 4,0),
  pawilon — BraxObozCampus.TrainingCampus (słupy x ±20/±10/0, z ±7,5, oczep 5,45, dach 17 × 43, okap 5,6, kalenica 7,8),
  siłownia — BraxObozCampus.CoveredStrengthGym (27 × 19,5, słupy z ±7,9, belka 5,13, dach okap 5,4, kalenica 6,65).

Użycie:  python3 murale_podglad.py <katalog_wyjścia> <wariant: jest|nowe|nowe_b> <katalog z JPEG murali>
Wynik:   oboz_murale_<wariant>.glb, punkty_murale_<wariant>.json (pole „obrazy” czyta podglad.html), mur_*.png.
Oryginalne JPEG właściciela NIE trafiają do repo — skrypt czyta je z podanego katalogu.
"""
import json
import sys
from pathlib import Path

import numpy as np

from kit import Siatka, zapisz_glb, trojkaty
from geo import bx, bal, UP
import paleta

MURALE = {
    "TRAINING_CAMP": "6B6E1CA3-605A-47FB-BF0E-F23B1D2C3301(1).jpeg",
    "WOJOWNIKOW": "87405F34-A95B-4AD6-8637-A19599AADA61.jpeg",
    "DROGA_MISTRZA": "6C3045DC-051D-4B53-8F6E-FEA579A0DE21.jpeg",
    "FIGHT_ZONE": "35502A48-F7AB-4650-9874-3266881B2DF6.jpeg",
}
PROPORCJA = 1536 / 864

# Wymiary murali: (szerokość żądana, największa wysokość, środek y, wysokość ściany z desek) — jak w OriginalMural.
STARE = {"pawilon_fz": (8.8, 3.8, 2.7, 5.45), "pawilon_woj": (4.6, 3.8, 2.7, 5.45), "silownia": (7.0, 3.8, 2.7, 5.1),
         "domek": (5.85, 2.72, 1.48, None)}
NOWE = {"pawilon_fz": (9.6, 5.4, 2.95, 5.85), "pawilon_woj": (9.6, 5.4, 2.95, 5.85), "silownia": (8.25, 4.64, 2.57, 5.1),
        "domek": (5.85, 2.36, 1.33, None)}
# Wariant B domków (ODRZUCONY po podglądzie 1.12): na całą szerokość ściany i w szczyt, rogi ucięte linią dachu —
# pas dolny i słupek wiązara szczytowego (16 cm przed ścianą) przecinają wtedy obraz przez środek.
DOMEK_B = (6.1, 6.1 / PROPORCJA, .15)          # szerokość, wysokość, spód

DOMKI = [("Domek 1", -60, -18, -90, "TRAINING_CAMP"), ("Domek 2", -60, -36, -90, "WOJOWNIKOW"),
         ("Domek 3", -42, -18, 90, "DROGA_MISTRZA"), ("Domek 4", -42, -36, 90, "FIGHT_ZONE")]
PAWILON = np.array([0., 0, 51.]); SILOWNIA = np.array([-40., 0, 34.])
OBRAZY = []


def uklad(c, yaw_unity):
    """Osie jak Quaternion.Euler(0, yaw, 0) w Unity: prawo, przód; T(p) = punkt lokalny → świat."""
    a = np.radians(yaw_unity); ex = np.array([np.cos(a), 0, -np.sin(a)]); ez = np.array([np.sin(a), 0, np.cos(a)])
    c = np.asarray(c, float)
    return ex, ez, (lambda p: c + ex * p[0] + UP * p[1] + ez * p[2])


def pudlo(s, g, m, T, ex, ez, c, size):
    """Prostopadłościan w osiach budynku: środek c (lokalnie), wymiary (x, y, z)."""
    sx, sy, sz = size
    o = T(c) - ex * sx / 2 - UP * sy / 2 - ez * sz / 2
    s.box(g, m, o, ex, UP, ez, sx, sy, sz)


def dach(s, g, T, ex, ez, szer, gl, okap, wznios, wzdluz_x=False):
    """MetalRoof: dwie połacie; kalenica wzdłuż lokalnego z (albo x, gdy dach obrócony o 90° jak w pawilonie)."""
    a, b = (ez, ex) if wzdluz_x else (ex, ez)          # a = w poprzek kalenicy, b = wzdłuż
    P = lambda u, y, v: T((0, 0, 0)) + a * u + UP * y + b * v
    h = szer / 2
    for e in (-1, 1):
        A, B, C, D = P(e * h, okap, -gl / 2), P(e * h, okap, gl / 2), P(0, okap + wznios, gl / 2), P(0, okap + wznios, -gl / 2)
        n = a * e * wznios + UP * h
        s.quad(g, "blacha_dach", A, B, C, D, kier=n)
        d = UP * .05
        s.quad(g, "deski_podest", A - d, B - d, C - d, D - d, kier=-n)
    bays = int(np.ceil(gl / 3))
    for i in range(bays + 1):
        v = -gl / 2 + .25 + (gl - .5) * i / bays
        o = P(-h, okap - .30, v - .07)
        s.box(g, "belka", o, a, UP, b, szer, .24, .14)
        o = P(-.06, okap - .18, v - .06)
        s.box(g, "belka", o, a, UP, b, .12, wznios, .12)
    for e in (-1, 1):
        o = P(e * h * .5 - .08, okap + wznios * .5 - .3025 - .11, -gl / 2)
        s.box(g, "belka", o, a, UP, b, .16, .22, gl)


def obraz(nazwa, klucz, T, ez_out, c, szer, wys, yaw_unity, maska=None):
    OBRAZY.append({"nazwa": nazwa, "klucz": klucz, "pos": [float(v) for v in T(c) + ez_out * .012],
                   "yaw": float(yaw_unity), "szer": float(szer), "wys": float(wys), "maska": maska})


def domek(s, nazwa, x, z, yaw, klucz, wariant):
    g = "_kontekst/" + nazwa
    ex, ez, T = uklad((x, 0, z), yaw)
    pudlo(s, g, "zwir", T, ex, ez, (0, .075, 0), (6.3, .15, 8.3))
    pudlo(s, g, "deski_podloga", T, ex, ez, (0, .08, 0), (6.2, .16, 8.2))
    for row in range(14):
        y = .25 + row * .19
        bal(s, g, T((-3.1, y, 4)), T((3.1, y, 4)), .108, 10)
        for e in (-1, 1):
            if 1.05 < y < 2.02:
                bal(s, g, T((e * 3, y, -4.1)), T((e * 3, y, -1.1)), .108, 10)
                bal(s, g, T((e * 3, y, 1.1)), T((e * 3, y, 4.1)), .108, 10)
            else:
                bal(s, g, T((e * 3, y, -4.1)), T((e * 3, y, 4.1)), .108, 10)
            bal(s, g, T((-3.1 if e < 0 else .6, y, -4)), T((-.6 if e < 0 else 3.1, y, -4)), .108, 10)
        if y - .108 >= .17 + 2.1:
            bal(s, g, T((-.6, y, -4)), T((.6, y, -4)), .108, 10)
    for cx in (-3.13, 3.13):
        for cz in (-4.13, 4.13):
            pudlo(s, g, "belka", T, ex, ez, (cx, 1.5, cz), (.17, 2.7, .17))
    for zz, kier in ((4.05, 1), (-4.05, -1)):
        P = [T((-3.15, 2.78, zz)), T((3.15, 2.78, zz)), T((3.15, 2.985, zz)), T((0, 4, zz)), T((-3.15, 2.985, zz))]
        uv = [(0, 0), (6.3, 0), (6.3, .2), (3.15, 1.2), (0, .2)]
        n = ez * kier
        idx = [0, 1, 2, 0, 2, 3, 0, 3, 4]
        if np.dot(np.cross(P[1] - P[0], P[2] - P[0]), n) < 0:
            idx = [0, 2, 1, 0, 3, 2, 0, 4, 3]
        s.tri_list(g, "deski_sciana", P, n, ex, uv, None, idx)
    dach(s, g, T, ex, ez, 7.1, 9.1, 2.85, 1.15)
    pudlo(s, g, "deski_podest", T, ex, ez, (0, .065, -5.1), (3.4, .13, 2.1))
    if wariant == "nowe_b":
        w, h, spod = DOMEK_B
        obraz(nazwa, klucz, T, ez, (0, spod + h / 2, 4.14), w, h, yaw, maska="szczyt")
    else:
        w0, mh, cy, _ = (STARE if wariant == "jest" else NOWE)["domek"]
        w = min(w0, mh * PROPORCJA)
        obraz(nazwa, klucz, T, ez, (0, cy, 4.14), w, w / PROPORCJA, yaw)


def sciana_muralu(s, g, T_bud, at, yaw_lok, dane, klucz, nazwa):
    """Ściana z desek + słupy + oczep + obraz, jak OriginalMural(woodenBacking: true). Lokalne +z tablicy = na zewnątrz."""
    w0, mh, cy, wys_sciany = dane
    w = min(w0, mh * PROPORCJA); h = w / PROPORCJA
    ex, ez, T = uklad(T_bud((at[0], 0, at[1])), yaw_lok)
    ws = w + .35
    pudlo(s, g, "deski_sciana", T, ex, ez, (0, wys_sciany / 2, -.06), (ws, wys_sciany, .12))
    for e in (-1, 1):
        bal(s, g, T((e * (ws / 2 + .12), 0, -.06)), T((e * (ws / 2 + .12), wys_sciany, -.06)), .16, 12)
    bal(s, g, T((-ws / 2 - .12, wys_sciany, -.06)), T((ws / 2 + .12, wys_sciany, -.06)), .16, 12)
    obraz(nazwa, klucz, T, ez, (0, cy, 0), w, h, yaw_lok)
    return w, h


def pawilon(s, dane):
    g = "_kontekst/pawilon"
    ex, ez, T = uklad(PAWILON, 0)
    pudlo(s, g, "zwir", T, ex, ez, (0, .035, 0), (42, .07, 16))
    pudlo(s, g, "deski_podest", T, ex, ez, (0, .09, 0), (42, .04, 16))
    for x in (-20, -10, 0, 10, 20):
        for z in (-7.5, 7.5):
            bal(s, g, T((x, .11, z)), T((x, 5.45, z)), .24, 14)
    for z in (-7.5, 7.5):
        bal(s, g, T((-21, 5.45, z)), T((21, 5.45, z)), .22, 14)
    dach(s, g, T, ex, ez, 17, 43, 5.6, 2.2, wzdluz_x=True)
    # Ring 2 — sam podest i narożniki dla skali (ring z kodu gry stoi w (−12, 51)).
    pudlo(s, g, "plotno_ringu", T, ex, ez, (-12, .5, 0), (6.1, 1.0, 6.1))
    for a in (-1, 1):
        for b in (-1, 1):
            bal(s, g, T((-12 + a * 3, 1.0, b * 3)), T((-12 + a * 3, 2.4, b * 3)), .06, 8, m="stal_czarna", m_czolo="stal_czarna")
    r = [sciana_muralu(s, g, T, (-20.05, 0), 90, dane["pawilon_fz"], "FIGHT_ZONE", "Pawilon — FIGHT ZONE"),
         sciana_muralu(s, g, T, (20.05, 0), 90, dane["pawilon_woj"], "WOJOWNIKOW", "Pawilon — OBÓZ WOJOWNIKÓW")]
    return r


def silownia(s, dane):
    g = "_kontekst/silownia"
    ex, ez, T = uklad(SILOWNIA, 0)
    pudlo(s, g, "deski_podest", T, ex, ez, (0, .09, 0), (27, .18, 19.5))
    pudlo(s, g, "guma", T, ex, ez, (0, .20, 0), (26.7, .04, 19.2))
    for z in (-7.9, 7.9):
        for x in (-12.4, -6.2, 0, 6.2, 12.4):
            bal(s, g, T((x, .22, z)), T((x, 5.13, z)), .20, 14)
        bal(s, g, T((-13.5, 5.13, z)), T((13.5, 5.13, z)), .23, 14)
    dach(s, g, T, ex, ez, 27.7, 20.2, 5.4, 1.25)
    return sciana_muralu(s, g, T, (13.85, 0), 90, dane["silownia"], "TRAINING_CAMP", "Siłownia — TRAINING CAMP")


def przygotuj_obrazy(out, zrodla):
    """Kopie do podglądu: zwykłe JPEG oraz PNG z rogami uciętymi linią szczytu domku (wariant B)."""
    from PIL import Image, ImageDraw
    for o in OBRAZY:
        im = Image.open(Path(zrodla) / MURALE[o["klucz"]]).convert("RGB")
        if o["maska"] == "szczyt":
            w, h, spod = DOMEK_B
            W, H = im.size
            m = Image.new("L", (W, H), 0); d = ImageDraw.Draw(m)
            def px(x, y): return ((x + w / 2) / w * W, (1 - (y - spod) / h) * H)
            # linia spodu dachu nad szczytem: (±3,15; 2,985) → (0; 4,0), 3 cm luzu
            d.polygon([px(-w / 2, spod), px(w / 2, spod), px(w / 2, 2.955 + 1.015 * (1 - (w / 2) / 3.15)),
                       px(0, 3.97), px(-w / 2, 2.955 + 1.015 * (1 - (w / 2) / 3.15))], fill=255)
            im.putalpha(m); plik = "mur_%s_szczyt.png" % o["klucz"]; im.save(out / plik)
        else:
            plik = "mur_%s.jpg" % o["klucz"]; im.save(out / plik, quality=92)
        o["plik"] = plik


def main():
    out = Path(sys.argv[1]); wariant = sys.argv[2]; zrodla = sys.argv[3]
    out.mkdir(parents=True, exist_ok=True)
    dane = STARE if wariant == "jest" else NOWE
    s = Siatka()
    bx(s, "_kontekst/teren", "ziemia_ubita", np.array([-15., -.1, 10.]), (150, .2, 150))
    for nazwa, x, z, yaw, klucz in DOMKI:
        domek(s, nazwa, x, z, yaw, klucz, wariant)
    wym = pawilon(s, dane) + [silownia(s, dane)]
    przygotuj_obrazy(out, zrodla)
    zapisz_glb(s, out / f"oboz_murale_{wariant}.glb")
    (out / f"punkty_murale_{wariant}.json").write_text(
        json.dumps({"modele": [], "obrazy": OBRAZY}, ensure_ascii=False, indent=1), encoding="utf-8")
    (out / "paleta.json").write_text(json.dumps(paleta.P, ensure_ascii=False), encoding="utf-8")
    print(wariant, "trójkąty:", trojkaty(s))
    for o in OBRAZY:
        print("  %-28s %-14s %.2f × %.2f m  (%.0f px/m w świecie ×1,294)" % (
            o["nazwa"], o["klucz"], o["szer"], o["wys"], 1536 / (o["szer"] * 1.294)))


if __name__ == "__main__":
    main()
