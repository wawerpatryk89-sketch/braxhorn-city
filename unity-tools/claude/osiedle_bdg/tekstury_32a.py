"""MIASTO R1 — tekstury nakładane na tynk 32a (UV1, 0..1 na całą ścianę/pas), rysowane skryptem, bez zdjęć Google.

- graffiti_32a.png  — „PDW FRYZJER HWDP” sprayem na żółtym pasie ściany z wejściem (IMG_1427; właściciel: HWDP można),
                      litery 0,85–2,08 m nad terenem, od 0,75 do 7,7 m od wschodniego narożnika, mała niebieska wrzutka.
- napis_32a.png     — „32a / M. SKŁODOWSKIEJ-CURIE” ciemną farbą na jaśniejszym polu (zdjęcie szczytu 32a).
- brud_*.png        — zacieki i zawilgocenia (mnożnik jasności, 1 = czysto): pionowe zacieki spod attyki, ciemny pas
                      w połowie wysokości jak na zdjęciu, jaśniejsze plamy; ściana z wejściem lżej, ślepa ściana mocniej.
Czcionki: DejaVu (system) — napis adresowy jest prostym bezszeryfowym pismem, jak na zdjęciu.
"""
import math
import random
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

FONT_B = "/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf"


def graffiti(out, W_m=9.3, H_m=1.45, v0=0.65, px_m=220):
    W, H = int(W_m * px_m), int(H_m * px_m)
    R = random.Random(32)
    ink = Image.new("L", (W, H), 0); d = ImageDraw.Draw(ink)
    # litery prowadzone kreską markera: rysuję tekst konturem fontu cienkim (pismo odręczne), potem drgania
    words = [("PDW", .75, 2.55), ("FRYZJER", 2.85, 5.85), ("HWDP", 6.05, 7.70)]
    top, bot = 2.08 - v0, 0.86 - v0                                # w metrach od dołu pasa
    for txt, a, b in words:
        size = int((top - bot) * px_m * 1.32)
        f = ImageFont.truetype(FONT_B, size)
        tw = d.textlength(txt, font=f)
        lay = Image.new("L", (int(tw) + 40, size + 60), 0); dl = ImageDraw.Draw(lay)
        dl.text((20, 10), txt, font=f, fill=255)
        lay = lay.crop(lay.getbbox())                                # litera wypełnia całą wysokość pola (jak na zdjęciu)
        lay = lay.resize((int((b - a) * px_m), int((top - bot) * px_m)), Image.LANCZOS)
        # odręczne pismo markerem: oś litery (szkielet) pogrubiona do ~6 cm, z drganiem ręki
        from skimage.morphology import skeletonize
        arr = np.array(lay, np.float32) / 255 > .5
        sk = skeletonize(arr).astype(np.float32)
        hh, ww = sk.shape
        yy, xx = np.mgrid[0:hh, 0:ww]
        dx = (np.sin(yy / 23.0 + R.random() * 6) * 2.5 + np.sin(xx / 41.0) * 1.5).astype(np.float32)
        dy = (np.sin(xx / 29.0 + R.random() * 6) * 2.5).astype(np.float32)
        import cv2
        sk = cv2.remap(sk, (xx + dx).astype(np.float32), (yy + dy).astype(np.float32), cv2.INTER_LINEAR)
        r = max(2, int(.028 * px_m))
        kreska = cv2.dilate((sk > .2).astype(np.uint8) * 255, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * r + 1, 2 * r + 1)))
        kreska = cv2.GaussianBlur(kreska, (0, 0), 1.2).astype(np.float32) / 255
        sh = Image.fromarray((kreska * 255).astype(np.uint8)).transform(lay.size, Image.AFFINE, (1, R.uniform(-.08, .03), 0, 0, 1, 0), Image.BICUBIC)
        ink.paste(sh, (int(a * px_m), int(H - top * px_m)), sh)
    a = np.array(ink, np.float32) / 255
    # zacieki farby w dół z części kresek
    rng = np.random.default_rng(5)
    for _ in range(26):
        x = int(rng.uniform(.8, 7.6) * px_m); ys = np.nonzero(a[:, x] > .5)[0]
        if len(ys) == 0: continue
        y0 = ys.max(); L = int(rng.uniform(.03, .16) * px_m)
        for y in range(y0, min(H - 1, y0 + L)):
            a[y, x - 1:x + 2] = np.maximum(a[y, x - 1:x + 2], 1 - (y - y0) / L * .7)
    # mgiełka sprayu
    a = np.maximum(a, np.array(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4)), np.float32) / 255 * .35)
    rgba = np.zeros((H, W, 4), np.uint8); rgba[..., :3] = (18, 18, 20); rgba[..., 3] = (np.clip(a, 0, 1) * 235).astype(np.uint8)
    # niebieska wrzutka (mazaj) na „FRYZJER”
    tag = Image.new("L", (W, H), 0); dt = ImageDraw.Draw(tag)
    pts = [(3.55 + .25 * math.sin(i * .9) + i * .03, .55 + .18 * math.cos(i * 1.7)) for i in range(28)]
    dt.line([(int(x * px_m), int(H - y * px_m)) for x, y in pts], fill=255, width=7)
    ta = np.array(tag, np.float32) / 255
    m = ta > .1
    rgba[m, :3] = (70, 90, 170); rgba[m, 3] = np.maximum(rgba[m, 3], (ta[m] * 200).astype(np.uint8))
    Image.fromarray(rgba, "RGBA").save(out)


def napis(out, W_m=5.6, H_m=3.0, px_m=200, nr="32a"):
    W, H = int(W_m * px_m), int(H_m * px_m)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    # jaśniejsze pole (stara farba), lekko nierówne brzegi
    pole = Image.new("L", (W, H), 0); dp = ImageDraw.Draw(pole)
    dp.rectangle((int(.1 * px_m), int(.1 * px_m), W - int(.1 * px_m), H - int(.1 * px_m)), fill=150)
    pole = pole.filter(ImageFilter.GaussianBlur(6))
    rgba = np.zeros((H, W, 4), np.uint8); rgba[..., :3] = (226, 216, 190); rgba[..., 3] = np.array(pole)
    img = Image.fromarray(rgba, "RGBA"); d = ImageDraw.Draw(img)
    f1 = ImageFont.truetype(FONT_B, int(1.15 * px_m)); f2 = ImageFont.truetype(FONT_B, int(.46 * px_m))
    t1 = nr; w1 = d.textlength(t1, font=f1)
    d.text((W - int(.35 * px_m) - w1, int(.15 * px_m)), t1, font=f1, fill=(28, 28, 30, 245))
    t2 = "M. SKŁODOWSKIEJ-CURIE"; w2 = d.textlength(t2, font=f2)
    d.text(((W - w2) / 2, int(1.85 * px_m)), t2, font=f2, fill=(28, 28, 30, 245))
    img.save(out)


