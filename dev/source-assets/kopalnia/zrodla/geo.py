"""Mesh kit: world-metre UVs, split normals per primitive, LOD-aware detail."""
import numpy as np, math
TILE = dict(ScreenDash=1, ScreenMid=1, LampHigh=1, LampFog=1, LampWork=1, TruckBlinkL=1, TruckBlinkR=1, TruckStop=1, TruckBeacon=1, MirrorL=1, MirrorR=1, TruckMark=1, AluPolished=1, GrilleMesh=.1, TruckGlassFar=1, GlassSmoke=1, GlossBlack=1, Chrome=1, Mirror=1, LampLens=1, LampCover=1, LampBlack=1, LampTrim=1, CabDark=0.3, CabTrim=0.28, CabSeat=0.28, TruckPaint=3, TruckGreen=3, TruckTub=2.5, Rubber=1, PlasticBlack=0.3, Alu=1, TruckDecals=1, TruckHead=1, TruckTail=1, TruckAmber=1, TruckReverse=1, TruckGlass=1, Concrete=4, ConcreteDark=4, CladdingLight=3, CladdingBlue=3, CladdingDark=3, Windows=6, Insulation=2, SteelGrey=2.5, SteelYellow=2.5,
            SteelGreen=2.5, SteelRed=2.5, Asphalt=6, Gravel=4, Coal=3.6, Brick=3, Grass=8, Void=4, Ceramic=1, RoadPaint=4, LampGlass=1, BeaconGlass=1, Glass=2, ScreenGlow=1,
            Chimney=1, CoolingTower=1, Signs=1, Trees=1)

