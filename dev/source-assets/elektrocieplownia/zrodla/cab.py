"""Cab of the BRAXHORN tractor as distance fields. Own design. Frame: x forward, y left, z up; drive axle at x=0, front axle x=3.75."""
import numpy as np, math, os, pickle, hashlib
from sdf import *
from scipy.interpolate import PchipInterpolator
WX, WZ = 3.75, .505
_xf = PchipInterpolator([.5, .95, 1.2, 1.6, 2.0, 2.5, 2.95, 3.15, 3.40, 3.62, 3.9], [5.03, 5.045, 5.065, 5.062, 5.022, 4.925, 4.805, 4.735, 4.60, 4.38, 3.9])
_zz = np.linspace(.3, 4.2, 800); _xt = _xf(_zz).astype(F)
XF = lambda z: np.interp(z, _zz, _xt).astype(F)
def split(p): return p[:, 0], np.abs(p[:, 1]), p[:, 2]
def box2(u, v, a, b, c, d, r=0.): q = np.maximum(np.stack([np.abs(u - (a + b) / 2) - (b - a) / 2 + r, np.abs(v - (c + d) / 2) - (d - c) / 2 + r], -1), -9); return length(*np.maximum(q, 0).T) + np.minimum(q.max(1), 0) - r

# ---- outlines (front: y,z   side: x,z)
WSH = [(-1.07, 2.06), (1.07, 2.06), (.985, 2.985), (-.985, 2.985)]
SIDE = [(3.36, 2.14), (4.00, 2.14), (4.27, 2.01), (4.575, 2.01), (4.415, 2.865), (3.36, 2.885)]
DOOR = [(3.20, 1.19), (4.66, 1.19), (4.675, 1.93), (4.495, 2.945), (3.20, 2.965)]
MASK = [(-.735, 1.085), (.735, 1.085), (.925, 1.63), (.80, 1.955), (-.80, 1.955), (-.925, 1.63)]      # gloss black hexagon
GRILL = [(-.675, 1.125), (.675, 1.125), (.845, 1.615), (-.845, 1.615)]
HATCH = [(2.80, 1.155), (3.11, 1.155), (3.11, 1.475), (2.80, 1.475)]
HEAD = [(.735, .655), (.69, .845), (1.00, .955), (1.30, .975), (1.30, .775), (1.06, .655)]
INTK = [(-.56, .575), (.56, .575), (.61, .885), (-.61, .885)]
FOG = (.935, .495, .078)
ST = [[(4.42, .455), (4.86, .455), (4.86, .655), (4.42, .655)], [(4.42, .735), (4.74, .735), (4.74, .945), (4.42, .945)]]

def cab_clean(p, noback=False):
    x, y, z = split(p); yy = y / 1.2
    g1 = (x - XF(z) + .085 * yy * yy) / 1.04
    w = 1.243 + .007 * (1 - ss(1.88, 2.03, z)) - .088 * (np.maximum(z - 2.02, 0) / 1.5) ** 1.3 - .022 * ss(4.1, 5.0, x); g2 = y - w
    zr = 3.575 - .050 * yy * yy - .17 * ss(3.5, 4.9, x); g3 = (z - zr) / 1.03
    d = smax(smax(g1, g2, .46), g3, .34); d = d if noback else smax(d, 2.72 - x, .10)
    top = 3.43 + .54 * ss(4.14, 2.98, x) - .07 * yy * yy; fair = smax(smax((z - top) / 1.12, y - (1.10 + .02 * ss(4, 3, x)) + .03 * np.maximum(z - 3.5, 0), .26), (2.75 - x) if not noback else (2.0 - x), .05); fair = np.maximum(fair, np.maximum(x - 4.16, 3.25 - z))
    d = smin(d, fair, .05); return smax(d, 1.045 - z, .04)
def wings(p):
    """side and roof extenders closing the gap to the trailer"""
    x, y, z = split(p); c = cab_clean(p, True) + .012; d = np.abs(c + .012) - .012; lowz = 1.16 + .10 * ss(2.62, 2.30, x); return smax(smax(smax(d, x - 2.700, .006), 2.31 + .10 * ss(2.6, 3.7, z) - x, .02), smax(lowz - z, (.93 - y) * np.where(z > 3.3, 0, 1) - np.where(z > 3.3, 1, 0), .02), .01)
def recess(d, body, region, depth, k=.010): return smax(d, -smax(region, -(body + depth), .012), k)
def groove(d, body, line, w=.0045, depth=.013): return smax(d, -np.maximum(np.abs(line) - w, -(body + depth)), .005)
def arch(x, y, z, r, y0=.0): return np.maximum(length(x - WX, z - WZ) - r, y0 - y)
def cab_body(p):
    x, y, z = split(p); c = cab_clean(p); d = np.maximum(c, -(c + .045)); side = y - .9; front = x - 4.55
    ws = poly(y, z, WSH, .075); sw = poly(x, z, SIDE, .055); cut = np.minimum(np.maximum(ws, -front), np.maximum(sw, -side)); d = smax(d, -cut, .012)
    d = np.where(c > -.046, d, np.maximum(d, -cut)); D = poly(x, z, DOOR, .06); d = groove(d, c, np.maximum(D, -(side + .001)))
    d = groove(d, c, np.where(front > 0, poly(y, z, MASK, .05), 1.), .004); d = groove(d, c, np.maximum(poly(x, z, HATCH, .035), -side), .0035, .010)
    d = recess(d, c, np.maximum(poly(y, z, GRILL, .04), -front), .075, .012)
    d = recess(d, c, np.maximum(box2(x, z, 3.30, 3.52, 1.765, 1.855, .035), -side), .038, .012)
    return smax(d, -arch(x, y, z, .635), .012)
def bump_clean(p):
    x, y, z = split(p); yy = y / 1.2; g = x - (5.155 - .030 * ((z - .70) / .33) ** 2) + .105 * yy * yy
    d = smax(g, y - 1.25, .46); return smax(smax(smax(d, z - 1.028, .045), .30 - z + .05 * ss(.9, 1.25, y), .07), 4.37 - x, .03)
def lamp(p): x, y, z = split(p); return np.maximum(poly(y, z, HEAD, .035), 4.79 + .22 * (z - .80) - x)
def bumper(p):
    x, y, z = split(p); c = bump_clean(p); front = 4.75 - x; d = recess(c, c, lamp(p), .135, .008); d = recess(d, c, np.maximum(poly(y, z, INTK, .035), front), .10, .012)
    d = recess(d, c, np.maximum(length(y - FOG[0], z - FOG[1]) - FOG[2] - .012, front), .085, .012); d = groove(d, c, np.maximum(z - .415, -5 - z), .005, .014)
    for s in ST: d = recess(d, c, np.maximum(poly(x, z, s, .03), 1.0 - y), .165, .012)
    d = groove(d, c, np.where(front < 0, np.abs(y - .655) - .0005, 1.), .0035, .010); return smax(d, -arch(x, y, z, .635), .012)
