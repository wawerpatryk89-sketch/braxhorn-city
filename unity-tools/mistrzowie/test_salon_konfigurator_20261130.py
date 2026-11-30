"""30.11.2026 11:01 (owner, with his picture of the screen): "Ten obraz na ścianę konfiguratora i ma on być funkcjonalny że
zmieniasz kolor itd" - the showroom's configurator: his picture is the screen on the wall, a touch on a paint swatch repaints
the real AUDI S4 beside it and the car in the picture's PODGLĄD. Nothing drawn by the code: his picture, the collection's
car, the car's own paint material in another colour."""
import hashlib
import json
import re
import struct
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "unity-tools/mistrzowie"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
RT = ROOT / "unity-city/Assets/Mistrzowie"
SRC = (ED / "BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
KONF = (RT / "BraxChampionsKonfigurator.cs").read_text(encoding="utf-8")
ST = (RT / "BraxChampionsStanowisko.cs").read_text(encoding="utf-8")
PACK = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-salon-konfigurator-20261130"
sys.path.insert(0, str(TOOLS / "salon"))


def floats(name):
    return [float(x) for x in re.search(name + r" = \{ ([^}]+) \}", SRC).group(1).replace("f", "").split(",")]


def sha(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()


class Paczka(unittest.TestCase):
    def test_his_pictures_only_encrypted(self):
        m = json.loads((PACK / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(sorted(m["files"]), ["konfigurator/konfigurator.png"] +
                         ["konfigurator/podglad_%d_%s.png" % (i, n) for i, n in enumerate(
                             ("czerwony", "bialy", "czarny", "srebrny", "niebieski", "zielony", "pomaranczowy", "zolty"))] +
                         ["zrodlo/koncepcja_strefy.jpg"])
        for part in m["parts"]:
            self.assertEqual(sha(PACK / part["name"]), part["sha256"]); self.assertEqual((PACK / part["name"]).stat().st_size, part["bytes"])
        self.assertEqual(sha(PACK / "part-000.cms"), m["cmsSha256"])
        # the same transfer certificate as every other pack of his
        wzor = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-lototo-20261116"
        self.assertEqual(sha(PACK / "recipient.crt"), sha(wzor / "recipient.crt")); self.assertEqual(m["recipientCertificateSha256"], sha(wzor / "recipient.crt"))
        self.assertEqual((PACK / "part-000.cms").read_bytes()[:1], b"\x30")            # DER, not a picture
        # nothing of his in the clear: no picture of the configurator is tracked, the staged folder is ignored
        self.assertEqual(sorted(f.name for f in PACK.iterdir()), ["manifest.json", "part-000.cms", "recipient.crt", "recipient.pem.enc"])
        ignore = (ROOT / ".gitignore").read_text(encoding="utf-8")
        self.assertIn("unity-city/Assets/Source/Mistrzowie/SalonWlasciciel/\n", ignore); self.assertIn("unity-city/Assets/Source/Mistrzowie/SalonWlasciciel.meta\n", ignore)
        inst = (TOOLS / "install_owner_media.py").read_text(encoding="utf-8")
        self.assertIn('("braxhorn-mistrzowie-salon-konfigurator-20261130", "SalonWlasciciel",', inst)
        self.assertIn('public const string KonfFolder = "Assets/Source/Mistrzowie/SalonWlasciciel/konfigurator/";', SRC)


class Obraz(unittest.TestCase):
    def test_the_cut_out_and_the_swatches_are_the_tools_numbers(self):
        import konfigurator_podglady as k
        ox, oy = floats("KonfOtworX"), floats("KonfOtworY")
        self.assertEqual((ox[1], oy[1], ox[2], oy[2]), tuple(float(v) for v in k.HOLE))
        self.assertEqual((ox[0], ox[3], oy[0], oy[3]), (0.0, float(k.SIZE[0]), 0.0, float(k.SIZE[1])))
        self.assertIn("KonfPxW = 1916f, KonfPxH = 821f", SRC)
        pliki = re.search(r"KonfPliki = \{ ([^}]+) \}", SRC).group(1).replace('"', "").replace(" ", "").split(",")
        self.assertEqual(pliki, [c[0] for c in k.COLOURS]); self.assertEqual(len(pliki), 8)
        self.assertEqual(len(re.search(r"KonfNazwy = \{ ([^}]+) \}", SRC).group(1).split(",")), 8)
        self.assertEqual(len(re.findall(r"new Color\(", SRC.split("KonfLakiery =", 1)[1].split("};", 1)[0])), 8)
        # eight swatches, 4 x 2, apart from one another, left of the cut-out
        px, py = floats("KonfPolaX"), floats("KonfPolaY")
        self.assertEqual((len(px), len(py)), (8, 4))
        self.assertTrue(all(b > a for a, b in zip(px, px[1:]))); self.assertTrue(all(b > a for a, b in zip(py, py[1:])))
        self.assertLess(px[-1], ox[1]); self.assertGreater(py[0], oy[1]); self.assertLess(py[-1], oy[2])
        # the picture round the cut-out: a 3 x 3 grid without its middle (no T-junction, nothing over anything)
        self.assertIn("if (i == 1 && j == 1) continue;", SRC)
        self.assertIn("b.QuadUV(obraz, P(xa, yb), P(xa, ya), P(xb, ya), P(xb, yb), UV(xa, yb), UV(xa, ya), UV(xb, ya), UV(xb, yb));", SRC)
        # seen from the hall the picture's left is at the east; the game's frame: +x = the picture's right
        self.assertIn("Vector3 P(float px, float py) => new Vector3(kx + w * .5f - px / KonfPxW * w, y1 - py / KonfPxH * h, zs);", SRC)
        self.assertIn("ekran.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);", SRC)
        self.assertIn("ekran.position + ekran.right * ((u - .5f) * szer) + ekran.up * ((.5f - v) * wys)", KONF)
        # 1:1, the cut-out as sharp as the picture round it
        self.assertIn("ti.npotScale = TextureImporterNPOTScale.None;", SRC)
        # the counter after his picture of the zone (13:05 "Krzesła, biurko, tak samo"): black stone in one slab on a
        # recessed plinth, a thick rounded top reaching past the block; a tall plant in a black planter by the screen
        self.assertIn('blatCzarny = BraxChampionsFoundation.Fotoskan("salon_auto_blat_czarny", "marble_01", 2.6f,', SRC)
        # 16:52 "biurko z takim czerwonym akcentem, ładne, marmurowe": black marble on a red plinth, a red band under the top
        self.assertIn("b.RoundedBox(blatCzarny, new Vector3(kx, y + 1.015f, 266.5f), new Vector3(2.4f, .08f, .96f), .03f, 3);", SRC)
        self.assertIn("KB(b, marmurCzarny, kx - 1f, kx + 1f, y + .08f, y + .9f, 266.22f, 266.78f);", SRC)
        self.assertIn("b.BoxMinMax(czerwien, kx - .92f, kx + .92f, y, y + .08f, 266.3f, 266.7f);", SRC)
        self.assertIn("b.BoxMinMax(czerwien, kx - 1.005f, kx + 1.005f, y + .9f, y + .975f, 266.215f, 266.785f);", SRC)
        self.assertIn("Donica(b, kx + 4.1f, y, BZ0 + Wall + .42f, .6f, .6f, .62f, 2);", SRC)
        # without his pack: the three catalogue screens stay, a warning, no configurator
        self.assertIn("if (!EkranKonfiguratora(b, kx, y))", SRC); self.assertIn("DO POPRAWKI SALON_AUTO_KONFIGURATOR the owner's picture is missing", SRC)

    def test_the_repaint_changes_the_paint_only(self):
        try:
            import numpy as np
            from PIL import Image
        except ImportError:
            self.skipTest("numpy / Pillow not installed")
        import konfigurator_podglady as k
        # a stand-in of his picture's size: a dark panel, a saturated red body, a white highlight and grey rims in the cut-out
        a = np.full((k.SIZE[1], k.SIZE[0], 3), 12, np.uint8)
        x0, y0, x1, y1 = k.HOLE
        a[y0 + 60:y0 + 200, x0 + 100:x0 + 600] = (190, 10, 12)
        a[y0 + 80:y0 + 90, x0 + 200:x0 + 260] = (250, 250, 250)
        cx, cy, r = k.RIMS[0]; a[y0 + cy - 10:y0 + cy + 10, x0 + cx - 10:x0 + cx + 10] = (200, 12, 12)       # a caliper behind the rim
        a[300:340, 100:200] = (190, 10, 12)                                           # a red swatch outside the cut-out
        with tempfile.TemporaryDirectory() as tmp:
            src = Path(tmp) / "obraz.png"; Image.fromarray(a).save(src)
            k.warianty(str(src), str(Path(tmp) / "out"))
            out = Path(tmp) / "out"
            self.assertEqual(out.joinpath("konfigurator.png").read_bytes(), src.read_bytes())       # his file, byte for byte
            names = sorted(f.name for f in out.glob("podglad_*.png")); self.assertEqual(len(names), 8)
            crop = a[y0:y1, x0:x1].astype(int)
            v = [np.asarray(Image.open(out / n).convert("RGB")).astype(int) for n in names]
            self.assertEqual(v[0].shape, (y1 - y0, x1 - x0, 3))
            self.assertTrue((v[0] == crop).all())                                      # red = his picture untouched
            body = (130, 350)                                                          # a point of the body
            blue, white, black, yellow = v[4][body], v[1][body], v[2][body], v[7][body]
            self.assertTrue(blue[2] > 150 and blue[0] < 40); self.assertTrue(min(white) > 200)
            self.assertTrue(max(black) < 60); self.assertTrue(yellow[0] > 180 and yellow[1] > 150 and yellow[2] < 60)
            for vv in v[1:]:
                self.assertTrue((vv[85, 230] == (250, 250, 250)).all())                # the highlight stays
                self.assertTrue((vv[cy, cx] == (200, 12, 12)).all())                   # the caliper stays red
                self.assertTrue((vv[0] == crop[0]).all() and (vv[-1] == crop[-1]).all())   # the cut-out's edges: his pixels
                self.assertTrue((vv[:, 0] == crop[:, 0]).all() and (vv[:, -1] == crop[:, -1]).all())


class Gra(unittest.TestCase):
    def test_a_touch_on_a_swatch_repaints_the_car_and_the_picture(self):
        self.assertIn("public sealed class BraxChampionsKonfigurator : MonoBehaviour, IBraxInterakcja, IBraxStanowisko, IBraxStanowiskoBezKredytu", KONF)
        self.assertIn("BraxChampionsStanowisko.Wejdz(this, 0);", KONF)
        self.assertIn("BraxChampionsStanowisko.Kadruj(cam, ekran.position, -ekran.forward, ekran.up, szer, wys, out oko, out obrot);", KONF)
        self.assertIn("if (ui.Dotyk(a, b, c, d)) { trybFelg = false; Wybierz(k); }", KONF)
        # the picture's car: the cut-out's material swapped; the real car: a property block on the paint's slots (the shared
        # material is never written), over what the car builder set, the car's own paint kept for the first swatch
        self.assertIn("podglad.sharedMaterial = podglady[wybrany];", KONF)
        self.assertIn("r.GetPropertyBlock(blok, g);", KONF); self.assertIn("r.SetPropertyBlock(blok, g);", KONF)
        self.assertIn("blok.SetColor(Kolor, wybrany == 0 ? wlasny[i] : lakiery[wybrany]);", KONF)
        self.assertNotRegex(KONF, r"\.sharedMaterials?\[[^\]]*\]\.SetColor|\.material\b")
        self.assertIn('Shader.PropertyToID("_Color")', KONF)
        # the choice is kept; ZOBACZ AUTO turns the camera to the real car
        self.assertIn("PlayerPrefs.SetInt(Zapis, wybrany);", KONF); self.assertIn('naAuto ? "EKRAN" : "ZOBACZ AUTO"', KONF)
        # nothing drawn by the code
        for banned in ("new Texture2D", "SetPixels", "PrimitiveType", "new Mesh"):
            self.assertNotIn(banned, KONF)
        # not a casino game: no casino credit in its top bar; the casino's games keep theirs
        self.assertIn("ui.Rama(gra.Tytul(indeks), !(gra is IBraxStanowiskoBezKredytu));", ST)
        self.assertIn("public void Rama(string tytul, bool zKredytem = true)", ST)
        meta = (RT / "BraxChampionsKonfigurator.cs.meta").read_text(encoding="utf-8")
        self.assertRegex(meta, r"guid: [0-9a-f]{32}\n")
        ruch = (ED / "BraxChampionsRuchome.cs").read_text(encoding="utf-8")
        self.assertIn("foreach (var c in All<BraxChampionsKonfigurator>(scene)) { D(c.samochod); if (c.podglad) D(c.podglad.transform); }", ruch)

    def test_the_car_is_the_red_audi_saloon_and_its_paint_is_a_plain_material(self):
        m = re.search(r'new Auto \{ plik = "(car_[a-z0-9]+)", nazwa = "([^"]+)", dlugosc = [0-9.]+f, x = ([0-9.]+)f, z = ([0-9.]+)f, yaw = [-0-9.]+f, lakier = "([^"]+)"', SRC)
        self.assertEqual((m.group(1), m.group(2), m.group(5)), ("car_s4", "AUDI S4", "body"))
        self.assertEqual(SRC.count("lakier = \""), 1)
        # it stands by the configurator (the counter at x 1080, the screen on the south wall)
        self.assertLess(abs(float(m.group(3)) - 1080.0), 10.0); self.assertLess(float(m.group(4)) - 262.0, 8.0)
        # the GLB really has that material, without a colour map (a colour alone repaints it), and it is the body
        glb = ROOT / "public/assets/cars-src/car_s4.glb"
        with open(glb, "rb") as f:
            f.read(12); n, _ = struct.unpack("<II", f.read(8)); g = json.loads(f.read(n))
        mats = [i for i, mt in enumerate(g["materials"]) if mt.get("name") == "body"]
        self.assertEqual(len(mats), 1)
        pbr = g["materials"][mats[0]].get("pbrMetallicRoughness", {})
        self.assertNotIn("baseColorTexture", pbr)
        r, gg, bb = pbr["baseColorFactor"][:3]; self.assertTrue(r > .5 and gg < .1 and bb < .1)            # red
        tris = {}
        for me in g["meshes"]:
            for p in me["primitives"]:
                tris[p.get("material")] = tris.get(p.get("material"), 0) + g["accessors"][p["indices"]]["count"] // 3
        self.assertEqual(max(tris, key=tris.get), mats[0])                                                 # the biggest: the body
        # read before the PBR conversion replaces the materials; wired after the cars stand
        self.assertLess(SRC.index("if (ms[i] && ms[i].name == a.lakier) konfLakier.Add((r, i));"), SRC.index("BraxChampionsCarBuilder.ApplyCarPbr(copy);"))
        self.assertIn("        PodlaczKonfigurator();\n", SRC)
        self.assertIn("konfigurator = null; konfAuto = null; konfAutoStoi = false; konfLakier.Clear();", SRC)


if __name__ == "__main__":
    unittest.main()
