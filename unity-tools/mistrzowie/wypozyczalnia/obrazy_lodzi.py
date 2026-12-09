"""MIASTO MISTRZÓW - the rental office's pictures of our boats (owner 9.12.2026 18:13: "No jeszcze mógłbyś zrobić obrazki, nie?
Gdzieś tam na ścianach, jakie mamy łodzie i motorówki. Jachty."; 18:14 "skutery wodne, motorówki i jachty. Tak, ja będę później
więcej tych motorówek robił więcej"). Photographs of the very models that lie in the marina (Assets/Source/HarborBeach/Models,
CC BY 4.0 - CREDITS.md there): the jet ski (jetski_01, Jungle Jim), the motorboat (bateau_riva_boat, Configcars / maxipub), the
yacht (yacht, Sergei), each on the open sea in the afternoon sun, sitting in the water as in the marina (BraxChampionsHarbour:
.20 / .17 / .12 of the hull's height under the waterline), three quarters from the bow. 1536 x 1024 JPEG into
Assets/Source/Mistrzowie/Wypozyczalnia/obrazy/ (BraxChampionsWypozyczalnia frames them on the office's wall). A new boat
of his joins as one more line of LODZIE. Blender (bpy) only; never starts Unity, a build or a workflow.

    python obrazy_lodzi.py   (with the bpy module: /tmp/bpyenv/.venv/bin/python)
"""
import math
import os
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
MODELE = ROOT / "unity-city/Assets/Source/HarborBeach/Models"
OUT = ROOT / "unity-city/Assets/Source/Mistrzowie/Wypozyczalnia/obrazy"
# (picture, model, real length m, share of its height under water, camera: angle from the bow (deg), distance in lengths,
#  height over the water m, lens mm)
LODZIE = (
    ("skuter_wodny", "jetski_01.glb", 3.3, .20, 40, 1.95, 1.5, 50),
    ("motorowka", "bateau_riva_boat.glb", 8.5, .17, 36, 1.12, 2.8, 45),
    ("jacht", "yacht.glb", 24.0, .12, 34, 1.08, 6.0, 42),
)
W, H, PROBKI = 1536, 1024, 96
if os.environ.get('OBRAZY_PROBA'):                      # a quick look at the framing: small and noisy, into /tmp
    W, H, PROBKI = 768, 512, 16; OUT = Path('/tmp/obrazy_proba')


def scena():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.samples = PROBKI; s.cycles.use_denoising = True
    s.render.resolution_x, s.render.resolution_y = W, H
    s.render.image_settings.file_format = 'JPEG'; s.render.image_settings.quality = 92
    s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = -.35
    # the sky and the sun: the afternoon, from behind the camera's left
    w = bpy.data.worlds.new('niebo'); s.world = w; w.use_nodes = True; nt = w.node_tree
    sky = nt.nodes.new('ShaderNodeTexSky'); sky.sun_elevation = math.radians(32); sky.sun_rotation = math.radians(215)
    for k, v in (('air_density', .55), ('dust_density', .15), ('ozone_density', 1.4)):
        if hasattr(sky, k): setattr(sky, k, v)
    bg = nt.nodes['Background']; bg.inputs['Strength'].default_value = .3
    nt.links.new(sky.outputs['Color'], bg.inputs['Color'])
    sd = bpy.data.lights.new('slonce', 'SUN'); sd.energy = 4.2; sd.angle = math.radians(.6); sd.color = (1, .96, .9)
    so = bpy.data.objects.new('slonce', sd); s.collection.objects.link(so)
    so.rotation_euler = (math.radians(58), 0, math.radians(215 - 180))
    # the sea: a wide plane, deep blue-green, glossy, small waves from two noises in its bump
    bpy.ops.mesh.primitive_plane_add(size=4000)
    morze = bpy.context.object; morze.name = 'morze'
    m = bpy.data.materials.new('morze'); m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (.004, .03, .06, 1); b.inputs['Roughness'].default_value = .06
    b.inputs['IOR'].default_value = 1.333
    tc = t.nodes.new('ShaderNodeTexCoord'); mp = t.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (.9, 2.2, .9)
    n1 = t.nodes.new('ShaderNodeTexNoise'); n1.inputs['Scale'].default_value = 1.6; n1.inputs['Detail'].default_value = 8; n1.inputs['Roughness'].default_value = .62
    bump = t.nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .22; bump.inputs['Distance'].default_value = .5
    t.links.new(tc.outputs['Object'], mp.inputs['Vector']); t.links.new(mp.outputs['Vector'], n1.inputs['Vector'])
    t.links.new(n1.outputs['Fac'], bump.inputs['Height']); t.links.new(bump.outputs['Normal'], b.inputs['Normal'])
    morze.data.materials.append(m)
    return s


def lodz(s, plik, dlugosc, zanurzenie):
    przed = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(MODELE / plik))
    nowe = [o for o in bpy.data.objects if o not in przed]
    korzen = bpy.data.objects.new('lodz', None); s.collection.objects.link(korzen)
    for o in nowe:
        if o.parent is None:
            o.parent = korzen
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in nowe if o.type == 'MESH' for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    dl = hi - lo
    if dl.x > dl.y:                                     # its length along y (bow +y or -y: the camera finds the bow below)
        korzen.rotation_euler.z = math.pi / 2; bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in nowe if o.type == 'MESH' for c in o.bound_box]
        lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
        hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    sk = dlugosc / max(1e-4, hi.y - lo.y)
    korzen.scale = (sk, sk, sk); bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in nowe if o.type == 'MESH' for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    korzen.location -= Vector(((lo.x + hi.x) * .5, (lo.y + hi.y) * .5, lo.z + (hi.z - lo.z) * zanurzenie))
    bpy.context.view_layer.update()
    # the bow: the end whose cross-section is narrower near the top of the hull (a pointed bow, a broad transom)
    pts = [o.matrix_world @ v.co for o in nowe if o.type == 'MESH' for v in o.data.vertices]
    L = hi.y - lo.y
    def szer(znak):
        sel = [p.x for p in pts if znak * p.y > L * .38 and p.z > 0]
        return (max(sel) - min(sel)) if sel else 0
    return (1 if szer(1) < szer(-1) else -1), hi.z - lo.z, L


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for nazwa, plik, dlugosc, zanurzenie, kat, odl, wys, obiektyw in LODZIE:
        s = scena()
        dziob, h, L = lodz(s, plik, dlugosc, zanurzenie)
        a = math.radians(kat)
        oko = Vector((math.sin(a) * L * odl, dziob * math.cos(a) * L * odl, wys))
        cel = Vector((0, dziob * L * .04, h * .18))
        cd = bpy.data.cameras.new('aparat'); cd.lens = obiektyw
        cam = bpy.data.objects.new('aparat', cd); s.collection.objects.link(cam); s.camera = cam
        cam.location = oko; cam.rotation_euler = (cel - oko).to_track_quat('-Z', 'Y').to_euler()
        s.render.filepath = str(OUT / (nazwa + ".jpg"))
        bpy.ops.render.render(write_still=True)
        print("OBRAZ_LODZI", nazwa, plik, "%.1f m" % L, s.render.filepath, flush=True)


if __name__ == "__main__":
    main()
