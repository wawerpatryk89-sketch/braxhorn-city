"""Blender 4.3, uruchamiać na kopii 31_Aquapark.blend z MM127_V10_A.
blender -b --factory-startup --disable-autoexec 31_Aquapark.blend -P aquapark_widok_v10.py -- out
Wyłącznie siatki widoku. Źródło, klipy, woda i kolizje pozostają bez zmian.
"""
import bpy
import collections
import math
import numpy as np
import struct
import sys
from pathlib import Path
from mathutils import Vector

out = Path(sys.argv[sys.argv.index('--') + 1])
out.mkdir(exist_ok=True)
objects = [o for o in bpy.context.scene.objects if o.type == 'MESH']
assert len(objects) == 2377, 'Oczekiwany Aquapark V10'
groups = collections.defaultdict(list)
members = collections.defaultdict(list)
unique = {}
doors = []
counts = collections.Counter()
for o in objects:
    section = int(o.users_collection[0].name[:2])
    if section in (19, 20):  # postacie na zjeżdżalniach i ptaki
        continue
    pts = [o.matrix_world @ Vector(v) for v in o.bound_box]
    centre = sum(pts, Vector()) / 8
    size = max(max(a) - min(a) for a in zip(*pts))
    if o.name.startswith('Drzwi przesuwne'):
        doors.append(centre)
    inside = section in (5, 6, 7, 8)
    plant = o.name.startswith(('Palma', 'Cyprys', 'Oliwka', 'Agawa', 'Rabata '))
    # Osobne grupy na zewnątrz. Nigdy nie uzależniaj tarasów, dachu ani zjeżdżalni od drzwi hali.
    if inside:
        group = f'H{section}'
    elif plant:
        group = f'Z{math.floor(centre.x/36)}_{math.floor(centre.y/36)}'
    else:
        group = 'T' + str(section)
    tri = len(o.data.loops) - 2 * len(o.data.polygons)
    counts[group] += tri
    if inside or plant:
        members[group].append((o.name,centre))
    # Blender redukuje w przestrzeni źródła. Nie przebudowujemy niecek, placu ani wycięć.
    keep = (section == 1 or 'niecka i lustro' in o.name or o.name.startswith(('Drzwi przesuwne','Fasada','Portal','Basen 50 m')))
    if keep:
        ratio = 1.
    elif plant:
        ratio = 0.
    elif section == 18 and o.name.startswith('Ogrodzenie'):
        ratio = .75
    elif section == 10:
        ratio = .42 if not o.name.startswith('Napis') else .24
    elif section == 15:
        ratio = .32 if not o.name.startswith('Napis') else .16
    elif section == 16:
        ratio = .34
    elif section in (5,6,7,8) and size > 1:
        ratio = .15
    elif section == 4:
        ratio = .19
    elif o.name.startswith(('Ogrodzenie', 'Wodospady', 'Fontanna', 'Wodny fort')):
        ratio = .2
    elif section == 11:
        ratio = .085
    elif section == 3:
        ratio = .045
    else:
        ratio = .062 if size >= 4 else .03
    # Małe ruchome obiekty nie zostawiają nieruchomych kopii poza budynkiem.
    if not inside and o.animation_data and not keep:
        continue
    if not plant and size < .6:
        continue
    key = (o.data, ratio)
    if key not in unique:
        unique[key] = o
        if ratio < 1 and tri > 16 and not plant:
            # A mesh often has duplicated seams (one face per colour). Weld only in the working LOD.
            weld = o.modifiers.new('MM127 spaw', 'WELD')
            weld.merge_threshold = .0001

            mod = o.modifiers.new('MM127 widok', 'DECIMATE')
            mod.ratio = max(12/tri,ratio)
            mod.use_collapse_triangulate = True
    groups[group].append((o, key))
assert len(doors) == 8 and all('H'+str(i) in groups for i in range(5,9))
dg = bpy.context.evaluated_depsgraph_get()
cache = {k:v.evaluated_get(dg).data for k,v in unique.items()}
def geometry(m):
    m.calc_loop_triangles()
    vs = np.empty(len(m.vertices)*3,'<f4')
    m.vertices.foreach_get('co',vs)
    ix = np.empty(len(m.loop_triangles)*3,'<i4')
    m.loop_triangles.foreach_get('vertices',ix)
    idx = np.empty(len(m.loop_triangles),'<i4')
    m.loop_triangles.foreach_get('material_index',idx)
    colors = np.array([tuple(s.diffuse_color) if s else (1,1,1,1) for s in m.materials] or [(1,1,1,1)])
    return vs.reshape(-1,3), ix.reshape(-1,3), np.rint(colors[idx].clip(0,1)*255).astype('u1')
