"""Kontrola kompletności dostawy po odczycie głównej sceny MM127."""
from pathlib import Path
import json
import re
import unittest

ROOT = Path(__file__).resolve().parents[2] / 'unity-city/Assets'
ED = ROOT / 'Editor/Mistrzowie'
RS = ROOT / 'Braxhorn/RS_Play/Editor'
def code(file):
    return file.read_text(encoding='utf-8-sig')

class Montaz(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.guard = code(ED / 'BraxMontazMM.cs')
        cls.generate = code(ED / 'BraxChampionsBuildings.cs')
        cls.halls = code(ED / 'BraxChampionsHale.cs')
        cls.stream = code(ED / 'BraxChampionsPodzial.cs')

    def test_one_owner_per_footprint_and_one_streaming_zone(self):
        homes = json.loads(code(RS / 'Osiedle.json'))['homes']
        names = re.findall(r'"(\w+)"', self.guard.split('Modele =')[1].split('}')[0])
        self.assertCountEqual(names, [h['model'] for h in homes])
        self.assertEqual(len(set(names)), 4)
        for name in names:
            self.assertEqual(self.stream.count('Mistrzowie_Apartamenty_' + name + '"'), 1)
        for key in ('NazwaAreny', 'NazwaBoks1', 'NazwaMma'):
            self.assertEqual(self.halls.count('BraxMontazMM.Jeden(' + key + ','), 1)
        self.assertNotIn('Krok("Arena 2, klub', self.generate)
        self.assertNotIn('Krok("Apartamenty przy promenadzie', self.generate)

    def test_houses_use_real_driveway_after_resume(self):
        s = code(RS / 'RSNeighbourhood.cs')
        roles = {p['role'] for p in json.loads(code(RS / 'Osiedle.json'))['parts']}
        expected = set(re.findall(r'"([a-z]+)"', self.guard.split('foreach (string rola in')[1].split('}')[0]))
        self.assertIn('paving', expected)
        self.assertLessEqual(expected, roles - {'carport'})
        self.assertIn('ulica.Find("Osiedle paving")', s)
        self.assertLess(s.index('BraxMontazMM.Jeden(BraxMontazMM.Droga'), s.index('BraxMontazMM.Jeden(BraxMontazMM.Dom'))
        self.assertLess(s.index('Place(home, podjazd)'), s.rindex('Physics.SyncTransforms()'))
        self.assertLess(s.rindex('Physics.SyncTransforms()'), s.index('Gardens(ulica)'))

    def test_hall_is_required_before_counting_t11(self):
        a = self.generate.index('Krok("kasyno T11"')
        b = self.generate.index('Licznik("T11",1)', a)
        self.assertIn('BraxMontazMM.Jeden(BraxMontazMM.T11', self.generate[a:b])
        src = code(ED / 'Wawer/WawerHallV15.cs')
        counts = list(map(int, src.split('required = {')[1].split('}')[0].split(',')))
        for key,n in [('automaty.Length',sum(counts[1:9])),('apex.Length',counts[9]),
                      ('WymianaK01>(true).Length',counts[10]),('BarWawerB01>(true).Length',counts[11])]:
            self.assertIn(key+' != '+str(n),self.guard)
        self.assertIn('fotele.Count == '+re.search(r'seats != (\d+)',src).group(1),self.guard)
        self.assertIn('!f.approach', self.guard)

    def test_missing_objects_and_stale_markers_are_rejected_after_load(self):
        s = code(ED / 'BraxChampionsBuild.cs')
        reopen = s.index('scene=EditorSceneManager.OpenScene(BraxChampionsFoundation.ScenePath,OpenSceneMode.Single);')
        self.assertLess(s.index('BraxMontazMM.Sprawdz(scene);',reopen),s.index('report.sceneReloadPassed=true',reopen))
        self.assertIn('BraxMontazMM.Sprawdz(scene);',s.split('static void SprawdzPrzeniesienie(Scene scene)')[1].split('BraxChampionsPodzial.Podziel(')[0])
        self.assertIn('s.Contains("sam trawnik")', self.guard)
        self.assertIn('throw new InvalidDataException("MM_MONTAZ powielony', self.guard)
        self.assertIn('if (!Komplet(wynik, id)) throw', self.guard)
        self.assertIn('miejsca?.Length == 1196',self.guard)
        self.assertIn('gym.people?.Length == 10',self.guard)
        self.assertIn('BraxBoks1Montaz.Komplet(g)',self.guard)

if __name__ == '__main__':
    unittest.main()
