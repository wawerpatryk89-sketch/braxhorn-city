"""MIASTO MISTRZÓW - the owner's new motorboats for the marina (9.12.2026 22:57: "Zobacz, jaką ... stworzył motorówkę ... Tylko
trzeba dać tekstury nanieść na nią i dać prawdziwe te śmigło do tego ... Poprawić tylko takie rzeczy"; 23:12 "Tekstury dodaj,
nie? ... Śmigło, żeby się ruszało"; 23:16 Apex X12 "popraw, tekstury daj"). His models (made with GPT, clean geometry, one
material per part, no UVs, no textures) made ready for the phone and the marina:
  - the bow to glTF +z, the real length (the berths' fingers are 9 m: at most 8.8 m), the middle over the origin, the keel on
    y = 0;
  - UVs by box projection in real metres (each face on its main axis, the material's tile size), the Poly Haven maps on the
    parts that are a material and not a paint: the upholstery leather_white in the part's own colour, the deck and the swim
    platform teak_veneer, the woven carbon fabric_pattern_05 dark and glossy, the metal metal_plate, the rubber rubber_tiles;
    the lacquers stay a deep glossy paint (a gelcoat has no grain);
  - the propellers made real: each a three-bladed bronze-steel screw (hub, twisted blades with rake) built where his stood,
    on its own node BX_Sruba_L / BX_Sruba_P at the hub, its glTF +z along the shaft (BraxVessel turns them with the speed);
  - the steering wheel on BX_Kierownica at its centre, its glTF +z along the column away from the driver (it turns with the
    helm);
  - nothing glowing; the profile beside it (<key>.json): the helm (hub, rim radius, the driver's hips), the length and beam.
Blender (bpy) only; never starts Unity, a build or a workflow.

    python motorowki_02.py OUT_DIR KEY=GLB [KEY=GLB ...]      (OUT_DIR/<key>.glb, <key>_lod1.glb, <key>.json, katalog.json)
    python3 ../salon/przygotuj_auta_salonu.py OUT_PARENT --target motorowki_02 --pack-name braxhorn-sklep-motorowki-02 --pack
"""
import json
import math
import sys
from pathlib import Path

import bpy  # first: the bpy wheel provides bmesh and mathutils only after it
import bmesh
import numpy as np
from mathutils import Matrix, Vector

TEX = Path("/tmp/trk/tex")
DLUGOSC_MAX = 8.8
# (part of the material's name, lower case) -> (Poly Haven slug, tile in metres, roughness, metallic, tinted by the part's colour)
# Checked close up 9.12.2026: Poly Haven has no carbon weave and no brushed alloy (fabric_pattern_05 is a checked cloth,
# metal_plate a rusty tread plate, rubber_tiles a tiled floor): those parts stay plain, glossy or metallic, not a wrong map.
MATERIALY = (
    (("leather", "upholstery", "stitching"), "leather_white", .55, .5, 0., True),
    (("deck traction", "non-slip", "non_slip", "grip rubber"), "teak_veneer", 1.2, .62, 0., False),
)
GOLE = (                                                                  # (part of the name) -> (roughness, metallic)
    (("carbon",), .18, .05),
    (("alloy", "gunmetal"), .3, .9),
    (("rubber",), .85, 0.),
)
LAKIER = ("lacquer", "hull", "graphite", "cobalt", "white", "accent", "highlight", "navy")


def DWUSTRONNE(glb):
    """the source's materials (most of them) marked double-sided in its glTF JSON"""
    import struct
    b = Path(glb).read_bytes(); n = struct.unpack("<I", b[12:16])[0]
    mats = json.loads(b[20:20 + n]).get("materials", [])
    return sum(1 for m in mats if m.get("doubleSided")) > len(mats) / 2      # (the Racer's glass alone is not his model)