def bump_mat(c):
    z = c[:, 2]; L = lamp(c) < .004; d = bump_clean(c); x, y = c[:, 0], np.abs(c[:, 1]); o = np.where(z < .415, 'PlasticBlack', 'TruckPaint').astype(object); deep = d < -.016; o[deep] = 'PlasticBlack'; o[deep & L] = 'LampBlack'; return o
def cab_mat(c):
    x, y, z = c[:, 0], np.abs(c[:, 1]), c[:, 2]; d = cab_clean(c); o = np.full(len(c), 'TruckPaint', object); ins = d < -.030; o[ins] = np.where(z[ins] > 2.0, 'CabTrim', 'CabDark')
    fr = x > 4.5; o[fr & ~ins & (poly(y, z, PANEL, .03) < .002) & (d < -.004)] = 'GlossBlack'; o[fr & (poly(y, z, GRILL, .03) < .002) & (d < -.012)] = 'PlasticBlack'; o[(y > .9) & (box2(x, z, 3.30, 3.52, 1.765, 1.855, .035) < .001) & (d < -.010) & ~ins] = 'PlasticBlack'
    o[(d < -.006) & (d > -.016) & (o == 'TruckPaint') & (z < 3)] = 'PlasticBlack'; return o

# ---- plastic trims, interior, lamps
def trims(p):
    x, y, z = split(p); r = length(x - WX, z - WZ); flare = smax(smax(np.abs(r - .640) - .024, np.abs(y - 1.225) - .050, .03), .36 - z, .02); liner = np.maximum(np.maximum(np.abs(r - .612) - .008, np.abs(y - 1.02) - .23), .50 - z)
    rear = smax(rbox(p_(x, y, z), (2.94, 1.13, .80), (.215, .115, .27), .05), -(r - .655), .02); d = np.minimum(np.minimum(flare, liner), rear)
    cowl = np.maximum(np.abs(cab_clean(p) + .012) - .006, np.maximum(box2(y, z, -1.03, 1.03, 1.985, 2.050, .01), 4.6 - x)); return np.minimum(d, cowl)
def p_(x, y, z): return np.stack([x, y, z], -1)
def capsule(p, a, b, r): a, b = np.array(a, F), np.array(b, F); q = p - a; e = b - a; t = np.clip(q @ e / (e @ e), 0, 1); return np.linalg.norm(q - t[:, None] * e, axis=1) - r
def mirror(p):
    x, y, z = split(p); q = p_(x, y, z); tilt = x + .10 * (y - 1.5) ** 2 * 4 - .03 * (z - 2.42); h = rbox(p_(tilt, y, z), (4.80, 1.505, 2.42), (.080, .135, .285), .062)
    a = np.minimum(capsule(q, (4.60, 1.155, 2.86), (4.78, 1.46, 2.66), .019), capsule(q, (4.70, 1.215, 2.10), (4.78, 1.46, 2.21), .019)); feet = np.minimum(rbox(q, (4.60, 1.165, 2.85), (.06, .03, .035), .015), rbox(q, (4.70, 1.225, 2.10), (.06, .03, .035), .015))
    h2 = rbox(p_(tilt, y, z), (4.800, 1.500, 2.845), (.072, .130, .088), .050); neck = rbox(q, (4.79, 1.49, 2.72), (.028, .05, .07), .02)
    d = np.minimum(smin(smin(h, a, .05), feet, .02), smin(h2, neck, .02)); cut = np.minimum(np.minimum(box2(y, z, 1.395, 1.615, 2.315, 2.655, .03), box2(y, z, 1.395, 1.615, 2.160, 2.290, .03)), box2(y, z, 1.395, 1.605, 2.780, 2.910, .03)); return smax(d, -np.maximum(cut, x - 4.738), .006)
VP = [(4.715, 3.215), (4.945, 3.150), (5.000, 3.105), (5.020, 2.975)]      # light bar section
def visor(p):
    x, y, z = split(p); xx = x + .090 * (y / 1.2) ** 2; d = np.full(len(p), 9., F)
    for a, b in zip(VP[:-1], VP[1:]):
        a, b = np.array(a, F), np.array(b, F); q = np.stack([xx, z], -1) - a; e = b - a; t = np.clip(q @ e / (e @ e), 0, 1); d = np.minimum(d, np.linalg.norm(q - t[:, None] * e, axis=1))
    lip = np.sqrt((xx - 5.020) ** 2 + (z - 2.975) ** 2) - .010; d = smin(d - .0055, lip, .01); win = np.maximum(box2(y, z, .395, .615, 3.005, 3.110, .018), 4.9 - x); return smax(smax(d, -win, .006), y - (1.085 - .25 * np.maximum(3.0 - z, 0)), .02)
def dash(p):
    x, y, z = split(p); c = cab_clean(p); top = 1.985 + .05 * np.exp(-((p[:, 1] - .62) / .26) ** 2) * ss(4.75, 4.45, x) - .10 * ss(4.55, 4.30, x) - .02 * yy2(y); d = smax(smax(z - top, (4.30 + .07 * np.cos(p[:, 1] * 2.2)) - x + .25 * np.maximum(1.75 - z, 0), .10), c + .05, .02); return smax(d, 1.10 - z, .05)
def yy2(y): return (y / 1.1) ** 2
def seats(p):
    x, y, z = split(p); q = p_(x, y - .62, z); a = .20; c, s = math.cos(a), math.sin(a); xr, zr = (x - 3.36) * c + (z - 1.60) * s, -(x - 3.36) * s + (z - 1.60) * c; b = p_(xr, y - .62, zr)
    base = smax(rbox(q, (3.60, 0, 1.575), (.265, .255, .085), .06), -(np.abs(np.abs(q[:, 1]) - .15) - .004), .02); back = smax(rbox(b, (0, 0, .36), (.065, .245, .37), .055), -(np.abs(np.abs(b[:, 1]) - .14) - .004), .02); wing = rbox(p_(xr - .05, np.abs(y - .62) - .215, zr), (0, 0, .33), (.055, .045, .28), .04); headr = rbox(b, (.01, 0, .84), (.05, .14, .10), .045); foot = rbox(q, (3.56, 0, 1.28), (.17, .17, .24), .03)
    return np.minimum(smin(smin(smin(base, back, .03), wing, .04), headr, .02), foot)
CARD = [(3.25, 1.235), (4.25, 1.235), (4.25, 1.955), (3.25, 1.955)]
def doorcard(p):
    """inner door panel: armrest, map pocket, speaker"""
    x, y, z = split(p); c = cab_clean(p); d = smax(np.abs(c + .058) - .014, poly(x, z, CARD, .05), .02); q = p_(x, c, z)
    arm = smin(rbox(q, (3.76, -.098, 1.775), (.27, .040, .026), .020), rbox(q, (4.02, -.090, 1.80), (.06, .030, .045), .02), .03); pk = smax(rbox(q, (3.72, -.092, 1.360), (.40, .034, .092), .020), -rbox(q, (3.72, -.096, 1.420), (.375, .020, .115), .012), .006)
    sp = np.abs(length(x - 4.10, z - 1.43) - .078) - .006; d = smax(d, -np.maximum(np.maximum(np.abs(length(x - 4.10, z - 1.60) - .065) - .003, -(c + .077)), -9), .003); return smin(smin(d, arm, .02), pk, .012)
