#!/usr/bin/env python3
"""MIASTO MISTRZÓW - stajnia PRL: katalog aut właściciela zrobionych z GPT (wersje do gry z auto_gpt_do_gry.py) dla gry.

    python3 katalog_stajni.py KATALOG_Z_AUTAMI AUTA.json

AUTA.json (ten folder, stajnia_auta.json): kolejność i nazwy aut. Dla każdego auta czyta gotowy <klucz>.glb i <klucz>.json i
zapisuje do KATALOG_Z_AUTAMI:
  - auta.json   (czyta go BraxChampionsStajniaAuta: wymiary, węzły kół, drzwi kierowcy i ich oś, strona kierowcy),
  - katalog.json (czyta go salon/przygotuj_auta_salonu.py: lista plików do wyjęcia tekstur i spakowania).
Z pliku auta, bez zgadywania:
  - koła: węzły *_Spin / *Wheel_Pivot / *_SPIN, które mają siatki (jego osie obrotu), przednie = z > 0;
  - drzwi kierowcy: przedni zawias po stronie kierownicy; oś i kierunek otwierania z JEGO animacji drzwi (największe
    wychylenie względem pozycji spoczynkowej), przeliczone na układ Unity (glTFast: x, -y, -z, w);
  - skala w grze: jego auta są przy prawdziwej długości wyższe i szersze niż wzór. Kształt zostaje jego; auto staje w skali
    (szer/szer_wzoru * dach/dach_wzoru)^(-1/3) (0.85-1.0): objętość prawdziwego auta, dach na wysokości przy postaci. Dach i
    szerokość z największej siatki blachy: 97% powierzchni patrzącej w górę / 98% bocznej (bez koguta, anteny, lusterek)."""
import json
import math
import re
import struct
import sys
from pathlib import Path

import numpy as np


def wczytaj(p):
    b = Path(p).read_bytes(); n = struct.unpack_from("<I", b, 12)[0]; j = json.loads(b[20:20 + n]); o = 20 + n
    return j, b[o + 8:o + 8 + struct.unpack_from("<I", b, o)[0]]


def q_mat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def lokalna(n):
    if "matrix" in n: return np.array(n["matrix"], float).reshape(4, 4).T
    m = np.eye(4); m[:3, :3] = q_mat(n.get("rotation", [0, 0, 0, 1])) @ np.diag(n.get("scale", [1, 1, 1])); m[:3, 3] = n.get("translation", [0, 0, 0])
    return m


def dane(j, bin_, i):
    """an accessor's numbers (float / unsigned, any stride)"""
    a = j["accessors"][i]; bv = j["bufferViews"][a["bufferView"]]
    typ = {5126: "<f4", 5125: "<u4", 5123: "<u2", 5121: "u1"}[a["componentType"]]; n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    o = bv.get("byteOffset", 0) + a.get("byteOffset", 0); krok = bv.get("byteStride", 0); roz = np.dtype(typ).itemsize * n
    if krok and krok != roz:
        raw = np.frombuffer(bin_, "u1", count=krok * (a["count"] - 1) + roz, offset=o)
        raw = np.lib.stride_tricks.as_strided(raw, (a["count"], roz), (krok, 1))
        return np.ascontiguousarray(raw).view(typ).reshape(a["count"], n)
    return np.frombuffer(bin_, typ, count=a["count"] * n, offset=o).reshape(a["count"], n)


def dach(j, bin_, S):
    """(the roof's height, the body's width) of the car's biggest painted mesh: the level under which 97 % of its upward
    area lies and the width inside which 98 % of its sideways area lies - no beacon, aerial or mirrors"""
    naj = None
    for i, n in enumerate(j["nodes"]):
        if "mesh" not in n: continue
        for pr in j["meshes"][n["mesh"]]["primitives"]:
            ile = j["accessors"][pr["indices"]]["count"] if "indices" in pr else j["accessors"][pr["attributes"]["POSITION"]]["count"]
            if naj is None or ile > naj[0]: naj = (ile, i, pr)
    _, i, pr = naj; M = S(i)
    v = dane(j, bin_, pr["attributes"]["POSITION"]).astype(float) @ M[:3, :3].T + M[:3, 3]
    f = dane(j, bin_, pr["indices"]).reshape(-1, 3).astype(np.int64) if "indices" in pr else np.arange(len(v)).reshape(-1, 3)
    t = v[f]; n = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); pole = np.linalg.norm(n, axis=1) / 2
    n = n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]; c = t.mean(1)
    def kwantyl(w, maska, q):
        o = np.argsort(w[maska]); cs = np.cumsum(pole[maska][o]); return float(w[maska][o][np.searchsorted(cs, q * cs[-1])])
    return kwantyl(c[:, 1], np.abs(n[:, 1]) > .85, .97), 2 * kwantyl(np.abs(c[:, 0]), np.abs(n[:, 0]) > .85, .98)


