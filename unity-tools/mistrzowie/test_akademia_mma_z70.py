"""Akademia MMA MM127 4.2. Te testy nie wymagają prywatnego klucza."""
import hashlib
import json
import re
import unittest
from pathlib import Path

CITY = Path(__file__).resolve().parents[2] / 'unity-city'
ASSETS = CITY / 'Assets'
ED = ASSETS / 'Editor/Mistrzowie'
PACK = CITY / 'Prywatne/braxhorn-mistrzowie-mma-z70-20261220'
DIR = 'Assets/Mistrzowie/MMA/'
SRC = CITY / DIR


class Akademia(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.data = json.loads((PACK / 'manifest.json').read_text(encoding='utf8'))
        cls.hall = (ED / 'BraxChampionsHale.cs').read_text(encoding='utf8')
        cls.importer = (ED / 'MMA/BraxMmaImporter.cs').read_text(encoding='utf8')

    def test_one_site(self):
        self.assertEqual(self.hall.count('BraxMmaImporter.Postaw('), 1)
        self.assertIn('SetPositionAndRotation(wejscie,Quaternion.Euler(0,180,0))', self.importer)
        for old in ('SalaBokserska(', 'HalaSkorupa(', 'GymAWorki(', 'DoSali('):
            self.assertNotIn(old, self.hall)
        region = (ED / 'BraxChampionsPodzial.cs').read_text(encoding='utf8')
        self.assertEqual(region.count('Strefa("Mistrzowie_Akademia_MMA"'), 1)
        self.assertEqual(region.count('Strefa("Mistrzowie_Sala_Bokserska_'), 1)
        self.assertIn('Strefa("Mistrzowie_Sala_Bokserska_1"', region)

    def test_cast_and_scene(self):
        self.assertIn('[ScriptedImporter(5,"bxmma")]', self.importer)
        self.assertIn('r.ReadInt32()!=22', self.importer)
        self.assertIn('ctx.DependsOnSourceAsset(path)', self.importer)
        self.assertIn('person.clips.Length!=(i==0?6:i<3?1:27)', self.importer)
        self.assertIn('shapes!=(i==0?7:6)', self.importer)
        self.assertIn('nc!=166 || nm!=583', self.importer)
        self.assertIn('r.ReadInt32()!=10', self.importer)
        self.assertIn('gym.rig.Length!=112',self.importer.replace('p.GetComponent<BraxMmaAcademy>()','gym'))
        self.assertIn('DzwiekMMA => soundEnabled;', (ASSETS/'BraxGymPlayer.cs').read_text(encoding='utf8'))
        runtime = (SRC/'BraxMmaAcademy.cs').read_text(encoding='utf8')
        for token in ('BraxGymPlayer.OnCios+=Hit', 'BraxGymPlayer.OnCios-=Hit', 'BraxInterakcje.Dodaj(this)', 'BraxInterakcje.Usun(this)'):
            self.assertIn(token, runtime)

    def test_manifest_and_guids(self):
        files = self.data['files']
        self.assertEqual(len(files), 48)
        self.assertIn(DIR + 'BRAXHORN.bxmma', files)
        self.assertIn(DIR + 'Zespol.bytes', files)
        folder = DIR + 'Resources/BraxMMA/'
        self.assertIn(folder + 'dialogue.json', files)
        sounds = [k[len(folder):-4] for k in files if k.startswith(folder) and k.endswith('.wav')]
        self.assertEqual(len([k for k in sounds if k.isdecimal()]), 37)
        self.assertEqual(len(sounds),45)
        ids=set()
        for path in files:
            self.assertTrue(path.startswith(DIR))
            guid = re.search('^guid: ([0-9a-f]{32})$', (CITY / (path + '.meta')).read_text(), re.M)[1]
            self.assertNotIn(guid, ids)
            ids.add(guid)
            if (CITY / path).exists():
                self.assertEqual(hashlib.sha256((CITY / path).read_bytes()).hexdigest(), files[path])
        key=(ED/'MMA/BraxMmaImporter.cs.meta').read_text().split('guid: ')[1].splitlines()[0]
        self.assertIn('guid: '+key+', type: 3', (SRC/'BRAXHORN.bxmma.meta').read_text())

    def test_storage(self):
        self.assertIn(PACK.name, Path(__file__).with_name('montaz_wlasciciela.py').read_text())
        for chunk in self.data['parts']:
            blob = (PACK/chunk['name']).read_bytes()
            self.assertEqual(len(blob), chunk['size'])
            self.assertEqual(hashlib.sha256(blob).hexdigest(), chunk['sha256'])
        self.assertEqual(hashlib.sha256((PACK/'recipient.crt').read_bytes()).hexdigest(),
                         self.data['recipientCertificateSha256'])


if __name__ == '__main__':
    unittest.main()
