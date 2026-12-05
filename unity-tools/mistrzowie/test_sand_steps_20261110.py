"""Owner 10.11 15:59 ("Piasek na plaży ma być zapadający się pod nogami, zostawiając ślady ... globalnie na każdą
plażę") and 16:39 ("Znikają po ok. 1 min"): BraxChampionsSandSteps (docs/zasady/PIASEK_ZAPADANIE_SLADY_20261110.md)."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsSandSteps.cs"


class SandSteps(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.s = SRC.read_text(encoding="utf-8")

    def test_attached_to_the_player_without_touching_it(self):
        self.assertIn("[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]", self.s)
        self.assertIn("Object.FindAnyObjectByType<BraxGymPlayer>()", self.s)
        self.assertIn("if (v == transform) v = null;", self.s)                  # never the body with the controller
        self.assertTrue((SRC.parent / (SRC.name + ".meta")).exists())

    def test_never_misses_the_player_or_his_feet(self):
        # 2.12 03:22 (owner: every beach - the private one, the one at the end, the big one): the player spawned after the
        # scene is waited for, the feet found again when the model changes, the foot's rest learnt while walking too
        self.assertIn("Application.onBeforeRender += Czekaj;", self.s); self.assertIn("Application.onBeforeRender -= Czekaj;", self.s)
        self.assertIn("if (!lewa || !prawa || (player && player.visual != visual && player.visual != transform)) Model();", self.s)
        self.assertIn("spocznik = Mathf.Min(spocznik + Time.deltaTime * .03f, h);", self.s)
        # every beach of the region is sand by its name: the city beach's material, the villas' (and the private beach's) ground
        found = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsFoundation.cs").read_text(encoding="utf-8")
        self.assertIn('materials["sand_dry"]=BraxChampionsPlaza.Piasek(materials["sand_dry"],seaLevel);', found)
        dz = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsWilleDzialki.cs").read_text(encoding="utf-8")
        self.assertIn('(ts, piasek, "piasek")', dz); self.assertIn('" | grunt: " + nazwa + " | kolizja"', dz)

    def test_sink_and_a_minute_of_prints(self):
        # 30.11: deeper in loose dry sand, less in the wet packed sand, the waves wash the wet prints away sooner
        # 5.12 (owner after APK 88: "ma się lekko zapadać pod nogami"): a little deeper, still slight
        sink, wet = (float(x) for x in re.search(r"public const float Sink = ([\d.]+)f, SinkMokry = ([\d.]+)f, Life = 60f, LifeMokry = 25f, Settle = 10f;", self.s).groups())
        self.assertGreater(sink, wet); self.assertGreaterEqual(sink, .06); self.assertLessEqual(sink, .09)
        self.assertIn("sinkTo = !onSand ? 0f : Mokry(hit) ? SinkMokry : Sink;", self.s)
        self.assertIn("return hit.point.y - m.GetFloat(\"_Poziom\") < m.GetVector(\"_Mokro\").y;", self.s)
        self.assertIn("p.life = Mokry(hit) ? LifeMokry : Life;", self.s)

    def test_print_sole_is_the_beach_sand_packed(self):
        sh = (SRC.parent / "ChampionsPiasek.shader").read_text(encoding="utf-8")
        self.assertIn('_Ubity ("Ubity (dno śladu): mnożnik albedo, + gładkość", Vector) = (1,0,0,0)', sh)
        self.assertIn("o.Albedo *= _Ubity.x;", sh)
        # 5.12: clearly darker than the photo's own trodden prints, so a fresh print reads from the camera
        dark = float(re.search(r'sole\.SetVector\("_Ubity", new Vector4\(([\d.]+)f, ([\d.]+)f, 0f, 0f\)\);', self.s).group(1))
        self.assertLessEqual(dark, .70); self.assertGreaterEqual(dark, .55)
        self.assertIn("public const int MaxPrints = 160;", self.s)
        self.assertIn('return s.Contains("sand") || s.Contains("piasek") || s.Contains("piask");', self.s)

    def test_real_print_never_lying_on_the_sand(self):
        # sole 6 mm over the sand, crest 30 mm (a 24 mm deep print), the ridge's outer foot 10 mm UNDER it: no surface 1-5 mm apart
        heights = [float(h) for h in re.findall(r"At\(outline\[i\], [\d.]+f, (-?[\d.]+)f\)", self.s)]
        self.assertEqual(len(heights), 3)
        sole, crest, foot = heights
        self.assertGreaterEqual(crest - sole, .02)                                # deep enough to read from the camera
        self.assertLess(foot, 0)
        for h in heights:
            self.assertFalse(.001 <= abs(h) <= .005)
        self.assertIn("int c = Add(new Vector3(.003f, " + ("%.3f" % sole).lstrip("0") + "f, 0f));", self.s)
        self.assertNotIn("_Transparent", self.s)
        # settles fully under the sand: down by the crest over the foot
        wys = float(re.search(r"const float Wys = ([\d.]+)f;", self.s).group(1))
        self.assertAlmostEqual(wys, crest - foot)
        self.assertIn("p.t.position = p.at - p.up * (Wys * t * p.t.lossyScale.y);", self.s)

    def test_additive_areas_keep_the_prints(self):
        # 5.12: PULS / Salon / BraxObszary load beside the city - the ring is restarted only when its holder is gone
        self.assertIn("SceneManager.sceneLoaded += (s, m) => Dopnij();", self.s)
        self.assertNotIn("holder = null;", self.s)
        self.assertIn('if (!holder) { prints.Clear(); next = 0; holder = new GameObject("BRAXHORN | ślady na piasku").transform; }', self.s)

    def test_logs_the_ground_on_the_beach(self):
        self.assertIn('Debug.Log("MISTRZOWIE_PIASEK "', self.s)
        self.assertIn("if (onSand != bylo && logow < 40)", self.s)

    def test_rule_written_down(self):
        rule = (ROOT / "docs/zasady/PIASEK_ZAPADANIE_SLADY_20261110.md").read_text(encoding="utf-8")
        self.assertIn("globalnie na każdą plażę", rule)
        self.assertIn("Znikają po ok. 1 min", rule)


if __name__ == "__main__":
    unittest.main()
