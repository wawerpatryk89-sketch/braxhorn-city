"""Podgląd ust v1 (Brax/Nyxa) do akceptacji: python3 kadry_usta.py BRAX out.jpg"""
import sys, time
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import json
import numpy as np
from PIL import Image
import postacie as B, podglad as T, render2 as R2
kto = sys.argv[1]; out = sys.argv[2]
par = json.loads(json.dumps(getattr(B, kto)))
t0 = time.time()
p, tex, P, UV, sw, tw = B.zbuduj(kto, par)
B.kolor_powiek(tw, tex)
_, N, _, _ = T.bind_pozycje(p)
c = np.array(par['srodek_twarzy'], float)
gm = np.repeat(P.reshape(-1, 3, 3).mean(1)[:, 1] > c[1] - .2, 3)


def warstwy(jaw, blink):
    st = tw.stan(jaw, blink)
    L = [dict(P=st['twarz'][gm], N=N[gm], UV=UV[gm], tex=tex)]
    L.append(dict(P=st['jama'], kol=st['jama_kol']))
    Z = tw.zeby
    kz = Z['kol'][Z['tri']].reshape(-1, 3) if np.ndim(Z['kol']) == 2 else Z['kol']
    L.append(dict(P=st['zeby'], kol=kz, blysk=.18))
    for V, K in st.get('dziasla', []):
        L.append(dict(P=V, kol=K, blysk=.08))
    for V, Zk in st.get('zrenice', []):
        L.append(dict(P=V, kol=Zk, mnoz=np.full(len(V), 1.4 if Zk.mean() > 128 else .6)))
    for (V, U, cc), pw in zip(st['powieki'], tw.powieki):
        L.append(dict(P=V, kol=pw['kolor'], mnoz=np.repeat(cc.reshape(-1, 3).mean(1), 3)))
    return L


q = par['usta']
usta = np.array([float(np.array(q['szew'])[:, 0].max()) - .005, q['y_szwu'] - .01, 0])
plan = [((0, 0), c, .115, [2, 0, 0]), ((.6, 0), c, .115, [2, 0, 0]), ((1, 0), c, .115, [2, 0, 0]), ((1, 0), c, .115, [1.4, .1, 1.4]),
        ((1, 0), usta, .05, [2, .2, 0]), ((.6, 0), usta, .05, [2, .1, .5]), ((1, 0), usta, .05, [1.2, .15, 1.6]), ((1, 0), c, .12, [.15, 0, 2])]
kadry = []
for (jaw, blink), cel, pol, oko in plan:
    kadry.append(R2.renderuj(warstwy(jaw, blink), T.kamera(np.asarray(cel) + np.array(oko), cel), pol, 440, 480))
    print('kadr', len(kadry), round(time.time() - t0), 's', flush=True)
Wd = Image.new('RGB', (446 * 4, 486 * 2), (255, 255, 255))
for i, im in enumerate(kadry):
    Wd.paste(im, ((i % 4) * 446, (i // 4) * 486))
Wd.save(out, quality=92)
print('zapisano', out)
