"""MIASTO MISTRZÓW - the owner's new jet skis (10.12.2026 03:43 "Tu masz skuter wodny, ale tak samo, nie? Tekstury"; 03:48 "motorówki
i skutery mają mieć konie mechaniczne i prędkość. Nie mają być wolne ... do frajdy, do zabawy, szybkie ... do wyścigów"; 03:50 the
RX300 "chyba już ma tekstury ... Jego chyba nie trzeba zmieniać"). Reads files only; never starts Unity, Blender or a build."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
NARZ = (ROOT / "unity-tools/mistrzowie/skutery/skutery_02.py").read_text(encoding="utf-8")
J = (ED / "BraxChampionsHarbourJachty02.cs").read_text(encoding="utf-8")
HARB = (ED / "BraxChampionsHarbour.cs").read_text(encoding="utf-8")
VES = (ROOT / "unity-city/Assets/Claude/BraxVessel.cs").read_text(encoding="utf-8")
PACZKA = ROOT / "unity-city/Prywatne/braxhorn-sklep-skutery-02"


class Skutery(unittest.TestCase):
    def test_narzedzie(self):
        self.assertIn('ZOSTAJA = ("livery", "graphic", "screen_ui", "carbon")', NARZ)            # his BRAXHORN liveries kept
        self.assertIn('slug, tile, rough = ("leather_white", .22, .5) if any(k in n for k in SKORA) else ("teak_veneer", .9, .62)', NARZ)
        self.assertIn("if wlasne or any(k in n for k in ZOSTAJA):", NARZ)                         # the RX300's own maps
        self.assertIn('wezel("BX_Kierownica", c, kier, os_)', NARZ)
        self.assertIn('b.inputs["Emission Strength"].default_value = 0', NARZ)

    def test_paczka(self):
        m = json.loads((PACZKA / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "skutery_02")
        for k in ("race_x", "gtx_370", "rx300"):
            for f in (k + ".glb", k + "_lod1.glb", k + ".json"):
                self.assertIn("skutery_02/" + f, m["files"])
        self.assertFalse(list(PACZKA.glob("*.glb")))

    def test_port_karty_kierownica(self):
        blok = J[J.index("Skutery={"):J.index("};", J.index("Skutery={"))]
        modele = re.findall(r'"(\w+)"', blok)
        self.assertEqual(len(modele), 10)
        self.assertEqual(set(modele), {"gtx_370","race_x","rx300"})
        self.assertEqual(modele[3], "gtx_370")
        self.assertTrue(all(modele[i] != modele[i + 1] for i in range(9)))                       # mixed
        karty = re.findall(r'\{"(\w+)",\("([^"]+)",(\d+),(\d+),([\d.]+)f\)\}', J[J.index("KartySkuterow="):])
        self.assertEqual({k for k, *_ in karty}, {"race_x", "gtx_370", "rx300", "stary"})
        self.assertTrue(all(int(kmh) >= 95 and int(km) >= 230 for _, _, km, kmh, _ in karty))   # fast, for fun and racing
        self.assertIn("if(kolo){vessel.kolo=kolo;vessel.koloKat=30f;}", J)
        self.assertIn("if(!PlaceSkuter02(boats,bay,sm,pierY))", HARB)
        self.assertIn("Skutery02!=10", HARB)
        self.assertIn("public float koloKat = 110f;", VES)
        self.assertIn("Quaternion.AngleAxis(-koloSter * koloKat, Vector3.forward)", VES)


if __name__ == "__main__":
    unittest.main()
