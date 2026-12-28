import json,struct,numpy as np
def wczytaj(p):
    b=open(p,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; g=json.loads(b[20:20+n]); d=b[20+n+8:]
    T={5123:'<u2',5125:'<u4',5126:'<f4',5121:'u1'}; C={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
    def acc(i):
        a=g['accessors'][i]; v=g['bufferViews'][a['bufferView']]; o=v.get('byteOffset',0)+a.get('byteOffset',0); c=C[a['type']]; t=np.dtype(T[a['componentType']]); st=v.get('byteStride',0)
        if st and st!=t.itemsize*c: return np.lib.stride_tricks.as_strided(np.frombuffer(d,t,offset=o,count=1),(a['count'],c),(st,t.itemsize)).copy()
        return np.frombuffer(d,t,a['count']*c,o).reshape(-1,c)
    def mac(n):
        if 'matrix' in n: return np.array(n['matrix']).reshape(4,4).T
        m=np.eye(4); q=n.get('rotation',[0,0,0,1]); x,y,z,w=q; r=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]); m[:3,:3]=r*np.array(n.get('scale',[1,1,1])); m[:3,3]=n.get('translation',[0,0,0]); return m
    out=[]
    def idz(i,M):
        n=g['nodes'][i]; M=M@mac(n)
        if 'mesh' in n:
            for p in g['meshes'][n['mesh']]['primitives']:
                v=acc(p['attributes']['POSITION']); v=(np.c_[v,np.ones(len(v))]@M.T)[:,:3]; v=v*np.array([-1,1,1]); f=acc(p['indices']).reshape(-1,3).astype(int) if 'indices' in p else np.arange(len(v)).reshape(-1,3)
                out.append((n.get('name','?'),g['materials'][p['material']]['name'] if 'material' in p else '',v,f))
        for c in n.get('children',[]): idz(c,M)
    for i in g['scenes'][g.get('scene',0)]['nodes']: idz(i,np.eye(4))
    return out,g
