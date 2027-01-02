"""BRAXHORN coal truck: 4x2 tractor + three-axle tipper. Working frame: x forward, y left, z up, metres.
Tractor origin: ground under the drive axle. Trailer origin: ground under the kingpin. Own design, no real make."""
import math, numpy as np
from geo import M
PI = math.pi
WB = 3.75; KP = .55; TWB = 7.55      # tractor wheelbase, kingpin ahead of drive axle, kingpin to middle trailer axle
TF, TB, FLOOR, TOP = 1.02, -9.35, 1.34, 3.42   # tub front/back/floor/top in the trailer frame
HINGE = (-9.25, 0, 1.26); GATE = (-9.42, 0, 3.40); RAM_A = (1.17, 0, 1.02); RAM_B = (1.17, 0, 3.26); LIFT = 46
D = dict(logo=(0, .75, 1, 1), mark=(0, .5, .25, .75), text=(.25, .5, .75, .75), t40=(.75, .625, 1, .75), dead=(.75, .5, 1, .625), plate=(0, .3926, .5, .5), hatch=(.5, .3926, 1, .5), ylw=(0, .33, .5, .3926), red=(.5, .33, 1, .3926))

def pch(z, pts):
    from scipy.interpolate import PchipInterpolator
    p = np.array(pts, float); return float(PchipInterpolator(p[:, 0], p[:, 1])(z))

def wheel(m, dual=False, steer=False):
    """centre at origin, axle along y, outer face towards +y"""
    R, r = .505, .292; n = (48, 24, 12)[m.lod]; o = M(m.lod)
    def tyre(c, w):
        h = w / 2; pr = [(r, -h * .72), (r + .03, -h * .92), (R - .09, -h), (R - .03, -h * .96), (R, -h * .80)]
        if m.lod == 0:
            for g in (-.45, 0, .45): pr += [(R, h * (g - .07)), (R - .016, h * (g - .055)), (R - .016, h * (g + .055)), (R, h * (g + .07))]
        pr += [(R, h * .80), (R - .03, h * .96), (R - .09, h), (r + .03, h * .92), (r, h * .72)]
        o.revolve((0, 0, c), [(a, b) for a, b in pr], 'Rubber', n / (1, .55, .32)[m.lod])
        if m.lod == 0:
            for k in range(44):
                a = 2 * PI * k / 44; d = np.array((math.cos(a), math.sin(a), 0))
                for s in (-1, 1): o.beam(d * (R - .012) + (0, 0, c + s * h * .72), d * (R - .050) + (0, 0, c + s * h * .985), .034, .020, 'Rubber', up=tuple(d), caps=False)
    cs = (-.178, .178) if dual else (0,)
    for c in cs: tyre(c, .30 if dual else .325)
    out = cs[-1]; f = out + .11; hub = .30 if steer else -.02
    o.revolve((0, 0, 0), [(r + .012, out - .13), (r + .012, f + .012), (r - .015, f + .012), (r - .03, f - .03), (.205, (f - .02) if not dual else out - .07), (.17, (f + .012) if not dual else out - .08), (.12, (f + .012) if not dual else out - .08)], 'Alu', n / (1, .55, .32)[m.lod])
    zf = (f + .012) if not dual else out - .08
    o.cyl((0, 0, zf - .02), (0, 0, zf + (.075 if not dual else .15)), .125, .105, 'Alu' if not dual else 'PlasticBlack', 20); o.revolve((0, 0, 0), [(r, out - .14), (r, -.16 + cs[0])], 'PlasticBlack', n, flip=True)
    o.disc((0, 0, cs[0] - .10), r, 'PlasticBlack', n, down=True)
    if m.lod == 0:
        for k in range(10):
            a = 2 * PI * k / 10; p = (math.cos(a) * .165, math.sin(a) * .165); o.cyl((*p, zf), (*p, zf + .035), .017, .015, 'Alu', 6)
            a += PI / 10; p = (math.cos(a) * .232, math.sin(a) * .232)
            if not dual: o.cyl((*p, zf - .03), (*p, zf - .005), .026, .026, 'PlasticBlack', 10)
    m.merge(o, lambda p: (p[1], p[2], p[0]))

