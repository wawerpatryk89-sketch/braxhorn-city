import json,struct,numpy as np,os
U='/mnt/user-data/uploads/BRAXHORN/ProjektURP/Assets/WyspaZwierzat/'; PI='/mnt/user-data/uploads/BRAXHORN/pilot/'
N=4097
def raw(p): return np.fromfile(p,'<u2').reshape(N,N).astype('f4')/65535*250-50
def glb(p):
    b=open(p,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+n]); o=20+n+8; buf=memoryview(b)[o:]
    T={5120:'i1',5121:'u1',5122:'<i2',5123:'<u2',5125:'<u4',5126:'<f4'}; C={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
    def acc(i):
        a=j['accessors'][i]; v=j['bufferViews'][a['bufferView']]; c=C[a['type']]; t=np.dtype(T[a['componentType']]); s=v.get('byteStride',t.itemsize*c); of=v.get('byteOffset',0)+a.get('byteOffset',0)
        r=np.ndarray((a['count'],c),t,buf,of,(s,t.itemsize)).copy(); 
        if a.get('normalized'): r=r/np.iinfo(t).max
        return r
    out=[]
    def mat(n):
        if 'matrix' in n: return np.array(n['matrix'],float).reshape(4,4).T
        m=np.eye(4); 
        if 'rotation' in n:
            x,y,z,w=n['rotation']; m[:3,:3]=[[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]
        if 'scale' in n: m[:3,:3]=m[:3,:3]*np.array(n['scale'])
        if 'translation' in n: m[:3,3]=n['translation']
        return m
    def idz(i,M):
        n=j['nodes'][i]; M=M@mat(n)
        if 'mesh' in n:
            for q in j['meshes'][n['mesh']]['primitives']:
                v=acc(q['attributes']['POSITION']).astype(float); v=v@M[:3,:3].T+M[:3,3]; v[:,0]*=-1; t=acc(q['indices']).reshape(-1,3).astype(int) if 'indices' in q else np.arange(len(v)).reshape(-1,3); out.append((n.get('name','?'),j['materials'][q['material']]['name'] if 'material' in q else '',v,t))
        for c in n.get('children',[]): idz(c,M)
    for i in j['scenes'][j.get('scene',0)]['nodes']: idz(i,np.eye(4))
    return out
def g(h,x,z):
    a=(np.asarray(x)+1024)*2; b=(np.asarray(z)+1024)*2; i=np.clip(np.floor(a).astype(int),0,N-2); k=np.clip(np.floor(b).astype(int),0,N-2); u=a-i; w=b-k
    return h[k,i]*(1-u)*(1-w)+h[k,i+1]*u*(1-w)+h[k+1,i]*(1-u)*w+h[k+1,i+1]*u*w
