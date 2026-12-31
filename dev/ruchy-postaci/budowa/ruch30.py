# Odczyt klipow z FBX (Blender) do zapisu gry: obrot kazdej kosci wzgledem pozy T w osiach postaci. Uklad prawoskretny, przod +Z, gora +Y.
import bpy,sys,os,json,math,numpy as np,traceback
B0=['Hips','Spine','Spine1','Spine2','Neck','Head']
for s in('Left','Right'): B0+= [s+x for x in('Shoulder','Arm','ForeArm','Hand','UpLeg','Leg','Foot','ToeBase')]
FN=[s+'Hand'+f+str(k) for s in('Left','Right') for f in('Thumb','Index','Middle','Ring','Pinky') for k in(1,2,3)]
K=B0+FN; NR={n:i for i,n in enumerate(K)}
def short(n): return n.split(':')[-1].replace('mixamorig','').replace('Character1_','')
CONV=np.array([[1,0,0],[0,0,1],[0,-1,0]],float)  # Blender (z w gore) -> y w gore, przod +z
def m2q(M): # macierze (...,3,3) -> kwaterniony xyzw
    M=np.asarray(M); t=np.trace(M,axis1=-2,axis2=-1); q=np.empty(M.shape[:-2]+(4,))
    m00,m11,m22=M[...,0,0],M[...,1,1],M[...,2,2]
    c=np.stack([m00-m11-m22,m11-m00-m22,m22-m00-m11,t],-1); k=np.argmax(c,-1)
    for i in range(4):
        s=k==i
        if not s.any(): continue
        m=M[s]; r=np.sqrt(np.maximum(1e-12,1+c[s][:,i]))/2; f=.25/r
        if i==3: v=[(m[:,2,1]-m[:,1,2])*f,(m[:,0,2]-m[:,2,0])*f,(m[:,1,0]-m[:,0,1])*f,r]
        if i==0: v=[r,(m[:,0,1]+m[:,1,0])*f,(m[:,0,2]+m[:,2,0])*f,(m[:,2,1]-m[:,1,2])*f]
        if i==1: v=[(m[:,0,1]+m[:,1,0])*f,r,(m[:,1,2]+m[:,2,1])*f,(m[:,0,2]-m[:,2,0])*f]
        if i==2: v=[(m[:,0,2]+m[:,2,0])*f,(m[:,1,2]+m[:,2,1])*f,r,(m[:,1,0]-m[:,0,1])*f]
        q[s]=np.stack(v,-1)
    return q/np.linalg.norm(q,axis=-1,keepdims=True)
def q2m(q):
    x,y,z,w=np.moveaxis(q/np.maximum(1e-9,np.linalg.norm(q,axis=-1,keepdims=True)),-1,0)
    return np.stack([np.stack([1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],-1),np.stack([2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],-1),np.stack([2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)],-1)],-2)
def ft(a,b): # obrot a->b
    a=a/np.linalg.norm(a); b=b/np.linalg.norm(b); v=np.cross(a,b); c=a@b
    if c<-.99999: return np.diag([-1.,1,-1])
    V=np.array([[0,-v[2],v[1]],[v[2],0,-v[0]],[-v[1],v[0],0]]); return np.eye(3)+V+V@V/(1+c)
def orto(M): # usun skale
    return M/np.maximum(1e-9,np.linalg.norm(M,axis=-2,keepdims=True))
