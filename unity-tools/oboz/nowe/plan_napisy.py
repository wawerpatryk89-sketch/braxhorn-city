"""OBÓZ — plan z góry: render podglądu (rzut prostokątny) + obrysy istniejących budowli z CampusLayout.json + napisy.

Użycie: python3 plan_napisy.py <render.jpg> <CampusLayout.json> <wyjście.jpg> [x0 z_gora px_na_m]
Domyślnie render 2000 × 2300 px, 10 px/m, lewy górny róg = (x −100, z +93).
"""
import json
import math
import sys

from PIL import Image, ImageDraw, ImageFont

F = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
NOWE = [   # (x, z, napis) — nowe części z oboz_nowe.py
    (0, -6, "ARENA 1 · KLATKA"), (44, -74, "ARENA 2 · RING"), (-54, 5, "ARENA 3 · LEŚNA"), (0, -94, "BYK Z PŁOTEM"),
    (52, 24, "1 SKOKI"), (52, 15, "2 DRABINKA"), (52, 6, "3 SKAKANKA"), (52, -3, "4 WAHADŁO"), (52, -12, "5 GRUSZKI"),
    (52, -21, "6 TARCZE"), (52, -30, "7 LINA"), (52, -39, "8 BALE"), (52, -48, "9 PRZECIĄGANIE"),
]
ISTN = {"cabin-1": "DOMEK 1", "cabin-2": "DOMEK 2", "cabin-3": "DOMEK 3", "cabin-4": "DOMEK 4", "ring-1-and-approach": "RING SPARINGOWY",
        "roofed-bags": "WORKI POD DACHEM", "open-bags": "WORKI", "canteen": "STOŁÓWKA", "sanitary-wc": "ŁAŹNIA / WC",
        "showers": "PRYSZNICE", "sauna": "SAUNA", "medical": "MEDYCZNY", "storage": "MAGAZYN", "bieznia-100m": "BIEŻNIA 100 m",
        "silownia-zadaszona": "SIŁOWNIA", "pavilion": "PAWILON", "mobility-ropes": "LINY / MOBILNOŚĆ", "strength-lanes": "STANOWISKA SIŁOWE"}


def main():
    src, lay, out = sys.argv[1:4]
    x0, ztop, s = (float(v) for v in sys.argv[4:7]) if len(sys.argv) > 6 else (-100.0, 93.0, 10.0)
    im = Image.open(src).convert("RGB"); d = ImageDraw.Draw(im, "RGBA")
    P = lambda x, z: ((x - x0) * s, (ztop - z) * s)
    f1, f2, f3 = ImageFont.truetype(F, 30), ImageFont.truetype(F, 22), ImageFont.truetype(F, 44)
    # ogrodzenie (elipsa 90 × 103, środek z −22) i bieżnia wzdłuż płotu
    for r_off, kol, w in ((0, (40, 40, 40, 255), 5), (-10.5, (180, 80, 60, 150), 3)):
        pts = [P((90 + r_off) * math.cos(t / 180 * math.pi), -22 + (103 + r_off) * math.sin(t / 180 * math.pi)) for t in range(0, 361, 3)]
        d.line(pts, fill=kol, width=w)
    d.text(P(-6, -127.5), "BRAMA", font=f2, fill=(20, 20, 20))
    L = json.load(open(lay))
    widziane = set()
    for z in L["lawnClearances"] + L["clearances"]:
        if z["id"] in widziane or z["id"] not in ISTN:
            continue
        widziane.add(z["id"])
        a = P(z["x"] - z["width"] / 2, z["z"] + z["depth"] / 2); b = P(z["x"] + z["width"] / 2, z["z"] - z["depth"] / 2)
        d.rectangle([a, b], outline=(30, 90, 200, 255), width=4, fill=(30, 90, 200, 40))
        tx, ty = P(z["x"], z["z"]); t = ISTN[z["id"]]
        w = d.textlength(t, font=f2); d.text((tx - w / 2, ty - 12), t, font=f2, fill=(10, 40, 120), stroke_width=3, stroke_fill=(255, 255, 255))
    for x, z, t in NOWE:
        tx, ty = P(x, z); w = d.textlength(t, font=f1 if "ARENA" in t or "BYK" in t else f2)
        fnt = f1 if "ARENA" in t or "BYK" in t else f2
        if "ARENA" in t or "BYK" in t:
            ty -= 0
        else:
            tx += 160
        d.text((tx - w / 2, ty - 16), t, font=fnt, fill=(150, 20, 20), stroke_width=4, stroke_fill=(255, 255, 255))
    # legenda
    d.rectangle([20, 20, 820, 200], fill=(255, 255, 255, 220))
    d.text((40, 32), "OBÓZ — PLAN (podgląd, nie gra)", font=f3, fill=(20, 20, 20))
    d.rectangle([40, 100, 80, 130], outline=(30, 90, 200), width=4, fill=(30, 90, 200, 40)); d.text((95, 100), "istnieje (obrys z kodu)", font=f1, fill=(10, 40, 120))
    d.text((40, 145), "NOWE", font=f1, fill=(150, 20, 20)); d.text((150, 145), "— areny, byk z płotem, zadania 1–9", font=f1, fill=(20, 20, 20))
    N = P(80, 80); d.text((N[0] - 20, N[1] - 30), "N ↑", font=f3, fill=(20, 20, 20))
    im.save(out, quality=88)
    print(out, im.size)


if __name__ == "__main__":
    main()
