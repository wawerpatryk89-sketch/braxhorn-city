"""Pomiar promieni koron ze wszystkich LOD i kontrola względem gotowych siatek."""
from pathlib import Path
import hashlib, json, sys
from itertools import combinations
from shapely.geometry import box, Point
from boks1 import read, area_by_role

data=Path(__file__).resolve().parent/'Dokumentacja'
assets=data.parents[3]/'unity-city/Assets/Braxhorn/Flora32'
radii=json.loads((data/'Flora32_promienie.json').read_text())
plants=json.loads((assets/'Wille.json').read_text())['plants']
sums=json.loads((data/'Flora32_oryginaly.json').read_text())
for item,details in sums.items():
    assert hashlib.sha256((assets/item).read_bytes()).hexdigest()==details['sha256'],item
assert len(plants)==108 and len(radii)==5 and len(sums)==29
assert all(len(v)==3 for v in radii.values())
foundation=read(Path(sys.argv[1])/'Foundation.json')
infrastructure=read(Path(sys.argv[1])/'Infrastructure.json')
region=box(945,140,1200,1000)
grass=area_by_role(foundation,region)['grass'].buffer(0.0001)
road=area_by_role(infrastructure,region)
def pt(p):return Point(p['x'],p['z'])
def radius(p):return max(v[0] for v in radii[p['model']])+.05
def clearance(a,b):return pt(a).distance(pt(b))-radius(a)-radius(b)
for a,b in combinations(plants,2):
    assert clearance(a,b)>.05,(a,b,clearance(a,b))
for p in plants:
    crown=pt(p).buffer(radius(p),quad_segs=48)
    assert grass.covers(crown),(p,'poza trawnikiem',crown.difference(grass).area)
    for role,g in road.items():
        assert crown.disjoint(g),(p,role)
    for obj in infrastructure['streetLamps']+infrastructure['roadSigns']:
        assert crown.distance(pt(obj))>1,(p,obj)
    for old in foundation['plants']:
        assert crown.distance(pt(old))>3.5,(p,old)
for i in range(7):
    group=[p for p in plants if p['group']==i]
    assert len(group)==(30 if i==0 else 13)
    print(i,len(group),min(round(pt(p).distance(grass.boundary)-radius(p),3) for p in group),'m do granicy trawnika')
print('Minimalny odstęp z uwzględnieniem bufora 5 cm na roślinę',round(min(clearance(a,b) for a,b in combinations(plants,2)),3))
