"""Zbiera wszystkie nowe przedmioty (przed sklejeniem) z położeniem, żeby zmierzyć kolizje i wiszące rzeczy → kontrola.npz"""
import bpy,numpy as np,json,sys
from mathutils import Vector
B='/home/claude/blend/'; CZ=['oktagon','sauna','laznia','arena_lesna','tablica','arena_glowna','stanowiska','stolowka','budynki','wiaty','silownia','brama','kadra','bieznia','domek']; W=[]; T={}
for c in CZ:
    bpy.ops.wm.open_mainfile(filepath=B+f'premium_{c}.blend'); ko=[k for k in bpy.data.collections if k.name.startswith(('PREMIUM','PRÓBKA'))]; Z={o for k in ko for o in k.all_objects}; tr=[]
    if c=='domek': Z|={o for o in bpy.data.objects if '/Domek 3/' in o.get('unity_sciezka','')}
    dg=bpy.context.evaluated_depsgraph_get()
    for o in Z:
        if o.type not in ('MESH','CURVE','FONT') or o.name.startswith(('Trawa','Paproć','Zrębki','Sierść','Płomień','Para','Dym')): continue
        q=[o.matrix_world@Vector(b) for b in o.bound_box]; mn=[min(v[i] for v in q) for i in range(3)]; mx=[max(v[i] for v in q) for i in range(3)]; W.append((c,o.name,*mn,*mx))
        if o.type=='MESH' and mn[2]<2.2 and len(o.data.polygons)<200000:
            me=o.data; me.calc_loop_triangles(); n=len(me.vertices); v=np.empty(n*3,np.float32); me.vertices.foreach_get('co',v); M=np.array(o.matrix_world); v=v.reshape(-1,3)@M[:3,:3].T+M[:3,3]; i=np.empty(len(me.loop_triangles)*3,np.int32); me.loop_triangles.foreach_get('vertices',i); t=v[i].reshape(-1,3,3); k=(t[:,:,2].min(1)<2.2)&(t[:,:,2].max(1)>.22); tr.append(t[k].astype(np.float32))
    T[c]=np.concatenate(tr) if tr else np.zeros((0,3,3),np.float32); print(c,len(Z),len(T[c]),flush=True)
json.dump(W,open(B+'kontrola.json','w')); np.savez_compressed(B+'kontrola_tri.npz',**T)
