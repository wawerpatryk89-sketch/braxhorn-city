# dla każdego ciosu: przy jakiej odległości osi dwóch postaci pięść albo stopa dotyka ciała przeciwnika w gardzie (prawdziwe siatki obu postaci)
import bpy,sys,numpy as np; from mathutils import Matrix,Vector
D='/home/claude/win/npc/'; sys.path.insert(0,D+'tools'); import proba as X; from scipy.spatial import cKDTree
K,R=X.czytaj()
def siatka(id,ru,kl,wys):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{D}postacie/{id}/{id}.fbx'); arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]
    p=X.Postac(id); pe,v,h,q=R[ru]; n=kl; G,P=p.poza(K,h[n],q[n]); mw=arm.matrix_world.copy(); inv=mw.inverted(); ozn={v:k for k,v in p.nazwy.items()}; lo=Vector((0,0,p.lo[2]))
    for b in sorted(arm.pose.bones,key=lambda b:len(b.parent_recursive)):
        k=ozn.get(b.name.split(':')[-1])
        if k:
            rest=mw@b.bone.matrix_local; r3=np.array(rest.to_3x3()); r3=r3/np.linalg.norm(r3,axis=0); W=Matrix((G[k]@r3).tolist()).to_4x4(); W.translation=Vector(P[k].tolist())+lo; L=inv@W; loc,rot,_=L.decompose(); b.matrix=Matrix.LocRotScale(loc,rot,b.bone.matrix_local.to_scale()); bpy.context.view_layer.update()
    dg=bpy.context.evaluated_depsgraph_get(); V=[];B=[]
    for o in [o for o in bpy.data.objects if o.type=='MESH']:
        e=o.evaluated_get(dg); m=e.to_mesh(); M=np.array(o.matrix_world); a=np.empty(len(m.vertices)*3); m.vertices.foreach_get('co',a); a=a.reshape(-1,3)@M[:3,:3].T+M[:3,3]; gn={g.index:ozn.get(g.name.split(':')[-1],'') for g in o.vertex_groups}
        for vv in o.data.vertices: B.append(gn.get(max(vv.groups,key=lambda g:g.weight).group,'') if vv.groups else '')
        V.append(a)
    V=np.concatenate(V)-[0,0,p.lo[2]]; s=wys/p.h; return V*s,np.array(B),p.poz['Hips'][2]*s
import json,re
O={}
for l in open('/home/claude/win/repo/unity-city/Assets/Windows/Zycie/Resources/ZycieMM/plan.txt',encoding='utf8'):
    f=l.strip().split('|')
    if f[0]=='O' and f[10] in('zawodnik','zadymiarz'):
        for m in set(x for x in f[3:6] if x): O[m]=float(f[6])
for b in('brax','brax2','brax3'): O[b]=1.80
C=[('Jab',11,'Hand','gl'),('Cross',34,'Hand','gl'),('Sierp',13,'Hand','gl'),('Podbrodkowy',12,'Hand','gl'),('KopBok',21,'Foot','tu'),('KopObrot',32,'Foot','gl'),('Kop',16,'Foot','tu'),('Kolano',29,'Leg','tu')]
W={}; S={}
for i,(m,w) in enumerate(O.items()):
    V,b,hy=siatka(m,'Garda',0,w); cialo=~np.isin(b,[s+x for s in('Left','Right') for x in('Arm','ForeArm','Hand','Shoulder')])&~np.array(['Hand' in x for x in b]); u=V[cialo]; g=lambda lo,hi:float(-np.percentile(u[(u[:,2]>lo*w)&(u[:,2]<hi*w)][:,1],2)); S[m]=(u*[-1,-1,1]); d=dict(w=w,biodra=hy,glowa=g(.80,.93),tulow=g(.52,.76),noga=[],ciosy={})
    for nz,kl,cz,cel in C:
        n=min(kl,len(R[nz][3])-1); V,b,hy=siatka(m,nz,n,w); f=np.array([cz in x and (cz!='Hand' or True) for x in b]) if cz!='Leg' else np.isin(b,['LeftLeg','RightLeg','LeftUpLeg','RightUpLeg']); L=V[f]; y=L[:,1].min(); p=L[L[:,1]<y+.16]; d['ciosy'][nz]=[float(-y),float(p[:,2].mean()/w),float(p[:,0].mean())]; d.setdefault('L',{})[nz]=p
    W[m]=d; print(m,round(d['glowa'],2),round(d['tulow'],2),{k:[round(x,2) for x in v] for k,v in d['ciosy'].items()},flush=True)
M=list(W); kor={}
for nz,kl,cz,cel in C:
    e=[]
    for a in M[::2]:
        T=cKDTree(W[a]['L'][nz]); y0=W[a]['L'][nz][:,1].min()
        for c in M[1::3]:
            D0=None
            for d in np.arange(2.3,.3,-.02):
                q=S[c]-[0,d,0]; m=np.abs(q[:,1]-y0)<.4
                if m.any() and T.query(q[m],distance_upper_bound=.05)[0].min()<.02: D0=d; break
            if D0: e.append(D0-W[a]['ciosy'][nz][0]-W[c]['glowa' if cel=='gl' else 'tulow'])
    e=np.array(e); kor[nz]=float(np.median(e)); print(nz,'poprawka',round(np.median(e),3),'rozrzut',np.percentile(np.abs(e-np.median(e)),[50,90,100]).round(3),flush=True)
with open('/home/claude/win/repo/unity-city/Assets/Windows/Zycie/Resources/ZycieMM/zasieg.txt','w') as f:
    f.write('# zasięg ciosów zmierzony na siatkach postaci (udział wzrostu): model|głowa|tułów|'+'|'.join(x[0] for x in C)+'\n')
    for m,d in W.items(): f.write(m+'|'+'|'.join(f'{x/d["w"]:.4f}' for x in [d['glowa'],d['tulow']]+[d['ciosy'][x[0]][0]+kor[x[0]] for x in C])+'\n')
print('GOTOWE')
