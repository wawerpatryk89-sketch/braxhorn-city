"""MIASTO R1 — szyldy frontu marketu wg wzoru właściciela (10.12 02:41–02:47: „tak ma wyglądać… szyldy masz 1 do 1”;
„małych szyldów nie dawaj… te duże idą w linii”).

Dwa zestawy o tych samych nazwach naklejek (BraxBydgoszcz: plik z paczki prywatnej, a bez klucza — jawny zamiennik):

    python3 market_szyldy_wzor.py jawne <katalog produktów> <wyjście>
        jawne zamienniki bez nazw sieci i firm (ZASADY 7.4): szyld_wieza, przychodnia_drzwi_szyld, przychodnia_gabinety, apteka_panel,
        market_witamy, numer_26n, plakat_wejscie → unity-city/Assets/Source/Claude/Bydgoszcz
    python3 market_szyldy_wzor.py prywatne <katalog plików właściciela> <katalog produktów> <wyjście>
        pliki właściciela 1:1 (banery 4:3, pasy przychodni bez białych marginesów) i szyldy złożone z jego plików
        (znak sieci wycięty z dolnego pasa jego banerów; napisy z jego teksty.json) → tylko do paczki szyfrowanej
        braxhorn-sklep-bydgoszcz-market-01
        (repo publiczne: nic z tego nie trafia jawnie do gita)
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).resolve().parent))
import banery_market as B  # noqa: E402

BIA, NIEB, POM = (255, 255, 255), (22, 58, 160), (232, 112, 20)
ZIEL_C = (20, 84, 52)
# nazwa naklejki -> rozmiar w grze (px); proporcje = proporcje płaszczyzny w ogolny.market_front_glowny
ROZM = {"baner_f1": (1200, 900), "baner_f2": (1200, 900), "baner_f3": (1200, 900), "baner_f4": (1200, 900), "baner_f5": (1200, 900),
        "baner_przychodnia": (1830, 329), "szyld_przychodnia": (1710, 265), "szyld_wieza": (1600, 440),
        "market_witamy": (1000, 710), "przychodnia_drzwi_szyld": (900, 384), "przychodnia_gabinety": (560, 916), "apteka_panel": (760, 876),
        "numer_26n": (256, 240), "plakat_wejscie": (400, 972),
        "pasaz_apteka": (1620, 200), "pasaz_rtv": (1620, 200), "pasaz_wc": (1200, 300), "apteka_krzyz": (256, 256),
        "wc_damska": (256, 256), "wc_meska": (256, 256), "wc_niepeln": (256, 256)}
PRYWATNE = ("baner_f1", "baner_f2", "baner_f3", "baner_f4", "baner_f5", "baner_przychodnia", "szyld_przychodnia", "szyld_wieza",
            "market_witamy", "przychodnia_drzwi_szyld", "przychodnia_gabinety")


def zapisz(img, out, nazwa):
    img.convert("RGB").resize(ROZM[nazwa], Image.LANCZOS).save(out / (nazwa + ".png"), optimize=True)


def przytnij_biel(im, prog=235):
    a = np.asarray(im.convert("RGB")).astype(int); nb = a.min(axis=2) < prog
    r = np.where(nb.mean(axis=1) > .5)[0]; c = np.where(nb.mean(axis=0) > .5)[0]
    return im.crop((int(c.min()), int(r.min()), int(c.max()) + 1, int(r.max()) + 1))


def znak_sieci(baner):
    """Znak sieci (napis + koło) z białego pasa u dołu banera właściciela: (napis+koło, samo koło), tło białe."""
    W, H = baner.size; a = np.asarray(baner.convert("RGB")).astype(int)
    bialy = (a.min(axis=2) > 225).mean(axis=1)
    y0 = next(y for y in range(int(H * .7), H) if bialy[y] > .9)                      # początek białego pasa
    y1 = next((y for y in range(H - 1, y0, -1) if bialy[y] > .9), H - 1)
    pas = baner.convert("RGB").crop((0, y0, W, y1 + 1)); b = np.asarray(pas).astype(int)
    nb = b.min(axis=2) < 200; nb[:, :int(W * .03)] = False; nb[:, int(W * .97):] = False
    ys, xs = np.where(nb)
    cal = pas.crop((int(xs.min()) - 8, int(ys.min()) - 8, int(xs.max()) + 9, int(ys.max()) + 9))
    kol = (np.asarray(cal).astype(int).min(axis=2) < 200).any(axis=0)
    starty = [x for x in range(1, len(kol)) if kol[x] and not kol[x - 1]]
    przerwy = [(x, next((e for e in range(x, len(kol)) if kol[e]), x) - x) for x in range(1, len(kol)) if not kol[x] and kol[x - 1]]
    x_kola = max(przerwy, key=lambda q: q[1])[0] + max(przerwy, key=lambda q: q[1])[1] if przerwy else int(len(kol) * .78)
    if x_kola < len(kol) * .55: x_kola = max(starty[-1:] or [int(len(kol) * .78)])
    return cal, cal.crop((x_kola - 6, 0, cal.width, cal.height))


def na_bialym(im, W, H, marg=.06):
    tlo = Image.new("RGB", (W, H), BIA); s = min(W * (1 - 2 * marg) / im.width, H * (1 - 2 * marg) / im.height)
    r = im.resize((int(im.width * s), int(im.height * s)), Image.LANCZOS)
    tlo.paste(r, ((W - r.width) // 2, (H - r.height) // 2)); return tlo


def apteka(out):
    """Biały panel przy wejściu do apteki (wzór: „wejście do Apteki recepty” i lista) — bez nazw firm, jawny."""
    W, H = 760 * 2, 876 * 2
    img = Image.new("RGBA", (W, H), (250, 250, 248, 255)); d = ImageDraw.Draw(img)
    d.rectangle((0, 0, W - 1, H - 1), outline=(214, 214, 210), width=10)
    for i, (s_, kol, wg, sz) in enumerate((("wejście do", NIEB, "Bold", 120), ("Apteki", NIEB, "ExtraBold", 170), ("recepty", POM, "Bold", 130))):
        f = B.dopasuj(d, s_, sz, W - 200, wg); d.text((W / 2 - d.textlength(s_, font=f) / 2, 170 + [0, 150, 360][i]), s_, font=f, fill=kol)
    f = B.font(72, "SemiBold")
    for i, s_ in enumerate(("leki na receptę", "leki bez recepty", "dermokosmetyki", "artykuły medyczne", "suplementy diety")):
        d.text((190, 820 + i * 150), "•  " + s_, font=f, fill=(34, 52, 120))
    zapisz(img, out, "apteka_panel")


def numer_26(out):
    img = Image.new("RGBA", (512, 480), (28, 58, 156, 255)); d = ImageDraw.Draw(img)
    d.rectangle((0, 0, 511, 479), outline=BIA, width=14)
    f = B.font(330); d.text((256 - d.textlength("26", font=f) / 2, 40), "26", font=f, fill=BIA)
    zapisz(img, out, "numer_26n")


def plakat_wejscie(K, out):
    """Plakat na szybie obok drzwi wejściowych (wzór: pionowy, kolorowy, z jedzeniem) — zdjęcia towaru ze skanów CC0."""
    W, H = 800, 1944
    img = B.gradient(W, H, (238, 96, 34), (196, 40, 24)).convert("RGBA"); d = ImageDraw.Draw(img)
    for i, s_ in enumerate(("ŚWIEŻE", "CODZIENNIE")):
        f = B.dopasuj(d, s_, 120, W - 90); B.tekst_cien(img, (W / 2 - d.textlength(s_, font=f) / 2, 90 + i * 140), s_, f)
    for k, (nazwa, y) in enumerate((("warzywa", 430), ("pieczywo", 900), ("miska", 1360))):
        try:
            p = B.produkt(K, nazwa, 700, 430); B.wklej(img, p, (W - p.width) // 2, y, cien=True)
        except FileNotFoundError:
            pass
    zapisz(img, out, "plakat_wejscie")


def mapy_brudu(out):
    """Upływ czasu (rynek_bdg/brud.py, jak Długa 66–76): mapy zabrudzeń lica frontu z płyt, białej wieży i przychodni — zacieki
    spod parapetów, banerów, pasa nad parterem i szyldów, pas pod obróbką szczytu, cokół (rozbryzg), miękkie plamy."""
    import math
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "rynek_bdg"))
    import brud as BR
    import ogolny as O
    a, b = (-174.53, 10.24), (-208.09, 1.31); L = math.hypot(b[0] - a[0], b[1] - a[1])
    U = O.market_uklad(L); X, V = U["X"], U["V"]; Y0 = -.25
    uC1, us0, yt = U["uC1"], U["us0"], U["yt"]
    B = BR.Brud(us0 - uC1, yt - Y0, ziarno=26)
    B.plamy(.14, 2.2); B.cokol(.75, .38)
    for (o0, o1) in U["przesla"]:
        B.zaciek(o0 - uC1, o1 - uC1, V(450) - .1 - Y0, dl=.5, sila=.4)
        for uu in (o0, o1): B.zaciek(uu - uC1 - .1, uu - uC1 + .1, V(450) - .1 - Y0, dl=2.2, sila=.35, okres=.05)
    bg_ = .06; bw = ((X(1262) - uC1) - 4 * bg_) / 5; bh = bw / 1.22; bt = V(450) - .13
    for i in range(5):
        u0_ = .01 + i * (bw + bg_); B.zaciek(u0_, u0_ + bw, bt - bh - Y0 - .05, dl=1.1, sila=.32)
    B.zaciek(0, us0 - uC1, V(598) - Y0, dl=.8, sila=.25)
    B.pas_pod(0, us0 - uC1, yt - Y0, .7, .32)
    for x_ in (2.3, 7.9, 13.1, 16.4): B.zaciek(x_ - .12, x_ + .12, yt - Y0, dl=3.0, sila=.38, okres=.04)
    B.zapisz(out / "market_brud_front.png")
    uW, yw = U["uW"], V(212)
    B = BR.Brud(L - uW, yw - Y0, ziarno=27)
    B.plamy(.1, 2.5); B.cokol(.8, .4); B.pas_pod(0, L - uW, yw - Y0, .8, .3)
    B.zaciek(X(1472) - uW, X(1640) - uW, V(288) - Y0, dl=1.6, sila=.3)
    for x_ in (.4, 2.1, 4.6): B.zaciek(x_ - .1, x_ + .1, yw - Y0, dl=4.5, sila=.32, okres=.04)
    B.zaciek(X(1504) - uW, X(1637) - uW, V(625) - Y0 + .3, dl=.6, sila=.2)
    B.zapisz(out / "market_brud_wieza.png")
    u0, u1, yk = X(247), uC1, V(320)
    B = BR.Brud(u1 - u0, yk - Y0, ziarno=28)
    B.plamy(.1, 2.2); B.cokol(.7, .36); B.pas_pod(0, u1 - u0, yk - Y0, .6, .3)
    for (o0, o1) in ((X(265), X(385)), (X(407), X(579))): B.zaciek(o0 - u0, o1 - u0, V(450) - .15 - Y0, dl=.9, sila=.32)
    B.zaciek(X(251) - u0, X(586) - u0, (V(463) + V(520)) / 2 - (X(586) - X(251)) * 329 / 1830 / 2 - Y0, dl=1.0, sila=.3)
    B.zaciek(0, u1 - u0, V(575) - Y0, dl=.9, sila=.28)
    B.zaciek(X(252) - u0, X(586) - u0, V(376) - Y0, dl=1.2, sila=.28)
    B.zapisz(out / "market_brud_przych.png")


def pasaz(out):
    """10.12 04:44: szyldy i piktogramy pasażu (apteka, RTV · GSM, toalety) — jawne, bez nazw firm."""
    CIEM = (52, 54, 58)
    for nazwa, tekst, kol, pod in (("pasaz_apteka", "APTEKA", (40, 170, 90), "leki · dermokosmetyki · porada farmaceuty"),
                                   ("pasaz_rtv", "RTV · GSM", (90, 170, 255), "telewizory · telefony · akcesoria · serwis")):
        W, H = 1620, 200
        img = Image.new("RGBA", (W, H), (*CIEM, 255)); d = ImageDraw.Draw(img)
        x0 = 40
        if nazwa == "pasaz_apteka":                                       # zielony krzyż apteczny
            cx, cy, r = 110, H // 2, 70
            d.rectangle((cx - r // 3, cy - r, cx + r // 3, cy + r), fill=kol); d.rectangle((cx - r, cy - r // 3, cx + r, cy + r // 3), fill=kol); x0 = 220
        f = B.dopasuj(d, tekst, 120, 760, "ExtraBold"); d.text((x0, H / 2 - f.size * .62), tekst, font=f, fill=BIA)
        f2 = B.dopasuj(d, pod, 46, W - x0 - d.textlength(tekst, font=f) - 120, "SemiBold")
        d.text((W - 40 - d.textlength(pod, font=f2), H / 2 - f2.size * .55), pod, font=f2, fill=kol)
        zapisz(img, out, nazwa)
    img = Image.new("RGBA", (512, 512), (250, 250, 248, 255)); d = ImageDraw.Draw(img)   # krzyż apteczny na ścianie
    d.rectangle((186, 40, 326, 472), fill=(30, 160, 80)); d.rectangle((40, 186, 472, 326), fill=(30, 160, 80))
    zapisz(img, out, "apteka_krzyz")
    W, H = 1200, 300
    img = Image.new("RGBA", (W, H), (34, 58, 120, 255)); d = ImageDraw.Draw(img)
    f = B.dopasuj(d, "TOALETY", 170, W - 120, "ExtraBold"); d.text((W / 2 - d.textlength("TOALETY", font=f) / 2, H / 2 - f.size * .62), "TOALETY", font=f, fill=BIA)
    zapisz(img, out, "pasaz_wc")

    def ludzik(d, cx, kol, sukienka):
        d.ellipse((cx - 22, 40, cx + 22, 84), fill=kol)
        if sukienka: d.polygon([(cx - 26, 96), (cx + 26, 96), (cx + 52, 200), (cx - 52, 200)], fill=kol)
        else: d.rounded_rectangle((cx - 34, 96, cx + 34, 200), 14, fill=kol)
        d.rectangle((cx - 22, 200, cx - 6, 262), fill=kol); d.rectangle((cx + 6, 200, cx + 22, 262), fill=kol)
    for nazwa, sk in (("wc_damska", True), ("wc_meska", False)):
        img = Image.new("RGBA", (300, 300), (250, 250, 248, 255)); d = ImageDraw.Draw(img)
        ludzik(d, 150, (34, 58, 120), sk); zapisz(img, out, nazwa)
    img = Image.new("RGBA", (300, 300), (34, 58, 120, 255)); d = ImageDraw.Draw(img)      # osoba na wózku (piktogram)
    d.ellipse((118, 30, 158, 70), fill=BIA); d.rounded_rectangle((122, 80, 150, 170), 10, fill=BIA)
    d.rectangle((122, 150, 210, 172), fill=BIA); d.rectangle((192, 160, 212, 240), fill=BIA)
    d.arc((70, 140, 200, 270), 0, 360, fill=BIA, width=16)
    zapisz(img, out, "wc_niepeln")


def jawne(K, out):
    W, H = 1600, 440                                                     # szyld na białej wieży: napis na bieli
    img = Image.new("RGBA", (W, H), (*BIA, 255)); d = ImageDraw.Draw(img)
    f = B.dopasuj(d, "BRAXHORN MARKET", 220, W - 420); d.text((60, H / 2 - f.size * .62), "BRAXHORN MARKET", font=f, fill=NIEB)
    cx, cy, r = W - 190, H // 2, 165; d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=NIEB, width=34)
    d.pieslice((cx - r + 40, cy - r + 40, cx + r - 40, cy + r - 40), -60, 60, fill=POM)
    zapisz(img, out, "szyld_wieza")
    W, H = 1800, 768                                                     # szyld nad wejściem do przychodni (bez nazwy firmy)
    img = Image.new("RGBA", (W, H), (250, 250, 248, 255)); d = ImageDraw.Draw(img)
    cx, cy, r = 260, H // 2, 210; d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=(22, 120, 70), width=34)
    d.ellipse((cx - r + 70, cy - r + 70, cx + r - 70, cy + r - 70), fill=(22, 120, 70))
    d.rectangle((cx - 28, cy - 100, cx + 28, cy + 100), fill=BIA); d.rectangle((cx - 100, cy - 28, cx + 100, cy + 28), fill=BIA)
    for i, (s_, sz, wg) in enumerate((("CENTRUM", 170, "ExtraBold"), ("MEDYCZNE", 170, "ExtraBold"), ("Przy Szpitalu", 84, "SemiBold"))):
        f = B.dopasuj(d, s_, sz, W - 600, wg); d.text((560, (80, 270, 500)[i]), s_, font=f, fill=(30, 60, 50))
    zapisz(img, out, "przychodnia_drzwi_szyld")
    tablica(out, None)
    W, H = 1000, 710                                                     # powitanie na białym panelu (bez nazwy sieci)
    img = Image.new("RGBA", (W, H), (*BIA, 255)); d = ImageDraw.Draw(img)
    for i, (s_, kol, sz) in enumerate((("Witamy w", NIEB, 74), ("BRAXHORN", NIEB, 92), ("MARKET", NIEB, 92), ("Bydgoszcz", POM, 70))):
        f = B.dopasuj(d, s_, sz, 520, "ExtraBold" if i in (1, 2) else "Bold"); d.text((70, 150 + i * 110), s_, font=f, fill=kol)
    cx, cy, r = 790, 355, 150; d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=NIEB, width=30)
    d.pieslice((cx - r + 36, cy - r + 36, cx + r - 36, cy + r - 36), -60, 60, fill=POM)
    d.line((600, 60, 600, H - 60), fill=(226, 226, 222), width=4)
    zapisz(img, out, "market_witamy")
    apteka(out); numer_26(out); plakat_wejscie(K, out); mapy_brudu(out); pasaz(out)


def tablica(out, naglowek):
    """Ciemnozielona tablica informacyjna przy wejściu (wzór: nagłówek i lista gabinetów); naglowek — obraz z pliku właściciela
    albo None (jawnie: napis GABINETY)."""
    W, H = 560 * 2, 916 * 2
    img = Image.new("RGBA", (W, H), (*ZIEL_C, 255)); d = ImageDraw.Draw(img)
    d.rectangle((0, 0, W - 1, H - 1), outline=(200, 206, 200), width=12)
    if naglowek is not None:
        n = naglowek.resize((W - 80, int(naglowek.height * (W - 80) / naglowek.width)), Image.LANCZOS); img.paste(n, (40, 40)); y = 60 + n.height
    else:
        f = B.dopasuj(d, "GABINETY", 130, W - 120); d.text((W / 2 - d.textlength("GABINETY", font=f) / 2, 60), "GABINETY", font=f, fill=BIA); y = 260
    d.line((60, y, W - 60, y), fill=(190, 214, 196), width=6)
    f, f2 = B.font(48, "Bold"), B.font(40, "Medium")
    poz = (("Internista", "pok. 1"), ("Pediatra", "pok. 2"), ("Kardiolog", "pok. 3"), ("Ortopeda", "pok. 4"), ("Neurolog", "pok. 5"),
           ("Dermatolog", "pok. 6"), ("Laryngolog", "pok. 7"), ("Rehabilitacja", "I p."), ("Laboratorium", "I p."), ("Rejestracja", "parter"))
    for i, (a, b) in enumerate(poz):
        yy = y + 50 + i * 128
        d.text((70, yy), a, font=f, fill=BIA); d.text((W - 70 - d.textlength(b, font=f2), yy + 6), b, font=f2, fill=(200, 226, 206))
        d.line((70, yy + 92, W - 70, yy + 92), fill=(44, 110, 76), width=3)
    zapisz(img, out, "przychodnia_gabinety")


def prywatne(Wl, K, out):
    Wl = Path(Wl)
    for nazwa, plik in (("baner_f1", "alkohole"), ("baner_f2", "ev"), ("baner_f4", "zdrowa_zywnosc"), ("baner_f5", "wszystko_i_blisko")):
        zapisz(Image.open(Wl / (plik + ".png")), out, nazwa)                    # 1:1, 4:3
    zapisz(przytnij_biel(Image.open(Wl / "baner_rejestracji.png")), out, "baner_przychodnia")
    gora = przytnij_biel(Image.open(Wl / "szyld_przychodni.png")); zapisz(gora, out, "szyld_przychodnia")
    znak, kolo = znak_sieci(Image.open(Wl / "wszystko_i_blisko.png"))
    zapisz(na_bialym(znak, 1600, 440, .04), out, "szyld_wieza")
    # baner 3 (ZAKUPY Z DOWOZEM) — pliku właściciela brak (poprosiłem 02:47): kompozycja ze zdjęć towaru, pas ze znakiem z jego plików
    W, H = 1448, 1086
    img = B.gradient(W, H, (34, 96, 196), B.NIEB2).convert("RGBA"); d = ImageDraw.Draw(img)
    yb = int(H * .8); d.rectangle((0, yb, W, H), fill=BIA)
    z = znak.resize((int(znak.width * (H - yb) * .62 / znak.height), int((H - yb) * .62)), Image.LANCZOS)
    img.paste(z, ((W - z.width) // 2, yb + (H - yb - z.height) // 2))
    try:
        p = B.produkt(K, "dowoz", 640, 640); B.wklej(img, p, 10, yb - p.height + 20)
    except FileNotFoundError:
        pass
    d = ImageDraw.Draw(img)
    for i, s_ in enumerate(("ZAKUPY", "Z DOWOZEM")):
        f = B.dopasuj(d, s_, 130, 720); B.tekst_cien(img, (680, 70 + i * 150), s_, f)
    d = ImageDraw.Draw(img)
    for i, s_ in enumerate(("Zamów wygodnie", "przez telefon lub stronę")):
        f = B.dopasuj(d, s_, 50, 640, "Bold"); y = 420 + i * 104
        d.rounded_rectangle((680, y, 680 + d.textlength(s_, font=f) + 64, y + 84), 42, fill=POM); d.text((712, y + 13), s_, font=f, fill=BIA)
    zapisz(img, out, "baner_f3")
    W, H = 1000, 710                                                     # „Witamy w” + znak sieci + „Bydgoszcz” (wzór)
    img = Image.new("RGBA", (W, H), (*BIA, 255)); d = ImageDraw.Draw(img)
    f = B.font(78, "Bold"); d.text((300 - d.textlength("Witamy w", font=f) / 2, 170), "Witamy w", font=f, fill=NIEB)
    napis = znak.crop((0, 0, max(1, znak.width - kolo.width + 4), znak.height))
    n = napis.resize((480, int(napis.height * 480 / napis.width)), Image.LANCZOS); img.paste(n, (300 - 240, 280))
    f = B.font(70, "Bold"); d.text((300 - d.textlength("Bydgoszcz", font=f) / 2, 300 + n.height + 30), "Bydgoszcz", font=f, fill=POM)
    k = kolo.resize((300, int(kolo.height * 300 / kolo.width)), Image.LANCZOS); img.paste(k, (790 - 150, 355 - k.height // 2))
    d.line((600, 60, 600, H - 60), fill=(226, 226, 222), width=4)
    zapisz(img, out, "market_witamy")
    W, H = 1800, 768                                                     # szyld nad drzwiami przychodni (napisy ze wzoru: teksty.json)
    img = Image.new("RGBA", (W, H), (250, 250, 248, 255)); d = ImageDraw.Draw(img)
    cx, cy, r = 260, H // 2, 210; d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=(22, 120, 70), width=34)
    d.ellipse((cx - r + 70, cy - r + 70, cx + r - 70, cy + r - 70), fill=(22, 120, 70))
    d.rectangle((cx - 28, cy - 100, cx + 28, cy + 100), fill=BIA); d.rectangle((cx - 100, cy - 28, cx + 100, cy + 28), fill=BIA)
    import json
    for s_, sz, wg, y in json.loads((Wl / "teksty.json").read_text(encoding="utf-8"))["nad_drzwiami"]:
        f = B.dopasuj(d, s_, sz, W - 600, wg); d.text((560, y), s_, font=f, fill=(30, 60, 50))
    zapisz(img, out, "przychodnia_drzwi_szyld")
    # tablica: nagłówek wycięty z lewej części szyldu właściciela (nazwa przychodni), na ciemnej zieleni
    nag = gora.crop((0, 0, int(gora.width * .6), gora.height))
    tablica(out, nag)


if __name__ == "__main__":
    tryb = sys.argv[1]
    if tryb == "jawne":
        o = Path(sys.argv[3]); o.mkdir(parents=True, exist_ok=True); jawne(sys.argv[2], o)
    elif tryb == "prywatne":
        o = Path(sys.argv[4]); o.mkdir(parents=True, exist_ok=True); prywatne(sys.argv[2], sys.argv[3], o)
    else:
        sys.exit(__doc__)
    print("ok", tryb)
