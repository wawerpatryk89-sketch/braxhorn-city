"""Płyta T-R1 na osiedlu i przeszkody na wysokości składu po podniesieniu szlabanu."""
import gzip
import json
import sys
import unittest
from pathlib import Path

import numpy as np
import shapely as sh

T = Path(__file__).resolve().parent
if not (T / 'osiedle_bdg').exists():
    T = Path('qa/unity-tools/claude').resolve()
    sys.path.insert(0, str(T))
from test_r1_kamienice_12_12 import dane

OSIEDLE = T / 'osiedle_bdg/gen'
K = np.float32(2.33)/np.float32(1.8)
O = np.array([-145.9,0.,508.8],dtype='f4')
SKALA = K/np.float32(1.294)


def podnies(v):
    pos = O + (v-O)/SKALA
    mask = ((pos[:,0]>=-115)&(pos[:,0]<=-107.7)&(pos[:,2]>=711.5)&(pos[:,2]<=713.7))
    os = O + (np.array([-114.872778,1.36517,711.701218])-O)*SKALA
    d = np.array([.96785755,0,.25149903])
    d /= np.linalg.norm(d)
    up = np.array([0,1,0])
    A = np.outer(up,d)-np.outer(d,up)
    v[mask] = (v[mask]-os) @ (np.eye(3)+A+A@A).T + os + np.array([-.03018,0,.11614])*SKALA
    return mask


class TR1Teren(unittest.TestCase):
    def test_wysokosc_i_skrajnia(self):
        t = json.loads((OSIEDLE/'tramwaj_r1.json').read_bytes())
        p = np.asarray(t['p'],dtype='f4').reshape(-1,3).astype(float)
        xz = p[:,[0,2]]
        v = np.gradient(xz,axis=0)
        v /= np.linalg.norm(v,axis=1)[:,None]
        bok = np.column_stack((v[:,1],-v[:,0]))
        a,b = xz-1.421*bok,xz+1.421*bok
        pas = sh.polygons(np.stack([a[:-1],b[:-1],b[1:],a[1:]],axis=1))
        idx = sh.STRtree(pas)
        droga = sh.LineString(xz)
        blisko = droga.simplify(.02).buffer(4.)
        sh.prepare(blisko)
        h = np.full(len(p)-1,-np.inf)
        szlaban = {}
        with gzip.open(OSIEDLE/'osiedle.bin') as f:
            for g,m,v,i in dane(f)[1]:
                if not len(i):
                    continue
                v = (v[:,:3]*K+O).astype(float)
                mn,mx = v.min(0),v.max(0)
                if not sh.intersects(blisko,sh.box(mn[0],mn[2],mx[0],mx[2])):
                    continue
                if g.startswith('wyposazenie#') and m in ('szlaban_bialy','szlaban_czerwony'):
                    w = podnies(v)[i]
                    self.assertTrue(np.array_equal(w.all(1),w.any(1)))
                    szlaban[m] = szlaban.get(m,0)+int(w.all(1).sum())
                tri = v[i]
                if not g.startswith('teren'):
                    tri = tri[(tri[:,:,1].min(1)<6.)&(tri[:,:,1].max(1)>.25)]
                    if not len(tri):
                        continue
                    ob = sh.polygons(tri[:,:,[0,2]])
                    ob = ob[sh.intersects(blisko,ob)]
                    if len(ob):
                        self.assertGreater(np.min(sh.distance(droga,ob)),3.,(g,m))
                    continue
                n = np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0])
                ok = np.abs(n[:,1])>1.e-9
                tri,n = tri[ok],n[ok]
                if not len(tri):
                    continue
                powierzchnia = sh.polygons(tri[:,:,[0,2]])
                a,b = idx.query(powierzchnia,predicate='intersects')
                if not len(a):
                    continue
                wsp = sh.intersection(powierzchnia[a],pas[b])
                coord,k = sh.get_coordinates(wsp,return_index=True)
                A,N = tri[a[k],0],n[a[k]]
                y = A[:,1]-((coord[:,0]-A[:,0])*N[:,0]+(coord[:,1]-A[:,2])*N[:,2])/N[:,1]
                np.maximum.at(h,b[k],y)
        self.assertEqual(szlaban,dict(szlaban_bialy=72,szlaban_czerwony=72))
        # Od 41. jednostki trasa biegnie po terenie osiedla. Wcześniej należy do T1.
        self.assertTrue(np.isfinite(h[np.cumsum(np.linalg.norm(np.diff(xz,axis=0),axis=1))>41.]).all())
        dol = np.minimum(p[:-1,1],p[1:,1])
        self.assertGreater(np.min(dol-h),.025)


if __name__ == '__main__':
    unittest.main()
