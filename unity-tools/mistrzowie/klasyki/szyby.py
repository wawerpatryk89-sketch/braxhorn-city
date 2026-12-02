"""MIASTO MISTRZÓW - the classics' glass made clear (owner 02.12.2026 16:46 "Szyby mają być przezroczyste, wszystkie";
18:01 "Wszystkie policyjne samochody są szyby zjebane. A one muszą być").

Tripo painted most windows onto a closed shell: the pipeline cut those faces out as the glass part and drew it dark and
opaque (16 vehicles, all three militia cars among them). Made clear, the glass shows the shell's inside: its inner layer
in the body's paint (the far side's lettering backwards), Tripo's blotchy seats. So, per vehicle:
  - the inside: every body face not seen from outside (front-most within 6 mm on a 1 cm grid from none of the six
    sides, the glass and the new panes occluding) goes onto one dark block of the atlas - a dark cabin, never the paint;
  - an empty cabin (a closed shell: no seats behind the glass) gets plain seats and a dashboard, dark, low-poly;
  - (the painted windows themselves are cut out and new clear panes put in by okna.py).
Never starts Unity, a build or a workflow."""
import numpy as np
import cv2

WNETRZE = (34, 35, 38)            # the cabin's dark grey (sRGB): the shell's inside, the trim
FOTELE = (62, 52, 44)             # the seats: the period's brown vinyl
DESKA = (20, 20, 22)              # the dashboard, the steering wheel: black
CWIARTKI = {WNETRZE: (-1, -1), FOTELE: (1, -1), DESKA: (-1, 1)}      # the colours' quarters of the block


def probki(P, I, krok):
    """points over each triangle no further than krok apart: (points, their face)"""
    T = P[I]; e = np.max(np.linalg.norm(T[:, [1, 2, 0]] - T, axis=2), axis=1)
    n = np.clip(np.ceil(e / krok).astype(int), 1, 40)
    pts, fid = [], []
    for k in np.unique(n):
        f = np.where(n == k)[0]
        a, b = np.meshgrid(np.arange(k + 1), np.arange(k + 1)); m = (a + b) <= k
        a, b = a[m] / k, b[m] / k; c = 1 - a - b
        t = T[f]
        p = t[:, None, 0] * c[None, :, None] + t[:, None, 1] * a[None, :, None] + t[:, None, 2] * b[None, :, None]
        pts.append(p.reshape(-1, 3)); fid.append(np.repeat(f, len(a)))
    return np.concatenate(pts), np.concatenate(fid)


def zewnetrzne(P, I, ciało, zaslony=(), krok=.01, tol=.006):
    """the body faces seen from outside: some point of theirs front-most (within tol) on a krok grid from one of the
    six sides; zaslony: other (positions, triangles) that occlude (the glass, the panes)"""
    pts, fid = probki(P, I[ciało], krok); fid = np.where(ciało)[0][fid]
    occ = [pts] + [probki(p, t, krok)[0] for p, t in zaslony if len(t)]
    allp = np.concatenate(occ)
    fn = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]); fn /= np.linalg.norm(fn, axis=1, keepdims=True) + 1e-15
    zew = np.zeros(len(I), bool)
    for os_ in range(3):
        a_, b_ = [k for k in range(3) if k != os_]
        ka = np.floor(allp[:, a_] / krok).astype(np.int64) * 2000003 + np.floor(allp[:, b_] / krok).astype(np.int64)
        kp = np.floor(pts[:, a_] / krok).astype(np.int64) * 2000003 + np.floor(pts[:, b_] / krok).astype(np.int64)
        uk, inv = np.unique(ka, return_inverse=True); inv = inv.ravel()
        j = np.searchsorted(uk, kp)
        for sg in (1, -1):
            best = np.full(len(uk), -1e9); np.maximum.at(best, inv, allp[:, os_] * sg)
            ok = pts[:, os_] * sg >= best[j] - tol
            hit = np.zeros(len(I), bool); hit[fid[ok]] = True
            zew |= hit & (np.abs(fn[:, os_]) > .1)
    return zew & ciało


