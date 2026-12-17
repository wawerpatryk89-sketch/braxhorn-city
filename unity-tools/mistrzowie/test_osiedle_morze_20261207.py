"""X1130. Nowe posesje zamiast drugiej kopii osiedla z północy."""
import itertools
import json
from pathlib import Path
import struct
import unittest

import layout
from wille_x1130 import POSESJE, elementy
from shapely.geometry import box

assets = Path(__file__).resolve().parents[2]/"unity-city/Assets"
editor = assets/"Editor/Mistrzowie"
models = assets/"Braxhorn/WilleNabrzeze"

class X1130(unittest.TestCase):
    def test_wjazdy(self):
        self.assertEqual(len(POSESJE), 6)
        self.assertIn(("WILLA3",1140.,-3.,1140.,10.), layout.DRIVE_MOUTHS)
        self.assertEqual(sum(m[0]=="OSIEDLE_POLNOC" for m in layout.DRIVE_MOUTHS),1)
        self.assertFalse(any(m[0]=="OSIEDLE_MORZE" for m in layout.DRIVE_MOUTHS))
        for (_,gate,path),(mouth,cuts) in zip(POSESJE,elementy()):
            self.assertEqual(layout.DRIVE_MOUTHS.count(mouth),1)
            self.assertEqual((mouth[2]+mouth[4])/2,gate)
            self.assertGreaterEqual(mouth[4]-mouth[2]-2*layout.DRIVE_MOUTH_R,6)
            self.assertIn((1147.,path-.85,7.,1.70),cuts)
            self.assertTrue(all(r in layout.MOUTH_CUTS for r in cuts))
            for _,x,z,axis in layout.BUS_STOPS+layout.TRAM_STOPS:
                if x==1130 and axis=="z":
                    self.assertGreater(abs(gate-z), (25 if any(b[2]==z and b[1]==x for b in layout.TRAM_STOPS) else 16.075)+6.5)
    def test_wykroje_bez_pokrycia(self):
        def shape(v):
            x,z,w,d=v
            return box(x,z,x+w,z+d)
        allcuts=list(layout.MOUTH_CUTS)
        new=[cut for _,cuts in elementy() for cut in cuts]
        for c in new:allcuts.remove(c)
        self.assertEqual(len(new),36)
        self.assertAlmostEqual(sum(map(lambda q:shape(q).area,new)),21515.4)
        for a,b in itertools.chain(itertools.combinations(new,2),itertools.product(new,allcuts)):
            self.assertLess(shape(a).intersection(shape(b)).area,1e-6)
        self.assertTrue(all(not shape(q).contains(box(1140.1,212,1146.9,213)) for q in new+allcuts))
    def test_modele(self):
        for n in range(1,7):
            name=f'V{n:02d}'
            with (models/(name+'.glb')).open('rb') as f:
                magic,version,size,l,tag=struct.unpack('<4sIII4s',f.read(20))
                self.assertEqual((magic,version,tag),(b'glTF',2,b'JSON'))
                g=json.loads(f.read(l))
                self.assertEqual(f.seek(0,2),size)
            nodes=[t.get('name') for t in g['nodes']]
            data=json.loads((models/(name+'.json')).read_text())
            self.assertEqual(len(data['moves']),14)
            for key in ['TV_GAME','MUSIC_GAME']+[s['node'] for s in data['moves']]:
                self.assertEqual(nodes.count(key),1,key)
            self.assertTrue(all(b['sx']>0 and b['sy']>0 and b['sz']>0 for b in data['boxes']))
            points=json.loads((models/(name+'_Home.json')).read_text())['points']
            self.assertTrue({'GateA','GarageA','Television','Couch'} <= {a['id'] for a in points})
    def test_sektory(self):
        s=(editor/'BraxChampionsPodzial.cs').read_text()
        self.assertNotIn('Mistrzowie_Dom_Morze_',s)
        for i in range(1,7):
            self.assertEqual(s.count(f'"Mistrzowie_X1130_V{i:02}"'),1)
        b=(editor/'BraxChampionsBuildings.cs').read_text()
        self.assertIn('BraxChampionsOsiedlePolnoc.Zbuduj(null)',b)
        self.assertNotIn('BraxChampionsOsiedleMorze.Zbuduj',b)
        self.assertEqual(b.count('BraxChampionsWilleX1130.Zjazdy()'),1)
        self.assertEqual(b.count('BraxChampionsWilleX1130.Wstaw(nr)'),1)
        for file in ('BraxChampionsPostep.cs','BraxChampionsBuild.cs'):
            self.assertNotIn('dociskOsiedleMorze',(editor/file).read_text())

    def test_teren_przy_basenach(self):
        import math
        from shapely.geometry import Polygon
        src=(editor/"BraxChampionsHorizon.cs").read_text()
        self.assertIn('BrzegX1130(ch,k,i00,i10,i01)',src)
        self.assertIn('BrzegX1130(ch,k,i01,i10,i11)',src)
        def point(i,j):
            r=560*(10000/560)**(i/80)
            a=math.tau*j/320
            return 600+r*math.cos(a),250+r*math.sin(a)
        cells=[]
        for i,j in itertools.product(range(20),range(-25,60)):
            pts=[point(i+x,j+y) for x,y in ((0,0),(0,1),(1,0),(1,1))]
            if all(x<1200 and z<1000 for x,z in pts):continue
            x,z=pts[0]
            for group in ((0,1,2),(2,1,3)):
                face=Polygon([pts[k] for k in group])
                if 1135<x<1250 and 63<z<961 and min(a for a,b in pts)<1199.75:
                    face=face.intersection(box(1199.75,-500,10000,10000))
                cells.append(face)
        for i,(cz,_,_) in enumerate(POSESJE,1):
            data=json.loads((models/f'V{i:02d}.json').read_text())
            base=min(data['boxes'],key=lambda b:b['y'])
            self.assertLess(base['y'],-1)
            x=1154-base['z']
            z=cz+base['x']
            a,b=base['sz']/2,base['sx']/2
            pool=box(x-a,z-b,x+a,z+b)
            self.assertFalse(any(f.intersects(pool) for f in cells))
