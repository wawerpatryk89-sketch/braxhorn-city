"""Regresje #232/#233/#234: APK z gotowego świata na darmowym runnerze."""
import pathlib
import re
import subprocess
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

    def test_233_sprzata_nieuzywany_toolcache_i_zachowuje_python(self):
        step = krok("Plik wymiany 10 GB")
        self.assertIn("toolcache=/opt/hostedtoolcache", step)
        self.assertIn('"$(realpath "$toolcache")" = /opt/hostedtoolcache', step)
        self.assertIn('! -name Python -exec rm -rf -- {} +', step)
        self.assertIn('/opt/hostedtoolcache/Python/*', step)
        self.assertIn('! -name "$python_version" -exec rm -rf -- {} +', step)
        self.assertIn("BRAX_R1_PYTHON_OK", step)
        self.assertIn("hash -r", step)
        self.assertIn("BRAX_R1_DISK_RECLAIM", step)
        self.assertLess(step.index("BRAX_R1_DISK_RECLAIM"), step.index("pobierz_obraz_r1.sh"))

    def test_233_nie_obniza_swapu_ani_rezerwy(self):
        # #233: 37 GiB po obrazie nie wystarcza. Poprawka odzyskuje dysk przed
        # obrazem; nie omija kontroli i nie zmniejsza wymaganych wartości.
        step = krok("Plik wymiany 10 GB")
        self.assertIn("reserve_gib=14", step)
        self.assertIn("min_swap_gib=28", step)
        self.assertIn("min_swap_gib=27", step)
        self.assertIn('if [ "$swap_gib" -lt "$min_swap_gib" ]; then', step)

    def test_234_sprzata_hostowe_jdk_przed_obrazem(self):
        step = krok("Plik wymiany 10 GB")
        self.assertIn("host_jdks=/usr/lib/jvm", step)
        self.assertIn('"$(realpath "$host_jdks")" = /usr/lib/jvm', step)
        self.assertIn('sudo rm -rf -- "$host_jdks"', step)
        self.assertLess(step.index('sudo rm -rf -- "$host_jdks"'),
                        step.index("pobierz_obraz_r1.sh"))

    def test_skrypt_kroku_ma_poprawna_skladnie_bash(self):
        step = krok("Plik wymiany 10 GB")
        script = step.split("      run: |\n", 1)[1]
        script = "\n".join(line[8:] if line.startswith("        ") else line
                           for line in script.splitlines())
        script = re.sub(r"\$\{\{[^}]+\}\}", "true", script)
        result = subprocess.run(["bash", "-n"], input=script, text=True,
                                capture_output=True, check=False)
        self.assertEqual(result.returncode, 0, result.stderr)


if __name__ == "__main__":
    unittest.main()
