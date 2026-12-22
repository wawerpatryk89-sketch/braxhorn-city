# załoga -> Zaloga_<kto>.glb: szkielet z ruchem, twarz z używanymi kształtami, strój, włosy jako paski, rekwizyty z ruchem
from wspolne import *
from mathutils import Matrix,Vector,Euler
KTO=sys.argv[1]; K=json.load(open(G+'kafle_stroj.json')); K.update({k:v for k,v in json.load(open(G+'kafle.json')).items() if k=='skóra fartuch'})
REK={'kelner':['notes','pióro'],'barman':['shaker'],'szef kuchni':['gałązka'],'kucharka':['nóż'],'kelnerka':['taca']}.get(KTO,[])
N={'hostessa':193,'kelner':615,'gościni':615,'gość':615,'kelnerka':107,'barman':141,'szef kuchni':163,'kucharka':163}[KTO]
otworz(); S=bpy.context.scene; T0=time.time(); C=bpy.data.collections[KTO]; arm=bpy.data.objects[KTO+' szkielet']; msc=bpy.data.objects[KTO+' miejsce']; body=bpy.data.objects[KTO+' ciało']
S.frame_set(1); mw=msc.matrix_world.copy(); info=dict(kto=KTO,klatki=N,miejsce=list(mw.translation),obrot=mw.to_euler().z)
kor=next((b.name for b in arm.data.bones if b.parent is None),None); info['korzen']=kor; droga=[]
for f in range(1,N+1,2): S.frame_set(f); droga.append([round(v,4) for v in (arm.matrix_world@arm.pose.bones[kor].matrix).translation])
info['droga']=droga; S.frame_set(1)
# --- zostaje tylko ta postać i jej rekwizyty ---
lib=[]
def dzieci(o): return [o]+[y for x in o.children for y in dzieci(x)]
zost=set(x.name for x in C.objects)
prop=[]
for r in REK: e=bpy.data.objects[r]; prop.append(e); zost|=set(x.name for x in dzieci(e))
nowe=[]
for r in prop:
    for x in dzieci(r):
        if x.type=='EMPTY' and x.instance_collection:      # kieliszki na tacy
            for q in x.instance_collection.all_objects:
                if q.type!='MESH': continue
                o=bpy.data.objects.new(x.name+'|'+q.name,q.data.copy()); S.collection.objects.link(o); m=o.modifiers.new('r','DECIMATE'); m.ratio=.35; o.parent=r; o.matrix_world=x.matrix_world@Matrix.Translation(-x.instance_collection.instance_offset)@q.matrix_world; zost.add(o.name); nowe.append(o)
            zost.discard(x.name)
for o in list(bpy.data.objects):
    if o.name not in zost: bpy.data.objects.remove(o)
vl=bpy.context.view_layer
def aktywny(o,*r): [x.select_set(False) for x in list(bpy.context.selected_objects)]; [q.hide_set(False) for q in (o,*r)]; [q.select_set(True) for q in (o,*r)]; vl.objects.active=o
for o in list(bpy.data.objects): o.hide_viewport=False; o.hide_render=False
for o in nowe: aktywny(o); bpy.ops.object.modifier_apply(modifier='r')
msc.matrix_world=Matrix.Identity(4); vl.update()
# --- kształty twarzy użyte w ruchu ---
def krzywe(sk):
    ad=sk.animation_data if sk else None; a=ad.action if ad else None; w=set()
    if a:
        for l in a.layers:
            for st in l.strips:
                for b in st.channelbags:
                    for f in b.fcurves:
                        if '"' in f.data_path and max(abs(k.co[1]) for k in f.keyframe_points)>.02: w.add(f.data_path.split('"')[1])
    return w
uz=krzywe(body.data.shape_keys)
for o in [x for x in C.objects if x.type=='MESH' and x.data.shape_keys]:
    if o.data.users>1: o.data=o.data.copy()
    for k in list(o.data.shape_keys.key_blocks)[1:]:
        if k.name not in uz: o.shape_key_remove(k)
