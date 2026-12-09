"""Właściciel 8.12.2026 22:23: "Pod mostem kolejowym też mogło by być miejsce na ustawki fajne"; 22:25: most zostaje jak jest;
22:44-22:45: "Ustawki są bez kibiców. Są tajne ustawki", "Ma to być realistycznie", "Nie przesadzać"; 9.12 04:24: "Takiej
jakości wymagam wszędzie".

Sprawdzane: miejsce między filarem wiaduktu (x 24, lico 25.1) a zachodnim filarem mostu nad X70 (x 49, lico 47.9), pod torem
(oś z 186.5), wycięte z fundamentu i z własnym gruntem: goła ziemia pod pomostem (tam nie pada), pierścień wydeptanej trawy,
trawnik miasta dalej, brzegi poszarpane (nie naklejki); rekwizyty to prawdziwe skany Poly Haven w realnej skali, przypięte w CI;
jedna lampa nocą; nic dla widzów; podgląd z tego samego kodu. Nic nie było uruchomione w Unity ani na telefonie."""
import json
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "unity-tools/mistrzowie"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
PM = (ED / "BraxChampionsPodMostem.cs").read_text(encoding="utf-8")
D2 = (ED / "BraxChampionsD2.cs").read_text(encoding="utf-8")
KOLEJ = (ED / "BraxChampionsD2Kolej.cs").read_text(encoding="utf-8")
BUD = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
PREP = (TOOLS / "prepare_assets.py").read_text(encoding="utf-8")
MOD = (TOOLS / "prepare_arena_lobby_models.py").read_text(encoding="utf-8")
sys.path.insert(0, str(TOOLS))
import layout as L  # noqa: E402


def c(name, src=PM):
    return float(re.search(r"\b%s\s*=\s*(-?[0-9.]+)f?[,;]" % name, src).group(1))


X0, Z0, X1, Z1 = c("X0"), c("Z0"), c("X1"), c("Z1")
CENTRE = c("CentreX", D2)


class Miejsce(unittest.TestCase):
    def test_dzialka_miedzy_licami_filarow_pod_torem(self):
        self.assertEqual(L.POD_MOSTEM_SITE, (X0, Z0, round(X1 - X0, 4), Z1 - Z0))
        self.assertIn(L.POD_MOSTEM_SITE, L.MOUTH_CUTS)
        self.assertEqual(c("LiniaZ"), L.D2_LINE_Z)
        self.assertEqual(c("PolPomostu"), c("LineDeckHalf", D2))
        self.assertIn("foreach(float x in new[]{-211f,-233f,-255f,-275f})Pier(x,DeckSoffit-.25f);", KOLEJ)
        self.assertAlmostEqual(X0, -211 + CENTRE + 1.1, places=4)              # the viaduct pier's east face
        self.assertAlmostEqual(X1, c("BridgeX0", D2) + CENTRE - 1.1, places=4)  # the bridge pier's west face
        self.assertEqual(c("FilarX"), X1)                                       # the lamp on that face
        self.assertLess(X1, 70 - 17)                                            # off road X70's sidewalk
        self.assertIn('BraxChampionsFoundation.Optional("pod mostem kolejowym (ustawki)",()=>BraxChampionsPodMostem.Zbuduj(null));', BUD)

    def test_grunt_najpierw(self):
        self.assertLess(PM.index("Grunt(g, kol);"), PM.index("try { Rzeczy(g, kol); }"))


