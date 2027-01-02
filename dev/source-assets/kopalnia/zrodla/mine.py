"""BRAXHORN coal mine. Blender frame: x east, y north, z up, metres; yard level z=0, haulage level z=-15."""
import numpy as np, math, sys; sys.path.insert(0, '/home/claude/work')
from geo import M, TILE; import mk; from mk import *; import sdf
F = np.float32
LV = -15.; PORTAL = V3(52, 23.1, 0); SLOPE = math.radians(15); DEC_END = 52 + 15 / math.tan(SLOPE); SHAFT = (56., -14.); GX = 112.; FACE_Y = 62.
TAN = math.tan(SLOPE); DY = 23.1; BY = 22.0          # axis of the drift, axis of the belt
# ------------------------------------------------------------------ underground plan
G1 = mk.bend([(56, -14, LV), (GX, -14, LV), (GX, FACE_Y, LV)], 10, 10)          # shaft station -> main gallery -> coal face
DEC = [(50., DY, 2 * TAN), (DEC_END, DY, LV), (GX, DY, LV)]
ROOM = (80., -8.2)                                                                 # workshop
SEC = [(-2.4, 0), (2.4, 0), (2.4, 1.35), (2.12, 2.35), (1.35, 3.15), (.45, 3.45), (-.45, 3.45), (-1.35, 3.15), (-2.12, 2.35), (-2.4, 1.35)]
def seg_dist(p, P):
    """distance in plan to a polyline"""
    d = np.full(len(p), 1e9, F)
    for a, b in zip(P[:-1], P[1:]):
        ax, ay = a[0], a[1]; ex, ey = b[0] - ax, b[1] - ay; L = ex * ex + ey * ey
        if L < 1e-9: continue
        t = np.clip(((p[:, 0] - ax) * ex + (p[:, 1] - ay) * ey) / L, 0, 1); d = np.minimum(d, np.hypot(p[:, 0] - ax - ex * t, p[:, 1] - ay - ey * t))
    return d
def air(p):
    """smooth shape of the workings, negative in the air"""
    z = p[:, 2] - LV; u = seg_dist(p, G1); d = sdf.poly(u, z, SEC, .25)
    zd = p[:, 2] - np.where(p[:, 0] < DEC_END, np.minimum(0, -(p[:, 0] - 52) * TAN), LV); e = np.maximum(sdf.poly(np.abs(p[:, 1] - DY), zd, SEC, .25) * math.cos(SLOPE) ** .5, np.maximum(49.5 - p[:, 0], p[:, 0] - GX)); d = np.minimum(d, e)
    d = sdf.smin(d, sdf.rbox(p, (57.5, -14, LV + 2.15), (5.2, 3.5, 2.15), .8), .5)                     # shaft station
    d = sdf.smin(d, sdf.rbox(p, (ROOM[0], ROOM[1] - .6, LV + 1.55), (3.6, 3.6, 1.55), .5), .35)        # workshop
    d = sdf.smin(d, sdf.rbox(p, (GX - .6, FACE_Y - 3.0, LV + 1.85), (4.6, 4.6, 1.85), .7), .6)         # coal face
    d = sdf.smin(d, sdf.rbox(p, (GX - 3.0, DY - .3, LV + 1.9), (2.9, 3.6, 1.9), .6), .4)                    # tipple
    return np.minimum(d, np.maximum(np.hypot(p[:, 0] - SHAFT[0], p[:, 1] - SHAFT[1]) - 2.55, LV + 2. - p[:, 2]))      # shaft
def rough(p):
    """broken rock: ledges of the layered strata, blocks, chips"""
    q = p.astype(np.float64); big = vn(q, (2.6, 2.6, 1.5), .1); w = .16 * vn(q, (1.1, 1.1, 1.1), .7); st = np.floor((q[:, 2] + w * 2) / .34); lay = np.mod(np.sin(st * 127.1) * 43758.5, 1).astype(F); blk = vn(q + np.stack([st * .37, st * .61, st * 0], -1), (.75, .75, 3.), .4); chip = vn(q, (.28, .28, .16), .9)
    return .15 * big + .15 * lay * blk + .13 * blk + .07 * chip
def rock(p):
    """solid rock, negative inside"""
    d = air(p); z = p[:, 2] - np.where((np.abs(p[:, 1] - DY) < 2.9) & (p[:, 0] < DEC_END), np.minimum(0, -(p[:, 0] - 52) * TAN), LV); low = sdf.ss(.28, .02, z); near = d < 1.1; r = np.zeros(len(p), F)
    if near.any(): r[near] = rough(p[near])
    return -(d - r * (1 - low) - .07 * low * vn(p.astype(np.float64), (.9, .9, .9), .3))
SEAM = (LV + .55, LV + 2.25)
def seam(p): return (p[:, 2] > SEAM[0] + .10 * np.sin(p[:, 0] * .31 + p[:, 1] * .23)) & (p[:, 2] < SEAM[1] + .12 * np.sin(p[:, 0] * .27 - p[:, 1] * .33)) & (p[:, 0] > DEC_END - 4)
def volume(lo, hi, res, tris):
    """marching cubes without caps at the border, then simplification; all three detail levels from one surface"""
    from skimage.measure import marching_cubes; import fast_simplification as fs; lo = np.array(lo, float); hi = np.array(hi, float); B = 10; nb = np.ceil((hi - lo) / res / B).astype(int); n = nb * B + 1; vol = np.full(n, -1, F)
    ids = np.stack(np.meshgrid(*[np.arange(k) for k in nb], indexing='ij'), -1).reshape(-1, 3); c = lo + (ids + .5) * B * res; d = -air(c.astype(F)); near = np.abs(d) < B * res * .9 + .65
    for i, j, k in ids[~near & (d > 0)]: vol[i * B:i * B + B + 1, j * B:j * B + B + 1, k * B:k * B + B + 1] = 1
    o = np.stack(np.meshgrid(*[np.arange(B + 1)] * 3, indexing='ij'), -1).reshape(-1, 3); act = ids[near]
    for s in range(0, len(act), 500):
        a = act[s:s + 500]; g = (a[:, None, :] * B + o[None]).reshape(-1, 3); vol[g[:, 0], g[:, 1], g[:, 2]] = rock((lo + g * res).astype(F))
    V, T, _, _ = marching_cubes(vol, 0., spacing=(res,) * 3, allow_degenerate=False); del vol; V = (V + lo).astype(F); T = T.astype(np.int32); out = []
    for k in tris: v, t = fs.simplify(V, T, target_count=int(k), agg=4); out.append((v, t)); print('rock', len(T), '->', len(t), flush=True)
    return out
def rock_data():
    src = open(__file__).read(); i = src.index('LV = -15.'); key = src[i:src.index('def rock_data')]
    A = mk.cached('level', lambda: volume((49.5, -20.5, LV - .7), (119.5, 69.0, LV + 5.4), .085, (150000, 34000, 7000)), key); B = mk.cached('decline', lambda: volume((50, 17.5, LV - .7), (107.6, 26.5, 5.2), .09, (66000, 15000, 3400)), key); return A, B
SECTORS = [('Podszybie', lambda c: (c[:, 0] < 66) & (c[:, 1] < 5)), ('Chodnik_1', lambda c: (c[:, 0] < 79) & (c[:, 1] < 5)), ('Chodnik_2', lambda c: (c[:, 0] < 92) & (c[:, 1] < 5)), ('Chodnik_3', lambda c: (c[:, 1] < 5)), ('Chodnik_4', lambda c: c[:, 1] < 17), ('Wysyp', lambda c: c[:, 1] < 29), ('Chodnik_5', lambda c: c[:, 1] < 41), ('Chodnik_6', lambda c: c[:, 1] < 53), ('Przodek', lambda c: c[:, 1] < 99)]
def rock_part(m, which, k):
    A, B = rock_data(); V, T = (A if which == 'level' else B)[m.lod]; c = V[T].mean(1)
    if which == 'level':
        keep = np.ones(len(T), bool)
        for i, (n, f) in enumerate(SECTORS):
            q = f(c) & keep
            if i == k: break
            keep &= ~q
        q &= ~((c[:, 0] < 105.0) & (np.abs(c[:, 1] - DY) < 4.2))      # the two volumes overlap by 1.6 m, no gaps
    else: a, b = 50 + 14.4 * k, min(106.6, 50 + 14.4 * (k + 1)); q = (c[:, 0] >= a) & (c[:, 0] < b)
    T = T[q]; u, i = np.unique(T, return_inverse=True); V = V[u]; T = i.reshape(T.shape); c = V[T].mean(1); fn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); nz = fn[:, 2] / (np.linalg.norm(fn, axis=1) + 1e-12)
    N = np.zeros_like(V); [np.add.at(N, T[:, j], fn) for j in range(3)]; N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12
    z0 = np.where((np.abs(c[:, 1] - DY) < 3.) & (c[:, 0] < DEC_END), np.minimum(0, -(c[:, 0] - 52) * TAN), LV); mat = np.full(len(T), 'RockWall', object); mat[(nz > .72) & (c[:, 2] < z0 + .35)] = 'MineFloor'; s = seam(c) & (mat == 'RockWall'); mat[s] = 'CoalSeam'
    if which == 'level' and m.lod < 2: mat[s & (c[:, 1] > FACE_Y - 9)] = 'CoalSeam'
    box_uv(m, V, T, N, mat)
def box_uv(m, V, T, N, mat):
    """box-projected UVs, one smooth normal per vertex"""
    fn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(fn, axis=1) > 1e-9; T = T[ok]; fn = fn[ok]; mat = mat[ok]; ax = np.abs(fn).argmax(1); names = sorted(set(mat)); mi = np.array([names.index(k) for k in mat]); key = T.ravel().astype(np.int64) * 3 * len(names) + np.repeat(ax, 3) * len(names) + np.repeat(mi, 3); u, first, inv = np.unique(key, return_index=True, return_inverse=True); vi = T.ravel()[first]; a = np.repeat(ax, 3)[first]; t = np.array([TILE[k] for k in names])[np.repeat(mi, 3)[first]]; P = V[vi]; uv = np.where((a == 0)[:, None], P[:, [1, 2]], np.where((a == 1)[:, None], P[:, [0, 2]], P[:, [0, 1]])) / t[:, None]; b = m.n; m.addm(P, [tuple(t_) for t_ in inv.reshape(T.shape)], uv, list(mat)); m.normals(b, N[vi])

# ------------------------------------------------------------------ fittings of the galleries
ARCH = [(-2.24, 0.), (-2.24, 1.25), (-2.20, 1.62), (-2.06, 2.05), (-1.82, 2.45), (-1.48, 2.80), (-1.04, 3.08), (-.54, 3.25), (0, 3.31), (.54, 3.25), (1.04, 3.08), (1.48, 2.80), (1.82, 2.45), (2.06, 2.05), (2.20, 1.62), (2.24, 1.25), (2.24, 0.)]
CHAN = [(.05, -.080), (.05, -.055), (-.030, -.032), (-.030, .032), (.05, .055), (.05, .080), (.038, .080), (.038, .066), (-.045, .043), (-.045, -.043), (.038, -.066), (.038, -.080)]
def local(p, d):
    """point (u, z) of the cross-section at p on a path running along d; u>0 is the right-hand side"""
    r = norm(np.cross(np.array((d[0], d[1], 0.)), (0, 0, 1.))); return lambda u, z, s=0.: p + r * u + V3(0, 0, z) + np.array((d[0], d[1], d[2])) * s
def arch(m, p, d, mat='Rust', w=1., h=1.):
    L = local(p, d); A = ARCH if m.lod == 0 else ARCH[::2] if m.lod == 1 else ARCH[::4]; P = [L(u * w, z * h) for u, z in A]; o = np.array((d[0], d[1], 0.)); pr = CHAN if m.lod == 0 else rect(.10, .15); sweep(m, [(-a, b) for a, b in pr], P, mat, o, caps=m.lod == 0)
    if m.lod == 0:
        for sg in (-1, 1):
            c = L(sg * 2.20 * w, 1.50 * h); m.rbox(L(sg * 2.25 * w, 0) - (0, 0, .02), (.34, .34, .035), .008, 'Rust', n=1)                     # foot plate
            for z in (1.34, 1.66):      # yoke clamps of the sliding joint
                q = L(sg * (2.24 - .035 * (z > 1.5)) * w, z * h); rr = norm(L(sg, 0) - p); bar(m, q - o * .115, q + o * .115, .045, .05, mat, up=(0, 0, 1)); [tube(m, [q + o * t - rr * .09, q + o * t + rr * .07], .011, 'SteelGrey', 6) for t in (-.1, .1)]; [bolt(m, q + o * t - rr * .085, -rr, .022, 'SteelGrey') for t in (-.1, .1)]
def netting(m, p, q, d, w=1., h=1.):
    """welded mesh behind two arches, seen from both sides"""
    if m.lod > 0: return
    A, B = local(p, d), local(q, d); P = [(u * 1.018 * w, z * 1.01 * h + .01) for u, z in ARCH[2:-2]]; c = 0; U = []
    for i, (u, z) in enumerate(P): c += math.hypot(u - P[i - 1][0], z - P[i - 1][1]) if i else 0; U.append(c)
    L = float(np.linalg.norm(q - p)); V = [A(u, z) for u, z in P] + [B(u, z) for u, z in P]; n = len(P); uv = [(c, 0) for c in U] + [(c, L) for c in U]; f = [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)]; m.add(V, f, uv, 'Netting'); m.add(V, [k[::-1] for k in f], uv, 'Netting')
def lamp(m, p, d, i, tag='KLampa'):
    """explosion-proof bulkhead lamp hanging from an arch"""
    p = np.array(p, float); m.anchor(f'ANCHOR_{tag}_{i:03d}', p - (0, 0, .29))
    if m.lod > 1: m.box(p - (0, 0, .2), (.18, .18, .18), 'LampMine', bottom=True); return
    spin(m, p, (0, 0, -1), [(1e-3, -.10), (.05, -.10), (.055, -.06), (.095, -.045), (.10, -.03), (.10, .035), (.108, .04), (.108, .062), (.085, .068)], 'SteelGreen', 20)
    spin(m, p, (0, 0, -1), [(.084, .066), (.084, .15), (.070, .195), (.040, .222), (1e-3, .23)], 'LampMine', 16); tube(m, [p + (0, 0, .09), p + (0, 0, .30)], .012, 'SteelGrey', 6)
    if m.lod == 0:
        for k in range(6): a = k * math.pi / 3; e = V3(math.cos(a), math.sin(a), 0); tube(m, [p + e * .10 - (0, 0, .06), p + e * .102 - (0, 0, .15), p + e * .085 - (0, 0, .205), p + e * .045 - (0, 0, .238), p - (0, 0, .247)], .0045, 'SteelGrey', 5, up=(.3, .2, .9), caps=False)
        torus(m, p - (0, 0, .15), (0, 0, 1), .102, .0045, 'SteelGrey', 20, 5)
        for a in (.6, 2.7): e = V3(math.cos(a), math.sin(a), 0); spin(m, p + e * .09 + (0, 0, .005), e, [(.02, 0), (.02, .035), (.013, .04), (.013, .06)], 'SteelGreen', 8)
def track(m, P, sleepers=True, start=.35):
    """0.75 m gauge mine track; P = centre line on the floor"""
    R = mk.resample(P, .5 if m.lod == 0 else 1. if m.lod == 1 else 3.)
    for sg in (-1, 1):
        Q = []
        for i, p in enumerate(R): d = norm(R[min(i + 1, len(R) - 1)] - R[max(i - 1, 0)]); r = norm(np.cross(d, (0, 0, 1.))); Q.append(p + r * sg * .40 + (0, 0, .05))
        rail(m, Q)
    if sleepers and m.lod < 2:
        g = np.random.default_rng(int(abs(P[0][0] * 7 + P[0][1] * 13)))
        for p, d, s in along(P, .68, start, .3):
            r = norm(np.cross(d, (0, 0, 1.))); j = g.normal(0, .02, 3); a, b = p - r * (.62 + j[0]) + d * j[1] + (0, 0, .012 + j[2] * .2), p + r * (.62 + j[0]) - d * j[1] + (0, 0, .012)
            bar(m, a, b, .17, .12, 'Timber', c=.018)
            if m.lod == 0:
                for sg in (-1, 1): c = p + r * sg * .40; m.rbox(c + (0, 0, .066), (.17 if abs(d[0]) > .7 else .20, .20 if abs(d[0]) > .7 else .17, .012), .004, 'Rust', n=1); [m.cyl(c + r * t + d * t2 + (0, 0, .07), c + r * t + d * t2 + (0, 0, .10), .016, .020, 'Rust', 6, caps='top') for t, t2 in ((-.065, .03), (.065, -.03))]
def pipeline(m, P, u, z, r, mat, step=6., n=12):
    """pipe along the wall with flanges"""
    R = mk.resample(P, 1. if m.lod < 2 else 4.); Q = [local(p, norm(R[min(i + 1, len(R) - 1)] - R[max(i - 1, 0)]))(u, z) for i, p in enumerate(R)]; tube(m, Q, r, mat, n)
    if m.lod == 0:
        for p, d, s in along(Q, step, .8, .8):
            for t in (-.018, .018): spin(m, p + d * t - d * .009, d, [(r, 0), (r * 1.85, 0), (r * 1.85, .018), (r, .018)], mat, 14)
            e = norm(np.cross(d, (0, 0, 1.))); [bolt(m, p + (e * math.cos(a) + V3(0, 0, math.sin(a))) * r * 1.5 - d * .03, -d, .012, 'SteelGrey') for a in np.arange(4) * math.pi / 2 + .4]
def cables(m, P, u, z, n=4, step=2.0):
    """cables sagging between hooks"""
    H = along(P, step, .3, .3); g = np.random.default_rng(5)
    for k in range(n if m.lod == 0 else 1):
        Q = []; rr = (.022, .016, .019, .013)[k] * (1 if m.lod == 0 else 2.)
        for i, (p, d, s) in enumerate(H):
            a = local(p, d)(u - .03, z - k * .085)
            if i: b = Q[-1]; sag = .05 + .05 * g.random(); Q += [b + (a - b) * t - V3(0, 0, sag * 4 * t * (1 - t)) for t in ((.25, .5, .75) if m.lod == 0 else (.5,))]
            Q.append(a)
        tube(m, Q, rr, ('PlasticBlack', 'DuctYellow', 'PlasticBlack', 'SteelRed')[k], 7)
    if m.lod == 0:
        for p, d, s in H: L = local(p, d); q = L(u + .05 * (1 if u > 0 else -1), z + .06); bar(m, q, q - (0, 0, .42), .03, .008, 'Rust', up=d); [tube(m, [q - (0, 0, .09 + .085 * k), q - (0, 0, .105 + .085 * k) - (L(1, 0) - p) * (.06 if u > 0 else -.06), q - (0, 0, .075 + .085 * k) - (L(1, 0) - p) * (.085 if u > 0 else -.085)], .005, 'Rust', 5, up=d, caps=False) for k in range(4)]