def obroc_niewidoczne(n_promieni=80000):
    """the faces an island's recalculation cannot settle (open sheets: a deck, a seat's shell, the tunnel between a
    catamaran's hulls) turned by what sees them from outside: rays from all round the boat (above the water and a little
    under), each face counting the hits on its front and on its back; turned when its back is seen more"""
    import random
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get(); sc = bpy.context.scene
    lo, hi = bb(meshe()); rnd = random.Random(7)
    licz = {}
    for _ in range(n_promieni):
        t = Vector((rnd.uniform(lo.x, hi.x), rnd.uniform(lo.y, hi.y), rnd.uniform(lo.z, hi.z)))
        th = rnd.uniform(0, 2 * math.pi); ph = rnd.uniform(-.35, 1.4)
        d = Vector((math.cos(th) * math.cos(ph), math.sin(th) * math.cos(ph), math.sin(ph)))
        hit, loc, nor, idx, ob, _ = sc.ray_cast(dg, t + d * 20, -d)
        if hit and ob.type == "MESH":
            k = licz.setdefault((ob.name, idx), [0, 0])
            k[0 if nor.dot(d) > 0 else 1] += 1
    obrocone = 0
    for x in meshe():
        zle = [i for (nazwa, i), (p, t) in licz.items() if nazwa == x.name and t > p and t >= 2]
        if zle:
            bm = bmesh.new(); bm.from_mesh(x.data); bm.faces.ensure_lookup_table()
            bmesh.ops.reverse_faces(bm, faces=[bm.faces[i] for i in zle if i < len(bm.faces)])
            bm.to_mesh(x.data); bm.free(); obrocone += len(zle)
    print("MOTOROWKA_02 sciany obrocone na zewnatrz:", obrocone, flush=True)


def bb(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    return (Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))),
            Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts))))


def meshe():
    return [o for o in bpy.data.objects if o.type == "MESH"]


def obraz(slug, kind):
    p = TEX / ("%s_%s.jpg" % (slug, kind))
    im = bpy.data.images.get(p.name) or bpy.data.images.load(str(p))
    if kind != "diff":
        im.colorspace_settings.name = "Non-Color"
    if im.size[0] > 1024:
        im.scale(1024, 1024)
    return im


def ustaw_material(m):
    """a material by its name: a Poly Haven surface (its tile size returned) or a glossy paint (None)"""
    nt = m.node_tree; b = nt.nodes.get("Principled BSDF")
    if b is None:
        return None
    kolor = tuple(b.inputs["Base Color"].default_value)
    nazwa = m.name.lower()
    if "glass" in nazwa or "screen" in nazwa:
        b.inputs["Roughness"].default_value = .04; return None
    if any(k in nazwa for k in ("navigation", "display", "light")):
        if "Emission Strength" in b.inputs:
            b.inputs["Emission Strength"].default_value = 0                # nothing glowing (the owner's rule)
        return None
    if any(n.type == "TEX_IMAGE" and n.image for n in nt.nodes):        # his own map (the Apex's woven carbon) kept
        return .25
    for klucze, rough, metal in GOLE:
        if any(k in nazwa for k in klucze):
            b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
            return None
    for klucze, slug, tile, rough, metal, tint in MATERIALY:
        if any(k in nazwa for k in klucze):
            t = nt.nodes.new("ShaderNodeTexImage"); t.image = obraz(slug, "diff")
            if tint:                                                     # the map's grain in the part's own colour
                mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; mix.inputs[0].default_value = 1
                nt.links.new(t.outputs["Color"], mix.inputs[6]); mix.inputs[7].default_value = kolor
                nt.links.new(mix.outputs[2], b.inputs["Base Color"])
            else:
                nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
            tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = obraz(slug, "nor")
            nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
            b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
            return tile
    if any(k in nazwa for k in LAKIER):                                  # the gelcoat: deep and glossy
        b.inputs["Roughness"].default_value = .16; b.inputs["Metallic"].default_value = .15
    return None


def uv_pudelko(o, tile):
    """box-projected UVs in real metres: each face on its main axis, tile metres per repeat"""
    me = o.data; bm = bmesh.new(); bm.from_mesh(me)
    uv = bm.loops.layers.uv.verify(); mw = o.matrix_world
    for f in bm.faces:
        n = (mw.to_3x3() @ f.normal); ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = mw @ l.vert.co; a, b = [p[i] for i in range(3) if i != ax]
            l[uv].uv = (a / tile, b / tile)
    bm.to_mesh(me); bm.free()


