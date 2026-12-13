"""Ship dive, camp grips, rope return and deck plan. Source/kinematics checks without Unity."""
import json
import math
from pathlib import Path
import re
import unittest

TOOLS = Path(__file__).resolve().parent
A = TOOLS.parents[1] / "unity-city/Assets"


def read(file):
    return (A / file).read_text(encoding="utf-8")


def number(src, expr):
    return float(re.search(expr, src)[1])


WATER = read("Mistrzowie/BraxChampionsWater.cs")
ROPE = read("Mistrzowie/BraxLinaStatku.cs")
SHIP = read("Mistrzowie/BraxRejsStatku.cs")
DECK = read("Editor/Mistrzowie/BraxChampionsHarbourLina.cs")
BUILD = read("Editor/Mistrzowie/BraxChampionsHarbourWycieczkowce02.cs")
TRAP = read("Editor/Mistrzowie/BraxChampionsHarbourTrap.cs")
BODY = read("Editor/Mistrzowie/BraxChampionsExplorer.cs")
HUD = read("Claude/BraxTouchControls.cs")
TEXT = read("Claude/BraxTeksty.cs")
K = number(read("Editor/Claude/BraxClaudeOsiedleWspolne14.cs"), r"WzrostBraxa = ([.\d]+)f") / 1.80
HEIGHTS = tuple(map(float, re.search(r"yTrap=divina\?([\d.]+)f:([\d.]+)f", BUILD).groups()))
RADIUS = number(BODY, r"body.radius = ([.\d]+)f")
SKIN = number(BODY, r"body.skinWidth = ([.\d]+)f")
LENGTH = number(DECK, r"dl = ([.\d]+)f")
WIDTH = 2 * number(DECK, r"pol = ([.\d]+)f")
REACH = .73460104  # shorter arm, original Brax at .024, shoulder to wrist


def smooth(x):
    t = min(1, max(0, x))
    return t*t*(3-2*t)