def arch(m, cx, y0, y1, z, r, a0, a1, mat='PlasticBlack', th=.03, n=14):
    """mudguard arc over a wheel"""
    n = max(4, int(n * (1, .6, .4)[m.lod])); a = np.linspace(math.radians(a0), math.radians(a1), n + 1); P = [(cx + math.cos(q) * r, z + math.sin(q) * r) for q in a]; Q = [(cx + math.cos(q) * (r - th), z + math.sin(q) * (r - th)) for q in a]
    V = []; F = []; U = []
    for k, (A, B, yy) in enumerate(((P, P, (y0, y1)), (Q, Q, (y1, y0)))):
        b = len(V)
        for i in range(n + 1): V += [(A[i][0], yy[0], A[i][1]), (A[i][0], yy[1], A[i][1])]; U += [(i * .1, 0), (i * .1, .4)]
        F += [(b + 2 * i, b + 2 * i + 2, b + 2 * i + 3, b + 2 * i + 1)[::-1] for i in range(n)]
    m.add(V, F, U, mat)
    for y, s in ((y0, -1), (y1, 1)):
        V = []; 
        for i in range(n + 1): V += [(P[i][0], y, P[i][1]), (Q[i][0], y, Q[i][1])]
        F = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(n)]; m.add(V, F if s > 0 else [f[::-1] for f in F], [(0, 0)] * len(V), mat)

# ------------------------------------------------------------------ tractor
ZF = [(1.10, 5.06), (1.30, 5.09), (1.70, 5.09), (2.04, 5.03), (2.50, 4.91), (2.95, 4.76), (3.12, 4.69), (3.30, 4.54), (3.42, 4.32), (3.52, 3.95), (3.60, 3.3)]
ZW = [(1.10, 1.235), (1.30, 1.245), (1.90, 1.245), (2.04, 1.238), (2.50, 1.21), (2.95, 1.17), (3.20, 1.13), (3.38, 1.06), (3.50, .95), (3.60, .74)]
def cab_loop(z, arc, rear=2.72):
    xf, w = pch(z, ZF), pch(z, ZW); rc = .30 if z < 3.0 else min(.30, .30 + 0); rc = min(rc, w * .5); xs = xf - rc
    st = np.array((2.72, 2.95, 3.26, 3.38, 3.86, 4.34)); k = min(1, (xs - 2.72 - .03) / (4.34 - 2.72)); S = 2.72 + (st - 2.72) * k; ye = w - rc; L = [(x, -w, z) for x in S]
    for i in range(arc + 1): a = -PI / 2 + PI / 2 * i / arc; L.append((xs + math.cos(a) * rc, -ye + math.sin(a) * rc, z))
    for y in np.linspace(-ye, ye, 7)[1:-1]: L.append((xf + .012 * (1 - (y / ye) ** 2), y, z))
    for i in range(arc + 1): a = PI / 2 * i / arc; L.append((xs + math.cos(a) * rc, ye + math.sin(a) * rc, z))
    L += [(x, w, z) for x in S[::-1]]; L += [(2.72, y, z) for y in np.linspace(w, -w, 5)[1:-1]]
    return L