info['ksztalty']=sorted(uz)
# --- grubość fartucha i wygładzenie rękawów w siatce ---
for o in [x for x in C.objects if x.type=='MESH']:
    for m in list(o.modifiers):
        if m.type=='SOLIDIFY': aktywny(o); bpy.ops.object.modifier_apply(modifier=m.name)
        if m.type=='CORRECTIVE_SMOOTH':
            nv=len(o.data.vertices); am=next(x for x in o.modifiers if x.type=='ARMATURE'); rest=np.empty(nv*3,np.float32); o.data.vertices.foreach_get('co',rest); rest=rest.reshape(-1,3); suma=np.zeros((nv,3)); fr=range(8,N-4,16)
            wg=np.zeros((nv,len(arm.data.bones)),np.float32); bi={b.name:i for i,b in enumerate(arm.data.bones)}; gi={g.index:bi.get(g.name,-1) for g in o.vertex_groups}
            for v in o.data.vertices:
                for g in v.groups:
                    if gi.get(g.group,-1)>=0: wg[v.index,gi[g.group]]=g.weight
            wg/=np.maximum(wg.sum(1,keepdims=True),1e-6); A=np.array(arm.matrix_world.inverted()@o.matrix_world); Ai=np.linalg.inv(A)
            for f in fr:
                S.frame_set(f); dg=bpy.context.evaluated_depsgraph_get(); e=o.evaluated_get(dg).data; p=np.empty(nv*3,np.float32); e.vertices.foreach_get('co',p); p=p.reshape(-1,3)
                MB=np.array([np.array(arm.pose.bones[b.name].matrix@b.matrix_local.inverted()) for b in arm.data.bones]); M=np.einsum('vb,bij->vij',wg,MB); M=np.einsum('ij,vjk,kl->vil',Ai,M,A); q=np.concatenate([p,np.ones((nv,1),np.float32)],1); suma+=np.einsum('vij,vj->vi',np.linalg.inv(M),q)[:,:3]
            r2=suma/len(fr); print('rękaw',o.name,'średnie przesunięcie mm',np.linalg.norm((r2-rest)*np.array(o.matrix_world.to_scale()),axis=1).mean()*1000); o.data.vertices.foreach_set('co',r2.astype(np.float32).ravel()); o.data.update(); o.modifiers.remove(m); d=o.modifiers.new('r','DECIMATE'); d.ratio=.45; aktywny(o); bpy.ops.object.modifier_move_to_index(modifier='r',index=0); bpy.ops.object.modifier_apply(modifier='r')
S.frame_set(1)
# --- strój: rzut skrzynkowy tkanin ---
def uvbox(o,mi,d):
    me=o.data; ul=me.uv_layers.active or me.uv_layers.new(name='UVMap'); s=1/d['bok']; R=np.array(Euler(d['rot']).to_matrix())
    for p in me.polygons:
        if p.material_index!=mi: continue
        n=p.normal; a=max(range(3),key=lambda i:abs(n[i]))
        for l in p.loop_indices:
            x,y,z=R@(np.array(me.vertices[me.loops[l].vertex_index].co)*s); ul.data[l].uv=((1-y if n.x<0 else y),z) if a==0 else ((1-x if n.y>0 else x),z) if a==1 else ((1-y if n.z>0 else y),x)
KOL={}
for o in [x for x in bpy.data.objects if x.type=='MESH']:
    if o.data.users>1: o.data=o.data.copy()
    for i,s in enumerate(o.material_slots):
        m=s.material; n=re.sub(r'\.\d{3}$','',m.name)
        if n in K: uvbox(o,i,K[n]); nz=K[n]['plik']
        elif n.startswith(KTO+' '): nz=plik(n)
        else:
            nz='k_'+plik(n); p=principled(m); g=next((x for x in m.node_tree.nodes if x.type in('BSDF_GLASS',)),None); KOL[nz]=dict(kolor=list(p.inputs['Base Color'].default_value[:3]) if p else list(g.inputs[0].default_value[:3]) if g else [.5]*3,szorst=p.inputs['Roughness'].default_value if p else .05,metal=p.inputs['Metallic'].default_value if p else 0.,szklo=p is None)
        x=bpy.data.materials.get('G|'+nz) or bpy.data.materials.new('G|'+nz); x.use_nodes=False; s.material=x
        s.link='DATA'
