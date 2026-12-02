"""MIASTO R1 — barka Lemara z napisem BYDGOSZCZ przy dolnym nabrzeżu Spichlernej (zdjęcia właściciela IMG_2949,
2953–2957 i IMG_3110–3117; 2.12, 03:46–03:49 właściciel: „ten budynek na wodzie… barki w kształcie domu nie ma szans”,
„tylko tą barkę zrób z napisem Bydgoszcz” — statków stojących dalej nie robimy).

Barka (obrys OSM w375204687, dziób na zachodzie przy schodach, ok. 42 × 5 m):
  • kadłub czarny do ~1,45 m nad wodą, przy wodzie cienki rdzawoczerwony pas, na burcie trzy podziałki zanurzenia
    (czerwone z białymi kreskami), opony-odbijacze na linach (IMG_3112–3114);
  • nad nim bordowo-brązowe nadburcie 0,6 m z bulajami i białymi numerami; dziób: białe nadburcie z bulajami i czarną
    nazwą LEMARA, na czarnej burcie dziobu dwa białe pasy (IMG_3116);
  • pokład: na dziobie dwa biało-czerwone kabestany i żurawik kotwicy, pokrywy ładowni z blachy falistej, czerwona
    i zielona skrzynia, niebieskie beczki, maszt z flagami (polska, UE), biały reling dookoła;
  • na pokładzie wielkie złote litery „BYDGOSZCZ” (~2,6 m) czytelne od strony rzeki (IMG_3113–3115)."""

import math

import numpy as np
from shapely.geometry import Point, Polygon, box
from shapely import affinity

from kit import UP, nrm


def _q(o, ax, bx):
    return lambda u, v, y: o + ax * u + bx * v + UP * y


def _kier(Q, du, dv):
    return nrm(Q(du, dv, 0) - Q(0, 0, 0))


def _plaski(S, g, Q, poly, y, mat, gora=True):
    import shapely
    for part in getattr(poly, "geoms", [poly]):
        for tri in shapely.constrained_delaunay_triangles(part).geoms:
            cc = list(tri.exterior.coords)[:3]
            c = [Q(u, v, y) for u, v in cc]; uv = [(u, v) for u, v in cc]
            if (np.cross(c[1] - c[0], c[2] - c[0])[1] < 0) == gora: c[1], c[2] = c[2], c[1]; uv[1], uv[2] = uv[2], uv[1]
            S.tri_list(g, mat, c, (0., 1. if gora else -1., 0.), (1., 0., 0.), uv, None, [0, 1, 2])


def _burty(S, g, Q, pts, pasy):
    """Burty z obrysu (u, v), pasy [(y0, y1, mat, warunek(u) | None)] — pionowe ściany na zewnątrz."""
    P = Polygon(pts)
    for (u0, v0), (u1, v1) in zip(pts, pts[1:] + pts[:1]):
        a, b = np.array([u0, v0]), np.array([u1, v1]); Ls = np.linalg.norm(b - a)
        if Ls < 1e-4: continue
        t = (b - a) / Ls; n2 = np.array([t[1], -t[0]])
        if P.contains(Point(*((a + b) / 2 + n2 * .03))): n2 = -n2
        kier = _kier(Q, n2[0], n2[1]); um = (u0 + u1) / 2
        for y0, y1, mat, war in pasy:
            if war is not None and not war(um): continue
            S.quad(g, mat, Q(u0, v0, y0), Q(u1, v1, y0), Q(u1, v1, y1), Q(u0, v0, y1), kier=kier)


def _glify(tekst, h):
    import szyldy3d as SZ
    G = SZ.glify(tekst, "sans")
    if G.is_empty: return G
    x0, y0, x1, y1 = G.bounds; s = h / (y1 - y0)
    return affinity.translate(affinity.scale(G, s, s, origin=(x0, y0)), -x0, -y0)


def _napis_plaski(S, g, Q, tekst, u0, kier_u, v, y0, h, n_out, mat):
    """Litery płaskie na burcie, 1,2 cm przed nią; kier_u = ±1 (kierunek pisma wzdłuż u)."""
    import shapely
    G = _glify(tekst, h)
    for part in getattr(G, "geoms", [G]):
        for tri in shapely.constrained_delaunay_triangles(part).geoms:
            c = [Q(u0 + kier_u * x, v, y0 + yy) + n_out * .012 for x, yy in list(tri.exterior.coords)[:3]]
            if np.dot(np.cross(c[1] - c[0], c[2] - c[0]), n_out) < 0: c[1], c[2] = c[2], c[1]
            S.tri_list(g, mat, c, tuple(n_out), (1., 0., 0.), [(0, 0)] * 3, None, [0, 1, 2])


