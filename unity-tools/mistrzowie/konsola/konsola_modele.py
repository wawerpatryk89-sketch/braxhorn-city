"""MIASTO MISTRZÓW - BRAXHORN PLAY in the living room: the console, its pad and the TV's remote (owner 10.12 04:55 his
BRAXHORN_Elektronika_QA_V2.zip, made by GPT: BRAXHORN_PLAY_CONSOLE, BRAXHORN_PLAY_CONTROLLER, BRAXHORN_VISION_REMOTE; 04:55 "Tam
joystick jest słaby"; 05:00 his box picture: "Ten joystick trzeba poprawić, że tak wyglądał"; 06:11 "Przecież dałem Ci pada").

  - the PAD (his model, improved after his box picture): a white glossy shell, a black glossy face, the four square blocks of
    the cross replaced by one rounded cross (BX_Krzyzak), domed sticks with a rim (BX_GalkaL / BX_GalkaP), the face buttons
    in the console menu's colours (A green, B red, X blue, Y yellow - the TV's legend) with their letters (BX_A, BX_B, BX_X,
    BX_Y), the middle button BX_START, blue light strips under the grips; every moving part its own node (the game presses
    them with the player's fingers). Lying face up: its face +Y, its shoulders +Z (glTF);
  - the CONSOLE (his model): the top satin silver as on his box, a blue light line across the front (BX_Dioda: on while the
    console runs), its front +Z;
  - the REMOTE (his model as it is), lying face up, its top end +Z.
Real metres. -> OUT/konsola_01/{pad_braxhorn_play, konsola_braxhorn_play, pilot_braxhorn_vision}.glb, packed (--pack) into
braxhorn-sklep-konsola-01 (install_sklep_modele.py stages it to Assets/Source/Prywatne/Miasto/konsola_01). Blender (bpy) only.

    python konsola_modele.py -- MODELS_DIR OUT_DIR
"""
import bpy, bmesh, math, sys
from mathutils import Vector, Matrix

a = sys.argv[sys.argv.index("--") + 1:]
SRC, OUT = a[0], a[1]


def czysc():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def wczytaj(plik):
    bpy.ops.import_scene.gltf(filepath=SRC + "/" + plik)
    return {o.name: o for o in bpy.data.objects}


def mat(nazwa, kolor, szorst=.3, metal=0.0, emisja=None, sila=0.0, lakier=0.0):
    m = bpy.data.materials.get(nazwa) or bpy.data.materials.new(nazwa); m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*kolor, 1); b.inputs["Roughness"].default_value = szorst; b.inputs["Metallic"].default_value = metal
    if lakier and "Coat Weight" in b.inputs: b.inputs["Coat Weight"].default_value = lakier
    if emisja:
        k = "Emission Color" if "Emission Color" in b.inputs else "Emission"
        b.inputs[k].default_value = (*emisja, 1); b.inputs["Emission Strength"].default_value = sila
    return m


def przemaluj(nazwa_mat, kolor, szorst, metal=0.0):
    m = bpy.data.materials.get(nazwa_mat)
    if not m or not m.use_nodes: return
    b = m.node_tree.nodes.get("Principled BSDF")
    if not b: return
    for l in list(b.inputs["Base Color"].links): m.node_tree.links.remove(l)
    b.inputs["Base Color"].default_value = (*kolor, 1); b.inputs["Roughness"].default_value = szorst; b.inputs["Metallic"].default_value = metal


def granice(o):
    bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
    lo = Vector((min(p.x for p in bb), min(p.y for p in bb), min(p.z for p in bb))); hi = Vector((max(p.x for p in bb), max(p.y for p in bb), max(p.z for p in bb)))
    return lo, hi


def obj_z_bm(nazwa, bm, material):
    me = bpy.data.meshes.new(nazwa); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nazwa, me); bpy.context.scene.collection.objects.link(o); me.materials.append(material)
    for p in me.polygons: p.use_smooth = True
    return o


def zaokr_prostopadloscian(bm, srodek, wym, r, seg=3):
    """a box with rounded edges into bm (its vertices moved: the bevel)"""
    nowe = bmesh.ops.create_cube(bm, size=1.0)["verts"]
    for v in nowe: v.co = Vector((v.co.x * wym.x, v.co.y * wym.y, v.co.z * wym.z)) + srodek
    krawedzie = list({e for v in nowe for e in v.link_edges})
    bmesh.ops.bevel(bm, geom=krawedzie + nowe, offset=r, segments=seg, affect='EDGES', profile=.5)


