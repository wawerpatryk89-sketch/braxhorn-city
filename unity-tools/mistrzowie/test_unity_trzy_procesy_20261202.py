"""MIASTO MISTRZÓW - 2.12.2026, builds 71 and 72: the runner was lost mid-generation, the machine swapping (71 in the hotel
T03 at 07:32, 72 in the Explorer's grass at 13:03, "The runner has received a shutdown signal").

The memory log (BRAX_RES) of both says where the memory went:
  - the project's import alone left Unity at 8.7 GB before the first generated object (#72: 2.7 GB at 10:17:34, 8.6 GB at
    10:21:34 - the import's last minutes, glTFast's 1251 models; #70: 1.9 GB at 00:08:25, 8.7 GB at 00:12:25);
  - the generation then grew it to 11-14 GB resident with 23 GB of the swap used (#72 12:59: 5.3 GB of 28.3 GB swap free);
  - GC and UnloadUnusedAssets gave back nothing (e37bce5, "BRAX_RES zwolnij ... -> same").
Only the end of a process gives memory back. So the workflow now runs Unity three times in the same job:
  1. BraxChampionsBuild.TylkoImport - the import and the .glb check, then the process ends;
  2. -braxCzesc 1 - the city through the hotel T03, saved (where the build already reopened the scene from disk), ends;
  3. -braxCzesc 2 - a fresh process opens that scene and does the rest as before.
Every other caller (no -braxCzesc) builds in one process exactly as before. The far land's press under the villas' land and
the quad track (BraxChampionsHorizon.Docisk, a function - not in the saved scene) is set again in part 2, composed the same
way. The three steps together stop where the one step's 285 minutes did."""
import os
import re
import shutil
import subprocess
import tempfile
import time
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
WF = (ROOT / ".github/workflows/mistrzowie-apk.yml").read_text(encoding="utf-8")
BUILD = (ED / "BraxChampionsBuild.cs").read_text(encoding="utf-8")
WILLE = (ED / "BraxChampionsWilleDzialki.cs").read_text(encoding="utf-8")
TOR = (ED / "BraxChampionsTorKladow.cs").read_text(encoding="utf-8")
HORYZONT = (ED / "BraxChampionsHorizon.cs").read_text(encoding="utf-8")
ZASOBY = (ED / "BraxChampionsZasoby.cs").read_text(encoding="utf-8")
IMPORT = "Unity 6 - import projektu (osobny proces, jego pamięć oddana przed generowaniem)"
CZESC1 = "Unity 6 - Miasto Mistrzów, Brax i APK do zwiedzania"
CIENIE = "Unity 6 - część 2A"
TRAWA = "Unity 6 - część 2B"
CZESC2 = "Unity 6 - część 2 z 2 (osobny proces) - Brax, trawa, kompresja, obszary, zapis świata, APK"


def step(name):
    i = WF.index("name: " + name)
    j = WF.find("\n      - ", i + 1)
    return WF[i:j if j > 0 else len(WF)]


def run_block(name):
    """the shell of a workflow step's run: block"""
    s = step(name)
    body = s[s.index("        run: |\n") + len("        run: |\n"):]
    return "\n".join(l[10:] for l in body.splitlines() if l.startswith("          ") or not l.strip())


