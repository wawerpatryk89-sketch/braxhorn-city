"""Ochrona nasadzeń Flora32 oraz manewrów na osiedlu przy X800."""
import json
import math
from pathlib import Path
import re
import unittest

from shapely import affinity
from shapely.geometry import box
from shapely.ops import unary_union

from apartamenty_mm127 import CEL, projekt, powierzchnie
from layout import RS_DOMY, RS_ZATOKI

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / 'unity-city/Assets/Editor/Mistrzowie'
PLANTS = ROOT / 'unity-city/Assets/Braxhorn/Flora32'


class Palma(unittest.TestCase):
    def test_sources_and_materials(self):
        code = '\n'.join(p.read_text() for p in ED.rglob('*.cs'))
        self.assertNotIn('miasto_palmy', code)
        self.assertNotIn('palm_hp_4', code)
        self.assertNotIn('miasto_palmy', Path(__file__).with_name('restore_private.py').read_text())
        trunk = (ED/'BraxChampionsPalmTrunk.cs').read_text()
        endpoints = dict(re.findall(r'public static GameObject (\w+) => Source\("([^"]+)"\)', trunk))
        self.assertEqual(endpoints, {'DatePalm':'Phoenix', 'Areca':'Areca'})
        used = {name for attr,name in endpoints.items() if 'BraxChampionsPalmTrunk.'+attr in code}
        self.assertEqual(used, {'Phoenix', 'Areca'})
        entries = {p['model']: p for p in json.loads((PLANTS/'Flora32.json').read_text())['entries']}
        for species in used:
            levels = entries[species]['levels']
            self.assertEqual([i['file'] for i in levels], [species+'_'+suffix+'.fbx' for suffix in ('Near','Mid','Far')])
            for level in levels:
                self.assertTrue({'Blades','Phoenix'}.intersection(level['slots']))
        self.assertIn('Flora32Builder.CityPalm(species)', code)
        self.assertIn('source.transform.localScale * BraxClaudeOsiedle.K', code)
        self.assertIn('ti.mipMapsPreserveCoverage = true;', code)

    def test_palm_distance_policy_also_covers_prefabs_with_lods(self):
        # Każdy prefab Flora32 ma trzy poziomy. Samo ich istnienie nie może
        # zablokować progów ulicy, jak w #130.
        foundation = (ED/'BraxChampionsFoundation.cs').read_text()
        branch = foundation.split('if(p.kind=="palm")', 1)[1].split('report.palms++', 1)[0]
        self.assertNotIn('GetComponent<LODGroup>', branch)
        self.assertRegex(branch, r'(?m)^\s*BraxMiastoAssety\.LodyPalmy\(o,\s*p.band=="street_grass"\);')
        flora = (ED/'Flora32Builder.cs').read_text()
        self.assertIn('WidokPalmy(plant, p.model)', flora)
        self.assertIn('WidokPalmy(roslina, p.model)', flora)
        for name in ('BraxChampionsG1Wnetrze', 'BraxChampionsAquaparkWellness'):
            code = (ED/(name+'.cs')).read_text().split('BraxChampionsPalmTrunk.Postaw(', 1)[1]
            self.assertIn('BraxMiastoAssety.LodyPalmy(o)', code.split('BraxChampionsPalmTrunk.OnSpot(', 1)[0])

    def test_same_plan_as_game(self):
        self.assertEqual(json.loads(CEL.read_text()), projekt())
        f = (ED / 'BraxChampionsFoundation.cs').read_text()
        self.assertIn('BraxChampionsPalmTrunk.DatePalm,BraxChampionsPalmTrunk.Areca', f)
        self.assertIn('palms[PalmIndex(p.band,p.variant)]', f)
        for band in ("promenade_bed", "beach_soil", "dining_bed", "quay_bed"):
            self.assertIn('band=="'+band+'"', f)
        self.assertNotIn('Source("Washingtonia")', (ED/'BraxChampionsPalmTrunk.cs').read_text())
        self.assertNotIn('Source("Cocos")', (ED/'BraxChampionsPalmTrunk.cs').read_text())


class Parkowanie(unittest.TestCase):
    @staticmethod
    def tor(x, z, kierunek, promien, cel, auto):
        # Środek pojazdu opisuje łuk 90 stopni, potem prostą do końca manewru.
        trasa = []
        for a in range(91):
            kat = math.radians(a)
            px = x + kierunek * promien * (math.sin(kat) - 1)
            pz = z + promien * (math.cos(kat) - 1)
            trasa.append(affinity.translate(affinity.rotate(auto,kierunek*(90-a)),px,pz))
        trasa.append(box(x+auto.bounds[0],cel+auto.bounds[1],x+auto.bounds[2],z-promien+auto.bounds[3]))
        return unary_union(trasa)

    def test_osiem_miejsc_pod_dachem(self):
        powierzchnia = powierzchnie()
        przejazd = unary_union([powierzchnia[k] for k in ('paving','drive','base','asphalt','paint')]).buffer(.001)
        auto = box(-1.10,-2.5,1.10,2.5)
        for nazwa,x,z in RS_DOMY:
            s = -1 if nazwa in ('Perla','Ravello') else 1
            for miejsce, obok in ((3.4,6.3),(6.3,3.4)):
                for kierunek,promien in ((1,6.2),(-1,9.2)):
                    ulica = (5 if z<0 else 35) - 1.5*kierunek
                    tor = self.tor(x+s*miejsce,ulica,kierunek,promien,z+5.8,auto)
                    self.assertTrue(przejazd.covers(tor),(nazwa,miejsce,kierunek))
                    self.assertTrue(tor.disjoint(affinity.translate(auto,x+s*obok,z+5.8)))

    def test_cztery_miejsca_dla_gosci(self):
        powierzchnia = powierzchnie()
        przejazd = unary_union([powierzchnia[k] for k in ('parking','asphalt','paint')]).buffer(.001)
        auto = box(-1.06,-2.46,1.06,2.46)
        for x,z in RS_ZATOKI:
            for miejsce,obok in ((1.55,4.65),(4.65,1.55)):
                tor = self.tor(x+miejsce,z+6.5,-1,5.8,z-2.8,auto)
                self.assertTrue(przejazd.covers(tor),(x,z,miejsce))
                self.assertTrue(tor.disjoint(affinity.translate(auto,x+obok,z-2.8)))
