#!/usr/bin/env python3
"""MIASTO MISTRZÓW - the owner's new car bodies for the salon's gallery (owner 30.11.2026 22:58-23:11: "150 000 trójkątów
… poniżej to się auta psują", "trzeba szyby chyba wymienić, są czarne. Koła trzeba dorobić i pomalować je. Ładny lakier …
I znaczek nasz dorobić", "Tylko odnowić je i koło dać").

His models are Tripo bodies WITHOUT wheels: one mesh of 150 000 triangles, one material, one 2K atlas (the paint, the
glass and the lamps painted into one picture), 1 unit long along z, front +z, the body's lowest point on y = 0. Their
metal map says "metal 0.96" for the paint and the glass: under the game's shader (no reflections of a room) a full metal
has no colour of its own - the windows and the paint come out black. This tool, per car:

  - his mesh at full detail (LOD0: every one of his points where it was, never simplified), scaled to the car's real
    length, its middle over the origin, the body's bottom on y = 0, front +z; only the triangles the panes' edges
    cross are split along them;
  - the four wheel arches measured from the mesh (a side depth map; the lower edge of the outer skin; a circle fitted to
    each arch): the axles' places, the track, the tyre's radius and width, the body's clearance - the game builds the
    wheels there from the rims made in code (BraxChampionsSalonAuto.KolaZKodu, BraxChampionsFelgiKod);
  - the glass (owner 1.12 00:02 "weź to zrób normalnie. Przednia szyba musi być jasna"; 01:25 "Te szyby nie są
    przeźroczyste? Perfekcyjnie to wykonaj bo oszpecimy salon"): the body drawn flat from its own texels (both sides,
    top, front, rear), the windows marked on those pictures; the panes are then CUT OUT of the body along those
    outlines and become real see-through glass (their own nodes and materials, the windscreen the clearest), a black
    seal round each in the atlas;
  - the cabin: his bodies are hollow skins, so behind the glass the body's own inner side is lined dark (a copy of the
    skin turned inwards), flat dark panels close the hollow nose / tail and make a deck under a fastback's rear glass;
    the seats, the steering wheel and the dash are HIS (the GT6's): auta_tripo_wnetrze.mjs puts them in;
  - the lacquer (owner 1.12 00:04 "Pomalowane lakier perfekcyjnie"): one clean colour over everything that is not black
    trim, a lamp or glass (Tripo's baked studio lights go), the panel gaps kept, no relief under it; the normals counted
    anew on the welded mesh and smoothed (the atlas's seams crumpled the shading) - the mesh itself untouched;
  - the badge's place: the nose's point on the car's middle line with its normal (the game puts the BRAXHORN cap
    there: his picture, from his pack);
  - <key>.json: every number above, real metres from the body's middle (pasted into BraxChampionsSalonAuto.Auta).

    python3 auta_tripo.py SRC.glb OUT_DIR KEY "NAME" LENGTH_M [--profile FILE] [--tyre M] [--debug]

A car's profile (auta_tripo_profile/<key>.json): where its windows are on the flat views, its lacquer's colour, its
cabin's ends and panels ("kabina", metres of the finished car), where the interior goes ("wnetrze").
--debug writes the views with the windows marked and the repainted body flat (look at them before the game).

Never starts Unity, a build or a workflow. Then: auta_tripo_wnetrze.mjs (the interior), auta_tripo_lod.mjs (the far
LOD), przygotuj_auta_salonu.py (the encrypted pack)."""
import argparse
import io
import json
import struct
import sys
from pathlib import Path

sys.dont_write_bytecode = True
import numpy as np                                               # noqa: E402
from PIL import Image, ImageDraw                                 # noqa: E402

GLB_MAGIC, CH_JSON, CH_BIN = 0x46546C67, 0x4E4F534A, 0x004E4942
METAL = .33            # the atlas's metal x this, outside the lacquer (a full metal has no colour without reflections)
PAINT_ROUGH, PAINT_METAL = .34, .35
# the panes are real glass (owner 1.12 01:25 "Te szyby nie są przeźroczyste? Perfekcyjnie to wykonaj bo oszpecimy salon"):
# cut out of the body along the seals, their own see-through materials - his own cars' (the GT6's clear windscreen,
# the red coupé BX 10013's laminated glass); the windscreen the clearest (1.12 00:02 "Przednia szyba musi być jasna")
GLASS_FRONT = dict(name="Szkło | przednie, jasne", kolor=(.356, .497, .552, .08), rough=.035, metal=0., blend=True, dwustronny=True)
GLASS_SIDE = dict(name="Szkło | laminowane", kolor=(.17, .24, .26, .135), rough=.065, metal=.15, blend=True, dwustronny=True)
LINING = dict(name="Kabina | antracyt, podsufitka i boczki", kolor=(.034, .036, .04, 1.), rough=.78, metal=0., blend=False, dwustronny=False)
BULKHEAD = dict(name="Kabina | antracyt, grodzie", kolor=(.03, .032, .035, 1.), rough=.8, metal=0., blend=False, dwustronny=True)
LINING_IN = .006       # the cabin's lining: this far inside the body's skin (metres)
SEAL_PX = 3.0          # the black seal round a pane, pixels of the flat view (about 1.6 cm)
LINE_KEEP = .8         # a panel gap on the new lacquer: how dark it stays
WIDOK_R = 900          # the flat views: pixels per car length (the profiles' rects and outlines are in these pixels)
# the flat views: horizontal axis, vertical axis, the depth's axis and sign (x right, y up, z forward)
WIDOKI = {"bokP": (2, 1, 0, 1), "bokL": (2, 1, 0, -1), "gora": (0, 2, 1, 1), "przod": (0, 1, 2, 1), "tyl": (0, 1, 2, -1)}
PROFILE = Path(__file__).resolve().parent / "auta_tripo_profile"
TYRE_GAP = .96         # the tyre's radius / the arch's
WHEEL_DROP = .006      # the wheel's centre below the arch's (of the car's length): the suspension's travel shows at the top
FACE_IN = .006         # the tyre's outer face inside the arch's lip (of the car's length)


