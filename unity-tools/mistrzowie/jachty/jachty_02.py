"""MIASTO MISTRZÓW - the owner's new yachts for the marina (10.12.2026 03:01: "Zobacz, jakie on jachty robi, tylko weź poprawiaj
tam te tekstury, żeby były, nie? I malowanie ... te jachty trzeba też zrobić różnorodne. Duże, żeby były, to tamtych
powywalasz i wstawiasz te nowe"; 03:20 "te jachty, to tamte ciężkie powypierdalasz, zostawisz tylko ... parę, pomieszasz";
03:22 "Każdy ma mieć swoją nazwę"; 03:26 "wszędzie mają być tekstury, lakiery najlepsze"; 03:44 "w różnych kolorach każdy").
His models made with GPT (Braxhorn_Imperial_24.glb, Braxhorn_Obsidian_36.glb: whole yachts - hull, decks, flybridge,
salon, galley, cabins, baths, engine room, one material per part, plain colours) made ready for the phone and the marina:
  - the bow to glTF +z, his real size (24 / 36 m), the middle over the origin, the lowest point (the screws) on y = 0, the
    waterline measured (the boot top's lower edge, else a third of the hull's depth);
  - every material that is a material and not a paint mapped with Poly Haven (box UVs in real metres): his teak decks
    teak_veneer, his walnut smoked_walnut_veneer, his oak wood_table, his marble marble_01, every leather leather_white
    (its grain brought out: motorowki_02.SKORA_KONTRAST) in the part's own colour, linen stretch_poplin, the sofas'
    fabrics velour_velvet, the rugs poly_wool_herringbone, the cabins' walls white_stucco_02, the pool's tiles
    long_white_tiles; his own pictures (GPT's teak and marble) out; the paints a mirror-deep clear coat (pearl, midnight,
    obsidian, graphite), the metals polished, the glass clear, the pool's water clear aqua;
  - his garbled lettering ("BRAXHORII", the side plates, the swim platform's chrome) out - each yacht carries its own name
    in the game (BraxChampionsHarbour: the letters on the transom and both sides by the stern, the profile's places);
  - his screws on BX_Sruba_L / BX_Sruba_P (glTF +z along the shaft: BraxVessel turns them), the highest helm wheel on
    BX_Kierownica (it turns with the helm), the helmsman's hips on his seat (rays);
  - nothing glowing (his LED strips keep their warm colour); LOD1 her outside alone at 35 %, LOD2 at 10 % (04:18: the
    game's weight).
Blender (bpy) only; never starts Unity, a build or a workflow.

    python jachty_02.py OUT_DIR KEY=GLB [KEY=GLB ...]      (OUT_DIR/<key>.glb, <key>_lod1.glb, <key>.json, katalog.json)
    python3 ../salon/przygotuj_auta_salonu.py OUT_PARENT --target jachty_02 --pack-name braxhorn-sklep-jachty-02 --pack
"""
import json
import math
import sys
from pathlib import Path

import bpy  # first: the bpy wheel provides bmesh and mathutils only after it
import bmesh
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "motorowki"))
import motorowki_02 as M                                                      # noqa: E402  (its helpers: maps, UVs, rays)

# (part of the material's name, lower case) -> (Poly Haven slug, tile m, roughness, metallic, tinted by the part's colour)
MAPY = (
    (("teak",), "teak_veneer", 1.2, .62, 0., False),
    (("walnut",), "smoked_walnut_veneer", 1.0, .45, 0., False),
    (("oak",), "wood_table", 1.2, .5, 0., False),
    (("marble",), "marble_01", 1.6, .22, 0., False),
    (("leather",), "leather_white", .25, .5, 0., True),
    (("linen",), "stretch_poplin", .5, .9, 0., True),
    (("fabric",), "velour_velvet", .45, .85, 0., True),
    (("rug",), "poly_wool_herringbone", .6, .92, 0., True),
    (("interior_wall",), "white_stucco_02", 1.5, .8, 0., True),
    (("pool_tile",), "long_white_tiles", .8, .3, 0., True),
)
LAKIER = ("pearl", "midnight", "obsidian", "graphite", "waterline", "hull_")        # the clear-coated paints
METAL = {"chrome": (.10, 1.), "mirror": (.04, 1.), "gold": (.20, .95), "bronze": (.22, .9), "copper": (.22, .9),
         "titanium": (.22, .8)}
