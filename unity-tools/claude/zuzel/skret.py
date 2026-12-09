"""MIASTO R1 — żużel: ruchomy przód motorów właściciela (kierownica, widelec, błotnik, tarcza z numerem).

9.12.2026, 04:19 właściciel: „Kurwa kierownica ma się kręcić to chyba proste”. Modele z Meshy to jedna zamknięta siatka
z przodem skręconym na stałe w prawo (35–46°). Tu przód jest wycinany z siatki i obracany z powrotem na wprost wokół osi
skrętu; w grze obraca go BraxVessel (BraxR1Zuzel: węzeł „przod” motoru + koło przednie + tabliczka pod wspólnym zawiasem).

Oś skrętu: przez środek kierownicy (środek odcinka dopasowanego do rury kierownicy) i środek osi przedniego koła — obrót
wokół niej nie przesuwa koła (stoi dalej na posadzce), kierownica obraca się wokół swojego środka jak na główce ramy.
Przód = wierzchołki przed płaszczyzną równoległą do osi skrętu, 6 cm za nią (widelec, błotnik, tarcza, koło), oraz cała
kierownica (wszystko wyżej niż 33 cm nad zerem modelu — nad zbiornikiem nic innego nie ma). Trójkąt należy do przodu, gdy
jego środek jest w przodzie; trójkąty na granicy są cięte po środku główki ramy (rura główki obraca się w sobie).
"""
import json
import math
import struct

import numpy as np

ZA_OSIA = .06          # płaszczyzna cięcia: 6 cm za osią skrętu (główka ramy w środku przodu)
KIEROWNICA_Y = .33     # wszystko wyżej = kierownica z manetkami


def obrot(os, kat):
    """Macierz obrotu 3×3 wokół jednostkowej osi `os` o `kat` (radiany), prawoskrętnie."""
    x, y, z = os; c, s = math.cos(kat), math.sin(kat); C = 1 - c
    return np.array([[c + x * x * C, x * y * C - z * s, x * z * C + y * s],
                     [y * x * C + z * s, c + y * y * C, y * z * C - x * s],
                     [z * x * C - y * s, z * y * C + x * s, c + z * z * C]])


def kierownica(v):
    """Rura kierownicy: punkty powyżej KIEROWNICA_Y, prosta dopasowana PCA; zwraca (środek, kierunek, końce)."""
    p = v[v[:, 1] > KIEROWNICA_Y]
    c = p.mean(0); _, _, w = np.linalg.svd(p - c, full_matrices=False); k = w[0] / np.linalg.norm(w[0])
    t = (p - c) @ k; a, b = c + k * np.percentile(t, 1), c + k * np.percentile(t, 99)
    return (a + b) / 2, k, (a, b)


def os_skretu(v, cf, af):
    """Oś skrętu: przez środek osi przedniego koła i środek kierownicy (jak główka ramy, pochylona ok. 20° do tyłu)."""
    H, _, _ = kierownica(v)
    d = H - cf; d /= np.linalg.norm(d)
    return H, d


def _kat_do_poprzek(wektor, os):
    """Kąt obrotu wokół `os`, po którym `wektor` (kierunek pręta) jest w poprzek motoru (składowa x = 0); najmniejszy z dwóch."""
    najl, kat = 9.0, 0.0
    for k in np.radians(np.arange(-90, 90.01, .05)):
        a = obrot(os, k) @ wektor
        if abs(a[0]) < najl: najl, kat = abs(a[0]), k
    return kat


def wyprostuj(v, cf, af):
    """Przód modelu Meshy nie jest jedną bryłą obróconą wokół główki: kierownica jest skręcona ok. 60° wokół pionu, a widelec
    z błotnikiem ok. 35–49° (nie da się ich wyprostować jednym obrotem — kierownica wyszłaby przekrzywiona albo przesunięta
    w bok). Dlatego dwa obroty: kierownica (wszystko wyżej niż 33 cm) wokół pionu przez swój środek — po nim jest w poprzek
    i pozioma; dolna część przodu (widelec, błotnik, tarcza) wokół osi skrętu przez środek koła — po nim oś koła z goleni jest
    w poprzek. Oba obroty zostawiają na miejscu punkt łączenia przy górnej półce widelca (leży na obu osiach).
    Zwraca (wierzchołki wyprostowane, maska przodu, maska kierownicy, oś skrętu, (R_kier, H), (R_dol, cf), kąty w stopniach)."""
    H, d = os_skretu(v, cf, af)
    _, kdir, _ = kierownica(v)
    pion = np.array([0.0, 1.0, 0.0])
    k_g = _kat_do_poprzek(kdir, pion); R_g = obrot(pion, k_g)
    k_d = _kat_do_poprzek(af, d); R_d = obrot(d, k_d)
    przod = maska_przodu(v, cf, d); gora = przod & (v[:, 1] > KIEROWNICA_Y); dol = przod & ~gora
    w = v.copy()
    w[gora] = (v[gora] - H) @ R_g.T + H
    w[dol] = (v[dol] - cf) @ R_d.T + cf
    return w, przod, gora, d, (R_g, H), (R_d, cf), (math.degrees(-k_g), math.degrees(-k_d))


