"""Run the area controller itself against synthetic motion, memory and scene callbacks."""
from pathlib import Path
import re
import subprocess
import unittest

HERE = Path(__file__).resolve().parent
ASSETS = HERE.parents[1] / "unity-city/Assets"
ED = ASSETS / "Editor/Mistrzowie"


class AndroidStreaming(unittest.TestCase):
    def test_runtime_decisions_and_proxy_events(self):
        run = subprocess.run(["dotnet", "run", "--configuration", "Release", "--project",
                              str(HERE / "obszary_sim/Obszary.csproj")],
                             text=True, capture_output=True, timeout=120)
        self.assertEqual(run.returncode, 0, run.stdout + run.stderr)
        self.assertIn("PASS 50 round trips", run.stdout)
        self.assertNotIn("FAIL ", run.stdout)

    def test_all_slide_surfaces_reserved_once_within_area_budget(self):
        src = (ED / "BraxChampionsAquaparkZjezdzalnie.cs").read_text()
        split = (ED / "BraxChampionsPodzial.cs").read_text()
        # Tube exterior plus both faces of the open racing lanes. No second close mesh.
        self.assertEqual(src.count("Q(powloki, "), 3)
        self.assertIn("Q(powloki, shell, a.p + da0 * rout", src)
        self.assertIn("Q(m, inside, a.p + da0 * rin", src)
        self.assertIn("Q(powloki, inside, A(q0)", src)
        self.assertIn("Q(powloki, shell, A(q0, -.04f)", src)
        self.assertEqual(src.count("powloki.Build(root, PowlokiZjezdzalni, Folder, false)"), 1)
        self.assertIn("r.transform.parent.name == BraxChampionsAquapark.PowlokiZjezdzalni", split)
        self.assertIn("dokladne = dokladne || powloka", split)
        self.assertIn("zr[zi].powloka ? powloki : kawalki", split)
        self.assertIn("long suma0 = powloki.Sum(k => (long)k.tri.Count)", split)
        self.assertLess(split.index("suma0 > maxTris"), split.index("new List<Kawalek>(powloki)"))
        self.assertLess(split.index("new List<Kawalek>(powloki)"), split.index("suma0 + k.tri.Count > maxTris"))
        self.assertIn('Strefa("Mistrzowie_Aquapark", "AQUAPARK BRAXHORN")', split)
        self.assertEqual(int(re.search(r"int maxTris = (\d+)", split)[1]), 60000)

    def test_layer_array_is_not_requested_each_frame(self):
        src = (ASSETS / "Mistrzowie/BraxChampionsWydajnosc.cs").read_text()
        method = src[src.index("void Warstwy()"):src.index("void Lampy(")]
        self.assertLess(method.index("kamera == kameraWarstw"), method.index("var d = kamera.layerCullDistances"))
        self.assertIn("Time.unscaledTime < nastepneWarstwy", method)
        self.assertIn("nastepneWarstwy = Time.unscaledTime + .5f", method)