def wolny_blok(zajete, half=24):
    dist = cv2.distanceTransform((1 - zajete).astype(np.uint8), cv2.DIST_C, 3)
    y0, x0 = np.unravel_index(np.argmax(dist), dist.shape); h = int(min(dist[y0, x0] - 1, half))
    return (x0, y0, h) if h >= 4 else None


def zajetosc(U, I, faces, H, W):
    z = np.zeros((H, W), np.uint8)
    for t in U[I[faces]]:
        cv2.fillConvexPoly(z, np.stack([t[:, 0] * W, t[:, 1] * H], 1).round().astype(np.int32), 1)
    z = cv2.dilate(z, np.ones((7, 7), np.uint8)); z[:4] = z[-4:] = 1; z[:, :4] = z[:, -4:] = 1
    return z


def planarne_uv(P, I, faces, blok, W, H):
    """each face a small planar UV (its dominant axis) inside the block; new vertices: (old index, uv) list and the
    faces' new corners"""
    x0, y0, h = blok; ext = float(np.abs(P).max()) + 1e-6; sc = .8 * h / ext
    fn = np.cross(P[I[faces, 1]] - P[I[faces, 0]], P[I[faces, 2]] - P[I[faces, 0]]); osie = np.argmax(np.abs(fn), axis=1)
    rzut = {0: (2, 1), 1: (0, 2), 2: (0, 1)}; klucz = {}; nowe = []; rogi = np.zeros((len(faces), 3), int)
    for n, (f, ax) in enumerate(zip(faces, osie)):
        a_, b_ = rzut[int(ax)]
        for k in range(3):
            v = int(I[f, k]); key = (v, int(ax))
            if key not in klucz:
                klucz[key] = len(nowe); nowe.append((v, ((x0 + P[v, a_] * sc) / W, (y0 + P[v, b_] * sc) / H)))
            rogi[n, k] = klucz[key]
    return nowe, rogi


def skrzynka(c, s, kat=0.0):
    """a box (centre c, size s) bevelled a little, turned kat degrees about x (a seat's back leaning): positions and
    triangles (outward)"""
    from scipy.spatial import ConvexHull
    x, y, z = np.asarray(s, float) / 2; b = min(x, y, z) * .35
    V = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                V += [(sx * x, sy * (y - b), sz * (z - b)), (sx * (x - b), sy * y, sz * (z - b)), (sx * (x - b), sy * (y - b), sz * z)]
    V = np.array(V)
    F = ConvexHull(V).simplices.copy()
    for i, f in enumerate(F):
        if np.cross(V[f[1]] - V[f[0]], V[f[2]] - V[f[0]]) @ V[f].mean(0) < 0: F[i] = f[::-1]
    a = np.radians(kat); R = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])
    return V @ R.T + np.asarray(c, float), F


def torus(c, r, t, nachyl, n=20, m=6):
    """a steering wheel: a torus (radius r, tube t) at c, its plane tilted nachyl degrees back from upright"""
    u, v = np.meshgrid(np.linspace(0, 2 * np.pi, n, endpoint=False), np.linspace(0, 2 * np.pi, m, endpoint=False), indexing="ij")
    X = (r + t * np.cos(v)) * np.cos(u); Y = (r + t * np.cos(v)) * np.sin(u); Z = t * np.sin(v)
    V = np.stack([X.ravel(), Y.ravel(), Z.ravel()], 1)
    a = np.radians(nachyl); R = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])
    F = []
    for i in range(n):
        for j in range(m):
            p, q, r_, s_ = i * m + j, ((i + 1) % n) * m + j, ((i + 1) % n) * m + (j + 1) % m, i * m + (j + 1) % m
            F += [(p, q, r_), (p, r_, s_)]
    return V @ R.T + np.asarray(c, float), np.array(F)


