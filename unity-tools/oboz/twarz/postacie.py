"""OBÓZ — mimika: parametry twarzy postaci Areny (świat, poza spoczynkowa eksportu v271; metry, przód +x, góra +y).
Pomiary 2.12.2026: linia warg z tekstury (najciemniejszy pas pod nozdrzami), oczy z tekseli świecącej źrenicy."""
import sys
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import numpy as np
import podglad as T
import twarz_rig as R


def szew_punkty(P, UV, tex, ys, os_x, katy, kr=0.0):
    Tt = P.reshape(-1, 3, 3); U = UV.reshape(-1, 3, 2)
    sel = (np.abs(Tt[:, :, 1].mean(1) - ys) < .03) & (Tt[:, :, 0].mean(1) > os_x - .1)
    Tt, U = Tt[sel], U[sel]
    pts = []
    for ang in katy:
        a = np.radians(ang); d = np.array([np.cos(a), 0, np.sin(a)])
        # najdalszy traf od osi = zewnętrzna powierzchnia
        o = np.array([os_x, ys + kr * (np.sin(a) * .045) ** 2, 0.])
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


# Brax w grze: mimika v2 (postacie2.BRAX, eksport2.py → twarz_BRAX.json schemat 2). Poniżej v1 — do porównań i dla
# narzędzi v1 (powieki Braxa w v2 liczone tym samym kodem z tymi samymi parametrami oczu).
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


# ---- pozostałe postacie Areny (2.12.2026, do wglądu właściciela; poza grą obozu) ----
VEXA = dict(
    usta=dict(y_szwu=1.538, krzywizna=3.5, os_x=0.27, zawias=(0.175, 1.566), kat=16.0, kacik_x=(0.279, 0.292), szer=0.049,
              pas=0.009, zuchwa_x=(0.168, 0.225), podbrodek_y=(1.45, 1.485),
              katy=list(range(-72, 73, 8)), gardlo=(0.245, 1.545, 1.528),
              kolor_jamy=(78, 22, 26), kolor_jezyka=(160, 70, 80), kolor_zebow=(222, 214, 196), zeby=(8, 8), zab_wys=0.0045),
    oczy_auto=dict(y=(1.57, 1.63), x0=0.2, prog=85, zapas_dl=0.004, zapas_wys=0.0035,
                   inne=dict(odstep=0.0016, nad_k=1.3, rozciag=0.9)),
    srodek_twarzy=(0.30, 1.565, 0.0),
)