SZKLO = ("glazing", "glass")
NAPISY = ("transom_brand", "side_nameplate", "branding")                    # his garbled lettering's parts (text, not plate)
# her inside (left out of the far levels: nothing of it shows from the pontoons)
WNETRZE = ("salon", "galley", "dining", "cabin", "suite", "bath", "shower", "bulkhead", "_wall", "lower_deck", "interior", "utility",
           "engine", "lining", "liner", "headliner", "door", "media", "coffee", "rug", "corridor", "ceiling_lights", "lower_details",
           "stair_guard", "partition", "ensuite", "led", "service_ladder", "master", "vip", "guest")
TLO_NAPISU = ("matte_black", "midnight", "obsidian", "graphite")             # a plate behind it stays


def material(m):
    """a material by its name: a Poly Haven surface (its tile returned) or a finish (None)"""
    nt = m.node_tree; b = nt.nodes.get("Principled BSDF") if nt else None
    if b is None:
        return None
    n = m.name.lower()
    kolor = tuple(b.inputs["Base Color"].default_value)
    for x in [x for x in nt.nodes if x.type == "TEX_IMAGE"]:                 # his own pictures out (only Poly Haven)
        nt.nodes.remove(x)
    if "Emission Strength" in b.inputs:
        b.inputs["Emission Strength"].default_value = 0                    # nothing glowing (the owner's rule)
    if n == "pool_water":
        b.inputs["Base Color"].default_value = (.10, .55, .62, 1); b.inputs["Roughness"].default_value = .02
        b.inputs["Metallic"].default_value = 0; b.inputs["Alpha"].default_value = .55; m.blend_method = "BLEND"
        return None
    if any(k in n for k in SZKLO):
        b.inputs["Roughness"].default_value = .03; b.inputs["Metallic"].default_value = .1
        b.inputs["Alpha"].default_value = max(.30, min(.55, b.inputs["Alpha"].default_value)); m.blend_method = "BLEND"
        return None
    for k, (r, mt) in METAL.items():
        if k in n and "leather" not in n:
            b.inputs["Roughness"].default_value = r; b.inputs["Metallic"].default_value = mt
            return None
    for klucze, slug, tile, rough, metal, tint in MAPY:
        if any(k in n for k in klucze):
            if kolor[:3] == (.8, .8, .8) or not tint:                       # (his picture's grey base: the map's own colour)
                kolor = (1, 1, 1, 1)
            t = nt.nodes.new("ShaderNodeTexImage"); t.image = M.obraz(slug, "diff")
            if tint:
                mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; mix.inputs[0].default_value = 1
                nt.links.new(t.outputs["Color"], mix.inputs[6]); mix.inputs[7].default_value = kolor
                nt.links.new(mix.outputs[2], b.inputs["Base Color"])
            else:
                nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
            b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
            if not (M.TEX / (slug + "_nor.jpg")).exists():                  # (Stretch Poplin: its colour map alone)
                return tile
            tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = M.obraz(slug, "nor")
            nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
            if slug == "leather_white":
                nm.inputs["Strength"].default_value = 1.8
                tr = nt.nodes.new("ShaderNodeTexImage"); tr.image = M.obraz(slug, "rough")
                nt.links.new(tr.outputs["Color"], b.inputs["Roughness"])
            return tile
    if any(k in n for k in LAKIER):                                          # mirror-deep clear coat
        b.inputs["Roughness"].default_value = .07; b.inputs["Metallic"].default_value = .28   # (obsidian at .44 read silver)
    return None


def czesc(x):
    """the part's own name, lower case (his objects are named PART__MATERIAL: the material must not count)"""
    return x.name.split("__")[0].lower()


