#!/usr/bin/env python3
"""MIASTO MISTRZÓW - stajnia PRL: lżejsze wersje "z daleka" auta właściciela (2.12.2026 23:47 "żeby chodziło na telefonie
płynnie"; "Zrób tak, żeby było jak najlepiej"). Wersja bliska (KLUCZ.glb) NIE jest ruszana.

    BLENDER_PYTHON lody_auta.py KATALOG KLUCZ [--lod1 28000] [--lod2 N]

Czyta gotową wersję do gry KATALOG/KLUCZ.glb i zapisuje KLUCZ_lod1.glb (ok. 28 tys. trójkątów: dalej niż ok. 6 m od kamery)
- te same materiały i tekstury, te same węzły (koła, zawiasy), przód +z, opony na y = 0. Trzeci poziom (--lod2 N,
KLUCZ_lod2.glb) jest wyłączony: przy 8-9 tys. trójkątów auto z wielu części traciło szyby, drzwi i kształt kół (sprawdzone
na zdjęciach 2.12) - brzydkie auto z daleka nie wchodzi do gry.
Części spawane po pozycji przed uproszczeniem (bez szczelin na szwach UV), koła mają dolną granicę (1500 / 500 trójkątów na
koło), cieniowanie z własnych ścian (ostre powyżej 40 stopni).
W LOD2 znikają części mniejsze niż 6 cm (śruby, igły zegarów, szwy) - z 18 m nie widać ich wcale. Dopisuje liczby do
KLUCZ.json (trojkatyLod1, trojkatyLod2)."""
import json
import math
import re
import sys
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector

a = [x for x in sys.argv[1:] if not x.startswith("--")]
def opt(n, d):
    return int(sys.argv[sys.argv.index(n) + 1]) if n in sys.argv else d
KAT, KEY = Path(a[0]), a[1]
CEL1, CEL2 = opt("--lod1", 28000), opt("--lod2", 0)


def tri(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


def wczytaj():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(KAT / (KEY + ".glb")))
    return [o for o in bpy.context.scene.objects if o.type == "MESH"]


KOLO = re.compile(r"(wheel|_spin$|_axle$|_steer$)", re.I)


def kolo(o):
    """a part of a road wheel (its own name or a node above it), not the steering wheel"""
    while o is not None:
        if KOLO.search(o.name) and not re.search(r"steering", o.name, re.I): return True
        o = o.parent
    return False


def spawaj(me):
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.to_mesh(me); bm.free(); me.update()


def gladko(o):
    """the simplified part shaded from its own faces (the near car's split normals no longer fit), sharp over 40 degrees"""
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    try: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    except RuntimeError: pass
    for f in o.data.polygons: f.use_smooth = True
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40.0), keep_sharp_edges=False)


def uprosc(siatki, cel, kolo_min, bez_drobnicy):
    usun = []
    if bez_drobnicy:
        # a part's size in the world: its bound box through its world matrix
        for o in siatki:
            w = [o.matrix_world @ Vector(c) for c in o.bound_box]
            d = max(max(p[i] for p in w) - min(p[i] for p in w) for i in range(3))
            if d < 0.06: usun.append(o)
        for o in usun: bpy.data.objects.remove(o, do_unlink=True)
        siatki = [o for o in siatki if o not in usun]
    # the wheels keep a floor (a wheel collapsed to a few faces is the first thing seen from afar); the rest shares what is left
    kola = [o for o in siatki if kolo(o)]; reszta = [o for o in siatki if o not in kola]
    n_kol = sum(tri(o) for o in kola); n_reszty = sum(tri(o) for o in reszta)
    r_kol = min(1.0, max(cel * (n_kol / max(1, n_kol + n_reszty)), kolo_min * 4) / max(1, n_kol))
    r_reszty = min(1.0, max(1000, cel - n_kol * r_kol) / max(1, n_reszty))
    zrobione = set()
    for o in siatki:
        if o.data.name in zrobione: continue                                # four wheels share one mesh: once
        n = tri(o); ratio = r_kol if o in kola else r_reszty
        if n < 24 or ratio >= 1.0: zrobione.add(o.data.name); continue
        spawaj(o.data)
        # (a mesh several parts share is simplified through a stand-in and handed back to all of them)
        tmp = bpy.data.objects.new("tmp", o.data); bpy.context.scene.collection.objects.link(tmp)
        m = tmp.modifiers.new("d", "DECIMATE"); m.ratio = max(ratio, 12.0 / n); m.use_collapse_triangulate = True
        nowa = bpy.data.meshes.new_from_object(tmp.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        stara = o.data; nazwa = stara.name
        for u in [x for x in bpy.data.objects if x.data is stara and x is not tmp]: u.data = nowa
        bpy.data.objects.remove(tmp, do_unlink=True); nowa.name = nazwa; zrobione.add(nowa.name)
        gladko(o)
    return sum(tri(o) for o in siatki), len(usun)


def zapisz(plik):
    bpy.ops.object.select_all(action="DESELECT")
    bpy.ops.export_scene.gltf(filepath=str(plik), export_format="GLB", export_apply=False, export_animations=True, export_animation_mode="NLA_TRACKS",
                              export_image_format="AUTO", export_yup=True, export_normals=True, export_tangents=False, export_materials="EXPORT", export_cameras=False, export_lights=False)


dane = json.loads((KAT / (KEY + ".json")).read_text(encoding="utf-8"))
for nazwa, cel, kolo_min, drobnica in (("lod1", CEL1, 1500, False), ("lod2", CEL2, 500, True)):
    if cel <= 0: continue
    s = wczytaj(); przed = sum(tri(o) for o in s); po, usuniete = uprosc(s, cel, kolo_min, drobnica)
    zapisz(KAT / ("%s_%s.glb" % (KEY, nazwa)))
    dane["trojkaty" + nazwa.capitalize()] = po
    print("LODY %s %s: %d -> %d trójkątów%s" % (KEY, nazwa, przed, po, (", bez %d drobnych części" % usuniete) if usuniete else ""), flush=True)
(KAT / (KEY + ".json")).write_text(json.dumps(dane, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
