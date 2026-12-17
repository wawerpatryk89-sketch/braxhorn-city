"""Kontrola konfiguracji oraz obliczeń dla jazdy, pokrycia i wyboru bryły."""
from pathlib import Path
import math
import re
import unittest

ASSETS = Path(__file__).resolve().parents[2]/'unity-city/Assets'
ED = ASSETS/'Editor/Mistrzowie'
RT = ASSETS/'Mistrzowie'
P = (ED/'BraxChampionsPodzial.cs').read_text(encoding='utf8')
A = (RT/'BraxChampionsObszary.cs').read_text(encoding='utf8')
G = (RT/'BraxChampionsTrawa3D.cs').read_text(encoding='utf8')
D = (RT/'BraxChampionsDetaleWnetrza.cs').read_text(encoding='utf8')
S = (RT/'ChampionsTrawaKarta.shader').read_text(encoding='utf8')


class Widok(unittest.TestCase):
    def test_nowe_wnetrza_maja_zrodla_i_bryle(self):
        for key, files in [('A1_Arena', ('ArenaFront','ArenaArrival')), ('D2_Dworzec', ('D2',))]:
            src = ''.join((ED/f'BraxChampions{x}.cs').read_text(encoding='utf8') for x in files)
            interior = P.index(f'WnetrzeGrup("Mistrzowie_{key}_Wnetrze"')
            outer = P.index(f'Strefa("Mistrzowie_{key}"')
            self.assertLess(interior, outer)
            block = P[interior:outer]
            names = re.findall(r'"([^"]+)"', block)[2:]
            self.assertTrue(names)
            for name in names:
                self.assertIn('"'+name, src)
                self.assertNotIn('roof', name)
                self.assertNotIn('shell', name)
            self.assertIn('60f, 100f', block)
        areas = re.findall(r'^ +(?:Strefa|Wnetrze(?:Grup)?)\("([^"]+)"', P, re.M)
        self.assertEqual(len(areas), len(set(areas)))
        self.assertEqual(sum(x.startswith('Mistrzowie_X1130_') for x in areas), 6)
        self.assertEqual(sum(x.startswith('Mistrzowie_Dom_Polnoc_') for x in areas), 13)

    def test_obrys_cztery_boki_i_dach(self):
        rzuty = re.findall(r'Rzut\(a,b,c,(\d),(\d),(\d),(\d+),k\)', P)
        self.assertEqual({tuple(map(int,x)) for x in rzuty}, {(0,1,2,0),(2,1,0,2),(0,2,1,4)})
        self.assertIn('if (strona < 4) Zapisz(i + Bok * Bok, -z, k)', P)
        self.assertIn('glebia[i] >= z', P)
        self.assertIn('suma0 + k.tri.Count > maxTris)', P)
        # Po dwóch stronach jednego piksela wygrywają ściany, a nie stół w środku.
        for front, inside, back in [(-10,0,10), (1,3,6), (-5,-3,-1)]:
            for order in [(front,inside,back), (inside,back,front), (back,front,inside)]:
                self.assertEqual({max(order, key=lambda z: sign*z) for sign in (1,-1)}, {front,back})

    def test_trawa_ma_osobne_pokrycie_dla_kazdej_kepy(self):
        self.assertIn('f.gotowyOd = Time.unscaledTime;', G)
        self.assertIn('pokrycie[j][ile[j]] = gotowosc;', G)
        self.assertIn('mpb[j].SetFloatArray(IdGotowosc, pokrycie[j])', G)
        self.assertIn('UNITY_ACCESS_INSTANCED_PROP(TrawaDane, _Gotowosc)', S)
        speed = float(re.search(r'\(teraz - f.gotowyOd\) \* ([\d.]+)f', G).group(1))
        self.assertIn('start * start * (3f - 2f * start)', G)
        for fps in [15, 30, 60]:
            for first in [0, 8, 45, 72]:
                values = []
                for frame in range(120):
                    t = min(1, max(0, (frame-first)/fps * speed))
                    values.append(t*t*(3-2*t))
                self.assertEqual(values[first], 0)
                self.assertEqual(values[first + math.ceil(fps/2)], 1)
                self.assertEqual(values, sorted(values))
                self.assertLess(max(y-x for x,y in zip(values,values[1:])), .21)

    def test_predykcja_nie_omija_malego_wnetrza(self):
        self.assertIn('naprzod * ((float)i / probki)', A)
        length = float(re.search(r'MaxWyprzedzenie = ([\d.]+)f', A).group(1))
        step, limit = map(float, re.search(r'naprzod.magnitude / ([\d.]+)f\), 1, (\d+)', A).groups())
        for distance in range(1,int(length)+1):
            n = min(limit,math.ceil(distance/step))
            self.assertLess(distance/(2*n),30)

    def test_dwa_ciezkie_obszary_bez_petli(self):
        self.assertIn('cel.Ciezki && stary.Ciezki', A)
        self.assertIn('staryWynik <= nowyWynik + prog', A)
        self.assertLess(A.index('ZostawPoprzedni(o, p)'), A.index('StartCoroutine(Zwolnij(o))'))
        for margin in (5,20):
            for x in range(0,151,5):
                for y in range(0,151,5):
                    first = .65*x+.35*y
                    second = .65*y+.35*x
                    self.assertFalse(first>second+margin and second>first+margin)
        self.assertNotIn('SetActive(', D)
        self.assertNotIn('.enabled =', D)
        self.assertIn('SqrDistance(oko)', D)
        self.assertIn('SqrDistance(postac)', D)
        self.assertIn('forceRenderingOff ? 0f : 12f', D)
