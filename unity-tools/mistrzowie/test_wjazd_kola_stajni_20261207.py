"""Owner 7.12 (APK 95): "a tę drogę poprawiłeś przy tym? Wjazd na kłady?"; "te koła, żeby się rysowały dobrze ... w stajni
PRL. Tam się chujowo rysowały strasznie koła".

- the road from the city to the Quad Park's car park: over its 30 m inside the site the ground is cut 40 cm under the
  asphalt for 2.5 m on both sides, the kerbs had no collider and the asphalt's skirt has one - a trench with an upright
  wall (the same fault as on the stable's road, 7.12 d3d00f3). A gravel verge from each kerb down to the ground, laid over
  the trench, and a collider over the kerb;
- the classics' wheels (the Stars, the Żuk, the cars of the classics' pack): each part has its own LOD group with thresholds
  in shares of the screen's height of the part's OWN size, so a wheel fell to its far level several times nearer than the
  body. A wheel's thresholds are the body's times wheel / body."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
TOR = (ED / "BraxChampionsTorKladow.cs").read_text(encoding="utf-8")
KLAS = (ED / "BraxChampionsKlasyki.cs").read_text(encoding="utf-8")


class PoboczaDrogiZMiasta(unittest.TestCase):
    def setUp(self):
        i = TOR.index("static void PoboczaDrogi(Transform g)")
        self.f = TOR[i:TOR.index("\n    }\n", i)]

    def test_the_fault_is_where_it_was(self):
        # the ground under the road and 2.5 m beside it: 40 cm under the asphalt; the asphalt's skirt in its collider
        self.assertIn("if (dr <= DrogaPol + 2.5f) h = Mathf.Min(h, y - .40f);", TOR)
        self.assertIn('Zapisz(g, "TOR DO KŁADÓW | droga, padok i parking (asfalt) | kolizja", "tor_kladow_asfalt", v.ToArray(), n.ToArray(), uv.ToArray(), t, asfalt, true);', TOR)

    def test_built_with_the_road(self):
        self.assertLess(TOR.index("        Wjazd(g, b);\n        PoboczaDrogi(g);"), TOR.index("        WjazdNaTor(g, b);"))

    def test_over_the_whole_trench_inside_the_site(self):
        self.assertIn("public const float PoboczeDrogiSzer = 2.4f, PoboczeDrogiX0 = 0f;", TOR)
        self.assertIn("for (float x = PoboczeDrogiX0; x > ParkingX1 + .01f; x -= 1f) rzedy.Add(x);", self.f)
        # kerb 0.3 m + verge 2.4 m reach past the 2.5 m of cut ground
        self.assertGreater(.3 + 2.4, 2.5)
        self.assertIn("float yo = Mathf.Clamp(Grunt(x, zo) - .04f, y - .7f, y + .4f);", self.f)

    def test_gentle_enough_to_ride(self):
        import math
        # the steepest the verge can be (its outer edge clamped 0.7 m under the asphalt): under 20 degrees
        self.assertLess(math.degrees(math.atan((.12 - .02 + .7) / 2.4)), 20)

    def test_seen_in_gravel_and_ridden_over_the_kerb(self):
        self.assertIn('"tor_kladow_droga_pobocza", v.ToArray(), n.ToArray(), uv.ToArray(), t, szuter ? szuter : pobocze, false);', self.f)
        self.assertIn('ZapiszKolizje(g, "TOR DO KŁADÓW | droga z miasta (krawężniki i pobocza) | kolizja", "tor_kladow_droga_pobocza_kolizja", kv, kt);', self.f)
        # the asphalt's edge, the kerb's top (two edges), the verge at the kerb, the verge's outer edge
        self.assertIn("kv.Add(new Vector3(x, y + .02f, za) * K); kv.Add(new Vector3(x, y + kraw, za) * K); kv.Add(new Vector3(x, y + kraw, zk) * K);", self.f)
        self.assertIn("var ku = k == 0 ? -odDrogi : k == 2 ? odDrogi : Vector3.up;", self.f)
        # the kerbs it follows: Wjazd's (30 cm wide, their top 12 cm over the asphalt)
        self.assertIn("const float kw = .3f, kh = .12f, linia = .12f;", TOR)
        # Continuous quads follow the asphalt profile at the same one-metre stations.
        entrance = TOR[TOR.index("static void Wjazd(Transform g,"):TOR.index("// the car park's kerbs:")]
        self.assertIn("for (float x = DrogaX1; x > ParkingX1; x -= 1f)", entrance)
        self.assertIn("float xb = Mathf.Max(x - 1f, ParkingX1);", entrance)
        self.assertIn("float ya = Droga(xa, DrogaZ, out _), yb = Droga(xb, DrogaZ, out _);", entrance)
        self.assertIn("new Vector3(xa, ya + wysokosc, z0)", entrance)
        self.assertIn("new Vector3(xb, yb + wysokosc, z1)", entrance)
        self.assertIn("b.Quad(mat, a, e, c, d);", entrance)
        self.assertIn("Vector3.down * (wysokosc + .08f)", entrance)
        self.assertIn("foreach (float sg in new[] { -1f, 1f })", entrance)
        self.assertIn("float zc = DrogaZ + sg * (DrogaPol + kw * .5f);", entrance)
        self.assertIn("PasNaDrodze(kraweznik, x, xb, zc - kw * .5f, zc + kw * .5f, kh, true);", entrance)
        self.assertIn("za = DrogaZ + sg * DrogaPol, zk = za + sg * kw", self.f)

        def scalar(name, source):
            return float(re.search(r"\b" + name + r"\s*=\s*(-?[.\d]+)f", source).group(1))

        axis, half = scalar("DrogaZ", TOR), scalar("DrogaPol", TOR)
        width = scalar("kw", entrance)
        self.assertEqual(scalar("kh", entrance), scalar("kraw", self.f))
        for side, limits in [(-1, (924.7, 925.0)), (1, (932.0, 932.3))]:
            centre = axis + side * (half + width / 2)
            edge = axis + side * half
            collider = sorted((edge, edge + side * scalar("kw", self.f)))
            for mesh, physical, expected in zip((centre - width / 2, centre + width / 2), collider, limits):
                self.assertAlmostEqual(mesh, expected)
                self.assertAlmostEqual(mesh, physical)


class KolaKlasykow(unittest.TestCase):
    def test_wheel_thresholds_follow_the_body(self):
        self.assertIn("=> nadwozie > .5f ? Mathf.Clamp(Mathf.Max(kolo.x, Mathf.Max(kolo.y, kolo.z)) / nadwozie, .05f, 1f) : 1f;", KLAS)
        self.assertIn("float jakNadwozie = ProgiKola(Siatka(c.plik).bounds.size, Mathf.Max(m.dlugosc, Mathf.Max(m.szerokosc, m.wysokosc)));", KLAS)
        self.assertIn("c.plik, null, jakNadwozie);", KLAS)
        self.assertIn("lody.Add(new LOD(progi[Mathf.Min(i, progi.Length - 1)] * skalaProgow, rs.ToArray()));", KLAS)
        # the body itself as it was
        self.assertIn("tri += Czesci(nadwozie, korpus, mat, korpus.plik, szklo);", KLAS)
        self.assertIn("float[] progi = { .22f, .07f, .012f };", KLAS)

    def test_same_distance_for_wheel_and_body(self):
        # LOD distance ~ size / threshold: a Star (6.455 m, wheels ~1.02 m) and a maluch (3.05 m, wheels ~0.56 m)
        for nadwozie, kolo in ((6.455, 1.02), (3.05, .56)):
            skala = min(1., max(.05, kolo / nadwozie))
            for prog in (.22, .07, .012):
                self.assertAlmostEqual(kolo / (prog * skala), nadwozie / prog, places=6)
            # before: the wheel left its near level this many times nearer than the body
            self.assertGreater(nadwozie / kolo, 5)


if __name__ == "__main__":
    unittest.main()
