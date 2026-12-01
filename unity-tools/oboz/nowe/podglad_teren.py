"""OBÓZ — podgląd terenu jak w grze (nie gra): maska podłoża i kępy trawy, w metrach obozu (x wschód, z północ).

Właściciel 1.12, 00:28: „trawa musi być długa, rosnąć trawa, błoto musi być, dużo rzeczy musi być”. Zdjęcia z podglądu
pokazywały gładki piasek, a gra ma ściółkę, błoto przy stanowiskach, żwir przy ścieżkach i murawę Grass Medium. Ten
skrypt liczy to samo co gra:
  - maska podłoża (r = żwir, g = trawnik, b = błoto) jak BraxObozEnvironment.Terrain(), z błotem przy nowych częściach;
  - kępy trawy jak BraxObozVegetation: punkty z VegetationLayout.json + dopełnienie AddLawnGrass (ten sam skrót liczbowy)
    + wyspa ronda; tylko pas przy płocie (dzika trawa z 39c69f3a cofnięta 1.12 na uwagę właściciela).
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
    lay = json.loads((EDITOR / "VegetationLayout.json").read_text("utf8"))
    pts = []
    for p in lay["grass"]:
        x, z = p["x"], p["z"]
        if abs(x) > 138 or abs(z) > 138 or not inside_plot(x, z, 11) or reserved_lawn(x, z, .8):
            continue
        b = bare(x, z)
        if b and not wild(x, z):
            continue
        if any(max(px - x, 0, x - (px + w)) ** 2 + max(py - z, 0, z - (py + h)) ** 2 < 2.25 for px, py, w, h in SCIEZKI):
            continue
        pts.append([x, z, p["yaw"], p["scale"] * (DZIKA_SKALA if b else 1)])
    sp = .9; occ = {(math.floor(x / sp), math.floor(z / sp)) for x, z, _, _ in pts}
    for iz in range(math.floor((CZ - RZ) / sp) - 2, math.ceil((CZ + RZ) / sp) + 3):
        for ix in range(math.floor(-RX / sp) - 2, math.ceil(RX / sp) + 3):
            if (ix, iz) in occ:
                continue
            h = u32(u32((ix + 1000) * 73856093) ^ u32((iz + 1000) * 19349663) ^ 20261104)
            h ^= h >> 13; h = u32(h * 1274126177); h ^= h >> 16
            if (h & 255) < 38:
                continue
            x = (ix + .15 + ((h >> 8) & 255) / 255 * .7) * sp; z = (iz + .15 + ((h >> 16) & 255) / 255 * .7) * sp
            if not inside_plot(x, z, 11) or reserved_lawn(x, z, .8):
                continue
            b = bare(x, z)
            if b and not wild(x, z):
                continue
            if dist_paths(x, z) < 2:
                continue
            pts.append([x, z, (h & 65535) * 360 / 65535, (.72 + ((h >> 24) & 255) / 255 * .34) * (DZIKA_SKALA if b else 1)])
            if b:                                                       # dzika trawa gęstsza (jak AddLawnGrass)
                x2 = x + (.45 if ((h >> 4) & 1) == 0 else -.45); z2 = z + (.45 if ((h >> 5) & 1) == 0 else -.45)
                if wild(x2, z2) and not reserved_lawn(x2, z2, .8):
                    pts.append([x2, z2, ((h >> 7) & 65535) * 360 / 65535, (.80 + ((h >> 18) & 63) / 63 * .30) * DZIKA_SKALA])
    for ix in range(-8, 9):
        for iz in range(-8, 9):
            x, lz = ix * .7, iz * .7
            if x * x + lz * lz > 5.55 ** 2 or x * x + lz * lz < 2.8 ** 2 or (abs(x) < 1.85 and abs(lz) < 2.88):
                continue
            h = u32(u32((ix + 100) * 73856093) ^ u32((iz + 200) * 19349663))
            pts.append([x + .08 * math.sin(ix * 1.7), -94 + lz + .08 * math.cos(iz * 1.7), h % 360, .72 + (h % 27) * .011])
    return [[round(a, 3), round(b, 3), round(c, 1), round(d, 3), 1 + (i & 1)] for i, (a, b, c, d) in enumerate(pts)]


def main():
    out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    teren_glb(out / "teren_mieszany.glb")
    k = kepy()
    (out / "trawa_punkty.json").write_text(json.dumps({"kepy": k}))
    print("teren_mieszany.glb, kępy:", len(k), "dzikie:", sum(1 for p in k if wild(p[0], p[1]) and bare(p[0], p[1])))


if __name__ == "__main__":
    main()
