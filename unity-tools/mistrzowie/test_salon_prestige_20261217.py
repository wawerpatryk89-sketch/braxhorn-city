"""Regresje salonu. Egzemplarz aukcyjny i wynajem są poza zwykłym katalogiem."""
import json
import re
import unittest
from pathlib import Path

project = Path(__file__).resolve().parents[2] / "unity-city"
assets = project / "Assets"
editor = assets / "Editor/Mistrzowie"
salon = (editor / "BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
stage = (editor / "BraxPrestigeMontaz.cs").read_text(encoding="utf-8")
rims = (editor / "BraxChampionsFelgiKod.cs").read_text(encoding="utf-8")
runtime = assets / "Mistrzowie"
config = (runtime / "BraxChampionsKonfigurator.cs").read_text(encoding="utf-8")
sale = (runtime / "BraxChampionsSalonSprzedaz.cs").read_text(encoding="utf-8")
models = re.findall(r'new Auto\s*\{\s*plik\s*=\s*"([^"]+)"', salon)


class SalonPrestige(unittest.TestCase):
    def test_s9_is_auction_only(self):
        self.assertEqual(len(models), 15)
        self.assertEqual(len(set(models)), len(models))
        self.assertTrue({"E7", "GT4"} <= set(models))
        for key in ["S9", "Imperial", "coupe_bx10013", "gt6_bx10007", "shooting_bx10012"]:
            self.assertNotIn(key, models)
            self.assertNotIn('case "' + key + '"', salon)
        self.assertEqual(stage.count('PostawPrestige(stage,"S9",'), 1)
        self.assertEqual(stage.count('PostawPrestige(g,"Imperial",'), 1)
        self.assertIn('konfModele.Any(a=>a.plik=="S9"', salon)
        self.assertNotRegex(stage, r'naSprzedaz\.Add|konfModele\.Add|KupZKonfiguratora')
        self.assertIn('FFL1,S9Z', stage)
        self.assertIn('spin.stopniNaSekunde=7.5f', stage)
        self.assertIn('01/01   LICYTACJA', stage)

    def test_metal_finishes(self):
        choices = re.findall(r'new Wzor \{[^}]*kolor = (\d)', rims)
        self.assertEqual([choices.count(str(i)) for i in range(5)], [3, 3, 2, 2, 2])
        self.assertEqual(len(choices), 12)
        self.assertIn('GetTexture("_ARM")', rims)
        self.assertIn('m.SetFloat("_ReflectionStrength",m==poler?1f:.92f)', rims)
        self.assertIn('kopia.SetActive(false);Destroy(kopia)', config)
        self.assertIn('Miniatura(ui,a,c,k)', config)
        self.assertIn('KadrKola(cam,out oko,out obrot)', config)
        self.assertIn('q.transform.childCount!=4', salon)
        self.assertIn('km.zaciski.Count!=4', salon)
        self.assertIn('r.name.StartsWith("Caliper_"', salon)
        self.assertIn('ms[i].name == "Lacquer"', salon)

    def test_delivery(self):
        self.assertEqual(sale.count('MIEJSCE " + (i + 2)'), 3)
        self.assertIn('odbiór kupionego auta " + (i + 2)', salon)
        self.assertIn('PlayerPrefs.SetString(ZapisPliku,modele[model].plik)', config)
        self.assertIn('UstawModel(OstatniModel(), false)', config)

    def test_asset_inventory(self):
        manifest = project / "Prywatne/braxhorn-mistrzowie-prestige-1712/manifest.json"
        files = json.loads(manifest.read_text(encoding="utf-8"))["files"]
        for car in ("E7", "GT4", "S9", "Imperial"):
            for suffix in ("", "_LOD1"):
                self.assertIn(f"Assets/Braxhorn/Prestige/{car}{suffix}.glb", files)
        self.assertIn("Assets/Braxhorn/Prestige/Audio/S9_V12.wav", files)
        self.assertIn('Prestige+a.plik+dopisek.ToUpperInvariant()', salon)

class SalonRezerwacja(unittest.TestCase):
    def test_recepcja_i_strefa_wsiadania(self):
        show = (runtime / "BraxPrestigePokaz.cs").read_text(encoding="utf-8")
        self.assertIn("TurnX+1.2f,FFL0,AZ0+2.9f", stage)
        self.assertIn("PrzyDrzwiach(p,g.body)", show)
        self.assertIn("PrzyDrzwiach(pasazer.transform.position,pasazer.body)", show)
        self.assertIn("BraxPortfel.Zamrozone", show)
        self.assertNotRegex(show, r"BraxPortfel\.(Zaplac|Dodaj)|PlayerPrefs\.")
        self.assertIn("1.54f,1.46f,8.358f", stage)
        self.assertIn("rezerwacja=g", show)
        self.assertIn("pasazer.seat!=siedzenie", show)

    def test_ukryty_model_nie_jest_w_sprzedazy(self):
        przy = sale[sale.index("int Przy(Vector3 p)"):sale.index("public string Kontekst")]
        self.assertIn("!auta[i].gameObject.activeInHierarchy", przy)
        self.assertLess(przy.index("activeInHierarchy"), przy.index("var d = p - punkty[i]"))
