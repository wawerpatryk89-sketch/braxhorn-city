"""Eksport geometrii R1 z oryginalnych plików .blend, Blender 4.3.
blender -b -Y R1_Bydgoszcz.blend -P eksport.py -- /katalog/roboczy
blender -b -Y R1_Korekty.blend -P eksport.py -- /katalog/roboczy
Wynik prywatny. Publikacja wyłącznie jako szyfrowana paczka projektu.
"""
from pathlib import Path
import bpy, numpy as np, sys, hashlib, gzip, struct, re
from mathutils import Matrix

out = Path(sys.argv[sys.argv.index('--')+1])
out.mkdir(parents=True,exist_ok=True)
D=bpy.data
K=1.294
B=Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))
def string(s):
    b=s.encode('utf8')
    return struct.pack('<i',len(b))+b
def ints(*x):
    return struct.pack('<'+'i'*len(x),*x)
def floats(*x):
    if not np.isfinite(x).all():raise ValueError('NaN')
    return struct.pack('<'+'f'*len(x),*x)
def read(data,key,n=1,dtype=np.float32):
    a=np.empty(len(data)*n,dtype)
    data.foreach_get(key,a)
    return a.reshape((-1,n)) if n!=1 else a
def gamma(x):
    return 12.92*x if x<=.0031308 else 1.055*x**(1/2.4)-.055
def saveimage(im):
    if not im.packed_file: raise ValueError(im.name)
    data=im.packed_file.data
    ext='.jpg' if data.startswith(b'\xff\xd8') else '.png' if data.startswith(b'\x89PNG') else None
    if not ext: raise ValueError((im.name,data[:4]))
    f=out/(hashlib.sha256(data).hexdigest()[:24]+ext)
    if not f.exists(): f.write_bytes(data)
    return f.name

def material(m):
    name=m.name
    native=m.get('materiał R1','')
    tex=''; col=list(m.diffuse_color);rough=m.roughness;metal=m.metallic;power=0.
    projection=0.
    if not native and m.node_tree:
        nodes=list(m.node_tree.nodes)
        bs=next((node for node in nodes if node.type=='BSDF_PRINCIPLED'),None)
        if bs:
            rough=bs.inputs['Roughness'].default_value
            metal=bs.inputs['Metallic'].default_value
            power=bs.inputs['Emission Strength'].default_value
            if power>0: col[:3]=bs.inputs['Emission Color'].default_value[:3]
            rgb=bs.inputs['Base Color']
            if rgb.is_linked:
                node=rgb.links[0].from_node
                if node.type=='VECT_MATH' and node.operation=='MULTIPLY_ADD':
                    node=node.inputs[0].links[0].from_node
                if node.type=='TEX_IMAGE' and node.image:
                    tex=saveimage(node.image)
                    if node.projection=='BOX' and node.inputs[0].is_linked:
                        mul=node.inputs[0].links[0].from_node
                        if mul.type=='VECT_MATH': projection=float(mul.inputs[1].default_value[0])
                    else: col[:3]=[1.,1.,1.]
            elif not power: col[:3]=rgb.default_value[:3]
    col[:3]=[gamma(x) for x in col[:3]]
    return string(name)+string(native)+string(tex)+floats(*col,rough,metal,power),projection

