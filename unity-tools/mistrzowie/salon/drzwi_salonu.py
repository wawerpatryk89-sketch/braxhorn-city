"""Articulate the owner's staged, +Z-forward showroom GLBs. Split the existing skin,
glazing and side linings on the shutlines, keeping UVs, materials and closed poses.
All dimensions below are fractions of each particular model's measured side elevation.
Only the staged files are written. Source archives and their digests stay authoritative.
"""
import copy
import re
import logging
from pathlib import Path

import numpy as np
from cofnij_za_szybe import czytaj, zapisz, swiat


# Rear-to-front, bottom-to-top coordinates of the side elevation. The hinge is at
# the leading edge at the beltline. L8 and Titan each have two independently hinged rows.
def door(z0, z1, sill, belt, roof, rear_top, front_top, inset=.25, rear_foot=.022):
    return [(z0 + rear_foot, sill), (z1 - .008, sill), (z1, belt),
            (front_top, roof), (rear_top, roof), (z0, belt)], (z1, belt), inset


PROFILES = {
    'gt6_bx10007':      [door(.284, .575, .178, .57, .933, .324, .46)],
    's2_spider_bx10008':[door(.373, .715, .164, .593, .735, .373, .686, .25, .077)],
    'roadster_bx10009': [door(.279, .597, .183, .607, .750, .279, .574, .25, .057)],
    'metalik_bx10010':  [door(.286, .612, .154, .685, .736, .286, .603, .21)],
    'l8_bx10011':       [door(.486, .691, .175, .675, .960, .484, .587),
                          door(.271, .481, .175, .675, .960, .298, .463, .23, .033)],
    'shooting_bx10012': [door(.323, .659, .146, .666, .937, .350, .505, .24, .075)],
    'coupe_bx10013':    [door(.318, .677, .160, .645, .945, .389, .493)],
    'graphite_bx10014': [door(.285, .641, .158, .629, .942, .375, .504)],
    'storm_bx10016':    [door(.312, .651, .165, .643, .925, .365, .508)],
    'hyper_bx10017':    [door(.328, .708, .165, .608, .917, .421, .557)],
    'titan_bx10015':    [door(.497, .661, .271, .595, .929, .504, .558),
                          door(.323, .489, .271, .595, .929, .333, .485)],
}
# Dense exterior meshes may include both fixed and moving panels. Apply the same
# cut to their underlying shell and linings, otherwise it would still block entry.
CANDIDATE = re.compile(r'body|karoser|nadwozie|glaz|glasshouse|side glass|door|panels|bonnet, doors|'
                       r'coachwork|interior tub|cab(in|ina).*(trim|boczki)|canopy|windscreen and mirror|'
                       r'podsufitka|szyby.*boczne|szyba.*bocz|trim, lights and seats|metallic body', re.I)
DT = {5120:'i1', 5121:'u1', 5122:'<i2', 5123:'<u2', 5125:'<u4', 5126:'<f4'}
NC = {'SCALAR':1, 'VEC2':2, 'VEC3':3, 'VEC4':4}


def read_acc(j, data, k):
    a = j['accessors'][k]
    v = j['bufferViews'][a['bufferView']]
    dt = np.dtype(DT[a['componentType']])
    cnt = NC[a['type']]
    offset = v.get('byteOffset', 0) + a.get('byteOffset', 0)
    return np.ndarray((a['count'], cnt), dt, data, offset=offset,
                      strides=(v.get('byteStride', cnt * dt.itemsize), dt.itemsize)).copy()


def positions(j, data, pr, world):
    idx = pr['attributes']['POSITION']
    a = read_acc(j, data, idx)
    if j['accessors'][idx].get('normalized'):
        a = np.maximum(a / np.iinfo(a.dtype).max, -1.)
    return a @ world[:3, :3].T + world[:3, 3]


def append_acc(j, data, array, desc, target):
    arr = np.ascontiguousarray(array)
    # For quantized vertex attributes glTF requires a four-byte stride, including VEC3.
    stride = arr.dtype.itemsize * arr.shape[1]
    pad = (-stride) % 4 if target == 34962 else 0
    raw = arr.view(np.uint8).reshape(len(arr), stride)
    if pad: raw = np.pad(raw, ((0, 0), (0, pad)))
    data.extend(b'\0' * (-len(data) % 4))
    view = dict(buffer=0, byteOffset=len(data), byteLength=raw.nbytes, target=target)
    if pad: view['byteStride'] = stride + pad
    data.extend(raw.tobytes())
    j['bufferViews'].append(view)
    acc = {k:v for k,v in desc.items() if k in ('type','componentType','normalized')}
    acc.update(bufferView=len(j['bufferViews'])-1, count=len(arr),
               min=arr.min(0).tolist(), max=arr.max(0).tolist())
    j['accessors'].append(acc)
    return len(j['accessors'])-1


