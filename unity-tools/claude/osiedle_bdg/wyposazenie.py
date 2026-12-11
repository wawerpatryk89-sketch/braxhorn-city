"""MIASTO R1 — osiedle bydgoskie: wyposażenie ulic z prawdziwych położeń OpenStreetMap (ODbL), pobranych 23.11.2026
(api.openstreetmap.org/api/0.6/map, wycinek ±200 m wokół 32a → dane/osiedle_osm_map.xml).

Z mapy: przejścia dla pieszych (highway=crossing, pasy wycinane z asfaltu w teren.py), sygnalizacje (traffic_signals),
przystanki (stop_position, wiata po stronie jezdni, na której stoi punkt), szlabany (lift_gate), ławki, paczkomaty,
kontenery do segregacji (recycling), hydranty, płoty (barrier=fence) i żywopłoty (barrier=hedge).
Wygląd ze zdjęć właściciela: szlaban — pomarańczowa skrzynka i biało-czerwone ramię (IMG_1631), wiata — granatowa rama,
szkło, ławka (IMG_1670–1675), płot szpitala — rdzawoczerwony z prętów 1,6 m (IMG_1673, IMG_1675), latarnie główne —
betonowe słupy ~10 m z wysięgnikiem (IMG_1669–1670), osiedlowe — stalowe ~6 m (IMG_1427), młode drzewka przy głównej
ulicy z trzema palikami (IMG_1669, IMG_1671). Prawdziwych szyldów i marek nie przenosimy (ZASADY 7.4).
"""
import json
import math
import random
import xml.etree.ElementTree as ET
from pathlib import Path

import numpy as np
from shapely.ops import unary_union
from shapely.geometry import LineString, Point, Polygon

from kit import Siatka, UP, nrm

DANE = Path(__file__).resolve().parent / "dane"
X3 = lambda x, y, z: np.array([x, y, z], float)
PRZED = []        # 30.11 (o133–o141): (nazwa, f(S)) — ogrodzenia przed klatkami bloków 32–40 ze zdjęć; wypełnia osiedle.bloki


def rzut():
    return json.loads((DANE / "osiedle_rzut.json").read_text())


def osm():
    """Punkty i linie z wyciągu OSM w metrach osiedla (x wschód, z północ)."""
    R = rzut(); lat0, lon0, MLAT, MLON = R["lat0"], R["lon0"], R["MLAT"], R["MLON"]
    r = ET.parse(DANE / "osiedle_osm_map.xml").getroot()
    nd = {}; pkt = []
    for n in r.iter("node"):
        p = ((float(n.get("lon")) - lon0) * MLON, (float(n.get("lat")) - lat0) * MLAT); nd[n.get("id")] = p
        t = {g.get("k"): g.get("v") for g in n.iter("tag")}
        if t: pkt.append((p, t))
    linie = []
    for w in r.iter("way"):
        t = {g.get("k"): g.get("v") for g in w.iter("tag")}
        if t.get("barrier") in ("fence", "hedge", "wall", "bollard"):
            linie.append(([nd[x.get("ref")] for x in w.iter("nd") if x.get("ref") in nd], t))
    # 30.11: rozszerzenie zachodnie (do Kurpińskiego) — punkty i ogrodzenia nowe względem głównego wyciągu
    zp = DANE / "osiedle_osm_map_zachod.xml"
    if zp.exists():
        stare = set(nd); rz = ET.parse(zp).getroot()
        for n in rz.iter("node"):
            p = ((float(n.get("lon")) - lon0) * MLON, (float(n.get("lat")) - lat0) * MLAT)
            t = {g.get("k"): g.get("v") for g in n.iter("tag")}
            if t and n.get("id") not in stare: pkt.append((p, t))
            nd.setdefault(n.get("id"), p)
        for w in rz.iter("way"):
            t = {g.get("k"): g.get("v") for g in w.iter("tag")}
            if t.get("barrier") in ("fence", "hedge", "wall", "bollard"):
                linie.append(([nd[x.get("ref")] for x in w.iter("nd") if x.get("ref") in nd], t))
    return pkt, linie


def droga_przy(p, ulice, maks=12.0, klasy=None):
    """Najbliższa oś jezdni: (odległość, punkt na osi, styczna, klasa, LineString)."""
    P = Point(*p); best = None
    for u in ulice:
        if len(u["linia"]) < 2 or (klasy and u["klasa"] not in klasy): continue
        L = LineString(u["linia"]); s = L.project(P); q = L.interpolate(s)
        dd = P.distance(q)
        if dd > maks or (best and dd >= best[0]): continue
        a = L.interpolate(max(0, s - 1.0)); b = L.interpolate(min(L.length, s + 1.0))
        t = nrm([b.x - a.x, 0, b.y - a.y])
        best = (dd, np.array([q.x, q.y]), t, u["klasa"], L)
    return best


def zebry(pkt, ulice, szer):
    """Przejścia „zebra” (P-10): pasy 0,5 m co 1,0 m, długości 4 m (główna) / 3 m (osiedlowe), wzdłuż osi jezdni."""
    from shapely.geometry import Polygon
    out = []
    for (p, t) in pkt:
        if t.get("highway") != "crossing" and t.get("crossing") not in ("zebra", "marked", "uncontrolled", "traffic_signals"): continue
        dr = droga_przy(p, ulice, 4.0, tuple(szer))
        if not dr: continue
        _, q, tt, kl, _L = dr
        a = np.array([tt[0], tt[2]]); n = np.array([-a[1], a[0]]); W = szer[kl]; dl = 4.0 if kl in ("primary", "secondary", "tertiary") else 3.0
        W = next((u["szer"] for u in ulice if u.get("szer") and len(u["linia"]) > 1 and LineString(u["linia"]).distance(Point(*p)) < 4.5), W)   # odcinek poszerzony
        k = -W / 2 + .35
        while k + .5 <= W / 2 - .2:
            c = q + n * (k + .25)
            out.append(Polygon([tuple(c - a * dl / 2 - n * .25), tuple(c + a * dl / 2 - n * .25), tuple(c + a * dl / 2 + n * .25), tuple(c - a * dl / 2 + n * .25)]))
            k += 1.0
    return out


WIATY = []
WIATA_PRZESUN = []      # [(punkt OSM (x, z), nowe miejsce (x, z), kierunek od jezdni (x, z))] — wypełnia osiedle.py
PLOTY = []


