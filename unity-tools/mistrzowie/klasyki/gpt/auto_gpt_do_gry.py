"""MIASTO MISTRZÓW - stajnia PRL: auto właściciela zrobione z GPT (1,3-2 mln trójkątów, 1 m długości) -> wersja DO GRY, która
wygląda tak samo (właściciel 2.12.2026 22:44: "ja robię teraz tak samochody na tyle trójkątów. Wy macie to zrobić tak, żeby było
dobrze ... te auta mają wejść tak, jak teraz wyglądają").

    BLENDER_PYTHON auto_gpt_do_gry.py AUTO.glb OUT_DIR KLUCZ DLUGOSC_M [--blacha N] [--kolo N] [--lod1 0.25]

Nic nie jest modelowane ani malowane. Kroki (ZASADA-AUTA-ODCHUDZANIE-I-LOD §4):
  1. blacha (nadwozie i skrzydła drzwi - części z jego teksturą lakieru): kopia w pełnej gęstości zostaje wzorcem; część do gry
     jest spawana po pozycjach (jego atlas tnie siatkę na tysiące wysp: co czwarta krawędź to szew) i upraszczana do N trójkątów;
  2. nowe UV wszystkich części blachy w jednym atlasie 2K i WYPALENIE z wzorca: jego kolor, jego chropowatość i metal, oraz mapa
     normalnych (cały drobny kształt pełnego modelu) - dlatego lżejsze auto cieniuje się jak pełne;
  3. koła: jego koła bez zmian w feldze, śrubach, hamulcu, bieżniku i boku opony - przerzedzona tylko gładka guma pod bieżnikiem;
     szyby i inne gęste drobne części uproszczone; wnętrze (już wykończone wnetrze_polyhaven.py) bez zmian;
  4. prawdziwa długość, opony na ziemi (y = 0), przód +z; zawiasy drzwi, osie kół i animacje zostają;
  5. LOD1 z wersji do gry (te same tekstury).
Wynik: OUT_DIR/KLUCZ.glb, KLUCZ_lod1.glb, KLUCZ.json (liczby do katalogu)."""
import json
import math
import sys
import time
from pathlib import Path

import bpy
import bmesh                                                     # after bpy (the module comes with it)
from mathutils import Vector

A = [x for x in sys.argv[1:] if not x.startswith("--")]
def opt(n, d, t=float):
    return t(sys.argv[sys.argv.index(n) + 1]) if n in sys.argv else d
SRC, OUT, KEY, DL = A[0], Path(A[1]), A[2], float(A[3])
N_BLACHA, N_KOLO, LOD1, ROZM = opt("--blacha", 65000, int), opt("--kolo", 9000, int), opt("--lod1", 0.25), opt("--atlas", 2048, int)
OUT.mkdir(parents=True, exist_ok=True); T0 = time.time()
def log(*a): print("AUTO_GPT %6.0fs" % (time.time() - T0), *a, flush=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC)
sc = bpy.context.scene; vl = bpy.context.view_layer
siatki = [o for o in sc.objects if o.type == "MESH"]
def tri(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def ma_obraz(m):
    return bool(m and m.use_nodes and any(n.type == "TEX_IMAGE" and n.image and n.outputs[0].is_linked for n in m.node_tree.nodes))
log("wczytane", len(siatki), "części,", sum(tri(o) for o in siatki), "trójkątów")

def tylko(o, inne=()):
    bpy.ops.object.select_all(action="DESELECT")
    for x in inne: x.select_set(True)
    o.select_set(True); vl.objects.active = o

def spawaj(o, d=1e-6):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=d); bm.to_mesh(o.data); bm.free(); o.data.update()

wspolne = {}                                                     # a mesh shared by several parts (his four wheels): simplified once, still shared

def osobna(o):
    """a part whose mesh other parts share takes the copy already made for that mesh; True = the copy is new (to be worked on)"""
    if o.data.users <= 1: return True
    k = o.data.name
    if k in wspolne: o.data = wspolne[k]; return False
    o.data = o.data.copy(); wspolne[k] = o.data; return True

def uprosc(o, ile):
    n = tri(o)
    if n <= ile: return
    if not osobna(o): return
    tylko(o); m = o.modifiers.new("uprosc", "DECIMATE"); m.decimate_type = "COLLAPSE"; m.ratio = ile / n; m.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=m.name)

def gladko(o, kat=40.0):
    tylko(o)
    for p in o.data.polygons: p.use_smooth = True
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(kat), keep_sharp_edges=False)