def canopy(obj):
    # Redukcja QEM usuwała prawie wszystkie osobne, cienkie listki. Zachowaj
    # skrajne punkty rzeczywistych gałęzi, osobno pień i sektory korony.
    import bmesh
    v, faces, colors = geometry(obj.data)
    mid = v[faces].mean(axis=1)
    tree = obj.name.startswith(('Palma','Cyprys','Oliwka'))
    bark = (colors == np.rint(np.array(obj.data.materials[0].diffuse_color)*255)).all(axis=1) if tree else np.zeros(len(faces),bool)
    palm = obj.name.startswith('Palma')
    parts = np.zeros(len(faces),int)
    if palm:
        top = mid[bark]
        centre = top[top[:,2] > top[:,2].max()*.94,:2].mean(axis=0)
        xy = mid[:,:2]-centre
        parts = np.floor((np.arctan2(xy[:,1],xy[:,0])+math.pi)*18/(2*math.pi)).astype(int)%18
    parts[bark] = -1
    vs,ts,cs = [],[],[]
    for key in np.unique(parts):
        mask = np.where(parts==key)[0]
        pts = v[np.unique(faces[mask].reshape(-1))]
        # Punkty podporowe w kierunkach równomiernie rozłożonych na sferze.
        count = 22 if key == -1 else 16 if palm or not tree else 36
        z = np.linspace(-1,1,count)
        angle = np.arange(count)*math.pi*(3-math.sqrt(5))
        radius = np.sqrt(1-z*z)
        directions = np.stack([np.cos(angle)*radius,np.sin(angle)*radius,z])
        score = (pts-pts.mean(0))/np.maximum(.0001,np.ptp(pts,axis=0))
        picked = pts[np.unique((score @ directions).argmax(axis=0))]
        if len(picked) < 4:
            continue
        bm = bmesh.new()
        try:
            for p in picked:
                bm.verts.new(p)
            bmesh.ops.convex_hull(bm,input=list(bm.verts),use_existing_faces=False)
            bmesh.ops.triangulate(bm,faces=list(bm.faces))
            bm.verts.index_update()
            offset = len(vs)
            vs.extend(tuple(p.co) for p in bm.verts)
            for f in bm.faces:
                ts.append([p.index+offset for p in f.verts])
                pt = np.asarray(f.calc_center_median())
                cs.append(colors[mask[np.sum((mid[mask]-pt)**2,axis=1).argmin()]])
        finally:
            bm.free()
    if not len(ts):
        raise ValueError(obj.name)
    return np.asarray(vs),np.asarray(ts),np.asarray(cs,dtype='u1')

geometry_cache = {k:(canopy(unique[k]) if k[1] == 0 else geometry(m)) for k,m in cache.items()}
stream = (out/'Widok.bytes').open('wb')
stream.write(b'AQV1')
stream.write(struct.pack('<i', len(groups)))
for pos in doors:
    stream.write(struct.pack('<fff',pos.x,pos.z,pos.y))
total = 0
for group,items in sorted(groups.items()):
    vertices, indices, colours, n = [], [], [], 0
    for obj,key in items:
        v, ix, c = geometry_cache[key]
        if not len(ix):
            continue
        mat = np.asarray(obj.matrix_world)
        world = v @ mat[:3,:3].T + mat[:3,3]
        vertices.append(world[:,[0,2,1]])
        indices.append(n + (ix[:,[0,2,1]] if np.linalg.det(mat[:3,:3])>0 else ix))
        colours.append(c)
        n += len(v)
    if not n:
        raise ValueError(group)
    v = np.concatenate(vertices).astype('<f4')
    ix = np.concatenate(indices).astype('<i4')
    c = np.concatenate(colours)
    assert len(group)<128 and np.isfinite(v).all() and ix.min()>=0 and ix.max()<n
    used, remap = np.unique(ix.reshape(-1),return_inverse=True)
    v = v[used]
    ix = remap.reshape(-1,3).astype('<i4')
    n = len(v)
    stream.write(bytes([len(group)]) + group.encode('ascii'))
    stream.write(struct.pack('<i',len(members[group])))
    for name,p in members[group]:
        data = name.encode('utf-8')
        assert len(data) < 128
        stream.write(bytes([len(data)]) + data + struct.pack('<fff',p.x,p.z,p.y))
    stream.write(struct.pack('<iii',counts[group], n, len(ix)))
    stream.write(v.tobytes()+ix.tobytes()+c.tobytes())
    total += len(ix)
    print(group, counts[group], n, len(ix))
stream.close()
print('Aquapark', sum(counts.values()), '->', total, 'tris')
