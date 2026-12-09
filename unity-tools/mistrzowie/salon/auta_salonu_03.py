"""MIASTO MISTRZÓW - two more BRAXHORN cars for the salon (owner 9.12.2026 22:38: "Samo sprawdzić ten samochód. Bez żadnej
marki. Możemy go zrobić z naszą marką Braxhorn i go wstawić do salonu"; 22:46 "Macie sobie samochód, tylko zaś się drzwi
otwierają, jak nie to otwórz mu drzwi. Kierownica ma się kręcić koła, wiadomo ... Braxhorn do salonu"):
  - hypergt_bx10018 BRAXHORN HYPER GT - XtreemARTS' free "PHOENIX GT" (CGTrader, royalty free: in the game yes, the file
    never public - hence the encrypted pack), his yellow paint; its PHOENIX GT lettering painted out of the body's map
    (four labels: the panel's own colour over the letters, row by row);
  - grancoupe_bx10019 BRAXHORN GRAN COUPÉ - Márcio Meireles' "Generic Sport Coupé Car" (Sketchfab, CC BY 4.0), its paint
    silver (its red flake map desaturated and lightened; the configurator recolours its car-body material).
Each made as the salon's cars are (auta_salonu.mjs): front +z (glTF), real metres, its middle over the origin, the tyres on
y = 0, nothing glowing; and articulated for the salon and the road:
  - the four wheels each under its own node "Wheel FL/FR/RL/RR" at the wheel's centre (rim, tyre, disc: they roll);
  - each front door under "BX_DoorPivot_FL/FR" at its hinge (the door, its glass and mirror: BraxChampionsDrzwiSalonu);
  - the steering wheel under "BX_Kierownica" at its centre, its glTF +z along the column away from the driver
    (BraxChampionsCar turns it with the steering);
  - a far LOD (<key>_lod1.glb, about 30 %).
Blender (bpy) only; never starts Unity, a build or a workflow.

    python auta_salonu_03.py PHOENIX_FBX TEXTURES_DIR COUPE_GLB OUT_DIR
"""
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

AUTA = {
    "hypergt_bx10018": dict(nazwa="BRAXHORN HYPER GT", dl=4.60, farba=None),
    "grancoupe_bx10019": dict(nazwa="BRAXHORN GRAN COUPÉ", dl=4.73, farba="car-body"),
}
PERLA = (.86, .87, .88)                         # the Gran Coupé's pearl white (linear)
# the Phoenix body map's four PHOENIX GT labels (4096 px, x0, y0, x1, y1) and whether the panel is light
NAPISY = ((958, 1658, 1024, 2310, False), (1228, 1716, 1368, 2144, True), (1528, 1832, 1608, 2114, True),
          (1722, 1592, 1804, 1884, True))
KOLA = ("FL", "FR", "RL", "RR")


def bb(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    return (Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))),
            Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts))))


def czysc_napisy(src, dst):
    """the four labels painted out: per row, between the panel's ends, the panel's colour (its median, letters excluded)"""
    obraz = bpy.data.images.load(str(src)); W, H = obraz.size
    px = np.empty(W * H * 4, np.float32); obraz.pixels.foreach_get(px)
    im = px.reshape(H, W, 4)[::-1] * 255                         # Blender's rows from the bottom: the file's from the top
    for x0, y0, x1, y1, jasny in NAPISY:
        blok = im[y0:y1, x0:x1]
        lum = blok[..., :3].mean(2)
        uzyte = lum > 6                                          # the atlas's black between the islands is not the panel
        panel = (lum > 200) if jasny else (uzyte & (lum < 70))
        if panel.sum() < 50:
            continue
        kolor = np.median(blok[panel], axis=0)
        for r in range(blok.shape[0]):
            xs = np.nonzero(uzyte[r])[0]
            if len(xs) < 3:
                continue
            a, b = xs.min() + 2, xs.max() - 1
            if b > a:
                blok[r, a:b] = kolor
        im[y0:y1, x0:x1] = blok
    obraz.pixels.foreach_set((im[::-1] / 255).ravel())
    obraz.filepath_raw = str(dst); obraz.file_format = "PNG"; obraz.save()
    bpy.data.images.remove(obraz)


def tekstura(mat, plik, nazwa, kolor=True):
    nt = mat.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(str(plik)); t.image.name = nazwa
    if kolor:
        nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    else:
        t.image.colorspace_settings.name = "Non-Color"
        nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(t.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])


