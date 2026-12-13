"""7.12.2026 (owner 17:56-18:03 "te wszystkie domki ... masz z osiedla przenieść do miasta mistrzów ... osiedle będzie
nieaktualne", "ten park ... jest zajebisty ... najpierw zrób na park miejsce, żeby nie był gdzieś z tyłu", "No, pasuje. A ten
park ci tam wejdzie na pewno? Obliczyłeś ...?"): the estate's Park Centralny, built by the estate's own generator and moved
whole into the station's block by road Z330 (BraxChampionsZOsiedla.cs). The first part of the estate's move."""
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SRC = (ED / "BraxChampionsZOsiedla.cs").read_text(encoding="utf-8")
OSIEDLE = (ROOT / "unity-city/Assets/Editor/Claude/BraxClaudeOsiedle.cs").read_text(encoding="utf-8")
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

K = layout.K


def const(name, src=SRC):
    return float(re.search(r"\b%s = (-?[0-9.]+)f" % name, src).group(1))


def inside(r, big):
    return r[0] >= big[0] and r[1] >= big[1] and r[0] + r[2] <= big[0] + big[2] and r[1] + r[3] <= big[1] + big[3]


def overlap(a, b):
    return a[0] < b[0] + b[2] and b[0] < a[0] + a[2] and a[1] < b[1] + b[3] and b[1] < a[1] + a[3]


class Dzialka(unittest.TestCase):
    def test_site_matches_the_layout(self):
        site = tuple(const(n) for n in ("SiteX0", "SiteZ0", "SiteW", "SiteD"))
        self.assertEqual(layout.PARK_SITE, site)
        self.assertIn(layout.PARK_SITE, layout.MOUTH_CUTS)                     # the foundation lays nothing there
        self.assertEqual(const("ChodnikMiasta"), layout.PAVING_Y)

    def test_in_the_stations_block_on_the_sidewalk_of_z330(self):
        x, z, w, d = layout.PARK_SITE
        # the block's land inside its sidewalks (17 m off each road's axis) and north of the station's site
        d2 = layout.D2_SITE
        free = (70 + 17, d2[1] + d2[3], (400 - 17) - (70 + 17), (330 - 17) - (d2[1] + d2[3]))
        self.assertTrue(inside(layout.PARK_SITE, free), (layout.PARK_SITE, free))
        self.assertAlmostEqual(z + d, 330 - 17, places=6)                      # its gates open on the south sidewalk of Z330
        self.assertAlmostEqual(x + w / 2, (free[0] + free[0] + free[2]) / 2, places=6)   # in the middle of the block
        for other in [layout.D2_SITE, layout.SALON_SITE, layout.PULS_SITE, layout.E1_SITE] + layout.G1_SITE_RECTS:
            self.assertFalse(overlap(layout.PARK_SITE, other), other)

    def test_the_park_fits(self):
        # the owner's question: the estate's park (its side fences at x +-113.75, its south fence at z -150.2, its gate
        # alleys ending at z -100.05) inside the site, in the world's metres (the site is in plan units: x K)
        x, z, w, d = layout.PARK_SITE
        x0, x1, park_z0, fence_a = (const(n, OSIEDLE) for n in ("X0", "X1", "ParkZ0", "FenceA"))
        self.assertEqual((x0, x1, park_z0, fence_a), (-114.0, 114.0, -150.0, -102.0))
        half, north = w * K / 2, const("PolnocOsiedla")
        south = north - d * K
        self.assertGreaterEqual(half, const("PotrzebnaPolSzer"))
        self.assertLess(half - x1, .1)                                         # and no wide empty strip beside its fences
        self.assertLessEqual(south, const("PotrzebnePoludnie"))
        self.assertGreater(south, park_z0 - 1.0)
        self.assertEqual(north, -100.05)
        self.assertIn("Top(ParkPath, AxisX - 3.6f, AxisX + 3.6f, z1 + .6f, -100.05f, .035f);", OSIEDLE)
        # the free land of the block is far bigger than the park (the answer given to the owner: 383 x 141 m)
        self.assertGreater((383 - 87) * K, 228 + 150)
        self.assertGreater((313 - 204) * K, 48 * 2.9)

    def test_plot_g2_gets_no_sunken_base_under_the_park(self):
        import json
        plan = {b["id"]: b for b in json.loads((ROOT / "unity-tools/mistrzowie/plan_inventory.json").read_text(encoding="utf-8"))["buildings"]}
        g2 = plan["G2"]
        self.assertTrue(overlap(layout.PARK_SITE, (g2["x"] - g2["w"] / 2, g2["z"] - g2["d"] / 2, g2["w"], g2["d"])))
        self.assertEqual(layout.PARK_REPLACES, ("G2",))
        ground = (ROOT / "unity-tools/mistrzowie/legacy_foundation.py").read_text(encoding="utf-8")
        self.assertIn("for b in buildings if b['id'] not in PARK_REPLACES+STACJA_REPLACES+ARENA2_REPLACES+LAS_DWORCA_REPLACES+BANK_REPLACES]", ground)
        mapa = (ROOT / "unity-tools/mistrzowie/mapa_miasta.py").read_text(encoding="utf-8")
        self.assertNotIn('"G2"', mapa.split("WOLNE = ", 1)[1].split("\n", 1)[0])
        self.assertIn("BraxChampionsParkCentralny", mapa)


