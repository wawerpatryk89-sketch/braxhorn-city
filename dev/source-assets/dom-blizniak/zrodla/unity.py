# Eksport bliźniaka do glTF pod Unity (wspólny folder textures, UV przeliczone na kafle, kolory policzone do map)
import sys,os,json,math; sys.path.insert(0,'/home/claude/scripts')
import bpy,bmesh,numpy as np
from mathutils import Matrix,Vector
from PIL import Image
R='/home/claude/braxhorn-city/dev/source-assets/dom-blizniak/'; bpy.ops.wm.open_mainfile(filepath=R+'Dom_blizniak.blend')
import lib,mats,garden
PAR={}; before=set(bpy.data.materials)
def rec(name,tex,size,tint=None,sat=1,val=1,nstr=1,rmul=1,radd=0,rot=0,grain=False,island=0,macro=0,mscale=.35,metal=0,coat=0,sheen=0,exts=('diff','nor','rough'),gamma=1,tintmode=''): PAR[name]=dict(tex=tex,size=size,tint=tint or (1,1,1),sat=sat,val=val,nstr=nstr,rmul=rmul,radd=radd,exts=exts,gamma=gamma)
mats.pbr=garden.pbr=rec; mats.make(); garden.extra_mats()
for m in set(bpy.data.materials)-before: bpy.data.materials.remove(m)
# ---- mapy koloru
os.makedirs(R+'textures/kolor',exist_ok=True); G={}
for n,p in PAR.items(): G.setdefault((p['tex'],p['sat'],p['gamma'],p['val'] if p['gamma']!=1 else 1),[]).append(n)
lin=lambda c: np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4); srgb=lambda c: np.where(c<=.0031308,c*12.92,1.055*np.clip(c,1e-9,None)**(1/2.4)-.055)
used=set()
COL={}
def need(names):
    global used; used|=names
def bake(key,names):
    tex,sat,gam,vg=key; names=[n for n in names if n in used]
    if not names: return
    f={n:tuple(t*(PAR[n]['val'] if gam==1 else 1) for t in PAR[n]['tint']) for n in names}; k=max(max(v) for v in f.values())
    if sat==1 and gam==1 and k<=1:
        for n in names: COL[n]=(f'textures/{tex}_diff_4k.jpg',f[n])
        return
    im=Image.open(R+f'textures/{tex}_diff_4k.jpg').convert('RGB'); a=lin(np.asarray(im,np.float32)/255).astype(np.float32)
    mx=a.max(-1,keepdims=True); a=mx+(a-mx)*min(sat,1.0)   # HSV: nasycenie przy stałej wartości
    if gam!=1: a=np.clip(a*vg,0,None)**gam
    k=max(k,.02); a=np.clip(a*k,0,1); out=(srgb(a)*255+.5).astype(np.uint8); nm=f'textures/kolor/{tex}_s{int(sat*100)}_g{int(gam*100)}_v{int(vg*100)}_4k.jpg'
    (Image.fromarray(out[...,0]) if sat==0 else Image.fromarray(out)).save(R+nm,quality=80,optimize=True,progressive=True)
    for n in names: COL[n]=(nm,tuple(c/k for c in f[n]))
# ---- wybór obiektów
C=bpy.data.collections; zone=lambda o,c: o.name in C[c].all_objects
SKIP=('Jezdnia','Chodnik','Krawezniki','Teren','Trawnik_','Sasiad','Kula_','Hortensja','Trawa_ozd','Lawenda','Krzew','Mlody','Bukszpan_','Drzewo')
def objs(c): return [o for o in C[c].all_objects if o.type in('MESH','FONT') and not o.name.startswith(SKIP) and not any(m.type=='NODES' for m in o.modifiers)]
MOD={'Dom_01_Bryla':['Bryla_lewa','Bryla_prawa','Dach'],'Dom_02_Wnetrze':[c.name for c in C['WNETRZE_LEWE'].children]+[c.name for c in C['WNETRZE_PRAWE'].children],'Dom_03_Podworko':['Nawierzchnie_trawnik','Ogrodzenie_bramy','Patio_tarasy','Rosliny']}
# trawnik działki jako płaska siatka (bez źdźbeł)
mb=lib.MB('Dzialka_trawa',C['Nawierzchnie_trawnik']); lib.M.update({m.name:m for m in bpy.data.materials}); mb.add([(-15.5,-11.05,-.02),(15.5,-11.05,-.02),(15.5,27,-.02),(-15.5,27,-.02)],[(0,1,2,3)],'trawa_podloze'); mb.done(origin=(0,0,0))
O={m:[o for c in cs for o in objs(c)] for m,cs in MOD.items()}; allo=[o for v in O.values() for o in v]
need({s.material.name for o in allo for s in o.material_slots if s.material})
for k,v in G.items(): bake(k,v)
print('mapy koloru',len({c[0] for c in COL.values() if 'kolor/' in c[0]}),flush=True)
# ---- materiały standardowe
def image(path,nc):
    i=bpy.data.images.load(R+path,check_existing=True); i.colorspace_settings.name='Non-Color' if nc else 'sRGB'; return i
