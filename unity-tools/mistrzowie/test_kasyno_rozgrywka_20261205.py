"""THE CASINOS' REAL GAME AND ITS SOUNDS (owner 5.12: "automaty i Lotto mógłbyś zrobić jeszcze prawdziwą rozgrywkę i kasyno",
"Dźwięki tak samo automaty karty Lotto wszystko").

  - the video slot: FREE SPINS (a STAR on each of the three middle reels: ten spins at the stake, no stake taken, nothing to
    the linked jackpot), RYZYKO (double or nothing on a card's colour, a fair 50 %, up to five times, only on the stool, the
    stake back when the player stands up), AUTO 10, the meter counting the win up, the winning lines drawn;
  - the kolektura's scratch cards (BraxChampionsZdrapka): bought from the wallet, the outcome by the card's own table (the
    return of the real ones, 50-65 %), the nine amounts laid to show it (a losing card never has three equal ones);
  - the sounds of every game, made by the game itself (BraxChampionsKasynoDzwieki), 3D and silent beyond their reach.
The pay arithmetic is recomputed here from the C# tables, so a changed table that gives money away fails."""
import random
import re
import unittest
from collections import Counter
from pathlib import Path

import test_automaty_20261116 as AUT

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
M = A / "Mistrzowie"
TOOLS = ROOT / "unity-tools/mistrzowie"


def czytaj(n):
    return (M / n).read_text(encoding="utf-8")


GAME = czytaj("BraxChampionsAutomaty.cs")
DZW = czytaj("BraxChampionsKasynoDzwieki.cs")
ZDR = czytaj("BraxChampionsZdrapka.cs")
KUP = czytaj("BraxChampionsLototoKupon.cs")
LOT = czytaj("BraxChampionsLototo.cs")
STUB = (TOOLS / "wiezowce_preview/KasynoGraStubs.cs").read_text(encoding="utf-8")


def rodzaje():
    wz = re.compile(r'nazwa = "([^"]+)", cena = (\d+).*?wygrane = new\[\] \{([^}]*)\}, co = new\[\] \{([^}]*)\},\s*mylace = new\[\] \{([^}]*)\}', re.S)
    return [(n, int(c), AUT.ints(w), AUT.ints(co), AUT.ints(ml)) for n, c, w, co, ml in wz.findall(ZDR)]


def pola(mylace, wygrana, rnd):
    """BraxChampionsZdrapka.Pola, line for line."""
    o, ile, miejsca = [0] * 9, Counter(), list(range(9))
    if wygrana > 0:
        for _ in range(3):
            j = rnd.randrange(len(miejsca)); o[miejsca[j]] = wygrana; miejsca.pop(j)
    for m in miejsca:
        proby = 0
        while True:
            v = mylace[rnd.randrange(len(mylace))]; proby += 1
            if not ((v == wygrana or ile[v] >= 2) and proby < 200):
                break
        o[m] = v; ile[v] += 1
    return o


class DarmoweSpiny(unittest.TestCase):
    def test_three_stars_one_spin_in_three_hundred_and_the_return_stays_a_casinos(self):
        reels = [AUT.SCREEN[i] for i in (0, 1, 2, 1, 0)]
        # a STAR anywhere in the window of reels 2, 3 and 4 (the stop, the one above, the one below)
        p = 1.0
        for r in reels[1:4]:
            p *= sum(1 for s in range(20) if AUT.STAR in (r[(s + 1) % 20], r[s], r[(s - 1) % 20])) / 20
        self.assertTrue(1 / 400 < p < 1 / 200, 1 / p)
        darmowe = int(re.search(r"public const int Darmowe = (\d+)", GAME).group(1))
        freq = [Counter(r) for r in reels]
        e = 0
        import itertools
        for combo in itertools.product(range(AUT.KINDS), repeat=5):
            w = 1
            for r, s in enumerate(combo):
                w *= freq[r][s]
                if not w:
                    break
            if w:
                e += w * AUT.line(combo)
        base = e / 20 ** 5
        spins = darmowe / (1 - darmowe * p)                     # the free spins of one trigger, the retriggers counted
        total = base * (1 + p * spins)
        self.assertTrue(base < total < .985, (base, total))     # 94 % -> about 97 %: a real video slot, never over 100 %
        self.assertIn("bonus = Gwiazda(okno, 1) && Gwiazda(okno, 2) && Gwiazda(okno, 3);", GAME)
        self.assertIn("static bool Gwiazda(int[,] okno, int r) { for (int w = 0; w < 3; w++) if (okno[r, w] == 2) return true; return false; }", GAME)

    def test_a_free_spin_takes_no_stake_and_feeds_no_jackpot(self):
        self.assertIn("if (!darmowy && !BraxChampionsKasyno.Wydaj(st))", GAME)
        self.assertIn("if (m.gra != G.Kolo && !darmowy) BraxChampionsKasyno.Dorzuc(st);", GAME)
        self.assertIn("if (s.darmowe > 0) { s.darmowe--; Graj(i, s.st, true); }", GAME)
        self.assertIn("s.darmowe += Darmowe; s.darmoweRazem += Darmowe;", GAME)
        self.assertIn("if (s.wDarmowych) s.darmoweWygrana += wygrana;", GAME)


