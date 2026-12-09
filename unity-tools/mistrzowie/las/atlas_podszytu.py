#!/usr/bin/env python3
"""THE QUAD TRACK'S FOREST, ITS LAYERS (owner 9.12.2026 14:26: "I naokoło toru ma być ładny las zrobiony, pamiętaj, nie?"):
the forest's atlas of 24.11 (eight trees, 8 x 2 cells of 512 x 1024, graded by zielen_atlasu.py) given two more rows - the
undergrowth and the young wood, baked by wypal_drzewa.js from Poly Haven's own scans like the trees: ferns, grass tufts and
the half-grown spruces and pines of the forest's edge.

    python3 atlas_podszytu.py <las_atlas.png> <cards dir> <out png> <card>[:zielen] ...      (at most eight cards)

  - the trees' two rows kept byte for byte (the cells 0-15 the forest of 24.11 draws);
  - each new card down 2x, its cut-out's coverage kept, as atlas_lasu.py does (its own functions), in the cells 16-31;
  - ':zielen' - the young trees' needles graded as the grown trees' were (zielen_atlasu.zielen, the same formulas); the ferns
    and the grass keep their scans' own colour;
  - the colour pushed out under the transparent parts of the new rows (no mip level blends in black);
  - the atlas keeps the grade's mark.
Prints the C# table of the new cards (BraxChampionsLasKladow.Karty, after the eight trees)."""
import json
import os
import sys

import numpy as np
from PIL import Image, PngImagePlugin

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from atlas_lasu import CH, CW, KOL, WIER, pokrycie, wypelnij, zmniejsz  # noqa: E402
from zielen_atlasu import ZNAK, zielen  # noqa: E402


def main(atlas_in, src, out, karty):
    assert len(karty) * 2 <= KOL * WIER
    stary = Image.open(atlas_in)
    assert stary.info.get("braxhorn") == ZNAK, "the trees' atlas not graded (zielen_atlasu.py)"
    assert stary.size == (CW * KOL, CH * WIER), stary.size
    gora = np.asarray(stary.convert("RGBA"))
    nowe = np.zeros((CH * WIER, CW * KOL, 4), np.float32)
    wiersze = []
    for t, wpis in enumerate(karty):
        nazwa, _, opcja = wpis.partition(":")
        meta = json.load(open(os.path.join(src, nazwa + ".json")))
        for v, deg in enumerate((0, 90)):
            duze = np.asarray(Image.open(os.path.join(src, "%s_%d.png" % (nazwa, deg))).convert("RGBA"), np.float32) / 255.
            assert duze.shape[:2] == (CH * 2, CW * 2), (nazwa, duze.shape)
            male = zmniejsz(duze)
            k, cel = pokrycie(duze[..., 3], male[..., 3])
            male[..., 3] = np.minimum(male[..., 3] * k, 1.)
            if opcja == "zielen":
                male[..., :3], _ = zielen(male[..., :3])
            c = t * 2 + v
            x, y = (c % KOL) * CW, (c // KOL) * CH
            nowe[y:y + CH, x:x + CW] = male
            print("  %-16s %3d deg: cell %2d, coverage %.3f, alpha x%.2f %s" % (nazwa, deg, 16 + c, cel, k, opcja), file=sys.stderr)
        wiersze.append((nazwa, meta, 16 + t * 2))
    nowe = wypelnij(nowe)
    dol = np.clip(nowe * 255. + .5, 0, 255).astype(np.uint8)
    img = Image.fromarray(np.concatenate([gora, dol], 0), "RGBA")
    info = PngImagePlugin.PngInfo(); info.add_text("braxhorn", ZNAK)
    img.save(out, pnginfo=info, optimize=True)
    print("atlas", out, img.size, os.path.getsize(out) // 1024, "KB", file=sys.stderr)
    for nazwa, meta, c in wiersze:
        print('        new Karta("%s", %.2ff, %.2ff, %.2ff, %d),' % (nazwa, meta["height"], meta["frameH"], meta["minY"], c))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4:])
