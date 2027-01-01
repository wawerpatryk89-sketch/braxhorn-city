import sys; sys.path.insert(0,'/home/claude/src')
from unity_mat import *; from scene import *; import unity_mat as UM, json, shutil
FB=U+'/Modele'; DJ=U+'/Dane'
CO=sys.argv[1]
if CO=='start':
    for p in(FB,DJ,TX): shutil.rmtree(p,ignore_errors=True); os.makedirs(p)
    sys.exit()
UM.cache_load(); outside.scatter=lambda *a,**k:None
if CO.startswith('dom'): ID=int(CO[3:]); E=build(units=(ID,),outdoors=False)
else: E=build(units=(),outdoors=True)
S_=bpy.context.scene; dg=bpy.context.evaluated_depsgraph_get(); bpy.context.view_layer.update()
g=house.G
# ---- uproszczone kolizje domu (lokalnie, typ A)
kol=plain('KOLIZJA','#ff00ff',1)
def kolizje():
    b=MB(); b.prism([(1.42,0),(5.72,3.0),(5.72,2.72),(1.84,0)],.12,1.12,kol,plane='yz'); b.prism([(1.72,0),(5.70,0),(5.70,3.95),(1.72,1.05)],1.06,1.11,kol,plane='yz'); b.box(1.10,2.7,2.95,1.17,5.70,4.0,kol,c=0); b.box(.55,11.33,0,2.25,11.40,2.42,kol,c=0); [b.box(a,11.50,3.0,c,11.525,4.03,kol,c=0) for a,c in house.RWU]; b.box(2.50,.14,0,2.74,.23,2.38,kol,c=0); return b.data('KOL_dom')
km=kolizje()
for i,e in enumerate(E): o=bpy.data.objects.new(f'KOL_dom {i+1}',km); bpy.data.collections['1 Budynek A'].objects.link(o); o.parent=e
bpy.context.view_layer.update()
# ---- atlasy odcieni (wspólne dla wszystkich przebiegów)
AT=W+'/atlas.json'
if CO=='otoczenie0':
    for n in CELL:
        c=[]
        for me in bpy.data.meshes:
            if n in [m.name for m in me.materials if m] and 'Col' in me.color_attributes:
                a=np.empty(len(me.loops)*4,np.float32); me.color_attributes['Col'].data.foreach_get('color',a); mi=np.empty(len(me.polygons),int); me.polygons.foreach_get('material_index',mi); lt=np.empty(len(me.polygons),int); me.polygons.foreach_get('loop_total',lt); k=[m.name if m else '' for m in me.materials].index(n); c.append(a.reshape(-1,4)[np.repeat(mi,lt)==k][::96,:3])
        atlas_bins(n,np.concatenate(c)); print('atlas',n,len(ATL[n]))
    
    json.dump({k:v.tolist() for k,v in ATL.items()},open(AT,'w')); sys.exit()
for k,v in json.load(open(AT)).items(): ATL[k]=np.array(v)
# ---- siatki
CM={}; EM={}
def emat(m):
    s=spec(m)
    if s['n'] not in EM: q=bpy.data.materials.new('U_'+s['n']); EM[s['n']]=q
    return EM[s['n']]
