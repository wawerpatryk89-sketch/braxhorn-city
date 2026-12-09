"""Wycina z podglądu .glb (osiedle/rynek, kit.zapisz_glb) trójkąty w promieniu R od punktów (x, z generatora) — mały plik
do renderu w Blenderze (podglad_blender.py) bez wczytywania całej dzielnicy.  python3 podglad_wytnij.py we.glb wy.glb R x,z [x,z …]"""
import json
import struct
import sys

import numpy as np


def main():
    we, wy, R = sys.argv[1], sys.argv[2], float(sys.argv[3]); pk = np.array([[float(a) for a in s.split(",")] for s in sys.argv[4:]])
    d = open(we, "rb").read(); jl = struct.unpack_from("<I", d, 12)[0]; j = json.loads(d[20:20 + jl]); b = d[20 + jl + 8:]
    acc, bv = j["accessors"], j["bufferViews"]
    typ = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}; ct = {5126: "<f4", 5125: "<u4", 5123: "<u2"}

    def czytaj(i):
        a = acc[i]; v = bv[a["bufferView"]]
        return np.frombuffer(b, ct[a["componentType"]], a["count"] * typ[a["type"]], v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(a["count"], -1)
    buf = bytearray(); nacc, nbv, nmesh, nnode = [], [], [], []

    def dodaj(arr, t, cel):
        while len(buf) % 4: buf.append(0)
        nbv.append({"buffer": 0, "byteOffset": len(buf), "byteLength": arr.nbytes, "target": cel}); buf.extend(arr.tobytes())
        e = {"bufferView": len(nbv) - 1, "componentType": 5125 if arr.dtype == np.uint32 else 5126, "count": int(arr.shape[0]), "type": t}
        if t == "VEC3" and cel == 34962 and arr.dtype != np.uint32: e["min"] = arr.min(0).tolist(); e["max"] = arr.max(0).tolist()
        nacc.append(e); return len(nacc) - 1
    for w in j["nodes"]:
        if "mesh" not in w: continue
        prs = []
        for p in j["meshes"][w["mesh"]]["primitives"]:
            P = czytaj(p["attributes"]["POSITION"]); I = czytaj(p["indices"]).reshape(-1, 3).astype(np.int64)
            xz = np.stack([P[:, 0], -P[:, 2]], 1)                                    # glb: z = −z generatora
            dist = np.min(np.linalg.norm(xz[:, None, :] - pk[None, :, :], axis=2), axis=1)
            T = I[(dist[I] <= R).all(1)]
            if len(T) == 0: continue
            uz = np.unique(T); mapa = np.full(len(P), -1, np.int64); mapa[uz] = np.arange(len(uz))
            at = {}
            for k, ia in p["attributes"].items():
                arr = czytaj(ia)[uz].astype("<f4"); at[k] = dodaj(np.ascontiguousarray(arr), acc[ia]["type"], 34962)
            prs.append({"attributes": at, "indices": dodaj(mapa[T].reshape(-1).astype("<u4"), "SCALAR", 34963)})
        if prs:
            nmesh.append({"primitives": prs}); nnode.append({"name": w["name"], "mesh": len(nmesh) - 1})
    out = {"asset": j["asset"], "scene": 0, "scenes": [{"nodes": list(range(len(nnode)))}], "nodes": nnode, "meshes": nmesh,
           "accessors": nacc, "bufferViews": nbv, "buffers": [{"byteLength": len(buf)}]}
    js = json.dumps(out).encode(); js += b" " * (-len(js) % 4)
    while len(buf) % 4: buf.append(0)
    with open(wy, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(js) + len(buf))); f.write(struct.pack("<I4s", len(js), b"JSON")); f.write(js)
        f.write(struct.pack("<I4s", len(buf), b"BIN\x00")); f.write(bytes(buf))
    print(wy, len(nnode), "węzłów", len(buf) // 1_000_000, "MB")


if __name__ == "__main__":
    main()
