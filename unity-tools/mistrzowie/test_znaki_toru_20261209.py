"""Tablice kierunku na zakrętach toru kładów (właściciel 9.12.2026 11:28: "Jakieś oznakowanie, w którą stronę jechać, bo jak się
wypadnie z toru, to potem chyba nie wiadomo, w którą stronę jechać"; 12:15 po przeglądzie toru "rób dalej, rób jak najlepiej").

Sprawdzane: każdy zakręt od 40 st. (pole, start, las, esy) ma po zewnętrznej żółte tablice 1,2 x 0,75 m z czarną strzałką w
stronę zakrętu, zwrócone do jadącego 15 m przed nimi (1 / 2 / 3 zależnie od kąta), za oponami na ich półce, nad krawędzią toru
obok (nasyp, banda); jednostronne - tył to goła blacha (w esach i nawrotach tył tablicy patrzy na inny kawałek toru: krzyż
"zła strona" pokazywałby go jadącemu dobrze); bez napisów, bez kolizji (składają się pod kładem jak tyczki), lakier na Leather
White z Poly Haven, słupek ze stali toru; podgląd toru je liczy. Nic nie było uruchamiane w Unity ani na telefonie."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
ZNAKI = (ED / "BraxChampionsZnakiToru.cs").read_text(encoding="utf-8")
TOR = (ED / "BraxChampionsTorKladow.cs").read_text(encoding="utf-8")
TOOLS = ROOT / "unity-tools/mistrzowie"


def f(name):
    return float(re.search(r"\b%s = (-?[0-9.]+)f" % name, ZNAKI).group(1))


class Tablice(unittest.TestCase):
    def test_wpiete_w_tor(self):
        meta = (ED / "BraxChampionsZnakiToru.cs.meta").read_text(encoding="utf-8")
        self.assertIn("MonoImporter:", meta); self.assertRegex(meta, r"guid: [0-9a-f]{32}\n")
        i = TOR.index("        Tyczki(b);\n")
        self.assertEqual(TOR.index("        BraxChampionsZnakiToru.Zbuduj(b);"), i + len("        Tyczki(b);\n"))
        self.assertIn("BraxChampionsZnakiToru.cs", (TOOLS / "tor_preview/tor_preview.csproj").read_text(encoding="utf-8"))

    def test_gdzie_stoja(self):
        self.assertEqual(f("MinKat"), 40)
        self.assertIn("int n = kat < 100f ? 1 : kat < 160f ? 2 : 3;", ZNAKI)
        self.assertIn("bool lewo = o.kr[sz] > 0f; float u0 = lewo ? -1f : 1f;", ZNAKI)          # the outside of the turn
        self.assertIn("float off = O.Polka(i, u0) > .5f ? ZaOponami : ZaPoboczem;", ZNAKI)      # behind a tyre wall on its ledge
        self.assertGreater(f("ZaOponami"), 1.1 + .6)                                             # past the wall's stacks
        self.assertLess(f("ZaOponami"), 2.5)                                                     # on its 2.5 m ledge
        self.assertGreater(f("ZaPoboczem"), .5 + .3)                                             # past the stakes (0.5 m)
        self.assertIn("int r = T.Indeks(s - Widz);", ZNAKI); self.assertEqual(f("Widz"), 15)   # facing the rider coming
        self.assertIn("if (OdInnych(p, s) < 1.5f)", ZNAKI)                                       # never on another part of the loop

    def test_jak_wygladaja(self):
        self.assertEqual((f("TablicaW"), f("TablicaH"), f("Spod"), f("NadTorem")), (1.2, .75, 1, .9))
        self.assertGreater(f("Spod"), 5 * .165)                                                  # over a wall of five tyres
        self.assertIn("float spod = Mathf.Max(Spod, T.Tor(i, u0 * o.w[i] * .5f) + NadTorem - p.y);", ZNAKI)   # over the track's edge
        self.assertIn('SourceMaterial("tor_kladow_znak_zolty", "leather_white", .5f,', ZNAKI)
        self.assertIn('SourceMaterial("tor_kladow_znak_czarny", "leather_white", .5f,', ZNAKI)
        self.assertIn("var strzalka = Obraz(b, c, vr, f, Grubosc * .5f + .004f, lewo);", ZNAKI)   # mirrored for a left turn
        self.assertNotIn("-vr, -f", ZNAKI); self.assertNotIn("czerwien", ZNAKI)                  # single-sided: no cross on the back
        kod = re.sub(r"//[^\n]*|///[^\n]*", "", ZNAKI)
        self.assertNotRegex(kod, r"Kolizja|Collider|Letters3D|TextMesh|Font\b|\bLight\b")



class TasmaWLesie(unittest.TestCase):
    """9.12 przegląd toru: ścieżka w lesie wyglądała jak ściółka obok, nitki biegną obok siebie w przeciwne strony - tyczki z
    taśmą także w lesie (jak na polu); przy kłodzie w poprzek tyczka odsunięta do 1 m (końce kłody 0,6 m za poboczem)."""

    def test_tyczki_w_lesie(self):
        start = TOR.index("    static void Tyczki("); f = TOR[start:TOR.index("    static void Plot(", start)]
        self.assertNotIn("WLesie(", f)                                                          # no break in the woods
        self.assertIn("if (p.typ == Typ.Klody && o.s[i] > p.s0 - 1.5f && o.s[i] < p.s0 + 2.5f + Mathf.Max(1, p.n) * KlodaOdstep) przyKlodzie = .5f;", f)
        self.assertIn("float u = bok * (o.w[i] * .5f + Pobocze + .5f + przyKlodzie)", f)
        self.assertIn("float hw = o.w[i] * .5f + Pobocze + .6f", TOR)                            # the log's end past the shoulder
        self.assertIn("if (Mathf.Abs(o.x[i] - MetaX) < 6f && o.z[i] > 905f) { Paliki[0].Add(przerwa); Paliki[1].Add(przerwa); continue; }", f)




class Pacholki(unittest.TestCase):
    """12:56 "I co jakiś czas powinien być jakiś pachołek stać z kierunkiem jazdy, wiesz co chodzi, żeby się nie pomylić. A jak
    ktoś jedzie w złym kierunku, to zaraz będzie wiedział" - pachołki co 40 m na zmianę po obu stronach, tabliczka wzdłuż toru,
    strzałka w stronę jazdy z obu stron."""

    def test_gdzie(self):
        self.assertEqual((f("PacholekCo"), f("PacholekZa"), f("OdTablic")), (40, .9, 20))
        self.assertIn("int i = T.Indeks(s); float u0 = k % 2 == 0 ? 1f : -1f;", ZNAKI)          # the sides by turns
        self.assertIn("if (O.Polka(i, u0) > .1f) continue;", ZNAKI)                               # not on a tyre wall's ledge
        self.assertIn("(pr.typ == T.Typ.Klody || pr.typ == T.Typ.Brod)", ZNAKI)                  # not by a log, not in the ford
        self.assertIn("foreach (var z in Znaki) if (new Vector2(z.p.x - p.x, z.p.z - p.z).magnitude < OdTablic) blisko = true;", ZNAKI)
        self.assertIn("if (T.DoPaddocku(p.x, p.z) < 2f || T.DoWjazdu(p.x, p.z) < 2f) continue;", ZNAKI)
        self.assertLess(ZNAKI.index("foreach (var (p, f, lewo, spod) in Rozmiesc())"), ZNAKI.index("foreach (var (p, kier) in RozmiescPacholki())"))

    def test_jak_wyglada(self):
        self.assertIn("b.Cylinder(T.pomarancz, stopa, R0, PacholekH, 16, Quaternion.identity, true, false, R1);", ZNAKI)
        self.assertIn("foreach (var (h0, h1) in new[] { (.30f, .40f), (.48f, .55f) })", ZNAKI)   # two white bands
        self.assertIn("var bok = Vector3.Cross(Vector3.up, kier).normalized;", ZNAKI)              # the board along the track
        self.assertIn("foreach (var f in new[] { bok, -bok })", ZNAKI)                              # both faces
        self.assertIn("bool lustro = Vector3.Dot(kier, vr) < 0f;", ZNAKI)                           # the arrow the track's way
        self.assertIn('"PACHOLEK "', (TOOLS / "tor_preview/TorMain.cs").read_text(encoding="utf-8"))



if __name__ == "__main__":
    unittest.main()
