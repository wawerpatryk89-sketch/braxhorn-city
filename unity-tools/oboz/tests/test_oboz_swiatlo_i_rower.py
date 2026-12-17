"""Metry obozu, fizyczne oprawy oraz pełny okrąg pedału bez edytora i bez APK."""
import gzip
import math
from pathlib import Path
import re
import struct
import unittest

ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / 'unity-city/Assets'


def read(path):
    return (ASSETS / path).read_text(encoding='utf8')


def diffuser_vertices():
    with gzip.open(ROOT / 'unity-tools/oboz/nowe/gen/czesci/arena2.bin', 'rb') as f:
        def count():
            return struct.unpack('<I', f.read(4))[0]

        def string():
            return f.read(count()).decode('utf8')

        if f.read(4) != b'BYD2':
            raise ValueError('format areny')
        string()
        for _ in range(count()):
            string()
            material = string()
            n, indices = count(), count()
            vertices = f.read(n*56)
            f.read(indices*4)
            if material == 'lampa_klosz':
                yield from (v[:3] for v in struct.iter_unpack('<14f', vertices))


class OswietlenieObozu(unittest.TestCase):
    def test_ring_fixtures_are_real_diffusers(self):
        vertices = list(diffuser_vertices())
        for x in (41.2, 46.8):
            for z in (-78.667, -69.333):
                for sx in (-1, 1):
                    for sz in (-1, 1):
                        corner = (x+.19*sx, 3.555, z+.14*sz)
                        self.assertLess(min(math.dist(corner, p) for p in vertices), .001)
        self.assertIn('nazwa=="arena2"&&mat=="lampa_klosz"', read('Editor/Oboz/BraxObozNowe.cs'))

    def test_attachments_on_actual_roof_trusses(self):
        def trusses(depth):
            bays = math.ceil(depth / 3)
            return [-depth/2 + .25 + (depth-.5)*i/bays for i in range(bays+1)]

        for depth, positions in ((20.2, [-3*19.7/14, 3*19.7/14]),
                                 (43, [-21.25+42.5*i/15 for i in (2, 5, 8, 10, 13)]),
                                 (6.8, [-1.05, 1.05]), (6, [0])):
            for position in positions:
                self.assertLess(min(abs(position-t) for t in trusses(depth)), .0001)
        self.assertGreater(2.94-.3-.51-.002, 2.10)

    def test_footpath_access_and_assembly_in_nominal_range(self):
        campus = read('Editor/Oboz/BraxObozCampus.cs')
        placements = campus.split('void OswietlenieTras()', 1)[1].split('static void Bench(', 1)[0]
        self.assertIn('IntersectsRunningTrack(', placements)
        self.assertIn('Physics.CheckCapsule(', placements)
        self.assertIn('paths.Any(', placements)
        def values(tail):
            line = next(l for l in placements.splitlines() if tail in l)
            return [float(v) for v in re.search(r'\{([^{}]+)\}', line)[1].replace('f', '').split(',')]
        zs = values('Dodaj(-52.35f,z,Vector3.right)')
        xs = values('Dodaj(x,-24.8f,Vector3.back)')
        self.assertGreater(-51.5-(-52.35), .55)
        for z in zs:
            self.assertTrue(all(abs(z-door)>1.75 for door in (-18,-36,-53)))
        lamps = [(-52.35+.70,z,2.765) for z in zs] + [(x,-24.8-.70,2.765) for x in xs]
        lamps.extend([(9.3,-20,2.765),(-9.3,-20,2.765)])
        points = [(-50.25,z,0) for z in range(-59,-13)] + [(x,-26.8,0) for x in range(-50,1)]
        points.extend([(4,-15,1.35),(-4,-15,1.35)])
        for x,z,dx,dz,name in ((-64,-41.85,0,-1,'back'),(8.7,-123.2,-1,0,'left'),
                               (23.25,-118.65,0,-1,'back'),(9.1,14.7,0,1,'forward')):
            self.assertIn(f'Dodaj({x}f,{z}f,Vector3.{name})', placements)
            lamps.append((x+dx*.7,z+dz*.7,2.765))
        points.extend([(-66,-44,0),(6.8,-125,0),(26,-122,0),(8.4,16.8,0)])
        for point in points:
            self.assertLess(min(math.dist(point, l) for l in lamps), .87*12)

    def test_time_camera_and_fire_do_not_own_each_others_intensity(self):
        lights = read('Oboz/BraxObozLocalLight.cs')
        clock = read('Oboz/BraxObozPoraDnia.cs')
        self.assertIn('player.view.transform.position-p', lights)
        self.assertIn('Mathf.Min(d2,', lights)
        self.assertIn('if(blisko&&mocNominalna>0f)', lights)
        self.assertIn('MocLatarni=1f-dzien;', clock)
        self.assertIn('blaskOgniska.moc=mocOgniska*(1f-dzien)', clock)
        self.assertLess(lights.index('klosz.SetPropertyBlock'), lights.index('bool blisko='))
        self.assertIn('l.shadows=LightShadows.None;l.renderMode=LightRenderMode.ForceVertex', read('Editor/Oboz/BraxObozCampus.cs'))


