"""Dom_jednorodzinny.blend -> zestaw siatek do Unity (GLB). Oś: początek = środek frontowej krawędzi działki, poziom gruntu."""
import bpy,numpy as np,json,re,math,random,glob,os,pickle
from mathutils import Matrix,Vector
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
G='/home/claude/game'; D='/home/claude/dom'
MT=json.load(open(f'{G}/mats.json')); PBR=MT['pbr']; PL=MT['plain']
bpy.ops.wm.open_mainfile(filepath=f'{D}/out/Dom.blend'); sc=bpy.context.scene
RG=random.Random(5); nr=np.random.default_rng(5)
base=lambda n:re.sub(r'\.\d+$','',n)
bpy.context.view_layer.update(); tmp=bpy.data.scenes.new('tmp'); bpy.context.window.scene=tmp
def raw(me,mw):
    me.calc_loop_triangles(); n=len(me.loop_triangles)
    if not n: return None
    vi=np.empty(n*3,np.int64); li=np.empty(n*3,np.int64); mi=np.empty(n,np.int64); me.loop_triangles.foreach_get('vertices',vi); me.loop_triangles.foreach_get('loops',li); me.loop_triangles.foreach_get('material_index',mi)
    co=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',co); cn=np.empty(len(me.loops)*3); me.corner_normals.foreach_get('vector',cn)
    if me.uv_layers: uv=np.empty(len(me.loops)*2); (me.uv_layers.active or me.uv_layers[0]).data.foreach_get('uv',uv); uv=uv.reshape(-1,2)
    else: uv=np.zeros((len(me.loops),2))
    nm=[base(m.name) if m else 'brak' for m in me.materials] or ['brak']
    return xf((co.reshape(-1,3)[vi].reshape(n,3,3),cn.reshape(-1,3)[li].reshape(n,3,3),uv[li].reshape(n,3,2),np.array([nm[min(i,len(nm)-1)] for i in mi],dtype=object)),mw)
def xf(s,mw):
    if mw is None: return s
    A=np.array(mw); R=A[:3,:3]; P=s[0]@R.T+A[:3,3]; NM=np.linalg.inv(R).T; N=s[1]@NM.T; N/=np.maximum(np.linalg.norm(N,axis=2,keepdims=True),1e-12)
    if np.linalg.det(R)<0: P=P[:,::-1]; N=N[:,::-1]; return P,N,s[2][:,::-1],s[3]
    return P,N,s[2],s[3]
def cat(L):
    L=[l for l in L if l is not None and len(l[0])]
    return tuple(np.concatenate([l[i] for l in L]) for i in range(4)) if L else None
def decim(me,ratio,mods=None):
    o=bpy.data.objects.new('t',me); tmp.collection.objects.link(o)
    for m in mods or []:
        q=o.modifiers.new(m.name,m.type)
        for p in ('thickness','offset','levels','render_levels'):
            if hasattr(m,p): setattr(q,p,getattr(m,p))
    if ratio<1: d=o.modifiers.new('d','DECIMATE'); d.ratio=ratio; d.use_collapse_triangulate=True
    bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); e=o.evaluated_get(dg); m2=e.to_mesh(); s=raw(m2,None); e.to_mesh_clear(); bpy.data.objects.remove(o); return s
# ---- prostopadłościany: fazka z gładkim cieniem (LOD0) albo czyste pudełko (LOD1+)
AX=[(0,1),(0,-1),(1,1),(1,-1),(2,1),(2,-1)]
def boxinfo(me):
    nv,nf=len(me.vertices),len(me.polygons)
    if not((nv==56 and nf==54) or (nv==8 and nf==6)) or len(me.materials)!=1 or not me.uv_layers: return None
    co=np.array([v.co[:] for v in me.vertices]); lo,hi=co.min(0),co.max(0); uv=me.uv_layers[0].data; fac=[]; bev=0
    for a,s in AX:
        best=None
        for p in me.polygons:
            n=p.normal
            if n[a]*s>.999 and (best is None or p.area>best.area): best=p
        if best is None: return None
        vs=co[[me.loops[l].vertex_index for l in best.loop_indices]]; us=np.array([uv[l].uv[:] for l in best.loop_indices]); b=[i for i in range(3) if i!=a]
        Q=np.c_[vs[:,b],np.ones(len(vs))]; X,*_=np.linalg.lstsq(Q,us,rcond=None); fac.append((a,s,b,X)); 
        if abs(vs[0][a]-(hi if s>0 else lo)[a])>1e-4: return None
        bev=max(bev,hi[b[0]]-vs[:,b[0]].max())
    return lo,hi,bev,fac,base(me.materials[0].name)
