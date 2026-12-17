#!/usr/bin/env python3
"""MIASTO MISTRZÓW - mapa z góry: co jest zbudowane, a co jest wolnym placem (właściciel 3.12.2026 00:20 "Zrób mi mapę z
góry całego miasta. Widzicie, ile jest placu wolnego, co mam zbudowane").

    python3 mapa_miasta.py WYNIK.png

To rysunek z liczb, z których gra buduje rejon (te same stałe co w kodzie Unity), NIE zdjęcie z gry:
  - ulice: layout.py (X_ROADS, Z_ROADS), region: BraxChampionsHorizon (x 0..1200, z -500..1000, nabrzeże z -150),
  - działki planu: plan_inventory.json (32 działki),
  - zbudowane obiekty i ich tereny: stałe X0/X1/Z0/Z1 klas BraxChampions* (Aquapark, Puls, SalonAuto, D2, G1, E1, TorKladow,
    KlubKladow, Bunkier, WilleDzialki, port_layout) - przepisane niżej z nazwą klasy przy każdym.
Wolne = działka planu, na której gra niczego nie stawia, albo teren kwartału poza terenami zbudowanych obiektów (trawa,
drzewa). Wypisuje powierzchnie kwartałów: zabudowane / wolne. Nie uruchamia Unity ani buildu."""
import json
import sys
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle
from shapely.geometry import box
from shapely.ops import unary_union

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from wille_x1130 import POSESJE
from layout import K, X_ROADS, Z_ROADS, METRO, LAS_DWORCA_SITE, SZPITAL_SITE, POLICJA_SITE  # noqa: E402
from promenade_layout import PAVILIONS, ZONES, ZONE_RECTS, ZONE_PATHS, PARKING_RECTS, DINING, DINING_W, DINING_D, DZIALKI_ZA_BUDKAMI  # noqa: E402

PLAN = {b["id"]: b for b in json.loads((HERE / "plan_inventory.json").read_text(encoding="utf-8"))["buildings"]}


def dzialka(i):
    b = PLAN[i]
    return (b["x"] - b["w"] / 2, b["x"] + b["w"] / 2, b["z"] - b["d"] / 2, b["z"] + b["d"] / 2)


def miejsce_uslug(site):
    x, z, w, d = site
    front = z + d - 3
    return x, x + 28 / K, front - 17.5 / K, front


def teren_uslug(site):
    x, z, w, d = site
    return x, x + w, z, z + d


