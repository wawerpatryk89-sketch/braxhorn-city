"""Lorry wheels as distance fields: real tread, sidewall, polished ten-hole rim. Axle = y, outer face +y, centre at origin."""
import numpy as np, math
from sdf import *
from cab import cached as _c, box2
import cab
def _pol(p): return np.sqrt(p[:, 0] ** 2 + p[:, 2] ** 2), np.arctan2(p[:, 2], p[:, 0])
def tyre(w, zig=True):
    h = w / 2
    def f(p):
        r, a = _pol(p); y = p[:, 1]; bulge = .010 * np.cos(np.clip((r - .395) / .11, -1, 1) * math.pi / 2); ay = np.abs(y) - bulge; d = smax(smax(r - .505 - .004 * (1 - (y / h) ** 2), ay - h + .010 + .10 * np.maximum(r - .455, 0) ** 1.3, .05), .290 - r, .012)
        n = 46; t = a / (2 * math.pi) * n; tri = np.abs((t % 1) - .5) * 4 - 1; deep = .4905 - r
        for c in (-.55, -.18, .18, .55): d = smax(d, -np.maximum(np.abs(y - c * h * 1.02 - .0045 * tri) - .0048, deep), .003)      # circumferential zig-zag grooves
        arc = lambda ph: (np.abs(((t + ph) % 1) - .5) / n * 2 * math.pi * r)
        d = smax(d, -np.maximum(np.maximum(arc(.5) - .0042, deep - .004), .56 * h - np.abs(y)), .003)       # shoulder slots
        d = smax(d, -np.maximum(np.maximum(arc(0.) - .0022, deep + .004), np.abs(y) - .56 * h), .002)       # block sipes
        for q, e in ((.335, .0022), (.452, .0030)): d = smin(d, np.maximum(np.abs(r - q) - .004, ay - h + .010 - e), .006)
        return d
    return f
