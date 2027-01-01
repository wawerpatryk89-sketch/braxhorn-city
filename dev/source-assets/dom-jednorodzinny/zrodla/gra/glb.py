"""Zapis GLB: siatki, LOD, materiały, kolizje, światła, punkty i klipy ruchu."""
import numpy as np,json,pickle,struct,glob,os,math,io
from PIL import Image
from scipy.spatial import ConvexHull
Image.MAX_IMAGE_PIXELS=None
G='/home/claude/game'; D='/home/claude/dom'; T=f'{G}/tex'
S=pickle.load(open(f'{G}/scene.pkl','rb')); MT=json.load(open(f'{G}/mats.json')); PBR,PL=MT['pbr'],MT['plain']; W=json.load(open(f'{G}/walls.json')); INFO=json.load(open(f'{G}/objs.json'))
J=dict(asset=dict(version='2.0',generator='Braxhorn dom_jednorodzinny export'),extensionsUsed=[],scene=0,scenes=[dict(name='Dom_Jednorodzinny',nodes=[0])],nodes=[],meshes=[],materials=[],textures=[],images=[],samplers=[dict(magFilter=9729,minFilter=9987,wrapS=10497,wrapT=10497)],accessors=[],bufferViews=[],animations=[])
BIN=bytearray()
def bv(b,target=None):
    while len(BIN)%4: BIN.append(0)
    v=dict(buffer=0,byteOffset=len(BIN),byteLength=len(b)); BIN.extend(b)
    if target: v['target']=target
    J['bufferViews'].append(v); return len(J['bufferViews'])-1
def acc(a,typ,ct,target=None,mm=False):
    d=dict(bufferView=bv(a.tobytes(),target),componentType=ct,count=len(a),type=typ)
    if mm: d['min']=[float(x) for x in np.atleast_1d(a.min(0))]; d['max']=[float(x) for x in np.atleast_1d(a.max(0))]
    J['accessors'].append(d); return len(J['accessors'])-1
def use(e):
    if e not in J['extensionsUsed']: J['extensionsUsed'].append(e)
IM={}
BIG=('modern_arm_chair_01','mid_century_lounge_chair','modern_wooden_cabinet','covered_car'); MID=('coffee_table','pachira','calathea','anthurium','wooden_display_shelves','steel_frame','outdoor_table','searsia','pine_','fir_','ladder','metal_tool','modern_ceiling','desk_lamp')
def shrink(path):
    # meble duże 4K, średnie 2K, drobiazgi 1K; mapa połysku o połowę mniejsza
    b=open(path,'rb').read()
    if '/models/' not in path: return b
    n=os.path.basename(path); arm='_arm' in n or '_rough' in n or '_metal' in n; m=(4096 if n.startswith(BIG) else 2048 if n.startswith(MID) else 1024)//(2 if arm else 1); im=Image.open(io.BytesIO(b))
    if max(im.size)<=m: return b
    o=io.BytesIO(); im.convert('RGB').resize((m,m),Image.LANCZOS).save(o,'JPEG',quality=88,optimize=True,subsampling=0 if '_nor' in n else 2); return o.getvalue()
def tex(path):
    if path not in IM:
        b=shrink(path); J['images'].append(dict(name=os.path.splitext(os.path.basename(path))[0],mimeType='image/png' if path.endswith('png') else 'image/jpeg',bufferView=bv(b))); J['textures'].append(dict(sampler=0,source=len(J['images'])-1)); IM[path]=len(J['textures'])-1
    return dict(index=IM[path])
# materiały gotowych modeli
EXT={}
for f in glob.glob(f'{D}/models/*/*.gltf'):
    j=json.load(open(f)); d=os.path.dirname(f)
    for m in j['materials']:
        def tp(t): return os.path.join(d,j['images'][j['textures'][t['index']]['source']]['uri']) if t else None
        p=m.get('pbrMetallicRoughness',{}); EXT.setdefault(m['name'],dict(base=tp(p.get('baseColorTexture')),mr=tp(p.get('metallicRoughnessTexture')),nor=tp(m.get('normalTexture')),nors=m.get('normalTexture',{}).get('scale',1),fac=p.get('baseColorFactor',[1,1,1,1]),met=p.get('metallicFactor',1),rou=p.get('roughnessFactor',1),alpha=m.get('alphaMode','OPAQUE'),cut=m.get('alphaCutoff',.5),emi=m.get('emissiveFactor'),ds=m.get('doubleSided',False),ext=m.get('extensions',{})))
