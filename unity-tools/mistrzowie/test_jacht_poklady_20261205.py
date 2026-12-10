"""Owner after APK 88 (5.12): "te jachty jak wskakuję na dolny pokład kolizji nie ma", "drabinka zrobiona na drugi pokład gdzie
jest ster i ustawić prawidłowo kamerę jak Brax steruje jachtem", "zrób jachty sam porządnie, drabinka albo schody zrób na górę".

BraxChampionsJacht: the owner's yacht.glb (one shell, no stairs to the upper decks, no helm) gets solid decks, stair wells cut
in its upper deck and flybridge, real stairs, a helm on the flybridge and a gangway. Every number of the design is checked
here against the GLB itself (rays through its triangles, the same frame as the build: x across, y over her waterline, z from
her middle, bow +z)."""
import json
import re
import struct
import unittest
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
GLB = A / "Source/HarborBeach/Models/yacht.glb"
JACHT = (A / "Editor/Mistrzowie/BraxChampionsJacht.cs").read_text(encoding="utf-8")
HARB = (A / "Editor/Mistrzowie/BraxChampionsHarbour.cs").read_text(encoding="utf-8")
VES = (A / "Claude/BraxVessel.cs").read_text(encoding="utf-8")
WORLD = (A / "City/BraxCityWorld.cs").read_text(encoding="utf-8")
PLAYER = (A / "BraxGymPlayer.cs").read_text(encoding="utf-8")
K = 1.2944
KROK = .36 / K                                  # the player's controller step (BraxChampionsExplorer: stepOffset .36 units)
SLOPE = 48.0                                    # its slope limit


def c(name):
    m = re.search(r"\b" + name + r" = (-?[\d.]+)f", JACHT)
    return float(m.group(1))


def ci(name):
    return int(re.search(r"\b" + name + r" = (\d+);", JACHT).group(1))


def shell():
    d = GLB.read_bytes()
    l0, _ = struct.unpack("<II", d[12:20]); j = json.loads(d[20:20 + l0])
    off = 20 + l0; l1, _ = struct.unpack("<II", d[off:off + 8]); binb = d[off + 8:off + 8 + l1]

    def acc(ai):
        a = j["accessors"][ai]; bv = j["bufferViews"][a["bufferView"]]
        comp = {"VEC3": 3, "SCALAR": 1, "VEC2": 2}[a["type"]]
        dt = {5126: np.float32, 5125: np.uint32, 5123: np.uint16}[a["componentType"]]
        o = bv.get("byteOffset", 0) + a.get("byteOffset", 0); n = a["count"]; st = bv.get("byteStride", 0); isz = comp * np.dtype(dt).itemsize
        if st and st != isz:
            arr = np.frombuffer(binb[o:o + st * n], dtype=np.uint8).reshape(n, st)[:, :isz].copy().view(dt)
        else:
            arr = np.frombuffer(binb, dtype=dt, count=n * comp, offset=o).copy()
        return arr.reshape(n, comp) if comp > 1 else arr
    W = np.eye(4)
    for i in (0, 1, 3):
        W = W @ np.array(j["nodes"][i]["matrix"]).reshape(4, 4).T
    p = j["meshes"][0]["primitives"][0]
    P = acc(p["attributes"]["POSITION"]).astype(np.float64)
    P = (W @ np.c_[P, np.ones(len(P))].T).T[:, :3]
    I = acc(p["indices"]).astype(np.int64).reshape(-1, 3)
    lo, hi = P.min(0), P.max(0)
    P[:, 1] -= lo[1] + .12 * (hi[1] - lo[1])            # BraxChampionsHarbour: 12 % of her height under the water
    P[:, 0] -= (lo[0] + hi[0]) / 2; P[:, 2] -= (lo[2] + hi[2]) / 2
    return P, I


P, I = shell()
A_, B_, C_ = P[I[:, 0]], P[I[:, 1]], P[I[:, 2]]
N_ = np.cross(B_ - A_, C_ - A_); N_ /= np.maximum(np.linalg.norm(N_, axis=1, keepdims=True), 1e-12)


