#!/usr/bin/env python3
"""MIASTO MISTRZÓW - stajnia PRL: wykończenie WNĘTRZA auta właściciela teksturami Poly Haven (właściciel 2.12.2026 22:05:
"możesz im zrobić wykończenie w środku z polyheaven, bo on [GPT] nie może tego zrobić. Kierownica ze skóry ... fotele ...
poprawić w środku tylko").

    python3 wnetrze_polyhaven.py AUTO.glb KONFIG.json KATALOG_POLYHAVEN OUT.glb

Zmienia TYLKO materiały wnętrza wymienione w konfiguracji. Nadwozie, szyby, koła, drzwi, animacje i każda pozycja wierzchołka
zostają bajt w bajt (stare dane bufora nie są ruszane - nowe są dopisywane na końcu).
  - materiał wnętrza dostaje kolor, normalną i ORM z Poly Haven (CC0); kolor właściciela zostaje: baseColorFactor =
    kolor auta / średni kolor tekstury, a gdy kolor auta jest jaśniejszy od tekstury - kopia obrazu koloru w tym odcieniu;
  - część wnętrza bez UV (prawie wszystkie: GPT oddał je bez UV i bez normalnych) dostaje UV z rzutu pudełkowego w prawdziwych
    metrach (kafel tekstury = jej prawdziwy rozmiar) i normalne wygładzone do 40 stopni; te same trójkąty w tych samych
    miejscach, tylko zapisane bez indeksów; część, która UV już ma (wkładki foteli), zostaje nietknięta;
  - "wezly": część o podanej nazwie dostaje własny nowy materiał (kierownica: skóra) - inne części jej starego materiału
    (zegary, pedały) zostają jak były.
Tekstury: pliki <id>_diff_1k.jpg, <id>_nor_gl_1k.jpg, <id>_arm_1k.jpg z api.polyhaven.com/files/<id> (md5 z API), wstawione
do pliku bez ponownej kompresji. ARM Poly Haven = AO/chropowatość/metal = układ ORM glTF."""
import json
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image

KAT = {5126: "<f4", 5123: "<u2", 5125: "<u4", 5121: "<u1"}
ILE = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}


def wczytaj(p):
    b = Path(p).read_bytes()
    assert b[:4] == b"glTF"
    n = struct.unpack_from("<I", b, 12)[0]
    j = json.loads(b[20:20 + n]); o = 20 + n
    return j, bytearray(b[o + 8:o + 8 + struct.unpack_from("<I", b, o)[0]])


def akcesor(j, bin_, i):
    a = j["accessors"][i]; bv = j["bufferViews"][a["bufferView"]]
    dt = np.dtype(KAT[a["componentType"]]); k = ILE[a["type"]]
    off = bv.get("byteOffset", 0) + a.get("byteOffset", 0); st = bv.get("byteStride", 0)
    if st and st != dt.itemsize * k:
        raw = np.frombuffer(bin_, np.uint8, count=st * a["count"], offset=off).reshape(a["count"], st)[:, :dt.itemsize * k]
        return np.frombuffer(raw.tobytes(), dt).reshape(a["count"], k).copy()
    return np.frombuffer(bin_, dt, count=a["count"] * k, offset=off).reshape(a["count"], k).copy()


def widok(j, bin_, dane, target=None):
    while len(bin_) % 4: bin_.append(0)
    v = {"buffer": 0, "byteOffset": len(bin_), "byteLength": len(dane)}
    if target: v["target"] = target
    bin_ += dane; j["bufferViews"].append(v)
    return len(j["bufferViews"]) - 1


def nowy_akcesor(j, bin_, tab, typ, minmax=False):
    tab = np.ascontiguousarray(tab, "<f4")
    a = {"bufferView": widok(j, bin_, tab.tobytes(), 34962), "componentType": 5126, "count": len(tab), "type": typ}
    if minmax: a["min"] = tab.min(0).tolist(); a["max"] = tab.max(0).tolist()
    j["accessors"].append(a)
    return len(j["accessors"]) - 1