def zbuduj(d, G, szer, okno, drzewa, latarnie):
    """Siatka wyposażenia + lista nazw (opis). G = geometria terenu z teren.zbuduj (jezdnie, chodniki, budynki)."""
    S = Siatka(); R = random.Random(23); opis = {}
    pkt, linie = osm()
    WIATY.clear(); PLOTY.clear()
    pkt = sorted(pkt, key=lambda pt: 0 if pt[1].get("highway") == "bus_stop" else 1)    # perony przed punktami zatrzymania
    W = lambda p: okno.buffer(-1).contains(Point(*p))
    ulice = d["ulice"]

    def ile(k): opis[k] = opis.get(k, 0) + 1

    def ustaw(p, dr):
        """Układ lokalny: o na ziemi w p, t wzdłuż jezdni, n od jezdni (w stronę chodnika)."""
        _, q, tt, _, _ = dr
        n = nrm(np.array([p[0] - q[0], 0, p[1] - q[1]]))
        if np.linalg.norm([p[0] - q[0], p[1] - q[1]]) < .3: n = np.array([-tt[2], 0, tt[0]])
        return X3(p[0], .12, p[1]), tt, n

    zajete = G["bud"].buffer(.3)                  # budynki, podjazd SOR itp. (teren je omija) — nic tam nie stawiamy
    for (p, t) in pkt:
        if zajete.contains(Point(*p)): continue
        if not W(p): continue
        hw, am, ba = t.get("highway"), t.get("amenity"), t.get("barrier")
        if hw == "traffic_signals":
            dr = droga_przy(p, ulice, 15)
            if not dr: continue
            _, q, tt, kl, _ = dr
            for strona in (1, -1):        # sygnalizator po obu stronach jezdni, na krawędzi chodnika
                n = np.array([-tt[2], 0, tt[0]]) * strona
                o = X3(q[0], .12, q[1]) + n * (szer.get(kl, 6) / 2 + .6)
                sygnalizator(S, o, tt * strona, -n); ile("sygnalizacje")
        elif t.get("public_transport") == "stop_position" or (hw == "bus_stop" and t.get("shelter") == "yes"):
            dr = droga_przy(p, ulice, 10, ("primary", "secondary", "tertiary"))
            if not dr: continue
            _, q, tt, kl, _ = dr
            n = nrm(np.array([p[0] - q[0], 0, p[1] - q[1]]))
            if np.linalg.norm([p[0] - q[0], p[1] - q[1]]) < .5: continue      # punkt na osi jezdni (stop_position) — strona niepewna
            o = X3(q[0], .12, q[1]) + n * (szer.get(kl, 7) / 2 + 2.4)
            for (pp_, oo_, nn_) in WIATA_PRZESUN:           # wiata w miejscu ze zdjęcia właściciela zamiast przy krawężniku z OSM
                if np.linalg.norm([p[0] - pp_[0], p[1] - pp_[1]]) < 1.5: o = X3(oo_[0], .12, oo_[1]); n = nrm(np.array([nn_[0], 0, nn_[1]]))
            # 24.11 00:50 właściciel: przystanek po jednej i po drugiej stronie — jedna wiata na stronę (OSM ma peron
            # i punkt zatrzymania dla tej samej strony; peron ma pierwszeństwo, bo pętla bierze go wcześniej)
            if any(np.linalg.norm(o - e) < 35 and float(np.dot(n, en)) > .5 for (e, en) in WIATY): continue
            WIATY.append((o, n))
            wiata(S, o, tt, n, t.get("name") or ""); ile("przystanki")
        elif ba == "lift_gate":
            dr = droga_przy(p, ulice, 8)
            if not dr: continue
            _, q, tt, kl, _ = dr
            n = np.array([-tt[2], 0, tt[0]]); w = szer.get(kl, 4.6)
            szlaban(S, X3(q[0], .12, q[1]) - n * (w / 2 + .45), n, tt, w + .3); ile("szlabany")
        elif am == "bench":
            dr = droga_przy(p, ulice + [], 25)
            tt = dr[2] if dr else np.array([1., 0, 0])
            lawka(S, X3(p[0], .12, p[1]), tt, np.array([-tt[2], 0, tt[0]])); ile("lawki")
        elif am == "parcel_locker":
            # 25.11 (IMG_2140): paczkomat przy markecie stoi pod podcieniem bocznym — model w ogolny.market_bok_zach
            if any("Leclerc" in (b_.get("nazwa") or "") and b_["poly"].distance(Point(*p)) < 10 for b_ in d["budynki"]): continue
            dr = droga_przy(p, ulice, 30); tt = dr[2] if dr else np.array([1., 0, 0])
            paczkomat(S, X3(p[0], .12, p[1]), tt); ile("paczkomaty")
        elif am == "recycling":
            dr = droga_przy(p, ulice, 30); tt = dr[2] if dr else np.array([1., 0, 0])
            kontenery(S, X3(p[0], .12, p[1]), tt); ile("kontenery")
        elif t.get("emergency") == "fire_hydrant":
            ile("hydranty_pominiete")                 # 25.11, 15:27 właściciel: „hydranty […] w ogóle nie chcę ich widzieć”
    # 25.11 (właściciel, zdjęcia 15:15–15:16: „drogi pozamykane jakimiś płotami”, płot po chodniku): płoty i mury z mapy
    # przecięte wszędzie, gdzie przechodzą przez jezdnię, parking albo chodnik (+0,4 m) — w tych miejscach przejście
    przejscia = unary_union([G["JEZ"], G["PARK"], G["CHOD"]]).buffer(.4)
    for (pts, t) in linie:
        # 25.11, 15:21/15:23: „w ogóle nie ma być tego” — bez żywopłotów; 15:46: „masz zamienić na coś normalnego, jakiś płot”
        # → w miejscu żywopłotu z mapy płot z prętów (ten sam co przy szpitalu), przecięty na każdym przejściu
        if t.get("barrier") == "hedge": ile("zywoploty_na_plot")
        L = LineString(pts).intersection(okno).difference(zajete)
        if t.get("barrier") in ("fence", "wall", "hedge", None) or t.get("barrier") not in ("bollard", "kerb"):
            L = L.difference(przejscia)
        if L.is_empty: continue
        geoms = [L] if L.geom_type == "LineString" else [g for g in getattr(L, "geoms", []) if g.geom_type == "LineString"]
        geoms = [g for g in geoms if g.length >= .6]     # resztki po wycięciu przejść
        for g in geoms:
            if t.get("barrier") == "bollard": slupki(S, g); ile("slupki")
            elif t.get("barrier") in ("kerb",): continue
            elif t.get("barrier") == "wall":                         # 24.11 01:14: mur to mur — z cegły, nie płot z prętów
                h = float(t.get("height", "1.6").split()[0]) if str(t.get("height", "1.6")).split()[0].replace(".", "").isdigit() else 1.6
                mur(S, list(g.coords), h, R.choice(("c_czerwona", "c_mieszana", "c_stara")), .12); ile("mury")
            else: plot(S, list(g.coords)); ile("ploty"); PLOTY.append(g)
    # 25.11 (właściciel 15:44: „teren szpitala nieogrodzony […] było na filmie, na zdjęciach”; Street View Skłodowskiej 9:
    # płot z prętów, rdzawoczerwony): płot po obwodzie terenu szpitala z mapy, z przerwą na każdej jezdni, parkingu
    # i chodniku (wjazdy, wejścia), bez dublowania płotów z mapy i bez wchodzenia na budynki
    from shapely.ops import unary_union as _uu
    juz = _uu(PLOTY).buffer(1.5) if PLOTY else Polygon()
    for tr in d["tereny"]:
        if tr["rodzaj"] != "hospital" or len(tr["linia"]) < 3: continue
        try: obw = LineString(list(Polygon(tr["linia"]).buffer(0).exterior.coords))
        except Exception: continue
        Lh = obw.intersection(okno).difference(zajete).difference(przejscia).difference(juz)
        geoms = [Lh] if Lh.geom_type == "LineString" else [g for g in getattr(Lh, "geoms", []) if g.geom_type == "LineString"]
        for g in geoms:
            if g.length < 2.0: continue
            plot(S, list(g.coords)); ile("ploty_szpital")
    okolice_32(S, d, G, ile)
    for (nazwa, f) in PRZED: f(S); ile(nazwa)          # 30.11: płoty, bramy, furtki, murki przed klatkami bloków 32–40 (osiedle.py)
    latarnie = [q for q in latarnie if not zajete.contains(Point(q[0], q[1]))]
    for (x, z, typ) in latarnie:
        dr = droga_przy((x, z), ulice, 20)
        tt = dr[2] if dr else np.array([1., 0, 0])
        n = nrm(np.array([dr[1][0] - x, 0, dr[1][1] - z])) if dr else np.array([0., 0, 1])
        latarnia(S, X3(x, .12, z), n, typ == "ulica"); ile("latarnie")
    for (x, z, typ) in drzewa:
        if typ == "mlode": paliki(S, X3(x, .08, z)); ile("paliki")
    import zaulek
    zaulek.wyposaz(S); opis["bale_luzycka"] = len(zaulek.BALE); opis["beczka_luzycka"] = 1
    return S, opis


