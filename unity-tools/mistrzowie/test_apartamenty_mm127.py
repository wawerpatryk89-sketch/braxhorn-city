"""Kontrola siatki i źródeł osiedla przy promenadzie bez edytora Unity."""
from pathlib import Path
import json
import math
import re
import unittest

from shapely import affinity
from shapely.geometry import Point, Polygon, box
from shapely.ops import unary_union

from apartamenty_mm127 import CEL, teren
from layout import DRIVE_MOUTHS, MOUTH_CUTS, RS_TEREN, RS_WJAZD, RS_ZATOKI, RS_DOMY, PAVING_Y

CITY = Path(__file__).resolve().parents[2] / 'unity-city'
R = CITY / 'Assets/Braxhorn/RS_Play'
F = CITY / 'Assets/Braxhorn/Flora32'


def read(path):
    return json.loads(path.read_text(encoding='utf8'))


def unpack(section):
    xz, t = section['xz'], section['triangles']
    vertices = list(zip(xz[::2], xz[1::2]))
    return [Polygon([vertices[v] for v in t[j:j+3]]) for j in range(0, len(t), 3)]


class Osiedle(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.plan = read(CEL)
        cls.tris = {s['role']: unpack(s) for s in cls.plan['parts']}
        cls.layers = {k: unary_union(t) for k, t in cls.tris.items()}
        cls.plants = read(F/'Osiedle.json')['plants']
        cls.catalog = read(F/'Flora32.json')['entries']

    def test_ground_no_cracks_or_double_surfaces(self):
        expected = teren()
        combined = unary_union([v for k,v in self.layers.items() if k != 'carport'])
        self.assertLess(combined.symmetric_difference(expected).area, .000001)
        faces = [face for k, group in self.tris.items() if k != 'carport' for face in group]
        self.assertLess(abs(sum(f.area for f in faces)-combined.area), .000001)
        self.assertTrue(all(f.area > .00001 and not f.exterior.is_ccw for f in faces))
        self.assertTrue(all(p in MOUTH_CUTS for p in RS_TEREN + RS_WJAZD))
        for s in self.plan['parts']:
            self.assertAlmostEqual(s['y'], PAVING_Y+{'base':-.035,'carport':.006}.get(s['role'],0))

    def test_street_and_footpaths(self):
        self.assertEqual([m for m in DRIVE_MOUTHS if m[0]=='RS_X800'], [('RS_X800',790.,-1.25,790.,11.25)])
        road = self.layers['asphalt']
        self.assertTrue(road.covers(box(762, 2, 783, 8)))
        self.assertTrue(self.layers['paving'].union(road).union(self.layers['paint']).buffer(1e-6).covers(box(708.81,-53,711.19,53)))
        self.assertTrue(all(not road.intersects(box(x-9.6,z-4.8,x+9.6,z+10.95)) for _,x,z in RS_DOMY))
        self.assertEqual(self.plan['homes'], [dict(model=n,x=x,z=z) for n,x,z in RS_DOMY])
        for _,x,z in RS_DOMY:
            edge = 2 if z < 0 else 32
            self.assertTrue(self.layers['paving'].covers(box(x-1.34,round(z+10.95,3),x+1.34,edge-.23)))
            self.assertTrue(road.covers(Point(x,5 if z<0 else 35)))

    def test_carports_and_guest_bays(self):
        layers = self.layers
        drivable = unary_union([layers[k] for k in ('asphalt','parking','drive','paint','paving','base')]).buffer(.001)
        for name,x,z in RS_DOMY:
            sign = -1 if name in ('Perla','Ravello') else 1
            for offset in (3.4,6.3):
                cx = x+sign*offset
                self.assertTrue(drivable.covers(box(cx-1.1,z+3.3,cx+1.1,5 if z<0 else 35)))
        self.assertTrue(layers['base'].covers(layers['carport']))
        self.assertEqual(len(layers['carport'].geoms),4)
        self.assertEqual(len(RS_ZATOKI),2)
        for x,z in RS_ZATOKI:
            self.assertTrue(layers['paving'].covers(box(x-1.79,z-7.59,x+7.99,z-5.61)))
            for cx in (x+1.55,x+4.65):
                self.assertTrue(layers['parking'].covers(box(cx-1.1,z-5.3,cx+1.1,z-.3)))
        self.assertGreater(len(self.tris['paint']), 0)
        kerb = next(p for p in self.plan['parts'] if p['role']=='kerb')
        self.assertEqual(set(kerb['lift']),{0,.065})
        self.assertEqual(len(kerb['lift'])*2,len(kerb['xz']))

    def test_turns(self):
        # Obrys samochodu 4,8 x 2 m, dwa kierunki i łuk na włączeniu do X800.
        road = self.layers['asphalt'].buffer(.001)
        car = box(-2.4,-1,2.4,1)
        for x,z,a in [(657,12,180),(761,12,270),(761,28,0),(657,28,90),(775,12,180)]:
            for angle in range(a,a+91,3):
                rad = math.radians(angle)
                for r in (5.65, 8.45):
                    hull = affinity.translate(affinity.rotate(car,angle+90),x+r*math.cos(rad),z+r*math.sin(rad))
                    self.assertTrue(road.covers(hull),(x,z,angle,r))

    def test_gardens(self):
        self.assertEqual({p['model'] for p in self.plants}, {e['model'] for e in self.catalog})
        self.assertEqual(len(self.plants),len({(p['x'],p['z']) for p in self.plants}))
        forbidden = unary_union([self.layers[k] for k in ('asphalt','kerb','base','paving','drive','parking','paint')])
        for p in self.plants:
            if 'wall' in p:
                self.assertIn(p['wall'], ('Perla','Onice'))
                self.assertEqual(p['model'],'Ivy')
                continue
            x,z=p['x'],p['z']
            shape = box(x-.415,z-1,x+.415,z+1) if p['model']=='Hedge' else Point(x,z).buffer(.72 if p['model'] in ('Phoenix','Washingtonia') else .32)
            self.assertFalse(forbidden.intersects(shape), p)
            self.assertLess(x,774)

    def test_files_and_guids(self):
        sources={}
        for name in ('montaz-1712','wawer-t11-1712','a2-z935-1712','rancho10-1712',
                     'rosliny-32-20261220','apartamenty-20261220'):
            files=read(CITY/'Prywatne'/('braxhorn-mistrzowie-'+name)/'manifest.json')['files']
            self.assertTrue(sources.keys().isdisjoint(files.keys()))
            sources.update(files)
        paths={s['key']:s['path'] for s in read(F/'Wspolne.json')['sources']}
        required=set()
        for e in self.catalog:
            self.assertEqual(len(e['levels']),3)
            for item in e['levels']:
                self.assertEqual(len(item['triangles']),len(set(item['triangles'])))
                required.add('Models/'+item['file'])
                for t in item['slots']:
                    wood=t.startswith('Trunk') or t.endswith('_bark') or t in {'jolcham_oak_bark_01','Birch','BH_Bark'}
                    required.add('Textures/'+t+('.jpg' if wood or t in {'Blades','Colors'} else '.png'))
                    required.add('Textures/'+t+'_N.jpg')
        self.assertTrue(paths.keys() <= required)
        used={paths.get(key,'Assets/Braxhorn/Flora32/'+key) for key in required}
        self.assertEqual(len(used),134)
        for n,_,_ in RS_DOMY:
            for suffix in ('','_LOD1','_COL'):
                used.add('Assets/Braxhorn/RS_Play/Models/BRAXHORN_'+n+suffix+'.fbx')
            for mat in read(R/'Editor'/(n+'_materialy.json'))['materials']:
                for m in mat['maps']:
                    used.add('Assets/Braxhorn/RS_Play/maps/'+m)
        for audio in ('Slide','Switch','Ready','Splash','Stream','Motor','Fire'):
            used.add('Assets/Braxhorn/RS_Play/Audio/'+audio+'.wav')
        self.assertTrue(used <= sources.keys(), used-sources.keys())
        guids=set()
        for name in used:
            guid=re.search(r'^guid: ([0-9a-f]{32})$',(CITY/(name+'.meta')).read_text(),re.M).group(1)
            self.assertNotIn(guid,guids)
            guids.add(guid)

    def test_generator_hooks(self):
        ed = CITY/'Assets/Editor/Mistrzowie'
        self.assertEqual((ed/'BraxChampionsBuildings.cs').read_text().count('RSNeighbourhood.Build'),1)
        stream=(ed/'BraxChampionsPodzial.cs').read_text()
        for model,_,_ in RS_DOMY:
            self.assertEqual(stream.count('Mistrzowie_Apartamenty_'+model+'"'),1)
        self.assertNotIn('DROGA OSIEDLOWA X800',stream)
        self.assertEqual((R/'Editor/RSBuilder.cs').read_text().count('AddComponent<BraxTelewizor>()'),1)
