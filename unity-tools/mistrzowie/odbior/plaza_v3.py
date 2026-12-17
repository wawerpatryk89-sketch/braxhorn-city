"""Test miejsc, prześwitów i podparcia na wygenerowanej siatce piasku."""
from pathlib import Path as P
import sys,json,math,hashlib,wave,struct
import numpy as np
from shapely.geometry import box,Point,LineString,Polygon
from shapely.ops import unary_union
from boks1 import read
sys.path.insert(0,str(P(__file__).resolve().parents[1]))
from port_layout import shoreline
a=P(__file__).resolve().parents[3]/'unity-city/Assets'
base=a/'Braxhorn/PlazaV3'
j=lambda n:json.loads((base/n).read_text())
plan=j('Rozstawienie/Miasto.json')
data=plan['instances']
assert len(set(e['id'] for e in data))==len(data)==17
assert sum(i['seats'] for i in j('Rozstawienie/VIP_26.json')['instances'])==26
archive=json.loads((a.parent/'Prywatne/braxhorn-mistrzowie-plaza-v3-1712/manifest.json').read_text())
for n,sha in archive['files'].items():
 assert hashlib.file_digest((a.parent/n).open('rb'),'sha256').hexdigest()==sha
def header(name,lod=False):
 path=base/'LOD1'/(name+'_LOD1.glb') if lod else base/'Modele'/(name+'.glb')
 with path.open('rb') as f:
  return json.loads(f.read(struct.unpack('<I',f.read(20)[12:16])[0]))
# LOD1 ma lżejszą geometrię i wykorzystuje osie napędzane przez pełny model.
def triangles(doc):
 return sum(doc['accessors'][prim['indices']]['count']//3 for mesh in doc['meshes'] for prim in mesh['primitives'])
models={item['model'] for item in data}
assert len(models)==7
axes=0
totals=[0,0]
for model in sorted(models):
 hi,lo=header(model),header(model,True)
 assert hi['nodes']==lo['nodes'] and hi['scenes']==lo['scenes'],model
 assert not lo.get('animations') and not lo.get('skins'),model
 assert 0<triangles(lo)<triangles(hi),model
 count=sum(item['model']==model for item in data)
 for k,doc in enumerate((hi,lo)):
  totals[k]+=count*triangles(doc)
 nodes={n['name']:n for n in hi['nodes']}
 assert len(nodes)==len(hi['nodes'])==len(hi['scenes'][0]['nodes']),model
 for move in j('Dane/'+model+'.json')['motions']:
  node=nodes[move['name']]
  x,y,z=node.get('translation',[0,0,0])
  assert math.dist((x,y,-z),move['pos'])<.00001,(model,move['name'])
  axes+=1
assert axes==23
print('Plaża V3 • 7 par LOD, 23 osie, trójkąty dla 17 obiektów',*totals)
d=header('Sprzedawca')
assert {a['name'] for a in d['animations']}=={'Pchanie','Spacer','Podanie','Postoj','Obsluga'}
assert sum(n['name'].endswith(':Head') for n in d['nodes'])==1
clips=list((base/'Audio/Sprzedawca').glob('*.wav'))
assert len(clips)==7
for f in clips:
 with wave.open(str(f)) as w:
  assert w.getnframes()>0 and abs(w.getnframes()/w.getframerate()-json.loads(f.with_suffix('.json').read_text())['length'])<.08
f=read(a/'Source/Mistrzowie/Foundation.json')
sizes=dict(Daybed=(2.89,2.41),Cabana=(4.67,4.26),Royal=(4.17,3.13),Hamak=(7.68,4.22),Sunset=(5.96,3.96),Widok=(8.08,5.57))
foot=[]
for o in data:
 x,z,y=o['x'],o['z'],o['y']
 if o['model']=='Wozek':
  route=[(p['x'],p['z']) for p in plan['route']]
  assert route[0]==(x,z)
  poly=LineString(route+route[:1]).buffer(2.3)
 else:
  w,d=sizes[o['model']]
  poly=box(x-w/2,z-d/2,x+w/2,z+d/2)
 assert all(poly.distance(p)>1 for p,h in foot),(o['id'],min(poly.distance(p) for p,h in foot))
 for c in (230,530,331):assert poly.distance(box(c-29,-240,c+29,-161))>3
 for c in range(121,651,22):
  for t in (c-2.3,c+2.3):assert poly.distance(Point(t,shoreline(t)+20))>2
 foot.append((poly,y))
tri=[]
for m in f['meshes']:
 if m['role']!='sand_dry':continue
 v=np.asarray(m['positions']).reshape((-1,3))/f['scaleK']
 tri.extend(v[np.asarray(m['triangles']).reshape((-1,3))])
tri=np.array(tri)
for (p,y),o in zip(foot,data):
 pts=tri[np.max(np.abs(tri[:,:,1]-y),axis=1)<.0001]
 ground=unary_union([Polygon(t[:,[0,2]]) for t in pts])
 assert p.difference(ground.buffer(.001)).area<.001,(o['id'],p.difference(ground).area)
print('Plaża V3 • podparcie 17/17, trasa Luki, 26 miejsc VIP, 7 nagrań, 5 animacji')