class Workflow(unittest.TestCase):
    def test_order(self):
        order = ["Termin kroku Unity i reguła etapów", IMPORT, "Zatrzymaj kontener po przerwanym imporcie",
                 "Czas Unity na część 1", CZESC1, "Czas Unity na część 2", CIENIE, "Sprawdź zapis fazy 2A", TRAWA, "Sprawdź zapis fazy 2B", CZESC2,
                 "Zatrzymaj kontener Unity po przerwanym kroku", "Etap 1 z 2 - świat zbudowany i zapisywany",
                 "Zapisz zbudowany świat", "Save Champions import memory"]
        pos = [WF.index("name: " + n) for n in order]
        self.assertEqual(pos, sorted(pos))
        self.assertEqual(WF.count("game-ci/unity-builder@4423ee75828dff56037d1d1cfdac6b68e3a6ba00"), 10)
        self.assertIn("Kontynuuj trawę od ostatniej partii w nowym procesie Unity", WF)
        self.assertIn("dokończ zapisaną część 1 w osobnym procesie", WF)

    def test_the_unity_steps_are_the_same_unity(self):
        steps = [step(IMPORT), step(CZESC1), step(CZESC2), step(CIENIE), step(TRAWA)]
        for stage, s in zip((IMPORT, CZESC1, CZESC2, CIENIE, TRAWA), steps):
            limit = "36g" if stage in (CIENIE, TRAWA, CZESC2) else "22g"
            for t in ("projectPath: unity-city", "unityVersion: ${{ steps.preflight.outputs.unity }}",
                      "customImage: ${{ steps.preflight.outputs.androidImage }}", "targetPlatform: Android",
                      f"dockerMemoryLimit: {limit}", "UNITY_LICENSE: ${{ secrets.UNITY_LICENSE }}",
                      "customParameters: -setDefaultPlatformTextureFormat astc"):     # every texture imported once, ASTC
                self.assertIn(t, s)
        metoda = re.compile(r"buildMethod: (.*)")
        self.assertEqual(metoda.search(steps[0]).group(1), "BraxChampionsBuild.TylkoImport")
        self.assertEqual(metoda.search(steps[1]).group(1), metoda.search(steps[2]).group(1))
        self.assertIn("'BraxChampionsBuild.BuildAndroidWithoutWalkChecks'", metoda.search(steps[2]).group(1))

    def test_parts(self):
        imp, c1, c2 = step(IMPORT), step(CZESC1), step(CZESC2)
        self.assertIn("customParameters: -setDefaultPlatformTextureFormat astc\n", imp)
        self.assertIn("customParameters: -setDefaultPlatformTextureFormat astc -braxCzesc 1\n", c1)
        self.assertIn("customParameters: -setDefaultPlatformTextureFormat astc -braxCzesc 2\n", c2)
        # the import is not fatal: without it part 1 imports as before
        self.assertIn("continue-on-error: true", imp)
        self.assertNotIn("continue-on-error", c1)
        self.assertNotIn("continue-on-error", c2)
        # part 2 only after part 1 of this commit (stage 2 and the scene check never write it)
        # 8.12.2026 (właściciel 02:25 "co to są za testy, że padają? Trzeba to naprawić"): ... and never when the saved world of this commit was restored
        warunek = "if: ${{ success() && steps.world_restore.outputs.restored != 'true' && hashFiles('unity-city/mistrzowie-czesc-1.json') != '' }}"
        for name, flag in [(CIENIE, "-braxCienie"), (TRAWA, "-braxTrawa")]:
            self.assertIn("-braxCzesc 2 " + flag, step(name))
            self.assertIn("steps.phases.outputs[", step(name))
            self.assertIn(warunek.split("steps.world_restore", 1)[1], step(name))
            self.assertNotIn("continue-on-error", step(name))
        self.assertIn(warunek, c2)
        self.assertIn(warunek, step("Czas Unity na część 2\n"))
        self.assertIn('public const string Czesc1Plik="mistrzowie-czesc-1.json";', BUILD)

    def test_limits(self):
        self.assertIn("timeout-minutes: ${{ fromJSON(steps.termin.outputs.min) }}", step(IMPORT))
        self.assertIn("timeout-minutes: ${{ fromJSON(steps.czas_1.outputs.min) }}", step(CZESC1))
        self.assertIn("timeout-minutes: ${{ fromJSON(steps.czas_2.outputs.min) }}", step(CZESC2))
        self.assertNotIn("timeout-minutes: 285", WF)
        self.assertIn("id: termin", step("Termin kroku Unity i reguła etapów"))
        self.assertIn("id: czas_1", step("Czas Unity na część 1"))
        self.assertIn("id: czas_2", step("Czas Unity na część 2"))

    def test_containers_stopped(self):
        self.assertIn("if: ${{ always() && steps.unity_import.outcome == 'failure' }}", step("Zatrzymaj kontener po przerwanym imporcie"))
        stop = step("Zatrzymaj kontener Unity po przerwanym kroku")
        self.assertIn("steps.unity_build.outcome != 'success'", stop)
        self.assertIn("(steps.unity_build_2.outcome != 'success' && steps.unity_build_2.outcome != 'skipped')", stop)
        for s in (step("Zatrzymaj kontener po przerwanym imporcie"), stop):
            self.assertIn("docker stop -t 45 $ids || docker kill $ids", s)

    def test_minutes_left_to_koniec(self):
        """the steps' shell, run: the termin, koniec = termin + 3 min, each Unity step's limit = what is left, at least 1"""
        tmp = Path(tempfile.mkdtemp())
        try:
            (tmp / "unity-city").mkdir()
            out = tmp / "out.txt"
            env = dict(os.environ, GITHUB_OUTPUT=str(out), RUNNER_TEMP=str(tmp), LIMIT_ZADANIA_MIN="355",
                       LIMIT_KROKU_MIN="285", ZAPISY_MIN="40", RESZTA_MIN="140", START_ZADANIA=str(int(time.time())))
            # This tests the deadline, never allocate a real swap file on the test host.
            (tmp / "df").write_text("#!/bin/sh\necho Avail\necho 21474836480\n")
            (tmp / "df").chmod(0o755)
            env["PATH"] = str(tmp) + os.pathsep + env["PATH"]
            (tmp / "unity-city/Assets").mkdir(); (tmp / "unity-city/ProjectSettings").mkdir()
            subprocess.run(["bash", "-euo", "pipefail", "-c", run_block("Termin kroku Unity i reguła etapów")], cwd=tmp, env=env, check=True,
                           capture_output=True)
            ci = dict(l.split("=", 1) for l in (tmp / "unity-city/mistrzowie-ci.txt").read_text().split())
            self.assertEqual(int(ci["koniec"]), int(ci["termin"]) + 180)
            self.assertEqual(ci["reszta_min"], "140")
            m0 = int(out.read_text().split("min=")[-1])
            self.assertIn(m0, (285, 286))                             # a fresh job: the old step's 285 min
            subprocess.run(["bash", "-euo", "pipefail", "-c", run_block("Czas Unity na część 1")], cwd=tmp, env=env, check=True,
                           capture_output=True)
            self.assertIn(int(out.read_text().split("min=")[-1]), (285, 286))
            # a job 60 min in: the job's own limit binds (start + 315 min), the step stops 3 min after it
            env["START_ZADANIA"] = str(int(time.time()) - 3600)
            subprocess.run(["bash", "-euo", "pipefail", "-c", run_block("Termin kroku Unity i reguła etapów")], cwd=tmp, env=env, check=True,
                           capture_output=True)
            self.assertIn(int(out.read_text().split("min=")[-1]), (258, 259))
            # past koniec: 1 minute (GitHub needs a positive limit), never 0 or negative
            (tmp / "unity-city/mistrzowie-ci.txt").write_text("termin=10\nreszta_min=140\nkoniec=190\n")
            subprocess.run(["bash", "-euo", "pipefail", "-c", run_block("Czas Unity na część 2")], cwd=tmp, env=env, check=True,
                           capture_output=True)
            self.assertEqual(out.read_text().split("min=")[-1].strip(), "1")
        finally:
            shutil.rmtree(tmp)

    def test_unity_reads_its_termin_past_the_new_line(self):
        # BraxChampionsEtapy.Wartosc reads key=value lines by key: the new koniec= line changes neither termin nor reszta_min
        etapy = (ED / "BraxChampionsEtapy.cs").read_text(encoding="utf-8")
        self.assertIn('if (l.StartsWith(klucz + "=")', etapy)

    @unittest.skipUnless(shutil.which("actionlint"), "actionlint not installed")
    def test_actionlint(self):
        r = subprocess.run(["actionlint", "-shellcheck=", "-pyflakes=", str(ROOT / ".github/workflows/mistrzowie-apk.yml")],
                           capture_output=True, text=True)
        self.assertEqual(r.returncode, 0, r.stdout + r.stderr)


