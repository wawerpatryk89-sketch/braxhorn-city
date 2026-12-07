"""Owner 7.12.2026 (APK 95): "rysowanie to płynność wyskakiwania rzeczy po drodze. Jest tragiczna. Od trawy się zaczyna.
Trawa się rysuje przede mną. I potem na przykład galeria. Nie ma szyldów, nie ma nic. Tam widać jakby jakaś bryła stała
zwykła."

The grass: test_trawa_3d_20261123.py (class Horyzont). Here: the signs in a building's copy from far
(BraxChampionsPodzial.ZDaleka). The copy took only pieces of 2.5 m and more, and every letter of a sign is a piece of its
own - the gallery's names were left out by the rule itself. Static checks; the picture is the phone's to judge.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
POD = (ED / "BraxChampionsPodzial.cs").read_text(encoding="utf-8")
LIT = (ED / "BraxChampionsLetters3D.cs").read_text(encoding="utf-8")
G1 = (ED / "BraxChampionsG1Bryla.cs").read_text(encoding="utf-8")
K = 2.33 / 1.80


def const(name):
    return float(re.search(r"\b" + name + r" = (-?[\d.]+)f?[,;]", POD).group(1))


class SzyldyWKopiiZDaleka(unittest.TestCase):
    def test_why_the_names_were_missing(self):
        # the general rule stays for walls: a piece under 2.5 m is not in the copy ...
        self.assertEqual(const("MinKawalek"), 2.5)
        # ... and the gallery's names are letters of 1.5-2.2 m (only KINO stands 4.2 m), each letter a piece of its own
        caps = {m.group(1): float(m.group(2)) for m in re.finditer(
            r'Letters3D\.Text\(lm,\w+,\w+,"([^"]+)",new Vector3\([^)]*\),[-\d.]+f,([\d.]+)f', G1)}
        for nazwa in ("GALERIA GŁÓWNA", "MULTIPLEX", "BRAXHORN", "CITY"):
            self.assertLess(caps[nazwa], const("MinKawalek"), nazwa)
            self.assertGreaterEqual(caps[nazwa], const("MinZnak"), nazwa)      # now each of them is a sign read from the street

    def test_a_sign_is_the_regions_lettering_or_a_szyld(self):
        # the lettering's objects carry this name (BraxChampionsLetters3D.Build), whoever builds them
        self.assertIn('return m.Build(parent,name+" | 3D letters",MeshFolder,false,unit);', LIT)
        znak = POD[POD.index("static bool Znak(Renderer r)"):POD.index("static int Tris(Mesh m)")]
        self.assertIn('n.IndexOf("| 3D letters", StringComparison.Ordinal) >= 0', znak)
        self.assertIn('n.IndexOf("szyld", StringComparison.OrdinalIgnoreCase) >= 0', znak)
        self.assertIn("znak = Znak(r) });", POD)
        # (a group's list of what it holds - "…, pylon, signs" - is not a sign: the word alone marks nothing)
        self.assertNotIn('"sign"', znak)

    def test_letters_by_their_own_size_with_their_accents(self):
        kaw = POD[POD.index("static void Kawalki("):POD.index("// the kept pieces into one bucket per material")]
        self.assertIn("if (najwiekszy >= MinZnak * BraxClaudeOsiedle.K)", kaw)
        self.assertIn("if (e.Value.wynik >= MinZnakCzesc * BraxClaudeOsiedle.K) { e.Value.znak = true; wynik.Add(e.Value); }", kaw)
        self.assertTrue(.6 <= const("MinZnak") <= 1.0)                      # door numbers and room names (under 0.6 m) stay out
        self.assertLessEqual(const("MinZnakCzesc"), .25)                     # the accent of Ó, the stroke of Ł
        # the walls' rule untouched
        self.assertIn("if (e.Value.wynik >= MinKawalek * BraxClaudeOsiedle.K) wynik.Add(e.Value);", kaw)

    def test_their_own_allowance_never_the_walls(self):
        zd = POD[POD.index("static GameObject ZDaleka("):]
        self.assertIn("long znakiMax = Math.Max((long)(maxTris * ZnakiUdzial), ZnakiMin), znakiTris = 0;", zd)
        self.assertIn("foreach (var k in kawalki.Where(k => k.znak).OrderByDescending(k => k.wynik))", zd)
        self.assertIn("if (znakiTris + k.tri.Count > znakiMax) { znakowPoza++; continue; }", zd)
        # the walls still have the whole of the area's budget (the signs' triangles are not counted in suma0)
        self.assertIn("foreach (var k in kawalki.Where(k => !k.znak).OrderByDescending(k => k.wynik / Mathf.Sqrt(Mathf.Max(1f, k.tri.Count / 1500f))))", zd)
        self.assertIn("if (suma0 + k.tri.Count > maxTris && zwykle > 0) { prog = Mathf.Max(prog, k.wynik); continue; }", zd)
        self.assertLess(zd.index("Where(k => k.znak)"), zd.index("Where(k => !k.znak)"))
        self.assertTrue(.1 <= const("ZnakiUdzial") <= .35)
        self.assertGreaterEqual(int(re.search(r"const int ZnakiMin = (\d+);", POD).group(1)), 16000)   # the gallery's six names
        # a sign that does not fit is said in the build's log, not dropped in silence
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI A1_Z_DALEKA "', zd)

    def test_interiors_seen_only_from_inside_stay_out(self):
        self.assertIn("if (!r.enabled || !r.gameObject.activeInHierarchy || Pomin(r, wezly)) continue;", POD)
        self.assertIn("var wn = r.GetComponentInParent<BraxWidocznoscWnetrza>(true);", POD)


if __name__ == "__main__":
    unittest.main()
