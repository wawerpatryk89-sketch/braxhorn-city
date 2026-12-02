"""MIASTO R1 — Rybi Rynek, Grodzka i początek Podwala w stanie z kwietnia 2023 (decyzja właściciela 02.12.2026 17:30).

Układ jezdni, chodników i parkingów obrysowany z satelity właściciela (IMG_3286–3288, dopasowanie SIFT do zrzutów
3044/3045, błąd < 0,1 m między zrzutami) i sprawdzony na zdjęciach z 2023 (IMG_3245–3249, 3250, 3255, 3275–3277).
Właściciel 18:05: „jak czegoś nie widać, to poprowadź tak, żeby był chodnik… logika jest logiką”.

W strefie ZONA generator nie kładzie nic swojego — jezdnie, chodniki i parkingi są stąd:
  • Grodzka od Podwala na wschód: jezdnia z asfaltu 7 m (oś OSM), krawężniki granitowe po obu stronach.
    Chodnik północny 2,2 m między jezdnią a parkingiem; chodnik południowy od krawężnika do ścian teatru i domu nr 16,
    z kostki jak wszystkie chodniki (właściciel 18:33: asfalt zlewał się z jezdnią).
  • Grodzka na zachód od Podwala (między Rezydencją a spichrzami): jezdnia z asfaltu 6 m (IMG_3245), chodniki do ścian.
  • Podwale: oś pośrodku między Rezydencją a teatrem (OSM jest przesunięta 1,5 m na wschód), jezdnia 5,5 m (IMG_3244);
    przy skrzyżowaniu asfalt, od narożnika Rezydencji na południe bruk.
  • Uliczka Rybi Rynek: 6 m asfaltu od skrzyżowania do deptaka nad Brdą, dzieli parking na dwie części.
  • Parking zachodni (OSM w422809639): kostka betonowa na poziomie jezdni, 1,2 m chodnika przy ścianie spichrza.
    Parking wschodni: asfalt od uliczki do zaułka przy Pałacyku Lloyda, od deptaka (8,5 m od wody) do chodnika Grodzkiej;
    linie miejsc: rząd przy deptaku i podwójny rząd środkiem. Drzewo w kwadratowej kracie przy zaułku (satelita, IMG_3277).
  • Zaułek przy Pałacyku (OSM w422809640): 4,5 m z czerwonej kostki na poziomie chodnika (IMG_3250).
  • Deptak nad Brdą na wschód od uliczki: kostka od parkingu do granitowej krawędzi nabrzeża.
  • Wszystkie wklęsłe narożniki jezdni zaokrąglone (łuk krawężnika r = 2 m, IMG_3245 przy Rezydencji).
"""
import numpy as np
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

USUN_ULICE = {"w1421253945", "w1421253936", "w1421253937", "w1421253938", "w1421253939", "w1421253940"}
USUN_TERENY = {"w1421253941", "w1421253942", "w1421253943", "w1421253944"}
ASFALT = {"w1305089756", "w1222262721", "w422809638"}          # Grodzka (dwa odcinki), uliczka Rybi Rynek
OSM_PODWALE = "w45107522"

GRODZKA_W = [(-92.0, -173.9), (-86.9, -176.1), (-67.8, -184.2), (-55.6, -189.8)]
GRODZKA_E = [(-55.6, -189.8), (-49.0, -192.4), (-43.4, -194.5), (-24.8, -202.4), (-15.8, -206.3), (14.8, -218.4)]
PODWALE = [(-55.6, -189.8), (-61.4, -198.9), (-64.5, -206.6), (-65.0, -212.0), (-64.6, -230.0), (-63.0, -242.0), (-61.8, -252.0),
           (-59.6, -260.5), (-58.9, -268.0), (-59.9, -284.0), (-60.5, -298.0), (-60.5, -330.0), (-58.9, -338.6)]
