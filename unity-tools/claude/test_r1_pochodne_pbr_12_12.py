"""PBR w pamięci R1. Małe lokalne próbki JPEG bez sieci i bez uruchamiania Unity."""
from importlib.util import find_spec
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch

import fetch_region as fetch


@unittest.skipUnless(find_spec("PIL") and find_spec("numpy"), "test przetwarzania wymaga Pillow i numpy")
class PochodnePbr(unittest.TestCase):
    def setUp(self):
        tmp = TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.katalog = self.root / "textures"
        self.raport = {"textures": {}, "missing": []}
        for zmiana in (patch.object(fetch, "ROOT", self.root), patch("builtins.print")):
            zmiana.start()
            self.addCleanup(zmiana.stop)

    def skan(self, nazwa):
        from PIL import Image
        folder = self.katalog / nazwa
        folder.mkdir(parents=True, exist_ok=True)
        for plik, rgb in (("diffuse", (15, 67, 189)), ("normal", (128, 128, 253)), ("arm", (255, 156, 38))):
            Image.new("RGB", (20, 12), rgb).save(folder / (plik + ".jpg"))
        return folder

    def test_brak_lub_uszkodzenie_jednej_mapy_odbudowuje_komplet(self):
        from PIL import Image
        src = self.skan("blue_metal_plate")
        dst = self.skan("lakier_blacha")
        for mapa, uszkodzenie in (("normal", None), ("arm", b""), ("diffuse", b"uszkodzony JPEG")):
            with self.subTest(mapa=mapa):
                cel = dst / (mapa + ".jpg")
                if uszkodzenie is None:
                    cel.unlink()
                else:
                    cel.write_bytes(uszkodzenie)
                fetch.odbarwiona(self.raport, src.name, dst.name)
                self.assertFalse(self.raport["missing"])
                for nazwa in ("normal.jpg", "arm.jpg"):
                    self.assertEqual((src / nazwa).read_bytes(), (dst / nazwa).read_bytes())
                with Image.open(dst / "diffuse.jpg") as obraz:
                    self.assertEqual(obraz.size, (20, 12))
                    self.assertEqual(len(set(obraz.getpixel((0, 0)))), 1)
        with patch.object(fetch, "_odbarw_kolor") as obrobka:
            fetch.odbarwiona(self.raport, src.name, dst.name)
            obrobka.assert_not_called()
        self.assertEqual(self.raport["textures"][dst.name], "already")

    def test_niepelne_zrodla_nie_odslaniaja_samego_koloru_i_nie_blokuja_innych(self):
        for src in ("blue_metal_plate", "grey_tiles", "rough_linen", "box_profile_metal_sheet"):
            self.skan(src)
        (self.katalog / "blue_metal_plate/arm.jpg").unlink()
        (self.katalog / "rough_linen/normal.jpg").write_bytes(b"")
        stary = self.skan("lakier_blacha")
        (stary / "arm.jpg").unlink()
        fetch.lakier_blacha(self.raport)
        self.assertEqual(set(self.raport["textures"]), {"plyty_szare", "blacha_rabek"})
        self.assertEqual(len(self.raport["missing"]), 2)
        for nazwa in ("lakier_blacha", "plotno_parasol"):
            self.assertTrue(any(w.startswith("tex:" + nazwa + " ") for w in self.raport["missing"]))
            self.assertFalse((self.katalog / nazwa / "diffuse.jpg").exists())

    def test_awaria_obrobki_uzywa_pelnego_zrodla_i_ponawia_potem(self):
        src = self.skan("grey_tiles")
        dst = self.katalog / "plyty_szare"
        przed = {p.name: p.read_bytes() for p in src.iterdir()}
        with patch.object(fetch, "_odbarw_kolor", side_effect=RuntimeError("awaria filtra")):
            fetch.odbarwiona(self.raport, src.name, dst.name)
        self.assertEqual({p.name: p.read_bytes() for p in dst.iterdir()}, przed)
        self.assertIn("bez odbarwienia", self.raport["textures"][dst.name])
        fetch.odbarwiona(self.raport, src.name, dst.name)
        self.assertNotEqual((dst / "diffuse.jpg").read_bytes(), przed["diffuse.jpg"])
        self.assertEqual({p.name: p.read_bytes() for p in src.iterdir()}, przed)

    def test_przerwany_zapis_nie_ujawnia_niepelnego_zestawu(self):
        src = self.skan("box_profile_metal_sheet")
        dst = self.katalog / "blacha_rabek"
        replace = Path.replace

        def przerwij(plik, cel):
            if plik.name == "arm.jpg":
                raise OSError("przerwanie zapisu ARM")
            return replace(plik, cel)

        with patch.object(Path, "replace", przerwij):
            fetch.odbarwiona(self.raport, src.name, dst.name)
        self.assertFalse((dst / "diffuse.jpg").exists())
        self.assertFalse(list(self.katalog.glob(".r1-pbr-*")))
        self.assertNotIn(dst.name, self.raport["textures"])
        self.assertIn("przerwanie zapisu", self.raport["missing"][0])
        fetch.odbarwiona(self.raport, src.name, dst.name)
        self.assertEqual({p.name for p in dst.iterdir()}, {"diffuse.jpg", "normal.jpg", "arm.jpg"})
