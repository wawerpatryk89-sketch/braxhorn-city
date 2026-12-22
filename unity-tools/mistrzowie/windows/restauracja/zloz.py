# geo.npz + swiatlo -> Restauracja.glb (siatki po strefach i materiałach, światło w kolorze wierzchołków), palety
import numpy as np,json,struct,subprocess,sys,time,re; from PIL import Image
W='/home/claude/win/restauracja/'; G=W+'gra/'; T0=time.time(); PR=int(sys.argv[1]) if len(sys.argv)>1 else 48
D=dict(np.load(G+'geo.npz')); MA=json.load(open(G+'maty.json')); K=json.load(open(G+'kafle.json')); R=json.load(open(G+'materialy.json')); iM={n:i for i,n in enumerate(MA)}
P,N,U,M,J,A,KC,C=D['P'],D['N'],D['U'],D['M'].astype(int),D['J'],D['A'],D['K'],D['C']
SW={n for n in R if R[n]['typ']=='swiatlo' and n!='płomień'}; SZYBA={'szkło','szkło balustrady'}; KRY={'kryształ','woda szkl','lód szkło'}
BUT={'wine_bottles_01_glass_green':(.012,.030,.010),'wine_bottles_01_glass_orange':(.16,.050,.008),'wine_bottles_01_glass_yellow':(.60,.40,.12),'wine_bottles_01_glass_clear':(.42,.070,.040)}
STAL={'wino czerwone':(.10,.004,.008),'wino białe':(.80,.62,.22),'szkło mleczne':(.80,.70,.56),'bursztyn szkło':(.75,.24,.035)}
ZM={'stek','szparag','bazylia','mikrozioła','łosoś','makaron','sos pomidorowy','palma pień','palma liść'}
# ---- materiał gry ----
def mg(n):
    if n in SZYBA: return 'szyba'
    if n in KRY: return 'krysztal'
    if n=='płomień': return 'plomien'
    if n=='onyks': return 'onyks'
    if n in K: return K[n]['plik']
    if n in BUT or n in STAL or n in SW: return 'paleta'
    if R[n]['typ']=='obraz': return re.sub(r'[^a-z0-9]+','_',n.lower()).strip('_')
    return 'paleta'
# ---- paleta: wiersz na materiał; kolor / (1, szorstkość, metal) / świecenie ----
wier={}; PK=np.zeros((256,256,3),np.float32); PM=np.zeros_like(PK); PE=np.zeros_like(PK); EMAX=3.
sr=lambda a:np.where(a<=.0031308,a*12.92,1.055*np.clip(a,0,1)**(1/2.4)-.055); gd={}
for n in MA:
    if mg(n)!='paleta': continue
    w=len(wier); wier[n]=w; assert w<64; r=slice(w*4,w*4+4); d=R[n]; k=np.array(BUT.get(n) or STAL.get(n) or d.get('kolor',(0,0,0)),float); sz,me=d.get('szorst',.12),d.get('metal',0.)
    if n in BUT: sz,me=.10,0
    if n in STAL: sz=.08 if n!='szkło mleczne' else .2; me=0
    if d.get('coat',0)>.2 and n not in BUT: sz=sz*(1-.55*min(d['coat'],1))
    if n in SW: PK[r]=.02; PM[r]=(1,.6,0); PE[r]=np.clip(k*np.clip(d['kamera']*.30,.9,2.8),0,EMAX)/EMAX; continue
    if n in ZM:
        w_=M==iM[n]; q=KC[w_].reshape(-1,3); mu=q.mean(0); ev,evec=np.linalg.eigh(np.cov((q-mu).T)); ax=evec[:,-1]; t=(q-mu)@ax; lo,hi=np.percentile(t,1),np.percentile(t,99); gd[n]=(mu,ax,lo,max(hi-lo,1e-5)); PK[r]=np.clip(mu+ax*(lo+np.linspace(0,1,256)[:,None]*(hi-lo)),0,1)[None]
    else: PK[r]=k
    PM[r]=(1,sz,me)
    if n=='bursztyn szkło': PE[r]=np.array((1.,.30,.03))*.55/EMAX
    if n=='szkło mleczne': PE[r]=np.array((1.,.72,.42))*.35/EMAX
    if n=='świeca': PE[r]=np.array((1.,.50,.16))*.35/EMAX
