"""MIASTO MISTRZÓW - stajnia PRL, 2.12.2026: the owner's cars made with GPT ("kolejne samochody, które są zaakceptowane";
22:44 "te auta mają wejść tak, jak teraz wyglądają") and the Stars' new wheels (22:43 "każdy samochód ma mieć koła z
bieżnikiem", 22:46 "Koła możesz zrobić ty sam").

    python3 -B -m pytest -p no:cacheprovider unity-tools/mistrzowie/test_stajnia_auta_gpt_20261202.py

Checked without Blender and without Unity: the catalogue read from a stand-in car (his wheel nodes, the driver's door and the
axis of his door animation, the roof without the beacon, the scale that gives the pattern car's volume), the Stars' wheels
(tread blocks as geometry, the place and diameter of the old ones), the pack's shared textures, the encrypted packs in the
repository (nothing readable, GitHub's file limit) and the game's class that places the cars."""
import hashlib
import importlib.util
import json
import math
import os
import struct
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

import numpy as np

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
KL = ROOT / "unity-tools/mistrzowie/klasyki"
GPT = KL / "gpt"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
PRYW = ROOT / "unity-city/Prywatne"


def modul(p, nazwa):
    for d in (str(p.parent), str(KL), str(ROOT / "unity-tools/mistrzowie/salon")):
        if d not in sys.path: sys.path.insert(0, d)
    spec = importlib.util.spec_from_file_location(nazwa, p); M = importlib.util.module_from_spec(spec); spec.loader.exec_module(M)
    return M


def pudlo(x0, x1, y0, y1, z0, z1):
    P = np.array([[x, y, z] for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)], "<f4")
    I = np.array([0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3], "<u4")
    return P, I


def auto_na_probe(plik, kierownica_x=0.3, kogut=True):
    """a stand-in for a game car: a body 4 x 1.8 x 1.5 m on y 0.2 (+ a beacon and two mirrors), four wheels on *_Spin nodes
    under a root, the steering wheel, two front hinges; the hinge on +x opens by 60 degrees about -y in his animation"""
    b = bytearray(); widoki = []; acc = []
    def dodaj(a, typ, comp, mm=False):
        while len(b) % 4: b.append(0)
        widoki.append({"buffer": 0, "byteOffset": len(b), "byteLength": a.nbytes}); b.extend(a.tobytes())
        d = {"bufferView": len(widoki) - 1, "componentType": comp, "count": len(a) if a.ndim > 1 else len(a), "type": typ}
        if mm: d["min"] = a.min(0).tolist(); d["max"] = a.max(0).tolist()
        acc.append(d); return len(acc) - 1
    siatki = []; wezly = []
    def siatka(nazwa, czesci):
        P = np.concatenate([p for p, _ in czesci]); o = 0; I = []
        for p, i in czesci: I.append(i + o); o += len(p)
        I = np.concatenate(I).astype("<u4")
        siatki.append({"name": nazwa, "primitives": [{"attributes": {"POSITION": dodaj(P, "VEC3", 5126, True)}, "indices": dodaj(I, "SCALAR", 5125)}]})
        return len(siatki) - 1
    blacha = [pudlo(-.9, .9, .2, 1.7, -2, 2), pudlo(-1.05, -.9, 1.0, 1.1, .5, .6), pudlo(.9, 1.05, 1.0, 1.1, .5, .6)]
    if kogut: blacha.append(pudlo(-.1, .1, 1.7, 2.1, -.1, .1))
    # the body's panels cut fine (the biggest mesh of the car is its painted body)
    gesto = []
    for p, i in blacha:
        gesto.append((p, i))
    for k in range(40): gesto.append(pudlo(-.9, .9, .2, 1.7, -2 + k * .1, -2 + (k + 1) * .1))
    wezly.append({"name": "Body", "mesh": siatka("Body", gesto)})
    kolo = siatka("kolo", [pudlo(-.1, .1, -.3, .3, -.3, .3)])
    for nazwa, x, z in (("Wheel_Left_Front_Spin", .8, 1.3), ("Wheel_Right_Front_Spin", -.8, 1.3), ("Wheel_Left_Rear_Spin", .8, -1.2), ("Wheel_Right_Rear_Spin", -.8, -1.2)):
        wezly.append({"name": nazwa, "mesh": kolo}); wezly.append({"name": nazwa.replace("_Spin", "_Pivot"), "translation": [x, .3, z], "children": [len(wezly) - 1]})
    wezly.append({"name": "Steering_wheel", "mesh": siatka("kierownica", [pudlo(-.15, .15, -.15, .15, -.02, .02)]), "translation": [kierownica_x, 1.0, .4]})
    drzwi = siatka("drzwi", [pudlo(-.02, .02, 0, 1.0, -1.0, 0)])
    wezly.append({"name": "Left_Front_Hinge", "mesh": drzwi, "translation": [.92, .3, .9]}); zawias = len(wezly) - 1
    wezly.append({"name": "Right_Front_Hinge", "mesh": drzwi, "translation": [-.92, .3, .9]})
    wezly.append({"name": "Left_Rear_Hinge", "mesh": drzwi, "translation": [.92, .3, -.2]})
    korzen = {"name": "AUTO", "children": list(range(len(wezly)))}; wezly.append(korzen)
    # children of pivots must not be listed twice under the root
    dzieci = {c for n in wezly[:-1] for c in n.get("children", [])}
    korzen["children"] = [i for i in range(len(wezly) - 1) if i not in dzieci]
    t = np.array([0, 1, 2], "<f4"); k = math.radians(60) / 2
    q = np.array([[0, 0, 0, 1], [0, -math.sin(k), 0, math.cos(k)], [0, 0, 0, 1]], "<f4")
    j = {"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": [len(wezly) - 1]}], "nodes": wezly, "meshes": siatki,
         "animations": [{"name": "Left_Front_Open_Close", "samplers": [{"input": dodaj(t, "SCALAR", 5126, True), "output": dodaj(q, "VEC4", 5126), "interpolation": "LINEAR"}],
                         "channels": [{"sampler": 0, "target": {"node": zawias, "path": "rotation"}}]}],
         "bufferViews": widoki, "accessors": acc, "buffers": [{"byteLength": len(b)}]}
    js = json.dumps(j, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4)
    while len(b) % 4: b.append(0)
    Path(plik).write_bytes(b"glTF" + struct.pack("<II", 2, 28 + len(js) + len(b)) + struct.pack("<I", len(js)) + b"JSON" + js + struct.pack("<I", len(b)) + b"BIN\0" + bytes(b))


