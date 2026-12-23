"""Szybki spis pliku .blend nowego Miasta R1. Tylko odczyt.

blender -b -Y --factory-startup PLIK.blend -P spis.py
Do logu: nazwy kolekcji, materiałów, postaci i liczby. Nigdy treść plików.
"""
import collections
from pathlib import Path

import bpy
import numpy as np

D = bpy.data
plik = Path(D.filepath)
TRI = {}


def tri(me):
    k = me.as_pointer()
    if k not in TRI:
        a = np.empty(len(me.polygons), np.int32)
        me.polygons.foreach_get('loop_total', a)
        TRI[k] = int((a - 2).sum()) if len(a) else 0
    return TRI[k]


INFO = {}
for o in D.objects:
    lo = hi = None
    n = 0
    if o.type == 'MESH' and o.data:
        n = tri(o.data)
        p = np.array(o.bound_box) @ np.array(o.matrix_world)[:3, :3].T + np.array(o.matrix_world)[:3, 3]
        lo, hi = p.min(0), p.max(0)
    INFO[o.as_pointer()] = (o.type, n, lo, hi, o.data.as_pointer() if o.data else 0, bool(o.hide_render))


def opis(obiekty):
    typy = collections.Counter(); t = 0; s = set(); ukr = 0; los, his = [], []
    for o in obiekty:
        typ, n, lo, hi, d, h = INFO[o.as_pointer()]
        typy[typ] += 1; ukr += h
        if typ == 'MESH':
            t += n; s.add(d); los.append(lo); his.append(hi)
    g = '' if not los else ' granice=%s..%s' % (np.min(los, 0).round().astype(int).tolist(), np.max(his, 0).round().astype(int).tolist())
    inne = {k: v for k, v in typy.items() if k != 'MESH'}
    return f"obiekty={sum(typy.values())} trojkaty={t} siatki={len(s)}{g}" + (f" ukryte={ukr}" if ukr else '') + (f" inne={inne}" if inne else '')


def pokaz(k, poziom, limit):
    if limit[0] <= 0:
        return
    if len(k.all_objects):
        limit[0] -= 1
        print(f"S {'  ' * poziom}{k.name!r}{' UKRYTA' if k.hide_render else ''} {opis(k.all_objects)}")
    if poziom < 3:
        for d in sorted(k.children, key=lambda c: c.name):
            pokaz(d, poziom + 1, limit)


print(f'S PLIK {plik.name} MB={plik.stat().st_size / 1e6:.0f} obiekty={len(D.objects)} siatki={len(D.meshes)} materialy={len(D.materials)} '
      f'obrazy={len(D.images)} akcje={len(D.actions)} szkielety={sum(o.type == "ARMATURE" for o in D.objects)}', flush=True)
for l in D.libraries:
    print('S BIBLIOTEKA', Path(l.filepath).name)
mod = collections.Counter(m.type for o in D.objects for m in o.modifiers)
print('S MODYFIKATORY', dict(mod))
print('S WLASCIWOSCI OBIEKTOW', dict(collections.Counter(k for o in D.objects for k in o.keys()).most_common(70)))
for klucz in ('Rola', 'Typ', 'Rodzaj'):
    c = collections.Counter(str(o[klucz]) for o in D.objects if klucz in o)
    if c:
        print('S', klucz.upper(), dict(c.most_common(70)))
for s in D.scenes:
    print(f'S SCENA {s.name!r} {opis(s.objects)}')
    limit = [230]
    for k in sorted(s.collection.children, key=lambda c: c.name):
        pokaz(k, 0, limit)

# Materiały: co trzeba przenieść do Unity
stat = collections.Counter(); wezly = collections.Counter(); natywne = collections.Counter(); klucze = collections.Counter()
for m in D.materials:
    klucze.update(m.keys())
    if m.get('materiał R1'):
        natywne[str(m['materiał R1'])] += 1; stat['natywny'] += 1
    if not m.node_tree:
        stat['bez węzłów'] += 1; continue
    wezly.update(n.type for n in m.node_tree.nodes)
    b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    stat['principled' if b else 'inny shader'] += 1
    if b:
        for w, e in (('Base Color', 'tekstura koloru'), ('Normal', 'normalna'), ('Roughness', 'mapa szorstkości'), ('Metallic', 'mapa metalu'), ('Alpha', 'mapa alfa'), ('Emission Color', 'mapa emisji')):
            if w in b.inputs and b.inputs[w].is_linked:
                stat[e] += 1
        stat['przezroczysty'] += b.inputs['Alpha'].default_value < .99
        stat['szkło'] += b.inputs['Transmission Weight'].default_value > .1
        stat['świeci'] += b.inputs['Emission Strength'].default_value > 0
print('S MATERIALY', dict(stat)); print('S WEZLY', dict(wezly.most_common(40))); print('S KLUCZE MATERIALOW', dict(klucze.most_common(20)))
print('S MATERIALY NATYWNE', len(natywne), sorted(natywne)[:400])
rozm = collections.Counter(f'{i.size[0]}x{i.size[1]}' for i in D.images if i.size[0])
print('S OBRAZY', dict(rozm.most_common(25)), 'spakowane', sum(bool(i.packed_file) for i in D.images), 'zewnętrzne', sum(not i.packed_file and not i.library and i.source == 'FILE' for i in D.images))

# Postacie: każdy szkielet z siatkami, kolekcją i animacją
wz = 0
for a in D.objects:
    if a.type != 'ARMATURE':
        continue
    dz = [o for o in D.objects if o.type == 'MESH' and (o.parent == a or any(m.type == 'ARMATURE' and m.object == a for m in o.modifiers))]
    ad = a.animation_data
    wz += 1
    if wz <= 160:
        print(f"S POSTAC {a.name!r} kosci={len(a.data.bones)} siatki={len(dz)} trojkaty={sum(INFO[o.as_pointer()][1] for o in dz)} "
              f"akcja={(ad.action.name if ad and ad.action else None)!r} nla={len(ad.nla_tracks) if ad else 0} "
              f"poz={[round(x) for x in a.matrix_world.translation]} kolekcje={[c.name for c in a.users_collection][:2]}")
print('S POSTACI', wz)
for a in list(D.actions)[:160]:
    print(f'S AKCJA {a.name!r} klatki={[round(x) for x in a.frame_range]}')
print('S KONIEC', plik.name, flush=True)
