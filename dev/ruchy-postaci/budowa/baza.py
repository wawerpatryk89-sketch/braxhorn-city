import sys; sys.path.insert(0,'/home/claude/brax/py')
import numpy as np,json,glob,os,gra,pickle,collections
K,WSP=gra.bxr(); WL=gra.wszystkie(); N='/home/claude/brax/npz/'
S=np.array([1,-1,-1,1])
def norm(q): return q/np.linalg.norm(q,axis=-1,keepdims=True)
def ang(a,b): return np.degrees(2*np.arccos(np.clip(np.abs((a*b).sum(-1)),0,1)))
def podpis(q,m=24):
    n=len(q); i=np.linspace(0,n-1,m).round().astype(int); return norm(q[i][:,:22])
clips=[]; # dict(id,nazwa,zrodlo,q,h,L,P,fps,T,n)
def qmul(a,b):
    ax,ay,az,aw=np.moveaxis(a,-1,0); bx,by,bz,bw=np.moveaxis(np.broadcast_to(b,a.shape),-1,0)
    return np.stack([ax*bw+aw*bx+ay*bz-az*by,ay*bw+aw*by+az*bx-ax*bz,az*bw+aw*bz+ax*by-ay*bx,aw*bw-ax*bx-ay*by-az*bz],-1)
def dlon(rg): # obrot dloni wokol jej osi: dlon wewnetrzna strona w dol = 0
    o={}
    for s,g in(('Left',1.),('Right',-1.)):
        p=rg['pos']; 
        if s+'HandIndex1' not in p or s+'HandPinky1' not in p or s+'HandMiddle1' not in p: o[s]=0.; continue
        a=np.array(p[s+'HandMiddle1'])-np.array(p[s+'Hand']); a/=np.linalg.norm(a); t=np.array([g,0,0]); v=np.cross(a,t); c=a@t
        V=np.array([[0,-v[2],v[1]],[v[2],0,-v[0]],[-v[1],v[0],0]]); R=np.eye(3)+V+V@V/(1+c); d=R@(np.array(p[s+'HandIndex1'])-np.array(p[s+'HandPinky1'])); o[s]=float(np.arctan2(-d[1],d[2])) # kat wokol +X od +Z
    return o
HJ={s:[j for j,k in enumerate(K) if k.startswith(s+'Hand')] for s in('Left','Right')}
def bezdloni(q,dl): # zapis dla pozy z dlonia w dol
    q=q.copy()
    for s in('Left','Right'):
        r=dl[s]
        if abs(r)<.02: continue
        # R = x * rest';  rest' = Rx(r)*kanon  =>  X = x * Rx(r)
        q[:,HJ[s]]=qmul(q[:,HJ[s]],np.array([np.sin(r/2),0,0,np.cos(r/2)],np.float32))
    return q
def raw(z,i,rg):
    q=bezdloni(norm(z[f'q{i}'].astype(np.float32)),dlon(rg)); b=rg['biodra']; r0=rg['pos']['Hips'];
    if b<.2*np.linalg.norm(np.array(rg['pos']['Head'])-rg['pos']['LeftFoot']): # poza wyjsciowa nie stoi na podlodze: licz od podeszwy
        p=rg['pos']; t=min(p['LeftToeBase'][1],p['RightToeBase'][1]); a=min(p['LeftFoot'][1],p['RightFoot'][1]); b=(r0[1]-t)*1.019; low=r0[1]-b; rg=dict(rg,stopa=a-low,palce=t-low); r0=[0,b,0]
    h=(z[f'h{i}']-np.array([r0[0],b,r0[2]]))/b; f=z[f'f{i}'].copy(); f[:,:,0]-=r0[0]; f[:,:,2]-=r0[2]
    dL=np.minimum(f[:,0,1]-rg['stopa'],f[:,1,1]-rg['palce'])/b; dP=np.minimum(f[:,2,1]-rg['stopa'],f[:,3,1]-rg['palce'])/b
    L=np.stack([f[:,0,0]/b,dL,f[:,0,2]/b],1); P=np.stack([f[:,2,0]/b,dP,f[:,2,2]/b],1); return q,h.astype(np.float32),L,P
