"""Dojście od Sportowej do górnego stopnia. Pomiar na siatkach BYD2, w metrach.
To test statycznej geometrii. Ruch CharacterController wymaga próby w Unity.
"""
from osiedle_bdg.warstwa_stadionu import otworz_byd2
import json
import struct
import unittest
from pathlib import Path

import numpy as np
import shapely as sh

GEN = Path(__file__).resolve().parent / 'osiedle_bdg' / 'gen'
K = 2.33 / 1.8
# BraxGymBuild i skala używana przez BraxBydgoszcz przy imporcie.
PROMIEN = .35 / K
WYSOKOSC = 2.25 / K
STOPIEN = .36 / K


def odczyt(path, osie):
    """Zachowaj także otoczenie stadionu, np. krawężniki, płoty i latarnie."""
    with otworz_byd2(path, 'rb') as f:
        def liczba():
            return struct.unpack('<I', f.read(4))[0]

        def tekst():
            return f.read(liczba()).decode()

        if f.read(4) != b'BYD2':
            raise ValueError('Wymagany pełny BYD2 osiedla')
        f.read(liczba())
        for _ in range(liczba()):
            grupa, mat = tekst(), tekst()
            nv, ni = liczba(), liczba()
            v = np.frombuffer(f.read(nv*56), '<f4').reshape(-1, 14)
            idx = np.frombuffer(f.read(ni*4), '<u4').reshape(-1, 3)
            if not len(idx) or mat in ('lampa', 'linia_biala', 'st_siatka', 'st_tasma'):
                continue
            if mat.startswith(('st_swiatlo', 'st_wykl')):
                continue
            xy = osie(v[:, [0, 2]])
            if xy[:, 1].min() > -55 or xy[:, 1].max() < -110:
                continue
            a = np.column_stack([xy, v[:, 1]])[idx]
            m = ((a.max(1) > [-37, -110, -.2]) & (a.min(1) < [41, -55, 13])).all(1)
            if m.any():
                yield grupa, mat, a[m]


