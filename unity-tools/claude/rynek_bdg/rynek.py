#!/usr/bin/env python3
"""MIASTO R1 — Stary Rynek, Mostowa, Focha, Opera i Brda (Bydgoszcz): etap 1 — bryły kamienic z obrysów OpenStreetMap,
płyta Rynku, ulice, Brda z nabrzeżami i most na Mostowej. Te same elementy co osiedle (osiedle_bdg: kit, paleta, ogolny).

Źródła: dane/rynek_osm.json (OSM, ODbL; pobierz_osm.py) i zdjęcia właściciela (paczka braxhorn-zdjecia-bydgoszcz-01,
zdjecia/stare_miasto): kamienice Rynku 3–4 kondygnacje, pastelowe tynki (żółty, kremowy, szaroniebieski, różowy, biały),
strome dachy z czerwonej dachówki, gzymsy; płyta Rynku z jasnych płyt granitowych; Focha — wysokie kamienice 4–5 kond.
Wysokości bez znacznika w OSM: ZAŁOŻENIE wg zdjęć (opis w gen/rynek_opis.json, pole „zrodlo”).

Układ: metry od kotwicy (dane/rynek_rzut.json); w grze PunktZerowy = gra_a, × K.
    rynek.py <katalog wyjściowy>      → rynek.glb (podgląd), rynek.bin (gra, BYD2), rynek_opis.json
"""
import json
import os
import math
import random
import sys
from pathlib import Path

import numpy as np
import shapely
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

TU = Path(__file__).resolve().parent
sys.path.insert(0, str(TU.parent / "osiedle_bdg"))
from kit import Siatka, UP, nrm, zapisz_bin, zapisz_glb, trojkaty, scal_wg_materialu, scal_wg_budynku  # noqa: E402
import ogolny  # noqa: E402
import balkon_dj  # noqa: E402
import paleta  # noqa: E402
import teren_wys as TW  # noqa: E402

R = json.loads((TU / "dane" / "rynek_rzut.json").read_text())
K = R["K"]; O = np.array(R["gra_a"])
# okno: Rynek, Mostowa z mostem, spichrze, Opera, Focha (metry od kotwicy; Rynek ~ (−180…−60, −230…−150)). 24.11 (właściciel:
# „najpierw Stary Rynek” — podpięty do gry): okno sięga na południe do szwu z osiedlem (z 897 j. = północna krawędź okna
# osiedla, osiedle_bdg/teren.OKNO), x −420 m = granica miasta X0 −872 j. (BraxMiastoGranice).
SZEW_Z = 897.0                                    # jednostki gry: osiedle kończy się na z 508,8 + 300 m × K
Y_SZEW = (SZEW_Z - O[1]) / K                      # ok. −376,6 m
OKNO_RYNKU = box(-420, Y_SZEW, 160, 160)
# 2.12 (właściciel 02:20: „aż do drugiego mostu… za mostem zakończ to ładnie”): pas wzdłuż Brdy na wschód — Stary Port 13–21,
# Bernardyńska 15, Most Bernardyński z przejściem pod mostem; dalej Brda za granicą gry do morza (brda_do_morza).
# Ten sam podział w grze: BraxMiastoGranice.Wyciecia (prostokąty w jednostkach gry).
# 7.12 (właściciel z gry, zrzut: Grodzka kończyła się płotem na granicy okna — „tu się droga źle kończy, możemy ją zawinąć na
# Bernardyński most”): narożnik x 160…225, z −360…−300 (był poza grą) w oknie — Grodzka idzie dalej prawdziwymi drogami OSM
# (w422809644, w678833670, w853855444) do Bernardyńskiej i na Most Bernardyński; hotel Grodzka 36 stoi w oknie
# 7.12 21:43 (właściciel: „tą drogę… na Bernardyński… most idzie. Jedna i druga droga… trzeba je połączyć ładnie”): pas na
# południe od Mostu Bernardyńskiego aż do szwu z osiedlem (x 160…240, z szew…−360) — Bernardyńska idzie dalej do osiedla,
# łączniki na szwie spinają ją z drogami osiedla (rynek.lacznik)
PAS_WSCH_PLD = box(160, Y_SZEW, 240, -360)
# 8.12 02:12 (właściciel: „te tory po co tam idą… poprowadź jakoś, żeby z miasta połączyć ze Starym Rynkiem. Tramwaj”; o rondzie
# do zawracania z 7.12: „wygibas… nie wiem na chuj to”): zamiast zmyślonego ronda za mostem — PRAWDZIWE Rondo Jagiellonów
# (130 m dalej, OSM) i ul. Jagiellońska z torami tramwajowymi do skrzyżowania z Focha/Gdańską (okno Rynku). Tory idą jak
# w Bydgoszczy: Bernardyńska → Most Bernardyński → Rondo Jagiellonów → Jagiellońska → Plac Teatralny (przy Mostowej).
PAS_RONDO_JAG = box(160, -140, 377, -30)          # Jagiellońska na wschód od okna Rynku i Rondo Jagiellonów
PAS_BERN_PN = box(310, -250, 352, -140)           # wschodnia jezdnia Bernardyńskiej między mostem a rondem
PAS_WSCH = [box(160, -300, 310, -140), box(160, -360, 310, -300), PAS_WSCH_PLD, PAS_RONDO_JAG, PAS_BERN_PN]
OKNO = unary_union([OKNO_RYNKU] + PAS_WSCH)
Y_LACZNIK = -344.0                                # oś ulicy łączącej wzdłuż szwu (północ budynków osiedla wystających za szew)
SKRZYZOWANIE = (-30.0, -15.0)          # Focha × Gdańska × Jagiellońska (zdjęcia IMG_1983–1992): pasy, tory, słupki z łańcuchami
CEGLY = ["c_czerwona", "c_sredniowieczna", "c_ceglasta", "c_mieszana", "c_stara", "c_bielona"]
KAMIENIE = ["s_piaskowiec", "s_szary", "s_zamkowy", "s_grafit", "s_ochra", "s_rozowy"]
DACHY = ["dachowka", "dachowka_braz", "dachowka_stara", "dachowka_03", "dachowka_ceram", "dachowka_karpiowka", "lupek"]
KOLORY = ["k_zolty", "k_krem", "k_szaroniebieski", "k_rozowy", "k_bialy", "k_ochra", "k_zielony", "k_terakota",
          "k_kremowy2", "k_jasnozolty", "k_losos", "k_niebieskoszary", "k_kremowy2", "k_jasnozolty", "k_losos"]
# 24.11 (zdjęcia 01–03): pierzeje samego Rynku są tylko tynkowane, w pastelach — żółty i ochra, jasnoniebieski,
# niebieskoszary, krem, róż, biel; cegła i kamień zostają w uliczkach dookoła
# udziały policzone na zdjęciach 01–03 (17 frontów): żółte ok. 35%, niebieskie/szare 25%, krem 20%, białe 15%, róż 5%
KOLORY_RYNEK = ["k_zolty", "k_zolty", "k_jasnozolty", "k_jasnozolty", "k_ochra", "k_krem", "k_kremowy2", "k_bialy", "k_bialy",
                "k_szaroniebieski", "k_szaroniebieski", "k_niebieskoszary", "k_rozowy"]
RYNEK_PIERZEJE = [None]                    # obszar placu Rynku (ustawiany w main) — budynki do 3 m od niego to pierzeje
PLAC_BEZ_LATARNI = [None]                  # 1.12, 18:17 właściciel: „te wszystkie latarnie na tym całym placu masz usunąć” — plac + 14 m


LINOSKOCZEK_SKALA = 1.6          # 9.12: figura nad Brdą większa (była 1,0 — słabo widoczna z mostu i z nabrzeża)

def wczytaj():
    d = json.loads((TU / "dane" / "rynek_osm.json").read_text(encoding="utf-8"))
    for b in d["budynki"]:
        try: b["poly"] = Polygon(b["obrys"]).buffer(0)
        except Exception: b["poly"] = Polygon()
    return d


def osiedle_przy_szwie():
    """Szew z osiedlem (24.11): budynki osiedla, które wystają za jego okno na północ (szpital: Patomorfologia do z 929 j.,
    Budynek C, Budynek D), w metrach Rynku — tu Rynek nie stawia nic (ani budynku, ani trawy pod nimi); końce dróg osiedla
    na szwie (x w metrach Rynku) — do nich dochodzą łączniki z ulicy wzdłuż szwu."""
    import shapely.affinity
    import osiedle as OS
    import teren as TO
    d = OS.wczytaj(); OS.WCZYTANE.update(d)
    zo = np.asarray(OS.O, float)
    dx, dz = (zo - O) / K                                       # metry osiedla → metry Rynku (ta sama skala K)
    bud = []
    for b in d["budynki"]:
        P = b["poly"]
        if P.is_empty or P.area < 40 or not TO.OKNO.contains(P.centroid) or OS.w_lesie(P.centroid): continue
        Q = shapely.affinity.translate(P, dx, dz)
        if Q.bounds[3] > Y_SZEW: bud.append(Q)
    konce = []
    y_os = Y_SZEW - dz                                          # szew w metrach osiedla (300 m)
    for u in d["ulice"]:
        if u["klasa"] not in ("service", "residential", "unclassified", "tertiary") or len(u["linia"]) < 2: continue
        I = LineString(u["linia"]).intersection(box(-1e4, y_os - 1.0, 1e4, y_os + .5))
        if I.is_empty: continue
        x = I.centroid.x + dx
        if (-415 < x < 155 or 162 < x < 238) and not any(Q.buffer(4.0).intersects(LineString([(x, Y_SZEW), (x, Y_LACZNIK)])) for Q in bud): konce.append(round(x, 2))
    return bud, sorted(set(konce))


def lacznik(d, konce):
    """Połączenie z osiedlem na szwie. 2.12 21:43 (właściciel: „ma zrobić tak, żeby było dobrze”): bez sztucznej prostej
    ulicy wzdłuż szwu (z = −344) — wycinała ponad 40 prawdziwych budynków (hala targowa Podwale 7, Teofila Magdzińskiego
    2–18, Długa 16–41, Batorego 3, kościół i klasztor przy placu Kościeleckich, hotel Grodzka 36). Ruch idzie prawdziwymi
    ulicami OSM; każdy koniec drogi osiedla na szwie dostaje krótki łącznik (droga dojazdowa) do najbliższej prawdziwej
    ulicy, o ile nie przecina budynku stawianego w mieście (wtedy następna najbliższa ulica)."""
    from shapely.ops import nearest_points
    from shapely.geometry import Point
    stawiane = [Polygon(b["obrys"]).buffer(0) for b in d["budynki"] if len(b["obrys"]) > 2 and OKNO.contains(Polygon(b["obrys"]).buffer(0).centroid)]
    realne = [LineString(u["linia"]) for u in d["ulice"] if len(u["linia"]) > 1 and u.get("nazwa")
              and u["klasa"] in ("residential", "living_street", "service", "tertiary", "unclassified", "pedestrian", "secondary", "primary")]
    realne += [LineString(u["linia"]) for u in d["ulice"] if len(u["linia"]) > 1 and u["klasa"] == "service"]
    LACZNIKI.clear()
    for k, x in enumerate(konce):
        p = Point(x, Y_SZEW - 1.0)
        for L in sorted(realne, key=p.distance):
            q = nearest_points(p, L)[1]
            if p.distance(q) > 70.0: break
            seg = LineString([(p.x, p.y), (q.x, q.y)]) if p.distance(q) > .3 else None
            if seg is not None and any(B.intersects(seg.buffer(2.5)) for B in stawiane): continue
            if seg is not None:
                d["ulice"].append({"osm": "lacznik_%d" % k, "klasa": "service", "nazwa": None, "most": None, "warstwa": None,
                                   "nawierzchnia": "asphalt", "pasy": None, "jednokier": None, "obszar": None, "tory": None,
                                   "linia": [[p.x, p.y], [round(q.x, 2), round(q.y, 2)]]})
                LACZNIKI.append(seg)
            break
        else:
            print("SZEW: koniec drogi osiedla x=%.1f bez łącznika (brak ulicy bez kolizji)" % x)



RONDO_JAG = "Rondo Jagiellonów"


def wyspa_ronda(d):
    """Wyspa środkowa prawdziwego Ronda Jagiellonów: wnętrze pierścienia jezdni (OSM) bez jezdni."""
    from shapely.ops import polygonize
    pier = [LineString(u["linia"]) for u in d["ulice"] if u.get("nazwa") == RONDO_JAG and u.get("klasa") == "secondary" and len(u["linia"]) > 1]
    pola = list(polygonize(unary_union(pier))) if pier else []
    return max(pola, key=lambda q: q.area) if pola else None


LACZNIKI = []
KONCE_OSIEDLA = []      # 9.12: x końców dróg osiedla na szwie (osiedle_przy_szwie) — tam ulica Starówki przechodzi w osiedle
ZAKONCZENIA = []        # 9.12: raport zawrotek na granicy (DK.zakoncz)
PASY_ZAKONCZEN = [None]  # 9.12: jezdnia zdjęta za zawrotkami i z krótkich wylotów — szyny OSM tam nie wchodzą


def woda(d, okno=None):
    """Brda i Młynówka: pełne multipoligony wody z API OSM (dane/woda_rel_*.xml — relacje z mapy wycinka miały ucięte drogi
    na krawędzi), pierścienie sklejone z dróg członkowskich (outer minus inner), przycięte do okna."""
    import xml.etree.ElementTree as ET
    from shapely.ops import polygonize
    la, lo, MLAT, MLON = R["lat_a"], R["lon_a"], R["MLAT"], R["MLON"]
    zew, wew = [], []
    for plik in sorted((TU / "dane").glob("woda_rel_*.xml")):
        r = ET.parse(plik).getroot()
        nd = {n.get("id"): ((float(n.get("lon")) - lo) * MLON, (float(n.get("lat")) - la) * MLAT) for n in r.iter("node")}
        ways = {w.get("id"): [nd[x.get("ref")] for x in w.iter("nd") if x.get("ref") in nd] for w in r.iter("way")}
        for rel in r.iter("relation"):
            for rola, lista in (("outer", zew), ("inner", wew)):
                linie = [LineString(ways[m.get("ref")]) for m in rel.iter("member") if m.get("type") == "way" and m.get("role") == rola and len(ways.get(m.get("ref"), [])) > 1]
                if linie: lista.extend(polygonize(unary_union(linie)))
    W = unary_union(zew).difference(unary_union(wew)) if zew else Polygon()
    return W.intersection(OKNO if okno is None else okno)


def przestrzen_publiczna(d, W):
    """Ulice, place, bulwary i woda (to, co widać z ulicy): okno/witryna patrzy tu → pełny detal; inaczej podwórze."""
    szer = {"primary": 14, "secondary": 12, "tertiary": 10, "residential": 7, "service": 5, "unclassified": 6, "living_street": 6,
            "pedestrian": 6, "footway": 2.5, "path": 2.0, "cycleway": 2.0, "steps": 2.0}
    g = [LineString(u["linia"]).buffer(szer[u["klasa"]] / 2 + 3.0) for u in d["ulice"]
         if len(u["linia"]) > 1 and u["klasa"] in szer and not (u["klasa"] in ("service", "footway", "path") and not u.get("nazwa"))]
    g += [Polygon(t["linia"]).buffer(0) for t in d["tereny"] if t["rodzaj"] in ("square", "park", "parking") and len(t["linia"]) > 3 and t["linia"][0] == t["linia"][-1]]
    g += [Polygon(u["linia"]).buffer(0) for u in d["ulice"] if u.get("obszar") and len(u["linia"]) > 3 and u["linia"][0] == u["linia"][-1]]
    return unary_union(g + [W.buffer(6.0)])


def dzialki(budynki, PUBL, R_):
    """Pierzeja: długi obrys OSM od ulicy (często cały ciąg kamienic jako jeden budynek) dzielony na działki 8–13 m
    prostopadle do frontu — każda działka to osobna kamienica (wysokość, kolor, dach, ozdoby). Zdjęcia 02–03: na Rynku
    kamienice mają 3–5 osi okiennych. Budynki z nazwą (urząd, kościół, opera) zostają w całości."""
    from shapely.ops import split
    from shapely.geometry.polygon import orient
    out = []
    for b in budynki:
        P = b["poly"]
        if b.get("nazwa") or P.area < 150: out.append(b); continue
        pts = list(orient(P.simplify(.15), 1.0).exterior.coords); best = None
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            a_ = np.array([x0, z0]); c_ = np.array([x1, z1]); L = float(np.linalg.norm(c_ - a_))
            if L < 16: continue
            t = (c_ - a_) / L; n = np.array([t[1], -t[0]])                   # CCW: zewnętrze po prawej
            if not PUBL.contains(Point(*((a_ + c_) / 2 + n * 7))): continue
            if best is None or L > best[0]: best = (L, a_, t, n)
        if not best: out.append(b); continue
        L, a_, t, n = best; ciecia = []; s_ = 0.0
        while True:
            s_ += R_.uniform(8.0, 13.0)
            if s_ > L - 6.5: break
            ciecia.append(s_)
        kawalki = [P]
        for s_ in ciecia:
            p0 = a_ + t * s_; ln = LineString([tuple(p0 + n * 5), tuple(p0 - n * 90)]); nowe = []
            for q in kawalki:
                try: nowe.extend(g_ for g_ in split(q, ln).geoms if g_.geom_type == "Polygon")
                except Exception: nowe.append(q)
            kawalki = nowe
        for q in kawalki:
            if q.area < 12: continue
            nb = dict(b); nb["poly"] = q; nb["dzialka"] = True; out.append(nb)
    return out


# 7.12 (właściciel: „Długa ci została i te inne ulice”): DŁUGA 1:1 ze zdjęć IMG_3048–3067, 3080–3106 — budynki rozpoznane na
# zdjęciach (OSM → wygląd); reszta Długiej dalej z generatora, do uzupełnienia kolejnymi zdjęciami (dok. projektu UWAGI-Z-GRY-07-12)
_OZ0 = dict(trojkat=False, plyciny=False, lizeny=False, wykusz=False, balkon=False)
# 9.12: tramwaj-restauracja przed Długą 43 — środek 2,0 m od środka fasady w stronę Jana Kazimierza (zdjęcia: przód blisko
# narożnika), 2,6 m od lica (pół szerokości 1,1 m + 1,5 m chodnika); oś +x modelu prostopadle do fasady, w stronę ulicy
TRAMWAJ_T1 = dict(paczka="bydgoszcz_tramwaj", plik="tramwaj_t1", srodek=(-144.65, -385.57), kier=(-.2891, -.9573),
                  dlugosc=10.8, szerokosc=2.5)


def tramwaj_t1_obrys():
    """Prostokąt wagonu (ze stopniami) — przeszkoda dla latarni i kiosków."""
    from shapely.geometry import Polygon as _Pg
    cx, cz = TRAMWAJ_T1["srodek"]; nx, nz = TRAMWAJ_T1["kier"]; tx, tz = -nz, nx
    a, b = TRAMWAJ_T1["dlugosc"] / 2, TRAMWAJ_T1["szerokosc"] / 2
    return _Pg([(cx + s * a * tx + r * b * nx, cz + s * a * tz + r * b * nz) for s, r in ((-1, -1), (1, -1), (1, 1), (-1, 1))])


