"""Zgodność nakładek z autami salonu. Testy działają też bez klucza właściciela."""
import gzip
import hashlib
import json
from pathlib import Path
import re
import struct
import unittest

from montaz_wlasciciela import PACKAGES
from wlewy_v3 import GARAGE, reconstruct

HERE = Path(__file__).resolve().parent
CITY = HERE.parents[1] / 'unity-city'
EDITOR = CITY / 'Assets/Editor/Mistrzowie'
PACK = CITY / 'Prywatne/braxhorn-mistrzowie-wlewyv3-20261221'
META = json.loads((PACK / 'manifest.json').read_text())
INFO = json.loads((HERE / 'odbior/Dokumentacja/WlewyV3.json').read_text())
TARGET = 'Assets/Braxhorn/WlewyV3/'
FIVE = {'b69_bx10022', 'v77_bx10023', 'k88_bx10024', 's62_bx10025', 'gt_bx10026'}


def make_glb(nodes, data, animations):
    js = json.dumps({'nodes': [{'name': n} for n in nodes], 'animations': animations}).encode()
    js += b' ' * (-len(js) % 4)
    prefix = struct.pack('<4sIII4s', b'glTF', 2, 28+len(js)+len(data), len(js), b'JSON') + js
    return prefix + struct.pack('<I4s', len(data), b'BIN\0') + data


def example(names, actions):
    original = make_glb(['Wheel'], b'body', ['door'])
    new = make_glb(names, b'bodyport', actions)
    binary = struct.pack('<4s32s32sII', b'BXG3', hashlib.sha256(original).digest(),
                         hashlib.sha256(new).digest(), len(new)-8, 4) + new[:-8] + new[-4:]
    return original, new, binary


class WlewyV3(unittest.TestCase):
    nodes = ['Wheel', 'BX_FuelPort', 'BX_FuelFlap', 'BX_FuelSocket', 'BX_NozzleSeat']
    actions = ['door', 'BX_Flap_Open', 'BX_Flap_Close']

    def test_binary_identity(self):
        old, new, data = example(self.nodes, self.actions)
        self.assertEqual(reconstruct(old, gzip.compress(data)), new)

    def test_reject_wrong_base_and_corruption(self):
        old, new, data = example(self.nodes, self.actions)
        for base, patch in ((new, data), (old, data[:-1]), (old, data[:68]+b'\xff'*4+data[72:])):
            with self.assertRaises(ValueError):
                reconstruct(base, gzip.compress(patch))

    def test_reject_missing_parts_and_lost_motion(self):
        for names, actions in ((self.nodes[:-1], self.actions), (self.nodes, self.actions[1:]),
                               (self.nodes + self.nodes[-1:], self.actions), (self.nodes[1:], self.actions)):
            old, _, data = example(names, actions)
            with self.assertRaises(ValueError):
                reconstruct(old, gzip.compress(data))

    def test_catalog_and_bases(self):
        self.assertEqual(set(GARAGE), {'E7', 'GT4', 'S9'})
        self.assertEqual(set(INFO), set(GARAGE) | FIVE)
        self.assertEqual(sum(INFO[k]['vertices'] for k in FIVE), 107338)
        def files(pack):
            return json.loads((CITY / 'Prywatne' / pack / 'manifest.json').read_text())['files']
        prestige = files('braxhorn-mistrzowie-prestige-1712')
        salon = files('braxhorn-sklep-salon-auta-05')
        for k in GARAGE:
            self.assertEqual(INFO[k]['input'], prestige['Assets/Braxhorn/Prestige/'+k+'.glb'])
        for k in FIVE:
            self.assertEqual(INFO[k]['input'], salon['pojazdy_salon_05/'+k+'.bytes'])

    def test_private_parts_and_unity_guids(self):
        self.assertEqual(PACKAGES[PACK.name], (TARGET,))
        self.assertEqual(set(META['files']), {TARGET+k+'.bytes' for k in INFO})
        combined = hashlib.sha256()
        for i, part in enumerate(META['parts']):
            self.assertEqual(part['name'], f'part-{i:03}.cms')
            data = (PACK / part['name']).read_bytes()
            self.assertEqual((len(data), hashlib.sha256(data).hexdigest()), (part['bytes'], part['sha256']))
            combined.update(data)
        self.assertEqual(combined.hexdigest(), META['cmsSha256'])
        self.assertEqual(hashlib.sha256((PACK/'recipient.crt').read_bytes()).hexdigest(), META['recipientCertificateSha256'])
        guids = set()
        for name in list(META['files']) + [TARGET+k+'.glb' for k in GARAGE]:
            guids.add(re.search(r'guid: ([a-f0-9]{32})', (CITY/(name+'.meta')).read_text()).group(1))
            if (CITY/name).exists():
                check = META['files'][name] if name.endswith('.bytes') else INFO[Path(name).stem]['v3']
                self.assertEqual(hashlib.sha256((CITY/name).read_bytes()).hexdigest(), check)
        self.assertEqual(len(guids), 11)

    def test_connection(self):
        reader = (EDITOR/'BraxSalonKolekcja.cs').read_text()
        stage = (EDITOR/'BraxPrestigeMontaz.cs').read_text()
        salon = (EDITOR/'BraxChampionsSalonAuto.cs').read_text()
        station = (CITY/'Assets/Mistrzowie/Z330/BraxhornStation.cs').read_text()
        self.assertIn('level == 0 && id == "Shell" && key == "Paint"', reader)
        self.assertIn('r.transform.IsChildOf(w.klapka)', reader)
        self.assertIn('if (WlewPrestige(a)) BraxSalonKolekcja.WlewGLB(copy)', salon)
        self.assertIn('if(id=="S9")BraxSalonKolekcja.WlewGLB(blisko.gameObject)', stage)
        self.assertNotRegex(salon, r'new Auto\s*\{\s*plik\s*=\s*"S9"')
        self.assertIn('wlew.Ustaw(time,length)', station)
        self.assertIn('vehicle!=tankowaneAuto', station)
        self.assertIn('ZakonczTankowanie(false)', station)
        self.assertGreaterEqual(station.count('ZakonczTankowanie(true)'), 2)
