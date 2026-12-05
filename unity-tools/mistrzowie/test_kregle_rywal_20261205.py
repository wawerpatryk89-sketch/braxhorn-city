"""Owner 5.12: "kręgle zrób fajną rozgrywkę", "mechanikę lepszą i zasady jasne". The E1 bowling as the bowling games: a rival
on the same lane (the computer, three levels) bowling his frame after each of the player's, the higher total wins (or SAM);
ZASADY on the screen; DOUBLE / TURKEY; the hook's curve drawn on the lane; the real ten-pin scoring unchanged."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
K = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsKregle.cs").read_text(encoding="utf-8")


class Rywal(unittest.TestCase):
    def test_frames_alternate_on_a_full_rack(self):
        body = K[K.index("void Licz()"):K.index("void Maszyna(")]
        self.assertIn("Pozycja(g.rzuty, g.n, out int ramkaPrzed, out _, out _, out _);", body)
        self.assertIn("bool zmiana = zRywalem && (koniec || ramka > ramkaPrzed) && !KoniecGry(inny == Rywal ? gryRywala[tor] : gry[tor]);", body)
        self.assertIn("if (zmiana) nowyKomplet = true;", body)
        self.assertLess(body.index("if (zmiana) nowyKomplet = true;"), body.index("pelny = nowyKomplet;"))
        self.assertIn("if (zmiana) ZmienRzucajacego(inny);", body)

    def test_the_game_ends_when_both_have_bowled_and_names_the_winner(self):
        self.assertIn("bool Koniec(int lane) => gry != null && lane >= 0 && lane < gry.Length && KoniecGry(gry[lane]) &&", K)
        self.assertIn('"WYGRAŁEŚ " + ty + " : " + on + "!"', K)

    def test_his_ball(self):
        body = K[K.index("void RzutRywala()"):K.index("// ---------------- punktacja")]
        self.assertIn("hak = pelnyStojak && poziom > 0 ? 2 : 0;", body)                 # a hook into the pocket on a full rack
        self.assertIn(": sx / ile;", body)                                               # the middle of the pins left on a spare
        self.assertIn("var celPkt = new Vector3(cx - zjazd, f.y, f.z + glowa);", body)   # aimed where the hook takes it from
        self.assertIn("BladKata[poziom]", body)
        self.assertIn("Rzut(kier, Mathf.Clamp(v, predkoscMin, predkoscMax));", body)
        self.assertIn("else if (Time.time - aiOd > 1.4f) { aiOd = -1f; RzutRywala(); }", K)

    def test_the_players_aim_kept_while_he_bowls(self):
        self.assertIn("if (kto == Rywal) { hakGracza = hak; startXGracza = startX; kierGracza = kier; }", K)
        self.assertIn("else { hak = hakGracza; startX = startXGracza; kier = kierGracza; }", K)

    def test_rules_levels_and_strike_runs(self):
        self.assertIn('"KRĘGLE · ZASADY (10 KRĘGLI)"', K)
        self.assertIn('public static readonly string[] Poziomy = { "ŁATWY", "ŚREDNI", "MISTRZ" };', K)
        self.assertIn('(s == 2 ? "DOUBLE!" : s == 3 ? "TURKEY!"', K)

    def test_hook_curve_matches_the_physics(self):
        # FixedUpdate pulls sideways by hak * hakSila from 60 % of the lane; the preview draws x = a t^2 / 2 over the back 40 %
        self.assertIn("if (hakRzutu != 0f && u > glowa * .6f && u < glowa) kula.AddForce(Vector3.right * hakRzutu, ForceMode.Acceleration);", K)
        self.assertIn("var pt = a0 + kier * (Mathf.Max(0f, u0) + du) + Vector3.right * (.5f * aH * tt * tt);", K)


if __name__ == "__main__":
    unittest.main()