class M:
    def __init__(s, lod=0):
        s.lod = lod; s.v = []; s.n = 0; s.f = []; s.uv = []; s.m = []; s.mats = []; s.anch = []; s.nr = {}
    def mat(s, n):
        if n not in s.mats: s.mats.append(n)
        return s.mats.index(n)
    def add(s, verts, faces, uvs, mat):
        """uvs per vertex"""
        k = s.mat(mat); b = s.n; s.v.extend(map(tuple, verts)); s.n += len(verts); s.uv.extend(map(tuple, uvs))
        for f in faces: s.f.append(tuple(b + i for i in f)); s.m.append(k)
    def addm(s, verts, faces, uvs, mats):
        """one smooth surface with a material per face"""
        b = s.n; s.v.extend(map(tuple, verts)); s.n += len(verts); s.uv.extend(map(tuple, uvs))
        for f, k in zip(faces, mats): s.f.append(tuple(b + i for i in f)); s.m.append(s.mat(k))
    def normals(s, b, N):
        for i, q in enumerate(N): s.nr[b + i] = tuple(map(float, q))
    def merge(s, o, fn):
        """append another M, positions through fn (must be a rotation/translation)"""
        b = s.n; s.v.extend(tuple(fn(p)) for p in o.v); s.n += o.n; z = np.array(fn(np.zeros(3)), float); s.nr.update({b + i: tuple(np.array(fn(np.array(q)), float) - z) for i, q in o.nr.items()}); s.uv.extend(o.uv); s.f.extend(tuple(b + i for i in f) for f in o.f); s.m.extend(s.mat(o.mats[k]) for k in o.m)
    def loft(s, loops, mat, cap0=True, cap1=True, tile=None, matfn=None):
        """closed loops of equal length, counter-clockwise seen from the last one"""
        n = len(loops[0]); V = []; UV = []; t = tile or TILE[mat if isinstance(mat, str) else 'TruckPaint']; v = 0
        for j, L in enumerate(loops):
            L = [np.array(p, float) for p in L]; u = 0
            if j: v += float(np.mean([np.linalg.norm(a - b) for a, b in zip(L, prev)]))
            for i in range(n + 1):
                if i: u += np.linalg.norm(L[i % n] - L[i - 1])
                V.append(L[i % n]); UV.append((u / t, v / t))
            prev = L
        F = []; K = []
        for j in range(len(loops) - 1):
            for i in range(n):
                F.append((j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i)); K.append(matfn(j, i) if matfn else mat)
        s.addm(V, F, UV, K)
        for on, L, rev in ((cap0, loops[0], True), (cap1, loops[-1], False)):
            if on: f = tuple(range(n)); s.add(L, [f[::-1] if rev else f], [((p[0] + p[2]) / t, p[1] / t) for p in L], mat)
    def rbox(s, c, size, r, mat, n=3, top=True, bottom=True):
        """rounded box, c = centre of base"""
        if s.lod == 2: s.box(c, size, mat, bottom=bottom); return
        r = min(r, size[0] * .49, size[1] * .49, size[2] * .49); n = n if s.lod == 0 else 1; x, y, z = c; a, b, h = size[0] / 2, size[1] / 2, size[2]
        def loop(ins, zz):
            o = []; rr = max(r - ins, 1e-3)
            for cx, cy, q in ((a - r, -b + r, -90), (a - r, b - r, 0), (-a + r, b - r, 90), (-a + r, -b + r, 180)):
                for k in range(n + 1): w = math.radians(q + 90 * k / n); o.append((x + cx + math.cos(w) * rr, y + cy + math.sin(w) * rr, zz))
            return o
        q = [math.radians(90 * k / n) for k in range(n + 1)]
        L = [loop(r * (1 - math.sin(w)), z + r * (1 - math.cos(w))) for w in q] + [loop(r * (1 - math.cos(w)), z + h - r * (1 - math.sin(w))) for w in q]
        s.loft(L, mat, cap0=bottom, cap1=top)
    def decal(s, c, w, h, rect, face, mat='TruckDecals'):
        """plate from the decal atlas; rect = u0,v0,u1,v1 (v up); faces x+/x-/y+/y- in the working frame"""
        x, y, z = c; a, b = w / 2, h / 2; u0, v0, u1, v1 = rect
        p = {'x+': [(x, y - a, z - b), (x, y + a, z - b), (x, y + a, z + b), (x, y - a, z + b)], 'x-': [(x, y + a, z - b), (x, y - a, z - b), (x, y - a, z + b), (x, y + a, z + b)],
             'y-': [(x - a, y, z - b), (x + a, y, z - b), (x + a, y, z + b), (x - a, y, z + b)], 'y+': [(x + a, y, z - b), (x - a, y, z - b), (x - a, y, z + b), (x + a, y, z + b)]}[face]
        s.add(p, [(0, 1, 2, 3)], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], mat)
    def anchor(s, name, p, yaw=0):
        if s.lod == 0: s.anch.append((name, tuple(p), yaw))
    # ---- primitives
    def quad(s, a, b, c, d, mat, uv=None, off=(0, 0)):
        a, b, c, d = (np.array(q, float) for q in (a, b, c, d)); t = TILE[mat]
        if uv is None:
            w = np.linalg.norm(b - a); h = np.linalg.norm(d - a); n = np.cross(b - a, d - a); n /= np.linalg.norm(n) + 1e-9
            if abs(n[2]) > .9: uv = [(p[0] / t, p[1] / t) for p in (a, b, c, d)]
            else:
                ax = (b - a) / (w + 1e-9); u0 = float(a @ ax)
                uv = [((u0 + off[0]) / t, (a[2] + off[1]) / t), ((u0 + w + off[0]) / t, (b[2] + off[1]) / t), ((u0 + w + off[0]) / t, (b[2] + h + off[1]) / t), ((u0 + off[0]) / t, (a[2] + h + off[1]) / t)]
        s.add([a, b, c, d], [(0, 1, 2, 3)], uv, mat)
    def box(s, c, size, mat, yaw=0, top=None, bottom=False, skip='', off=(0, 0)):
        """c = centre of base (x,y,z)"""
        x, y, z = c; sx, sy, sz = (q / 2 for q in size); H = size[2]; ca, sa = math.cos(yaw), math.sin(yaw)
        P = lambda u, v, w: (x + u * ca - v * sa, y + u * sa + v * ca, z + w)
        if 's' not in skip: s.quad(P(-sx, -sy, 0), P(sx, -sy, 0), P(sx, -sy, H), P(-sx, -sy, H), mat, off=off)
        if 'e' not in skip: s.quad(P(sx, -sy, 0), P(sx, sy, 0), P(sx, sy, H), P(sx, -sy, H), mat, off=off)
        if 'n' not in skip: s.quad(P(sx, sy, 0), P(-sx, sy, 0), P(-sx, sy, H), P(sx, sy, H), mat, off=off)
        if 'w' not in skip: s.quad(P(-sx, sy, 0), P(-sx, -sy, 0), P(-sx, -sy, H), P(-sx, sy, H), mat, off=off)
        if 't' not in skip: s.quad(P(-sx, -sy, H), P(sx, -sy, H), P(sx, sy, H), P(-sx, sy, H), top or mat)
        if bottom: s.quad(P(-sx, sy, 0), P(sx, sy, 0), P(sx, -sy, 0), P(-sx, -sy, 0), mat)
    def beam(s, p0, p1, w, h, mat, up=(0, 0, 1), caps=True):
        p0, p1 = np.array(p0, float), np.array(p1, float); d = p1 - p0; L = np.linalg.norm(d)
        if L < 1e-6: return
        d /= L; up = np.array(up, float)
        if abs(d @ up) > .99: up = np.array((0, 1., 0))
        r = np.cross(d, up); r /= np.linalg.norm(r); u = np.cross(r, d); t = TILE[mat]
        o = [r * sx * w / 2 + u * sy * h / 2 for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; lens = (w, h, w, h); cum = 0
        for i in range(4):
            a, b = o[i], o[(i + 1) % 4]
            s.add([p0 + a, p0 + b, p1 + b, p1 + a], [(3, 2, 1, 0)], [(cum / t, 0), ((cum + lens[i]) / t, 0), ((cum + lens[i]) / t, L / t), (cum / t, L / t)], mat); cum += lens[i]
        if caps:
            s.add([p0 + q for q in o], [(0, 1, 2, 3)], [(0, 0), (w / t, 0), (w / t, h / t), (0, h / t)], mat)
            s.add([p1 + q for q in o], [(3, 2, 1, 0)], [(0, 0), (w / t, 0), (w / t, h / t), (0, h / t)], mat)
    def seg(s, n):
        return max(6 if n < 16 else 10, int(n * (1, .55, .32)[s.lod]))
    def cyl(s, p0, p1, r0, r1, mat, n=16, caps='both', capmat=None, minseg=None):
        p0, p1 = np.array(p0, float), np.array(p1, float); d = p1 - p0; L = np.linalg.norm(d)
        if L < 1e-6: return
        d /= L; n = s.seg(n); up = np.array((0, 0, 1.)) if abs(d[2]) < .99 else np.array((1., 0, 0))
        r = np.cross(up, d); r /= np.linalg.norm(r); u = np.cross(d, r); t = TILE[mat]
        a = np.linspace(0, 2 * np.pi, n + 1); ring = np.outer(np.cos(a), r) + np.outer(np.sin(a), u); circ = 2 * math.pi * max(r0, r1)
        cu = max(1, round(circ / t)) if circ > t * .6 else circ / t
        V = np.concatenate([p0 + ring * r0, p1 + ring * r1]); UV = [(i / n * cu, 0) for i in range(n + 1)] + [(i / n * cu, L / t) for i in range(n + 1)]
        s.add(V, [(i, i + 1, n + 2 + i, n + 1 + i) for i in range(n)], UV, mat)
        cm = capmat or mat; tc = TILE[cm]
        for p, rr, on, flip in ((p0, r0, caps in ('both', 'bot'), True), (p1, r1, caps in ('both', 'top'), False)):
            if on and rr > 1e-4:
                f = tuple(range(n)); s.add(p + ring[:n] * rr, [f[::-1] if flip else f], [(math.cos(q) * rr / tc, math.sin(q) * rr / tc) for q in a[:n]], cm)
    def revolve(s, c, prof, mat, n=64, uv='tile', ur=1, flip=False, a0=0, a1=2 * math.pi, vr=None):
        """prof [(r,z)...]; uv 'unique' maps v to height fraction, u repeats ur times"""
        n = s.seg(n); c = np.array(c, float); a = np.linspace(a0, a1, n + 1); t = TILE[mat]; V = []; UV = []; run = 0
        z0 = min(p[1] for p in prof); z1 = max(p[1] for p in prof)
        if vr: z0, z1 = vr
        for j, (r, z) in enumerate(prof):
            if j: run += math.hypot(r - prof[j - 1][0], z - prof[j - 1][1])
            for i, q in enumerate(a):
                V.append(c + (math.cos(q) * r, math.sin(q) * r, z))
                UV.append((i / n * ur, (z - z0) / (z1 - z0)) if uv == 'unique' else (i / n * max(1, round(2 * math.pi * max(p[0] for p in prof) / t)), run / t))
        F = []
        for j in range(len(prof) - 1):
            for i in range(n):
                q = (j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i); F.append(q[::-1] if flip else q)
        s.add(V, F, UV, mat)
    def disc(s, c, r, mat, n=32, r0=0, down=False):
        s.revolve(c, [(r, 0), (max(r0, 1e-3), 0)], mat, n, flip=down)
    def pipe(s, pts, r, mat, n=14, flanges=0):
        pts = [np.array(p, float) for p in pts]; out = [pts[0]]
        for i in range(1, len(pts) - 1):
            a, b, c = pts[i - 1], pts[i], pts[i + 1]; da, dc = a - b, c - b; la, lc = np.linalg.norm(da), np.linalg.norm(dc); q = min(r * 2.6, la * .45, lc * .45)
            p0, p1 = b + da / la * q, b + dc / lc * q; k = (1, 3, 5)[2 - s.lod]
            for j in range(k + 1):
                t = j / k; out.append((1 - t) ** 2 * p0 + 2 * t * (1 - t) * b + t * t * p1)
        out.append(pts[-1]); n = s.seg(n); t = TILE[mat]; a = np.linspace(0, 2 * np.pi, n + 1); V = []; UV = []; run = 0; prev = None
        cu = max(1, round(2 * math.pi * r / t))
        for j, p in enumerate(out):
            d = (out[min(j + 1, len(out) - 1)] - out[max(j - 1, 0)]); d /= np.linalg.norm(d) + 1e-9
            if prev is None: up = np.array((0, 0, 1.)) if abs(d[2]) < .9 else np.array((1., 0, 0))
            else: up = prev
            e = np.cross(d, up); e /= np.linalg.norm(e) + 1e-9; u = np.cross(e, d); prev = u
            if j: run += np.linalg.norm(p - out[j - 1])
            for i, q in enumerate(a): V.append(p + (math.cos(q) * e + math.sin(q) * u) * r); UV.append((i / n * cu, run / t))
        s.add(V, [(j * (n + 1) + i, (j + 1) * (n + 1) + i, (j + 1) * (n + 1) + i + 1, j * (n + 1) + i + 1) for j in range(len(out) - 1) for i in range(n)], UV, mat)
        if s.lod < 2:
            cu = [(math.cos(q) * r / t, math.sin(q) * r / t) for q in a[:n]]; e0 = (len(out) - 1) * (n + 1)
            s.add(V[:n], [tuple(range(n))], cu, mat); s.add(V[e0:e0 + n], [tuple(range(n))[::-1]], cu, mat)
    # ---- details (LOD0 only unless stated)
    def railing(s, pts, mat='SteelYellow', h=1.1, closed=False, step=2.0):
        if s.lod > 0: return
        P = [np.array(p, float) for p in pts]
        if closed: P = P + [P[0]]
        for a, b in zip(P[:-1], P[1:]):
            L = np.linalg.norm(b - a); k = max(1, int(round(L / step)))
            for z in (h, h * .55): s.beam(a + (0, 0, z), b + (0, 0, z), .05, .05, mat, caps=False)
            s.beam(a + (0, 0, .07), b + (0, 0, .07), .02, .14, mat, caps=False)
            for i in range(k): q = a + (b - a) * i / k; s.beam(q, q + (0, 0, h), .05, .05, mat, caps=False)
    def ringrail(s, c, r, mat='SteelYellow', n=28):
        a = np.linspace(0, 2 * np.pi, n, endpoint=False); s.railing([(c[0] + math.cos(q) * r, c[1] + math.sin(q) * r, c[2]) for q in a], mat, closed=True, step=9)
    def ladder(s, pfun, z0, z1, ang, mat='SteelGrey', cage=True):
        """pfun(z) -> radius at height; ladder on a tapering round body at angle ang"""
        if s.lod > 0: return
        d = np.array((math.cos(ang), math.sin(ang), 0)); t = np.array((-d[1], d[0], 0)); step = 6.0; z = z0
        while z < z1 - .01:
            zn = min(z + step, z1); a, b = pfun(z) + .25, pfun(zn) + .25
            for sg in (-.25, .25): s.beam(d * a + t * sg + (0, 0, z), d * b + t * sg + (0, 0, zn), .06, .06, mat, caps=False)
            for k in range(int((zn - z) / .6)):
                q = z + k * .6; rr = pfun(q) + .25; s.beam(d * rr - t * .25 + (0, 0, q), d * rr + t * .25 + (0, 0, q), .03, .03, mat, caps=False)
            if cage:
                for q in (z + 1, z + 3, z + 5):
                    if q > z1: break
                    rr = pfun(q) + .25; pr = [d * rr - t * .36, d * (rr + .5) - t * .36, d * (rr + .78), d * (rr + .5) + t * .36, d * rr + t * .36]
                    for e, f in zip(pr[:-1], pr[1:]): s.beam(e + (0, 0, q), f + (0, 0, q), .02, .07, mat, caps=False)
                for o in ((.5, -.36), (.78, 0), (.5, .36)): s.beam(d * (a + o[0]) + t * o[1] + (0, 0, z), d * (b + o[0]) + t * o[1] + (0, 0, zn), .05, .02, mat, caps=False)
            z = zn
    def stairs(s, x, y, z0, z1, mat='SteelGrey', w=1.3, run=5.0, flight=3.0, dx=1, rail=True):
        """zig-zag steel stair tower along x, footprint run+2.6 by 2*w+.3"""
        if s.lod > 1: s.box((x + dx * (run / 2 + 1.3), y, z0), (run + 2.6, 2 * w + .3, z1 - z0), 'SteelGrey'); return
        z = z0; k = 0; n = max(1, round((z1 - z0) / flight)); fh = (z1 - z0) / n
        for i in range(n):
            yy = y + (-1 if i % 2 == 0 else 1) * (w / 2 + .1); xa, xb = (x + dx * 1.3, x + dx * (1.3 + run)) if i % 2 == 0 else (x + dx * (1.3 + run), x + dx * 1.3)
            for sg in (-w / 2, w / 2): s.beam((xa, yy + sg, z), (xb, yy + sg, z + fh), .06, .28, mat, caps=False)
            if s.lod == 0:
                m = 15
                for j in range(m): t = (j + .5) / m; s.box((xa + (xb - xa) * t, yy, z + fh * t - .02), (.30, w, .04), mat, bottom=True)
                for sg in (-w / 2, w / 2):
                    for hh in (1.05, .55): s.beam((xa, yy + sg, z + hh), (xb, yy + sg, z + fh + hh), .045, .045, 'SteelYellow', caps=False)
            else: s.beam((xa, yy, z), (xb, yy, z + fh), w, .05, mat)
            px = xb + (dx if i % 2 == 0 else -dx) * .65; s.box((px, y, z + fh - .08), (1.3, 2 * w + .3, .08), mat, bottom=True)
            if s.lod == 0:
                ex = px + (dx if i % 2 == 0 else -dx) * .62; s.railing([(ex, y - w - .1, z + fh), (ex, y + w + .1, z + fh)], step=1.2)
            z += fh
        for cx in (x, x + dx * (run + 2.6)):
            for cy in (y - w - .15, y + w + .15): s.beam((cx, cy, z0), (cx, cy, z1 + 1.1), .2, .2, mat)
    def lattice(s, base, w0, w1, h, mat='SteelGrey', bays=8, t=.18):
        """square lattice mast"""
        x, y, z = base; B = bays if s.lod == 0 else max(2, bays // 2)
        L = [(w0 + (w1 - w0) * i / B, z + h * i / B) for i in range(B + 1)]; cs = ((-1, -1), (1, -1), (1, 1), (-1, 1))
        for i in range(B):
            (a, za), (b, zb) = L[i], L[i + 1]
            for j in range(4):
                p = lambda c, q, zz: (x + c[0] * q / 2, y + c[1] * q / 2, zz)
                c0, c1 = cs[j], cs[(j + 1) % 4]; s.beam(p(c0, a, za), p(c0, b, zb), t, t, mat, caps=False)
                if s.lod < 2:
                    s.beam(p(c0, a, za), p(c1, b, zb), t * .5, t * .5, mat, caps=False)
                    if s.lod == 0: s.beam(p(c1, a, za), p(c0, b, zb), t * .5, t * .5, mat, caps=False)
                    s.beam(p(c0, b, zb), p(c1, b, zb), t * .6, t * .6, mat, caps=False)
    def sign(s, k, c, w, face='s', h=None):
        """plate k of the sign atlas, centred at c, facing s/n/e/w"""
        h = h or w / 2; u0 = (k % 2) * .5; v1 = 1 - (k // 2) * .25; x, y, z = c; a = w / 2; b = h / 2
        p = dict(s=[(x - a, y, z - b), (x + a, y, z - b), (x + a, y, z + b), (x - a, y, z + b)], n=[(x + a, y, z - b), (x - a, y, z - b), (x - a, y, z + b), (x + a, y, z + b)],
                 e=[(x, y - a, z - b), (x, y + a, z - b), (x, y + a, z + b), (x, y - a, z + b)], w=[(x, y + a, z - b), (x, y - a, z - b), (x, y - a, z + b), (x, y + a, z + b)])[face]
        s.add(p, [(0, 1, 2, 3)], [(u0, v1 - .25), (u0 + .5, v1 - .25), (u0 + .5, v1), (u0, v1)], 'Signs')
    def beacon(s, p, kind='Steady', idx=0):
        """red obstacle light body + anchor"""
        x, y, z = p; r = .34 if kind == 'Flash' else .2
        if s.lod < 2:
            s.cyl((x, y, z), (x, y, z + .25), r * .8, r * .8, 'SteelGrey', 10); s.cyl((x, y, z + .25), (x, y, z + .25 + r * 2), r, r * .85, 'BeaconGlass', 12)
        s.anchor(f'ANCHOR_Beacon{kind}_{idx:02d}', (x, y, z + .25 + r))
