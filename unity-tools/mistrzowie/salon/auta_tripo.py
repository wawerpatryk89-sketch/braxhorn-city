#!/usr/bin/env python3
"""MIASTO MISTRZÓW - the owner's new car bodies for the salon's gallery (owner 30.11.2026 22:58-23:11: "150 000 trójkątów
… poniżej to się auta psują", "trzeba szyby chyba wymienić, są czarne. Koła trzeba dorobić i pomalować je. Ładny lakier …
I znaczek nasz dorobić", "Tylko odnowić je i koło dać").

His models are Tripo bodies WITHOUT wheels: one mesh of 150 000 triangles, one material, one 2K atlas (the paint, the
glass and the lamps painted into one picture), 1 unit long along z, front +z, the body's lowest point on y = 0. Their
metal map says "metal 0.96" for the paint and the glass: under the game's shader (no reflections of a room) a full metal
has no colour of its own - the windows and the paint come out black. This tool, per car:

  - the mesh untouched (every one of his triangles: LOD0), scaled to the car's real length, its middle over the origin,
    the body's bottom on y = 0, front +z;
  - the four wheel arches measured from the mesh (a side depth map; the lower edge of the outer skin; a circle fitted to
    each arch): the axles' places, the track, the tyre's radius and width, the body's clearance - the game builds the
    wheels there from the rims made in code (BraxChampionsSalonAuto.KolaZKodu, BraxChampionsFelgiKod);
  - the glass: the triangles of the cabin's windows (above the belt line, grey in his atlas) found on the mesh and their
    texels repainted - a dark tinted glass, lighter to the top, smooth (roughness .08, no metal, a flat normal);
  - the lacquer: the atlas's metal brought to a third (the colour shows), the paint's roughness to a clear coat's;
  - the badge's place: the nose's point on the car's middle line with its normal (the game puts the BRAXHORN cap
    there: his picture, from his pack);
  - <key>.json: every number above, real metres from the body's middle (pasted into BraxChampionsSalonAuto.Auta).

    python3 auta_tripo.py SRC.glb OUT_DIR KEY "NAME" LENGTH_M [--glass-z Z0 Z1] [--glass-y Y0] [--debug]

Never starts Unity, a build or a workflow. The far LOD and the encrypted pack: auta_tripo_lod.mjs, przygotuj_auta_salonu.py."""
import argparse
import io
import json
import struct
import sys
from pathlib import Path

sys.dont_write_bytecode = True
import numpy as np                                               # noqa: E402
from PIL import Image, ImageDraw, ImageFilter                    # noqa: E402

GLB_MAGIC, CH_JSON, CH_BIN = 0x46546C67, 0x4E4F534A, 0x004E4942
METAL = .33            # the atlas's metal x this (a full metal has no colour without reflections)
GLASS_ROUGH, PAINT_ROUGH = .08, .22
EVEN = .6              # the glass: how far his picture of it is evened to one pane (0..1)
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


def szklo(car, zakres_z, y0, dach_ny=None, ciemne=0.0):
    """the window triangles: in the cabin (z range, above y0), grey in the atlas (no paint, no black trim), facing out"""
    P, N, UV, I, base = car["P"], car["N"], car["UV"], car["I"], np.asarray(car["base"]).astype(np.float64) / 255
    c = P[I].mean(axis=1); n = N[I].mean(axis=1); uv = UV[I].mean(axis=1)
    hh, ww = base.shape[:2]
    px = base[np.clip((uv[:, 1] * hh).astype(int), 0, hh - 1), np.clip((uv[:, 0] * ww).astype(int), 0, ww - 1)]
    mx, mn = px.max(1), px.min(1); sat = (mx - mn) / (mx + 1e-6)
    m = (c[:, 1] > y0) & (c[:, 2] > zakres_z[0]) & (c[:, 2] < zakres_z[1]) & (sat < .3) & (mx > ciemne)
    m &= (n[:, 1] > -.3)                                      # not an underside
    if dach_ny is not None:                                   # a grey car (its paint as grey as its glass): not the roof's panel -
        m &= (c[:, 1] < dach_ny)                              # nothing above this height (unit length)
    # a window is a patch: drop triangles whose neighbours (sharing a vertex) are mostly not glass, add those mostly glass
    for _ in range(3):
        vg = np.zeros(len(P)); vn = np.zeros(len(P))
        for k in range(3):
            np.add.at(vg, I[:, k], m); np.add.at(vn, I[:, k], 1)
        frac = (vg / np.maximum(vn, 1))[I].mean(axis=1)
        m = np.where(m, frac > .35, (frac > .7) & (c[:, 1] > y0) & (c[:, 2] > zakres_z[0]) & (c[:, 2] < zakres_z[1]) & (sat < .35)
                     & ((c[:, 1] < dach_ny) if dach_ny is not None else True))
    return m


