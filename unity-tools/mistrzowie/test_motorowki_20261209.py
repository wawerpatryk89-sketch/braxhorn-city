"""MIASTO MISTRZÓW — motorówki w marinie (właściciel 9.12.2026 18:38: „A weź zerknij, czy z tych łodzi coś będzie. Czy je dasz radę
odmalować perfekcyjnie. Żebyśmy mogli je wstawić i tamte co mamy, żeby trochę pomalować, żeby trochę inaczej wyglądały te
motorówki. Bo wszystkie mamy takie same, by trzeba było trochę podmieniać”): jego trzy łodzie Tripo (zaszyfrowana paczka) i Riva
w trzech kolorach na dziesięciu miejscach L01–L10, żadne dwa takie same."""
import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
H = (ED / "BraxChampionsHarbour.cs").read_text(encoding="utf-8")
NARZ = (ROOT / "unity-tools/mistrzowie/motorowki/motorowki_tripo.py").read_text(encoding="utf-8")
PACK = ROOT / "unity-city/Prywatne/braxhorn-sklep-motorowki-01"


class Marina(unittest.TestCase):
    def test_dziesiec_roznych(self):
        start = H.index("public static readonly (string model,string wariant)[] Motorowki=")
        blok = H[start:H.index("};", start)]
        pary = [tuple(p.split('","')) for p in blok.split('("')[1:]]
        pary = [(a, b.split('"')[0]) for a, b in pary]
        self.assertEqual(len(pary), 10)
        self.assertEqual(len(set(pary)), 10)                                            # no two berths alike
        self.assertEqual({m for m, _ in pary}, {"riva", "sportowa", "luksusowa", "futurystyczna"})
        for m, w in pary:
            if m == "riva":
                self.assertIn(w, ("mahon", "heban", "jasna"))
            else:
                self.assertIn('"%s": dict(' % m, NARZ)
                self.assertIn('"%s"' % w, NARZ[NARZ.index('"%s": dict(' % m):NARZ.index('"%s": dict(' % m) + 400])
        self.assertIn("var (model,wariant)=MotorowkaMiejsca(bay.id);", H)
        self.assertIn("int p=PlaceMotorowka(boats,bay,model,wariant,pierY);", H)

    def test_bez_paczki_zostaje_riva(self):
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI MOTORÓWKA "+bay.id+": brak łodzi właściciela "+model+" (paczka braxhorn-sklep-motorowki-01', H)
        self.assertIn('wariant="mahon";', H)

    def test_ster_i_kolizja(self):
        self.assertIn("Vector3 Lok(float[] p)=>root.InverseTransformPoint(mdl.transform.TransformPoint(new Vector3(-p[0],p[1],p[2])));", H)
        self.assertIn("vessel.seat=biodra;vessel.hipsSeat=true;", H)
        self.assertIn('if(r.gameObject.name.Contains("kolizja"))', H)
        self.assertIn("hullBody.isKinematic=true;", H)
        for key in ("sportowa", "luksusowa", "futurystyczna"):
            prof = json.loads((ROOT / "unity-tools/mistrzowie/motorowki/profil" / (key + ".json")).read_text(encoding="utf-8"))
            self.assertEqual(len(prof["piasta"]), 3); self.assertEqual(len(prof["biodra"]), 3)
            self.assertGreater(prof["piasta"][2], prof["biodra"][2])                     # the wheel ahead of the hips
            self.assertTrue(.12 < prof["wieniec"] < .2)

    def test_riva_w_kolorach(self):
        self.assertIn('static readonly HashSet<string> RivaDrewno=new HashSet<string>{"Cube_2_1__0","Mat_0","Mat.4_0","Mat_2","Mat.1_1","Mat_3","Mat_4","arriere"};', H)
        self.assertIn('string rivaW=bay.kind=="motorboat"?rivaWariant:"";', H)


class Paczka(unittest.TestCase):
    def test_zaszyfrowana(self):
        man = json.loads((PACK / "manifest.json").read_text())
        self.assertEqual(man["target"], "motorowki_01")
        for key in ("sportowa", "luksusowa", "futurystyczna"):
            self.assertIn("motorowki_01/%s.glb" % key, man["files"])
            self.assertIn("motorowki_01/%s.json" % key, man["files"])
            self.assertIn("motorowki_01/_tekstury/%s/%s_mr__lin.jpg" % (key, key), man["files"])
        for part in man["parts"]:
            b = (PACK / part["name"]).read_bytes()[:4]
            self.assertNotEqual(b, b"glTF")                                                # never in the clear
        inst = (ROOT / "unity-tools/sklep/install_sklep_modele.py").read_text(encoding="utf-8")
        self.assertIn('packs.glob("braxhorn-sklep-*")', inst)

    def test_narzedzie(self):
        self.assertIn('TARGET, PACK = "motorowki_01", "braxhorn-sklep-motorowki-01"', NARZ)
        self.assertIn('gltfpack(src, Path(tmp) / "w.gltf", "-si", "0.22", "-kn")', NARZ)
        self.assertIn("wcol = A.sstep(sat, .16, .3) * (dh < 16)", NARZ)                     # the red paint, not the wood
        self.assertIn("def zamaluj_napis(base, m, dziob):", NARZ)                            # Tripo's gibberish painted over
        self.assertIn("PAINT_ROUGH, PAINT_METAL, METAL = .30, .35, .33", NARZ)


if __name__ == "__main__":
    unittest.main()