class Realizm(unittest.TestCase):
    def test_ziemia_pod_pomostem_trawa_dalej(self):
        sys.path.insert(0, str(TOOLS))
        import math

        def szarp(s, f):
            return .28 * math.sin(1.7 * s + f) + .14 * math.sin(3.9 * s + 2.3 * f) + .07 * math.sin(8.3 * s + .7 * f)

        self.assertIn(".28f * Mathf.Sin(1.7f * s + faza) + .14f * Mathf.Sin(3.9f * s + 2.3f * faza) + .07f * Mathf.Sin(8.3f * s + .7f * faza)", PM)
        lz, half, za = c("LiniaZ"), c("PolPomostu"), c("ZaKrawedz")
        for i in range(0, 229):
            x = X0 + i * .1
            s, n = lz - half - za + szarp(x, .4), lz + half + za + szarp(x, 2.9)
            self.assertLess(s, lz - half)                     # the bare earth always reaches past the deck's edges
            self.assertGreater(n, lz + half)
            ring = 1.1 + .8 * szarp(x * .7, 1.1)
            self.assertGreater(ring, .5)
            self.assertGreater(s - ring, Z0)                  # the worn ring and some lawn stay inside the site
            self.assertLess(n + 1.1 + .8 * szarp(x * .7, 4.4), Z1)
        for s in ('"pod_mostem_ziemia", "dirt"', '"pod_mostem_wydeptana_trawa", "grass_ground"', 'LoadAssetAtPath<Material>(Out + "/Materials/grass.mat")'):
            self.assertIn(s, PM)
        self.assertIn("'dirt', 'grass_ground',", PREP)
        fx = json.loads((TOOLS / "pbr-provider-preflight.json").read_text())
        self.assertIn("dirt", fx); self.assertIn("grass_ground", fx)

    def test_bez_naklejek(self):
        self.assertNotIn("kaluza", PM)                        # mirror puddles read as stickers (9.12 renders)
        self.assertNotIn("Hash(", PM)                         # no 1 m cells with a random material (a checkerboard)
        self.assertIn("b.Quad(m, lewe[i], lewe[i + 1], prawe[i + 1], prawe[i]);", PM)     # paths one-sided, facing up

    def test_rekwizyty_poly_haven(self):
        for slug in ("barrel_stove", "old_tyre", "trashbag", "can_rusted", "concrete_road_barrier_02"):
            self.assertIn('Rekwizyt(g, "%s"' % slug, PM)
            self.assertIn("'%s': ('1k', {" % slug, MOD)
        self.assertIn("'barrel_stove.bin': (267680, '6f152ba1f02c40efc326247416d18a51'),", MOD)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI POD_MOSTEM: brak modelu "', PM)     # never a substitute

    def test_tajne_bez_widzow_jedna_lampa(self):
        self.assertNotIn("trybun", PM.lower())
        self.assertEqual(PM.count("BraxChampionsLatarnieBudowa.Swiatlo("), 1)
        self.assertIn("BraxChampionsLatarnieBudowa.Grupa(g.gameObject, lista, true);", PM)
        self.assertEqual(PM.count('Siad('), 2)                # the two seats on the dumped block (+ its definition)


class Podglad(unittest.TestCase):
    def test_kontekst_kolei_linia_w_linie(self):
        kk = (TOOLS / "podglad_budynek/KontekstKolei.cs").read_text(encoding="utf-8")
        for line in ("B(concrete,x-1.1f,x+1.1f,-1.0f,top-.6f,LineZ-4.5f,LineZ+4.5f,true);",
                     "B(concrete,x-1.4f,x+1.4f,top-.6f,top,LineZ-5.5f,LineZ+5.5f,true);       // pier cap",
                     "var c=new Vector3(x1,yb,LineZ+s*3.0f);var d=new Vector3(x0,yb,LineZ+s*3.0f);",
                     "Q(concrete,new Vector3(x0,yb,LineZ-3f),new Vector3(x1,yb,LineZ-3f),new Vector3(x1,yb,LineZ+3f),new Vector3(x0,yb,LineZ+3f),Vector3.down);"):
            self.assertIn(line, kk); self.assertIn(line, KOLEJ)
        for n in ("CentreX=235f", "DeckSoffit=5.25f", "LineZ=51.5f", "LineDeckHalf=6.0f", "BridgeX0=-186f"):
            self.assertIn(n, kk); self.assertIn(n, D2)
        proj = (TOOLS / "podglad_budynek/budynek.csproj").read_text(encoding="utf-8")
        self.assertIn('<Compile Include="../../../unity-city/Assets/Editor/Mistrzowie/BraxChampionsPodMostem.cs" />', proj)

    def test_laptop_w_shimie_jak_w_grze(self):
        shim = (TOOLS / "podglad_budynek/Shim.cs").read_text(encoding="utf-8")
        kat = (ED / "BraxKatalog.cs").read_text(encoding="utf-8")
        a = kat.index("    public static void Laptop(Ctx c, Vector3 p, Vector3 f, int desktop, float open = 112f, Material body = null)")
        e = kat.index("    // ---------------------------------------------------------------- MONITOR BRAXHORN 27\"")
        self.assertIn(kat[a:e].rstrip(), shim)


if __name__ == "__main__":
    unittest.main()
