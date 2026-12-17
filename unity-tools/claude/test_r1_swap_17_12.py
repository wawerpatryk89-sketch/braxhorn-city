"""Regresja #232: budowa APK z gotowego świata i 41 GiB wolnego dysku."""
import pathlib
import unittest


ROOT = pathlib.Path(__file__).resolve().parents[2]
WORKFLOW = (ROOT / ".github/workflows/claude-region-build.yml").read_text(encoding="utf-8")
APK = WORKFLOW[WORKFLOW.index("\n  android-apk:"):WORKFLOW.index("\n  scene-only-unity6:")]


def krok(nazwa):
    start = APK.index("    - name: " + nazwa)
    end = APK.find("\n    - name: ", start + 10)
    return APK[start:end if end > 0 else len(APK)]


class SwapGotowegoSwiata(unittest.TestCase):
    def test_runner_z_232_zachowuje_rezerwe_i_ma_wymagany_swap(self):
        step = krok("Plik wymiany 10 GB")
        self.assertIn("host_swap_gib=", step)
        self.assertIn("min_swap_gib=28", step)
        self.assertIn('if [ "$host_swap_gib" -ge 2 ]; then min_swap_gib=27; fi', step)
        self.assertIn('if [ "$swap_gib" -lt "$min_swap_gib" ]; then', step)
        self.assertIn("reserve_gib=14", step)

        available, reserve, host_swap, minimum = 41, 14, 2, 27
        temporary_swap = available - reserve
        self.assertEqual(temporary_swap, 27)
        self.assertGreaterEqual(temporary_swap, minimum)
        self.assertGreaterEqual(temporary_swap + host_swap, 28)

    def test_bez_swapu_runnera_nie_obniza_minimum(self):
        for host_swap in (0, 1):
            minimum = 27 if host_swap >= 2 else 28
            with self.subTest(host_swap=host_swap):
                self.assertLess(41 - 14, minimum)

    def test_zimny_start_zachowuje_dotychczasowe_minimum(self):
        available, reserve, minimum = 41, 9, 28
        self.assertGreaterEqual(available - reserve, minimum)
        self.assertIn("reserve_gib=9", krok("Plik wymiany 10 GB"))


if __name__ == "__main__":
    unittest.main()
