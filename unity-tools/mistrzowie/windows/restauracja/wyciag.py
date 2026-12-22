# geometria restauracji -> gra/geo.npz: trójkąty w metrach Blendera, normalne, uv, materiał gry, strefa, klasa
from wspolne import *
from mathutils import Matrix,Vector
from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components; from scipy.spatial import cKDTree
otworz(); S=bpy.context.scene; S.frame_set(1); T0=time.time()
K=json.load(open(G+'kafle.json'))
# ---- ile zostaje trójkątów w ciężkich elementach z biblioteki (butelki, szkło, nakrycia) ----
RED={'anthurium_botany_01_a':.25,'anthurium_botany_01_b':.25,'anthurium_botany_01_c':.25,'calathea_orbifolia_01_c':.4,'calathea_orbifolia_01_b':.4,'calathea_orbifolia_01_a':.4,'anthurium_botany_04_d':.3,'anthurium_botany_05_e':.3,'anthurium_botany_06_f':.3,'butelka champagne':.16,'butelka burgundy':.16,'butelka bordeaux':.16,'butelka alsace':.16,'butelka leży':.45,'nakrycie':.28,'kieliszek czerwone':.22,'kieliszek białe':.22,'kieliszek pusty':.25,'pachira':1,'danie spaghetti na talerzu':.16,'danie spaghetti':.16,'danie łosoś na talerzu':.35,'danie łosoś':.35,'danie stek na talerzu':.35,'danie stek':.35,'brass_vase_01':.35,'szklanka':.5,'krzesło zielone':.7,'krzesło bursztyn':.7,'loża':.7,'patera':.5,'strawberry_chocolate_cake':.6,'food_lime_01':.25,'lemon':.4,'lampka':.6,'szampan w lodzie':.4,'krzesło tarasowe':.6,'stół 4':.7,'hoker':.7,'sofa taras':.7,'fotel taras':.7,'wooden_cutting_board':.5}
DROBNE=re.compile('butelka|nakrycie|kieliszek|danie|szklanka|patera|cake|croissant|lemon|lime|lampka|świeca|ćwiartka|szampan|brass_p|cutting|vase')
def tri(me): return sum(len(p.vertices)-2 for p in me.polygons)
libk={}
for c in bpy.data.collections:
    n=c.name[2:] if c.name.startswith('L ') else None
    if n is None: continue
    for o in c.objects: libk[o.name]=n
zr=set()
for o in bpy.data.objects:      # butelki stojące na półkach baru i w ścianie wina (obiekty wprost, bez biblioteki)
    if o.type=='MESH' and o.data.name.startswith('butelka leży') and o.name not in libk: m=o.modifiers.new('red','DECIMATE'); m.ratio=.5; m.use_collapse_triangulate=True
    if o.type=='MESH' and o.data.name in('Circle','Circle.001','Circle.005','Circle.008') and o.name not in libk: m=o.modifiers.new('red','DECIMATE'); m.ratio=.15; m.use_collapse_triangulate=True
LISCIE={'shrub_04':.20,'pachira_aquatica_01_leaves':.62,'fern_02':.6}      # ułamek liści; pozostałe odpowiednio większe
for on,n in libk.items():
    o=bpy.data.objects[on]
    if o.type!='MESH' or n not in RED or RED[n]>=1: continue
    if len(o.data.polygons)<60: continue
    m=o.modifiers.new('red','DECIMATE'); m.ratio=RED[n]; m.use_collapse_triangulate=True; zr.add(n)
# ---- co wchodzi ----
want={}
for w in('BUDYNEK','WNĘTRZE','TARAS','ZIELEŃ'):
    for o in bpy.data.collections[w].all_objects: want[o.name]=w
for o in bpy.data.collections['ZAŁOGA'].objects: want[o.name]='ZAŁOGA'
rek={'notes','pióro','taca','shaker','nóż','gałązka'}      # w ręku: idą z postacią
def z_postacia(o):
    q=o
    while q:
        if q.name.split(' |')[0].split('.')[0] in rek: return True
        q=q.parent
    return False
