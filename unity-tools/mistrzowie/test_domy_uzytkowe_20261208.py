"""Właściciel 8.12.2026 20:26: "Domy potem sprawdź wszystkie wyposażenie ... wszystkie domy mają być funkcjonalne i
urzytkowe"; 20:35: "te domu mają pięknie wyglądać w środku i zewnątrz trawskiem tekstury działające telewizory"; 20:36:
"Prawdziwe tekstury miało być".

Sprawdzenie wszystkich domów regionu:
 - łóżka z katalogu (wille 1-3, willa na klifie, apartamenty) były do SIEDZENIA (W.Siedzisko bez lie) - teraz do leżenia;
 - 26 domów z osiedla (OSIEDLE PÓŁNOC, OSIEDLE NAD MORZEM): sofa, fotele, krzesła bez miejsc do siedzenia, łóżko bez
   leżenia, płaskie kolory (pościel, wezgłowie, pledy, dywany, marmur, łupek, sufity, drewno) - teraz miejsca, leżenie i
   prawdziwe skany Poly Haven w średnim kolorze dawnego koloru; telewizory już były miejskie (działające)."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
DU = (ED / "BraxChampionsDomyUzytkowe.cs").read_text(encoding="utf-8")
ZO = (ED / "BraxChampionsZOsiedla.cs").read_text(encoding="utf-8")
KD = (ED / "BraxKatalogDom.cs").read_text(encoding="utf-8")
OS = (ROOT / "unity-city/Assets/Editor/Claude/BraxClaudeOsiedle.cs").read_text(encoding="utf-8")
VILLA = OS.split("static void Villa(int index", 1)[1].split("static void ShopInterior(", 1)[0]


def mapa():
    body = DU.split("Prawdziwe =", 1)[1].split("};", 1)[0]
    out = []
    for keys, est, slug, m in re.findall(r"\(new\[\] \{ ([^}]*) \}, (true|false), \"([a-z0-9_]+)\", ([0-9.]+)f\)", body):
        out.append(([k for k in re.findall(r'"([^"]*)"', keys)], est == "true", slug, float(m)))
    return out


def gladkie():
    body = DU.split("ZostajeGladkie =", 1)[1].split("};", 1)[0]
    return re.findall(r'"([^"]*)"', body)


def prawdziwy(nazwa):
    """BraxClaudeOsiedle.Prawdziwy's choice for a Plain named nazwa (None: it stays a clean colour)"""
    low = nazwa.lower()
    if any(z in low for z in gladkie()):
        return None
    for keys, est, slug, m in mapa():
        if any(k in low for k in keys):
            return slug
    return None


class LozkaDoLezenia(unittest.TestCase):
    def test_lozka_katalogu_do_lezenia_wszedzie(self):
        self.assertIn('public static bool Lezy(string label) => !string.IsNullOrEmpty(label) && (label.StartsWith("łóżko", System.StringComparison.OrdinalIgnoreCase) || label.StartsWith("ŁÓŻKO"));', KD)
        for f in ("BraxChampionsWille.cs", "BraxChampionsWillaKlif.cs", "BraxChampionsWillaNabrzeze.cs", "BraxChampionsWillaWyspa.cs", "BraxChampionsWillaWzgorze.cs"):
            s = (ED / f).read_text(encoding="utf-8")
            self.assertIn("seat = (p, f, l) => { W.Siedzisko(p, f, l, BraxKatalog.Lezy(l));", s, f)
            self.assertNotIn("W.Siedzisko(p, f, l);", s, f)
        self.assertIn('seat=(p,f,l)=>W.Siedzisko(p,f,l+" "+number,BraxKatalog.Lezy(l))', (ED / "BraxChampionsApartments.cs").read_text(encoding="utf-8"))
        # every catalogue bed of the region is called "łóżko"; the kit's seat takes "lie" as its 4th argument
        for f in ED.glob("*.cs"):
            for label in re.findall(r"BraxKatalog\.Bed\(.*\"([^\"]+)\"\);", f.read_text(encoding="utf-8")):
                self.assertEqual(label, "łóżko", f.name)
        kit = (ROOT / "unity-city/Assets/Editor/Claude/Wnetrza/BraxWnetrzaKit.cs").read_text(encoding="utf-8")
        self.assertIn('public static BraxSeat Siedzisko(Vector3 srodek, Vector3 twarz, string etykieta = "ŁAWKA", bool lezy = false)', kit)

    def test_lezenie_na_lozku_katalogu(self):
        # BraxKatalog.Bed: places .84 m from the foot facing it, the mattress top .57; BraxSeat lying: the feet at the place +
        # forward x .9 - just past the foot (2 m bed), the head 2.33 m back from the feet, at the headboard
        self.assertIn("foreach (float s in new[] { -1f, 1f }) SeatAt(c, p, f, s * Wb * .32f, .57f, .84f, label);", KD)
        seat = (ROOT / "unity-city/Assets/Claude/BraxSeat.cs").read_text(encoding="utf-8")
        self.assertIn("surfaceY + .12f, transform.position.z) + fwd * .9f;", seat)
        stopy = .84 - .9                                                      # from the foot's edge, toward the head (+)
        self.assertAlmostEqual(stopy, -.06, places=6)
        self.assertLess(abs(stopy + 2.33 - (2.0 + .14)), .25)                 # the head at the headboard