def rig_info(arm):
    bones=list(arm.data.bones); W=np.array(arm.matrix_world); A=CONV@W[:3,:3]; o=CONV@W[:3,3]
    rest={b.name:np.array(b.matrix_local) for b in bones}
    pos={short(b.name):A@rest[b.name][:3,3]+o for b in bones}
    rot={short(b.name):orto(A@rest[b.name][:3,:3]) for b in bones}
    u=pos['Head']-pos['Hips']; # plik zapisany w pozie lezacej: postaw poze wyjsciowa na nogi
    if u[1]<.6*np.linalg.norm(u) and u[2]>.6*np.linalg.norm(u):
        Q=np.array([[1.,0,0],[0,0,1],[0,-1,0]]); pos={k:Q@v for k,v in pos.items()}; rot={k:Q@v for k,v in rot.items()}
    d=pos['RightUpLeg']-pos['LeftUpLeg']; d[1]=0   # w ukladzie prawoskretnym przod +Z => prawa strona to -X
    yaw=math.atan2(d[2],-d[0]); 
    c,s=math.cos(yaw),math.sin(yaw); Y=np.array([[c,0,s],[0,1,0],[-s,0,c]])
    e=Y@d; 
    if e[0]>0 or abs(e[2])>1e-3*abs(e[0]): 
        c,s=math.cos(-yaw),math.sin(-yaw); Y=np.array([[c,0,s],[0,1,0],[-s,0,c]]); e=Y@d
    assert e[0]<0 and abs(e[2])<1e-3*abs(e[0]),('kierunek',e)
    pos={k:Y@v for k,v in pos.items()}; rot={k:Y@v for k,v in rot.items()}
    C={}
    for n in K:
        C[n]=np.eye(3)
        s='Left' if n.startswith('Left') else 'Right' if n.startswith('Right') else ''; r=n[len(s):]
        if n not in pos or not s or r[:5] in('HandT','HandI','HandM','HandR','HandP'): continue
        do={'Arm':'ForeArm','ForeArm':'Hand','Hand':'HandMiddle1','UpLeg':'Leg','Leg':'Foot','Foot':'ToeBase','ToeBase':'ToeBase'}.get(r,''); od='Foot' if r=='ToeBase' else r
        if do and s+do in pos and s+od in pos:
            k=pos[s+do]-pos[s+od]; st=do=='ToeBase'
            if st: k=k*np.array([1,0,1])
            C[n]=ft(np.array([0,0,1.]) if st else np.array([0,-1.,0]) if r.endswith('Leg') else np.array([1. if s=='Left' else -1.,0,0]),k)
    return dict(bones=bones,A=Y@A,o=Y@o,rest=rest,pos=pos,rot=rot,C=C,scale=np.linalg.norm(A[:,0]))
def curves(act):
    out=[]
    if getattr(act,'layers',None):
        for l in act.layers:
            for st in l.strips:
                for cb in st.channelbags: out+=list(cb.fcurves)
    else: out=list(act.fcurves)
    return out
def sample(arm,ri,act,fps_src,fps=30.,dlugi=200.):
    fc={}
    for f in curves(act):
        if not f.data_path.startswith('pose.bones["'): continue
        b=f.data_path.split('"')[1]; p=f.data_path.rsplit('.',1)[-1]; fc.setdefault(b,{})[(p,f.array_index)]=f
    if len(fc)<15: return None
    a,b=act.frame_range; T=(b-a)/fps_src
    if T>dlugi: fps=15.
    n=max(2,int(round(T*fps))+1); t=a+np.linspace(0,1,n)*(b-a); real=(n-1)/T if T>0 else fps
    def ev(f):
        N=len(f.keyframe_points)
        if N==0: return np.zeros(len(t)),None
        co=np.empty(N*2); f.keyframe_points.foreach_get('co',co); return np.interp(t,co[0::2],co[1::2]),co
    G={}; P={}
    for bone in ri['bones']:
        nm=bone.name; c=fc.get(nm,{}); L=np.zeros((n,3)); 
        for i in range(3):
            if('location',i) in c: L[:,i]=ev(c[('location',i)])[0]
        if('rotation_quaternion',0) in c and len(c[('rotation_quaternion',0)].keyframe_points):
            q=np.stack([c[('rotation_quaternion',i)] and ev_q(c[('rotation_quaternion',i)],t) for i in range(4)],-1)
            R=q2m(np.stack([q[:,1],q[:,2],q[:,3],q[:,0]],-1))
        else: R=np.broadcast_to(np.eye(3),(n,3,3))
        r=ri['rest'][nm]; par=bone.parent
        if par:
            rel=np.linalg.inv(ri['rest'][par.name])@r; pr,pp=G[par.name],P[par.name]
            base=pr@rel[:3,:3]; bp=pp+pr@rel[:3,3]
        else: base=np.broadcast_to(r[:3,:3],(n,3,3)); bp=np.broadcast_to(r[:3,3],(n,3))
        G[nm]=base@R; P[nm]=bp+np.einsum('nij,nj->ni',base,L)
    A,o=ri['A'],ri['o']; q=np.zeros((n,len(K),4)); q[...,3]=1; ps={}
    bys={short(b.name):b.name for b in ri['bones']}; par_of={}
    for i,k in enumerate(K):
        if k not in bys:
            continue
        W=orto(A@G[bys[k]]); X=W@ri['rot'][k].T@ri['C'][k]; q[:,i]=m2q(X)
    for i,k in enumerate(K): # brak kosci: jak rodzic
        if k not in bys: q[:,i]=q[:,NR['LeftHand'] if k.startswith('Left') else NR['RightHand'] if k.startswith('Right') else NR['Spine2']]
    wp=lambda k:(A@P[bys[k]].T).T+o
    hip=wp('Hips'); return dict(q=q,hip=hip,fps=real,T=T,feet={k:wp(k) for k in('LeftFoot','LeftToeBase','RightFoot','RightToeBase')})
