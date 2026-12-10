"""MIASTO MISTRZÓW - BRAXHORN PLAY: the console's pictures (10.12.2026 owner 05:14 "Tu masz menu konsoli, tak ma się wyświetlać i
ma być wybór gry, wybierasz grę i automatycznie się gra włącza i na joysticku grasz"; 05:15 "zrób zajebistą konsolę").
  - from HIS menu picture (made by GPT for him: BRAXHORN OS, the bull and BRAXHORN PLAY, the five covers, the button legend):
    the header band, the footer band, the five covers' art, their captions (genre icon and name), the tabs' icons - cut and
    scaled to the console's screen (960 x 540: his picture is 1672 x 941) -> OUT/wlasciciel/*.png, only into his encrypted
    pack braxhorn-mistrzowie-konsola-20261210 (--pack);
  - the menu's background (dark navy to black, a diagonal carbon weave, red light streaks in the corners as on his picture):
    drawn here -> OUT/publiczne/tlo_menu.png;
  - the console's fonts: Barlow Condensed (Google Fonts, SIL OFL 1.1) SemiBold and Bold Italic rasterised to atlases with
    their glyph tables (ASCII and the Polish letters) -> OUT/publiczne/czcionka_<name>.png + .txt.
The game (Assets/Mistrzowie/Konsola, BraxPlay*) draws everything else itself. Never starts Unity or a build.

    python3 konsola_grafika.py HIS_MENU.png FONTS_DIR OUT_DIR [--pack]
"""
import json
import math
import shutil
import subprocess
import sys
import tarfile
import tempfile
import hashlib
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = Path(__file__).resolve().parents[3]
W, H = 960, 540
S = W / 1672.0                                       # his picture -> the console's screen
PACK = "braxhorn-mistrzowie-konsola-20261210"
# his five covers' art and captions (his picture's pixels)
OKLADKI_X = (30, 371, 697, 1022, 1347)
OKLADKA_Y0, OKLADKA_Y1, OKLADKA_W = 307, 684, 296
PODPIS_Y0, PODPIS_Y1 = 690, 762
GRY = ("night_riders", "fighter", "speedway", "powerboat", "street_legends")
# the tabs' icons on his picture (centre x, centre y, half size)
IKONY = {"gry": (151, 219, 30), "osiagniecia": (430, 219, 30), "rankingi": (766, 219, 28), "zapisy": (1105, 219, 26),
         "ustawienia": (1389, 219, 28)}
ZNAKI = "".join(chr(c) for c in range(32, 127)) + "ĄĆĘŁŃÓŚŹŻąćęłńóśźż•×…–©°"
CZCIONKI = (("sb14", "BarlowCondensed-SemiBold.ttf", 14), ("sb18", "BarlowCondensed-SemiBold.ttf", 18),
            ("sb22", "BarlowCondensed-SemiBold.ttf", 22), ("sb28", "BarlowCondensed-SemiBold.ttf", 28),
            ("sb36", "BarlowCondensed-SemiBold.ttf", 36), ("sb52", "BarlowCondensed-SemiBold.ttf", 52),
            ("bi28", "BarlowCondensed-BoldItalic.ttf", 28), ("bi44", "BarlowCondensed-ExtraBoldItalic.ttf", 44),
            ("bi72", "BarlowCondensed-ExtraBoldItalic.ttf", 72), ("bi110", "BarlowCondensed-ExtraBoldItalic.ttf", 110))


def skaluj(im, w, h):
    return im.resize((max(1, round(w)), max(1, round(h))), Image.LANCZOS)


