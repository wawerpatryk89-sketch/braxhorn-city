"""Kontrola klipów R03, połączenia pary i toru od strony plaży. Nie wymaga Edytora Unity."""
import json
import math
from pathlib import Path
import re
import unittest

PROJEKT = Path(__file__).resolve().parents[2] / 'unity-city'
BAZA = PROJEKT / 'Assets/Braxhorn/Ratownictwo'
MONTAZ = (PROJEKT / 'Assets/Editor/Mistrzowie/BraxPromenadaRatownictwo.cs').read_text(encoding='utf-8')
AKCJA = (BAZA / 'BraxAkcjaWodna.cs').read_text(encoding='utf-8')


class Ratownictwo(unittest.TestCase):
    def test_oryginalne_klipy_i_modele(self):
        modele = {}
        pliki = json.loads((PROJEKT / 'Prywatne/braxhorn-mistrzowie-ratownictwo-1712/manifest.json').read_text())['files']
        for nazwa in ['R03', 'Plazowicz', 'Pas']:
            self.assertIn('Assets/Braxhorn/Ratownictwo/' + nazwa + '.glb', pliki)
            if nazwa != 'Pas':
                dane = json.loads((BAZA / (nazwa + '_klipy.json')).read_text())
                modele[nazwa] = {k['name']: k['seconds'] for k in dane['clips']}
        klipy = re.findall(r'Clip\("(R03|Plazowicz)","(\w+)"\)', MONTAZ)
        self.assertGreaterEqual(len(set(klipy)), 16)
        for m, k in klipy:
            self.assertGreater(modele[m][k], 0)
        for ratownik, ofiara, czas in [('Woda_Przejecie', 'Przyjecie_Pasa', 3),
                                       ('Woda_Hol_Grzbiet', 'Hol_Na_Plecach', 2)]:
            self.assertEqual((modele['R03'][ratownik], modele['Plazowicz'][ofiara]), (czas, czas))
        for glos in ['R03', 'R03_2', 'Plazowicz']:
            self.assertIn('Assets/Braxhorn/Ratownictwo/Mowa/' + glos + '.wav', pliki)
            self.assertTrue(json.loads((BAZA / 'Mowa' / (glos + '.json')).read_text())['cues'])

    def test_pas_zgadza_sie_z_oryginalem(self):
        tor = json.loads((BAZA / 'Pas.json').read_text())
        kod = (BAZA / 'BraxTor.cs').read_text()
        pozycje = [tuple(float(v.strip().rstrip('f')) for v in p.split(','))
                   for p in re.findall(r'new Vector3\(([^)]+)\)', kod)]
        self.assertEqual((len(tor), len(pozycje)), (121, 121))
        for i, probka in enumerate(tor):
            self.assertAlmostEqual(probka['t'], i / 24 - 3, places=5)
            x, z, y = probka['pos']
            self.assertLess(math.dist((x, y, z), pozycje[i]), 1e-6)
        self.assertLess(math.dist(pozycje[72], pozycje[120]), 1e-6)

    def test_pelny_hol_i_suchy_brzeg(self):
        x = 331 - float(re.search(r'TowerX-([.\d]+)f', MONTAZ)[1])
        z = -231 + 5 * math.sin(x * .013 + .4) + 2.4 * math.sin(x * .034 + 1.1)
        cykle = int(re.search(r'const int cykle=(\d+)', MONTAZ)[1])
        v = float(re.search(r'const float predkosc=([.\d]+)f', MONTAZ)[1])
        self.assertIn('z-2f-cykle*2f*predkosc', MONTAZ)
        alarm = z - 2 - cykle * 2 * v
        self.assertGreater(alarm, z - 30)  # przed liną kąpieliska
        self.assertAlmostEqual(alarm + cykle * 2 * v, z - 2)
        cel = z + float(re.search(r'SandY\(x,z\+([.\d]+)f\)', MONTAZ)[1])
        for p in [cel - 1, cel, cel + 1]:  # obie strony sylwetki na piasku
            t = (-161 - p) / (-161 - z)
            y = .16 - 2.26*t**1.32 + .034*math.sin(x*.045)*math.sin(p*.082)*math.sin(math.pi*t)
            self.assertGreater(y, -2)

    def test_jeden_ratownik_i_jeden_zegar(self):
        self.assertIn('para.ratownik=patrol.actor', MONTAZ)
        self.assertIn('if(j==0)', MONTAZ)
        self.assertLess(AKCJA.index('patrol.enabled=false'), AKCJA.index('R.SetParent(transform,true)'))
        self.assertLess(AKCJA.index('R.SetParent(patrol.transform,false)'), AKCJA.index('patrol.enabled=true'))
        self.assertIn('para.Probkuj(czas)', AKCJA)
        self.assertIn('para.Probkuj(CzasEtapu())', AKCJA)
        self.assertNotIn('para.StartAkcji()', AKCJA)


if __name__ == '__main__':
    unittest.main()