def tractor(m):
    lo = m.lod; arc = (8, 4, 2)[lo]
    zs = [1.10, 1.16, 1.30, 1.55, 1.63, 1.9, 2.04, 2.10, 2.5, 2.84, 2.95, 3.05, 3.12, 3.2, 3.28, 3.36, 3.42, 3.47, 3.52, 3.56, 3.585, 3.60] if lo == 0 else [1.10, 1.3, 1.55, 1.63, 2.04, 2.10, 2.5, 2.84, 2.95, 3.12, 3.36, 3.52, 3.60] if lo == 1 else [1.10, 2.10, 2.84, 2.95, 3.36, 3.60]
    loops = [cab_loop(z, arc) for z in zs]; n = len(loops[0]); fr0, fr1 = 6, 6 + arc + 6 + arc   # columns of corner + front
    def mat(j, i):
        a, b = zs[j], zs[j + 1]; g = a >= 2.099 and b <= 2.951
        if g and fr0 + arc * .45 <= i < fr1 + 1 - arc * .45: return 'TruckGlass'
        side = i in (3, 4) or i in (fr1 + 1 + 1, fr1 + 1 + 2)
        if g and b <= 2.841 and side: return 'TruckGlass'
        if abs(a - 1.55) < .01 and lo < 2 and i < n - 4: return 'TruckGreen'
        return 'TruckPaint'
    m.loft(loops, 'TruckPaint', matfn=mat, tile=3)
    # lower front: bumper with steps, wheel opening left free
    for s in (-1, 1):
        m.rbox((4.76, s * .93, .36), (.72, .62, .76), .09, 'TruckPaint'); m.rbox((4.90, s * .95, .40), (.50, .55, .13), .03, 'PlasticBlack')
        if lo < 2:
            for k, z in enumerate((.50, .80)): m.box((4.62, s * 1.215, z), (.34, .07, .05), 'Alu', bottom=True); m.box((4.62, s * 1.236, z + .06), (.36, .02, .17), 'PlasticBlack')
        m.rbox((5.06, s * .90, .64), (.14, .46, .24), .04, 'PlasticBlack'); m.rbox((5.115, s * .80, .68), (.05, .19, .16), .02, 'TruckHead'); m.rbox((5.11, s * 1.015, .68), (.05, .14, .16), .02, 'TruckHead'); m.box((5.14, s * .90, .645), (.012, .40, .022), 'TruckAmber')
        m.rbox((5.13, s * .92, .44), (.06, .20, .08), .02, 'TruckHead')
        arch(m, WB, *sorted((s * .93, s * 1.245)), .505, .615, 8, 178, n=18); m.box((3.12, s * 1.09, .30), (.03, .30, .52), 'PlasticBlack', bottom=True)
        m.box((3.02, s * 1.09, .55), (.62, .31, .58), 'PlasticBlack', bottom=True)
        m.anchor(f'ANCHOR_Reflektor_{int(s > 0)}', (5.18, s * .9, .76))
    m.rbox((4.84, 0, .36), (.60, 1.40, .76), .08, 'TruckPaint'); m.rbox((4.94, 0, .34), (.44, 1.5, .18), .04, 'PlasticBlack')
    m.decal((5.168, 0, .47), .52, .112, D['plate'], 'x+')
    # grille
    m.rbox((5.07, 0, 1.16), (.13, 1.46, .80), .035, 'PlasticBlack')
    if lo < 2:
        for z in np.arange(1.22, 1.52, .065 if lo == 0 else .13): m.rbox((5.138, 0, z), (.03, 1.36, .034), .012, 'PlasticBlack', n=1)
        m.box((5.136, 0, 1.56), (.012, 1.40, .025), 'TruckGreen')
    m.decal((5.1375, 0, 1.765), .36, .36, D['mark'], 'x+')
    # visor, mirrors, wipers, door lines, handles, roof kit
    if lo < 2:
        m.beam((4.80, -.84, 2.985), (4.80, .84, 2.985), .16, .022, 'PlasticBlack', up=(.55, 0, 1)); [m.beam((4.66, s * .7, 3.04), (4.80, s * .7, 3.0), .03, .03, 'PlasticBlack', caps=False) for s in (-1, 1)]
        for s in (-1, 1):
            m.pipe([(4.50, s * 1.19, 2.62), (4.72, s * 1.42, 2.70), (4.72, s * 1.42, 1.95), (4.56, s * 1.22, 1.88)], .016, 'PlasticBlack', 8)
            m.rbox((4.74, s * 1.455, 2.10), (.10, .25, .52), .045, 'PlasticBlack'); m.decal((4.685, s * 1.455, 2.37), .20, .40, (.02, .02, .03, .03), 'x-', 'Alu')
            for x0, z0, x1, z1 in ((3.25, 1.14, 3.25, 2.86), (4.40, 1.14, 4.40, 2.10), (3.25, 1.14, 4.40, 1.14)): m.beam((x0, s * pch(z0, ZW) * 1.001, z0), (x1, s * pch(z1, ZW) * 1.001, z1), .014, .012, 'PlasticBlack', caps=False)
            m.rbox((3.42, s * 1.252, 1.84), (.20, .03, .045), .012, 'PlasticBlack', n=1); m.pipe([(3.17, s * 1.25, 1.2), (3.17, s * 1.30, 1.28), (3.17, s * 1.29, 2.1), (3.17, s * 1.235, 2.18)], .014, 'Alu', 8)
            m.decal((3.82, s * 1.2475, 1.36), .92, .46 * .5, D['text'], 'y+' if s > 0 else 'y-')
            m.beam((5.075, s * .12 - .02, 2.07), (4.96, s * .72, 2.34), .014, .02, 'PlasticBlack', caps=False)
            m.rbox((2.55, s * 1.10, 1.15), (.44, .035, 2.1), .015, 'TruckPaint', n=1)
        L = []
        for t, z in ((0, 3.50), (.35, 3.66), (.7, 3.84), (.9, 3.93), (1, 3.965)):   # roof air deflector
            xf = 4.0 - .62 * t ** 1.3; w = .84 - .03 * t; r = .22; L.append([(2.78, -w, z), (xf - r, -w, z)] + [(xf - r + math.sin(q) * r, -w + r - math.cos(q) * r, z) for q in np.linspace(.3, PI / 2, 4)] + [(xf - r + math.cos(q) * r, w - r + math.sin(q) * r, z) for q in np.linspace(0, PI / 2 - .3, 4)] + [(xf - r, w, z), (2.78, w, z)])
        m.loft(L, 'TruckPaint', tile=3)
    for s in (-1, 1): m.cyl((4.12, s * .62, 3.40), (4.12, s * .62, 3.56), .075, .075, 'PlasticBlack', 14); m.cyl((4.12, s * .62, 3.56), (4.12, s * .62, 3.70), .07, .055, 'TruckAmber', 14)
    m.anchor('ANCHOR_Kogut', (4.12, 0, 3.75))
    if lo < 2:
        for s in (-1, 1):
            e = .006; c = [(3.38, 2.10), (4.34, 2.10), (4.34, 2.84), (3.38, 2.84)]; c = [(x, s * (pch(z, ZW) + e), z) for x, z in c]
            for p, q in zip(c, c[1:] + c[:1]): m.beam(p, q, .030, .018, 'PlasticBlack', up=(0, 1, 0))
            m.beam((3.86, s * (pch(2.1, ZW) + e), 2.1), (3.86, s * (pch(2.84, ZW) + e), 2.84), .02, .014, 'PlasticBlack', up=(0, 1, 0), caps=False)
            m.rbox((5.125, s * .90, .885), (.05, .40, .025), .01, 'TruckHead', n=1)
        m.rbox((5.125, 0, .62), (.05, 1.16, .30), .02, 'PlasticBlack')
        for z in (.67, .76, .85): m.rbox((5.152, 0, z), (.02, 1.08, .025), .008, 'Alu' if z == .85 else 'PlasticBlack', n=1)
    # chassis
    for s in (-1, 1): m.beam((-1.05, s * .41, .92), (4.5, s * .41, .92), .08, .26, 'PlasticBlack')
    for x in (-1.0, -.1, 1.3, 2.4): m.beam((x, -.41, .92), (x, .41, .92), .09, .2, 'PlasticBlack', caps=False)
    m.beam((0, -.95, .505), (0, .95, .505), .16, .16, 'PlasticBlack'); m.cyl((.25, 0, .505), (-.28, 0, .505), .22, .26, 'PlasticBlack', 18); m.beam((WB, -.95, .47), (WB, .95, .47), .11, .11, 'PlasticBlack')
    m.beam((.25, 0, .55), (2.6, 0, .78), .11, .11, 'PlasticBlack')
    m.rbox((1.62, .90, .36), (1.35, .62, .62), .12, 'Alu'); m.rbox((1.62, -.90, .36), (1.10, .60, .60), .04, 'PlasticBlack')
    if lo < 2:
        for x in (1.25, 2.0): m.rbox((x, .90, .345), (.06, .645, .65), .12, 'PlasticBlack', n=2)
        m.cyl((1.95, 1.215, .78), (1.95, 1.25, .78), .06, .06, 'PlasticBlack', 14)
        for z in (.52, .74): m.box((1.55, -1.215, z), (.9, .03, .03), 'Alu', bottom=True)
        m.box((1.55, 0, 1.06), (1.5, .84, .03), 'Alu', bottom=True)
        for x in np.arange(.9, 2.25, .15): m.box((x, 0, 1.09), (.03, .82, .012), 'Alu')
        m.cyl((.95, -.60, .62), (.95, -.25, .62), .14, .14, 'TruckGreen', 18); m.cyl((.95, .25, .62), (.95, .60, .62), .14, .14, 'TruckGreen', 18)
    for s in (-1, 1): arch(m, 0, *sorted((s * .67, s * 1.245)), .505, .60, 22, 158, n=16); m.decal((-.66, s * .95, .42), .5, .36, (.05, .1, .1, .15), 'x-', 'PlasticBlack'); m.box((-1.08, s * .62, .78), (.05, .40, .16), 'PlasticBlack', bottom=True); m.box((-1.115, s * .68, .80), (.02, .16, .12), 'TruckTail'); m.box((-1.115, s * .52, .80), (.02, .10, .12), 'TruckAmber')
    # fifth wheel, exhaust, tank
    m.cyl((KP, 0, 1.06), (KP, 0, 1.20), .46, .46, 'PlasticBlack', 24); m.beam((KP - .1, -.42, 1.06), (KP - .1, .42, 1.06), .5, .1, 'PlasticBlack')
    m.pipe([(2.5, -.95, .7), (2.50, -.95, 1.2), (2.50, -.95, 3.55), (2.44, -.95, 3.80)], .065, 'Alu', 16); m.cyl((2.50, -.95, 1.5), (2.50, -.95, 2.8), .105, .105, 'Alu', 18)
    m.anchor('ANCHOR_Wydech', (2.43, -.95, 3.82)); m.anchor('ANCHOR_Siodlo', (KP, 0, 1.2))
    if lo == 0:
        for k, c in enumerate(('TruckGreen', 'SteelRed', 'PlasticBlack')):
            P = [(2.68, .12 * (k - 1), 1.75)] + [(2.56 - .05 * math.cos(q), .12 * (k - 1) + .05 * math.sin(q), 1.75 - .018 * q) for q in np.linspace(0, 10 * PI, 50)] + [(2.2, .12 * (k - 1), 1.1)]
            m.pipe(P, .011, c, 6)

