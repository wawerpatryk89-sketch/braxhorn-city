#!/usr/bin/env python3
"""Download the CC0 Poly Haven models of the BRAXHORN QUAD PARK and the BRAXHORN AUTO PREMIUM showroom.

Owner 30.11 06:37-06:39: "Gdzie jest premium? Gdzie jest wszystko wykończone teksturą? ... Zero sztucznych rzeczy."
Real scanned / modelled pieces instead of boxes: mossy boulders and ferns for the planted beds, steel-and-oak
shelving, a drawer cabinet, a sideboard, a mechanic's tool chest, a jerrycan, wine bottles for the bar.

Exact files, byte sizes and MD5 are pinned from api.polyhaven.com/files on 30.11; a changed provider file fails
instead of silently changing the look. All 1K (texel density by real size; the APK's size).

The sets (several rocks / plants laid out side by side in one file) are also written as one small .gltf per piece
(<slug>__<piece>.gltf, the same .bin and maps, the piece's base centre at the origin), so a generator stands a
single boulder or a single fern where it wants it.
Writes only unity-city/Assets/Source/Mistrzowie/Premium/<slug>/ (or --dest). No Unity, no APK.
"""
import argparse
from hashlib import md5, sha256
import json
from pathlib import Path, PurePosixPath
import time
import urllib.request

ROOT = Path(__file__).resolve().parents[2]
DEST = ROOT / "unity-city/Assets/Source/Mistrzowie/Premium"
API = "https://api.polyhaven.com/files/"
CDN = "https://dl.polyhaven.org/file/ph-assets/Models/"
USER_AGENT = "BRAXHORN-CITY-Unity6-PolyHaven-CC0-Staging/1.0"
RES = "1k"

# the sets cut into single pieces
SETS = ("rock_moss_set_02", "fern_02", "wine_bottles_01")

