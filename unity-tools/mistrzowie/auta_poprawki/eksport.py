# Wyciaga auta z salonu z paczek gry: drzewo, siatki (swiat auta), materialy, skrypt drzwi
import pickle,UnityPy,glob,json,numpy as np,os,sys,collections
from UnityPy.helpers.MeshHelper import MeshHandler
A='dane/all/'
T,G,name,go,child,par=pickle.load(open('scena.pkl','rb'))
cab=json.load(open('cab.json'))
env=UnityPy.Environment(); sc=glob.glob(A+'*salon_braxhornauto*.bundle')[0]; env.load_files([sc])
objs=list(env.objects); sf=[o for o in objs if o.type.name=='MeshFilter'][0].assets_file
ext=[None]+[e.path.split('/')[-1] for e in sf.externals]
mf={};mr={};mono=collections.defaultdict(list)
byid={o.path_id:o for o in objs if o.assets_file is sf}
for o in byid.values():
    if o.type.name=='MeshFilter': t=o.read_typetree(); mf[t['m_GameObject']['m_PathID']]=t['m_Mesh']
    elif o.type.name=='MeshRenderer': t=o.read_typetree(); mr[t['m_GameObject']['m_PathID']]=t
    elif o.type.name=='MonoBehaviour':
        try: t=o.read_typetree(); mono[t['m_GameObject']['m_PathID']].append(t)
        except Exception as e: mono['err'].append(repr(e))
print('mono err',len(mono.get('err',[])))
def n(p): return 1+sum(n(c) for c in child[p])
auta={}
for p in T:
    nm=name[p]
    if nm.endswith('| ekspozycja') and nm.startswith('SALON AUTO | BRAXHORN'): auta[nm.split('|')[1].strip()]=p
    if nm in('BRAXHORN | Imperial','BRAXHORN | S9'): auta['BRAXHORN '+nm.split('|')[1].strip()]=p
libs={}
def lib(c):
    if c not in libs:
        e=UnityPy.Environment(); e.load_files([A+cab[c]]); libs[c]={o.path_id:o for o in e.objects}
    return libs[c]
mc={}
def mesh(ref):
    k=(ref['m_FileID'],ref['m_PathID'])
    if k[1]==0: return None
    if k not in mc:
        if k[0]==0: o=byid.get(k[1])
        else:
            c=ext[k[0]]
            o=lib(c).get(k[1]) if c in cab else None
        if o is None: mc[k]=None
        else:
            m=o.read(); h=MeshHandler(m); h.process()
            v=np.array(h.m_Vertices,dtype=np.float64).reshape(-1,3) if h.m_Vertices is not None else np.zeros((0,3))
            tr=h.get_triangles(); tr=[np.array(t,dtype=np.int64).reshape(-1,3) for t in tr]
            uv=np.array(h.m_UV0)[:,:2] if h.m_UV0 is not None and len(h.m_UV0) else None
            nn=np.array(h.m_Normals)[:,:3] if h.m_Normals is not None and len(h.m_Normals) else None
            mc[k]=dict(name=m.m_Name,v=v,tri=tr,uv=uv,n=nn)
    return mc[k]
matc={}
def mat(ref):
    k=(ref['m_FileID'],ref['m_PathID'])
    if k not in matc:
        o=None
        if k[1]:
            if k[0]==0:o=byid.get(k[1])
            elif ext[k[0]] in cab:o=lib(ext[k[0]]).get(k[1])
        if o is None: matc[k]=dict(name='?%s'%(k,),col=[.5,.5,.5,1],f={})
        else:
            t=o.read_typetree(); sp=t['m_SavedProperties']
            col=dict(sp['m_Colors']); fl=dict(sp['m_Floats']); tx={a:b['m_Texture'] for a,b in sp['m_TexEnvs']}
            c=col.get('_Color') or col.get('_BaseColor') or col.get('baseColorFactor') or dict(r=.5,g=.5,b=.5,a=1)
            matc[k]=dict(name=t['m_Name'],col=[c['r'],c['g'],c['b'],c['a']],f=fl,tex=tx,cab=ext[k[0]] if k[0] else 0)
    return matc[k]
def M(t):
    q=t['m_LocalRotation'];x,y,z,w=q['x'],q['y'],q['z'],q['w']
    R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
    s=t['m_LocalScale'];p=t['m_LocalPosition']
    m=np.eye(4); m[:3,:3]=R*np.array([s['x'],s['y'],s['z']]); m[:3,3]=[p['x'],p['y'],p['z']]; return m
os.makedirs('auta',exist_ok=True)
for a,r in sorted(auta.items()):
    nodes=[]
    def walk(p,W,pi,act,path):
        t=T[p]; W2=W@M(t); g=go[p]; ac=act and bool(G[g]['m_IsActive'])
        i=len(nodes); nd=dict(name=name[p],W=W2,L=M(t),parent=pi,active=ac,path=path+'/'+name[p],tid=p)
        if g in mf: nd['mesh']=mesh(mf[g])
        if g in mr: nd['mats']=[mat(m) for m in mr[g]['m_Materials']]; nd['ren']=bool(mr[g]['m_Enabled'])
        if g in mono: nd['mono']=mono[g]
        nodes.append(nd)
        for c in child[p]: walk(c,W2,i,ac,nd['path'])
    L=np.linalg.inv(M(T[r])); walk(r,L,-1,True,'')
    pickle.dump(nodes,open('auta/%s.pkl'%a.replace('BRAXHORN ','').replace(' ','_').replace('É','E'),'wb'))
    vs=[]
    miss=sum(1 for x in nodes if 'mesh' in x and x['mesh'] is None)
    for x in nodes:
        if x['active'] and x.get('mesh') and 'LOD1' not in x['path'] and x.get('ren',True):
            m=x['mesh']; vs.append(m['v']@x['W'][:3,:3].T+x['W'][:3,3])
    V=np.vstack(vs) if vs else np.zeros((1,3))
    print(a,'| wezly',len(nodes),'| brak siatek',miss,'| wymiary',np.round(V.max(0)-V.min(0),2),'| min y',round(V[:,1].min(),3))