# ------------------------------------------------------------------ trailer chassis
AX = (-TWB + 1.31, -TWB, -TWB - 1.31)
def trailer(m):
    lo = m.lod
    for s in (-1, 1):
        m.beam((1.2, s * .48, 1.10), (-9.2, s * .48, 1.10), .12, .22, 'PlasticBlack'); m.beam((.95, s * .46, 1.08), (-.9, s * .46, 1.08), .12, .16, 'PlasticBlack')
        m.beam((-2.2, s * .68, 1.0), (-2.2, s * .68, .42), .13, .13, 'SteelGrey'); m.beam((-2.2, s * .68, .5), (-2.2, s * .68, .22), .10, .10, 'SteelGrey'); m.box((-2.2, s * .68, .18), (.30, .24, .05), 'SteelGrey', bottom=True)
        for x in AX: arch(m, x, *sorted((s * .90, s * 1.26)), .505, .585, 28, 152, n=12)
        if lo < 2:
            for z in (.55, .85): m.beam((-2.7, s * 1.20, z), (-5.5, s * 1.20, z), .03, .10, 'Alu')
            for x in (-2.9, -4.1, -5.3): m.beam((x, s * 1.17, .48), (x, s * 1.17, 1.05), .05, .05, 'PlasticBlack', caps=False); m.beam((x, s * .5, 1.05), (x, s * 1.18, 1.05), .05, .05, 'PlasticBlack', caps=False)
            for x in (-1.0, -2.6, -4.2, -5.7): m.box((x, s * 1.262, 1.16), (.10, .02, .05), 'TruckAmber', bottom=True)
            m.rbox((-.9, s * .95, .62), (.85, .45, .42), .03, 'PlasticBlack' if s > 0 else 'SteelGrey')
    for x in AX:
        m.beam((x, -.9, .505), (x, .9, .505), .13, .13, 'PlasticBlack')
        if lo < 2:
            for s in (-1, 1): m.beam((x + .5, s * .5, .95), (x, s * .5, .56), .09, .10, 'PlasticBlack'); m.cyl((x - .22, s * .5, .62), (x - .22, s * .5, 1.0), .12, .12, 'Rubber', 14)
    for x in (1.1, .3, -1.6, -3.4, -5.0, -6.9, -8.2, -9.15): m.beam((x, -.48, 1.10), (x, .48, 1.10), .10, .18, 'PlasticBlack', caps=False)
    m.cyl((0, 0, 1.0), (0, 0, 1.14), .05, .05, 'Alu', 12); m.cyl((0, 0, 1.17), (0, 0, 1.2), .5, .5, 'SteelGrey', 20)
    m.beam((-9.30, -1.02, .50), (-9.30, 1.02, .50), .06, .12, 'PlasticBlack')   # underrun bar
    for s in (-1, 1): m.beam((-9.1, s * .55, 1.02), (-9.28, s * .55, .52), .07, .07, 'PlasticBlack', caps=False)
    m.box((-9.24, 0, .76), (.10, 2.44, .20), 'PlasticBlack', bottom=True)
    for s in (-1, 1): m.box((-9.30, s * 1.05, .79), (.03, .30, .14), 'TruckTail'); m.box((-9.30, s * .82, .79), (.03, .13, .14), 'TruckAmber'); m.box((-9.30, s * .66, .79), (.03, .13, .14), 'TruckReverse')
    m.decal((-9.296, 0, .86), .52, .112, D['plate'], 'x-'); m.decal((-9.334, 0, .50), 2.0, .11, D['hatch'], 'x-')
    for s in (-1, 1): m.cyl((HINGE[0], s * .50, HINGE[2]), (HINGE[0], s * .66, HINGE[2]), .09, .09, 'SteelGrey', 14); m.box((HINGE[0], s * .48, 1.1), (.2, .05, .2), 'SteelGrey')
    m.beam((RAM_A[0], -.5, RAM_A[2]), (RAM_A[0], .5, RAM_A[2]), .16, .16, 'PlasticBlack')
    m.anchor('ANCHOR_Cofania', (-9.4, 0, .9))

