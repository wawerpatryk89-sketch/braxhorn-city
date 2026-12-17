"""BANK BRAXHORN + KANTOR (T01), zbudowany od nowa ze zdjęcia właściciela.

Właściciel 8.12.2026 22:10 "Bank" (z jego zdjęciem); 23:51-23:54: "Zobacz, jaki ten na zdjęciu ten bank miał filary ... Gdzie są
te twoje filary ... czemu zrobiłeś białe ściany ... Od nowa rób"; "Tak jak na zdjęciu ma wyglądać ... I w środku tak samo, bądź
premium"; "za każdym razem patrzysz na zdjęcie". Zasada 11.11: "tylko Poly Haven, do wszystkiego".

Sprawdzane liczbowo (z C#): działka T01 wycięta z fundamentu, front do ulicy X800 i zebry od areny, proporcje i FILARY ze zdjęcia
(narożne i rząd bocznych na czarnych cokołach, okna cofnięte za lica filarów, fryz, gzyms), portal wyższy od skrzydeł, kolejność
frontu, szarobeżowy kamień (nie biały), czarny marmur banku i bukszpan z map Poly Haven, wnętrze (lady 1-4 i kantor, przejście,
skarbiec za ścianą), drzwi automatyczne, podgląd z kodu gry. Nic tu nie było uruchomione w Unity ani na telefonie."""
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
PREP = (TOOLS / "prepare_assets.py").read_text(encoding="utf-8")
sys.path.insert(0, str(TOOLS))
import layout as L  # noqa: E402

K = 2.33 / 1.80


def c(name, src=BANK):
    return float(re.search(r"\b%s\s*=\s*(-?[0-9.]+)f?[,;]" % name, src).group(1))


X0, Z0, X1, Z1, Y = c("SiteX0"), c("SiteZ0"), c("SiteX1"), c("SiteZ1"), c("Y")
BX0, BX1, BZ0, BZ1 = c("BX0"), c("BX1"), c("BZ0"), c("BZ1")
WNEKA, SC = c("Wneka"), c("Sc")
XI0, XI1, ZI0, ZI1 = BX0 + WNEKA + SC, BX1 - WNEKA - SC, BZ0 + WNEKA + SC, BZ1 - WNEKA - SC
FFL, COKOL, OKNO1, SUFIT, DACH, GZYMS, ATTYKA = (c(n) for n in ("FFL", "Cokol", "OknoY1", "Sufit", "Dach", "Gzyms", "Attyka"))
FZ0, FZ1, OP = c("ForZ0"), c("ForZ1"), c("Opaska")
ATZ0, ATZ1, PZ0, PZ1, OLZ1 = c("AtmZ0"), c("AtmZ1"), c("PortalZ0"), c("PortalZ1"), c("OknoLZ1")
PX, PTOP = c("PortalX"), c("PortalTop")
WZ0, WZ1, WTOP, DRZWI, DRZWIH = c("WejscieZ0"), c("WejscieZ1"), c("WejscieTop"), c("Drzwi"), c("DrzwiH")
NAR, OKB, FIL = c("Narozny"), c("OknoBok"), c("Filar")
SX0, SX1, PRZ1, PAN1 = c("SciankaX0"), c("SciankaX1"), c("PrzejscieZ1"), c("PanelZ1")
LX0, LX1, LH, SLUP, OKI = c("LadaX0"), c("LadaX1"), c("LadaH"), c("Slupek"), c("Okienko")
SKX0, SKX1, SKZ0, MUR = c("SkarbiecX0"), c("SkarbiecX1"), c("SkarbiecZ0"), c("Mur")