KROV = dict(
    usta=dict(y_szwu=1.493, os_x=0.245, zawias=(0.15, 1.515), kat=15.0, kacik_x=(0.24, 0.253), szer=0.046,
              pas=0.008, zuchwa_x=(0.145, 0.2), podbrodek_y=(1.40, 1.44),
              katy=list(range(-72, 73, 8)), gardlo=(0.225, 1.499, 1.483),
              kolor_jamy=(78, 22, 26), kolor_jezyka=(160, 70, 80), kolor_zebow=(236, 230, 212), zeby=(8, 8), zab_wys=0.005),
    oczy_auto=dict(y=(1.55, 1.62), x0=0.22, prog=150, zapas_dl=0.004, zapas_wys=0.0035, kolor='zolte', z_min=0.015, z_max=0.07,
                   inne=dict(odstep=0.0016, nad_k=1.3, rozciag=0.9)),
    srodek_twarzy=(0.26, 1.53, 0.0),
)
NINA = dict(
    usta=dict(y_szwu=1.593, os_x=0.068, zawias=(-0.005, 1.628), kat=11.0, kacik_x=(0.083, 0.094), szer=0.021,
              pas=0.006, zuchwa_x=(-0.009, 0.040), podbrodek_y=(1.50, 1.535),
              katy=list(range(-64, 65, 8)), gardlo=(0.046, 1.5985, 1.5850),
              kolor_jamy=(70, 24, 28), kolor_jezyka=(165, 78, 84), kolor_zebow=(232, 226, 210), zeby=(8, 8), zab_wys=0.0055),
    oczy_reczne=dict(y=1.6657, z=0.034, pol_dl=0.0125, pol_wys=0.0055, nachylenie=0),
    srodek_twarzy=(0.086, 1.623, 0.0),
)
DANNY = dict(
    usta=dict(y_szwu=1.59, os_x=0.077, zawias=(0.0, 1.625), kat=11.0, kacik_x=(0.091, 0.102), szer=0.024,
              pas=0.006, zuchwa_x=(-0.004, 0.045), podbrodek_y=(1.50, 1.535),
              katy=list(range(-64, 65, 8)), gardlo=(0.055, 1.5955, 1.5820),
              kolor_jamy=(70, 24, 28), kolor_jezyka=(165, 78, 84), kolor_zebow=(232, 226, 210), zeby=(8, 8), zab_wys=0.0055),
    oczy_reczne=dict(y=1.6695, z=0.034, pol_dl=0.013, pol_wys=0.0055, nachylenie=0),
    srodek_twarzy=(0.095, 1.620, 0.0),
)
BOSS = dict(
    usta=dict(y_szwu=1.605, os_x=0.083, zawias=(0.01, 1.638), kat=11.0, kacik_x=(0.095, 0.106), szer=0.025,
              pas=0.006, zuchwa_x=(0.006, 0.055), podbrodek_y=(1.50, 1.535),
              katy=list(range(-64, 65, 8)), gardlo=(0.061, 1.6105, 1.5970),
              kolor_jamy=(70, 24, 28), kolor_jezyka=(165, 78, 84), kolor_zebow=(232, 226, 210), zeby=(8, 8), zab_wys=0.0055),
    oczy_reczne=dict(y=1.673, z=0.0315, pol_dl=0.0135, pol_wys=0.0048, nachylenie=0),
    srodek_twarzy=(0.101, 1.635, 0.0),
)
BEAR = dict(
    usta=dict(y_szwu=1.544, os_x=0.17, zawias=(0.09, 1.57), kat=15.0, kacik_x=(0.168, 0.181), szer=0.042,
              pas=0.008, zuchwa_x=(0.085, 0.13), podbrodek_y=(1.44, 1.48),
              katy=list(range(-72, 73, 8)), gardlo=(0.15, 1.5495, 1.535),
              kolor_jamy=(70, 20, 24), kolor_jezyka=(150, 62, 70), kolor_zebow=(226, 216, 190), zeby=(8, 8), zab_wys=0.005),
    oczy_reczne=dict(y=1.651, z=0.051, pol_dl=0.0115, pol_wys=0.0065, nachylenie=12),
    srodek_twarzy=(0.19, 1.575, 0.0),
)
ZOMBIE = dict(
    usta=dict(y_szwu=1.534, os_x=0.14, zawias=(0.06, 1.565), kat=13.0, kacik_x=(0.148, 0.16), szer=0.035,
              pas=0.007, zuchwa_x=(0.055, 0.1), podbrodek_y=(1.43, 1.47),
              katy=list(range(-64, 65, 8)), gardlo=(0.12, 1.54, 1.524),
              kolor_jamy=(60, 24, 20), kolor_jezyka=(120, 60, 50), kolor_zebow=(200, 186, 140), zeby=(0, 0), zab_wys=0.005),
    oczy_reczne=dict(y=1.6505, z=0.0495, pol_dl=0.0135, pol_wys=0.0095, nachylenie=0),
    srodek_twarzy=(0.16, 1.565, 0.0),
)
DEMON = dict(
    usta=dict(y_szwu=1.49, os_x=0.20, zawias=(0.12, 1.53), kat=13.0, kacik_x=(0.19, 0.205), szer=0.04,
              pas=0.008, zuchwa_x=(0.115, 0.16), podbrodek_y=(1.38, 1.42),
              katy=list(range(-64, 65, 8)), gardlo=(0.18, 1.50, 1.475),
              kolor_jamy=(50, 10, 10), kolor_jezyka=(120, 40, 40), kolor_zebow=(200, 186, 140), zeby=(0, 0), zab_wys=0.005),
    oczy_reczne=dict(y=1.563, z=0.0435, pol_dl=0.0115, pol_wys=0.0058, nachylenie=12),
    srodek_twarzy=(0.21, 1.54, 0.0),
)


def oczy_z_tekstury(P, N, UV, tex, y0, y1, x0, prog, zapas_dl, zapas_wys, inne, kolor='zielone', z_min=0.0, z_max=1.0):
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
            if kolor == 'zolte':      # bursztynowe / żółte tęczówki (lew)
                m = (px[:, 0] > prog) & (px[:, 1] > prog * .75) & (px[:, 2] < px[:, 1] - 45) & (px[:, 0] - px[:, 1] < 70)
            elif kolor == 'ciemne':   # ciemne oczy bez białek (niedźwiedź)
                m = (px.max(1) < prog)
            elif kolor == 'biale':    # białka oczu (ludzie, zombie): jasne i mało nasycone
                m = (px.min(1) > prog) & (px.max(1) - px.min(1) < 38)
            else:                     # świecące zielone
                m = (px[:, 1] > prog) & (px[:, 1] > px[:, 0] + 30) & (px[:, 1] > px[:, 2] + 30)
            m &= (np.abs(X[:, 2]) > z_min) & (np.abs(X[:, 2]) < z_max)
            pts.append(X[m]); nor.append((Nn[:, 0] * c + Nn[:, 1] * a + Nn[:, 2] * b)[m])
    pts = np.concatenate(pts); nor = np.concatenate(nor)
    wyn = []
    for s in (-1, 1):
        m = np.sign(pts[:, 2]) == s
        if m.sum() < 4:
            continue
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