def mkbox(info,level):
    lo,hi,bev,fac,mat=info; ch=level==0 and bev>=.0025 and min(hi-lo)>.012; b=bev if ch else 0; T=[];N=[];U=[]
    F={}
    for a,s,bb,X in fac:
        x=(hi if s>0 else lo)[a]; i,j=bb; c=[]
        for (si,sj) in ((-1,-1),(1,-1),(1,1),(-1,1)):
            p=np.zeros(3); p[a]=x; p[i]=(hi[i]-b) if si>0 else (lo[i]+b); p[j]=(hi[j]-b) if sj>0 else (lo[j]+b); c.append(p)
        n=np.zeros(3); n[a]=s; cc=np.cross(c[1]-c[0],c[2]-c[0]); o=(0,1,2,3) if cc@n>0 else (0,3,2,1); F[(a,s)]=(c,n,bb,X)
        uvf=lambda p,bb=bb,X=X:np.r_[p[bb],1]@X
        for t in ((o[0],o[1],o[2]),(o[0],o[2],o[3])): T.append([c[k] for k in t]); N.append([n]*3); U.append([uvf(c[k]) for k in t])
    if ch:
        def vert(a,s,sg):   # narożnik sciany (a,s) najbliżej znaków sg
            p=np.zeros(3)
            for k in range(3): p[k]=(hi[k] if sg[k]>0 else lo[k]) if k==a else ((hi[k]-b) if sg[k]>0 else (lo[k]+b))
            return p
        def add(ps,ns,f,out):
            c,n,bb,X=F[f]; cr=np.cross(ps[1]-ps[0],ps[2]-ps[0])
            if cr@out<0: ps=ps[::-1]; ns=ns[::-1]
            for t in ([(0,1,2)] if len(ps)==3 else [(0,1,2),(0,2,3)]): T.append([ps[k] for k in t]); N.append([ns[k] for k in t]); U.append([np.r_[ps[k][bb],1]@X for k in t])
        for a1 in range(3):
            for a2 in range(a1+1,3):
                a3=3-a1-a2
                for s1 in (1,-1):
                    for s2 in (1,-1):
                        g=[0,0,0]; g[a1]=s1; g[a2]=s2; n1=np.zeros(3); n1[a1]=s1; n2=np.zeros(3); n2[a2]=s2; q=[]
                        for (a,s,t) in ((a1,s1,-1),(a1,s1,1),(a2,s2,1),(a2,s2,-1)): h=list(g); h[a3]=t; q.append(vert(a,s,h))
                        add(q,[n1,n1,n2,n2],(a1,s1),n1+n2)
        for sx in (1,-1):
            for sy in (1,-1):
                for sz in (1,-1): g=(sx,sy,sz); ns=[np.array(v,float) for v in ((sx,0,0),(0,sy,0),(0,0,sz))]; add([vert(0,sx,g),vert(1,sy,g),vert(2,sz,g)],ns,(2,sz),np.array(g,float))
    return np.array(T),np.array(N),np.array(U),np.array([mat]*len(T),dtype=object)
# ---- wyspy siatki
def islands(s):
    P=s[0]; n=len(P); _,inv=np.unique(np.round(P.reshape(-1,3),5),axis=0,return_inverse=True); inv=inv.reshape(n,3); m=inv.max()+1
    r=np.r_[inv[:,0],inv[:,1]]; c=np.r_[inv[:,1],inv[:,2]]; _,l=connected_components(coo_matrix((np.ones(len(r)),(r,c)),(m,m)),False); return l[inv[:,0]]
def thin(s,keep,scale,seed=0):
    """losowo zostawia część wysp (igły, liście) i powiększa je, żeby bryła rośliny została taka sama"""
    l=islands(s); k=l.max()+1; r=np.random.default_rng(seed); ok=r.random(k)<keep; cnt=np.bincount(l,minlength=k); cen=np.stack([np.bincount(l,weights=s[0].mean(1)[:,i],minlength=k)/np.maximum(cnt,1) for i in range(3)],1); m=ok[l]; c=cen[l[m]][:,None]; return (c+(s[0][m]-c)*scale,s[1][m],s[2][m],s[3][m])
