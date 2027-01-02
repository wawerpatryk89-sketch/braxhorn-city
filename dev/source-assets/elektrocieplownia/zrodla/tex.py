"""4K tileable PBR textures for the power plant. Mask map = R metallic, G AO, B detail, A smoothness."""
import numpy as np, os, sys, time
from scipy import fft as sfft, ndimage as ndi
from scipy.spatial import cKDTree
from PIL import Image, ImageDraw, ImageFont
from PIL import ImageFile; ImageFile.MAXBLOCK = 2 ** 26
N = 4096
OUT = '/home/claude/work/Assets/Elektrocieplownia/Textures'
os.makedirs(OUT, exist_ok=True)
F = np.float32
W = 2

def rng(s): return np.random.default_rng(s)

_fx = np.fft.fftfreq(N).astype(F)[:, None] * N
_fy = np.fft.rfftfreq(N).astype(F)[None, :] * N

def spec(seed, beta=1.0, lo=1, hi=N, ax=1.0, ay=1.0):
    """tileable noise, power law f^-beta in band [lo,hi]; ax/ay stretch; result ~N(0,1)"""
    w = rng(seed).standard_normal((N, N), dtype=F)
    f = sfft.rfft2(w, workers=W)
    r = np.sqrt((_fx * ay) ** 2 + (_fy * ax) ** 2)
    r[0, 0] = 1
    a = r ** (-beta) * np.exp(-(r / hi) ** 2) * (1 - np.exp(-(r / lo) ** 2))
    a[0, 0] = 0
    o = sfft.irfft2(f * a, s=(N, N), workers=W).astype(F)
    o -= o.mean(); o /= o.std() + 1e-9
    return o

