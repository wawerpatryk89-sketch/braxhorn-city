#!/usr/bin/env python3
"""A car from Tripo's parts (no textures): each part its material, the glass built in the window frames, our wheels in
the arches, everything decimated for the game.  python3 czesci_auto.py IN.glb ROLE.json OUT.glb"""
import json
import struct
import sys

import cv2
import numpy as np
import pymeshlab
import shapely
import trimesh
from PIL import Image

sys.path.insert(0, "/home/claude/braxhorn-city/unity-tools/mistrzowie/klasyki"); sys.path.insert(0, "/home/claude/pv/tools"); sys.dont_write_bytecode = True
import kola as KO
import okna as OK

SZKLO_KOL, SZKLO_A = (14, 18, 20), 165               # glass: dark and glossy, as a real car's windows look from outside
# material: base colour, metallic, roughness (polished paint ~.15; chrome 1/.08; rubber 0/.7)
MAT = {
    "lakier": ((178, 24, 28), 0.0, .30), "chrom": ((235, 235, 238), 1.0, .07), "guma": ((22, 22, 24), 0.0, .72),
    "plastik": ((30, 30, 32), 0.0, .55), "wnetrze": ((32, 31, 30), 0.0, .85), "fotele": ((70, 34, 28), 0.0, .9),
    "reflektor": ((228, 230, 226), .6, .08), "kierunek": ((255, 128, 18), 0.0, .18), "stop": ((178, 14, 16), 0.0, .18),
    "lusterko": ((200, 205, 210), 1.0, .05), "kogut": ((40, 90, 255), .1, .15),
    "opona": ((24, 24, 26), 0.0, .82), "felga": ((140, 144, 148), .6, .42), "kolpak": ((228, 230, 234), 1.0, .08),
}


def wczytaj(path):
    b = open(path, "rb").read(); jl = struct.unpack("<I", b[12:16])[0]; g = json.loads(b[20:20 + jl]); bo = 20 + jl + 8

    def acc(i):
        a = g["accessors"][i]; v = g["bufferViews"][a["bufferView"]]
        nn = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
        dt = {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}[a["componentType"]]
        x = np.frombuffer(b, dt, a["count"] * nn, bo + v.get("byteOffset", 0) + a.get("byteOffset", 0))
        return x.reshape(-1, nn) if nn > 1 else x
    out = []
    for m in g["meshes"]:
        pr = m["primitives"][0]
        out.append((acc(pr["attributes"]["POSITION"]).astype(np.float64), acc(pr["indices"]).reshape(-1, 3).astype(np.int64),
                    acc(pr["attributes"]["NORMAL"]).astype(np.float64)))
    return out


def bez_zebow(P, I, kroki=12):
    """Tripo's saw-teeth on an open edge (a window's opening): the faces with two edges on the boundary (a tooth's tip)
    taken off, again and again - a straight edge keeps its faces"""
    q = np.round(P / 1e-5).astype(np.int64); _, w = np.unique(q, axis=0, return_inverse=True); w = w.ravel()
    F = w[I]; keep = np.ones(len(F), bool); n0 = len(F)
    for _ in range(kroki):
        f = F[keep]; e = np.sort(np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1)
        _, inv, cnt = np.unique(e, axis=0, return_inverse=True, return_counts=True)
        b = (cnt[inv.ravel()] == 1).reshape(3, -1).sum(0)
        zab = b >= 2
        if not zab.any(): break
        idx = np.nonzero(keep)[0]; keep[idx[zab]] = False
    return I[keep], n0 - int(keep.sum())


def przytnij_rame(P, I, r=.015, krok=.003):
    """a window rubber's outer edge without Tripo's teeth: the frame with its hole filled, opened with a disc of radius r
    (a tooth narrower than 2r goes, the frame stays), the faces outside it off"""
    c = P.mean(0); _, _, vt = np.linalg.svd(P - c, full_matrices=False)
    uv = np.stack([(P - c) @ vt[0], (P - c) @ vt[1]], 1); lo = uv.min(0) - .05
    sz = np.ceil((uv.max(0) + .05 - lo) / krok).astype(int) + 1
    img = np.zeros((sz[1], sz[0]), np.uint8)
    for t in I:                                                         # the faces themselves (not only their corners)
        cv2.fillConvexPoly(img, ((uv[t] - lo) / krok).astype(np.int32), 255)
    flood = img.copy(); msk = np.zeros((sz[1] + 2, sz[0] + 2), np.uint8); cv2.floodFill(flood, msk, (0, 0), 128)
    pelny = (flood != 128).astype(np.uint8)
    k = int(round(r / krok)); ker = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * k + 1, 2 * k + 1))
    otw = cv2.morphologyEx(pelny, cv2.MORPH_OPEN, ker)
    cc = ((uv[I].mean(1) - lo) / krok).astype(int)
    keep = otw[np.clip(cc[:, 1], 0, sz[1] - 1), np.clip(cc[:, 0], 0, sz[0] - 1)] > 0
    return I[keep], int((~keep).sum())


def wygladz_brzeg(P, I, iteracje=80, pierscienie=4):
    """Tripo's saw-toothed open edges (a window's opening round the pillars): the boundary loops smoothed as curves
    (Taubin: no shrinking), then a few rings of faces next to them relaxed to follow"""
    from scipy.sparse import coo_matrix
    q = np.round(P / 1e-6).astype(np.int64); u_, idx, w = np.unique(q, axis=0, return_index=True, return_inverse=True)
    w = w.ravel(); V = P[idx].copy(); F = w[I]
    e = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]); es = np.sort(e, 1)
    _, inv, cnt = np.unique(es, axis=0, return_inverse=True, return_counts=True)
    be = es[cnt[inv.ravel()] == 1]
    if not len(be): return P
    n = len(V)
    B = coo_matrix((np.ones(2 * len(be)), (np.r_[be[:, 0], be[:, 1]], np.r_[be[:, 1], be[:, 0]])), shape=(n, n)).tocsr()
    deg = np.asarray(B.sum(1)).ravel(); bv = deg == 2                     # a plain loop's vertex (two boundary neighbours)
    for _ in range(iteracje):
        for lam in (.5, -.53):
            avg = (B @ V) / np.maximum(deg, 1)[:, None]
            V[bv] += lam * (avg[bv] - V[bv])
    # the rings next to the boundary follow (umbrella, the boundary fixed)
    A = coo_matrix((np.ones(len(es)), (es[:, 0], es[:, 1])), shape=(n, n)); A = ((A + A.T) > 0).astype(float).tocsr()
    dA = np.asarray(A.sum(1)).ravel(); ring = deg > 0; strefa = ring.copy()
    for _ in range(pierscienie): strefa = strefa | (A @ strefa.astype(float) > 0)
    rusz = strefa & ~ring
    for _ in range(10):
        avg = (A @ V) / np.maximum(dA, 1)[:, None]; V[rusz] += .5 * (avg[rusz] - V[rusz])
    return V[w]


