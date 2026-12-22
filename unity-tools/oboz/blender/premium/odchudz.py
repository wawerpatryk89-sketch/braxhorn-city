"""Lekka wersja jednego miejsca: tylko nowe części, bez futra, lżejsza głowa byka."""
import bpy,sys,time
B='/home/claude/blend/'; c=sys.argv[1]; t=time.time(); bpy.ops.wm.open_mainfile(filepath=B+c+'.blend'); ko=[k for k in bpy.data.collections if k.name.startswith(('PREMIUM','PRÓBKA'))]; Z={o for k in ko for o in k.all_objects}
if 'domek' in c: Z|={o for o in bpy.data.objects if '/Domek 3/' in o.get('unity_sciezka','')}
bpy.data.batch_remove([o for o in bpy.data.objects if o not in Z or o.name.startswith(('Sierść','Szew','Szwy','Owijka','Frędzle')) or o.type=='CAMERA'])
if 'domek' in c: k=bpy.data.collections.new('PREMIUM · domek 3 oryginalne części'); bpy.context.scene.collection.children.link(k); [k.objects.link(o) for o in bpy.data.objects if '/Domek 3/' in o.get('unity_sciezka','')]
g=[o for o in bpy.data.objects if o.name.startswith('Głowa byka')]
if g:
    o=g[0]; m=o.modifiers.new('d','DECIMATE'); m.ratio=.10; bpy.context.view_layer.update(); me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear()
    for q in g: q.modifiers.clear(); q.data=me
for _ in range(4): bpy.ops.outliner.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=B+'lekkie/'+c+'.blend',compress=True); print('LEKKI',c,len(bpy.data.objects),round(time.time()-t),'s')
# --- sklejanie: tysiące drobnych brył w kilka siatek na miejsce (tak samo pójdzie potem do gry) ---
bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); sc=bpy.context.scene; ile={}
for o in bpy.data.objects:
    if o.type=='MESH': ile[o.data]=ile.get(o.data,0)+1
G={}
for o in list(bpy.data.objects):
    if o.type in ('FONT','CURVE') or (o.type=='MESH' and (o.modifiers or 1<ile[o.data]<=40)):
        me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); q=bpy.data.objects.new(o.name+' ·s',me); q.matrix_world=o.matrix_world; k=o.users_collection[0]; k.objects.link(q)
        for a in ('visible_shadow','hide_render','shadow_terminator_geometry_offset','shadow_terminator_shading_offset'): setattr(q,a,getattr(o,a))
        for i,s in enumerate(o.material_slots):
            if s.link=='OBJECT' and s.material and i<len(me.materials): me.materials[i]=s.material
        bpy.data.objects.remove(o); o=q
    elif o.type!='MESH' or ile[o.data]>40: continue
    if o.hide_render or not o.visible_shadow or not len(o.data.polygons): continue
    for i,s in enumerate(o.material_slots):
        if s.link=='OBJECT' and s.material: m_=s.material; s.link='DATA'; o.data.materials[i]=m_
    G.setdefault('bale' if 'bali' in o.name else 'reszta',[]).append(o)
for n,L in G.items():
    a=L[0]
    with bpy.context.temp_override(active_object=a,object=a,selected_objects=L,selected_editable_objects=L): bpy.ops.object.join()
    a.name=f'{c} · {n}'; print('sklejone',c,n,len(L),'→ 1,',len(a.data.polygons),'ścian',len(a.data.materials),'mat.')
for _ in range(3): bpy.ops.outliner.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=B+'lekkie/'+c+'.blend',compress=True); print('SKLEJONE',c,len(bpy.data.objects),round(time.time()-t),'s')
