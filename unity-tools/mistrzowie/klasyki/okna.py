"""MIASTO MISTRZÓW - the painted windows cut out and new glass put in (owner 02.12.2026 18:03: "wycinasz szyby,
całkowicie ... i wstawiasz przez to szybę z uszczelką").

szyby_malowane() measured each window Tripo painted on its closed shell: its outline in the view (the convex hull of
the painting, a van's rounded rectangle, or the recipe's own outline) and the window's surface (a quadric of the depth
in u, v), and painted 1.5 cm of black rubber round it. Here, per window:
  - the hole: every body face at the window's surface (both of Tripo's layers) clipped exactly to the outline 1.5 cm in
    (the rubber stays round it): a face wholly inside goes, a face across the edge keeps its part outside, cut along
    the outline (its corners, normals and texture coordinates interpolated - the paint and the rubber as they were);
  - the glass: a new pane over the hole, on the window's own surface 4 mm in from it, its edge the outline, 3 cm
    triangles (the curve of a windscreen kept) - drawn with the game's clear glass like the panes in the open windows.
Never starts Unity, a build or a workflow."""
import numpy as np
import shapely

RAMA = .015          # the rubber round the glass (m): the hole's edge this far in from the window's outline
WGLAB = .004         # the glass this far in from the window's surface


def _rz(pu, pv):
    return np.stack([np.ones(len(pu)), pu, pv, pu * pu, pu * pv, pv * pv], 1)


def _bary(A, B, C, p):
    """barycentric weights of 2D points p (k, 2) in the triangle A, B, C"""
    v0, v1, v2 = B - A, C - A, p - A
    d00, d01, d11 = v0 @ v0, v0 @ v1, v1 @ v1
    d20, d21 = v2 @ v0, v2 @ v1
    den = d00 * d11 - d01 * d01
    b = (d11 * d20 - d01 * d21) / den; c = (d00 * d21 - d01 * d20) / den
    return np.stack([1 - b - c, b, c], 1)


def szyba_mesh(poly, krok=.03):
    """a convex outline triangulated: its edge every 3 cm, inside points every 3 cm (the triangles inside it)"""
    p = shapely.segmentize(poly, krok)
    b = np.asarray(p.exterior.coords)[:-1]
    x0, y0, x1, y1 = poly.bounds
    gx, gy = np.meshgrid(np.arange(x0 + krok / 2, x1, krok), np.arange(y0 + krok / 2, y1, krok))
    g = np.stack([gx.ravel(), gy.ravel()], 1)
    if len(g):
        inner = shapely.contains_xy(poly.buffer(-krok * .5), g[:, 0], g[:, 1]); g = g[inner]
    pts = np.concatenate([b, g]) if len(g) else b
    tri = shapely.get_parts(shapely.delaunay_triangles(shapely.MultiPoint(pts)))
    keep = [t for t in tri if poly.buffer(1e-6).contains(t.centroid)]
    idx = {tuple(np.round(q, 9)): i for i, q in enumerate(pts)}
    F = []
    for t in keep:
        c = np.asarray(t.exterior.coords)[:3]
        F.append([idx[tuple(np.round(q, 9))] for q in c])
    return pts, np.array(F, int)


