"""MIASTO R1 — Most Bernardyński z przejściem pod mostem (zdjęcia właściciela IMG_2990–2999, 3003–3005; 2.12, 02:20:
„aż do drugiego mostu. I pod tym mostem była fajna miejscówka na ustawki”).

Wg zdjęć: pomost żelbetowy (szara belka, czoło ~1,2 m, płaski spód), na nim dwie jezdnie po dwa pasy, w środku
torowisko tramwajowe, po bokach chodniki z ciemnozieloną stalową balustradą z pionowych prętów (IMG_3004–3005). Pod
mostem od strony Starego Portu promenada nad wodą (Nabrzeże Urbanyiego): biała ściana przyczółka z graffiti (czerwone
„INDUS”, czarne „FH”, IMG_2992–2994), betonowy filar przy promenadzie, prześwit ok. 3 m; spiralne schody z chodnika
mostu na promenadę (OSM w165911489). Na lewym brzegu ścieżka w parku pod mostem (IMG_2990–2991).
Wysokość: wierzch jezdni Y_MOST nad bulwarem; dojazdy (Bernardyńska) rampą do poziomu ulic (teren_wys.Pole)."""

import math

import numpy as np
import shapely
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

from kit import UP, nrm

Y_MOST = 1.6                  # wierzch jezdni pomostu [m nad dawnym bulwarem]; spód 0,4 → 3 m nad promenadą (−2,6)
GR_POMOSTU = 1.2
RAMPA = 40.0                  # długość rampy dojazdu od końca pomostu do poziomu ulicy
POL_KORYTARZA = 13.0          # pół szerokości dojazdu (jezdnie, torowisko, chodniki)
D_PRZYCZOLKA = 9.0            # przyczółek od strony Starego Portu: biała ściana 9 m od wody (za promenadą pod mostem)
D_PRZYCZOLKA_PLD = 14.0       # 2.12 (IMG_2990–2991): lewy brzeg — ścieżka parku pod mostem, ściana przyczółka 14 m od wody
NAZWA = "Most Bernardyński"


def dane(d):
    """Pomost (obszar OSM man_made=bridge), oś (najdłuższa jezdnia), drogi i tory na moście."""
    pk = [t for t in d["tereny"] if t["rodzaj"] == "most" and (t.get("nazwa") or "") == NAZWA and len(t["linia"]) > 3]
    if not pk: return None
    P = Polygon(pk[0]["linia"]).buffer(0)
    drogi = [u for u in d["ulice"] if u.get("most") and LineString(u["linia"]).within(P.buffer(1.0))]
    jezd = [u for u in drogi if u["klasa"] in ("secondary", "primary", "tertiary", "residential")]
    if not jezd: return None
    os_ = max((LineString(u["linia"]) for u in jezd), key=lambda l: l.length)
    a, b = np.array(os_.coords[0]), np.array(os_.coords[-1])
    if b[1] < a[1]: a, b = b, a                                           # t na północ
    t = (b - a) / np.linalg.norm(b - a); n = np.array([t[1], -t[0]])
    proj = [float(np.dot(np.array(p) - a, t)) for p in P.exterior.coords]
    schody = [u["linia"] for u in drogi if u["klasa"] == "steps"]
    return {"P": P, "a": a, "t": t, "n": n, "s0": min(proj), "s1": max(proj), "drogi": [u for u in drogi if u["klasa"] != "steps"],
            "ids": {u["osm"] for u in drogi}, "schody": schody}


def rampa(M, x, z):
    """Wysokość dojazdu (rampa) w punktach (x, z) poza pomostem — NaN tam, gdzie rampy nie ma."""
    x = np.atleast_1d(np.asarray(x, float)); z = np.atleast_1d(np.asarray(z, float))
    dx = x - M["a"][0]; dz = z - M["a"][1]
    s = dx * M["t"][0] + dz * M["t"][1]; w = dx * M["n"][0] + dz * M["n"][1]
    poza = np.maximum(s - M["s1"], M["s0"] - s)                          # odległość za końcem pomostu (wzdłuż osi)
    h = Y_MOST * np.clip(1.0 - poza / RAMPA, 0.0, 1.0)
    lat = np.maximum(np.abs(w) - POL_KORYTARZA, 0.0)
    h = h - lat / 12.0
    ok = (poza > -1.0) & (poza < RAMPA) & (h > -5.0)                     # od 1 m pod końcem pomostu (ciągłość na krawędzi)
    return np.where(ok, h, np.nan)


