"""Signed-distance modelling: organic bodywork with real fillets, recesses and panel gaps. p = (N,3) float32, metres."""
import numpy as np, time
from skimage.measure import marching_cubes
import fast_simplification as fs
F = np.float32
def length(*a): return np.sqrt(sum(q * q for q in a))
def smax(a, b, k): h = np.maximum(k - np.abs(a - b), 0) / k; return np.maximum(a, b) + h * h * h * k / 6
def smin(a, b, k): return -smax(-a, -b, k)
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def rbox(p, c, h, r):
    """rounded box: centre, half sizes, edge radius"""
    q = np.abs(p - np.array(c, F)) - (np.array(h, F) - r); return length(*np.maximum(q, 0).T) + np.minimum(q.max(1), 0) - r
def poly(u, v, P, r=0.):
    """2-D polygon, rounded corners of radius r (outline keeps its size)"""
    P = np.array(P, float); n = len(P)
    if r > 0:   # inset corners
        Q = []
        ar = sum(P[i][0] * P[(i + 1) % n][1] - P[(i + 1) % n][0] * P[i][1] for i in range(n)); P = P if ar > 0 else P[::-1]
        for i in range(n):
            a, b, c = P[i - 1], P[i], P[(i + 1) % n]; e0 = (b - a) / np.linalg.norm(b - a); e1 = (c - b) / np.linalg.norm(c - b); n0 = np.array((-e0[1], e0[0])); n1 = np.array((-e1[1], e1[0])); m = n0 + n1; Q.append(b + m * r / (1 + n0 @ n1))
        P = np.array(Q)
    d = np.full(u.shape, 1e9, F); s = np.ones(u.shape, F); j = n - 1
    for i in range(n):
        ex, ey = P[j] - P[i]; wx, wy = u - P[i][0], v - P[i][1]; t = np.clip((wx * ex + wy * ey) / (ex * ex + ey * ey), 0, 1); d = np.minimum(d, (wx - ex * t) ** 2 + (wy - ey * t) ** 2)
        c0 = v >= P[i][1]; c1 = v < P[j][1]; c2 = ex * wy > ey * wx; s = np.where((c0 & c1 & c2) | (~c0 & ~c1 & ~c2), -s, s); j = i
    return (s * np.sqrt(d) - r).astype(F)
def outline(P, r, seg=7):
    """points of the rounded polygon, counter-clockwise"""
    P = np.array(P, float); n = len(P); ar = sum(P[i][0] * P[(i + 1) % n][1] - P[(i + 1) % n][0] * P[i][1] for i in range(n)); P = P if ar > 0 else P[::-1]; O = []
    for i in range(n):
        a, b, c = P[i - 1], P[i], P[(i + 1) % n]; e0 = (b - a) / np.linalg.norm(b - a); e1 = (c - b) / np.linalg.norm(c - b); n0 = np.array((-e0[1], e0[0])); n1 = np.array((-e1[1], e1[0])); m = b + (n0 + n1) * r / (1 + n0 @ n1); a0 = np.arctan2(-n0[1], -n0[0]); da = (np.arctan2(-n1[1], -n1[0]) - a0 + np.pi) % (2 * np.pi) - np.pi
        for k in range(seg + 1): w = a0 + da * k / seg; O.append(m + r * np.array((np.cos(w), np.sin(w))))
    O = np.array(O); D = []
    for i in range(len(O)):     # even spacing along straight edges
        a, b = O[i], O[(i + 1) % len(O)]; k = max(1, int(np.linalg.norm(b - a) / .05)); D += [a + (b - a) * q / k for q in range(k)]
    return np.array(D)
def grad(f, p, e=.0015):
    g = np.stack([f(p + np.array(d, F) * e) - f(p - np.array(d, F) * e) for d in ((1, 0, 0), (0, 1, 0), (0, 0, 1))], -1); return g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)