def duct(m, P, u, z, r=.29):
    """spiral-wire ventilation duct under the roof"""
    R = mk.resample(P, .125 if m.lod == 0 else .9 if m.lod == 1 else 4.); Q = []; rad = []
    FRm = [(p, norm(R[min(i + 1, len(R) - 1)] - R[max(i - 1, 0)])) for i, p in enumerate(R)]; n = (20, 10, 6)[m.lod]; V = []; UV = []; g = np.random.default_rng(3); t = TILE['DuctYellow']; run = 0
    for i, (p, d) in enumerate(FRm):
        c = local(p, d)(u, z + .012 * math.sin(i * .9)); e = norm(np.cross(d, (0, 0, 1.))); w = r * (1.0 if m.lod or i % 2 == 0 else .955); sq = 1 - .03 * math.sin(i * .13)
        for j in range(n + 1): a = 2 * math.pi * j / n; V.append(c + e * math.cos(a) * w * (2 - sq) + V3(0, 0, math.sin(a) * w * sq)); UV.append((a * r / t, run / t))
        run += .125
    m.add(V, [(i * (n + 1) + j, (i + 1) * (n + 1) + j, (i + 1) * (n + 1) + j + 1, i * (n + 1) + j + 1) for i in range(len(FRm) - 1) for j in range(n)], UV, 'DuctYellow')
    if m.lod == 0:
        for p, d, s in along(P, 1.0, .5, .5): L = local(p, d); [tube(m, [L(u + a, z + .24), L(u + a * 1.2, z + .55)], .004, 'SteelGrey', 4, up=d, caps=False) for a in (-.16, .16)]
def cut(P, f):
    """stretches of a path where f(point) holds"""
    Q = mk.resample(P, .25); out = []; cur = []
    for i, p in enumerate(Q):
        if f(p): cur.append(p)
        elif cur: out.append(cur + [p]); cur = []
    if cur: out.append(cur)
    def thin(c): k = [c[0]] + [c[i] for i in range(1, len(c) - 1) if np.linalg.norm(np.cross(norm(c[i] - c[i - 1]), norm(c[i + 1] - c[i]))) > 1e-4 or i % 8 == 0] + [c[-1]]; return k
    return [thin(c) for c in out if len(c) > 2]
def in_sector(k):
    def f(p):
        c = np.array([p]); 
        for i, (n, g) in enumerate(SECTORS):
            if g(c)[0]: return i == k
        return False
    return f
TRK = -.45      # the track keeps to the left wall, people walk on the right
def offs(P, u): return [local(p, norm(np.array(P[min(i + 1, len(P) - 1)]) - np.array(P[max(i - 1, 0)])))(u, 0) for i, p in enumerate([np.array(q, float) for q in P])]
def gallery(k):
    def f(m):
        rock_part(m, 'level', k); sec = in_sector(k); PP = [np.array(p, float) for p in G1]; n0 = {0: 0, 1: 20, 2: 40, 3: 60, 4: 90, 5: 110, 6: 130, 7: 150, 8: 170}[k]
        room = lambda p: p[0] < 62.2 or p[1] > FACE_Y - 7.4 or abs(p[1] - DY) < 3.7
        sup = [q for q in along(PP, 1.0, .5, .5) if sec(q[0]) and not room(q[0]) and not (abs(q[0][0] - ROOM[0]) < 2.7 and q[0][1] < -10)]
        for p, d, s in sup: arch(m, p, d)
        for (p, d, s), (q, e, t) in zip(sup[:-1], sup[1:]):
            if t - s < 1.2: netting(m, p, q, d)
        if m.lod < 2:
            for (p, d, s), (q, e, t) in zip(sup[:-1], sup[1:]):      # spacers between the arches
                if t - s < 1.2: [tube(m, [local(p, d)(u, z), local(q, e)(u, z)], .018, 'Rust', 6, caps=False) for u, z in ((-2.17, .8), (2.17, .8), (-1.9, 2.4), (1.9, 2.4), (0, 3.28))]
        for S in cut(PP, lambda p: sec(p) and p[0] > 59.5 and p[1] < FACE_Y - 1.1): track(m, offs(S, TRK))
        for S in cut(PP, lambda p: sec(p) and p[0] > 61.5 and p[1] < FACE_Y - 6): pipeline(m, S, 2.02, .92, .075, 'SteelRed'); pipeline(m, S, 2.05, .68, .055, 'SteelGreen', 5.); cables(m, S, 2.04, 2.15 if m.lod == 0 else 2.0)
        for S in cut(PP, lambda p: sec(p) and p[0] > 61. and p[1] < FACE_Y - 4.6): duct(m, S, 1.05, 2.78)
        for i, (p, d, s) in enumerate([q for q in along(PP, 6.0, 9, 9) if sec(q[0])]): lamp(m, local(p, d)(-.75, 2.92), d, n0 + i)
    return f
def drift(k):
    """inclined drift, 14.4 m piece"""
    def f(m):
        rock_part(m, 'decline', k); a, b = 50 + 14.4 * k, min(50 + 14.4 * (k + 1), 107.5); z = lambda x: -(x - 52) * TAN if x < DEC_END else LV; d = norm(V3(1, 0, -TAN)); P = [V3(x, DY, z(x)) for x in (max(a, 52.6), b)]; n = 8 if k else 7
        sup = [(V3(x, DY, z(x)), V3(1, 0, 0)) for x in np.arange(math.ceil(max(a, 52.9) - .5) + .5, b, 1.0)]
        for p, e in sup: arch(m, p, e)
        for (p, e), (q, e2) in zip(sup[:-1], sup[1:]): netting(m, p, q, e)
        if sup and k < 3: q = sup[-1][0]; netting(m, q, q + V3(1, 0, -TAN), V3(1, 0, 0))
        pipeline(m, P, -2.02, 1.55, .075, 'SteelRed'); cables(m, P, -2.04, 2.25); [lamp(m, V3(x, DY + .9, z(x) + 2.9), d, 200 + k * 4 + i) for i, x in enumerate(np.arange(a + 3.5, b, 6.0))]
        walkway(m, max(a, 52.2), b, z)
    return f
def walkway(m, a, b, z):
    """timber cleat walk with a handrail on the north side of the drift"""
    y = DY + 1.12; w = 1.25; P = lambda x, yy, h: V3(x, yy, z(x) + h)
    for sg in (-1, 1): bar(m, P(a, y + sg * .5, .09), P(b, y + sg * .5, .09), .10, .12, 'Timber')
    n = max(1, int((b - a) / (.20 if m.lod == 0 else 2.4)))
    if m.lod == 0:
        g = np.random.default_rng(int(a * 10))
        for i in range(n): x = a + (b - a) * (i + .5) / n; j = g.normal(0, .012, 3); bar(m, P(x + j[0], y - w / 2 + j[1], .17), P(x - j[0], y + w / 2 + j[1], .17 + j[2] * .3), .185, .035, 'Timber', up=(TAN, 0, 1), c=.006)
        for x in np.arange(a + .3, b, .6): bar(m, P(x, y - .5, .205), P(x, y + .5, .205), .05, .035, 'Timber', up=(TAN, 0, 1), c=.006)
    else: bar(m, P(a, y, .17), P(b, y, .17), w, .04, 'Timber')
    if m.lod < 2:
        yy = y - .68
        for x in np.arange(a + .4, b, 2.0): tube(m, [P(x, yy, .05), P(x, yy, 1.1)], .022, 'SteelYellow', 8)
        for h in (1.1, .58): tube(m, [P(a, yy, h), P(b, yy, h)], .022, 'SteelYellow', 8)

# ------------------------------------------------------------------ belt conveyor, one straight line from the tipple to the silo
BX0, BX1 = -1.2, 107.4; ZB = lambda x: -(x - 52) * TAN + .78; BD = norm(V3(1, 0, -TAN)); SILO = (-2., 22.)
B = lambda x, y, h: V3(x, BY + y, ZB(x)) + norm(V3(TAN, 0, 1)) * h          # point of the conveyor: x along, y across, h above the centre roller
TROUGH = [(-.60, .235), (-.38, .115), (-.19, .012), (0, 0), (.19, .012), (.38, .115), (.60, .235)]
def rollers(m, x, top=True):
    """troughing idler: three rollers on a frame"""
    if m.lod == 0:
        for a, b in (((-.58, .17), (-.215, -.055)), ((-.20, -.065), (.20, -.065)), ((.215, -.055), (.58, .17))): p, q = B(x, *a), B(x, *b); tube(m, [p, q], .050, 'SteelGrey', 10); e = norm(q - p); [spin(m, c, d, [(.013, -.02), (.013, .03), (.036, .031), (.036, -.001)], 'PlasticBlack', 8) for c, d in ((p, -e), (q, e))]
        bar(m, B(x + .07, -.66, -.17), B(x + .07, .66, -.17), .05, .05, 'SteelYellow'); [bar(m, B(x + .07, y, -.17), B(x + .07, y * 1.02, h), .045, .012, 'SteelYellow', up=BD) for y, h in ((-.62, .20), (-.21, -.05), (.21, -.05), (.62, .20))]
    elif m.lod == 1: tube(m, [B(x, -.58, .15), B(x, -.2, -.06), B(x, .2, -.06), B(x, .58, .15)], .05, 'SteelGrey', 6)
def conveyor(m, x0, x1, legs=True):
    for y in (-.66, .66): sweep(m, [(-.03, -.10), (.03, -.10), (.03, -.088), (-.018, -.088), (-.018, .088), (.03, .088), (.03, .10), (-.03, .10)] if m.lod == 0 else rect(.05, .2), [B(x0, y, -.27), B(x1, y, -.27)], 'SteelYellow', caps=m.lod == 0)
    for x in np.arange(math.ceil(x0 / 1.25) * 1.25, x1, 1.25 if m.lod == 0 else 2.5): rollers(m, x)
    for x in np.arange(math.ceil(x0 / 3) * 3 + .4, x1, 3.0):
        if m.lod < 2: tube(m, [B(x, -.60, -.52), B(x, .60, -.52)], .045, 'SteelGrey', 8)
        if legs: [bar(m, V3(x, BY + y, ZB(x) - .78), B(x, y, -.37), .06, .06, 'SteelYellow') for y in (-.66, .66)]