rng=np.random.default_rng(7); los={}
def bierz(o,ko,par):
    if want.get(o.name)!='ZIELEŃ': return True
    p=o.matrix_world.translation; n=ko or ''
    if o.type=='EMPTY':
        if 'palma' in n: return abs(p.x)<27 and p.y<0
        if 'shrub' in n: return abs(p.x)<27.3 and -14.6<p.y<14 and los.setdefault(o.name,rng.random())<SHR
        return abs(p.x)<27.3 and -14.6<p.y<14
    return o.name.startswith('donice palm')
SHR=.30
MATY=[]; MI={}
def mat(k):
    if k not in MI: MI[k]=len(MATY); MATY.append(k)
    return MI[k]
def nazwa(m):
    n=m.name; n=re.sub(r'\.\d{3}$','',n) if n not in K else n; return n
CIECZ={'wine_bottles_01_wine_light_red','wine_bottles_01_wine_red','wine_bottles_01_wine_clear'}
# ---- dania, liście i pnie: kolor liczony szumem -> kolor w rogach trójkątów ----
ZM={'stek','szparag','bazylia','mikrozioła','łosoś','makaron','sos pomidorowy','palma pień','palma liść'}; KV={}
def dania():
    sc=bpy.data.scenes.new('w'); sc.render.engine='CYCLES'; sc.cycles.samples=1; sc.cycles.device='CPU'; dg=bpy.context.evaluated_depsgraph_get(); zro=[]
    for o in bpy.data.objects:
        if o.type!='MESH' or not any(s.material and nazwa(s.material) in ZM for s in o.material_slots): continue
        k_=(o.data.name,len(o.modifiers))
        if k_ in KV: continue
        me=bpy.data.meshes.new_from_object(o.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg); KV[k_]=None; zro.append((k_,me))
    bpy.context.window.scene=sc; ZA={}
    for n,me in zro:
        q=bpy.data.objects.new('q',me); sc.collection.objects.link(q)
        for i,m in enumerate(me.materials):
            if m is None: continue
            if m.name not in ZA:
                k=m.copy(); p=principled(k); nt=k.node_tree
                if p: e=nt.nodes.new('ShaderNodeEmission'); inp=p.inputs['Base Color']; (nt.links.new(inp.links[0].from_socket,e.inputs[0]) if inp.is_linked else setattr(e.inputs[0],'default_value',inp.default_value)); nt.links.new(e.outputs[0],next(x for x in nt.nodes if x.type=='OUTPUT_MATERIAL').inputs[0])
                ZA[m.name]=k
            me.materials[i]=ZA[m.name]
        c=me.color_attributes.new('kv','FLOAT_COLOR','CORNER'); me.color_attributes.active_color=c
        for x in bpy.context.selected_objects: x.select_set(False)
        q.select_set(True); bpy.context.view_layer.objects.active=q; bpy.ops.object.bake(type='EMIT',target='VERTEX_COLORS'); a=np.empty(len(me.loops)*4,np.float32); me.color_attributes['kv'].data.foreach_get('color',a); lv=np.empty(len(me.loops),np.int32); me.loops.foreach_get('vertex_index',lv); vc=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',vc); KV[n]=(a.reshape(-1,4)[:,:3].copy(),cKDTree(vc.reshape(-1,3)[lv])); bpy.data.objects.remove(q)
    bpy.context.window.scene=S; print('kolory dań',len(KV),round(time.time()-T0),'s')
dania()
siatki={}; dg=bpy.context.evaluated_depsgraph_get()
def uvbox(P,N,spec):
    """P [t,3,3] wierzchołki obiektu, N [t,3] normalne ścian -> uv jak rzut skrzynkowy Cycles"""
    s=1/spec['bok']; R=np.array(__import__('mathutils').Euler(spec['rot']).to_matrix()); C=(P*s)@R.T; a=np.abs(N); ax=a.argmax(1); uv=np.empty(P.shape[:2]+(2,),np.float32)
    x,y,z=C[...,0],C[...,1],C[...,2]
    m=ax==0; sg=N[:,0]<0; uv[m,:,0]=np.where(sg[m,None],1-y[m],y[m]); uv[m,:,1]=z[m]
    m=ax==1; sg=N[:,1]>0; uv[m,:,0]=np.where(sg[m,None],1-x[m],x[m]); uv[m,:,1]=z[m]
    m=ax==2; sg=N[:,2]>0; uv[m,:,0]=np.where(sg[m,None],1-y[m],y[m]); uv[m,:,1]=x[m]
    return uv
