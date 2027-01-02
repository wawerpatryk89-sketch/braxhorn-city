"""CHP plant modules. Blender axes: x east, y north, z up, metres. Each function fills an M for a given LOD."""
import math, numpy as np
from geo import M
rng = np.random.default_rng
PI = math.pi

def lerp(a, b, t): return a + (b - a) * t
def prof_r(pr):
    zs = [p[1] for p in pr]; rs = [p[0] for p in pr]
    return lambda z: float(np.interp(z, zs, rs))

# ------------------------------------------------------------------ chimneys
def chimney(m, H, rb, rt, galleries, ang=-2.2):
    k = 22 if m.lod == 0 else 8 if m.lod == 1 else 4
    zs = np.linspace(0, H, k + 1); pr = [(rt + (rb - rt) * (1 - z / H) ** 1.35, z) for z in zs]; R = prof_r(pr)
    m.revolve((0, 0, 0), [(R(0) + .9, -.5), (R(0) + .9, 1.2), (R(0) + .1, 1.6)], 'Concrete', 64)
    m.revolve((0, 0, 0), pr, 'Chimney', 72, uv='unique', ur=1)
    m.revolve((0, 0, 0), [(rt, H), (rt - .55, H), (rt - .6, H - 9)], 'ConcreteDark', 72)
    m.disc((0, 0, H - 9), rt - .55, 'Void', 48)
    if m.lod < 2: m.revolve((0, 0, 0), [(rt + .22, H - 2.2), (rt + .28, H - .2), (rt + .1, H + .12), (rt - .5, H + .12)], 'ConcreteDark', 72)
    # inner steel flue lip
    m.revolve((0, 0, 0), [(rt * .78, H - 5), (rt * .78, H + 2.4)], 'SteelGrey', 48); m.revolve((0, 0, 0), [(rt * .78, H + 2.4), (rt * .72, H + 2.4), (rt * .72, H - 7)], 'ConcreteDark', 48)
    idx = 0
    for gi, g in enumerate(galleries):
        z = g * H; r = R(z); w = 1.5
        if m.lod < 2:
            m.revolve((0, 0, 0), [(r - .05, z - .16), (r + w, z - .16), (r + w, z), (r - .05, z)], 'SteelGrey', 48)
            if m.lod == 0:
                for a in np.linspace(0, 2 * PI, 16, endpoint=False):
                    d = np.array((math.cos(a), math.sin(a), 0)); m.beam(d * (r - .05) + (0, 0, z - 1.7), d * (r + w - .1) + (0, 0, z - .2), .12, .12, 'SteelGrey', caps=False)
                m.ringrail((0, 0, z), r + w - .06)
        top = gi == len(galleries) - 1
        for j, a in enumerate(np.linspace(0, 2 * PI, 4, endpoint=False) + PI / 4):
            m.beacon((math.cos(a) * (r + w - .35), math.sin(a) * (r + w - .35), z + (1.1 if m.lod == 0 else 0)), 'Flash' if (top or gi % 2 == 1) else 'Steady', idx); idx += 1
    m.ladder(R, 2.5, galleries[-1] * H, ang)
    # door, cable tray, flue opening collar
    a = ang + .5; d = np.array((math.cos(a), math.sin(a), 0)); m.box(tuple(d * (R(1) + .35)), (1.5, 1.1, 2.6), 'SteelGreen', yaw=a + PI / 2)
    for s in (.35, .9):
        if m.lod == 0:
            q = ang + s; e = np.array((math.cos(q), math.sin(q), 0))
            for z0, z1 in zip(zs[:-1], zs[1:]): m.beam(e * (R(z0) + .08) + (0, 0, z0), e * (R(z1) + .08) + (0, 0, z1), .12, .1, 'SteelGrey', caps=False)
    m.anchor('ANCHOR_Steam_Stack', (0, 0, H + 2.4))

def Chimney_A(m): chimney(m, 200, 9.6, 4.3, (.25, .5, .75, .965))
def Chimney_B(m): chimney(m, 150, 7.8, 3.6, (.33, .66, .955), ang=-1.0)

def CoolingTower(m):
    H, zt, rt, rb, z0 = 96, 74, 21.5, 37.5, 7.5
    b = (zt - z0) / math.sqrt((rb / rt) ** 2 - 1); R = lambda z: rt * math.sqrt(1 + ((z - zt) / b) ** 2) * (1 + .0 * z)
    k = (28, 12, 6)[m.lod]; pr = [(R(z), z) for z in np.linspace(z0, H, k + 1)]
    m.revolve((0, 0, 0), pr, 'CoolingTower', 96, uv='unique', ur=4); th = .55
    m.revolve((0, 0, 0), [(r - th, z) for r, z in pr], 'CoolingTower', 96, uv='unique', ur=4, flip=True)
    m.revolve((0, 0, 0), [(R(z0) - th, z0), (R(z0) + .25, z0)], 'Concrete', 96, flip=False); m.revolve((0, 0, 0), [(R(z0) + .3, z0), (R(z0) + .3, z0 + 1.3), (R(z0 + 1.3), z0 + 1.3)], 'Concrete', 96)
    rH = R(H); m.revolve((0, 0, 0), [(rH, H - 1.1), (rH + 1.5, H - 1.1), (rH + 1.5, H), (rH - th, H)], 'Concrete', 96)
    if m.lod == 0: m.ringrail((0, 0, H), rH + 1.4, n=56)
    # X columns
    n = (44, 44, 22)[m.lod]; rc = R(z0) + 2.3
    for i in range(n):
        a = 2 * PI * i / n; da = 2 * PI / n * .5; f = lambda q, r, z: (math.cos(q) * r, math.sin(q) * r, z)
        m.beam(f(a - da, rc, 0), f(a + da, R(z0), z0 + .2), .55, .55, 'Concrete', caps=False); m.beam(f(a + da, rc, 0), f(a - da, R(z0), z0 + .2), .55, .55, 'Concrete', caps=False)
    m.revolve((0, 0, 0), [(rc + 2.2, -.4), (rc + 2.2, .9), (rc + 1.7, .9), (rc + 1.7, .35), (.01, .35)], 'Concrete', 96)
    m.disc((0, 0, .5), rc + 1.7, 'Glass', 64)
    m.disc((0, 0, 5.2), R(z0) - 1, 'Void', 64, down=True); m.revolve((0, 0, 0), [(R(z0) - .8, 5.0), (R(z0) - .8, z0 + 1)], 'Void', 64); m.disc((0, 0, 15), R(15) - th, 'Void', 64)
    if m.lod < 2:
        for i in range(10): a = 2 * PI * i / 10; m.cyl((math.cos(a) * 24, math.sin(a) * 24, 0), (math.cos(a) * 24, math.sin(a) * 24, 5.2), .4, .4, 'Concrete', 10)
    m.ladder(R, z0, H, -2.0)
    for i, a in enumerate(np.linspace(0, 2 * PI, 6, endpoint=False) + .3): m.beacon((math.cos(a) * (rH + .9), math.sin(a) * (rH + .9), H + .0), 'Flash', i)
    for s in (-1, 1): m.pipe([(s * 3, -62, 1.4), (s * 3, -40, 1.4), (s * 3, -rc - 4, 1.4), (s * 3, -26, 1.4)], .95, 'SteelGreen', 18)
    m.anchor('ANCHOR_Steam_Tower', (0, 0, H - 4))

