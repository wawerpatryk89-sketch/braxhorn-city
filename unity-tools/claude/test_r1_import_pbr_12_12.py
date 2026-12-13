"""R1. Warunki importu skanów i odporność kompletu na przerwanie zapisu."""
from io import BytesIO
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest import TestCase
from unittest.mock import patch

from PIL import Image
import fetch_region as f

E = Path(__file__).resolve().parents[2] / "unity-city/Assets/Editor"
M = E / "CityRebuild/Materials"
KOD = (M / "BraxCityMaterials.cs").read_text(encoding="utf-8")
IMPORT = (M / "BraxR1PbrImport.cs").read_text(encoding="utf-8")


class ImportSkanow(TestCase):
    def test_tylko_mapy_pbr_miasta(self):
        warunki = KOD.split("static bool SkanR1(", 1)[1].split("static Texture CityTexture(", 1)[0]
        self.assertIn('BraxRejonBuildu.Rejon != "miasto"', warunki)
        self.assertIn("BuildTarget.Android", warunki)
        for katalog in ("Claude/PolyHaven", "CityRebuild"):
            self.assertIn('"Assets/Source/' + katalog + '/textures/"', warunki)
        self.assertIn("BraxCityMaterials.BliskaKopiaR1(assetPath)", IMPORT)
        self.assertNotIn("SaveAndReimport", IMPORT)
        self.assertIn("UstawSkanR1(t, kolor)", IMPORT)
        self.assertIn('UstawSkanR1(importer, role == "colour")', KOD)
        for rola in ("colour", "linear", "normal"):
            self.assertIn('EndsWith("_' + rola + '"', IMPORT)
        self.assertIn('bool kolor = mapa.EndsWith("_colour"', IMPORT)

    def test_ustawienia_przy_pierwszym_imporcie_i_po_odtworzeniu(self):
        blok = KOD.split("internal static bool UstawSkanR1", 1)[1].split("static bool IsPackedNormal", 1)[0]
        for wpis in ("textureType = TextureImporterType.Default", "TextureImporterShape.Texture2D",
                      "sRGBTexture = kolor", "mipmapEnabled = true", "streamingMipmaps = true",
                      "isReadable = false", "TextureWrapMode.Repeat", "anisoLevel = 8",
                      "FilterMode.Trilinear", "UstawAndroid(t)", "int limit = 2048", "a.maxTextureSize = limit",
                      "TextureImporterFormat.ASTC_6x6", "a.compressionQuality = jakosc"):
            self.assertIn(wpis, blok)

    def test_dane_modeli_i_kolor_nie_mieszaja_przestrzeni(self):
        for plik in ("BraxMiastoAssetyTekstury", "BraxClaudeGlbTekstury"):
            kod = (E / "Claude" / (plik + ".cs")).read_text(encoding="utf-8")
            for fragment in ('sRGBTexture = !', 'EndsWith("__lin")', "anisoLevel = 8", "FilterMode.Trilinear",
                             "streamingMipmaps = true", "mipmapEnabled = true"):
                self.assertIn(fragment, kod)


class PamiecSkanow(TestCase):
    def setUp(self):
        tmp = TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.d = Path(tmp.name) / "textures" / "white_stucco"
        self.report = {"textures": {}}
        klucze = ("Diffuse", "nor_gl", "arm")
        dane = {k: {"2k": {"jpg": {"url": k}}} for k in klucze}
        self.bajty = {}
        for i, k in enumerate(klucze):
            buf = BytesIO()
            Image.new("RGB", (2048, 32), (10 + 100*i, 10, 190)).save(buf, "JPEG")
            self.bajty[k] = buf.getvalue()
        for mock in (patch.object(f, "ROOT", Path(tmp.name)), patch.object(f, "files", return_value=dane),
                     patch.object(f, "get", side_effect=self.bajty.__getitem__), patch("builtins.print")):
            mock.start()
            self.addCleanup(mock.stop)

    def test_naprawa_mimo_obecnosci_trzech_plikow(self):
        f.texture(self.d.name, self.report)
        for plik in ("normal.jpg", "arm.jpg", "diffuse.jpg"):
            cel = self.d / plik
            dobre = cel.read_bytes()
            cel.write_bytes(dobre[:len(dobre)//2])
            f.texture(self.d.name, self.report)
            self.assertEqual(dobre, cel.read_bytes())
        with patch.object(f, "files") as siec:
            f.texture(self.d.name, self.report)
            siec.assert_not_called()

    def test_blad_serwera_nie_jest_mapa(self):
        self.bajty["arm"] = b"<html>not found</html>"
        with self.assertRaises(OSError):
            f.texture(self.d.name, self.report)
        self.assertFalse(any(self.d.glob("*.jpg")))
        self.assertFalse(list(self.d.parent.glob(".r1-pbr-*")))
        self.assertFalse(self.report["textures"])

    def test_przerwanie_publikacji_nie_odslania_koloru(self):
        f.texture(self.d.name, self.report)
        (self.d / "normal.jpg").write_bytes(b"")
        replace = Path.replace

        def przerwij(plik, cel):
            if plik.name == "arm.jpg":
                raise OSError("zapis przerwany")
            return replace(plik, cel)

        with self.assertRaises(OSError), patch.object(Path, "replace", przerwij):
            f.texture(self.d.name, self.report)
        self.assertFalse((self.d / "diffuse.jpg").exists())
        self.assertFalse(list(self.d.parent.glob(".r1-pbr-*")))
        f.texture(self.d.name, self.report)
        f._sprawdz_mapy(self.d)

    def test_aktualizacja_starej_normalnej_i_awaria_zapisu(self):
        f.texture(self.d.name, self.report)
        cel = self.d / "normal.jpg"
        Image.new("RGB", (1024, 32), "blue").save(cel, "JPEG")
        stare = {out:(self.d/out).read_bytes() for out in f._MAPY_PBR}
        replace = Path.replace
        def przerwij(plik, cel):
            if plik.name == "arm.jpg":
                raise OSError("zapis przerwany")
            return replace(plik, cel)
        with patch.object(Path, "replace", przerwij):
            f.texture(self.d.name, self.report)
        self.assertEqual(stare, {out:(self.d/out).read_bytes() for out in f._MAPY_PBR})
        with patch.object(f, "files", side_effect=OSError("offline")):
            f.texture(self.d.name, self.report)
        self.assertEqual(stare, {out:(self.d/out).read_bytes() for out in f._MAPY_PBR})
        f.texture(self.d.name, self.report)
        self.assertEqual(cel.read_bytes(), self.bajty["nor_gl"])
        self.assertEqual(f._sprawdz_mapy(self.d), ((2048, 32),)*3)

    def test_pochodna_po_zwiekszeniu_rozdzielczosci_zrodla(self):
        f.texture(self.d.name, self.report)
        dst = self.d.parent / "pochodna"
        dst.mkdir()
        for nazwa in f._MAPY_PBR:
            Image.new("RGB", (1024, 32), "white").save(dst/nazwa, "JPEG")
        f.odbarwiona(self.report,self.d.name,dst.name)
        self.assertEqual(f._sprawdz_mapy(dst), ((2048, 32),)*3)
        self.assertEqual((dst/"arm.jpg").read_bytes(), self.bajty["arm"])
