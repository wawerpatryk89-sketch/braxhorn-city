"""Owner 5.12: "gale, jak będą się odbywać na arenach, to w każdym telewizorze mają być oglądane i w kinie o odpowiednich
godzinach, mechanikę można stworzyć tak samo [jak] losowanie Lotto, ustawienie postaci przed telewizorem i w kinie tak, by
można było ładnie oglądać"; "bukmacherkę dokończ"; "zakłady bez zawodników - stworzyć system".
The BRAXHORN galas (Friday and Sunday 20:00, the same card and results on every phone), their broadcast on every TV that is on,
on the BET's screens and in the cinema's last hall, the watch mode, and the bookmaker at the BET's tills (singles and AKO,
the Polish taxes, payouts into the wallet)."""
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
GALA = (A / "Mistrzowie/BraxChampionsGala.cs").read_text(encoding="utf-8")
TR = (A / "Mistrzowie/BraxChampionsGalaTransmisja.cs").read_text(encoding="utf-8")
BUK = (A / "Mistrzowie/BraxChampionsBukmacher.cs").read_text(encoding="utf-8")
OGL = (A / "Mistrzowie/BraxChampionsOgladanie.cs").read_text(encoding="utf-8")
KINO = (A / "Mistrzowie/BraxChampionsKino.cs").read_text(encoding="utf-8")
TV = (A / "BraxhornWideo/BraxTelewizor.cs").read_text(encoding="utf-8")
WIE = (A / "Editor/Mistrzowie/BraxChampionsWiezowce.cs").read_text(encoding="utf-8")


def kurs(p, marza=.07):                    # BraxChampionsGala.Kurs re-done
    p = min(max(p, .005), .995)
    return max(1.05, round(1 / (p * (1 + marza)) * 20) / 20)


def wyplata(stawka, k):                    # BraxChampionsBukmacher.Wyplata re-done
    w = stawka * (1 - .12) * k
    if w > 2280:
        w *= 1 - .10
    return min(1000000, math.floor(w))


class Gala(unittest.TestCase):
    def test_schedule_not_on_the_lottery_days(self):
        self.assertIn("public static readonly DayOfWeek[] Dni = { DayOfWeek.Friday, DayOfWeek.Sunday };", GALA)
        self.assertIn("public const int Godzina = 20, Walk = 5;", GALA)
        lototo = (A / "Mistrzowie/BraxChampionsLototo.cs").read_text(encoding="utf-8")
        self.assertIn("dni = new[] { DayOfWeek.Wednesday, DayOfWeek.Saturday }", lototo)

    def test_same_on_every_phone(self):
        self.assertIn("var los = new System.Random(id * 7919 + 17);", GALA)
        self.assertIn("w.wynik = Symuluj(w, new System.Random(id * 104729 + i * 31 + 5));", GALA)
        self.assertNotIn("UnityEngine.Random", GALA)
        self.assertNotIn("Random.value", GALA)

    def test_odds_have_the_bookmakers_margin(self):
        self.assertIn("public const float Marza = .07f;", GALA)
        for pa in (.2, .35, .5, .65, .8):
            a, b = kurs(pa), kurs(1 - pa)
            self.assertGreater(1 / a + 1 / b, 1.0)          # an overround, as every real book
            self.assertLess(1 / a + 1 / b, 1.12)
        self.assertIn("return Mathf.Max(1.05f, Mathf.Round(k * 20f) / 20f);", GALA)

    def test_methods_and_rounds(self):
        self.assertIn('public static readonly string[] Metody = { "KO/TKO", "PODDANIE", "DECYZJA" };', GALA)
        self.assertIn("rundy = wieczoru ? 5 : 3", GALA)
        self.assertIn("public static float Prawdopodobienstwo(Walka w, int typ) => typ == 0 ? w.pA : typ == 1 ? 1f - w.pA : w.pMetoda[typ - 2];", GALA)