def model(mesh,ids,proj):
    mesh.calc_loop_triangles()
    ind=read(mesh.loop_triangles,'loops',3,np.int32)[:,[0,2,1]]
    mat=read(mesh.loop_triangles,'material_index',1,np.int32)
    vi=read(mesh.loops,'vertex_index',1,np.int32)
    pos=read(mesh.vertices,'co',3)[vi]
    norm=read(mesh.corner_normals,'vector',3)
    uv=[read(mesh.uv_layers[i].data,'uv',2) if i<len(mesh.uv_layers) else np.zeros((len(pos),2),np.float32) for i in range(2)]
    slots=[]
    for j in np.unique(mat):
        if j>=len(mesh.materials) or mesh.materials[j] is None:raise ValueError((mesh.name,j))
        m=mesh.materials[j]; idx=ind[mat==j].ravel()
        slots.append((ids[m],idx))
        if proj[m]:
            ax=np.abs(norm[idx]).argmax(axis=1)
            for a,(u,v) in enumerate(((1,2),(0,2),(0,1))):
                ix=idx[ax==a]
                uv[0][ix]=pos[ix][:,[u,v]]*proj[m]
        elif m.get('materiał R1'):uv[0][np.unique(idx)]*=K
    points=np.column_stack([pos[:,[0,2,1]],norm[:,[0,2,1]],*uv]).astype('<f4')
    if not np.isfinite(points).all():raise ValueError(mesh.name)
    # Rozdzielenie tylko po faktycznym szwie UV lub normalnej.
    _,pick,rev=np.unique(points.view('V40').ravel(),return_index=True,return_inverse=True)
    compact=points[pick]
    blocks=[]
    def split(rows):
        flat=np.concatenate([a for m,a in rows])
        used,indices=np.unique(flat,return_inverse=True)
        if len(used)>65000:
            left=[];right=[];cut=(len(flat)//6)*3
            for material,part in rows:
                n=min(len(part),cut)
                if n:left.append((material,part[:n]))
                if n<len(part):right.append((material,part[n:]))
                cut-=n
            split(left);split(right);return
        b=ints(len(used))+compact[used].tobytes()+ints(len(rows))
        offset=0
        for mat,part in rows:
            b+=ints(mat,len(part))+indices.ravel()[offset:offset+len(part)].astype('<i4').tobytes()
            offset+=len(part)
        blocks.append(b)
    split([(mid,rev.ravel()[idx]) for mid,idx in slots])
    return string(mesh.name)+ints(len(blocks))+b''.join(blocks)

def export(name,selection,replace,studio=False):
    selection=sorted(selection,key=lambda x:x.name)
    deps=bpy.context.evaluated_depsgraph_get()
    meshes={};objects=[];lights=[]
    for obj in selection:
        if obj.hide_render:continue
        if studio and obj.type=='LIGHT':
            l=obj.data
            if l.type!='AREA': raise ValueError(obj.name)
            pos=(B@obj.matrix_world@B).translation
            lights.append(string(obj.name)+floats(*pos,*l.color,l.energy,l.size))
        if obj.type!='MESH':continue
        if any(m.type=='ARMATURE' for m in obj.modifiers):raise ValueError(obj.name)
        mesh=bpy.data.meshes.new_from_object(obj.evaluated_get(deps),depsgraph=deps) if obj.modifiers else obj.data
        if not mesh.polygons:continue
        if mesh not in meshes:meshes[mesh]=len(meshes)
        group=next((c.name for c in obj.users_collection if c.name!='Scene Collection'),name)
        if studio and obj.get('Grupa BYD2')=='stadion_tasma':
            group='stadion_tasma'
        matrix=B@obj.matrix_world@B
        p,q,s=matrix.decompose()
        restored=Matrix.LocRotScale(p,q,s)
        if np.abs(np.array(matrix)-np.array(restored)).max()>.0001:raise ValueError('shear '+obj.name)
        angle=0
        if obj.get('Rola')=='DRZWI':
            if 'Kąt zamknięcia' in obj:
                # Skrzydła 38B w źródle są otwarte. Wracają do tej samej pozycji przy podejściu.
                from math import radians
                q=Matrix.Rotation(-radians(obj['Kąt zamknięcia']),3,'Y').to_quaternion()@q
                angle=obj['Kąt zamknięcia']
            else:angle=-obj.get('Kąt otwarcia',0)
        objects.append(string(group)+string(obj.name)+ints(meshes[mesh])+floats(*p,q.x,q.y,q.z,q.w,*s,angle))
    mats=sorted({m for mesh in meshes for m in mesh.materials if m},key=lambda m:m.name)
    ids={m:i for i,m in enumerate(mats)};proj={}
    with gzip.GzipFile(str(out/(name+'.bytes')),'wb',compresslevel=5,mtime=0)as f:
        f.write((b'R1B2' if studio else b'R1B1')+ints(len(replace)))
        for group in replace:f.write(string(group))
        f.write(ints(len(mats)))
        for m in mats:
            b,proj[m]=material(m);f.write(b)
        f.write(ints(len(meshes)))
        for mesh in meshes:f.write(model(mesh,ids,proj))
        f.write(ints(len(objects)))
        f.writelines(objects)
        if studio:
            f.write(ints(len(lights)))
            f.writelines(lights)
    print('R1',name,len(meshes),len(objects),len(mats),flush=True)

if __name__!='__main__':
    pass
elif Path(D.filepath).stem=='R1_Korekty':
    export('brzegi',bpy.context.scene.objects,[])
else:
    scene=D.scenes['R1  /  Bydgoszcz']
    bpy.context.window.scene=scene
    def subset(prefixes,replace):
        return [o for o in scene.objects if o.get('Grupa BYD2') in replace or
                any(c.name.startswith(prefixes) for c in o.users_collection)]
    rynek=['pierzeja_ogrodki','pierzeja_pn_sr5','pierzeja_pn_sr7','dluga72','dluga76']
    export('rynek',subset(('SR8  /','D8  /'),rynek),rynek)
    bd=['bar_34b','o56']
    export('osiedle',subset(('GD  /','34B  /'),bd),bd)
    pawilon=['o11']
    export('pawilon',subset(tuple('38B  /  %02d'%i for i in (1,2,3,4,5,6,9,10,11,12,13,16)),pawilon),pawilon)
    piwnice=['w32a','w34a']
    export('piwnice',subset(('P6 •',),piwnice),piwnice)
