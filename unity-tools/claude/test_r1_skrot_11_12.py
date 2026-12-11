"""Regresje zakresu R1. Geometria w metrach, dane z tych samych plików BYD2, które otwiera Unity."""
import gzip
import json
import struct
import unittest
from pathlib import Path
import sys
import hashlib
import numpy as np
from PIL import Image
from shapely import affinity, geometry

T = Path(__file__).resolve().parent
sys.path[:0] = [str(T/'osiedle_bdg'), str(T/'rynek_bdg')]
from drogi_korytarz import dojazdy_parkingow
import szew_drog
import plac_zachowany
import zaulek


def siatki(plik, wybierz):
    with gzip.open(plik, 'rb') as f:
        def n():
            return struct.unpack('<I', f.read(4))[0]
        def txt():
            return f.read(n()).decode('utf-8')
        assert f.read(4) == b'BYD2'
        pal = json.loads(txt())['materialy']
        for _ in range(n()):
            g, m = txt(), txt()
            nv, ni = n(), n()
            if wybierz(g.split('#')[0], m):
                v = np.frombuffer(f.read(nv*56), '<f4').reshape(nv,14)
                i = np.frombuffer(f.read(ni*4), '<u4').reshape(-1,3)
                yield g, m, pal[m], v, i
            else:
                f.seek(nv*56+ni*4, 1)