class LinaStatku(unittest.TestCase):
    def test_two_ships_both_sides_and_plan_arrival(self):
        self.assertEqual(HEIGHTS, (9.58, 5.93))
        self.assertIn("LinaRatunkowa(root,nazwa,progPokladu,naMorze);", BUILD)
        self.assertIn("lina.podest = podest", DECK)
        self.assertIn("lina.chwyt = top * k", DECK)
        self.assertIn("SetStaticEditorFlags(r.gameObject, 0)", DECK)
        self.assertIn("new Cel(\"rejs.lina\"", TRAP)
        bridge = number(BUILD, r"koniec=rejs.polSzerokosci\+([.\d]+)f")
        target = number(TRAP, r"rejs.polSzerokosci\+([.\d]+)f")
        zone = number(ROPE, r"tutaj.z < -([.\d]+)f\*l.metrow")
        exit_at = number(ROPE, r"Podloga => .*?0,0,-([.\d]+)f")
        for side in (-1, 1):
            point = side*target
            lip = side*(bridge+LENGTH)
            for depth in (side*(lip-point), exit_at):
                self.assertTrue(0 < depth < zone < LENGTH)
                self.assertGreater(K*min(depth, LENGTH-depth, WIDTH/2-.1), RADIUS+SKIN)
        self.assertIn("l.podest.Raycast", ROPE)
        self.assertIn("WolneWyjscie(gracz.body)", ROPE)
        self.assertIn("WolnyChwyt(p)", ROPE)

    def test_reaches_water_from_both_heights_using_original_clip_velocity(self):
        measurements = json.loads((TOOLS/"plywanie_odbior_20261205.json").read_text())
        clip = next(c for c in measurements["clips"] if c["name"] == "WaterDive")
        duration = clip["seconds"]
        points = [(float(x), float(y)) for x, y in
                  re.findall(r"new Vector2\(([\d.]+)f, (-?[\d.]+)f\)", WATER)]
        self.assertEqual(len(points), 21)
        x0, y0 = points[-1]
        vx = (x0 - points[-2][0]) / (.05*duration)
        vy = (y0 - points[-2][1]) / (.05*duration)
        self.assertLess(vy, 0)
        g = number(ROPE, r"Grawitacja = ([.\d]+)f")
        under = number(ROPE, r"Zanurzenie = ([.\d]+)f")
        self.assertIn("BraxChampionsWater.DiveTravel(.95f)", ROPE)
        self.assertIn("woda.Obszar.Contains(koniecSkoku)", ROPE)
        self.assertIn("Physics.CheckBox", ROPE)
        self.assertIn("gracz.body.Move", ROPE)
        for deck in HEIGHTS:
            h = K*deck + SKIN + y0 + under
            airborne = 2*h / (math.sqrt(vy**2+2*g*h)-vy)
            self.assertGreater(airborne, 0)
            self.assertAlmostEqual(K*deck+SKIN+y0+vy*airborne-g*airborne**2/2, -under)
            for step_back in (0, .86, 2.45):
                run = x0 + vx*airborne - step_back*K
                self.assertGreater(run, RADIUS+SKIN)
                self.assertLess(run, 32*K)
                for x, y in points:
                    if y < 0 and x > 2:
                        self.assertGreater(x - step_back*K, RADIUS+SKIN)

    def test_camp_hand_over_hand_pull_reaches_the_cleat_without_skipping(self):
        self.assertIn("2f*.39f*zasieg", ROPE)
        self.assertIn("S((t-i*.5f)/.24f)", ROPE)
        self.assertIn("IK(strona.udo,strona.lydka,strona.stopa", ROPE)
        self.assertIn("IK(ramie,przedramie,dlon,nadgarstek", ROPE)
        for deck in HEIGHTS:
            cleat = K*(deck+.035)
            bottom = .48
            cycles = math.ceil((cleat-bottom)/(.78*REACH))
            step = (cleat-bottom)/(2*cycles)
            self.assertLessEqual(2*step, .78*REACH)
            prev = None
            for index in range(cycles):
                base = bottom + (2*index-1)*step
                for frame in range(121):
                    t = frame/120
                    grips = [base + step*(i+2*smooth((t-.5*i)/.24)) for i in (0, 1)]
                    # Each release leaves the other hand at its previous world height.
                    if prev:
                        self.assertTrue(any(abs(a-b)<1e-8 for a,b in zip(grips, prev)))
                        self.assertTrue(all(b-1e-7 <= a <= b+.032 for a,b in zip(grips, prev)))
                    shoulder = base + step*(smooth((t-.12)/.36)+smooth((t-.62)/.36)) + .19*REACH
                    self.assertLess(max(abs(y-shoulder) for y in grips), REACH)
                    prev = grips
            self.assertAlmostEqual(max(prev), cleat)

    def test_pausing_reset_and_double_taps(self):
        self.assertIn('if (Busy) return true;', WATER)
        self.assertIn('(!player.Swimming || key == "action")', WATER)
        self.assertIn("lina.Przerwij(); lina = null;", WATER)
        self.assertIn("if (!lina.Krok(dt)) lina = null;", WATER)
        self.assertIn("gracz.body.enabled=true", ROPE)
        self.assertIn("p.FinishWaterAction(doMorza)", ROPE)
        self.assertIn("ochrona=Time.time+", ROPE)
        self.assertIn("gracz.Wstrzymany", ROPE)
        self.assertIn("l.WTrasie", ROPE)
        self.assertIn("BraxLinaStatku.Zajeta(transform)", SHIP)
        self.assertIn("stan!=Stan.Port && stan!=Stan.Kotwica", SHIP)
        self.assertIn("BraxLinaStatku.Drogowskaz(player)", HUD)
        for key in re.findall(r'"(hud\.lina\.[a-z]+)"', ROPE):
            self.assertEqual(TEXT.count('"'+key+'"'), 1)
        for pl in ("SKOCZ NA GŁÓWKĘ", "WEJDŹ PO LINIE"):
            self.assertIn(pl, WATER)
            self.assertIn(pl, TEXT)

    def test_touch_and_pc_plan_keep_camera_and_pause_during_trip(self):
        desktop = read("Mistrzowie/BraxChampionsDesktopInput.cs")
        for src in (HUD, desktop):
            self.assertIn("BraxRejsStatku.Dostepny(player)", src)
            self.assertIn("rejs.OtworzPlan()", src)
            self.assertIn("BraxRejsStatku.Wiezie(player)", src)
            self.assertIn("BraxLinaStatku.NaLinie(player)", src)
        self.assertIn("KeyCode.P)", desktop)
        self.assertIn("planG.Contains(G(p))", HUD)
        self.assertIn('BraxTeksty.T("rejs.plan")', HUD)
        self.assertLess(HUD.index("if (W(p, cMenu"), HUD.index("if (pasazer)"))
        self.assertLess(HUD.index("if (Pasazer) return;"), HUD.index("bool akt = joyId"))
        gap = number(HUD, r"G\(cMenu\).y \+ s\*([.\d]+)f")
        for scale in (.8, 1.0, 1.25):
            self.assertGreater(gap, .036*math.sqrt(scale)*1.6)
            self.assertGreater(gap, .056*(.5+.8)+.008)  # wallet and balance change


if __name__ == "__main__":
    unittest.main()
