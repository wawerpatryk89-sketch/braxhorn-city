"""BRAXHORN K6 dla salonu: przod +Z, metry, opony na y=0, czworo drzwi na BX_DoorPivot_*, klapa na BX_Klapa, kierownica na
BX_Kierownica (os Z wzdluz kolumny), miejsca znaczkow, mniej materialow (paleta) i lekki model z daleka (_lod1).
    python3 k6_salon.py Braxhorn_K6.glb KATALOG_WYJSCIA"""
import json,struct,sys,io,os,numpy as np,meshoptimizer as mo
from PIL import Image
import ctypes as ct, meshoptimizer.simplifier as mos
_w,_f=ct.POINTER(ct.c_uint),ct.POINTER(ct.c_float)
mos.lib.meshopt_simplifyWithAttributes.argtypes=[_w,_w,ct.c_size_t,_f,ct.c_size_t,ct.c_size_t,_f,ct.c_size_t,_f,ct.c_size_t,ct.POINTER(ct.c_ubyte),ct.c_size_t,ct.c_float,ct.c_uint,_f]; mos.lib.meshopt_simplifyWithAttributes.restype=ct.c_size_t
WE,WY=sys.argv[1],sys.argv[2]; PLIK='k6_bx10027'
d=open(WE,'rb').read(); n=struct.unpack_from('<I',d,12)[0]; J=json.loads(d[20:20+n]); B=d[28+n:]
DT={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}; NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
def acc(i):
    a=J['accessors'][i]; v=J['bufferViews'][a['bufferView']]; dt=np.dtype(DT[a['componentType']]); c=NC[a['type']]; o=v.get('byteOffset',0)+a.get('byteOffset',0); st=v.get('byteStride',c*dt.itemsize)
    return np.ndarray((a['count'],c),dt,B,o,(st,dt.itemsize)).copy()
def obraz(i):
    v=J['bufferViews'][J['images'][i]['bufferView']]; return B[v.get('byteOffset',0):v.get('byteOffset',0)+v['byteLength']]
MAT=J['materials']; MN=[m['name'] for m in MAT]
OBR=np.array([[0,0,1],[0,1,0],[-1,0,0]],float)                 # przod -X -> +Z, lewa strona +Z -> +X (w Unity -X)
def styczna(N):
    a=np.where(np.abs(N[:,:1])<.9,[[1.,0,0]],[[0,1.,0]]); t=np.cross(a,N); t/=np.maximum(1e-9,np.linalg.norm(t,axis=1,keepdims=True)); return np.hstack([t,np.ones((len(t),1))])
W={}
for nd in J['nodes']:
    t=np.array(nd.get('translation',[0,0,0]),float); L=[]
    for p in J['meshes'][nd['mesh']]['primitives']:
        A=p['attributes']; N=acc(A['NORMAL']).astype(float)@OBR.T
        T=acc(A['TANGENT']).astype(float) if 'TANGENT' in A else None
        T=np.hstack([T[:,:3]@OBR.T,T[:,3:]]) if T is not None else styczna(N)
        L.append(dict(m=MN[p['material']],v=(acc(A['POSITION']).astype(float)+t)@OBR.T,n=N,t=T,u=acc(A['TEXCOORD_0']).astype(float),f=acc(p['indices']).reshape(-1,3).astype(np.int64)))
    W[nd['name']]=dict(p=t@OBR.T,L=L)
V=np.vstack([l['v'] for w in W.values() for l in w['L']]); SR=(V[:,2].min()+V[:,2].max())/2; DOL=V[:,1].min()
for w in W.values():
    w['p']=w['p']-[0,DOL,SR]
    for l in w['L']: l['v']=l['v']-[0,DOL,SR]