def _plaski(S, g, mat, poly, y, gora=True):
    for part in getattr(poly, "geoms", [poly]):
        if part.is_empty or part.geom_type != "Polygon" or part.area < .02: continue
        for tri in shapely.constrained_delaunay_triangles(part).geoms:
            c = [np.array([x, y, z]) for x, z in list(tri.exterior.coords)[:3]]
            if (np.cross(c[1] - c[0], c[2] - c[0])[1] < 0) == gora: c[1], c[2] = c[2], c[1]
            S.tri_list(g, mat, c, (0., 1. if gora else -1., 0.), (1., 0., 0.), [(p[0], p[2]) for p in c], None, [0, 1, 2])


def _obrzeze(S, g, mat, poly, y0, y1):
    """Ściany boczne wielokąta od y0 do y1 (na zewnątrz)."""
    from shapely.geometry.polygon import orient
    for part in getattr(poly, "geoms", [poly]):
        if part.is_empty or part.geom_type != "Polygon": continue
        pts = list(orient(part, 1.0).exterior.coords)
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            a = np.array([x0, 0., z0]); b = np.array([x1, 0., z1]); L = float(np.linalg.norm(b - a))
            if L < .02: continue
            n = nrm(np.array([b[2] - a[2], 0., -(b[0] - a[0])]))
            S.quad(g, mat, a + UP * y0, b + UP * y0, b + UP * y1, a + UP * y1, kier=n)


def balustrada(S, g, a, b, y, h=1.1):
    """Ciemnozielona balustrada stalowa (IMG_3004–3005): słupki co 2 m, pochwyt, pręty pionowe co 0,13 m."""
    a = np.array([a[0], y, a[1]]); b = np.array([b[0], y, b[1]]); L = float(np.linalg.norm(b - a))
    if L < .3: return
    t = (b - a) / L; n = nrm(np.cross(UP, t))
    S.box(g, "mb_ziel", a + UP * (h - .06) - n * .04, t, UP, n, L, .06, .08)
    S.box(g, "mb_ziel", a + UP * .08 - n * .02, t, UP, n, L, .05, .04)
    for k in np.arange(0, L + .01, 2.0):
        S.box(g, "mb_ziel", a + t * min(k, L - .07) - n * .035, t, UP, n, .07, h, .07)
    for k in np.arange(.065, L, .13):
        S.box(g, "mb_ziel", a + t * k + UP * .13 - n * .01 - t * .01, t, UP, n, .02, h - .19, .02)


def graffiti(S, g, F, tekst, u0, u1, v0, v1, mat):
    """Malowane litery na ścianie (2 mm przed licem)."""
    import szyldy3d as SZ
    SZ.litery(F, tekst, u0, u1, v0, v1, mat, d=.004, w0=.002, font="sans")


def schody_kregowe(S, g, c, y0, y1, r=1.5, kat0=0.0):
    """Schody spiralne (OSM w165911489): rdzeń, stopnie klinowe co 0,18 m, balustrada po obwodzie."""
    n = max(4, int(round((y1 - y0) / .18))); dk = math.radians(24)
    c = np.array([c[0], 0., c[1]])
    S.rura(g, "beton_most", c + UP * (y0 - .1), c + UP * (y1 + 1.0), .18, seg=10)
    for k in range(n):
        a0 = kat0 + k * dk; a1 = a0 + dk * 1.08; y = y0 + (y1 - y0) * (k + 1) / n
        p = lambda ang, rr: c + np.array([math.cos(ang), 0, math.sin(ang)]) * rr
        pts = [p(a0, .18), p(a0, r), p(a1, r), p(a1, .18)]
        top = [q + UP * y for q in pts]; bot = [q + UP * (y - .12) for q in pts]
        S.quad(g, "mb_beton_jasny", *top, kier=UP); S.quad(g, "mb_beton_jasny", *bot[::-1], kier=-UP)
        S.quad(g, "mb_beton_jasny", bot[1], bot[2], top[2], top[1], kier=nrm(p((a0 + a1) / 2, 1) - c))
        S.quad(g, "mb_beton_jasny", bot[0], bot[1], top[1], top[0])
        q0 = p(a0, r - .05) + UP * y; q1 = p(a1, r - .05) + UP * (y + (y1 - y0) / n)
        S.rura(g, "mb_ziel", q0, q0 + UP * 1.0, .02, seg=4)
        S.rura(g, "mb_ziel", q0 + UP * 1.0, q1 + UP * 1.0, .025, seg=4)