def okno_z_bryly(Po, I, part, g, dv, uvf):
    """the window from the body's shape, when Tripo's painting of it is poor: in its box the outer skin (front-most in the
    view on a 2 cm grid), the dominant smooth sheet in it fitted robustly (a plane, then a gentle quadric through what
    lies on it) - the glass Tripo modelled - and the faces on that sheet (within 1.5 cm, turned with it within 25
    degrees): their largest piece's convex hull. Returns (outline, the sheet's coefficients) or None"""
    u0, u1, v0, v1 = g["box"]
    T = Po[I]; c = T.mean(1); cu, cv = uvf(c); d = c @ dv
    fn = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); fn /= np.linalg.norm(fn, axis=1, keepdims=True) + 1e-15
    inb = (part == 0) & (cu > u0) & (cu < u1) & (cv > v0) & (cv < v1)
    if inb.sum() < 30: return None
    key = np.floor(cu / .02).astype(np.int64) * 100003 + np.floor(cv / .02).astype(np.int64)
    uk, inv = np.unique(key[inb], return_inverse=True); best = np.full(len(uk), -1e9); np.maximum.at(best, inv.ravel(), d[inb])
    zew = np.zeros(len(I), bool); zew[np.where(inb)[0]] = d[inb] >= best[inv.ravel()] - .02
    A = np.stack([np.ones(int(zew.sum())), cu[zew], cv[zew]], 1); y = d[zew]; ok = np.ones(len(y), bool)
    for _ in range(8):
        k = np.linalg.lstsq(A[ok], y[ok], rcond=None)[0]; r = np.abs(y - A @ k)
        ok = r < max(.012, 1.5 * np.median(r[ok]))
    kp = np.array([k[0], k[1], k[2], 0, 0, 0])
    for _ in range(3):
        on = zew & (np.abs(d - _rz(cu, cv) @ kp) < .02)
        if on.sum() < 12: break
        A2 = _rz(cu[on], cv[on]); kq = np.linalg.lstsq(A2, d[on], rcond=None)[0]
        if np.abs(kq[3:]).max() < 1.0: kp = kq
    eu, ev = (np.array(x, float) for x in uvf(np.eye(3)))
    um, vm = (u0 + u1) / 2, (v0 + v1) / 2
    N0 = dv - (kp[1] + 2 * kp[3] * um + kp[4] * vm) * eu - (kp[2] + kp[4] * um + 2 * kp[5] * vm) * ev; N0 /= np.linalg.norm(N0)
    sel = zew & (np.abs(d - _rz(cu, cv) @ kp) < .015) & (np.abs(fn @ N0) > .9)
    if sel.sum() < 10: return None
    tu, tv = uvf(T[sel].reshape(-1, 3)); tri = np.stack([tu, tv], 1).reshape(-1, 3, 2)
    polys = [q for q in (shapely.Polygon(t) for t in tri) if q.is_valid and q.area > 1e-9]
    if not polys: return None
    un = shapely.union_all([q.buffer(.006) for q in polys]).buffer(-.006)
    czesci = [q for q in shapely.get_parts(un) if q.area > 0]
    if not czesci: return None
    duzy = max(czesci, key=lambda q: q.area)
    return duzy.convex_hull.intersection(shapely.box(u0, v0, u1, v1)), kp