class Partition:
    """Partition indexed triangles against planes. New vertices remember their original
    edge and interpolation fraction, so positions, UV seams and normals all agree."""
    def __init__(self, xyz):
        self.points = xyz
        self.edges = []

    def intersections(self, ia, ib, da, db):
        t = (da / (da-db))[:, None]
        start = len(self.points)
        p = self.points[ia] + (self.points[ib]-self.points[ia])*t
        self.points = np.concatenate((self.points,p))
        self.edges.append((ia,ib,t))
        return np.arange(start,start+len(p))

    def cut(self, tri, planes):
        inside = tri
        outside = []
        for normal, offset in planes:
            if not len(inside): break
            d = self.points @ normal + offset
            sides = d[inside] >= -1e-10
            count = sides.sum(1)
            outside.append(inside[count == 0])
            keep = [inside[count == 3]]
            for m in (1, 2):
                mask = count == m
                if not mask.any(): continue
                elems = inside[mask]
                unique = (sides[mask] == (m == 1)).argmax(1)
                rows = np.arange(len(elems))
                a = elems[rows, unique]
                b = elems[rows,(unique+1)%3]
                c = elems[rows,(unique+2)%3]
                ab = self.intersections(a, b, d[a], d[b])
                ac = self.intersections(a, c, d[a], d[c])
                small = np.stack((a,ab,ac),1)
                large = np.vstack((np.stack((ab,b,c),1),np.stack((ab,c,ac),1)))
                keep.append(small if m == 1 else large)
                outside.append(large if m == 1 else small)
            inside = np.vstack(keep)
        return np.vstack(outside) if outside else tri[:0], inside

    def attributes(self, raw, sem):
        a = raw.astype(float)
        for ia, ib, t in self.edges:
            a = np.concatenate((a,a[ia]+(a[ib]-a[ia])*t))
        if sem in ('NORMAL','TANGENT') and len(a)>len(raw):
            n = a[len(raw):,:3]
            target = 1 if raw.dtype.kind == 'f' else np.iinfo(raw.dtype).max
            n *= target / np.maximum(1.e-10, np.linalg.norm(n,axis=1))[:,None]
        if raw.dtype.kind != 'f':
            lim = np.iinfo(raw.dtype)
            a = np.clip(np.rint(a),lim.min,lim.max)
        return a.astype(raw.dtype)


def planes_for(poly, sign, inset):
    # Polygon winding can change at an open roadster's belt. Convex hull guarantees
    # consistently inward half-planes, including when two profile corners coincide.
    points = sorted(set(poly))
    def hull_half(ps):
        h = []
        for p in ps:
            while len(h) >= 2:
                a,b = h[-2:]
                if (b[0]-a[0])*(p[1]-a[1])-(b[1]-a[1])*(p[0]-a[0]) > 0: break
                h.pop()
            h.append(p)
        return h
    h = hull_half(points)[:-1] + hull_half(points[::-1])[:-1]
    out = [(np.array([float(sign),0,0]), -(1-inset) if sign == 1 else inset)]
    for (z,y),(z2,y2) in zip(h,h[1:]+h[:1]):
        dz,dy = z2-z,y2-y
        out.append((np.array([0,dz,-dy]), dy*z-dz*y))
    return out


def node(j, desc):
    j['nodes'].append(desc)
    return len(j['nodes'])-1


def mesh(j, name, prs):
    j['meshes'].append(dict(name=name,primitives=prs))
    return len(j['meshes'])-1


def attach(j, pivot, hinge, name, world, prs):
    mat = world.copy()
    mat[:3,3] -= hinge
    child = node(j,dict(name=name, matrix=mat.T.ravel().tolist(), mesh=mesh(j,name,prs)))
    j['nodes'][pivot]['children'].append(child)


