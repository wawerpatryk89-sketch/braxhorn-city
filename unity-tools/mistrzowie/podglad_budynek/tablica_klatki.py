"""The TOP 10 board's frames painted for the acceptance (9.12): klatki.jsonl (the game's layout, BraxChampionsTablicaUklad,
every frame's shapes, texts and the owner's picture's push in - KontekstTablicy.Klatki) -> PNG pictures and an MP4 of the
pages turning. As the board's meshes draw them: the owner's picture first (scaled about its point as the material's tiling
and offset do), the shapes (rounded rectangles, circles, gradients, their alpha), then each letter as a quad of the game's own
atlas (build_tablica_atlas.py: Montserrat SemiBold, the owner's 10.11 premium typeface) at its advance plus the spacing, the
capitals' middle at y.

python3 tablica_klatki.py klatki.jsonl OUT_DIR ATLAS_DIR [szerokosc=1280] [stills: t1,t2,...] [--film] [--zdjecie=PNG]
    [--szablony=DIR (szablon_wyscig.png, szablon_okrazenie.png, szablon_skok.png: the owner's board, one a page)]
"""
import json
import os
import subprocess
import sys

import numpy as np
from PIL import Image, ImageDraw

W, H = 1920.0, 960.0
_maski = {}
_atlas = {}
_zdj = {}


def atlas(kat):
    if not _atlas:
        a = Image.open(os.path.join(kat, 'TablicaAtlas.png')).convert('RGBA')
        m = json.load(open(os.path.join(kat, 'TablicaAtlas.json'), encoding='utf-8'))
        _atlas.update(img=a, cap=m['cap'], spacja=m['spacja'], z={z['c']: z for z in m['znaki']})
    return _atlas


def maska(w, h, r, kolo):
    key = (w, h, round(r, 1), kolo)
    if key not in _maski:
        s = 4
        m = Image.new('L', (w * s, h * s), 0)
        d = ImageDraw.Draw(m)
        if kolo:
            d.ellipse([0, 0, w * s - 1, h * s - 1], fill=255)
        elif r > .5:
            d.rounded_rectangle([0, 0, w * s - 1, h * s - 1], radius=r * s, fill=255)
        else:
            d.rectangle([0, 0, w * s - 1, h * s - 1], fill=255)
        _maski[key] = np.asarray(m.resize((w, h), Image.LANCZOS)).astype(np.float32) / 255.0
    return _maski[key]


def zdjecie(img, sciezka, z, cx, cy):
    """The owner's picture over the whole screen, z times nearer about (cx, cy) as the material's tiling 1/z and offset
    c (1 - 1/z) show it."""
    if sciezka not in _zdj:
        _zdj[sciezka] = Image.open(sciezka).convert('RGB')
    src = _zdj[sciezka]
    s = 1.0 / z
    u0, v0 = cx * (1 - s), cy * (1 - s)                           # (v up)
    box = (u0 * src.width, (1 - (v0 + s)) * src.height, (u0 + s) * src.width, (1 - v0) * src.height)
    img.paste(src.resize(img.size, Image.LANCZOS, box=box), (0, 0))


def ksztalt(img, s, sk):
    x0, y0, x1, y1, r, kolo, poz, a, b = s[:9]
    skl, skp = (s[9], s[10]) if len(s) > 10 else (0, 0)
    if skl or skp:
        return czworokat(img, x0, y0, x1, y1, a, b, skl, skp, sk)
    X0, Y0, X1, Y1 = x0 * sk, y0 * sk, x1 * sk, y1 * sk
    ix0, iy0 = int(np.floor(X0)), int(np.floor(Y0))
    ix1, iy1 = int(np.ceil(X1)), int(np.ceil(Y1))
    w, h = ix1 - ix0, iy1 - iy0
    if w <= 0 or h <= 0:
        return
    a, b = np.array(a, np.float32), np.array(b, np.float32)
    if poz:
        t = np.clip((np.arange(w) + ix0 + .5 - X0) / max(X1 - X0, 1e-3), 0, 1)[None, :, None]
    else:
        t = np.clip((np.arange(h) + iy0 + .5 - Y0) / max(Y1 - Y0, 1e-3), 0, 1)[:, None, None]
    kol = a + (b - a) * t
    kol = np.broadcast_to(kol, (h, w, 4)).copy()
    kol[..., 3] *= maska(w, h, min(r * sk, w / 2, h / 2), bool(kolo))
    warstwa = Image.fromarray(np.clip(kol * 255 + .5, 0, 255).astype(np.uint8), 'RGBA')
    sx0, sy0 = max(0, -ix0), max(0, -iy0)
    sx1, sy1 = min(w, img.width - ix0), min(h, img.height - iy0)
    if sx1 <= sx0 or sy1 <= sy0:
        return                                                     # off the screen (a row sliding in or out)
    img.alpha_composite(warstwa.crop((sx0, sy0, sx1, sy1)), (ix0 + sx0, iy0 + sy0))