CACHE={}; BI={}
PLANTS={'pine_sapling_small':('_twig',.10,2.45,.03,3.9),'fir_sapling':('_twigs',.07,2.7,.022,4.2)}
def budget(t,diag,name):
    if 'leaves' in name: return max(.45*t,3000)
    return max(240,2200*min(1.6,diag)+150)
def part(o,level):
    """siatka obiektu na danym poziomie szczegółowości, w układzie świata"""
    me=o.data; key=(me.name,level,bool(o.modifiers)); mw=o.matrix_world
    if key not in CACHE:
        if not o.modifiers:
            if me.name not in BI: BI[me.name]=boxinfo(me)
            if BI[me.name]: CACHE[key]=mkbox(BI[me.name],level)
        if key not in CACHE:
            n=base(me.name); pl=next((k for k in PLANTS if n.startswith(k)),None)
            if pl:
                s=raw(me,None); tw=np.array([PLANTS[pl][0] in str(m) for m in s[3]]); k=1 if level==0 else 3; a=thin(tuple(x[tw] for x in s),PLANTS[pl][k],PLANTS[pl][k+1],hash(n)%99) if level<2 else thin(tuple(x[tw] for x in s),.012,5.2,3); CACHE[key]=cat([a,tuple(x[~tw] for x in s)])
            elif n.startswith('searsia'):
                s=raw(me,None); lv=np.array(['leaves' in str(m) for m in s[3]]); tw=np.array(['twigs' in str(m) for m in s[3]]); st=~lv&~tw; f=(.22,2.0,.05,1.5) if level==0 else ((.07,3.2,.015,1.8) if level==1 else (.03,4.6,.0,1)); L=[thin(tuple(x[lv] for x in s),f[0],f[1],1),tuple(x[tw] for x in s) if level<2 else None]
                if f[2]: L.append(thin(tuple(x[st] for x in s),f[2],f[3],2))
                CACHE[key]=cat(L)
            else:
                t=sum(len(p.vertices)-2 for p in me.polygons)*(1 if not o.modifiers else 4*(2 if any(m.type=='SOLIDIFY' for m in o.modifiers) else 1)); diag=Vector(o.dimensions).length if not o.modifiers else 3.0
                fixed=any(n.startswith(p) for p in ('Lamele','Panel','Ksiazki','Taras_plyty','Obrzeze','Palisada','Sciana','Scianka','Rynna','Tablica','Balustrada','Bieg','Kabina','Gitara')) or t<260
                b=budget(t,diag,n)*(1,.30,.09)[level]; r=1 if fixed else min(1,max(b,(0,90,40)[level])/t); CACHE[key]=decim(me,r,o.modifiers if o.modifiers else None)
    return xf(CACHE[key],mw)
def size(o): return max((o.matrix_world.to_3x3()@Vector(o.dimensions)).length if False else Vector(o.dimensions).length,0)
MINS=(0,.16,.55)
SKIP=('Runo','Trawa','Tuja','Zwir','Kula_0','Kula_1','Drzewo_ogrod','Pole')
def skip(o):
    n=base(o.name); return o.type not in('MESH','FONT') or n in SKIP or n.startswith('Trawa_ozdobna') or n.startswith('Drzewo_ogrod')