print('dlugosc %.3f szer %.3f wys %.3f'%tuple(np.ptp(V,0)[[2,0,1]]),'srodek z',round(SR,4),'dol',round(DOL*1000,2),'mm')
NAZ={'Door_L':'BX_DoorPivot_FL','Door_R':'BX_DoorPivot_FR','RearDoor_L':'BX_DoorPivot_RL','RearDoor_R':'BX_DoorPivot_RR','Tailgate':'BX_Klapa','Steering':'BX_Kierownica'}
W={NAZ.get(k,k):v for k,v in W.items()}
# ---- promien przez model: miejsca znaczkow
def promien(ws,o,k):
    """najblizsze trafienie (punkt, material) z punktu o w kierunku k"""
    best=None
    for w in ws:
        for l in W[w]['L']:
            P=l['v'][l['f']]; e1=P[:,1]-P[:,0]; e2=P[:,2]-P[:,0]; h=np.cross(k,e2); a=(e1*h).sum(1); ok=np.abs(a)>1e-12; f=1/np.where(ok,a,1); s=o-P[:,0]; u=f*(s*h).sum(1); q=np.cross(s,e1); v=f*(q@k); t=f*(e2*q).sum(1)
            g=ok&(u>=0)&(v>=0)&(u+v<=1)&(t>1e-4)
            if g.any() and (best is None or t[g].min()<best[0]): best=(t[g].min(),l['m'])
    return (o+k*best[0],best[1]) if best else None
KOL=np.array([0,-.218,.976]); KOL/=np.linalg.norm(KOL)          # os kolumny: ku przodowi i w dol
hub=W['BX_Kierownica']['p']
zk=promien(['BX_Kierownica'],hub-KOL*.4,KOL)
szczyt=None
for y in np.arange(.98,1.12,.005):
    h=promien(['Shell'],np.array([0,y,5.]),np.array([0,0,-1.]))
    if h and (szczyt is None or h[0][2]>szczyt[0][2]+1e-4): szczyt=h
pas=[y for y in np.arange(.95,1.15,.002) if (lambda h:h and h[0][2]>szczyt[0][2]-.004)(promien(['Shell'],np.array([0,y,5.]),np.array([0,0,-1.])))]
zp=(np.array([0,np.mean(pas),szczyt[0][2]]),szczyt[1]); print('listwa grilla',round(min(pas),3),round(max(pas),3))
zt=promien(['BX_Klapa'],np.array([0,.97,-5.]),np.array([0,0,1.]))
print('znaczki: przod',np.round(zp[0],3),zp[1],'| tyl',np.round(zt[0],3),zt[1],'| kierownica',np.round(zk[0],3),zk[1])
# ---- materialy: paleta dla gladkich i swiecacych
def par(nm):
    m=MAT[MN.index(nm)]; pb=m.get('pbrMetallicRoughness',{}); es=m.get('extensions',{}).get('KHR_materials_emissive_strength',{}).get('emissiveStrength',1)
    return m,pb,np.array(pb.get('baseColorFactor',[1,1,1,1]),float),pb.get('metallicFactor',1),pb.get('roughnessFactor',1),np.array(m.get('emissiveFactor',[0,0,0]),float),es
OSOBNE={'Paint','Caliper'}
gladkie=[x for x in MN if 'baseColorTexture' not in par(x)[1] and par(x)[0].get('alphaMode','OPAQUE')=='OPAQUE' and x not in OSOBNE]
szkla=[x for x in MN if par(x)[0].get('alphaMode')=='BLEND']
swiec=[x for x in gladkie if par(x)[5].sum()>0]; zwykle=[x for x in gladkie if x not in swiec]
print('paleta',len(zwykle),'swiecace',[(x,par(x)[6]) for x in swiec],'szkla',szkla)
srgb=lambda c:np.where(c<=.0031308,c*12.92,1.055*np.power(np.maximum(c,1e-9),1/2.4)-.055); lin=lambda c:np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def srednia(i,liniowy): 
    a=np.asarray(Image.open(io.BytesIO(obraz(J['textures'][i]['source']))).convert('RGB'),float)/255; return (a if liniowy else lin(a)).reshape(-1,3).mean(0)
PX=32
def paleta(nazwy,pelna):
    """tekstury palety: kolor, szorstkosc/metal, swiecenie; i uv srodka kazdego pola"""
    kol=8; rz=int(np.ceil(len(nazwy)/kol)); rz=1<<int(np.ceil(np.log2(rz))); H,Wd=rz*PX,kol*PX
    C=np.zeros((H,Wd,3)); M=np.zeros((H,Wd,3)); M[...,0]=1; E=np.zeros((H,Wd,3)); uv={}; top=max([float((par(x)[5]*min(par(x)[6],3)).max()) for x in nazwy]+[1e-9])
    for i,x in enumerate(nazwy):
        m,pb,c,me,ro,em,es=par(x); c=c[:3]
        if pelna and 'baseColorTexture' in pb: c=c*srednia(pb['baseColorTexture']['index'],False)
        if pelna and 'metallicRoughnessTexture' in pb: a=srednia(pb['metallicRoughnessTexture']['index'],True); ro*=a[1]; me*=a[2]
        if pelna and 'emissiveTexture' in m: em=em*srednia(m['emissiveTexture']['index'],False)
        r,k=divmod(i,kol); sl=(slice(r*PX,(r+1)*PX),slice(k*PX,(k+1)*PX)); C[sl]=srgb(np.clip(c,0,1)); M[sl][...,1]=ro; M[sl][...,2]=me; E[sl]=srgb(np.clip(em*min(es,3)/top,0,1)); uv[x]=((k+.5)/kol,(r+.5)/rz)
    png=lambda a:(lambda b:(Image.fromarray(np.uint8(np.round(np.clip(a,0,1)*255))).save(b,'PNG',optimize=True),b.getvalue())[1])(io.BytesIO())
    return png(C),png(M),png(E),top,uv
