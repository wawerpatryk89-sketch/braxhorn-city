"""Sprawdzenia zawartości APK, paczek, geometrii postoju i pętli patrolu."""
import hashlib
import io
import json
import math
import re
import unittest
import warnings
import zipfile
from pathlib import Path

import kontrola_play_apk as play

ROOT = Path(__file__).resolve().parents[2]
UNITY = ROOT / 'unity-city'
ED = UNITY / 'Assets/Editor/Mistrzowie'
RT = UNITY / 'Assets/Mistrzowie'
PACK = UNITY / 'Prywatne/braxhorn-sklep-salon-auta-05'


class Konsola(unittest.TestCase):
    def archiwum(self, wpisy):
        buf = io.BytesIO()
        with warnings.catch_warnings(), zipfile.ZipFile(buf, 'w') as z:
            warnings.simplefilter('ignore', UserWarning)
            for nazwa, dane in wpisy:
                z.writestr(play.KATALOG + nazwa, dane)
        return buf

    def test_poprawny_plik(self):
        play.sprawdz(self.archiwum([('test', b'ok')]), {'test': hashlib.sha256(b'ok').hexdigest()})

    def test_uszkodzenie_duplikat_brak(self):
        for pliki in [[], [('test', b'')], [('test', b'ok')] * 2, [('Test', b'ok')]]:
            with self.subTest(pliki=pliki), self.assertRaises(ValueError):
                play.sprawdz(self.archiwum(pliki), {'test': hashlib.sha256(b'ok').hexdigest()})

    def test_podpisy_paczek(self):
        manifest = UNITY / 'Prywatne/braxhorn-mistrzowie-konsola-20261210/manifest.json'
        m = json.loads(manifest.read_text())['files']
        dane = (UNITY / 'Assets/StreamingAssets/Mistrzowie/Konsola/publiczne.dat').read_bytes()
        self.assertEqual(play.PLIKI, {'publiczne.dat': hashlib.sha256(dane).hexdigest(),
                                      'start.mp4': m['Konsola/start.mp4'], 'wlasciciel.dat': m['Konsola/wlasciciel.dat']})
        wf = (ROOT / '.github/workflows/mistrzowie-apk.yml').read_text().splitlines()
        etapy = [i for i, l in enumerate(wf) if 'apk_delivery.py stage' in l]
        self.assertEqual(len(etapy), 3)
        for i in etapy:
            self.assertIn('kontrola_play_apk.py build/Android/braxhorn-mistrzowie.apk', wf[i-1])