# ---- 1. blacha: części z jego teksturą lakieru (nadwozie, skrzydła drzwi)
blacha = [o for o in siatki if tri(o) > 20000 and any(ma_obraz(s.material) for s in o.material_slots) and not o.name.startswith("Wheel")]
if not blacha: raise SystemExit("AUTO_GPT brak części z teksturą lakieru")
lakier = next(s.material for s in blacha[0].material_slots if ma_obraz(s.material))
razem = sum(tri(o) for o in blacha); wzorce = {}
for o in blacha:
    w = o.copy(); w.data = o.data.copy(); sc.collection.objects.link(w); w.name = "WZORZEC " + o.name
    w.parent = o.parent; w.matrix_world = o.matrix_world.copy(); w.animation_data_clear(); wzorce[o.name] = w
    spawaj(w); gladko(w, 50.0)
    przed = tri(o); spawaj(o); uprosc(o, max(1500, int(N_BLACHA * przed / razem))); gladko(o, 40.0)
    log("blacha", o.name, przed, "->", tri(o))

# ---- 2. nowe UV w jednym atlasie i wypalenie z wzorca
for o in blacha:
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name="UVMap")
tylko(blacha[0], blacha); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.0, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.pack_islands(rotate=True, margin=0.0025)
bpy.ops.object.mode_set(mode="OBJECT")
log("UV gotowe")

def obraz(nazwa, lin, wyp):
    im = bpy.data.images.new(KEY + "_" + nazwa, ROZM, ROZM, alpha=False, float_buffer=False); im.colorspace_settings.name = "Non-Color" if lin else "sRGB"
    im.generated_color = wyp; return im
def sredni(mat, gniazdo, zapas):
    """his image's mean colour: the fill of the new atlas, so a texel whose ray finds nothing of the full model (the bottom of a
    vent's slat) keeps the paint's colour instead of a dark blot"""
    try:
        pbn = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"); n = pbn.inputs[gniazdo].links[0].from_node
        while n.type != "TEX_IMAGE": n = [i for i in n.inputs if i.is_linked][0].links[0].from_node
        import numpy as np
        a = np.array(n.image.pixels[:], dtype=np.float32).reshape(-1, n.image.channels)[::97, :3]
        return tuple(float(x) for x in a.mean(0)) + (1.0,)
    except Exception:
        return zapas
IM = {"kolor": obraz("kolor", False, sredni(lakier, "Base Color", (0.2, 0.2, 0.2, 1))), "orm": obraz("orm", True, sredni(lakier, "Roughness", (1, 0.5, 0, 1))), "normal": obraz("normal", True, (0.5, 0.5, 1, 1))}
nowy = bpy.data.materials.new("Lakier | wypalony z modelu wlasciciela"); nowy.use_nodes = True; nt = nowy.node_tree
bsdf = nt.nodes["Principled BSDF"]; wezly = {}
for k, im in IM.items():
    n = nt.nodes.new("ShaderNodeTexImage"); n.image = im; wezly[k] = n
for o in blacha:
    o.data.materials.clear(); o.data.materials.append(nowy)

# wzorzec: jego obrazy świecą wprost (kolor; chropowatość+metal), potem jego zwykły materiał dla normalnych
lt = lakier.node_tree; wyj = next(n for n in lt.nodes if n.type == "OUTPUT_MATERIAL"); pb = next(n for n in lt.nodes if n.type == "BSDF_PRINCIPLED")
def zrodlo(gniazdo):
    l = pb.inputs[gniazdo].links
    if not l: return None
    n = l[0].from_node
    while n.type != "TEX_IMAGE":
        we = [i for i in n.inputs if i.is_linked]
        if not we: return None
        n = we[0].links[0].from_node
    return n
z_kolor, z_orm = zrodlo("Base Color"), zrodlo("Roughness") or zrodlo("Metallic")
em = lt.nodes.new("ShaderNodeEmission"); stare = wyj.inputs["Surface"].links[0].from_socket

sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 6; sc.cycles.use_denoising = False
bk = sc.render.bake; bk.use_selected_to_active = True; bk.cage_extrusion = 0.002; bk.max_ray_distance = 0.006; bk.margin = 8; bk.margin_type = "EXTEND"; bk.use_clear = False
bk.normal_space = "TANGENT"

def wypal(klucz, typ, przygotuj):
    przygotuj(); nt.nodes.active = wezly[klucz]
    for n in nt.nodes: n.select = n is wezly[klucz]
    for o in blacha:
        tylko(o, [wzorce[o.name]]); bpy.ops.object.bake(type=typ)
    log("wypalone", klucz)

def swiec(n):
    def f():
        for l in list(em.inputs["Color"].links): lt.links.remove(l)
        lt.links.new(n.outputs["Color"], em.inputs["Color"]); lt.links.new(em.outputs[0], wyj.inputs["Surface"])
    return f
if z_kolor: wypal("kolor", "EMIT", swiec(z_kolor))
if z_orm: wypal("orm", "EMIT", swiec(z_orm))
wypal("normal", "NORMAL", lambda: lt.links.new(stare, wyj.inputs["Surface"]))
for w in wzorce.values(): bpy.data.objects.remove(w, do_unlink=True)
for k, im in IM.items():
    im.filepath_raw = str(OUT / ("%s_%s.png" % (KEY, k))); im.file_format = "PNG"; im.save()
