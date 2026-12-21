"""Spójność toru słońca, horyzontu, oświetlenia i zestawu DJ-a w MM127."""
import json
import math
from pathlib import Path
import re
import unittest

A = Path(__file__).resolve().parents[2] / 'unity-city/Assets'
R = A/'Mistrzowie'
E = A/'Editor/Mistrzowie'
B = A/'Braxhorn/PlazaV3'
clock = (R/'BraxChampionsNiebo.cs').read_text(encoding='utf-8')
sky = (R/'ChampionsNieboPanorama.shader').read_text(encoding='utf-8')
build = (E/'BraxChampionsPanorama.cs').read_text(encoding='utf-8')
plaza = (B/'Unity/BraxPlaza.cs').read_text(encoding='utf-8')
mount = (E/'BraxPromenadaPlazaV3.cs').read_text(encoding='utf-8')


def value(name, text=clock):
    return float(re.search(r'\b'+name+r'\s*=\s*([0-9.]+)f', text)[1])


day, night = value('DlugoscDnia'), value('DlugoscNocy')
alt, az = [math.radians(value(s)) for s in ['Wysokosc', 'Azymut']]
edge = math.radians(1.35*value('SloRozmiar', build))
limit = math.asin(math.sin(edge)/math.sin(alt))


def sun(t):
    angle = (math.pi+2*limit)*t/day-limit
    if t>day:
        u = (t-day)/night
        angle += (2*math.pi-(math.pi+2*limit)*(day+night)/day)*u*u*(3-2*u)
    side = math.cos(alt)*math.sin(angle)
    return (-math.sin(az)*math.cos(angle)-math.cos(az)*side, math.sin(alt)*math.sin(angle),
            -math.cos(az)*math.cos(angle)+math.sin(az)*side)


