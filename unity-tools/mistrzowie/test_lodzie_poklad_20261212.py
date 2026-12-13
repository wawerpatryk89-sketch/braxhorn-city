"""#115: real marina dimensions and source-level player/boat input contracts. No Unity invocation."""
import math
from pathlib import Path
import re
import unittest

from port_layout import BERTHS, PIERS

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"


def source(path):
    return (A / path).read_text(encoding="utf-8")


H = source("Editor/Mistrzowie/BraxChampionsHarbour.cs")
Y = source("Editor/Mistrzowie/BraxChampionsHarbourJachty02.cs")
V = source("Claude/BraxVessel.cs")
W = source("Mistrzowie/BraxChampionsWater.cs")
T = source("Claude/BraxTeksty.cs")
BODY = source("Editor/Mistrzowie/BraxChampionsExplorer.cs")
K = 2.33 / 1.80


def number(s, pattern):
    match = re.search(pattern, s)
    if not match:
        raise ValueError(pattern)
    return float(match[1])


def variants(s, name):
    start = s.index(name + "=\n")
    return re.findall(r'\("(\w+)","\w*"\)', s[start:s.index("};", start)])


class Poklad(unittest.TestCase):
    def test_all_twenty_new_craft_have_a_supported_stern_and_a_way_back(self):
        ms, ys = variants(H, "Motorowki"), variants(Y, "Jachty")
        self.assertEqual((len(ms), len(ys)), (10, 15))
        self.assertEqual((ms.count("riva"), ys.count("stary")), (2, 3))
        self.assertEqual(ms[1], "racer")  # L02 on film 13141
        for src in (H, Y):
            self.assertEqual(src.count("Platforma02(osprzet,bay,vessel,pierY);"), 1)
            self.assertIn(".Concat(osprzet.GetComponentsInChildren<Renderer>(true))", src)
        self.assertIn("v.waterBoard=v.waterLadder=v.pokladChodzony=v.sterZRufy=true", H)
        self.assertIn("step.center=center*K;step.size=size*K;", H)
        self.assertIn("vessel.waterBoard = vessel.waterLadder = vessel.pokladChodzony = true;", H)
        self.assertIn("vessel.waterBoard = vessel.waterLadder = true;", source("Editor/Mistrzowie/BraxChampionsJacht.cs"))

    def test_platform_edge_ladder_and_shore_access_against_port_layout(self):
        # Use conservative hull envelopes for all motorboat and yacht positions.
        platform = H[H.index("static void Platforma02"):H.index("static void DrabinkaRufowa")]
        length = number(platform, r"glebokosc=([.\d]+)f")
        setback = number(platform, r"odsuniecie=([.\d]+)f")
        margin = number(platform, r"glebokosc\+odsuniecie\+([.\d]+)f-wolne")
        motor_limit = number((ROOT / "unity-tools/mistrzowie/motorowki/motorowki_02.py").read_text(), r"DLUGOSC_MAX = ([.\d]+)")
        radius = number(BODY, r"body.radius = ([.\d]+)f") / K
        sites = 0
        for berth in BERTHS:
            if berth["kind"] not in ("motorboat", "yacht"):
                continue
            sites += 1
            motor = berth["kind"] == "motorboat"
            pier = next(p for p in PIERS if p["id"] == berth["dock"])
            spine = next(p for p in PIERS if p["id"] == ("MOTOR_MAIN_PONTOON" if motor else "YACHT_MAIN_SPINE"))
            sign = 1 if berth["yaw"] == 90 else -1
            pier_face = spine["x"] + (spine["w"] if sign == 1 else 0)
            for size in ([motor_limit, 8.5, 7] if motor else [24, 36, 40.33]):
                gap = berth["length"] / 2 + (.8 if motor else 1) - size / 2
                shift = max(0, length + setback + margin - gap)
                ladder = berth["x"] + sign * (shift - size / 2 - length - setback)
                self.assertGreaterEqual(sign * (ladder - pier_face) + 1e-6, margin, berth["id"])
                self.assertGreaterEqual(abs(berth["z"] - pier["z"] - pier["d"] / 2) - pier["d"] / 2, 3.3 / 2)
            for coord, dim, index in (("x", "w", "accessX"), ("z", "d", "accessZ")):
                delta = berth[index] - pier[coord]
                self.assertGreater(min(delta, pier[dim] - delta), radius)
        self.assertEqual(sites, 25)

    def test_free_capsule_at_helm_exit_and_after_ladder(self):
        platform = H[H.index("static void Platforma02"):H.index("static void DrabinkaRufowa")]
        length = number(platform, r"glebokosc=([.\d]+)f")
        width = number(platform, r"v.width/K,([.\d]+)f")
        radius = number(BODY, r"body.radius = ([.\d]+)f") + number(BODY, r"body.skinWidth = ([.\d]+)f")
        x = number(platform, r"lip=new Vector3\(-([.\d]+)f")
        exit_x = number(platform, r"wyjscie=new Vector3\(([.\d]+)f")
        exit_z = number(platform, r"wys,lip.z\+([.\d]+)f")
        stand = number(platform, r"wGlabPlatformy=([.\d]+)f")
        away = number(platform, r"odsuniecie=([.\d]+)f")
        for lateral, depth in [(x, stand), (-x, stand), (exit_x, exit_z)]:
            self.assertGreater(K * (width / 2 - abs(lateral)), radius)
            self.assertGreater(K * min(depth, length - depth), radius)
            self.assertLess(K * (depth + away), number(W, r"d.z > ([.\d]+)f"))
        self.assertLess((x - exit_x) * K, number(W, r"Mathf.Abs\(d.x\) > ([.\d]+)f"))

    def test_stop_release_walk_then_choose_dive_or_steer(self):
        self.assertIn('if (waterBoard && Mathf.Abs(speed)>PredkoscPostoju)', V)
        self.assertIn('if (pokladChodzony) { Wstan(); return true; }', V)
        leave = V[V.index("void Wstan()"):V.index("static void ZdejmijJazde")]
        for change in ('p.MoveInput("0,0")', 'p.body.enabled = true', 'p.vessel = null', 'speed = yawVel = side = pitchS = rollS = heave = 0f'):
            self.assertIn(change, leave)
        self.assertNotIn("WaterDive", leave)
        self.assertIn("PodpartaLodz() == v", W)
        self.assertIn('if (deck && key == "action" && DoSteru(picked)) { picked.Board(player); return true; }', W)
        self.assertIn("if (deck && Pomost(picked, out var stopy))", W)
        self.assertIn("if (deck && DoSteru(picked) && !OtwartaWoda(picked, lip, transform.position)) return true;", W)
        self.assertIn('Begin(deck ? "WaterDive" : "WaterEdge");', W)
        self.assertIn('Begin(ladder ? "WaterLadder" : "WaterPull")', W)
        self.assertIn('else if (phase == "WaterLadder") Begin("WaterPull")', W)
        self.assertIn('player.FinishWaterAction(false);', W)
        for text in ("ZATRZYMAJ ŁÓDŹ", "PUŚĆ STER", "SKOCZ NA GŁÓWKĘ", "ZEJDŹ NA POMOST", "WEJDŹ PO DRABINCE"):
            self.assertIn('"' + text + '"', W + V)
            self.assertIn('"' + text + '"', T)

    def test_surface_lift_converges_without_overshoot_in_both_swim_modes(self):
        self.assertIn("if (BraxChampionsPodWoda.Glebokosc > 0f) return Wypor(taflaLubCel, y, h);", W)
        height = number(BODY, r"body.height = ([.\d]+)f")
        swim, tread = [float(x) for x in re.search(r'IsPlaying\("WaterSwim"\) \? ([.\d]+)f : ([.\d]+)f', W).groups()]
        for reserve in (swim, tread):
            target = reserve * height
            for fps in (10, 15, 30, 60, 120):
                level = -.37
                for _ in range(fps):
                    dy = min(3.6 / fps, (target - level) * (1 - math.exp(-15 / fps)))
                    level += dy
                    self.assertLessEqual(level, target + 1e-6)
                self.assertGreater(level, .10)  # maximum open sea swell in ChampionsMorze.shader
                self.assertAlmostEqual(level, target, delta=.001)


if __name__ == "__main__":
    unittest.main()
