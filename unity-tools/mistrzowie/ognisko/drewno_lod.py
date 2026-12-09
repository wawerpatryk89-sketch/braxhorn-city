#!/usr/bin/env python3
"""THE BEACH FIRE'S WOOD (owner 9.12.2026 16:35: "ma być drewnem, powiedziałem" - real wood, not shapes with a bark picture):
Poly Haven's scanned Dead Tree Trunk (CC0, https://polyhaven.com/a/dead_tree_trunk - a fallen trunk 3.05 m long, 0.28 m
thick, 101 802 triangles) for the seats round the fire and the three scanned Dry Branches (CC0,
https://polyhaven.com/a/dry_branches_medium_01, 16 803) for the fire's teepee, and (16:4x, the ring's stones real too) the
five scanned stones of Namaqualand Stones 01 (CC0, https://polyhaven.com/a/namaqualand_stones_01, 70 124), simplified for a
phone the way the track's tyres were (meshoptimizer, the UV seams kept: their own textures fit), in one binary the editor reads:

    node node_modules/gltfpack/cli.js -i dead_tree_trunk_1k.gltf -o kloda_lod.gltf -si 0.06 -noq            (6 108)
    node node_modules/gltfpack/cli.js -i dry_branches_medium_01_1k.gltf -o galezie_lod.gltf -si 0.35 -noq -kn (~2 000 each)
    node node_modules/gltfpack/cli.js -i namaqualand_stones_01_1k.gltf -o kamienie_lod.gltf -si 0.012 -sa -noq -kn (230-530)
    python3 drewno_lod.py kloda_lod.gltf galezie_lod.gltf kamienie_lod.gltf <out .bytes>                    (npm gltfpack@1.3.0)

The textures are the scans' own 4K maps (prepare_assets.py: 'dead_tree_trunk', 'dry_branches_medium_01', 'namaqualand_stones_01').
Format (little-endian): b"DRW1", int32 pieces; per piece: int32 name length, the name (UTF-8), int32 vertices, int32 indices,
then per vertex 8 float32 (position x y z, normal x y z, uv u v - v flipped for Unity), then uint16 indices. Each piece
stands on its lowest point, the middle of its box over the origin (metres), as the scan lies (the trunk along x)."""
import json
import os
import struct
import sys


def czytaj(path):
    g = json.load(open(path))
    base = os.path.dirname(path)
    bufs = [open(os.path.join(base, b["uri"]), "rb").read() for b in g["buffers"]]

    def acc(i):
        a = g["accessors"][i]; v = g["bufferViews"][a["bufferView"]]; b = bufs[v.get("buffer", 0)]
        off = v.get("byteOffset", 0) + a.get("byteOffset", 0)
        n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[a["type"]]; dt = {5126: "f", 5123: "H", 5125: "I"}[a["componentType"]]
        st = v.get("byteStride", 0) or n * struct.calcsize(dt)
        return [struct.unpack_from("<" + dt * n, b, off + k * st) for k in range(a["count"])]

    kawalki = []
    for node in g["nodes"]:
        if "mesh" not in node:
            continue
        assert not any(k in node for k in ("rotation", "scale", "matrix")), "a piece's node is not at rest"
        t = node.get("translation", (0, 0, 0))
        for p in g["meshes"][node["mesh"]]["primitives"]:
            pos = [(x + t[0], y + t[1], z + t[2]) for x, y, z in acc(p["attributes"]["POSITION"])]
            nrm = acc(p["attributes"]["NORMAL"]); uv = acc(p["attributes"]["TEXCOORD_0"]); idx = [i[0] for i in acc(p["indices"])]
            assert len(pos) < 65536
            x0 = min(q[0] for q in pos); x1 = max(q[0] for q in pos); z0 = min(q[2] for q in pos); z1 = max(q[2] for q in pos)
            y0 = min(q[1] for q in pos)
            cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
            pos = [(x - cx, y - y0, z - cz) for x, y, z in pos]
            kawalki.append((node.get("name") or "kloda", pos, nrm, uv, idx))
    return kawalki


def main(kloda, galezie, kamienie, out):
    kawalki = [("kloda",) + k[1:] for k in czytaj(kloda)] + czytaj(galezie) + czytaj(kamienie)
    with open(out, "wb") as f:
        f.write(b"DRW1"); f.write(struct.pack("<i", len(kawalki)))
        for nazwa, pos, nrm, uv, idx in kawalki:
            b = nazwa.encode("utf-8"); f.write(struct.pack("<i", len(b))); f.write(b)
            f.write(struct.pack("<ii", len(pos), len(idx)))
            for p, n, t in zip(pos, nrm, uv):
                f.write(struct.pack("<8f", p[0], p[1], p[2], n[0], n[1], n[2], t[0], 1.0 - t[1]))
            f.write(struct.pack("<%dH" % len(idx), *idx))
            ext = [max(q[i] for q in pos) - min(q[i] for q in pos) for i in range(3)]
            print(os.path.basename(out), nazwa, "%d vertices, %d triangles, %.2f x %.2f x %.2f m" % (len(pos), len(idx) // 3, *ext))


if __name__ == "__main__":
    main(*sys.argv[1:5])
