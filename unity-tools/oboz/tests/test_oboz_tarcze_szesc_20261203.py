"""Pad training source contracts: no Arena pose tables, correct labels, no fake clips."""
from pathlib import Path
import unittest
R=Path(__file__).resolve().parents[3]
A=R/"unity-city/Assets/Oboz"
class PadsSix(unittest.TestCase):
    def test_six_slots(self):
        s=(A/"BraxMinigra.cs").read_text()
        t=(A/"BraxObozTarcze.cs").read_text()
        for x in ("LEWY PROSTY","PRAWY PROSTY","LEWY HAK","LEWY PODBRÓDKOWY","PRAWY HIGH KICK","PRAWY LOW KICK"):
            self.assertIn(x,s)
        for x in ("PRAWY HAK","LEWY LOW KICK"):
            self.assertNotIn(x,s)
        self.assertIn("available[i%available.Count]",s)
        self.assertIn("if(!tarcze.DostepnyCios(i))continue;",s)
        self.assertIn('new[]{"UPPERCUT"}',t)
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
if __name__=="__main__": unittest.main()
