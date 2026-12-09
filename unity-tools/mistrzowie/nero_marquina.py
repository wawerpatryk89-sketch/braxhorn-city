"""PULS 1.12 21:03, owner ("na tych stolikach czarny marmur by pasował ... z białymi dodatkami"): black marble with white
veins (a Nero Marquina) for the booths' tables. Poly Haven has no such slab, so it is made from one of its scans, Marble
Rock 02 (CC0): the luminance of its diffuse inverted - the dark cracks of the white rock become white veins - and the
darkest 55 % pressed to a deep black by a curve, the black lifted to (18, 17, 19) so it is a stone, never a hole. The normal
and ARM maps stay the scan's (the material flattens the normal and polishes it). Deterministic; it tiles as the scan does.
In: Textures/marble_rock_02_diff_4k.jpg. Out: Textures/nero_marquina_diff_4k.jpg."""
from pathlib import Path
import hashlib
import sys
from PIL import Image, ImageChops, ImageFilter, ImageOps

SRC = 'marble_rock_02_diff_4k.jpg'
OUT = 'nero_marquina_diff_4k.jpg'
BLACK = (18, 17, 19)


def curve():
    """The veins' curve: below 55 % of the inverted luminance black, above it rising (power 1.6) to white."""
    return [int(round(255 * max(0.0, (i / 255 - .55) / .45) ** 1.6)) for i in range(256)]


def make(im):
    v = ImageOps.invert(ImageOps.autocontrast(im.convert('L'), cutoff=2)).point(curve())
    chans = [v.point([int(round(b + i * (255 - b) / 255)) for i in range(256)]) for b in BLACK]
    return Image.merge('RGB', chans)


# THE BANK'S BLACK MARBLE (owner 8.12 23:51-23:54, the bank picture: "Zobacz, jaki ten na zdjęciu ten bank miał"): the same
# scan, but the picture's slab - a deep charcoal with thin, sparse grey veins, not PULS's bright white ones: only the darkest
# 28 % of the scan's cracks become veins, softened half a pixel, and they rise to a soft warm grey (92, 88, 82), never white;
# under them the scan's own low frequencies lift the black by a few levels (a polished slab has depth, not a flat black).
# PULS keeps its own map (make() above, untouched).
BANK_OUT = 'nero_bank_diff_4k.jpg'
BANK_BASE, BANK_VEIN, BANK_CLOUD = (24, 25, 29), (92, 88, 82), 9


def make_bank(im, thr=.69, pw=1.5):
    lum = ImageOps.autocontrast(im.convert('L'), cutoff=2)
    v = ImageOps.invert(lum).point([int(round(255 * max(0.0, (i / 255 - thr) / (1 - thr)) ** pw)) for i in range(256)])
    v = v.filter(ImageFilter.GaussianBlur(.6))
    cloud = lum.filter(ImageFilter.GaussianBlur(30)).point([int(round(i * BANK_CLOUD / 255)) for i in range(256)])
    out = Image.merge('RGB', [v.point([int(round(BANK_BASE[k] + i * (BANK_VEIN[k] - BANK_BASE[k]) / 255)) for i in range(256)]) for k in range(3)])
    return ImageChops.add(out, Image.merge('RGB', (cloud, cloud, cloud)))


def main_bank(dest):
    dest = Path(dest)
    out = dest / BANK_OUT
    make_bank(Image.open(dest / SRC)).save(out, quality=95, subsampling=0)
    return dict(file=BANK_OUT, sha256=hashlib.sha256(out.read_bytes()).hexdigest(), source='derived from Poly Haven marble_rock_02 (CC0), nero_marquina.py make_bank')


def main(dest):
    dest = Path(dest)
    out = dest / OUT
    make(Image.open(dest / SRC)).save(out, quality=95, subsampling=0)
    return dict(file=OUT, sha256=hashlib.sha256(out.read_bytes()).hexdigest(), source='derived from Poly Haven marble_rock_02 (CC0), nero_marquina.py')


if __name__ == '__main__':
    print(main(sys.argv[1]))
    print(main_bank(sys.argv[1]))
