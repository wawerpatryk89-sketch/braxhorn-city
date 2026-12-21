"""Dowody geometrii z Blendera i spójność ścieżek używanych podczas podziału świata."""
import hashlib
import json
from pathlib import Path
import re
import unittest
from montaz_wlasciciela import PACKAGES

U = Path(__file__).resolve().parent
CITY = U.parents[1] / 'unity-city'
ROOT = CITY / 'Assets'
ED = ROOT / 'Editor/Mistrzowie'
DATA = json.loads((U/'odbior/Dokumentacja/AquaWidok.json').read_text())
SCAN = (ED/'BraxChampionsSkan.cs').read_text()
SPLIT = (ED/'BraxChampionsPodzial.cs').read_text()


class Widok(unittest.TestCase):
    def test_every_separate_interior_uses_same_scan_before_move(self):
        names = re.findall(r'Wnetrze(?:Grup)?\("(Mistrzowie_\w+_Wnetrze)"', SPLIT)
        self.assertEqual(len(set(names)),17)
        for name in ('A1_Arena', 'T11_Kasyno', 'G1_Galeria', 'E1_Rozrywka', 'D2_Dworzec'):
            self.assertIn('Mistrzowie_'+name+'_Wnetrze',names)
        self.assertLess(SPLIT.index('kopia = SkanWnetrza('),SPLIT.index('SceneManager.MoveGameObjectToScene(w.gameObject, part)'))
        self.assertIn('brak geometrii podglądu, wnętrze pozostaje w budynku',SPLIT)
        self.assertIn('SkanSal(main, plan.scena',SPLIT)
        self.assertIn('strefa.skanMM = id;',SCAN)
        self.assertIn('Strefa(skanMM, w)',(ROOT/'Claude/Runtime/BraxWidocznoscWnetrza.cs').read_text())

    def test_scan_and_sign_materials(self):
        self.assertIn('&& !Znak(r)) continue;', SPLIT)
        self.assertIn('mesh.SetColors(C)', SPLIT)
        self.assertIn('normalne = l2w.inverse.transpose', SPLIT)
        self.assertIn('b.mat.renderQueue >= 3000 || Alfa(b.mat)', SCAN)
        self.assertNotIn('AddComponent<MeshCollider>', SCAN)
        shader=(ROOT/'Mistrzowie/BraxChampionsSkan.shader').read_text()
        self.assertIn('MM127Doba.cginc',shader)
        self.assertNotIn('tex2D(',shader)
        self.assertIn('Shader "Braxhorn/MM127/Skan"',shader)

    def test_coverage_against_original_geometry(self):
        s=DATA['sections']
        self.assertEqual(set(s), {'T'+str(i) for i in [1,2,3,4,*range(9,19)]}|{'H5','H6','H7','H8','Z'})
        self.assertEqual(DATA['doors'],8)
        self.assertEqual(DATA['groups'],75)
        self.assertEqual(sum(x['source'] for x in s.values()),4507105)
        self.assertLess(sum(x['scan'] for x in s.values()),.1*sum(x['source'] for x in s.values()))
        for key,item in s.items():
            self.assertEqual(len(item['views']),3)
            for full,shared,proxy in item['views']:
                self.assertGreater(full,0)
                self.assertLessEqual(shared,min(full,proxy))
                self.assertGreater(shared/(full+proxy-shared),.65,key)
                if key=='T1':
                    self.assertEqual(full,shared)
                    self.assertEqual(shared,proxy)
                if key.startswith('H') or key in ('T2','T3','T11'):
                    self.assertGreaterEqual(shared/full,.94,key)
                if key in ('T9','T10','T12','T13','T14'):
                    self.assertGreaterEqual(shared/full,.9,key)

    def test_aqua_archive_and_loader(self):
        name='braxhorn-mistrzowie-aquawidok-20261221'
        pack=CITY/'Prywatne'/name
        manifest=json.loads((pack/'manifest.json').read_text())
        self.assertEqual(PACKAGES[name],('Assets/Braxhorn/AquaWidok/',))
        path='Assets/Braxhorn/AquaWidok/Widok.bytes'
        self.assertEqual(manifest['files'],{path:DATA['scanSHA256']})
        self.assertIn(path,(ED/'BraxChampionsSkanAqua.cs').read_text())
        self.assertTrue((CITY/(path+'.meta')).exists())
        sha=hashlib.sha256()
        for part in manifest['parts']:
            data=(pack/part['name']).read_bytes()
            self.assertEqual(part['sha256'],hashlib.sha256(data).hexdigest())
            sha.update(data)
        self.assertEqual(sha.hexdigest(),manifest['cmsSha256'])

    def test_meta(self):
        guids=set()
        for f in (ED/'BraxChampionsSkan.cs',ED/'BraxChampionsSkanAqua.cs',
                  ROOT/'Mistrzowie/BraxChampionsSkan.shader',ROOT/'Mistrzowie/BraxChampionsWidokStref.cs'):
            guids.add(re.search('guid: ([0-9a-f]{32})',Path(str(f)+'.meta').read_text())[1])
        self.assertEqual(len(guids),4)
