"""OBÓZ — nowe części 30.11.2026 (areny, plac zadań, płot byka, wnętrza domków): testy statyczne bez Unity.

Pilnują zachowania: generator daje te same pliki co w repo, części mieszczą się w budżecie trójkątów, każdy materiał ma
teksturę Poly Haven (właściciel 23:31), gra wczytuje części z flagami, które czekają na zgodę właściciela.
"""
import gzip
import importlib.util
import json
import math
import struct
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
NOWE = ROOT / "unity-tools/oboz/nowe"
GEN = NOWE / "gen"
EDITOR = ROOT / "unity-city/Assets/Editor/Oboz"
CZESCI = ("byk", "arena1", "arena2", "arena3", "zadania", "domki", "szyldy")
BUDZET = {"byk": 8000, "arena1": 15000, "arena2": 14000, "arena3": 10000, "zadania": 46000, "domki": 32000, "szyldy": 8000}


def czytaj_byd2(plik):
    with gzip.open(plik, "rb") as f:
        d = f.read()
    assert d[:4] == b"BYD2"
    n = struct.unpack_from("<i", d, 4)[0]
    hdr = json.loads(d[8:8 + n].decode("utf-8"))
    o = 8 + n; ile = struct.unpack_from("<i", d, o)[0]; o += 4
    siatki = []
    for _ in range(ile):
        nazwy = []
        for _ in range(2):
            k = struct.unpack_from("<i", d, o)[0]; o += 4; nazwy.append(d[o:o + k].decode("utf-8")); o += k
        nv, ni = struct.unpack_from("<ii", d, o); o += 8
        o += nv * 14 * 4 + ni * 4
        siatki.append((nazwy[0], nazwy[1], nv, ni))
    assert o == len(d), "BYD2: nadmiarowe bajty"
    return hdr, siatki


def rowne_byd2(a, b, tol=1e-6):
    """Te same nagłówki, nazwy, liczby wierzchołków i indeksy; wierzchołki równe z tolerancją."""
    import numpy as np
    def siatki(plik):
        with gzip.open(plik, "rb") as f:
            d = f.read()
        n = struct.unpack_from("<i", d, 4)[0]
        hdr = d[8:8 + n]
        o = 8 + n; ile = struct.unpack_from("<i", d, o)[0]; o += 4
        out = []
        for _ in range(ile):
            nazwy = []
            for _ in range(2):
                k = struct.unpack_from("<i", d, o)[0]; o += 4; nazwy.append(d[o:o + k]); o += k
            nv, ni = struct.unpack_from("<ii", d, o); o += 8
            V = np.frombuffer(d, np.float32, nv * 14, o); o += nv * 14 * 4
            I = d[o:o + ni * 4]; o += ni * 4
            out.append((nazwy, V, I))
        return hdr, out
    ha, A = siatki(a); hb, B = siatki(b)
    if ha != hb or len(A) != len(B):
        return False
    for (na, Va, Ia), (nb, Vb, Ib) in zip(A, B):
        if na != nb or Ia != Ib or Va.shape != Vb.shape or not np.allclose(Va, Vb, atol=tol, rtol=0):
            return False
    return True


