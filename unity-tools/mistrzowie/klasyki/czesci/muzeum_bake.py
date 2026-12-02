# Blender (bpy 4.4) script: a museum scan (half a million triangles, 4K maps, glass in the alpha) -> a game car body:
# ~80k triangles, new UVs, its colour (+ the glass' alpha), normal and roughness baked from the scan at 4096 (saved at
# 2048), front at glTF +Z, real length, wheels on y = 0. Writes OUT/low.glb (geometry + UVs) and OUT/{kolor,normal,rough}.png
# python bake_env/bin/python muzeum_bake.py SCAN.glb OUT_DIR LENGTH_M [--odwroc] [--tri 80000] [--res 4096]
import sys, time, math
import bpy, bmesh
from mathutils import Vector, Matrix

a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
src, out, L = a[0], a[1], float(a[2])
odwroc = "--odwroc" in a
tri = int(a[a.index("--tri") + 1]) if "--tri" in a else 80000
res = int(a[a.index("--res") + 1]) if "--res" in a else 4096
bez_norm = "--bez-norm" in a          # the input already in the game's frame (metres, front +Z, glTF): kept as it is
tylko_normal = "--tylko-normal" in a  # no colour, roughness or alpha: an untextured part (its material set by us)
import os; os.makedirs(out, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 1
bpy.ops.import_scene.gltf(filepath=src)
meshes = [o for o in sc.objects if o.type == 'MESH']
for o in sc.objects: o.select_set(False)
for o in meshes: o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
bpy.ops.object.join(); hi = bpy.context.object; hi.name = "hi"
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
# the car's length along Blender Y (front at -Y = glTF +Z), its width along X, wheels on z = 0
bb = [Vector(v) for v in hi.bound_box]; mn = Vector((min(v.x for v in bb), min(v.y for v in bb), min(v.z for v in bb)))
mx = Vector((max(v.x for v in bb), max(v.y for v in bb), max(v.z for v in bb))); d = mx - mn
R = Matrix.Identity(4)
if bez_norm: pass
elif d.x > d.y: R = Matrix.Rotation(math.radians(90), 4, 'Z')
if odwroc and not bez_norm: R = Matrix.Rotation(math.radians(180), 4, 'Z') @ R
hi.data.transform(R)
bb = [hi.matrix_world @ Vector(v) for v in hi.bound_box]
mn = Vector((min(v.x for v in bb), min(v.y for v in bb), min(v.z for v in bb))); mx = Vector((max(v.x for v in bb), max(v.y for v in bb), max(v.z for v in bb)))
s = L / (mx.y - mn.y); c = (mn + mx) / 2
if bez_norm: s = 1.0
else: hi.data.transform(Matrix.Scale(s, 4) @ Matrix.Translation(Vector((-c.x, -c.y, -mn.z))))
hi.data.update()
print("SKAN", len(hi.data.polygons), "trójkątów-ish, wymiary", [round(x * s, 3) for x in (mx - mn)])
# the low-poly: a copy collapsed to ~tri triangles, its own UVs
lo = hi.copy(); lo.data = hi.data.copy(); lo.name = "lo"; sc.collection.objects.link(lo)
for o in sc.objects: o.select_set(False)
lo.select_set(True); bpy.context.view_layer.objects.active = lo
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.quads_convert_to_tris(); bpy.ops.object.mode_set(mode='OBJECT')
n0 = len(lo.data.polygons)
dm = lo.modifiers.new("dec", 'DECIMATE'); dm.ratio = min(1.0, tri / n0); dm.use_collapse_triangulate = True
bpy.ops.object.modifier_apply(modifier="dec")
while len(lo.data.uv_layers): lo.data.uv_layers.remove(lo.data.uv_layers[0])
lo.data.uv_layers.new(name="UV")
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(80), island_margin=.0003, area_weight=1.0)
bpy.context.scene.tool_settings.use_uv_select_sync = True    # (else no UV is selected and nothing is packed: 4 % of the map used)
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.pack_islands(margin=.0003, rotate=True)
bpy.ops.object.mode_set(mode='OBJECT')
print("NISKI", len(lo.data.polygons))
# the bake targets
lm = bpy.data.materials.new("lm"); lm.use_nodes = True; lo.data.materials.clear(); lo.data.materials.append(lm)
tn = lm.node_tree.nodes.new("ShaderNodeTexImage"); lm.node_tree.nodes.active = tn
for o in sc.objects: o.select_set(False)
hi.select_set(True); lo.select_set(True); bpy.context.view_layer.objects.active = lo
bk = sc.render.bake; bk.use_selected_to_active = True; bk.cage_extrusion = .015; bk.max_ray_distance = .06; bk.margin = 8
def bake(name, typ, **kw):
    img = bpy.data.images.new(name, res, res, alpha=False, float_buffer=False)
    if typ == 'NORMAL': img.colorspace_settings.name = 'Non-Color'
    tn.image = img; t = time.time()
    bpy.ops.object.bake(type=typ, use_selected_to_active=True, cage_extrusion=.015, max_ray_distance=.06, margin=8, **kw)
    img.scale(res // 2, res // 2)
    img.filepath_raw = os.path.join(out, name + ".png"); img.file_format = 'PNG'; img.save()
    print("BAKE", name, "%.0fs" % (time.time() - t))
bk.use_pass_direct = False; bk.use_pass_indirect = False; bk.use_pass_color = True
if not tylko_normal: bake("kolor", 'DIFFUSE', pass_filter={'COLOR'})
bake("normal", 'NORMAL')
if not tylko_normal: bake("rough", 'ROUGHNESS')
# the glass: the scan's alpha (its base colour texture's) baked as an emission
hm = hi.data.materials[0] if (len(hi.data.materials) and not tylko_normal) else None
nt = hm.node_tree if hm else None
if nt is not None:
    texn = next(n for n in nt.nodes if n.type == 'TEX_IMAGE' and any(l.to_socket.name == 'Base Color' for l in n.outputs['Color'].links))
    outn = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
    em = nt.nodes.new("ShaderNodeEmission"); nt.links.new(texn.outputs['Alpha'], em.inputs['Color'])
    nt.links.new(em.outputs['Emission'], outn.inputs['Surface'])
    bake("alfa", 'EMIT')
# the geometry
for o in sc.objects: o.select_set(False)
lo.select_set(True); bpy.context.view_layer.objects.active = lo
lo.data.materials.clear()
bpy.ops.export_scene.gltf(filepath=os.path.join(out, "low.glb"), use_selection=True, export_materials='NONE', export_yup=True)
print("OK", out)
