"""Kontrola zrekonstruowanych działek promenady, obsady, zieleni oraz taryf MM."""
from pathlib import Path
import json
from shapely.geometry import Point,box
from boks1 import read,area_by_role
a=Path(__file__).resolve().parents[3]/'unity-city/Assets'
b=a/'Braxhorn'
f=read(a/'Source/Mistrzowie/Foundation.json')
src=area_by_role(f,box(125,-135,962,-79))
grass=src['grass'].buffer(.0002)
def data(name):return json.loads((b/name).read_text())
radii=json.loads(Path(__file__).with_name('Dokumentacja').joinpath('Flora32_promienie.json').read_text())
rs={k:max(v[0] for v in ar)+.08 for k,ar in radii.items()}
plants=data('Flora32/Promenada.json')['plants']
assert len(plants)==28
for i,p in enumerate(plants):
 pt=Point(p['x'],p['z'])
 r=rs[p['model']]
 assert grass.covers(pt.buffer(r))
 assert all(pt.distance(Point(v['x'],v['z']))>=r+rs[v['model']]+.1 for v in plants[:i])
 assert all(pt.distance(Point(v['x'],v['z']))>=r+3.5 for v in f['plants'])
 assert all(pt.distance(Point(v['x'],v['z']))>=r+2.4 for v in f['furniture']+f['promenade'])
 assert pt.distance(box(321.17,-106.57,349.98,-93.57))>=r+.1
for x,z,w,d in [(326.83,-108.25,17.93,2.89),(341.82,-120,2.94,11.75)]:
 assert src['paving'].buffer(.001).covers(box(x,z,x+w,z+d))
for x,w in [(152.30,3),(304.70,3.6),(601.75,3.5),(926,3)]:
 assert sum(g.intersection(box(x+.01,-119.99,x+w-.01,-108.01)).area for g in src.values())<.01
pos=data('Boxer/Promenada.json')['positions']
assert [p['id'] for p in pos]==list('ABC')
for q in pos:
 x,y,z=q['nominalXYZ']
 assert all(abs(m*2.33/1.8-n)<1e-4 for m,n in zip(q['nominalXYZ'],q['scaledXYZ']))
 assert min(Point(v['x'],v['z']).distance(box(x-.65,z-2.05,x+.65,z+.75)) for v in f['furniture']+f['promenade'])>1.15
assert len(data('Pawilon/Montaz.json')['stations'])==56
assert len(data('Riva/Montaz.json')['exhibits'])==20
assert len(data('BeachBar/Montaz.json')['seats'])==24
assert len(data('Ratownictwo/Montaz.json')['crew'])==6
assert len(data('Ratownictwo/Stanowiska.json')['doors'])==6
path='YachtClub/BraxhornYacht/Resources/BHYacht/'
for item,n in [('Pawilon/Montaz',122),('Riva/Montaz',66),('Ratownictwo/Stanowiska',103),('BeachBar/Montaz',86),(path+'Montaz',74)]:
 assert len(data(item+'.json')['boxes'])==n
c=data(path+'Katalog.json')
assert c['enablePayments'] is False and len(c['offers'])==26
codes=[]
for r in c['offers']:
 codes.extend(s['code'] for s in r['selections'])
 if r['id'] in ('L04','L09'):
  original=r['unityPhoto'].split('Miasto/')[-1]
  expected=json.loads((a.parent/'Prywatne/braxhorn-sklep-motorowki-02/manifest.json').read_text())
  assert original in expected['files'] and Path(original).name in (a/'Editor/Mistrzowie/BraxPromenadaMontaz.cs').read_text()
 else:assert (b/path/'Fotografie'/(r['id']+'.jpg')).stat().st_size>0
 if r['category']=='Rejsy':
  assert len(r['options'])==1 and r['options'][0]['minutes']==2880 and r['options'][0]['action']=='rejs'
 elif r['category']=='Jachty':
  assert [u['action'] for u in r['options']]==['czarter']*3+['zakup']
 else:assert all(u['action']=='wynajem' for u in r['options'])
assert sorted(codes)==sorted(o['id'] for o in f['berths'] if o['id'] not in ['F01','J12','J13','J14','J15'])
print('MM: 28 roślin, 4 dojścia w modelach, droga do bazy, 3 automaty, 56 stanowisk pawilonu, 20 eksponatów, 24 miejsca, 6 ratowników, 33 kody portu')
