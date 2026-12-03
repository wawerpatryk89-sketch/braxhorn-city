"""High pull-up rack and two-phase input contracts; no Unity render."""
from pathlib import Path
import unittest
R=Path(__file__).resolve().parents[3]/"unity-city/Assets"
class PullUp(unittest.TestCase):
    def test_only_high_bar(self):
        b=(R/"Editor/Oboz/BraxObozCwiczeniaBudowa.cs").read_text("utf8")
        self.assertIn('c.name == "pull_up_rack"',b)
        self.assertNotIn('"horizontal_bar_1"',b)
        self.assertIn("b.size.y/K<2.35f",b)
        self.assertIn("c.Raycast",b)
    def test_jump_then_game(self):
        s=(R/"Oboz/BraxObozCwiczenie.cs").read_text("utf8")
        self.assertIn("skaczeDoDrazka=true",s)
        self.assertIn("PozaSkokuDrazka",s)
        self.assertIn("if(skaczeDoDrazka)return;",s)
        self.assertIn("DlonNaDrazku(lewa.position)",s)
        self.assertIn("wGore==opuszczaDrazek",s)
        self.assertIn("PODCIĄGNIJ ↑",s)
        self.assertIn("OPUŚĆ ↓",s)
        self.assertIn("zaliczylGoreDrazka=chwyt&&BrodaDrazka()>=punkt.y",s)
        self.assertIn("!WyprostDrazka()",s)
    def test_timer_and_rhythm(self):
        s=(R/"Oboz/BraxObozCwiczenie.cs").read_text("utf8")
        self.assertIn("ruszylDrazek=true;rytmDrazka=0f;",s)
        self.assertIn("karaDrazka+=1f",s)
        self.assertIn("czasTestuDrazka+karaDrazka",s)
        self.assertIn("DlonNaDrazku(lewa.position)&&DlonNaDrazku(prawa.position)",s)
        self.assertIn("BraxStatystyki.RekordDrazkaOpis",(R/"Oboz/BraxObozPlanHud.cs").read_text("utf8"))
    def test_persistent_progress(self):
        s=(R/"Oboz/BraxStatystyki.cs").read_text("utf8")
        self.assertIn("CeleDrazka={5,8,12,16,20,25}",s)
        self.assertIn("D.drazekDzienNagrody!=DzienDrazka",s)
        self.assertIn("D.drazekPoziomZaliczony++",s)
if __name__=="__main__": unittest.main()