def wezel(nazwa, srodek, obiekty, y_os=None):
    """an empty at srodek (glTF +z = Blender -y unless y_os given), the objects parented to it, world kept"""
    e = bpy.data.objects.new(nazwa, None); bpy.context.scene.collection.objects.link(e)
    if y_os is None:
        e.matrix_world = Matrix.Translation(srodek)
    else:
        Y = y_os.normalized(); Z = (Vector((0, 0, 1)) - Vector((0, 0, 1)).dot(Y) * Y).normalized(); X = Y.cross(Z)
        e.matrix_world = Matrix.Translation(srodek) @ Matrix((X, Y, Z)).transposed().to_4x4()
    bpy.context.view_layer.update()
    for x in obiekty:
        mw = x.matrix_world.copy(); x.parent = e; x.matrix_world = mw
    return e


def przygotuj(key, glb, out):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(glb))
    for x in M.meshe():
        mw = x.matrix_world.copy(); x.parent = None; x.matrix_world = mw
    for x in [x for x in bpy.data.objects if x.type == "EMPTY"]:
        bpy.data.objects.remove(x)
    bpy.context.view_layer.update()
    # his garbled lettering out (the plates behind it stay)
    usuniete = []
    for x in list(M.meshe()):
        n = czesc(x); mats = " ".join(m.name.lower() for m in x.data.materials if m)
        if any(k in n for k in NAPISY) and not any(k in mats for k in TLO_NAPISU):
            usuniete.append(x.name); bpy.data.objects.remove(x)
    # the bow: the end whose top is narrower; turned to Blender -y (glTF +z)
    lo, hi = M.bb(M.meshe()); L = hi.y - lo.y
    def szer(znak):
        pts = [x.matrix_world @ v.co for x in M.meshe() for v in x.data.vertices]
        sel = [p.x for p in pts if znak * (p.y - (lo.y + hi.y) * .5) > L * .40 and p.z > lo.z + (hi.z - lo.z) * .25]
        return (max(sel) - min(sel)) if sel else 0
    dziob = 1 if szer(1) < szer(-1) else -1
    korzen = bpy.data.objects.new(key, None); bpy.context.scene.collection.objects.link(korzen)
    for x in M.meshe():
        x.parent = korzen
    korzen.rotation_euler = (0, 0, math.pi if dziob > 0 else 0)
    bpy.context.view_layer.update()
    lo, hi = M.bb(M.meshe())
    korzen.location = Vector((-(lo.x + hi.x) * .5, -(lo.y + hi.y) * .5, -lo.z))
    bpy.context.view_layer.update()
    for x in M.meshe():
        mw = x.matrix_world.copy(); x.parent = None; x.matrix_world = mw
    bpy.data.objects.remove(korzen)
    bpy.ops.object.select_all(action="DESELECT")
    for x in M.meshe():
        x.select_set(True); bpy.context.view_layer.objects.active = x
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    lo, hi = M.bb(M.meshe()); L = hi.y - lo.y
    # materials and their UVs
    kafle = {m.name: material(m) for m in bpy.data.materials}
    for x in M.meshe():
        t = [kafle.get(m.name) for m in x.data.materials if m]
        t = [v for v in t if v]
        if t:
            M.uv_pudelko(x, min(t))
    # the screws: his propellers on their nodes (hub = their box's middle; the node unturned: glTF +z along the shaft)
    sruby = []
    smigla = sorted([x for x in M.meshe() if "propeller" in czesc(x)], key=lambda x: (x.matrix_world @ Vector(x.bound_box[0])).x)
    for x in smigla:
        l, h = M.bb([x]); c = (l + h) * .5
        strona = "L" if c.x > 0 else "P"                                     # Blender +x = glTF +x = port
        if "BX_Sruba_" + strona in bpy.data.objects:
            continue
        wezel("BX_Sruba_" + strona, c, [x]); sruby.append("BX_Sruba_" + strona)
    # the helm: the highest wheel (the flybridge's) on BX_Kierownica, its axis the wheel's normal
    kola = [x for x in M.meshe() if "wheel" in czesc(x)]
    piasta = wieniec = biodra = None
    if kola:
        grupy = {}
        for x in kola:
            grupy.setdefault(x.name.split("__")[0].rstrip("0123456789_."), []).append(x)
        ster = max(grupy.values(), key=lambda g: M.bb(g)[1].z)
        v = np.array([tuple(x.matrix_world @ w.co) for x in ster for w in x.data.vertices]); c = v.mean(0)
        _, _, vt = np.linalg.svd(v - c, full_matrices=False); n = Vector(vt[2]).normalized()
        if n.y > 0:
            n = -n
        wezel("BX_Kierownica", Vector(c), ster, -n)
        d = np.linalg.norm((v - c) - np.outer((v - c) @ np.array(n), np.array(n)), axis=1)
        piasta, wieniec = Vector(c), float(np.percentile(d, 90))
        biodra = M.biodra_za(piasta)
        if biodra is None:
            biodra = piasta + Vector((0, .55, -.45))
    # the hull, its waterline: the boot top's lower edge, else a third of its depth
    kadlub = [x for x in M.meshe() if "hull" in czesc(x) and not any(k in czesc(x) for k in ("glazing", "window", "lining", "liner"))
              and not any("glazing" in m.name.lower() for m in x.data.materials if m)]
    dno = min((x.matrix_world @ v.co).z for x in kadlub for v in x.data.vertices) if kadlub else lo.z
    burta = max((x.matrix_world @ v.co).z for x in kadlub for v in x.data.vertices) if kadlub else hi.z
    pas = [(x.matrix_world @ v.co).z for x in kadlub if any("waterline" in m.name.lower() for m in x.data.materials if m)
           for v in x.data.vertices]
    woda = float(np.percentile(pas, 3)) + .04 if pas else dno + (burta - dno) * .33
    woda = max(dno + .5, min(woda, dno + (burta - dno) * .5))
    # the names' places: the transom (a ray from astern on the middle line, half way between the water and the deck's edge,
    # on the first face looking aft) and both sides by the stern quarter (the longest upright run of the hull's paint)
    znaki = []
    def trafienie(p, kier):
        h = M.promien(p, kier)
        return h if h and h[2].type == "MESH" else None
    # (the Obsidian's beach club: its upper decks' after wall stands 8 m forward of the stern - only a face within 3 m of
    # the stern counts, lower down if need be)
    for fz in (.62, .55, .70, .48, .38, .28, .20):
        z = woda + (burta - woda) * fz
        h = trafienie(Vector((0, hi.y + 3, z)), Vector((0, -1, 0)))
        if h and h[1].y > .6 and h[0].y > hi.y - 3.0:
            znaki.append(dict(nazwa="nazwa_rufa", p=h[0], n=h[1], h=(burta - woda) * .3, cap=min(.42, (burta - woda) * .16),
                              ciemne=any(k in h[3] for k in TLO_NAPISU)))
            break
    for strona, s_ in ((1, "lewa"), (-1, "prawa")):
        for fy in (.22, .27, .17, .32):
            y = hi.y - L * fy
            trafy = []
            z = burta - .05
            while z > woda + .3:
                h = trafienie(Vector((strona * 12, y, z)), Vector((-strona, 0, 0)))
                ok = h and h[2] in kadlub and strona * h[1].x > .8 and not any(k in h[3] for k in SZKLO + ("black", "chrome", "gold"))
                trafy.append(h if ok else None); z -= .03
            best, cur = [], []
            for t in trafy + [None]:
                if t:
                    cur.append(t)
                else:
                    if len(cur) > len(best):
                        best = cur
                    cur = []
            if len(best) >= 12:
                m = best[len(best) // 2]
                znaki.append(dict(nazwa="nazwa_" + s_, p=m[0], n=m[1], h=len(best) * .03, cap=min(.55, len(best) * .03 * .42),
                                  ciemne=any(k in m[3] for k in TLO_NAPISU)))
                break
    # the ensign's staff: on the transom's top, on the middle line (the deck's edge astern)
    rufa = None
    for i in range(60):
        h = trafienie(Vector((0, hi.y - .05 - .05 * i, hi.z + 2)), Vector((0, 0, -1)))
        if h and h[1].z > .6 and h[0].z > woda + .4 and h[0].z < burta + 1.2:
            rufa = h[0]; break
    for m in bpy.data.materials:
        b = m.node_tree.nodes.get("Principled BSDF") if m.node_tree else None
        if b and "Emission Strength" in b.inputs:
            b.inputs["Emission Strength"].default_value = 0
    bpy.ops.export_scene.gltf(filepath=str(out / (key + ".glb")), export_format="GLB", export_image_format="JPEG",
                              export_jpeg_quality=88, export_apply=True, export_yup=True)
    g = lambda v: [round(v.x, 3), round(v.z, 3), round(-v.y, 3)] if v is not None else None   # Blender -> glTF
    lo, hi = M.bb(M.meshe())
    prof = dict(dlugosc=round(hi.y - lo.y, 3), szerokosc=round(hi.x - lo.x, 3), wysokosc=round(hi.z - lo.z, 3),
                trojkaty=sum(len(p.vertices) - 2 for x in M.meshe() for p in x.data.polygons),
                woda=round(woda, 3), dno=round(dno, 3), burta=round(burta, 3),
                piasta=g(piasta), wieniec=round(wieniec, 3) if wieniec else None, biodra=g(biodra), sruby=sruby,
                rufa=g(rufa), usuniete=usuniete,
                znaki=[dict(nazwa=z["nazwa"], p=g(z["p"]), n=g(z["n"]), h=round(z["h"], 3), cap=round(z["cap"], 3), ciemne=z["ciemne"])
                       for z in znaki])
    (out / (key + ".json")).write_text(json.dumps(prof, ensure_ascii=False, indent=1), encoding="utf-8")
    # (04:18 owner: "czy tam trochę za dużo tych jachtów ... Czy nie obciąża za bardzo gry?" - his yachts carry whole interiors,
    # 126-149 k triangles; the old one 8.5 k): LOD0 (with her interior) only close by; LOD1 her outside alone (cabins,
    # salon, galley, baths, engine room, their furniture and doors out) at 35 %; LOD2 that at 10 % (lighter than his old one)
    for x in [x for x in M.meshe() if any(k in czesc(x) for k in WNETRZE)]:
        bpy.data.objects.remove(x)
    for x in M.meshe():
        if len(x.data.polygons) > 40:
            d = x.modifiers.new("lod", "DECIMATE"); d.ratio = .35
    bpy.ops.export_scene.gltf(filepath=str(out / (key + "_lod1.glb")), export_format="GLB", export_image_format="JPEG",
                              export_jpeg_quality=88, export_apply=True, export_yup=True)
    lod1 = sum(len(p.vertices) - 2 for x in M.meshe() for p in x.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.polygons)
    for x in M.meshe():
        for d in x.modifiers:
            if d.type == "DECIMATE":
                d.ratio = .10
    bpy.ops.export_scene.gltf(filepath=str(out / (key + "_lod2.glb")), export_format="GLB", export_image_format="JPEG",
                              export_jpeg_quality=88, export_apply=True, export_yup=True)
    lod2 = sum(len(p.vertices) - 2 for x in M.meshe() for p in x.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.polygons)
    prof["trojkaty_lod1"], prof["trojkaty_lod2"] = lod1, lod2
    (out / (key + ".json")).write_text(json.dumps(prof, ensure_ascii=False, indent=1), encoding="utf-8")
    kat = out / "katalog.json"
    k = json.loads(kat.read_text(encoding="utf-8")) if kat.exists() else {"auta": {}}
    k["auta"][key] = dict(prof)
    kat.write_text(json.dumps(k, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("JACHT_02", key, json.dumps(prof, ensure_ascii=False), flush=True)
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
