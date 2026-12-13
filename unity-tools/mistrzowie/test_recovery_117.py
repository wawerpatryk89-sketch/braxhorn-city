"""Run the recovery scripts against fixtures, including the four-minute #117 failure."""
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import textwrap
import unittest


ROOT = Path(__file__).resolve().parents[2]
WORKFLOW = (ROOT / '.github/workflows/mistrzowie-apk.yml').read_text()
SOURCE = '3b21b16c199a5ba8517770c68b175808e327173c'
KEY = '070afdd90eed19561057bdc818e47f27'
BASE = 'e946529a9213d97678a6a978c2fb9afa4e38efb8d0279156b6df9565da7a5d7c'
HEAD = 'a' * 40


def step_script(marker):
    start = WORKFLOW.index(marker)
    end = WORKFLOW.find('\n      -', start + len(marker))
    block = WORKFLOW[start:end]
    return textwrap.dedent(block.split('        run: |\n', 1)[1])


class Recovery117(unittest.TestCase):
    def test_workflow_only_source_resolution_rejects_game_changes_and_stale_pin(self):
        script = step_script('        id: selected\n')
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            gh = root / 'gh'
            gh.write_text("""#!/usr/bin/env python3
import json, os, sys
head = 'a' * 40
source = '3b21b16c199a5ba8517770c68b175808e327173c'
if sys.argv[-1].endswith('/' + head):
    files = ['.github/workflows/mistrzowie-apk.yml', 'unity-tools/mistrzowie/test_recovery_117.py', 'unity-tools/mistrzowie/ci_checkpoint.py']
    if os.environ.get('CHANGE_GAME') == 'true':
        files.append('unity-city/Assets/Editor/Mistrzowie/BraxChampionsBuild.cs')
    parent = source
else:
    files = ['unity-city/Assets/Editor/Mistrzowie/BraxChampionsBuild.cs']
    parent = 'b' * 40
print(json.dumps({'files': [{'filename': f} for f in files], 'parents': [{'sha': parent}]}))
""")
            gh.chmod(0o755)
            for changed, requested, expected in ((False, HEAD, SOURCE), (True, HEAD, HEAD), (False, SOURCE, None)):
                output = root / 'output'
                output.unlink(missing_ok=True)
                env = dict(os.environ, PATH=str(root) + ':' + os.environ['PATH'],
                           GITHUB_SHA=HEAD, SOURCE_COMMIT=requested, REQUESTED_STAGE='apk',
                           GITHUB_REF='refs/heads/gpt/miasto-mistrzow-kasyno-t11-20261105',
                           GITHUB_REPOSITORY='fixture/city', GITHUB_OUTPUT=str(output),
                           CHANGE_GAME=str(changed).lower())
                result = subprocess.run(['bash', '-e', '-c', script], cwd=root, env=env,
                                        capture_output=True, text=True)
                self.assertEqual(result.returncode == 0, expected is not None, result.stderr)
                if expected:
                    self.assertEqual(output.read_text(), 'ref=' + expected + '\n')

    def test_recovery_source_and_world_key_are_a_pair(self):
        script = step_script('      - &mm_exact_repair\n')
        for source, key, accepted in ((SOURCE, KEY, True), (SOURCE, '0' * 32, False), ('b' * 40, KEY, False)):
            run = script.replace('${{ steps.swiat_klucz.outputs.klucz }}', key)
            result = subprocess.run(['bash', '-c', run], env=dict(os.environ, SOURCE_SHA=source),
                                    capture_output=True, text=True)
            self.assertEqual(result.returncode == 0, accepted, result.stderr)

    def test_four_minutes_does_not_start_world_finalization(self):
        script = step_script('        id: czas_2\n')
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            (root / 'unity-city').mkdir()
            date = root / 'date'
            date.write_text('#!/bin/sh\necho 1000000\n')
            date.chmod(0o755)
            for minutes, accepted in ((4, False), (44, False), (45, True), (180, True)):
                (root / 'unity-city/mistrzowie-ci.txt').write_text(f'koniec={1000000 + minutes * 60}\n')
                output = root / 'output'
                output.unlink(missing_ok=True)
                result = subprocess.run(['bash', '-c', script], cwd=root,
                    env=dict(os.environ, PATH=str(root) + ':' + os.environ['PATH'], GITHUB_OUTPUT=str(output)),
                    capture_output=True, text=True)
                self.assertEqual(result.returncode == 0, accepted, result.stderr)
                if accepted:
                    self.assertEqual(output.read_text(), f'min={minutes}\n')
                else:
                    self.assertIn('BRAX_FINALIZE_TIME_LOW', result.stdout)
                    self.assertFalse(output.exists())

    def test_new_source_phase_chain_survives_a_fresh_runner(self):
        from test_checkpoint_118 import fixture
        script = ROOT / 'unity-tools/mistrzowie/ci_phase_store.sh'
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            for folder in ('bin', 'release', 'state'):
                (root / folder).mkdir()
            for name, content in {
                'sudo': 'exec "$@"',
                'gh': '''set -eu
case "$1 $2" in
  'api --paginate') ls "$REMOTE" ;;
  api*) echo 1 ;;
  'release upload') test ! -e "$REMOTE/${6##*/}"; cp "$6" "$REMOTE/" ;;
  'release download') cp "$REMOTE/$7" "$9/" ;;
  *) exit 1 ;;
esac
'''
            }.items():
                executable = root / 'bin' / name
                executable.write_text('#!/bin/bash\n' + content)
                executable.chmod(0o755)
            env = dict(os.environ, PATH=str(root / 'bin') + ':' + os.environ['PATH'],
                       SOURCE_SHA=SOURCE, GITHUB_SHA=HEAD, GITHUB_RUN_ID='118', GITHUB_RUN_ATTEMPT='1',
                       GITHUB_REPOSITORY='fixture/city', REMOTE=str(root / 'release'),
                       RUNNER_TEMP=str(root / 'state'), GITHUB_OUTPUT=str(root / 'output'),
                       KLUCZ='test-only', PHASE_PART_BYTES='1024',
                       MM_CHECKPOINT_VALIDATOR=str(ROOT / 'unity-tools/mistrzowie/ci_checkpoint.py'))
            (root / 'state/mm-part1-digest').write_text(BASE)

            def runner(name):
                project = root / name / 'unity-city'
                for folder in ('Assets/PlayableGenerated/Mistrzowie', 'ProjectSettings', 'Library/Artifacts'):
                    (project / folder).mkdir(parents=True)
                fixture(project)
                return project

            def invoke(project, *args):
                result = subprocess.run(['bash', str(script), *args], cwd=project.parent, env=env,
                                        capture_output=True, text=True)
                self.assertEqual(result.returncode, 0, result.stderr)

            first = runner('prepare-player')
            invoke(first, 'restore')
            (first / 'Library/SourceAssetDB').write_bytes(b'original import database')
            (first / 'Library/ArtifactDB').write_bytes(b'original artifact database')
            (first / 'mistrzowie-import-gotowy.txt').write_text(SOURCE)
            invoke(first, 'save', 'import')
            fixture(first, complete=True)
            invoke(first, 'save', 'czesc1')
            scene = Path('Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Explore.unity')
            (first / scene).with_suffix('.unity.meta').write_text('unchanged GUID')
            for phase in ('gracz', '2a', '2b'):
                (first / scene).write_text('scene after ' + phase)
                marker = first / f'mistrzowie-{phase}.json'
                marker.write_text(json.dumps(dict(sourceCommit=SOURCE, status=marker.name, unity='6000.0.85f2')))
                invoke(first, 'save', phase)
            shutil.rmtree(root / 'state/mm-phases')
            (root / 'output').unlink(missing_ok=True)
            second = runner('fresh-runner')
            invoke(second, 'restore')
            self.assertEqual((second / scene).read_text(), 'scene after 2b')
            self.assertEqual((second / 'Library/SourceAssetDB').read_bytes(), b'original import database')
            self.assertEqual((root / 'output').read_text(), 'import=true\nczesc1=true\ngracz=true\n2a=true\n2b=true\n')
            # A new, unrelated game cannot borrow the chain under the same workflow.
            shutil.rmtree(root / 'state/mm-phases')
            env['SOURCE_SHA'] = 'b' * 40
            unrelated = runner('changed-game')
            result = subprocess.run(['bash', str(script), 'restore'], cwd=unrelated.parent, env=env,
                                    capture_output=True, text=True)
            self.assertNotEqual(result.returncode, 0)


if __name__ == '__main__':
    unittest.main()
