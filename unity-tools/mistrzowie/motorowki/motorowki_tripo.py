#!/usr/bin/env python3
"""MIASTO MISTRZÓW - the owner's three motorboats for the marina, repainted (owner 9.12.2026 18:38: "A weź zerknij, czy z tych
łodzi coś będzie. Czy je dasz radę odmalować perfekcyjnie. Żebyśmy mogli je wstawić i tamte co mamy, żeby trochę pomalować,
żeby trochę inaczej wyglądały te motorówki. Bo wszystkie mamy takie same"; "I wtedy dopiero ... porobić zdjęcia ... Każdego").

His models are Tripo boats (futuristic speed boat, sport speed boat, luxury speedboat): one mesh of 150 000 triangles, one
material, a 4K atlas with the paint, the glass, the wood and the seats painted in, 1 unit long along x, y up. Per boat:

  - the mesh for a phone: simplified to ~22 % (gltfpack -si 0.22 -kn -noq: 33-38k triangles, its UV seams kept), turned
    bow +z, at its real length (the marina's berths: 5 m apart, 9 m fingers), its middle over the origin, its keel on y = 0;
    a low copy (gltfpack -si 0.03 -sa: ~4 200 triangles) as its collider (the decks one walks on, the screen, the sides);
  - THE LACQUER (as the salon's Tripo cars, salon/auta_tripo.py): the atlas at 2048, every texel's place on the boat baked
    from the full mesh (auta_tripo.mapy); the paint found - the red boats by their paint's own hue (and the baked studio
    highlights on it), the black boat by where it lies (the hull's outer sides under the gunwale, dark and grey there, not
    the gold stripe nor the wood) - and laid anew in one clean colour per variant, the panel lines kept, a little of his
    paint's own light kept (18 %); the wood, the chrome, the seats, the glass, the black bottom stay his;
  - the gibberish lettering Tripo painted on the futuristic boat's transom painted over with the transom's own black;
  - the metal map for the game's shader (no reflections of a room: a full metal has no colour of its own) - the paint
    rough .30, metal .35; elsewhere his metal x .33;
  - <key>.glb (the mesh, its collider "<key> | kolizja", the first variant's maps linked as files) and _tekstury/<key>/
    (<key>_kolor_<variant>.jpg for every variant, <key>_mr__lin.jpg, <key>_normal__lin.jpg - "__lin": data, no sRGB);
  - <key>.json: the length, the beam, the height, the variants and the helm (PROFIL: the wheel's hub and radius, the
    driver's hips, measured on the --debug views of the finished boat).

The pack braxhorn-sklep-motorowki-01 (target motorowki_01; install_sklep_modele.py stages it to Assets/Source/Prywatne/Miasto/
motorowki_01/, BraxMiastoAssety.Model loads it; his three GLBs as he sent them under oryginal/). The repository is public: his
boats only encrypted.

    python3 motorowki_tripo.py HIS_DIR OUT_DIR [--debug] [--pack]

Never starts Unity, a build or a workflow."""
import io
import json
import shutil
import struct
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(HERE.parent / "salon"))
import numpy as np                                               # noqa: E402
from PIL import Image                                            # noqa: E402
import auta_tripo as A                                           # noqa: E402

TARGET, PACK = "motorowki_01", "braxhorn-sklep-motorowki-01"
GLTFPACK = Path("/tmp/las6/node/node_modules/gltfpack/cli.js")
S = 2048
GLB_MAGIC, CH_JSON, CH_BIN = 0x46546C67, 0x4E4F534A, 0x004E4942
KOLORY = dict(czerwony=(.50, .025, .035), bialy=(.84, .85, .84), granat=(.04, .075, .18), czarny=(.028, .028, .032),
              grafit=(.15, .16, .17), srebrny=(.52, .54, .57))
