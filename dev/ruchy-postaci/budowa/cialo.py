# skladanie ruchu z nagran prawdziwych ludzi: anatomia stawow, postawa, chwyty
import sys; sys.path[:0]=['/home/claude/work','/home/claude/brax/py']
import numpy as np,pickle,json
import mc,build as Bd
from stawy import qm,qi,rot,I,K,skret
X=lambda q:q[...,[1,2,3,0]]
def nz(q): return q/np.maximum(1e-9,np.linalg.norm(q,axis=-1,keepdims=True))
def os_(ax,a): a=np.asarray(a,float); q=np.zeros(a.shape+(4,)); q[...,ax]=np.sin(a/2); q[...,3]=np.cos(a/2); return q
def slerp(a,b,u):
    u=np.asarray(u,float); u=u[...,None] if u.ndim==a.ndim-1 else u; d=(a*b).sum(-1,keepdims=True); b=np.where(d<0,-b,b); d=np.clip(np.abs(d),0,1); t=np.arccos(d); s=np.sin(t); k=s<1e-4
    return nz(np.where(k,a*(1-u)+b*u,(np.sin((1-u)*t)*a+np.sin(u*t)*b)/np.where(k,1,s)))
def pot(q,u): return slerp(np.broadcast_to(np.array([0,0,0,1.]),q.shape),q,u)
def miedzy(a,b): # najkrotszy obrot kierunku a na b
    a=a/np.linalg.norm(a,axis=-1,keepdims=True); b=b/np.linalg.norm(b,axis=-1,keepdims=True); c=np.cross(a,b); w=1+(a*b).sum(-1,keepdims=True); return nz(np.concatenate([c,np.maximum(w,1e-6)],-1))
def ciag(q): # ciaglosc znaku
    q=q.copy(); s=np.sign((q[1:]*q[:-1]).sum(-1)); s[s==0]=1; q[1:]*=np.cumprod(s,0)[...,None]; return q
