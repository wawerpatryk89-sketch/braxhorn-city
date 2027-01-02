# nagrania ludzi (CMU + kolarze z Zenodo 10668611, CC BY 4.0) -> zapis gry
import sys; sys.path[:0]=['/home/claude/nagr/py','/home/claude/brax/py','/home/claude/work']
import numpy as np,pickle,glob; from bvh import *; import cialo as C; from cialo import qm,qi,rot,zm,ciag,glq,gl,probki,nz,I,K,miedzy
import zycie2 as Z2
def kolarz(nr,t0,t1,jazda):
    """jazda: (a,b) sekundy, w ktorych siedzi i pedaluje: z nich kierunek roweru"""
    p=glob.glob(f'/home/claude/nagr/rower/{nr}_*/*.bvh')[0]; N,PA,OF,CH,M,f=wczytaj(p); i={n:k for k,n in enumerate(N)}
    def ob(a,b): return fk(N,PA,OF,CH,M[int(a*f):int(b*f)+1])
    GT,PT=fk(N,PA,OF,CH,M[:1]); GR,P=ob(t0,t1); _,PJ=ob(*jazda)
    w=lambda PP,a,b:PP[:,i[b]]-PP[:,i[a]]
    # przod z pozy T i kierunek jazdy
    l=w(PT,'RightArm','LeftArm')[0]; fT=np.cross(l,[0,1,0]); yT=np.arctan2(fT[0],fT[2]); lj=w(PJ,'RightUpLeg','LeftUpLeg').mean(0); fj=np.cross(lj,[0,1,0]); yJ=np.arctan2(fj[0],fj[2])
    Ry=lambda a:np.array([[np.cos(a),0,np.sin(a)],[0,1,0],[-np.sin(a),0,np.cos(a)]])
    RT,RJ=Ry(-yT),Ry(-yJ); n=len(GR); q=np.zeros((n,52,4)); q[...,3]=1
    leg=np.linalg.norm(w(PT,'LeftUpLeg','LeftLeg')[0])+np.linalg.norm(PT[0,i.get('LeftFoot',i.get('LeftLeg_kon'))]-PT[0,i['LeftLeg']])
    for k in K[:22]:
        if k not in i: continue
        j=i[k]; D=np.einsum('nij,jk->nik',GR[:,j],GT[0,j].T) # obrot od pozy T w swiecie
        D=np.einsum('ij,njk->nik',RT,D)@RT.T # os T: przod +z
        # kosc w pozie T nagrania -> idealna poza T
        c=[x for x in range(len(N)) if PA[x]==j and not any(s in N[x] for s in('Thumb','Index','Pinky','Ring'))]
        ideal={'Arm':None}; v=None
        if c: v=RT@(PT[0,c[0]]-PT[0,j]); v=v/np.linalg.norm(v)
        s=1 if k.startswith('Left') else -1; id_=None
        if k[4 if s>0 else 5:] in('Arm','ForeArm','Hand') : id_=np.array([s,0,0.])
        elif k.endswith('UpLeg') or k.endswith('Leg'): id_=np.array([0,-1,0.])
        elif k in('Spine','Spine1','Spine2'): id_=np.array([0,1,0.])
        if id_ is not None and v is not None:
            m=miedzy(id_[None],v[None])[0]; x,y,z,ww=m; Cm=np.array([[1-2*(y*y+z*z),2*(x*y-z*ww),2*(x*z+y*ww)],[2*(x*y+z*ww),1-2*(x*x+z*z),2*(y*z-x*ww)],[2*(x*z-y*ww),2*(y*z+x*ww),1-2*(x*x+y*y)]]); D=D@Cm
        q[:,I[k]]=zm(np.einsum('ij,njk->nik',Ry(yT-yJ),D))
    gr=PT[0,[i[x] for x in('LeftToeBase','RightToeBase') if x in i]+[i.get('LeftFoot',i.get('LeftLeg_kon'))],1].min()
    hT=PT[0,i['LeftUpLeg'],1]-PT[0,i.get('LeftFoot',i.get('LeftLeg_kon')),1]; skala=(1-.091)/hT*.96
    h=np.einsum('ij,nj->ni',RJ,P[:,i['Hips']]); pj=(RJ@PJ[:,i['Hips']].mean(0)); ank=PT[0,i.get('LeftFoot',i.get('LeftLeg_kon')),1]
    h=np.stack([(h[:,0]-pj[0])*skala,(h[:,1]-ank)*skala+.091,(h[:,2]-pj[2])*skala],1)
    if 'LeftToeBase' not in i or 'LeftFoot' not in i:
        for s in('Left','Right'): q[:,I[s+'Foot']]=q[:,I[s+'Leg']]
    for s in('Left','Right'):
        q[:,I[s+'ToeBase']]=q[:,I[s+'Foot']]
        for m in range(22,37) if s=='Left' else range(37,52): q[:,m]=q[:,I[s+'Hand']]
    T=(n-1)/f; m=int(round(T*30))+1
    # pojedyncze przeskoki czujnikow (kilka klatek): mediana w oknie 0,15 s
    from scipy.ndimage import median_filter
    k=int(.075*f)*2+1; d=np.sum(q[1:]*q[:-1],-1); z=np.ones((n,52)); z[1:]=np.cumprod(np.where(d<0,-1,1),0); q=median_filter(q*z[...,None],size=(k,1,1),mode='nearest'); q/=np.linalg.norm(q,axis=-1,keepdims=True); h=median_filter(h,size=(k,1),mode='nearest')
    q=glq(q,3); h=gl(h,3); return probki(q,m,True),probki(h,m),T
def cmu(take,t0,t1,kier=None,sm=True):
    W,hip,T=C.cmu(take,t0,t1); n=len(W); q=np.zeros((n,52,4)); q[...,3]=1; q[:,:22]=W[:,C.IB]
    if kier is not None:
        r=np.array([0,np.sin(-np.radians(kier)/2),0,np.cos(-np.radians(kier)/2)]); q=qm(r,q); hip=rot(np.broadcast_to(r,(n,4)),hip)
    for s in('Left','Right'):
        for m in range(22,37) if s=='Left' else range(37,52): q[:,m]=q[:,I[s+'Hand']]
    return q,hip,T
def wpis(naz,kat,q,h,T):
    z=Z2.zapis(naz,np.asarray(q,float),np.asarray(h,float),T); return dict(nazwa=naz,kat=kat,zr='nagr',**{k:z[k] for k in('q','h','L','P','T')})
