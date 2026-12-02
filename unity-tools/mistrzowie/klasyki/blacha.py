"""MIASTO MISTRZÓW - the classics' sheet metal straightened and their paint polished (owner 02.12.2026 16:46: "fałdy na
karoserii, widzisz, lakier musi być odnowiony, wypolerowane musi być wszystko, kurwa, idealnie").

Tripo's bodies are wavy: dents and star-shaped creases across flat panels (in the owner's originals already - not made by
our slimming), shaded through normals that change from face to face, the paint on hundreds of tiny atlas charts (their
edges and mip levels bleed the gutters' colours into it). Per vehicle, on the body only:
  - the paint faces: the faces whose texels are one of the recipe's paints (by hue for a coloured paint, by lightness for
    a white or grey one), never metal; a thin strip or speck of a face between faces of one paint takes it;
  - the panels straightened: MeshLab's two-step smoothing (the normals averaged within 60 degrees, the vertices fitted to
    them) on the vertices whose every face is paint - the trim, the lamps, the glass' edges, the open edges of the shell
    stay where they are; no vertex moves more than 3.5 cm;
  - smooth shading: each vertex's normal from the faces round it within 38 degrees of its own (the creases stay sharp),
    the paint's normals averaged further with their neighbours (a polished panel shows no facet in its reflection);
  - the paint one clean coat: each paint gets a block of the atlas filled with its colour (flat in the normal map,
    glossy and not metal); the paint faces are moved into it with a small planar UV each (never degenerate: the tangents
    stay sound), so no chart edge, gutter or mip level can show in the paint.
Never starts Unity, a build or a workflow."""
import numpy as np
import cv2
from scipy import ndimage

try:
    import pymeshlab
except Exception:                                                     # (the tests run without MeshLab)
    pymeshlab = None


def _lab(rgb):
    lab = cv2.cvtColor(np.asarray(rgb, np.uint8).reshape(-1, 1, 3), cv2.COLOR_RGB2LAB).reshape(-1, 3).astype(float)
    L = lab[:, 0] * 100 / 255; A = lab[:, 1] - 128; B = lab[:, 2] - 128
    return L, np.hypot(A, B), np.degrees(np.arctan2(B, A))