def ev_q(f,t):
    if len(f.keyframe_points)==0: return np.zeros(len(t))
    N=len(f.keyframe_points); co=np.empty(N*2); f.keyframe_points.foreach_get('co',co); return np.interp(t,co[0::2],co[1::2])
def load(f):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f,use_anim=True,ignore_leaf_bones=False,automatic_bone_orientation=False)
    arms=[o for o in bpy.data.objects if o.type=='ARMATURE']; arms=[a for a in arms if any(short(b.name)=='Hips' for b in a.data.bones)]
    if not arms: raise Exception('bez szkieletu')
    arm=arms[0]; return arm
def meta(ri,low=None):
    p=ri['pos']; return dict(biodra=float(p['Hips'][1]),stopa=float(min(p['LeftFoot'][1],p['RightFoot'][1])),palce=float(min(p['LeftToeBase'][1],p['RightToeBase'][1])),pos={k:[round(float(x),5) for x in v] for k,v in p.items()})
if __name__=='__main__':
    out=sys.argv[sys.argv.index('--')+1]; files=json.load(open(sys.argv[sys.argv.index('--')+2])); os.makedirs(out,exist_ok=True); rep=[]
    for id_,f in files:
        dst=os.path.join(out,id_+'.npz')
        if os.path.exists(dst): continue
        try:
            arm=load(f); ri=rig_info(arm); fps=bpy.context.scene.render.fps/bpy.context.scene.render.fps_base; D={}; info=[]
            for act in bpy.data.actions:
                s=sample(arm,ri,act,fps)
                if s is None: continue
                n=act.name.split('|'); nm=n[-1] if n[-1] not in('Layer0','BaseLayer') else (n[-2] if len(n)>1 else n[-1])
                i=len(info); D[f'q{i}']=np.round(s['q']*32767).astype(np.int16); D[f'h{i}']=s['hip'].astype(np.float32); D[f'f{i}']=np.stack([s['feet'][k] for k in('LeftFoot','LeftToeBase','RightFoot','RightToeBase')],1).astype(np.float32)
                info.append(dict(nazwa=nm,pelna=act.name,fps=s['fps'],T=s['T'],n=len(s['hip'])))
            np.savez(dst,meta=json.dumps(dict(id=id_,plik=f,klipy=info,rig=meta(ri))),**D); print('OK',id_,len(info),flush=True)
        except Exception as e: print('BLAD',id_,f,repr(e),flush=True); traceback.print_exc()