class Unity(unittest.TestCase):
    def test_only_with_the_switch_and_only_the_apk(self):
        self.assertIn("int czesc=apk&&!validationOnly?Czesc():0;", BUILD)
        c = BUILD[BUILD.index("static int Czesc()"):BUILD.index("static void ZapiszCzesc1")]
        self.assertIn('if(a[i]=="-braxCzesc"&&int.TryParse(a[i+1],out int n)&&(n==1||n==2))return n;', c)
        self.assertIn("return 0;", c)

    def test_import_process(self):
        t = BUILD[BUILD.index("public static void TylkoImport()"):BUILD.index("static int Czesc()")]
        self.assertIn("BraxChampionsGlbOsobno.Sprawdz();", t)
        self.assertIn("AssetDatabase.SaveAssets();", t)                    # the settings and the reimports on disk
        self.assertIn("File.WriteAllText(ImportGotowy,Commit()+\"\\n\");", t)
        self.assertNotIn("Generate(", t)
        # the build skips the .glb check when the import's process did it (or in part 2: part 1's process did)
        self.assertIn("if(czesc==2||ImportZrobiony(report.sourceCommit))", BUILD)

    def test_part_1_ends_after_t03_saved(self):
        i = BUILD.index("BraxChampionsHotelSobczakT03.Generate();")
        save = BUILD.index('if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");', i)
        end = BUILD.index("if(czesc==1){ZapiszCzesc1(report);return;}", save)
        reopen = BUILD.index("// Reopen the actual serialized scene; live editor objects are not proof of saved references.", end)
        self.assertLess(i, save); self.assertLess(save, end); self.assertLess(end, reopen)
        # 10.12 ZapiszCzesc1 also writes an incomplete part 1 (the memory guard, BraxChampionsPostep: test_postep_krokow_20261210.py)
        z = BUILD[BUILD.index("static void ZapiszCzesc1(Report report"):BUILD.index("static void DociskZCzesci1")]
        for t in ("AssetDatabase.SaveAssets();", "raport=JsonUtility.ToJson(report)",
                  "dociskWille=BraxChampionsWilleDzialki.DociskUstawiony,dociskTor=BraxChampionsTorKladow.DociskUstawiony",
                  "File.WriteAllText(Czesc1Plik,", "quality-review-czesc-1.json"):
            self.assertIn(t, z)

    def test_part_2_generates_nothing_before_the_reopen(self):
        # 10.12 part 2 skips the generation unless part 1 was stopped early (kontynuuj1: then it finishes part 1 from the save)
        a = BUILD.index("            if(czesc==2&&!kontynuuj1)\n            {\n                // part 1")
        b = BUILD.index("            else\n            {", a)
        dwa = BUILD[a:b]
        self.assertNotIn("Generate(", dwa)
        self.assertIn("DociskZCzesci1(czesc1);", dwa)
        self.assertIn("PlayerSettings.colorSpace=ColorSpace.Linear;", dwa)
        # everything from the source checks to the save is the else branch, i.e. part 1 or the single process
        c = BUILD.index("if(czesc==1){ZapiszCzesc1(report);return;}", b)
        jeden = BUILD[b:c]
        for t in ("BraxChampionsFoundation.Generate();", "BraxChampionsInfrastructure.Generate();", "BraxChampionsBuildings.Generate();",
                  "BraxChampionsHotelSobczakT03.Generate();", "BraxChampionsSourceReadiness.VerifyBeforeScene();"):
            self.assertIn(t, jeden)
        # after the branch: the reopen and the rest exactly as before
        reszta = BUILD[c:]
        for t in ("scene=EditorSceneManager.OpenScene(BraxChampionsFoundation.ScenePath,OpenSceneMode.Single);",
                  "BraxChampionsExplorer.Generate(report.sourceCommit);", "CompressGlbTextures(scene,report);",
                  "SplitIntoAreas(report);", "BraxChampionsEtapy.SwiatGotowy(report.sourceCommit);",
                  "if(BraxChampionsEtapy.KoniecEtapu1(report.sourceCommit))", "BuildExplorationApk();"):
            self.assertIn(t, reszta)
        # part 2 carries part 1's report on, checks the commit, keeps part 1's quality lines
        for t in ("czesc1.commit!=report.sourceCommit", "JsonUtility.FromJsonOverwrite(czesc1.raport,report);",
                  'if(czesc==2)File.AppendAllText(jakosc,'):
            self.assertIn(t, BUILD)

    def test_stage_two_and_the_scene_check_unchanged(self):
        # the restored world builds the APK before any part logic can end the process
        restored = BUILD.index("if(apk&&!validationOnly&&BraxChampionsEtapy.SwiatPrzywrocony(report.sourceCommit))")
        self.assertLess(restored, BUILD.index("if(czesc==1){ZapiszCzesc1(report);return;}"))
        self.assertLess(restored, BUILD.index("            Scene scene;\n            if(czesc==2&&!kontynuuj1)"))