def door(p): x, y, z = split(p); return np.maximum(poly(x, z, DOOR, .06), 1.0 - y)      # <0 inside the door
def lampfins(p):
    x, y, z = split(p); c = bump_clean(p); per = .021; zz = (z + .22 * (y - .9) * .35) % per - per / 2; return np.maximum(np.maximum(np.abs(zz) - .0022, lamp(p) + .004), np.abs(c + .095) - .032)
def grill(p):
    x, y, z = split(p); c = cab_clean(p); i = np.clip(np.round((z - 1.165) / .0835), 0, 5); zc = 1.165 + i * .0835; u = (x - XF(z) + .085 * (y / 1.2) ** 2); d = np.sqrt((np.maximum(np.abs(u + .024) - .020, 0)) ** 2 + np.maximum(np.abs(z - zc + (u + .024) * .55) - .0105, 0) ** 2) - .006; d = np.maximum(d, poly(y, z, GRILL, .04) - .002)
    b = bump_clean(p); j = np.clip(np.round((z - .645) / .075), 0, 2); zj = .645 + j * .075; e = np.sqrt(np.maximum(np.abs(b + .036) - .022, 0) ** 2 + np.maximum(np.abs(z - zj) - .010, 0) ** 2) - .007; e = np.maximum(np.maximum(e, poly(y, z, INTK, .035) - .002), 4.8 - x); return np.minimum(d, e)

_cdir = '/home/claude/work/sdfcache'; os.makedirs(_cdir, exist_ok=True); _src = open(__file__).read()
def cached(name, fn):
    """re-mesh only when this file's geometry code changes"""
    import re; k = hashlib.md5((name + re.sub(r'# nokey.*?# endkey', '', _src, flags=re.S)).encode()).hexdigest()[:12]; f = f'{_cdir}/{name}_{k}.pkl'
    if os.path.exists(f): return pickle.load(open(f, 'rb'))
    print(name, flush=True); r = fn(); pickle.dump(r, open(f, 'wb')); return r
# nokey
def flip(g, d=.005):
    """the same strip seen from inside the cab"""
    v, t, n = g; return v - n * d, t[:, ::-1], -n
def rev(m, c, axis, prof, mat, n=32, a0=0):
    """surface of revolution about an arbitrary axis; prof = (radius, along axis)"""
    from geo import M as MM
    ax = np.array(axis, float); ax /= np.linalg.norm(ax); up = np.array((0, 0, 1.)) if abs(ax[2]) < .9 else np.array((1., 0, 0)); u = np.cross(up, ax); u /= np.linalg.norm(u); v = np.cross(ax, u); o = MM(0); o.revolve((0, 0, 0), prof, mat, n); c = np.array(c, float); m.merge(o, lambda p: c + u * p[0] + v * p[1] + ax * p[2])
def surf(f, y, z, x0=5.6, off=0.):
    p = np.array([[x0, y, z]], F)
    for _ in range(80): p[0, 0] -= (f(p)[0] - off) * .85
    return p[0].astype(float), grad(f, p)[0].astype(float)

