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


# 22:31-22:32 (owner, speed_boat_05.glb and fast_boat_13.glb: "nie wiem, pokombinuj coś z tych, pomaluj jeszcze coś, daj
# napisy nasze ... te chorągiewki powiewne"): two Sketchfab runabouts by agt14032013 (CC BY 4.0), checked close up 10.12 -
# clean hulls, twin inboard screws and a rudder of their own, one helm seat; their textures were photographs (knotted pine
# on the hull, seats looking like concrete, brushed-steel pictures): every one replaced (Poly Haven, or a plain finish),
# their dense meshes (0.55-0.61 M triangles) brought down for the phone, their own screws (loose parts of the chrome mesh by
# the stern) and their wheel put on BX_Sruba_L/P and BX_Kierownica. (source material) -> (new name, Poly Haven slug or None,
# tile m, roughness, metallic, tint / colour)
MAHON = (.80, .40, .24)
SZKLO = ("Windscreen glass", None, 0, .05, 0., (.32, .38, .44))         # (10.12: lighter it read as white plastic)
CHROM = ("Chrome alloy", None, 0, .16, 1., (.86, .87, .89))
CZARNY = ("Black alloy", None, 0, .3, .9, (.05, .05, .06))
KONFIG = {
    "speedster": dict(
        mats={"acmat_3": ("Hull mahogany", "smoked_walnut_veneer", 1.4, .2, 0., MAHON),
              "acmat_9": ("Deck mahogany", "smoked_walnut_veneer", 1.4, .2, 0., MAHON),
              "acmat_4": ("Seat leather", "leather_white", .55, .5, 0., (.86, .82, .72)),
              "acmat_14": ("Wheel leather", "leather_white", .3, .45, 0., (.16, .16, .17)),
              "acmat_10": ("Floor teak", "teak_veneer", 1.2, .6, 0., None),
              "acmat_6": ("Boot top lacquer", None, 0, .16, .1, (.42, .03, .05)),
              "acmat_12": SZKLO, "acmat_1": CHROM, "acmat_2": CHROM,
              "acmat_0": CZARNY, "acmat_13": CZARNY, "acmat_15": CZARNY, "acmat_16": CZARNY, "acmat_17": CZARNY,
              "acmat_7": ("Switch blue", None, 0, .3, .5, (.1, .45, .6)), "acmat_11": ("Plate white", None, 0, .4, 0., (.9, .9, .9))},
        ster=("Object_6", "Object_7"), znaki_male=True),
    "gt": dict(
        mats={"acmat_1": ("Hull dark mahogany", "lacquered_cherry_wood", 1.4, .18, 0., None),
              "acmat_6": ("Platform teak", "teak_veneer", 1.2, .6, 0., None),
              "acmat_5": ("Seat leather", "leather_white", .55, .5, 0., (.86, .82, .72)),
              "acmat_11": ("Wheel mahogany", "smoked_walnut_veneer", .4, .25, 0., MAHON),
              "acmat_10": SZKLO, "acmat_0": CHROM, "acmat_2": CHROM, "acmat_7": CZARNY,
              "acmat_3": ("Lamp red", None, 0, .3, 0., (.7, .05, .05)), "acmat_8": ("Switch blue", None, 0, .3, .5, (.1, .3, .7))},
        ster=("Object_3",)),
}


