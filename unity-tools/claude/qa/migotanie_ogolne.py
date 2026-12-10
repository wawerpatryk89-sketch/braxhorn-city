"""MIASTO R1 (10.12) — kontrola migotania w całej dzielnicy (osiedle.glb albo rynek.glb z kit.zapisz_glb): pary trójkątów
RÓŻNYCH materiałów o tym samym zwrocie (cos > 0,999), w płaszczyznach bliżej niż 2 cm, nakładające się w rzucie (pole > 0,005 m²).
Kubełki: kierunek normalnej × płaszczyzna co 2 cm × komórka 6 m — porównania tylko w kubełku i sąsiednich płaszczyznach.

    python3 qa/migotanie_ogolne.py /tmp/os_gen/osiedle.glb [ile_wierszy]
Wynik: pary materiałów z sumą pól par trójkątów w m² (nakładające się kopie liczą się wielokrotnie — to ranking, nie pole
rzeczywiste) i największym pojedynczym nakładaniem (pole, punkt w układzie pliku .glb: x, y, −z generatora)."""
import collections
import json
import struct
import sys

import numpy as np
from shapely.geometry import Polygon


def wczytaj(plik):
    d = open(plik, "rb").read(); jl = struct.unpack_from("<I", d, 12)[0]; j = json.loads(d[20:20 + jl]); b = d[20 + jl + 8:]
    acc, bv = j["accessors"], j["bufferViews"]; typ = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}; ct = {5126: "<f4", 5125: "<u4", 5123: "<u2"}

    def czytaj(i):
        a = acc[i]; v = bv[a["bufferView"]]
        return np.frombuffer(b, ct[a["componentType"]], a["count"] * typ[a["type"]], v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(a["count"], -1)
    T, M, G = [], [], []
    for w in j["nodes"]:
        if "mesh" not in w: continue
        g, m = (w.get("name", "").split("|") + [""])[:2]
        for p in j["meshes"][w["mesh"]]["primitives"]:
            V = czytaj(p["attributes"]["POSITION"]).astype(float); I = czytaj(p["indices"]).reshape(-1, 3)
            T.append(V[I]); M += [m] * len(I); G += [g] * len(I)
    return np.concatenate(T), np.array(M), np.array(G)


def main():
    T, M, G = wczytaj(sys.argv[1]); ile = int(sys.argv[2]) if len(sys.argv) > 2 else 40
    N = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); A = np.linalg.norm(N, axis=1); ok = A > 2e-4
    T, M, G, N = T[ok], M[ok], G[ok], N[ok] / A[ok, None]
    C = T.mean(1); Dp = np.einsum("ij,ij->i", T[:, 0], N)
    kn = np.round(N * 200).astype(np.int64)                   # kierunek (ok. 0,3°)
    kd = np.floor(Dp / .02).astype(np.int64)                   # płaszczyzna co 2 cm
    kc = np.floor(C / 6.0).astype(np.int64)                    # komórka 6 m
    kub = collections.defaultdict(list)
    for i in range(len(T)):
        kub[(kn[i, 0], kn[i, 1], kn[i, 2], kd[i], kc[i, 0], kc[i, 1], kc[i, 2])].append(i)
    zle = collections.Counter(); gdzie = {}
    for (a, b, c, dd, x, y, z), ii in kub.items():
        jj = []
        for d2 in (dd, dd + 1):
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    for dz in (-1, 0, 1):
                        jj += kub.get((a, b, c, d2, x + dx, y + dy, z + dz), [])
        if len(jj) < 2: continue
        for i in ii:
            n = N[i]; e1 = T[i, 1] - T[i, 0]; e1 /= np.linalg.norm(e1); e2 = np.cross(n, e1)
            P1 = None
            for k in jj:
                if k <= i and kd[k] == dd: continue
                if M[k] == M[i] or N[k] @ n < .999 or abs(Dp[k] - Dp[i]) > .02: continue
                lo1, hi1 = T[i].min(0), T[i].max(0); lo2, hi2 = T[k].min(0), T[k].max(0)
                if np.any(lo1 > hi2 + .001) or np.any(lo2 > hi1 + .001): continue
                if P1 is None: P1 = Polygon([(q @ e1, q @ e2) for q in T[i]])
                P2 = Polygon([(q @ e1, q @ e2) for q in T[k]])
                if not (P1.is_valid and P2.is_valid): continue
                pole = P1.intersection(P2).area
                if pole > .005:
                    key = tuple(sorted((M[i], M[k]))); zle[key] += pole
                    if pole > gdzie.get(key, (0,))[0]: gdzie[key] = (round(pole, 2), C[i].round(1).tolist())
    for k, v in sorted(zle.items(), key=lambda x: -x[1])[:ile]:
        print("%-28s %-28s %8.2f m²  %s" % (k[0], k[1], v, gdzie[k]))
    print("par materiałów:", len(zle), " pole razem: %.1f m²" % sum(zle.values()))


if __name__ == "__main__":
    main()