def _litery_przestrzenne(S, g, Q, tekst, u0, u1, v, y0, h, d, mat):
    """Wielkie litery stojące na pokładzie: pismo od u1 w stronę u0 (czytelne od rzeki, +v), grubość d."""
    import shapely
    G = _glify(tekst, h)
    if G.is_empty: return
    W = G.bounds[2]; s = min(1.0, (u1 - u0) / W)
    G = affinity.scale(G, s, 1.0, origin=(0, 0))
    U = lambda x: u1 - x
    for part in getattr(G, "geoms", [G]):
        for w, kk in ((d, 1.0), (0.0, -1.0)):
            n_ = _kier(Q, 0, kk)
            for tri in shapely.constrained_delaunay_triangles(part).geoms:
                cc = list(tri.exterior.coords)[:3]
                c = [Q(U(x), v + w, y0 + yy) for x, yy in cc]
                if np.dot(np.cross(c[1] - c[0], c[2] - c[0]), n_) < 0: c[1], c[2] = c[2], c[1]; cc[1], cc[2] = cc[2], cc[1]
                S.tri_list(g, mat, c, tuple(n_), tuple(_kier(Q, -1, 0)), [(x, yy) for x, yy in cc], None, [0, 1, 2])
        for ring in [part.exterior] + list(part.interiors):
            pts = list(ring.coords)
            for (xa, ya), (xb, yb) in zip(pts, pts[1:]):
                a0, b0 = Q(U(xa), v, y0 + ya), Q(U(xb), v, y0 + yb)
                if np.linalg.norm(b0 - a0) < 1e-3: continue
                e = Q(0, d, 0) - Q(0, 0, 0)
                cen = Q(U(part.centroid.x), v, y0 + part.centroid.y)
                n = nrm(np.cross(b0 - a0, e))
                S.quad(g, mat, a0, b0, b0 + e, a0 + e, kier=n)


def _reling(S, g, Q, pkty, y, h=1.0, krok=1.5, mat="kabina_biala"):
    for a, b in zip(pkty, pkty[1:]):
        a3, b3 = Q(a[0], a[1], y), Q(b[0], b[1], y); L = float(np.linalg.norm(b3 - a3))
        if L < .2: continue
        t = (b3 - a3) / L; n = nrm(np.cross(UP, t))
        for hh in (h, h * .5):
            S.box(g, mat, a3 + UP * hh - n * .025, t, UP, n, L, .045, .05)
        for k in np.arange(0, L + .01, krok):
            S.box(g, mat, a3 + t * k - t * .025 - n * .025, t, UP, n, .05, h, .05)


def _bryla(S, g, Q, u0, u1, v0, v1, y0, y1, mat):
    S.box(g, mat, Q(u0, v0, y0), _kier(Q, 1, 0), UP, _kier(Q, 0, 1), u1 - u0, y1 - y0, v1 - v0)


def _bulaj(S, g, Q, u, v, y, n_out, r=.13, mat="kadlub"):
    c = Q(u, v, y)
    S.rura(g, mat, c - n_out * .005, c + n_out * .02, r, seg=10, kapsle=True)


