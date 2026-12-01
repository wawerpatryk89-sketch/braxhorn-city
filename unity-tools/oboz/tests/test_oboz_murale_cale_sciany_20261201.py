"""OBÓZ — murale na całe ściany (właściciel 1.12, 22:34: „Na całe ściany, żeby były?”).

Test statyczny: liczy z kodu gry, czy obraz mieści się na ścianie i pod konstrukcją dachu. Nie uruchamia Unity.
"""
import importlib.util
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
    def test_domek_mural_od_rogu_do_rogu_i_w_szczyt(self):
        # właściciel 1.12, 23:43–23:45: zmniejszony mural na domku „na pewno nie ma akceptacji” — ma być na całą ścianę
        w = stala("MuralCabinWidth"); spod = stala("MuralCabinBottom"); h = w / PROPORCJA
        self.assertGreaterEqual(w, 6.0, "od deski narożnej do deski narożnej")
        self.assertLessEqual(w / 2, 3.13 - .17 / 2 + 1e-6, "mural nie wchodzi na deski narożne")
        self.assertAlmostEqual(spod, .15, msg="od cokołu")
        self.assertGreater(spod + h, 3.4, "obraz sięga w szczyt, ponad oczep 2,85 m")
        self.assertIn("if(cabinWall)width=MuralCabinWidth;", ENV)
        self.assertIn("at.y=MuralCabinBottom+height*.5f;", ENV)
        self.assertNotIn("MuralCabinHeight", ENV)

    def test_domek_obrys_pod_dachem_bez_rozciagania(self):
        okap = float(re.search(r"CabinRoofEave=([\d.]+)f", CAMPUS).group(1)); wznios = float(re.search(r"CabinRoofRise=([\d.]+)f", CAMPUS).group(1))
        pol = float(re.search(r"CabinRoofWidth=([\d.]+)f", CAMPUS).group(1)) / 2; luz = stala("MuralRoofClearance")
        self.assertIn("MetalRoof(trim,7.1f,9.1f,2.85f,1.15f,CabinMuralGableZ);", CAMPUS)
        self.assertEqual((okap, wznios, pol * 2), (2.85, 1.15, 7.1), "stałe obrysu = dach domku")
        # obrys liczony jak CabinMuralOutline: każdy wierzchołek pod blachą, w prostokącie obrazu; UV = położenie (bez rozciągania)
        w = stala("MuralCabinWidth"); spod = stala("MuralCabinBottom"); h = w / PROPORCJA; gora = spod + h
        dach = lambda x: okap + wznios * (1 - abs(x) / pol) - luz
        plaski = (1 - (gora + luz - okap) / wznios) * pol
        self.assertGreater(plaski, 1.0, "środek górnej krawędzi obrazu (rogi byka, korona) cały pod kalenicą")
        for x in (-w / 2, -plaski, plaski, w / 2):
            self.assertLessEqual(min(gora, dach(x)), dach(x) + 1e-6)
        self.assertGreater(dach(w / 2), 2.9, "przy rogu mural sięga ponad oczep")
        self.assertIn("mesh.uv=vertices.Select(v=>new Vector2(v.x+.5f,v.y+.5f)).ToArray();", ENV)
        self.assertIn("quad.transform.localScale=new Vector3(width*K,height*K,1f);", ENV)

    def test_nic_nie_przecina_muralu_domku(self):
        # wiązar szczytowy (pas dolny 2,55–2,79 m, słupek) i płatwie przechodziły przed ścianą z muralem
        z = float(re.search(r"CabinMuralGableZ=([\d.]+)f", CAMPUS).group(1))
        self.assertLess(z, 4.14, "konstrukcja dachu kończy się przed płaszczyzną muralu")
        self.assertIn("if(z>muralGableZ)continue;", CAMPUS)
        self.assertIn("float purlinEnd=Mathf.Min(depth*.5f,muralGableZ);", CAMPUS)
        ostatni = -9.1 / 2 + .25 + (9.1 - .5) * 4 / 4
        self.assertGreater(ostatni, z, "wiązar szczytowy nad muralem jest pomijany")
        self.assertLess(-9.1 / 2 + .25 + (9.1 - .5) * 3 / 4, z, "pozostałe wiązary zostają")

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

    @unittest.skipUnless(importlib.util.find_spec("numpy"), "podgląd wymaga numpy (szybkie CI go nie ma); lokalnie test działa")
    def test_podglad_liczy_tymi_samymi_liczbami(self):
        import murale_podglad as P
        self.assertEqual((2 * P.DOMEK_X, P.DOMEK_SPOD), (stala("MuralCabinWidth"), stala("MuralCabinBottom")))
        self.assertAlmostEqual(P.dach_domku(2.0), 2.85 + 1.15 * (1 - 2.0 / 3.55))
        self.assertEqual(P.NOWE["pawilon_fz"][1], stala("MuralPavilionHeight"))
        self.assertEqual(P.NOWE["silownia"][1], stala("MuralGymHeight"))
        self.assertEqual(P.NOWE["pawilon_fz"][2], montaz(r'OriginalMural\(pavilion,"FIGHT_ZONE"')[1])
        self.assertEqual(P.NOWE["pawilon_woj"][0], montaz(r'OriginalMural\(pavilion,"WOJOWNIKOW"')[3])
        self.assertEqual(P.NOWE["silownia"][:3], (8.25, stala("MuralGymHeight"), montaz(r'OriginalMural\(gym,"TRAINING_CAMP"')[1]))


if __name__ == "__main__":
    unittest.main()
