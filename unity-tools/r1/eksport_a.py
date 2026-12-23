"""Etap A: plik Blendera nowego Miasta R1 -> dane pośrednie (siatki, obiekty, materiały, tekstury, postacie).

blender -b -Y --factory-startup PLIK.blend -P eksport_a.py -- KATALOG
blender -b -Y --factory-startup -P eksport_a.py -- KATALOG --studio KATALOG_ORYGINALOW   (tylko lokalne zmiany z R1_Studio)

Jedyne źródło miasta. Nic nie jest dorabiane ani zastępowane: obiekt, którego nie da się przenieść, trafia do braki.json,
a etap B zatrzymuje build. Wynik jest prywatny (nigdy w logu ani w otwartym artefakcie).
Układ: Unity x = X*K, y = Z*K, z = Y*K (K = 1,294, jak w całej grze).
"""
import hashlib
import json
import struct
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix

K = 1.294
B = np.array([[1, 0, 0, 0], [0, 0, 1, 0], [0, 1, 0, 0], [0, 0, 0, 1]], np.float64)
D = bpy.data
arg = sys.argv[sys.argv.index('--') + 1:]
OUT = Path(arg[0]); (OUT / 'tekstury').mkdir(parents=True, exist_ok=True)
STUDIO = Path(arg[arg.index('--studio') + 1]) if '--studio' in arg else None
POMIN = ('00  /  Światło dzienne', 'R1  /  Kamery', 'P9  /  Ujęcia', '03  /  Podgląd', 'P9  /  Chodniki miejskie • widok')
braki = []


def wybierz():
    """Obiekty miasta: główna scena pliku bez kamer i świateł kontrolnych, każdy obiekt raz."""
    if STUDIO:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        with D.libraries.load(str(STUDIO / 'R1_Studio.blend'), link=True) as (src, dst):
            dst.collections = [c for c in src.collections if c.startswith('11  /  Zmiany')]
        assert len(dst.collections) == 1 and dst.collections[0], 'brak kolekcji zmian w R1_Studio'
        sc = bpy.context.scene; sc.collection.children.link(dst.collections[0]); nazwa = 'studio'
    else:
        sceny = [s for s in D.scenes if not s.name.startswith('Rozmowy')]
        sc = max(sceny, key=lambda s: len(s.objects)); bpy.context.window.scene = sc; nazwa = Path(D.filepath).stem
    bpy.context.view_layer.update()
    sciezki = {}

    def idz(k, s):
        if k.name.startswith(POMIN) or k.hide_render:
            return
        s = s + [k.name]
        for o in k.objects:
            if o.name_full not in sciezki or len(s) > len(sciezki[o.name_full][1]):
                sciezki[o.name_full] = (o, s)
        for d in k.children:
            idz(d, s)
    for o in sc.collection.objects:
        sciezki[o.name_full] = (o, [])
    for k in sc.collection.children:
        idz(k, [])
    return nazwa, sc, [sciezki[n] for n in sorted(sciezki)]


# ---------------- obrazy i materiały ----------------
obrazy = {}


def obraz(im):
    if im is None:
        return ''
    if im.name_full in obrazy:
        return obrazy[im.name_full]
    dane = im.packed_file.data if im.packed_file else None
    if dane is None and im.filepath:
        p = Path(bpy.path.abspath(im.filepath, library=im.library))
        dane = p.read_bytes() if p.is_file() else None
    ext = None
    if dane:
        ext = '.jpg' if dane[:2] == b'\xff\xd8' else '.png' if dane[:4] == b'\x89PNG' else None
    if ext is None:
        if not im.has_data and not im.size[0]:
            braki.append(['obraz', im.name]); obrazy[im.name_full] = ''; return ''
        tmp = OUT / 'tekstury/_tmp.png'; kopia = im.copy(); kopia.filepath_raw = str(tmp); kopia.file_format = 'PNG'; kopia.save()
        dane = tmp.read_bytes(); tmp.unlink(); ext = '.png'
    n = hashlib.sha256(dane).hexdigest()[:24] + ext
    f = OUT / 'tekstury' / n
    if not f.exists():
        f.write_bytes(dane)
    obrazy[im.name_full] = n
    return n


def lin(x):
    return x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4