class Transmisja(unittest.TestCase):
    def test_every_tv_on_shows_it_and_the_films_wait(self):
        self.assertIn("public static Texture Transmisja;", TV)
        self.assertIn("if (wlaczony && BraxWideo.Transmisja)", TV)
        self.assertIn("foreach (var t in wszystkie) if (t) { t.Zwolnij(); t.Pokaz(); }", TV)
        self.assertIn("if (naAntenie) return;", TV)
        self.assertIn("BraxWideo.Transmisja = tex;", TR)
        self.assertIn("BraxWideo.Transmisja = null;", TR)

    def test_bet_screens_and_cinema(self):
        self.assertIn("public static void Ekrany(Renderer[] r)", TR)
        self.assertIn("void Start() { if (ekrany.Length > 0) BraxChampionsGalaTransmisja.Ekrany(ekrany); }", BUK)
        self.assertIn("public const int CenaGali = 45;", KINO)
        self.assertIn('bool naEkran = GalaNaAntenie && biletGala && BraxWideo.Transmisja && salaGra != hg;', KINO)
        self.assertIn('"KINO · USIĄDŹ I OGLĄDAJ"', KINO)

    def test_watch_mode_tv_and_cinema(self):
        self.assertIn("BraxWideo.Ogladaj = t => inst.Ogladaj(t);", OGL)
        self.assertIn("BraxChampionsStanowisko.Kadruj(kamera, t.Srodek, n, Vector3.up, szer * 1.35f, wys * 1.35f, out oko, out obrot);", OGL)
        self.assertIn('if (BraxWideo.Ogladaj != null) return "OGLĄDAJ TV"', TV)
        self.assertIn("oko = c + n * glab * .62f + Vector3.down * b.size.y * .18f;", KINO)        # a seat in the middle of the hall
        self.assertIn("IBraxStanowisko, IBraxStanowiskoBezKredytu", KINO)


class Bukmacher(unittest.TestCase):
    def test_polish_taxes_and_the_limit(self):
        self.assertIn("public const float PodatekStawki = .12f, PodatekWygranej = .10f; public const long ProgPodatku = 2280, MaxWygrana = 1000000;", BUK)
        self.assertEqual(wyplata(100, 2.0), 176)                  # 88 % plays
        self.assertEqual(wyplata(1000, 3.0), math.floor(1000 * .88 * 3 * .9))   # over 2 280 zł: 10 % tax
        self.assertEqual(wyplata(50000, 100.0), 1000000)

    def test_singles_and_ako_until_the_start(self):
        self.assertIn('"POJEDYNCZY · KURS "', BUK)
        self.assertIn('"AKO " + wybrane.Count + " TYPY · KURS "', BUK)
        self.assertIn("bool moze = wybrane.Count > 0 && now < karta.start && BraxPortfel.Stac(st);", BUK)
        self.assertIn("foreach (var (wa, ty) in k.typy) if (wa < 0 || wa >= BraxChampionsGala.Walk || !BraxChampionsGala.Trafiony(karta.walki[wa], ty)) return false;", BUK)

    def test_paid_from_and_into_the_wallet(self):
        self.assertIn('if (!BraxPortfel.Zaplac(st, "BRAXHORN BET · kupon "', BUK)
        self.assertIn('if (suma > 0) BraxPortfel.Wplac(suma, "BRAXHORN BET · wygrane kupony (" + wygrane + ")");', BUK)

    def test_at_the_bet_tills(self):
        self.assertIn("var bukmacher=buk.gameObject.AddComponent<BraxChampionsBukmacher>();bukmacher.kasy=kasy.ToArray();bukmacher.ekrany=betEkrany.ToArray();", WIE)
        self.assertIn("k.position=new Vector3(split-2.65f,y0,2.5f+i*2.6f);", WIE)

    def test_own_guids(self):
        seen = {}
        for f in ("BraxChampionsGala", "BraxChampionsGalaTransmisja", "BraxChampionsBukmacher", "BraxChampionsOgladanie"):
            g = re.search(r"guid: ([0-9a-f]{32})", (A / "Mistrzowie" / (f + ".cs.meta")).read_text(encoding="utf-8")).group(1)
            self.assertNotIn(g, seen); seen[g] = f
        for meta in A.rglob("*.meta"):
            if meta.stem.replace(".cs", "") in seen.values():
                continue
            t = meta.read_text(encoding="utf-8", errors="ignore")
            for g in seen:
                self.assertNotIn("guid: " + g, t, str(meta))


if __name__ == "__main__":
    unittest.main()