def tub(m):
    """tipping body, steel, open top"""
    lo = m.lod; P = [(.78, FLOOR - .05), (1.06, FLOOR + .12), (1.165, FLOOR + .42), (1.165, TOP)]; out = [(-y, z) for y, z in P[::-1]] + P    # right top -> floor -> left top
    ins = [(y - math.copysign(.055, y), z + (.055 if z < TOP else 0)) for y, z in out]
    def skin(pr, x0, x1, flip, mat):
        for (a, b) in zip(pr[:-1], pr[1:]):
            q = [(x1, a[0], a[1]), (x1, b[0], b[1]), (x0, b[0], b[1]), (x0, a[0], a[1])]; q = q if not flip else q[::-1]; t = 3.; w = math.hypot(b[0] - a[0], b[1] - a[1]); u = pr.index(a) * .7
            m.add(q, [(0, 1, 2, 3)], [(p[0] / t, (p[2] + abs(p[1]) * .5) / t) for p in q], mat)
    skin(out, TB, TF, True, 'TruckTub'); skin(ins, TB, TF - .05, False, 'TruckTub')
    for i in range(len(out) - 1):   # wall thickness at the open rear
        q = [(TB, *out[i]), (TB, *out[i + 1]), (TB, *ins[i + 1]), (TB, *ins[i])]; m.add(q, [(0, 1, 2, 3), (3, 2, 1, 0)], [(p[1] / 3, p[2] / 3) for p in q], 'TruckTub')
    for s in (-1, 1): m.beam((TB - .02, s * 1.155, TOP), (TF + .02, s * 1.155, TOP), .13, .14, 'TruckTub')
    # front wall, slightly proud, with ram housing and ladder
    f = [(TF, y, z) for y, z in out]; m.add([(TF, y, z) for y, z in out], [tuple(range(8))], [(p[1] / 3, p[2] / 3) for p in f], 'TruckTub'); g = [(TF - .055, y, z) for y, z in ins]; m.add(g, [tuple(range(8))[::-1]], [(p[1] / 3, p[2] / 3) for p in g], 'TruckTub')
    m.beam((TF, -1.22, TOP), (TF, 1.22, TOP), .12, .16, 'TruckTub')
    for s in (-1, 1): m.beam((TF + .03, s * .22, FLOOR), (TF + .03, s * .22, TOP), .07, .07, 'TruckTub'); m.beam((RAM_B[0], s * .20, RAM_B[2]), (TF, s * .20, RAM_B[2]), .05, .16, 'SteelGrey')
    m.cyl((RAM_B[0], -.24, RAM_B[2]), (RAM_B[0], .24, RAM_B[2]), .05, .05, 'SteelGrey', 12)
    if lo < 2:
        for x in np.arange(TB + .25, TF, 1.03):
            for s in (-1, 1): m.beam((x, s * 1.187, FLOOR + .36), (x, s * 1.187, TOP - .05), .09, .075, 'TruckTub', up=(1, 0, 0)); m.beam((x, s * .78, FLOOR - .06), (x, s * 1.08, FLOOR + .10), .09, .07, 'TruckTub', up=(1, 0, 0))
        for x in np.arange(TB + .25, TF, .515): m.beam((x, -.8, FLOOR - .10), (x, .8, FLOOR - .10), .07, .10, 'TruckTub')
        for s in (-1, 1): m.beam((TB, s * .48, FLOOR - .07), (TF, s * .48, FLOOR - .07), .12, .07, 'TruckTub'); m.decal(((TB + TF) / 2, s * 1.232, FLOOR + .46), 9.9, .05, D['ylw'], 'y+' if s > 0 else 'y-')
        m.cyl((TB + .2, -1.13, TOP + .16), (TF - .1, -1.13, TOP + .16), .10, .10, 'TruckGreen', 14)     # rolled tarpaulin
        for k in range(8): z = FLOOR + .3 + k * .25; m.beam((TF + .10, .62, z), (TF + .10, 1.02, z), .03, .03, 'SteelGrey', caps=False)
        for y in (.62, 1.02): m.beam((TF + .10, y, FLOOR + .1), (TF + .10, y, TOP), .035, .035, 'SteelGrey')
    for s in (-1, 1):   # sign board on both sides
        y = s * 1.252; x = -3.95; m.box((x, s * 1.236, 2.02), (5.1, .02, 1.24), 'PlasticBlack', bottom=True); m.decal((x, y, 2.64), 4.9, 1.20, D['logo'], 'y+' if s > 0 else 'y-')
        m.decal((-.345, s * 1.172, 2.75), .72, .36, D['t40'], 'y+' if s > 0 else 'y-')
    for s in (-1, 1): m.beam((TB, s * 1.145, FLOOR + .1), (TB, s * 1.145, TOP), .12, .12, 'TruckTub')

