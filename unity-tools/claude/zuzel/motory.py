#!/usr/bin/env python3
"""MIASTO R1 — motory żużlowe właściciela: pomiar osi, koła i tabliczka z numerem w układzie każdego motoru, numery,
wersje 2K na telefon. Modeli właściciela NIE przerabia (siatka i 30 tys. trójkątów bez zmian; wersja na telefon ma tylko
mniejsze obrazy tekstur — właściciel 8.12, 23:50: „Zachowujemy 4K na komputer, a 2K wchodzi do gry… na telefon”).

8.12.2026, 23:49 właściciel: „Trzeba dorobić koła… każdy ma swój numerek… Z przodu robisz mu numerek”; 9.12, 00:00:
„4 motory starczą”; 00:03: „motory mają być… tyle, ile powinno być w żużlu, zapełnione w parku maszyn i numerację im
porobić z przodu… Żeby się różniły numerami”.

    motory.py <katalog z plikami Meshy właściciela> <katalog tekstur Poly Haven> <wyjście jawne> <wyjście prywatne>

Wyjście jawne (Assets/Source/Claude/Zuzel — moje koła, skany CC0, liczby): zuzel_kola_<kolor>.glb (dwa koła i tabliczka
w układzie motoru), numery/nr_NN.png, zuzel_ustawienie.json. Wyjście prywatne (do zaszyfrowanej paczki, nigdy jawnie w
repo): motor_<kolor>.glb i kask_<kolor>.glb z teksturami 2K.
"""
import io
import json
import math
import struct
import sys
from pathlib import Path

import numpy as np

import kola as K
import skret as SK

MOTORY = {"zolty": "Meshy_AI_Braxhorn_City_89_Motocross_Bike_20261208_texture_remesh_tri.glb",
          "niebieski": "Meshy_AI_Braxhorn_City_Blue_Racer_20261208_texture_remesh_tri.glb",
          "czerwony": "Meshy_AI_Braxhorn_City_Racer_20261208_texture_remesh_tri.glb",
          "zielony": "Meshy_AI_Braxhorn_City_Racer_20261208_texture_remesh_tri__1_.glb"}
KASKI = {"niebieski": "Meshy_AI_Blue_Bull_Motocross_Helmet_20261207_texture_remesh_tri.glb",
         "czerwony": "Meshy_AI_Bull_Rush_Helmet_20261208_texture_remesh_tri.glb",
         "pomaranczowy": "Meshy_AI_Bullstorm_Helmet_20261208_texture_remesh_tri.glb",
         "zielony": "Meshy_AI_Neon_Bull_Rider_20261208_texture_remesh_tri.glb"}
# czwórmecz: 4 drużyny, w każdym biegu po jednym zawodniku z drużyny (4 kolory na torze); numery 1–16 i rezerwowi 17–20
DRUZYNY = ("czerwony", "niebieski", "zielony", "zolty")
KASK_DRUZYNY = {"czerwony": "czerwony", "niebieski": "niebieski", "zielony": "zielony", "zolty": "pomaranczowy"}   # żółtego kasku nie ma
TABLICA = (.22, .17)            # tabliczka z numerem: szerokość × wysokość (m)


def numery_druzyny(k):
    """Numery zawodników drużyny k (0–3): czterech podstawowych i rezerwowy."""
    return [4 * k + 1, 4 * k + 2, 4 * k + 3, 4 * k + 4, 17 + k]


def glb_wczytaj(sciezka):
    d = Path(sciezka).read_bytes(); jl = struct.unpack_from("<I", d, 12)[0]
    return json.loads(d[20:20 + jl]), d[20 + jl + 8:]


