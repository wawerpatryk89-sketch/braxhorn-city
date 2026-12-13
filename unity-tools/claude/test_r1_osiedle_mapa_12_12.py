"""R1. Kontury z rzeczywistego pliku BYD2, punkty ZDMiKP z wycinka OSM i przesunięcia granicy."""
import gzip
import json
from pathlib import Path
import re
import unittest
import xml.etree.ElementTree as ET

import numpy as np
import shapely as shp
from shapely.geometry import MultiPoint, Point, Polygon, box
from test_r1_kamienice_12_12 import dane

T = Path(__file__).resolve().parent
O = T / "osiedle_bdg"
A = T.parents[1] / "unity-city/Assets"


def czytaj(n):
    return json.loads((O/n).read_bytes())


class OsiedleMapa(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cs = (A/"Claude/Runtime/BraxMiastoGranice.cs").read_text(encoding="utf-8")
        tab = cs.split("Rect[] BydgoszczTlo", 1)[1].split("};", 1)[0]
        cls.strefy = [box(*[float(x.strip().rstrip("f")) for x in s.split(",")])
                      for s in re.findall(r"TloOsiedla\(([^)]+)\)", tab)]
        cls.tlo = shp.union_all(cls.strefy)
        b, drogi = {}, []
        with gzip.open(O/"gen/osiedle.bin", "rb") as plik:
            for nazwa, mat, v, i in dane(plik)[1]:
                g = nazwa.split("#")[0]
                if not len(i):
                    continue
                if g.startswith("teren"):
                    if mat in ("asfalt", "asfalt_parking", "asfalt_czerwony", "kostka_jezdnia"):
                        drogi.append(v[:, [0, 2]][i])
                elif g != "wyposazenie":
                    b.setdefault(g, []).append(v[:, [0, 2]])
        cls.drogi = shp.polygons(np.concatenate(drogi))
        cls.dom = {g: MultiPoint(np.unique(np.vstack(v), axis=0)).convex_hull for g,v in b.items()}

    def test_pierzeja_sklodowskiej(self):
        dane_osm = czytaj("dane/osiedle_osm.json")["budynki"]
        for nr in ("28", "30", "32", "34", "36", "38", "40", "28a", "30a", "32a", "34a"):
            zarys = max((Polygon(b["obrys"]) for b in dane_osm if b["nr"] == nr
                         and "Skłodowskiej" in (b["ulica"] or "")), key=lambda p:p.area)
            model = self.dom[("w" if nr.endswith("a") else "b") + nr]
            self.assertLess(model.centroid.distance(zarys.centroid), .5, nr)
            self.assertGreater(model.intersection(zarys).area / zarys.area, .97, nr)

    def test_obrzeza_bez_zajecia_jezdni_i_wykonczonych_dzialek(self):
        self.assertEqual(self.tlo.area, 4097)
        self.assertFalse(np.any(shp.intersects(self.drogi, self.tlo.buffer(1))))
        zamkniete = {g for g,h in self.dom.items() if h.intersects(self.tlo)}
        self.assertEqual(zamkniete, {"o143", "o147"})
        for g in zamkniete:
            self.assertLess(self.dom[g].bounds[0], -768)
            self.assertTrue(self.tlo.buffer(0).covers(self.dom[g].intersection(box(-768, 0, 0, 300))))
        self.assertGreater(self.dom["stadion"].distance(self.tlo), 10)

    def test_osiedle_przystanki_i_dojazdy(self):
        r = czytaj("dane/osiedle_rzut.json")
        punkty = {}
        for n in ET.parse(O/"dane/osiedle_osm_map.xml").iter("node"):
            t = {q.get("k"):q.get("v") for q in n.iter("tag")}
            if t.get("public_transport") not in ("platform", "stop_position"):
                continue
            if t.get("ref") not in ("3017","3018","4013"):
                continue
            p = Point((float(n.get("lon"))-r["lon0"])*r["MLON"], (float(n.get("lat"))-r["lat0"])*r["MLAT"])
            self.assertGreater(p.distance(self.tlo), 30)
            if t["public_transport"] == "stop_position":
                self.assertTrue(np.any(shp.intersects(self.drogi, p.buffer(.5))))
            punkty[t["ref"], t["public_transport"]] = p
        self.assertEqual(len(punkty), 6)
        for x,z in [(-126,151), (-300,156)]+[(-328.5+1.294*xx,897) for xx in (-266.34,-206.94,-192.09,10.76,130.83,235.03)]:
            self.assertGreater(Point((x+145.9)/1.294,(z-508.8)/1.294).distance(self.tlo), 20)

    def test_zamkniecie_do_brzegu(self):
        # Siatka ogrodzenia ma krok 1 j. Ostatni odcinek poziomy dochodzi do x=150.
        h = (A/"Editor/Claude/Region/BraxRegionHoryzont.cs").read_text(encoding="utf-8")
        przed, po = h.split("static void Granica()", 1)
        self.assertIn("BraxMiastoGranice.Zabudowa(", przed)
        self.assertIn("BraxMiastoGranice.Grywalny(", po)
        self.assertIn("WTleBydgoszczy(", po.split("var odc =", 1)[0])
        self.assertTrue(self.tlo.covers(Point(227.9, -139)))
        self.assertTrue(self.tlo.covers(Point(227.9, -252)))