# ---- uproszczenie siatki (blad w metrach); normalne i uv pilnowane
def zwarta(l,f):
    u,inv=np.unique(f,return_inverse=True); return dict(l,v=l['v'][u],n=l['n'][u],t=l['t'][u],u=l['u'][u],f=inv.reshape(-1,3))
def prosta(l,blad,cel=0.,uv=False,spaw=False):
    l=zwarta(l,l['f']); v=l['v'].astype(np.float32); f=l['f'].astype(np.uint32).ravel()
    if len(f)<90: return l
    if spaw:                                                    # z daleka: laczymy punkty po polozeniu, normalne liczymy na nowo
        _,a,inv=np.unique(np.round(l['v'],5),axis=0,return_index=True,return_inverse=True); f=np.asarray(a)[inv.ravel()[f]].astype(np.uint32)
    at=np.hstack([l['n']*1.,l['u']]).astype(np.float32); out=np.zeros(len(f),np.uint32)
    skala=float(np.ptp(v,0).max()); e=blad/skala; w=np.array([e/.15]*3+[e/.01 if uv else 0.]*2,np.float32)   # normalna do ~8 st., uv do .01
    wy=np.zeros(1,np.float32)
    if spaw: k=mo.simplify(out,f,v,len(f),len(v),12,int(len(f)*cel),blad/skala,8,wy)
    else: k=mo.simplify_with_attributes(out,f,v,at,w,target_index_count=int(len(f)*cel),target_error=blad/skala,options=0,result_error=wy)
    g=out[:k].reshape(-1,3).astype(np.int64)
    if not len(g): return None
    return ostre(l['v'],g,l['u']) if spaw else zwarta(l,g)
def ostre(v,f,u,kat=38):                                        # normalne z trojkatow, ostra krawedz od 38 st.
    P=v[f]; n=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]); pole=np.linalg.norm(n,axis=1); ok=pole>1e-12; f,n,pole=f[ok],n[ok],pole[ok]; n=n/pole[:,None]
    r=np.repeat(np.arange(len(f)),3); w=f.ravel(); o=np.argsort(w,kind='stable'); r,wo=r[o],w[o]; pocz=np.r_[0,np.flatnonzero(np.diff(wo))+1,len(wo)]; N=np.zeros((len(w),3)); c=np.cos(np.radians(kat))
    for a,b in zip(pocz[:-1],pocz[1:]):
        q=r[a:b]; M=(n[q]@n[q].T>c)*pole[q][None]; N[o[a:b]]=M@n[q]
    N/=np.maximum(1e-12,np.linalg.norm(N,axis=1,keepdims=True)); kl=np.hstack([w[:,None],np.round(N*200)]); _,i,inv=np.unique(kl,axis=0,return_index=True,return_inverse=True)
    return dict(v=v[w[i]],n=N[i],t=styczna(N[i]),u=u[w[i]],f=inv.reshape(-1,3))
def laczone(L):
    o=0; R={k:[] for k in 'vntuf'}
    for l in L: 
        for k in 'vntu': R[k].append(l[k])
        R['f'].append(l['f']+o); o+=len(l['v'])
    return {k:np.vstack(x) for k,x in R.items()}
