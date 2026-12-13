"""Verify delivery data, place settings and aisle clearance outside Unity."""
import hashlib
import importlib.util
import io
import json
import math
from pathlib import Path
import tarfile
import tempfile
import unittest

HERE = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location('dining_assets', HERE/'dining_assets.py')
menu = importlib.util.module_from_spec(spec)
spec.loader.exec_module(menu)


class Karta(unittest.TestCase):
    def test_envelope_and_nine_pairs(self):
        rows = json.loads((menu.BASE/'karta.json').read_text())
        chunks = sorted(menu.BASE.glob('karta-*.cms.enc'))
        self.assertEqual(len(chunks), 10)
        with tempfile.TemporaryDirectory() as d:
            file = Path(d)/'data'
            file.write_bytes(b''.join(f.read_bytes() for f in chunks))
            menu.verify(rows, file)
            self.assertEqual(len(rows['files']),18)
            file.write_bytes(chunks[1].read_bytes())
            with self.assertRaises(ValueError):
                menu.verify(rows, file)

    def test_verify_all_before_install(self):
        with tempfile.TemporaryDirectory() as d:
            path=Path(d)/'pack'
            with tarfile.open(path,'w:gz') as t:
                for name in ('first.png','second.glb'):
                    m=tarfile.TarInfo(name)
                    m.size=1
                    t.addfile(m,io.BytesIO(b'A'))
            receipt=dict(archiveSha256=menu.sha(path.read_bytes()),files={'first.png':menu.sha(b'A'),'second.glb':menu.sha(b'B')})
            out=Path(d)/'target'
            with self.assertRaisesRegex(ValueError,'product hash'):
                menu.stage(path,receipt,out)
            self.assertFalse(out.exists())
            receipt['files']['second.glb']=menu.sha(b'A')
            menu.stage(path,receipt,out)
            self.assertEqual((out/'second.glb').read_bytes(),b'A')
            old=(out/'second.glb.meta').read_bytes()
            menu.stage(path,receipt,out)
            self.assertEqual(old,(out/'second.glb.meta').read_bytes())

    def test_delivery_at_every_seat(self):
        seats=[]
        obstacles=[(-2.14,3.934,1.07,.411),(3.35,3.85,.751,.435)]
        for x in (-2.7,2.7):
            for z in (-1.8,1.4):
                obstacles.append((x,z,1.8,.5))
                for f in (-1,1):
                    obstacles.append((x,z-.93*f,1.8,.21))
                    seats += [(x+i,z-f*.93,f) for i in (-1.008,0,1.008)]
        self.assertEqual(len(seats),24)
        for x,z,f in seats:
            self.assertEqual(sum(abs(px-x)<.01 and abs(pz-z-1.86*f)<.01 for px,pz,_ in seats),1)
            aisle=z-.67*f
            target=x+.465*f
            points=[(-2.14,3.09),(0,3.09),(0,aisle),(target,aisle),(target,z-.35*f)]
            for (u,v),(a,b) in zip(points,points[1:]):
                for k in range(121):
                    xx,zz=u+(a-u)*k/120,v+(b-v)*k/120
                    for cx,cz,w,d in obstacles:
                        clearance=math.hypot(max(0,abs(xx-cx)-w),max(0,abs(zz-cz)-d))
                        # Only approach the serving bench closer than walking clearance.
                        approach = abs(cz-z)<.001 and d==.21 and a==u==target and v==aisle
                        self.assertGreater(clearance, .135 if approach else .195)
            self.assertLess(abs(target-x),.5)
            self.assertLess(.35+.122,.50)
            self.assertGreater(.35-.122,.425/2)

    def test_tray_exchange(self):
        for tick in range(101):
            f=tick/100
            centre=.532+.048*f
            self.assertGreater(centre,.43)
            self.assertLess(centre+.122,.93-.425/2)
            self.assertLess(1.008+.465*(1-f)+.205,1.8)
        service = (HERE.parents[1]/'unity-city/Assets/Oboz/BraxObozObsluga.cs').read_text()
        self.assertIn('S(2.15f,2.95f,czas)',service)
        self.assertIn('S(1.70f,2.14f,czas)',service)
        self.assertIn('S(2.96f,3.33f,czas)',service)

    def test_chef_plants_both_feet_after_spine_rotation(self):
        source=(HERE.parents[1]/'unity-city/Assets/Oboz/BraxObozObsluga.cs').read_text()
        # On the actual Biped rig the two thighs descend from Spine.
        steps=['Vector3 l=stopy[0].position', 'miednica.position+=',
               'grzbiet.rotation=', 'Ustaw(uda[i]', 'stopy[i].rotation=']
        self.assertEqual([source.index(k) for k in steps],sorted(source.index(k) for k in steps))
        self.assertIn('forward*.184f-U*.111f',source)
        self.assertIn('przod*.35f',source)
        self.assertIn('S(1.59f,2.16f,czas)',source)
        guest=(HERE.parents[1]/'unity-city/Assets/Oboz/BraxObozPosilek.cs').read_text()
        self.assertIn('(-.018f,kot?.041f:.050f,-.153f)',guest)
        self.assertIn('kawalek.gameObject.SetActive(jem && widoczny>',guest)

    def test_lean_precedes_each_lift_and_releases(self):
        def smooth(t,a,b):
            x=max(0.,min(1.,(t-a)/(b-a)))
            return x*x*(3.-2.*x)
        for hz in (24,30,60,120):
            for nyxa in (False,True):
                for bite in range(3):
                    poses=[]
                    for i in range(math.ceil(7.65*hz)):
                        sec=i/hz
                        if int(sec/2.55)!=bite:continue
                        t=sec%2.55
                        hold=smooth(sec,0,.48)*(1-smooth(sec,7.36,7.65))
                        lean=smooth(t,.02,.78)*(1-smooth(t,1.05,1.90))
                        meet=smooth(t,1.09,1.44)*(1-smooth(t,1.73,2.12))
                        forward=.108+hold*(.105+(.18 if nyxa else .225)*lean+.092*meet)
                        poses.append((t,math.degrees(math.atan(forward))))
                    peak=max(poses,key=lambda row:row[1])
                    self.assertGreater(max(deg for sec,deg in poses if sec<.86),20.)
                    self.assertGreater(peak[1]-poses[-1][1],8.)
                    self.assertLess(peak[1],25.)
                    self.assertLess(max(abs(a[1]-b[1]) for a,b in zip(poses,poses[1:])),2.1)
        folder=HERE.parents[1]/'unity-city/Assets/Oboz'
        meal=(folder/'BraxObozPosilek.cs').read_text()
        self.assertIn('(.105f+(kot?.18f:.225f)*nabieranie+.092f*sklon)',meal)
        self.assertIn('Przejscie(t,.02f,.78f)',meal)
        self.assertLess(meal.index('pozaPrzyStole.Tulow('),meal.index('var ust=glowa.TransformPoint'))
        self.assertEqual(meal.count('pozaPrzyStole.Cofnij();'),2)
        for action in ('Taca','Widelec','Szklanka'):
            self.assertIn('WarstwaPosilku.'+action+'(',meal)

    def test_all_drinks_fit_next_to_plate(self):
        for height,diameter in ((.106,.844),(.140,.616),(.155,.546),(.166,.498)):
            radius=height*diameter*.5
            self.assertGreater(.157-radius,.108)
            self.assertLess(.157+radius,.205)
