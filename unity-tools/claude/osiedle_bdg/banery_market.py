"""MIASTO R1 — banery, plakaty i szyldy frontu marketu i przychodni (9.12, właściciel: „ma być sztos”; Street View 10.2025).

Układ i hasła jak na zdjęciach z października 2025 (m2/m3: ALKOHOLE & TYTOŃ, ładowanie EV, ZAKUPY Z DOWOZEM, ZDROWA
ŻYWNOŚĆ | KUCHNIE ŚWIATA, WSZYSTKO I BLISKO; przychodnia: zielony pas szyldu, niebieski baner rejestracji; billboard).
Bez nazw sieci, firm i marek z oryginału (ZASADY 7.4) — w ich miejscu BRAXHORN MARKET. Zamiast rysunków (8.12 03:01:
„kto ci kazał robić samochodziki, kwadraty”) zdjęcia towaru: skany Poly Haven (CC0) wyrenderowane w Blenderze
(market_produkty_blender.py; zdjęcia w unity-tools/claude/market_produkty — poza osiedle_bdg, gdzie nie ma jawnych
obrazów). Bez postaci i bez samochodów.

    python3 banery_market.py ../market_produkty <wyjście>   (potem kopia do unity-city/Assets/Source/Claude/Bydgoszcz)
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

MONT = "/usr/share/fonts/truetype/google-fonts/ofl/montserrat/Montserrat[wght].ttf"
NIEB, NIEB2, POM, BIA, ZIEL = (22, 74, 168), (12, 48, 128), (246, 134, 28), (255, 255, 255), (46, 150, 78)


def font(sz, waga="ExtraBold"):
    f = ImageFont.truetype(MONT, sz)
    try: f.set_variation_by_name(waga)
    except Exception: pass
    return f


def dopasuj(d, txt, sz, maxw, waga="ExtraBold"):
    f = font(sz, waga)
    while d.textlength(txt, font=f) > maxw and sz > 10:
        sz -= 2; f = font(sz, waga)
    return f


def gradient(W, H, c0, c1, radial=False, srodek=(.5, .5)):
    im = Image.new("RGB", (W, H)); px = im.load()
    cx, cy = srodek[0] * W, srodek[1] * H; R = math.hypot(max(cx, W - cx), max(cy, H - cy))
    for y in range(H):
        for x in range(0, W):
            f = math.hypot(x - cx, y - cy) / R if radial else y / (H - 1)
            px[x, y] = tuple(int(a + (b - a) * f) for a, b in zip(c0, c1))
    return im


def produkt(katalog, nazwa, maks_w, maks_h):
    im = Image.open(Path(katalog) / (nazwa + ".png")).convert("RGBA")
    # cień kontaktowy z łapacza kończy się prostokątem płaszczyzny — wygaszony elipsą wokół samego towaru (alfa > 200)
    a = im.getchannel("A"); bb = a.point(lambda v: 255 if v > 200 else 0).getbbox()
    if bb:
        w_, h_ = bb[2] - bb[0], bb[3] - bb[1]
        m = Image.new("L", im.size, 0)
        ImageDraw.Draw(m).ellipse((bb[0] - w_ * .12, bb[1] - h_ * .05, bb[2] + w_ * .12, bb[3] + h_ * .22), fill=255)
        m = m.filter(ImageFilter.GaussianBlur(max(4, int(min(w_, h_) * .06))))
        im.putalpha(Image.composite(a, Image.new("L", im.size, 0), m))
        im.putalpha(Image.eval(im.getchannel("A"), lambda v: v if v > 200 else int(v * .7)))
    im = im.crop(im.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())
    s = min(maks_w / im.width, maks_h / im.height)
    return im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))), Image.LANCZOS)


def wklej(tlo, im, x, y, cien=True):
    """Wkleja produkt (RGBA) lewym górnym rogiem w (x, y); miękki cień pod spodem przy ciemnym tle."""
    if cien:
        a = im.getchannel("A").filter(ImageFilter.GaussianBlur(18)).point(lambda v: int(v * .35))
        sh = Image.new("RGBA", im.size, (0, 0, 0, 0)); sh.putalpha(a); tlo.alpha_composite(sh, (int(x + 10), int(y + 16)))
    tlo.alpha_composite(im, (int(x), int(y)))


def pasek_logo(img, h_frac=.11, tlo=BIA, kol=NIEB):
    W, H = img.size; d = ImageDraw.Draw(img); h = int(H * h_frac)
    d.rectangle((0, H - h, W, H), fill=tlo)
    f = font(int(h * .5)); txt = "BRAXHORN MARKET"; w = d.textlength(txt, font=f)
    r = int(h * .3); cx = W - w - 60 - r * 2; cy = H - h // 2
    d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=kol, width=max(3, r // 4))
    d.text((cx + r + 18, cy - f.size * .62), txt, font=f, fill=kol)
    return H - h


def tekst_cien(img, xy, txt, f, kol=BIA, cien=(0, 0, 0, 120), off=4):
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0)); ImageDraw.Draw(sh).text((xy[0] + off, xy[1] + off), txt, font=f, fill=cien)
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(4))); ImageDraw.Draw(img).text(xy, txt, font=f, fill=kol)


def baner_alko(K, out):
    W, H = 1580, 1000
    img = gradient(W, H, (70, 46, 30), (10, 9, 12), radial=True, srodek=(.72, .45)).convert("RGBA")
    d = ImageDraw.Draw(img)
    for k in range(14):                                                  # półka baru: ciepłe smugi światła
        d.line((W * .45, 640 + k * 3, W, 640 + k * 3), fill=(90 - k * 4, 60 - k * 3, 36 - k * 2, 255))
    p = produkt(K, "alko", 760, 700); wklej(img, p, W - p.width - 70, 700 - p.height + 40)
    y0 = 90
    for i, s_ in enumerate(("NAJLEPSZE", "ALKOHOLE", "& TYTOŃ")):
        f = dopasuj(d, s_, 120, 700); tekst_cien(img, (70, y0 + i * 135), s_, f)
    d = ImageDraw.Draw(img); d.line((70, 520, 690, 500), fill=BIA, width=10)
    f = dopasuj(d, "Whisky & Tobacco", 96, 760, "SemiBold"); tekst_cien(img, (70, 600), "Whisky & Tobacco", f, kol=(236, 214, 170))
    pasek_logo(img); img.convert("RGB").save(out / "baner_f1.png")


def pin_ev(d, cx, cy, r, kol):
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=kol)
    d.polygon([(cx - r * .72, cy + r * .68), (cx + r * .72, cy + r * .68), (cx, cy + r * 1.75)], fill=kol)
    d.ellipse((cx - r * .74, cy - r * .74, cx + r * .74, cy + r * .74), fill=BIA)
    f = font(int(r * .78)); w = d.textlength("EV", font=f); d.text((cx - w / 2, cy - f.size * .62), "EV", font=f, fill=kol)


def baner_ev(K, out):
    W, H = 1580, 1000
    img = gradient(W, H, (250, 252, 248), (222, 232, 220)).convert("RGBA"); d = ImageDraw.Draw(img)
    yb = pasek_logo(img, tlo=(246, 248, 244), kol=ZIEL)
    d.rectangle((0, 0, W - 1, yb), outline=ZIEL, width=26)
    # bez rysunku auta i ładowarki (ZASADA: żadnych samochodów; 8.12 „samochodziki”) — znak EV, hasło i informacje
    pin_ev(d, 300, 330, 190, ZIEL)
    f = dopasuj(d, "Naładuj się do pełna!", 100, 900); d.text((600, 110), "Naładuj się do pełna!", font=f, fill=ZIEL)
    f2 = font(58, "SemiBold")
    for i, s_ in enumerate(("Stacja ładowania", "na parkingu marketu", "moc do 150 kW")):
        d.text((600, 260 + i * 80), s_, font=f2, fill=(40, 52, 44))
    f3 = font(42, "Bold"); x = 600
    for s_ in ("24 h", "2 stanowiska", "płatność kartą"):
        w = d.textlength(s_, font=f3) + 60; d.rounded_rectangle((x, 560, x + w, 645), 42, fill=ZIEL)
        d.text((x + 30, 578), s_, font=f3, fill=BIA); x += w + 24
    img.convert("RGB").save(out / "baner_f2.png")


def baner_dowoz(K, out):
    W, H = 1580, 1000
    img = gradient(W, H, (34, 96, 196), NIEB2).convert("RGBA"); d = ImageDraw.Draw(img)
    yb = pasek_logo(img)
    p = produkt(K, "dowoz", 760, 760); wklej(img, p, 20, yb - p.height + 10)
    for i, s_ in enumerate(("ZAKUPY", "Z DOWOZEM")):
        f = dopasuj(d, s_, 140, 760); tekst_cien(img, (790, 80 + i * 160), s_, f)
    d = ImageDraw.Draw(img)
    for i, s_ in enumerate(("Zamów online", "dowieziemy pod drzwi")):
        f = dopasuj(d, s_, 54, 600, "Bold"); y = 470 + i * 110
        d.rounded_rectangle((790, y, 790 + d.textlength(s_, font=f) + 70, y + 88), 44, fill=POM); d.text((825, y + 14), s_, font=f, fill=BIA)
    f = font(46, "SemiBold"); d.text((800, 720), "już od 50 zł — tego samego dnia", font=f, fill=(220, 232, 250))
    img.convert("RGB").save(out / "baner_f3.png")


def baner_zdrowa(K, out):
    W, H = 1580, 1000
    img = gradient(W, H, (30, 88, 186), NIEB2).convert("RGBA"); d = ImageDraw.Draw(img)
    yb = pasek_logo(img)
    d.line((W // 2, 60, W // 2, yb - 60), fill=(255, 255, 255, 180), width=6)
    for x0, (a, b), prod in ((50, ("ZDROWA", "ŻYWNOŚĆ"), "miska"), (W // 2 + 50, ("KUCHNIE", "ŚWIATA"), "pieczywo")):
        for i, s_ in enumerate((a, b)):
            f = dopasuj(d, s_, 104, W // 2 - 110); tekst_cien(img, (x0, 50 + i * 115), s_, f)
        d = ImageDraw.Draw(img)
        d.ellipse((x0 + 60, 330, x0 + 640, yb - 40), fill=(255, 255, 255, 255), outline=(200, 220, 246), width=10)
        p = produkt(K, prod, 470, 420); wklej(img, p, x0 + 350 - p.width // 2, (330 + yb - 40) // 2 - p.height // 2, cien=False)
        d = ImageDraw.Draw(img)
    img.convert("RGB").save(out / "baner_f4.png")


def baner_wszystko(K, out):
    W, H = 1580, 1000
    img = gradient(W, H, (30, 88, 186), NIEB2).convert("RGBA"); d = ImageDraw.Draw(img)
    yb = pasek_logo(img)
    for i, s_ in enumerate(("WSZYSTKO", "I BLISKO")):
        f = dopasuj(d, s_, 128, 600); tekst_cien(img, (60, 170 + i * 150), s_, f)
    d = ImageDraw.Draw(img); d.line((64, 500, 560, 470), fill=POM, width=12)
    f = font(46, "SemiBold"); d.text((64, 560), "codziennie 7:00–22:00", font=f, fill=(220, 232, 250))
    kaf = [("1_croissant", "Pieczywo"), ("1_food_apple_01", "Owoce"), ("1_yellow_onion", "Warzywa"),
           ("ser", "Nabiał"), ("1_wino", "Wina"), ("1_carrot_cake", "Słodycze")]
    for k, (prod, nap) in enumerate(kaf):
        cx, cy = 720 + (k % 3) * 285, 60 + (k // 3) * 400
        d.rounded_rectangle((cx, cy, cx + 260, cy + 300), 24, fill=BIA)
        p = produkt(K, prod, 210, 200); wklej(img, p, cx + 130 - p.width // 2, cy + 120 - p.height // 2, cien=False)
        d = ImageDraw.Draw(img)
        d.rounded_rectangle((cx + 12, cy + 236, cx + 248, cy + 288), 14, fill=POM)
        f = dopasuj(d, nap, 38, 220, "Bold"); d.text((cx + 130 - d.textlength(nap, font=f) / 2, cy + 241), nap, font=f, fill=BIA)
    img.convert("RGB").save(out / "baner_f5.png")


def plakaty(K, out):
    """Plakaty w witrynach parteru (m3): zdjęcie towaru, hasło i cena w ramce w barwach promocji."""
    W, H = 640, 500
    for k, (prod, nap, cena, kol) in enumerate((("miska", "OWOCE", "4,99 zł/kg", (214, 40, 36)), ("pieczywo", "PIECZYWO", "1,49 zł", (246, 134, 28)),
                                                  ("ciasta", "CIASTA", "−20%", (24, 74, 168)), ("1_bananas", "TANIEJ", "3,99 zł/kg", (250, 196, 30)),
                                                  ("1_wino", "WINA", "−30%", (120, 24, 40)), ("warzywa", "WARZYWA", "2,99 zł/kg", (46, 150, 78)))):
        img = Image.new("RGBA", (W, H), kol + (255,)); d = ImageDraw.Draw(img)
        d.rounded_rectangle((22, 92, W - 22, H - 22), 18, fill=(252, 250, 246))
        f = dopasuj(d, nap, 64, W - 60); tc = BIA if sum(kol) < 600 else (30, 30, 30)
        d.text((W / 2 - d.textlength(nap, font=f) / 2, 14), nap, font=f, fill=tc)
        p = produkt(K, prod, 400, 330); wklej(img, p, 40, H - 40 - p.height, cien=False)
        d = ImageDraw.Draw(img); f = dopasuj(d, cena, 64, 230)
        bx = W - 40 - d.textlength(cena, font=f) - 30
        d.rounded_rectangle((bx, 120, W - 34, 120 + f.size + 34), 16, fill=(230, 30, 30)); d.text((bx + 15, 132), cena, font=f, fill=BIA)
        img.convert("RGB").save(out / ("plakat_m%d.png" % (k + 1)))


def przychodnia(K, out):
    W, H = 2440, 400                                                    # niebieski baner rejestracji (9,4 × 1,54 m)
    img = gradient(W, H, (34, 70, 170), (16, 40, 120)).convert("RGBA"); d = ImageDraw.Draw(img)
    f = font(150); tekst_cien(img, (60, 40), "PRZYCHODNIA", f); d = ImageDraw.Draw(img)
    f2 = font(70, "Bold"); d.rounded_rectangle((70, 250, 70 + d.textlength("REJESTRACJA", font=f2) + 60, 360), 18, fill=(226, 40, 40))
    d.text((100, 262), "REJESTRACJA", font=f2, fill=BIA)
    f3 = font(74, "Bold")
    for i, s_ in enumerate(("LEKARZE", "LABORATORIUM", "REHABILITACJA")):
        d.text((W - 60 - d.textlength(s_, font=f3), 40 + i * 110), s_, font=f3, fill=BIA)
    img.convert("RGB").save(out / "baner_przychodnia.png")
    W, H = 2280, 400                                                    # zielony pas szyldu na szczycie (9,5 × 1,67 m)
    img = gradient(W, H, (52, 168, 96), (28, 120, 66)).convert("RGBA"); d = ImageDraw.Draw(img)
    cx, cy, r = 190, 200, 130                                           # krzyż medyczny w kole
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=BIA)
    d.rectangle((cx - 30, cy - 90, cx + 30, cy + 90), fill=(28, 120, 66)); d.rectangle((cx - 90, cy - 30, cx + 90, cy + 30), fill=(28, 120, 66))
    f = dopasuj(d, "CENTRUM MEDYCZNE", 170, 1300); tekst_cien(img, (370, 100), "CENTRUM MEDYCZNE", f)
    d = ImageDraw.Draw(img); f2 = font(66, "Bold")
    d.rectangle((1760, 60, W - 30, 340), fill=BIA)
    for i, s_ in enumerate(("GABINETY", "LEKARSKIE", "REHABILITACJA")):
        d.text((1790, 78 + i * 86), s_, font=f2, fill=(28, 120, 66))
    img.convert("RGB").save(out / "szyld_przychodnia.png")
    W, H = 1020, 200                                                    # szyld apteki nad witryną
    img = Image.new("RGBA", (W, H), (34, 140, 72, 255)); d = ImageDraw.Draw(img)
    d.rectangle((40, 40, 160, 160), fill=BIA); d.rectangle((84, 52, 116, 148), fill=(34, 140, 72)); d.rectangle((52, 84, 148, 116), fill=(34, 140, 72))
    f = font(120); d.text((210, 20), "APTEKA", font=f, fill=BIA)
    img.convert("RGB").save(out / "apteka_szyld.png")
    W, H = 460, 640                                                     # gablota z godzinami otwarcia
    img = Image.new("RGBA", (W, H), (250, 250, 248, 255)); d = ImageDraw.Draw(img)
    d.rectangle((0, 0, W, 92), fill=(28, 120, 66)); d.text((24, 22), "PRZYCHODNIA", font=font(46), fill=BIA)
    f, f2 = font(30, "Bold"), font(28, "Medium")
    for i, (a, b) in enumerate((("pon.–pt.", "7:00–20:00"), ("sobota", "8:00–14:00"), ("niedziela", "nieczynne"))):
        d.text((24, 120 + i * 48), a, font=f2, fill=(40, 40, 40)); d.text((250, 120 + i * 48), b, font=f, fill=(20, 20, 20))
    d.line((24, 280, W - 24, 280), fill=(200, 200, 196), width=3)
    for i, s_ in enumerate(("internista", "pediatra", "kardiolog", "ortopeda", "laboratorium", "rehabilitacja")):
        d.text((24, 300 + i * 52), "• " + s_, font=f2, fill=(40, 40, 40))
    img.convert("RGB").save(out / "przychodnia_tablica.png")


def witamy_i_billboard(K, out):
    W, H = 800, 400
    img = Image.new("RGBA", (W, H), (244, 244, 241, 255)); d = ImageDraw.Draw(img)
    f = font(64, "SemiBold"); d.text((W / 2 - d.textlength("Witamy w", font=f) / 2, 70), "Witamy w", font=f, fill=NIEB)
    f = dopasuj(d, "BRAXHORN MARKET", 96, W - 60); d.text((W / 2 - d.textlength("BRAXHORN MARKET", font=f) / 2, 170), "BRAXHORN MARKET", font=f, fill=NIEB)
    img.convert("RGB").save(out / "market_witamy.png")
    W, H = 2048, 1004
    img = gradient(W, H, (252, 140, 52), (238, 104, 30)).convert("RGBA"); d = ImageDraw.Draw(img)
    for i, s_ in enumerate(("ZRÓB ZAKUPY ZA MIN. 100 ZŁ", "I KUP CIASTO TANIEJ")):
        f = dopasuj(d, s_, 104, 1150); tekst_cien(img, (80, 90 + i * 130), s_, f)
    d = ImageDraw.Draw(img); f = font(210); d.text((80, 430), "-40%", font=f, fill=(255, 236, 64))
    f2 = font(64, "Bold"); w = d.textlength("BRAXHORN MARKET", font=f2)
    d.rounded_rectangle((90, 720, 150 + w, 830), 24, fill=NIEB); d.text((120, 735), "BRAXHORN MARKET", font=f2, fill=BIA)
    p = produkt(K, "ciasta", 820, 760); wklej(img, p, W - p.width - 60, H - p.height - 70)
    d = ImageDraw.Draw(img); d.ellipse((1240, 60, 1560, 380), fill=(230, 30, 30)); f3 = font(92)
    for i, s_ in enumerate(("14,99", "zł")):
        d.text((1400 - d.textlength(s_, font=f3) / 2, 118 + i * 100), s_, font=f3, fill=BIA)
    img.convert("RGB").save(out / "billboard_market.png")


def fasada_szklo(K, out):
    """Ściana kurtynowa klatki przy uliczce (m5, m6): tafle odbijające niebo (każda w nieco innym odcieniu, jaśniej u góry),
    szare ramy aluminiowe — pole 13 m wysokie, 10 rzędów; „5” — 5 kolumn (bok 6,5 m), „1” — 1 kolumna (wąskie boki)."""
    import random
    for kol_n, W in ((5, 1280), (1, 256)):
        H = 2048; img = Image.new("RGB", (W, H)); d = ImageDraw.Draw(img); rnd = random.Random(kol_n)
        cw, rh = W / kol_n, H / 10
        for r in range(10):
            for c in range(kol_n):
                f = r / 9; b = rnd.uniform(-10, 10)
                g0 = tuple(int(v + b) for v in (176 - 60 * f, 192 - 58 * f, 206 - 50 * f))
                g1 = tuple(int(v + b) for v in (150 - 56 * f, 168 - 56 * f, 186 - 50 * f))
                x0, y0 = int(c * cw), int(r * rh)
                for y in range(int(rh)):
                    q = y / rh; d.line((x0, y0 + y, int(x0 + cw), y0 + y), fill=tuple(int(a + (bb - a) * q) for a, bb in zip(g0, g1)))
                d.line((x0, y0 + rh * .35, x0 + cw, y0 + rh * .2), fill=tuple(min(255, v + 18) for v in g0), width=int(rh * .12))   # refleks
        for c in range(kol_n + 1):
            x = int(c * cw); d.rectangle((x - 9, 0, x + 9, H), fill=(128, 132, 136))
        for r in range(11):
            y = int(r * rh); d.rectangle((0, y - 8, W, y + 8), fill=(128, 132, 136))
        img.save(out / ("fasada_szklo_%d.png" % kol_n))


def przedsionek(K, out):
    """Przedsionek (układ właściciela 8.12): ściana sklepiku GSM z gadżetami (skany Poly Haven), jego szyld, gazetki w stojaku."""
    W, H = 1600, 800                                                    # ściana z towarem 2,9 × 1,45 m: panel ryflowany, haczyki
    img = Image.new("RGBA", (W, H), (226, 226, 222, 255)); d = ImageDraw.Draw(img)
    for y in range(0, H, 40): d.rectangle((0, y, W, y + 6), fill=(196, 196, 192, 255))
    p = produkt(K, "gsm", 1300, 560); wklej(img, p, (W - p.width) // 2, H - p.height - 60, cien=False)
    d = ImageDraw.Draw(img); f = font(34, "Bold")
    for k, (x, c) in enumerate(((180, "59,99 zł"), (620, "1499 zł"), (1060, "129 zł"), (1400, "249 zł"))):
        d.rounded_rectangle((x, H - 52, x + 170, H - 8), 10, fill=(230, 30, 30)); d.text((x + 14, H - 49), c, font=f, fill=BIA)
    img.convert("RGB").save(out / "gsm_sciana.png")
    W, H = 1440, 200
    img = gradient(W, H, (24, 34, 60), (12, 18, 34)).convert("RGBA"); d = ImageDraw.Draw(img)
    f = dopasuj(d, "GSM · AKCESORIA · SERWIS", 110, W - 80); d.text((W / 2 - d.textlength("GSM · AKCESORIA · SERWIS", font=f) / 2, 30), "GSM · AKCESORIA · SERWIS", font=f, fill=(255, 196, 40))
    img.convert("RGB").save(out / "gsm_szyld.png")
    W, H = 1200, 450                                                    # 3 gazetki obok siebie w kieszeni stojaka
    img = Image.new("RGBA", (W, H), (60, 62, 66, 255))
    for k, (prod, haslo, kol) in enumerate((("dowoz", "OKAZJE TYGODNIA", (214, 40, 36)), ("miska", "ŚWIEŻE OWOCE", NIEB), ("ciasta", "SŁODKI WEEKEND", POM))):
        x0 = 20 + k * 393; d = ImageDraw.Draw(img)
        d.rectangle((x0, 10, x0 + 373, H - 10), fill=(250, 250, 248, 255)); d.rectangle((x0, 10, x0 + 373, 96), fill=kol + (255,))
        f = dopasuj(d, "GAZETKA", 52, 340); d.text((x0 + 16, 18), "GAZETKA", font=f, fill=BIA)
        f = dopasuj(d, haslo, 34, 340, "Bold"); d.text((x0 + 16, 108), haslo, font=f, fill=kol)
        p = produkt(K, prod, 330, 230); wklej(img, p, x0 + 186 - p.width // 2, H - 30 - p.height, cien=False)
        d = ImageDraw.Draw(img); d.text((x0 + 16, H - 52), "BRAXHORN MARKET", font=font(26, "Bold"), fill=NIEB)
    img.convert("RGB").save(out / "gazetka.png")


if __name__ == "__main__":
    K, out = sys.argv[1], Path(sys.argv[2]); out.mkdir(parents=True, exist_ok=True)
    for fn in (fasada_szklo, przedsionek, baner_alko, baner_ev, baner_dowoz, baner_zdrowa, baner_wszystko, plakaty, przychodnia, witamy_i_billboard):
        try: fn(K, out); print("ok", fn.__name__)
        except FileNotFoundError as e: print("brak zdjęcia produktu", fn.__name__, e)
    # rozmiary w grze (telefon: naklejki leżą w pamięci w pełnej rozdzielczości) — ok. 3,4 px/cm na banerze 3,7 m
    ROZM = {"baner_f1": (1264, 800), "baner_f2": (1264, 800), "baner_f3": (1264, 800), "baner_f4": (1264, 800), "baner_f5": (1264, 800),
            "billboard_market": (1600, 784), "baner_przychodnia": (1830, 300), "szyld_przychodnia": (1710, 300),
            "fasada_szklo_5": (640, 1024), "fasada_szklo_1": (128, 1024)}
    for k, wh in ROZM.items():
        p_ = out / (k + ".png")
        if p_.exists():
            im = Image.open(p_)
            if im.size != wh: im.convert("RGB").resize(wh, Image.LANCZOS).save(p_, optimize=True)