def extract(f, lo, hi, res, tris, mirror=True, fix=2, nrm_eps=None):
    """surface mesh of f<0 inside the box; f must accept any y when mirror=False, y>=0 half when mirror=True. returns V, F, N"""
    t0 = time.time(); lo = np.array(lo, float); hi = np.array(hi, float); B = 8; lo[1] = 0 if mirror else lo[1]; n = np.ceil((hi - lo) / res / B).astype(int) * B + 1
    ax = [lo[i] + np.arange(n[i]) * res for i in range(3)]; vol = np.full(n, 1, F); nb = (n - 1) // B
    c = np.stack(np.meshgrid(*[lo[i] + (np.arange(nb[i]) + .5) * B * res for i in range(3)], indexing='ij'), -1).reshape(-1, 3).astype(F); d = f(c); R = B * res * .87 * 1.35 + res * 2; near = np.abs(d) < R
    ids = np.stack(np.meshgrid(*[np.arange(k) for k in nb], indexing='ij'), -1).reshape(-1, 3)
    for (i, j, k), s in zip(ids[~near & (d < 0)], d[~near & (d < 0)]): vol[i * B:i * B + B + 1, j * B:j * B + B + 1, k * B:k * B + B + 1] = -1
    o = np.stack(np.meshgrid(*[np.arange(B + 1)] * 3, indexing='ij'), -1).reshape(-1, 3); act = ids[near]
    for s in range(0, len(act), 900):
        a = act[s:s + 900]; g = (a[:, None, :] * B + o[None]); p = (lo + g.reshape(-1, 3) * res).astype(F); v = f(p); g = g.reshape(-1, 3); vol[g[:, 0], g[:, 1], g[:, 2]] = v
    for w in range(3):      # close the surface at the box border (not at the mirror plane)
        S = [slice(None)] * 3
        for e in (0, -1):
            if mirror and w == 1 and e == 0: continue
            S[w] = e; vol[tuple(S)] = np.maximum(vol[tuple(S)], res * .5)
    V, T, _, _ = marching_cubes(vol, 0., spacing=(res,) * 3, allow_degenerate=False); V = V + lo; T = T[:, ::-1]; del vol
    V = V.astype(F)
    if mirror:
        on = V[:, 1] < res * 1e-3; V[on, 1] = 0; W = V.copy(); W[:, 1] *= -1; idx = np.where(on, np.arange(len(V)), np.arange(len(V)) + len(V)); V = np.concatenate([V, W]); T = np.concatenate([T, idx[T][:, ::-1]])
    G = (lambda p: f(p * np.array((1, 1, 1), F))) if not mirror else (lambda p: f(np.stack([p[:, 0], np.abs(p[:, 1]), p[:, 2]], -1)))
    raw = len(T)
    if tris and len(T) > tris:
        V, T = fs.simplify(V.astype(F), T.astype(np.int32), target_count=int(tris), agg=4); u, inv = np.unique(T, return_inverse=True); V = V[u]; T = inv.reshape(T.shape)
    for _ in range(fix): V = V - grad(G, V) * np.clip(G(V), -res, res)[:, None] * .9
    a = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); T = T[np.linalg.norm(a, axis=1) > 1e-10]
    N = grad(G, V, nrm_eps or res * .6); fn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
    if np.mean(np.einsum('ij,ij->i', fn, N[T[:, 0]]) > 0) < .5: T = T[:, ::-1]
    print(f'  {raw} -> {len(T)} tri, {time.time() - t0:.1f} s', flush=True); return V, T, N

def parts(f, lo, hi, res, cuts, budget, mirror=True, pre=None, inner=.32):
    """extract once, cut along scalar fields into material pieces with clean borders, then simplify each piece.
    cuts: list of (name, field) - a piece is where field<0 and no earlier field was <0; field None = the rest"""
    V, T, _ = extract(f, lo, hi, res, None, mirror, 1); S = lambda p: np.stack([p[:, 0], np.abs(p[:, 1]), p[:, 2]], -1); G = (lambda p: f(S(p))) if mirror else f; out = []; area = []
    if pre is not None: q = pre(S(V)).astype(np.float64); q[np.abs(q) < 1e-7] = 1e-7; V, T = clip(V, T, q)      # only the part where pre<0 (a door, or the cab without doors)
    for name, fld in cuts:
        if fld is None: A = (V, T)
        else: q = fld(S(V)).astype(np.float64); q[np.abs(q) < 1e-7] = 1e-7; A = clip(V, T, q); V, T = clip(V, T, -q)
        if len(A[1]): out.append((name, *A)); area.append(len(A[1]))
    R = []
    for (name, v, t), a in zip(out, area):
        wt = [(b / sum(area)) ** .62 * (inner if o[0] in ('CabDark', 'CabTrim') else 1.) for o, b in zip(out, area)]; k = max(60, int(budget * ((a / sum(area)) ** .62 * (inner if name in ('CabDark', 'CabTrim') else 1.)) / sum(wt)))
        if len(t) > k: v, t = fs.simplify(v.astype(F), t.astype(np.int32), target_count=k, agg=3); u, inv = np.unique(t, return_inverse=True); v = v[u]; t = inv.reshape(t.shape)
        v = v - grad(G, v) * np.clip(G(v), -res, res)[:, None] * .9; fn = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); t = t[np.linalg.norm(fn, axis=1) > 1e-10]; n = grad(G, v, res * .6); print('   ', name, len(t)); R.append((name, v, t, n))
    return R

