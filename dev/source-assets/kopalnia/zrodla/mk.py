"""extra mesh tools for the mine: swept steel profiles, chamfered beams, rails, rock galleries cut from a volume"""
import numpy as np, math, os, pickle, hashlib
from geo import M, TILE
TILE.update(RockWall=4.84, CoalSeam=2.42, MineFloor=4.5, DirtRoad=4, ForestFloor=4, RoadEdge=4, Timber=1.0, Planks=3.6, Bark=2, Roof=2, Siding=3.14, BrickOld=4, Rust=2.5, ConcreteOld=4, TreadPlate=1, SheetGreen=4, SheetGrey=4, SheetRed=4, SheetSand=4, Belt=2.6, BeltLoad=3.6, Netting=1, MineSigns=1, DuctYellow=.3, LampMine=1, CoalFace=2.42, HelmetLamp=1, GlassMine=2, SignalRed=1, SignalGreen=1, MineWindow=1)
V3 = lambda *a: np.array(a, float)
def norm(v): return v / (np.linalg.norm(v) + 1e-12)
def frames(P, up):
    """right, up, forward at every point of a polyline; joints are mitred"""
    P = [np.array(p, float) for p in P]; n = len(P); D = [norm(P[i + 1] - P[i]) for i in range(n - 1)]; out = []
    for i in range(n):
        a, b = D[max(i - 1, 0)], D[min(i, n - 2)]; t = norm(a + b); k = 1 / max(.35, float(t @ b)); U = np.array(up(i) if callable(up) else up, float); r = norm(np.cross(t, U)); u = np.cross(r, t); out.append((P[i], r, u, t, k))
    return out
def sweep(m, prof, P, mat, up=(0, 0, 1), closed=True, caps=True, hard=True, tile=None, loop=False, v0=0., mitre=True):
    """2-D profile [(right, up)...] counter-clockwise seen from the end, carried along P; an open one is seen from above when it runs left to right. hard: every side flat, otherwise smooth around"""
    t = tile or TILE[mat]; prof = [np.array(q, float) for q in prof]; n = len(prof)
    if closed and sum(prof[i][0] * prof[(i + 1) % n][1] - prof[(i + 1) % n][0] * prof[i][1] for i in range(n)) > 0: prof = prof[::-1]      # sides face outwards
    FR = frames(P, up); R = []; L = [v0]
    for i, (p, r, u, d, k) in enumerate(FR):
        a = FR[i - 1] if i else None
        if i: L.append(L[-1] + float(np.linalg.norm(p - a[0])))
        o = [r * q[0] + u * q[1] for q in prof]
        if mitre and k > 1.0005: D0 = norm(FR[i][0] - FR[i - 1][0]); D1 = norm(FR[i + 1][0] - FR[i][0]); b = norm(D1 - D0); o = [q + b * float(q @ b) * (k - 1) for q in o]
        R.append([p + q for q in o])
    sides = n if closed else n - 1; cum = np.concatenate([[0], np.cumsum([np.linalg.norm(prof[(i + 1) % n] - prof[i]) for i in range(n)])])
    if hard:
        for i in range(sides):
            j = (i + 1) % n; VV = []; UV = []
            for q, l in zip(R, L): VV += [q[i], q[j]]; UV += [(cum[i] / t, l / t), (cum[i + 1] / t, l / t)]
            m.add(VV, [(2 * a, 2 * a + 1, 2 * a + 3, 2 * a + 2) for a in range(len(R) - 1)], UV, mat)
    else:
        VV = [r[i % n] for r in R for i in range(sides + 1)]; w = sides + 1; UV = [(cum[i] / t, l / t) for l in L for i in range(sides + 1)]; m.add(VV, [(a * w + i, a * w + i + 1, (a + 1) * w + i + 1, (a + 1) * w + i) for a in range(len(R) - 1) for i in range(sides)], UV, mat)
    if caps and closed and not loop:
        uv = [(q[0] / t, q[1] / t) for q in prof]; f = tuple(range(n)); m.add(R[0], [f[::-1]], uv, mat); m.add(R[-1], [f], uv, mat)
