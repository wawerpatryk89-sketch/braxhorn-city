"""library of scanned plants for the renders: las.blend"""
import bpy, fetch, sys, concurrent.futures as cf
W={'fir_tree_01':['fir_tree_01_b','fir_tree_01_c'],'fir_sapling_medium':['fir_sapling_medium_b','fir_sapling_medium_c'],'pine_sapling_medium':['pine_sapling_medium_c'],'fern_02':None,'rock_moss_set_01':None,'tree_stump_01':None,'dead_tree_trunk':None,'shrub_04':None,'nettle_plant':None}
with cf.ThreadPoolExecutor(4) as ex: list(ex.map(lambda i:fetch.model(i,'1k' if W[i] is None else '2k'),W))
bpy.ops.wm.read_factory_settings(use_empty=True)
for i,keep in W.items():
    b=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'/home/claude/work/real/mod/{i}/m.gltf'); new=[o for o in bpy.data.objects if o not in b]
    for o in new:
        if o.type!='MESH' or (keep and not any(o.name.startswith(k) for k in keep)): bpy.data.objects.remove(o); continue
        M=o.matrix_world.copy(); o.parent=None; M.translation=(0,0,0); o.data.transform(M); o.matrix_world.identity(); o.name='LAS_'+o.name; z=min(v[2] for v in o.bound_box); o.location=(0,0,0); print(o.name,[round(q,2) for q in o.dimensions],len(o.data.polygons),round(z,2))
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath='/home/claude/work/real/las.blend')