PAINT_ROUGH, PAINT_METAL, METAL = .30, .35, .33
LINIA_WODNA = .23        # the black boat's boot line: its topsides painted from 23 % of its height up, the bottom stays black
# key: his file, the name, the real length (m), where his bow points (+1: +x, -1: -x), how the paint is found, the variants
# (the first: his own colour), the helm (PROFIL, metres in the finished boat: x across (+ starboard), y up from the keel,
# z along (+ bow)) - filled from the --debug views
MODELE = {
    "sportowa": dict(plik="sport speed boat 3d model.glb", nazwa="BRAXHORN SPORT", dlugosc=9.5, dziob=-1, farba="czerwien",
                     warianty=("czerwony", "bialy", "granat", "srebrny"),
                     plakietki=[dict(x=(-.365, -.325), z=(-.018, .018))]),        # Tripo's illegible badge on the foredeck
    "luksusowa": dict(plik="luxury speedboat 3d model.glb", nazwa="BRAXHORN LUXURY", dlugosc=9.0, dziob=1, farba="czerwien",
                      warianty=("czerwony", "bialy", "granat", "czarny")),
    "futurystyczna": dict(plik="futuristic speed boat 3d model.glb", nazwa="BRAXHORN FUTURA", dlugosc=7.0, dziob=-1, farba="czern",
                          warianty=("czarny", "bialy", "granat", "srebrny")),
}
PROFIL = HERE / "profil"


def sha256(p):
    import hashlib
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


# ------------------------------------------------------------------------------------------------ the paint's masks
def maska_czerwieni(base, tid):
    from scipy import ndimage as ndi
    mx, mn = base.max(2), base.min(2); sat = (mx - mn) / (mx + 1e-6); val = mx
    dh = np.abs((A.odcien(base) + 180) % 360 - 180)
    wcol = A.sstep(sat, .16, .3) * (dh < 16) * A.sstep(val, .04, .1)                 # the red paint, lit or in shade (not the wood: ~27 deg)
    dens = ndi.uniform_filter(wcol.astype(np.float32), 9)
    whi = A.sstep(val, .4, .6) * (sat < .35) * A.sstep(dens, .45, .7)                  # a baked highlight on it
    return rozmyj((np.maximum(wcol, whi) * (tid >= 0)).astype(np.float32), tid >= 0, .6)


def rozmyj(w, used, sigma):
    """a soft edge inside the atlas's islands only (outside them nothing: an island's border texels keep their paint)"""
    from scipy import ndimage as ndi
    u = used.astype(np.float32)
    return np.where(used, ndi.gaussian_filter(w * u, sigma) / np.maximum(ndi.gaussian_filter(u, sigma), 1e-3), 0.)


def maska_czerni(base, m):
    """the black boat's topsides: its outer sides (facing out from the middle line, the bow, the transom - not up) between
    the boot line over the waterline and the gunwale, dark and grey there (not the gold stripe nor the wood); closed and
    its holes filled (his baked highlights on the black are the paint too); the bottom under the boot line stays black"""
    from scipy import ndimage as ndi
    pos, nor, tid = m["pos"], m["nor"], m["tid"]
    mx, mn = base.max(2), base.min(2); sat = (mx - mn) / (mx + 1e-6); val = mx
    used = tid >= 0
    xs = pos[..., 0][used]; zs = np.abs(pos[..., 2][used]); ys = pos[..., 1][used]
    kos = np.clip(((xs + .5) * 60).astype(int), 0, 59)
    burta = np.zeros(60)
    for k in range(60):
        sel = kos == k
        if sel.sum() < 20:
            continue
        zz, yy = zs[sel], ys[sel]
        brzeg = zz > np.percentile(zz, 96)
        burta[k] = np.percentile(yy[brzeg], 70) if brzeg.any() else 0
    burta = ndi.maximum_filter1d(ndi.gaussian_filter1d(burta, 1.2), 3)
    kx = np.clip(((pos[..., 0] + .5) * 60).astype(int), 0, 59)
    wys = pos[..., 1][used].max()
    pas = (pos[..., 1] < burta[kx] + .004) & (pos[..., 1] > LINIA_WODNA * wys)
    na_zewnatrz = (nor[..., 2] * np.sign(pos[..., 2]) > .25) & (nor[..., 1] < .6)
    konce = (nor[..., 0] * np.sign(pos[..., 0]) > .45) & (np.abs(pos[..., 0]) > .3)
    zloto = (sat > .25) & (val > .2)
    kad = pas & (na_zewnatrz | konce) & used
    w = kad & (val < .55) & ~zloto
    w = ndi.binary_closing(w, iterations=3) & kad & ~zloto
    w = ndi.binary_fill_holes(w) & kad & ~ndi.binary_dilation(zloto, iterations=1)
    return rozmyj(w.astype(np.float32), used, .8)