def uvkafel(P,N,bok,wys):
    a=np.abs(N); ax=a.argmax(1); uv=np.empty(P.shape[:2]+(2,),np.float32); uv[...,0]=np.where((ax==0)[:,None],P[...,1],P[...,0]); uv[...,1]=np.where((ax==2)[:,None],P[...,1],P[...,2])
    u=uv/bok; r=rng.random((wys.max()+1,2)) if len(wys) else np.zeros((1,2)); return u+r[wys][:,None,:]
PLASKIE={'marmur biały','marmur czarny','onyks'}
def siatka(o):
    k=(o.original.data.name,len(o.modifiers)) if o.type=='MESH' else (o.name,0)
    if k in siatki: return siatki[k]
    me=o.to_mesh(); me.calc_loop_triangles(); n=len(me.loop_triangles)
    if n==0: siatki[k]=None; o.to_mesh_clear(); return None
    co=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',co); co=co.reshape(-1,3)
    lt=np.empty(n*3,np.int32); me.loop_triangles.foreach_get('loops',lt); vt=np.empty(n*3,np.int32); me.loop_triangles.foreach_get('vertices',vt); mi=np.empty(n,np.int32); me.loop_triangles.foreach_get('material_index',mi)
    cn=np.empty(len(me.loops)*3,np.float32); me.corner_normals.foreach_get('vector',cn); cn=cn.reshape(-1,3)
    P=co[vt].reshape(n,3,3); NN=cn[lt].reshape(n,3,3); fn=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]); L=np.linalg.norm(fn,axis=1,keepdims=True); fn/=np.maximum(L,1e-12)
    ul=me.uv_layers.active
    if ul: u=np.empty(len(me.loops)*2,np.float32); ul.uv.foreach_get('vector',u); U0=u.reshape(-1,2)[lt].reshape(n,3,2)
    else: U0=np.zeros((n,3,2),np.float32)
    e=vt.reshape(n,3); g=coo_matrix((np.ones(n*2),(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,2]])),shape=(len(co),len(co))); nw,lab=connected_components(g,False); wys=lab[e[:,0]]
    at=me.attributes.get('wys'); A=np.zeros((n,3),np.float32)
    if at and at.domain=='POINT': a=np.empty(len(co),np.float32); at.data.foreach_get('value',a); A=a[vt].reshape(n,3)
    ms=[s.material for s in o.material_slots]; ZOST=np.ones(n,bool)
    for i,m in enumerate(ms):
        f=LISCIE.get(nazwa(m)) if m else None
        if f is None: continue
        w=(mi==i) if len(ms)>1 else np.ones(n,bool); cnt=np.bincount(wys[w],minlength=nw); ist=cnt[cnt>0]; prog=max(np.median(ist)*6,40); los_=rng.random(nw); lisc=(cnt>0)&(cnt<=prog); wyrzuc=lisc&(los_>f)
        if lisc.sum()<30: continue
        sr=np.zeros((nw,3)); np.add.at(sr,wys[w],P[w].mean(1)); sr/=np.maximum(cnt,1)[:,None]; w2=w&lisc[wys]; P[w2]=sr[wys[w2]][:,None,:]+(P[w2]-sr[wys[w2]][:,None,:])*f**-.5; ZOST&=~(w&wyrzuc[wys])
    UV=U0.copy(); M=np.full(n,-1,np.int32); J=np.ones(n,np.float32); jas=1+(rng.random(nw)-.5)*.22
    for i,m in enumerate(ms):
        w=(mi==i) if len(ms)>1 else np.ones(n,bool)
        if m is None or not w.any(): continue
        q=nazwa(m)
        if q in CIECZ: continue
        M[w]=mat(q)
        if q in K:
            d=K[q]
            if 'rot' in d and q in BOX: UV[w]=uvbox(P[w],fn[w],d)
            else:
                UV[w]=uvkafel(P[w],fn[w],d['bok'],wys[w]*(0 if q in PLASKIE else 1))
                if q not in PLASKIE: J[w]=jas[wys[w]]
    KC=np.ones((n,3,3),np.float32); kv=KV.get((o.original.data.name,len(o.modifiers))) if o.type=='MESH' else None
    if kv is not None: KC=(kv[0][lt] if len(kv[0])==len(me.loops) else kv[0][kv[1].query(co[vt])[1]]).reshape(n,3,3)
    # wyspy wywrócone na lewą stronę (w Blenderze niewidoczne, w grze byłyby czarne)
    ce=np.zeros((nw,3)); np.add.at(ce,wys,P.mean(1)); ce/=np.maximum(np.bincount(wys,minlength=nw),1)[:,None]; q=P-ce[wys][:,None,:]; ob=np.bincount(wys,weights=np.einsum('ij,ij->i',q[:,0],np.cross(q[:,1],q[:,2]))/6,minlength=nw); po=np.bincount(wys,weights=L[:,0]/2,minlength=nw)
    zla=(ob<-.004*np.maximum(po,1e-12)**1.5)[wys]
    if zla.any():
        for X_ in(P,UV,KC): X_[zla]=X_[zla][:,::-1]
        A=A.copy(); A[zla]=A[zla][:,::-1]; NN[zla]=-NN[zla][:,::-1]; print('odwrócone',o.name,int(zla.sum()),'z',n)
    # normalne zgodne ze ścianą
    fn2=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]); zg=np.einsum('ij,ij->i',fn2,NN.sum(1))<0; NN[zg]=-NN[zg]
    ok=(M>=0)&(L[:,0]>1e-10)&ZOST; o.to_mesh_clear()
    r=dict(P=P[ok],N=NN[ok],U=UV[ok],M=M[ok],J=J[ok],A=A[ok],K=KC[ok]); siatki[k]=r; return r