MODELS = {
    'rock_moss_set_02': {
        'rock_moss_set_02.bin': (1316572, 'a63878339f14feceab7347cc28110eaa'),
        'rock_moss_set_02_1k.gltf': (11608, '257569e8c064d0cf198ff866446a5f96'),
        'textures/rock_moss_set_02_diff_1k.jpg': (194307, '50a31622ba7d6f3b8157035ce375de4d'),
        'textures/rock_moss_set_02_nor_gl_1k.jpg': (273527, '936601de53528f15a12d16a7e187a4f1'),
        'textures/rock_moss_set_02_rough_1k.jpg': (146226, '5de4c0669f19304230fa550a8f3ac0f4'),
    },
    'fern_02': {
        'fern_02.bin': (176176, 'c061e9255f7d36ae9ce0e92ef3e100b2'),
        'fern_02_1k.gltf': (6899, 'cf276874d37bfb73c299504a6b355b77'),
        'textures/fern_02_arm_1k.jpg': (280359, '1bbb2b22951f450720d28e17d93a2987'),
        'textures/fern_02_diff_1k.jpg': (315705, '82c18a6cfd5ae91c37c0e078f591181c'),
        'textures/fern_02_nor_gl_1k.jpg': (367222, '43aed63dff79554f6064627515afd9d7'),
    },
    'steel_frame_shelves_03': {
        'steel_frame_shelves_03.bin': (259368, '2e253fa77e783e48fe1b09fb0e371a8f'),
        'steel_frame_shelves_03_1k.gltf': (9767, 'e389462d732290668ee1e33475afcd8d'),
        'textures/steel_frame_shelves_03_arm_1k.jpg': (719712, '960ad4572f3f43ed5a8783c06a70164f'),
        'textures/steel_frame_shelves_03_diff_1k.jpg': (375274, 'b3618cb3cb90a8c1539604b45941f2cb'),
        'textures/steel_frame_shelves_03_drawers_arm_1k.jpg': (543122, '7316de210ab4f9b762e0aced9fe6ba20'),
        'textures/steel_frame_shelves_03_drawers_diff_1k.jpg': (663476, '0e132ec1c91856326b0e286d4c5b307d'),
        'textures/steel_frame_shelves_03_drawers_nor_gl_1k.jpg': (487786, '912c158eb332ed3d59c2727c083978d1'),
        'textures/steel_frame_shelves_03_nor_gl_1k.jpg': (504726, 'e1f11e6173107c6d2046f233b94da2e0'),
    },
    'drawer_cabinet': {
        'drawer_cabinet.bin': (798852, '1f0d93118e12628d0b79c7dd8d11b80e'),
        'drawer_cabinet_1k.gltf': (8031, '4ee75e02d0a2c383c61950c614d78cf8'),
        'textures/drawer_cabinet_arm_1k.jpg': (124942, 'ce7a177bd99d4aa87a95f84dab5eb7a6'),
        'textures/drawer_cabinet_diff_1k.jpg': (150011, 'bb0311ae77d1779bc5b37396a029f6f3'),
        'textures/drawer_cabinet_nor_gl_1k.jpg': (61593, '151891cdd9db147046f951525f849f7f'),
    },
    'modern_wooden_cabinet': {
        'modern_wooden_cabinet.bin': (1170136, '0a619e6311e6b04b92e9f226f3d0978d'),
        'modern_wooden_cabinet_1k.gltf': (10960, '623406579e948eb75ff52ec1498085c8'),
        'textures/modern_wooden_cabinet_arm_1k.jpg': (574020, 'bb821c89979d89ce2421df13af67fb07'),
        'textures/modern_wooden_cabinet_diff_1k.jpg': (670353, '9c7e897741dd9aea6382f04e710d739b'),
        'textures/modern_wooden_cabinet_nor_gl_1k.jpg': (430053, '62477103e44ac1b2746c9bb201f89e06'),
    },
    'metal_tool_chest': {
        'metal_tool_chest.bin': (434496, 'b62c394a4f6764df8993a8965564b390'),
        'metal_tool_chest_1k.gltf': (12256, '21cb18a2e84ed49f23a98578c543e5ad'),
        'textures/metal_tool_chest_arm_1k.jpg': (755794, '981d128104104cdb6ab86c648e1d7f46'),
        'textures/metal_tool_chest_diff_1k.jpg': (552016, '4deaf0af07e8cadbfbd4975b49f597df'),
        'textures/metal_tool_chest_nor_gl_1k.jpg': (604781, '1d53f8a77b5789f6b4e5d72a004bb5bd'),
    },
    'metal_jerrycan': {
        'metal_jerrycan.bin': (484676, '10b2255555debf5e8e0effb5735b2a39'),
        'metal_jerrycan_1k.gltf': (2793, 'bd328cec77ebf1c6889abba620abc4b6'),
        'textures/metal_jerrycan_arm_1k.jpg': (988166, 'b1aa1ec8f9944e784b64ef64e3b0f7f1'),
        'textures/metal_jerrycan_diff_1k.jpg': (673499, 'd265ad6d7ae3583dbd1212743092ecc7'),
        'textures/metal_jerrycan_nor_gl_1k.jpg': (885424, '659b660e67aafc748364fa9d8a23059e'),
    },
    'wine_bottles_01': {
        'textures/wine_bottles_01_arm_1k.jpg': (464325, '8e5cb44e88727fe72ca05e171d93ceb1'),
        'textures/wine_bottles_01_diff_1k.jpg': (110230, 'e84ada778c6479c2abdd8087fb8eee19'),
        'textures/wine_bottles_01_label_clearwater_crystals_01_arm_1k.jpg': (148023, '961b508053ef1efa61fad81c28938cbb'),
        'textures/wine_bottles_01_label_clearwater_crystals_01_diff_1k.jpg': (148172, '3120c575d3b241e49805a5e6b7f0dcf1'),
        'textures/wine_bottles_01_label_ftero_vinea_01_arm_1k.jpg': (214807, '1ab2d2ae76354374153f197319087e4b'),
        'textures/wine_bottles_01_label_ftero_vinea_01_diff_1k.jpg': (323568, '030a590777a7d7da9aa4b5b3b4b9014a'),
        'textures/wine_bottles_01_label_ftero_vinea_02_arm_1k.jpg': (152387, '45938162f0a40c5336a13020f260833a'),
        'textures/wine_bottles_01_label_ftero_vinea_02_diff_1k.jpg': (207588, '866fdd9058077ebd52f57e9725ccc05e'),
        'textures/wine_bottles_01_label_intertwine_01_arm_1k.jpg': (104730, '8fd5a9a2a55346b04fb7131708d32bd5'),
        'textures/wine_bottles_01_label_intertwine_01_diff_1k.jpg': (143130, 'a94f8a59cdc95725bfa40efbe10fe22c'),
        'textures/wine_bottles_01_nor_gl_1k.jpg': (194721, 'dc89329d642d0d11c4d4dd5340608342'),
        'textures/wine_bottles_01_paper_nor_gl_1k.jpg': (980529, '4e2db4d9272da914123d244f3f81eb32'),
        'wine_bottles_01.bin': (688000, '3b85db3b871a0392cfcb49ae501e3293'),
        'wine_bottles_01_1k.gltf': (29107, '56ed090c274714cccafefe08f5b9c1a8'),
    },
}


