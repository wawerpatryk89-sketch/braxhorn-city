"""30.11.2026 14:08-14:10 (owner): the rims without tyres come from the collection's cars and stand on shelves in the tuning
zone ("Tak, felgi możesz zrobić z aut ... na regałach zrobić"); the bar stools are the region's own leather stool, the E1
bar's ("Hokery robiliśmy takie ładne, zrobione w miasto mistrzów ... to ja mam ci ściągać hokery?"); the Quad Park terrace's
glass rail is divided ("To jest jedna bryła wielka ... żadnych przedziałek")."""
import hashlib
import json
import re
import struct
import unittest
from e1_blender.inspect_e1 import inspect, vertices
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "unity-tools/mistrzowie"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SALON = (ED / "BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
KLUB = (ED / "BraxChampionsKlubKladow.cs").read_text(encoding="utf-8")
REK = (ED / "BraxChampionsRekwizyt.cs").read_text(encoding="utf-8")
E1 = (ED / "BraxChampionsE1Premium.cs").read_text(encoding="utf-8")
PREP = (TOOLS / "prepare_premium_models.py").read_text(encoding="utf-8")
FELGI = TOOLS / "salon/felgi"


def glb(path):
    with open(path, "rb") as f:
        f.read(12); n, _ = struct.unpack("<II", f.read(8)); return json.loads(f.read(n))


class Felgi(unittest.TestCase):
    def test_two_rims_cut_from_the_cars_pinned_and_without_tyres(self):
        names = re.search(r"Felgi = \{ ([^}]+) \}", REK).group(1).replace('"', "").replace(" ", "").split(",")
        self.assertEqual(names, ["s4", "r8"])        # (14:24: the 918's rim read bent - out)
        files = sorted(f.name for f in FELGI.glob("*.glb"))
        self.assertEqual(files, sorted("felga_%s.glb" % n for n in names))
        self.assertIn('P + "felgi/felga_" + Felgi[', REK)
        for name in files:
            blob = (FELGI / name).read_bytes()
            self.assertIn('    "%s": (%d, "%s")' % (name, len(blob), hashlib.sha256(blob).hexdigest()), PREP)
            g = glb(FELGI / name)
            # one rim: one node, the car's own materials, no tyre among them, nothing of the car's glass or paint extensions
            self.assertEqual([n.get("name") for n in g["nodes"]], ["BRAXHORN_felga"])
            mats = [m.get("name", "") for m in g["materials"]]
            self.assertTrue(mats); self.assertFalse([m for m in mats if re.search(r"tire|tyre|rubber", m, re.I)])
            self.assertLessEqual(set(g.get("extensionsUsed", [])), {"KHR_texture_basisu", "KHR_texture_transform"})
            lo = [1e9] * 3; hi = [-1e9] * 3; tris = 0
            for p in g["meshes"][0]["primitives"]:
                a = g["accessors"][p["attributes"]["POSITION"]]
                self.assertEqual(a["componentType"], 5126)                                  # plain floats: no quantisation left
                lo = [min(x, y) for x, y in zip(lo, a["min"])]; hi = [max(x, y) for x, y in zip(hi, a["max"])]
                tris += g["accessors"][p["indices"]]["count"] // 3
            dx, dy, dz = (h - l for l, h in zip(lo, hi))
            # upright on its base centre, its axle along z, a real 19-21 inch rim (0.48-0.54 m), far narrower than a pair
            self.assertAlmostEqual(lo[1], 0.0, delta=.002); self.assertAlmostEqual((lo[0] + hi[0]) / 2, 0.0, delta=.01)
            self.assertTrue(.47 < dy < .55 and abs(dx - dy) < .02, (name, dx, dy)); self.assertTrue(.15 < dz < .30, (name, dz))
            self.assertTrue(700 < tris < 2500, (name, tris))
        # the copy step runs with the models' preparation; the tool lies beside the rims
        self.assertIn("    felgi(dest)\n", PREP); self.assertTrue((TOOLS / "salon/felgi_z_aut.mjs").exists())
        # the cars they are cut from are the collection's
        for car in ("car_s4", "car_r8"):
            self.assertTrue((ROOT / "public/assets/cars-src" / (car + ".glb")).exists())

    def test_the_rims_stand_on_shelves_in_the_tuning_zone(self):
        self.assertIn("        SciankaFelg(b, y);\n", SALON)
        wall = SALON.split("static void SciankaFelg(", 1)[1].split("\n    }\n", 1)[0]
        # 16:58 "Te felgi … tragiczne … zrób lepiej sam": the rims made in code, one per design, square to the hall;
        # 17:38 "tam, gdzie masz te felgi na tą ścianę, wstaw to zdjęcie … tak goło": his photo the mural, the shelves gone,
        # the rims in black cradles on a black marble plinth before it
        self.assertNotIn("polki", wall)
        self.assertIn('var plakat = ObrazWlasciciela("plakat_felgi", FelgiFolder, false);', wall)
        # 17:59 "Ja bym dał jeszcze piętro nad felg[ami]" / 18:02 "Piętro": a high step behind the low one, half the rims on each
        self.assertIn("int n = BraxChampionsFelgiKod.Wzory.Length, kol = (n + 1) / 2; float krok = (px1 - px0) / kol;", wall)
        self.assertIn("KB(b, marmurCzarny, px0, px1, y, y + PietroH - .02f, pz0, pzS);", wall)
        self.assertIn("bool gora = i >= kol;", wall)
        # 18:17 "podest zrobił marmur czarny i jasny - jasny na górę, czarny boki"
        self.assertIn("b.BoxMinMax(marmurJasny, px0 - .01f, px1 + .01f, y + PietroH - .02f, y + PietroH, pz0 - .01f, pzS + .01f);", wall)
        self.assertIn("b.BoxMinMax(marmurJasny, px0 - .01f, px1 + .01f, y + CokolH - .02f, y + CokolH, pzS, pz1 + .01f);", wall)
        self.assertNotIn("blatCzarny", wall)
        # (21:07 his board: the light stone the floor's white stone, no beige limestone)
        self.assertIn('marmurJasny = BraxChampionsFoundation.Fotoskan("salon_auto_marmur_jasny", "marble_01", 3.6f, new Color(.92f, .92f, .91f), BraxChampionsFoundation.MeanMarble01);', SALON)
        self.assertIn("public const float MuralW = 7f, MuralH = 3.66f, CokolH = .36f, PietroH = .95f;", SALON)
        # 18:07 "te zdjęcie na całą szerokość i trochę daj śmiało niżej": as wide as the plinth (px1 - px0 = 7 m), from the
        # high step's top; cropped (not squashed) to stay under the ceiling (FFL1 - Slab1 - FFL0 = 4.82 m)
        self.assertIn("float px0 = xc - 3.5f, px1 = xc + 3.5f;", wall)
        self.assertIn("float my0 = y + PietroH + .06f, my1 = my0 + mh, mz = zs + .06f;", wall)
        self.assertIn("obc = .5f * (1f - mh / (mw * 941f / 1672f));", wall)
        self.assertLess(.95 + .06 + 3.66 + .06, 5.4 - .4 - .18)
        self.assertGreater(7 * 941 / 1672, 3.66); self.assertLess(.5 * (1 - 3.66 / (7 * 941 / 1672)), .04)   # at most 4 % off each edge
        self.assertIn("W.Kolizja(new Vector3(xc, y + PietroH * .5f, (pz0 + pz1) * .5f) * K", wall)   # one can't walk through it
        self.assertIn("BraxChampionsFelgiKod.Zbuduj(b, i, new Vector3(rx, yp + BraxChampionsFelgiKod.Rl + .045f, zf), Quaternion.identity);", wall)
        self.assertNotIn("R.Felga(", SALON)                                                       # the cut-out rims are off the wall
        self.assertIn("KB(b, marmurCzarny, px0, px1, y, y + CokolH - .02f, pzS, pz1);", wall)    # the low step
        self.assertIn("b.BoxMinMax(ledCzerwony, px0, px1, y + CokolH - .06f, y + CokolH - .03f, pz1, pz1 + .006f);", wall)   # a red LED line
        self.assertIn("// the cradle: two black chocks", wall)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_FELGI_PLAKAT', wall)        # never a silent hole
        self.assertIn('"STREFA TUNINGU"', wall)
        # clear of the service door (x 1095-1096.1) and of the configurator's screen (to x 1083.3)
        x0, x1 = (float(v) for v in re.search(r"FelgiX0 = ([0-9.]+)f, FelgiX1 = ([0-9.]+)f", SALON).groups())
        self.assertGreater(x0, 1084.5); self.assertLess(x1, 1094.9)
        self.assertNotIn("static void Kolo(", SALON)


class Hokery(unittest.TestCase):
    def test_the_regions_own_leather_stool_everywhere(self):
        # The E1 bar has its own seats. The salon and club use the previous shared library.
        poses, _ = inspect()["07"]["Hoker / skóra"]
        self.assertEqual(len(poses), 25)
        self.assertIn('Stool(21.792f+1.102f*i,-18.967f,.826f,Vector3.forward)', E1)
        seat = list(vertices("07", "Hoker / skóra", "Cloth"))
        self.assertTrue(.8 < max(y for _, y, _ in seat) < 1.)
        self.assertIn('public const string Biblioteka = "osiedle_wnetrza", HokerWlasciciela = "bar_hoker_skora_nosteam";', REK)
        self.assertIn("if (BraxMiastoAssety.Jest(Biblioteka))", REK); self.assertIn("BraxMiastoAssety.Model(Biblioteka, HokerWlasciciela)", REK)
        credits = (ROOT / "unity-city/Assets/Source/Mistrzowie/E1/CREDITS.md").read_text(encoding="utf-8")
        self.assertIn("bar_hoker_skora_nosteam.glb", credits)
        # the shared stand-in keeps its original cushion profile
        cushion = "new Vector2(.178f,0),new Vector2(.196f,.010f),new Vector2(.203f,.035f),new Vector2(.199f,.070f),new Vector2(.186f,.090f)"
        self.assertIn(cushion.replace(",", ", ").replace("f, 0)", "f, 0)"), REK.replace("new Vector2(.178f, 0)", "new Vector2(.178f, 0)"))
        # no antique stool left in the two buildings
        self.assertNotIn("R.Hoker,", SALON); self.assertNotIn("R.Hoker,", KLUB)
        self.assertEqual(SALON.count("R.HokerSkorzany(korzen, b,"), 3); self.assertEqual(KLUB.count("R.HokerSkorzany(korzen, b,"), 1)
        self.assertIn('R.HokerSkorzany(korzen, b, "SALON AUTO | konfigurator: hoker", new Vector3(kx + sx, y, 267.5f));', SALON)


class Taras(unittest.TestCase):
    def test_the_glass_rail_is_posts_panes_and_rails(self):
        rail = KLUB.split("void Odcinek(float x0, float x1, float z0, float z1, bool wzdluzX)", 1)[1].split("Odcinek(BX0, BX1, HZ0", 1)[0]
        self.assertIn("int n = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 1.3f));", rail)      # a post every ~1.3 m
        self.assertIn("P(T.czern, u0, u1, yd, yd + .07f, .035f);", rail)                     # the shoe rail
        self.assertIn("P(T.czern, u - .025f, u + .025f, yd + .07f, hr - .05f, .025f);", rail)   # a post
        self.assertIn("P(szklo, u0 + i * m + .045f, u0 + (i + 1) * m - .045f, yd + .10f, hr - .09f, .008f);", rail)   # a pane, clear of post, shoe and handrail
        self.assertIn("P(teak, u0, u1, hr - .05f, hr, .04f);", rail)
        self.assertNotIn("b.BoxMinMax(szklo, x0 + .05f, x1 - .05f, yd, hr - .06f", KLUB)      # the one slab is gone
        # the fascia and the roof's edge are divided
        self.assertIn("for (float z = HZ0 + .3f; z < HZ1 - .2f; z += 2.1f) b.BoxMinMax(T.czern, BX1 - .01f, BX1 + .015f, yg + .12f, yd - .07f, z - .012f, z + .012f);", KLUB)
        self.assertIn("b.BoxMinMax(T.czern, BX1 - .02f, BX1 + .04f, yd - .07f, yd + .02f, HZ0 - .04f, HZ1);", KLUB)

    def test_the_entrance_canopy_hangs_on_something(self):
        # 14:24 "ten daszek, na czym wisi ten daszek?": a steel frame, a wall plate, two tie rods from the roof's edge
        self.assertIn("foreach (float rz in new[] { d0 - 1.08f, d1 + 1.08f })", KLUB)
        self.assertIn("var gora = new Vector3(BX1 + .05f, yd - .22f, rz); var dol = new Vector3(BX1 + 1.75f, y + 2.93f, rz);", KLUB)
        self.assertIn("b.Tube(T.czern, gora, dol, .022f, 10);", KLUB)
        self.assertIn("b.BoxMinMax(T.czern, BX1 - .01f, BX1 + .03f, y + 2.6f, y + 2.96f, d0 - 1.3f, d1 + 1.3f);", KLUB)


if __name__ == "__main__":
    unittest.main()
