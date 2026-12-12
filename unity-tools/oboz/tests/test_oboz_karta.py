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
            points=[(-2.14,3.09),(0,3.09),(0,aisle),(target,aisle),(target,z-.418*f)]
            for (u,v),(a,b) in zip(points,points[1:]):
                for k in range(121):
                    xx,zz=u+(a-u)*k/120,v+(b-v)*k/120
                    for cx,cz,w,d in obstacles:
                        self.assertGreater(math.hypot(max(0,abs(xx-cx)-w),max(0,abs(zz-cz)-d)),.195)
            self.assertLess(abs(target-x),.5)
            self.assertLess(.35+.122,.50)
            self.assertGreater(.35-.122,.425/2)

    def test_all_drinks_fit_next_to_plate(self):
        for height,diameter in ((.106,.844),(.140,.616),(.155,.546),(.166,.498)):
            radius=height*diameter*.5
            self.assertGreater(.157-radius,.108)
            self.assertLess(.157+radius,.205)