def maska_przodu(v, cf, d):
    """True dla wierzchołków przodu: przed płaszczyzną cięcia (przód modelu = −x) albo na wysokości kierownicy."""
    # płaszczyzna zawiera oś skrętu i kierunek poprzeczny z; normalna w stronę tyłu motoru (+x)
    n = np.cross(d, [0.0, 0.0, 1.0]); n /= np.linalg.norm(n)
    if n[0] < 0: n = -n
    return ((v - cf) @ n < ZA_OSIA) | (v[:, 1] > KIEROWNICA_Y)


def _glb(sciezka):
    d = open(sciezka, "rb").read(); jl = struct.unpack_from("<I", d, 12)[0]
    j = json.loads(d[20:20 + jl]); b = bytearray(d[20 + jl + 8:20 + jl + 8 + struct.unpack_from("<I", d, 20 + jl)[0]])
    return j, b


def rozdziel(src, dst, v_model, cf, af):
    """GLB motoru (jedna siatka) → dwa węzły: „rama” (bez zmian) i „przod” (wycięty i wyprostowany — `wyprostuj`).
    Tekstury i materiał bez zmian (te same obrazy). Zwraca (trójkątów ramy, trójkątów przodu, wierzchołki po wyprostowaniu)."""
    j, b = _glb(src)
    prym = j["meshes"][0]["primitives"][0]; acc, bvs = j["accessors"], j["bufferViews"]
    typ = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}; ct = {5126: "<f4", 5125: "<u4", 5123: "<u2", 5121: "u1"}

    def czytaj(i):
        a = acc[i]; bv = bvs[a["bufferView"]]
        return np.frombuffer(bytes(b), ct[a["componentType"]], a["count"] * typ[a["type"]], bv.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(a["count"], -1)

    def dodaj(arr, t, cel):
        while len(b) % 4: b.append(0)
        bvs.append({"buffer": 0, "byteOffset": len(b), "byteLength": arr.nbytes, "target": cel}); b.extend(arr.tobytes())
        e = {"bufferView": len(bvs) - 1, "componentType": 5125 if arr.dtype == np.uint32 else 5126, "count": int(arr.shape[0]), "type": t}
        if t == "VEC3" and cel == 34962: e["min"] = arr.min(0).tolist(); e["max"] = arr.max(0).tolist()
        acc.append(e); return len(acc) - 1
    P = czytaj(prym["attributes"]["POSITION"]).astype(float); I = czytaj(prym["indices"]).reshape(-1, 3).astype(np.int64)
    if P.shape != v_model.shape or np.abs(P - v_model).max() > 1e-4: raise ValueError("2K GLB ma inną siatkę niż oryginał")
    w, przod, gora, d, (R_g, H), (R_d, c), katy = wyprostuj(P, cf, af)
    tp = przod[I].sum(1) >= 2                                                       # trójkąt przodu: większość wierzchołków w przodzie
    at = {}
    for k, ia in prym["attributes"].items():
        arr = czytaj(ia).astype("<f4").copy()
        if k == "POSITION": arr = w.astype("<f4")
        elif k in ("NORMAL", "TANGENT"):
            x = arr[:, :3].astype(float)
            x[gora] = x[gora] @ R_g.T; x[przod & ~gora] = x[przod & ~gora] @ R_d.T
            arr[:, :3] = x.astype("<f4")
        at[k] = ia if k not in ("POSITION", "NORMAL", "TANGENT") else dodaj(np.ascontiguousarray(arr), acc[ia]["type"], 34962)
    ir = dodaj(I[~tp].reshape(-1).astype("<u4"), "SCALAR", 34963); ip = dodaj(I[tp].reshape(-1).astype("<u4"), "SCALAR", 34963)
    mat = prym.get("material"); mm = {"material": mat} if mat is not None else {}
    j["meshes"] = [{"name": "rama", "primitives": [{"attributes": dict(prym["attributes"]), "indices": ir, **mm}]},
                   {"name": "przod", "primitives": [{"attributes": at, "indices": ip, **mm}]}]
    j["nodes"] = [{"name": "rama", "mesh": 0}, {"name": "przod", "mesh": 1}]
    j["scenes"] = [{"nodes": [0, 1]}]; j["scene"] = 0
    while len(b) % 4: b.append(0)
    j["buffers"] = [{"byteLength": len(b)}]
    js = json.dumps(j, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4)
    with open(dst, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(js) + len(b))); f.write(struct.pack("<I4s", len(js), b"JSON")); f.write(js)
        f.write(struct.pack("<I4s", len(b), b"BIN\x00")); f.write(bytes(b))
    return int((~tp).sum()), int(tp.sum()), w, d, katy
