#!/usr/bin/env python3
"""MIASTO MISTRZÓW - salon: delikatna poprawka auta właściciela (2.12.2026 22:55 "nie możesz sam tego jakoś poprawić tak
delikatnie? Żeby nie popsuć?"): część wnętrza, która wystaje przez przednią szybę na maskę, cofnięta ZA szybę.

    python3 cofnij_za_szybe.py AUTO.glb WYNIK.glb "NAZWA WĘZŁA CZĘŚCI" "NAZWA MATERIAŁU SZYBY" [--margines 0.02] [--oslona "Front |,Coachwork |,..."]

Shooting Brake BX10012: górna poduszka deski rozdzielczej ("Dashboard | leather pad and fascia") sięgała 15-20 cm przed
dolną krawędź szyby i leżała jasną plamą na masce. Zmieniane są WYŁĄCZNIE współrzędne tych wierzchołków tej części, które
leżą przed szybą (albo przed jej dolną krawędzią) I NIE MAJĄ nad sobą blachy (maski, podszybia) - czyli widać je z zewnątrz:
zostają dosunięte do powierzchni szyby od środka (margines 2 cm). To, co schowane pod blachą, zostaje jak było. Liczba
wierzchołków, trójkąty, UV, normalne, materiały, pozostałe części i cała reszta pliku - bajt w bajt jak były (zmiana w
miejscu, w tym samym buforze). Przód auta = +z świata pliku."""
import json
import struct
import sys
from pathlib import Path

import numpy as np


def czytaj(p):
    b = Path(p).read_bytes(); n = struct.unpack_from("<I", b, 12)[0]; j = json.loads(b[20:20 + n]); o = 20 + n
    m = struct.unpack_from("<I", b, o)[0]
    return j, bytearray(b[o + 8:o + 8 + m])


def zapisz(p, j, bin_):
    js = json.dumps(j, ensure_ascii=False, separators=(",", ":")).encode("utf-8"); js += b" " * (-len(js) % 4)
    bin_ = bytes(bin_) + b"\0" * (-len(bin_) % 4)
    Path(p).write_bytes(b"glTF" + struct.pack("<II", 2, 28 + len(js) + len(bin_)) + struct.pack("<I", len(js)) + b"JSON" + js + struct.pack("<I", len(bin_)) + b"BIN\0" + bin_)


def q_mat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def lokalna(n):
    if "matrix" in n: return np.array(n["matrix"], float).reshape(4, 4).T
    m = np.eye(4); m[:3, :3] = q_mat(n.get("rotation", [0, 0, 0, 1])) @ np.diag(n.get("scale", [1, 1, 1])); m[:3, 3] = n.get("translation", [0, 0, 0])
    return m


def swiat(j, i):
    rodzic = {c: k for k, n in enumerate(j["nodes"]) for c in n.get("children", [])}
    M = lokalna(j["nodes"][i])
    while i in rodzic: i = rodzic[i]; M = lokalna(j["nodes"][i]) @ M
    return M


DT = {5126: ("<f4", 1.0), 5122: ("<i2", 32767.0), 5123: ("<u2", 65535.0), 5120: ("i1", 127.0), 5121: ("u1", 255.0)}


def pozycje(j, bin_, acc):
    """(the accessor's raw numbers as a writable view, the factor to floats)"""
    a = j["accessors"][acc]; bv = j["bufferViews"][a["bufferView"]]; typ, pelna = DT[a["componentType"]]
    o = bv.get("byteOffset", 0) + a.get("byteOffset", 0); roz = np.dtype(typ).itemsize * 3; krok = bv.get("byteStride") or roz
    raw = np.frombuffer(bin_, "u1", count=krok * (a["count"] - 1) + roz, offset=o)
    widok = np.lib.stride_tricks.as_strided(raw, (a["count"], roz), (krok, 1), writeable=True)
    return widok, typ, (1.0 / pelna if a.get("normalized") else 1.0)


def powierzchnia_szyby(S):
    """the windshield as z(x, y): per 5 cm strip of x a line z = a + b*y through the glass' lower 25 cm, and its lower edge"""
    pasy = {}
    for k in np.unique(np.round(S[:, 0] / .05).astype(int)):
        w = S[np.round(S[:, 0] / .05).astype(int) == k]; dol = float(w[:, 1].min()); w = w[w[:, 1] < dol + .25]
        if len(w) < 4 or np.ptp(w[:, 1]) < .03: continue
        b, a = np.polyfit(w[:, 1], w[:, 2], 1); pasy[int(k)] = (float(a), float(b), dol)
    if not pasy: raise SystemExit("COFNIJ: nie znaleziono dolnej części przedniej szyby")
    klucze = np.array(sorted(pasy))
    def z(x, y):
        a, b, dol = pasy[int(klucze[np.argmin(np.abs(klucze - round(x / .05)))])]
        return a + b * max(y, dol)
    return z


OSLONA = ("Front |", "Coachwork |", "Canopy | window sill")
PROG = 0.015                 # a vertex less than 1.5 cm over the line is not touched (seams at the dash ends: millimetres, unseen)


def trojkaty(j, bin_, i):
    """a node's triangles in the world (every primitive)"""
    M = swiat(j, i); T = []
    for pr in j["meshes"][j["nodes"][i]["mesh"]]["primitives"]:
        w, typ, f = pozycje(j, bin_, pr["attributes"]["POSITION"])
        P = np.ascontiguousarray(w).view(typ).reshape(-1, 3).astype(float) * f @ M[:3, :3].T + M[:3, 3]
        a = j["accessors"][pr["indices"]]; bv = j["bufferViews"][a["bufferView"]]
        I = np.frombuffer(bin_, {5125: "<u4", 5123: "<u2", 5121: "u1"}[a["componentType"]], count=a["count"], offset=bv.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, 3)
        T.append(P[I.astype(np.int64)])
    return np.concatenate(T)