def uprosc(P, I, cel):
    ms = pymeshlab.MeshSet(); ms.add_mesh(pymeshlab.Mesh(vertex_matrix=P, face_matrix=I.astype(np.int32)))
    ms.meshing_merge_close_vertices(threshold=pymeshlab.PercentageValue(.01))
    if len(I) > cel * 1.2:
        ms.meshing_decimation_quadric_edge_collapse(targetfacenum=int(cel), preserveboundary=True, preservenormal=True,
                                                    preservetopology=False, planarquadric=True, qualitythr=.4)
    m = ms.current_mesh(); return m.vertex_matrix().copy(), m.face_matrix().astype(np.int64)


def osie_kol(P, R, wb):
    """the hubs from the arches: the body's lower edge on its two sides, a circle fitted to each arch"""
    W = P[:, 0].max() - P[:, 0].min(); s = P[np.abs(P[:, 0]) > .38 * W]
    z0, z1 = s[:, 2].min(), s[:, 2].max(); kroki = np.arange(z0, z1, .01)
    dol = np.array([s[(s[:, 2] >= z) & (s[:, 2] < z + .01), 1].min() if ((s[:, 2] >= z) & (s[:, 2] < z + .01)).any() else np.nan for z in kroki])
    out = []
    for pol in (1, -1):
        sel = (kroki * pol > .15) & (kroki * pol < (z1 if pol > 0 else -z0) - .25)
        k = np.nanargmax(np.where(sel, dol, -1)); zc = kroki[k]
        luk = sel & (np.abs(kroki - zc) < .32) & (dol > np.nanmax(dol[sel]) - .16)
        z, y = kroki[luk] + .005, dol[luk]
        A = np.stack([z, y, np.ones_like(z)], 1); c = np.linalg.lstsq(A, z * z + y * y, rcond=None)[0]
        hz, hy = c[0] / 2, c[1] / 2; ra = np.sqrt(c[2] + hz * hz + hy * hy)
        out.append((hz, hy, ra))
    return out


