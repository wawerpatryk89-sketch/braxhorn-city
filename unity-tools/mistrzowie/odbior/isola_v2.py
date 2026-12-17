import json,struct,sys,math,re,glob
import numpy as np
from pathlib import Path as P
base=P(__file__).resolve().parents[3]/'unity-city/Assets/Braxhorn/IsolaV2'
f=(base/'Model/BRAXHORN_Isola_dOro.glb').open('rb')
j=json.loads(f.read(struct.unpack('<I',f.read(20)[12:16])[0]));f.read(8);buf=f.read()
def read(i):
 ac=j['accessors'][i];bv=j['bufferViews'][ac['bufferView']];dt=np.dtype({5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[ac['componentType']])
 n=1 if ac['type']=='SCALAR' else 3
 return np.ndarray((ac['count'],n),dt,buf,bv.get('byteOffset',0)+ac.get('byteOffset',0),strides=(bv.get('byteStride',n*dt.itemsize),dt.itemsize))
def parts():
 for i in j['scenes'][0]['nodes']:
  zone=j['nodes'][i]
  for idx in zone['children']:
   node=j['nodes'][idx];mesh=j['meshes'][node['mesh']]
   mat=np.array(node.get('matrix',np.eye(4))).reshape((4,4)).T
   for prim in mesh['primitives']:
    points=read(prim['attributes']['POSITION'])@mat[:3,:3].T+mat[:3,3]
    pts=points[:,[0,2,1]]*[1,-1,1]
    yield zone['name'],node['name'],pts[read(prim['indices']).reshape((-1,3))],j['materials'][prim['material']]['name']
from shapely.geometry import box
import hashlib
data=json.loads((P(__file__).with_name('Dokumentacja')/'IsolaTrasy.json').read_text())
off=json.loads((base/'Oferta.json').read_text())
assert off['asset']=='ISOLA_DORO' and off['numeric_price']==49000000 and off['vehicles_included']==[] and off['live']==False
assert len(off['port'])==3 and all(entry['empty'] for entry in off['port'])
archive=json.loads((base.parents[2]/'Prywatne/braxhorn-mistrzowie-isola-v2-1712/manifest.json').read_text())
for n,sha in archive['files'].items():assert hashlib.file_digest((base.parents[2]/n).open('rb'),'sha256').hexdigest()==sha
# Nominalne metry, świat po obrocie GLB o 180 stopni w Unity.
center=np.array([350.,-388.])
walk=[];zones=[];names=[];solids=[];allverts=[];count=0
stairs=[]
for g,n,t,m in parts():
 count+=len(t)
 allverts.extend([t.min((0,1)),t.max((0,1))])
 if g.startswith(('10 |','04 | BRAXHORN')) or m in ['led','water','fire','glow','cool'] or m.startswith('ISOLA_'):continue
 extent=np.ptp(t,axis=(0,1))
 if max(extent)<.58 and m!='glass':continue
 if n in ('Scala Mare','Scala • Gradini'):
  # Uszczelnione podparcia po krawędziach fazowanych stopni, bez zmian renderowanej geometrii.
  outdoor=n=='Scala Mare'
  for side in [-1,1] if outdoor else [0,1]:
   for step in range(24 if outdoor else 26):
    x=side*(34.272-step*.352) if outdoor else -4.125+step*.33
    y=-6.7 if outdoor else 10.436
    z=.95+step*.16875 if outdoor else (9.45 if side else 5)+(step+1)*(4.54 if side else 4.45)/26
    dx=.176 if outdoor else .165
    dy=2.12 if outdoor else 1.39
    hit=t.reshape(-1,3)
    assert np.any((abs(hit[:,0]-x)<dx)&(abs(hit[:,1]-y)<=dy+.001)&(abs(hit[:,2]-z)<.0001)),(x,y,z)
    stairs.append(dict(x=x,y=z,z=y,dx=2*dx,dz=2*dy))
    a=[x-dx,y-dy,z];b=[x+dx,y-dy,z];c=[x+dx,y+dy,z];d=[x-dx,y+dy,z]
    walk.append(np.array([[a,b,c],[a,c,d]]))
    zones.extend([len(names)]*2)
  names.append(n)
  continue
 names.append(n)
 walk.append(t)
 zones.extend([len(names)-1]*len(t))
assert count==1120960 and len(stairs)==100
solid=[n for n in names if n not in ('Scala Mare','Scala • Gradini')]
assert len(set(solid))==len(solid)
config=base/'Kolizje.json'
content=dict(names=solid,steps=stairs)
if '--zapis' in sys.argv:config.write_text(json.dumps(content,ensure_ascii=False,indent=1)+'\n')
assert json.loads(config.read_text())==content
bounds=np.array(allverts)
low=bounds.min(0);high=bounds.max(0)
print('obwiednia',low.round(3),high.round(3),'kolizje',len(names))
site=box(*(low[:2]+center),*(high[:2]+center))
assert box(50,-500,700,-300).contains(site)
assert site.distance(box(572,-780,852,-510))>100
assert site.distance(box(1050,-760,1180,-150))>400
assert len(j['images'])==57 and len(j['meshes'])==1011
tri=np.concatenate(walk);zones=np.array(zones)
ax=tri[:,0];u=tri[:,1]-ax;v=tri[:,2]-ax
den=u[:,0]*v[:,1]-u[:,1]*v[:,0]
slope=np.cross(u,v)
support=(np.abs(den)>1e-7)&(np.abs(slope[:,2])>np.linalg.norm(slope,axis=1)*.72)
lo=tri.min(1);hi=tri.max(1)
def check(pt):
 x,y,z=pt
 pick=np.flatnonzero(support & (lo[:,0]<=x+1e-6) & (hi[:,0]>=x-1e-6) & (lo[:,1]<=y+1e-6) & (hi[:,1]>=y-1e-6))
 dx=x-ax[pick,0];dy=y-ax[pick,1]
 a=(dx*v[pick,1]-dy*v[pick,0])/den[pick];b=(dy*u[pick,0]-dx*u[pick,1])/den[pick]
 ok=(a>=-1e-5)&(b>=-1e-5)&(a+b<=1.00001)
 level=(ax[pick,2]+a*u[pick,2]+b*v[pick,2])[ok];ids=zones[pick[ok]]
 if not len(level):return None
 k=np.argmax(np.where(level<=z+.21,level,-np.inf));ground=level[k]
 if abs(ground-z)>.31:return None
 above=(level>ground+.22)&(level<ground+1.81)
 if above.any():raise ValueError((pt,names[ids[k]],names[ids[above][0]],level[above][0]-ground))
 return ground
for name,r in data['routes'].items():
 path=np.array(r['waypoints']);length=np.r_[0,np.cumsum(np.linalg.norm(np.diff(path,axis=0),axis=1))]
 samples=np.linspace(0,length[-1],r['points']);pts=np.array([np.interp(samples,length,col) for col in path.T]).T
 heights=[]
 for pt in pts:
  ground=check(pt)
  assert ground is not None,(name,pt)
  heights.append(ground)
 highstep=np.abs(np.diff(heights)).max()
 assert highstep<.205,(name,highstep)
 print(name,len(pts),'max stopień',round(highstep,4))
for dock in [[60,-4,.95],[56.4,-8.3,.95],[55.75,-5,.27]]:
 assert check(dock)!=None
print('Pomosty A B C puste, dostępne. Cena 49 mln, emisja i sprzedaż wyłączone.')
sys.path.insert(0,str(P(__file__).resolve().parents[1]))
from port_layout import BERTHS
from itertools import combinations
berths=[]
for slot in off['port']:
 x,y,_=slot['center_Blender_m'];l,w=slot['size_Length_Beam_m']
 area=box(x-w/2,y-l/2,x+w/2,y+l/2)
 berths.append(area)
 approach=box(x-w/2,-110 if slot['id']!='C' else y-l/2,x+w/2,110 if slot['id']=='C' else y+l/2)
 for g,n,t,m in parts():
  lower=t.min(1);upper=t.max(1)
  a,b,c,d=approach.bounds
  assert not ((upper[:,0]>=a)&(lower[:,0]<=c)&(upper[:,1]>=b)&(lower[:,1]<=d)&(upper[:,2]>=-4)&(lower[:,2]<=28)).any(),(slot,n)
for a,b in combinations(berths,2):assert not a.intersects(b)
checked=0
for b in BERTHS:
 key=b['id'][0]
 if key not in 'JLS' or (key=='J' and not b.get('model')):continue
 slot=off['port']['JLS'.index(key)]
 l,w=slot['size_Length_Beam_m']
 assert b['length']<=l and b['width']<=w,(b,slot)
 checked+=1
print('Mieszczą się w odpowiednim stanowisku',checked)
assert checked==31