def bez_indeksow(P, I, skala, kafel, zagiecie=40.0):
    """te same trójkąty bez indeksów: pozycje (bez zmian), normalne wygładzone do `zagiecie` stopni, UV z rzutu pudełkowego"""
    T = P[I.reshape(-1, 3)]                                      # (n, 3, 3)
    fn = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); pole = np.linalg.norm(fn, axis=1)
    ok = pole > 1e-14; T, fn, pole = T[ok], fn[ok], pole[ok]
    fu = fn / pole[:, None]
    # normalne: wierzchołki zespawane po pozycji; do rogu wchodzą ściany przy tym wierzchołku odchylone najwyżej o `zagiecie`
    _, idx = np.unique(np.round(T.reshape(-1, 3) / max(1e-9, np.ptp(P, axis=0).max()) * 1e5).astype(np.int64), axis=0, return_inverse=True)
    idx = idx.reshape(-1, 3); cosz = np.cos(np.radians(zagiecie))
    przy = {}
    for f in range(len(T)):
        for k in range(3): przy.setdefault(int(idx[f, k]), []).append(f)
    N = np.empty_like(T)
    for f in range(len(T)):
        for k in range(3):
            s = np.array(przy[int(idx[f, k])]); m = s[fu[s] @ fu[f] >= cosz]
            v = fn[m].sum(0); d = np.linalg.norm(v)
            N[f, k] = v / d if d > 1e-20 else fu[f]
    # UV: oś ściany (jej normalnej) wybiera rzut; metry prawdziwego auta / rozmiar kafla tekstury
    os_ = np.abs(fu).argmax(1); U = np.empty((len(T), 3, 2), np.float32)
    for o, (a, b) in enumerate(((2, 1), (0, 2), (0, 1))):
        m = os_ == o
        U[m, :, 0] = T[m][:, :, a] * skala / kafel; U[m, :, 1] = T[m][:, :, b] * skala / kafel
    return T.reshape(-1, 3), N.reshape(-1, 3), U.reshape(-1, 2)


