"""R1. Przejazd przy styku sektorów z logu #196, panorama i jakość z bliska.
Modele liczbowe oraz kontrola źródeł. Nie zastępują sprawdzenia w grze.
"""
import math
import re
import unittest
from pathlib import Path

import numpy as np
import r1_panorama_hdr as sky

A = Path(__file__).resolve().parents[2] / "unity-city/Assets"
OBS = (A / "Claude/BraxObszary.cs").read_text(encoding="utf-8")
EDITOR = A / "Editor"


def stala(n):
    return float(re.search(r"\b" + n + r"\s*=\s*([\d.]+)f", OBS)[1])


class Przejazd(unittest.TestCase):
    def test_przejazd_k_x_minus_1_z0_i_k_x0_z0(self):
        # Rzut granic na grunt, koszt w logu 803 oraz 562 MB.
        granice = [(-150, 0, 0, 148), (0, 129, 0, 153)]
        aktywny, zmiany = 0, []
        droga = [(0, -10)] * 240 + [(1, -10), (-1, -10)] * 60 + [(55, -10)] * 40 + [(-2, 5)] * 40
        for x, z in droga:
            d = [math.hypot(max(a-x, x-b, 0), max(c-z, z-e, 0)) for a,b,c,e in granice]
            cel = 1 - aktywny
            if d[cel] < 120 and (d[cel] == 0 or d[aktywny] > d[cel] + stala("ZapasKolejnosci")):
                aktywny = cel
                zmiany.append(cel)
        self.assertEqual(zmiany, [1, 0])
        self.assertIn("!WstrzymajCiezki(o, p)", OBS)
        self.assertIn("if (doObecnego <= doCelu + ZapasKolejnosci) return true;", OBS)
        self.assertIn("teraz2 < ciezki.doGracza2", OBS)
        self.assertIn("teraz2 < wnetrze.doGracza2", OBS)

    def test_odlegla_kamera_i_blad_zwalniania(self):
        # Oba sektory są pod kamerą. Próba ich wymiany nie może zależeć
        # od przekroczenia przez gracza odległości usuwania sektora.
        self.assertGreater(260, stala("CiezkiZwolnij"))
        self.assertLessEqual(260, 270 + stala("ZapasKolejnosci"))
        blok = OBS.split("bool WstrzymajCiezki", 1)[1].split("static float DystansNaTrasie", 1)[0]
        self.assertNotIn("obecny.Zwolnij", blok)
        self.assertIn("!obecny.wczytany || obecny.NaStale", OBS)
        self.assertIn("o.wczytany && o.wnetrze && !o.NaStale", OBS)

    def test_pamiec_liczy_pozycje_gracza(self):
        # Kamery 0 i 10, gracz 40 i 10. Pierwsza scena nie mieści się w RAM.
        opcje = [(0, 40, 100), (10, 10, 20)]
        miesci = [x for x in opcje if x[1] <= stala("BliskoZawsze") or 1150 + x[2] <= 1200]
        self.assertEqual(min(miesci), opcje[1])
        wybor = OBS.split("void Rozwaz(Obszar o)", 1)[1].split("void KoniecStartu", 1)[0]
        self.assertLess(wybor.index("mem + o.kosztMb > BudzetMb"), wybor.index("doWczytania = o;"))
        self.assertIn("o.doGracza2 = teraz2", OBS)
        self.assertIn("if (doWczytania == null && czekajacy != null)", OBS)

    def test_prognoza_po_sekundzie_15_do_120_klatek(self):
        self.assertIn("Mathf.Pow(.8f, 60f * Time.unscaledDeltaTime)", OBS)
        self.assertIn("if (!o.wnetrze) d2 = DystansNaTrasie", OBS)
        self.assertIn("wjazd <= dlugosc", OBS)
        self.assertIn("predkosc = Vector3.zero", OBS)
        for fps in [15, 24, 30, 60, 90, 120]:
            v = 0
            for _ in range(fps):
                v += (45-v)*(1-.8**(60/fps))
            self.assertAlmostEqual(v, 45*(1-.8**60), places=9)


class Detale(unittest.TestCase):
    def test_panorama_32_wiersze_zawijanie_i_ostatni_blok(self):
        a = np.random.default_rng(6015).integers(0, 256, (128, 256, 3), dtype=np.uint8)
        u = np.linspace(-.25, 1.25, 4096, dtype="f")[None, :]
        el = np.linspace(-92., 92., 97, dtype="f")[:, None]
        x, y = np.broadcast_arrays(u, el)
        np.testing.assert_array_equal(sky.probka(a, u, el), sky._probka_bloku(a.astype("f"), x, y))

    def test_jeden_asortyment_dla_regalow_i_lady(self):
        n = (EDITOR / "Claude/Region/BraxMiastoNutrition.cs").read_text(encoding="utf-8")
        b = (EDITOR / "BraxGymBuild.cs").read_text(encoding="utf-8")
        rodzice = re.findall(r"BraxSklepyTowar\.Polka\([^,]*,\s*(\w+),", n)
        self.assertEqual(rodzice, ["asortyment", "asortyment"])
        self.assertEqual(n.count('BraxSklepyTowar.Korzen(root, "BRAXHORN NUTRITION")'), 1)
        self.assertIn('BraxSklepyTowar.Zakoncz(asortyment, "BRAXHORN NUTRITION")', n)
        self.assertIn('tw.name.StartsWith("Towar: odz_"', b)

    def test_murale_4k_tylko_z_wiekszego_oryginalu(self):
        c = (EDITOR / "CityRebuild/Materials/BraxCityMaterials.cs").read_text(encoding="utf-8")
        limit = c.split("static int LimitKopiiR1", 1)[1].split("static bool SkanR1", 1)[0]
        self.assertIn("if (!NapisR1(kopia.assetPath)) return 2048;", limit)
        self.assertIn("Mathf.Max(w, h) > 2048 ? 4096 : 2048", limit)
        self.assertCountEqual(re.findall(r'case "([^"]+)"', limit),
                              ["gd_mural", "mural_zawisza", "pw_mural", "mural_wysz5", "napis_mural_wysz5"])
        self.assertIn("UstawAndroid(importer, limit)", c)