LIP = [(.2990, .1330), (.2990, .1440), (.2965, .1490), (.2915, .1515), (.2860, .1515), (.2800, .1495), (.2755, .1450), (.2735, .1380), (.2725, .1200)]
def rim(m, c, dish, q):
    """polished disc with ten hand holes, barrel and rolled lip - exact geometry, exact normals"""
    R, Y = np.array(dish, float).T; P = cab.PchipInterpolator(R, Y); ns, nr = (8, 4) if q else (4, 2); dy = lambda r: (float(P(min(r + 5e-4, R[-1]))) - float(P(max(r - 5e-4, 0)))) / 1e-3; r0, r1 = .187, .2565; rc, rh, e = .2215, .0262, .0045; H = math.pi / 10
    # rings of revolution (rim lip -> barrel -> disc edge, then disc centre)
    yb = float(P(.2695)); bar = LIP[:-1] if q else LIP[::2]; bar = bar + [(.2722, y) for y in np.linspace(.118, yb + .016, 4 if q else 2)] + [(.2710, yb + .008), (.2675, yb + .0035), (.2625, float(P(.2625)) + .0004)]
    def rev(pr):
        pr = np.array(pr, float); d = np.gradient(pr, axis=0); nn = np.stack([d[:, 1], -d[:, 0]], -1); nn /= np.linalg.norm(nn, axis=1)[:, None]; n = 20 * ns // 2; A = np.linspace(0, 2 * math.pi, n + 1) - H; b = m.n; V = []; N = []; U = []
        for (r, y), (a1, a2) in zip(pr, nn):
            for a in A: V.append((r * math.cos(a), c + y, r * math.sin(a))); N.append((a1 * math.cos(a), a2, a1 * math.sin(a))); U.append((r * math.cos(a), r * math.sin(a)))
        m.add(V, [(j * (n + 1) + i, (j + 1) * (n + 1) + i, (j + 1) * (n + 1) + i + 1, j * (n + 1) + i + 1)[::SGN] for j in range(len(pr) - 1) for i in range(n)], U, 'AluPolished'); m.normals(b, N)
    rev(bar + [(r1, float(P(r1)))]); rev([(r, float(P(r))) for r in (np.linspace(r0, .095, 7) if q else (r0, .15, .095))])
    # ten sectors with a rolled hole
    B = [(r1, t) for t in np.linspace(0, H, ns // 2 + 1)[:-1]] + [(r, H) for r in np.linspace(r1, r0, nr + 1)[:-1]] + [(r0, t) for t in np.linspace(H, -H, ns + 1)[:-1]] + [(r, -H) for r in np.linspace(r0, r1, nr + 1)[:-1]] + [(r1, t) for t in np.linspace(-H, 0, ns // 2 + 1)[:-1]]
    K = len(B); BX = np.array([(r * math.cos(t), r * math.sin(t)) for r, t in B]); an = np.arctan2(BX[:, 1], BX[:, 0] - rc); un = np.where(np.arange(K) * 2 > K, np.arange(K) - K, np.arange(K)) * 2 * math.pi / K; an = .5 * an + .5 * un; D = np.stack([np.cos(an), np.sin(an)], -1)
    for s in range(10):
        ca, sa = math.cos(s * 2 * H), math.sin(s * 2 * H); V = []; N = []; U = []; L = 0
        def ring(X, drop=0., w=0.):
            nonlocal L; L += 1
            for (x, z), d in zip(X, D):
                r = math.hypot(x, z); g = dy(r); n0 = np.array((-g * x / r, 1., -g * z / r)); n0 /= np.linalg.norm(n0); n = n0 * math.cos(w) + np.array((-d[0], 0, -d[1])) * math.sin(w); V.append((x * ca - z * sa, c + float(P(min(r, R[-1]))) - drop, x * sa + z * ca)); N.append((n[0] * ca - n[2] * sa, n[1], n[0] * sa + n[2] * ca)); U.append((x, z))
        HC = np.array((rc, 0)); edge = HC + D * (rh + e)
        for t in ((1, .55, .2, 0) if q else (1, 0)): ring(edge + (BX - edge) * t)
        for w_ in ((30, 60, 90) if q else (90,)): w_ = math.radians(w_); ring(HC + D * (rh + e - e * math.sin(w_)), e * (1 - math.cos(w_)), w_)
        ring(HC + D * rh, .016, math.pi / 2); b = m.n
        m.add(V, [(j * K + i, (j + 1) * K + i, (j + 1) * K + (i + 1) % K, j * K + (i + 1) % K)[::SGN] for j in range(L - 1) for i in range(K)], U, 'AluPolished'); m.normals(b, N)
SGN = 1
def nut(m, p, r, h, n=6):
    """hexagon nut with a flange and a domed cap"""
    x, y, z = p; cab.rev(m, p, (0, 1, 0), [(r * 1.34, -.002), (r * 1.34, .004), (r * 1.18, .0062), (r * .9, .0064)], 'Chrome', 16)
    for k in range(6):
        a, b = (math.radians(60 * k + 15), math.radians(60 * k + 75)); A = [(x + math.cos(t) * r, z + math.sin(t) * r) for t in (a, b)]; B_ = [(x + math.cos(t) * r * .84, z + math.sin(t) * r * .84) for t in (a, b)]; t0, t1 = y + h * .80, y + h
        m.add([(A[0][0], y, A[0][1]), (A[1][0], y, A[1][1]), (A[1][0], t0, A[1][1]), (A[0][0], t0, A[0][1])], [(3, 2, 1, 0)], [(0, 0), (.02, 0), (.02, .02), (0, .02)], 'Chrome'); m.add([(A[0][0], t0, A[0][1]), (A[1][0], t0, A[1][1]), (B_[1][0], t1, B_[1][1]), (B_[0][0], t1, B_[0][1])], [(3, 2, 1, 0)], [(0, 0), (.02, 0), (.02, .02), (0, .02)], 'Chrome')
    cab.rev(m, p, (0, 1, 0), [(r * .85, h), (r * .62, h), (r * .56, h + .005), (r * .32, h + .008), (.0008, h + .009)], 'Chrome', 16)
CONVEX = [(.0, .128), (.105, .128), (.150, .128), (.190, .121), (.225, .100), (.255, .066), (.276, .046)]
DEEP = [(.0, .004), (.105, .004), (.150, .004), (.190, .010), (.225, .026), (.255, .050), (.276, .066)]
def build(m, dual=False):
    lo = m.lod; T = lambda a, b: a if lo == 0 else b; w = .300 if dual else .318
    V, t, N = _c(f'tyre{int(dual)}_{lo}', lambda: extract(tyre(w), (-.53, -.18, -.53), (.53, .18, .53), T(.0042, .012), T(11000, 1100), False))
    for c in ((-.172, .172) if dual else (0.,)):
        o = np.array((0, c, 0), F); put(m, V + o, t, N, 'Rubber', 1.)
        if c >= 0: rim(m, c, DEEP if dual else CONVEX, lo == 0)
    c = .172 if dual else 0.; y0 = c + (.004 if dual else .128); q = lo == 0
    if q:       # bead and wear ribs on the sidewall
        for cc in ((-.172, .172) if dual else (0.,)):
            for s in (-1, 1):
                for r, yy, h in ((.322, w / 2 - .0065, .0042), (.346, w / 2 - .0030, .0036), (.452, w / 2 - .0035, .0040)): cab.rev(m, (0, cc, 0), (0, s, 0), [(r + .0050, yy - .004), (r + .0025, yy + h), (r - .0025, yy + h), (r - .0050, yy - .004)], 'Rubber', 40)
    hub = [(.118, y0 - .03), (.118, y0 + .020), (.112, y0 + .028), (.100, y0 + .030), (.096, y0 + .070), (.088, y0 + .084), (.060, y0 + .092), (.001, y0 + .094)] if not dual else [(.130, y0 - .03), (.130, y0 + .03), (.118, y0 + .045), (.112, y0 + .110), (.100, y0 + .124), (.040, y0 + .128), (.001, y0 + .128)]
    cab.rev(m, (0, 0, 0), (0, 1, 0), hub, 'AluPolished', 36 if q else 14)
    if q:
        for k in range(10):
            a = 2 * math.pi * (k + .5) / 10; x, z = math.cos(a) * .1675, math.sin(a) * .1675; nut(m, (x, c + float(cab.PchipInterpolator(*np.array(DEEP if dual else CONVEX, float).T)(.1675)) + .001, z), .0165, .021)
            a = 2 * math.pi * k / 10; x, z = math.cos(a) * .078, math.sin(a) * .078; cab.rev(m, (x, y0 + (.086 if not dual else .125), z), (0, 1, 0), [(.0075, 0), (.0075, .006), (.001, .007)], 'Chrome', 8)
    cab.rev(m, (0, 0, 0), (0, 1, 0), [(.285, c + .02), (.285, c - .145)] if not dual else [(.285, .05), (.285, -.32)], 'PlasticBlack', 36 if q else 14); cab.rev(m, (0, 0, 0), (0, -1, 0), [(.285, .10 - c), (.12, .10 - c), (.12, .02 - c)], 'PlasticBlack', 30 if q else 12)