MANUAL={f'ks_{i}':dict(col=c,rough=.6) for i,c in enumerate([(.62,.58,.50),(.10,.13,.17),(.36,.13,.07),(.16,.20,.14),(.72,.70,.66),(.04,.04,.045),(.48,.33,.14),(.20,.27,.33)])}
MANUAL.update(lustro=dict(col=(.92,.92,.92),rough=.02,metal=1),trawa_ozd=dict(col=(.20,.235,.08),rough=.5),kula_sw=dict(col=(.9,.9,.88),rough=.3,emit=(1,.85,.66),estr=1.6),mieta=dict(col=(.50,.62,.56),rough=.6),berb_mat=dict(col=(.45,.10,.06),rough=.5),ogien=dict(col=(0,0,0),rough=1,emit=(1,.33,.06),estr=6),brak=dict(col=(.5,.5,.5),rough=.6))
BL=dict(szyba=(.78,.86,.84,.17,.02),szklo=(.88,.93,.93,.12,.02),szklo_przydymione=(.05,.05,.055,.72,.03),woda_tafla=(.50,.68,.68,.38,.02),firana=(.90,.89,.87,.50,.9),KOLIZJA=(.1,.9,.2,.25,1))
CARD=dict(karta_tuja='Tuja',karta_bukszpan='Bukszpan',karta_berberys='Berberys',karta_lisc='Lisc',karta_trawa='Trawa',karta_siatka='Siatka')
DS={'firana','zaslona','len','len_bialy','len_szary','len_oliwka','len_rdza','len_granat','len_blekit','tkanina_grafit','tkanina_krem','trawa_ozd','szyba','szklo','szklo_przydymione','woda_tafla','abazur','kula_sw','len','porcelana','czarny','grafit','rynna','farba','podbitka','ogien','teddy'}
MI={}; USIZE={}; TEXD={}
def material(n):
    if n in MI: return MI[n]
    b,_,v=n.rpartition('#'); k=b if b else n; d=dict(name=k+(f'_{int(v)+1}' if b else ''),pbrMetallicRoughness=dict(metallicFactor=0.0,roughnessFactor=1.0)); p=d['pbrMetallicRoughness']; USIZE[n]=None
    if k in PBR and k!='trawnik':
        q=PBR[k]; f=q['var'][int(v)] if b else q['fac']; p['baseColorFactor']=[round(x,4) for x in f]+[1.0]; p['baseColorTexture']=tex(f"{T}/{q['base']}.jpg"); p['metallicRoughnessTexture']=tex(f"{T}/{q['orm']}.jpg"); d['normalTexture']=dict(tex(f"{T}/{q['nor']}.jpg"),scale=q['nors']); USIZE[n]=q['size']
    elif k in ('zwir_rabata','runo_krem','runo_szary'):
        nm='Zwir' if k[0]=='z' else 'Runo'; p['baseColorFactor']=[1,1,1,1] if k!='runo_szary' else [.46,.49,.55,1]; p['baseColorTexture']=tex(f'{T}/{nm}_BaseColor.jpg'); d['normalTexture']=dict(tex(f'{T}/{nm}_Normal.jpg'),scale=1.5 if nm=='Zwir' else 1.0); p['roughnessFactor']=.8 if nm=='Zwir' else .95; USIZE[n]=1.0 if nm=='Zwir' else .5
    elif k=='kamyki': p['baseColorFactor']=[.76,.755,.74,1]; p['roughnessFactor']=.62
    elif k=='trawnik': p['baseColorTexture']=tex(f'{T}/TrawnikZywy_BaseColor.jpg'); d['normalTexture']=dict(tex(f'{T}/TrawnikZywy_Normal.jpg'),scale=.5); p['roughnessFactor']=1.0; p['baseColorFactor']=[.60,.58,.46,1]; USIZE[n]=2.0
    elif k in CARD:
        p['baseColorFactor']={'karta_trawa':[.60,.58,.52,1],'karta_tuja':[.74,.80,.66,1],'karta_bukszpan':[.74,.82,.62,1],'karta_berberys':[.92,.58,.58,1]}.get(k,[1,1,1,1]); p['baseColorTexture']=tex(f'{T}/{CARD[k]}_BaseColor.png'); d['alphaMode']='MASK'; d['alphaCutoff']=.38; d['doubleSided']=k!='karta_trawa'; p['roughnessFactor']=.62
        if os.path.exists(f'{T}/{CARD[k]}_Normal.jpg') and k!='karta_trawa': d['normalTexture']=dict(tex(f'{T}/{CARD[k]}_Normal.jpg'),scale=.8)
    elif k.startswith('obraz_') or k=='ekran_dom':
        f={'obraz_ekran2':'obraz_2','ekran_dom':'ekran'}.get(k,k); t=tex(f'{D}/art/{f}.jpg'); p['roughnessFactor']=.6
        if 'ekran' in k: p['baseColorFactor']=[0,0,0,1]; d['emissiveTexture']=t; d['emissiveFactor']=[1,1,1]; p['roughnessFactor']=.25
        else: p['baseColorTexture']=t
    elif k in BL: c=BL[k]; p['baseColorFactor']=list(c[:4]); p['roughnessFactor']=c[4]; d['alphaMode']='BLEND'
    elif k in EXT:
        q=EXT[k]; p['baseColorFactor']=q['fac']; p['metallicFactor']=q['met']; p['roughnessFactor']=q['rou']
        if q['base']: p['baseColorTexture']=tex(q['base'])
        if q['mr']: p['metallicRoughnessTexture']=tex(q['mr']); d['occlusionTexture']=tex(q['mr'])
        if q['nor']: d['normalTexture']=dict(tex(q['nor']),scale=q['nors'])
        a=q['alpha']
        if 'KHR_materials_transmission' in q['ext']: a='BLEND'; f=list(q['fac']); f[3]=min(f[3],.35); p['baseColorFactor']=f
        if a=='BLEND' and any(x in k for x in ('leaves','twig','plant','seal')): a='MASK'
        if 'glass' in k and a=='BLEND': f=list(p['baseColorFactor']); f[3]=min(f[3],.25); p['baseColorFactor']=f
        if a=='MASK' and (q['base'] or '').endswith('.jpg'): a='OPAQUE'; d['doubleSided']=True   # liście są wycięte w siatce
        if a!='OPAQUE': d['alphaMode']=a
        if a=='MASK': d['alphaCutoff']=.4; d['doubleSided']=True
        if any(x in k for x in ('leaves','botany','orbifolia','fern','plant','twig','searsia')): d['doubleSided']=True
        if q['ds']: d['doubleSided']=True
        if q['emi']: d['emissiveFactor']=q['emi']
    else:
        q=PL.get(k) or MANUAL.get(k)
        if q is None: print('BRAK MATERIALU',k); q=MANUAL['brak']
        p['baseColorFactor']=[float(x) for x in q['col']]+[1.0]; p['metallicFactor']=float(q.get('metal',0)); p['roughnessFactor']=float(max(.02,q.get('rough',.5)))
        if q.get('emit'): d['emissiveFactor']=[float(x) for x in q['emit']]; use('KHR_materials_emissive_strength'); d['extensions']=dict(KHR_materials_emissive_strength=dict(emissiveStrength=float(min(6,max(.3,q.get('estr',1)*.45)))))
    if k in DS or (k not in EXT and k not in ('karta_trawa','trawnik','kostka','KOLIZJA','ekran')): d['doubleSided']=True
    TEXD[len(J['materials'])]=any('Texture' in x for x in list(p)+list(d))
    J['materials'].append(d); MI[n]=len(J['materials'])-1; return MI[n]
