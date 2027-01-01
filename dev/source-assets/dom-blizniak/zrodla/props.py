from lib import *
import glob
D='/home/claude/dl/models/'; CACHE={}
def load(name):
    """Import glTF -> lista (nazwa, obiekt-wzorzec) ze środkiem na spodzie; materiały oczyszczone."""
    if name in CACHE: return CACHE[name]
    lib=col('_wzorce'); before=set(bpy.data.objects); bi=set(bpy.data.images)
    bpy.ops.import_scene.gltf(filepath=f'{D}{name}/{name}.gltf',merge_vertices=False)
    new=[o for o in bpy.data.objects if o not in before]; bpy.context.view_layer.update(); tops={}
    def root(o):
        while o.parent and o.parent in new: o=o.parent
        return o
    for o in new:
        if o.type=='MESH': tops.setdefault(root(o).name,[]).append(o)
    out=[]
    for k,obs in tops.items():
        wm=[(o,o.matrix_world.copy()) for o in obs]; bm=bmesh.new(); mats=[]; 
        for o,m in wm:
            me=o.data.copy(); me.transform(m); mp=[]
            for mt in me.materials:
                if mt not in mats: mats.append(mt)
                mp.append(mats.index(mt))
            ix=np.zeros(len(me.polygons),int); me.polygons.foreach_get('material_index',ix); ix=np.array(mp)[ix] if mp else ix; me.polygons.foreach_set('material_index',ix.astype(int))
            for l in range(len(me.uv_layers)): me.uv_layers[l].name='UVMap' if l==0 else f'UV{l}'
            bm.from_mesh(me)
        me=bpy.data.meshes.new(f'{name}_{k}' if len(tops)>1 else name); bm.to_mesh(me); bm.free()
        for mt in mats: me.materials.append(mt)
        co=np.zeros(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',co); co=co.reshape(-1,3); lo,hi=co.min(0),co.max(0)
        c=Vector(((lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2])); me.transform(Matrix.Translation(-c)); out.append((k,me,hi-lo,c))
    for o in new: bpy.data.objects.remove(o,do_unlink=True)
    for im in bpy.data.images:
        if im in bi or not im.packed_file: continue
        src=os.path.normpath(bpy.path.abspath(im.filepath)); 
        if not os.path.exists(src): print('BRAK PLIKU',im.name,im.filepath); continue
        os.makedirs(TEX+'meble',exist_ok=True); dst=TEX+'meble/'+os.path.basename(src)
        if not os.path.exists(dst): __import__('shutil').copy(src,dst)
        im.unpack(method='REMOVE'); im.filepath=dst; im.name=os.path.basename(dst)
    CACHE[name]=out; return out
def put(name,c,x,y,z,rz=0,s=1,sub=None,rx=0,ry=0,keep=False):
    """Wstaw model; sub=None łączy wszystkie części z zachowaniem układu."""
    L=load(name); r=[]
    if sub is None and len(L)>1 and not keep:
        # środek całego zestawu
        lo=Vector([min(q[3][i]-(q[2][i]/2 if i<2 else 0) for q in L) for i in range(3)]); hi=Vector([max(q[3][i]+(q[2][i]/2 if i<2 else q[2][i]) for q in L) for i in range(3)]); cc=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z))
    else: cc=None
    for i,(k,me,d,cn) in enumerate(L):
        if sub is not None and i!=sub: continue
        o=bpy.data.objects.new(me.name,me); off=(cn-cc) if cc is not None else Vector((0,0,0)); R=Euler((rx,ry,rz)).to_matrix().to_4x4()
        sc=s if not isinstance(s,tuple) else 1; mw=Matrix.Translation((x,y,z))@R@(Matrix.Scale(sc,4) if not isinstance(s,tuple) else Matrix.Diagonal((*s,1)))@Matrix.Translation(off)
        o.matrix_world=mw; o['rot']=1 if name=='wine_bottles_01' else 0; c.objects.link(o); r.append(o)
    return r
