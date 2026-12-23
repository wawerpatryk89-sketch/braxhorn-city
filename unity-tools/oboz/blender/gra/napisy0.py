import bpy,json
bpy.ops.wm.open_mainfile(filepath='/home/claude/blend/oboz.blend'); K=1.294; bpy.context.view_layer.update(); R={}
for o in bpy.data.objects:
    if o.name.startswith('Napis · '): t=o.matrix_world.translation; R[o.name]=dict(p=o.get('unity_sciezka',''),x=(o.data.body if o.type=='FONT' else '')[:40],s=[round(t.x*K,3),round(t.z*K,3),round(t.y*K,3)],k={k:str(o[k])[:60] for k in o.keys()})
json.dump(R,open('/home/claude/blend/gra/napisy0.json','w'),ensure_ascii=False); print(len(R)); [print(k[:80],v) for k,v in list(R.items())[:4]]