# ---- zapis GLB: jeden bufor wierzcholkow na wezel, material = osobna siatka czesciowa
class Glb:
    def __init__(s): s.j=dict(asset=dict(version='2.0',generator='BRAXHORN k6_salon.py'),scene=0,scenes=[dict(nodes=[])],nodes=[],meshes=[],accessors=[],bufferViews=[],materials=[],textures=[],images=[],samplers=[dict(magFilter=9729,minFilter=9987,wrapS=10497,wrapT=10497)]); s.b=bytearray(); s.tex={}
    def wid(s,b,t=None):
        while len(s.b)%4: s.b+=b'\0'
        v=dict(buffer=0,byteOffset=len(s.b),byteLength=len(b)); 
        if t: v['target']=t
        s.b+=b; s.j['bufferViews'].append(v); return len(s.j['bufferViews'])-1
    def ak(s,a,typ,t,mm=False):
        u=a.dtype==np.uint32; x=dict(bufferView=s.wid(a.tobytes(),t),componentType=5125 if u else 5123 if a.dtype==np.uint16 else 5126,count=a.size if typ=='SCALAR' else len(a),type=typ)
        if mm: x['min']=[float(q) for q in a.min(0)]; x['max']=[float(q) for q in a.max(0)]
        s.j['accessors'].append(x); return len(s.j['accessors'])-1
    def te(s,klucz,dane):
        if klucz not in s.tex:
            s.j['images'].append(dict(name=klucz,mimeType='image/png',bufferView=s.wid(dane))); s.j['textures'].append(dict(sampler=0,source=len(s.j['images'])-1,name=klucz)); s.tex[klucz]=len(s.j['textures'])-1
        return s.tex[klucz]
    def ma(s,m):
        s.j['materials'].append(m); return len(s.j['materials'])-1
    def wezel(s,nazwa,poz,q=None,siatka=None,rodzic=None):
        x=dict(name=nazwa,translation=[float(a) for a in poz]); 
        if q is not None: x['rotation']=[float(a) for a in q]
        if siatka is not None: x['mesh']=siatka
        s.j['nodes'].append(x); i=len(s.j['nodes'])-1
        if rodzic is None: s.j['scenes'][0]['nodes'].append(i)
        else: s.j['nodes'][rodzic].setdefault('children',[]).append(i)
        return i
    def zapisz(s,f):
        ext=sorted({e for m in s.j['materials'] for e in m.get('extensions',{})}); 
        if ext: s.j['extensionsUsed']=ext
        while len(s.b)%4: s.b+=b'\0'
        s.j['buffers']=[dict(byteLength=len(s.b))]; t=json.dumps(s.j,separators=(',',':'),ensure_ascii=False).encode(); t+=b' '*(-len(t)%4)
        open(f,'wb').write(struct.pack('<4sII',b'glTF',2,20+len(t)+8+len(s.b))+struct.pack('<II',len(t),0x4E4F534A)+t+struct.pack('<II',len(s.b),0x004E4942)+bytes(s.b))
a=np.arctan2(.218,.976)/2; QK=(np.sin(a),0,0,np.cos(a)); ca,sa=np.cos(2*a),np.sin(2*a); RK=np.array([[1,0,0],[0,ca,-sa],[0,sa,ca]])
assert np.allclose(RK@[0,0,1],[0,-sa,ca]) and np.allclose(RK@[0,0,1],KOL,atol=1e-3)
def skopiuj_mat(g,nm):
    m=json.loads(json.dumps(par(nm)[0])); pb=m.get('pbrMetallicRoughness',{})
    def t(x): 
        if x: i=J['textures'][x['index']]['source']; x['index']=g.te(J['images'][i]['name'],obraz(i))
    t(pb.get('baseColorTexture')); t(pb.get('metallicRoughnessTexture')); t(m.get('normalTexture')); t(m.get('emissiveTexture')); return m
