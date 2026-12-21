"""Wieże MM127. Kontrola niezależna od klucza oraz test eksportu po odtworzeniu."""
import hashlib
import json
from pathlib import Path
import re
import unittest
import zlib

from montaz_wlasciciela import PACKAGES

U = Path(__file__).resolve().parent
CITY = U.parents[1] / 'unity-city'
EDITOR = CITY / 'Assets/Editor/Mistrzowie'
PACK = CITY / 'Prywatne/braxhorn-mistrzowie-wiezev10-20261221'
META = json.loads((PACK/'manifest.json').read_text())
DATA = json.loads((U/'odbior/Dokumentacja/WiezeV10.json').read_text())
FOLDER = 'Assets/Braxhorn/WiezeV10/'

class WiezeV10(unittest.TestCase):
    def test_owner_assets(self):
        self.assertEqual(PACKAGES[PACK.name], (FOLDER,))
        digest = hashlib.sha256()
        for i, part in enumerate(META['parts']):
            self.assertEqual(part['name'], f'part-{i:03}.cms')
            data = (PACK / part['name']).read_bytes()
            self.assertEqual(len(data), part['bytes'])
            self.assertEqual(hashlib.sha256(data).hexdigest(), part['sha256'])
            digest.update(data)
        self.assertEqual(digest.hexdigest(), META['cmsSha256'])
        self.assertEqual(hashlib.sha256((PACK/'recipient.crt').read_bytes()).hexdigest(),META['recipientCertificateSha256'])
        self.assertEqual(len(META['files']),7)
        guids=set()
        for f,digest in META['files'].items():
            self.assertTrue(f.startswith(FOLDER))
            meta=(CITY/(f+'.meta')).read_text()
            guids.add(re.search(r'guid: ([a-f0-9]{32})',meta).group(1))
            if f.endswith('NORMAL.png'):
                self.assertIn('sRGBTexture: 0',meta)
                self.assertIn('textureType: 1',meta)
            if (CITY/f).exists():
                b=(CITY/f).read_bytes()
                self.assertEqual(hashlib.sha256(b).hexdigest(),digest)
                if f.endswith('.bytes'):
                    self.assertEqual(zlib.decompress(b,-15)[:8],b'BXT1\x03'+Path(f).stem.encode())
        self.assertEqual(len(guids),7)

    def test_blender_totals(self):
        self.assertEqual(DATA['T15']['levels'],{'T15':49})
        self.assertEqual(DATA['T16']['levels'],{'T16':56})
        self.assertEqual(DATA['T19']['levels'],{'T19W':44,'T19E':35})
        self.assertEqual(DATA['T19']['bridges'],2)
        self.assertEqual(sum(r['colliders'] for r in DATA.values()),566)
        self.assertEqual(sum(r['collisionTriangles'] for r in DATA.values()),127300)
        self.assertEqual(len({r['source'] for r in DATA.values()}),1)
        for k,d in DATA.items():
            self.assertEqual(META['files'][FOLDER+k+'.bytes'],d['sha256'])
            self.assertEqual(len(d['stairs']),len(d['levels']))

    def test_generator_and_reload(self):
        s=(EDITOR/'BraxChampionsWiezowce.cs').read_text()
        for k,d in DATA.items():
            self.assertRegex(s,'id="'+k+'".*shape=Shape.BlenderV10,floors='+str(max(d['levels'].values())))
        branch=s.split('case Shape.BlenderV10:')[1].split('break;')[0]
        self.assertIn('BraxWiezeV10.Montuj(',branch)
        self.assertNotIn('EllipseTower(',branch)
        self.assertNotIn('Taper(t)',branch)
        self.assertIn('CeilingPanels(poly)',s)
        self.assertIn('BraxWiezeV10.Sprawdz(id,', (EDITOR/'BraxMontazMM.cs').read_text())
