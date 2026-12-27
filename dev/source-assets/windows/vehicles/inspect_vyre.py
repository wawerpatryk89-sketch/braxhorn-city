"""Generate or check a VYRE scene inventory in Blender 4.3.2."""
import bpy
import json
from pathlib import Path
import sys

def require(condition, reason):
    if not condition:
        raise RuntimeError(reason)

def inspect_scene():
    sc = bpy.context.scene
    control = sc.objects.get("VYRE  |  STEROWANIE")
    require(control is not None, "Missing VYRE control object")
    sc.frame_set(1)
    bpy.context.view_layer.update()
    props = {}
    derived = {f.data_path for f in control.animation_data.drivers} if control.animation_data else set()
    for key in sorted(control.keys()):
        if not isinstance(control[key], (float, int, bool)):
            continue
        meta = control.id_properties_ui(key).as_dict()
        if '["' + key + '"]' in derived:
            continue
        props[key] = {k: meta[k] for k in ('description', 'min', 'max') if k in meta}
        props[key]['frame_1'] = control[key]
        props[key]['type'] = type(control[key]).__name__
    sounds = []
    for strip in sc.sequence_editor.sequences:
        require(strip.type == 'SOUND' and strip.sound.packed_file, 'Missing embedded sound ' + strip.name)
        sounds.append({'name': strip.name, 'bytes': strip.sound.packed_file.size})
    objects = []
    for ob in sorted(sc.objects, key=lambda x:x.name):
        if ob.type not in ('MESH','EMPTY') or ob.name.startswith(('Vapour_', 'Studio')):
            continue
        objects.append({'name': ob.name, 'parent': ob.parent.name if ob.parent else None,
                        'type': ob.type, 'triangles':len(ob.data.loop_triangles) if ob.type == 'MESH' else 0})
    invalid = []
    drivers = 0
    for collection in (bpy.data.objects, bpy.data.lights, bpy.data.shape_keys, bpy.data.scenes,
                       [m.node_tree for m in bpy.data.materials if m.use_nodes]):
        for obj in collection:
            if not obj.animation_data:
                continue
            for channel in obj.animation_data.drivers:
                drivers += 1
                if not channel.driver.is_valid:
                    invalid.append([obj.name,channel.data_path])
    require(not invalid, "Invalid drivers " + str(invalid))
    cameras = [{'start': marker.frame, 'name': marker.camera.name} for marker in sorted(sc.timeline_markers,key=lambda m:m.frame) if marker.camera]
    return dict(name=sc.name, frames=[sc.frame_start,sc.frame_end], fps=sc.render.fps,
                controller=control.name, controls=props, camera_cuts=cameras,
                sounds=sorted(sounds,key=lambda x:x['name']), drivers=drivers, objects=objects)

def run():
    args = sys.argv[sys.argv.index('--')+1:]
    result = inspect_scene()
    if args[0] == 'write':
        Path(args[1]).write_text(json.dumps(result, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')
    elif args[0] == 'check':
        expected = json.loads(Path(args[1]).read_text(encoding='utf-8'))
        diff = [k for k in expected if result.get(k) != expected[k]]
        require(not diff, "Inventory mismatch " + str(diff))
    else:
        raise ValueError('Use write or check followed by a JSON path')
    print("VYRE OK",result['name'],len(result['controls']),len(result['sounds']),result['drivers'],flush=True)

if __name__ == '__main__':
    run()
