"""Regressions for the Wawer floor. The public checkout must work without the CI transfer key."""
import hashlib
import json
import math
from pathlib import Path
import re
import unittest

CITY = Path(__file__).resolve().parents[2] / 'unity-city'
EDITOR = CITY / 'Assets/Editor/Mistrzowie'
PACK = CITY / 'Prywatne/braxhorn-mistrzowie-wawer-v15-20261220'
LAYOUT = json.loads((EDITOR / 'Wawer/HallV15.json').read_text(encoding='utf-8'))
PLAN = LAYOUT['items']


def digest(f):
    return hashlib.sha256(f.read_bytes()).hexdigest()


class WawerV15(unittest.TestCase):
    def test_ids_and_capacity(self):
        self.assertEqual(len(PLAN), 85)
        self.assertEqual(len({p['code'] for p in PLAN}), 85)
        self.assertEqual(sum(p['seats'] for p in PLAN), 180)
        for k, (amount, seats) in enumerate(zip((64,4,2,2,1,2,3,2,1,3,1), (1,6,6,5,12,6,6,6,16,0,0)), 1):
            family = [p for p in PLAN if p['kind'] == k]
            self.assertEqual(len(family), amount)
            for p in family:
                self.assertEqual(p['seats'], seats)
                self.assertEqual(len(p['access']), 7 if k == 11 else seats)

    def test_local_scale_and_separate_kiosks(self):
        x = [p['at']['x'] for p in PLAN if p['kind'] == 10]
        for a,b in zip(sorted(x), (18.05,19.37,20.69)):
            self.assertAlmostEqual(a, b, places=3)
        for p in PLAN:
            self.assertAlmostEqual(p['scale'], 1.8 / 2.33 if p['kind'] == 11 else 1, places=5)
            self.assertIn(p['at']['y'], (.215536, .235, .2405, .253))
        self.assertEqual(len(LAYOUT['reserve']), 7)
        self.assertTrue(all(min(c['size'].values()) > 0 for c in LAYOUT['reserve']))

    def test_approaches_unique_and_in_hall(self):
        at = [(q['x'], q['z']) for p in PLAN for q in p['access']]
        self.assertEqual(len(at), 187)
        for i, (x,z) in enumerate(at):
            self.assertTrue(abs(x) < 37.8 and abs(z) < 27.8)
            self.assertTrue(all(math.hypot(x-u,z-v) > .40 for u,v in at[i+1:]))
        source = (EDITOR / 'Wawer/WawerHallV15.cs').read_text(encoding='utf-8')
        self.assertIn('row[j].approach = marker', source)

    def test_unity_floor_no_legacy_banks_or_public_tables(self):
        s = (EDITOR / 'BraxChampionsCasinoT11Hall.cs').read_text(encoding='utf-8')
        active = re.sub(r'#if !UNITY_EDITOR\b.*?#endif', '', s, flags=re.S)
        self.assertEqual(active.count('WawerHallV15.Install(g)'), 1)
        for fn in ('Bank', 'Karuzela', 'Ruletka', 'Blackjack', 'Bakarat', 'SicBo', 'KoloFortuny', 'Holdem'):
            self.assertNotIn('BraxChampionsKasynoSprzet.' + fn + '(', active)
        for fn in ('Kasa','Recepcja','Szatnia','SalonVip'):
            self.assertIn('BraxChampionsKasynoSprzet.' + fn + '(', active)
        self.assertIn('PrivateClub(g', active)
        sky = (EDITOR / 'BraxChampionsWiezowce.cs').read_text(encoding='utf-8')
        self.assertNotIn('WawerHallV15', sky)
        self.assertIn('BraxChampionsKasynoSprzet.Bank(', sky)

    def test_installer_metadata_and_digest(self):
        manifest = json.loads((PACK / 'manifest.json').read_text(encoding='utf-8'))
        self.assertIn(PACK.name, Path(__file__).with_name('montaz_wlasciciela.py').read_text(encoding='utf-8'))
        self.assertEqual(len(manifest['files']), 36)
        for name, sha in manifest['files'].items():
            self.assertTrue((CITY / (name + '.meta')).is_file(), name)
            if (CITY / name).exists():
                self.assertEqual(digest(CITY / name), sha)
        for i, part in enumerate(manifest['parts']):
            self.assertEqual(part['name'], 'part-%03d.cms' % i)
            f = PACK / part['name']
            self.assertEqual(f.stat().st_size, part['size'])
            self.assertEqual(digest(f), part['sha256'])
        self.assertEqual(digest(PACK / 'recipient.crt'), manifest['recipientCertificateSha256'])

    def test_single_vip_table_and_named_team(self):
        vip = (EDITOR / 'BraxChampionsKasynoSalonVip.cs').read_text(encoding='utf-8')
        active = re.sub(r'#if !UNITY_EDITOR\b.*?#endif', '', vip, flags=re.S)
        self.assertNotIn('Blackjack(k,', active)
        self.assertNotIn('Bakarat(k,', active)
        self.assertIn('VipButelkaWys', active)
        tables = [p['code'] for p in PLAN if -33 < p['at']['x'] < -25 and 15.4 < p['at']['z'] < 27.35]
        self.assertEqual(tables, ['07-03'])
        team = json.loads((EDITOR / 'Wawer/TeamV15.json').read_text(encoding='utf-8'))['team']
        self.assertEqual([m['person'] for m in team], ['Marta', 'Adam', 'Filip', 'Iga', 'Joanna', 'Nadia', 'Lena'])
        for m in team:
            self.assertTrue(m['question'] and m['answer'] and m['role'])

    def test_team_pack(self):
        pack = PACK.with_name('braxhorn-mistrzowie-wawer-obsada-20261220')
        manifest = json.loads((pack / 'manifest.json').read_text(encoding='utf-8'))
        expected = {'Assets/Editor/Mistrzowie/Wawer/Zespol/Team%d.bytes' % i for i in range(7)}
        expected.update('Assets/Mistrzowie/Wawer/Zespol/%s%d.%s' % (prefix, i, ext)
                        for i in range(7) for prefix, ext in [('Q','wav'),('A','wav'),('T','png'),('F','png')])
        self.assertEqual(set(manifest['files']), expected)
        for f in expected:
            self.assertTrue((CITY / (f + '.meta')).is_file())
        for part in manifest['parts']:
            self.assertEqual(digest(pack / part['name']), part['sha256'])
        for name in ('recipient.crt', 'recipient.pem.enc'):
            self.assertEqual(digest(pack / name), digest(PACK / name))