BL = lambda s: 'TruckBlinkL' if s > 0 else 'TruckBlinkR'
def front_lamps(m):
    """two projector modules, light guide, indicator chambers, clear cover, fog lamp - on both sides"""
    q0 = m.lod == 0; G = lambda n: n if q0 else max(10, n // 3)
    for s in (-1, 1):
        for y, z, r, glass in ((.855, .775, .064, 'LampHigh'), (1.015, .815, .056, 'LampLens')):
            c, _ = surf(bump_clean, y, z); c = np.array((c[0] - .052, s * y, z)); ax = (1, s * .03, -.01)
            rev(m, c, ax, [(r * 1.06, -.045), (r * 1.10, .006), (r * 1.02, .014), (r * .93, .006), (r * .74, -.022)], 'Chrome', G(40))
            if q0: rev(m, c, ax, [(r * .74, -.022), (r * .76, -.050), (.001, -.050)], 'LampBlack', 32)
            rev(m, c, ax, [(r * .74 * math.cos(q), -.024 + r * .46 * math.sin(q)) for q in np.linspace(0, math.pi / 2 - .01, 9 if q0 else 4)], glass, G(40))
        L = []
        for y, z in ((.725, .845), (.752, .690), (.80, .672), (.95, .672), (1.055, .675), (1.13, .712), (1.20, .755)):
            c, n = surf(bump_clean, y, z, off=-.022) if y < 1.19 else (np.array((4.955, y, z)), None); L.append((c[0], s * c[1], c[2]))
        P = [np.array(q) for q in L]; fine = [P[0]]
        for i in range(len(P) - 1):
            a, b, c, d = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
            for t in np.linspace(0, 1, 7 if q0 else 2)[1:]: fine.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
        m.pipe(fine, .0085 if q0 else .010, 'TruckHead', 10)
        for k in range(8 if q0 else 0):
            y = .86 + k * .047; z = .895 + .0035 * k + (.018 if k < 2 else .022); c, _ = surf(bump_clean, y, z, off=-.030); m.rbox((c[0], s * y, z - .011), (.022, .038, .022), .006, BL(s), n=2)
        y, z, r = FOG; c, n = surf(bump_clean, y, z); ax = (1, s * .12, 0); c = (c[0] - .020, s * y, z)
        rev(m, c, ax, [(r * 1.08, -.03), (r * 1.10, .008), (r * 1.0, .016), (r * .93, .008)], 'PlasticBlack', G(36)); rev(m, c, ax, [(r * .93, .008), (r * .80, -.022), (r * .5, -.048), (.012, -.056)], 'Chrome', G(36))
        if not q0:
            A, _ = surf(bump_clean, .90, .905, off=-.020); B, _ = surf(bump_clean, 1.16, .92, off=-.020); m.quad(*[(p[0], s * p[1], p[2] + h) for p, h in (((A, -.010), (B, -.010), (B, .010), (A, .010)) if s > 0 else ((B, -.010), (A, -.010), (A, .010), (B, .010)))], BL(s)); rev(m, c, ax, [(r * .80, -.020), (.001, -.012)], 'LampFog', 10); continue
        rev(m, c, ax, [(.020, -.050), (.020, -.022), (.012, -.012), (.001, -.010)], 'LampFog', 14)
        rev(m, c, ax, [(r * .93 * math.cos(q), .006 + .014 * math.sin(q)) for q in np.linspace(0, math.pi / 2 - .01, 6)], 'LampCover', 36)

def bar_lamps(m):
    for s in (-1, 1):
        if m.lod: y = .505; x = 5.006 - .090 * (y / 1.2) ** 2; m.box((x + .012, s * y, 3.013), (.02, .200, .089), 'LampWork'); yy = .869; m.box((5.0135 - .090 * (yy / 1.2) ** 2 - .004, s * yy, 3.035), (.014, .22, .030), 'TruckAmber'); continue
        y = .505; x = 5.006 - .090 * (y / 1.2) ** 2; c = (x + .006, s * y, 3.0575); m.rbox((c[0] - .03, c[1], 3.008), (.06, .208, .098), .016, 'PlasticBlack'); m.rbox((c[0] + .006, c[1], 3.013), (.016, .200, .089), .014, 'Chrome'); m.rbox((c[0] + .013, c[1], 3.021), (.012, .182, .073), .010, 'LampWork')
        for k in range(9): m.rbox((c[0] + .0195, c[1] - .078 + k * .0195, 3.023), (.006, .011, .069), .0028, 'LampWork', n=1)
        for k in range(5): yy = .775 + .047 * k; m.rbox((5.0135 - .090 * (yy / 1.2) ** 2, s * yy, 3.035), (.012, .036, .030), .006, 'TruckAmber', n=2)

MARK = (.01, .52, .24, .73); WHEEL = (4.13, .62, 2.005); WAX = np.array((-.50, 0, .866))
def _on_column(m, o): u = np.cross((0, 1, 0), WAX); u /= np.linalg.norm(u); v = np.cross(WAX, u); c = np.array(WHEEL); m.merge(o, lambda p: c + u * p[0] + v * p[1] + WAX * p[2])
def steering(m):
    """the wheel that turns"""
    if m.lod: return
    from geo import M as MM
    R = .225; o = MM(0); t = [(math.cos(a) * R, math.sin(a) * R, 0) for a in np.linspace(0, 2 * math.pi, 49)]; o.pipe(t, .0155, 'CabDark', 12)
    for a in (0, math.pi * 2 / 3, math.pi * 4 / 3): o.beam((math.cos(a) * .05, math.sin(a) * .05, -.02), (math.cos(a) * R * .97, math.sin(a) * R * .97, 0), .045, .012, 'Alu')
    o.revolve((0, 0, 0), [(.085, -.045), (.082, -.012), (.055, .002), (.001, .004)], 'CabDark', 28); h = .036; o.quad((-h, h, .0055), (-h, -h, .0055), (h, -h, .0055), (h, h, .0055), 'TruckMark', uv=[(MARK[0], MARK[1]), (MARK[2], MARK[1]), (MARK[2], MARK[3]), (MARK[0], MARK[3])]); _on_column(m, o)
def column(m):
    from geo import M as MM
    o = MM(0); o.cyl((0, 0, -.40), (0, 0, -.035), .042, .036, 'CabDark', 16); [o.beam((0, s * .03, -.07), (-.02, s * .17, -.055), .014, .012, 'PlasticBlack') for s in (-1, 1)]; _on_column(m, o)
    for y, x in ((.50, 4.36), (.62, 4.38), (.76, 4.40)): m.beam((x + .10, y, 1.36), (x, y, 1.20), .016, .016, 'Alu'); m.rbox((x - .012, y, 1.155), (.026, .070, .10), .010, 'PlasticBlack', n=1)      # pedals
# ---- wipers: two arms that lie on the curved glass at every angle
WIPER = ((-.52, 2.040), (.08, 2.040)); SWEEP = (5., 88.); WR = .50
def wiper_frame(k, deg):
    yp, zp = WIPER[k]; f = math.radians(deg); g = lambda y, z: surf(cab_clean, abs(y), z)[0] * np.array((1, 1 if y >= 0 else -1, 1)); P0 = g(yp, zp); rho = WR
    for _ in range(12): C = g(yp + rho * math.cos(f), zp + rho * math.sin(f)); rho *= WR / np.linalg.norm(C - P0)
    n = grad(cab_clean, np.array([[C[0], abs(C[1]), C[2]]], F), .004)[0].astype(float) * (1, 1 if C[1] >= 0 else -1, 1); e1 = (C - P0) / np.linalg.norm(C - P0); e3 = n - e1 * (n @ e1); e3 /= np.linalg.norm(e3); return P0, np.stack([e3, e1, np.cross(e3, e1)], -1)
def wiper(k):
    def f(m):
        if m.lod: return
        from geo import M as MM
        P0, Q = wiper_frame(k, SWEEP[0]); o = MM(0); o.cyl((-.02, 0, 0), (.030, 0, 0), .022, .016, 'PlasticBlack', 16); o.pipe([(.026, 0, 0), (.032, .10, .001), (.030, .34, .004), (.020, .50, .006)], .0085, 'PlasticBlack', 8)
        a = math.radians(-5); d = np.array((0, math.cos(a), math.sin(a))); c = np.array((-.002, WR, .006)); on = lambda t, h=0.: c + d * t + (h - .032 * t - .055 * t * t, 0, 0)      # the blade follows the curve of the glass
        o.pipe([on(t, .014 + .006 * (1 - (t / .36) ** 2)) for t in np.linspace(-.36, .36, 9)], .0062, 'PlasticBlack', 6); [o.beam(on(p, .006), on(q, .006), .004, .012, 'Rubber', up=(1, 0, 0), caps=False) for p, q in zip(np.linspace(-.36, .36, 7)[:-1], np.linspace(-.36, .36, 7)[1:])]; o.rbox((.018, WR, -.004), (.020, .060, .022), .005, 'PlasticBlack', n=1)
        m.merge(o, lambda p: P0 + Q @ np.array(p, float))
    return f
def half(r, s):
    """one side of a mirrored mesh"""
    V, T, N = r; T = T[V[T].mean(1)[:, 1] * s > 0]; u, i = np.unique(T, return_inverse=True); return V[u], i.reshape(T.shape), N[u]
def jamb(m, s, mat, out):
    """edge of the door (out=1) or of the opening (out=-1) between the outer and the inner skin"""
    O = outline(DOOR, .06, 5); Q = []
    for i in range(len(O)): a, b = O[i], O[(i + 1) % len(O)]; k = max(1, int(np.linalg.norm(b - a) / .08)); Q += [a + (b - a) * t / k for t in range(k)]
    Q = np.array(Q); d = 'y+' if s > 0 else 'y-'; A, B = cast(cab_clean, d, Q, -.009), cast(cab_clean, d, Q, -.046); t = np.roll(Q, -1, 0) - np.roll(Q, 1, 0); t /= np.linalg.norm(t, axis=1)[:, None]; n = np.stack([t[:, 1], -t[:, 0]], -1); n *= np.sign(((Q - Q.mean(0)) * n).sum(1).mean()) * out; k = len(Q); N = np.stack([n[:, 0], 0 * n[:, 0], n[:, 1]], -1)
    V = np.concatenate([A, B]); F_ = [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)]; e = F_[0]; flip = np.cross(V[e[1]] - V[e[0]], V[e[3]] - V[e[0]]) @ N[0] < 0; b = m.n; m.add(V, [f[::-1] for f in F_] if flip else F_, [(i * .08, j * .04) for j in (0, 1) for i in range(k)], mat); m.normals(b, np.concatenate([N, N]))