for a,f in((sr(PK),'paleta_k'),(PM,'paleta_m'),(sr(PE),'paleta_e')): Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8)).save(G+'tex/'+f+'.png')
for n,w in wier.items():
    q=M==iM[n]
    if n in gd: mu,ax,lo,s=gd[n]; U[q,:,0]=np.clip(((KC[q]-mu)@ax-lo)/s,0,1)*(254/256)+1/256
    else: U[q,:,0]=.5
    U[q,:,1]=1-(w*4+2)/256
print('paleta',len(wier),'materiałów')
# ---- gęstsza siatka tam, gdzie pada światło (podłogi, ściany, sufit) ----
PLA=np.zeros(len(M),bool)|(C==0)|(C==1); G_=dict(P=P,N=N,U=U,M=M,J=J,A=A,C=C)
def dziel(g,maks):
    for it in range(9):
        P=g['P']; e=np.stack([np.linalg.norm(P[:,(i+1)%3]-P[:,i],axis=1) for i in range(3)],1); q=P.mean(1); L=np.where(np.isin(g['C'],[0,1]),maks,9.)
        cr=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1); L=np.where(cr/np.maximum(e.max(1),1e-6)<.16,np.maximum(L,1.6),L)
        zew=(q[:,2]>9.8)|(g['M']==iM['dach'])|(q[:,0]<-25.5)|(q[:,0]>25.5); L=np.where(zew,np.maximum(L,1.6),L); L=np.where(np.isin(g['M'],[iM[n] for n in SZYBA]),9.,L)
        w=e.max(1)>L
        if not w.any(): break
        # dzielenie najdłuższej krawędzi na pół; sąsiad w tej samej płaszczyźnie: drobne „T” bez widocznych szczelin
        k=e[w].argmax(1); r=np.arange(w.sum()); a,b,c=k,(k+1)%3,(k+2)%3; n={}
        for x in g:
            v=g[x][w]
            if v.ndim==1: n[x]=np.concatenate([g[x][~w],v,v]); continue
            va,vb,vc=v[r,a],v[r,b],v[r,c]; vm=(va+vb)*.5
            if x=='N': vm=vm/np.maximum(np.linalg.norm(vm,axis=1,keepdims=True),1e-9)
            n[x]=np.concatenate([g[x][~w],np.stack([va,vm,vc],1),np.stack([vm,vb,vc],1)])
        g=n
    return g
