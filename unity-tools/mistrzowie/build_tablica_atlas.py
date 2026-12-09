#!/usr/bin/env python3
"""The TOP 10 board's letters (owner 9.12.2026: the board premium - no pixels, its picture sharp and animated): the region's
premium typeface (Montserrat SemiBold, SIL OFL 1.1, fonts/ - the owner's 10.11 rule "Globalnie zakaz tanich napisów": no
LegacyRuntime.ttf, no system fonts, docs/zasady/NAPISY_PREMIUM_ZAKAZ_TANICH_20261110.md) drawn once into an atlas for the
screen: every mark the board shows (capitals with the Polish ones, digits, the marks of times and days), each at 128 px to the
em with 12 px clear round it (its mipmaps never bleed into the next), white with its coverage in the alpha.
The board (BraxChampionsTablicaTop) lays each letter as a quad of the atlas on its screen, the mipmaps keeping it sharp and
calm from any distance (ZASADA-MIGOTANIE); the acceptance preview (podglad_budynek/tablica_klatki.py) paints from the same.

Written to unity-city/Assets/Source/Mistrzowie/TablicaAtlas.png and TablicaAtlas.json (the metrics in ems: each mark's
advance, its box over the baseline, its place in the atlas; the capitals' height), generated in CI (build_letter_kit.py calls
it), never committed.
"""
import json
import sys
from pathlib import Path

from fontTools.ttLib import TTFont
from PIL import Image, ImageDraw, ImageFont

FONT_DIR = Path(__file__).resolve().parent / 'fonts'
FONT_FILES = [FONT_DIR / 'Montserrat-SemiBold-latin.ttf', FONT_DIR / 'Montserrat-SemiBold-latin-ext.ttf']
for f in FONT_FILES + [FONT_DIR / 'OFL.txt']:
    if not f.exists():
        raise FileNotFoundError(f'Premium typeface missing: {f} (Montserrat, SIL OFL 1.1)')
BANNED_FONTS = ('dejavu', 'liberation', 'arial', 'freesans', 'helvetica')
assert not any(b in str(f).lower() for f in FONT_FILES for b in BANNED_FONTS)

CHARSET = ('ABCDEFGHIJKLMNOPQRSTUVWXYZ' 'ĄĆĘŁŃÓŚŹŻ' '0123456789' '.:·!-/+%()#')
EM, PAD, SZER = 128, 12, 1024
OUT = Path(__file__).resolve().parents[2] / 'unity-city/Assets/Source/Mistrzowie'

_tt = [TTFont(str(f)) for f in FONT_FILES]
_cmaps = [t.getBestCmap() for t in _tt]
_pil = [ImageFont.truetype(str(f), EM) for f in FONT_FILES]


def plik(c):
    for i, cm in enumerate(_cmaps):
        if ord(c) in cm:
            return i
    raise ValueError(f'mark {c!r} not in the premium typeface')


def zbuduj(out=OUT):
    upm = _tt[0]['head'].unitsPerEm
    cap = _tt[0]['OS/2'].sCapHeight / upm
    znaki, komorki = [], []
    for c in CHARSET:
        i = plik(c)
        t, f = _tt[i], _pil[i]
        adv = t['hmtx'][_cmaps[i][ord(c)]][0] / t['head'].unitsPerEm
        x0, y0, x1, y1 = f.getbbox(c, anchor='ls')                      # px, y down from the baseline
        w, h = int(x1 - x0), int(y1 - y0)
        img = Image.new('L', (w + 2 * PAD, h + 2 * PAD), 0)
        ImageDraw.Draw(img).text((PAD - x0, PAD - y0), c, font=f, fill=255, anchor='ls')
        komorki.append(img)
        znaki.append(dict(c=c, adv=round(adv, 5), x0=round(x0 / EM, 5), x1=round(x1 / EM, 5), y0=round(-y1 / EM, 5), y1=round(-y0 / EM, 5)))
    # the cells in rows (a shelf packer), the atlas's height a power of two
    x = y = wiersz = 0
    miejsca = []
    for img in komorki:
        if x + img.width > SZER:
            x, y, wiersz = 0, y + wiersz, 0
        miejsca.append((x, y)); x += img.width; wiersz = max(wiersz, img.height)
    wys = 1
    while wys < y + wiersz:
        wys *= 2
    atlas = Image.new('L', (SZER, wys), 0)
    for (px, py), img, z in zip(miejsca, komorki, znaki):
        atlas.paste(img, (px, py))
        # the glyph's own box in the atlas (u right, v up as Unity's), the padding left round it
        z.update(u0=round((px + PAD) / SZER, 6), u1=round((px + img.width - PAD) / SZER, 6),
                 v0=round(1 - (py + img.height - PAD) / wys, 6), v1=round(1 - (py + PAD) / wys, 6))
    rgba = Image.merge('RGBA', (Image.new('L', atlas.size, 255),) * 3 + (atlas,))
    out.mkdir(parents=True, exist_ok=True)
    rgba.save(out / 'TablicaAtlas.png')
    spacja = _tt[0]['hmtx'][_cmaps[0][ord(' ')]][0] / upm
    (out / 'TablicaAtlas.json').write_text(json.dumps(dict(kroj='Montserrat SemiBold (SIL OFL 1.1)', cap=round(cap, 5), spacja=round(spacja, 5), em=EM, znaki=znaki),
                                                      ensure_ascii=False), encoding='utf-8')
    print(f'TABLICA_ATLAS {len(znaki)} marks, {SZER}x{wys}, cap {cap:.3f} em -> {out}')
    return out / 'TablicaAtlas.png', out / 'TablicaAtlas.json'


if __name__ == '__main__':
    zbuduj(Path(sys.argv[1]) if len(sys.argv) > 1 else OUT)
