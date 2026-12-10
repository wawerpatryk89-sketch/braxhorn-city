"""MIASTO MISTRZÓW - the owner's Work cars VANTA X and R9 SPYDER (10.12.2026 12:15 "Masz Spidera ... kot w chuj"; 12:28
"na kierownicy też dawaj ... Znaczek nasz"; 13:01 "lampy przednie dopasować ... Od razu moje znaczki robić ... I zapisz"; 13:19 "Lampy trzeba wszędzie sprawdzać ...
Lampy odstają"; 16:23 "czarną uszczelkę na lampie ... Nie chcę jej widzieć"; 16:24 "Lampa wmontowana w karoserię"; 16:35 "Dlaczego ta lampa jest
uszkodzona teraz?"; 16:36 "ta czarna uszczelka powinna być minimalna")."""
import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SALON = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
NARZ = (ROOT / "unity-tools/mistrzowie/salon/auta_salonu_04.py").read_text(encoding="utf-8")
PACZKA = ROOT / "unity-city/Prywatne/braxhorn-sklep-salon-auta-04"


class Auta04(unittest.TestCase):
    def test_paczka(self):
        m = json.loads((PACZKA / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "pojazdy_salon_04")
        for k in ("vanta_bx10020", "r9_bx10021"):
            self.assertIn("pojazdy_salon_04/" + k + ".glb", m["files"])
            self.assertIn("pojazdy_salon_04/" + k + "_lod1.glb", m["files"])
        self.assertFalse(any(p.suffix == ".glb" for p in PACZKA.iterdir()))          # only encrypted: the repository is public

    def test_narzedzie(self):
        for s in ("def lampy_licuj(meshe, k=.22, baza=.0015, prog=.004):", 'raport["lampy"] = lampy_licuj(meshe)', "if pod_farba < .95:",
                  "hit = drzewo.ray_cast(W[i] + n * .3, -n, .6)", 'o.data.update(); o["bx_lampa"] = 1',
                  'if len(x.data.polygons) > 2000 and not x.get("bx_lampa"):', 'if len(x.data.polygons) > 200 and not x.get("bx_lampa"):',
                  "def ekran_wyzej(obj, podnies=.11, pochyl=12.0):", '"BX_DoorPivot_" + strona',
                  '"BX_Kierownica"', 'znaczek("BX_Znaczek_Kierownica"', '"BX_Znaczek_Przod"', '"BX_Znaczek_Tyl"', "if trojkaty > 220000:"):
            self.assertIn(s, NARZ)
        self.assertNotIn("drl_cienszy", NARZ)                                   # the thick black frame of 4a8669c: gone
        # 16:35 "Dlaczego ta lampa jest uszkodzona teraz?": no recolouring of the lamp, no silver inside (6d03793: gone)
        self.assertNotIn("def uszczelka_w_lakier", NARZ); self.assertNotIn("BX_Reflektor", NARZ)

    def test_w_salonie(self):
        self.assertIn('public const string PaczkaAut4 = "pojazdy_salon_04";', SALON)
        self.assertIn('new Auto { plik = "vanta_bx10020", paczka = PaczkaAut4, nazwa = "BRAXHORN VANTA X", dlugosc = 4.765f, x = 1046.6f, z = 283.4f, yaw = 25f, pietro = true,', SALON)
        self.assertIn('new Auto { plik = "r9_bx10021", paczka = PaczkaAut4, nazwa = "BRAXHORN R9 SPYDER", dlugosc = 4.78f, x = 1070.2f, z = 283.4f, yaw = 25f, pietro = true,', SALON)
        self.assertIn("(1046.6f, 283.4f, 25f), (1058.6f, 282f, -25f), (1070.2f, 283.4f, 25f)", SALON)   # the gallery's two free plinths

    def test_znaczki(self):
        self.assertIn("        Znaczki(copy, a);\n", SALON)
        self.assertIn('var tn = t.Find(t.name + "_N");', SALON)
        self.assertIn('BraxChampionsFelgiKod.Znaczek(zb, n * .001f, n, ster ? .055f : .075f);', SALON)
        self.assertIn("GameObjectUtility.SetStaticEditorFlags(x.gameObject, 0);", SALON)          # the steering wheel's badge turns


if __name__ == "__main__":
    unittest.main()
