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
        self.assertIn("public const float Sink = .05f, SinkMokry = .02f, Life = 60f, LifeMokry = 25f, Settle = 10f;", self.s)
        self.assertIn("sinkTo = !onSand ? 0f : Mokry(hit) ? SinkMokry : Sink;", self.s)
        self.assertIn("return hit.point.y - m.GetFloat(\"_Poziom\") < m.GetVector(\"_Mokro\").y;", self.s)
        self.assertIn("p.life = Mokry(hit) ? LifeMokry : Life;", self.s)

    def test_print_sole_is_the_beach_sand_packed(self):
        sh = (SRC.parent / "ChampionsPiasek.shader").read_text(encoding="utf-8")
        self.assertIn('_Ubity ("Ubity (dno śladu): mnożnik albedo, + gładkość", Vector) = (1,0,0,0)', sh)
        self.assertIn("o.Albedo *= _Ubity.x;", sh)
        self.assertIn('sole.SetVector("_Ubity", new Vector4(.80f, .06f, 0f, 0f));', self.s)
        self.assertIn("public const int MaxPrints = 160;", self.s)
        self.assertIn('return s.Contains("sand") || s.Contains("piasek") || s.Contains("piask");', self.s)

    def test_real_print_never_lying_on_the_sand(self):
        # sole 10 mm over the sand, crest 24 mm, the ridge's outer foot 10 mm UNDER it: no surface 1-5 mm apart
        heights = [float(h) for h in re.findall(r"At\(outline\[i\], [\d.]+f, (-?[\d.]+)f\)", self.s)]
        self.assertEqual(heights, [.010, .024, -.010])
        for h in heights:
            self.assertFalse(.001 <= abs(h) <= .005)
        self.assertNotIn("_Transparent", self.s)
        self.assertIn("p.t.position = p.at - p.up * (.034f * t * p.t.lossyScale.y);", self.s)   # settles under the sand

    def test_rule_written_down(self):
        rule = (ROOT / "docs/zasady/PIASEK_ZAPADANIE_SLADY_20261110.md").read_text(encoding="utf-8")
        self.assertIn("globalnie na każdą plażę", rule)
        self.assertIn("Znikają po ok. 1 min", rule)


if __name__ == "__main__":
    unittest.main()