def wymien(P, N, U, I, part, okna_geom, cx, widoki, z_widoku, log):
    """returns P, N, U, I, part (the windows' faces gone or clipped, new corners appended) and the new panes
    [(positions, normals, triangles, area)]"""
    Po = P.copy(); Po[:, 0] += cx                                    # the views' frame (before the body was centred)
    P2, N2, U2, I2, pa = [P], [N], [U], [], []
    usun = np.zeros(len(I), bool); n = len(P); panes = []; wyc = cie = 0
    for g in okna_geom:
        widok = g["widok"]; dv, uvf = widoki[widok]; kp = g["kp"]
        kadluby = [shapely.Polygon(np.asarray(h, float)) for h in g["kadluby"]]
        geo = okno_z_bryly(Po, I, part, g, dv, uvf)
        # Tripo painted a windscreen half in the body's colour (the sky in it): what the painting gave is too small -
        # the window and its surface as the body's own shape gives them (the smooth sheet in its box)
        if geo is not None and sum(k.area for k in kadluby) < .6 * geo[0].area:
            log.append("okno %s: obrys z bryły %.2f m2 (z malunku %.2f m2)" % (widok, geo[0].area, sum(k.area for k in kadluby)))
            kadluby = [geo[0]]; kp = geo[1]
        for okno in kadluby:
            if not okno.is_valid: okno = okno.buffer(0)
            szyba = okno.buffer(-RAMA, join_style="mitre") if okno.area > 0 else None
            if szyba is None or szyba.is_empty or szyba.area < .01: continue
            if szyba.geom_type != "Polygon": szyba = max(shapely.get_parts(szyba), key=lambda q: q.area)
            T = Po[I]; tu, tv = uvf(T.reshape(-1, 3)); tu, tv = tu.reshape(-1, 3), tv.reshape(-1, 3)
            dep = (T.reshape(-1, 3) @ dv).reshape(-1, 3)
            wyst = dep - (_rz(tu.ravel(), tv.ravel()) @ kp).reshape(-1, 3)
            bx0, by0, bx1, by1 = szyba.bounds
            kand = (part == 0) & ~usun & ((wyst > -.08) & (wyst < .04)).all(1) & (tu.max(1) > bx0) & (tu.min(1) < bx1) & \
                   (tv.max(1) > by0) & (tv.min(1) < by1)
            w0, c0 = wyc, cie
            for f in np.where(kand)[0]:
                A = np.stack([tu[f], tv[f]], 1)
                pol = shapely.Polygon(A)
                a2 = abs(pol.area)
                if a2 < 1e-9:
                    if szyba.contains(shapely.Point(A.mean(0))): usun[f] = True; wyc += 1
                    continue
                if not pol.is_valid: continue
                inter = pol.intersection(szyba).area
                if inter < 1e-10: continue
                usun[f] = True
                if inter > a2 * .999: wyc += 1; continue
                reszta = pol.difference(szyba)
                znak = np.sign((A[1, 0] - A[0, 0]) * (A[2, 1] - A[0, 1]) - (A[2, 0] - A[0, 0]) * (A[1, 1] - A[0, 1]))
                for t in shapely.get_parts(shapely.constrained_delaunay_triangles(reszta)):
                    for tt in shapely.get_parts(t):
                        q = np.asarray(tt.exterior.coords)[:3]
                        s = np.sign((q[1, 0] - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (q[1, 1] - q[0, 1]))
                        if s == 0: continue
                        if s != znak: q = q[::-1]
                        w = _bary(A[0], A[1], A[2], q)
                        vi = I[f]
                        P2.append(w @ P[vi]); nn = w @ N[vi]; N2.append(nn / (np.linalg.norm(nn, axis=1, keepdims=True) + 1e-12))
                        U2.append(w @ U[vi]); I2.append([n, n + 1, n + 2]); pa.append(0); n += 3
                cie += 1
            log.append("okno %s %.2f m2: %d kandydatów, %d wyciętych, %d przyciętych" % (widok, szyba.area, int(kand.sum()), wyc - w0, cie - c0))
            # the new glass on the window's surface, 4 mm in
            pts, F = szyba_mesh(szyba)
            if not len(F): continue
            d = _rz(pts[:, 0], pts[:, 1]) @ kp - WGLAB
            pos = z_widoku(widok, pts[:, 0], pts[:, 1], d) - np.array([cx, 0, 0])
            t = pos[F]; fn = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
            if np.mean(fn @ dv) < 0: F = F[:, ::-1]; fn = -fn
            nrm = np.zeros_like(pos)
            for k in range(3): np.add.at(nrm, F[:, k], fn)
            nrm /= np.linalg.norm(nrm, axis=1, keepdims=True) + 1e-12
            panes.append((pos, nrm, F, float(szyba.area)))
    if I2:
        P = np.concatenate(P2); N = np.concatenate(N2); U = np.concatenate(U2)
        I = np.concatenate([I, np.array(I2, int)]); part = np.concatenate([part, np.array(pa, int)])
        usun = np.concatenate([usun, np.zeros(len(I2), bool)])
    part = part.copy(); part[usun] = -9
    log.append("okna wymienione: %d szyb nowych, %d ścian wyciętych, %d przyciętych po obrysie (uszczelka %.1f cm)" % (
        len(panes), wyc, cie, RAMA * 100))
    return P, N, U, I, part, panes