# ------------------------------------------------------------------ main building
def BoilerHouse(m):
    W, D, H = 76, 44, 58; z1 = 9
    m.box((0, 0, 0), (W + .4, D + .4, z1), 'Concrete', skip='t'); m.box((0, 0, z1), (W, D, H - z1), 'CladdingLight', top='Concrete')
    # coloured volume, parapet, plinth line
    for z, h, mt in ((H - 7, 5.6, 'CladdingBlue'), (30.5, 2.4, 'CladdingBlue'), (z1 - .25, .5, 'SteelGrey')): m.box((0, 0, z), (W + .5, D + .5, h), mt, bottom=True)
    for (x, y, a, b) in ((0, -D / 2, W + .8, .5), (0, D / 2, W + .8, .5), (-W / 2, 0, .5, D + .8), (W / 2, 0, .5, D + .8)): m.box((x, y, H - .2), (a, b, 1.5), 'CladdingDark')
    # vertical window strips with reveals
    for sgn, face in ((-1, 's'), (1, 'n')):
        for x in (-30, -18, -6, 6, 18, 30):
            m.box((x, sgn * (D / 2 + .05), 12), (6, .3, 18), 'Windows', skip='' if m.lod == 0 else 'ew'); m.box((x, sgn * (D / 2 + .05), 33.5), (6, .3, 15), 'Windows')
            if m.lod < 2:
                for s in (-3.15, 3.15): m.box((x + s, sgn * (D / 2 + .15), 12), (.3, .5, 18), 'CladdingDark'); m.box((x + s, sgn * (D / 2 + .15), 33.5), (.3, .5, 15), 'CladdingDark')
                for z in (11.7, 30, 33.2, 48.5): m.box((x, sgn * (D / 2 + .2), z), (6.9, .7, .3), 'CladdingDark', bottom=True)
    for sgn in (-1, 1):
        for y in (-12, 0, 12): m.box((sgn * (W / 2 + .05), y, 14), (.3, 6, 33), 'Windows')
    if m.lod < 2:
        for x in np.arange(-36, 37, 12.):
            for sgn in (-1, 1): m.box((x, sgn * (D / 2 + .2), 0), (.55, .6, H - 1), 'SteelGrey')
        # louvre banks
        for x in (-24, -12, 0, 12, 24):
            for z in np.arange(20, 24, .45 if m.lod == 0 else 1.3): m.box((x, D / 2 + .3, z), (4.4, .5, .12), 'SteelGrey', bottom=True)
    # roof plant
    m.box((-12, 4, H), (22, 16, 5), 'CladdingLight', top='Concrete'); m.box((18, -6, H), (14, 10, 4), 'CladdingDark', top='Concrete')
    for i, (x, y) in enumerate(((-30, 12), (-30, -10), (30, 12), (6, 14), (-2, -14), (30, -14))):
        m.cyl((x, y, H), (x, y, H + 3), 1.3, 1.3, 'Insulation', 18); m.cyl((x, y, H + 3.4), (x, y, H + 4.1), 1.9, .5, 'Insulation', 18)
        if m.lod == 0:
            for a in (0, PI / 2, PI, 1.5 * PI): m.beam((x + 1.2 * math.cos(a), y + 1.2 * math.sin(a), H + 3), (x + 1.2 * math.cos(a), y + 1.2 * math.sin(a), H + 3.5), .1, .1, 'SteelGrey', caps=False)
    for i, x in enumerate((4, 10)):  # safety-valve silencers
        m.pipe([(x, 2, H), (x, 2, H + 4)], .4, 'Insulation', 12); m.cyl((x, 2, H + 4), (x, 2, H + 9), 1.1, 1.1, 'Insulation', 18); m.cyl((x, 2, H + 9), (x, 2, H + 10.2), .7, .7, 'SteelGrey', 14)
        m.anchor(f'ANCHOR_Steam_Vent{i}', (x, 2, H + 10.3))
    m.pipe([(-30, 20, H + 1), (-30, 17, H + 1), (28, 17, H + 1), (28, 20, H + 1)], .45, 'Insulation', 12)
    m.railing([(-37, -21, H + 1.2), (37, -21, H + 1.2), (37, 21, H + 1.2), (-37, 21, H + 1.2)], closed=True, step=3)
    # outside stair towers, lift shaft
    m.stairs(W / 2 + .6, -14, 0, H, dx=1); m.box((-W / 2 - 4.2, -14, 0), (8.4, 9, H + 4), 'CladdingDark', top='Concrete'); m.box((-W / 2 - 8.5, -14, 6), (.3, 3, 50), 'Windows')
    for i, (x, y) in enumerate(((-37.5, -21.5), (37.5, -21.5), (37.5, 21.5), (-37.5, 21.5))): m.beacon((x, y, H + 1.3), 'Steady', i)
    # big riser pipes down the west face, ducts to the filters
    for x in (-20, 0, 20):
        m.box((x, D / 2 + 4, 14), (7, 9, 7), 'Insulation', bottom=True)
        if m.lod < 2:
            for s in (-2.8, 2.8): m.beam((x + s, D / 2 + 7, 0), (x + s, D / 2 + 7, 14), .4, .4, 'SteelGrey', caps=False)
    for i, y in enumerate((4, 6.2, 8.4)): m.pipe([(W / 2, y, 44 - i * 3), (W / 2 + 2.5, y, 44 - i * 3), (W / 2 + 2.5, y, 6 - i), (W / 2 + 9, y, 6 - i)], .55, 'Insulation', 14)
    m.box((26, -D / 2 - 1, 0), (5, 2, 3.2), 'Concrete'); m.box((26, -D / 2 - 2.05, 0), (3.6, .15, 2.8), 'SteelGreen')

def wall_x(m, x0, x1, y, z0, z1, th, mat, holes=(), inner=None):
    """wall along x with rectangular holes (xa,xb,za,zb); outside faces -y"""
    xs = sorted({x0, x1, *[h[0] for h in holes], *[h[1] for h in holes]})
    for a, b in zip(xs[:-1], xs[1:]):
        hz = [h for h in holes if h[0] <= a and h[1] >= b]; segs = [(z0, z1)]
        for h in hz: segs = [q for s in segs for q in ((s[0], min(s[1], h[2])), (max(s[0], h[3]), s[1])) if q[1] - q[0] > .01]
        for s in segs: m.box(((a + b) / 2, y, s[0]), (b - a, th, s[1] - s[0]), mat, bottom=s[0] > .1)
def wall_y(m, y0, y1, x, z0, z1, th, mat, holes=()):
    ys = sorted({y0, y1, *[h[0] for h in holes], *[h[1] for h in holes]})
    for a, b in zip(ys[:-1], ys[1:]):
        hz = [h for h in holes if h[0] <= a and h[1] >= b]; segs = [(z0, z1)]
        for h in hz: segs = [q for s in segs for q in ((s[0], min(s[1], h[2])), (max(s[0], h[3]), s[1])) if q[1] - q[0] > .01]
        for s in segs: m.box((x, (a + b) / 2, s[0]), (th, b - a, s[1] - s[0]), mat, bottom=s[0] > .1)