byn=collections.defaultdict(list)
def znajdz(q,T,h,tol=(1.3,5.)):
    s=podpis(q); best=None
    for d in range(-3,4):
        for c in byn.get(round(T*10)+d,[]):
            if abs(c['T']-T)>.12+.01*T: continue
            e=ang(s,c['s']); m=e.mean(); 
            if m<tol[0] and np.percentile(e,99)<tol[1] and np.abs(h[[0,len(h)//2,-1]]-c['h'][[0,len(c['h'])//2,-1]]).max()<.12 and (best is None or m<best[0]): best=(m,c)
    return best
def dodaj(nazwa,zr,q,h,L,P,fps,T,**kw):
    c=dict(id=len(clips),nazwa=nazwa,zr=zr,q=q,h=h,L=L,P=P,fps=fps,T=T,n=len(q),s=podpis(q),tez=[],**kw); clips.append(c); byn[round(T*10)].append(c); return c
import re
def czysta(s): s=re.sub(r'_[0-9a-f]{16}$','',s); return s
PR=['PozycjaT','Chody5','gym','T','A','repo','bar']; dup=0
libf=sorted(glob.glob(N+'lib_*.npz'),key=lambda f:(PR.index(os.path.basename(f)[4:].split('__')[0]),f))
for f in libf:
    z=np.load(f); me=json.loads(str(z['meta'])); d,nm=os.path.basename(f)[4:-4].split('__',1)
    for i,k in enumerate(me['klipy']):
        if k['T']<.1: continue
        q,h,L,P=raw(z,i,me['rig']); n=czysta(nm)
        if d=='PozycjaT': n=re.sub(r'_(\d)$',r' (\1)',n).replace('_',' ')
        if d=='repo': n=n.split('__',1)[1]
        if d=='bar': n='Bar '+n+' '+k['nazwa']
        b=znajdz(q,k['T'],h)
        if b: dup+=1; b[1]['tez'].append(d+'/'+n); continue
        dodaj(n,{'PozycjaT':'T','T':'T','Chody5':'T','gym':'T','A':'A','repo':'gra www','bar':'bar'}[d],q,h,L,P,k['fps'],k['T'])
print('biblioteka',len(clips),'powtorek',dup)
own={}; nowe=0; DL={}
for f in sorted(glob.glob(N+'p_*.npz')):
    z=np.load(f); me=json.loads(str(z['meta'])); id_=me['id'][2:]; o={}; DL[id_]=dlon(me['rig'])
    for i,k in enumerate(me['klipy']):
        q,h,L,P=raw(z,i,me['rig']); b=znajdz(q,k['T'],h)
        if b: c=b[1]
        else: c=dodaj(k['nazwa'],'postac',q,h,L,P,k['fps'],k['T'],od=id_); nowe+=1
        o[k['nazwa']]=c['id']; c.setdefault('kto',[]).append(id_)
    own[id_]=o
print('wlasne nowe',nowe,'razem',len(clips))
# wspolna biblioteka gry
wsp={}
for n,x in WSP.items():
    q=norm(x['q'].astype(np.float32)*S); h=x['h']*np.array([-1,1,1]); T=len(q)/30; st=np.nan_to_num(x['st'],nan=0)
    L=np.stack([0*st,st,0*st],1); b=znajdz(q,T,h,(2.,7.)); c=dodaj(n,'wspolna',q,h.astype(np.float32),L,L.copy(),30.,T,petla=x['petla'],v=x['v'],st=x['st']); wsp[n]=dict(id=c['id'],z=b[1]['id'] if b else None)
pickle.dump(dict(clips=clips,own=own,wsp=wsp,K=K,DL=DL),open('/home/claude/brax/baza.pkl','wb'))
print('sekund razem',sum(c['T'] for c in clips),'klatek',sum(c['n'] for c in clips))
c=collections.Counter(own[p].get('Idle') for p in own if own[p]); print('Idle',[(clips[i]['nazwa'],n) for i,n in c.most_common(6) if i is not None]); c=collections.Counter(own[p].get('Walk') for p in own if own[p]); print('Walk',[(clips[i]['nazwa'],n) for i,n in c.most_common(12) if i is not None])
for s in('Talk','SeatedIdle','Run','SitDown','Wave','Point'):
    c=collections.Counter(own[p].get(s) for p in own if own[p]); print(s,[(clips[i]['nazwa'],n) for i,n in c.most_common(8) if i is not None])

print({p:(round(np.degrees(d['Left'])),round(np.degrees(d['Right']))) for p,d in DL.items()})