# 10.12 (owner 02:49, Braxhorn_Vortex_R12.glb: "Tylko kierownicę trzeba poprawić i w ogóle poprawiaj to, co jest źle i tekstury
# dawaj"): his models' own faults put right - (key) -> the wheel moved to the driver (its hub this far ahead of his hips and
# above them, metres; GPT's long column replaced by a new one from the dash), the topsides' graphite allowed for the marks
POPRAWKI = {
    # Braxhorn Vortex R12 (10.12 02:49 "kierownicę trzeba poprawić i w ogóle poprawiaj to, co jest źle"): GPT's colours did not
    # match their own names - "Pearl titanium white" a dull dark grey, "Electric cobalt" and "Ice blue accent" a sand gold, the
    # screens' "Display cyan" amber; each made what its name says (linear RGB): the topsides pearl white, the stripes
    # electric cobalt, the accents ice blue, the screens cyan (the harbour's second Vortex: Kolory02 vortex_grafit)
    # (03:26 owner of the Vortex's close-up: "A ty masz tutaj tekstury na pewno jakieś?"; "wszędzie mają być tekstury, lakiery
    # najlepsze"): the leather's grain at 22 cm (at 55 cm it read as plastic), GPT's own woven picture on the cockpit's floor
    # and pads replaced by Poly Haven's wool (Poly Wool Herringbone, near black: a woven marine carpet)
    "vortex": dict(ster_popraw=(.62, .36), pas_grafit=True, skora=.22,
                   zamiany={"Woven carbon fiber": ("poly_wool_herringbone", .5, .92, 0., (.17, .17, .18))},
                   kolory={"Pearl titanium white": (.80, .81, .82), "Electric cobalt": (0., .063, .41),
                           "Ice blue accent": (.38, .64, .83), "Display cyan": (0., .58, .79)}),
}


def wyspy_obiektu(o):
    """the object's loose pieces (welded at 0.5 mm): [vertex index arrays]"""
    me = o.data; n = len(me.vertices)
    if n == 0:
        return []
    co = np.empty(n * 3); me.vertices.foreach_get("co", co); co = co.reshape(n, 3)
    _, inv = np.unique(np.round(co / .0005).astype(np.int64), axis=0, return_inverse=True); inv = inv.ravel()
    ev = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ev); ev = inv[ev.reshape(-1, 2)]
    rodzic = np.arange(inv.max() + 1)
    def korz(a):
        while rodzic[a] != a:
            rodzic[a] = rodzic[rodzic[a]]; a = rodzic[a]
        return a
    for a, b in ev:
        ra, rb = korz(a), korz(b)
        if ra != rb:
            rodzic[ra] = rb
    k = np.array([korz(i) for i in range(len(rodzic))])[inv]
    return [np.where(k == r)[0] for r in np.unique(k)]