def TurbineHall(m):
    """116 x 34 x 22 m, walk-in: west gate 8 x 7 m, two turbine sets, glazed control room in the east end"""
    W, D, H = 116, 34, 22; x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2; t = .4
    if m.lod == 2:
        m.box((0, 0, 0), (W, D, H), 'CladdingLight', top='Concrete'); m.box((0, y0, 4), (W - 4, .6, 6), 'Windows'); m.box((0, y0, 13), (W - 4, .6, 5), 'Windows'); m.box((0, 0, H - 2.6), (W + .5, D + .5, 2), 'CladdingBlue'); return
    m.box((0, 0, -.3), (W, D, .42), 'Concrete')
    door = [(-4, 4, 0, 7)]; ed = [(-12, -10.6, 0, 2.4)]
    # long walls: plinth, glazing, cladding, glazing, cladding
    for y in (y0, y1):
        side = [(40, 41.4, 0, 2.4)] if y == y0 else []
        wall_x(m, x0, x1, y, 0, 4, t, 'Concrete', side)
        m.box((0, y, 4), (W, t * .6, 6), 'Windows'); m.box((0, y, 10), (W, t, 3), 'CladdingLight', bottom=True); m.box((0, y, 13), (W, t * .6, 5), 'Windows'); m.box((0, y, 18), (W, t, 4), 'CladdingLight', bottom=True)
        for x in np.linspace(x0, x1, 15):
            m.box((x, y + (-.25 if y < 0 else .25), 0), (.5, .7, H), 'SteelGrey'); m.box((x, y + (.45 if y < 0 else -.45), 0), (.5, .7, H - 1), 'SteelGrey')
    wall_y(m, y0, y1, x0, 0, 4, t, 'Concrete', door); wall_y(m, y0, y1, x0, 4, H, t, 'CladdingLight', [(-4, 4, 4, 7)]); wall_y(m, y0, y1, x1, 0, 4, t, 'Concrete', ed); wall_y(m, y0, y1, x1, 4, H, t, 'CladdingLight')
    for s in (-1, 1): m.box((x0 - .3, s * 4.2, 0), (.5, .4, 7.3), 'SteelYellow'); m.box((x0 - .5, s * 6.6, .05), (.18, 4.4, 7), 'SteelGreen')
    m.box((x0 - .3, 0, 7), (.5, 8.8, .4), 'SteelYellow', bottom=True); m.beam((x0 - .55, -9, 7.25), (x0 - .55, 9, 7.25), .2, .2, 'SteelGrey')
    m.sign(2, (x0 - .36, 0, 9.0), 6, 'w'); m.sign(2, (-20, y0 - .32, 20), 5, 's', h=1.6); m.sign(4, (22, y0 - .64, 20), 8, 's', h=1.7)
    if m.lod < 2: m.box((22, y0 - .45, 19.11), (8.1, .36, 1.78), 'CladdingDark', bottom=True)
    m.box((0, 0, H - 2.6), (W + .5, D + .5, 2), 'CladdingBlue', skip='t', bottom=False)
    m.box((0, 0, H), (W + .6, D + .6, .5), 'Concrete', bottom=True)
    for (x, y, a, b) in ((0, y0, W + .8, .4), (0, y1, W + .8, .4), (x0, 0, .4, D + .8), (x1, 0, .4, D + .8)): m.box((x, y, H + .3), (a, b, 1), 'CladdingDark')
    for x in range(-45, 46, 15): m.box((x, 0, H + .4), (6, 12, 2.2), 'CladdingDark'); m.box((x, -6.05, H + 1), (5.4, .15, 1.2), 'Windows')
    # roof trusses, crane
    for x in np.linspace(x0, x1, 15)[1:-1]:
        m.beam((x, y0, H - 1), (x, y1, H - 1), .35, .5, 'SteelGrey', caps=False); m.beam((x, y0, H - 3.2), (x, y1, H - 3.2), .25, .3, 'SteelGrey', caps=False)
        if m.lod == 0:
            ys = np.linspace(y0, y1, 11)
            for i in range(10): m.beam((x, ys[i], H - (3.2 if i % 2 else 1)), (x, ys[i + 1], H - (1 if i % 2 else 3.2)), .14, .14, 'SteelGrey', caps=False)
    for y in (y0 + 1.3, y1 - 1.3): m.beam((x0, y, 14.6), (x1, y, 14.6), .5, .9, 'SteelYellow')
    for dx in (-1.5, 1.5): m.beam((-34 + dx, y0 + 1.2, 15.6), (-34 + dx, y1 - 1.2, 15.6), .6, 1.2, 'SteelYellow')
    m.box((-34, 3, 16.1), (3.6, 3, 1.3), 'SteelYellow', bottom=True); m.beam((-34, 3, 16), (-34, 3, 9), .06, .06, 'SteelGrey', caps=False); m.box((-34, 3, 8.2), (.5, .4, .9), 'SteelYellow', bottom=True)
    # turbine sets
    for k, cx in enumerate((-22, 20)):
        m.box((cx, 0, 0), (34, 9.5, 1.6), 'Concrete'); z = 4.0
        for (a, b, r) in ((-15.5, -10.5, 1.5), (-9.8, -3.2, 2.3), (-2.4, 4.2, 2.6)):
            m.cyl((cx + a, 0, z), (cx + b, 0, z), r, r, 'SteelGreen' if k else 'CladdingBlue', 32); m.cyl((cx + a - .25, 0, z), (cx + a, 0, z), r * .78, r, 'SteelGrey', 32); m.cyl((cx + b, 0, z), (cx + b + .25, 0, z), r, r * .78, 'SteelGrey', 32)
            m.box((cx + (a + b) / 2, 0, 1.6), (b - a, r * 1.5, 1.6), 'SteelGrey')
            if m.lod == 0:
                for q in (.2, .5, .8): x = cx + a + (b - a) * q; m.cyl((x - .1, 0, z), (x + .1, 0, z), r + .12, r + .12, 'SteelGrey', 32)
        m.cyl((cx - 16.5, 0, z), (cx + 15, 0, z), .45, .45, 'SteelGrey', 16); m.box((cx + 9.5, 0, 1.6), (8, 4.6, 4.9), 'SteelGrey'); m.box((cx + 14.4, 0, 1.6), (1.4, 2.6, 3.4), 'SteelRed')
        for i, yy in enumerate((-2.6, 2.6)): m.pipe([(cx - 12, yy * .5, z + .6), (cx - 12, yy, z + 4), (cx - 12, yy * 2.2, z + 4), (cx - 12, yy * 5.6, z + 4)], .42, 'Insulation', 14)
        m.pipe([(cx - 6, 0, z + 2), (cx - 6, 0, z + 5.2), (cx + 1, 0, z + 5.2), (cx + 1, 0, z + 2)], .75, 'Insulation', 16)
        for yy in (-4.7, 4.7): m.railing([(cx - 17, yy, 1.6), (cx + 17, yy, 1.6)])
        for s in (-1, 1):
            for j in range(5): m.box((cx + s * (17.15 + j * .3), 3, 0), (.3, 1.4, 1.6 - (j + 1) * .27), 'SteelGrey')
    # pipes on the north wall
    for i in range(4): m.pipe([(x0 + 3, y1 - 1.6, 6.2 + i * 1.1), (48, y1 - 1.6, 6.2 + i * 1.1)], .3 + .06 * (i % 2), ('Insulation', 'SteelRed', 'Insulation', 'SteelGreen')[i], 12)
    # control room
    cx, cy = 50, -3; m.box((cx, cy, 0), (14, 16, .25), 'Concrete')
    wall_y(m, cy - 8, cy + 8, cx - 7, 0, 1, .2, 'Concrete', [(cy + 4, cy + 5.6, 0, 1)]); wall_y(m, cy - 8, cy + 8, cx - 7, 3.2, 4, .2, 'CladdingLight')
    m.box((cx - 7, cy - 2, 1), (.06, 12, 2.2), 'Glass'); wall_x(m, cx - 7, cx + 7.8, cy + 8, 0, 4, .2, 'Brick'); wall_x(m, cx - 7, cx + 7.8, cy - 8, 0, 4, .2, 'Brick'); m.box((cx + .3, cy, 4), (15, 16.4, .25), 'Concrete', bottom=True)
    m.sign(3, (cx - 7.14, cy + 4.8, 3.6), 1.6, 'w')
    for y in np.arange(-6, 6.1, 2): m.box((cx + 5.5, cy + y, .25), (1, 1.9, 2.5), 'SteelGrey'); m.quad((cx + 4.98, cy + y + .7, 1.5), (cx + 4.98, cy + y - .7, 1.5), (cx + 4.98, cy + y - .7, 2.3), (cx + 4.98, cy + y + .7, 2.3), 'ScreenGlow')
    m.box((cx + 1.5, cy, .25), (1.1, 7, .8), 'SteelGrey'); m.quad((cx + .9, cy + 3, 1.05), (cx + .9, cy - 3, 1.05), (cx + 1.5, cy - 3, 1.45), (cx + 1.5, cy + 3, 1.45), 'ScreenGlow')
    for i, x in enumerate(range(-50, 51, 20)):
        for y in (-9, 9):
            m.cyl((x, y, 12.6), (x, y, 13.1), .55, .2, 'SteelGrey', 14); m.disc((x, y, 12.62), .5, 'LampGlass', 14, down=True); m.beam((x, y, 13.1), (x, y, H - 3.2), .03, .03, 'SteelGrey', caps=False)
        m.anchor(f'ANCHOR_Hall_{i:02d}', (x, 0, 12))
    m.box((cx, cy, 3.9), (3, .3, .1), 'LampGlass', bottom=True); m.anchor('ANCHOR_Room_00', (cx, cy, 3.4))
    for i, y in enumerate((-16.8, 16.8)): m.beacon((57, y, H + 1.3), 'Steady', i)
    # unit transformers in fire-wall bays with bus ducts into the hall
    for cx in (-27, 15):
        y = y0 - 7.5; m.box((cx, y, 0), (13, 9, .45), 'Concrete'); m.box((cx, y, .45), (7.4, 3.4, 4.3), 'SteelGrey'); m.box((cx, y, 4.75), (7.8, 3.8, .2), 'SteelGrey')
        for i in range(11 if m.lod == 0 else 4): m.box((cx - 3.2 + i * (.64 if m.lod == 0 else 2.1), y - 2.5, 1), (.14 if m.lod == 0 else 1.5, 1.5, 3.3), 'SteelGrey')
        if m.lod == 0:
            for i in (-2, 0, 2): m.cyl((cx + i, y - 4.0, 2.6), (cx + i, y - 3.3, 2.6), .7, .7, 'SteelGrey', 18)
        m.cyl((cx - 3.2, y + .6, 6.2), (cx + 1.6, y + .6, 6.2), .6, .6, 'SteelGrey', 16)
        for i in (-2, 0, 2): insul(m, (cx + i, y - .8, 4.95), 2.2, .24)
        for s in (-1, 1): m.box((cx + s * 7, y, 0), (.45, 9.6, 6.6), 'Concrete')
        for i in (-1.3, 0, 1.3): m.pipe([(cx + 3 + i * .6, y + 1.2, 4.9), (cx + 3 + i * .6, y + 1.2, 7.4), (cx + 3 + i * .6, y0, 7.4)], .32, 'Insulation', 12)
        m.sign(1, (cx - 7, y - 4.84, 3), 1.6, 's')
    for z, r, mt in ((9.9, .28, 'Insulation'), (10.6, .2, 'SteelGreen'), (11.2, .2, 'SteelRed')): m.pipe([(x0 + 6, y0 - .1, z), (x0 + 6, y0 - 1.1, z), (x1 - 16, y0 - 1.1, z), (x1 - 16, y0 - .1, z)], r, mt, 10)
    # outside: wall lamps, cable trays, downpipes
    for x in np.linspace(x0 + 8, x1 - 8, 7):
        m.box((x + 4, y0 - .6, 3.4), (.5, .5, .25), 'LampGlass', bottom=True); m.cyl((x, y0 - .75, 0), (x, y0 - .75, H), .09, .09, 'SteelGrey', 8, caps='none')
    m.pipe([(x0 - .2, y0 + 1.2, 8.2), (x0 - 4, y0 + 1.2, 8.2), (x0 - 4, y0 - 4, 8.2)], .62, 'Insulation', 20); m.pipe([(x0 - .2, y0 + 2.8, 8.2), (x0 - 5.6, y0 + 2.8, 8.2), (x0 - 5.6, y0 - 4, 8.2)], .62, 'Insulation', 20)
    m.anchor('ANCHOR_Objective_ControlRoom', (cx + .2, cy, .3)); m.anchor('ANCHOR_Objective_Hall', (x0 + 5, 0, .1))