def wytnij(menu, out):
    out.mkdir(parents=True, exist_ok=True)
    im = Image.open(menu).convert("RGB")
    if im.size != (1672, 941):
        raise SystemExit("KONSOLA: his menu picture is %s, not 1672 x 941" % (im.size,))
    # the header (the console, BRAXHORN OS, the bull and BRAXHORN PLAY, the status icons) - its last 14 rows fade out
    gl = im.crop((0, 0, 1672, 176)).convert("RGBA"); gl = skaluj(gl, W, 176 * S)
    a = np.asarray(gl).copy(); n = 9
    for i in range(n): a[-n + i, :, 3] = int(255 * (1 - (i + 1) / (n + 1)))
    Image.fromarray(a).save(out / "naglowek.png")
    # the footer (A WYBIERZ, B WSTECZ, Y INFORMACJE O GRZE, X RANKINGI, the bull) - its first rows fade in
    st = im.crop((0, 808, 1672, 941)).convert("RGBA"); st = skaluj(st, W, 133 * S)
    a = np.asarray(st).copy()
    for i in range(n): a[i, :, 3] = int(255 * (i + 1) / (n + 1))
    Image.fromarray(a).save(out / "stopka.png")
    for i, g in enumerate(GRY):
        x = OKLADKI_X[i]
        skaluj(im.crop((x, OKLADKA_Y0, x + OKLADKA_W, OKLADKA_Y1)), OKLADKA_W * S * 1.12, (OKLADKA_Y1 - OKLADKA_Y0) * S * 1.12).save(out / ("okladka_%s.png" % g))
        skaluj(im.crop((x, PODPIS_Y0, x + OKLADKA_W, PODPIS_Y1)), OKLADKA_W * S, (PODPIS_Y1 - PODPIS_Y0) * S).save(out / ("podpis_%s.png" % g))
    # the tabs' icons: white on his tab -> a white mask (its brightness over his tab's), 28 px
    for k, (cx, cy, r) in IKONY.items():
        c = np.asarray(im.crop((cx - r, cy - r, cx + r, cy + r)).convert("RGB")).astype(float)
        jas = c.min(2) if k == "gry" else c.mean(2)                  # (his GRY tab is red: the white icon is bright in all three)
        tlo = np.percentile(jas, 35); alfa = np.clip((jas - tlo) / max(1, 235 - tlo), 0, 1)
        m = np.zeros(c.shape[:2] + (4,), np.uint8); m[..., :3] = 255; m[..., 3] = (alfa * 255).astype(np.uint8)
        skaluj(Image.fromarray(m), 30, 30).save(out / ("ikona_%s.png" % k))
    print("KONSOLA_WLASCICIEL", sorted(p.name for p in out.glob("*.png")), flush=True)


def tlo(out):
    """the menu's background: navy-black, a diagonal carbon weave, red streaks in the top corners and the bottom right"""
    y, x = np.mgrid[0:H, 0:W].astype(float)
    g = np.zeros((H, W, 3))
    t = y / H
    for k, (a, b) in enumerate(zip((10, 12, 18), (4, 5, 8))):
        g[..., k] = a * (1 - t) + b * t
    wz = ((np.floor((x + y) / 3) + np.floor((x - y) / 3)) % 2)            # the weave
    g += (wz[..., None] * 3.2)
    for cx, cy, r, s in ((0, 0, 260, 1), (W, 0, 260, 1), (W, H, 220, .7), (0, H, 200, .45)):
        d = np.hypot(x - cx, y - cy); f = np.clip(1 - d / r, 0, 1) ** 2 * s
        smuga = np.clip(1 - abs(((x - cx) * .7 + (y - cy)) % 46 - 23) / 6, 0, 1) * f
        g[..., 0] += 120 * f * .6 + 170 * smuga; g[..., 1] += 8 * f; g[..., 2] += 12 * f
    v = 1 - .35 * (((x / W - .5) * 2) ** 2 + ((y / H - .5) * 2) ** 2) / 2
    g *= v[..., None]
    out.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.clip(g, 0, 255).astype(np.uint8)).save(out / "tlo_menu.png")