def lakieruj(base, w, kolor, tid, zostaw=.18, linie=True):
    """one clean colour over the paint (a little of his paint's light kept), the panel lines dark on it"""
    from scipy import ndimage as ndi
    mx = base.max(2); val = mx
    used = tid >= 0
    idx = ndi.distance_transform_edt(~used, return_distances=False, return_indices=True)
    valf = val[idx[0], idx[1]]; med = ndi.median_filter(valf, size=11)
    linia = (1 - A.sstep(valf / (med + .02), .5, .85)) * A.sstep(med, .08, .16)
    sel = w > .9
    sw = val / (np.median(val[sel]) + 1e-6) if sel.any() else np.ones_like(val)
    sw = 1 + zostaw * (np.clip(sw, .3, 2.2) - 1)
    farba = np.array(kolor)[None, None, :] * sw[..., None] * (1 - (.75 if linie else 0.) * linia[..., None])
    p = w[..., None]
    out = base * (1 - p) + farba * p
    return np.clip(out[idx[0], idx[1]], 0, 1)


def zamaluj_napis(base, m, dziob):
    """his transom's gibberish lettering (light, grey, on the black transom) painted over with the transom's black"""
    from scipy import ndimage as ndi
    pos, nor, tid = m["pos"], m["nor"], m["tid"]
    rufa_x = -dziob                                                                 # the stern's end of his x
    mx, mn = base.max(2), base.min(2); sat = (mx - mn) / (mx + 1e-6)
    pawez = (tid >= 0) & (pos[..., 0] * rufa_x > .44) & (nor[..., 0] * rufa_x > .55)
    jasne = pawez & (mx > .3) & (sat < .3)
    jasne = ndi.binary_dilation(jasne, iterations=2) & pawez
    czern = np.median(base[pawez & (mx < .2)], axis=0) if (pawez & (mx < .2)).any() else np.array([.03, .03, .035])
    out = base.copy(); out[jasne] = czern
    return out, int(jasne.sum())


def zamaluj_plakietke(base, m, pl):
    """a small badge with Tripo's illegible letters (his frame: x, z ranges, facing up) - a plain plate of its own dark"""
    pos, nor, tid = m["pos"], m["nor"], m["tid"]
    r = (tid >= 0) & (pos[..., 0] > pl["x"][0]) & (pos[..., 0] < pl["x"][1]) & (pos[..., 2] > pl["z"][0]) & (pos[..., 2] < pl["z"][1]) & (nor[..., 1] > .5)
    if not r.any():
        return base, 0
    mx = base.max(2)
    ciemne = r & (mx < .3)
    kolor = np.median(base[ciemne], axis=0) if ciemne.any() else np.array([.06, .06, .065])
    out = base.copy(); out[r] = kolor
    return out, int(r.sum())


# ------------------------------------------------------------------------------------------------ the mesh
def gltfpack(src, out, *args):
    subprocess.run(["node", str(GLTFPACK), "-i", str(src), "-o", str(out), "-noq", *args], check=True, capture_output=True)


def czytaj_gltf(path):
    js = json.loads(Path(path).read_text()); b = (Path(path).parent / js["buffers"][0]["uri"]).read_bytes()

    def acc(i):
        a = js["accessors"][i]; bv = js["bufferViews"][a["bufferView"]]
        o = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
        dt = {5126: "<f4", 5125: "<u4", 5123: "<u2"}[a["componentType"]]; k = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[a["type"]]
        st = bv.get("byteStride") or np.dtype(dt).itemsize * k
        return np.array(np.ndarray((a["count"], k), dt, b, o, (st, np.dtype(dt).itemsize)))
    p = js["meshes"][0]["primitives"][0]; at = p["attributes"]
    nd = js["nodes"][0]
    P = acc(at["POSITION"]).astype(np.float64)
    if "scale" in nd or "translation" in nd or "rotation" in nd:
        s = np.array(nd.get("scale", [1, 1, 1])); t = np.array(nd.get("translation", [0, 0, 0]))
        if "rotation" in nd and any(abs(v) > 1e-6 for v in nd["rotation"][:3]):
            raise SystemExit("MOTOROWKI: gltfpack rotated the node")
        P = P * s + t
    return dict(P=P, N=acc(at["NORMAL"]).astype(np.float64) if "NORMAL" in at else None,
                UV=acc(at["TEXCOORD_0"]).astype(np.float64) if "TEXCOORD_0" in at else None, I=acc(p["indices"]).reshape(-1, 3).astype(np.int64))