class SkrotR1(unittest.TestCase):
    def test_parking_z_dojazdem_i_przeszkoda(self):
        box=geometry.box
        droga=box(0,0,45,6); parking=box(13,11,26,26)
        okno=box(-10,-10,60,44)
        jezdnia,p,wj=dojazdy_parkingow(droga,parking,okno,geometry.Polygon())
        self.assertEqual(len(wj),1)
        self.assertTrue(droga.intersects(wj[0]) and parking.intersects(wj[0]))
        self.assertAlmostEqual(jezdnia.union(p).area, droga.union(parking).union(wj[0]).area)
        self.assertLess(jezdnia.intersection(p).area,.000001)
        self.assertTrue(jezdnia.union(p).buffer(-.95).geom_type=='Polygon')
        _,p,wj=dojazdy_parkingow(droga,parking,okno,box(0,7,40,9))
        self.assertTrue(p.is_empty and not wj)

    def test_dwa_uklady_te_same_polaczenia(self):
        a=affinity.translate(szew_drog.pas(True),szew_drog.DX,szew_drog.DZ)
        self.assertLess(a.symmetric_difference(szew_drog.pas()).area,.000001)
        for x in (-266.34,-206.94,-192.09,10.76,234.0):
            self.assertTrue(a.buffer(-.9).covers(geometry.Point(x,szew_drog.Z)))

    def test_plac_materialy_i_interpolacja(self):
        strefa,materialy=plac_zachowany.odczyt()
        self.assertGreater(strefa.area,9000)
        self.assertTrue({'rynek_plyty','rynek_braz','rynek_bruk','rynek_pas_jasny','pz_plyty','krawoznik'} <= materialy.keys())
        v=np.zeros((3,14),dtype='<f4');v[:,0]=[0,2,0];v[:,2]=[0,0,2]
        v[:,1]=v[:,0]*.1+v[:,2]*.2;v[:,10]=v[:,0]/2;v[:,11]=v[:,2]/2
        i=np.array([[0,1,2]],dtype='<u4')
        area=[]
        for w in (True,False):
            a,j=plac_zachowany.podziel(v,i,geometry.box(-1,-1,.75,3),w)
            self.assertTrue(np.allclose(a[:,1],a[:,0]*.1+a[:,2]*.2))
            self.assertTrue(np.allclose(a[:,10:12],a[:,[0,2]]/2))
            area.append(sum(geometry.Polygon(tr).area for tr in a[:,[0,2]][j]))
        self.assertAlmostEqual(sum(area),2.0)

    def test_wiezowce_i_beczka_w_eksporcie(self):
        src=T.parents[1]/'unity-city/Assets/Source/Claude/Bydgoszcz'
        nazwy={'tynk_'+x for x in ('28a','30a','32a','34a')}|{'szczyt_'+x for x in ('28a','30a','32a','34a')}
        odczytane=set();ogien=0
        for g,m,mat,v,i in siatki(T/'osiedle_bdg/gen/osiedle.bin',lambda g,m:m in nazwy or m=='ogien_beczki'):
            self.assertTrue(np.isfinite(v).all() and i.max()<len(v))
            if m=='ogien_beczki':
                self.assertEqual(len(i),2)
                self.assertAlmostEqual(float(np.mean(v[:,0])),zaulek.BECZKA[0],places=3)
                self.assertTrue(zaulek.PLAC.contains(geometry.Point(*zaulek.BECZKA)))
                ogien+=1
                continue
            odczytane.add(m)
            self.assertGreater(np.ptp(v[:,12]),.1)
            self.assertGreater(np.ptp(v[:,13]),.1)
            with Image.open(src/mat['brud_uv2']) as im:
                self.assertLess(im.getextrema()[0],225)
                self.assertEqual(im.getpixel((0,im.height-1)),255)
        self.assertEqual(odczytane,nazwy);self.assertEqual(ogien,1)

    def test_tram_stadion_i_akcje(self):
        r=T/'rynek_bdg/gen';o=T/'osiedle_bdg/gen'
        def dane(p):return json.loads(p.read_bytes())
        punkty=dane(r/'rynek_tramwaj_t2.json')
        self.assertTrue(punkty);self.assertEqual(dane(r/'rynek_opis.json')['teren']['tramwaj_t2']['przystankow'],5)
        for p,wzor in ((r/'rynek_tramwaj_t2.json','59e6d7ea281f4315b579f1bad9e741c95d92836921cf7fafd97c7f6c5c45f233'),(r/'rynek_akcje.json','1cbac6ce7f2aa9b1e9e389ed89070bc8f5f645565947e3b22465dd3167eddec6'),(o/'osiedle_akcje.json','a1dc5d298f93930104174a50301be4c8483949d262ce1111e786ce66733d4026')):
            self.assertEqual(hashlib.sha256(p.read_bytes()).hexdigest(),wzor)
        opis=dane(o/'osiedle_opis.json')
        self.assertEqual(opis['stadion']['park_maszyn']['boksow'],25)
        self.assertEqual(set(opis['wiezowce']),{'28a','30a','32a','34a'})

    def test_asfalt_na_szesciu_stykach_w_gotowej_geometrii(self):
        from shapely import unary_union
        xs=(-266.34,-206.94,-192.09,10.76,130.83,235.03)
        def przekroje(dzielnica, dx, dz, strona):
            z=szew_drog.Z-dz+strona*.06
            linia=geometry.LineString([(-440-dx,z),(255-dx,z)])
            odc=[]
            for g,m,mat,v,i in siatki(T/(dzielnica+'_bdg')/'gen'/(dzielnica+'.bin'),
                                       lambda g,m:g=='teren' and m in ('asfalt','linia_biala')):
                if m=='asfalt': self.assertEqual(mat['tex'],'clean_asphalt')
                xy=v[:,[0,2]][i]
                for tr in xy[(xy[:,:,1].min(axis=1)<=z)&(xy[:,:,1].max(axis=1)>=z)]:
                    a=geometry.Polygon(tr)
                    if a.area<.000001:continue
                    r=a.intersection(linia)
                    if r.length>.000001:odc.append(affinity.translate(r,xoff=dx,yoff=-z))
            return unary_union(odc)
        a=przekroje('osiedle',szew_drog.DX,szew_drog.DZ,-1)
        b=przekroje('rynek',0,0,1)
        obie=a.intersection(b)
        for x in xs:
            r=obie.intersection(geometry.LineString([(x-6,0),(x+6,0)]))
            zlaczone=unary_union(r.buffer(.001,cap_style=2))
            self.assertGreater(max((p.bounds[2]-p.bounds[0] for p in getattr(zlaczone,'geoms',[zlaczone]) if not p.is_empty), default=0),2.4,x)