# 19:02: dalej na południe (satelita IMG_3304–3309). 2.12 22:55: od Kubryka na południe oś 1,6 m na zachód — na IMG_3218
# (kamera wyrównana na oknach Podwala 5) bruk jezdni zaczyna się na x −58,0, a przed Podwalem 5 i ogródkiem leżą płyty
# chodnika szerokie na 7,7 m (IMG_3218–3222); wcześniej krawężnik był na −56,4
PODWALE_OSM = {"w45107522", "w361462181", "w1131994529", "w1368343139"}
KRETA = [(-94.2, -245.5), (-61.8, -252.8)]                       # OSM w701105218, 4,5 m bruku (IMG_3232, 3239)
# 19:02 (satelita IMG_3304–3309, zdjęcia IMG_3216–3244): korytarz Podwala od teatru do Teofila Magdzińskiego i Kręta.
# Granice: lica budynków (OSM), płot parkingu wschodniego na x −54,2 (satelita; OSM −57,2), płot ogródka pubu −55,0,
# murek z trawnikiem przy parkingu zachodnim, płot przy Magdzińskiego 9.
KORYTARZ_POD = [(-71.0, -212.0), (-60.0, -212.0), (-60.0, -224.7), (-58.8, -224.8), (-59.3, -228.8), (-57.5, -251.06),
                (-53.86, -251.32), (-53.32, -258.2), (-54.2, -262.2), (-54.2, -285.6), (-55.0, -285.6), (-55.0, -298.3),
                (-54.8, -305.3), (-50.3, -305.4), (-50.3, -317.5), (-49.5, -317.3), (-50.0, -329.0), (-50.0, -331.0),
                (-65.0, -331.0), (-65.0, -329.6), (-64.0, -318.1), (-62.8, -305.3), (-67.0, -304.5), (-74.7, -303.6),
                (-74.3, -298.3), (-72.5, -286.1), (-72.2, -284.5), (-73.3, -284.2), (-72.6, -275.0), (-72.3, -271.1),
                (-71.3, -260.4), (-90.0, -255.7), (-90.0, -236.0), (-71.0, -236.0)]
TRAWNIKI_POD = [[(-71.3, -260.4), (-69.8, -257.4), (-67.9, -258.5), (-67.8, -262.5), (-68.5, -264.0), (-69.3, -265.7), (-69.3, -271.5), (-72.3, -271.1)],
                [(-72.6, -275.0), (-71.0, -275.1), (-69.3, -275.8), (-68.9, -283.1), (-72.0, -286.1), (-72.5, -286.1), (-72.2, -284.5), (-73.3, -284.2)]]
ZATOKA_POD = (-283.0, -259.5)                                    # zatoka postojowa po zachodniej stronie (auta na satelicie)
PARKING_POD_W = [(-54.2, -262.2), (-25.8, -262.8), (-21.2, -262.9), (-18.9, -283.4), (-33.5, -284.3), (-54.2, -285.6)]
PARKING_POD_Z = [(-71.8, -260.9), (-94.3, -255.1), (-104.0, -252.9), (-112.0, -252.4), (-118.0, -284.0), (-102.7, -286.8),
                 (-85.2, -282.2), (-73.3, -284.6), (-72.6, -275.0), (-72.3, -271.1)]   # 19:25: cały plac do tyłów Starego Rynku (IMG_3229)
PLOT_POD_Z = [[(-72.3, -271.1), (-71.3, -260.4), (-94.3, -254.6), (-103.3, -252.4)],      # płot panelowy z prętów (IMG_3229)
              [(-72.6, -275.0), (-73.3, -284.2)]]
BRAMA_POD_Z = ((-72.75, -266.6), (-72.4, -270.9))                    # brama przesuwna odsunięta na płn. (otwarta)
ULICZKA = [(-49.0, -192.4), (-47.6, -188.9), (-43.5, -178.0), (-42.9, -176.5), (-39.5, -167.6), (-39.3, -163.0)]
ZAULEK = [(-0.6, -169.5), (-2.3, -178.1), (-7.3, -190.8), (-12.0, -202.9), (-14.2, -205.0)]
PARKING_ZACH = [(-66.8, -153.6), (-62.9, -151.4), (-48.2, -157.4), (-45.5, -159.2), (-44.1, -161.3), (-43.1, -163.8),
                (-43.3, -165.9), (-51.1, -185.3), (-67.6, -179.8), (-76.9, -175.7)]
