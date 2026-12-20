"""Test the actual E1 meshes and transforms independently of the editor importer."""
import hashlib
import math
from pathlib import Path
import struct
import unittest
from e1_blender.inspect_e1 import inspect

ROOT=Path(__file__).resolve().parents[2]
ED=ROOT/'unity-city/Assets/Editor/Mistrzowie'
RT=ROOT/'unity-city/Assets/Mistrzowie'

class Fala(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.z=inspect()

    def poses(self, zone, prefix):
        return [p for key,(poses,_) in self.z[zone].items() if key.startswith(prefix) for _,p in poses]

    def test_valid_payload(self):
        self.assertEqual(set(self.z),set('01 01B 02 03 04M 05 06 07 08 10 10B 10C'.split()))
        for groups in self.z.values():
            for poses,parts in groups.values():
                for _,pose in poses:
                    self.assertTrue(all(math.isfinite(v) for v in pose))
                    self.assertGreater(pose[3],0)
                    self.assertAlmostEqual(sum(v*v for v in pose[4:7]),1,places=4)
                    self.assertAlmostEqual(sum(v*v for v in pose[7:]),1,places=4)
                    self.assertAlmostEqual(sum(a*b for a,b in zip(pose[4:7],pose[7:])),0,places=4)
                for tier,paint,v,ix in parts:
                    self.assertIn(tier,(0,1,2))
                    self.assertTrue(paint)
                    self.assertLessEqual(len(v)//18,65000)
                    self.assertEqual(len(ix)%6,0)
                    self.assertLess(max(ix.cast('H')),len(v)//18)

    def test_lane_and_scoreboard_alignment(self):
        lanes=sorted(self.poses('01','Moduł / tor'))
        panels=self.poses('01','Tablica /')
        self.assertEqual((len(lanes),len(panels)),(24,48))
        for k,(x,y,z,*_) in enumerate(lanes):
            centre=-57.7+3.48*(.5+k//2)
            self.assertAlmostEqual(x,centre+(-.815 if k%2==0 else .815),places=4)
            self.assertAlmostEqual(y,0)
            self.assertAlmostEqual(z,0)
            for target in [(x,3.325,-16.887),(centre+(-.246 if k%2==0 else .246),.967,-19.58)]:
                self.assertEqual(sum(math.dist(target,p[:3])<.0001 for p in panels),1)
        self.assertEqual(len(self.poses('01','E1 / Twin')),12)

    def test_tables(self):
        tables=self.poses('02','Stół')
        self.assertEqual(len(tables),18)
        self.assertEqual(len(self.poses('02','Lampa /')),18)
        self.assertEqual(len(self.poses('02','Kij klubowy')),72)
        for i in range(6):
            for j in range(3):
                self.assertEqual(sum(math.dist((15.8+i*7.6,0,-8+j*8),p[:3])<.0001 for p in tables),1)

    def test_six_open_pockets_in_playing_surface(self):
        # Shoot seven vertical probes into the top 8 cm of a 9-foot table.
        _,parts=next(value for name,value in self.z['02'].items() if name.startswith('Stół'))
        probes=[(0.,0.)]+[(sx*.665,sz*1.30) for sx in (-1,1) for sz in (-1,1)]+[(-.69,0),(.69,0)]
        hits=set()
        for _,_,raw,ix in parts:
            xyz=[(x/20000,y/20000,z/20000) for x,y,z in struct.iter_unpack('<iii6x',raw)]
            for a,b,c in struct.iter_unpack('<HHH',ix):
                tri=xyz[a],xyz[b],xyz[c]
                if min(q[1] for q in tri)<.765 or max(q[1] for q in tri)>.85: continue
                for k,(x,z) in enumerate(probes):
                    cross=[(v[0]-u[0])*(z-u[2])-(v[2]-u[2])*(x-u[0]) for u,v in zip(tri,tri[1:]+tri[:1])]
                    if (min(cross)>=0 or max(cross)<=0) and abs(sum(cross))>1e-10: hits.add(k)
        self.assertEqual(hits,{0})

    def test_fittings(self):
        self.assertEqual(len(self.poses('03','Automat')),10)
        self.assertEqual(len(self.poses('05','Cymbergaj')),2)
        self.assertEqual(len(self.poses('07','Zaplecze')),12)
        self.assertEqual(len(self.poses('07','Hoker')),25)
        for i,pose in enumerate(sorted(self.poses('07','Hoker'))):
            self.assertAlmostEqual(math.dist(pose[:3],(21.792+1.102*i,0,-18.967)),0,places=4)
        self.assertEqual(len(self.poses('10B','Palma')),9)
        self.assertEqual(len(self.poses('10C','Palma')),12)

    def test_motion_seats_and_local_game(self):
        self.assertEqual(set(self.z['04M']),{'S04M-'+str(i) for i in range(4)})
        for i,(_,parts) in enumerate(self.z['04M'].values()):
            points=[(x/20000,y/20000,z/20000) for _,_,v,_ in parts for x,y,z in struct.iter_unpack('<iii6x',v)]
            self.assertTrue(any(abs(x-(26.5+3.2*i))<.35 and abs(z-22.4)<.9 and y>1.2 for x,y,z in points))
        html=(RT.parent/'StreamingAssets/Mistrzowie/E1Motion.html').read_text()
        for name in ('fight','pilot','watch','exit','seats'):
            self.assertIn('id="'+name+'"',html)
        self.assertIn('#seat-',html)
        self.assertNotRegex(html,r'<script[^>]*\bsrc=')
        self.assertTrue((RT/'BraxChampionsE1Motion.cs.meta').is_file())

    def test_one_generator(self):
        e=(ED/'BraxChampionsE1.cs').read_text()
        payload=Path(__file__).with_name('e1_blender')/'E1Fala.bytes'
        self.assertIn(hashlib.sha256(payload.read_bytes()).hexdigest(), (ED/'BraxChampionsE1Blender.cs').read_text())
        self.assertLess(e.index('data=ReadE1Source()'),e.index('InstallBlender(data)'))
        self.assertEqual(e.count('InstallBlender(data);'),1)
        self.assertLess(e.index('BuildE1(pending)'),e.index('DestroyImmediate(previous)'))
        self.assertIn('previous.name==E1Root',e)
        self.assertIn('DestroyImmediate(pending)',e)
        self.assertNotIn('FrontSigns();',e)
        self.assertNotIn('PocketCasting(',e)
        self.assertNotIn('air_hockey_field',e)
        self.assertTrue((ED/'BraxChampionsE1Blender.cs.meta').is_file())
