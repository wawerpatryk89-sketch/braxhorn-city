"""MIASTO R1 — zdjęcia produktów do banerów i plakatów marketu (9.12, właściciel o froncie marketu: „najgorsze gówno…
ma być sztos”; zdjęcia Street View 10.2025: banery z ZDJĘCIAMI towaru, nie rysunki — 8.12 03:01 „samochodziki, kwadraty”).

Produkty to skany 3D z Poly Haven (CC0, bez marek): owoce, pieczywo, ciasta, wino, pudełko. Render Cycles z cieniem
kontaktowym na przezroczystym tle (PNG z alfą) — banery składa banery_market.py. Bez postaci i bez samochodów.

    /tmp/venv_bl/bin/python market_produkty_blender.py <katalog modeli Poly Haven (gltf 1k)> <niebo.hdr> <wyjście>
"""
import math
import os
import sys

import bpy
from mathutils import Vector

MOD, HDR, OUT = sys.argv[-3:]

# ujęcie: lista (model, węzły albo None, (x, y), obrót z [°], skala, podpora z: None = ziemia, "na:<indeks>" = na wierzchu)
UJECIA = {
    "dowoz": ([("wicker_basket_01", None, (0, 0), 0, 1.0, None),
               ("bananas", ["bananas_bunch"], (-.05, .03), 30, 1.0, "w:0"), ("food_apple_01", None, (.08, -.05), 0, 1.0, "w:0"),
               ("food_pears_asian_01", ["food_pears_asian_01_a"], (.13, .03), 0, 1.0, "w:0"), ("lemon", None, (-.12, -.06), 40, 1.0, "w:0"),
               ("croissant", None, (.0, -.09), -15, 1.0, "w:0"), ("food_pomegranate_01", None, (-.15, .06), 0, 1.0, "w:0"),
               ("food_apple_01", None, (-.26, -.16), 70, 1.0, None), ("food_avocado_01", None, (.25, -.17), 60, 1.0, None),
               ("food_lime_01", None, (-.17, -.24), 0, 1.0, None), ("hamburger_buns", ["hamburger_buns_01"], (.33, -.03), 0, 1.0, None)],
              22, 900),
    "alko": ([("wine_bottles_01", None, (0, .08), 0, 1.0, None), ("brass_goblets", ["brass_goblet_01"], (-.17, -.12), 0, 1.0, None),
              ("brass_goblets", ["brass_goblet_02"], (.17, -.13), 0, 1.0, None), ("cigarette_pack", ["cigarette_pack_main", "cigarette_pack_foil", "cigarette_pack_cigarettes"], (.02, -.2), 20, 1.0, None)],
             14, 900),
    "miska": ([("wooden_bowl_01", None, (0, 0), 0, 1.0, None),
               ("food_apple_01", None, (-.06, .02), 0, 1.0, "w:0"), ("food_pears_asian_01", ["food_pears_asian_01_b"], (.06, .04), 0, 1.0, "w:0"),
               ("lemon", None, (.0, -.06), 30, 1.0, "w:0"), ("food_lime_01", None, (-.09, -.05), 0, 1.0, "w:0"),
               ("food_kiwi_01", None, (.09, -.04), 0, 1.0, "w:0"), ("food_pomegranate_01", None, (.0, .08), 0, 1.0, "w:0")],
              30, 900),
    "ciasta": ([("wooden_cutting_board", None, (0, 0), 0, 1.0, None), ("carrot_cake", None, (-.1, 0), 0, 1.0, "na:0"),
                ("strawberry_chocolate_cake", None, (.12, 0), 0, 1.0, "na:0")], 28, 900),
    "pieczywo": ([("croissant", None, (-.1, -.04), 10, 1.0, None), ("croissant", None, (.06, -.08), -30, 1.0, None),
                  ("hamburger_buns", ["hamburger_buns_01"], (-.02, .1), 0, 1.0, None), ("hamburger_buns", ["hamburger_buns_02"], (.15, .07), 0, 1.0, None)],
                 26, 700),
    "warzywa": ([("wooden_cutting_board", None, (0, 0), 0, 1.0, None), ("yellow_onion", None, (-.12, .02), 0, 1.0, "na:0"),
                 ("yellow_onion", None, (-.05, -.05), 50, 1.0, "na:0"), ("sweet_potato", None, (.06, .03), 20, 1.0, "na:0"),
                 ("food_avocado_01", None, (.16, -.04), 0, 1.0, "na:0"), ("food_lime_01", None, (.0, -.08), 0, 1.0, "na:0")], 26, 700),
    "ser": ([("CheeseBox_01", None, (0, 0), 15, 1.0, None)], 24, 512),
}
for _n in ("food_apple_01", "food_kiwi_01", "food_lime_01", "food_pomegranate_01", "food_avocado_01", "lemon", "food_lychee_01", "yellow_onion"):
    UJECIA["1_" + _n] = ([(_n, None, (0, 0), 20, 1.0, None)], 20, 512)
UJECIA["1_bananas"] = ([("bananas", ["bananas_bunch"], (0, 0), 20, 1.0, None)], 20, 512)
UJECIA["1_croissant"] = ([("croissant", None, (0, 0), 10, 1.0, None)], 22, 512)
UJECIA["1_carrot_cake"] = ([("carrot_cake", None, (0, 0), 10, 1.0, None)], 22, 512)
UJECIA["gsm"] = ([("classic_laptop", None, (0, .08), -10, 1.0, None), ("gamepad", None, (-.32, -.12), 25, 1.0, None),
                  ("digital_wrist_watch", None, (.3, -.14), -20, 1.0, None), ("boombox", None, (.62, .1), -25, 1.0, None)], 22, 900)