A_=np.array([[-1,0,0],[0,0,1],[0,1,0]],float); O_=np.array([2.0,.30,12.5])
def variants(s):
    """losowy odcień na element (kostka, dachówka): wybór jednego z materiałów wariantu"""
    M=s[3].astype(str).astype(object)
    from export_isl import islands
    for k,q in PBR.items():
        if not q['var']: continue
        m=M==k
        if m.any():
            l=islands(s[0][m]); r=np.random.default_rng(3).integers(0,len(q['var']),l.max()+1); M[m]=[f'{k}#{x}' for x in r[l]]
    return s[0],s[1],s[2],M
TRI=0
def mesh(name,s,world=True,mat=None):
    global TRI
    P,N,U,M=variants(s); P=P@A_.T+(O_ if world else 0); N=N@A_.T; M=M.astype(str); pr=[]
    cr=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]); ok=np.linalg.norm(cr,axis=1)>1e-10; P,N,U,M=P[ok],N[ok],U[ok],M[ok]
    for m in np.unique(M):
        i=M==m; mi=material(mat or m); sz=USIZE[mat or m]; uv=U[i].reshape(-1,2); uv=uv/sz if sz else uv
        if sz: uv=uv-np.floor(uv.min(0))
        uv=np.c_[uv[:,0],1-uv[:,1]]; n=N[i].reshape(-1,3); n=n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9); bad=np.linalg.norm(n,axis=1)<.5; n[bad]=(0,1,0)
        V=np.c_[P[i].reshape(-1,3),n,uv].astype(np.float32); key=np.round(V*np.array([1e5]*3+[500]*3+[2e4]*2)).astype(np.int64); _,f,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); inv=inv.ravel(); V=V[f]; nn=V[:,3:6]/np.linalg.norm(V[:,3:6],axis=1,keepdims=True)
        tx=TEXD[mi]
        if not tx: V[:,6:8]=0; _,f2,i2=np.unique(np.round(V*1e5).astype(np.int64),axis=0,return_index=True,return_inverse=True); inv=i2.ravel()[inv]; V=V[f2]; nn=nn[f2]
        ix=inv.astype(np.uint32 if len(V)>65535 else np.uint16); TRI+=len(ix)//3
        pr.append(dict(attributes=dict(POSITION=acc(V[:,:3],'VEC3',5126,34962,True),NORMAL=acc(nn.astype(np.float32),'VEC3',5126,34962),**(dict(TEXCOORD_0=acc(V[:,6:8],'VEC2',5126,34962)) if tx else {})),indices=acc(ix,'SCALAR',5125 if ix.dtype==np.uint32 else 5123,34963),material=mi))
    J['meshes'].append(dict(name=name,primitives=pr)); return len(J['meshes'])-1
