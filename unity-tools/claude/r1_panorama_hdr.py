#!/usr/bin/env python3
"""Miasto R1. Niebo HDR i pas gór zgodne z Miastem Mistrzów.
Źródła CC0 z Poly Haven
https://polyhaven.com/a/sunflowers_puresky — Sergej Majboroda, Jarod Guest
https://polyhaven.com/a/alps_field — Andreas Mischok
Pobieranie HDR według prepare_assets.py i wycinanie pasma według
panorama_miasta.py, Miasto Mistrzów 9b8392db84dc. Współrzędne jak we wzorcu.
Obrót do orientacji R1 jest wykonywany dopiero przy renderowaniu.
"""
from tempfile import TemporaryDirectory
import hashlib
import io
import json
import pathlib
import sys
import time
import urllib.request

import numpy as np
from PIL import Image

WERSJA = 1
SLUG = "alps_field"
W, H = 4096, 512
AZ0, SZER = 250.0, 222.0          # wycinek azymutu świata (stopnie): 250° (zachód-południowy zachód) … 112° przez północ
EL0, EL1 = -0.5, 24.5             # zakres elewacji tekstury (stopnie)
OBROT = 91.0                      # azymut świata = azymut w układzie Osiedla + OBROT
U_OSIEDLA = 0.27                  # u zdjęcia dla azymutu 0 w układzie Osiedla (0.25 + przesunięcie 0.02 pasa Osiedla)
ZEJSCIE = 20.0                    # na tylu stopniach azymutu od każdego końca wycinka góry schodzą do morza
SLONCE_ZDJECIA = 114.0            # azymut słońca zdjęcia w układzie Osiedla (panorama_osiedla.py)
SLONCE_MIASTA = 227.0             # BraxCityMaterials.SunDirection (-.45, .78, -.42): atan2(x, z)

ROOT = pathlib.Path(__file__).resolve().parents[2] / "unity-city" / "Assets" / "Source" / "Claude" / "Miasto" / "sky"
NIEBO = "sunflowers_puresky"
HDR = ROOT / (NIEBO + "_4k.hdr")
PNG, JSON = ROOT / "panorama_gory.png", ROOT / "panorama_gory.json"
API = "https://api.polyhaven.com/files/"