def rect(w, h, c=0., cx=0., cy=0.):
    """rectangle with chamfered corners"""
    a, b = w / 2, h / 2; c = min(c, a * .6, b * .6)
    q = [(-a, -b), (a, -b), (a, b), (-a, b)] if c <= 0 else [(-a + c, -b), (a - c, -b), (a, -b + c), (a, b - c), (a - c, b), (-a + c, b), (-a, b - c), (-a, -b + c)]
    return [(x + cx, y + cy) for x, y in q]
def bar(m, p0, p1, w, h, mat, up=(0, 0, 1), c=None, caps=True):
    """beam with chamfered edges"""
    c = .12 * min(w, h) if c is None else c; d = norm(np.array(p1, float) - np.array(p0, float)); up = (0, 1., 0) if abs(d @ np.array(up, float)) > .98 else up; sweep(m, rect(w, h, c if m.lod == 0 else 0), [p0, p1], mat, up, caps=caps)
def ibeam(h, b, tw, tf): a, H, w = b / 2, h / 2, tw / 2; return [(-a, -H), (a, -H), (a, -H + tf), (w, -H + tf), (w, H - tf), (a, H - tf), (a, H), (-a, H), (-a, H - tf), (-w, H - tf), (-w, -H + tf), (-a, -H + tf)]
def steel(m, p0, p1, h, mat='SteelGrey', b=None, up=(0, 0, 1)):
    """rolled I section, a plain box far away"""
    b = b or h * .8; d = norm(np.array(p1, float) - np.array(p0, float)); up = (0, 1., 0) if abs(d @ np.array(up, float)) > .98 else up
    sweep(m, ibeam(h, b, h * .07, h * .09) if m.lod == 0 else rect(b, h), [p0, p1], mat, up, caps=m.lod < 2)
def angle(m, p0, p1, w, mat='SteelGrey', up=(0, 0, 1)):
    d = norm(np.array(p1, float) - np.array(p0, float)); up = (0, 1., 0) if abs(d @ np.array(up, float)) > .98 else up; t = w * .12
    sweep(m, [(-w / 2, -w / 2), (w / 2, -w / 2), (w / 2, -w / 2 + t), (-w / 2 + t, -w / 2 + t), (-w / 2 + t, w / 2), (-w / 2, w / 2)] if m.lod == 0 else rect(w, w * .5), [p0, p1], mat, up, caps=False)
RAIL = [(-.045, 0), (.045, 0), (.045, .010), (.008, .022), (.008, .080), (.022, .088), (.022, .108), (.014, .115), (-.014, .115), (-.022, .108), (-.022, .088), (-.008, .080), (-.008, .022), (-.045, .010)]
def rail(m, P, mat='Rust'):
    top = lambda q: q; sweep(m, RAIL if m.lod == 0 else [(-.04, 0), (.04, 0), (.02, .115), (-.02, .115)], P, mat, caps=True); sweep(m, [(-.015, .1162), (.015, .1162)], P, 'AluPolished', closed=False, caps=False)
def tube(m, P, r, mat, n=12, up=(0, 0, 1), caps=True):
    n = max(5, int(n * (1, .6, .4)[m.lod])); a = np.arange(n) * 2 * math.pi / n; sweep(m, [(math.cos(q) * r, math.sin(q) * r) for q in a], P, mat, up, hard=False, caps=caps)
def bend(P, r, k=6):
    """round the corners of a polyline"""
    P = [np.array(p, float) for p in P]; out = [P[0]]
    for i in range(1, len(P) - 1):
        a, b, c = P[i - 1], P[i], P[i + 1]; da, dc = norm(a - b), norm(c - b); ang = math.acos(max(-1, min(1, float(da @ dc)))); q = min(r / math.tan(ang / 2) if ang < 3.13 else 0, np.linalg.norm(a - b) * .49, np.linalg.norm(c - b) * .49)
        if q < 1e-4: out.append(b); continue
        p0, p1 = b + da * q, b + dc * q; R = q * math.tan(ang / 2); cen = b + norm(da + dc) * (R / math.sin(ang / 2)); e0, e1 = norm(p0 - cen), norm(p1 - cen); w = math.acos(max(-1, min(1, float(e0 @ e1))))
        for j in range(k + 1): t = j / k; out.append(cen + R * (math.sin((1 - t) * w) * e0 + math.sin(t * w) * e1) / math.sin(w))
    out.append(P[-1]); return out