def ray(x, z):
    """Every surface over (x, z): (height, normal y)."""
    e1 = B_ - A_; e2 = C_ - A_
    d = e1[:, 0] * e2[:, 2] - e1[:, 2] * e2[:, 0]; ok = np.abs(d) > 1e-12; dd = np.where(ok, d, 1)
    px = x - A_[:, 0]; pz = z - A_[:, 2]
    u = np.where(ok, (px * e2[:, 2] - pz * e2[:, 0]) / dd, -1); v = np.where(ok, (e1[:, 0] * pz - e1[:, 2] * px) / dd, -1)
    m = ok & (u >= 0) & (v >= 0) & (u + v <= 1)
    y = A_[m, 1] + u[m] * e1[m, 1] + v[m] * e2[m, 1]
    return sorted(zip(y.tolist(), N_[m, 1].tolist()))


def deck(x, z, want):
    hs = [h for h, n in ray(x, z) if abs(n) > .9]
    return min(hs, key=lambda h: abs(h - want)) if hs else None


class Pomiary(unittest.TestCase):
    def test_her_decks_are_where_the_build_measures_them(self):
        for x, z, name in ((0, -19.8, "Platforma"), (2.0, -15.25, "Glowny"), (-2.0, -15.25, "Glowny"), (2.0, -11.0, "Gorny"), (0, -7.0, "Fly"), (0, 1.25, "Fly")):
            self.assertAlmostEqual(deck(x, z, c(name)), c(name), delta=.02, msg=(x, z, name))
            self.assertIn("(%sf, %sf, %s)" % (("%g" % x) if x else "0", "%g" % z, name), JACHT.replace(".0f", "f"))
        self.assertAlmostEqual(deck(2.0, -15.25, c("GornySpod")), c("GornySpod"), delta=.02)     # the upper deck's underside
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI JACHT " + root.name + ": the model is not the measured yacht.glb', JACHT)

    def test_the_probe_measures_the_deck_not_the_deck_above_it(self):
        # 7.12 (owner after APK 95: "jachty ... nie może na górę wejść. I kolizja odpowiednia"; APK 94's log on all 15 yachts:
        # "the model is not the measured yacht.glb ((2,-15.25) 2.233->6.79983; ... (2,-11) 4.825->6.920635; (0,-7) 6.921->
        # 9.87892) - colliders only, no stairs or helm"). Physics.RaycastAll gives one hit per collider - the first from above.
        probes = ((0, -19.8, "Platforma"), (2.0, -15.25, "Glowny"), (-2.0, -15.25, "Glowny"), (2.0, -11.0, "Gorny"), (0, -7.0, "Fly"), (0, 1.25, "Fly"))
        over, reach = c("PomiarNad"), c("PomiarZasieg")
        # what the old probe saw (the first surface facing up, from 30 m): the log's numbers
        first = {(x, z): max(h for h, n in ray(x, z) if n > 0) for x, z, _ in probes}
        self.assertAlmostEqual(first[(2.0, -15.25)], 6.7998, delta=.01)
        self.assertAlmostEqual(first[(2.0, -11.0)], 6.9206, delta=.01)
        self.assertAlmostEqual(first[(0, -7.0)], 9.8789, delta=.01)
        # the new probe: from PomiarNad over the expected deck, the first surface facing up within PomiarZasieg is the deck
        for x, z, name in probes:
            start = c(name) + over
            under = [h for h, n in ray(x, z) if n > 0 and start - reach <= h <= start]
            self.assertTrue(under, (x, z, name))
            self.assertAlmostEqual(max(under), c(name), delta=.06, msg=(x, z, name))
            # and the probe starts in the open: under every surface that faces down over that deck
            above = [h for h, n in ray(x, z) if h > c(name) + .02]
            self.assertTrue(not above or min(above) > start + .3, (x, z, name, above[:2]))
        self.assertIn("var o = root.TransformPoint(new Vector3(x, spodziewany + PomiarNad, z) * K);", JACHT)
        self.assertIn("return tmp.Raycast(new Ray(o, -root.up), out var h, PomiarZasieg * K) ? root.InverseTransformPoint(h.point).y / K : float.NaN;", JACHT)
        self.assertNotIn("Physics.RaycastAll(", JACHT)                    # only named in the comment that tells why

    def test_the_old_helm_was_outside_the_flybridge(self):
        # BraxChampionsHarbour: the yacht's seat 7.25 m up, 11.4 % of her length ahead - on the curved visor over the screen
        old_z = .114 * 40.33
        self.assertGreater(deck(0, old_z, 7.4), 7.2)                                      # no flybridge floor (6.92) there
        self.assertIsNone(next((h for h, n in ray(0, old_z) if abs(h - c("Fly")) < .03), None))