def czcionki(fonty, out):
    out.mkdir(parents=True, exist_ok=True)
    for nazwa, plik, rozm in CZCIONKI:
        f = ImageFont.truetype(str(Path(fonty) / plik), rozm)
        asc, desc = f.getmetrics()
        pole, glify = [], []
        for ch in ZNAKI:
            l, t, r, b = f.getbbox(ch)
            glify.append((ch, l, t, max(1, r - l), max(1, b - t), f.getlength(ch)))
        # a row-packed atlas, 1 px apart
        szer = 512 if rozm < 40 else 1024
        x = y = wiersz = 0; miejsca = []
        for ch, l, t, w, h, adv in glify:
            if x + w + 2 > szer: x = 0; y += wiersz + 2; wiersz = 0
            miejsca.append((x + 1, y + 1)); x += w + 2; wiersz = max(wiersz, h)
        wys = 1 << math.ceil(math.log2(y + wiersz + 4))
        atlas = Image.new("L", (szer, wys), 0); d = ImageDraw.Draw(atlas)
        linie = ["czcionka %s %s %d ascent %d descent %d znakow %d" % (nazwa, plik, rozm, asc, desc, len(glify))]
        for (ch, l, t, w, h, adv), (px, py) in zip(glify, miejsca):
            d.text((px - l, py - t), ch, font=f, fill=255)
            linie.append("%d %d %d %d %d %d %d %.2f" % (ord(ch), px, py, w, h, l, t, adv))
        rgba = Image.merge("RGBA", (Image.new("L", atlas.size, 255),) * 3 + (atlas,))
        rgba.save(out / ("czcionka_%s.png" % nazwa))
        (out / ("czcionka_%s.txt" % nazwa)).write_text("\n".join(linie) + "\n", encoding="utf-8")
    shutil.copy2(Path(fonty) / "OFL.txt", out / "czcionki_OFL_BarlowCondensed.txt")
    print("KONSOLA_CZCIONKI", len(CZCIONKI), flush=True)


def sha256(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()


def spakuj(menu, out):
    wzor = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-lototo-20261116"
    pack = ROOT / "unity-city/Prywatne" / PACK; pack.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"): shutil.copy2(wzor / f, pack / f)
    skad = {p.name: p for p in sorted((Path(out) / "wlasciciel").glob("*.png"))}
    skad["zrodlo/menu_wlasciciela.png"] = Path(menu)
    with tempfile.TemporaryDirectory() as tmp:
        files = {rel: sha256(skad[rel]) for rel in sorted(skad)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files: t.add(skad[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(pack / "recipient.crt")], check=True)
        for old in pack.glob("part-*.cms"): old.unlink()
        data = cms.read_bytes(); parts = []; S9 = 90 * 1024 * 1024
        for i in range(0, len(data), S9):
            name = "part-%03d.cms" % (i // S9); (pack / name).write_bytes(data[i:i + S9])
            parts.append({"name": name, "bytes": len(data[i:i + S9]), "sha256": sha256(pack / name)})
        manifest = {"source": "owner 10.12.2026 05:14: his BRAXHORN PLAY console menu (made by GPT for him) - cut by konsola/konsola_grafika.py: the header, the footer, the five covers' art and captions, the tabs' icons; his original in zrodlo/ (never imported)",
                    "target": "Assets/Source/Mistrzowie/KonsolaWlasciciel (install_owner_media.py; BraxPlay* in Assets/Mistrzowie/Konsola)",
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": files,
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("KONSOLA_PACK %s: %d files" % (pack.relative_to(ROOT), len(files)), flush=True)


if __name__ == "__main__":
    if len(sys.argv) < 4: raise SystemExit(__doc__)
    menu, fonty, out = sys.argv[1], sys.argv[2], Path(sys.argv[3])
    wytnij(menu, out / "wlasciciel"); tlo(out / "publiczne"); czcionki(fonty, out / "publiczne")
    if "--pack" in sys.argv[4:]: spakuj(menu, out)