def bok_okno(k):
    return BX0 + NAR + k * (OKB + FIL)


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
        self.assertTrue(X0 < PX - 1 and BX1 + OP < X1 and Z0 < BZ0 - OP and BZ1 + OP < Z1)

    def test_grunt_bez_nakladek(self):
        ax1, az0, az1 = BX1 + OP, BZ0 - OP, BZ1 + OP
        kawalki = [(X0, BX0, FZ0, FZ1), (BX0, ax1, BZ1, az1), (BX0, ax1, az0, BZ0), (BX1, ax1, BZ0, BZ1),
                   (X0, X1, Z0, FZ0), (X0, X1, FZ1, Z1), (BX0, X1, FZ0, az0), (BX0, X1, az1, FZ1), (ax1, X1, az0, az1)]
        for i, a in enumerate(kawalki):
            for b in kawalki[i + 1:]:
                w = min(a[1], b[1]) - max(a[0], b[0]); h = min(a[3], b[3]) - max(a[2], b[2])
                self.assertFalse(w > 1e-6 and h > 1e-6, (a, b))
        pole = sum((a[1] - a[0]) * (a[3] - a[2]) for a in kawalki)
        self.assertAlmostEqual(pole + (BX1 - BX0) * (BZ1 - BZ0), (X1 - X0) * (Z1 - Z0), places=3)
        self.assertIn('BraxChampionsMeshBatch.Collider(kol, "podłoga działki banku"', BANK)
        self.assertLess(BANK.index("Grunt(g);"), BANK.index("Materialy();\n            var b"))        # the ground before anything can fail


