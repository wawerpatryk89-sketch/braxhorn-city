"""BRAXHORN - the game's data beside the APK (one mechanism for every region; owner 10.12.2026 17:16 "będziemy jeszcze więksi
ważyć ... a na jakości nie tracimy", 17:19 "Jeżeli tak jest ok to tak"): the data files' packing and unpacking run outside
Unity with the very file the game uses (dane_proba, needs dotnet), the delivery's check on real ZIPs, and the hooks."""
import hashlib
import json
import shutil
import subprocess
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).resolve().parent))
import dane_poza_apk  # noqa: E402

PACZKA = (ROOT / "unity-city/Assets/Updates/BraxContentDanePaczka.cs").read_text(encoding="utf-8")
EKRAN = (ROOT / "unity-city/Assets/Updates/BraxContentDane.cs").read_text(encoding="utf-8")
TRESC = (ROOT / "unity-city/Assets/Updates/BraxContent.cs").read_text(encoding="utf-8")
BUDOWA = (ROOT / "unity-city/Assets/Editor/Updates/BraxContentDaneBuild.cs").read_text(encoding="utf-8")
BAZA = (ROOT / "unity-city/Assets/Editor/Updates/BraxContentBuild.cs").read_text(encoding="utf-8")


def katalog_danych(tmp, zepsuj=None):
    """two data files and their list, as BraxContentDaneBuild writes them"""
    d = Path(tmp); spis = {"format": 1, "baseId": "strefa-0123456789abcdef0123456789abcdef", "parts": [], "files": []}
    for c, pliki in enumerate(([("a_1.bundle", b"a" * 5000), ("b_2.bundle", b"b" * 300)], [("c_3.bundle", b"c" * 7000)]), 1):
        z = d / ("braxhorn-strefa-dane-89abcdef-%dz2.zip" % c)
        with zipfile.ZipFile(z, "w", zipfile.ZIP_STORED) as arch:
            for n, b in pliki:
                arch.writestr(n, b)
                spis["files"].append({"name": n, "sha256": hashlib.sha256(b).hexdigest(), "bytes": len(b), "part": c})
        spis["parts"].append({"name": z.name, "sha256": hashlib.sha256(z.read_bytes()).hexdigest(), "bytes": z.stat().st_size})
    if zepsuj:
        zepsuj(d, spis)
    (d / "spis.json").write_text(json.dumps(spis), encoding="utf-8")
    return d


class DanePozaApk(unittest.TestCase):
    @unittest.skipUnless(shutil.which("dotnet"), "dotnet not installed")
    def test_pakowanie_i_wypakowanie_poza_unity(self):
        with tempfile.TemporaryDirectory() as tmp:
            r = subprocess.run(["dotnet", "run", "--project", str(Path(__file__).resolve().parent / "dane_proba"), "--", tmp],
                               capture_output=True, text=True, timeout=600)
        self.assertIn("WYNIK: wszystko OK", r.stdout, r.stdout + r.stderr)
        self.assertNotIn("BŁĄD", r.stdout)

    def test_kontrola_dostawy(self):
        with tempfile.TemporaryDirectory() as tmp:
            self.assertEqual(dane_poza_apk.sprawdz(katalog_danych(tmp)), 0)
            opis = dane_poza_apk.opis(tmp)
            self.assertIn("braxhorn-strefa-dane-89abcdef-1z2.zip", opis); self.assertIn("jeszcze niepotwierdzony", opis)

    def test_kontrola_dostawy_odrzuca(self):
        def uciety(d, spis): (d / spis["parts"][1]["name"]).write_bytes((d / spis["parts"][1]["name"]).read_bytes()[:-1])
        def brak(d, spis): (d / spis["parts"][0]["name"]).unlink()
        def obcy(d, spis): (d / "obcy.zip").write_bytes(b"PK")
        def inna(d, spis): spis["files"][0]["part"] = 2
        for zepsuj in (uciety, brak, obcy, inna):
            with tempfile.TemporaryDirectory() as tmp:
                self.assertEqual(dane_poza_apk.sprawdz(katalog_danych(tmp, zepsuj)), 1, zepsuj.__name__)

    def test_mechanizm_bez_nazwy_rejonu(self):
        # Miasto R1 takes the mechanism 1:1: a region gives only its zone and scenes, nothing of a region is inside
        for kod in (PACZKA, EKRAN, BUDOWA, Path(dane_poza_apk.__file__).read_text(encoding="utf-8")):
            self.assertNotRegex(kod, r"(?i)mistrz|champions|miasto r1")
        self.assertIn('"braxhorn-" + m.zone + "-dane-"', BUDOWA)

    def test_gra(self):
        i = TRESC.index("yield return BraxContentDane.Przygotuj();"); self.assertLess(i, TRESC.index('current = ReadPointer("active");'))
        self.assertIn("string dane = BraxContentDane.Sciezka(name);\n        if (dane != null) return dane;\n        return Application.streamingAssetsPath", TRESC)
        self.assertIn("return File.Exists(p) ? p : null;", EKRAN)                      # a plain path: read straight from the file
        self.assertIn('Resources.Load<TextAsset>("BraxContentDane")', EKRAN)           # no list in the APK = everything inside, as before
        self.assertIn('picker.CallStatic("open", gameObject.name, skrzynka);', EKRAN)
        self.assertIn("public void OnUpdatePicked(string value)", EKRAN)
        self.assertIn("spis.parts.Any(c => c.bytes == d)", EKRAN)                      # a file still being copied in is left alone

    def test_budowa(self):
        self.assertIn("var pozaApk = BraxContentDaneBuild.Zapisz(m, Output);", BAZA)
        self.assertIn('if (!pozaApk.Contains(f.name)) File.Copy(Output + "/" + f.name, bundled + "/" + f.name, true);', BAZA)
        self.assertIn("if (!PozaApk) return poza;", BUDOWA)
        self.assertIn("wszystko idzie do APK jak dotąd", BUDOWA)                        # the data files never stop a build
        self.assertIn("public const long LimitCzesci = 1900L * 1000 * 1000;", PACZKA)


if __name__ == "__main__":
    unittest.main()