G_=dziel(G_,.34); P,N,U,M,J,A,C=(G_[k] for k in 'PNUMJAC'); print('po zagęszczeniu',len(M),round(time.time()-T0))
# ---- wspólne wierzchołki ----
nt=len(M); mgn=[mg(n) for n in MA]; GM=sorted(set(mgn)); gi=np.array([GM.index(x) for x in mgn])[M]
q=P.mean(1); sx=np.clip(((q[:,0]+26.5)/13.25).astype(int),0,3); sy=np.where(q[:,1]<-9,0,np.where(q[:,1]<3.6,1,2)); strefa=sx*3+sy
gr=(C.astype(np.int64)*100+gi)*100+strefa
klucz=np.concatenate([np.round(P.reshape(-1,3)*4000),np.round(N.reshape(-1,3)*60),np.round(U.reshape(-1,2)*4096),np.repeat(gr,3)[:,None],np.round(J.repeat(3)*50)[:,None]],1).astype(np.int32)
h=np.ascontiguousarray(klucz).view([('',klucz.dtype)]*klucz.shape[1]).ravel(); _,fi,inv=np.unique(h,return_index=True,return_inverse=True); inv=inv.reshape(-1,3)
VP,VN,VU,VJ,VA=P.reshape(-1,3)[fi],N.reshape(-1,3)[fi],U.reshape(-1,2)[fi],J.repeat(3)[fi],A.reshape(-1)[fi]; print('wierzchołki',len(VP),round(time.time()-T0))
# ---- światło ----
MT=np.zeros((len(MA),8),np.float32)
for i,n in enumerate(MA):
    d=K.get(n) or R[n]; k=np.array(BUT.get(n) or STAL.get(n) or d.get('kolor') or (0,0,0),float)
    if d.get('metal',0)>.5: k=k*.6
    MT[i,:3]=np.clip(k,0,.9); MT[i,6]=0 if n in SZYBA|KRY|SW|{'płomień','szkło mleczne'} else 1
    if n in SW and n!='żar': MT[i,3:6]=np.array(d['kolor'])*d['moc']
    if n=='onyks': MT[i,3:6]=np.array(d['swiat'])*d['moc']
# świecące taśmy mają być widoczne dla promieni odbić: osobno od cieni lamp
MT[:,6]=np.where(np.isin(np.arange(len(MA)),[iM[n] for n in SW]),1,MT[:,6])
LA=np.loadtxt(G+'lampy.txt').astype(np.float32)
import glob
LU=[json.load(open(f)) for f in sorted(glob.glob(G+'zaloga_*.json'))]; KIE=np.array([(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)],np.float32)
pr=[(I['miejsce'][0]+(0 if I['kto']!='kelnerka' else dx),I['miejsce'][1],I['miejsce'][2]+h) for I in LU for dx,h in((0,.95),(0,1.6))]; PP=np.repeat(np.array(pr,np.float32),6,0); PN=np.tile(KIE,(len(pr),1)); NV0=len(VP); VP=np.concatenate([VP,PP]); VN=np.concatenate([VN,PN])
with open(G+'we.bin','wb') as f: np.array([len(VP),nt,len(LA),len(MA)],np.int32).tofile(f); VP.astype(np.float32).tofile(f); VN.astype(np.float32).tofile(f); inv.astype(np.int32).tofile(f); M.astype(np.int32).tofile(f); MT.tofile(f); LA.tofile(f)
(subprocess.run([W+'tools/swiatlo',G+'we.bin',G+'wy.bin',str(PR)],check=True) if PR else None); b=np.fromfile(G+'wy.bin',np.float32); nv=len(VP); E=b[:3*nv].reshape(-1,3); SKY=b[3*nv:4*nv]; print('światło',round(time.time()-T0),'s, E procentyle',np.percentile(E.max(1),[10,50,90,99,99.9]).round(2))
kos=E[NV0:].reshape(len(LU),2,6,3); nb=SKY[NV0:].reshape(len(LU),2,6); json.dump({I['kto']:dict(lampy=kos[i].mean(0).round(4).tolist(),niebo=nb[i].mean(0).round(3).tolist()) for i,I in enumerate(LU)},open(G+'kostki.json','w'),ensure_ascii=False); print({I['kto']:kos[i].mean((0,1)).round(2).tolist() for i,I in enumerate(LU)})
VP,VN,E,SKY=VP[:NV0],VN[:NV0],E[:NV0],SKY[:NV0]; nv=NV0
np.savez(G+'swiatlo.npz',E=E,SKY=SKY)
# wygładzenie: światło nie może zależeć od tego, że narożnik cegły wpada w fugę
from scipy.spatial import cKDTree
VM=np.zeros(nv,int); VM[inv.ravel()]=M.repeat(3); VC=np.zeros(nv,int); VC[inv.ravel()]=C.repeat(3); du=np.isin(VC,[0,1,4,5])&~np.isin(VM,[iM[n] for n in SW|{'płomień','onyks'}])
def gladz(w,k,r,gora):
    ii=np.flatnonzero(w); 
    if not len(ii): return
    X=np.concatenate([VP[ii],VN[ii]*.6],1); t=cKDTree(X); 
    for a in range(0,len(ii),200000):
        j=ii[a:a+200000]; d,n=t.query(X[a:a+200000],k=k,distance_upper_bound=r,workers=2); zle=~np.isfinite(d); n=np.where(zle,0,n); e=E[ii[n]]; lu=np.where(zle,-1,e.max(2)); 
        if gora: g=np.sort(lu,axis=1); ile=(~zle).sum(1); med=g[np.arange(len(g)),k-1-(ile*.6).astype(int).clip(0,k-1)]; wa=(~zle)&(lu>=med[:,None]-1e-9)
        else: wa=~zle
        wa=wa*np.exp(-(np.where(zle,0,d)/r*1.6)**2); N2[j]=(e*wa[:,:,None]).sum(1)/np.maximum(wa.sum(1),1e-9)[:,None]