def Deaerator(m):
    W, D, H = 84, 13, 35
    m.box((0, 0, 0), (W, D, 8), 'Concrete', skip='t'); m.box((0, 0, 8), (W, D, H - 8), 'CladdingLight', top='Concrete'); m.box((0, 0, H - 4), (W + .4, D + .4, 3.2), 'CladdingBlue', bottom=True)
    m.box((0, -D / 2, 25.3), (W - 6, .4, 4), 'Windows')
    for x in (-24, 4):
        m.cyl((x - 10, 0, H + 3.4), (x + 10, 0, H + 3.4), 2, 2, 'Insulation', 28); m.cyl((x, 0, H + 5), (x, 0, H + 8), 1.2, 1.2, 'Insulation', 20)
        for s in (-7, 0, 7): m.box((x + s, 0, H), (.6, 3, 2), 'Concrete')
    m.pipe([(20, 0, H), (20, 0, H + 2), (34, 0, H + 2), (34, 4, H + 2)], .5, 'Insulation', 12)
    m.railing([(-W / 2 + .3, -D / 2 + .3, H), (W / 2 - .3, -D / 2 + .3, H)], step=3)

def Precipitators(m):
    """electrostatic filters, fans and ducts up to both stacks"""
    for cx in (-24, 0, 24):
        W, D = 18, 22; z0, z1 = 11, 27
        m.box((cx, 0, z0), (W, D, z1 - z0), 'CladdingLight', top='SteelGrey', bottom=True); m.box((cx, 0, z1 - 2.4), (W + .3, D + .3, 1.5), 'CladdingDark', bottom=True)
        for x in (-W / 2 + .5, 0, W / 2 - .5):
            for y in (-D / 2 + .5, 0, D / 2 - .5): m.beam((cx + x, y, 0), (cx + x, y, z0), .5, .5, 'SteelGrey', caps=False)
        if m.lod < 2:
            for x in np.arange(-W / 2, W / 2 + .1, 2.25):
                for s in (-1, 1): m.box((cx + x, s * (D / 2 + .1), z0), (.2, .25, z1 - z0 - 2.4), 'SteelGrey')
            for y in np.arange(-D / 2, D / 2 + .1, 2.75):
                for s in (-1, 1): m.box((cx + s * (W / 2 + .1), y, z0), (.25, .2, z1 - z0 - 2.4), 'SteelGrey')
        for x in (-4.5, 4.5):  # hoppers
            for y in (-7.3, 0, 7.3):
                a, b = 4.4, 3.6; T = [(cx + x - a, y - b, z0), (cx + x + a, y - b, z0), (cx + x + a, y + b, z0), (cx + x - a, y + b, z0)]; B = [(cx + x - .4, y - .4, 4.6), (cx + x + .4, y - .4, 4.6), (cx + x + .4, y + .4, 4.6), (cx + x - .4, y + .4, 4.6)]
                for i in range(4): m.quad(B[i], B[(i + 1) % 4], T[(i + 1) % 4], T[i], 'Insulation')
                if m.lod < 2: m.cyl((cx + x, y, 2.5), (cx + x, y, 4.7), .3, .3, 'SteelGrey', 10)
        if m.lod == 0:
            for y in (-7, 0, 7):
                for x in (-5, 5): m.box((cx + x, y, z1), (2, 2.4, 1.6), 'SteelGreen'); m.cyl((cx + x, y, z1 + 1.6), (cx + x, y, z1 + 2.5), .25, .25, 'Ceramic', 10)
            m.railing([(cx - W / 2, -D / 2, z1), (cx + W / 2, -D / 2, z1), (cx + W / 2, D / 2, z1), (cx - W / 2, D / 2, z1)], closed=True)
        # inlet cone from the boiler house side, outlet cone north
        for s, zz in ((-1, 17.5), (1, 17)):
            y = s * D / 2; a, b = 7.5, 6; T = [(cx - a, y, zz - b), (cx + a, y, zz - b), (cx + a, y, zz + b), (cx - a, y, zz + b)]; Y = y + s * 5; B = [(cx - 2.6, Y, zz - 2.6), (cx + 2.6, Y, zz - 2.6), (cx + 2.6, Y, zz + 2.6), (cx - 2.6, Y, zz + 2.6)]
            for i in range(4):
                q = (B[i], B[(i + 1) % 4], T[(i + 1) % 4], T[i]); m.quad(*(q if s > 0 else q[::-1]), 'Insulation')
        m.box((cx, 21, 0), (5, 6, 1), 'Concrete'); m.cyl((cx - 2.2, 21, 4), (cx + 2.2, 21, 4), 3, 3, 'SteelGreen', 28); m.cyl((cx - 2.5, 21, 4), (cx - 2.2, 21, 4), 1.1, 1.3, 'SteelGrey', 24); m.box((cx + 4.5, 21, 1), (3.4, 2.4, 2.4), 'SteelGrey'); m.beam((cx, 16, 17), (cx, 21, 17), 5.2, 5.2, 'Insulation'); m.beam((cx, 21, 19.6), (cx, 21, 6), 4, 4, 'Insulation')
        m.beam((cx, 21, 4), (cx, 27, 9), 3.4, 3.4, 'Insulation', caps=False)
    # collector duct
    m.beam((-46, 29, 9.5), (46, 29, 9.5), 4.6, 4.6, 'Insulation')
    for x in np.arange(-44, 45, 8.):
        if m.lod < 2: m.beam((x, 29, 0), (x, 29, 7.2), .45, .45, 'SteelGrey', caps=False); m.box((x, 29, 7.05), (.25, 5, 4.95), 'SteelGrey', bottom=True)
    for x, L in ((-38, 20), (40, 21)): m.beam((x, 29, 9.5), (x, 29 + L, 9.5), 4.6, 4.6, 'Insulation')
    m.stairs(-34, 0, 0, 27, dx=-1)

