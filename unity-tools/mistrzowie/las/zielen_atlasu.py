#!/usr/bin/env python3
"""THE QUAD TRACK'S FOREST: the atlas's needles given back their green (owner 30.11.2026 01:03: "Drzewa, które tam widzisz,
zobacz jak one wyglądają. Szare są jakieś dziwne").

The scans' own needle maps, rendered under a neutral sky, came out olive (the pines' mean sRGB 63, 64, 39: hue ~60 deg,
little saturation) - in the game, lit from the sky through the region's haze, they read grey. A living Scots pine's crown is a
deep blue-green (hue ~105-125 deg). Only the needles are moved (pixels of hue 35-110 deg with some colour: not the bark, not
the dead twigs' grey), in HSV: the hue on by 28 deg towards green (to at most 128), the saturation x 1.35, the value x 1.06;
the bark and the alpha as they were. The colour under the transparent parts is graded the same (no fringe in the mips).

    python3 zielen_atlasu.py <atlas.png>          (in place; run once - it says so if the atlas already carries the mark)
"""
import sys

import numpy as np
from PIL import Image, PngImagePlugin

ZNAK = "braxhorn-zielen-igiel-20261130"


def zielen(rgb):
    """The needles' grade on an RGB array (0..1): (the graded colour, the needles' mask). 9.12: its own function, so
    atlas_podszytu.py grades the young trees' cards it adds the same way."""
    mx, mn = rgb.max(-1), rgb.min(-1); d = mx - mn
    h = np.zeros_like(mx)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    m = d > 1e-6
    hr = np.where(mx == r, ((g - b) / np.where(m, d, 1)) % 6, 0)
    hg = np.where(mx == g, (b - r) / np.where(m, d, 1) + 2, 0)
    hb = np.where(mx == b, (r - g) / np.where(m, d, 1) + 4, 0)
    h = np.where(mx == r, hr, np.where(mx == g, hg, hb)) * 60.0
    s = np.where(mx > 1e-6, d / np.where(mx > 1e-6, mx, 1), 0); v = mx
    igly = m & (h >= 35) & (h <= 110) & (s > .12)
    # the olive needles (the pines) moved the most, the firs' already green ones little: no lime
    h2 = np.where(igly, h + 26.0 * np.clip((95.0 - h) / 45.0, 0, 1), h)
    s2 = np.where(igly, np.clip(s * (1.0 + .3 * np.clip((.55 - s) / .3, 0, 1)), 0, 1), s)
    v2 = np.where(igly, np.clip(v * 1.06, 0, 1), v)
    c = v2 * s2; x = c * (1 - np.abs((h2 / 60.0) % 2 - 1)); mm = v2 - c
    k = (h2 // 60).astype(int) % 6
    out = np.zeros_like(rgb)
    for i, (rr, gg, bb) in enumerate(((c, x, 0), (x, c, 0), (0, c, x), (0, x, c), (x, 0, c), (c, 0, x))):
        sel = k == i
        for ch, val in enumerate((rr, gg, bb)):
            out[..., ch] = np.where(sel, (val if not isinstance(val, int) else 0) + mm, out[..., ch])
    return out, igly


def main(path):
    im = Image.open(path)
    if im.info.get("braxhorn") == ZNAK:
        print("ZIELEN already graded:", path); return
    a = np.asarray(im.convert("RGBA")).astype(np.float32) / 255.0
    rgb, alfa = a[..., :3], a[..., 3:]
    out, igly = zielen(rgb)
    wynik = np.concatenate([out, alfa], -1)
    meta = PngImagePlugin.PngInfo(); meta.add_text("braxhorn", ZNAK)
    Image.fromarray((np.clip(wynik, 0, 1) * 255 + .5).astype(np.uint8), "RGBA").save(path, pnginfo=meta, optimize=True)
    al = wynik[..., 3] > .5
    print("ZIELEN graded %s: needles %.1f %% of the opaque, mean sRGB %s -> %s" % (path, 100 * (igly & al).sum() / max(1, al.sum()),
          (rgb[al].mean(0) * 255).round(1), (out[al].mean(0) * 255).round(1)))


if __name__ == "__main__":
    main(sys.argv[1])