sc=du&(np.abs(VN[:,2])<.7); po=du&~sc; N2=E.copy(); gladz(sc,28,.55,True); gladz(po,10,.32,False); E=N2; print('wygładzone',int(sc.sum()),int(po.sum()),round(time.time()-T0),'s')
# ---- styczne dla materiałów z mapą wypukłości ----
import os
MAN=[os.path.exists(G+'tex/'+x+'_n.jpg') for x in GM]; T1=np.zeros((nv,3)); B1=np.zeros((nv,3)); tm=np.array(MAN)[gi]; ti=inv[tm]
def g3(a): return np.stack([a[...,0],a[...,2],-a[...,1]],-1)
Pg=g3(VP); Ng=g3(VN); p0,p1,p2_=Pg[ti[:,0]],Pg[ti[:,1]],Pg[ti[:,2]]; e1,e2=p1-p0,p2_-p0; d1,d2=VU[ti[:,1]]-VU[ti[:,0]],VU[ti[:,2]]-VU[ti[:,0]]; de=d1[:,0]*d2[:,1]-d2[:,0]*d1[:,1]; r=1/np.where(np.abs(de)<1e-12,1e-12,de)
tt=(e1*d2[:,1:2]-e2*d1[:,1:2])*r[:,None]; bb=(e2*d1[:,0:1]-e1*d2[:,0:1])*r[:,None]; tt/=np.maximum(np.linalg.norm(tt,axis=1,keepdims=True),1e-9); bb/=np.maximum(np.linalg.norm(bb,axis=1,keepdims=True),1e-9)
for k in range(3): np.add.at(T1,ti[:,k],tt); np.add.at(B1,ti[:,k],bb)
T1-=Ng*(T1*Ng).sum(1,keepdims=True); l=np.linalg.norm(T1,axis=1,keepdims=True); alt=np.cross(Ng,np.where(np.abs(Ng[:,1:2])<.9,[[0,1,0]],[[1,0,0]])); T1=np.where(l>1e-6,T1/np.maximum(l,1e-9),alt/np.maximum(np.linalg.norm(alt,axis=1,keepdims=True),1e-9)); TW=np.where((np.cross(Ng,T1)*B1).sum(1)<0,-1.,1.); TAN=np.concatenate([T1,TW[:,None]],1).astype(np.float32)
# ---- GLB ----
EM=60.; kol=np.concatenate([np.sqrt(np.clip(E*VJ[:,None]/EM,0,1)),np.clip(SKY,0,1)[:,None]],1); kol[:,3]=np.where(np.isin(np.zeros(nv,int),[1]),0,kol[:,3])
pl=GM.index('plomien'); vpl=np.zeros(nv,bool); vpl[inv[gi==pl].ravel()]=True; kol[vpl]=np.stack([VA[vpl]]*4,1)
KOL=(np.clip(kol,0,1)*65535+.5).astype(np.uint16)
js=dict(asset=dict(version='2.0',generator='BRAXHORN restauracja'),scene=0,scenes=[dict(nodes=[0])],nodes=[dict(name='Restauracja',children=[])],meshes=[],materials=[dict(name=x,pbrMetallicRoughness={}) for x in GM],accessors=[],bufferViews=[],buffers=[]); bn=bytearray()
def bv(a,t):
    while len(bn)%4: bn.append(0)
    js['bufferViews'].append(dict(buffer=0,byteOffset=len(bn),byteLength=a.nbytes,target=t)); bn.extend(a.tobytes()); return len(js['bufferViews'])-1
