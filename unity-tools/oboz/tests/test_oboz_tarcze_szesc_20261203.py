"""New six-strike pad UI and strict calibration gate, source only."""
from pathlib import Path
import unittest
R=Path(__file__).resolve().parents[3]
A=R/"unity-city/Assets/Oboz"
class PadsSix(unittest.TestCase):
    def test_six_visible_buttons_and_all_six(self):
        s=(A/"BraxMinigra.cs").read_text()
        t=(A/"BraxObozTarcze.cs").read_text()
        for x in ("LEWY PROSTY","PRAWY PROSTY","LEWY HAK","LEWY PODBRÓDKOWY","PRAWY HIGH KICK","PRAWY LOW KICK"):
            self.assertIn(x,s)
        self.assertNotIn('"UDERZ"',s)
        self.assertIn("kolejnoscTarcz[i] = i % 6",s)
        self.assertIn("i<NazwyCiosow.Length",s)
        self.assertIn("tarcze.Uderz(krok, wybor)",s)
        self.assertIn("instancja.wybranyCios == instancja.kombo[instancja.krok]",s)
        self.assertIn("UruchomOczekujacyCios()",t)
        self.assertIn("brax.ZagrajTarcze(c)",t)
        self.assertIn('c.prawa.rola != (lewy ? "cel" : "garda")',t)
        self.assertIn("TarczaUstawiona(wolane[krok])",t)
        self.assertIn("BraxMinigra.TarczeTrwaja",(A/"BraxObozPrzyciski.cs").read_text())
    def test_calibration_no_fake_clips(self):
        d=(R/"unity-tools/oboz/tarcze/kalibracja_szesc.py").read_text()
        self.assertIn('hits[0][1].get("bone")!=bone',d)
        self.assertIn('for i,(key,name,bone,label,frame,end) in enumerate(SPEC)',d)
        self.assertIn('reka_tarcz="Right" if side=="Left" else "Left"',d)
        self.assertIn("validate(doc)",d)
        self.assertIn("sprawdz_szesc.py",(R/".github/workflows/oboz-unity-build.yml").read_text())
if __name__=="__main__": unittest.main()