def smooth(a, b, v):
    t = np.clip((np.asarray(v, np.float32) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def skala_kolumn():
    """Mnożnik wysokości gór dla każdej kolumny: 0 na końcach wycinka (brzeg morza), 1 w głębi lądu."""
    a = (np.arange(W, dtype=np.float32) + .5) / W * SZER
    return smooth(2.0, 2.0 + ZEJSCIE, a) * (1 - smooth(SZER - 2.0 - ZEJSCIE, SZER - 2.0, a))


def probka(eq, u, el):
    """Próbkuj na pełnej siatce. Tablice pomocnicze obejmują do 32 wierszy."""
    u, el = np.broadcast_arrays(u, el)
    if u.ndim != 2 or len(u) <= 32:
        return _probka_bloku(eq, u, el)
    wynik = np.empty((*u.shape, 3), np.float32)
    for start in range(0, len(u), 32):
        blok = slice(start, start + 32)
        wynik[blok] = _probka_bloku(eq, u[blok], el[blok])
    return wynik


def _probka_bloku(eq, u, el):
    """Dwuliniowo: eq (h, w, 3) równoodległościowy, u 0..1 (zawijane), el w stopniach."""
    eh, ew = eq.shape[:2]
    x = (u % 1.0) * ew - .5
    y = np.clip((90.0 - el) / 180.0 * eh - .5, 0, eh - 1.001)
    x0 = np.floor(x).astype(np.int64); y0 = np.floor(y).astype(np.int64)
    fx = (x - x0)[..., None].astype(np.float32); fy = (y - y0)[..., None].astype(np.float32)
    xa, xb = x0 % ew, (x0 + 1) % ew
    out = eq[y0, xa] * (1 - fx) * (1 - fy) + eq[y0, xb] * fx * (1 - fy)
    out += eq[y0 + 1, xa] * (1 - fx) * fy + eq[y0 + 1, xb] * fx * fy
    return out


def linia_gor(eq, u_kol):
    """Elewacja linii gór (granica ziemia/niebo) w każdej kolumnie. Niebo = błękit, szukane OD GÓRY: linia jest tam, gdzie zaczyna się pierwszy ciągły odcinek 0.25° nie-nieba. Od dołu (jak w
    pasie Osiedla) niebieskawy cień na śniegu szczytów liczył się jako niebo i wycinał w nich dziury. Na koniec
    mediana 0.6° azymutu przeciw pojedynczym błędom."""
    krok = (EL1 - EL0) / H
    el = np.arange(40.0, -0.5, -krok, dtype=np.float32)                   # od góry w dół
    px = probka(eq, np.broadcast_to(u_kol[None, :], (el.size, W)), np.broadcast_to(el[:, None], (el.size, W)))
    r, g, b = px[..., 0], px[..., 1], px[..., 2]
    lum = .3 * r + .59 * g + .11 * b
    # jasny błękit przy horyzoncie (progi pasa Osiedla) albo głęboki błękit wyżej (ciemniejszy, ale dużo bardziej niebieski)
    niebo = (b >= g) & (((b >= 168) & (b - r >= 24) & (lum >= 140)) | ((b - r >= 55) & (b >= 150)))
    n = max(3, int(round(.25 / krok)))
    ciag = np.zeros(W, np.int32); linia = np.zeros(W, np.float32); jest = np.zeros(W, bool)
    for i in range(el.size):
        ciag = np.where(niebo[i], 0, ciag + 1)
        nowe = (ciag >= n) & ~jest
        linia[nowe] = el[i - n + 1]
        jest |= nowe
    def okno(v, stopnie, f):
        k = max(3, int(round(stopnie / (SZER / W))) | 1)
        pad = np.concatenate([np.full(k // 2, v[0]), v, np.full(k // 2, v[-1])])
        return np.array([f(pad[i:i + k]) for i in range(W)], np.float32)
    linia = okno(linia, .6, np.median)
    # Niebieskawy cień na śniegu przy samej grani ma kolor nieba i wycina w szczycie wąskie wcięcie. W takich miejscach
    # (do 2° azymutu: zamknięcie = maksimum, potem minimum) granica jest tam, gdzie kolor przestaje być kolorem nieba
    # TEJ kolumny (mediana z 1…2° nad zamkniętą linią): pierwszy odcinek 0.15° odbiegający o więcej niż 12/255.
    zamk = okno(okno(linia, 2.0, np.max), 2.0, np.min)
    wiersz = lambda e: np.clip(np.round((el[0] - e) / krok).astype(np.int64), 0, el.size - 1)
    kol = np.arange(W)
    wzor = np.median(np.stack([px[wiersz(zamk + 1.0 + .25 * q), kol] for q in range(5)]), axis=0)      # (W, 3)
    inny = np.abs(px - wzor[None, :, :]).max(axis=2) > 12.0
    od, do = wiersz(zamk), wiersz(linia)
    m = max(2, int(round(.15 / krok)))
    ciag = np.zeros(W, np.int32); wynik = linia.copy(); jest = np.zeros(W, bool)
    for i in range(int(od.min()), int(do.max()) + 1):
        w = (i >= od) & (i <= do)
        ciag = np.where(w & inny[i], ciag + 1, 0)
        nowe = (ciag >= m) & ~jest
        wynik[nowe] = el[i - m + 1]
        jest |= nowe
    return okno(np.maximum(wynik, linia), .3, np.median)


def build(eq_image, out_png=PNG, out_json=JSON, zrodlo_md5=""):
    # Przechowuj źródło 8-bitowe w oryginalnej rozdzielczości.
    # Wagi float32 przekształcają do float tylko piksele bieżącego bloku.
    eq = np.asarray(eq_image if eq_image.mode == "RGB" else eq_image.convert("RGB"))
    az = AZ0 + (np.arange(W, dtype=np.float32) + .5) / W * SZER            # azymut świata kolumny
    u_kol = U_OSIEDLA + (az - OBROT) / 360.0
    linia = linia_gor(eq, u_kol)
    s = skala_kolumn()
    el = EL1 - (np.arange(H, dtype=np.float32) + .5) / H * (EL1 - EL0)      # elewacja wiersza (góra → dół)
    S = np.maximum(s, .02)[None, :]
    el_zr = np.where(el[:, None] > 0, el[:, None] / S, el[:, None])         # góry ściśnięte w pionie przy morzu
    rgb = probka(eq, np.broadcast_to(u_kol[None, :], (H, W)), np.minimum(el_zr, 60.0)) / 255.0
    miekko = 1.2 * (EL1 - EL0) / H                                          # krawędź maski ±0.6 piksela
    alfa = np.clip(((linia * s)[None, :] - el[:, None]) / miekko + .5, 0, 1).astype(np.float32)
    alfa *= (s > .03)[None, :]
    alfa = np.maximum(alfa, (el <= 0)[:, None].astype(np.float32))          # poniżej horyzontu zawsze ziemia (mgła w shaderze)
    # nad linią gór (przezroczyste) kolor ziemi spod linii — filtrowanie nie daje błękitnej obwódki ze zdjęcia
    wiersz = np.clip(np.round((EL1 - linia * s) / (EL1 - EL0) * H + 1.5), 0, H - 1).astype(np.int64)
    spod = rgb[wiersz, np.arange(W)]
    nad = (np.arange(H)[:, None] < wiersz[None, :])
    rgb = np.where(nad[..., None], spod[None, :, :], rgb)
    out = np.concatenate([np.clip(rgb, 0, 1), alfa[..., None]], axis=2)
    pathlib.Path(out_png).parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray((out * 255 + .5).astype(np.uint8)).save(out_png, optimize=True)
    lad = s > .98
    info = dict(wersja=WERSJA, zrodlo="Poly Haven alps_field (CC0, Andreas Mischok) — ta sama panorama co na Osiedlu",
                zrodlo_md5=zrodlo_md5, szerokosc=W, wysokosc=H, azymut_od=AZ0, azymut_szer=SZER,
                elewacja_dol=EL0, elewacja_gora=EL1, obrot=OBROT, zejscie=ZEJSCIE,
                slonce_zdjecia=(SLONCE_ZDJECIA + OBROT) % 360, slonce_miasta=SLONCE_MIASTA,
                linia_max_st=round(float((linia * s).max()), 1), linia_min_lad_st=round(float(linia[lad].min()), 1),
                linia_srednia_lad_st=round(float(linia[lad].mean()), 1))
    pathlib.Path(out_json).write_text(json.dumps(info, ensure_ascii=False, indent=1), encoding="utf-8")
    return info


def get(url):
    for proba in range(3):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": "BRAXHORN-UnityAssetBuild/1.0"})
            with urllib.request.urlopen(req, timeout=60) as r:
                return r.read()
        except OSError:
            if proba == 2:
                raise
            time.sleep(2 * (proba + 1))


def sprawdz(dane, item):
    # MD5 służy do porównania z sumą transferu podaną przez Poly Haven.
    if not dane or len(dane) != item["size"] or hashlib.md5(dane).hexdigest() != item["md5"]:
        raise ValueError("nieprawidłowy rozmiar lub suma MD5 pliku Poly Haven")


def sprawdz_hdr(dane):
    """Radiance RGBE 4K. Sprawdź też kompletność 4 kanałów w każdym wierszu RLE."""
    f = io.BytesIO(dane)
    if f.readline(128).strip() not in (b"#?RADIANCE", b"#?RGBE"):
        raise ValueError("brak sygnatury Radiance")
    format_ok = False
    while f.tell() < 16384:
        w = f.readline(4096).strip()
        if not w:
            break
        if w == b"FORMAT=32-bit_rle_rgbe":
            format_ok = True
    if not format_ok or f.readline(128).split() != [b"-Y", b"2048", b"+X", b"4096"]:
        raise ValueError("oczekiwano HDR RGBE 4096×2048")
    i = f.tell()
    for _ in range(2048):
        if dane[i:i + 4] != b"\x02\x02\x10\x00":
            raise ValueError("nieprawidłowy wiersz HDR")
        i += 4
        for _ in range(4):
            n = 0
            while n < 4096:
                if i >= len(dane) or not dane[i]:
                    raise ValueError("niekompletny kanał HDR")
                kod = dane[i]
                n += kod - 128 if kod > 128 else kod
                i += 2 if kod > 128 else 1 + kod
            if n != 4096 or i > len(dane):
                raise ValueError("wadliwa długość kanału HDR")


def sprawdz_png(png, info):
    oczekiwane = dict(wersja=WERSJA, szerokosc=W, wysokosc=H, azymut_od=AZ0, azymut_szer=SZER,
                      elewacja_dol=EL0, elewacja_gora=EL1, obrot=OBROT, zejscie=ZEJSCIE)
    if any(info.get(k) != v for k, v in oczekiwane.items()):
        raise ValueError("nieaktualne współrzędne pasma")
    if hashlib.sha256(png.read_bytes()).hexdigest() != info.get("png_sha256"):
        raise ValueError("nieprawidłowa suma SHA-256 pasma")
    with Image.open(png) as im:
        if im.format != "PNG" or im.mode != "RGBA" or im.size != (W, H):
            raise ValueError("oczekiwano PNG RGBA 4096×512")
        im.load()


def niebo(hdr, temp):
    item = json.loads(get(API + NIEBO))["hdri"]["4k"]["hdr"]
    try:
        dane = hdr.read_bytes()
        sprawdz(dane, item)
        sprawdz_hdr(dane)
    except (OSError, ValueError):
        dane = get(item["url"])
        sprawdz(dane, item)
        sprawdz_hdr(dane)
        tmp = temp / hdr.name
        tmp.write_bytes(dane)
        tmp.replace(hdr)
    return dict(hdr_zrodlo="Poly Haven sunflowers_puresky (CC0, Sergej Majboroda i Jarod Guest)",
                hdr_md5=item["md5"], hdr_bajty=len(dane), hdr_sha256=hashlib.sha256(dane).hexdigest())


def gory(png, opis, temp, hdr_info):
    item = json.loads(get(API + SLUG))["tonemapped"]
    try:
        info = json.loads(opis.read_text(encoding="utf-8"))
        if not isinstance(info, dict) or info.get("zrodlo_md5") != item["md5"]:
            raise ValueError("zmiana źródła panoramy")
        sprawdz_png(png, info)
    except (OSError, ValueError):
        dane = get(item["url"])
        sprawdz(dane, item)
        with Image.open(io.BytesIO(dane)) as eq:
            if eq.format != "JPEG" or eq.width != eq.height * 2 or eq.width < 4096:
                raise ValueError("oczekiwano panoramy JPG 2:1 co najmniej 4096 px")
            eq.load()
            info = build(eq, temp / png.name, temp / opis.name, item["md5"])
        info["png_sha256"] = hashlib.sha256((temp / png.name).read_bytes()).hexdigest()
        sprawdz_png(temp / png.name, info)
        (temp / png.name).replace(png)
    info.update(hdr_info)
    tmp = temp / opis.name
    tmp.write_text(json.dumps(info, ensure_ascii=False, indent=1), encoding="utf-8")
    tmp.replace(opis)


def zapisane(opis):
    try:
        dane = json.loads(opis.read_text(encoding="utf-8"))
        return dane if isinstance(dane, dict) else {}
    except (OSError, ValueError):
        return {}


def main(root=ROOT):
    root.mkdir(parents=True, exist_ok=True)
    hdr, png, opis = (root / p.name for p in (HDR, PNG, JSON))
    with TemporaryDirectory(dir=root, prefix=".r1-niebo-") as roboczy:
        temp = pathlib.Path(roboczy)
        stare = zapisane(opis)
        try:
            hdr_info = niebo(hdr, temp)
        except Exception as exc:
            # Zanik sieci nie usuwa prawidłowego, wcześniej sprawdzonego HDR.
            try:
                dane = hdr.read_bytes()
                if len(dane) != stare.get("hdr_bajty") or hashlib.sha256(dane).hexdigest() != stare.get("hdr_sha256"):
                    raise ValueError("brak sprawdzonej kopii HDR")
                sprawdz_hdr(dane)
                hdr_info = {k: v for k, v in stare.items() if k.startswith("hdr_")}
                print("::warning::R1 — użyto sprawdzonej kopii HDR. " + str(exc))
            except (OSError, ValueError):
                hdr.unlink(missing_ok=True)
                print("::warning::R1 HDR — pozostaje dotychczasowe niebo JPG. " + str(exc))
                try:
                    sprawdz_png(png, stare)
                except (OSError, ValueError):
                    png.unlink(missing_ok=True)
                    opis.unlink(missing_ok=True)
                return 0
        print("BRAX_R1_HDR " + json.dumps(hdr_info, ensure_ascii=False))
        try:
            gory(png, opis, temp, hdr_info)
        except Exception as exc:
            try:
                sprawdz_png(png, stare)
                print("::warning::R1 — użyto sprawdzonej kopii pasma gór. " + str(exc))
            except (OSError, ValueError):
                png.unlink(missing_ok=True)
                print("::warning::R1 — pozostaje niebo HDR bez pasma gór. " + str(exc))
            # Pasmo i niebo pobieramy osobno. Zachowaj sumę poprawnego nieba
            # również przy błędzie drugiego pobrania (następny przebieg offline).
            info = dict(stare) if png.exists() else {}
            info.update(hdr_info)
            tmp = temp / opis.name
            tmp.write_text(json.dumps(info, ensure_ascii=False, indent=1), encoding="utf-8")
            tmp.replace(opis)
            if not png.exists():
                return 0
    print("BRAX_R1_PANORAMA " + str(png))
    return 0


if __name__ == "__main__":
    wynik = main()
    for plik in (HDR, PNG, JSON):
        if plik.exists():
            guid = hashlib.sha256(("Braxhorn/R1/Sky/" + plik.name).encode()).hexdigest()[:32]
            opis = plik.with_name(plik.name + ".meta")
            if not opis.exists():
                opis.write_text("fileFormatVersion: 2\nguid: " + guid + "\n", encoding="ascii")
    sys.exit(wynik)