def ac(a,ct,ty,t,**k): js['accessors'].append(dict(bufferView=bv(a,t),componentType=ct,count=len(a),type=ty,**k)); return len(js['accessors'])-1
KL=['Bryla','Meble','Drobne','Zielen','DrzwiL','DrzwiP']; o=np.argsort(gr,kind='stable'); gs=gr[o]; gran=np.r_[0,np.flatnonzero(np.diff(gs))+1,len(gs)]; st={}
for a,b_ in zip(gran[:-1],gran[1:]):
    g=int(gs[a]); kl,mm,sf=g//10000,(g//100)%100,g%100; t=inv[o[a:b_]]; uq,ii=np.unique(t,return_inverse=True); p=VP[uq]; n=VN[uq]
    # Blender (x,y,z w górę) -> glTF (x,z,-y)
    p2=np.stack([p[:,0],p[:,2],-p[:,1]],1).astype(np.float32); n2=np.stack([n[:,0],n[:,2],-n[:,1]],1).astype(np.float32); u2=VU[uq].astype(np.float32).copy(); 
    # Unity i glTF: v od góry
    u2[:,1]=1-u2[:,1]; ii=ii.reshape(-1).astype(np.uint32)
    at=dict(POSITION=ac(p2,5126,'VEC3',34962,min=p2.min(0).tolist(),max=p2.max(0).tolist()),NORMAL=ac(n2,5126,'VEC3',34962),TEXCOORD_0=ac(u2,5126,'VEC2',34962),COLOR_0=ac(KOL[uq],5123,'VEC4',34962,normalized=True))
    if MAN[mm]: at['TANGENT']=ac(TAN[uq],5126,'VEC4',34962)
    nz=f'{KL[kl]}_{sf:02d}_{GM[mm]}'; js['meshes'].append(dict(name=nz,primitives=[dict(attributes=at,indices=ac(ii,5125,'SCALAR',34963),material=mm)])); js['nodes'].append(dict(name=nz,mesh=len(js['meshes'])-1)); js['nodes'][0]['children'].append(len(js['nodes'])-1); st[KL[kl]]=st.get(KL[kl],0)+len(ii)//3
while len(bn)%4: bn.append(0)
js['buffers']=[dict(byteLength=len(bn))]; j=json.dumps(js,separators=(',',':'),ensure_ascii=False).encode(); j+=b' '*(-len(j)%4)
open(G+'Restauracja.glb','wb').write(struct.pack('<III',0x46546C67,2,28+len(j)+len(bn))+struct.pack('<II',len(j),0x4E4F534A)+j+struct.pack('<II',len(bn),0x004E4942)+bytes(bn))
json.dump(dict(materialy=GM,emaks=EM,swiecenie=EMAX,kafle={d['plik']:dict(szorst=d['szorst'],coat=d['coat'],sheen=d['sheen']) for d in K.values()},szorst={mg(n):R[n].get('szorst',.5) for n in R if mg(n) not in('paleta',)}),open(G+'opis.json','w'),ensure_ascii=False,indent=1)
print('siatek',len(js['meshes']),'trójkątów',st,'MB',len(bn)/1e6,round(time.time()-T0),'s')
