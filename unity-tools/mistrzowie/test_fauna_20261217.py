"""Kontrole paczki przed otwarciem w Unity, niezależne od prywatnego klucza CI."""
import csv
import hashlib
import json
import math
import re
import unittest
from pathlib import Path

from montaz_wlasciciela import PACKAGES
from port_layout import shoreline
from promenade_layout import PAVILIONS, FURNITURE, PALM_BEDS

CITY = Path(__file__).resolve().parents[2]/'unity-city'
PACK = CITY/'Prywatne/braxhorn-mistrzowie-fauna-20261217'
FILES = json.loads((PACK/'manifest.json').read_text())
SRC = (CITY/'Assets/Editor/Mistrzowie/BraxFaunaBuild.cs').read_text(encoding='utf-8')
LAND = {obj: (float(x), float(z), float(r)) for obj, x, z, r in re.findall(
    r'Dodaj\("(\w+)", new Vector3\(([\d.]+)f,[^,]+,(-[\d.]+)f\)\*K, ([\d.]+)f,', SRC)}
PROGRAM = {obj: [prefix+'_'+a for a in actions.split()] for obj, prefix, actions in re.findall(
    r'Dodaj\("(\w+)", [^;]+?, \d+, "(\w+)",\s*"([\w ]+)"\);', SRC)}


def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()


class Fauna(unittest.TestCase):
    def test_parts_cms_and_recipient(self):
        self.assertEqual(digest(PACK/'recipient.crt'), FILES['recipientCertificateSha256'])
        other = PACK.parent/'braxhorn-mistrzowie-montaz-1712'
        self.assertEqual(digest(other/'recipient.crt'), digest(PACK/'recipient.crt'))
        h = hashlib.sha256()
        for i, part in enumerate(FILES['parts']):
            self.assertEqual(part['name'], f'part-{i:03d}.cms')
            p = PACK/part['name']
            self.assertEqual(digest(p), part['sha256'])
            self.assertEqual(p.stat().st_size, part['bytes'])
            h.update(p.read_bytes())
        self.assertEqual(h.hexdigest(), FILES['cmsSha256'])

    def test_restore_and_guid(self):
        folder, = PACKAGES[PACK.name]
        guids = []
        for name in FILES['files']:
            self.assertTrue(name.startswith(folder) and '..' not in name)
            meta = CITY/(name+'.meta')
            guids += re.findall(r'^guid: ([a-f0-9]{32})$', meta.read_text(), re.M)
        self.assertEqual(len(guids), 53)
        self.assertEqual(len(set(guids)), 53)

    def test_cast_and_tracks(self):
        names = {Path(f).stem for f in FILES['files'] if f.endswith('.glb')}
        self.assertEqual(names - {'BH_Komin','BH_Gniazdo_Lite','BH_Podstawa_Gniazda'}, set(PROGRAM))
        audio = {Path(f).stem for f in FILES['files'] if f.endswith('.ogg')}
        self.assertEqual(len(audio), 41)
        self.assertEqual(len(PROGRAM), 9)
        self.assertEqual(len(LAND), 8)
        for moves in PROGRAM.values():
            self.assertFalse(set(moves) - audio)
        self.assertEqual(PROGRAM['Byk'].count('Byk_Charge'), 2)

    def test_pedestrian_corridor(self):
        for name in ['Bruno','Argo','Golab','Figo']:
            x,z,r = LAND[name]
            r = r or 2.636/math.pi
            self.assertGreater(z-r-1.2, -141.4)
            self.assertLess(z+r+1.2, -126.5)
            for ax, az in [(px,pz) for _,px,pz in FURNITURE] + PALM_BEDS:
                self.assertGreater(math.hypot(x-ax, z-az), r+2.6)

    def test_sea(self):
        for name in ['Mewa','Labedz']:
            x,z,r = LAND[name]
            self.assertLess(x+r+2,700)
            for i in range(361):
                t = math.radians(i)
                self.assertLess(z+r*math.cos(t)+2, shoreline(x+r*math.sin(t)))

    def test_nests_and_clearance(self):
        for bird, distance in [('Bielik',7.883+30.1+6.45),('Bocian',6.783+25.9+5.55)]:
            x,z,_ = LAND[bird]
            radius = distance/math.tau
            self.assertEqual(sum((a['x'],a['z']) == (x,z) for a in PAVILIONS), 1)
            for ax, az in PALM_BEDS:
                self.assertGreater(abs(math.hypot(x-ax, z-radius-az)-radius), 3)
            self.assertLess(z-2*radius,-128)
            self.assertGreater(z-2*radius,-140)

    def test_meadow(self):
        x,z,r = map(float, re.search(r'Wzgorze \+ new Vector3\(([\d.]+)f,-.02f,([\d.]+)f\), ([\d.]+)f', SRC).groups())
        # Limity i położenie płotu są w jednostkach Unity, promień w metrach.
        d = (r+1.8)*1.2944445
        self.assertTrue(38 < x-d < x+d < 65)
        self.assertTrue(65 < z-d < z+d < 155)
        with (CITY/'Assets/Source/Mistrzowie/WawerFlora/Drzewa.csv').open() as f:
            for t in csv.DictReader(f):
                self.assertGreater(math.hypot(x-float(t['x']), z-float(t['z'])), d+1)