def lemara(S, g, Q, L, Wd, yw):
    """Barka od u = 0 (dziób) do L, v = 0 od nabrzeża do Wd (rzeka)."""
    yb, yd, yn = yw + 1.45, yw + 1.55, yw + 2.05                      # góra czarnej burty, pokład, góra nadburcia
    yk = yw - .7
    rd = Wd / 2
    pts = [(L - .35, 0.0), (L, .35), (L, Wd - .35), (L - .35, Wd)] + [(2.6 - 2.6 * math.cos(a), rd + rd * math.sin(a)) for a in np.linspace(math.pi / 2, -math.pi / 2, 13)]
    dziob = lambda u: u < 6.5
    burta = lambda u: u >= 6.5
    _burty(S, g, Q, pts, [(yk, yw + .04, "kadlub", None), (yw + .04, yw + .17, "kadlub_pas", None), (yw + .17, yb, "kadlub", None),
                          (yb, yn, "barka_braz", burta), (yb - .25, yn, "kabina_biala", dziob)])
    P = Polygon(pts)
    _plaski(S, g, Q, P, yn, "barka_braz")                               # wierzch nadburcia (pod pokładem niżej — prosto)
    _plaski(S, g, Q, P.buffer(-.18), yn + .005, "barka_ziel")
    _plaski(S, g, Q, P, yk, "kadlub", gora=False)
    # dziób: dwa białe pasy na czarnej burcie (IMG_3116), bulaje i nazwa LEMARA
    for v_, s_ in ((0.0, -1.0), (Wd, 1.0)):
        n_out = _kier(Q, 0, s_)
        for yy in (yw + .55, yw + .95):
            S.quad(g, "kabina_biala", Q(1.2, v_, yy), Q(6.5, v_, yy), Q(6.5, v_, yy + .12), Q(1.2, v_, yy + .12), kier=n_out)
        for u_ in (2.2, 3.4, 4.6):
            _bulaj(S, g, Q, u_, v_, yb + .25, n_out)
        if s_ > 0: _napis_plaski(S, g, Q, "LEMARA", 6.2, -1, v_, yb + .08, .3, n_out, "kadlub")
        else: _napis_plaski(S, g, Q, "LEMARA", 1.6, 1, v_, yb + .08, .3, n_out, "kadlub")
        for u_ in np.arange(8.0, L - 1.0, 3.1):                          # bulaje w nadburciu
            _bulaj(S, g, Q, u_, v_, yb + .3, n_out, r=.11, mat="witraz")
        for f in (.2, .55, .85):                                         # podziałki zanurzenia
            u_ = L * f
            S.quad(g, "kadlub_pas", Q(u_, v_, yw - .05) + n_out * .01, Q(u_ + .16, v_, yw - .05) + n_out * .01,
                   Q(u_ + .16, v_, yw + 1.25) + n_out * .01, Q(u_, v_, yw + 1.25) + n_out * .01, kier=n_out)
            for yy in np.arange(yw + .05, yw + 1.2, .2):
                S.quad(g, "kabina_biala", Q(u_, v_, yy) + n_out * .015, Q(u_ + .09, v_, yy) + n_out * .015,
                       Q(u_ + .09, v_, yy + .05) + n_out * .015, Q(u_, v_, yy + .05) + n_out * .015, kier=n_out)
        for u_ in (L * .3, L * .62, L * .93):                            # opony-odbijacze
            c_ = Q(u_, v_, yw + .55) + n_out * .2
            for k in range(8):
                a0, a1 = 2 * math.pi * k / 8, 2 * math.pi * (k + 1) / 8
                tt = _kier(Q, 1, 0)
                S.rura(g, "kadlub", c_ + (tt * math.cos(a0) + UP * math.sin(a0)) * .3, c_ + (tt * math.cos(a1) + UP * math.sin(a1)) * .3, .1, seg=6)
        _napis_plaski(S, g, Q, "2400056", 9.0 if s_ < 0 else 13.5, 1 if s_ < 0 else -1, v_, yb + .14, .22, n_out, "kabina_biala")
    # dziób na pokładzie: kabestany biało-czerwone, żurawik kotwicy, pachołki
    for v_ in (Wd * .32, Wd * .68):
        S.rura(g, "kabina_biala", Q(3.0, v_, yn), Q(3.0, v_, yn + .55), .26, seg=12, kapsle=True)
        S.rura(g, "kadlub_pas", Q(3.0, v_, yn + .55), Q(3.0, v_, yn + .68), .2, seg=12, kapsle=True)
    S.rura(g, "kadlub", Q(1.0, Wd / 2, yn), Q(1.0, Wd / 2, yn + 1.1), .07, seg=8)
    S.rura(g, "kadlub", Q(1.0, Wd / 2, yn + 1.1), Q(-.4, Wd / 2, yn + .8), .06, seg=8)
    for u_, v_ in ((4.6, .5), (4.6, Wd - .5), (L - 1.2, .5), (L - 1.2, Wd - .5)):
        S.rura(g, "kadlub", Q(u_, v_, yn), Q(u_, v_, yn + .3), .12, seg=8, kapsle=True)
    # pokrywy ładowni z blachy falistej, skrzynie, beczki
    for k in np.arange(6.0, 13.5, .9):
        _bryla(S, g, Q, k, k + .86, .55, Wd - .55, yn, yn + .42, "barka_luk")
    _bryla(S, g, Q, 13.9, 15.6, Wd * .25, Wd * .75, yn, yn + 1.15, "kadlub_pas")
    _bryla(S, g, Q, 15.8, 16.6, Wd * .3, Wd * .6, yn, yn + .9, "barka_ziel")
    for u_, v_ in ((17.2, .9), (17.9, .9), (18.6, .9), (17.2, Wd - .9), (17.9, Wd - .9), (18.6, Wd - .9), (L * .88, .9), (L * .88, Wd - .9)):
        S.rura(g, "barka_beczka", Q(u_, v_, yn), Q(u_, v_, yn + .88), .29, seg=10, kapsle=True)
    # maszt z flagami (IMG_3112)
    m_ = Q(L * .45, Wd * .5, yn); tv = _kier(Q, 0, 1); tu = _kier(Q, -1, 0)
    S.rura(g, "kadlub", m_, m_ + UP * 7.2, .07, seg=8)
    S.box(g, "kadlub", m_ + UP * 6.4 - tv * 1.2, tv, UP, tu, 2.4, .05, .05)
    for mat, p_ in (("barka_flaga_b", m_ + UP * 7.1), ("barka_flaga_ue", m_ + UP * 6.35 - tv * 1.1)):
        for kk in (1, -1):
            S.quad(g, mat, p_, p_ + tu * 1.3, p_ + tu * 1.3 - UP * .8, p_ - UP * .8, kier=tv * kk)
    p_ = m_ + UP * 6.7
    for kk in (1, -1):
        S.quad(g, "barka_flaga_c", p_, p_ + tu * 1.3, p_ + tu * 1.3 - UP * .4, p_ - UP * .4, kier=tv * kk)
    # biały reling dookoła pokładu
    Pr = P.buffer(-.12)
    _reling(S, g, Q, list(Pr.exterior.coords), yn)
    # złote litery BYDGOSZCZ (od strony rzeki czytelne), od 0,37 do 0,86 długości od dziobu
    _litery_przestrzenne(S, g, Q, "BYDGOSZCZ", L * .37, L * .86, Wd * .45, yn, 2.6, .35, "barka_litery")