def sruba(nazwa, hub, r, kierunek):
    """a real three-bladed screw: a hub and three twisted, raked blades (solidified); its node's glTF +z along the shaft"""
    me = bpy.data.meshes.new(nazwa + "_mesh"); bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=r * .26, radius2=r * .2, depth=r * .9)
    nu, nv = 10, 6
    for k in range(3):
        a0 = k * 2 * math.pi / 3; verts = []
        for i in range(nu + 1):
            s = i / nu; rr = r * (.24 + .76 * s)
            szer = r * (.55 - .25 * s * s) * (1 - .55 * s ** 3)               # wide at the root, rounded at the tip
            skret = math.radians(35 - 18 * s) * kierunek                    # the pitch angle falls toward the tip
            rzad = []
            for j in range(nv + 1):
                t = (j / nv - .5) * szer
                ang = a0 + t / max(rr, 1e-3)
                x, y = rr * math.cos(ang), rr * math.sin(ang)
                z = t * math.tan(skret) + s * r * .08                        # the blade's pitch and its rake
                rzad.append(bm.verts.new((x, y, z)))
            verts.append(rzad)
        for i in range(nu):
            for j in range(nv):
                bm.faces.new((verts[i][j], verts[i + 1][j], verts[i + 1][j + 1], verts[i][j + 1]))
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nazwa + "_lopaty", me); bpy.context.scene.collection.objects.link(o)
    sol = o.modifiers.new("grubosc", "SOLIDIFY"); sol.thickness = r * .05
    bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="grubosc")
    for p in me.polygons:
        p.use_smooth = True
    m = bpy.data.materials.get("Sruba") or bpy.data.materials.new("Sruba"); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (.72, .62, .45, 1)   # nickel-aluminium bronze
    b.inputs["Metallic"].default_value = 1; b.inputs["Roughness"].default_value = .22
    me.materials.append(m)
    e = bpy.data.objects.new(nazwa, None); bpy.context.scene.collection.objects.link(e)
    # the node unturned: its glTF +z is the bow, along the shaft (checked 9.12 in the exported JSON: a node turned 90 degrees
    # about x had its +z pointing down); the blades' own axis (the mesh's z) turned onto the shaft (Blender -y)
    e.matrix_world = Matrix.Translation(hub)
    o.parent = e; o.matrix_parent_inverse = Matrix.Identity(4)
    o.matrix_basis = Matrix.Rotation(math.radians(90), 4, "X")
    return e


