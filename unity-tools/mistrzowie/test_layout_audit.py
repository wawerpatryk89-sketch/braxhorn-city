import copy,json,unittest
from pathlib import Path
from audit_layout import audit

class LayoutTests(unittest.TestCase):
    def setUp(self):self.buildings=json.loads(Path(__file__).with_name('plan_inventory.json').read_text())['buildings']
    def test_existing_reservations_keep_roads_and_metro_open(self):self.assertEqual(audit(self.buildings),[])
    def test_detects_overlapping_buildings(self):
        b=copy.deepcopy(self.buildings);b[1]['x']=b[0]['x'];b[1]['z']=b[0]['z']
        self.assertTrue(any('Overlapping' in e for e in audit(b)))
    def test_detects_building_in_road(self):
        b=copy.deepcopy(self.buildings);b[0]['x']=400
        self.assertTrue(any('Road/sidewalk' in e for e in audit(b)))
    def test_arena2_parking_avenue_and_road_are_reserved(self):
        from layout import ARENA2_SITE, ARENA2_PARKING, ARENA2_ALEJA, ARENA2_DROGA
        for x, z, w, d in (ARENA2_SITE, ARENA2_PARKING, ARENA2_ALEJA, ARENA2_DROGA):
            b = copy.deepcopy(self.buildings)
            b.append(dict(id='PROBA', x=x+w/2, z=z+d/2, w=1, d=1))
            self.assertIn('Overlapping reservations: A2/PROBA', audit(b))

    def test_towers_and_paths_clear_of_parking_and_metro(self):
        from layout import MOUTH_CUTS, ENTRANCE_PATHS, TOWER_WALKS, ARENA2_PARKING
        from shapely.geometry import box
        lots = {o['id']: box(o['x']-o['w']/2, o['z']-o['d']/2,
                             o['x']+o['w']/2, o['z']+o['d']/2) for o in self.buildings}
        self.assertEqual(lots['T19'].bounds, (125,360,175,410))
        self.assertEqual(lots['T15'].distance(lots['T19']), 15)
        self.assertEqual(lots['T15'].distance(lots['T16']), 45)
        for tid, front in (('T15', box(87,425,95,475)), ('T16', box(87,520,95,590))):
            self.assertEqual(sum(front.covers(box(x,z,x+w,z+d)) for x,z,w,d in TOWER_WALKS),1)
            for x,z,w,d in MOUTH_CUTS+ENTRANCE_PATHS:
                for area in (lots[tid],front):
                    self.assertLess(area.intersection(box(x,z,x+w,z+d)).area,1e-6)
            x,z,w,d = ARENA2_PARKING
            self.assertGreater(lots[tid].distance(box(x,z,x+w,z+d)),38.9)
            from layout import ARENA2_SITE
            x,z,w,d = ARENA2_SITE
            self.assertGreater(lots[tid].distance(box(x,z,x+w,z+d)),51)
            self.assertGreater(lots[tid].distance(lots["G1"]),700)
            self.assertGreater(lots[tid].distance(lots["A1"]),300)
