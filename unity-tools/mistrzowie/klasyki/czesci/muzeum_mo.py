#!/usr/bin/env python3
"""A museum scan made a militia car (owner 02.12.2026 20:31 "milicję z muzealnego, nakładając lakier, napis i koguta"):
the scan's paint found in its texture and repainted in the MO livery (blue, the white stripe at the handles, MILICJA on
the front doors) keeping the scan's own shading, its glass dark and glossy, a cabin fitted inside, the beacon on the roof,
the plates. python3 muzeum_mo.py SCAN_COMPOSED.glb CFG.json OUT.glb"""
import json
import sys

import cv2
import numpy as np
import trimesh
from PIL import Image

sys.path.insert(0, "/home/claude/pv/tools"); sys.dont_write_bytecode = True
import czesci_auto as C


def sasiedztwo(P, I):
    from scipy.sparse import coo_matrix
    key = np.round(P / 1e-5).astype(np.int64); _, w = np.unique(key, axis=0, return_inverse=True); w = w.ravel()
    nf = len(I); Fw = w[I]
    VF = coo_matrix((np.ones(nf * 3), (Fw.ravel(), np.repeat(np.arange(nf), 3))), shape=(w.max() + 1, nf)).tocsr()
    return (VF.T @ VF).tocsr()


def main(src, cfg_path, out):
    cfg = json.load(open(cfg_path))
    g = trimesh.load(src); m = list(g.geometry.values())[0]
    P = np.asarray(m.vertices, float); F = np.asarray(m.faces); N = np.asarray(m.vertex_normals, float)
    UV = np.asarray(m.visual.uv, float).copy(); UV[:, 1] = 1 - UV[:, 1]                      # image rows down
    mat = m.visual.material; base = np.asarray(mat.baseColorTexture.convert("RGBA")).astype(np.float32)
    H = base.shape[0]
    pos, nrm, msk = C.mapa_pozycji(P, N, UV, F, H)
    alfa = base[..., 3] / 255
    # ---- the paint: the scan's body colour (the doors' middle), every texel near it in Lab; its specks of rust and
    # chipped paint closed in
    lab = cv2.cvtColor(np.clip(base[..., :3], 0, 255).astype(np.uint8), cv2.COLOR_RGB2LAB).astype(np.float32)
    probka = msk & (np.abs(nrm[..., 0]) > .75) & (pos[..., 1] > .55) & (pos[..., 1] < .85) & (np.abs(pos[..., 2]) < 1.0)
    farba = np.median(lab[probka], 0)
    # (the scan's paint is beige on the sides, near white on the bonnet, with rust and primer specks: by its hue, not its
    # lightness - light and low in colour; the lamps' glass at the ends left out by where it faces)
    # the wheels (their tyres the dark texels low at the sides): each hub from them, a disc round it left alone
    ciem = msk & (lab[..., 0] < 55) & (np.abs(pos[..., 0]) > .55) & (pos[..., 1] < .55)
    kola = np.zeros(msk.shape, bool)
    for sg in (1, -1):
        q = pos[ciem & (pos[..., 2] * sg > .6)]
        if len(q) < 50: continue
        hz, hy = np.median(q[:, 2]), np.median(q[:, 1]); kola |= np.hypot(pos[..., 2] - hz, pos[..., 1] - hy) < cfg.get("kolo_r", .36)
        print("  koło %+d: z %.2f y %.2f" % (sg, hz, hy))
    ly0, ly1 = cfg.get("lampy_y", (.52, .78))
    konce = (np.abs(nrm[..., 2]) > .55) & (pos[..., 1] > ly0) & (pos[..., 1] < ly1) & (np.abs(pos[..., 2]) > 1.85)
    lak = (msk & (lab[..., 0] > cfg.get("prog_L", 55)) & ~konce & ~kola & (pos[..., 1] > .28)).astype(np.uint8)
    lak = cv2.morphologyEx(lak, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (25, 25)))
    lak = cv2.morphologyEx(lak, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7))).astype(bool) & msk & ~konce & ~kola
    print("lakier: %.0f%% tekseli auta, kolor skanu Lab %s" % (100 * lak.sum() / msk.sum(), farba.round(1)))
    # the scan's own light and shade on the paint (its dents, its creases), its specks smoothed away
    L = cv2.GaussianBlur(np.where(lak, lab[..., 0], farba[0]).astype(np.float32), (0, 0), 14); cien = np.clip(L / max(farba[0], 1), .72, 1.08)
    # ---- the livery, as on the Polonez (czesci_auto.malowanie): drawn on the texels' points
    liv = np.asarray(C.malowanie(pos, nrm, msk, cfg), np.float32)
    nowy = base.copy()
    nowy[..., :3][lak] = np.clip(liv[lak] * cien[lak][:, None], 0, 255)
    img = Image.fromarray(nowy.astype(np.uint8), "RGBA")
    mr = np.asarray(mat.metallicRoughnessTexture.convert("RGB")).copy()
    mr[lak, 1] = int(255 * cfg.get("polysk", .32)); mr[lak, 2] = 0
    # ---- the body (glass out: the texels' alpha) and the glass as its own dark glossy sheet
    a_f = alfa[np.clip((UV[F].mean(1)[:, 1] * H).astype(int), 0, H - 1), np.clip((UV[F].mean(1)[:, 0] * H).astype(int), 0, H - 1)]
    # the glass: low alpha in big connected pieces only (the bake's misses leave specks of it all over)
    from scipy.sparse.csgraph import connected_components
    kand = np.nonzero(a_f < .5)[0]; szk = np.zeros(len(F), bool)
    n_, lab_ = connected_components(C.sasiedztwo(P, F[kand]) if hasattr(C, "sasiedztwo") else sasiedztwo(P, F[kand]), directed=False)
    e1, e2 = P[F[kand, 1]] - P[F[kand, 0]], P[F[kand, 2]] - P[F[kand, 0]]; ar = np.linalg.norm(np.cross(e1, e2), axis=1) / 2
    for k in range(n_):
        if ar[lab_ == k].sum() >= .03:
            szk[kand[lab_ == k]] = True; q = P[F[kand[lab_ == k]]].reshape(-1, 3)
            print("  szyba %.2f m2: y %.2f-%.2f z %.2f-%.2f x %.2f" % (ar[lab_ == k].sum(), q[:, 1].min(), q[:, 1].max(), q[:, 2].min(), q[:, 2].max(), q[:, 0].mean()))
    sc = trimesh.Scene()
    uvt = np.asarray(m.visual.uv, float)
    body = trimesh.Trimesh(P, F[~szk], vertex_normals=N, process=False)
    body.visual = trimesh.visual.TextureVisuals(uv=uvt, material=trimesh.visual.material.PBRMaterial(
        baseColorTexture=img.convert("RGB"), metallicRoughnessTexture=Image.fromarray(mr), normalTexture=mat.normalTexture,
        metallicFactor=1.0, roughnessFactor=1.0))
    sc.add_geometry(body, node_name="nadwozie")
    gl = trimesh.Trimesh(P, F[szk], vertex_normals=N, process=False)
    gl.visual = trimesh.visual.TextureVisuals(material=trimesh.visual.material.PBRMaterial(
        baseColorFactor=list(C.lin(C.SZKLO_KOL)) + [C.SZKLO_A / 255], metallicFactor=0.0, roughnessFactor=.03, alphaMode="BLEND", doubleSided=True))
    sc.add_geometry(gl, node_name="szyby")
    print("szyby ze skanu: %d trójkątów" % szk.sum())
    # ---- the cabin (the scan saw none): the owner's Maluch's, fitted into this one's box
    if cfg.get("wnetrze_z"):
        wz = cfg["wnetrze_z"]; src2 = C.wczytaj(wz["plik"]); B = np.concatenate([c[0] for c in src2]); s2 = wz["dl"] / (B[:, 2].max() - B[:, 2].min())
        off2 = np.array([(B[:, 0].max() + B[:, 0].min()) / 2 * s2, B[:, 1].min() * s2, (B[:, 2].max() + B[:, 2].min()) / 2 * s2])
        ids = [int(k) for k in wz["czesci"]]; U = np.concatenate([src2[k][0] * s2 - off2 for k in ids]); ulo, uhi = U.min(0), U.max(0)
        tlo, thi = np.array(wz["box"][0]), np.array(wz["box"][1]); k_ = (thi - tlo) / (uhi - ulo)
        for k in ids:
            Pk, Ik, Nk = src2[k]; Pk = (Pk * s2 - off2 - ulo) * k_ + tlo
            if wz.get("y_max") and wz["czesci"][str(k)] == "wnetrze": Ik = Ik[Pk[Ik].mean(1)[:, 1] < wz["y_max"]]
            p2, i2 = C.uprosc(Pk, Ik, 12000 if wz["czesci"][str(k)] == "wnetrze" else 3000)
            kol, met, ro = C.MAT[wz["czesci"][str(k)]]
            sc.add_geometry(C.mesh(p2, i2, kol, met, ro, kat=40), node_name="wnetrze_%d" % k)
    # ---- the beacon on the roof's middle (the owner's, from his Polonez MO)
    if cfg.get("kogut"):
        kg = cfg["kogut"]; src3 = C.wczytaj(kg["plik"]); B = np.concatenate([c[0] for c in src3]); s3 = kg["dl"] / (B[:, 2].max() - B[:, 2].min())
        Pk, Ik, _ = src3[kg["czesc"]]; Pk = Pk * s3; c3 = (Pk.min(0) + Pk.max(0)) / 2
        dach = P[(np.abs(P[:, 0]) < .25)]; yt = dach[:, 1].max(); top = dach[dach[:, 1] > yt - .02]
        zc = float(np.median(top[:, 2])) + kg.get("dz", 0.0)
        Pk = Pk - [c3[0], Pk[:, 1].min(), c3[2]] + [0, yt - .005, zc]
        p2, i2 = C.uprosc(Pk, Ik, 3000); kol, met, ro = C.MAT["kogut"]
        sc.add_geometry(C.mesh(p2, i2, kol, met, ro, kat=40), node_name="kogut")
        print("kogut: dach %.3f m, z %.2f" % (yt, zc))
    C.dodatki(sc, cfg)
    sc.export(out, include_normals=True); print("ok", out)


if __name__ == "__main__":
    main(*sys.argv[1:4])
