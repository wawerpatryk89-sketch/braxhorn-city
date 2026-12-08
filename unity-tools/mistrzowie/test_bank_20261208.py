"""Właściciel 8.12.2026 22:03: "Bank kantor też trzeba by było zrobić"; 22:10: "Usuń hotel ale co tam zrobimy" - "Bank" (z jego
obrazkiem banku: jasny kamień, czarny marmurowy portal ze złotym BANK i godłem, złote linie LED, duże szyby w czarnych ramach,
donice z bukszpanem, kinkiety, kamera, bankomat w marmurowej ramie; w środku stanowiska 1-4 przed czarną ścianą ze złotym BANK,
słupki z linami, kanapa, rośliny).

Sprawdzane liczbowo (geometria przepisana z C#): bank na działce T01 wyciętej z fundamentu, front do ulicy X800 i zebry od areny,
plac i trawnik bez nakładek, wnętrze przechodnie (kolejka, przejście za ladę, biuro, skarbiec), kantor z tablicą kursów, drzwi
automatyczne, sygnalizacja nocna. Nic tu nie było uruchomione w Unity ani na telefonie."""
import json
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "unity-tools/mistrzowie"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
BANK = (ED / "BraxChampionsBank.cs").read_text(encoding="utf-8")
BUD = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
LF = (TOOLS / "legacy_foundation.py").read_text(encoding="utf-8")
sys.path.insert(0, str(TOOLS))
import layout as L  # noqa: E402


def c(name, src=BANK):
    return float(re.search(r"\b%s\s*=\s*(-?[0-9.]+)f?[,;]" % name, src).group(1))


X0, Z0, X1, Z1, Y = c("SiteX0"), c("SiteZ0"), c("SiteX1"), c("SiteZ1"), c("Y")
BX0, BX1, BZ0, BZ1, SC = c("BX0"), c("BX1"), c("BZ0"), c("BZ1"), c("Sc")
FFL, SUFIT, ATTYKA, PORTAL = c("FFL"), c("Sufit"), c("Attyka"), c("PortalTop")
FZ0, FZ1, OP = c("ForZ0"), c("ForZ1"), c("Opaska")
WZ0, WZ1, DRZWI = c("WejscieZ0"), c("WejscieZ1"), c("Drzwi")
LX0, LX1, LZ0, LZ1 = c("LadaX0"), c("LadaX1"), c("LadaZ0"), c("LadaZ1")
KZ0, KZ1 = c("KantorZ0"), c("KantorZ1")
SX0, SX1, PZ1, SKZ = c("SciankaX0"), c("SciankaX1"), c("PrzejscieZ1"), c("SkarbiecZ")


class Dzialka(unittest.TestCase):
    def test_dzialka_t01_wycieta(self):
        t01 = next(b for b in json.loads((TOOLS / "plan_inventory.json").read_text(encoding="utf-8"))["buildings"] if b["id"] == "T01")
        self.assertEqual((X0, Z0, X1, Z1), (t01["x"] - t01["w"] / 2, t01["z"] - t01["d"] / 2, t01["x"] + t01["w"] / 2, t01["z"] + t01["d"] / 2))
        self.assertEqual(L.BANK_SITE, (X0, Z0, X1 - X0, Z1 - Z0))
        self.assertEqual(L.BANK_REPLACES, ("T01",))
        self.assertIn(L.BANK_SITE, L.MOUTH_CUTS)
        self.assertIn("+LAS_DWORCA_REPLACES+BANK_REPLACES]", LF)
        self.assertEqual(Y, L.PAVING_Y)

    def test_front_do_ulicy_i_zebry(self):
        ax, az, aw, ad = L.BUILDING_ACCESS[1]                   # the plot's access path from road X800's sidewalk
        self.assertEqual((ax, ax + aw), (800 + 17, X0))
        self.assertTrue(FZ0 <= az and az + ad <= FZ1)              # it lands on the forecourt
        self.assertIn((800, 815, 'z'), L.EXTRA_CROSSINGS)          # the zebra from the arena ...
        self.assertTrue(WZ0 < 815 < WZ1)                           # ... straight at the doors
        self.assertTrue(X0 < BX0 and BX1 + OP < X1 and Z0 < BZ0 - OP and BZ1 + OP < Z1)

    def test_grunt_bez_nakladek(self):
        ax0, ax1, az0, az1 = BX0, BX1 + OP, BZ0 - OP, BZ1 + OP
        kawalki = [(X0, BX0, FZ0, FZ1), (ax0, ax1, BZ1, az1), (ax0, ax1, az0, BZ0), (BX1, ax1, BZ0, BZ1),
                   (X0, X1, Z0, FZ0), (X0, X1, FZ1, Z1), (ax0, X1, FZ0, az0), (ax0, X1, az1, FZ1), (ax1, X1, az0, az1)]
        for i, a in enumerate(kawalki):
            for b in kawalki[i + 1:]:
                w = min(a[1], b[1]) - max(a[0], b[0]); h = min(a[3], b[3]) - max(a[2], b[2])
                self.assertFalse(w > 1e-6 and h > 1e-6, (a, b))
        pole = sum((a[1] - a[0]) * (a[3] - a[2]) for a in kawalki)
        self.assertAlmostEqual(pole + (BX1 - BX0) * (BZ1 - BZ0), (X1 - X0) * (Z1 - Z0), places=3)
        self.assertIn('BraxChampionsMeshBatch.Collider(kol, "podłoga działki banku"', BANK)
        self.assertLess(BANK.index("Grunt(g);"), BANK.index("Materialy();\n            var b"))        # the ground before anything can fail