def along(P, step, start=0., end=0.):
    """points and directions every step metres"""
    P = [np.array(p, float) for p in P]; L = [0.]
    for a, b in zip(P[:-1], P[1:]): L.append(L[-1] + float(np.linalg.norm(b - a)))
    out = []; n = max(1, int(round((L[-1] - start - end) / step)))
    for i in range(n + 1):
        s = start + (L[-1] - start - end) * i / n; j = min(len(P) - 2, max(0, int(np.searchsorted(L, s, 'right')) - 1)); d = norm(P[j + 1] - P[j]); out.append((P[j] + d * (s - L[j]), d, s))
    return out
def resample(P, step): return [p for p, _, _ in along(P, step)]
def bolt(m, p, d, r=.018, mat='Rust'):
    if m.lod == 0: d = norm(np.array(d, float)); p = np.array(p, float); m.cyl(p, p + d * r * 1.1, r, r, mat, 6, caps='top', minseg=6)
def torus(m, c, axis, R, r, mat, n=28, k=8, a0=0., a1=2 * math.pi):
    ax = norm(np.array(axis, float)); up = V3(0, 0, 1) if abs(ax[2]) < .9 else V3(1, 0, 0); u = norm(np.cross(up, ax)); v = np.cross(ax, u); n = max(8, int(n * (1, .55, .35)[m.lod])); k = max(4, int(k * (1, .7, .5)[m.lod])); V = []; UV = []; t = TILE[mat]; c = np.array(c, float)
    for i in range(n + 1):
        w = a0 + (a1 - a0) * i / n; e = u * math.cos(w) + v * math.sin(w)
        for j in range(k + 1): q = 2 * math.pi * j / k; V.append(c + e * (R + r * math.cos(q)) + ax * r * math.sin(q)); UV.append((R * w / t, r * q / t))
    m.add(V, [(i * (k + 1) + j, (i + 1) * (k + 1) + j, (i + 1) * (k + 1) + j + 1, i * (k + 1) + j + 1) for i in range(n) for j in range(k)], UV, mat)
def spin(m, c, axis, prof, mat, n=32, a0=0):
    """surface of revolution about any axis, prof = (radius, along the axis)"""
    o = M(m.lod); o.revolve((0, 0, 0), prof, mat, n); ax = norm(np.array(axis, float)); up = V3(0, 0, 1) if abs(ax[2]) < .9 else V3(1, 0, 0); u = norm(np.cross(up, ax)); v = np.cross(ax, u); c = np.array(c, float); m.merge(o, lambda p: c + u * p[0] + v * p[1] + ax * p[2])
def put(m, o, p=(0, 0, 0), yaw=0., pitch=0., roll=0.):
    """merge a part placed at p; yaw about z, pitch about its y, roll about its x"""
    cy, sy, cp, sp, cr, sr = math.cos(yaw), math.sin(yaw), math.cos(pitch), math.sin(pitch), math.cos(roll), math.sin(roll); R = np.array([[cy, -sy, 0], [sy, cy, 0], [0, 0, 1]]) @ np.array([[cp, 0, sp], [0, 1, 0], [-sp, 0, cp]]) @ np.array([[1, 0, 0], [0, cr, -sr], [0, sr, cr]]); p = np.array(p, float); m.merge(o, lambda q: p + R @ np.asarray(q, float))
def noise3():
    R = np.random.default_rng(77); from scipy import ndimage as ndi; a = R.random((48, 48, 48)).astype(np.float32); a = ndi.gaussian_filter(a, .6, mode='wrap'); a -= a.min(); return a / a.max()
_N = None
def vn(p, s=(1., 1., 1.), o=0.):
    """smooth 3-D value noise 0..1, one cell = s metres"""
    global _N; from scipy import ndimage as ndi
    if _N is None: _N = noise3()
    q = np.stack([p[:, i] / s[i] + 7.3 * o * (i + 1) for i in range(3)]); return ndi.map_coordinates(_N, q, order=1, mode='grid-wrap').astype(np.float32)
def cached(name, fn, src=''):
    f = f'/home/claude/work/kopcache/{name}_{hashlib.md5(src.encode()).hexdigest()[:10]}.pkl'
    if os.path.exists(f): return pickle.load(open(f, 'rb'))
    r = fn(); pickle.dump(r, open(f, 'wb')); return r
