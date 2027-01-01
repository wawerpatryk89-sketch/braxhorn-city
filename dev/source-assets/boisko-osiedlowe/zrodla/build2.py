import bpy,math,json,os,sys,struct,numpy as np
import spec as S, mats as MT
from geo2 import *
OUT='/home/claude/boisko2/out'; TEX=OUT+'/glb/tekstury/'
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.name='DZIEN'; sc.render.fps=30; sc.unit_settings.system='METRIC'
D=bpy.data.objects
# ---------- materialy ----------
def bmat(n):
    m=bpy.data.materials.new(n); m.use_nodes=True; nt=m.node_tree; b=next(x for x in nt.nodes if x.type=='BSDF_PRINCIPLED')
    if n in MT.E:
        h,e=MT.E[n]; c=(*MT.lin(h),1); b.inputs['Base Color'].default_value=(0,0,0,1); b.inputs['Emission Color'].default_value=c; b.inputs['Emission Strength'].default_value=e; return
    if n not in MT.M: b.inputs['Base Color'].default_value=(.1,.6,.3,1); b.inputs['Alpha'].default_value=.25; return
    bs,ns,cf,rf,nk,mode,al,two=MT.M[n]; fb=MT.files(bs)[0]
    def img(f,cs):
        im=bpy.data.images.get(f) or bpy.data.images.load(TEX+f); im.name=f; im.colorspace_settings.name=cs; t=nt.nodes.new('ShaderNodeTexImage'); t.image=im; return t
    t=img(fb,'sRGB'); mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs[0].default_value=1; I=[s for s in mx.inputs if s.type=='RGBA']; O=[s for s in mx.outputs if s.type=='RGBA'][0]; nt.links.new(t.outputs[0],I[0]); I[1].default_value=(*cf,1); nt.links.new(O,b.inputs['Base Color'])
    if mode:
        q=nt.nodes.new('ShaderNodeMath'); q.operation='MULTIPLY'; q.inputs[1].default_value=al; nt.links.new(t.outputs[1],q.inputs[0]); nt.links.new(q.outputs[0],b.inputs['Alpha'])
    if ns:
        o=img(MT.files(ns)[2],'Non-Color'); sp=nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(o.outputs[0],sp.inputs[0]); q=nt.nodes.new('ShaderNodeMath'); q.name='CHROPOWATOSC'; q.operation='MULTIPLY'; q.inputs[1].default_value=rf; nt.links.new(sp.outputs[1],q.inputs[0]); nt.links.new(q.outputs[0],b.inputs['Roughness']); nt.links.new(sp.outputs[2],b.inputs['Metallic'])
        if nk: a=img(MT.files(ns)[1],'Non-Color'); nm=nt.nodes.new('ShaderNodeNormalMap'); nm.inputs[0].default_value=nk; nt.links.new(a.outputs[0],nm.inputs[1]); nt.links.new(nm.outputs[0],b.inputs['Normal'])
    else: b.inputs['Roughness'].default_value=rf
    m.use_backface_culling=not two
for n in list(MT.M)+list(MT.E)+['BO_Kolizja']: bmat(n)
# ---------- wezly, LOD, kolizje, klipy ----------
MOD={};cur=None;MOV=[]
def module(n):
    global cur
    if n not in MOD: c=bpy.data.collections.new(n); sc.collection.children.link(c); MOD[n]=c
    cur=MOD[n]
def link(o,parent=None):
    cur.objects.link(o)
    if parent: o.parent=parent
    return o
def empty(n,pos=(0,0,0),yaw=0,parent=None,size=.3,disp='PLAIN_AXES'):
    if LV.L: return D[n]
    o=D.new(n,None); o.empty_display_size=size; o.empty_display_type=disp; o.location=U2B(pos); o.rotation_euler=(0,0,-math.radians(yaw)); return link(o,parent)
def raw(n,me,parent): o=D.new(n,me); return link(o,parent)
def obj(n,mb,parent=None,pivot=(0,0,0),yaw=0,loc=None,data=None,lods=(0,1,2)):
    """wezel n (os ruchu) + dzieci n_LOD0..2"""
    nd=empty(n,loc if loc is not None else pivot,yaw,parent,.12) if LV.L==0 else D[n]
    if LV.L in lods and (data or mb.f): raw(f'{n}_LOD{LV.L}',data or mb.mesh(f'{n}_LOD{LV.L}',pivot),nd)
    return nd
KOL=None
def _c(name,mb,parent,pv,loc):
    o=D.new(name,mb.mesh(name,pv)); o.location=U2B(loc); o.display_type='WIRE'; o.hide_render=True; return link(o,parent)
