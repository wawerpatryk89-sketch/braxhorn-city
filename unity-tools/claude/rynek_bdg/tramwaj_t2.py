"""MIASTO R1 — tramwaj T2 na Starym Rynku (9.12.2026).

Właściciel 20:11–20:20: „tramwaj ma być funkcjonalny… wsiadam i mogę nim jechać”, „z miasta na Stary Rynek tramwaj… zrób,
gdzie możesz tramwaj”. Między miastem a Rynkiem leży osiedle bez ulicy, którą dałoby się poprowadzić tory (przegląd ulic
osiedla 9.12), więc drugi tramwaj jeździ po PRAWDZIWYCH torach OSM przy Starym Rynku:

    pętla Bernardyńska (przy szwie z osiedlem) → Bernardyńska (tor wschodni) → Most Bernardyński → Rondo Jagiellonów
    (dookoła ronda pasem wewnętrznym, przeciwnie do wskazówek zegara) → Most Bernardyński → Bernardyńska (tor zachodni)
    → pętla.

Dorobione są tylko dwie pętle do zawracania (skład jedzie zawsze przodem): kropla przy szwie (tor wschodni przechodzi
w półokrąg R 12,5 m po stronie wschodniej, wjazd z toru zachodniego łukiem przez tor wschodni) i przejazd dookoła ronda.
Szyny i sieć trakcyjna pętli rysuje generator jak resztę torów (linie „tory_tram” dopisane do danych).

Wynik: gen/rynek_tramwaj_t2.json — trasa w jednostkach gry (x, y, z co 0,5 j., y z rzeźby terenu i pomostu mostu),
limity prędkości w łukach, przystanki (czoło składu), słupy z tablicą i wiaty na chodniku po prawej stronie.
Tramwaj stawia edytor (BraxRynekTramwajT2.cs) z tego samego modelu CAF co T1.
"""
import json
import math

import numpy as np
import shapely
from shapely.geometry import LineString, Point, Polygon, box
from shapely.geometry.polygon import orient
from shapely.ops import unary_union

TOR_PN = ["w651806625", "w122706414", "w122706410"]     # na północ: Bernardyńska (wsch.) → Most Bernardyński → rondo
TOR_PD = ["w330047700", "w122710431", "w920723069"]     # na południe: rondo → most → Bernardyńska (zach.)
R_PETLI = 12.5           # półokrąg pętli przy szwie (m) — jak łuki T1 (16 j. gry)
Z_PETLI = -430.0         # środek półokręgu (m układu Rynku); szew z = −451,6
Z_ROZJAZDU = -380.0      # tor zachodni odbija na pętlę
RONDO_ODS = 2.5          # pas wewnętrzny ronda: oś ronda przesunięta do środka (m)
R_NAROZA = 12.0          # najmniejszy łuk przejazdu dookoła ronda (wyspa jest zaokrąglonym kwadratem)
TH_WJAZD, TH_ZJAZD = -10.0, 200.0                       # kąty wjazdu i zjazdu z ronda (od osi x, przeciwnie do zegara)
KROK_GRY = .5            # odstęp punktów trasy (j. gry)
VMAX, A_BOK = 8.3, 1.1   # jak T1: 30 km/h, przyspieszenie boczne w łukach
PRZYSTANKI = [           # (nazwa, który odcinek, z czoła składu)
    ("T2 · PĘTLA BERNARDYŃSKA", "petla", None),
    ("T2 · BERNARDYŃSKA", "pn", -362.0),
    ("T2 · RONDO JAGIELLONÓW", "pn", -168.0),
    ("T2 · RONDO JAGIELLONÓW", "pd", -172.0),
    ("T2 · BERNARDYŃSKA", "pd", -362.0),
]


def _lancuch(d, ids):
    L = {u["osm"]: [tuple(p) for p in u["linia"]] for u in d["ulice"] if u.get("klasa") == "tory_tram"}
    pts = list(L[ids[0]])
    for k in ids[1:]:
        q = L[k]
        if math.dist(q[-1], pts[-1]) < math.dist(q[0], pts[-1]): q = q[::-1]
        pts += q[1:] if math.dist(q[0], pts[-1]) < .5 else q
    return LineString(pts)


