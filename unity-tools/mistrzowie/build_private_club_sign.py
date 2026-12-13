"""Owner 13.12.2026: exact mixed-case solid sign, Braxhorn: heaven on earth.

Run once with Blender (no Unity / full-world build):
  blender -b --python unity-tools/mistrzowie/build_private_club_sign.py -- --exports /tmp/private-sign

The committed gzip JSON is directly consumed by BraxChampionsCasinoPrivateClub.
It is nominal metres, K=1 here; the hall supplies the region scale exactly once.
GLB/FBX exports are optional review assets, not a second copy of the game scene.
Font: DejaVu Serif Bold, licence included alongside the generated source.
"""
import argparse
import gzip
import json
from pathlib import Path
import shutil
import sys

import bpy

ROOT = Path(__file__).resolve().parents[2]
DEST = ROOT / "unity-city/Assets/Source/Mistrzowie/CasinoT11/PrivateClub"
LABEL = "Braxhorn: heaven on earth"
LINES = ("Braxhorn:", "heaven on earth")
FONT = Path("/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf")


def build():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    font = bpy.data.fonts.load(str(FONT))
    material = bpy.data.materials.new("Braxhorn | polished warm gold")
    material.use_nodes = True
    bsdf = material.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (0.83, 0.53, 0.11, 1)
    bsdf.inputs["Metallic"].default_value = 0.78
    bsdf.inputs["Roughness"].default_value = 0.23
    parts = []
    objects = []
    # Text outlines retain case and the colon, instead of using the region's uppercase letter kit.
    for index, (text, cap, width, baseline) in enumerate(((LINES[0], .40, 3.65, .45), (LINES[1], .26, 3.90, 0.0))):
        curve = bpy.data.curves.new("HeavenOnEarth_" + str(index), "FONT")
        curve.body = text
        curve.font = font
        curve.align_x = "CENTER"
        curve.size = 1.0
        curve.resolution_u = 8
        curve.fill_mode = "BOTH"
        obj = bpy.data.objects.new(text, curve)
        bpy.context.collection.objects.link(obj)
        bpy.context.view_layer.update()
        factor = min(cap / obj.dimensions.y, width / obj.dimensions.x)
        curve.size = factor
        curve.extrude = .020
        curve.bevel_depth = .0018
        curve.bevel_resolution = 2
        obj.location = (0, baseline, .023)
        obj.data.materials.append(material)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.convert(target="MESH")
        mod = obj.modifiers.new("Closed bevel triangulation", "TRIANGULATE")
        bpy.ops.object.modifier_apply(modifier=mod.name)
        obj.data.update()
        # Front +Z is readable in Unity's left-handed coordinate frame after mirroring X + winding.
        vertices = [obj.matrix_world @ vertex.co for vertex in obj.data.vertices]
        positions = [round(v, 7) for p in vertices for v in (-p.x, p.y, p.z)]
        triangles = [int(i) for face in obj.data.polygons for i in (face.vertices[0], face.vertices[2], face.vertices[1])]
        parts.append({"id": "heaven_" + str(index), "role": "gold", "text": text, "positions": positions, "triangles": triangles})
        objects.append(obj)
    doc = {"version": 1, "label": LABEL, "lines": list(LINES), "scaleK": 1.0,
           "frontAxis": "+Z", "mirroredForUnity": True, "font": "DejaVu Serif Bold",
           "depth": .0436, "meshes": parts}
    DEST.mkdir(parents=True, exist_ok=True)
    data = json.dumps(doc, ensure_ascii=False, separators=(",", ":")).encode("utf-8")
    (DEST / "HeavenOnEarthSign.bytes").write_bytes(gzip.compress(data, compresslevel=9, mtime=0))
    shutil.copyfile("/usr/share/doc/fonts-dejavu-core/copyright", DEST / "SignFont-LICENSE.txt")
    return doc, objects


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--exports", type=Path)
    opts = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    doc, objects = build()
    if opts.exports:
        opts.exports.mkdir(parents=True, exist_ok=True)
        # Stand the review model upright in Blender. Source JSON above stays in the hall's local axes.
        from mathutils import Matrix
        import math
        rotation = Matrix.Rotation(math.pi / 2, 4, "X")
        for obj in objects:
            obj.matrix_world = rotation @ obj.matrix_world
        bpy.ops.object.select_all(action="DESELECT")
        for obj in objects:
            obj.select_set(True)
        bpy.ops.export_scene.gltf(filepath=str(opts.exports / "Braxhorn_heaven_on_earth.glb"), export_format="GLB", use_selection=True)
        bpy.ops.export_scene.fbx(filepath=str(opts.exports / "Braxhorn_heaven_on_earth.fbx"), use_selection=True, axis_forward="-Z", axis_up="Y", add_leaf_bones=False)
        bpy.ops.wm.save_as_mainfile(filepath=str(opts.exports / "Braxhorn_heaven_on_earth.blend"))
    print(json.dumps({"label": LABEL, "meshes": len(doc["meshes"]),
                      "triangles": sum(len(m["triangles"]) // 3 for m in doc["meshes"]),
                      "source": str(DEST / "HeavenOnEarthSign.bytes")}))


if __name__ == "__main__":
    main()