# --- włosy: co któreś pasmo jako płaski pasek z rysunkiem kilku włosów ---
CEL={'hostessa':9000,'gościni':9000,'kelnerka':9000,'kucharka':4500,'kelner':9000,'gość':9000}.get(KTO,0); rng=np.random.default_rng(3); arm.data.pose_position='REST'; vl.update(); VV=[];FF=[];UU=[];CC=[]; ile=0
for o in [x for x in C.objects if x.type=='CURVES']:
    if not CEL: continue
    c=o.data; n=len(c.points); p=np.empty(n*3,np.float32); c.attributes['position'].data.foreach_get('vector',p); p=p.reshape(-1,3); f=np.array([x.first_point_index for x in c.curves]+[n]); ra=np.empty(n,np.float32); c.attributes['radius'].data.foreach_get('value',ra); od=np.empty(len(f)-1,np.float32); c.attributes['odcien'].data.foreach_get('value',od)
    X=np.array(arm.matrix_world.inverted()@o.matrix_world); p=p@X[:3,:3].T+X[:3,3]; sk=np.linalg.norm(X[:3,0]); br=not o.name.endswith(' 0') and len(c.curves)<1200
    nk=len(f)-1; w=np.arange(nk) if br else rng.choice(nk,min(nk,int(CEL*(1 if len(c.curves)>20000 else .55))),replace=False); srod=p.mean(0); dl=np.array([np.linalg.norm(np.diff(p[f[i]:f[i+1]],axis=0),axis=1).sum() for i in w]); med=np.median(dl)
    for i,d in zip(w,dl):
        q=p[f[i]:f[i+1]]; m=max(3,min(7,2+int(len(q)/2.5))) if not br else 5; t=np.linspace(0,len(q)-1,m); a=np.floor(t).astype(int); b=np.minimum(a+1,len(q)-1); z=q[a]+(q[b]-q[a])*(t-a)[:,None]
        st=np.gradient(z,axis=0); st/=np.maximum(np.linalg.norm(st,axis=1,keepdims=True),1e-9); no=z-srod; no-=st*(no*st).sum(1,keepdims=True); no/=np.maximum(np.linalg.norm(no,axis=1,keepdims=True),1e-9); bok=np.cross(st,no); kr=rng.normal(0,.35); bok=bok*np.cos(kr)+no*np.sin(kr)
        szer=(.055 if br else .42)*sk*(np.linspace(1,.55,m)); szer=szer*(1 if br else (.7+.6*rng.random())); k0=sum(len(v) for v in VV) if False else ile; L_=z-bok*szer[:,None]*.5; P_=z+bok*szer[:,None]*.5; VV.append(np.stack([L_,P_],1).reshape(-1,3)); u0=(rng.integers(0,4))/4; vv=np.linspace(0,1,m)
        UU.append(np.stack([np.stack([np.full(m,u0+.01),vv],1),np.stack([np.full(m,u0+.24),vv],1)],1).reshape(-1,2)); CC.append(np.full(m*2,np.clip(.5+od[i],0,1)))
        FF.extend([(ile+2*j,ile+2*j+1,ile+2*j+3,ile+2*j+2) for j in range(m-1)]); ile+=2*m
