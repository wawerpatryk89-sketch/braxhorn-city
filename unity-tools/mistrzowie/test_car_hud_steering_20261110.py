"""Owner 10.11 12:41 (APK 37): "nie ma żadnego hamulca ręcznego, żaden się przycisk nie pokazuje" and
"gwałtownie skręca nagle". Read-only gates for the A1 car HUD button and the smoothed, grip-limited steering."""
from pathlib import Path
import math
import re
import unittest

ROOT = Path(__file__).resolve().parents[2]
CAR = ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsCar.cs"
HUD = ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsCarHud.cs"
CMD = ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsCarCommands.cs"
TOUCH = ROOT / "unity-city/Assets/Claude/BraxTouchControls.cs"
K = 2.33 / 1.80


def field(src, name):
    return float(re.search(name + r" = ([\d.]+)f", src).group(1))


class CarHudSteeringTests(unittest.TestCase):
    def setUp(self):
        self.car = CAR.read_text(encoding="utf-8")
        self.hud = HUD.read_text(encoding="utf-8")

    def test_city_controls_hide_fight_buttons_in_the_car(self):
        # the reason for the region's own button: R1 routes and draws PUNCH/KICK/JUMP only on foot
        touch = TOUCH.read_text(encoding="utf-8")
        self.assertIn("bool OnFoot => player && !player.vessel && !player.seat && !player.championsCar;", touch)

    def test_handbrake_button_is_added_when_boarding(self):
        self.assertIn("gameObject.AddComponent<BraxChampionsCarHud>().car = this;", self.car)
        self.assertIn("car.HoldHandbrake(.15f)", self.hud)
        self.assertIn("public void HoldHandbrake(float seconds)", self.car)
        self.assertIn("BraxGui.PrzyciskKolowy(", self.hud)
        self.assertTrue((HUD.parent / "BraxChampionsCarHud.cs.meta").exists())

    def test_button_is_a_pictogram_not_text(self):
        for cheap in ("GUI.Label", "BraxGui.Napis", "TextMesh", "GUIStyle"):
            self.assertNotIn(cheap, self.hud)
        self.assertIn("static float Sdf(Vector2 p)", self.hud)

    def test_hud_hides_with_the_menu(self):
        self.assertIn('if (key == "pause") { Paused = !Paused; return; }', CMD.read_text(encoding="utf-8"))
        self.assertIn("!BraxChampionsCarCommands.Paused", self.hud)

    def test_wheel_is_rate_limited_and_curved(self):
        self.assertIn("steerInput = Mathf.MoveTowards(steerInput, shaped, (easing ? steerReturn : steerRate) * dt);", self.car)
        self.assertIn("float yaw = steerInput * maxSteer", self.car)
        rate = field(self.car, "steerRate")
        self.assertTrue(1.8 <= rate <= 3.0, rate)                       # full lock in .33-.55 s, not one frame
        curve, dead = field(self.car, "steerCurve"), field(self.car, "steerDeadZone")
        light = ((.3 - dead) / (1 - dead)) ** curve
        self.assertLess(light, .2)                                      # a light push = a light correction

    def yaw_cap(self, kph):
        """The cap on the turn at kph (deg/s): lowSpeedYawRate up to lowYawKph, maxYawRate from fullYawKph (SmoothStep)."""
        low, full = field(self.car, "lowSpeedYawRate"), field(self.car, "maxYawRate")
        a, b = field(self.car, "lowYawKph"), field(self.car, "fullYawKph")
        t = min(1.0, max(0.0, (kph - a) / (b - a)))
        return low + (full - low) * t * t * (3 - 2 * t)

    def yaw_rate(self, kph, wheelbase=2.7):
        """Full stick at kph (real metres and seconds): the least of the lock's geometry, the tyres' grip and the cap."""
        v = kph / 3.6
        top = 200.0
        lock = field(self.car, "maxSteer") * (1 + (field(self.car, "highSpeedSteerFactor") - 1) * min(1.0, kph / top) ** 2)
        geo = math.degrees(v / wheelbase * math.tan(math.radians(lock)))
        return min(geo, math.degrees(field(self.car, "lateralGrip") / max(.5, v)), self.yaw_cap(kph))

    def test_yaw_rate_never_exceeds_tyre_grip(self):
        self.assertIn("turn = Mathf.Clamp(turn, -maxTurn, maxTurn);", self.car)
        grip = field(self.car, "lateralGrip")
        # owner 23.11 "za słabo skręca przy dużej prędkości": the arcade grip of GTA's cars (was 0.9 g, then 2.0 g);
        # owner 7.12 "przy szybszej musi być trochę bardziej": a little more than 2.0 g, never past 2.4 g
        self.assertTrue(19.6 < grip <= 23.5, grip)
        for kph, max_deg in ((100, 50), (200, 25)):
            v = kph / 3.6 * K
            yaw_rate = math.degrees(grip * K / v)
            self.assertLessEqual(yaw_rate, max_deg, (kph, yaw_rate))   # still no "gwałtownie skręca" (10.11)
        v = 150 / 3.6 * K
        self.assertLess(90 / math.degrees(grip * K / v), 3.8)           # a 90 deg corner at 150 km/h in under 3.8 s
        self.assertGreaterEqual(field(self.car, "highSpeedSteerFactor"), .3)
        # owner 13:00 "bardziej przy wolnej skręca ostro": absolute cap and less lock
        self.assertLessEqual(field(self.car, "maxYawRate"), 60)
        self.assertLessEqual(field(self.car, "maxSteer"), 28)
        self.assertIn("maxTurn = Mathf.Min(maxTurn, yawCap * Mathf.Deg2Rad", self.car)
        self.assertIn("Mathf.InverseLerp(lowYawKph, fullYawKph, SpeedKph)", self.car)
        # APK 37 (no limit): half push at 100 km/h was ~140 deg/s
        wheelbase, max_steer = 2.7 * K, 34.0
        v = 100 / 3.6 * K
        old = math.degrees(v / wheelbase * math.tan(math.radians(.5 * max_steer * (1 - (.84 * .25)))))
        self.assertGreater(old, 100)

    def test_calmer_when_slow_a_little_more_when_fast(self):
        # owner 7.12 (APK 95): "Samochód chyba za bardzo skrętny jest przy wolnej prędkości, a przy szybszej musi być
        # trochę bardziej". Before (26 deg of lock, 50 deg/s flat, 2.0 g): the full-stick turn in deg/s at each speed
        def before(kph):
            v = kph / 3.6
            lock = 26 * (1 + (.35 - 1) * min(1.0, kph / 200.0) ** 2)
            return min(math.degrees(v / 2.7 * math.tan(math.radians(lock))), math.degrees(19.6 / max(.5, v)), 50.0)
        for kph in (5, 10, 15, 20, 30, 40, 50, 60):                    # slow: less than it was, by a tenth at least
            self.assertLessEqual(self.yaw_rate(kph), before(kph) * .9, kph)
            self.assertGreaterEqual(self.yaw_rate(kph), before(kph) * .7, kph)       # ... and no more than 30 % off
        for kph in (100, 120, 150, 200):                               # fast: a little more, 10-20 %
            self.assertGreaterEqual(self.yaw_rate(kph), before(kph) * 1.10, kph)
            self.assertLessEqual(self.yaw_rate(kph), before(kph) * 1.20, kph)
        # one curve: it never jumps (under 1.5 deg/s per km/h over 20 km/h) and never passes the cap
        for kph in range(20, 200):
            self.assertLess(abs(self.yaw_rate(kph + 1) - self.yaw_rate(kph)), 1.5, kph)
            self.assertLessEqual(self.yaw_rate(kph), field(self.car, "maxYawRate"))
        # the tightest circle (full lock at walking pace) stays a car's: 6-7 m
        r = 2.7 / math.tan(math.radians(field(self.car, "maxSteer")))
        self.assertTrue(6.0 <= r <= 7.0, r)

    def test_boarding_skips_the_door_pull(self):
        # owner 12:59 (IMG_0865): the scissor door lifts by itself - Brax must not mime pulling a hinged door
        # 5.12 (owner, APK 88): only a scissor door or a car without its own door skips the pull; a hinged door opens in the clip
        self.assertIn('p.clips["EnteringCar"].time = skip;', self.car)
        skip = field(self.car, "enterSkipSeconds")
        self.assertTrue(1.5 <= skip <= 2.4, skip)                       # Mixamo Entering Car 5.45 s: door pull ~0-2 s
        self.assertIn("float skip = clip && !zawiasowe ? Mathf.Min(enterSkipSeconds, clip.length * .6f) : 0f;", self.car)
        self.assertIn("Mathf.Clamp(clip.length - skip, .45f, 6f)", self.car)


if __name__ == "__main__":
    unittest.main()