COLL={c.name:[o for o in c.all_objects] for c in sc.collection.children}
# ---- części ruchome
MOV={}   # nazwa -> dict(objs, pivot, rot0, ruch)
def kids(e): return [o for o in e.children_recursive if o.type=='MESH']
O=bpy.data.objects
def door(key,emp,rot0,opn): MOV[key]=dict(objs=kids(O[emp]),pivot=tuple(O[emp].matrix_world.translation),inv=O[emp].matrix_world.inverted(),rot0=rot0,open=('rz',opn))
door('Drzwi_Garaz_Hol','Drzwi',90,95); door('Drzwi_Gabinet','Drzwi.001',0,95); door('Drzwi_WC','Drzwi.002',0,-95); door('Drzwi_Pokoj_Dziecka','Drzwi.003',180,90); door('Drzwi_Pokoj_Nastolatka','Drzwi.004',0,-92); door('Drzwi_Lazienka','Drzwi.005',0,92); door('Drzwi_Sypialnia','Drzwi.006',0,92); door('Drzwi_Garderoba','Drzwi.007',90,95)
ent=[o for o in kids(O['Drzwi_wejsciowe']) if base(o.name) in ('Skrzydlo','Listwa_inox','Pochwyt','Mocowanie','Czytnik')]; MOV['Drzwi_Wejsciowe']=dict(objs=ent,pivot=(-1.93,5.75,0),inv=None,rot0=0,open=('rz',95))
MOV['Drzwi_Pralnia_Ogrod']=dict(objs=kids(O['Drzwi_pralnia_ogrod']),pivot=(-9.2,13.86,-.02),inv=None,rot0=0,open=('rz',95))
fence=[o for o in COLL['14_Ogrodzenie'] if o.type=='MESH']
def near(o,x0,x1,y0,y1,names): p=o.matrix_world.translation; return base(o.name) in names and x0<=p.x<=x1 and y0<=p.y<=y1
gate=[o for o in fence if near(o,-9.25,-3.4,-12.42,-12.32,('Lamela','Ramiak','Rolka_brama'))]; MOV['Brama_Wjazdowa']=dict(objs=gate,pivot=(-6.325,-12.37,-.30),inv=None,rot0=0,open=('tx',-3.6))
wick=[o for o in fence if near(o,-1.33,.29,-12.6,-12.44,('Lamela','Ramiak','Klamka_furtka'))]; MOV['Furtka']=dict(objs=wick,pivot=(-1.32,-12.5,-.30),inv=None,rot0=0,open=('rz',95))
loft=[o for o in COLL['04_Drzwi_wewnetrzne'] if base(o.name) in ('Rama_loft','Szyba_loft')]
MOV['Drzwi_Loft_L']=dict(objs=[o for o in loft if abs(o.matrix_world.translation.x-1.5)<.02],pivot=(1.5,6.91,0),inv=None,rot0=0,open=('ty',.76))
MOV['Drzwi_Loft_P']=dict(objs=[o for o in loft if abs(o.matrix_world.translation.x-1.55)<.02],pivot=(1.55,7.69,0),inv=None,rot0=0,open=None)
seg=sorted([o for o in kids(O['Brama_garazowa']) if base(o.name)=='Segment'],key=lambda o:o.matrix_world.translation.z)
ruch={o.name for v in MOV.values() for o in v['objs']}|{o.name for o in seg}; print({k:len(v['objs']) for k,v in MOV.items()},len(seg))
# ---- kostka i dachy
def kostka(o,level):
    s=raw(o.data,o.matrix_world); P,N,U,M=s; T=P.reshape(-1,18,3,3)  # 9 czworokątów = 18 trójkątów na kostkę
    if level==0:
        keep=np.zeros(18,bool); keep[:10]=True; N=N.reshape(-1,18,3,3).copy(); up=np.array([0,0,1.]); z=T[...,2]; top=z>z.max((1,2),keepdims=True)[...]-1e-4; N[top]=up; lo=~top; c=T.mean((1,2),keepdims=True); v=T-c; v[...,2]=0; e=np.abs(v); hx=e[...,0].max((1,2),keepdims=True); hy=e[...,1].max((1,2),keepdims=True); d=np.stack([np.sign(v[...,0])*(hx-e[...,0]<2e-3),np.sign(v[...,1])*(hy-e[...,1]<2e-3),np.full(e.shape[:-1],.9)],-1); d/=np.linalg.norm(d,axis=-1,keepdims=True); N[lo]=d[lo]
        return tuple(x.reshape((-1,18)+x.shape[1:])[:,keep].reshape((-1,)+x.shape[1:]) for x in (P,N.reshape(-1,3,3),U,M))
    lo,hi=T.min((1,2)),T.max((1,2)); z=hi[:,2]; c=[np.stack([a,b,z],1) for a,b in ((lo[:,0],lo[:,1]),(hi[:,0],lo[:,1]),(hi[:,0],hi[:,1]),(lo[:,0],hi[:,1]))]; Q=np.stack([np.stack([c[0],c[1],c[2]],1),np.stack([c[0],c[2],c[3]],1)],1).reshape(-1,3,3); of=nr.random((len(lo),1,1,2))*3; UU=(Q[...,:2].reshape(-1,2,3,2)+of).reshape(-1,3,2); NN=np.zeros_like(Q); NN[...,2]=1; return Q,NN,UU,np.array(['kostka']*len(Q),dtype=object)
