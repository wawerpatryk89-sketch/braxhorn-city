"""Regresja #235: Grass004 z paczki CC0 bez zależności od ambientcg.com."""
import io
import pathlib
import sys
import tempfile
import unittest
import zipfile

from PIL import Image


HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import fetch_osiedle  # noqa: E402


def jpeg(path, color, size=(32, 32)):
    Image.new("RGB", size, color).save(path, quality=100, subsampling=0)


def grass_zip(size=(64, 64)):
    result = io.BytesIO()
    with zipfile.ZipFile(result, "w") as archive:
        for suffix, color in {
            "Color": (30, 90, 20),
            "NormalGL": (128, 128, 255),
            "Roughness": (170, 170, 170),
            "AmbientOcclusion": (220, 220, 220),
        }.items():
            data = io.BytesIO()
            Image.new("RGB", size, color).save(data, format="JPEG", quality=100,
                                                subsampling=0)
            archive.writestr(f"Grass004_2K-JPG_{suffix}.jpg", data.getvalue())
    return result.getvalue()


class Grass004Kontynuacja(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.old_root = fetch_osiedle.ROOT
        fetch_osiedle.ROOT = pathlib.Path(self.temp.name) / "Claude" / "Osiedle"

    def tearDown(self):
        fetch_osiedle.ROOT = self.old_root
        self.temp.cleanup()

    def shared(self, size=(32, 32)):
        folder = fetch_osiedle.ROOT.parent / "PolyHaven" / "textures" / "grass004"
        folder.mkdir(parents=True)
        jpeg(folder / "diffuse.jpg", (20, 80, 10), size)
        jpeg(folder / "normal.jpg", (128, 128, 255), size)
        jpeg(folder / "arm.jpg", (210, 160, 5), size)

    def test_uzywa_wspolnej_paczki_i_nie_dotyka_sieci(self):
        self.shared()

        def forbidden(_url):
            self.fail("Sieć nie może być użyta, gdy zweryfikowane Grass004 jest w CC0")

        color, normal, rough, metal, ao = fetch_osiedle.grass004_maps(32, forbidden)
        self.assertEqual(color.size, (32, 32))
        self.assertEqual(normal.size, color.size)
        self.assertEqual(rough.size, color.size)
        self.assertEqual(metal.size, color.size)
        self.assertEqual(ao.size, color.size)

    def test_mniejszy_lokalny_material_nie_obniza_jakosci(self):
        self.shared((32, 32))
        calls = []

        def fallback(url):
            calls.append(url)
            return grass_zip((64, 64))

        maps = fetch_osiedle.grass004_maps(64, fallback)
        self.assertEqual([image.size for image in maps if image is not None],
                         [(64, 64)] * 4)
        self.assertEqual(calls, ["https://ambientcg.com/get?file=Grass004_2K-JPG.zip"])

    def test_niespojne_mapy_lokalne_sa_odrzucane(self):
        self.shared()
        jpeg(fetch_osiedle.ROOT.parent / "PolyHaven" / "textures" / "grass004" / "normal.jpg",
             (128, 128, 255), (16, 16))
        calls = []

        def fallback(url):
            calls.append(url)
            return grass_zip((64, 64))

        maps = fetch_osiedle.grass004_maps(32, fallback)
        self.assertTrue(calls)
        self.assertEqual([image.size for image in maps if image is not None],
                         [(64, 64)] * 4)


if __name__ == "__main__":
    unittest.main()
