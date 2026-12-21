"""Regresje kierunku chodu, niezależne od dostępu do oryginalnych modeli."""
import json
import math
from pathlib import Path
import unittest

ASSETS = Path(__file__).resolve().parents[2] / 'unity-city/Assets'


def read(path):
    return (ASSETS / path).read_text(encoding='utf-8')


class Kierunek(unittest.TestCase):
    def test_t11_skret_przed_krokiem(self):
        self.assertIn('p2.skretPrzedKrokiem = true;', read('Editor/Mistrzowie/BraxChampionsPostacie.cs'))
        kod = read('Claude/Runtime/BraxPieszy.cs')
        marsz = kod[kod.index('void Idz('):kod.index('bool NaPrzejsciu(')]
        self.assertIn('if (skretPrzedKrokiem)', marsz)
        self.assertLess(marsz.index('Quaternion.Angle(transform.rotation, celObrotu) > 4f'),
                        marsz.index('transform.position + dir * krok'))
        self.assertIn('else Obroc(dir, dt, 6f);', marsz)

    def test_mma_zachowuje_os_minus_z(self):
        kod = read('Mistrzowie/MMA/BraxMmaTravel.cs')
        self.assertIn('Quaternion.LookRotation(delta*(-1))', kod)
        stop = kod.index('Vector3.Dot(a.node.localRotation*Vector3.back,flat.normalized)<.1f')
        self.assertLess(kod.index('routeSpeed=0;', stop), kod.index('float amount=dt*routeSpeed;'))
        self.assertLess(kod.index('float amount=dt*routeSpeed;'), kod.index('MoveAthlete(id+3'))

    def test_luca_wstrzymuje_krok_i_wozek_podczas_obrotu(self):
        kod = read('Braxhorn/PlazaV3/Unity/BraxPlaza.cs')
        self.assertIn('bool stepping=StepVendor();', kod)
        self.assertIn('outbound||changingPost||walkOffset>0||blocked?0:Roll()', kod)
        self.assertIn('stepping?"Spacer":"Postoj"', kod)
        self.assertIn('!changingPost&&walkOffset>=WalkLength', kod)
        self.assertLess(kod.index('Quaternion.Angle(vendor.rotation,goal)>4f)return false;'),
                        kod.index('changingPost=step;'))
        self.assertIn('WalkPosition(next)-WalkPosition(walkOffset)', kod)

    def test_dojscie_do_lady_powrot_i_zmiana_klienta(self):
        dane = json.loads(read('Braxhorn/PlazaV3/Dane/Wozek.json'))
        punkty = {p['kind']: p for p in dane['anchors']}
        a, b = punkty['push'], punkty['vendor']
        x, _, z = a['pos']
        u, _, v = b['pos']
        self.assertAlmostEqual(a['yaw']+90, 0)
        path = []
        arc = [0.]
        for i in range(49):
            t = i/48
            s = 1-t
            p = (x*s**3 + 3*(x+.03)*s*s*t + 3*(u+.82)*s*t*t + u*t**3,
                 z*s**3 + 3*(z+1.08)*s*s*t + 3*(v+.02)*s*t*t + v*t**3)
            if i:
                arc.append(arc[-1]+math.dist(p, path[-1]))
            path.append(p)

        def point(d):
            i = next(k for k in range(1,49) if arc[k]>=d)
            t = (d-arc[i-1])/(arc[i]-arc[i-1])
            return [s+(e-s)*t for s,e in zip(path[i-1],path[i])]

        for fps in (15, 30, 60, 120):
            angle, d = a['yaw'], 0
            for target in (arc[-1], 0, .6, 0, arc[-1], .45, arc[-1], 0):
                for step in range(fps*6):
                    if d == target:
                        break
                    nd = d+max(-1.05/fps, min(1.05/fps, target-d))
                    if abs(nd-target)<1e-8:
                        nd = target
                    dx, dz = [n-p for n,p in zip(point(nd),point(d))]
                    yaw = math.degrees(math.atan2(dx, dz))
                    turn = (yaw-angle+180)%360-180
                    angle += max(-420/fps,min(420/fps,turn))
                    if abs((yaw-angle+180)%360-180)>4:
                        continue
                    self.assertGreater(math.cos(math.radians(yaw-angle)), .997)
                    d = nd
                self.assertEqual(d, target)
                if d in (0,arc[-1]):
                    angle = (a if d==0 else b)['yaw']


if __name__ == '__main__':
    unittest.main()
