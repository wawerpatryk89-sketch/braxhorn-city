"""Współrzędne terenu z podbudowy i dojazdów dwóch oryginałów MM127."""
import math
import unittest

from shapely.affinity import rotate, translate
from shapely.geometry import box
from shapely.ops import unary_union

import layout as L


def rect(p):
    x, z, w, d = p
    return box(x, z, x + w, z + d)


class TerenSluzb(unittest.TestCase):
    def test_rozlaczne_wyciecia(self):
        self.assertEqual(L.POLICJA_SITE, (287, 387, 88, 136))
        self.assertEqual(L.SZPITAL_SITE, (213, 535, 152, 88))
        cuts = L.POL_X400_CUTS + L.SZP_CUTS
        for cut in cuts:
            self.assertEqual(L.MOUTH_CUTS.count(cut), 1)
        combined = unary_union([rect(p) for p in cuts])
        self.assertAlmostEqual(combined.area, sum(rect(p).area for p in cuts))
        # Budynki, podejścia piesze, dojazdy na trawie, chodnik i 20 narożników.
        self.assertAlmostEqual(combined.area,
                               11968 + 13376 + 48 + 76 + 38*8 + 42*10 + 10*18 + 90*7 + 20*9)
        other = [p for p in L.MOUTH_CUTS if p not in cuts]
        for p in other + L.ENTRANCE_HOLES + L.ENTRANCE_PATHS + L.BUILDING_ACCESS:
            self.assertEqual(rect(p).intersection(combined).area, 0, p)

    def test_dziesiec_zjazdow_i_dwa_dojscia(self):
        self.assertEqual(L.POL_X400_WALK, (375, 422, 8, 6))
        self.assertEqual(L.SZP_Z650_WALK, (281.2, 623, 7.6, 10))
        vertical = [(400,410), (441,449), (460,470), (500,510), (560,570)]
        horizontal = [(221,229), (241,249), (261,269), (301,309), (340,350)]
        mouths = L.POL_X400_MOUTHS + L.SZP_MOUTHS
        expected = [(390,a-3,390,b+3) for a,b in vertical] + [(a-3,640,b+3,640) for a,b in horizontal]
        self.assertCountEqual([p[1:] for p in mouths], expected)
        for p in mouths:
            self.assertEqual(L.DRIVE_MOUTHS.count(p), 1)
        for a,b in vertical:
            start = 365 if a == 560 else 375
            self.assertIn((start,a,390-start,b-a), L.MOUTH_CUTS)
        for a,b in horizontal:
            self.assertIn((a,623,b-a,17), L.MOUTH_CUTS)

    def test_zatoka_u10_i_przejscie_tr02(self):
        _, x, z, axis = next(p for p in L.BUS_STOPS if p[0] == 'U10')
        self.assertEqual((x,axis), (400,'z'))
        self.assertGreater(z - 16.075, 573)
        self.assertLess(z + 16.075, 650 - 22 - 2.5)
        self.assertIn(('TR02',400,500,'z'), L.TRAM_STOPS)
        self.assertLess(L.POL_X400_MOUTHS[-1][-1], 500 + 25 - 2.5)

    def test_z935_bez_starych_wyciec(self):
        for p in L.MOUTH_CUTS:
            for old in (box(850,884,900,925), box(1010,880,1060,925)):
                self.assertEqual(rect(p).intersection(old).area, 0, p)
        for name,x,z,end_x,end_z in L.DRIVE_MOUTHS:
            if z == end_z == 925:
                self.assertTrue(end_x <= 850 or x >= 900 and end_x <= 1010 or x >= 1060, name)

    def test_skret_h4_po_zachodniej_stronie_toru(self):
        # H4 ma 8,883 × 3,049 m. Sprawdzamy większy obrys, pomijając zapas
        # na zaokrągleniach. Wjazd zgodnie ze spadkiem Z, wyjazd odwrotnym łukiem.
        vehicle = box(-4.55,-1.65,4.55,1.65)
        self.assertLess(395.37, 400 - L.TRAM_TRACK_OFFSET - L.GAUGE/2 - .078)
        for _,lo,hi in L.POL_X400_DRIVES[2:]:
            side = 1 if lo == 460 else -1
            road = box(390,lo-20,395.37,hi+20)
            access = road.union(box(365,lo+.3,390,hi-.3))
            for i in range(181):
                angle = i * math.pi/360
                x = 392.6 - 8.75*(1-math.cos(angle))
                z = (lo+hi)/2 + side*(8.75*(1-math.sin(angle))-1.5)
                hull = translate(rotate(vehicle, side*(90-i*.5)), x, z)
                self.assertTrue(access.covers(hull), (lo,i))