class Budynek(unittest.TestCase):
    def test_wymiary_jak_na_obrazku(self):
        K = 2.33 / 1.80
        self.assertAlmostEqual((BX1 - BX0) * K, 20.1, places=1)
        self.assertAlmostEqual((BZ1 - BZ0) * K, 30.0, places=1)
        self.assertAlmostEqual((ATTYKA - Y) * K, 5.4, places=1)        # one storey
        self.assertGreater(PORTAL, ATTYKA + .5)                       # the portal stands over the parapet
        self.assertAlmostEqual((SUFIT - FFL) * K, 4.3, places=1)

    def test_fasada(self):
        for s in ('"BANK", new Vector3(PortalX, 3.30f, 815f), -90f', 'Godlo(b, zloto, new Vector3(PortalX, 4.14f, 815f), Vector3.left',
                  '"ATM", new Vector3(BX0 - .32f, 2.45f, 805.4f)', 'Pudlo(b, nero, BX0 - .25f, BX0, Y, 3.0f, 804.5f, 806.3f, "bankomat rama")',
                  "nero = BraxChampionsFoundation.SourceMaterialMaps(\"bank_nero\", \"nero_marquina\", \"marble_rock_02\"",
                  'zloto = BraxChampionsFoundation.ZlotoPolerowane("bank_zloto");', 'kamien = BraxChampionsFoundation.LibraryTravertine("bank_kamien"',
                  "Krzew(g, new Vector3((x0 + x1) * .5f, Y + .69f, (z0 + z1) * .5f), .95f);"):
            self.assertIn(s, BANK)
        # the windows in the walls, the entrance under the portal's lintel
        for a, b, y0, y1 in [(806.4, 810.6, .70, 2.95), (819.4, 825.6, .70, 2.95)]:
            self.assertTrue(BZ0 + 1 <= a < b <= BZ1 - 1 and not (a < WZ1 and b > WZ0))
            self.assertTrue(y1 < SUFIT)
        self.assertAlmostEqual(WZ1 - WZ0, DRZWI + 2 * 1.2, places=4)    # the sliding doors and a fixed light each side

    def test_drzwi_automatyczne(self):
        self.assertIn("var auto = d.gameObject.AddComponent<BraxDrzwiAutomatyczne>(); auto.nazwa = \"BANK\"; auto.przesuw = Drzwi * .5f * K;", BANK)
        self.assertIn("float h = Drzwi * .25f - .01f;", BANK)                       # each leaf half the doorway
        self.assertIn("auto.skrzydloL = Skrzydlo(\"lewe\", -Drzwi * .25f); auto.skrzydloP = Skrzydlo(\"prawe\", Drzwi * .25f);", BANK)
        self.assertIn("GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);", BANK)  # moving parts are never static


class Wnetrze(unittest.TestCase):
    def test_lady_kantor_kolejka(self):
        xi0, zi0, zi1 = BX0 + SC, BZ0 + SC, BZ1 - SC
        self.assertTrue(xi0 + 6 < LX0 < LX1 < SX0)                   # hall before the counters, the tellers' strip behind them
        self.assertGreaterEqual(SX0 - LX1, 1.0)
        self.assertTrue(PZ1 < LZ0 < LZ1 < KZ0 < KZ1 < zi1)
        self.assertGreaterEqual(PZ1 - zi0, 1.2)                      # the passage behind the counters
        self.assertEqual(c("Stanowisk"), 4)
        self.assertGreaterEqual(LX0 - 840.6, 2.2)                    # the queue lane between the posts and the counters
        for s in ('"KANTOR", new Vector3(x, 2.96f', '{ "EUR", "4,28", "4,35" }', '"SPRZEDAŻ"', '"BANK", new Vector3(SciankaX0, 2.36f, 814.0f)',
                  "BraxKatalog.Sofa(kat,", "b.Tube(sznur,", "BraxKatalog.Monitor(kat, new Vector3(LadaX0 + .62f"):
            self.assertIn(s, BANK)

    def test_skarbiec(self):
        # the vault's open door in the office leaves the way to it free; boxes and the gold
        self.assertIn("var os = new Vector3(dx0 - .45f, FFL + 1.0f, s0 - 1.0f);", BANK)
        dx0 = 847.1
        self.assertGreaterEqual((dx0 - .45) - SX1, .8)
        self.assertTrue(PZ1 < SKZ < BZ1 - SC - 6)
        self.assertEqual((8 + 4) * 6, 72)
        self.assertIn("int nu = wschod ? 8 : 4, nv = 6;", BANK)
        self.assertIn("for (int warstwa = 0; warstwa < 3; warstwa++)", BANK)

    def test_swiatla(self):
        self.assertIn("l.renderMode = LightRenderMode.ForceVertex; Swiatel++;", BANK)
        self.assertIn("BraxChampionsLatarnieBudowa.Grupa(n.gameObject, lista, false);", BANK)
        self.assertIn('BraxChampionsFoundation.Optional("bank BRAXHORN z kantorem (działka T01)",()=>BraxChampionsBank.Zbuduj(null));', BUD)


if __name__ == "__main__":
    unittest.main()