class Schody(unittest.TestCase):
    def check_stair(self, x0, x1, y0, y1, z0, run, n, ceiling, cut_from):
        rise = (y1 - y0) / n
        self.assertLess(rise, KROK)                                                         # every step under the player's
        self.assertLess(np.degrees(np.arctan2(rise, run)), SLOPE - 5)                        # the ramp walkable
        top = z0 + run * (n - 1)
        # the floor it starts on (one run before its first riser) and the deck it arrives on
        for x in (x0 + .05, (x0 + x1) / 2, x1 - .05):
            self.assertAlmostEqual(deck(x, z0 - run, y0), y0, delta=.02)
            self.assertAlmostEqual(deck(x, top + .25, y1), y1, delta=.02)
        # 2 m over every tread up to the ceiling, or the well is cut there
        for k in range(n):
            z = z0 + run * k + run / 2; h = y0 + rise * (k + 1)
            if h + 2.0 > ceiling:
                self.assertGreaterEqual(z, cut_from - .01, (k, z, h))
        return top

    def test_main_deck_to_the_upper_deck_both_sides(self):
        top = self.check_stair(c("StudniaX0") + .05, c("StudniaX1") - .05, c("Glowny"), c("Gorny"), c("SchodyAZ0"), c("SchodyABieg"), ci("SchodyAStopnie"),
                               c("GornySpod"), c("OtworAZ0"))
        # the model's own well: its side walls stay (the wedge between them goes), nothing over it but the upper deck
        for z in np.arange(c("OtworAZ0") + .1, top, .3):
            for x in (c("StudniaX0") + .1, c("StudniaX1") - .1):
                over = [h for h, n in ray(x, z) if c("Glowny") + .3 < h < c("Gorny") + 2.0 and abs(n) > .9 and not (c("GornySpod") - .05 < h < c("Gorny") + .05)]
                self.assertFalse(over, (x, z, over))
        self.assertIn('Schody(m, kol, "JACHT | schody pokład główny - górny " + (s < 0 ? "lewe" : "prawe"), xa, xb, Glowny, Gorny, SchodyAZ0, SchodyABieg, SchodyAStopnie);', JACHT)

    def test_upper_deck_to_the_flybridge(self):
        self.check_stair(-c("SchodyBX"), c("SchodyBX"), c("Gorny"), c("Fly"), c("SchodyBZ0"), c("SchodyBBieg"), ci("SchodyBStopnie"), c("FlySpod"), c("OtworBZ0"))
        self.assertLessEqual(c("SchodyBX"), c("OtworBX") - .04)

    def test_wells_cut_exactly_and_railed(self):
        # the faces over the edge clipped (the deck's x/z for a well; the salon's walls by their own atlas: test_jacht_salon)
        self.assertIn("var pas = Tnij(Tnij(pg, w => A(w) - q.a0), w => q.a1 - A(w));", JACHT)
        self.assertIn("foreach (var cz in new[] { Tnij(pg, w => q.a0 - A(w)), Tnij(pg, w => A(w) - q.a1), Tnij(pas, w => q.b0 - B(w)), Tnij(pas, w => B(w) - q.b1) })", JACHT)
        self.assertIn("wsp = w => new Vector2(w.j.x, w.j.z), a0 = x0, a1 = x1, b0 = z0, b1 = z1,", JACHT)
        self.assertEqual(JACHT.count("Strop("), 4)
        self.assertIn("if (fa >= 0f) o.Add(a);", JACHT)
        self.assertEqual(JACHT.count("Studnia(m, kol,"), 2)
        self.assertIn('Kolizja(kol, nazwa + " | reling (kolizja)", c, new Vector3(.06f, 1f, dd.magnitude)', JACHT)
        self.assertIn("mf.gameObject.AddComponent<MeshCollider>().sharedMesh = ciety;", JACHT)
        self.assertIn("rb.isKinematic = true; rb.useGravity = false;", JACHT)              # her colliders move with her

    def test_the_stern_steps_of_the_model_are_climbable(self):
        # (the model's steps from her swim platform up to the main aft deck, both sides: treads every ~0.33 m)
        heights = [deck(-2.7, z, h) for z, h in ((-19.2, .99), (-18.65, 1.21), (-18.3, 1.46), (-18.0, 1.72), (-17.7, 1.98), (-17.2, 2.23))]
        self.assertTrue(all(h is not None for h in heights), heights)
        for a, b in zip(heights, heights[1:]):
            self.assertLess(b - a, KROK, heights)


