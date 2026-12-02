#!/usr/bin/env python3
"""bake dir (low.glb + kolor/normal/rough/alfa png) -> one GLB like Tripo's: one mesh, one material (base colour RGBA with
the glass in the alpha, normal, metallic-roughness). python3 muzeum_glb.py BAKE_DIR OUT.glb"""
import sys
import numpy as np, trimesh
from PIL import Image
d, out = sys.argv[1], sys.argv[2]
sys.path.insert(0, "/home/claude/braxhorn-city/unity-tools/mistrzowie/klady"); sys.dont_write_bytecode = True
import json, struct
from pathlib import Path
b = Path(d + "/low.glb").read_bytes(); jl = struct.unpack("<I", b[12:16])[0]; g = json.loads(b[20:20 + jl]); bo = 20 + jl + 8
def acc(i):
    a_ = g["accessors"][i]; v = g["bufferViews"][a_["bufferView"]]
    nn = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a_["type"]]
    dt = {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}[a_["componentType"]]
    x = np.frombuffer(b, dt, a_["count"] * nn, bo + v.get("byteOffset", 0) + a_.get("byteOffset", 0))
    return x.reshape(a_["count"], nn) if nn > 1 else x
Ps, Ns, Us, Is = [], [], [], []; off = 0
for mesh in g["meshes"]:
    for pr in mesh["primitives"]:
        P = acc(pr["attributes"]["POSITION"]); Ps.append(P); Ns.append(acc(pr["attributes"]["NORMAL"])); Us.append(acc(pr["attributes"]["TEXCOORD_0"]))
        Is.append(acc(pr["indices"]).reshape(-1, 3).astype(np.int64) + off); off += len(P)
P, N, UV, I = np.concatenate(Ps), np.concatenate(Ns), np.concatenate(Us).copy(), np.concatenate(Is)
UV[:, 1] = 1 - UV[:, 1]                                    # (trimesh's v up)
if "--odwroc" in sys.argv:                                  # front to +z (180 deg about y, no mirror)
    P = P * [-1, 1, -1]; N = N * [-1, 1, -1]
m = trimesh.Trimesh(vertices=P, faces=I, process=False)
k = Image.open(d + "/kolor.png").convert("RGB"); a = Image.open(d + "/alfa.png").convert("L")
base = Image.merge("RGBA", (*k.split(), a))
n = Image.open(d + "/normal.png").convert("RGB")
r = np.asarray(Image.open(d + "/rough.png").convert("L"))
mr = np.stack([np.full_like(r, 255), r, np.zeros_like(r)], -1)
mat = trimesh.visual.material.PBRMaterial(baseColorTexture=base, normalTexture=n, metallicRoughnessTexture=Image.fromarray(mr),
                                          metallicFactor=1.0, roughnessFactor=1.0, alphaMode="MASK", alphaCutoff=.5)
m.visual = trimesh.visual.TextureVisuals(uv=UV, material=mat); m.vertex_normals = N
m.export(out, include_normals=True)
print("ok", out, len(m.faces))