DLUGA = {
    # Długa 31 (IMG_3050, 3051): biały narożnik z Batorego, 4 kond., sklepy z markizami w parterze
    "w139612974": dict(kond=4, h_kond=3.5, parter=4.3, tynk="dl_31", parter_mat=None, witryny=True,
                       ozdoby=dict(_OZ0, plyciny=True), zr="Długa 31 wg IMG_3050/3051"),
    # Długa 32 (IMG_3052–3054): kremowy narożnik z Przesmykiem, 4 kond., bogate gzymsy, balkon z kutą balustradą,
    # parter w brązowych pilastrach (kantor, sklep)
    "w188042505": dict(kond=4, h_kond=3.6, parter=4.4, tynk="dl_32", parter_mat="dl_32_parter", witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True, balkon=True), zr="Długa 32 wg IMG_3052–3054"),
    # Długa 34 „Dom Ekonomisty” (IMG_3052–3055): zielony narożnik z Przesmykiem, 4 kond., 3 osie, białe obramienia,
    # czarny granitowy cokół
    "w139614964": dict(kond=4, h_kond=3.5, parter=4.2, tynk="dl_34", parter_mat=None, cokol="dl_34_cokol", h_cokol=1.0,
                       witryny=False, ozdoby=dict(_OZ0, plyciny=True), zr="Długa 34 wg IMG_3052–3055"),
    # Długa 36–42 (IMG_3054, 3055): biała z restauracją w czerwonobrązowym parterze, biała zdobna, ceglastoczerwona, brązowa
    "w1442613558": dict(kond=4, h_kond=3.6, parter=4.3, tynk="dl_36", parter_mat="dl_36_parter", witryny=True,
                        ozdoby=dict(_OZ0, trojkat=True), zr="Długa 36 wg IMG_3054/3055"),
    "w139614933": dict(kond=4, h_kond=3.5, parter=4.2, tynk="dl_38", parter_mat=None, witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True, plyciny=True), zr="Długa 38 wg IMG_3054/3055"),
    "w139614880": dict(kond=4, h_kond=3.5, parter=4.2, tynk="dl_40", parter_mat=None, witryny=True,
                       ozdoby=dict(_OZ0, plyciny=True), zr="Długa 40 wg IMG_3054/3055"),
    "w139614845": dict(kond=4, h_kond=3.6, parter=4.3, tynk="dl_42", parter_mat=None, witryny=True, ozdoby=None,
                       zr="Długa 42 wg IMG_3054/3055"),
    # Długa 33 (IMG_3056, 3058): jasnoszara kamienica, 4 kond., naczółki trójkątne nad oknami I p., płyciny, parter z witrynami kawiarni
    "w139614962": dict(kond=4, h_kond=3.7, parter=4.4, tynk="dl_33", parter_mat=None, witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True, plyciny=True), zr="Długa 33 wg IMG_3056/3058"),
    # Długa 35 (IMG_3056–3057): wąska biała kamienica z dużymi oknami, parter lokalu grafitowy (restauracja z ogródkiem)
    "w139614840": dict(kond=4, h_kond=3.6, parter=4.3, tynk="dl_35", parter_mat="dl_35_parter", witryny=True, ozdoby=None,
                       okna=(2.2, 1.45, 2.2, .7), zr="Długa 35 wg IMG_3056/3057"),
    "w139614973": dict(kond=4, h_kond=3.6, parter=4.3, tynk="dl_35", parter_mat="dl_35_parter", witryny=True, ozdoby=None,
                       okna=(2.2, 1.45, 2.2, .7), zr="Długa 35 wg IMG_3056/3057"),
    # Długa 37 (IMG_3057–3059): duża kremowobiała kamienica (hotel), 4 kond., ok. 13 osi, naczółki nad oknami I p., gzymsy,
    # jasny boniowany parter z dużymi ciemnymi oknami
    "w139614965": dict(kond=4, h_kond=3.8, parter=4.6, tynk="dl_37", parter_mat="dl_37_parter", witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True, plyciny=True), okna=(2.1, 1.15, 2.1, .85), zr="Długa 37 wg IMG_3057–3059"),
    "w891521263": dict(kond=4, h_kond=3.8, parter=4.6, tynk="dl_37", parter_mat="dl_37_parter", witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True, plyciny=True), okna=(2.1, 1.15, 2.1, .85), zr="Długa 37 wg IMG_3057–3059"),
    # Długa 39 (IMG_3058, 3060): kremowa kamienica, 4 kond., 6 osi, naczółki nad oknami I p., fryz z okienkami pod gzymsem,
    # parter z witrynami (wypożyczalnia „Multimedia 39”)
    "w139614910": dict(kond=4, h_kond=3.5, parter=4.4, tynk="dl_39", parter_mat=None, witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True), okna=(2.5, 1.1, 1.9, .9), zr="Długa 39 wg IMG_3058/3060"),
    # Długa 41 (IMG_3060–3064; Wikipedia: 1798, klasycystyczny z elementami barokowymi, w kształcie L, mansarda z lukarnami
    # „wole oko”, biblioteka): jasnożółty, 2 kond., białe lizeny, portal w środku, czerwona dachówka
    "w188040951": dict(kond=2, h_kond=3.7, parter=4.2, tynk="dl_41", parter_mat=None, witryny=False,
                       ozdoby=dict(_OZ0, lizeny=True), dach="kamienica", dach_mat="dachowka", spadek=48, lukarny=True, kominy=True,
                       okna=(2.3, 1.1, 1.9, .9), zr="Długa 41 wg IMG_3060–3064"),
    # Długa 43 (IMG_3063–3065, 3080–3084; OSM bez numeru, punkt adresowy 43 w środku): narożnik za Jana Kazimierza,
    # łososiowy, 2 kond., 9 osi, dach z czerwonej dachówki, ciemnoczerwony cokół; przed nim tramwaj-restauracja
    "w139614912": dict(kond=2, h_kond=3.6, parter=4.0, tynk="dl_43", parter_mat=None, cokol="dl_43_cokol", h_cokol=.9,
                       witryny=True, ozdoby=None, dach="kamienica", dach_mat="dachowka", spadek=40, lukarny=False, kominy=True,
                       okna=(2.4, 1.1, 1.8, .9), zr="Długa 43 wg IMG_3063–3065, 3080–3084"),
    # Długa 45 (IMG_3084): wąska kremowa, 4 kond., 3 osie, parter z ciemnego granitu (drzwi na schodkach, witryna)
    "w891508558": dict(kond=4, h_kond=3.3, parter=3.9, tynk="dl_45", parter_mat="dl_45_parter", witryny=True,
                       ozdoby=None, okna=(1.95, 1.1, 1.8, .9), zr="Długa 45 wg IMG_3084"),
    "w139614848": dict(kond=4, h_kond=3.3, parter=3.9, tynk="dl_45", parter_mat="dl_45_parter", witryny=False,
                       ozdoby=None, zr="Długa 45 (oficyna) wg IMG_3084"),
    # Długa 47 (IMG_3084; OSM bez numeru, punkt adresowy 47 w środku): kremowa, parter + 2 wysokie piętra, 4 osie,
    # stiuki nad oknami, jasno boniowany parter z dużą witryną, lukarna na dachu
    "w891508559": dict(kond=3, h_kond=4.0, parter=4.6, tynk="dl_47", parter_mat="dl_47_parter", witryny=True,
                       ozdoby=dict(_OZ0, plyciny=True), dach="kamienica", spadek=35, lukarny=True, kominy=True,
                       okna=(2.3, 1.15, 2.1, .9), zr="Długa 47 wg IMG_3084"),
    # Długa 49 (IMG_3084): jasnobeżowa, 4 kond., gładka, drewniane drzwi
    "w139614839": dict(kond=4, h_kond=3.4, parter=4.1, tynk="dl_49", parter_mat=None, witryny=False, ozdoby=None,
                       zr="Długa 49 wg IMG_3084"),
    # Długa 51 (IMG_3087): szarobeżowa, 4 kond., proste okna, lokal z frytkami w parterze
    "w139614878": dict(kond=4, h_kond=3.4, parter=4.1, tynk="dl_51", parter_mat=None, witryny=True, ozdoby=None,
                       zr="Długa 51 wg IMG_3087"),
    "w139614836": dict(kond=4, h_kond=3.4, parter=4.1, tynk="dl_51", parter_mat=None, witryny=False, ozdoby=None,
                       zr="Długa 51 (oficyna) wg IMG_3087"),
    # Długa 53 (IMG_3087): miętowa, 4 kond., 4 osie, bogate obramienia i naczółki, fryz z kostkami pod gzymsem,
    # parter z ciemnego granitu, kawiarnia z markizą w pasy
    "w139614837": dict(kond=4, h_kond=3.5, parter=4.3, tynk="dl_53", parter_mat="dl_53_parter", witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True, plyciny=True), okna=(2.6, 1.15, 2.0, .9), zr="Długa 53 wg IMG_3087"),
    # Długa 55 (IMG_3087–3088): różowobeżowa, 3 kond., lukarny z daszkami, parter z ciemnego granitu
    "w139614931": dict(kond=3, h_kond=3.5, parter=4.2, tynk="dl_55", parter_mat="dl_55_parter", witryny=True, ozdoby=None,
                       dach="kamienica", dach_mat="dachowka", spadek=40, lukarny=True, kominy=True, zr="Długa 55 wg IMG_3087/3088"),
    # Długa 57 i sąsiad bez numeru (IMG_3087, 3088, 3090, 3094; 9.12 19:17 właściciel na IMG_3103: „to też trzeba zmienić”):
    # nowy blok z apartamentami — jasne beżowe pilastry między dużymi ciemnymi szybami (okna od stropu do stropu), parter
    # z witrynami w grafitowym pasie, ostatnia kondygnacja w grafitowych płytach z mniejszymi oknami, płaski dach;
    # napis apartamentów na górze pominięty (bez nazw firm)
    "w139614968": dict(kond=6, h_kond=3.0, parter=3.8, tynk="k3_kamien", parter_mat="k3_grafit", witryny=True, ozdoby=None,
                       okna=(2.9, 2.0, 2.3, .4), dach="plaski", attyka=.5, gora_mat="k3_grafit", gora_okna=(1.6, 1.6),
                       rama_mat="k3_rama", osc_mat="k3_kamien", lukarny=False, kominy=False, gzymsy=False,
                       zr="Długa 57 (blok z apartamentami) wg IMG_3087/3090/3094/3103"),
    "w139614982": dict(kond=6, h_kond=3.0, parter=3.8, tynk="k3_kamien", parter_mat="k3_grafit", witryny=True, ozdoby=None,
                       okna=(2.9, 2.0, 2.3, .4), dach="plaski", attyka=.5, gora_mat="k3_grafit", gora_okna=(1.6, 1.6),
                       rama_mat="k3_rama", osc_mat="k3_kamien", lukarny=False, kominy=False, gzymsy=False,
                       zr="Długa 57 (blok z apartamentami) wg IMG_3087/3090/3094/3103"),
    # pierzeja południowa za Jana Kazimierza (wycinek OSM z 7.12)
    # Długa 52 = Jana Kazimierza 5 (IMG_3065–3067, 3083, 3085): sąd administracyjny, narożnik, jasnoszary, 4 kond., gładkie
    # okna w białych obramieniach, szary parter
    "r12128244": dict(kond=4, h_kond=3.6, parter=4.3, tynk="dl_52", parter_mat="dl_52_parter", witryny=False,
                      ozdoby=dict(_OZ0, plyciny=True), zr="Długa 52 / Jana Kazimierza 5 wg IMG_3065–3067, 3083, 3085"),
    # Długa 54 (IMG_3085): jasna szaroniebieska, 4 kond., parter z czarnozielonego granitu, łukowy szczyt nad środkiem
    "w139710863": dict(kond=4, h_kond=3.5, parter=4.3, tynk="dl_54", parter_mat="dl_54_parter", witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True), zr="Długa 54 wg IMG_3085"),
    # Długa 56 (IMG_3085, 3086, 3089): kremoworóżowa, 4 kond., 3 osie, naczółki trójkątne i łukowy, parter z ciemnoczerwonego
    # granitu z kratami w oknach; cukiernia w parterze
    "w1296717723": dict(kond=4, h_kond=3.5, parter=4.3, tynk="dl_56", parter_mat="dl_56_parter", witryny=False,
                        ozdoby=dict(_OZ0, trojkat=True, plyciny=True), zr="Długa 56 wg IMG_3085/3086/3089"),
    # Długa 58 (IMG_3086, 3089): szarozielona, 4 kond., zielony boniowany parter, restauracja
    "w139710932": dict(kond=4, h_kond=3.4, parter=4.2, tynk="dl_58", parter_mat="dl_58_parter", witryny=True,
                       ozdoby=dict(_OZ0, plyciny=True), zr="Długa 58 wg IMG_3086/3089"),
    # Długa 60 (IMG_3088, 3089): mała oliwkowa, 2 kond., 3 osie, płaski dach z balustradą, białe drzwi dwuskrzydłowe
    "w139710931": dict(kond=2, h_kond=3.3, parter=3.9, tynk="dl_60", parter_mat=None, witryny=True, ozdoby=None,
                       dach="plaski", attyka=.3, zr="Długa 60 wg IMG_3088/3089"),
    # Długa 62 (IMG_3088, 3089): kremowa, 3 kond., naczółki nad oknami, parter z szarego granitu (lokal do wynajęcia)
    "w139710877": dict(kond=3, h_kond=3.7, parter=4.4, tynk="dl_62", parter_mat="dl_62_parter", witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True, plyciny=True), zr="Długa 62 wg IMG_3088/3089"),
    # Długa 64 (IMG_3091–3093): beżowołososiowa, 4 kond., 3 osie, ciemnoczerwony gzyms koronujący, parter z trawertynu
    "w1296717724": dict(kond=4, h_kond=3.4, parter=4.3, tynk="dl_64", parter_mat="dl_64_parter", witryny=True, ozdoby=None,
                        zr="Długa 64 wg IMG_3091–3093"),
    # Długa 66 (IMG_3091, 3092, 3094): kremowa, parter + 2 piętra + niskie poddasze z okienkami, tralkowy fryz pod II p.,
    # kawiarnia z dużymi oknami w czarnych ramach
    "w139710865": dict(kond=3, h_kond=3.8, parter=4.5, tynk="dl_66", parter_mat=None, witryny=True,
                       ozdoby=dict(_OZ0, plyciny=True), zr="Długa 66 wg IMG_3091/3092/3094"),
    # Długa 68 (IMG_3091, 3094): szarobrązowa, 4 kond., ciężkie gzymsy, sklep z odzieżą w szarym parterze
    "w139710940": dict(kond=4, h_kond=3.5, parter=4.3, tynk="dl_68", parter_mat="dl_68_parter", witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True, lizeny=True), zr="Długa 68 wg IMG_3091/3094"),
    # Długa 70 (IMG_3096, 3101): biała, 4 kond., naczółki, hotel
    "w139710876": dict(kond=4, h_kond=3.4, parter=4.2, tynk="dl_70", parter_mat=None, witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True), zr="Długa 70 wg IMG_3096/3101"),
    # Długa 72 (IMG_3095, 3096, 3101): kremowa, 3 kond., cukiernia w parterze z ciemnego granitu
    "w139710879": dict(kond=3, h_kond=3.5, parter=4.2, tynk="dl_72", parter_mat="dl_72_parter", witryny=True, ozdoby=None,
                       zr="Długa 72 wg IMG_3095/3096/3101"),
    # Długa 74 (IMG_3095, 3101): wąska kremowa z barokowym szczytem, 3 kond., ceglany cokół, drewniane drzwi
    "w139710867": dict(kond=3, h_kond=3.5, parter=4.0, tynk="dl_74", parter_mat=None, cokol="dl_74_cokol", h_cokol=.8,
                       witryny=False, ozdoby=dict(_OZ0, plyciny=True), dach="kamienica", spadek=52, lukarny=False, kominy=True,
                       zr="Długa 74 wg IMG_3095/3101"),
    # Długa 76 (IMG_3099, 3101): ochrowożółty narożnik z Pod Blankami, 4 kond., 8 osi, pilastry, trójkątny przyczółek
    # w środku, lokale z witrynami
    "w139710860": dict(kond=4, h_kond=3.6, parter=4.3, tynk="dl_76", parter_mat=None, witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True, lizeny=True), zr="Długa 76 wg IMG_3099/3101"),
    # Podwale 15 (IMG_3097–3104): biały narożnik Długiej i Podwala, 4 kond., naczółki, wykusz na narożniku, apteka w parterze
    "w139710873": dict(kond=4, h_kond=3.6, parter=4.4, tynk="dl_p15", parter_mat=None, witryny=True,
                       ozdoby=dict(_OZ0, trojkat=True, wykusz=True), zr="Podwale 15 wg IMG_3097–3104"),
    # 9.12: różowy sąsiad w obrysie Podwala 15 (widoczny tylko pasek na IMG_3098): te same linie pięter, różowy tynk
    "w139710873_r": dict(kond=4, h_kond=3.4, parter=3.6, tynk="dl_p15_r", parter_mat=None, witryny=True,
                         ozdoby=dict(_OZ0, trojkat=True), zr="różowa część obrysu Podwala 15 (IMG_3098)"),
}


def spec(b, R_):
    """Kamienica: kondygnacje z OSM albo założenie wg zdjęć (Rynek 3–4, Focha/Gdańska 4–5) ± 1 między sąsiednimi
    działkami; wysokie kondygnacje kamienic (3,6–4,1 m), parter 4,3–4,9 m; wąskie wysokie okna (zdjęcie 02: ok. 1,1 × 2,0 m
    co 2,0–2,4 m); kolor tynku, odcień dachówki, boniowany parter i ozdoby losowane, stałe dla działki."""
    P = b["poly"]; nazwa = b.get("nazwa") or ""
    pi = b.get("pietra"); zr = "OSM %s p." % pi if pi and pi.isdigit() else None
    if zr: kond = int(pi)
    else:
        ul = (b.get("ulica") or "")
        kond = 5 if ul.startswith(("Marszałka Focha", "Gdańska", "Jagiellońska")) else 4 if P.area > 180 else 3
        kond += R_.choice((-1, 0, 0, 0, 1)) if b.get("dzialka") else 0
        zr = "ZAŁ %d kond. wg zdjęć (%s)" % (kond, ul or "bez adresu")
    kond = max(2, min(kond, 7))
    hk = round(R_.uniform(3.6, 4.1), 2); p0 = round(R_.uniform(4.3, 4.9), 2)
    oh = round(min(hk - 1.35, R_.uniform(1.9, 2.25)), 2)
    okna = (round(R_.uniform(1.95, 2.4), 2), round(R_.uniform(1.05, 1.25), 2), oh, .85)
    # 21:56–21:59 właściciel: część budynków ze starej cegły (różnej), gdzieniegdzie elewacja kamienna, reszta tynk z fakturą
    los = R_.random(); rodzaj = "cegla" if los < .32 else "kamien" if los < .44 else "tynk"
    tynk = R_.choice(CEGLY if rodzaj == "cegla" else KAMIENIE if rodzaj == "kamien" else KOLORY)
    pastel = None
    if RYNEK_PIERZEJE[0] is not None and P.distance(RYNEK_PIERZEJE[0]) < 3.0:      # pierzeja Rynku: tylko pastelowy tynk
        R_r = random.Random(round(P.centroid.x * 10) * 7919 + round(P.centroid.y * 10))   # osobne losowanie — reszta bez zmian
        pastel = (R_r.choice(KOLORY_RYNEK), R_r.random() < .7)
    duzy = P.area >= 5000                                            # tylko hale/bloki płasko; duże kamienice i urząd — dach stromy
    oz = dict(trojkat=R_.random() < .5, plyciny=R_.random() < .6, lizeny=R_.random() < .45,
              wykusz=R_.random() < .22, balkon=R_.random() < .35)
    nz = nazwa.lower()
    if "spichlerz" in nz and "grodzkiej 11" in nz:
        # Grodzka 11 (24.11, IMG_2010 + Wikipedia „Grodzka Street, Bydgoszcz”: „has only three storey”): trzy kondygnacje
        # muru pruskiego (ok. 9 m do okapu), szczyt od ulicy w murze pruskim, dach dwuspadowy 58°, jeden rząd małych lukarn
        return dict(kond=3, h_kond=2.9, parter=3.2, tynk="k_wypelnienie", cokol="rk_cokol", h_cokol=.6,
                    okna=(2.3, .75, 1.0, 1.1), witryny=False, gzymsy=False, dach="kamienica", dach_mat="dachowka_03", spadek=58,
                    attyka=.15, kalenica_max=40.0, zr="ZAŁ spichlerz Grodzka 11 wg IMG_2010 (3 kondygnacje)", ozdoby=None,
                    parter_mat=None, lukarny=True, lukarny_rzedy=1, kominy=False, mur_pruski=True, dwuspad=True, szczyt_mat=None,
                    okno_lekkie=True, rama_mat="deska_ciemna", osc_mat="deska_ciemna")   # IMG_2010: okna w ciemnym drewnie
    if "spichlerz" in nz:                                             # spichrze nad Brdą: mur pruski, dach dwuspadowy 58°
        # IMG_2009 (Grodzka 8): niskie ściany podłużne (ok. 3,3 m) w murze pruskim, ogromny stromy dach z rzędami lukarn,
        # wysokie szczyty w murze pruskim
        return dict(kond=1, h_kond=3.3, parter=3.3, tynk="k_wypelnienie", cokol="rk_cokol", h_cokol=.6,
                    okna=(1.9, .7, .95, 1.2), witryny=False, gzymsy=False, dach="kamienica", dach_mat="dachowka_03", spadek=62,
                    attyka=.15, kalenica_max=40.0, zr="ZAŁ spichlerz wg zdjęć m22–m26, m33–m35", ozdoby=None, parter_mat=None,
                    lukarny=True, lukarny_rzedy=3, kominy=False, mur_pruski=True, dwuspad=True, szczyt_mat=None)
    if "katedra" in nz or "kościół" in nz:
        return dict(kond=1, h_kond=12.0, parter=12.0, tynk="c_sredniowieczna", cokol="rk_cokol", h_cokol=.8, okna=(4.2, 1.5, 6.0, 2.6),
                    witryny=False, gzymsy=False, dach="kamienica", dach_mat="dachowka_03", spadek=55, attyka=.2, kalenica_max=40.0,
                    zr="ZAŁ kościół gotycki z cegły", ozdoby=None, parter_mat=None, lukarny=False, kominy=False, szczyt_mat="c_sredniowieczna")
    if "poczta" in nz:
        tynk, rodzaj = "c_czerwona", "cegla"
    elif "urząd miasta" in nz or "opera" in nz or "lloyd" in nz:
        tynk, rodzaj = "k_bialy", "tynk"
    sp_ = dict(kond=kond, h_kond=hk, parter=p0, tynk=tynk, cokol="rk_cokol", h_cokol=.8, okna=okna,
                witryny=bool(b.get("ulica")) or bool(b.get("dzialka")), gzymsy=True, gzyms_mat="opaska",
                dach="plaski" if duzy else "kamienica", dach_mat=R_.choice(DACHY),
                spadek=R_.choice((38, 42, 45, 48)), attyka=.9 if duzy else .35, kalenica_max=6.5 if P.area < 500 else 4.2, zr=zr,
                ozdoby=None if duzy else (dict(oz, wykusz=False) if P.area >= 1600 else oz),
                parter_mat=("kb" + tynk[1:]) if rodzaj == "tynk" and R_.random() < .7 else (R_.choice(("s_piaskowiec", "s_szary", "s_zamkowy")) if rodzaj == "cegla" and R_.random() < .5 else None),
                lukarny=R_.random() < .75, kominy=True,
                szczyt_mat=tynk if rodzaj != "tynk" else R_.choice(("c_stara", "c_sredniowieczna", "c_czerwona", "c_mieszana", tynk)))
    if b.get("osm") == "w891521266":                                 # 2.12 19:25 Podwale 8 (IMG_3229, 3227): kremowa, 4 kond., bez ozdób
        sp_.update(kond=4, tynk="k_kremowy2", parter_mat=None, ozdoby=None, witryny=False, lukarny=False, dach_mat="dachowka")
        return sp_
    if b.get("osm") == "w139614953":                                 # 2.12 21:10 podwórze za Kręta 3 (satelita 3304–3306: płaski dach);
        # na IMG_3232–3234 i 3239 nic nie wystaje ponad okap skrzydła — był 4-kond. z dachem dwuspadowym i kominami (widoczny)
        sp_.update(kond=3, h_kond=3.3, parter=3.6, tynk="c_czerwona", parter_mat=None, dach="plaski", attyka=.3, witryny=False,
                   ozdoby=None, lukarny=False, kominy=False)
        return sp_
    if b.get("osm") in ("w888739773", "w891521267"):                  # garaże przy Podwale 8 (IMG_3229): parterowe, płaski dach
        sp_.update(kond=1, h_kond=3.0, parter=3.0, tynk="k_kremowy2", parter_mat=None, dach="plaski", attyka=.25, witryny=False,
                   ozdoby=None, lukarny=False, kominy=False, gzymsy=False)
        return sp_
    if b.get("osm") in DLUGA:                                        # 7.12: Długa 1:1 ze zdjęć
        sp_.update(DLUGA[b["osm"]]); return sp_
    if pastel and not ("urząd miasta" in nz or "opera" in nz or "lloyd" in nz or "spichlerz" in nz):
        sp_["tynk"] = pastel[0]; sp_["parter_mat"] = ("kb" + pastel[0][1:]) if pastel[1] else None
        if sp_["szczyt_mat"] == tynk: sp_["szczyt_mat"] = pastel[0]
    if b.get("osm") == balkon_dj.OSM and RYNEK_PIERZEJE[0] is not None and not b.get("oficyna"):
        # 24.11, 14:09 (zdjęcie z nagrania z Rynku): kamienica z balkonem DJ — 4 kondygnacje, 3 osie od Rynku, ochra nad
        # kremowym parterem, naczółki; drzwi balkonowe na II piętrze w środkowej osi (balkon_dj.py)
        sc = balkon_dj.sciana_od_rynku(balkon_dj.obrys(P), RYNEK_PIERZEJE[0])
        sp_.update(kond=balkon_dj.KOND, h_kond=balkon_dj.HK, parter=balkon_dj.P0, tynk="k_ochra", parter_mat="kb_krem",
                   okna=(2.0, 1.1, 2.1, .85), ozdoby=dict(trojkat=True, plyciny=True, lizeny=False, wykusz=False, balkon=False),
                   drzwi_bal=(balkon_dj.PIETRO, 1, 3, (float(sc[3][0]), float(sc[3][2]))),
                   zr="ZAŁ wg zdjęcia z nagrania z Rynku (balkon DJ, 24.11)")
    return sp_