def brud(out, W_m, H_m, sila, pas_srodek=None, seed=1, px_m=24):
    W, H = int(W_m * px_m), int(H_m * px_m)
    rng = np.random.default_rng(seed)
    m = np.ones((H, W), np.float32)
    y = np.arange(H)[:, None] / px_m                                 # metry od góry
    # zacieki spod attyki: pionowe smugi o różnej długości
    for _ in range(int(W_m * 3)):
        x = rng.uniform(0, W_m); L = rng.uniform(2, 14); s = rng.uniform(.04, .22) * sila
        w = rng.uniform(.15, .6)
        xs = np.arange(W)[None, :] / px_m
        prof = np.exp(-((xs - x) / w) ** 2) * np.clip(1 - y / L, 0, 1) ** 1.5
        m -= s * prof
    # ciemniejszy pas zawilgocenia na wysokości złącza płyt (jak na zdjęciu, ok. połowy ściany wejściowej)
    if pas_srodek:
        yc, hh = pas_srodek
        noise = np.array(Image.fromarray((rng.random((H // 8 + 1, W // 8 + 1)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
        band = np.exp(-((y - yc) / hh) ** 2) * (.5 + .5 * noise)
        m -= .25 * sila * band
        for _ in range(int(W_m * 4)):                               # smugi w dół z pasa
            x = rng.uniform(0, W_m); L = rng.uniform(.5, 4); xs = np.arange(W)[None, :] / px_m
            m -= .12 * sila * np.exp(-((xs - x) / .08) ** 2) * (np.clip((y - yc) / L, 0, 1) > 0) * np.clip(1 - (y - yc) / L, 0, 1)
    # drobne plamy
    noise = np.array(Image.fromarray((rng.random((H // 4 + 1, W // 4 + 1)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
    m -= .06 * sila * noise
    m = np.clip(m, .45, 1)
    Image.fromarray((m * 255).astype(np.uint8), "L").save(out)


def napis_blok(out, nr, W_m=5.2, H_m=2.1, px_m=200):
    """Napis na szczycie bloku czterokondygnacyjnego (IMG_1611: „M. SKŁODOWSKIEJ / -CURIE 30” czarną farbą, bez pola)."""
    W, H = int(W_m * px_m), int(H_m * px_m)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    f = ImageFont.truetype(FONT_B, int(.62 * px_m))
    for i, txt in enumerate(("M. SKŁODOWSKIEJ", "-CURIE " + nr)):
        w = d.textlength(txt, font=f)
        lay = Image.new("RGBA", (int(w) + 10, int(.8 * px_m)), (0, 0, 0, 0)); ImageDraw.Draw(lay).text((0, 0), txt, font=f, fill=(30, 30, 32, 240))
        lay = lay.resize((min(W - 20, int(w * .82)), lay.height))
        img.alpha_composite(lay, (W - lay.width - 10, int((.15 + i * .9) * px_m)))
    img.save(out)


def napis_pest8(out, W_m=5.2, H_m=2.1, px_m=200):
    """Napis na płd. szczycie bloku Pestalozziego 8 (Street View 09.2025, p01 i p37: „PESTALOZZIEGO” nad dużą cyfrą „8”,
    ciemnoszare litery bez pola, wprost na tynku)."""
    W, H = int(W_m * px_m), int(H_m * px_m)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for txt, wys, y, szer in (("PESTALOZZIEGO", .55, .10, .92), ("8", 1.25, .78, None)):
        f = ImageFont.truetype(FONT_B, int(wys * px_m * 1.25))
        w = ImageDraw.Draw(img).textlength(txt, font=f)
        lay = Image.new("RGBA", (int(w) + 10, int(wys * px_m * 1.5)), (0, 0, 0, 0)); ImageDraw.Draw(lay).text((0, 0), txt, font=f, fill=(48, 48, 52, 235))
        lay = lay.crop(lay.getbbox())
        if szer: lay = lay.resize((int(W * szer), int(wys * px_m)))
        img.alpha_composite(lay, ((W - lay.width) // 2, int(y * px_m)))
    img.save(out)


def graffiti_wks(out, W=1560, H=576):
    """Graffiti kibiców na ścianie wieżowca Wyszyńskiego 7 nad garażami (p51, p54, p55): litery „WKS” — białe wypełnienie,
    czarny obrys, niebieskie cieniowanie i plama tła. Same litery (napis), bez herbu klubu."""
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    R = random.Random(7)
    for _ in range(26):                                                            # niebieska plama tła (spray)
        x, y, r = R.uniform(.08, .92) * W, R.uniform(.3, .75) * H, R.uniform(.08, .16) * H
        d.ellipse([x - r * 2.2, y - r, x + r * 2.2, y + r], fill=(118, 176, 214, 255))
    f = ImageFont.truetype(FONT_B, int(H * .82))
    wa = Image.new("RGBA", (W, H), (0, 0, 0, 0)); dw = ImageDraw.Draw(wa)
    dw.text((int(W * .06) + 18, -int(H * .06) + 18), "WKS", font=f, fill=(40, 70, 140, 255), stroke_width=26, stroke_fill=(40, 70, 140, 255))
    dw.text((int(W * .06), -int(H * .06)), "WKS", font=f, fill=(244, 244, 240, 255), stroke_width=20, stroke_fill=(20, 20, 24, 255))
    wa = wa.transform((W, H), Image.AFFINE, (1, .18, -60, 0, 1, 0), resample=Image.BICUBIC)
    img.alpha_composite(wa)
    a = np.asarray(img).copy(); a[..., 3] = np.where(a[..., 3] > 110, 255, 0).astype(np.uint8)
    Image.fromarray(a, "RGBA").save(out)


def mural_wysz5(out, W=1024, H=1080, seed=5):
    """ZAPAS bez klucza (1.12 01:26 właściciel przysłał plik muralu — paczka braxhorn-sklep-bydgoszcz-mural-wysz5-01).
    Mural na płn. szczycie Wyszyńskiego 5 (właściciel 30.11, 21:01: mural w tym miejscu, na całą ścianę). Własny projekt
    (ryba z kolorowych łusek, fale, słońce, łódka, mewy) — nie kopia muralu ze zdjęcia (cudze dzieło); farba na tynku:
    nierówne brzegi, ziarno z tynku pod farbą, bez ramy."""
    R = random.Random(seed)
    S = 2; w, h = W * S, H * S
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    K = (24, 22, 30, 255)                                   # kontur (ciemny fiolet)
    lw = 10 * S
    # tło: niebo od różu przez pomarańcz do turkusu (pasy jak malowane wałkiem)
    pasy = [(250, 196, 140), (247, 170, 120), (238, 140, 120), (214, 120, 140), (160, 118, 168), (96, 132, 186), (60, 160, 190)]
    for i, c in enumerate(pasy):
        y0, y1 = int(h * i * .58 / len(pasy)), int(h * (i + 1) * .58 / len(pasy)) + 2
        d.rectangle([0, y0, w, y1], fill=c + (255,))
    # słońce z promieniami
    cx, cy, r = int(w * .66), int(h * .25), int(w * .16)
    for k in range(24):
        a0, a1 = k * 2 * math.pi / 24, (k + .35) * 2 * math.pi / 24
        d.polygon([(cx, cy), (cx + math.cos(a0) * r * 2.4, cy + math.sin(a0) * r * 2.4), (cx + math.cos(a1) * r * 2.4, cy + math.sin(a1) * r * 2.4)],
                  fill=(255, 222, 140, 70))
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(255, 200, 70, 255), outline=K, width=lw)
    d.ellipse([cx - r * .62, cy - r * .62, cx + r * .62, cy + r * .62], fill=(255, 232, 140, 255))
    # morze: warstwy fal z grzebieniami (łuki)
    fale = [(.56, (40, 120, 170)), (.64, (28, 98, 150)), (.73, (22, 78, 128)), (.83, (16, 58, 104)), (.93, (12, 40, 80))]
    for j, (yf, c) in enumerate(fale):
        y = int(h * yf); A = int(h * .025); L = int(w / (5 + j))
        pts = [(0, h)] + [(x, y + A * math.sin(2 * math.pi * x / L + j * 1.3)) for x in range(0, w + 8, 8)] + [(w, h)]
        d.polygon(pts, fill=c + (255,))
        d.line(pts[1:-1], fill=K, width=lw // 2)
        for x0 in range(int(-L * .25), w, L):                     # białe grzebienie
            xs = x0 + L * .25
            yy = y + A * math.sin(2 * math.pi * xs / L + j * 1.3)
            d.arc([xs - L * .22, yy - A * 1.2, xs + L * .22, yy + A * 1.6], 200, 340, fill=(236, 244, 246, 255), width=lw // 2)
    # wielka ryba z łusek-trójkątów (płynie w górę, w lewo)
    fx, fy, fa, fb, rot = w * .40, h * .52, w * .33, h * .14, math.radians(-14)
    def P(u, v):
        x, y = u * fa, v * fb
        return (fx + x * math.cos(rot) - y * math.sin(rot), fy + x * math.sin(rot) + y * math.cos(rot))
    ogon = [P(.86, 0), P(1.32, -.95), P(1.18, 0), P(1.32, .95)]
    d.polygon(ogon, fill=(60, 168, 176, 255), outline=K); d.line(ogon + [ogon[0]], fill=K, width=lw)
    cialo = [P(math.cos(t), math.sin(t) * (1 - .25 * math.cos(t))) for t in [i * 2 * math.pi / 120 for i in range(120)]]
    d.polygon(cialo, fill=(250, 150, 60, 255))
    kol = [(250, 150, 60), (246, 108, 72), (255, 196, 80), (90, 190, 170), (60, 140, 190), (236, 90, 120), (255, 226, 150)]
    for iu in range(-9, 9):
        for iv in range(-5, 6):
            u0, v0 = iu / 9.5, iv / 5.4
            if (u0 / .98) ** 2 + (v0 / .9) ** 2 > 1: continue
            tri = [P(u0, v0), P(u0 + .105, v0 + .09), P(u0 + .105, v0 - .09)] if (iu + iv) % 2 else [P(u0 + .105, v0), P(u0, v0 + .09), P(u0, v0 - .09)]
            d.polygon(tri, fill=R.choice(kol) + (255,), outline=K)
    d.line(cialo + [cialo[0]], fill=K, width=lw)
    for t, c in ((-.55, (255, 220, 120)),):                    # skrzela
        d.arc([P(t, 0)[0] - fb * .6, P(t, 0)[1] - fb * .8, P(t, 0)[0] + fb * .6, P(t, 0)[1] + fb * .8], 300, 60, fill=K, width=lw)
    ok = P(-.74, -.18); ro = fb * .2
    d.ellipse([ok[0] - ro, ok[1] - ro, ok[0] + ro, ok[1] + ro], fill=(250, 250, 244, 255), outline=K, width=lw)
    d.ellipse([ok[0] - ro * .45, ok[1] - ro * .45, ok[0] + ro * .45, ok[1] + ro * .45], fill=K)
    pl = [P(-.2, -.95), P(.2, -1.5), P(.42, -.88)]; d.polygon(pl, fill=(90, 190, 170, 255)); d.line(pl, fill=K, width=lw)
    # papierowa łódka z czerwonym żaglem na falach (prawo, dół)
    bx, by, bs = w * .80, h * .80, w * .085
    kad = [(bx - bs, by), (bx + bs, by), (bx + bs * .7, by + bs * .35), (bx - bs * .7, by + bs * .35)]
    d.polygon(kad, fill=(246, 240, 226, 255)); d.line(kad + [kad[0]], fill=K, width=lw)
    d.line([(bx, by), (bx, by - bs * 1.5)], fill=K, width=lw)
    zg = [(bx + 8, by - bs * 1.45), (bx + 8, by - bs * .1), (bx + bs * .9, by - bs * .1)]
    d.polygon(zg, fill=(222, 58, 64, 255)); d.line(zg + [zg[0]], fill=K, width=lw)
    # mewy
    for (gx, gy, gs) in ((.18, .14, .06), (.30, .22, .045), (.12, .30, .035), (.86, .44, .04)):
        X, Y, Sg = w * gx, h * gy, w * gs
        d.arc([X - Sg, Y - Sg * .5, X, Y + Sg * .5], 200, 340, fill=K, width=lw // 2 + 2)
        d.arc([X, Y - Sg * .5, X + Sg, Y + Sg * .5], 200, 340, fill=K, width=lw // 2 + 2)
    # bańki
    for _ in range(14):
        X, Y, r_ = R.uniform(w * .05, w * .45), R.uniform(h * .62, h * .9), R.uniform(8, 26) * S
        d.ellipse([X - r_, Y - r_, X + r_, Y + r_], outline=(230, 246, 250, 255), width=4 * S)
    im = im.resize((W, H), Image.LANCZOS)
    # farba na tynku: spray (ziarno) i miękkie krawędzie (mural malowany na ścianie, nie naklejony)
    a = np.array(im).astype(np.float32)
    rng = np.random.default_rng(seed)
    # ziarno daje tynk pod spodem (tynk_plamy) — bez szumu w pliku (mniejszy PNG)
    yy, xx = np.mgrid[0:H, 0:W]
    brzeg = np.minimum(np.minimum(xx, W - 1 - xx), np.minimum(yy, H - 1 - yy)).astype(np.float32)
    a[..., 3] = np.clip(brzeg / 14.0 + rng.normal(0, .25, a.shape[:2]), 0, 1) * 255
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").save(out)



def mural_zawisza(out, plik, W_m=13.1, H_m=3.35, udzial=.64, px_m=150):
    """Mural Zawiszy na ścianie baru (plik od właściciela, mural jego kolegi; zgoda 23.11, 08:01 i 15:28). Ściana W_m x H_m,
    mural od frontu przez `udzial` długości, na całą wysokość od 0,1 do 3,25 m. Rozciągnięcie w poziomie wynika z pomiaru
    na zdjęciu IMG_1631 (plik jest węższy niż malunek na ścianie); reszta ściany przezroczysta = gładki tynk."""
    W, H = int(W_m * px_m), int(H_m * px_m)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    m = Image.open(plik).convert("RGB")
    mw, mh = int(udzial * W_m * px_m), int((3.25 - .10) * px_m)
    m = m.resize((mw, mh), Image.LANCZOS)
    a = Image.new("L", (mw, mh), 255)
    img.paste(m, (0, H - int(3.25 * px_m)), a)
    img.save(out)


def tablica_bar(out, px=400):
    img = Image.new("RGBA", (px * 2, int(px * .48)), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    f = ImageFont.truetype(FONT_B, int(px * .2)); txt = "BAR MLECZNY"; w = d.textlength(txt, font=f)
    d.text(((img.width - w) / 2, int(px * .12)), txt, font=f, fill=(236, 236, 230, 255)); img.save(out)


def szyldy(out):
    """Szyldy budek (budki.py): ogólne nazwy potraw, bez marek (ZASADY 7.4)."""
    for plik, napisy, kol in (("szyld_bosna.png", [("BOSNA", .62), ("ZAPIEKANKI · HOT-DOG", .2)], (200, 30, 26, 255)),
                              ("szyld_burger.png", [("BURGERY", .58), ("100% WOŁOWINA · FRYTKI", .2)], (236, 196, 40, 255)),
                              ("szyld_zapiekanki.png", [("ZAPIEKANKI", .5), ("HOT-DOG · NAPOJE", .2)], (250, 236, 120, 255)),
                              ("szyld_lody.png", [("LODZIARNIA", .62), ("LODY TRADYCYJNE · KAWA", .2)], (236, 236, 232, 255)),
                              ("szyld_klub.png", [("KLUB", .62), ("MUZYKA · BAR · DO RANA", .2)], (255, 70, 200, 255)),
                              # 25.11 (Street View przed marketem, IMG_2145–2149): napisy ogólne, bez nazw lokali
                              ("szyld_bar.png", [("BAR", .62), ("ZAPIEKANKI · NAPOJE", .2)], (176, 176, 172, 255)),
                              ("szyld_kebab.png", [("KEBAB", .7)], (236, 236, 232, 255)),
                              ("szyld_kawa.png", [("KAWA · LODY", .5), ("CIASTA · DESERY", .2)], (236, 236, 232, 255)),
                              # 25.11 budynek 38B (IMG_2152/2153): adres na attyce, sklep spożywczy (bez logo sieci), sushi
                              ("szyld_sklep.png", [("SKLEP SPOŻYWCZY", .46), ("czynne 6–23", .22)], (255, 255, 255, 255)),
                              ("szyld_sushi.png", [("NOVA SUSHI", .62)], (255, 255, 255, 255))):   # 20:05: nazwa lokalu jak na zdjęciu   # klub w podcieniach Focha 2
        W, H = 1024, 256
        img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img); y = int(H * .06)
        for txt, wys in napisy:
            f = ImageFont.truetype(FONT_B, int(H * wys)); w = d.textlength(txt, font=f)
            while w > W * .94: f = ImageFont.truetype(FONT_B, f.size - 4); w = d.textlength(txt, font=f)   # 25.11: napis mieści się w szyldzie
            d.text(((W - w) / 2, y), txt, font=f, fill=kol); y += int(H * wys * 1.12)
        img.save(out / plik)


def litery_kebab(out):
    """Białe litery KEBAB na dachu kontenera (IMG_2146/2149) — karta z alfą: litery białe, tło przezroczyste."""
    W, H = 1024, 256
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img); f = ImageFont.truetype(FONT_B, 230)
    while d.textlength("KEBAB", font=f) > W * .97: f = ImageFont.truetype(FONT_B, f.size - 6)
    d.text(((W - d.textlength("KEBAB", font=f)) / 2, -18), "KEBAB", font=f, fill=(255, 255, 255, 255))
    img.save(out / "litery_kebab.png")


def napis_38b(out):
    """Adres na attyce pawilonu 38B (IMG_2152/2153): ciemnoszare litery, proporcja tekstury = proporcja pola 12 × 0,8 m."""
    W, H = 2400, 160
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img); txt = "M. Skłodowskiej-Curie 38B"
    f = ImageFont.truetype(FONT_B, 120)
    while d.textlength(txt, font=f) > W * .96: f = ImageFont.truetype(FONT_B, f.size - 4)
    d.text(((W - d.textlength(txt, font=f)) / 2, (H - f.size) / 2 - 8), txt, font=f, fill=(52, 54, 58, 255))
    img.save(out / "napis_38b.png")


def menu_bosna(out):
    """Tablica z menu busa z bosną (zdjęcie food trucka 00:04): czarna tablica, białe i żółte napisy kredą — ogólne potrawy."""
    W, H = 512, 1024
    img = Image.new("RGBA", (W, H), (26, 28, 28, 255)); d = ImageDraw.Draw(img)
    f1 = ImageFont.truetype(FONT_B, 92); f2 = ImageFont.truetype(FONT_B, 40); f3 = ImageFont.truetype(FONT_B, 34)
    d.text((W / 2 - d.textlength("MENU", font=f1) / 2, 40), "MENU", font=f1, fill=(250, 214, 60, 255))
    y = 190
    for nazwa, cena in (("BOSNA KLASYCZNA", "16 zł"), ("BOSNA OSTRA", "17 zł"), ("BOSNA Z SEREM", "18 zł"), ("BOSNA XXL", "22 zł"),
                        ("HOT-DOG", "10 zł"), ("FRYTKI", "9 zł"), ("NAPOJE", "6 zł")):
        d.text((36, y), nazwa, font=f2, fill=(240, 240, 236, 255)); d.text((W - 36 - d.textlength(cena, font=f3), y + 4), cena, font=f3, fill=(250, 214, 60, 255))
        y += 104
    d.rectangle([20, 20, W - 20, H - 20], outline=(220, 220, 214, 255), width=6)
    img.save(out / "menu_bosna.png")


def przystanki(out):
    """Przystanki (24.11): tablice z nazwą (granat, biały napis), znak D-15 (niebieski kwadrat, białe pole, autobus),
    rozkład jazdy (biała kartka z nagłówkiem i tabelą godzin)."""
    import paleta
    for k, nazwa in enumerate(paleta.PRZYSTANKI):
        W, H = 1600, 130
        img = Image.new("RGBA", (W, H), (24, 44, 96, 255)); d = ImageDraw.Draw(img)
        f = ImageFont.truetype(FONT_B, 76 if len(nazwa) < 30 else 58); w = d.textlength(nazwa.upper(), font=f)
        d.text(((W - w) / 2, (H - (76 if len(nazwa) < 30 else 58)) / 2 - 6), nazwa.upper(), font=f, fill=(255, 255, 255, 255))
        img.save(out / ("tabl_przyst_%d.png" % k))
    S_ = 512; img = Image.new("RGBA", (S_, S_), (0, 88, 168, 255)); d = ImageDraw.Draw(img)
    d.rectangle([12, 12, S_ - 12, S_ - 12], outline=(255, 255, 255, 255), width=10)
    d.rectangle([90, 90, S_ - 90, S_ - 90], fill=(255, 255, 255, 255))
    d.rounded_rectangle([130, 170, S_ - 130, 340], radius=26, fill=(20, 20, 22, 255))         # autobus z boku
    for x in range(150, S_ - 160, 52): d.rectangle([x, 190, x + 38, 250], fill=(255, 255, 255, 255))
    for x in (185, S_ - 185): d.ellipse([x - 30, 315, x + 30, 375], fill=(20, 20, 22, 255)); d.ellipse([x - 12, 333, x + 12, 357], fill=(255, 255, 255, 255))
    img.save(out / "znak_d15.png")
    img = Image.new("RGBA", (512, 700), (246, 244, 238, 255)); d = ImageDraw.Draw(img)
    f1 = ImageFont.truetype(FONT_B, 40); f2 = ImageFont.truetype(FONT_B, 22)
    d.rectangle([0, 0, 512, 70], fill=(24, 44, 96, 255)); d.text((22, 14), "ROZKŁAD JAZDY", font=f1, fill=(255, 255, 255, 255))
    for i in range(18):
        y = 90 + i * 33; d.line([20, y + 28, 492, y + 28], fill=(200, 200, 196, 255), width=2)
        d.text((24, y), "%02d" % (5 + i), font=f2, fill=(20, 20, 22, 255))
        d.text((80, y), "  ".join("%02d" % m for m in (2, 14, 26, 38, 50)[: 3 + (i % 3)]), font=f2, fill=(60, 60, 64, 255))
    img.save(out / "rozklad.png")


def banery(out):
    """Banery nad podcieniem marketu: reklamy BRAXHORN MARKET (bez prawdziwych marek, ZASADY 7.4)."""
    teksty = [("ŚWIEŻE CODZIENNIE", "pieczywo · warzywa · mięso"), ("NISKIE CENY", "każdego dnia"),
              ("ZAKUPY Z DOSTAWĄ", "zamów online — dowieziemy"), ("PARKING DLA KLIENTÓW", "pierwsze 2 h gratis")]
    f1 = ImageFont.truetype(FONT_B, 92); f2 = ImageFont.truetype(FONT_B, 40); f3 = ImageFont.truetype(FONT_B, 34)
    for k, (a, b) in enumerate(teksty):
        img = Image.new("RGBA", (1024, 286), (24, 64, 150, 255)); d = ImageDraw.Draw(img)
        d.rectangle((0, 226, 1024, 286), fill=(236, 236, 232, 255))
        d.text((40, 30), a, font=f1, fill=(255, 255, 255, 255)); d.text((44, 140), b, font=f2, fill=(255, 168, 40, 255))
        d.text((40, 236), "BRAXHORN MARKET", font=f3, fill=(24, 64, 150, 255))
        img.save(out / ("baner_%d.png" % (k + 1)))


def banery_front(out):
    """25.11 20:29 (właściciel: „zadbałeś o wszystkie szczegóły?”; zdjęcia m02 10.2025, m21, m25): banery w pasie nad
    parterem frontu marketu, jeden na przęsło, od wschodu: ALKOHOLE I TYTOŃ / Whisky & Tobacco (ciemny), jasny ze zdjęciem
    (bez czytelnego napisu — sam obraz), ZAKUPY Z DOWOZEM, ZDROWA ŻYWNOŚĆ | KUCHNIE ŚWIATA, WSZYSTKO I BLISKO z listą.
    Hasła jak na zdjęciach, bez nazwy sieci i logo (ZASADY 7.4); pod banerem biały pas. Proporcja 2:1 (pole 3,7 × 1,85 m)."""
    W, H = 1024, 512
    def fit(d, txt, s, maxw):
        f = ImageFont.truetype(FONT_B, s)
        while d.textlength(txt, font=f) > maxw: f = ImageFont.truetype(FONT_B, f.size - 3)
        return f
    def pas(d):
        d.rectangle((0, H - 70, W, H), fill=(246, 246, 244, 255)); d.rectangle((0, H - 72, W, H - 66), fill=(24, 70, 160, 255))
    BIA, NIE, POM = (255, 255, 255, 255), (24, 70, 160, 255), (246, 140, 30, 255)
    # 1 — ciemny: alkohole
    img = Image.new("RGBA", (W, H), (22, 24, 30, 255)); d = ImageDraw.Draw(img)
    f = fit(d, "ALKOHOLE I TYTOŃ", 54, 560); d.text((40, 40), "ALKOHOLE I TYTOŃ", font=f, fill=(214, 176, 90, 255))
    f = fit(d, "Whisky & Tobacco", 92, 600); d.text((40, 150), "Whisky & Tobacco", font=f, fill=BIA)
    for k, (x, h) in enumerate(((700, 250), (790, 300), (880, 270))):                  # butelki (sylwetki)
        d.rounded_rectangle((x, 400 - h, x + 70, 420), 12, fill=(150 + 20 * k, 92, 30, 255))
        d.rectangle((x + 26, 400 - h - 70, x + 44, 400 - h + 4), fill=(150 + 20 * k, 92, 30, 255))
    pas(d); img.save(out / "baner_f1.png")
    # 2 — jasny: obraz (auto, zieleń), bez napisu
    img = Image.new("RGBA", (W, H), (226, 232, 228, 255)); d = ImageDraw.Draw(img)
    d.rectangle((0, 300, W, H - 70), fill=(120, 168, 96, 255)); d.ellipse((620, 40, 980, 300), fill=(250, 250, 246, 255))
    d.rounded_rectangle((180, 230, 640, 340), 40, fill=(200, 30, 36, 255)); d.rounded_rectangle((280, 170, 540, 260), 30, fill=(200, 30, 36, 255))
    d.rectangle((310, 185, 520, 245), fill=(150, 190, 220, 255))
    for x in (250, 560): d.ellipse((x - 45, 300, x + 45, 390), fill=(30, 30, 32, 255))
    pas(d); img.save(out / "baner_f2.png")
    # 3 — biały: zakupy z dowozem
    img = Image.new("RGBA", (W, H), (244, 244, 240, 255)); d = ImageDraw.Draw(img)
    d.rectangle((0, 0, 330, H - 70), fill=(24, 70, 160, 255)); d.ellipse((60, 90, 270, 300), fill=(246, 210, 180, 255))
    d.rectangle((90, 300, 240, H - 70), fill=(246, 140, 30, 255))
    f = fit(d, "ZAKUPY", 96, 640); d.text((370, 60), "ZAKUPY", font=f, fill=NIE)
    f = fit(d, "Z DOWOZEM", 96, 640); d.text((370, 170), "Z DOWOZEM", font=f, fill=NIE)
    d.rounded_rectangle((370, 300, 960, 380), 18, fill=POM)
    pas(d); img.save(out / "baner_f3.png")
    # 4 — niebieski, dwa pola: zdrowa żywność | kuchnie świata
    img = Image.new("RGBA", (W, H), (24, 70, 160, 255)); d = ImageDraw.Draw(img)
    d.line((W // 2, 30, W // 2, H - 100), fill=BIA, width=6)
    for x0, (a, b) in ((30, ("ZDROWA", "ŻYWNOŚĆ")), (W // 2 + 30, ("KUCHNIE", "ŚWIATA"))):
        f = fit(d, b, 64, 440); d.text((x0, 30), a, font=f, fill=BIA); d.text((x0, 100), b, font=f, fill=BIA)
        for k, kol in enumerate(((60, 170, 70), (236, 80, 40), (250, 200, 40), (150, 90, 50))):
            d.ellipse((x0 + k * 112, 250, x0 + k * 112 + 100, 350), fill=kol + (255,))
    pas(d); img.save(out / "baner_f4.png")
    # 5 — niebieski: wszystko i blisko + lista (pomarańczowe znaczniki, linie tekstu)
    img = Image.new("RGBA", (W, H), (24, 70, 160, 255)); d = ImageDraw.Draw(img)
    f = fit(d, "WSZYSTKO", 96, 520); d.text((36, 70), "WSZYSTKO", font=f, fill=BIA)
    f = fit(d, "I BLISKO", 96, 520); d.text((36, 190), "I BLISKO", font=f, fill=BIA)
    for k in range(6):
        y = 40 + k * 66; d.rectangle((610, y, 650, y + 40), fill=POM); d.rectangle((670, y + 12, 670 + (220 if k % 2 else 280), y + 28), fill=(220, 228, 240, 255))
    pas(d); img.save(out / "baner_f5.png")


def plakaty(out):
    """Małe plakaty promocyjne w oklejonych witrynach parteru marketu (m21/m25): czerwony, pomarańczowy, żółty."""
    W, H = 512, 720
    for k, (tlo, a, b, kol) in enumerate((((214, 40, 36), "PROMOCJA", "-30%", (255, 255, 255)), ((240, 120, 30), "NOWOŚĆ", "TANIEJ", (255, 255, 255)),
                                          ((250, 200, 40), "OKAZJA", "2 + 1", (200, 30, 30)))):
        img = Image.new("RGBA", (W, H), tlo + (255,)); d = ImageDraw.Draw(img)
        d.rectangle((24, 24, W - 24, H - 24), outline=(255, 255, 255, 255), width=8)
        for txt, y, s in ((a, 80, 92), (b, 300, 170)):
            f = ImageFont.truetype(FONT_B, s)
            while d.textlength(txt, font=f) > W - 80: f = ImageFont.truetype(FONT_B, f.size - 4)
            d.text(((W - d.textlength(txt, font=f)) / 2, y), txt, font=f, fill=kol + (255,))
        img.save(out / ("plakat_%d.png" % (k + 1)))



def plakaty_klub(out):
    """2.12 23:10: gablota z plakatami koncertów na fazie Kręta 3 od M2 (IMG_3238) i potykacz pubu przy furtce ogródka
    (IMG_3221–3222) — ogólne plakaty bez prawdziwych nazw (wcześniej omyłkowo plakaty klubu kickboxingu z Skłodowskiej)."""
    W, H = 1024, 640
    img = Image.new("RGBA", (W, H), (30, 30, 32, 255)); d = ImageDraw.Draw(img)
    for k, (tlo, a, b, c, kol) in enumerate((((236, 232, 220), "JAZZ", "CZWARTEK", "20:00", (24, 24, 26)),
                                             ((24, 24, 28), "LIVE", "BLUES NIGHT", "PIĄTEK", (236, 196, 60)),
                                             ((176, 36, 34), "KONCERT", "SOBOTA", "WSTĘP WOLNY", (250, 246, 236)))):
        x0 = 24 + k * 330; d.rectangle((x0, 28, x0 + 306, H - 28), fill=tlo + (255,))
        for txt, y, sz in ((a, 70, 96), (b, 300, 54), (c, 420, 44)):
            f = ImageFont.truetype(FONT_B, sz)
            while d.textlength(txt, font=f) > 270: f = ImageFont.truetype(FONT_B, f.size - 2)
            d.text((x0 + 153 - d.textlength(txt, font=f) / 2, y), txt, font=f, fill=kol + (255,))
        d.line((x0 + 40, 250, x0 + 266, 250), fill=kol + (255,), width=6)
    img.save(out / "kr_plakaty.png")
    W, H = 512, 768
    img = Image.new("RGBA", (W, H), (22, 22, 24, 255)); d = ImageDraw.Draw(img)
    d.rectangle((14, 14, W - 14, H - 14), outline=(150, 60, 40, 255), width=14)
    for txt, y, sz, kol in (("SPORT", 80, 110, (250, 246, 236)), ("NA ŻYWO", 230, 80, (236, 196, 60)),
                            ("PIZZA", 420, 96, (250, 246, 236)), ("PIWO", 560, 96, (236, 196, 60))):
        f = ImageFont.truetype(FONT_B, sz)
        while d.textlength(txt, font=f) > W - 80: f = ImageFont.truetype(FONT_B, f.size - 4)
        d.text(((W - d.textlength(txt, font=f)) / 2, y), txt, font=f, fill=kol + (255,))
    img.save(out / "kub_potykacz.png")

def numer_i_znak(out):
    """Numer budynku „26” przy wejściu marketu (m21: biała tabliczka, granatowe cyfry) i znak D-18 „parking” (biała litera P)."""
    for plik, txt, tlo, kol in (("numer_26.png", "26", (244, 244, 240), (20, 40, 110)), ("znak_p.png", "P", (0, 88, 168), (255, 255, 255))):
        img = Image.new("RGBA", (256, 256), tlo + (255,)); d = ImageDraw.Draw(img)
        d.rounded_rectangle((8, 8, 248, 248), 14, outline=kol + (255,), width=8)
        f = ImageFont.truetype(FONT_B, 190 if txt == "P" else 150)
        d.text(((256 - d.textlength(txt, font=f)) / 2, (256 - f.size) / 2 - 18), txt, font=f, fill=kol + (255,))
        img.save(out / plik)


def tabliczka_40(out):
    """Tabliczka adresowa bloku 40 (o15: niebieska, u góry „WSPÓLNOTA MIESZKANIOWA”, duże białe „40”, pod spodem ulica)."""
    W, H = 256, 330; NIEB, BIA = (24, 60, 150, 255), (255, 255, 255, 255)
    img = Image.new("RGBA", (W, H), NIEB); d = ImageDraw.Draw(img)
    d.rectangle((6, 6, W - 7, H - 7), outline=BIA, width=4)
    f1 = ImageFont.truetype(FONT_B, 21); f2 = ImageFont.truetype(FONT_B, 150)
    for y, txt in ((24, "WSPÓLNOTA"), (48, "MIESZKANIOWA")): d.text(((W - d.textlength(txt, font=f1)) / 2, y), txt, font=f1, fill=BIA)
    d.text(((W - d.textlength("40", font=f2)) / 2, 78), "40", font=f2, fill=BIA)
    for y, txt in ((262, "M. SKŁODOWSKIEJ"), (286, "-CURIE")): d.text(((W - d.textlength(txt, font=f1)) / 2, y), txt, font=f1, fill=BIA)
    img.save(out / "b40_tabliczka.png")


def przeszklenie_market(out):
    """Przeszklenie nad wejściem marketu (m21 w powiększeniu): białe poziome lamele na szkle, 4 pola między słupkami,
    w środku okno bez lameli; pas przy wieży: 3 kolumny małych kwater w białych ramach. W teksturze (mipmapy), nie
    z geometrii — cienkie pasy z brył migoczą z daleka (ZASADA migotanie pasów i cienkich linii)."""
    BIA = (240, 240, 237, 255); SZK = (150, 176, 200, 255); SZK2 = (166, 190, 212, 255)
    W, H = 512, 1024; img = Image.new("RGBA", (W, H), SZK); d = ImageDraw.Draw(img)
    n = 26; p_ = H / n
    for k in range(n): d.rectangle((0, int(k * p_), W, int(k * p_ + p_ * .62)), fill=BIA)   # lamele (m25: jasne, gęste)
    d.rectangle((int(W * .30), int(H * .40), int(W * .74), int(H * .62)), fill=SZK2)           # okno bez lameli
    d.rectangle((int(W * .30), int(H * .40), int(W * .74), int(H * .62)), outline=BIA, width=10)
    d.line((int(W * .52), int(H * .40), int(W * .52), int(H * .62)), fill=BIA, width=10); d.line((int(W * .30), int(H * .51), int(W * .74), int(H * .51)), fill=BIA, width=8)
    for k in range(1, 4): d.rectangle((int(k * W / 4) - 6, 0, int(k * W / 4) + 6, H), fill=BIA)
    img.save(out / "market_lamele.png")
    W, H = 256, 2048; img = Image.new("RGBA", (W, H), SZK); d = ImageDraw.Draw(img)
    for y in range(0, H, 2): d.line((0, y, W, y), fill=(150 - y // 60, 176 - y // 70, 200, 255))      # niebo w szkle: jaśniej u góry
    for k in range(1, 3): d.rectangle((int(k * W / 3) - 11, 0, int(k * W / 3) + 11, H), fill=BIA)
    for k in range(1, 20): d.rectangle((0, int(k * H / 20) - 9, W, int(k * H / 20) + 9), fill=BIA)
    img.save(out / "market_pas_szkla.png")


def budki_fronty(out):
    """Fronty budek przy Skłodowskiej w teksturach (IMG_2192/2193, 10.2025): dwa moduły pawilonu z burgerami (pasy z czarnymi
    paskami, okrągła odznaka, okno w czarnej ramie z żółtymi skosami), przeszklony front drewnianej kawiarni (czarne
    szprosy, drzwi pośrodku, ciepłe wnętrze) i białe litery jej okrągłego logo. Bez nazw firm (ZASADY 7.4)."""
    ZOL = (236, 222, 120, 255); CZ = (22, 22, 24, 255); BIA = (250, 250, 246, 255)
    def paski(d, x0, x1, y0, y1, krok=30, sz=11):
        for x in range(int(x0), int(x1), krok): d.rectangle((x, y0, x + sz, y1), fill=CZ)
    def odznaka(d, cx, cy, r, txt):
        d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=CZ); d.ellipse((cx - r + 8, cy - r + 8, cx + r - 8, cy + r - 8), outline=BIA, width=4)
        f = ImageFont.truetype(FONT_B, int(r * .42))
        while d.textlength(txt, font=f) > r * 1.6: f = ImageFont.truetype(FONT_B, f.size - 2)
        d.rectangle((cx - r * .9, cy - f.size * .62, cx + r * .9, cy + f.size * .62), fill=CZ)
        d.text((cx - d.textlength(txt, font=f) / 2, cy - f.size * .6), txt, font=f, fill=BIA)
    W, H = 492, 512; img = Image.new("RGBA", (W, H), ZOL); d = ImageDraw.Draw(img)            # moduł wschodni
    paski(d, 14, W - 10, 14, 120); paski(d, 14, W - 10, H - 96, H - 20)
    odznaka(d, W // 2, 262, 118, "BURGER"); d.rectangle((W - 4, 0, W, H), fill=CZ)
    img.save(out / "burger_e.png")
    W, H = 614, 512; img = Image.new("RGBA", (W, H), ZOL); d = ImageDraw.Draw(img)            # moduł zachodni
    paski(d, 14, 250, 14, 110); odznaka(d, 330, 70, 60, "BURGER"); paski(d, 420, W - 10, H - 96, H - 20)
    d.rectangle((40, 160, W - 40, 400), fill=CZ); d.rectangle((54, 174, W - 54, 386), fill=(58, 56, 52, 255))
    d.line((54, 386, 300, 174), fill=(236, 200, 60, 255), width=10); d.line((54, 174, 300, 386), fill=(236, 200, 60, 255), width=10)
    d.rectangle((304, 174, 312, 386), fill=CZ)
    f = ImageFont.truetype(FONT_B, 26); d.text((44, 420), "BURGERY · FRYTKI", font=f, fill=CZ)
    img.save(out / "burger_w.png")
    W, H = 1136, 512; img = Image.new("RGBA", (W, H), (60, 44, 28, 255)); d = ImageDraw.Draw(img)   # front kawiarni
    for x in range(0, W, 4):                                                                  # ciepłe wnętrze: jaśniej u góry (lampy)
        d.line((x, 0, x, H), fill=(196 + (x * 7) % 40, 142 + (x * 5) % 30, 78, 255))
    d.rectangle((0, int(H * .62), W, H), fill=(120, 84, 50, 255))
    kol = 7; kw = W / kol
    for k in range(kol + 1): d.rectangle((int(k * kw) - 7, 0, int(k * kw) + 7, H), fill=CZ)
    for k in range(kol):
        if k == 3:
            d.rectangle((int(k * kw) + 7, 0, int((k + 1) * kw) - 7, H), fill=(150, 108, 62, 255)); d.rectangle((int(k * kw) + 7, 0, int((k + 1) * kw) - 7, 70), fill=CZ)
            d.rectangle((int((k + 1) * kw) - 40, int(H * .45), int((k + 1) * kw) - 30, int(H * .62)), fill=(200, 200, 196, 255)); continue
        for y in (H / 3, 2 * H / 3): d.rectangle((int(k * kw), int(y) - 5, int((k + 1) * kw), int(y) + 5), fill=CZ)
    d.rectangle((0, 0, W, 9), fill=CZ); d.rectangle((0, H - 12, W, H), fill=CZ)
    img.save(out / "cito_front.png")
    W, H = 480, 160; img = Image.new("RGBA", (W, H), (255, 255, 255, 0)); d = ImageDraw.Draw(img)
    f = ImageFont.truetype(FONT_B, 130); d.text(((W - d.textlength("KAWA", font=f)) / 2, 2), "KAWA", font=f, fill=(255, 255, 255, 255))
    img.save(out / "litery_kawa.png")


def plot_prety(out, px=256):
    """Płot panelowy z prętów (szpital, IMG_1673): pręty pionowe 2 cm co 12 cm, kafel 1 x 1 m, przezroczyste tło."""
    a = np.zeros((px, px), np.uint8)
    for k in range(8):
        x = int((k * .125 + .05) * px); a[:, x:x + max(2, int(.02 * px))] = 255
    rgba = np.zeros((px, px, 4), np.uint8); rgba[..., :3] = (255, 255, 255); rgba[..., 3] = a
    Image.fromarray(rgba, "RGBA").save(out)


def zywoplot_galazki(dst):
    """Karty żywopłotu: atlas gałązek drzewo_klaster/galazki.png (repo, Poly Haven CC0 — liście island_tree/jacaranda)
    przemalowany jak shader koron (OsiedleLiscie: luminancja / średnia × zieleń) na ciemniejszą zieleń strzyżonego ligustru."""
    import numpy as np
    src = Path(__file__).resolve().parents[3] / "unity-city/Assets/Source/Claude/Osiedle/models/drzewo_klaster/galazki.png"
    a = np.asarray(Image.open(src).convert("RGBA"), float) / 255
    lin = a[..., :3] ** 2.2; lum = lin @ np.array([.2126, .7152, .0722])
    L = np.array([.26, .44, .13]) ** 2.2
    o = np.clip(.85 * L[None, None, :] * (lum / .014248)[..., None] + .15 * lin, 0, 1) ** (1 / 2.2)
    Image.fromarray((np.dstack([o, a[..., 3:]]) * 255).astype(np.uint8), "RGBA").save(dst)


def zywoplot(liscie_rgba, out_lisc, out_brzeg, px=1024, seed=7):
    """Liście żywopłotu złożone z prawdziwego skanu liści (Poly Haven shrub_02, CC0 — atlas z park_shrub.glb biblioteki
    właściciela): ok. 2600 listków 4–7 cm, losowy obrót, trzy warstwy z cieniowaniem w głąb. Kafel 1 x 1 m.
    out_lisc — nieprzezroczysty (rdzeń), out_brzeg — wycinany (zewnętrzna warstwa, nierówna sylwetka)."""
    R = random.Random(seed)
    atl = Image.open(liscie_rgba).convert("RGBA")
    W = atl.width
    # pojedyncze liście z atlasu: spójne obszary alfy w prawej części (lewa to kora)
    import cv2
    al = np.array(atl)[..., 3]; al[:, :int(W * .2)] = 0
    n, lab, st, _ = cv2.connectedComponentsWithStats((al > 128).astype(np.uint8))
    liscie = []
    for i in range(1, n):
        x, y, w, h, area = st[i]
        if area < 2000: continue
        liscie.append(atl.crop((x, y, x + w, y + h)))
    def warstwa(gestosc, jasn, rozm):
        im = Image.new("RGBA", (px, px), (0, 0, 0, 0))
        for _ in range(gestosc):
            l = R.choice(liscie); dl = int(px * R.uniform(*rozm))
            l = l.resize((max(2, int(dl * l.width / l.height * 2.3)), dl), Image.LANCZOS).rotate(R.uniform(0, 360), expand=True, resample=Image.BICUBIC)   # owalne jak ligustr
            arr = np.array(l).astype(np.float32); arr[..., :3] *= jasn * R.uniform(.85, 1.1); arr[..., 0] *= .82; arr[..., 1] *= 1.22; arr[..., 2] *= .7
            l = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
            x, y = R.randrange(px), R.randrange(px)
            for dx in (0, -px):        # zawijanie kafla
                for dy in (0, -px):
                    im.alpha_composite(l, (x + dx, y + dy)) if 0 <= x + dx < px and 0 <= y + dy < px else im.paste(l, (x + dx, y + dy), l)
        return im
    tlo = Image.new("RGBA", (px, px), (28, 40, 20, 255))
    for g, j in ((1400, .45, ), (1100, .7), (900, 1.0)) if False else ((1400, .45), (1100, .7), (900, 1.0)):
        tlo.alpha_composite(warstwa(g, j, (.04, .07)))
    tlo.convert("RGB").save(out_lisc)
    warstwa(1300, 1.0, (.05, .08)).save(out_brzeg)


def balustrada_prety(out, px=256):
    a = np.zeros((px, px), np.uint8)
    for k in range(9):
        x = int((k * .111 + .03) * px); a[:, x:x + max(2, int(.016 * px))] = 255
    rgba = np.zeros((px, px, 4), np.uint8); rgba[..., :3] = (58, 60, 62); rgba[..., 3] = a
    Image.fromarray(rgba, "RGBA").save(out)


def balustrada_kuta(out, px=512):
    """Balustrada nabrzeży Brdy i mostów (zdjęcia m14, m34–m36): czarne żeliwo — pochwyt, dwa rygle, pręty co 12 cm,
    pas kół między ryglami u góry. Kafel 1 × 1 m (v = 0 na dole), przezroczyste tło."""
    from PIL import ImageDraw
    im = Image.new("L", (px, px), 0); d = ImageDraw.Draw(im); m = px / 1.0
    Y = lambda v: int((1 - v) * px)                               # v w metrach od dołu
    for (v0, v1) in ((.96, 1.0), (.78, .81), (.05, .09)):          # pochwyt, rygiel górny, rygiel dolny
        d.rectangle([0, Y(v1), px, Y(v0)], fill=255)
    for k in range(9):                                            # pręty co ~0,111 m (9 na metr — kafel bez szwu)
        x = (k + .5) / 9 * px; w = .016 * m
        d.rectangle([x - w / 2, Y(.78), x + w / 2, Y(.09)], fill=255)
    for k in range(9):                                            # koła między ryglami
        x = (k + .5) / 9 * px; r = .07 * m; yc = Y(.87)
        d.ellipse([x - r, yc - r, x + r, yc + r], outline=255, width=max(2, int(.012 * m)))
    rgba = np.zeros((px, px, 4), np.uint8); rgba[..., :3] = (34, 36, 36); rgba[..., 3] = np.asarray(im)
    Image.fromarray(rgba, "RGBA").save(out)


def balustrada_most(out, px=512):
    """Balustrada mostu Staromiejskiego (zdjęcia m37–m38): czarne żeliwo — pochwyt, rygle, rząd trójkątów (zygzak) z kołami
    w środku, nad nim pas łuczków. Kafel 1 × 1 m (v = 0 na dole), przezroczyste tło."""
    from PIL import ImageDraw
    im = Image.new("L", (px, px), 0); d = ImageDraw.Draw(im); m = px
    Y = lambda v: int((1 - v) * px); X = lambda u: int(u * px); grub = max(3, int(.018 * m))
    for (v0, v1) in ((.96, 1.0), (.76, .80), (.07, .11)):
        d.rectangle([0, Y(v1), px, Y(v0)], fill=255)
    for k in range(4):                                            # zygzak: 4 trójkąty na metr
        u0 = k * .25; d.line([X(u0), Y(.11), X(u0 + .125), Y(.76)], fill=255, width=grub); d.line([X(u0 + .125), Y(.76), X(u0 + .25), Y(.11)], fill=255, width=grub)
        r = .042; uc = u0 + .125; vc = .33
        d.ellipse([X(uc - r), Y(vc + r), X(uc + r), Y(vc - r)], outline=255, width=grub)
    for k in range(8):                                            # łuczki między ryglami u góry
        u0 = k * .125; d.arc([X(u0), Y(.80 + .11), X(u0 + .125), Y(.80 - .05)], 180, 360, fill=255, width=grub)
    rgba = np.zeros((px, px, 4), np.uint8); rgba[..., :3] = (30, 32, 32); rgba[..., 3] = np.asarray(im)
    Image.fromarray(rgba, "RGBA").save(out)


def napis_sor(out, W=1536, H=652):
    """Panel frontu SOR (o114, o46; właściciel 25.11 15:44: „tak jak jest oryginalnie”): szare płyty 8 × 5 z fugami,
    biały napis w trzech wierszach jak na budynku. 30.11: obraz pełny (płyty, fugi i napis), nie sam napis."""
    PAN = (116, 120, 126, 255); FUGA = (92, 96, 102, 255); BIA = (246, 247, 248, 255)
    im = Image.new("RGBA", (W, H), PAN); d = ImageDraw.Draw(im)
    for k in range(1, 8): d.line((int(W * k / 8), 0, int(W * k / 8), H), fill=FUGA, width=3)
    for k in range(1, 5): d.line((0, int(H * k / 5), W, int(H * k / 5)), fill=FUGA, width=3)
    REG = "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf"
    for txt, y, frac in (("SZPITAL  UNIWERSYTECKI Nr1", .235, .51), ("im. dr. A. Jurasza", .385, .25), ("SZPITALNY  ODDZIAŁ  RATUNKOWY", .615, .52)):
        size = 200
        while size > 10:
            f = ImageFont.truetype(REG, size)
            if d.textlength(txt, font=f) <= W * frac: break
            size -= 2
        d.text(((W - d.textlength(txt, font=f)) / 2, int(H * y)), txt, font=f, fill=BIA)
    im.convert("RGB").save(out)


def sor_litery(out, W=2048, H=648):
    """Litery na panelu SOR (o114): biały napis w trzech wierszach na przezroczystym tle — karta 3 cm przed płytami."""
    im = Image.new("RGBA", (W, H), (246, 247, 248, 0)); d = ImageDraw.Draw(im)
    REG = "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf"
    for txt, y, frac in (("SZPITAL  UNIWERSYTECKI Nr1", .235, .51), ("im. dr. A. Jurasza", .385, .25), ("SZPITALNY  ODDZIAŁ  RATUNKOWY", .615, .52)):
        size = 260
        while size > 10:
            f = ImageFont.truetype(REG, size)
            if d.textlength(txt, font=f) <= W * frac: break
            size -= 2
        d.text(((W - d.textlength(txt, font=f)) / 2, int(H * y)), txt, font=f, fill=(246, 247, 248, 255))
    im.save(out / "sor_litery.png")


def sor_szklo(out):
    """Przeszklenie wejścia SOR pod daszkiem (o114: ciemne szkło w siatce słupków, 2 rzędy, drzwi w osi) i pionowe pasy
    szkła po bokach panelu (o114: tafle przedzielone białymi poprzeczkami). W teksturze — cienkie słupki z brył migoczą."""
    W, H = 2048, 384; SZK = (46, 56, 64, 255); SZK2 = (62, 76, 88, 255); RAM = (170, 176, 180, 255)
    im = Image.new("RGBA", (W, H), SZK); d = ImageDraw.Draw(im); n = 16
    for k in range(n):
        if k % 3 == 1: d.rectangle((int(W * k / n), 0, int(W * (k + 1) / n), H), fill=SZK2)
    d.rectangle((int(W * 7 / n), int(H * .28), int(W * 9 / n), H), fill=(74, 92, 106, 255))            # drzwi rozsuwane w osi
    d.line((W // 2, int(H * .28), W // 2, H), fill=RAM, width=6)
    for k in range(n + 1): d.rectangle((int(W * k / n) - 5, 0, int(W * k / n) + 5, H), fill=RAM)
    for y in (0, int(H * .28), H - 10): d.rectangle((0, y - 5, W, y + 5), fill=RAM)
    d.rectangle((0, H - 22, W, H), fill=(120, 124, 128, 255))
    im.convert("RGB").save(out / "sor_witryna.png")
    W, H = 128, 1024; im = Image.new("RGBA", (W, H), (150, 176, 200, 255)); d = ImageDraw.Draw(im); n = 9
    for k in range(n):
        y = int(H * k / n); d.rectangle((0, y, W, y + int(H / n * .34)), fill=(236, 238, 238, 255))
        d.rectangle((0, y + int(H / n * .34), W, y + int(H / n * .34) + 4), fill=(120, 136, 150, 255))
    for x in (0, W - 10): d.rectangle((x, 0, x + 10, H), fill=(236, 238, 238, 255))
    im.convert("RGB").save(out / "sor_pas_szkla.png")


def sklodowskiej_16_24(out):
    """30.11 — pierzeja Skłodowskiej 14–24 (sklodowskiej_16_24.py; o147–o152): baner i szyld szkółki kickboxingu GOLDEN DRAGON
    (decyzja właściciela: w miejscu „Centrum Sportu Grabarek”; sam napis — logo dojdzie z pliku właściciela), plakaty w oknie
    aneksu, tablica BAR ze strzałką, kuta krata tarasu i furtka w łuku (wycinane), graffiti na nr 24 (wycinane), skrzynki
    warzywniaka. Wszystko rysowane skryptem, bez zdjęć Google i bez cudzych znaków."""
    from PIL import ImageDraw
    ZL, ZL2, BIA, CZ = (224, 178, 62, 255), (255, 222, 120, 255), (244, 244, 240, 255), (14, 14, 16, 255)

    def fit(d, txt, s, maxw):
        f = ImageFont.truetype(FONT_B, s)
        while d.textlength(txt, font=f) > maxw: f = ImageFont.truetype(FONT_B, f.size - 3)
        return f

    def srodek(d, W, y, txt, f, kol, obrys=None):
        w = d.textlength(txt, font=f)
        if obrys: d.text(((W - w) / 2, y), txt, font=f, fill=kol, stroke_width=obrys[0], stroke_fill=obrys[1])
        else: d.text(((W - w) / 2, y), txt, font=f, fill=kol)
    # baner na wschodniej ścianie aneksu: 4,85 × 2,9 m
    W, H = 1672, 1000
    img = Image.new("RGBA", (W, H), CZ); d = ImageDraw.Draw(img)
    for k in range(0, H, 4):                                                  # ciemne tło z delikatnym przejściem
        c = int(14 + 22 * (1 - abs(k / H - .45) * 2) ** 2); d.rectangle([0, k, W, k + 4], fill=(c, c - 2 if c > 16 else c, c - 6 if c > 20 else c, 255))
    d.rectangle([22, 22, W - 22, H - 22], outline=ZL, width=8); d.rectangle([40, 40, W - 40, H - 40], outline=(120, 92, 30, 255), width=3)
    f = fit(d, "GOLDEN DRAGON", 210, W - 170); srodek(d, W, 150, "GOLDEN DRAGON", f, ZL, (4, (90, 66, 14, 255)))
    d.rectangle([W * .16, 420, W * .84, 428], fill=ZL)
    f = fit(d, "SZKÓŁKA KICKBOXINGU", 120, W - 220); srodek(d, W, 462, "SZKÓŁKA KICKBOXINGU", f, BIA)
    f = fit(d, "TRENINGI DLA DZIECI, MŁODZIEŻY I DOROSŁYCH", 60, W - 200); srodek(d, W, 640, "TRENINGI DLA DZIECI, MŁODZIEŻY I DOROSŁYCH", f, ZL2)
    d.rectangle([0, H - 190, W, H - 60], fill=(120, 20, 18, 255))
    f = fit(d, "ZAPISY NA MIEJSCU  ·  WEJŚCIE OD ULICY", 66, W - 180); srodek(d, W, H - 164, "ZAPISY NA MIEJSCU  ·  WEJŚCIE OD ULICY", f, BIA)
    img.save(out / "gd_baner.png")
    # szyld nad furtką (o147: tablica ~1,5 × 0,8 m, trzy rzędy napisów)
    W, H = 1050, 560
    img = Image.new("RGBA", (W, H), CZ); d = ImageDraw.Draw(img)
    d.rectangle([10, 10, W - 10, H - 10], outline=ZL, width=6)
    f = fit(d, "SZKÓŁKA KICKBOXINGU", 70, W - 120); srodek(d, W, 44, "SZKÓŁKA KICKBOXINGU", f, BIA)
    f = fit(d, "GOLDEN DRAGON", 170, W - 80); srodek(d, W, 150, "GOLDEN DRAGON", f, ZL, (3, (90, 66, 14, 255)))
    d.rectangle([W * .1, 356, W * .9, 362], fill=ZL)
    f = fit(d, "TRENINGI  ·  ZAPISY", 78, W - 160); srodek(d, W, 400, "TRENINGI  ·  ZAPISY", f, ZL2)
    img.save(out / "gd_szyld.png")
    # ---- wnętrze sali (30.11 17:36, golden_dragon.py): mural w tylnej ścianie, grafik, lada, napis nad portalem do sali worków ----
    # mural: w grze plik właściciela z paczki szyfrowanej; ten jawny (ten sam format) to zastępstwo, gdy paczki nie ma — malowany
    # w ścianie (golden_dragon.mural_w_scianie, kadr MURAL_PIKS), bez ramy (18:52: „mural to jest mural, nie plakat”)
    W, H = 1672, 941; img = Image.new("RGBA", (W, H), (16, 16, 18, 255)); d = ImageDraw.Draw(img)
    for k in range(-H, W, 46): d.line([(k, H), (k + H, 0)], fill=(26, 26, 30, 255), width=10)             # ukośne pasy w tle
    f = fit(d, "GOLDEN DRAGON", 300, W - 220); srodek(d, W, 250, "GOLDEN DRAGON", f, ZL, (5, (90, 66, 14, 255)))
    d.rectangle([W * .2, 520, W * .8, 528], fill=ZL)
    f = fit(d, "SZKÓŁKA KICKBOXINGU", 120, W - 500); srodek(d, W, 570, "SZKÓŁKA KICKBOXINGU", f, BIA)
    img.save(out / "gd_mural.png")
    import golden_dragon as _gd                                                                              # tabliczki nad drzwiami (atlas, wiersz = napis)
    nt = len(_gd.TABLICZKI); W, H = 900, 200 * nt; img = Image.new("RGBA", (W, H), (16, 16, 18, 255)); d = ImageDraw.Draw(img)
    for k, txt in enumerate(_gd.TABLICZKI):
        d.rectangle([8, k * 200 + 8, W - 8, k * 200 + 192], outline=ZL, width=5)
        f = fit(d, txt, 110, W - 90); w_ = d.textlength(txt, font=f); d.text(((W - w_) / 2, k * 200 + (200 - f.size) / 2 - 10), txt, font=f, fill=ZL)
    img.save(out / "gd_tabliczki.png")
    W, H = 2048, 242; img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)              # nad lustrami 7,2 × 0,85 m
    f = fit(d, "KICKBOXING  ·  BOKS  ·  MUAY THAI", 170, W - 60); srodek(d, W, 36, "KICKBOXING  ·  BOKS  ·  MUAY THAI", f, (24, 24, 26, 255))
    d.rectangle([40, 222, W - 40, 232], fill=ZL); img.save(out / "gd_napis_tyl.png")
    W, H = 1400, 433; img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)              # aneks 4,2 × 1,3 m
    f = fit(d, "DYSCYPLINA", 190, W - 80); srodek(d, W, 10, "DYSCYPLINA", f, (24, 24, 26, 255))
    f = fit(d, "SZACUNEK  ·  SIŁA", 150, W - 80); srodek(d, W, 220, "SZACUNEK  ·  SIŁA", f, (176, 132, 40, 255))
    img.save(out / "gd_napis_aneks.png")
    W, H = 1024, 555; img = Image.new("RGBA", (W, H), (16, 16, 18, 255)); d = ImageDraw.Draw(img)         # grafik 2,4 × 1,3 m
    f = fit(d, "GRAFIK TRENINGÓW", 84, W - 80); srodek(d, W, 22, "GRAFIK TRENINGÓW", f, ZL); d.rectangle([40, 122, W - 40, 126], fill=ZL)
    f1 = ImageFont.truetype(FONT_B, 46); y = 146
    for (a_, b_) in (("PONIEDZIAŁEK – PIĄTEK", ""), ("DZIECI 7–12 LAT", "17:00"), ("MŁODZIEŻ", "18:30"), ("DOROŚLI", "20:00"), ("SOBOTA — SPARINGI", "10:00"), ("TRENING INDYWIDUALNY", "ZAPISY")):
        d.text((60, y), a_, font=f1, fill=BIA if b_ else ZL2); d.text((W - 60 - d.textlength(b_, font=f1), y), b_, font=f1, fill=ZL2); y += 66
    img.save(out / "gd_grafik.png")
    W, H = 1024, 431; img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)              # front lady 1,9 × 0,8 m
    d.rectangle([14, 14, W - 14, H - 14], outline=ZL, width=6)
    f = fit(d, "GOLDEN DRAGON", 150, W - 110); srodek(d, W, 84, "GOLDEN DRAGON", f, ZL)
    f = fit(d, "RECEPCJA  ·  ZAPISY", 70, W - 200); srodek(d, W, 260, "RECEPCJA  ·  ZAPISY", f, BIA)
    img.save(out / "gd_lada.png")
    # trzy plakaty w dolnych polach okna aneksu (każde pole ~1,15 × 0,97 m)
    W, H = 1536, 432; img = Image.new("RGBA", (W, H), (236, 236, 232, 255)); d = ImageDraw.Draw(img); w3 = W // 3
    for i, (tlo, a, b, c) in enumerate((((20, 20, 24, 255), "KICKBOXING", "TRENINGI", "PONIEDZIAŁEK – PIĄTEK"),
                                         ((120, 20, 18, 255), "GOLDEN", "DRAGON", "ZAPISY"),
                                         ((20, 20, 24, 255), "GRUPY", "DZIECI · MŁODZIEŻ", "DOROŚLI"))):
        x0 = i * w3; d.rectangle([x0 + 10, 10, x0 + w3 - 10, H - 10], fill=tlo); d.rectangle([x0 + 22, 22, x0 + w3 - 22, H - 22], outline=ZL, width=4)
        for (txt, y, s_, kol) in ((a, 60, 92, ZL), (b, 180, 74, BIA), (c, 300, 52, ZL2)):
            f = fit(d, txt, s_, w3 - 70); w = d.textlength(txt, font=f); d.text((x0 + (w3 - w) / 2, y), txt, font=f, fill=kol)
    img.save(out / "gd_plakaty.png")
    # tablica BAR (o152): biała, czerwony napis, strzałka, „80 metrów”
    W, H = 420, 620; img = Image.new("RGBA", (W, H), (240, 240, 236, 255)); d = ImageDraw.Draw(img); CZE = (196, 34, 30, 255)
    d.rectangle([6, 6, W - 6, H - 6], outline=CZE, width=8)
    f = fit(d, "BAR", 210, W - 70); srodek(d, W, 40, "BAR", f, CZE)
    d.rectangle([70, 330, 270, 362], fill=CZE); d.polygon([(260, 296), (350, 346), (260, 396)], fill=CZE)
    f = fit(d, "80 metrów", 66, W - 80); srodek(d, W, 440, "80 metrów", f, CZE)
    img.save(out / "r14_tablica_bar.png")
    # kuta krata tarasu: przęsło 2,5 × 1,4 m — pręty zakończone grotami pod łukiem, rama
    W, H = 1024, 576; im = Image.new("L", (W, H), 0); d = ImageDraw.Draw(im)
    Y = lambda v: int((1 - v) * H)
    luk = lambda x: .50 + .40 * math.sqrt(max(0.0, 1 - ((x - .5) / .5) ** 2))
    d.rectangle([0, Y(.07), W, Y(.03)], fill=255); d.rectangle([0, 0, 14, H], fill=255); d.rectangle([W - 14, 0, W, H], fill=255)
    pts = [(x * W, Y(luk(x))) for x in np.linspace(0, 1, 80)]
    d.line(pts, fill=255, width=14); d.line([(x, y + 40) for x, y in pts[8:-8]], fill=255, width=7)
    for k in range(21):
        x = (k + .5) / 21; xp = x * W; top = luk(x) + .06
        d.rectangle([xp - 5, Y(top), xp + 5, Y(.05)], fill=255)
        d.polygon([(xp - 13, Y(top)), (xp, Y(top + .075)), (xp + 13, Y(top))], fill=255)
    rgba = np.zeros((H, W, 4), np.uint8); rgba[..., :3] = (30, 30, 32); rgba[..., 3] = np.asarray(im)
    Image.fromarray(rgba, "RGBA").save(out / "r14_krata.png")
    # furtka dwuskrzydłowa w łuku: 1,18 × 2,45 m
    W, H = 512, 1064; im = Image.new("L", (W, H), 0); d = ImageDraw.Draw(im)
    Y = lambda v: int((1 - v) * H)
    luk = lambda x: .80 + .19 * math.sqrt(max(0.0, 1 - ((x - .5) / .5) ** 2))
    pts = [(x * W, Y(luk(x))) for x in np.linspace(0, 1, 80)]
    d.line(pts, fill=255, width=16)
    for xa in (0, W // 2 - 9, W // 2 + 1, W - 14): d.rectangle([xa, Y(.80 if xa in (0, W - 14) else luk(.5)), xa + 13, H], fill=255)
    for v in (.02, .36, .42, .80): d.rectangle([0, Y(v + .012), W, Y(v)], fill=255)
    for k in range(10):
        x = (k + .5) / 10; xp = x * W
        if abs(x - .5) < .04: continue
        d.rectangle([xp - 5, Y(luk(x)), xp + 5, Y(.02)], fill=255)
        d.ellipse([xp - 20, Y(.42) + 2, xp + 20, Y(.36) - 2], outline=255, width=6)
    d.rectangle([W // 2 - 40, Y(.46), W // 2 - 14, Y(.40)], fill=255)                        # zamek
    rgba = np.zeros((H, W, 4), np.uint8); rgba[..., :3] = (30, 30, 32); rgba[..., 3] = np.asarray(im)
    Image.fromarray(rgba, "RGBA").save(out / "r14_furtka.png")
    # graffiti na ścianie nr 24 (o150, o151): czarne litery z białym obrysem, 5,4 × 2,0 m
    W, H = 1728, 640; img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    f = ImageFont.truetype(FONT_B, 560)
    wa = Image.new("RGBA", (W, H), (0, 0, 0, 0)); dw = ImageDraw.Draw(wa)
    dw.text((40, -40), "LMR", font=f, fill=(22, 22, 24, 255), stroke_width=22, stroke_fill=(236, 236, 232, 255))
    wa = wa.transform((W, H), Image.AFFINE, (1, .22, -70, 0, 1, 0), resample=Image.BICUBIC)   # pochylenie liter
    img.alpha_composite(wa); d.line([(60, 600), (1500, 560)], fill=(236, 236, 232, 255), width=18)
    a = np.asarray(img).copy(); a[..., 3] = np.where(a[..., 3] > 110, 255, 0).astype(np.uint8); Image.fromarray(a, "RGBA").save(out / "r14_graffiti.png")
    # skrzynki warzywniaka z góry: trzy rzędy po 9 skrzynek (jabłka, pomarańcze, pomidory, ogórki, cytryny, papryka…)
    W, H = 1440, 480; img = Image.new("RGBA", (W, H), (120, 92, 62, 255)); d = ImageDraw.Draw(img); R = random.Random(24)
    kol = [(196, 40, 34), (236, 140, 36), (214, 52, 40), (60, 130, 50), (238, 208, 60), (120, 170, 60), (150, 60, 110), (226, 180, 70), (190, 60, 44)]
    for r in range(3):
        for c in range(9):
            x0, y0 = c * 160 + 8, r * 160 + 8; kc = kol[(c * 2 + r * 4) % 9]
            d.rectangle([x0, y0, x0 + 144, y0 + 144], fill=(92, 70, 46, 255), outline=(176, 140, 96, 255), width=7)
            for _ in range(30):
                cx, cy = x0 + R.uniform(22, 122), y0 + R.uniform(22, 122); rr = R.uniform(13, 19); j = R.uniform(.82, 1.12)
                d.ellipse([cx - rr, cy - rr, cx + rr, cy + rr], fill=tuple(min(255, int(v * j)) for v in kc) + (255,), outline=tuple(int(v * .6) for v in kc) + (255,))
    img.save(out / "r14_warzywa.png")


def pierzeja_wsch(out):
    """Stary Rynek, pierzeja wschodnia (1.12, IMG_2631–2640): szyldy jak na zdjęciach, nazwy zmienione na prośbę właściciela
    (17:19) — BURGERBUS, ALTOR BANK, ZAFIR KEBAB, KAWA & BAR, CHUPINOS; graffiti na szczycie B6 (niebieski spray, bez napisu)."""
    def napis(plik, W_m, H_m, txt, kol, wys=.78, obrys=None, px_m=220, tlo=None, szer=.94):
        W, H = int(W_m * px_m), int(H_m * px_m)
        img = Image.new("RGBA", (W, H), tlo or (0, 0, 0, 0))
        f = ImageFont.truetype(FONT_B, int(H * wys * 1.2))
        lay = Image.new("RGBA", (int(ImageDraw.Draw(img).textlength(txt, font=f)) + 40, int(H * 1.6)), (0, 0, 0, 0))
        ImageDraw.Draw(lay).text((20, 0), txt, font=f, fill=kol, stroke_width=int(H * .04) if obrys else 0, stroke_fill=obrys)
        lay = lay.crop(lay.getbbox()); sk = min(W * szer / lay.width, H * wys / lay.height)
        lay = lay.resize((max(1, int(lay.width * sk)), max(1, int(lay.height * sk))))
        img.alpha_composite(lay, ((W - lay.width) // 2, (H - lay.height) // 2))
        img.save(out / plik)
    napis("pw_szyld_b1.png", 2.5, .46, "BURGERBUS", (246, 244, 236, 255), wys=.82)
    napis("pw_szyld_b3.png", 2.3, .36, "ALTOR BANK", (96, 96, 100, 255), wys=.8)
    napis("pw_szyld_b4.png", 5.0, .5, "ZAFIR KEBAB", (222, 176, 76, 255), wys=.78, obrys=(120, 80, 30, 255))
    napis("pw_szyld_b6.png", 4.4, .55, "KAWA & BAR", (186, 168, 120, 255), wys=.6)
    napis("pw_szyld_b7.png", 4.7, .55, "Chupinos", (214, 70, 110, 255), wys=.85, obrys=(150, 30, 70, 255), szer=.7)
    W, H = 1160, 1120; img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img); R = random.Random(12)
    for _ in range(7):                                                   # niebieskie pociągnięcia sprayu w górnej części szczytu
        x0, y0 = R.uniform(.25, .6) * W, R.uniform(.12, .5) * H
        pts = [(x0 + R.uniform(-90, 90) + i * R.uniform(18, 40), y0 + math.sin(i * .9 + R.random()) * 70 + i * R.uniform(-8, 22)) for i in range(9)]
        d.line(pts, fill=(84, 150, 206, 235), width=int(R.uniform(26, 44)), joint="curve")
    for _ in range(40):
        x, y, r = R.uniform(.3, .7) * W, R.uniform(.15, .55) * H, R.uniform(4, 12)
        d.ellipse([x - r, y - r, x + r, y + r], fill=(110, 170, 220, 200))
    img.save(out / "pw_szczyt_graffiti.png")


def pierzeja_rosliny(out):
    """Karty roślin do ogródków przed pierzeją wschodnią (IMG_2634–2638): petunie/pelargonie w donicach (różowe, malinowe,
    czerwone na zieleni liści ze skanu galazki.png), bambus w czarnych donicach, trawy ozdobne i drzewko w kwiatach w donicach
    z cortenu. Alfa — wycinanie."""
    import numpy as np
    src = Path(__file__).resolve().parents[3] / "unity-city/Assets/Source/Claude/Osiedle/models/drzewo_klaster/galazki.png"
    atl = Image.open(src).convert("RGBA")
    def liscie(W, H, zielen, gestosc, R, ksztalt=None, skala=(.08, .16)):
        a = np.asarray(atl, float) / 255; lin = a[..., :3] ** 2.2; lum = lin @ np.array([.2126, .7152, .0722])
        L = np.array(zielen) ** 2.2
        o = np.clip(.85 * L[None, None, :] * (lum / .014248)[..., None] + .15 * lin, 0, 1) ** (1 / 2.2)
        kol = Image.fromarray((np.dstack([o, a[..., 3:]]) * 255).astype(np.uint8), "RGBA")
        img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        for _ in range(gestosc):
            x, y = R.uniform(0, 1), R.uniform(0, 1)
            if ksztalt and not ksztalt(x, y): continue
            sk = R.uniform(*skala); w = max(8, int(W * sk)); h = max(8, int(w * kol.height / kol.width))
            k = kol.resize((w, h)).rotate(R.uniform(0, 360), expand=True)
            img.alpha_composite(k, (int(x * W - k.width / 2), int(y * H - k.height / 2)))
        return img
    R = random.Random(31)
    # kwiaty w donicy: kopiec liści + kwiatki (5 płatków) w trzech barwach
    W, H = 1024, 512
    img = liscie(W, H, (.22, .42, .14), 260, R, lambda x, y: y > .25 + .55 * abs(x - .5) ** 2 * 2)
    d = ImageDraw.Draw(img)
    for _ in range(420):
        x, y = R.uniform(.03, .97) * W, R.uniform(.2, .9) * H
        if y < (.22 + .55 * abs(x / W - .5) ** 2 * 2) * H: continue
        kol = R.choice([(226, 70, 150), (240, 110, 180), (200, 30, 90), (214, 40, 60), (250, 150, 200)])
        r = R.uniform(9, 15)
        for k in range(5):
            a_ = k * 2 * math.pi / 5 + R.random()
            d.ellipse([x + math.cos(a_) * r * .7 - r * .55, y + math.sin(a_) * r * .7 - r * .55, x + math.cos(a_) * r * .7 + r * .55, y + math.sin(a_) * r * .7 + r * .55], fill=kol + (255,))
        d.ellipse([x - r * .25, y - r * .25, x + r * .25, y + r * .25], fill=(250, 230, 120, 255))
    img.save(out / "pw_kwiaty.png")
    # bambus: łodygi i wąskie liście
    W, H = 512, 1024; img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for _ in range(26):
        x0 = R.uniform(.15, .85) * W; x1 = x0 + R.uniform(-60, 60); y1 = R.uniform(.02, .2) * H
        d.line([(x0, H), (x1, y1)], fill=(118, 140, 70, 255), width=int(R.uniform(5, 9)))
        for k in range(14):
            f = R.uniform(.05, .95); px, py = x0 + (x1 - x0) * f, H + (y1 - H) * f
            a_ = R.uniform(-2.6, -.5) if R.random() < .5 else R.uniform(-2.6, -.5) + math.pi * 0 - 0
            sgn = R.choice((-1, 1)); Lk = R.uniform(40, 80)
            ex, ey = px + sgn * Lk * math.cos(.5), py - Lk * math.sin(.5) * R.uniform(.2, 1)
            kol = (int(R.uniform(70, 110)), int(R.uniform(120, 160)), int(R.uniform(40, 70)), 255)
            d.polygon([(px, py), ((px + ex) / 2 + sgn * 2, (py + ey) / 2 - 7), (ex, ey), ((px + ex) / 2, (py + ey) / 2 + 6)], fill=kol)
    img.save(out / "pw_bambus.png")
    # trawa ozdobna (rozplenica): łukowate źdźbła i puchate kłosy
    W, H = 1024, 1024; img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for _ in range(520):
        x0 = R.gauss(.5, .1) * W; ang = R.gauss(0, .55); Lk = R.uniform(.45, .9) * H; pts = []
        for k in range(12):
            f = k / 11; pts.append((x0 + math.sin(ang) * Lk * f + math.sin(ang) * Lk * .35 * f * f, H - Lk * f + Lk * .25 * f * f * abs(math.sin(ang))))
        kol = (int(R.uniform(120, 180)), int(R.uniform(140, 175)), int(R.uniform(70, 100)), 255)
        d.line(pts, fill=kol, width=int(R.uniform(3, 6)))
        if R.random() < .3:
            ex, ey = pts[-1]; d.ellipse([ex - 14, ey - 30, ex + 14, ey + 10], fill=(214, 200, 160, 235))
    img.save(out / "pw_trawa_ozd.png")
    # drzewko w kwiatach (biało-zielone) na pniu
    W, H = 768, 1024
    img = liscie(W, H, (.36, .46, .30), 520, R, lambda x, y: (x - .5) ** 2 / .16 + (y - .36) ** 2 / .1 < 1, skala=(.07, .13))
    d = ImageDraw.Draw(img)
    d.polygon([(W * .47, H), (W * .53, H), (W * .515, H * .5), (W * .485, H * .5)], fill=(92, 74, 60, 255))
    for _ in range(900):
        x, y = R.uniform(.12, .88), R.uniform(.08, .66)
        if (x - .5) ** 2 / .15 + (y - .36) ** 2 / .09 > 1: continue
        r = R.uniform(3, 7); d.ellipse([x * W - r, y * H - r, x * W + r, y * H + r], fill=(244, 244, 236, 255))
    img.save(out / "pw_drzewko.png")


def pierzeja_pld(out):
    """Szyldy pierzei południowej (1.12): napis biblioteki, FARAON (zmieniona nazwa restauracji — nie nazwa sieci ani spółki), BURITO, BISTRO."""
    def napis(plik, W_m, H_m, txt, kol, wys=.75, px_m=220, obrys=None, szer=.94):
        W, H = int(W_m * px_m), int(H_m * px_m); img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        f = ImageFont.truetype(FONT_B, int(H * wys * 1.2))
        lay = Image.new("RGBA", (int(ImageDraw.Draw(img).textlength(txt, font=f)) + 40, int(H * 1.6)), (0, 0, 0, 0))
        ImageDraw.Draw(lay).text((20, 0), txt, font=f, fill=kol, stroke_width=int(H * .04) if obrys else 0, stroke_fill=obrys)
        lay = lay.crop(lay.getbbox()); sk = min(W * szer / lay.width, H * wys / lay.height)
        lay = lay.resize((max(1, int(lay.width * sk)), max(1, int(lay.height * sk))))
        img.alpha_composite(lay, ((W - lay.width) // 2, (H - lay.height) // 2)); img.save(out / plik)
    napis("pl_szyld_bib.png", 2.0, .42, "BIBLIOTEKA", (70, 64, 56, 255), wys=.7)
    napis("pl_szyld_sfinks.png", 4.0, .56, "FARAON", (232, 176, 60, 255), wys=.8, obrys=(120, 70, 20, 255), szer=.6)
    napis("pl_szyld_burito.png", 3.6, .65, "BURITO", (240, 236, 226, 255), wys=.7, szer=.7)
    napis("pl_szyld_szpak.png", 4.9, .5, "BISTRO", (90, 90, 96, 255), wys=.7, szer=.5)


def pierzeja_zach(out):
    """Zachodnia strona Rynku (1.12, IMG_2714–2734): karty roślin parku przed Urzędem Miasta (śliwa o purpurowych liściach,
    świerk kłujący, cis, tuje kolumnowe, różanecznik, jałowiec, żurawki), bluszcz na ziemi, tarcza zegara, flagi
    i szyldy przy Niedźwiedziej (nazwy lokali zmienione: POZYTYWKA zamiast nazwy restauracji, FLARA zamiast agencji)."""
    import numpy as np
    src = Path(__file__).resolve().parents[3] / "unity-city/Assets/Source/Claude/Osiedle/models/drzewo_klaster/galazki.png"
    atl = Image.open(src).convert("RGBA")
    a0 = np.asarray(atl, float) / 255; lin0 = a0[..., :3] ** 2.2; lum0 = lin0 @ np.array([.2126, .7152, .0722])
    def barwa(kol):
        L = np.array(kol) ** 2.2
        o = np.clip(.85 * L[None, None, :] * (lum0 / .014248)[..., None] + .15 * lin0, 0, 1) ** (1 / 2.2)
        return Image.fromarray((np.dstack([o, a0[..., 3:]]) * 255).astype(np.uint8), "RGBA")
    def liscie(img, kol, gestosc, R, ksztalt, skala=(.06, .12), odcien=.15):
        W, H = img.size; warianty = [barwa([c * (1 + R.uniform(-odcien, odcien)) for c in kol]) for _ in range(4)]
        for _ in range(gestosc):
            x, y = R.uniform(0, 1), R.uniform(0, 1)
            if not ksztalt(x, y): continue
            k = R.choice(warianty); sk = R.uniform(*skala); w = max(8, int(W * sk)); h = max(8, int(w * k.height / k.width))
            k = k.resize((w, h)).rotate(R.uniform(0, 360), expand=True)
            img.alpha_composite(k, (int(x * W - k.width / 2), int(y * H - k.height / 2)))
        return img
    def pien(img, x0, x1, y0, y1, kol=(78, 60, 50, 255), galezie=0, R=None):
        W, H = img.size; d = ImageDraw.Draw(img)
        d.polygon([(W * (x0 - .025), H * y1), (W * (x0 + .025), H * y1), (W * (x1 + .012), H * y0), (W * (x1 - .012), H * y0)], fill=kol)
        for _ in range(galezie):
            f = R.uniform(.2, .8); px, py = W * (x0 + (x1 - x0) * f), H * (y1 + (y0 - y1) * f)
            d.line([(px, py), (px + R.uniform(-.25, .25) * W, py - R.uniform(.05, .2) * H)], fill=kol, width=int(W * .012))
    def igly(img, kol, R, ksztalt, n=9000, dl=(10, 26)):
        W, H = img.size; d = ImageDraw.Draw(img)
        for _ in range(n):
            x, y = R.uniform(0, 1), R.uniform(0, 1)
            if not ksztalt(x, y): continue
            c = tuple(int(max(0, min(255, v * R.uniform(.7, 1.15)))) for v in kol) + (255,)
            a_ = R.uniform(.2, .9) * (1 if R.random() < .5 else -1) + math.pi / 2; L = R.uniform(*dl)
            d.line([(x * W, y * H), (x * W + math.cos(a_) * L, y * H + math.sin(a_) * L * .6)], fill=c, width=3)
    R = random.Random(47)
    # śliwa wiśniowa o purpurowych liściach (IMG_2729, 2734): korona kulista, pień krótki
    img = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0)); pien(img, .5, .5, .45, 1.0, galezie=9, R=R)
    kepy = [(R.uniform(.22, .78), R.uniform(.18, .62), R.uniform(.09, .16)) for _ in range(16)]       # kępy liści z prześwitami
    liscie(img, (.56, .24, .28), 1100, R, lambda x, y: any((x - cx) ** 2 + (y - cy) ** 2 < r * r for cx, cy, r in kepy), skala=(.05, .1), odcien=.25)
    img.save(out / "pz_sliwa.png")
    # świerk kłujący srebrny (IMG_2731, 2734): stożek z warstwami gałęzi, igły niebieskozielone
    img = Image.new("RGBA", (768, 1024), (0, 0, 0, 0)); pien(img, .5, .5, .85, 1.0, kol=(70, 56, 46, 255))
    stozek = lambda x, y: y > .02 and y < .92 and abs(x - .5) < .47 * (y - .02) / .9 * (.82 + .18 * math.sin(y * 40) ** 2)
    igly(img, (112, 150, 160), R, stozek, n=26000)
    igly(img, (76, 108, 112), R, lambda x, y: stozek(x, y) and abs(x - .5) < .3 * (y - .02) / .9, n=6000)
    img.save(out / "pz_swierk.png")
    # cis (IMG_2723–2724): szeroki, wielopniowy, ciemnozielony, czerwonobrązowe pnie
    img = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    for k in range(5): pien(img, .5 + (k - 2) * .03, .5 + (k - 2) * .16, .35, 1.0, kol=(110, 62, 46, 255))
    korona_cis = lambda x, y: (x - .5) ** 2 / .23 + (y - .38) ** 2 / .12 < 1 and not ((x - .5) ** 2 / .05 + (y - .8) ** 2 / .03 < 1)
    igly(img, (46, 80, 40), R, korona_cis, n=26000, dl=(8, 18))                       # cień wewnątrz korony
    igly(img, (74, 116, 56), R, lambda x, y: korona_cis(x, y) and (x - .5) ** 2 / .23 + (y - .3) ** 2 / .1 < 1, n=14000, dl=(8, 16))   # oświetlona góra
    igly(img, (104, 146, 70), R, lambda x, y: korona_cis(x, y) and y < .3, n=4000, dl=(6, 12))                                         # młode przyrosty
    img.save(out / "pz_cis.png")
    # tuja kolumnowa (IMG_2730: trzy przed skrzydłem północnym)
    img = Image.new("RGBA", (384, 1024), (0, 0, 0, 0))
    liscie(img, (.17, .30, .10), 900, R, lambda x, y: (x - .5) ** 2 / .2 + (y - .5) ** 2 / .23 < 1 and y > .03, skala=(.12, .22))
    img.save(out / "pz_tuja.png")
    # różanecznik (IMG_2720): duży, gęsty, błyszczące ciemne liście
    img = Image.new("RGBA", (1024, 768), (0, 0, 0, 0))
    liscie(img, (.14, .25, .09), 1400, R, lambda x, y: (x - .5) ** 2 / .24 + (y - .56) ** 2 / .2 < 1, skala=(.07, .13))
    img.save(out / "pz_rodo.png")
    # jałowiec płożący (IMG_2730–2733): niski, szeroki, niebieskozielony
    img = Image.new("RGBA", (1024, 384), (0, 0, 0, 0))
    igly(img, (88, 122, 104), R, lambda x, y: (x - .5) ** 2 / .24 + (y - .9) ** 2 / .7 < 1, n=16000, dl=(10, 22))
    img.save(out / "pz_jalowiec.png")
    # żurawki i begonie w rabatach (IMG_2734: purpurowe kępy)
    img = Image.new("RGBA", (1024, 512), (0, 0, 0, 0))
    liscie(img, (.40, .10, .18), 520, R, lambda x, y: y > .22 + .6 * abs(x - .5) ** 2 * 2.4, skala=(.06, .11))
    img.save(out / "pz_zurawki.png")
    # pelargonie w skrzynkach pod oknami urzędu (IMG_2730: czerwone)
    img = Image.new("RGBA", (1024, 384), (0, 0, 0, 0))
    liscie(img, (.20, .38, .12), 360, R, lambda x, y: y > .3 + .3 * abs(x - .5) ** 2, skala=(.06, .1))
    d = ImageDraw.Draw(img)
    for _ in range(260):
        x, y = R.uniform(.03, .97) * 1024, R.uniform(.05, .6) * 384
        r = R.uniform(10, 18); kol = R.choice([(214, 30, 36), (230, 46, 50), (196, 20, 30)])
        for k in range(6):
            a_ = k * math.pi / 3 + R.random(); d.ellipse([x + math.cos(a_) * r * .6 - r * .5, y + math.sin(a_) * r * .6 - r * .5, x + math.cos(a_) * r * .6 + r * .5, y + math.sin(a_) * r * .6 + r * .5], fill=kol + (255,))
    img.save(out / "pz_pelargonie.png")
    # bluszcz na ziemi pod cisem i przy płocie (IMG_2724, 2720): pełna tekstura (bez alfy)
    img = Image.new("RGBA", (512, 512), (34, 46, 26, 255))
    liscie(img, (.16, .30, .11), 1600, R, lambda x, y: True, skala=(.08, .14))
    img.save(out / "pz_bluszcz_grunt.png")
    # tarcza zegara (IMG_2730): biała, czarne cyfry rzymskie i wskazówki
    S_ = 512; img = Image.new("RGBA", (S_, S_), (0, 0, 0, 0)); d = ImageDraw.Draw(img); c = S_ / 2
    d.ellipse([4, 4, S_ - 4, S_ - 4], fill=(40, 38, 36, 255)); d.ellipse([22, 22, S_ - 22, S_ - 22], fill=(244, 242, 236, 255))
    f = ImageFont.truetype(FONT_B, 44)
    for k, t in enumerate(["XII", "I", "II", "III", "IIII", "V", "VI", "VII", "VIII", "IX", "X", "XI"]):
        a_ = k * math.pi / 6; x, y = c + math.sin(a_) * 192, c - math.cos(a_) * 192
        d.text((x, y), t, font=f, fill=(30, 28, 26, 255), anchor="mm")
    d.line([(c, c), (c + 70, c + 95)], fill=(20, 20, 20, 255), width=12); d.line([(c, c), (c - 20, c - 150)], fill=(20, 20, 20, 255), width=8)
    d.ellipse([c - 12, c - 12, c + 12, c + 12], fill=(20, 20, 20, 255)); img.save(out / "pz_zegar.png")
    # flagi: miasto (biało-czerwono-niebieska), Polska, Unia
    for plik, pasy in (("pz_flaga_miasto.png", [(245, 245, 245), (200, 30, 40), (40, 80, 160)]), ("pz_flaga_pl.png", [(245, 245, 245), (210, 20, 50)])):
        img = Image.new("RGBA", (480, 300)); d = ImageDraw.Draw(img); h = 300 / len(pasy)
        for i, kk in enumerate(pasy): d.rectangle([0, i * h, 480, (i + 1) * h], fill=kk + (255,))
        img.save(out / plik)
    img = Image.new("RGBA", (480, 320), (0, 51, 153, 255)); d = ImageDraw.Draw(img)
    for k in range(12):
        a_ = k * math.pi / 6; x, y = 240 + math.sin(a_) * 100, 160 - math.cos(a_) * 100
        d.polygon([(x + 16 * math.sin(j * 4 * math.pi / 5), y - 16 * math.cos(j * 4 * math.pi / 5)) for j in range(5)], fill=(255, 204, 0, 255))
    img.save(out / "pz_flaga_ue.png")
    # szyldy przy Niedźwiedziej
    def napis(plik, W_m, H_m, txt, kol, wys=.75, px_m=220, obrys=None, szer=.94, font=FONT_B, tlo=None):
        W, H = int(W_m * px_m), int(H_m * px_m); img = Image.new("RGBA", (W, H), tlo or (0, 0, 0, 0))
        f = ImageFont.truetype(font, int(H * wys * 1.2))
        lay = Image.new("RGBA", (int(ImageDraw.Draw(img).textlength(txt, font=f)) + 40, int(H * 1.6)), (0, 0, 0, 0))
        ImageDraw.Draw(lay).text((20, 0), txt, font=f, fill=kol, stroke_width=int(H * .04) if obrys else 0, stroke_fill=obrys)
        lay = lay.crop(lay.getbbox()); sk = min(W * szer / lay.width, H * wys / lay.height)
        lay = lay.resize((max(1, int(lay.width * sk)), max(1, int(lay.height * sk))))
        img.alpha_composite(lay, ((W - lay.width) // 2, (H - lay.height) // 2)); img.save(out / plik)
    SERIF = "/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf"
    napis("pz_szyld_info.png", 4.6, .4, "INFORMACJA TURYSTYCZNA", (70, 58, 40, 255), wys=.62, font=SERIF)
    napis("pz_szyld_kat.png", 3.6, .62, "POZYTYWKA", (176, 104, 62, 255), wys=.8, font=SERIF)
    napis("pz_szyld_kat2.png", 6.2, .34, "RESTAURACJA   KAWIARNIA   APARTAMENTY", (168, 98, 60, 255), wys=.7, font=SERIF)
    napis("pz_szyld_kat3.png", 3.4, .6, "W POZYTYWCE", (172, 70, 70, 255), wys=.55, font=SERIF, tlo=(236, 224, 214, 255))
    napis("pz_szyld_flara.png", 1.7, .5, "flara", (206, 40, 36, 255), wys=.75)
    napis("pz_szyld_opt.png", 5.6, .6, "Zakład Optyczny", (222, 170, 40, 255), wys=.8, font=SERIF, obrys=(150, 100, 20, 255))
    napis("pz_szyld_fryz.png", 2.2, .5, "FRYZJER", (236, 236, 236, 255), wys=.5, tlo=(22, 22, 26, 255))
    napis("pz_szyld_biuro.png", 3.4, .55, "BIURO PODRÓŻY", (236, 226, 200, 255), wys=.55, tlo=(70, 44, 32, 255))


def pomnik_napis(out):
    """Cokół pomnika Walki i Męczeństwa (właściciel 21:15, IMG_2768, 2770): front z ciemnego polerowanego granitu z 4 płyt,
    wykuty jasny napis „W HOŁDZIE OFIAROM FASZYZMU 1939-1945” (antykwa, wersaliki ze światłem), pole 4,40 × 1,35 m."""
    import numpy as np
    W_m, H_m, px = 4.37, 1.328, 500; W, H = int(W_m * px), int(H_m * px)     # front cokołu nad cokolikiem (plac_rynku.COKOL)
    R = np.random.default_rng(1969)
    g = 46 + R.normal(0, 5, (H, W)) + np.where(R.random((H, W)) < .02, R.uniform(10, 40, (H, W)), 0)
    for k, d in enumerate((0, 6, -3, 4)):                                   # płyty o lekko różnym odcieniu (IMG_2768)
        g[:, k * W // 4:(k + 1) * W // 4] += d
    g += np.linspace(6, -4, H)[:, None]                                     # połysk: jaśniej u góry
    img = Image.fromarray(np.clip(np.dstack([g, g, g * 1.03]), 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    d = ImageDraw.Draw(img)
    for k in (1, 2, 3): d.line([(k * W // 4, 0), (k * W // 4, H)], fill=(24, 24, 26, 255), width=3)
    txt = "W HOŁDZIE OFIAROM FASZYZMU 1939-1945"
    def szer(t, sp): return sum(d.textlength(c, font=f) for c in t) + sp * (len(t) - 1)
    rozm = int(.165 * px * 1.38)
    while True:                                                             # wersaliki ok. 0,12 m, odstępy jak na zdjęciu
        f = ImageFont.truetype("/usr/share/fonts/truetype/liberation/LiberationSerif-Regular.ttf", rozm)
        if szer(txt, rozm * .12) <= W * .86: break
        rozm -= 2
    sp = rozm * .12
    while szer(txt, sp) < W * .86: sp += 1
    x = (W - szer(txt, sp)) / 2; y = H - .22 * px
    for c in txt:                                                           # wykucie: cień u góry, światło u dołu, lico jasne
        d.text((x, y + 2), c, font=f, fill=(20, 20, 22, 255), anchor="ls")
        d.text((x, y - 2), c, font=f, fill=(235, 235, 230, 255), anchor="ls")
        d.text((x, y), c, font=f, fill=(198, 198, 192, 255), anchor="ls")
        x += d.textlength(c, font=f) + sp
    img.convert("RGB").save(out / "pz_pomnik_napis.png")


def pierzeja_pn(out):
    """Szyldy pierzei północnej i Farnej (1.12, IMG_2771–2791): ogólne nazwy zamiast nazw lokali (RETRO BAR zamiast nazwy
    pubu, KAWIARNIA zamiast nazwy kawiarni)."""
    SERIF = "/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf"
    def napis(plik, W_m, H_m, txt, kol, wys=.7, px_m=200, font=FONT_B, tlo=None, szer=.92, odstep=0.0):
        W, H = int(W_m * px_m), int(H_m * px_m); img = Image.new("RGBA", (W, H), tlo or (0, 0, 0, 0)); d = ImageDraw.Draw(img)
        rozm = int(H * wys * 1.25)
        while True:
            f = ImageFont.truetype(font, rozm); sp = rozm * odstep
            w_ = sum(d.textlength(c, font=f) for c in txt) + sp * (len(txt) - 1)
            if w_ <= W * szer or rozm < 8: break
            rozm -= 2
        x = (W - w_) / 2
        for c in txt: d.text((x, H / 2), c, font=f, fill=kol, anchor="lm"); x += d.textlength(c, font=f) + sp
        img.save(out / plik)
    napis("pn_szyld_apteka.png", 3.4, .55, "APTEKA", (255, 255, 255, 255), wys=.7, odstep=.08)
    napis("pn_szyld_antykw.png", 6.6, .5, "ANTYKWARIAT", (70, 44, 34, 255), wys=.75, font=SERIF, odstep=.18)
    napis("pn_szyld_antyki.png", 4.2, .75, "ANTYKI", (246, 244, 236, 255), wys=.9, odstep=.12, szer=.96)   # duże litery nad witryną (IMG_2775)
    napis("pn_szyld_pizza.png", 1.6, .6, "PIZZA", (230, 226, 214, 255), wys=.6, font=SERIF)
    napis("pn_szyld_retro.png", 1.8, .55, "RETRO BAR", (230, 226, 214, 255), wys=.55)
    napis("pn_szyld_kaw.png", 1.6, .4, "KAWIARNIA", (240, 232, 214, 255), wys=.6)


def mostowa(out):
    """Szyldy bloku z marketem i ul. Mostowej (1.12, IMG_2798–2825): ogólne nazwy zamiast nazw firm."""
    SERIF = "/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf"
    def napis(plik, W_m, H_m, txt, kol, wys=.7, px_m=200, font=FONT_B, szer=.9, odstep=0.0, tlo=None, kolory=None):
        W, H = int(W_m * px_m), int(H_m * px_m); img = Image.new("RGBA", (W, H), tlo or (0, 0, 0, 0)); d = ImageDraw.Draw(img)
        rozm = int(H * wys * 1.25)
        while True:
            f = ImageFont.truetype(font, rozm); sp = rozm * odstep
            w_ = sum(d.textlength(c, font=f) for c in txt) + sp * (len(txt) - 1)
            if w_ <= W * szer or rozm < 8: break
            rozm -= 2
        x = (W - w_) / 2
        for i, c in enumerate(txt):
            d.text((x, H / 2), c, font=f, fill=(kolory[i % len(kolory)] if kolory else kol), anchor="lm"); x += d.textlength(c, font=f) + sp
        img.save(out / plik)
    BIALY = (240, 240, 236, 255)
    napis("mo_szyld_market.png", 5.2, .7, "Biedronka", BIALY, wys=.62, odstep=.02)   # 22:27 właściciel: nazwa sklepu zostaje
    napis("mo_szyld_moda.png", 5.2, .7, "MODA", BIALY, wys=.5, font=SERIF, odstep=.1)
    napis("mo_szyld_bank.png", 4.0, 1.0, "BANK", (238, 112, 40, 255), wys=.55, font=SERIF, odstep=.08)
    napis("mo_szyld_piekno.png", 7.6, .9, "SALON PIĘKNA", BIALY, wys=.5, odstep=.05)
    napis("mo_szyld_gier.png", 3.7, .95, "SALON GIER", BIALY, wys=.4, odstep=.03)
    napis("mo_szyld_kwiaty.png", 4.0, 1.2, "KWIACIARNIA", BIALY, wys=.35, font=SERIF, odstep=.04)
    napis("mo_szyld_biura.png", 4.6, .8, "BIURA", BIALY, wys=.55, odstep=.2)
    napis("mo_szyld_delik.png", 1.9, .6, "DELIKATESY", BIALY, wys=.5)
    napis("mo_szyld_gsm.png", 3.5, .6, "GSM SERWIS", (40, 70, 170, 255), wys=.75, odstep=.03)
    napis("mo_szyld_pijalnia.png", 6.4, .65, "PIJALNIA CZEKOLADY", (60, 44, 36, 255), wys=.6, font=SERIF, odstep=.03, tlo=(226, 226, 222, 255))
    napis("mo_szyld_zabawki.png", 5.0, .55, "SKLEP Z ZABAWKAMI", (240, 200, 60, 255), wys=.7, odstep=.04)
    napis("mo_szyld_rest.png", 8.8, .6, "RESTAURACJA", (92, 72, 56, 255), wys=.75, font=SERIF, odstep=.18)
    napis("mo_szyld_lody.png", 3.6, .6, "LODY", (232, 196, 96, 255), wys=.8, font=SERIF, odstep=.15)
    # ażurowa cegła wieży Jatek 6 (IMG_2800): co któraś cegła wyjęta — ciemne otwory w pionowych pasmach i skupiskach
    import random as _r
    R_ = _r.Random(66); W, H = 256, 2048; img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    bw, bh = 32, 9
    for j in range(H // bh):
        off = (bw // 2) * (j % 2)
        for i in range(-1, W // bw + 1):
            x = i * bw + off; pas = .5 + .45 * math.sin(x * .045 + j * .05) * math.sin(j * .021)
            if R_.random() < .18 + .35 * max(0.0, pas):
                d.rectangle([x + 3, j * bh + 2, x + bw - 4, j * bh + bh - 2], fill=(28, 14, 10, 235))
    img.save(out / "mo_cegla_azur.png")
    # portal lodziarni (IMG_2810): obraz z deserami lodowymi, plakat ze zdjęciami, plakaty w przejeździe, wafel rożka
    R_ = _r.Random(7)
    def kulka(d, cx, cy, r, kol):
        """Gałka lodów z cieniowaniem: ciemny brzeg, jasny refleks z lewej u góry, falbanka u dołu."""
        for k in range(14, 0, -1):
            f = k / 14; c_ = tuple(int(min(255, v * (.62 + .5 * (1 - f)))) for v in kol)
            ox, oy = -r * .28 * (1 - f), -r * .32 * (1 - f)
            d.ellipse([cx + ox - r * f, cy + oy - r * f, cx + ox + r * f, cy + oy + r * f], fill=c_)
        for k in range(9):
            a_ = math.pi * (.08 + .84 * k / 8); x_ = cx + math.cos(a_) * r * .95; y_ = cy + math.sin(a_) * r * .62
            d.ellipse([x_ - r * .2, y_ - r * .16, x_ + r * .2, y_ + r * .16], fill=tuple(int(v * .78) for v in kol))
        d.ellipse([cx - r * .45, cy - r * .55, cx - r * .15, cy - r * .32], fill=tuple(min(255, int(v * 1.25) + 30) for v in kol))
    KOL = [(236, 120, 150), (250, 214, 120), (120, 72, 46), (150, 214, 140), (246, 240, 226), (210, 60, 70), (250, 170, 80), (170, 120, 210)]
    def puchar(d, cx, base, s_, kol):
        """Puchar deserowy: nóżka, szklana czasza z warstwami, 3 gałki, bita śmietana, wiśnia, wafelek."""
        d.rectangle([cx - 5 * s_, base - 30 * s_, cx + 5 * s_, base], fill=(200, 206, 212)); d.ellipse([cx - 24 * s_, base - 6 * s_, cx + 24 * s_, base + 4 * s_], fill=(214, 220, 226))
        d.polygon([(cx - 42 * s_, base - 110 * s_), (cx + 42 * s_, base - 110 * s_), (cx + 10 * s_, base - 30 * s_), (cx - 10 * s_, base - 30 * s_)], fill=(222, 230, 236))
        for i, kk in enumerate(kol):
            y0 = base - 108 * s_ + i * 26 * s_; d.polygon([(cx - (40 - i * 9) * s_, y0), (cx + (40 - i * 9) * s_, y0), (cx + (31 - i * 9) * s_, y0 + 24 * s_), (cx - (31 - i * 9) * s_, y0 + 24 * s_)], fill=kk)
        d.line([(cx - 30 * s_, base - 104 * s_), (cx - 14 * s_, base - 40 * s_)], fill=(250, 252, 255), width=max(2, int(3 * s_)))
        for dx, dy, kk in ((-22, -122, kol[0]), (22, -122, kol[1]), (0, -146, kol[2])): kulka(d, cx + dx * s_, base + dy * s_, 26 * s_, kk)
        for k in range(4): d.ellipse([cx - (20 - k * 4) * s_, base - (176 + k * 12) * s_, cx + (20 - k * 4) * s_, base - (158 + k * 12) * s_], fill=(252, 250, 244), outline=(226, 222, 214))
        d.ellipse([cx - 9 * s_, base - 222 * s_, cx + 9 * s_, base - 204 * s_], fill=(196, 20, 36)); d.line([(cx, base - 220 * s_), (cx + 10 * s_, base - 240 * s_)], fill=(70, 110, 40), width=max(2, int(2 * s_)))
        d.polygon([(cx + 26 * s_, base - 200 * s_), (cx + 40 * s_, base - 206 * s_), (cx + 22 * s_, base - 140 * s_), (cx + 10 * s_, base - 136 * s_)], fill=(206, 156, 86))
    # obraz (0,96 × 0,65 m): ciepłe tło, trzy puchary na blacie
    img = Image.new("RGB", (640, 432), (214, 170, 112)); d = ImageDraw.Draw(img)
    for y in range(432): d.line([(0, y), (640, y)], fill=(int(226 - y * .12), int(186 - y * .14), int(124 - y * .12)))
    d.rectangle([0, 330, 640, 432], fill=(132, 84, 52)); d.line([(0, 330), (640, 330)], fill=(168, 116, 72), width=6)
    for cx, kk in ((140, [KOL[0], KOL[1], KOL[2]]), (320, [KOL[3], KOL[4], KOL[5]]), (500, [KOL[6], KOL[7], KOL[1]])): puchar(d, cx, 340, 1.25, kk)
    img = img.filter(ImageFilter.GaussianBlur(.8)); img.save(out / "mo_lody_obraz.png")
    # plakat ze zdjęciami (0,96 × 0,62 m): różowe tło, dwa zdjęcia miseczek z gałkami
    img = Image.new("RGB", (640, 412), (238, 176, 196)); d = ImageDraw.Draw(img)
    for i, (x0, kk) in enumerate(((28, [KOL[0], KOL[4], KOL[2]]), (332, [KOL[1], KOL[3], KOL[5]]))):
        d.rectangle([x0, 34, x0 + 280, 378], fill=(250, 246, 240)); d.rectangle([x0 + 10, 44, x0 + 270, 368], fill=(196, 222, 236))
        d.rectangle([x0 + 10, 270, x0 + 270, 368], fill=(232, 220, 204))
        d.ellipse([x0 + 40, 250, x0 + 240, 300], fill=(244, 244, 246)); d.pieslice([x0 + 40, 200, x0 + 240, 330], 0, 180, fill=(236, 238, 242))
        for dx, dy, k_ in ((-45, -10, 0), (45, -10, 1), (0, -55, 2)): kulka(d, x0 + 140 + dx, 230 + dy, 46, kk[k_])
        d.polygon([(x0 + 190, 140), (x0 + 206, 132), (x0 + 176, 222), (x0 + 164, 222)], fill=(206, 156, 86))
    img = img.filter(ImageFilter.GaussianBlur(.7)); img.save(out / "mo_lody_foto.png")
    # plakaty w przejeździe (2 × 1,5 m): kolorowe tablice z deserami
    img = Image.new("RGB", (512, 384), (150, 40, 36)); d = ImageDraw.Draw(img)
    for i, (x0, y0, kol_) in enumerate(((20, 30, (246, 214, 90)), (190, 20, (90, 170, 220)), (350, 40, (236, 120, 150)))):
        d.rectangle([x0, y0, x0 + 140, y0 + 300], fill=kol_)
        for k in range(3): kulka(d, x0 + 70, y0 + 70 + k * 80, 30, KOL[(i * 3 + k) % len(KOL)])
    img.save(out / "mo_lody_plakaty.png")
    # cennik lodziarni (1,36 × 0,72 m): czarna tablica, białe litery, 10 smaków jak w witrynie
    img = Image.new("RGBA", (760, 400), (28, 28, 30, 255)); d = ImageDraw.Draw(img)
    fT = ImageFont.truetype("/usr/share/fonts/truetype/liberation/LiberationSerif-BoldItalic.ttf", 50)
    fS = ImageFont.truetype(FONT_B, 28)
    d.text((380, 38), "Lody rzemieślnicze", font=fT, fill=(236, 200, 110, 255), anchor="mm")
    smaki = [("śmietankowe", "7 zł"), ("jagodowe", "7 zł"), ("czekoladowe", "7 zł"), ("cytrynowe", "7 zł"), ("truskawkowe", "7 zł"),
             ("malinowe", "7 zł"), ("pistacjowe", "8 zł"), ("słony karmel", "8 zł"), ("mango", "7 zł"), ("stracciatella", "7 zł")]
    for i, (n_, c_) in enumerate(smaki):
        x0 = 40 + (i % 2) * 365; y0 = 84 + (i // 2) * 47
        d.text((x0, y0), n_, font=fS, fill=(245, 245, 240, 255)); d.text((x0 + 315, y0), c_, font=fS, fill=(245, 245, 240, 255), anchor="ra")
    d.line([(40, 330), (720, 330)], fill=(236, 200, 110, 255), width=3)
    d.text((380, 365), "gałka od 7 zł  ·  wafel +1 zł  ·  kubek +1 zł", font=fS, fill=(236, 200, 110, 255), anchor="mm")
    img.save(out / "mo_lody_menu.png")
    # karty smaków na okiennicach od środka (0,48 × 0,67 m): mahoń, złoty tytuł, 5 smaków z cenami
    fT2 = ImageFont.truetype("/usr/share/fonts/truetype/liberation/LiberationSerif-BoldItalic.ttf", 52)
    fS2 = ImageFont.truetype(FONT_B, 27)
    for nr, (tyt, lista, stopka) in enumerate((("Lody", smaki[0::2], "gałka · wafel +1 zł"), ("rzemieślnicze", smaki[1::2], "kubek +1 zł"))):
        img = Image.new("RGBA", (360, 500), (40, 16, 12, 255)); d = ImageDraw.Draw(img)
        d.rectangle([10, 10, 349, 489], outline=(214, 172, 92, 255), width=3)
        d.text((180, 62), tyt, font=fT2 if nr == 0 else ImageFont.truetype("/usr/share/fonts/truetype/liberation/LiberationSerif-BoldItalic.ttf", 40),
               fill=(236, 200, 110, 255), anchor="mm")
        d.line([(40, 108), (320, 108)], fill=(214, 172, 92, 255), width=2)
        for k, (n_, c_) in enumerate(lista):
            y0 = 140 + k * 60
            d.text((30, y0), n_, font=fS2, fill=(248, 244, 236, 255)); d.text((330, y0), c_, font=fS2, fill=(236, 200, 110, 255), anchor="ra")
        d.text((180, 458), stopka, font=fS2, fill=(236, 200, 110, 255), anchor="mm")
        img.save(out / ("mo_lody_karta%d.png" % (nr + 1)))
    # wystawa sklepu ze słodyczami (IMG_2864: kolorowe półki, słoje, lizaki, wielka żółta maskotka)
    img = Image.new("RGBA", (768, 512), (252, 232, 240, 255)); d = ImageDraw.Draw(img); R2 = _r.Random(11)
    KS = [(236, 80, 140), (250, 190, 40), (90, 200, 220), (140, 210, 90), (170, 110, 220), (250, 120, 60)]
    for y in (150, 290, 430):
        d.rectangle([0, y, 768, y + 14], fill=(255, 255, 255, 255))
        for x in range(20, 748, 46):
            k = KS[R2.randrange(len(KS))]; h = R2.randint(60, 110)
            d.rounded_rectangle([x, y - h, x + 36, y], 8, fill=(230, 240, 245, 255), outline=(200, 210, 215, 255), width=2)
            for j in range(5):
                xa = x + 4 + R2.randint(0, 14); d.ellipse([xa, y - h + 10 + j * h // 6, xa + 13, y - h + 22 + j * h // 6], fill=k)
    for x in range(40, 760, 150):                                     # lizaki
        k = KS[R2.randrange(len(KS))]; d.line([(x, 120), (x, 40)], fill=(255, 255, 255, 255), width=5)
        for r in range(34, 0, -8): d.ellipse([x - r, 40 - r, x + r, 40 + r], fill=KS[(KS.index(k) + r // 8) % len(KS)])
    d.ellipse([480, 200, 700, 500], fill=(250, 214, 40, 255)); d.ellipse([530, 120, 650, 260], fill=(250, 214, 40, 255))   # maskotka
    for ex in (565, 615): d.ellipse([ex - 14, 170, ex + 14, 200], fill=(255, 255, 255, 255)); d.ellipse([ex - 6, 178, ex + 6, 194], fill=(30, 30, 30, 255))
    d.arc([560, 200, 620, 240], 10, 170, fill=(120, 40, 20, 255), width=5)
    img.save(out / "mo_witryna_slodycze.png")
    # wafel rożka: kratka ukośna (naklejka na UV1 obwód × długość)
    img = Image.new("RGBA", (512, 512), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for k in range(-12, 13):
        x = k * 512 / 12
        d.line([(x, 0), (x + 512, 512)], fill=(120, 74, 34, 235), width=7); d.line([(x, 512), (x + 512, 0)], fill=(120, 74, 34, 235), width=7)
        d.line([(x + 4, 0), (x + 516, 512)], fill=(236, 190, 120, 160), width=2)
    img.save(out / "mo_wafel.png")


def baner_dj(out, W=1500, H=540):
    """Baner na balustradzie balkonu DJ (Stary Rynek, rynek_bdg/balkon_dj.py) — pole 2,50 × 0,90 m, 600 px/m.
    24.11 właściciel: „Balkon BDG”, „Chomętowo stare czasy, pod spodem daj”. 8.12, 22:46–22:49: „Brak napisu, miał być napis…
    w grze się ten nie pokazuje” — poprzedni baner (2,30 × 0,66 m): górny wiersz 21 cm, dolny 7,6 cm; z 25 m na telefonie
    (NISKA, obraz 702 px wysokości, kąt 55°) dolny wiersz miał 2 piksele. Teraz baner na całą balustradę, oba wiersze na pełną
    szerokość: górny 23 cm, dolny 15 cm (z 25 m: 7 i 4 piksele na NISKIEJ, 9 i 6 na ŚREDNIEJ), czarny druk na białym PCV,
    oczka co 50 cm, zabrudzenie od góry i przy dolnym brzegu (upływ czasu). Bez nazwy lokalu i logo (ZASADY 7.4).
    Zwraca wysokości liter obu wierszy jako część wysokości banera."""
    import random as _r
    rnd = _r.Random(2412)
    img = Image.new("RGB", (W, H), (238, 236, 230)); d = ImageDraw.Draw(img, "RGBA")
    # obszycie (zgrzew 2,5 cm) i oczka niklowane co 50 cm
    m = 15
    d.rectangle([m, m, W - m, H - m], outline=(206, 204, 198, 255), width=2)
    for k in range(6):
        x = 30 + k * (W - 60) / 5.0
        for y in (30, H - 30):
            d.ellipse([x - 13, y - 13, x + 13, y + 13], fill=(150, 150, 152, 255)); d.ellipse([x - 6, y - 6, x + 6, y + 6], fill=(52, 50, 48, 255))
    def wiersz(tekst, font_plik, y0, wys, margines=70):
        r = 400; f = ImageFont.truetype(font_plik, r); b = d.textbbox((0, 0), tekst, font=f)
        sk = min((W - 2 * margines) / (b[2] - b[0]), wys / (b[3] - b[1]))
        f = ImageFont.truetype(font_plik, max(8, int(r * sk))); b = d.textbbox((0, 0), tekst, font=f)
        d.text(((W - (b[2] - b[0])) / 2 - b[0], y0 + (wys - (b[3] - b[1])) / 2 - b[1]), tekst, font=f, fill=(18, 18, 20, 255))
        return (b[3] - b[1]) / float(H)
    h1 = wiersz("BALKON BDG", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 62, 232)
    h2 = wiersz("CHOMĘTOWO STARE CZASY", FONT_B, 338, 140)
    # upływ czasu: zacieki spod oczek i pochwytu, kurz przy dolnym brzegu (szare, półprzezroczyste)
    brud = Image.new("L", (W, H), 0); db = ImageDraw.Draw(brud)
    for _ in range(46):
        x = rnd.uniform(20, W - 20); L = rnd.uniform(60, 300); s = rnd.uniform(3, 12)
        db.rectangle([x, 0, x + s, L], fill=int(rnd.uniform(16, 44)))
    for y in range(H - 80, H):
        db.line([0, y, W, y], fill=int(46 * ((y - (H - 80)) / 80.0) ** 1.6))
    from PIL import ImageFilter
    brud = brud.filter(ImageFilter.GaussianBlur(7))
    img = Image.composite(Image.new("RGB", (W, H), (118, 112, 100)), img, brud)
    # ziarno folii (bez płaskiej plamy barwy)
    import numpy as _np
    a = _np.asarray(img, _np.float32); g = _np.random.RandomState(2412).normal(0, 2.2, (H, W, 1))
    Image.fromarray(_np.clip(a + g, 0, 255).astype(_np.uint8)).save(out / "dj_baner.png")
    return h1, h2


def baner_klub(out, plik="st_baner_klub.png", W=2400, H=390, druga_linia="BYDGOSZCZ"):
    """Szyld klubu na stadionie przy Sportowej. 9.12.2026, 04:55 właściciel: „Szyld BDG klub Żużlowy”. Wzór z jego zdjęcia
    wejścia (IMG_3945): baner z PCV wiszący na kratownicy dachu trybuny — biały, czerwony napis klubu, czerwone pola po bokach.
    Pole 16 × 2,6 m (150 px/m). Druk na białym PCV, oczka co ~1 m, zacieki od góry i kurz przy dolnym brzegu (upływ czasu)."""
    import random as _r
    import numpy as _np
    from PIL import ImageFilter
    rnd = _r.Random(955)
    img = Image.new("RGB", (W, H), (240, 239, 234)); d = ImageDraw.Draw(img, "RGBA")
    czerw, granat = (196, 28, 36, 255), (24, 38, 92, 255)
    bok = int(H * .95)                                                           # czerwone pola z boków (jak „TEAM” na zdjęciu)
    for x0 in (0, W - bok):
        d.rectangle([x0, 0, x0 + bok, H], fill=czerw)
    d.rectangle([bok, int(H * .80), W - bok, int(H * .86)], fill=granat)         # granatowy pas pod napisem
    def napis(tekst, font_plik, x0, x1, y0, wys, kol):
        r = 400; f = ImageFont.truetype(font_plik, r); bb = d.textbbox((0, 0), tekst, font=f)
        sk = min((x1 - x0) / (bb[2] - bb[0]), wys / (bb[3] - bb[1]))
        f = ImageFont.truetype(font_plik, max(8, int(r * sk))); bb = d.textbbox((0, 0), tekst, font=f)
        d.text((x0 + (x1 - x0 - (bb[2] - bb[0])) / 2 - bb[0], y0 + (wys - (bb[3] - bb[1])) / 2 - bb[1]), tekst, font=f, fill=kol)
    BOLD = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
    napis("BDG KLUB ŻUŻLOWY", BOLD, bok + 70, W - bok - 70, int(H * .10), int(H * .50), czerw)
    if druga_linia: napis(druga_linia, FONT_B, bok + 70, W - bok - 70, int(H * .62), int(H * .15), granat)
    for x0 in (0, W - bok):
        napis("BDG", BOLD, x0 + 30, x0 + bok - 30, int(H * .22), int(H * .50), (250, 250, 248, 255))
    # obszycie i oczka (niklowane) co ~1 m
    d.rectangle([10, 10, W - 10, H - 10], outline=(205, 203, 197, 255), width=3)
    n = max(2, int(W / 150))
    for k in range(n + 1):
        x = 24 + k * (W - 48) / n
        for y in (24, H - 24):
            d.ellipse([x - 12, y - 12, x + 12, y + 12], fill=(152, 152, 154, 255)); d.ellipse([x - 5, y - 5, x + 5, y + 5], fill=(50, 48, 46, 255))
    # upływ czasu: zacieki spod kratownicy, kurz i ślady deszczu przy dolnym brzegu
    brud = Image.new("L", (W, H), 0); db = ImageDraw.Draw(brud)
    for _ in range(90):
        x = rnd.uniform(10, W - 10); L = rnd.uniform(30, H * .8); sz = rnd.uniform(3, 14)
        db.rectangle([x, 0, x + sz, L], fill=int(rnd.uniform(14, 40)))
    for y in range(int(H * .78) + 1, H):
        db.line([0, y, W, y], fill=int(52 * max(0.0, (y - H * .78) / (H * .22)) ** 1.5))
    brud = brud.filter(ImageFilter.GaussianBlur(6))
    img = Image.composite(Image.new("RGB", (W, H), (112, 106, 96)), img, brud)
    a = _np.asarray(img, _np.float32); g = _np.random.RandomState(955).normal(0, 2.4, (H, W, 1))
    Image.fromarray(_np.clip(a + g, 0, 255).astype(_np.uint8)).save(out / plik)


def wypiecz(src, dst_gra, dst_prywatne):
    """Do gry: naklejka nałożona na barwę ściany (paleta) — jedna tekstura na UV2. Mural (plik właściciela) do katalogu
    prywatnego (paczka szyfrowana), reszta (nasze napisy i graffiti) do Assets/Source/Claude/Bydgoszcz."""
    import paleta
    src, dst_gra, dst_prywatne = Path(src), Path(dst_gra), Path(dst_prywatne)
    dst_gra.mkdir(parents=True, exist_ok=True); dst_prywatne.mkdir(parents=True, exist_ok=True)
    for nazwa, v in paleta.P.items():
        if not v.get("nakl") or v.get("prywatny"): continue      # szyldy właściciela: tylko w paczce szyfrowanej
        nk = Image.open(src / v["nakl"]).convert("RGBA")
        tlo = Image.new("RGBA", nk.size, tuple(v["kol"]) + (255,))
        tlo.alpha_composite(nk)
        (dst_prywatne if nazwa == "mural_zawisza" else dst_gra).joinpath(nazwa + ".png").parent.mkdir(parents=True, exist_ok=True)
        tlo.convert("RGB").save((dst_prywatne if nazwa == "mural_zawisza" else dst_gra) / (nazwa + ".png"))
    for f in ("balustrada_prety.png", "plot_prety.png", "zywoplot_lisc.png", "zywoplot_brzeg.png", "zywoplot_galazki.png", "balustrada_kuta.png", "balustrada_most.png",
              "r14_krata.png", "r14_furtka.png", "r14_graffiti.png", "pw_kwiaty.png", "pw_bambus.png", "pw_trawa_ozd.png", "pw_drzewko.png",
              "pz_sliwa.png", "pz_swierk.png", "pz_cis.png", "pz_pelargonie.png", "pz_tuja.png", "pz_rodo.png", "pz_jalowiec.png", "pz_zurawki.png",
              "pz_zegar.png", "pz_flaga_miasto.png", "pz_flaga_pl.png", "pz_flaga_ue.png", "pz_bluszcz_grunt.png"):
        Image.open(src / f).save(dst_gra / f)


if __name__ == "__main__":
    out = Path(sys.argv[1] if len(sys.argv) > 1 else "."); out.mkdir(parents=True, exist_ok=True)
    graffiti(out / "graffiti_32a.png")
    for nr in ("28a", "30a", "32a", "34a"):
        napis(out / ("napis_%s.png" % nr), nr=nr)
    brud(out / "brud_32a_slepa.png", 9.3, 31.25, 1.0, pas_srodek=(31.25 - 4.8, .9), seed=3)
    brud(out / "brud_32a_wejscie.png", 9.3, 31.25, .45, seed=4)
    balustrada_prety(out / "balustrada_prety.png")
    balustrada_kuta(out / "balustrada_kuta.png")
    balustrada_most(out / "balustrada_most.png")
    tablica_bar(out / "tablica_bar.png")
    plot_prety(out / "plot_prety.png")
    import sys as _s
    if len(_s.argv) > 2: zywoplot(_s.argv[2], out / "zywoplot_lisc.png", out / "zywoplot_brzeg.png")
    zywoplot_galazki(out / "zywoplot_galazki.png")
    szyldy(out)
    menu_bosna(out)
    przystanki(out)
    banery(out)
    banery_front(out)
    plakaty(out)
    plakaty_klub(out)
    numer_i_znak(out)
    przeszklenie_market(out)
    budki_fronty(out)
    tabliczka_40(out)
    sor_szklo(out)
    sor_litery(out)
    sklodowskiej_16_24(out)
    for nr in ("28", "30", "32", "34", "36", "38"):
        napis_blok(out / ("napis_blok_%s.png" % nr), nr)
    napis_pest8(out / "napis_pest8.png")
    mural_wysz5(out / "mural_wysz5.png", W=1104, H=1024)     # pole szczytu 10,36 × 9,60 m
    graffiti_wks(out / "graffiti_wks.png")
    pierzeja_wsch(out)
    pierzeja_rosliny(out)
    pierzeja_pld(out)
    pierzeja_zach(out)
    pomnik_napis(out)
    pierzeja_pn(out)
    mostowa(out)
    baner_dj(out)
    baner_klub(out)
    baner_klub(out, "st_szyld_klub.png", W=1920, H=420, druga_linia="STADION IM. JÓZEFA PIŁSUDSKIEGO")
    print("ok")
