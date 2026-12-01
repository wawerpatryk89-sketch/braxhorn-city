"""OBÓZ — podgląd terenu jak w grze (nie gra): maska podłoża i kępy trawy, w metrach obozu (x wschód, z północ).

Właściciel 1.12, 00:28: „trawa musi być długa, rosnąć trawa, błoto musi być, dużo rzeczy musi być”. Zdjęcia z podglądu
pokazywały gładki piasek, a gra ma ściółkę, błoto przy stanowiskach, żwir przy ścieżkach i murawę Grass Medium. Ten
skrypt liczy to samo co gra:
  - maska podłoża (r = żwir, g = trawnik, b = błoto) jak BraxObozEnvironment.Terrain(), z błotem przy nowych częściach;
  - kępy trawy: od 1.12 (20:13) gra nie ma żadnych kęp — trawnik przy płocie to zielona tekstura podłoża.
Szum Perlina jest tu własny (Unity ma swój), więc plamy błota leżą podobnie, nie identycznie.

Użycie: python3 podglad_teren.py <katalog_wyjścia>   → teren_mieszany.glb, trawa_punkty.json
"""
import json
import math
import struct
import sys
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[3]
EDITOR = ROOT / "unity-city/Assets/Editor/Oboz"
RX, RZ, CZ, GATE_Z = 90.0, 103.0, -22.0, -125.0
DZIKA_SKALA = 1.55

# BraxObozEnvironment.PathRectangles(): (x, y, w, h) jak Rect
SCIEZKI = [(24.6, -122, 2.8, 49), (5, -122.4, 22, 2.8), (5.9, -140, 1.8, 18), (0, -78.4, 27, 2.8), (-1.2, -77, 2.4, 54),
           (-1.2, -25, 19.2, 2.4), (16.8, -24, 2.4, 42), (-1.2, 15.6, 19.2, 2.4), (-1.2, 16, 2.4, 41), (-51.5, -41, 2.5, 28),
           (-56.5, -19.2, 11.5, 2.4), (-56.5, -37.2, 11.5, 2.4), (-50.5, -28, 50.5, 2.4), (-68, -61, 68, 2.4), (-47, -78, 47, 2.4),
           (18, -4.5, 28, 2.4), (44, -4.5, 2.4, 49), (0, 39, 18, 2.4), (-26.5, 37.8, 26.5, 2.4),
           (-59.2, -60, 2.4, 17.2), (-67.2, -45.2, 10.4, 2.4), (-67.2, -46.5, 2.4, 2.5), (-32.7, -91.2, 2.4, 32.6),
           (-41.2, -77, 2.4, 2.5), (-26.2, -77, 2.4, 7), (-48.2, -91.2, 24.4, 2.4), (-48.2, -90, 2.4, 2), (-26.2, -90, 2.4, 2)]
STANOWISKA = [(-23, 15), (-12, 51), (12, 51), (0, -5), (-23, -40), (23, -40), (-40, 34)]
GOLA_ZIEMIA = [(-23, 15), (23, 15), (0, -5), (-23, -40), (23, -40), (-40, 34)]

PLAN = json.loads((EDITOR / "CampusLayout.json").read_text("utf8"))


def inside_plot(x, z, m=0.0):
    rx, rz = RX - m, RZ - m
    a, b = x / rx, (z - CZ) / rz
    return a * a + b * b <= 1


def fence_distance(x, z):
    a, b = x / RX, (z - CZ) / RZ
    return abs(math.sqrt(a * a + b * b) - 1) * min(RX, RZ)


def _w(x, z, zones, m):
    return any(abs(x - r["x"]) <= r["width"] * .5 + m and abs(z - r["z"]) <= r["depth"] * .5 + m for r in zones)


def reserved(x, z, m):
    if _w(x, z, PLAN["clearances"], m):
        return True
    norm = math.sqrt((x / RX) ** 2 + ((z - CZ) / RZ) ** 2); radial = abs(norm - 1) * min(RX, RZ)
    return (radial < 10.5 + m if norm <= 1 else radial < 1.5 + m) or (abs(z - GATE_Z) < m + 2 and abs(x) < 12.5 + m)


def reserved_lawn(x, z, m):
    return reserved(x, z, m) or _w(x, z, PLAN["lawnClearances"], m)


def wild(x, z):
    return _w(x, z, PLAN.get("wildGrass") or [], 0)


def bare(x, z):
    return any(math.hypot(x - a, z - b) < 17 for a, b in GOLA_ZIEMIA) or fence_distance(x, z) > 22


def dist_paths(x, z):
    d = 1e9
    for px, py, w, h in SCIEZKI:
        dx = max(px - x, 0, x - (px + w)); dz = max(py - z, 0, z - (py + h)); d = min(d, math.hypot(dx, dz))
    return d


# --- szum Perlina 2D (własny, deterministyczny) --------------------------------------------------------------------
_P = np.random.RandomState(20261104).permutation(256); _P = np.concatenate([_P, _P])


def perlin(x, y):
    xi, yi = int(math.floor(x)) & 255, int(math.floor(y)) & 255
    xf, yf = x - math.floor(x), y - math.floor(y)
    f = lambda t: t * t * t * (t * (t * 6 - 15) + 10)
    def gr(h, x, y):
        h &= 3
        return (x if h & 1 == 0 else -x) + (y if h & 2 == 0 else -y)
    u, v = f(xf), f(yf)
    aa, ab, ba, bb = _P[_P[xi] + yi], _P[_P[xi] + yi + 1], _P[_P[xi + 1] + yi], _P[_P[xi + 1] + yi + 1]
    x1 = gr(aa, xf, yf) + u * (gr(ba, xf - 1, yf) - gr(aa, xf, yf))
    x2 = gr(ab, xf, yf - 1) + u * (gr(bb, xf - 1, yf - 1) - gr(ab, xf, yf - 1))
    return min(1, max(0, (x1 + v * (x2 - x1)) * .5 + .5))