SZER = {"gw": 6.0, "ge": 7.0, "pod": 5.5, "ul": 6.0, "za": 4.5}
CHODNIK_N = 2.2                 # chodnik północny Grodzkiej (OSM w422679899: 2,3 m od jezdni do parkingu zachodniego)
DEPTAK = 8.5                    # od wody do parkingu wschodniego (satelita: rząd słupków i aut ~8 m od krawędzi)
DRZEWO = (-7.8, -176.8)           # korona na satelicie IMG_3287
PODWALE_BRUK_Z = -203.0         # od narożnika Rezydencji na południe Podwale z bruku (IMG_3244), wyżej asfalt (IMG_3246)
# wschodnia granica strefy: ściana zachodnia Pałacyku Lloyda i dalej na południe przez Grodzką do seminarium
WSCHOD = Polygon([(2.4, -140.0), (2.4, -184.0), (1.2, -189.4), (-1.6, -196.4), (-4.8, -204.4), (-6.3, -220.6),
                  (-120.0, -260.0), (-120.0, -140.0)])


def _gladka(p, n=4):
    """Wygładzenie osi (Chaikin, końce na miejscu): łuki zamiast załamań (właściciel 18:33: „jak są zaokrąglone,
    to mają być zaokrąglone, a nie kwadraciki”)."""
    p = [tuple(map(float, q)) for q in p]
    for _ in range(n):
        q = [p[0]]
        for a, b in zip(p, p[1:]):
            q += [(.75 * a[0] + .25 * b[0], .75 * a[1] + .25 * b[1]), (.25 * a[0] + .75 * b[0], .25 * a[1] + .75 * b[1])]
        q.append(p[-1]); p = q
    return p


def _L(p): return LineString(_gladka(p))


def _zaokr(g, r):
    """Zaokrąglenie narożników wypukłych (otwarcie) i wklęsłych (domknięcie) promieniem r."""
    return g.buffer(-r, join_style=1).buffer(2 * r, join_style=1).buffer(-r, join_style=1)


def zona():
    """Obszar, w którym nawierzchnie są stąd (bez wody i budynków — te odejmuje generator)."""
    korytarz = unary_union([_L(GRODZKA_W).buffer(6.5), _L(GRODZKA_E).buffer(13.0),
                            _L(PODWALE).intersection(box(-80, -219.0, -40, -185)).buffer(7.5, cap_style=2)])
    parkingi = unary_union([Polygon(PARKING_ZACH).buffer(.3, join_style=2),
                            Polygon([(-45.0, -150.0), (2.4, -150.0), (2.4, -215.0), (-45.0, -200.0)])])
    stara = unary_union([korytarz, parkingi]).intersection(WSCHOD).intersection(box(-92.0, -219.0, 2.4, -148.0))
    return stara.union(Polygon(KORYTARZ_POD).buffer(0))


def drogi():
    """Jezdnie (bez parkingów) z łukami r = 2 m na wklęsłych narożnikach skrzyżowań."""
    pod = _L(PODWALE)
    pn = pod.buffer(SZER["pod"] / 2, cap_style=2).intersection(box(-90, -246, -30, -150))
    pd = pod.buffer(2.5, cap_style=2).intersection(box(-90, -400, -30, -246))                    # na południe od Krętej 5,0 m
    j = unary_union([_L(GRODZKA_W).buffer(SZER["gw"] / 2, cap_style=2), _L(GRODZKA_E).buffer(SZER["ge"] / 2, cap_style=2),
                     pn, pd, _L(ULICZKA).buffer(SZER["ul"] / 2, cap_style=2), LineString(KRETA).buffer(2.25, cap_style=2)])
    return j.buffer(3.0, join_style=1).buffer(-3.0, join_style=1)                   # łuk krawężnika r = 3 m


def parking_zach(bud=None):
    p = Polygon(PARKING_ZACH).buffer(0)
    if bud is not None: p = p.difference(bud.buffer(1.2, join_style=2))
    return _zaokr(p, 2.0)