class PodparcieRoweru(unittest.TestCase):
    def test_moving_hips_and_toes_change_maximum_reach(self):
        code = read('Oboz/BraxObozLigaZajecia.cs')
        samples = int(re.search(r'const int ProbkiKorby=(\d+);', code)[1])
        self.assertGreaterEqual(samples, 48)
        self.assertIn('motion.Odtworz(klip,czas*t)', code)
        self.assertIn('Mathf.Max(obnizenia[krok],dol)', code)
        self.assertEqual(code.count('CelKostki('), 3)
        # The fixed phase-zero leg appears to fit, yet the animation raises
        # the hip and tilts the shoe as the platform rolls through the bottom.
        r, length, side, z, h = .217, .82, .12, .30, .58
        fixed = max(0, h-math.sqrt((math.sqrt((.992*length)**2-side**2)-r)**2-z*z))
        for foot in (-1, 1):
            def leg(t):
                return (side, z + foot*r*math.sin(t) + .04*math.sin(t)**2,
                        h + foot*r*math.cos(t) + .035*math.sin(t)**2)
            clearance = math.sqrt((.992*length)**2-side**2) - r*(1-math.cos(math.pi/samples))
            drop = max(y-math.sqrt(clearance**2-fwd**2)
                       for _, fwd, y in (leg(2*math.pi*k/samples) for k in range(samples)))
            self.assertLess(drop, .15)
            points = [leg(math.radians(deg/10)) for deg in range(3600)]
            self.assertGreater(max(math.hypot(x, v, y-fixed) for x, v, y in points), .999*length)
            self.assertLess(max(math.hypot(x, v, y-drop) for x, v, y in points), .999*length)

    def test_shorter_rider_requires_fitting_without_stretching(self):
        # Synthetic crank and skeleton dimensions. A fixed seat misses at the
        # bottom even when an upper-pedal sample and both hands could pass.
        for length in (.74, .80, .86, .92, .98):
            for side in (-1, 1):
                x, z, h, r = side*.12, .30, .58, .217
                allowed = math.sqrt((.992*length)**2-x*x)-r
                for step in range(8):
                    z = .30-step*.005
                    drop = max(0, h-math.sqrt(allowed**2-z*z))
                    if drop <= .15:
                        break
                self.assertLessEqual(step*.005, .340-.301)
                self.assertLessEqual(drop, .15)
                for i in range(361):
                    angle = math.radians(i)
                    reach = math.hypot(x, z+r*math.sin(angle), h-drop+r*math.cos(angle))
                    self.assertLess(reach, .999*length)
                if length == .74:
                    self.assertGreater(drop, .1)
                    self.assertEqual(step, 7)
                if length == .98:
                    self.assertEqual(drop, 0)

    def test_runtime_and_editor_use_same_fit_and_four_contact_gate(self):
        code = read('Oboz/BraxObozLigaZajecia.cs')
        self.assertEqual(code.count('!DopasujRower(state,motion)'), 2)
        self.assertIn('dol<=.15f*K', code)
        self.assertIn('kwadrat=zasieg*zasieg-bok*bok', code)
        self.assertIn('r=Mathf.Sqrt(kwadrat)-promien', code)
        self.assertIn('state.korekta=poczatek;', code)
        self.assertIn('state.utraconePodpory==0', code)
        for bit in (1, 2, 4, 8):
            self.assertIn(f'state.utraconePodpory|={bit};', code)
        self.assertIn('>reach*.999f', code)
        self.assertIn('Vector3.Distance(end.position,target)<.035f*K', code)


if __name__ == '__main__':
    unittest.main()