def popraw_kierownice(ster, biodra, przed, nad):
    """the wheel to the driver (owner 10.12 02:49 "kierownicę trzeba poprawić"; 02:53 "kierownica za bardzo nie idzie na wprost,
    czy nie powinna leciutko do góry iść ... delikatnie ... albo obudowę mieć"): GPT's column out - every vertex of the wheel's
    meshes more than 6 cm before the rim's plane toward the dash (the column grows out of the hub in one piece, so it goes by
    its distance, not as a loose part) - the rim, spokes and hub moved so that the hub stands `przed` m ahead of the hips and
    `nad` m above them, the wheel square to a new column that rises gently from the dash's point where the old one met it
    (an anodised tube, 25 mm) to the driver, its first half in a tapered graphite cowl"""
    if not ster:
        return ster
    # the rim: the wheel's flattest mesh (its normal: the smallest spread)
    def rozklad(o):
        pts = np.array([tuple(o.matrix_world @ v.co) for v in o.data.vertices]); c = pts.mean(0)
        _, sv, vt = np.linalg.svd(pts - c, full_matrices=False)
        return pts, c, sv, vt
    dane = {o.name: rozklad(o) for o in ster if len(o.data.vertices) >= 8}
    if not dane:
        return ster
    obr = max(dane, key=lambda k: (dane[k][2][1] / max(dane[k][2][2], 1e-6)) * len(dane[k][0]))
    _, c, _, vt = dane[obr]; n = Vector(vt[2]).normalized(); c = Vector(c)
    if n.y > 0:
        n = -n                                                            # the wheel's normal toward the bow (Blender -y)
    kolumna = {}
    for o in ster:
        d = [((o.matrix_world @ v.co) - c).dot(n) for v in o.data.vertices]
        idx = [i for i, x in enumerate(d) if x > .06]
        if idx:
            kolumna[o.name] = (o, idx, max(idx, key=lambda i: d[i]))
    if not kolumna:
        print("MOTOROWKA_02 kierownica: brak kolumny przed kołem - bez poprawki", flush=True); return ster
    # the dash's point: the column's vertex farthest before the rim
    D = max((o.matrix_world @ o.data.vertices[k].co for o, _, k in kolumna.values()), key=lambda p: (p - c).dot(n))
    H = biodra + Vector((0, -przed, nad))
    a = (H - D).normalized()                                              # from the dash up to the driver
    R = (-n).rotation_difference(a).to_matrix().to_4x4()                  # the wheel's back (toward the driver) along a
    M = Matrix.Translation(H) @ R @ Matrix.Translation(-c)
    for o, idx, _ in kolumna.values():
        bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[bm.verts[i] for i in idx], context="VERTS"); bm.to_mesh(o.data); bm.free()
    for o in ster:
        if len(o.data.vertices):
            o.matrix_world = M @ o.matrix_world
    stop = H - a * .05
    dl = (stop - D).length
    mat = next((m for m in bpy.data.materials if "alloy" in m.name.lower()), None)
    grafit = next((m for m in bpy.data.materials if "graphite" in m.name.lower() or "grafit" in m.name.lower()), mat)
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=.025, depth=dl, location=(D + stop) * .5)
    rura = bpy.context.object; rura.name = "Steering_column_BX"
    rura.rotation_euler = (stop - D).to_track_quat("Z", "Y").to_euler()
    if mat:
        rura.data.materials.append(mat)
    # the cowl (the owner's "obudowę"): the dash's pod round the column's first 55 %, 70 mm round at the dash to 42 mm
    ob = dl * .55
    bpy.ops.mesh.primitive_cone_add(vertices=24, radius1=.07, radius2=.042, depth=ob, location=D + a * ob * .5)
    oslona = bpy.context.object; oslona.name = "Steering_cowl_BX"
    oslona.rotation_euler = a.to_track_quat("Z", "Y").to_euler()
    if grafit:
        oslona.data.materials.append(grafit)
    bpy.context.view_layer.update()
    kat = math.degrees(math.asin(max(-1., min(1., a.z))))
    print("MOTOROWKA_02 kierownica poprawiona: piasta %s -> %s, kolumna %.2f m od deski, %.0f st. w górę do kierowcy, osłona %.2f m"
          % (tuple(round(x, 2) for x in c), tuple(round(x, 2) for x in H), dl, kat, ob), flush=True)
    # (the column and its cowl stay with the hull: the wheel's node turns the rim, spokes and hub alone)
    return [o for o in ster if o.name in bpy.data.objects and len(o.data.vertices) > 0]


def zamien_material(m, spec):
    """his photograph texture out: a Poly Haven map (its tile size returned) or a plain finish (None)"""
    nazwa, slug, tile, rough, metal, kolor = spec
    nt = m.node_tree; b = nt.nodes.get("Principled BSDF")
    for n in [n for n in nt.nodes if n.type == "TEX_IMAGE"]:
        nt.nodes.remove(n)
    m.name = nazwa
    b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    b.inputs["Base Color"].default_value = (*(kolor or (1, 1, 1)), 1)
    if nazwa == SZKLO[0]:
        b.inputs["Alpha"].default_value = .28; m.blend_method = "BLEND"
    if not slug:
        return None
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = obraz(slug, "diff")
    if kolor:
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; mix.inputs[0].default_value = 1
        nt.links.new(t.outputs["Color"], mix.inputs[6]); mix.inputs[7].default_value = (*kolor, 1)
        nt.links.new(mix.outputs[2], b.inputs["Base Color"])
    else:
        nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = obraz(slug, "nor")
    nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    return tile


