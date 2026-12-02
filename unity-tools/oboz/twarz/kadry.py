import sys
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import numpy as np
from PIL import Image
import postacie as B, podglad as T
kto = sys.argv[1]; par = getattr(B, kto); out = sys.argv[2]
p, tex, P, UV, sw, tw = B.zbuduj(kto, par)
B.kolor_powiek(tw, tex)
print('ruchome', int((tw.w_jaw > .01).sum()), 'pełne', int((tw.w_jaw > .99).sum()), 'front mm', round(np.linalg.norm(tw.d_jaw, axis=1).max() * 1000, 1))
def warstwy(st):
    L = [(st['twarz'], UV, tex)]
    J = st['jama']; K = st['jama_kol']
    T3 = len(J) // 3
    for t in range(T3):
        pass
    # jama: kolor per trójkąt (średnia)
    kol = K.reshape(-1, 3, 3).mean(1)
    for t in range(T3):
        L.append((J[t * 3:t * 3 + 3], None, kol[t]))
    L.append((st['zeby'], None, tw.zeby['kol']))
    for (V, U, c), pw in zip(st['powieki'], tw.powieki):
        L.append((V, None, pw['kolor'], c.reshape(-1, 3).mean(1)))
    return L
c = np.array(par['srodek_twarzy'], float)
kadry = []
for jaw, blink in ((0, 0), (.6, 0), (1, 0), (0, 1)):
    st = tw.stan(jaw, blink)
    k = T.kamera(c + np.array([2.0, 0, 0]), c)
    kadry.append(T.renderuj(warstwy(st), k, .115, 460, 520))
for jaw, blink in ((0, 0), (1, 0)):
    st = tw.stan(jaw, blink)
    k = T.kamera(c + np.array([1.55, 0.08, 1.3]), c)
    kadry.append(T.renderuj(warstwy(st), k, .115, 460, 520))
W = Image.new('RGB', (460 * 3 + 12, 520 * 2 + 6), (255, 255, 255))
for i, im in enumerate(kadry):
    W.paste(im, ((i % 3) * 466, (i // 3) * 526))
W.save(out, quality=90)
