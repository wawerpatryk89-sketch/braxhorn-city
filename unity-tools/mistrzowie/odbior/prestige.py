"""Pełne obwiednie po transformacjach, koła oraz zasięg obrotu i miejsc."""
from pathlib import Path as P
import math, json, struct, hashlib, re
import numpy as np
from shapely.geometry import Point, box
from shapely.affinity import rotate
root=P(__file__).resolve().parents[3]
project=root/'unity-city'
src=project/'Assets/Braxhorn/Prestige'
for f,h in json.loads((project/'Prywatne/braxhorn-mistrzowie-prestige-1712/manifest.json').read_text())['files'].items():
 assert hashlib.file_digest((project/f).open('rb'),'sha256').hexdigest()==h,f

def geometry(p):
 with p.open('rb') as f:
  j=json.loads(f.read(struct.unpack('<I',f.read(20)[12:16])[0])); f.read(8);buf=f.read()
 def walk(i,parent):
  n=j['nodes'][i]
  a=np.array(n.get('matrix',np.eye(4))).reshape((4,4)).T.copy()
  if 'matrix' not in n:
   x,y,z,w=n.get('rotation',[0,0,0,1])
   a[:3,:3]=np.array([[1-2*(y*y+z*z),2*(x*y-w*z),2*(x*z+w*y)],
    [2*(x*y+w*z),1-2*(x*x+z*z),2*(y*z-w*x)],
    [2*(x*z-w*y),2*(y*z+w*x),1-2*(x*x+y*y)]])@np.diag(n.get('scale',[1,1,1]))
   a[:3,3]=n.get('translation',[0,0,0])
  m=parent@a
  if 'mesh' in n:
   points=[]
   for prim in j['meshes'][n['mesh']]['primitives']:
    ac=j['accessors'][prim['attributes']['POSITION']]
    v=j['bufferViews'][ac['bufferView']]
    assert ac['componentType']==5126
    pts=np.ndarray((ac['count'],3),'<f4',buf,ac.get('byteOffset',0)+v.get('byteOffset',0),strides=(v.get('byteStride',12),4))
    points.append((pts@m[:3,:3].T+m[:3,3])[:,[2,1,0]]*[-1,1,-1])
   yield n['name'],np.concatenate(points)
  for child in n.get('children',[]):yield from walk(child,m)
 for i in j['scenes'][j['scene']]['nodes']:yield from walk(i,np.eye(4))

for name,L in [('Imperial',8.358),('E7',4.93),('GT4',5.065),('S9',4.669)]:
 for suffix in ['','_LOD1']:
  nodes=dict(geometry(src/(name+suffix+'.glb')))
  pts=np.concatenate(list(nodes.values()))
  dims=np.ptp(pts,axis=0)
  sweep=np.linalg.norm(pts[:,[0,2]],axis=1).max()
  print(name+suffix,dims.round(4),'r',round(sweep,4),'grunt',round(pts[:,1].min(),5))
  for n,pos in nodes.items():
   if n in ('Chauffeur_Seat_L','VIP_RearSofa','VIP_FrontSofa','VIP_RearSofa_UV','VIP_FrontSofa_UV'):
    print(n,pos.min(0).round(3),pos.max(0).round(3))
  assert abs(dims[2]-L)<.025 and abs(pts[:,1].min())<.012
  if name in ('S9','E7'):assert sweep<(3.08 if name=='S9' else 2.8)
  if name!='Imperial' or suffix=='':
   for w in ['FL','FR','RL','RR']:
    q=nodes['Wheel_'+w]
    assert abs(q[:,1].min())<.01 and (q[:,2].mean()>0)==(w[0]=='F') and (q[:,0].mean()>0)==(w[1]=='R')

# Po glTFast i obrocie ramy o -90° przód jest w +Z. Oś piasty kierownicy
# pochodzi z obu dostaw, nie z orientacji nadwozia.
delivery=(project/'Assets/Mistrzowie/BraxChampionsSalonSprzedaz.cs').read_text(encoding='utf-8')
column=re.search(r'os.localRotation = Quaternion.LookRotation\(new Vector3\(([^)]+)\)',delivery)
local_axis=np.array([float(k.strip().rstrip('f')) for k in column.group(1).split(',')])
# Obrót -90 stopni wokół Y, jak w ZbudujModel.
axis=local_axis[[2,1,0]]*[-1,1,1]
axis/=np.linalg.norm(axis)
for car, paint, radius in [('E7','Argent',.397), ('GT4','Malachite',.358)]:
 path=src/(car+'.glb')
 with path.open('rb') as f:
  data=json.loads(f.read(struct.unpack('<I',f.read(20)[12:16])[0]))
 parts={node['name']:node for node in data['nodes']}
 points=dict(geometry(path))
 def materials(name):
  mesh=data['meshes'][parts[name]['mesh']]
  return [data['materials'][x['material']]['name'] for x in mesh['primitives']]
 assert paint in materials('Body')
 for w in ['FL','FR','RL','RR']:
  wheel, brake='Wheel_'+w,'Caliper_'+w
  assert parts[wheel]['translation']==parts[brake]['translation']
  assert materials(brake).count('Lacquer')==1
  assert abs(np.ptp(points[wheel][:,1])/2-radius)<.0001
  assert abs(np.ptp(points[wheel][:,2])/2-radius)<.0001
 steering=parts['Steering']
 assert 'rotation' not in steering and 'matrix' not in steering
 origin=np.array(steering['translation'])[[2,1,0]]*[-1,1,-1]
 pts=points['Steering']-origin
 # Normalna płaszczyzny wierzchołków kierownicy musi pokrywać się z osią
 # kolumny z dokładnością do trzech stopni (asymetria przycisków i piasty).
 _,axes=np.linalg.eigh(np.cov(pts.T))
 assert abs(axis@axes[:,0])>math.cos(math.radians(3)) and axis[2]>0
 axial=pts@axis
 rings=pts-axial[:,None]*axis
 cross=np.cross(axis,rings)
 for deg in range(-180,180,15):
  a=math.radians(deg)
  tilted=axis*axial[:,None]+rings*math.cos(a)+cross*math.sin(a)
  assert np.max(np.abs(tilted@axis-axial))<1e-6
  assert np.max(np.abs(np.linalg.norm(tilted,axis=1)-np.linalg.norm(pts,axis=1)))<1e-6
 print(car,'lakier',paint,'4 koła i zaciski, promień',radius,'m, 24 położenia kierownicy')