def Absorber(m):
    """wet flue-gas scrubber with its own steel stack: the wettest, whitest plume"""
    m.cyl((0, 0, 0), (0, 0, 1), 9, 9, 'Concrete', 40); m.cyl((0, 0, 1), (0, 0, 30), 7, 7, 'Insulation', 48); m.cyl((0, 0, 30), (0, 0, 36), 7, 2.6, 'Insulation', 48, caps='none')
    m.cyl((0, 0, 36), (0, 0, 92), 2.6, 2.3, 'SteelGrey', 32, caps='none'); m.revolve((0, 0, 0), [(2.3, 92), (2.1, 92), (2.1, 86)], 'ConcreteDark', 32); m.disc((0, 0, 86), 2.1, 'Void', 24)
    if m.lod < 2:
        for z in (8, 15, 22, 29): m.revolve((0, 0, 0), [(7, z - .15), (8.3, z - .15), (8.3, z), (7, z)], 'SteelGrey', 40); m.ringrail((0, 0, z), 8.2, n=24)
        for z in (52, 72, 90):
            m.revolve((0, 0, 0), [(2.2, z - .15), (3.8, z - .15), (3.8, z), (2.2, z)], 'SteelGrey', 28); m.ringrail((0, 0, z), 3.7, n=14)
        for z in np.arange(40, 91, 5.): m.cyl((0, 0, z), (0, 0, z + .25), 2.72 - .3 * (z - 36) / 56, 2.72 - .3 * (z - 36) / 56, 'SteelGrey', 28)
    for z, g in ((52, 0), (72, 1), (90, 2)):
        for j, a in enumerate((.6, .6 + PI)): m.beacon((math.cos(a) * 3.4, math.sin(a) * 3.4, z + (1.1 if m.lod == 0 else 0)), 'Flash' if g == 2 else 'Steady', g * 2 + j)
    m.ladder(lambda z: 7 if z < 30 else 2.6 - .3 * max(0, z - 36) / 56, 1.5, 29, -1.9); m.ladder(lambda z: 2.6 - .3 * (z - 36) / 56, 37, 90, -1.9)
    for i, a in enumerate((2.4, 2.9, 3.4)):
        c, s = math.cos(a), math.sin(a); m.pipe([(c * 13, s * 13, .8), (c * 9.4, s * 9.4, .8), (c * 9.4, s * 9.4, 20 + i * 3), (c * 6.8, s * 6.8, 20 + i * 3)], .5, 'SteelGreen', 14)
    m.box((16, 0, 0), (12, 14, 10), 'CladdingLight', top='Concrete'); m.box((16, -7.05, 2), (8, .2, 4), 'Windows'); m.beam((-11, -14, 12), (-5, -3, 12), 4, 4, 'Insulation')
    for s in (12, 15): m.cyl((-4 + s * .0 - s, 12, 0), (-s - 4, 12, 9), 1.9, 1.9, 'SteelGrey', 24)
    m.anchor('ANCHOR_Steam_Absorber', (0, 0, 92.2))

def HeatTank(m):
    """district-heat accumulator"""
    R, H = 14, 44; m.cyl((0, 0, -.3), (0, 0, .6), R + 1, R + 1, 'Concrete', 64); m.cyl((0, 0, .6), (0, 0, H), R, R, 'CladdingLight', 72, caps='none'); m.cyl((0, 0, H - 9), (0, 0, H - 3), R + .06, R + .06, 'CladdingBlue', 72, caps='none')
    m.revolve((0, 0, 0), [(R + .15, H - .4), (R + .15, H), (R * .5, H + 2.2), (1.2, H + 2.9)], 'Insulation', 72); m.cyl((0, 0, H + 2.7), (0, 0, H + 4), 1.3, 1.3, 'Insulation', 20)
    if m.lod < 2:
        n = 150 if m.lod == 0 else 40; a0 = -2.6; turns = 1.15; prev = None
        for i in range(n + 1):
            t = i / n; a = a0 + turns * 2 * PI * t; z = .6 + (H - .6) * t; d = np.array((math.cos(a), math.sin(a), 0)); q = d * (R + .75) + (0, 0, z)
            if prev is not None:
                m.beam(prev + (0, 0, -.1), q + (0, 0, -.1), 1.15, .07, 'SteelGrey', caps=False)
                if m.lod == 0:
                    e = d * .58; p = prev_d * .58
                    for hh in (1.1, .6): m.beam(prev + p + (0, 0, hh), q + e + (0, 0, hh), .05, .05, 'SteelYellow', caps=False)
                    if i % 2 == 0: m.beam(q + e, q + e + (0, 0, 1.1), .05, .05, 'SteelYellow', caps=False)
            prev, prev_d = q, d
        m.ringrail((0, 0, H), R - .1, n=40)
    for i, a in enumerate(np.linspace(0, 2 * PI, 4, endpoint=False) + .8): m.beacon((math.cos(a) * (R - .5), math.sin(a) * (R - .5), H + .2), 'Steady', i)
    m.pipe([(R - .3, -4, 2.6), (R + 6, -4, 2.6), (R + 6, -16, 2.6)], .7, 'Insulation', 16); m.pipe([(R - .3, -1.6, 2.6), (R + 8.4, -1.6, 2.6), (R + 8.4, -16, 2.6)], .7, 'Insulation', 16); m.box((R + 7, -19, 0), (11, 8, 6), 'Brick', top='Concrete'); m.box((R + 7, -23.05, 2), (6, .2, 2), 'Windows')
    for k, off in enumerate((0, 1.8)):
        m.pipe([(R + 12.3, -18 - off, 4), (R + 16 + off, -18 - off, 4), (R + 16 + off, -18 - off, 7), (R + 16 + off, -30 - off, 7), (54, -30 - off, 7)], .6, 'Insulation', 18)
    for x in (36.5, 43.5):
        for y in (-33.6, -28.2): m.beam((x, y, 0), (x, y, 6.3), .3, .3, 'SteelGrey')
        m.beam((x, -33.9, 6.25), (x, -27.9, 6.25), .3, .3, 'SteelGrey')

def Conveyor(m):
    """coal galleries: yard transfer tower (0,0) up to the bunker bay at (dx,dy,dz)"""
    m.box((0, 0, 0), (9, 9, 20), 'CladdingLight', top='Concrete'); m.box((0, 0, 17), (9.3, 9.3, 2), 'CladdingBlue', bottom=True); m.box((0, -4.55, 4), (6, .2, 9), 'Windows')
    def gal(a, b, n):
        a, b = np.array(a, float), np.array(b, float); up = np.array((0, 0, 1.)); m.beam(a, b, 4.2, 3.4, 'CladdingLight'); m.beam(a + up * 1.75, b + up * 1.75, 4.6, .25, 'CladdingDark'); m.beam(a - up * 1.9, b - up * 1.9, 3.6, .5, 'SteelGrey')
        d = (b - a) / np.linalg.norm(b - a); sd = np.cross(d, up); sd /= np.linalg.norm(sd)
        if m.lod < 2:
            for s in (-1, 1): m.beam(a + sd * s * 2.11 + up * .5, b + sd * s * 2.11 + up * .5, .1, 1.0, 'Windows', caps=False)
        for i in range(1, n + 1):
            p = a + (b - a) * i / (n + 1)
            for s in (-1, 1):
                f = p + sd * s * 1.6 - up * 2; g = np.array((p[0] + sd[0] * s * 3.4, p[1] + sd[1] * s * 3.4, 0)); m.beam(g, f, .5, .5, 'SteelGrey', caps=False)
            if m.lod < 2:
                hz = p[2] - 2; k = max(1, int(hz / 7))
                for j in range(k):
                    w = lambda t: 3.4 + (1.6 - 3.4) * t; t0, t1 = j / k, (j + 1) / k
                    A = lambda s, t: np.array((p[0] + sd[0] * s * w(t), p[1] + sd[1] * s * w(t), hz * t)); m.beam(A(-1, t0), A(1, t1), .22, .22, 'SteelGrey', caps=False); m.beam(A(1, t0), A(-1, t1), .22, .22, 'SteelGrey', caps=False); m.beam(A(-1, t1), A(1, t1), .25, .25, 'SteelGrey', caps=False)
                m.box((g[0], g[1], 0), (1.6, 1.6, .5), 'Concrete')
    gal((4.5, -2, 15), (88, -36, 53), 5); gal((-52, 30, 6.4), (-3.5, 3.5, 14), 1); m.box((-54, 31, 0), (8, 7, 8.8), 'Concrete'); m.box((92, -38, 48), (12, 10, 11), 'CladdingDark', top='Concrete', bottom=True)
    m.beacon((0, 0, 20), 'Steady', 0)

