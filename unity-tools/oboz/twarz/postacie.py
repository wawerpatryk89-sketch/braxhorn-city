"""OBÓZ — mimika: parametry twarzy postaci Areny (świat, poza spoczynkowa eksportu v271; metry, przód +x, góra +y).
Pomiary 2.12.2026: linia warg z tekstury (najciemniejszy pas pod nozdrzami), oczy z tekseli świecącej źrenicy."""
import sys
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import numpy as np
import podglad as T
import twarz_rig as R


def szew_punkty(P, UV, tex, ys, os_x, katy):
    Tt = P.reshape(-1, 3, 3); U = UV.reshape(-1, 3, 2)
    sel = (np.abs(Tt[:, :, 1].mean(1) - ys) < .03) & (Tt[:, :, 0].mean(1) > os_x - .1)
    Tt, U = Tt[sel], U[sel]
    pts = []
    for ang in katy:
        a = np.radians(ang); d = np.array([np.cos(a), 0, np.sin(a)])
        # najdalszy traf od osi = zewnętrzna powierzchnia
        o = np.array([os_x, ys, 0.])
        e1, e2 = Tt[:, 1] - Tt[:, 0], Tt[:, 2] - Tt[:, 0]
        pv = np.cross(d, e2); det = (e1 * pv).sum(1); ok = np.abs(det) > 1e-14; inv = 1 / np.where(ok, det, 1)
        tv = o - Tt[:, 0]; u = (tv * pv).sum(1) * inv; qv = np.cross(tv, e1); v = (d * qv).sum(1) * inv; t = (e2 * qv).sum(1) * inv
        m = ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 0)
        k = np.where(m, t, -1).argmax()
        hp = o + d * t[k]
        pts.append((hp[0], hp[2]))
    pts = np.array(pts)
    # wygładzenie: średnia ruchoma po kolejnych kątach (bez skoków od pojedynczych trójkątów)
    g = pts.copy()
    for k in range(1, len(pts) - 1):
        g[k] = (pts[k - 1] + 2 * pts[k] + pts[k + 1]) / 4
    return g


def waga_kosci(p, nazwa):
    me = p.model['meshes'][0]; A = me['attributes']
    idx = np.concatenate([np.array(A['skinIndex']['array']).reshape(-1, 4), np.array(A['skinIndex2']['array']).reshape(-1, 4)], 1).astype(int)
    wag = np.concatenate([np.array(A['skinWeight']['array']).reshape(-1, 4), np.array(A['skinWeight2']['array']).reshape(-1, 4)], 1)
    wag = wag / np.maximum(wag.sum(1, keepdims=True), 1e-9)
    kosci = np.array(me['bones'])[idx]
    cel = [p.i(n) for n in nazwa]
    return (wag * np.isin(kosci, cel)).sum(1)


BRAX = dict(
    usta=dict(y_szwu=1.551, os_x=0.115, zawias=(0.035, 1.585), kat=15.0, kacik_x=(0.118, 0.134), szer=0.046,
              pas=0.012, zuchwa_x=(0.03, 0.085), podbrodek_y=(1.47, 1.505),
              katy=list(range(-72, 73, 8)), gardlo=(0.075, 1.556, 1.536),
              kolor_jamy=(78, 22, 26), kolor_jezyka=(150, 62, 70), kolor_zebow=(206, 190, 160), zeby=(10, 10), zab_wys=0.0055),
    oczy_auto=dict(y=(1.62, 1.71), x0=0.05, prog=85, zapas_dl=0.005, zapas_wys=0.004,
                   inne=dict(odstep=0.0018, nad_k=1.3, rozciag=0.9)),
    srodek_twarzy=(0.12, 1.60, 0.0),
)


NYXA = dict(
    usta=dict(y_szwu=1.4665, os_x=0.232, zawias=(0.175, 1.492), kat=15.0, kacik_x=(0.236, 0.249), szer=0.031,
              pas=0.009, zuchwa_x=(0.168, 0.205), podbrodek_y=(1.40, 1.43),
              katy=list(range(-72, 73, 8)), gardlo=(0.222, 1.4725, 1.4605),
              kolor_jamy=(78, 22, 26), kolor_jezyka=(150, 62, 70), kolor_zebow=(206, 190, 160), zeby=(8, 8), zab_wys=0.0042),
    oczy_auto=dict(y=(1.54, 1.62), x0=0.17, prog=85, zapas_dl=0.004, zapas_wys=0.0035,
                   inne=dict(odstep=0.0016, nad_k=1.3, rozciag=0.9)),
    srodek_twarzy=(0.245, 1.525, 0.0),
)


