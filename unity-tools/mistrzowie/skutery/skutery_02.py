"""MIASTO MISTRZÓW - the owner's new jet skis for the marina (10.12.2026 03:43: "Tu masz skuter wodny, ale tak samo, nie? Tekstury.
Jeszcze dostanie z 1 na pewno"; 03:48 Braxhorn_GTX_370.glb; 03:48 "I tak samo motorówki i skutery mają mieć konie mechaniczne
i prędkość. Nie mają być wolne ... do frajdy, do zabawy, szybkie ... do wyścigów"; 03:50 BRAXHORN_RX300.glb "ten waży dużo,
chyba już ma tekstury, co? Jego chyba nie trzeba zmieniać, zobacz"). His three: RACE X and GTX 370 (made with GPT: plain
colours, his own BRAXHORN liveries painted in pictures, a few material pictures) and RX300 (every part with its own
colour, normal and metal / roughness maps, 50 MB of them), made ready for the phone and the marina:
  - the bow to glTF +z, his real size, the middle over the origin, the keel on y = 0;
  - RACE X, GTX 370: his liveries (BRAXHORN RACE X / BRAXHORN GTX 370 - spelt right) and the dashboards' screens kept; the
    saddles' vinyl and leathers Poly Haven leather_white (its grain brought out) in the colour of his own picture, the foot
    pads teak_veneer (as the boats' non-slip decks), his carbon weave kept (Poly Haven has none); the paints a mirror-deep
    clear coat, the metals polished;
  - RX300: his own maps kept (checked: a whole PBR set per part), brought to 1024 px (the phone's size; 50 MB -> a few);
  - the handlebars on BX_Kierownica, its axis the steering column's (they turn with the helm, BraxVessel.koloKat), the
    rider's hips on his saddle (a ray), the grips at the bar's ends;
  - nothing glowing; LOD1 every part at 30 %.
Blender (bpy) only; never starts Unity, a build or a workflow.

    python skutery_02.py OUT_DIR KEY=GLB [KEY=GLB ...]      (OUT_DIR/<key>.glb, <key>_lod1.glb, <key>.json, katalog.json)
    python3 ../salon/przygotuj_auta_salonu.py OUT_PARENT --target skutery_02 --pack-name braxhorn-sklep-skutery-02 --pack
"""
import json
import math
import sys
from pathlib import Path

import bpy  # first: the bpy wheel provides bmesh and mathutils only after it
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "motorowki"))
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "jachty"))
import motorowki_02 as M                                                      # noqa: E402  (maps, UVs, rays)
from jachty_02 import czesc, wezel                                            # noqa: E402

ZOSTAJA = ("livery", "graphic", "screen_ui", "carbon")                       # his pictures kept (liveries, screens, carbon)
SKORA = ("seat_vinyl", "cognac", "cream", "seatside", "leather")
STOPKI = ("footpad", "gripmat", "traction")
LAKIER = ("race_red", "red_highlight", "hull_black", "graphite", "pearl", "midnight", "keel", "black_trim", "black")
METAL = {"silver": (.14, .95), "steel": (.12, 1.), "dark_metal": (.25, .85), "jetmetal": (.25, .85), "titanium": (.2, .85),
         "gold": (.2, .95), "aluminium": (.2, .95), "alloy": (.2, .95), "stainless": (.12, 1.)}


def srednia(img):
    w, h = img.size
    px = np.empty(w * h * 4, np.float32); img.pixels.foreach_get(px)
    return tuple(float(x) for x in px.reshape(-1, 4)[:, :3].mean(0))


def material(m, wlasne):
    """a material: his maps kept (wlasne, or his liveries / screens / carbon), or Poly Haven, or a finish (None)"""
    nt = m.node_tree; b = nt.nodes.get("Principled BSDF") if nt else None
    if b is None:
        return None
    n = m.name.lower()
    if "Emission Strength" in b.inputs:
        b.inputs["Emission Strength"].default_value = 0                    # nothing glowing (the owner's rule)
    obrazy = [x for x in nt.nodes if x.type == "TEX_IMAGE" and x.image]
    for x in obrazy:                                                         # his pictures: the phone's size
        if max(x.image.size) > 1024:
            s = 1024 / max(x.image.size); x.image.scale(max(1, int(x.image.size[0] * s)), max(1, int(x.image.size[1] * s)))
    if wlasne or any(k in n for k in ZOSTAJA):
        return None
    if any(k in n for k in SKORA + STOPKI):
        kolor = srednia(obrazy[0].image) if obrazy else tuple(b.inputs["Base Color"].default_value[:3])
        for x in obrazy:
            nt.nodes.remove(x)
        slug, tile, rough = ("leather_white", .22, .5) if any(k in n for k in SKORA) else ("teak_veneer", .9, .62)
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = M.obraz(slug, "diff")
        if slug == "leather_white":
            mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; mix.inputs[0].default_value = 1
            nt.links.new(t.outputs["Color"], mix.inputs[6]); mix.inputs[7].default_value = (*kolor, 1)
            nt.links.new(mix.outputs[2], b.inputs["Base Color"])
        else:
            nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
        tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = M.obraz(slug, "nor")
        nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
        b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = 0
        if slug == "leather_white":
            nm.inputs["Strength"].default_value = 1.8
            tr = nt.nodes.new("ShaderNodeTexImage"); tr.image = M.obraz(slug, "rough"); nt.links.new(tr.outputs["Color"], b.inputs["Roughness"])
        return tile
    for k, (r, mt) in METAL.items():
        if k in n:
            b.inputs["Roughness"].default_value = r; b.inputs["Metallic"].default_value = mt
            return None
    if any(k in n for k in LAKIER):                                          # mirror-deep clear coat
        b.inputs["Roughness"].default_value = .07; b.inputs["Metallic"].default_value = .28
    return None