def wydziel_sruby(material):
    """his own screws: loose parts of the meshes in `material` (merged first at 0.2 mm), near the stern and low, grouped
    within 0.25 m, each group a disc (its thinnest axis the shaft's); one per side, its own object"""
    lo, hi = bb(meshe()); L = hi.y - lo.y; H = hi.z - lo.z
    grupy = []
    for x in [x for x in meshe() if any(m and m.name == material for m in x.data.materials)]:
        me = x.data; n = len(me.vertices)
        co = np.empty(n * 3); me.vertices.foreach_get("co", co); co = co.reshape(n, 3)
        ev = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ev); ev = ev.reshape(-1, 2)
        rodzic = np.arange(n)
        def korz(a):
            while rodzic[a] != a:
                rodzic[a] = rodzic[rodzic[a]]; a = rodzic[a]
            return a
        for a, b in ev:
            ra, rb = korz(a), korz(b)
            if ra != rb:
                rodzic[ra] = rb
        k = np.array([korz(i) for i in range(n)])
        wyspy = []
        for r in np.unique(k):
            idx = np.where(k == r)[0]; c = co[idx].mean(0)
            if c[1] > hi.y - .3 * L and c[2] < lo.z + .45 * H and np.ptp(co[idx], 0).max() < .6:
                wyspy.append((idx, c))
        while wyspy:                                                      # the islands of one screw: within 0.25 m
            idx, c = wyspy.pop(0); razem = [idx]
            for w in list(wyspy):
                if np.linalg.norm(w[1] - c) < .25:
                    razem.append(w[0]); wyspy.remove(w)
            idx = np.concatenate(razem); pts = co[idx]; c = pts.mean(0)
            if len(idx) < 40 or not (.08 < np.ptp(pts, 0).max() < .6):
                continue
            _, sv, vt = np.linalg.svd(pts - c, full_matrices=False)
            if sv[2] < .55 * sv[1] and sv[1] > .5 * sv[0]:                   # a disc, not the shaft or the rudder
                grupy.append((x, idx, Vector(c), Vector(vt[2])))
    wynik = {}
    wybrane = {}
    for strona, znak in (("L", 1), ("P", -1)):                           # Blender +x = glTF +x = port
        kand = [g for g in grupy if znak * g[2].x > .05]
        if kand:
            wybrane[strona] = max(kand, key=lambda g: g[2].y)              # the aft-most on its side
            x, idx = wybrane[strona][:2]                                  # (marked by a vertex group: the first separation
            x.vertex_groups.new(name="BX_" + strona).add(idx.tolist(), 1., "REPLACE")   # renumbers the mesh - 10.12 the
    for strona, (x, idx, c, n) in wybrane.items():                        # GT's second screw took its whole chrome mesh)
        bpy.ops.object.select_all(action="DESELECT"); bpy.context.view_layer.objects.active = x; x.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="DESELECT")
        x.vertex_groups.active_index = x.vertex_groups["BX_" + strona].index
        bpy.ops.object.vertex_group_select()
        bpy.ops.mesh.separate(type="SELECTED"); bpy.ops.object.mode_set(mode="OBJECT")
        nowy = [o for o in bpy.context.selected_objects if o is not x][0]
        nowy.name = "BX_Sruba_%s_lopaty" % strona
        for g in list(nowy.vertex_groups):
            nowy.vertex_groups.remove(g)
        # the hub on the screw's own axis: the middle of its extent across the shaft (a bit of shaft in the group moved the mean)
        v = np.array([tuple(nowy.matrix_world @ w.co) for w in nowy.data.vertices]); nn = np.array(n)
        q = v - np.outer((v - np.array(c)) @ nn, nn)                      # onto the disc's plane through c
        u = np.cross(nn, [0, 0, 1.]); u /= np.linalg.norm(u); w_ = np.cross(nn, u)
        su, sw = (q - np.array(c)) @ u, (q - np.array(c)) @ w_
        c = Vector(np.array(c) + u * (su.max() + su.min()) / 2 + w_ * (sw.max() + sw.min()) / 2)
        if n.y > 0:
            n = -n
        Y = -n; Z = (Vector((0, 0, 1)) - Vector((0, 0, 1)).dot(Y) * Y).normalized(); X = Y.cross(Z)
        e = bpy.data.objects.new("BX_Sruba_" + strona, None); bpy.context.scene.collection.objects.link(e)
        e.matrix_world = Matrix.Translation(c) @ Matrix((X, Y, Z)).transposed().to_4x4()   # glTF +z (Blender -Y) along the shaft
        bpy.context.view_layer.update()
        mw = nowy.matrix_world.copy(); nowy.parent = e; nowy.matrix_world = mw
        wynik[strona] = e
    print("MOTOROWKA_02 sruby wlasne:", sorted(wynik), "z", len(grupy), "tarcz", flush=True)
    return wynik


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