rf=np.load(f'{G}/roof.npz',allow_pickle=True)
def dach(o,level):
    def fix(s):   # gąsiory na zewnątrz
        l=islands(s); z=np.bincount(l,weights=np.cross(s[0][:,1]-s[0][:,0],s[0][:,2]-s[0][:,0])[:,2]); f=(z<0)[l]&(s[3].astype(str)!='dach_pod'); P,N=s[0].copy(),s[1].copy(); P[f]=P[f][:,::-1]; N[f]=-N[f][:,::-1]; U=s[2].copy(); U[f]=U[f][:,::-1]; return P,N,U,s[3]
    if level==0: return fix(raw(o.data,o.matrix_world))
    n=base(o.name); s=tuple(rf[f'{n}|{level}|{k}'] for k in 'PNUM'); s=(s[0],s[1],s[2],s[3].astype(object))
    if level==2: l=islands(s); cnt=np.bincount(l); big=cnt[l]<14; ar=np.linalg.norm(np.cross(s[0][:,1]-s[0][:,0],s[0][:,2]-s[0][:,0]),axis=1); A=np.bincount(l,weights=ar); m=A[l]>2.0; s=tuple(x[m] for x in s)
    return fix(s)
def collect(objs,level):
    L=[]
    for o in objs:
        if skip(o) or o.name in ruch: continue
        n=base(o.name)
        if o.type=='FONT':
            if level<2: m_=o.to_mesh(); q=raw(m_,o.matrix_world); o.to_mesh_clear(); L.append((q[0],q[1],q[2],np.array(['czarny']*len(q[0]),dtype=object)))
            continue
        if level and n not in ('Dywan_spod',) and Vector(o.dimensions).length<MINS[level]: continue
        if n in ('Podjazd_kostka','Podest_wejscie') or n.startswith('Opaska_') : L.append(kostka(o,level)); continue
        if n=='Panel_3D' and level:
            q=np.array([[0,-.002,0],[2.5,-.002,0],[2.5,-.002,1.53],[0,-.002,1.53]]); uq=np.array([[0,0],[5,0],[5,1],[0,1.]]); I=[[0,1,2],[0,2,3]]; L.append(xf((q[I],np.tile([0,-1.,0],(2,3,1)),uq[I],np.array(['karta_siatka']*2,dtype=object)),o.matrix_world)); continue
        if n.startswith('Dach_'): L.append(dach(o,level)); continue
        s=part(o,level)
        if n=='Dywan_spod': P=s[0].copy(); z=P[...,2]; P[...,2]=np.where(z>z.min()+.004,z.min()+.019,z); s=(P,s[1],s[2],np.array(['runo_krem' if s[3][0]=='dywan' else 'runo_szary']*len(P),dtype=object))
        if n=='Ziemia' and s[3][0]=='zwir': P=s[0].copy(); P[...,2]+=.022; s=(P,s[1],s[2],np.array(['zwir_rabata']*len(P),dtype=object))
        L.append(s)
    return L
GL=('szyba','szklo','szklo_przydymione','woda_tafla')
def split(s): g=np.isin(s[3].astype(str),GL); return tuple(x[~g] for x in s),tuple(x[g] for x in s)
NODES={}   # ścieżka -> {poziom: siatka}
def put(path,lv,s):
    if s is not None and len(s[0]): NODES.setdefault(path,{})[lv]=s
ext=lambda s:s
for lv in (0,1,2):
    put('BRYLA',lv,cat(collect(COLL['01_Bryla'],lv))); put('DACH',lv,cat(collect(COLL['02_Dach'],lv)))
    a,b=split(cat(collect(COLL['03_Okna_drzwi'],lv))); put('STOLARKA',lv,a); put('SZKLO',lv,b)
    put('PLAC/Nawierzchnie',lv,cat(collect(COLL['10_Podjazd_taras'],lv))); put('PLAC/Taras_meble',lv,cat(collect(COLL['16_Taras_meble'],lv)))
    put('OGRODZENIE',lv,cat(collect(COLL['14_Ogrodzenie'],lv))); put('LAMPY/Oprawy_zewnetrzne',lv,cat(collect(COLL['15_Oswietlenie_zewn'],lv)))
    for c,n in (('20_Kuchnia','Kuchnia'),('21_Jadalnia','Jadalnia'),('22_Salon','Salon'),('23_Gabinet','Gabinet'),('24_Hol_schody','Hol_schody'),('25_WC','WC'),('26_Garaz_pralnia','Garaz_pralnia'),('30_Sypialnia','Sypialnia'),('31_Garderoba','Garderoba'),('32_Lazienka','Lazienka'),('33_Pokoj_dziecka','Pokoj_dziecka'),('34_Pokoj_nastolatka','Pokoj_nastolatka'),('35_Korytarz_pietro','Korytarz_pietro'),('04_Drzwi_wewnetrzne','Oscieznice')): put('WNETRZE/'+n,lv,cat(collect(COLL[c],lv)))
    print('poziom',lv,{k:len(v[lv][0]) for k,v in NODES.items() if lv in v},flush=True)
