"""Regressions of APK 115. Source checks and geometry calculations, no player build."""
import math
import re
import unittest
from pathlib import Path

ASSETS = Path(__file__).resolve().parents[2] / "unity-city/Assets"
ED = ASSETS / "Editor/Mistrzowie"
RT = ASSETS / "Mistrzowie"


def editor(name):
    return (ED / ("BraxChampions" + name + ".cs")).read_text(encoding="utf-8")


def number(source, name):
    return float(re.search(r"\b" + name + r"\s*=\s*(-?[.0-9]+)f\b", source)[1])


class Flagi(unittest.TestCase):
    def test_mast_and_hoist_in_same_units(self):
        src = editor("Flagi")
        self.assertIn("p.transform.localScale=new Vector3(radius,height,radius)*unit;", src)
        self.assertIn("var zaczep=(Vector3.up*(height-.15f)+fly*radius)*unit;", src)
        self.assertIn("nazwa,zapas,zaczep,fly,bok,unit,", src)
        self.assertIn("go.transform.localPosition=top;", src)
        self.assertIn("UnityEngine.Object.DestroyImmediate(go);", src)
        # Port, beach, T11 use K. The tower is built at unit scale and then moved.
        for name, scale in [("Harbour", "K"), ("BeachFurnishings", "K"),
                            ("CasinoT11", "K"), ("Wiezowce", "1f")]:
            with self.subTest(name=name):
                call = re.search(r"BraxChampionsFlagi\.Maszt\(([^;]+)", editor(name))[1]
                self.assertRegex(call, r",\s*" + scale + r"[,)]")

    def test_already_scaled_direct_mounts(self):
        for name in ("SalonAuto", "Puls", "TorKladow", "G1"):
            with self.subTest(name=name):
                self.assertRegex(editor(name), r"BraxChampionsFlagi\.Flaga\([^;]*\)\s*\*\s*K\s*,\s*Vector3\.")
        for name in ("Harbour", "HarbourJachty02", "HarbourWycieczkowce02"):
            with self.subTest(name=name):
                self.assertRegex(editor(name), r"szczyt-Vector3\.up\*\(\.[0-9]+f\*K\)")


class Telebim(unittest.TestCase):
    src = (RT / "BraxChampionsTelebim.cs").read_text(encoding="utf-8")

    def test_near_each_screen_far_from_shared_origin(self):
        t, c = editor("TorKladow"), editor("KlubKladow")
        self.assertIn("g.position = Vector3.zero;", t)
        self.assertIn("v[i] = V[i] * u;", editor("MeshBatch"))
        self.assertIn("320f * K, 40f * K", editor("TelebimTor"))
        boards = [(number(t, "TablicaX"), number(t, "TablicaZ"), 320),
                  ((number(c, "BX0") + number(c, "BX1")) / 2, number(c, "HZ0") + 11, 40)]
        for x, z, limit in boards:
            # A spectator ten metres in front of the screen. K cancels on both sides.
            spectator = (x, z + 10)
            self.assertGreater(math.hypot(*spectator), limit)
            self.assertLess(math.dist(spectator, (x, z)), limit)
        self.assertNotIn("ekrany[i].transform.position", self.src)
        self.assertIn("var granice = ekrany[i].bounds;", self.src)
        self.assertIn("granice.SqrDistance(oko.transform.position) >= z * z", self.src)
        self.assertIn("GeometryUtility.TestPlanesAABB(widok, granice)", self.src)

    def test_one_camera_feed_no_feedback_or_leaks(self):
        self.assertEqual(self.src.count(".Render();"), 1)
        hide = self.src.index("ekrany[i].forceRenderingOff = true;")
        render = self.src.index("try { k.Render(); }", hide)
        restore = self.src.index("finally", render)
        self.assertIn("ekrany[i].forceRenderingOff = ukryty[i]", self.src[restore:])
        self.assertIn("!rt.IsCreated() && !rt.Create()", self.src)
        self.assertIn("cam.targetTexture = null", self.src)
        self.assertIn("Destroy(transmisja[i]);", self.src)
        self.assertIn("rt.Release(); Destroy(rt);", self.src)

    def test_shader_and_tracking(self):
        name = "BraxChampionsTelebim.shader"
        gen = editor("TelebimTor")
        self.assertIn("Assets/Mistrzowie/" + name, gen)
        self.assertIn("tex2D(_MainTex, i.uv)", (RT / name).read_text())
        self.assertRegex((RT / (name + ".meta")).read_text(), r"guid: [0-9a-f]{32}")
        self.assertIn("kamery.Length != 7", gen)
        self.assertIn("Vector3.ClampMagnitude((cel - p) * .55f, ramka * .1f)", self.src)


if __name__ == "__main__":
    unittest.main()