class Ster(unittest.TestCase):
    def test_helm_on_the_flybridge_floor_behind_its_screen(self):
        for z in (c("FotelZ"), c("KonsolaZ0"), (c("KonsolaZ0") + c("KonsolaZ1")) / 2):
            for x in (-c("KonsolaPol") + .05, 0, c("KonsolaPol") - .05):
                self.assertAlmostEqual(deck(x, z, c("Fly")), c("Fly"), delta=.02, msg=(x, z))
        # the curved screen just ahead of the console
        self.assertGreater(deck(0, c("KonsolaZ1") + .25, 7.6), 7.4)
        hips_to_wheel = c("KoloZ") - (c("FotelZ") + .03)
        self.assertTrue(.5 <= hips_to_wheel <= .65, hips_to_wheel)
        self.assertGreater(c("KonsolaZ0"), c("KoloZ"))                                         # the wheel before the console

    def test_brax_sits_steers_and_stands_up(self):
        self.assertIn("vessel.pokladChodzony = true; vessel.hipsSeat = true;", JACHT)
        self.assertIn("vessel.seat = new Vector3(0, BiodraY, FotelZ + .03f) * K;", JACHT)
        self.assertIn("vessel.kolo = koloT; vessel.leftGrip = lewa; vessel.rightGrip = prawa; vessel.trap = trap; vessel.kolysanie = .12f;", JACHT)
        self.assertIn("if (pokladChodzony) { Wstan(); return true; }", VES)
        self.assertIn("if (v.pokladChodzony && Mathf.Abs(v.BoardingPoint.y - p.y) > 1.8f) continue;", VES)
        self.assertIn("kolo.localRotation = koloBaza * Quaternion.AngleAxis(-koloSter * koloKat, Vector3.forward);", VES)
        self.assertIn("public float koloKat = 110f;", VES)                                  # (a wheel 110 deg, a jet ski's bars 30)
        self.assertIn('(vessel.pokladChodzony?"STERUJ · ":"WSIĄDŹ · ")', WORLD)
        self.assertIn('(player.vessel.pokladChodzony?"ZEJDŹ ZE STERU · ":"WYSIĄDŹ · ")', WORLD)
        self.assertIn("if (trap) trap.SetActive(false);", VES)
        self.assertIn("Wave(home.x, home.z, Time.time) * kolysanie", VES)

    def test_the_camera_behind_his_head_stays_under_the_hardtop(self):
        # BraxGymPlayer: on the yacht at most 2.2 units behind his head
        self.assertIn('vessel&&vessel.label=="JACHT"?Mathf.Min(distance,2.2f)', PLAYER)
        cam_z = c("FotelZ") - 2.2 / K
        roof = [h for h, n in ray(0, cam_z) if h > 9]
        self.assertTrue(roof and min(roof) > c("Fly") + 2.4, roof)                           # room for the camera
        self.assertIn('Kolizja(kol, "JACHT | fotel sternika (kolizja)", new Vector3(0, y0 + Poduszka * .5f, z - .03f), new Vector3(.25f, Poduszka, .25f)', JACHT)

    def test_gangway_reaches_the_main_pontoon(self):
        stern = P[:, 2].min()
        self.assertLess(c("TrapZ1"), stern - 1.0)                                            # the pontoon 1 m behind her stern
        self.assertGreater(c("TrapZ0"), stern)                                               # starts on her swim platform
        self.assertAlmostEqual(deck(0, c("TrapZ0") + .1, c("Platforma")), c("Platforma"), delta=.02)

    def test_wired_into_the_marina_and_files(self):
        self.assertIn("if(BraxChampionsJacht.Uzbroj(model,root.transform,vessel))", HARB)
        self.assertIn('catch(Exception e){BraxBuildQuality.Warn("DO POPRAWKI JACHT "+bay.id+": "+e);}', HARB)
        meta = (A / "Editor/Mistrzowie/BraxChampionsJacht.cs.meta").read_text(encoding="utf-8")
        self.assertIn("guid: c74f5d7718ed476d86ea432baf67fb14", meta)


if __name__ == "__main__":
    unittest.main()
