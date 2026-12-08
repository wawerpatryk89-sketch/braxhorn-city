"""Właściciel 8.12.2026 22:03: "Na pewno trzeba uwzględnić tak, latarnie światła, znaki na ulicach."

Sprawdzane liczbowo: światła na każdym skrzyżowaniu z co najmniej trzema wlotami (16), na każdym wlocie słup kierowców po prawej
za rampą zebry i słup pieszych po lewej, oba na chodniku miasta, z dala od latarni; linia zatrzymania P-14 na pasach wlotu
(nie na osi, nie na linii krawędziowej, przerwy w liniach pasów, przecięta na szynach); fazy z cyklu miasta (BraxSwiatloDrogowe),
szkła osobno na oś x i z i na ludziki. Nic tu nie było uruchomione w Unity ani na telefonie."""
import math
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "unity-tools/mistrzowie"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
sys.path.insert(0, str(TOOLS))
import layout as L  # noqa: E402
import latarnie_ulic as LU  # noqa: E402
import sygnalizacja_ulic as S  # noqa: E402

SYG = (ED / "BraxChampionsSygnalizacja.cs").read_text(encoding="utf-8")
INF = (ED / "BraxChampionsInfrastructure.cs").read_text(encoding="utf-8")
GEN = (TOOLS / "build_infrastructure.py").read_text(encoding="utf-8")


def c(name, src):
    return float(re.search(r"\b%s\s*=\s*(-?[0-9.]+)f?[,;]" % name, src).group(1))


class Skrzyzowania(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.cr = LU.crossings_from_layout()
        cls.js = S.junctions(cls.cr)

    def test_szesnascie_skrzyzowan(self):
        self.assertEqual(len(self.js), 16)
        self.assertEqual(sum(len(j['approaches']) for j in self.js), 54)
        self.assertEqual(sum(len(j['approaches']) == 4 for j in self.js), 6)
        rogi = {(70, -70), (1130, -70), (70, 935), (1130, 935)}
        self.assertFalse(rogi & {(j['x'], j['z']) for j in self.js})

    def test_prawa_strona_jadacego(self):
        self.assertEqual(S.right((0, 1)), (1, 0))       # northwards: east on the right
        self.assertEqual(S.right((1, 0)), (0, -1))      # eastwards: south on the right
        self.assertEqual(S.right((-1, 0)), (0, 1))
        self.assertEqual(S.right((0, -1)), (-1, 0))

    def test_slupy_za_rampa_przed_latarniami(self):
        lamps = LU.street_lamps(self.cr)
        for j in self.js:
            for a in j['approaches']:
                for p in S.pole_points(j, a):
                    # past the zebra's ramp (22 +- 2.5) and its cheek, behind the kerb (10.18), not in the tactile strip's rows
                    d = (a['dx'], a['dz'])
                    along = abs((p[0] - j['x']) * d[0] + (p[1] - j['z']) * d[1])
                    side = abs((p[0] - j['x']) * d[1] - (p[1] - j['z']) * d[0])
                    self.assertGreater(along, 22 + 2.5 + .5)
                    self.assertTrue(10.18 + .2 < side < 17 - 6)
                    self.assertGreater(min(math.dist(p, (l['x'], l['z'])) for l in lamps), 5)
        self.assertEqual(S.poles_clear(self.js, None), [])

    def test_linia_zatrzymania(self):
        self.assertEqual((S.STOP_ALONG, S.STOP_W), (26.0, .39))
        self.assertTrue(.17 < S.STOP_FROM and S.STOP_TO < 9.70)     # clear of the double centre line and the edge line
        for j in self.js:
            for a in j['approaches']:
                x0, z0, x1, z1 = S.stop_line(j, a)
                d = (a['dx'], a['dz'])
                r = S.right(d)
                cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
                lateral = (cx - j['x']) * r[0] + (cz - j['z']) * r[1]
                self.assertGreater(lateral, 0)                          # on the approach's own lanes
                self.assertAlmostEqual(abs((cx - j['x']) * d[0] + (cz - j['z']) * d[1]), 26.0)
                self.assertAlmostEqual(max(x1 - x0, z1 - z0), S.STOP_TO - S.STOP_FROM)

    def test_generator(self):
        self.assertIn("signal_list=signal_junctions(crossings)", GEN)
        self.assertIn("elif at_stop_line(x,z,axis,2.0):paint_skipped['stopLine']+=2", GEN)
        self.assertIn(" if not stripe.intersects(grooves):\n  mesh.box('paint',((x0+x1)/2,.007,(z0+z1)/2),(x1-x0,.012,z1-z0));continue\n stop_cut+=1", GEN)
        self.assertIn("signals=signal_list,", GEN)


class Unity(unittest.TestCase):
    def test_te_same_liczby(self):
        self.assertEqual(c("PoleAlong", SYG), S.POLE_ALONG)
        self.assertEqual(c("PoleSide", SYG), S.POLE_SIDE)
        self.assertEqual(c("StopAlong", SYG), S.STOP_ALONG)

    def test_z_infrastruktury(self):
        self.assertIn("public SignalJunction[] signals;", INF)
        self.assertIn("BraxChampionsSygnalizacja.Zbuduj(root,d.signals)", INF)
        self.assertIn("DO POPRAWKI SYGNALIZACJA: Infrastructure.json bez skrzyżowań ze światłami", INF)

    def test_fazy_i_szkla(self):
        self.assertIn("var sw = g.gameObject.AddComponent<BraxSwiatloDrogowe>();", SYG)
        for pole in ("czerwoneA", "zolteA", "zieloneA", "czerwoneB", "zolteB", "zieloneB", "pieszyCzerwony", "pieszyZielony"):
            self.assertIn("sw.%s = R(" % pole, SYG)
        self.assertIn("int os = Mathf.Abs(d.x) > .5f ? 0 : 1;", SYG)
        self.assertIn("sw.przesuniecie = Skrzyzowan * PrzesuniecieFazy;", SYG)
        # lit lenses glow, dark ones do not
        for k in ("czerwone", "zolte", "zielone"):
            self.assertRegex(SYG, r'"sygnalizacja_%s_swieci", new Color\([^)]*\), \.2f, 0f, new Color\(' % k)
            self.assertRegex(SYG, r'"sygnalizacja_%s_zgaszone", new Color\([^)]*\), \.2f, 0f\);' % k)

    def test_glowice(self):
        # vehicle heads on the pole and over the lanes, both at the drivers; the walkers' heads look across the road
        self.assertIn("GlowicaPojazdy(b, ramieKon - Vector3.up * M(.6f + .06f), doKierowcow, os, s);", SYG)
        self.assertIn("GlowicaPojazdy(b, P + doKierowcow * (M(.085f) + M(.03f) + M(.205f)) + Vector3.up * M(2.75f), doKierowcow, os, s);", SYG)
        self.assertIn("GlowicaPiesi(b, P - r * (M(.085f) + M(.03f) + M(.2f)) + Vector3.up * M(2.45f), -r, s);", SYG)
        self.assertIn("GlowicaPiesi(b, Q + r * (M(.06f) + M(.03f) + M(.2f)) + Vector3.up * M(2.45f), r, s);", SYG)
        self.assertIn("var ramieKon = P + Vector3.up * M(6.0f) - r * (PoleSide - 5.0f);", SYG)   # the arm ends over the lanes' middle


if __name__ == "__main__":
    unittest.main()