def ustaw_przod_gora(obiekty, obroty):
    """turn the whole model about the origin and bake the turn into every mesh: each node axis-aligned, at its own centre
    (the presses and tilts turn about it); a part attached to another (a letter on its button) stays attached"""
    R = Matrix.Identity(4)
    for os_, kat in obroty: R = Matrix.Rotation(math.radians(kat), 4, os_) @ R
    wszystkie = set(obiekty)
    for o in list(wszystkie):
        for ch in o.children_recursive: wszystkie.add(ch)
    rodzic = {o: o.parent for o in wszystkie}
    swiat = {o: o.matrix_world.copy() for o in wszystkie}
    for o in wszystkie: o.parent = None
    for o in wszystkie: o.matrix_world = R @ swiat[o]
    bpy.context.view_layer.update()
    for o in wszystkie:
        if o.type != 'MESH': continue
        lo, hi = granice(o); c = (lo + hi) * .5
        mw = o.matrix_world.copy()
        o.data.transform(Matrix.Translation(-c) @ mw)
        o.matrix_world = Matrix.Translation(c)
    bpy.context.view_layer.update()
    for o, p in rodzic.items():
        if p is not None and p in wszystkie:
            mw = o.matrix_world.copy(); o.parent = p; o.matrix_parent_inverse = p.matrix_world.inverted(); o.matrix_world = mw


def eksport(obiekty, plik):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obiekty: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=OUT + "/" + plik, export_format='GLB', use_selection=True, export_yup=True, export_apply=True)
    print("KONSOLA_MODEL", plik, flush=True)


# ================================================================ the pad
czysc(); ob = wczytaj("BRAXHORN_PLAY_CONTROLLER.glb")
przemaluj("Porcelain", (.90, .90, .92), .22)
przemaluj("Black_Anodized", (.012, .012, .014), .28)
przemaluj("Polymer_Charcoal", (.02, .02, .022), .62)
przemaluj("Rubber", (.014, .014, .016), .55)
czarny = mat("BX_czarny_polysk", (.010, .010, .012), .18, lakier=.8)
guma = mat("BX_guma", (.016, .016, .018), .58)
for o in bpy.data.objects:
    if o.name in ("Front_Inlay",): o.active_material = czarny
# the face buttons in the menu's colours, glossy
kolory = {"A": (.06, .55, .16), "B": (.78, .05, .05), "X": (.06, .26, .86), "Y": (.95, .70, .06)}
for k, c in kolory.items():
    b = ob.get("Face_Button_" + k)
    if b:
        b.active_material = mat("BX_przycisk_" + k, c, .14, lakier=1.0); b.name = "BX_" + k
        l = ob.get("Face_Label_" + k)
        if l: l.parent = b; l.matrix_parent_inverse = b.matrix_world.inverted()
if ob.get("Power_Button"): ob["Power_Button"].name = "BX_START"
# the cross: one rounded piece where his four blocks were
krz = [ob[n] for n in ("DPad_Up", "DPad_Down", "DPad_Left", "DPad_Right") if n in ob]
if krz:
    pts = [granice(o) for o in krz]
    lo = Vector((min(p[0].x for p in pts), min(p[0].y for p in pts), min(p[0].z for p in pts))); hi = Vector((max(p[1].x for p in pts), max(p[1].y for p in pts), max(p[1].z for p in pts)))
    c = (lo + hi) * .5; dl = max(hi.x - lo.x, hi.z - lo.z) * 1.02; sz = dl * .34; gl = .0055
    for o in krz: bpy.data.objects.remove(o, do_unlink=True)
    bm = bmesh.new()
    zaokr_prostopadloscian(bm, c + Vector((0, -gl * .2, 0)), Vector((dl, gl, sz)), .0018)
    zaokr_prostopadloscian(bm, c + Vector((0, -gl * .2, 0)), Vector((sz, gl, dl)), .0018)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    o = obj_z_bm("BX_Krzyzak", bm, czarny)
    # the arrows on its arms, small raised triangles
    for kier in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        bm = bmesh.new(); r = dl * .36; s = sz * .22
        p0 = c + Vector((kier[0] * r, -gl * .75, kier[1] * r))
        v = [bm.verts.new(p0 + Vector((kier[0] * s, 0, kier[1] * s))), bm.verts.new(p0 + Vector((-kier[1] * s * .8 - kier[0] * s * .4, 0, kier[0] * s * .8 - kier[1] * s * .4))),
             bm.verts.new(p0 + Vector((kier[1] * s * .8 - kier[0] * s * .4, 0, -kier[0] * s * .8 - kier[1] * s * .4)))]
        bm.faces.new(v)
        t = obj_z_bm("BX_Krzyzak_strzalka", bm, mat("BX_szary", (.35, .36, .40), .4)); t.parent = o; t.matrix_parent_inverse = o.matrix_world.inverted()
