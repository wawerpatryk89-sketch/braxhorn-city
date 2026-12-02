"""OBÓZ — film mimiki do akceptacji właściciela: ruch ciała z Areny (akcja), twarz z kształtów; kamera prosto na twarz
(śledzi obrót głowy w każdej klatce), bez napisów; z bliska, potem z daleka.
  python3 film.py BRAX PREFIGHT_TALK wynik.mp4"""
import sys, os, subprocess
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import numpy as np
from PIL import Image
import postacie as B, podglad as T
kto, akcja, out = sys.argv[1], sys.argv[2], sys.argv[3]
par = getattr(B, kto)
p, tex, P, UV, sw0, tw = B.zbuduj(kto, par)
B.kolor_powiek(tw, tex)
S0 = T.macierze_skory(p, sw0); S0inv = np.linalg.inv(S0)
# najbliższy wierzchołek bazowy dla geometrii dodatkowej (te same wagi skóry)
from scipy.spatial import cKDTree
drzewo = cKDTree(P)
def najblizszy(V):
    return drzewo.query(V)[1]
ext = {'jama': najblizszy(tw.jama['V']), 'zeby': najblizszy(tw.zeby['V']), 'pw': [najblizszy(pw['V'] + pw['d']) for pw in tw.powieki]}
sc, cz, w = p.akcja(akcja)
dl = float(cz[-1]); fps = 25
rng = np.random.default_rng(7)
def mowa(t):
    # sylaby ~4.5/s, pauzy; amplituda 0.3–0.85
    if (t % 4.0) > 3.1: return 0.0
    f = 4.6
    faza = t * f
    k = int(faza); r = faza - k
    amp = 0.35 + 0.5 * ((np.sin(k * 12.9898) * 43758.5453) % 1)
    return amp * np.sin(np.pi * r) ** 1.4
def mrug(t):
    for t0 in (0.9, 3.4, 5.9, 8.1):
        d = t - t0
        if 0 <= d < 0.08: return d / 0.08
        if 0.08 <= d < 0.14: return 1.0
        if 0.14 <= d < 0.28: return 1 - (d - 0.14) / 0.14
    return 0.0
def poza(t):
    k = int(round((t % dl) / dl * (len(cz) - 1)))
    lok = p.lokal(akcja, k)
    return p.swiat(lok)
def przeksztalc(M, X):
    return np.einsum('vij,vj->vi', M[:, :3, :3], X) + M[:, :3, 3]
klatki = []
import tempfile
KLATKI = tempfile.mkdtemp(prefix='twarz-film-')
ujecia = [('blisko', 0.0, float(os.environ.get('FILM_BLISKO', '5.2'))), ('daleko', float(os.environ.get('FILM_BLISKO', '5.2')), float(os.environ.get('FILM_KONIEC', '9.0')))]
ujecia = [u for u in ujecia if u[2] > u[1]]
nr = 0
glowa0 = p.pozycja(sw0, 'Head')
SRODEK_TWARZY = np.array(par.get('srodek_twarzy', (0.12, 1.60, 0.0)))
wygl = {'przod': None, 'gora': None, 'sr': None}
for nazwa, t0, t1 in ujecia:
    for t in np.arange(t0, t1, 1 / fps):
        sw = poza(t)
        S = T.macierze_skory(p, sw)
        M = S @ S0inv
        st = tw.stan(mowa(t), mrug(t))
        twarz = przeksztalc(M, st['twarz'])
        L = [(twarz, UV, tex)]
        J = tw.jama; Z = tw.zeby
        jv = przeksztalc(M[ext['jama']], J['V'] + J['d'] * mowa(t))
        kol = J['kol'][J['tri']].mean(1)
        for i, tri in enumerate(J['tri']):
            L.append((jv[tri], None, kol[i]))
        zv = przeksztalc(M[ext['zeby']], Z['V'] + Z['d'] * mowa(t))
        L.append((zv[Z['tri']].reshape(-1, 3), None, Z['kol']))
        bl = mrug(t)
        for pw, ix in zip(tw.powieki, ext['pw']):
            V = przeksztalc(M[ix], pw['V'] + pw['d'] * bl)
            L.append((V[pw['tri']].reshape(-1, 3), None, pw['kolor'], pw['ciemn'][pw['tri']].mean(1)))
        # kamera prosto na twarz: kierunek przodu głowy w tej klatce (obrót kości Head względem spoczynku)
        Rh = sw[p.i('Head')][:3, :3] @ np.linalg.inv(sw0[p.i('Head')][:3, :3])
        przod = Rh @ np.array([1., 0, 0]); gora = Rh @ np.array([0, 1., 0])
        srodek = (sw[p.i('Head')] @ np.linalg.inv(sw0[p.i('Head')]) @ np.r_[SRODEK_TWARZY, 1])[:3]
        wygl['przod'] = przod if wygl['przod'] is None else wygl['przod'] * .6 + przod * .4
        wygl['gora'] = gora if wygl['gora'] is None else wygl['gora'] * .6 + gora * .4
        wygl['sr'] = srodek if wygl['sr'] is None else wygl['sr'] * .6 + srodek * .4
        if nazwa == 'blisko':
            f_ = wygl['przod'] / np.linalg.norm(wygl['przod'])
            k = T.kamera(wygl['sr'] + f_ * 2.5, wygl['sr'], wygl['gora'])
            im = T.renderuj(L, k, .12, 720, 720)
        else:
            cel = np.array([0, 1.0, 0])
            f_ = wygl['przod'].copy(); f_[1] = 0; f_ /= np.linalg.norm(f_)
            k = T.kamera(cel + f_ * 4, cel)
            im = T.renderuj(L, k, .62, 720, 720 * 2 // 2)
        im.save(os.path.join(KLATKI, '%04d.png' % nr)); nr += 1
    print(nazwa, 'gotowe', nr, flush=True)
subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', str(fps), '-i', os.path.join(KLATKI, '%04d.png'),
                '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '18', '-pix_fmt', 'yuv420p', out], check=True)
print('film', out)