def ustaw(P, N, dziob, lo, hi, dlugosc):
    """his frame (1 unit along x, bow at dziob*x) -> the game's: bow +z, real metres, middle over 0, keel on y = 0"""
    s = dlugosc / (hi[0] - lo[0]); c = (lo + hi) * .5
    Q = (P - np.array([c[0], lo[1], c[2]])) * s
    if dziob > 0:
        R = np.array([[0, 0, -1], [0, 1, 0], [1, 0, 0]], float)              # x' = -z, z' = x
    else:
        R = np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float)              # x' = z, z' = -x
    Q = Q @ R.T
    return Q, (N @ R.T if N is not None else None), s


def zapisz_glb(path, key, wid, kol, obrazy):
    """the boat (its mesh, its collider as a second node) with its maps linked as files (_tekstury/<key>/)"""
    bin_ = bytearray(); bvs = []; accs = []

    def dodaj(a, typ, comp, target=None, mm=False):
        nonlocal bin_
        while len(bin_) % 4: bin_.append(0)
        raw = a.tobytes(); bvs.append(dict(buffer=0, byteOffset=len(bin_), byteLength=len(raw), **({"target": target} if target else {})))
        bin_ += raw
        acc = dict(bufferView=len(bvs) - 1, componentType=comp, count=int(a.shape[0]), type=typ)
        if mm: acc["min"] = a.min(0).tolist(); acc["max"] = a.max(0).tolist()
        accs.append(acc); return len(accs) - 1
    prims = []
    for d, mat in ((wid, 0), (kol, 1)):
        at = {"POSITION": dodaj(d["P"].astype("<f4"), "VEC3", 5126, 34962, True)}
        if d.get("N") is not None: at["NORMAL"] = dodaj(d["N"].astype("<f4"), "VEC3", 5126, 34962)
        if d.get("UV") is not None: at["TEXCOORD_0"] = dodaj(d["UV"].astype("<f4"), "VEC2", 5126, 34962)
        ind = dodaj(d["I"].reshape(-1).astype("<u4"), "SCALAR", 5125, 34963)
        prims.append(dict(attributes=at, indices=ind, material=mat))
    js = dict(asset=dict(version="2.0", generator="MIASTO MISTRZÓW motorowki_tripo.py"),
              scene=0, scenes=[dict(nodes=[0, 1])],
              nodes=[dict(name=key, mesh=0), dict(name=key + " | kolizja", mesh=1)],
              meshes=[dict(name=key, primitives=[prims[0]]), dict(name=key + " | kolizja", primitives=[prims[1]])],
              materials=[dict(name="Motorówka | " + key, doubleSided=True,
                              pbrMetallicRoughness=dict(baseColorTexture=dict(index=0), metallicRoughnessTexture=dict(index=1)),
                              normalTexture=dict(index=2)),
                         dict(name="Motorówka | kolizja (bez rysowania)", pbrMetallicRoughness=dict(baseColorFactor=[.5, .5, .5, 1]))],
              textures=[dict(source=i, sampler=0) for i in range(3)], samplers=[dict(magFilter=9729, minFilter=9987, wrapS=10497, wrapT=10497)],
              images=[dict(uri=u) for u in obrazy], accessors=accs, bufferViews=bvs, buffers=[dict(byteLength=len(bin_))])
    raw = json.dumps(js, separators=(",", ":"), ensure_ascii=False).encode("utf-8"); raw += b" " * ((4 - len(raw) % 4) % 4)
    b = bytes(bin_) + b"\x00" * ((4 - len(bin_) % 4) % 4)
    body = struct.pack("<II", len(raw), CH_JSON) + raw + struct.pack("<II", len(b), CH_BIN) + b
    Path(path).write_bytes(struct.pack("<III", GLB_MAGIC, 2, 12 + len(body)) + body)


def jpg(a, path, q=92):
    Image.fromarray(np.clip(a * 255 + .5, 0, 255).astype(np.uint8)).save(path, "JPEG", quality=q, optimize=True)