def node(name,parent=None,**k):
    J['nodes'].append(dict(name=name,**k)); i=len(J['nodes'])-1
    if parent is not None: J['nodes'][parent].setdefault('children',[]).append(i)
    return i
root=node('Dom_Jednorodzinny'); GR={}
def grp(p):
    if p not in GR: a,_,b=p.rpartition('/'); GR[p]=node(b,grp(a) if a else root)
    return GR[p]
rep={}
for path,lv in S['nodes'].items():
    g=grp(path); n=path.split('/')[-1]
    for l,s in sorted(lv.items()): t0=TRI; node(f'{n}_LOD{l}',g,mesh=mesh(f'{n}_LOD{l}',s)); rep.setdefault(path,{})[l]=TRI-t0
# ---- kolizje
CUBE=np.array([[x,y,z] for x in (-.5,.5) for y in (-.5,.5) for z in (-.5,.5)]); 
def boxsoup(d):
    F=[((0,1,3,2),(-1,0,0)),((4,6,7,5),(1,0,0)),((0,4,5,1),(0,-1,0)),((2,3,7,6),(0,1,0)),((0,2,6,4),(0,0,-1)),((1,5,7,3),(0,0,1))]; P=[];N=[]
    for q,n in F:
        for t in ((0,1,2),(0,2,3)):
            v=np.array([CUBE[q[k]]*d for k in t]); 
            if np.cross(v[1]-v[0],v[2]-v[0])@np.array(n)<0: v=v[::-1]
            P.append(v); N.append([n]*3)
    return np.array(P),np.array(N,float),np.zeros((12,3,2)),np.array(['KOLIZJA']*12,dtype=object)
