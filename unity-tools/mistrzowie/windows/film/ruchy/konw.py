# Mixamo (poza T) -> ruchy gry: obrót każdej kości względem pozy T w układzie postaci (Unity), biodra i stopy w wysokościach bioder
import bpy,zipfile,os,sys,numpy as np
sys.path.insert(0,'/home/claude/film'); import ruchy as RU
KOS=RU.kos
def wczytaj(nazwa):
    z=zipfile.ZipFile('/tmp/anim/pozycja.T.animacje.zip'); n=[i for i in z.namelist() if i.endswith('/'+nazwa) or i==nazwa][0]; p='/tmp/anim/x.fbx'; open(p,'wb').write(z.read(n))
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=p); ar=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]; sc=bpy.context.scene; f0,f1=ar.animation_data.action.frame_range; fps=sc.render.fps/sc.render.fps_base
    mw=np.array(ar.matrix_world); B={b.name.split(':')[-1]:b for b in ar.data.bones}; P={b.name.split(':')[-1]:b for b in ar.pose.bones}
    def rot(m): u,_,v=np.linalg.svd(np.array(m)[:3,:3]); return u@v
    M=np.array([[-1,0,0],[0,0,1],[0,-1,0]],float); W=rot(mw); sk=np.linalg.norm(mw[:3,0])
    r0={k:W@rot(B[k].matrix_local) for k in B}; p0={k:(mw@np.append(np.array(B[k].head_local),1))[:3] for k in B}; hh=p0['Hips'][2]-min(p0['LeftToeBase'][2],p0['RightToeBase'][2],0)
    hh=p0['Hips'][2]; n=int(round((f1-f0)/fps*30))+1; Q=np.zeros((n,len(KOS),4)); H=np.zeros((n,3)); S=np.zeros(n)
    from mathutils import Matrix
    for i in range(n):
        t=f0+i/30*fps; sc.frame_set(int(t),subframe=t-int(t))
        for j,k in enumerate(KOS):
            if k not in P: Q[i,j]=(0,0,0,1); continue
            d=(W@rot(P[k].matrix))@r0[k].T; u=M@d@M.T; q=Matrix(u).to_quaternion(); Q[i,j]=(q.x,q.y,q.z,q.w)
        poz=lambda k:(mw@np.append(np.array(P[k].matrix)[:3,3],1))[:3]
        H[i]=M@(poz('Hips')-p0['Hips'])/hh; S[i]=min((poz(k)[2]-p0[k][2])/hh for k in('LeftFoot','RightFoot','LeftToeBase','RightToeBase'))
    for j in range(len(KOS)):
        for i in range(1,n):
            if Q[i,j]@Q[i-1,j]<0: Q[i,j]*=-1
    return Q,H,S,hh,sk
def amp(q):
    q=q/np.linalg.norm(q,axis=1,keepdims=True); m=q.mean(0); m/=np.linalg.norm(m); return 2*np.degrees(np.arccos(np.clip(np.abs(q@m),0,1))).max()
if __name__=='__main__':
    for n in sys.argv[1:]:
        Q,H,S,hh,sk=wczytaj(n); np.savez('/home/claude/anim/'+n.replace(' ','_').replace('.fbx','')+'.npz',Q=Q,H=H,S=S); L=len(H); v=(H[-1]-H[0])/max(1e-6,(L-1)/30)
        print(n,'klatek',L,f'{(L-1)/30:.1f}s','v',v.round(2),'st',S.min().round(3),S.max().round(3),'amp',*[f'{b}:{amp(Q[:,KOS.index(b)]):.0f}' for b in('Hips','Spine2','LeftArm','LeftForeArm')])
