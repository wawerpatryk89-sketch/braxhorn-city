"""R1. Kontrola otworów podwórzy, brył poza nimi i położenia względem OSM."""
import gzip
import hashlib
import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

import numpy as np
import shapely as sh
from rynek_bdg import dziedzince as dz
from test_r1_kamienice_12_12 import dane


class RynekMapa(unittest.TestCase):
    def test_szpaler_nad_brda_poza_budynkami(self):
        osm = json.loads((dz.TU/'dane/rynek_osm.json').read_text(encoding='utf-8'))
        punkty = json.loads((dz.TU/'gen/rynek_punkty.json').read_text(encoding='utf-8'))
        domy = sh.STRtree([sh.Polygon(b['obrys']).buffer(0) for b in osm['budynki'] if not b['czesc']])
        for x,z,*_ in punkty['drzewa'] + punkty['latarnie']:
            self.assertEqual(len(domy.query(sh.Point(x,z), predicate='within')), 0, (x,z))
        drzewo = sh.Point(167.,-261.)
        self.assertIn([167.,-261.,'duze',-3.], punkty['drzewa'])
        park = next(t for t in osm['tereny'] if t['osm']=='w422809646')
        self.assertTrue(sh.Polygon(park['linia']).contains(drzewo))
        self.assertGreater(min(sh.LineString(u['linia']).distance(drzewo) for u in osm['ulice']
                               if len(u['linia'])>1), 5.)

    def test_podworza_bez_zmian_plyty_mostowej_i_pozostalych_dachow(self):
        q = dz.obrysy(dz.TU)
        opis = json.loads((dz.TU/'gen/rynek_opis.json').read_text(encoding='utf-8'))['budynki']
        grupy = {g:k for k,n in dz.DOMY.items() for g,w in opis.items() if w['nazwa']==n}

        def skan(plik):
            pola = {k:[] for k in q}
            posadzki = {}
            pozostale = hashlib.sha256()
            with gzip.open(plik,'rb') as f:
                mat,siatki = dane(f)
                for g,m,v,i in siatki:
                    k = grupy.get(g.split('#')[0])
                    if g.startswith('podworze_'):
                        self.assertTrue(np.isfinite(v).all())
                        self.assertLess(i.max(),len(v))
                        a = v[i,:3]
                        wektory = np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0])
                        self.assertTrue(np.all((wektory*v[i[:,0],3:6]).sum(axis=1)>0))
                        if m=='kostka':
                            posadzki[g.split('#')[0].split('_')[1]] = wektory[:,1].sum()/2
                    elif k:
                        t = sh.polygons(v[i][:,:,[0,2]])
                        pola[k].extend(t[sh.area(t)>1e-6])
                    else:
                        pozostale.update((g+' '+m).encode())
                        pozostale.update(v.tobytes())
                        pozostale.update(i.tobytes())
            return {k:sh.union_all(t) for k,t in pola.items()},posadzki,pozostale.digest()
        src = dz.TU/'gen/rynek.bin'
        with TemporaryDirectory() as tmp:
            cel = Path(tmp)/'podworza.bin'
            dz.przygotuj(cel=cel)
            self.assertEqual(cel.with_suffix('.sha256').read_text(), hashlib.sha256(src.read_bytes()).hexdigest())
            przed,_,a = skan(src)
            po,plac,b = skan(cel)
            self.assertEqual(a,b)
            self.assertEqual(plac.keys(), q.keys())
            for k,p in q.items():
                self.assertAlmostEqual(plac[k],p.area,delta=.001)
                self.assertLess(po[k].intersection(p).area,.001)
                self.assertLess(przed[k].difference(p).symmetric_difference(po[k]).area,.001)


if __name__=='__main__':
    unittest.main()