OUT=collections.defaultdict(list); licz=collections.Counter()
for ins in dg.object_instances:
    o=ins.object; par=ins.parent.original if ins.is_instance else o.original
    if par.name not in want or par.hide_render or z_postacia(par): continue
    ko=par.instance_collection.name[2:] if par.type=='EMPTY' and par.instance_collection else None
    if not bierz(par,ko,None) or o.original.hide_render: continue
    if o.type not in('MESH','FONT'): continue
    s=siatka(o)
    if s is None or len(s['M'])==0: continue
    X=np.array(ins.matrix_world,np.float32); P=s['P']@X[:3,:3].T+X[:3,3]; NM=np.linalg.inv(X[:3,:3]).T.astype(np.float32); N=s['N']@NM.T; N/=np.maximum(np.linalg.norm(N,axis=2,keepdims=True),1e-9)
    if np.linalg.det(X[:3,:3])<0: P=P[:,::-1]; N=N[:,::-1]; U=s['U'][:,::-1]; A=s['A'][:,::-1]; KK=s['K'][:,::-1]
    else: U=s['U']; A=s['A']; KK=s['K']
    q=P.mean(1); w=want[par.name]; nz=(ko or o.original.name)
    if nz.startswith('donice palm'): z=q[:,0]<27.2
    else: z=np.ones(len(q),bool)
    kl=0 if (w in('BUDYNEK','TARAS') and ko is None) else 2 if DROBNE.search(nz) or 'butelka leży' in o.original.name or o.original.data.name.startswith('Circle') else 3 if w=='ZIELEŃ' or re.search('butelka',nz) is None and re.search('pachira|fern|calathea|anthurium|shrub|palma|oliwka',nz) else 1
    for k,v in(('P',P),('N',N),('U',U),('M',s['M']),('J',s['J']),('A',A),('K',KK)): OUT[k].append(v[z].astype(np.int16 if k=='M' else np.float32))
    OUT['C'].append(np.full(int(z.sum()),kl,np.uint8)); licz[(kl,nz)]+=int(z.sum())