LIM=1600
def conv(me,mats,mir):
    key=(me.name,tuple(m.name if m else '' for m in mats),mir)
    if key in CM: return CM[key]
    src=me; ph_=('|' in me.name)
    if ph_ and len(me.polygons)>LIM:
        bb=np.array([v.co[:] for v in me.vertices]); dm=float((bb.max(0)-bb.min(0)).max()); lim=13000 if 'leaves' in me.name else 1800 if any(k in me.name for k in('dirt','pebbles','ground')) else (1600 if dm<.22 else 3000 if dm<.6 else 5500)
        if len(me.polygons)>lim: o=bpy.data.objects.new('d',me); S_.collection.objects.link(o); d=o.modifiers.new('d','DECIMATE'); d.ratio=lim/len(me.polygons); dd=bpy.context.evaluated_depsgraph_get(); dd.update(); src=bpy.data.meshes.new_from_object(o.evaluated_get(dd)); bpy.data.objects.remove(o)
    nl,nf=len(src.loops),len(src.polygons); V=np.empty(len(src.vertices)*3,np.float32); src.vertices.foreach_get('co',V); V=V.reshape(-1,3); Lv=np.empty(nl,np.int32); src.loops.foreach_get('vertex_index',Lv); lt=np.empty(nf,np.int32); src.polygons.foreach_get('loop_total',lt); mi=np.empty(nf,np.int32); src.polygons.foreach_get('material_index',mi); mi=np.minimum(mi,max(len(mats)-1,0)); uv=np.zeros(nl*2,np.float32)
    if src.uv_layers: src.uv_layers[0].uv.foreach_get('vector',uv)
    uv=uv.reshape(-1,2).astype(float); N=np.empty(nl*3,np.float32); src.corner_normals.foreach_get('vector',N); N=N.reshape(-1,3); lm=np.repeat(mi,lt); col=None
    for i,m in enumerate(mats):
        if not m: continue
        s=lm==i
        if not s.any(): continue
        if m.name in CELL:
            a=np.empty(nl*4,np.float32); src.color_attributes['Col'].data.foreach_get('color',a); a=a.reshape(-1,4)[s][:,:3]; u=uv[s].reshape(-1,96,2); c=a.reshape(-1,96,3)[:,0]; k=((c[:,None]-ATL[m.name][None])**2).sum(2).argmin(1); u=u-u.min(1,keepdims=True); cs=CELL[m.name]; ex=u.max(1,keepdims=True); off=(np.clip(cs-ex,0,None))*np.random.default_rng(1).random((len(u),1,2)); u=(np.minimum((u+off)/cs,1)*.94+.03)/3; u[...,0]+=(k%3)[:,None]/3; u[...,1]+=(k//3)[:,None]/3; uv[s]=u.reshape(-1,2)
        else:
            f=uvfun(m.name)
            if f: uv[s]=f(uv[s])
    st=np.concatenate([[0],np.cumsum(lt)[:-1]])
    if mir:
        V=V*[-1,1,1]; N=N*[-1,1,1]; rep=np.repeat(st,lt); pos=np.arange(nl)-rep; ix=rep+np.repeat(lt,lt)-1-pos; Lv=Lv[ix]; uv=uv[ix]; N=N[ix]
    q=bpy.data.meshes.new(asc(me.name)+('_M' if mir else '')); q.vertices.add(len(V)); q.vertices.foreach_set('co',V.ravel().astype(np.float32)); q.loops.add(nl); q.loops.foreach_set('vertex_index',Lv); q.polygons.add(nf); q.polygons.foreach_set('loop_start',st.astype(np.int32)); q.polygons.foreach_set('material_index',mi); q.polygons.foreach_set('use_smooth',np.ones(nf,bool))
    for m in mats: q.materials.append(emat(m) if m else None)
    u=q.uv_layers.new(name='UV'); u.uv.foreach_set('vector',uv.ravel().astype(np.float32)); q.update(calc_edges=True); q.normals_split_custom_set(N)
    bm=bmesh.new(); bm.from_mesh(q)
    big=[f for f in bm.faces if len(f.verts)>4]
    del bm
    # triangulacja z zachowaniem normalnych
    o=bpy.data.objects.new('t',q); S_.collection.objects.link(o); t=o.modifiers.new('t','TRIANGULATE'); t.min_vertices=5; dd=bpy.context.evaluated_depsgraph_get(); dd.update(); z=bpy.data.meshes.new_from_object(o.evaluated_get(dd)); z.name=q.name; bpy.data.objects.remove(o); CM[key]=z; return z
def tris(me): return sum(len(p.vertices)-2 for p in me.polygons)
CNT={}
def uniq(n): n=asc(n)[:46]; CNT[n]=CNT.get(n,0)+1; return f'{n}_{CNT[n]}'
NOCOL=('Trawa','Firana','Zaslony','Dywan','Chodnik','Galazki','Pled','Koldra','Poduszka','Recznik','Szalik','Narzuta','Girland','Oczka','Obraz','Szyna','Malunek','Woda','Zywoplot','Okladka','Strumien','Prysznic','Folia','Szyby','Drobiazgi','Dekoracje','Ksiazki','Talerz','Lampa_wisz','Lampa_nad','Lampka_nocna','Zastawa','Zawartosc','Mrozonki','hanging','Oswietlenie')
def wezel(o,M,items,rodz=None,grupa=''):
    """obiekt Blendera -> wpis + obiekt eksportowy"""
    mir=M.determinant()<0; M2=M@Matrix.Diagonal((-1,1,1,1)) if mir else M; n=uniq(o.name.split('|')[-1] if '|' not in o.name else o.name.split('|')[0]); e=dict(n=n,r=rodz or '',typ=o.get('typ') or '',k=''); pr={k:o[k] for k in o.keys() if k not in('typ','_RNA_UI')}
    if o.type=='EMPTY': ob=bpy.data.objects.new(n,None)
    else:
        mats=[s.material for s in o.material_slots] or [None]; me=conv(o.data,mats,mir); ob=bpy.data.objects.new(n,me); sp=[spec(m) for m in mats if m]
        if any(s.get('lamp') for s in sp) and not pr.get('grupa'): pr['grupa']=grupa
        if n.startswith('KOL_'): e['k']='m'; e['ukryj']=1
        elif e['typ'] in('woda','prysznic','jacuzzi'): e['k']='n'
        elif e['typ'] in('zawias','przesuw','brama','wlacznik','kran','splukiwanie','tv','monitor','pole','sterownik','hustawka','lampa'): e['k']='b'
        elif e['typ']=='rekwizyt': e['k']='s' if pr.get('kula') else 'w'
        elif any(n.startswith(asc(x)) for x in NOCOL): e['k']='n'
        else:
            d=o.dimensions; e['k']='n' if max(d)<.10 else ('b' if tris(me)>9000 and '|' in o.data.name else 'm')
    S_.collection.objects.link(ob); ob.matrix_world=M2; 
    # osie ruchu w układzie modelu
    if 'os' in pr:
        a=Vector(pr.pop('os')); P=M@Matrix(o.matrix_basis).inverted() if o.type!='X' else M
        R3=P.to_3x3(); d=R3.determinant(); e['os']=[float(x) for x in ((R3@a).normalized()*(1 if e['typ'] in('przesuw','splukiwanie') or d>0 else -1))]
        if e['typ']=='przesuw': e['skala']=float((R3@a).length/max(a.length,1e-6))
    if e['typ'] in('siad','lez','lustro','rower'):
        M3=M.to_3x3(); f=(M3@Vector((1,0,0) if e['typ']=='rower' else (0,-1,0))).normalized(); e['przod']=list(f); c=M.translation if not pr.get('sr') else M@Vector(np.mean([v[:] for v in o.bound_box],0)); z0=M.translation.z; e['pkt']=[c.x,c.y,z0]
        if o.type=='MESH': bb=np.array([v[:] for v in o.bound_box]); e['szer']=float(bb[:,0].max()-bb[:,0].min())
    for k,v in pr.items():
        if k in('trawa',): continue
        e[k]=(v if isinstance(v,(int,float,str)) else list(v))
    if e.get('wys') is not None: pass
    if e.get('grupa'): e['grupa']=asc(e['grupa'])
    items.append(e); return ob,n
def eksport(plik,obs):
    for q,(p) in {'ORIENT_O':(0,0,0),'ORIENT_X':(1,0,0),'ORIENT_Y':(0,1,0),'ORIENT_Z':(0,0,1)}.items(): e=bpy.data.objects.get(q) or bpy.data.objects.new(q,None); e.location=p; (S_.collection.objects.link(e) if e.name not in S_.collection.objects else None); obs.append(e)
    bpy.context.view_layer.update(); bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{FB}/{plik}.fbx',use_selection=True,object_types={'MESH','EMPTY'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',bake_space_transform=False,use_mesh_modifiers=False,mesh_smooth_type='OFF',use_tspace=False,add_leaf_bones=False,bake_anim=False,path_mode='STRIP',embed_textures=False)
    for o in obs:
        if not o.name.startswith('ORIENT'): bpy.data.objects.remove(o)