def parking_wsch(W):
    lane = _L(ULICZKA); za = _L(ZAULEK)
    wsch_uliczki = Polygon(list(lane.coords) + [(-20.0, -150.0)][:0] + [(2.4, -150.0), (2.4, -215.0)]).buffer(0)
    zach_zaulka = Polygon(list(za.coords) + [(-14.2, -215.0), (-80.0, -215.0), (-80.0, -150.0), (-0.6, -150.0)]).buffer(0)
    p = box(-46.0, -212.0, 2.4, -150.0).intersection(wsch_uliczki).intersection(zach_zaulka)
    p = p.difference(W.buffer(DEPTAK)).difference(_L(GRODZKA_E).buffer(SZER["ge"] / 2 + CHODNIK_N))
    p = p.difference(za.buffer(SZER["za"] / 2))
    return _zaokr(p, 2.0).difference(krata())


def krata():
    """Kwadratowa krata drzewa 2,4 × 2,4 m: w środku trawnik 1,9 m, dookoła ramka (krawężnik)."""
    x, z = DRZEWO
    return box(x - 1.2, z - 1.2, x + 1.2, z + 1.2)


def trawnik_kraty():
    x, z = DRZEWO
    return box(x - .95, z - .95, x + .95, z + .95)


def uklad(W, bud=None):
    """{'jezdnie', 'parking_kostka', 'bruk', 'trawa'} — geometria strefy w metrach świata."""
    pz, pw = parking_zach(bud), parking_wsch(W)
    jez = unary_union([drogi(), pz, pw])
    jez = jez.buffer(1.0, join_style=1).buffer(-1.0, join_style=1).difference(krata())   # wklęsłe styki parking–uliczka: łuk r = 1 m
    wysp = box(-53.0, -190.0, -40.0, -158.0).difference(jez)                    # pasek między parkingiem zachodnim a uliczką:
    jez = jez.union(unary_union([q for q in getattr(wysp, "geoms", [wysp])        # parking otwarty na uliczkę (satelita)
                                 if q.geom_type == "Polygon" and q.area < 40.0 and q.intersects(box(-50.0, -186.0, -42.0, -162.0))]))
    zat = zatoka()
    jez = jez.union(zat)
    bruk = unary_union([_L(PODWALE).buffer(SZER["pod"] / 2 + .5, cap_style=2).intersection(box(-90, -400, -40, PODWALE_BRUK_Z)),
                        LineString(KRETA).buffer(3.0, cap_style=2)]).difference(zat)
    trawa = unary_union([trawnik_kraty()] + [Polygon(t).buffer(0) for t in TRAWNIKI_POD])
    return {"jezdnie": jez, "parking_kostka": unary_union([pz, zat]), "bruk": bruk, "trawa": trawa}


def zatoka():
    """Zatoka postojowa 2,4 m wzdłuż zachodniej krawędzi Podwala (z −259,5…−283), łuki 2 m na końcach."""
    ln = _L(PODWALE); a = ln.buffer(2.5 + 2.4, single_sided=False, cap_style=2).difference(ln.buffer(2.5, cap_style=2))
    a = a.intersection(box(-70, ZATOKA_POD[0], ln.centroid.x - .1, ZATOKA_POD[1]))
    a = unary_union([q for q in getattr(a, "geoms", [a]) if q.centroid.x < -60.0])
    return _zaokr(a, 1.0) if not a.is_empty else a


def zaulek():
    return _L(ZAULEK).buffer(SZER["za"] / 2, cap_style=2).difference(drogi())


def chodnik_asfalt():
    """Chodnik z asfaltu przed teatrem i domem nr 16 (IMG_3249, 3276) i wzdłuż teatru po Podwalu (IMG_3244):
    od krawężnika do ścian, od narożnika Podwala do wschodniego końca domu nr 16 (x −24,5)."""
    pas_g = _L(GRODZKA_E).buffer(13.0, single_sided=True)
    if pas_g.centroid.y > _L(GRODZKA_E).centroid.y: pas_g = _L(GRODZKA_E).buffer(-13.0, single_sided=True)
    pas_g = pas_g.intersection(box(-70.0, -230.0, -24.5, -185.0))
    pas_p = Polygon([(-55.6, -189.8), (-61.4, -198.9), (-64.5, -206.6), (-65.0, -212.0), (-64.9, -219.0), (-50.0, -219.0), (-50.0, -195.0)])
    return unary_union([pas_g, pas_p]).difference(drogi()).intersection(zona())


