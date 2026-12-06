"""APK 93 (owner 6.12: "salon samochody na boku leżą prawie wszystkie ... malutkie", "brak kolizji", "konfigurator ... przenosi na
inne auto"; the build log: SALON_AUTO_NIE_STOI_NA_KOLACH for 9 of the 11 cars and every configurator model, the salon's area
bounds (0,0,0)..(1441,17,414) and the aquapark's from (0,-5,0)).

- a car's bounds in its root's frame from each renderer's own box (the world box of a car turned 20-30 degrees made it look
  0.8 as wide as long: a pose on its side won the orientation test and the length scaled the car small);
- a car that still cannot stand goes whole (no car on its side without a collider, no broken model in the configurator);
- an area's bounds only from what is switched on (templates at the world's origin stretched the salon over half the region,
  so at PULS the salon, the aquapark and the gallery were all read)."""
import math
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
CB = (ED / "BraxChampionsCarBuilder.cs").read_text(encoding="utf-8")
SA = (ED / "BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
PD = (ED / "BraxChampionsPodzial.cs").read_text(encoding="utf-8")


def lokalne_z_pudla_swiata(dl, sz, kat):
    """the old way: the world box of a car turned by kat, its corners turned back into the car's frame"""
    c, s = math.cos(math.radians(kat)), math.sin(math.radians(kat))
    wx, wz = dl * s + sz * c, dl * c + sz * s                      # the world box of the turned car
    return wx * c + wz * s, wz * c + wx * s                        # (width, length) back in the car's frame


class Auta(unittest.TestCase):
    def test_the_old_box_was_wrong_for_a_turned_car(self):
        w, l = lokalne_z_pudla_swiata(4.45, 1.9, 20)
        self.assertGreater(w / l, .6)                               # failed "bounds.size.x < bounds.size.z * .6f"
        w0, l0 = lokalne_z_pudla_swiata(4.45, 1.9, 0)
        self.assertAlmostEqual(w0 / l0, 1.9 / 4.45, places=6)       # unturned: exact (the turntable's coupé stood)

    def test_bounds_from_the_renderers_own_box(self):
        b = CB[CB.index("internal static Bounds BoundsLocal(Transform parent)"):]
        b = b[:b.index("\n    }\n")]
        self.assertIn("var b = wlasny ? r.localBounds : r.bounds; var naSwiat = r.transform.localToWorldMatrix;", b)
        self.assertIn("Vector3 world = wlasny ? naSwiat.MultiplyPoint3x4(corner) : corner;", b)
        self.assertIn("bool wlasny = !(r is SkinnedMeshRenderer);", b)

    def test_a_car_that_cannot_stand_goes(self):
        self.assertIn("return ZbudujModel(root, source, a, y, konfModel);", SA)
        self.assertIn("DestroyImmediate((a.obrotnica ? rodzic : root).gameObject)", SA)
        self.assertIn("root.SetParent(autoRoot, false)", SA)
        self.assertLess(SA.index('throw new InvalidOperationException("SALON_AUTO_NIE_STOI_NA_KOLACH'), SA.index("konfModele.Add(km)"))



class Obszary(unittest.TestCase):
    def test_bounds_only_from_what_is_on(self):
        g = PD[PD.index("static bool Granice(Transform t, ref Bounds b, ref bool any)"):]
        g = g[:g.index("\n    }\n")]
        self.assertIn("if (!r.gameObject.activeInHierarchy) continue;", g)
        self.assertIn("if (!c.enabled || c.isTrigger || !c.gameObject.activeInHierarchy) continue;", g)


if __name__ == "__main__":
    unittest.main()
