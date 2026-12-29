# odczyt GLB: szkielet, skóra, klipy; ruch liczony tak jak w Unity (mnożenie macierzy, skóra 4 kości)
import json,struct,numpy as np
CT={5126:('<f4',4),5125:('<u4',4),5123:('<u2',2),5121:('u1',1),5122:('<i2',2),5120:('i1',1)}; NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}
class Glb:
    def __init__(s,f):
        b=open(f,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; s.j=json.loads(b[20:20+n]); s.d=b[20+n+8:]; j=s.j; s.N=j['nodes']; s.par=[-1]*len(s.N)
        for i,x in enumerate(s.N):
            for c in x.get('children',[]): s.par[c]=i
        s.naz=[x.get('name','') for x in s.N]; s.T0=np.array([x.get('translation',[0,0,0]) for x in s.N],float); s.R0=np.array([x.get('rotation',[0,0,0,1]) for x in s.N],float); s.S0=np.array([x.get('scale',[1,1,1]) for x in s.N],float)
        s.kol=[]; 
        def idz(i): s.kol.append(i); [idz(c) for c in s.N[i].get('children',[])]
        for i in range(len(s.N)):
            if s.par[i]<0: idz(i)
    def acc(s,i):
        a=s.j['accessors'][i]; v=s.j['bufferViews'][a['bufferView']]; t,z=CT[a['componentType']]; c=NC[a['type']]; o=v.get('byteOffset',0)+a.get('byteOffset',0); st=v.get('byteStride',0)
        if st and st!=z*c: raw=np.frombuffer(s.d,np.uint8,st*(a['count']-1)+z*c,o); r=np.stack([raw[k*z:][:0] if 0 else np.ndarray((a['count'],),t,raw.tobytes(),k*z,(st,)) for k in range(c)],1)
        else: r=np.frombuffer(s.d,t,a['count']*c,o).reshape(-1,c)
        if a.get('normalized'): r=r.astype(float)/{'u1':255,'<u2':65535,'<i2':32767,'i1':127}[t]
        return r
    def klipy(s): return [a.get('name','?') for a in s.j.get('animations',[])]
    def klip(s,nazwa,czasy=None,fps=60):
        a=next(x for x in s.j['animations'] if x.get('name')==nazwa); ch=[]; tm=0
        for c in a['channels']:
            sm=a['samplers'][c['sampler']]; t=s.acc(sm['input']).ravel().astype(float); v=s.acc(sm['output']).astype(float); ch.append((c['target']['node'],c['target']['path'],t,v,sm.get('interpolation','LINEAR'))); tm=max(tm,t[-1])
        if czasy is None: czasy=np.linspace(0,tm,int(round(tm*fps))+1)
        F=len(czasy); T=np.repeat(s.T0[None],F,0); R=np.repeat(s.R0[None],F,0); S=np.repeat(s.S0[None],F,0)
        for n,p,t,v,ip in ch:
            i=np.clip(np.searchsorted(t,czasy,'right')-1,0,max(0,len(t)-2)); i2=np.minimum(i+1,len(t)-1); u=np.where(t[i2]>t[i],(czasy-t[i])/np.maximum(t[i2]-t[i],1e-9),0).clip(0,1)[:,None]
            if ip=='STEP': u=u*0
            if ip=='CUBICSPLINE': v=v[1::3]
            if p=='rotation':
                q0,q1=v[i],v[i2]; d=(q0*q1).sum(1,keepdims=True); q1=np.where(d<0,-q1,q1); d=np.abs(d).clip(0,1); th=np.arccos(d); sn=np.sin(th); w0=np.where(sn>1e-5,np.sin((1-u)*th)/np.maximum(sn,1e-9),1-u); w1=np.where(sn>1e-5,np.sin(u*th)/np.maximum(sn,1e-9),u); q=q0*w0+q1*w1; R[:,n]=q/np.linalg.norm(q,axis=1,keepdims=True)
            elif p=='translation': T[:,n]=v[i]*(1-u)+v[i2]*u
            elif p=='scale': S[:,n]=v[i]*(1-u)+v[i2]*u
        return czasy,T,R,S,tm
    def swiat(s,T,R,S):
        F=T.shape[0]; M=np.zeros((F,len(s.N),4,4)); L=trs(T,R,S)
        for i in s.kol: M[:,i]=L[:,i] if s.par[i]<0 else M[:,s.par[i]]@L[:,i]
        return M
def rot(q):
    x,y,z,w=np.moveaxis(q,-1,0); return np.stack([np.stack([1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],-1),np.stack([2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],-1),np.stack([2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)],-1)],-2)
def trs(T,R,S):
    M=np.zeros(T.shape[:-1]+(4,4)); M[...,:3,:3]=rot(R)*S[...,None,:]; M[...,:3,3]=T; M[...,3,3]=1; return M
