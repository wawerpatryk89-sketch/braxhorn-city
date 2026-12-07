"""Owner 7.12.2026 (APK 95, his phone's video of the purple quad on the road to the STAJNIA PRL):
"kładem, jak wypadnę z ulicy, jak jadę na PRL, to już nie mogę wjechać … kolizja jest jakaś, że nie wjadę";
"Kłady trochę lepiej skrętne muszą być".

Static checks of the two repairs (the car's steering of the same day: test_car_hud_steering_20261110.py):
  - the bunker road's kerbs and gravel shoulders have a collider of exactly what is drawn (they were drawn only: under
    them the ground lies 0.36 m under the asphalt, so a quad off the road rode in under the gravel against the asphalt's
    skirt and could not come back);
  - the quad's steering, counted by the numerical copy of its physics (klady/symulacja_skretu.py, the numbers read from
    the C# file): a tighter bend than before 7.12, no roll-over in a quick change of direction, no spin on the brake.
Counted, not ridden: the phone decides.
"""
import importlib.util
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
BU = (ED / "BraxChampionsBunkier.cs").read_text(encoding="utf-8")
TOR = (ED / "BraxChampionsTorKladow.cs").read_text(encoding="utf-8")
KLAD = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsKlad.cs").read_text(encoding="utf-8")


def cialo(src, od, do):
    return src[src.index(od):src.index(do)]


class PoboczaDrogiDoStajni(unittest.TestCase):
    def setUp(self):
        self.kerb = cialo(BU, "static void Droga(", "static void Pobocza(")
        self.verge = cialo(BU, "static void Pobocza(", "static void PoboczaKolizja(")
        self.col = cialo(BU, "static void PoboczaKolizja(", "static void Latarnie(")

    def test_the_ground_there_is_still_under_the_road(self):
        # the reason the collider is needed: beside the road the ground's own collider lies 0.36 m under the asphalt
        self.assertIn("Mathf.Lerp(Mathf.Min(yd - .36f, h), h,", BU)

    def test_built_with_the_shoulders_along_their_whole_length(self):
        self.assertIn("PoboczaKolizja(g, iK);", self.verge)
        self.assertIn("for (int i = 0; i <= iK; i += 2) rzedy.Add(i);", self.col)
        self.assertIn("if (rzedy.Count == 0 || rzedy[rzedy.Count - 1] != iK) rzedy.Add(iK);", self.col)       # to their very end

    def test_the_same_heights_and_widths_as_what_is_drawn(self):
        # the kerb: from the asphalt (+2 cm) to its top (+15 cm), 0.3 m wide
        for h in ("y[i] + .02f", "y[i] + .15f"):
            self.assertIn(h, self.kerb)
            self.assertIn(h, self.col)
        self.assertIn("(PolSzerokosci(s[i]) + .3f)", self.kerb)
        self.assertIn("(pol + .3f)", self.col)
        self.assertIn("float pol = PolSzerokosci(s[i]);", self.col)
        # the gravel: +11 cm at the kerb, 1.6 m out, its edge 12 cm under the ground there (the same clamp)
        self.assertIn("float yi = y[i] + .11f", self.verge)
        self.assertIn("y[i] + .11f", self.col)
        edge = "Mathf.Clamp(T.Grunt(qo.x, qo.y) - .12f, y[i] - .6f, y[i] + .5f)"
        self.assertIn(edge, self.verge)
        self.assertIn(edge, self.col)
        self.assertEqual(re.search(r"const float szer = ([\d.]+)f", self.verge).group(1),
                         re.search(r"const float szer = ([\d.]+)f", self.col).group(1))

    def test_every_face_turned_outward(self):
        # a ray from over a face (a wheel, a foot) meets its front: each triangle is turned to the side it is seen from
        self.assertIn("if (Vector3.Dot(Vector3.Cross(v[a1] - v[a0], v[a2] - v[a0]), ku) < 0f) { int x = a1; a1 = a2; a2 = x; }", self.col)
        self.assertIn("var ku = k == 0 ? -odDrogi : k == 2 ? odDrogi : Vector3.up;", self.col)
        self.assertIn("for (int k = 0; k + 1 < ile; k++)", self.col)
        self.assertIn("const int ile = 5;", self.col)
        self.assertEqual(self.col.count("v.Add(S("), 5)                 # five points across each side

    def test_a_collider_alone_nothing_drawn_changes(self):
        self.assertIn('T.ZapiszKolizje(g, "BUNKIER | wjazd (krawężniki i pobocza) | kolizja", "bunkier_pobocza_kolizja", v, t);', self.col)
        zapis = TOR[TOR.index("internal static void ZapiszKolizje("):]
        zapis = zapis[:zapis.index("\n    }\n")]
        self.assertIn("go.AddComponent<MeshCollider>().sharedMesh = mesh;", zapis)
        self.assertNotIn("MeshRenderer", zapis)
        self.assertNotIn("MeshFilter", zapis)
        # what is drawn stays as it was: the kerbs' and the shoulders' own meshes, without a collider of their own
        self.assertIn('"bunkier_krawezniki", kv.ToArray(), kn.ToArray(), ku.ToArray(), kt, kraweznik, false);', self.kerb)
        self.assertIn('"bunkier_pobocza", v.ToArray(), n.ToArray(), uv.ToArray(), t, pobocze, false);', self.verge)