# (10.12 03:26 "A ty masz tutaj tekstury na pewno jakieś?": Poly Haven's Leather White carries a fine grain at 7 % contrast -
# on a boat's seats it read as smooth plastic) its grain brought out 2.6 x round its mean (the same photograph, only its
# contrast), its roughness map linked (the grain's sheen) and its normal map at 1.8
SKORA_KONTRAST = 2.6


def obraz(slug, kind):
    if slug == "leather_white" and kind == "diff":
        p = TEX / "leather_white_bx_diff.jpg"
        if not p.exists():                                               # (bpy alone: no PIL in its venv)
            zr = bpy.data.images.load(str(TEX / "leather_white_diff.jpg")); w, h = zr.size
            px = np.empty(w * h * 4, np.float32); zr.pixels.foreach_get(px); px = px.reshape(-1, 4)
            sr = px[:, :3].mean(0); px[:, :3] = np.clip(sr + (px[:, :3] - sr) * SKORA_KONTRAST, 0, 1)
            nowy = bpy.data.images.new("leather_white_bx_diff", w, h); nowy.pixels.foreach_set(px.ravel())
            nowy.filepath_raw = str(p); nowy.file_format = "JPEG"; nowy.save()
            bpy.data.images.remove(zr); bpy.data.images.remove(nowy)
    else:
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
    zam = POPRAWKI.get(KLUCZ, {}).get("zamiany", {}).get(m.name)
    if zam:                                                              # (POPRAWKI: his picture out, a Poly Haven map in)
        for n in [n for n in nt.nodes if n.type == "TEX_IMAGE"]:
            nt.nodes.remove(n)
        b.inputs["Base Color"].default_value = (*zam[4], 1)
        return zamien_material(m, (m.name,) + zam)
    if any(n.type == "TEX_IMAGE" and n.image for n in nt.nodes):        # his own map (the Apex's woven carbon) kept
        return .25
    for klucze, rough, metal in GOLE:
        if any(k in nazwa for k in klucze):
            b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
            return None
    for klucze, slug, tile, rough, metal, tint in MATERIALY:
        if any(k in nazwa for k in klucze):
            if slug == "leather_white":
                tile = POPRAWKI.get(KLUCZ, {}).get("skora", tile)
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
            if slug == "leather_white":                                  # the grain's sheen and relief (SKORA_KONTRAST)
                nm.inputs["Strength"].default_value = 1.8
                tr = nt.nodes.new("ShaderNodeTexImage"); tr.image = obraz(slug, "rough")
                nt.links.new(tr.outputs["Color"], b.inputs["Roughness"])
            return tile
    if any(k in nazwa for k in LAKIER):                                  # the gelcoat: deep and glossy
        # (10.12 03:26 "lakiery najlepsze": a mirror-deep clear coat over a pearl / metallic base)
        b.inputs["Roughness"].default_value = .08; b.inputs["Metallic"].default_value = .25
    return None


def uv_pudelko(o, tile):
    """box-projected UVs in real metres: each face on its main axis, tile metres per repeat"""
    me = o.data; bm = bmesh.new(); bm.from_mesh(me)
    uv = bm.loops.layers.uv.verify(); mw = o.matrix_world
    for f in bm.faces:
        n = (mw.to_3x3() @ f.normal); ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = mw @ l.vert.co
            a, b = (p.y, p.x) if ax == 2 else (p.y, p.z) if ax == 0 else (p.x, p.z)   # the grain along the boat's length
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


def promien(p, kier=Vector((0, 0, -1))):
    """a ray: (where, its face's normal, the object, the face's material name lower-case) or None"""
    hit, loc, nor, idx, ob, _ = bpy.context.scene.ray_cast(bpy.context.evaluated_depsgraph_get(), p, kier)
    if not hit or ob.type != "MESH":
        return None
    mi = ob.data.polygons[idx].material_index if idx < len(ob.data.polygons) else 0
    mat = ob.data.materials[mi].name.lower() if ob.data.materials and ob.data.materials[mi] else ""
    return loc, nor, ob, mat