def _ogrodek_kubryka():
    import grodzka_brzeg as _GB
    return Polygon(_GB.KUB_OGROD).buffer(0)


def nawierzchnie(W, istniejace=()):
    """[(materiał, polygon)] na poziomie chodnika; bez nakładania na nawierzchnie innych modułów (Pałacyk, spichrze)."""
    zajete = unary_union([q for _, q in istniejace]) if istniejace else Polygon()
    jez = uklad(W)["jezdnie"]
    # 18:33 (właściciel: „po co to szare przy domku… chodnik zrobiony normalnie”): chodnik przed teatrem i domem nr 16
    # z kostki jak wszystkie chodniki (asfalt zlewał się z jezdnią) — chodnik_asfalt() zostaje tylko jako obrys
    out = [("rr_zaulek", zaulek().difference(jez).difference(zajete)),
           ("asfalt", Polygon(PARKING_POD_W).buffer(-.25, join_style=2).difference(zajete)),        # parkingi za płotami (Podwale 6)
           ("asfalt", Polygon(PARKING_POD_Z).buffer(-.25, join_style=2).difference(zajete)),
           ("rr_parking", _ogrodek_kubryka().difference(zajete))]                         # ogródek pubu: płyty betonowe (IMG_3221)
    return [(m, q) for m, q in out if not q.is_empty]