LT=[]
def swiatlo(o,M,items):
    l=o.data; p=M.translation; d=-(M.to_3x3()@Vector((0,0,1))).normalized(); z=.22 if l.type=='AREA' and l.size>.2 else 0
    items.append(dict(typ=dict(POINT=0,SPOT=1,AREA=2)[l.type],n=asc(o.name),p=[p.x,p.y,p.z-z],d=[d.x,d.y,d.z],moc=float(o.get('moc',l.energy)),kol=srgb(np.array(l.color[:])).tolist(),kat=float(math.degrees(l.spot_size)) if l.type=='SPOT' else 0.,grupa=o.get('grupa',''),start=int(o.get('start',1))))
def zbierz(objs,X,plik,grupaf,extra=None):
    """X: macierz przeniesienia do układu lokalnego modelu"""
    CNT.clear(); it=[];li=[];obs=[]; mp={}
    for o in objs:
        if o.type=='LIGHT':
            g_=asc(grupaf(o)); n0=len(li); swiatlo(o,X@o.matrix_world,li); li[n0]['grupa']=asc(li[n0]['grupa']) or g_; continue
        if o.type=='EMPTY' and o.get('typ')!='lustro': continue
        if o.type not in('MESH','FONT','EMPTY'): continue
        if o.type=='FONT': me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); q=bpy.data.objects.new(o.name,me); S_.collection.objects.link(q); q.matrix_world=o.matrix_world; bpy.context.view_layer.update(); o=q
        rd=o.parent if (o.parent and o.parent in mp) else None; ob,n=wezel(o,X@o.matrix_world,it,mp[rd][1] if rd else None,asc(grupaf(o))); mp[o]=(ob,n); obs.append(ob)
        if rd: mw=ob.matrix_world.copy(); ob.parent=mp[rd][0]; bpy.context.view_layer.update(); ob.matrix_world=mw
    t=sum(tris(o.data) for o in obs if o.type=='MESH'); js=dict(model=plik,wezly=it,swiatla=li); js.update(extra or {}); json.dump(js,open(f'{DJ}/{plik}.json','w'),ensure_ascii=False); eksport(plik,obs); print(plik,'węzły',len(it),'światła',len(li),'trójkąty',t,round(os.path.getsize(f'{FB}/{plik}.fbx')/1e6,1),'MB',flush=True)
