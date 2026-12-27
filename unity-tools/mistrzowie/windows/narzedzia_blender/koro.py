# Oględziny goryla Koro: siatka, szkielet, klipy, wymiary, a potem zdjęcia wybranych klatek każdego klipu.
# python3 -I koro.py -- Koro.fbx katalog [zdjecia]
import bpy, sys, os, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]; fbx, wyj = a[0], a[1]; zdj = len(a) > 2
os.makedirs(wyj, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx, automatic_bone_orientation=False)
sc = bpy.context.scene; ob = list(bpy.data.objects); arm = next((o for o in ob if o.type == 'ARMATURE'), None); siatki = [o for o in ob if o.type == 'MESH']
print('OBIEKTY', [(o.name, o.type, tuple(round(v, 3) for v in o.scale)) for o in ob][:20])
tr = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in siatki); print('TROJKATY', tr, 'materialy', [m.name for m in bpy.data.materials], 'kolory wierzcholkow', [[c.name for c in o.data.color_attributes] for o in siatki])
if arm: print('KOSCI', len(arm.data.bones), [b.name for b in arm.data.bones])
print('FPS', sc.render.fps, 'AKCJE', [(x.name, tuple(round(v, 1) for v in x.frame_range), round((x.frame_range[1] - x.frame_range[0]) / sc.render.fps, 2)) for x in bpy.data.actions])
def pudlo():
    dg = bpy.context.evaluated_depsgraph_get(); mn = Vector((1e9,) * 3); mx = -mn
    for o in siatki:
        e = o.evaluated_get(dg); me = e.to_mesh()
        for v in me.vertices:
            p = e.matrix_world @ v.co
            for i in range(3): mn[i] = min(mn[i], p[i]); mx[i] = max(mx[i], p[i])
        e.to_mesh_clear()
    return mn, mx
if arm:
    arm.animation_data_create()
    for ac in bpy.data.actions:
        arm.animation_data.action = ac
        try:
            if hasattr(arm.animation_data, 'action_slot') and ac.slots: arm.animation_data.action_slot = ac.slots[0]
        except Exception as e: pass
        f0, f1 = ac.frame_range; w = []
        for u in (0, .25, .5, .75):
            sc.frame_set(int(round(f0 + (f1 - f0) * u))); mn, mx = pudlo(); w.append('wys %.2f dl %.2f szer %.2f dol %.3f' % (mx.z - mn.z, mx.y - mn.y, mx.x - mn.x, mn.z))
        k = [b for b in arm.pose.bones if b.parent is None][0]; sc.frame_set(int(f0)); p0 = (arm.matrix_world @ k.matrix).translation.copy(); sc.frame_set(int(f1)); p1 = (arm.matrix_world @ k.matrix).translation.copy()
        print('KLIP %-12s' % ac.name, 'korzen przesuwa sie o', tuple(round(v, 2) for v in (p1 - p0)), '|', ' ; '.join(w))
if zdj and arm:
    cam = bpy.data.objects.new('kam', bpy.data.cameras.new('kam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 35; cam.data.clip_end = 300
    s = bpy.data.objects.new('slonce', bpy.data.lights.new('slonce', 'SUN')); sc.collection.objects.link(s); s.data.energy = 3.4; s.rotation_euler = (math.radians(50), 0, math.radians(40))
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[1].default_value = 1.1; w.node_tree.nodes['Background'].inputs[0].default_value = (.70, .76, .84, 1)
    bpy.ops.mesh.primitive_plane_add(size=80, location=(0, 0, -.003)); zi = bpy.context.object; m = bpy.data.materials.new('ziemia'); m.diffuse_color = (.36, .34, .30, 1); zi.data.materials.append(m)
    # kolor futra jest w kolorach wierzchołków "Pigment" razy tekstura: w podglądzie wystarczy sam Pigment
    for o in siatki:
        for sl in o.material_slots:
            mt = sl.material
            if not mt: continue
            mt.use_nodes = True; nt = mt.node_tree; bs = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
            if bs and o.data.color_attributes:
                at = nt.nodes.new('ShaderNodeVertexColor'); at.layer_name = o.data.color_attributes[0].name; nt.links.new(at.outputs['Color'], bs.inputs['Base Color']); bs.inputs['Roughness'].default_value = .75
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 5; sc.cycles.device = 'CPU'; sc.cycles.use_denoising = False; sc.render.resolution_x = 420; sc.render.resolution_y = 360; sc.render.image_settings.file_format = 'JPEG'
    klipy = a[2].split(','); ile = int(a[3]) if len(a) > 3 else 5
    for ac in bpy.data.actions:
        if klipy != ['*'] and not any(k.lower() in ac.name.lower() for k in klipy): continue
        arm.animation_data.action = ac
        try:
            if hasattr(arm.animation_data, 'action_slot') and ac.slots: arm.animation_data.action_slot = ac.slots[0]
        except Exception: pass
        f0, f1 = ac.frame_range
        for j in range(ile):
            sc.frame_set(int(round(f0 + (f1 - f0) * j / ile))); mn, mx = pudlo(); sr = (mn + mx) / 2; D = max(mx.z - mn.z, mx.y - mn.y, 3.0)
            cam.location = (sr.x + D * 1.25, sr.y - D * .55, mn.z + (mx.z - mn.z) * .55); cam.rotation_euler = (sr - cam.location).to_track_quat('-Z', 'Y').to_euler()
            sc.render.filepath = os.path.join(wyj, '%s_%d.jpg' % (ac.name.replace('|', '_').replace(' ', '_'), j)); bpy.ops.render.render(write_still=True)
    print('GOTOWE zdjecia')