def zbuduj(S, g, P, y_w):
    """P — obrys OSM barki, y_w — lustro wody. Zwraca długość barki."""
    r = list(P.minimum_rotated_rectangle.exterior.coords)[:4]
    e1 = np.subtract(r[1], r[0]); e2 = np.subtract(r[2], r[1])
    if np.linalg.norm(e1) < np.linalg.norm(e2): r = r[1:] + r[:1]; e1, e2 = e2, e1
    L, Wd = float(np.linalg.norm(e1)), float(np.linalg.norm(e2))
    o = np.array([r[0][0], 0., r[0][1]]); ax = np.array([e1[0], 0., e1[1]]) / L; bx = np.array([e2[0], 0., e2[1]]) / Wd
    if ax[0] < 0: o = o + ax * L; ax = -ax                               # u na wschód: dziób przy schodach (zachód)
    if bx[2] < 0: o = o + bx * Wd; bx = -bx                              # v od nabrzeża (południe) ku rzece
    Lb, Wb = min(42.0, L), 5.0
    Q = _q(o + ax * .4 + bx * ((Wd - Wb) / 2), ax, bx)
    lemara(S, g, Q, Lb, Wb, y_w)
    return Lb


def trap(S, g, linia, Hf, y_w):
    """Trap z nabrzeża na pokład barki (OSM: krótka kładka w375204688; IMG_2953–2955): pomost z desek 1,2 m na stalowej
    ramie, białe poręcze po obu stronach, od nabrzeża dolnego do pokładu (y_w + 2,05)."""
    a = np.array(linia[0], float); b = np.array(linia[-1], float)
    ha = float(Hf(a[0], a[1])[0]) + .12; hb = float(Hf(b[0], b[1])[0]) + .12
    if hb > ha: a, b, ha, hb = b, a, hb, ha                              # a — na barce (niżej), b — na nabrzeżu
    ya, yb = y_w + 2.05, hb
    A = np.array([a[0], ya, a[1]]); B = np.array([b[0], yb, b[1]]); L = float(np.linalg.norm(B - A))
    if L < .3: return
    t = (B - A) / L; n = nrm(np.cross(UP, t)); w = .6
    S.quad(g, "deska", A - n * w, B - n * w, B + n * w, A + n * w, kier=UP)
    S.quad(g, "kadlub", A - n * w - UP * .12, A + n * w - UP * .12, B + n * w - UP * .12, B - n * w - UP * .12, kier=-UP)
    for s_ in (-1, 1):
        e = n * s_ * w
        S.quad(g, "kadlub", A + e - UP * .12, B + e - UP * .12, B + e, A + e, kier=n * s_)
        S.rura(g, "kabina_biala", A + e + UP * 1.0, B + e + UP * 1.0, .03, seg=6)
        S.rura(g, "kabina_biala", A + e + UP * .5, B + e + UP * .5, .02, seg=6)
        for k in np.linspace(0, L, max(2, int(L // 1.2) + 1)):
            p = A + t * k + e
            S.rura(g, "kabina_biala", p, p + UP * 1.0, .025, seg=6)