def ss(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def lerp(a, b, t): return a + (b - a) * t
def mix(a, b, t): return a * (1 - t[..., None]) + b * t[..., None]
def col(*c): return np.array(c, F)

def normal(h, s):
    """h in pixels-of-height units; OpenGL (Y+) normal, as Unity expects"""
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5 * s
    dy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * 0.5 * s
    inv = 1 / np.sqrt(dx * dx + dy * dy + 1)
    return np.stack([-dx * inv, -dy * inv, inv], -1)

def savec(name, c, q=90):
    Image.fromarray((np.clip(c, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{OUT}/{name}_BaseColor.jpg', quality=q, subsampling=0 if q > 92 else 2, optimize=True)
def saven(name, h, s, q=86):
    n = normal(h, s)
    Image.fromarray(((n * .5 + .5) * 255 + .5).astype(np.uint8)).save(f'{OUT}/{name}_Normal.jpg', quality=q, subsampling=0, optimize=True)
def savem(name, metal, ao, smooth):
    f = lambda x: np.broadcast_to(np.asarray(x, F), (N, N))
    def q(x): return (np.round(np.clip(f(x), 0, 1) * 42) * 6).astype(np.uint8)
    m = np.stack([q(metal), q(ao), np.full((N, N), 255, np.uint8), q(smooth)], -1)
    Image.fromarray(m, 'RGBA').save(f'{OUT}/{name}_Mask.png', compress_level=7)

def worley(seed, n, k=2, jitter=None):
    p = rng(seed).random((n, 2)) * N if jitter is None else jitter
    t = cKDTree(p % N, boxsize=N)
    y, x = np.mgrid[0:N, 0:N]
    q = np.stack([y.ravel(), x.ravel()], -1).astype(F)
    d, i = t.query(q, k=k, workers=W)
    return d.reshape(N, N, k).astype(F), i.reshape(N, N, k)

def streaks(seed, density=.5):
    """vertical run-off streaks"""
    s = spec(seed, .9, 4, 900, ax=1, ay=14)
    return ss(density, density + 1.6, s)

# --------------------------------------------------------------------------
def concrete():
    big = spec(1, 1.4, 1, 60); mid = spec(2, 1.1, 8, 700); fine = spec(3, .3, 300, 2200)
    v = .47 + .035 * big + .03 * mid + .018 * fine
    c = v[..., None] * col(1.0, .985, .945)
    st = streaks(4, .9)
    c = mix(c, c * col(.62, .58, .52), st * .55)
    # bug holes
    d, _ = worley(5, 5200, 1); r = rng(6).random(5200)
    hole = np.clip(1 - d[..., 0] / 5.0, 0, 1) * (spec(7, 1, 4, 60) > .1)
    # formwork: 6 m tile, boards 1.5 m x 3 m
    y, x = np.mgrid[0:N, 0:N].astype(F)
    jx = np.abs(((x + 512) % 1024) - 512); jy = np.abs(((y + 1024) % 2048) - 1024)
    joint = np.maximum(1 - ss(1.5, 5, jx), 1 - ss(1.5, 5, jy))
    pid = ((x + 512) // 1024 % 4 + 4 * ((y + 1024) // 2048 % 2)).astype(int)
    c *= (1 + (rng(8).random(8).astype(F) - .5) * .09)[pid][..., None]
    c = mix(c, c * .55, joint * .8); c = mix(c, c * .45, ss(.1, .6, hole))
    cr = spec(9, 1.5, 2, 400); crack = (1 - ss(0, .012, np.abs(cr))) * ss(.6, 1.2, spec(10, 1.6, 1, 12))
    c = mix(c, c * .5, crack * .7)
    savec('Concrete', c)
    h = .5 * mid + .8 * fine - 3 * joint - 5 * ss(.1, .8, hole) - 2 * crack
    saven('Concrete', h, .30)
    savem('Concrete', 0, 1 - .5 * joint - .5 * ss(.1, .6, hole), .18 + .04 * mid + .1 * st)

def chimney():
    """unique: u = full circumference, v = 0..1 of height (image bottom = ground)"""
    y, x = np.mgrid[0:N, 0:N].astype(F); v = 1 - y / N
    big = spec(21, 1.5, 1, 40, ay=2.5); mid = spec(22, 1.1, 6, 900); fine = spec(23, .3, 400, 2000)
    conc = (.46 + .04 * big + .03 * mid + .015 * fine)[..., None] * col(1, .98, .94)
    lifts = rng(24).random(80).astype(F)
    conc *= (1 + (lifts[(v * 80).astype(int).clip(0, 79)] - .5) * .12)[..., None]
    jl = np.abs((v * 80) % 1 - .5) * 2; joint = ss(.955, .985, jl)
    conc = mix(conc, conc * .62, joint * .8)
    v0 = .42
    b = ((v - v0) / (1 - v0) * 7); band = np.floor(b).astype(int).clip(-1, 6)
    wob = spec(25, .8, 20, 600) * .006
    bb = np.floor(b + wob).astype(int).clip(-1, 6)
    red = mix(np.broadcast_to(col(.50, .055, .04), conc.shape), np.broadcast_to(col(.60, .16, .12), conc.shape), ss(-1, 2, big + .5 * mid))
    white = mix(np.broadcast_to(col(.80, .79, .75), conc.shape), np.broadcast_to(col(.66, .64, .59), conc.shape), ss(-1, 2, big + .5 * mid))
    paint = np.where(((bb % 2) == 0)[..., None], red, white) * (1 + .03 * fine + .02 * mid)[..., None]
    peel = ss(1.55, 1.75, spec(26, 1.0, 6, 800) + .35 * spec(27, .5, 200, 2000) + .5 * big)
    c = np.where((bb >= 0)[..., None], mix(paint, conc * 1.05, peel), conc)
    st = ss(.7, 2.4, spec(28, .9, 5, 900, ay=22)); c = mix(c, c * col(.52, .47, .42), st * .55)
    # rust runs under the four galleries
    for g in (.25, .5, .75, .965):
        dv = np.clip((g - v) / .09, 0, 1) * (v < g)
        rs = ss(.5, 1.9, spec(int(300 + g * 100), .7, 14, 900, ay=40)) * (1 - dv) * (v < g) * (v > g - .09)
        c = mix(c, c * col(.62, .42, .28), rs * .75)
    soot = ss(.90, 1.0, v + .018 * big + .012 * spec(29, .8, 6, 500, ay=10)); c = mix(c, c * .0 + col(.045, .043, .042), soot * .86)
    damp = 1 - ss(0, .035, v + .006 * big); c = mix(c, c * .6, damp * .7)
    savec('Chimney', c)
    saven('Chimney', .5 * mid + .5 * fine - 2.5 * joint - 1.2 * peel, .28)
    savem('Chimney', 0, 1 - .4 * joint, np.where(bb >= 0, .3, .18) - .12 * peel - .15 * soot)

def cooling():
    y, x = np.mgrid[0:N, 0:N].astype(F); v = 1 - y / N
    big = spec(41, 1.5, 1, 30, ay=2); mid = spec(42, 1.1, 6, 900); fine = spec(43, .3, 400, 2000)
    c = (.53 + .03 * big + .025 * mid + .012 * fine)[..., None] * col(1, .985, .95)
    nx, ny = 32, 64
    pid = (x / N * nx).astype(int) + nx * (y / N * ny).astype(int)
    c *= (1 + (rng(44).random(nx * ny).astype(F) - .5) * .07)[pid][..., None]
    jx = ss(.95, .985, np.abs((x / N * nx) % 1 - .5) * 2); jy = ss(.93, .975, np.abs((y / N * ny) % 1 - .5) * 2)
    joint = np.maximum(jx * .6, jy); c = mix(c, c * .66, joint * .7)
    s1 = ss(.2, 2.0, spec(45, .8, 4, 700, ay=36) + 1.5 * ss(.55, 1, v) - .5)
    c = mix(c, c * col(.38, .36, .33), s1 * .72)
    s2 = ss(.9, 2.2, spec(46, .8, 6, 600, ay=20) + 1.3 * (1 - ss(0, .3, v)) - .2)
    c = mix(c, c * col(.55, .60, .48), s2 * .5)
    patch = ss(1.9, 2.0, spec(47, 1.6, 4, 60)); c = mix(c, c * 1.18, patch)
    savec('CoolingTower', c)
    rib = np.cos(x / N * nx * 2 * np.pi)
    saven('CoolingTower', .4 * mid + .5 * fine - 3 * joint + 1.2 * rib, .28)
    savem('CoolingTower', 0, 1 - .4 * joint, .16 + .12 * s1)

def cladding():
    """trapezoidal sheet: 4 m tile, 250 mm pitch"""
    y, x = np.mgrid[0:N, 0:N].astype(F)
    p = (x / N * 16) % 1
    prof = ss(.08, .16, p) - ss(.52, .60, p); mini = .12 * (ss(.28, .31, p) - ss(.37, .40, p)) * 1
    h = prof - mini
    jy = ((y / N * 2) % 1); lap = ss(0, .0025, jy) * (1 - ss(.0025, .012, jy))
    edge = 1 - ss(0, .004, jy)
    big = spec(61, 1.5, 1, 30, ay=.8); mid = spec(62, 1, 8, 900); fine = spec(63, .2, 500, 2200)
    c = (.72 + .008 * big + .010 * mid + .006 * fine)[..., None] * col(.985, 1, 1.0)
    sheet = rng(64).random(8).astype(F)[(x / N * 4).astype(int) + 4 * (y / N * 2).astype(int)]
    c *= (1 + (sheet - .5) * .025)[..., None]
    shade = 1 - .22 * (1 - prof); c *= shade[..., None]
    dirt = ss(.6, 2.3, spec(65, .8, 12, 900, ay=26)); c = mix(c, c * col(.66, .62, .56), dirt * .42)
    low = ss(.75, 1, jy) * ss(-.5, 1.5, mid); c = mix(c, c * col(.82, .78, .72), low * .25)
    c = mix(c, c * .45, edge * .8)
    # screws
    sx = ((x / N * 16) % 1 - .80) * 256; sy = ((jy - .022) % 1) * 2048; r = np.sqrt(sx ** 2 + np.minimum(sy, 2048 - sy) ** 2)
    sc = 1 - ss(5, 7, r); c = mix(c, c * .55, sc)
    run = (np.abs(sx) < 5 + 2 * mid) * ss(0, 30, sy) * (1 - ss(60, 420, sy)) * (rng(66).random(32)[((x / N * 16).astype(int) + 16 * (y / N * 2).astype(int))] > .55)
    c = mix(c, c * col(.72, .47, .30), ndi.gaussian_filter(run.astype(F), 2, mode='wrap') * .6)
    savec('Cladding', c)
    H = h * 22 + 3 * lap - 4 * edge + 3 * sc + .12 * mid
    saven('Cladding', ndi.gaussian_filter(H, 1.2, mode='wrap'), .55)
    savem('Cladding', .0, lerp(.72, 1, prof) - .3 * edge, .46 - .22 * dirt - .1 * low)

def windows():
    """industrial glazing, 6 x 6 m tile, 6 x 8 panes; also emission (lit interior)"""
    y, x = np.mgrid[0:N, 0:N].astype(F); nx, ny = 6, 8
    u = (x / N * nx) % 1; w = (y / N * ny) % 1
    ix = (x / N * nx).astype(int); iy = (y / N * ny).astype(int); pid = ix + nx * iy
    du = np.minimum(u, 1 - u) * N / nx; dw = np.minimum(w, 1 - w) * N / ny
    main = ((ix % 3 == 0) & (u < .5)) | ((ix % 3 == 2) & (u > .5))
    fw = np.where(main, 46, 22)
    d = np.minimum(du - fw, dw - 20); frame = 1 - ss(-1.5, 1.5, d); gasket = ss(-1, 1, d) * (1 - ss(6, 10, d))
    R = rng(81).random((nx * ny, 4)).astype(F)
    big = spec(82, 1.4, 1, 40); mid = spec(83, 1, 8, 900)
    g = (.035 + .05 * R[pid, 0])[..., None] * col(.75, 1.0, 1.02)
    dirt = np.clip(1 - d / 110, 0, 1) ** 2 * (.5 + .25 * mid) + .18 * ss(.3, 2.4, spec(84, .8, 5, 700, ay=18)) + .06
    g = mix(g, np.broadcast_to(col(.36, .34, .29), g.shape), np.clip(dirt, 0, .85))
    board = R[pid, 1] > .94; g = np.where(board[..., None], (.34 + .03 * mid)[..., None] * col(1, 1, .96), g)
    f = (.33 + .02 * mid + .015 * big)[..., None] * col(.95, 1.0, .98)
    rust = ss(1.2, 1.9, spec(85, .9, 10, 1200) + .8 * (w > .9)); f = mix(f, f * col(.85, .5, .32), rust)
    c = mix(g, f, frame); c = mix(c, c * .35, gasket)
    savec('Windows', c)
    bow = (np.sin(np.pi * u) * np.sin(np.pi * w)) * 6 * (R[pid, 2] - .5)
    H = frame * 9 + bow * (1 - frame) + .1 * mid * frame
    saven('Windows', ndi.gaussian_filter(H, 1.0, mode='wrap'), .5)
    savem('Windows', 0, 1 - .5 * gasket, lerp(np.where(board, .3, .92) - np.clip(dirt, 0, 1) * .55, .35, frame))
    # emission
    lamp = np.exp(-(((w - .2) / .35) ** 2)) * .55 + .45
    lit = np.where(R[pid, 3] > .18, .55 + .45 * R[pid, 0], .12)
    clutter = 1 - .38 * ss(-.6, 1.6, spec(86, 1.5, 2, 40, ay=5)) - .12 * ss(-1, 1, spec(87, 1.2, 4, 60, ax=4))
    e = (lit * lamp * clutter * (1 - frame) * (1 - np.clip(dirt, 0, .7)) * (~board))[..., None] * col(1, .74, .42)
    Image.fromarray((np.clip(e, 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/Windows_Emission.jpg', quality=88, optimize=True)

def insulation():
    """aluminium pipe jacket, 2 m tile. v runs along the pipe"""
    y, x = np.mgrid[0:N, 0:N].astype(F)
    a = (y / N * 2) % 1; seg = (y / N * 2).astype(int)
    lap = 1 - ss(0, .012, a); bead = np.exp(-((a - .035) / .008) ** 2)
    big = spec(101, 1.5, 1, 30); mid = spec(102, 1.2, 4, 300); br = spec(103, .2, 200, 1800, ax=.05, ay=1.0)
    c = (.66 + .03 * big + .03 * mid + .02 * br)[..., None] * col(.97, .985, 1)
    c *= (1 + (rng(104).random(2).astype(F) - .5) * .12)[seg][..., None]
    spot = ss(1.1, 2.2, spec(105, 1, 6, 900)); c = mix(c, c * col(.78, .74, .68), spot * .7)
    c = mix(c, c * .4, lap * .8)
    rx = ((x / N * 16) % 1 - .5) * 256; ry = (a - .06) * 2048; rv = 1 - ss(7, 10, np.sqrt(rx ** 2 + ry ** 2))
    c = mix(c, c * .75, rv * .6)
    sx = np.abs(x - N * .5); seam = (1 - ss(2, 5, sx)); c = mix(c, c * .5, seam * .7)
    savec('Insulation', c)
    dents = ndi.gaussian_filter(np.maximum(spec(106, 1.8, 2, 18) - .8, 0), 6, mode='wrap') * -9
    saven('Insulation', ndi.gaussian_filter(-6 * lap + 8 * bead + 5 * rv - 3 * seam, 1.5, mode='wrap') + dents + .25 * mid, .55)
    savem('Insulation', 1 - .5 * spot, 1 - .4 * lap, .58 + .05 * br - .3 * spot)

def steel():
    """painted structural steel, neutral so the material colour can tint it"""
    big = spec(121, 1.5, 1, 40); mid = spec(122, 1, 6, 900); fine = spec(123, .2, 500, 2200)
    c = (.68 + .03 * big + .02 * mid + .012 * fine)[..., None] * col(1, 1, .99)
    r = spec(124, 1.0, 5, 1100) + .45 * spec(125, .4, 200, 2000)
    chip = ss(1.75, 1.95, r); halo = ss(1.15, 1.9, r)
    rc = mix(np.broadcast_to(col(.24, .115, .055), c.shape), np.broadcast_to(col(.42, .20, .09), c.shape), ss(-1, 1, mid))
    c = mix(c, c * col(.86, .70, .55), halo * .6); c = mix(c, rc, chip)
    st = ss(.9, 2.3, spec(126, .8, 5, 900, ay=18)); c = mix(c, c * col(.68, .60, .52), st * .45)
    savec('Steel', c)
    saven('Steel', .25 * mid + .3 * fine - 2.2 * chip + .8 * chip * spec(127, .3, 200, 1500), .4)
    savem('Steel', 0, 1 - .15 * chip, .42 - .27 * chip - .1 * st)

def asphalt():
    d, i = worley(141, 150000, 2); R = rng(142).random(150000).astype(F)
    st = 1 - np.clip(d[..., 0] / 7.5, 0, 1); tone = R[i[..., 0]]
    big = spec(143, 1.5, 1, 30); mid = spec(144, 1.1, 4, 500)
    c = (.30 + .12 * tone * ss(.2, .8, st) + .028 * big + .018 * mid)[..., None] * col(1, .985, .96)
    cr = spec(145, 1.35, 2, 700); crack = (1 - ss(.0, .010, np.abs(cr))) * ss(.5, 1.0, spec(146, 1.6, 1, 10))
    c = mix(c, c * .28, crack)
    oil = ss(1.5, 2.4, spec(147, 1.6, 3, 60)); c = mix(c, c * .5, oil * .7)
    dust = ss(.3, 2, big + .5 * mid); c = mix(c, np.broadcast_to(col(.43, .415, .385), c.shape), dust * .4)
    savec('Asphalt', c)
    saven('Asphalt', 3.2 * np.sqrt(st) * (.6 + .4 * tone) - 7 * crack + .5 * mid, .38)
    savem('Asphalt', 0, lerp(.75, 1, ss(0, .6, st)) * (1 - .5 * crack), .2 + .28 * oil - .05 * dust)

def stones(name, seed, n, base, var, sm, hs):
    d, i = worley(seed, n, 2); R = rng(seed + 1).random((n, 4)).astype(F); k = i[..., 0]
    e = d[..., 1] - d[..., 0]; rad = np.sqrt(N * N / n / np.pi)
    body = ss(0, .55, e / rad); mid = spec(seed + 2, 1, 20, 1200); big = spec(seed + 3, 1.5, 1, 20)
    t = R[k, 0]
    c = (base + var * (t - .5) * 2)[..., None] * (1 + (R[k][..., 1:4] - .5) * .07) * (1 + .09 * mid + .06 * big)[..., None]
    c = c * lerp(.25, 1, body)[..., None]
    facet = ((R[k, 1] - .5) * (np.mgrid[0:N, 0:N][1] % 97) * 0)
    H = (np.sqrt(np.clip(e / rad, 0, 1)) * rad * .55 * (.5 + R[k, 2])) + .5 * mid
    return c, H, body, mid, big, t

def gravel():
    c, H, b, mid, big, t = stones('Gravel', 161, 26000, .47, .13, .2, 1)
    c *= col(1, .965, .90)
    soil = ss(.7, 1.6, spec(165, 1.4, 2, 90) ); sc = (.29 + .03 * mid)[..., None] * col(1, .87, .70)
    weeds = ss(1.5, 2.1, spec(166, 1.2, 3, 500)); sc = mix(sc, (.27 + .04 * mid)[..., None] * col(.85, 1, .55), weeds)
    c = mix(c, sc, np.clip(soil * .85 + weeds * .6, 0, 1))
    savec('Gravel', c, 88)
    saven('Gravel', H * (1 - .7 * soil), .55, 90)
    savem('Gravel', 0, lerp(.45, 1, b), .12)

def coal():
    c, H, b, mid, big, t = stones('Coal', 181, 14000, .115, .045, .4, 1)
    c *= col(.95, .98, 1.05); dust = ss(.4, 1.6, spec(185, 1.2, 3, 300)); c = mix(c, np.broadcast_to(col(.12, .117, .113), c.shape), dust * .6)
    savec('Coal', c, 90)
    saven('Coal', H, .7, 90)
    savem('Coal', 0, lerp(.35, 1, b), .24 * b * (1 - .7 * dust) * (.6 + .4 * t) + .05)

def brick():
    """3 m tile, 250 x 75 mm module"""
    y, x = np.mgrid[0:N, 0:N].astype(F); ny, nx = 40, 12
    row = (y / N * ny).astype(int); u = (x / N * nx + .5 * (row % 2)); ix = u.astype(int) % nx; fu = u % 1; fw = (y / N * ny) % 1
    warp = spec(201, .8, 60, 700) * 1.6
    du = np.minimum(fu, 1 - fu) * N / nx + warp; dw = np.minimum(fw, 1 - fw) * N / ny + warp
    d = np.minimum(du, dw); m = 1 - ss(6, 10, d); pid = ix + nx * row
    R = rng(202).random((nx * ny, 4)).astype(F); mid = spec(203, 1, 20, 1300); fine = spec(204, .2, 500, 2200); big = spec(205, 1.5, 1, 20)
    t = R[pid, 0]
    c = mix(np.broadcast_to(col(.37, .20, .155), (N, N, 3)), np.broadcast_to(col(.52, .315, .235), (N, N, 3)), t)
    c = np.where((R[pid, 1] > .9)[..., None], c * .55, c) * (1 + .09 * mid + .04 * fine + .05 * big)[..., None]
    mc = (.42 + .03 * mid + .02 * fine)[..., None] * col(1, .96, .88); c = mix(c, mc, m)
    st = ss(.9, 2.3, spec(206, .9, 4, 700, ay=10)); c = mix(c, c * .5, st * .6)
    savec('Brick', c)
    saven('Brick', ss(4, 14, d) * 8 * (.8 + .4 * R[pid, 2]) + .8 * mid * (1 - m) + .5 * fine, .5)
    savem('Brick', 0, 1 - .45 * m, .2 - .08 * m + .03 * mid)

def steam():
    """4x4 atlas of cauliflower puffs. RG = view-space normal, B = self-shadow/AO, A = density"""
    S = 1024; out = np.zeros((N, N, 4), np.uint8)
    yy, xx = np.mgrid[0:S, 0:S].astype(F); X = (xx - S / 2) / (S / 2); Y = (S / 2 - yy) / (S / 2)
    nA = spec(221, 1.55, 3, 500); nB = spec(222, 1.15, 10, 900); nC = spec(223, 1.8, 2, 40)
    for k in range(16):
        R = rng(230 + k); oy, ox = (k // 4) * S, (k % 4) * S
        na, nb, nc = (q[oy:oy + S, ox:ox + S] for q in (nA, nB, nC))
        oy2, ox2 = ((k // 4 + 2) % 4) * S, ((k + 1) % 4) * S; nc2 = nC[oy2:oy2 + S, ox2:ox2 + S]; na2 = nA[oy2:oy2 + S, ox2:ox2 + S]
        wx = X * .74 + .05 * nc + .016 * na; wy = Y * .74 + .05 * nc2 + .016 * na2
        T = np.zeros((S, S), F); H = np.zeros((S, S), F)
        for j in range(70):
            a = R.random() * 6.283; rr = R.random() ** .6 * .52; r = R.uniform(.10, .30) * (1.15 - rr)
            cx, cy = np.cos(a) * rr, np.sin(a) * rr * .92; z = np.sqrt(max(0, .36 - rr * rr)) * R.uniform(.3, 1)
            d2 = ((wx - cx) ** 2 + (wy - cy) ** 2) / (r * r)
            b = np.sqrt(np.clip(1 - d2, 0, 1)) * r
            T += b; H = np.maximum(H, np.where(b > 0, z + b, 0))
        H = ndi.gaussian_filter(H, 7) + .012 * na + .006 * nb
        rad = np.sqrt(X * X + Y * Y); fall = 1 - ss(.62, .985, rad)
        den = 1 - np.exp(-np.clip(T * 2.6 - .17 + .13 * na + .05 * nb, 0, None) * 1.7)
        den = ndi.gaussian_filter(den * fall, 2.2)
        gx = np.gradient(H, axis=1) * S / 2; gy = -np.gradient(H, axis=0) * S / 2
        # blend in the big sphere normal so the whole puff reads round
        nx = -gx * .55 + X * 1.05; ny = -gy * .55 + Y * 1.05; iz = 1 / np.sqrt(nx * nx + ny * ny + 1)
        cav = H - ndi.gaussian_filter(H, 34); ao = np.clip(.80 + cav * 3.2, .25, 1)
        out[oy:oy + S, ox:ox + S] = (np.clip(np.stack([nx * iz * .5 + .5, ny * iz * .5 + .5, ao, den], -1), 0, 1) * 255 + .5).astype(np.uint8)
    Image.fromarray(out, 'RGBA').save(f'{OUT}/SteamAtlas.png', compress_level=7)

def glow():
    S = 512; y, x = np.mgrid[0:S, 0:S].astype(F); r = np.sqrt((x - 255.5) ** 2 + (y - 255.5) ** 2) / 255.5
    g = np.exp(-(r / .07) ** 2) + .32 * np.exp(-(r / .2) ** 1.5) + .07 * np.exp(-(r / .45) ** 2); g *= 1 - ss(.75, 1, r)
    g = (np.clip(g, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(np.stack([g] * 3, -1)).save(f'{OUT}/Glow.png')

def signs():
    """2048 atlas, 2 x 4 plates (4:2 ratio each)"""
    fb = None
    for p in ('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', '/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf'):
        if os.path.exists(p): fb = p; break
    im = Image.new('RGB', (2048, 2048), (200, 200, 196)); d = ImageDraw.Draw(im)
    plates = [('WSTĘP\nWZBRONIONY', '#d9d9d4', '#a8120e'), ('UWAGA!\nWYSOKIE NAPIĘCIE', '#e8b90c', '#141414'),
              ('MASZYNOWNIA', '#1d4f86', '#f0f0ec'), ('NASTAWNIA', '#1d4f86', '#f0f0ec'),
              ('ELEKTROCIEPŁOWNIA', '#dcdcd6', '#16324f'), ('BRAMA NR 1', '#dcdcd6', '#16324f'),
              ('GORĄCA PARA\nNIE ZBLIŻAĆ SIĘ', '#e8b90c', '#141414'), ('WYJŚCIE\nEWAKUACYJNE', '#0f7a43', '#f0f0ec')]
    for k, (t, bg, fg) in enumerate(plates):
        x, y = (k % 2) * 1024, (k // 2) * 512
        d.rectangle((x, y, x + 1023, y + 511), fill=bg); d.rectangle((x + 18, y + 18, x + 1005, y + 493), outline=fg, width=12)
        s = 190
        while True:
            f = ImageFont.truetype(fb, s); bb = d.multiline_textbbox((0, 0), t, font=f, align='center', spacing=24)
            if bb[2] - bb[0] < 900 and bb[3] - bb[1] < 400: break
            s -= 4
        d.multiline_text((x + 512, y + 256), t, font=f, fill=fg, anchor='mm', align='center', spacing=24)
    a = np.asarray(im).astype(F) / 255; g = ndi.zoom(rng(9).random((128, 128)).astype(F), 16, order=3)
    Image.fromarray((np.clip(a * (.82 + .2 * g[..., None]), 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/Signs_BaseColor.jpg', quality=92)

def grass():
    """winter field, 12 m tile"""
    big = spec(241, 1.5, 1, 20); mid = spec(242, 1.0, 6, 500); blade = spec(243, .35, 150, 1900, ay=2.2); b2 = spec(244, .35, 150, 1900, ax=2.0)
    b = np.maximum(blade, b2); t = ss(-2, 2.4, .4 * big + .7 * mid)
    c = mix(np.broadcast_to(col(.25, .245, .13), (N, N, 3)), np.broadcast_to(col(.43, .375, .235), (N, N, 3)), t) * (1 + .22 * b + .08 * mid)[..., None]
    mud = ss(1.1, 1.9, spec(245, 1.4, 2, 120)); c = mix(c, (.25 + .02 * b)[..., None] * col(1, .85, .68), mud * .85)
    fr = ss(1.0, 2.6, b + .6 * spec(246, 1.3, 2, 60)); c = mix(c, np.broadcast_to(col(.60, .62, .64), c.shape), fr * .35)
    savec('Grass', c, 88); saven('Grass', (2.2 * b * (1 - .6 * mud) + .8 * mid), .42, 89)
    savem('Grass', 0, ss(-2.5, 1, b) * .5 + .5, .1 + .22 * mud)

def trees():
    """4096 x 4096 atlas: 4 x 2 bare winter trees, alpha cut-out"""
    im = Image.new('L', (N, N), 0); d = ImageDraw.Draw(im); tone = Image.new('L', (N, N), 90); dt = ImageDraw.Draw(tone)
    W_, H_ = 1024, 1024
    for k in range(16):
        R = rng(260 + k); ox, oy = (k % 4) * W_, (k // 4) * H_
        poplar = k % 4 == 3
        def br(x, y, a, L, w, dep):
            n = 4; pts = [(x, y)]
            for i in range(n):
                a += R.normal(0, .07) + (.03 if dep else 0) * np.sign(np.cos(a)) * 0
                x += np.cos(a) * L / n; y -= np.sin(a) * L / n; pts.append((x, y))
            x0, x1 = ox + 8, ox + W_ - 8
            pts = [(min(max(px, x0), x1), max(py, oy + 8)) for px, py in pts]
            wi = max(2, int(round(w))); d.line(pts, fill=255, width=wi, joint='curve'); dt.line(pts, fill=int(R.integers(60, 130)), width=wi)
            if dep >= 8 or L < 9: return
            m = 3 if R.random() < (.45 if dep > 1 else .8) else 2
            for j in range(m):
                sp = R.uniform(.16, .30) if poplar else R.uniform(.26, .62)
                da = (j - (m - 1) / 2) * sp * (2 if m == 2 else 1.25) + R.normal(0, .08)
                na = a + da; na += (np.pi / 2 - na) * (.24 if poplar else .07)
                t = R.integers(2, n + 1); sx, sy = pts[t]
                br(sx, sy, na, L * R.uniform(.70, .86), w * R.uniform(.58, .72), dep + 1)
        br(ox + W_ / 2, oy + H_ - 2, np.pi / 2 + R.normal(0, .03), R.uniform(205, 238), R.uniform(30, 40), 0)
    a = np.asarray(im); g = np.asarray(tone).astype(F) / 255
    c = (g * .30 + .02)[..., None] * col(1, .90, .78)
    o = np.concatenate([np.clip(c, 0, 1) * 255, a[..., None].astype(F)], -1).astype(np.uint8)
    Image.fromarray(o, 'RGBA').save(f'{OUT}/Trees.png', compress_level=7)

def truckpaint():
    """clean lacquer with road dust and coal streaks, 3 m tile, neutral"""
    big = spec(301, 1.5, 1, 30); mid = spec(302, 1, 6, 900); fine = spec(303, .2, 600, 2200)
    c = (.80 + .008 * big + .006 * mid)[..., None] * col(1, 1, 1)
    dust = ss(.2, 2.4, .6 * big + .6 * spec(304, 1.1, 6, 500)); st = ss(.8, 2.4, spec(305, .8, 8, 900, ay=24)); sp = ss(2.3, 2.8, spec(306, .5, 60, 1400))
    c = mix(c, c * col(.95, .93, .90), dust * .25); scr = ss(3.3, 3.8, spec(307, .6, 20, 1500, ax=18)); c = mix(c, c * .9, scr * .3)
    savec('TruckPaint', c); saven('TruckPaint', .04 * fine + .05 * mid - .5 * scr, .25, 84); savem('TruckPaint', 0, 1, .93 - .05 * dust)

def grillemesh():
    """expanded-metal honeycomb, 0.1 m tile, 2048 px"""
    S = 2048; y, x = np.mgrid[0:S, 0:S].astype(F) / S; nx, ny = 8, 7; u = x * nx; v = y * ny * 2; d = np.full((S, S), 9., F)
    for a in (0, 1):
        vv = (v - a) / 2; uu = u - .5 * a; du = np.abs((uu + .5) % 1 - .5); dv = np.abs((vv + .5) % 1 - .5) * 2 / 1.1547 * .99; h = np.maximum(du, du * .5 + dv * .866); d = np.minimum(d, h)
    wire = ss(.375, .425, d); c = wire[..., None] * col(.105, .107, .112) + (1 - wire[..., None]) * col(.008, .008, .009); Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/GrilleMesh_BaseColor.jpg', quality=92)
    H = ndi.gaussian_filter(np.sqrt(np.clip((d - .37) / .13, 0, 1)) * 14, 1.5, mode='wrap'); dx = (np.roll(H, -1, 1) - np.roll(H, 1, 1)) * .5; dy = (np.roll(H, 1, 0) - np.roll(H, -1, 0)) * .5; i = 1 / np.sqrt(dx * dx + dy * dy + 1); n = np.stack([-dx * i, -dy * i, i], -1); Image.fromarray(((n * .5 + .5) * 255 + .5).astype(np.uint8)).save(f'{OUT}/GrilleMesh_Normal.jpg', quality=90, subsampling=0)

def truckdecals():
    """2048 atlas: owner's BRAXHORN logos plus plates and markings"""
    L = '/home/claude/braxhorn-city/dev/logos/'; im = Image.new('RGB', (2048, 2048), (9, 9, 10)); d = ImageDraw.Draw(im)
    a = Image.open(L + 'wide_a.webp').convert('RGBA'); a = a.crop((0, 0, a.width, int(a.height * .865))); k = min(1960 / a.width, 500 / a.height); a = a.resize((int(a.width * k), int(a.height * k)), Image.LANCZOS); im.paste(a, ((2048 - a.width) // 2, (512 - a.height) // 2), a)
    m = Image.open('/home/claude/braxhorn-city/public/assets/logo/mark.webp').convert('RGB').resize((512, 512), Image.LANCZOS); im.paste(m, (0, 512))
    fb = '/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf'
    def txt(box, s, fg, size, bg=None):
        if bg: d.rectangle(box, fill=bg)
        while True:
            f = ImageFont.truetype(fb, size); bb = d.multiline_textbbox((0, 0), s, font=f, align='center', spacing=14)
            if bb[2] - bb[0] < (box[2] - box[0]) * .92 and bb[3] - bb[1] < (box[3] - box[1]) * .86: break
            size -= 3
        d.multiline_text(((box[0] + box[2]) / 2, (box[1] + box[3]) / 2), s, font=f, fill=fg, anchor='mm', align='center', spacing=14)
    txt((512, 512, 1535, 1023), 'ELEKTROCIEPŁOWNIA\nTRANSPORT WĘGLA', '#c9ccc8', 150)
    txt((1536, 512, 2047, 767), '40 t', '#c9ccc8', 190); txt((1536, 768, 2047, 1023), 'MARTWE\nPOLE', '#141414', 120, '#e0b012')
    for i in range(-2, 18): x = 1024 + i * 64; d.polygon([(x, 1244), (x + 64, 1244), (x + 284, 1024), (x + 220, 1024)], fill='#b3160f' if i % 2 else '#dcdcd6')
    d.rectangle((0, 1024, 1023, 1023 + 220), fill='#e6e6e0'); d.rectangle((8, 1032, 1015, 1235), outline='#141414', width=8); txt((20, 1036, 1003, 1232), 'EC 27 BX', '#101010', 190)
    d.rectangle((0, 1244, 1023, 1244 + 128), fill='#c9a40e'); d.rectangle((1024, 1244, 2047, 1372), fill='#c3150f')
    for x in range(0, 2048, 32): d.line((x, 1244, x + 32, 1372), fill=(0, 0, 0), width=1)
    A = np.asarray(im).astype(F) / 255; g = ndi.zoom(rng(77).random((96, 96)).astype(F), 2048 / 96, order=3)[:2048, :2048]
    Image.fromarray((np.clip(A * (.86 + .16 * g[..., None]), 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/TruckDecals_BaseColor.jpg', quality=93, subsampling=0)

if __name__ == '__main__':
    todo = sys.argv[1:] or ['concrete', 'chimney', 'cooling', 'cladding', 'windows', 'insulation', 'steel', 'asphalt', 'gravel', 'coal', 'brick', 'steam', 'glow', 'signs', 'grass', 'trees']
    for t in todo:
        t0 = time.time(); globals()[t](); print(t, round(time.time() - t0, 1), 's', flush=True)
