"""Camp pad partner: source regression only, not a Unity/device test."""
from pathlib import Path
import unittest
A=Path(__file__).resolve().parents[3]/"unity-city/Assets/Oboz"
class PartnerApproach(unittest.TestCase):
    def test_partner_does_not_retreat_inside_approach_zone(self):
        s=(A/"BraxObozTarcze.cs").read_text(encoding="utf-8")
        self.assertIn("float targetDistance=actual;",s)
        self.assertIn("if(actual>maximum) targetDistance=nominal;",s)
        self.assertIn("else if(actual<minimum) targetDistance=minimum;",s)
        self.assertNotIn("Vector3.SignedAngle(radial,desired",s)
        self.assertIn("Quaternion.LookRotation(doBraxa,Vector3.up)",s)
    def test_unreachable_arm_target_not_forced(self):
        s=(A/"BraxObozTarcze.cs").read_text(encoding="utf-8")
        self.assertIn("if(fromShoulder.magnitude>reach*.88f)",s)
        self.assertIn("w=shoulder+fromShoulder.normalized*reach*.88f",s)
        self.assertNotIn('if (cel.rola != "cel") k[0].localRotation',s)
    def test_partner_pad_pose_uses_original_clip(self):
        s=(A/"BraxObozNyxa.cs").read_text(encoding="utf-8").split("void PozaNaLapach(float dt)",1)[1]
        method=s.split("public void UstawNaMacie",1)[0]
        self.assertIn("data.clip.SampleAnimation",method)
        self.assertNotIn("zegar.",method)
        self.assertNotIn("CombatRules",method)
if __name__=="__main__": unittest.main()