def CoalYard(m):
    """heaps + bridge reclaimer"""
    def heap(cx, cy, L, W, H, seed):
        n = (70, 34, 14)[m.lod]; k = (34, 18, 8)[m.lod]; r = rng(seed); ph = r.random(12) * 6.28; X = np.linspace(-L / 2, L / 2, n); Y = np.linspace(-W / 2, W / 2, k); V = []; UV = []
        for y in Y:
            for x in X:
                e = max(abs(x) - (L / 2 - W / 2), 0); d = math.hypot(e, y) / (W / 2); wob = sum(math.sin((x * .11 + y * .07) * (i + 1) + ph[i]) / (i + 2) for i in range(5)) * .5; z = H * max(0, min(1.0 - d, .82 + .05 * wob)) * (1 + .10 * wob) - .05
                V.append((cx + x, cy + y, max(z, -.05))); UV.append(((cx + x) / 4, (cy + y) / 4))
        m.add(V, [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(k - 1) for i in range(n - 1)], UV, 'Coal')
    heap(0, 20, 104, 30, 11, 1); heap(-6, -12, 92, 27, 9, 2)
    for y in (2, 38): m.box((0, y, 0), (108, 1.4, .5), 'Concrete'); m.beam((-54, y, .6), (54, y, .6), .12, .2, 'SteelGrey')
    x = 12
    for s, y in ((-1, 2), (1, 38)):
        for dx in (-3.5, 3.5): m.beam((x + dx, y, .8), (x + dx * .5, y, 16), .7, .7, 'SteelYellow', caps=False)
        m.box((x, y, .6), (9, 1.3, 1), 'SteelYellow')
    for dx in (-1.9, 1.9):
        m.beam((x + dx, -2, 16), (x + dx, 46, 16), .5, .8, 'SteelYellow'); m.beam((x + dx, -2, 19.5), (x + dx, 46, 19.5), .4, .4, 'SteelYellow')
        if m.lod < 2:
            q = np.linspace(-2, 46, 17 if m.lod == 0 else 9)
            for i in range(len(q) - 1): m.beam((x + dx, q[i], 16 if i % 2 else 19.5), (x + dx, q[i + 1], 19.5 if i % 2 else 16), .22, .22, 'SteelYellow', caps=False)
    m.box((x, 24, 12.6), (4.4, 4, 3.2), 'SteelRed', bottom=True); m.box((x, 21.95, 13.4), (3.6, .15, 1.6), 'Windows'); m.beacon((x, 2, 19.8), 'Steady', 0)

def Switchyard(m):
    W, D = 74, 50; m.box((0, 0, -.1), (W, D, .22), 'Gravel')
    for cx in (-22, 0, 22):  # transformers
        m.box((cx, 14, 0), (13, 9, .6), 'Concrete'); m.box((cx, 14, .6), (7, 3.6, 4.4), 'SteelGrey'); m.box((cx, 14, 5), (7.4, 4, .25), 'SteelGrey')
        for s in (-1, 1):
            for i in range(10 if m.lod == 0 else 3): m.box((cx - 2.9 + i * (.64 if m.lod == 0 else 2.9), 14 + s * 2.6, 1.2), (.14 if m.lod == 0 else 1.6, 1.5, 3.2), 'SteelGrey')
        m.cyl((cx - 3, 14, 6.6), (cx + 1.8, 14, 6.6), .65, .65, 'SteelGrey', 16); m.beam((cx - 2, 14, 5.2), (cx - 2, 14, 6), .2, .2, 'SteelGrey')
        for i in (-2, 0, 2): insul(m, (cx + i, 12.8, 5.2), 2.4, .24); m.beam((cx + i, 12.8, 7.6), (cx + i, 4, 10), .05, .05, 'SteelGrey', caps=False)
        for s in (-1, 1): m.box((cx + s * 7, 14, 0), (.4, 10, 6.5), 'Concrete')
    for y in (4, -14):
        for x in (-30, -10, 10, 30): m.lattice((x, y, 0), 1.3, .7, 12, bays=8, t=.12)
        m.beam((-31, y, 11.6), (31, y, 11.6), .7, .7, 'SteelGrey')
    for cx in (-20, 0, 20):
        for i in (-3, 0, 3):
            m.beam((cx + i, 4, 10), (cx + i, -14, 10), .05, .05, 'SteelGrey', caps=False)
            for y in (-1, -6): m.cyl((cx + i, y, 0), (cx + i, y, 2.6), .14, .14, 'SteelGrey', 8); insul(m, (cx + i, y, 2.6), 2, .2); m.beam((cx + i, y, 4.6), (cx + i, y, 10), .04, .04, 'SteelGrey', caps=False)
            m.cyl((cx + i, 4, 10.0), (cx + i, 4, 11.3), .13, .13, 'Ceramic', 8); m.cyl((cx + i, -14, 10.0), (cx + i, -14, 11.3), .13, .13, 'Ceramic', 8)
    m.box((30, -19, 0), (11, 8, 4.5), 'Brick', top='Concrete'); m.box((30, -23.05, .1), (1.3, .15, 2.3), 'SteelGreen'); m.sign(1, (27, -23.1, 2.2), 1.8, 's'); m.box((24.4, -19, 0), (.9, 3, 2.1), 'SteelGrey')
    fence(m, [(-W / 2, -D / 2), (W / 2, -D / 2), (W / 2, D / 2), (-W / 2, D / 2)], closed=True, h=2.3, gap=((-4, -D / 2), (4, -D / 2)))
    for x in (-20, 14): m.sign(1, (x, -D / 2 - .06, 1.5), 1.2, 's')
    m.anchor('ANCHOR_Objective_Switchyard', (22.8, -19, .1))

def insul(m, p, h, r):
    x, y, z = p; m.cyl((x, y, z), (x, y, z + h), r * .5, r * .4, 'Ceramic', 10)
    if m.lod == 0:
        for i in range(7): q = z + h * (i + .7) / 8; m.cyl((x, y, q), (x, y, q + .06), r, r * .85, 'Ceramic', 12)

def fence(m, pts, closed=False, h=2.6, step=3.0, gap=None, concrete=False):
    P = [np.array((*p, 0.), float) for p in pts]; P = P + [P[0]] if closed else P
    for a, b in zip(P[:-1], P[1:]):
        L = np.linalg.norm(b - a); d = (b - a) / L; n = max(1, int(round(L / step)))
        def blocked(q): return gap is not None and min(gap[0][0], gap[1][0]) - .1 < q[0] < max(gap[0][0], gap[1][0]) + .1 and abs(q[1] - gap[0][1]) < .3
        for i in range(n):
            p, q = a + (b - a) * i / n, a + (b - a) * (i + 1) / n
            if blocked((p + q) / 2): continue
            if concrete:
                m.beam(p + (0, 0, h / 2), q + (0, 0, h / 2), .1, h, 'Concrete', caps=False)
                if m.lod < 2: m.box((p[0], p[1], 0), (.24, .24, h + .15), 'Concrete')
                if m.lod == 0:
                    m.beam(p, p + (0, 0, h + .7), .05, .05, 'SteelGrey')
                    for hh in (h + .3, h + .5, h + .7): m.beam(p + (0, 0, hh), q + (0, 0, hh), .015, .015, 'SteelGrey', caps=False)
            else:
                if m.lod < 2: m.beam(p, p + (0, 0, h), .07, .07, 'SteelGrey')
                if m.lod == 0:
                    for hh in (.1, h * .5, h): m.beam(p + (0, 0, hh), q + (0, 0, hh), .04, .04, 'SteelGrey', caps=False)
                    for j in range(1, 20): w = p + (q - p) * j / 20; m.beam(w + (0, 0, .1), w + (0, 0, h), .018, .018, 'SteelGrey', caps=False)