HINGE = lambda s: (4.668, s * 1.204, 2.0)
def CABCUT(body=False):
    """material borders; the inner skin of the cab is cut along the straight edges of the door opening so that simplifying never bridges it"""
    dk = lambda p: np.maximum(cab_clean(p) + .030, p[:, 2] - 2.0); tr = lambda p: cab_clean(p) + .030; fr = lambda p: np.interp(p[:, 2], [1.19, 1.93, 2.945, 3.2], [4.66, 4.675, 4.495, 4.45]) - p[:, 0]; Z = [lambda p: p[:, 0] - 3.20, fr, lambda p: p[:, 2] - 1.19, lambda p: 2.955 - p[:, 2]] if body else []
    L = [('CabDark', lambda p, z=z: np.maximum(dk(p), z(p))) for z in Z] + [('CabDark', dk)] + [('CabTrim', lambda p, z=z: np.maximum(tr(p), z(p))) for z in Z] + [('CabTrim', tr)]
    return L + [('PlasticBlack', lambda p: cab_clean(p) + .0055), ('GlossBlack', lambda p: np.maximum(poly(p[:, 1], p[:, 2], MASK, .05), 4.55 - p[:, 0])), ('TruckPaint', None)]
sw = lambda g: (lambda p: np.maximum(poly(p[:, 0], p[:, 2], SIDE, .055) - g, .9 - p[:, 1]))
STRIPE = lambda p: np.maximum(np.minimum(np.abs(p[:, 2] - 1.600) - .022, np.abs(p[:, 2] - 1.556) - .006), np.maximum(2.76 - p[:, 0], .945 - p[:, 1] - np.maximum(4.5 - p[:, 0], 0) * 9))
def build_door(s, D):
    """door on its own hinge: skin, glass, seals, inner panel, handles"""
    def f(m):
        lo = m.lod; q = lo == 0; T = lambda a, b: a if q else b; d = 'y+' if s > 0 else 'y-'
        if lo > 1: return
        for nm, v, t, n in cached(f'cabdq_{lo}', lambda: parts(cab_body, (3.10, .96, 1.10), (4.76, 1.30, 3.06), T(.0062, .016), CABCUT(), T(22000, 2600), True, door, 1.)): put(m, *half((v, t, n), s), nm, 3., cab_clean if nm == 'TruckPaint' else None)
        K = lambda name, reg, a, b, r0, r1, off, t0, t1, mat: put(m, *half(cached(f'{name}_{lo}', lambda: skin(cab_clean, reg, a, b, T(r0, r1), off, T(t0, t1))), s), mat, 3.)
        K('sidew', sw(.012), (3.30, .9, 1.94), (4.66, 1.30, 2.95), .018, .03, -.014, 1600, 300, 'TruckGlass' if q else 'TruckGlassFar'); K('sidefrit', lambda p: np.maximum(sw(0.)(p), -(sw(0.)(p) + .020)), (3.30, .9, 1.94), (4.66, 1.30, 2.95), .010, .02, -.0105, 2600, 400, 'PlasticBlack'); put(m, *flip(half(cached(f'sidefrit_{lo}', None), s)), 'PlasticBlack', 3.)
        K('striped', lambda p: np.maximum(STRIPE(p), door(p)), (3.10, 1.0, 1.52), (4.76, 1.30, 1.66), .008, .02, .0012, 1400, 200, 'TruckGreen'); jamb(m, s, 'TruckPaint', 1)
        O = outline([(3.34, 1.285), (4.30, 1.285), (4.30, 1.515), (3.34, 1.515)], .012, 2); patch(m, cab_clean, d, O, 'TruckDecals', .0014, 3, uvrect=D['text']); m.rbox((3.41, s * 1.238, 1.809), (.19, .020, .026), .009, 'PlasticBlack', n=2)
        put(m, *half(cached(f'card_{lo}', lambda: extract(doorcard, (3.20, .96, 1.20), (4.30, 1.27, 2.00), T(.0055, .016), T(5200, 700))), s), 'CabDark', 3., None, 40.)
        if q:
            seam(m, cab_clean, cast(cab_clean, d, outline(SIDE, .055, 6)), .0095, 'PlasticBlack', -.0015); w = 1.103
            m.rbox((3.60, s * w, 1.852), (.085, .014, .022), .006, 'Chrome', n=2)
            for k in range(3): m.rbox((3.98 + .035 * k, s * (w + .020), 1.846), (.022, .026, .006), .002, 'PlasticBlack', n=1)
    return f

def panel(m, c, n, w, h, screen, t=.022, rim=.012):
    """flat display facing n: housing, bezel and the lit picture (uv 0..1, upright for the driver)"""
    c, n = np.array(c, float), np.array(n, float); n /= np.linalg.norm(n); u = np.cross((0, 0, 1.), n); u /= np.linalg.norm(u); v = np.cross(n, u); P = lambda a, b, d: tuple(c + u * a + v * b + n * d); W, H = w / 2 + rim, h / 2 + rim      # u = to the right as the driver sees it
    f = [P(-W, -H, 0), P(W, -H, 0), P(W, H, 0), P(-W, H, 0)]; b = [P(-W, -H, -t), P(W, -H, -t), P(W, H, -t), P(-W, H, -t)]; m.quad(*f, 'PlasticBlack'); m.quad(b[1], b[0], b[3], b[2], 'PlasticBlack')
    for k in range(4): q = (k + 1) % 4; m.quad(b[k], b[q], f[q], f[k], 'PlasticBlack')
    m.quad(P(-w / 2, -h / 2, .0015), P(w / 2, -h / 2, .0015), P(w / 2, h / 2, .0015), P(-w / 2, h / 2, .0015), screen, uv=[(0, 0), (1, 0), (1, 1), (0, 1)])
def cockpit(m, D):
    """what the driver looks at: instrument pod above the wheel rim, centre display, vents, switches, trim"""
    panel(m, (4.455, .62, 2.138), (-.927, 0, .375), .34, .125, 'ScreenDash'); m.rbox((4.565, .62, 1.99), (.17, .41, .225), .022, 'CabDark', n=2); m.rbox((4.545, .62, 2.210), (.21, .42, .016), .007, 'CabDark', n=2)
    for s in (-1, 1): m.rbox((4.475, .62 + s * .197, 2.03), (.085, .014, .185), .006, 'CabDark', n=1)
    panel(m, (4.40, .08, 2.085), (-.768, .540, .343), .235, .147, 'ScreenMid'); m.cyl((4.43, .06, 1.90), (4.425, .065, 2.05), .016, .014, 'PlasticBlack', 10)
    front = lambda y: 4.30 + .07 * math.cos(y * 2.2)
    m.pipe([(front(y) - .004, y, 1.800) for y in np.linspace(-1.12, 1.12, 25)], .0045, 'TruckGreen', 6)
    for y in (-.92, -.42, .30, 1.00):        # vents
        x = front(y); m.rbox((x + .004, y, 1.826), (.030, .165, .066), .010, 'PlasticBlack', n=2)
        for k in range(4): m.rbox((x - .013, y, 1.835 + .0135 * k), (.010, .140, .0045), .002, 'LampTrim', n=1)
        m.rbox((x - .020, y, 1.850), (.008, .010, .020), .003, 'Chrome', n=1)
    x = front(.05)
    for k in range(6): m.rbox((x - .004, .17 - .048 * k, 1.735), (.016, .038, .026), .005, 'PlasticBlack', n=1); m.box((x - .0135, .17 - .048 * k, 1.752), (.002, .018, .003), 'ScreenGlow' if k in (1, 4) else 'LampTrim', bottom=True)
    m.rbox((x - .002, .05, 1.625), (.016, .215, .070), .006, 'GlossBlack', n=1); [cab_knob(m, (x - .010, y, 1.660)) for y in (-.04, .14)]
    m.rbox((front(-.62) - .002, -.62, 1.50), (.012, .46, .20), .010, 'CabDark', n=1); m.rbox((front(-.62) - .012, -.62, 1.665), (.012, .10, .014), .004, 'Chrome', n=1)      # glovebox