# ---- zbudowane: (nazwa na mapie, budynek x0 x1 z0 z1, teren x0 x1 z0 z1 albo None, klasa w kodzie)
ZBUDOWANE = [
    ("A1 ARENA", dzialka("A1"), None, "BraxChampionsArena"),
    ("T03\nSOBCZAK", dzialka("T03"), None, "BraxChampionsHotelSobczakT03"),
    ("T04", dzialka("T04"), None, "BraxChampionsApartments"), ("T05", dzialka("T05"), None, "BraxChampionsApartments"),
    ("T06", dzialka("T06"), None, "BraxChampionsApartments"), ("T07", dzialka("T07"), None, "BraxChampionsApartments"),
    ("T08", dzialka("T08"), None, "BraxChampionsWiezowce"), ("T09", dzialka("T09"), None, "BraxChampionsWiezowce"),
    ("T10", dzialka("T10"), None, "BraxChampionsWiezowce"), ("T12", dzialka("T12"), None, "BraxChampionsWiezowce"),
    ("T13", dzialka("T13"), None, "BraxChampionsWiezowce"),
    ("T15", dzialka("T15"), None, "BraxChampionsWiezowce"),
    ("T16", dzialka("T16"), None, "BraxChampionsWiezowce"),
    ("T19", dzialka("T19"), None, "BraxChampionsWiezowce"),
    ("T11 KASYNO\nWAWER", dzialka("T11"), None, "BraxChampionsCasinoT11"),
    ("G1 GALERIA\n+ KINO", dzialka("G1"), (817, 1113, 87, 313), "BraxChampionsG1 (G1Site)"),
    ("D2 DWORZEC", (180, 290, 105, 165), (95, 375, 87, 204), "BraxChampionsD2 (Site)"),
    ("E1 ROZRYWKA", dzialka("E1"), (466, 594, -53, 53), "BraxChampionsE1 (Site)"),
    ("AQUAPARK", (426, 632, 87, 313), (426, 632, 87, 313), "BraxChampionsAquapark"),
    ("PULS\ndyskoteka", (690, 750, 105, 153), (683, 783, 87, 165), "BraxChampionsPuls"),
    ("SALON AUT", (1040, 1102, 262, 302), (1015, 1113, 255, 313), "BraxChampionsSalonAuto"),
    ("KLUB KŁADÓW", (-76, -63, 938, 1000), (-160, -30, 926, 1008), "BraxChampionsKlubKladow / TorKladow (paddock, parking)"),
    # 7.12 the estate's Park Centralny moved into the station's block (layout.PARK_SITE; the plan's plot G2 is under it)
    ("PARK\nCENTRALNY", (146.9, 323.1, 273.9, 313.0), (146.9, 323.1, 273.9, 313.0), "BraxChampionsParkCentralny (park z osiedla)"),
    # 7.12 the estate's 13 villas north of Z935 (BraxChampionsOsiedlePolnoc: its fences; the street in from Z935 at x 980)
    ("OSIEDLE PÓŁNOC\n13 domków", (876.5, 1052.6, 1001.5, 1068.0), (876.5, 1052.6, 1001.5, 1068.0), "BraxChampionsOsiedlePolnoc (domki z osiedla)"),
    # 7.12 the Wawer family's house on its hill north of Z935 (BraxChampionsDomWawerow: the hill; the fenced yard as the building)
    ("DOM\nWAWERÓW", (270.6, 329.4, 1061.8, 1103.5), (249.8, 350.2, 1000.0, 1119.7), "BraxChampionsDomWawerow (dom z osiedla, nowa działka)"),
    *[(f"WILLA V{i:02}", (1154.,1199.5,c-38,c+38), (1154.,1199.5,c-38,c+38),
       "BraxChampionsWilleX1130") for i,(c,_,_) in enumerate(POSESJE,1)],
    # 7.12 the estate's petrol station with its car wash under Arena 2's plot (layout.STACJA_SITE; the plan's plot T20 under it)
    ("STACJA\n+ MYJNIA", (255.7, 294.3, 347.0, 376.8), (255.7, 294.3, 347.0, 376.8), "BraxChampionsStacjaPaliw (stacja z osiedla)"),
    # Południowa strona Z935, oba budynki R1 z osobnymi parkingami Mistrzów.
    ("SZPITAL", miejsce_uslug(SZPITAL_SITE), teren_uslug(SZPITAL_SITE), "BraxChampionsSzpitalPolicja (R1, parking Z935)"),
    ("POLICJA", miejsce_uslug(POLICJA_SITE), teren_uslug(POLICJA_SITE), "BraxChampionsSzpitalPolicja (R1, parking Z935)"),
    # 7.12 the estate's octagon hall as Arena 2 on plot A2 (its paved plot; the avenue from Z330) and its boxing hall twice
    # (layout.HALE_SITES; BraxChampionsHale: the estate's interiors, new shells)
    ("ARENA 2", (212.79, 275.21, 455, 501.97), (209.7, 278.3, 447.27, 504.29), "BraxChampionsHale (murowana hala z Blendera)"),
    ("BOKS 1", (1066.0, 1108.0, 749.0, 803.0), (1064.0, 1113.0, 746.28927, 806.28927), "BraxBoks1Montaz (sala bokserska, dwa ringi)"),
    ("P", (191.7768, 209.6996, 447.2747, 504.2876), None, "BraxChampionsHale (parking Areny 2 + droga od Z330)"), ("", (197.1663, 204.3101, 347.0, 447.2747), None, "BraxChampionsHale (droga do parkingu Areny 2)"),
    ("P", (1082.5, 1113.0, 729.28927, 746.28927), None, "BraxChampionsHale (parking sali bokserskiej 1)"), ("P", (253.7107, 271.6335, 22.5313, 53.0), None, "BraxChampionsHale (parking sali bokserskiej 2)"),
    ("BOKS 2", (219.4, 250.6, 24.8, 48.4), (216.3, 253.7, 22.5, 53.0), "BraxChampionsHale (sala bokserska z osiedla, nowa bryła)"),
    ("BANK\n+ KANTOR", (835.0, 850.5, 803.4, 826.6), (825.0, 945.0, 760.0, 870.0), "BraxChampionsBank (działka T01, owner 8.12)"),
]
SKORUPA = []          # owner 8.12 22:10 "Usuń hotel": the T01 HOTEL BRAXHORN shell is gone, its plot is the bank's
TOR = (-530, 0, 650, 1050)                                                                      # BraxChampionsTorKladow: tor + las
BUNKIER = (-445, -379, 797, 827)                                                                # BraxChampionsBunkier: hala pod ziemią
WILLE = [("WILLA\nWZGÓRZE", (470, 830, 1000, 1400)), ("WILLA\nWYSPA", (572, 852, -780, -510)), ("WILLA\nNABRZEŻE", (1200, 1350, -215, 60))]
WOLNE = ["H1", "H2", "H3", "H4", "K12", "T02", "T14", "T17", "T18"]      # 8.12: DB is the forest now
REGION = (0, 1200, -120, 1000)                                                                  # land of the street grid (the promenade z -150..-120)
# 8.12 (owner 21:39 "Za promenadą dokładnie, przed drogą są kurwa działki. Jakieś kawiarnie czy coś, a tego u Ciebie nie
# widzę"): the strip between the promenade and road Z-70 - the kiosks K1-K12, the dining islands, the five recreation
# zones, the two car parks (promenade_layout) and the four reserved plots behind the kiosks (free)
ZA_BUDKAMI = [("ZA BUDKAMI %d" % (i + 1), (x, x + w, z, z + d)) for i, (x, z, w, d) in enumerate(DZIALKI_ZA_BUDKAMI)]
STREFY = {"STREFA_RELAKSU": "relaks", "PLAC_FONTANNA_ZACHOD": "fontanna", "SILOWNIA_PLENEROWA": "siłownia", "PLAC_FONTANNA_SRODEK": "fontanna", "PLAC_ZABAW": "plac zabaw"}
# 8.12 (owner 21:40-21:43): the forest between the station and the park, its paths and the clearing (BraxChampionsLasDworca)
LAS_DWORCA = (LAS_DWORCA_SITE[0], LAS_DWORCA_SITE[0] + LAS_DWORCA_SITE[2], LAS_DWORCA_SITE[1], LAS_DWORCA_SITE[1] + LAS_DWORCA_SITE[3])
POLANA = (318.0, 240.0, 12.0)

