"""Source contract: three overhead slip bags, removal before mesh/collider, physical scoring."""
import unittest, json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[3]
class Wahadlo(unittest.TestCase):
    def test_three_bags_not_double_end(self):
        data=json.loads((ROOT/"unity-tools/oboz/nowe/gen/punkty_gra.json").read_text())
        bags=[p for p in data["ruchome"] if p["id"].startswith("wahadlo_")]
        self.assertEqual([p["id"] for p in bags],["wahadlo_0","wahadlo_1","wahadlo_2"])
    def test_geometry_removed_before_collider(self):
        s=(ROOT/"unity-city/Assets/Editor/Oboz/BraxObozNowe.cs").read_text()
        self.assertLess(s.index("int removed = UsunLinePodGruszkami"),s.index("var mesh = new Mesh"))
        self.assertIn("kept.Add(a); kept.Add(b); kept.Add(c);",s)
        self.assertIn("idx=kept.ToArray()",s)
    def test_scoring_uses_swept_contact(self):
        s=(ROOT/"unity-city/Assets/Oboz/BraxObozWahadlo.cs").read_text()
        for term in ("OdlegloscOdcinka(poprzedniSrodek,srodek,glowaNeutralna)","trafionyWPrzejsciu=true","uniki++; seria++;","odstep.sqrMagnitude > .8f*.8f","uniki >= CelUnikow"):
            self.assertIn(term,s)
if __name__=="__main__": unittest.main()