def siatka(sciezka):
    j, b = glb_wczytaj(sciezka)
    def acc(i):
        a = j["accessors"][i]; bv = j["bufferViews"][a["bufferView"]]
        n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]; dt = {5126: "<f4", 5125: "<u4", 5123: "<u2", 5121: "u1"}[a["componentType"]]
        return np.frombuffer(b, dt, a["count"] * n, bv.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, n)
    p = j["meshes"][0]["primitives"][0]
    return acc(p["attributes"]["POSITION"]).astype(float), acc(p["indices"]).reshape(-1, 3).astype(int)


def _dwa_skupiska(p, it=20):
    c = np.array([p[p[:, 2].argmin()], p[p[:, 2].argmax()]], float)
    for _ in range(it):
        k = ((p[:, None, [0, 2]] - c[None, :, [0, 2]]) ** 2).sum(2).argmin(1)
        for i in (0, 1):
            if (k == i).any(): c[i] = p[k == i].mean(0)
    return [p[k == 0], p[k == 1]]


def osie(v):
    """Z siatki motoru (przód = −x, góra = +y): środek i kierunek osi przedniej (końce goleni widelca), środek osi tylnej
    (końce wahacza)."""
    kon = []
    for p in _dwa_skupiska(v[(v[:, 0] < -0.56) & (v[:, 1] < -0.30)]):
        dol = p[p[:, 1] < p[:, 1].min() + .09]
        kon.append(np.array([dol[:, 0].mean(), dol[:, 1].min() + .045, dol[:, 2].mean()]))
    kon.sort(key=lambda c: c[2])
    p = v[(v[:, 0] > 0.74) & (v[:, 1] < -0.17) & (v[:, 1] > -0.38)]
    tyl = (p[p[:, 2] < 0].mean(0) + p[p[:, 2] > 0].mean(0)) / 2
    cf = (kon[0] + kon[1]) / 2; af = kon[1] - kon[0]; af[1] = 0; af /= np.linalg.norm(af)
    return cf, af, tyl


def miejsce_tablicy(v, cf, af):
    """Tabliczka z numerem na przedniej tarczy motoru (pod kierownicą, nad błotnikiem). Tarcza to najdalej wysunięta,
    prawie płaska powierzchnia w pasie 20–34 cm nad zerem modelu: w paskach bocznych po 3 cm brany jest punkt najdalej
    do przodu, tarcza = najdłuższy ciąg pasków o podobnym wysunięciu (±4,5 cm od mediany); tabliczka staje w jego środku,
    1 cm przed powierzchnią, obrócona jak tarcza i odchylona 18° do góry."""
    fwd = np.cross(af, [0, 1, 0]); fwd /= np.linalg.norm(fwd)
    if fwd[0] > 0: fwd = -fwd
    d = v - cf; lat = d @ af; fr = d @ fwd; y = v[:, 1]
    m = (y > .20) & (y < .34) & (fr > -.3)
    paski = []
    for l0 in np.arange(-.45, .36, .03):
        mm = m & (lat >= l0) & (lat < l0 + .03)
        if mm.sum() > 2: paski.append((l0 + .015, float(fr[mm].max())))
    med = float(np.median([f for _, f in paski])); ciag, naj = [], []
    for l, f in paski:
        if abs(f - med) < .045 and (not ciag or l - ciag[-1][0] < .031): ciag.append((l, f))
        else:
            if len(ciag) > len(naj): naj = ciag
            ciag = [(l, f)] if abs(f - med) < .045 else []
    if len(ciag) > len(naj): naj = ciag
    L = np.array([l for l, _ in naj]); F = np.array([f for _, f in naj])
    nach, wyraz = np.polyfit(L, F, 1) if len(L) > 2 else (0.0, float(F.mean()))
    lc = float((L.min() + L.max()) / 2); fc = float(nach * lc + wyraz)
    # 9.12: przód wyprostowany (skret.py) — tarcza jest na wprost, w płaszczyźnie koła: tabliczka na środku (oś koła), na
    # najdalej wysuniętej powierzchni tarczy w pasie ±10 cm od środka
    mm = m & (np.abs(lat) < .10)
    if mm.sum() > 3: lc, nach, fc = 0.0, 0.0, float(fr[mm].max())
    nh = fwd - af * nach; nh /= np.linalg.norm(nh)
    n = nh * math.cos(math.radians(18)) + np.array([0, 1., 0]) * math.sin(math.radians(18))
    bok = af - n * (af @ n); bok /= np.linalg.norm(bok); gora = np.cross(n, bok)
    if gora[1] < 0: gora = -gora
    sr = cf + af * lc + fwd * (fc + .012); sr[1] = .265
    return sr, n, bok, gora


