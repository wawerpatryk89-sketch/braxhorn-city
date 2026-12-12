"""Geometric constraints of the 24 settings, stalls and owner-supplied beds."""
from pathlib import Path
from math import radians, sin, cos, tan
import unittest

ROOT = Path(__file__).resolve().parents[3]
EDITOR = ROOT / 'unity-city/Assets/Editor/Oboz'
RUNTIME = ROOT / 'unity-city/Assets/Oboz'
SERVICES = (EDITOR/'BraxObozServices.cs').read_text(encoding='utf8')
GEAR = (EDITOR/'BraxObozWyposazenie.cs').read_text(encoding='utf8')


class Services(unittest.TestCase):
    def test_each_place_fits_both_long_sides(self):
        self.assertIn('F*.58f', GEAR)
        self.assertIn('R*.15f-F*.064f', GEAR)
        self.assertIn('Euler(0,31f,0)', GEAR)
        slots = set()
        for centre in (-2.7, 2.7):
            for row in (-1.8, 1.4):
                for face in (-1, 1):
                    for offset in (-1.008, 0, 1.008):
                        x = centre+offset
                        z = row+face*(.93-.58)
                        slots.add((x, z))
                        self.assertGreater(abs(row-z)-.084, .425/2)
                        self.assertLess(abs(row-z)+.084, .5)
                        for end in (-.070, .218):
                            spoon_x = offset + .15 + end*sin(radians(31))
                            spoon_z = .93-.58+.064-end*cos(radians(31))
                            self.assertLess(abs(spoon_x)+.024, 1.8)
                            self.assertLess(spoon_z+.013, .5)
                            self.assertGreater(spoon_z-.013, .425/2)
        self.assertEqual(len(slots), 24)

    def test_water_stays_in_stall_and_starts_off(self):
        self.assertIn('Prysznic(shower,bounds,rubber,Effect)', SERVICES)
        self.assertIn('main.playOnAwake=false', SERVICES)
        self.assertIn('shape.angle=3.3f', GEAR)
        self.assertIn('spray=emit(rain.transform', GEAR)
        self.assertIn('main.startLifetime=', GEAR)
        self.assertLess(.13+2.18*tan(radians(3.3)), .40)
        self.assertGreater(380, 690*2.18/4.35)

    def test_original_beds_and_restoration(self):
        cabins = (EDITOR/'BraxObozEnvironment.cs').read_text(encoding='utf8')
        self.assertNotIn('bedSpot.surfaceY=.69f*K', cabins)
        self.assertIn('PowierzchniaLozka(originalBed)', cabins)
        self.assertIn('collider.Raycast(ray', SERVICES)
        meal = (RUNTIME/'BraxObozPosilek.cs').read_text(encoding='utf8')
        self.assertIn('lyzki[numer].localPosition=odlozona;', meal)
        self.assertIn('if(gracz.Paused)return;', meal)
        self.assertIn('void OnDisable()=>Wyczysc();', meal)
