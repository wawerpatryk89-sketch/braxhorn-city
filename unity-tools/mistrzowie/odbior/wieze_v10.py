"""Blender 4.3.2 -b MM127_Wieze_V10.blend -P wieze_v10.py -- <prywatny katalog>.
Eksportuj autorską nadbudowę. Stare grupy 60–65 są podkładem, a nie drugim budynkiem.
"""
from collections import Counter, defaultdict
from pathlib import Path
import hashlib
import io
import json
import struct
import sys
import zlib
import bpy
import numpy as np

K = 2.33 / 1.8
SITES = {'T15': (120,450), 'T16': (120,555), 'T19': (150,385)}
LEVELS = {'T15':49,'T16':56,'T19W':44,'T19E':35}
OUTPUT = Path(sys.argv[sys.argv.index('--')+1])
OUTPUT.mkdir(parents=True,exist_ok=True)
SCENE = bpy.context.scene
SOURCE = hashlib.file_digest(open(bpy.data.filepath, 'rb'), 'sha256').hexdigest()


def string(out, name):
    v = name.encode()
    assert 0 < len(v) < 128
    out.write(bytes([len(v)]) + v)


def vector(data, field, count, dtype='f4'):
    ret = np.empty(len(data)*count, dtype=dtype)
    data.foreach_get(field, ret)
    return ret.reshape((-1,count))


def surface(out, m):
    node = next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    def value(field):
        return node.inputs[field].default_value
    emissive = np.array(value('Emission Color')[:3]) * value('Emission Strength')
    texture = next((n for n in m.node_tree.nodes if n.type=='TEX_BRICK'), None)
    code = 0 if not texture else 15 if 'T15' in m.name else 19
    diffuse = value('Base Color')[:3] if not texture else (1,1,1)
    string(out, m.name)
    out.write(struct.pack('<8fB', *diffuse, value('Metallic'), value('Roughness'), *emissive, code))


def shape(out, obj, mats, solid):
    # The hidden COL_ collection is intentionally outside the view layer. Its
    # matrix_world can be identity. Read unparented basis transforms instead.
    if obj.type=='FONT':
        evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
        mesh = evaluated.to_mesh()
    else:
        mesh = obj.data
    mesh.calc_loop_triangles()
    points = vector(mesh.vertices,'co',3) @ np.array(obj.matrix_basis.to_3x3(), dtype='f4').T
    # Blender XYZ -> Unity XZY. Reversing triangle winding preserves normals.
    points = points[:,[0,2,1]]
    faces = vector(mesh.loop_triangles, 'vertices' if solid else 'loops',3,'i4')[:,[0,2,1]]
    assert len(faces)>0 and np.isfinite(points).all()
    if solid:
        out.write(struct.pack('<Bii',1,len(points),len(faces)*3))
        out.write(points.astype('<f4').tobytes())
        out.write(faces.astype('<i4').tobytes())
    else:
        vi = vector(mesh.loops,'vertex_index',1,'i4').ravel()
        n = vector(mesh.corner_normals,'vector',3) @ np.array(obj.matrix_basis.to_3x3(),dtype='f4').T
        uv = vector(mesh.uv_layers.active.data,'uv',2) if mesh.uv_layers.active else np.zeros((len(vi),2),'f4')
        v = np.column_stack([points[vi],n[:,[0,2,1]],uv])
        assert np.isfinite(v).all()
        verts, ids = np.unique(v,axis=0,return_inverse=True)
        faces = ids.ravel()[faces]
        # Tessellated type may have a single material on the object, not on the evaluated mesh.
        slots = vector(mesh.loop_triangles,'material_index',1,'i4').ravel()
        unique = np.unique(slots)
        out.write(struct.pack('<Bii',0,len(verts),len(unique)))
        out.write(verts.astype('<f4').tobytes())
        for slot in unique:
            idx = mats.index(obj.material_slots[slot].material)
            tri = faces[slots==slot]
            out.write(struct.pack('<ii',idx,tri.size))
            out.write(tri.astype('<i4').tobytes())
    if obj.type=='FONT':
        evaluated.to_mesh_clear()
    return len(faces)


def export(id):
    x,z = SITES[id]
    objects = sorted((o for o in SCENE.objects if o.name.startswith(id)
                      and o.type in ('MESH','FONT')),key=lambda o:o.name)
    solids = {o.name[4:]:o for o in SCENE.objects if o.name.startswith('COL_'+id)}
    assert len(solids) == {'T15':150,'T16':171,'T19':245}[id]
    assert set(solids)=={o.name for o in objects if o.type=='MESH' and ' | ' not in o.name}
    mats = sorted({m.material for o in objects for m in o.material_slots if m.material},key=lambda m:m.name)
    levels = Counter(o.name.split()[0] for o in objects if o.name.endswith('/ Strop'))
    assert levels == {k:n for k,n in LEVELS.items() if k.startswith(id)}
    bridges = [o for o in objects if 'łącznik' in o.name]
    assert len(bridges)==(2 if id=='T19' else 0)
    defs, index, entries = [], {}, []
    def key(o,col):
        assert not o.parent and not o.constraints and not o.modifiers and (o.scale-UNIT).length<1e-5
        k=(o.data,tuple(o.rotation_euler),col,() if col else tuple(m.material for m in o.material_slots))
        if k not in index:
            index[k]=len(defs)
            defs.append((o,col))
        return index[k]
    stair = []
    for o in objects:
        col=solids.get(o.name)
        if col:
            assert (col.location-o.location).length<.0001, o.name
        if '01 / Schody 1' in o.name:
            assert abs(o.location.z-.18*K)<.001
            stair.append([round(o.location.x-x*K,5),round(o.location.y-z*K,5)])
        pos=(o.location.x-x*K,o.location.z,o.location.y-z*K)
        role=1 if ' | ' in o.name else 2 if 'łącznik' in o.name else 3 if o.name.endswith('/ Strop') else 4
        entries.append((o.name,role,*pos,key(o,False),key(col,True) if col else -1))
    out=io.BytesIO()
    out.write(b'BXT1')
    string(out,id)
    out.write(struct.pack('<fiii',K,len(mats),len(defs),len(entries)))
    for m in mats:
        surface(out,m)
    counts = [shape(out,o,mats,col) for o,col in defs]
    for name,*rec in entries:
        string(out,name)
        out.write(struct.pack('<B3fii',*rec))
    data = zlib.compress(out.getvalue(),9,wbits=-15)
    (OUTPUT/(id+'.bytes')).write_bytes(data)
    return dict(source=SOURCE, levels=levels, bridges=len(bridges), colliders=len(solids),
                stairs=stair, meshes=len(defs), objects=len(entries),
                triangles=sum(counts[e[-2]] for e in entries),
                collisionTriangles=sum(counts[e[-1]] for e in entries if e[-1]>=0),
                sha256=hashlib.sha256(data).hexdigest(), bytes=len(data))


if __name__=='__main__':
    from mathutils import Vector
    UNIT=Vector((1,1,1))
    result={k:export(k) for k in SITES}
    (OUTPUT/'pomiar.json').write_text(json.dumps(result,indent=2)+'\n')
    print(result)