def miejsca_jezdzca(v, cf, cr, Rf, Rr):
    """Siodło i końce kierownicy w układzie jazdy (motor stoi na obu kołach): [do przodu od środka między kołami, w górę od
    posadzki, w PRAWO od osi motoru] w metrach. Model ma przód w −x i prawą stronę w −z. 9.12: liczone na modelu
    z wyprostowanym przodem (skret.py) — kierownica w poprzek, uchwyty symetrycznie (końce rury kierownicy, 6 cm do środka)."""
    fi = math.atan2((cr[1] - Rr) - (cf[1] - Rf), cr[0] - cf[0]); c, s = math.cos(-fi), math.sin(-fi)
    obr = lambda p: np.array([p[0] * c - p[1] * s, p[0] * s + p[1] * c])
    P = np.stack([v[:, 0] * c - v[:, 1] * s, v[:, 0] * s + v[:, 1] * c], axis=1)
    f2, r2 = obr(cf), obr(cr); grunt = r2[1] - Rr; sr = (f2[0] + r2[0]) / 2
    f = -(P[:, 0] - sr); u = P[:, 1] - grunt; pr = -v[:, 2]
    m = (np.abs(pr) < .06) & (f > -.25) & (f < -.05)                                       # siodło za zbiornikiem
    siodlo = [-.15, float(u[m].max()), 0.0]
    gora = u > u.max() - .25
    mp = gora & (pr > .2); ip = pr[mp] > pr[mp].max() - .1                                  # 10 cm końca rury = manetka
    ml = gora & (pr < -.2); il = pr[ml] < pr[ml].min() + .1
    prawy = [float(f[mp][ip].mean()), float(u[mp][ip].mean()), float(pr[mp][ip].mean())]
    lewy = [float(f[ml][il].mean()), float(u[ml][il].mean()), float(pr[ml][il].mean())]
    return {"rozstaw_osi": round(float(abs(f2[0] - r2[0])), 3), "siodlo": [round(x, 3) for x in siodlo], "uchwyt_prawy": [round(x, 3) for x in prawy],
            "uchwyt_lewy": [round(x, 3) for x in lewy], "wysokosc": round(float(u.max()), 3)}


def tablica_bryla():
    """Płytka 22 × 17 cm ze ściętymi narożnikami; przód z numerem (UV 0..1), tył biały (UV w białym marginesie)."""
    B = K.Bryla(); w, h = TABLICA[0] / 2, TABLICA[1] / 2; s = .03
    obr = [(-w + s, -h), (w - s, -h), (w, -h + s), (w, h - s), (w - s, h), (-w + s, h), (-w, h - s), (-w, -h + s)]
    v = [(0., 0., 0.)] + [(x, y, 0.) for x, y in obr]; uv = [(.5, .5)] + [((x + w) / (2 * w), 1 - (y + h) / (2 * h)) for x, y in obr]
    idx = [i for k in range(8) for i in (0, 1 + k, 1 + (k + 1) % 8)]
    B.dodaj("tablica", v, [(0, 0, 1.)] * 9, uv, idx)
    B.dodaj("tablica", [(x, y, -.004) for x, y, _ in v], [(0, 0, -1.)] * 9, [(.03, .03)] * 9, [i for k in range(8) for i in (0, 1 + (k + 1) % 8, 1 + k)])
    return B


