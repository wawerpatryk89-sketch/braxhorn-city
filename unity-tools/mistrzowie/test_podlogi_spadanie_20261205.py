import json
"""Owner after APK 88 (5.12): "budki na plaży jak wchodzę do środka spadam w dół ... wszystko trzeba sprawdzić".

The promenade shops K1-K12 stand in holes of the foundation (legacy_foundation PAVILION_FOOTPRINTS: no ground under a shop
floor) and their floor was drawn only. Now: the shop floor is solid, the finished scene is searched for every other drawn
floor of the same kind (BraxChampionsExplorer.FloorsSolid, a log line for each), and a fall with nothing under the player
ends on his last firm ground after about 4 m (BraxGymPlayer)."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
PROM = (ED / "BraxChampionsPromenade.cs").read_text(encoding="utf-8")
EXPL = (ED / "BraxChampionsExplorer.cs").read_text(encoding="utf-8")
PLAYER = (ROOT / "unity-city/Assets/BraxGymPlayer.cs").read_text(encoding="utf-8")
FOUND = (ROOT / "unity-tools/mistrzowie/legacy_foundation.py").read_text(encoding="utf-8")


def body(text, signature):
    i = text.index(signature); j = text.index("{", i); depth = 0
    for k in range(j, len(text)):
        depth += {"{": 1, "}": -1}.get(text[k], 0)
        if depth == 0: return text[j:k + 1]
    raise AssertionError(signature)


class SklepyPromenady(unittest.TestCase):
    def test_the_foundation_leaves_a_hole_under_every_shop(self):
        # the reason: no ground of the foundation under a shop floor
        self.assertIn("if any(inside((x,z),r) for r in PAVILION_FOOTPRINTS):return None", FOUND)

    def test_every_shop_floor_is_solid_over_its_whole_footprint(self):
        from promenade_layout import PAVILION_FOOTPRINTS
        base = ROOT / "unity-city/Assets/Mistrzowie/Promenada12"
        loader = (base / "Editor/BraxPromenada12Montaz.cs").read_text(encoding="utf-8")
        self.assertIn("size.y=top+.25f;", loader)
        self.assertIn("pos.y=top-size.y*.5f;", loader)
        self.assertIn("BraxPromenada12Montaz.Build(foundation)", PROM)
        for n in range(1, 13):
            d = json.loads((base / f"Montaz/K{n:02d}.json").read_text(encoding="utf-8"))
            floor, = [b for b in d["boxes"] if b["name"] == "podloga"]
            self.assertEqual(d["id"], f"K{n}")
            self.assertIn("size.x=Mathf.Max(size.x,d.w);", loader)
            self.assertIn("size.z=Mathf.Max(size.z,d.d);", loader)
            self.assertEqual(max(floor["size"][0],d["w"]), d["w"])
            self.assertEqual(floor["size"][1], d["d"])
            self.assertEqual(d["w"], PAVILION_FOOTPRINTS[n-1][2])
            self.assertEqual(d["d"], PAVILION_FOOTPRINTS[n-1][3])
            cx, cz, cy = floor["center"]
            self.assertAlmostEqual(d["originPlan"][0] + cx, d["x"])
            self.assertAlmostEqual(d["originPlan"][1] + cz, d["z"])
            top = cy + floor["size"][2] / 2
            self.assertAlmostEqual(top, .16)
            self.assertLess(top * d["K"], .36)


class PodlogiWCalejScenie(unittest.TestCase):
    def setUp(self):
        self.f = body(EXPL, "static void FloorsSolid(Scene scene)")

    def test_runs_on_the_finished_scene_before_it_is_split(self):
        gen = body(EXPL, "public static void Generate(string buildId)")
        self.assertLess(gen.index("DoorwaysClear(scene);"), gen.index("FloorsSolid(scene);"))
        self.assertLess(gen.index("FloorsSolid(scene);"), gen.index("SunShadows(scene);"))
        self.assertLess(gen.index("FloorsSolid(scene);"), gen.index("EditorSceneManager.SaveScene(scene, ScenePath)"))

    def test_never_water_glass_vehicles_or_lod_copies(self):
        self.assertIn("m.renderQueue >= 2450", self.f)                          # glass, water, cut-outs
        for w in ("morze", "woda", "water", "pool", "basen", "fontann", "lustr", "plycizn"):
            self.assertIn(w, EXPL[EXPL.index("static readonly System.Text.RegularExpressions.Regex Woda"):EXPL.index("static void FloorsSolid")])
        for t in ("Rigidbody", "LODGroup", "BraxChampionsCar", "BraxVessel"):
            self.assertIn("r.GetComponentInParent<" + t + ">()", self.f)
        self.assertIn("r.GetComponent<Collider>()) continue;", self.f)           # what has a collider is left as it is

    def test_only_a_floor_one_steps_onto(self):
        # flat and large enough to stand on, a top face, walkable ground beside it from a step under to 60 cm over
        self.assertIn("if (b.size.y > .35f * K || Mathf.Min(b.size.x, b.size.z) < .9f * K) continue;", self.f)
        self.assertIn("h.normal.y > .9f", self.f)
        self.assertIn("if (Solid(q, .60f, .40f, .7f)) { reach = true; break; }", self.f)
        self.assertIn("if (!temp.Contains(hit.collider) && hit.normal.y > minNormal) return true;", self.f)
        # already standing on a collider at every point of its surface: nothing added
        self.assertIn("if (!Solid(p, .25f * K, .30f * K, .5f)) { all = false; break; }", self.f)

    def test_the_trial_colliders_do_not_stay_and_each_fix_is_logged(self):
        self.assertIn("foreach (var c in temp) if (c) UnityEngine.Object.DestroyImmediate(c);", self.f)
        self.assertIn("keep.Add(i); temp.Remove(cand[i].c);", self.f)
        self.assertIn('Debug.Log("A1_FLOOR_MADE_SOLID', self.f)
        self.assertIn('Debug.Log("A1_FLOORS flatOpaqueWithoutCollider="', self.f)
        self.assertIn("rounds < 8", self.f)


class Spadanie(unittest.TestCase):
    def test_a_fall_into_nothing_ends_on_firm_ground_soon(self):
        line = next(l for l in PLAYER.splitlines() if 'cityWorld.area=="mistrzowie"&&!body.isGrounded' in l)
        for part in ("!championsCar", "!vessel", "!seat", "!Swimming", "vertical<-14f", "!Physics.Raycast(transform.position,Vector3.down,60f,~(1<<8),QueryTriggerInteraction.Ignore)", "pustka=true"):
            self.assertIn(part, line)
        self.assertLess(PLAYER.index("bool pustka="), PLAYER.index(line))
        self.assertLess(PLAYER.index(line), PLAYER.index("if(cityWorld&&bezpJest&&(pustka||poza||"))


if __name__ == "__main__":
    unittest.main()
