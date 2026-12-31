import bpy,sys,time,json
f=sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
t=time.time(); bpy.ops.import_scene.fbx(filepath=f,use_anim=True,ignore_leaf_bones=False,automatic_bone_orientation=False)
print('import',round(time.time()-t,2))
for o in bpy.data.objects: print(o.type,o.name,tuple(round(x,3) for x in o.scale),tuple(round(x,2) for x in o.rotation_euler), len(o.data.vertices) if o.type=='MESH' else (len(o.data.bones) if o.type=='ARMATURE' else ''), [k.name for k in (o.data.shape_keys.key_blocks if o.type=='MESH' and o.data.shape_keys else [])][:9])
print('scene fps',bpy.context.scene.render.fps)
for a in bpy.data.actions: print(a.name,tuple(a.frame_range))
arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]
print([b.name for b in arm.data.bones])