class RyzykoIAuto(unittest.TestCase):
    def test_a_fair_double_or_nothing(self):
        self.assertIn('Kolory = { "KIER", "KARO", "TREFL", "PIK" }', GAME)             # the first two red
        self.assertIn("int karta = los.Next(4); bool trafil = (karta < 2) == czerwona;", GAME)
        self.assertIn("if (s.ryzyko <= 0 || !BraxChampionsKasyno.Wydaj(s.ryzyko)) { s.ryzyko = 0; return; }", GAME)
        self.assertIn("BraxChampionsKasyno.Wplac(s.ryzyko); s.wygrana = s.ryzyko;", GAME)    # won: twice back
        self.assertIn("if (s.ryzykoKrok >= RyzykoMaks || s.ryzyko * 2L > RyzykoLimit) s.ryzyko = 0;", GAME)
        self.assertRegex(GAME, r"RyzykoMaks = 5, RyzykoLimit = 100000;")

    def test_only_on_the_stool_and_the_stake_back_on_standing_up(self):
        self.assertIn("if (!jackpot && !s.wDarmowych && s.auto == 0 && s.darmowe == 0 && BraxChampionsStanowisko.Gra(this, Array.IndexOf(maszyny, m))) s.ryzyko = wygrana;", GAME)
        self.assertIn("if (s.ryzykoGra) { s.ryzykoGra = false; BraxChampionsKasyno.Wplac(s.ryzyko); }", GAME)
        self.assertIn("if (s.kreci || s.koloKreci || s.ryzykoGra) return true;", GAME)

    def test_auto_stops_on_a_big_win_and_a_short_credit(self):
        self.assertIn('s.auto > 0 ? "STOP AUTO · " + s.auto : "AUTO 10"', GAME)
        self.assertIn("if (duza) s.auto = 0;", GAME)
        self.assertIn('else if (BraxChampionsKasyno.Kredyt < s.st) { s.auto = 0; BraxChampionsGry.Pokaz("AUTO · BRAK KREDYTU", 1.6f); }', GAME)

    def test_the_meter_counts_up_and_the_lines_show(self):
        self.assertIn("PaintLicznik(s.px, m.ekran, BraxChampionsKasyno.Kredyt - (s.wygrana - liczona), liczona, -1);", GAME)
        self.assertIn("if (s.licz < s.wygrana && !s.kreci) Rollup(m, s);", GAME)
        self.assertIn("int mnoznik = Z.Ekran(okno, out s.linie, out jackpot);", GAME)
        self.assertIn("U.Linia(pop, g2, KoloryLinii[li]", GAME)
        self.assertEqual(len(re.findall(r"new Color\(", re.search(r"KoloryLinii = \{(.*?)\};", GAME).group(1))),
                         len(re.findall(r"new\[\]\{", re.search(r"Linie = \{(.*?)\};", AUT.RULES).group(1))))   # a colour a line