class Katalog(unittest.TestCase):
    def setUp(self):
        self.KS = modul(GPT / "katalog_stajni.py", "katalog_stajni")
        self.tmp = Path(tempfile.mkdtemp())

    def test_his_wheels_door_and_side_are_read_from_the_car(self):
        auto_na_probe(self.tmp / "a.glb")
        g = self.KS.auto(self.tmp / "a.glb")
        self.assertEqual([k["wezel"] for k in g["kola"]], ["Wheel_Right_Front_Spin", "Wheel_Left_Front_Spin", "Wheel_Right_Rear_Spin", "Wheel_Left_Rear_Spin"])
        for k in g["kola"]:
            self.assertAlmostEqual(k["srednica"], .6, places=3); self.assertAlmostEqual(k["srodek"][1], .3, places=3)
        self.assertTrue(g["kierowcaLewy"])                                   # glTF +x is the car's left (front +z)
        self.assertEqual(g["drzwi"], "Left_Front_Hinge")                     # the front hinge on the steering wheel's side
        # his animation turns the hinge about -y; Unity (glTFast: x, -y, -z, w) about +y; the game opens with a NEGATIVE
        # angle about doorAxis -> the axis handed to the game is (-x, y, z) of his
        self.assertEqual(g["drzwiOs"], [-0.0, -1.0, 0.0])

    def test_a_door_without_his_animation_is_not_invented(self):
        auto_na_probe(self.tmp / "b.glb", kierownica_x=-.3)
        g = self.KS.auto(self.tmp / "b.glb")
        self.assertFalse(g["kierowcaLewy"])                                  # the steering wheel on -x: the right-hand hinge has no clip of his
        self.assertEqual(g["drzwi"], ""); self.assertEqual(g["drzwiOs"], [0.0, 0.0, 0.0])

    def test_the_roof_is_measured_without_the_beacon_and_the_width_without_mirrors(self):
        auto_na_probe(self.tmp / "a.glb")
        g = self.KS.auto(self.tmp / "a.glb")
        self.assertAlmostEqual(g["dach"], 1.7, places=2)                     # not 2.1 (the beacon's top)
        self.assertAlmostEqual(g["blacha"], 1.8, places=2)                   # not 2.1 (the mirrors)

    def test_the_scale_gives_the_pattern_cars_volume_and_never_enlarges(self):
        s = self.KS.skala
        self.assertEqual(s(1.6, 1.4, 1.6, 1.4), 1.0)
        self.assertEqual(s(1.5, 1.3, 1.6, 1.4), 1.0)                         # a slimmer car is not blown up
        self.assertAlmostEqual(s(1.894, 1.811, 1.56, 1.515), 0.883, places=3)   # his Syrena 105
        self.assertEqual(s(3.0, 3.0, 1.5, 1.5), 0.85)                        # bounded
        # width x height x length of the scaled car = the pattern's (length nominal = the pattern's)
        k = s(1.74, 1.55, 1.625, 1.44)
        self.assertAlmostEqual((1.74 * k) * (1.55 * k) * k, 1.625 * 1.44, places=3)

    def test_the_catalogue_the_game_reads(self):
        d = self.tmp / "p"; d.mkdir()
        auto_na_probe(d / "probne_gpt.glb")
        (d / "probne_gpt.json").write_text(json.dumps({"dlugosc": 4.0, "szerokosc": 2.1, "wysokosc": 2.1, "trojkatyLod1": 123, "zrodlo": "x.glb"}))
        lista = self.tmp / "l.json"
        lista.write_text(json.dumps({"cel": "pojazdy_stajnia_01", "auta": [{"plik": "probne_gpt", "nazwa": "PRÓBNE", "wzor": "wzór (4000 mm)", "vmax": 120,
                                                                            "prawdziweSzerokosc": 1.6, "prawdziweWysokosc": 1.5}]}))
        self.KS.main(d, lista)
        a = json.loads((d / "auta.json").read_text(encoding="utf-8"))["auta"][0]
        s = self.KS.skala(1.8, 1.7, 1.6, 1.5)
        self.assertAlmostEqual(a["skala"], s, places=3); self.assertLess(a["skala"], 1.0)
        self.assertAlmostEqual(a["dlugosc"], 4.0 * s, places=2); self.assertAlmostEqual(a["dach"], 1.7 * s, places=2)
        self.assertAlmostEqual(a["rozstawOsi"], 2.5 * s, places=2); self.assertAlmostEqual(a["srednicaKola"], .6 * s, places=2)
        self.assertEqual(len(a["kola"]), 4); self.assertEqual(sorted(a["kolaPrzod"]), ["Wheel_Left_Front_Spin", "Wheel_Right_Front_Spin"])
        self.assertEqual(a["drzwi"], "Left_Front_Hinge"); self.assertTrue(a["kierowcaLewy"]); self.assertEqual(a["trojkatyLod1"], 123)
        k = json.loads((d / "katalog.json").read_text(encoding="utf-8"))
        self.assertEqual(list(k["auta"]), ["probne_gpt"]); self.assertEqual(k["cel"], "pojazdy_stajnia_01")

    def test_the_list_of_his_cars(self):
        L = json.loads((GPT / "stajnia_auta.json").read_text(encoding="utf-8"))
        self.assertEqual(L["cel"], "pojazdy_stajnia_01")
        self.assertEqual([a["plik"] for a in L["auta"]], ["nysa_milicja_gpt", "fiat_125p_gpt", "polonez_caro_tuning_gpt", "syrena_105_gpt", "maluch_classic_gpt",
                                                          "maluch_tuning_gpt", "trabant_601_classic_gpt", "trabant_601_tuning_gpt"])
        for a in L["auta"]:
            self.assertGreater(a["prawdziweSzerokosc"], 1.3); self.assertLess(a["prawdziweSzerokosc"], 2.0)
            self.assertGreater(a["prawdziweWysokosc"], 1.3); self.assertLess(a["prawdziweWysokosc"], 2.1)
            self.assertGreaterEqual(a["vmax"], 100)
        self.assertEqual([a["plik"] for a in L["auta"] if a.get("silnikTyl")], ["maluch_classic_gpt", "maluch_tuning_gpt"])