def cab_knob(m, c): rev(m, c, (-1, 0, 0), [(.017, 0), (.0165, .014), (.014, .017), (.001, .018)], 'Chrome', 18)
def build_cab(m, D):
    """LOD0/LOD1 cab into M; D = decal atlas rectangles"""
    lo = m.lod; q = lo == 0; T = lambda a, b: a if q else b
    S = lambda name, f, a, b, r0, r1, t0, t1, mat, mir=True, lim=14.: put(m, *(lambda V, T_, N: (V, T_, N, mat(V[T_].mean(1)) if callable(mat) else mat))(*cached(f'{name}_{lo}', lambda: extract(f, a, b, T(r0, r1), T(t0, t1), mir))), 3., None, lim)
    dc = lambda k: (lambda p: cab_clean(p) + k); db = lambda k: (lambda p: bump_clean(p) + k)
    for nm, v, t, n in cached(f'cabb_{lo}', lambda: parts(cab_body, (2.66, 0, 1.0), (5.14, 1.30, 4.06), T(.0062, .016), CABCUT(True), T(50000, 6400), True, lambda p: -door(p))): put(m, v, t, n, nm, 3., cab_clean if nm in ('TruckPaint', 'GlossBlack') else None)
    for nm, v, t, n in cached(f'bumpp_{lo}', lambda: parts(bumper, (4.33, 0, .26), (5.20, 1.30, 1.07), T(.0050, .013), [('LampBlack', lambda p: np.maximum(bump_clean(p) + .010, lamp(p) - .006)), ('PlasticBlack', db(.0055)), ('PlasticBlack', lambda p: p[:, 2] - .415), ('TruckPaint', None)], T(44000, 4200))): put(m, v, t, n, nm, 3., bump_clean if nm == 'TruckPaint' else None)
    S('wings', wings, (2.26, 0, 1.10), (2.72, 1.30, 4.06), .0060, .014, 6000, 900, 'TruckPaint', True, 30.)
    S('trims', trims, (2.68, 0, .30), (5.10, 1.32, 2.10), .0058, .014, 12000, 1600, 'PlasticBlack'); S('mirror', mirror, (4.48, 1.08, 2.00), (4.94, 1.70, 2.95), .0045, .012, 9000, 1100, 'GlossBlack', True, 45.)
    blade_rows(m); light_bar(m); seams(m)
    # skins lying on the body: glass, black frit border, green stripes, lamp covers
    ws = lambda g: (lambda p: np.maximum(poly(p[:, 1], p[:, 2], WSH, .075) - g, 4.5 - p[:, 0])); sw = lambda g: (lambda p: np.maximum(poly(p[:, 0], p[:, 2], SIDE, .055) - g, .9 - p[:, 1])); ring = lambda f, w: (lambda p: np.maximum(f(0.)(p) + .0, -(f(0.)(p) + w)))
    K = lambda name, f, reg, a, b, r0, r1, off, t0, t1, mat, tile=3.: put(m, *cached(f'{name}_{lo}', lambda: skin(f, reg, a, b, T(r0, r1), off, T(t0, t1))), mat, tile)
    gl = 'TruckGlass' if q else 'TruckGlassFar'
    K('wsh', cab_clean, ws(.012), (4.48, 0, 1.98), (5.10, 1.20, 3.06), .018, .03, -.014, 2600, 500, gl); K('wshfrit', cab_clean, ring(ws, .038), (4.48, 0, 1.98), (5.10, 1.20, 3.06), .010, .02, -.0115, 3000, 500, 'GlossBlack'); put(m, *flip(cached(f'wshfrit_{lo}', None)), 'GlossBlack', 3.)
    jamb(m, 1, 'PlasticBlack', -1); jamb(m, -1, 'PlasticBlack', -1)
    K('stripeb', cab_clean, lambda p: np.maximum(STRIPE(p), -door(p)), (2.70, 0, 1.52), (5.14, 1.30, 1.66), .008, .02, .0012, 2400, 400, 'TruckGreen')
    K('mesh1', cab_clean, lambda p: np.maximum(poly(p[:, 1], p[:, 2], GRILL, .04) - .004, 4.6 - p[:, 0]), (4.80, 0, 1.08), (5.08, .95, 1.68), .020, .04, -.062, 500, 120, 'GrilleMesh', .10)
    K('mesh2', bump_clean, lambda p: np.maximum(poly(p[:, 1], p[:, 2], INTK, .035) - .004, 4.8 - p[:, 0]), (4.90, 0, .54), (5.16, .70, .93), .020, .04, -.085, 300, 80, 'GrilleMesh', .10)
    front_lamps(m); bar_lamps(m)
    if q:
        K('cover', bump_clean, lambda p: lamp(p) + .002, (4.70, .60, .62), (5.18, 1.30, 1.01), .008, .02, -.003, 2400, 0, 'LampCover'); lamp_ribs(m)
        S('dash', dash, (4.15, 0, 1.06), (5.02, 1.24, 2.10), .011, 0, 5000, 0, 'CabDark', False) if False else put(m, *cached('dash_0', lambda: extract(dash, (4.15, -1.24, 1.06), (5.02, 1.24, 2.12), .012, 6000, False)), 'CabDark'); S('seats', seats, (3.05, .30, 1.0), (3.98, .95, 2.62), .010, 0, 9000, 0, 'CabSeat'); column(m)
        m.box((3.9, 0, 1.06), (2.2, 2.3, .03), 'CabDark'); m.rbox((3.70, 0, 1.08), (1.1, .48, .40), .06, 'CabDark')
        V = []; U = []; n = 120      # curtain in front of the bunk
        for z in (1.25, 3.05):
            for i in range(n + 1): y = -1.12 + 2.24 * i / n; V.append((2.98 + .022 * math.sin(i * .95) + .012 * math.sin(i * .37), y, z)); U.append((y, z))
        m.add(V, [(i, i + 1, n + 2 + i, n + 1 + i) for i in range(n)], U, 'CabSeat')
        cockpit(m, D)
    else: S('seatsf', seats, (3.05, .30, 1.0), (3.98, .95, 2.62), .022, .026, 700, 700, 'CabSeat'); m.box((3.9, 0, 1.06), (2.2, 2.3, .03), 'CabDark'); m.quad((2.99, 1.12, 1.25), (2.99, -1.12, 1.25), (2.99, -1.12, 3.05), (2.99, 1.12, 3.05), 'CabSeat')
    for s in (-1, 1):
        for z in (1.46, 1.86): m.cyl((4.655, s * 1.185, z - .035), (4.655, s * 1.185, z + .035), .011, .011, 'PlasticBlack', 8)      # hinges
    for s in (-1, 1):       # mirror glasses
        for z0, z1, R_ in ((2.320, 2.650, (.28, .155, .72, .845)), (2.165, 2.285, (0, .215, 1, .785)), (2.785, 2.905, (0, .215, 1, .785))):
            O = outline([(s * 1.400, z0), (s * 1.610, z0), (s * 1.610, z1), (s * 1.400, z1)], .028, 4); n = len(O); O = O if s > 0 else O; P = [(4.7335 - .10 * (abs(y) - 1.5) ** 2 * 4, y, z) for y, z in O]; m.add(P, [tuple(range(n))[::-1]], [(R_[0] + (R_[2] - R_[0]) * (y - min(s * 1.400, s * 1.610)) / .21, R_[1] + (R_[3] - R_[1]) * (z - z0) / (z1 - z0)) for y, z in O], 'MirrorL' if s > 0 else 'MirrorR')
    r = outline([(-.15, 1.650), (.15, 1.650), (.15, 1.925), (-.15, 1.925)], .02, 3); patch(m, cab_clean, 'x+', r, 'TruckMark', .0015, 3, uvrect=(D['mark'][0] + .01, D['mark'][1] + .02, D['mark'][2] - .01, D['mark'][3] - .02))