class ObozNowe(unittest.TestCase):
    @unittest.skipUnless(importlib.util.find_spec("numpy"), "generator wymaga numpy (szybkie CI go nie ma); lokalnie test działa")
    def test_pliki_w_repo_rowne_generatorowi(self):
        with tempfile.TemporaryDirectory() as tmp:
            result = subprocess.run([sys.executable, str(NOWE / "oboz_nowe.py"), tmp, "gra", str(GEN / "srednie.json")],
                                    capture_output=True, text=True)
            self.assertEqual(result.returncode, 0, "Generator failed:\n"+result.stdout+"\n"+result.stderr)
            # porównanie liczb, nie bajtów: numpy różnych wersji zapisuje inaczej wartości rzędu 1e-18 (2.12.2026)
            for c in CZESCI:
                self.assertTrue(rowne_byd2(Path(tmp) / "czesci" / (c + ".bin"), GEN / "czesci" / (c + ".bin")),
                                "gen/czesci/%s.bin nieaktualny — uruchom oboz_nowe.py gen gra gen/srednie.json" % c)
            for f in ("paleta.json", "punkty_gra.json"):
                self.assertEqual(json.loads((Path(tmp) / f).read_text()), json.loads((GEN / f).read_text()), f)

    def test_budzet_trojkatow_i_indeksy(self):
        for c in CZESCI:
            hdr, siatki = czytaj_byd2(GEN / "czesci" / (c + ".bin"))
            tri = sum(ni // 3 for _, _, _, ni in siatki)
            self.assertLessEqual(tri, BUDZET[c], c)
            self.assertTrue(all(nv <= 60000 for _, _, nv, _ in siatki), c)
            self.assertFalse([g for g, _, _, _ in siatki if g.startswith("_kontekst")], "obrysy podglądu nie idą do gry: " + c)
            self.assertEqual(set(hdr["materialy"]), {m for _, m, _, _ in siatki}, c)

    def test_kazdy_material_z_poly_haven(self):
        pal = json.loads((GEN / "paleta.json").read_text())
        bez = [k for k, v in pal.items() if not v.get("tex") and k != "szyba"]
        self.assertEqual(bez, [], "właściciel 23:31: wszystkie tekstury z Poly Haven")
        for k, v in pal.items():
            self.assertEqual(len(v["tint"]), 3, k)
            self.assertTrue(all(0 < x <= 4 for x in v["tint"]), k)
        sr = json.loads((GEN / "srednie.json").read_text())
        self.assertFalse([v["tex"] for v in pal.values() if v.get("tex") and v["tex"] not in sr])
        meta = ROOT / "unity-city/Assets/Source/Public/Oboz/nowe"
        for t in {v["tex"] for v in pal.values() if v.get("tex")}:
            for rola in ("Color", "NormalGL", "Roughness"):
                self.assertTrue((meta / t / (rola + ".jpg.meta")).is_file(), t + " " + rola)

    def test_siedziska_obite_skora(self):
        """Ławy widowni i stołki mają obicie (właściciel 23:31: ławki obijamy skórą, materiałem)."""
        for c in ("arena1", "arena2", "arena3"):
            _, siatki = czytaj_byd2(GEN / "czesci" / (c + ".bin"))
            self.assertTrue([m for _, m, _, _ in siatki if m.startswith("skora_")], c)

    def test_modele_biblioteki_maja_katalog(self):
        pkt = json.loads((GEN / "punkty_gra.json").read_text())
        for m in pkt["modele"]:
            if m["pakiet"].startswith("braxhorn-sklep-"):
                self.assertTrue(m["cel"], m["plik"])
        napisy = [a for a in pkt["akcje"] if a.get("napis")]
        self.assertGreaterEqual(len(napisy), 9, "plac zadań: co najmniej 9 stanowisk z tablicą")

    def test_strefy_wolne_od_roslinnosci(self):
        lay = json.loads((EDITOR / "CampusLayout.json").read_text())
        for kind in ("clearances", "lawnClearances"):
            ids = {z["id"] for z in lay[kind]}
            for z in ("arena1-wiata", "arena2-hala", "arena3-lesna", "plac-zadan"):
                self.assertIn(z, ids, kind)

    def test_gra_wczytuje_z_flagami(self):
        env = (EDITOR / "BraxObozEnvironment.cs").read_text()
        cs = (EDITOR / "BraxObozNowe.cs").read_text()
        self.assertIn("BraxObozNowe.Buduj(root)", env)
        self.assertIn("if (!BraxObozNowe.Arena1ZamiastOktagonu) Optional(\"Oktagon\"", env)
        self.assertIn("public static readonly bool Arena1ZamiastOktagonu = false;", cs, "zamiana oktagonu tylko po zgodzie")
        self.assertIn("public static readonly bool DomkiWojskowe = false;", cs, "wnętrza domków tylko po decyzji")
        self.assertNotIn("throw new InvalidOperationException", cs.split("static void Modele")[1], "brak modelu nie zatrzymuje buildu")
        camp = (EDITOR / "BraxObozCampus.cs").read_text()
        self.assertIn("OBÓZ BRAK BYKA NA RONDZIE", camp)

    def test_plot_byka_na_wyspie(self):
        """Płot w pierścieniu między cokołem (3,4 × 5,4 m) a krawędzią wyspy (r 6 m)."""
        src = (NOWE / "oboz_nowe.py").read_text()
        r = float(src.split("    r = ")[1].split()[0])
        self.assertGreater(r - .3, math.hypot(1.7, 2.7) + .8)
        self.assertLess(r + .3, 6.0)


if __name__ == "__main__":
    unittest.main()
