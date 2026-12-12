"""MIASTO MISTRZÓW - the owner's two new motorboats (9.12.2026 22:57: "trzeba dać tekstury nanieść na nią i dać prawdziwe te
śmigło"; 23:12 "Tekstury dodaj, nie? ... Śmigło, żeby się ruszało"; 23:16 Apex X12 "popraw, tekstury daj"): the tool, the
encrypted pack, the marina's placement (screws turning, the wheel turning, the hands on it, BRAXHORN, the number, the flag,
the card, the far LOD), the rental office's photographs. Reads files only; never starts Unity, a build or a workflow."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
NARZ = (ROOT / "unity-tools/mistrzowie/motorowki/motorowki_02.py").read_text(encoding="utf-8")
HARB = (ED / "BraxChampionsHarbour.cs").read_text(encoding="utf-8")
VES = (ROOT / "unity-city/Assets/Claude/BraxVessel.cs").read_text(encoding="utf-8")
PACZKA = ROOT / "unity-city/Prywatne/braxhorn-sklep-motorowki-02"
ZDJECIA = ("racer_czerwony", "racer_czarny", "apex_kobalt", "apex_pomarancz", "speedster_mahon", "gt_heban", "vortex_kobalt",
           "vortex_grafit")


class Narzedzie(unittest.TestCase):
    def test_tekstury_tylko_poly_haven_i_pasujace(self):
        # Poly Haven only; checked close up: no checked cloth as carbon, no rusty tread plate as alloy, no floor tiles as rubber
        blok = NARZ[NARZ.index("MATERIALY = ("):NARZ.index("GOLE = (")]
        self.assertEqual(sorted(set(re.findall(r'"(\w+_\w+)", [\d.]+, [\d.]+', blok))), ["leather_white", "teak_veneer"])
        # 10.12 03:26 ("tekstury na pewno jakieś?"): the leather's own grain brought out, the Vortex's floor Poly Haven wool
        self.assertIn("SKORA_KONTRAST = 2.6", NARZ)
        self.assertIn('zamiany={"Woven carbon fiber": ("poly_wool_herringbone",', NARZ)
        # 10.12 the Sketchfab runabouts: every photographed texture of theirs replaced (Poly Haven or a plain finish)
        kon = NARZ[NARZ.index("KONFIG = {"):NARZ.index("def zamien_material")]
        self.assertEqual(sorted(set(re.findall(r'"(\w+_\w+)", [\d.]+, [\d.]+, [\d.]+', kon))),
                         ["lacquered_cherry_wood", "leather_white", "poly_wool_herringbone", "smoked_walnut_veneer", "teak_veneer"])
        for zly in ("fabric_pattern_05", "metal_plate", "rubber_tiles"):
            self.assertNotIn('"%s"' % zly, blok)
        self.assertIn('TEX = Path("/tmp/trk/tex")', NARZ)

    def test_sruby_kierownica_twarz_na_zewnatrz(self):
        self.assertIn('sruba("BX_Sruba_" + strona, hub, r, 1 if strona == "P" else -1)', NARZ)
        self.assertIn("e.matrix_world = Matrix.Translation(hub)", NARZ)                           # its glTF +z = the shaft
        self.assertIn('o.matrix_basis = Matrix.Rotation(math.radians(90), 4, "X")', NARZ)
        self.assertIn('e = bpy.data.objects.new("BX_Kierownica", None)', NARZ)
        self.assertIn("bmesh.ops.recalc_face_normals(bm, faces=bm.faces)", NARZ)                   # the Apex's inverted half
        self.assertIn("obroc_niewidoczne()", NARZ)
        self.assertIn("DLUGOSC_MAX = 8.8", NARZ)                                                   # the berths' 9 m fingers
        self.assertIn('"Emission Strength"].default_value = 0', NARZ)                              # nothing glowing


class Paczka(unittest.TestCase):
    def test_zaszyfrowana_z_obu_lodziami_i_zdjeciami(self):
        m = json.loads((PACZKA / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "motorowki_02")
        pliki = set(m["files"])
        for k in ("racer", "apex", "speedster", "gt", "vortex"):                                    # (10.12 his Vortex R12)
            for f in (k + ".glb", k + "_lod1.glb", k + ".json"):
                self.assertIn("motorowki_02/" + f, pliki)
        for z in ZDJECIA:
            self.assertIn("motorowki_02/_tekstury/zdjecia/%s.jpg" % z, pliki)
        zr = m["source"]
        for x in ("Speed Boat 05", "Fast Boat 13", "agt14032013", "CC BY 4.0"):                    # the attribution travels
            self.assertIn(x, zr)
        for p in m["parts"]:
            self.assertTrue((PACZKA / p["name"]).exists())
        self.assertTrue((PACZKA / "recipient.crt").exists())
        self.assertEqual([p for p in PACZKA.rglob("*.glb")], [])                                   # the repository is public


class Marina(unittest.TestCase):
    def test_miejsca_i_kolory(self):
        mot = HARB[HARB.index("Motorowki=\n"):HARB.index("};", HARB.index("Motorowki=\n"))]
        pary = re.findall(r'\("(\w+)","(\w+)"\)', mot)
        # 10.12 02:54 "tamte po parę ... żeby się mieniły": five models two of each, no two of a kind side by side
        self.assertEqual(pary, [("riva", "mahon"), ("racer", "czerwony"), ("apex", "kobalt"), ("speedster", "mahon"), ("vortex", "kobalt"),
                                ("riva", "heban"), ("racer", "czarny"), ("apex", "pomarancz"), ("gt", "heban"), ("vortex", "grafit")])
        self.assertEqual(len(set(pary)), 10)                                                       # no two alike
        self.assertTrue(all(pary[i][0] != pary[i + 1][0] for i in range(9)))
        self.assertIn('public const string PaczkaMotorowek="motorowki_02";', HARB)
        for k in ("racer_czarny", "apex_pomarancz", "vortex_grafit"):                              # the second colour of each
            self.assertIn('{"%s",new Dictionary<string,Color>' % k, HARB)

    def test_postawienie(self):
        self.assertIn("try{postawiona=PlaceMotorowka02(boats,bay,model,wariant,pierY);}", HARB)        # 10.12 audit: one boat alone
        self.assertIn("if(postawiona){placed++;continue;}", HARB)
        self.assertIn("vessel.sruby=(prof.sruby??new string[0]).Select(n=>wezly.FirstOrDefault(t=>t.name==n)).Where(t=>t).ToArray();", HARB)
        self.assertIn('var kolo=wezly.FirstOrDefault(t=>t.name=="BX_Kierownica");', HARB)
        self.assertIn("vessel.kolo=kolo;", HARB)
        self.assertIn("var g=new GameObject(nazwa).transform;g.SetParent(kolo,false);", HARB)      # the hands turn with the wheel
        self.assertIn("vessel.seat=Lok(prof.biodra);vessel.hipsSeat=true;", HARB)
        self.assertIn('BraxChampionsFlagi.NaMaszcie(osprzet,model+": bandera BRAXHORN na rufie (powiewa)",BraxChampionsFlagi.Braxhorn,', HARB)
        self.assertIn("var grupa=root.gameObject.AddComponent<LODGroup>();", HARB)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI MOTORÓWKA "+bay.id+": brak łodzi właściciela "+model+" (paczka braxhorn-sklep-motorowki-02', HARB)
        self.assertIn("(prof.dno+zanurzenie)*K", HARB)                                             # its own draft
        self.assertIn('ZnakiCiemne02=new HashSet<string>{"apex_kobalt","vortex_kobalt"};', HARB)  # steel vanished on the pale hull
        self.assertIn("ciemne?Graphite:Steel,ciemne?Steel:Graphite", HARB)
        self.assertIn('vessel.label="MOTORÓWKA";', HARB)                                           # it seats the helm pose
        self.assertNotIn("RIVA", HARB[HARB.index("static bool PlaceMotorowka02"):HARB.index("static Material Kolor02")])

    def test_sruby_kreca_sie(self):
        self.assertIn("public Transform[] sruby = new Transform[0];", VES)
        self.assertIn("srubyKat = (srubyKat + obr * 2160f * dt) % 360f;", VES)
        self.assertIn("Quaternion.AngleAxis(i % 2 == 0 ? srubyKat : -srubyKat, Vector3.forward)", VES)   # counter-rotating


class Zdjecia(unittest.TestCase):
    def test_zdjecia_jego_lodzi(self):
        narz = (ROOT / "unity-tools/mistrzowie/wypozyczalnia/obrazy_lodzi.py").read_text(encoding="utf-8")
        for z in ZDJECIA:
            self.assertIn('("%s", "%s", "%s")' % (z, z.split("_")[0], z.split("_")[1]), narz)
            self.assertFalse((ROOT / "unity-city/Assets/Source/Mistrzowie/Wypozyczalnia/obrazy" / (z + ".jpg")).exists())
        self.assertIn('korzen.location.z = -(prof["dno"] + (prof.get("zanurzenie") or .50))', narz)
        cred = (ROOT / "unity-city/Assets/Source/Mistrzowie/Wypozyczalnia/CREDITS.md").read_text(encoding="utf-8")
        for x in ("speed-boat-05-4642235bd4b94480a1cd797484fb879a", "fast-boat-13-103ea93e5f6f4d8b95af626c08e60421", "agt14032013"):
            self.assertIn(x, cred)


if __name__ == "__main__":
    unittest.main()
