from wy import *
import cv2
Hn=np.load('/tmp/Hn2.npy'); h0=raw(PI+'wysokosc_przed_przejsciami.raw')
p=U+'Modele/skaly/drogi_koleiny.glb'; b=open(p,'rb').read(); L=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+L]); buf=b[20+L+8:]
def dane(i,d,c):
    a=j['accessors'][i]; v=j['bufferViews'][a['bufferView']]; return np.frombuffer(buf,d,a['count']*c,v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,c)
im={}
for k,m in enumerate(j['materials']):
    t=m['pbrMetallicRoughness']['metallicRoughnessTexture']['index']; v=j['bufferViews'][j['images'][j['textures'][t]['source']]['bufferView']]; im[k]=cv2.imdecode(np.frombuffer(buf[v.get('byteOffset',0):v.get('byteOffset',0)+v['byteLength']],'u1'),1)[:,:,1]
W={}
for n in j['nodes']:
    if 'mesh' not in n or not n.get('name','').endswith('LOD0'): continue
    T=np.array(n.get('translation',[0,0,0]),float); assert 'rotation' not in n and 'scale' not in n
    for q in j['meshes'][n['mesh']]['primitives']:
        I=im[q['material']]; 
        if I.min()>110: continue
        P=dane(q['attributes']['POSITION'],'<f4',3)+T; uv=dane(q['attributes']['TEXCOORD_0'],'<f4',2); ct=j['accessors'][q['indices']]['componentType']; t=dane(q['indices'],{5123:'<u2',5125:'<u4'}[ct],1).reshape(-1,3); H,Wd=I.shape
        for u in np.linspace(.05,.9,6):
            for w in np.linspace(.05,.9,6):
                if u+w>.97: continue
                a=P[t[:,0]]*(1-u-w)+P[t[:,1]]*u+P[t[:,2]]*w; c=uv[t[:,0]]*(1-u-w)+uv[t[:,1]]*u+uv[t[:,2]]*w; r=I[(np.mod(c[:,1],1)*H).astype(int)%H,(np.mod(c[:,0],1)*Wd).astype(int)%Wd]; s=r<105
                for x,y,z in a[s]: W[(int(np.floor(-x/.2)),int(np.floor(z/.2)))]=y
K_=np.array([(a,c) for a,c in W],'<i4'); print('kratek kaluzy',len(K_)); 
from scipy.ndimage import label
from scipy.spatial import cKDTree
import collections
T=cKDTree(K_); pa=T.query_pairs(2.3,output_type='ndarray'); 
from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
n,l=connected_components(coo_matrix((np.ones(len(pa)),(pa[:,0],pa[:,1])),shape=(len(K_),)*2),directed=False); print('kaluz',n,'wielkosc mediana kratek',np.median(np.bincount(l))); c=K_[l==np.argmax(np.bincount(l))].mean(0)*.2; print('najwieksza',c)
open('/tmp/kaluze.bytes','wb').write(struct.pack('<i',len(K_))+K_.tobytes())