def farby_w_atlasie(kol, metal, farby, prog=.005):
    """the recipe's paints that the atlas really holds (a sampled old colour the new coat replaced is gone), merged when
    two are within 8 RGB of each other; without a recipe: the most common non-metal, non-black colours"""
    n = kol.shape[0] * kol.shape[1]; flat = kol.reshape(-1, 3).astype(np.int32); ok = metal.reshape(-1) < 80
    out = []
    for f in farby or []:
        f = np.array(f[:3], np.int32)
        if any(np.abs(f - g).max() <= 8 for g in out): continue
        if (ok & (np.abs(flat - f).max(1) <= 10)).sum() > prog * n: out.append(f)
    if out: return out
    q = flat[ok] // 8; key = q[:, 0] * 4096 + q[:, 1] * 64 + q[:, 2]
    v, c = np.unique(key, return_counts=True)
    for i in np.argsort(-c)[:12]:
        if c[i] < .03 * n: break
        f = np.array([v[i] // 4096, (v[i] // 64) % 64, v[i] % 64]) * 8 + 4
        if f.max() >= 48 and not any(np.abs(f - g).max() <= 8 for g in out): out.append(f)
    return out


def maska_lakieru(kol, metal, farby):
    """each texel's paint (-1: none): within 20 degrees of a coloured paint's hue, saturated enough and within 22 of its
    lightness; for a white or grey paint, unsaturated and within 14 of its lightness; never metal"""
    H, W = kol.shape[:2]
    L, C, h = (x.reshape(H, W) for x in _lab(kol.reshape(-1, 3)))
    nie_metal = metal < 80
    przypis = np.full((H, W), -1); best = np.full((H, W), 1e9)
    for i, f in enumerate(farby):
        pL, pC, ph = (x[0] for x in _lab([f]))
        if pC > 12:
            dh = np.abs((h - ph + 180) % 360 - 180)
            fam = nie_metal & (dh < 20) & (C > .35 * pC) & (np.abs(L - pL) < 32); score = dh + np.abs(L - pL)
        else:
            fam = nie_metal & (C < 10) & (np.abs(L - pL) < 14); score = np.abs(L - pL) + C
        b = fam & (score < best); best[b] = score[b]; przypis[b] = i
    m = ndimage.binary_opening(przypis >= 0, iterations=1)
    przypis[~m] = -1
    return przypis


def panele(Pn, Fw, ruch, lak, kat_reg=28.0, kat_sas=15.0, min_pole=.12, maks_res=.03, farba=None, przod=False):
    """each near-flat paint panel (grown over the mesh with Tripo's winding made consistent on the way: the shell's two
    layers meet at folds of 180 deg and are never one panel) fitted with a smooth quadratic surface; its inner vertices put
    on it (where they lie within 3 cm of it): Tripo's raised patches, dents and steps out of the panel"""
    nF = len(Fw)
    fn = np.cross(Pn[Fw[:, 1]] - Pn[Fw[:, 0]], Pn[Fw[:, 2]] - Pn[Fw[:, 0]]); ar = np.linalg.norm(fn, axis=1) / 2
    fnu = fn / (2 * ar[:, None] + 1e-15)
    de = np.concatenate([Fw[:, [0, 1]], Fw[:, [1, 2]], Fw[:, [2, 0]]]); fid = np.tile(np.arange(nF), 3)
    key = np.sort(de, 1); o = np.lexsort((key[:, 1], key[:, 0])); key, de, fid = key[o], de[o], fid[o]
    same = (key[1:] == key[:-1]).all(1)
    A, B = fid[:-1][same], fid[1:][same]
    rel = np.where(de[:-1][same, 0] == de[1:][same, 0], -1, 1)        # same direction: the windings disagree
    nb = [[] for _ in range(nF)]
    for a_, b_, r_ in zip(A, B, rel):
        nb[a_].append((b_, r_)); nb[b_].append((a_, r_))
    reg = np.full(nF, -1); ori = np.zeros(nF, int); cr = np.cos(np.radians(kat_reg)); cs = np.cos(np.radians(kat_sas))
    order = np.argsort(-ar)
    regiony = []
    for seed in order:
        if not lak[seed] or reg[seed] >= 0: continue
        rid = len(regiony); reg[seed] = rid; ori[seed] = 1; nr = fnu[seed] * ar[seed]; st = [seed]; fs = [seed]
        while st:
            f = st.pop(); nf = ori[f] * fnu[f]; nrn = nr / (np.linalg.norm(nr) + 1e-15)
            for g, r_ in nb[f]:
                if reg[g] >= 0 or not lak[g]: continue
                og = ori[f] * r_; ng = og * fnu[g]
                if ng @ nf > cs and ng @ nrn > cr:
                    reg[g] = rid; ori[g] = og; nr = nr + ng * ar[g]; st.append(g); fs.append(g)
        regiony.append(fs)
    Pout = Pn.copy(); przes = 0; uzyte = 0
    srodek = (Pn.min(0) + Pn.max(0)) / 2
    fc = Pn[Fw].mean(1)
    zrobione = np.zeros(nF, bool)
    cnt_all = np.zeros(len(Pn), int); np.add.at(cnt_all, Fw.ravel(), 1)
    def quad(a, b):
        return np.stack([np.ones_like(a), a, b, a * a, a * b, b * b], -1)
    def fit(a, b, h):
        ok = np.ones(len(a), bool)
        for _ in range(3):
            coef, *_ = np.linalg.lstsq(quad(a[ok], b[ok]), h[ok], rcond=None)
            res = h - quad(a, b) @ coef; ok = np.abs(res) < max(.006, 2.5 * np.std(res[ok]))
        return coef
    for rid in np.argsort([-ar[np.array(fs)].sum() for fs in regiony]):
        fs = np.array(regiony[rid])
        if ar[fs].sum() < min_pole or zrobione[fs].mean() > .5: continue
        n = (ori[fs, None] * fnu[fs] * ar[fs, None]).sum(0); n /= np.linalg.norm(n)
        c = Pn[np.unique(Fw[fs])].mean(0)
        if n @ (c - srodek) < 0: n = -n                                  # outward
        if abs(n[2]) > .7 and not przod: zrobione[fs] = True; continue    # the front and the back: grilles, lamps, plates - kept
        jej = np.bincount(farba[fs][farba[fs] >= 0]).argmax() if farba is not None and (farba[fs] >= 0).any() else None
        e1 = np.cross(n, [0, 1, 0] if abs(n[1]) < .9 else [1, 0, 0]); e1 /= np.linalg.norm(e1); e2 = np.cross(n, e1)
        def ab(X): return (X - c) @ e1, (X - c) @ e2, (X - c) @ n
        vs = np.unique(Fw[fs]); a, b, h = ab(Pn[vs]); coef = fit(a, b, h)
        lo_a, hi_a, lo_b, hi_b = a.min() - .05, a.max() + .05, b.min() - .05, b.max() + .05
        # candidates: body faces in the panel's box, all three corners within 3 cm of its surface
        A3, B3, H3 = ab(Pn[Fw].reshape(-1, 3)); A3, B3, H3 = A3.reshape(-1, 3), B3.reshape(-1, 3), H3.reshape(-1, 3)
        R3 = H3 - quad(A3, B3) @ coef
        kand = (np.abs(R3) < maks_res).all(1) & (A3.mean(1) > lo_a) & (A3.mean(1) < hi_a) & (B3.mean(1) > lo_b) & (B3.mean(1) < hi_b) & ~zrobione & lak & ((farba == jej) if jej is not None else True)
        if kand.sum() < 20: continue
        # the outer layer: the front-most along the outward normal on a 2 cm grid; the rest is the inner layer
        ca, cb, ch = A3[kand].mean(1), B3[kand].mean(1), R3[kand].mean(1)
        key = np.floor(ca / .02).astype(np.int64) * 100000 + np.floor(cb / .02).astype(np.int64)
        uk, inv_k = np.unique(key, return_inverse=True); best = np.full(len(uk), -1e9); np.maximum.at(best, inv_k, ch)
        zewn = ch >= best[inv_k] - .006
        kf = np.where(kand)[0]; out_f, in_f = kf[zewn], kf[~zewn]
        vo = np.unique(Fw[out_f]); a, b, h = ab(Pn[vo]); coef = fit(a, b, h)
        d_in = float(np.clip(np.median(ch[~zewn]) if (~zewn).any() else -.01, -.02, -.004))
        for faces, off in ((out_f, 0.0), (in_f, d_in)):
            vv = np.unique(Fw[faces])
            cin = np.zeros(len(Pn), int); np.add.at(cin, Fw[kf].ravel(), 1)
            mv = vv[(cin[vv] == cnt_all[vv]) & ruch[vv]]
            if off != 0.0: mv = np.setdiff1d(mv, vo)
            a, b, _ = ab(Pn[mv]); hf = quad(a, b) @ coef + off
            Pout[mv] = c + np.outer(a, e1) + np.outer(b, e2) + np.outer(hf, n)
            przes += len(mv)
        zrobione[kf] = True; uzyte += 1
    return Pout, uzyte, przes


def za_szyba(P, F, szyby, krok=.02, glebia=.03):
    """the faces seen through a new pane (the dashboard and the seats behind a windscreen: Tripo paints them the body's
    colour; they are no paint): behind the pane by over 3 cm, in a 2 cm cell the pane covers"""
    c = P[F].mean(1); out = np.zeros(len(F), bool)
    for pos, nrm, tri, *_ in szyby:
        if not len(tri): continue
        n = nrm.mean(0); os_ = int(np.argmax(np.abs(n))); sg = 1.0 if n[os_] > 0 else -1.0
        a_, b_ = [k for k in range(3) if k != os_]
        pts = np.concatenate([pos, pos[tri].mean(1)])
        def klucz(X): return np.floor(X[:, a_] / krok).astype(np.int64) * 1000003 + np.floor(X[:, b_] / krok).astype(np.int64)
        kp = klucz(pts); uk, inv = np.unique(kp, return_inverse=True); dmin = np.full(len(uk), 1e9)
        np.minimum.at(dmin, inv.ravel(), pts[:, os_] * sg)
        kc = klucz(c); j = np.clip(np.searchsorted(uk, kc), 0, len(uk) - 1)
        out |= (uk[j] == kc) & (c[:, os_] * sg < dmin[j] - glebia)
    return out


def przod_skrzynia(Pn, Fw, ruch, farba, przod, log):
    """a boxy front (a van's: owner 02.12.2026 "Przebuduj przód") rebuilt from clean sheets: the bonnet's top
    y(x, z), the front face z(x, y) and the wings' sides |x|(y, z) fitted (left-right symmetric, low order, robustly)
    to the paint there, joined by rounded edges (radius r); the paint's vertices of the front within 6 cm of that
    shape put on it, eased in over 15 cm behind z0 - the lamps, the grille, the bumper and the glass' frame stay"""
    z0, ymax, r = przod["z0"], przod["ymax"], przod.get("r", .06)
    fc = Pn[Fw].mean(1); fn = np.cross(Pn[Fw[:, 1]] - Pn[Fw[:, 0]], Pn[Fw[:, 2]] - Pn[Fw[:, 0]])
    fn /= np.linalg.norm(fn, axis=1, keepdims=True) + 1e-15
    gl = np.bincount(farba[farba >= 0]).argmax(); jej = farba == gl
    def fit(M, h):
        ok = np.ones(len(h), bool)
        for _ in range(4):
            coef, *_ = np.linalg.lstsq(M[ok], h[ok], rcond=None); res = h - M @ coef
            ok = np.abs(res) < max(.005, 2.0 * np.std(res[ok]))
        return coef
    x, y, z = fc[:, 0], fc[:, 1], fc[:, 2]
    s = jej & (np.abs(fn[:, 1]) > .8) & (z > z0 + .1) & (y > ymax - .35) & (y < ymax + .05) & (np.abs(x) < .8)
    Mt = lambda x, z: np.stack([np.ones_like(x), z, z * z, x * x, x * x * z], -1); ct = fit(Mt(x[s], z[s]), y[s])
    zf = np.percentile(z[jej], 99)
    s = jej & (np.abs(fn[:, 2]) > .8) & (z > zf - .25) & (y < ymax - .1)
    Mf = lambda x, y: np.stack([np.ones_like(x), y, y * y, x * x, x * x * y], -1); cf = fit(Mf(x[s], y[s]), z[s])
    s = jej & (np.abs(fn[:, 0]) > .8) & (z > z0 - .2) & (z < zf - .15) & (y < ymax - .05)
    Ms = lambda y, z: np.stack([np.ones_like(y), y, y * y, z, z * z, y * z], -1); cs = fit(Ms(y[s], z[s]), np.abs(x[s]))
    def sdf(p):
        d = np.stack([p[:, 1] - Mt(p[:, 0], p[:, 2]) @ ct, p[:, 2] - Mf(p[:, 0], p[:, 1]) @ cf,
                      np.abs(p[:, 0]) - Ms(p[:, 1], p[:, 2]) @ cs], 1)
        return np.linalg.norm(np.maximum(d + r, 0), axis=1) + np.minimum((d + r).max(1), 0) - r
    # the faces that move: the paint, and what lies within 2.5 cm of the new shape between it (the seams' dark lines,
    # Tripo's specks) - a lamp, the grille or the bumper stands further off and keeps its vertices
    dv = np.abs(sdf(Pn)); blisko = (dv[Fw] < .025).all(1)
    ruszaj = (jej | blisko) & (fc[:, 2] > z0 - .15) & (fc[:, 1] < ymax)
    vj = np.zeros(len(Pn), bool); vj[np.unique(Fw[ruszaj])] = True
    inne = np.zeros(len(Pn), bool); inne[np.unique(Fw[~ruszaj])] = True
    v = np.where(vj & ~inne & (Pn[:, 2] > z0 - .15) & (Pn[:, 1] < ymax) & (Pn[:, 1] > .3))[0]
    p = Pn[v].copy(); d0 = sdf(p); v, p = v[np.abs(d0) < .06], p[np.abs(d0) < .06]
    for _ in range(4):
        d = sdf(p); e = 1e-4; g = np.stack([(sdf(p + np.array(k) * e) - d) / e for k in np.eye(3)], 1)
        g /= np.linalg.norm(g, axis=1, keepdims=True) + 1e-12; p = p - d[:, None] * g
    w = np.clip((Pn[v, 2] - (z0 - .15)) / .15, 0, 1)[:, None]
    out = Pn.copy(); out[v] = Pn[v] * (1 - w) + p * w
    # the scuttle (the strip from the bonnet's back up to the windscreen's frame): a membrane - its paint's vertices
    # each the mean of their neighbours (60 rounds), its edges (the bonnet, the frame, the trim) held
    pas = jej & (fc[:, 1] > ymax - .04) & (fc[:, 1] < ymax + .14) & (fc[:, 2] > z0 - .05) & (fc[:, 2] < zf - .3)
    if pas.any():
        vp = np.zeros(len(Pn), bool); vp[np.unique(Fw[pas])] = True
        st = np.zeros(len(Pn), bool); st[np.unique(Fw[~pas])] = True
        mv = vp & ~st
        e = np.concatenate([Fw[:, [0, 1]], Fw[:, [1, 2]], Fw[:, [2, 0]]]); e = np.concatenate([e, e[:, ::-1]])
        deg = np.bincount(e[:, 0], minlength=len(Pn)).astype(float)
        for _ in range(60):
            acc = np.zeros_like(out)
            for k in range(3): acc[:, k] = np.bincount(e[:, 0], weights=out[e[:, 1], k], minlength=len(Pn))
            nowe = acc / np.maximum(deg, 1)[:, None]
            out[mv] = nowe[mv]
        log.append("blacha przód: podszybie %d wierzchołków" % int(mv.sum()))
    log.append("blacha przód: maska y(x,z) %s, czoło z(x,y) %s, boki |x|(y,z) %s, r %.2f m: %d wierzchołków" % (
        np.round(ct, 3).tolist(), np.round(cf, 3).tolist(), np.round(cs, 3).tolist(), r, len(v)))
    return out


def _px(uv, W, H):
    """glTF UVs (origin top left) -> texel"""
    return (np.clip((uv[..., 0] * W).astype(int), 0, W - 1), np.clip((uv[..., 1] * H).astype(int), 0, H - 1))


def odnow(P, N, U, I, part, mod, farby, log, iteracje=24, prog=60.0, maks=.035, kat=38.0, wygladz_normalne=16, polysk=.16, panele_kat=0.0,
          panele_sas=30.0, panele_przod=False, podzial=None, szyby=(), wnetrze=False, przod=None):
    """the body (part == 0) straightened and its paint polished; returns P, N, U, I (new vertices appended for the
    paint's faces; the other parts untouched) and writes the paint blocks into mod's maps"""
    if pymeshlab is None:
        log.append("blacha: brak MeshLab - pominięte"); return P, N, U, I
    kol = (np.clip(mod.img, 0, 1) * 255 + .5).astype(np.uint8); H, W = kol.shape[:2]
    mr = mod.mapy.get("mr"); nm = mod.mapy.get("normal")
    metal = cv2.resize(mr[..., 2], (W, H), interpolation=cv2.INTER_NEAREST) if mr is not None else np.zeros((H, W), np.uint8)
    farby = farby_w_atlasie(kol, metal, farby)
    if not farby:
        log.append("blacha: brak lakieru w atlasie - pominięte"); return P, N, U, I
    przypis = maska_lakieru(kol, metal, farby)
    ciało = np.where(part == 0)[0]
    F = I[ciało]; fu = U[F]
    cx, cy = _px(fu.mean(1), W, H); fp = przypis[cy, cx]
    zgoda = np.zeros(len(F), int)
    for k in range(3):
        kx, ky = _px(fu[:, k], W, H); zgoda += (przypis[ky, kx] == fp)
    fp[zgoda < 2] = -1
    # the inside (the dashboard, the seats, the pillars' inner sides: Tripo paints them the body's colour) is no paint
    wewn = za_szyba(P, F, szyby); fp[wewn] = -1
    if wnetrze and wewn.any():
        # the cabin seen through the glass toned down (Tripo's blotchy light seats, dashboard and pillars): its colours
        # half desaturated, at 45 % - the shapes still read, no glare
        m_ = np.zeros((H, W), np.uint8)
        for t in fu[wewn]:
            cv2.fillConvexPoly(m_, np.stack([t[:, 0] * W, t[:, 1] * H], 1).round().astype(np.int32), 1)
        m_ = m_.astype(bool); c0 = mod.img[m_]; g = c0.mean(1, keepdims=True)
        mod.img[m_] = np.clip((g + (c0 - g) * .5) * .45, 0, 1)

    # welded by position (the UV seams split the vertices)
    used = np.unique(F); q = np.round(P[used] / 1e-5).astype(np.int64)
    _, idx, inv_u = np.unique(q, axis=0, return_index=True, return_inverse=True); inv_u = inv_u.ravel()
    wid = np.full(len(P), -1); wid[used] = inv_u
    Pw = P[used][idx].astype(float); Fw = wid[F]
    ed = np.sort(np.concatenate([Fw[:, [0, 1]], Fw[:, [1, 2]], Fw[:, [2, 0]]]), axis=1)
    eu, ec = np.unique(ed, axis=0, return_counts=True)
    # a strip or speck between faces of one paint takes it (edge neighbours through the welded edges)
    fe = np.concatenate([Fw[:, [0, 1]], Fw[:, [1, 2]], Fw[:, [2, 0]]]); fe.sort(1)
    fid = np.tile(np.arange(len(F)), 3)
    o = np.lexsort((fe[:, 1], fe[:, 0])); fe, fid = fe[o], fid[o]
    same = (fe[1:] == fe[:-1]).all(1)
    pa, pb = fid[:-1][same], fid[1:][same]
    nb = [[] for _ in range(len(F))]
    for x, y in zip(pa, pb): nb[x].append(y); nb[y].append(x)
    dod = 0
    for fi in np.where((fp < 0) & ~wewn)[0]:
        n = nb[fi]
        if len(n) >= 2:
            v = fp[n]
            if v[0] >= 0 and (v == v[0]).all(): fp[fi] = v[0]; dod += 1

    lak = fp >= 0
    ruch = np.ones(len(Pw), bool)
    for k in range(3): np.logical_and.at(ruch, Fw[~lak, k], False)
    ruch[np.unique(eu[ec == 1].ravel())] = False                              # the shell's open edges stay
    ms = pymeshlab.MeshSet()
    ms.add_mesh(pymeshlab.Mesh(vertex_matrix=Pw, face_matrix=Fw.astype(np.int32), v_scalar_array=ruch.astype(float)))
    ms.compute_selection_by_condition_per_face(condselect="(q0 > 0.5) || (q1 > 0.5) || (q2 > 0.5)")
    for _ in range(iteracje):
        ms.apply_coord_two_steps_smoothing(stepsmoothnum=1, normalthr=prog, stepnormalnum=20, stepfitnum=20, selected=True)
    d = ms.current_mesh().vertex_matrix() - Pw; d[~ruch] = 0
    L = np.linalg.norm(d, axis=1); za = L > maks; d[za] *= (maks / L[za])[:, None]
    Pn = Pw + d
    np_ = nv_ = 0
    if panele_kat:
        Pn, np_, nv_ = panele(Pn, Fw, ruch, lak, kat_reg=panele_kat, kat_sas=panele_sas, farba=fp, przod=panele_przod)
    if przod:
        Pn = przod_skrzynia(Pn, Fw, ruch, fp, przod, log)

    # normals: per split vertex, the faces round its welded vertex within the crease angle of its own (sign-agnostic:
    # Tripo's shells are double-sided with mixed winding)
    fn = np.cross(Pn[Fw[:, 1]] - Pn[Fw[:, 0]], Pn[Fw[:, 2]] - Pn[Fw[:, 0]])
    fnu = fn / (np.linalg.norm(fn, axis=1, keepdims=True) + 1e-15)
    ck = np.cos(np.radians(kat))
    vf = [[] for _ in range(len(Pw))]
    for fi, (a, b, c) in enumerate(Fw): vf[a].append(fi); vf[b].append(fi); vf[c].append(fi)
    own = {}
    for fi, (a, b, c) in enumerate(F):
        for v in (a, b, c): own.setdefault(int(v), []).append(fi)
    N = N.copy(); P = P.copy()
    for v, o in own.items():
        ref = fn[o].sum(0); ref /= np.linalg.norm(ref) + 1e-15
        cand = np.array(vf[wid[v]]); s = fnu[cand] @ ref; sel = np.abs(s) >= ck
        nn = (fn[cand[sel]] * np.sign(s[sel])[:, None]).sum(0); N[v] = nn / (np.linalg.norm(nn) + 1e-15)
    # the paint's normals averaged with their neighbours within 30 degrees, a few rounds
    nw = np.zeros((len(Pw), 3)); seen = np.zeros(len(Pw), bool)
    for v in own:
        w = wid[v]
        if not seen[w]: nw[w] = N[v]; seen[w] = True
        else: nw[w] += N[v] * (1 if N[v] @ nw[w] >= 0 else -1)
    nw /= np.linalg.norm(nw, axis=1, keepdims=True) + 1e-15
    Ie = np.concatenate([eu[:, 0], eu[:, 1]]); Je = np.concatenate([eu[:, 1], eu[:, 0]]); c30 = np.cos(np.radians(30))
    for _ in range(wygladz_normalne):
        dd = np.einsum("ij,ij->i", nw[Ie], nw[Je]); wgt = np.where(np.abs(dd) > c30, np.sign(dd), 0.0)
        acc = nw.copy()
        for k in range(3): acc[:, k] += np.bincount(Ie, weights=wgt * nw[Je, k], minlength=len(Pw))
        acc /= np.linalg.norm(acc, axis=1, keepdims=True) + 1e-15
        nw[ruch] = acc[ruch]
    for v in own:
        w = wid[v]
        if ruch[w]:
            dd = nw[w] @ N[v]
            if abs(dd) > ck: N[v] = nw[w] * np.sign(dd)
    P[used] = Pn[inv_u]

    # paints of (nearly) one colour: one
    med = {i: (np.median(kol[przypis == i], axis=0) if (przypis == i).any() else np.asarray(farby[i], float)) for i in sorted(set(fp[lak].tolist()))}
    for i in list(med):
        for j in list(med):
            if j < i and j in med and i in med and np.abs(med[i] - med[j]).max() < 14:
                fp[fp == i] = j; przypis[przypis == i] = j; del med[i]; break
    # a two-tone body (podzial: the height of the line between a roof's colour and the body's): the line straight - the
    # faces of both paints within 15 cm of it (and those there mixing only these two) on one block whose rows are heights
    dwu = None; dwu_f = np.zeros(len(F), bool)
    if podzial and len(med) >= 2:
        cyf = P[F].mean(1)[:, 1]
        sr = {i: cyf[fp == i].mean() for i in med}
        gora = max(sr, key=sr.get); dol = max((i for i in med if i != gora), key=lambda i: (fp == i).sum())
        kx = [_px(fu[:, k], W, H) for k in range(3)]
        mies = (fp < 0) & ~wewn & np.isin(przypis[cy, cx], [gora, dol])
        for k in range(3): mies &= np.isin(przypis[kx[k][1], kx[k][0]], [gora, dol])
        blisko = np.abs(cyf - podzial) < .15
        fp[mies & blisko] = dol
        dwu = (dol, gora); dwu_f = blisko & np.isin(fp, [dol, gora])
    lak = fp >= 0
    # the paint blocks: where only the paint's own charts lay (their texels free once the paint faces leave them)
    zajete = np.zeros((H, W), np.uint8)
    for fi in np.where(~lak)[0]:
        cv2.fillConvexPoly(zajete, np.stack([fu[fi, :, 0] * W, fu[fi, :, 1] * H], 1).round().astype(np.int32), 1)
    inne = np.where(part != 0)[0]
    for t in U[I[inne]]:
        cv2.fillConvexPoly(zajete, np.stack([t[:, 0] * W, t[:, 1] * H], 1).round().astype(np.int32), 1)
    zajete = cv2.dilate(zajete, np.ones((9, 9), np.uint8)); zajete[:4] = zajete[-4:] = 1; zajete[:, :4] = zajete[:, -4:] = 1
    bloki = {}
    for i in sorted(set(fp[lak].tolist())) + (["dwu"] if dwu else []):
        dist = cv2.distanceTransform((1 - zajete).astype(np.uint8), cv2.DIST_C, 3)
        y0, x0 = np.unravel_index(np.argmax(dist), dist.shape); half = int(min(dist[y0, x0] - 1, 64))
        if half < 8:
            log.append("blacha: brak miejsca w atlasie na lakier %s" % (i,))
            if i == "dwu": dwu_f[:] = False
            else: fp[fp == i] = -1
            continue
        if i == "dwu":
            col = med[dwu[0]]
            mod.img[y0:y0 + half, x0 - half:x0 + half] = np.asarray(med[dwu[0]], np.float32) / 255
            mod.img[y0 - half:y0, x0 - half:x0 + half] = np.asarray(med[dwu[1]], np.float32) / 255
        else:
            col = med[i]
            mod.img[y0 - half:y0 + half, x0 - half:x0 + half] = np.asarray(col, np.float32) / 255
        for mapa, wart in ((nm, (128, 128, 255)), (mr, (255, int(polysk * 255), 0))):
            if mapa is None: continue
            sy, sx = mapa.shape[0] / H, mapa.shape[1] / W
            mapa[int((y0 - half) * sy):int((y0 + half) * sy), int((x0 - half) * sx):int((x0 + half) * sx)] = wart
        zajete[y0 - half - 4:y0 + half + 4, x0 - half - 4:x0 + half + 4] = 1
        bloki[i] = (x0, y0, half, tuple(int(c) for c in col))
    lak = fp >= 0
    # the paint faces into their blocks: a small planar UV each (the face's dominant axis), its own vertices
    ext = float(np.abs(P[used]).max()) + 1e-6
    fn2 = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); osie = np.argmax(np.abs(fn2), axis=1)
    rzut = {0: (2, 1), 1: (0, 2), 2: (0, 1)}
    klucz = {}; nowe = []; n0 = len(P); I = I.copy()
    for j in np.where(lak)[0]:
        ax = int(osie[j]); a_, b_ = rzut[ax]
        if dwu_f[j]:
            x0, y0, half, _ = bloki["dwu"]; sc = .8 * half / ext
            for k in range(3):
                v = int(F[j, k]); key = (v, ax, "dwu")
                if key not in klucz:
                    klucz[key] = n0 + len(nowe)
                    hz = P[v, 2] if ax == 0 else P[v, 0]
                    row = y0 - np.clip((P[v, 1] - podzial) / .2, -1, 1) * half * .9 + (P[v, 2] * .05 * half / ext if ax == 1 else 0)
                    nowe.append((v, ((x0 + hz * sc) / W, row / H)))
                I[ciało[j], k] = klucz[key]
            continue
        x0, y0, half, _ = bloki[fp[j]]; sc = .8 * half / ext
        for k in range(3):
            v = int(F[j, k]); key = (v, ax, int(fp[j]))
            if key not in klucz:
                klucz[key] = n0 + len(nowe)
                nowe.append((v, ((x0 + P[v, a_] * sc) / W, (y0 + P[v, b_] * sc) / H)))
            I[ciało[j], k] = klucz[key]
    if nowe:
        ev = np.array([e[0] for e in nowe]); euv = np.array([e[1] for e in nowe])
        P = np.concatenate([P, P[ev]]); N = np.concatenate([N, N[ev]]); U = np.concatenate([U, euv])
    log.append("blacha: lakiery %s; %d z %d ścian lakieru (+%d pasków), wyprostowane %d wierzchołków (mediana %.1f mm, "
               "max %.0f mm), wnętrze za szybami %d ścian, panele %d (%d wierzchołków), linia dwóch kolorów %s (%d ścian), bloki %s" % (
                   [tuple(int(c) for c in f) for f in farby], int(lak.sum()), len(F), dod, int(ruch.sum()),
                   float(np.median(L[ruch]) * 1000) if ruch.any() else 0.0, float(min(L.max(), maks) * 1000), int(wewn.sum()), np_, nv_,
                   "%.2f m" % podzial if dwu else "-", int(dwu_f.sum()), {k: v[3] for k, v in bloki.items()}))
    return P, N, U, I
