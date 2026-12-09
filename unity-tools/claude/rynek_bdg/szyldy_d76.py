"""MIASTO R1 — obrazy Długiej 76 (zdjęcie IMG_3101): tablice nad witrynami (UV2 kasetonów, dluga76.tablica) i mapa zabrudzeń
lica d76_brud.png (brud.py, dluga76.mapa_brudu).

  • d76_szyld_atm.png — 3,87 × 0,56 m: lewa część pomarańczowo-czarna z napisem „bitcoin” i znakiem B w kółku, prawa czarna
    z „ATM” (jak na zdjęciu; sam znak bitcoina jest wolny od praw — bez logotypu operatora);
  • d76_szyld_asia.png — 3,75 × 0,79 m: czarna tablica, z prawej „ASIAN STREET FOOD” i podpis drobnym pismem (na zdjęciu
    znak firmowy lokalu z lewej — tu bez znaku firmowego, sama ozdobna kreska).
400 px na metr, deterministycznie (bez losowości) — uruchamiane przy zmianie, pliki w repo.
    python3 szyldy_d76.py <katalog>   (domyślnie unity-city/Assets/Source/Claude/Bydgoszcz)
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

TU = Path(__file__).resolve().parent
BEBAS = TU.parent / "fonts" / "BebasNeue-Regular.ttf"
DEJAVU_BI = "/usr/share/fonts/truetype/dejavu/DejaVuSans-BoldOblique.ttf"
PX = 400


def _f(sciezka, h):
    try: return ImageFont.truetype(str(sciezka), h)
    except OSError: return ImageFont.truetype(str(BEBAS), h)


def atm(out):
    W, H = int(3.87 * PX), int(.56 * PX)
    im = Image.new("RGB", (W, H), (18, 18, 20)); d = ImageDraw.Draw(im)
    xp = int(W * .62)
    # lewa część: ciemnopomarańczowe tło z jaśniejszymi plamami (na zdjęciu grafika w odcieniach pomarańczu i czerni)
    import random
    R_ = random.Random(76)
    d.rectangle([0, 0, xp, H], fill=(120, 52, 10))
    for _ in range(90):
        x, y, r = R_.uniform(0, xp), R_.uniform(0, H), R_.uniform(10, 60)
        c = R_.choice([(236, 120, 24), (200, 84, 12), (60, 26, 8), (250, 150, 40)])
        d.ellipse([x - r, y - r * .6, x + r, y + r * .6], fill=c)
    from PIL import ImageFilter
    im.paste(im.crop((0, 0, xp, H)).filter(ImageFilter.GaussianBlur(9)), (0, 0)); d = ImageDraw.Draw(im)
    d.rectangle([xp, 0, W, H], fill=(14, 14, 16))
    d.rectangle([0, 0, W - 1, H - 1], outline=(40, 40, 42), width=6)
    # znak B w kółku i napis
    r = int(H * .3); cx, cy = int(H * .5), H // 2
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(247, 147, 26), outline=(255, 255, 255), width=5)
    fb = _f(BEBAS, int(H * .48)); d.text((cx, cy + 2), "B", font=fb, fill=(255, 255, 255), anchor="mm")
    ft = _f(DEJAVU_BI, int(H * .5)); d.text((int(H * 1.0), cy), "bitcoin", font=ft, fill=(255, 255, 255), anchor="lm")
    fa = _f(BEBAS, int(H * .72)); d.text(((xp + W) // 2, cy + 4), "ATM", font=fa, fill=(255, 255, 255), anchor="mm")
    im.save(out / "d76_szyld_atm.png", optimize=True)


def asia(out):
    W, H = int(3.75 * PX), int(.79 * PX)
    im = Image.new("RGB", (W, H), (26, 26, 28)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W - 1, H - 1], outline=(70, 70, 72), width=6)
    # z lewej znak (miska z pałeczkami w kole) zamiast znaku firmowego lokalu
    cx, cy, r = int(H * .62), H // 2, int(H * .36)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(226, 226, 222), width=8)
    d.chord([cx - r * .62, cy - r * .35, cx + r * .62, cy + r * .62], 0, 180, fill=(226, 226, 222))
    d.line([(cx - r * .1, cy - r * .1), (cx + r * .55, cy - r * .75)], fill=(226, 226, 222), width=9)
    d.line([(cx + r * .08, cy - r * .1), (cx + r * .72, cy - r * .62)], fill=(226, 226, 222), width=9)
    fz = _f(BEBAS, int(H * .2)); d.text((int(H * 1.1), cy), "WOK · RAMEN · BAO", font=fz, fill=(226, 226, 222), anchor="lm")
    f1 = _f(BEBAS, int(H * .34)); f2 = _f(BEBAS, int(H * .2))
    x = int(W * .74)
    d.text((x, int(H * .3)), "ASIAN", font=f1, fill=(240, 240, 236), anchor="mm")
    d.text((x, int(H * .58)), "STREET FOOD", font=f1, fill=(240, 240, 236), anchor="mm")
    d.text((x, int(H * .84)), "BAR · KUCHNIA AZJATYCKA", font=f2, fill=(200, 200, 196), anchor="mm")
    im.save(out / "d76_szyld_asia.png", optimize=True)


def d72(out):
    """Długa 72: czarna tablica z napisem ogólnym (na zdjęciu nazwa lokalu — tu bez nazwy) i okrągły znak z ciastem."""
    W, H = int(4.85 * PX), int(.58 * PX)
    im = Image.new("RGB", (W, H), (22, 22, 24)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W - 1, H - 1], outline=(60, 60, 62), width=5)
    f = _f(BEBAS, int(H * .5))
    d.text((int(W * .24), H // 2 + 3), "CUKIERNIA", font=f, fill=(236, 236, 232), anchor="mm")
    d.text((int(W * .77), H // 2 + 3), "KAWIARNIA", font=f, fill=(236, 236, 232), anchor="mm")
    im.save(out / "d72_szyld.png", optimize=True)
    n = 400; im = Image.new("RGB", (n, n), (22, 22, 24)); d = ImageDraw.Draw(im)
    d.ellipse([14, 14, n - 14, n - 14], outline=(236, 236, 232), width=10)
    d.rectangle([110, 190, 290, 270], fill=(236, 236, 232)); d.rectangle([130, 150, 270, 190], fill=(236, 236, 232))
    for x in (160, 200, 240): d.line([(x, 150), (x, 115)], fill=(236, 236, 232), width=7); d.ellipse([x - 7, 100, x + 7, 116], fill=(250, 200, 90))
    d.text((n // 2, 318), "SŁODKO", font=_f(BEBAS, 54), fill=(236, 236, 232), anchor="mm")
    im.save(out / "d72_znak.png", optimize=True)


def p15(out):
    """Podwale 15: szyld apteki — granatowa tablica, białe litery (słowo ogólne, bez nazwy firmy), 1024 × 160."""
    im = Image.new("RGBA", (1024, 160), (28, 46, 96, 255)); d = ImageDraw.Draw(im)
    d.rectangle([6, 6, 1017, 153], outline=(236, 236, 232, 255), width=4)
    d.text((512, 84), "A P T E K A", font=_f(BEBAS, 120), fill=(246, 246, 242, 255), anchor="mm")
    im.save(out / "p15_szyld.png", optimize=True)


def znaki(out):
    """9.12 (IMG_3103, 3104): znaki na słupie przy narożniku Podwala 15 — środek B-21 (zakaz skrętu w lewo: czarna strzałka,
    czerwony skos na białym), D-3 (droga jednokierunkowa: biała strzałka na niebieskim), tabliczka z rowerem. 512 × 512."""
    n = 512
    im = Image.new("RGBA", (n, n), (244, 244, 240, 255)); d = ImageDraw.Draw(im)
    d.line([(380, 430), (380, 230), (330, 190), (150, 190)], fill=(20, 20, 22, 255), width=46, joint="curve")
    d.polygon([(70, 190), (170, 110), (170, 270)], fill=(20, 20, 22, 255))
    d.line([(40, 472), (472, 40)], fill=(204, 30, 36, 255), width=44)
    im.save(out / "znak_b21.png", optimize=True)
    im = Image.new("RGBA", (n, n), (0, 88, 168, 255)); d = ImageDraw.Draw(im)
    d.rectangle([12, 12, n - 13, n - 13], outline=(244, 244, 240, 255), width=14)
    d.rectangle([222, 200, 290, 440], fill=(244, 244, 240, 255)); d.polygon([(256, 70), (150, 220), (362, 220)], fill=(244, 244, 240, 255))
    im.save(out / "znak_d3.png", optimize=True)
    im = Image.new("RGBA", (n, n // 2), (244, 244, 240, 255)); d = ImageDraw.Draw(im)
    d.rectangle([6, 6, n - 7, n // 2 - 7], outline=(20, 20, 22, 255), width=8)
    for cx in (176, 336): d.ellipse([cx - 52, 128, cx + 52, 232], outline=(20, 20, 22, 255), width=10)
    d.line([(176, 180), (230, 112), (310, 112), (336, 180)], fill=(20, 20, 22, 255), width=10)
    d.line([(230, 112), (256, 180), (310, 112)], fill=(20, 20, 22, 255), width=10)
    d.line([(214, 92), (246, 92)], fill=(20, 20, 22, 255), width=10)
    im.save(out / "znak_tabl_rower.png", optimize=True)


if __name__ == "__main__":
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else TU.parents[2] / "unity-city" / "Assets" / "Source" / "Claude" / "Bydgoszcz"
    out.mkdir(parents=True, exist_ok=True); atm(out); asia(out)
    # mapa zabrudzeń lica (brud.py): długość lica z obrysu OSM
    import math as _m
    import sys as _s
    _s.path[:0] = [str(TU), str(TU.parent / "osiedle_bdg")]
    import dluga76 as D76
    (a, b) = D76.FRONT
    D76.mapa_brudu(_m.hypot(b[0] - a[0], b[1] - a[1])).zapisz(out / "d76_brud.png")
    import dluga74 as D74
    D74.mapa_brudu().zapisz(out / "d74_brud.png")                         # 9.12: Długa 74 (sąsiad, ten sam układ)
    import dluga72 as D72
    D72.mapa_brudu().zapisz(out / "d72_brud.png")
    import dluga70 as D70
    D70.mapa_brudu().zapisz(out / "d70_brud.png")
    import dluga66 as D66
    D66.mapa_brudu().zapisz(out / "d66_brud.png")
    import dluga64 as D64
    D64.mapa_brudu().zapisz(out / "d64_brud.png")
    d72(out)
    import podwale15 as P15
    p15(out)
    znaki(out)
    for k_, L_, os_, z_ in (("a", P15.L_BIALY, P15.OSIE_A, 151), ("b", 6.79, (1.7, 4.9), 152), ("c", 9.98, P15.OSIE_C, 153)):
        P15.mapa_brudu(L_, os_, z_).zapisz(out / f"p15{k_}_brud.png")
    print("tablice i mapa zabrudzeń Długiej 76 →", out)
