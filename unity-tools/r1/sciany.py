"""Pomiar zamknięcia bloków: ściany, sufity, podłogi i elewacje. Tylko odczyt.

blender -b -Y --factory-startup R1_Bydgoszcz.blend -P sciany.py
Z punktów co 1 m na każdym piętrze: promień w dół, w górę i w 24 strony na wysokości 1,2 m. Promień, który opuszcza
obrys bloku bez trafienia, to brak przegrody. Osobno: promienie z zewnątrz w elewację.
"""
import collections
import math
import re

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

KIER = [Vector((math.cos(a), math.sin(a), 0)) for a in np.linspace(0, 2 * math.pi, 24, endpoint=False)]
DOL, GORA = Vector((0, 0, -1)), Vector((0, 0, 1))
SIATKI = [o for o in bpy.data.objects if o.type == 'MESH' and o.data and len(o.data.polygons) and not o.hide_render]


def obrys(o):
    m = np.array(o.matrix_world)
    p = np.array(o.bound_box) @ m[:3, :3].T + m[:3, 3]
    return p.min(0), p.max(0)


OBR = {o.name_full: obrys(o) for o in SIATKI}


def drzewo(lista):
    pkt, tri, zrodlo, baza = [], [], [], 0
    for n, o in enumerate(lista):
        me = o.data
        me.calc_loop_triangles()
        v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v)
        m = np.array(o.matrix_world)
        pkt.append(v.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3])
        t = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('vertices', t)
        tri.append(t.reshape(-1, 3) + baza); baza += len(me.vertices); zrodlo += [n] * len(me.loop_triangles)
    if not pkt:
        return None, zrodlo
    return BVHTree.FromPolygons(np.concatenate(pkt).tolist(), np.concatenate(tri).tolist()), zrodlo


def blok(kol):
    nazwa = kol.name.split('  /  ')[-1]
    swoje = [o for o in kol.all_objects if o.name_full in OBR]
    if not swoje:
        return None
    lo = np.min([OBR[o.name_full][0] for o in swoje], 0); hi = np.max([OBR[o.name_full][1] for o in swoje], 0)
    wokol = [o for o in SIATKI if (OBR[o.name_full][0] < hi + 3).all() and (OBR[o.name_full][1] > lo - 3).all()]
    bvh, zrodlo = drzewo(wokol)
    swoje_n = {o.name_full for o in swoje}
    suma = collections.Counter()
    for pietro in sorted(kol.children, key=lambda c: c.name):
        lp = [o for o in pietro.all_objects if o.name_full in OBR]
        if not lp:
            continue
        pod, _ = drzewo(lp)
        plo = np.min([OBR[o.name_full][0] for o in lp], 0); phi = np.max([OBR[o.name_full][1] for o in lp], 0)
        c = collections.Counter()
        for x in np.arange(plo[0] + .5, phi[0], 1.0):
            for y in np.arange(plo[1] + .5, phi[1], 1.0):
                # podłoga tego piętra: pierwsza powierzchnia patrzona z połowy wysokości kondygnacji
                hit = pod.ray_cast(Vector((x, y, plo[2] + 1.5)), DOL, 2.2)
                if hit[0] is None or hit[1].z < .7:
                    continue
                p = Vector((x, y, hit[0].z + 1.2))
                c['punkty'] += 1
                g = bvh.ray_cast(p, GORA, 4.5)
                if g[0] is None:
                    c['bez_sufitu'] += 1
                uciekly = 0
                for k in KIER:
                    h = bvh.ray_cast(p, k, 120)
                    if h[0] is None or not (lo[0] - 2.5 <= h[0].x <= hi[0] + 2.5 and lo[1] - 2.5 <= h[0].y <= hi[1] + 2.5):
                        uciekly += 1
                c['promienie'] += len(KIER); c['uciekly'] += uciekly
                c['punkty_otwarte'] += uciekly >= 6
        suma.update(c)
        if c['punkty'] and (c['bez_sufitu'] / c['punkty'] > .02 or c['uciekly'] / c['promienie'] > .05):
            print(f"W   {pietro.name}: punkty={c['punkty']} bez sufitu={100 * c['bez_sufitu'] / c['punkty']:.0f}% "
                  f"promienie na zewnątrz={100 * c['uciekly'] / c['promienie']:.0f}%")
    # elewacja z zewnątrz: siatka 1,5 m na czterech bokach
    e = collections.Counter(); czym = collections.Counter()
    sr = (lo + hi) / 2
    for os_, znak in ((0, 1), (0, -1), (1, 1), (1, -1)):
        d = Vector((0, 0, 0)); d[os_] = -znak
        inna = 1 - os_
        for a in np.arange(lo[inna] + .7, hi[inna], 1.5):
            for z in np.arange(lo[2] + 1, hi[2] - .5, 1.5):
                s = Vector((0, 0, float(z))); s[os_] = float((hi if znak > 0 else lo)[os_] + znak * 2.9); s[inna] = float(a)
                h = bvh.ray_cast(s, d, float(hi[os_] - lo[os_] + 6))
                e['wszystkie'] += 1
                if h[0] is None:
                    e['przelot'] += 1
                else:
                    o = wokol[zrodlo[h[2]]]
                    czym['wnętrze mieszkań' if o.name_full in swoje_n else 'elewacja'] += 1
    n = max(1, suma['punkty'])
    print(f"W BLOK {nazwa!r}: punkty={suma['punkty']} bez sufitu={100 * suma['bez_sufitu'] / n:.1f}% "
          f"promienie na zewnątrz={100 * suma['uciekly'] / max(1, suma['promienie']):.1f}% punkty otwarte={100 * suma['punkty_otwarte'] / n:.1f}% | "
          f"z zewnątrz: elewacja={100 * czym['elewacja'] / max(1, e['wszystkie']):.0f}% widać wnętrze={100 * czym['wnętrze mieszkań'] / max(1, e['wszystkie']):.0f}% "
          f"na wylot={100 * e['przelot'] / max(1, e['wszystkie']):.0f}%", flush=True)
    return suma


kol = [k for k in bpy.data.collections if re.match(r'Lokale  /  ', k.name) and len(k.children) >= 2]
print('W BLOKÓW', len(kol), flush=True)
raz = collections.Counter()
for k in sorted(kol, key=lambda c: c.name):
    w = blok(k)
    if w:
        raz.update(w)
print(f"W RAZEM punkty={raz['punkty']} bez sufitu={raz['bez_sufitu']} promienie={raz['promienie']} na zewnątrz={raz['uciekly']}")
# materiały i obiekty elewacji: gdzie w projekcie są ściany zewnętrzne tych bloków
for k in bpy.data.collections:
    if k.name.startswith(('BD  ·  01', 'BD  ·  02')):
        for o in list(k.objects)[:20]:
            if o.type == 'MESH':
                print('W ELEWACJA', repr(o.name), 'trojkaty', sum(len(p.vertices) - 2 for p in o.data.polygons), 'grupa', o.get('Grupa BYD2'), 'materiały', len(o.data.materials))
print('W KONIEC', flush=True)