def czytaj(path):
    d = Path(path).read_bytes()
    if struct.unpack_from("<I", d, 0)[0] != GLB_MAGIC:
        raise SystemExit("AUTA_TRIPO: not a .glb: %s" % path)
    n = struct.unpack_from("<I", d, 12)[0]
    js = json.loads(d[20:20 + n]); b0 = 20 + n + 8

    def acc(i):
        a = js["accessors"][i]; bv = js["bufferViews"][a["bufferView"]]
        o = b0 + bv.get("byteOffset", 0) + a.get("byteOffset", 0)
        dt = {5126: "<f4", 5125: "<u4", 5123: "<u2", 5121: "u1"}[a["componentType"]]; k = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[a["type"]]
        st = bv.get("byteStride") or np.dtype(dt).itemsize * k
        return np.array(np.ndarray((a["count"], k), dt, d, o, (st, np.dtype(dt).itemsize)))

    if len(js["meshes"]) != 1 or len(js["meshes"][0]["primitives"]) != 1:
        raise SystemExit("AUTA_TRIPO: one mesh with one primitive wanted (a Tripo body): %s" % path)
    p = js["meshes"][0]["primitives"][0]
    mat = js["materials"][p["material"]]; pbr = mat["pbrMetallicRoughness"]

    def obraz(info):
        img = js["images"][js["textures"][info["index"]]["source"]]; bv = js["bufferViews"][img["bufferView"]]
        o = b0 + bv.get("byteOffset", 0)
        return Image.open(io.BytesIO(d[o:o + bv["byteLength"]])).convert("RGB")

    return dict(P=acc(p["attributes"]["POSITION"]).astype(np.float64), N=acc(p["attributes"]["NORMAL"]).astype(np.float64),
                UV=acc(p["attributes"]["TEXCOORD_0"]).astype(np.float64), I=acc(p["indices"]).reshape(-1, 3).astype(np.int64),
                base=obraz(pbr["baseColorTexture"]), rm=obraz(pbr["metallicRoughnessTexture"]), normal=obraz(mat["normalTexture"]))


def okrag(z, y):
    A = np.c_[2 * z, 2 * y, np.ones(len(z))]
    c, *_ = np.linalg.lstsq(A, z * z + y * y, rcond=None)
    return float(c[0]), float(c[1]), float(np.sqrt(c[2] + c[0] ** 2 + c[1] ** 2))


def nadkola(P, strona, cell=.004, dbg=None):
    """the two arches of one side (x * strona > 0), unit length: [(z, y, r, lip x)] rear first"""
    m = P[:, 0] * strona > .02
    z, y, x = P[m, 2], P[m, 1], P[m, 0] * strona
    H = P[:, 1].max(); nz, ny = int(1 / cell) + 1, int(H / cell) + 1
    iz = np.clip(((z + .5) / cell).astype(int), 0, nz - 1); iy = np.clip((y / cell).astype(int), 0, ny - 1)
    gl = np.zeros((ny, nz)); np.maximum.at(gl, (iy, iz), x)
    pad = np.pad(gl, 1); nb = np.max([pad[1 + a:1 + a + ny, 1 + b:1 + b + nz] for a in (-1, 0, 1) for b in (-1, 0, 1)], axis=0)
    gl = np.where(gl > 0, gl, nb)                             # a cell without a vertex: its neighbours'
    skora = gl.max(axis=0)
    dol = np.full(nz, np.nan)                                 # the outer skin's lower edge per column
    for c in range(nz):
        if skora[c] < .05:
            continue
        col = np.where(gl[:int(.75 * ny), c] >= skora[c] - .022)[0]
        if len(col):
            dol[c] = col.min() * cell
    zc = np.arange(nz) * cell - .5
    baza = np.nanmedian(dol)
    wynik = []
    for lo, hi in ((-.47, -.12), (.12, .47)):
        sel = (zc > lo) & (zc < hi) & ~np.isnan(dol)
        zz, ll = zc[sel], dol[sel]
        # the arch: the highest stretch of the edge (the tallest column of a run at least 8 cm of a 4.5 m car long)
        garb = ll > baza + .35 * (ll.max() - baza)
        najl = None
        k = 0
        while k < len(zz):
            if not garb[k]:
                k += 1; continue
            e = k
            while e + 1 < len(zz) and garb[e + 1] and zz[e + 1] - zz[e] < 3 * cell:
                e += 1
            if zz[e] - zz[k] > .09 and (najl is None or ll[k:e + 1].max() > ll[najl[0]:najl[1] + 1].max()):
                najl = (k, e)
            k = e + 1
        if najl is None:
            wynik.append(None); continue
        a, e = najl
        cz, cy, r = okrag(zz[a:e + 1], ll[a:e + 1])
        if not (.05 < r < .11 and -.02 < cy < .12):
            wynik.append(None); continue
        # the lip: the skin's x just over the arch's top
        ic = int(round((cz + .5) / cell)); it = min(ny - 1, int((cy + r) / cell) + 3)
        wynik.append((cz, cy, r, float(gl[it:it + 4, max(0, ic - 6):ic + 7].max())))
    if dbg:
        im = Image.fromarray((np.flipud(gl) / gl.max() * 255).astype(np.uint8)).convert("RGB").resize((nz * 4, ny * 4), Image.NEAREST)
        dr = ImageDraw.Draw(im)
        for a in wynik:
            if a:
                X, Y, R = (a[0] + .5) / cell * 4, (ny - a[1] / cell) * 4, a[2] / cell * 4
                dr.ellipse((X - R, Y - R, X + R, Y + R), outline=(255, 0, 0), width=2)
        im.save(dbg)
    return wynik


def kola(P, dbg=None):
    """both sides joined (a side's failed fit takes the other's): rear and front (z, y, r, x)"""
    a = nadkola(P, 1, dbg=dbg and str(dbg) + "_plusx.png"); b = nadkola(P, -1, dbg=dbg and str(dbg) + "_minusx.png")
    osie = []
    for i, nazwa in enumerate(("tył", "przód")):
        dobre = [v for v in (a[i], b[i]) if v]
        if not dobre:
            raise SystemExit("AUTA_TRIPO: no arch found (%s) - give the wheels by hand" % nazwa)
        osie.append(tuple(float(np.mean([v[k] for v in dobre])) for k in range(4)))
    return osie


