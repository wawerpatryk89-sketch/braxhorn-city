"""OBÓZ — trener z charakterem, sędzia sparingu, Nyxa na polecenia (właściciel 2.12.2026, 04:14–04:48). Testy statyczne.

Pilnują zachowania: trener woła zawodników i wysyła Nyxę na stanowisko polecenia, zawodnicy odpowiadają z ruchem ust,
trener sędziuje każdą walkę (start, podpowiedzi, werdykt) z miejsca poza linią ciosów, Nyxa biegnie ruchem z Areny
i nie przechodzi przez przeszkody (obejście albo pojawienie się poza kadrem), przy workach bije w powietrze z dala od worka.
"""
import re
import unittest
from pathlib import Path

R = Path(__file__).resolve().parents[3]
U = R / "unity-city/Assets"


class TrenerSedzia(unittest.TestCase):
    def setUp(self):
        self.t = (U / "Oboz/BraxObozTrener.cs").read_text("utf-8") + (U / "Oboz/BraxObozKwestie.cs").read_text("utf-8")
        self.n = (U / "Oboz/BraxObozNyxa.cs").read_text("utf-8")
        self.w = (U / "Oboz/BraxObozWalka.cs").read_text("utf-8")
        self.b = (U / "Editor/Oboz/BraxObozTrenerBudowa.cs").read_text("utf-8")

    def test_sedzia_na_kazdej_walce(self):
        self.assertIn("public static event System.Action<BraxObozMiejsceWalki, Rodzaj> Startuje;", self.w)
        self.assertIn("Startuje?.Invoke(m, r);", self.w)
        self.assertIn("BraxObozWalka.Startuje += WalkaStart;", self.t)
        self.assertIn("BraxObozWalka.Startuje -= WalkaStart;", self.t)
        for s in ("SĘDZIA: ", "BOKS!", "WYGRYWA BRAX!", "WYGRYWA NYXA!", "REMIS!", "Obroc(walka.SrodekPary, dt);"):
            self.assertIn(s, self.t)
        # Sędzia pozostaje za linią walki i poza głównym zasięgiem ciosów; pozycja ograniczona do wnętrza ringu.
        self.assertIn("float z = Mathf.Max(.65f*K,Mathf.Min(2.45f*K,Mathf.Min(m.polowa,m.obszar.y)-.45f*K));", self.t)
        self.assertIn("walka.DystansSedziego(transform.position)<1.55f*K",self.t)
        self.assertIn("m.transform.position + m.transform.forward * z", self.t)
        # Zachowaj dźwięk sędziego bez drugiej warstwy napisów nad walką.
        self.assertNotIn("BraxGui.Napis", self.t.split("void OnGUI()", 1)[1])
        self.assertIn('BraxObozGlosy.Mow("TRENER", ostatniaKwestia, glosTrenera)', self.t)

    def test_charakter_i_zbiorka(self):
        for s in ("BRAX, NYXA — DO MNIE! JUŻ!", "ZBIÓRKA! BRAX, NYXA, BIEGIEM DO MNIE!", "NIE ZWALNIAJ, BRAX!", "SŁUCHAJ, CO WOŁAM!",
                  "TAK! CZYSTO!", "string Los(params string[] warianty)"):
            self.assertIn(s, self.t)
        # właściciel 04:56: „teksty … nie za mało” — każda sytuacja ma kilka wariantów
        import re
        k = (U / "Oboz/BraxObozKwestie.cs").read_text("utf-8")
        tablice = re.findall(r"public static readonly string\[\] (\w+) = \{([^}]*)\};", k)
        self.assertGreaterEqual(len(tablice), 25)
        for nazwa, tresc in tablice:
            self.assertGreaterEqual(tresc.count('"') // 2, 3, nazwa + ": za mało wariantów")
        self.assertGreaterEqual(sum(t.count('"') // 2 for _, t in tablice), 110)
        self.assertIn("if (twarz) twarz.Mow(", self.t)                         # trener rusza ustami, gdy mówi

    def test_zawodnicy_odpowiadaja_z_ruchem_ust(self):
        self.assertIn('twarzBraxa = BraxObozTwarzRuch.Znajdz("BRAX"); twarzNyxy = BraxObozTwarzRuch.Znajdz("NYXA");', self.t)
        self.assertIn("if (k.twarz) k.twarz.Mow(nagranie > 0f ? nagranie : k.sekundy);", self.t)

    def test_glosy_nagrania_kwestii(self):
        g = (U / "Oboz/BraxObozGlosy.cs").read_text("utf-8")
        b = (U / "Editor/Oboz/BraxObozGlosyBudowa.cs").read_text("utf-8")
        a = (U / "Editor/Oboz/BraxObozActors.cs").read_text("utf-8")
        self.assertIn("public static float Mow(string kto, string tekst, AudioSource zrodlo)", g)
        self.assertIn('BraxObozGlosy.Mow("TRENER", ostatniaKwestia, glosTrenera)', self.t)
        self.assertIn("twarz.glos = glosTrenera", self.t)                    # usta trenera za głośnością nagrania
        self.assertIn('foreach (var kto in new[] { "TRENER", "BRAX", "NYXA" })', b)
        self.assertNotIn("throw ", b, "brak nagrań nie może zatrzymać buildu")
        self.assertIn("BraxObozGlosyBudowa.Podepnij(info.gameObject);", a)
        for p in ("Oboz/BraxObozGlosy.cs", "Editor/Oboz/BraxObozGlosyBudowa.cs", "Oboz/BraxObozKwestie.cs"):
            self.assertTrue((U / (p + ".meta")).is_file(), p)
        self.assertGreaterEqual(self.t.count("Odpowiedz("), 6)
        for s in ('"NYXA: "', '"BRAX: "'):
            self.assertIn(s, self.t)

    def test_nagrania_wszystkich_kwestii(self):
        """Każda kwestia z BraxObozKwestie ma nagranie (.ogg + .meta) w spisie postaci, bez doklejonego bełkotu (za długie)."""
        import json, struct, sys
        sys.path.insert(0, str(R / "unity-tools/oboz/glosy"))
        import nagraj as N
        G = U / "Oboz/Glosy"
        if not (G / "TRENER/spis.json").is_file():
            self.skipTest("nagrania jeszcze niewgrane")
        self.assertTrue((U / "Oboz/Glosy.meta").is_file())
        spisy = {}
        for kto in ("TRENER", "BRAX", "NYXA"):
            self.assertTrue((G / kto / "spis.json.meta").is_file(), kto)
            spisy[kto] = {p["tekst"]: p["plik"] for p in json.loads((G / kto / "spis.json").read_text("utf-8"))["pozycje"]}
        for kto, nazwa, tekst in N.kwestie():
            plik = spisy[kto].get(tekst)
            self.assertIsNotNone(plik, f"{kto} {nazwa}: {tekst}")
            o = G / plik
            self.assertTrue(o.is_file() and (G / (plik + ".meta")).is_file(), plik)
            b = o.read_bytes()
            self.assertEqual(b[:4], b"OggS", plik)
            # ostatnia strona Ogg: pozycja granulowa = liczba próbek; 24 kHz mono
            i = b.rfind(b"OggS")
            sekundy = struct.unpack("<q", b[i + 6:i + 14])[0] / 24000
            self.assertLess(sekundy, N.za_dlugo(tekst), f"{kto}: {tekst} trwa {sekundy:.1f} s")
            self.assertGreater(sekundy, .3, f"{kto}: {tekst}")

    def test_nyxa_biegnie_tam_gdzie_kaze_trener(self):
        self.assertIn("public bool Idz(Vector3 cel, Vector3 patrz, bool potemCien = false)", self.n)
        self.assertIn('Run = BraxObozCyklKroku.Run', self.n)
        self.assertIn("predkosc > (akcja==Run ? 2.1f : 2.5f) ? Run : Walk", self.n)
        self.assertIn("Physics.SphereCast(", self.n)                               # przeszkoda = obejście, nie przenikanie
        # znika (pojawia się na miejscu) tylko poza kadrem: zablokowana, za długo w drodze albo daleko od Braxa (2.12 noc)
        self.assertIn("if (!Widac() && (zablokowana > .4f || Time.time - drogaOd > 25f || dl > 7f * K && DalekoOdBraxa(ZnikaDalejNiz)))", self.n)
        self.assertIn("nyxa.Idz(punktNyxy, punktTarcz);", self.t)
        self.assertIn("nyxa.dom = ring;", self.t)
        self.assertIn("nyxa.Idz(cel, worek, true);", self.t)
        # przy workach: 1,9 m od worka, wolne miejsce (bez dotyku worka)
        self.assertIn("var p = w.position + kier * (1.9f * K);", self.t)
        self.assertIn("Physics.CheckCapsule(p + Vector3.up * (.45f * K)", self.t)
        self.assertIn("trener.nyxa = info.GetComponentsInChildren<BraxObozNyxa>(true)", self.b)
        self.assertIn("trener.punktNyxy = tarcze.punktNyxy;", self.b)
        # walka przejmuje Nyxę — bieg się kończy
        self.assertRegex(self.n, r"Przejeta = true; wDrodze = false; cien = false;")


if __name__ == "__main__":
    unittest.main()