ncol=[0]; cg=node('KOLIZJE',root); cs=node('KOLIZJE_SZKLO',root); CB=[]
def g3(p): return [float(x) for x in np.array(p,float)@A_.T+O_]
def cbox(name,lo,hi,parent=None,glass=False):
    lo,hi=np.minimum(lo,hi).astype(float),np.maximum(lo,hi).astype(float); ncol[0]+=1; nm=f'COL_BOX_{name}_{ncol[0]:03d}'; CB.append((name,lo.tolist(),hi.tolist())); return node(nm,cs if glass else cg,mesh=mesh(nm,boxsoup(hi-lo),False),translation=g3((lo+hi)/2))
def chull(name,pts):
    h=ConvexHull(pts); c=pts.mean(0); P=pts[h.simplices].copy(); k=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]); fl=(k*(P.mean(1)-c)).sum(1)<0; P[fl]=P[fl][:,::-1]; k[fl]*=-1; k/=np.maximum(np.linalg.norm(k,axis=1,keepdims=True),1e-9); ncol[0]+=1; nm=f'COL_CONVEX_{name}_{ncol[0]:03d}'; node(nm,cg,mesh=mesh(nm,(P,np.repeat(k[:,None],3,1),np.zeros((len(P),3,2)),np.array(['KOLIZJA']*len(P),dtype=object))))
for name,ax,do,di,u0,u1,z0,z1,ops in W:
    U=sorted({u0,u1,*[o for q in ops for o in q[:2] if u0<o<u1]}); Z=sorted({z0,z1,*[o for q in ops for o in q[2:4] if z0<o<z1]}); cols=[]
    for a,b in zip(U[:-1],U[1:]):
        seg=[]; 
        for c,d in zip(Z[:-1],Z[1:]):
            if any(q[0]-1e-6<=a and b<=q[1]+1e-6 and q[2]-.04<=c and d<=q[3]+.06 for q in ops): continue
            if seg and abs(seg[-1][1]-c)<1e-6: seg[-1][1]=d
            else: seg.append([c,d])
        seg=tuple(map(tuple,seg))
        if cols and cols[-1][2]==seg: cols[-1][1]=b
        else: cols.append([a,b,seg])
    for a,b,seg in cols:
        for c,d in seg:
            if d-c<.03: continue
            cbox(name,*(((a,do,c),(b,di,d)) if ax=='x' else ((do,a,c),(di,b,d))))
for c in INFO['boxes']: cbox(c[0],c[1],c[2])
for c in INFO['glass']: cbox(c[0],c[1],c[2],glass=True)
for nm,x0,x1,q in (('Schody_1',-1.32,-.34,[(8.43,0),(11.13,1.7),(11.13,0)]),('Schody_2',-2.40,-1.42,[(11.40,1.70),(8.70,3.40),(8.70,3.18),(11.40,1.48)])): chull(nm,np.array([(x,y,z) for x in (x0,x1) for y,z in q],float))
rf=np.load(f'{G}/roof.npz',allow_pickle=True); from export_isl import islands
for nm in ('glowny','skrzydlo','garaz','front','taras'):
    P=rf[f'Dach_{nm}|2|P']; l=islands(P); ar=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1); c=P[np.bincount(l,weights=ar)[l]>2.0].reshape(-1,3); lo=c[c[:,2]<c[:,2].min()+.12].copy(); lo[:,2]=c[:,2].min()-.26; chull('Dach_'+nm,np.unique(np.round(np.r_[c,lo],3),axis=0))