class JakNaZdjeciu(unittest.TestCase):
    """The proportions measured on the owner's picture (the double door 2.75 m gives the scale)."""

    def test_proporcje_zdjecia(self):
        szer, gleb = BZ1 - BZ0, BX1 - BX0
        self.assertAlmostEqual(szer, 13.3, places=3)               # a compact bank, not the 30 m long box of the first try
        self.assertAlmostEqual(gleb, 16.5, places=3)
        self.assertAlmostEqual((ATTYKA - Y) / szer, .42, places=2)  # the picture's height to width
        self.assertAlmostEqual(DRZWIH, 2.75, places=3)
        self.assertGreater(PTOP - ATTYKA, .8)                      # the portal a storey over the wings
        self.assertLess(PX, BX0)                                   # and forward of them
        self.assertAlmostEqual((PZ1 + PZ0) * .5, 815.0, places=3)  # centred on the front, on the zebra

    def test_kolejnosc_frontu(self):
        # from the street's right (south): the corner pier, the ATM's dark panel, the narrow window, the portal, the wide
        # window, the corner pier - the picture's shares of the width
        czesci = [ATZ0 - BZ0, ATZ1 - ATZ0, PZ0 - ATZ1, PZ1 - PZ0, OLZ1 - PZ1, BZ1 - OLZ1]
        udzialy = [round(x / (BZ1 - BZ0), 2) for x in czesci]
        self.assertEqual(udzialy, [.08, .10, .09, .45, .19, .09])
        self.assertAlmostEqual(WZ0 - PZ0, PZ1 - WZ1, places=3)                    # two equal legs
        self.assertAlmostEqual(WZ1 - WZ0, DRZWI + 2 * .8, places=3)              # the double door and a sidelight each side

    def test_filary(self):
        # the corner piers and five piers on each side between six tall windows, back to the back corner pier
        self.assertAlmostEqual(bok_okno(5) + OKB, BX1 - NAR, places=3)
        self.assertEqual(BANK.count('Filarek(b, BX0, BX0 + Narozny,') + BANK.count('Filarek(b, BX1 - Narozny, BX1,'), 4)
        self.assertIn('if (k < 5) { Filarek(b, x1, x1 + Filar, BZ0, sz1, "filar"); Filarek(b, x1, x1 + Filar, nz0, BZ1, "filar"); }', BANK)
        self.assertEqual(NAR, 1.2); self.assertEqual(FIL, .9); self.assertEqual(OKB, 1.6)
        # every pier stands on black marble to the plinth's height, stone over it to the frieze
        self.assertIn("b.BoxMinMax(nero, x0, x1, Y, Cokol, z0, z1);\n        b.BoxMinMax(kamien, x0, x1, Cokol, OknoY1, z0, z1);", BANK)
        self.assertAlmostEqual(WNEKA, .35)                         # the glass and walls behind the piers' faces
        self.assertAlmostEqual(COKOL - Y, .84, places=2)

    def test_fryz_gzyms_portal(self):
        self.assertTrue(OKNO1 < SUFIT < DACH < GZYMS < ATTYKA < PTOP)
        self.assertAlmostEqual(GZYMS - OKNO1, 1.15, places=2)      # the deep frieze over the windows
        for s in ('Pudlo(b, kamien, BX0, fx1, OknoY1, Gzyms, BZ0, PortalZ0); Pudlo(b, kamien, BX0, fx1, OknoY1, Gzyms, PortalZ1, BZ1);',
                  'gzyms = BraxChampionsHarbour.Surface("bank_gzyms"',
                  '"BANK", new Vector3(PortalX, WejscieTop + .27f, 815f), -90f, .90f, .10f, .10f, 3.7f, serif: true)',
                  'Godlo(b, zloto, new Vector3(PortalX, WejscieTop + 1.31f, 815f), Vector3.left, .95f, .09f);',
                  'b.BoxMinMax(ledZloty, PortalX - .012f, PortalX, PortalTop - .13f, PortalTop - .08f, PortalZ0 + .03f, PortalZ1 - .03f);',
                  'b.BoxMinMax(ledZloty, BX0 + .03f, BX0 + .09f, OknoY1 - .015f, OknoY1, PortalZ1, OknoLZ1);'):
            self.assertIn(s, BANK)

    def test_front_elementy(self):
        for s in ('Bankomat(b, new Vector3(fx, Y, (AtmZ0 + AtmZ1) * .5f), Vector3.left, false);',
                  'Okno(b, true, a, PortalZ1, OknoLZ1, FFL + .06f, OknoY1, 1, Poprzeczka);',      # the wide window: a mullion, a transom
                  'Trawienie(b, true, a - .02f, PortalZ1, OknoLZ1, (SlupekL + OknoLZ1) * .5f, Vector3.left);',
                  'Kinkiet(b, new Vector3(BX0, 2.55f, (OknoLZ1 + BZ1) * .5f), Vector3.left);',
                  '"ArenaLobby/security_camera_01/security_camera_01_1k.gltf", "kamera nad bankomatem"',
                  'Bukszpan(b, x0 + .02f, x1 - .02f, h - .06f, h + .56f, z0 + .02f, z1 - .02f, (int)(zc * 10f));',
                  'BraxChampionsLetters3D.Text(s, zloto, zloto, "BANK", new Vector3(.02f, 1.45f, -.013f), 180f'):   # on the right leaf
            self.assertIn(s, BANK)
        self.assertEqual(BANK.count("Kinkiet(b, new Vector3("), 7)                # 8 sconces: 5 outside, 3 inside (one call in a loop of two)
        self.assertEqual(BANK.count("serif: true"), 4)             # the portal, the black wall, the banner, the door

    def test_tyl(self):
        self.assertIn("float tx = BX1, tx0 = XI1;", BANK)          # flat, flush with its corner piers
        for s in ('"szafa wentylacji"', '"klimatyzator"', '"drzwi serwisowe"', 'Pudlo(b, zolty,'):
            self.assertIn(s, BANK)