def phoenix(fbx, tex, tmp):
    bpy.ops.import_scene.fbx(filepath=str(fbx))
    body = tmp / "hypergt_body.png"
    czysc_napisy(tex / "Body/Sport Car Body yellow.png", body)
    mapa = {"Phoenix GT": (body, tex / "Body/Sport Car Body normal.png", .28, .45),
            "Sport Interior": (tex / "Interior/Sport Interior dark.png", tex / "Interior/Sport Interior normal.png", .6, 0),
            "Sport car Rim": (tex / "Wheels/Sport Car Rim.png", tex / "Wheels/Sport Car Rim normal.png", .3, .8),
            "Sport car tyre": (tex / "Wheels/Sport car tyre.png", tex / "Wheels/Sport car tyre normal.png", .85, 0),
            "Sport Undercarriage": (tex / "Undercarriage and suspension/Sport Undercarriage.png", None, .7, .3),
            "Brake caliper": (tex / "Wheels/Brake Caliper 1.png", None, .4, .3),
            "Universal Dark": (tex / "Universal dark/Universal Black.png", None, .5, .2)}
    for m in bpy.data.materials:
        if not m.node_tree or "Principled BSDF" not in m.node_tree.nodes:
            continue
        b = m.node_tree.nodes["Principled BSDF"]
        for k, (d, n, r, met) in mapa.items():
            if m.name.startswith(k):
                tekstura(m, d, Path(d).stem.replace(" ", "_"))
                if n:
                    tekstura(m, n, Path(n).stem.replace(" ", "_"), False)
                b.inputs["Roughness"].default_value = r; b.inputs["Metallic"].default_value = met
        if m.name.startswith("GLass"):
            b.inputs["Base Color"].default_value = (.08, .09, .1, 1); b.inputs["Roughness"].default_value = .05
            b.inputs["Alpha"].default_value = .35; m.blend_method = "BLEND"
    o = {n: bpy.data.objects[n] for n in [x.name for x in bpy.data.objects]}
    kola = {r: [o["Sport %s Rim" % r], o["Sport %s Tyre" % r]] for r in KOLA}
    drzwi = {"FL": ([o["Left Door"], o["Left door glass"]], o["Left Door"].matrix_world.translation.copy()),
             "FR": ([o["Right Door"], o["Right Door Glass"]], o["Right Door"].matrix_world.translation.copy())}
    return kola, drzwi, [o["Sport Steering Wheel"]]


def coupe(glb):
    bpy.ops.import_scene.gltf(filepath=str(glb))
    for ch in [x for x in bpy.data.objects if x.type == "MESH"]:            # the skinned body: its pose made its mesh
        for md in [m for m in ch.modifiers if m.type == "ARMATURE"]:
            bpy.context.view_layer.objects.active = ch; bpy.ops.object.modifier_apply(modifier=md.name)
    for x in [x for x in bpy.data.objects if x.type == "MESH" and not x.data.materials]:
        bpy.data.objects.remove(x)                                 # the rig's helper sphere (no material, 2 m round)
    meshe = [x for x in bpy.data.objects if x.type == "MESH"]
    for m in bpy.data.materials:
        if m.name.startswith("car-body") and m.node_tree and "Principled BSDF" in m.node_tree.nodes:
            inp = m.node_tree.nodes["Principled BSDF"].inputs["Base Color"]
            if inp.is_linked and inp.links[0].from_node.type == "TEX_IMAGE":   # its red is in its flake map: the map made silver
                im = inp.links[0].from_node.image; px = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(px)
                px = px.reshape(-1, 4); lum = px[:, :3].max(1, keepdims=True)
                px[:, :3] = np.clip(lum * np.array([[.74, .76, .79]], np.float32) * 1.05, 0, 1)
                im.pixels.foreach_set(px.ravel()); im.update(); im.pack()
            else:
                inp.default_value = (*PERLA, 1)
            m.name = "car-body"
    def srodek(x):
        lo, hi = bb([x]); return (lo + hi) * .5
    kola = {r: [] for r in KOLA}
    for x in meshe:
        n = x.name
        if any(n.startswith(p) for p in ("tire-low", "wheel-full", "brake-disc")):
            c = srodek(x); kola[("F" if c.y < 0 else "R") + ("L" if c.x > 0 else "R")].append(x)
    def strona(pref, lewe):
        czesci = [x for x in meshe if x.name.startswith(pref)]
        lo, hi = bb(czesci)
        # the door's glass and mirror: meshes lying inside the door's box (a few cm round it) on its side
        for x in meshe:
            if x in czesci or any(x.name.startswith(p) for p in ("tire", "wheel", "brake", "interior", "seat")):
                continue
            l2, h2 = bb([x])
            if (l2.x > lo.x - .06 and h2.x < hi.x + .25 and l2.y > lo.y - .03 and h2.y < hi.y + .03 and l2.z > lo.z - .02
                    and h2.z < hi.z + .35 and ("window" in x.name or "mirror" in x.name or "glass" in x.name.lower())):
                czesci.append(x)
        zawias = Vector((hi.x if lewe else lo.x, lo.y + .02, lo.z + (hi.z - lo.z) * .55))
        return czesci, zawias
    drzwi = {"FL": strona("door.l", True), "FR": strona("door.r", False)}
    ster = [x for x in meshe if x.name.startswith(("steering-wheel-rim", "steering-wheel-frame", "steering-wheel-center"))]
    return kola, drzwi, ster


def wezel(nazwa, polozenie, dzieci, macierz=None):
    e = bpy.data.objects.new(nazwa, None); bpy.context.scene.collection.objects.link(e)
    e.matrix_world = macierz if macierz is not None else Matrix.Translation(polozenie)
    bpy.context.view_layer.update()
    for d in dzieci:
        mw = d.matrix_world.copy(); d.parent = e; d.matrix_world = mw
    return e