class StadionDojscia(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        dane = json.loads((GEN/'osiedle_punkty.json').read_bytes())
        x, z, ax, az = dane['zuzel_tor'][0][:4]

        def osie(q):
            return (q - np.array([x, z])) @ np.array([[ax, -az], [az, ax]])

        cls.drzewa = osie(np.array([r[:2] for r in dane['drzewa']]))
        opis = json.loads((GEN/'osiedle_opis.json').read_bytes())['stadion']
        cls.wej = opis['trybuna_glowna']['wejscie']
        cls.szczyt = cls.wej['podest_y']
        siatki = list(odczyt(GEN/'osiedle.bin', osie))
        cls.mat = np.concatenate([np.full(len(a), m) for _, m, a in siatki])
        cls.t = np.concatenate([a for _, _, a in siatki])
        cls.lo = cls.t.min(1)
        cls.hi = cls.t.max(1)
        # v,w,y to układ o przeciwnej orientacji względem x,y,z Unity.
        n = np.cross(cls.t[:, 1]-cls.t[:, 0], cls.t[:, 2]-cls.t[:, 0])
        cls.gora = (-n[:, 2] > .98*np.linalg.norm(n, axis=1))
        # Otoczka zachowuje pionowe ściany, które rzutują się na odcinki.
        cls.rzut = sh.convex_hull(sh.multipoints(cls.t[:, :, :2]))

    def trasy(self):
        w = self.wej
        a = w['os_v']
        b = w['rozgalezienie_w']
        c = w['wyjscie_w']
        self.assertEqual(len(w['obejscia_v']), 2)
        self.assertLess(w['obejscia_v'][0], a)
        self.assertGreater(w['obejscia_v'][1], a)
        for v, znak in zip(w['obejscia_v'], (1, -1)):
            # Od środka chodnika do osi biegu, potem z powrotem w stronę budynku.
            s = v + znak*3.05
            yield s, sh.LineString([(a, -108), (a, b), (v, b), (v, c), (s, c), (s, c-4)])

    def test_brama_i_pelny_mur_od_sportowej(self):
        v = self.wej['os_v']
        w = self.wej['rozgalezienie_w']
        # Światło środkowego przejścia między kołowrotkami.
        przejscie = sh.box(v-1.5, w-5., v+1.5, w-3.)
        kol = (self.hi[:, 2] > STOPIEN) & (self.lo[:, 2] < 2.63)
        self.assertFalse(sh.intersects(self.rzut[kol], przejscie).any())
        # Za rozwidleniem jest ściana. Okna pozostają we wnękach.
        front = w + 4.
        fasada = ((self.mat == 'st_tynk_klub') &
                  (np.abs(self.lo[:, 1]-front) < .002) &
                  (np.abs(self.hi[:, 1]-front) < .002))
        mur = sh.union_all(sh.polygons(self.t[fasada][:, :, [0, 2]])).buffer(.001)
        self.assertTrue(mur.covers(sh.box(v-.45, .15, v+.45, 2.48)))
        szklo = self.mat == 'st_szklo'
        self.assertFalse((szklo & (self.lo[:, 1] < front-.01)).any())
        self.assertFalse((szklo & (self.lo[:, 2] > 8.) & (self.lo[:, 1] < front+10.)).any())

    def test_dwa_obejscia_do_pierwszego_stopnia(self):
        # W przedziale od jezdni do pierwszego stopnia uwzględnij także nawierzchnię ulicy.
        grunt = self.gora & (self.lo[:, 2] >= -.01) & (self.hi[:, 2] <= STOPIEN)
        podloze = sh.union_all(self.rzut[grunt]).buffer(.001)
        grube = (self.hi[:, 2] > STOPIEN) & (self.lo[:, 2] < WYSOKOSC + .15)
        for s, os in self.trasy():
            with self.subTest(os_schodow=s):
                self.assertLess(os.buffer(PROMIEN+.03).difference(podloze).area, .001)
                # Drugi stopień jest blisko końca wyznaczonej osi. Jego krawędź
                # sprawdzamy razem z resztą schodów, gdy gracz jest już wyżej.
                d = sh.distance(self.rzut[grube], os)
                reszta = self.mat[grube] != 'st_schody'
                self.assertGreater(d[reszta].min(), .6, self.mat[grube][reszta][d[reszta].argmin()])
                self.assertGreater(d[~reszta].min(), .24)
                self.assertGreater(sh.distance(sh.points(self.drzewa), os).min(), PROMIEN + .3/K)

    def test_stopnie_i_wolna_przestrzen_nad_biegami(self):
        for s, os in self.trasy():
            with self.subTest(os_schodow=s):
                # Środki obu biegów omijają schody wewnątrz widowni.
                biegi = ((self.mat == 'st_schody') & self.gora &
                         (self.lo[:, 0] < s) & (self.hi[:, 0] > s))
                stopnie = self.t[biegi]
                wys = np.unique(np.round(stopnie[:, 0, 2], 4))
                self.assertEqual(len(wys), self.wej['stopni'])
                self.assertEqual(len(wys), 41)
                self.assertAlmostEqual(wys[-1], self.szczyt, places=3)
                przyrost = np.diff(np.r_[0., wys])
                np.testing.assert_allclose(przyrost, .2, atol=.001)
                self.assertLess(przyrost.max(), STOPIEN)
                krawedz = os.coords[-1][1]
                # Pas 1,2 m między poręczami. Na każdym stopniu musi być
                # podparcie na całej głębokości i wolna przestrzeń nad głową.
                obce = ((self.mat != 'st_schody') & (self.lo[:, 0] < s+.61) &
                        (self.hi[:, 0] > s-.61))
                for y in wys:
                    f = biegi & (np.abs(self.lo[:, 2]-y) < .0001)
                    tyl = self.lo[f, 1].min()
                    przod = self.hi[f, 1].max()
                    self.assertAlmostEqual(przod, krawedz, delta=.002)
                    self.assertGreater(przod-tyl, .24)
                    pas = sh.box(s-.60, tyl, s+.60, przod)
                    self.assertLess(pas.difference(sh.union_all(self.rzut[f]).buffer(.001)).area, .001)
                    obok = (obce & (self.hi[:, 1] >= tyl) & (self.lo[:, 1] <= przod) &
                            (self.hi[:, 2] > y+.002) & (self.lo[:, 2] < y+WYSOKOSC))
                    przeszkody = np.unique(self.mat[obok][sh.intersects(pas, self.rzut[obok])])
                    self.assertEqual(przeszkody.tolist(), [], f'Na wysokości {y} m')
                    krawedz = tyl
                # Powierzchnia podestu może należeć do oddzielnej siatki.
                # Sprawdzenie styku bez spekulowania o jej materiale.
                p = self.gora & (np.abs(self.lo[:, 2]-self.szczyt) < .002)
                lacznik = sh.box(s-.50, self.wej['podest_w']-.95, s+.50, przod)
                self.assertLess(lacznik.difference(sh.union_all(self.rzut[p]).buffer(.001)).area, .001)

    def test_podest_i_wejscie_na_widownie(self):
        wysokosc = self.wej['podest_y']
        self.assertAlmostEqual(wysokosc, 8.2)
        w = self.wej['podest_w']-.95
        s1, s2 = [s for s, os in self.trasy()]
        # Pełna szerokość przejścia pomiędzy schodami, także na styku
        # górnych podestów i widowni. Mała tolerancja na zapis float32.
        ciag = sh.box(s1-.5, w-.50, s2+.5, w+.50)
        podesty = self.gora & (np.abs(self.lo[:, 2]-wysokosc) < .002)
        pomost = sh.union_all(self.rzut[podesty]).buffer(.001)
        braki = ciag.difference(pomost)
        self.assertLess(braki.area, .001, braki.bounds)
        nad = ((self.hi[:, 2] > wysokosc+.002) & (self.lo[:, 2] < wysokosc+WYSOKOSC))
        kolizje = np.unique(self.mat[nad][sh.intersects(ciag, self.rzut[nad])])
        self.assertEqual(kolizje.tolist(), [])


if __name__ == '__main__':
    unittest.main()