def wnetrze_proste(P, I, ciało, szkla):
    """a plain cabin for a closed shell (Tripo left none behind its painted glass), as the cars of the time had it: two
    front seats with headrests in brown vinyl, a black dashboard with the instruments' hood and a steering wheel on the
    driver's side (the left: +x), a rear bench in a saloon, an estate or a van - placed from the glass: the dashboard at
    the windscreen's foot, the seats' cushions 40 cm under the side windows' sills"""
    lo, hi = P[I[ciało]].reshape(-1, 3).min(0), P[I[ciało]].reshape(-1, 3).max(0)
    W_, H_, L_ = hi - lo
    ok = [p for p in szkla if len(p[0])]
    g = np.concatenate([p[0] for p in ok])
    bok = [p[0] for p in ok if abs(p[1].mean(0)[0]) > .7]
    front = [p[0] for p in ok if p[1].mean(0)[2] > .5]
    fr = np.concatenate(front) if front else g[g[:, 2] > np.percentile(g[:, 2], 85)]
    yd = float(np.percentile(fr[:, 1], 3)); zd = float(fr[fr[:, 1] < yd + .05][:, 2].mean())
    sill = float(np.percentile(np.concatenate(bok)[:, 1], 3)) if bok else yd
    ys = sill - .40                                                        # the seats' cushions
    # the cabin's half width inside: the side glass' (the mirrors stand off the body)
    xs_w = (float(np.percentile(np.abs(np.concatenate(bok)[:, 0]), 50)) - .05) if bok else (hi[0] - lo[0]) / 2 * .85
    cz = []
    cz.append(((0, yd - .12, zd - .20), (2 * xs_w * .86, .22, .34), 0, DESKA, "box"))                    # the dashboard
    xd = xs_w * .39                                                        # the driver: the left (+x)
    cz.append(((xd, yd + .01, zd - .30), (.30, .10, .16), 0, DESKA, "box"))                               # the instruments' hood
    cz.append(((xd, yd - .02, zd - .46), (.19, .016, 70), 0, DESKA, "kolo"))                              # the steering wheel
    cz.append(((xd, yd - .10, zd - .36), (.04, .04, .22), -25, DESKA, "box"))                             # its column
    zs = zd - 1.00
    for sx in (-1, 1):
        x_ = sx * xd
        cz.append(((x_, ys, zs), (.48, .12, .50), 0, FOTELE, "box"))                                      # the cushion
        cz.append(((x_, ys + .33, zs - .27), (.46, .60, .10), -14, FOTELE, "box"))                        # the back
        cz.append(((x_, ys + .72, zs - .35), (.26, .18, .09), -14, FOTELE, "box"))                        # the headrest
    zb = zs - .85
    if L_ > 3.6 and zb - .30 > lo[2] + .35:
        cz.append(((0, ys, zb), (2 * xs_w * .74, .12, .48), 0, FOTELE, "box"))                            # the rear bench
        cz.append(((0, ys + .30, zb - .26), (2 * xs_w * .74, .54, .10), -12, FOTELE, "box"))
    return cz


def podszycie(P, I, faces, srodek, glebia=.02, cel=2500):
    """the cabin's lining: the body's skin round the cabin copied (its windows holes in it), simplified to ~2500
    triangles, moved 2 cm in - a single-layer Tripo shell's back (the far side's paint, its letters backwards) never seen
    through the glass"""
    import pymeshlab
    used = np.unique(I[faces]); remap = -np.ones(len(P), int); remap[used] = np.arange(len(used))
    q = np.round(P[used] / 1e-5).astype(np.int64); _, idx, inv = np.unique(q, axis=0, return_index=True, return_inverse=True)
    V = P[used][idx]; F = inv.ravel()[remap[I[faces]]]
    ms = pymeshlab.MeshSet(); ms.add_mesh(pymeshlab.Mesh(vertex_matrix=V, face_matrix=F.astype(np.int32)))
    if len(F) > cel:
        ms.meshing_decimation_quadric_edge_collapse(targetfacenum=int(cel), preserveboundary=True, preservenormal=False,
                                                    planarquadric=True, qualitythr=.3)
    m = ms.current_mesh(); V = m.vertex_matrix().copy(); F = m.face_matrix().copy()
    fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    vn = np.zeros_like(V)
    for k in range(3): np.add.at(vn, F[:, k], fn * np.sign(np.einsum("ij,ij->i", fn, V[F].mean(1) - srodek))[:, None])
    vn /= np.linalg.norm(vn, axis=1, keepdims=True) + 1e-12            # outward (away from the cabin's middle)
    return V - vn * glebia, F, -vn


