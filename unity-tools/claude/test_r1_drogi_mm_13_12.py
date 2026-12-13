"""Ślad progów w geometrii osiedla i kontrakt importu przed zapisem sceny.

Sprawdza rozmieszczenie na rzeczywistych wierzchołkach float32. Wzorzec
różnicy wielokątów liczy GEOS, niezależnie od cięcia w edytorze Unity.
"""
from collections import defaultdict
import gzip
from pathlib import Path
import unittest

import numpy as np
import shapely as sh
from test_r1_kamienice_12_12 import dane

T = Path(__file__).resolve().parent
REG = T.parents[1] / "unity-city/Assets/Editor/Claude/Region"
K = np.float32(2.33) / np.float32(1.8)


class DrogiOsiedla(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.drogi = (REG / "BraxMiastoDrogi.cs").read_text(encoding="utf8")
        cls.importer = (REG / "BraxBydgoszcz.cs").read_text(encoding="utf8")
        pola = defaultdict(list)
        with gzip.open(T / "osiedle_bdg/gen/osiedle.bin", "rb") as plik:
            for grupa, mat, v, i in dane(plik)[1]:
                if not len(i):
                    continue
                if grupa.startswith("teren#"):
                    if mat not in ("kostka", "asfalt", "kostka_jezdnia", "linia_biala"):
                        continue
                elif mat not in ("gd_podloga", "beton_schody"):
                    continue
                xyz = v[:, :3] * K + np.array([-145.9, 0., 508.8], dtype="f4")
                t = xyz[i]
                for y in (0, np.float32(.12)):
                    wybrane = np.all((t[:, :, 1] == y*K) & (v[i, 4] > .99), axis=1)
                    if wybrane.any():
                        if mat in ("kostka", "asfalt", "kostka_jezdnia"):
                            # Podział w importerze przejmuje normalną i styczną z pierwszego wierzchołka.
                            atrybuty = v[i[wybrane], 3:10]
                            np.testing.assert_allclose(atrybuty[:, 1], atrybuty[:, 0], atol=.0001)
                            np.testing.assert_allclose(atrybuty[:, 2], atrybuty[:, 0], atol=.0001)
                        pola[mat, float(y)].append(t[wybrane][:, :, [0, 2]])
        cls.pow = {k: sh.union_all(sh.polygons(np.concatenate(a))) for k, a in pola.items()}

    def test_pokrycie_i_zerowe_przeciecia_po_odjeciu(self):
        # W pierwotnym BYD2 część pierwszych stopni jest dokładnie na poziomie
        # otoczenia. Podwyższone biegi nie mogą powodować otworów w chodniku.
        for wys, pole in [(0., 16.607), (float(np.float32(.12)), 61.869)]:
            def zbior(nazwy):
                return sh.union_all([p for (m, y), p in self.pow.items() if y == wys and m in nazwy])
            prog = zbior(("beton_schody", "gd_podloga"))
            pod = zbior(("asfalt", "kostka", "kostka_jezdnia"))
            self.assertAlmostEqual(prog.intersection(pod).area / K**2, pole, delta=.02)
            po = pod.difference(prog)
            self.assertLess(po.intersection(prog).area, .0001)
            self.assertLess(pod.difference(po.union(prog)).area, .0001)
            self.assertLess(zbior(("linia_biala",)).intersection(prog).area, .0001)

    def test_chodnik_i_jezdnia(self):
        chodnik = self.pow["kostka", float(np.float32(.12))]
        jezdnia = self.pow["asfalt", 0.]
        self.assertGreater(chodnik.area / K**2, 62000)
        self.assertGreater(jezdnia.area / K**2, 68000)
        self.assertLess(chodnik.intersection(jezdnia).area / K**2, .01)

    def test_import_tylko_osiedle_i_wszystkie_kanaly(self):
        idx = self.importer.index('if (przedrostek == "osiedle") BraxMiastoDrogi.ProgiOsiedla(root);')
        self.assertLess(self.importer.index("go.AddComponent<MeshCollider>()"), idx)
        self.assertLess(idx, self.importer.index("BraxZapisAssetu.Utworz(kv.Key"))
        for fragment in ('"Bydgoszcz teren#"', "y == p.y", "mesh.SetVertices(", "mesh.SetNormals(",
                         "mesh.SetTangents(", "mesh.SetUVs(0,", "mesh.SetUVs(1,", "kol.sharedMesh = mesh"):
            self.assertIn(fragment, self.drogi)