UJECIA["1_wino"] = ([("wine_bottles_01", ["wine_bottles_01_bordeaux"], (0, 0), 0, 1.0, None)], 8, 512)


def importuj(model, wezly):
    pliki = [f for f in os.listdir(os.path.join(MOD, model)) if f.endswith(".gltf")]
    przed = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(MOD, model, pliki[0]))
    nowe = [o for o in bpy.data.objects if o not in przed]
    if wezly:
        for o in list(nowe):
            if o.type == "MESH" and not any(o.name.startswith(w) for w in wezly):
                bpy.data.objects.remove(o, do_unlink=True)
        nowe = [o for o in bpy.data.objects if o not in przed]
    # rodzic: pusty obiekt, do którego wpinamy siatki (przesunięcia całej grupy)
    rodzic = bpy.data.objects.new(model + "_grp", None); bpy.context.scene.collection.objects.link(rodzic)
    for o in nowe:
        if o.parent is None: o.parent = rodzic
    bpy.context.view_layer.update()
    return rodzic, [o for o in nowe if o.type == "MESH"]


def bbox(siatki):
    pts = [o.matrix_world @ Vector(c) for o in siatki for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi


def ujecie(nazwa, elementy, elew, res):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    grupy = []
    for (model, wezly, (x, y), rz, sk, podp) in elementy:
        r, s = importuj(model, wezly)
        r.rotation_euler = (0, 0, math.radians(rz)); r.scale = (sk, sk, sk); bpy.context.view_layer.update()
        lo, hi = bbox(s)
        z0 = 0.0
        if podp and podp.startswith("na:"):
            lo2, hi2 = bbox(grupy[int(podp[3:])][1]); z0 = hi2.z - .004
        elif podp and podp.startswith("w:"):           # w misce / koszu: wierzch na brzegu (owoc wystaje nad brzeg)
            lo2, hi2 = bbox(grupy[int(podp[2:])][1]); z0 = lo2.z + (hi2.z - lo2.z) * float(os.environ.get("W_KOSZ", ".62")) - (hi.z - lo.z) * .35
        c = (lo + hi) / 2
        r.location = Vector((x - c.x, y - c.y, z0 - lo.z)) + r.location
        bpy.context.view_layer.update()
        grupy.append((r, s))
    wszystkie = [o for _, s in grupy for o in s]
    lo, hi = bbox(wszystkie); c = (lo + hi) / 2; rozm = (hi - lo).length
    # cień kontaktowy: płaszczyzna — łapacz cienia
    bpy.ops.mesh.primitive_plane_add(size=rozm * 8, location=(c.x, c.y, lo.z)); pl = bpy.context.object
    pl.is_shadow_catcher = True
    # światło: niebo HDRI (słabe) + softbox z lewej u góry + wypełnienie z prawej
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; N = w.node_tree.nodes
    env = N.new("ShaderNodeTexEnvironment"); env.image = bpy.data.images.load(HDR)
    w.node_tree.links.new(env.outputs["Color"], N["Background"].inputs["Color"]); N["Background"].inputs["Strength"].default_value = .55
    for (loc, e, s_) in (((-1.2, -1.4, 1.6), 260, 1.4), ((1.5, -1.0, .8), 90, 1.6), ((0, 1.6, 1.2), 140, 1.0)):
        bpy.ops.object.light_add(type="AREA", location=Vector(loc) * rozm + c)
        L = bpy.context.object; L.data.energy = e * rozm * rozm; L.data.size = s_ * rozm
        d = (c - L.location).normalized(); L.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    # kamera 70 mm, elewacja `elew`, od przodu (−y); odległość tak, żeby całość zmieściła się z marginesem
    sc.render.resolution_x = sc.render.resolution_y = res
    cam = bpy.data.cameras.new("c"); cam.lens = 70; co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
    kier = Vector((0, -math.cos(math.radians(elew)), math.sin(math.radians(elew))))
    dist = rozm * 2.2
    for _ in range(30):
        co.location = c + kier * dist; co.rotation_euler = (-kier).to_track_quat("-Z", "Y").to_euler(); bpy.context.view_layer.update()
        from bpy_extras.object_utils import world_to_camera_view
        pts = [o.matrix_world @ Vector(k) for o in wszystkie for k in o.bound_box]
        uv = [world_to_camera_view(sc, co, p) for p in pts]
        m = max(max(abs(p.x - .5), abs(p.y - .5)) for p in uv)
        if abs(m - .44) < .01: break
        dist *= m / .44
    sc.render.engine = "CYCLES"; sc.cycles.samples = int(os.environ.get("PROBKI", "96")); sc.cycles.use_denoising = True
    try: sc.cycles.denoiser = "OPENIMAGEDENOISE"
    except Exception: pass
    sc.render.film_transparent = True; sc.render.resolution_x = sc.render.resolution_y = res
    sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
    sc.view_settings.view_transform = "Standard"
    try: sc.view_settings.look = "Medium High Contrast"
    except Exception: pass
    sc.render.filepath = os.path.join(OUT, nazwa + ".png")
    bpy.ops.render.render(write_still=True)
    print("ZDJĘCIE", nazwa, flush=True)


os.makedirs(OUT, exist_ok=True)
wybrane = os.environ.get("TYLKO")
for k, (el, elew, res) in UJECIA.items():
    if wybrane and k not in wybrane.split(","): continue
    ujecie(k, el, elew, res)
