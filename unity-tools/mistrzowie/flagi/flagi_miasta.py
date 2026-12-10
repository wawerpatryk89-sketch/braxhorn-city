#!/usr/bin/env python3
"""MIASTO MISTRZÓW - the pictures of the city's waving flags (owner 9.12.2026 19:47: "każda flaga ma powiewać"; 10.12 02:44 "flagi
przed salonem samochodu, na przykład przed dyskoteką, jak są gdzieś jeszcze"): their cloth was a still mesh, now each flies
from its mast on BraxChampionsFlagi (the arena's waving shader). The pictures (Assets/Source/Mistrzowie/Flagi):
  - g1_granat.png, g1_czerwien.png, g1_biel.png: G1's flags, the colours they had (navy, red, white), plain cloth;
  - puls_baner.png: the discotheque's tall banner - its violet with the white pulse line as its LED line drew it, PULS in
    Montserrat SemiBold over it (no cheap lettering: the font the city's 3D letters use);
the cloth's weave from Poly Haven's Stretch Poplin (CC0), as braxhorn_bandera.png (make_flagi.py). The salon's and the quad
track's flags fly the BRAXHORN ensign itself. Never starts Unity, a build or a workflow.

    python3 flagi_miasta.py stretch_poplin_diff.jpg
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "unity-city/Assets/Source/Mistrzowie/Flagi"
FONT = ROOT / "unity-tools/mistrzowie/fonts/Montserrat-SemiBold-latin.ttf"
# G1's flag colours as its materials had them (BraxChampionsG1.Flag: navy .13/.26/.68, red 1.53/.13/.15 -> clipped, white)
G1 = {"g1_granat": (33, 66, 173), "g1_czerwien": (200, 30, 36), "g1_biel": (242, 242, 238)}
PULS_FIOLET = (72, 30, 110)
# the pulse line of PULS (BraxChampionsPuls.PulsKsztalt: (t down the banner 0..1, h sideways -1..1))
PULS_LINIA = [(0, 0), (.30, 0), (.36, -.55), (.42, .95), (.48, -.9), (.54, .45), (.58, 0), (1, 0)]


def tkanina(poplin, w, h, kolor):
    """a plain cloth: the colour, the weave's light and dark (+-9 %), a soft fold shading across"""
    tile = poplin.resize((max(64, w // 3), max(64, int(w // 3 * poplin.size[1] / poplin.size[0]))), Image.LANCZOS)
    weave = Image.new("L", (w, h))
    for yy in range(0, h, tile.size[1]):
        for xx in range(0, w, tile.size[0]):
            weave.paste(tile, (xx, yy))
    wv = np.asarray(weave, np.float32) / 255.
    wv = 1 + .18 * (wv - wv.mean())
    y, x = np.mgrid[0:h, 0:w]
    shade = (1 - .14 * (x / w)) * (1 - .10 * ((y / h - .5) * 2) ** 2)
    rgb = np.clip(np.array(kolor, np.float32)[None, None, :] * (wv * shade)[..., None], 0, 255)
    return Image.fromarray(rgb.astype(np.uint8), "RGB")


def main(argv):
    if not argv:
        raise SystemExit(__doc__)
    poplin = Image.open(argv[0]).convert("L")
    OUT.mkdir(parents=True, exist_ok=True)
    for nazwa, kolor in G1.items():
        im = tkanina(poplin, 1536, 1024, kolor)
        d = ImageDraw.Draw(im)                                            # a hem on the hoist (the sleeve on the mast)
        d.rectangle([0, 0, 34, 1023], fill=tuple(int(c * .82) for c in kolor))
        im.convert("RGBA").save(OUT / (nazwa + ".png"), optimize=True)
        print("FLAGA", nazwa, im.size, flush=True)
    W, H = 512, 1792
    im = tkanina(poplin, W, H, PULS_FIOLET)
    d = ImageDraw.Draw(im)
    pts = [(W * .5 + h * W * .32, H * (.16 + t * .62)) for t, h in PULS_LINIA]
    d.line(pts, fill=(250, 250, 255), width=26, joint="curve")
    font = ImageFont.truetype(str(FONT), 150)
    tw = d.textlength("PULS", font=font)
    d.text(((W - tw) / 2, H * .03), "PULS", font=font, fill=(250, 250, 255))
    d.rectangle([0, 0, 22, H - 1], fill=tuple(int(c * .8) for c in PULS_FIOLET))
    im.convert("RGBA").save(OUT / "puls_baner.png", optimize=True)
    print("FLAGA puls_baner", im.size, flush=True)


if __name__ == "__main__":
    main(sys.argv[1:])