def buduj(plik,daleko):
    g=Glb(); idx={}; 
    if daleko: nz=[x for x in MN if x not in szkla]; P=[('K6 z daleka',nz,True)]
    else: P=[('K6 paleta',zwykle,False),('K6 swiatla',swiec,False)]
    pal={}
    for naz,lista,pelna in P:
        C,M,E,top,uv=paleta(lista,pelna); m=dict(name=naz,doubleSided=True,pbrMetallicRoughness=dict(baseColorTexture=dict(index=g.te(naz+' kolor',C)),metallicRoughnessTexture=dict(index=g.te(naz+' ARM',M)),metallicFactor=1,roughnessFactor=1))
        if top>1e-6:
            m['emissiveTexture']=dict(index=g.te(naz+' blask',E)); m['emissiveFactor']=[min(1.,top)]*3
            if top>1: m['emissiveFactor']=[1.]*3; m['extensions']={'KHR_materials_emissive_strength':dict(emissiveStrength=top)}
        k=g.ma(m)
        for x in lista: pal[x]=(k,uv[x])
    raz={}; tri=0; rys=0; kolej=['Shell','Cabin','BX_DoorPivot_FL','BX_DoorPivot_FR','BX_DoorPivot_RL','BX_DoorPivot_RR','BX_Klapa','Wheel_FL','Wheel_FR','Wheel_RL','Wheel_RR','Brake_FL','Brake_FR','Brake_RL','Brake_RR','BX_Kierownica']
    assert set(kolej)==set(W)
    for w in kolej:
        gr={}
        for l in W[w]['L']:
            kolo=w.startswith('Wheel'); x=l['m']
            if daleko and x=='Mesh':                                # kratka grilla z daleka: same przednie scianki
                P=l['v'][l['f']]; n=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]); f=l['f'][n[:,2]>.5*np.linalg.norm(n,axis=1)]; q=prosta(dict(l,f=f),.003,spaw=True)
            elif daleko: q=prosta(l,(.01 if x=='Rubber' else .0015 if x=='Tread' else .003 if x=='Forged' else .006) if kolo else .03 if w in('Cabin','BX_Kierownica') else .012 if x in('Trim','Black') else .006,spaw=True)
            else: q=prosta(l,.00012 if kolo or x=='Paint' else .0003,uv=x not in pal)
            if q is None or not len(q['f']): continue
            if x in pal: k,uv=pal[x]; q['u']=np.tile(uv,(len(q['v']),1)).astype(float)
            else:
                x={'Tread':'Rubber'}.get(x,x)
                if x not in idx: idx[x]=g.ma(skopiuj_mat(g,x))
                k=idx[x]
            gr.setdefault(k,[]).append(q)
        o=0; X={k:[] for k in 'vntu'}; pr=[]
        for k in sorted(gr):
            z=laczone(gr[k]); pr.append((k,z['f']+o)); o+=len(z['v']); [X[c].append(z[c]) for c in 'vntu']
        v=np.vstack(X['v'])-W[w]['p']; N=np.vstack(X['n']); T=np.vstack(X['t'])
        if w=='BX_Kierownica': v=v@RK; N=N@RK; T=np.hstack([T[:,:3]@RK,T[:,3:]])
        N=N/np.maximum(1e-9,np.linalg.norm(N,axis=1,keepdims=True)); v=v.astype('<f4')
        # kolejnosc pod karte graficzna
        at=dict(POSITION=g.ak(v,'VEC3',34962,True),NORMAL=g.ak(N.astype('<f4'),'VEC3',34962),TANGENT=g.ak(T.astype('<f4'),'VEC4',34962),TEXCOORD_0=g.ak(np.vstack(X['u']).astype('<f4'),'VEC2',34962))
        prim=[]
        for k,f in pr:
            tri+=len(f); rys+=1; f=f.ravel(); f=f.astype(np.uint16 if len(v)<65535 else np.uint32); prim.append(dict(attributes=at,indices=g.ak(f,'SCALAR',34963),material=k,mode=4))
        g.j['meshes'].append(dict(name=w,primitives=prim)); i=g.wezel(w,W[w]['p'],QK if w=='BX_Kierownica' else None,len(g.j['meshes'])-1); raz[w]=sum(len(f) for _,f in pr)
        if not daleko:
            for naz,(p,_),nn in ((('Przod',zp,np.array([0,0,1.])),) if w=='Shell' else (('Tyl',zt,np.array([0,0,-1.])),) if w=='BX_Klapa' else (('Kierownica',zk,-KOL),) if w=='BX_Kierownica' else ()):
                lo=p-W[w]['p']; 
                if w=='BX_Kierownica': lo=lo@RK; nn=nn@RK
                z=g.wezel('BX_Znaczek_'+naz,lo,None,None,i); g.wezel('BX_Znaczek_'+naz+'_N',nn*.1,None,None,z)
    g.zapisz(plik); print(os.path.basename(plik),'tri',tri,'rysowan',rys,'materialow',len(g.j['materials']),'MB %.1f'%(os.path.getsize(plik)/1e6),raz)
os.makedirs(WY,exist_ok=True); buduj(f'{WY}/{PLIK}.glb',False); buduj(f'{WY}/{PLIK}_lod1.glb',True)