# ---------------------------------------------------------------------------------------------------------------------
# the glass and the lacquer (owner 1.12 00:02 on the second glass: "przecież to są czarne … weź to zrób normalnie. Przednia
# szyba musi być jasna"; 00:04 "Pomalowane lakier perfekcyjnie … No nie możemy wiochy robić")
#
# The first two tries chose the glass per TRIANGLE by its colour in the atlas: the panes' edges followed the triangles
# (torn), a grey highlight on the paint counted as glass (a blue stain on the roof), a dark reflection in a pane did not
# (holes). Now the car is drawn FLAT from its own texels - both sides, the top, the front, the rear - and the windows are
# marked on those pictures (the grey panes between the black seals; a grey car: outlines drawn by hand, in the profile),
# smoothed there, and carried back: every texel reads the pictures it faces. A black seal runs round every pane.
# ---------------------------------------------------------------------------------------------------------------------
def sstep(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def mapy(car):
    """for every texel of the atlas: its triangle, its place on the body and its normal (unit length model)"""
    P, N, UV, I = car["P"], car["N"], car["UV"], car["I"]
    S = np.asarray(car["base"]).shape[0]
    im = Image.new("I", (S, S), -1); dr = ImageDraw.Draw(im)
    px = UV * S
    for t in range(len(I)):
        dr.polygon([(float(px[i, 0]), float(px[i, 1])) for i in I[t]], fill=t, outline=t)
    tid = np.asarray(im).astype(np.int64)
    ys, xs = np.where(tid >= 0); t = tid[ys, xs]
    a, b, c = px[I[t, 0]], px[I[t, 1]], px[I[t, 2]]
    q = np.stack([xs + .5, ys + .5], 1)
    v0, v1, v2 = b - a, c - a, q - a
    d00 = (v0 * v0).sum(1); d01 = (v0 * v1).sum(1); d11 = (v1 * v1).sum(1); d20 = (v2 * v0).sum(1); d21 = (v2 * v1).sum(1)
    den = d00 * d11 - d01 * d01; den[np.abs(den) < 1e-12] = 1e-12
    v = np.clip((d11 * d20 - d01 * d21) / den, 0, 1); w = np.clip((d00 * d21 - d01 * d20) / den, 0, 1)
    s = np.maximum(v + w, 1.0); v /= s; w /= s; u = 1 - v - w
    pos = np.zeros((S, S, 3), np.float32); nor = np.zeros((S, S, 3), np.float32)
    pos[ys, xs] = P[I[t, 0]] * u[:, None] + P[I[t, 1]] * v[:, None] + P[I[t, 2]] * w[:, None]
    nn = N[I[t, 0]] * u[:, None] + N[I[t, 1]] * v[:, None] + N[I[t, 2]] * w[:, None]
    nor[ys, xs] = nn / (np.linalg.norm(nn, axis=1, keepdims=True) + 1e-9)
    return dict(tid=tid, pos=pos, nor=nor, lo=P.min(0), hi=P.max(0))


def widok(m, w):
    """a flat view of the body: per texel its pixel, whether the view sees it (nearest to the eye, facing it), how squarely"""
    from scipy import ndimage as ndi
    h, vax, dax, sd = WIDOKI[w]
    lo, hi, pos = m["lo"], m["hi"], m["pos"]
    u = ((pos[..., h] - lo[h]) * WIDOK_R).astype(np.int32) + 8
    v = ((hi[vax] - pos[..., vax]) * WIDOK_R).astype(np.int32) + 8
    ksztalt = (int((hi[vax] - lo[vax]) * WIDOK_R) + 17, int((hi[h] - lo[h]) * WIDOK_R) + 17)
    dep = pos[..., dax] * sd; face = m["nor"][..., dax] * sd
    ok = (m["tid"] >= 0) & (face > .05)
    zb = np.full(ksztalt, -9., np.float32); np.maximum.at(zb, (v[ok], u[ok]), dep[ok])
    zb = ndi.maximum_filter(zb, 3)
    return dict(u=u, v=v, vis=ok & (dep > zb[v, u] - .012), zb=zb, face=face, shape=ksztalt, osie=(h, vax))


def splat(V, kolor):
    """the view's picture from an atlas image (S, S, k); the gaps between texels taken from their neighbours"""
    Hh, W = V["shape"]; vis, u, v = V["vis"], V["u"], V["v"]
    k = kolor.shape[2]; img = np.zeros((Hh, W, k), np.float32); cnt = np.zeros((Hh, W), np.float32)
    for i in range(k):
        np.add.at(img[..., i], (v[vis], u[vis]), kolor[..., i][vis])
    np.add.at(cnt, (v[vis], u[vis]), 1)
    pusty = cnt == 0; img /= np.maximum(cnt, 1)[..., None]
    for _ in range(3):
        if not pusty.any():
            break
        acc = np.zeros_like(img); n = np.zeros_like(cnt)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            acc += np.roll(img * (~pusty)[..., None], (dy, dx), (0, 1)); n += np.roll(~pusty, (dy, dx), (0, 1))
        f = pusty & (n > 0); img[f] = acc[f] / n[f][:, None]; pusty = pusty & ~f
    return img, ~pusty


def maski(m, base, prof, dbg=None):
    """per view: the windscreen, the other panes, black trim (a pillar between two panes) - marked on the flat picture.
    A window of the profile: "rect" or "poly" (pixels of the view), the pane's colour there ("sat" at most, "val" between;
    "all": the outline itself), "close" / "smooth" (the outline evened), "depth" (only what lies that deep in the view),
    "front" (the windscreen; else by the pane's own normal), "kind": "black"."""
    from scipy import ndimage as ndi
    out = {}
    for w in WIDOKI:
        cfg = prof.get(w) or {}
        V = widok(m, w); img, ok = splat(V, base); nz, _ = splat(V, m["nor"][..., 2:3])
        mx, mn = img.max(2), img.min(2); sat = (mx - mn) / (mx + 1e-6)
        Hh, W = mx.shape
        front = np.zeros((Hh, W), bool); inne = np.zeros((Hh, W), bool); czarne = np.zeros((Hh, W), bool)
        for z in cfg.get("okna", []):
            strefa = np.zeros((Hh, W), bool)
            if "poly" in z:
                pi = Image.new("L", (W, Hh), 0); ImageDraw.Draw(pi).polygon([tuple(p) for p in z["poly"]], fill=255); strefa = np.asarray(pi) > 0
            else:
                x0, y0, x1, y1 = z.get("rect", [0, 0, W, Hh]); strefa[y0:y1, x0:x1] = True
            if "depth" in z:
                strefa &= (V["zb"] > z["depth"][0]) & (V["zb"] < z["depth"][1])
            if z.get("all"):
                cand = strefa & ok
            else:
                v0, v1 = z.get("val", prof.get("val", [.2, .8]))
                cand = strefa & ok & (sat < z.get("sat", prof.get("sat", .2))) & (mx > v0) & (mx < v1)
                cand = ndi.binary_opening(cand, iterations=1)
            lab, n = ndi.label(cand)
            if n == 0:
                continue
            ar = ndi.sum(cand, lab, range(1, n + 1))
            keep = [int(np.argmax(ar)) + 1] if z.get("all") else [i + 1 for i, a in enumerate(ar) if a >= z.get("min", 250)]
            for kid in keep:
                g = lab == kid
                if z.get("close", 3) > 0:
                    g = ndi.binary_closing(g, iterations=z.get("close", 3))
                g = ndi.binary_fill_holes(g) & strefa
                g = ndi.gaussian_filter(g.astype(np.float32), z.get("smooth", 1.6)) > .5
                if not g.any():
                    continue
                if z.get("kind") == "black":
                    czarne |= g
                elif z["front"] if "front" in z else float(nz[..., 0][g].mean()) > .25:
                    front |= g
                else:
                    inne |= g
        inne &= ~front; czarne &= ~(front | inne)
        out[w] = (front, inne, czarne, V)
        if dbg:
            o = img.copy(); o[~ok] = (.25, .25, .25)
            for maska, kol in ((czarne, (.1, .3, 1)), (inne, (1, .15, .15)), (front, (.15, 1, .15))):
                o[maska] = o[maska] * .45 + np.array(kol) * .55
            a = front | inne; o[a & ~ndi.binary_erosion(a)] = (1, 1, 0)
            Image.fromarray((o * 255).astype(np.uint8)).save("%s_okna_%s.png" % (dbg, w))
    return out


def na_atlas(m, mk):
    """per texel: glass, windscreen, seal, black trim (0..1) - the views blended by how squarely the texel faces each of
    them, the masks read between the pixels (a smooth edge, not a stair of texels); a texel no view sees (under another
    layer, a sliver on an island's edge) takes its nearest seen neighbour's"""
    from scipy import ndimage as ndi
    S = m["tid"].shape[0]
    acc = np.zeros((4, S, S), np.float32); sw = np.zeros((S, S), np.float32)
    lo, hi, pos = m["lo"], m["hi"], m["pos"]
    for w, (front, inne, czarne, V) in mk.items():
        h, vax = V["osie"]
        a = (front | inne).astype(np.float32)
        odl = ndi.distance_transform_edt(a < .5)
        warstwy = [ndi.gaussian_filter(a, .8), ndi.gaussian_filter(front.astype(np.float32), .8),
                   ndi.gaussian_filter((np.clip(SEAL_PX + .5 - odl, 0, 1) * (a < .5)).astype(np.float32), .6),
                   ndi.gaussian_filter(czarne.astype(np.float32), .8)]
        vis = V["vis"]; wt = np.clip(V["face"][vis], 0, 1) ** 6
        uf = (pos[..., h][vis] - lo[h]) * WIDOK_R + 7.5; vf = (hi[vax] - pos[..., vax][vis]) * WIDOK_R + 7.5
        for k, warstwa in enumerate(warstwy):
            acc[k][vis] += ndi.map_coordinates(warstwa, [vf, uf], order=1, mode="nearest") * wt
        sw[vis] += wt
    widziane = sw > 1e-6
    acc /= np.maximum(sw, 1e-6)
    odl, idx = ndi.distance_transform_edt(~widziane, return_indices=True)
    blisko = (~widziane) & (odl <= 4)
    for a in acc:
        a[blisko] = a[idx[0], idx[1]][blisko]
    return acc[0], acc[1], acc[2], acc[3]


def gladkie_normalne(P, I, iters=22, kat=35., twarde=40., szklo=None, iters_szklo=60):
    """the normals counted anew on the WELDED mesh and smoothed. (His atlas is cut into hundreds of islands: the vertices
    are split along every seam and each island was shaded on its own - with one clean colour the lacquer looked crumpled.)
    Two neighbours average only if their first normals stood within an angle (a panel's waviness goes; across an edge of
    about a right angle nothing is mixed: the panel stays flat right up to it); a split vertex whose own faces stand far
    from the smoothed normal keeps its own (a hard edge stays hard). szklo: a pane's vertices - one calm surface, smoothed much more,
    inside the pane only. The mesh itself (positions, triangles) is not touched."""
    q = np.round(P * 20000).astype(np.int64)
    _, wid = np.unique(q, axis=0, return_inverse=True); wid = wid.ravel(); nw = int(wid.max()) + 1
    W = wid[I]
    fn = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]])

    def zbierz(idx, vec, n):
        return np.stack([np.bincount(idx, weights=vec[:, k], minlength=n) for k in range(3)], 1)

    def norm(a):
        return a / (np.linalg.norm(a, axis=1, keepdims=True) + 1e-12)
    vn = norm(sum(zbierz(W[:, k], fn, nw) for k in range(3)))
    e = np.concatenate([W[:, [0, 1]], W[:, [1, 2]], W[:, [2, 0]]]); e.sort(1); e = np.unique(e, axis=0); a, b = e[:, 0], e[:, 1]
    ok = (vn[a] * vn[b]).sum(1) > np.cos(np.radians(kat))
    ap, bp = a[ok], b[ok]
    for _ in range(iters):
        vn = norm(vn + zbierz(ap, vn[bp], nw) + zbierz(bp, vn[ap], nw))
    if szklo is not None:
        gw = np.bincount(wid, weights=szklo.astype(float), minlength=nw) > 0
        ok = gw[a] & gw[b]; ag, bg = a[ok], b[ok]
        for _ in range(iters_szklo):
            vn = norm(vn + zbierz(ag, vn[bg], nw) + zbierz(bg, vn[ag], nw))
    ref = norm(sum(zbierz(I[:, k], fn, len(P)) for k in range(3)))
    out = vn[wid]; hard = (out * ref).sum(1) < np.cos(np.radians(twarde)); out[hard] = ref[hard]
    return out.astype(np.float32)


