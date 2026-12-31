import bpy,sys
for f in sys.argv[1:]:
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f,automatic_bone_orientation=False)
    A=[o for o in bpy.data.objects if o.type=='ARMATURE']; print('==',f.split('/')[-1],len(A),[len(a.data.bones) for a in A],'fps',bpy.context.scene.render.fps,[ (x.name,tuple(x.frame_range)) for x in bpy.data.actions][:4]); print([b.name for b in A[0].data.bones][:75])
