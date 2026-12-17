"""Kontrola modeli, nagrań, kei, pomostów i rzeczywistych obrysów jachtów wraz z wejściem z wody."""
from pathlib import Path as P
from itertools import combinations
import wave, json, hashlib, sys, struct
from shapely.geometry import box
from boks1 import read
sys.path.insert(0,str(P(__file__).resolve().parents[1]))
from port_layout import BERTHS, PIERS, hull, validate
a=P(__file__).resolve().parents[3]/'unity-city/Assets'
d=a/'Braxhorn/FlotaV6'
b=read(a/'Source/Mistrzowie/Foundation.json')
assert b['berths']==BERTHS and b['piers']==PIERS and validate(PIERS,BERTHS)
files={s['id']:s for s in json.loads((d/'FlotaV6.json').read_text())['ships']}
assert (d/'FlotaV6.json').read_bytes()==(P(__file__).resolve().parents[1]/'flota_v6.json').read_bytes()
assert sorted(q['sample'] for q in files.values())==list(range(1,14))
assert sorted(k for k in files if k.startswith('J'))==['J%02d'%i for i in range(1,12)]
assert sorted(k for k in files if k.startswith('W'))==['W01','W02']
assert [s['id'] for s in BERTHS if s['kind']=='yacht' and not s['model']]==['J12','J13','J14','J15']
assert len(set(s['sha256'] for s in files.values()))==13
docks={p['id']:box(p['x'],p['z'],p['x']+p['w'],p['z']+p['d']) for p in PIERS}
obs={}
clips=set()
for spot in BERTHS:
 k=spot['id']
 if k not in files:
  obs[k]=hull(spot)
  continue
 s=files[k];name=s['model']
 assert spot['model']==name
 path=d/(name+'.glb')
 assert hashlib.file_digest(path.open('rb'),'sha256').hexdigest()==s['sha256']
 with path.open('rb') as f:
  m,v,size,n,t=struct.unpack('<4sIII4s',f.read(20))
  assert m==b'glTF' and v==2 and size==path.stat().st_size
  doc=json.loads(f.read(n))
 names=[node.get('name','') for node in doc['nodes']]
 assert sum(n.startswith('MFD_') for n in names)==s['screens']>0
 assert sum(n.startswith(('mainsail_','jib_')) for n in names)==(8 if s['sail'] else 0)
 assert 'case "'+name+'":' in (d/'BraxDeckData.cs').read_text()
 with wave.open(str(d/'Dzwieki'/(name+'.wav')),'rb') as w:
  assert w.getnframes()==9*w.getframerate() and w.getsampwidth()==3 and w.getnchannels()==2
  pcm=w.readframes(w.getnframes())
  assert pcm.count(0)<len(pcm)*.9
  clips.add(hashlib.sha256(pcm).hexdigest())
 if k.startswith('J'):
  sign=1 if spot['yaw']==90 else -1
  # Platforma02 przesuwa kadłub w stronę dziobu, rufa z drabinką kończy się 25 cm od pomostu.
  moved={**spot,'x':spot['x']+sign*(1.22+.17+.25-1)}
  shell=hull(moved)
  stern=moved['x']-sign*spot['length']/2
  ladder=box(min(stern,stern-sign*1.39),spot['z']-1.65,max(stern,stern-sign*1.39),spot['z']+1.65)
  obs[k]=shell.union(ladder)
 else: obs[k]=hull(spot)
 margin=min(obs[k].distance(v) for v in docks.values())
 assert margin>.20,(k,margin)
 print(k,name,'od pomostu min.',round(margin,3),'m','ekrany',s['screens'],'próbka',s['sample'])
assert len(clips)==13
for (ka,a1),(kb,b1) in combinations(obs.items(),2):
 assert a1.intersection(b1).area<1.e-6,(ka,kb)
print('OK',len(obs),'stanowisk, 13 modeli, 13 nagrań, 4 wolne miejsca dla jachtów')
