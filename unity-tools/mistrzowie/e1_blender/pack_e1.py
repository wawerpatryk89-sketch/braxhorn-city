"""Pack the evaluated Blender surfaces for the Champions editor. Python, numpy and meshoptimizer 0.2.30a0."""
from pathlib import Path
from collections import defaultdict
import io, sys, json, struct, gzip, hashlib
import numpy as np
import meshoptimizer

ZONES = ('01','01B','02','03','04M','05','06','07','08','10','10B','10C')
def write(f, fmt, *args):
    f.write(struct.pack('<'+fmt,*args))
def label(f, text):
    data=text.encode()
    write(f,'H',len(data))
    f.write(data)

def material(name, rgba):
    if rgba[3]<.99 or rgba[6]>.3: return name
    if name.startswith('Klon /'): return 'Maple'
    if name.startswith(('Dąb','Orzech')): return 'Oak'
    if name.startswith(('Sukno','Aksamit','Welur','Plusz')): return 'Cloth'
    if name.startswith(('Marmur','Nero')): return 'Stone'
    if name.startswith('Liście'): return 'Leaf'
    if rgba[5]>.56: return 'Metal'
    if rgba[4]>.45: return 'Matte'
    return 'Satin'

def reduce_mesh(p, n, faces, text):
    # Collapse curved sections within the same material only. Keep silhouettes and split normals.
    packed=np.column_stack((p,n)).astype('f')
    _,key,rev=np.unique(packed.view('V24').ravel(), return_index=True, return_inverse=True)
    ids=rev.ravel()[faces.ravel()].astype('uint32')
    v=np.ascontiguousarray(p[key],dtype='f')
    ns=np.ascontiguousarray(n[key],dtype='f')
    if len(ids)>108:
        ix=np.empty_like(ids)
        ratio=.44 if text else .14
        goal=int(len(ids)*ratio)//3*3
        k=meshoptimizer.simplify(ix,ids,v,
            target_index_count=goal,target_error=.001 if text else float(min(.024,.004/max(.01,np.ptp(v,axis=0).max()))))
        if k>=3: ids=ix[:k]
    keep,remap=np.unique(ids,return_inverse=True)
    return v[keep],ns[keep],remap.reshape(-1,3)

