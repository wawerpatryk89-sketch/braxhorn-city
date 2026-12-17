"""Właściciel 8.12.2026 22:03: "Na pewno trzeba uwzględnić tak, latarnie światła, znaki na ulicach."

Sprawdzane: D-6 przy każdej zebrze bez świateł, po prawej każdego kierunku, przed zebrą, licem do nadjeżdżających, z dala od
latarni; przy zebrach ze światłami D-6 nie ma; D-18 przy obu parkingach promenady; wzory pobiera znaki_pl.py w buildzie
(nie w repo, domena publiczna), znaki stawia BraxZnakiPL z miasta R1 (wywołany, nie zmieniony). Nic nie było uruchomione w Unity."""
import math
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "unity-tools/mistrzowie"
sys.path.insert(0, str(TOOLS))
import latarnie_ulic as LU  # noqa: E402
import promenade_layout as P  # noqa: E402
import sygnalizacja_ulic as S  # noqa: E402
import znaki_ulic as Z  # noqa: E402

INF = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsInfrastructure.cs").read_text(encoding="utf-8")
GEN = (TOOLS / "build_infrastructure.py").read_text(encoding="utf-8")
FETCH = (TOOLS / "znaki_pl.py").read_text(encoding="utf-8")
WF = (ROOT / ".github/workflows/mistrzowie-apk.yml").read_text(encoding="utf-8")


class Znaki(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.cr = LU.crossings_from_layout()
        cls.js = S.junctions(cls.cr)
        cls.z = Z.signs(cls.cr, cls.js, P.PARKINGS)

    def test_d6_przy_zebrach_bez_swiatel(self):
        d6 = [s for s in self.z if s['typy'] == ['D-6']]
        bez = len(self.cr) - sum(len(j['approaches']) for j in self.js)
        self.assertEqual(bez, 15)
        self.assertEqual(len(d6), 2 * bez)
        swiatla = {(j['x'] - a['dx'] * 22, j['z'] - a['dz'] * 22) for j in self.js for a in j['approaches']}
        for s in d6:
            # the zebra it stands before: SIGN_BEFORE back along its face, SIGN_SIDE to the left of the traffic
            f = (s['fx'], s['fz'])
            d = (-f[0], -f[1])
            r = (d[1], -d[0])
            zx = s['x'] + d[0] * Z.SIGN_BEFORE - r[0] * Z.SIGN_SIDE
            zz = s['z'] + d[1] * Z.SIGN_BEFORE - r[1] * Z.SIGN_SIDE
            self.assertTrue(any(abs(zx - a) < 1e-3 and abs(zz - b) < 1e-3 for a, b, _ in self.cr), (s, zx, zz))
            self.assertNotIn((round(zx), round(zz)), {(round(a), round(b)) for a, b in swiatla})

    def test_za_rampa_na_chodniku(self):
        self.assertGreater(Z.SIGN_BEFORE, 2.5 + .5)                      # past the dropped kerb's ramp
        self.assertTrue(10.18 + .3 < Z.SIGN_SIDE < 13.0)                 # behind the kerb, before the tactile strip
        lamps = LU.street_lamps(self.cr)
        for s in self.z:
            self.assertGreater(min(math.dist((s['x'], s['z']), (l['x'], l['z'])) for l in lamps), 1.5)

    def test_d18_przy_parkingach(self):
        d18 = [s for s in self.z if s['typy'] == ['D-18']]
        self.assertEqual(len(d18), len(P.PARKINGS)+2)
        self.assertEqual([(s["x"],s["z"]) for s in d18[-2:]],[(880,924.4),(1040,924.4)])
        for s, p in zip(d18, P.PARKINGS):
            self.assertLess(s['x'], p['driveX0'])
            self.assertEqual((s['fx'], s['fz']), (-1, 0))

    def test_build_i_unity(self):
        self.assertIn("sign_list=road_signs(crossings,signal_list,PROM_PARKINGS,ground.zone)", GEN)
        self.assertIn("roadSigns=sign_list,", GEN)
        self.assertIn("public RoadSign[] roadSigns;", INF)
        self.assertIn("BraxZnakiPL.Slup(g,", INF)
        self.assertIn("DO POPRAWKI ZNAKI:", INF)
        self.assertIn('KODY = ["D-6", "D-18"]', FETCH)
        self.assertIn('DIR = ROOT / "unity-city/Assets/Source/Claude/PolyHaven/znaki_pl"', FETCH)
        self.assertIn("python3 unity-tools/mistrzowie/znaki_pl.py ||", WF)
        # after the estate's sources (the same folder tree), before Unity
        self.assertLess(WF.index("unity-tools/claude/fetch_osiedle.py"), WF.index("unity-tools/mistrzowie/znaki_pl.py"))


if __name__ == "__main__":
    unittest.main()