# ---- rośliny: karty z renderów
def cards(c,up,nrm,w,h,mat,cells=(2,2),shade=None,inset=.012):
    """c środek, up kierunek w górę karty, nrm normalna karty"""
    n=len(c); up=up/np.linalg.norm(up,axis=1,keepdims=True); sd=np.cross(up,nrm); sd/=np.maximum(np.linalg.norm(sd,axis=1,keepdims=True),1e-9); w=np.broadcast_to(w,(n,))[:,None]; h=np.broadcast_to(h,(n,))[:,None]
    q=[c-sd*w/2-up*h/2,c+sd*w/2-up*h/2,c+sd*w/2+up*h/2,c-sd*w/2+up*h/2]; cx,cy=nr.integers(0,cells[0],n),nr.integers(0,cells[1],n); u0=(cx+inset)/cells[0]; u1=(cx+1-inset)/cells[0]; v0=(cy+inset)/cells[1]; v1=(cy+1-inset)/cells[1]; fl=nr.random(n)<.5; u0,u1=np.where(fl,u1,u0),np.where(fl,u0,u1)
    uv=[np.stack(t,1) for t in ((u0,v0),(u1,v0),(u1,v1),(u0,v1))]; I=((0,1,2),(0,2,3)); P=np.concatenate([np.stack([q[k] for k in t],1) for t in I]); U=np.concatenate([np.stack([uv[k] for k in t],1) for t in I]); S=shade if shade is not None else [nrm]*4; N=np.concatenate([np.stack([S[k] for k in t],1) for t in I]); N=N/np.maximum(np.linalg.norm(N,axis=2,keepdims=True),1e-9); return P,N,U,np.array([mat]*len(P),dtype=object)
def solid(fn,nu,nv,mat):
    g=np.array([[fn(i/nu,j/nv) for j in range(nv+1)] for i in range(nu+1)]); P=[];N=[]; ce=g.reshape(-1,3).mean(0)
    for i in range(nu):
        for j in range(nv):
            a,b,c,d=g[i,j],g[i+1,j],g[i+1,j+1],g[i,j+1]
            for t in ((a,b,c),(a,c,d)):
                t=np.array(t); k=np.cross(t[1]-t[0],t[2]-t[0])
                if np.linalg.norm(k)<1e-9: continue
                if k@(t.mean(0)-ce)<0: t=t[::-1]; k=-k
                P.append(t); N.append([k/np.linalg.norm(k)]*3)
    P=np.array(P); return P,np.array(N),P[...,:2].copy(),np.array([mat]*len(P),dtype=object)
def tuja(o,lv):
    m=o.matrix_world; H=o.dimensions.z/o.scale.z if False else max(v.co.z for v in o.data.vertices); RR=.37; n=(135,42,13)[lv]; sc_=(1,1.7,2.8)[lv]; t=nr.random(n)**1.15*.97; a=nr.random(n)*2*math.pi; rad=RR*(1-t)**.62*(1-.25*np.exp(-t*14)); out=np.stack([np.cos(a),np.sin(a),np.zeros(n)],1); w=.215*sc_*(.50+.62*rad/RR); c=out*(rad*.84)[:,None]; c[:,2]=.06+t*(H-.16); up=out*.30*(1-t)[:,None]+np.array([0,0,1]); up+=nr.normal(0,.07,(n,3)); nr_=out+np.array([0,0,.25])+nr.normal(0,.20,(n,3)); nr_-=up*((nr_*up).sum(1)/(up*up).sum(1))[:,None]; sh=out*.6+nr_*.6+np.array([0,0,.25]); s=cards(c,up,nr_,w,w*1.25,'karta_tuja',shade=[sh]*4); core=solid(lambda u,v:np.array([RR*.60*math.cos(2*math.pi*u)*(1-v*.97)**.62,RR*.60*math.sin(2*math.pi*u)*(1-v*.97)**.62,.02+v*(H-.22)]),(8,6,5)[lv],(4,3,2)[lv],'rdzen'); return xf(cat([s,core]),m)
