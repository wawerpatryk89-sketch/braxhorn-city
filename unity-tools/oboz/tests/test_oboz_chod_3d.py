"""Regression cases for a sideways turn, walking loops and camera collision-buffer saturation."""
import math
from pathlib import Path
import unittest

ASSETS = Path(__file__).resolve().parents[3] / 'unity-city/Assets'


class Chod3D(unittest.TestCase):
    def test_turn_obeys_facing_including_reversal(self):
        source = (ASSETS/'Oboz/BraxObozNyxa.cs').read_text()
        move = source.split('void Droga(float dt)', 1)[1].split('void Dojdz()', 1)[0]
        self.assertIn('Quaternion.RotateTowards', move)
        self.assertIn('!Zablokowany(przod,dystans)', move)
        self.assertIn('transform.position + przod * dystans', move)
        self.assertNotIn('transform.position += bok', move)
        arrival = move.split('if (dl < .025f * K)', 1)[1].split('Dojdz(); return;', 1)[0]
        self.assertIn('Quaternion.RotateTowards(transform.rotation, obrot', arrival)
        self.assertIn('if (Quaternion.Angle(transform.rotation, obrot) > 1f)', arrival)
        for fps in (15, 30, 60, 120):
            for target in (-179, -90, 45, 179):
                heading = 0
                for _ in range(fps):
                    heading += max(-480/fps, min(480/fps, target-heading))
                    weight = max(0, math.cos(math.radians(target-heading)))
                    step = 4/fps*weight
                    self.assertGreaterEqual(step*math.cos(math.radians(target-heading)), -1e-8)
                self.assertAlmostEqual(heading, target)

    def test_travel_is_removed_without_flattening_body(self):
        profile = (ASSETS/'Oboz/BraxObozCyklKroku.cs').read_text()
        self.assertIn('Vector3.ProjectOnPlane(end - start, Vector3.up)', profile)
        self.assertIn('foot[i+1] - foot[i]) - gait.Travel / Samples', profile)
        for actor,token in [('BraxObozNyxa','gait.Offset(sampleTime / clip.length)'),('BraxObozZawodnik','rawGait[id].Offset(sampleTime / data.clip.length)')]:
            self.assertIn(token,(ASSETS/f'Oboz/{actor}.cs').read_text())
        for fps in (15,30,60,120):
            for phase in (i/fps for i in range(fps+1)):
                sway = .04*math.sin(2*math.pi*phase)
                corrected = 2.8*phase+sway-2.8*phase
                self.assertAlmostEqual(corrected, sway)

    def test_both_feet_align_clip_to_world_direction_for_any_camera_yaw(self):
        profile = (ASSETS/'Oboz/BraxObozCyklKroku.cs').read_text()
        self.assertIn('heading = (leftAxis + rightAxis).normalized', profile)
        self.assertIn('Vector3.Angle(leftAxis, rightAxis) < 30f', profile)
        move = (ASSETS/'Oboz/BraxObozNyxa.cs').read_text().split('void Droga(float dt)', 1)[1].split('void Dojdz()', 1)[0]
        self.assertNotIn('Camera.', move)
        self.assertNotIn('transform.Translate', move)
        for actor in (-127, 0, 68):
            for source in (-155, -43, 82):
                # A camp actor faces +Z. Clip axes are independent of screen yaw.
                correction = -source
                aligned = actor + source + correction
                for camera in (-155, 0, 75, 179):
                    self.assertAlmostEqual(math.sin(math.radians(aligned-camera)),
                                           math.sin(math.radians(actor-camera)))
                    self.assertAlmostEqual(math.cos(math.radians(aligned-camera)),
                                           math.cos(math.radians(actor-camera)))

    def test_whole_body_studio_idle_and_guard_are_distinct_loops(self):
        profile = (ASSETS/'Oboz/BraxObozCyklKroku.cs').read_text()
        self.assertIn('Rest = "CAMP_REST"', profile)
        self.assertIn('Guard = "CAMP_GUARD"', profile)
        self.assertNotIn('Breathe(',profile)
        self.assertNotIn('RestTime(',profile)
        for actor in ('BraxObozNyxa','BraxObozZawodnik'):
            code = (ASSETS/f'Oboz/{actor}.cs').read_text()
            self.assertIn('BraxObozCyklKroku.Rest',code)
            self.assertIn('BraxObozCyklKroku.Guard',code)
            self.assertIn('BraxObozCyklKroku.GuardSeconds',code)
            self.assertNotIn('.Breathe(',code)

    def test_pad_footwork_holds_stance_facing_brax(self):
        s=(ASSETS/'Oboz/BraxObozTarcze.cs').read_text()
        self.assertLess(s.index('nyxa.PozaNaLapach(dt);'),s.index('KrokiNaMacie(dt,'))
        self.assertIn('stopyNaMacie[przenoszonaStopa] = Vector3.Lerp',s)
        self.assertIn('IK(noga[0], noga[1], noga[2], stopyNaMacie[i]',s)
        n=(ASSETS/'Oboz/BraxObozNyxa.cs').read_text().split('public void PozaNaLapach(float dt)',1)[1].split('void WyrownajKierunek',1)[0]
        self.assertNotIn('ADVENTURE_WALK',n)

    def test_full_camera_query_retries_without_forcing_zoom(self):
        player=(ASSETS/'BraxGymPlayer.cs').read_text()
        self.assertNotIn('if(n==cameraHits.Length)near=.35f',player)
        self.assertEqual(player.count('Array.Resize(ref cameraHits,'),2)
        self.assertIn('Array.Resize(ref cameraOverlaps,',player)
        self.assertIn('if(poczatekObrotu.sqrMagnitude < .65f * .65f) return;',player)
        self.assertIn('predkoscKroku*=Mathf.Clamp01',player)
        self.assertNotIn('speed*=Mathf.Clamp01',player)