# Alloy rims without tyres (owner 30.11.2026 14:08: "Tak, felgi możesz zrobić z aut"): the rims of three cars of the
# collection, cut out of the cars' own models by salon/felgi_z_aut.mjs (public/assets/cars-src/<car>.glb -> one rim, its
# face to +z, at its real diameter; the car's own vertices, materials and textures). They lie in the repository beside
# the tool (salon/felgi/) and are copied here into Premium/felgi/ - pinned by size and SHA-256, nothing downloaded.
FELGI_SRC = Path(__file__).resolve().parent / "salon" / "felgi"
FELGI = {
    "felga_918.glb": (345744, "5b62fc45d177270a320d0b01ef4e01563fbdfeb8a47effe9d8a467e5f43e6128"),
    "felga_r8.glb": (61852, "49d6f3ac6255ccd78fe4ef5502ff3d93649aea062f1450fc85907d24b230c445"),
    "felga_s4.glb": (94920, "2cbbd133a132ff471407abbefeed1ea622c3a287fed18e7427ea9aed2072f031"),
}


def felgi(dest):
    out = dest / "felgi"
    out.mkdir(parents=True, exist_ok=True)
    for name, (size, digest) in FELGI.items():
        blob = (FELGI_SRC / name).read_bytes()
        if len(blob) != size or sha256(blob).hexdigest() != digest:
            raise RuntimeError(f"rim {name}: size/SHA-256 differs from the 30.11 pin")
        (out / name).write_bytes(blob)
    print(f"BRAX_PREMIUM_FELGI OK rims={len(FELGI)} (cut from the collection's cars)", flush=True)


def fetch(url):
    if not (url.startswith(CDN) or url.startswith(API)):
        raise ValueError("Disallowed source: " + url)
    for attempt in range(4):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
            with urllib.request.urlopen(req, timeout=120) as r:
                return r.read()
        except Exception:
            if attempt == 3:
                raise
            time.sleep(2 * (attempt + 1))


def _matrix(node):
    """The node's local 4x4 (row-major lists)."""
    if "matrix" in node:
        c = node["matrix"]
        return [[c[j * 4 + i] for j in range(4)] for i in range(4)]
    tx, ty, tz = node.get("translation", (0.0, 0.0, 0.0))
    qx, qy, qz, qw = node.get("rotation", (0.0, 0.0, 0.0, 1.0))
    sx, sy, sz = node.get("scale", (1.0, 1.0, 1.0))
    r = [[1 - 2 * (qy * qy + qz * qz), 2 * (qx * qy - qz * qw), 2 * (qx * qz + qy * qw)],
         [2 * (qx * qy + qz * qw), 1 - 2 * (qx * qx + qz * qz), 2 * (qy * qz - qx * qw)],
         [2 * (qx * qz - qy * qw), 2 * (qy * qz + qx * qw), 1 - 2 * (qx * qx + qy * qy)]]
    return [[r[0][0] * sx, r[0][1] * sy, r[0][2] * sz, tx],
            [r[1][0] * sx, r[1][1] * sy, r[1][2] * sz, ty],
            [r[2][0] * sx, r[2][1] * sy, r[2][2] * sz, tz],
            [0.0, 0.0, 0.0, 1.0]]