D={k:np.concatenate(v) for k,v in OUT.items()}
# drzwi od ulicy: dwa środkowe skrzydła osobno (rozsuwa je gra)
q=D['P'].mean(1); mn=D['P'].min(1); mx=D['P'].max(1); w=(D['C']<2)&(mn[:,1]>9.88)&(mx[:,1]<10.12)&(mn[:,2]>.44)&(mx[:,2]<3.48)
l=w&(mn[:,0]>1.93)&(mx[:,0]<3.055)&(q[:,0]<3.02); p=w&(mn[:,0]>2.99)&(mx[:,0]<4.115)&~l; D['C'][l]=4; D['C'][p]=5; print('skrzydła',int(l.sum()),int(p.sum()),[MATY[i] for i in set(D['M'][l|p].tolist())])
# dwa stopnie od ulicy: próg lokalu jest 45 cm nad chodnikiem
def skrz(x0,x1,y0,y1,z0,z1,m):
    v=np.array([[x,y,z] for x in(x0,x1) for y in(y0,y1) for z in(z0,z1)],np.float32); f=[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(1,5,7,3)]; T=np.array([t for a,b,c,d in f for t in((a,b,c),(a,c,d))]); P=v[T]; n=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]); n/=np.linalg.norm(n,axis=1,keepdims=True); c=np.array([(x0+x1)/2,(y0+y1)/2,(z0+z1)/2]); od=np.einsum('ij,ij->i',n,P.mean(1)-c)<0; P[od]=P[od][:,::-1]; n[od]=-n[od]; k=len(P)
    return dict(P=P,N=np.repeat(n[:,None],3,1).astype(np.float32),U=uvbox(P,n,K[m]),M=np.full(k,mat(m),np.int16),J=np.ones(k,np.float32),A=np.zeros((k,3),np.float32),K=np.ones((k,3,3),np.float32),C=np.zeros(k,np.uint8))
for b in(skrz(.4,5.6,10.55,10.95,-.05,.30,'kamień tarasu'),skrz(.4,5.6,10.90,11.30,-.05,.15,'kamień tarasu')): D={k:np.concatenate([D[k],b[k]]) for k in D}
print('trójkąty',len(D['M']),round(time.time()-T0),'s'); print(licz.most_common(40)); print({k:sum(v for (a,b),v in licz.items() if a==k) for k in range(4)})
np.savez(G+'geo.npz',**D); json.dump(MATY,open(G+'maty.json','w'),ensure_ascii=False); print(len(MATY),MATY); print('zakres',D['P'].reshape(-1,3).min(0),D['P'].reshape(-1,3).max(0))
# ---- lampy ----
L=[]
for w in('BUDYNEK','TARAS','ZIELEŃ','ŚWIATŁA WNĘTRZA','ŚWIATŁA ZEWNĄTRZ'):
    for o in bpy.data.collections[w].all_objects:
        if o.type!='LIGHT' or o.hide_render: continue
        X=o.matrix_world; p=X.translation; d=o.data
        if abs(p.x)>32 or abs(p.y)>20: continue
        z=-(X.to_3x3()@Vector((0,0,1))).normalized(); ax=X.to_3x3()@Vector((1,0,0)); ay=X.to_3x3()@Vector((0,1,0)); t={'POINT':0,'SPOT':1,'AREA':2}[d.type]
        sx=getattr(d,'size',0) if t==2 else 0; sy=(d.size_y if t==2 and d.shape in('RECTANGLE','ELLIPSE') else sx)
        L.append([t,*p,*z,*(np.array(ax)*sx/2),*(np.array(ay)*sy/2),*(np.array(d.color)*d.energy),(d.spot_size/2 if t==1 else 0),(d.spot_blend if t==1 else 0),getattr(d,'shadow_soft_size',0) if t<2 else 0, (d.spread if t==2 else 0)])
np.savetxt(G+'lampy.txt',np.array(L),fmt='%.6g'); print('lampy',len(L))
