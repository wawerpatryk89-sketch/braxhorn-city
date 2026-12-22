"""Wersja miejsc do zdjęć z lotu ptaka: sklejone siatki po redukcji (nadpisuje lekkie/, pełne leżą w lekkie_pelne/)."""
import bpy,sys,time
B='/home/claude/blend/'; c=sys.argv[1]; t=time.time(); bpy.ops.wm.open_mainfile(filepath=B+'lekkie_pelne/'+c+'.blend'); sc=bpy.context.scene
for o in bpy.data.objects:
    if o.type!='MESH' or len(o.data.polygons)<60000: continue
    n=len(o.data.polygons); m=o.modifiers.new('d','DECIMATE'); m.ratio=max(.12,min(.5,70000/n)); bpy.context.view_layer.update()
    me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data=me
    print('RED',c,o.name,n,'→',len(me.polygons),'uv',len(me.uv_layers),[a.name for a in me.attributes][:9])
for _ in range(3): bpy.data.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=B+'lekkie/'+c+'.blend',compress=True); print('ZLOTU',c,round(time.time()-t),'s')