class Doba(unittest.TestCase):
    def test_caly_cykl_i_granica_nocy(self):
        self.assertEqual((day,night),(3600,1200))
        for line in ('Dzien = t < DlugoscDnia;', 'Mathf.Sin(rozmiar * 1.35f', 'u * u * (3f - 2f * u)',
                     'Vector3.Cross(zachod, Vector3.up)', 'Dzien ? 0f : 1f - Gladko',
                     'BraxChampionsLatarnie.Ciemnosc = Dzien ? 0f : 1f;'):
            self.assertIn(line,clock)
        self.assertAlmostEqual(sun(day)[1], -math.sin(edge), places=7)
        self.assertAlmostEqual(sun(day/2)[1], math.sin(alt), places=7)
        for t in range(4800):
            p = sun(t+.5)
            self.assertAlmostEqual(math.hypot(*p),1)
            self.assertEqual(p[1]>-math.sin(edge),t<3600)
            self.assertLess(math.dist(sun(t),sun(t+1)),.0036)
        self.assertLess(math.dist(sun(0),sun(day+night)),1e-6)
        for t in (day,day+night):
            self.assertAlmostEqual(math.dist(sun(t),sun(t-.01)),
                                   math.dist(sun(t%(day+night)),sun(t%(day+night)+.01)),places=8)

    def test_zachod_na_wodzie(self):
        # Azymut od +Z, wycinek gór pochodzi z generatora panoramy.
        gen = Path(__file__).with_name('panorama_miasta.py').read_text(encoding='utf-8')
        m = re.search(r'AZ0, SZER = ([0-9.]+), ([0-9.]+)',gen)
        a,b = map(float,m.groups())
        for t in range(3300,3601):
            x,y,z = sun(t)
            self.assertLess(x,0)
            self.assertLess(z,0)
            self.assertLess(y,sun(t-1)[1])
            self.assertTrue((a+b)%360+3 < math.degrees(math.atan2(x,z))%360 < a-3)
        self.assertIn('tarcza * widok',sky)
        self.assertIn('smoothstep(0.0,.00022,ray.y)',sky)
        self.assertEqual(sky.count('half tarcza ='),1)
        self.assertNotIn('new GameObject',clock)

    def test_chmury_cienie_odbicia(self):
        self.assertAlmostEqual(360/value('Chmury',build)/60,120)
        self.assertIn('swiatlo = RenderSettings.sun;',clock)
        self.assertIn('Quaternion.LookRotation(-kierunek',clock)
        self.assertIn('cs = dot(ray, _MM127Slonce.xyz)',sky)
        self.assertIn('i.kierunek',sky)
        self.assertIn('RotateAroundYInDegrees(v.vertex.xyz, -_MM127Faza)',sky)
        for path in [R/'BraxChampionsPBR.shader',R/'ChampionsMorze.shader']:
            text = path.read_text(encoding='utf-8')
            self.assertIn('_SkyRotation - _MM127Faza',text)
            self.assertIn('_MM127Slonce.xyz',text)
            self.assertIn('MM127Odbicie(',text)
            self.assertIn('#include "MM127Doba.cginc"',text)
        self.assertIn('_MM127Foto.xyz',(R/'MM127Doba.cginc').read_text(encoding='utf-8'))
        self.assertIn('ambient *= _MM127Doba.y',(E/'BraxChampionsHorizon.shader').read_text(encoding='utf-8'))

    def test_pauza_i_powrot(self):
        self.assertLess(clock.index('gracz.Wstrzymany'),clock.index('czas = (czas + Time.deltaTime) % Cykl;'))
        self.assertIn('PlayerPrefs.GetFloat(Klucz',clock)
        self.assertIn('PlayerPrefs.SetFloat(Klucz',clock)
        self.assertIn('Shader.SetGlobalVector(Slonce, Vector4.zero)',clock)
        self.assertIn('BraxChampionsLatarnie.Ciemnosc = -1f;',clock)

    def test_sunset_istniejacy_utwor_i_glosniki(self):
        plan = json.loads((B/'Rozstawienie/Miasto.json').read_text(encoding='utf-8'))
        self.assertEqual([i['id'] for i in plan['instances'] if i['model']=='Sunset'],['Sunset622'])
        stage = json.loads((B/'Dane/Sunset.json').read_text(encoding='utf-8'))
        self.assertEqual(len(stage['motions']),6)
        self.assertIn('BraxZalogaMM127.Podlacz(t,"Leon")',mount)
        self.assertIn('unit.dziennySet=true;unit.startMusic=false;',mount)
        self.assertIn('dj.maxDistance=60*K',mount)
        self.assertIn('dj.loop=true;dj.priority=36',mount)
        self.assertIn('AssetDatabase.LoadAssetAtPath<AudioClip>(BraxChampionsPuls.MuzykaPlik)',mount)
        source = (E/'BraxChampionsPuls.cs').read_text(encoding='utf-8')
        name = re.search(r'const string MuzykaPlik = "([^"]+)";',source)[1]
        with (A.parent/name).open('rb') as stream:
            self.assertEqual(stream.read(4),b'OggS')
            self.assertIn(b'vorbis',stream.read(96))

    def test_odtwarzanie_za_dnia_i_ponowienie(self):
        self.assertIn('Gladko(0f, 5f, Mathf.Min(t, DlugoscDnia - t))',clock)
        update = plaza[plaza.index('void Update()'):]
        self.assertLess(update.index('GrajSunset();'),update.index('if(!Ready)return;'))
        dj = plaza[plaza.index('void GrajSunset()'):plaza.index('static void Animate(')]
        self.assertIn('!BraxChampionsNiebo.Dzien',dj)
        self.assertLess(dj.index('!BraxChampionsNiebo.Dzien'),dj.index('music.Play();'))
        self.assertIn('Playing=music.isPlaying;',dj)
        self.assertIn('Time.unscaledTime+1.5f',dj)
        for line in ('music.Pause()', 'music.UnPause()', 'p.DzwiekMMA', 'AudioDataLoadState.Loading',
                     'music.maxDistance', 'clip.LoadAudioData()', 'BraxChampionsNiebo.GlosnoscDJ'):
            self.assertIn(line,dj)
        self.assertNotIn('Playing=enabled;',plaza)


if __name__ == '__main__':
    unittest.main()