class Przenosiny(unittest.TestCase):
    def test_built_by_the_estates_own_generator_not_a_copy(self):
        self.assertIn("public static partial class BraxClaudeOsiedle", SRC)
        body = SRC.split("public static Transform ParkCentralnyDlaMiasta", 1)[1].split("public static class BraxChampionsParkCentralny", 1)[0]
        for call in ("Park();", "Guardhouse(AxisX - 7f, FenceA - 2.4f)", "GrassField(", "FlowerPatches(",
                     "FenceX(X0, X1, FenceA, 1.6f, (AxisX - 4f, AxisX + 4f), (28f, 32f), (51.6f, 55.4f));"):
            self.assertIn(call, body)
        self.assertLess(body.index("FenceX(X0, X1, FenceA"), body.index("Park();"))       # the fences first, as on the estate
        self.assertLess(body.index("Park();"), body.index("GrassField("))                 # the 3D grass last
        # the estate's own files are as they were: the generator's calls used above exist there
        for fn in ("static void Park()", "static void Guardhouse(float x, float z)", "static void GrassField(float x0, float x1, float z0, float z1)",
                   "static void FenceRun(bool alongX"):
            self.assertIn(fn, OSIEDLE)

    def test_the_estates_metres_are_not_scaled_again(self):
        self.assertNotIn("localScale", SRC)
        self.assertIn("NOT multiplied by K again", SRC)
        self.assertIn("public static Vector3 Przesuniecie => new Vector3(SrodekX * K, ChodnikMiasta * K - PoziomAlei, (SiteZ0 + SiteD) * K - PolnocOsiedla);", SRC)
        # the park's alleys (0.03 in its own heights) land on the city's sidewalk level
        self.assertEqual(const("PoziomAlei"), .03)
        self.assertIn("Top(ParkPath, AxisX - 3f, AxisX + 3f, z0 + 5f, zc - r + .4f, .03f);", OSIEDLE)

    def test_one_pass_starts_clean(self):
        body = SRC.split("static Transform CzescDlaMiasta", 1)[1].split("public static Transform ParkCentralnyDlaMiasta", 1)[0]
        for clear in ("mats.Clear()", "batches.Clear()", "groups.Clear()", "treeSpots.Clear()", "hardCells.Clear()", "hardRound.Clear()",
                      "pavedCells.Clear()", "clumps.Clear()", "kepyKand.Clear()", "grassMat = null"):
            self.assertIn(clear, body)
        self.assertIn("if (root) UnityEngine.Object.DestroyImmediate(root.gameObject);", body)   # nothing half-built stays

    def test_world_addressed_data_goes_with_the_move(self):
        body = SRC.split("static Transform CzescDlaMiasta", 1)[1].split("public static Transform ParkCentralnyDlaMiasta", 1)[0]
        self.assertIn("czesc.SetPositionAndRotation(przesuniecie, Quaternion.Euler(0f, obrot, 0f));", body)
        self.assertIn("var w = NaSwiat(k.x, k.y, obrot, przesuniecie); k.x = w.x; k.y = w.y; k.z += obrot;", body)              # the 3D grass's table (x, z)
        self.assertIn("t.dane.y[i] += przesuniecie.y;", body)
        self.assertIn('grassMat.SetVector("_MaskRect", new Vector4(przesuniecie.x + znak * MaskX0, przesuniecie.z + znak * MaskZ0, znak / (MaskW * MaskRes), znak / (MaskH * MaskRes)));', body)
        self.assertIn("CzescDlaMiasta(nazwa, przesuniecie, false, budowa);", SRC)
        self.assertIn("CzescDlaMiasta(nazwa, przesuniecie, polObrotu ? 180f : 0f, budowa);", SRC)                # the park is not turned
        self.assertIn("AssetDatabase.CopyAsset(MaskaZiemi, cel)", body)                   # a copy: the next part overwrites the picture
        shader = (ROOT / "unity-city/Assets/Claude/Shaders/OsiedleTrawa.shader").read_text(encoding="utf-8")
        self.assertIn("tex2D(_Mask, (w - _MaskRect.xy) * _MaskRect.zw)", shader)
        trawa = (ROOT / "unity-city/Assets/Claude/Runtime/BraxClaudeTrawa.cs").read_text(encoding="utf-8")
        self.assertIn("Mathf.FloorToInt(k.x / kawalek), cz = Mathf.FloorToInt(k.y / kawalek)", trawa)   # world x / z from the table

    def test_closed_where_the_villas_stood_and_edged(self):
        body = SRC.split("public static Transform ParkCentralnyDlaMiasta", 1)[1].split("public static class BraxChampionsParkCentralny", 1)[0]
        self.assertIn("FenceX(X0, X1, plotS, 1.6f, (AxisX - Half - .25f, AxisX + Half + .3f));", body)
        self.assertIn("FenceZ(plotS, FenceA, X0 + .25f, 1.6f); FenceZ(plotS, FenceA, X1 - .25f, 1.6f);", body)
        # the edging is not laid under the three gate alleys (coplanar surfaces flicker)
        self.assertIn("Bieg(zPolnoc - e, zPolnoc, (AxisX - 3.6f, AxisX + 3.6f), (28.4f, 31.6f), (52f, 55f));", body)
        self.assertIn("Top(ParkPath, 28.4f, 31.6f, zc + 1.9f, -100.05f, .03f);", OSIEDLE)
        self.assertIn("BoxMinMax(KerbStone, x0, x1, e0, yOtoczenia, z0, z1, false);", body)