# the sticks: a domed cap with a rim over each of his sticks
for n, nowa in (("Stick_Cap", "BX_GalkaL"), ("Stick_Cap_1", "BX_GalkaP")):
    s = ob.get(n)
    if not s: continue
    lo, hi = granice(s); c = (lo + hi) * .5; r = max(hi.x - lo.x, hi.z - lo.z) * .58
    bpy.data.objects.remove(s, do_unlink=True)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=16, radius=1.0)
    for v in bm.verts:
        y = v.co.y
        v.co = Vector((v.co.x * r, (min(y, 0) * .45 + max(y, 0) * .15) * r, v.co.z * r)) + c + Vector((0, -.001, 0))
    bmesh.ops.create_circle(bm, cap_ends=False, radius=r * 1.02, segments=32)
    ring = bmesh.new(); bm.free()
    bpy.ops.mesh.primitive_torus_add(major_radius=r * .86, minor_radius=r * .12, major_segments=40, minor_segments=10, location=c + Vector((0, -.0025, 0)), rotation=(math.radians(90), 0, 0))
    tor = bpy.context.object; tor.name = nowa + "_obrecz"; tor.data.materials.append(mat("BX_obrecz", (.55, .56, .6), .25, .9))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=r, location=c + Vector((0, -.001, 0)))
    kop = bpy.context.object; kop.scale = (.92, .30, .92); kop.name = nowa; kop.data.materials.append(guma)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    for p in kop.data.polygons: p.use_smooth = True
    tor.parent = kop; tor.matrix_parent_inverse = kop.matrix_world.inverted()
    st = ob.get("Analog_Stick" if nowa.endswith("L") else "Analog_Stick_1")
    if st: st.parent = kop; st.matrix_parent_inverse = kop.matrix_world.inverted()
obiekty = [o for o in bpy.data.objects if o.type in ('MESH',)]
for o in [o for o in bpy.data.objects if o.type == 'EMPTY']:
    for ch in list(o.children):
        mw = ch.matrix_world.copy(); ch.parent = None; ch.matrix_world = mw
    bpy.data.objects.remove(o, do_unlink=True)
# children keep their parents (labels on buttons, arrows on the cross, rims on the sticks): turn only the top ones
gorne = [o for o in obiekty if o.parent is None]
ustaw_przod_gora(gorne, ((Vector((1, 0, 0)), -90), (Vector((0, 0, 1)), 180)))
eksport(obiekty, "pad_braxhorn_play.glb")

# ================================================================ the console
czysc(); ob = wczytaj("BRAXHORN_PLAY_CONSOLE.glb")
przemaluj("Porcelain", (.80, .81, .84), .28, .85)
przemaluj("Polymer_Charcoal", (.02, .02, .024), .4)
led = mat("BX_dioda", (.05, .25, 1.0), .3, emisja=(.08, .35, 1.0), sila=10.0)
if ob.get("Power_LED"): ob["Power_LED"].active_material = led
p = ob.get("Front_Gloss_Panel")
if p:
    lo, hi = granice(p)
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, lo.y - .0008, lo.z + (hi.z - lo.z) * .2))
    d = bpy.context.object; d.scale = ((hi.x - lo.x) * .78, .0012, .0016); d.name = "BX_Dioda"; d.data.materials.append(led)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
obiekty = [o for o in bpy.data.objects if o.type == 'MESH']
for o in [o for o in bpy.data.objects if o.type == 'EMPTY']:
    for ch in list(o.children):
        mw = ch.matrix_world.copy(); ch.parent = None; ch.matrix_world = mw
    bpy.data.objects.remove(o, do_unlink=True)
ustaw_przod_gora(obiekty, ((Vector((0, 0, 1)), 0),))
eksport(obiekty, "konsola_braxhorn_play.glb")

# ================================================================ the remote
czysc(); ob = wczytaj("BRAXHORN_VISION_REMOTE.glb")
obiekty = [o for o in bpy.data.objects if o.type == 'MESH']
for o in [o for o in bpy.data.objects if o.type == 'EMPTY']:
    for ch in list(o.children):
        mw = ch.matrix_world.copy(); ch.parent = None; ch.matrix_world = mw
    bpy.data.objects.remove(o, do_unlink=True)
ustaw_przod_gora(obiekty, ((Vector((1, 0, 0)), -90),))
# its back on the floor (y 0)
lo = min(granice(o)[0].z for o in obiekty)
for o in obiekty: o.location.z -= lo
eksport(obiekty, "pilot_braxhorn_vision.glb")