def szyby_z_ramy(P, krok=.004, min_pole=.012, zakladka=.008):
    """the glass in a window frame (a ring of rubber): the frame's own plane, the holes inside the ring filled, the pane a
    little under the rubber, on the quadric through the frame"""
    c = P.mean(0); _, _, vt = np.linalg.svd(P - c, full_matrices=False); e1, e2, n = vt
    uv = np.stack([(P - c) @ e1, (P - c) @ e2], 1); w = (P - c) @ n
    lo = uv.min(0) - .02; sz = np.ceil((uv.max(0) + .02 - lo) / krok).astype(int) + 1
    img = np.zeros((sz[1], sz[0]), np.uint8); ij = ((uv - lo) / krok).astype(int)
    img[ij[:, 1], ij[:, 0]] = 255
    img = cv2.morphologyEx(img, cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
    flood = img.copy(); msk = np.zeros((sz[1] + 2, sz[0] + 2), np.uint8); cv2.floodFill(flood, msk, (0, 0), 255)
    dziury = (flood == 0).astype(np.uint8)
    n_, lab, st, _ = cv2.connectedComponentsWithStats(dziury)
    k = int(np.ceil(zakladka / krok)); ker = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * k + 1, 2 * k + 1))
    A = np.stack([uv[:, 0] ** 2, uv[:, 1] ** 2, uv[:, 0] * uv[:, 1], uv[:, 0], uv[:, 1], np.ones(len(uv))], 1)
    q = np.linalg.lstsq(A, w, rcond=None)[0]
    panes = []
    for i in range(1, n_):
        if st[i, 4] * krok * krok < min_pole: continue
        m = cv2.dilate((lab == i).astype(np.uint8), ker)
        cs, _ = cv2.findContours(m, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
        cnt = max(cs, key=cv2.contourArea); cnt = cv2.approxPolyDP(cnt, 1.0, True)[:, 0, :]
        poly = shapely.Polygon((cnt + .5) * krok + lo).buffer(0)
        V2, F = OK.szyba_mesh(poly, .03)
        a = np.stack([V2[:, 0] ** 2, V2[:, 1] ** 2, V2[:, 0] * V2[:, 1], V2[:, 0], V2[:, 1], np.ones(len(V2))], 1)
        V = c + V2[:, :1] * e1 + V2[:, 1:2] * e2 + (a @ q)[:, None] * n
        panes.append((V, F, float(poly.area), (c, e1, e2, n, poly, q)))
    return panes


def lin(c):
    """sRGB 0-255 to glTF's linear factor 0-1"""
    c = np.asarray(c, np.float64) / 255
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def wypal(P, I, tri, d):
    """Blender: the part collapsed to tri triangles, new UVs, its full-detail normals baked (4096, saved 2048)"""
    import os, subprocess
    os.makedirs(d, exist_ok=True)
    trimesh.Trimesh(P, I, process=False).export(d + "/hi.glb")
    subprocess.run(["/home/claude/pv/bake_env/bin/python", "/home/claude/pv/tools/muzeum_bake.py", d + "/hi.glb", d, "1",
                    "--bez-norm", "--tylko-normal", "--tri", str(tri)], check=True, capture_output=True)
    return wczytaj_uv(d + "/low.glb"), Image.open(d + "/normal.png").convert("RGB")


def wczytaj_uv(path):
    b = open(path, "rb").read(); jl = struct.unpack("<I", b[12:16])[0]; g = json.loads(b[20:20 + jl]); bo = 20 + jl + 8

    def acc(i):
        a = g["accessors"][i]; v = g["bufferViews"][a["bufferView"]]
        nn = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[a["type"]]
        dt = {5126: np.float32, 5125: np.uint32, 5123: np.uint16}[a["componentType"]]
        x = np.frombuffer(b, dt, a["count"] * nn, bo + v.get("byteOffset", 0) + a.get("byteOffset", 0))
        return x.reshape(-1, nn) if nn > 1 else x
    out = [[], [], [], []]; off = 0
    for m in g["meshes"]:
        for pr in m["primitives"]:
            P = acc(pr["attributes"]["POSITION"]).astype(np.float64)
            out[0].append(P); out[1].append(acc(pr["attributes"]["NORMAL"])); out[2].append(acc(pr["attributes"]["TEXCOORD_0"]))
            out[3].append(acc(pr["indices"]).reshape(-1, 3).astype(np.int64) + off); off += len(P)
    return [np.concatenate(x) for x in out]


def nowa_szyba(P, I, srodek_auta, krok=.003, gladz=.006, uszczelka=.008):
    """Tripo's pane (a lumpy slab of two layers, its edge torn) replaced: its outline seen in its own plane, filled and
    smoothed, a new single sheet on the slab's outer face, and a new rubber strip round its edge"""
    q0 = P[np.unique(I)]; c = q0.mean(0); _, _, vt = np.linalg.svd(q0 - c, full_matrices=False); e1, e2, n = vt
    if np.dot(n, c - srodek_auta) < 0: n = -n                              # n outward
    uv = np.stack([(P - c) @ e1, (P - c) @ e2], 1); w = (P - c) @ n
    lo = uv[np.unique(I)].min(0) - .03; sz = np.ceil((uv[np.unique(I)].max(0) + .03 - lo) / krok).astype(int) + 1
    img = np.zeros((sz[1], sz[0]), np.uint8)
    for t in I: cv2.fillConvexPoly(img, ((uv[t] - lo) / krok).astype(np.int32), 1)
    k = max(1, int(round(gladz / krok))); ker = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * k + 1, 2 * k + 1))
    img = cv2.morphologyEx(img, cv2.MORPH_CLOSE, ker); img = cv2.morphologyEx(img, cv2.MORPH_OPEN, ker)
    cs, _ = cv2.findContours(img, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    if not cs: return None
    cnt = max(cs, key=cv2.contourArea)[:, 0, :].astype(float)
    # the outline smoothed along itself (a moving average round the loop), then thinned
    m = len(cnt); kk = max(3, int(.02 / krok)); pad = np.r_[cnt[-kk:], cnt, cnt[:kk]]
    cnt = np.stack([np.convolve(pad[:, j], np.ones(2 * kk + 1) / (2 * kk + 1), "valid") for j in range(2)], 1)[:m]
    poly = shapely.Polygon((cnt + .5) * krok + lo).buffer(0).simplify(.0015)
    if poly.geom_type != "Polygon" or poly.area < .005: return None
    zew = q0 @ n > np.median(q0 @ n)                                     # the slab's outer layer
    qq = q0[zew] if zew.sum() > 20 else q0; u_, v_ = (qq - c) @ e1, (qq - c) @ e2
    A = np.stack([u_ * u_, v_ * v_, u_ * v_, u_, v_, np.ones_like(u_)], 1); qf = np.linalg.lstsq(A, (qq - c) @ n, rcond=None)[0]
    def na_pow(V2, dw=0.0):
        a = np.stack([V2[:, 0] ** 2, V2[:, 1] ** 2, V2[:, 0] * V2[:, 1], V2[:, 0], V2[:, 1], np.ones(len(V2))], 1)
        return c + V2[:, :1] * e1 + V2[:, 1:2] * e2 + ((a @ qf) + dw)[:, None] * n
    V2, F = OK.szyba_mesh(poly, .03); szyba = (na_pow(V2), F)
    ring = poly.difference(poly.buffer(-uszczelka))
    tr = shapely.get_parts(shapely.constrained_delaunay_triangles(ring))
    pts, Fs = [], []
    for t in tr:
        co = np.asarray(t.exterior.coords)[:3]; Fs.append([len(pts), len(pts) + 1, len(pts) + 2]); pts.extend(co)
    gum = (na_pow(np.asarray(pts), .002), np.asarray(Fs, int)) if pts else None
    return szyba, gum, float(poly.area)


def mesh(P, I, kol, metal, rough, alpha=255, kat=35, wzor=None):
    """wzor = (P, N) of the full-detail part: each vertex its nearest original's normal (the detail's shading kept)"""
    if wzor is not None:
        from scipy.spatial import cKDTree
        _, j = cKDTree(wzor[0]).query(P); t = trimesh.Trimesh(P, I, vertex_normals=wzor[1][j], process=False)
    else:
        t = trimesh.Trimesh(P, I, process=True)
        t = trimesh.graph.smooth_shade(t, angle=np.radians(kat)) if len(I) > 8 else t
    t.visual = trimesh.visual.TextureVisuals(material=trimesh.visual.material.PBRMaterial(
        baseColorFactor=list(lin(kol)) + [alpha / 255], metallicFactor=metal, roughnessFactor=rough,
        alphaMode="BLEND" if alpha < 255 else "OPAQUE", doubleSided=alpha < 255))
    return t


def lampy_okragle(P, I, krok=.003, r_min=.05, r_max=.11):
    """round headlamps in a front part (grille and lamps one piece): the part's depth seen from the front, circles found in
    it (Hough); a circle at the middle is the badge. Returns the lamps (x, y, r) and the badge (x, y, r) or None"""
    lo = P[:, [0, 1]].min(0) - .02; sz = np.ceil((P[:, [0, 1]].max(0) + .02 - lo) / krok).astype(int) + 1
    uv = ((P[:, [0, 1]] - lo) / krok).astype(int); zb = np.full((sz[1], sz[0]), -9.0, np.float32)
    for t in I:
        pts = uv[t]; x0, y0 = pts.min(0); x1, y1 = pts.max(0)
        sub = np.zeros((y1 - y0 + 1, x1 - x0 + 1), np.uint8); cv2.fillConvexPoly(sub, (pts - [x0, y0]).astype(np.int32), 1)
        reg = zb[y0:y1 + 1, x0:x1 + 1]; np.maximum(reg, np.where(sub > 0, P[t, 2].mean(), -9), out=reg)
    zb[zb < -8] = np.nan; d = np.nan_to_num((zb - np.nanmin(zb)) / (np.nanmax(zb) - np.nanmin(zb)), nan=0)
    g = cv2.GaussianBlur((d * 255).astype(np.uint8), (5, 5), 1)
    cir = cv2.HoughCircles(g, cv2.HOUGH_GRADIENT, dp=1, minDist=30, param1=60, param2=25, minRadius=int(r_min / krok), maxRadius=int(r_max / krok))
    if cir is None: return [], None
    out = [(lo[0] + c[0] * krok, lo[1] + c[1] * krok, c[2] * krok) for c in cir[0]]
    srodek = [c for c in out if abs(c[0]) < .12]; lampy = [c for c in out if abs(c[0]) >= .12]
    return lampy, (srodek[0] if srodek else None)


def srodek_kola(P, I, szer=.24):
    """a wheel part's hub: only what stands within szer of its outer face (Tripo puts a drum, an axle stub inboard)"""
    lo, hi = P[np.unique(I)].min(0), P[np.unique(I)].max(0); sg = 1.0 if (lo[0] + hi[0]) > 0 else -1.0
    xo = hi[0] if sg > 0 else lo[0]; I = I[np.abs(P[I].mean(1)[:, 0] - xo) < szer]
    q = P[np.unique(I)]; c = (q.min(0) + q.max(0)) / 2
    return c, I


def kolo_z_modelu(P, I, Nw, cfg):
    """a wheel of the owner's model kept (its tyre, rim and cap from Tripo): what stands inboard of the tyre cut off, the
    tyre made round (Tripo's is up to 2 cm out of round - it would hop when it turns), split by radius into rubber, the
    painted steel rim and the chrome cap. Returns the hub and [(P, I, N, material)]"""
    c, I = srodek_kola(P, I, cfg.get("kolo_szer", .24))
    used = np.unique(I); P2 = P.copy()
    d = P2[:, [1, 2]] - c[[1, 2]]; r = np.hypot(d[:, 0], d[:, 1]); ang = np.arctan2(d[:, 0], d[:, 1])
    nb = 36; b = ((ang + np.pi) / (2 * np.pi) * nb).astype(int) % nb
    rmax = np.array([r[used][b[used] == k].max() if (b[used] == k).any() else np.nan for k in range(nb)])
    rmax = np.where(np.isnan(rmax), np.nanmedian(rmax), rmax); R = float(np.median(rmax))
    sm = np.convolve(np.r_[rmax[-2:], rmax, rmax[:2]], np.ones(5) / 5, "valid")         # the out-of-round, smoothed
    f = np.interp((ang + np.pi) / (2 * np.pi) * nb, np.arange(nb + 1), np.r_[sm, sm[0]])
    tyre = r > .72 * R
    P2[tyre, 1] = c[1] + d[tyre, 0] * (R / f[tyre]); P2[tyre, 2] = c[2] + d[tyre, 1] * (R / f[tyre])
    hub = np.array([c[0], c[1], c[2]])
    rc = np.hypot(*(P2[I].mean(1)[:, [1, 2]] - c[[1, 2]]).T)
    out = []
    for nazwa, sel, cel in (("opona", rc > cfg.get("felga_r", .177), 3500), ("felga", (rc <= cfg.get("felga_r", .177)) & (rc > cfg.get("kolpak_r", .075)), 2500),
                            ("kolpak", rc <= cfg.get("kolpak_r", .075), 800)):
        if sel.sum() < 4: continue
        p3, i3 = uprosc(P2, I[sel], cel); out.append((p3, i3, (P2, Nw), nazwa))
    return hub, R, out


def mapa_pozycji(P, N, UV, I, res):
    """each texel of the baked part: its point and normal on the low mesh (the UVs rasterised, barycentric)"""
    pos = np.zeros((res, res, 3), np.float32); nrm = np.zeros((res, res, 3), np.float32); msk = np.zeros((res, res), bool)
    px = UV * res - .5
    for t in I:
        q = px[t]; x0, y0 = np.floor(q.min(0)).astype(int); x1, y1 = np.ceil(q.max(0)).astype(int)
        x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, res - 1), min(y1, res - 1)
        if x1 < x0 or y1 < y0: continue
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        a, b_, c_ = q; v0, v1 = b_ - a, c_ - a; den = v0[0] * v1[1] - v1[0] * v0[1]
        if abs(den) < 1e-12: continue
        wx, wy = xs - a[0], ys - a[1]; l1 = (wx * v1[1] - v1[0] * wy) / den; l2 = (v0[0] * wy - wx * v0[1]) / den; l0 = 1 - l1 - l2
        m = (l0 >= -.02) & (l1 >= -.02) & (l2 >= -.02)
        if not m.any(): continue
        L = np.stack([l0[m], l1[m], l2[m]], 1)
        pos[ys[m], xs[m]] = L @ P[t]; nrm[ys[m], xs[m]] = L @ N[t]; msk[ys[m], xs[m]] = True
    return pos, nrm, msk


