#!/usr/bin/env python3
"""MIASTO MISTRZÓW - the city's own flag, BRAXHORN (owner 9.12.2026 19:47: "Tak, zrób Braxhorn ... nie żadnej ten. Znaczy Riva
... I tam jak są jakieś flagi, pamiętaj, każda flaga ma powiewać"). The ensign that replaces foreign flags on our boats and flies
from the city's staffs (BraxChampionsFlagi: waving in the vertex shader). 3:2, 1536 x 1024 RGBA (alpha 255: a plain rectangle):
  - a black field, lit like cloth (a little darker toward the fly and the edges), with the weave of Poly Haven's Stretch Poplin
    (CC0, diffuse 1k; three tiles across: its 29 cm tile on a ~0.9 m flag) at a few per cent of luminance;
  - a thin double gold border;
  - the GOLD BULL of the owner's entrance mural, as on the arena's banners (taken from the committed arena_flags.png, the black
    cell: keyed by its gold, the velvet behind it dropped);
  - BRAXHORN in Montserrat SemiBold (SIL OFL, the city's premium letters - unity-tools/mistrzowie/fonts), gold, tracked.
Output: unity-city/Assets/Source/Mistrzowie/Flagi/braxhorn_bandera.png (committed; its sources are in git or Poly Haven).

usage: make_flagi.py <stretch_poplin_diff_1k.jpg> [out.png]
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[3]
ARENA = ROOT / "unity-city/Assets/Source/Mistrzowie/ArenaFlags/arena_flags.png"
FONT = ROOT / "unity-tools/mistrzowie/fonts/Montserrat-SemiBold-latin.ttf"
OUT = ROOT / "unity-city/Assets/Source/Mistrzowie/Flagi/braxhorn_bandera.png"
W, H = 1536, 1024
GOLD_HI, GOLD_LO = np.array([250, 222, 140.]), np.array([176, 128, 44.])


def gold(mask):
    """a mask (L) filled with a vertical metallic gold gradient -> RGBA"""
    t = np.linspace(0, 1, mask.size[1])[:, None, None]
    band = .5 + .5 * np.cos(t * np.pi * 2.2 + .6)
    rgb = np.broadcast_to(GOLD_LO + (GOLD_HI - GOLD_LO) * band, (mask.size[1], mask.size[0], 3))
    return Image.fromarray(np.dstack([rgb, np.asarray(mask, np.float64)]).astype(np.uint8), "RGBA")


def byk():
    """the gold bull of the arena's black banner (cell 1 of arena_flags.png), its velvet keyed out"""
    src = Image.open(ARENA).convert("RGB").crop((512 + 40, 150, 1024 - 40, 420))
    a = np.asarray(src).astype(np.float64) / 255
    lum = a.mean(axis=2)
    alpha = np.clip((lum - .10) * 5.5, 0, 1)
    h, w = alpha.shape                                             # the leaves at the bottom corners off: an ellipse round the head
    yy, xx = np.mgrid[0:h, 0:w]
    e = ((xx - w * .5) / (w * .50)) ** 2 + ((yy - h * .36) / (h * .64)) ** 2
    alpha *= np.clip((1.12 - e) * 6, 0, 1)
    return Image.fromarray(np.dstack([np.asarray(src), alpha * 255]).astype(np.uint8), "RGBA")


def main(argv):
    if not argv:
        raise SystemExit(__doc__)
    poplin = Image.open(argv[0]).convert("L")
    out = Path(argv[1]) if len(argv) > 1 else OUT
    # the field: near-black cloth
    y, x = np.mgrid[0:H, 0:W]
    u, v = x / W, y / H
    shade = (1 - .22 * u) * (1 - .30 * ((v - .5) * 2) ** 2) * (1 - .10 * ((u - .4) * 2) ** 2)
    tile = poplin.resize((W // 3, int(W // 3 * poplin.size[1] / poplin.size[0])), Image.LANCZOS)
    weave = Image.new("L", (W, H))
    for ty in range(0, H, tile.size[1]):
        for tx in range(0, W, tile.size[0]):
            weave.paste(tile, (tx, ty))
    wv = np.asarray(weave, np.float64) / 255
    wv = (wv - wv.mean()) / max(1e-6, wv.std())
    base = np.array([20, 20, 23.])[None, None, :] * shade[..., None] * (1 + .06 * wv[..., None])
    img = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    # the double gold border
    rama = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(rama)
    d.rectangle((34, 34, W - 35, H - 35), outline=255, width=9)
    d.rectangle((58, 58, W - 59, H - 59), outline=255, width=3)
    img.alpha_composite(gold(rama))
    # the bull, centred, 42 % of the width
    b = byk()
    bw = int(W * .42); bh = int(b.size[1] * bw / b.size[0])
    b = b.resize((bw, bh), Image.LANCZOS)
    img.alpha_composite(b, ((W - bw) // 2, int(H * .37 - bh * .5)))
    # BRAXHORN: Montserrat SemiBold, caps up to 15 % of the height, tracked .14 of the cap
    cap = int(H * .15)
    font = ImageFont.truetype(str(FONT), int(cap / .70))
    s = "BRAXHORN"
    track = cap * .14
    tw = sum(font.getlength(c) for c in s) + track * (len(s) - 1)
    if tw > W * .64:                                               # no wider than 64 % of the flag
        cap = int(cap * W * .64 / tw); font = ImageFont.truetype(str(FONT), int(cap / .70)); track = cap * .14
        tw = sum(font.getlength(c) for c in s) + track * (len(s) - 1)
    m = Image.new("L", (W, H), 0)
    dm = ImageDraw.Draw(m)
    px, base_y = (W - tw) / 2, int(H * .82)
    for c in s:
        dm.text((px, base_y), c, font=font, fill=255, anchor="ls")
        px += font.getlength(c) + track
    cien = m.filter(ImageFilter.GaussianBlur(5)).point(lambda q: int(q * .75))
    img.alpha_composite(Image.merge("RGBA", [Image.new("L", (W, H), 0)] * 3 + [cien]))
    img.alpha_composite(gold(m))
    # a hairline under the bull, between it and the name
    linia = Image.new("L", (W, H), 0)
    ImageDraw.Draw(linia).rectangle((W * .5 - W * .14, int(H * .645), W * .5 + W * .14, int(H * .645) + 3), fill=255)
    img.alpha_composite(gold(linia))
    a = np.asarray(img).copy(); a[..., 3] = 255
    out.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(a, "RGBA").save(out, optimize=True)
    print("FLAGA_BRAXHORN", out, "%dx%d" % (W, H))


if __name__ == "__main__":
    main(sys.argv[1:])