def profile_from_panes(j, data, original, lo, size, templates):
    """The Tripo side glazing was cut along the seals in its original atlas.
    Measure its top edge and forward edge from both sides of this particular mesh.
    The rear glazing belongs to the hatch. Its surface normal filters it out."""
    samples = []
    for _, n, world in original:
        if not n.get('name','').startswith('Szyby | boczne'): continue
        for p in j['meshes'][n['mesh']]['primitives']:
            xyz = positions(j,data,p,world)
            ix = read_acc(j,data,p['indices']).reshape(-1,3)
            t = xyz[ix]
            normal = np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
            length = np.maximum(1.e-12, np.linalg.norm(normal,axis=1))
            side = np.abs(normal[:,0])/length > .66
            pts = (t[side].reshape(-1,3)-lo)/size
            samples.append(pts[np.abs(pts[:,0]-.5)>.23])
    if not samples or not any(len(s) for s in samples):
        raise ValueError('No measurable side window on this body')
    pts = np.vstack(samples)
    profiles = []
    for row,(template,_,inset) in enumerate(templates):
        start = min(z for z,_ in template)
        end = max(z for z,_ in template)
        margin = .007 if len(templates)>1 else .052
        window = pts[(pts[:,2]>start-margin)&(pts[:,2]<end+margin)]
        if len(window)<9: raise ValueError('No measured side glazing for row '+str(row))
        back,front = np.quantile(window[:,2],[.01,.99])
        if front-back < .10: raise ValueError('Side glazing is too narrow for row '+str(row))
        sill = min(y for _,y in template)
        belt = np.quantile(window[:,1],.035)
        outer = [(back+.025,sill),(front-.008,sill),(front+.006,belt)]
        # A short convex outline follows the fixed roof while carrying the side pane.
        for left,right in zip(np.linspace(back,front,7)[:-1],np.linspace(back,front,7)[1:]):
            band = window[(window[:,2]>=left)&(window[:,2]<=right)]
            if not len(band): continue
            top = band[band[:,1]>=np.quantile(band[:,1],.93)]
            outer.append((float(np.median(top[:,2])),float(top[:,1].max()+.004)))
        outer.append((back-.004,belt))
        profiles.append((outer,(front+.006,belt),inset))
    return profiles


def split(path, key, donor=None):
    j, initial = czytaj(path)
    if any(n.get('name','').startswith('BX_DoorPivot_') for n in j['nodes']): return
    source = bytes(initial)
    data = initial
    if donor is not None:
        add_cabin(j,data,donor,key)
        source = bytes(data)
    scene = j['scenes'][j.get('scene', 0)]['nodes']
    original = [(i,n,swiat(j,i)) for i,n in enumerate(j['nodes']) if 'mesh' in n]
    lo = np.full(3,np.inf)
    hi = -lo
    for i,n,world in original:
        for p in j['meshes'][n['mesh']]['primitives']:
            a = positions(j,source,p,world)
            lo = np.minimum(lo,a.min(0))
            hi = np.maximum(hi,a.max(0))
    size = hi-lo
    pivots = {}
    profiles = PROFILES[key]
    if key.endswith(('15','16','17')):
        profiles = profile_from_panes(j,source,original,lo,size,profiles)
    for row,(poly,(z,y),inset) in enumerate(profiles):
        for sign,side in ((1,'L'),(-1,'R')):
            code = ('F' if row==0 else 'R')+side
            # Measure the actual skin at the hinge, disregarding the mirror arm's outer tip.
            at = []
            for i,n,m in original:
                if not CANDIDATE.search(n.get('name','')) or 'mirror' in n.get('name','').lower(): continue
                for pr in j['meshes'][n['mesh']]['primitives']:
                    pts = (positions(j,source,pr,m)-lo)/size
                    mask = ((pts[:,0]-.5)*sign > .25) & (abs(pts[:,1]-y)<.074) & (abs(pts[:,2]-z)<.035)
                    if mask.any(): at.extend(pts[mask,0].tolist())
            x = np.quantile(at, .7 if sign>0 else .3) if at else (.9 if sign>0 else .1)
            hinge = lo + np.array([x,y,z])*size
            pivot = node(j,dict(name='BX_DoorPivot_'+code,translation=hinge.tolist(),children=[]))
            scene.append(pivot)
            pivots[code] = (pivot,hinge,planes_for(poly,sign,inset))
    counts = {k:0 for k in pivots}
    for i,n,w in original:
        name = n.get('name','')
        if not CANDIDATE.search(name) or 'GT6 cabin' in name: continue
        prs = j['meshes'][n['mesh']]['primitives']
        groups = {k:[] for k in pivots}
        base = []
        for pr in prs:
            if pr.get('mode',4)!=4 or 'targets' in pr: raise ValueError((key,name,'unsupported topology'))
            xyz = (positions(j,source,pr,w)-lo)/size
            ind = (read_acc(j,source,pr['indices']).ravel() if 'indices' in pr else np.arange(len(xyz))).astype(np.int64).reshape(-1,3)
            part = Partition(xyz)
            moved = {}
            # Respect complete, individually authored components and their fasteners.
            whole = None
            own = re.fullmatch(r'Door \| (front|rear) (left|right)',name,re.I)
            if own:
                whole = own[1][0].upper()+own[2][0].upper()
            elif 'door mirror' in name.lower() or name.startswith('Door card |'):
                if xyz[:,0].min()>.5: whole='FL'
                if xyz[:,0].max()<.5: whole='FR'
            if whole:
                groups[whole].append(pr)
                counts[whole] += len(ind)
                continue
            for code, (_,_,planes) in pivots.items():
                # Reject triangles wholly outside any plane first, to avoid tessellating
                # unrelated fenders, sills and roof before discovering they stay fixed.
                if not len(ind): break
                relevant = np.ones(len(ind),bool)
                for axis,b in planes:
                    d = part.points @ axis + b
                    relevant &= (d[ind] >= -1e-10).any(1)
                if not relevant.any(): continue
                remain,moving = part.cut(ind[relevant],planes)
                if len(moving):
                    moved[code] = moving
                    ind = np.concatenate((ind[~relevant],remain))
            if not moved:
                base.append(pr)
                continue
            expanded = {}
            for sem, a in pr['attributes'].items():
                expanded[sem] = part.attributes(read_acc(j,source,a),sem)
            def piece(tris):
                # A moving renderer owns just its vertices. Source-wide bounds
                # on a shared accessor would cover the whole car after it swings.
                used,indices = np.unique(tris,return_inverse=True)
                attrs = {sem:append_acc(j,data,pts[used],j['accessors'][pr['attributes'][sem]],34962)
                         for sem,pts in expanded.items()}
                dtype,component = ('<u2',5123) if len(used)<=65535 else ('<u4',5125)
                idx = append_acc(j,data,indices.astype(dtype).reshape(-1,1),dict(type='SCALAR',componentType=component),34963)
                return dict(pr,attributes=attrs,indices=idx)
            for code,tris in moved.items():
                counts[code] += len(tris)
                groups[code].append(piece(tris))
            if len(ind): base.append(piece(ind))
        if not any(groups.values()): continue
        if base: n['mesh'] = mesh(j,name,base)
        else: del n['mesh']
        for k,parts in groups.items():
            if parts: attach(j,*pivots[k][:2],name,w,parts)
    if min(counts.values()) < 10: raise ValueError((key,'No real door surface',counts))
    # Discard unreferenced original accessors, primitive meshes and binary data. Imported
    # models keep their original materials, GLB textures and quantization extensions.
    compact(j,data)
    data = j.pop('_bin')
    j['buffers'][0]['byteLength'] = len(data)
    temp = path.with_suffix('.tmp')
    zapisz(temp,j,data)
    temp.replace(path)
    print('MISTRZOWIE_SALON_DRZWI',path.name,counts, 'cabin=', 'GT6' if donor else 'source')
    return counts