def pieces(gltf):
    """The set's pieces: (name, node index, bounds lo, bounds hi) of every top-level node with a mesh."""
    out = []
    for index in gltf["scenes"][gltf.get("scene", 0)]["nodes"]:
        node = gltf["nodes"][index]
        if "mesh" not in node:
            continue
        m = _matrix(node)
        lo, hi = [1e30] * 3, [-1e30] * 3
        for prim in gltf["meshes"][node["mesh"]]["primitives"]:
            acc = gltf["accessors"][prim["attributes"]["POSITION"]]
            for x in (acc["min"][0], acc["max"][0]):
                for y in (acc["min"][1], acc["max"][1]):
                    for z in (acc["min"][2], acc["max"][2]):
                        w = [m[i][0] * x + m[i][1] * y + m[i][2] * z + m[i][3] for i in range(3)]
                        lo = [min(a, b) for a, b in zip(lo, w)]
                        hi = [max(a, b) for a, b in zip(hi, w)]
        out.append((node.get("name", "piece%d" % index), index, lo, hi))
    return out


def piece_name(slug, node_name):
    """rock_moss_set_02_rock07 -> rock07; fern_02_a -> a; a LOD suffix dropped."""
    name = node_name
    for prefix in (slug + "_", slug.rsplit("_", 1)[0] + "_"):
        if name.startswith(prefix):
            name = name[len(prefix):]
            break
    return name.replace("_LOD0", "").lower()


def split(slug, out):
    """One .gltf per piece: only that piece's node and mesh, under a root that puts its base centre at the origin."""
    source = json.loads((out / f"{slug}_{RES}.gltf").read_text(encoding="utf-8"))
    written = 0
    for name, index, lo, hi in pieces(source):
        if "_LOD" in name and "_LOD0" not in name:
            continue
        node = dict(source["nodes"][index])
        node.pop("children", None)
        mesh = source["meshes"][node["mesh"]]
        node["mesh"] = 0
        one = dict(source)
        one["meshes"] = [mesh]
        one["nodes"] = [{"name": "BRAXHORN_piece", "children": [1],
                         "translation": [-(lo[0] + hi[0]) * .5, -lo[1], -(lo[2] + hi[2]) * .5]}, node]
        one["scenes"] = [{"nodes": [0]}]
        one["scene"] = 0
        one.pop("animations", None)
        one.pop("skins", None)
        target = out / f"{slug}__{piece_name(slug, name)}.gltf"
        text = json.dumps(one, separators=(",", ":"))
        if not target.exists() or target.read_text(encoding="utf-8") != text:
            target.write_text(text, encoding="utf-8")
        written += 1
    return written


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--dest", type=Path, default=DEST, help="target folder (preview tools use a scratch folder)")
    dest = parser.parse_args().dest
    total = cut = 0
    for slug, files in MODELS.items():
        out = dest / slug
        info = json.loads(fetch(API + slug))["gltf"][RES]["gltf"]
        urls = {info["url"].rsplit("/", 1)[-1]: info["url"]}
        urls.update({rel: item["url"] for rel, item in info["include"].items()})
        if set(urls) != set(files):
            raise RuntimeError(f"Poly Haven {slug} {RES}: file list differs from the 30.11 pin")
        for rel, (size, digest) in files.items():
            if PurePosixPath(rel).is_absolute() or ".." in PurePosixPath(rel).parts:
                raise ValueError("unsafe path " + rel)
            path = out / rel
            blob = path.read_bytes() if path.exists() else None
            if blob is None or len(blob) != size or md5(blob).hexdigest() != digest:
                blob = fetch(urls[rel])
            if len(blob) != size or md5(blob).hexdigest() != digest:
                raise RuntimeError(f"Poly Haven {slug} {rel}: size/MD5 differs from the 30.11 pin")
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(blob)
            total += size
        if slug in SETS:
            cut += split(slug, out)
        print(f"BRAX_PREMIUM_MODEL {slug} {RES} files={len(files)}", flush=True)
    felgi(dest)
    print(f"BRAX_PREMIUM_MODELS OK models={len(MODELS)} pieces={cut} bytes={total} (Powered by Poly Haven, CC0)")


if __name__ == "__main__":
    main()