def col(n,x0,x1,y0,y1,z0,z1,parent=None,rel=(0,0,0),pref='COL_BOX_'):
    if LV.L: return
    c=((x0+x1)/2,(y0+y1)/2,(z0+z1)/2); return _c(pref+n,MB().box(x0,x1,y0,y1,z0,z1,'BO_Kolizja',ch=0),parent or KOL,c,np.array(c)-np.array(rel))
def colt(n,pts,r,seg,parent,pv,loc=(0,0,0),pref='COL_CONVEX_'):
    if LV.L: return
    return _c(pref+n,MB().tube(pts,r,'BO_Kolizja',seg,smooth=False),parent or KOL,pv,loc)
def clip(o,name,yaw,frames=36):
    if LV.L: return
    z0=o.rotation_euler.z; z1=z0-math.radians(yaw)
    for pre,a,b in(('Otworz_',z0,z1),('Zamknij_',z1,z0)):
        ac=bpy.data.actions.new(pre+name+'__'+o.name); ad=o.animation_data_create(); ad.action=ac
        for f,v in((1,a),(1+frames,b)): o.rotation_euler.z=v; o.keyframe_insert('rotation_euler',index=2,frame=f)
        slot=ad.action_slot; t=ad.nla_tracks.new(); t.name=pre+name; st=t.strips.new(pre+name,1,ac); st.action_slot=slot; t.mute=True; ad.action=None
    o.rotation_euler.z=z0; MOV.append(dict(wezel=o.name,klip=name,yaw=yaw))
def light(n,kind,pos,w,parent,aim=None,angle=None,blend=.6,size=.2,colr=(1,.94,.86)):
    if LV.L: return
    l=bpy.data.lights.new(n,kind); l.energy=w; l.color=colr; l.shadow_soft_size=size
    if kind=='SPOT': l.spot_size=math.radians(angle); l.spot_blend=blend
    o=D.new(n,l); o.location=U2B(pos)
    if aim: o.rotation_euler=(Vector(U2B(aim))-Vector(U2B(pos))).to_track_quat('-Z','Y').to_euler()
    return link(o,parent)
FONT=bpy.data.fonts.load('/usr/share/fonts/opentype/inter/Inter-Bold.otf'); _T={}
def sign(n,s,size,pos,m,parent):
    if LV.L==0:
        cu=bpy.data.curves.new(n,'FONT'); cu.body=s; cu.size=size; cu.extrude=.012; cu.align_x='CENTER'; cu.align_y='CENTER'; cu.resolution_u=3; cu.font=FONT; o=D.new('_t',cu); sc.collection.objects.link(o); bpy.context.view_layer.update(); me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); D.remove(o)
        me.transform(Matrix.Rotation(math.radians(90),4,'X')); me.materials.clear(); me.materials.append(bpy.data.materials[m]); me.name=n+'_LOD0'
        while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
        uv=me.uv_layers.new(name='UV0')
        for l in me.loops: c=me.vertices[l.vertex_index].co; uv.data[l.index].uv=(c.x,c.z)
        bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); nd=empty(n,pos,0,parent,.1); raw(n+'_LOD0',me,nd); _T[n]=me
    elif LV.L==1: me=_T[n].copy(); me.name=n+'_LOD1'; raw(n+'_LOD1',me,D[n])
def wop(u0,u1,h,ops,y0=0):
    p=sbox(u0,y0,u1,h)
    for a,b,c,d in ops: p=p.difference(sbox(a,c-(0.01 if c<=y0 else 0),b,d))
    return p
H=S.WALL_H; F=S.PAV_FLOOR
exec(open('/home/claude/boisko2/mod_a.py').read()); exec(open('/home/claude/boisko2/mod_b.py').read())
for LV.L in(0,1,2):
    LV.decs=[]
    for fn in(m01,m02,m03,m04,m05,m06,m07,m08,m09,m10): fn()
