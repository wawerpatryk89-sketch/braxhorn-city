"""OBÓZ — mimika: podgląd z gładkim cieniowaniem (normalne wierzchołków jak w grze), tekstura z filtrem dwuliniowym,
kolor per wierzchołek (gradienty zębów, głębia pyska), nadpróbkowanie ×2 (bez schodków). Do akceptacji właściciela."""
import numpy as np
from PIL import Image


def normalne_gladkie(P, prog=1e-6):
    """Normalne wierzchołków: średnia normalnych trójkątów (ważona polem) po wspólnej pozycji."""
    from scipy.spatial import cKDTree
    T = P.reshape(-1, 3, 3)
    fn = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
    Nv = np.repeat(fn, 3, axis=0)
    t = cKDTree(P)
    pary = t.query_pairs(prog, output_type='ndarray')
    acc = Nv.copy()
    if len(pary):
        np.add.at(acc, pary[:, 0], Nv[pary[:, 1]])
        np.add.at(acc, pary[:, 1], Nv[pary[:, 0]])
    L = np.linalg.norm(acc, axis=1, keepdims=True)
    return acc / np.maximum(L, 1e-12)


def _probka(tex, u, v):
    h, w = tex.shape[:2]
    x = (u % 1.0) * w - .5; y = ((1 - v) % 1.0) * h - .5
    x0 = np.floor(x).astype(int); y0 = np.floor(y).astype(int)
    fx = (x - x0)[..., None]; fy = (y - y0)[..., None]
    x0c = np.clip(x0, 0, w - 1); x1c = np.clip(x0 + 1, 0, w - 1)
    y0c = np.clip(y0, 0, h - 1); y1c = np.clip(y0 + 1, 0, h - 1)
    t = tex.astype(np.float32)
    return (t[y0c, x0c] * (1 - fx) * (1 - fy) + t[y0c, x1c] * fx * (1 - fy) + t[y1c, x0c] * (1 - fx) * fy + t[y1c, x1c] * fx * fy)


def renderuj(warstwy, kam, polowa_szer, W, H, tlo=(150, 150, 150), swiatlo=None, ss=2, persp=None):
    """warstwy: dict(P=n*3x3, N=n*3x3|None, UV=n*3x2|None, tex=HxWx3|None, kol=n*3x3|rgb|None, mnoz=n*3|None, blysk=0..1).
    kam = (oko, prawo, góra, przód)."""
    W2, H2 = W * ss, H * ss
    oko, r, u, f = kam
    L = np.asarray(swiatlo if swiatlo is not None else (-f + .55 * u + .35 * r), float); L /= np.linalg.norm(L)
    Hh = L - f; Hh /= np.linalg.norm(Hh)
    col = np.zeros((H2, W2, 3), np.float32); col[:] = tlo
    zb = np.full((H2, W2), np.inf, np.float32)
    polowa_wys = polowa_szer * H / W
    for war in warstwy:
        P = war['P']; n3 = len(P); T = n3 // 3
        if not T:
            continue
        N = war.get('N')
        if N is None:
            N = normalne_gladkie(P)
        UV = war.get('UV'); tex = war.get('tex'); kol = war.get('kol'); mn = war.get('mnoz'); bl = war.get('blysk', 0.0)
        kolv = None
        if kol is not None:
            kol = np.asarray(kol, np.float32)
            kolv = np.broadcast_to(kol, (n3, 3)) if kol.ndim == 1 else kol
        Q = P - oko
        x, y, z = Q @ r, Q @ u, Q @ f
        if persp:
            t_ = np.tan(np.radians(persp) / 2); zz = np.maximum(z, 1e-3)
            sx = (x / (zz * t_) * .5 + .5) * W2; sy = (.5 - y / (zz * t_ * H / W) * .5) * H2
        else:
            sx = (x / polowa_szer * .5 + .5) * W2; sy = (.5 - y / polowa_wys * .5) * H2
        sx = sx.reshape(T, 3); sy = sy.reshape(T, 3); sz = z.reshape(T, 3)
        Nt = N.reshape(T, 3, 3)
        x0 = np.floor(sx.min(1)).astype(int); x1 = np.ceil(sx.max(1)).astype(int)
        y0 = np.floor(sy.min(1)).astype(int); y1 = np.ceil(sy.max(1)).astype(int)
        ok = (x1 >= 0) & (x0 < W2) & (y1 >= 0) & (y0 < H2)
        UVt = UV.reshape(T, 3, 2) if UV is not None else None
        Kt = kolv.reshape(T, 3, 3) if kolv is not None else None
        Mt = np.asarray(mn, np.float32).reshape(T, 3) if mn is not None else None
        for t in np.nonzero(ok)[0]:
            xs, ys = sx[t], sy[t]
            a0, a1 = max(x0[t], 0), min(x1[t], W2 - 1); b0, b1 = max(y0[t], 0), min(y1[t], H2 - 1)
            if a0 > a1 or b0 > b1:
                continue
            d = (ys[1] - ys[2]) * (xs[0] - xs[2]) + (xs[2] - xs[1]) * (ys[0] - ys[2])
            if abs(d) < 1e-12:
                continue
            gx, gy = np.meshgrid(np.arange(a0, a1 + 1) + .5, np.arange(b0, b1 + 1) + .5)
            w0 = ((ys[1] - ys[2]) * (gx - xs[2]) + (xs[2] - xs[1]) * (gy - ys[2])) / d
            w1 = ((ys[2] - ys[0]) * (gx - xs[2]) + (xs[0] - xs[2]) * (gy - ys[2])) / d
            w2 = 1 - w0 - w1
            ins = (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
            if not ins.any():
                continue
            zz = w0 * sz[t, 0] + w1 * sz[t, 1] + w2 * sz[t, 2]
            sub = zb[b0:b1 + 1, a0:a1 + 1]
            m = ins & (zz < sub)
            if not m.any():
                continue
            w0m, w1m, w2m = w0[m], w1[m], w2[m]
            nn = Nt[t, 0] * w0m[:, None] + Nt[t, 1] * w1m[:, None] + Nt[t, 2] * w2m[:, None]
            nn /= np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-9)
            if (nn @ f).mean() > 0:            # tył powierzchni (wnętrze) — odwróć, jak dwustronny materiał
                nn = -nn
            dif = np.clip(nn @ L, 0, 1)
            sh = .42 + .7 * dif
            if Mt is not None:
                sh = sh * (Mt[t, 0] * w0m + Mt[t, 1] * w1m + Mt[t, 2] * w2m)
            if UVt is not None and tex is not None:
                uu = w0m * UVt[t, 0, 0] + w1m * UVt[t, 1, 0] + w2m * UVt[t, 2, 0]
                vv = w0m * UVt[t, 0, 1] + w1m * UVt[t, 1, 1] + w2m * UVt[t, 2, 1]
                px = _probka(tex, uu, vv)
            elif Kt is not None:
                px = Kt[t, 0] * w0m[:, None] + Kt[t, 1] * w1m[:, None] + Kt[t, 2] * w2m[:, None]
            else:
                px = np.full((m.sum(), 3), 200, np.float32)
            px = px * sh[:, None]
            if bl:
                px = px + 255 * bl * np.clip(nn @ Hh, 0, 1)[:, None] ** 40
            sub[m] = zz[m]
            col[b0:b1 + 1, a0:a1 + 1][m] = px
    im = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8))
    return im.resize((W, H), Image.LANCZOS) if ss > 1 else im