def odcien(rgb):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]; mx = rgb.max(-1); d = mx - rgb.min(-1) + 1e-6
    return np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60


def odnow(car, prof, dbg=None):
    """the three maps and the normals: light glass with a seal round it, the lacquer one clean colour"""
    from scipy import ndimage as ndi
    P, UV, I = car["P"], car["UV"], car["I"]
    base = np.asarray(car["base"]).astype(np.float32) / 255; rm = np.asarray(car["rm"]).astype(np.float32) / 255
    nor = np.asarray(car["normal"]).astype(np.float32) / 255
    m = mapy(car); pos = m["pos"]
    mk = maski(m, base, prof, dbg=dbg)
    g, fr, sl, cz = na_atlas(m, mk)
    mx, mn = base.max(2), base.min(2); sat = (mx - mn) / (mx + 1e-6); val = mx
    # ---- the lacquer: everything that is not black trim, a lamp, the glass - one colour. (Tripo bakes its studio's
    # lights into the paint: white patches, dark sides. They are not the car's: the game's own light does that.)
    tyl, przod = kola(P)
    konce = (pos[..., 2] > przod[0] + 1.05 * przod[2]) | (pos[..., 2] < tyl[0] - 1.05 * tyl[2])      # the lamps live at the ends
    d0, d1 = prof.get("dark", [.05, .12])
    if prof.get("grey"):
        w_ = sstep(val, d0, d1) * (sat < .25) * (1 - konce * sstep(val, .55, .7))
        farba = np.array(prof.get("colour", [.52, .54, .57]))
    else:
        hh = odcien(base); sel = (sat > .35) & (val > .15)
        h0 = float(np.degrees(np.arctan2(np.sin(np.radians(hh[sel])).mean(), np.cos(np.radians(hh[sel])).mean())) % 360)
        dh = np.abs((hh - h0 + 180) % 360 - 180)
        wcol = sstep(sat, .14, .28) * (dh < 50)                                   # the paint's own hue, lit or in shade
        whi = sstep(val, .42, .6) * (sat < .3) * (1 - konce)                      # a baked white highlight on it
        w_ = sstep(val, d0, d1) * np.maximum(wcol, whi)
        farba = np.array(prof["colour"]) if prof.get("colour") else np.median(base[(wcol > .9) & (val > np.percentile(val[wcol > .9], 60))], axis=0)
    w_ = ndi.gaussian_filter(w_.astype(np.float32), .6)
    # the panel gaps, the handles' outlines: thin lines much darker than what lies round them stay dark on the new lacquer
    used = m["tid"] >= 0
    idx = ndi.distance_transform_edt(~used, return_distances=False, return_indices=True)
    valf = val[idx[0], idx[1]]
    med = ndi.median_filter(valf, size=11)
    linia = (1 - sstep(valf / (med + .02), .5, .85)) * sstep(med, .08, .16)
    p_ = (w_ * (1 - g) * (1 - sl) * (1 - cz))[..., None]
    base2 = base * (1 - p_) + farba[None, None, :] * (1 - LINE_KEEP * linia[..., None]) * p_
    # ---- the seal and the black trim, then the glass: light, lighter upwards; the windscreen the lightest
    G = g[..., None]; SL = np.maximum(sl, cz * (1 - sl))[..., None] * (1 - G); polysk = cz * (1 - sl) * (1 - g)
    # (the panes are cut out of the mesh and drawn as glass: in the atlas their place is the seal's black, so no light
    # rim shows wherever the cut and the texel edge differ by a hair)
    base2 = base2 * (1 - SL) + np.array([.02, .02, .022]) * SL
    base2 = base2 * (1 - G) + np.array([.02, .02, .022]) * G
    rough = np.maximum(rm[..., 1] * (1 - p_[..., 0]) + prof.get("paint_rough", PAINT_ROUGH) * p_[..., 0], .12)
    metal = rm[..., 2] * METAL * (1 - p_[..., 0]) + prof.get("paint_metal", PAINT_METAL) * p_[..., 0]
    rough = rough * (1 - SL[..., 0]) + (.5 - .06 * polysk) * SL[..., 0]; metal = metal * (1 - SL[..., 0])
    rough = rough * (1 - g) + .5 * g
    metal = metal * (1 - g)
    plaski = np.maximum(np.maximum(p_, G), SL)                                    # no baked relief under a clean coat
    nor2 = nor * (1 - plaski) + np.array([.5, .5, 1.0]) * plaski
    rm2 = np.stack([np.ones_like(rough), rough, metal], axis=2)
    # the gutter round every island takes the island's edge (else the old dark glass shows as cracks on the seams)
    base2, rm2, nor2 = base2[idx[0], idx[1]], rm2[idx[0], idx[1]], nor2[idx[0], idx[1]]
    S = g.shape[0]
    gv = g[np.clip((UV[:, 1] * S).astype(int), 0, S - 1), np.clip((UV[:, 0] * S).astype(int), 0, S - 1)] > .5
    N2 = gladkie_normalne(P, I, prof.get("smooth_normals", 22), prof.get("smooth_angle", 35.), szklo=gv)
    if dbg:
        obr = {}
        for w in WIDOKI:
            img, ok = splat(mk[w][3], base2.astype(np.float32)); img[~ok] = (.3, .3, .3)
            obr[w] = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8))
        a, l_, gg, p, t = obr["bokP"], obr["bokL"], obr["gora"].rotate(90, expand=True), obr["przod"], obr["tyl"]
        ark = Image.new("RGB", (max(a.width, p.width + t.width + 10), a.height * 2 + gg.height + p.height + 30), (60, 60, 60))
        for im, xy in ((a, (0, 0)), (l_, (0, a.height + 10)), (gg, (0, 2 * a.height + 20)), (p, (0, 2 * a.height + gg.height + 30)), (t, (p.width + 10, 2 * a.height + gg.height + 30))):
            ark.paste(im, xy)
        ark.save("%s_wynik.png" % dbg)

    def jpg(a, q=93):
        o = io.BytesIO(); Image.fromarray(np.clip(a * 255 + .5, 0, 255).astype(np.uint8)).save(o, "JPEG", quality=q, optimize=True); return o.getvalue()
    stat = dict(szklo=round(float(g.mean()), 4), przednia=round(float((g * fr).mean()), 4), lakier=round(float(p_.mean()), 4),
                kolor=[round(float(v), 3) for v in farba])
    return jpg(base2), jpg(rm2), jpg(nor2), N2, stat, mk


