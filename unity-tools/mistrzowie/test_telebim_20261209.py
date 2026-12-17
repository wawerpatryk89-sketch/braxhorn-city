"""Telebim na żywo z kamer toru kładów (właściciel 9.12.2026 13:24-13:26: "stara pikselowa tablica ma być usunięta ... Kamery
ustawimy na torze i będzie można oglądać przejazd tam ... Widzowie będą mogli ... oglądać tam na bieżąco trasę", "Tak samo start
będzie pokazywać ta tablica", "Dobry pomysł"; "mamy ten taras u góry, tam też ... coś dać, żeby można było oglądać ... żeby nie
było za ciężko na telefon, ale zrób jak najlepiej").

Sprawdzane: ekran tablicy wyścigu (10 x 5 m) to telebim - piksele LED już do niego nie trafiają; 7 kamer TV na słupkach przy
torze (start przed maszyną startową, stoły, nawroty pola, las), głowice same się obracają (nie statyczne), Camera nigdy włączona;
jeden obraz 512 x 256 dla telebimu i ekranu tarasu VIP, renderowany ręcznie 12 razy na sekundę i tylko gdy któryś ekran jest
widoczny i blisko; start pokazuje kamera startu (nikt nie jedzie albo odliczanie), jazdę - kamera najbliżej kładu, cięcie nie
częściej niż co 2,5 s. Nic nie było uruchamiane w Unity ani na telefonie."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
RT = ROOT / "unity-city/Assets/Mistrzowie"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
TEL = (RT / "BraxChampionsTelebim.cs").read_text(encoding="utf-8")
BUD = (ED / "BraxChampionsTelebimTor.cs").read_text(encoding="utf-8")
TOR = (ED / "BraxChampionsTorKladow.cs").read_text(encoding="utf-8")
WYS = (RT / "BraxChampionsWyscig.cs").read_text(encoding="utf-8")
TOOLS = ROOT / "unity-tools/mistrzowie"


class Telebim(unittest.TestCase):
    def test_zamiast_pikseli(self):
        for f in (RT / "BraxChampionsTelebim.cs.meta", ED / "BraxChampionsTelebimTor.cs.meta"):
            self.assertRegex(f.read_text(encoding="utf-8"), r"MonoImporter:[\s\S]*")
        self.assertIn("var ekrany = te.GetComponentsInChildren<MeshRenderer>(true); w.tablica = null;", TOR)
        self.assertIn("BraxChampionsTelebimTor.Zbuduj(g, b, w, ekrany.Length > 0 ? ekrany[0] : null);", TOR)
        self.assertIn("var ekran = BraxChampionsTelebimTor.MaterialEkranu();", TOR)
        self.assertIn("if (!tablica) return;", WYS)                                              # its pixels paint nothing now
        self.assertIn("public bool Odlicza => faza == Faza.Odliczanie;", WYS)

    def test_kamery(self):
        n = len(re.findall(r'^\s+\("[^"]+", -?[0-9.]+f, [0-9.]+f, -?[0-9.]+f, [0-9.]+f, [0-9.]+f\),', BUD, re.M))
        self.assertEqual(n, 7)
        self.assertIn('("start", -92f, 902.5f, -71f, 915f, 1.2f)', BUD)                           # before the gate
        self.assertIn("GameObjectUtility.SetStaticEditorFlags(tr.gameObject, (StaticEditorFlags)0);", BUD)   # the head turns
        self.assertIn("cam.enabled = false;", BUD)
        self.assertIn("cam.nearClipPlane = .65f * K;", BUD)                                       # past its own lens
        self.assertIn("cam.allowHDR = false; cam.allowMSAA = false;", BUD)
        self.assertIn('bb.Box(T.czerwien, new Vector3(.08f, .19f, .14f), new Vector3(.04f, .03f, .04f));', BUD)   # the tally lamp

    def test_lekko_dla_telefonu(self):
        self.assertIn("public int szer = 512, wys = 256;", TEL)
        self.assertIn("public float klatek = 12f, ramka = 7f, ciecie = 2.5f;", TEL)
        self.assertIn("if (!rt || Time.time<nastepna) return;", TEL)
        self.assertIn("if (!NaTrybunie && !Ogladany()) return;", TEL)
        self.assertIn("NaTrybunie ? 960 : szer", TEL)
        self.assertIn("NaTrybunie?24f:klatek", TEL)
        self.assertIn("if (!ekrany[i] || !ekrany[i].isVisible) continue;", TEL)
        self.assertIn("kamery[i].enabled = false; kamery[i].targetTexture = rt;", TEL)
        self.assertEqual(TEL.count("new RenderTexture("), 1)                                       # one picture for both screens
        self.assertIn("t.ekrany = new[] { telebim, taras };", BUD)

    def test_rezyseria(self):
        self.assertIn("if (!klad || (wyscig && wyscig.Odlicza))", TEL)                             # the start
        self.assertIn("if (best != aktywna && Time.time - ostatnieCiecie >= ciecie)", TEL)
        self.assertIn("float naFov = 2f * Mathf.Atan(ramka * .5f / Mathf.Max(1f, kier.magnitude)) * Mathf.Rad2Deg;", TEL)

    def test_taras(self):
        self.assertIn("float yd = T.PaddockY + KL.TH, xm = (KL.BX0 + KL.BX1) * .5f, z = KL.HZ0 + 11f, yb = yd + 1.75f, yt = yb + 1f", BUD)
        self.assertIn('"TOR DO KŁADÓW | taras VIP: ekran na żywo"', BUD)
        self.assertNotIn("Telebim", (ED / "BraxChampionsKlubKladow.cs").read_text(encoding="utf-8"))   # the club's own file untouched

    def test_podglad(self):
        self.assertIn("BraxChampionsTelebimTor.cs", (TOOLS / "tor_preview/tor_preview.csproj").read_text(encoding="utf-8"))
        self.assertIn("'@telebim'", (TOOLS / "tor_preview/do_blendera.py").read_text(encoding="utf-8"))
        self.assertNotIn("PODGLAD_LED", (TOOLS / "tor_preview/TorMain.cs").read_text(encoding="utf-8"))



class MiejsceIBrama(unittest.TestCase):
    """13:54 "A ten telebim dobrze stoi? Tak żeby z trybu było widać? I z góry ... z poddasza?", "Czy on powinien pod skosem
    bardziej stać?"; 13:55 "No i ta brama start też premium bardziej, nie?" - telebim obrócony o 15 st. na wschód (między trybunę
    a taras VIP), oba ekrany 2 m wyżej (bramka nie zasłania ich z żadnego miejsca trybuny); bramka START/META z aluminiowej
    kratownicy z banerem."""

    def test_telebim_obrocony_i_wyzej(self):
        self.assertIn("TablicaNad = 5f, TablicaObrot = 15f;", TOR)
        self.assertIn("TopNad = 1.3f, TopObrot = 0f;", TOR)                                    # (14:26 the TOP board turned too)
        self.assertIn("var obrot = Quaternion.Euler(0f, TablicaObrot, 0f);", TOR)
        self.assertIn("b.Box(czern, P(0f, (yb + yt) * .5f, -.05f), new Vector3(TablicaW + .6f, TablicaH + .6f, .4f), obrot);", TOR)
        # the banner wraps the beam (0.5 m) instead of hanging 1.1 m under it: below the beam the truss is see-through
        self.assertIn("float bz0 = mz - half + a + .1f, bz1 = mz + half - a - .1f, by0 = yB0 - .05f, by1 = y1 + .05f;", TOR)

    def test_brama_kratownica(self):
        self.assertIn("static void BramaMety(BraxChampionsMeshBatch b, float my, float mz, float half)", TOR)
        self.assertIn("BramaMety(b, my, mz, half);", TOR)
        self.assertIn("const float a = .2f, rc = .025f, rb = .01f, Wys = 6f, Belka = .4f;", TOR)
        self.assertIn("foreach (var d in c) b.Tube(stal, p0 + d, p1 + d, rc, 8);", TOR)               # the four chords
        self.assertIn('SourceMaterial("tor_kladow_baner", "leather_white", .5f,', TOR)
        self.assertNotIn("b.BoxMinMax(czern, MetaX - .45f, MetaX + .45f, my - .4f, my + 6.2f,", TOR)   # the black box towers gone



if __name__ == "__main__":
    unittest.main()
