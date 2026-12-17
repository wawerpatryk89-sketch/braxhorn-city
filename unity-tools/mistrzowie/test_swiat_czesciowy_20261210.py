"""MIASTO MISTRZÓW - the partial world (owner 10.12.2026: "przed każdym padnięciem ma robić zapis miasta, żeby kontynuację
robić, nie od nowa"; 08:10 "Tak, masz zrobić tak jak ten to zrobił, żeby nie padały bolidy"): a world not completed is saved
once part 1 wrote its state, restored as partial, unfinished part 1 resumed in its own process and completed part 1 skipped;
part 2 continues after a durable checkpoint, with the runner kept out of the OOM killer."""
import hashlib
import json
import os
import re
import shutil
import sys
import tempfile
import textwrap
import subprocess
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
STORE = (ROOT / "unity-tools/mistrzowie/world_store.sh").read_text(encoding="utf-8")
WF = (ROOT / ".github/workflows/mistrzowie-apk.yml").read_text(encoding="utf-8")


def workflow_step(step_id):
    return re.search(r"^        id: " + re.escape(step_id) + r"\s*\n.*?(?=^      - |\Z)",
                     WF, re.M | re.S).group()


class SwiatCzesciowy(unittest.TestCase):
    def test_skrypt_poprawny(self):
        subprocess.run(["bash", "-n", str(ROOT / "unity-tools/mistrzowie/world_store.sh")], check=True)

    def test_zapis_czesciowy(self):
        self.assertIn('if [[ ! -f "$project/mistrzowie-czesc-1.json" ]]; then echo "BRAX_WORLD_STORE nothing to save: part 1 did not save its state"; exit 0; fi', STORE)
        self.assertIn("printf 'mistrzowie-swiat-czesciowy.txt\\0mistrzowie-czesc-1.json\\0mistrzowie-swiat-usuniete.txt\\0'", STORE)
        self.assertIn("[[ -f mistrzowie-postep.json ]] && printf 'mistrzowie-postep.json\\0'", STORE)
        self.assertIn("done < mistrzowie-swiat-pliki.txt", STORE)          # saved again: what was restored stays in it

    def test_odczyt_czesciowy(self):
        self.assertIn('cp "$project/mistrzowie-swiat-czesciowy.txt" "$project/mistrzowie-swiat-czesciowy-przywrocony.txt"', STORE)
        i = STORE.index("restored PARTIAL"); j = STORE.index('test -f "$work/x/mistrzowie-swiat-gotowy.txt" ||')
        self.assertLess(i, j)                                              # a partial archive never reaches the full world's checks

    def test_workflow(self):
        restore = workflow_step("world_restore")
        checkpoint = 'python3 "$RUNNER_TEMP/mm-checkpoint.py" --project unity-city --source "$SOURCE_SHA" --require-restored --github-output "$GITHUB_OUTPUT"'
        self.assertIn("file=unity-tools/mistrzowie/ci_checkpoint.py", restore)
        self.assertLess(restore.index(checkpoint), restore.index("echo 'czesciowy=true' >> \"$GITHUB_OUTPUT\""))
        # 10.12 22:03 (build 100): with a partial world part 1 runs too - it resumes the saved steps in its own process
        i = WF.index("id: unity_build\n"); krok = WF[i:WF.index("timeout-minutes", i)]
        self.assertNotIn("czesciowy", krok)
        # 11.12 (build 102): a part 1 already complete in the saved world is not run again (it would start the city anew)
        # #118: a later verified phase or the new completed-part-1 gate also protects the city from regeneration.
        condition = re.search(r"if: \$\{\{\s*(.*?)\s*\}\}", krok).group(1)
        self.assertEqual(set(re.split(r"\s*&&\s*", condition)), {
            "steps.world_restore.outputs.czesc1_gotowa != 'true'",
            "steps.phases.outputs.czesc1 != 'true'",
            "steps.part1_ready.outputs.ready != 'true'",
            "steps.phases.outputs.gracz != 'true'",
        })
        self.assertIn("(hashFiles('unity-city/mistrzowie-swiat-gotowy.txt') != '' || hashFiles('unity-city/mistrzowie-czesc-1.json') != '')", WF)
        self.assertIn("""for p in $(pgrep -f 'Runner.Listener|Runner.Worker' || true); do echo -1000 | sudo tee "/proc/$p/oom_score_adj" > /dev/null || true; done""", WF)

    def test_wznowienie_wymaga_zapisu_ale_nie_ukonczonej_czesci_1(self):
        guard = WF[WF.index("- &mm_require_partial"):WF.index("- &mm_require_full")]
        self.assertIn("steps.world_restore.outputs.restored != 'true'", guard)
        self.assertIn("steps.world_restore.outputs.czesc1_zapisana != 'true'", guard)
        self.assertNotIn("czesc1_gotowa", guard)
        self.assertIn("BRAX_108_WORLD_UNAVAILABLE", guard)
        self.assertIn("exit 1", guard)
        self.assertLess(WF.index("- &mm_require_partial"), WF.index("id: unity_import"))

    def test_zapis_zaraz_po_czesci_1(self):
        # owner 10.12 16:37 "A kazałem ci prędzej zrobić to co R1": build 99 lost part 1 (3.5 h) with the runner in part 2
        i = WF.index("id: world_save_1"); j = WF.index("id: czas_2"); k = WF.index("id: unity_build\n")
        self.assertLess(k, i); self.assertLess(i, j)                       # after part 1, before part 2
        krok = WF[i:j]
        self.assertIn("steps.unity_build.outcome == 'success' && hashFiles('unity-city/mistrzowie-czesc-1.json') != ''", krok)
        self.assertIn("continue-on-error: true", krok)                     # a failed save never stops part 2
        self.assertIn('bash unity-tools/mistrzowie/world_store.sh save unity-city "${{ steps.swiat_klucz.outputs.klucz }}"', krok)

    def test_zapis_koncowy_bez_znacznika_gotowego_swiata(self):
        # a partial world has no mistrzowie-swiat-gotowy.txt: chown on the missing file failed the step before the save
        i = WF.index("id: world_save\n"); krok = WF[i:WF.index("- name:", i)]
        self.assertNotIn("unity-city/ProjectSettings unity-city/mistrzowie-swiat-gotowy.txt", krok)
        self.assertIn('[ -e "$f" ] && sudo chown "$(id -u):$(id -g)" "$f"', krok)

    def test_zapis_awaryjny_nie_nadpisuje_przywroconej_bazy(self):
        save = workflow_step("world_save")
        self.assertIn("steps.verify_world.outcome == 'success' || (steps.world_restore.outputs.czesc1_zapisana != 'true' && steps.world_save_1.outcome != 'success' && steps.unity_build_2a.outcome == 'skipped')", save)
        self.assertNotIn("steps.world_restore.outputs.czesc1_gotowa", save)
        # A finished world has its own archive name; the original partial checkpoint remains the fallback.
        restore = workflow_step("world_restore")
        self.assertIn('if [[ "$mode" == save && -f "$project/mistrzowie-swiat-gotowy.txt" ]]; then', restore)
        self.assertIn('name="$name-full"', restore)

    def test_poprawka_workflow_nie_kasuje_swiata(self):
        # owner 10.12 22:03 "Działaj" (build 100 lost part 2's machine; part 1's world saved): commits that change only this
        # workflow or the region's tests build the game from the commit before them - the saved world's key stays
        i = WF.index("id: selected"); krok = WF[i:WF.index("- uses: actions/checkout", i)]
        self.assertIn("f == '.github/workflows/mistrzowie-apk.yml' or re.fullmatch(r'unity-tools/mistrzowie/test_[a-z0-9_]+\\.py', f)", krok)
        self.assertIn("if not ok or len(rodzice) != 1:", krok)
        self.assertIn("              value = gra\n", krok)
        self.assertIn("if selected and selected not in (current,sha):", krok)        # an explicit other commit is still refused

    def test_zapis_po_czesci_1_takze_przy_kontynuacji(self):
        i = WF.index("id: world_save_1"); krok = WF[i:WF.index("- name:", i)]
        self.assertNotIn("czesciowy", krok)                                # a resumed part 1 saves its progress too

    def test_proba_bez_aut_sluzb(self):
        # owner 11.12 02:23 "Rób": the service vehicles out for one run, in the runner's copy, after the world's restore
        i = WF.index("name: Próba bez aut służb"); j = WF.index("name: Termin kroku Unity i reguła etapów")
        self.assertLess(WF.index("id: world_restore"), i); self.assertLess(i, j)
        krok = WF[i:j]
        self.assertIn("if: ${{ inputs.bez_aut_sluzb == true && inputs.etap == 'apk' }}", krok)
        self.assertIn("stare = 'BraxChampionsPojazdyMiasta.Generate(rig.transform);'", krok)
        self.assertIn("raise SystemExit('BRAX_BEZ_AUT_SLUZB_SOURCE_MISMATCH')", krok)
        self.assertIn("default: false", WF[WF.index("bez_aut_sluzb:"):WF.index("permissions:")])

    def test_odczyt_kasuje_czesci_po_drodze(self):
        # build 105: the 30.4 GB world did not fit twice on the disk while it was restored
        i = WF.index("python3 - <<'PY_RESTORE'"); j = WF.index('world_store.sh restore unity-city', i)
        krok = WF[i:j]
        self.assertIn("""stare = '(cd "$work" && cat $parts | openssl enc -d'""", krok)
        self.assertIn("""nowe = '(cd "$work" && for p in $parts; do cat "$p"; rm -f "$p"; done | openssl enc -d'""", krok)
        # The runner tests its already transformed copy. Verify both versions and
        # reject a partial transformation instead of patching the same file twice.
        before = '(cd "$work" && cat $parts | openssl enc -d'
        after = '(cd "$work" && for p in $parts; do cat "$p"; rm -f "$p"; done | openssl enc -d'
        self.assertEqual(STORE.count(before) + STORE.count(after), 1)
        self.assertIn("""nowe2 = '(cd "$work/x" && { find Assets ProjectSettings -type f 2>/dev/null || true; } | LC_ALL=C sort)'""", krok)
        if before in STORE:
            self.assertIn('(cd "$work/x" && find Assets ProjectSettings -type f 2>/dev/null | LC_ALL=C sort)', STORE)
        else:
            self.assertIn('(cd "$work/x" && { find Assets ProjectSettings -type f 2>/dev/null || true; } | LC_ALL=C sort)', STORE)
            self.assertIn('name="$name-full"', STORE)
            self.assertIn('> "$RUNNER_TEMP/mm-part1-digest"', STORE)
            self.assertLess(STORE.index('sha256sum -c --quiet'), STORE.index(after))

    def test_build_108_editor_patch(self):
        patch = ROOT / "unity-tools/mistrzowie/ci_czesc2.patch"
        self.assertIn(hashlib.sha256(patch.read_bytes()).hexdigest() + "  ci_czesc2.patch", WF)
        self.assertLess(WF.index("id: world_restore"), WF.index("git apply --check"))
        self.assertLess(WF.index("git apply --check"), WF.index("id: unity_import"))
        with tempfile.TemporaryDirectory() as tmp:
            editor = Path("unity-city/Assets/Editor/Mistrzowie")
            dest = Path(tmp) / editor
            dest.mkdir(parents=True)
            for name in ("Build", "Explorer", "Postep", "Zasoby", "Trawa3DBuild", "Trawa3DMaska", "TeksturyGlb"):
                shutil.copy(ROOT / editor / ("BraxChampions" + name + ".cs"), dest)
            grass_file = dest / "BraxChampionsTrawa3DBuild.cs"
            # Reconstruct the unpatched sources only in this throwaway directory.
            # Both directions must apply cleanly to all seven files.
            if 'public static bool Gracz2A =>' in (dest / 'BraxChampionsBuild.cs').read_text():
                subprocess.run(["git", "apply", "--reverse", "--check", str(patch)], cwd=tmp, check=True)
                subprocess.run(["git", "apply", "--reverse", str(patch)], cwd=tmp, check=True)
            topology = "topology == MeshTopology.Triangles || topology == MeshTopology.Quads"
            original = grass_file.read_text()
            self.assertIn("var topology = mesh.GetTopology(i);", original)
            self.assertIn(topology + " ? mesh.GetTriangles(i) : Array.Empty<int>()", original)
            subprocess.run(["git", "apply", "--check", str(patch)], cwd=tmp, check=True)
            subprocess.run(["git", "apply", str(patch)], cwd=tmp, check=True)
            # The split job saves its camera blockers in the same pass as the regular scene.
            explorer = (dest / "BraxChampionsExplorer.cs").read_text()
            self.assertEqual(explorer.count("BraxChampionsCameraShell.Generate(scene)"), 1)
            layers = explorer.split("static void SmallThingsLayers(Scene scene)", 1)[1].split("\n    }", 1)[0]
            self.assertIn("BraxChampionsCameraShell.Generate(scene)", layers)
            shadows = explorer.split("public static void FinishShadows(Scene scene)", 1)[1].split("\n    }", 1)[0]
            self.assertLess(shadows.index("SmallThingsLayers(scene);"), shadows.index("SaveExploration(scene);"))
            code = (dest / "BraxChampionsExplorer.cs").read_text()
            self.assertIn("BraxChampionsPojazdyMiasta.Generate(rig.transform);", code)
            self.assertIn("objects.Count >= 16", code)
            self.assertIn("Instantiate(mesh)", code)
            self.assertIn("DestroyImmediate(copy)", code)
            self.assertIn("finally { ClearBatch(); }", code)
            self.assertIn("owners[id] = -1", code)
            self.assertIn("hits[n] >= 4", code)
            self.assertIn("Physics.queriesHitBackfaces = backfaces", code)
            grass = grass_file.read_text()
            self.assertIn("mesh.GetVertices(v)", grass)
            # #114 hit lines or points. Reusing indices here would carve the preceding mesh into the lawn.
            self.assertIn("var topology = mesh.GetTopology(i);", grass)
            self.assertIn("if (" + topology + ") mesh.GetTriangles(t[i], i);", grass)
            self.assertIn("else t[i].Clear();", grass)
            build = (dest / "BraxChampionsBuild.cs").read_text()
            for stage in ("ReportA", "ReportB"):
                self.assertIn(f"SaveStep(report, {stage})", build)
                self.assertIn(f"ResumeStep(report, {stage})", build)
            self.assertIn("saved.unity != Application.unityVersion", build)

    def test_phase_transition_rejects_wrong_game_or_stage(self):
        checks = re.findall(r"<<'PY_STEP'\n(.*?)\n          PY_STEP", WF, re.S)
        self.assertEqual(len(checks), 2)
        with tempfile.TemporaryDirectory() as tmp:
            (Path(tmp) / "unity-city").mkdir()
            for check, stage in zip(checks, ("2a", "2b")):
                report = Path(tmp) / "unity-city" / f"mistrzowie-{stage}.json"
                for sha, status, ok in [("game", report.name, True), ("wrong", report.name, False),
                                        ("game", "wrong", False)]:
                    report.write_text(json.dumps(dict(sourceCommit=sha, status=status)))
                    result = subprocess.run([sys.executable, "-c", textwrap.dedent(check)], cwd=tmp,
                                            env=dict(os.environ, SOURCE_SHA="game"), capture_output=True)
                    self.assertEqual(result.returncode == 0, ok, result.stderr)

    def test_continuation_requires_verified_world_and_import(self):
        saved = next(line for line in WF.splitlines() if "full_world_saved:" in line)
        condition = re.search(r"\$\{\{\s*(.*?)\s*\}\}", saved).group(1)
        self.assertEqual(set(re.split(r"\s*&&\s*", condition)), {
            "steps.verify_world.outcome == 'success'",
            "steps.etap.outputs.etap1 == 'true'",
            "steps.world_save.outcome == 'success'",
            "steps.library_store.outcome == 'success'",
        })
        verify = workflow_step("verify_world")
        self.assertIn("steps.unity_build_2.outcome == 'success'", verify)
        self.assertIn('test "$(cat unity-city/mistrzowie-swiat-gotowy.txt)" = "$SOURCE_SHA"', verify)
        follow = WF[WF.index("  finish-apk:"):WF.index("  package-exported-android:")]
        for check in ("github.actor != 'github-actions[bot]'", "inputs.commit == github.sha",
                      "full_world_saved == 'true'", "github.run_attempt == '1'", "[mm:finish-apk-108]"):
            self.assertIn(check, follow)
        self.assertEqual(follow.count("gh workflow run "), 1)


if __name__ == "__main__":
    unittest.main()