class DomyZOsiedla(unittest.TestCase):
    def test_wolane_w_obu_osiedlach_po_telewizorach(self):
        for tag in ("OSIEDLE_POLNOC", "OSIEDLE_MORZE"):
            i = ZO.index('BraxChampionsDomyUzytkowe.Uzbroj(domy, "%s");' % tag)
            self.assertLess(ZO.rindex("TelewizorMiasta(dom,", 0, i), i)     # the TVs (which find the estate's by its colours) first
        self.assertIn('Debug.Log("MISTRZOWIE_DOMY_UZYTKOWE " + tag', DU)

    def test_siedzenia_na_modelach_osiedla(self):
        sit = re.search(r"Siedzace = \{ (.*?) \};", DU).group(1)
        names = re.findall(r'"([^"]+)"', sit)
        self.assertEqual(set(names), {"sofa_02", "sofa_03", "modern_arm_chair_01", "dining_chair_02", "mid_century_lounge_chair"})
        for n in names:
            self.assertIn('Model("%s")' % n, ZO)                              # loaded for the city's houses
        self.assertIn("o.name = src.name;", OS)                               # Put names the piece by its model
        for put in ("Put(sofaLux ? sofaLux : offSofa", "Put(offArm,", "Put(lounge,", "Put(offChair,"):
            self.assertIn(put, VILLA)
        self.assertNotIn("Ottoman", sit)                                      # a footrest, not a seat
        # a seat's object is its surface point (the explorer's height check reads it back the same way)
        self.assertIn('var g = new GameObject("Siedzisko: " + label);', DU)
        self.assertIn('if (!s.name.StartsWith("Siedzisko: ", StringComparison.Ordinal)) continue;', (ED / "BraxChampionsExplorer.cs").read_text(encoding="utf-8"))

    def test_lozko_osiedla_po_poscieli(self):
        self.assertIn('var linen = Plain("pościel biała", new Color(.94f, .94f, .92f), .1f);', VILLA)
        self.assertIn('Plain("tkanina wezgłowia grafit"', VILLA)
        self.assertIn('public const string Posciel = "Osiedle: pościel biała", Wezglowie = "Osiedle: tkanina wezgłowia";', DU)
        self.assertIn('var m = new Material(Shader.Find("Standard")) { name = "Osiedle: " + key', OS)
        # the estate's bed (head to the right wall rI, foot to -a): the bedding's bounds, the headboard behind them
        bA, Y2 = 0.0, 0.0
        linen = [(bA - 1.97, bA - .02, Y2 + .36, Y2 + .58), (bA - 2.02, bA - .62, Y2 + .52, Y2 + .61), (bA - 2.02, bA - .62, Y2 + .3, Y2 + .61),
                 (bA - 2.04, bA - 2.02, Y2 + .3, Y2 + .61), (bA - .5, bA - .08, Y2 + .58, Y2 + .78)]
        x0, x1 = min(l[0] for l in linen), max(l[1] for l in linen); y0 = min(l[2] for l in linen)
        head = (bA + bA - .03) / 2                                            # the headboard's fabric: bA .. rI - .03 (rI = bA + .12)
        f = -1.0 if head > (x0 + x1) / 2 else 1.0                            # from the headboard toward the bedding
        foot = (x0 + x1) / 2 + f * (x1 - x0) / 2
        self.assertAlmostEqual(foot, bA - 2.04, places=6)
        seat = foot - f * .84
        self.assertTrue(bA - 1.97 < seat < bA - .02)                         # on the mattress
        surface = y0 + float(re.search(r"MateracNadPoscielą = ([0-9.]+)f", DU).group(1))
        self.assertAlmostEqual(surface, Y2 + .61, places=6)                   # the duvet's top
        self.assertAlmostEqual(seat + f * .9, foot - .06, places=6)           # lying: the feet just past the foot
        self.assertIn('Miejsce(dom, stopy - f * .84f + right * (s * sz * .29f), f, surface, "ŁÓŻKO", true); Lozka++;', DU)
        self.assertLess(1.9 * .29, .89)                                       # both places on the 1.8 m mattress


