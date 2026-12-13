"""Modele współdzielone z Miastem Mistrzów. Próbki lokalne, bez połączeń sieciowych."""
import contextlib
import hashlib
import io
import json
import os
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from PIL import Image

import fetch_polyhaven as ph
import fetch_region as region
import fetch_osiedle as estate


class ModeleMM(unittest.TestCase):
    mid = "croissant"

    @classmethod
    def setUpClass(cls):
        cls.png = {}
        for width in (1024, 2048, 4096):
            out = io.BytesIO()
            Image.new("L", (width, width), 80).save(out, "PNG")
            cls.png[width] = out.getvalue()

    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.dest = self.root / "models" / self.mid
        self.report, self.data = {"models": {}}, {}
        self.env = patch.dict(os.environ, GITHUB_REF_NAME="claude/miasto-opus-20261031", GITHUB_EVENT_PATH="")
        self.env.start()
        self.addCleanup(self.env.stop)
        quiet = contextlib.redirect_stdout(io.StringIO())
        quiet.__enter__()
        self.addCleanup(quiet.__exit__, None, None, None)

    def variant(self, size, second=None, uri="textures/color.png"):
        def info(path, content):
            url = f"https://dl.polyhaven.org/file/ph-assets/Models/{size}/{path}"
            self.data[url] = content
            return {"url": url, "md5": hashlib.md5(content).hexdigest(), "size": len(content)}
        model = {"buffers": [{"uri": "mesh.bin", "byteLength": 4}],
                 "images": [{"uri": uri}, {"uri": "textures/normal.png"}]}
        asset = info("model.gltf", json.dumps(model).encode())
        asset["include"] = {"mesh.bin": info("mesh.bin", b"mesh"),
                            "textures/color.png": info("color.png", self.png[size]),
                            "textures/normal.png": info("normal.png", self.png[second or size])}
        return {"gltf": asset}

    def fetch(self, variants):
        with patch.object(region, "ROOT", self.root), patch.object(region, "files", return_value={"gltf": variants}), \
                patch.object(region, "get", side_effect=self.data.__getitem__):
            region.model(self.mid, "1k", self.report)
        return self.report["models"][self.mid]

    def stary_cache(self, second=1024):
        variant = self.variant(1024, second)["gltf"]
        ph._download_model(self.dest, self.mid, variant, self.data.__getitem__, 1024, [])

    def test_nie_pobieraj_nowego_1k_w_r1(self):
        with self.assertRaisesRegex(ValueError, "minimum 2K"):
            self.fetch({"1k": self.variant(1024)})
        self.assertFalse(self.dest.exists())

    def test_tylko_miasto_r1(self):
        self.assertTrue(ph.r1_android())
        event = self.root / "event.json"
        os.environ["GITHUB_EVENT_PATH"] = str(event)
        for zone in ("osiedle", "oba", "miasto"):
            event.write_text(json.dumps({"inputs": {"rejon": zone}}))
            self.assertEqual(ph.r1_android(), zone == "miasto")
        os.environ["GITHUB_REF_NAME"] = "claude/region-20261030"
        self.assertFalse(ph.r1_android())

    def test_ulepszenie_kompletu_zachowuje_meta_i_nazwe_glowna(self):
        self.stary_cache()
        log = io.StringIO()
        with contextlib.redirect_stdout(log):
            self.assertIn("NIE SPEŁNIA 2K", self.fetch({"1k": self.variant(1024)}))
            self.assertEqual(self.report["modelsBelow2k"], {self.mid: 1024})
        self.assertIn("::warning::R1 MODEL croissant NIE SPEŁNIA 2K", log.getvalue())
        meta = self.dest / "croissant.gltf.meta"
        meta.write_bytes(b"original guid")
        self.assertIn("2K+", self.fetch({"2k": self.variant(2048), "1k": self.variant(1024)}))
        self.assertEqual(self.report["modelsBelow2k"], {})
        self.assertEqual(meta.read_bytes(), b"original guid")
        self.assertTrue((self.dest / "croissant.gltf").exists())
        self.assertEqual((self.dest / "textures/color.png").read_bytes(), self.png[2048])
        self.assertIn("cache", self.fetch({}))

    def test_odtworzenie_brakujacego_bufora_i_uszkodzonej_mapy(self):
        variants = {"2k": self.variant(2048)}
        self.fetch(variants)
        (self.dest / "mesh.bin").unlink()
        self.assertIn("Poly Haven", self.fetch(variants))
        (self.dest / "textures/normal.png").write_bytes(b"error")
        self.assertIn("Poly Haven", self.fetch(variants))

    def test_nie_pobieraj_ponownie_pelnego_4k(self):
        self.fetch({"2k": self.variant(4096)})
        with patch.object(region, "ROOT", self.root), patch.object(region, "files") as api:
            region.model(self.mid, "1k", self.report)
            api.assert_not_called()
        self.assertEqual(ph._inspect_gltf(self.dest, self.mid), [4096, 4096])

    def test_niepublikowanie_blednej_sumy_braku_pliku_i_zanizonej_mapy(self):
        self.stary_cache()
        for failure in ("hash", "missing", "low", "transfer"):
            with self.subTest(failure=failure):
                item = self.variant(2048, 1024 if failure == "low" else 2048)
                incl = item["gltf"]["include"]
                if failure == "hash":
                    incl["textures/color.png"]["md5"] = "0" * 32
                if failure == "missing":
                    del incl["mesh.bin"]
                if failure == "transfer":
                    del self.data[incl["textures/normal.png"]["url"]]
                self.assertIn("NIE SPEŁNIA 2K (cache", self.fetch({"2k": item}))
                self.assertEqual(ph._inspect_gltf(self.dest, self.mid), [1024, 1024])

    def test_zachowaj_lepszy_oryginal(self):
        self.stary_cache(4096)
        self.fetch({"2k": self.variant(2048)})
        self.assertEqual(ph._inspect_gltf(self.dest, self.mid), [1024, 4096])

    def test_rollback_przy_przerwaniu_publikacji(self):
        self.stary_cache()
        replace = Path.replace
        def interrupt(path, target):
            if path.parent.name.startswith(".r1-gltf-"):
                raise KeyboardInterrupt
            return replace(path, target)
        with patch.object(Path, "replace", interrupt), self.assertRaises(KeyboardInterrupt):
            self.fetch({"2k": self.variant(2048)})
        self.assertEqual(ph._inspect_gltf(self.dest, self.mid), [1024, 1024])
        self.assertEqual(list(self.dest.parent.iterdir()), [self.dest])

    def test_odrzuc_obce_uri_w_modelu_i_zalacznikach(self):
        for uri in ("../x", "textures/%2E%2E/x", "https://example.org/x", "/tmp/x", r"..\x", "data:x"):
            with self.subTest(uri=uri), self.assertRaises(ValueError):
                ph._relative_uri(uri)
        self.stary_cache()
        self.assertIn("NIE SPEŁNIA 2K", self.fetch({"2k": self.variant(2048, uri="../x"), "1k": self.variant(1024)}))
        item = self.variant(2048)
        item["gltf"]["include"]["%2e%2e/x.bin"] = item["gltf"]["include"]["mesh.bin"]
        self.assertIn("NIE SPEŁNIA 2K (cache", self.fetch({"2k": item}))
        self.assertFalse((self.dest.parent / "x.bin").exists())

    def test_wszystkie_grupy_modeli_sprawdzane_przed_odczytem_cache(self):
        class KoniecModeli(Exception):
            pass
        for module in (ph, estate):
            with self.subTest(script=module.__name__), patch.object(module, "ROOT", self.root), \
                    patch.object(module, "TEXTURES", {}), patch.object(ph, "fetch_model_mm") as model, \
                    patch.object(module, "get", side_effect=KoniecModeli), \
                    patch.object(module, "files", side_effect=AssertionError("Nieoczekiwane API")):
                with self.assertRaises(KoniecModeli):
                    module.main()
                self.assertEqual([c.args[1] for c in model.call_args_list], module.MODELS)
        with patch.object(region, "ROOT", self.root), patch.object(ph, "fetch_model_mm") as model, \
                patch.object(region, "files", side_effect=AssertionError("Nieoczekiwane API")):
            for mid in region.MODELS_2K + region.MODELS_1K_PLANTS + region.MODELS_1K:
                region.model(mid, "1k", self.report)
            self.assertEqual(model.call_count, 196)

    def test_wybierz_2k_a_przy_braku_4k(self):
        variants = {"1k": self.variant(1024), "4k": self.variant(4096), "2k": self.variant(2048)}
        self.assertIn("Poly Haven 2k", self.fetch(variants))
        (self.dest / "mesh.bin").unlink()
        del variants["2k"]
        self.assertIn("4K+ (Poly Haven 4k", self.fetch(variants))
        self.assertEqual(ph._inspect_gltf(self.dest, self.mid), [4096, 4096])
        self.assertIn("4K+ (cache", self.fetch({"2k": self.variant(2048)}))

    def test_pusty_cache_i_zerwany_transfer_bez_czesciowego_modelu(self):
        item = self.variant(2048)
        item["gltf"]["include"]["mesh.bin"]["size"] += 1
        with self.assertRaises(ValueError):
            self.fetch({"2k": item})
        self.assertFalse(self.dest.exists())
        self.assertEqual(self.report["models"], {})

    def pbr(self, widths):
        api = {}
        for channel in ("Diffuse", "nor_gl", "arm"):
            api[channel] = {}
            for res, width in widths.items():
                name = channel + "_" + res
                out = io.BytesIO()
                Image.new("RGB", (width, 24), (32, 64, 128)).save(out, "JPEG")
                self.data[name] = out.getvalue()
                api[channel][res] = {"jpg": {"url": name}}
        return api

    def test_pbr_wyzsza_rozdzielczosc_i_naprawa_niepelnego_4k(self):
        api = self.pbr({"2k": 2048, "4k": 4096})
        dst = self.root / "textures" / "granite_tile"
        dst.mkdir(parents=True)
        color = dst / "diffuse.jpg"
        color.write_bytes(self.data["Diffuse_4k"])
        with patch.object(region, "get", side_effect=self.data.__getitem__) as get, \
                patch.object(region, "files", return_value=api):
            region.texture(dst.name, {"textures": {}}, root=self.root)
            self.assertEqual([c.args[0] for c in get.call_args_list], ["nor_gl_4k", "arm_4k"])
            self.assertEqual(color.read_bytes(), self.data["Diffuse_4k"])
            self.assertEqual(region._sprawdz_mapy(dst), ((4096, 24),) * 3)
            get.reset_mock()
            region.texture(dst.name, {"textures": {}}, root=self.root)
            get.assert_not_called()

    def test_pbr_nominalne_2k_okazuje_sie_1k(self):
        api = self.pbr({"2k": 1024, "4k": 4096})
        with patch.object(region, "get", side_effect=self.data.__getitem__), patch.object(region, "files", return_value=api):
            region.texture("stone", {"textures": {}}, root=self.root)
            self.assertEqual(region._sprawdz_mapy(self.root / "textures/stone"), ((4096, 24),) * 3)
            for channel in api:
                del api[channel]["4k"]
            report = {"textures": {}}
            with self.assertRaisesRegex(ValueError, "brak kompletu 2K"):
                region.texture("wood", report, root=self.root)
            self.assertFalse(list((self.root / "textures/wood").glob("*.jpg")))
            self.assertEqual(report["texturesBelow2k"], {"wood": 1024})
            self.assertNotEqual(report["textures"]["wood"], "ok")

    def test_komplet_osiedla_w_r1_bez_powiekszania(self):
        api = self.pbr({"2k": 2048, "4k": 4096})
        with patch.object(region, "get", side_effect=self.data.__getitem__), patch.object(estate, "files", return_value=api):
            maps = estate._r1_maps("wood", {"albedo.jpg": 0})
            self.assertTrue(all(m.size == (2048, 24) for m in maps))
            maps = estate._r1_maps("wood", {"albedo.jpg": 4096, "normal.jpg": 0})
            self.assertTrue(all(m.size == (4096, 24) for m in maps))
            del api["nor_gl"]["4k"]
            with self.assertRaises(ValueError):
                estate._r1_maps("wood", {"albedo.jpg": 4096, "normal.jpg": 0})

    def test_stary_rejon_bez_zmiany_kolejnosci(self):
        os.environ["GITHUB_REF_NAME"] = "claude/region-20261030"
        variants = {"1k": self.variant(1024), "2k": self.variant(2048)}
        self.assertIn("1k", self.fetch(variants))
        self.assertEqual(ph._inspect_gltf(self.dest, self.mid), [1024, 1024])