def kabina_z(szkla):
    """the cabin's length: from the rear window's foot to the windscreen's foot (z), and the lower of the two feet (y)"""
    g = np.concatenate([p[0] for p in szkla if len(p[0])])
    fr = g[g[:, 2] > np.percentile(g[:, 2], 85)]; rr = g[g[:, 2] < np.percentile(g[:, 2], 15)]
    yd, yr = float(np.percentile(fr[:, 1], 3)), float(np.percentile(rr[:, 1], 3))
    return float(rr[rr[:, 1] < yr + .05][:, 2].mean()), float(fr[fr[:, 1] < yd + .05][:, 2].mean()), min(yd, yr)


def wnetrze(P, N, U, I, part, mod, log, szkla=(), dodaj=True, kabina=False):
    """the inside dark (on one block of the atlas) and plain seats where the shell is empty; kabina: only in the cabin
    (a scan's hidden faces outside it - its panel gaps' fins round the bonnet and the boot - keep their paint)"""
    H, W = mod.img.shape[:2]
    ciało = part == 0
    zew = zewnetrzne(P, I, ciało, [(p[0], p[2]) for p in szkla])
    wew = ciało & ~zew
    w_kab = np.ones(len(I), bool)
    if kabina and len(szkla):
        zr, zd, yk = kabina_z(szkla); c = P[I].mean(1)
        w_kab = (c[:, 2] > zr - .05) & (c[:, 2] < zd + .05) & (c[:, 1] > yk - .55)
        wew &= w_kab
    zaj = zajetosc(U, I, np.where(~wew & (part >= 0))[0], H, W)
    blok = wolny_blok(zaj)
    if blok is None:
        log.append("UWAGA wnętrze: brak miejsca w atlasie"); return P, N, U, I, part
    x0, y0, h = blok
    for kol, (qx, qy) in CWIARTKI.items():                                  # the block's quarters: walls, seats, dashboard
        ya, xa = (y0 - h, y0) if qy < 0 else (y0, y0 + h), (x0 - h, x0) if qx < 0 else (x0, x0 + h)
        mod.img[ya[0]:ya[1], xa[0]:xa[1]] = np.asarray(kol, np.float32) / 255
    srodek = {kol: (x0 + qx * h // 2, y0 + qy * h // 2) for kol, (qx, qy) in CWIARTKI.items()}
    for k, wart in (("mr", (255, 230, 0)), ("normal", (128, 128, 255))):
        m = mod.mapy.get(k)
        if m is None: continue
        sy, sx = m.shape[0] / H, m.shape[1] / W
        m[int((y0 - h) * sy):int((y0 + h) * sy), int((x0 - h) * sx):int((x0 + h) * sx)] = wart
    sw = getattr(mod, "swiatla_img", None)
    if sw is not None: sw[y0 - h:y0 + h, x0 - h:x0 + h] = 0
    f_w = np.where(wew)[0]
    nowe, rogi = planarne_uv(P, I, f_w, (srodek[WNETRZE][0], srodek[WNETRZE][1], h // 2), W, H)
    if nowe:
        n0 = len(P); ev = np.array([e[0] for e in nowe]); euv = np.array([e[1] for e in nowe])
        P = np.concatenate([P, P[ev]]); N = np.concatenate([N, N[ev]]); U = np.concatenate([U, euv])
        I = I.copy(); I[f_w] = rogi + n0
    # the cabin's lining (behind the windscreen's foot, above the floor, under the roof)
    dodane = 0; lin = 0
    if dodaj and len(szkla):
        ok = [p for p in szkla if len(p[0])]
        g = np.concatenate([p[0] for p in ok]); bok = [p[0] for p in ok if abs(p[1].mean(0)[0]) > .7]
        front = [p[0] for p in ok if p[1].mean(0)[2] > .5]
        fr = np.concatenate(front) if front else g[g[:, 2] > np.percentile(g[:, 2], 85)]
        yd = float(np.percentile(fr[:, 1], 3)); zd = float(fr[fr[:, 1] < yd + .05][:, 2].mean())
        sill = float(np.percentile(np.concatenate(bok)[:, 1], 3)) if bok else yd
        lo, hi = P[I[ciało]].reshape(-1, 3).min(0), P[I[ciało]].reshape(-1, 3).max(0)
        c = P[I].mean(1)
        kab = ciało & zew & (c[:, 2] < zd + .05) & (c[:, 1] > sill - .55) & (np.abs(c[:, 0]) > (hi[0] - lo[0]) * .2) | \
              (ciało & zew & (c[:, 2] < zd + .05) & (c[:, 1] > sill + .15))
        kab &= w_kab
        if kab.sum() > 50:
            cab_c = np.array([0.0, (sill + hi[1]) / 2, (lo[2] + zd) / 2])
            V, F, vn = podszycie(P, I, np.where(kab)[0], cab_c)
            sx_, sy_ = srodek[WNETRZE]
            uv = np.stack([(sx_ + (V[:, 0] + V[:, 2]) * .15 * h / 4) / W, (sy_ + V[:, 1] * .15 * h / 4) / H], 1)
            uv[:, 0] = np.clip(uv[:, 0], (sx_ - h / 2 + 2) / W, (sx_ + h / 2 - 2) / W)
            uv[:, 1] = np.clip(uv[:, 1], (sy_ - h / 2 + 2) / H, (sy_ + h / 2 - 2) / H)
            n = len(P)
            P = np.concatenate([P, V]); N = np.concatenate([N, vn]); U = np.concatenate([U, uv])
            I = np.concatenate([I, F[:, ::-1] + n]); part = np.concatenate([part, np.zeros(len(F), int)]); lin = len(F)
    # an empty cabin: few faces in the middle of the cabin (Tripo's own, before the lining)
    if dodaj and len(szkla):
        I0 = I[:len(ciało)]
        lo, hi = P[I0[ciało]].reshape(-1, 3).min(0), P[I0[ciało]].reshape(-1, 3).max(0)
        c = P[I0].mean(1)
        mid = (np.abs(c[:, 0]) < (hi[0] - lo[0]) * .3) & (c[:, 1] > lo[1] + (hi[1] - lo[1]) * .25) & \
              (c[:, 1] < lo[1] + (hi[1] - lo[1]) * .6) & (np.abs(c[:, 2] - (lo[2] + hi[2]) / 2) < (hi[2] - lo[2]) * .25)
        if (mid & wew).sum() < 150:
            P2, N2, U2, I2, pa = [P], [N], [U], [I], [part]; n = len(P)
            for cc, ss, kat, kol, rodzaj in wnetrze_proste(P, I0, ciało, szkla):
                if rodzaj == "kolo": V, F = torus(cc, ss[0], ss[1], ss[2])
                else: V, F = skrzynka(cc, ss, kat)
                nv = np.zeros_like(V)
                for k in range(3): np.add.at(nv, F[:, k], np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]))
                nv /= np.linalg.norm(nv, axis=1, keepdims=True) + 1e-12
                sx_, sy_ = srodek[kol]
                uv = np.stack([(sx_ + (V[:, 0] - V[:, 0].mean()) * .2 * h) / W, (sy_ + (V[:, 2] - V[:, 2].mean() + V[:, 1] - V[:, 1].mean()) * .2 * h) / H], 1)
                P2.append(V); N2.append(nv); U2.append(uv); I2.append(F + n); pa.append(np.zeros(len(F), int)); n += len(V); dodane += len(F)
            P, N, U, I, part = np.concatenate(P2), np.concatenate(N2), np.concatenate(U2), np.concatenate(I2), np.concatenate(pa)
    log.append("wnętrze: ciemne %d ścian, podszycie kabiny %d trójkątów%s" % (int(wew.sum()), lin, (", proste fotele i deska %d trójkątów" % dodane) if dodane else ""))
    return P, N, U, I, part