class WBudowie(unittest.TestCase):
    def test_in_the_build_and_streamed(self):
        b = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
        self.assertIn('BraxChampionsPostep.Krok("Park Centralny z osiedla (kwartał dworca przy Z330)",()=>BraxChampionsParkCentralny.Zbuduj(null));', b)
        p = (ED / "BraxChampionsPodzial.cs").read_text(encoding="utf-8")
        self.assertIn('Strefa("Mistrzowie_Park_Centralny", "MIASTO MISTRZÓW | PARK CENTRALNY", 150f, 280f, 60000),', p)
        self.assertIn('public const string Nazwa = "MIASTO MISTRZÓW | PARK CENTRALNY";', SRC)

    def test_never_a_hole_in_the_ground(self):
        body = SRC.split("public static class BraxChampionsParkCentralny", 1)[1]
        self.assertIn("return Trawnik(parent);", body)
        self.assertIn("catch (Exception ex)", body)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI PARK_CENTRALNY " + brak', body)
        self.assertIn("c.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, .5f, z1 - z0);", body)

    def test_sources_required_and_verified_before_unity(self):
        w = (ROOT / ".github/workflows/mistrzowie-apk.yml").read_text(encoding="utf-8")
        sparse = w.split("sparse-checkout: |", 1)[1].split("- &mm_source", 1)[0]
        for script in ("fetch_osiedle.py", "panorama_osiedla.py", "tekstury_uslugi.py", "tekstury_b5.py"):
            self.assertIn("            unity-tools/claude/" + script + "\n", sparse)
            self.assertTrue((ROOT / "unity-tools/claude" / script).is_file())
        check = "python3 unity-tools/mistrzowie/verify_estate.py"
        fetch = "python3 unity-tools/claude/fetch_osiedle.py --mistrzowie"
        self.assertLess(w.index(check + " --checkout\n"), w.index(fetch + "\n"))
        self.assertLess(w.index("opencv-python-headless=="), w.index(fetch + "\n"))
        self.assertLess(w.index(fetch + "\n"), w.index(check + "\n"))
        self.assertLess(w.index(check + "\n"), w.index("unity-tools/mistrzowie/tekstury_glb_osobno.py"))
        self.assertNotIn(fetch + " ||", w)


if __name__ == "__main__":
    unittest.main()