def przygotuj(key, glb, out):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(glb))
    for x in M.meshe():
        mw = x.matrix_world.copy(); x.parent = None; x.matrix_world = mw
    for x in [x for x in bpy.data.objects if x.type == "EMPTY"]:
        bpy.data.objects.remove(x)
    bpy.context.view_layer.update()
    # his own full maps (RX300: base, normal and metal-roughness on every part)?
    wlasne = sum(1 for m in bpy.data.materials if m.node_tree and sum(1 for x in m.node_tree.nodes if x.type == "TEX_IMAGE") >= 2) >= 4
    # the bow: the handlebars stand forward of the saddle's middle
    lo, hi = M.bb(M.meshe())
    kier = [x for x in M.meshe() if "handlebar" in czesc(x)]
    siod = [x for x in M.meshe() if any(k in czesc(x) for k in ("saddle", "seat"))]
    if kier and siod:
        dziob = 1 if (M.bb(kier)[0].y + M.bb(kier)[1].y) > (M.bb(siod)[0].y + M.bb(siod)[1].y) else -1
    else:
        dziob = 1 if hi.y > -lo.y else -1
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
    kafle = {m.name: material(m, wlasne) for m in bpy.data.materials}
    for x in M.meshe():
        t = [kafle.get(m.name) for m in x.data.materials if m]
        t = [v for v in t if v]
        if t:
            M.uv_pudelko(x, min(t))
    # the handlebars on their node: the column's axis (from the console's foot forward and low to the bars, aft and up)
    piasta = wieniec = biodra = None
    kier = [x for x in M.meshe() if any(k in czesc(x) for k in ("handlebar", "grip_endcap", "steering_clamp"))]
    if not kier and wlasne:                                                  # (RX300: his parts named by their materials)
        kier = [x for x in M.meshe() if any(k in czesc(x) for k in ("handle", "bar", "grip"))]
    if kier:
        l, h = M.bb(kier); c = (l + h) * .5
        os_ = Vector((0, math.sin(math.radians(28)), math.cos(math.radians(28))))   # 28 deg aft of vertical, to the rider
        wezel("BX_Kierownica", c, kier, os_)
        piasta, wieniec = c, (h.x - l.x) * .5
        for dy in [.30 + .03 * i for i in range(20)]:                       # his saddle's top behind the bars
            r = M.promien(Vector((c.x, c.y + dy, hi.z + 1)))
            if r and r[1].z > .6 and any(k in r[3] for k in SKORA + ("seat", "saddle", "leather", "vinyl")):
                biodra = r[0] + Vector((0, 0, .11)); break
        if biodra is None:
            biodra = c + Vector((0, .55, -.25))
    dno = 0.0
    zanurzenie = round(min(.30, (hi.z - lo.z) * .2), 3)
    for m in bpy.data.materials:
        b = m.node_tree.nodes.get("Principled BSDF") if m.node_tree else None
        if b and "Emission Strength" in b.inputs:
            b.inputs["Emission Strength"].default_value = 0
    bpy.ops.export_scene.gltf(filepath=str(out / (key + ".glb")), export_format="GLB", export_image_format="JPEG",
                              export_jpeg_quality=88, export_apply=True, export_yup=True)
    g = lambda v: [round(v.x, 3), round(v.z, 3), round(-v.y, 3)] if v is not None else None   # Blender -> glTF
    lo, hi = M.bb(M.meshe())
    prof = dict(dlugosc=round(hi.y - lo.y, 3), szerokosc=round(hi.x - lo.x, 3), wysokosc=round(hi.z - lo.z, 3),
                trojkaty=sum(len(p.vertices) - 2 for x in M.meshe() for p in x.data.polygons), wlasne_mapy=wlasne,
                dno=dno, zanurzenie=zanurzenie, piasta=g(piasta), wieniec=round(wieniec, 3) if wieniec else None, biodra=g(biodra))
    (out / (key + ".json")).write_text(json.dumps(prof, ensure_ascii=False, indent=1), encoding="utf-8")
    for x in M.meshe():
        if len(x.data.polygons) > 60:
            d = x.modifiers.new("lod1", "DECIMATE"); d.ratio = .3
    bpy.ops.export_scene.gltf(filepath=str(out / (key + "_lod1.glb")), export_format="GLB", export_image_format="JPEG",
                              export_jpeg_quality=88, export_apply=True, export_yup=True)
    kat = out / "katalog.json"
    k = json.loads(kat.read_text(encoding="utf-8")) if kat.exists() else {"auta": {}}
    k["auta"][key] = dict(prof)
    kat.write_text(json.dumps(k, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("SKUTER_02", key, json.dumps(prof, ensure_ascii=False), flush=True)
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