def biodra_za(piasta):
    """the driver's hips behind a wheel's hub: on his cushion's top (rays), 15 cm before its back end, 11 cm over it"""
    biodra = None
    if True:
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
    return biodra


KLUCZ = ""                                                                # the boat being prepared (POPRAWKI)


def przygotuj(key, glb, out):
    global KLUCZ
    KLUCZ = key
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(glb))
    for m in bpy.data.materials:                                          # (POPRAWKI: a colour made what its name says)
        kol = POPRAWKI.get(key, {}).get("kolory", {}).get(m.name)
        b = m.node_tree.nodes.get("Principled BSDF") if kol and m.use_nodes else None
        if b:
            b.inputs["Base Color"].default_value = (*kol, 1)
    for x in meshe():                                                     # free from the source's nodes, world kept
        mw = x.matrix_world.copy(); x.parent = None; x.matrix_world = mw
    for x in [x for x in bpy.data.objects if x.type == "EMPTY"]:
        bpy.data.objects.remove(x)
    bpy.context.view_layer.update()
    # the bow: the end whose top is narrower (a pointed bow, a broad transom); turned to -y (glTF +z)
    korzen = bpy.data.objects.new(key, None); bpy.context.scene.collection.objects.link(korzen)
    for x in meshe():
        x.parent = korzen
    lo, hi = bb(meshe())
    if hi.x - lo.x > hi.y - lo.y:                                         # (a model long along x: its length onto y)
        korzen.rotation_euler.z = math.pi / 2; bpy.context.view_layer.update(); lo, hi = bb(meshe())
    L = hi.y - lo.y
    pts = [x.matrix_world @ v.co for x in meshe() for v in x.data.vertices]
    def szer(znak):
        sel = [p.x for p in pts if znak * (p.y - (lo.y + hi.y) / 2) > L * .38 and p.z > lo.z + (hi.z - lo.z) * .35]
        return (max(sel) - min(sel)) if sel else 0
    if szer(1) < szer(-1):                                                # the bow at +y: turned round
        korzen.rotation_euler.z += math.pi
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
    kon = KONFIG.get(key)
    sruby_wlasne = {}
    if kon:
        # the Sketchfab runabouts: merged at 0.2 mm, their own screws apart, their dense meshes down to 8 % (at least 1500)
        for x in meshe():
            bm = bmesh.new(); bm.from_mesh(x.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0002)
            bm.to_mesh(x.data); bm.free()
        chrom = [m for m in bpy.data.materials if m.name in kon["mats"] and kon["mats"][m.name] is CHROM]
        for m in chrom:
            sruby_wlasne.update(wydziel_sruby(m.name))
        for x in meshe():
            n = len(x.data.polygons)
            if n > 3000 and not (x.parent and x.parent.name.startswith("BX_")):
                d = x.modifiers.new("lzej", "DECIMATE"); d.ratio = max(1500, n * .08) / n
                bpy.context.view_layer.objects.active = x; bpy.ops.object.modifier_apply(modifier="lzej")
        for x in meshe():                                                 # named by their material (the hull's "hull...")
            if x.name.startswith("Object_") and x.data.materials and x.data.materials[0]:
                spec = kon["mats"].get(x.data.materials[0].name)
                if spec:
                    x["zrodlo"] = x.name; x.name = spec[0].replace(" ", "_") + "_" + x.name
    # the materials and the UVs
    if kon:
        kafle = {m.name: zamien_material(m, kon["mats"][m.name]) for m in list(bpy.data.materials) if m.node_tree and m.name in kon["mats"]}
        kafle = {m.name: t for m in bpy.data.materials for k, t in kafle.items() if m.name == kon["mats"][k][0]}
        for x in meshe():
            t = [kafle.get(m.name) for m in x.data.materials if m]
            t = [v for v in t if v]
            if t:                                                         # his UVs fitted his photographs: ours in metres
                uv_pudelko(x, min(t))
    else:
        kafle = {m.name: ustaw_material(m) for m in bpy.data.materials if m.node_tree}
        for x in meshe():
            t = [kafle.get(m.name) for m in x.data.materials if m]
            t = [v for v in t if v]
            if t and not x.data.uv_layers:                                # his own UVs (where he made them) kept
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
    ster = [x for x in meshe() if x.name.startswith("Steering_wheel") or (kon and x.get("zrodlo", x.name) in kon["ster"])]
    piasta = wieniec = None
    popr = POPRAWKI.get(key, {})
    if ster and popr.get("ster_popraw"):
        v0 = np.array([tuple(x.matrix_world @ w.co) for x in ster for w in x.data.vertices])
        b0 = biodra_za(Vector(v0.mean(0)))
        if b0 is not None:
            ster = popraw_kierownice(ster, b0, *popr["ster_popraw"])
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
    biodra = biodra_za(piasta) if piasta is not None else None
    # the hull (its own meshes: the drives, the wheel and the screws apart), its bottom, the stern's deck, the topsides' bands
    kadlub = [x for x in meshe() if ("hull" in x.name.lower() or "lacquer" in x.name.lower())
              and not any(k in x.name.lower() for k in ("drive", "steer", "propel", "bx_"))]
    lo, hi = bb(meshe())
    dno = min((x.matrix_world @ v.co).z for x in kadlub for v in x.data.vertices) if kadlub else lo.z
    # the draft at rest: a third of the hull's depth (its deck's edge over its bottom), at most 0.50 m (10.12: the small
    # runabouts sank to their decks at the racer's 0.50 m)
    wierzch = max((x.matrix_world @ v.co).z for x in kadlub for v in x.data.vertices) if kadlub else hi.z
    srodek = (lo + hi) * .5; L = hi.y - lo.y
    rufa = None
    for i in range(30):
        y = hi.y - .05 - .05 * i
        h = promien(Vector((srodek.x, y, hi.z + 2)))
        if h and h[2] in kadlub and h[1].z > .5 and h[0].z > dno + .45 * (hi.z - dno) * .5:
            rufa = h[0]; break
    # (the Vortex's topsides are graphite between its stripes: allowed there - POPRAWKI)
    wyklucz = ("navy", "shadow", "rubber", "carbon") if POPRAWKI.get(key, {}).get("pas_grafit") else ("graphite", "navy", "shadow", "rubber", "carbon")
    def pas(y, strona, stromo):
        trafy = []
        z = hi.z
        while z > dno:
            h = promien(Vector((srodek.x + strona * 6, y, z)), Vector((-strona, 0, 0)))
            # the painted topsides: the hull's own faces looking out, not its dark bottom, rubbing strake or a carbon trim, and
            # not facing the water (at most `stromo` of its normal downward)
            if h and h[2] in kadlub and strona * h[1].x > .55 and abs(h[1].z) < stromo and not any(k in h[3] for k in wyklucz):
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
    # (10.12 the speedster: its topsides flare and curve so that letters of the usual size cut into them, garbled - small
    # ones, 9 cm, on its upper, most upright band, both by the middle of its length where it runs straightest)
    male = bool(kon and kon.get("znaki_male"))
    miejsca = (("napis", [srodek.y + .10 * L, srodek.y + .04 * L, srodek.y + .16 * L]),
               ("numer", [srodek.y - k * L for k in (.12, .08, .16, .20)] if male else [lo.y + .27 * L, lo.y + .32 * L, lo.y + .22 * L]))
    for nazwa, ys in miejsca:
        proby = [(y, st) for st in ((.55, .72) if male else (.72,)) for y in ys]
        for y, st in proby:                                               # the first place where both its sides have a band
            para = [pas(y, strona, st) for strona in (1, -1)]
            if all(para):
                break
        for r, s_ in zip(para, ("lewa", "prawa")):                        # Blender +x = glTF +x = the boat's port (left) side
            if r:
                r["cap"] = min(.09, r["h"] * .6) if male else min(.20 if nazwa == "napis" else .30, r["h"] * .42)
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
                dno=round(dno, 3), rufa=g(rufa), zanurzenie=round(min(.50, .35 * (wierzch - dno)), 3),
                znaki=[dict(nazwa=k, p=g(v["p"]), n=g(v["n"]), h=round(v["h"], 3), cap=round(v["cap"], 3)) for k, v in znaki.items()])   # (a list: Unity's JsonUtility)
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
