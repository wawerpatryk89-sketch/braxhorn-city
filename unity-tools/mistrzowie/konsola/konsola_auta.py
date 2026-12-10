"""MIASTO MISTRZÓW - BRAXHORN PLAY / NIGHT RIDERS: the cars' pictures for the game (10.12.2026 owner 05:15 "stwórz te gry pod to,
nie? Zajebiste"). His cars as the city has them (the salon's HYPER GT and GRAN COUPÉ, the city's police, taxi and ambulance:
their packs' GLBs, front by their wheels "Wheel FL" / "Wheel RL") photographed from behind and a little above at night -
a cold blue sky light, a warm key light over them, red and cyan rim lights from the street, a shadow on the road (a shadow
catcher), the background transparent - turned a few degrees left and right (the game shows the turned one as the car
steers or changes lane); the rivals' HYPER GTs in other paints (their body paint, his material by its name, multiplied).
512 x 320 PNG -> OUT/<key>_<yaw>.png, only into his encrypted pack (his cars). Blender (bpy) only.

    python konsola_auta.py OUT_DIR
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

AUTA = (
    # key, GLB, yaws (deg), paint (linear RGB) or None, body material name hints
    ("gracz", "/tmp/auta_salon3/hypergt_bx10018.glb", (-24, -16, -8, 0, 8, 16, 24), None),
    ("rywal_czerwony", "/tmp/auta_salon3/hypergt_bx10018.glb", (-10, 0, 10), (.55, .02, .02)),
    ("rywal_bialy", "/tmp/auta_salon3/hypergt_bx10018.glb", (-10, 0, 10), (.8, .8, .82)),
    ("rywal_niebieski", "/tmp/auta_salon3/hypergt_bx10018.glb", (-10, 0, 10), (.02, .12, .6)),
    ("rywal_zielony", "/tmp/auta_salon3/hypergt_bx10018.glb", (-10, 0, 10), (.05, .45, .12)),
    ("rywal_coupe", "/tmp/auta_salon3/grancoupe_bx10019.glb", (-10, 0, 10), None),
    ("ruch_taxi", "/tmp/poj/pojazdy_miasta_01/taxi_bx10005.glb", (0,), None),
    ("ruch_policja", "/tmp/poj/pojazdy_miasta_01/policja_bx10001.glb", (0,), None),
    ("ruch_ambulans", "/tmp/poj/pojazdy_miasta_01/ambulans_bx10004.glb", (0,), None),
)
W, H = 512, 320


def scena():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.samples = 48; s.cycles.use_denoising = True
    s.render.resolution_x, s.render.resolution_y = W, H; s.render.film_transparent = True
    s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'
    s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'
    w = bpy.data.worlds.new('noc'); s.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (.06, .08, .16, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9
    def swiatlo(nazwa, typ, energia, kolor, loc, rot, rozm=2.0):
        d = bpy.data.lights.new(nazwa, typ); d.energy = energia; d.color = kolor
        if typ == 'AREA': d.size = rozm
        o = bpy.data.objects.new(nazwa, d); s.collection.objects.link(o); o.location = loc; o.rotation_euler = rot
    swiatlo('klucz', 'AREA', 700, (1, .9, .78), (1.5, -3, 6), (math.radians(30), math.radians(10), 0), 4)
    swiatlo('obrys_czerwony', 'AREA', 260, (1, .15, .2), (-4.5, 3, 1.4), (math.radians(90), 0, math.radians(-120)), 2)
    swiatlo('obrys_cyjan', 'AREA', 200, (.2, .8, 1), (4.5, 3, 1.4), (math.radians(90), 0, math.radians(120)), 2)
    swiatlo('tyl', 'AREA', 260, (.8, .85, 1), (0, -7, 2.5), (math.radians(70), 0, 0), 3)
    bpy.ops.mesh.primitive_plane_add(size=40); p = bpy.context.object; p.is_shadow_catcher = True
    return s


def auto(s, glb, farba):
    przed = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=glb)
    nowe = [o for o in bpy.data.objects if o not in przed]
    korzen = bpy.data.objects.new('auto', None); s.collection.objects.link(korzen)
    for o in nowe:
        if o.parent is None: o.parent = korzen
    bpy.context.view_layer.update()
    kola = {o.name: o.matrix_world.translation.copy() for o in nowe if "Wheel" in o.name}
    fl = next((v for k, v in kola.items() if "FL" in k), None); rl = next((v for k, v in kola.items() if "RL" in k), None)
    przod = (fl - rl) if fl is not None and rl is not None else Vector((0, 1, 0)); przod.z = 0; przod.normalize()
    # its front to +y (away from the camera behind it)
    kat = math.atan2(przod.x, przod.y); korzen.rotation_euler.z = kat
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in nowe if o.type == 'MESH' for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    korzen.location -= Vector(((lo.x + hi.x) * .5, (lo.y + hi.y) * .5, lo.z))
    if farba:
        # his body paint: the material on the most faces among the not-black, not-glass ones; its colour multiplied
        licz = {}
        for o in nowe:
            if o.type != 'MESH': continue
            for pg in o.data.polygons:
                m = o.data.materials[pg.material_index] if o.data.materials else None
                if m: licz[m.name] = licz.get(m.name, 0) + pg.area
        for nazwa, _ in sorted(licz.items(), key=lambda x: -x[1]):
            m = bpy.data.materials[nazwa]; b = m.node_tree.nodes.get("Principled BSDF") if m.node_tree else None
            if not b: continue
            n = nazwa.lower()
            if any(k in n for k in ("glass", "szk", "tire", "opon", "rubber", "black", "chrome", "light", "lamp", "rim", "interior")): continue
            inp = b.inputs["Base Color"]
            for l in list(inp.links): m.node_tree.links.remove(l)
            inp.default_value = (*farba, 1); b.inputs["Roughness"].default_value = .18; b.inputs["Metallic"].default_value = .55
            print("FARBA", nazwa, farba, flush=True)
            break
    return korzen, hi - lo


def main():
    out = Path(sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    tylko = [a.split("=", 1)[1] for a in sys.argv if a.startswith("--tylko=")]
    for key, glb, katy, farba in AUTA:
        if tylko and key not in tylko: continue
        s = scena(); korzen, wym = auto(s, glb, farba)
        cam = bpy.data.objects.new('aparat', bpy.data.cameras.new('aparat')); s.collection.objects.link(cam); s.camera = cam
        cam.data.type = 'ORTHO'
        # one scale for all its yaws (the game sizes the car by the picture): the widest it turns to, a margin
        szer = max(wym.x * math.cos(math.radians(k)) + wym.y * math.sin(math.radians(abs(k))) for k in (max(abs(k) for k in katy),) + (0,))
        cam.data.ortho_scale = max(szer * 1.08, wym.z * 1.7 * W / H, 2.6 * 1.08) if key.startswith("ruch") else max(szer * 1.08, wym.z * 1.7 * W / H)
        for k in katy:
            korzen.rotation_euler.z += 0  # (the car stays; the camera turns round it)
            a = math.radians(k); d = 12
            cam.location = Vector((math.sin(a) * d, -math.cos(a) * d, 2.6))
            cel = Vector((0, 0, wym.z * .48)); cam.rotation_euler = (cel - cam.location).to_track_quat('-Z', 'Y').to_euler()
            s.render.filepath = str(out / ("%s_%+03d.png" % (key, k)))
            bpy.ops.render.render(write_still=True)
            print("AUTO_SPRITE", key, k, flush=True)


if __name__ == "__main__":
    main()
