"""Obie strony pętli T2 i domknięcie. Odległość liczymy od trójkątów, nie samych osi słupów."""
import gzip
import json
import sys
import unittest
from pathlib import Path

import numpy as np
import shapely as sh

T = Path(__file__).resolve().parent
if not (T / "rynek_bdg").exists():
    T = Path("qa/unity-tools/claude").resolve()
    sys.path.insert(0, str(T))
from test_r1_kamienice_12_12 import dane

RYNEK = T / 'rynek_bdg/gen'
K = 2.33 / 1.8
O = np.array([-328.5, 0., 1481.35])
# Indeks w ewidencji latarni -> przesunięcie całego obiektu (Unity, x/y/z).
ZMIANY = {
    124: [15.42742, .00185, -7.71918],
    136: [-7.99960, 0, .13616],
    139: [15.82196, 0, -6.86760],
    141: [14.97422, 0, -8.55558],
}


ZMIANY = {i: np.asarray(w)*(K/1.294) for i,w in ZMIANY.items()}

def obiekty():
    with gzip.open(RYNEK/"rynek.bin", "rb") as f:
        for g, m, v, i in dane(f)[1]:
            if not len(i):
                continue
            g = g.split("#")[0]
            if ((g == "latarnie" and m in ("latarnia_czarna", "klosz")) or
                    (g == "tory" and m == "latarnia_czarna") or
                    (g == "teren" and m == "kostka")):
                yield g, m, (v[:, :3].astype(float)*K + O)[i]


def wysokosc(p, chodnik):
    # Interpolacja płaszczyzny trójkąta także na zjeździe z Mostu Bernardyńskiego.
    x, z = p
    cand = chodnik[(chodnik[:, :, 0].min(axis=1) <= x) & (chodnik[:, :, 0].max(axis=1) >= x) &
                   (chodnik[:, :, 2].min(axis=1) <= z) & (chodnik[:, :, 2].max(axis=1) >= z)]
    for a, b, c in cand:
        v = np.cross(b-a, c-a)
        if abs(v[1]) < 1e-8:
            continue
        if sh.Polygon(np.array([a,b,c])[:,[0,2]]).covers(sh.Point(x,z)):
            return a[1] - ((x-a[0])*v[0]+(z-a[2])*v[2])/v[1]
    return None


class T2Lampy(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.t2 = json.loads((RYNEK/'rynek_tramwaj_t2.json').read_bytes())
        cls.punkty = json.loads((RYNEK/'rynek_punkty.json').read_bytes())
        # Trasa zawiera także tor powrotny, ale nie powtarza wierzchołka początkowego.
        a = np.asarray(cls.t2['p']).reshape(-1,3)[:,[0,2]]
        a = np.vstack([a, a[0]])
        cls.trasa = sh.STRtree(sh.linestrings(np.stack([a[:-1], a[1:]], axis=1)))
        cls.srodki = {i:np.array(cls.punkty['latarnie'][i][:2])*K+O[[0,2]] for i in ZMIANY}
        cls.lampy = []
        cls.maszty = []
        chodniki = []
        for g,m,v in obiekty():
            if g == 'teren':
                chodniki.append(v)
            elif g == 'tory':
                cls.maszty.append(v)
            else:
                cls.lampy.append((m,v))
        cls.chodnik = np.concatenate(chodniki)

    def test_luk_max_czlon(self):
        # Przy łuku środek pudła porusza się po cięciwie; oba końce pozostają na torze.
        # Ograniczenie długości członu 11,5 i połowy szerokości 2,0 sprawdza BraxTramR1.
        p = np.asarray(self.t2['p']).reshape(-1,3)
        p = np.vstack([p,p[0]])
        dl = np.r_[0.,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]

        def punkt(s):
            return np.stack([np.interp(s % dl[-1],dl,p[:,j]) for j in (0,2)],axis=1)

        def pudla(dlugosc):
            s = np.arange(0,dl[-1],.25)
            przod,tyl = punkt(s+dlugosc),punkt(s)
            wektor = przod-tyl
            wektor /= np.linalg.norm(wektor,axis=1)[:,None]
            bok = np.column_stack((wektor[:,1],-wektor[:,0]))*2.
            a = (przod+tyl)*.5-wektor*(dlugosc/2+.03)
            b = (przod+tyl)*.5+wektor*(dlugosc/2+.03)
            return sh.polygons(np.stack([a+bok,a-bok,b-bok,b+bok],axis=1))

        pudla_toru = sh.STRtree(np.concatenate([pudla(L) for L in (3,6,9,11.5)]))
        for m,v in self.lampy:
            po = v.copy()
            for i,poczatek in self.srodki.items():
                wybrane = np.linalg.norm(v[:,:,[0,2]]-poczatek,axis=2) <= 1.2*K/1.294
                po[wybrane.all(1)] += np.array(ZMIANY[i])
            bliskie = pudla_toru.query(sh.polygons(po[:,:,[0,2]]), predicate="dwithin",distance=.5)
            self.assertEqual(bliskie.shape[1],0,m)

    def odleglosc(self, trok):
        return self.trasa.query_nearest(sh.polygons(trok[:,:,[0,2]]), all_matches=False, return_distance=True)[1].min()

    def test_cale_lampy_i_klosze(self):
        zliczone = {i:dict(klosz=0,latarnia_czarna=0) for i in ZMIANY}
        for m,v in self.lampy:
            po = v.copy()
            for i,p in self.srodki.items():
                objete = np.linalg.norm(v[:,:,[0,2]]-p,axis=2) <= 1.2*K/1.294
                self.assertTrue(np.array_equal(objete.all(1), objete.any(1)), (m,i))
                hit = objete.all(1)
                zliczone[i][m] += int(hit.sum())
                if not hit.any():
                    continue
                po[hit] += np.array(ZMIANY[i])
                if m == "latarnia_czarna":
                    self.assertLess(self.odleglosc(v[hit]), 2.5, i)
                    pos = p + np.asarray(ZMIANY[i])[[0,2]]
                    y = wysokosc(pos,self.chodnik)
                    self.assertIsNotNone(y, i)
                    self.assertAlmostEqual(po[hit,:,1].min(),y,delta=.002)
                    for dx,dz in [(0,.35),(0,-.35),(.35,0),(-.35,0)]:
                        self.assertIsNotNone(wysokosc(pos+[dx,dz],self.chodnik), i)
            self.assertGreater(self.odleglosc(po), 2.7, m)
        for i,liczba in zliczone.items():
            self.assertEqual(liczba,dict(klosz=16,latarnia_czarna=180),i)

    def test_maszty_przystanki_i_pnie(self):
        self.assertGreater(self.odleglosc(np.concatenate(self.maszty)),2.8)
        drzewa = np.array([q[:2] for q in self.punkty["drzewa"]])*K+O[[0,2]]
        slupy = np.asarray(self.t2["slupy"]).reshape(-1,5)[:,[0,2]]
        wiaty = np.asarray(self.t2["wiaty"]).reshape(-1,5)
        for xz in (drzewa,slupy,wiaty[wiaty[:,0]==1][:,[1,3]]):
            self.assertGreater(self.trasa.query_nearest(sh.points(xz),return_distance=True)[1].min(),3.5)


if __name__ == '__main__':
    unittest.main()