class SkretKlada(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        spec = importlib.util.spec_from_file_location("symulacja_skretu", ROOT / "unity-tools/mistrzowie/klady/symulacja_skretu.py")
        cls.sym = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(cls.sym)
        cls.teraz = cls.sym.teraz()

    def test_the_code_holds_what_was_counted(self):
        t = self.teraz
        self.assertTrue(1.15 <= t["przyczepnosc"] <= 1.30, t)           # over 1.30 the copy rolls the quad over in a slalom
        self.assertTrue(1.2 <= t["tyl"] <= 1.35, t)                     # under 1.2 it comes round on the brake at speed
        self.assertTrue(.10 <= t["nad"] <= .14, t)                      # under: it leans far; over .16: it spins on the brake
        self.assertTrue(.40 <= t["skret_max"] <= .50, t)
        self.assertTrue(t["hamulec_wg_nacisku"])
        self.assertIn("float lim = przyczepnosc * (i >= 2 ? przyczepnoscTyl : 1f) * sila * (bl ? .55f : 1f);", KLAD)
        self.assertIn("rb.AddForceAtPosition(wr * boczna, hit.point + up * (bocznaNad * K));", KLAD)
        self.assertIn("rb.AddForceAtPosition(wf * wzdluz, hit.point);", KLAD)
        # the same braking in all (7.5 m/s2 with the four wheels down): sila / g summed over the wheels is the mass x K
        self.assertIn("if (vNaprzod > .8f * K) wzdluz -= hamulec * 7.5f * K * sila / g;", KLAD)
        self.assertIn("float g = 9.81f * K;", KLAD)

    def test_a_tighter_bend_than_before(self):
        s = self.sym
        for maszyna, kmh in ((s.RAPTOR, 60), (s.RANCHER, 45)):
            przed, po = s.promien_luku(maszyna, s.PRZED, kmh), s.promien_luku(maszyna, self.teraz, kmh)
            self.assertLess(po, przed * .92, (kmh, przed, po))          # "lepiej skrętne": 8 % at least
            self.assertGreater(po, przed * .70, (kmh, przed, po))       # "trochę": not another machine

    def test_no_roll_over_in_a_quick_change_of_direction(self):
        s = self.sym
        for maszyna, kmh in ((s.RAPTOR, 70), (s.RANCHER, 50)):
            przechyl, poslizg, przewrocony = s.manewr(maszyna, self.teraz, kmh, s.MANEWRY["slalom"])
            self.assertFalse(przewrocony, kmh)
            self.assertLess(przechyl, 25, kmh)                          # before 7.12: 46 and 52 degrees
            self.assertLess(poslizg, 20, kmh)

    def test_no_spin_on_the_brake_in_a_bend(self):
        s = self.sym
        for maszyna, kmh in ((s.RAPTOR, 95), (s.RANCHER, 68)):
            for plan in ("pół skrętu i hamulec", "hamulec i skręt naraz"):
                przechyl, poslizg, przewrocony = s.manewr(maszyna, self.teraz, kmh, s.MANEWRY[plan])
                self.assertFalse(przewrocony, (kmh, plan))
                self.assertLess(poslizg, 30, (kmh, plan))               # over ~45 degrees the quad has come round


if __name__ == "__main__":
    unittest.main()