def _bezier(p0, t0, p3, t3, k0=None, k3=None, n=40):
    p0, p3 = np.array(p0, float), np.array(p3, float)
    t0 = np.array(t0, float) / (np.linalg.norm(t0) or 1); t3 = np.array(t3, float) / (np.linalg.norm(t3) or 1)
    L = np.linalg.norm(p3 - p0)
    p1 = p0 + t0 * (k0 or L * .4); p2 = p3 - t3 * (k3 or L * .4)
    u = np.linspace(0, 1, n)[:, None]
    return ((1 - u) ** 3) * p0 + 3 * ((1 - u) ** 2) * u * p1 + 3 * (1 - u) * (u ** 2) * p2 + (u ** 3) * p3


def _kier(ln, s):
    a = ln.interpolate(max(0.0, s - 2.0)); b = ln.interpolate(min(ln.length, s + 2.0))
    v = np.array([b.x - a.x, b.y - a.y]); return v / (np.linalg.norm(v) or 1)


def _s_przy_z(ln, z):
    """Odległość wzdłuż linii do punktu, gdzie linia przecina poziom z (pierwsze przecięcie)."""
    x = ln.intersection(LineString([(-1e4, z), (1e4, z)]))
    p = getattr(x, "geoms", [x])[0]
    return ln.project(p)


def trasa_2d(d, wyspa):
    """Zamknięta trasa T2 w metrach Rynku [(x, z)], odcinki (do szyn pętli) i punkty przystanków."""
    N = _lancuch(d, TOR_PN); S = _lancuch(d, TOR_PD)
    # pętla przy szwie: półokrąg stycznie do toru wschodniego
    sM = _s_przy_z(N, Z_PETLI); M = N.interpolate(sM)
    tM = _kier(N, sM)                                            # kierunek jazdy na torze wschodnim (na północ)
    prawo = np.array([tM[1], -tM[0]])                            # prawa strona = wschód
    C = np.array([M.x, M.y]) + prawo * R_PETLI
    E = C + prawo * R_PETLI                                      # punkt wschodni półokręgu (wjazd od północy)
    a0 = math.atan2(E[1] - C[1], E[0] - C[0])
    luk = [C + R_PETLI * np.array([math.cos(a0 - math.pi * k / 60), math.sin(a0 - math.pi * k / 60)]) for k in range(61)]  # zgodnie z zegarem
    sD = _s_przy_z(S, Z_ROZJAZDU); D = S.interpolate(sD); tD = _kier(S, sD)
    tE = -tM                                                      # w punkcie E jazda na południe (równolegle do toru)
    wjazd = _bezier((D.x, D.y), tD, E, tE, k0=18.0, k3=22.0)
    # rondo: pas wewnętrzny, przeciwnie do wskazówek zegara
    ring = orient(wyspa.buffer(-RONDO_ODS - R_NAROZA, 32).buffer(R_NAROZA, 32), 1.0).exterior   # narożniki wyspy łukiem R 12 m
    Cr = np.array(wyspa.centroid.coords[0])
    ringp = np.array([ring.interpolate(t).coords[0] for t in np.arange(0, ring.length, 1.0)])
    kat = np.degrees(np.arctan2(ringp[:, 1] - Cr[1], ringp[:, 0] - Cr[0]))
    i0 = int(np.argmin(np.abs((kat - TH_WJAZD + 180) % 360 - 180))); i1 = int(np.argmin(np.abs((kat - TH_ZJAZD + 180) % 360 - 180)))
    idx = [i0]; i = i0
    while i != i1: i = (i + 1) % len(ringp); idx.append(i)
    rondo = ringp[idx]
    A = np.array(N.coords[-1]); tA = _kier(N, N.length); B = np.array(S.coords[0]); tB = _kier(S, 0.0)
    tR0 = rondo[1] - rondo[0]; tR1 = rondo[-1] - rondo[-2]
    do_ronda = _bezier(A, tA, rondo[0], tR0, k0=14.0, k3=14.0)
    z_ronda = _bezier(rondo[-1], tR1, B, tB, k0=14.0, k3=14.0)
    pn = np.array([N.interpolate(t).coords[0] for t in np.arange(sM, N.length, 1.0)])
    pd = np.array([S.interpolate(t).coords[0] for t in np.arange(0.0, sD, 1.0)])
    czesci = [pn, do_ronda[1:], rondo[1:], z_ronda[1:], pd, wjazd[1:], np.array(luk[1:-1])]
    P = np.vstack(czesci)
    # przystanki: czoło składu (punkt na trasie), kierunek jazdy
    przyst = []
    for nazwa, odc, z in PRZYSTANKI:
        if odc == "petla": q = E + tE * 2.0
        elif odc == "pn": q = np.array(N.interpolate(_s_przy_z(N, z)).coords[0])
        else: q = np.array(S.interpolate(_s_przy_z(S, z)).coords[0])
        przyst.append((nazwa, q))
    # szyny dorobione (pętla przy szwie i przejazd dookoła ronda) — linie tory_tram dla generatora
    szyny = [np.vstack([wjazd, np.array(luk[1:])]), np.vstack([do_ronda, rondo[1:], z_ronda[1:]])]
    return P, przyst, szyny