def process(zone, folder, palette):
    src=np.load(folder/(zone+'.npz'))
    groups, mats, skipped=json.loads(str(src['meta']))
    cache={}
    def read(key, text):
        if key not in cache:
            p,n,t,c,names=[src[x+key] for x in 'pntcm']
            parts=[]
            for index in np.unique(c):
                name=str(names[index])
                vals=mats[name]
                style=material(name,vals)
                if style not in palette: palette[style]=vals
                color=tuple(np.rint(np.power(np.clip(vals[:3],0,1),1/2.2)*255).astype('u1'))
                parts.append((style,color,*reduce_mesh(p,n,t[c==index],text)))
            cache[key]=parts
        return cache[key]
    proto=defaultdict(list)
    layers=defaultdict(lambda:defaultdict(list))
    def add(gid,ref,matrix,text):
        if ref.startswith('@'):
            for _,child,tr,body in groups[ref[1:]]:
                add(gid,child,matrix@np.array(tr),body)
            return
        a=matrix[:3,:3]
        b=matrix[:3,3]
        for style,color,p,n,tri in read(ref,text):
            v=p@a.T+b
            normals=n@np.linalg.inv(a)
            normals/=np.maximum(1e-8,np.linalg.norm(normals,axis=1,keepdims=True))
            # Blender X,Y,Z -> Unity X,Z,Y, with opposite winding.
            v=v[:,[0,2,1]]
            normals=normals[:,[0,2,1]]
            dim=max(np.ptp(v,axis=0))
            tier=0 if dim>=2.15 or (zone.startswith('10') and (dim>=.65 or text)) else 1 if dim>=.3 else 2
            if gid.startswith(('Stół','E1 / Twin','Loża','Moduł','Zaplecze','VR','Automat','Cymbergaj','Hoker')): tier=min(tier,1)
            layers[gid][tier,style].append((v,normals,color,tri[:,[0,2,1]] if np.linalg.det(a)>0 else tri))
    unit=np.eye(4)
    for name,ref,tr,body in groups[zone]:
        tm=np.array(tr)
        if ref.startswith('@') and ref[1:].startswith(('Moduł','E1 / Twin','Loża','Stół','Lampa /','Hoker','Zaplecze','Kij klubowy','Palma','Kępa','Kula •','But do','Cymbergaj','Automat','Tablica /')):
            key=ref[1:]
            if key not in proto: add(key,ref,unit,'')
            proto[key].append((name,tm))
            continue
        tile='S'+zone
        if zone=='04M':
            tile+='-'+str(max(0,min(3,int((tm[0,3]-25)/3.2))))
        if tile not in proto: proto[tile].append((tile,unit))
        add(tile,ref,tm,body)
    data=io.BytesIO()
    count=0
    ntris=0
    instances=0
    for key,layer in layers.items():
        label(data,key)
        print('  ',key,len(proto[key]),sum(len(i[3]) for p in layer.values() for i in p)*len(proto[key]))
        write(data,'H',len(proto[key]))
        for name,m in proto[key]:
            label(data,name)
            # All top-level instances have uniform scale, no shear.
            scale=float(np.linalg.norm(m[:3,0]))
            a=m[:3,:3]/scale
            assert np.max(np.abs(a.T@a-unit[:3,:3]))<1e-5 and np.linalg.det(a)>0
            x,y,z=m[:3,3]
            write(data,'10f',x,z,y,scale,*a[[0,2,1],1],*a[[0,2,1],2])
        parts=[]
        for (tier,style),pieces in sorted(layer.items()):
            acc=[]
            size=0
            for part in pieces:
                if size+len(part[0])>62000:
                    parts.append((tier,style,acc))
                    acc=[];size=0
                acc.append(part)
                size+=len(part[0])
            if size: parts.append((tier,style,acc))
        write(data,'H',len(parts))
        for tier,style,items in parts:
            # Centred, 0.05 mm position increments, signed normal bytes, sRGB palette.
            verts=sum(len(i[0]) for i in items)
            indices=sum(i[3].size for i in items)
            assert 0<verts<65000
            write(data,'BBHI',tier,list(palette).index(style),verts,indices)
            buf=np.empty(verts,dtype=[('xyz','<i4',(3,)),('n','i1',(3,)),('rgb','u1',(3,))])
            idx=np.empty(indices,dtype='<u2')
            o=u=0
            for pos,nrm,col,tri in items:
                r=buf[o:o+len(pos)]
                r['xyz']=np.rint(pos*20000)
                r['n']=np.rint(np.clip(nrm,-1,1)*127)
                r['rgb']=col
                idx[u:u+tri.size]=tri.ravel()+o
                o+=len(pos);u+=tri.size
            data.write(buf.tobytes())
            data.write(idx.tobytes())
            count+=1
            instances+=len(proto[key])
            ntris+=indices//3*len(proto[key])
    print(zone,len(layers),count,instances,ntris,len(data.getvalue()),flush=True)
    return len(layers),data.getvalue(),ntris,instances

def build(tmp,dst):
    palette={}
    parts=[process(z,tmp,palette) for z in ZONES]
    file=io.BytesIO()
    file.write(b'E1F2')
    write(file,'B',len(palette))
    for name,vals in palette.items():
        label(file,name)
        write(file,'7f',*vals)
    write(file,'H',len(parts))
    for zone,(count,block,_,_) in zip(ZONES,parts):
        label(file,zone)
        write(file,'H',count)
        file.write(block)
    file.write(b'END!')
    dst.write_bytes(gzip.compress(file.getvalue(),compresslevel=8,mtime=0))
    print('BraxChampionsE1Blender.cs fingerprint',hashlib.sha256(dst.read_bytes()).hexdigest())
    print('TOTAL',len(palette),sum(r[2] for r in parts),sum(r[3] for r in parts),dst.stat().st_size,flush=True)

if __name__=='__main__':
    build(Path(sys.argv[1]),Path(sys.argv[2]))