def pole_szkla(P, N, I, mk, lo, hi):
    """per vertex: how deep inside a pane it lies (pixels of the flat view, + inside) and whether that pane is the
    windscreen - read from the views the vertex faces, the same for every copy of a welded vertex. A point no view
    sees (the flank of a wiper, a step in a window's frame) takes its neighbours' value - else it stayed a sliver of
    body in the middle of the glass."""
    from scipy import ndimage as ndi
    acc = np.zeros(len(P)); accf = np.zeros(len(P)); sw = np.zeros(len(P))
    for w, (front, inne, czarne, V) in mk.items():
        h, vax, dax, sd = WIDOKI[w]
        a = front | inne
        pole = ndi.distance_transform_edt(a) - ndi.distance_transform_edt(~a)
        pole = np.where(pole > 0, pole - .5, pole + .5)
        pole = np.clip(pole, -6., 6.)                          # (a view far from any pane must not outvote the view the point faces)
        uf = (P[:, h] - lo[h]) * WIDOK_R + 7.5; vf = (hi[vax] - P[:, vax]) * WIDOK_R + 7.5
        ui = np.clip(uf.round().astype(int), 0, a.shape[1] - 1); vi = np.clip(vf.round().astype(int), 0, a.shape[0] - 1)
        face = N[:, dax] * sd
        vis = (face > .05) & (P[:, dax] * sd > V["zb"][vi, ui] - .012)
        wt = np.clip(face[vis], 0, 1) ** 6
        acc[vis] += ndi.map_coordinates(pole, [vf[vis], uf[vis]], order=1, mode="nearest") * wt
        accf[vis] += ndi.map_coordinates(ndi.gaussian_filter(front.astype(np.float32), .8), [vf[vis], uf[vis]], order=1, mode="nearest") * wt
        sw[vis] += wt
    q = np.round(P * 20000).astype(np.int64)
    _, wid = np.unique(q, axis=0, return_inverse=True); wid = wid.ravel(); n = int(wid.max()) + 1
    wiem = sw > 1e-6
    ile = np.bincount(wid, weights=wiem.astype(float), minlength=n)
    s = np.bincount(wid, weights=np.where(wiem, acc / np.maximum(sw, 1e-6), 0.), minlength=n) / np.maximum(ile, 1)
    f = np.bincount(wid, weights=np.where(wiem, accf / np.maximum(sw, 1e-6), 0.), minlength=n) / np.maximum(ile, 1)
    znane = ile > 0
    W = wid[I]; e = np.concatenate([W[:, [0, 1]], W[:, [1, 2]], W[:, [2, 0]]]); e = np.concatenate([e, e[:, ::-1]])
    for _ in range(12):                                        # the unseen points: from their seen neighbours, ring by ring
        if znane.all():
            break
        ok = znane[e[:, 1]] & ~znane[e[:, 0]]
        if not ok.any():
            break
        lz = np.bincount(e[ok, 0], minlength=n)
        ns = np.bincount(e[ok, 0], weights=s[e[ok, 1]], minlength=n); nf = np.bincount(e[ok, 0], weights=f[e[ok, 1]], minlength=n)
        nowe = lz > 0
        s[nowe] = ns[nowe] / lz[nowe]; f[nowe] = nf[nowe] / lz[nowe]; znane = znane | nowe
    s[~znane] = -99.
    # a thin ridge inside a pane (a wiper, the bar between a door's glass and its quarter glass, a step in a frame) is
    # read as body by some view and stayed a dashed dark thread across the glass: the glass closed over anything
    # narrower than two rings of points (pillars are four times that), and over small islands of body inside it
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    szk = s > 0
    szer = szk.copy(); szer[e[szk[e[:, 1]], 0]] = True                                   # one ring wider
    zw = szer.copy(); zw[e[~szer[e[:, 1]], 0]] = False                                   # one ring back
    nowe = zw & ~szk
    cialo = ~zw
    m = cialo[e[:, 0]] & cialo[e[:, 1]]
    _, lab = connected_components(coo_matrix((np.ones(int(m.sum())), (e[m, 0], e[m, 1])), shape=(n, n)), directed=False)
    wielkosc = np.bincount(lab, minlength=int(lab.max()) + 1)
    przy_szkle = np.zeros(int(lab.max()) + 1, bool); przy_szkle[lab[e[cialo[e[:, 0]] & zw[e[:, 1]], 0]]] = True
    nowe |= cialo & (wielkosc[lab] < 150) & przy_szkle[lab]                              # a small island of body in the glass
    s[nowe] = .5
    return s[wid], f[wid]