# ---------------- elementy ----------------
def B(S, g, m, o, ex, ez, sx, sy, sz, bez=()):
    """Skrzynka: o = środek podstawy, ex wzdłuż, ez w głąb (oba poziome)."""
    ex, ez = nrm(ex), nrm(ez)
    c = o - ex * sx / 2 - ez * sz / 2
    S.box(g, m, c, ex, UP, ez, sx, sy, sz, bez=bez)


def sygnalizator(S, o, t, n):
    g = "wyposazenie"
    S.rura(g, "sygnal_szary", o, o + UP * 3.2, .055, seg=8)
    h = o + UP * 2.2 + n * .12
    B(S, g, "sygnal_czarny", h, t, n, .32, .95, .22)
    B(S, g, "sygnal_czarny", h - n * .005 + UP * -.02, t, n, .52, 1.0, .02)                 # tarcza tła (z tyłu)
    for k, m in enumerate(("swiatlo_czerwone", "swiatlo_zolte", "swiatlo_zielone")):
        B(S, g, m, h + UP * (.72 - k * .28) + n * .12, t, n, .2, .2, .03)


def plyty_wiat():
    """Obrysy płyt pod wiatami (te same wymiary co w wiata()) — maska trawy 3D je omija."""
    from shapely.geometry import Polygon as _P
    from shapely.ops import unary_union as _u
    L, G = 4.6, 1.5; out = []
    for (o, n) in WIATY:
        n = nrm(n); t = np.array([-n[2], 0., n[0]])
        c = [o - t * (L / 2 + .5) - n * .3, o + t * (L / 2 + .5) - n * .3, o + t * (L / 2 + .5) + n * (G + .4), o - t * (L / 2 + .5) + n * (G + .4)]
        out.append(_P([(float(q[0]), float(q[2])) for q in c]).buffer(.3))
    return _u(out) if out else _P()


def wiata(S, o, t, n, nazwa=""):
    """Wiata przystankowa 4,6 x 1,5 x 2,5 m: granatowa rama, szkło z tyłu i z boków, dach, ławka (IMG_1670, IMG_1672).
    24.11: tablica z nazwą przystanku na czole dachu, rozkład jazdy na bocznej szybie, słupek ze znakiem D-15 przy krawężniku
    (znak przodem do nadjeżdżających — ruch prawostronny)."""
    import paleta
    g = "wyposazenie"; L, G, H = 4.6, 1.5, 2.5
    t = nrm(t); n = nrm(n)
    # utwardzenie pod wiatą (zdjęcia: wiata stoi na kostce, nie na trawie) — płyta 4 cm nad chodnikiem, krawędź z granitu
    S.box(g, "kostka", o - t * (L / 2 + .5) - n * .3 + UP * -.12, t, UP, n, L + 1.0, .16, G + .7)
    k = paleta.PRZYSTANKI.index(nazwa) if nazwa in paleta.PRZYSTANKI else len(paleta.PRZYSTANKI) - 1
    a0 = o + UP * (H - .05) - n * .185                                    # tablica z nazwą: czoło dachu od jezdni (≥ 2 cm przed nim)
    S.quad(g, "tabl_przyst_%d" % k, a0 - t * 1.6, a0 + t * 1.6, a0 + t * 1.6 + UP * .26, a0 - t * 1.6 + UP * .26, uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], kier=-n)
    r0 = o + t * (L / 2 - .035) + n * .25 + UP * .9                        # rozkład jazdy na bocznej szybie (od środka, ≥ 2 cm od niej)
    S.quad(g, "rozklad", r0, r0 + n * .55, r0 + n * .55 + UP * .75, r0 + UP * .75, uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], kier=-t)
    d_ = np.array([-n[2], 0., n[0]])                                     # kierunek jazdy pasa przy wiacie (prawostronny)
    # 25.11 (15:43: „znak na środku kostki”): słupek 35 cm od krawężnika (wiata stoi 2,4 m od krawędzi jezdni)
    sp = o - n * 2.05 + d_ * (L / 2 + 1.2)
    S.rura(g, "stal_ocynk", sp, sp + UP * 2.75, .03, seg=6)
    z0 = sp + UP * 2.15 - d_ * .04
    S.quad(g, "znak_d15", z0 - n * .3, z0 + n * .3, z0 + n * .3 + UP * .6, z0 - n * .3 + UP * .6, uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], kier=-d_)
    S.quad(g, "stal_ocynk", z0 - n * .3 + d_ * .01, z0 + n * .3 + d_ * .01, z0 + n * .3 + d_ * .01 + UP * .6, z0 - n * .3 + d_ * .01 + UP * .6, kier=d_)
    back = o + n * G
    for a in (-L / 2, L / 2):
        for b in (0, G):
            S.rura(g, "wiata_rama", o + t * a + n * b, o + t * a + n * b + UP * H, .05, seg=6)
    B(S, g, "wiata_rama", o + n * (G / 2) + UP * H, t, n, L + .3, .12, G + .3)
    B(S, g, "szyba_wiata", back - n * .02 + UP * .15, t, n, L - .1, 2.1, .02)
    for a in (-L / 2, L / 2):
        B(S, g, "szyba_wiata", o + t * a + n * (G / 2 + .2) + UP * .15, n, t, G - .4, 2.1, .02)
    B(S, g, "wiata_rama", back - n * .3 + UP * .45, t, n, L * .7, .05, .38)
    for a in (-L * .3, L * .3):
        B(S, g, "wiata_rama", back - n * .3 + UP * 0, t, n, .05, .45, .05)