def oczy_z_tekstury(P, N, UV, tex, y0, y1, x0, prog, zapas_dl, zapas_wys, inne):
    """Oko = obszar świecących (zielonych) tekseli na siatce: środek, normalna, oś długa, połowy wymiarów + zapas."""
    tex = tex.astype(int)
    Tt = P.reshape(-1, 3, 3); U = UV.reshape(-1, 3, 2); Nn = N.reshape(-1, 3, 3)
    cy = Tt[:, :, 1].mean(1)
    sel = (cy > y0) & (cy < y1) & (Tt[:, :, 0].mean(1) > x0)
    Tt, U, Nn = Tt[sel], U[sel], Nn[sel]
    pts, nor = [], []
    g = np.linspace(0, 1, 11)
    for a in g:
        for b in g:
            if a + b > 1: continue
            c = 1 - a - b
            X = Tt[:, 0] * c + Tt[:, 1] * a + Tt[:, 2] * b
            uv = U[:, 0] * c + U[:, 1] * a + U[:, 2] * b
            px = tex[((1 - uv[:, 1]) % 1 * tex.shape[0]).astype(int), (uv[:, 0] % 1 * tex.shape[1]).astype(int)]
            m = (px[:, 1] > prog) & (px[:, 1] > px[:, 0] + 30) & (px[:, 1] > px[:, 2] + 30)
            pts.append(X[m]); nor.append((Nn[:, 0] * c + Nn[:, 1] * a + Nn[:, 2] * b)[m])
    pts = np.concatenate(pts); nor = np.concatenate(nor)
    wyn = []
    for s in (-1, 1):
        m = np.sign(pts[:, 2]) == s
        Q = pts[m]; n = nor[m].mean(0); n /= np.linalg.norm(n)
        C = Q.mean(0); D = Q - C; D2 = D - np.outer(D @ n, n)
        w, v = np.linalg.eigh(D2.T @ D2)
        e1 = v[:, 2]; e1 = e1 if e1[2] * s > 0 else -e1
        e2 = np.cross(n, e1); e2 = e2 if e2[1] > 0 else -e2
        a = D2 @ e1; b = D2 @ e2
        C = C + e1 * (a.max() + a.min()) / 2 + e2 * (b.max() + b.min()) / 2
        o = dict(srodek=C.tolist(), normalna=n.tolist(), wzdluz=e1.tolist(),
                 pol_dl=(a.max() - a.min()) / 2 + zapas_dl, pol_wys=(b.max() - b.min()) / 2 + zapas_wys)
        o.update(inne)
        wyn.append(o)
    return wyn


def zbuduj(kto, par):
    p = T.postac(kto); tex = T.tekstura(kto)
    P, N, UV, sw = T.bind_pozycje(p)
    if 'oczy_auto' in par:
        a = par['oczy_auto']
        par['oczy'] = oczy_z_tekstury(P, N, UV, tex, a['y'][0], a['y'][1], a['x0'], a['prog'], a['zapas_dl'], a['zapas_wys'], a['inne'])
    q = par['usta']
    q['szew'] = szew_punkty(P, UV, tex, q['y_szwu'], q['os_x'], q['katy']).tolist()
    wg = waga_kosci(p, ['Head', 'HeadTop_End'])
    tw = R.Twarz(P, UV, wg, par)
    return p, tex, P, UV, sw, tw


def kolor_powiek(tw, tex):
    for pw in tw.powieki:
        uv = pw['uv_skory']
        px = tex[((1 - uv[:, 1]) % 1 * tex.shape[0]).astype(int), (uv[:, 0] % 1 * tex.shape[1]).astype(int)].astype(float)
        zielony = (px[:, 1] > px[:, 0] + 25) & (px[:, 1] > px[:, 2] + 25)
        px = px[~zielony]
        jas = px.mean(1)
        px = px[(jas > np.percentile(jas, 10)) & (jas < np.percentile(jas, 60))]
        pw['kolor'] = np.median(px, 0) * .95
    return tw