def kula(o,lv,mat):
    m=o.matrix_world; n=(150,46,16)[lv]; w=(.15,.25,.40)[lv]; i=np.arange(n)+.5; z=1-1.72*i/n; a=i*2.399963; q=np.sqrt(np.maximum(0,1-z*z)); d=np.stack([q*np.cos(a),q*np.sin(a),z],1); c=d*.232; c[:,2]=c[:,2]*.92+.195; t=nr.normal(0,1,(n,3)); t-=d*(t*d).sum(1)[:,None]; nn=d+nr.normal(0,.42,(n,3)); t-=nn*((t*nn).sum(1)/(nn*nn).sum(1))[:,None]; s=cards(c,t,nn,w,w,mat,shade=[d*.5+nn*.6]*4); core=solid(lambda u,v:np.array([.20*math.sin(math.pi*v)*math.cos(2*math.pi*u),.20*math.sin(math.pi*v)*math.sin(2*math.pi*u),.195-.19*math.cos(math.pi*v)]),(9,7,5)[lv],(6,4,3)[lv],'rdzen'); return xf(cat([s,core]),m)
def drzewo(o,lv,w0):
    s=raw(o.data,o.matrix_world); lf=np.array([str(x).startswith('lisc') for x in s[3]]); L=s[0][lf].mean(1); n=(900,300,90)[lv]; k=nr.choice(len(L),n,replace=False); c=L[k]; ce=L.mean(0); d=c-ce; d/=np.linalg.norm(d,axis=1,keepdims=True); nn=d+np.array([0,0,.5])+nr.normal(0,.55,(n,3)); t=nr.normal(0,1,(n,3)); t-=nn*((t*nn).sum(1)/(nn*nn).sum(1))[:,None]; w=w0*(1,1.6,2.7)[lv]; return cat([cards(c,t,nn,w,w,'karta_lisc',shade=[d+np.array([0,0,.35])]*4),tuple(x[~lf] for x in s)])
gar=[o for c in ('11_Trawnik','12_Rabaty_rosliny') for o in COLL[c] if o.type=='MESH']
tu=[o for o in gar if base(o.name)=='Tuja']; print('tuje',len(tu))
def sector(o):
    p=o.matrix_world.translation
    if p.y>16.2: return 'Zywoplot_tyl_L' if p.x<2 else 'Zywoplot_tyl_P'
    s='L' if p.x<2 else 'P'; return f'Zywoplot_{s}_{1 if p.y<-3 else (2 if p.y<7 else 3)}'
for lv in (0,1,2):
    g={}
    for o in tu: g.setdefault(sector(o),[]).append(tuja(o,lv))
    for k,v in g.items(): put('OGROD/'+k,lv,cat(v))
    L=[]
    for o in gar:
        n=base(o.name)
        if n=='Kula_0': L.append(kula(o,lv,'karta_bukszpan'))
        elif n=='Kula_1': L.append(kula(o,lv,'karta_berberys'))
        elif n.startswith('Trawa_ozdobna') and lv<2: s=raw(o.data,o.matrix_world); L.append(thin(s,(.55,.2)[lv],(1.0,1.0)[lv],3)); 
        elif n.startswith('Drzewo_ogrod'): L.append(drzewo(o,lv,.40))
        elif n in ('Ziemia','Kula_ogrodowa','Kora_zywoplot') or n.startswith(('pine','fir','searsia')): L+=collect([o],lv)
    if lv==0:   # wierzchnia warstwa prawdziwych kamyków
        ico=bpy.data.meshes.new('ico'); import bmesh; bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=1,radius=1); bm.to_mesh(ico); bm.free(); V=np.array([v.co[:] for v in ico.vertices]); F=np.array([p.vertices[:] for p in ico.polygons]); V=V[:12] if False else V
        bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=1,radius=1); bm.free(); ph=(1+5**.5)/2; I12=np.array([(-1,ph,0),(1,ph,0),(-1,-ph,0),(1,-ph,0),(0,-1,ph),(0,1,ph),(0,-1,-ph),(0,1,-ph),(ph,0,-1),(ph,0,1),(-ph,0,-1),(-ph,0,1)])/np.sqrt(1+ph*ph); F20=np.array([(0,11,5),(0,5,1),(0,1,7),(0,7,10),(0,10,11),(1,5,9),(5,11,4),(11,10,2),(10,7,6),(7,1,8),(3,9,4),(3,4,2),(3,2,6),(3,6,8),(3,8,9),(4,9,5),(2,4,11),(6,2,10),(8,6,7),(9,8,1)])
        for (x0,x1,y0,y1) in ((.28,8.84,-2.09,-1.16),(-2.58,-1.02,-8.98,-3.52)):
            n=int((x1-x0)*(y1-y0)*150); r=nr.uniform(.011,.019,n); sc3=np.stack([r*nr.uniform(.9,1.35,n),r*nr.uniform(.8,1.1,n),r*nr.uniform(.55,.8,n)],1); an=nr.random(n)*6.283; p=np.c_[x0+nr.random(n)*(x1-x0),y0+nr.random(n)*(y1-y0),np.full(n,-.309)+nr.uniform(0,.006,n)]; W_=I12[None]*(1+nr.normal(0,.09,(n,12,1)))*sc3[:,None]; ca,sa=np.cos(an)[:,None],np.sin(an)[:,None]; W_=np.stack([W_[...,0]*ca-W_[...,1]*sa,W_[...,0]*sa+W_[...,1]*ca,W_[...,2]],-1); nn_=W_/np.linalg.norm(W_,axis=2,keepdims=True); W_=W_+p[:,None]; P_=W_[:,F20].reshape(-1,3,3); L.append((P_,nn_[:,F20].reshape(-1,3,3),P_[...,:2].copy(),np.array(['kamyki']*len(P_),dtype=object)))
    put('OGROD/Rabaty',lv,cat(L))
