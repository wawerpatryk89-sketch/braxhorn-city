"""Source contract: three overhead slip bags, removal before mesh/collider, physical scoring."""
import unittest, json, math, re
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
    def test_all_three_collide_and_nearest_is_selected(self):
        b=(ROOT/"unity-city/Assets/Editor/Oboz/BraxObozNowe.cs").read_text()
        self.assertIn("piv.gameObject.AddComponent<CapsuleCollider>()",b)
        self.assertIn("capsule.isTrigger=false",b)
        self.assertIn("gruszka.kolizjaGruszki=capsule",b)
        self.assertIn('id.Substring((refleks?"refleks_":"wahadlo_").Length)',b)
        s=(ROOT/"unity-city/Assets/Oboz/BraxObozWahadlo.cs").read_text()
        self.assertIn("inna.DystansPoziomy(p)<d-.0001f",s)
        self.assertIn("if(aktywnaSeria!=this)",s)
        self.assertIn("SprawdzSwobodneUderzenie()",s)
        self.assertIn("if(!kolizjaGruszki || !kolizjaGruszki.enabled || Trwa)",s)
        self.assertIn("KontaktPrzejscia(poprzedniaPiescLokalna,f,.065f*K)",s)
        self.assertIn("poprzedniaPiescLokalna=kolizjaGruszki.transform.InverseTransformPoint(f)",s)
        self.assertIn("BraxInterakcje.Dodaj(this)",s)
        self.assertIn("Mathf.Pow(predkosc*Mathf.Deg2Rad/omega,2f)",s)
        self.assertIn("Rozbujanie<ProgRozbujania",s)
        self.assertIn("KalibrujStanowisko(miejsce)",s)
        self.assertIn("if(gap>.065f*K)continue",s)
        self.assertIn("OdlegloscOdGruszki(test)>.105f*K",s)
        self.assertIn("if(angle<0f||!obieStronyBezpieczne)continue",s)
        self.assertIn("if(ZablokowaneMiejsce(q))continue",s)
        self.assertNotIn("bledy++;uniki=seria=0",s)
        self.assertIn("predkosc=DodajImpuls(predkosc,omega,1f)",s)
        self.assertIn("unikWPrzejsciu && Rozbujanie>=ProgRozbujania",s)
        self.assertIn("klatka&&kontakt",s)
        self.assertIn("kolizjaGruszki.ClosestPoint(p)",s)
        self.assertIn("bool kontakt=OdlegloscOdGruszki(f)",s)
        self.assertIn("brax.ZagrajUnikGruszki(side,segment.start,segment.end)",s)
        self.assertIn("BraxObozWahadlo.Trwa",(ROOT/"unity-city/Assets/Oboz/BraxObozPrzyciski.cs").read_text())
    def test_independent_bag_punches_and_camera(self):
        s=(ROOT/"unity-city/Assets/Oboz/BraxObozWahadlo.cs").read_text()
        for term in ("SprawdzSwobodneUderzenie()", "KontaktPrzejscia(previousLeft,l", "KontaktPrzejscia(previousRight,r", "outsideHit=true", "Quaternion.AngleAxis(22f, Vector3.up)", "Rozbujanie>=ProgRozbujania"):
            self.assertIn(term,s)
        for term in ("ArenaMatch", "CombatRules", "ActionClock", "ObozArenaWidok"):
            self.assertNotIn(term,s)
    def test_both_double_end_bags_have_physical_spring(self):
        data=json.loads((ROOT/"unity-tools/oboz/nowe/gen/punkty_gra.json").read_text())
        ids={p["id"] for p in data["ruchome"]}
        for name in ("refleks_0","refleks_1"):
            self.assertTrue({name,name+"_gora",name+"_dol"}<=ids)
        b=(ROOT/"unity-city/Assets/Editor/Oboz/BraxObozNowe.cs").read_text()
        self.assertIn("if(wahadlo || refleks)",b)
        self.assertIn("capsule.center=refleks?Vector3.zero",b)
        s=(ROOT/"unity-city/Assets/Oboz/BraxObozWahadlo.cs").read_text()
        for term in ("kolizjaGruszki.isTrigger=false;kolizjaGruszki.enabled=true", "AktualizujSprezyny()", "-SpringStiffness*offset-SpringDamping*predkoscGumy", "impulse.normalized*SpringImpulse", "UstawGumy();Physics.SyncTransforms()", "Vector3.Distance(previousLeftWorld,l)", "Vector3.Distance(previousRightWorld,r)"):
            self.assertIn(term,s)
    def test_scoring_uses_swept_contact(self):
        s=(ROOT/"unity-city/Assets/Oboz/BraxObozWahadlo.cs").read_text()
        for term in ("KontaktPrzejscia(neutralnaLokalna,glowaNeutralna,tol)","KontaktPrzejscia(glowaLokalna,glowaSrodek,tol)","trafionyWPrzejsciu=true","uniki++; seria++;","odstep.sqrMagnitude > .8f*.8f","uniki >= CelUnikow"):
            self.assertIn(term,s)
    def test_explicit_alternating_original_dodge_segments(self):
        s=(ROOT/"unity-city/Assets/Oboz/BraxObozWahadlo.cs").read_text()
        actor=(ROOT/"unity-city/Assets/Oboz/BraxObozZawodnik.cs").read_text()
        for term in ("ZmierzKlip(BraxObozZawodnik.UnikLewy,brax.unikLewy,-1,neutral)", "ZmierzKlip(BraxObozZawodnik.UnikPrawy,brax.unikPrawy,1,neutral)", "ZnajdzOdcinek(heads,baseHead,-1,K)", "ZnajdzOdcinek(heads,baseHead,1,K)", "unikLewy.valid&&unikPrawy.valid&&separate", "Unik(-1)", "Unik(1)", "wybranyUnik==oczekiwanyUnik", "oczekiwanyUnik=-oczekiwanyUnik", "falaGotowa&&!probaFali", "GUI.enabled&&BraxDotyk.Klik(r)"):
            self.assertIn(term,s)
        self.assertIn("campActionTime=start;campBagSegmentEnd=",actor)
        self.assertIn("campActionTime>=end",actor)
        self.assertNotIn('brax.ZagrajTeraz("LEAN")',s)
    def test_numerical_pendulum_first_hit_all_three_lengths(self):
        # Numerical reproduction of the scalar C# integrator, NOT Unity PlayMode.
        s=(ROOT/"unity-city/Assets/Oboz/BraxObozWahadlo.cs").read_text()
        vals={key:float(re.search(key+r"=([.0-9]+)f",s).group(1)) for key in ("KatDocelowy","MaksKat","Tlumienie")}
        data=json.loads((ROOT/"unity-tools/oboz/nowe/gen/punkty_gra.json").read_text())
        for bag in [p for p in data["ruchome"] if p["id"].startswith("wahadlo_")]:
            length=bag["dlugosc"]*1.294
            omega=math.sqrt(9.81/length)
            speed=omega*math.sqrt(2*(1-math.cos(math.radians(vals["KatDocelowy"]))))*180/math.pi
            angle=0.;peak=0.;return_peak=0.
            for _ in range(1500):
                speed-= (9.81/length*math.sin(math.radians(angle))*180/math.pi+vals["Tlumienie"]*speed)*.004
                angle+=speed*.004
                if abs(angle)>vals["MaksKat"]:
                    angle=math.copysign(vals["MaksKat"],angle);speed*=-.65
                peak=max(peak,angle);return_peak=min(return_peak,angle)
            self.assertGreater(peak,55,bag["id"])
            self.assertLessEqual(peak,vals["MaksKat"],bag["id"])
            self.assertLess(return_peak,-45,bag["id"])
if __name__=="__main__": unittest.main()
