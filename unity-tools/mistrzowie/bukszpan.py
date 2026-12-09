"""THE BANK'S CLIPPED BOXWOOD (owner 8.12 23:54, the bank picture: the planters by the door hold a dense, clipped, fresh green
shrub). Poly Haven has no boxwood leaf texture; its Forest Leaves 03 scan (CC0) is a dense mat of small leaves - the right
structure, but the leaves are dry and brown, and a green tint over brown reads as mud. So the colour is made from the scan's
own luminance: each pixel's brightness laid on a boxwood gradient - the deep shade between the leaves (24, 40, 14), the leaf
(78, 112, 34), the sunlit leaf tips (168, 196, 86). The scan's normal and ARM maps stay (the leaves' relief). Deterministic.
In: Textures/forest_leaves_03_diff_4k.jpg. Out: Textures/bukszpan_diff_4k.jpg."""
from pathlib import Path
import hashlib
import sys
from PIL import Image, ImageOps

SRC = 'forest_leaves_03_diff_4k.jpg'
OUT = 'bukszpan_diff_4k.jpg'
STOPS = ((0, (24, 40, 14)), (128, (78, 112, 34)), (255, (168, 196, 86)))


def lut(k):
    out = []
    for i in range(256):
        for (a, ca), (b, cb) in zip(STOPS, STOPS[1:]):
            if i <= b:
                t = (i - a) / (b - a)
                out.append(int(round(ca[k] + (cb[k] - ca[k]) * t)))
                break
    return out


def make(im):
    lum = ImageOps.autocontrast(im.convert('L'), cutoff=1)
    return Image.merge('RGB', [lum.point(lut(k)) for k in range(3)])


def main(dest):
    dest = Path(dest)
    out = dest / OUT
    make(Image.open(dest / SRC)).save(out, quality=95, subsampling=0)
    return dict(file=OUT, sha256=hashlib.sha256(out.read_bytes()).hexdigest(), source='derived from Poly Haven forest_leaves_03 (CC0), bukszpan.py')


if __name__ == '__main__':
    print(main(sys.argv[1]))
