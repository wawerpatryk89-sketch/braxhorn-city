"""Z całego przebudowanego obozu zbiera to, co leży na ziemi: ścieżki, bieżnię, place, obrysy budynków i stanowisk, pnie drzew → mapa.npz (do malowania gruntu)."""
import bpy,numpy as np,time
from mathutils import Vector
B='/home/claude/blend/'; t=time.time(); bpy.ops.wm.open_mainfile(filepath=B+'oboz_premium.blend')
K={'sciezka':('/Leśne dojścia','/Ciągłe dojścia'),'bieznia':('/BIEZNIA',),'plac':('/Dojazd i plac',)}
D={k:[] for k in ('sciezka','obrzeze','bieznia','plac','pobocze','niskie','wysokie')}; drzewa=[]; STARE=[]
def tri(o):
    me=o.data; me.calc_loop_triangles(); n=len(me.vertices); v=np.empty(n*3,np.float32); me.vertices.foreach_get('co',v); v=v.reshape(-1,3)@np.array(o.matrix_world.to_3x3()).T+np.array(o.matrix_world.translation); i=np.empty(len(me.loop_triangles)*3,np.int32); me.loop_triangles.foreach_get('vertices',i); return v[i].reshape(-1,3,3)
for o in bpy.data.objects:
    if o.type!='MESH' or o.hide_render or not len(o.data.polygons): continue
    s=o.get('unity_sciezka',''); n=o.name
    if 'Podłoże — trawnik' in s or n.startswith(('Trawa','Paproć','Zrębki')): continue
    if 'LOD' in n or '/Las' in s:
        w=o.matrix_world; b=[w@Vector(x) for x in o.bound_box]; h=max(x.z for x in b)-min(x.z for x in b)
        if h>1.2: drzewa.append((*w.translation,h,max(b,key=lambda x:x.x).x-min(b,key=lambda x:x.x).x))
        continue
    b=[o.matrix_world@Vector(x) for x in o.bound_box]
    if s and not o.library: STARE.append((s[-120:],n,*[min(x[i] for x in b) for i in range(3)],*[max(x[i] for x in b) for i in range(3)]))
    z0=min(x.z for x in b); z1=max(x.z for x in b); sx=max(x.x for x in b)-min(x.x for x in b); sy=max(x.y for x in b)-min(x.y for x in b)
    kl=None
    for k,f in K.items():
        if any(q in s for q in f): kl=k
    mt=o.data.materials[0].name if o.data.materials and o.data.materials[0] else ''
    if kl=='sciezka' and 'wood' in mt: kl='obrzeze'
    if kl=='plac' and mt=='gravel': kl='pobocze'
    if kl=='plac' and (z1-z0)>1: kl=None
    if n.startswith('premium_bieznia'):
        T=tri(o); q=T[:,:,2].max(1)<.115; D['bieznia'].append(T[q]); T=T[~q]; D['niskie'].append(T[T[:,:,2].min(1)<.35]); continue
    if kl is None:
        T=tri(o); g=T[:,:,2]; T=T[(g.min(1)<.45)&(g.max(1)<3.2)] if '·' in n and 'reszta' in n else T[g.min(1)<.35]
        if len(T): D['niskie'].append(T)
    else: D[kl].append(tri(o))
np.savez_compressed(B+'mapa.npz',drzewa=np.array(drzewa,np.float32),**{k:(np.concatenate(v) if v else np.zeros((0,3,3),np.float32)) for k,v in D.items()})
print('MAPA',{k:sum(len(x) for x in v) for k,v in D.items()},'drzew',len(drzewa),round(time.time()-t),'s')

import json; json.dump(STARE,open(B+'stare.json','w'))