def compact(j, data):
    """This staging format is a static GLB (images, meshes and embedded buffers)."""
    if any(j.get(k) for k in ('skins','animations')): raise ValueError('animated input')
    meshes = sorted({n['mesh'] for n in j['nodes'] if 'mesh' in n})
    m_map = {k:i for i,k in enumerate(meshes)}
    for n in j['nodes']:
        if 'mesh' in n: n['mesh'] = m_map[n['mesh']]
    j['meshes'] = [j['meshes'][i] for i in meshes]
    parts = list({id(p):p for m in j['meshes'] for p in m['primitives']}.values())
    used = sorted({x for p in parts for x in list(p['attributes'].values())+([p['indices']] if 'indices' in p else [])})
    a_map = {k:i for i,k in enumerate(used)}
    for p in parts:
        p['attributes'] = {k:a_map[v] for k,v in p['attributes'].items()}
        if 'indices' in p: p['indices'] = a_map[p['indices']]
    j['accessors'] = [j['accessors'][i] for i in used]
    entries = j['accessors'] + [im for im in j.get('images',[]) if 'bufferView' in im]
    views = sorted({en['bufferView'] for en in entries})
    v_map = {k:i for i,k in enumerate(views)}
    j['bufferViews'] = [j['bufferViews'][i] for i in views]
    for en in entries: en['bufferView'] = v_map[en['bufferView']]
    out = bytearray()
    for v in j['bufferViews']:
        off = v.get('byteOffset',0)
        out.extend(b'\0'*(-len(out)%4))
        v['byteOffset'] = len(out)
        out.extend(data[off:off+v['byteLength']])
    j['_bin'] = out