nt.links.new(wezly["kolor"].outputs["Color"], bsdf.inputs["Base Color"])
sep = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(wezly["orm"].outputs["Color"], sep.inputs[0])
if z_orm:
    nt.links.new(sep.outputs[1], bsdf.inputs["Roughness"]); nt.links.new(sep.outputs[2], bsdf.inputs["Metallic"])
else:
    bsdf.inputs["Roughness"].default_value = pb.inputs["Roughness"].default_value; bsdf.inputs["Metallic"].default_value = pb.inputs["Metallic"].default_value
nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(wezly["normal"].outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs[0], bsdf.inputs["Normal"])

# ---- 3. koła, szyby, gęste drobne części
for o in siatki:
    if o in blacha: continue
    n = tri(o)
    if "Wheel" in o.name:
        # his wheel stays his wheel: the rim, the lugs, the brake, the tread blocks and the sidewall untouched; only the smooth
        # rubber carcass under the tread (a plain ring, a quarter of the wheel's triangles) is thinned. (The first try thinned
        # the whole wheel to 6 000: the hubcap came out in flat facets.)
        if n > N_KOLO and osobna(o):
            guma = [i for i, sl in enumerate(o.material_slots) if sl.material and sl.material.name == "Wheel_Rubber"]
            if guma:
                tylko(o); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="DESELECT")
                for i in guma: o.active_material_index = i; bpy.ops.object.material_slot_select()
                bpy.ops.mesh.decimate(ratio=0.25); bpy.ops.object.mode_set(mode="OBJECT")
        log("koło", o.name, n, "->", tri(o))
    elif n > 2500:
        szklo = any(s.material and s.material.blend_method != "OPAQUE" for s in o.material_slots)
        if o.data.users <= 1: spawaj(o)
        uprosc(o, max(1200, n // 20) if szklo else max(1500, n // 5)); gladko(o, 40.0); log("część", o.name, n, "->", tri(o))

# ---- 4. prawdziwa długość, opony na ziemi
def granice():
    lo = Vector((1e9,) * 3); hi = Vector((-1e9,) * 3)
    for o in sc.objects:
        if o.type != "MESH": continue
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c); lo = Vector(map(min, lo, w)); hi = Vector(map(max, hi, w))
    return lo, hi
lo, hi = granice(); dl0 = max(hi.x - lo.x, hi.y - lo.y)
root = bpy.data.objects.new("AUTO | %s (przod +z, metry, opony na y = 0)" % KEY, None); sc.collection.objects.link(root)
for o in [o for o in sc.objects if o.parent is None and o is not root]:
    o.parent = root
root.scale = (DL / dl0,) * 3; vl.update(); lo, hi = granice()
root.location = (-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z); vl.update(); lo, hi = granice()
ile = {o.name: tri(o) for o in sc.objects if o.type == "MESH"}
dane = {"klucz": KEY, "dlugosc": round(DL, 3), "szerokosc": round(min(hi.x - lo.x, hi.y - lo.y), 3), "wysokosc": round(hi.z - lo.z, 3), "trojkaty": sum(ile.values()),
        "blacha": sum(tri(o) for o in blacha), "kola": {o.name: [round(v, 4) for v in (o.matrix_world.translation.x, o.matrix_world.translation.z, -o.matrix_world.translation.y)] for o in sc.objects if "Wheel" in o.name and "Spin" in o.name},
        "animacje": sorted({t.name for o in sc.objects if o.animation_data for t in o.animation_data.nla_tracks}), "atlas": ROZM, "zrodlo": Path(SRC).name}
log("wymiary", dane["dlugosc"], dane["szerokosc"], dane["wysokosc"], "trójkąty", dane["trojkaty"])

def zapisz(plik):
    bpy.ops.object.select_all(action="DESELECT")
    bpy.ops.export_scene.gltf(filepath=str(plik), export_format="GLB", export_apply=False, export_animations=True, export_animation_mode="NLA_TRACKS",
                              export_image_format="AUTO", export_yup=True, export_normals=True, export_tangents=False, export_materials="EXPORT", export_cameras=False, export_lights=False)
zapisz(OUT / (KEY + ".glb"))

# ---- 5. LOD1 z wersji do gry
wspolne.clear()
for o in [o for o in sc.objects if o.type == "MESH"]:
    n = tri(o)
    if n > 120: uprosc(o, max(60, int(n * LOD1)))
wspolne.clear()
dane["trojkatyLod1"] = sum(tri(o) for o in sc.objects if o.type == "MESH")
zapisz(OUT / (KEY + "_lod1.glb"))
(OUT / (KEY + ".json")).write_text(json.dumps(dane, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
log("gotowe LOD0", dane["trojkaty"], "LOD1", dane["trojkatyLod1"])
