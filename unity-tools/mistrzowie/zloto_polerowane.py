"""PULS 2.12 03:22, owner ("tekstura z Poly Haven, jak masz złoto. Błyszczące się złoto prawdziwe, nie jakieś tam szare
matowe"): polished gold for the club's rails, frames, nosings and trims. Poly Haven has no polished or gold metal (its 25
metal scans are rusty, painted or corrugated), so it is made from one of them, Blue Metal Plate (CC0), as nero_marquina.py
makes the black marble from Marble Rock 02:
  - only the plate's seam-free middle panel (x 33..75.5 % of the scan) is used, mirrored once so it tiles again;
  - colour: the gold of real polished gold (sRGB 255, 205, 118), moved by at most +-6 % by the panel's own luminance - the
    faint wipes and scratches of the scan, never a pattern;
  - ARM: no occlusion, metallic 1, roughness .09..30 from the scan's own roughness (the scratches a little rougher): a
    mirror-like polish with the scan's micro-scratches;
  - normal: the scan's luminance, blurred, as a very low height field - micro-scratches only.
Deterministic. In: Textures/blue_metal_plate_diff_4k.jpg and blue_metal_plate_arm_4k.png (or, for the preview, the 1k
diffuse and roughness). Out: Textures/zloto_polerowane_diff_4k.jpg, _arm_4k.png, _nor_4k.png."""
from pathlib import Path
import hashlib
import sys
import numpy as np
from PIL import Image, ImageFilter, ImageOps

SRC_DIFF, SRC_ARM = 'blue_metal_plate_diff_4k.jpg', 'blue_metal_plate_arm_4k.png'
OUT = ('zloto_polerowane_diff_4k.jpg', 'zloto_polerowane_arm_4k.png', 'zloto_polerowane_nor_4k.png')
GOLD = np.array([255, 205, 118], dtype=np.float32)
X0, X1 = .33, .755


def panel(im, size):
    """The seam-free middle panel, mirrored once (tiles horizontally; the scan tiles vertically), resampled to size^2."""
    w, h = im.size
    c = im.crop((int(w * X0), 0, int(w * X1), h))
    m = Image.new(im.mode, (c.width * 2, h))
    m.paste(c, (0, 0)); m.paste(ImageOps.mirror(c), (c.width, 0))
    return m.resize((size, size), Image.LANCZOS)


def make(diff, rough, size):
    lum = np.asarray(ImageOps.autocontrast(panel(diff.convert('L'), size), cutoff=1), dtype=np.float32) / 255.
    r = np.asarray(ImageOps.autocontrast(panel(rough.convert('L'), size), cutoff=1), dtype=np.float32) / 255.
    col = np.clip(GOLD[None, None, :] * (.94 + .12 * lum)[:, :, None], 0, 255).astype(np.uint8)
    arm = np.stack([np.full_like(r, 255.), 23. + 53. * r, np.full_like(r, 255.)], -1).astype(np.uint8)
    hgt = np.asarray(panel(diff.convert('L'), size).filter(ImageFilter.GaussianBlur(1.5)), dtype=np.float32) / 255.
    s = 1.2 * size / 4096.
    dx = (np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)) * s
    dy = (np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)) * s
    n = np.stack([-dx, dy, np.ones_like(hgt)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    nor = ((n * .5 + .5) * 255).round().astype(np.uint8)
    return Image.fromarray(col, 'RGB'), Image.fromarray(arm, 'RGB'), Image.fromarray(nor, 'RGB')


def main(dest):
    dest = Path(dest)
    arm_src = Image.open(dest / SRC_ARM).convert('RGB').split()[1]          # the scan's roughness (ARM green)
    col, arm, nor = make(Image.open(dest / SRC_DIFF), arm_src, 4096)
    col.save(dest / OUT[0], quality=95, subsampling=0); arm.save(dest / OUT[1]); nor.save(dest / OUT[2])
    return [dict(file=f, sha256=hashlib.sha256((dest / f).read_bytes()).hexdigest(),
                 source='derived from Poly Haven blue_metal_plate (CC0), zloto_polerowane.py') for f in OUT]


def preview(tex):
    """The preview's 1k maps (render3d.js: <slug>_diff_1k.jpg, _nor_gl_1k.jpg, _rough_1k.jpg)."""
    tex = Path(tex)
    col, arm, nor = make(Image.open(tex / 'blue_metal_plate_diff_1k.jpg'), Image.open(tex / 'blue_metal_plate_rough_1k.jpg'), 1024)
    col.save(tex / 'zloto_polerowane_diff_1k.jpg', quality=95); nor.save(tex / 'zloto_polerowane_nor_gl_1k.jpg', quality=95)
    arm.split()[1].save(tex / 'zloto_polerowane_rough_1k.jpg', quality=95)


if __name__ == '__main__':
    if len(sys.argv) > 2 and sys.argv[1] == '--preview':
        preview(sys.argv[2])
    else:
        print(main(sys.argv[1]))