def numer_png(nr, px=(512, 396)):
    """Tabliczka: biała płyta, czarna cyfra na całą wysokość, czarna ramka (jak tablice numerowe motocykli na torze)."""
    from PIL import Image, ImageDraw, ImageFont
    img = Image.new("RGB", px, (244, 244, 240)); d = ImageDraw.Draw(img)
    d.rectangle([10, 10, px[0] - 11, px[1] - 11], outline=(16, 16, 18), width=9)
    t = str(nr); f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf", 300)
    b = d.textbbox((0, 0), t, font=f); sk = min((px[0] - 90) / (b[2] - b[0]), (px[1] - 90) / (b[3] - b[1]))
    f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf", int(300 * sk)); b = d.textbbox((0, 0), t, font=f)
    d.text(((px[0] - (b[2] - b[0])) / 2 - b[0], (px[1] - (b[3] - b[1])) / 2 - b[1]), t, font=f, fill=(14, 14, 16))
    o = io.BytesIO(); img.save(o, "PNG"); return o.getvalue()


def glb_2k(src, dst, maks=2048):
    """Kopia pliku GLB z obrazami tekstur zmniejszonymi do `maks` px (PNG). Siatka, materiały i węzły bajt w bajt te same."""
    from PIL import Image
    Image.MAX_IMAGE_PIXELS = None
    j, b = glb_wczytaj(src); obraz_bv = {im["bufferView"]: im for im in j.get("images", []) if "bufferView" in im}
    buf = bytearray(); zmniejszone = 0
    for i, bv in enumerate(j["bufferViews"]):
        dane = bytes(b[bv.get("byteOffset", 0):bv.get("byteOffset", 0) + bv["byteLength"]])
        if i in obraz_bv:
            im = Image.open(io.BytesIO(dane))
            if max(im.size) > maks:
                im = im.resize((max(1, im.width * maks // max(im.size)), max(1, im.height * maks // max(im.size))), Image.LANCZOS)
                o = io.BytesIO(); im.save(o, "PNG", optimize=True); dane = o.getvalue(); obraz_bv[i]["mimeType"] = "image/png"; zmniejszone += 1
        while len(buf) % 4: buf.append(0)
        bv["byteOffset"] = len(buf); bv["byteLength"] = len(dane); buf.extend(dane)
    while len(buf) % 4: buf.append(0)
    j["buffers"] = [{"byteLength": len(buf)}]
    js = json.dumps(j, separators=(",", ":")).encode("utf-8"); js += b" " * (-len(js) % 4)
    with open(dst, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 12 + 8 + len(js) + 8 + len(buf))); f.write(struct.pack("<I4s", len(js), b"JSON")); f.write(js)
        f.write(struct.pack("<I4s", len(buf), b"BIN\x00")); f.write(bytes(buf))
    return zmniejszone


def zloz(kat_wl, kat_tex, jawne, prywatne=None):
    kat_wl, jawne = Path(kat_wl), Path(jawne); jawne.mkdir(parents=True, exist_ok=True); (jawne / "numery").mkdir(exist_ok=True)
    tex = K.tekstury(kat_tex); Bf, Rf, _ = K.kolo(False); Br, Rr, _ = K.kolo(True); Bt = tablica_bryla(); ust = {}
    for nr in range(1, 21): (jawne / "numery" / ("nr_%02d.png" % nr)).write_bytes(numer_png(nr))
    for kol, plik in MOTORY.items():
        v0, _ = siatka(kat_wl / plik); cf, af0, cr = osie(v0)
        # 9.12 (właściciel 04:19: „kierownica ma się kręcić”): przód wyprostowany (skret.py), w grze obraca go zawias na osi skrętu
        v, _, _, d_skret, _, _, katy = SK.wyprostuj(v0, cf, af0)
        af = np.array([0.0, 0.0, 1.0 if af0[2] >= 0 else -1.0])
        Y = np.array([0., 1., 0.]); Xf = np.cross(Y, af); Xf /= np.linalg.norm(Xf)
        Mf = np.eye(4); Mf[:3, 0] = Xf; Mf[:3, 1] = Y; Mf[:3, 2] = af; Mf[:3, 3] = cf
        Mr = np.eye(4); Mr[:3, 3] = cr
        st, n, bok, gora = miejsce_tablicy(v, cf, af)
        Mt = np.eye(4); Mt[:3, 0] = bok; Mt[:3, 1] = gora; Mt[:3, 2] = n; Mt[:3, 3] = st
        if np.linalg.det(Mt[:3, :3]) < 0: Mt[:3, 0] = -bok                        # prawoskrętnie: napis nie w lustrze
        nr0 = numery_druzyny(DRUZYNY.index(kol))[0]
        Xs = np.cross(d_skret, [0.0, 0.0, 1.0]); Xs /= np.linalg.norm(Xs)
        Ms = np.eye(4); Ms[:3, 0] = Xs; Ms[:3, 1] = d_skret; Ms[:3, 2] = np.cross(Xs, d_skret); Ms[:3, 3] = cf      # zawias: oś Y = oś skrętu
        K.zapisz_glb([("kolo_przod", Bf), ("kolo_tyl", Br), ("tablica_numer", Bt), ("os_skretu", None)], jawne / ("zuzel_kola_%s.glb" % kol), tex,
                     {"kolo_przod": Mf, "kolo_tyl": Mr, "tablica_numer": Mt, "os_skretu": Ms}, {"tablica": numer_png(nr0)})
        fi = math.degrees(math.atan2((cr[1] - Rr) - (cf[1] - Rf), cr[0] - cf[0]))
        ust[kol] = {"plik_wlasciciela": plik, "os_przod": cf.round(4).tolist(), "kierunek_osi_przod": af.round(4).tolist(), "os_tyl": cr.round(4).tolist(),
                    "skret_stopnie": round(math.degrees(math.atan2(-af[0], af[2])), 1), "promien_przod": round(Rf, 4), "promien_tyl": round(Rr, 4),
                    "pochylenie_stopnie": round(fi, 2), "grunt_tyl": [round(float(cr[0]), 4), round(float(cr[1] - Rr), 4)], "tablica": st.round(4).tolist(),
                    "numery": numery_druzyny(DRUZYNY.index(kol)), "kask": KASK_DRUZYNY[kol], "jezdziec": miejsca_jezdzca(v, cf, cr, Rf, Rr),
                    "os_skretu": [round(float(x), 4) for x in d_skret], "skret_w_modelu_stopnie": {"kierownica": round(katy[0], 1), "widelec": round(katy[1], 1)}}
        if prywatne:
            Path(prywatne).mkdir(parents=True, exist_ok=True); tmp2k = Path(prywatne) / ("_2k_%s.glb" % kol); glb_2k(kat_wl / plik, tmp2k)
            SK.rozdziel(tmp2k, Path(prywatne) / ("motor_%s.glb" % kol), v0, cf, af0); tmp2k.unlink()          # węzły „rama” i „przod”
    if prywatne:
        for kol, plik in KASKI.items(): glb_2k(kat_wl / plik, Path(prywatne) / ("kask_%s.glb" % kol))
    (jawne / "zuzel_ustawienie.json").write_text(json.dumps({"kola": {"przod": {"opona": "2.75-23", "promien": round(Rf, 4)}, "tyl": {"opona": "3.75-19", "promien": round(Rr, 4)}},
                                                              "druzyny": list(DRUZYNY), "motory": ust}, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
    return ust


if __name__ == "__main__":
    if len(sys.argv) not in (4, 5): sys.exit(__doc__)
    u = zloz(*sys.argv[1:])
    for k, v in u.items(): print(k, "skręt %s°" % v["skret_stopnie"], "pochylenie %s°" % v["pochylenie_stopnie"], "tablica", v["tablica"], "numery", v["numery"])