def gate(m):
    """tailgate hung from its top edge"""
    x = GATE[0]; m.rbox((x, 0, FLOOR - .02), (.07, 2.30, TOP - FLOOR), .02, 'TruckTub', n=1)
    for y in (-1.05, -.35, .35, 1.05): m.beam((x - .07, y, FLOOR), (x - .07, y, TOP - .06), .09, .08, 'TruckTub', up=(0, 1, 0))
    for z in (FLOOR + .05, 2.3, TOP - .08): m.beam((x - .07, -1.15, z), (x - .07, 1.15, z), .08, .10, 'TruckTub')
    m.decal((x - .125, 0, 2.66), 1.9, .46, D['logo'], 'x-'); m.decal((x - .125, .78, 1.80), .5, .25, D['dead'], 'x-')
    for s in (-1, 1): m.decal((x - .125, s * .75, 1.45), .85, .07, D['red'], 'x-'); m.cyl((x, s * .95, TOP - .02), (x, s * 1.22, TOP - .02), .05, .05, 'SteelGrey', 12)

def ram(k):
    r = (.115, .098, .081, .065, .05)[k]
    def f(m): m.cyl(RAM_A, (RAM_A[0], 0, RAM_A[2] + 2.05 + k * .035), r, r, 'PlasticBlack' if k == 0 else 'Alu', 18)
    return f