class Docisk(unittest.TestCase):
    """BraxChampionsHorizon.Docisk is a function set during part 1 and read by the horizon in part 2 (BraxChampionsExplorer)"""

    def test_the_only_setters(self):
        setters = []
        for f in sorted(ED.glob("*.cs")):
            for n, l in enumerate(f.read_text(encoding="utf-8").splitlines(), 1):
                if re.search(r"BraxChampionsHorizon\.Docisk\s*=", l):
                    setters.append(f.name)
        # 7.12: the estate's houses north of Z935 (BraxChampionsOsiedlePolnoc in BraxChampionsZOsiedla.cs) add their press too -
        # carried to part 2 the same way (Czesc1.dociskOsiedlePolnoc, test_osiedle_polnoc_20261207.py)
        # and the Wawer family's hill (BraxChampionsDomWawerow.cs; Czesc1.dociskDomWawerow, test_dom_wawerow_20261207.py)
        # 10.12 a world resumed from its checkpoint gets the press back from the saved flags (BraxChampionsPostep.PrzywrocStan)
        self.assertEqual(sorted(setters), ["BraxChampionsBuild.cs", "BraxChampionsDomWawerow.cs", "BraxChampionsPostep.cs", "BraxChampionsTorKladow.cs", "BraxChampionsWilleDzialki.cs", "BraxChampionsZOsiedla.cs"])

    def test_flags_right_after_the_press(self):
        self.assertRegex(WILLE, r"BraxChampionsHorizon\.Docisk = Docisk;[^\n]*\n\s*DociskUstawiony = true;")
        self.assertRegex(TOR, r"BraxChampionsHorizon\.Docisk = \(x, z\) => Mathf\.Min\(poprzedni != null \? poprzedni\(x, z\) : float\.PositiveInfinity, Docisk\(x, z\)\);\n\s*DociskUstawiony = true;")
        self.assertIn("public static bool DociskUstawiony;", WILLE)
        self.assertIn("public static bool DociskUstawiony;", TOR)
        # the villas before the track (the track's press goes under the villas' press)
        b = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
        self.assertLess(b.index("BraxChampionsWilleDzialki.Zbuduj(null)"), b.index("BraxChampionsTorKladow.Zbuduj(null)"))

    def test_part_2_composes_it_the_same_way(self):
        d = BUILD[BUILD.index("static void DociskZCzesci1(Czesc1 c)"):BUILD.index("static void BuildInternal(")]
        self.assertIn("if(c.dociskWille)d=BraxChampionsWilleDzialki.Docisk;", d)
        self.assertIn("if(c.dociskTor){var p=d;d=(x,z)=>Mathf.Min(p!=null?p(x,z):float.PositiveInfinity,BraxChampionsTorKladow.Docisk(x,z));}", d)
        self.assertIn("BraxChampionsHorizon.Docisk=d;", d)
        self.assertLess(d.index("dociskWille"), d.index("dociskTor"))
        # before the horizon is made
        self.assertLess(BUILD.index("DociskZCzesci1(czesc1);"), BUILD.index("BraxChampionsExplorer.Generate(report.sourceCommit);"))
        self.assertIn("if (Docisk != null && !Inside(x, z)) h = MathF.Min(h, Docisk(x, z));", HORYZONT)

    def test_the_presses_need_nothing_from_part_1(self):
        # lazy, from the layout: the sites (readonly), the track's line and its base, the bunker's line
        self.assertIn("public static readonly Dzialka[] Dzialki = Utworz();", WILLE)
        self.assertIn("if (baza != null) return baza[i];", TOR)
        self.assertIn("public static Przeszkoda[] Ulozone { get { Linia(); return ulozone; } }", TOR)
        bunkier = (ED / "BraxChampionsBunkier.cs").read_text(encoding="utf-8")
        self.assertIn("public static float Podloga { get { Przygotuj(); return podloga; } }", bunkier)
        self.assertIn("if (p != null) return;", bunkier)


class Pamiec(unittest.TestCase):
    def test_unity_swap_in_the_log(self):
        self.assertIn('if (l.StartsWith("VmSwap:")) { uswap = l.Substring(7).Trim(); break; }', ZASOBY)
        self.assertIn('"M unity_swap=" + uswap', ZASOBY)


if __name__ == "__main__":
    unittest.main()