def corner_normals(V, T, N, clean=None, lim=14.):
    """normals per triangle corner. Large flat faces keep their own direction next to narrow grooves (no spikes in reflections);
    clean = surface without grooves, its gradient is used wherever it agrees with the geometry"""
    fn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]).astype(np.float64); ar = np.linalg.norm(fn, axis=1); fu = fn / (ar[:, None] + 1e-20)
    vc = T.ravel(); fc = np.repeat(np.arange(len(T)), 3); od = np.argsort(vc, kind='stable'); cnt = np.bincount(vc, minlength=len(V)); st = np.concatenate([[0], np.cumsum(cnt)[:-1]])
    W = np.zeros((len(vc), 3)); k = cnt[vc]
    for a in range(0, len(vc), 200000):
        b = min(a + 200000, len(vc)); kk = k[a:b]; me = np.repeat(np.arange(a, b), kk); off = np.arange(kk.sum()) - np.repeat(np.cumsum(kk) - kk, kk); ot = fc[od[st[vc[me]] + off]]
        w = ar[ot] * (np.einsum('ij,ij->i', fu[fc[me]], fu[ot]) > .77)
        for c in range(3): W[a:b, c] = np.bincount(me - a, w * fu[ot, c], b - a)
    z = np.linalg.norm(W, axis=1) < 1e-14; W[z] = fu[fc[z]]; W /= np.linalg.norm(W, axis=1)[:, None] + 1e-20; co = np.cos(np.radians(lim)); O = W.copy(); G = N[vc]; ok = np.einsum('ij,ij->i', W, G) > co; O[ok] = G[ok]
    if clean is not None:
        S = np.stack([V[:, 0], np.abs(V[:, 1]), V[:, 2]], -1).astype(F); C = grad(clean, S, .004).astype(np.float64); C[:, 1] *= np.where(V[:, 1] < 0, -1, 1); C = C[vc]; ok = np.einsum('ij,ij->i', W, C) > np.cos(np.radians(18)); O[ok] = C[ok]
    return O

SMALL = dict(CabDark=1, PlasticBlack=2, CabSeat=3, CabTrim=4)
def put(m, V, T, N, mat, tile=3., clean=None, lim=14.):
    """add to an M with box-projected UVs; mat is a name or a per-face list"""
    fn = np.cross((V[T[:, 1]] - V[T[:, 0]]).astype(np.float64), (V[T[:, 2]] - V[T[:, 0]]).astype(np.float64)); ok = np.linalg.norm(fn, axis=1) > 1e-8; mat = mat if isinstance(mat, str) else [k for k, g in zip(mat, ok) if g]; T = T[ok]; fn = fn[ok]      # slivers have no direction
    axs = np.abs(fn).argmax(1); mats = [mat] * len(T) if isinstance(mat, str) else list(mat); C = corner_normals(V, T, N, clean, lim)
    from geo import TILE
    gr = np.array([SMALL.get(k, 0) for k in mats], np.int64); size = np.array([tile] + [TILE[k] for k in SMALL])        # leather, cloth and grained plastic repeat at their real size
    q = np.round(C * 60).astype(np.int64) + 64; key = (((T.ravel().astype(np.int64) * 3 + np.repeat(axs, 3)) * 8 + np.repeat(gr, 3)) << 21) | (q[:, 0] << 14) | (q[:, 1] << 7) | q[:, 2]
    u, first, inv = np.unique(key, return_index=True, return_inverse=True); vi = T.ravel()[first]; a = np.repeat(axs, 3)[first]; P = V[vi]; uv = np.where((a == 0)[:, None], P[:, [1, 2]], np.where((a == 1)[:, None], P[:, [0, 2]], P[:, [0, 1]])) / size[np.repeat(gr, 3)[first]][:, None]
    b = m.n; m.addm(P, [tuple(t) for t in inv.reshape(T.shape)], uv, mats); m.normals(b, C[first])