def _rzad(p0, t, n, dl, gl, szer=2.5, w=.12):
    p0, t, n = np.asarray(p0, float), np.asarray(t, float), np.asarray(n, float)
    t = t / np.linalg.norm(t); n = n / np.linalg.norm(n); out = []
    k_max = int(dl // szer)
    for k in range(k_max + 1):
        a = p0 + t * k * szer
        out.append(LineString([tuple(a), tuple(a + n * gl)]).buffer(w / 2, cap_style=2))
    out.append(LineString([tuple(p0), tuple(p0 + t * k_max * szer)]).buffer(w / 2, cap_style=2))
    return out


def znaki(W):
    """Linie miejsc postojowych 2,5 × 5 m na parkingu wschodnim (asfalt): rząd przy deptaku, podwójny rząd środkiem
    (satelita IMG_3287). Parking zachodni z kostki bez linii (satelita, IMG_3277)."""
    pw = parking_wsch(W)
    L = []
    t = np.array((1.0, -.34)); t /= np.linalg.norm(t); n = np.array((-t[1], t[0]))
    if n[1] > 0: n = -n                                                # na południe (od deptaka)
    a = np.array((-37.0, -158.0 + .34 * 4 - DEPTAK - 1.0))
    L += _rzad(a + n * .0, t, n, 26.0, 5.0)                            # rząd przy deptaku (linia tylna wzdłuż deptaka)
    s = a + n * 11.5
    L += _rzad(s, t, n, 22.0, -5.0) + _rzad(s, t, n, 22.0, 5.0)       # podwójny rząd: wspólna linia środkowa
    return unary_union(L).intersection(pw.buffer(-.35))


def drzewa():
    return [[DRZEWO[0], DRZEWO[1], "duze"]]                  # drzewa nad ogródkiem Kubryka są już w OSM (−53,5/−285,9; −45,4/−286,3)


def popraw(d):
    """Dane OSM → stan z 2023: bez nowego placu Rybi Rynek, asfalt na Grodzkiej i uliczce, Podwale pośrodku, 5,5 m."""
    d["ulice"] = [u for u in d["ulice"] if u["osm"] not in USUN_ULICE]
    d["tereny"] = [t for t in d["tereny"] if t["osm"] not in USUN_TERENY]
    for u in d["ulice"]:
        if u["osm"] in ASFALT:
            u["asfalt_2023"] = True; u["nawierzchnia"] = "asphalt"
        if u["osm"] == OSM_PODWALE:
            u["linia"] = [list(p) for p in PODWALE[::-1]] if u["linia"][0][1] < u["linia"][-1][1] else [list(p) for p in PODWALE]
        if u["osm"] in PODWALE_OSM:
            u["szer_m"] = 5.0
    for t in d["tereny"]:                                                # płoty i murek wg satelity i zdjęć (IMG_3224–3229)
        if t["osm"] == "w415808885":
            t["linia"] = [[-54.2, z] if x < -55 else [x, z] for x, z in t["linia"]]
        elif t["osm"] == "w671340218":
            t["linia"] = [[-54.2, z] if abs(z + 285.6) < .2 else [-55.0, z] for x, z in t["linia"]]
        elif t["osm"] in ("w701430835", "w891526917"):
            t["rodzaj"] = "usuniete_2023"                                # płot panelowy budowany tu (IMG_3229); wewnętrznego nie ma
    for t in d["tereny"]:                                                # 2.12 22:00: płot ogródka Kubryka budowany w grodzka_brzeg.kubryk
        if t["osm"] == "w671340218": t["rodzaj"] = "usuniete_2023"
    import grodzka_brzeg as _GB
    for b in d["budynki"]:                                               # pawilon pubu: lico zachodnie z satelity (IMG_3307), nie z OSM
        if b["osm"] == "w139710921":
            b["obrys"] = [list(p) for p in _GB.KUB_PAW] + [list(_GB.KUB_PAW[0])]; b["poly"] = Polygon(_GB.KUB_PAW).buffer(0)
    return d


def stylowe():
    """Czarne latarnie stylowe: przy wjeździe na parking Rybiego Rynku i wzdłuż zachodniego chodnika Podwala (IMG_3239, 3216)."""
    out = list(STYLOWE)
    ln = _L(PODWALE)
    for s in np.arange(ln.project(Point(-64.8, -222.0)), ln.project(Point(-62.0, -250.0)), 22.0):   # tylko tam, gdzie są na zdjęciach (IMG_3239–3242)
        p = np.array(ln.interpolate(s).coords[0]); q = np.array(ln.interpolate(s + .5).coords[0])
        t = (q - p) / np.linalg.norm(q - p); n = np.array((-t[1], t[0]))
        if n[0] > 0: n = -n                                              # na zachód
        w = (2.75 if p[1] > -246 else 2.5) + (2.4 if ZATOKA_POD[0] < p[1] < ZATOKA_POD[1] else 0.0) + .75
        out.append(tuple(np.round(p + n * w, 2)))
    return out


# ------------------------------------------------------------------------------------------------- wyposażenie (2023)
# IMG_3245–3247, 3250, 3276: wysokie szare latarnie z dwoma ramionami wzdłuż północnej strony Grodzkiej, czerwony słup
# ogłoszeniowy przy narożniku spichrza, czarna latarnia stylowa i parkomat przy wjeździe na parking zachodni.
SLUP_OGL = (-72.4, -180.2)
STYLOWE = [(-51.8, -188.3)]
PARKOMAT = (-50.4, -187.7)


def latarnie_wysokie():
    """Punkty co ~21 m na chodniku północnym Grodzkiej (4,6 m od osi), od spichrza do zaułka (IMG_3245, 3276)."""
    out = []
    for os_, s0, s1 in ((GRODZKA_W, 6.0, 40.0), (GRODZKA_E, 14.0, 44.0)):
        ln = _L(os_)
        for s in np.arange(s0, min(s1, ln.length) + .01, 21.0):
            p = np.array(ln.interpolate(s).coords[0]); q = np.array(ln.interpolate(min(ln.length, s + .5)).coords[0])
            t = (q - p) / np.linalg.norm(q - p); n = np.array((-t[1], t[0]))
            if n[1] < 0: n = -n                                              # na północ
            w = (SZER["gw"] if os_ is GRODZKA_W else SZER["ge"]) / 2 + 1.0
            out.append((tuple(p + n * w), float(np.arctan2(t[1], t[0]))))
    return out


def wyposazenie(S, CHOD):
    """Bryły do siatki detali (poziom chodnika +0,12, przesuwa je pole wysokości jak resztę detali). Zwraca punkty latarni."""
    from kit import UP
    up = np.array(UP, float); pkt = []
    for (x, z), ob in latarnie_wysokie():
        if not CHOD.contains(Point(x, z)): continue
        p = np.array([x, .12, z]); t = np.array([np.cos(ob), 0., np.sin(ob)])
        S.rura("latarnie", "rr_latarnia_szara", p, p + up * .9, .11, seg=10)
        S.rura("latarnie", "rr_latarnia_szara", p + up * .9, p + up * 8.6, .075, seg=10)
        for sg in (-1, 1):                                                  # dwa ramiona w osi chodnika
            a = p + up * 8.3; b = a + t * sg * 1.45 + up * .18
            S.rura("latarnie", "rr_latarnia_szara", a, b, .04, seg=6)
            n = np.cross(up, t)
            S.box("latarnie", "rr_latarnia_szara", b - t * (.3 if sg > 0 else -.3) * 0 - t * .3 - n * .14 - up * .03, t, up, n, .6, .08, .28)
            S.box("latarnie", "klosz", b - t * .28 - n * .12 - up * .045, t, up, n, .56, .02, .24)
        pkt.append([round(x, 2), round(z, 2), "stylowa"])
    for pl in PLOT_POD_Z:                                                     # płot panelowy: słupki co 2,5 m, pręty co 0,12 m
        for (x0, z0), (x1, z1) in zip(pl, pl[1:]):
            a = np.array([x0, .12, z0]); b = np.array([x1, .12, z1]); Lp = float(np.linalg.norm(b - a)); t = (b - a) / Lp
            n = np.cross(up, t)
            S.box("ploty", "rr_beton_krawez", a - n * .1, t, up, n, Lp, .22, .2)
            for k in np.arange(0, Lp + .01, 2.5): S.box("ploty", "rr_plot_antracyt", a + t * min(k, Lp - .06) - n * .03 + up * .22, t, up, n, .06, 1.45, .06)
            for v in (.32, 1.55): S.box("ploty", "rr_plot_antracyt", a - n * .015 + up * v, t, up, n, Lp, .05, .03)
            for k in np.arange(.06, Lp, .12): S.box("ploty", "rr_plot_antracyt", a + t * k - n * .01 + up * .22, t, up, n, .02, 1.42, .02)
    (x0, z0), (x1, z1) = BRAMA_POD_Z                                           # brama przesuwna (otwarta, za płotem)
    a = np.array([x0, .12, z0]); b = np.array([x1, .12, z1]); Lp = float(np.linalg.norm(b - a)); t = (b - a) / Lp; n = np.cross(up, t)
    for v in (.3, 1.6): S.box("ploty", "rr_plot_antracyt", a + up * v, t, up, n, Lp, .07, .05)
    for k in np.arange(.05, Lp, .12): S.box("ploty", "rr_plot_antracyt", a + t * k + up * .3, t, up, n, .025, 1.3, .025)
    x, z = SLUP_OGL; c = np.array([x, .12, z])                                # słup ogłoszeniowy: walec 3 m, cokół, daszek
    S.rura("detale", "rr_cokol_ciemny", c, c + up * .35, .62, seg=16)
    S.rura("detale", "rr_slup_czerwony", c + up * .35, c + up * 2.9, .55, seg=16)
    S.rura("detale", "rr_cokol_ciemny", c + up * 2.9, c + up * 3.05, .66, seg=16)
    S.rura("detale", "rr_cokol_ciemny", c + up * 3.05, c + up * 3.35, .35, seg=12, kapsle=True)
    x, z = PARKOMAT; o = np.array([x - .25, .12, z - .17])                    # parkomat: szara skrzynka z ekranem
    S.box("detale", "rr_latarnia_szara", o, np.array([1., 0, 0]), up, np.array([0, 0, 1.]), .5, 1.65, .34)
    S.box("detale", "rr_ekran", o + np.array([.08, 1.05, -.01]), np.array([1., 0, 0]), up, np.array([0, 0, 1.]), .34, .3, .02)
    return pkt
