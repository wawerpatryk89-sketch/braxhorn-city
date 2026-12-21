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

    def test_dyzur_na_wiezy_i_obsada(self):
        stanowisko = (BAZA / 'BraxStanowisko.cs').read_text()
        self.assertIn('station.Montuj();', MONTAZ)
        self.assertIn('Quaternion.Euler(0,180,0)', stanowisko)
        self.assertIn('radio.SampleAnimation(osoba.gameObject', stanowisko)
        for model, oczekiwane in {
            'Ratownik': {'Wieza_Obserwacja', 'Wieza_Radio'},
            'Ratowniczka': {'Baza_Dyzur', 'Radio_Meldunek'},
            'R03': {'Patrol_Marsz', 'Bieg_Z_Boja'}, 'R04': {'Patrol_Marsz', 'Radio_Meldunek'},
            'R05': {'Baza_Dyzur', 'Radio_Meldunek'}, 'R06': {'Baza_Dyzur', 'Radio_Meldunek'}
        }.items():
            dane = json.loads((BAZA / (model + '_klipy.json')).read_text())
            self.assertLessEqual(oczekiwane, {k['name'] for k in dane['clips'] if k['seconds'] > 0})
        y = [float(re.search(r'Ustaw\('+n+r',1.645f,([.\d]+)f,-1.518f', stanowisko)[1])
             for n in ['fotel', 'osoba']]
        self.assertAlmostEqual(y[1]-y[0], .244)
        build = (PROJEKT / 'Assets/Editor/Mistrzowie/BraxChampionsBuild.cs').read_text()
        self.assertEqual(build.count('BraxPromenadaMontaz.SprawdzRatownikow(scene);'), 2)

    def test_stanowiska_poza_scianami_i_drzwiami(self):
        dane = json.loads((BAZA / 'Stanowiska.json').read_text())
        def punkt(wzor):
            return [float(s.strip().rstrip('f')) for s in re.search(wzor+r'new Vector3\(([^)]+)\)', MONTAZ)[1].split(',')]
        bx, by, bz = punkt(r'var dyzur=Site\(city,"[^"]+",')
        for nr in ['02', '05', '06']:
            px, py, pz = punkt(r'var r'+nr+r'=Person\(city,"R'+nr+r'","\w+",')
            x, y, z = px-bx, py-by, pz-bz
            self.assertAlmostEqual(y, .18)
            if nr == '02':
                self.assertLess(math.dist((x, z), (-.10, -.14)), .01)
            for b in dane['boxes']:
                a, h, c = b['center']
                w, wys, d = b['size']
                if h+wys/2 > y+.01 and h-wys/2 < y+1.92:
                    self.assertGreater(max(abs(x-a)-w/2, abs(z-c)-d/2), .35, (nr, b['name']))
            for b in dane['doors']:
                for i in range(21):
                    a, h, c = (k+(v-k)*i/20 for k, v in zip(b['closed'], b['open']))
                    self.assertGreater(max(abs(x-a)-b['box'][0]/2, abs(z-c)-b['box'][2]/2), .35)

    def test_kierunek_przed_krokiem_i_po_akcji(self):
        ruch = (PROJEKT / 'Assets/Mistrzowie/BraxPromenadaRatownicy.cs').read_text()
        self.assertIn('patrol.UstawPatrol();', MONTAZ)
        self.assertIn('actor.localRotation=Quaternion.identity;', ruch)
        self.assertIn('Quaternion.LookRotation(d)', ruch)
        self.assertLess(ruch.index('Quaternion.Angle(target,transform.rotation)>.5f)return;'),
                        ruch.index('Vector3.MoveTowards(before,route[next]'))
        self.assertIn('R.localRotation=Kierunek(start-Ocena);', AKCJA)
        self.assertIn('patrol.transform.rotation=transform.rotation*Kierunek(start-Ocena);', AKCJA)
        self.assertIn('p.actor.forward', MONTAZ)
        self.assertIn('BraxChampionsBeachFurnishings.SandY(x,z)', MONTAZ)

    def test_lacznosc_i_synchronizacja_ust(self):
        radio = (BAZA / 'BraxRadioRatownikow.cs').read_text()
        pliki = json.loads((PROJEKT / 'Prywatne/braxhorn-mistrzowie-ratownictwo-1712/manifest.json').read_text())['files']
        for model in ['Ratownik_2', 'Ratowniczka', 'Ratowniczka_2', 'R03', 'R03_2', 'R04', 'R05', 'R06', 'Plazowicz']:
            self.assertIn('Assets/Braxhorn/Ratownictwo/Mowa/'+model+'.wav', pliki)
            dane = json.loads((BAZA / 'Mowa' / (model+'.json')).read_text())
            self.assertTrue(dane['cues'])
            for cue in dane['cues']:
                self.assertTrue(0 <= cue['t'] <= cue['end'] <= dane['length']+.01)
        for fragment in ['Nadaj(baza,patrol,Meldunek.Patrol)', 'Nadaj(patrol,baza)',
                         'Nadaj(zespolA,zespolB,Meldunek.Brzeg)', 'Nadaj(zespolB,zespolA)',
                         'Nadaj(wieza,baza,Meldunek.Cisza,alarm,ustaAlarm)',
                         'Nadaj(baza,wieza,Meldunek.Cisza,przyjecie,ustaPrzyjecie)']:
            self.assertIn(fragment, radio)
        self.assertIn('!akcja.TrwaAkcja', radio)
        self.assertIn('radio.Wezwanie(pomocy.kwestia.length)', AKCJA)
        self.assertIn('radio.Wyjazd(alarm.length)', AKCJA)
        self.assertIn('DefaultExecutionOrder(100)', (BAZA / 'BraxMowa.cs').read_text())


if __name__ == '__main__':
    unittest.main()