def patch(m, f, dir, O, mat, off=0., rings=6, inner=None, uvrect=None, start=.6, holes=None):
    """skin lying on the surface f=off inside outline O (2-D points). dir 'x+': O=(y,z), cast along -x; 'y+','y-': O=(x,z).
    inner: second outline with the same point count -> only the border ring"""
    O = np.asarray(O, float); n = len(O); C = O.mean(0); K = []; U = []
    if inner is not None: L = [O + (np.asarray(inner) - O) * t for t in np.linspace(0, 1, 3)]
    else: L = [C + (O - C) * (1 - t) for t in np.linspace(0, 1, rings + 1)[:-1]] + [C[None]]
    Q = np.concatenate(L)
    def at(q, d): z = np.zeros(len(q)); return (np.stack([z + d, q[:, 0], q[:, 1]], -1) if dir == 'x+' else np.stack([q[:, 0], z + d, q[:, 1]], -1) if dir == 'y+' else np.stack([q[:, 0], z - d, q[:, 1]], -1)).astype(F)
    t = np.full(len(Q), 6. if dir == 'x+' else 2., float)
    for _ in range(90): d = f(at(Q, t)) - off; t = t - d * .8
    P = at(Q, t); N = grad(f, P); flip = dir == 'y+'; T = []
    k = len(L) if inner is not None else len(L) - 1
    for j in range(k - 1):
        for i in range(n): a, b = j * n + i, j * n + (i + 1) % n; T += [(a, b, b + n), (a, b + n, a + n)]
    if inner is None: c = k * n; T += [((k - 1) * n + i, (k - 1) * n + (i + 1) % n, c) for i in range(n)]
    T = np.array(T); T = T[:, ::-1] if flip else T
    if uvrect is None: uv = Q / 3.
    else: a, b = O.min(0), O.max(0); w = (Q - a) / (b - a); w[:, 0] = 1 - w[:, 0] if flip else w[:, 0]; uv = np.array(uvrect[:2]) + w * (np.array(uvrect[2:]) - np.array(uvrect[:2]))
    b = m.n; m.addm(P, [tuple(t) for t in T], uv, [mat] * len(T)); m.normals(b, N)

def clip(V, T, val):
    """keep the part of the mesh where val<0, cutting triangles exactly along the outline"""
    O = val < 0; k = O[T].sum(1); out = [T[k == 3]]; V = [tuple(v) for v in V]; cache = {}
    def cut(a, b):
        q = (min(a, b), max(a, b))
        if q not in cache: t = val[a] / (val[a] - val[b]); V.append(tuple(np.array(V[a]) + (np.array(V[b]) - np.array(V[a])) * t)); cache[q] = len(V) - 1
        return cache[q]
    E = []
    for t in T[(k == 1) | (k == 2)]:
        i = int(np.argmax(O[t])) if O[t].sum() == 1 else (int(np.argmin(O[t])) + 1) % 3; a, b, c = t[i], t[(i + 1) % 3], t[(i + 2) % 3]
        if O[t].sum() == 1: E.append((a, cut(a, b), cut(a, c)))
        else: q, r = cut(b, c), cut(a, c); E += [(a, b, q), (a, q, r)]
    if E: out.append(np.array(E))
    T = np.concatenate(out); u, inv = np.unique(T, return_inverse=True); return np.array(V, F)[u], inv.reshape(T.shape)

def skin(f, region, lo, hi, res, off=0., tris=None, mirror=True):
    """open sheet of the clean surface f, offset by off, trimmed to region<0"""
    g = lambda p: f(p) - off
    V, T, N = extract(g, lo, hi, res, None, mirror, 2); R = (lambda p: region(np.stack([p[:, 0], np.abs(p[:, 1]), p[:, 2]], -1))) if mirror else region
    V, T = clip(V, T, R(V)); G = (lambda p: g(np.stack([p[:, 0], np.abs(p[:, 1]), p[:, 2]], -1))) if mirror else g
    if tris and len(T) > tris: V, T = fs.simplify(V.astype(F), T.astype(np.int32), target_count=int(tris), agg=3); u, inv = np.unique(T, return_inverse=True); V = V[u]; T = inv.reshape(T.shape)
    return V, T, grad(G, V, .004)