class KolaStarow(unittest.TestCase):
    def setUp(self):
        self.KO = modul(KL / "kola.py", "kola")

    def test_the_tread_is_geometry_and_the_wheel_keeps_its_size(self):
        R, szer = .4834, .24
        P, N, U, I = self.KO.kolo(R, szer, 20, "ciezarowa3d", "grafit")
        I = np.asarray(I).reshape(-1, 3)
        self.assertGreater(len(I), 4000); self.assertLess(len(I), 7000)      # eight wheels: under 50 k triangles together
        r = np.hypot(P[:, 1], P[:, 2])
        self.assertAlmostEqual(float(r.max()), R, places=3)                  # the blocks' tops are the old wheel's radius
        self.assertAlmostEqual(float(np.ptp(P[:, 0])), szer, delta=.03)
        # tread blocks: the tread's band has vertices on two levels (the blocks' tops and the grooves' floor, >= 10 mm apart)
        pas = (np.abs(P[:, 0] - P[:, 0].mean()) < szer * .45) & (r > R * .9)
        poziomy = np.unique(np.round(r[pas], 3))
        self.assertGreaterEqual(float(poziomy.max() - poziomy.min()), .010)
        # round the wheel the top level is broken by grooves: not every direction reaches the full radius
        kat = np.arctan2(P[pas, 2], P[pas, 1]); szczyt = np.abs(r[pas] - R) < .001
        self.assertGreater(len(np.unique(np.round(kat[szczyt], 2))), 40)
        self.assertEqual(len(P), len(N)); self.assertEqual(len(P), len(U))
        self.assertTrue(np.allclose(np.linalg.norm(N, axis=1), 1, atol=1e-3))
        self.assertTrue((U >= 0).all() and (U <= 1).all())                   # the old wheels' atlas (no new texture)

    def test_the_other_wheels_are_made_as_before(self):
        src = (KL / "kola.py").read_text(encoding="utf-8")
        self.assertIn('if styl == "ciezarowa3d": return _kolo_ciezarowe(R, szer, cale, kolor, n)', src)   # one early return: the other styles untouched

    def test_the_game_takes_the_stars_wheels_from_the_stables_pack(self):
        kl = (ED / "BraxChampionsKlasyki.cs").read_text(encoding="utf-8")
        self.assertIn('File.Exists(BraxMiastoAssety.Baza + BraxChampionsStajniaAuta.Paczka + "/" + plik + ".glb")', kl)
        src = (KL / "czesci/kola_starow.py").read_text(encoding="utf-8")
        self.assertIn('STARY = ("star_zielony", "star_pomaranczowy")', src)
        self.assertIn('KO.kolo(c["promien"], c["szerokosc"], 20, "ciezarowa3d", "grafit")', src)   # the old wheel's radius and width