def kolekcja(o): return o.users_collection[0].name
C_=bpy.data.collections; byname=lambda c:[o for o in C_[c].all_objects]
def porzadek(l): # rodzice przed dziećmi
    dep=lambda o:0 if not o.parent else 1+dep(o.parent); return sorted(l,key=dep)
for i in ([ID] if CO.startswith('dom') else []):
    seg=E[i]; pod=lambda o:(o is seg) or (o.parent is not None and pod(o.parent)); w=[o for o in byname('1 Budynek A')+byname('1a Front (segmenty)') if o is not seg and pod(o)]; r=[c for c in C_['2 Wnętrza'].children if c.name.startswith(f'Segment {i+1} ')][0]; w+=[o for o in r.all_objects if pod(o)]
    # światło otwarcia drzwi startowych: eksport w pozycji zamkniętej
    for o in w:
        if o.get('start') and o.get('typ')=='zawias': o.rotation_mode='AXIS_ANGLE'; o.rotation_axis_angle=(0,0,0,1)
    bpy.context.view_layer.update(); X=Matrix.Translation((-i*6.5,0,0)); zbierz(porzadek(w),X,f'Dom_{i+1}',lambda o:('elewacja' if kolekcja(o) in('1 Budynek A','1a Front (segmenty)') else kolekcja(o)),dict(poz=[i*6.5,0,0]))