KOL = dict(morze="#8cc0cf", lad="#e9efe2", ulica="#8a9296", teren="#bfe3b4", budynek="#2f8f4e", skorupa="#e09b3d", wolne="#ffffff",
           las="#9fc79a", plaza="#ecd9a8", prom="#d9cdb8", zajete="#c9c9c9")


def main(out):
    fig, ax = plt.subplots(figsize=(10.8, 13.2), dpi=150)
    ax.set_facecolor("#d9d6cc")                                             # poza rejonem (ląd, horyzont)
    def r(x0, x1, z0, z1, **kw):
        ax.add_patch(Rectangle((x0, z0), x1 - x0, z1 - z0, **kw))
    def t(x, z, s, **kw):
        ax.text(x, z, s, ha="center", va="center", **kw)
    # the sea south of the quay, the land, the seafront
    r(-560, 1380, -810, -110, fc=KOL["morze"], ec="none", zorder=0)
    r(0, 1200, -120, 1000, fc=KOL["lad"], ec="none", zorder=1)
    r(50, 1150, -150, -120, fc=KOL["prom"], ec="none", zorder=1); t(420, -139, "PROMENADA", fontsize=6.5, color="#5b4a2c", zorder=6)
    r(50, 700, -280, -150, fc=KOL["plaza"], ec="none", zorder=1); t(375, -215, "PLAŻA", fontsize=11, color="#7a6230", zorder=6)
    r(740, 1150, -446, -150, fc="#a9d3df", ec="#5f8f9c", lw=.8, ls="--", zorder=1); t(930, -300, "MARINA / PORT\njachty, prom,\nwycieczkowce", fontsize=8, color="#1d4b59", zorder=6)
    # the quad track's forest, the villas' plots
    r(*TOR, fc=KOL["las"], ec="#4d7a4a", lw=1, zorder=1)
    t(-300, 720, "TOR KŁADÓW + LAS", fontsize=10, color="#234a22", weight="bold", zorder=6)
    r(*BUNKIER, fc="#5a5a5a", ec="black", lw=.8, zorder=4); t(-412, 845, "STAJNIA PRL\n(bunkier pod ziemią)", fontsize=6.5, color="black", zorder=6)
    for nazwa, (x0, x1, z0, z1) in WILLE:
        r(x0, x1, z0, z1, fc=KOL["teren"], ec="#2f8f4e", lw=1, zorder=1); t((x0 + x1) / 2, (z0 + z1) / 2, nazwa, fontsize=8, color="#14401f", weight="bold", zorder=6)
    # the forest by the station: its ground, the clearing, the paths
    r(*LAS_DWORCA, fc=KOL["las"], ec="#4d7a4a", lw=.8, zorder=3)
    ax.add_patch(plt.Circle(POLANA[:2], POLANA[2], fc="#c9a77a", ec="#7a5a30", lw=.6, zorder=4))
    for linia in ([(219.55, 273.9), (220.15, 262), (222.5, 240), (224, 214), (224, 204)], [(87, 236), (130, 232), (176, 237), (222.5, 240)],
                  [(222.5, 240), (262, 244), (308, 240)], [(328, 241), (352, 249), (383, 251)]):
        ax.plot([p[0] for p in linia], [p[1] for p in linia], color="#c9a77a", lw=1.4, zorder=4, solid_capstyle="butt")
    t(160, 255, "LAS", fontsize=7, color="#173d16", weight="bold", zorder=6); t(318, 240, "POLANA\nustawki", fontsize=4.6, color="#3b2a12", weight="bold", zorder=6)
    # the strip behind the promenade: kiosks, dining islands, zones, car parks, the free plots
    for k in PAVILIONS: r(k["x"] - k["w"] / 2, k["x"] + k["w"] / 2, k["z"] - k["d"] / 2, k["z"] + k["d"] / 2, fc="#8a5a2b", ec="#3b250f", lw=.4, zorder=4)
    for x, z in DINING: r(x - DINING_W / 2, x + DINING_W / 2, z - DINING_D / 2, z + DINING_D / 2, fc="#cdb38a", ec="none", zorder=3)
    for a, b, w, d in ZONE_RECTS + ZONE_PATHS: r(a, a + w, b, b + d, fc=KOL["teren"], ec="#2f8f4e", lw=.4, zorder=3)
    for a, b, w, d in PARKING_RECTS: r(a, a + w, b, b + d, fc=KOL["zajete"], ec="#555", lw=.4, zorder=3); t(a + w / 2, b + d / 2, "P", fontsize=5, color="#222", zorder=6)
    for nazwa, (x0, x1, z0, z1) in ZA_BUDKAMI:
        r(x0, x1, z0, z1, fc=KOL["wolne"], ec="#c22", lw=1.0, ls="--", zorder=4)
    # streets
    for x in X_ROADS: r(x - 17, x + 17, -120, 1000, fc=KOL["ulica"], ec="none", zorder=2)
    for z in Z_ROADS: r(0, 1200, z - 17, z + 17, fc=KOL["ulica"], ec="none", zorder=2)
    # built: sites then buildings
    tereny = []
    for nazwa, bud, teren, _ in ZBUDOWANE:
        if teren: r(*teren, fc=KOL["teren"], ec="#2f8f4e", lw=.6, zorder=3); tereny.append(box(teren[0], teren[2], teren[1], teren[3]))
        tereny.append(box(bud[0], bud[2], bud[1], bud[3]))
    for nazwa, bud, teren, _ in ZBUDOWANE:
        r(*bud, fc=KOL["budynek"], ec="#0f4a22", lw=.8, zorder=4)
        maly = (bud[1] - bud[0]) < 70
        t((bud[0] + bud[1]) / 2, (bud[2] + bud[3]) / 2, nazwa, fontsize=5.6 if maly else 7, color="white", weight="bold", zorder=6)
    for nazwa, bud, _ in SKORUPA:
        r(*bud, fc=KOL["skorupa"], ec="#7a4a0a", lw=.8, zorder=4); t((bud[0] + bud[1]) / 2, (bud[2] + bud[3]) / 2, nazwa, fontsize=6, color="black", weight="bold", zorder=6)
        tereny.append(box(bud[0], bud[2], bud[1], bud[3]))
    for k in PAVILIONS: tereny.append(box(k["x"] - k["w"] / 2, k["z"] - k["d"] / 2, k["x"] + k["w"] / 2, k["z"] + k["d"] / 2))
    for x, z in DINING: tereny.append(box(x - DINING_W / 2, z - DINING_D / 2, x + DINING_W / 2, z + DINING_D / 2))
    for a, b, w, d in ZONE_RECTS + ZONE_PATHS + PARKING_RECTS: tereny.append(box(a, b, a + w, b + d))
    tereny.append(box(LAS_DWORCA[0], LAS_DWORCA[2], LAS_DWORCA[1], LAS_DWORCA[3]))
    zab = unary_union(tereny)
    # the plan's plots nothing stands on
    wolne_pole = 0.0; wolne = []; zajete = []
    for i in WOLNE:
        x0, x1, z0, z1 = dzialka(i); p = box(x0, z0, x1, z1); czesc = p.intersection(zab).area / p.area
        if czesc > .3:
            zajete.append(i); r(x0, x1, z0, z1, fc="none", ec="#444", lw=.8, ls=":", zorder=5)
            t((x0 + x1) / 2, z1 + 9 if i != "T16" else z0 - 9, i + " (zajęta)", fontsize=5, color="#333", zorder=6)
            continue
        wolne.append(i); wolne_pole += p.area
        r(x0, x1, z0, z1, fc=KOL["wolne"], ec="#c22", lw=1.3, ls="--", zorder=4)
        b = PLAN[i]; maly = b["w"] < 100
        t(b["x"], b["z"], i + "\nWOLNE" if maly else i + " — WOLNE\n" + b["name"].title(), fontsize=5.4 if maly else 7.5, color="#b01515", weight="bold", zorder=6)
    for m in METRO:
        ax.plot(m["x"], m["z"], "o", ms=5, mfc="#2452b3", mec="white", mew=.8, zorder=7); ax.text(m["x"] + 9, m["z"] + 9, m["id"], fontsize=5.5, color="#2452b3", weight="bold", zorder=7)
    # the blocks between the streets: built / free
    for nazwa, (x0, x1, z0, z1) in ZA_BUDKAMI:
        wolne.append(nazwa.replace("ZA BUDKAMI ", "Z")); wolne_pole += (x1 - x0) * (z1 - z0)
    xs = [0] + X_ROADS + [1200]; zs = [-120] + Z_ROADS + [1000]; razem = 0.0; wolne_kw = 0.0; wiersze = []
    for a in range(len(xs) - 1):
        for b in range(len(zs) - 1):
            x0 = xs[a] + (17 if a > 0 else 0); x1 = xs[a + 1] - (17 if a < len(xs) - 2 else 0)
            z0 = zs[b] + (17 if b > 0 else 0); z1 = zs[b + 1] - (17 if b < len(zs) - 2 else 0)
            if x1 - x0 < 5 or z1 - z0 < 5: continue
            k = box(x0, z0, x1, z1); zaj = k.intersection(zab).area; razem += k.area; wolne_kw += k.area - zaj
            wiersze.append((x0, x1, z0, z1, k.area, zaj))
            if k.area > 30000:
                ax.text(x0 + 6, z0 + 6, "wolne %d%%" % round(100 * (k.area - zaj) / k.area), fontsize=5.5, color="#555", zorder=6, style="italic")
    ax.text(600, 1470, "MIASTO MISTRZÓW — z góry", ha="center", fontsize=17, weight="bold", color="#10202b")
    ax.text(600, 1430, "rysunek z liczb, z których gra buduje rejon (nie zdjęcie z gry) · północ u góry · siatka co 100 m", ha="center", fontsize=7.5, color="#10202b")
    leg = [(KOL["budynek"], "zbudowany budynek"), (KOL["teren"], "teren zbudowanego obiektu (parking, plac, ogród, basen)"), (KOL["skorupa"], "sama bryła z zewnątrz, bez środka"),
           (KOL["wolne"], "WOLNA działka z planu (czerwona ramka)"), (KOL["lad"], "teren bez zabudowy (trawa, drzewa)"), (KOL["ulica"], "ulice"), (KOL["las"], "las (tor kładów, las przy dworcu)"), ("#d9d6cc", "poza rejonem")]
    for n, (kol, opis) in enumerate(leg):
        r(-520, -480, 560 - n * 62, 600 - n * 62, fc=kol, ec="#c22" if "WOLNA" in opis else "#333", lw=1 if "WOLNA" in opis else .5, ls="--" if "WOLNA" in opis else "-", zorder=6)
        ax.text(-465, 580 - n * 62, opis, fontsize=6.2, va="center", color="#10202b", zorder=6)
    ax.text(-520, 40, "W kwartałach między ulicami:\n  razem %.1f ha\n  zabudowane (z terenami) %.1f ha\n  WOLNE %.1f ha (%d%%)\n\nWolne działki planu: %d\n  %s\n  razem %.1f ha" %
            (razem / 1e4, (razem - wolne_kw) / 1e4, wolne_kw / 1e4, round(100 * wolne_kw / razem), len(wolne), ", ".join(wolne[:8]) + ",\n  " + ", ".join(wolne[8:]), wolne_pole / 1e4),
            fontsize=7, va="top", color="#10202b", zorder=6, bbox=dict(fc="white", ec="#888", lw=.5, alpha=.92))
    ax.set_xlim(-560, 1380); ax.set_ylim(-810, 1500); ax.set_aspect("equal")
    ax.set_xticks(range(-500, 1400, 100)); ax.set_yticks(range(-800, 1500, 100)); ax.tick_params(labelsize=4.5, length=2)
    ax.grid(True, color="white", lw=.25, alpha=.5, zorder=0)
    fig.tight_layout(pad=.4); fig.savefig(out); plt.close(fig)
    print("MAPA %s: kwartały %.1f ha, zabudowane %.1f ha, wolne %.1f ha (%d%%); wolne działki planu %d = %.1f ha: %s; zajęte: %s" %
          (out, razem / 1e4, (razem - wolne_kw) / 1e4, wolne_kw / 1e4, round(100 * wolne_kw / razem), len(wolne), wolne_pole / 1e4, " ".join(wolne), " ".join(zajete)))
    for x0, x1, z0, z1, pole, zaj in wiersze:
        if pole > 30000: print("   kwartał x %4d..%4d z %4d..%4d: %.1f ha, wolne %d%%" % (x0, x1, z0, z1, pole / 1e4, round(100 * (pole - zaj) / pole)))
    promenada(str(out).replace(".png", "_promenada.png"))


