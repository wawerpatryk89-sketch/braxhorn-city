"""MIASTO R1 (10.12) — kontrola migotania naklejek w całym osiedlu: trójkąty materiałów z naklejką (paleta 'nakl') vs inne materiały o tym samym zwrocie
bliżej niż 2 cm, z nakładaniem w rzucie. Czyta osiedle.glb (kit.zapisz_glb: węzeł = grupa/materiał).
    python3 qa/migotanie_naklejek.py /tmp/os_gen/osiedle.glb   (plik z osiedle.py; wynik: pary materiałów i pole w m²)
"""
import json, struct, sys, collections
import numpy as np
from scipy.spatial import cKDTree
from shapely.geometry import Polygon
sys.path.insert(0, str(__import__("pathlib").Path(__file__).resolve().parents[1] / "osiedle_bdg"))
import paleta
d = open(sys.argv[1], "rb").read(); jl = struct.unpack_from("<I", d, 12)[0]; j = json.loads(d[20:20 + jl]); b = d[20 + jl + 8:]
acc, bv = j["accessors"], j["bufferViews"]; typ = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}; ct = {5126: "<f4", 5125: "<u4", 5123: "<u2"}
def czytaj(i):
    a = acc[i]; v = bv[a["bufferView"]]
    return np.frombuffer(b, ct[a["componentType"]], a["count"] * typ[a["type"]], v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(a["count"], -1)
mats = [m.get("name") for m in j.get("materials", [])]
T, M = [], []
for w in j["nodes"]:
    if "mesh" not in w: continue
    for p in j["meshes"][w["mesh"]]["primitives"]:
        V = czytaj(p["attributes"]["POSITION"]).astype(float); I = czytaj(p["indices"]).reshape(-1, 3)
        nm = w.get("name", "").split("|")[-1]
        T.append(V[I]); M += [nm] * len(I)
T = np.concatenate(T); M = np.array(M)
N = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); A = np.linalg.norm(N, axis=1); ok = A > 1e-6
T, M, N = T[ok], M[ok], N[ok] / A[ok, None]
C = T.mean(1); kd = cKDTree(C)
nakl = {k for k, v in paleta.P.items() if v.get("nakl")}
zle = collections.Counter(); gdzie = {}
for k in np.where(np.isin(M, list(nakl)))[0]:
    p, n = T[k], N[k]; r = max(np.linalg.norm(p - C[k], axis=1)) + 3.0
    e1 = (p[1] - p[0]) / np.linalg.norm(p[1] - p[0]); e2 = np.cross(n, e1); P1 = Polygon([(q @ e1, q @ e2) for q in p])
    for i in kd.query_ball_point(C[k], r):
        if M[i] == M[k] or N[i] @ n < .999: continue
        if np.max(np.abs(T[i] @ n - p[0] @ n)) > .02: continue
        P2 = Polygon([(q @ e1, q @ e2) for q in T[i]])
        if P2.is_valid:
            a = P1.intersection(P2).area
            if a > .002: key = (M[k], M[i]); zle[key] += a; gdzie[key] = C[k].round(1)
for k, v in sorted(zle.items(), key=lambda x: -x[1]): print(k, round(v, 3), gdzie[k])
print("par", len(zle))
