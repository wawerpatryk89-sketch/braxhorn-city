"""Północ przy Z935. Kontrola źródeł, siatek GLB i geometrii planu bez importu w Unity."""
from pathlib import Path
from collections import Counter
import json
import math
import re
import struct
import unittest

A = Path(__file__).resolve().parents[2] / "unity-city" / "Assets"
E = A / 'Editor' / 'Mistrzowie'
P = (E/'BraxChampionsPolnocPremium.cs').read_text(encoding='utf8')
D = (A/'Mistrzowie/BraxWillaPolnoc.cs').read_text(encoding='utf8')
O = (E.parent/'Claude/BraxClaudeOsiedle.cs').read_text(encoding='utf8')
Z = (E/'BraxChampionsZOsiedla.cs').read_text(encoding='utf8')
V = (A/'Mistrzowie/BraxChampionsPoolSwimVolume.cs').read_text(encoding='utf8')
B = (E/'BraxChampionsBasenyOsiedla.cs').read_text(encoding='utf8')
X = A / 'Source/Mistrzowie/Polnoc'
profile = re.findall(r'new StylP\("([^"]+)",\s*([\d,]+) SalonP\.(\w+),\s*WnekaP\.(\w+),\s*StolP\.(\w+),\s*TarasP\.(\w+),\s*LampaP\.(\w+)',P)
pools = [(s,float(a),float(b)) for s,a,b in re.findall(r'\(FormaP\.(\w+), ([\d.]+)f, ([\d.]+)f\)',P)]


class Polnoc(unittest.TestCase):
    def test_rozne_wnetrza(self):
        self.assertEqual(len(profile), 13)
        self.assertEqual(len({p[0] for p in profile}), 13)
        self.assertEqual(len({p[2:6] for p in profile}), 13)
        self.assertEqual(len({p[1] for p in profile}), 13)
        self.assertEqual(len({p[2] for p in profile}), 5)
        self.assertEqual(len({p[4] for p in profile}), 5)

    def test_glb(self):
        self.assertEqual({p.stem for p in X.glob('*.glb')}, {p[4] for p in profile} | {'Monika_12_roz'})
        for p in X.glob('*.glb'):
            data = p.read_bytes()
            self.assertEqual(struct.unpack_from('<4sII',data), (b'glTF',2,len(data)))
            size, kind = struct.unpack_from('<I4s',data,12)
            self.assertEqual(kind,b'JSON')
            doc = json.loads(data[20:20+size])
            self.assertTrue(doc['scenes'][doc.get('scene',0)]['nodes'])
            self.assertTrue(doc['meshes'])
            self.assertTrue(all('uri' not in n for n in doc['buffers']+doc.get('images',[])))
            self.assertTrue(all('POSITION' in x['attributes'] and 'NORMAL' in x['attributes'] for mesh in doc['meshes'] for x in mesh['primitives']))
            self.assertRegex(Path(str(p)+'.meta').read_text(),r'guid: [0-9a-f]{32}')

    def test_rozklad_basenow(self):
        self.assertEqual(Counter(f for f,_,_ in pools),{'Kolo':4,'Prostokat':5,'Kwadrat':4})
        self.assertTrue(all(a[0]!=b[0] for a,b in zip(pools,pools[1:])))
        for i,(s,a,b) in enumerate(pools,1):
            self.assertEqual(a==b,s!='Prostokat')
            self.assertGreater(b-.7,2.6)
            self.assertLess(23.2+b+4.4,43-3.2-1.5*2.13*(2.33/1.8)-.3)
            self.assertEqual(a>11,i in (10,13))

    def test_woda_kolo(self):
        self.assertIn('if (kolo) OkragPolnoc',B)
        self.assertIn('sw.promienNiecki = kolo',B)
        self.assertEqual(V.count('if (!PrzyWodzie(other)) return;'),2)
        self.assertIn('if (!z.WObrysie(p)) continue;', (A/'Mistrzowie/BraxChampionsPodWoda.cs').read_text(encoding='utf8'))
        for s,a,_ in pools:
            if s!='Kolo':
                continue
            r = a/2
            self.assertLess(r*(1-math.cos(math.pi/48)),.01)
            self.assertLess(r*(1/math.cos(math.pi/16)-1),.07)
            self.assertGreater((r-.35)*math.sqrt(2),r)
            self.assertLess(r-1.1,r-.35)

    def test_blokada(self):
        self.assertIn('void Awake() => UstawStan(true, false);',D)
        self.assertIn('MaDostep = !oferta && dostep && Komplet;',D)
        self.assertNotIn('SetActive(!MaDostep)',D)
        self.assertEqual(re.findall(r'Skrzydlo\((\d), Pw',O),['0','1','2'])
        self.assertIn('BraxInterakcje.Dodaj(this)',D)
        public = re.sub(r'#if UNITY_EDITOR \|\| BRAX_WAWER_WIZYTA.*?#endif','',D,flags=re.S)
        self.assertNotIn('Ogladanie = MaDostep = true',public)
        self.assertIn('if (i < 0) return false;',public)
        self.assertIn('d.Ustaw(0f)',public)

    def test_telewizory(self):
        self.assertIn('BraxKatalog.Tv(ctxTV',Z)
        self.assertIn('willa.cale',Z)
        self.assertIn('SalonP.Kino ? 75 : styl.salon == SalonP.Czytelnia ? 55 : 65',O)
        self.assertIn('telewizory.Length != 1',P)
        self.assertEqual(Counter(75 if p[2]=='Kino' else 55 if p[2]=='Czytelnia' else 65 for p in profile),{55:3,65:8,75:2})

    def test_stoly_i_roze(self):
        self.assertIn('diningTable = polnoc ? null',Z)
        self.assertIn('ModelWilli(styl.stol.ToString()', O)
        self.assertEqual(O.count('ModelWilli("Monika_12_roz"'),1)
        self.assertIn('LoveCard(',O.split('ModelWilli("Monika_12_roz"')[1][:230])

    def test_bez_silowni(self):
        self.assertNotIn('BraxWorek',P+D)
        self.assertNotIn('BraxCwiczenie',P+D)
        s = O.split('// Miejsce pod oknem.')[1].split('// SIŁOWNIA DOMOWA:')[0]
        self.assertIn('MebelP(offDesk',s)
        self.assertIn('MebelP(lounge',s)
        self.assertIn('MebelP(offSofa',s)
        self.assertRegex(s,r'else\s*\{\s*$')
        self.assertNotIn('guma hantli',s)