def belt(m):
    """the moving belt itself; texture runs along v"""
    st = .625 if m.lod == 0 else 8.; n = max(2, int((BX1 - BX0) / st)); X = np.linspace(BX0, BX1, n); t = TILE['Belt']; L = [(x - BX0) / math.cos(SLOPE) for x in X]; w = len(TROUGH); cu = [0.]
    for a, b in zip(TROUGH[:-1], TROUGH[1:]): cu.append(cu[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    V = [B(x, y, h + .006 - (.010 * (i % 2) if m.lod == 0 else 0)) for i, x in enumerate(X) for y, h in TROUGH]; UV = [(c / t, l / t) for l in L for c in cu]; f = [(i * w + j, (i + 1) * w + j, (i + 1) * w + j + 1, i * w + j + 1) for i in range(n - 1) for j in range(w - 1)]; m.add(V, f, UV, 'Belt'); m.add([v - norm(V3(TAN, 0, 1)) * .012 for v in V], [q[::-1] for q in f], UV, 'Belt')
    X = (BX0, BX1); V = [B(x, y, -.47) for x in X for y in (-.58, .58)]; l = (BX1 - BX0) / math.cos(SLOPE) / t; u = 1.16 / t; m.add(V, [(0, 2, 3, 1)], [(0, 0), (u, 0), (0, -l), (u, -l)], 'Belt'); m.add([v - (0, 0, .012) for v in V], [(1, 3, 2, 0)], [(0, 0), (u, 0), (0, -l), (u, -l)], 'Belt')
    for x, r in ((BX1 + .05, .24), (BX0 - .05, .24)):      # the belt wraps the drums
        a0, a1 = (-math.pi / 2, math.pi / 2) if x > 50 else (math.pi / 2, 3 * math.pi / 2); N_ = norm(V3(TAN, 0, 1)); c = B(x, 0, -.235); k = 12 if m.lod == 0 else 5; V = []; UV = []
        for i in range(k + 1): a = a0 + (a1 - a0) * i / k; e = BD * math.cos(a) + N_ * math.sin(a); V += [c + e * r + V3(0, y, 0) for y in (-.58, .58)]; UV += [(0, r * (a - a0) / t), (u, r * (a - a0) / t)]
        m.add(V, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(k)], UV, 'Belt')
_h = None
def lumps(u, v):
    """height 0..1 of the photographed broken stone at texture coordinates"""
    global _h
    if _h is None:
        from PIL import Image; _h = np.asarray(Image.open('/home/claude/work/real/src/gray_rocks/disp.jpg').convert('L').resize((1024, 1024)), F) / 255
    from scipy import ndimage as ndi; u = np.asarray(u, float) * 2 % 1 * 1024; v = (1 - np.asarray(v, float) * 2 % 1) * 1024; return ndi.map_coordinates(_h, [v, u], order=1, mode='grid-wrap')
LOAD_P = 1.8          # the heap repeats every 1.8 m, so the script slides it along and jumps back unseen
def load(m):
    """coal riding on the belt"""
    TILE['BeltLoad'] = LOAD_P; st = (.06, .30, 1.8)[m.lod]; L = (BX1 - .9 - BX0 + .5) / math.cos(SLOPE); n = int(L / st) + 1; k = (13, 6, 3)[m.lod]; W = .44; Y = np.linspace(-W, W, k); S = np.arange(n) * st; N_ = norm(V3(TAN, 0, 1)); SS_, YY = np.meshgrid(S, Y, indexing='ij'); uu, vv = YY / LOAD_P + .31, SS_ / LOAD_P; h = lumps(uu, vv); g = np.random.default_rng(9); per = int(round(LOAD_P / st)); wob = np.tile(np.convolve(np.tile(g.random(per), 3), np.ones(5) / 5, 'same')[per:2 * per], n // per + 2)[:n] if per > 5 else np.zeros(n)
    bed = np.interp(np.abs(YY), [0, .19, .38, .6], [0, .012, .115, .235]); H = np.maximum(bed + .004, .05 + (.17 + .05 * wob[:, None]) * (1 - (np.abs(YY) / W) ** 2.2) + .085 * (h - .45) * (1 - (np.abs(YY) / W) ** 4)); V = [BD * s + V3(0, y, 0) + N_ * z for s, y, z in zip(SS_.ravel(), YY.ravel(), H.ravel())]; m.add(V, [(i * k + j, (i + 1) * k + j, (i + 1) * k + j + 1, i * k + j + 1) for i in range(n - 1) for j in range(k - 1)], [(a, b) for a, b in zip(uu.ravel(), vv.ravel())], 'BeltLoad')
def BeltUnder(m):
    conveyor(m, 52.5, BX1 - .3)
    # tail drum, scraper, bearings
    c = B(BX1 + .05, 0, -.235); tube(m, [c - (0, .62, 0), c + (0, .62, 0)], .235, 'SteelGrey', 24)
    for y in (-.75, .75): m.rbox(c + (0, y, -.14), (.34, .12, .28), .03, 'SteelGreen', n=2); bar(m, c + (-.3, y, -.16), c + (.55, y, -.16), .10, .10, 'SteelYellow'); bar(m, c + (.3, y, -.20), V3(c[0] + .3, c[1] + y, LV), .10, .10, 'SteelYellow')
FEED = [(110.70, .16), (109.75, .16), (106.35, .16 + 3.4 * .58)]; FY = BY - .2          # drag conveyor: x, height above the floor
def Tipple(m):
    """tipping point: the tubs tip into a steel hopper on the floor, a drag conveyor lifts the coal to the belt"""
    Q = [V3(x, FY, LV + z) for x, z in FEED]; E = V3(0, 1, 0)
    def P(s, y, h):       # s along the trough from the lower end, y across, h above the plate
        l0 = Q[0][0] - Q[1][0]
        if s <= l0: return Q[0] + V3(-s, y, h)
        d = norm(Q[2] - Q[1]); n = V3(-d[2] * d[0] / abs(d[0]) * 1, 0, abs(d[0])); n = norm(V3(d[2], 0, -d[0])); return Q[1] + d * (s - l0) + V3(0, y, 0) + n * h
    l0 = Q[0][0] - Q[1][0]; L = l0 + float(np.linalg.norm(Q[2] - Q[1])); S = [0., l0, L]
    for a, b in ((-.05, l0), (l0, L)):        # trough: plate, lining, side walls with a rolled edge
        p = lambda s, y, h: P(max(s, 0), y, h) + (V3(.05, 0, 0) if s < 0 else 0)
        m.quad(p(a, .40, -.01), p(b, .40, -.01), p(b, -.40, -.01), p(a, -.40, -.01), 'Rust'); m.quad(p(a, -.40, -.05), p(b, -.40, -.05), p(b, .40, -.05), p(a, .40, -.05), 'SteelYellow')
        for sg in (-1, 1): bar(m, p(a, sg * .42, .10), p(b, sg * .42, .10), .035, .32, 'SteelYellow', up=(0, 0, 1) if b <= l0 else norm(V3(.58, 0, 1))); bar(m, p(a, sg * .445, .25), p(b, sg * .445, .25), .09, .03, 'SteelYellow', up=(0, 0, 1) if b <= l0 else norm(V3(.58, 0, 1))); bar(m, p(a, sg * .445, -.07), p(b, sg * .445, -.07), .09, .05, 'SteelYellow', up=(0, 0, 1) if b <= l0 else norm(V3(.58, 0, 1)))
    if m.lod < 2:
        for s in np.arange(l0 + .55, L - .2, .62): [bar(m, P(s, sg * .46, -.05), P(s, sg * .46, .24), .05, .05, 'SteelYellow', up=(1, 0, 0)) for sg in (-1, 1)]
    # hopper round the lower end: low lip on the track side, sloping cheeks
    x1, x0 = 110.86, 109.10; zt = LV + 1.28
    for a, b in ((V3(x1, FY - .98, LV), V3(x1, FY + .98, LV)),): m.quad(a, b, b + (0, 0, .50), a + (0, 0, .50), 'Rust'); m.quad(b - (.014, 0, 0), a - (.014, 0, 0), a + (-.014, 0, .50), b + (-.014, 0, .50), 'Rust'); bar(m, a + (-.03, 0, .47), b + (-.03, 0, .47), .05, .05, 'SteelYellow')
    for sg in (-1, 1):
        y0, y1 = FY + sg * .41, FY + sg * .98; slope = lambda x: LV + (.38 if x > 109.75 else .38 + (109.75 - x) * .58); A, B_, C, D, F_ = V3(x1, y0, slope(x1)), V3(109.75, y0, slope(109.75)), V3(x0, y0, slope(x0)), V3(x0, y1, zt), V3(x1, y1, zt)
        H = V3(109.75, y1, zt); n = norm(np.cross(D - A, F_ - A)) * .012
        for q in ((A, B_, H, F_), (B_, C, D, H)): q = list(q); m.quad(*q, 'Rust'); m.quad(*[p for p in q[::-1]], 'Rust')
        bar(m, F_, D, .07, .07, 'SteelYellow'); bar(m, V3(x1, y1, LV), F_, .08, .08, 'SteelYellow', up=(1, 0, 0)); bar(m, V3(x0, y1, LV), D, .08, .08, 'SteelYellow', up=(1, 0, 0)); bar(m, D, C, .05, .05, 'SteelYellow')
        m.quad(V3(x1, y1, LV + .48), V3(x1, y0, LV + .48), V3(x1, y0, LV + .50), V3(x1, y1, zt), 'Rust'); m.quad(V3(x1, y1, zt), V3(x1, y0, LV + .50), V3(x1, y0, LV + .48), V3(x1, y1, LV + .48), 'Rust')
        if m.lod < 2: [bar(m, V3(x, y1, zt), V3(x, y0, slope(x)), .04, .05, 'Rust') for x in (110.3, 109.75)]; [m.rbox((x, y1, LV - .01), (.22, .22, .03), .006, 'Rust', n=1) for x in (x0, x1)]
    # head: drive drum in a housing, motor with gearbox, discharge skirt over the belt
    h = P(L, 0, .06); d = norm(Q[2] - Q[1]); tube(m, [h - E * .50, h + E * .50], .05, 'SteelGrey', 14); tube(m, [h - E * .36, h + E * .36], .15, 'SteelGrey', 20)
    for sg in (-1, 1): m.rbox(tuple(h + V3(.05, sg * .47, -.20)), (.44, .05, .44), .04, 'SteelGreen', n=2); spin(m, tuple(h + E * sg * .50), (0, sg, 0), [(.085, 0), (.085, .05), (.05, .07), (1e-3, .07)], 'SteelGrey', 18)
    m.rbox((h[0] + .08, FY - .80, h[2] - .24), (.46, .38, .44), .05, 'SteelGreen', n=3); tube(m, [(h[0] + .30, FY - .80, h[2] + .02), (h[0] + .86, FY - .80, h[2] + .02 - .33)], .15, 'SteelGreen', 24); bar(m, (h[0] - .1, FY - .80, h[2] - .30), (h[0] + .9, FY - .80, h[2] - .66), .34, .05, 'SteelYellow')
    if m.lod == 0: [torus(m, (h[0] + .36 + i * .05, FY - .80, h[2] - .015 - i * .0295), (1, 0, -.59), .152, .007, 'SteelGreen', 20, 5) for i in range(9)]
    for (ya, yb) in ((-.47, -.47), (.47, .47)):        # skirts that guide the coal down to the belt
        a = h + V3(-.62, ya, .10); b = h + V3(.22, yb, .10); lo = V3(0, .05 * (1 if ya < 0 else -1), -.72); m.quad(a, b, b + lo, a + lo, 'Rust'); m.quad(a + lo, b + lo, b, a, 'Rust')
    a = h + V3(-.62, -.47, .10); b = h + V3(-.62, .47, .10); m.quad(a, b, b + (0, -.05, -.72), a + (0, .05, -.72), 'Belt'); m.quad(a + (0, .05, -.72), b + (0, -.05, -.72), b, a, 'Belt'); [bar(m, h + V3(-.62, y, .10), h + V3(.22, y, .10), .05, .05, 'SteelYellow') for y in (-.47, .47)]; bar(m, a, b, .05, .05, 'SteelYellow')
    for s in (l0 + 1.35, L - .15):          # legs beside the belt
        c = P(s, 0, -.08)
        for sg in (-1, 1): bar(m, V3(c[0], FY + sg * .98 + .1, LV), V3(c[0], FY + sg * .98 + .1, c[2] - .05), .10, .10, 'SteelYellow', up=(1, 0, 0)); m.rbox((c[0], FY + sg * .98 + .1, LV - .01), (.24, .24, .03), .006, 'Rust', n=1)
        bar(m, V3(c[0], FY - .95, c[2] - .05), V3(c[0], FY + 1.15, c[2] - .05), .10, .10, 'SteelYellow')
    # switch box with an emergency stop on a post
    px, py = 108.95, FY + 1.75; bar(m, (px, py, LV), (px, py, LV + 1.25), .07, .07, 'SteelGrey', up=(1, 0, 0)); m.rbox((px, py, LV + 1.05), (.26, .16, .36), .025, 'SteelYellow', n=2)
    for z, c in ((1.33, 'SteelGreen'), (1.20, 'SteelRed')): spin(m, (px, py + .08, LV + z), (0, 1, 0), [(.032, 0), (.032, .016), (.022, .030), (1e-3, .034)], c, 16)
    m.anchor('ANCHOR_Wysyp', V3(110.15, FY, LV + .45), 0); m.anchor('ANCHOR_Wozek_Wysyp', V3(GX + TRK, FY, LV), math.pi / 2); m.anchor('ANCHOR_Tasma_Zasyp', h + V3(-.2, 0, -.05), 0); m.anchor('ANCHOR_Gornik_Wysyp', V3(px + .1, py + .75, LV), -math.pi / 2); lamp(m, V3(109.2, FY + 1.9, LV + 3.2), BD, 300); lamp(m, V3(109.2, FY - 1.9, LV + 3.2), BD, 301)
def Flight(m):
    """one scraper bar of the drag conveyor, origin on the plate; it moves along +x of its own frame"""
    m.rbox((0, 0, .004), (.045, .76, .085), .012, 'Rust', n=2)
    for y in (-.30, .30):
        m.rbox((0, y, .085), (.11, .07, .022), .006, 'SteelGrey', n=1)
        if m.lod == 0: [torus(m, (x, y, .075), (0, 0, 1) if k % 2 else (0, 1, 0), .034, .0095, 'SteelGrey', 10, 6) for k, x in enumerate(np.arange(-.20, .21, .0667))]
        elif m.lod == 1: bar(m, (-.22, y, .075), (.22, y, .075), .05, .05, 'SteelGrey')
def FlightCoal(m):
    """the coal one scraper bar pushes ahead of it"""
    k = (13, 7, 4)[m.lod]; w = (19, 9, 5)[m.lod]; X = np.linspace(.0, .42, k); Y = np.linspace(-.385, .385, w); XX, YY = np.meshgrid(X, Y, indexing='ij'); q = np.sin(np.pi * np.clip(XX / .42, 0, 1)) ** .7 * (1 - (np.abs(YY) / .40) ** 4); uu, vv = XX / 1.8 + .6, YY / 1.8 + .13; z = .17 * q + .10 * (lumps(uu, vv) - .45) * np.clip(q * 2, 0, 1); m.add(np.stack([XX, YY, z], -1).reshape(-1, 3), [(i * w + j, (i + 1) * w + j, (i + 1) * w + j + 1, i * w + j + 1) for i in range(k - 1) for j in range(w - 1)], list(zip(uu.ravel(), vv.ravel())), 'BeltLoad')
def HopperCoal(m):
    """heap in the hopper, origin on the plate; the script scales its height"""
    k = (30, 14, 5)[m.lod]; X = np.linspace(-.66, .68, k); Y = np.linspace(-.93, .93, k); XX, YY = np.meshgrid(X, Y, indexing='ij'); lo = np.clip((np.abs(YY) - .41) / .57 * .90 + .22, 0, 2) * (np.abs(YY) > .41) + np.clip(-.41 - XX, 0, 1) * .58; r = np.sqrt((XX / 1.0) ** 2 + (YY / 1.35) ** 2); uu, vv = XX / 1.8 + .3, YY / 1.8 + .7; z = .80 * (1 - r ** 1.6 * .62) + .12 * (lumps(uu, vv) - .45); z = np.maximum(z, 0); m.add(np.stack([XX, YY, z], -1).reshape(-1, 3), [(i * k + j, (i + 1) * k + j, (i + 1) * k + j + 1, i * k + j + 1) for i in range(k - 1) for j in range(k - 1)], list(zip(uu.ravel(), vv.ravel())), 'BeltLoad')
def CoalFace(m):
    """end of the gallery: broken coal at the foot of the seam, loading chute above the track, timber props"""
    g = np.random.default_rng(21); zc = LV
    k = (46, 18, 7)[m.lod]; X = np.linspace(GX - 4.6, GX + 3.6, k); Y = np.linspace(FACE_Y - 3.4, FACE_Y + 1.9, k); XX, YY = np.meshgrid(X, Y, indexing='ij'); foot = np.clip((YY - (FACE_Y - 2.3) - .55 * np.sin(XX * 1.3)) / 3.1, 0, 1); z = 1.45 * foot ** 1.35 * (1 + .25 * np.sin(XX * 1.9 + 1)); z *= 1 - .97 * np.exp(-(np.abs(XX - (GX + TRK)) / .98) ** 3) * np.clip((FACE_Y + .6 - YY) / 1.0, 0, 1); uu, vv = XX / 3.6, YY / 3.6; z += .17 * (lumps(uu, vv) - .5) * np.clip(z * 6, 0, 1) - .03 - .16 * np.clip(1 - (YY - (FACE_Y - 3.4) - .30 - .28 * np.sin(XX * 2.1 + .6) - .10 * np.sin(XX * 6.3)) / .45, 0, 1); V = np.stack([XX, YY, zc + z], -1).reshape(-1, 3); m.add(V, [(i * k + j, (i + 1) * k + j, (i + 1) * k + j + 1, i * k + j + 1) for i in range(k - 1) for j in range(k - 1)], list(zip(uu.ravel(), vv.ravel())), 'Coal')
    if m.lod < 2:
        for i in range(70 if m.lod == 0 else 24):      # single lumps
            x = GX - 3.6 + 6.4 * g.random(); y = FACE_Y - 3.2 + 1.6 * g.random() ** .6; r = .05 + .13 * g.random() ** 2; rockling(m, V3(x, y, zc + r * .45), r, g, 'CoalSeam') if abs(x - GX - TRK) > .95 else None
    for x, y in ((GX - 3.7, FACE_Y - 2.6), (GX - 3.5, FACE_Y - 5.6), (GX + 2.9, FACE_Y - 2.9), (GX + 2.9, FACE_Y - 5.8), (GX - .4 - 2.2, FACE_Y - 1.2), (GX + 1.3, FACE_Y - 1.1)): prop(m, x, y, LV, 3.55, g)
    for y in (FACE_Y - 2.75, FACE_Y - 5.7): log(m, V3(GX - 4.3, y, LV + 3.58), V3(GX + 3.4, y, LV + 3.62), .12, g)
    # chute from the upper level
    cx, cy = GX + TRK, FACE_Y - 6.24; zt = LV + 4.3; zb = LV + 1.95
    for i in range(4):
        a = [(-.75, -.55), (.75, -.55), (.75, .8), (-.75, .8)]; b = [(-.36, -.42), (.36, -.42), (.36, .1), (-.36, .1)]; A, C = V3(cx + a[i][0], cy + a[i][1], zt), V3(cx + a[(i + 1) % 4][0], cy + a[(i + 1) % 4][1], zt); D, E = V3(cx + b[i][0], cy + b[i][1], zb), V3(cx + b[(i + 1) % 4][0], cy + b[(i + 1) % 4][1], zb); m.quad(D, E, C, A, 'Rust'); m.quad(E, D, A, C, 'Rust'); bar(m, A, D, .06, .06, 'SteelYellow'); bar(m, D, E, .06, .07, 'SteelYellow')
    m.anchor('ANCHOR_Zsyp', V3(cx, cy - .16, zb - .05), 0); m.anchor('ANCHOR_Wozek_Zaladunek', V3(cx, cy - .16, LV), math.pi / 2); m.anchor('ANCHOR_Gornik_Przodek_0', V3(GX - 2.9, FACE_Y - 3.6, LV), math.radians(95)); m.anchor('ANCHOR_Gornik_Przodek_1', V3(GX + 1.7, FACE_Y - 3.7, LV), math.radians(85)); m.anchor('ANCHOR_Gornik_Przodek_2', V3(GX + 1.3, FACE_Y - 6.4, LV), math.radians(200)); [m.rbox((GX + TRK + sg * .40, FACE_Y - .68, LV + .05), (.16, .30, .62), .03, 'Rust', n=2) for sg in (-1, 1)]; bar(m, V3(GX + TRK - .62, FACE_Y - .85, LV + .48), V3(GX + TRK + .62, FACE_Y - .85, LV + .48), .16, .24, 'Timber')
    for i, p in enumerate(((GX - 2.6, FACE_Y - 3.9, LV + 3.35), (GX + 1.9, FACE_Y - 4.1, LV + 3.35), (GX + 1.0, FACE_Y - 6.9, LV + 3.3))): lamp(m, V3(*p), V3(0, 1, 0), 310 + i)
def rockling(m, p, r, g, mat):
    """one broken lump: hull of random points, flat faces and sharp edges like real broken coal"""
    from scipy.spatial import ConvexHull; n = (26, 13, 8)[m.lod]; q = g.normal(size=(n, 3)); q /= np.linalg.norm(q, axis=1, keepdims=True); q *= (.78 + .30 * g.random((n, 1))) * r * np.array([1.15, .9, .72]); a = g.random() * 6.283; c, s_ = math.cos(a), math.sin(a); q = q @ np.array([[c, -s_, 0], [s_, c, 0], [0, 0, 1.]]); h = ConvexHull(q); t = TILE[mat]; u0 = g.random(2)
    for T, e in zip(h.simplices, h.equations):
        A, B_, C = q[T]; N_ = e[:3]; T = T if np.dot(np.cross(B_ - A, C - A), N_) > 0 else T[::-1]; k = int(np.argmax(np.abs(N_))); ax = [i for i in range(3) if i != k]; m.add(q[T] + np.array(p, float), [(0, 1, 2)], [(u0[0] + q[v][ax[0]] / t, u0[1] + q[v][ax[1]] / t) for v in T], mat)
def log(m, a, b, r, g, mat='Bark', ends='Timber'):
    """round timber, slightly bent and tapered"""
    a, b = np.array(a, float), np.array(b, float); d = norm(b - a); e = norm(np.cross(d, (0, .3, 1))); f = np.cross(d, e); k = 9 if m.lod == 0 else 2; n = (14, 8, 6)[m.lod]; V = []; UV = []; t = TILE[mat]; L = np.linalg.norm(b - a); w = g.random(3) * 6; u0 = g.random()
    for i in range(k + 1):
        s = i / k; c = a + (b - a) * s + (e * math.sin(s * 3 + w[0]) + f * math.sin(s * 2.3 + w[1])) * .018 * (m.lod == 0)
        for j in range(n + 1): q = 2 * math.pi * (j % n) / n; rr = r * (1 - .10 * s) * (1 + .03 * math.sin(3 * q + w[2] + s * 4)); V.append(c + (e * math.cos(q) + f * math.sin(q)) * rr); UV.append((u0 + j / n * max(.5, round(2 * math.pi * r / t * 2) / 2), s * L / t))
    m.add(V, [(i * (n + 1) + j, i * (n + 1) + j + 1, (i + 1) * (n + 1) + j + 1, (i + 1) * (n + 1) + j) for i in range(k) for j in range(n)], UV, mat); m.add(V[:n], [tuple(range(n))[::-1]], [(.5 + math.cos(q) * r, .5 + math.sin(q) * r) for q in np.arange(n) * 2 * math.pi / n], ends); m.add(V[k * (n + 1):k * (n + 1) + n], [tuple(range(n))], [(.5 + math.cos(q) * r, .5 + math.sin(q) * r) for q in np.arange(n) * 2 * math.pi / n], ends)
def prop(m, x, y, z, h, g): log(m, V3(x, y, z - .05), V3(x + g.normal(0, .03), y + g.normal(0, .03), z + h), .11, g); bar(m, V3(x - .32, y, z + h + .02), V3(x + .32, y, z + h + .02), .22, .08, 'Timber')
def Workshop(m):
    """side chamber: bench, shelves, rescue and first-aid point; its own timber sets"""
    x, y = ROOM[0], ROOM[1] - .6; g = np.random.default_rng(8)
    for yy in (y - 2.4, y - .1, y + 2.3):
        for sg in (-1, 1): log(m, V3(x + sg * 3.1, yy, LV - .05), V3(x + sg * 3.05, yy, LV + 2.68), .12, g)
        log(m, V3(x - 3.4, yy, LV + 2.78), V3(x + 3.4, yy, LV + 2.80), .13, g)
    if m.lod < 2:
        for i in range(9): bar(m, V3(x - 3.2 + i * .8, y - 2.9, LV + 2.93), V3(x - 3.2 + i * .8 + g.normal(0, .03), y + 2.9, LV + 2.93), .24, .05, 'Timber')
    # bench along the back wall
    by = y + 2.45
    for i in range(4): bar(m, V3(x - 1.9, by - .28 + i * .19, LV + .86), V3(x + 1.5, by - .28 + i * .19, LV + .86), .18, .06, 'Timber')
    for sx in (-1.75, -.2, 1.35):
        for sy in (-.25, .28): bar(m, V3(x + sx, by + sy, LV), V3(x + sx, by + sy, LV + .83), .09, .09, 'Timber')
        bar(m, V3(x + sx, by - .28, LV + .25), V3(x + sx, by + .3, LV + .25), .05, .09, 'Timber')
    bar(m, V3(x - 1.75, by, LV + .28), V3(x + 1.35, by, LV + .28), .4, .04, 'Timber')
    for sx in (-2.95, 2.95): m.rbox((x + sx, -11.78, LV - .14), (.50, .50, 3.16), .03, 'BrickOld', n=2)
    steel(m, (x - 3.3, -11.78, LV + 3.14), (x + 3.3, -11.78, LV + 3.14), .24, 'Rust')
    for yy in np.arange(-15.6, -11.9, .46): steel(m, (x - 2.9, yy, LV + 3.36), (x + 2.9, yy, LV + 3.36), .10, 'Rust') if int(round((yy + 15.6) / .46)) % 3 == 0 else (bar(m, V3(x - 3.0, yy, LV + 3.44), V3(x + 3.0, yy, LV + 3.44), .30, .05, 'Timber') if m.lod < 2 else None)
    m.anchor('ANCHOR_Warsztat', V3(x, y - .4, LV), math.radians(90)); m.anchor('ANCHOR_Gornik_Warsztat', V3(x - .6, by - .75, LV), math.radians(90)); lamp(m, V3(x, y + .6, LV + 2.72), V3(1, 0, 0), 320)

def wheel(m, c, ax, r, w, mat='Rust', spokes=True):
    """small flanged mine wheel, axle along ax"""
    spin(m, c, ax, [(r * .30, -w * .5), (r * .86, -w * .5), (r * .88, -w * .46), (r, -w * .42), (r * .985, w * .42), (r * .96, w * .5), (r * .80, w * .5), (r * .78, w * .2), (r * .34, w * .2), (r * .32, w * .75), (r * .18, w * .80), (1e-3, w * .8)], mat, 24); spin(m, c, ax, [(r * 1.0, -w * .42), (r * 1.17, -w * .46), (r * 1.18, -w * .60), (r * .86, -w * .62), (1e-3, -w * .62)][::-1], mat, 24)
def tub_shell(m, L, W, H, z, t=.012, mat='Rust', paint='SteelGreen'):
    """rounded tub body, open at the top, with wall thickness"""
    k = (9, 5, 3)[m.lod]; prof = [(-W / 2, H)] + [(-W / 2 + .30 * (1 - math.cos(a)), .34 * (1 - math.sin(a))) for a in np.linspace(0, math.pi / 2, k)] + [(W / 2 - .30 * (1 - math.cos(a)), .34 * (1 - math.sin(a))) for a in np.linspace(math.pi / 2, 0, k)] + [(W / 2, H)]
    def ring(ins, flat): out = []; return [(u * (1 - 2 * ins / W), max(h, ins) if h < H else h) for u, h in prof]
    O, I = ring(0, 0), ring(t, 0); n = len(O); tt = TILE[paint]; cu = np.concatenate([[0], np.cumsum([math.hypot(O[i + 1][0] - O[i][0], O[i + 1][1] - O[i][1]) for i in range(n - 1)])])
    xs = [-L / 2, -L / 2 + .02, L / 2 - .02, L / 2]
    for P, mt, flip, xa, xb in ((O, paint, False, -L / 2, L / 2), (I, mat, True, -L / 2 + t, L / 2 - t)):
        V = [(x, u, z + h) for x in (xa, xb) for u, h in P]; f = [(j, j + 1, n + j + 1, n + j) for j in range(n - 1)]; m.add(V, f if not flip else [q[::-1] for q in f], [(x / tt, c / tt) for x in (xa, xb) for c in cu], mt)
        for x, fl in ((xa, flip), (xb, not flip)): V = [(x, u, z + h) for u, h in P]; q = tuple(range(n)); m.add(V, [q[::-1] if not fl else q], [(u / tt, (z + h) / tt) for u, h in P], mt)
def Cart_frame(m):
    """underframe of a 1.2 m3 mine tub; origin on the floor between the axles"""
    for y in (-.25, .25): sweep(m, [(-.02, -.06), (.045, -.06), (.045, -.050), (-.010, -.050), (-.010, .050), (.045, .050), (.045, .06), (-.02, .06)] if m.lod == 0 else rect(.06, .12), [(-.86, y, .40), (.86, y, .40)], 'Rust')
    for x in (-.80, 0, .80): bar(m, (x, -.27, .40), (x, .27, .40), .07, .10, 'Rust')
    for x in (-.42, .42):
        tube(m, [(x, -.47, .165 + .05), (x, .47, .215)], .028, 'SteelGrey', 10)
        for y in (-.25, .25): m.rbox((x, y, .17), (.17, .09, .19), .02, 'Rust', n=2)
    for sx in (-1, 1):       # buffers and couplings
        m.rbox((sx * .90, 0, .33), (.08, .34, .15), .03, 'Rust', n=2); tube(m, mk.bend([(sx * .93, -.05, .40), (sx * 1.06, -.05, .40), (sx * 1.06, .05, .40), (sx * .93, .05, .40)], .04, 4), .014, 'SteelGrey', 8)
    for x in (-.55, .55): m.rbox((x, -.33, .46), (.10, .10, .17), .012, 'Rust', n=1); tube(m, [(x - .07, -.33, .60), (x + .07, -.33, .60)], .022, 'SteelGrey', 10)      # tipping hinge on the hopper side
    for x in (-.55, .55): bar(m, (x, .30, .46), (x, .30, .565), .10, .08, 'Timber')
def Cart_tub(m):
    """tub body, origin on the hinge line (x along the track, hinge on -y)"""
    o = M(m.lod); tub_shell(o, 1.56, .98, .74, .0); m.merge(o, lambda p: V3(p[0], p[1] + .33, p[2] - .02))
    for x in (-.78, .78): sweep(m, [(-.02, -.022), (.02, -.022), (.02, .022), (-.02, .022)], [(x, -.16, .70), (x, .82, .70)], 'Rust')
    R = [(-.79, -.175, .71), (.79, -.175, .71), (.79, .835, .71), (-.79, .835, .71)]
    for a, b in zip(R, R[1:] + R[:1]): bar(m, a, b, .045, .05, 'Rust')
    if m.lod < 2:
        for x in (-.40, .40):       # hoops riveted round the body
            P = [(x, -.165, .68), (x, -.165, .32), (x, -.08, .09), (x, .14, -.028), (x, .52, -.028), (x, .74, .09), (x, .825, .32), (x, .825, .68)]; sweep(m, rect(.008, .065), P, 'Rust', up=(1, 0, 0))
            if m.lod == 0: [bolt(m, V3(x + s, y, z), (0, y - .33, 0), .013, 'Rust') for s in (-.02, .02) for y, z in ((-.17, .60), (-.17, .45), (.83, .60), (.83, .45))]
        for x in (-.55, .55): m.rbox((x, -.02, -.05), (.07, .14, .09), .012, 'Rust', n=1)
def Cart_coal(m):
    k = (26, 12, 4)[m.lod]; X = np.linspace(-.765, .765, k); Y = np.linspace(-.145, .805, max(3, k * 2 // 3)); XX, YY = np.meshgrid(X, Y, indexing='ij'); w = (1 - (np.abs(XX) / .8) ** 3) * (1 - (np.abs(YY - .33) / .5) ** 3); uu, vv = XX / 1.8 + .2, YY / 1.8 + .4; z = .52 + .24 * w + .13 * (lumps(uu, vv) - .45) * np.clip(w * 3, .2, 1); n2 = len(Y); m.add(np.stack([XX, YY, z], -1).reshape(-1, 3), [(i * n2 + j, (i + 1) * n2 + j, (i + 1) * n2 + j + 1, i * n2 + j + 1) for i in range(k - 1) for j in range(n2 - 1)], list(zip(uu.ravel(), vv.ravel())), 'BeltLoad')
def Cart_wheels(m):
    """one axle with two wheels, origin on the axle"""
    for s in (-1, 1): wheel(m, (0, s * .40, 0), (0, s, 0), .165, .075)
    tube(m, [(0, -.38, 0), (0, .38, 0)], .03, 'SteelGrey', 10)
def Loco(m):
    """battery locomotive of our own design, 2.9 m long, front towards +x"""
    m.rbox((0, 0, .26), (2.70, .92, .30), .06, 'SteelRed'); m.rbox((.28, 0, .56), (1.62, .84, .58), .07, 'SteelYellow', n=3)                      # frame, battery box
    for x in (-.30, .28, .86):
        if m.lod < 2: m.rbox((x, 0, 1.135), (.46, .70, .035), .012, 'SteelGrey', n=1); [tube(m, mk.bend([(x - .09, y, 1.165), (x - .09, y, 1.215), (x + .09, y, 1.215), (x + .09, y, 1.165)], .03, 3), .010, 'SteelGrey', 7, up=(0, 1, 0)) for y in (-.2, .2)]
    if m.lod == 0:
        for s in (-1, 1):
            for i in range(9): bar(m, V3(-.30 + i * .145, s * .425, .74), V3(-.30 + i * .145, s * .425, 1.02), .045, .012, 'PlasticBlack', up=(0, 1, 0))
            for x in (-.48, 1.04): m.rbox((x, s * .425, .66), (.05, .03, .10), .008, 'SteelGrey', n=1)
    # cab with a seat at the back
    for s in (-1, 1): m.rbox((-.98, s * .415, .56), (.74, .045, .52), .02, 'SteelRed', n=2)
    m.rbox((-1.33, 0, .56), (.05, .86, .62), .02, 'SteelRed', n=2); m.rbox((-1.14, 0, .56), (.34, .60, .20), .05, 'CabSeat', n=3); m.rbox((-1.285, 0, .74), (.07, .58, .40), .03, 'CabSeat', n=2); m.rbox((-.60, 0, .56), (.10, .78, .70), .02, 'SteelGrey', n=2); m.rbox((-.645, .16, 1.00), (.06, .30, .18), .015, 'PlasticBlack', n=2)
    spin(m, (-.69, -.16, 1.08), (-.25, 0, 1), [(1e-3, .02), (.03, .02), (.035, 0), (.02, -.01)], 'PlasticBlack', 12); tube(m, [(-.69, -.16, 1.08), (-.78, -.12, 1.20)], .010, 'SteelGrey', 7); spin(m, (-.78, -.12, 1.20), (0, 0, 1), [(1e-3, .03), (.02, .025), (.024, 0), (.014, -.02), (1e-3, -.022)], 'SteelRed', 10)
    for s in (-1, 1): tube(m, mk.bend([(-1.30, s * .40, 1.1), (-1.30, s * .40, 1.86), (-.58, s * .40, 1.86), (-.58, s * .40, 1.24)], .08, 4), .020, 'SteelGrey', 8, up=(0, 1, 0))
    sweep(m, rect(.90, .025, .005), [(-1.40, 0, 1.885), (-.48, 0, 1.885)], 'SteelRed'); [tube(m, [(x, -.40, 1.86), (x, .40, 1.86)], .016, 'SteelGrey', 6) for x in (-1.25, -.65)]
    # lamps, buffers, bell
    for x, d in ((1.36, 1), (-1.36, -1)):
        for y in ((-.24, .24) if d > 0 else (0,)):
            z = .74 if d > 0 else 1.10; c = V3(x - d * .26 if d > 0 else x, y, z + .0); spin(m, c, (d, 0, 0), [(1e-3, -.05), (.06, -.05), (.085, -.01), (.09, .03), (.096, .05), (.096, .075), (.082, .08)], 'SteelGrey', 20); spin(m, c, (d, 0, 0), [(.083, .068), (.06, .088), (.03, .096), (1e-3, .098)], 'LampMine', 20)
        m.rbox((x, 0, .30), (.09, .74, .20), .03, 'Rust', n=2); tube(m, mk.bend([(x + d * .03, -.05, .40), (x + d * .15, -.05, .40), (x + d * .15, .05, .40), (x + d * .03, .05, .40)], .04, 4), .015, 'SteelGrey', 8)
    spin(m, (1.16, -.30, 1.24), (0, 0, 1), [(.075, 0), (.070, .01), (.055, .05), (.045, .085), (.02, .10), (1e-3, .102)], 'Alu', 16)
    for x in (-.52, .52):
        for s in (-1, 1): m.rbox((x, s * .47, .20), (.26, .07, .20), .03, 'Rust', n=2); spin(m, (x, s * .50, .23), (0, s, 0), [(.06, 0), (.06, .02), (.03, .03), (1e-3, .03)], 'SteelGrey', 14)
    m.anchor('ANCHOR_Lok_Siedzi', (-1.08, 0, .78)); m.anchor('ANCHOR_Lok_Swiatlo', (1.25, 0, .74)); m.anchor('ANCHOR_Lok_Tyl', (-1.47, 0, 1.10))
def Loco_wheels(m):
    for s in (-1, 1): wheel(m, (0, s * .40, 0), (0, s, 0), .22, .085)
    tube(m, [(0, -.38, 0), (0, .38, 0)], .04, 'SteelGrey', 10)
# ------------------------------------------------------------------ shaft
SX, SY = SHAFT; CW, CL, CH = 1.55, 2.5, 2.45          # cage: across (x), along (y), height
def Shaft(m):
    """concrete lining, guides, pipe and cables, landing at the bottom"""
    c = (SX, SY, 0); r = 2.3; zs = LV + 3.1; n = (40, 20, 12)[m.lod]; Z = np.linspace(zs, .02, 12 if m.lod == 0 else 4)
    m.revolve(c, [(r, z) for z in Z], 'ConcreteOld', 64, flip=True); m.revolve((SX, SY, 0), [(r, zs), (r + .32, zs), (r + .32, zs + .5)], 'ConcreteOld', 64, flip=False); torus(m, (SX, SY, zs + .02), (0, 0, 1), r + .05, .09, 'Rust', 48, 8)
    if m.lod < 2:
        for z in np.arange(LV + 4.5, -.6, 3.0): torus(m, (SX, SY, z), (0, 0, 1), r - .02, .055, 'Rust', 44, 6)
        for z in np.arange(LV + 3.6, 0, 1.5): bar(m, (SX - CW / 2 - .30, SY - 2.1, z), (SX - CW / 2 - .30, SY + 2.1, z), .12, .16, 'Rust'); bar(m, (SX + CW / 2 + .30, SY - 2.1, z), (SX + CW / 2 + .30, SY + 2.1, z), .12, .16, 'Rust')      # buntons
    for sx in (-1, 1): rr = SX + sx * (CW / 2 + .16); sweep(m, rect(.10, .14, .01), [(rr, SY, LV + .02), (rr, SY, 15.6)], 'Timber', up=(0, 1, 0))      # guides
    tube(m, [(SX - .9, SY + 1.98, LV + .4), (SX - .9, SY + 1.98, .4)], .085, 'SteelRed', 12, up=(0, 1, 0)); tube(m, [(SX - .6, SY + 2.08, LV + .4), (SX - .6, SY + 2.08, .4)], .055, 'SteelGreen', 10, up=(0, 1, 0))
    if m.lod == 0:
        for x in (.5, .62, .74, .86): tube(m, [(SX + x, SY + 2.06 - x * .1, LV + 1), (SX + x, SY + 2.06 - x * .1, .4)], .018, 'PlasticBlack', 6, up=(0, 1, 0))
        for z in np.arange(LV + .5, 0, .30): tube(m, [(SX - .22, SY - 2.12, z), (SX + .22, SY - 2.12, z)], .014, 'Rust', 6)
        for x in (-.22, .22): tube(m, [(SX + x, SY - 2.12, LV + .1), (SX + x, SY - 2.12, .9)], .020, 'Rust', 6, up=(0, 1, 0))
def gate_frame(m, z, side):
    """steel portal with sliding gate rails in front of the cage; side +1 = east"""
    x = SX + side * 1.30
    for sy in (-1, 1): steel(m, (x, SY + sy * (CL / 2 + .18), z), (x, SY + sy * (CL / 2 + .18), z + 2.75), .14, 'SteelYellow', up=(0, 1, 0))
    steel(m, (x, SY - CL / 2 - .35, z + 2.75), (x, SY + CL / 2 + .35, z + 2.75), .16, 'SteelYellow'); tube(m, [(x + side * .10, SY - CL / 2 - .9, z + 2.52), (x + side * .10, SY + CL / 2 + 1.5, z + 2.52)], .022, 'SteelGrey', 8)
    m.rbox((x + side * .02, SY - CL / 2 - .42, z + 1.15), (.10, .22, .34), .02, 'SteelGreen', n=2); [spin(m, (x + side * .07, SY - CL / 2 - .42, z + h), (side, 0, 0), [(.026, 0), (.026, .018), (1e-3, .024)], c, 12) for h, c in ((1.40, 'SteelGreen'), (1.27, 'SteelRed'))]
def Gate(m):
    """sliding mesh gate, origin at its lower middle, runs along y"""
    w, h = CL + .1, 2.25; P = [(0, -w / 2, .06), (0, w / 2, .06), (0, w / 2, h), (0, -w / 2, h)]
    for a, b in zip(P, P[1:] + P[:1]): bar(m, a, b, .05, .05, 'SteelYellow', up=(1, 0, 0) if a[2] != b[2] else (0, 0, 1))
    bar(m, (0, -w / 2, 1.1), (0, w / 2, 1.1), .04, .08, 'SteelYellow'); [bar(m, (0, y, .06), (0, y, h), .035, .035, 'SteelYellow', up=(1, 0, 0)) for y in (-w / 6, w / 6)]
    for s in (1, -1): q = [(s * .006, -w / 2, .06), (s * .006, w / 2, .06), (s * .006, w / 2, h), (s * .006, -w / 2, h)]; m.add(q, [(0, 1, 2, 3) if s > 0 else (3, 2, 1, 0)], [(p[1], p[2]) for p in q], 'Netting')
    for y in (-w / 2 + .2, w / 2 - .2): spin(m, (0, y, h + .14), (1, 0, 0), [(1e-3, -.02), (.05, -.02), (.05, .02), (1e-3, .02)], 'SteelGrey', 14); bar(m, (0, y, h), (0, y, h + .14), .03, .03, 'SteelGrey', up=(1, 0, 0))
def Cage(m):
    """lift cage, origin in the middle of its floor"""
    a, b, h = CW / 2, CL / 2, CH; C = [(-a, -b), (a, -b), (a, b), (-a, b)]
    m.box((0, 0, -.06), (CW, CL, .05), 'TreadPlate', bottom=True)
    for z in (-.07, h): [steel(m, (*p, z), (*q, z), .12, 'SteelYellow') for p, q in zip(C, C[1:] + C[:1])]
    for p in C: bar(m, (*p, 0), (*p, h), .08, .08, 'SteelYellow', up=(1, 0, 0))
    for sy in (-1, 1):         # the two closed ends: sheet below, netting above
        y = sy * b; m.box((0, y, .02), (CW - .08, .012, 1.05), 'Rust', bottom=True); bar(m, (-a, y, 1.10), (a, y, 1.10), .05, .05, 'SteelYellow')
        for s in (1, -1): q = [(-a, y + s * .004, 1.1), (a, y + s * .004, 1.1), (a, y + s * .004, h), (-a, y + s * .004, h)]; m.add(q, [(0, 1, 2, 3) if s < 0 else (3, 2, 1, 0)], [(p[0], p[2]) for p in q], 'Netting')
    sweep(m, rect(CW + .10, .02), [(0, -b - .05, h + .09), (0, b + .05, h + .09)], 'SheetGrey'); tube(m, [(-a + .12, -b + .05, 1.02), (-a + .12, b - .05, 1.02)], .018, 'SteelGrey', 8)
    for s in (-1, 1):          # guide shoes, suspension
        for z in (.15, h - .1): m.rbox((s * (a + .07), 0, z - .07), (.10, .24, .16), .02, 'SteelGrey', n=2)
        for sy in (-1, 1): bar(m, (s * .62, sy * .9, h + .1), (0, 0, h + .95), .035, .05, 'SteelGrey')
    m.rbox((0, 0, h + .88), (.78, .10, .16), .02, 'SteelGrey', n=2); [spin(m, (x, 0, h + 1.02), (0, 0, 1), [(1e-3, -.02), (.045, -.02), (.05, .02), (.045, .16), (.026, .26), (1e-3, .26)], 'SteelGrey', 14) for x in (-.30, .30)]; lamp(m, V3(0, .9, h - .08), V3(0, 1, 0), 0, 'KlatkaLampa')
def Station(m):
    """shaft bottom: brick piers, steel beams, bench, signal board"""
    gate_frame(m, LV, 1); g = np.random.default_rng(4); x0 = 52.9
    for y in (SY - 2.95, SY + 2.95):
        for x in (58.9, 61.6): m.rbox((x, y, LV), (.55, .55, 3.35), .03, 'BrickOld', n=2); m.rbox((x, y, LV + 3.35), (.70, .70, .16), .03, 'ConcreteOld', n=2)
    for x in (58.9, 61.6): steel(m, (x, SY - 3.4, LV + 3.64), (x, SY + 3.4, LV + 3.64), .26, 'Rust')
    for y in np.arange(SY - 2.7, SY + 2.8, .45):
        if m.lod < 2: bar(m, (58.3, y, LV + 3.83), (62.4, y, LV + 3.83), .24, .06, 'Timber')
    for i, (x, y) in enumerate(((60.2, SY - 1.5), (60.2, SY + 1.5))): lamp(m, V3(x, y, LV + 3.55), V3(1, 0, 0), 330 + i)
    for k in range(3): bar(m, (59.3, SY - 2.72 + k * .13 , LV + .46), (61.2, SY - 2.72 + k * .13, LV + .46), .115, .04, 'Timber')        # bench
    for x in (59.5, 61.0): bar(m, (x, SY - 2.75, LV + .2), (x, SY - 2.42, LV + .2), .06, .44, 'Rust')
    m.anchor('ANCHOR_Winda_Dol', V3(SX + 2.6, SY, LV), 0); m.anchor('ANCHOR_Gornik_Podszybie', V3(60.3, SY + 1.9, LV), math.radians(200))

# ------------------------------------------------------------------ surface: helpers
def wall(m, a, b, z0, z1, th, mat, holes=(), inner=None, reveal=None):
    """wall from a to b (plan points), outside on the right-hand side of a->b; holes = (s0, s1, z0, z1) measured along it"""
    a, b = V3(*a, 0), V3(*b, 0); L = float(np.linalg.norm(b - a)); d = (b - a) / L; n = V3(d[1], -d[0], 0); S = sorted({0., L, *[q for h in holes for q in h[:2]]}); Z = sorted({z0, z1, *[q for h in holes for q in h[2:]]}); P = lambda s, z, o: a + d * s + n * o + V3(0, 0, z)
    for s0, s1 in zip(S[:-1], S[1:]):
        for c, e in zip(Z[:-1], Z[1:]):
            if any(h[0] <= s0 + 1e-6 and s1 <= h[1] + 1e-6 and h[2] <= c + 1e-6 and e <= h[3] + 1e-6 for h in holes): continue
            t = TILE[mat]; m.add([P(s0, c, 0), P(s1, c, 0), P(s1, e, 0), P(s0, e, 0)], [(0, 1, 2, 3)], [(s0 / t, c / t), (s1 / t, c / t), (s1 / t, e / t), (s0 / t, e / t)], mat)
            k = inner or mat; t = TILE[k]; m.add([P(s0, c, -th), P(s1, c, -th), P(s1, e, -th), P(s0, e, -th)], [(3, 2, 1, 0)], [(s0 / t, c / t), (s1 / t, c / t), (s1 / t, e / t), (s0 / t, e / t)], k)
    for h in holes:
        k = reveal or mat
        for p, q in (((h[0], h[2]), (h[0], h[3])), ((h[0], h[3]), (h[1], h[3])), ((h[1], h[3]), (h[1], h[2])), ((h[1], h[2]), (h[0], h[2]))): m.quad(P(*p, -th), P(*p, 0), P(*q, 0), P(*q, -th), k); 
    return P
def window(m, P, h, nx=2, ny=3, frame='Planks', lit=True):
    """framed window set into a wall hole h; P from wall()"""
    s0, s1, z0, z1 = h; o = -.14; f = .07
    for p, q in (((s0, z0), (s1, z0)), ((s0, z1), (s1, z1)), ((s0, z0), (s0, z1)), ((s1, z0), (s1, z1))): e = f / 2; bar(m, P(p[0] + (e if p[0] == s0 else -e), p[1] + (e if p[1] == z0 else -e), o), P(q[0] + (e if q[0] == s0 else -e), q[1] + (e if q[1] == z0 else -e), o), f, .09, frame, up=P(0, 0, 1) - P(0, 0, 0))
    if m.lod < 2:
        for i in range(1, nx): x = s0 + (s1 - s0) * i / nx; bar(m, P(x, z0, o), P(x, z1, o), .045, .05, frame, up=P(0, 0, 1) - P(0, 0, 0))
        for j in range(1, ny): z = z0 + (z1 - z0) * j / ny; bar(m, P(s0, z, o), P(s1, z, o), .04, .045, frame, up=P(0, 0, 1) - P(0, 0, 0))
    m.add([P(s0, z0, o - .01), P(s1, z0, o - .01), P(s1, z1, o - .01), P(s0, z1, o - .01)], [(0, 1, 2, 3)], [(0, 0), (1, 0), (1, 1), (0, 1)], 'MineWindow')
    bar(m, P(s0 - .08, z0 - .03, .03), P(s1 + .08, z0 - .03, .03), .20, .06, 'ConcreteOld', up=P(0, 0, 1) - P(0, 0, 0) if False else (0, 0, 1))
def door(m, P, h, mat='Planks', leaves=1):
    s0, s1, z0, z1 = h; o = -.10; mat = 'Timber' if mat == 'Planks' else mat      # single boards: grain along the board, no cross joints
    for p, q in (((s0, z1), (s1, z1)), ((s0, z0), (s0, z1)), ((s1, z0), (s1, z1))): e = .05; bar(m, P(p[0] + (e if p[0] == s0 else -e), p[1] - (e if p[1] == z1 else 0), o), P(q[0] + (e if q[0] == s0 else -e), q[1] - (e if q[1] == z1 else 0), o), .10, .14, 'Timber', up=P(0, 0, 1) - P(0, 0, 0))
    for k in range(leaves):
        a, b = s0 + .1 + (s1 - s0 - .2) * k / leaves + .01, s0 + .1 + (s1 - s0 - .2) * (k + 1) / leaves - .01; n = max(2, int((b - a) / .16)) if m.lod == 0 else 1
        for i in range(n): x0, x1 = a + (b - a) * i / n, a + (b - a) * (i + 1) / n; bar(m, P((x0 + x1) / 2, z0 + .03, o), P((x0 + x1) / 2, z1 - .11, o), (x1 - x0) * .975, .045, mat, up=P(0, 0, 1) - P(0, 0, 0))
        if m.lod < 2:
            for z in (z0 + .35, z1 - .5): bar(m, P(a + .02, z, o + .04), P(b - .02, z, o + .04), .035, .12, 'Rust', up=(0, 0, 1)) if False else bar(m, P(a + .02, z, o + .035), P(b - .05, z, o + .035), .10, .018, 'Rust', up=P(0, 0, 1) - P(0, 0, 0))
            x = b - .09 if k == 0 else a + .09; tube(m, mk.bend([P(x, z0 + .95, o + .02), P(x, z0 + .95, o + .08), P(x, z0 + 1.15, o + .08), P(x, z0 + 1.15, o + .02)], .03, 4), .010, 'SteelGrey', 7, up=P(1, 0, 0) - P(0, 0, 0))
def gable(m, x0, x1, y0, y1, z, rise, mat='Roof', over=.45, along_x=True, wallmat='BrickOld', th=.05):
    """pitched sheet roof with thickness, barge boards, ridge and gutters"""
    T = (lambda p: V3(*p)) if along_x else (lambda p: V3(p[1], p[0], p[2])); a0, a1, b0, b1 = (x0, x1, y0, y1) if along_x else (y0, y1, x0, x1); c = (b0 + b1) / 2; hw = (b1 - b0) / 2; k = rise / hw; zr = z + rise; t = TILE[mat]; fl = 1 if along_x else -1
    for sg in (-1, 1):
        E = lambda a, u, o: T((a, c + sg * u, zr - k * u + o)); w = hw + over; l = math.hypot(w, w * k); q = [E(a0 - over, w, th), E(a1 + over, w, th), E(a1 + over, 0, th), E(a0 - over, 0, th)]; f = (0, 1, 2, 3) if sg * fl < 0 else (3, 2, 1, 0); uv = [(a0 / t, 0), (a1 / t + 2 * over / t, 0), (a1 / t + 2 * over / t, l / t), (a0 / t, l / t)]; m.add(q, [f], uv, mat); m.add([p - V3(0, 0, th) for p in q], [f[::-1]], uv, 'Planks')
        bar(m, E(a0 - over, w, th / 2), E(a1 + over, w, th / 2), .03, th + .10, 'Timber')
        for a in (a0 - over, a1 + over): bar(m, E(a, w, -.06), E(a, 0, -.06), .04, .20, 'Timber')
        if m.lod < 2:
            g = [(math.cos(w_) * .07, math.sin(w_) * .07) for w_ in np.linspace(math.pi, 2 * math.pi, 7)]; G0, G1_ = E(a0 - over, w + .06, 0), E(a1 + over, w + .06, 0); sweep(m, g, [G0, G1_], 'Alu', closed=False, caps=False, hard=False); sweep(m, g[::-1], [G0, G1_], 'Alu', closed=False, caps=False, hard=False)
            e = E(a1 + over - .15, w + .06, -.07); tube(m, mk.bend([e, e - V3(0, 0, .12), E(a1 + over - .15, hw + .09, -.35 - k * (over) * 0), V3(*E(a1 + over - .15, hw + .09, 0)[:2], .15)], .08, 4), .045, 'Alu', 10, up=(1, 0, 0) if along_x else (0, 1, 0))
    R = [T((a, c, zr + th + .02)) for a in (a0 - over, a1 + over)]; sweep(m, [(-.22, -.22 * k), (0, .03), (.22, -.22 * k)], R, 'Roof' if mat == 'Roof' else mat, closed=False, caps=False)
    for a, f in ((a0, 1), (a1, -1)):          # gable walls
        q = [T((a, c - hw, z)), T((a, c + hw, z)), T((a, c, zr))]; f = f * fl; tt = TILE[wallmat]; uv = [(-hw / tt, z / tt), (hw / tt, z / tt), (0, zr / tt)]; m.add(q, [(2, 1, 0) if f > 0 else (0, 1, 2)], uv, wallmat); m.add([p + T((.25 * (1 if a == a0 else -1), 0, 0)) for p in q], [(0, 1, 2) if f > 0 else (2, 1, 0)], uv, wallmat)
def msign(m, k, c, w, n, h=None, back=True):
    """plate k of the mine sign atlas (see SIGNS) centred at c, facing direction n"""
    u0, v0, u1, v1, asp = SIGNS[k]; h = h or w / asp; n = norm(np.array(n, float)); r = norm(np.cross((0, 0, 1.), n)); u = V3(0, 0, 1) if abs(n[2]) < .5 else norm(np.cross(n, r)); c = np.array(c, float); q = [c - r * w / 2 - u * h / 2, c + r * w / 2 - u * h / 2, c + r * w / 2 + u * h / 2, c - r * w / 2 + u * h / 2]; m.add([p + n * .012 for p in q], [(0, 1, 2, 3)], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], 'MineSigns')
    if back: sweep(m, rect(w, h, .0), [c - n * .012, c + n * .0115], 'SteelGrey', up=u)
_S = [('glowna', 0, 0, 4, 1.6), ('upadowa', 0, 1.6, 2, .5), ('szyb', 2, 1.6, 2, .5), ('pociag', 0, 2.1, 1, .5), ('kask', 1, 2.1, 1, .5), ('zakaz', 2, 2.1, 1, .5), ('waga', 3, 2.1, 1, .5), ('przodek', 0, 2.6, 1, .5), ('warsztat', 1, 2.6, 1, .5), ('sanitarny', 2, 2.6, 1, .5), ('ogien', 3, 2.6, 1, .5), ('wjazd', 0, 3.1, 1, .5), ('wyjazd', 1, 3.1, 1, .5), ('silos', 2, 3.1, 1, .5), ('laznia', 3, 3.1, 1, .5), ('sygnaly', 0, 3.6, 1, .4), ('bhp', 1, 3.6, 1, .4)]
SIGNS = {n: (x / 4 + .0015, 1 - (y + h) / 4 + .0015, (x + w) / 4 - .0015, 1 - y / 4 - .0015, w / h) for n, x, y, w, h in _S}
# ------------------------------------------------------------------ surface: road and yard
def arc(c, r, a0, a1, n=14): return [(c[0] + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), c[1] + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
LANE = [(-30.5, -78), (-30.5, -42)] + arc((-16.5, 8), 14, 180, 90) + arc((12, 8), 14, 90, 0) + arc((12, -40), 14, 0, -90) + arc((-20, -68), 14, 90, 180) + [(-34, -78)]
YARD = [(-25, -36), (20, -36), (40, -41), (64, -41), (64, 8), (50, 15), (50, 31), (30, 31), (12, 29), (-16, 29), (-25, 12)]
def d_lane(p): return seg_dist(p, [(*q, 0) for q in LANE])
def d_yard(p):
    """distance to the edge of the stoned area, negative inside"""
    w = .9 * (vn(np.stack([p[:, 0], p[:, 1], p[:, 0] * 0], -1).astype(float), (6., 6., 6.), .2) - .5) + .35 * (vn(np.stack([p[:, 0], p[:, 1], p[:, 0] * 0], -1).astype(float), (1.7, 1.7, 1.7), .6) - .5); return sdf.smin(d_lane(p) - 2.9, sdf.poly(p[:, 0].astype(F), p[:, 1].astype(F), YARD, 3.), 2.) + w
def ground_z(p):
    """yard surface: gentle waves, two ruts along the lane, camber"""
    q = np.stack([p[:, 0], p[:, 1], p[:, 0] * 0], -1).astype(float); l = d_lane(p); r = np.exp(-((l - 1.02) / .30) ** 2); return .055 + .05 * (vn(q, (7., 7., 7.), .3) - .5) + .035 * (vn(q, (1.3, 1.3, 1.3), .5) - .5) - .055 * r + .02 * np.exp(-((l - 1.55) / .2) ** 2)
def Yard(m):
    """stoned yard and haul road with a broken edge towards the forest"""
    st = (.5, 1.25, 4.)[m.lod]; X = np.arange(-46, 70 + st, st); Y = np.arange(-78, 36 + st, st); XX, YY = np.meshgrid(X, Y, indexing='ij'); P = np.stack([XX.ravel(), YY.ravel()], -1).astype(F); d = d_yard(P).reshape(XX.shape); z = ground_z(P).reshape(XX.shape); z = z - .10 * sdf.ss(-1.2, .9, d); V = np.stack([XX, YY, z], -1).reshape(-1, 3); ny = len(Y); ok = (np.minimum(np.minimum(d[:-1, :-1], d[1:, :-1]), np.minimum(d[1:, 1:], d[:-1, 1:])) < .15) & (YY[:-1, :-1] >= -78); ok &= np.hypot(np.maximum(0, np.maximum(XX[:-1, :-1] - SX, SX - XX[1:, 1:])), np.maximum(0, np.maximum(YY[:-1, :-1] - SY, SY - YY[1:, 1:]))) > 2.45; I, J = np.nonzero(ok); m.add(V, [(i * ny + j, (i + 1) * ny + j, (i + 1) * ny + j + 1, i * ny + j + 1) for i, j in zip(I, J)], [(x / 4, y / 4) for x, y in P], 'DirtRoad'); drop(m)
    from skimage.measure import find_contours; gs = .5; gx = np.arange(-50, 74, gs); gy = np.arange(-84, 42, gs); GXX, GYY = np.meshgrid(gx, gy, indexing='ij'); D = d_yard(np.stack([GXX.ravel(), GYY.ravel()], -1).astype(F)).reshape(GXX.shape)
    for C in find_contours(D, 0.):
        C = np.stack([gx[0] + C[:, 0] * gs, gy[0] + C[:, 1] * gs], -1); C = C[C[:, 1] > -78.2]
        if len(C) < 20: continue
        L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]); n = max(8, int(L[-1] / (.7, 2., 6.)[m.lod])); s = np.linspace(0, L[-1], n); C = np.stack([np.interp(s, L, C[:, 0]), np.interp(s, L, C[:, 1])], -1); closed = np.linalg.norm(C[0] - C[-1]) < 1.5; e = .25; f = lambda a: d_yard(a.astype(F)); G = np.stack([f(C + (e, 0)) - f(C - (e, 0)), f(C + (0, e)) - f(C - (0, e))], -1)
        for _ in range(3): G = (np.roll(G, 1, 0) + G * 2 + np.roll(G, -1, 0)) / 4 if closed else np.concatenate([G[:1], (G[:-2] + 2 * G[1:-1] + G[2:]) / 4, G[-1:]])
        G /= np.linalg.norm(G, axis=1, keepdims=True) + 1e-9; rows = (-.7, 0., .65, 1.35, 2.1); hz = (.012, .012, .004, -.02, -.07); V = []; UV = []; u_ = round(s[-1] / 4) / s[-1] if closed else 1 / 4.
        for i in range(n):
            for r_, h in zip(rows, hz): q = C[i] + G[i] * r_; V.append((q[0], q[1], h + (float(ground_z(np.array([q], F))[0]) - .10 * float(sdf.ss(-1.2, .9, np.array([r_])) [0]) if r_ < .5 else .012))); UV.append((s[i] * u_, (r_ + .7) / 2.8))
        k = len(rows); F_ = [(i * k + j, (i + 1) * k + j, (i + 1) * k + j + 1, i * k + j + 1) for i in range(n - 1) for j in range(k - 1)]; a = np.cross(np.array(V[k]) - np.array(V[0]), np.array(V[1]) - np.array(V[0])); m.add(V, F_ if a[2] > 0 else [q[::-1] for q in F_], UV, 'RoadEdge')
def drop(m):
    """remove vertices that no face uses"""
    used = sorted({i for f in m.f for i in f}); ix = {o: n for n, o in enumerate(used)}; m.v = [m.v[i] for i in used]; m.uv = [m.uv[i] for i in used]; m.nr = {ix[i]: q for i, q in m.nr.items() if i in ix}; m.f = [tuple(ix[i] for i in f) for f in m.f]; m.n = len(m.v)
def mound_z(x, y):
    """spoil heap over the drift mouth"""
    a = sdf.ss(50.9, 51.6, x) * (1 - sdf.ss(57, 77, x)); b = 1 - sdf.ss(3.6, 11.5, np.abs(y - DY) + .0 * x); q = np.stack([x, y, x * 0], -1).astype(float); return (6.3 * a * b) * (1 + .18 * (vn(q, (5, 5, 5), .1) - .5)) + .35 * (vn(q, (1.6, 1.6, 1.6), .2) - .5) * np.clip(a * b * 5, 0, 1) - .06
def Mound(m):
    st = (.45, 1.1, 3.)[m.lod]; X = np.unique(np.concatenate([[50.95, 51.1, 51.3, 51.6], np.arange(52, 79, st)])); Y = np.arange(DY - 12.5, DY + 12.6, st); XX, YY = np.meshgrid(X, Y, indexing='ij'); Z = mound_z(XX.ravel(), YY.ravel()); ny = len(Y); hole = lambda x, y: (x < 51.7) & (np.abs(y - DY) < 2.5) ; V = np.stack([XX.ravel(), YY.ravel(), Z], -1); keep = [(i, j) for i in range(len(X) - 1) for j in range(ny - 1) if not (X[i + 1] <= 51.65 and abs(Y[j] + st / 2 - DY) < 2.9)]; b = m.n
    zg = Z.reshape(len(X), ny); arc = lambda d, ax: np.concatenate([np.zeros_like(np.take(d, [0], ax)), np.cumsum(d, ax)], ax); uu = arc(np.hypot(np.diff(XX, axis=0), np.diff(zg, axis=0)), 0); vv = arc(np.hypot(np.diff(YY, axis=1), np.diff(zg, axis=1)), 1); vv = vv - vv[:, ny // 2: ny // 2 + 1]; _UV = list(zip((uu / 4).ravel(), (vv / 4).ravel()))      # measured along the slope, so the steep sides are not stretched
    m.add(V, [(i * ny + j, (i + 1) * ny + j, (i + 1) * ny + j + 1, i * ny + j + 1) for i, j in keep], _UV, 'ForestFloor'); drop(m); g = np.random.default_rng(12)
    if m.lod < 2:
        for i in range(60 if m.lod == 0 else 20):
            x, y = 52 + 20 * g.random(), DY - 10 + 20 * g.random(); z = float(mound_z(np.array([x]), np.array([y]))[0])
            if z > .3: r = .10 + .32 * g.random() ** 3; rockling(m, V3(x, y, z + r * .1), r, g, 'RockWall')
def Portal(m):
    """concrete mouth of the drift with wing walls, timber doors standing open, lamp and name plate"""
    x = 50.9; W = 6.2; H = 6.1; n = (18, 9, 5)[m.lod]; A = [(u * 1.03, z * 1.02) for u, z in (ARCH if m.lod == 0 else ARCH[::2])]; t = TILE['ConcreteOld']
    top = lambda y: H - .55 * (abs(y) / W) ** 2 * 1.4
    ys = [-W] + [u for u, _ in A] + [W]; bt = [0] + [z for _, z in A] + [0]
    for f, xx in ((1, x - .55), (-1, x + .15)):
        V = []; UV = []
        for i, (y, z) in enumerate(zip(ys, bt)): V += [(xx, DY + y, z if 0 < i < len(ys) - 1 else -.3), (xx, DY + y, top(y))]; UV += [(y / t, V[-2][2] / t), (y / t, V[-1][2] / t)]
        F_ = [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(len(ys) - 1)]; m.add(V, [q[::-1] for q in F_] if f > 0 else F_, UV, 'ConcreteOld')
    V = [(xx, DY + u, z) for u, z in A for xx in (x - .55, x + .9)]; m.add(V, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2)[::-1] for i in range(len(A) - 1)], [(0 if k % 2 == 0 else 1.45 / t, k // 2 * .35 / t) for k in range(len(V))], 'ConcreteOld')
    sweep(m, rect(.85, .22, .03), [V3(x - .2, DY + y, top(y) + .1) for y in np.linspace(-W - .12, W + .12, 13 if m.lod < 2 else 5)], 'ConcreteOld', up=(0, 0, 1))
    for sg in (-1, 1):       # wing walls
        a, b = V3(x - .2, DY + sg * W, 0), V3(x + 6.5, DY + sg * (W + 4.6), 0); sweep(m, [(-.2, -.4), (.2, -.4), (.2, 0), (-.2, 0)], [a, b], 'ConcreteOld') if False else None
    P = [(-2.36, 0), (-2.36, 1.3)] + [(u * 1.05, z * 1.055) for u, z in ARCH[2:-2]] + [(2.36, 1.3), (2.36, 0)]; sweep(m, rect(.20, .24, .02), [V3(x - .60, DY + u, z) for u, z in P], 'BrickOld', up=(1, 0, 0))
    for sg in (-1, 1):       # doors folded back against the wall
        for i in range(8 if m.lod == 0 else 2): w_ = 2.1 / (8 if m.lod == 0 else 2); y = DY + sg * (2.55 + w_ * (i + .5)); bar(m, V3(x - .70, y, .06), V3(x - .70, y, 2.9 - .0 * i), w_ * .97, .06, 'Timber', up=(1, 0, 0))
        if m.lod < 2: [bar(m, V3(x - .755, DY + sg * 2.5, z), V3(x - .755, DY + sg * 4.6, z), .12, .03, 'Rust', up=(1, 0, 0)) for z in (.45, 1.5, 2.55)]; bar(m, V3(x - .755, DY + sg * 2.6, .5), V3(x - .755, DY + sg * 4.55, 2.5), .10, .03, 'Rust', up=(1, 0, 0))
    msign(m, 'upadowa', V3(x - .58, DY, 4.35), 2.9, (-1, 0, 0)); msign(m, 'kask', V3(x - .58, DY + 5.3, 2.3), .95, (-1, 0, 0)); msign(m, 'ogien', V3(x - .58, DY - 5.3, 2.3), .95, (-1, 0, 0)); wall_lamp(m, V3(x - .56, DY - 2.1, 4.2), (-1, 0, 0), 0); wall_lamp(m, V3(x - .56, DY + 2.1, 4.2), (-1, 0, 0), 1); m.anchor('ANCHOR_Upadowa', V3(x - 2.5, DY + 1.1, 0), 0)
def wall_lamp(m, p, n, i, tag='ZLampa'):
    """enamelled yard lamp on a bent bracket"""
    p = np.array(p, float); n = norm(np.array(n, float)); up = V3(0, 0, 1); c = p + n * .62 + up * .18
    tube(m, mk.bend([p, p + n * .10 + up * .28, p + n * .62 + up * .36, c], .16, 6), .018, 'SteelGrey', 9, up=np.cross(n, up)); spin(m, p, n, [(.06, 0), (.06, .02), (.03, .03)], 'SteelGrey', 12)
    spin(m, c, (0, 0, -1), [(.03, -.06), (.05, -.04), (.055, .02), (.10, .05), (.21, .11), (.215, .13), (.20, .128)], 'SteelGreen', 24); spin(m, c, (0, 0, 1), [(.055, -.03), (.10, -.055), (.20, -.125)][::-1], 'LampTrim', 24) if m.lod == 0 else None; spin(m, c, (0, 0, -1), [(.045, .03), (.055, .09), (.045, .15), (.02, .175), (1e-3, .178)], 'LampMine', 14); m.anchor(f'ANCHOR_{tag}_{i:03d}', c - up * .24)
def lamp_mast(m, x, y, i, yaw=0.):
    g = np.random.default_rng(i); log(m, V3(x, y, -.4), V3(x + g.normal(0, .04), y + g.normal(0, .04), 7.2), .13, g, 'Timber'); d = V3(math.cos(yaw), math.sin(yaw), 0); wall_lamp(m, V3(x, y, 6.3) + d * .11, d, i)
MASTS = [(-27, -30, 0), (-27, -4, 0), (-20, 27.5, -1.2), (9, 27.8, -1.57), (30.5, 2, 3.1), (30.5, -26, 3.1), (4, -19.5, 1.57), (47, 9, 3.6), (-36, -50, 0)]
def Masts(m):
    """lamp posts and the overhead line between them"""
    for i, (x, y, a) in enumerate(MASTS): lamp_mast(m, x, y, 10 + i, a)
    if m.lod < 2:
        for a, b in ((0, 1), (1, 2), (2, 3), (3, 7), (4, 5), (4, 7), (0, 8)):
            p, q = V3(*MASTS[a][:2], 6.95), V3(*MASTS[b][:2], 6.95); L = np.linalg.norm(q - p); tube(m, [p + (q - p) * t - V3(0, 0, .035 * L * 4 * t * (1 - t)) for t in np.linspace(0, 1, 13 if m.lod == 0 else 5)], .012, 'PlasticBlack', 5, caps=False)

# ------------------------------------------------------------------ surface: machines and buildings
def Bridge(m):
    """conveyor gallery from the drift mouth to the silo: two lattice girders, grating walk, half-round sheet cover, trestles"""
    conveyor(m, BX0 + .6, 50.2, legs=False); xs = np.arange(1.2, 50.3, 2.45); n = len(xs); H = 1.55; lo = -.62; Y = (-1.15, 2.05)
    for y in Y:
        for h, w in ((lo, .13), (lo + H, .11)): steel(m, B(xs[0], y, h), B(xs[-1], y, h), w, 'SteelGrey')
        if m.lod < 2:
            for i, x in enumerate(xs): angle(m, B(x, y, lo), B(x, y, lo + H), .09, up=(1, 0, 0))
            for i in range(n - 1): a, b = (lo, lo + H) if i % 2 == 0 else (lo + H, lo); angle(m, B(xs[i], y, a), B(xs[i + 1], y, b), .075, up=(0, 1, 0))
    for x in xs[:: 1 if m.lod == 0 else 2]:
        steel(m, B(x, Y[0], lo), B(x, Y[1], lo), .12, 'SteelGrey')
        if m.lod == 0: [bar(m, B(x, yy, lo), B(x, yy, -.37), .05, .05, 'SteelYellow') for yy in (-.66, .66)]
    a, b = B(xs[0], 1.38, lo + .10), B(xs[-1], 1.38, lo + .10); sweep(m, rect(1.15, .035), [a, b], 'TreadPlate')
    if m.lod == 0:
        for h in (.55, 1.08): tube(m, [B(xs[0], Y[1] - .06, lo + .12 + h), B(xs[-1], Y[1] - .06, lo + .12 + h)], .020, 'SteelYellow', 7)
        for x in np.arange(xs[0] + .2, xs[-1], .55): bar(m, B(x, .84, lo + .135), B(x, 1.92, lo + .135), .035, .02, 'SteelGrey')
    k = (13, 7, 4)[m.lod]; C = [(1.0 * math.cos(w), .62 * math.sin(w) + .32) for w in np.linspace(math.radians(8), math.radians(150), k)]
    for i in range(n - 1):        # cover panels
        if i % 7 == 5: continue
        x0, x1 = xs[i] + .03, xs[i + 1] - .03; t = TILE['SheetGreen']; c = np.linspace(0, 1.9, k); V = [B(x, y, h) for x in (x0, x1) for y, h in C]; uv = [(x / t, q / t) for x in (x0, x1) for q in c]; f = [(j, j + 1, k + j + 1, k + j) for j in range(k - 1)]; m.add(V, f, uv, 'SheetGreen'); m.add([v - norm(V3(TAN, 0, 1)) * .006 for v in V], [q[::-1] for q in f], uv, 'SheetGrey')
        if m.lod == 0: sweep(m, rect(.05, .03), [B(x0, y * 1.01, h * 1.01) for y, h in C], 'SteelGrey', up=BD, caps=False)
    for x, w in ((38.0, 1.5), (24.0, 1.6), (8.0, 3.5)):
        zt = B(x, 0, lo - .08)[2]; yc = BY + .45; top = [V3(x, yc + sg * 1.6, zt) for sg in (-1, 1)]; foot = [V3(x, yc + sg * (w + .9 if w < 3 else w), -.2) for sg in (-1, 1)]; steel(m, top[0] - (0, .3, 0), top[1] + (0, .3, 0), .26, 'SteelGrey')
        for a, b in zip(foot, top):
            steel(m, a, b, .24, 'SteelGrey', up=(1, 0, 0)); m.rbox((a[0], a[1], -.35), (.95, .95, .55), .05, 'ConcreteOld', n=2); m.rbox((a[0], a[1], .20), (.42, .42, .03), .01, 'Rust', n=1)
        L = max(1, int(zt / 3.2)); P = lambda sg, t: foot[sg] + (top[sg] - foot[sg]) * t; t0 = .0 if w < 3 else 4.9 / zt
        for i in range(L):
            a, b = t0 + (1 - t0) * i / L, t0 + (1 - t0) * (i + 1) / L
            if m.lod < 2: angle(m, P(0, a), P(1, b), .09, up=(1, 0, 0)); angle(m, P(1, a), P(0, b), .09, up=(1, 0, 0)); angle(m, P(0, b), P(1, b), .09, up=(1, 0, 0))
    lamps = [(x, B(x, 2.0, lo + H + .1)) for x in (16., 31., 44.)]; [lamp(m, p, V3(1, 0, 0), 30 + i, 'ZLampa') for i, (x, p) in enumerate(lamps)]
def Silo(m):
    """90 t coal bunker on legs across the haul lane: the truck stops underneath"""
    x, y = SILO; r = 2.9; z0, z1 = 7.3, 12.9; g = np.random.default_rng(2)
    m.revolve((x, y, 0), [(.62, 5.25), (.62, 5.45), (r, z0), (r, z1), (r + .06, z1), (r + .06, z1 + .12), (r - .2, z1 + .12)], 'SheetGrey', 72); m.revolve((x, y, 0), [(.60, 5.45), (.60, 5.25)], 'Rust', 40, flip=False); m.disc((x, y, z1 + .10), r, 'TreadPlate', 48)
    if m.lod < 2:
        for z in (z0, z0 + .12, 8.9, 10.5, 12.1): torus(m, (x, y, z), (0, 0, 1), r + .02, .045, 'SteelGrey', 64, 6)
        for a in np.arange(16) * math.pi / 8: e = V3(math.cos(a), math.sin(a), 0); bar(m, V3(x, y, z0) + e * (r + .03), V3(x, y, z1) + e * (r + .03), .05, .07, 'SteelGrey', up=e); bar(m, V3(x, y, z0) + e * (r + .01), V3(x, y, 5.55) + e * .66, .04, .06, 'SteelGrey', up=e)
    L = [(x + sx * 2.35, y + sy * 3.35) for sx in (-1, 1) for sy in (-1, 1)]
    for px, py in L: steel(m, (px, py, -.1), (px, py, 7.3), .34, 'SteelGrey', up=(1, 0, 0)); m.rbox((px, py, -.4), (1.1, 1.1, .75), .06, 'ConcreteOld', n=2); m.rbox((px, py, .35), (.55, .55, .035), .01, 'Rust', n=1)
    for sy in (-1, 1): steel(m, (x - 2.7, y + sy * 3.35, 7.15), (x + 2.7, y + sy * 3.35, 7.15), .36, 'SteelGrey'); steel(m, (x - 2.35, y + sy * 3.35, 4.95), (x + 2.35, y + sy * 3.35, 4.95), .20, 'SteelGrey')
    for sx in (-1, 1): steel(m, (x + sx * 2.35, y - 3.6, 7.05), (x + sx * 2.35, y + 3.6, 7.05), .36, 'SteelGrey'); [bar(m, (x + sx * 2.35, y + sy * 3.3, 5.1), (x + sx * 2.35, y + sy * 1.4, 6.95), .11, .11, 'SteelGrey') for sy in (-1, 1)]
    if m.lod < 2:
        for sy in (-1, 1): [angle(m, (x - s * 2.35, y + sy * 3.35, .5), (x + s * 2.35, y + sy * 3.35, 4.85), .10, up=(0, 1, 0)) for s in (-1, 1)]; [angle(m, (x - s * 2.35, y + sy * 3.35, 5.05), (x + s * 2.35, y + sy * 3.35, 7.0), .09, up=(0, 1, 0)) for s in (-1, 1)]
    for sy in (-1, 1):       # hazard boards at the height limit, bump posts
        for px in (x - 2.35, x + 2.35): m.rbox((px, y + sy * 3.35, .38), (.46, .46, .95), .05, 'SteelYellow', n=2)
    # drive house on top
    w = 2.05; zh = z1 + .12; k = 0
    for a, b in (((x - w, y - w), (x + w, y - w)), ((x + w, y - w), (x + w, y + w)), ((x + w, y + w), (x - w, y + w)), ((x - w, y + w), (x - w, y - w))):
        h = [(1.3, 2.8, zh + 1.1, zh + 2.1)] if k in (0, 2, 3) else [(.55, 3.55, zh + .9, zh + 3.05)]; P = wall(m, a, b, zh, zh + 3.35, .10, 'SheetGreen', h, 'SheetGrey', 'SteelGrey'); k += 1
        if h[0][1] - h[0][0] < 2: window(m, P, h[0], 3, 2, 'SteelGrey')
    gable(m, x - w, x + w, y - w, y + w, zh + 3.35, .55, 'SheetGreen', .25, wallmat='SheetGreen')
    m.railing([(x + 2.75 * math.cos(a), y + 2.75 * math.sin(a), zh) for a in np.linspace(.9, 2 * math.pi - .9, 15)], 'SteelYellow', step=9) if m.lod == 0 else None
    c = B(BX0 - .05, 0, -.235); tube(m, [c - (0, .7, 0), c + (0, .7, 0)], .235, 'SteelGrey', 24); m.rbox(c + (-.1, 1.0, -.25), (.5, .5, .5), .08, 'SteelGreen', n=2)
    # ladder with cage on the west side, control cab on the north side
    o = M(m.lod); o.ladder(lambda z: r, 7.3, z1 + 1.0, math.pi * .98, 'SteelYellow'); m.merge(o, lambda p: V3(p[0] + x, p[1] + y, p[2]))
    cy = y + 5.1; zc = 2.55
    for px in (x - 1.1, x + 1.1):
        for py in (cy - 1.0, cy + 1.0): steel(m, (px, py, -.1), (px, py, zc), .14, 'SteelGrey', up=(1, 0, 0))
    m.rbox((x, cy, zc), (2.7, 2.5, .14), .02, 'SteelGrey', n=1); k = 0
    for a, b in (((x - 1.15, cy - 1.05), (x + 1.15, cy - 1.05)), ((x + 1.15, cy - 1.05), (x + 1.15, cy + 1.05)), ((x + 1.15, cy + 1.05), (x - 1.15, cy + 1.05)), ((x - 1.15, cy + 1.05), (x - 1.15, cy - 1.05))):
        h = [[(.25, 2.05, zc + 1.0, zc + 2.1)], [(.3, 1.8, zc + 1.0, zc + 2.1)], [], [(.5, 1.5, zc + .14, zc + 2.15)]][k]; P = wall(m, a, b, zc + .14, zc + 2.45, .08, 'SheetSand', h, 'Planks', 'SteelGrey')
        if k < 2: window(m, P, h[0], 2, 1, 'SteelGrey')
        if k == 3: door(m, P, h[0], 'Planks')
        k += 1
    gable(m, x - 1.15, x + 1.15, cy - 1.05, cy + 1.05, zc + 2.45, .35, 'SheetGreen', .28, wallmat='SheetSand'); m.stairs(x - 1.35, cy, 0, zc + .14, run=3.2, flight=2.8, dx=-1, w=.75) if m.lod < 2 else None
    msign(m, 'silos', V3(x, y - 3.62, 6.55), 1.5, (0, -1, 0)); msign(m, 'glowna', V3(x - r - .06, y, 10.4), 3.0, (-1, 0, 0), back=False) if False else None
    m.anchor('ANCHOR_Silos', V3(x, y, 0), 0); m.anchor('ANCHOR_Silos_Wylot', V3(x, y, 4.85), 0); m.anchor('ANCHOR_Silos_Operator', V3(x, cy - .2, zc + .16), -math.pi / 2); m.anchor('ANCHOR_Pyl_Silos', V3(x, y, 13.5), 0); wall_lamp(m, V3(x - 2.55, y - 3.35, 5.6), (-1, 0, 0), 40); wall_lamp(m, V3(x + 2.55, y + 3.35, 5.6), (1, 0, 0), 41)
def SiloGate(m, sg):
    """one jaw of the clamshell gate; origin on its hinge above the outlet"""
    k = (9, 5, 3)[m.lod]; r = .74; A = np.linspace(math.radians(-88 if sg > 0 else -92), math.radians(-38 if sg > 0 else -142), k); t = TILE['Rust']
    for rr, fl in ((r, 1), (r - .014, -1)): V = [(math.cos(a) * rr, yy, math.sin(a) * rr) for a in A for yy in (-.66, .66)]; f = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(k - 1)]; m.add(V, f if fl * sg > 0 else [q[::-1] for q in f], [(i // 2 * .1 / t, (i % 2) * 1.3 / t) for i in range(2 * k)], 'Rust')
    for yy in (-.68, .68): [bar(m, (0, yy, 0), (math.cos(a) * r, yy, math.sin(a) * r), .05, .09, 'SteelYellow', up=(0, 1, 0)) for a in (A[0], A[-1])]; sweep(m, rect(.05, .07), [(math.cos(a) * r, yy, math.sin(a) * r) for a in A], 'SteelYellow', up=(0, 1, 0)); spin(m, (0, yy, 0), (0, 1, 0), [(1e-3, -.05), (.07, -.05), (.07, .05), (1e-3, .05)], 'SteelGrey', 14)
CAGE_DOWN = True; HZ = 17.2; SHE = [(SX - .30, SY - 1.15), (SX + .30, SY - 1.15)]
def Headframe(m):
    """steel winding tower over the shaft: four legs, back stays towards the hoist house, sheave deck with roof"""
    b, t = 3.1, 1.75; z1 = HZ - 1.45; C = [(-1, -1), (1, -1), (1, 1), (-1, 1)]; P = lambda c, z: V3(SX + c[0] * (b + (t - b) * z / z1), SY + c[1] * (b + (t - b) * z / z1), z)
    for c in C: steel(m, P(c, -.1), P(c, z1), .34, 'SteelRed', up=(0, 1, 0)); q = P(c, 0); m.rbox((q[0], q[1], -.4), (1.2, 1.2, .8), .07, 'ConcreteOld', n=2); m.rbox((q[0], q[1], .40), (.62, .62, .04), .01, 'Rust', n=1)
    Z = [0.4, 5.6, 9.0, 12.4, z1]
    for i in range(4):
        for a, c in zip(C, C[1:] + C[:1]):
            if i: steel(m, P(a, Z[i]), P(c, Z[i]), .22, 'SteelRed')
            if m.lod < 2 and i: angle(m, P(a, Z[i]), P(c, Z[i + 1]), .13, 'SteelRed', up=V3(c[0] + a[0], c[1] + a[1], 0)); angle(m, P(c, Z[i]), P(a, Z[i + 1]), .13, 'SteelRed', up=V3(c[0] + a[0], c[1] + a[1], 0))
            if m.lod == 0 and i: q = (P(a, Z[i]) + P(c, Z[i + 1])) / 2; n_ = norm(V3(c[0] + a[0], c[1] + a[1], 0)); sweep(m, rect(.38, .38, .06), [q - n_ * .012, q + n_ * .012], 'SteelRed', up=(0, 0, 1))
    for sx in (-1, 1):         # back stays
        a, e = V3(SX + sx * 1.9, SY - 15.2, -.1), V3(SX + sx * 1.35, SY - 1.9, z1 - .1); steel(m, a, e, .36, 'SteelRed', up=(1, 0, 0)); m.rbox((a[0], a[1], -.5), (1.3, 1.6, .95), .08, 'ConcreteOld', n=2)
        m.sg = None
    for i, t_ in enumerate((.12, .34, .56, .78)):
        a, e = [V3(SX + sx * 1.9, SY - 15.2, 0) * (1 - t_) + V3(SX + sx * 1.35, SY - 1.9, z1 - .1) * t_ for sx in (-1, 1)]; steel(m, a, e, .18, 'SteelRed')
        if m.lod < 2 and i < 3: t2 = t_ + .22; a2, e2 = [V3(SX + sx * 1.9, SY - 15.2, 0) * (1 - t2) + V3(SX + sx * 1.35, SY - 1.9, z1 - .1) * t2 for sx in (-1, 1)]; angle(m, a, e2, .12, 'SteelRed'); angle(m, e, a2, .12, 'SteelRed')
    # deck
    [m.box((SX + cx, SY + cy, z1), (w_, d_, .10), 'TreadPlate', bottom=True) for cx, cy, w_, d_ in ((0, 1.75, 5., 2.9), (0, -1.75, 5., 2.9), (-1.525, 0, 1.95, .6), (1.525, 0, 1.95, .6))]; [steel(m, (SX - 2.4, SY + yy, z1 - .12), (SX + 2.4, SY + yy, z1 - .12), .24, 'SteelRed') for yy in (-3.0, -1.0, 1.0, 3.0)]; [steel(m, (SX + xx, SY - 3.1, z1 - .14), (SX + xx, SY + 3.1, z1 - .14), .24, 'SteelRed') for xx in (-2.4, 2.4)]
    m.railing([(SX + .85, SY - 3.15, z1 + .1), (SX + 2.45, SY - 3.15, z1 + .1), (SX + 2.45, SY + 3.15, z1 + .1), (SX - 2.45, SY + 3.15, z1 + .1), (SX - 2.45, SY - 3.15, z1 + .1), (SX - .85, SY - 3.15, z1 + .1)], 'SteelYellow', step=1.6)
    for xx in (-.74, .74): steel(m, (SX + xx, SY - 2.6, HZ - .22), (SX + xx, SY + 2.6, HZ - .22), .28, 'SteelRed'); [steel(m, (SX + xx, SY + yy, z1 + .1), (SX + xx, SY + yy, HZ - .36), .18, 'SteelRed', up=(0, 1, 0)) for yy in (-2.4, 0, 2.4)]
    [m.rbox((SX + s * .74, SHE[0][1], HZ - .12), (.20, .50, .26), .04, 'SteelGrey', n=2) for s in (-1, 1)]
    for sx in (-1, 1):
        for yy in (-2.9, 2.9): steel(m, (SX + sx * 2.2, SY + yy, z1 + .1), (SX + sx * 2.2, SY + yy, HZ + 2.15), .16, 'SteelRed', up=(0, 1, 0))
    gable(m, SX - 2.2, SX + 2.2, SY - 2.9, SY + 2.9, HZ + 2.15, .85, 'Roof', .35, along_x=False, wallmat='SheetGreen'); m.beacon((SX, SY, HZ + 3.05)); msign(m, 'glowna', V3(SX - 2.52, SY, z1 - 1.05), 4.4, (-1, 0, 0))
    o = M(m.lod); o.ladder(lambda z: 0., .4, z1 + 1.1, 0., 'SteelYellow'); q0, q1 = P((1, .25), 0), P((1, .25), z1); m.merge(o, lambda p: V3(q0[0] + (q1[0] - q0[0]) * p[2] / z1 + p[0], SY + .75 + p[1], p[2]))
def Sheave(m):
    """rope wheel, axis along x"""
    r = 1.15; spin(m, (0, 0, 0), (1, 0, 0), [(r - .10, -.07), (r + .035, -.075), (r + .04, -.055), (r - .02, -.015), (r - .02, .015), (r + .04, .055), (r + .035, .075), (r - .10, .07), (r - .13, .03), (r - .13, -.03), (r - .10, -.07)], 'SteelGrey', 56); spin(m, (0, 0, 0), (1, 0, 0), [(1e-3, -.20), (.09, -.20), (.17, -.13), (.17, .13), (.09, .20), (1e-3, .20)], 'Rust', 24); tube(m, [(-.44, 0, 0), (.44, 0, 0)], .07, 'SteelGrey', 14)
    for i in range(10): a = i * math.pi / 5; bar(m, (.05 * (-1) ** i, math.cos(a) * .15, math.sin(a) * .15), (.02 * (-1) ** i, math.cos(a) * (r - .11), math.sin(a) * (r - .11)), .06, .035, 'SteelGrey', up=(1, 0, 0))
def ShaftHouse(m):
    """timber-clad house round the foot of the tower, open towards the yard"""
    a = 4.6; z = 4.6; g = np.random.default_rng(6); Cn = [(SX - a, SY - a), (SX + a, SY - a), (SX + a, SY + a), (SX - a, SY + a)]
    holes = [[(1.4, 2.9, 1.5, 3.1), (6.2, 7.7, 1.5, 3.1)], [(1.4, 2.9, 1.5, 3.1), (6.2, 7.7, 1.5, 3.1)], [(1.4, 2.9, 1.5, 3.1), (6.2, 7.7, 1.5, 3.1)], [(2.9, 6.3, .5, 3.4)]]
    for (p, q), h in zip(zip(Cn, Cn[1:] + Cn[:1]), holes):
        P = wall(m, p, q, .5, z, .16, 'Siding', h, 'Planks', 'Timber')
        if len(h) > 1: wall(m, p, q, -.3, .5, .30, 'BrickOld'); [window(m, P, w, 2, 3) for w in h]
        else:
            [wall(m, *e, -.3, .5, .30, 'BrickOld') for e in ((p, (p[0], p[1] - 2.9)), ((p[0], p[1] - 6.3), q))]; bar(m, P(2.9, 3.5, .06), P(6.3, 3.5, .06), .20, .22, 'Timber'); [bar(m, P(s, 0, .06), P(s, 3.4, .06), .18, .20, 'Timber', up=(0, 1, 0)) for s in (2.8, 6.4)]
            for k in range(12 if m.lod == 0 else 2): w_ = 1.75 / (12 if m.lod == 0 else 2); [bar(m, P(c + w_ * (k + .5), .1, .20), P(c + w_ * (k + .5), 3.45, .20), w_ * .97, .05, 'Timber', up=(1, 0, 0)) for c in (.95, 6.5)]       # sliding doors
            tube(m, [P(.7, 3.62, .26), P(8.6, 3.62, .26)], .03, 'Rust', 8)
    zr = z + 1.3; t = TILE['Roof']; o = .5; I = 2.35         # hipped roof round the tower
    for i in range(4):
        d = [(-1, -1), (1, -1), (1, 1), (-1, 1)]; p, q = d[i], d[(i + 1) % 4]; A, B2, C2, D2 = V3(SX + p[0] * (a + o), SY + p[1] * (a + o), z - .28), V3(SX + q[0] * (a + o), SY + q[1] * (a + o), z - .28), V3(SX + q[0] * I, SY + q[1] * I, zr), V3(SX + p[0] * I, SY + p[1] * I, zr); e = norm(B2 - A); l = float(np.linalg.norm((D2 - A) - e * ((D2 - A) @ e))); uv = [(0, 0), (float(np.linalg.norm(B2 - A)) / t, 0), (float((C2 - A) @ e) / t, l / t), (float((D2 - A) @ e) / t, l / t)]; m.add([A, B2, C2, D2], [(0, 1, 2, 3)], uv, 'Roof'); m.add([v - V3(0, 0, .05) for v in (A, B2, C2, D2)], [(3, 2, 1, 0)], uv, 'Planks'); bar(m, A - (0, 0, .05), B2 - (0, 0, .05), .05, .18, 'Timber'); bar(m, A + (0, 0, .02), D2 + (0, 0, .02), .16, .03, 'Roof')
        steel(m, D2 + (0, 0, .05), C2 + (0, 0, .05), .16, 'SteelGrey')
    m.box((SX, SY, -.06), (0.01, .01, .01), 'ConcreteOld'); gate_frame(m, .06, -1)
    st = 24 if m.lod == 0 else 12         # floor slab with the shaft opening
    R = [(math.cos(w) * 2.3, math.sin(w) * 2.3) for w in np.linspace(0, 2 * math.pi, st * 2 + 1)]; Q = [(max(-1, min(1, math.cos(w) * 1.42)) * (a - .1), max(-1, min(1, math.sin(w) * 1.42)) * (a - .1)) for w in np.linspace(0, 2 * math.pi, st * 2 + 1)]; V = [(SX + x, SY + y, .06) for p in zip(R, Q) for x, y in p]; m.add(V, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(2 * st)], [(x / 4, y / 4) for x, y, _ in V], 'ConcreteOld'); torus(m, (SX, SY, .07), (0, 0, 1), 2.34, .05, 'SteelYellow', 48, 6)
    for s in (-1, 1): m.box((SX + .0, SY + s * (CL / 2 + .48), .0), (3.4, .9, .07), 'TreadPlate', bottom=True); m.box((SX + s * (CW / 2 + .62), SY, .0), (1.15, CL + .1, .07), 'TreadPlate', bottom=True)
    m.railing([(SX + 1.45, SY - 2.35, .07), (SX + 2.5, SY - 1.2, .07), (SX + 2.5, SY + 1.2, .07), (SX + 1.45, SY + 2.35, .07)], 'SteelYellow', step=1.4); msign(m, 'szyb', V3(SX - a - .30, SY, 3.92), 2.0, (-1, 0, 0)); msign(m, 'sygnaly', V3(SX - a - .04, SY + 3.9, 1.9), .8, (-1, 0, 0)); [wall_lamp(m, V3(SX - a - .02, SY + s * 2.3, 4.0), (-1, 0, 0), 50 + i) for i, s in enumerate((-1, 1))]; [lamp(m, V3(SX + x, SY + y, 4.35), V3(1, 0, 0), 52 + i, 'ZLampa') for i, (x, y) in enumerate(((-2.7, -2.7), (2.7, 2.7)))]; m.anchor('ANCHOR_Winda_Gora', V3(SX - 2.9, SY, .07), 0); m.anchor('ANCHOR_Gornik_Winda', V3(SX - 3.4, SY + 2.6, .07), math.radians(-60))
HOI = (SX, SY - 23.5)          # hoist house
DRUM = V3(SX, SY - 21.6, 1.75)
def HoistHouse(m):
    """brick winding-engine house; the rope leaves through a slot in the north gable"""
    x, y = HOI; a, b = 4.3, 5.2; z = 4.4; C = [(x - a, y - b), (x + a, y - b), (x + a, y + b), (x - a, y + b)]
    H = [[(1.3, 2.7, 1.0, 3.2), (3.6, 5.0, 1.0, 3.2), (5.9, 7.3, 1.0, 3.2)], [(1.4, 2.9, 1.0, 3.2), (4.45, 5.95, 1.0, 3.2), (7.5, 9.0, 1.0, 3.2)], [(1.0, 2.3, 1.0, 3.0), (3.55, 5.05, 2.4, 4.3), (6.3, 7.6, 1.0, 3.0)], [(1.3, 2.8, 1.0, 3.2), (4.2, 6.2, 0., 2.7), (7.6, 9.1, 1.0, 3.2)]]
    for i, (p, q) in enumerate(zip(C, C[1:] + C[:1])):
        P = wall(m, p, q, 0., z, .38, 'BrickOld', H[i], 'ConcreteOld'); L = math.hypot(q[0] - p[0], q[1] - p[1]); bar(m, P(-.06, .0, .05), P(L + .06, .0, .05), .12, .9, 'ConcreteOld'); bar(m, P(-.05, z - .12, .05), P(L + .05, z - .12, .05), .14, .22, 'BrickOld')
        for h in H[i]:
            if h[2] == 1.0: window(m, P, h, 2, 4); bar(m, P(h[0] - .12, h[3] + .10, .015), P(h[1] + .12, h[3] + .10, .015), .05, .22, 'ConcreteOld')
            elif h[2] == 0: door(m, P, (h[0], h[1], .0, h[3]), 'Planks', 2); bar(m, P(h[0] - .15, h[3] + .12, .015), P(h[1] + .15, h[3] + .12, .015), .05, .26, 'ConcreteOld'); [m.rbox(P((h[0] + h[1]) / 2, -.06, .5), (1.1, 2.3, .14), .02, 'ConcreteOld', n=2)]; wall_lamp(m, P((h[0] + h[1]) / 2, 3.05, .02), P(0, 0, 1) - P(0, 0, 0), 60)
        for s in (0, L): bar(m, P(s, -.1, .03), P(s, z, .03), .5, .10, 'BrickOld', up=P(0, 0, 1) - P(0, 0, 0))
    gable(m, x - a, x + a, y - b, y + b, z, 2.5, 'Roof', .5, along_x=False); m.box((x, y, .0), (2 * a - .3, 2 * b - .3, .05), 'ConcreteOld')
    for s in (-1, 1): m.rbox((DRUM[0] + s * 1.35, DRUM[1], .0), (.55, 1.5, 1.45), .05, 'ConcreteOld', n=2); m.rbox((DRUM[0] + s * 1.35, DRUM[1], 1.45), (.42, .7, .55), .08, 'SteelGreen', n=3)
    m.rbox((DRUM[0] + 2.35, DRUM[1] - .2, .0), (1.1, 1.7, .5), .04, 'ConcreteOld', n=2); m.rbox((DRUM[0] + 2.35, DRUM[1], .5), (.8, 1.1, 1.7), .16, 'SteelGreen', n=3); spin(m, (DRUM[0] + 2.4, DRUM[1] - 1.9, 1.0), (0, 1, 0), [(1e-3, -.75), (.30, -.75), (.42, -.68), (.42, .55), (.34, .65), (.12, .68), (.12, 1.1), (1e-3, 1.1)], 'SteelGreen', 28)
    if m.lod == 0:
        for i in range(16): w = i * math.pi / 8; e = V3(math.cos(w), 0, math.sin(w)); bar(m, V3(DRUM[0] + 2.4, DRUM[1] - 2.5, 1.0) + e * .43, V3(DRUM[0] + 2.4, DRUM[1] - 1.45, 1.0) + e * .43, .02, .05, 'SteelGreen', up=e)
    px, py = x - 1.6, y - 2.2; m.rbox((px, py, .05), (1.5, .6, .95), .06, 'SteelGreen', n=3); [spin(m, (px - .45 + i * .30, py + .05, 1.0), (0, -.2, 1), [(.10, 0), (.10, .03), (.085, .04), (1e-3, .04)], 'ScreenGlow' if i < 3 else 'SteelRed', 18) for i in range(4)]; [tube(m, [(px + s, py - .25, 1.0), (px + s, py - .55, 1.45)], .018, 'SteelGrey', 8) for s in (-.3, .3)]; m.rbox((px, py - 1.1, .05), (.5, .5, .48), .06, 'CabSeat', n=3); m.rbox((px, py - 1.36, .5), (.5, .10, .6), .04, 'CabSeat', n=3)
    o = V3(x + 1.6, y - 3.4, 0); tube(m, [o + (0, 0, .05), o + (0, 0, 7.9)], .11, 'Rust', 14, up=(0, 1, 0)); spin(m, o + (0, 0, 7.95), (0, 0, 1), [(.22, 0), (.22, .02), (.02, .16), (1e-3, .16)], 'Rust', 16); [lamp(m, V3(x + s, y + .5, 4.2), V3(1, 0, 0), 61 + i, 'ZLampa') for i, s in enumerate((-1.5, 1.5))]; m.anchor('ANCHOR_Maszynista', V3(px, py - 1.1, .05), math.pi / 2); m.anchor('ANCHOR_Maszyna', DRUM, 0)
def Drum(m):
    """winding drum with two rope coils, axis along x"""
    r = .95; spin(m, (0, 0, 0), (1, 0, 0), [(1e-3, -1.02), (.12, -1.02), (.14, -.98), (r + .22, -.96), (r + .22, -.90), (r, -.88), (r, -.03), (r + .16, -.02), (r + .16, .02), (r, .03), (r, .88), (r + .22, .90), (r + .22, .96), (.14, .98), (.12, 1.02), (1e-3, 1.02)], 'SteelGrey', 56); tube(m, [(-1.55, 0, 0), (1.95, 0, 0)], .09, 'SteelGrey', 14)
    for s in (-1, 1):
        if m.lod == 0: n = 11; [torus(m, (s * (.12 + .037 * i), 0, 0), (1, 0, 0), r + .018, .018, 'Rust', 48, 5) for i in range(n)]
        else: spin(m, (s * .32, 0, 0), (1, 0, 0), [(r + .03, -.2), (r + .03, .2)], 'Rust', 24)
    for k in range(6): w = k * math.pi / 3; [m.rbox((s * .975, math.cos(w) * .62, math.sin(w) * .62 - .12), (.03, .24, .24), .05, 'SteelRed', n=2) for s in (-1, 1)]
def BathHouse(m):
    """timber bath and lamp house for the shift, closed building"""
    x0, x1, y0, y1 = -21., -4., -28.5, -20.5; z = 3.3; C = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]; g = np.random.default_rng(3)
    H = [[(1.5 + 3.0 * i, 2.9 + 3.0 * i, 1.2, 2.5) for i in range(5)], [(2.6, 4.1, 1.2, 2.5), (5.3, 6.6, 1.2, 2.5)], [(1.4, 2.8, 1.2, 2.5), (4.2, 5.4, .30, 2.45), (6.9, 8.3, 1.2, 2.5), (9.9, 11.3, 1.2, 2.5), (12.7, 13.9, .30, 2.45), (14.8, 16.1, 1.2, 2.5)], [(1.4, 2.7, 1.2, 2.5), (4.5, 6.0, 1.2, 2.5)]]
    for i, (p, q) in enumerate(zip(C, C[1:] + C[:1])):
        P = wall(m, p, q, .30, z, .18, 'Siding', H[i], 'Planks', 'Timber'); wall(m, p, q, -.4, .30, .30, 'BrickOld'); L = math.hypot(q[0] - p[0], q[1] - p[1])
        for s in (0., L): bar(m, P(s, .3, .02), P(s, z, .02), .20, .10, 'Timber', up=P(0, 0, 1) - P(0, 0, 0))
        for h in H[i]:
            if h[2] > 1: window(m, P, h, 2, 2); [bar(m, P(h[0] - .09, h[2] - .1, .03), P(h[0] - .09, h[3] + .12, .03), .13, .04, 'Timber', up=P(0, 0, 1) - P(0, 0, 0)), bar(m, P(h[1] + .09, h[2] - .1, .03), P(h[1] + .09, h[3] + .12, .03), .13, .04, 'Timber', up=P(0, 0, 1) - P(0, 0, 0)), bar(m, P(h[0] - .18, h[3] + .10, .035), P(h[1] + .18, h[3] + .10, .035), .05, .14, 'Timber')]
            else:
                door(m, P, h, 'Planks'); c = P((h[0] + h[1]) / 2, 0, 0); [m.rbox((c[0], c[1] + .55 + .32 * k, -.05), (1.7, 1.1 if k == 0 else .34, .32 - .15 * k), .03, 'ConcreteOld', n=2) for k in range(2)]; wall_lamp(m, P((h[0] + h[1]) / 2, 2.72, .02), P(0, 0, 1) - P(0, 0, 0), 70 + int(h[0] > 9))
    gable(m, x0, x1, y0, y1, z, 2.1, 'Roof', .55, wallmat='Siding'); msign(m, 'laznia', V3(-12.6, y1 + .04, 2.85), 1.5, (0, 1, 0)); msign(m, 'bhp', V3(-7.1, y1 + .04, 1.9), .9, (0, 1, 0))
    for xx in (-17., -8.): m.rbox((xx, -25.4, 3.9), (.62, .62, 2.35), .03, 'BrickOld', n=1); m.rbox((xx, -25.4, 6.25), (.78, .78, .12), .03, 'ConcreteOld', n=2); tube(m, [(xx, -25.4, 6.3), (xx, -25.4, 6.85)], .12, 'Rust', 14, up=(0, 1, 0))
    for k in range(3): bar(m, (-11.2, y1 + .55 + k * .13, .62), (-9.2, y1 + .55 + k * .13, .62), .115, .04, 'Timber')
    for xx in (-10.9, -9.5): bar(m, (xx, y1 + .68, 0), (xx, y1 + .68, .60), .08, .40, 'Timber', up=(0, 1, 0))
    m.anchor('ANCHOR_Gornik_Laznia', V3(-13.2, y1 + 1.7, 0), math.radians(60))
def Stock(m):
    """coal stockyard: two heaps between sleeper walls; the free pad in front is kept for the excavator"""
    k = (58, 22, 8)[m.lod]
    for cx, cy, rx, ry, h, sd in ((-10., 1.5, 7.2, 5.6, 3.3, 0), (3.6, 3.0, 5.6, 4.8, 2.5, 3)):
        R = np.linspace(0, 1, k // 2 + 1); A = np.linspace(0, 2 * math.pi, k + 1); V = []; UV = []
        for r in R:
            for a in A: e = 1 + .10 * math.sin(3 * a + sd) + .06 * math.sin(5 * a + 1 + sd); x, y = math.cos(a) * rx * r * e, math.sin(a) * ry * r * e; V.append((cx + x, cy + y)); UV.append(((cx + x) / 3.6, (cy + y) / 3.6))
        V = np.array(V); rr = np.repeat(R, len(A)); z = h * np.clip(1 - rr ** 1.15, 0, 1) * (1 + .12 * (vn(np.stack([V[:, 0], V[:, 1], V[:, 0] * 0], -1), (2., 2., 2.), .3) - .5)) + .20 * (lumps(np.array(UV)[:, 0], np.array(UV)[:, 1]) - .45) * np.clip((1 - rr) * 8, 0, 1) - .10 * rr ** 8; n = len(A); m.add([(x, y, q) for (x, y), q in zip(V, z)], [(i * n + j, (i + 1) * n + j, (i + 1) * n + j + 1, i * n + j + 1) for i in range(len(R) - 1) for j in range(n - 1)], UV, 'Coal')
    if m.lod < 2:
        g = np.random.default_rng(5)
        for i in range(160 if m.lod == 0 else 40): c = ((-10., 1.5, 7.2, 5.6), (3.6, 3.0, 5.6, 4.8))[i % 2]; a = g.random() * 6.283; r = 1.0 + .22 * g.random() ** 2; s = .04 + .12 * g.random() ** 2; rockling(m, V3(c[0] + math.cos(a) * c[2] * r, c[1] + math.sin(a) * c[3] * r, .05 + s * .4), s, g, 'CoalSeam')
    for i in range(7):        # wall of stacked sleepers
        z = .0 + i * .235
        for j in range(6): x = -17.2 + j * 2.62 + (i % 2) * .5; bar(m, (x, 8.3, z + .12), (x + 2.55, 8.3, z + .12), .24, .22, 'Timber')
    for x in np.arange(-16.4, .5, 2.6): steel(m, (x, 8.05, -.4), (x, 8.05, 2.0), .16, 'Rust', up=(0, 1, 0))
    m.anchor('ANCHOR_Koparka', V3(-2.5, -6.5, 0), math.radians(110)); m.anchor('ANCHOR_Halda_0', V3(-10., 1.5, 0), 0); m.anchor('ANCHOR_Halda_1', V3(3.6, 3.0, 0), 0)
def Weigh(m):
    """weighbridge in the exit lane with a cabin and a traffic light"""
    x, y = 26., -18.; m.rbox((x, y, -.3), (3.3, 16., .385), .02, 'ConcreteOld', n=1)
    for s in (-1, 1): m.box((x + s * .78, y, .06), (1.35, 15.6, .045), 'TreadPlate', bottom=False); bar(m, (x + s * 1.62, y - 7.9, .16), (x + s * 1.62, y + 7.9, .16), .12, .18, 'SteelYellow')
    a = 1.3; cx, cy = 21.2, -18.; C = [(cx - a, cy - a), (cx + a, cy - a), (cx + a, cy + a), (cx - a, cy + a)]; H = [[(.5, 2.1, 1.1, 2.15)], [(.4, 2.2, 1.0, 2.2)], [(.5, 2.1, 1.1, 2.15)], [(.8, 1.8, .15, 2.25)]]; m.rbox((cx, cy, -.3), (3., 3., .45), .03, 'ConcreteOld', n=2)
    for i, (p, q) in enumerate(zip(C, C[1:] + C[:1])): P = wall(m, p, q, .15, 2.6, .10, 'SheetSand', H[i], 'Planks', 'SteelGrey'); (window(m, P, H[i][0], 2, 1, 'SteelGrey') if i < 3 else door(m, P, H[i][0]))
    gable(m, cx - a, cx + a, cy - a, cy + a, 2.6, .5, 'SheetGreen', .35, wallmat='SheetSand'); msign(m, 'waga', V3(cx + a + .03, cy, 2.42), .8, (1, 0, 0))
    for yy in (-8.6, ): p = V3(x + 2.35, y + yy, 0); tube(m, [p, p + (0, 0, 3.1)], .05, 'SteelGrey', 12, up=(0, 1, 0)); m.rbox(p + (0, .0, 2.35), (.30, .24, .78), .05, 'PlasticBlack', n=2); [spin(m, p + (0, .12, z), (0, 1, 0), [(.11, 0), (.11, .10), (.10, .10)], 'PlasticBlack', 16) for z in (2.92, 2.58)]; m.anchor('ANCHOR_Waga_Czerwone', p + (0, .14, 2.92), 0); m.anchor('ANCHOR_Waga_Zielone', p + (0, .14, 2.58), 0); spin(m, p + (0, .122, 2.92), (0, 1, 0), [(.09, 0), (.07, .03), (1e-3, .045)], 'SignalRed', 16); spin(m, p + (0, .122, 2.58), (0, 1, 0), [(.09, 0), (.07, .03), (1e-3, .045)], 'SignalGreen', 16)
    m.anchor('ANCHOR_Waga', V3(x, y, 0), -math.pi / 2)
def FanHouse(m):
    """main ventilation fan with an evase, blows through a bricked duct into the shaft"""
    x, y = 62.6, -3.2; m.rbox((x, y, -.3), (3.4, 6.2, .55), .05, 'ConcreteOld', n=2); spin(m, (x, y - 1.2, 1.75), (0, 1, 0), [(.62, -1.9), (.74, -1.9), (.76, -1.84), (.95, -1.0), (1.05, -.9), (1.05, .7), (1.10, .72), (1.10, .80), (1.0, .8)], 'SteelGreen', 44); spin(m, (x, y - 1.2, 1.75), (0, 1, 0), [(.97, .8), (1.0, -.9), (.9, -1.0), (.64, -1.9)], 'Rust', 44)
    for yy in (-2.0, -.9, -.3): torus(m, (x, y + yy, 1.75), (0, 1, 0), 1.06, .03, 'SteelGrey', 40, 6)
    for yy in (-2.2, -.6):
        for s in (-1, 1): bar(m, (x + s * .85, y + yy, .2), (x + s * .62, y + yy, 1.0), .16, .12, 'SteelGrey', up=(0, 1, 0))
    sweep(m, [(math.cos(w) * 1.02, math.sin(w) * 1.02) for w in np.linspace(0, 2 * math.pi, 28, endpoint=False)], mk.bend([V3(x, y - .45, 1.75), V3(x, y + 2.3, 1.75), V3(x, y + 2.3, 5.2)], 1.3, 7), 'SteelGreen', up=(1, 0, 0), hard=False, caps=False); o = M(m.lod); sweep(o, [(math.cos(w) * 1.0, math.sin(w) * 1.0) for w in np.linspace(0, 2 * math.pi, 28, endpoint=False)], mk.bend([V3(x, y - .45, 1.75), V3(x, y + 2.3, 1.75), V3(x, y + 2.3, 5.2)], 1.3, 7), 'Rust', up=(1, 0, 0), hard=False, caps=False); m.add(o.v, [f[::-1] for f in o.f], o.uv, 'Rust'); spin(m, (x, y + 2.3, 5.2), (0, 0, 1), [(1.02, 0), (1.35, 1.5), (1.38, 1.52), (1.33, 1.52), (1.0, .02)], 'SteelGreen', 40)
    for k in range(3): torus(m, (x, y + 2.3, 5.25 + k * .7), (0, 0, 1), 1.05 + k * .15, .03, 'SteelGrey', 36, 6)
    m.rbox((x, y - 6.0, -.3), (2.3, 5.6, 3.1), .08, 'BrickOld', n=2); m.rbox((x, y - 6.0, 2.8), (2.55, 5.8, .18), .04, 'ConcreteOld', n=2); m.rbox((x - 1.8, y - 2.4, 0), (.5, .9, 1.7), .04, 'SteelGrey', n=2); msign(m, 'ogien', V3(x - 1.19, y - 6.2, 1.7), .8, (-1, 0, 0)); m.anchor('ANCHOR_Wentylator', V3(x, y - 1.2, 1.75), 0)
def FanBlades(m):
    """rotor, axis along y"""
    spin(m, (0, 0, 0), (0, 1, 0), [(1e-3, -.42), (.12, -.38), (.24, -.22), (.27, .0), (.27, .25), (1e-3, .25)], 'SteelRed', 28)
    for i in range(9):
        w = i * 2 * math.pi / 9; e = V3(math.cos(w), 0, math.sin(w)); t = V3(-math.sin(w), 0, math.cos(w)); k = 5 if m.lod == 0 else 2; V = []
        for s in (1, -1):
            for j in range(k): r = .25 + .68 * j / (k - 1); a = math.radians(52 - 24 * j / (k - 1)); c = .17 - .03 * j / (k - 1); d = t * math.cos(a) + V3(0, 1, 0) * math.sin(a); n_ = np.cross(e, d); V += [e * r - d * c + n_ * .004 * s, e * r + n_ * (.022 + .004 * s), e * r + d * c + n_ * .004 * s]
        o = 3 * k
        for s0, fl in ((0, True), (o, False)): f = [(s0 + 3 * j + q, s0 + 3 * j + q + 1, s0 + 3 * j + q + 4, s0 + 3 * j + q + 3) for j in range(k - 1) for q in range(2)]; m.add(V, [x[::-1] for x in f] if fl else f, [(v[0] / 2.5, v[2] / 2.5) for v in V], 'SteelGrey')
FENCE = [[(-27.2, -42), (22.7, -42)], [(29.3, -42), (66, -42), (66, 10)], [(-33.8, -42), (-44, -42), (-44, 35), (48, 35)]]
def Fence(m):
    """steel post fence with welded mesh, two gates, name board"""
    if m.lod > 1: return
    for L in FENCE:
        for a, b in zip(L[:-1], L[1:]):
            a, b = V3(*a, 0), V3(*b, 0); n = max(1, int(round(np.linalg.norm(b - a) / 2.5))); d = (b - a) / n; e = norm(d); k = np.cross(e, (0, 0, 1.))
            for i in range(n + 1):
                p = a + d * i; bar(m, p - (0, 0, .4), p + (0, 0, 2.15), .06, .06, 'SteelGreen', up=(1, 0, 0)); bar(m, p + (0, 0, 2.12), p + k * .28 + (0, 0, 2.42), .05, .05, 'SteelGreen', up=e) if m.lod == 0 else None
            for z in (.12, 2.08): tube(m, [a + (0, 0, z), b + (0, 0, z)], .019, 'SteelGreen', 7)
            if m.lod == 0:
                for j in range(3): tube(m, [a + k * (.08 + .09 * j) + (0, 0, 2.2 + .10 * j), b + k * (.08 + .09 * j) + (0, 0, 2.2 + .10 * j)], .003, 'SteelGrey', 4, caps=False)
            l = float(np.linalg.norm(b - a))
            for s in (1, -1): o = k * .006 * s; m.add([a + o + (0, 0, .12), b + o + (0, 0, .12), b + o + (0, 0, 2.08), a + o + (0, 0, 2.08)], [(0, 1, 2, 3) if s > 0 else (3, 2, 1, 0)], [(0, 0), (l, 0), (l, 1.96), (0, 1.96)], 'Netting')
    for x0, x1 in ((-33.8, -27.2), (22.7, 29.3)):       # gates standing open
        for x, s in ((x0, -1), (x1, 1)):
            bar(m, (x, -42, -.5), (x, -42, 2.5), .18, .18, 'SteelYellow', up=(1, 0, 0)); w = 3.15; c = V3(x, -42, 0); d = norm(V3(-s * .12, 1, 0)); Q = [c + d * .12 + (0, 0, .15), c + d * w + (0, 0, .15), c + d * w + (0, 0, 2.15), c + d * .12 + (0, 0, 2.15)]
            for a, b in zip(Q, Q[1:] + Q[:1]): tube(m, [a, b], .026, 'SteelYellow', 9, up=(1, 0, .1))
            tube(m, [Q[0], Q[2]], .018, 'SteelYellow', 7, up=(1, 0, .1)); k = np.cross(d, (0, 0, 1.)); [m.add([q + k * .005 * f for q in Q], [(0, 1, 2, 3) if f > 0 else (3, 2, 1, 0)], [(0, 0), (3, 0), (3, 2), (0, 2)], 'Netting') for f in (1, -1)]
    g = np.random.default_rng(1)         # name board at the entrance
    for x in (-41.6, -36.9): log(m, V3(x, -43.4, -.5), V3(x, -43.4, 4.3), .13, g, 'Timber'); 
    log(m, V3(-42.2, -43.4, 4.25), V3(-36.3, -43.4, 4.25), .12, g, 'Timber'); msign(m, 'glowna', V3(-39.25, -43.55, 2.95), 4.9, (0, -1, 0)); [bar(m, (-41.75, -43.42, z), (-36.75, -43.42, z), .06, .12, 'Timber') for z in (2.15, 3.75)]; msign(m, 'wjazd', V3(-34.6, -42.1, 1.7), 1.1, (0, -1, 0)); msign(m, 'wyjazd', V3(21.9, -41.9, 1.7), 1.1, (0, 1, 0)); msign(m, 'zakaz', V3(21.9, -42.1, 1.7), 1.1, (0, -1, 0)); m.anchor('ANCHOR_Brama_Wjazd', V3(-30.5, -42, 0), math.pi / 2); m.anchor('ANCHOR_Brama_Wyjazd', V3(26, -42, 0), -math.pi / 2); m.anchor('ANCHOR_Droga', V3(-32.25, -78, 0), math.pi / 2)
def Timberyard(m):
    """pit props and sleepers stacked beside the drift mouth"""
    g = np.random.default_rng(31); x, y = 42.5, 11.0
    for sx in (-1.5, 1.5): bar(m, (x + sx, y - 1.5, .12), (x + sx, y + 1.5, .12), .16, .16, 'Timber')
    rows = (9, 8, 7, 6, 5) if m.lod < 2 else (5, 3)
    for i, n in enumerate(rows):
        for j in range(n): r = .135 if m.lod < 2 else .25; log(m, V3(x - 2.05 + g.normal(0, .05), y - (n - 1) * r + j * 2 * r, .33 + i * r * 1.74), V3(x + 2.05 + g.normal(0, .05), y - (n - 1) * r + j * 2 * r, .33 + i * r * 1.74), r * (.93 + .1 * g.random()), g)
    for i in range(6 if m.lod < 2 else 2):
        for j in range(5):
            p = V3(x + 5.0 + (j - 2) * .30, y, .12 + i * .17) if i % 2 == 0 else V3(x + 5.0, y + (j - 2) * .30, .12 + i * .17); d = V3(0, .78, 0) if i % 2 == 0 else V3(.78, 0, 0); bar(m, p - d, p + d, .2, .15, 'Timber')

MODULES = {n: gallery(k) for k, (n, _) in enumerate(SECTORS)}
MODULES.update({f'Upadowa_{k}': drift(k) for k in range(4)}); MODULES.update(Tasma_dol=BeltUnder, Wysyp_stal=Tipple, Przodek_wegiel=CoalFace, Warsztat=Workshop, Szyb=Shaft, Podszybie_stal=Station, Plac=Yard, Nasyp=Mound, Portal=Portal, Oswietlenie=Masts, Most_tasmy=Bridge, Silos=Silo, Wieza=Headframe, Nadszybie=ShaftHouse, Maszynownia=HoistHouse, Laznia=BathHouse, Skladowisko=Stock, Waga=Weigh, Wentylator=FanHouse, Ogrodzenie=Fence, Drewno=Timberyard)
NODES = dict(Tasma=(belt, (0, 0, 0)), Tasma_wegiel=(load, tuple(B(BX0 - .5, 0, 0))), Klatka=(Cage, (SX, SY, LV + .06 if CAGE_DOWN else .06)), Brama_Dol=(Gate, (SX + 1.42, SY, LV)), Brama_Gora=(Gate, (SX - 1.42, SY, .06)), Kolo_0=(Sheave, (*SHE[0], HZ)), Kolo_1=(Sheave, (*SHE[1], HZ)), Beben=(Drum, tuple(DRUM)), Wirnik=(FanBlades, (62.6, -4.2, 1.75)), Listwa=(Flight, (110.15, FY, LV + .16)), Listwa_wegiel=(FlightCoal, (110.15, FY, LV + .16)), Kupka=(HopperCoal, (110.15, FY, LV + .16)), Zasuwa_0=(lambda m: SiloGate(m, 1), (SILO[0], SILO[1], 5.62)), Zasuwa_1=(lambda m: SiloGate(m, -1), (SILO[0], SILO[1], 5.62)))
TRAIN = dict(Lok=Loco, Lok_os=Loco_wheels, Wozek=Cart_frame, Wozek_os=Cart_wheels, Wozek_wanna=Cart_tub, Wozek_wegiel=Cart_coal)
COLL = ['Plac', 'Nasyp', 'Portal', 'Silos', 'Wieza', 'Nadszybie', 'Maszynownia', 'Laznia', 'Skladowisko', 'Waga', 'Wentylator', 'Ogrodzenie', 'Drewno', 'Oswietlenie', 'Most_tasmy', 'Tasma_dol', 'Wysyp_stal', 'Przodek_wegiel', 'Warsztat', 'Szyb', 'Podszybie_stal'] + [n for n in MODULES if n.startswith(('Chodnik', 'Upadowa', 'Pods', 'Wysyp', 'Przodek'))]
UNDER = [n for n in MODULES if n.startswith(('Chodnik', 'Upadowa', 'Pods', 'Wysyp', 'Przodek'))] + ['Warsztat', 'Tasma_dol', 'Szyb']
