"""Zgodność planu terenu, modeli i tras z zapisem MM127. Bez uruchamiania Unity."""
from collections import Counter
from pathlib import Path
import hashlib
import itertools
import json
import math
import re
import unittest

from promenade_layout import (PAVILION_PADS, PARKING_RECTS, PARKING_PATHS,
                               PARKING_DRIVES, ZONE_PATHS, ZONE_RECTS)
from montaz_wlasciciela import PACKAGES
from port_layout import shoreline

CITY = Path(__file__).resolve().parents[2] / 'unity-city'
ED = CITY / 'Assets/Editor/Mistrzowie'
FLORA = CITY / 'Assets/Braxhorn/Flora32'
PLANTS = json.loads((FLORA / 'Promenada.json').read_text())['plants']


class Promenada(unittest.TestCase):
    def test_clear_ground(self):
        # Teren pasa zieleni. Poza nim 117 arek przy plaży i stolikach
        # korzysta z istniejących rabat, bez drugiej kopii w planie.
        self.assertEqual(len(PLANTS), 875)
        species = Counter(p['model'] for p in PLANTS)
        self.assertEqual(len(species), 14)
        self.assertEqual(species['Areca'], 101)
        self.assertTrue({'Washingtonia','Cocos'}.isdisjoint(species))
        reserved = list(itertools.chain(PAVILION_PADS, PARKING_RECTS, PARKING_PATHS,
                                        PARKING_DRIVES, ZONE_PATHS, ZONE_RECTS))
        reserved += [(138.55,-120,17.45,14), (792,-120,19,32), (302.89*1.8/2.33-1,-121,(332.40-302.89)*1.8/2.33+2,35)]
        reserved += [(x,-120,2.6,33) for x in (122,203,283,354,457,559,645,680,747,850,886,957,1103,1132)]
        points = set()
        for p in PLANTS:
            x,z = p['x'],p['z']
            self.assertEqual(p['group'], 10)
            self.assertTrue(51 < x < 1149 and -119.75 < z < -87.4 and 0 <= p['yaw'] < 360)
            self.assertNotIn((x,z),points)
            points.add((x,z))
            self.assertFalse(any(a <= x <= a+w and b <= z <= b+d for a,b,w,d in reserved),p)
        for a in range(50,1150,100):
            self.assertTrue(any(a <= x < a+100 for x,z in points),a)

    def test_animals(self):
        src = (ED / 'BraxFaunaBuild.cs').read_text()
        actors = re.findall(r'\bDodaj\("(\w+)"',src)
        copies = re.findall(r'\bStado\("(\w+)", (\d+),',src)
        self.assertEqual(len(set(actors)),9)
        self.assertEqual(len(set(copies)),14)
        counts = Counter(actors + [k for k,j in copies])
        for species,n in [('Mewa',7),('Golab',8),('Labedz',2)]:
            self.assertEqual(counts[species], n)
            self.assertEqual({int(j) for k,j in copies if k==species}, set(range(2,n+1)))
        for name,turns,step,start,end in [('Bielik',8,30.1,7.883,6.45),('Bocian',10,25.9,6.783,5.55)]:
            call = src.split('Dodaj("'+name+'"')[1].split(');')[0]
            self.assertEqual(call.count('Flight_Glide'),turns)
            x,z = map(float,re.search(r'Vector3\(([\d.]+)f,.*?,(-[\d.]+)f\)',call).groups())
            total = turns*step+start+end
            straight = total/2 - math.pi*14
            self.assertGreater(straight,0)
            # Nawrot nad linią brzegową, nie okrąg nad dachem pawilonu.
            self.assertLess(abs(z-straight-28-shoreline(x)),14)
        self.assertEqual((ED/'BraxDebyMM.cs').read_text().count('Point("'),9)

    def test_private_models_and_audio(self):
        base=CITY/'Prywatne'
        keys=set()
        for code,items in [('deby',3), ('patrolp4',5)]:
            name='braxhorn-mistrzowie-'+code+'-20261221'
            prefix,=PACKAGES[name]
            pack=base/name
            m=json.loads((pack/'manifest.json').read_text())
            self.assertEqual(len(m['files']),items)
            for key in ('recipient.crt','recipient.pem.enc'):
                self.assertEqual((pack/key).read_bytes(),(base/'braxhorn-mistrzowie-fauna-20261217'/key).read_bytes())
            h=hashlib.sha256()
            for i,part in enumerate(m['parts']):
                self.assertEqual(part['name'],f'part-{i:03d}.cms')
                data=(pack/part['name']).read_bytes()
                self.assertEqual(hashlib.sha256(data).hexdigest(),part['sha256'])
                self.assertEqual(len(data),part['bytes'])
                h.update(data)
            self.assertEqual(h.hexdigest(),m['cmsSha256'])
            for f in m['files']:
                self.assertTrue(f.startswith(prefix) and '..' not in f)
                guid=re.search(r'^guid: ([0-9a-f]{32})$',(CITY/(f+'.meta')).read_text(),re.M)[1]
                self.assertNotIn(guid,keys)
                keys.add(guid)
        kit=CITY/'Assets/Braxhorn/P4'
        importer=re.search(r'^guid: ([0-9a-f]{32})$',(kit/'Editor/P4Importer.cs.meta').read_text(),re.M)[1]
        self.assertIn('guid: '+importer,(kit/'BRAXHORN_P4.bxp4.meta').read_text())