LV.L=0
# ---------- eksport i wpisanie materialow ze wspolnymi plikami map ----------
def finish(fn):
    raw_=open(fn,'rb').read(); n=struct.unpack('<I',raw_[12:16])[0]; g=json.loads(raw_[20:20+n]); bn=bytearray(raw_[28+n:])
    off=lambda i:g['bufferViews'][g['accessors'][i]['bufferView']].get('byteOffset',0)+g['accessors'][i].get('byteOffset',0)
    for an in g.get('animations',[]):
        for c in an['channels']:
            if c['target']['path']!='weights': continue
            s=an['samplers'][c['sampler']]; ti=g['accessors'][s['input']]; k=ti['count']; t=np.frombuffer(bn,np.float32,k,off(s['input'])).copy(); nt=g['accessors'][s['output']]['count']//k; w=np.zeros((k,nt),np.float32); w[:,0]=[hitval(x-t[0]) for x in t]; w[-1]=0; o=off(s['output']); bn[o:o+w.nbytes]=w.tobytes()
    for k in('images','textures','samplers'): g.pop(k,None)
    img=[];tex=[]
    def T(f):
        if f not in img: img.append(f); tex.append(dict(sampler=0,source=len(img)-1,name=f.rsplit('.',1)[0]))
        return dict(index=img.index(f))
    for m in g.get('materials',[]):
        nme=m['name']; m.clear(); m['name']=nme
        if nme in MT.E: h,e=MT.E[nme]; m['pbrMetallicRoughness']=dict(baseColorFactor=[0,0,0,1],metallicFactor=0,roughnessFactor=.5); m['emissiveFactor']=MT.lin(h); m['extensions']=dict(KHR_materials_emissive_strength=dict(emissiveStrength=e)); continue
        if nme not in MT.M: m['pbrMetallicRoughness']=dict(baseColorFactor=[.05,.55,.15,.25],metallicFactor=0,roughnessFactor=1); m['alphaMode']='BLEND'; continue
        bs,ns,cf,rf,nk,mode,al,two=MT.M[nme]; f=MT.files(bs); p=dict(baseColorTexture=T(f[0]),baseColorFactor=[*cf,al],roughnessFactor=rf,metallicFactor=1 if ns else 0)
        if ns:
            q=MT.files(ns); p['metallicRoughnessTexture']=T(q[2]); m['occlusionTexture']=T(q[2])
            if nk: m['normalTexture']={**T(q[1]),'scale':nk}
        m['pbrMetallicRoughness']=p
        if mode: m['alphaMode']=mode
        if two: m['doubleSided']=True
    if img: g['images']=[dict(uri='tekstury/'+f,name=f.rsplit('.',1)[0]) for f in img]; g['textures']=tex; g['samplers']=[dict(magFilter=9729,minFilter=9987,wrapS=10497,wrapT=10497)]
    eu=set(g.get('extensionsUsed',[]))
    if any('extensions' in m for m in g.get('materials',[])): eu.add('KHR_materials_emissive_strength')
    eu={e for e in eu if e=='KHR_lights_punctual' or e=='KHR_materials_emissive_strength' and any('extensions' in m for m in g.get('materials',[]))}
    g.pop('extensionsUsed',None); 
    if eu: g['extensionsUsed']=sorted(eu)
    j=json.dumps(g,separators=(',',':'),ensure_ascii=False).encode(); j+=b' '*(-len(j)%4); bn+=b'\0'*(-len(bn)%4)
    open(fn,'wb').write(struct.pack('<4sII',b'glTF',2,20+len(j)+8+len(bn))+struct.pack('<I4s',len(j),b'JSON')+j+struct.pack('<I4s',len(bn),b'BIN\0')+bytes(bn))
bpy.context.view_layer.update(); keep={}
for m in bpy.data.materials:                       # eksport siatek bez tekstur, materialy wpisuje finish()
    keep[m.name]=[(l.from_socket,l.to_socket) for l in m.node_tree.links if l.to_node.type=='BSDF_PRINCIPLED']
    for l in list(m.node_tree.links):
        if l.to_node.type=='BSDF_PRINCIPLED': m.node_tree.links.remove(l)
for n,c in MOD.items():
    for o in D: o.select_set(False)
    for o in c.objects: o.select_set(True)
    fn=f'{OUT}/glb/Boisko_{n}.glb'
    bpy.ops.export_scene.gltf(filepath=fn,export_format='GLB',use_selection=True,export_yup=True,export_animations=True,export_animation_mode='NLA_TRACKS',export_morph=True,export_morph_normal=False,export_lights=True,export_import_convert_lighting_mode='COMPAT',export_extras=False,export_cameras=False,export_materials='EXPORT',export_tangents=True,export_force_sampling=True,export_optimize_animation_size=False); finish(fn)
for m in bpy.data.materials:
    for a,b in keep[m.name]: m.node_tree.links.new(a,b)
for o in D:
    k=o.type=='MESH' and o.data.shape_keys
    if k and k.animation_data: s_=k.animation_data.nla_tracks[0].strips[0]; A_,SL=s_.action,s_.action_slot; k.animation_data.action=A_; k.animation_data.action_slot=SL
json.dump(dict(ruchome=MOV,punkty=PT,wyciecie=[(round(x,3),round(z,3)) for x,z in S.CUT.exterior.coords[:-1]]),open(OUT+'/build.json','w'),ensure_ascii=False,indent=1)
for o in D:
    if o.name.endswith(('_LOD1','_LOD2')): o.hide_render=True; o.hide_set(True)
bpy.ops.wm.save_as_mainfile(filepath=OUT+'/model_raw.blend',compress=True,relative_remap=False)
tr=lambda L:sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in D if o.name.endswith(f'_LOD{L}'))
print('OK',{n:(len(c.objects),os.path.getsize(f'{OUT}/glb/Boisko_{n}.glb')//1024) for n,c in MOD.items()},'TRI',[tr(L) for L in(0,1,2)])