def maska_uv(UV, I, m, rozmiar, wart=None):
    """the chosen triangles drawn in the atlas (grown 2 px over their edges); wart: a value per triangle (0..1)"""
    im = Image.new("L", (rozmiar, rozmiar), 0); dr = ImageDraw.Draw(im)
    val = Image.new("L", (rozmiar, rozmiar), 0); dv = ImageDraw.Draw(val)
    for t in np.where(m)[0]:
        p = [(float(u) * rozmiar, float(v) * rozmiar) for u, v in UV[I[t]]]
        dr.polygon(p, fill=255, outline=255)
        if wart is not None:
            w = int(255 * float(wart[t])); dv.polygon(p, fill=w, outline=w)
    im = im.filter(ImageFilter.MaxFilter(5))
    if wart is not None:
        val = val.filter(ImageFilter.MaxFilter(5))
    return np.asarray(im).astype(np.float64) / 255, np.asarray(val).astype(np.float64) / 255


def tekstury(car, mg, wyglad="obraz"):
    """the three maps with the glass repainted and the metal brought down"""
    P, UV, I = car["P"], car["UV"], car["I"]
    base = np.asarray(car["base"]).astype(np.float64) / 255; rm = np.asarray(car["rm"]).astype(np.float64) / 255
    nor = np.asarray(car["normal"]).astype(np.float64) / 255
    S = base.shape[0]
    c = P[I].mean(axis=1)
    if mg.any():
        y0, y1 = c[mg, 1].min(), c[mg, 1].max()
        t = np.clip((c[:, 1] - y0) / max(1e-6, y1 - y0), 0, 1)
    else:
        t = np.zeros(len(I))
    g, wys = maska_uv(UV, I, mg, S, t)
    g3 = g[..., None]
    # the glass. (owner 30.11 23:43 on the first, dark smoky panes: "widzisz, jakie one mają czarne szyby? No, tak nie może
    # być … nieładne") - "obraz" (the default): HIS picture of the glass stays (Tripo paints the cabin seen through it and
    # the sky in it), only cleared of its darkness and given a light blue cast - under a glass's material (no metal,
    # smooth) it shows as he drew it, not as a black metal; "jasne": a light blue-grey pane, lighter to the top (a car
    # whose picture of the glass is unusable); "dymne": the dark smoky pane (kept for a car that should have it)
    if wyglad == "obraz":
        # no pane painted over it (a painted pane's edge follows the triangles: torn - owner 23:43 on the pickup's doors):
        # his picture toned - its darks opened (gamma .78: black seals stay black, the cabin seen through comes out of the
        # dark), its burnt highlights (the baked lamp) brought down, a light blue cast; the mask soft
        v = np.clip(base, 0, 1) ** .78
        v = np.where(v > .62, .62 + (v - .62) * .45, v)
        lum = v.mean(axis=2, keepdims=True)
        szyba = v * .55 + lum * np.array([.88, 1.0, 1.14]) * .45
        # an even pane: his picture's patches (the far window seen through the cabin, drawn as a light box) brought
        # towards one light blue-grey, lighter to the top - by EVEN (0: his picture only); black seals and pillars stay
        # black (the weight falls to nothing on the dark)
        jasne = (g > .5) & (lum[..., 0] > .18)
        sredni = szyba[jasne].mean(axis=0) if jasne.any() else np.array([.4, .48, .57])
        tafla = (sredni * .3 + np.array([.44, .52, .61]) * .7) * (.86 + .28 * wys[..., None])
        u = EVEN * np.clip((lum - .06) / .14, 0, 1)
        szyba = szyba * (1 - u) + tafla * u
        g = np.asarray(Image.fromarray((g * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.6))).astype(np.float64) / 255
        g3 = g[..., None]
    else:
        lum = np.asarray(Image.fromarray((base.mean(axis=2) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(7))).astype(np.float64)[..., None] / 255
        dol, gora = (np.array([.060, .080, .110]), np.array([.260, .320, .400])) if wyglad == "dymne" else (np.array([.300, .370, .450]), np.array([.640, .730, .820]))
        szyba = dol + (gora - dol) * (wys[..., None] ** 1.3)
        szyba = szyba * (.97 + .09 * np.clip(lum - .45, -.3, .4))
    base2 = base * (1 - g3) + szyba * g3
    # the lacquer: the metal to a third everywhere; the paint (saturated, not dark) a clear coat's roughness
    mx, mn = base.max(2), base.min(2); sat = (mx - mn) / (mx + 1e-6)
    farba = ((sat > .4) & (mx > .2)).astype(np.float64)
    farba = np.asarray(Image.fromarray((farba * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5))).astype(np.float64) / 255
    rough = rm[..., 1] * (1 - farba) + np.minimum(rm[..., 1], PAINT_ROUGH) * farba
    rough = np.maximum(rough, .12)
    metal = rm[..., 2] * METAL
    rough = rough * (1 - g) + GLASS_ROUGH * g
    metal = metal * (1 - g)
    rm2 = np.stack([np.ones_like(rough), rough, metal], axis=2)
    nor2 = nor * (1 - g3) + np.array([.5, .5, 1.0]) * g3

    def jpg(a, q=93):
        o = io.BytesIO(); Image.fromarray(np.clip(a * 255 + .5, 0, 255).astype(np.uint8)).save(o, "JPEG", quality=q, optimize=True); return o.getvalue()
    return jpg(base2), jpg(rm2), jpg(nor2), float(g.mean()), float(farba.mean())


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


def zapisz_glb(path, P, N, UV, I, obrazy, nazwa):
    """one mesh, one material, the three maps inside (przygotuj_auta_salonu.py takes them out for the pack)"""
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
    images = [dict(bufferView=widok(b), mimeType="image/jpeg", name=n) for n, b in obrazy]
    js = dict(asset=dict(version="2.0", generator="BRAXHORN auta_tripo.py (the owner's Tripo body, its mesh unchanged)"),
              scene=0, scenes=[dict(nodes=[0])], nodes=[dict(name="BRAXHORN " + nazwa + " | nadwozie (przód +z)", mesh=0)],
              meshes=[dict(name="nadwozie", primitives=[dict(attributes=dict(POSITION=ap, NORMAL=an, TEXCOORD_0=au), indices=ai, material=0)])],
              materials=[dict(name="Nadwozie | lakier w atlasie", doubleSided=True,
                              pbrMetallicRoughness=dict(baseColorTexture=dict(index=0), metallicRoughnessTexture=dict(index=1)),
                              normalTexture=dict(index=2))],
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
    ap.add_argument("--glass-z", nargs=2, type=float, default=None, help="the cabin's z range, unit length (default: between the axles)")
    ap.add_argument("--glass-y", type=float, default=None, help="the belt line, of the body's height (default .58)")
    ap.add_argument("--roof-y", type=float, default=None, help="a grey car: nothing above this part of the body's height is glass (the roof's panel), e.g. .93")
    ap.add_argument("--glass-min", type=float, default=0.0, help="the darkest atlas colour still glass (for the painted panes: .2 keeps black trim out)")
    ap.add_argument("--glass-look", choices=("obraz", "jasne", "dymne"), default="obraz", help="the glass: his picture cleared (default), a light pane, the dark smoky pane")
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
    gz = a.glass_z or (tyl[0] - .03, przod[0] + .02)
    gy = (a.glass_y if a.glass_y is not None else .58) * H
    mg = szklo(car, gz, gy, a.roof_y * H if a.roof_y else None, a.glass_min)
    b, rm, nr, udzial_szkla, udzial_farby = tekstury(car, mg, a.glass_look)
    L = a.dlugosc
    # the body in metres: its middle over the origin, its bottom on y = 0
    sr = (P.max(0) + P.min(0)) / 2
    P2 = (P - np.array([sr[0], P[:, 1].min(), sr[2]])) * L
    zapisz_glb(out / (a.key + ".glb"), P2, car["N"], car["UV"], car["I"],
               [(a.key + "_basecolor", b), (a.key + "_rm", rm), (a.key + "_normal", nr)], a.nazwa)
    # the wheels: one size on both axles (the smaller arch's), the centre a little under the arch's, on the floor
    r_luk = min(tyl[2], przod[2]); r = r_luk * TYRE_GAP
    cy = min(tyl[1], przod[1]) - WHEEL_DROP
    szer = a.tyre if a.tyre else .061 * L
    zn = znaczki(P, car["N"])
    dane = dict(key=a.key, nazwa=a.nazwa, dlugosc=L, trojkaty=int(len(car["I"])),
                szerokosc=round(float(roz[0] * L), 3), wysokosc=round(float(H * L), 3),
                osP=round(float((przod[0] - sr[2]) * L), 3), osT=round(float((tyl[0] - sr[2]) * L), 3),
                kolaX=round(float((min(tyl[3], przod[3]) - FACE_IN) * L), 3), kolaR=round(float(r * L), 3), kolaS=round(float(szer), 3),
                przeswit=round(float(max(0.0, r - cy) * L), 3),
                luki=dict(tyl=[round(v * L, 3) for v in tyl], przod=[round(v * L, 3) for v in przod]),
                znaczek={k: dict(p=[round(float(v * L), 3) for v in (p - np.array([sr[0], 0, sr[2]]))], n=[round(float(v), 3) for v in n]) for k, (p, n) in zn.items()},
                szklo=dict(trojkaty=int(mg.sum()), atlas=round(udzial_szkla, 4), z=[round(float(v), 3) for v in gz], y=round(float(gy), 3)), farba_atlas=round(udzial_farby, 4))
    (out / (a.key + ".json")).write_text(json.dumps(dane, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(json.dumps(dane, ensure_ascii=False))
    if a.debug:
        g, _ = maska_uv(car["UV"], car["I"], mg, 1024)
        Image.fromarray((g * 255).astype(np.uint8)).save(out / (a.key + "_szklo_uv.png"))
    return dane


if __name__ == "__main__":
    main()