class PrawdziweTekstury(unittest.TestCase):
    def test_kazdy_skan_jest_w_buildzie(self):
        city = (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8")
        est = (ROOT / "unity-tools/claude/fetch_osiedle.py").read_text(encoding="utf-8")
        m = mapa()
        self.assertGreaterEqual(len(m), 10)
        for keys, osiedle, slug, metry in m:
            self.assertIn(('"%s":' % slug) if osiedle else ("'%s'" % slug), est if osiedle else city, slug)
            self.assertTrue(.3 <= metry <= 3.0, slug)

    def test_co_dostaje_skan_a_co_zostaje_czyste(self):
        plains = set(re.findall(r'Plain\("([^"]+)"', VILLA))
        self.assertGreater(len(plains), 20)
        expect = {
            "pościel biała": "cotton_jersey", "tkanina wezgłowia grafit": "terlenka", "tkanina wezgłowia beż": "terlenka",
            "pled bordo": "poly_wool_herringbone", "dywan salonu granat": "poly_wool_herringbone", "dywan sypialni krem": "poly_wool_herringbone",
            "marmur biały blatów": "marble_01", "sufit biały": "painted_plaster_wall", "łupek prysznica": "granite_tile_04",
            "telewizor ramka": None, "telewizor ekran": None, "fronty kuchni grafit mat": None, "lakier biały szafy": None,
            "abażur len": "cotton_jersey", "czarny marmur cokołów": "marble_01", "skóra koniak": "fabric_leather_02", "mata gumowa siłowni": "rubber_tiles",
            "materac leżaka granat": "cotton_jersey", "lakier fortepianowy": None, "piasek boiska": "coast_sand_02", "złoto pucharów": None, "aluminium szczotkowane": None,
        }
        for name, slug in expect.items():
            if name in plains:
                self.assertEqual(prawdziwy(name), slug, name)
        self.assertTrue({"pościel biała", "sufit biały", "marmur biały blatów", "telewizor ekran"} <= plains)
        changed = sorted(n for n in plains if prawdziwy(n))
        self.assertGreaterEqual(len(changed), 8, changed)
        # glass, mirrors, screens, lights and metals keep their clean colour; walnut before any other wood
        for keep in ("szk", "lustr", "ekran", "chrom", "stal", "lakier"):
            self.assertIn(keep, gladkie())
        self.assertEqual(prawdziwy("okleina orzech (okna, drzwi, rynny)"), "smoked_walnut_veneer")

    def test_odcien_zachowuje_sredni_kolor(self):
        self.assertIn("float T(float t, float m) => Mathf.LinearToGammaSpace(Mathf.Clamp(t / Mathf.Max(.004f, m), 0f, 4f));", DU)
        self.assertIn('m.mainTexture = kolor; m.SetTextureScale("_MainTex", Vector2.one / metry);', DU)   # UV in metres (Plain's tile 1)
        self.assertIn("mats[key] = m; tile[m] = 1f; return m;", OS.split("static Material Plain(", 1)[1].split("}", 2)[0] + "}" + OS.split("static Material Plain(", 1)[1].split("}", 2)[1])
        # only flat estate colours: no texture yet, opaque, not glowing
        self.assertIn('if (!plain || !plain.shader || plain.shader.name != "Standard" || plain.mainTexture || plain.renderQueue > 2450) return null;', DU)
        self.assertIn('if (!plain.name.StartsWith("Osiedle: ") || plain.IsKeywordEnabled("_EMISSION")) return null;', DU)


if __name__ == "__main__":
    unittest.main()
