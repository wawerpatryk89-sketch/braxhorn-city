"""Przejazd T-R1 i krzyżownica T2. Pomiary w przestrzeni gry."""
import json
import unittest
from pathlib import Path
import numpy as np
import shapely as sh

BASE = Path(__file__).resolve().parent
A = BASE.parents[1] / 'unity-city/Assets'
K = 2.33 / 1.80
R = json.loads((BASE/'osiedle_bdg/gen/tramwaj_r1.json').read_bytes())
P = np.asarray(R['p'], dtype='f4').reshape(-1,3)
S = np.r_[0.,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))]
G = np.array(R['srodki'])
L = 33.9*K
XZ = P[:,[0,2]]


class Przejazd(unittest.TestCase):
    def test_cztery_przystanki_tam_i_z_powrotem(self):
        self.assertEqual(R['nazwy'], ['Nowojorska Wschód', 'Pestalozziego',
                                      'Skłodowskiej-Curie', 'Pętla Bernardyńska'])
        self.assertEqual(len(P), len(R['v']))
        self.assertTrue(np.isfinite(P).all())
        self.assertTrue(sh.LineString(XZ).is_simple)
        self.assertTrue(np.all((np.diff(S)>0)&(np.diff(S)<.50)))
        self.assertLess(np.max(np.abs(np.diff(P[:,1]))/np.diff(S)),.036)
        self.assertAlmostEqual(S[-1],1079.39,delta=.1)
        self.assertTrue(np.all(np.diff(G)>L))
        self.assertGreater(G[0]-L/2,1.)
        self.assertLess(G[-1]+L/2,S[-1]-1.)
        for s in G:
            mask=np.abs(S-s)<=L/2
            self.assertGreater(np.asarray(R['v'])[mask].min(),8.)
            # Każdy próg drzwi trafia na tę samą stronę postoju po rewersie.
            q=XZ[mask]
            d=q[-1]-q[0]
            d/=np.linalg.norm(d)
            n=np.array([d[1],-d[0]])
            for bok in (1.4,2.):
                step=(q+n*(bok+1.3)-q[0])@n
                self.assertGreater(step.min(),2.22)
                self.assertLess(step.max(),5.22)

    def test_przesieki_i_drzewa(self):
        drzewa=json.loads((BASE/'osiedle_bdg/gen/osiedle_punkty.json').read_bytes())['drzewa']
        pts=np.array([r[:2] for r in drzewa])*K + [-145.9,508.8]
        self.assertLess(np.linalg.norm(pts[647]-[-84.26678,870.78356]),.3)
        pts[647]=[-82.5,865.]
        linia=sh.LineString(XZ)
        self.assertGreater(sh.distance(sh.points(pts),linia).min(),3.40)
        for st in G:
            q=XZ[abs(S-st)<=23]
            v=q[-1]-q[0]; v/=np.linalg.norm(v)
            n=np.array([v[1],-v[0]])
            self.assertFalse(np.any(((pts-q[0])@v>=0)&((pts-q[-1])@v<=0)&
                                    ((pts-q[0])@n>=2.22)&((pts-q[0])@n<=5.22)))
        self.assertGreater(linia.distance(sh.Point(-114.87,711.70)),3.0)
        t=json.loads((BASE/'rynek_bdg/gen/rynek_tramwaj_t2.json').read_bytes())
        self.assertGreater(linia.distance(sh.LineString(np.asarray(t['p']).reshape(-1,3)[:,[0,2]])),25)

    def test_jedna_warstwa_na_krzyzownicy(self):
        t=json.loads((BASE/'rynek_bdg/gen/t2_poziom.json').read_bytes())
        warstwy={}
        for k in ('rozjazd','szyny','rowki'):
            tri=sh.polygons(np.asarray(t[k]).reshape(-1,3,2))
            self.assertTrue(np.isfinite(sh.area(tri)).all())
            self.assertFalse(sh.is_ccw(sh.get_exterior_ring(tri)).any())
            warstwy[k]=sh.union_all(tri)
            self.assertAlmostEqual(warstwy[k].area,sh.area(tri).sum(),delta=.001)
        self.assertLess(warstwy['szyny'].intersection(warstwy['rowki']).area,.001)
        # Niezależnie od triangulacji sprawdź ślad obu odcinków w oryginalnej osi T2.
        t2=json.loads((BASE/'rynek_bdg/gen/rynek_tramwaj_t2.json').read_bytes())
        a=np.asarray(t2['p']).reshape(-1,3)[:,[0,2]]
        f=np.gradient(a,axis=0)
        n=np.stack([f[:,1],-f[:,0]],axis=1)/np.linalg.norm(f,axis=1)[:,None]
        def slad(w):
            i=np.r_[86:129,1978:2023]
            lewo=a-n*w
            prawo=a+n*w
            return sh.union_all(sh.polygons(np.stack([lewo[i],lewo[i+1],prawo[i+1],prawo[i]],axis=1)))
        self.assertLess(slad(1.13).symmetric_difference(warstwy['rozjazd']).area,.001)
        tri=np.asarray(t['boki']).reshape(-1,3,3)
        boki=sh.polygons(tri[:,:,[0,2]])
        self.assertFalse(sh.is_ccw(sh.get_exterior_ring(boki)).any())
        razem=sh.union_all([warstwy['rozjazd'],sh.union_all(boki)])
        self.assertLess(slad(1.52).symmetric_difference(razem).area,.001)
        self.assertAlmostEqual(razem.area,warstwy['rozjazd'].area+sh.area(boki).sum(),delta=.001)

    def test_wpiecie(self):
        runtime=(A/'Claude/Runtime/BraxTramT1.cs').read_text(encoding='utf-8')
        g=(A/'Editor/Claude/Region/BraxBydgoszcz.cs').read_text(encoding='utf-8')
        self.assertLess(g.index('BraxRynekTramwajT2.Buduj'),g.index('BraxTramR1.Buduj'))
        self.assertLess(g.index('BraxTramR1.Przeszkody('),g.index('mesh.vertices = v;',g.index('BraxTramR1.Przeszkody(')))
        self.assertIn('s - DlugoscSkladu',runtime)
        self.assertIn('Czolo + kierunek * d',runtime)
        w=runtime.split('public void Wysiadz(bool natychmiast)')[1]
        self.assertLess(w.index('WolnyPeron(p,'),w.index('pasazer = null;'))
        self.assertIn('Physics.CheckCapsule',w)