def czworokat(img, x0, y0, x1, y1, a, b, skl, skp, sk):
    """A rectangle with its left / right edges leaned about its middle (x more by skos for each point up), its colour top
    to bottom - as the board's mesh lays it."""
    ym = (y0 + y1) / 2
    pts = [(x0 + (ym - y0) * skl, y0), (x1 + (ym - y0) * skp, y0), (x1 + (ym - y1) * skp, y1), (x0 + (ym - y1) * skl, y1)]
    bx0, bx1 = min(p[0] for p in pts) * sk, max(p[0] for p in pts) * sk
    ix0, iy0, ix1, iy1 = int(np.floor(bx0)), int(np.floor(y0 * sk)), int(np.ceil(bx1)), int(np.ceil(y1 * sk))
    w, h = ix1 - ix0, iy1 - iy0
    if w <= 0 or h <= 0:
        return
    s4 = 4
    m = Image.new('L', (w * s4, h * s4), 0)
    ImageDraw.Draw(m).polygon([((px * sk - ix0) * s4, (py * sk - iy0) * s4) for px, py in pts], fill=255)
    m = np.asarray(m.resize((w, h), Image.LANCZOS)).astype(np.float32) / 255.0
    a, b = np.array(a, np.float32), np.array(b, np.float32)
    t = np.clip((np.arange(h) + iy0 + .5 - y0 * sk) / max((y1 - y0) * sk, 1e-3), 0, 1)[:, None, None]
    kol = np.broadcast_to(a + (b - a) * t, (h, w, 4)).copy()
    kol[..., 3] *= m
    lay = Image.fromarray(np.clip(kol * 255 + .5, 0, 255).astype(np.uint8), 'RGBA')
    img.alpha_composite(lay, (max(ix0, 0), max(iy0, 0)), (max(-ix0, 0), max(-iy0, 0)))


def napis(img, n, sk, kat):
    s, x, y, cap, odstep, wyr, c = n[:7]
    maxszer, pochyl = (n[7], n[8]) if len(n) > 8 else (0, 0)
    if not s:
        return
    at = atlas(kat)
    em = cap / at['cap']
    odst = odstep * em
    szer = sum((at['z'][ch]['adv'] if ch in at['z'] else at['spacja']) * em for ch in s) + odst * (len(s) - 1)
    if maxszer > 0 and szer > maxszer:
        f = maxszer / szer
        em, odst, cap, szer = em * f, odst * f, cap * f, maxszer
    if pochyl:
        # the text upright on its own layer, then leaned about its capitals' middle (as the board's quads are)
        warstwa = Image.new('RGBA', img.size, (0, 0, 0, 0))
        _litery(warstwa, s, x, y, cap, em, odst, szer, wyr, c, sk, at)
        yc = y * sk
        warstwa = warstwa.transform(img.size, Image.AFFINE, (1, pochyl, -pochyl * yc, 0, 1, 0), resample=Image.BICUBIC)
        img.alpha_composite(warstwa)
        return
    _litery(img, s, x, y, cap, em, odst, szer, wyr, c, sk, at)


