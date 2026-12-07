"""Właściciel 7.12 22:56: „W parku fontannę ma zrobić, że ma prawdziwa woda pryskać ... Każda jedna fontanna ma być
prawdziwa woda pryskać.”

Każda fontanna rejonu ma strugi BraxChampionsFontanna (liczone co klatkę): dworzec, galeria, promenada i wieżowiec miały;
park (z Osiedla), Hotel Sobczak i wille dostają je przez BraxChampionsFontannaWoda. Testy czytają źródła — bez Unity.
"""
import pathlib
import re
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city" / "Assets" / "Editor" / "Mistrzowie"


def text(p):
    return pathlib.Path(p).read_text(encoding="utf-8")


def const(src, name):
    m = re.search(r"\b" + name + r"\s*=\s*(-?[\d.]+)f\b", src)
    assert m, name
    return float(m.group(1))


class Fontanny(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.woda = text(ED / "BraxChampionsFontannaWoda.cs")
        cls.osiedle = text(ROOT / "unity-city" / "Assets" / "Editor" / "Claude" / "BraxClaudeOsiedle.cs")

    def test_every_fountain_of_the_region_has_real_jets(self):
        # every builder of a fountain's stone in the region ends in the moving water
        for plik, znak in (("BraxChampionsD2Autobusy.cs", "static void Fountain(Vector3 c)"), ("BraxChampionsPromenadeZones.cs", "static void Fountain(BraxChampionsMeshBatch m"),
                           ("BraxChampionsWiezowce.cs", "static void Fountain(Vector3 c)")):
            src = text(ED / plik); i = src.index(znak)
            self.assertIn("BraxChampionsMeshBatch.FountainWater(", src[i:i + 4500], plik)
        self.assertIn("Fountain(fc);", text(ED / "BraxChampionsG1.cs"))                           # the gallery's: the station's builder
        hotel = text(ED / "BraxChampionsHotelSobczakT03.cs"); i = hotel.index("// fountain: granite basin, water, central jet")
        self.assertIn("BraxChampionsFontannaWoda.Misa(site,", hotel[i:i + 1600])
        wille = text(ED / "BraxChampionsWilleKitSrodziemne.cs"); i = wille.index("static void Fontanna(Vector3 p, float r)")
        self.assertIn("BraxChampionsFontannaWoda.Misa(rodzic,", wille[i:i + 2600])
        self.assertEqual(sum(text(ED / f).count("Fontanna(new Vector3(") for f in ("BraxChampionsWillaKlif.cs", "BraxChampionsWillaNabrzeze.cs")), 2)
        park = text(ED / "BraxChampionsZOsiedla.cs")
        self.assertIn('BraxChampionsFoundation.Optional("Park Centralny: pryskająca woda fontanny", () => BraxChampionsFontannaWoda.Park(g));', park)
        # all of them through the one moving-water component
        self.assertIn("var go = BraxChampionsMeshBatch.FountainWater(parent,", self.woda)
        self.assertIn("var f = go.AddComponent<BraxChampionsFontanna>();", text(ED / "BraxChampionsMeshBatch.cs"))

    def test_the_park_s_scrolling_sheets_give_way_to_jets_on_the_estate_s_own_fountain(self):
        # the estate's fountain: its numbers and the name of its sheets
        for line in ("Disc(Water, fc + Vector3.up * .42f, 3.05f, 40);", "Disc(Water, fc + Vector3.up * 1.81f, 1.0f, 28);",
                     "Cylinder(Steel, fc + Vector3.up * 1.81f, .07f, .14f, 10, true, false);",
                     'var g = new GameObject("fontanna: " + name); g.transform.SetParent(Group(group), false); g.transform.position = c;',
                     "g.AddComponent<BraxClaudeWoda>().predkosc = speed;"):
            self.assertIn(line, self.osiedle)
        c = lambda n: const(self.woda, n)
        self.assertEqual((c("ParkMisaR"), c("ParkMisaY"), c("ParkCzaszaR"), c("ParkCzaszaY"), c("ParkDyszaY")), (3.05, .42, 1.0, 1.81, 1.95))
        self.assertIn('public const string PlatOsiedla = "fontanna: ";', self.woda)
        self.assertIn("if (t.name.StartsWith(PlatOsiedla) && t.GetComponent<BraxClaudeWoda>()) platy.Add(t);", self.woda)
        self.assertIn("foreach (var t in platy) Object.DestroyImmediate(t.gameObject);", self.woda)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI FONTANNA_PARKU', self.woda)

    def test_the_jets_land_in_the_water(self):
        # (basin radius, bowl radius): the park, the hotel, the two villas (r 2.2 and 1.0, water r - .26)
        for r_misy, r_czaszy in ((3.05, 1.0), (2.25, 0.0), (2.2 - .26, .8), (1.0 - .26, .8)):
            czasza = r_czaszy > .05
            rl = r_czaszy * .5 if czasza else min(.6, r_misy * .3)
            self.assertLess(rl, (r_czaszy if czasza else r_misy) - .15)                           # the column falls inside its bowl
            spadek = min(r_czaszy + .55, r_misy - .35)
            if czasza and spadek > r_czaszy + .1:
                self.assertLess(spadek, r_misy - .3)                                              # the overflow into the basin
            if r_misy >= const(self.woda, "MisaNaWieniec"):
                wewn = max(r_czaszy, 0.0); cel = wewn + .45 * (r_misy - wewn)
                self.assertTrue(wewn < cel < r_misy - .5)                                         # the rim jets between the bowl and the rim
        for line in ("float rSpadku = Mathf.Min(rCzaszy + .55f, rMisy - .35f);", "if (czasza && rSpadku > rCzaszy + .1f)",
                     "float rl = czasza ? rCzaszy * .5f : Mathf.Min(.6f, rMisy * .3f), yl = czasza ? yCzaszy : yMisy;",
                     "float wewn = Mathf.Max(rCzaszy, 0f), cel = wewn + .45f * (rMisy - wewn);"):
            self.assertIn(line, self.woda)
        # the small villa fountain (water r .74 under a bowl r .8) gets the column only - no jet falls outside its basin
        self.assertLess(min(.8 + .55, 1.0 - .26 - .35), .8 + .1)
        self.assertRegex(text(ED / "BraxChampionsFontannaWoda.cs.meta"), r"guid: [0-9a-f]{32}\n")


if __name__ == "__main__":
    unittest.main()
