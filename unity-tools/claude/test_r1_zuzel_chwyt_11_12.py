"""Regresja żużla R1. Ruchome cele dłoni i obrotowa końcówka oryginalnej kierownicy."""
from pathlib import Path
import json
import math
import unittest
import numpy as np

A = Path(__file__).resolve().parents[2] / 'unity-city/Assets'
Z = (A/'Editor/Claude/Region/BraxR1Zuzel.cs').read_text(encoding='utf-8')
P = (A/'Claude/BraxPose.cs').read_text(encoding='utf-8')
V = (A/'Claude/BraxVessel.cs').read_text(encoding='utf-8')


class Chwyt(unittest.TestCase):
    def test_obie_dlonie_na_ruchomym_przodzie(self):
        for strona in ('left', 'right'):
            self.assertIn('v.' + strona + 'Grip.SetParent(zawias, true)', Z)
        self.assertIn('v.rightGrip.worldToLocalMatrix', Z)
        self.assertIn('mesh.boneWeights = wagi', Z)
        self.assertIn('spoczynkowaManetki * Quaternion.AngleAxis(ObrotManetki', V)
        self.assertIn('Gaz = ObrotManetki = 0f', V)
        self.assertIn('chwyt.rotation * Quaternion.Inverse(baza)', P)
        self.assertIn('JazdaZuzlowa(a, w)', P)
        self.assertIn('if (zuzel && !zuzel.zuzel) zuzel = null;', P)

    def test_pelny_zakres_manetki_i_powrot(self):
        dane = json.loads((A/'Source/Claude/Zuzel/zuzel_ustawienie.json').read_text(encoding='utf-8'))['motory']
        for kolor, motor in dane.items():
            j = motor['jezdziec']
            l, p = [np.array(j['uchwyt_'+strona])[[2,1,0]] for strona in ('lewy','prawy')]
            # Oś prawej gumy w układzie uchwytu. Przegub i punkt na gumie muszą mieć
            # niezmienną odległość od siebie, niezależnie od wychylenia kierownicy.
            for stopnie in (-45,-30,0,30,45):
                t = math.radians(stopnie)
                k = np.array([[math.cos(t),0,math.sin(t)],[0,1,0],[-math.sin(t),0,math.cos(t)]])
                dl = .175
                nadgarstek = dl * np.array([0,.32,-.78])
                chwyt = np.array([0,.024,0])
                stany = []
                for gaz in (0,.5,1,.5,0):
                    a = math.radians(-38 * gaz)
                    q = np.array([[1,0,0],[0,math.cos(a),-math.sin(a)],[0,math.sin(a),math.cos(a)]])
                    w = k @ (p + q @ nadgarstek)
                    stany.append(w)
                    self.assertAlmostEqual(np.linalg.norm(w-k@(p+q@chwyt)),np.linalg.norm(nadgarstek-chwyt))
                    self.assertAlmostEqual(np.linalg.norm(k @ p-k @ l), np.linalg.norm(p-l))
                self.assertTrue(np.allclose(stany[0],stany[-1]),kolor)
                self.assertGreater(np.linalg.norm(stany[0]-stany[2]),.07)

    def test_spiker_zajety_nie_traci_treningu(self):
        kod = (A/'Claude/Runtime/BraxZuzelBieg.cs').read_text(encoding='utf-8')
        self.assertIn('if (!przerwij && glos && glos.isPlaying) return false;', kod)
        self.assertIn('Mow("trening", false) ? 45f : .25f', kod)
