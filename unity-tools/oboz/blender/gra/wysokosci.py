"""Czy tam, gdzie postacie siadają, stają i łapią, nowa powierzchnia jest na tej samej wysokości co stara?"""
import bpy,json,re,numpy as np,collections
from embreex import rtcore_scene as rtcs
from embreex.mesh_construction import TriangleMesh
B='/home/claude/blend/'; plan=json.load(open(B+'gra/plan.json')); bpy.ops.wm.open_mainfile(filepath=B+'oboz.blend'); bpy.context.view_layer.update(); O={o['unity_id']:o for o in bpy.data.objects if 'unity_id' in o}; US=json.load(open(B+'gra/ustawienia.json'))
W=re.compile(r'Bench_\d|Ława|ława|Siedzisko|Skoki|step_platform|Mata bez|Podest z desek|parallel_bars|horizontal_bar|pull_up_rack|StaticVisual|deski_pod|plotno_ringu|Podłoga|Deski pawilonu|Nawierzchnia|Pattern|yoga|abdominal|/bench|Schod|deski_skrzynia|sauna|Oktagon/Geometria|blat|bal_ciety|belka|Table|biezni',re.I)
for c in plan:
    z=np.load(B+f'gra/wyn/{c}_kontrola.npz'); P=z['P'].astype(np.float32); sc=rtcs.EmbreeScene(); TriangleMesh(sc,P); R=collections.defaultdict(list); zost=re.compile('|'.join(US['*']['zostaw']+US.get(c,{}).get('zostaw',[])))
    for i in plan[c]['us']:
        o=O[i]; s=o['unity_sciezka']
        if zost.search(s) or not W.search(s): continue
        me=o.data; me.calc_loop_triangles(); n=len(me.loop_triangles); v=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',v); M=np.array(o.matrix_world); v=v.reshape(-1,3)@M[:3,:3].T+M[:3,3]; t=np.empty(n*3,np.int32); me.loop_triangles.foreach_get('vertices',t); T=v[t].reshape(-1,3,3); nr=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]); a=np.linalg.norm(nr,axis=1); g=(nr[:,2]>.9*a)&(a>1e-5); T=T[g]; a=a[g]
        if not len(T): continue
        rg=np.random.default_rng(1); k=rg.choice(len(T),400,p=a/a.sum()); u=rg.random((400,2)); u=np.where(u.sum(1,keepdims=True)>1,1-u,u); q=(T[k,0]+(T[k,1]-T[k,0])*u[:,:1]+(T[k,2]-T[k,0])*u[:,1:]).astype(np.float32)
        d=sc.run(q+np.float32([0,0,.45]),np.tile(np.float32([0,0,-1]),(400,1)),query='DISTANCE'); r=.45-d; ok=r>-.5; e=[]
        zz=np.round(q[:,2]/.05)*.05
        for h in np.unique(zz):
            w=zz==h
            if w.sum()<16: continue
            e.append((round(float(h),2),int(w.sum()),round(float(np.median(r[w&ok])),3) if (w&ok).any() else None,round(float((w&ok).sum()/w.sum()),2)))
        R[re.sub(r'\d{3,}','#','/'.join(s.split('/')[1:]))[-95:]].append(e)
    print('##',c)
    for k,L in R.items(): print('  ',k,len(L),sorted([x for e in L for x in e],key=lambda x:-x[1])[:5])
