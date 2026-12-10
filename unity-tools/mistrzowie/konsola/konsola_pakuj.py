"""MIASTO MISTRZÓW - BRAXHORN PLAY: the console's pictures and fonts into its two data files (read by BraxPlayDane.cs, the same
in the game and in the previews):

  publiczne.dat   the fonts (Barlow Condensed, SIL OFL 1.1: czcionka_*.png + .txt) and the menu's background (drawn by
                  konsola_grafika.py) -> unity-city/Assets/StreamingAssets/Mistrzowie/Konsola/publiczne.dat (in the repository,
                  with the font's licence beside it)
  wlasciciel.dat  the owner's pictures: his menu's header and footer, the five covers and captions, the tabs' icons
                  (konsola_grafika.py cut them from his picture) and the cars photographed from his models
                  (konsola_auta.py, scaled to 320 px wide) -> only into his encrypted pack braxhorn-mistrzowie-konsola-20261210
                  (with his intro film as start.mp4), staged into StreamingAssets by install_owner_media.py

  "BXPLAY1\\0", int32 entries; each: int32 name bytes, name, int32 kind (0 picture: RGBA rows from the top, 1 text UTF-8),
  int32 w, int32 h, int32 data bytes, the data raw-deflated (zlib wbits -15).

    python3 konsola_pakuj.py OUT.dat DIR [DIR ...]      (a DIR named *auta*: its pictures scaled to 320 px wide)
Never starts Unity or a build.
"""
import struct
import sys
import zlib
from pathlib import Path

from PIL import Image


def deflate(b):
    c = zlib.compressobj(9, zlib.DEFLATED, -15)
    return c.compress(b) + c.flush()


def wpisy(katalogi):
    out = []
    for d in katalogi:
        d = Path(d)
        for p in sorted(d.glob("*.png")):
            im = Image.open(p).convert("RGBA")
            if "auta" in d.name and im.width > 320:
                im = im.resize((320, round(im.height * 320 / im.width)), Image.LANCZOS)
            out.append((p.stem, 0, im.width, im.height, im.tobytes()))
        for t in sorted(d.glob("czcionka_*.txt")):
            out.append((t.name, 1, 0, 0, t.read_text(encoding="utf-8").encode("utf-8")))
    return out


def zapisz(plik, katalogi):
    w = wpisy(katalogi)
    with open(plik, "wb") as f:
        f.write(b"BXPLAY1\0" + struct.pack("<i", len(w)))
        for nazwa, rodzaj, sz, wy, dane in w:
            n = nazwa.encode("utf-8"); z = deflate(dane)
            f.write(struct.pack("<i", len(n)) + n + struct.pack("<iiii", rodzaj, sz, wy, len(z)) + z)
    print("KONSOLA_DANE %s: %d wpisów, %.1f MB" % (plik, len(w), Path(plik).stat().st_size / 1e6), flush=True)
    return len(w)


if __name__ == "__main__":
    if len(sys.argv) < 3: raise SystemExit(__doc__)
    zapisz(sys.argv[1], sys.argv[2:])
