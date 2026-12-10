"""MIASTO MISTRZÓW - photographs of BRAXHORN products for the owner's adverts (owner 10.12 06:09-06:15: "Może jakieś reklamy z
miasta, a tu muszą mieć zdjęcia od Ciebie", "To wyrenderuj zdjęcia i on to przerobi", "Czekam na zdjęcia ... on będzie tworzył
reklamy"). His own models (the GLBs he sent) on a dark studio floor that mirrors them, a warm key light, a cool fill and the
brand's red and blue rim lights; one or more models in a row; the camera at three quarters from the front, framing them all.
Blender (bpy) only; the pictures go to him, never into the public repository.

  python zdjecia_produktow.py -- ZADANIA.json OUT_DIR
ZADANIA.json: [{"nazwa": "konsola_zestaw", "pliki": ["a.glb", "b.glb"], "obrot": [0, 0], "kat": 35, "wys": 18}, ...]
"""
import bpy, json, math, sys
from mathutils import Vector

a = sys.argv[sys.argv.index("--") + 1:]
zadania = json.load(open(a[0])); out = a[1]
W, H, PROBKI = 1600, 900, 48


def czysc():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def materialy_sceny(s, rozmiar, z0):
    # the floor: dark lacquer, a soft mirror
    bpy.ops.mesh.primitive_plane_add(size=rozmiar * 30, location=(0, 0, z0))
    pod = bpy.context.object; m = bpy.data.materials.new("podloga"); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (.012, .013, .018, 1)
    b.inputs["Roughness"].default_value = .22; b.inputs["Metallic"].default_value = 0.0
    pod.data.materials.append(m)
    # the world: near black, a little blue
    w = bpy.data.worlds.new("swiat"); s.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (.010, .012, .020, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1.0


def swiatlo(nazwa, typ, poz, cel, moc, kolor, rozmiar):
    d = bpy.data.lights.new(nazwa, typ); d.energy = moc; d.color = kolor
    if typ == 'AREA': d.size = rozmiar
    o = bpy.data.objects.new(nazwa, d); bpy.context.scene.collection.objects.link(o); o.location = poz
    o.rotation_euler = (Vector(cel) - Vector(poz)).to_track_quat('-Z', 'Y').to_euler()
    return o


def wczytaj(plik):
    przed = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=plik)
    nowe = [o for o in bpy.data.objects if o not in przed]
    korzen = bpy.data.objects.new("korzen", None); bpy.context.scene.collection.objects.link(korzen)
    for o in nowe:
        if o.parent is None: o.parent = korzen
    bpy.context.view_layer.update()
    return korzen, [o for o in nowe if o.type == 'MESH']


def granice(siatki):
    lo = Vector((1e9, 1e9, 1e9)); hi = Vector((-1e9, -1e9, -1e9))
    for o in siatki:
        for c in o.bound_box:
            p = o.matrix_world @ Vector(c)
            lo = Vector((min(lo.x, p.x), min(lo.y, p.y), min(lo.z, p.z))); hi = Vector((max(hi.x, p.x), max(hi.y, p.y), max(hi.z, p.z)))
    return lo, hi