def std(m,col,col_f,nor=None,nstr=1,rough=None,rf=1.0):
    nt=m.node_tree; nt.nodes.clear(); N=nt.nodes;L=nt.links; out=N.new('ShaderNodeOutputMaterial'); b=N.new('ShaderNodeBsdfPrincipled'); L.new(b.outputs[0],out.inputs[0]); b.inputs['Metallic'].default_value=0
    t=N.new('ShaderNodeTexImage'); t.image=image(col,False); x=N.new('ShaderNodeMix'); x.data_type='RGBA'; x.blend_type='MULTIPLY'; x.inputs[0].default_value=1; L.new(t.outputs[0],x.inputs[6]); x.inputs[7].default_value=(*[min(1,c) for c in col_f],1); L.new(x.outputs[2],b.inputs['Base Color'])
    if rough:
        r=N.new('ShaderNodeTexImage'); r.image=image(rough,True); s=N.new('ShaderNodeSeparateColor'); L.new(r.outputs[0],s.inputs[0]); L.new(s.outputs[1],b.inputs['Roughness'])
    else: b.inputs['Roughness'].default_value=rf
    if nor:
        n=N.new('ShaderNodeTexImage'); n.image=image(nor,True); q=N.new('ShaderNodeNormalMap'); q.inputs[0].default_value=nstr; L.new(n.outputs[0],q.inputs[1]); L.new(q.outputs[0],b.inputs['Normal'])
for n in sorted(used):
    m=bpy.data.materials[n]
    if n in PAR:
        p=PAR[n]; t=p['tex']; flat=p['rmul']==0 or 'rough' not in p['exts']; std(m,COL[n][0],COL[n][1],f'textures/{t}_nor_4k.jpg' if 'nor' in p['exts'] else None,p['nstr'],None if flat else f'textures/{t}_rough_4k.jpg',p['radd'] if p['rmul']==0 else .5)
    elif n in('szyba','szklo','szklo_mleczne','firana'):
        nt=m.node_tree; nt.nodes.clear(); o=nt.nodes.new('ShaderNodeOutputMaterial'); b=nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0],o.inputs[0]); c,a,r={'szyba':((.55,.62,.60),.18,.02),'szklo':((.80,.86,.84),.14,.02),'szklo_mleczne':((.80,.86,.86),.55,.35),'firana':((.93,.92,.89),.72,.9)}[n]; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Alpha'].default_value=a; b.inputs['Roughness'].default_value=r
        try: m.surface_render_method='BLENDED'
        except Exception as e: print(e)
    else:
        nt=m.node_tree; b=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None)
        if b:
            for l in list(b.inputs['Normal'].links):
                if l.from_node.type=='BUMP': nt.links.remove(l)
# ---- odchudzenie ciężkich siatek (raz na siatkę, wspólnie dla obu połówek)
for o in allo:
    for m in o.modifiers:
        if m.type=='SUBSURF': m.levels=m.render_levels=0
byme={}
for o in allo:
    if o.type=='MESH' and not o.modifiers: byme.setdefault(o.data.name,[]).append(o)
tc=lambda me:(me.calc_loop_triangles(),len(me.loop_triangles))[1]
tmp=bpy.data.scenes.new('tmp'); bpy.context.window.scene=tmp; cut=0
for n,us in byme.items():
    me=bpy.data.meshes[n]; t=tc(me); scan='rot' in us[0].keys(); hidden=any(k in n for k in('pebbles','dirt'))
    if not(scan and t>5000): continue
    q=bpy.data.objects.new('t',me); tmp.collection.objects.link(q); d=q.modifiers.new('d','DECIMATE'); d.ratio=max(.06,(2500/t) if hidden else (5000+.12*(t-5000))/t); bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); nm=bpy.data.meshes.new_from_object(q.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg); nm.name=n+'_gra'; cut+=(t-tc(nm))*len(us)
    for o in us: o.data=nm
    bpy.data.objects.remove(q)
bpy.context.window.scene=bpy.data.scenes['1_Dzien_zewnatrz']; bpy.data.scenes.remove(tmp); print('OK odchudzono o',cut)
bpy.data.materials['rdzen'].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.045,.085,.028,1)
# ---- UV w kaflach
done=set()
for o in allo:
    me=o.data
    if o.type!='MESH' or me.name in done: continue
    done.add(me.name); sz=np.array([1/PAR[s.material.name]['size'] if s.material and s.material.name in PAR else 1 for s in o.material_slots] or [1]); 
    if not len(me.uv_layers) or (sz==1).all(): continue
    mi=np.zeros(len(me.polygons),int); me.polygons.foreach_get('material_index',mi); lt=np.zeros(len(me.polygons),int); me.polygons.foreach_get('loop_total',lt); k=np.repeat(sz[np.clip(mi,0,len(sz)-1)],lt); uv=np.zeros(len(me.loops)*2,np.float32); d=me.uv_layers[0].uv if hasattr(me.uv_layers[0],'uv') else me.uv_layers[0].data; d.foreach_get('vector',uv) if hasattr(me.uv_layers[0],'uv') else d.foreach_get('uv',uv)
    uv=(uv.reshape(-1,2)*k[:,None]).astype(np.float32).ravel(); d.foreach_set('vector',uv) if hasattr(me.uv_layers[0],'uv') else d.foreach_set('uv',uv)