# ---- części ruchome
mg=node('RUCHOME',root); AN=[]; zq=lambda a:[0.0,math.sin(math.radians(a)/2),0.0,math.cos(math.radians(a)/2)]; COLM={}
def anim(name,tracks):
    """tracks: (węzeł, kanał, czasy, wartości)"""
    a=dict(name=name,channels=[],samplers=[])
    for n,ch,t,v in tracks:
        t=np.array(t,np.float32); v=np.array(v,np.float32); a['samplers'].append(dict(input=acc(t[:,None] if False else t,'SCALAR',5126,None,True),output=acc(v,'VEC4' if ch=='rotation' else 'VEC3',5126),interpolation='LINEAR')); a['channels'].append(dict(sampler=len(a['samplers'])-1,target=dict(node=n,path=ch)))
    J['animations'].append(a)
ease=lambda k:k*k*(3-2*k)
for k,m in S['mov'].items():
    n=node(k,mg,mesh=mesh(k,m['soup'],False),translation=g3(m['pivot']),rotation=zq(m['rot0'])); c=m['soup'][0].reshape(-1,3); lo,hi=c.min(0),c.max(0)
    if k.startswith('Drzwi'): lo[1],hi[1]=max(lo[1],-.03),min(hi[1],.05)
    nm=f'COL_BOX_{k}'; node(nm,n,mesh=mesh(nm,boxsoup(hi-lo),False),translation=[float(x) for x in ((lo+hi)/2)@A_.T])
    if m['open'] is None: continue
    ty,val=m['open']; T_=1.2 if ty=='rz' else (4.0 if k=='Brama_Wjazdowa' else 1.0); ts=np.linspace(0,T_,13); f=[ease(t/T_) for t in ts]
    for nmc,ff in (('Otworz_',f),('Zamknij_',f[::-1])):
        if ty=='rz': anim(nmc+k,[(n,'rotation',ts,[zq(m['rot0']+val*q) for q in ff])])
        else:
            d=np.array([val,0,0]) if ty=='tx' else np.array([0,val,0]); b=np.array(m['pivot'],float); anim(nmc+k,[(n,'translation',ts,[g3(b+d*q) for q in ff])])
bn=node('Brama_Garazowa',mg); sn=[]
for i,m in enumerate(S['seg']):
    n=node(f'Brama_Garazowa_Segment_{i+1}',bn,mesh=mesh(f'Brama_Garazowa_Segment_{i+1}',m['soup'],False),translation=g3(m['pivot']),rotation=[0.,0.,0.,1.]); c=m['soup'][0].reshape(-1,3); lo,hi=c.min(0),c.max(0); nm=f'COL_BOX_Brama_Garazowa_{i+1}'; node(nm,n,mesh=mesh(nm,boxsoup(hi-lo),False),translation=[float(x) for x in ((lo+hi)/2)@A_.T]); sn.append((n,np.array(m['pivot'],float)))
def seg_pos(p,s):
    z=p[2]+s; zt,r=2.02,.34
    if z<=zt: return (p[0],p[1],z),0.
    q=z-zt; L=r*math.pi/2
    if q<L: f=q/r; return (p[0],p[1]+r*(1-math.cos(f)),zt+r*math.sin(f)),f
    return (p[0],p[1]+r+(q-L),zt+r),math.pi/2
ts=np.linspace(0,4,33)
for nmc,rv in (('Otworz_',0),('Zamknij_',1)):
    tr=[]
    for n,p in sn:
        v=[seg_pos(p,2.42*ease(t/4 if not rv else 1-t/4)) for t in ts]; tr+=[(n,'translation',ts,[g3(a) for a,_ in v]),(n,'rotation',ts,[[math.sin(b/2),0.,0.,math.cos(b/2)] for _,b in v])]
    anim(nmc+'Brama_Garazowa',tr)
