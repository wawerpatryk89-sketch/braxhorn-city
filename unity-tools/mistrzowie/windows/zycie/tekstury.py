"""Modele i tekstury mieszkańców do gry: jeden folder, dobra jakość, rozsądny rozmiar; odmiany strojów kąpielowych (@b…@f) z tych samych postaci.
Uruchomienie: python3 tekstury.py <folder przygotowanych postaci> <Assets/Windows/Modele/Zycie/Postacie>"""
import sys, os, json, shutil, numpy as np
from PIL import Image
from multiprocessing import Pool
Image.MAX_IMAGE_PIXELS = None
WE, WY = sys.argv[1], sys.argv[2]; PLAN = os.path.join(os.path.dirname(os.path.abspath(__file__)), *['..'] * 4, 'unity-city', 'Assets', 'Windows', 'Zycie', 'Resources', 'ZycieMM', 'plan.txt')
#          strój (obrót barwy)  skóra               włosy
ODM = {'b': (.55, (.90, .80, .72), (.42, .34, .30)), 'c': (.30, (.66, .52, .44), (.22, .20, .22)), 'd': (.80, (.97, .92, .88), (1.05, .62, .42)), 'e': (.45, (.80, .67, .58), (.55, .42, .33)), 'f': (.12, (1., .97, .95), (1.22, 1.2, 1.12))}
def hsv(a): return np.asarray(Image.fromarray(a).convert('HSV')).astype('f4') / 255
def barwa(a, m, d, s=1.):
    h = hsv(a); h[..., 0] = np.where(m, (h[..., 0] + d) % 1, h[..., 0]); h[..., 1] = np.where(m, np.clip(h[..., 1] * s, 0, 1), h[..., 1]); return np.asarray(Image.fromarray((h * 255).astype('u1'), 'HSV').convert('RGB'))
def mnoz(a, w, t): return np.clip(a * (1 - w[..., None] + w[..., None] * np.array(t, 'f4')), 0, 255).astype('u1')
def miekko(m, r): from PIL import ImageFilter; return np.asarray(Image.fromarray((m * 255).astype('u1')).filter(ImageFilter.GaussianBlur(r))).astype('f4') / 255
def odmiana(id, cz, a, o):
    d, sk, wl = ODM[o]; H, W = a.shape[:2]; y, x = np.mgrid[0:H, 0:W].astype('f4') / H; h = hsv(a)
    if id.startswith('ms_') and cz == 'body':
        st = (h[..., 0] > .78) & (h[..., 0] < .97) & (h[..., 1] > .45) if 'female' in id else (h[..., 0] > .5) & (h[..., 0] < .68) & (h[..., 1] > .3)
        if 'female' not in id: st |= (y < .145) & (y > .03) & (h[..., 2] < .35) & (h[..., 2] > .02)
        a = barwa(a, st, d) if 'female' in id else np.where(st[..., None], np.clip(a.astype('f4') * .5 + np.array(Image.new('HSV', (1, 1), (int(((d + .05) % 1) * 255), 190, 150)).convert('RGB').getpixel((0, 0)), 'f4') * .75 * (h[..., 2:3] + .35), 0, 255).astype('u1'), a)
        return mnoz(a, 1 - miekko(st, 2), sk)
    if id.startswith('ms_') and cz == 'head':
        tw = ((x - .5) / .20) ** 2 + ((y - .33) / .24) ** 2 < 1; oko = (y > .6) & (x < .36); w = (y < .44) & ~tw & ~(((x > .17) & (x < .29) | (x > .71) & (x < .83)) & (y > .28)) if 'female' in id else (y < .43) & ~(((x - .5) / .21) ** 2 + ((y - .36) / .25) ** 2 < 1) & ~(((x > .17) & (x < .29) | (x > .71) & (x < .83)) & (y > .30))
        w |= (x > .52) & (y > .66) & ('female' in id); w = miekko(w, 14); a = mnoz(a, w, wl); return mnoz(a, (1 - w) * ~oko, sk)
    if id.startswith('aqua'): return barwa(a, (h[..., 0] > .36) & (h[..., 0] < .56) & (h[..., 1] > .35), .52)
    if id.startswith('plazowiczka'): return barwa(a, (h[..., 1] > .54) & (h[..., 2] > .42) & ((h[..., 0] < .06) | (h[..., 0] > .97)), .56, .85)
    return a
def zapisz(a, f, maks, q):
    im = Image.fromarray(a) if isinstance(a, np.ndarray) else a
    if max(im.size) > maks: im = im.resize((maks * im.size[0] // max(im.size), maks * im.size[1] // max(im.size)), Image.LANCZOS)
    im.save(f, 'JPEG', quality=q, subsampling=0 if q >= 90 else 2)
def jeden(p):
    m, duze = p; id, o = (m.split('@') + [''])[:2]; s = f'{WE}/{id}/'; n = m.replace('@', '_odm_')
    if not o: shutil.copy(s + id + '.fbx', f'{WY}/{id}.fbx'); shutil.copy(s + 'dane.json', f'{WY}/{id}.json')
    if id.startswith('ms_'):
        for cz in ('body', 'head'):
            a = np.asarray(Image.open(s + cz + '_color.jpg').convert('RGB')); zapisz(odmiana(id, cz, a, o) if o else a, f'{WY}/{n}_{cz}_k.jpg', 2048, 90)
            if not o: zapisz(Image.open(s + cz + '_normal.jpg').convert('RGB'), f'{WY}/{id}_{cz}_n.jpg', 2048, 88)
        if not o and os.path.exists(s + 'opacity_color.png'): im = Image.open(s + 'opacity_color.png').convert('RGBA'); im.resize((1024, 1024), Image.LANCZOS).save(f'{WY}/{id}_wlosy.png')
        return m
    a = np.asarray(Image.open(s + 'Color.jpg').convert('RGB')); zapisz(odmiana(id, '', a, o) if o else a, f'{WY}/{n}_k.jpg', 4096 if duze else 2048, 90)
    if not o:
        zapisz(Image.open(s + 'Normal.jpg').convert('RGB'), f'{WY}/{id}_n.jpg', 2048, 88)
        if os.path.exists(s + 'Mimika.png'): shutil.copy(s + 'Mimika.png', f'{WY}/{id}_m.png')
    return m
if __name__ == '__main__':
    M = {}
    for l in open(PLAN, encoding='utf8'):
        f = l.split('|')
        if f[0] == 'O':
            for x in f[3:6]:
                if x: M[x] = M.get(x, False) or f[10] == 'zawodnik'
    for x in ('brax',): M[x] = False                                             # szkielet Braxa do pomiaru, sam Brax jest w mieście
    del M['brax']
    for x in ('postac_ad7aaa66', 'imprezowiczka_4bcf39de', 'ms_medical_female_01'): M[x] = False     # pasażerowie autobusu
    os.makedirs(WY, exist_ok=True)
    with Pool(2) as p: print(len([print(x, end=' ', flush=True) for x in p.imap_unordered(jeden, sorted(M.items(), key=lambda q: '@' in q[0]))]), 'modeli')
