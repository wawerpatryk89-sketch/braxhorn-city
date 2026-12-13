"""Exercise encrypted part-1 deltas across disposable runners without Unity or GitHub."""
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest


HERE = Path(__file__).resolve().parent
SCRIPT = HERE / 'ci_phase_store.sh'
VALIDATOR = HERE / 'ci_checkpoint.py'
SOURCE = '3b21b16c199a5ba8517770c68b175808e327173c'
BASE = 'e946529a9213d97678a6a978c2fb9afa4e38efb8d0279156b6df9565da7a5d7c'
WORKFLOW = 'a' * 40
STEM = f'mm-phase-{WORKFLOW}-{BASE}'
FOUNDATION = Path('Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Foundation.unity')
EXPLORE = FOUNDATION.with_name('Mistrzowie_Explore.unity')
COMPLETE = 'STAGE_1_PART_1_OF_2_CITY_THROUGH_T03_SAVED_PART_2_IN_THE_NEXT_UNITY_PROCESS'
PARTIAL = 'STAGE_1_PART_1_STOPPED_BY_THE_MEMORY_GUARD_WORLD_SAVED_PART_2_FINISHES_IT'


class Part1Phases(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.remote = self.root / 'release'
        self.remote.mkdir()
        bin_dir = self.root / 'bin'
        bin_dir.mkdir()
        for name, body in {
            'sudo': 'exec "$@"',
            'gh': '''set -eu
case "$1 $2" in
  'api --paginate') ls "$REMOTE" ;;
  api*) echo 1 ;;
  'release upload') test ! -e "$REMOTE/${6##*/}"; cp "$6" "$REMOTE/" ;;
  'release download') cp "$REMOTE/$7" "$9/" ;;
  *) exit 1 ;;
esac
''',
        }.items():
            executable = bin_dir / name
            executable.write_text('#!/bin/bash\n' + body)
            executable.chmod(0o755)
        self.environment = dict(os.environ, PATH=str(bin_dir) + ':' + os.environ['PATH'],
            SOURCE_SHA=SOURCE, GITHUB_SHA=WORKFLOW, GITHUB_RUN_ATTEMPT='1',
            GITHUB_REPOSITORY='fixture/city', REMOTE=str(self.remote),
            KLUCZ='test-fixture-only', PHASE_PART_BYTES='1024')
        self.runners = 0
        # The real archive's manifest must remain byte-identical during every save.
        self.base_manifest = self.remote / 'mistrzowie-world-070afdd90eed19561057bdc818e47f27.sha256'
        self.base_manifest.write_bytes(b'immutable original part-1 archive manifest\n')
        self.base_hash = hashlib.sha256(self.base_manifest.read_bytes()).hexdigest()

    def runner(self, complete=False):
        self.runners += 1
        directory = self.root / f'runner-{self.runners}'
        project = directory / 'unity-city'
        for path in ('Assets/PlayableGenerated/Mistrzowie', 'ProjectSettings', 'Library/Artifacts'):
            (project / path).mkdir(parents=True)
        (project / 'Assets/obsolete.asset').write_text('old object')
        (project / 'Assets/unchanged.asset').write_text('original object')
        self.checkpoint(project, 16, complete)
        temporary = directory / 'temp'
        temporary.mkdir()
        (temporary / 'mm-part1-digest').write_text(BASE)
        shutil.copy2(VALIDATOR, temporary / 'mm-checkpoint.py')
        env = dict(self.environment, GITHUB_RUN_ID=str(118 + self.runners),
            RUNNER_TEMP=str(temporary), GITHUB_OUTPUT=str(temporary / 'outputs'))
        return project, env

    @staticmethod
    def checkpoint(project, count, complete=False):
        report = dict(sourceCommit=SOURCE, unity='6000.0.85f2',
                      status=COMPLETE if complete else PARTIAL, errors=[])
        (project / FOUNDATION).write_text(f'serialized foundation after {count} steps')
        (project / FOUNDATION).with_suffix('.unity.meta').write_text('fileFormatVersion: 2\nguid: ' + '1' * 32 + '\n')
        (project / 'mistrzowie-czesc-1.json').write_text(json.dumps(dict(
            commit=SOURCE, niedokonczona=not complete, raport=json.dumps(report))))
        (project / 'mistrzowie-postep.json').write_text(json.dumps(dict(
            commit=SOURCE, kroki=[f'step {i}' for i in range(count)],
            czesc1Gotowa=complete, raport=json.dumps(report), klucze=['buildings'], wartosci=[count])))

    def invoke(self, runner, *arguments, success=True):
        project, env = runner
        output = Path(env['GITHUB_OUTPUT'])
        output.write_text('')
        result = subprocess.run(['bash', str(SCRIPT), *arguments], cwd=project.parent,
            env=env, capture_output=True, text=True, timeout=30)
        self.assertEqual(result.returncode == 0, success, result.stdout + result.stderr)
        self.assertEqual(hashlib.sha256(self.base_manifest.read_bytes()).hexdigest(), self.base_hash)
        return output.read_text(), result.stdout + result.stderr

    def save_import(self, runner):
        project, _ = runner
        (project / 'Library/SourceAssetDB').write_bytes(b'original imported asset database')
        (project / 'Library/ArtifactDB').write_bytes(b'original artifact database')
        (project / 'mistrzowie-import-gotowy.txt').write_text(SOURCE)
        self.invoke(runner, 'save', 'import')

    def start(self, complete=False):
        runner = self.runner(complete)
        output, _ = self.invoke(runner, 'restore')
        self.assertNotIn('czesc1=true', output)
        self.save_import(runner)
        return runner

    @staticmethod
    def player_report(project, phase='gracz'):
        (project / EXPLORE).write_text(f'completed scene: {phase}')
        (project / EXPLORE).with_suffix('.unity.meta').write_text('guid: ' + '2' * 32 + '\n')
        marker = project / f'mistrzowie-{phase}.json'
        marker.write_text(json.dumps(dict(sourceCommit=SOURCE, unity='6000.0.85f2', status=marker.name)))

    def test_partial_progress_then_complete_then_player_survive_new_runners(self):
        first = self.start()
        project, _ = first
        self.checkpoint(project, 19)
        (project / 'Assets/obsolete.asset').unlink()
        (project / 'Assets/new-building.asset').write_text('original building')
        output, _ = self.invoke(first, 'save', 'czesc1')
        self.assertEqual(output, 'czesc1_partial=true\n')
        previous_manifest = self.remote / f'{STEM}-czesc1-000000001.sha256'
        previous_bytes = previous_manifest.read_bytes()

        second = self.runner()
        output, _ = self.invoke(second, 'restore')
        self.assertEqual(output, 'import=true\nczesc1_partial=true\n')
        self.assertEqual(len(json.loads((second[0] / 'mistrzowie-postep.json').read_text())['kroki']), 19)
        self.assertFalse((second[0] / 'Assets/obsolete.asset').exists())
        self.assertFalse((second[0] / EXPLORE).exists())
        self.checkpoint(second[0], 21)
        self.invoke(second, 'save', 'czesc1')

        third = self.runner()
        self.invoke(third, 'restore')
        self.checkpoint(third[0], 25, True)
        output, _ = self.invoke(third, 'save', 'czesc1')
        self.assertEqual(output, 'czesc1=true\n')
        self.assertEqual(previous_manifest.read_bytes(), previous_bytes)
        manifests = sorted(p.name for p in self.remote.glob('*-czesc1-*.sha256'))
        self.assertEqual(manifests, [f'{STEM}-czesc1-{i:09d}.sha256' for i in range(1, 4)])
        for phase in ('gracz', '2a', '2b'):
            self.player_report(third[0], phase)
            self.invoke(third, 'save', phase)

        final = self.runner()
        output, _ = self.invoke(final, 'restore')
        self.assertEqual(output, 'import=true\nczesc1=true\ngracz=true\n2a=true\n2b=true\n')
        self.assertEqual((final[0] / EXPLORE).read_text(), 'completed scene: 2b')
        self.assertEqual((final[0] / FOUNDATION).read_text(), 'serialized foundation after 25 steps')
        self.assertTrue(json.loads((final[0] / 'mistrzowie-postep.json').read_text())['czesc1Gotowa'])
        self.assertFalse(json.loads((final[0] / 'mistrzowie-czesc-1.json').read_text())['niedokonczona'])
        self.assertEqual((final[0] / 'Assets/new-building.asset').read_text(), 'original building')
        self.assertFalse((final[0] / 'Assets/obsolete.asset').exists())

    def test_gap_rejected_before_import_overlay(self):
        runner = self.start()
        for count in (19, 20):
            self.checkpoint(runner[0], count)
            self.invoke(runner, 'save', 'czesc1')
        (self.remote / f'{STEM}-czesc1-000000001.sha256').unlink()
        fresh = self.runner()
        output, log = self.invoke(fresh, 'restore', success=False)
        self.assertIn('BRAX_PART1_CHAIN_GAP_OR_INVALID', log)
        self.assertEqual(output, '')
        self.assertFalse((fresh[0] / 'Library/SourceAssetDB').exists())

    def test_corrupted_part_never_authorizes_player(self):
        runner = self.start()
        self.checkpoint(runner[0], 25, True)
        self.invoke(runner, 'save', 'czesc1')
        part = next(self.remote.glob('*-czesc1-000000001-*.part000'))
        part.write_bytes(b'corrupted encrypted chunk')
        output, _ = self.invoke(self.runner(), 'restore', success=False)
        self.assertNotIn('czesc1=true', output)
        self.assertNotIn('gracz=true', output)

    def test_player_requires_complete_persisted_part1(self):
        runner = self.start()
        self.player_report(runner[0])
        _, log = self.invoke(runner, 'save', 'gracz', success=False)
        self.assertIn('BRAX_PART1_CHAIN_MISSING_BEFORE_PLAYER', log)
        self.checkpoint(runner[0], 19)
        self.invoke(runner, 'save', 'czesc1')
        self.invoke(runner, 'save', 'gracz', success=False)
        self.assertFalse((self.remote / f'{STEM}-gracz.sha256').exists())
        # A player manifest cannot cause the importer to bypass a missing part-1 phase.
        (self.remote / f'{STEM}-czesc1-000000001.sha256').unlink()
        (self.remote / f'{STEM}-gracz.sha256').write_text('orphaned player manifest')
        _, log = self.invoke(self.runner(), 'restore', success=False)
        self.assertIn('BRAX_PART1_CHAIN_MISSING_BEFORE_PLAYER', log)

    def test_complete_base_still_gets_visible_immutable_part1_delta(self):
        runner = self.start(complete=True)
        before = (runner[0] / FOUNDATION).read_bytes()
        output, _ = self.invoke(runner, 'save', 'czesc1')
        self.assertEqual(output, 'czesc1=true\n')
        self.assertEqual((runner[0] / FOUNDATION).read_bytes(), before)
        self.invoke(runner, 'save', 'czesc1', success=False)
        restored = self.runner(complete=True)
        output, _ = self.invoke(restored, 'restore')
        self.assertEqual(output, 'import=true\nczesc1=true\n')

    def test_different_base_and_invalid_journal_fail_closed(self):
        runner = self.runner()
        state = Path(runner[1]['RUNNER_TEMP'])
        (state / 'mm-part1-digest').write_text('b' * 64)
        _, log = self.invoke(runner, 'restore', success=False)
        self.assertIn('BRAX_PART1_BASE_INVALID', log)
        (state / 'mm-part1-digest').write_text(BASE)
        progress = runner[0] / 'mistrzowie-postep.json'
        value = json.loads(progress.read_text())
        value['commit'] = 'c' * 40
        progress.write_text(json.dumps(value))
        output, log = self.invoke(runner, 'restore', success=False)
        self.assertEqual(output, '')
        self.assertIn('progress source mismatch', log)


if __name__ == '__main__':
    unittest.main()