# ------------------------------------------------------------------------------------------------ one boat
def lodz(key, cfg, src_dir, out, debug=False):
    src = Path(src_dir) / cfg["plik"]
    car = A.czytaj(src)
    for k in ("base", "rm", "normal"):
        car[k] = car[k].resize((S, S), Image.LANCZOS)
    m = A.mapy(car)
    base = np.asarray(car["base"]).astype(np.float32) / 255; rm = np.asarray(car["rm"]).astype(np.float32) / 255
    nor = np.asarray(car["normal"]).astype(np.float32) / 255; tid = m["tid"]
    zamalowane = 0
    if key == "futurystyczna":
        base, zamalowane = zamaluj_napis(base, m, cfg["dziob"])
    for pl in cfg.get("plakietki", ()):
        base, n = zamaluj_plakietke(base, m, pl); zamalowane += n
    w = maska_czerwieni(base, tid) if cfg["farba"] == "czerwien" else maska_czerni(base, m)
    tex = out / "_tekstury" / key; tex.mkdir(parents=True, exist_ok=True)
    pliki = []
    for wariant in cfg["warianty"]:
        if cfg["farba"] == "czern" and wariant == "czarny":
            jpg(base, tex / ("%s_kolor_%s.jpg" % (key, wariant)))             # his own black as he made it
        else:
            jpg(lakieruj(base, w, KOLORY[wariant], tid, linie=cfg["farba"] != "czern"), tex / ("%s_kolor_%s.jpg" % (key, wariant)))
        pliki.append(wariant)
    # the game's metal and roughness (glTF: G roughness, B metal), the relief flat under the clean coat
    p = w
    rough = np.maximum(rm[..., 1] * (1 - p) + PAINT_ROUGH * p, .12); metal = rm[..., 2] * METAL * (1 - p) + PAINT_METAL * p
    jpg(np.stack([np.ones_like(rough), rough, metal], 2), tex / ("%s_mr__lin.jpg" % key))
    jpg(nor * (1 - p[..., None]) + np.array([.5, .5, 1.]) * p[..., None], tex / ("%s_normal__lin.jpg" % key))
    if debug:                                                    # the photographs' metal (a renderer with reflections): his own
        jpg(np.stack([np.ones_like(rough), rough, rm[..., 2] * (1 - p) + PAINT_METAL * p], 2), out / ("debug_%s_mr_foto.jpg" % key))
    # the mesh for the phone and its collider
    with tempfile.TemporaryDirectory() as tmp:
        gltfpack(src, Path(tmp) / "w.gltf", "-si", "0.22", "-kn")
        gltfpack(src, Path(tmp) / "k.gltf", "-si", "0.03", "-sa")
        wid, kol = czytaj_gltf(Path(tmp) / "w.gltf"), czytaj_gltf(Path(tmp) / "k.gltf")
    lo, hi = car["P"].min(0), car["P"].max(0)
    wid["P"], wid["N"], s = ustaw(wid["P"], wid["N"], cfg["dziob"], lo, hi, cfg["dlugosc"])
    wid["N"] = wid["N"] / (np.linalg.norm(wid["N"], axis=1, keepdims=True) + 1e-9)
    kol["P"], _, _ = ustaw(kol["P"], None, cfg["dziob"], lo, hi, cfg["dlugosc"]); kol["N"] = None; kol["UV"] = None
    obrazy = ["_tekstury/%s/%s_kolor_%s.jpg" % (key, key, cfg["warianty"][0]), "_tekstury/%s/%s_mr__lin.jpg" % (key, key),
              "_tekstury/%s/%s_normal__lin.jpg" % (key, key)]
    zapisz_glb(out / (key + ".glb"), key, wid, kol, obrazy)
    lo2, hi2 = wid["P"].min(0), wid["P"].max(0)
    prof = json.loads((PROFIL / (key + ".json")).read_text()) if (PROFIL / (key + ".json")).exists() else {}
    info = dict(nazwa=cfg["nazwa"], dlugosc=round(float(hi2[2] - lo2[2]), 3), szerokosc=round(float(hi2[0] - lo2[0]), 3),
                wysokosc=round(float(hi2[1] - lo2[1]), 3), trojkaty=int(len(wid["I"])), kolizja_trojkaty=int(len(kol["I"])),
                warianty=list(cfg["warianty"]), lakier=round(float(w[tid >= 0].mean()), 4), napis_zamalowany_tekseli=zamalowane, **prof)
    (out / (key + ".json")).write_text(json.dumps(info, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    if debug:
        widoki(key, wid, out)
    print("MOTOROWKA", key, json.dumps(info, ensure_ascii=False))
    return info


def widoki(key, wid, out, R=120):
    """top and side views of the finished boat (metres, a grid every 0.5 m) to measure the helm on"""
    from PIL import ImageDraw
    P, I = wid["P"], wid["I"]; lo, hi = P.min(0), P.max(0)
    for nazwa, (a, b, c) in (("gora", (0, 2, 1)), ("bok", (2, 1, 0))):
        W = int((hi[a] - lo[a]) * R) + 40; H = int((hi[b] - lo[b]) * R) + 40
        im = Image.new("RGB", (W, H), (30, 30, 34)); dr = ImageDraw.Draw(im)
        tri = P[I]; dep = tri[..., c].mean(1); order = np.argsort(dep)
        for t in order:
            pts = [(20 + (v[a] - lo[a]) * R, H - 20 - (v[b] - lo[b]) * R) if nazwa == "bok" else (20 + (v[a] - lo[a]) * R, H - 20 - (v[b] - lo[b]) * R) for v in tri[t]]
            g = int(60 + 170 * (dep[t] - lo[c]) / (hi[c] - lo[c] + 1e-9)); dr.polygon(pts, fill=(g, g, g))
        for v in np.arange(np.floor(lo[a] * 2) / 2, hi[a] + .01, .5):
            x = 20 + (v - lo[a]) * R; dr.line([(x, 0), (x, H)], fill=(200, 60, 60) if abs(v) < 1e-6 else (90, 40, 40)); dr.text((x + 2, 2), "%.1f" % v, fill=(255, 120, 120))
        for v in np.arange(np.floor(lo[b] * 2) / 2, hi[b] + .01, .5):
            y = H - 20 - (v - lo[b]) * R; dr.line([(0, y), (W, y)], fill=(60, 60, 200) if abs(v) < 1e-6 else (40, 40, 90)); dr.text((2, y - 12), "%.1f" % v, fill=(120, 120, 255))
        im.save(out / ("debug_%s_%s.png" % (key, nazwa)))


# ------------------------------------------------------------------------------------------------ the pack
def spakuj(out, src_dir):
    wzor = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-tablica-top-20261209"
    pack = ROOT / "unity-city/Prywatne" / PACK; pack.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"): shutil.copy2(wzor / f, pack / f)
    skad = {}
    for f in sorted(Path(out).rglob("*")):
        if f.is_file() and not f.name.startswith("debug_"):
            skad[TARGET + "/" + str(f.relative_to(out))] = f
    for key, cfg in MODELE.items():
        skad["oryginal/" + cfg["plik"]] = Path(src_dir) / cfg["plik"]
    with tempfile.TemporaryDirectory() as tmp:
        files = {rel: sha256(skad[rel]) for rel in sorted(skad)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files: t.add(skad[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(pack / "recipient.crt")], check=True)
        for old in pack.glob("part-*.cms"): old.unlink()
        data = cms.read_bytes(); parts = []; S_ = 90 * 1024 * 1024
        for i in range(0, len(data), S_):
            name = "part-%03d.cms" % (i // S_); (pack / name).write_bytes(data[i:i + S_])
            parts.append({"name": name, "bytes": len(data[i:i + S_]), "sha256": sha256(pack / name)})
        manifest = {"source": "owner 9.12.2026 18:38: his three Tripo motorboats (futuristic, sport, luxury speed boat), repainted for the marina",
                    "target": TARGET,
                    "staging": "unity-city/Assets/Source/Prywatne/Miasto/" + TARGET + " (BraxMiastoAssety.Model; BraxChampionsHarbour)",
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": files,
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("MOTOROWKI_PACK %s: %d files, %d parts" % (pack.relative_to(ROOT), len(files), len(parts)))


def main(argv):
    if len(argv) < 2:
        raise SystemExit(__doc__)
    src, out = Path(argv[0]), Path(argv[1]); out.mkdir(parents=True, exist_ok=True)
    tylko = [a.split("=", 1)[1] for a in argv[2:] if a.startswith("--tylko=")]
    for key, cfg in MODELE.items():
        if tylko and key not in tylko:
            continue
        lodz(key, cfg, src, out, debug="--debug" in argv[2:])
    if "--pack" in argv[2:]:
        spakuj(out, src)


if __name__ == "__main__":
    main(sys.argv[1:])
