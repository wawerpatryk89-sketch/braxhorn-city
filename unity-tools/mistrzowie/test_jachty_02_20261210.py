"""MIASTO MISTRZÓW - the owner's new yachts (10.12.2026 03:01 "jakie on jachty robi, tylko weź poprawiaj tam te tekstury ... I
malowanie ... różnorodne. Duże"; 03:20 "tamte ciężkie powypierdalasz, zostawisz tylko ... parę, pomieszasz"; 03:22 "Każdy ma mieć
swoją nazwę"; 03:26 "wszędzie mają być tekstury, lakiery najlepsze"; 03:44 "w różnych kolorach każdy"). Reads files only; never
starts Unity, Blender or a build."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
NARZ = (ROOT / "unity-tools/mistrzowie/jachty/jachty_02.py").read_text(encoding="utf-8")
J = (ED / "BraxChampionsHarbourJachty02.cs").read_text(encoding="utf-8")
HARB = (ED / "BraxChampionsHarbour.cs").read_text(encoding="utf-8")
PACZKA = ROOT / "unity-city/Prywatne/braxhorn-sklep-jachty-02"


class Narzedzie(unittest.TestCase):
    def test_tekstury_poly_haven(self):
        blok = NARZ[NARZ.index("MAPY = ("):NARZ.index("LAKIER = ")]
        slugi = sorted(set(re.findall(r'"(\w+)", [\d.]+, [\d.]+, [\d.]+, (?:True|False)', blok)))
        self.assertEqual(slugi, sorted(["teak_veneer", "smoked_walnut_veneer", "wood_table", "marble_01", "leather_white", "stretch_poplin",
                                        "velour_velvet", "poly_wool_herringbone", "white_stucco_02", "long_white_tiles"]))
        self.assertIn("for x in [x for x in nt.nodes if x.type == \"TEX_IMAGE\"]:                 # his own pictures out (only Poly Haven)", NARZ)
        self.assertIn("import motorowki_02 as M", NARZ)                                          # the leather's grain brought out
        self.assertIn('b.inputs["Emission Strength"].default_value = 0', NARZ)                    # nothing glowing

    def test_napisy_wezly_profil(self):
        self.assertIn('NAPISY = ("transom_brand", "side_nameplate", "branding")', NARZ)            # "BRAXHORII" out
        self.assertIn('wezel("BX_Sruba_" + strona, c, [x])', NARZ)
        self.assertIn('wezel("BX_Kierownica", Vector(c), ster, -n)', NARZ)
        for k in ("woda=", "piasta=", "biodra=", "rufa=", "znaki="):
            self.assertIn(k, NARZ)


class Paczka(unittest.TestCase):
    def test_zaszyfrowana(self):
        m = json.loads((PACZKA / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "jachty_02")
        for k in ("imperial", "obsidian"):
            for f in (k + ".glb", k + "_lod1.glb", k + "_lod2.glb", k + ".json"):      # (04:18 "Czy nie obciąża za bardzo gry?")
                self.assertIn("jachty_02/" + f, m["files"])
        for part in m["parts"]:
            self.assertNotEqual((PACZKA / part["name"]).read_bytes()[:4], b"glTF")
        self.assertFalse(list(PACZKA.glob("*.glb")))


class Port(unittest.TestCase):
    def test_pietnascie_miejsc_przemieszane(self):
        blok = J[J.index("Jachty=\n"):J.index("};", J.index("Jachty=\n"))]
        pary = re.findall(r'\("(\w+)","(\w*)"\)', blok)
        self.assertEqual(len(pary), 15)
        self.assertEqual(sum(1 for m, _ in pary if m == "stary"), 3)                               # "zostawisz tylko ... parę"
        self.assertEqual(len(set(pary) - {("stary", "")}), 12)                                     # every new one its own colour
        self.assertTrue(all(pary[i][0] != pary[i + 1][0] for i in range(14)))                      # mixed
        for m, w in set(pary) - {("stary", "")}:
            if (m, w) not in (("imperial", "granat"), ("obsidian", "czern")):                      # (his own colours)
                self.assertIn('{"%s_%s",new Dictionary<string,Color>' % (m, w), J)

    def test_nazwa_bandera_ster(self):
        self.assertIn('string nazwa=YachtNames[index%YachtNames.Length];', J)
        self.assertIn('FaceText(root,nazwa+": nazwa ("+z.nazwa+")",nazwa,', J)
        self.assertIn('string bandera=BraxChampionsFlagi.Bandera(index);', J)
        self.assertIn("vessel.pokladChodzony=true;", J)
        self.assertIn('var l1=Poziom("_lod1");var l2=Poziom("_lod2");', J)                      # her inside only close by
        self.assertIn("new LOD(.25f,mdl.GetComponentsInChildren<Renderer>(true).Concat(osprzet.GetComponentsInChildren<Renderer>(true)).ToArray())", J)
        self.assertIn('WNETRZE = ("salon", "galley",', NARZ)
        self.assertIn("vessel.kolo=kolo;vessel.hipsSeat=true;", J)
        self.assertNotIn("PlaceJacht02(boats",HARB)
        self.assertIn("int placed=WstawV6(boats,berths)", HARB)
        self.assertIn("public static partial class BraxChampionsHarbour", HARB)
        flagi = (ED / "BraxChampionsFlagi.cs").read_text(encoding="utf-8")
        self.assertIn('public static string Bandera(int i)=>Bandery[((i%Bandery.Length)+Bandery.Length)%Bandery.Length];', flagi)


if __name__ == "__main__":
    unittest.main()