for z in zadania:
    czysc(); s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.samples = PROBKI; s.cycles.use_denoising = True; s.cycles.device = 'CPU'
    s.render.resolution_x, s.render.resolution_y = W, H; s.render.image_settings.file_format = 'JPEG'; s.render.image_settings.quality = 92
    s.view_settings.view_transform = 'AgX' if 'AgX' in [v.identifier for v in bpy.types.ColorManagedViewSettings.bl_rna.properties['view_transform'].enum_items] else 'Filmic'
    s.view_settings.look = 'None'; s.view_settings.exposure = -1.7
    # the models in a row, each on the floor (z 0), its turn about the vertical, a gap between them
    rzad = []
    for i, plik in enumerate(z["pliki"]):
        k, siatki = wczytaj(plik)
        k.rotation_euler.z = math.radians((z.get("obrot") or [0] * 9)[i] if i < len(z.get("obrot") or []) else 0)
        bpy.context.view_layer.update()
        lo, hi = granice(siatki); rzad.append((k, siatki, lo, hi))
        print("ZDJ_MODEL", z["nazwa"], plik.split("/")[-1], "wym %.2f x %.2f x %.2f" % tuple(hi - lo), flush=True)
    x = 0.0; gap = max(max((hi - lo).x for _, _, lo, hi in rzad) * .18, .02)
    for k, siatki, lo, hi in rzad:
        k.location.x += x - lo.x; k.location.y += -(lo.y + hi.y) * .5 + (z.get("przesun_y") or 0); k.location.z += -lo.z
        x += (hi - lo).x + gap
    bpy.context.view_layer.update()
    wszystkie = [o for _, si, _, _ in rzad for o in si]
    lo, hi = granice(wszystkie); srodek = (lo + hi) * .5
    for k, _, _, _ in rzad: k.location -= Vector((srodek.x, srodek.y, 0)); 
    bpy.context.view_layer.update(); lo, hi = granice(wszystkie); srodek = (lo + hi) * .5; wym = hi - lo
    r = max(wym.x, wym.y, wym.z * 1.6) * .5
    materialy_sceny(s, max(wym.x, wym.y, wym.z), 0.0)
    # the camera: three quarters from the front-left (the models' fronts at -y), a little above, 50 mm
    kat = math.radians(z.get("kat", 35)); wys = math.radians(z.get("wys", 16))
    cam = bpy.data.objects.new("aparat", bpy.data.cameras.new("aparat")); s.collection.objects.link(cam); s.camera = cam
    cam.data.lens = 50; cam.data.sensor_width = 36
    cel = Vector((srodek.x, srodek.y, srodek.z * .9))
    kier = Vector((-math.sin(kat) * math.cos(wys), -math.cos(kat) * math.cos(wys), math.sin(wys)))
    fov = 2 * math.atan(18 / 50) * .5 * (H / W) * 2          # the narrower (vertical) half-angle, doubled
    hfov = 2 * math.atan(18 / 50)
    # far enough that the box's corners all fit with a margin
    d = 1.0
    for _ in range(40):
        cam.location = cel + kier * d; cam.rotation_euler = (cel - cam.location).to_track_quat('-Z', 'Y').to_euler(); bpy.context.view_layer.update()
        mi = cam.matrix_world.inverted(); ok = True
        for cx in (lo.x, hi.x):
            for cy in (lo.y, hi.y):
                for cz in (lo.z, hi.z):
                    p = mi @ Vector((cx, cy, cz))
                    if p.z >= -.01: ok = False; break
                    if abs(p.x / -p.z) > math.tan(hfov / 2) * .86 or abs(p.y / -p.z) > math.tan(hfov / 2) * (H / W) * .82: ok = False
        if ok: break
        d *= 1.15
    cam.data.clip_start = d * .01; cam.data.clip_end = d * 50
    R = max(r, d * .3)
    swiatlo("klucz", 'AREA', cel + Vector((-R * 2.2, -R * 2.0, R * 2.4)), cel, 900 * R * R, (1.0, .93, .84), R * 1.6)
    swiatlo("wypelnienie", 'AREA', cel + Vector((R * 2.6, -R * 1.4, R * .9)), cel, 260 * R * R, (.78, .86, 1.0), R * 2.0)
    swiatlo("kontra_czerwona", 'AREA', cel + Vector((R * 2.0, R * 2.4, R * 1.4)), cel, 800 * R * R, (1.0, .16, .12), R * 1.2)
    swiatlo("kontra_niebieska", 'AREA', cel + Vector((-R * 2.4, R * 2.2, R * 1.1)), cel, 900 * R * R, (.18, .42, 1.0), R * 1.2)
    swiatlo("gora", 'AREA', cel + Vector((0, 0, R * 3.4)), cel, 260 * R * R, (1, 1, 1), R * 2.4)
    s.render.filepath = out + "/" + z["nazwa"] + ".jpg"
    bpy.ops.render.render(write_still=True)
    print("ZDJ_GOTOWE", z["nazwa"], flush=True)
