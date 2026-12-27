# ruchy2.bytes: ruchy z biblioteki właściciela dołożone do gry (walka z cieniem z jego boksów, truchcik, luźny chód)
import numpy as np,struct
from kal import mul,inv,ang,C,K,R
nl=len(K)
def sl(a,b,u):
    d=(a*b).sum(-1,keepdims=True); b=np.where(d<0,-b,b); q=a*(1-u)+b*u; return q/np.linalg.norm(q,axis=-1,keepdims=True)
def kl(n): d=np.load(n+'.npz'); return mul(d['Q'],C[None]),d['H'].copy(),d['S'].copy()
# --- walka z cieniem: klipy zaczynają się i kończą w tej samej gardzie, więc łączą się bez szwu; martwe klatki na końcach wycięte
def zywe(q,h,s,prog=1.2,zap=3):
    e=np.array([ang(q[i,:22],q[0,:22]).mean() for i in range(len(q))]); i=[k for k in range(len(q)) if e[k]>prog]; a=max(0,i[0]-zap); b=min(len(q),i[-1]+1+zap); return q[a:b],h[a:b],s[a:b]
Lan=['Lead_Jab_(2)','Jab_Cross_(1)','Hook_(5)','Body_Jab_Cross','Lead_Jab_(1)','Hook_(3)','Punch_Combo_(1)']
Q=H=S=None; N=5
for n in Lan:
    q,h,s=zywe(*kl(n))
    if Q is None: Q,H,S=q,h,s; continue
    u=np.linspace(0,1,N+2)[1:-1]; m=sl(Q[-N:],q[:N],u[:,None,None]); mh=H[-N:]*(1-u[:,None])+h[:N]*u[:,None]; ms=S[-N:]*(1-u)+s[:N]*u; Q=np.concatenate([Q[:-N],m,q[N:]]); H=np.concatenate([H[:-N],mh,h[N:]]); S=np.concatenate([S[:-N],ms,s[N:]])
print('CienBoks',len(Q),len(Q)/30)
# --- skala wychylenia wokół średniej pozy
def stara(n): r=R.R[n]; q=r[5].astype(float); q/=np.linalg.norm(q,axis=-1,keepdims=True); return q,r[3].astype(float).copy(),r[4].astype(float).copy(),r[1]
def sred(c): A=np.einsum('ni,nj->ij',c,c); return np.linalg.eigh(A)[1][:,-1]
RODZ={'Spine':'Hips','Spine1':'Spine','Spine2':'Spine1','Neck':'Spine2','Head':'Neck'}
for b in('Left','Right'): RODZ.update({b+'Shoulder':'Spine2',b+'Arm':b+'Shoulder',b+'ForeArm':b+'Arm',b+'Hand':b+'ForeArm',b+'UpLeg':'Hips',b+'Leg':b+'UpLeg',b+'Foot':b+'Leg',b+'ToeBase':b+'Foot'})
def rodzic(k): 
    if k in RODZ: return RODZ[k]
    if k=='Hips': return None
    p=k[:-1]+str(int(k[-1])-1); return p if k[-1]!='1' else ('Left' if k.startswith('Left') else 'Right')+'Hand'
def skaluj(q,w):  # w: kość -> mnożnik, liczone względem rodzica, więc łańcuch zostaje spójny
    I=np.array([0,0,0,1.]); lok={}; 
    for j,k in enumerate(K): p=rodzic(k); lok[k]=q[:,j] if p is None else mul(inv(q[:,K.index(p)]),q[:,j])
    out=np.zeros_like(q)
    for j,k in enumerate(K):
        l=lok[k]; g=w(k)
        if g!=1:
            m=sred(l); d=mul(inv(np.broadcast_to(m,l.shape)),l); d*=np.sign(d[:,3:4]+1e-9); a=np.arccos(np.clip(d[:,3],-1,1)); sn=np.sin(a); os=d[:,:3]/np.maximum(sn,1e-6)[:,None]; a2=a*g; d2=np.concatenate([os*np.sin(a2)[:,None],np.cos(a2)[:,None]],1); l=mul(np.broadcast_to(m,l.shape),d2)
        p=rodzic(k); out[:,j]=l if p is None else mul(out[:,K.index(p)],l)
    return out
NOGI=('UpLeg','Leg','Foot','ToeBase')
qt,ht,st,vt=stara('Trucht'); g=.60; wT=lambda k:g if k.endswith(NOGI) else .8 if 'Arm' in k or 'Shoulder' in k else .9
qT=skaluj(qt,wT); hT=ht.mean(0)+(ht-ht.mean(0))*.75; hT[:,1]+=.018
qc,hc,sc,vc=stara('ChodTwardy'); wC=lambda k:1.0 if k.endswith(NOGI) else 1.22 if 'Arm' in k or 'Shoulder' in k else 1.25 if k in('Hips','Spine','Spine1','Spine2') else 1.0
qC=skaluj(qc,wC)
def zapis(p,l):
    b=b'BRR1'+struct.pack('<i',nl)
    def s(t): e=t.encode(); return bytes([len(e)])+e
    for k in K: b+=s(k)
    b+=struct.pack('<i',len(l))
    for n,pet,v,q,h,st in l:
        b+=s(n)+bytes([pet])+struct.pack('<fi',v,len(q))+h.astype('<f4').tobytes()+st.astype('<f4').tobytes()+np.clip(np.round(q*32767),-32767,32767).astype('<i2').tobytes()
    open(p,'wb').write(b); print(p,len(b))
zapis('/mnt/user-data/outputs/u/ruchy2.bytes',[('CienBoks',0,0.,Q,H,S),('Truchcik',1,vt*g*.98,qT,hT,st),('ChodLuzny',1,vc,qC,hc,sc)])
np.savez('nowe.npz',Q=Q,H=H,qT=qT,hT=hT,qC=qC,hC=hc)