def promenada(out):
    """the strip between the beach and road Z-70, x 0..1200, z -160..-60 - the kiosks by name, the zones, the car parks and
    the four free plots behind the kiosks"""
    fig, ax = plt.subplots(figsize=(16, 2.6), dpi=150)
    ax.set_facecolor(KOL["lad"])
    def r(x0, x1, z0, z1, **kw): ax.add_patch(Rectangle((x0, z0), x1 - x0, z1 - z0, **kw))
    def t(x, z, s, **kw): ax.text(x, z, s, ha="center", va="center", **kw)
    r(0, 1200, -170, -150, fc=KOL["plaza"], ec="none"); t(375, -160, "PLAŻA", fontsize=8, color="#7a6230")
    r(50, 1150, -150, -120, fc=KOL["prom"], ec="none"); t(1100, -135, "PROMENADA", fontsize=7, color="#5b4a2c")
    r(0, 1200, -80, -60, fc=KOL["ulica"], ec="none"); r(0, 1200, -87, -80, fc="#b9bdbf", ec="none"); t(600, -70, "ULICA Z-70", fontsize=7, color="white", weight="bold")
    for x in X_ROADS: r(x - 10, x + 10, -87, -60, fc=KOL["ulica"], ec="none")
    for x, z in DINING: r(x - DINING_W / 2, x + DINING_W / 2, z - DINING_D / 2, z + DINING_D / 2, fc="#cdb38a", ec="#8a6a3a", lw=.4)
    for k in PAVILIONS:
        r(k["x"] - k["w"] / 2, k["x"] + k["w"] / 2, k["z"] - k["d"] / 2, k["z"] + k["d"] / 2, fc="#8a5a2b", ec="#3b250f", lw=.5)
        t(k["x"], -127.5, k["id"] + "\n" + k["name"].replace(" / ", "/\n"), fontsize=4.3, color="#3b250f")
    for zn, (a, b, w, d) in zip(ZONES, ZONE_RECTS):
        r(a, a + w, b, b + d, fc=KOL["teren"], ec="#2f8f4e", lw=.6); t(a + w / 2, b + d / 2, STREFY.get(zn["id"], zn["id"]), fontsize=4.8, color="#14401f", weight="bold")
    for a, b, w, d in ZONE_PATHS: r(a, a + w, b, b + d, fc=KOL["prom"], ec="none")
    for a, b, w, d in PARKING_RECTS: r(a, a + w, b, b + d, fc=KOL["zajete"], ec="#555", lw=.6); t(a + w / 2, b + d / 2, "PARKING", fontsize=5.5, color="#222", weight="bold")
    for nazwa, (x0, x1, z0, z1) in ZA_BUDKAMI:
        r(x0, x1, z0, z1, fc="white", ec="#c22", lw=1.2, ls="--"); t((x0 + x1) / 2, (z0 + z1) / 2, nazwa + "\nWOLNA %d x %d m" % (round((x1 - x0) * 2.33 / 1.8), round((z1 - z0) * 2.33 / 1.8)), fontsize=5.5, color="#b01515", weight="bold")
    ax.text(600, -42, "PAS ZA PROMENADĄ (między plażą a ulicą Z-70): budki K1-K12, wyspy z kawiarnianymi stolikami, strefy, parkingi i 4 WOLNE działki",
            ha="center", fontsize=8, weight="bold", color="#10202b")
    ax.set_xlim(0, 1200); ax.set_ylim(-172, -34); ax.set_aspect("equal"); ax.set_xticks(range(0, 1201, 100)); ax.set_yticks([]); ax.tick_params(labelsize=5)
    fig.tight_layout(pad=.3); fig.savefig(out); plt.close(fig)
    print("PROMENADA %s: budki %d, wyspy %d, strefy %d, parkingi %d, wolne działki za budkami %d" % (out, len(PAVILIONS), len(DINING), len(ZONES), len(PARKING_RECTS), len(ZA_BUDKAMI)))


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "mapa_miasta.png")