def cast(f, d, Q, off=0.):
    """drop 2-D points onto the surface f=off. d 'x+': (y,z) from the front; 'y+','y-': (x,z) from the side"""
    Q = np.asarray(Q, float); o = np.zeros(len(Q)); at = lambda t: (np.stack([t, Q[:, 0], Q[:, 1]], -1) if d == 'x+' else np.stack([Q[:, 0], t if d == 'y+' else -t, Q[:, 1]], -1)).astype(F); t = np.full(len(Q), 6. if d == 'x+' else 2.)
    for _ in range(110): t = t - (f(at(t)) - off) * .8
    return at(t).astype(float)
def seam(m, f, P, r, mat, off=0., closed=True):
    """rubber or chrome strip of exact round section lying on the surface - gives every gap a clean edge"""
    P = np.asarray(P, float); n = grad(f, P.astype(F)).astype(float); P = P + n * off; k = len(P); t = (np.roll(P, -1, 0) - np.roll(P, 1, 0)) if closed else np.gradient(P, axis=0); t /= np.linalg.norm(t, axis=1)[:, None] + 1e-12; b = np.cross(t, n); b /= np.linalg.norm(b, axis=1)[:, None]; n = np.cross(b, t)
    A = np.radians(np.linspace(-115, 115, 7 if m.lod == 0 else 4)); V = []; N = []; U = []; run = 0
    for i in range(k + closed):
        j = i % k; run += np.linalg.norm(P[j] - P[j - 1]) if i else 0
        for a in A: d = n[j] * math.cos(a) + b[j] * math.sin(a); V.append(P[j] + d * r); N.append(d); U.append((run, a * r))
    q = len(A); T = [(i * q + a, i * q + a + 1, (i + 1) * q + a + 1, (i + 1) * q + a) for i in range(k - 1 + closed) for a in range(q - 1)]; V = np.array(V); e = T[0]; flip = np.dot(np.cross(V[e[1]] - V[e[0]], V[e[3]] - V[e[0]]), N[0] + N[1] if True else 0) < 0; c = m.n
    m.add(V, [x[::-1] for x in T] if flip else T, U, mat); m.normals(c, N)
def sweep(m, S, mat, caps=None, tile=3.):
    """S[k][n] = points of section n at station k (closed section); caps = (outer count) closes a thin shell with a strip"""
    S = np.asarray(S, float); k, n, _ = S.shape; V = S.reshape(-1, 3); T = []
    for a in range(k - 1):
        for i in range(n): j = (i + 1) % n; p, q, r, s_ = a * n + i, a * n + j, (a + 1) * n + j, (a + 1) * n + i; T += [(p, q, r), (p, r, s_)]
    for a, rv in ((0, True), (k - 1, False)):
        for i in range(n // 2 - 1): p, q, r, s_ = a * n + i, a * n + i + 1, a * n + n - 2 - i, a * n + n - 1 - i; f = [(p, q, r), (p, r, s_)]; T += [x[::-1] for x in f] if rv else f
    T = np.array(T); V = V.astype(F); c = V.mean(0); fn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); vol = np.einsum('ij,ij->', fn, V[T].mean(1) - c); T = T if vol > 0 else T[:, ::-1]; put(m, V, T, np.zeros_like(V), mat, tile)
def blade_rows(m):
    """grille blades: straight edges, exact section"""
    q = m.lod == 0; k = 25 if q else 7
    def rows(f, zs, P, tilt, depth, hx, hz, rr):
        zz = [b for _, b in P]; lo = [a for a, _ in P]
        for z in zs:
            i = [(a, b) for a, b in P if a > 0]; i.sort(key=lambda e: e[1]); w = np.interp(z, [b for _, b in i], [a for a, _ in i]) + .004; Y = np.linspace(-w, w, k); X = cast(f, 'x+', np.stack([Y, np.full(k, z)], -1))[:, 0] + depth; S = []
            a0 = [0, 30, 60, 90, 90, 120, 150, 180, 180, 210, 240, 270, 270, 300, 330, 360] if q else [45, 135, 225, 315]; c, s_ = math.cos(tilt), math.sin(tilt)
            sec = []
            for n, a in enumerate(a0): a = math.radians(a); sx = 1 if math.cos(a + (1e-3 if n % 4 == 0 and q else -1e-3 if q else 0)) > 0 else -1; sz = 1 if math.sin(a + (1e-3 if n % 4 == 0 and q else -1e-3 if q else 0)) > 0 else -1; u, v = sx * (hx - rr) + rr * math.cos(a), sz * (hz - rr) + rr * math.sin(a); sec.append((u * c + v * s_, -u * s_ + v * c))
            for y, x in zip(Y, X): S.append([(x + u, y, z + v) for u, v in sec])
            sweep(m, S, 'GlossBlack')
    rows(cab_clean, [1.165 + .0835 * i for i in range(6)], GRILL, .50, -.026, .030, .0150, .007); rows(bump_clean, [.645 + .075 * i for i in range(3)], INTK, .22, -.036, .030, .0150, .007)
def lamp_ribs(m):
    """thin polished ribs behind the headlight cover"""
    for z in np.arange(.672, .965, .021):
        Y = np.linspace(.700, 1.150, 46); P = cast(bump_clean, 'x+', np.stack([Y, np.full(46, z)], -1)); ok = lamp(P.astype(F)) < -.006
        if ok.sum() < 3: continue
        Y = np.linspace(Y[ok].min(), Y[ok].max(), 13); X = cast(bump_clean, 'x+', np.stack([Y, np.full(13, z)], -1), -.060)[:, 0]
        for s in (-1, 1): sweep(m, [[(x - d, s * y, z + h) for d, h in ((.0, -.0014), (.0, .0014), (.055, .0022), (.055, -.0022))] for x, y in zip(X, Y)], 'LampTrim')
