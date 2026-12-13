"""Pomiary poziome trójkątów BYD2 po nałożeniu zmian stadionu, w metrach osiedla.

Wymiary podaje ŻKS Polonia na https://www.polonia.bydgoszcz.pl/stadion/
FIM Standards for Track Racing Circuits 2026, 79.3.2.1, mierzy długość 1 m od
wewnętrznej krawędzi. Sprawdzamy geometrię do importu, bez symulowania Unity.
"""
import json
import unittest
from pathlib import Path

import numpy as np
import shapely as sh

from test_r1_stadion_szczyty_12_12 import stadion_po_zmianach


GEN = Path(__file__).resolve().parent / 'osiedle_bdg' / 'gen'
NAWIERZCHNIA = ('st_zuzel', 'st_koleina', 'st_luzny', 'st_linia_startu')
BANDA = ('st_banda_biala', 'st_banda_granat', 'st_banda_czerw')


class PomiaryStadionu(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        dane = json.loads((GEN / 'osiedle_punkty.json').read_bytes())
        (tor,) = dane['zuzel_tor']
        x, z, ax, az, cls.hs, cls.ae, cls.bw, cls.prosta, cls.luk, cls.y, cls.start, _ = tor
        osie = np.array([[ax, -az], [az, ax]]) / np.hypot(ax, az)
        cls.tri = {}
        for (g, m), (v, i) in stadion_po_zmianach().items():
            if m not in NAWIERZCHNIA + BANDA + ('st_tasma',):
                continue
            p = np.frombuffer(v, '<f4').reshape(-1, 14)
            xyz = np.empty((len(p), 3))
            # v rośnie na południe, w na wschód, y jest wysokością.
            xyz[:, :2] = (p[:, [0, 2]] - [x, z]) @ osie
            xyz[:, 2] = p[:, 1]
            ind = np.frombuffer(i, '<u4').reshape(-1, 3)
            cls.tri.setdefault(m, []).append(xyz[ind])
        cls.tri = {m: np.concatenate(serie) for m, serie in cls.tri.items()}
        t = np.concatenate([cls.tri[m] for m in NAWIERZCHNIA])
        # Linie pól dzielą brzeg na krótsze odcinki. Domykamy wyłącznie
        # submilimetrowe szczeliny konwersji float32 pomiędzy trójkątami.
        powierzchnia = sh.union_all(sh.polygons(t[:, :, :2]))
        # Miniżużel na północnym wschodzie korzysta z tego samego materiału.
        czesci = sh.get_parts(powierzchnia.buffer(.0002).buffer(-.0002))
        cls.tor = max(czesci, key=lambda a: a.area)
        if cls.tor.geom_type != 'Polygon' or len(cls.tor.interiors) != 1:
            raise ValueError('Nawierzchnia toru nie tworzy jednego pierścienia')
        cls.pole = sh.Polygon(cls.tor.interiors[0])
        if not cls.pole.contains(sh.Point(0, 0)):
            raise ValueError('Murawa poza środkiem stadionu')

    def test_dlugosc_po_linii_pomiarowej(self):
        pomiar = self.pole.buffer(1., quad_segs=90)
        self.assertTrue(self.tor.covers(pomiar.exterior))
        self.assertAlmostEqual(pomiar.length, 348., delta=.02)
        a = self.hs + self.ae
        np.testing.assert_allclose(self.pole.bounds, [-a, -self.bw, a, self.bw], atol=.003)

    def test_proste_i_szczyty_lukow(self):
        self.assertEqual((self.prosta, self.luk), (12., 14.7))
        for strona in (-1, 1):
            for v in (-20., self.start, 0., 20.):
                przekroj = sh.LineString([(v, 0.), (v, strona * 80.)])
                self.assertAlmostEqual(self.tor.intersection(przekroj).length, 12., delta=.003)
            szczyt = sh.LineString([(0., 0.), (strona * 100., 0.)])
            self.assertAlmostEqual(self.tor.intersection(szczyt).length, 14.7, delta=.003)

    def test_linia_cztery_pola_i_tasmy(self):
        self.assertGreaterEqual(self.hs - self.start, 35.)
        linia = self.tri['st_linia_startu'].reshape(-1, 3)
        d = -linia[:, 1] - self.bw
        np.testing.assert_allclose([d.min(), d.max()], [0., 12.], atol=.001)
        np.testing.assert_allclose(np.unique(linia[:, 0].round(3)),
                                   [self.start - 1., self.start - .05, self.start + .05], atol=.001)
        podzial = d[linia[:, 0] < self.start - .5]
        np.testing.assert_allclose(np.unique(podzial.round(3)),
                                   [2.975, 3.025, 5.975, 6.025, 8.975, 9.025], atol=.001)
        tasmy = self.tri['st_tasma'].reshape(-1, 3)
        self.assertLess(np.max(abs(tasmy[:, 0] - self.start)), .003)
        dt = -tasmy[:, 1] - self.bw
        self.assertLess(dt.min(), -.6)
        self.assertGreater(dt.max(), 12.6)
        spadek = np.ptp(linia[:, 2]) / np.ptp(d)
        wys = tasmy[:, 2] - (self.y + dt * spadek)
        np.testing.assert_allclose(np.unique(wys.round(2)), [.29, .31, .54, .56], atol=.001)

    def test_banda_na_zewnetrznej_krawedzi(self):
        # Dolne krawędzie pionowych paneli mają pokrywać się z brzegiem
        # nawierzchni poza wjazdem z parku maszyn i szczeliną taśmy.
        t = np.concatenate([self.tri[m] for m in BANDA])
        t = t[np.ptp(t[:, :, 2], axis=1) > 1.1]
        w = np.take_along_axis(t, t[:, :, 2].argsort(axis=1)[:, :, None], axis=1)
        w = w[(w[:, 1, 2] - w[:, 0, 2] < .08) & (w[:, 0, 2] > self.y + .3)]
        linie = sh.linestrings(w[:, :2, :2])
        brzeg = self.tor.exterior
        przy_torze = sh.distance(linie, brzeg) < .002
        self.assertGreater(przy_torze.sum(), 650)
        panele = sh.union_all(linie[przy_torze])
        odstep = brzeg.difference(panele.buffer(.004))
        self.assertTrue(4.9 < odstep.length < 6.8, odstep.length)
        brama = sh.box(self.hs + 1., self.bw + 2., self.hs + 17., self.bw + 20.)
        self.assertGreater(odstep.intersection(brama).length, 4.9)
        szczelina = sh.box(self.start - .3, -self.bw - 12.2, self.start + .3, -self.bw - 11.8)
        self.assertLess(odstep.difference(brama.union(szczelina)).length, .02)
