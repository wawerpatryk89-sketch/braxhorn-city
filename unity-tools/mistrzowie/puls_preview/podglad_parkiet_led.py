"""One frame of R1's LED dance floor (shader Braxhorn/NovaParkiet) as a picture for the PULS preview.

The preview cannot run the shader, so this draws what it computes for one beat: 18 x 18 tiles of 1 m (PULS's floor, an 18 m square),
dark joints, each tile lit by the programme of that beat (0: a diagonal wave, 1: random tiles flashing, 2: rings from
the middle), the same formulas as Assets/Claude/Shaders/NovaParkiet.shader.

    python3 -I podglad_parkiet_led.py OUT.png BEAT
"""
import math
import sys

from PIL import Image

NX, NZ, PX = 18, 18, 60   # tiles across (X, 18 m) and along (Z, 18 m), pixels per tile
MOC = 1.25               # _Moc as NOVA's and PULS's floor
BAZA = (.025, .012, .035)   # _Baza: the dark glass under a tile (PULS: violet-black, no grey)


def fract(x):
    return x - math.floor(x)


def hsv(h):
    return tuple(min(1.0, max(0.0, abs(fract(h + o) * 6 - 3) - 1)) for o in (0.0, 2.0 / 3, 1.0 / 3))


def hash2(x, y):
    return fract(math.sin(x * 127.1 + y * 311.7) * 43758.5453)


def frame(beat):
    img = Image.new("RGB", (NX * PX, NZ * PX))
    px = img.load()
    faza, prog = fract(beat), math.floor(beat / 8.0)
    tryb = int(prog % 3)
    for ix in range(NX):
        for iz in range(NZ):
            cx, cz = ix + .5 - NX / 2, iz + .5 - NZ / 2
            if tryb == 0:
                w = ix + iz - beat * 2.0
                jas = max(0.0, min(1.0, .5 + .5 * math.sin(w * 1.2))) ** 3
                barwa = fract(prog * .17 + (ix + iz) * .03)
            elif tryb == 1:
                r = hash2(ix + math.floor(beat), iz + math.floor(beat))
                jas = (1.0 if r >= .62 else 0.0) * (1 - faza * .8)
                barwa = fract(r * 3.1 + prog * .23)
            else:
                d = math.hypot(cx, cz)
                jas = max(0.0, min(1.0, .5 + .5 * math.cos(d * 1.6 - beat * math.pi))) ** 4
                barwa = fract(prog * .29 + d * .05)
            kol = [c * jas * MOC for c in hsv(barwa)]
            for u in range(PX):
                fu = (u + .5) / PX
                for v in range(PX):
                    fv = (v + .5) / PX
                    fuga = 1.0 if (.04 <= fu <= .96 and .04 <= fv <= .96) else 0.0
                    dyf = 1 - .35 * max(abs(fu - .5) * 2, abs(fv - .5) * 2)
                    rgb = [BAZA[k] * (1 - fuga * .3) + kol[k] * fuga * dyf for k in range(3)]
                    px[ix * PX + u, (NZ - 1 - iz) * PX + (PX - 1 - v)] = tuple(int(255 * min(1.0, c) ** (1 / 2.2)) for c in rgb)
    return img


if __name__ == "__main__":
    frame(float(sys.argv[2])).save(sys.argv[1])
