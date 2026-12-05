"""Camp pad partner: source regression only, not a Unity/device test."""
from pathlib import Path
import unittest
A=Path(__file__).resolve().parents[3]/"unity-city/Assets/Oboz"
class PartnerApproach(unittest.TestCase):
    def test_partner_recovers_calibrated_distance_with_bounded_turn(self):
        s=(A/"BraxObozTarcze.cs").read_text(encoding="utf-8")
        self.assertIn("float targetDistance=actual;",s)
        self.assertIn("if(Mathf.Abs(actual-nominal)>.045f*K)targetDistance=nominal;",s)
        self.assertIn("Vector3.SignedAngle(dir,przod,Vector3.up)",s)
        self.assertIn("Mathf.Clamp(angle,-120f*Mathf.Max(0f,dt),120f*Mathf.Max(0f,dt))",s)
        self.assertIn("Physics.CapsuleCast",s)
        self.assertIn("Vector3.MoveTowards(kotwicaNyxy",s)
        self.assertIn("Quaternion.LookRotation(doBraxa,Vector3.up)",s)
    def test_unreachable_arm_target_not_forced(self):
        s=(A/"BraxObozTarcze.cs").read_text(encoding="utf-8")
        self.assertIn("if(d>reach*.96f||d<Mathf.Abs(upper-lower)+.015f*K)return false;",s)
        self.assertIn("return Vector3.Distance(knuckle.position,grip)<=.025f*K;",s)
        self.assertIn("arm[0].localRotation=a;arm[1].localRotation=b;arm[2].localRotation=h;return false;",s)
        self.assertIn("gripOK=l&&r",s)
        self.assertNotIn('if (cel.rola != "cel") k[0].localRotation',s)
    def test_partner_pad_pose_uses_original_clip(self):
        s=(A/"BraxObozNyxa.cs").read_text(encoding="utf-8").split("void PozaNaLapach(float dt)",1)[1]
        method=s.split("public void UstawNaMacie",1)[0]
        self.assertIn("data.clip.SampleAnimation",method)
        self.assertNotIn("zegar.",method)
        self.assertNotIn("CombatRules",method)
if __name__=="__main__": unittest.main()
