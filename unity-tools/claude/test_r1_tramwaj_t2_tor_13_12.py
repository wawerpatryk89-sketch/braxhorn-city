"""Pionowy profil tramwaju T2. Wszystkie przecięcia nawierzchni i szyn z pasem podbudowy."""
import gzip
import json
from pathlib import Path
import sys
import unittest
import numpy as np
import shapely as sh

T = Path(__file__).resolve().parent
if not (T / 'rynek_bdg').exists():
    T = Path('qa/unity-tools/claude').resolve()
    sys.path.insert(0, str(T))
from test_r1_kamienice_12_12 import dane

RYNEK = T / 'rynek_bdg/gen'
K = np.float32(2.33)/np.float32(1.8)
O = np.array([-328.5,0,1481.35],dtype='f4')
POLOWA = 1.52


def pasy(p, polowa):
    # Zamknięty tor. Każdy czworokąt łączy przekroje prostopadłe do osi.
    xz = p[:,[0,2]]
    vec = np.roll(xz,-1,axis=0) - np.roll(xz,1,axis=0)
    vec /= np.linalg.norm(vec,axis=1)[:,None]
    prawo = np.column_stack((vec[:,1],-vec[:,0]))
    a,b = xz-polowa*prawo, xz+polowa*prawo
    return sh.polygons(np.stack([a,b,np.roll(b,-1,axis=0),np.roll(a,-1,axis=0)],axis=1))


def pary(pas):
    i,j = sh.STRtree(pas).query(pas,predicate='intersects')
    m = (i<j)&(np.minimum(j-i,len(pas)+i-j)>2)
    return i[m],j[m]


def poziomy(p):
    # Obszar minimalnie szerszy na wypadek różnicy zaokrągleń float w Unity.
    pas = pasy(p,POLOWA+.001)
    idx = sh.STRtree(pas)
    h = np.full(len(p),-np.inf)
    szyna = h.copy()
    with gzip.open(RYNEK/'rynek.bin') as f:
        for g,m,v,i in dane(f)[1]:
            tory = g.startswith('tory#') and m=='szyna'
            if not (tory or g.startswith(('teren#','most_b#','most_b_przyczolek#'))):
                continue
            if not len(i):
                continue
            tri = (v[:,:3]*K+O).astype(float)[i]
            if tory:  # ten sam materiał jest na przewodach nad wagonem
                tri = tri[tri[:,:,1].max(1)<3]
            n = np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0])
            mask = np.abs(n[:,1])>1.e-9
            tri,n = tri[mask],n[mask]
            if not len(tri):
                continue
            podloze = sh.polygons(tri[:,:,[0,2]])
            a,b = idx.query(podloze,predicate='intersects')
            if not len(a):
                continue
            # Ekstrema funkcji liniowej na wielokącie wypadają na jego wierzchołkach.
            wspolne = sh.intersection(podloze[a],pas[b])
            xz,k = sh.get_coordinates(wspolne,return_index=True)
            A,N = tri[a[k],0],n[a[k]]
            y = A[:,1]-((xz[:,0]-A[:,0])*N[:,0]+(xz[:,1]-A[:,2])*N[:,2])/N[:,1]
            np.maximum.at(szyna if tory else h,b[k],y)
    return h,szyna


def generuj(p,h,szyna):
    odc = np.maximum(h,szyna)
    y = np.maximum.reduce([p[:,1]+.026,odc,np.roll(odc,1)])
    k = np.r_[86:130,1978:2024]
    dl = np.linalg.norm(np.roll(p[:,[0,2]],-1,0)-p[:,[0,2]],axis=1)
    for _ in range(3):
        y[k] = np.max(y[k])
        # Oba kierunki i odcinek przez szew pętli.
        for a in range(len(y)):
            b = (a+1)%len(y)
            y[b] = max(y[b],y[a]-.04*dl[a])
        for a in reversed(range(len(y))):
            b = (a+1)%len(y)
            y[a] = max(y[a],y[b]-.04*dl[a])
    return np.round(y+.032,4)


def odczytaj():
    obj = json.loads((RYNEK/'rynek_tramwaj_t2.json').read_bytes())
    return np.asarray(obj['p'],dtype='f4').reshape(-1,3).astype(float)


class T2Poziom(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.p = odczytaj()
        cls.y = np.asarray(json.loads((RYNEK/'t2_poziom.json').read_bytes())['y'])
        cls.g,cls.r = poziomy(cls.p)

    def test_przeswit(self):
        self.assertEqual(self.y.shape,(len(self.p),))
        self.assertTrue(np.isfinite(self.y).all())
        self.assertTrue(np.isfinite(self.g).all())
        self.assertGreater(np.isfinite(self.r).mean(),.97)
        dol = np.minimum(self.y,np.roll(self.y,-1))
        self.assertGreater(np.min(dol-self.g),.025)
        self.assertGreater(np.min(dol-self.r),.025)
        self.assertGreater(np.min(self.y-self.p[:,1]),.025)
        self.assertLess(np.max(self.y-self.p[:,1]),.33)

    def test_przewod_przy_moscie(self):
        xz = self.p[:,[0,2]]
        idx = sh.STRtree(sh.linestrings(np.stack([xz,np.roll(xz,-1,axis=0)],axis=1)))
        druty = []
        with gzip.open(RYNEK/'rynek.bin') as f:
            for g,m,v,i in dane(f)[1]:
                if not g.startswith('tory#') or m!='szyna':
                    continue
                pos = (v[:,:3]*K+O).astype(float)
                mask = np.all(np.abs(pos-[-24.55,5.435,1043.375])<.05,axis=1)
                druty.extend(pos[mask])
                pos[mask,1] += 4.11
                tri = pos[i]
                tri = tri[tri[:,:,1].min(1)>3.]
                if not len(tri):
                    continue
                # Zachowawczo: porównaj również końce długich odcinków,
                # choć najniższy koniec trójkąta może wypadać poza torem.
                a,b = idx.query(sh.polygons(tri[:,:,[0,2]]),predicate='dwithin',distance=2.5)
                if not len(a):
                    continue
                pod = np.maximum(self.y[b],self.y[(b+1)%len(self.y)])
                self.assertGreater(np.min(tri[a,:,1].min(1)-pod),5.8)
        self.assertEqual(len(druty),12)
        self.assertEqual(len(np.unique(druty,axis=0)),6)

    def test_wzniesienie_i_skrzyzowanie(self):
        xz = self.p[:,[0,2]]
        dl = np.linalg.norm(np.roll(xz,-1,axis=0)-xz,axis=1)
        self.assertLess(np.max(np.abs(np.roll(self.y,-1)-self.y)/dl),.041)
        i,j = pary(pasy(self.p,POLOWA))
        self.assertGreater(len(i),0)
        self.assertLess(np.ptp(self.y[np.r_[86:130,1978:2024]]),.0001)
        for a in (i,i+1):
            for b in (j,j+1):
                self.assertLess(np.max(abs(self.y[a%len(self.y)]-self.y[b%len(self.y)])),.0001)


if __name__ == '__main__':
    unittest.main()
