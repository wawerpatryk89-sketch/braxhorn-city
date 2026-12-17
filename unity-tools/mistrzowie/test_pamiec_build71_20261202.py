"""MIASTO MISTRZÓW - build 71 (2.12.2026, run 46806194023): "The hosted runner lost communication with the server" at 08:24;
the log stopped at 07:32:22 in the hotel T03's generation. BRAX_RES 07:32:10: 2.7 GB of RAM and 5.9 GB of swap left, Unity
12.4 GB resident - the runner (15 GB) was swapping 10 GB and hung; build 69 had passed the same place with 0.6 GB + 4.8 GB.
The cause is memory at the edge; the fix gives it back between the generation's steps (BraxChampionsZasoby.Zwolnij):
the managed heap after every heavy step, the unused assets too where no generator runs (after the infrastructure, after the
buildings - before the hotel)."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"


class Pamiec(unittest.TestCase):
    def test_zwolnij(self):
        z = (ED / "BraxChampionsZasoby.cs").read_text(encoding="utf-8")
        f = z[z.index("public static void Zwolnij(string etap, bool pelne)"):z.index("static void Log()")]
        for t in ("if (pelne) { AssetDatabase.SaveAssets(); EditorUtility.UnloadUnusedAssetsImmediate(); }",
                  "GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();", '"BRAX_RES zwolnij "', "catch (Exception e)"):
            self.assertIn(t, f)

    def test_where(self):
        b = (ED / "BraxChampionsBuild.cs").read_text(encoding="utf-8")
        # the full release only where every generator has returned: after the infrastructure, before the hotel T03
        i, j = b.index("report.buildingExteriors=BraxChampionsBuildings.Generate();"), b.index("BraxChampionsHotelSobczakT03.Generate();")
        self.assertIn('BraxChampionsZasoby.Zwolnij("po budynkach, przed hotelem T03",true);', b[i:j])
        k = b.index("var d=BraxChampionsInfrastructure.Generate();")
        self.assertIn('BraxChampionsZasoby.Zwolnij("po infrastrukturze",true);', b[k:i])
        # the full release (assets too) only there; elsewhere in the build (2.12: the ends and starts of the Unity processes)
        # the managed heap only
        calls = [l for l in b.splitlines() if "Zwolnij(" in l]
        full = [l for l in calls if re.search(r",\s*true\s*\)", l)]
        self.assertTrue(all(re.search(r",\s*false\s*\)", l) for l in calls if l not in full))
        if "public static bool Gracz2A =>" in b:
            # Split workers also release assets after closing the generated scene
            # and every 512 materials in the subsequent inventory, never mid-build.
            self.assertEqual(len(full), 4)
            split = b.index("SplitIntoAreas(report);")
            close = b.index("EditorSceneManager.NewScene(NewSceneSetup.EmptyScene", split)
            drop = b.index('BraxChampionsZasoby.Zwolnij("po podziale przed PBR", true);')
            self.assertLess(close, drop)
            self.assertLess(drop, b.index("VerifyGeneratedPbr();", split))
            self.assertIn('if ((++checkedMaterials & 511) == 0) BraxChampionsZasoby.Zwolnij("PBR " + checkedMaterials, true);', b)
        else:
            self.assertEqual(len(full), 2)
        # inside the buildings only the managed heap (a running generator's locals may hold in-memory objects)
        f = (ED / "BraxChampionsFoundation.cs").read_text(encoding="utf-8")
        o = f[f.index("public static void Optional(string what,Action build)"):f.index("[MenuItem(\"BRAXHORN CITY/Miasto Mistrzow/1 - Verify foundation inputs\")]")]
        self.assertIn("try{build();if(czas.Elapsed.TotalSeconds>30)BraxChampionsZasoby.Zwolnij(what,false);}", o)
        self.assertNotIn("Zwolnij(what,true)", o)


if __name__ == "__main__":
    unittest.main()
