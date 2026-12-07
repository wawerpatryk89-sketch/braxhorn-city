#!/usr/bin/env python3
"""MIASTO MISTRZÓW — panorama gór dookoła miasta, ta sama co na Osiedlu.

Właściciel 7.12: „I tak samo panoramę. Panoramę tak też do nas zabrać, bo tamtą usunąć pizdu i tą zabrać, bo tu u nas
się nie nadaje panorama do niczego.”

Źródło to samo co na Osiedlu (unity-tools/claude/panorama_osiedla.py): prawdziwe zdjęcie 360° Poly Haven „Alps Field”
(Andreas Mischok, CC0). Osiedle leży w dolinie i ma góry z każdej strony; Miasto Mistrzów ma od południa morze, więc
miasto dostaje TĘ połowę zdjęcia, która zaczyna się i kończy doliną: od doliny z ośnieżonym szczytem i wsią z kościołem
(u nas zachód), przez długi zalesiony grzbiet (północny zachód i północ) i skaliste wzgórze z wieżą (północny wschód), do
doliny z ośnieżonym grzbietem (wschód). Na obu końcach góry schodzą do zera, do morza — nad morzem zostaje czysty horyzont.
Bez sylwetki miasta (na Osiedlu dorysowana „nasze miasto za tunelem” — w samym mieście byłaby bez sensu).

Słońce zdjęcia (azymut 114° w układzie Osiedla) po obrocie stoi na 205° — 22° od słońca miasta (227°), po tej samej
stronie, nad morzem: góry są oświetlone z tej strony, z której świeci słońce gry.

Tekstura: 4096 × 512 RGBA, wycinek azymutu AZ0…AZ0+SZER (od północy +z w stronę wschodu +x) i elewacji EL0…EL1 —
tylko ląd, więc ta sama pamięć co pas Osiedla daje obraz ok. 1.6× ostrzejszy w poziomie i 1.8× w pionie.
A = ziemia (1) / niebo (0). Poniżej horyzontu shader nieba (Braxhorn/ChampionsNieboPanorama) daje kolor mgły sceny.

Wyjście: unity-city/Assets/Source/Mistrzowie/Sky/panorama_gory.png i .json (zakresy dla BraxChampionsPanorama.cs).
Tylko numpy + Pillow (jak reszta przygotowania źródeł regionu).
"""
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

ROOT = pathlib.Path(__file__).resolve().parents[2] / "unity-city" / "Assets" / "Source" / "Mistrzowie" / "Sky"
PNG, JSON = ROOT / "panorama_gory.png", ROOT / "panorama_gory.json"


def smooth(a, b, v):
    t = np.clip((np.asarray(v, np.float32) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def skala_kolumn():
    """Mnożnik wysokości gór dla każdej kolumny: 0 na końcach wycinka (brzeg morza), 1 w głębi lądu."""
    a = (np.arange(W, dtype=np.float32) + .5) / W * SZER
    return smooth(2.0, 2.0 + ZEJSCIE, a) * (1 - smooth(SZER - 2.0 - ZEJSCIE, SZER - 2.0, a))


def probka(eq, u, el):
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
    eq = np.asarray(eq_image.convert("RGB")).astype(np.float32)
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
    Image.fromarray((out * 255 + .5).astype(np.uint8), "RGBA").save(out_png, optimize=True)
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
    for proba in range(4):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": "BRAXHORN-UnityAssetBuild/1.0"})
            with urllib.request.urlopen(req, timeout=180) as r:
                return r.read()
        except Exception:
            if proba == 3:
                raise
            time.sleep(2 * (proba + 1))


def main():
    item = json.loads(get("https://api.polyhaven.com/files/" + SLUG))["tonemapped"]
    if PNG.exists() and JSON.exists():
        try:
            stare = json.loads(JSON.read_text(encoding="utf-8"))
            if stare.get("wersja") == WERSJA and stare.get("zrodlo_md5") == item["md5"]:
                print("BRAX_MISTRZOWIE_PANORAMA aktualna " + str(PNG))
                return 0
        except Exception:
            pass
    dane = get(item["url"])
    if len(dane) != item["size"] or hashlib.md5(dane).hexdigest() != item["md5"]:
        raise RuntimeError("Poly Haven " + SLUG + ": zły rozmiar lub suma pobranego zdjęcia")
    Image.MAX_IMAGE_PIXELS = None
    info = build(Image.open(io.BytesIO(dane)), PNG, JSON, item["md5"])
    print("BRAX_MISTRZOWIE_PANORAMA " + json.dumps(info, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    sys.exit(main())