class Materialy(unittest.TestCase):
    def test_kamien_szarobezowy_nie_bialy(self):
        m = re.search(r'kamien = BraxChampionsFoundation\.Fotoskan\("bank_kamien", "marble_01", 3\.8f, new Color\((\d+)f / 255f, (\d+)f / 255f, (\d+)f / 255f\)', BANK)
        r, g, b = (int(v) for v in m.groups())
        self.assertLess(max(r, g, b), 175)                         # 23:51 "czemu zrobiłeś białe ściany": greige, never white
        self.assertTrue(r > g > b)                                 # warm, as the picture's stone
        self.assertNotIn("LibraryTravertine", BANK)

    def test_tylko_poly_haven(self):
        self.assertNotIn("ambientcg", BANK.lower()); self.assertNotIn("LibraryAcg", BANK)
        self.assertIn('nero = BraxChampionsFoundation.SourceMaterialMaps("bank_nero", "nero_bank", "marble_rock_02", 1.6f, Color.white);', BANK)
        self.assertIn('bukszpan = BraxChampionsFoundation.SourceMaterialMaps("bank_bukszpan", "bukszpan", "forest_leaves_03", .35f, Color.white);', BANK)
        self.assertIn("report.append(nero_marquina.main_bank(DEST))", PREP)
        self.assertIn("report.append(bukszpan.main(DEST))", PREP)
        self.assertIn("'forest_leaves_03'", PREP)
        fx = json.loads((TOOLS / "pbr-provider-preflight.json").read_text())
        self.assertIn("forest_leaves_03", fx)
        mod = (TOOLS / "prepare_arena_lobby_models.py").read_text(encoding="utf-8")
        self.assertIn("'security_camera_01': ('1k', {", mod)
        self.assertIn("'security_camera_01.bin': (386836, 'e48ddbe564323963c0c37e29b4d0ca4b'),", mod)

    def test_marmur_banku_ciemny_zyly_szare(self):
        import nero_marquina as n
        from PIL import Image
        im = Image.radial_gradient('L').resize((256, 256)).convert('RGB')
        out = n.make_bank(im)
        self.assertLessEqual(max(high for low, high in out.getextrema()), n.BANK_VEIN[0] + n.BANK_CLOUD + 1)   # the veins never white
        self.assertEqual(n.BANK_OUT, 'nero_bank_diff_4k.jpg')
        self.assertEqual(n.OUT, 'nero_marquina_diff_4k.jpg')       # PULS keeps its own map
        self.assertEqual(n.BLACK, (18, 17, 19))

    def test_bukszpan_zielony(self):
        import bukszpan
        from PIL import Image
        out = bukszpan.make(Image.radial_gradient('L').convert('RGB'))
        for _, (r, g, b) in out.getcolors(maxcolors=out.width * out.height):
            self.assertTrue(g >= r and g >= b)                     # every pixel green, dark or light


class Wnetrze(unittest.TestCase):
    def test_lady_i_kantor_mieszcza_sie(self):
        self.assertEqual(c("Stanowisk"), 4)
        self.assertAlmostEqual(PAN1 + 5 * (SLUP + OKI) + SLUP, ZI1, places=3)   # kantor + 4 counters + 6 posts, wall to wall
        self.assertGreaterEqual(PRZ1 - ZI0, 1.3)                   # the passage to the back
        self.assertTrue(XI0 + 6 < LX0 < LX1 < SX0)
        self.assertAlmostEqual(LH, 1.05)
        self.assertIn("int numer = i == 0 ? 0 : Stanowisk + 1 - i;", BANK)       # from the north: 1, 2, 3, 4, then KANTOR
        for s in ('{ "EUR", "4,28", "4,35" }', '"SPRZEDAŻ"', '"KURSY WALUT"', 'Tabliczka(b, zc, numer == 0 ? "KANTOR" : numer.ToString()',
                  '"BANK", new Vector3(SciankaX0, 1.95f, zs), -90f, .46f', 'Godlo(b, zloto, new Vector3(SciankaX0, 2.52f, zs), Vector3.left, .95f, .07f);', "Sofa(b, 837.95f, ZI0);", "Listwy(b, BX0 + Narozny, LadaX0 - .1f, ZI1);",
                  "Bankomat(b, new Vector3(pz + Filar * .5f, FFL, ZI0), Vector3.forward, true);", "b.Tube(sznur,",
                  "BraxKatalog.Laptop(kat, new Vector3(LadaX0 + .62f, y1 + .06f, zc + .50f), Vector3.right, (numer == 0 ? 5 : numer) + 1);",
                  'Pudlo(b, nero, XI0, XI0 + .6f, FFL, Sufit, 812.45f, 813.05f, "kolumna")'):
            self.assertIn(s, BANK)

    def test_skarbiec_i_korytarz(self):
        # the corridor behind the black wall stays 1.3 m clear with the round door swung flat against the vault's wall
        self.assertIn("var os = new Vector3(sx0 - .42f, FFL + 1.0f, oz0 - 1.12f);", BANK)
        self.assertGreaterEqual((SKX0 - .42) - SX1, 1.3)
        self.assertGreaterEqual(XI1 - (SKX1 + MUR), 1.0)           # the vestibule to the back door
        self.assertTrue(SKZ0 < 815.6 and 817.0 > SKZ0)             # the back door opens into the vestibule, not the vault
        self.assertIn("int nu = wschod ? 7 : 3, nv = 6;", BANK)
        self.assertIn("for (int warstwa = 0; warstwa < 3; warstwa++)", BANK)

    def test_drzwi_automatyczne_i_swiatla(self):
        self.assertIn("var auto = d.gameObject.AddComponent<BraxDrzwiAutomatyczne>(); auto.nazwa = \"BANK\"; auto.przesuw = Drzwi * .5f * K;", BANK)
        self.assertIn("float h = Drzwi * .25f - .01f;", BANK)
        self.assertIn("GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);", BANK)  # moving parts are never static
        self.assertIn("l.renderMode = LightRenderMode.ForceVertex; Swiatel++;", BANK)
        self.assertIn("BraxChampionsLatarnieBudowa.Grupa(n.gameObject, lista, false);", BANK)
        self.assertIn('BraxChampionsPostep.Krok("bank BRAXHORN z kantorem (działka T01)",()=>BraxChampionsBank.Zbuduj(null));', BUD)