def szlaban(S, o, kier, t, dl):
    """Słupek-skrzynka pomarańczowy, ramię biało-czerwone przez jezdnię (IMG_1631)."""
    g = "wyposazenie"
    B(S, g, "szlaban_pomarancz", o, kier, t, .32, 1.05, .32)
    a0 = o + UP * .9 + t * .2
    seg = .5; k = 0; x = .1
    while x < dl:
        B(S, g, "szlaban_czerwony" if k % 2 == 0 else "szlaban_bialy", a0 + kier * (x + min(seg, dl - x) / 2), kier, t, min(seg, dl - x), .07, .06)
        x += seg; k += 1
    S.rura(g, "stal", o + kier * dl + UP * 0, o + kier * dl + UP * .85, .03, seg=6)


def lawka(S, o, t, n):
    g = "wyposazenie"
    for a in (-.7, .7):
        B(S, g, "beton_lawka", o + t * a, t, n, .12, .42, .45)
    for k in range(3):
        B(S, g, "lawka_drewno", o + UP * .42 + n * (-.15 + k * .15), t, n, 1.8, .04, .12)
    for k in range(2):
        B(S, g, "lawka_drewno", o + UP * (.62 + k * .16) + n * .25, t, n, 1.8, .12, .035)


def paczkomat(S, o, t):
    """Paczkomat wg wzoru właściciela (25.11 18:52, IMG_2162): biała szafa 3,4 × 1,95 × 0,6 m, skrytki w kolumnach
    o różnych wysokościach (małe, średnie, duże) z cienkimi szczelinami, czarny gzyms u góry, czarny cokół na nóżkach,
    moduł z czarnym terminalem (ekran + czytnik) w drugiej kolumnie, gładkie pole w prawym górnym rogu (bez logo sieci).
    Front od strony −n."""
    g = "wyposazenie"; n = np.array([-t[2], 0, t[0]]); Lp, Hp, Dp, Y0 = 3.4, 1.95, .6, .14
    B(S, g, "paczkomat_bok", o + UP * .02, t, n, Lp - .1, Y0 - .02, Dp - .1)              # cokół
    for s_ in (-1, 1):
        for v in (-1, 1):
            B(S, g, "paczkomat_bok", o + t * s_ * (Lp / 2 - .12) + n * v * (Dp / 2 - .1), t, n, .06, .03, .06)   # nóżki
    B(S, g, "paczkomat", o + UP * Y0, t, n, Lp, Hp - Y0, Dp)
    B(S, g, "paczkomat_bok", o + UP * Hp, t, n, Lp + .06, .12, Dp + .08)                 # czarny gzyms
    f = o - n * (Dp / 2 + .004); kol = 8; w = Lp / kol; h0 = Hp - Y0 - .04
    uklad = ([.18] * 5 + [.36] * 2 + [.18] * 2, [.25, .25, .3, .26, .7], [.18] * 9, [.36, .18, .18, .36, .36, .36],
             [.36, .36, .36, .36, .36], [.18] * 4 + [.36] * 3 + [.18], [.55, .27, .27, .27, .3], [.36] * 2 + [.18] * 6)
    for i in range(kol):
        u0 = -Lp / 2 + i * w
        B(S, g, "paczkomat_szczelina", f + t * u0 + UP * Y0, t, n, .012, h0, .003)
        hs = list(uklad[i]); sc = h0 / sum(hs); y = Y0 + .02
        for j, hh in enumerate(hs):
            hh *= sc
            if i == 2 and .85 < y + hh / 2 < 1.55: pass                # pod terminalem bez uchwytów
            elif not (i == kol - 1 and j == 0):
                B(S, g, "paczkomat_szczelina", f + t * (u0 + w * .82) + UP * (y + hh / 2 - .03), t, n, .015, .06, .006)
            B(S, g, "paczkomat_szczelina", f + t * (u0 + w / 2) + UP * y, t, n, w, .01, .003)
            y += hh
    B(S, g, "paczkomat_szczelina", f + t * (Lp / 2) + UP * Y0, t, n, .012, h0, .003)
    c = f + t * (-Lp / 2 + 2.5 * w) - n * .006                       # terminal: czarna rama 0,5 m, ekran, czytnik (jak wzór)
    B(S, g, "paczkomat_bok", c + UP * .92, t, n, w * .9, .55, .012)
    B(S, g, "paczkomat_ekran", c + UP * 1.12 - n * .008, t, n, w * .62, .3, .006)
    B(S, g, "paczkomat_szczelina", c + UP * .98 - n * .008, t, n, w * .4, .08, .006)

def kontenery(S, o, t):
    g = "wyposazenie"; n = np.array([-t[2], 0, t[0]])
    for k, m in enumerate(("kontener_zielony", "kontener_zolty", "kontener_niebieski")):
        B(S, g, m, o + t * (k - 1) * 1.7, t, n, 1.5, 1.6, 1.5)
        B(S, g, m, o + t * (k - 1) * 1.7 + UP * 1.6, t, n, 1.3, .12, 1.3)


def hydrant(S, o):
    g = "wyposazenie"
    S.rura(g, "hydrant", o, o + UP * .75, .09, seg=8)
    S.rura(g, "hydrant", o + UP * .75, o + UP * .85, .06, seg=8)
    S.rura(g, "hydrant", o + UP * .45 + np.array([-.16, 0, 0]), o + UP * .45 + np.array([.16, 0, 0]), .04, seg=6)


def mur(S, pts, H, mat, y0=.1, g="wyposazenie", gr=.3):
    """Mur ogrodzeniowy (24.11 01:14 właściciel: „każdy mur ma mieć teksturę, cegłę”): ściana z cegły grubości 0,3 m na
    fundamencie, filary 0,45 × 0,45 m co ok. 3,5 m wyższe o 15 cm, czapa z betonu 5 cm szersza z obu stron. Wszystkie
    płaszczyzny przesunięte ≥ 2 cm (bez migotania): filar wystaje 7,5 cm z lica, czapa 5 cm."""
    pierwszy = True
    zamk = len(pts) > 2 and np.hypot(pts[0][0] - pts[-1][0], pts[0][1] - pts[-1][1]) < .05
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        a = np.array([x0, y0, z0]); b = np.array([x1, y0, z1]); L = float(np.linalg.norm(b - a))
        if L < .2: continue
        t = (b - a) / L; n = np.array([-t[2], 0., t[0]])
        S.box(g, mat, a - n * gr / 2 + UP * -.15, t, UP, n, L, H + .15, gr)
        S.box(g, "cokol4", a - n * (gr / 2 + .05) - t * .02 + UP * H, t, UP, n, L + .04, .07, gr + .1)
        m = max(1, int(round(L / 3.5)))
        for k in range(0 if (pierwszy and not zamk) else 1, m + 1):     # filar na styku odcinków tylko raz
            c = a + t * (L * k / m)
            S.box(g, mat, c - t * .225 - n * .225 + UP * -.15, t, UP, n, .45, H + .3, .45)
            S.box(g, "cokol4", c - t * .26 - n * .26 + UP * (H + .15), t, UP, n, .52, .06, .52)
        pierwszy = False