def dopisz_szyny(d, wyspa):
    """Dopisuje do d['ulice'] linie tory_tram pętli T2 (rysuje je generator z siecią trakcyjną); zwraca trasę 2D."""
    P, przyst, szyny = trasa_2d(d, wyspa)
    # tory Bernardyńskiej na południe od pętli (do szwu) nie są już potrzebne — pętla jest krańcówką, tor nie wchodzi w szew
    for u in d["ulice"]:
        if u.get("klasa") != "tory_tram" or u["osm"] not in ("w651806625", "w920723069"): continue
        z_ = Z_PETLI if u["osm"] == "w651806625" else Z_ROZJAZDU
        g_ = LineString(u["linia"]).intersection(box(-1e4, z_ - .05, 1e4, 1e4))
        g_ = max(getattr(g_, "geoms", [g_]), key=lambda q_: q_.length)
        if g_.geom_type == "LineString" and g_.length > 1: u["linia"] = [[round(x, 2), round(z, 2)] for x, z in g_.coords]
    for k, q in enumerate(szyny):
        d["ulice"].append({"osm": "t2_petla_%d" % k, "klasa": "tory_tram", "nazwa": "T2 — pętla", "most": None, "warstwa": None,
                           "nawierzchnia": None, "pasy": None, "jednokier": None, "obszar": None, "tory": None,
                           "linia": [[round(float(x), 2), round(float(z), 2)] for x, z in q]})
    return P, przyst


def _wygladz(P, n=4):
    for _ in range(n):
        P = (np.roll(P, 1, 0) + 2 * P + np.roll(P, -1, 0)) / 4.0
    return P


def _krzywizna_v(G):
    """Limit prędkości z promienia łuku (3 punkty co ±4 j.)."""
    n = len(G); k = 8; v = np.full(n, VMAX)
    for i in range(n):
        a, b, c = G[(i - k) % n][[0, 2]], G[i][[0, 2]], G[(i + k) % n][[0, 2]]
        ab, bc, ca = np.linalg.norm(b - a), np.linalg.norm(c - b), np.linalg.norm(a - c)
        pole = abs((b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])) / 2
        if pole > 1e-6:
            R = ab * bc * ca / (4 * pole); v[i] = min(VMAX, math.sqrt(A_BOK * R))
    return v