def load(m):
    nx, ny = (40, 12) if m.lod == 0 else (20, 8) if m.lod == 1 else (8, 4); r = np.random.default_rng(4); ph = r.random(8) * 6.28; V = []; U = []
    for j in range(ny + 1):
        for i in range(nx + 1):
            x = TB + .05 + (TF - TB - .12) * i / nx; v = j / ny * 2 - 1; y = v * 1.10; e = min(1, min(x - TB, TF - x) / 1.1)
            z = TOP - .34 + .46 * (1 - v * v) * (.55 + .45 * e) + .05 * math.sin(x * 1.9 + ph[0]) * (1 - v * v) + .035 * math.sin(x * 4.1 + y * 3 + ph[1]); V.append((x, y, z)); U.append((x / 2, y / 2))
    m.add(V, [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(ny) for i in range(nx)], U, 'Coal')

def heap(m):
    n, k = (40, 14) if m.lod == 0 else (20, 7) if m.lod == 1 else (10, 3); r = np.random.default_rng(9); ph = r.random(8) * 6.28; V = [(0, 0, 1.45)]; U = [(0, 0)]
    for j in range(1, k + 1):
        for i in range(n): a = 2 * PI * i / n; q = j / k; R = 3.1 * q * (1 + .07 * math.sin(3 * a + ph[0]) + .04 * math.sin(7 * a + ph[1])); z = 1.45 * (1 - q) ** .92 + .05 * math.sin(5 * a + 9 * q) * (1 - q) - .04 * q; V.append((math.cos(a) * R, math.sin(a) * R * .82, z)); U.append((V[-1][0] / 3, V[-1][1] / 3))
    F = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)] + [(1 + (j - 1) * n + i, 1 + j * n + i, 1 + j * n + (i + 1) % n, 1 + (j - 1) * n + (i + 1) % n) for j in range(1, k) for i in range(n)]
    m.add(V, F, U, 'Coal')

