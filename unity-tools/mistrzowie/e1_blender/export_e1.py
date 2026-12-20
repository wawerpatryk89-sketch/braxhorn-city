"""Blender 4.3, run in background with -- <source directory> <work directory> <zone>."""
from pathlib import Path
import sys, json, os
import bpy
import numpy as np
from mathutils import Matrix

source, work, zone = sys.argv[sys.argv.index('--') + 1:]
chairs = zone == '04M'
file = Path(source) / ('BRAXHORN_E1_VR_Fotele.blend' if chairs else 'BRAXHORN_E1_Premium.blend')
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
with bpy.data.libraries.load(str(file), link=False) as (src, dst):
    dst.collections = [c for c in src.collections if
                       (c == 'E1 • Cztery fotele VR' if chairs else c.split()[0] == zone)]
assert len(dst.collections) == 1
scene.collection.children.link(dst.collections[0])
scene.frame_set(1)
bpy.context.view_layer.update()
deps = bpy.context.evaluated_depsgraph_get()
arrays, meshes, mats, sets, seen = {}, {}, {}, {}, {}
skip = {}
def excluded(ob, group):
    n = ob.name
    x,y,z = ob.matrix_basis.translation
    if ob.hide_render: return 'hidden'
    if zone=='01':
        if n.startswith('Kręgiel '): return 'live pin'
        if n.startswith('Kula meczowa'): return 'game ball'
        if abs(x+36)<.01 and abs(y-13)<.01 and abs(z-1.14)<.01: return 'door'
        if group.startswith('Tablica /') and y<-.071 and not n.startswith('Profil LED'): return 'live score'
        if ob.type=='FONT' and -20<y<-16: return 'screen digits'
    if zone=='02' and ob.instance_collection and ob.instance_collection.name.startswith('Bila '): return 'live pool'
    if zone=='07' and ob.type=='MESH' and any(m and 'Lustro • brąz' in m.name for m in ob.data.materials): return 'mirror'
    if zone=='05' and ob.type=='FONT' and z>1.6: return 'hockey score'
    if zone=='03' and group.startswith('Automat') and 1.18<z<1.674 and -.03<y<.096:
        if n.startswith('Wyświetlacz') or n.startswith('Profil LED'): return None
        if ob.type=='FONT' or abs(x)<.32 and not n.startswith('Panel') or ob.dimensions.z<.1: return 'arcade display'
    if zone=='08':
        if 5.81<y<5.92 and 1.62<z<3.82 and ob.type in ('FONT','MESH'): return 'live board'
        if abs(abs(x-5)-3.754)<.02 and ob.type=='FONT' and y in (-18,-14): return 'live kiosk'
    if zone=='10':
        if -25.2<y<-24.96 and -.01<z<2.73 and any(abs(x-u)<w for u,w in [(-37.5,1.26),(52,1.26),(3.2,1.30),(6.8,1.30)]):
            return 'glass door'
        if abs(x+55)<.01 and abs(y-24.859)<.01 and z<2.4: return 'door'
        if abs(y+25.068)<.01 and z<.1: return 'door sill'
    if zone=='01B' and abs(abs(x)-59.85)<.01 and abs(y+4.8)<.01 and z<2.4: return 'door'
    if zone=='10B' and (y<-40 or z<-.015): return 'city taxi pavement'
    if zone=='10C' and y>25 and z<.011: return 'city yard'
    if ob.type=='MESH' and any(m and ('Mural' in m.name or 'mural' in m.name) for m in ob.data.materials): return 'original mural'
    return None

def values(items, key, n, dtype):
    buf = np.empty(len(items)*n,dtype=dtype)
    items.foreach_get(key,buf)
    return buf.reshape(-1,n)
def material(m):
    name = m.name
    if name not in mats:
        p = next((p for p in m.node_tree.nodes if p.type=='BSDF_PRINCIPLED'),None) if m.use_nodes else None
        v = [p.inputs[k].default_value for k in ['Roughness','Metallic','Emission Strength']] if p else [.4,.05,0]
        mats[name] = [*m.diffuse_color,*v]
    return name

def geom(ob):
    key = ob.data.as_pointer()
    if key in meshes: return meshes[key]
    obj = ob.evaluated_get(deps)
    m = obj.to_mesh() if ob.type!='MESH' or ob.modifiers else ob.data
    num = str(len(meshes))
    m.calc_loop_triangles()
    faces = m.loop_triangles
    if not len(faces): return None
    if not all(m.materials) or len(m.materials)==0: raise ValueError(ob.name)
    # Carry corner normals, including the custom normals on the bevels.
    loops = values(faces,'loops',3,np.int32)
    points = values(m.vertices,'co',3,np.float32)
    verts = values(m.loops,'vertex_index',1,np.int32).ravel()
    normals = values(m.corner_normals,'vector',3,np.float32)
    arrays['p'+num] = points[verts]
    arrays['n'+num] = normals
    arrays['t'+num] = loops
    arrays['c'+num] = values(faces,'material_index',1,np.int32).ravel()
    arrays['m'+num] = np.array([material(ma) for ma in m.materials])
    meshes[key]=num
    if m!=ob.data: obj.to_mesh_clear()
    return num

def collect(c,group):
    if group in sets: return
    rows = sets[group] = []
    for ob in c.all_objects:
        if ob.type not in ('EMPTY','MESH','FONT','CURVE'): continue
        why = excluded(ob,group)
        if why:
            skip[why]=skip.get(why,0)+1
            continue
        mat = ob.matrix_world if chairs else ob.matrix_basis
        if ob.instance_collection:
            sub = ob.instance_collection
            assert sub.instance_offset.length < 1e-6
            collect(sub,sub.name)
            ref='@'+sub.name
        elif ob.type=='EMPTY': continue
        else:
            ref=geom(ob)
            if ref is None: continue
        rows.append([ob.name,ref,[list(r) for r in mat],ob.data.body if ob.type=='FONT' else ''])
collect(dst.collections[0],zone)
out=Path(work)
out.mkdir(exist_ok=True,parents=True)
np.savez(out/(zone+'.npz'),**arrays,meta=json.dumps([sets,mats,skip],ensure_ascii=False))
print('ZONE',zone,len(sets[zone]),len(meshes),len(mats),sum(len(v) for k,v in arrays.items() if k[0]=='t'),skip,flush=True)
