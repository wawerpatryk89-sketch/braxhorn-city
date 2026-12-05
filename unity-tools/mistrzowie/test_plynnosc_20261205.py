"""Owner 5.12: "Tak samo sprawdź płynność gry, bo na przykład miasto R1 się bardzo tnie w niektórych miejscach, musi być minimum
30 klatek".

Miasto Mistrzów measures its frame rate on the phone where it is played (BraxStartLog): every frame's time, per 3 s window the
average, the longest frame and the stutters (frames over 50 ms); a slow window (< 27 kl./s) or one with a stutter is written
at once ("7 KLATKI"), with the area streaming that went on; per place the game's totals - the worst places in ZGŁOŚ and before
PAUZA / KONIEC ("PŁYNNOŚĆ"). The entries written while playing do not fsync (a fsync is itself a stutter). The areas' scenes
arriving / leaving and the memory sweep are written beside them. The mesh colliders' data are cooked at build time, not on
the phone when an area comes in."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
LOG = (A / "Claude/BraxStartLog.cs").read_text(encoding="utf-8")
ZGL = (A / "Claude/BraxZgloszenie.cs").read_text(encoding="utf-8")
OBSZ = (A / "Mistrzowie/BraxChampionsObszary.cs").read_text(encoding="utf-8")
BUILD = (A / "Editor/Mistrzowie/BraxChampionsBuild.cs").read_text(encoding="utf-8")
UPD = (A / "Editor/Updates/BraxContentBuild.cs").read_text(encoding="utf-8")


class Pomiar(unittest.TestCase):
    def test_every_frame_counted_windows_of_three_seconds(self):
        up = LOG[LOG.index("void Update()"):LOG.index("public static string Najslabsze")]
        # counted before the 3 s gate (every frame), reset at each window
        self.assertLess(up.index("klN++; klT += dt;"), up.index("if (t < nastPuls) return;"))
        self.assertIn("nastPuls = t + 3f;", up)
        self.assertLess(up.index("klN = 0; klT = 0f; klMax = 0f; klPrzyc = 0; klObszar = false;"), up.index("if (!Ready() || wiersze.Count > 3000) return;"))
        self.assertIn("if (dt > Przyciecie) klPrzyc++;", up)
        self.assertEqual(float(re.search(r"MinKlatek = ([\d.]+)f", LOG).group(1)), 27.0)       # 30 kl./s less 10 %
        self.assertEqual(float(re.search(r"Przyciecie = ([\d.]+)f", LOG).group(1)), .05)       # a frame over 50 ms
        self.assertIn("if (BraxChampionsObszary.Laduje > 0 || BraxObszary.Laduje > 0) klObszar = true;", up)

    def test_slow_windows_written_at_once_without_fsync(self):
        up = LOG[LOG.index("void Update()"):LOG.index("public static string Najslabsze")]
        self.assertIn("slabo = fps < MinKlatek || przyc > 0;", up)
        self.assertIn("if (!slabo && miejsce == ostatnieMiejsce", up)
        self.assertIn('Etap((slabo ? "7 KLATKI · " : "6 gra · ")', up)
        self.assertIn('(Texture.desiredTextureMemory / 1048576UL) + ")", false);', up)          # no fsync while playing
        self.assertIn("f.Flush(naDysk);", LOG)
        self.assertIn("public static void Etap(string etap) => Etap(etap, true);", LOG)    # the start stages still fsync

    def test_worst_places_reported(self):
        self.assertIn('Etap("PŁYNNOŚĆ · najsłabsze miejsca: " + Najslabsze(6));', LOG)
        # the summary BEFORE the PAUZA / KONIEC line (the last line tells a crash from a closed game)
        p = LOG[LOG.index("void OnApplicationPause(bool pauza)"):]
        self.assertLess(p.index("Najslabsze(6)"), p.index('Etap(pauza ? "PAUZA (gra w tle)" : "WZNOWIENIE");'))
        q = LOG[LOG.index("void OnApplicationQuit()"):]
        self.assertLess(q.index("Najslabsze(6)"), q.index('Etap("KONIEC");'))
        self.assertIn('opis.AppendLine("najsłabsze miejsca tej gry: " + BraxStartLog.Najslabsze(8));', ZGL)
        self.assertIn("BraxStartLog.KlatkiTeraz", ZGL)

    def test_area_streaming_in_the_log(self):
        self.assertIn('BraxStartLog.Etap("8 obszar wczytany · " + o.scena', OBSZ)
        self.assertIn('BraxStartLog.Etap("8 obszar zwolniony · " + o.scena, false);', OBSZ)
        self.assertIn('BraxStartLog.Etap("8 sprzątanie pamięci po obszarach · "', OBSZ)

    def test_collision_cooked_at_build(self):
        body = BUILD[BUILD.index("static void BuildExplorationApk()"):]
        self.assertLess(body.index("PlayerSettings.bakeCollisionMeshes=true;"), body.index("BraxContentBuild.Baseline("))
        self.assertIn("PlayerSettings.bakeCollisionMeshes = true;", UPD)


if __name__ == "__main__":
    unittest.main()