def gl(x,w): # wygladzenie
    if w<3: return x
    k=np.hanning(w+2)[1:-1]; k/=k.sum(); p=np.pad(x,[(w//2,w//2)]+[(0,0)]*(x.ndim-1),mode='edge'); return np.apply_along_axis(lambda v:np.convolve(v,k,'valid'),0,p)
def glq(q,w): q=ciag(q); return nz(gl(q.reshape(len(q),-1),w).reshape(q.shape))
def probki(x,n,kw=False):
    t=np.linspace(0,len(x)-1,n); i=np.minimum(t.astype(int),max(0,len(x)-2)); u=t-i
    if kw: x=ciag(x); return nz(x[i]*(1-u)[:,None,None]+x[np.minimum(i+1,len(x)-1)]*u[:,None,None])
    return x[i]*(1-u).reshape((-1,)+(1,)*(x.ndim-1))+x[np.minimum(i+1,len(x)-1)]*u.reshape((-1,)+(1,)*(x.ndim-1))
sst=lambda x,a,b:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
BI,UD,LY=np.array([.093,-.04,0]),.434,.434; KOST=.091
def yaw(q): f=rot(q,[0,0,1]); return np.arctan2(f[...,0],f[...,2])
def cmu(c,t0,t1):
    """nagranie -> obroty wzgledem T, 30 kl/s, z prawdziwym zgieciem nadgarstka; miednica w wysokosciach bioder"""
    p=mc.find(c); fps=Bd.rate(c); W,hip,_=Bd.prep(c,0,10**9); names,G,P,ft=mc.load(p); ix={n:i for i,n in enumerate(names)}; b=min(int(t1*fps),len(W)-1); a=int(t0*fps); W=X(W)
    for s in('Left','Right'):
        g=1 if s=='Left' else -1; D=X(mc.qmul(G[1:],mc.qinv(G[:1]))); R=qm(qi(D[:,ix[s+'Hand']]),D[:,ix[s+'FingerBase']]); R=ciag(R[:,None])[:,0]
        # staly blad markera: srodek nagrania = lekko wyprostowana dlon
        sr=nz(np.median(R,0)); R=qm(np.broadcast_to(qi(sr),R.shape),R); kat=np.degrees(2*np.arccos(np.clip(np.abs(R[:,3]),0,1))); W[:,I_(s+'Hand')]=qm(W[:,I_(s+'Hand')],pot(R,np.minimum(1,45/np.maximum(kat,1))*.8))
    W=W[a:b]; hip=hip[a:b]; n=max(8,int(round(len(W)/fps*30))+1); W=glq(W,max(3,int(fps*.07)|1)); hip=gl(hip,max(3,int(fps*.1)|1)); return probki(W,n,True),probki(hip,n)/.99,(len(W)-1)/fps
def I_(k): return Bd.IX[k]
IB=[Bd.IX[k] for k in K]
# ---- nogi: dwie kosci, kolano zawsze zgina sie do przodu, stopa zostaje
def nogi(q,h,cel):
    """q[n,22+,4] obroty, h[n,3] srodek miednicy, cel {Left,Right:[n,3]} kostki; zmienia uda i lydki"""
    for s,g in(('Left',1),('Right',-1)):
        H=h+rot(q[:,0],BI*[g,1,1]); d=cel[s]-H; D=np.linalg.norm(d,axis=1); mx=(UD+LY)*.9992; u=np.clip(D,.25,mx); dn=d/D[:,None]; c=np.clip((UD*UD+u*u-LY*LY)/(2*UD*u),-1,1); si=np.sqrt(1-c*c)
        # biegun kolana: srednia z przodu miednicy i stopy, bez uciekania na bok
        f=np.cross(rot(q[:,I[s+'Foot']],[1,0,0]),[0,1,0.]); f/=np.linalg.norm(f,axis=1,keepdims=True)+1e-9; p=np.cross(rot(q[:,0],[1,0,0]),[0,1,0.]); p/=np.linalg.norm(p,axis=1,keepdims=True)+1e-9; ka=np.degrees(np.arctan2(p[:,2]*f[:,0]-p[:,0]*f[:,2],(p*f).sum(1)))*g; ka=np.where(np.abs(ka)>95,20,np.clip(ka,-20,48)); ka=np.radians(gl(ka[:,None],7)[:,0])*g*.62; b=np.stack([p[:,0]*np.cos(ka)+p[:,2]*np.sin(ka),0*ka,p[:,2]*np.cos(ka)-p[:,0]*np.sin(ka)],1); b=gl(b,5); b=b-dn*(b*dn).sum(1,keepdims=True); b/=np.linalg.norm(b,axis=1,keepdims=True)+1e-9
        Kn=H+dn*(UD*c)[:,None]+b*(UD*si)[:,None]; A=H+dn*u[:,None]
        for k,v in((s+'UpLeg',Kn-H),(s+'Leg',A-Kn)):
            y=-v/np.linalg.norm(v,axis=1,keepdims=True); x=np.cross(y,b); x/=np.linalg.norm(x,axis=1,keepdims=True); z=np.cross(x,y); q[:,I[k]]=zm(np.stack([x,y,z],-1))
    return q
def kostka(q,gora=32.,dol=52.,bok=38.): # staw skokowy w zakresie czlowieka: bez wykreconych stop z bledow nagrania
    for s in('Left','Right'):
        R=qm(qi(q[:,I[s+'Leg']]),q[:,I[s+'Foot']]); f=rot(R,[0,0,1.]); p=np.degrees(np.arctan2(f[:,1],f[:,2])); b=np.degrees(np.arctan2(f[:,0],np.hypot(f[:,1],f[:,2])))
        m=lambda x,a,z:np.where(x>z,z+4*np.tanh((x-z)/12),np.where(x<a,a+4*np.tanh((x-a)/12),x)); p2,b2=m(p,-dol,gora),m(b,-bok,bok)
        zle=(np.abs(p2-p)>.5)|(np.abs(b2-b)>.5)
        if not zle.any(): continue
        w=gl(zle.astype(float)[:,None],5)[:,0]; w=np.clip(np.maximum(w*1.6,zle),0,1); P,B_=np.radians(p2),np.radians(b2); z=np.stack([np.sin(B_),np.cos(B_)*np.sin(P),np.cos(B_)*np.cos(P)],-1); x=np.cross([0,1,0.],z); x/=np.linalg.norm(x,axis=1,keepdims=True); N=zm(np.stack([x,np.cross(z,x),z],-1)); R2=slerp(R,N,w); st=q[:,I[s+'Foot']].copy(); q[:,I[s+'Foot']]=qm(q[:,I[s+'Leg']],R2); d=qm(q[:,I[s+'Foot']],qi(st)); q[:,I[s+'ToeBase']]=qm(d,q[:,I[s+'ToeBase']])
    return q
def zm(M):
    m=M; t=np.stack([1+m[...,0,0]-m[...,1,1]-m[...,2,2],1-m[...,0,0]+m[...,1,1]-m[...,2,2],1-m[...,0,0]-m[...,1,1]+m[...,2,2],1+m[...,0,0]+m[...,1,1]+m[...,2,2]],-1); q=np.sqrt(np.maximum(t,0))/2
    q[...,0]=np.copysign(q[...,0],m[...,2,1]-m[...,1,2]); q[...,1]=np.copysign(q[...,1],m[...,0,2]-m[...,2,0]); q[...,2]=np.copysign(q[...,2],m[...,1,0]-m[...,0,1]); return nz(q)
def kostki(q,h):
    o={}
    for s,g in(('Left',1),('Right',-1)): o[s]=h+rot(q[:,0],BI*[g,1,1])+UD*rot(q[:,I[s+'UpLeg']],[0,-1,0])+LY*rot(q[:,I[s+'Leg']],[0,-1,0])
    return o
# ---- rece: lokiec jak zawias, skret przedramienia rozlozony, bark pracuje razem z reka
def rece(q):
    q=q.copy(); n=len(q)
    for s,g in(('Left',1),('Right',-1)):
        a,f,h,b=[I[s+k] for k in('Arm','ForeArm','Hand','Shoulder')]; ex=np.array([g,0,0.])
        # bark: unosi sie, gdy reka idzie w gore, i wysuwa sie, gdy siega do przodu
        d=rot(qm(qi(q[:,3]),q[:,a]),ex); el=np.degrees(np.arcsin(np.clip(d[:,1],-1,1))); fw=np.degrees(np.arctan2(d[:,2],np.maximum(.25,d[:,0]*g)))
        up=np.radians(24*sst(el,-25,75)-3*sst(-el,40,85)); ku=np.radians(14*sst(fw,15,100)); B=qm(os_(1,-g*ku),os_(2,g*up)); q[:,b]=glq(qm(q[:,3],B)[:,None],5)[:,0]
        # zawias lokcia
        F=rot(q[:,f],ex); d=rot(qi(q[:,a]),F); fl=np.degrees(np.arccos(np.clip(d[:,0]*g,-1,1))); th=np.arctan2(-d[:,1],d[:,2]); w=sst(fl,8,28)+1e-3; z=np.exp(1j*th)*w; k=max(3,min(31,n//6*2+1)); z=gl(np.stack([z.real,z.imag],1),k); th=np.arctan2(z[:,1],z[:,0]); th=np.unwrap(th); m=np.median(th); th=(th-m)+((m+np.pi)%(2*np.pi)-np.pi); th=np.clip(th,-1.9,1.9)*np.clip(np.hypot(z[:,0],z[:,1])*3,0,1); q[:,a]=qm(q[:,a],os_(0,th))
        # przedramie: kierunek z nagrania, pol skretu dloni
        A=q[:,a]; F0=qm(miedzy(rot(A,ex),F),A); R=qm(qi(F0),q[:,h]); t=np.radians(skret(R,[1,0,0])); t=np.unwrap(t); m=np.median(t); t=t-m+((m+np.pi)%(2*np.pi)-np.pi); t=np.clip(t,-2.1,2.1); q[:,f]=qm(F0,os_(0,.55*t))
        R=qm(qi(q[:,f]),q[:,h]); v=rot(R,ex); kt=np.degrees(np.arccos(np.clip(v[:,0]*g,-1,1))); sw=miedzy(np.broadcast_to(ex,v.shape),v); sw=pot(sw,np.minimum(1,48/np.maximum(kt,1))); q[:,h]=qm(qm(q[:,f],sw),os_(0,.45*t))
    return q
# ---- palce z prawdziwych ujec
def palce(q,poz): # poz {Left:[15,4],Right:[15,4]} albo z czasem
    for j,s in enumerate(('Left','Right')):
        p=poz[s]; p=np.broadcast_to(p,(len(q),15,4)); q[:,22+15*j:37+15*j]=qm(np.broadcast_to(q[:,I[s+'Hand']][:,None],p.shape),p)
    return q
def chwyt(clip,t,s,z=None): # wzgledne obroty palcow w chwili t; z=druga dlon -> lustro
    q=np.asarray(clip['q'],float); i=int(t*(len(q)-1)); j=0 if s=='Left' else 1; return qm(qi(q[i,I[s+'Hand']])[None],q[i,22+15*j:37+15*j])
LU=lambda p:p*np.array([1,-1,-1,1.]) # lustro L<->P
