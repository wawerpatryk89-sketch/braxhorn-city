"""Camp #57 camera source contracts. Not evidence of a rendered Unity frame."""
import unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[3]/"unity-city/Assets"
def src(p): return (ROOT/p).read_text(encoding="utf-8")
class Camera57(unittest.TestCase):
    def test_rig_alignment_crosschecks_both_support_feet_against_anatomy(self):
        s=src("Oboz/BraxObozZawodnik.cs")
        gait=src("Oboz/BraxObozCyklKroku.cs")
        for token in ("mixamorigLeftArm","mixamorigRightArm","BraxObozCyklKroku.Measure","gracz.transform.forward"):
            self.assertIn(token,s)
        for token in ("Vector3.Cross(side.normalized, Vector3.up)","Vector3.SignedAngle(heading, target, Vector3.up)","Vector3.Angle(leftAxis, heading) < 35f","Vector3.Angle(rightAxis, heading) < 35f","parent.InverseTransformDirection(worldForward)"):
            self.assertIn(token,gait)
        self.assertNotIn("stopy[i]-stopy[i+1]",s)
    def test_free_camera_and_station_return(self):
        s=src("BraxGymPlayer.cs")
        self.assertIn("yaw=KrokZaPlecy(yaw,Mathf.Atan2(-fw.x,-fw.z)*Mathf.Rad2Deg,dt)",s)
        self.assertIn("distance=BraxKameraStandard.Pieszo",s)
        self.assertNotIn("if(ruchy!=null&&joyHeld)",s)
        self.assertIn("camNear=-1f;camPrevOk=false;lastLook=-99f;joyHeld=false",s)
        self.assertIn("else if(kameraGruszki)",s)
        self.assertNotIn("moveDir=przod*Mathf.Max",s)
    def test_city_free_look_and_station_touch_release(self):
        self.assertIn("yaw+=dYaw;pitch=Mathf.Clamp(pitch+dPitch,-32f,70f);lastLook=Time.unscaledTime;",src("BraxGymPlayer.cs"))
        self.assertIn("if (BezJoysticka) { if (joyId >= 0) Stop(); joyId = lookId = -1; }",src("Claude/BraxTouchControls.cs"))
    def test_ring_owns_near_plane(self):
        self.assertIn("if (helper && !helper.enabled) return;",src("Oboz/BraxObozGrafika.cs"))
if __name__=="__main__": unittest.main()