def PipeBridge(m):
    """2 x DN800 district-heating mains on supports, expansion loop, two steaming flanges at walk height"""
    for k, y in enumerate((0, 2.2)):
        if k == 0: pts = [(0, 5, 8.2), (0, 0, 8.2), (-14, 0, 8.2), (-14, 0, 2.2), (-34, 0, 2.2), (-34, 0, 7.4), (-46, 0, 7.4), (-46, 0, 2.2), (-118, 0, 2.2), (-118, 0, -1)]
        else: pts = [(-1.6, 5, 8.2), (-1.6, 2.2, 8.2), (-14, 2.2, 8.2), (-14, 2.2, 2.2), (-34, 2.2, 2.2), (-34, 2.2, 7.4), (-46, 2.2, 7.4), (-46, 2.2, 2.2), (-114, 2.2, 2.2), (-114, 2.2, -1)]
        m.pipe(pts, .62, 'Insulation', 20)
    for x in list(range(-18, -33, -7)) + list(range(-50, -113, -7)):
        m.box((x, 1.1, 0), (.7, 4, .5), 'Concrete')
        if m.lod < 2:
            for y in (-.9, 3.1): m.beam((x, y, .5), (x, y, 1.5), .2, .2, 'SteelGrey', caps=False)
            m.beam((x, -1.1, 1.45), (x, 3.3, 1.45), .25, .2, 'SteelGrey')
    for y in (-1.4, 3.6): m.beam((-7.2, y, 0), (-7.2, y, 7.4), .3, .3, 'SteelGrey')
    m.beam((-7.2, -1.6, 7.4), (-7.2, 3.8, 7.4), .3, .3, 'SteelGrey')
    for x in (-35.2, -44.8):
        for y in (-1.4, 3.6): m.beam((x, y, 0), (x, y, 6.6), .3, .3, 'SteelGrey')
        m.beam((x, -1.6, 6.6), (x, 3.8, 6.6), .3, .3, 'SteelGrey')
    for i, x in enumerate((-22, -74)):  # leaking valves
        m.cyl((x - .35, 0, 2.2), (x + .35, 0, 2.2), .85, .85, 'SteelRed', 20); m.cyl((x, 0, 3), (x, 0, 3.9), .1, .1, 'SteelGrey', 8); m.cyl((x, 0, 3.9), (x, 0, 3.97), .45, .45, 'SteelRed', 16)
        m.sign(6, (x + 2.4, -1.5, 1.2), 1.3, 's'); m.beam((x + 2.4, -1.46, 0), (x + 2.4, -1.46, 1.6), .06, .06, 'SteelGrey')
        m.anchor(f'ANCHOR_Steam_Leak{i}', (x, -.5, 2.0)); m.anchor(f'ANCHOR_Objective_Valve{i}', (x, -2.4, .1))

def Admin(m):
    W, D, H = 46, 15, 13
    m.box((0, 0, 0), (W, D, H), 'Brick', top='Concrete'); m.box((0, 0, 0), (W + .3, D + .3, .9), 'Concrete')
    for (x, y, a, b) in ((0, -D / 2, W + .6, .5), (0, D / 2, W + .6, .5), (-W / 2, 0, .5, D + .6), (W / 2, 0, .5, D + .6)): m.box((x, y, H - .1), (a, b, .8), 'Concrete')
    for z in (1.9, 5.7, 9.5):
        for x in np.arange(-20, 20.1, 4):
            if z < 2 and x == 0: continue
            for s in (-1, 1):
                m.box((x, s * (D / 2 + .02), z), (2.6, .12, 2), 'Windows')
                if m.lod < 2: m.box((x, s * (D / 2 + .1), z - .18), (2.9, .4, .18), 'Concrete'); m.box((x, s * (D / 2 + .06), z + 2), (3, .2, .3), 'Concrete')
    m.box((0, -D / 2 - 1.4, 3), (6, 3, .3), 'Concrete', bottom=True); m.box((0, -D / 2 - .1, 0), (2.6, .2, 2.7), 'SteelGreen')
    for s in (-2.6, 2.6): m.cyl((s, -D / 2 - 2.6, 0), (s, -D / 2 - 2.6, 3), .18, .18, 'SteelGrey', 12)
    m.sign(4, (0, -D / 2 - .2, 4.2), 5.2, 's', h=1.3)
    for x in (-15, 12): m.box((x, 2, H), (4, 3, 2), 'CladdingDark')
    m.cyl((18, 3, H), (18, 3, H + 9), .08, .05, 'SteelGrey', 8)

def Silos(m):
    for i, (x, y) in enumerate(((0, 0), (11, 0), (22, 0))):
        m.cyl((x, y, 9), (x, y, 28), 4.6, 4.6, 'Concrete' if i < 2 else 'Insulation', 40); m.cyl((x, y, 4), (x, y, 9), .8, 4.6, 'SteelGrey', 32, caps='none'); m.cyl((x, y, 28), (x, y, 29.5), 4.6, 1, 'SteelGrey', 32, caps='none')
        for a in np.linspace(0, 2 * PI, 8, endpoint=False): m.beam((x + 4.2 * math.cos(a), y + 4.2 * math.sin(a), 0), (x + 4.2 * math.cos(a), y + 4.2 * math.sin(a), 9), .5, .5, 'Concrete', caps=False)
        m.ringrail((x, y, 28), 4.5, n=18)
    m.beam((-4, 0, 31), (26, 0, 31), 2.2, 2.2, 'CladdingLight'); m.beam((0, 0, 29), (0, 0, 30), .6, .6, 'SteelGrey'); m.stairs(-5.2, 0, 0, 29, dx=-1)

def Pylon(m):
    m.lattice((0, 0, 0), 7, 1.8, 30, bays=9, t=.24); m.lattice((0, 0, 30), 1.8, .9, 14, bays=6, t=.16)
    for z, w in ((31, 8), (36.5, 10.5), (42, 7)):
        for s in (-1, 1):
            for y in (-.7, .7): m.beam((0, y, z), (s * w, 0, z + .3), .14, .14, 'SteelGrey', caps=False)
            m.beam((0, 0, z + 1.8), (s * w, 0, z + .3), .12, .12, 'SteelGrey', caps=False); m.cyl((s * w, 0, z - 1.8), (s * w, 0, z + .2), .12, .12, 'Ceramic', 8)
    m.beacon((0, 0, 44), 'Steady', 0)

def LampPost(m):
    m.cyl((0, 0, 0), (0, 0, .5), .22, .18, 'Concrete', 10); m.cyl((0, 0, .5), (0, 0, 9), .1, .06, 'SteelGrey', 10); m.pipe([(0, 0, 8.9), (0, 0, 9.5), (0, -1.6, 9.7)], .05, 'SteelGrey', 8); m.box((0, -2, 9.58), (.32, .95, .14), 'SteelGrey', bottom=True); m.box((0, -2, 9.53), (.26, .8, .05), 'LampGlass', bottom=True); m.anchor('ANCHOR_Lamp_00', (0, -2, 9.4))

