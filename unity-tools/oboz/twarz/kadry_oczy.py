"""Podgląd oczu (źrenice) — przód twarzy i zbliżenie oczu, otwarte i mrugnięcie. python3 kadry_oczy.py BRAX out.jpg"""
import sys
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import json
import numpy as np
from PIL import Image
import postacie as B, podglad as T, render2 as R2
kto = sys.argv[1]; out = sys.argv[2]
par = json.loads(json.dumps(getattr(B, kto)))
p, tex, P, UV, sw, tw = B.zbuduj(kto, par)
B.kolor_powiek(tw, tex)
_, N, _, _ = T.bind_pozycje(p)
c = np.array(par['srodek_twarzy'], float)
glowa = (P.reshape(-1, 3, 3).mean(1)[:, 1] > c[1] - .2)
gm = np.repeat(glowa, 3)


def warstwy(jaw, blink):
    st = tw.stan(jaw, blink)
    L = [dict(P=st['twarz'][gm], N=N[gm], UV=UV[gm], tex=tex)]
    L.append(dict(P=st['jama'], kol=st['jama_kol']))
    L.append(dict(P=st['zeby'], kol=tw.zeby['kol'], blysk=.1))
    for V, Z in st['zrenice']:
        L.append(dict(P=V, kol=Z, mnoz=np.full(len(V), 1.4 if Z.mean() > 128 else .6)))
    for (V, U, cc), pw in zip(st['powieki'], tw.powieki):
        L.append(dict(P=V, kol=pw['kolor'], mnoz=np.repeat(cc.reshape(-1, 3).mean(1), 3)))
    return L


oczy = np.mean([o['srodek'] for o in par['oczy']], 0)
kadry = []
ol, op = [np.array(o['srodek']) for o in sorted(par['oczy'], key=lambda o: o['srodek'][2])]
for jaw, blink, cel, pol, oko in ((0, 0, c, .115, [2, 0, 0]), (0, 0, oczy, .09, [2, 0, 0]), (0, 1, oczy, .09, [2, 0, 0]),
                                  (0, 0, ol, .045, [1.2, 0.1, -1.6]), (0, 0, op, .045, [1.2, 0.1, 1.6])):
    kadry.append(R2.renderuj(warstwy(jaw, blink), T.kamera(np.asarray(cel) + np.array(oko), cel), pol, 460, 500))
W = Image.new('RGB', (466 * len(kadry), 500), (255, 255, 255))
for i, im in enumerate(kadry):
    W.paste(im, (i * 466, 0))
W.save(out, quality=92)
print('zapisano', out)
