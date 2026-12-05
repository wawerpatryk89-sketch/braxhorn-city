"""Owner after APK 88 (5.12): "motorówki animacja zła jest, nie siedzi za sterem".

The motorboat's seat was the hull's centre line 0.68 m aft of midships - the Riva's rear sun pad, two metres behind the
wheel. Now BraxChampionsHarbour measures the real helm in the owner's Riva GLB (the wheel's hub Cylinder_3, its rim
Subdivision_Surface_4 Mat.4, the driver's seat assise_4) and BraxVessel seats Brax's hips on that seat's cushion behind the
wheel, in his own Driving clip, the hands on the rim at 10 and 2 (BraxPose.Kierowca)."""
import json
import re
import struct
import unittest
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
GLB = A / "Source/HarborBeach/Models/bateau_riva_boat.glb"
HARB = (A / "Editor/Mistrzowie/BraxChampionsHarbour.cs").read_text(encoding="utf-8")
VES = (A / "Claude/BraxVessel.cs").read_text(encoding="utf-8")
POSE = (A / "Claude/BraxPose.cs").read_text(encoding="utf-8")
PLAYER = (A / "BraxGymPlayer.cs").read_text(encoding="utf-8")


def riva_nodes():
    d = GLB.read_bytes()
    l0, _ = struct.unpack("<II", d[12:20])
    j = json.loads(d[20:20 + l0])
    world = {}

    def walk(i, parent):
        n = j["nodes"][i]
        m = np.array(n["matrix"]).reshape(4, 4).T if "matrix" in n else np.eye(4)
        world[i] = parent @ m
        for c in n.get("children", []): walk(c, world[i])
    walk(0, np.eye(4))
    out = {}
    for i, n in enumerate(j["nodes"]):
        if "mesh" not in n: continue
        a = j["accessors"][j["meshes"][n["mesh"]]["primitives"][0]["attributes"]["POSITION"]]
        lo, hi = np.array(a["min"]), np.array(a["max"])
        c = np.array([[x, y, z, 1] for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])])
        w = (world[i] @ c.T).T[:, :3]
        out[n["name"]] = (w.min(0), w.max(0))
    return j, out


class RivaGlb(unittest.TestCase):
    def test_the_helm_parts_are_in_the_owners_model(self):
        j, b = riva_nodes()
        names = [n.get("name") for n in j["nodes"]]
        for n in ("Cylinder_3", "assise_4", "assise_4_1"):
            self.assertEqual(names.count(n), 1, n)                                  # found by its exact name
        self.assertIn("Subdivision_Surface_4_Mat.4_0", b)

    def test_the_driver_sits_on_the_wheels_side_behind_it(self):
        _, b = riva_nodes()
        hub = (b["Cylinder_3_chrome_0"][0] + b["Cylinder_3_chrome_0"][1]) / 2
        rim_lo, rim_hi = b["Subdivision_Surface_4_Mat.4_0"]
        seat_lo = np.minimum(b["assise_4_rouge_0"][0], b["assise_4_Mat_0"][0])
        seat_hi = np.maximum(b["assise_4_rouge_0"][1], b["assise_4_Mat_0"][1])
        hull_lo, hull_hi = b["coque__bois_Mat_0"]
        self.assertTrue(seat_lo[0] < hub[0] < seat_hi[0])                          # the hub is over that seat, off the centre line
        self.assertGreater(abs(hub[0]), .4)
        self.assertGreater(hub[2], seat_hi[2])                                      # the wheel ahead of the seat (bow +z)
        self.assertLess(rim_hi[2] - rim_lo[2], .15)                                 # an upright wheel facing the driver
        # the hips 0.55 m (real) behind the wheel lie on the seat, inside the clamp the build uses
        L = 8.5                                                                     # BraxChampionsHarbour.Length(motorboat)
        model_len = max(v[1][2] for v in b.values()) - min(v[0][2] for v in b.values())
        hz = hub[2] - .55 * model_len / L
        self.assertGreater(hz, seat_lo[2] + .15 * model_len / L)
        self.assertLess(hz, seat_hi[2] - .10 * model_len / L)
        # the old seat: the centre line, 8 % of the length aft of the model's middle - off both front seats
        old_z = (min(v[0][2] for v in b.values()) + max(v[1][2] for v in b.values())) / 2 - .08 * model_len
        self.assertLess(old_z, seat_lo[2])