# odcinki asfaltu potwierdzone zdjęciem (osm). 9.12 18:40: Długa przed Podwalem 15 na IMG_3103 to kostka (jak dalej
# Podwale) — próba z asfaltem wycofana
ASFALT_ZDJ = ()
ASFALT_POLE = Polygon()
DEPTAKI = ("w923208219",)            # 9.12: deptak Długiej (pedestrian area) — kostka środkiem, płyty przy domach


def teren(d, bud, W):
    """Płyta Rynku (place/pedestrian area), ulice (bufory wg klasy), chodniki, trawniki, woda Brdy z nabrzeżami."""
    S = Siatka()
    # 1.12 (właściciel 20:39): „te uliczki robisz takie same, szerokie jak normalnie w rzeczywistości, żeby nie były za szerokie”
    # — jezdnia ulic Starówki (living_street: Farna, Jezuicka, Zaułek, Długa…) 4,5 m jak na zdjęciach (IMG_2752, 2723),
    # resztę do lic budynków (obrysy OSM) wypełniają chodniki; nic nie poszerzamy
    szer = {"primary": 14, "secondary": 12, "tertiary": 10, "residential": 7, "service": 5, "unclassified": 6, "living_street": 4.5,
            "pedestrian": 6, "footway": 2.5, "path": 2.0, "cycleway": 2.0, "steps": 2.0}
    jezd, piesze, place, mosty = [], [], [], []
    PARK_O = []; DEPTAK = []
    import drogi_korytarz as DK
    PRZEKROJE = DK.Przekroje([q for q in getattr(bud, "geoms", [bud]) if q.geom_type == "Polygon"])
    JEZD_U = {}
    # 9.12, 18:07 (właściciel: „jedna droga idzie, druga i przez środek się jakaś kreska łączy”): placyk przed parkingiem
    # pl. Kościeleckich (IMG_3103/3104: jasne płyty, stojaki, hulajnogi) — dojazd w922754761 kończy się na parkingu
    PLACYK_KOSC = box(-24.0, -426.0, -14.0, -412.0)
    for u in d["ulice"]:
        if len(u["linia"]) < 2 or u["klasa"] not in szer: continue
        ln = LineString(u["linia"])
        if u.get("obszar") and u["linia"][0] == u["linia"][-1] and len(u["linia"]) > 3:
            place.append(Polygon(u["linia"]).buffer(0))
            if u["osm"] in DEPTAKI: DEPTAK.append(Polygon(u["linia"]).buffer(0))
            continue
        g = ln.buffer(u.get("szer_m", szer[u["klasa"]]) / 2, cap_style=2, join_style=1)      # szer_m: szerokość ze zdjęć (Podwale 5,5)
        # 9.12, 17:46 (właściciel: „drogi albo za wąskie, albo idą krzywo, albo przez dom przechodzą”): ulice lokalne
        # na środku korytarza między fasadami, szerokość z korytarza (drogi_korytarz.py); krótkie dojazdy na podwórza bez zmian
        if u["klasa"] in DK.LOKALNE and "szer_m" not in u and not u.get("most") and not (u["klasa"] == "service" and ln.length < 30.0):
            g = DK.jezdnia(ln, u["klasa"], szer[u["klasa"]], PRZEKROJE, jedno=u.get("jednokier") in ("yes", "-1"))[0]
        if u["klasa"] == "service" and not u.get("nazwa"): g = g.difference(PLACYK_KOSC)    # 18:07: bez drugiej jezdni przez placyk
        JEZD_U[u["osm"]] = g
        if MOST_B[0] is not None and u["osm"] in MOST_B[0]["ids"]: continue          # 2.12: most_bernardynski.py
        if u.get("most") and POLE[0] is not None and ln.length < 8.0 and float(POLE[0](ln.centroid.x, ln.centroid.y)[0]) < -.5:
            TRAPY.append(list(ln.coords)); continue                       # 2.12: trap na barkę (nie most na +0,17 — „szary mur”)
        if u.get("most") in ("yes", "movable", "viaduct"): mosty.append((ln, szer[u["klasa"]], u)); continue
        (piesze if u["klasa"] in ("pedestrian", "footway", "path", "cycleway", "steps") else jezd).append(g)
    for t in d["tereny"]:
        if t["rodzaj"] in ("square",) and len(t["linia"]) > 3: place.append(Polygon(t["linia"]).buffer(0))
        # 8.12 (właściciel o parkingu przy Bernardyńskiej: „wygibas”): parking z OSM w pasach wschodnich to jedna płyta asfaltu
        # (alejki i miejsca), chodnik dopiero dookoła — nie chodniki wokół każdej alejki
        if t["rodzaj"] == "parking" and len(t["linia"]) > 3 and t["linia"][0] == t["linia"][-1] and Polygon(t["linia"]).buffer(0).centroid.x > 160:
            jezd.append(Polygon(t["linia"]).buffer(0))
        # 9.12, 14:17 (właściciel: „Zwróć uwagę na drogi!!!”, IMG_3098/3103): parkingi Starówki (przy Podwalu, za Długą 75)
        # stały jako trawnik — z kostki betonowej jak na zdjęciach (samochody na jasnej kostce, czarne ogrodzenie)
        elif t["rodzaj"] == "parking" and len(t["linia"]) > 3 and t["linia"][0] == t["linia"][-1]:
            q_p = Polygon(t["linia"]).buffer(0); jezd.append(q_p); PARK_O.append(q_p)
    # 9.12 (14:17, „Zwróć uwagę na drogi!!!”): dojazdy do parkingów (service bez nazwy) to część parkingu (IMG_3103: auta
    # na jasnej kostce przy Długiej 75), nie pas asfaltu przez środek
    if PARK_O:
        for u in d["ulice"]:
            if u["klasa"] == "service" and not u.get("nazwa") and len(u["linia"]) > 1 and LineString(u["linia"]).distance(unary_union(PARK_O)) < 2.5:
                PARK_O.append(JEZD_U.get(u["osm"], LineString(u["linia"]).buffer(szer["service"] / 2, cap_style=2, join_style=1)).difference(PLACYK_KOSC))
    piesze += d.get("fartuchy", [])                       # utwardzenia wokół zabytków (Opera Nova: płyty dookoła kręgów, m44)
    # łuki krawężników na narożach skrzyżowań (17:49: „drogi zamiast zaokrąglone są kwadratowe”); jezdnia nigdy w domu
    JEZ = DK.zaokraglij(unary_union(jezd)).intersection(OKNO).difference(W).difference(bud)
    # 9.12 (właściciel 20:12: „droga prosto i płot, i koniec” — nie): zawrotki na ślepych końcach ulic lokalnych przy granicy
    JEZ, zaw_, rap_, pasy_ = DK.zakoncz(JEZ, OKNO, d["ulice"], Y_SZEW, KONCE_OSIEDLA, bud, W, glowne=True)
    PASY_ZAKONCZEN[0] = pasy_                                              # szyny tramwaju kończą się na zawrotce
    for osm_, g_ in zaw_:
        if osm_ in JEZD_U: JEZD_U[osm_] = JEZD_U[osm_].union(g_)          # bruk ulicy obejmuje jej zawrotkę
    ZAKONCZENIA[:] = rap_
    PLAC = unary_union(place).intersection(OKNO).difference(W).difference(bud)
    CHOD = unary_union(piesze + [bud.buffer(2.2, join_style=2), JEZ.buffer(2.6, 16, join_style=1)]).intersection(OKNO).difference(JEZ).difference(W).difference(bud).difference(PLAC)
    NABRZEZE = W.buffer(3.0, join_style=2).difference(W).intersection(OKNO).difference(bud)
    # 9.12: deptak Długiej (OSM pedestrian area, IMG_3080–3098): na całej szerokości kostka granitowa w poziomie jezdni
    # (bez krawężników w środku deptaka), przy domach pas szarych płyt 2 m — nie jedna jasna płyta przez całą ulicę
    # cała zachodnia Długa (Jana Kazimierza – Podwale, IMG_3080–3082) to jedna płaszczyzna: kostka od lica do lica, bez
    # krawężników — w OSM deptak to tylko pas przy północnych domach, jezdnia i chodniki osobno
    KOR_ = box(-160.0, -425.0, -44.0, -345.0)
    DEPTAK += [LineString(u["linia"]).buffer(9.0, cap_style=2).intersection(KOR_) for u in d["ulice"]
               if u.get("nazwa") == "Długa" and len(u["linia"]) > 1 and LineString(u["linia"]).intersects(KOR_)] if DEPTAK else []
    DEP = unary_union(DEPTAK).intersection(OKNO).difference(W).difference(bud) if DEPTAK else Polygon()
    if not DEP.is_empty:
        PLAC = PLAC.difference(DEP); CHOD = CHOD.difference(DEP)
        # wysepki chodnika generatora między placykiem a jezdnią przy Podwalu (na IMG_3098 płyty schodzą do kostki jezdni)
        ISL_ = CHOD.intersection(box(-58.0, -430.0, -40.0, -390.0)).difference(bud.buffer(2.6, join_style=2))
        DEP = DEP.union(ISL_); CHOD = CHOD.difference(ISL_)
        okr_ = [q for q in getattr(CHOD, "geoms", [CHOD]) if q.area < 4.0 and q.intersects(box(-58.0, -430.0, -40.0, -390.0))]
        if okr_: DEP = DEP.union(unary_union(okr_)); CHOD = CHOD.difference(unary_union(okr_))   # okruchy (krawężnik „w powietrzu”)
    # płyty: pas 2 m przy domach (IMG_3080) i cały placyk przy Podwalu przed Długą 74–75 (IMG_3098: jasne płyty)
    # krawędź placyku od jezdni zmierzona na IMG_3098 (rzut na jezdnię z pozy kamery: −47,51/−412,34 → −43,47/−407,78);
    # na wschód od niej kostka jezdni (OSM daje jezdnię węższą niż w rzeczywistości)
    PLACYK_P = Polygon([(-47.51 - 4.04 * 6, -412.34 - 4.56 * 6), (-43.47 + 4.04 * 6, -407.78 + 4.56 * 6),
                        (-43.47 + 4.04 * 6 - 40, -407.78 + 4.56 * 6 + 0), (-47.51 - 4.04 * 6 - 40, -412.34 - 4.56 * 6)])
    PLY_ = DEP.intersection(unary_union([bud.buffer(2.0, join_style=2), box(-58.0, -430.0, -40.0, -390.0).intersection(PLACYK_P).difference(JEZ)])) if not DEP.is_empty else Polygon()
    TRAWA = OKNO.difference(unary_union([JEZ, PLAC, CHOD, W, bud, NABRZEZE, DEP]))
    # w śródmieściu wąskie i małe skrawki zieleni między chodnikiem a jezdnią to w rzeczywistości chodnik (zdjęcia Focha, Gdańska)
    skrawki = [q for q in getattr(TRAWA, "geoms", [TRAWA]) if q.geom_type == "Polygon" and (q.area < 150 or q.area / max(q.length, 1e-6) < 2.0)]
    if skrawki:
        S_ = unary_union(skrawki); TRAWA = TRAWA.difference(S_); CHOD = CHOD.union(S_)
    # 2.12 wieczór (właściciel 18:05–18:07: „drogi, chodniki… nic się nie łączy… zdjęcie z góry masz”): Rybi Rynek, Grodzka
    # i początek Podwala — jezdnie, parkingi i chodniki obrysowane z satelity (rybi_rynek_2023.uklad), bez nawierzchni generatora
    import rybi_rynek_2023 as RR23
    Z_ = RR23.zona().intersection(OKNO); U_ = None
    if not Z_.is_empty:
        U_ = RR23.uklad(W, bud)
        JEZ = JEZ.difference(Z_).union(U_["jezdnie"].intersection(Z_)).difference(W).difference(bud)
        PLAC = PLAC.difference(Z_)
        TRAWA = TRAWA.difference(Z_).union(U_["trawa"].intersection(Z_))
        CHOD = CHOD.difference(Z_).union(Z_.difference(JEZ).difference(W).difference(bud).difference(NABRZEZE).difference(U_["trawa"]))
    # 8.12: wyspa Ronda Jagiellonów — trawnik z krawężnikiem; tory tramwajowe przecinają ją w pasie płyt (torowisko 2,6 m od osi)
    WYSPA_R = wyspa_ronda(d)
    if WYSPA_R is not None and OKNO.contains(WYSPA_R.centroid):
        WYSPA_R = WYSPA_R.difference(JEZ.buffer(.2)).buffer(-.01)
        tor = unary_union([LineString(u["linia"]) for u in d["ulice"] if u.get("klasa") == "tory_tram" and len(u["linia"]) > 1
                           and not u["osm"].startswith("t2_")]).buffer(2.6, 16)                # pętla T2 jedzie jezdnią ronda
        traw_w = WYSPA_R.difference(tor).buffer(-1.0, 16).buffer(1.0, 16)                  # bez wąskich klinów między torami
        traw_w = unary_union([q for q in getattr(traw_w, "geoms", [traw_w]) if q.area > 30]).simplify(.05)
        TRAWA = TRAWA.difference(WYSPA_R).union(traw_w); PLAC = PLAC.difference(WYSPA_R)
        CHOD = CHOD.difference(WYSPA_R).union(WYSPA_R.difference(traw_w).buffer(0))
        print("RONDO JAGIELLONÓW: wyspa %.0f m², trawnik %.0f m²" % (WYSPA_R.area, traw_w.area))

    def plaski(mat, g, y):
        for q in getattr(g, "geoms", [g]):
            if q.is_empty or q.geom_type != "Polygon" or q.area < .05: continue
            if ZASIEG[0] is not None and q.intersects(ZASIEG[0]) and mat != "woda_brda":
                q = q.segmentize(1.5)                                       # 2.12: pole wysokości (teren_wys) przesuwa wierzchołki
            czesci = [q]
            if GESTO[0] is not None and mat != "woda_brda" and q.intersects(GESTO[0]):
                # 2.12 (lewy brzeg do Mostu Bernardyńskiego): wewnątrz dużych trawników i placów punkty co 2,5 m (pole
                # wysokości: skarpy, schody, park), krawędź terenu wzdłuż muru oporowego parkingu (CIECIA)
                if CIECIA: q = q.difference(unary_union(CIECIA).buffer(.03))
                bx0, bz0, bx1, bz1 = q.bounds; czesci = []
                for gx in np.arange(math.floor(bx0 / 2.5) * 2.5, bx1, 2.5):
                    for gz in np.arange(math.floor(bz0 / 2.5) * 2.5, bz1, 2.5):
                        kom = box(gx, gz, gx + 2.5, gz + 2.5)
                        if not GESTO[0].intersects(kom): continue
                        cz = q.intersection(kom.intersection(GESTO[0]))
                        czesci += [p_ for p_ in getattr(cz, "geoms", [cz]) if p_.geom_type == "Polygon" and p_.area > 1e-4]
                rest = q.difference(GESTO[0])
                czesci += [p_ for p_ in getattr(rest, "geoms", [rest]) if p_.geom_type == "Polygon" and p_.area > 1e-4]
            for q in czesci:
                for tri in shapely.constrained_delaunay_triangles(q).geoms:
                    c = [np.array([x, y, z]) for x, z in list(tri.exterior.coords)[:3]]
                    if np.cross(c[1] - c[0], c[2] - c[0])[1] < 0: c[1], c[2] = c[2], c[1]
                    S.tri_list("teren", mat, c, (0., 1., 0.), (1., 0., 0.), [(p[0], p[2]) for p in c], None, [0, 1, 2])
    # krawężnik granitowy 15 cm między jezdnią (0) a chodnikiem/płytą (+0,12), wierzch +0,14, czoła do jezdni
    # 7.12 22:18 (właściciel: „krawężniki… wszędzie”): krawężnik 20 cm także między jezdnią a trawnikiem (i dookoła wyspy ronda)
    # 9.12 16:00: deptak Długiej leży w poziomie jezdni — krawężnik także między nim a chodnikiem/placem (bez krawężnika
    # przy płaszczyznach na różnych wysokościach była szczelina: na renderze niebieska linia nieba, w grze dziura)
    JD_ = JEZ.union(DEP) if not DEP.is_empty else JEZ
    KRAW = JD_.buffer(.2, join_style=2).difference(JD_).intersection(unary_union([CHOD, PLAC, TRAWA]))
    CHOD = CHOD.difference(KRAW); PLAC = PLAC.difference(KRAW); TRAWA = TRAWA.difference(KRAW)
    # płyta Rynku (24.11, zdjęcia 01–04): duże jasne płyty granitowe 0,9 m na drobną fugę, gdzieniegdzie prostokąty
    # z ciemniejszych płyt (2–5 × 1–3 płyty) — bez ceglanych pasów. Prostokąty po fugach tekstury granite_tile_04
    # (kafel 4,5 m = 5 płyt; fugi w x co 0,9 m od 0,43, w z co 0,9 m od 0)
    R_p = random.Random(23); pasy = []
    if not PLAC.is_empty:
        bx0, bz0, bx1, bz1 = PLAC.bounds
        for i in range(int((bx1 - bx0) // .9) + 2):
            for j in range(int((bz1 - bz0) // .9) + 2):
                if R_p.random() > .012: continue
                x0_ = .43 + .9 * (math.floor((bx0 - .43) / .9) + i); z0_ = .9 * (math.floor(bz0 / .9) + j)
                pasy.append(box(x0_, z0_, x0_ + .9 * R_p.randint(2, 5), z0_ + .9 * R_p.randint(1, 3)))
    PAS = PLAC.intersection(unary_union(pasy)) if pasy else Polygon(); PLAC = PLAC.difference(PAS)
    GLOWNE = unary_union([LineString(u["linia"]).buffer(szer[u["klasa"]] / 2 + .3, cap_style=2, join_style=1) for u in d["ulice"]
                          if len(u["linia"]) > 1 and u["klasa"] in ("primary", "secondary", "tertiary")])
    # 9.12 18:07 („jedna droga idzie, druga…”): bruk na całej jezdni z korytarza (drogi_korytarz.py), z łukami na narożach —
    # dotąd pas wzdłuż linii OSM, a reszta poszerzonej jezdni zostawała asfaltem obok
    ASFALT_STREFA = ASFALT_POLE.intersection(JEZ) if not ASFALT_POLE.is_empty else Polygon()
    BRUK = unary_union([(JEZD_U[u["osm"]].buffer(DK.PROMIEN + .5) if u["osm"] in JEZD_U else
                         LineString(u["linia"]).buffer(u.get("szer_m", szer[u["klasa"]]) / 2, cap_style=1, join_style=1)) for u in d["ulice"]
                        if len(u["linia"]) > 1 and u["klasa"] in ("residential", "living_street", "unclassified", "pedestrian") and not u.get("obszar")
                        and (u.get("nazwa") or "") and not u.get("asfalt_2023") and u["osm"] not in ASFALT_ZDJ]).intersection(JEZ).difference(GLOWNE).difference(ASFALT_STREFA)     # bez bruku na głównych (22:44); Grodzka 2023: asfalt
    PARK_K = Polygon()
    if U_ is not None:                                              # 2.12: w strefie Rybiego Rynku bruk tylko na Podwalu, parking z kostki
        PARK_K = U_["parking_kostka"].intersection(JEZ)
        BRUK = BRUK.difference(Z_).union(U_["bruk"].intersection(JEZ).intersection(Z_)).difference(PARK_K)
    ZEB = []
    J = Point(*SKRZYZOWANIE)
    for u in d["ulice"]:
        if u["klasa"] not in ("primary", "secondary", "tertiary") or len(u["linia"]) < 2: continue
        ln = LineString(u["linia"])
        if ln.distance(J) > 20: continue
        for odl in (14.0,):
            s0 = ln.project(J)
            for s_ in (s0 - odl, s0 + odl):
                if s_ < 0 or s_ > ln.length: continue
                p = np.array(ln.interpolate(s_).coords[0]); p2 = np.array(ln.interpolate(min(ln.length, s_ + .5)).coords[0]) if s_ + .5 <= ln.length else p + (p - np.array(ln.interpolate(s_ - .5).coords[0]))
                tt = (p2 - p) / max(np.linalg.norm(p2 - p), 1e-6); nn = np.array([-tt[1], tt[0]])
                for k in range(-12, 13):                           # pasy 0,5 m co 1,0 m w poprzek jezdni, długość 4 m
                    c = p + nn * k * 1.0
                    ZEB.append(Polygon([tuple(c - nn * .25 - tt * 2), tuple(c + nn * .25 - tt * 2), tuple(c + nn * .25 + tt * 2), tuple(c - nn * .25 + tt * 2)]))
    if U_ is not None:                                              # 2.12: parking Rybiego Rynku (2023), linie miejsc postojowych
        ZEB.append(RR23.znaki(W).intersection(JEZ))
    ZEBRA = unary_union(ZEB).intersection(JEZ) if ZEB else Polygon()
    JEZ_PELNA = JEZ                                   # cała jezdnia (z zebrami i przejazdami) — do czół krawężnika
    JEZ = JEZ.difference(ZEBRA)
    # 24.11 (zdjęcia 11 i 13, Focha): drogi rowerowe z czerwonego asfaltu — na chodniku i przejazdy przez jezdnię
    # (OSM highway=cycleway, szer. 2 m); wycięte z asfaltu, zebry i kostki (bez nakładania płaszczyzn)
    ROW = unary_union([LineString(u["linia"]).buffer(1.0, cap_style=2, join_style=1) for u in d["ulice"]
                       if u["klasa"] == "cycleway" and len(u["linia"]) > 1 and not u.get("most")]).intersection(OKNO).difference(W) \
        if any(u["klasa"] == "cycleway" for u in d["ulice"]) else Polygon()
    ROW_J = ROW.intersection(JEZ_PELNA); ROW_C = ROW.intersection(CHOD)
    ZEBRA = ZEBRA.difference(ROW); JEZ = JEZ.difference(ROW_J); CHOD = CHOD.difference(ROW_C); BRUK = BRUK.difference(ROW_J)
    # 1.12 (20:39): uliczki piesze Starówki (Niedźwiedzia, Stefana Batorego, Jana Kazimierza…, OSM sett): środkiem jezdnia
    # z kostki rzędowej, przy budynkach chodnik z płyt 1,8 m, przy zieleni 2,2 m (IMG_2719, 2726, 2715); szerokość = między licami
    ULICZKI = unary_union([LineString(u["linia"]).buffer(6.0, cap_style=2, join_style=1) for u in d["ulice"]
                           if len(u["linia"]) > 1 and u["klasa"] == "pedestrian" and u.get("nazwa") not in (None, "Stary Rynek", "Mostowa")
                           and not u.get("obszar") and u.get("nawierzchnia") in ("sett", None)])
    BRUK_P = ULICZKI.difference(Z_).intersection(CHOD).difference(bud.buffer(1.8, join_style=2)).difference(TRAWA.buffer(2.2, join_style=2)).buffer(-.3).buffer(.3)
    BRUK_P = BRUK_P.intersection(CHOD); CHOD = CHOD.difference(BRUK_P)
    for q_ in d.get("bez_trawy", []):                               # 1.12: przed pierzeją południową płyty placu, nie trawnik (IMG_2667–2668)
        z_ = TRAWA.intersection(q_); TRAWA = TRAWA.difference(q_); PLAC = PLAC.union(z_)
    for mat_, q_ in d.get("nawierzchnie", []):                     # 1.12: przed pierzeją wschodnią (pierzeja_wsch.przed_pierzeja)
        q_ = q_.intersection(OKNO).difference(bud)
        try: q_ = q_.difference(KRAW)                               # 2.12: bez nakładania na krawężnik
        except Exception:
            try: q_ = q_.buffer(0).difference(KRAW.buffer(.003, join_style=2))
            except Exception: q_ = unary_union([p_.difference(KRAW_P) for p_ in getattr(q_, "geoms", [q_]) for KRAW_P in [KRAW.buffer(.01, join_style=2).simplify(.005)]])
        PLAC = PLAC.difference(q_); CHOD = CHOD.difference(q_); PAS = PAS.difference(q_); TRAWA = TRAWA.difference(q_); BRUK_P = BRUK_P.difference(q_)
        NABRZEZE = NABRZEZE.difference(q_)                          # 2.12: pomost nad Brdą do samej krawędzi (bez dwóch płaszczyzn)
        plaski(mat_, q_.simplify(.02), .12)
    plaski("rynek_bruk", BRUK_P.simplify(.05), .12)
    STAR = Point(-180.4, -262.6).buffer(85.0)                       # Starówka wokół Rynku: chodniki z szarych płyt granitowych (IMG_2750–2752)
    plaski("pz_plyty", CHOD.intersection(STAR).simplify(.05), .12); CHOD_RYS = CHOD.difference(STAR)
    plaski("droga_rowerowa", ROW_J.simplify(.05), 0.0)
    plaski("droga_rowerowa", ROW_C.simplify(.05), .12)
    plaski("linia_biala", ZEBRA.simplify(.01), 0.0)
    STAR_J = Point(-180.4, -262.6).buffer(85.0)                      # 1.12 (20:43, IMG_2752): jezdnie Starówki z kostki rzędowej jak wokół Rynku
    PARK_K = PARK_K.union(unary_union(PARK_O).intersection(JEZ).difference(BRUK)) if PARK_O else PARK_K
    # 9.12 18:20: jezdnia przy parkingu pl. Kościeleckich (resztki dojazdów) — jasna kostka parkingu, nie wąskie pasy asfaltu
    PARK_KOSC = [q for q in PARK_O if q.distance(Point(-8.0, -395.0)) < 12.0]
    if PARK_KOSC: PARK_K = PARK_K.union(JEZ.intersection(unary_union(PARK_KOSC).buffer(4.0)).difference(BRUK).difference(ASFALT_STREFA))
    plaski("asfalt", JEZ.difference(BRUK).difference(STAR_J).difference(PARK_K).difference(DEP).simplify(.05), 0.0)
    plaski("rr_parking", PARK_K.intersection(JEZ).simplify(.05), 0.0)
    plaski("bruk", BRUK.difference(STAR_J).difference(DEP).simplify(.05), 0.0)
    plaski("rynek_bruk", JEZ.intersection(STAR_J).simplify(.05), 0.0)
    if not DEP.is_empty:
        plaski("dl_plyty", PLY_.simplify(.05), 0.0); plaski("bruk", DEP.difference(PLY_).simplify(.05), 0.0)
    plaski("rynek_plyty", PLAC.simplify(.05), .12)
    plaski("rynek_pas", PAS.simplify(.05), .12)
    STREFA_DL = box(-170.0, -440.0, 10.0, -340.0)                    # 9.12 16:00: chodniki Długiej i Podwala jasnoszare (IMG_3103)
    plaski("dl_chodnik", CHOD_RYS.intersection(STREFA_DL).simplify(.05), .12); CHOD_RYS = CHOD_RYS.difference(STREFA_DL)
    plaski("kostka", CHOD_RYS.simplify(.05), .12)
    plaski("krawoznik", KRAW.simplify(.02), .14)
    plaski("nabrzeze", NABRZEZE.simplify(.05), .12)
    plaski("trawa", TRAWA.simplify(.1), .11)
    TRAWNIK[0] = TRAWA
    Wd_ = WODA[0]
    if Wd_ is not None:                                            # 2.12: górna woda nad Jazem Farnym, dolna od jazu na wschód
        if not Wd_.G.is_empty: plaski("woda_brda", W.intersection(Wd_.G).simplify(.1), TW.POZIOM_GORNY)
        plaski("woda_brda", W.difference(Wd_.G).simplify(.1), TW.POZIOM_DOLNY)
    else:
        plaski("woda_brda", W.simplify(.1), POZIOM_WODY)
    JDP_ = JEZ_PELNA.union(DEP).buffer(.02) if not DEP.is_empty else JEZ_PELNA.buffer(.02)   # 9.12: czoła także od deptaka
    for q in getattr(KRAW.simplify(.02), "geoms", [KRAW]):                 # czoła krawężnika (0 → +0,14)
        if q.is_empty or q.geom_type != "Polygon": continue
        for ring in [q.exterior] + list(q.interiors):
            pts = list(ring.coords)
            for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
                a = np.array([x0, 0., z0]); b_ = np.array([x1, 0., z1]); L = float(np.linalg.norm(b_ - a))
                if L < .03: continue
                t = (b_ - a) / L; n = nrm(np.cross(UP, t))
                if q.buffer(.001).contains(Point(*(((a + b_) / 2 + n * .05)[[0, 2]]))): n = -n
                if not JDP_.contains(Point(*(((a + b_) / 2 + n * .05)[[0, 2]]))): continue   # tylko od jezdni i deptaka (też przy zebrze i przejeździe)
                S.quad("teren", "krawoznik", a, b_, b_ + UP * .14, a + UP * .14, kier=n)
    # mur nabrzeża: od wody (−1,6) do bulwaru (+0,15), granitowy, po obwodzie wody (bez odcinków na krawędzi okna).
    # 24.11, 11:24 (właściciel, zdjęcie z Mostowej: „zabarykadowana droga?”): pod mostami i przy ich przyczółkach bez
    # granitowej krawędzi, balustrady i pochwytu — inaczej przegradzały jezdnię mostu w poprzek (a pochwyt z kolizją w grze)
    # 2.12: końce dróg mostu leżą dokładnie na przyczółku — płaski koniec bufora zostawiał balustradę nabrzeża W POPRZEK
    # wjazdu na Most Staromiejski („barierki na moście”); zaokrąglone końce + domknięcie szczelin między drogami mostu
    # 7.12 (właściciel na moście w grze: „tu jest coś, bo nie idzie jechać”, „tam były płotki i ty ich w całości nie usunąłeś”):
    # bufor jezdni + 2,2 m nie obejmował szerokich chodników pomostu (mosty_scal) — balustrada nabrzeża, pochwyt i granitowa
    # krawędź 25 cm zostawały W POPRZEK chodników mostu (z −95 … −85); bufor do pełnej szerokości pomostu (jezdnia/2 + 5,5 m)
    POD_MOSTEM = (unary_union([ln.buffer(w / 2 + 5.5, cap_style=1, join_style=2) for (ln, w, u) in mosty])
                  .buffer(.6, join_style=2).buffer(-.6, join_style=2)) if mosty else Polygon()
    # 2.12: brzegi zagęszczone co 1,5 m (pole wysokości przesuwa wierzchołki — długi odcinek muru nie może być jedną płytą)
    for q in getattr(W.segmentize(1.5), "geoms", [W.segmentize(1.5)]):
        if q.is_empty: continue
        for ring in [q.exterior] + list(q.interiors):
            pts = list(ring.coords)
            for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
                a = np.array([x0, 0., z0]); b_ = np.array([x1, 0., z1]); L = float(np.linalg.norm(b_ - a))
                if L < .05 or not OKNO.buffer(-.5).contains(Point((x0 + x1) / 2, (z0 + z1) / 2)): continue
                t = (b_ - a) / L; n = nrm(np.cross(UP, t)); m = (a + b_) / 2 + n * .3
                if not W.contains(Point(m[0], m[2])): n = -n                       # ściana patrzy na wodę
                yw = Wd_.p1((x0 + x1) / 2, (z0 + z1) / 2) if Wd_ is not None else POZIOM_WODY
                S.quad("teren", "mur_nabrzeza", a + UP * (yw - .1), b_ + UP * (yw - .1), b_ + UP * .12, a + UP * .12, kier=n)
                reszta = LineString([(x0, z0), (x1, z1)]).difference(POD_MOSTEM)       # odcinki poza mostami
                for cz in getattr(reszta, "geoms", [reszta]):
                    if cz.is_empty or cz.geom_type != "LineString" or cz.length < .3: continue
                    (u0, w0), (u1, w1) = cz.coords[0], cz.coords[-1]
                    a = np.array([u0, 0., w0]); Lc = float(math.hypot(u1 - u0, w1 - w0))
                    sr_ = Point((u0 + u1) / 2, (w0 + w1) / 2)
                    if any(q_.contains(sr_) for q_ in BEZ_KRAWEDZI): continue           # 2.12: schody Spichlernej (spichlerna.py)
                    if MOST_B[0] is not None and POLE[0] is not None and MOST_B[0]["P"].buffer(.5).contains(sr_) \
                            and float(POLE[0](sr_.x, sr_.y)[0]) > .5: continue          # 2.12: nasyp pod Mostem Bernardyńskim
                    # krawędź z granitu 25 cm + żeliwna balustrada (zdjęcia m14, m34–m36), słupki co ok. 2,4 m
                    S.box("teren", "mur_nabrzeza", a + UP * .12 - t * .01, t, UP, -n, Lc + .02, .25, .4)
                    e = a - n * .2 + UP * .37
                    if any(q_.contains(sr_) for q_ in BEZ_BALUSTRADY): continue         # 2.12: nabrzeże dolne przy barce
                    if SPICHLERNA_BAL.contains(Point((u0 + u1) / 2, (w0 + w1) / 2)):   # 2.12 (IMG_2872–2873): biała balustrada z tralek
                        import pierzeja_pld as _PLD
                        _PLD.tralki_pas(S, "teren", e - UP * .0 + n * .02, t, -n, Lc, h=1.0, mat="most_kamien", krok=.22, gr=.28)
                        continue
                    S.quad("teren", "balustrada_kuta", e, e + t * Lc, e + t * Lc + UP * 1.0, e + UP * 1.0, uv_o=e, kier=n)
                    # pochwyt (24.11, gra: kolizja wzdłuż nabrzeża — postać nie wpada do Brdy między słupkami)
                    S.box("teren", "latarnia_czarna", e + UP * 1.0 - n * .03 - t * .01, t, UP, n, Lc + .02, .05, .06)
                    for k_ in np.arange(0, Lc, 2.4):
                        S.box("teren", "latarnia_czarna", e + t * k_ - t * .04 - n * .04, t, UP, n, .08, 1.06, .08)
    if os.environ.get("DUMP_TEREN"):                                 # podgląd planu nawierzchni (narzędzie, nie gra)
        import pickle
        with open(os.environ["DUMP_TEREN"], "wb") as f_:
            pickle.dump(dict(JEZ=JEZ, BRUK=BRUK, PARK_K=PARK_K, DEP=DEP, PLY=PLY_, CHOD=CHOD, PLAC=PLAC, TRAWA=TRAWA, KRAW=KRAW, bud=bud), f_)
    return S, {"jezdnie": round(JEZ.area), "rynek": round(PLAC.area), "chodniki": round(CHOD.area), "trawa": round(TRAWA.area), "woda": round(W.area)}, mosty, (PLAC.union(PAS), CHOD.union(PLY_), NABRZEZE)   # Długa: latarnie na płytach przy domach (bez ogródków placu)


SPICHLERNA_BAL = Polygon()    # 2.12 (IMG_2943–2962): taras z tralkami i schody buduje spichlerna.py, nabrzeże dolne bez balustrady
BEZ_KRAWEDZI = []             # odcinki muru nabrzeża bez granitowej krawędzi i balustrady generatora (spichlerna.py)
BEZ_BALUSTRADY = []           # odcinki z krawędzią, bez balustrady (nabrzeże przy barce Lemara)
WODA = [None]                 # teren_wys.Woda: poziom wody w punkcie (górna nad Jazem Farnym, dolna dalej)
TRAPY = []                    # 2.12: krótkie kładki OSM na obniżonym nabrzeżu (trap na barkę Lemara) — barka_lemara.trap
POLE = [None]                 # 2.12: pole wysokości (teren_wys.Pole) — dla teren() przy moście
MOST_B = [None]               # 2.12: Most Bernardyński (most_bernardynski.dane) — budowany osobno, wysoko nad promenadą
ZASIEG = [None]               # obszar pola wysokości (teren_wys.Pole.zasieg): tam nawierzchnie zagęszczone co 1,5 m
GESTO = [None]                # 2.12: lewy brzeg do Mostu Bernardyńskiego — nawierzchnie dzielone siatką 2,5 m (grodzka_brzeg)
CIECIA = []                   # 2.12: linie krawędzi terenu (mur oporowy parkingu przy Nowych Spichrzach)
POZIOM_WODY = -2.4                    # lustro Brdy 2,5 m pod bulwarem (zdjęcia m15–m16, m28: wysokie nabrzeża, prześwit pod mostem)
TRAWNIK = [None]                      # pole trawy z teren() — maska kęp trawy 3D w grze


def zapisz_maske_trawy(trawa, drzewa, plik, y=.11, krok=.32):
    """Maska trawnika Rynku dla trawy 3D w grze (BraxClaudeTrawaMaska, ten sam format co osiedle_bdg/osiedle.py:
    'BTM1', float32 x0 z0 krok y, int32 szer wys, bity od z0, bit = x % 8), bez pierścieni ziemi pod drzewami (0,8 m)."""
    import gzip, struct
    from PIL import Image, ImageDraw
    x0m, z0m, x1m, z1m = trawa.bounds
    gx0, gz0 = O[0] + x0m * K, O[1] + z0m * K
    W_ = int(math.ceil((x1m - x0m) * K / krok)) + 1; H = int(math.ceil((z1m - z0m) * K / krok)) + 1
    img = Image.new("1", (W_, H), 0); dr = ImageDraw.Draw(img)
    px = lambda x, z: ((O[0] + x * K - gx0) / krok, (O[1] + z * K - gz0) / krok)
    for g in getattr(trawa, "geoms", [trawa]):
        if g.is_empty or g.geom_type != "Polygon": continue
        dr.polygon([px(x, z) for x, z in g.exterior.coords], fill=1)
        for r in g.interiors: dr.polygon([px(x, z) for x, z in r.coords], fill=0)
    for (x, z, *_) in drzewa:
        cx, cz = px(x, z); rr = .8 * K / krok; dr.ellipse((cx - rr, cz - rr, cx + rr, cz + rr), fill=0)
    bity = np.packbits(np.asarray(img, dtype=np.uint8), axis=1, bitorder="little")
    with gzip.open(plik, "wb") as f:
        f.write(b"BTM1" + struct.pack("<4f2i", gx0, gz0, krok, y * K, bity.shape[1] * 8, H)); f.write(bity.tobytes())
    return W_, H


MOST_BAL = [0, 0.0]          # Most Staromiejski: przęseł balustrady, długość (log)


def mosty_scal(S, mosty, W, d=None):
    """Mosty nad Brdą (zdjęcia m14, m28–m38). Wszystkie drogi bridge=* zespołu (Mostowa + chodniki jako osobne drogi OSM)
    scalone w jeden pomost — bez nakładających się płyt. Wierzch +0,17; jezdnia mostu Staromiejskiego (Mostowa) z kostki
    granitowej, chodniki z płyt; czoło: jasna żelbetowa belka z łagodnym łukiem spodu (1,3 m przy przyczółkach, 0,8 m
    w środku, m28); żeliwna balustrada ze wzorem trójkątów i kół (m37–m38), słupki co 2 m; latarnie na obu końcach i w środku."""
    if not mosty: return 0
    # 2.12 (właściciel: „na moście jakieś barierki… wypierdalaj to”): chodnik wschodni Mostu Staromiejskiego to w OSM osobna
    # droga 15 cm od jezdni — powstawały dwa pomosty z balustradami POŚRODKU mostu. Szczeliny < 1,2 m domykane: jeden pomost.
    POM = unary_union([ln.buffer(w / 2 + 1.0, cap_style=2, join_style=2) for (ln, w, u) in mosty])
    POM = POM.buffer(.6, join_style=2).buffer(-.6, join_style=2).intersection(OKNO)
    n_ = 0
    for q in getattr(POM, "geoms", [POM]):
        if q.geom_type != "Polygon" or q.area < 5: continue
        q = q.simplify(.1); n_ += 1
        # oś mostu: najdłuższa droga zespołu; łuk spodu wg położenia wzdłuż osi
        osie = [ln for (ln, w, u) in mosty if ln.intersects(q)]
        os_ = max(osie, key=lambda l: l.length) if osie else LineString(q.minimum_rotated_rectangle.exterior.coords[:2])
        Lb = max(os_.length, 1.0)
        spod = lambda x, z: .17 - (.8 + .5 * (2 * abs(os_.project(Point(x, z)) / Lb - .5)) ** 2)
        mostowa = any((u.get("nazwa") or "") == "Mostowa" for (ln, w, u) in mosty if ln.intersects(q))
        JEZ_M = unary_union([ln.buffer(3.0, cap_style=2) for (ln, w, u) in mosty if ln.intersects(q) and u["klasa"] in ("pedestrian", "residential", "tertiary", "secondary")]).intersection(q) if mostowa else Polygon()
        # 24.11 (m34–m36, IMG_2013): most Staromiejski cały w jasnych płytach granitowych — jezdnia też, odcięta od chodników
        # dwoma pasami ciemniejszego granitu 0,3 m (bez kostki i bez bruku); pozostałe mosty bez zmian
        if mostowa and not JEZ_M.is_empty:
            PAS_M = JEZ_M.boundary.buffer(.15, cap_style=2).intersection(q)
            # 2.12 (IMG_2869–2871, 2880): jezdnia z kostki granitowej, krawężniki z jasnego granitu, przy nich od chodnika
            # odwodnienie liniowe (rdzawa kratka 0,16 m), chodniki z dużych płyt
            ODW_M = JEZ_M.buffer(.31, cap_style=2, join_style=2).difference(JEZ_M.buffer(.15, cap_style=2, join_style=2)).intersection(q)
            czesci = ((JEZ_M.difference(PAS_M), "most_kostka"), (PAS_M, "rynek_pas"), (ODW_M.difference(PAS_M), "most_odwodnienie"),
                      (q.difference(JEZ_M).difference(PAS_M).difference(ODW_M), "rynek_plyty"))
        else:
            czesci = ((JEZ_M, "bruk"), (q.difference(JEZ_M) if not JEZ_M.is_empty else q, "kostka"))
        for (cz, mat) in czesci:
            for part in getattr(cz, "geoms", [cz]):
                if part.is_empty or part.geom_type != "Polygon": continue
                for tri in shapely.constrained_delaunay_triangles(part).geoms:
                    c = [np.array([x, .17, z]) for x, z in list(tri.exterior.coords)[:3]]
                    if np.cross(c[1] - c[0], c[2] - c[0])[1] < 0: c[1], c[2] = c[2], c[1]
                    S.tri_list("mosty", mat, c, (0., 1., 0.), (1., 0., 0.), [(p_[0], p_[2]) for p_ in c], None, [0, 1, 2])
        for tri in shapely.constrained_delaunay_triangles(q).geoms:          # spód: łuk
            c = [np.array([x, spod(x, z), z]) for x, z in list(tri.exterior.coords)[:3]]
            if np.cross(c[1] - c[0], c[2] - c[0])[1] > 0: c[1], c[2] = c[2], c[1]
            S.tri_list("mosty", "beton_most", c, (0., -1., 0.), (1., 0., 0.), [(p_[0], p_[2]) for p_ in c], None, [0, 1, 2])
        pts = list(shapely.geometry.polygon.orient(q, 1.0).exterior.coords)
        Wb = W.buffer(.5); lat_ = []; odc_ = []
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            a_ = np.array([x0, 0., z0]); b_ = np.array([x1, 0., z1]); L = float(np.linalg.norm(b_ - a_))
            if L < .05: continue
            t = (b_ - a_) / L; n = nrm(np.cross(UP, t))                      # CCW: zewnętrze po prawej = n
            if q.contains(Point(*((a_ + b_) / 2 + n * .3)[[0, 2]])): n = -n
            m = max(1, int(L // 1.5))                                         # czoło belki z łukiem spodu
            for k in range(m):
                p0 = a_ + t * L * k / m; p1 = a_ + t * L * (k + 1) / m
                S.quad("mosty", "beton_most", p0 + UP * spod(p0[0], p0[2]), p1 + UP * spod(p1[0], p1[2]), p1 + UP * .17, p0 + UP * .17, kier=n)
            if not Wb.contains(Point((x0 + x1) / 2, (z0 + z1) / 2)): continue  # balustrada tylko nad wodą
            if not W.contains(Point(*((a_ + b_) / 2 + n * .8)[[0, 2]])): continue  # i tylko na bokach (za krawędzią woda), nie w poprzek wjazdu
            if mostowa:                                                     # Most Staromiejski: balustrada żeliwna 3D (2.12)
                odc_.append((a_, b_, n)); continue
            e = a_ - n * .12 + UP * .17
            S.quad("mosty", "balustrada_most", e, e + t * L, e + t * L + UP * 1.0, e + UP * 1.0, uv_o=e, kier=n)
            S.box("mosty", "latarnia_czarna", e + UP * 1.0 - n * .05, t, UP, n, L, .06, .1)
            for k in np.arange(0, L, 2.0): S.box("mosty", "latarnia_czarna", e + t * k - t * .05 - n * .05, t, UP, n, .1, 1.06, .1)
            if L > 6: lat_ += [(a_ - n * .5, math.atan2(t[2], t[0])), ((a_ + b_) / 2 - n * .5, math.atan2(t[2], t[0]))]
        if odc_:
            import most_balustrada as MB
            MOST_BAL[:] = list(MB.balustrady_mostu(S, "mosty_balustrada", odc_, .17))
            print("MOST_STAROMIEJSKI balustrada: przęseł %d, długość %.1f m" % tuple(MOST_BAL),
                  [((round(a_[0], 1), round(a_[2], 1)), (round(b_[0], 1), round(b_[2], 1))) for a_, b_, _ in odc_])
        zaj = []
        for (p_, ob) in lat_:                                                 # latarnie na moście (końce i środek)
            if any(np.hypot(p_[0] - z_[0], p_[2] - z_[2]) < 10 for z_ in zaj): continue
            zaj.append(p_); latarnia(S, p_[0], p_[2], .17, ob)
    # „Przechodzący przez rzekę” (OSM, 25 m od mostu): lina nad Brdą między dwoma masztami na nabrzeżach; figura —
    # model właściciela (paczka szyfrowana) wstawiana w grze w punkcie liny (rynek_punkty.json → linoskoczek)
    return n_


H_LINY = 2.8     # 2.12 (właściciel 01:56: „figurka nad Brdą wisi w grze za wysoko — obniżyć”): było 7,6 m nad bulwarem (10 m nad wodą);
                 # 2.12 noc: dolna Brda 4,4 m pod bulwarem — lina 7,2 m nad wodą, ~2,6 m nad jezdnią mostu (IMG_2953–2954)


def lina_linoskoczka(S, d, W, H=None):
    """Lina nad Brdą w punkcie OSM „Przechodzący przez rzekę”, równoległa do osi mostu Mostowa, H_LINY nad bulwarem
    (7,4 m nad lustrem wody); w grze stopy figury stawiane na linie (BraxBydgoszcz: najniższy punkt modelu = lina)."""
    pk = [p for p in d["punkty"] if (p["tagi"].get("name") or "").startswith("Przechodzący")]
    most = [u for u in d["ulice"] if (u.get("nazwa") or "") == "Mostowa" and u.get("most")]
    if not pk or not most: return None
    c = np.array(pk[0]["xz"]); m0, m1 = np.array(most[0]["linia"][0]), np.array(most[0]["linia"][-1]); kier = (m1 - m0) / np.linalg.norm(m1 - m0)
    ln = LineString([tuple(c - kier * 60), tuple(c + kier * 60)]); cz = ln.intersection(W)
    if cz.is_empty: return None
    seg = max(getattr(cz, "geoms", [cz]), key=lambda g_: g_.distance(Point(*c)) * -1)
    (x0, z0), (x1, z1) = seg.coords[0], seg.coords[-1]
    a = np.array([x0, 0., z0]) - np.array([kier[0], 0, kier[1]]) * .8; b = np.array([x1, 0., z1]) + np.array([kier[0], 0, kier[1]]) * .8   # 2.12: maszty tuż za balustradą
    for p_ in (a, b):                                                     # 2.12: maszt od gruntu (taras / nabrzeże niżej)
        hg = float(H(p_[0], p_[2])[0]) if H is not None else 0.0
        S.rura("lina", "latarnia_czarna", p_ + UP * (.12 + hg), p_ + UP * (H_LINY + .6), .11, seg=8)
    S.rura("lina", "szyna", a + UP * H_LINY, b + UP * H_LINY, .015, seg=4)
    mid = (a + b) / 2
    return [round(mid[0], 2), H_LINY, round(mid[2], 2)], [round(float(kier[0]), 3), round(float(kier[1]), 3)]


def latarnia(S, x, z, y=.12, obrot=0.0):
    """Latarnia stylowa jak na Rynku i nabrzeżach (zdjęcia 02, m14, m34): czarny słup z cokołem, poprzeczka na 4,0 m
    z dwiema latarniami (klosz w ramce, daszek)."""
    g = "latarnie"; p = np.array([x, y, z]); t = np.array([math.cos(obrot), 0., math.sin(obrot)]); n = nrm(np.cross(UP, t))
    S.rura(g, "latarnia_czarna", p, p + UP * .7, .13, seg=8)
    S.rura(g, "latarnia_czarna", p + UP * .7, p + UP * 4.15, .065, seg=8)
    S.box(g, "latarnia_czarna", p + UP * 3.95 - t * .7 - n * .03, t, UP, n, 1.4, .06, .06)
    for s_ in (-1, 1):
        c = p + t * s_ * .62 + UP * 3.5
        rog = lambda r, h: [c + UP * h + (t * i + n * j) * r for (i, j) in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        d0, d1, d2 = rog(.09, 0), rog(.16, .46), rog(.21, .52)            # klosz: wąski u dołu, szeroki u góry
        for k in range(4):
            a0, a1 = d0[k], d0[(k + 1) % 4]; b0, b1 = d1[k], d1[(k + 1) % 4]; kk = nrm((a0 + a1) / 2 - c - UP * (a0[1] - c[1]))
            S.quad(g, "klosz", a0, a1, b1, b0, kier=kk)
            S.box(g, "latarnia_czarna", a0 - (t + n) * .012, t, UP, n, .024, .48, .024)     # narożne pręty
        S.quad(g, "latarnia_czarna", *d0[::-1], kier=-UP)
        top = c + UP * .78
        for k in range(4):                                                  # daszek: ostrosłup z okapem
            a0, a1 = d2[k], d2[(k + 1) % 4]; kk = nrm((a0 + a1) / 2 - c - UP * .52) + UP
            S.tri_list(g, "latarnia_czarna", [a0, a1, top] if np.dot(np.cross(a1 - a0, top - a0), kk) > 0 else [a0, top, a1], nrm(kk), nrm(a1 - a0), [(0, 0), (.4, 0), (.2, .3)], None, [0, 1, 2])
        S.quad(g, "latarnia_czarna", *d2[::-1], kier=-UP)
        S.box(g, "latarnia_czarna", c - t * .02 - n * .02 + UP * .52, t, UP, n, .04, .45, .04)   # wieszak do poprzeczki


def lawka(S, x, z, kier, y=.12):
    """Ławka parkowa: żeliwne boki, siedzisko i oparcie z desek."""
    g = "lawki"; p = np.array([x, y, z]); t = np.array([math.cos(kier), 0., math.sin(kier)]); n = nrm(np.cross(UP, t))
    for s_ in (-.8, .74):
        S.box(g, "latarnia_czarna", p + t * s_ - n * .25, t, UP, n, .06, .45, .5)
        S.box(g, "latarnia_czarna", p + t * s_ - n * .3 + UP * .45, t, UP, n, .06, .45, .06)
    S.box(g, "lawka_drewno", p - t * .85 - n * .25 + UP * .45, t, UP, n, 1.7, .05, .48)
    S.box(g, "lawka_drewno", p - t * .85 - n * .32 + UP * .55, t, UP, -n, 1.7, .38, .04)


def ogrodek(S, a, t, n, L, R_):
    """Ogródek kawiarni przed kamienicą (zdjęcia 02–03): pas 1,6–6,2 m od fasady, parasole z płótna (część złożonych),
    stoliki z krzesłami, niski płotek z żeliwnej balustrady i drewniane donice z krzewami na rogach."""
    g = "ogrodki"; d0, d1 = 1.6, 6.2; y = .12
    P = lambda u, d: a + t * u + n * d + UP * y
    m = max(1, int((L - 1.0) // 3.6))
    for i in range(m):
        u = (L - (m - 1) * 3.6) / 2 + i * 3.6; c = P(u, (d0 + d1) / 2)
        R_.random(); otw = True; h = 2.55                          # 8.12 (właściciel 21:37): wszystkie parasole otwarte (było 55 %)
        S.rura(g, "meble_ogrodka", c, c + UP * h, .025, seg=6)
        if otw:                                                    # czasza 8-kątna, 3 × 3 m, spadek 0,45 m
            r = 1.55
            for k in range(8):
                a0 = k * math.pi / 4; a1 = (k + 1) * math.pi / 4
                p0 = c + UP * (h - .45) + np.array([math.cos(a0) * r, 0, math.sin(a0) * r])
                p1 = c + UP * (h - .45) + np.array([math.cos(a1) * r, 0, math.sin(a1) * r])
                tp = c + UP * h
                for kk in (UP, -UP):
                    q = [p0, p1, tp] if np.dot(np.cross(p1 - p0, tp - p0), kk) > 0 else [p0, tp, p1]
                    S.tri_list(g, "parasol", q, kk, nrm(p1 - p0), [(0, 0), (1.2, 0), (.6, 1.6)], None, [0, 1, 2])
        else:                                                      # złożony: wydłużony stożek wokół masztu
            for k in range(6):
                a0 = k * math.pi / 3; a1 = (k + 1) * math.pi / 3
                p0 = c + UP * 1.1 + np.array([math.cos(a0) * .14, 0, math.sin(a0) * .14])
                p1 = c + UP * 1.1 + np.array([math.cos(a1) * .14, 0, math.sin(a1) * .14])
                tp = c + UP * (h - .1); kk = nrm(np.array([math.cos((a0 + a1) / 2), 0, math.sin((a0 + a1) / 2)]))
                q = [p0, p1, tp] if np.dot(np.cross(p1 - p0, tp - p0), kk) > 0 else [p0, tp, p1]
                S.tri_list(g, "parasol", q, kk, nrm(p1 - p0), [(0, 0), (.3, 0), (.15, 1.6)], None, [0, 1, 2])
        for s_ in (-1, 1):                                         # stoliki z krzesłami po obu stronach masztu
            st = c + t * s_ * 1.0
            S.rura(g, "meble_ogrodka", st, st + UP * .72, .03, seg=4)
            S.box(g, "meble_ogrodka", st - t * .35 - n * .35 + UP * .72, t, UP, n, .7, .03, .7)
            for kk in (-1, 1):
                ch = st + n * kk * .62
                S.box(g, "meble_ogrodka", ch - t * .2 - n * .2 + UP * .44, t, UP, n, .4, .04, .4)
                S.box(g, "meble_ogrodka", ch - t * .2 + n * kk * .2 - n * .02 + UP * .48, t, UP, n, .4, .42, .04)
                for (du, dd) in ((-.18, -.18), (.16, -.18), (-.18, .16), (.16, .16)):
                    S.box(g, "meble_ogrodka", ch + t * du + n * dd, t, UP, n, .03, .44, .03)
    e = P(.3, d1)
    S.quad(g, "balustrada_kuta", e, e + t * (L - .6), e + t * (L - .6) + UP * .8, e + UP * .8, uv_o=e, kier=n)
    for u in (.3, L - .3):                                         # donice na rogach
        for dd in (d0 + .1, d1 - .7):
            q = P(u, dd) - t * .3
            S.box(g, "donica", q, t, UP, n, .6, .55, .6)
            for kk in range(2):                                    # krzew: dwie skrzyżowane karty
                w_ = nrm(t + n) if kk == 0 else nrm(t - n); c_ = q + t * .3 + n * .3 + UP * .55
                S.quad(g, "zywoplot_galazki", c_ - w_ * .45, c_ + w_ * .45, c_ + w_ * .45 + UP * .8, c_ - w_ * .45 + UP * .8, uv_o=c_ - w_ * .45)


# kioski Ruchu (24.11, 17:29 właściciel: „klocz ruchu polski stary — minimum 2 na mieście”, wzór IMG_2056): na chodniku przy
# skrzyżowaniu Focha × Gdańska × Jagiellońska (tyłem do jezdni, poza 17 m od środka — przejścia dla pieszych) i na Mostowej
# przy moście (przodem do osi deptaka); miejsce: najbliższe punktowi, obrys z dachem i 1,6 m przed frontem na chodniku/płycie,
# z dala od budynków (0,8 m), latarni, masztów trakcji, słupków, ławek, drzew i ogródków
# 8.12 (właściciel 21:41 na podglądzie Mostowej: „weź ten kiosk trochę przenieść na bok”): kiosk stał dokładnie na osi widoku
# z Mostowej na most (−122,0; −153,5) — punkt szukania przesunięty 9 m na zachód, pod trawnik Rybiego Rynku, promień 9 m
KIOSKI_RYNEK = [("Focha × Gdańska", SKRZYZOWANIE, 45.0, "od", 17.0), ("Mostowa przy moście", (-131.0, -154.0), 9.0, "do", 0.0)]
OGRODKI_RYNKU = {}
JEZDNIE_K = ("primary", "secondary", "tertiary", "residential", "service", "unclassified", "living_street")
KIOSKI_POZ = []


def kioski_ruchu(S, d, PLAC, CHOD, zakaz0):
    import kiosk_ruchu
    from shapely.prepared import prep
    dozw = prep(unary_union([PLAC, CHOD]).buffer(-.02)); KIOSKI_POZ.clear(); zajete = []
    for nazwa, (ax, az), R, tryb, odl_min in KIOSKI_RYNEK:
        linie = [LineString(u["linia"]) for u in d["ulice"] if len(u["linia"]) > 1 and not u.get("most") and not u.get("obszar")
                 and (u["klasa"] in JEZDNIE_K if tryb == "od" else (u["klasa"] == "pedestrian" and u.get("nazwa")))]
        linie = [l for l in linie if l.distance(Point(ax, az)) < R + 30]
        zakaz = unary_union([zakaz0] + zajete + ([Point(ax, az).buffer(odl_min)] if odl_min else []))
        m = kiosk_ruchu.miejsce((ax, az), R, linie, tryb, dozw, prep(zakaz)) if linie else None
        if m is None: print("KIOSK: brak miejsca —", nazwa); continue
        o, t, n = m; kiosk_ruchu.kiosk(S, o, t, n)
        zajete.append(kiosk_ruchu.obrys(o, t, n).buffer(25)); KIOSKI_POZ.append((nazwa, round(o[0], 2), round(o[2], 2), round(n[0], 3), round(n[2], 3)))
    return len(KIOSKI_POZ)


def uporzadkuj_latarnie(lat, CHOD, PLAC, NABRZ, W, bud):
    """2.12 (właściciel 01:26: „lampy, wszystkie lampy, gdzie są na środkach — zrobić z tym porządek”): każda latarnia
    na chodniku, placu albo bulwarze przesunięta do najbliższej krawędzi, która nie jest ścianą budynku — 0,55 m od
    krawężnika jezdni, 0,45 m od trawnika, 1,2 m od wody (przy balustradzie); ramię równolegle do krawędzi. Gdy w promieniu
    9 m jest tylko ściana (wąski zaułek) — latarnia usunięta. Zwraca (latarnie, raport)."""
    CH = unary_union([CHOD, PLAC, NABRZ]).buffer(0)
    TR = TRAWNIK[0] if TRAWNIK[0] is not None else Polygon()
    Wb = W if W is not None else Polygon(); Bb = bud if bud is not None else Polygon()
    Bd = CH.boundary
    out, rap = [], {"bez_zmian": 0, "przesuniete": 0, "usuniete": 0}
    for q, ob in lat:
        P = Point(q[0], q[2])
        if not CH.buffer(.05).contains(P):
            if TR.contains(P) or Wb.contains(P) or Bb.contains(P): out.append((q, ob)); rap["bez_zmian"] += 1; continue
            from shapely.ops import nearest_points                   # na jezdni / parkingu: na najbliższy chodnik
            c = nearest_points(CH, P)[0]; dv = np.array([c.x - P.x, c.y - P.y]); dl = float(np.linalg.norm(dv))
            if dl > 12.0 or dl < 1e-3: rap["usuniete"] += 1; continue
            dv /= dl; tgt = Point(c.x + dv[0] * .55, c.y + dv[1] * .55)
            if not CH.contains(tgt) or Bb.distance(tgt) < 1.2: rap["usuniete"] += 1; continue
            out.append((np.array([tgt.x, q[1], tgt.y]), math.atan2(-dv[0], dv[1]))); rap["przesuniete"] += 1; continue
        loc = Bd.intersection(P.buffer(9.0))
        best = None
        for g_ in getattr(loc, "geoms", [loc]):
            if g_.is_empty or g_.geom_type != "LineString": continue
            for s_ in np.arange(0, g_.length + .01, .5):
                c = g_.interpolate(s_); dv = np.array([c.x - P.x, c.y - P.y]); dl = float(np.linalg.norm(dv))
                if dl < .05: continue
                dv /= dl; o_ = Point(c.x + dv[0] * .6, c.y + dv[1] * .6)
                typ = "woda" if Wb.contains(o_) else "bud" if Bb.contains(o_) else "trawa" if TR.contains(o_) else "jezdnia"
                if typ == "bud": continue
                off = {"woda": 1.2, "trawa": .45, "jezdnia": .55}[typ]
                tgt = Point(c.x - dv[0] * off, c.y - dv[1] * off)
                if not CH.contains(tgt) or Bb.distance(tgt) < 1.2: continue
                if best is None or dl < best[0]: best = (dl, tgt, dv)
        if best is None: rap["usuniete"] += 1; continue
        dl, tgt, dv = best
        if P.distance(tgt) < .35: out.append((q, ob)); rap["bez_zmian"] += 1; continue
        out.append((np.array([tgt.x, q[1], tgt.y]), math.atan2(dv[0], -dv[1]))); rap["przesuniete"] += 1
    return out, rap


def detale(d, bud_lista, PLAC_, CHOD_, NABRZ_, W, R_, bud_all=None):
    """Latarnie (Rynek, ulice, nabrzeża), ławki (OSM amenity=bench), ogródki kawiarni na płycie Rynku przed kamienicami,
    drzewa z OSM (natural=tree) do listy punktów (w grze BraxBydgoszcz: te same drzewa co osiedle)."""
    S = Siatka(); PLAC, CHOD, NABRZ = PLAC_, CHOD_, NABRZ_
    lat = []; ogr = []; masty = []; slup = []; lawy = []           # ogr..lawy: przeszkody dla kiosków Ruchu
    # Rynek: latarnie wzdłuż ogródków (6,8 m od fasad), co ok. 16 m
    for b in bud_lista:
        if b.get("nazwa"): continue                                    # urząd, kościół — bez ogródków
        P = shapely.geometry.polygon.orient(b["poly"].simplify(.15), 1.0); pts = list(P.exterior.coords)
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            a = np.array([x0, 0., z0]); c = np.array([x1, 0., z1]); L = float(np.linalg.norm(c - a))
            if L < 5.5: continue
            t = (c - a) / L; n = nrm(np.cross(UP, t))
            if P.contains(Point(*(((a + c) / 2 + n * .3)[[0, 2]]))): n = -n
            pr = [Point(*((a + t * u + n * dd)[[0, 2]])) for u in (.5, L / 2, L - .5) for dd in (1.0, 6.5)]
            if all(PLAC.contains(q) for q in pr):
                ogrodek(S, a, t, n, L, R_); ogr.append(Polygon([tuple(a[[0, 2]]), tuple(c[[0, 2]]), tuple((c + n * 7.8)[[0, 2]]), tuple((a + n * 7.8)[[0, 2]])]))
                for u in np.arange(L / 2 % 16, L, 16): lat.append((a + t * u + n * 7.4, math.atan2(t[2], t[0])))
    # ulice: co ok. 24 m na chodnikach (OSM highway z nazwą), naprzemiennie po stronach
    szer = {"primary": 14, "secondary": 12, "tertiary": 10, "residential": 7, "living_street": 6, "pedestrian": 6}
    for u in d["ulice"]:
        if u["klasa"] not in szer or len(u["linia"]) < 2 or u.get("most"): continue
        ln = LineString(u["linia"]).intersection(OKNO)
        if ln.is_empty or ln.geom_type != "LineString": continue
        for i, s_ in enumerate(np.arange(8, ln.length, 24)):
            p = np.array(ln.interpolate(s_).coords[0]); p2 = np.array(ln.interpolate(min(ln.length, s_ + .5)).coords[0])
            tt = nrm(np.array([p2[0] - p[0], 0., p2[1] - p[1]])); nn = nrm(np.cross(UP, tt)) * (1 if i % 2 else -1)
            q = np.array([p[0], 0., p[1]]) + nn * (szer[u["klasa"]] / 2 + 1.1)
            if CHOD.contains(Point(q[0], q[2])) or PLAC.contains(Point(q[0], q[2])): lat.append((q, math.atan2(tt[2], tt[0])))
    # nabrzeża: co 20 m po stronie lądu
    for q in getattr(W, "geoms", [W]):
        ring = q.exterior
        for s_ in np.arange(5, ring.length, 20):
            p = np.array(ring.interpolate(s_).coords[0]); p2 = np.array(ring.interpolate(s_ + .5).coords[0])
            tt = nrm(np.array([p2[0] - p[0], 0., p2[1] - p[1]])); nn = nrm(np.cross(UP, tt))
            q3 = np.array([p[0], 0., p[1]]) + nn * 1.4
            if not NABRZ.contains(Point(q3[0], q3[2])): q3 = np.array([p[0], 0., p[1]]) - nn * 1.4
            if NABRZ.contains(Point(q3[0], q3[2])): lat.append((q3, math.atan2(tt[2], tt[0])))
    # tory tramwajowe (OSM railway=tram, rozstaw 1000 mm jak w Bydgoszczy), szyny 2 cm ponad jezdnią; sieć trakcyjna 5,8 m
    for u in d["ulice"]:
        if u["klasa"] != "tory_tram" or len(u["linia"]) < 2: continue
        ln = LineString(u["linia"]).intersection(OKNO)
        if PASY_ZAKONCZEN[0] is not None and not PASY_ZAKONCZEN[0].is_empty and not u["osm"].startswith("t2_"):
            ln = ln.difference(PASY_ZAKONCZEN[0].buffer(.5))          # 9.12: tory nie wchodzą za zawrotkę ani w zdjęty wylot
        for part in getattr(ln, "geoms", [ln]):
            if part.is_empty or part.geom_type != "LineString": continue
            pts = list(part.coords)
            for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
                a = np.array([x0, 0., z0]); b_ = np.array([x1, 0., z1]); L = float(np.linalg.norm(b_ - a))
                if L < .05: continue
                t = (b_ - a) / L; nn = nrm(np.cross(UP, t))
                for s_ in (-.5, .5):
                    S.box("tory", "szyna", a + nn * (s_ - .035) - UP * .005 - t * .01, t, UP, nn, L + .02, .025, .07, bez=("-y",))
                S.rura("tory", "szyna", a + UP * 5.8, b_ + UP * 5.8, .008, seg=3)
            for s_ in np.arange(10, part.length, 32):               # maszty trakcji przy krawędzi jezdni
                p = np.array(part.interpolate(s_).coords[0]); p2 = np.array(part.interpolate(min(part.length, s_ + .5)).coords[0])
                tt = nrm(np.array([p2[0] - p[0], 0., p2[1] - p[1]])); nn = nrm(np.cross(UP, tt))
                for sg in (-1, 1):
                    q = np.array([p[0], 0., p[1]]) + nn * sg * 5.2
                    if CHOD.contains(Point(q[0], q[2])):
                        S.rura("tory", "latarnia_czarna", q, q + UP * 7.5, .09, seg=8); masty.append((q[0], q[2]))
                        S.rura("tory", "szyna", q + UP * 6.6, np.array([p[0], 5.8, p[1]]), .006, seg=3)
                        break
    # słupki żeliwne z łańcuchami wzdłuż krawężników przy skrzyżowaniu (zdjęcia IMG_1983–1988), do 90 m od środka
    J = np.array(SKRZYZOWANIE); nsl = 0
    for u in d["ulice"]:
        if u["klasa"] not in ("primary", "secondary", "tertiary") or len(u["linia"]) < 2: continue
        ln = LineString(u["linia"]).intersection(OKNO)
        if ln.is_empty or ln.geom_type != "LineString" or ln.distance(Point(*J)) > 90: continue
        w = {"primary": 14, "secondary": 12, "tertiary": 10}[u["klasa"]]
        for sg in (-1, 1):
            prev = None
            for s_ in np.arange(0, ln.length, 1.8):
                p = np.array(ln.interpolate(s_).coords[0])
                if np.hypot(*(p - J)) > 90 or np.hypot(*(p - J)) < 11: prev = None; continue
                p2 = np.array(ln.interpolate(min(ln.length, s_ + .3)).coords[0]); tt = nrm(np.array([p2[0] - p[0], 0., p2[1] - p[1]]))
                q = np.array([p[0], .12, p[1]]) + nrm(np.cross(UP, tt)) * sg * (w / 2 + .45)
                if not CHOD.contains(Point(q[0], q[2])): prev = None; continue
                S.rura("slupki", "latarnia_czarna", q, q + UP * .85, .065, seg=8)
                S.rura("slupki", "latarnia_czarna", q + UP * .85, q + UP * .95, .045, seg=6)
                if prev is not None:                                  # łańcuch: zwis 12 cm
                    a0 = prev + UP * .72; a1 = q + UP * .72; m_ = (a0 + a1) / 2 - UP * .12
                    S.rura("slupki", "latarnia_czarna", a0, m_, .012, seg=3); S.rura("slupki", "latarnia_czarna", m_, a1, .012, seg=3)
                prev = q; nsl += 1; slup.append((q[0], q[2]))
    lat, rap_lat = uporzadkuj_latarnie(lat, CHOD, PLAC, NABRZ, W, bud_all if bud_all is not None else unary_union([b["poly"] for b in bud_lista]))
    print("LATARNIE porządek:", rap_lat)
    zaj = []
    MOSTY_POM = unary_union([LineString(u["linia"]).buffer(5.0, cap_style=1) for u in d["ulice"]
                             if u.get("most") in ("yes", "movable", "viaduct") and len(u["linia"]) > 1] or [Polygon()])
    import rybi_rynek_2023 as RR23                                 # 2.12: w strefie Rybiego Rynku latarnie ze zdjęć 2023
    Z_rr = RR23.zona()
    lat = [(q, ob) for (q, ob) in lat if not Z_rr.contains(Point(q[0], q[2]))]
    if OKNO.intersects(Z_rr):
        lat = [(np.array([x, 0., z]), 0.4) for x, z in RR23.stylowe()] + lat
        for q_ in RR23.wyposazenie(S, CHOD.union(PLAC)): zaj.append(np.array([q_[0], 0., q_[1]]))
    import wyposazenie_dluga as WD_                               # 9.12 17:01: słupki, stojak, kosz, znak, płot ze zdjęć IMG_3098/3103
    if OKNO.contains(Point(-30.0, -415.0)):
        nwd_, sl_ = WD_.wyposazenie(S, CHOD.union(PLAC), bud_all if bud_all is not None else unary_union([b["poly"] for b in bud_lista]))
        print("WYPOSAŻENIE DŁUGIEJ/PODWALA:", nwd_, "słupków przy krawężniku:", len(sl_))
        slup += sl_
    for (q, ob) in lat:                                            # bez dwóch latarni bliżej niż 8 m
        if MOSTY_POM.contains(Point(q[0], q[2])): continue        # 2.12: na moście tylko latarnie mostu (most_balustrada)
        if PLAC_BEZ_LATARNI[0] is not None and PLAC_BEZ_LATARNI[0].contains(Point(q[0], q[2])): continue   # 1.12, 18:17: bez latarń na Rynku
        if d.get("strefa_pierzei") is not None and d["strefa_pierzei"].contains(Point(q[0], q[2])): continue
        if any(np.hypot(q[0] - z_[0], q[2] - z_[2]) < 8 for z_ in zaj): continue
        zaj.append(q); latarnia(S, q[0], q[2], .12, ob)
    lawki = 0
    for pk in d["punkty"]:
        tg = pk["tagi"]
        if tg.get("amenity") == "bench" and OKNO.contains(Point(*pk["xz"])) and not (d.get("strefa_pierzei") is not None and d["strefa_pierzei"].contains(Point(*pk["xz"]))) \
                and not (d.get("strefa_parku") is not None and d["strefa_parku"].contains(Point(*pk["xz"]))):      # park urzędu: ławki na murkach (pierzeja_zach)
            lawka(S, pk["xz"][0], pk["xz"][1], float(tg.get("direction", "0") or 0) * math.pi / 180 if str(tg.get("direction", "0")).replace(".", "").isdigit() else 0.0); lawki += 1
            lawy.append(tuple(pk["xz"]))
    # ogrodzenia z OSM (24.11 01:14 „każdy mur ma mieć teksturę, cegłę”): mury ze starej cegły z filarami i czapą,
    # płoty żeliwne jak balustrady nabrzeży, żywopłoty jak na osiedlu
    import wyposazenie
    budy = unary_union([b["poly"] for b in bud_lista]).buffer(.2)
    nmur = nplot = nzyw = 0
    for t_ in d["tereny"]:
        if not t_["rodzaj"].startswith("ogrodzenie:") or len(t_["linia"]) < 2: continue
        L_ = LineString(t_["linia"]).intersection(OKNO).difference(budy).difference(W)
        if d.get("strefa_parku") is not None: L_ = L_.difference(d["strefa_parku"].buffer(3.0))        # park urzędu: własny płotek i brama
        for g_ in ([L_] if L_.geom_type == "LineString" else [q for q in getattr(L_, "geoms", []) if q.geom_type == "LineString"]):
            if g_.length < .5: continue
            pts = list(g_.coords); rodz = t_["rodzaj"].split(":")[1]
            if rodz == "wall" and g_.intersection(W.buffer(4.5)).length > .6 * g_.length:
                # 2.12, 04:51 (właściciel: „szary mur… nie wiem co to jest”): mur OSM wzdłuż wody (Rybi Rynek) to niski
                # granitowy parapet nabrzeża (IMG_2981–2983, 3016), nie 2-metrowy mur z cegły zasłaniający rzekę
                for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
                    a = np.array([x0, .12, z0]); b_ = np.array([x1, .12, z1]); Ls = float(np.linalg.norm(b_ - a))
                    if Ls < .1: continue
                    tt = (b_ - a) / Ls; nn = nrm(np.cross(UP, tt))
                    S.box("mury", "mur_nabrzeza", a - nn * .25 - tt * .02, tt, UP, nn, Ls + .04, .62, .5)
                    S.box("mury", "pz_granit", a - nn * .3 - tt * .04 + UP * .62, tt, UP, nn, Ls + .08, .1, .6)
                nmur += 1
            elif rodz == "wall":
                wyposazenie.mur(S, pts, R_.choice((1.8, 2.0, 2.2)), R_.choice(("c_stara", "c_sredniowieczna", "c_czerwona", "c_mieszana")), .12, g="mury"); nmur += 1
            elif rodz == "fence":
                for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
                    a = np.array([x0, .12, z0]); b_ = np.array([x1, .12, z1]); Ls = float(np.linalg.norm(b_ - a))
                    if Ls < .1: continue
                    tt = (b_ - a) / Ls; nn = nrm(np.cross(UP, tt))
                    S.quad("ploty", "balustrada_kuta", a, b_, b_ + UP * 1.2, a + UP * 1.2, uv_o=a, kier=nn)
                    S.quad("ploty", "balustrada_kuta", b_, a, a + UP * 1.2, b_ + UP * 1.2, uv_o=b_, kier=-nn)
                    for k in np.arange(0, Ls, 2.4): S.box("ploty", "latarnia_czarna", a + tt * k - tt * .04 - nn * .04, tt, UP, nn, .08, 1.26, .08)
                nplot += 1
            elif rodz == "hedge":
                wyposazenie.zywoplot(S, pts, R_); nzyw += 1
    drzewa = []
    for pk in d["punkty"]:
        tg = pk["tagi"]
        if tg.get("natural") == "tree" and OKNO.contains(Point(*pk["xz"])) and not (d.get("strefa_parku") is not None and d["strefa_parku"].contains(Point(*pk["xz"]))):
            x, z = pk["xz"]; blisko_wody = W.distance(Point(x, z)) < 12
            if PLAC.contains(Point(x, z)) or CHOD.contains(Point(x, z)):         # drzewo w płycie: granitowe obrzeże i kora
                o_ = np.array([x - .9, .12, z - .9]); X, Z = np.array([1., 0, 0]), np.array([0, 0, 1.])
                for (oo, ax, az, sx, sz) in ((o_, X, Z, 1.8, .14), (o_ + Z * 1.66, X, Z, 1.8, .14), (o_ + Z * .14, X, Z, .14, 1.52), (o_ + X * 1.66 + Z * .14, X, Z, .14, 1.52)):
                    S.box("detale", "krawoznik", oo, ax, UP, az, sx, .1, sz)
                S.quad("detale", "zwir", o_ + X * .14 + Z * .14 + UP * .02, o_ + X * 1.66 + Z * .14 + UP * .02, o_ + X * 1.66 + Z * 1.66 + UP * .02, o_ + X * .14 + Z * 1.66 + UP * .02, kier=UP)
            drzewa.append([round(x, 2), round(z, 2), "duze" if blisko_wody or "Salix" in (tg.get("genus", "") + tg.get("species", "")) else "srednie"])
    przeszk = [Point(q[0], q[2]).buffer(.8) for q in zaj] + [Point(*q).buffer(1.4) for q in masty + slup] + [Point(*q).buffer(1.0) for q in lawy] + \
              [Point(x, z).buffer(1.6) for x, z, _ in drzewa] + [q.buffer(1.5) for q in ogr] + ([d["strefa_pierzei"]] if d.get("strefa_pierzei") is not None else [])
    nk = kioski_ruchu(S, d, PLAC, CHOD, unary_union(przeszk + ([bud_all] if bud_all is not None else [b["poly"] for b in bud_lista])))
    return S, {"latarnie": len(zaj), "lawki": lawki, "drzewa": len(drzewa), "slupki": nsl, "mury": nmur, "ploty": nplot, "zywoploty": nzyw, "kioski": nk}, {"drzewa": drzewa, "latarnie": [[round(q[0], 2), round(q[2], 2), "stylowa"] for q in zaj]}


def main(out):
    out = Path(out); out.mkdir(parents=True, exist_ok=True)
    d = wczytaj(); R_ = random.Random(11)
    import rybi_rynek_2023 as RR23; RR23.popraw(d)                  # 2.12 17:30: Rybi Rynek i Grodzka w stanie z 2023
    OBCE, konce = osiedle_przy_szwie()
    lacznik(d, konce); KONCE_OSIEDLA[:] = konce
    # 9.12 (właściciel 20:11–20:20: „tramwaj funkcjonalny… gdzie możesz tramwaj”): T2 po prawdziwych torach Bernardyńskiej,
    # Mostu Bernardyńskiego i Ronda Jagiellonów, z pętlą przy szwie i przejazdem dookoła ronda (tramwaj_t2.py)
    import tramwaj_t2 as TT2
    wyspa_t2 = wyspa_ronda(d)
    T2_ = TT2.dopisz_szyny(d, wyspa_t2) if wyspa_t2 is not None and OKNO.contains(wyspa_t2.centroid) else None
    W = woda(d)
    import most_bernardynski as MB_; MOST_B[0] = MB_.dane(d) if OKNO.intersects(box(220, -350, 290, -250)) else None
    WODA[0] = TW.Woda(W); HF = TW.Pole(TW.maska_brzegu(d), TW.maska_portu(d), W, MOST_B[0])      # 2.12: dwa poziomy Brdy, rzeźba lewego brzegu
    ZASIEG[0] = HF.zasieg(); POLE[0] = HF
    D = Siatka(); opis = {}
    zajete = unary_union(OBCE + [L.buffer(3.1, cap_style=2) for L in LACZNIKI])          # 2.12: bez ulicy wzdłuż szwu
    budynki = [b for b in d["budynki"] if not b["poly"].is_empty and b["poly"].area > 25 and OKNO.contains(b["poly"].centroid) and not b.get("czesc")
               and not b["poly"].intersects(zajete)]
    import zabytki
    # 2.12 (właściciel 01:56: „na wodzie są domy… usuń”): budynki OSM leżące na Brdzie (houseboat jako kamienice z generatora)
    # usunięte; zostaje tylko barka-muzeum Lemara (zabytki.py buduje ją jako statek)
    na_wodzie = [b for b in budynki if b["osm"] not in zabytki.WLASNE and b["poly"].intersection(W).area > .3 * b["poly"].area]
    if na_wodzie: print("BRDA usunięte z wody:", [(b["osm"], b.get("rodzaj"), round(b["poly"].area)) for b in na_wodzie])
    budynki = [b for b in budynki if b not in na_wodzie]
    wlasne = {b["osm"]: b["poly"] for b in budynki if b["osm"] in zabytki.WLASNE}
    # Opera Nova (24.11): płyty dookoła kręgów (m44) i schody-widownia nad Brdą (obszar OSM „theatre” przy Operze)
    d["fartuchy"] = [wlasne[k].buffer(12.0 if k == zabytki.OSM_OPERA else 7.0, join_style=1) for k in (zabytki.OSM_OPERA, zabytki.OSM_OPERA_IV) if k in wlasne]
    for t in d["tereny"]:
        if t["rodzaj"] == "theatre" and len(t["linia"]) > 3 and zabytki.OSM_OPERA in wlasne:
            A = Polygon(t["linia"]).buffer(0)
            if A.distance(wlasne[zabytki.OSM_OPERA]) < 40:
                # środek łuków: punkt, od którego oba łuki obrysu są w stałej odległości (nad pomostem, od strony rzeki)
                xs = np.linspace(A.bounds[0], A.bounds[2], 41); zs = np.linspace(A.bounds[1] - 30, A.bounds[1], 61)
                pts = [np.array(p) for p in A.exterior.coords]
                def rozrzut(x, z):
                    dd = sorted(math.hypot(p[0] - x, p[1] - z) for p in pts)
                    k = len(dd) // 2; return np.std(dd[:k]) + np.std(dd[k:])
                sx, sz = min(((x, z) for x in xs for z in zs), key=lambda q: rozrzut(*q))
                wlasne[zabytki.OSM_AMFITEATR] = (A, (sx, sz))
        if t["rodzaj"] == "pier" and len(t["linia"]) > 3 and zabytki.OSM_OPERA in wlasne:
            A = Polygon(t["linia"]).buffer(0)
            if A.distance(wlasne[zabytki.OSM_OPERA]) < 50: wlasne["pomost_opery"] = A
    budynki = [b for b in budynki if b["osm"] not in zabytki.WLASNE]
    # 1.12 (właściciel 16:53, IMG_2631–2640): pierzeja wschodnia nr 15–27 budowana 1:1 (pierzeja_wsch.py); z obrysów OSM
    # zostają generatorowi tylko tylne części działek (oficyny w podwórzu, 3 kondygnacje)
    import pierzeja_wsch as PW
    PW_BRYLY = {}
    pw_polys = {b["osm"]: b["poly"] for b in budynki if b["osm"] in PW.WSZYSTKIE}
    if len(pw_polys) == len(PW.WSZYSTKIE):
        Spw = Siatka(); PW_BRYLY, opis_pw, Upw, Gpw = PW.zbuduj(Spw, pw_polys)
        zaj = unary_union(list(PW_BRYLY.values())).buffer(.05, join_style=2)
        nowe = []
        for b in budynki:
            if b["osm"] not in PW.WSZYSTKIE: nowe.append(b); continue
            for q in PW._czesci(b["poly"].difference(zaj)):
                if q.area < 8.0: continue
                nb = dict(b); nb.update(poly=q, nazwa="oficyna", pietra="3", oficyna=True); nowe.append(nb)
        budynki = nowe
        for (g, m), c in Spw.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        for k_, v_ in opis_pw.items(): opis[k_] = {"nazwa": "Stary Rynek — pierzeja wschodnia " + k_[-2:].upper(), "kond": 0, "zrodlo": "1:1 wg IMG_2631–2640 (1.12)", **v_}
        # 18:17 (właściciel): przed pierzeją jak na zdjęciach — chodnik z płyt, ogródki, donice, pas kostki
        So = Siatka(); d["nawierzchnie"], d["strefa_pierzei"] = PW.przed_pierzeja(So, Upw, Gpw, random.Random(18))
        for (g, m), c in So.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
    # 1.12 (właściciel 18:26, IMG_2661–2674): pierzeja południowa nr 14–24 i narożnik Jana Kazimierza × Zaułek (pierzeja_pld.py)
    import pierzeja_pld as PL
    PL_BRYLY = {}; PL_STREFA = []
    pl_polys = {b["osm"]: b["poly"] for b in budynki if b["osm"] in PL.WSZYSTKIE}
    zb = next((b for b in d["budynki"] if b["osm"] == PL.OSM["zaulek"]), None)        # narożnik przy Zaułku: tylko część
    if zb is not None and OKNO.contains(zb["poly"].centroid):                           # na północ od ulicy wzdłuż szwu
        cz = PL._czesci(zb["poly"].difference(zajete.buffer(.6)))
        if cz: pl_polys[PL.OSM["zaulek"]] = max(cz, key=lambda q: q.area)
        bb = next((b for b in d["budynki"] if b["osm"] == PL.OSM["brama"]), None)               # wąska brama przy bibliotece (ok. 17 m², < 25)
        if cz and bb is not None and not bb["poly"].intersects(zajete): pl_polys[PL.OSM["brama"]] = bb["poly"]
    if all(PL.OSM[k] in pl_polys for k in PL.FRONT):
        Spl = Siatka(); PL_BRYLY, Upl, Gpl = PL.zbuduj(Spl, pl_polys)
        import ogrodki_rynku as OG                                                          # 8.12: ogródki z otwartymi parasolami (IMG_3979–3982)
        OGRODKI_RYNKU["poludnie"] = OG.poludnie(Spl, Upl, Gpl, random.Random(43))
        PL_STREFA = [Upl.prostokat(-3, Upl.L + 3, -16, .5)]                                 # przed pierzeją: bez latarń (jak cały plac)
        d["bez_trawy"] = [Upl.prostokat(-1, Upl.L + 1, -16, .5)]
        # 7.12 (właściciel z gry, zrzut zjazdu z Mostu Staromiejskiego na Plac Teatralny: „tu gdzie zdjęcie, to trawy nie powinno być”;
        # Street View z mostu IV 2023: przed kamienicą Stary Port 1 płyty i parking, bez trawnika): trawnik w przedłużeniu jezdni mostu
        # i przy jego przyczółku od Placu Teatralnego (pomiar z siatki trawy gen 7.12, 428 + 70 m²) → płyty placu (przejezdne).
        # Skwerek z żywopłotem po prawej (OSM park w46236327) zostaje.
        d.setdefault("bez_trawy", []).extend([
            Polygon([(-93.1, -92.9), (-107.2, -87.2), (-103.3, -73.8), (-102.7, -74.0), (-104.0, -78.4), (-99.3, -79.9), (-96.7, -71.3),
                     (-93.8, -72.0), (-87.4, -52.7), (-83.4, -53.4), (-87.7, -68.6), (-89.2, -71.8), (-94.8, -77.5), (-95.9, -80.9),
                     (-94.1, -81.4), (-93.2, -79.3), (-82.6, -83.1), (-83.4, -86.0), (-82.3, -86.4), (-82.6, -87.3), (-75.9, -90.6),
                     (-79.1, -99.2)]).buffer(.4, join_style=2),
            Polygon([(-81.3, -86.4), (-81.1, -85.8), (-77.1, -87.2), (-67.7, -91.4), (-71.3, -102.3), (-77.3, -100.2), (-74.0, -90.9),
                     (-75.1, -90.4), (-74.8, -89.5)]).buffer(.4, join_style=2)])
        zaj = unary_union(list(PL_BRYLY.values())).buffer(.05, join_style=2)
        nowe = []
        for b in budynki:
            if b["osm"] not in PL.WSZYSTKIE: nowe.append(b); continue
            for q in PL._czesci(b["poly"].difference(zaj)):
                if q.area < 8.0: continue
                nb = dict(b); nb.update(poly=q, nazwa="oficyna", pietra="3", oficyna=True); nowe.append(nb)
        budynki = nowe
        for (g, m), c in Spl.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        for k_ in PL_BRYLY: opis["pierzeja_" + k_.lower()] = {"nazwa": "Stary Rynek — pierzeja południowa " + k_, "kond": 0, "zrodlo": "1:1 wg IMG_2661–2674 (1.12)"}
    # 1.12 (właściciel 19:59, IMG_2714–2734): strona zachodnia — Urząd Miasta z parkiem i ulica Niedźwiedzia (pierzeja_zach.py)
    import pierzeja_zach as PZ
    PZ_SADZONKI = []
    PZ_BRYLY = {}
    pz_polys = {b["osm"]: b["poly"] for b in d["budynki"] if b["osm"] in PZ.WSZYSTKIE and OKNO.contains(b["poly"].centroid)}
    if all(PZ.OSM[k] in pz_polys for k in PZ.RZAD + ("ratusz",)):
        ter_ = {k: Polygon(t["linia"]).buffer(0) for t in d["tereny"] for k, o in PZ.TERENY.items() if t.get("osm") == o and len(t["linia"]) > 3}
        obs_ = {k: Polygon(u["linia"]).buffer(0) for u in d["ulice"] for k, o in PZ.OBSZARY.items() if u["osm"] == o and len(u["linia"]) > 3}
        al_ = next((LineString(u["linia"]) for u in d["ulice"] if u["osm"] == PZ.ALEJKA), None)
        pod_ = [LineString(u["linia"]) for u in d["ulice"] if u["osm"] in PZ.PODJAZDY and len(u["linia"]) > 1]
        law_ = [tuple(p["xz"]) for p in d["punkty"] if p["tagi"].get("amenity") == "bench" and Point(*p["xz"]).distance(unary_union(list(ter_.values()) or [Point(0, 0)])) < 6.0]
        Spz = Siatka(); PZ_BRYLY, PARK = PZ.zbuduj(Spz, pz_polys, ter_, obs_, al_, random.Random(23), pod_, law_)
        PZ_SADZONKI = [list(p_) for p_ in PZ.SADZONKI]           # 8.12: drzewa 3D parku urzędu (zamiast kart) → punkty „drzewa”
        zaj = unary_union(list(PZ_BRYLY.values())).buffer(.05, join_style=2)
        nowe = []
        for b in budynki:
            if b["osm"] not in PZ.WSZYSTKIE:
                if b["poly"].intersection(zaj).area > .5 * b["poly"].area: continue      # małe części urzędu (OSM) w nowych bryłach
                nowe.append(b); continue
            for q in PL._czesci(b["poly"].difference(zaj)):
                if q.area < 30.0: continue
                nb = dict(b); nb.update(poly=q, nazwa="oficyna", pietra="3", oficyna=True); nowe.append(nb)
        budynki = nowe
        for b in budynki:
            if b["osm"] in PZ.NISKIE: b["pietra"] = "2"
        for (g, m), c in Spz.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        for k_ in PZ_BRYLY: opis["zachod_" + k_.lower()] = {"nazwa": "Stary Rynek — strona zachodnia " + k_, "kond": 0, "zrodlo": "1:1 wg IMG_2714–2734 (1.12)"}
        d["nawierzchnie"] = list(d.get("nawierzchnie", [])) + PARK["nawierzchnie"]
        if PARK["strefa"] is not None:
            d["strefa_parku"] = PARK["strefa"]; PL_STREFA.append(PARK["strefa"])
    # 1.12 (właściciel 21:17–21:20, IMG_2771–2791): pierzeja północna Stary Rynek 1–7 do Mostowej i Farna 2–8 (pierzeja_pn.py)
    import pierzeja_pn as PN
    PN_BRYLY = {}; PN_STREFA = [None]
    pn_polys = {b["osm"]: b["poly"] for b in budynki if b["osm"] in PN.WSZYSTKIE and not b.get("oficyna") and OKNO.contains(b["poly"].centroid)}
    if len(pn_polys) == len(PN.WSZYSTKIE):
        inne_ = [b["poly"] for b in budynki if b["osm"] not in PN.WSZYSTKIE and b["poly"].distance(unary_union(list(pn_polys.values()))) < 1.0]
        Spn = Siatka(); PN_BRYLY = PN.zbuduj(Spn, pn_polys, inne_)
        # 8.12 (właściciel 21:37, 18 zrzutów Street View dookoła Rynku): ogródki z otwartymi parasolami tam, gdzie są na zdjęciach
        import ogrodki_rynku as OG
        OGRODKI_RYNKU["polnoc"] = OG.polnoc(Spn, PN.LICA, random.Random(42))
        budynki = [b for b in budynki if b["osm"] not in PN.WSZYSTKIE]
        for (g, m), c in Spn.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        for k_ in PN_BRYLY: opis["polnoc_" + k_.lower()] = {"nazwa": "Stary Rynek — pierzeja północna " + k_, "kond": 0, "zrodlo": "1:1 wg IMG_2771–2791 (1.12)"}
        PN_STREFA[0] = PN.strefa(); PL_STREFA.append(PN_STREFA[0])
    # 9.12 (właściciel 05:34, IMG_3101: „zobacz ten żółty budynek… gzymsy… tekstury… szyby”): Długa 76 1:1 metodą Miasta
    # Mistrzów (dluga76.py) — gzymsy z przekroju, ryzalit ze szczytem, pilastry z głowicami, sztukateria, okna z ramami, witryny
    # z przezroczystą szybą i wnętrzami
    import dluga76 as D76
    D76_BRYLY = {}
    d76 = next((b for b in budynki if b["osm"] == D76.OSM and not b.get("oficyna") and OKNO.contains(b["poly"].centroid)), None)
    if d76 is not None:
        sas76 = unary_union([b["poly"] for b in budynki if b["osm"] != D76.OSM and b["poly"].distance(d76["poly"]) < .5])
        S76 = Siatka(); D76.zbuduj(S76, d76["poly"], sas76 if not sas76.is_empty else None)
        budynki = [b for b in budynki if b["osm"] != D76.OSM]
        D76_BRYLY["D76"] = d76["poly"]                        # obrys zostaje w przeszkodach (trawa, latarnie, drzewa, ściany sąsiadów)
        for (g, m), c in S76.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        opis["dluga76"] = {"nazwa": "Długa 76 (narożnik z Podwalem)", "kond": 3, "zrodlo": "1:1 wg IMG_3101 (pomiar 9.12, dluga76.py)"}
    # 9.12 (właściciel 10:22: „Pracuj dalej cały czas”): Długa 74 z barokowym szczytem 1:1 (dluga74.py) — w tym samym układzie
    # co 76 (ta sama płaszczyzna lica, ten sam pomiar IMG_3101)
    import dluga74 as D74
    import dluga72 as D72
    import dluga70 as D70
    import dluga66 as D66
    import dluga64 as D64
    for MOD, klucz, nazwa in ((D74, "D74", "Długa 74 (barokowy szczyt)"), (D72, "D72", "Długa 72 (granitowy parter)"),
                              (D70, "D70", "Długa 70 (okulusy we fryzie)"), (D66, "D66", "Długa 66 (fryz sztukatorski)"),
                              (D64, "D64", "Długa 64 (parter z piaskowca, nadbudowa)")):
        bm = next((b for b in budynki if b["osm"] == MOD.OSM and not b.get("oficyna") and OKNO.contains(b["poly"].centroid)), None)
        if bm is None: continue
        sasm = unary_union([b["poly"] for b in budynki if b["osm"] != MOD.OSM and b["poly"].distance(bm["poly"]) < .5]
                           + [q for q in D76_BRYLY.values() if q.distance(bm["poly"]) < .5])
        Sm = Siatka(); MOD.zbuduj(Sm, bm["poly"], sasm if not sasm.is_empty else None)
        budynki = [b for b in budynki if b["osm"] != MOD.OSM]
        D76_BRYLY[klucz] = bm["poly"]
        for (g, m), c in Sm.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        opis[MOD.G] = {"nazwa": nazwa, "kond": 3, "zrodlo": "1:1 wg IMG_3101 (pomiar 9.12, " + MOD.__name__ + ".py)"}
    # 9.12: Podwale 15 (podwale15.py, 1:1 z IMG_3098/3103) — obrys OSM obejmuje też różowego sąsiada: biały dom z modułu,
    # różowa reszta wraca do listy jako osobny budynek ogólny (DLUGA["w139710873_r"])
    import podwale15 as P15
    bm = next((b for b in budynki if b["osm"] == P15.OSM and not b.get("oficyna") and OKNO.contains(b["poly"].centroid)), None)
    if bm is not None:
        sasm = unary_union([b["poly"] for b in budynki if b["osm"] != P15.OSM and b["poly"].distance(bm["poly"]) < .5])
        Sm = Siatka(); _, Pr_ = P15.zbuduj(Sm, bm["poly"], sasm if not sasm.is_empty else None)
        Pw_, _ = P15.podziel(bm["poly"])
        budynki = [b for b in budynki if b["osm"] != P15.OSM]
        D76_BRYLY["P15"] = Pw_
        if Pr_.area > 25: budynki.append(dict(bm, poly=Pr_, osm=P15.OSM + "_r"))
        for (g, m), c in Sm.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        opis[P15.G] = {"nazwa": "Podwale 15 (biały narożnik z wykuszem)", "kond": 3, "zrodlo": "1:1 wg IMG_3098, 3103 (pomiar 9.12, podwale15.py)"}
    # 9.12, 17:09 (właściciel: „ten budynek stoi na drodze […] widzisz po prawej stronie?”, IMG_3103/3104): nowy biały
    # budynek przy pl. Kościeleckich — w OSM relacja-multipoligon r8519501, dotąd puste miejsce za parkingiem (pl_koscieleckich.py)
    import pl_koscieleckich as PK
    pk_ = PK.obrys(d["tereny"])
    if pk_ is not None and OKNO.contains(pk_.centroid):
        sask = unary_union([b["poly"] for b in budynki if b["poly"].distance(pk_) < .5] + [q for q in D76_BRYLY.values() if q.distance(pk_) < .5])
        budynki = [b for b in budynki if b["poly"].intersection(pk_).area < .5 * max(b["poly"].area, 1e-6)]
        Sm = Siatka(); PK.zbuduj(Sm, pk_, sask if not sask.is_empty else None)
        D76_BRYLY["K3"] = pk_
        for (g, m), c in Sm.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        opis[PK.G] = {"nazwa": "pl. Kościeleckich — nowy biały budynek za parkingiem", "kond": 5, "zrodlo": "1:1 wg IMG_3103, 3104 (pomiar 9.12, pl_koscieleckich.py)"}
        print("PL. KOŚCIELECKICH: budynek r8519501", round(pk_.area, 1), "m²")
    # 1.12 (właściciel 22:00, IMG_2798–2825): blok z marketem na rogu Rynku i Mostowej (relacja OSM — dotąd puste miejsce)
    # i ul. Mostowa po obu stronach do Grodzkiej (mostowa.py)
    import mostowa as MO
    MO_BRYLY = {}; MO_DRZEWA = []
    mo_polys = {b["osm"]: b["poly"] for b in budynki if b["osm"] in MO.WSZYSTKIE and not b.get("oficyna") and OKNO.contains(b["poly"].centroid)}
    m2_ = MO.m2_obrys(d["tereny"])
    if m2_ is not None and OKNO.contains(m2_.centroid) and len(mo_polys) == len(MO.WSZYSTKIE):
        zaj_mo = unary_union(list(mo_polys.values()) + [m2_])
        inne_ = [b["poly"] for b in budynki if b["osm"] not in MO.WSZYSTKIE and b["poly"].distance(zaj_mo) < 1.0]
        Smo = Siatka(); MO_BRYLY, MO_DRZEWA, MO_RESZTA = MO.zbuduj(Smo, mo_polys, m2_, inne_)
        wsch_rek = next((b for b in budynki if b["osm"] == MO.OSM["wsch"]), None)
        budynki = [b for b in budynki if b["osm"] not in MO.WSZYSTKIE and b["poly"].intersection(m2_).area < .5 * max(b["poly"].area, 1e-6)]
        for q in MO_RESZTA:                                                   # dalsza część kwartału przy Grodzkiej: jak dotąd
            nb = dict(wsch_rek); nb.update(poly=q); budynki.append(nb)
        for (g, m), c in Smo.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        for k_ in MO_BRYLY: opis["mostowa_" + k_.lower()] = {"nazwa": "Stary Rynek / Mostowa — " + k_, "kond": 0, "zrodlo": "1:1 wg IMG_2798–2825 (1.12)"}
        PL_STREFA.append(MO.strefa())
    # 2.12 (właściciel 00:37–00:38, IMG_2885–2897): Plac Teatralny (Savoy, nr 4, Stary Port 1) i Focha 2–10 (plac_teatralny.py)
    import plac_teatralny as PT
    PT_BRYLY = {}
    pt_polys = {b["osm"]: b["poly"] for b in budynki if b["osm"] in PT.WSZYSTKIE and not b.get("oficyna") and OKNO.contains(b["poly"].centroid)}
    if pt_polys:
        zaj_pt = unary_union(list(pt_polys.values()))
        inne_ = [b["poly"] for b in budynki if b["osm"] not in PT.WSZYSTKIE and b["poly"].distance(zaj_pt) < 1.0]
        Spt = Siatka(); PT_BRYLY = PT.zbuduj(Spt, pt_polys, inne_)
        budynki = [b for b in budynki if b["osm"] not in pt_polys]
        for (g, m), c in Spt.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        for k_ in PT_BRYLY: opis["teatralny_" + k_.lower()] = {"nazwa": "Plac Teatralny / Focha — " + k_, "kond": 0, "zrodlo": "1:1 wg IMG_2885–2897 (2.12)"}
        PL_STREFA.append(PT.strefa())
    # 2.12 (właściciel 02:17–04:17, IMG_2957–3043): pierzeja Starego Portu do Mostu Bernardyńskiego 1:1 (stary_port.py)
    import stary_port as SPO
    SPO_BRYLY = {}
    spo_polys = {b["osm"]: b["poly"] for b in budynki if b["osm"] in SPO.WSZYSTKIE and not b.get("oficyna") and OKNO.contains(b["poly"].centroid)}
    if spo_polys:
        zaj_spo = unary_union(list(spo_polys.values()))
        inne_ = [b["poly"] for b in budynki if b["osm"] not in SPO.WSZYSTKIE and b["poly"].distance(zaj_spo) < 15.0] + list(PT_BRYLY.values())
        Sspo = Siatka(); SPO_BRYLY = SPO.zbuduj(Sspo, spo_polys, HF, inne_)
        budynki = [b for b in budynki if b["osm"] not in spo_polys]
        for (g, m), c in Sspo.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        for k_ in SPO_BRYLY: opis["stary_port_" + k_.lower()] = {"nazwa": "Stary Port — " + k_, "kond": 0, "zrodlo": "1:1 wg IMG_2957–3043 (2.12)"}
        print("STARY_PORT bez zdjęć (generator, lista do właściciela):", SPO.BRAK_ZDJEC)
    # 2.12 (właściciel 14:06: „Od mostu do mostu obie strony!”, IMG_2962–2999): lewy brzeg od Rybiego Rynku do Mostu
    # Bernardyńskiego 1:1 — Pałacyk Lloyda, Nowe Spichrze, schody, pomost, PZU, Grodzka 25, park (grodzka_brzeg.py)
    import grodzka_brzeg as GB
    GB_BRYLY = {}
    gb_polys = {b["osm"]: b["poly"] for b in budynki if b["osm"] in GB.WSZYSTKIE and not b.get("oficyna") and OKNO.contains(b["poly"].centroid)}
    if gb_polys:
        Sgb = Siatka(); GB_BRYLY = GB.zbuduj(Sgb, gb_polys, HF, W)
        budynki = [b for b in budynki if b["osm"] not in gb_polys]
        for (g, m), c in Sgb.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        for k_ in GB_BRYLY: opis["grodzka_brzeg_" + k_.lower()] = {"nazwa": "Grodzka / brzeg Brdy — " + k_, "kond": 0, "zrodlo": "1:1 wg IMG_2962–2999 (2.12)"}
        PL_STREFA.append(GB.strefa_schodow())
        GESTO[0] = GB.strefa_gesta().intersection(HF.maska); CIECIA[:] = GB.ciecia()
        print("GRODZKA_BRZEG bez pełnych zdjęć:", GB.BRAK_ZDJEC)
    PUBL0 = przestrzen_publiczna(d, W)
    budynki = dzialki(budynki, PUBL0, R_)
    # pierzeje Rynku: obszary pieszych w promieniu 75 m od środka obszaru „Stary Rynek” (plac składa się z kilku obszarów)
    rynek_ = [Polygon(u["linia"]).buffer(0) for u in d["ulice"] if u.get("obszar") and u.get("nazwa") == "Stary Rynek" and len(u["linia"]) > 3]
    if rynek_:
        PLAC_BEZ_LATARNI[0] = unary_union([unary_union(rynek_).buffer(14.0)] + PL_STREFA)
        c_r = unary_union(rynek_).centroid
        RYNEK_PIERZEJE[0] = unary_union([Polygon(u["linia"]).buffer(0) for u in d["ulice"] if u.get("obszar") and len(u["linia"]) > 3
                                         and u["klasa"] == "pedestrian" and Polygon(u["linia"]).buffer(0).centroid.distance(c_r) < 75])
    from shapely.strtree import STRtree
    from shapely.prepared import prep
    drzewo = STRtree([b["poly"] for b in budynki])
    PUBL = prep(PUBL0)
    for i, b in enumerate(budynki):
        sp = spec(b, R_)
        sas = [budynki[j]["poly"] for j in drzewo.query(b["poly"].buffer(1.2)) if j != i]
        sas += [q for q in D76_BRYLY.values() if q.distance(b["poly"]) < 1.2]   # 9.12: Długa 76 (dluga76.py) — sąsiad 74 ze ślepą ścianą
        sp["slepe"] = prep(unary_union(sas).buffer(.15)) if sas else None      # ściany przy sąsiedzie (pierzeja) — ślepe
        sp["ulica_geom"] = PUBL; sp["okno_lekkie"] = True
        S = ogolny.zbuduj(b["poly"], sp, "k%d" % i)
        for (g, m), c in S.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
        opis["k%d" % i] = {"nazwa": b.get("nazwa") or ("%s %s" % (b.get("ulica") or "", b.get("nr") or "")).strip(), "kond": sp["kond"], "zrodlo": sp["zr"]}
    Z = zabytki.zbuduj(wlasne, PUBL0, TW.POZIOM_DOLNY)                                  # skrzyżowanie Focha × Gdańska × Jagiellońska, kościół
    for (g, m), c in Z.dane().items():
        dd = D._c(g, m); b0 = len(dd["v"])
        for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
        dd["i"] += [b0 + q for q in c["i"]]
    # balkon z DJ-em (24.11, właściciel 14:09): płyta, balustrada, baner, konsoleta, kolumny, światła + wpis muzyki
    muzyka = []
    kub = PW_BRYLY.get("B5") or next((b["poly"] for b in budynki if b.get("osm") == balkon_dj.OSM and not b.get("oficyna")), None)
    if kub is not None and RYNEK_PIERZEJE[0] is not None:
        Sb = Siatka(); wpis, _ = balkon_dj.zbuduj(Sb, balkon_dj.obrys(kub), RYNEK_PIERZEJE[0]); muzyka.append(wpis)
        for (g, m), c in Sb.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
    bud = unary_union([b["poly"] for b in budynki] + list(PW_BRYLY.values()) + list(PL_BRYLY.values()) + list(PZ_BRYLY.values()) + list(PN_BRYLY.values()) + list(MO_BRYLY.values()) + list(PT_BRYLY.values()) + list(SPO_BRYLY.values()) + list(GB_BRYLY.values()) + list(D76_BRYLY.values()) + [q for k, q in wlasne.items() if k not in (zabytki.OSM_BARKA, zabytki.OSM_AMFITEATR, "pomost_opery")] + [Q.buffer(.3) for Q in OBCE])
    def _dolacz(Sx):
        for (g, m), c in Sx.dane().items():
            dd = D._c(g, m); b0 = len(dd["v"])
            for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
            dd["i"] += [b0 + q for q in c["i"]]
    if "SP1" in PT_BRYLY:  # 2.12 (IMG_2886): ulica Stary Port przed kamienicą Rosenthala
        Ssp = Siatka(); d["nawierzchnie"] = list(d.get("nawierzchnie", [])) + PT.stary_port(Ssp, PT_BRYLY["SP1"], W); _dolacz(Ssp)
    amf_ = [Polygon(t["linia"]).buffer(0) for t in d["tereny"] if t["rodzaj"] == "theatre" and len(t["linia"]) > 3 and OKNO.contains(Point(*t["linia"][0]))
            and Point(*t["linia"][0]).distance(Point(-105.0, -145.0)) < 20]
    if amf_:                                                       # 2.12 (IMG_2870–2873): trybuny-schody przy Spichlernej
        sch_ = [u["linia"] for u in d["ulice"] if u["klasa"] == "steps" and len(u["linia"]) > 1 and LineString(u["linia"]).intersects(amf_[0])]
        Str = Siatka(); PT.trybuny(Str, amf_[0], sch_); _dolacz(Str)
        bud = bud.union(amf_[0].buffer(-.05))
    import spichlerna as SPI                                      # 2.12 (IMG_2943–2962): schody z mostu, taras, nabrzeże dolne
    if OKNO.contains(Point(*TW.P_sp(12.0, 2.0))):
        BEZ_KRAWEDZI[:] = [SPI.bez_krawedzi()]; BEZ_BALUSTRADY[:] = [SPI.bez_balustrady()]
        Ssp_ = Siatka(); SPI.zbuduj(Ssp_, W); _dolacz(Ssp_)
        bud = bud.union(SPI.obrys()).union(TW.poly_sp([(SPI.U_SCH0, -1.5), (SPI.U_Z1, -1.5), (SPI.U_Z1, 1.0), (SPI.U_SCH0, 1.0)]))
    if GB_BRYLY:                                                   # 2.12: pomost (własna balustrada stalowa) i park bez balustrady
        BEZ_BALUSTRADY.append(GB.bez_balustrady())
        bud = bud.union(GB.obrys_schodow())                        # pod stopniami bez płyt terenu
        for u_ in d["ulice"]:                                      # zaułek przy Pałacyku: kostka granitowa jak na IMG_2967–2968
            if u_["osm"] == "w422809640" and not u_.get("nazwa"): u_["nazwa"] = "Rybi Rynek (zaułek)"
        d["nawierzchnie"] = list(d.get("nawierzchnie", [])) + GB.nawierzchnie(d, W, gb_polys.get(GB.OSM["lloyd"]))
        import rybi_rynek_2023 as RR23; d["nawierzchnie"] += RR23.nawierzchnie(W, d["nawierzchnie"])     # 2.12: chodnik z asfaltu przed teatrem, zaułek
    if MOST_B[0] is not None:                                      # 2.12 (IMG_2990–2999, 3003–3005): Most Bernardyński
        Smb_ = Siatka(); MB_.zbuduj(Smb_, MOST_B[0], W, HF); _dolacz(Smb_)
    if TRAPY:
        import barka_lemara as BL_
        St_ = Siatka()
        for ln_ in TRAPY: BL_.trap(St_, "barka", ln_, HF, TW.POZIOM_DOLNY)
        _dolacz(St_)
    Sj_ = Siatka(); TW.jaz(Sj_, WODA[0])
    if OKNO.bounds[2] >= TW.X_KONIEC_PASU - .5:                       # 2.12: Brda za granicą do morza (obraz, bez kolizji w grze)
        luka_ = woda(d, box(TW.X_KONIEC_PASU - 60.0, Y_SZEW, TW.X_KONIEC_PASU + 2.0, -280.0)).difference(OKNO)   # klin koryta pod pasem
        pola_bm = TW.brda_do_morza(Sj_, O, K, Y_SZEW + 12.0, luka_)
    _dolacz(Sj_)
    import plac_rynku as PR                                       # 1.12 (20:43, IMG_2743–2752): nawierzchnia Rynku 1:1
    nw_, det_rynku = PR.nawierzchnie(d, unary_union([q for _, q in d.get("nawierzchnie", [])] + [bud]), d.get("bez_trawy", []))
    d["nawierzchnie"] = list(d.get("nawierzchnie", [])) + nw_
    T, pola, mosty, (PLAC_, CHOD_, NABRZ_) = teren(d, bud, W)
    PR.detale(T, det_rynku); POMNIK_ = PR.pomnik(T)
    if PN_STREFA[0] is None:                                       # pierzeja północna nie zbudowana 1:1: ogródki i latarnie jak dotąd
        pn_ = [q for m_, q in nw_ if m_ == "pz_plyty" and q.intersects(unary_union([Polygon(u["linia"]).buffer(0) for u in d["ulice"] if u["osm"] == "w923208224"] or [Point(0, 0)]))]
        if pn_: PLAC_ = PLAC_.union(unary_union(pn_))
    else:                                                          # 1.12, 21:17: krzesła i parasole przy budynkach — na końcu, 1:1
        PLAC_ = PLAC_.difference(PN_STREFA[0])
    if MO_BRYLY: PLAC_ = PLAC_.difference(MO.strefa())                # przed blokiem z marketem: ławki i donice 1:1 (mostowa.py)
    if GB_BRYLY:                                                   # 2.12: pomost, schody i placyk przy Nowych Spichrzach bez ogródków i donic
        PLAC_ = PLAC_.difference(GB.strefa_bez_detali()); CHOD_ = CHOD_.difference(GB.strefa_bez_detali())
    import rybi_rynek_2023 as RR23_
    Dt, pola_d, punkty = detale(d, budynki + [{"poly": q, "osm": "pierzeja_" + k, "nazwa": "pierzeja"} for k, q in sorted(PW_BRYLY.items())] + [{"poly": q, "osm": "pierzeja_" + k} for k, q in sorted(PL_BRYLY.items()) if k != "Z1"] + [{"poly": q, "osm": "zachod_" + k} for k, q in sorted(PZ_BRYLY.items())] + [{"poly": q, "osm": "polnoc_" + k} for k, q in sorted(PN_BRYLY.items())] + [{"poly": q, "osm": "mostowa_" + k} for k, q in sorted(MO_BRYLY.items())] + [{"poly": q, "osm": "teatralny_" + k} for k, q in sorted(PT_BRYLY.items())] + [{"poly": q, "osm": "stary_port_" + k} for k, q in sorted(SPO_BRYLY.items())] + [{"poly": q, "osm": "grodzka_brzeg_" + k} for k, q in sorted(GB_BRYLY.items())] + [{"poly": q, "osm": "dluga76"} for q in D76_BRYLY.values()], PLAC_, CHOD_, NABRZ_, W, random.Random(5), bud.union(tramwaj_t1_obrys()))   # 9.12: latarnie i kioski omijają tramwaj-restaurację (nawierzchnia pod nim zostaje)
    if muzyka: punkty["muzyka"] = muzyka
    if balkon_dj.GLOSNIKI: punkty["glosniki"] = list(balkon_dj.GLOSNIKI)       # 10.12: kolumny BRAXHORN AUDIO (BraxR1Glosniki)
    punkty["drzewa"] = list(punkty.get("drzewa", [])) + MO_DRZEWA + PZ_SADZONKI
    # 2.12 (IMG_2866, 2872–2873): cis przy trybunach Spichlernej i płacząca wierzba na skarpie przy moście od Placu Teatralnego
    punkty["drzewa"] += (RR23_.drzewa() if OKNO.contains(Point(*RR23_.DRZEWO)) else [])
    punkty["drzewa"] += [[-97.4, -137.6, "iglaste"], [-116.8, -77.2, "duze"]] + (SPI.drzewa() if BEZ_KRAWEDZI else []) + (GB.drzewa(HF, OKNO, W) if GB_BRYLY else [])        # drzewo w kracie przed blokiem z marketem      # [plik, x0, z0, x1, z1, wys, głośność, głośnik1 xyz, głośnik2 xyz, materiał świateł, bpm, faza]
    # 8.12: drzewa na trawnikach przy Bernardyńskiej, Rondzie Jagiellonów i Jagiellońskiej (nowe pasy okna) — co ~9 m
    # z rozrzutem, 4 m od torów (sieć trakcyjna), różne gatunki generatora
    if TRAWNIK[0] is not None:
        Rr = random.Random(212); stare = [Point(p_[0], p_[1]) for p_ in punkty["drzewa"]]
        tory_ = unary_union([LineString(u["linia"]) for u in d["ulice"] if u.get("klasa") == "tory_tram" and len(u["linia"]) > 1])
        tr = TRAWNIK[0].intersection(unary_union([PAS_RONDO_JAG, PAS_BERN_PN, box(240, -275, 310, -140)])).difference(tory_.buffer(4.0)).buffer(-2.2)
        if not tr.is_empty:
            for x in np.arange(tr.bounds[0], tr.bounds[2], 9.0):
                for z in np.arange(tr.bounds[1], tr.bounds[3], 9.0):
                    q = Point(x + Rr.uniform(-3, 3), z + Rr.uniform(-3, 3))
                    if tr.contains(q) and all(q.distance(o) > 6 for o in stare):
                        punkty["drzewa"].append([round(q.x, 2), round(q.y, 2), Rr.choice(("duze", "srednie", "srednie", "iglaste"))]); stare.append(q)
    # drzewa na skarpie między Operą a Brdą (m44–m45: kilkanaście drzew na trawniku przed kręgami)
    if zabytki.OSM_OPERA in wlasne and TRAWNIK[0] is not None:
        op = wlasne[zabytki.OSM_OPERA]; Rd = random.Random(44)
        pas = TRAWNIK[0].intersection(op.buffer(40).difference(op.buffer(13))).intersection(box(op.bounds[0] - 10, -80, op.bounds[2] + 5, op.centroid.y))
        stare = [Point(p_[0], p_[1]) for p_ in punkty["drzewa"]]
        for x in np.arange(pas.bounds[0], pas.bounds[2], 7.5):
            for z in np.arange(pas.bounds[1], pas.bounds[3], 7.5):
                q = Point(x + Rd.uniform(-2, 2), z + Rd.uniform(-2, 2))
                if pas.buffer(-2.5).contains(q) and all(q.distance(o) > 6 for o in stare):
                    punkty["drzewa"].append([round(q.x, 2), round(q.y, 2), "duze" if Rd.random() < .35 else "srednie"]); stare.append(q)
    pola.update(pola_d); pola["kioski_miejsca"] = list(KIOSKI_POZ)
    import ogrodki_rynku as _OG                                                           # 8.12: ile parasoli (wszystkie otwarte), stolików i donic
    pola["ogrodki_rynku"] = dict(_OG.LICZNIK, pierzeje=dict(OGRODKI_RYNKU))
    for (g, m), c in Dt.dane().items():
        dd = D._c(g, m); b0 = len(dd["v"])
        for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
        dd["i"] += [b0 + q for q in c["i"]]
    pola["mosty_zespoly"] = mosty_scal(T, mosty, W)
    lina = lina_linoskoczka(T, d, W, HF)
    if lina:
        punkty["linoskoczek"] = [lina[0]]; punkty["linoskoczek_kier"] = lina[1]
        # figura w grze (paczka szyfrowana braxhorn-sklep-bydgoszcz-linoskoczek-01): [paczka, plik, x, z, kier_x, kier_z, y];
        # kier prostopadły do liny (drąg w poprzek), przód modelu (+z) wzdłuż liny — BraxBydgoszcz.ModeleWlasciciela
        (lx, ly, lz), (kx, kz) = lina[0], lina[1]
        # 9.12, 00:06 właściciel: „ten posąg… co wisi, to trochę większego bym zrobił, bo mało słabo widoczny jest” —
        # ósme pole: skala figury (stopy dalej na linie; BraxBydgoszcz.ModeleWlasciciela)
        punkty["modele"] = [["bydgoszcz_linoskoczek", "linoskoczek", lx, lz, round(kz, 4), round(-kx, 4), ly, LINOSKOCZEK_SKALA]]
    import plac_rynku as PR_
    punkty.setdefault("modele", []).extend([list(f) for f in PR_.FIGURY if OKNO.contains(Point(f[2], f[3]))])
    # 9.12 (właściciel 12:25: „ten wagonik, co tam miał stać na Długiej… szyby… żeby wyglądał premium”): tramwaj-restauracja
    # nr 33 przed Długą 43 (IMG_3080–3082) — model Tripo właściciela w paczce szyfrowanej braxhorn-sklep-bydgoszcz-tramwaj-01
    # (prawdziwe szyby, wnętrze restauracji, 10,8 m); pole 5–6: kierunek osi +x modelu (bok z numerem 33 do ulicy)
    if OKNO.contains(Point(*TRAMWAJ_T1["srodek"])):
        punkty.setdefault("modele", []).append([TRAMWAJ_T1["paczka"], TRAMWAJ_T1["plik"], *TRAMWAJ_T1["srodek"], *TRAMWAJ_T1["kier"]])
    # bariery (gra): Brda ucięta krawędzią okna = granicą miasta — tam nie ma muru nabrzeża; niewidzialna ściana od lustra
    # wody − 1 m do +3 m wzdłuż odcinka [x0, z0, x1, z1, y0, y1] (metry), żeby z tafli nie wyjść pod płotem granicy
    bar = []
    brzeg_okna = OKNO.exterior
    for q in getattr(W, "geoms", [W]):
        if q.is_empty: continue
        pts = list(q.exterior.coords)
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            if math.hypot(x1 - x0, z1 - z0) > .2 and brzeg_okna.distance(Point((x0 + x1) / 2, (z0 + z1) / 2)) < .3:
                bar.append([round(x0, 2), round(z0, 2), round(x1, 2), round(z1, 2), WODA[0].p1((x0 + x1) / 2, (z0 + z1) / 2) - 1.0, 3.0])
    punkty["bariery"] = bar
    import pierzeja_pn as _PN0
    if _PN0.SWIATLA: punkty["swiatla"] = list(_PN0.SWIATLA)                      # pracownia lodziarni SR7 (BraxBydgoszcz.Swiatla)
    # 2.12: drzewa na obniżonym terenie (taras, nabrzeże, Grodzka) — czwarte pole: wysokość podstawy (BraxBydgoszcz.Drzewa)
    if punkty.get("drzewa"):
        dx = np.array([p_[0] for p_ in punkty["drzewa"]]); dz = np.array([p_[1] for p_ in punkty["drzewa"]]); dh = HF(dx, dz)
        # 8.12: punkty z wysokością i szerokością (drzewa właściciela w parku urzędu) zachowują wszystkie pola
        punkty["drzewa"] = [list(p_) if len(p_) > 3 else list(p_[:3]) + ([round(.08 + float(h_), 2)] if abs(h_) > .01 else [])
                            for p_, h_ in zip(punkty["drzewa"], dh)]
    if "modele" in punkty: punkty["modele"] = punkty.pop("modele")              # modele na końcu (wczytywacz C# czyta do „]]”)
    (out / "rynek_punkty.json").write_text(json.dumps(punkty, ensure_ascii=False), encoding="utf-8")
    if T2_ is not None:                                   # 9.12: trasa tramwaju T2 dla edytora (BraxRynekTramwajT2.cs)
        bud_t2 = unary_union([b_["poly"] for b_ in budynki])
        pola["tramwaj_t2"] = TT2.zapisz(T2_[0], T2_[1], HF, MOST_B[0], K, O, unary_union([CHOD_, PLAC_]), bud_t2, out / "rynek_tramwaj_t2.json")
    import pierzeja_pn as _PN                                                         # punkty akcji (KUP LODY, sprzedawca)
    (out / "rynek_akcje.json").write_text(json.dumps({"akcje": _PN.AKCJE}, ensure_ascii=False, indent=1), encoding="utf-8")
    if TRAWNIK[0] is not None:                                   # trawa 3D w grze stoi na +0,11 — bez obniżonego brzegu
        zapisz_maske_trawy(TRAWNIK[0].difference(HF.zasieg()), punkty.get("drzewa", []), out / "rynek_trawa_maska.bin")
    for (g, m), c in T.dane().items():
        dd = D._c(g, m); b0 = len(dd["v"])
        for f in ("v", "n", "t", "uv", "uv1"): dd[f] += c[f]
        dd["i"] += [b0 + q for q in c["i"]]
    # 2.12: rzeźba lewego brzegu (teren_wys) — nawierzchnie i drobne po wierzchołku, budynki w całości z cokołem
    sztywne = TW.przesun(D, HF, WODA[0], cokol_mat_grup={"spichrz7": "k_szarobez", "spichrz9": "k_szarobez"}, most=MOST_B[0])
    pola["teren_wys"] = {"budynki_przesuniete": {k: round(v, 2) for k, v in sorted(sztywne.items())}, "woda_gorna": TW.POZIOM_GORNY, "woda_dolna": TW.POZIOM_DOLNY}
    zapisz_glb(scal_wg_materialu(D), out / "rynek.glb")
    G = scal_wg_budynku(D)
    uzyte = sorted({m for _, m in G.dane()})
    brak = [m for m in uzyte if m not in paleta.P and m not in ("okno", "okno_klatka")]
    if brak: raise SystemExit("materiały bez palety: " + ", ".join(brak))
    zapisz_bin(G, {m: paleta.P.get(m, {"okno": True}) for m in uzyte}, out / "rynek.bin",
               {"punkt_zerowy_gry": list(O), "K": K, "jednostka": "metr"}, "Stary Rynek, Mostowa, Focha, Brda — Bydgoszcz (OSM ODbL)")
    opis_all = {"budynki": opis, "teren": pola, "mostow": len(mosty), "trojkatow": trojkaty(D),
                "zakonczenia": [list(z_) for z_ in ZAKONCZENIA]}
    (out / "rynek_opis.json").write_text(json.dumps(opis_all, ensure_ascii=False, indent=1), encoding="utf-8")
    print(json.dumps({k: v for k, v in opis_all.items() if k != "budynki"} | {"budynkow": len(opis)}, ensure_ascii=False))


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else TU / "gen")