def Site(m):
    """asphalt, kerbs, gate, perimeter wall. Origin = plant origin"""
    X0, X1, Y0, Y1 = -215, 205, -150, 165
    R = [((-66.5, -150), (-57.5, 62)), ((-176, -101), (199, -92)), ((-176.5, -92), (-167.5, 62)), ((66, -92), (75, 158)), ((-176, 62), (66, 70)), ((-57.5, -74), (66, -69.5))]
    if m.lod == 0:
        for y in np.arange(-148, 58, 6.): m.quad((-62.08, y, .075), (-61.92, y, .075), (-61.92, y + 3, .075), (-62.08, y + 3, .075), 'RoadPaint')
        for x in np.arange(-170, 196, 6.): m.quad((x, -96.58, .075), (x + 3, -96.58, .075), (x + 3, -96.42, .075), (x, -96.42, .075), 'RoadPaint')
        for (a, b) in R[:4]:
            if b[0] - a[0] > b[1] - a[1]:
                for y in (a[1] - .1, b[1] + .1): m.beam((a[0], y, .08), (b[0], y, .08), .2, .22, 'Concrete')
    fence(m, [(-68, Y0), (X0, Y0), (X0, Y1), (X1, Y1), (X1, Y0), (-56, Y0)], concrete=True, h=2.5)
    for x in (-67.6, -56.4): m.box((x, Y0, 0), (.8, .8, 3.4), 'Brick', top='Concrete')
    for s in (-1, 1):  # open gate leaves
        x = -62 + s * 5.2; yy = Y0 + .4
        for h in (.3, 1.3, 2.3): m.beam((x, yy, h), (x, yy + 5.2, h), .08, .08, 'SteelGreen')
        if m.lod < 2:
            for j in range(27): m.beam((x, yy + j * .2, .3), (x, yy + j * .2, 2.3), .03, .03, 'SteelGreen', caps=False)
    m.box((-51, Y0 + 7, 0), (6, 5, 3.2), 'Brick', top='Concrete'); m.box((-51, Y0 + 7, 3.2), (7.4, 6.4, .25), 'Concrete', bottom=True); m.box((-54.05, Y0 + 7, 1.2), (.15, 3, 1.5), 'Windows'); m.box((-51, Y0 + 4.45, 1.2), (4, .15, 1.5), 'Windows')
    m.sign(5, (-53.6, Y0 - .2, 1.6), 2.4, 's'); m.sign(0, (-73, Y0 - .16, 1.5), 1.8, 's'); m.sign(0, (-30, Y0 - .16, 1.5), 1.8, 's'); m.sign(0, (40, Y0 - .16, 1.5), 1.8, 's'); m.sign(4, (-82, Y0 - .16, 1.5), 4.4, 's')
    m.cyl((-56.9, Y0 + 9, 0), (-56.9, Y0 + 9, 1.1), .18, .18, 'SteelYellow', 12); m.beam((-57, Y0 + 9, 1), (-57.9, Y0 + 9, 5.0), .1, .12, 'SteelRed')
    for x in (-40, -20, 0, 20, 40): m.box((x, -79, 0), (2.4, .3, .8), 'Concrete')  # jersey barriers
    for (x, y, k) in ((-44, -86, 3), (-38, -87, 2), (52, -84, 4)):
        for i in range(k): m.box((x + i * 1.5, y, .05), (1.3, 1.1, 1.15), 'SteelGreen' if i % 2 else 'SteelGrey')
    for x, y in ((34, -82), (-20, -84)):  # containers as cover
        m.box((x, y, .15), (12.2, 2.44, 2.6), 'SteelRed' if x > 0 else 'CladdingBlue')
    m.anchor('ANCHOR_Objective_Gate', (-62, Y0 + 3, .1)); m.anchor('ANCHOR_Objective_Exit', (-62, Y0 + 2, .1)); m.anchor('ANCHOR_Spawn', (-62, Y0 - 22, .1))

GX, GY, GS = -215, -150, 42
def ground_tile(m, i, j):
    """one 42 m ground tile, so every lamp only touches a few renderers"""
    a0, b0, a1, b1 = GX + i * GS, GY + j * GS, min(GX + (i + 1) * GS, 205), min(GY + (j + 1) * GS, 165)
    def rect(q, z, mat):
        x0, y0, x1, y1 = max(q[0], a0), max(q[1], b0), min(q[2], a1), min(q[3], b1)
        if x1 - x0 > .01 and y1 - y0 > .01: m.quad((x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z), mat)
    rect((GX, GY, 205, 165), .02, 'Gravel')
    for q in ((-66.5, -150, -57.5, -101), (-176, -101, 199, -92), (-66.5, -92, -57.5, 62), (-176.5, -92, -167.5, 62), (66, -92, 75, 62), (-176.5, 62, 75, 70), (66, 70, 75, 158), (-57.5, -74, 66, -69.5)): rect(q, .06, 'Asphalt')
    rect((-50, -92, 66, -74), .05, 'Concrete')
GROUND = [(i, j) for j in range(8) for i in range(10)]

def TreeBelts(m): _land(m, False)
def Surroundings(m): _land(m, True)
def _land(m, ground):
    """winter fields, access road, leafless tree belts"""
    S = 5000; n = (64, 32, 16)[m.lod]; g = np.linspace(-S, S, n + 1); V = []; UV = []
    def hgt(x, y): d = max(abs(x + 5) - 260, abs(y - 5) - 215, 0); k = min(max(d - 260, 0) / 600, 1) ** 2; return -.02 + k * (9 * math.sin(x * .0031 + 1) * math.cos(y * .0027) + 5 * math.sin(x * .0073 + y * .005))
    g = np.sign(g) * (np.abs(g) / S) ** 1.9 * S
    for y in (g if ground else ()):
        for x in g: V.append((x, y, hgt(x, y))); UV.append((x / 12, y / 12))
    if ground:
        m.add(V, [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(n) for i in range(n)], UV, 'Grass')
        m.quad((-66.5, -460, .05), (-57.5, -460, .05), (-57.5, -150, .05), (-66.5, -150, .05), 'Asphalt'); m.quad((-900, -469, .06), (900, -469, .06), (900, -460, .06), (-900, -460, .06), 'Asphalt'); return
    r = rng(77); T = []
    def belt(x0, y0, x1, y1, w, k):
        for _ in range(k): t = r.random(); T.append((x0 + (x1 - x0) * t + r.normal(0, w), y0 + (y1 - y0) * t + r.normal(0, w)))
    belt(-240, 192, 230, 192, 7, 70); belt(-245, -140, -245, 170, 7, 46); belt(232, -140, 232, 170, 7, 46); belt(-230, -172, -85, -172, 4, 16); belt(-35, -172, 215, -172, 4, 26)
    belt(-900, 520, 900, 560, 30, 120); belt(-620, -300, -560, 500, 25, 60); belt(600, -320, 640, 520, 25, 60); belt(-1000, 900, 1000, 950, 50, 90)
    for i, (x, y) in enumerate(T):
        if abs(x + 62) < 12 and y < -100: continue
        h = r.uniform(11, 21); w = h; k = int(r.integers(16)); z = hgt(x, y) - .2; u0, v0 = (k % 4) * .25, 1 - (k // 4 + 1) * .25; a0 = r.random() * PI
        for a in ((a0, a0 + PI / 2) if m.lod < 2 else (a0,)):
            c, s = math.cos(a) * w / 2, math.sin(a) * w / 2
            m.add([(x - c, y - s, z), (x + c, y + s, z), (x + c, y + s, z + h), (x - c, y - s, z + h)], [(0, 1, 2, 3), (3, 2, 1, 0)], [(u0, v0 + .001), (u0 + .25, v0 + .001), (u0 + .25, v0 + .25), (u0, v0 + .25)], 'Trees')

MODULES = dict(Chimney_A=Chimney_A, Chimney_B=Chimney_B, CoolingTower=CoolingTower, BoilerHouse=BoilerHouse, TurbineHall=TurbineHall, Deaerator=Deaerator, Precipitators=Precipitators, Absorber=Absorber,
               HeatTank=HeatTank, Conveyor=Conveyor, CoalYard=CoalYard, Switchyard=Switchyard, PipeBridge=PipeBridge, Admin=Admin, Silos=Silos, Pylon=Pylon, LampPost=LampPost, Site=Site, Surroundings=Surroundings, TreeBelts=TreeBelts)
LAYOUT = [('BoilerHouse', 0, 0), ('Deaerator', 0, -29), ('TurbineHall', 0, -53), ('Precipitators', 0, 42), ('Chimney_A', -38, 101), ('Chimney_B', 40, 100), ('Absorber', 2, 92), ('CoolingTower', 138, 62), ('HeatTank', -112, -34),
          ('Conveyor', -112, 42), ('CoalYard', -112, 104), ('Switchyard', 125, -62), ('PipeBridge', -62, -79), ('Admin', -118, -122), ('Silos', 92, 138), ('Pylon', 190, -190), ('Pylon', 310, -330),
          ('Site', 0, 0), ('Ground', 0, 0), ('Surroundings', 0, 0), ('TreeBelts', 0, 0)]
LAMPS = [(x, -90.5) for x in (-150, -110, -80, -30, 10, 50, 90, 130, 170)] + [(x, 72.5) for x in (-150, -110, -70, -20, 20, 56)] + [(-55.5, y) for y in (-140, -115, -55, -15, 25)] + [(77, y) for y in (-20, 20, 100, 140)] + [(-165, y) for y in (-60, -20, 20)]
LAYOUT += [('LampPost', x, y) for x, y in LAMPS]