class Paczka(unittest.TestCase):
    def test_one_file_for_an_image_several_cars_carry(self):
        SP = modul(GPT / "spakuj_stajnie.py", "spakuj_stajnie")
        tmp = Path(tempfile.mkdtemp()); d = tmp / "pojazdy_stajnia_01"; T = d / "_tekstury"
        (T / "a_gpt").mkdir(parents=True); (T / "b_gpt").mkdir()
        wspolny = os.urandom(900); (T / "a_gpt/a_gpt_1111111111__lin.jpg").write_bytes(wspolny); (T / "b_gpt/b_gpt_1111111111__lin.jpg").write_bytes(wspolny)
        (T / "a_gpt/a_gpt_2222222222.jpg").write_bytes(os.urandom(700)); (T / "b_gpt/b_gpt_3333333333.jpg").write_bytes(os.urandom(700))
        for k, wlasny in (("a_gpt", "a_gpt_2222222222.jpg"), ("b_gpt", "b_gpt_3333333333.jpg")):
            j = {"asset": {"version": "2.0"}, "images": [{"uri": "_tekstury/%s/%s_1111111111__lin.jpg" % (k, k)}, {"uri": "_tekstury/%s/%s" % (k, wlasny)}], "buffers": [{"byteLength": 4}]}
            SP.PS.zapisz(d / (k + ".glb"), j, b"\0\0\0\0")
        ile, linki = SP.wspolne(d)
        self.assertEqual((ile, linki), (1, 2))
        self.assertEqual(sorted(p.name for p in (T / "_wspolne").iterdir()), ["wspolne_1111111111__lin.jpg"])     # "__lin" kept: the importer reads it
        self.assertEqual((T / "_wspolne/wspolne_1111111111__lin.jpg").read_bytes(), wspolny)
        for k, wlasny in (("a_gpt", "a_gpt_2222222222.jpg"), ("b_gpt", "b_gpt_3333333333.jpg")):
            js, _ = SP.PS.czytaj(d / (k + ".glb"))
            self.assertEqual([i["uri"] for i in js["images"]], ["_tekstury/_wspolne/wspolne_1111111111__lin.jpg", "_tekstury/%s/%s" % (k, wlasny)])
            self.assertEqual(sorted(p.name for p in (T / k).iterdir()), [wlasny])

    def test_gloss_maps_go_1k_colour_and_normal_stay(self):
        from PIL import Image
        SP = modul(GPT / "spakuj_stajnie.py", "spakuj_stajnie")
        tmp = Path(tempfile.mkdtemp()); d = tmp / "p"; (d / "_tekstury/a_gpt").mkdir(parents=True)
        for n in ("kolor.jpg", "normal__lin.jpg", "orm__lin.jpg", "maly_orm__lin.jpg"):
            Image.new("RGB", (512, 512) if n.startswith("maly") else (2048, 2048), (120, 130, 140)).save(d / "_tekstury/a_gpt" / n, quality=80)
        j = {"asset": {"version": "2.0"}, "buffers": [{"byteLength": 4}],
             "images": [{"uri": "_tekstury/a_gpt/" + n} for n in ("kolor.jpg", "normal__lin.jpg", "orm__lin.jpg", "maly_orm__lin.jpg")],
             "textures": [{"source": 0}, {"source": 1}, {"source": 2}, {"source": 3}],
             "materials": [{"pbrMetallicRoughness": {"baseColorTexture": {"index": 0}, "metallicRoughnessTexture": {"index": 2}}, "normalTexture": {"index": 1},
                            "occlusionTexture": {"index": 2}},
                           {"pbrMetallicRoughness": {"metallicRoughnessTexture": {"index": 3}}}]}
        SP.PS.zapisz(d / "a_gpt.glb", j, b"\0\0\0\0")
        self.assertEqual(SP.polysk_1k(d), 1)
        rozm = {}
        for n in ("kolor.jpg", "normal__lin.jpg", "orm__lin.jpg", "maly_orm__lin.jpg"):
            with Image.open(d / "_tekstury/a_gpt" / n) as image:
                rozm[n] = image.size
        self.assertEqual(rozm, {"kolor.jpg": (2048, 2048), "normal__lin.jpg": (2048, 2048), "orm__lin.jpg": (1024, 1024), "maly_orm__lin.jpg": (512, 512)})

    def test_the_far_versions_are_light(self):
        """LOD1 about 28 k triangles (the rule: about 30 k far), welded before it is simplified, the wheels with a floor; the
        near car is the one he accepted and is only read"""
        src = (GPT / "lody_auta.py").read_text(encoding="utf-8")
        self.assertIn('opt("--lod1", 28000), opt("--lod2", 0)', src)
        self.assertIn("if cel <= 0: continue", src)
        self.assertIn("bmesh.ops.remove_doubles", src); self.assertIn('("lod1", CEL1, 1500, False)', src)
        self.assertEqual(src.count("zapisz(KAT / "), 1); self.assertIn('zapisz(KAT / ("%s_%s.glb" % (KEY, nazwa)))', src)

    def test_the_game_pack_in_the_repository(self):
        d = PRYW / "braxhorn-sklep-stajnia-auta-01"
        if not d.exists(): self.skipTest("the stable's game pack is not built yet")
        m = json.loads((d / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "pojazdy_stajnia_01")
        L = json.loads((GPT / "stajnia_auta.json").read_text(encoding="utf-8"))
        for a in L["auta"]:
            for s in (".glb", "_lod1.glb"): self.assertIn("pojazdy_stajnia_01/" + a["plik"] + s, m["files"])
            self.assertNotIn("pojazdy_stajnia_01/" + a["plik"] + "_lod2.glb", m["files"])      # 8-9 k broke the cars: not packed
        for f in ("pojazdy_stajnia_01/auta.json", "pojazdy_stajnia_01/katalog.json", "pojazdy_stajnia_01/kola_starow.json"): self.assertIn(f, m["files"])
        kola = [f for f in m["files"] if "/klasyk_star_" in f and f.endswith(".glb")]
        self.assertEqual(len(kola), 8)
        self.assertTrue(any("/_tekstury/_wspolne/" in f for f in m["files"]))
        self.assertFalse([f for f in m["files"] if f.endswith(".png") and "/_tekstury/" in f and "__lin" not in f and "kolor" in f])
        self.assertEqual(sorted(p.name for p in d.iterdir()), ["manifest.json"] + [p["name"] for p in m["parts"]] + ["recipient.crt", "recipient.pem.enc"])
        for part in m["parts"]:
            b = (d / part["name"]).read_bytes()
            self.assertEqual(len(b), part["bytes"]); self.assertEqual(hashlib.sha256(b).hexdigest(), part["sha256"])
            self.assertLessEqual(len(b), 100 * 1024 * 1024)                  # GitHub's limit of one file
            self.assertNotIn(b"glTF", b[:4096]); self.assertNotIn(b"_gpt", b[:200000])
        k = PRYW / "braxhorn-sklep-klasyki-01"
        for f in ("recipient.crt", "recipient.pem.enc"): self.assertEqual((d / f).read_bytes(), (k / f).read_bytes())


class Zrodla(unittest.TestCase):
    def test_his_originals_are_stored_encrypted_and_come_back_byte_for_byte(self):
        Z = modul(GPT / "zapisz_zrodla.py", "zapisz_zrodla")
        tmp = Path(tempfile.mkdtemp()); wzor = tmp / "wzor"; wzor.mkdir()
        subprocess.run(["openssl", "req", "-x509", "-newkey", "rsa:2048", "-nodes", "-keyout", str(tmp / "k.pem"), "-out", str(wzor / "recipient.crt"), "-days", "2",
                        "-subj", "/CN=test"], check=True, capture_output=True)
        (wzor / "recipient.pem.enc").write_bytes(b"zaszyfrowany klucz")
        opis = tmp / "ZRODLA-T.md"; opis.write_text("opis\n"); auto = tmp / "Auto.glb"; auto.write_bytes(b"glTF" + os.urandom(300000))
        Z.ROOT, Z.WZOR, Z.CZESC = tmp, wzor, 100000                          # small parts: the split is exercised
        Z.main("braxhorn-mistrzowie-test", opis, ["auto_gpt.glb=" + str(auto)], "skąd")
        d = tmp / "unity-city/Prywatne/braxhorn-mistrzowie-test"
        m = json.loads((d / "manifest.json").read_text(encoding="utf-8"))
        self.assertNotIn("target", m)                                        # a source: never staged by the shop's installer
        self.assertEqual(sorted(m["files"]), ["oryginal/ZRODLA-T.md", "oryginal/gpt_wlasciciel/auto_gpt.glb"])
        self.assertEqual(m["files"]["oryginal/gpt_wlasciciel/auto_gpt.glb"], hashlib.sha256(auto.read_bytes()).hexdigest())
        self.assertGreater(len(m["parts"]), 2)
        cms = b"".join((d / p["name"]).read_bytes() for p in m["parts"])
        self.assertEqual(hashlib.sha256(cms).hexdigest(), m["cmsSha256"]); self.assertNotIn(b"glTF", cms); self.assertNotIn(b"auto_gpt", cms)
        (tmp / "c.cms").write_bytes(cms)
        subprocess.run(["openssl", "cms", "-decrypt", "-binary", "-inform", "DER", "-in", str(tmp / "c.cms"), "-inkey", str(tmp / "k.pem"), "-out", str(tmp / "t.tar.gz")],
                       check=True, capture_output=True)
        self.assertEqual(hashlib.sha256((tmp / "t.tar.gz").read_bytes()).hexdigest(), m["tarSha256"])
        (tmp / "back").mkdir(); subprocess.run(["tar", "-xzf", str(tmp / "t.tar.gz"), "-C", str(tmp / "back")], check=True)
        self.assertEqual((tmp / "back/oryginal/gpt_wlasciciel/auto_gpt.glb").read_bytes(), auto.read_bytes())
        with self.assertRaises(SystemExit): Z.main("braxhorn-mistrzowie-test", opis, ["auto_gpt.glb=" + str(auto)], "skąd")   # originals are never overwritten

    def test_all_eight_originals_are_in_the_repository(self):
        nazwy = set()
        for n in ("-2", "-3", "-4"):
            m = json.loads((PRYW / ("braxhorn-mistrzowie-stajnia-zrodla-20261202" + n) / "manifest.json").read_text(encoding="utf-8"))
            nazwy |= {Path(f).stem for f in m["files"] if "/gpt_wlasciciel/" in f}
        self.assertEqual(nazwy, {"fiat_125p_gpt", "nysa_milicja_gpt", "maluch_126p_classic_gpt", "maluch_126p_tuning_gpt", "syrena_105_gpt", "polonez_caro_tuning_gpt",
                                 "trabant_601_tuning_gpt", "trabant_601_classic_gpt"})


class Gra(unittest.TestCase):
    def setUp(self):
        self.src = (ED / "BraxChampionsStajniaAuta.cs").read_text(encoding="utf-8")
        self.kod = "\n".join(l.split("//")[0] for l in self.src.splitlines())

    def test_the_car_is_placed_as_packed_nothing_is_modelled(self):
        k = self.kod
        self.assertIn('public const string Paczka = "pojazdy_stajnia_01";', k)
        self.assertIn("BraxMiastoAssety.Model(Paczka, plik)", k)
        for zakazane in ("new Mesh(", "CreatePrimitive", "new Material(", "SetColor(", "Shader.Find"): self.assertNotIn(zakazane, k)
        self.assertIn("BraxChampionsCarBuilder.ApplyCarPbr(copy);", k)       # the project's converter: his maps and his clear glass (BLEND) kept
        self.assertIn("copy.transform.localScale *= a.dlugosc * K / bounds.size.z;", k)
        self.assertIn("bounds.min.y", k)                                     # the tyres on the floor
        # his door clips never play by themselves
        self.assertIn("GetComponentsInChildren<Animation>(true)) UnityEngine.Object.DestroyImmediate(an);", k)
        self.assertIn("GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(an);", k)

    def test_the_shared_textures_are_imported_before_the_cars(self):
        k = self.kod
        self.assertIn('"/_tekstury/_wspolne"', k)
        self.assertLess(k.index("Wspolne(path);"), k.index("var source = BraxMiastoAssety.Model(Paczka, plik);"))
        self.assertLess(k.index("Wspolne(lodPath);"), k.index("BraxMiastoAssety.Model(Paczka, plik + koncowka)"))
        imp = (ROOT / "unity-city/Assets/Editor/Claude/BraxMiastoAssetyTekstury.cs").read_text(encoding="utf-8")
        self.assertIn('assetPath.Contains("/_tekstury/")', imp)             # the importer's rules cover _tekstury/_wspolne too

    def test_it_drives_on_his_wheels_and_opens_his_door(self):
        k = self.kod
        self.assertIn("a.kola != null && a.kola.Length == 4", k)
        self.assertIn("w.SetParent(kolo, true);", k)                         # his wheel node under the rolling pivot, not turned itself
        self.assertIn("if (a.kolaPrzod != null && a.kolaPrzod.Contains(nazwa)) skretne.Add(piasta);", k)
        self.assertIn("car.rollingWheels = toczace.ToArray(); car.steeringWheels = skretne.ToArray();", k)
        self.assertIn("car.doorHinge = zawias && os ? zawias : null;", k)    # no hinge or no axis of his: no pretend door
        self.assertIn("float strona = a.kierowcaLewy ? -1f : 1f;", k)        # glTFast negates x
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI STAJNIA_AUTO_KOLA "', k)
        # 23:47 "żeby chodziło na telefonie płynnie": the full car near, ~28 k beyond ~6 m, then nothing (a third level only
        # when the pack has one)
        self.assertIn("new LOD(.2f, copy.GetComponentsInChildren<Renderer>(true))", k)
        self.assertIn('new[] { ("_lod1", .07f), ("_lod2", .015f) }', k)
        self.assertIn("new LOD(.015f, ostatni.renderers)", k)               # whichever levels came, the last ends at 1.5 %
        for pole in ("dach", "skala", "rozstawOsi", "srednicaKola"): self.assertRegex(k, r"public float [^;]*\b" + pole + r"\b")

    def test_the_class_has_its_meta_and_starts_no_build(self):
        meta = (ED / "BraxChampionsStajniaAuta.cs.meta").read_text(encoding="utf-8")
        self.assertIn("guid: 7ba2ed648e8e831e5e51d81e1ed7b412", meta)
        for zakazane in ("BuildPipeline", "BuildPlayer", "workflow_dispatch", "Process.Start"): self.assertNotIn(zakazane, self.src)


if __name__ == "__main__":
    unittest.main()
