"""Niezalezny odczyt GLB. Import jak w glTFast: odwrocona os X, wynik w ukladzie Unity."""
import json,struct,numpy as np,glob,os
CT={5120:np.int8,5121:np.uint8,5122:np.int16,5123:np.uint16,5125:np.uint32,5126:np.float32}; NC=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4,MAT4=16)
def load(fn):
    b=open(fn,'rb').read(); n,_=struct.unpack('<II',b[12:20]); g=json.loads(b[20:20+n]); bn=b[28+n:]
    def acc(i):
        a=g['accessors'][i]; c=NC[a['type']]; dt=CT[a['componentType']]
        if 'bufferView' in a:
            v=g['bufferViews'][a['bufferView']]; o=v.get('byteOffset',0)+a.get('byteOffset',0); st=v.get('byteStride',0); sz=c*dt().nbytes
            r=(np.frombuffer(bn,dt,a['count']*c,o).reshape(-1,c) if st in(0,sz) else np.array([np.frombuffer(bn,dt,c,o+k*st) for k in range(a['count'])])).copy()
        else: r=np.zeros((a['count'],c),dt)
        if 'sparse' in a:
            s=a['sparse']; k=s['count']; vi=g['bufferViews'][s['indices']['bufferView']]; vv=g['bufferViews'][s['values']['bufferView']]
            ii=np.frombuffer(bn,CT[s['indices']['componentType']],k,vi.get('byteOffset',0)+s['indices'].get('byteOffset',0)); r[ii]=np.frombuffer(bn,dt,k*c,vv.get('byteOffset',0)+s['values'].get('byteOffset',0)).reshape(-1,c)
        return r
    F=np.diag([-1.,1,1,1]); out=[]
    def loc(nd):
        t=np.array(nd.get('translation',(0,0,0)),float); q=np.array(nd.get('rotation',(0,0,0,1)),float); s=np.array(nd.get('scale',(1,1,1)),float); x,y,z,w=q
        M=np.eye(4); M[:3,:3]=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])*s; M[:3,3]=t; return F@M@F,s
    def walk(i,P,par):
        nd=g['nodes'][i]; M,s=loc(nd); W=P@M; r=dict(name=nd['name'],M=W,local=M,scale=s,parent=par,node=i,prims=[],file=os.path.basename(fn),light=nd.get('extensions',{}).get('KHR_lights_punctual',{}).get('light'))
        if 'mesh' in nd:
            m=g['meshes'][nd['mesh']]; r['mesh']=m['name']; r['meshid']=nd['mesh']; r['targets']=m.get('extras',{}).get('targetNames',[])
            for p in m['primitives']:
                v=acc(p['attributes']['POSITION']).astype(float); v[:,0]*=-1; ix=acc(p['indices']).reshape(-1,3)[:,::-1].astype(int)
                w=(W[:3,:3]@v.T).T+W[:3,3]; r['prims'].append(dict(v=w,lv=v,i=ix,mat=g['materials'][p['material']]['name'] if 'material' in p else None,attr=p['attributes'],uv=acc(p['attributes']['TEXCOORD_0']) if 'TEXCOORD_0' in p['attributes'] else None,uv1=acc(p['attributes']['TEXCOORD_1']) if 'TEXCOORD_1' in p['attributes'] else None,
                    tg=[np.where(np.ones(3,bool),acc(t['POSITION']).astype(float)*[-1,1,1],0) for t in p.get('targets',[])]))
        out.append(r)
        for c in nd.get('children',[]): walk(c,W,nd['name'])
    for i in g['scenes'][g.get('scene',0)]['nodes']: walk(i,np.eye(4),None)
    return out,g,acc
def load_all(d='/home/claude/boisko/out/glb'):
    N=[];G={}
    for f in sorted(glob.glob(d+'/*.glb')): n,g,a=load(f); N+=n; G[os.path.basename(f)]=(g,a,n)
    return N,G