# ---- układ: początek = środek frontowej krawędzi działki, front na -Z w Unity
X=Matrix.Rotation(math.pi,4,'Z')@Matrix.Translation((0,11.0,0)); sc=bpy.data.scenes.new('eksport'); man={}
bpy.context.view_layer.update(); WM={o:o.matrix_world.copy() for o in allo}
toU=lambda v: [round(-(X@v).x,3),round((X@v).z,3),round(-(X@v).y,3)]
TRI={}
for mod,cs in MOD.items():
    root=bpy.data.objects.new(mod,None); sc.collection.objects.link(root)
    for c in cs:
        L_=objs(c); g=bpy.data.objects.new(c.replace('L_','Lewa_',1) if c.startswith('L_') else c.replace('P_','Prawa_',1) if c.startswith('P_') else c,None); sc.collection.objects.link(g); g.parent=root
        for o in L_:
            if o.name not in sc.collection.objects: sc.collection.objects.link(o)
            o.parent=g; o.matrix_parent_inverse=Matrix.Identity(4); o.matrix_world=X@WM[o]
    for o in C['Nawierzchnie_trawnik'].objects: pass
win=bpy.context.window; win.scene=sc; bpy.context.view_layer.update()
# przeliczenie po ustawieniu rodziców
for o in allo: o.matrix_local=X@WM[o]
bpy.context.view_layer.update()
for mod in MOD:
    bpy.ops.object.select_all(action='DESELECT'); root=sc.objects[mod]; sel=[root]+list(root.children_recursive)
    for o in sel: o.hide_set(False); o.hide_viewport=False; o.select_set(True)
    bpy.context.view_layer.objects.active=root
    bpy.ops.export_scene.gltf(filepath=R+mod+'.gltf',export_format='GLTF_SEPARATE',use_selection=True,export_apply=True,export_keep_originals=True,export_yup=True,export_animations=False,export_cameras=False,export_lights=False,export_extras=False,export_materials='EXPORT',export_image_format='AUTO',export_vertex_color='NONE',export_skins=False,export_morph=False,export_gpu_instances=False); print('OK',mod,round(os.path.getsize(R+mod+'.bin')/1e6,1),'MB',len(sel),flush=True)
# ---- poprawny typ obrazów w JSON
for mod in MOD:
    g=json.load(open(R+mod+'.gltf'))
    for i in g.get('images',[]): h=open(R+i['uri'],'rb').read(4); i['mimeType']='image/png' if h[:4]==b'\x89PNG' else 'image/jpeg'
    json.dump(g,open(R+mod+'.gltf','w'),separators=(',',':'),ensure_ascii=False)
# ---- punkty: światła i rośliny (układ Unity)
P=dict(uklad='Unity: X w prawo od ulicy, Y w gore, Z w glab; poczatek = srodek frontowej krawedzi dzialki',swiatla=[],rosliny=[],zywoploty=[])
S0=bpy.data.scenes['1_Dzien_zewnatrz']
for o in S0.objects:
    w=o.matrix_world
    if o.type=='LIGHT': P['swiatla'].append(dict(nazwa=o.name,typ=o.data.type,pozycja=toU(w.translation),wat_blender=round(o.data.energy,1),kolor=[round(c,2) for c in o.data.color]))
    elif o.type=='EMPTY' and o.instance_type=='COLLECTION' and o.instance_collection and o.name.startswith(('Kula_','Hortensja','Trawa_ozd','Lawenda','Krzew','Mlody','Bukszpan_','Drzewo')) and abs(w.translation.x)<32 and w.translation.y<45: P['rosliny'].append(dict(rodzaj=o.instance_collection.name,pozycja=toU(w.translation),obrot_y=round(math.degrees(w.to_euler().z)%360,1),skala=round(w.to_scale().x,2)))
    elif o.type=='MESH' and o.name.endswith('_rdzen'):
        b=[X@(w@Vector(c)) for c in o.bound_box]; u=[(-v.x,v.z,-v.y) for v in b]; P['zywoploty'].append(dict(nazwa=o.name[:-6],od=[round(min(q[i] for q in u),2) for i in range(3)],do=[round(max(q[i] for q in u),2) for i in range(3)]))
json.dump(P,open(R+'punkty.json','w'),ensure_ascii=False,indent=1); print('OK punkty',len(P['swiatla']),len(P['rosliny']),len(P['zywoploty']))
