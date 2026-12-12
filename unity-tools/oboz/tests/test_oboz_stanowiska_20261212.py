"""Camp station geometry and cross-file contracts. No Unity or network required."""
import ast
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / "unity-city/Assets"
CAMP = ASSETS / "Oboz"
EDIT = ASSETS / "Editor/Oboz"
TOOLS = ROOT / "unity-tools/oboz"


def read(name):
    return (CAMP / ("Brax" + name + ".cs")).read_text()


def number(pattern, text):
    return float(re.search(pattern, text).group(1))


class TrainingStations(unittest.TestCase):
    def test_pedal_path_and_bar_share_the_rider_coordinate_frame(self):
        model=(EDIT / "BraxObozSilownia.cs").read_text()
        poses=(TOOLS / "animacje/blender/serie_obozu.py").read_text()
        radius=number(r'up\*math.cos\(a\)\)\*([.\d]+)',poses)
        pedal=number(r'new Vector3\(\.218f\*s,-([.\d]+)f\*s,0\)',model)
        hip=number(r'Hip=([.\d]+)f',model)
        axis=number(r'Axis=P\(([.\d]+)f',model)
        bar=number(r'var bar=P\(([.\d]+)f',model)
        ankle=number(r'front\*\.34 - up\*([.\d]+)',poses)
        hand=number(r'front\*\.79\+up\*([.\d]+)',poses)
        self.assertAlmostEqual(hip+hand,bar)
        for i in range(97):
            for sign in (-1,1):
                angle=math.tau*i/96
                foot=hip-ankle+sign*radius*math.cos(angle)
                top=axis+sign*pedal*math.cos(angle)+.020
                self.assertAlmostEqual(foot-top,.115)
                self.assertGreater(top,.14)
                self.assertAlmostEqual(sign*radius*math.sin(angle),sign*pedal*math.sin(angle))

    def test_tug_contact_indices_cover_all_rings_and_tape(self):
        src=read("ObozProfilLiny")
        rings=int(number(r'Ogon=(\d+)',src))
        half=int(number(r'Pol=(\d+)',src))
        sides=int(number(r'Boki=(\d+)',src))
        count=2*(rings+1+half)+1
        self.assertEqual(len(set([rings,rings+1,count-2-rings,count-1-rings])),4)
        self.assertLess(count*(sides+1),65536)
        self.assertIn("Pierscien=Boki+1",src)
        self.assertIn("siatka.uv=profil.uv", read("ObozPrzeciaganie"))
        self.assertIn("p[Ogon]=tylA;p[N-1-Ogon]=tylB",src)
        self.assertIn("p[Ogon+1]=przodA;p[N-2-Ogon]=przodB",src)
        self.assertIn("siatka.RecalculateBounds()",read("ObozPrzeciaganie"))
        self.assertIn("lina.gameObject.SetActive(widoczna)",read("ObozPrzeciaganie"))

    def test_five_separate_surfaces_and_partner_positions(self):
        source = (TOOLS / "nowe/oboz_nowe.py").read_text()
        mats = source.split("def tarcze(", 1)[1].split("def ", 1)[0]
        offsets = ast.literal_eval(re.search(r"enumerate\((\(.*\))\):", mats).group(1))
        editor = (EDIT / "BraxObozNowe.cs").read_text()
        self.assertEqual(len(offsets), int(number(r"t.maty=new Transform\[(\d+)\]", editor)))
        pads = read("ObozTarcze")
        half = number(r"Abs\(d.x\)<=([.\d]+)f\*K", pads)
        self.assertGreaterEqual(half, 3)
        for i, (x, z) in enumerate(offsets):
            for dx, dz in ((0, 0), (-2.99, 2.99), (2.99, -2.99)):
                self.assertEqual([j for j, (a, b) in enumerate(offsets)
                                  if abs(a-x-dx) <= half and abs(b-z-dz) <= half], [i])
        self.assertIn('wybrana.Find("Partner")', pads)
        interaction = read("ObozNyxa").split("public string Kontekst(Vector3 p)")[-1]
        self.assertIn("stanowiskoTarcz.Wykonaj(p)", interaction)
        self.assertNotIn("walka.Rozpocznij", interaction)

    def test_tug_winning_distance_matches_painted_mat(self):
        world = (TOOLS / "nowe/oboz_nowe.py").read_text().split("def przeciaganie_liny(", 1)[1].split("ZADANIA =", 1)[0]
        stripe = number(r"for x in \(-([.\d]+),", world)
        half = number(r"poczatek = c .*?\[-([.\d]+),", world)
        game = read("Minigra")
        step = number(r"KrokMetry=([.\d]+)f", game)
        limit = int(number(r"Abs\(przewaga\)>=(\d+)", game))
        self.assertAlmostEqual(step * limit, stripe)
        self.assertAlmostEqual(number(r"PolowaLiny=([.\d]+)f", read("ObozPrzeciaganie")), half)
        # Both ends and the whole approach lane must be reachable.
        setup = (EDIT / "BraxObozCwiczeniaBudowa.cs").read_text()
        spacing = number(r"line.right\*\(([.\d]+)f\*i\*K\)", setup)
        reach = number(r"2.35f:([.\d]+)f\)\*BraxObozZawodnik.K", read("ObozTrainingStation"))
        self.assertAlmostEqual(4 * spacing, 2 * half)
        self.assertLess(spacing / 2, reach)

    def test_different_hand_calibration_and_distinct_rigs(self):
        pair = read("ObozPrzeciaganie")
        poses = (TOOLS / "animacje/blender/serie_obozu.py").read_text()
        sockets = re.search(r"socket=([.\d]+) if thick else ([.\d]+)", poses)
        self.assertEqual(tuple(map(float, sockets.groups())),
                         tuple(number(key+r"=([.\d]+)f", pair) for key in ("ChwytBraxa", "ChwytNyxy")))
        export = (TOOLS / "animacje/blender/eksport_oboz.py").read_text()
        self.assertIn("partner_rig, partner_rest, partner_bones=build_rig(partner_rows)", export)
        self.assertIn("OBOZ_PRZECIAGANIE_NYXA.bytes", export)
        self.assertIn("nyxa.ZajmijLine()", pair)
        self.assertIn("nyxa.OddajLine()", pair)
        self.assertIn("para.Zwolnij()", read("ObozRuchStanowiska"))

    def test_tug_underhand_pose_and_unloaded_diameter(self):
        pose = (TOOLS / "animacje/blender/serie_obozu.py").read_text()
        special = pose.split("def rope_stance(", 1)[1].split("def station_pose(", 1)[0]
        self.assertIn("forearm.angle(knuckles)", special)
        self.assertIn("inward.dot(up)", special)
        self.assertIn('rig.point(hand+"Arm")-elbow', special)
        # The front hand must be calibrated with its own glove offset on both rigs.
        match = re.search(r"socket-\(([.0-9]+) if thick and sign==1 else ([.0-9]+)", special)
        for actor, offset in zip(("Braxa","Nyxy"), match.groups()):
            actual = number("LewyChwyt"+actor+"=Chwyt"+actor+r"-([.0-9]+)f", read("ObozPrzeciaganie"))
            self.assertAlmostEqual(actual, float(offset))
        world = (TOOLS / "nowe/oboz_nowe.py").read_text().split("def przeciaganie_liny(", 1)[1]
        radius = number(r"promien = ([.0-9]+)", world)
        self.assertAlmostEqual(radius, number(r"\?\.024f:([.0-9]+)f", read("ObozProfilLiny")))
        self.assertTrue(.100 <= math.tau * radius <= .125)

    def test_belt_speed_changes_are_independent_of_the_thumb(self):
        belt = read("ObozBieznia")
        tick = belt.split("void Tick(", 1)[1].split("void UpdateMonitor(", 1)[0]
        self.assertLess(tick.index("if(czekaNaJoystick)"), tick.index("stageRemaining-=step"))
        self.assertIn("MoveTowards(beltSpeed,targetBeltSpeed,", tick)
        self.assertIn("MoveTowards(runnerSpeed,runnerTarget,", tick)
        tolerance = number(r"PaceTolerance=([.\d]+)f", belt)
        accel = number(r"BeltAcceleration=([.\d]+)f", belt)
        steps = number(r"CeilToInt\(dt/([.\d]+)f", tick)
        # One tick of delay plus rounding to the closest mobile joystick value.
        for fps in (15, 24, 30, 45, 60, 90, 120):
            dt = 1.0 / fps
            self.assertLessEqual(dt/math.ceil(dt/steps), steps)
            for top in (2.5, 4.2, 5.2):
                for i in range(101):
                    speed = i*top/100
                    joy = round((.08+.92*speed/top)*50)/50
                    output = max(0, (joy-.08)/.92)*top
                    self.assertLess(abs(output-speed)+accel*dt, tolerance)
        self.assertIn("if(InTempo)position=Mathf.MoveTowards(position,0f", tick)
        self.assertIn("display.Numbers", belt)

    def test_station_cameras_and_ownership_on_reset(self):
        player = (ASSETS / "BraxGymPlayer.cs").read_text()
        reset = player.split('if(key=="reset")', 1)[1].split('if(key=="run")', 1)[0]
        for handler in ("ObozBieznia", "Minigra", "ObozCwiczenie", "ObozWahadlo"):
            self.assertIn("Brax"+handler+".Przerwij(", reset)
        self.assertIn("walka.Zakoncz()", reset)
        for handler in ("ObozBieznia", "ObozCwiczenie", "ObozRuchStanowiska"):
            self.assertIn("kadr.Show(", read(handler))
        self.assertIn("kadrGruszki.Show(", player)
        self.assertIn("kadrTarcz.Show(", player)
        self.assertIn("player.UstawWidocznoscGracza(false)", read("ObozKadr"))

    def test_sled_travel_grips_and_lane_clearance(self):
        sled = (EDIT / "BraxObozSanie.cs").read_text()
        rig = (TOOLS / "animacje/blender/serie_obozu.py").read_text()
        player = read("ObozRuchStanowiska")
        step = number(r'stride=16\./([.\d]+)', rig)
        distance = number(r'([.\d]+)f\*Mathf.Clamp01\(\(PelneCykleSerii', read("Minigra"))
        cycles = number(r',([0-9]+),"SANIE"\)', read("ObozTrainingStation"))
        self.assertEqual(step, 2 * cycles)
        self.assertEqual(distance, 16)
        self.assertIn("BraxMinigra.MetrySan*K", player)
        post = number(r'float x=([.\d]+)f\*sign', sled)
        self.assertEqual(post, number(r'grip=rig.origin\+side\*\(sign\*([.\d]+)\)\+front', rig))
        height = number(r'front\*\.88\+up\*\(([.\d]+)-rig.origin', rig)
        self.assertTrue(.95 < height < 1.25)
        for hand, socket in zip(("L", "P"), re.search(r'up\*sign,([.\d]+) if sign==1 else ([.\d]+)', rig).groups()):
            self.assertIn(f"chwyt{hand}.Srodek({socket}f)", player)
        start = number(r'new Vector3\(x,.0805f,(-?[.\d]+)f\)', sled)
        self.assertLess(start+distance+1.06, 13)
        self.assertGreater(start-1.6, -13)
        for frame in range(13):
            phase = .5+frame/24
            support = (1.5-2*phase)*(distance/step)
            self.assertAlmostEqual(support+frame/12*(distance/step), distance/(step*2))

    def test_boxes_use_separate_route_and_need_airborne_landing(self):
        boxes = (EDIT / "BraxObozSkrzynie.cs").read_text()
        setup = (EDIT / "BraxObozTrainingStations.cs").read_text()
        self.assertIn('OwnerStationEquipment(t,"step_platform"', setup)
        self.assertIn("BraxObozSkrzynie.Place(t,", setup)
        low, increment = re.search(r'int cm=(\d+)\+i\*(\d+);', boxes).groups()
        self.assertEqual([int(low)+i*int(increment) for i in range(3)], [30,45,60])
        self.assertIn("new Vector3(HalfWidth*2,h,HalfDepth*2)", boxes)
        self.assertIn("at+Vector3.up*h", boxes)
        depth = number(r'HalfDepth=([.\d]+)f', boxes)
        self.assertLess(2.4+1.12+.3, 4.85)
        self.assertGreater(2.4-depth, .45)
        game = read("Minigra")
        self.assertIn("if(wybicie && !gracz.body.isGrounded)lot=true", game)
        self.assertIn("gracz.body.isGrounded && lot && wybicie", game)
        self.assertIn("trasa[punkt].y>.20f && !ladowanie", game)
        self.assertIn("BraxMinigra.StartSkoku()", (ASSETS / "BraxGymPlayer.cs").read_text())

    def test_wave_history_covers_the_whole_line(self):
        waves = read("ObozLinyFalowe")
        size = number(r"Samples=([0-9]+)", waves)
        sec = number(r"Travel=([.\d]+)f", waves)
        freq = number(r"Period=1f/([.\d]+)f", waves)
        self.assertGreater(size, math.ceil(sec*freq)+1)
        self.assertIn("p[0]=hand;p[Count]=end", waves)
        self.assertIn("stacja.liny.Release()", read("ObozRuchStanowiska"))
        self.assertIn("history[0,current]=held?(left.y", waves)
        self.assertIn("history[1,current]=held?(right.y", waves)
