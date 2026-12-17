"""MIASTO MISTRZÓW - the owner's two cruise ships (10.12.2026 03:14 "popraw go, zrób go z tekstur zajebistych, prawdziwe baseny,
prawdziwe szkło i tamte nasze wypierdalamy"; 03:15 "Zmień nazwę na P&M Divina", "Ze zwiedzaniem"; 03:20 "prawdziwe barierki,
jakąś rozrywkę ... Dyskotekę możesz zrobić na nim małą"; 03:25 "Tamte wycieczkowce obydwa wypierdalać ... Daj jeszcze nasze").
Reads files only; never starts Unity, Blender or a build."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
RT = ROOT / "unity-city/Assets/Mistrzowie"
NARZ = (ROOT / "unity-tools/mistrzowie/wycieczkowce/wycieczkowce_02.py").read_text(encoding="utf-8")
W = (ED / "BraxChampionsHarbourWycieczkowce02.cs").read_text(encoding="utf-8")
ACCESS = (ED / "BraxChampionsHarbourTrap.cs").read_text(encoding="utf-8")
HARB = (ED / "BraxChampionsHarbour.cs").read_text(encoding="utf-8")
TRAP = (RT / "BraxTrapStatku.cs").read_text(encoding="utf-8")
DYSK = (RT / "BraxDyskotekaStatku.cs").read_text(encoding="utf-8")
PACZKA = ROOT / "unity-city/Prywatne/braxhorn-sklep-wycieczkowce-02"


class Narzedzie(unittest.TestCase):
    def test_tekstury_poly_haven_szklo_woda(self):
        blok = NARZ[NARZ.index("MAPY = {"):NARZ.index("LAKIER = ")]
        slugi = sorted(set(re.findall(r'\("(\w+)", [\d.]+, [\d.]+, (?:True|False)\)', blok)))
        self.assertEqual(slugi, sorted(["teak_veneer", "smoked_walnut_veneer", "marble_01", "poly_wool_herringbone", "velour_velvet",
                                        "stretch_poplin", "white_stucco_02", "large_floor_tiles_02", "concrete_floor_02", "long_white_tiles"]))
        self.assertIn('if n == "Water":', NARZ)                                                    # clear water
        self.assertIn('if n in SZKLO:', NARZ)                                                      # real glass
        self.assertIn('NAZWA = ("ship_name",)', NARZ)                                              # MSC out
        self.assertIn('NAZWY = {"divina": "P&M DIVINA", "aurelia": "P&M AURELIA"}', NARZ)

    def test_prawdziwe_baseny_wykopane(self):
        # his Divina's pools were a sheet of water 2 cm over a slab: dug into tiled basins (at most 1.45 m, over the deck below)
        self.assertIn("def Kopanie():", NARZ)
        self.assertIn('md = o.modifiers.new("kopanie", "BOOLEAN"); md.operation = "DIFFERENCE"; md.solver = "EXACT"', NARZ)
        self.assertIn("F = max(sufit + .06, w - 1.45)", NARZ)
        self.assertIn('"__Pool_Basin_"', NARZ)
        self.assertIn("wykopane = Kopanie()", NARZ)
        for k in ("baseny=", "dyskoteka=", "wejscie=", "szer_woda=", "ciemne="):
            self.assertIn(k, NARZ)

    def test_lod_bez_wnetrza_z_pokladami(self):
        self.assertNotIn('"stairs", "floor",', NARZ)                                              # her open teak decks stay far
        self.assertIn('("floor" in x.name.lower() and not any(m and m.name.startswith("Teak") for m in x.data.materials))', NARZ)


class Paczka(unittest.TestCase):
    def test_zaszyfrowana(self):
        m = json.loads((PACZKA / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "wycieczkowce_02")
        for k in ("divina", "aurelia"):
            for f in (k + ".glb", k + "_lod1.glb", k + "_lod2.glb", k + ".json"):
                self.assertIn("wycieczkowce_02/" + f, m["files"])
        for part in m["parts"]:
            self.assertNotEqual((PACZKA / part["name"]).read_bytes()[:4], b"glTF")
        self.assertFalse(list(PACZKA.glob("*.glb")))


class Port(unittest.TestCase):
    def test_miejsca_i_nazwy(self):
        self.assertIn('{"W01",("divina","P&M DIVINA",0,true)},{"W02",("aurelia","P&M AURELIA",1,true)}', W)
        self.assertIn("WstawV6(boats,berths)",HARB)
        self.assertNotIn("PlaceWycieczkowiecBezpiecznie(boats",HARB)
        v6=(ED/"BraxChampionsFlotaV6.cs").read_text(encoding="utf-8")
        self.assertIn('var nazwa=div?"P&M DIVINA":"P&M AURELIA";',v6)
        for fn in ("WejscieNaStatek(","DyskotekaStatku(","UzbrojBasenyStatku(","StolowkaStatku(","LinaRatunkowa("):
            self.assertIn(fn,v6)
        self.assertIn('FaceText(root,nazwa+": nazwa ("+z.nazwa+")",nazwa,', W)
        self.assertIn('"BRAXHORN",c-Vector3.up*(cap*.75f*K)', W)
        self.assertIn("BraxChampionsFlagi.Bandera(bandera)", W)
        self.assertIn("srodek+=bok*(Vector3.Dot(dostep,bok)+strona*(1.0f+polSzer)-Vector3.Dot(srodek,bok));", W)   # 1 m off the fenders

    def test_zwiedzanie_baseny_trap(self):
        self.assertIn("mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;stale++;", W)
        self.assertIn('"water","leaf"', W)                                                           # never walk on the water
        self.assertIn("AddComponent<BraxChampionsPoolSwimVolume>();sw.waterSurface=surf;", W)
        self.assertIn('wejdz.etykieta="WEJDŹ NA POKŁAD "+nazwa;', ACCESS)
        self.assertIn('zejdz.etykieta="ZEJDŹ NA LĄD";', ACCESS)
        self.assertIn("public sealed class BraxTrapStatku : MonoBehaviour, IBraxInterakcja", TRAP)
        self.assertIn("g.TravelTo(cel, celKierunek - 180f);", TRAP)
        self.assertIn("if (g.vessel && !g.vessel.Dismount()) g.Command(\"reset\");", TRAP)
        self.assertIn('var l1=Poziom("_lod1");var l2=Poziom("_lod2");', W)
        self.assertIn("new LOD(.5f,poziom0)", W)

    def test_dyskoteka(self):
        self.assertIn("const float T=.9f,Wys=.14f;const int N=6;", W)                                # 36 LED tiles
        self.assertIn("var ef=d.gameObject.AddComponent<BraxDyskotekaStatku>();", W)
        self.assertIn("var mz=muz.AddComponent<BraxClaudeMuzyka>();", W)
        self.assertIn("l.renderMode=LightRenderMode.ForceVertex;", W)
        self.assertIn("public sealed class BraxDyskotekaStatku : MonoBehaviour", DYSK)
        self.assertIn("BraxChampionsPulsSwiatla.Uderzenie(", DYSK)                                  # the beat from the music
        self.assertNotIn("Shader.SetGlobal", DYSK)                                                  # never PULS's globals
        self.assertIn("if (aktywny <= 0f) { if (!zgaszone) Zgas(); return; }", DYSK)                # dark and still away

    def test_meta(self):
        for p in (ED / "BraxChampionsHarbourWycieczkowce02.cs.meta", RT / "BraxTrapStatku.cs.meta", RT / "BraxDyskotekaStatku.cs.meta"):
            self.assertTrue(re.search(r"^guid: [0-9a-f]{32}$", p.read_text(encoding="utf-8"), re.M), p)


if __name__ == "__main__":
    unittest.main()