def smooth(a, b, t):
    t = min(1, max(0, t)); return t * t * (3 - 2 * t)


def inv(a, b, v):
    return 0.0 if a == b else min(1, max(0, (v - a) / (b - a)))


def maska(px, pz):
    """(żwir, trawnik, błoto) jak BraxObozEnvironment.Terrain()."""
    channel = abs(px - 135)
    distance = dist_paths(px, pz)
    noise = perlin(px * .17 + 123.4, pz * .17 + 456.7)
    shoulder = 1 - smooth(0, 1, inv(.3, 3.2 + noise * 1.8, distance))
    bank = 1 - smooth(0, 1, inv(3.5, 7 + noise * 2, channel))
    edge_lawn = smooth(0, 1, inv(19, 8, fence_distance(px, pz)))
    lawn = min(1, max(0, edge_lawn * (.45 + .32 * noise)))
    wear = 1 - smooth(0, 1, inv(.9, 4.2, distance))
    work = 0.0
    for sx, sz in STANOWISKA:
        work = max(work, 1 - smooth(0, 1, inv(7, 19, math.hypot(px - sx, pz - sz))))
    pdx = max(46.2 - px, 0, px - 56.8); pdz = max(-52.5 - pz, 0, pz - 28.5)
    work = max(work, 1 - smooth(0, 1, inv(.4, (4.5 if px < 52 else 2.2) + noise * 1.6, math.hypot(pdx, pdz))))
    work = max(work, 1 - smooth(0, 1, inv(14.5, 17.5 + noise * 2, math.hypot(px + 54, pz - 5))))
    work = max(work, 1 - smooth(0, 1, inv(2, 6.5 + noise * 1.5, math.hypot(px - 44, pz + 57.5))))
    stream = (1 - smooth(0, 1, inv(5.5, 11, channel))) * (.28 + .18 * (1 - noise))
    mud = min(1, max(0, max(work * (.68 + .2 * noise), wear * (.4 + .35 * noise)) + stream))
    gravel = max(shoulder, bank) * (1 - mud * .7)
    return gravel, lawn * (1 - mud), mud


def teren_glb(out, x0=-140, x1=140, z0=-140, z1=140, krok=1.0):
    nx = int((x1 - x0) / krok) + 1; nz = int((z1 - z0) / krok) + 1
    pos, col, uv = [], [], []
    for j in range(nz):
        for i in range(nx):
            x, z = x0 + i * krok, z0 + j * krok
            pos.append((x, 0.0, -z)); col.append(maska(x, z) + (1.0,)); uv.append((x, z))
    idx = []
    for j in range(nz - 1):
        for i in range(nx - 1):
            a = j * nx + i; b = a + 1; c = a + nx; d = c + 1
            idx += [a, b, c, b, d, c]
    nrm = [(0.0, 1.0, 0.0)] * len(pos)
    bufs = [np.asarray(pos, np.float32).tobytes(), np.asarray(nrm, np.float32).tobytes(), np.asarray(uv, np.float32).tobytes(),
            np.asarray(col, np.float32).tobytes(), np.asarray(idx, np.uint32).tobytes()]
    off, views = 0, []
    for k, bb in enumerate(bufs):
        views.append({"buffer": 0, "byteOffset": off, "byteLength": len(bb), **({"target": 34963} if k == 4 else {"target": 34962})})
        off += len(bb)
    p = np.asarray(pos, np.float32)
    acc = [{"bufferView": 0, "componentType": 5126, "count": len(pos), "type": "VEC3", "min": p.min(0).tolist(), "max": p.max(0).tolist()},
           {"bufferView": 1, "componentType": 5126, "count": len(pos), "type": "VEC3"},
           {"bufferView": 2, "componentType": 5126, "count": len(pos), "type": "VEC2"},
           {"bufferView": 3, "componentType": 5126, "count": len(pos), "type": "VEC4"},
           {"bufferView": 4, "componentType": 5125, "count": len(idx), "type": "SCALAR"}]
    gl = {"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": [0]}], "nodes": [{"mesh": 0, "name": "teren|teren_mieszany"}],
          "meshes": [{"name": "teren|teren_mieszany", "primitives": [{"attributes": {"POSITION": 0, "NORMAL": 1, "TEXCOORD_0": 2, "COLOR_0": 3}, "indices": 4}]}],
          "buffers": [{"byteLength": off}], "bufferViews": views, "accessors": acc}
    js = json.dumps(gl).encode(); js += b" " * ((4 - len(js) % 4) % 4)
    bin_ = b"".join(bufs); bin_ += b"\0" * ((4 - len(bin_) % 4) % 4)
    with open(out, "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(bin_)))
        f.write(struct.pack("<II", len(js), 0x4E4F534A)); f.write(js)
        f.write(struct.pack("<II", len(bin_), 0x004E4942)); f.write(bin_)


def u32(v):
    return v & 0xFFFFFFFF


def kepy():
    """Właściciel 1.12, 20:13: „te kępy trawy … wypierdol, ich nie chcę” — gra nie stawia żadnych kęp Grass Medium
    (BraxObozVegetation: rozsiane_kępy=0 kępy_ronda=0). Trawnik to tekstura podłoża (kanał g maski), więc pusto."""
    return []


def main():
    out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    teren_glb(out / "teren_mieszany.glb")
    k = kepy()
    (out / "trawa_punkty.json").write_text(json.dumps({"kepy": k}))
    print("teren_mieszany.glb, kępy:", len(k))


if __name__ == "__main__":
    main()
