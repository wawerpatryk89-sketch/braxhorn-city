"""Owner 7.12, APK 95 on his moto g86 (7393 MB): the start screen's "POPRZEDNIA GRA ZAMKNĘŁA SIĘ SAMA" - at x 1038 z 513,
"doczytywanie obszaru", the memory 1565 -> 1871 -> 2357 -> 2445 -> 2617 MB in twelve seconds; "Zobacz jak galeria wygląda"
(its far copy a skeleton without glass).

The build log of that world (APK 94, stage 1): "A1_PODZIAL_SKIPPED Mistrzowie_G1_Galeria_Wnetrze: Unity found a cross-scene
reference (moved back)" and 46 times "<no name> ... is referencing G1 | GALERIA": the gallery's 46 potted plants are prefab
instances standing right under the building's root; each kept its instance record pointing at that root. So the interior
stayed in the building: one area of 280 MB of bundle read whole from 150 m, and a far copy of 80 000 triangles for 5.7 million
("smaller than 12.0 m left out").

- the split unpacks an instance that IS a leaving node as well (was: only an instance round a node);
- an interior that stays in its building is named in the owner's list of warnings;
- the streamer counts an area's cost BEFORE reading it (bundle x 4), lets the farther areas go first, else waits;
- the budget: a third of the phone's memory."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
POD = (A / "Editor/Mistrzowie/BraxChampionsPodzial.cs").read_text(encoding="utf-8")
OBSZ = (A / "Mistrzowie/BraxChampionsObszary.cs").read_text(encoding="utf-8")
D2 = (A / "Editor/Mistrzowie/BraxChampionsD2.cs").read_text(encoding="utf-8")
G1W = (A / "Editor/Mistrzowie/BraxChampionsG1Wnetrze.cs").read_text(encoding="utf-8")


class WnetrzeGaleriiOdchodzi(unittest.TestCase):
    def test_the_cause_is_still_there_to_be_handled(self):
        # the gallery's plants: prefab instances right under the building's root (so they are leaving nodes themselves)
        self.assertIn("var go=PrefabUtility.InstantiatePrefab(src) as GameObject;if(!go)return null;", D2)
        self.assertRegex(G1W, r'Prop\(root,"ArenaLobby/potted_plant_0[12]/')

    def test_an_instance_that_is_the_leaving_node_is_unpacked_too(self):
        w = POD[POD.index("static BraxChampionsObszary.Obszar Wydziel("):]
        w = w[:w.index("// 2) no saved reference may cross the border")]
        self.assertIn("var poza = PrefabUtility.GetOutermostPrefabInstanceRoot(w.gameObject);", w)
        self.assertIn("if (poza) { PrefabUtility.UnpackPrefabInstance(poza, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); Rozpakowane++; }", w)
        self.assertNotIn("poza != w.gameObject) PrefabUtility.UnpackPrefabInstance(poza, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);\n        }\n        // 2)", w)
        # before the nodes are taken from their parent and moved
        full = POD[POD.index("static BraxChampionsObszary.Obszar Wydziel("):]
        self.assertLess(full.index("Rozpakowane++"), full.index("foreach (var w in wezly) w.SetParent(null, true);"))
        self.assertIn('" unpackedInstances=" + Rozpakowane +', POD)

    def test_an_interior_left_in_its_building_is_named(self):
        self.assertIn('if (plan.wnetrze) BraxBuildQuality.Warn("DO POPRAWKI A1_PODZIAL_WNETRZE " + plan.scena', POD)
        # the interior still leaves before its building (the building's far copy is then the building alone)
        self.assertLess(POD.index('Wnetrze("Mistrzowie_G1_Galeria_Wnetrze"'), POD.index('Strefa("Mistrzowie_G1_Galeria"'))


class KosztPrzedWczytaniem(unittest.TestCase):
    def setUp(self):
        i = OBSZ.index("// 7.12 THE COST BEFORE THE READING")
        self.g = OBSZ[i:OBSZ.index("// ONE INTERIOR AT A TIME", i)]

    def test_cost_from_the_bundle(self):
        self.assertIn("public long KosztMb => waga > 0 ? waga * MnoznikPamieci / (1024 * 1024) : 0;", OBSZ)
        k = int(re.search(r"MnoznikPamieci = (\d+)", OBSZ).group(1))
        # the owner's log: the gallery's 280 MB bundle had taken 1052 MB when the phone closed the game
        self.assertGreaterEqual(280 * k, 2617 - 1565)

    def test_what_killed_the_game_no_longer_fits_unasked(self):
        m = re.search(r"BudzetLicznik = (\d+), BudzetMianownik = (\d+)", OBSZ)
        budzet = min(3600, max(1200, 7393 * int(m.group(1)) // int(m.group(2))))
        k = int(re.search(r"MnoznikPamieci = (\d+)", OBSZ).group(1))
        self.assertLess(budzet, 2617)                       # under where the phone closed the game (was 2957)
        self.assertGreater(1565 + 280 * k, budzet)          # the gallery whole at 1565 MB: room is made first, or it waits

    def test_farther_areas_go_first_then_it_waits(self):
        g = self.g
        self.assertIn("if (doWczytania != null && !pelno)", g)
        self.assertIn("if (koszt > 0 && mem + koszt > BudzetMb)", g)
        self.assertIn("o.odGracza > doWczytania.odGracza + ZapasKolejnosci", g)          # never two areas swapping
        self.assertIn("o.odGracza > BliskoZawsze && !Trzymane.Contains(o.scena)", g)
        self.assertLess(g.index("StartCoroutine(Zwolnij(dalszy)); return;"), g.index("doWczytania = null;"))
        # Only the real position can force entry, with a margin for light outdoor collisions.
        self.assertIn("o.odGracza = Mathf.Sqrt(odGracza2);", OBSZ)
        self.assertIn("MozeCzekac => odGracza > (Ciezki || wnetrze ? 0f : BliskoZawsze);", OBSZ)
        self.assertIn("if (doWczytania.MozeCzekac)", g)
        # the review player reads everything
        self.assertLess(OBSZ.index("if (!Wszystko)"), OBSZ.index("// 7.12 THE COST BEFORE THE READING"))

    def test_the_real_cost_goes_to_the_owners_log(self):
        self.assertIn("long przed = PamiecMb();", OBSZ)
        self.assertIn('" s · +" + (PamiecMb() - przed) + " MB (liczone " + o.KosztMb + " MB)"', OBSZ)


if __name__ == "__main__":
    unittest.main()