def przygotuj(key, glb, out):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(glb))
    for x in meshe():                                                     # free from the source's nodes, world kept
        mw = x.matrix_world.copy(); x.parent = None; x.matrix_world = mw
    for x in [x for x in bpy.data.objects if x.type == "EMPTY"]:
        bpy.data.objects.remove(x)
    bpy.context.view_layer.update()
    # the bow: the end whose top is narrower (a pointed bow, a broad transom); turned to -y (glTF +z)
    lo, hi = bb(meshe()); L = hi.y - lo.y
    pts = [x.matrix_world @ v.co for x in meshe() for v in x.data.vertices]
    def szer(znak):
        sel = [p.x for p in pts if znak * (p.y - (lo.y + hi.y) / 2) > L * .38 and p.z > lo.z + (hi.z - lo.z) * .35]
        return (max(sel) - min(sel)) if sel else 0
    korzen = bpy.data.objects.new(key, None); bpy.context.scene.collection.objects.link(korzen)
    for x in meshe():
        x.parent = korzen
    if szer(1) < szer(-1):                                                # the bow at +y: turned round
        korzen.rotation_euler.z = math.pi
    bpy.context.view_layer.update()
    lo, hi = bb(meshe()); s = min(1., DLUGOSC_MAX / (hi.y - lo.y)); korzen.scale = (s, s, s); bpy.context.view_layer.update()
    lo, hi = bb(meshe()); korzen.location -= Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z)); bpy.context.view_layer.update()
    for x in meshe():                                                     # the root's turn and scale into the meshes
        mw = x.matrix_world.copy(); x.parent = None; x.matrix_world = mw
        bpy.context.view_layer.objects.active = x; x.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.data.objects.remove(korzen)
    # his double-sided models (the Apex, 9.12: one side of every mirrored part had its faces turned in, its hull's port side
    # lit from inside): the faces turned out, each island consistently (a phone draws one side)
    if DWUSTRONNE(glb):
        for x in meshe():
            bm = bmesh.new(); bm.from_mesh(x.data)
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            bm.to_mesh(x.data); bm.free()
        obroc_niewidoczne()
    # the materials and the UVs
    kafle = {m.name: ustaw_material(m) for m in bpy.data.materials if m.node_tree}
    for x in meshe():
        t = [kafle.get(m.name) for m in x.data.materials if m]
        t = [v for v in t if v]
        if t and not x.data.uv_layers:                                    # his own UVs (where he made them) kept
            uv_pudelko(x, min(t))
    # the propellers: his gone, real ones in their place
    for strona, pref in (("L", "Port_propeller"), ("P", "Starboard_propeller")):
        stare = [x for x in meshe() if x.name.startswith(pref)]
        if not stare:
            continue
        l, h = bb(stare); hub = (l + h) * .5; r = max(h.x - l.x, h.z - l.z) * .5
        for x in stare:
            bpy.data.objects.remove(x)
        sruba("BX_Sruba_" + strona, hub, r, 1 if strona == "P" else -1)
    # the steering wheel on its node
    ster = [x for x in meshe() if x.name.startswith("Steering_wheel")]
    piasta = wieniec = None
    if ster:
        v = np.array([tuple(x.matrix_world @ w.co) for x in ster for w in x.data.vertices])
        c = v.mean(0); _, sv, vt = np.linalg.svd(v - c); n = Vector(vt[2]).normalized()
        if n.y > 0:
            n = -n
        Y = -n; Z = (Vector((0, 0, 1)) - Vector((0, 0, 1)).dot(Y) * Y).normalized(); X = Y.cross(Z)
        e = bpy.data.objects.new("BX_Kierownica", None); bpy.context.scene.collection.objects.link(e)
        e.matrix_world = Matrix.Translation(Vector(c)) @ Matrix((X, Y, Z)).transposed().to_4x4()
        bpy.context.view_layer.update()
        for x in ster:
            mw = x.matrix_world.copy(); x.parent = e; x.matrix_world = mw
        d = np.linalg.norm((v - c) - np.outer((v - c) @ np.array(n), np.array(n)), axis=1)
        piasta, wieniec = Vector(c), float(np.percentile(d, 90))
    # the driver's hips: behind the wheel (toward the stern, +y), on the seat's top found by a ray
    biodra = None
    dg = bpy.context.evaluated_depsgraph_get()
    def promien(p, kier=Vector((0, 0, -1))):
        hit, loc, nor, idx, ob, _ = bpy.context.scene.ray_cast(dg, p, kier)
        if not hit or ob.type != "MESH":
            return None
        mi = ob.data.polygons[idx].material_index if idx < len(ob.data.polygons) else 0
        mat = ob.data.materials[mi].name.lower() if ob.data.materials and ob.data.materials[mi] else ""
        return loc, nor, ob, mat
    if piasta is not None:
        # the driver's cushion behind the wheel: the run of upholstered tops (within 6 cm of the first one) going aft; the hips
        # 15 cm in front of its back end (the backrest), not on its front edge (checked 9.12 in a cut-away render)
        poduszka = []
        for i in range(48):
            dy = .20 + .025 * i
            h = promien(Vector((piasta.x, piasta.y + dy, piasta.z + 2)))
            ok = h and h[1].z > .7 and h[0].z < piasta.z + .1 and any(k in h[3] for k in ("leather", "upholstery"))
            if ok and (not poduszka or abs(h[0].z - poduszka[0].z) < .06):
                poduszka.append(h[0])
            elif poduszka:
                break
        if poduszka:
            y = max(poduszka[0].y, poduszka[-1].y - .15)
            z = min(p.z for p in poduszka)
            biodra = Vector((piasta.x, y, z + .11))
    # the hull (its own meshes: the drives, the wheel and the screws apart), its bottom, the stern's deck, the topsides' bands
    kadlub = [x for x in meshe() if ("hull" in x.name.lower() or "lacquer" in x.name.lower())
              and not any(k in x.name.lower() for k in ("drive", "steer", "propel"))]
    lo, hi = bb(meshe())
    dno = min((x.matrix_world @ v.co).z for x in kadlub for v in x.data.vertices) if kadlub else lo.z
    srodek = (lo + hi) * .5; L = hi.y - lo.y
    rufa = None
    for i in range(30):
        y = hi.y - .05 - .05 * i
        h = promien(Vector((srodek.x, y, hi.z + 2)))
        if h and h[2] in kadlub and h[1].z > .5 and h[0].z > dno + .45 * (hi.z - dno) * .5:
            rufa = h[0]; break
    def pas(y, strona):
        trafy = []
        z = hi.z
        while z > dno:
            h = promien(Vector((srodek.x + strona * 6, y, z)), Vector((-strona, 0, 0)))
            # the painted topsides: the hull's own faces looking out, not its dark bottom, rubbing strake or a carbon trim
            if h and h[2] in kadlub and strona * h[1].x > .55 and not any(k in h[3] for k in ("graphite", "navy", "shadow", "rubber", "carbon")):
                trafy.append(h)
            else:
                trafy.append(None)
            z -= .02
        best, cur = [], []
        for t in trafy + [None]:
            if t:
                cur.append(t)
            else:
                if len(cur) > len(best):
                    best = cur
                cur = []
        if len(best) < 5:
            return None
        m = best[len(best) // 2]
        return dict(p=m[0], n=m[1], h=len(best) * .02)
    znaki = {}
    for nazwa, y in (("napis", srodek.y + .10 * L), ("numer", lo.y + .27 * L)):
        for strona, s_ in ((1, "lewa"), (-1, "prawa")):                # Blender +x = glTF +x = the boat's port (left) side
            r = pas(y, strona)
            if r:
                znaki[nazwa + "_" + s_] = r
    for m in bpy.data.materials:
        if m.node_tree and "Principled BSDF" in m.node_tree.nodes and "Emission Strength" in m.node_tree.nodes["Principled BSDF"].inputs:
            m.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 0
    bpy.ops.export_scene.gltf(filepath=str(out / (key + ".glb")), export_format="GLB", export_image_format="JPEG",
                              export_jpeg_quality=88, export_apply=True, export_yup=True)
    g = lambda v: [round(v.x, 3), round(v.z, 3), round(-v.y, 3)] if v is not None else None   # Blender -> glTF
    prof = dict(dlugosc=round(hi.y - lo.y, 3), szerokosc=round(hi.x - lo.x, 3), wysokosc=round(hi.z - lo.z, 3),
                trojkaty=sum(len(p.vertices) - 2 for x in meshe() for p in x.data.polygons),
                piasta=g(piasta), wieniec=round(wieniec, 3) if wieniec else None, biodra=g(biodra),
                sruby=[x.name for x in bpy.data.objects if x.name.startswith("BX_Sruba_") and x.type == "EMPTY"],
                dno=round(dno, 3), rufa=g(rufa),
                znaki=[dict(nazwa=k, p=g(v["p"]), n=g(v["n"]), h=round(v["h"], 3)) for k, v in znaki.items()])   # (a list: Unity's JsonUtility)
    (out / (key + ".json")).write_text(json.dumps(prof, ensure_ascii=False, indent=1), encoding="utf-8")
    # the far level (LOD1): every part decimated to 30 %, nothing moving (the screws and the wheel stay on LOD0)
    for x in meshe():
        if len(x.data.polygons) > 60:
            d = x.modifiers.new("lod1", "DECIMATE"); d.ratio = .3
    bpy.ops.export_scene.gltf(filepath=str(out / (key + "_lod1.glb")), export_format="GLB", export_image_format="JPEG",
                              export_jpeg_quality=88, export_apply=True, export_yup=True)
    kat = out / "katalog.json"
    k = json.loads(kat.read_text(encoding="utf-8")) if kat.exists() else {"auta": {}}
    k["auta"][key] = dict(prof)
    kat.write_text(json.dumps(k, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("MOTOROWKA_02", key, json.dumps(prof), flush=True)
    return prof


def main(argv):
    if len(argv) < 2:
        raise SystemExit(__doc__)
    out = Path(argv[0]); out.mkdir(parents=True, exist_ok=True)
    for a in argv[1:]:
        key, glb = a.split("=", 1)
        przygotuj(key, Path(glb), out)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:])