# trawnik: jedna płaszczyzna + kępki z bliska
Z=-.33; X0,X1,Y0,Y1=-13,17,-12.5,17.5
P=np.array([[[X0,Y0,Z],[X1,Y0,Z],[X1,Y1,Z]],[[X0,Y0,Z],[X1,Y1,Z],[X0,Y1,Z]]],float); N=np.zeros_like(P); N[...,2]=1; grunt=(P,N,P[...,:2].copy(),np.array(['trawnik']*2,dtype=object))
for lv in (0,1,2): put('OGROD/Trawnik',lv,grunt)
pt=[]
for o in gar:
    if base(o.name)!='Trawa': continue
    S=1.0 if o.dimensions.x>.6 else .25; n=74 if S==1 else 5; a=o.matrix_world.translation; pt.append(np.c_[a.x+(nr.random(n)-.5)*S,a.y+(nr.random(n)-.5)*S,np.full(n,Z)])
pt=np.concatenate(pt); n=len(pt); a=nr.random(n)*math.pi; h=.074*nr.uniform(.85,1.2,n); up=np.tile([0,0,1.],(n,1)); nn=np.stack([np.cos(a),np.sin(a),np.zeros(n)],1); c=pt.copy(); c[:,2]+=h/2-.004; sec=(np.clip(((pt[:,0]-X0)//10),0,2)*3+np.clip((pt[:,1]-Y0)//10,0,2)).astype(int)
for k in range(9):
    m=sec==k
    if m.sum(): put(f'OGROD/Trawa_kepki_{k+1}',0,cat([cards(c[m],up[m],q*nn[m],.25,h[m],'karta_trawa',(2,1),shade=[up[m]]*4,inset=0) for q in (1,-1)]))
print('kepki',n)
# ---- zapis
mv={}
for k,v in MOV.items():
    L=[]
    for o in v['objs']:
        s=part(o,0); B=v['inv'] if v['inv'] is not None else Matrix.Translation(-Vector(v['pivot'])); L.append(xf(s,B))
    mv[k]=dict(soup=cat(L),pivot=v['pivot'],rot0=v['rot0'],open=v['open'])
sg=[]
for o in seg: c=o.matrix_world.translation; sg.append(dict(soup=xf(part(o,0),Matrix.Translation(-c)),pivot=tuple(c)))
pickle.dump(dict(nodes=NODES,mov=mv,seg=sg),open(f'{G}/scene.pkl','wb'),protocol=4)
for lv in (0,1,2): print('LOD',lv,sum(len(v[lv][0]) for v in NODES.values() if lv in v))
print(sorted({str(m) for v in NODES.values() for s in v.values() for m in np.unique(s[3].astype(str))}|{str(m) for v in mv.values() for m in np.unique(v['soup'][3].astype(str))}))