def plot(S, pts):
    """Płot z prętów 1,6 m (rdzawoczerwony jak przy szpitalu): słupki co 2,5 m, wypełnienie z tekstury prętów (alfa)."""
    g = "wyposazenie"; H = 1.6
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        a, b = X3(x0, .1, z0), X3(x1, .1, z1); L = float(np.linalg.norm(b - a))
        if L < .2: continue
        t = (b - a) / L; n = np.array([-t[2], 0, t[0]])
        for s in np.arange(0, L, 2.5):
            S.rura(g, "plot_rama", a + t * s, a + t * s + UP * H, .03, seg=6)
        for y in (.12, H - .05):
            S.rura(g, "plot_rama", a + UP * y, b + UP * y, .02, seg=6)
        S.quad(g, "plot_prety", a + UP * .1, b + UP * .1, b + UP * H, a + UP * H, t=t, kier=n)
        S.quad(g, "plot_prety", b + UP * .1, a + UP * .1, a + UP * H, b + UP * H, t=-t, kier=-n)


def zywoplot(S, pts, R):
    """Żywopłot strzyżony (IMG_1631, IMG_1637) — bez klocków (właściciel 23.11, 18:11): ciemny rdzeń o zaokrąglonym przekroju
    (cofnięty 0,15 m) obłożony kartami gałązek liści (atlas drzewo_klaster/galazki.png, te same gałązki co korony drzew),
    karty prawie styczne do powierzchni, nachodzące na siebie, nachylone losowo — nierówna, liściasta sylwetka.
    ~30 kart na metr (60 trójkątów) + rdzeń ~24 trójkąty/m."""
    g = "zielen"
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        a, b = X3(x0, .08, z0), X3(x1, .08, z1); L = float(np.linalg.norm(b - a))
        if L < .3: continue
        t = (b - a) / L; n = np.array([-t[2], 0, t[0]])
        h = R.uniform(1.0, 1.3); w = R.uniform(.8, 1.0); hw = w / 2 - .15; hr = h - .15; r = .22
        prof = [(-hw, 0), (-hw, hr - r), (-hw + r * .29, hr - r * .29), (-hw + r, hr), (hw - r, hr), (hw - r * .29, hr - r * .29), (hw, hr - r), (hw, 0)]
        P = lambda s_, u, v: a + t * s_ + n * u + UP * v
        for (u0, v0), (u1, v1) in zip(prof, prof[1:]):          # rdzeń: wytłoczony profil, normalne na zewnątrz
            nn = nrm(n * (v1 - v0) * -1 + UP * (u1 - u0)) if True else None
            q = [P(-.05, u0, v0), P(L + .05, u0, v0), P(L + .05, u1, v1), P(-.05, u1, v1)]
            S.quad(g, "zywoplot", *q, kier=nrm(n * ((u0 + u1) / 2) + UP * ((v0 + v1) / 2 - hr * .4)))
        for kon, sgn in ((0.0, -1), (L, 1)):                     # czoła rdzenia
            pts_ = [P(kon, u, v) for (u, v) in prof]
            for k in range(1, len(pts_) - 1):
                tri = [pts_[0], pts_[k], pts_[k + 1]]
                if np.dot(np.cross(tri[1] - tri[0], tri[2] - tri[0]), t * sgn) < 0: tri = [tri[0], tri[2], tri[1]]
                S.tri_list(g, "zywoplot", tri, t * sgn, n, [(q[0], q[1]) for q in tri], None, [0, 1, 2])
        # karty gałązek: boki (3 poziomy), góra (2 rzędy), co ~0,3 m wzdłuż
        miejsca = [(-1, .18 + k * (hr - .25) / 2.6) for k in range(3)] + [(1, .18 + k * (hr - .25) / 2.6) for k in range(3)] + [(0, -.45), (0, .45)]
        s_ = R.uniform(0, .15)
        while s_ < L:
            for (strona, par) in miejsca:
                if strona == 0:
                    pos = P(s_ + R.uniform(-.1, .1), par * hw * .9, hr + .02); out = nrm(UP * 1.0 + n * par * .6)
                else:
                    pos = P(s_ + R.uniform(-.1, .1), strona * (hw + .02), par + R.uniform(-.08, .08)); out = nrm(n * strona + UP * .25)
                nk = nrm(out + np.array([R.uniform(-.35, .35), R.uniform(-.1, .3), R.uniform(-.35, .35)]))
                gora = nrm(np.cross(nk, np.cross(UP * .8 + out * .6 + t * R.uniform(-.5, .5), nk)))
                bok = nrm(np.cross(gora, nk)); sz = R.uniform(.55, .78)
                c0 = pos + nk * R.uniform(.0, .08) - gora * sz * .35
                k = R.randrange(4); cu, cv = (k % 2) * .5, (k // 2) * .5
                q = [c0 - bok * sz / 2, c0 + bok * sz / 2, c0 + bok * sz / 2 + gora * sz, c0 - bok * sz / 2 + gora * sz]
                idx = [0, 1, 2, 0, 2, 3] if np.dot(np.cross(q[1] - q[0], q[3] - q[0]), nk) > 0 else [0, 2, 1, 0, 3, 2]
                S.tri_list(g, "zywoplot_galazki", q, nrm(nk + out), bok, [(cu, cv), (cu + .5, cv), (cu + .5, cv + .5), (cu, cv + .5)], None, idx)
            s_ += R.uniform(.26, .34)
        for kon, sgn in ((-.02, -1), (L + .02, 1)):             # czoła też z gałązek (bez widocznego rdzenia)
            for (u_, v_) in ((-hw * .5, .3), (hw * .5, .3), (-hw * .5, hr * .7), (hw * .5, hr * .7), (0, hr * .45)):
                pos = P(kon, u_, v_); out = nrm(t * sgn + UP * .2)
                nk = nrm(out + np.array([R.uniform(-.3, .3), R.uniform(-.1, .2), R.uniform(-.3, .3)]))
                gora = nrm(np.cross(nk, np.cross(UP, nk))); bok = nrm(np.cross(gora, nk)); sz = R.uniform(.5, .7)
                c0 = pos + nk * .04 - gora * sz * .4
                k = R.randrange(4); cu, cv = (k % 2) * .5, (k // 2) * .5
                q = [c0 - bok * sz / 2, c0 + bok * sz / 2, c0 + bok * sz / 2 + gora * sz, c0 - bok * sz / 2 + gora * sz]
                idx = [0, 1, 2, 0, 2, 3] if np.dot(np.cross(q[1] - q[0], q[3] - q[0]), nk) > 0 else [0, 2, 1, 0, 3, 2]
                S.tri_list(g, "zywoplot_galazki", q, nrm(nk + out), bok, [(cu, cv), (cu + .5, cv), (cu + .5, cv + .5), (cu, cv + .5)], None, idx)


def slupki(S, ln, krok=1.3):
    """Słupki blokujące biało-czerwone (U-12c) wzdłuż linii OSM barrier=bollard (IMG_1758–1761): 0,9 m, dwa czerwone pasy."""
    g = "wyposazenie"; s_ = .3
    while s_ < ln.length:
        p = ln.interpolate(s_); o = X3(p.x, .12, p.y)
        S.rura(g, "slupek_bialy", o, o + UP * .9, .05, seg=8)
        for v in (.5, .74): S.rura(g, "slupek_czerwony", o + UP * v, o + UP * (v + .12), .053, seg=8)
        s_ += krok


def slupek_czarny(S, o):
    """Czarny słupek przy krawężniku (o150, o151: róg Skłodowskiej i Łużyckiej): stalowa rura 1 m z głowicą."""
    g = "wyposazenie"
    S.rura(g, "r14_kute", o, o + UP * .95, .045, seg=8)
    S.rura(g, "r14_kute", o + UP * .95, o + UP * 1.02, .06, seg=8, kapsle=True)
    S.quad(g, "r14_kute", o + UP * 1.02 + X3(-.06, 0, -.06), o + UP * 1.02 + X3(.06, 0, -.06), o + UP * 1.02 + X3(.06, 0, .06), o + UP * 1.02 + X3(-.06, 0, .06), kier=UP)


def sygnalizator_pieszy(S, o, t, n):
    """Sygnalizator dla pieszych (o150, o152): szary słup 3,3 m, żółta skrzynka przycisku, czarna głowica z dwiema komorami
    (czerwona u góry, zielona na dole) z daszkami, zwrócona przez jezdnię (n); z tyłu szara skrzynka sterownika."""
    g = "wyposazenie"
    S.rura(g, "sygnal_szary", o, o + UP * 3.3, .06, seg=8)
    B(S, g, "slupek_zolty", o + UP * 1.05 + n * .1, t, n, .14, .22, .1)
    h = o + UP * 2.25 + n * .16
    B(S, g, "sygnal_czarny", h, t, n, .3, .68, .2)
    for k, m in enumerate(("swiatlo_czerwone", "swiatlo_zielone")):
        c = h + UP * (.38 - k * .32) + n * .1
        B(S, g, m, c + UP * .02, t, n, .2, .2, .02)
        S.box(g, "sygnal_czarny", c + UP * .25 - t * .13 + n * .0, t, UP, n, .26, .02, .2)                 # daszek komory
    B(S, g, "sygnal_szary", o + UP * 2.0 - n * .2, t, n, .34, .5, .22)


def latarnia(S, o, ku_jezdni, glowna):
    """Główna: betonowy słup 10 m, wysięgnik 1,8 m, oprawa (IMG_1669–1670). Osiedlowa: stalowy słup 6 m, krótki wysięgnik."""
    g = "wyposazenie"
    H, r0, r1, wys, mat = (10.0, .13, .08, 1.8, "latarnia_beton") if glowna else (6.0, .07, .05, .6, "latarnia_stal")
    S.rura(g, mat, o, o + UP * H * .5, r0, seg=8)
    S.rura(g, mat, o + UP * H * .5, o + UP * H, r1, seg=8)
    k = nrm(ku_jezdni); top = o + UP * H
    S.rura(g, "latarnia_stal", top - UP * .3, top + k * wys, .04, seg=6)
    B(S, g, "oprawa", top + k * (wys + .25) - UP * .05, k, np.array([-k[2], 0, k[0]]), .65, .14, .28)


def paliki(S, o):
    """Trzy paliki z poprzeczkami przy młodym drzewku (IMG_1669, IMG_1671)."""
    g = "zielen"
    for k in range(3):
        f = 2 * math.pi * k / 3
        p = o + np.array([math.cos(f) * .45, 0, math.sin(f) * .45])
        S.rura(g, "palik", p, p + UP * 1.8, .035, seg=5)
    for k in range(3):
        f0, f1 = 2 * math.pi * k / 3, 2 * math.pi * (k + 1) / 3
        p0 = o + np.array([math.cos(f0) * .45, 1.2, math.sin(f0) * .45]); p1 = o + np.array([math.cos(f1) * .45, 1.2, math.sin(f1) * .45])
        S.rura(g, "palik", p0, p1, .025, seg=5)


def okolice_32(S, d, G, ile):
    """25.11 (właściciel 16:57–16:59, Street View IMG_2118, IMG_2122, IMG_2123): przy bloku 32 zielony płot z prętów
    zamyka przejście między końcem rzędu garaży a narożnikiem bloku (tablica „teren prywatny”, przed płotem blokady
    parkingowe i brązowy kontener); między muralem (bar 34b) a wieżowcem wiata śmietnikowa przy drodze z szlabanem."""
    # 30.11 (o140, właściciel 14:30): ten płot z bramą, tablicą i brązowym kontenerem stoi przy WSCHODNIM rzędzie garaży, od
    # strony wejść bloku 32 — budowany w osiedle.przed_klatkami. Wersja przy zachodnich garażach (25.11, przypisana do złego
    # rzędu) usunięta, żeby nie było dwóch takich samych płotów.
    # Między 32a a „Restauracją Osiedlową” (bar 34b z muralem) — właściciel 18:08–18:09, IMG_2118/2127/2128: po zachodniej
    # stronie drogi ze szlabanem (30,8; 20,2) → (41,1; −16,0), za chodnikiem, w rzędzie od północy: wiata śmietnikowa
    # naprzeciw muralu, latarnia, dwa pojemniki na odzież, paczkomat; za nimi (na płd.-zach.) wieżowiec 32a (IMG_2128).
    A, Bp = np.array([30.8, 0., 20.2]), np.array([41.1, 0., -16.0])
    t = nrm(Bp - A); n = np.array([-t[2], 0., t[0]]); n = n if n[0] < 0 else -n          # n: od drogi na zachód
    zaj = unary_union([G["JEZ"], G["PARK"]])
    rzad = ((3.0, 7.2), (6.8, .4), (8.3, 1.35), (9.7, 1.35), (12.0, 3.4))          # (u środka, długość): wiata, latarnia, 2 pojemniki, paczkomat
    for off in (5.0, 5.5, 6.0, 6.5, 7.0):
        kol = [u for u, L in rzad if Polygon([tuple((A + t * (u + du) + n * (off + dv))[[0, 2]]) for du, dv in
                                            ((-L / 2, -1.3), (L / 2, -1.3), (L / 2, 1.3), (-L / 2, 1.3))]).intersects(zaj)]
        if not kol: break
    if kol: print("UWAGA: przy 32a na jezdni/parkingu stoją elementy u =", kol)
    print("rząd przy 32a: odsunięcie od osi drogi", off)
    o = lambda u: A + t * u + n * off + UP * .12
    wiata_smietnikowa(S, o(3.0), t, -n); ile("wiaty_smietnikowe")                       # drzwi od drogi
    latarnia(S, o(6.8) + n * .8, -n, False); ile("latarnie")
    for u in (8.3, 9.7): kontener_odziez(S, o(u), t, -n); ile("pojemniki_odziez")
    paczkomat(S, o(12.0), -t); ile("paczkomaty")


def plot_zielony(S, pts, rama="plot_rama_ziel", prety="plot_prety_ziel", H=1.5):
    """Zielony płot z prętów 1,5 m (IMG_2122/2123): słupki co 2,5 m, dwie poprzeczki, pręty (alfa).
    30.11 (o134): ten sam płot w szarym lakierze przed blokiem 36 (rama/prety = plot_rama_szara/plot_prety_szare)."""
    g = "wyposazenie"
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        a, b = X3(x0, .1, z0), X3(x1, .1, z1); L = float(np.linalg.norm(b - a))
        if L < .2: continue
        t = (b - a) / L; n = np.array([-t[2], 0, t[0]])
        for s_ in list(np.arange(0, L, 2.5)) + [L]:
            S.box(g, rama, a + t * s_ - t * .03 - n * .03, t, UP, n, .06, H + .05, .06)
        for y in (.15, H - .15):
            S.box(g, rama, a + UP * y - n * .02, t, UP, n, L, .04, .04)
        S.quad(g, prety, a + UP * .05, b + UP * .05, b + UP * H, a + UP * H, t=t, kier=n)
        S.quad(g, prety, b + UP * .05, a + UP * .05, a + UP * H, b + UP * H, t=-t, kier=-n)


def blokada(S, o, t):
    """Blokada parkingowa U (rura ocynk, pas czerwony) 0,9 × 0,55 m."""
    g = "wyposazenie"
    a, b = o - t * .45, o + t * .45
    S.rura(g, "blokada_parking", a, a + UP * .5, .025, seg=6); S.rura(g, "blokada_parking", b, b + UP * .5, .025, seg=6)
    S.rura(g, "blokada_parking", a + UP * .5, b + UP * .5, .025, seg=6)
    S.rura(g, "szlaban_czerwony", a + t * .25 + UP * .5, b - t * .25 + UP * .5, .028, seg=6)


def kontener_1100(S, o, t):
    """Kontener 1100 l (brązowy, IMG_2122): skrzynia 1,37 × 1,07 × 1,1 m, pokrywa, kółka."""
    g = "wyposazenie"; n = np.array([-t[2], 0, t[0]])
    B(S, g, "kontener_braz", o + UP * .12, t, n, 1.37, 1.0, 1.07)
    B(S, g, "kontener_braz", o + UP * 1.12, t, n, 1.43, .1, 1.13)
    for (u, v) in ((-.55, -.4), (.55, -.4), (-.55, .4), (.55, .4)):
        S.rura(g, "opona", o + t * u + n * v, o + t * u + n * v + UP * .12, .06, seg=6)


def wiata_smietnikowa(S, o, t, n):
    """Wiata śmietnikowa (IMG_2118, IMG_2127/2128): 7,2 × 2,4 × 2,2 m, rama z kształtowników co 1,8 m, dół panele
    z nadrukiem liści do 1,2 m, wyżej siatka, daszek z blachy spadający do tyłu, dwie pary drzwi od frontu (n)."""
    g = "wiata_smiec"; Lw, Dw, H = 7.2, 2.4, 2.2
    P = lambda u, v, y: o + t * u + n * v + UP * y
    for u in np.arange(-Lw / 2, Lw / 2 + .01, 1.8):
        for v in (-Dw / 2, Dw / 2):
            S.box(g, "wiata_smiec_rama", P(u - .04, v - .04, 0), t, UP, n, .08, H + (.1 if v > 0 else 0), .08)
    for (u0, v0, u1, v1) in ((-Lw / 2, Dw / 2, Lw / 2, Dw / 2), (-Lw / 2, -Dw / 2, Lw / 2, -Dw / 2),
                             (-Lw / 2, -Dw / 2, -Lw / 2, Dw / 2), (Lw / 2, -Dw / 2, Lw / 2, Dw / 2)):
        a, b = P(u0, v0, 0), P(u1, v1, 0); L = float(np.linalg.norm(b - a)); tt = (b - a) / L; nn = np.array([-tt[2], 0, tt[0]])
        S.box(g, "wiata_smiec_rama", a + UP * 1.2 - nn * .03, tt, UP, nn, L, .05, .06)
        S.box(g, "wiata_smiec_rama", a + UP * (H - .06) - nn * .03, tt, UP, nn, L, .06, .06)
        S.quad(g, "wiata_smiec_panel", a + UP * .08, b + UP * .08, b + UP * 1.2, a + UP * 1.2, t=tt, kier=nn)
        S.quad(g, "wiata_smiec_panel", b + UP * .08, a + UP * .08, a + UP * 1.2, b + UP * 1.2, t=-tt, kier=-nn)
        S.quad(g, "wiata_smiec_siatka", a + UP * 1.25, b + UP * 1.25, b + UP * (H - .06), a + UP * (H - .06), t=tt, kier=nn)
        S.quad(g, "wiata_smiec_siatka", b + UP * 1.25, a + UP * 1.25, a + UP * (H - .06), b + UP * (H - .06), t=-tt, kier=-nn)
    # daszek: blacha 7,4 × 2,6, spadek 10 cm do tyłu
    a = P(-Lw / 2 - .1, Dw / 2 + .1, H + .12); b = P(Lw / 2 + .1, Dw / 2 + .1, H + .12)
    c = P(Lw / 2 + .1, -Dw / 2 - .1, H + .02); e = P(-Lw / 2 - .1, -Dw / 2 - .1, H + .02)
    S.quad(g, "wiata_smiec_dach", a, b, c, e, kier=UP); S.quad(g, "wiata_smiec_dach", b, a, e, c, kier=-UP)
    # kartka z ogłoszeniem i zamek przy drzwiach
    B(S, g, "tablica_biala", P(-.6, Dw / 2 + .03, 1.35), t, n, .42, .3, .01)


def kontener_odziez(S, o, t, n):
    """Pojemnik na odzież (IMG_2128): beżowa blacha 1,35 × 1,2 × 1,85 m, dach dwuspadowy, u góry duży wrzut (wnęka
    z półką i klapą), niżej drzwiczki serwisowe z kłódką. Front od strony n."""
    g = "wyposazenie"; L, D, H = 1.35, 1.2, 1.85
    B(S, g, "kontener_odziez", o, t, n, L, H, D)
    f = o + n * (D / 2)
    for s_ in (-1, 1):                                                   # dach dwuspadowy
        a_ = o + UP * H + t * s_ * (L / 2 + .04) + n * (D / 2 + .04); b_ = o + UP * H + t * s_ * (L / 2 + .04) - n * (D / 2 + .04)
        c_ = o + UP * (H + .28) - n * (D / 2 + .04); d_ = o + UP * (H + .28) + n * (D / 2 + .04)
        S.quad(g, "kontener_odziez", a_, b_, c_, d_, kier=nrm(UP * .6 + t * s_))
    S.quad(g, "kontener_odziez", o + UP * H - t * (L / 2 + .04) + n * (D / 2 + .04), o + UP * H + t * (L / 2 + .04) + n * (D / 2 + .04),
           o + UP * (H + .28) + n * (D / 2 + .04), o + UP * (H + .28) + n * (D / 2 + .04), kier=n)
    B(S, g, "kontener_odziez_klapa", f + UP * 1.1 - n * .2, t, n, 1.05, .6, .4)          # wnęka wrzutu
    B(S, g, "kontener_odziez", f + UP * 1.1 - n * .02, t, n, 1.15, .05, .08)              # półka
    B(S, g, "kontener_odziez", f + UP * 1.65 - n * .02, t, n, 1.15, .06, .06)
    B(S, g, "kontener_odziez_klapa", f + UP * .15 + n * .005, t, n, 1.0, .82, .01)        # drzwiczki
    B(S, g, "stal", f + UP * .55 + t * .38 + n * .02, t, n, .06, .09, .03)


def _odc(A, B, y=.1):
    a, b = X3(A[0], y, A[1]), X3(B[0], y, B[1]); L = float(np.linalg.norm(b - a)); t = (b - a) / max(L, 1e-6)
    return a, b, L, t, np.array([-t[2], 0., t[0]])


def furtka(S, A, B, rama="plot_rama_ziel", prety="plot_prety_ziel", H=1.5):
    """Furtka (o134, o138, o141): dwa słupki 8 × 8 cm, rama skrzydła z kształtownika 4 × 4 cm (szczelina 2 cm przy słupkach),
    pręty (alfa), zamek z klamką po stronie skrzydła. Skrzydło od A do B."""
    g = "wyposazenie"; a, b, L, t, n = _odc(A, B)
    for c in (a, b): S.box(g, rama, c - t * .04 - n * .04, t, UP, n, .08, H + .1, .08)
    a2, b2 = a + t * .06, b - t * .06; L2 = L - .12
    for y in (.08, H - .06): S.box(g, rama, a2 + UP * y - n * .02, t, UP, n, L2, .04, .04)
    for c in (a2, b2 - t * .04): S.box(g, rama, c + UP * .08 - n * .02, t, UP, n, .04, H - .1, .04)
    S.quad(g, prety, a2 + UP * .1, b2 + UP * .1, b2 + UP * (H - .06), a2 + UP * (H - .06), t=t, kier=n)
    S.quad(g, prety, b2 + UP * .1, a2 + UP * .1, a2 + UP * (H - .06), b2 + UP * (H - .06), t=-t, kier=-n)
    S.box(g, "zamek_furtki", b2 - t * .16 + UP * .95 - n * .05, t, UP, n, .12, .2, .1)              # zamek
    S.box(g, "zamek_furtki", b2 - t * .30 + UP * 1.02 - n * .09, t, UP, n, .14, .025, .025)        # klamka


def brama_przesuwna(S, A, B, H=1.6):
    """Brama przesuwna przed blokiem 32 (o140): rama z kształtownika 6 × 6 cm z ukośnym okuciem dołu, pręty (alfa) i od strony
    podwórka zielona siatka osłonowa na całym polu; na bramie tabliczka; od strony ulicy dwa słupki 10 × 10 cm."""
    g = "wyposazenie"; a, b, L, t, n = _odc(A, B)
    for c in (a, b): S.box(g, "plot_rama_ziel", c - t * .05 - n * .05, t, UP, n, .1, H + .15, .1)
    for y in (.06, H - .06, H * .5): S.box(g, "plot_rama_ziel", a + t * .1 + UP * y - n * .03, t, UP, n, L - .2, .06, .06)
    for u in (.1, L - .16): S.box(g, "plot_rama_ziel", a + t * u + UP * .06 - n * .03, t, UP, n, .06, H - .06, .06)
    S.quad(g, "plot_prety_ziel", a + t * .1 + UP * .1, b - t * .1 + UP * .1, b - t * .1 + UP * H, a + t * .1 + UP * H, t=t, kier=n)
    S.quad(g, "plot_prety_ziel", b - t * .1 + UP * .1, a + t * .1 + UP * .1, a + t * .1 + UP * H, b - t * .1 + UP * H, t=-t, kier=-n)
    m0, m1 = a + t * .16 + UP * .14 + n * .045, b - t * .16 + UP * .14 + n * .045                  # siatka od podwórka
    S.quad(g, "brama_siatka", m0, m1, m1 + UP * (H - .3), m0 + UP * (H - .3), t=t, kier=n)
    S.quad(g, "brama_siatka", m1 - n * .005, m0 - n * .005, m0 - n * .005 + UP * (H - .3), m1 - n * .005 + UP * (H - .3), t=-t, kier=-n)
    S.box(g, "tablica_czerwona", a + t * (L * .55) + UP * (H - .45) - n * .07, t, UP, n, .4, .25, .01)


def znak_p_slup(S, o, kier, H=2.3, a=.6):
    """1.12 (p43–p45): niebieski znak „P” (znak_p.png) na ocynkowanym słupku, tarcza zwrócona w stronę kier, tył blaszany."""
    g = "wyposazenie"; k = nrm(kier); pr = nrm(np.cross(UP, -k))
    S.rura(g, "slup_ocynk", o, o + UP * (H + a), .03, seg=8, kapsle=True)
    c = o + UP * (H + a / 2) + k * .05
    q = [c - pr * a / 2 - UP * a / 2, c + pr * a / 2 - UP * a / 2, c + pr * a / 2 + UP * a / 2, c - pr * a / 2 + UP * a / 2]
    S.quad(g, "znak_p", *q, uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=pr, kier=k)
    S.box(g, "slup_ocynk", c - pr * a / 2 - UP * a / 2 - k * .045, pr, UP, k, a, a, .02)


def lustro_drogowe(S, o, kier, H=2.6, R=.30):
    """1.12 (p38, p39): lustro drogowe na rogu Pestalozziego i Zamenhofa — ocynkowany słup, okrągłe wypukłe lustro w czerwonej
    obręczy, zwrócone w stronę kier (wyjazd)."""
    g = "wyposazenie"; k = nrm(kier)
    S.rura(g, "slup_ocynk", o, o + UP * (H + .25), .038, seg=10, kapsle=True)
    c = o + UP * H + k * .12
    S.rura(g, "lustro_rama", c - k * .05, c + k * .01, R + .035, seg=20, kapsle=True)
    S.rura(g, "lustro_szklo", c + k * .01, c + k * .03, R, seg=20, kapsle=True)
    S.box(g, "slup_ocynk", o + UP * (H - .06) - nrm(np.cross(UP, k)) * .03, nrm(np.cross(UP, k)), UP, k, .06, .12, .14)


def murek_ceglany(S, pts, H=.42, gr=.24):
    """1.12 (p01, p34, p37 — Pestalozziego 8): niski murek z czerwonej cegły na krawędzi ogródków przed blokiem, za nim
    strzyżony żywopłot."""
    g = "wyposazenie"
    for A, B_ in zip(pts, pts[1:]):
        a, b, L, t, n = _odc(A, B_, .0)
        if L < .3: continue
        S.box(g, "murek_cegla", a - n * gr / 2, t, UP, n, L, H, gr)


def murek_barierka(S, pts, Hm=.45, Hb=.95):
    """Murek oporowy z betonu 0,2 m z barierką z rur na wierzchu (o133, przy szczycie bloku 34): słupki co ~1,6 m, pochwyt
    i pręt środkowy."""
    g = "wyposazenie"
    for A, B in zip(pts, pts[1:]):
        a, b, L, t, n = _odc(A, B, .0)
        if L < .3: continue
        S.box(g, "murek", a - n * .1 - t * .1, t, UP, n, L + .2, Hm + .1, .2)
        y0 = Hm + .1
        k = max(1, int(round(L / 1.6)))
        for i in range(k + 1):
            c = a + t * (L * i / k) + UP * y0
            S.rura(g, "barierka", c, c + UP * Hb, .024, seg=6)
        for y in (Hb, Hb * .5): S.rura(g, "barierka", a + UP * (y0 + y), b + UP * (y0 + y), .022, seg=6)