class Budowa(unittest.TestCase):
    def setUp(self):
        i = HARB.index("static int PlaceBoat(")
        self.p = HARB[i:HARB.index("\n    }\n", HARB.index("return 1;", i)) + 6]

    def test_measured_before_the_boat_is_turned_to_its_berth(self):
        self.assertLess(self.p.index('x.name=="Cylinder_3"'), self.p.index("root.transform.rotation=Quaternion.Euler(0,bay.yaw,0);"))
        self.assertIn('x.name.StartsWith("Subdivision_Surface_4",StringComparison.Ordinal)&&x.name.Contains("Mat.4")', self.p)
        self.assertIn('x.name=="assise_4"', self.p)
        self.assertIn("wieniec=odl.Count>8?odl[odl.Count/2]:rim.bounds.size.y*.45f;", self.p)   # the rim's real radius

    def test_the_hips_on_the_cushion_behind_the_wheel(self):
        self.assertIn("float bz=Mathf.Clamp(piasta.z-.55f*K,", self.p)
        self.assertIn("float bx=Mathf.Clamp(piasta.x,", self.p)
        self.assertIn("tmp.Contains(h.collider as MeshCollider)&&h.normal.y>.5f", self.p)
        self.assertIn("foreach(var mc in tmp)UnityEngine.Object.DestroyImmediate(mc);", self.p)   # no collider stays on the boat
        self.assertIn("biodra=new Vector3(bx,poduszka+.11f*K,bz);", self.p)
        self.assertIn("vessel.seat=biodra;vessel.hipsSeat=true;", self.p)

    def test_hands_on_the_rim_at_ten_and_two(self):
        self.assertIn("g.localPosition=piasta+new Vector3(s*wieniec*.866f,wieniec*.5f,-.07f*K);", self.p)
        self.assertIn('vessel.leftGrip=Chwyt("MOTORÓWKA: lewa dłoń na kole sterowym",-1f);', self.p)
        self.assertIn('vessel.rightGrip=Chwyt("MOTORÓWKA: prawa dłoń na kole sterowym",1f);', self.p)

    def test_a_missing_part_warns_and_keeps_the_old_seat(self):
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI MOTORÓWKA "+bay.id+": no wheel / seat in the Riva GLB', self.p)
        self.assertNotIn("throw", self.p[self.p.index("bool ster=false;"):self.p.index("root.transform.rotation=")])


class Siedzenie(unittest.TestCase):
    def test_driving_clip_hands_on_the_grips_hips_on_the_seat(self):
        z = VES[VES.index("System.Collections.IEnumerator ZaSterem(BraxGymPlayer p)"):VES.index("static void ZdejmijJazde")]
        self.assertIn('p.clips.CrossFade("Driving", .2f, PlayMode.StopAll);', z)
        self.assertIn("pose.Set(driving ? BraxPose.Mode.Kierowca : BraxPose.Mode.Ster, transform);", z)
        self.assertIn("pose.SetGrips(leftGrip, rightGrip);", z)
        self.assertIn("p.transform.position += transform.TransformPoint(seat) - hips.position;", z)
        self.assertIn("if (rider != p) yield break;", z)
        self.assertIn("if (sit && hipsSeat)", VES)
        self.assertIn("StartCoroutine(ZaSterem(player));", VES)

    def test_off_the_boat_back_to_idle(self):
        self.assertEqual(VES.count("ZdejmijJazde(p);"), 3)                          # Dismount, Zwolnij and the yacht's Wstan
        self.assertIn("if(action!=\"Idle\"&&!clips.IsPlaying(\"Driving\"))", PLAYER)

    def test_the_pose_reaches_the_grips_in_kierowca(self):
        line = next(l for l in POSE.splitlines() if l.strip().startswith("if (mode == Mode.Ride || mode == Mode.Ster"))
        self.assertIn("mode == Mode.Kierowca", line)


if __name__ == "__main__":
    unittest.main()
