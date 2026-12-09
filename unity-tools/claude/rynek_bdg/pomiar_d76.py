"""MIASTO R1 — pomiar Długiej 76 na zdjęciu właściciela (9.12.2026, metoda Miasta Mistrzów: pomiar zamiast oka).

Zdjęcie jest prywatne (paczka szyfrowana zdjęć Długiej) — skrypt dostaje ścieżkę w argumencie i nic nie zapisuje do repo.
    python3 pomiar_d76.py <IMG_3101.png> [katalog wyjściowy]   → elewacja_prosta.png (60 px/m), elewacja_siatka.png

Długa 76 — prostowanie zdjęcia IMG_3101 (Street View, kamera z pochyleniem w górę) do widoku elewacji w metrach.
Pion: punkt zbiegu pionów y_v = -1990 (z krawędzi lica, lewa i prawa); dwustosunek: Y(y) = A (y_b - y)/(y - y_v).
Skala A z poziomej skali w rzędzie y≈700 (ok. 2,3 m, blisko wysokości kamery) × 1,03 (pochylenie ok. 14°, ZAŁOŻENIE ±3 %).
Poziom: szerokość lica 16,8 m z OSM (w139710860), krawędzie lica w każdym rzędzie z pomiaru (żółty tynk)."""
import numpy as np
from PIL import Image, ImageDraw
YB, YV, A = 829.0, -1990.0, 46.95
W = 16.8
def xl(y): return 731 - .2375 * (y - 265)
def xr(y): return 1478.5 + .094 * (y - 260)
def y_img(Y): return (A * YB + YV * Y) / (Y + A)
def Y_m(y): return A * (YB - y) / (y - YV)
if __name__ == "__main__":
    import sys
    from pathlib import Path
    im = Image.open(sys.argv[1]).convert("RGB")
    out_dir = Path(sys.argv[2] if len(sys.argv) > 2 else ".")
    a = np.asarray(im)
    PX = 60                      # px na metr
    Hm = 15.0
    out = np.zeros((int(Hm * PX), int(W * PX), 3), np.uint8)
    for j in range(out.shape[0]):
        Y = Hm - (j + .5) / PX
        y = y_img(Y)
        xs = xl(y) + (np.arange(out.shape[1]) + .5) / PX / W * (xr(y) - xl(y))
        yi = int(round(y)); xi = np.clip(np.round(xs).astype(int), 0, a.shape[1] - 1)
        if 0 <= yi < a.shape[0]: out[j] = a[yi, xi]
    o = Image.fromarray(out)
    o.save(out_dir / "elewacja_prosta.png")
    d = ImageDraw.Draw(o)
    for k in range(0, int(W * 10) + 1):
        X = k / 10 * PX
        d.line([(X, 0), (X, o.height)], fill=(255, 0, 0) if k % 10 == 0 else (255, 200, 200) if k % 5 == 0 else None, width=1) if k % 5 == 0 else None
    for k in range(0, int(Hm * 10) + 1):
        if k % 5: continue
        Yp = o.height - k / 10 * PX
        d.line([(0, Yp), (o.width, Yp)], fill=(0, 0, 255) if k % 10 == 0 else (190, 190, 255), width=1)
    for k in range(0, int(W) + 1): d.text((k * PX + 2, 2), f"{k}", fill=(255, 0, 0))
    for k in range(0, int(Hm) + 1): d.text((2, o.height - k * PX - 12), f"{k}m", fill=(0, 0, 255))
    o.save(out_dir / "elewacja_siatka.png")
    print(o.size, [round(Y_m(y), 2) for y in (829, 700, 660, 587, 480, 407, 335, 248, 222, 180)])