def tnij(P, N, UV, I, s):
    """the mesh cut along s = 0: the triangles the line crosses are split there (new points on their edges).
    -> P, N, UV (his points first, unchanged, the new ones after them), the triangles outside, the triangles inside"""
    s = np.where(np.abs(s) < 1e-3, -1e-3, s)
    ins = s[I] > 0; k = ins.sum(1)
    poza = [I[k == 0]]; w_srodku = [I[k == 3]]
    mieszane = I[(k == 1) | (k == 2)]
    nP, nN, nUV = [P], [N], [UV]; n0 = len(P)
    for rot in range(3):
        t = mieszane[:, [rot, (rot + 1) % 3, (rot + 2) % 3]]
        sel = ((s[t[:, 0]] > 0) != (s[t[:, 1]] > 0)) & ((s[t[:, 0]] > 0) != (s[t[:, 2]] > 0))      # the lone corner first
        A, B, C = t[sel].T
        if not len(A):
            continue
        tab = (s[A] / (s[A] - s[B]))[:, None]; tac = (s[A] / (s[A] - s[C]))[:, None]
        for src, dst in ((P, nP), (N, nN), (UV, nUV)):
            dst.append(src[A] + (src[B] - src[A]) * tab); dst.append(src[A] + (src[C] - src[A]) * tac)
        iab = n0 + np.arange(len(A)); iac = iab + len(A); n0 += 2 * len(A)
        rog = np.stack([A, iab, iac], 1); reszta = np.concatenate([np.stack([iab, B, C], 1), np.stack([iab, C, iac], 1)])
        a_in = s[A] > 0
        w_srodku.append(rog[a_in]); poza.append(rog[~a_in])
        w_srodku.append(reszta[np.tile(~a_in, 2)]); poza.append(reszta[np.tile(a_in, 2)])
    P2 = np.concatenate(nP); N2 = np.concatenate(nN); N2 = N2 / (np.linalg.norm(N2, axis=1, keepdims=True) + 1e-12)
    return P2, N2, np.concatenate(nUV), np.concatenate(poza), np.concatenate(w_srodku)


def szyby_cale(P, I, fr):
    """per glass triangle: is its pane the windscreen? A pane is one piece of glass (triangles joined by their points):
    the whole piece is one kind, by the larger part of its area (else a line of another tint runs across a windscreen
    where its wrapped-round sides were read from the side view)"""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    if not len(I):
        return np.zeros(0, bool)
    _, wid = np.unique(np.round(P * 20000).astype(np.int64), axis=0, return_inverse=True); wid = wid.ravel()
    W = wid[I]; n = int(wid.max()) + 1
    g = coo_matrix((np.ones(len(W) * 2), (np.r_[W[:, 0], W[:, 1]], np.r_[W[:, 1], W[:, 2]])), shape=(n, n))
    _, lab = connected_components(g, directed=False)
    tl = lab[W[:, 0]]
    pole = np.linalg.norm(np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]), axis=1) + 1e-12
    k = int(tl.max()) + 1
    udzial = np.bincount(tl, weights=pole * (fr[I].mean(1) > .5), minlength=k) / np.maximum(np.bincount(tl, weights=pole, minlength=k), 1e-12)
    return udzial[tl] > .5


def wytnij(P, N, I):
    """a part's own points: the ones its triangles use, renumbered"""
    uzyte, odw = np.unique(I, return_inverse=True)
    return P[uzyte], N[uzyte], odw.reshape(I.shape), uzyte


def promien(P, I, o, d):
    """a ray against the mesh: the distances of its crossings, sorted"""
    a, b, c = P[I[:, 0]], P[I[:, 1]], P[I[:, 2]]
    e1, e2 = b - a, c - a
    h = np.cross(d, e2); det = (e1 * h).sum(1)
    ok = np.abs(det) > 1e-14; inv = np.where(ok, 1 / np.where(ok, det, 1), 0)
    sv = o - a; u = (sv * h).sum(1) * inv
    q = np.cross(sv, e1); v = (q @ d) * inv
    t = (e2 * q).sum(1) * inv
    return np.sort(t[ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 1e-9)])


def plyta(P, I, os, na, srodek=None, lim=None, n=120):
    """a flat dark panel across the hollow body (the cabin must not open into the empty nose or tail; a deck under a
    fastback's rear glass): the plane os = na ("z": a bulkhead, "y": a deck), its outline the body's inner outline
    there - rays from a point of the hollow in that plane, a little inside the skin - held within lim (min / max per
    axis). Unit-length model coordinates. Both sides drawn. -> P, N, I or None"""
    lim = lim or {}
    k = "xyz".index(os); a, b = [i for i in range(3) if i != k]

    def w_granicach(p):
        return all(lim.get("min_" + "xyz"[i], -9) <= p[i] <= lim.get("max_" + "xyz"[i], 9) for i in range(3))
    if os == "z":                                              # the hollow's middle at this station: between floor and roof
        t = promien(P, I, np.array([0., 9., na]), np.array([0., -1., 0.]))
        if len(t) < 2:
            return None
        y = 9. - t; j = int(np.argmax(y[:-1] - y[1:]))
        gora = min(y[j], lim.get("max_y", 9)); dol = max(y[j + 1], lim.get("min_y", -9))
        c = np.array([0., (gora + dol) / 2, na])
    else:
        c = np.zeros(3); c[k] = na; c[a], c[b] = srodek
    if not w_granicach(c):
        return None
    pts = [c]
    for j in range(n):
        an = 2 * np.pi * j / n; d = np.zeros(3); d[a] = np.cos(an); d[b] = np.sin(an)
        tt = promien(P, I, c, d)
        r = (tt[0] if len(tt) else .02) * .975 - .0015
        for i in (a, b):                                       # held within the limits
            for znak, klucz in ((1, "max_"), (-1, "min_")):
                g = lim.get(klucz + "xyz"[i])
                if g is not None and d[i] * znak > 1e-9:
                    r = min(r, (g - c[i]) / d[i])
        pts.append(c + d * max(r, .002))
    pts = np.array(pts)
    tri = np.array([[0, 1 + j, 1 + (j + 1) % n] for j in range(n)])
    nn = np.zeros((len(pts), 3)); nn[:, k] = 1.
    m = np.cross(pts[tri[0, 1]] - pts[0], pts[tri[0, 2]] - pts[0])
    if m[k] < 0:
        tri = tri[:, ::-1]
    return np.concatenate([pts, pts]), np.concatenate([nn, -nn]), np.concatenate([tri, tri[:, ::-1] + len(pts)])


