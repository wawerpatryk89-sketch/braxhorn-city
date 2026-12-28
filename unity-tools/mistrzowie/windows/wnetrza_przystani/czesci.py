import json,struct,sys,numpy as np
f=sys.argv[1]; nz=sys.argv[2:]
b=open(f,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+n]); B=b[28+n:]; A=j['accessors']; V=j['bufferViews']; N=j['nodes']
T={5126:'<f4',5123:'<u2',5125:'<u4',5121:'u1'}; C={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
def acc(i):
    a=A[i]; v=V[a['bufferView']]; o=v.get('byteOffset',0)+a.get('byteOffset',0); c=C[a['type']]; t=np.dtype(T[a['componentType']]); st=v.get('byteStride',0) or c*t.itemsize
    if st==c*t.itemsize: return np.frombuffer(B,t,a['count']*c,o).reshape(-1,c)
    return np.stack([np.frombuffer(B,t,c,o+k*st) for k in range(a['count'])])
par={c:i for i,x in enumerate(N) for c in x.get('children',[])}
exec(open('/tmp/glbn.py').read().split('def M(i):')[1].join(['def M(i):','']).split('for i,x in enumerate(N):')[0]) if 0 else None
if __name__=='__main__':
    for i,x in enumerate(N):
        if x.get('name') in nz and 'mesh' in x:
            t=np.array(x.get('translation',[0,0,0])); print('==',x['name'],t,x.get('rotation'),x.get('scale'))
            for k,p in enumerate(j['meshes'][x['mesh']]['primitives']):
                P=acc(p['attributes']['POSITION'])+t; I=acc(p['indices']).reshape(-1,3); m=j['materials'][p['material']]['name']; P=P*[-1,1,1]; print(k,m,len(I),np.round(P.min(0),2),np.round(P.max(0),2))