class Szeryf(unittest.TestCase):
    def test_szeryfowy_napis(self):
        LK = (ED / "BraxChampionsLetters3D.cs").read_text(encoding="utf-8")
        KIT = (TOOLS / "build_letter_kit.py").read_text(encoding="utf-8")
        self.assertIn('KitSerifPath="Assets/Source/Mistrzowie/LetterKitSerif.bytes"', LK)
        self.assertIn("float maxWidth=0f,bool serif=false)", LK)
        self.assertIn("SERIF_FILES = [FONT_DIR / 'Cinzel-Bold-latin.ttf', FONT_DIR / 'Cinzel-Bold-latin-ext.ttf']", KIT)
        for f in ("Cinzel-Bold-latin.ttf", "Cinzel-Bold-latin-ext.ttf", "Cinzel-OFL.txt"):
            self.assertTrue((TOOLS / "fonts" / f).is_file(), f)
        self.assertIn("SIL Open Font License", (TOOLS / "fonts/Cinzel-OFL.txt").read_text(encoding="utf-8"))


class Podglad(unittest.TestCase):
    """23:03 "Jak to normalne zdjęcie banku do akceptacji": the preview runs the bank's own C# on the shim and Blender renders it."""

    def test_ten_sam_kod(self):
        proj = (TOOLS / "podglad_budynek/budynek.csproj").read_text(encoding="utf-8")
        self.assertIn('<Compile Include="../../../unity-city/Assets/Editor/Mistrzowie/BraxChampionsBank.cs" />', proj)
        self.assertIn('<Compile Include="../../../unity-city/Assets/Editor/Mistrzowie/BraxChampionsLetters3D.cs" />', proj)
        shim = (TOOLS / "podglad_budynek/Shim.cs").read_text(encoding="utf-8")
        real = (ED / "BraxChampionsMeshBatch.cs").read_text(encoding="utf-8")
        for line in ("Quad(m, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1));", "Quad(m, b1, b0, t0, t1);",
                     "if (Vector3.Dot(Vector3.Cross(cc - a, d - b), fn) > 0) { p.v.Add(a); p.v.Add(b); p.v.Add(cc); p.v.Add(d);"):
            self.assertIn(line, shim); self.assertIn(line, real)
        # the shim's Fotoskan keeps the game's brightest-1 % for marble_01
        fnd = (ED / "BraxChampionsFoundation.cs").read_text(encoding="utf-8")
        self.assertIn('{"marble_01",new Vector3(191,175,141)}', fnd)
        self.assertIn('slug == "marble_01" ? new Vector3(191, 175, 141)', shim)
        rb = (TOOLS / "podglad_budynek/render_blender.py").read_text(encoding="utf-8")
        self.assertIn("'Khronos PBR Neutral'", rb)
        self.assertIn("if 'kamera' in m['name']:", rb)


if __name__ == "__main__":
    unittest.main()