class Zdrapki(unittest.TestCase):
    def test_three_cards_with_the_return_of_real_ones(self):
        r = rodzaje()
        self.assertEqual([x[0] for x in r], ["SZCZĘŚLIWA 7", "ZŁOTY SKARB", "BRAX MILIONER"])
        for nazwa, cena, wygrane, co, mylace in r:
            self.assertEqual(len(wygrane), len(co), nazwa)
            szansa = sum(1 / c for c in co)
            rtp = sum(w / c for w, c in zip(wygrane, co)) / cena
            self.assertTrue(.50 < rtp < .65, (nazwa, rtp))                 # the real scratch cards: 50-65 % back
            self.assertTrue(2.5 < 1 / szansa < 4.5, (nazwa, 1 / szansa))    # about one card in three wins
            self.assertEqual(wygrane, sorted(wygrane), nazwa)
            self.assertEqual(wygrane[0], cena, nazwa)                       # the smallest prize: the stake back
            self.assertTrue(set(wygrane) <= set(mylace), nazwa)             # every prize can also show on a losing field
        self.assertIn("for (int k = r.wygrane.Length - 1; k >= 0; k--) { p += 1.0 / r.co[k]; if (u < p) return r.wygrane[k]; }", ZDR)

    def test_the_nine_amounts_show_the_outcome(self):
        self.assertIn("while ((v == wygrana || (ile.TryGetValue(v, out int c) && c >= 2)) && proby < 200);", ZDR)
        rnd = random.Random(5)
        for nazwa, cena, wygrane, co, mylace in rodzaje():
            for wygrana in [0] + wygrane:
                for _ in range(400):
                    o = pola(mylace, wygrana, rnd); c = Counter(o)
                    if wygrana == 0:
                        self.assertTrue(max(c.values()) <= 2, (nazwa, o))
                    else:
                        self.assertEqual(c[wygrana], 3, (nazwa, o))
                        self.assertTrue(all(n <= 2 for v, n in c.items() if v != wygrana), (nazwa, o))

    def test_paid_from_the_wallet_scratched_with_a_finger(self):
        self.assertIn('if (!BraxPortfel.Zaplac(r.cena, "zdrapka · " + r.nazwa))', ZDR)
        self.assertIn('BraxPortfel.Wplac(wygrana, "zdrapka · " + r.nazwa + " · wygrana");', ZDR)
        self.assertIn("if (rodzaj >= 0 && !wynikPokazany) Odkryj();", ZDR)        # closed early: the card's prize is paid
        self.assertIn("if (zdrapane > TexW * TexH * .82f) Odkryj();", ZDR)
        self.assertIn('"ODKRYJ WSZYSTKO"', ZDR)
        self.assertIn("if (Event.current.isMouse) Event.current.Use();", ZDR)

    def test_sold_at_the_kolektura(self):
        self.assertIn('"ZDRAPKI"', KUP)
        self.assertIn("if (zdrapki) { zdrapki = false; BraxChampionsZdrapka.Otworz(); }", KUP)   # the next frame: the tap is not the card's
        self.assertIn("if (BraxChampionsLototoKupon.Otwarty || BraxChampionsZdrapka.Otwarta) return \"\";", LOT)
        self.assertIn("if (BraxChampionsLototoKupon.Otwarty || BraxChampionsZdrapka.Otwarta) return true;", LOT)


