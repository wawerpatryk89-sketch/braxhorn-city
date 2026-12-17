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
        self.assertIn("przygotowanyChwytDrazka=PrzygotujChwytDrazka()",s)
        self.assertNotIn("if(!PrzygotujChwytDrazka())",s)
        self.assertIn("PrzygotowanieSkokuDrazka=.18f",s)
        self.assertIn('FindAction("JUMP")?.clip',s)
        self.assertIn("4f*flight*(1f-flight)",s)
        start=s.index("if(skaczeDoDrazka)")
        self.assertLess(s.index("PozaSkokuDrazka(skokDrazkaCzas/skokDrazkaTrwa)",start),s.index("if(!UtrzymajChwytDrazka())",start))
        self.assertNotIn("czekaNaSkok",s)
        self.assertIn("skokDrazkaCzas=0f;skaczeDoDrazka=true;",s)
        self.assertIn("MaksWybicieDrazka=1.05f",s)
        start=s.split("public bool Wykonaj(Vector3 p)",1)[1].split("bool ZnajdzKosci()",1)[0]
        self.assertIn("oczekujeNaPodskokDrazka=true",start)
        self.assertNotIn("skaczeDoDrazka=true",start)
        self.assertIn('"PODSKOCZ",s))PodskoczDoDrazka()',s)
        self.assertIn("!ruszylDrazek||oczekujeNaPodskokDrazka",s)
        self.assertIn("if(skaczeDoDrazka)",s)
        self.assertIn("bool probka=ProbkujDrazek(czas);",s)
        self.assertIn("DlonNaDrazku(PunktDloniDrazka(lewa))",s)
        self.assertIn("wGore==opuszczaDrazek",s)
        self.assertIn("PODCIĄGNIJ ↑",s)
        self.assertIn("OPUŚĆ ↓",s)
        self.assertIn("zaliczylGoreDrazka=chwyt&&BrodaDrazka()>=wysokoscGoryDrazka+.015f",s)
        self.assertIn("!WyprostDrazka()",s)
    def test_timer_and_rhythm(self):
        s=(R/"Oboz/BraxObozCwiczenie.cs").read_text("utf8")
        self.assertIn("ruszylDrazek=true;rytmDrazka=0f;",s)
        self.assertNotIn("karaDrazka+=1f",s)
        self.assertIn("if(celCzasDrazka>=end-.0001f || !CzekaDrazek)return false;",s)
        self.assertIn("pozycjaCwiczenia=fitted;",s)
        self.assertIn("if(!PowierzchniaDrazka(left,out left)||!PowierzchniaDrazka(right,out right))continue;",s)
        self.assertIn("if(!SprawdzWysokiDrazek())continue;",s)
        self.assertIn("czasTestuDrazka+karaDrazka",s)
        self.assertIn("DlonNaDrazku(PunktDloniDrazka(lewa))&&DlonNaDrazku(PunktDloniDrazka(prawa))",s)
        # League: the selected athlete's repetitions and time, instead of the
        # old one-player global record being presented as everybody's result.
        self.assertIn("t.Opis(i,p)",(R/"Oboz/BraxObozPlanHud.cs").read_text("utf8"))
        liga=(R/"Oboz/BraxLigaTabela.cs").read_text("utf8")
        self.assertIn('int x=WynikTygodnia(i,p,out int czas);',liga)
        self.assertIn('if(p==Proba.Drazek)return x+" ×   "+(czas/100f).ToString("0.00")+" s";',liga)
    def test_full_cycle_and_floor_framing(self):
        s=(R/"Oboz/BraxObozCwiczenie.cs").read_text("utf8")
        for token in ("odstepPodeszwyDrazka=Mathf.Max(0f,NizszaStopa()-DolSiatkiSkakanki())",
                      "for(int k=1;k<=60;k++)", "bezpieczny &= WyprostDrazka()",
                      "return bezpieczny && max>=wysokoscGoryDrazka+.015f*K",
                      "target.y=(top+podlozeDrazka)*.5f"):
            self.assertIn(token,s)
    def test_persistent_progress(self):
        s=(R/"Oboz/BraxStatystyki.cs").read_text("utf8")
        self.assertIn("CeleDrazka={5,8,12,16,20,25}",s)
        self.assertIn("D.drazekDzienNagrody!=DzienDrazka",s)
        self.assertIn("D.drazekPoziomZaliczony++",s)
    def test_anatomical_generator_and_palm_alignment(self):
        s=(R/"Oboz/BraxObozCwiczenie.cs").read_text("utf8")
        for token in ("SrodekChwytuDrazka()", "orientacjaPozyDrazka", "PowierzchniaDrazka", "gracz.body.enabled = !Drazek", "GUI.enabled&&BraxDotyk.Klik(obszar)", "if(!SprawdzWysokiDrazek())continue;"):
            self.assertIn(token,s)
        generator=(Path(__file__).resolve().parents[3]/"unity-tools/oboz/animacje/blender/drazek_i_lina.py").read_text("utf8")
        for token in ("clearance_over_shaft", "pullup_chin_clearance", "math.radians(174)", "chin_above_wrist_mm", "hang_elbow_deg", "max_wrist_bend_deg"):
            self.assertIn(token,generator)
        self.assertNotIn("rig.reach * .6 * travel",generator)
if __name__=="__main__": unittest.main()