def skala(szer, wys, szer_wzoru, wys_wzoru):
    """the car's scale in the game: its real volume with his proportions (never bigger than its real length)"""
    return float(min(1.0, max(0.85, (szer / szer_wzoru * wys / wys_wzoru) ** (-1.0 / 3.0))))


def q_mul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return np.array([aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz])


def auto(glb):
    j, bin_ = wczytaj(glb); N = j["nodes"]; rodzic = {}
    for i, n in enumerate(N):
        for c in n.get("children", []): rodzic[c] = i
    swiat = {}
    def S(i):
        if i not in swiat: swiat[i] = (S(rodzic[i]) if i in rodzic else np.eye(4)) @ lokalna(N[i])
        return swiat[i]
    def siatki(i):
        return ([i] if "mesh" in N[i] else []) + [x for c in N[i].get("children", []) for x in siatki(c)]
    def srodek(i):
        lo, hi = np.full(3, 1e9), np.full(3, -1e9)
        for s in siatki(i):
            for pr in j["meshes"][N[s]["mesh"]]["primitives"]:
                a = j["accessors"][pr["attributes"]["POSITION"]]; mn, mx = a["min"], a["max"]
                c = np.array([[x, y, z, 1] for x in (mn[0], mx[0]) for y in (mn[1], mx[1]) for z in (mn[2], mx[2])]) @ S(s).T
                lo = np.minimum(lo, c[:, :3].min(0)); hi = np.maximum(hi, c[:, :3].max(0))
        return (lo + hi) / 2, hi - lo
    wz = re.compile(r"(_spin|wheel_pivot)$", re.I)
    kola = [i for i, n in enumerate(N) if wz.search(n.get("name", "")) and siatki(i)]
    kola = [i for i in kola if not any(k != i and k in zstepni(N, i) for k in kola)]
    opis = []
    for i in kola:
        c, r = srodek(i); opis.append({"wezel": N[i]["name"], "srodek": [round(float(v), 4) for v in c], "srednica": round(float(max(r[1], r[2])), 4)})
    opis.sort(key=lambda k: (-k["srodek"][2], k["srodek"][0]))
    kier = next((i for i, n in enumerate(N) if re.search(r"steering_wheel", n.get("name", ""), re.I) and siatki(i)), None)
    kx = float(srodek(kier)[0][0]) if kier is not None else 0.3                   # glTF +x = the car's left (Unity -x)
    # the driver's door: a front hinge on the steering wheel's side; its axis from his own door animation
    drzwi, os_ = "", [0.0, 0.0, 0.0]
    zawiasy = [i for i, n in enumerate(N) if re.search(r"hinge", n.get("name", ""), re.I) and not re.search(r"rear|cargo", n.get("name", ""), re.I)]
    zawiasy = [i for i in zawiasy if float(srodek(i)[0][0]) * kx > 0] if kx else zawiasy
    if zawiasy:
        d = max(zawiasy, key=lambda i: float(srodek(i)[0][2])); drzwi = N[d]["name"]; rest = np.array(N[d].get("rotation", [0, 0, 0, 1]), float)
        inv = rest * np.array([-1, -1, -1, 1]); naj = (0.0, None)
        for an in j.get("animations", []):
            for ch in an["channels"]:
                if ch["target"].get("node") != d or ch["target"]["path"] != "rotation": continue
                a = j["accessors"][an["samplers"][ch["sampler"]]["output"]]; bv = j["bufferViews"][a["bufferView"]]
                q = np.frombuffer(bin_, "<f4", count=a["count"] * 4, offset=bv.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, 4)
                for k in q:
                    dq = q_mul(inv, k.astype(float)); dq = dq if dq[3] >= 0 else -dq
                    kat = 2 * math.degrees(math.acos(min(1.0, abs(float(dq[3])))))
                    if kat > naj[0]: naj = (kat, dq[:3] / max(1e-12, np.linalg.norm(dq[:3])))
        if naj[1] is not None and naj[0] > 5.0:
            ax, ay, az = naj[1]
            # Unity (glTFast) turns the same way about (ax, -ay, -az); the game opens with a NEGATIVE angle about doorAxis
            os_ = [round(float(-ax), 5), round(float(ay), 5), round(float(az), 5)]
        else:
            drzwi = ""
    wys_dachu, szer_blachy = dach(j, bin_, S)
    return {"dach": round(wys_dachu, 3), "blacha": round(szer_blachy, 3), "kola": opis, "kierowcaLewy": kx >= 0, "drzwi": drzwi, "drzwiOs": os_, "animacje": [a.get("name") for a in j.get("animations", [])],
            "trojkaty": sum((j["accessors"][p["indices"]]["count"] if "indices" in p else j["accessors"][p["attributes"]["POSITION"]]["count"]) // 3 for n in N if "mesh" in n for p in j["meshes"][n["mesh"]]["primitives"])}


def zstepni(N, i):
    out = set()
    for c in N[i].get("children", []): out.add(c); out |= zstepni(N, c)
    return out


def main(d, lista):
    d = Path(d); L = json.loads(Path(lista).read_text(encoding="utf-8")); auta = []; kat = {"cel": L["cel"], "auta": {}}
    for a in L["auta"]:
        k = a["plik"]; m = json.loads((d / (k + ".json")).read_text(encoding="utf-8")); g = auto(d / (k + ".glb"))
        przod = [x for x in g["kola"] if x["srodek"][2] > 0]; tyl = [x for x in g["kola"] if x["srodek"][2] <= 0]
        if len(g["kola"]) != 4 or len(przod) != 2: raise SystemExit("KATALOG_STAJNI %s: koła %s" % (k, [x["wezel"] for x in g["kola"]]))
        s = skala(g["blacha"], g["dach"], a["prawdziweSzerokosc"], a["prawdziweWysokosc"]) if a.get("prawdziweSzerokosc") else 1.0
        rozstaw = float(np.mean([x["srodek"][2] for x in przod]) - np.mean([x["srodek"][2] for x in tyl])) * s
        for x in g["kola"]: x["srednica"] *= s
        w = {"plik": k, "nazwa": a["nazwa"], "wzor": a["wzor"], "dlugosc": round(m["dlugosc"] * s, 3), "szerokosc": round(m["szerokosc"] * s, 3),
             "wysokosc": round(m["wysokosc"] * s, 3), "dach": round(g["dach"] * s, 3), "skala": round(s, 4), "rozstawOsi": round(rozstaw, 3),
             "vmax": a["vmax"], "silnikTyl": bool(a.get("silnikTyl")), "kola": [x["wezel"] for x in g["kola"]], "kolaPrzod": [x["wezel"] for x in przod],
             "srednicaKola": round(float(np.mean([x["srednica"] for x in g["kola"]])), 3), "kierowcaLewy": g["kierowcaLewy"], "drzwi": g["drzwi"], "drzwiOs": g["drzwiOs"],
             "trojkaty": g["trojkaty"], "trojkatyLod1": m.get("trojkatyLod1", 0), "trojkatyLod2": m.get("trojkatyLod2", 0)}
        auta.append(w); kat["auta"][k] = {"nazwa": a["nazwa"], "zrodlo": m.get("zrodlo"), "dlugosc": w["dlugosc"], "skala": w["skala"], "trojkaty": g["trojkaty"], "trojkatyLod1": m.get("trojkatyLod1", 0), "animacje": g["animacje"]}
        print("KATALOG_STAJNI %-26s %s skala %.3f: dł. %.2f m, dach %.2f m, rozstaw osi %.2f m, koło %.2f m, trójkąty %d / %d, drzwi kierowcy %s oś %s" % (k, a["nazwa"], s, w["dlugosc"], w["dach"], rozstaw, w["srednicaKola"], g["trojkaty"], w["trojkatyLod1"], g["drzwi"] or "-", g["drzwiOs"]))
    (d / "auta.json").write_text(json.dumps({"cel": L["cel"], "auta": auta}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    (d / "katalog.json").write_text(json.dumps(kat, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