def znaczki(P, N):
    """the badge's place on the car's middle line: the nose (the bonnet's leading edge), a point and its outward normal
    (unit length model)"""
    wynik = {}
    for nazwa, kier in (("przod", 1.0),):                     # (the tail: wings, diffusers, lamps - no rule finds a clean spot; by hand)
        m = np.abs(P[:, 0]) < .012
        z = P[m, 2] * kier; y = P[m, 1]; n = N[m]
        # the upper leading surface: among the points of the outermost 6 % of the length, the ones facing up and out
        sel = (z > z.max() - .06) & (n[:, 1] > .25) & (n[:, 2] * kier > .1)
        if not sel.any():
            sel = z > z.max() - .03
        k = np.where(sel)[0]
        k = k[np.argsort(-(y[k] * .5 + z[k]))][:max(8, len(k) // 6)]
        p = np.array([0.0, float(np.median(y[k])), float(np.median(z[k])) * kier])
        nn = n[k].mean(axis=0); nn[0] = 0.0; nn /= np.linalg.norm(nn) + 1e-9
        wynik[nazwa] = (p, nn)
    return wynik


def zapisz_glb(path, P, N, UV, I, obrazy, nazwa, czesci=()):
    """the body (one material, the three maps inside - przygotuj_auta_salonu.py takes them out for the pack) and the
    other parts, each its own node and plain material: (name, P, N, I, material) - the panes, the cabin's lining"""
    buf = bytearray(); views = []; accs = []

    def widok(b, target=None):
        while len(buf) % 4:
            buf.append(0)
        v = dict(buffer=0, byteOffset=len(buf), byteLength=len(b))
        if target:
            v["target"] = target
        buf.extend(b); views.append(v); return len(views) - 1

    def akcesor(a, typ, comp, target, minmax=False):
        d = dict(bufferView=widok(a.tobytes(), target), componentType=comp, count=len(a), type=typ)
        if minmax:
            d["min"] = [float(x) for x in a.min(axis=0)]; d["max"] = [float(x) for x in a.max(axis=0)]
        accs.append(d); return len(accs) - 1

    ap = akcesor(P.astype("<f4"), "VEC3", 5126, 34962, True)
    an = akcesor(N.astype("<f4"), "VEC3", 5126, 34962)
    au = akcesor(UV.astype("<f4"), "VEC2", 5126, 34962)
    ai = akcesor(I.astype("<u4").reshape(-1, 1), "SCALAR", 5125, 34963)
    wezly = [dict(name="BRAXHORN " + nazwa + " | nadwozie (przód +z)", mesh=0)]
    siatki = [dict(name="nadwozie", primitives=[dict(attributes=dict(POSITION=ap, NORMAL=an, TEXCOORD_0=au), indices=ai, material=0)])]
    materialy = [dict(name="Nadwozie | lakier w atlasie", doubleSided=True,
                      pbrMetallicRoughness=dict(baseColorTexture=dict(index=0), metallicRoughnessTexture=dict(index=1)),
                      normalTexture=dict(index=2))]
    for nz, cp, cn, ci, mat in czesci:
        if mat["name"] not in [m["name"] for m in materialy]:
            md = dict(name=mat["name"], doubleSided=bool(mat["dwustronny"]),
                      pbrMetallicRoughness=dict(baseColorFactor=[float(v) for v in mat["kolor"]], roughnessFactor=float(mat["rough"]), metallicFactor=float(mat["metal"])))
            if mat["blend"]:
                md["alphaMode"] = "BLEND"
            materialy.append(md)
        mi = [m["name"] for m in materialy].index(mat["name"])
        cap = akcesor(cp.astype("<f4"), "VEC3", 5126, 34962, True); can = akcesor(cn.astype("<f4"), "VEC3", 5126, 34962)
        cai = akcesor(ci.astype("<u4").reshape(-1, 1), "SCALAR", 5125, 34963)
        siatki.append(dict(name=nz, primitives=[dict(attributes=dict(POSITION=cap, NORMAL=can), indices=cai, material=mi)]))
        wezly.append(dict(name=nz, mesh=len(siatki) - 1))
    images = [dict(bufferView=widok(b), mimeType="image/jpeg", name=n) for n, b in obrazy]
    js = dict(asset=dict(version="2.0", generator="BRAXHORN auta_tripo.py (the owner's Tripo body: his points, the panes cut out along the seals)"),
              scene=0, scenes=[dict(nodes=[0])], nodes=[dict(name="BRAXHORN " + nazwa, children=list(range(1, len(wezly) + 1)))] + wezly,
              meshes=siatki, materials=materialy,
              textures=[dict(sampler=0, source=k) for k in range(3)], samplers=[dict(magFilter=9729, minFilter=9987)],
              images=images, accessors=accs, bufferViews=views, buffers=[dict(byteLength=len(buf))])
    raw = json.dumps(js, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    raw += b" " * ((4 - len(raw) % 4) % 4)
    while len(buf) % 4:
        buf.append(0)
    body = struct.pack("<II", len(raw), CH_JSON) + raw + struct.pack("<II", len(buf), CH_BIN) + bytes(buf)
    Path(path).write_bytes(struct.pack("<III", GLB_MAGIC, 2, 12 + len(body)) + body)


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("out"); ap.add_argument("key"); ap.add_argument("nazwa"); ap.add_argument("dlugosc", type=float)
    ap.add_argument("--profile", default=None, help="the car's profile (default: auta_tripo_profile/<key>.json)")
    ap.add_argument("--tyre", type=float, default=None, help="the tyre's width in metres (default: 6.1 %% of the length)")
    ap.add_argument("--debug", action="store_true")
    a = ap.parse_args(argv)
    out = Path(a.out); out.mkdir(parents=True, exist_ok=True)
    car = czytaj(a.src)
    P = car["P"]
    roz = P.max(0) - P.min(0)
    if not (abs(roz[2] - 1) < .02 and roz[0] < .6 and abs(P[:, 1].min()) < .01):
        raise SystemExit("AUTA_TRIPO: a body 1 long along z on y = 0 wanted, got %s" % np.round(roz, 3))
    tyl, przod = kola(P, dbg=out / (a.key + "_nadkola") if a.debug else None)
    if przod[3] <= 0 or tyl[3] <= 0:
        raise SystemExit("AUTA_TRIPO: the arches' lips not found")
    H = roz[1]
    prof = json.loads(Path(a.profile or PROFILE / (a.key + ".json")).read_text(encoding="utf-8"))
    b, rm, nr, N2, stat, mk = odnow(car, prof, dbg=str(out / a.key) if a.debug else None)
    L = a.dlugosc
    sr = (P.max(0) + P.min(0)) / 2; zero = np.array([sr[0], P[:, 1].min(), sr[2]])

    def metry(p):                                              # the body in metres: its middle over the origin, its bottom on y = 0
        return (p - zero) * L
    # the panes cut out of the body along the seals: real glass (two materials: the windscreen the clearest)
    sd, fr = pole_szkla(P, N2, car["I"], mk, P.min(0), P.max(0))
    Pc, Nc, UVc, I_nad, I_szk = tnij(P, N2, np.c_[car["UV"], fr], car["I"], sd)
    frc = UVc[:, 2]; UVc = UVc[:, :2]
    przod_t = szyby_cale(Pc, I_szk, frc)
    czesci = []
    for nz, tr, mat in (("Szyba | przednia", I_szk[przod_t], GLASS_FRONT), ("Szyby | boczne i tylna", I_szk[~przod_t], GLASS_SIDE)):
        if len(tr):
            gp, gn, gi, _ = wytnij(Pc, Nc, tr); czesci.append((nz, metry(gp), gn, gi, mat))
    # the cabin from inside: the body's own skin there, turned inwards, a little inside it, dark (else the lacquer's
    # texture shows inside the car); a bulkhead where the cabin would open into the hollow nose / tail
    # ("kabina" in the profile, metres of the finished car: "z": the cabin's ends; "plyty": [{"os", "na", "srodek", "lim"}])
    kab = prof.get("kabina") or {}

    def jedn(v, os):                                           # metres of the finished car -> the unit model
        return v / L + zero["xyz".index(os)]
    if kab.get("z"):
        cz = Pc[I_nad].mean(1)[:, 2]
        tr = I_nad[(cz > jedn(kab["z"][0], "z")) & (cz < jedn(kab["z"][1], "z"))]
        lp, ln, li, _ = wytnij(Pc, Nc, tr)
        czesci.append(("Kabina | podsufitka i boczki", metry(lp - ln * (LINING_IN / L)), -ln, li[:, ::-1], LINING))
        for nr_p, pl in enumerate(kab.get("plyty", [])):
            k = "xyz".index(pl["os"]); ab = [i for i in range(3) if i != k]
            lim = {kl: jedn(v, kl[-1]) for kl, v in (pl.get("lim") or {}).items()}
            sro = [jedn(v, "xyz"[i]) for v, i in zip(pl["srodek"], ab)] if "srodek" in pl else None
            g = plyta(P, car["I"], pl["os"], jedn(pl["na"], pl["os"]), sro, lim)
            if g is None:
                raise SystemExit("AUTA_TRIPO: the panel %s = %s has no place in the hollow" % (pl["os"], pl["na"]))
            czesci.append(("Kabina | %s %s = %+.2f" % ("gródź" if pl["os"] == "z" else "pokład", pl["os"], pl["na"]), metry(g[0]), g[1], g[2], BULKHEAD))
    zapisz_glb(out / (a.key + ".glb"), metry(Pc), Nc, UVc, I_nad,
               [(a.key + "_basecolor", b), (a.key + "_rm", rm), (a.key + "_normal", nr)], a.nazwa, czesci)

    # the cabin measured for the interior (auta_tripo_wnetrze.mjs): the panes' extents, the hollow's floor, roof, width
    def zakres(tr, os):
        return [round(float(v), 3) for v in (metry(Pc[tr.ravel()])[:, os].min(), metry(Pc[tr.ravel()])[:, os].max())] if len(tr) else None
    fs, bs = I_szk[przod_t], I_szk[~przod_t]
    pomiar = dict(przednia=dict(y=zakres(fs, 1), z=zakres(fs, 2), x=zakres(fs, 0)), reszta=dict(y=zakres(bs, 1), z=zakres(bs, 2)), stacje=[])
    if len(fs):
        srodek = metry(Pc[np.unique(fs)]); srodek = srodek[np.abs(srodek[:, 0]) < .08]
        k = int(np.argmin(srodek[:, 1])); pomiar["przednia"]["podstawa"] = [round(float(srodek[k, 1]), 3), round(float(srodek[k, 2]), 3)]
        k = int(np.argmax(srodek[:, 1])); pomiar["przednia"]["gora"] = [round(float(srodek[k, 1]), 3), round(float(srodek[k, 2]), 3)]
    if kab.get("z"):
        for zs in np.arange(jedn(kab["z"][0], "z") + .01, jedn(kab["z"][1], "z"), .03):
            t = promien(P, car["I"], np.array([.3 / L + sr[0], 9., zs]), np.array([0., -1., 0.]))
            if len(t) < 2:
                continue
            yy = (9. - t - zero[1]) * L
            tx = promien(P, car["I"], np.array([sr[0], (yy[0] + yy[-1]) / 2 / L + zero[1], zs]), np.array([1., 0., 0.]))
            pomiar["stacje"].append(dict(z=round(float((zs - sr[2]) * L), 3), podloga=round(float(yy[-1]), 3), dach=round(float(yy[0]), 3),
                                         pol=round(float(tx[0] * L), 3) if len(tx) else None))
    # the wheels: one size on both axles (the smaller arch's), the centre a little under the arch's, on the floor
    r_luk = min(tyl[2], przod[2]); r = r_luk * TYRE_GAP
    cy = min(tyl[1], przod[1]) - WHEEL_DROP
    szer = a.tyre if a.tyre else .061 * L
    zn = znaczki(P, car["N"])
    dane = dict(key=a.key, nazwa=a.nazwa, dlugosc=L, trojkaty=int(len(car["I"])), czesci={"nadwozie": int(len(I_nad)), **{c[0]: int(len(c[3])) for c in czesci}},
                szerokosc=round(float(roz[0] * L), 3), wysokosc=round(float(H * L), 3),
                osP=round(float((przod[0] - sr[2]) * L), 3), osT=round(float((tyl[0] - sr[2]) * L), 3),
                kolaX=round(float((min(tyl[3], przod[3]) - FACE_IN) * L), 3), kolaR=round(float(r * L), 3), kolaS=round(float(szer), 3),
                przeswit=round(float(max(0.0, r - cy) * L), 3),
                luki=dict(tyl=[round(v * L, 3) for v in tyl], przod=[round(v * L, 3) for v in przod]),
                znaczek={k: dict(p=[round(float(v * L), 3) for v in (p - np.array([sr[0], 0, sr[2]]))], n=[round(float(v), 3) for v in n]) for k, (p, n) in zn.items()},
                szklo=dict(atlas=stat["szklo"], przednia=stat["przednia"]), lakier=dict(atlas=stat["lakier"], kolor=stat["kolor"]), kabina=pomiar)
    (out / (a.key + ".json")).write_text(json.dumps(dane, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(json.dumps(dane, ensure_ascii=False))
    return dane


if __name__ == "__main__":
    main()