if ile:
    V=np.concatenate(VV); UV=np.concatenate(UU); CO=np.concatenate(CC); me=bpy.data.meshes.new('włosy'); me.from_pydata(V.tolist(),[],FF); lo=np.empty(len(me.loops),np.int32); me.loops.foreach_get('vertex_index',lo); ul=me.uv_layers.new(name='UVMap'); ul.data.foreach_set('uv',UV[lo].ravel().astype(np.float32)); ca=me.color_attributes.new('COLOR_0','BYTE_COLOR','POINT'); ca.data.foreach_set('color',np.stack([CO,CO,CO,np.ones_like(CO)],1).ravel().astype(np.float32))
    no=V-V.mean(0); no/=np.linalg.norm(no,axis=1,keepdims=True); me.normals_split_custom_set_from_vertices(no.tolist())
    h=bpy.data.objects.new(KTO+' włosy',me); S.collection.objects.link(h); h.parent=arm; h.matrix_parent_inverse=Matrix.Identity(4); x=bpy.data.materials.new('G|'+plik(KTO)+'_wlosy'); me.materials.append(x); g=h.vertex_groups.new(name='Bip01 Head'); g.add(range(len(V)),1,'REPLACE'); a=h.modifiers.new('szkielet','ARMATURE'); a.object=arm
arm.data.pose_position='POSE'
hm=next((s for s in [0]),0)
for o in [x for x in bpy.data.objects if x.type=='CURVES']: bpy.data.objects.remove(o)
# --- łączenie: twarz (kształty) i strój (bez kształtów) ---
B=[x for x in arm.children if x.type=='MESH']; tw=[x for x in B if x.data.shape_keys]; ub=[x for x in B if not x.data.shape_keys]
for o in B:
    if not o.data.uv_layers: o.data.uv_layers.new(name='UVMap')
    for u in list(o.data.uv_layers): u.name='UVMap' if u.active else u.name
    o.data.uv_layers.active.name='UVMap'
aktywny(body,*[x for x in tw if x!=body]); bpy.ops.object.join(); body.name='Twarz'
if ub:
    for o in ub:
        if 'COLOR_0' not in o.data.color_attributes: ca=o.data.color_attributes.new('COLOR_0','BYTE_COLOR','POINT'); ca.data.foreach_set('color',np.tile(np.array([.5,.5,.5,1],np.float32),len(o.data.vertices)))
    aktywny(ub[0],*ub[1:]); 
    if len(ub)>1: bpy.ops.object.join()
    vl.objects.active.name='Stroj'
S.frame_start=1; S.frame_end=N; S.render.fps=30; aktywny(msc,*[x for x in bpy.data.objects if x!=msc])
f=G+'Zaloga_'+plik(KTO)+'.glb'
bpy.ops.export_scene.gltf(filepath=f,export_format='GLB',use_selection=True,export_apply=False,export_yup=True,export_image_format='NONE',export_animations=True,export_animation_mode='ACTIVE_ACTIONS',export_force_sampling=True,export_frame_range=True,export_optimize_animation_size=True,export_skins=True,export_influence_nb=4,export_morph=True,export_morph_normal=False,export_morph_animation=True,export_try_sparse_sk=False,export_tangents=True,export_cameras=False,export_lights=False,export_extras=False,export_vertex_color='NAME',export_vertex_color_name='COLOR_0',export_materials='EXPORT',export_def_bones=False)
info['kolory']=KOL; json.dump(info,open(G+'zaloga_'+plik(KTO)+'.json','w'),ensure_ascii=False)
b=open(f,'rb').read(); n=int.from_bytes(b[12:16],'little'); g=json.loads(b[20:20+n]); print(KTO,'MB',round(len(b)/1e6,1),'siatki',[(m['name'],[(g['materials'][p['material']]['name'],g['accessors'][p['indices']]['count']//3,len(p.get('targets',[])),'COLOR_0' in p['attributes']) for p in m['primitives']]) for m in g['meshes']],'klipy',[(a.get('name'),len(a['channels'])) for a in g.get('animations',[])],'kształty',len(uz),'droga',droga[0],droga[-1],round(time.time()-T0),'s')