# ---- światła i punkty
use('KHR_lights_punctual'); J['extensions']=dict(KHR_lights_punctual=dict(lights=[])); lg=node('SWIATLA',grp('LAMPY'))
def lamp(nm,p,cd,rng,col=(1,.86,.68)): L=J['extensions']['KHR_lights_punctual']['lights']; L.append(dict(name=nm,type='point',color=list(col),intensity=cd,range=rng)); node(nm,lg,translation=g3(p),extensions=dict(KHR_lights_punctual=dict(light=len(L)-1)))
for nm,p,cd,r in (('Kuchnia_Swiatlo',(3.9,2.4,2.5),22,7),('Jadalnia_Swiatlo',(5,6.05,1.9),18,7),('Salon_Swiatlo',(7.2,10.2,2.5),20,8),('Salon_Kominek_Swiatlo',(11.6,10.2,1.2),8,5),('Gabinet_Swiatlo',(3.1,10.6,2.5),16,6),('Hol_Swiatlo',(-.4,7.4,2.5),16,7),('WC_Swiatlo',(.65,11,2.5),9,4),('Garaz_Swiatlo',(-6.4,8.4,2.5),26,9),('Pralnia_Swiatlo',(-6.2,12.5,2.5),14,7),('Sypialnia_Swiatlo',(10.2,9.6,5.7),18,7),('Garderoba_Swiatlo',(4.3,10.4,5.7),10,5),('Lazienka_Swiatlo',(1.6,10.4,5.7),16,6),('Pokoj_Dziecka_Swiatlo',(.2,5.9,5.5),14,6),('Pokoj_Nastolatka_Swiatlo',(5.4,5.8,5.7),14,6),('Korytarz_Swiatlo',(3,7.95,5.7),12,7),('Schody_Swiatlo',(-1.37,10.2,4.0),14,6),('Wejscie_Swiatlo',(-1.1,4.9,2.6),9,5),('Taras_Swiatlo',(11.6,4.2,2.8),16,8),('Garaz_Front_Swiatlo',(-6.1,4.5,2.3),14,9)): lamp(nm,p,float(cd),float(r))
pg=node('PUNKTY',root)
for nm,p in (('PUNKT_Front_Budynku',(3.75,0,-.30)),('PUNKT_Wejscie',(-1.2,4.2,-.16)),('PUNKT_Hol',(-.6,7.2,0)),('PUNKT_Auto_Garaz',(-7.1,7.9,-.28)),('PUNKT_Wolne_Miejsce_Garaz',(-4.7,7.6,-.28)),('PUNKT_Podjazd',(-6.3,-4,-.30)),('PUNKT_Taras',(11.5,3.4,-.03)),('PUNKT_Salon',(6.0,9.2,0)),('PUNKT_Kuchnia',(3.9,4.1,0)),('PUNKT_Sypialnia',(8.9,9.6,3.4)),('PUNKT_Ogrod_Tyl',(8,14,-.03))): node(nm,pg,translation=g3(p))
J['buffers']=[dict(byteLength=len(BIN))]
for k in ('extensionsUsed',): 
    if not J[k]: J.pop(k)
js=json.dumps(J,separators=(',',':'),ensure_ascii=False).encode(); js+=b' '*(-len(js)%4); BIN.extend(b'\0'*(-len(BIN)%4)); J['buffers'][0]['byteLength']=len(BIN); js=json.dumps(J,separators=(',',':'),ensure_ascii=False).encode(); js+=b' '*(-len(js)%4)
out=f'{G}/out/Dom_Jednorodzinny.glb'
with open(out,'wb') as f: f.write(struct.pack('<4sII',b'glTF',2,12+8+len(js)+8+len(BIN))); f.write(struct.pack('<I4s',len(js),b'JSON')); f.write(js); f.write(struct.pack('<I4s',len(BIN),b'BIN\0')); f.write(BIN)
json.dump(dict(tri=rep,colliders=ncol[0],materials=len(J['materials']),images=len(J['images']),nodes=len(J['nodes']),anim=[a['name'] for a in J['animations']],lights=len(J['extensions']['KHR_lights_punctual']['lights']),boxes=CB),open(f'{G}/rep.json','w'),indent=1)
print(round(os.path.getsize(out)/1e6,1),'MB, materialy',len(J['materials']),'obrazy',len(J['images']),'wezly',len(J['nodes']),'kolizje',ncol[0],'klipy',len(J['animations'])); [print(l,sum(v.get(l,0) for v in rep.values())) for l in (0,1,2)]