def zbuduj(S, M, W, Hf=None):
    """Pomost, czoła, spód, filary, przyczółki z graffiti, balustrady, latarnie, schody spiralne. Zwraca liczbę filarów."""
    g = "most_b"; P = M["P"]; Y = Y_MOST; yb = Y - GR_POMOSTU
    a, t, n = M["a"], M["t"], M["n"]
    S3 = lambda s, w, y: np.array([a[0] + t[0] * s + n[0] * w, y, a[1] + t[1] * s + n[1] * w])
    # nawierzchnie: chodniki (pasy wzdłuż krawędzi pomostu nad liniami chodników OSM), torowisko, jezdnie z liniami
    chod = unary_union([LineString(u["linia"]).buffer(2.3, cap_style=2) for u in M["drogi"] if u["klasa"] in ("footway", "cycleway", "path")]).intersection(P)
    tory = unary_union([LineString(u["linia"]).buffer(1.25, cap_style=2) for u in M["drogi"] if u["klasa"] == "tory_tram"]).buffer(.4, join_style=2).intersection(P).difference(chod)
    jezd = P.difference(chod).difference(tory)
    _plaski(S, g, "asfalt", jezd, Y)
    _plaski(S, g, "mb_torowisko", tory, Y + .02)
    _plaski(S, g, "kostka", chod, Y + .15)
    _obrzeze(S, g, "krawoznik", chod, Y, Y + .15)
    # szyny: rynek.detale (grupa „tory”) — na pomoście podnoszone o Y_MOST w teren_wys.przesun
    for u in M["drogi"]:                                                  # linie pasów (przerywane) na jezdniach
        if u["klasa"] not in ("secondary", "primary", "tertiary"): continue
        ln = LineString(u["linia"]).intersection(P)
        for seg in getattr(ln, "geoms", [ln]):
            if seg.is_empty or seg.length < 2: continue
            for k in np.arange(0, seg.length - 3, 6.0):
                pp = LineString([seg.interpolate(k), seg.interpolate(k + 3.0)]).buffer(.07, cap_style=2)
                _plaski(S, g, "linia_biala", pp, Y + .01)
    # spód i czoła belki
    _plaski(S, g, "beton_most", P, yb, gora=False)
    _obrzeze(S, g, "beton_most", P, yb, Y + .15)
    # balustrady po bokach (krawędzie wzdłuż osi)
    from shapely.geometry.polygon import orient
    pts = list(orient(P, 1.0).exterior.coords)
    boki = []
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        e = np.array([x1 - x0, z1 - z0]); L = np.linalg.norm(e)
        if L < .5 or abs(np.dot(e / L, t)) < .7: continue
        nz = np.array([e[1], -e[0]]) / L                                  # na zewnątrz (CCW → prawa)
        balustrada(S, g, (x0 - nz[0] * .12, z0 - nz[1] * .12), (x1 - nz[0] * .12, z1 - nz[1] * .12), Y + .15)
        boki.append(((x0, z0), (x1, z1)))
    # filary w rzece: ściany z zaokrąglonymi końcami w poprzek osi (IMG_2993), w 1/3 i 2/3 przeprawy nad wodą
    os_ln = LineString([tuple(S3(M["s0"], 0, 0)[[0, 2]]), tuple(S3(M["s1"], 0, 0)[[0, 2]])])
    nad_woda = os_ln.intersection(W)
    nf = 0
    if not nad_woda.is_empty:
        segs = [q for q in getattr(nad_woda, "geoms", [nad_woda]) if q.length > 5]
        if segs:
            q = max(segs, key=lambda q: q.length)
            s_a = float(np.dot(np.array(q.coords[0]) - a, t)); s_b = float(np.dot(np.array(q.coords[-1]) - a, t))
            s_a, s_b = min(s_a, s_b), max(s_a, s_b)
            wmax = max(abs(float(np.dot(np.array(p) - a, n))) for p in P.exterior.coords)
            yw = -4.4 if Hf is None else -4.4
            for f in (1 / 3, 2 / 3):
                s = s_a + (s_b - s_a) * f
                pf = LineString([tuple(S3(s, -wmax + 2.0, 0)[[0, 2]]), tuple(S3(s, wmax - 2.0, 0)[[0, 2]])]).buffer(1.0, cap_style=1)
                _plaski(S, g, "mb_beton_jasny", pf, yb, gora=True)
                _obrzeze(S, g, "mb_beton_jasny", pf, yw - .8, yb)
                nf += 1
    # przyczółek od Starego Portu: biała ściana wzdłuż promenady pod mostem (D_PRZYCZOLKA od wody), graffiti (IMG_2992–2994)
    from pierzeja_wsch import Lico
    linia = P.intersection(W.buffer(D_PRZYCZOLKA, join_style=2).boundary)
    from shapely.ops import linemerge
    if linia.geom_type == "MultiLineString": linia = linemerge(linia)
    for seg in getattr(linia, "geoms", [linia]):
        if seg.is_empty or seg.geom_type != "LineString" or seg.length < 3: continue
        m_ = seg.interpolate(.5, normalized=True)
        if float(np.dot(np.array([m_.x, m_.y]) - a, t)) < (M["s0"] + M["s1"]) / 2: continue   # tylko północny brzeg
        p0, p1 = np.array(seg.coords[0]), np.array(seg.coords[-1])
        A = np.array([p0[0], 0., p0[1]]); B = np.array([p1[0], 0., p1[1]]); Lw = float(np.linalg.norm(B - A)); tt = (B - A) / Lw
        nn = nrm(np.cross(UP, tt))
        if W.distance(Point(*(((A + B) / 2 + nn * 1.0)[[0, 2]]))) > W.distance(Point(*(((A + B) / 2 - nn * 1.0)[[0, 2]]))): nn = -nn
        if np.dot(np.cross(nn, UP), tt) < 0: A, tt = B, -tt                  # u w prawo dla patrzącego od rzeki
        yg = -2.9
        F = Lico(S, g + "_przyczolek", A + UP * yg, tt, nn, Lw)
        F.sciana("mb_przyczolek", 0, yb - yg)
        F.relief("mb_beton_jasny", box(0, 0, Lw, .35), .06)
        graffiti(S, g, F, "INDUS", Lw * .1, Lw * .42, .6, 2.1, "mb_graffiti_czerw")
        graffiti(S, g, F, "FH", Lw * .46, Lw * .56, .55, 1.35, "mb_graffiti_czarne")
        graffiti(S, g, F, "INDUS", Lw * .62, Lw * .9, .7, 1.9, "mb_graffiti_czerw")
        graffiti(S, g, F, "FH", Lw * .92, Lw * .98, .5, 1.1, "mb_graffiti_czarne")
    # promenada pod mostem: pas z płyt od wody do ściany (IMG_2992–2993)
    pas = P.intersection(W.buffer(D_PRZYCZOLKA, join_style=2)).difference(W)
    for part in getattr(pas, "geoms", [pas]):
        if part.is_empty or part.geom_type != "Polygon": continue
        c_ = part.representative_point()
        if float(np.dot(np.array([c_.x, c_.y]) - a, t)) < (M["s0"] + M["s1"]) / 2: continue
        _plaski(S, g + "_przyczolek", "pz_plyty", part.buffer(-.05), -2.6 + .16)
    # przyczółek południowy (2.12, IMG_2990): biała ściana D_PRZYCZOLKA_PLD od wody za ścieżką parku pod mostem
    linia = P.intersection(W.buffer(D_PRZYCZOLKA_PLD, join_style=2).boundary)
    if linia.geom_type == "MultiLineString": linia = linemerge(linia)
    for seg in getattr(linia, "geoms", [linia]):
        if seg.is_empty or seg.geom_type != "LineString" or seg.length < 3: continue
        m_ = seg.interpolate(.5, normalized=True)
        if float(np.dot(np.array([m_.x, m_.y]) - a, t)) > (M["s0"] + M["s1"]) / 2: continue
        p0, p1 = np.array(seg.coords[0]), np.array(seg.coords[-1])
        A = np.array([p0[0], 0., p0[1]]); B = np.array([p1[0], 0., p1[1]]); Lw = float(np.linalg.norm(B - A)); tt = (B - A) / Lw
        nn = nrm(np.cross(UP, tt))
        if W.distance(Point(*(((A + B) / 2 + nn * 1.0)[[0, 2]]))) > W.distance(Point(*(((A + B) / 2 - nn * 1.0)[[0, 2]]))): nn = -nn
        if np.dot(np.cross(nn, UP), tt) < 0: A, tt = B, -tt
        yg = -3.6
        F = Lico(S, g + "_przyczolek", A + UP * yg, tt, nn, Lw)
        F.sciana("mb_przyczolek", 0, yb - yg)
        F.relief("mb_beton_jasny", box(0, 0, Lw, .45), .06)
    # filary przy wodzie od lustra do spodu pomostu (otwarte przejście ścieżki pod mostem)
    linia = P.intersection(W.buffer(.5, join_style=2).boundary)
    from shapely.ops import linemerge
    if linia.geom_type == "MultiLineString": linia = linemerge(linia)
    for seg in getattr(linia, "geoms", [linia]):
        if seg.is_empty or seg.geom_type != "LineString" or seg.length < 3: continue
        m_ = seg.interpolate(.5, normalized=True)
        if float(np.dot(np.array([m_.x, m_.y]) - a, t)) > (M["s0"] + M["s1"]) / 2: continue
        p0, p1 = np.array(seg.coords[0]), np.array(seg.coords[-1])
        A = np.array([p0[0], 0., p0[1]]); B = np.array([p1[0], 0., p1[1]]); Lw = float(np.linalg.norm(B - A)); tt = (B - A) / Lw
        nn = nrm(np.cross(UP, tt))
        if W.distance(Point(*(((A + B) / 2 + nn * 1.0)[[0, 2]]))) > W.distance(Point(*(((A + B) / 2 - nn * 1.0)[[0, 2]]))): nn = -nn
        if np.dot(np.cross(nn, UP), tt) < 0: A, tt = B, -tt
        for f_ in (.12, .5, .88):                                         # trzy filary zamiast pełnej ściany
            c_ = A + tt * (Lw * f_)
            pf = Point(c_[0], c_[2]).buffer(1.1, cap_style=3)
            pf = LineString([tuple((c_ - tt * 1.2)[[0, 2]]), tuple((c_ + tt * 1.2)[[0, 2]])]).buffer(.6, cap_style=1)
            _plaski(S, g + "_przyczolek", "mb_beton_jasny", pf, yb, gora=True)
            _obrzeze(S, g + "_przyczolek", "mb_beton_jasny", pf, -4.8, yb)
    # schody spiralne z chodnika mostu na promenadę
    st = [u for u in M.get("schody", [])]
    for ln in st:
        L_ = LineString(ln)
        c = L_.centroid
        yd = -2.6 if Hf is None else float(Hf(c.x, c.y)[0])
        schody_kregowe(S, g, (c.x, c.y), yd + .02, Y + .15, r=1.8)
    # latarnie na moście (co ~25 m po obu stronach, w linii balustrady)
    import rynek as R
    for (p0, p1) in boki:
        L_ = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
        for k in np.arange(8.0, L_ - 4, 25.0):
            f = k / L_; x = p0[0] + (p1[0] - p0[0]) * f; z = p0[1] + (p1[1] - p0[1]) * f
            c = Point(x, z); cc = P.centroid
            d_ = np.array([cc.x - x, cc.y - z]); d_ /= np.linalg.norm(d_)
            R.latarnia(S, x + d_[0] * .6, z + d_[1] * .6, Y + .15, math.atan2(p1[1] - p0[1], p1[0] - p0[0]))
    return nf