if CO=='otoczenie':
    zbierz([o for o in byname('1 Budynek A') if not any(o is e or (o.parent and o.parent is e) for e in E)],Matrix(),'Budynek_wspolny',lambda o:'elewacja',dict(poz=[0,0,0]))
    trawa=[]
    for o in bpy.data.objects:
        if o.get('trawa'): q_=json.loads(o['trawa']); q_['r']=sum(q_['r'],[]); q_['h']=sum(q_['h'],[]); trawa.append(q_)
    for i in range(4): zbierz(porzadek([o for o in byname(f'Ogródek {i+1}')]),Matrix.Translation((-i*6.5,0,0)),f'Ogrod_{i+1}',lambda o,i=i:f'ogrod_{i+1}',dict(poz=[i*6.5,0,0]))
    b=MB(); b.box(-60,-60,-1,95,60,-.055,kol,c=0); q=b.obj('KOL_teren',C_['3 Teren i ulica']); bpy.context.view_layer.update()
    zbierz(porzadek([o for o in byname('3 Teren i ulica')]),Matrix(),'Otoczenie',lambda o:'latarnie',dict(poz=[0,0,0]))
    # sąsiedni budynek: scalona, zamknięta bryła
    def scal(objs,nm):
        obs=[]; me=[]
        for o in objs:
            if o.type!='MESH' or o.name.startswith(('KOL_','Schody','Ściany wewn','Drzwi i listwy')) or o.get('typ') in('wlacznik',): continue
            if o.get('typ')=='zawias' and 'Drzwi' in o.name and 'wejściowe' not in o.name: continue
            M=o.matrix_world; mir=M.determinant()<0; c=conv(o.data,[s.material for s in o.material_slots],mir).copy(); c.transform(M@Matrix.Diagonal((-1,1,1,1)) if mir else M); ob=bpy.data.objects.new('x',c); S_.collection.objects.link(ob); obs.append(ob)
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active=obs[0]; bpy.ops.object.join(); j=bpy.context.view_layer.objects.active; j.name=nm; return j
    j=scal(byname('1 Budynek A')+byname('1a Front (segmenty)'),'Budynek_sasiedni'); json.dump(dict(model='Budynek_sasiedni',wezly=[dict(n='Budynek_sasiedni',r='',typ='',k='m',grupa='elewacja')],swiatla=[],poz=[0,0,0]),open(f'{DJ}/Budynek_sasiedni.json','w')); print('sąsiad',tris(j.data)); eksport('Budynek_sasiedni',[j])
    # rośliny
    PLG=plants.build_game(); inv={plants.PL[k].name:k for k in plants.PL}; obs=[]; rl=[]
    for k,(a,b_) in PLG.items():
        for L,m in((0,a),(1,b_)):
            if m is None: continue
            z=conv(m,list(m.materials),False); ob=bpy.data.objects.new(f'{k}__L{L}',z); S_.collection.objects.link(ob); obs.append(ob)
        bb=PL_=None; v=np.array([x.co for x in a.vertices]); rl.append(dict(k=k,lod1=int(b_ is not None),h=float(v[:,2].max()),r=float(np.percentile(np.hypot(v[:,0],v[:,1]),95)),t0=tris(a),t1=tris(b_) if b_ else 0,kol='pien' if k in('klon','klon_z','lipa','grab') else 'pudlo' if k.startswith('zyw') else ''))
    pl=[]
    for o in C_['5 Zieleń'].all_objects:
        if o.type=='MESH' and o.data.name in inv: M=o.matrix_world; pl.append(dict(k=inv[o.data.name],p=list(M.translation),z=float(M.to_euler().z),s=list(M.to_scale())))
    print('rośliny',[(q['k'],q['t0'],q['t1']) for q in rl],'sztuk',len(pl)); eksport('Rosliny',obs)
    bud=[dict(p=[33.2,-.9,0],z=0.),dict(p=[30,-25,0],z=math.pi),dict(p=[-4,-25,0],z=math.pi)]
    json.dump(dict(rosliny=rl,sztuki=pl,trawa=trawa,sasiedzi=bud),open(f'{DJ}/Uklad.json','w'),ensure_ascii=False)
    
json.dump(dict(materialy=list(UM.OUT.values())),open(f'{W}/mat_{CO}.json','w'),ensure_ascii=False)
if CO=='otoczenie':
    MA={}
    for c in('dom0','dom1','dom2','dom3','otoczenie'):
        for q in json.load(open(f'{W}/mat_{c}.json'))['materialy']: MA[q['n']]=q
    json.dump(dict(materialy=list(MA.values())),open(f'{DJ}/Materialy.json','w'),ensure_ascii=False,indent=0)
    for c in('gory','abstrakcja','luki'): Image.open(f'{W}/art/{c}.jpg').convert('RGB').resize((1024,576)).save(f'{TX}/TV_{c}.jpg',quality=92)
    print('materiały',len(MA),'tekstury',len(os.listdir(TX)),round(sum(os.path.getsize(TX+'/'+f) for f in os.listdir(TX))/1e6),'MB')