def add_cabin(j, data, path, key):
    """Copy genuine GT6 seats, controls, carpet and dashboard into the two coupé shells.
    Remap only resources referenced by the cabin. The GT6 exterior is never imported."""
    d,raw = czytaj(path)
    index = {}
    def transfer(table, i):
        slot = (table,i)
        if slot in index: return index[slot]
        obj = copy.deepcopy(d[table][i])
        if table == 'meshes':
            for p in obj['primitives']:
                p['attributes'] = {k:transfer('accessors',v) for k,v in p['attributes'].items()}
                if 'indices' in p: p['indices'] = transfer('accessors',p['indices'])
                if 'material' in p: p['material'] = transfer('materials',p['material'])
        elif table == 'materials':
            def texrefs(obj):
                for k,v in obj.items():
                    if isinstance(v,dict):
                        if 'texture' in k.lower() and 'index' in v:
                            v['index'] = transfer('textures',v['index'])
                        else: texrefs(v)
            texrefs(obj)
        elif table == 'textures':
            for k,t in (('sampler','samplers'),('source','images')):
                if k in obj: obj[k] = transfer(t,obj[k])
            for ext in obj.get('extensions',{}).values():
                if 'source' in ext: ext['source'] = transfer('images',ext['source'])
        elif table in ('accessors','images') and 'bufferView' in obj:
            obj['bufferView'] = transfer('bufferViews',obj['bufferView'])
        elif table == 'bufferViews':
            start = obj.get('byteOffset',0)
            data.extend(b'\0'*(-len(data)%4))
            obj['byteOffset'] = len(data)
            data.extend(raw[start:start+obj['byteLength']])
        arr = j.setdefault(table,[])
        index[slot] = len(arr)
        arr.append(obj)
        return index[slot]
    for field in ('extensionsUsed','extensionsRequired'):
        if d.get(field): j[field] = sorted(set(j.get(field,[])+d[field]))
    # Both sports coupés use a two-seat cabin. Fit the donor in the original
    # metre-based frame, with the tops of the seats below the roof.
    offset = [0,.015,.15] if key.startswith('coupe') else [0,-.005,.10]
    parent = node(j,dict(name='GT6 cabin | BX 10007',translation=offset,scale=[.94,.90,.96],children=[]))
    j['scenes'][j.get('scene',0)]['nodes'].append(parent)
    selected = re.compile(r'^(Seat \| |Steering wheel \| |15 Instrument panel|16 Driver controls|14 Cabin \| )')
    seats = 0
    for i,n in enumerate(d['nodes']):
        name = n.get('name','')
        if 'mesh' not in n or not selected.match(name): continue
        if name.startswith('Seat |'): seats += 1
        part_mesh = transfer('meshes',n['mesh'])
        if name.startswith('14 Cabin'):
            # The GT6's built-in door armrests must stay with its own doors.
            # Only the central console and carpet belong in a donor cabin.
            keep = []
            for pr, transplanted in zip(d['meshes'][n['mesh']]['primitives'],j['meshes'][part_mesh]['primitives']):
                xyz = positions(d,raw,pr,swiat(d,i))
                ix = (read_acc(d,raw,pr['indices']).ravel() if 'indices' in pr else np.arange(len(xyz))).reshape(-1,3)
                floor = 'carpet' in d['materials'][pr.get('material',0)].get('name','').lower()
                t = ix if floor else ix[np.abs(xyz[ix,0].mean(1)) <= .32]
                if len(t):
                    attr = append_acc(j,data,t.astype('<u4').reshape(-1,1),dict(type='SCALAR',componentType=5125),34963)
                    keep.append(dict(transplanted,indices=attr))
            part_mesh = mesh(j,name,keep)
        child = node(j,dict(name='GT6 cabin | '+name,matrix=swiat(d,i).T.ravel().tolist(),mesh=part_mesh))
        j['nodes'][parent]['children'].append(child)
    if seats != 2: raise ValueError(('GT6 donor',seats))


def install(root):
    root = Path(root)
    for suffix in ('','_lod1'):
        donor = root/'pojazdy_salon_01'/('gt6_bx10007'+suffix+'.glb')
        for key in sorted(PROFILES, key=lambda k: k.startswith('gt6_')):
            path = root/('pojazdy_salon_02' if key.endswith(('15','16','17')) else 'pojazdy_salon_01')/(key+suffix+'.glb')
            if path.exists():
                try:
                    split(path,key,donor if key.startswith(('coupe_','graphite_')) else None)
                except (ValueError, OSError, IndexError, KeyError) as error:
                    # Each write uses a temporary sibling. A malformed model retains its
                    # complete original, the other cars and the city's other media still stage.
                    logging.error('MISTRZOWIE_SALON_DRZWI_FAILED %s: %s',path.name,error)


if __name__ == '__main__':
    import sys
    install(sys.argv[1])