def pod_blacha(P, T):
    """for each point: is there a triangle of T straight above it (a ray up: +y)?"""
    lo = T[:, :, [0, 2]].min(1); hi = T[:, :, [0, 2]].max(1); wynik = np.zeros(len(P), bool)
    for k, p in enumerate(P):
        t = T[(lo[:, 0] <= p[0]) & (hi[:, 0] >= p[0]) & (lo[:, 1] <= p[2]) & (hi[:, 1] >= p[2])]
        if not len(t): continue
        a, b, c = t[:, 0], t[:, 1], t[:, 2]; d = ((b[:, 2] - c[:, 2]) * (a[:, 0] - c[:, 0]) + (c[:, 0] - b[:, 0]) * (a[:, 2] - c[:, 2]))
        ok = np.abs(d) > 1e-12; d = np.where(ok, d, 1.0)
        u = ((b[:, 2] - c[:, 2]) * (p[0] - c[:, 0]) + (c[:, 0] - b[:, 0]) * (p[2] - c[:, 2])) / d
        v = ((c[:, 2] - a[:, 2]) * (p[0] - c[:, 0]) + (a[:, 0] - c[:, 0]) * (p[2] - c[:, 2])) / d
        w = 1 - u - v; trafia = ok & (u >= 0) & (v >= 0) & (w >= 0)
        y = u * a[:, 1] + v * b[:, 1] + w * c[:, 1]
        wynik[k] = bool((trafia & (y > p[1] + .003)).any())
    return wynik


def main(src, out, czesc, szklo, margines=0.02, oslona=OSLONA):
    j, bin_ = czytaj(src); N = j["nodes"]
    # the windshield: the glass primitive's vertices in the front half of the car (world)
    S = []
    for i, n in enumerate(N):
        if "mesh" not in n: continue
        for pr in j["meshes"][n["mesh"]]["primitives"]:
            if j["materials"][pr.get("material", 0)]["name"] != szklo: continue
            w, typ, f = pozycje(j, bin_, pr["attributes"]["POSITION"]); M = swiat(j, i)
            S.append(np.ascontiguousarray(w).view(typ).reshape(-1, 3).astype(float) * f @ M[:3, :3].T + M[:3, 3])
    if not S: raise SystemExit("COFNIJ: brak szyby o materiale " + szklo)
    S = np.concatenate(S); S = S[S[:, 2] > 0]
    z_szyby = powierzchnia_szyby(S)
    i = next((k for k, n in enumerate(N) if n.get("name") == czesc and "mesh" in n), None)
    if i is None: raise SystemExit("COFNIJ: brak części " + czesc)
    blacha = np.concatenate([trojkaty(j, bin_, k) for k, n in enumerate(N) if "mesh" in n and k != i and n.get("name", "").startswith(tuple(oslona))])
    M = swiat(j, i); Mi = np.linalg.inv(M); razem = 0; najdalej = 0.0
    for pr in j["meshes"][N[i]["mesh"]]["primitives"]:
        acc = pr["attributes"]["POSITION"]; w, typ, f = pozycje(j, bin_, acc)
        L = np.ascontiguousarray(w).view(typ).reshape(-1, 3).astype(float) * f; P = L @ M[:3, :3].T + M[:3, 3]
        granica = np.array([z_szyby(x, y) for x, y, _ in P]) - margines
        zle = P[:, 2] > granica + PROG
        if zle.any(): zle[zle] = ~pod_blacha(P[zle], blacha)                 # hidden under the bonnet / cowl: left as it is
        if not zle.any(): continue
        najdalej = max(najdalej, float((P[zle, 2] - granica[zle]).max())); P[zle, 2] = granica[zle]
        L2 = P @ Mi[:3, :3].T + Mi[:3, 3]; nowe = np.ascontiguousarray(w).view(typ).reshape(-1, 3).copy()
        if typ == "<f4": nowe[zle] = L2[zle]
        else:
            info = np.iinfo(np.dtype(typ)); nowe[zle] = np.clip(np.round(L2[zle] / f), info.min, info.max).astype(typ)
        w[:] = nowe.view("u1").reshape(w.shape)
        a = j["accessors"][acc]; a["min"] = [v.item() for v in nowe.min(0)]; a["max"] = [v.item() for v in nowe.max(0)]
        razem += int(zle.sum())
        print("COFNIJ %s | %s: %d z %d wierzchołków dosunięte za szybę" % (czesc, j["materials"][pr.get("material", 0)]["name"], int(zle.sum()), len(P)))
    if not razem: raise SystemExit("COFNIJ: nic nie wystaje - plik nie zapisany")
    zapisz(out, j, bin_)
    print("COFNIJ %s -> %s: %d wierzchołków, najdalej wystawało %.3f m" % (Path(src).name, Path(out).name, razem, najdalej))
    return razem


if __name__ == "__main__":
    a = [x for x in sys.argv[1:] if not x.startswith("--")]
    main(a[0], a[1], a[2], a[3], float(sys.argv[sys.argv.index("--margines") + 1]) if "--margines" in sys.argv else 0.02,
         tuple(sys.argv[sys.argv.index("--oslona") + 1].split(",")) if "--oslona" in sys.argv else OSLONA)
