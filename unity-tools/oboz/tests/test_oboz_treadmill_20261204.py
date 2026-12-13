"""Camp treadmill source contracts, not Unity play mode."""
import unittest
import re
from pathlib import Path
R=Path(__file__).resolve().parents[3]/"unity-city/Assets"
class Treadmill(unittest.TestCase):
    def test_controller_and_asset(self):
        s=(R/"Oboz/BraxObozBieznia.cs").read_text()
        for token in ("position+=Mathf.Sign(error)*Mathf.Max(0f,Mathf.Abs(error)-PaceTolerance)*K*step","if(InTempo)position=Mathf.MoveTowards(position,0f,.35f*K*step","beltMat.mainTextureOffset","brax.RuchBiezni(runnerSpeed,dt)","seconds+=step;metres+=beltSpeed*step","BraxInterakcje.Dodaj(this)","gracz.body.enabled=true","BraxStatystyki.Stat.Kondycja"):
            self.assertIn(token,s)
        self.assertNotIn("ArenaMatch",s)
        self.assertTrue((R/"Oboz/Textures/BraxhornTreadmillScreen.jpg").read_bytes().startswith(bytes([255,216])))
    def test_fit_to_owner_mesh(self):
        b=(R/"Editor/Oboz/BraxObozBiezniaBudowa.cs").read_text()
        for token in ('sourceParts.Contains("treadmill")',"mesh.triangles","MultiplyPoint3x4","panel==null","belt==null","w*.75f"):
            self.assertIn(token,b)
        self.assertIn("BraxObozBieznia.Steruj(this,move,dt)",(R/"BraxGymPlayer.cs").read_text())
        hud=(R/"Oboz/BraxObozPrzyciski.cs").read_text()
        self.assertIn("BezJoysticka = BraxObozBieznia.Trwa ||",hud)
        self.assertIn("return BraxObozBieznia.ZajmujeDotyk(p)",hud)
    def test_start_waits_for_first_alternating_step_and_corrections_are_safe(self):
        s=(R/"Oboz/BraxObozBieznia.cs").read_text()
        begin=s.split("void Begin()",1)[1].split("void Tick(",1)[0]
        self.assertIn("czekaNaKrok=true",begin)
        tick=s.split("void Tick(",1)[1].split("void UpdateMonitor(",1)[0]
        self.assertLess(tick.index("if(czekaNaKrok)"),tick.index("stageRemaining-=step"))
        values={name:float(re.search(r'\b'+name+r'=([\d.]+)f',s).group(1))
                for name in ("PaceTolerance","HoldTolerance","CorrectionSeconds","DriftScale","StartGraceSeconds","ChangeGraceSeconds")}
        self.assertGreater(values["HoldTolerance"],values["PaceTolerance"])
        self.assertGreaterEqual(values["CorrectionSeconds"],.5)
        self.assertTrue(0<values["DriftScale"]<1)
        self.assertGreater(values["StartGraceSeconds"],values["ChangeGraceSeconds"])
        self.assertIn("tempoLocked?HoldTolerance:PaceTolerance",tick)
        self.assertIn("if(outsideTempo>CorrectionSeconds)",tick)
        self.assertNotRegex(s,r'JOYSTICK|Joystick|joy\.y|Input.GetKey\(')
        self.assertIn("rytm.Nacisnij(strona,czasKrokow)",s)
        self.assertIn("BraxObozRytmKrokow.PredkoscBiezni",tick)
        self.assertIn("BraxDotyk.Klik(key))NacisnijKrok(strona)",s)
        self.assertIn("Input.GetKeyDown(KeyCode.LeftArrow)",tick)
        self.assertIn("Input.GetKeyDown(KeyCode.RightArrow)",tick)
        self.assertIn("active.rytm.WyczyscRytm()",s)
        self.assertIn("if(gracz.Paused)return;",tick)
        self.assertIn("pulsRytmu",tick)
        self.assertIn("KLIKAJ SZYBCIEJ",s)
        self.assertIn("KLIKAJ WOLNIEJ",s)
        # Both HUD presentations must show exactly the band which prevents
        # drift; a green indicator must not hide a accumulating failure.
        self.assertIn("Pace01(beltSpeed-SafeTolerance),Pace01(beltSpeed+SafeTolerance)",s)
        self.assertIn("Pace01(speed-SafeTolerance),hi=Pace01(speed+SafeTolerance)",s)
if __name__=="__main__":unittest.main()
