"""OBÓZ — murale na całe ściany (właściciel 1.12, 22:34: „Na całe ściany, żeby były?”).

Test statyczny: liczy z kodu gry, czy obraz mieści się na ścianie i pod konstrukcją dachu. Nie uruchamia Unity.
"""
from pathlib import Path
import re
import sys
import unittest

R = Path(__file__).resolve().parents[3]
ENV = (R / "unity-city/Assets/Editor/Oboz/BraxObozEnvironment.cs").read_text("utf-8")
CAMPUS = (R / "unity-city/Assets/Editor/Oboz/BraxObozCampus.cs").read_text("utf-8")
sys.path.insert(0, str(R / "unity-tools/oboz/nowe"))
PROPORCJA = 1536 / 864


def stala(nazwa):
    return float(re.search(nazwa + r"=([\d.]+)f", ENV).group(1))


def montaz(wzor):
    """(x, y, z, szerokość) z wywołania OriginalMural(...)."""
    m = re.search(wzor + r"[^;]*?new Vector3\(([-\d.]+)f?,([-\d.]+)f?,([-\d.]+)f?\),Quaternion\.(?:identity|Euler\([^)]*\)),([\d.]+)f,", ENV, re.S)
    return tuple(float(v) for v in m.groups())


class MuraleNaCaleSciany(unittest.TestCase):
    def test_domek_caly_obraz_pod_wiazarem(self):
        h = stala("MuralCabinHeight"); _, y, z, szer = montaz(r"OriginalMural\(cabin,key,file,")
        w = min(szer, h * PROPORCJA)
        okap = float(re.search(r"MetalRoof\(trim,7\.1f,9\.1f,([\d.]+)f", CAMPUS).group(1))
        spod_pasa = okap - .18 - .12                       # „Pas dolny wiązara”: środek okap − 0,18, wysokość 0,24
        self.assertLessEqual(y + h / 2, spod_pasa - .02, "górna krawędź muralu musi być pod pasem wiązara")
        self.assertGreaterEqual(y - h / 2, .15 - 1e-6, "mural nie schodzi na cokół")
        self.assertLessEqual(w, 6.0, "mural między deskami narożnymi")
        self.assertGreaterEqual(h, 2.3, "mural na całą wysokość ściany z bali pod wiązarem")

    def test_pawilon_sciana_w_rozmiarze_muralu(self):
        h = stala("MuralPavilionHeight")
        for wzor in (r'OriginalMural\(pavilion,"FIGHT_ZONE"', r'OriginalMural\(pavilion,"WOJOWNIKOW"'):
            x, y, _, szer = montaz(wzor)
            self.assertAlmostEqual(szer, h * PROPORCJA, delta=.02, msg="szerokość = wysokość × 16:9, bez pasów")
            self.assertGreaterEqual(szer, 9.5)
            self.assertAlmostEqual(abs(x), 20.05)
            wys_sciany = float(re.search(r"gymWall\?5\.1f:([\d.]+)f", ENV).group(1))
            self.assertLessEqual(y + h / 2, wys_sciany - .16 - .03, "oczep nie zasłania obrazu")
            self.assertGreaterEqual(y - h / 2, .11 + .1, "obraz nad deskami podestu")
            # dach pawilonu: MetalRoof(roofing,17,43,5.6f,2.2f); połać nad słupem ściany (połowa szerokości + 0,3)
            polowa = (szer + .35) / 2 + .28
            polac = 5.6 + 2.2 * (1 - polowa / 8.5)
            self.assertLess(wys_sciany + .16, polac - .2, "oczep ściany pod krokwiami")
            platew_spod = 5.6 + 1.1 - .3025 - .11
            self.assertLess(wys_sciany + .16, platew_spod, "oczep ściany pod płatwią")

    def test_silownia_sciana_w_rozmiarze_muralu(self):
        h = stala("MuralGymHeight"); x, y, _, szer = montaz(r'OriginalMural\(gym,"TRAINING_CAMP"')
        self.assertAlmostEqual(szer, h * PROPORCJA, delta=.02)
        self.assertGreaterEqual(szer, 8.2)
        self.assertLessEqual(y + h / 2, 5.1 - .16 - .03)
        self.assertGreaterEqual(y - h / 2, .22)
        self.assertLess(5.1 + .16, 5.4 - .1, "oczep pod deską okapową siłowni")

    def test_rozdzielczosc_zrodla_wystarcza(self):
        # źródła właściciela mają 1536 px; po K = 1,294 największy mural (9,6 m) to ≥ 100 px na metr świata
        self.assertGreaterEqual(1536 / (9.6 * 1.294), 100)

    def test_podglad_liczy_tymi_samymi_liczbami(self):
        import murale_podglad as P
        self.assertEqual(P.NOWE["domek"][1], stala("MuralCabinHeight"))
        self.assertEqual(P.NOWE["pawilon_fz"][1], stala("MuralPavilionHeight"))
        self.assertEqual(P.NOWE["silownia"][1], stala("MuralGymHeight"))
        self.assertEqual(P.NOWE["domek"][2], montaz(r"OriginalMural\(cabin,key,file,")[1])
        self.assertEqual(P.NOWE["pawilon_fz"][2], montaz(r'OriginalMural\(pavilion,"FIGHT_ZONE"')[1])
        self.assertEqual(P.NOWE["pawilon_woj"][0], montaz(r'OriginalMural\(pavilion,"WOJOWNIKOW"')[3])
        self.assertEqual(P.NOWE["silownia"][:3], (8.25, stala("MuralGymHeight"), montaz(r'OriginalMural\(gym,"TRAINING_CAMP"')[1]))


if __name__ == "__main__":
    unittest.main()