def light_bar(m):
    sec = [(4.715, 3.222), (4.935, 3.160), (4.960, 3.150), (4.985, 3.132), (5.002, 3.108), (5.007, 3.092), (5.024, 2.988), (5.027, 2.972), (5.022, 2.963), (5.013, 2.961), (5.007, 2.966), (5.007, 2.980), (4.994, 3.086), (4.988, 3.100), (4.974, 3.121), (4.953, 3.137), (4.930, 3.147), (4.715, 3.209)]; q = m.lod == 0
    Y = np.concatenate([[-1.088, -1.084], np.linspace(-1.07, 1.07, 41 if q else 9), [1.084, 1.088]]); S = []
    for y in Y: e = .004 * (abs(y) > 1.087); mid = np.mean(sec, 0); S.append([(a - .090 * (y / 1.2) ** 2, y, b) for a, b in sec])
    sweep(m, S if q else [[r[i] for i in (0, 1, 3, 5, 7, 10, 12, 14, 16, 17)] for r in S], 'GlossBlack')
def head_edge(s):
    """outline of the headlight glass: front edge from the front, rear edge where the lamp wraps round the corner"""
    O = outline(HEAD, .035, 6); D = []
    for i in range(len(O)): a, b = O[i], O[(i + 1) % len(O)]; k = max(1, int(np.linalg.norm(b - a) / .018)); D += [a + (b - a) * q / k for q in range(k)]
    D = np.array(D); fr = D[:, 0] < 1.205; P = np.zeros((len(D), 3)); P[fr] = cast(bump_clean, 'x+', D[fr]); pl = 4.79 + .22 * (D[:, 1] - .80); bad = ~fr | (P[:, 0] < pl); P[bad] = np.stack([pl[bad] + .002, np.full(bad.sum(), 1.22), np.clip(D[bad, 1], .70, .97)], -1)
    for _ in range(25):       # both constraints: on the body and on the lamp border
        p = P.astype(F); a, b = bump_clean(p).astype(float), lamp(p).astype(float); ga, gb = [np.stack([(f(p + h) - f(p - h)) / .002 for h in np.eye(3, dtype=F) * .001], -1).astype(float) for f in (bump_clean, lamp)]
        aa, bb, ab = (ga * ga).sum(1), (gb * gb).sum(1), (ga * gb).sum(1); dt = aa * bb - ab * ab + 1e-6; u, v = (bb * a - ab * b) / dt, (aa * b - ab * a) / dt; P = P - np.clip(ga * u[:, None] + gb * v[:, None], -.02, .02)
    keep = [0]
    for i in range(1, len(P)):
        if np.linalg.norm(P[i] - P[keep[-1]]) > .012: keep.append(i)
    P = P[keep]; return P * np.array((1, s, 1))
def seams(m):
    """gaskets, panel gaps and trim strips"""
    O = lambda P, r, n=5: outline(P, r, n); q = m.lod == 0
    seam(m, cab_clean, cast(cab_clean, 'x+', O(MASK, .05)), .0070, 'Chrome', .0005)
    if not q: return
    seam(m, cab_clean, cast(cab_clean, 'x+', O(WSH, .075, 7)), .0100, 'PlasticBlack', -.0015); seam(m, cab_clean, cast(cab_clean, 'x+', O(GRILL, .04)), .0080, 'GlossBlack', -.002); seam(m, bump_clean, cast(bump_clean, 'x+', O(INTK, .035)), .0080, 'GlossBlack', -.002)
    for s, d in ((1, 'y+'), (-1, 'y-')):
        seam(m, cab_clean, cast(cab_clean, d, O(DOOR, .06)), .0058, 'PlasticBlack', -.0030); seam(m, cab_clean, cast(cab_clean, d, O(HATCH, .035, 4)), .0048, 'PlasticBlack', -.0026)
        for st in ST: seam(m, bump_clean, cast(bump_clean, d, O(st, .03, 4)), .0075, 'PlasticBlack', -.002)
        seam(m, bump_clean, head_edge(s), .0060, 'PlasticBlack', -.001); seam(m, bump_clean, cast(bump_clean, 'x+', [(s * .655, z) for z in np.linspace(.40, 1.015, 16)]), .0050, 'PlasticBlack', -.0028, False)
    a = cast(bump_clean, 'y-', [(x, .415) for x in np.linspace(4.372, 4.86, 16)]); b = cast(bump_clean, 'x+', [(y, .415) for y in np.linspace(-1.04, 1.04, 40)]); c = a[::-1] * np.array((1, -1, 1)); seam(m, bump_clean, np.concatenate([a, b, c]), .0075, 'PlasticBlack', -.003, False)

def build_far(m, D):
    """LOD2: the same silhouette, colours instead of detail"""
    sg = lambda P, r, a, b: (lambda p: np.maximum(poly(p[:, a], p[:, b], P, r), (4.55 - p[:, 0]) if a == 1 else (.9 - p[:, 1])))
    st = lambda p: np.maximum(np.abs(p[:, 2] - 1.59) - .035, 2.76 - p[:, 0])
    for nm, v, t, n in cached('farcab', lambda: parts(cab_clean, (2.66, 0, 1.0), (5.14, 1.30, 4.06), .035, [('TruckGlassFar', sg(WSH, .075, 1, 2)), ('TruckGlassFar', sg(SIDE, .055, 0, 2)), ('GlossBlack', sg(MASK, .05, 1, 2)), ('TruckGreen', st), ('TruckPaint', None)], 1300)): put(m, v, t, n, nm)
    for nm, v, t, n in cached('farbump', lambda: parts(bump_clean, (4.33, 0, .26), (5.20, 1.30, 1.07), .028, [('LampBlack', lambda p: np.maximum(lamp(p), 4.6 - p[:, 0])), ('GlossBlack', sg(INTK, .035, 1, 2)), ('TruckPaint', None)], 650)): put(m, v, t, n, nm)
    for s in (-1, 1):
        m.box((4.80, s * 1.50, 2.14), (.13, .27, .54), 'GlossBlack', bottom=True); m.box((4.80, s * 1.50, 2.76), (.13, .26, .17), 'GlossBlack', bottom=True); m.beam((4.80, s * 1.45, 2.64), (4.60, s * 1.20, 2.80), .04, .04, 'GlossBlack', caps=False)
        m.box((4.90, s * .505, 3.013), (.24, .200, .089), 'LampLens'); m.cyl((4.12, s * .62, 3.44), (4.12, s * .62, 3.74), .075, .06, 'TruckAmber', 10)
        y = .93; c, _ = surf(bump_clean, y, .675); m.box((c[0] - .01, s * y, .658), (.03, .36, .03), 'TruckHead')
        for y, z, r in ((.855, .775, .064), (1.015, .815, .056), (*FOG,)): c, _ = surf(bump_clean, y, z); m.box((c[0] - .02, s * y, z - r * .8), (.05, r * 1.6, r * 1.6), 'LampLens')
    m.beam((4.93, -1.04, 3.09), (4.93, 1.04, 3.09), .05, .20, 'GlossBlack', up=(-.25, 0, 1))
    c, _ = surf(cab_clean, 0, 1.79); m.decal((c[0] + .004, 0, 1.79), .27, .27, D['mark'], 'x+', 'TruckMark'); m.decal((5.168, 0, .47), .52, .112, D['plate'], 'x+')
# endkey
