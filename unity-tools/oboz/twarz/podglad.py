"""OBÓZ — mimika: wczytanie postaci Areny (model.bytes), pozy, rasteryzator z teksturą (podglądy i filmy twarzy do akceptacji)."""
import sys
import os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'tarcze'))
import numpy as np
from PIL import Image
import arena_rig  # noqa: E402

# katalog SourceData eksportu Areny (prywatny, poza gitem): zmienna BRAX_ARENA_SOURCE albo miejsce przywrócenia w obozie
SRC = os.environ.get('BRAX_ARENA_SOURCE', os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..',
                     'unity-city', 'Assets', 'Source', 'Prywatne', 'Oboz', 'Arena', 'SourceData')).rstrip('/') + '/'


def postac(kto):
    return arena_rig.Postac(SRC + kto)


def tekstura(kto):
    return np.asarray(Image.open(SRC + kto + '/color.png').convert('RGB'))


def bind_pozycje(p):
    """Pozycje wierzchołków w pozie spoczynkowej (świat) + kość dominująca + uv."""
    me = p.model['meshes'][0]
    A = me['attributes']
    P = np.array(A['position']['array'], dtype=np.float64).reshape(-1, 3)
    UV = np.array(A['uv']['array'], dtype=np.float64).reshape(-1, 2)
    sw = p.swiat(p.lokal())
    S = p.skin(sw)
    return S[:, :3], S[:, 3:6], S[:, 6:8], sw


def kamera(oko, cel, gora=(0, 1, 0)):
    f = np.asarray(cel, float) - np.asarray(oko, float); f /= np.linalg.norm(f)
    r = np.cross(f, gora); r /= np.linalg.norm(r)
    u = np.cross(r, f)
    return np.asarray(oko, float), r, u, f


def renderuj(warstwy, kam, polowa_szer, W, H, tlo=(150, 150, 150), swiatlo=None, persp=None):
    """warstwy: lista (P[n*3,3] trójkąty po kolei, UV[n*3,2] lub None, tekstura HxWx3 lub kolor rgb).
    kam = (oko, prawo, góra, przód). Rzut prostokątny (polowa_szer = pół szerokości kadru w metrach)
    albo perspektywa (persp = kąt widzenia w stopniach)."""
    oko, r, u, f = kam
    L = np.asarray(swiatlo if swiatlo is not None else (-f + .5 * u + .3 * r), float); L /= np.linalg.norm(L)
    col = np.zeros((H, W, 3)); col[:] = tlo
    zb = np.full((H, W), np.inf)
    polowa_wys = polowa_szer * H / W
    for war in warstwy:
        P, UV, tex = war[:3]
        mult = war[3] if len(war) > 3 else None
        Q = P - oko
        x, y, z = Q @ r, Q @ u, Q @ f
        if persp:
            t = np.tan(np.radians(persp) / 2)
            zz = np.maximum(z, 1e-3)
            sx = (x / (zz * t) * .5 + .5) * W
            sy = (.5 - y / (zz * t * H / W) * .5) * H
        else:
            sx = (x / polowa_szer * .5 + .5) * W
            sy = (.5 - y / polowa_wys * .5) * H
        T = len(P) // 3
        sx = sx.reshape(T, 3); sy = sy.reshape(T, 3); sz = z.reshape(T, 3)
        Pt = P.reshape(T, 3, 3)
        n = np.cross(Pt[:, 1] - Pt[:, 0], Pt[:, 2] - Pt[:, 0])
        nl = np.linalg.norm(n, axis=1); nl[nl == 0] = 1
        lam = np.abs((n / nl[:, None]) @ L)
        x0 = np.floor(sx.min(1)).astype(int); x1 = np.ceil(sx.max(1)).astype(int)
        y0 = np.floor(sy.min(1)).astype(int); y1 = np.ceil(sy.max(1)).astype(int)
        ok = (x1 >= 0) & (x0 < W) & (y1 >= 0) & (y0 < H) & (sz.min(1) > 0 if persp else True)
        UVt = UV.reshape(T, 3, 2) if UV is not None else None
        for t in np.nonzero(ok)[0]:
            xs, ys = sx[t], sy[t]
            a0, a1 = max(x0[t], 0), min(x1[t], W - 1)
            b0, b1 = max(y0[t], 0), min(y1[t], H - 1)
            if a0 > a1 or b0 > b1:
                continue
            d = (ys[1] - ys[2]) * (xs[0] - xs[2]) + (xs[2] - xs[1]) * (ys[0] - ys[2])
            if abs(d) < 1e-12:
                continue
            gx, gy = np.meshgrid(np.arange(a0, a1 + 1) + .5, np.arange(b0, b1 + 1) + .5)
            w0 = ((ys[1] - ys[2]) * (gx - xs[2]) + (xs[2] - xs[1]) * (gy - ys[2])) / d
            w1 = ((ys[2] - ys[0]) * (gx - xs[2]) + (xs[0] - xs[2]) * (gy - ys[2])) / d
            w2 = 1 - w0 - w1
            ins = (w0 >= 0) & (w1 >= 0) & (w2 >= 0)
            if not ins.any():
                continue
            zz = w0 * sz[t, 0] + w1 * sz[t, 1] + w2 * sz[t, 2]
            sub = zb[b0:b1 + 1, a0:a1 + 1]
            m = ins & (zz < sub)
            if not m.any():
                continue
            sh = (.5 + .62 * lam[t]) * (mult[t] if mult is not None else 1.0)
            if UVt is not None:
                uu = w0 * UVt[t, 0, 0] + w1 * UVt[t, 1, 0] + w2 * UVt[t, 2, 0]
                vv = w0 * UVt[t, 0, 1] + w1 * UVt[t, 1, 1] + w2 * UVt[t, 2, 1]
                tx = np.clip((uu % 1.0) * tex.shape[1], 0, tex.shape[1] - 1).astype(int)
                ty = np.clip(((1 - vv) % 1.0) * tex.shape[0], 0, tex.shape[0] - 1).astype(int)
                px = tex[ty, tx].astype(float) * sh
            else:
                px = np.broadcast_to(np.asarray(tex, float) * sh, gx.shape + (3,))
            sub[m] = zz[m]
            col[b0:b1 + 1, a0:a1 + 1][m] = px[m]
    return Image.fromarray(np.clip(col, 0, 255).astype(np.uint8))


def macierze_skory(p, sw):
    """Macierz skórowania 4x4 dla każdego wierzchołka (kolejność jak skin()) — S·(bind·P)."""
    me = p.model['meshes'][0]
    A = me['attributes']
    bind = arena_rig.m4(me['bindMatrix'])
    kosci = np.stack([sw[b] @ arena_rig.m4(inv) for b, inv in zip(me['bones'], me['inverses'])])
    idx = np.concatenate([np.array(A['skinIndex']['array']).reshape(-1, 4), np.array(A['skinIndex2']['array']).reshape(-1, 4)], 1).astype(int)
    wag = np.concatenate([np.array(A['skinWeight']['array']).reshape(-1, 4), np.array(A['skinWeight2']['array']).reshape(-1, 4)], 1)
    wag = wag / np.maximum(wag.sum(1, keepdims=True), 1e-9)
    S = np.einsum('vk,vkij->vij', wag, kosci[idx])
    return S @ bind
