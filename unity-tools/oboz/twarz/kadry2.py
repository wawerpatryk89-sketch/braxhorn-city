"""Podgląd mimiki v2 do akceptacji: python3 kadry2.py KROV out.jpg"""
import sys, json, time
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import numpy as np
from PIL import Image
import postacie2 as B2, podglad as T, render2 as R
kto = sys.argv[1]; out = sys.argv[2]
par = json.loads(json.dumps(getattr(B2, kto)))
t0 = time.time()
p, tex, P, UV, N, sw, tw = B2.zbuduj(kto, par)
print('budowa', round(time.time() - t0), 's; podzielone', len(tw.usuniete), '→', tw.ile_nowych, '; ruchome', int((tw.w_jaw > .01).sum()),
      '; otwarcie mm', round(float(np.linalg.norm(tw.d_jaw, axis=1).max() * 1000), 1), flush=True)
c = np.array(par['srodek_twarzy'], float)


def warstwy(jaw, blink):
    st = tw.stan(jaw, blink)
    Ps, Us, Ns = st['skora']
    g = np.repeat(Ps.reshape(-1, 3, 3).mean(1)[:, 1] > c[1] - .2, 3)
    L = [dict(P=Ps[g], UV=Us[g], N=Ns[g], tex=tex)]
    for V, U in st['wargi']:
        L.append(dict(P=V, UV=U, tex=tex, mnoz=np.full(len(V), .55)))
    for k in ('jama', 'jezyk'):
        V, K = st[k]; L.append(dict(P=V, kol=K))
    V, K = st['zeby']; L.append(dict(P=V, kol=K, blysk=.25))
    for V, K in st['dziasla']:
        L.append(dict(P=V, kol=K, blysk=.1))
    for (V, U, M), pw in zip(st['powieki'], tw.powieki):
        if tw.powieki_v1:
            L.append(dict(P=V, kol=pw['kolor'], mnoz=np.repeat(M.reshape(-1, 3).mean(1), 3)))
        else:
            L.append(dict(P=V, UV=U, tex=tex, mnoz=M))
    for V, Zk in st['zrenice']:
        L.append(dict(P=V, kol=Zk, mnoz=np.full(len(V), 1.4 if Zk.mean() > 128 else .6)))
    return L


usta = np.array([tw.linia[:, 0].max() - .01, par['usta']['y0'] - .008, 0])
oczy = np.mean([o['srodek'] for o in par['oczy']], 0)
plan = [((0, 0), c, .11, [2, 0, 0]), ((.5, 0), c, .11, [2, 0, 0]), ((1, 0), c, .11, [2, 0, 0]),
        ((0, 1), c, .11, [2, 0, 0]), ((1, 0), c, .11, [1.4, .1, 1.4]), ((1, 0), usta, .045, [2, .25, 0]),
        ((0, 1), oczy, .075, [2, 0, 0]), ((1, 0), c, .11, [.2, 0, 2])]
kadry = []
for (jaw, blink), cel, pol, oko in plan:
    kadry.append(R.renderuj(warstwy(jaw, blink), T.kamera(np.asarray(cel) + np.array(oko), cel), pol, 440, 480))
    print('kadr', len(kadry), round(time.time() - t0), 's', flush=True)
Wd = Image.new('RGB', (446 * 4, 486 * 2), (255, 255, 255))
for i, im in enumerate(kadry):
    Wd.paste(im, ((i % 4) * 446, (i // 4) * 486))
Wd.save(out, quality=92)
print('zapisano', out)