def _litery(img, s, x, y, cap, em, odst, szer, wyr, c, sk, at):
    X = x if wyr == 0 else x - szer if wyr == 1 else x - szer / 2
    linia = y + cap * .5
    A = at['img']
    kol = np.array(c, np.float32)
    for i, ch in enumerate(s):
        if i > 0:
            X += odst
        z = at['z'].get(ch)
        if z is None:
            X += at['spacja'] * em
            continue
        gx0, gx1 = (X + z['x0'] * em) * sk, (X + z['x1'] * em) * sk
        gy0, gy1 = (linia - z['y1'] * em) * sk, (linia - z['y0'] * em) * sk
        ix0, iy0 = int(np.floor(gx0)), int(np.floor(gy0))
        w, h = int(np.ceil(gx1)) - ix0, int(np.ceil(gy1)) - iy0
        if w > 0 and h > 0:
            # the atlas's box of the letter, resampled onto the pixels it covers (as a quad's texture is)
            bx = (z['u0'] * A.width, (1 - z['v1']) * A.height, z['u1'] * A.width, (1 - z['v0']) * A.height)
            fx, fy = (bx[2] - bx[0]) / (gx1 - gx0), (bx[3] - bx[1]) / (gy1 - gy0)
            src = (bx[0] + (ix0 - gx0) * fx, bx[1] + (iy0 - gy0) * fy, bx[0] + (ix0 + w - gx0) * fx, bx[1] + (iy0 + h - gy0) * fy)
            alfa = np.asarray(A.resize((w, h), Image.BICUBIC, box=src)).astype(np.float32)[..., 3] / 255.0
            war = np.zeros((h, w, 4), np.float32); war[..., :3] = kol[:3]; war[..., 3] = alfa * kol[3]
            lay = Image.fromarray(np.clip(war * 255 + .5, 0, 255).astype(np.uint8), 'RGBA')
            sx0, sy0 = max(0, -ix0), max(0, -iy0)
            sx1, sy1 = min(w, img.width - ix0), min(h, img.height - iy0)
            if sx1 > sx0 and sy1 > sy0:
                img.alpha_composite(lay.crop((sx0, sy0, sx1, sy1)), (ix0 + sx0, iy0 + sy0))
        X += z['adv'] * em


SZABLONY = ('szablon_wyscig.png', 'szablon_okrazenie.png', 'szablon_skok.png')


def klatka(fr, szer, kat, zdj, szab=None):
    sk = szer / W
    img = Image.new('RGBA', (int(szer), int(round(H * sk))), (0, 0, 0, 255))
    if szab and fr.get('szablon'):
        cur, prev, alfa = fr['szablon']
        def obraz(i):
            key = ('sz', i, img.size)
            if key not in _zdj:
                _zdj[key] = Image.open(os.path.join(szab, SZABLONY[i])).convert('RGBA').resize(img.size, Image.LANCZOS)
            return _zdj[key]
        img.alpha_composite(obraz(prev))
        nowy = obraz(cur)
        if alfa < 1:
            nowy = nowy.copy(); nowy.putalpha(int(round(alfa * 255)))
        img.alpha_composite(nowy)
    elif zdj and fr.get('zdjecie'):
        z, cx, cy = fr['zdjecie']
        zdjecie(img, zdj, z, cx, cy)
    for s in fr['k']:
        ksztalt(img, s, sk)
    for n in fr['n']:
        napis(img, n, sk, kat)
    return img.convert('RGB')


def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    src, out, kat = args[0], args[1], args[2]
    szer = int(args[3]) if len(args) > 3 else 1280
    stills = [float(v) for v in args[4].split(',')] if len(args) > 4 and args[4] else []
    film = '--film' in sys.argv
    zdj = next((a.split('=', 1)[1] for a in sys.argv if a.startswith('--zdjecie=')), None)
    szab = next((a.split('=', 1)[1] for a in sys.argv if a.startswith('--szablony=')), None)
    os.makedirs(out, exist_ok=True)
    klatki = [json.loads(l) for l in open(src, encoding='utf-8')]
    for t in stills:
        fr = min(klatki, key=lambda f: abs(f['t'] - t))
        p = os.path.join(out, 'tablica_t%05.2f.png' % t)
        klatka(fr, 1920, kat, zdj, szab).save(p)
        print('STILL', p)
    if film:
        kd = os.path.join(out, 'klatki')
        os.makedirs(kd, exist_ok=True)
        for i, fr in enumerate(klatki):
            klatka(fr, szer, kat, zdj, szab).save(os.path.join(kd, '%04d.png' % i))
        mp4 = os.path.join(out, 'tablica_top10.mp4')
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', '30', '-i', os.path.join(kd, '%04d.png'), '-c:v', 'libx264',
                        '-preset', 'veryfast', '-crf', '18', '-pix_fmt', 'yuv420p', mp4], check=True)
        print('FILM', mp4)


if __name__ == '__main__':
    main()