def przygotuj(key, kola, drzwi, ster, out):
    cfg = AUTA[key]
    for m in bpy.data.materials:                                  # nothing glowing (the owner's rule)
        if m.node_tree and "Principled BSDF" in m.node_tree.nodes:
            b = m.node_tree.nodes["Principled BSDF"]
            if "Emission Strength" in b.inputs:
                b.inputs["Emission Strength"].default_value = 0
    meshe = [x for x in bpy.data.objects if x.type == "MESH"]
    for x in meshe:                                               # free them from the source's rig and nodes, world kept
        mw = x.matrix_world.copy(); x.parent = None; x.matrix_world = mw
    for x in [x for x in bpy.data.objects if x.type in ("EMPTY", "ARMATURE")]:
        bpy.data.objects.remove(x)
    bpy.context.view_layer.update()
    # the wheels, the doors, the steering wheel under their nodes
    for r, czesci in kola.items():
        lo, hi = bb(czesci); wezel("Wheel " + r, (lo + hi) * .5, czesci)
    for r, (czesci, zawias) in drzwi.items():
        wezel("BX_DoorPivot_" + r, zawias, czesci)
    if ster:
        v = np.array([tuple(x.matrix_world @ w.co) for x in ster for w in x.data.vertices])
        c = v.mean(0); _, _, vt = np.linalg.svd(v - c); n = Vector(vt[2]).normalized()
        if n.y > 0:
            n = -n                                                # along the column away from the driver: toward the nose (-y)
        Y = -n; Z = (Vector((0, 0, 1)) - Vector((0, 0, 1)).dot(Y) * Y).normalized(); X = Y.cross(Z)
        wezel("BX_Kierownica", None, ster, Matrix.Translation(Vector(c)) @ Matrix((X, Y, Z)).transposed().to_4x4())
    # the root: real length, the middle over the origin, the tyres on the ground
    korzen = bpy.data.objects.new(cfg["nazwa"], None); bpy.context.scene.collection.objects.link(korzen)
    for x in [x for x in bpy.data.objects if x.parent is None and x is not korzen]:
        x.parent = korzen
    bpy.context.view_layer.update()
    lo, hi = bb([x for x in bpy.data.objects if x.type == "MESH"])
    s = cfg["dl"] / (hi.y - lo.y); korzen.scale = (s, s, s); bpy.context.view_layer.update()
    lo, hi = bb([x for x in bpy.data.objects if x.type == "MESH"])
    korzen.location -= Vector(((lo.x + hi.x) * .5, (lo.y + hi.y) * .5, lo.z)); bpy.context.view_layer.update()
    for im in bpy.data.images:                                    # the phone's budget: 2048 at most
        if im.size[0] > 2048:
            im.scale(2048, int(2048 * im.size[1] / im.size[0]))
    trojkaty = sum(len(p.vertices) - 2 for x in bpy.data.objects if x.type == "MESH" for p in x.data.polygons)
    def eksport(plik):
        bpy.ops.export_scene.gltf(filepath=str(plik), export_format="GLB", export_image_format="JPEG", export_jpeg_quality=88,
                                  export_apply=True, export_yup=True, export_extras=False)
    eksport(out / (key + ".glb"))
    for x in [x for x in bpy.data.objects if x.type == "MESH"]:
        if len(x.data.polygons) > 200:
            md = x.modifiers.new("lod", "DECIMATE"); md.ratio = .3
    eksport(out / (key + "_lod1.glb"))
    lo, hi = bb([x for x in bpy.data.objects if x.type == "MESH"])
    return dict(nazwa=cfg["nazwa"], dlugosc=round(hi.y - lo.y, 3), szerokosc=round(hi.x - lo.x, 3), wysokosc=round(hi.z - lo.z, 3),
                trojkaty=trojkaty, lakier=cfg["farba"], kola=["Wheel " + r for r in KOLA], drzwi=["BX_DoorPivot_" + r for r in drzwi],
                kierownica="BX_Kierownica" if ster else None)


def main(argv):
    if len(argv) < 4:
        raise SystemExit(__doc__)
    fbx, tex, glb, out = Path(argv[0]), Path(argv[1]), Path(argv[2]), Path(argv[3]); out.mkdir(parents=True, exist_ok=True)
    katalog = {"cel": "pojazdy_salon_03", "auta": {}}
    bpy.ops.wm.read_factory_settings(use_empty=True)
    katalog["auta"]["hypergt_bx10018"] = przygotuj("hypergt_bx10018", *phoenix(fbx, tex, out), out)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    katalog["auta"]["grancoupe_bx10019"] = przygotuj("grancoupe_bx10019", *coupe(glb), out)
    (out / "katalog.json").write_text(json.dumps(katalog, ensure_ascii=False, indent=1), encoding="utf-8")
    print("AUTA_SALONU_03", json.dumps(katalog, ensure_ascii=False), flush=True)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:])