class Salon(unittest.TestCase):
    def test_katalog_i_odbior(self):
        src = (ED / 'BraxChampionsSalonAuto.cs').read_text()
        ids = re.findall(r'new Auto \{ plik = "([^"]+)"', src)
        # The special S9 has its own stand. Only catalogue models get a delivery bay.
        self.assertEqual(set(ids), {
            'E7', 'roadster_bx10009', 's2_spider_bx10008', 'graphite_bx10014',
            'metalik_bx10010', 'GT4', 'hypergt_bx10018', 'grancoupe_bx10019',
            'vanta_bx10020', 'r9_bx10021', 'v77_bx10023', 'k88_bx10024',
            'b69_bx10022', 's62_bx10025', 'gt_bx10026'})
        self.assertTrue({'S9', 'Imperial'}.isdisjoint(ids))
        self.assertEqual(len(set(ids)), len(ids))
        self.assertEqual(set(ids[-5:]), {'v77_bx10023', 'k88_bx10024', 'b69_bx10022', 's62_bx10025', 'gt_bx10026'})
        for auto in ids:
            self.assertRegex(src, 'case "' + auto + '": return [1-9][0-9]*;')
        def w(k):
            return float(re.search(r'\b'+k+r' = ([\d.]+)f', src)[1])
        self.assertIn('Z0 + 1.5f + (i + 1.5f) * BayW', src)
        self.assertIn('Z0+1.5f+(n+1)*BayW>Z1-6f', src)
        # Bay 1 is reserved for the auction. Catalogue entries occupy bays 2..16.
        start, end, width = w('Z0') + 1.5, w('Z1') - 6, w('BayW')
        centers = [start + (i + 1.5) * width for i in range(len(ids))]
        self.assertAlmostEqual(centers[0] - width/2, start + width)
        self.assertLessEqual(centers[-1] + width/2, end)
        self.assertEqual(math.floor((end-start)/width), len(ids)+1)
        for a, b in zip(centers, centers[1:]):
            self.assertAlmostEqual(b-a, width)

    def test_odstepy_na_pietrze(self):
        src = (ED / 'BraxChampionsSalonAuto.cs').read_text()
        auta = re.findall(r'dlugosc = ([\d.]+)f, x = ([\d.]+)f, z = ([\d.]+)f, yaw = (-?[\d.]+)f, pietro = true', src)
        self.assertEqual(len(auta), 7)
        self.assertIn('if (px == S9X && pz == S9Z) continue;', src)
        # Include the eighth, rotating exhibit with the outer radius of its stage.
        special = (ED / 'BraxPrestigeMontaz.cs').read_text()
        sx, sz = map(float, re.search(r'S9X=([\d.]+)f,S9Z=([\d.]+)f', special).groups())
        radius = float(re.search(r'Cylinder\(marmurCzarny,basePoint,([\d.]+)f', special)[1])
        self.assertEqual((sx, sz, radius), (1058.6, 282, 3.08))
        obrysy = [(sx, sz, radius, radius)]
        for row in auta:
            dl, x, z, kat = map(float, row)
            si, co = abs(math.sin(math.radians(kat))), abs(math.cos(math.radians(kat)))
            a, b = (1.17*co + (dl/2+.27)*si), (1.17*si + (dl/2+.27)*co)
            self.assertTrue(1040.35 < x-a and x+a < 1074.72 and 262.35 < z-b and z+b < 301.65)
            for px, pz, ha, hb in obrysy:
                self.assertTrue(abs(px-x) > a+ha or abs(pz-z) > b+hb, (px, pz, x, z))
            for px in [1052.4, 1064.8]:
                for pz in [275.333, 288.667]:
                    self.assertTrue(abs(px-x) > a+.35 or abs(pz-z) > b+.35, (px, pz, x, z))
            obrysy.append((x, z, a, b))

    def test_paczka(self):
        m = json.loads((PACK / 'manifest.json').read_text())
        h = hashlib.sha256()
        for p in m['parts']:
            data = (PACK / p['name']).read_bytes()
            self.assertEqual(hashlib.sha256(data).hexdigest(), p['sha256'])
            self.assertEqual(len(data), p['bytes'])
            h.update(data)
        self.assertEqual(h.hexdigest(), m['cmsSha256'])
        pliki = [Path(x).name for x in m['files']]
        self.assertEqual(sum(x.endswith('.bytes') for x in pliki), 7)
        self.assertEqual(set(x for x in pliki if x.endswith('Motion.bytes')), {'k88_bx10024Motion.bytes', 'v77_bx10023Motion.bytes'})
        self.assertEqual(sum(x.endswith('.png') for x in pliki), 55)


class Sluzby(unittest.TestCase):
    def test_petla_i_postoj(self):
        patrol = (RT / 'BraxPatrolMiasta.cs').read_text()
        x0, x1, z0, z1, r = (float(re.search(r'\b'+k+r' = ([\d.]+)f', patrol)[1]) for k in ('X0', 'X1', 'Z0', 'Z1', 'R'))
        trasa = [(x0,z1),(x1,z1),(x1,z0),(x0,z0)]
        self.assertEqual(trasa, [(405,930),(1125,930),(1125,335),(405,335)])
        starty, konce = [], []
        for (x,z),(u,v) in zip(trasa, trasa[1:]+trasa[:1]):
            d = math.hypot(x-u,z-v)
            self.assertGreater(d, 2*r)
            dx, dz = (u-x)/d, (v-z)/d
            starty.append((x+r*dx, z+r*dz))
            konce.append((u+r*dz, v-r*dx))
        self.assertEqual(konce, starty[1:]+starty[:1])
        src = (ED / 'BraxChampionsPojazdyMiasta.cs').read_text()
        self.assertIn('x = 1019.6f, z = 930f, yaw = 90f', src)
        self.assertEqual(src.count('plik = "ambulans_bx10004"'), 2)
        for szer in [2.11, 2.54, 2.50]:
            self.assertGreater(z1 - 2.11/2 - (925+.3+szer), .8)