def main(src, cfg_p, ph, out):
    j, bin_ = wczytaj(src); cfg = json.loads(Path(cfg_p).read_text(encoding="utf-8")); ph = Path(ph)
    j.setdefault("images", []); j.setdefault("textures", []); j.setdefault("samplers", [])
    j["samplers"].append({"magFilter": 9729, "minFilter": 9987, "wrapS": 10497, "wrapT": 10497}); smp = len(j["samplers"]) - 1
    tex = {}

    def tekstura(ident):
        if ident not in tex:
            t = {}
            for co in ("diff", "nor_gl", "arm"):
                f = ph / ("%s_%s_1k.jpg" % (ident, co))
                j["images"].append({"bufferView": widok(j, bin_, f.read_bytes()), "mimeType": "image/jpeg", "name": "polyhaven_" + f.stem})
                j["textures"].append({"source": len(j["images"]) - 1, "sampler": smp, "name": "polyhaven_" + f.stem}); t[co] = len(j["textures"]) - 1
            a = (np.asarray(Image.open(ph / (ident + "_diff_1k.jpg")).convert("RGB"), np.float64) / 255.0)
            t["sredni"] = np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4).mean((0, 1))
            tex[ident] = t
        return tex[ident]

    jasne = {}

    def rozjasniona(ident, kolor):
        """kolor właściciela JAŚNIEJSZY niż tekstura (baseColorFactor nie może przekroczyć 1): kopia obrazu koloru przemnożona
        tak, żeby jej średnia była kolorem właściciela (liniowo, obcięte do 1), JPEG 92 - jedyny obraz zapisywany od nowa"""
        klucz = (ident, tuple(round(float(x), 4) for x in kolor[:3]))
        if klucz not in jasne:
            import io
            t = tekstura(ident); a = np.asarray(Image.open(ph / (ident + "_diff_1k.jpg")).convert("RGB"), np.float64) / 255.0
            lin = np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4) * (np.asarray(kolor[:3], float) / t["sredni"])
            lin = np.clip(lin, 0.0, 1.0); srgb = np.where(lin <= 0.0031308, lin * 12.92, 1.055 * lin ** (1 / 2.4) - 0.055)
            buf = io.BytesIO(); Image.fromarray((srgb * 255 + 0.5).astype(np.uint8)).save(buf, "JPEG", quality=92, subsampling=0)
            nazwa_ = "polyhaven_%s_diff_1k_odcien_%02x%02x%02x" % ((ident,) + tuple(int(x * 255) for x in klucz[1]))
            j["images"].append({"bufferView": widok(j, bin_, buf.getvalue()), "mimeType": "image/jpeg", "name": nazwa_})
            j["textures"].append({"source": len(j["images"]) - 1, "sampler": smp, "name": nazwa_}); jasne[klucz] = len(j["textures"]) - 1
        return jasne[klucz]

    def ubierz(mat, ident, kolor):
        t = tekstura(ident); pbr = mat.setdefault("pbrMetallicRoughness", {})
        stos = np.asarray(kolor[:3], float) / t["sredni"]
        if stos.max() > 1.0:
            pbr["baseColorFactor"] = [1.0, 1.0, 1.0, 1.0]; pbr["baseColorTexture"] = {"index": rozjasniona(ident, kolor)}
        else:
            pbr["baseColorFactor"] = [round(float(x), 4) for x in stos] + [1.0]; pbr["baseColorTexture"] = {"index": t["diff"]}
        pbr["metallicRoughnessTexture"] = {"index": t["arm"]}
        pbr["metallicFactor"] = 1.0; pbr["roughnessFactor"] = 1.0
        mat["normalTexture"] = {"index": t["nor_gl"]}; mat["occlusionTexture"] = {"index": t["arm"]}
        mat.setdefault("extras", {})["polyhaven"] = {"id": ident, "licencja": "CC0", "kolor_wlasciciela": [round(float(x), 4) for x in kolor[:3]]}

    def kolor_auta(m):
        """kolor materiału właściciela: mnożnik, a gdy materiał ma już własny obraz koloru (Maluch: tkanina zrobiona przez
        GPT) - mnożnik razy średni kolor tego obrazu; inaczej jego brąz wyszedłby biały"""
        import io
        pbr = m.get("pbrMetallicRoughness", {}); k = np.asarray(pbr.get("baseColorFactor", [1, 1, 1, 1])[:3], float)
        if "baseColorTexture" in pbr:
            im = j["images"][j["textures"][pbr["baseColorTexture"]["index"]]["source"]]; bv = j["bufferViews"][im["bufferView"]]
            a = np.asarray(Image.open(io.BytesIO(bytes(bin_[bv.get("byteOffset", 0):bv.get("byteOffset", 0) + bv["byteLength"]]))).convert("RGB"), np.float64) / 255.0
            k = k * np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4).mean((0, 1))
        return k.tolist()

    mats = j["materials"]; nazwa = {m.get("name"): i for i, m in enumerate(mats)}; raport = []
    kafel = {}
    for mn, c in cfg["materialy"].items():
        if mn not in nazwa: raise SystemExit("brak materiału w modelu: " + mn)
        m = mats[nazwa[mn]]; kol = c.get("kolor") or kolor_auta(m)
        ubierz(m, c["tekstura"], kol); kafel[nazwa[mn]] = c["kafel"]
    wezel_mat = {}
    for wn, c in cfg.get("wezly", {}).items():
        mats.append({"name": c["material"], "doubleSided": True}); ubierz(mats[-1], c["tekstura"], c["kolor"])
        wezel_mat[wn] = len(mats) - 1; kafel[len(mats) - 1] = c["kafel"]
    zrobione = set()
    for n in j["nodes"]:
        if "mesh" not in n: continue
        for pr in j["meshes"][n["mesh"]]["primitives"]:
            if n.get("name") in wezel_mat: pr["material"] = wezel_mat[n["name"]]
            mi = pr.get("material")
            if mi not in kafel or id(pr) in zrobione: continue
            zrobione.add(id(pr))
            if "TEXCOORD_0" in pr["attributes"]:
                raport.append((mats[mi]["name"], n.get("name"), "UV właściciela - bez zmian")); continue
            P = akcesor(j, bin_, pr["attributes"]["POSITION"]).astype(np.float64)
            I = akcesor(j, bin_, pr["indices"]).ravel() if "indices" in pr else np.arange(len(P))
            V, N, U = bez_indeksow(P, I, cfg["dlugosc"], kafel[mi])
            pr["attributes"] = {"POSITION": nowy_akcesor(j, bin_, V, "VEC3", True), "NORMAL": nowy_akcesor(j, bin_, N, "VEC3"), "TEXCOORD_0": nowy_akcesor(j, bin_, U, "VEC2")}
            pr.pop("indices", None)
            raport.append((mats[mi]["name"], n.get("name"), "%d trójkątów, UV i normalne dopisane" % (len(V) // 3)))
    j.setdefault("asset", {}).setdefault("extras", {})["wnetrze_polyhaven"] = {
        "kto": "wykonawca Claude, 2.12.2026, na polecenie właściciela (22:05) - tylko materiały wnętrza",
        "tekstury": sorted(tex), "licencja": "Poly Haven CC0", "czesci": len(raport)}
    while len(bin_) % 4: bin_.append(0)
    j["buffers"][0]["byteLength"] = len(bin_)
    js = json.dumps(j, ensure_ascii=False, separators=(",", ":")).encode("utf-8"); js += b" " * (-len(js) % 4)
    Path(out).write_bytes(b"glTF" + struct.pack("<II", 2, 28 + len(js) + len(bin_)) + struct.pack("<I", len(js)) + b"JSON" + js + struct.pack("<I", len(bin_)) + b"BIN\0" + bytes(bin_))
    for r in raport: print("WNETRZE %-34s %-28s %s" % r)
    print("WNETRZE gotowe: %s  części=%d  tekstury=%s  plik=%.1f MB" % (out, len(raport), sorted(tex), Path(out).stat().st_size / 1e6))


if __name__ == "__main__":
    main(*sys.argv[1:5])
