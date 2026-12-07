"""Właściciel 8.12.2026 00:01: "w aquaparku w tych rurach nie będzie woda" - w rurach zjeżdżalni nie było widać wody.
Woda zjeżdżalni leży na okrągłym dnie rury, płynie (pasma piany niesione w dół) i wylewa się z wylotu do laguny."""
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
ZJ = (A / "Editor/Mistrzowie/BraxChampionsAquaparkZjezdzalnie.cs").read_text(encoding="utf-8")
AQ = (A / "Editor/Mistrzowie/BraxChampionsAquapark.cs").read_text(encoding="utf-8")
SH = (A / "Mistrzowie/ChampionsWodaZjezdzalni.shader").read_text(encoding="utf-8")


def const(name):
    m = re.search(r"\b" + name + r" = (-?[\d.]+)f?", ZJ)
    assert m, name
    return float(m.group(1))


class WodaZjezdzalni(unittest.TestCase):
    def test_woda_lezy_na_dnie_rury_a_nie_pod_scianka(self):
        rin, sides = .60, 22
        kat, nad, pasy = const("WodaKat"), const("WodaNad"), int(const("WodaPasy"))
        # what it was: a flat strip 50 cm wide, 1.2 cm over the lowest line - under the round wall beyond 12 cm from the middle
        widac = math.sqrt(rin ** 2 - (rin - .012) ** 2)
        self.assertLess(widac, .125)
        self.assertNotIn("Q(m, water, wa - a.r * .25f", ZJ)
        self.assertNotIn("Q(m, water, wa - a.r * .24f", ZJ)
        # now: an arc of radius rin - WodaNad; the wall is a 22-gon whose faces come in to rin*cos(pi/22): the water is
        # inside it everywhere, also at the arc's own chords' ends
        r = rin - nad
        self.assertLess(r, rin * math.cos(math.pi / sides))
        self.assertGreater(r * math.cos(math.radians(kat) / pasy), rin * .96)       # a chord's middle is still at the floor, not floating
        szer = 2 * r * math.sin(math.radians(kat))
        self.assertGreater(szer, .7)                                                # across the floor, not a 24 cm line
        self.assertIn("WodaRury(a, b, rin - WodaNad, dlug, dlug + seg); dlug += seg;", ZJ)
        self.assertIn("a.p + (-a.u * Mathf.Cos(k0) + a.r * Mathf.Sin(k0)) * r", ZJ)

    def test_woda_plynie_w_dol(self):
        # uv.y = metres down the slide, the streaks travel toward a greater uv.y
        self.assertIn("new Vector2(u0, sa), new Vector2(u0, sb), new Vector2(u1, sb), new Vector2(u1, sa)", ZJ)
        self.assertIn("float s = i.uv.y - czas * _Predkosc;", SH)
        self.assertIn("float czas = fmod(_Time.y, 600.0);", SH)
        self.assertIn('Shader "Braxhorn/ChampionsWodaZjezdzalni"', SH)
        self.assertIn("Blend SrcAlpha OneMinusSrcAlpha", SH)
        self.assertIn("ZWrite Off", SH)
        self.assertIn("Cull Off", SH)
        self.assertIn("* brzeg;", SH)                                               # thins out at its edges
        for p in ("_Kolor", "_Piana", "_Predkosc", "_Pasma", "_Dlugosc", "_Sila"):
            self.assertRegex(SH, r"\b%s \(" % p)
            self.assertIn('"%s"' % p, AQ)
        self.assertTrue(2.0 <= float(re.search(r"SlideWaterSpeed=([\d.]+)f", AQ).group(1)) <= 6.0)
        self.assertEqual(SH.count("{"), SH.count("}"))
        self.assertEqual(SH.count("("), SH.count(")"))
        self.assertIn("CGPROGRAM", SH)
        self.assertIn("ENDCG", SH)

    def test_material_i_awaryjnie_tafla_basenu(self):
        self.assertIn("slideWater = SlideWater();", ZJ)
        self.assertIn('Shader.Find("Braxhorn/ChampionsWodaZjezdzalni")', AQ)
        self.assertIn("if(!sh||ShaderUtil.ShaderHasError(sh)){BraxBuildQuality.Warn(\"DO POPRAWKI AQUAPARK_WODA_ZJEZDZALNI", AQ)
        self.assertIn("return water;}", AQ)
        self.assertEqual(ZJ.count("m.TriangleUV(slideWater,"), 4)

    def test_wszystkie_zjezdzalnie_i_wylot_do_laguny(self):
        self.assertIn("Tube(f, redFrp, flange, redIn, ri, ro, lagoon.water);", ZJ)
        self.assertIn("Tube(f, yellowFrp, flange, yellowIn, ri, ro, lagoon.water);", ZJ)
        self.assertIn("Lane(f, off, blueFrp, blueIn, lagoon.water);", ZJ)
        self.assertEqual(ZJ.count("WodaWylot("), 3)                                 # its definition, the tubes, the lanes
        self.assertIn("if (float.IsNaN(tafla) || prof.Count < 2) return;", ZJ)
        # the fall: each point of the end's profile comes down to WylotPod under the surface, in an arc (t*t)
        self.assertIn("p.y -= Mathf.Max(0f, prof[q].y - (tafla - WylotPod)) * t * t;", ZJ)
        self.assertTrue(.4 <= const("WylotDl") <= 1.2)
        # the tubes end .78 over the lagoon (their axis): the water's lowest line is then under 25 cm over the surface
        self.assertIn("V(3.8f, lagoon.water + .78f, 30.6f)", ZJ)
        self.assertLess(.78 - (.60 - const("WodaNad")), .25)


if __name__ == "__main__":
    unittest.main()