def flip(f):   # wheel for the right-hand side: half a turn about z
    def g(m): o = M(m.lod); f(o); m.merge(o, lambda p: (-p[0], -p[1], p[2]))
    return g
W = lambda **k: (lambda m: wheel(m, **k))
# node -> (builder, pivot in its own vehicle frame, vehicle)
NODES = {'Ciagnik': (tractor, (0, 0, 0), 'C'), 'Kolo_PL': (W(steer=True), (WB, 1.075, .505), 'C'), 'Kolo_PP': (flip(W(steer=True)), (WB, -1.075, .505), 'C'), 'Kolo_TL': (W(dual=True), (0, .93, .505), 'C'), 'Kolo_TP': (flip(W(dual=True)), (0, -.93, .505), 'C'),
         'Naczepa': (trailer, (0, 0, 0), 'N'), 'Wanna': (tub, HINGE, 'N'), 'Klapa': (gate, GATE, 'N'), 'Ladunek': (load, HINGE, 'N'), **{f'Silownik_{k}': (ram(k), RAM_A, 'N') for k in range(5)},
         **{f'NKolo_{i}{"LP"[j]}': ((W() if j == 0 else flip(W())), (x, (1.06, -1.06)[j], .505), 'N') for i, x in enumerate(AX) for j in (0, 1)}, 'Usyp': (heap, (0, 0, 0), 'U')}
LOCAL = ('Kolo', 'NKolo')    # geometry already built around its pivot

def to_blender(p): return (p[1], -p[0], p[2])      # x forward -> -Y, y left -> +X
def build(name, lod):
    """M in Blender axes around the pivot, plus pivot and anchors in Blender axes"""
    f, pv, veh = NODES[name]; o = M(lod); f(o); loc = name.startswith(LOCAL); q = np.array((0, 0, 0) if loc else pv, float); m = M(lod); m.merge(o, lambda p: to_blender(np.array(p) - q)); return m, to_blender(pv), [(a, to_blender(p)) for a, p, _ in o.anch], veh