def malowanie(pos, nrm, msk, cfg):
    """the livery into the base colour: the body colour, a stripe along the sides, lettering on the front doors (read the
    right way from either side)"""
    from PIL import ImageDraw, ImageFont
    mal = cfg["malowanie"]; res = pos.shape[0]
    img = np.zeros((res, res, 3), np.float32); img[:] = np.asarray(mal["kolor"], np.float32)
    bok = np.abs(nrm[..., 0]) > .45
    # the car's side skin: a texel within 6 cm of the body's outermost x at its (z, y) - not by its normal (a fender's top
    # curling into the bonnet gave the stripe a torn edge, owner 02.12.2026 20:19)
    P_ = pos[msk]; gz = np.floor((P_[:, 2] + 5) / .02).astype(int); gy = np.floor(P_[:, 1] / .02).astype(int)
    xm = {}
    for a_, b_, x_ in zip(gz, gy, np.abs(P_[:, 0])):
        if x_ > xm.get((a_, b_), 0): xm[(a_, b_)] = x_
    bokm = np.zeros(msk.shape, bool); ys_, xs_ = np.nonzero(msk)
    bokm[ys_, xs_] = np.abs(P_[:, 0]) >= np.array([xm[(a_, b_)] for a_, b_ in zip(gz, gy)]) - .06
    bokm &= np.abs(nrm[..., 0]) > .2
    if "pas" in mal:
        y0, y1 = mal["pas"]["y"]; pz0, pz1 = mal["pas"].get("z", (-99, 99))
        pas = msk & bokm & (pos[..., 1] >= y0) & (pos[..., 1] <= y1) & (pos[..., 2] >= pz0) & (pos[..., 2] <= pz1)
        img[pas] = mal["pas"]["kolor"]
    for g_ in mal.get("gora", []):                      # bands by height alone (a roof light bar, its lens)
        img[msk & (pos[..., 1] >= g_["y"][0]) & (pos[..., 1] < g_["y"][1])] = g_["kolor"]
    if "dol" in mal:                                   # below the sills, and the mud flaps (facing along the car): black
        img[msk & (pos[..., 1] < mal["dol"]["y"])] = mal["dol"]["kolor"]
        fl = msk & (np.abs(nrm[..., 2]) > .6) & (pos[..., 1] < mal["dol"].get("chlapacz_y", .55)) & (np.abs(pos[..., 0]) > mal["dol"].get("chlapacz_x", .55)) \
            & (np.abs(pos[..., 2]) < mal["dol"].get("chlapacz_z", 1.85))
        img[fl] = mal["dol"]["kolor"]
    if "napis" in mal:
        nap = mal["napis"]; z0, z1 = nap["z"]; y0, y1 = nap["y"]
        W, H = 2000, int(2000 * (y1 - y0) / (z1 - z0))
        font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", int(H * .92))
        t = Image.new("L", (W, H), 0); dr = ImageDraw.Draw(t); bb = dr.textbbox((0, 0), nap["tekst"], font=font)
        sc_ = min(W / (bb[2] - bb[0]), H / (bb[3] - bb[1]))
        t2 = Image.new("L", (bb[2] - bb[0] + 4, bb[3] - bb[1] + 4), 0); ImageDraw.Draw(t2).text((2 - bb[0], 2 - bb[1]), nap["tekst"], font=font, fill=255)
        t2 = t2.resize((int(t2.width * sc_ * .98), int(t2.height * sc_ * .98)), Image.LANCZOS)
        t = Image.new("L", (W, H), 0); t.paste(t2, ((W - t2.width) // 2, (H - t2.height) // 2)); T = np.asarray(t, np.float32) / 255
        for strona in (1, -1):                       # +x the car's left: seen from there the front is on the right
            sel = msk & (nrm[..., 0] * strona > .45) & (pos[..., 2] >= z0) & (pos[..., 2] <= z1) & (pos[..., 1] >= y0) & (pos[..., 1] <= y1)
            u = (pos[..., 2][sel] - z0) / (z1 - z0); u = 1 - u if strona > 0 else u
            v = 1 - (pos[..., 1][sel] - y0) / (y1 - y0)
            a = T[np.clip((v * (H - 1)).astype(int), 0, H - 1), np.clip((u * (W - 1)).astype(int), 0, W - 1)][:, None]
            img[sel] = img[sel] * (1 - a) + np.asarray(nap["kolor"], np.float32) * a
    # the margin round the islands: the nearest painted texel (no seams)
    import scipy.ndimage as nd
    idx = nd.distance_transform_edt(~msk, return_distances=False, return_indices=True)
    img = img[idx[0], idx[1]]
    return Image.fromarray(np.clip(img, 0, 255).astype(np.uint8))


def _obrot(n):
    """a rotation taking +z to n, its up as near +y as it can"""
    z = n / np.linalg.norm(n); up = np.array([0.0, 1.0, 0.0]) if abs(z[1]) < .95 else np.array([0.0, 0.0, 1.0])
    x = np.cross(up, z); x /= np.linalg.norm(x); y = np.cross(z, x)
    M = np.eye(4); M[:3, 0], M[:3, 1], M[:3, 2] = x, y, z; return M


def dodatki(sc, cfg):
    """the owner's 3D badges and the plates (1976-2000: black, white letters) laid on the car: a ray from the front or the
    back finds the surface, the piece set on it along its normal"""
    import tekstura as TK
    from promien import promien
    Ts = []
    for node in sc.graph.nodes_geometry:
        T, gn = sc.graph[node]
        if node.startswith(("szyba", "kolo", "uszczelka")): continue
        m = sc.geometry[gn].copy(); m.apply_transform(T); Ts.append(m.triangles)
    TT = np.concatenate(Ts); lib = "/home/claude/pv/klasyki_src/pojazdy_klasyki_01/"
    for k, z in enumerate(cfg.get("znaczki", [])):
        r = promien(TT, z["u"], z["v"], z["widok"])
        if r is None: print("UWAGA znaczek %s: brak powierzchni" % z["znak"]); continue
        p, n = r; zs = trimesh.load(lib + "znaczek_%s.glb" % z["znak"])
        M = _obrot(n); M[:3, 3] = p - n * .001
        for node in zs.graph.nodes_geometry:
            T, gn = zs.graph[node]; g = zs.geometry[gn].copy(); g.apply_transform(M @ T)
            sc.add_geometry(g, node_name="znaczek_%s_%d" % (z["znak"], k))
        print("znaczek %s %s: %s" % (z["znak"], z["widok"], p.round(3)))
    for k, t in enumerate(cfg.get("tablice", [])):
        r = promien(TT, t["u"], t["v"], t["widok"])
        if r is None: print("UWAGA tablica %s: brak powierzchni" % t["tekst"]); continue
        p, n = r; w, h = t.get("w", .52), t.get("h", .114)
        if t.get("pion", True): n = np.array([0.0, 0.0, 1.0 if t["widok"] == "F" else -1.0])   # a plate stands upright
        img = TK.tablica_obraz(t["tekst"], "stara", w, h, ppm=1600)
        V = np.array([[-w / 2, -h / 2, 0], [w / 2, -h / 2, 0], [w / 2, h / 2, 0], [-w / 2, h / 2, 0]])
        M = _obrot(n); M[:3, 3] = p + n * .004
        V = (M[:3, :3] @ V.T).T + M[:3, 3]
        q = trimesh.Trimesh(V, [[0, 1, 2], [0, 2, 3]], process=False)
        q.visual = trimesh.visual.TextureVisuals(uv=np.array([[0, 0], [1, 0], [1, 1], [0, 1]], float),
                                                 material=trimesh.visual.material.PBRMaterial(baseColorTexture=img, metallicFactor=0.0, roughnessFactor=.45, doubleSided=True))
        sc.add_geometry(q, node_name="tablica_%d" % k); print("tablica %s %s: %s" % (t["tekst"], t["widok"], p.round(3)))


def main(src, role_path, out):
    cfg = json.load(open(role_path)); dl, R, wb = cfg["dl"], cfg["R"], cfg["wb"]
    czesci = wczytaj(src)
    A = np.concatenate([c[0] for c in czesci]); s = dl / (A[:, 2].max() - A[:, 2].min())
    cx = (A[:, 0].max() + A[:, 0].min()) / 2 * s; cz = (A[:, 2].max() + A[:, 2].min()) / 2 * s; y0 = A[:, 1].min() * s
    czesci = [((p * s) - [cx, y0, cz], i, n) for p, i, n in czesci]
    body = czesci[cfg["korpus"]][0]
    if cfg.get("kola_z_modelu"):
        osie, lift = [], 0.0
    else:
        osie = osie_kol(body, R, wb)
        lift = R - np.mean([o[1] for o in osie])
        print("osie: %s, rozstaw %.3f (wzór %.3f), uniesienie %.3f" % ([tuple(round(x, 3) for x in o) for o in osie], osie[0][0] - osie[1][0], wb, lift))
    sc = trimesh.Scene(); tri = 0
    role = {int(k): v for k, v in cfg["role"].items()}
    if cfg.get("wnetrze_z"):
        # no cabin in the model (the owner 02.12.2026: "jeżeli nie ma wnętrza, to masz zrobić wnętrze"): another of his
        # cars' cabin (seats, dashboard, wheel, door cards) fitted into this one's cabin box
        wz = cfg["wnetrze_z"]; src2 = wczytaj(wz["plik"]); B = np.concatenate([c[0] for c in src2]); s2 = wz["dl"] / (B[:, 2].max() - B[:, 2].min())
        off2 = np.array([(B[:, 0].max() + B[:, 0].min()) / 2 * s2, B[:, 1].min() * s2, (B[:, 2].max() + B[:, 2].min()) / 2 * s2])
        ids = [int(k) for k in wz["czesci"]]
        U = np.concatenate([src2[k][0] * s2 - off2 for k in ids]); ulo, uhi = U.min(0), U.max(0)
        tlo, thi = np.array(wz["box"][0]), np.array(wz["box"][1]); k_ = (thi - tlo) / (uhi - ulo)
        for k in ids:
            P, I, Nw = src2[k]; P = (P * s2 - off2 - ulo) * k_ + tlo
            Nw = Nw / k_; Nw /= np.linalg.norm(Nw, axis=1, keepdims=True) + 1e-12
            if wz.get("y_max") and wz["czesci"][str(k)] == "wnetrze":     # the donor's cabin top (its window line) off
                I = I[P[I].mean(1)[:, 1] < wz["y_max"]]
            czesci.append((P, I, Nw)); role[len(czesci) - 1] = wz["czesci"][str(k)]
        print("wnętrze z %s: części %s, skala %s" % (wz["plik"], ids, k_.round(2)))
    if cfg.get("kola_z"):
        # no wheels in the model: another model's wheels (the same make), each moved to its arch here
        kz = cfg["kola_z"]; src3 = wczytaj(kz["plik"]); B = np.concatenate([c[0] for c in src3]); s3 = kz["dl"] / (B[:, 2].max() - B[:, 2].min())
        off3 = np.array([(B[:, 0].max() + B[:, 0].min()) / 2 * s3, B[:, 1].min() * s3, (B[:, 2].max() + B[:, 2].min()) / 2 * s3])
        luk = np.concatenate([czesci[k][0] for k, r in role.items() if r == "lakier"])
        osie_v = [tuple(o) + (0,) for o in kz["osie"]] if kz.get("osie") else osie_kol(luk, R, wb)
        sr = {k: srodek_kola(src3[k][0] * s3 - off3, src3[k][1])[0] for k in kz["czesci"]}
        hy_d = np.mean([sr[k][1] for k in kz["czesci"]])
        lift = float(hy_d - np.mean([o[1] for o in osie_v]) + kz.get("przesw", 0.0))   # the body up: its arches round the hubs
        for k in kz["czesci"]:
            P, I, Nw = src3[k]; P = P * s3 - off3; c3 = sr[k]
            hz = osie_v[0][0] if c3[2] > 0 else osie_v[1][0]
            P = P + [0, 0, hz - c3[2]]                                  # (a wheel is not lifted: it stands on the ground)
            czesci.append((P, I, Nw)); role[len(czesci) - 1] = "kolo"
        print("koła z %s: osie %.3f / %.3f (rozstaw %.3f), nadwozie w górę o %.3f" % (kz["plik"], osie_v[0][0], osie_v[1][0], osie_v[0][0] - osie_v[1][0], lift))
    # a part that is two things: the roof with the windscreen (its forward-facing faces glass), the grille with its lamps
    for i in list(role):
        P, I, Nw = czesci[i]
        if role[i] == "lakier_szyba":
            fn = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]); fn /= np.linalg.norm(fn, axis=1, keepdims=True) + 1e-12
            cc = P[I].mean(1); W_ = P[:, 0].max() - P[:, 0].min()
            sz = (fn[:, 2] * cfg.get("szyba_kier", 1) > cfg.get("szyba_nz", .4)) & (np.abs(cc[:, 0]) < .5 * W_ - .06) & (cc[:, 2] * cfg.get("szyba_kier", 1) > 0)
            czesci[i] = (P, I[~sz], Nw); role[i] = "lakier"
            czesci.append((P, I[sz], Nw)); role[len(czesci) - 1] = "szyba_z_uszczelka"
            print("część %d: dach %d, szyba %d trójkątów" % (i, (~sz).sum(), sz.sum()))
        elif role[i] == "przod_lampy":
            lampy, znak = lampy_okragle(P, I)
            r_ = float(np.median([l[2] for l in lampy])) * .92 if lampy else 0
            cc = P[I].mean(1); fn = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]])
            lam = np.zeros(len(I), bool)
            for x_, y_, _ in lampy: lam |= np.hypot(cc[:, 0] - x_, cc[:, 1] - y_) < r_
            zn = np.zeros(len(I), bool)
            if znak: zn = np.hypot(cc[:, 0] - znak[0], cc[:, 1] - znak[1]) < znak[2] * .95
            czesci[i] = (P, I[~lam & ~zn], Nw); role[i] = "plastik"
            czesci.append((P, I[lam], Nw)); role[len(czesci) - 1] = "reflektor"
            if zn.any(): czesci.append((P, I[zn], Nw)); role[len(czesci) - 1] = "chrom"
            print("część %d: %d lampy (r %.3f), znaczek %s" % (i, len(lampy), r_, "tak" if zn.any() else "nie"))
    ramy = {i: szyby_z_ramy(czesci[i][0]) for i, r in role.items() if r == "rama"}
    def scal(rola):                                   # all the parts of one paint as one (one bake, one livery)
        ids = [i for i, r in role.items() if r == rola]
        if len(ids) < 2: return
        Ps, Is, Ns, n = [], [], [], 0
        for i in ids:
            P, I, Nw = czesci[i]; Ps.append(P); Is.append(I + n); Ns.append(Nw); n += len(P); role[i] = "pomin"
        czesci.append((np.concatenate(Ps), np.concatenate(Is), np.concatenate(Ns))); role[len(czesci) - 1] = rola
        cfg.setdefault("wypal", {})
        if rola in cfg["wypal"]: cfg["wypal"][str(len(czesci) - 1)] = cfg["wypal"][rola]
        print("lakier: części %s w jedną (%d)" % (ids, len(czesci) - 1))
    for i, (P, I, Nw) in enumerate(czesci):
        if role.get(i) in ("lakier", "rama"):
            czesci[i] = (wygladz_brzeg(P, I, cfg.get("brzeg_iter", 80)), I, Nw)
    for i, (P, I, Nw) in enumerate(czesci):
        if role.get(i) != "lakier" or not ramy: continue
        # Tripo's teeth in a window's opening (owner 02.12.2026 19:02 "narożniki ... zjebą"): the body's faces inside a
        # pane's outline, near its plane, out
        cc = P[I].mean(1); usun = np.zeros(len(I), bool)
        for pl in ramy.values():
            for *_, (c, e1, e2, n, poly, q) in pl:
                u, v = (cc - c) @ e1, (cc - c) @ e2
                w = (cc - c) @ n - np.stack([u * u, v * v, u * v, u, v, np.ones_like(u)], 1) @ q
                blisko = np.abs(w) < cfg.get("otwor_gl", .05)
                if blisko.any():
                    wew = np.zeros(len(I), bool); wew[blisko] = shapely.contains_xy(poly.buffer(cfg.get("otwor_bufor", -.012)), u[blisko], v[blisko])
                    usun |= wew
        # the teeth round each opening: the body near the window, seen in the window's plane, opened with a small disc
        # (a tooth is narrower than the pillar beside it): what the opening takes off goes
        krok = .003; kr = int(round(cfg.get("zab_body", .011) / krok)); ker = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * kr + 1, 2 * kr + 1))
        zeby = np.zeros(len(I), bool)
        for pl in ramy.values():
            for *_, (c, e1, e2, n, poly, q) in pl:
                u, v = (cc - c) @ e1, (cc - c) @ e2; w = (cc - c) @ n - np.stack([u * u, v * v, u * v, u, v, np.ones_like(u)], 1) @ q
                duzy = (np.abs(w) < .10) & shapely.contains_xy(poly.buffer(.16), u, v) & ~usun
                maly = duzy & (np.abs(w) < .06) & shapely.contains_xy(poly.buffer(.10), u, v)
                if not maly.any(): continue
                fu = np.stack([(P[I[duzy]] - c) @ e1, (P[I[duzy]] - c) @ e2], -1)
                lo = fu.reshape(-1, 2).min(0) - .02; sz = np.ceil((fu.reshape(-1, 2).max(0) + .02 - lo) / krok).astype(int) + 1
                img = np.zeros((sz[1], sz[0]), np.uint8)
                for t in fu: cv2.fillConvexPoly(img, ((t - lo) / krok).astype(np.int32), 1)
                otw = cv2.morphologyEx(img, cv2.MORPH_OPEN, ker)
                px = ((np.stack([u[maly], v[maly]], 1) - lo) / krok).astype(int)
                zeby[np.nonzero(maly)[0][otw[np.clip(px[:, 1], 0, sz[1] - 1), np.clip(px[:, 0], 0, sz[0] - 1)] == 0]] = True
        usun |= zeby
        if usun.any():
            czesci[i] = (P, I[~usun], Nw); print("część %d: %d trójkątów w otworach okien, z tego %d z ząbków" % (i, usun.sum(), zeby.sum()))
    if cfg.get("scal_lakier"): scal("lakier")
    Ay = np.concatenate([c[0] for c in czesci]); P_auta_srodek_y = float((Ay[:, 1].min() + Ay[:, 1].max()) / 2 * .8) + lift
    for i, (P, I, Nw) in enumerate(czesci):
        if role.get(i) == "kolo":
            hub, Rk, kaw = kolo_z_modelu(P, I, Nw, cfg)
            for p3, i3, wz, nazwa in kaw:
                kol, met, ro = MAT[nazwa]
                sc.add_geometry(mesh(p3, i3, kol, met, ro, wzor=wz), node_name="kolo_%02d_%s" % (i, nazwa)); tri += len(i3)
            print("koło %d: oś %s, R %.3f" % (i, hub.round(3), Rk)); continue
        if role.get(i) == "rama":
            I, ile = przytnij_rame(P, I, cfg.get("zab_r", .015))
            if ile: print("część %d: %d trójkątów z ząbków uszczelki" % (i, ile))
        P = P + [0, lift, 0]; r = role.get(i, "plastik")
        if r == "rama":                                                # a window's rubber: its glass inside
            for j, (V, F, pole, _) in enumerate(ramy[i]):
                V = V + [0, lift, 0]
                sc.add_geometry(mesh(V, F, SZKLO_KOL, .0, .03, alpha=SZKLO_A, kat=80), node_name="szyba_%d_%d" % (i, j))
                tri += len(F)
            r = "guma"
        if r == "pomin": continue
        if r == "lampy_nowe":                                          # Tripo's lumpy round lamps: new clean ones in their circles
            lampy, _ = lampy_okragle(P, I, r_min=.04, r_max=.10)
            for j, (x_, y_, r_) in enumerate(lampy):
                blisko = np.hypot(P[:, 0] - x_, P[:, 1] - y_) < r_; zf = P[blisko, 2].max() if blisko.any() else P[:, 2].max()
                n_ = 64; a_ = np.linspace(0, 2 * np.pi, n_, endpoint=False)
                ring_r = np.r_[0, .35, .7, .92, 1.0]; dz = np.r_[.012, .011, .007, .003, 0]      # a shallow dome
                V = [[x_, y_, zf + dz[0]]]
                for rr, d in zip(ring_r[1:], dz[1:]): V += [[x_ + rr * r_ * np.cos(t), y_ + rr * r_ * np.sin(t), zf + d] for t in a_]
                V = np.array(V); F = [[0, 1 + (k + 1) % n_, 1 + k] for k in range(n_)]
                for q in range(len(ring_r) - 2):
                    o0, o1 = 1 + q * n_, 1 + (q + 1) * n_
                    for k in range(n_):
                        k2 = (k + 1) % n_; F += [[o0 + k, o0 + k2, o1 + k2], [o0 + k, o1 + k2, o1 + k]]
                sc.add_geometry(mesh(V, np.array(F)[:, ::-1], *MAT["reflektor"], kat=60), node_name="lampa_%d_%d" % (i, j))
                W2 = np.array([[x_ + rr * np.cos(t), y_ + rr * np.sin(t), zf + .001] for rr in (r_ * .98, r_ * 1.32) for t in a_])
                F2 = [];
                for k in range(n_):
                    k2 = (k + 1) % n_; F2 += [[k, k2, n_ + k2], [k, n_ + k2, n_ + k]]
                sc.add_geometry(mesh(W2, np.array(F2)[:, ::-1], *MAT["chrom"], kat=60), node_name="lampa_ramka_%d_%d" % (i, j)); tri += len(F) + len(F2)
            print("część %d: %d nowe lampy" % (i, len(lampy))); continue
        if r in ("szyba", "szyba_z_uszczelka") and cfg.get("nowe_szyby"):
            ns = nowa_szyba(P, I, np.array([0.0, P_auta_srodek_y, 0.0]))
            if ns:
                (V, F), gum, pole = ns
                sc.add_geometry(mesh(V, F, SZKLO_KOL, .0, .03, alpha=SZKLO_A, kat=30), node_name="szyba_%d" % i); tri += len(F)
                if gum: sc.add_geometry(mesh(gum[0], gum[1], *MAT["guma"], kat=60), node_name="uszczelka_%d" % i); tri += len(gum[1])
                continue
        if r == "szyba_z_uszczelka":                                   # glass and its rubber one part: the rim's band rubber
            c = P.mean(0); _, _, vt = np.linalg.svd(P - c, full_matrices=False)
            uv = np.stack([(P - c) @ vt[0], (P - c) @ vt[1]], 1)
            obrys = shapely.MultiPoint(uv).concave_hull(.05) if hasattr(shapely.MultiPoint(uv), "concave_hull") else shapely.concave_hull(shapely.MultiPoint(uv), .05)
            cc = uv[I].mean(1); d = shapely.distance(obrys.exterior, shapely.points(cc))
            gum = d < cfg.get("uszczelka", .03)
            P2, I2 = uprosc(P, I[~gum], cfg.get("szyba_tri", 5000)); sc.add_geometry(mesh(P2, I2, SZKLO_KOL, .0, .03, alpha=SZKLO_A, kat=25), node_name="szyba_%d" % i)
            if gum.any():
                P3, I3 = uprosc(P, I[gum], 2500); sc.add_geometry(mesh(P3, I3, *MAT["guma"]), node_name="uszczelka_%d" % i); tri += len(I3)
            tri += len(I2); continue
        if r == "szyba":
            P2, I2 = uprosc(P, I, 3000); sc.add_geometry(mesh(P2, I2, SZKLO_KOL, .0, .03, alpha=SZKLO_A, kat=25), node_name="szyba_%d" % i)
            tri += len(I2); continue
        kroki = cfg.get("wygladz", {}).get(str(i), 0)
        if kroki:                                                      # Tripo's lumpy skin: Taubin (no shrinking), then its normals
            ms = pymeshlab.MeshSet(); ms.add_mesh(pymeshlab.Mesh(vertex_matrix=P, face_matrix=I.astype(np.int32)))
            ms.meshing_merge_close_vertices(threshold=pymeshlab.PercentageValue(.01))
            ms.apply_coord_taubin_smoothing(lambda_=.5, mu=-.53, stepsmoothnum=int(kroki))
            ms.compute_normal_per_vertex(weightmode="By Area")
            m = ms.current_mesh(); P, I, Nw = m.vertex_matrix().copy(), m.face_matrix().astype(np.int64), m.vertex_normal_matrix().copy()
            Nw /= np.linalg.norm(Nw, axis=1, keepdims=True) + 1e-12
        cel = cfg.get("budzet", {}).get(str(i), max(800, min(len(I) // 2, 8000)) if r not in ("guma",) else min(len(I), 12000))
        kol, met, ro = MAT[r]
        if r == "lakier" and cfg.get("kolor"): kol = tuple(cfg["kolor"])
        if str(i) in cfg.get("wypal", {}):                             # the full part's shading baked into a normal map
            if r == "lakier":
                for x0_, x1_, y0_, y1_ in cfg.get("splaszcz", []):     # Tripo's mirrored letters stand out of the back: pressed flat
                    P = P.copy(); sel = (P[:, 0] >= x0_) & (P[:, 0] <= x1_) & (P[:, 1] >= y0_) & (P[:, 1] <= y1_) & (P[:, 2] < -1.0)
                    xb = np.floor(P[:, 0] / .04).astype(int)
                    for b_ in np.unique(xb[sel]):
                        m_ = sel & (xb == b_); zm = np.median(P[m_, 2])
                        wyst = m_ & (P[:, 2] < zm) & (P[:, 2] > zm - .015); P[wyst, 2] = zm
            low, nmap = wypal(P, I, cfg["wypal"][str(i)], "/tmp/wypal_%d" % i)
            t = trimesh.Trimesh(low[0], low[3], vertex_normals=low[1], process=False)
            uv = low[2].copy(); uv[:, 1] = 1 - uv[:, 1]
            if r == "lakier" and cfg.get("malowanie"):
                res = cfg["malowanie"].get("res", 4096)                   # drawn at 4K, saved at 2K: edges smooth
                pos, nrm, msk = mapa_pozycji(low[0], low[1], low[2], low[3], res)
                pos[..., 1] -= lift                                      # the livery's heights as the model stood (before the lift)
                baza = malowanie(pos, nrm, msk, cfg).resize((res // 2, res // 2), Image.LANCZOS); baza.save("/tmp/wypal_%d/malowanie.png" % i)
                for x0_, x1_, y0_, y1_ in cfg["malowanie"].get("gladko", []):   # Tripo's mirrored letters pressed in: flat
                    nm_ = np.asarray(nmap).copy(); rs = nm_.shape[0] / res
                    sel = msk & (nrm[..., 2] < -.6) & (pos[..., 0] >= x0_) & (pos[..., 0] <= x1_) & (pos[..., 1] >= y0_) & (pos[..., 1] <= y1_)
                    ys_, xs_ = np.nonzero(sel); nm_[(ys_ * rs).astype(int), (xs_ * rs).astype(int)] = (128, 128, 255)
                    import scipy.ndimage as nd
                    m2 = np.zeros(nm_.shape[:2], bool); m2[(ys_ * rs).astype(int), (xs_ * rs).astype(int)] = True
                    m2 = nd.binary_dilation(m2, iterations=2); nm_[m2] = (128, 128, 255); nmap = Image.fromarray(nm_)
                t.visual = trimesh.visual.TextureVisuals(uv=uv, material=trimesh.visual.material.PBRMaterial(
                    baseColorTexture=baza, metallicFactor=met, roughnessFactor=ro, normalTexture=nmap))
            else:
                t.visual = trimesh.visual.TextureVisuals(uv=uv, material=trimesh.visual.material.PBRMaterial(
                    baseColorFactor=list(lin(kol)) + [1.0], metallicFactor=met, roughnessFactor=ro, normalTexture=nmap))
            sc.add_geometry(t, node_name="czesc_%02d_%s" % (i, r)); tri += len(low[3]); continue
        P2, I2 = uprosc(P, I, cel); tri += len(I2)
        sc.add_geometry(mesh(P2, I2, kol, met, ro, wzor=(P, Nw)), node_name="czesc_%02d_%s" % (i, r))
    # our wheels, each at its hub (its outer face flush with the body's side)
    styl, cale, szer, kolor = cfg.get("kola", ("stalowa", 13, .175, "srebrny"))
    Wb = body[:, 0].max() - body[:, 0].min()
    tex = "/home/claude/pv/klasyki_src/pojazdy_klasyki_01/_tekstury/"
    kmat = trimesh.visual.material.PBRMaterial(baseColorTexture=Image.open(tex + "kola_kolor.jpg").convert("RGB"),
                                              metallicRoughnessTexture=Image.open(tex + "kola_mr__lin.jpg").convert("RGB"),
                                              normalTexture=Image.open(tex + "kola_normal__lin.jpg").convert("RGB"), metallicFactor=1.0, roughnessFactor=1.0)
    for hz, hy, ra in (osie if not cfg.get("kola_z_modelu") else []):
        for sg in (1, -1):
            wp, wn, wu, wi = KO.kolo(R, szer, cale, styl, kolor)
            hx = sg * (Wb / 2 - cfg.get("wciecie", .03) - szer / 2)
            wp, wn, wu, wi = KO.zamontuj(wp, wn, wu, wi, hx, R, hz, sg < 0)
            wu = wu.copy(); wu[:, 1] = 1 - wu[:, 1]                    # (trimesh: v up)
            t = trimesh.Trimesh(wp, wi, vertex_normals=wn, process=False); t.visual = trimesh.visual.TextureVisuals(uv=wu, material=kmat)
            sc.add_geometry(t, node_name="kolo_%+.1f_%+d" % (hz, sg)); tri += len(wi)
    dodatki(sc, cfg)
    sc.export(out, include_normals=True)
    print("ok", out, "trójkątów", tri)


if __name__ == "__main__":
    main(*sys.argv[1:4])
