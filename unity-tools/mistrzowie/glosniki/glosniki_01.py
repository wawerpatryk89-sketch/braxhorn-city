"""MIASTO MISTRZÓW - the owner's three party speakers for PULS (10.12.2026 04:52: "Masz tutaj głośniki, które masz podmienić w tej
imprezie Puls, co mamy. I mają być większe, mniejsze, masz ładnie porozmieszczać i przy głośniku ma być zawsze głośniej").
His BRAXHORN AUDIO PARTY SERIES (BRAXHORN_PULSE_1200, _THUNDER_XL, _STAGE_1800: metres, Y up, front +Z; 43-54 thousand
triangles in ~100 parts each, 16 MB of 2K pictures each) made ready for a hall with sixteen of them on a phone:
  - his parts joined into one body (his materials kept: one draw per material, not a hundred parts), lightened to 40 %;
  - his cones (MEMBRANE_*) kept as objects of their own, each its origin on its rim's middle in the baffle's plane with its
    Z out of the speaker (glTF), so the hall's BraxChampionsMembrany pumps them with the bass (its scale along Z: the rim
    stays on the surround, the middle goes in and out), lightened to 50 %;
  - his pictures (the cabinet's grain, the baffle, the knobs, the LED rings) kept, at most 1024 px;
  - LOD1: the whole speaker in one, 10 %.
Profile per speaker: its size, its front plane, its cones (middle, radius). Blender (bpy) only; never starts Unity or a build.

    python glosniki_01.py OUT_DIR KEY=GLB [KEY=GLB ...]
    python3 ../salon/przygotuj_auta_salonu.py OUT_PARENT --target glosniki_01 --pack-name braxhorn-sklep-glosniki-01 --pack
"""
import json
import sys
from pathlib import Path

import bpy  # first: the bpy wheel provides bmesh and mathutils only after it
from mathutils import Vector

KORPUS = .40          # his body, lightened to
MEMBRANA = .50        # his cones
LOD1 = .10            # the far level, whole
OBRAZ = 1024          # his pictures at most


def meshe():
    return [o for o in bpy.data.objects if o.type == "MESH"]


def bb(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    return (Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))),
            Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts))))


def tris(objs):
    dg = bpy.context.evaluated_depsgraph_get()
    return sum(len(p.vertices) - 2 for o in objs for p in o.evaluated_get(dg).data.polygons)


def zlacz(objs, nazwa):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = nazwa
    return o


def zmniejsz(o, r):
    d = o.modifiers.new("lod", "DECIMATE"); d.ratio = r
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.modifier_apply(modifier=d.name)


def eksport(path, objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=str(path), export_format="GLB", use_selection=True, export_image_format="JPEG",
                              export_jpeg_quality=90, export_apply=True, export_yup=True)


def przygotuj(key, glb, out):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(glb))
    for x in meshe():
        mw = x.matrix_world.copy(); x.parent = None; x.matrix_world = mw
    for x in [x for x in bpy.data.objects if x.type != "MESH"]:
        bpy.data.objects.remove(x)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    przed = tris(meshe())
    lo, hi = bb(meshe())
    membrany = [x for x in meshe() if x.name.upper().startswith("MEMBRANE")]
    reszta = [x for x in meshe() if x not in membrany]
    korpus = zlacz(reszta, "BX_Korpus")
    zmniejsz(korpus, KORPUS)
    stozki = []
    for m in membrany:
        zmniejsz(m, MEMBRANA)
        l, h = bb([m])
        # his front is glTF +Z = Blender -Y: the rim (the cone's front edge) is its least y
        c = Vector(((l.x + h.x) * .5, l.y, (l.z + h.z) * .5))
        bpy.context.scene.cursor.location = c
        bpy.ops.object.select_all(action="DESELECT"); m.select_set(True); bpy.context.view_layer.objects.active = m
        bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
        stozki.append(dict(nazwa=m.name, c=[round(c.x, 4), round(c.z, 4), round(-c.y, 4)], r=round(max(h.x - l.x, h.z - l.z) * .5, 4),
                           glebokosc=round(h.y - l.y, 4)))
    for im in bpy.data.images:
        if im.size[0] > OBRAZ or im.size[1] > OBRAZ:
            k = OBRAZ / max(im.size[0], im.size[1]); im.scale(max(1, int(im.size[0] * k)), max(1, int(im.size[1] * k)))
    t0 = tris([korpus] + membrany)
    eksport(out / (key + ".glb"), [korpus] + membrany)
    # LOD1: the whole speaker in one
    for m in membrany:
        m.select_set(True)
    calosc = zlacz([korpus] + membrany, "BX_Glosnik_LOD1")
    zmniejsz(calosc, LOD1 / KORPUS)
    t1 = tris([calosc])
    eksport(out / (key + "_lod1.glb"), [calosc])
    g = lambda v: [round(v.x, 4), round(v.z, 4), round(-v.y, 4)]
    prof = dict(model=glb.name, szerokosc=round(hi.x - lo.x, 4), wysokosc=round(hi.z - lo.z, 4), glebokosc=round(hi.y - lo.y, 4),
                min=g(Vector((lo.x, hi.y, lo.z))), max=g(Vector((hi.x, lo.y, hi.z))), przod=round(-lo.y, 4),
                membrany=stozki, trojkaty_zrodla=przed, trojkaty=t0, trojkaty_lod1=t1)
    (out / (key + ".json")).write_text(json.dumps(prof, ensure_ascii=False, indent=1), encoding="utf-8")
    kat = out / "katalog.json"
    k = json.loads(kat.read_text(encoding="utf-8")) if kat.exists() else {"auta": {}}
    k["auta"][key] = dict(prof)
    kat.write_text(json.dumps(k, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("GLOSNIK_01", key, json.dumps(prof, ensure_ascii=False), flush=True)


def main(argv):
    if len(argv) < 2:
        raise SystemExit(__doc__)
    out = Path(argv[0]); out.mkdir(parents=True, exist_ok=True)
    for a in argv[1:]:
        key, glb = a.split("=", 1)
        przygotuj(key, Path(glb), out)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:])
