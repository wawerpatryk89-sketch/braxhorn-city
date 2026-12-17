import json,struct,sys,math,re
from pathlib import Path as P
import numpy as np,shapely as sh
from shapely.geometry import Point,box
sys.path.insert(0,str(P(__file__).resolve().parents[1]))
from port_layout import BERTHS,PIERS
import hashlib
a=P(__file__).resolve().parents[3]/'unity-city/Assets/Braxhorn/FlotaV6'
def scan(s):
 with (a/(s['model']+'.glb')).open('rb') as f:
  j=json.loads(f.read(struct.unpack('<I',f.read(20)[12:16])[0]));f.read(8);buf=f.read()
 def read(i):
  ac=j['accessors'][i]; bv=j['bufferViews'][ac['bufferView']];dt=np.dtype({5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[ac['componentType']])
  n=1 if ac['type']=='SCALAR' else 3
  return np.ndarray((ac['count'],n),dt,buf,bv.get('byteOffset',0)+ac.get('byteOffset',0),strides=(bv.get('byteStride',n*dt.itemsize),dt.itemsize))
 for n in j['nodes']:
  if 'mesh' not in n:continue
  name=n['name'].lower()
  if 'seams' in name or 'lighting' in name:continue
  for prim in j['meshes'][n['mesh']]['primitives']:
   if 'indices' not in prim:continue
   pts=(read(prim['attributes']['POSITION'])+n.get('translation',[0,0,0]))*[-1,1,1]+[s['offsetX'],0,s['offsetZ']]
   yield name,pts[read(prim['indices']).reshape((-1,3))]
def test(s):
 key=s['id'];ship=key[0]=='W'
 x,y,z=(12.56,9.50,-67.4) if key=='W01' else (-8.38,5.90,-40.) if key=='W02' else (s['footX']+s['offsetX'],s['footY'],s['footZ']+s['offsetZ'])
 data=[];nr=0
 for name,t in scan(s):
  if ship and 'grand_promenade' in name and 'railings' in name:
   p=t.mean(1)
   remove=(t[:,:,2].min(1)<z+1.16)&(t[:,:,2].max(1)>z-1.16)&(abs(p[:,1]-y)<1.32)&(abs(p[:,0])>8.8)
   nr+=int((remove&(p[:,0]>0)).any())+int((remove&(p[:,0]<0)).any());t=t[~remove]
  lo=t.min(1);hi=t.max(1)
  take=((lo<np.array([x+2.5,y+2.2,z+2.5]))&(hi>np.array([x-2.5,y-.6,z-2.5]))).all(axis=1)
  if take.any():data.append((name,t[take]))
 if ship:assert nr>=2,(key,'brak otwarć relingu',nr)
 def polys(t):
  return sh.polygons(t[:,:,[0,2]])
 levels={}
 for name,t in data:
  if not re.search('deck|teak|floor|platform|flybridge|terrace|landing|roof|bx_lounge|bx_upper',name):continue
  t=t[(np.ptp(t[:,:,1],axis=1)<.025)&(abs(t[:,0,1]-y)<.42)]
  if key=='J04':
   # Niewielka krzywizna pokładu jednostki żaglowej.
   q=polys(t[(t[:,:,1].min(1)>1.00)&(t[:,:,1].max(1)<1.08)]);q=q[sh.area(q)>1e-8]
   if len(q):levels.setdefault(1.055,[]).extend(q)
   continue
  for h in np.unique(t[:,0,1].round(3)):
   q=polys(t[t[:,0,1].round(3)==h]);q=q[sh.area(q)>1e-8]
   if len(q):levels.setdefault(float(h),[]).extend(q)
 choices=[]
 for h,parts in sorted(levels.items(),key=lambda p:abs(p[0]-y)):
  floor=sh.union_all(parts).buffer(.004).buffer(-.345)
  if floor.is_empty:continue
  obstacles=[]
  for name,t in data:
   pp=t[(t[:,:,1].min(1)<h+1.84)&(t[:,:,1].max(1)>h+.063)]
   if len(pp):obstacles.extend(polys(pp))
  # Obejmuje też cienkie pionowe powierzchnie bez pola.
  if obstacles:
   block=sh.STRtree(obstacles)
  for i in range(-14,15):
   for j in range(-14,15):
    delta=math.hypot(i,j)/10
    if delta>1.62 or (not ship and delta<.93) or (ship and delta>.03):continue
    p=Point(x+i/10,z+j/10)
    if not floor.contains(p):continue
    if obstacles and len(block.query(p,predicate='dwithin',distance=.33)):continue
    choices.append((abs(delta-1.15)+abs(h-y)*3+max(j,0)*.05+abs(i)*.01,p.x,h,p.y))
 assert choices,(key,'brak podparcia punktu wejścia')
 target=sorted(choices)[0][1:]
 b=next(b for b in BERTHS if b['id']==key)
 if ship:
  sign=1 if key=="W01" else -1
  height=9.58 if key=="W01" else 5.93
  steps=math.ceil((height-2.175)/.176)
  x=b['x']-sign*(b['width']/2+1+2.35)
  z=b['z']-(z+1.125+steps*.319+.22+1)
  assert abs(target[1]-height)<=.1
 else:
  assert np.allclose(target,[s['deckX'],s['deckY'],s['deckZ']],atol=1e-5)
  assert .93<math.hypot(target[0]-x,target[2]-z)<1.65
  x,z=b['accessX'],b['accessZ']
 point=Point(x,z)
 assert any(box(p['x'],p['z'],p['x']+p['w'],p['z']+p['d']).covers(point.buffer(.35)) for p in PIERS),(key,x,z)
 print(key,s['model'],'pomost',round(x,3),round(z,3),'pokład',np.round(target,4),'m')
if __name__=='__main__':
 plans=json.loads((a/'FlotaV6.json').read_text())['ships']
 assert [p['id'] for p in plans]==['J%02d'%n for n in range(1,12)]+['W01','W02']
 for s in plans:
  assert hashlib.sha256((a/(s['model']+'.glb')).read_bytes()).hexdigest()==s['sha256']
  test(s)
 print("13/13: obrys pomostu i punkt na siatce pokładu. Fizyka Unity wymaga oddzielnego testu.")