def sledz(gniazdo, glebia=0):
    """Od gniazda w tył: (obraz, mnożnik koloru rgb, skala UV, rzut BOX). Szum i drobna korekta barwy nie zmieniają obrazu."""
    if not gniazdo.is_linked or glebia > 14:
        v = gniazdo.default_value
        return None, (list(v)[:3] if hasattr(v, '__len__') else [v] * 3), 1., 0.
    w = gniazdo.links[0].from_node
    if w.type == 'TEX_IMAGE':
        skala = 1.; box = 0.
        if w.inputs['Vector'].is_linked:
            m = w.inputs['Vector'].links[0].from_node
            if m.type == 'VECT_MATH' and m.operation in ('MULTIPLY', 'SCALE'):
                skala = float(m.inputs['Scale'].default_value if m.operation == 'SCALE' else m.inputs[1].default_value[0])
            elif m.type == 'MAPPING':
                skala = float(m.inputs['Scale'].default_value[0])
        if w.projection == 'BOX':
            box = skala; skala = 1.
        return w.image, [1., 1., 1.], skala, box
    if w.type in ('MIX_RGB', 'MIX'):
        we = [i for i in w.inputs if i.enabled and i.type == 'RGBA'][:2]
        if len(we) == 2:
            a, b = sledz(we[0], glebia + 1), sledz(we[1], glebia + 1)
            tryb = w.blend_type
            t = a if a[0] else b
            inny = b if t is a else a
            if tryb == 'MULTIPLY' and not inny[0]:
                f = w.inputs[0]; f = f.default_value if not f.is_linked else 1.
                return t[0], [x * (1 - f + f * y) for x, y in zip(t[1], inny[1])], t[2], t[3]
            if t[0]:
                return t
            f = w.inputs[0]; f = f.default_value if not f.is_linked else .5
            return None, [x * (1 - f) + y * f for x, y in zip(a[1], b[1])], 1., 0.
    if w.type == 'RGB':
        return None, list(w.outputs[0].default_value)[:3], 1., 0.
    wynik = None
    for i in w.inputs:
        if i.is_linked and i.type in ('RGBA', 'VALUE', 'VECTOR'):
            r = sledz(i, glebia + 1)
            if r[0] or wynik is None:
                wynik = r
            if r[0]:
                break
    return wynik or (None, [1., 1., 1.], 1., 0.)


def opis_materialu(m):
    d = {'nazwa': m.name, 'natywny': str(m.get('materiał R1', '')), 'kolor': [*m.diffuse_color][:3], 'alfa': 1., 'szorstkosc': float(m.roughness),
         'metal': float(m.metallic), 'emisja': [0., 0., 0.], 'tekstura': '', 'normalna': '', 'mapa_szorstkosci': '', 'mapa_emisji': '', 'skala': 1.,
         'box': 0., 'wycinanie': 0., 'dwustronny': not m.use_backface_culling}
    b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if m.node_tree else None
    if not b:
        return d
    im, kol, sk, box = sledz(b.inputs['Base Color'])
    d.update(tekstura=obraz(im) if im else '', kolor=[float(x) for x in kol], skala=float(sk), box=float(box))
    if not b.inputs['Roughness'].is_linked:
        d['szorstkosc'] = float(b.inputs['Roughness'].default_value)
    else:
        r = sledz(b.inputs['Roughness'])
        if r[0]:
            d['mapa_szorstkosci'] = obraz(r[0])
    if not b.inputs['Metallic'].is_linked:
        d['metal'] = float(b.inputs['Metallic'].default_value)
    n = b.inputs['Normal']
    if n.is_linked and n.links[0].from_node.type == 'NORMAL_MAP':
        r = sledz(n.links[0].from_node.inputs['Color'])
        if r[0]:
            d['normalna'] = obraz(r[0])
    a = b.inputs['Alpha']
    if a.is_linked:
        r = sledz(a)
        d['wycinanie'] = .5 if r[0] else 0.
        d['alfa'] = .999 if r[0] else float(r[1][0])
    else:
        d['alfa'] = float(a.default_value)
    if b.inputs['Transmission Weight'].default_value > .3 and d['alfa'] > .5:
        d['alfa'] = .3
    moc = float(b.inputs['Emission Strength'].default_value)
    if moc > 0 or b.inputs['Emission Strength'].is_linked:
        r = sledz(b.inputs['Emission Color']); moc = moc or 1.
        d['emisja'] = [float(x) * moc for x in r[1]]
        d['mapa_emisji'] = obraz(r[0]) if r[0] else ''
    if any(x.type == 'BSDF_TRANSPARENT' for x in m.node_tree.nodes) and d['alfa'] > .9:
        d['alfa'] = .5
    return d


# ---------------- siatki ----------------
def czytaj(dane, klucz, n, typ=np.float32):
    a = np.empty(len(dane) * n, typ); dane.foreach_get(klucz, a)
    return a.reshape(-1, n) if n > 1 else a


def siatka(me):
    """Wierzchołki rozdzielone na szwach: pozycja, normalna, uv0, uv1 (metry Blendera po zamianie osi) i trójkąty wg materiału."""
    me.calc_loop_triangles()
    tri = czytaj(me.loop_triangles, 'loops', 3, np.int32)[:, [0, 2, 1]]
    mat = czytaj(me.loop_triangles, 'material_index', 1, np.int32)
    vi = czytaj(me.loops, 'vertex_index', 1, np.int32)
    pos = czytaj(me.vertices, 'co', 3)[vi][:, [0, 2, 1]]
    nor = czytaj(me.corner_normals, 'vector', 3)[:, [0, 2, 1]]
    uv = [czytaj(me.uv_layers[i].data, 'uv', 2) if i < len(me.uv_layers) else np.zeros((len(pos), 2), np.float32) for i in range(2)]
    w = np.column_stack([pos, nor, *uv]).astype('<f4')
    zle = ~np.isfinite(w).all(1)
    if zle.any():
        w[zle] = 0
    _, pick, rev = np.unique(w.view('V40').ravel(), return_index=True, return_inverse=True)
    return w[pick], rev.ravel()[tri].astype('<i4'), mat


