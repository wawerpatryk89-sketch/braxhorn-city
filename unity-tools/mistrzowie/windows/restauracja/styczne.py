import json,struct,numpy as np,sys
CT={5120:np.int8,5121:np.uint8,5122:np.int16,5123:np.uint16,5125:np.uint32,5126:np.float32}; NK={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
def dodaj(f,czy):
    b=open(f,'rb').read(); n=int.from_bytes(b[12:16],'little'); g=json.loads(b[20:20+n]); bn=bytearray(b[28+n:]); ile=0
    def a(i):
        x=g['accessors'][i]; v=g['bufferViews'][x['bufferView']]; o=v.get('byteOffset',0)+x.get('byteOffset',0); k=NK[x['type']]; t=CT[x['componentType']]; assert not v.get('byteStride') or v['byteStride']==k*t().nbytes; r=np.frombuffer(bn,t,x['count']*k,o).reshape(-1,k); return r.astype(np.float64)/65535 if x.get('normalized') and t==np.uint16 else r.astype(np.float64)
    for m in g['meshes']:
        for p in m['primitives']:
            A=p['attributes']; A.pop('COLOR_1',None)
            if 'TANGENT' in A or 'TEXCOORD_0' not in A or not czy(g['materials'][p['material']]['name']): continue
            P=a(A['POSITION']); N=a(A['NORMAL']); U=a(A['TEXCOORD_0']); t=a(p['indices']).astype(int).reshape(-1,3); e1,e2=P[t[:,1]]-P[t[:,0]],P[t[:,2]]-P[t[:,0]]; d1,d2=U[t[:,1]]-U[t[:,0]],U[t[:,2]]-U[t[:,0]]; d1=d1*[1,-1]; d2=d2*[1,-1]      # v w górę obrazu
            de=d1[:,0]*d2[:,1]-d2[:,0]*d1[:,1]; r=1/np.where(np.abs(de)<1e-14,1e-14,de); T=(e1*d2[:,1:2]-e2*d1[:,1:2])*r[:,None]; B=(e2*d1[:,0:1]-e1*d2[:,0:1])*r[:,None]; T/=np.maximum(np.linalg.norm(T,axis=1,keepdims=True),1e-12); B/=np.maximum(np.linalg.norm(B,axis=1,keepdims=True),1e-12); X=np.zeros_like(P); Y=np.zeros_like(P)
            for k in range(3): np.add.at(X,t[:,k],T); np.add.at(Y,t[:,k],B)
            X-=N*(X*N).sum(1,keepdims=True); l=np.linalg.norm(X,axis=1,keepdims=True); alt=np.cross(N,np.where(np.abs(N[:,1:2])<.9,[[0,1,0]],[[1,0,0]])); alt/=np.maximum(np.linalg.norm(alt,axis=1,keepdims=True),1e-9); X=np.where(l>1e-6,X/np.maximum(l,1e-9),alt); w=np.where((np.cross(N,X)*Y).sum(1)<0,-1.,1.)
            D=np.concatenate([X,w[:,None]],1).astype(np.float32)
            while len(bn)%4: bn.append(0)
            g['bufferViews'].append(dict(buffer=0,byteOffset=len(bn),byteLength=D.nbytes,target=34962)); bn.extend(D.tobytes()); g['accessors'].append(dict(bufferView=len(g['bufferViews'])-1,componentType=5126,count=len(D),type='VEC4')); A['TANGENT']=len(g['accessors'])-1; ile+=1
    while len(bn)%4: bn.append(0)
    g['buffers'][0]['byteLength']=len(bn); j=json.dumps(g,separators=(',',':'),ensure_ascii=False).encode(); j+=b' '*(-len(j)%4); open(f,'wb').write(struct.pack('<III',0x46546C67,2,28+len(j)+len(bn))+struct.pack('<II',len(j),0x4E4F534A)+j+struct.pack('<II',len(bn),0x004E4942)+bytes(bn)); return ile