class Dzwieki(unittest.TestCase):
    def enum(self, tekst, nazwa):
        return re.search(r"public enum %s \{([^}]*)\}" % nazwa, tekst).group(1).replace(" ", "").split(",")

    def test_every_sound_is_made(self):
        for e in self.enum(DZW, "D"):
            self.assertIn("case D.%s:" % e, DZW)
        for e in self.enum(DZW, "P"):
            self.assertIn("case P.%s:" % e, DZW)
        # the previews' and automaty_sim's stand-in knows the same sounds
        self.assertEqual(self.enum(DZW, "D"), self.enum(STUB, "D"))
        self.assertEqual(self.enum(DZW, "P"), self.enum(STUB, "P"))
        for p in ("automaty_sim/automaty_sim.csproj", "casino_preview/casino_preview.csproj", "wiezowce_preview/wiezowce_preview.csproj"):
            self.assertIn("KasynoGraStubs.cs", (TOOLS / p).read_text(encoding="utf-8"), p)

    def test_every_game_sounds(self):
        uzycie = {
            "BraxChampionsAutomaty.cs": ("Dz.D.Dzwignia", "Dz.D.Przycisk", "Dz.P.BebnyMech", "Dz.P.BebnyEkran", "Dz.D.StopMech", "Dz.D.StopEkran",
                                         "Dz.D.Wygrana", "Dz.D.WygranaDuza", "Dz.D.Licz", "Dz.D.Bonus", "Dz.D.Ryzyko", "Dz.D.Przegrana", "Dz.D.Klapka", "Dz.D.Odkryj"),
            "BraxChampionsBlackjack.cs": ("D.Karta", "D.Odkryj", "D.Zetony"),
            "BraxChampionsBakarat.cs": ("D.Karta", "D.Zetony"),
            "BraxChampionsHoldem.cs": ("D.Karta", "D.Zetony"),
            "BraxChampionsRuletka.cs": ("P.Kulka", "D.KulkaStuk", "D.Zetony"),
            "BraxChampionsSicBo.cs": ("D.Kosci", "D.Zetony"),
            "BraxChampionsKoloFortuny.cs": ("D.Klapka", "D.Zetony"),
            "BraxChampionsLototo.cs": ("P.Mieszanie", "D.KulaLototo"),
            "BraxChampionsZdrapka.cs": ("P.Zdrapka", "D.Wygrana", "D.WygranaDuza"),
        }
        for plik, dzwieki in uzycie.items():
            t = czytaj(plik)
            for d in dzwieki:
                self.assertIn(d, t, (plik, d))

    def test_loops_stop_with_their_game(self):
        self.assertIn("Dz.Petla(m.korpus, m.ekran ? Dz.P.BebnyEkran : Dz.P.BebnyMech, false);", GAME)
        self.assertIn("BraxChampionsKasynoDzwieki.Petla(t.kulka, BraxChampionsKasynoDzwieki.P.Kulka, false);", czytaj("BraxChampionsRuletka.cs"))
        self.assertIn("if (beben) BraxChampionsKasynoDzwieki.Petla(beben, BraxChampionsKasynoDzwieki.P.Mieszanie, false);", LOT)
        self.assertEqual(ZDR.count("BraxChampionsKasynoDzwieki.Petla(transform, BraxChampionsKasynoDzwieki.P.Zdrapka, false);"), 2)

    def test_3d_and_silent_beyond_its_reach(self):
        self.assertIn("s.rolloffMode = AudioRolloffMode.Custom;", DZW)
        self.assertIn("s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Krzywa());", DZW)
        # 7.12 (owner "w kasynie nie ma dźwięków żadnych"): the ear is the scene's AudioListener, the sounds are full to
        # Pelna (3 m, not 1.2 m: from the walking camera they were a few hundredths of full volume)
        self.assertIn("float odl2 = (ucho.position - pos).sqrMagnitude; if (odl2 > Zasieg * Zasieg) return;", DZW)
        zasieg = float(re.search(r"public const float Zasieg = ([\d.]+)f", DZW).group(1))
        pelna = float(re.search(r"\bPelna = ([\d.]+)f", DZW).group(1))
        self.assertIn("static float Glosnosc(float x) { float d = Mathf.Max(x * Zasieg, Pelna); return Mathf.Min(1f, Pelna / d) * (1f - x * x); }", DZW)
        g = lambda x: min(1.0, pelna / max(x * zasieg, pelna)) * (1 - x * x)
        v = [g(i / 100) for i in range(101)]
        self.assertEqual(v[-1], 0.0)
        self.assertTrue(all(a >= b for a, b in zip(v, v[1:])))
        self.assertIn("string nazwa = NazwyPetli[(int)p];", DZW)                  # no new string every frame
        self.assertIn("UnityEngine.Object.Destroy(g, c.length / Mathf.Max(.5f, ton) + .1f);", DZW)

    def test_new_scripts_have_their_own_guids(self):
        meta = {}
        for f in A.rglob("*.meta"):
            m = re.search(r"guid: ([0-9a-f]{32})", f.read_text(encoding="utf-8", errors="ignore"))
            if m:
                meta.setdefault(m.group(1), []).append(f.name)
        for n in ("BraxChampionsKasynoDzwieki.cs", "BraxChampionsZdrapka.cs"):
            t = (M / (n + ".meta")).read_text(encoding="utf-8")
            g = re.search(r"guid: ([0-9a-f]{32})", t).group(1)
            self.assertEqual(meta[g], [n + ".meta"])


if __name__ == "__main__":
    unittest.main()
