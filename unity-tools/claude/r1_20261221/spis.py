"""Spis zawartości pliku .blend miasta R1: kolekcje, obiekty, trójkąty, materiały, obrazy, biblioteki.

blender -b -Y --factory-startup PLIK.blend -P spis.py -- WYNIK.json

Tylko odczyt. Do logu trafiają nazwy kolekcji i liczby, nigdy treść plików. Pełny wykaz zostaje w WYNIK.json.
"""
import collections
import json
import sys
from pathlib import Path

import bpy
from mathutils import Vector

GLEBOKOSC = 3          # tyle poziomów kolekcji w logu
WIERSZY = 260          # limit wierszy logu na plik

plik = Path(bpy.data.filepath)
wynik = Path(sys.argv[sys.argv.index('--') + 1])


def trojkaty(mesh, pamiec={}):
    klucz = mesh.as_pointer()
    if klucz not in pamiec:
        pamiec[klucz] = sum(p.loop_total - 2 for p in mesh.polygons)
    return pamiec[klucz]


def opis(obiekty):
    typy = collections.Counter()
    siatki, materialy, modyfikatory = set(), set(), collections.Counter()
    tri = ukryte = z_biblioteki = 0
    lo, hi = Vector((1e9,) * 3), Vector((-1e9,) * 3)
    for o in obiekty:
        typy[o.type] += 1
        ukryte += bool(o.hide_render)
        z_biblioteki += bool(o.library)
        for m in o.modifiers:
            modyfikatory[m.type] += 1
        if o.type != 'MESH' or not o.data:
            continue
        siatki.add(o.data.as_pointer())
        tri += trojkaty(o.data)
        materialy.update(m.name for m in o.data.materials if m)
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            for i in range(3):
                lo[i], hi[i] = min(lo[i], w[i]), max(hi[i], w[i])
    return {
        'obiekty': sum(typy.values()), 'typy': dict(typy), 'ukryte': ukryte, 'z_biblioteki': z_biblioteki,
        'siatki': len(siatki), 'trojkaty': tri, 'materialy': len(materialy), 'modyfikatory': dict(modyfikatory),
        'granice_m': [[round(x) for x in lo], [round(x) for x in hi]] if siatki else None,
    }


def drzewo(kolekcja, poziom=0, sciezka=''):
    pelna = sciezka + ' > ' + kolekcja.name if sciezka else kolekcja.name
    yield poziom, pelna, kolekcja
    for d in sorted(kolekcja.children, key=lambda c: c.name):
        yield from drzewo(d, poziom + 1, pelna)


dane = {'plik': plik.name, 'bajty': plik.stat().st_size, 'sceny': [], 'biblioteki': [], 'kolekcje': []}
dane['biblioteki'] = [{'sciezka': l.filepath, 'jest': Path(bpy.path.abspath(l.filepath)).is_file()} for l in bpy.data.libraries]
dane['brakujace'] = sorted(c.name for c in bpy.data.collections if c.is_missing)
obrazy = [i for i in bpy.data.images if i.size[0]]
dane['obrazy'] = {'liczba': len(obrazy), 'spakowane': sum(bool(i.packed_file) for i in obrazy),
                  'mpx': round(sum(i.size[0] * i.size[1] for i in obrazy) / 1e6)}
dane['akcje'] = len(bpy.data.actions)
dane['szkielety'] = [o.name for o in bpy.data.objects if o.type == 'ARMATURE']
klucze = collections.Counter()
role = collections.Counter()
for o in bpy.data.objects:
    for k in o.keys():
        klucze[k] += 1
    if 'Rola' in o:
        role[str(o['Rola'])] += 1
dane['wlasciwosci'] = dict(klucze.most_common(60))
dane['role'] = dict(role.most_common(60))

print(f"R1_SPIS PLIK {plik.name} {plik.stat().st_size / 1e6:.0f} MB obrazy={dane['obrazy']} akcje={dane['akcje']} "
      f"szkielety={len(dane['szkielety'])}", flush=True)
for b in dane['biblioteki']:
    print('R1_SPIS BIBLIOTEKA', Path(b['sciezka']).name, 'jest' if b['jest'] else 'BRAK')
print('R1_SPIS WLASCIWOSCI', dane['wlasciwosci'])
print('R1_SPIS ROLE', dane['role'])
wiersze = 0
for scena in bpy.data.scenes:
    o = opis(scena.objects)
    dane['sceny'].append({'nazwa': scena.name, **o})
    print(f"R1_SPIS SCENA {scena.name!r} obiekty={o['obiekty']} typy={o['typy']} trojkaty={o['trojkaty']} siatki={o['siatki']} "
          f"materialy={o['materialy']} modyfikatory={o['modyfikatory']} granice={o['granice_m']}")
    for poziom, nazwa, k in drzewo(scena.collection):
        if poziom == 0:
            continue
        o = opis(k.all_objects)
        ukryta = bool(k.hide_render)
        dane['kolekcje'].append({'scena': scena.name, 'nazwa': nazwa, 'poziom': poziom, 'ukryta': ukryta, **o})
        if poziom <= GLEBOKOSC and wiersze < WIERSZY and o['obiekty']:
            wiersze += 1
            print(f"R1_SPIS {'   ' * (poziom - 1)}{k.name!r}{' UKRYTA' if ukryta else ''} obiekty={o['obiekty']} "
                  f"trojkaty={o['trojkaty']} siatki={o['siatki']} granice={o['granice_m']}"
                  + (f" typy={o['typy']}" if set(o['typy']) - {'MESH'} else ''))
luzne = [k for k in bpy.data.collections if k.name not in {c['nazwa'].split(' > ')[-1] for c in dane['kolekcje']}]
dane['poza_scena'] = [{'nazwa': k.name, 'obiekty': len(k.all_objects)} for k in luzne]
print('R1_SPIS POZA SCENA', len(luzne), [k.name for k in luzne][:40])
wynik.parent.mkdir(parents=True, exist_ok=True)
wynik.write_text(json.dumps(dane, ensure_ascii=False, indent=1), encoding='utf-8')
print('R1_SPIS KONIEC', plik.name, flush=True)