def oczy_reczne(P, N, o):
    """Oko z pomiaru na siatce (widok z przodu): środek (y, |z|), połowy wymiarów, nachylenie (°, + = zewnętrzny kącik wyżej);
    x i normalna z powierzchni pod tym punktem, drugie oko lustrzane."""
    Tt = P.reshape(-1, 3, 3); Nn = N.reshape(-1, 3, 3)
    wyn = []
    for s in (-1, 1):
        y, z = o['y'], s * o['z']
        a, b, c = Tt[:, 0], Tt[:, 1], Tt[:, 2]
        d = (b[:, 1] - c[:, 1]) * (a[:, 2] - c[:, 2]) + (c[:, 2] - b[:, 2]) * (a[:, 1] - c[:, 1])
        ok = np.abs(d) > 1e-14; dd = np.where(ok, d, 1)
        w0 = ((b[:, 1] - c[:, 1]) * (z - c[:, 2]) + (c[:, 2] - b[:, 2]) * (y - c[:, 1])) / dd
        w1 = ((c[:, 1] - a[:, 1]) * (z - c[:, 2]) + (a[:, 2] - c[:, 2]) * (y - c[:, 1])) / dd
        w2 = 1 - w0 - w1
        ins = ok & (w0 >= 0) & (w1 >= 0) & (w2 >= 0)
        xs = np.where(ins, w0 * a[:, 0] + w1 * b[:, 0] + w2 * c[:, 0], -9)
        k = xs.argmax(); C = np.array([xs[k], y, z])
        blisko = np.linalg.norm(Tt.mean(1) - C, axis=1) < .012
        n = Nn[blisko].mean((0, 1)); n /= np.linalg.norm(n)
        e1 = np.cross(np.array([0., 1, 0]), n) * (-s); e1 /= np.linalg.norm(e1)      # poziomo, na zewnątrz
        if e1[2] * s < 0: e1 = -e1
        kat = np.radians(o.get('nachylenie', 0.0))
        e2 = np.cross(n, e1); e2 = e2 if e2[1] > 0 else -e2
        e1 = e1 * np.cos(kat) + e2 * np.sin(kat)
        q = dict(srodek=C.tolist(), normalna=n.tolist(), wzdluz=e1.tolist(), pol_dl=o['pol_dl'], pol_wys=o['pol_wys'])
        q.update(o.get('inne', dict(odstep=0.0014, nad_k=1.3, rozciag=0.9)))
        wyn.append(q)
    return wyn


def srodek_teczowki(P, UV, tex, o):
    """Środek źrenicy: środek ciężkości świecących zielonych tekseli w elipsie oka (waga = nadwyżka zieleni × jasność)."""
    Tt = P.reshape(-1, 3, 3); U = UV.reshape(-1, 3, 2)
    C = np.array(o['srodek']); n = np.array(o['normalna'], float); n /= np.linalg.norm(n)
    e1 = np.array(o['wzdluz'], float); e1 -= n * (e1 @ n); e1 /= np.linalg.norm(e1)
    e2 = np.cross(n, e1)
    blisko = np.linalg.norm(Tt.mean(1) - C, axis=1) < max(o['pol_dl'], o['pol_wys']) * 1.6
    Tt, U = Tt[blisko], U[blisko]
    g = np.linspace(0, 1, 15)
    X, W = [], []
    for a in g:
        for b in g:
            if a + b > 1:
                continue
            c = 1 - a - b
            x = Tt[:, 0] * c + Tt[:, 1] * a + Tt[:, 2] * b
            uv = U[:, 0] * c + U[:, 1] * a + U[:, 2] * b
            px = tex[((1 - uv[:, 1]) % 1 * tex.shape[0]).astype(int), (uv[:, 0] % 1 * tex.shape[1]).astype(int)].astype(float)
            d = x - C
            el = ((d @ e1) / o['pol_dl']) ** 2 + ((d @ e2) / o['pol_wys']) ** 2 < 1
            w = np.clip(px[:, 1] - np.maximum(px[:, 0], px[:, 2]) - 30, 0, None) * px[:, 1] * el
            X.append(x); W.append(w)
    X = np.concatenate(X); W = np.concatenate(W)
    if W.sum() <= 0:
        return C.tolist()
    return (X * W[:, None]).sum(0) / W.sum()


def zbuduj(kto, par):
    p = T.postac(kto); tex = T.tekstura(kto)
    P, N, UV, sw = T.bind_pozycje(p)
    if 'oczy_reczne' in par:
        par['oczy'] = oczy_reczne(P, N, par['oczy_reczne'])
    if 'oczy_auto' in par:
        a = par['oczy_auto']
        par['oczy'] = oczy_z_tekstury(P, N, UV, tex, a['y'][0], a['y'][1], a['x0'], a['prog'], a['zapas_dl'], a['zapas_wys'], a['inne'],
                                      a.get('kolor', 'zielone'), a.get('z_min', 0.0), a.get('z_max', 1.0))
    if par.get('zrenice'):
        for o in par['oczy']:
            o['srodek_zrenicy'] = srodek_teczowki(P, UV, tex, o)
    q = par['usta']
    q['szew'] = szew_punkty(P, UV, tex, q['y_szwu'], q['os_x'], q['katy'], q.get('krzywizna', 0.0)).tolist()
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
