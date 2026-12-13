"""Four-strike source contract only; NOT a Unity PlayMode or APK test."""
from pathlib import Path
import re
import unittest
R=Path(__file__).resolve().parents[3]
A=R/"unity-city/Assets/Oboz"
class PadsFour(unittest.TestCase):
    def test_four_slots(self):
        s=(A/"BraxMinigra.cs").read_text()
        t=(A/"BraxObozTarcze.cs").read_text()
        for x in ("LEWY PROSTY","PRAWY PROSTY","PRAWY HIGH KICK","PRAWY LOW KICK"):
            self.assertIn(x,s)
        for x in ("LEWY HAK","LEWY PODBRÓDKOWY","PRAWY HAK","LEWY LOW KICK"):
            self.assertNotIn(x,s)
        self.assertIn("available[i%available.Count]",s)
        self.assertIn("if(!tarcze.DostepnyCios(i))continue;",s)
        self.assertNotIn('new[]{"UPPERCUT"}',t)
        self.assertNotIn('new[]{"HOOK"}',t)
        self.assertIn("LiczbaCiosow=4",t)
        self.assertIn("ready==LiczbaCiosow",t)
        self.assertIn("KalibrujPare()",t)
        self.assertIn("if(!TarczaUstawiona(c)||score>=best)continue;",t)
        self.assertIn('new[]{"HEAVY_KICK"}',t)
        self.assertIn('StrikeBones[i].StartsWith("Right"',t)
        self.assertIn("tarcze.DostepnyCios(i)",s)
        self.assertIn("tarcze.Uderz(krok, wybor)",s)
        self.assertIn("instancja.wybranyCios == instancja.kombo[instancja.krok]",s)
        self.assertIn("brax.ZagrajTarcze(c)",t)
        self.assertIn("TarczaUstawiona(wolane[krok])",t)
    def test_runtime_samples_real_clips(self):
        t=(A/"BraxObozTarcze.cs").read_text()
        for token in ("PrepareCampStrikes()", "brax.ProbkaTarcz(c,f)", "PunktCiosu(c,out var world)", "campStrikes[i]==null", "Vector3.Lerp(previous,local", "previous.z-local.z"):
            self.assertIn(token,t)
        for token in ("BraxObozTarczeDane.Ciosy", "BraxObozTarczeDane.GardaLewa", "BraxObozTarczeDane.GardaPrawa"):
            self.assertNotIn(token,t)
    def test_three_second_prompt_is_advanced_only_by_clock(self):
        s=(A/"BraxMinigra.cs").read_text()
        self.assertEqual(float(re.search(r'SekundyPoleceniaTarcz=([\d.]+)f',s).group(1)),3)
        score=s.split("void OcenCios(",1)[1].split("static Rect PrzyciskCiosu",1)[0]
        # A successful hit is remembered until the deadline; it must not
        # consume a second target or shorten the highlighted window.
        self.assertIn("trafienieOkna=true",score)
        self.assertNotRegex(score,r'proby\s*\+\+|nastepny\s*=|krok\s*=')
        self.assertIn("POPRAW CIOS",score)
        tick=s.split("else if (rodzaj == Rodzaj.Tarcze)",1)[1].split("void Ocen(",1)[0]
        self.assertIn("if(t>=nastepny)",tick)
        self.assertIn("nastepny=t+SekundyPoleceniaTarcz",tick)
        self.assertIn("proby++",tick)
        self.assertIn("CZAS MINĄŁ",tick)
        self.assertIn("nastepny += przerwa",s)
    def test_highlight_stays_on_requested_button_after_contact(self):
        s=(A/"BraxMinigra.cs").read_text()
        draw=s.split("void RysujTarcze(",1)[1].split("void WybierzCios(",1)[0]
        self.assertIn("podswietlony=krok>=0&&i==kombo[krok]",draw)
        self.assertIn("podswietlony ? BraxGui.AkcentCiemny",draw)
        self.assertIn("!trafienieOkna",draw)
        self.assertIn("TRAFIONE · CZEKAJ NA NASTĘPNY",draw)
        self.assertIn("zostalo/SekundyPoleceniaTarcz",draw)
        choose=s.split("void WybierzCios(",1)[1].split("void Pokaz(",1)[0]
        self.assertIn("trafienieOkna",choose)
        self.assertIn("Time.unscaledTime>=nastepny",choose)
    def test_old_contact_cannot_score_new_prompt(self):
        s=(A/"BraxMinigra.cs").read_text()
        t=(A/"BraxObozTarcze.cs").read_text()
        account=s.split("public static void RozliczTarcze(",1)[1].split("public static void Rozpocznij(",1)[0]
        self.assertIn("proba!=instancja.proby",account)
        self.assertIn("Time.unscaledTime>=instancja.nastepny",account)
        self.assertIn("instancja.trafienieOkna",account)
        self.assertIn("probaBiezaca=BraxMinigra.ProbaTarcz",t)
        contact=t.split("void RozliczCiosPoUstawieniuTarcz(",1)[1].split("bool PunktCiosu(",1)[0]
        # Real contact is reported before waiting for the recovery to finish.
        self.assertLess(contact.index("KontaktZTarcza(biezacy)"),contact.index("RozliczTarcze(this, trafil,probaBiezaca)"))
        self.assertLess(contact.index("RozliczTarcze(this, trafil,probaBiezaca)"),contact.index("brax.Klatka < biezacy.klatkaKonca"))
        restore=t.split("void Dalej(",1)[1].split("void RozliczCiosPoUstawieniuTarcz(",1)[0]
        self.assertIn("wolane[0]=polecony",restore)
        self.assertNotIn("Pokaz(1",restore)
if __name__=="__main__": unittest.main()