nazwa, scena, lista = wybierz()
deps = bpy.context.evaluated_depsgraph_get()
plik = open(OUT / 'siatki.bin', 'wb')
siatki, indeks, maty, mat_id, obiekty, swiatla, punkty, postacie = [], {}, [], {}, [], [], [], []


def material(m):
    k = m.name_full if m else ''
    if k not in mat_id:
        mat_id[k] = len(maty)
        maty.append(opis_materialu(m) if m else {'nazwa': '(brak materiału)', 'brak': True})
        if not m:
            braki.append(['material', 'siatka bez materiału'])
    return mat_id[k]


def wartosci(o):
    w = {}
    for k in o.keys():
        v = o[k]
        if isinstance(v, (int, float, str)) and k not in ('cycles',):
            w[k] = v
    return w


for o, s in lista:
    if o.hide_render:
        continue
    m = B @ np.array(o.matrix_world, np.float64) @ B
    m[:3, 3] *= K; m[:3, :3] *= K
    if o.type == 'LIGHT':
        l = o.data
        swiatla.append({'nazwa': o.name, 'typ': l.type, 'm': m.round(6).tolist(), 'kolor': list(l.color), 'moc': l.energy, 'kolekcje': s})
        continue
    if o.type == 'EMPTY':
        w = wartosci(o)
        if w:
            punkty.append({'nazwa': o.name, 'm': m.round(6).tolist(), 'dane': w, 'kolekcje': s})
        continue
    if o.type == 'ARMATURE':
        postacie.append({'nazwa': o.name, 'm': m.round(6).tolist(), 'kolekcje': s, 'siatki': [x.name for x in o.children_recursive if x.type == 'MESH']})
        continue
    if o.type not in ('MESH', 'FONT', 'CURVE', 'SURFACE', 'META'):
        continue
    skora = o.type == 'MESH' and any(x.type == 'ARMATURE' for x in o.modifiers)
    wlasna = o.type != 'MESH' or bool(o.modifiers)
    klucz = o.name_full if wlasna else o.data.name_full + '|' + '|'.join(sl.material.name_full if sl.link == 'OBJECT' and sl.material else '' for sl in o.material_slots)
    if klucz not in indeks:
        try:
            me = D.meshes.new_from_object(o.evaluated_get(deps), depsgraph=deps) if wlasna else o.data
        except RuntimeError as e:
            braki.append(['siatka', o.name + ': ' + str(e)[:80]]); continue
        if not me or not len(me.polygons):
            indeks[klucz] = -1
        else:
            w, t, mt = siatka(me)
            czesci = []
            poz = plik.tell(); plik.write(w.tobytes())
            for j in np.unique(mt):
                sl = o.material_slots[j].material if j < len(o.material_slots) else (me.materials[j] if j < len(me.materials) else None)
                ti = t[mt == j]; p2 = plik.tell(); plik.write(ti.tobytes()); czesci.append([material(sl), p2, int(len(ti))])
            indeks[klucz] = len(siatki)
            siatki.append({'nazwa': me.name if not wlasna else o.name, 'poz': poz, 'wierzcholki': int(len(w)), 'czesci': czesci})
        if wlasna and me:
            D.meshes.remove(me)
    if indeks[klucz] < 0:
        continue
    obiekty.append({'nazwa': o.name, 's': indeks[klucz], 'm': m.round(6).tolist(), 'kolekcje': s, 'dane': wartosci(o), 'skora': skora,
                    'ruch': bool(o.animation_data and o.animation_data.action)})
plik.close()
wynik = {'plik': nazwa, 'scena': scena.name, 'siatki': siatki, 'materialy': maty, 'obiekty': obiekty, 'swiatla': swiatla, 'punkty': punkty,
         'postacie': postacie, 'braki': braki}
(OUT / 'dane.json').write_text(json.dumps(wynik, ensure_ascii=False), encoding='utf-8')
tr = sum(c[2] for o in obiekty for c in siatki[o['s']]['czesci'])
print(f"A {nazwa}: obiekty={len(obiekty)} siatki={len(siatki)} trojkaty={tr} materialy={len(maty)} tekstury={len(set(obrazy.values()))} "
      f"swiatla={len(swiatla)} punkty={len(punkty)} szkielety={len(postacie)} braki={len(braki)} siatki_MB={(OUT / 'siatki.bin').stat().st_size / 1e6:.0f}", flush=True)
import collections
print('A BRAKI', dict(collections.Counter(b[0] for b in braki)), [b[1] for b in braki][:30])