def zapisz(P, przyst, HF, most, K, O, chod, bud, plik):
    """Trasa w jednostkach gry z wysokościami, limity prędkości, przystanki, słupy i wiaty → JSON dla edytora."""
    import most_bernardynski as MB
    # gęsto co 0,5 j. gry wzdłuż zamkniętej linii, wygładzone połączenia odcinków
    ring = LineString(np.vstack([P, P[:1]]))
    krok_m = KROK_GRY / K
    Q = np.array([ring.interpolate(t).coords[0] for t in np.arange(0, ring.length, krok_m)])
    Q = _wygladz(Q, 6)
    y = np.asarray(HF(Q[:, 0], Q[:, 1]), float)
    if most is not None:
        na = shapely.contains_xy(most["P"].buffer(.3), Q[:, 0], Q[:, 1]); y = np.where(na, MB.Y_MOST, y)
        # przyczółki: 1–2 m tuż za pomostem pole wysokości schodzi pod most (−1,6) — tor zostaje na poziomie pomostu
        brzeg = shapely.contains_xy(most["P"].buffer(3.0), Q[:, 0], Q[:, 1]) & (y < MB.Y_MOST - .5)
        y = np.where(brzeg, MB.Y_MOST, y)
    G = np.stack([O[0] + Q[:, 0] * K, y * K, O[1] + Q[:, 1] * K], 1)
    v = _krzywizna_v(G)
    ok = chod.difference(bud.buffer(.4))
    slupy, wiaty, czola = [], [], []
    for nazwa, q in przyst:
        i = int(np.argmin(np.linalg.norm(Q - q, axis=1))); czola += [float(G[i][0]), float(G[i][1]), float(G[i][2])]
        t = Q[(i + 4) % len(Q)] - Q[(i - 4) % len(Q)]; t /= (np.linalg.norm(t) or 1); pr = np.array([t[1], -t[0]])
        sl = None
        for dd in np.arange(2.6, 9.0, .3):                       # słup z tablicą: pierwszy punkt chodnika po prawej
            c = Q[i] + t * 2.0 + pr * dd
            if ok.contains(Point(*c)): sl = c; break
        if sl is None: sl = Q[i] + t * 2.0 + pr * 2.8
        hs = float(HF(np.array([sl[0]]), np.array([sl[1]]))[0])
        slupy += [float(O[0] + sl[0] * K), hs * K, float(O[1] + sl[1] * K), float(-pr[0]), float(-pr[1])]
        w = [0.0, 0.0, 0.0, 0.0, 0.0]
        for dd in np.arange(3.2, 10.0, .3):                       # wiata 3,4 × 1,6 m cała na chodniku, w połowie składu
            c = Q[i] - t * 13.0 + pr * dd
            ob = Polygon([tuple(c + t * 1.7 + pr * .8), tuple(c - t * 1.7 + pr * .8), tuple(c - t * 1.7 - pr * .8), tuple(c + t * 1.7 - pr * .8)])
            if ok.contains(ob):
                hw = float(HF(np.array([c[0]]), np.array([c[1]]))[0])
                w = [1.0, float(O[0] + c[0] * K), hw * K, float(O[1] + c[1] * K), float(math.degrees(math.atan2(-pr[0], -pr[1])))]
                break
        wiaty += w
    dane = {"zrodlo": "rynek_bdg/tramwaj_t2.py (OSM ODbL: tory Bernardyńska, Most Bernardyński, Rondo Jagiellonów)",
            "p": [round(float(c), 3) for c in G.reshape(-1)], "v": [round(float(c), 2) for c in v],
            "przystanki": czola, "nazwy": [n for n, _ in przyst], "slupy": slupy, "wiaty": wiaty}
    plik.write_text(json.dumps(dane, ensure_ascii=False), encoding="utf-8")
    dl = float(np.sum(np.linalg.norm(np.diff(np.vstack([G, G[:1]]), axis=0), axis=1)))
    return {"dlugosc_j": round(dl, 1), "punktow": len(G), "przystankow": len(przyst), "wiat": int(sum(wiaty[0::5])),
            "y_min": round(float(G[:, 1].min()), 2), "y_max": round(float(G[:, 1].max()), 2), "v_min": round(float(v.min()), 2)}
