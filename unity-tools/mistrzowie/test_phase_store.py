import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest


SCRIPT = Path(__file__).with_name("ci_phase_store.sh").resolve()


class PhaseStore(unittest.TestCase):
    def test_restore_on_new_runner_and_reject_changed_part(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            for name in ('bin', 'release', 'state'):
                (root / name).mkdir()
            for name, body in {
                'sudo': 'exec "$@"',
                'gh': """
set -eu
case "$1 $2" in
  'api --paginate') ls "$REMOTE" ;;
  api*) echo 1 ;;
  'release upload') test ! -e "$REMOTE/${6##*/}"; cp "$6" "$REMOTE/" ;;
  'release download') cp "$REMOTE/$7" "$9/" ;;
  *) exit 1 ;;
esac
"""
            }.items():
                exe = root / 'bin' / name
                exe.write_text('#!/bin/bash\n' + body)
                exe.chmod(0o755)
            env = dict(os.environ, PATH=str(root/'bin')+':'+os.environ['PATH'],
                       GITHUB_SHA='0edbead21956a22b29fd4e29906f588d4375db44', SOURCE_SHA='988aff0c67a3bf4872e35e001aa17973f4a71701', GITHUB_RUN_ID='1',
                       GITHUB_RUN_ATTEMPT='1', GITHUB_REPOSITORY='fixture/city',
                       REMOTE=str(root/'release'), RUNNER_TEMP=str(root/'state'),
                       GITHUB_OUTPUT=str(root/'outputs'), KLUCZ='fixture', PHASE_PART_BYTES='512')
            (root/'state/mm-part1-digest').write_text('d'*64)
            def runner(name):
                project = root/name/'unity-city'
                for directory in ('Assets','ProjectSettings','Library/Artifacts'):
                    (project/directory).mkdir(parents=True)
                (project/'Assets/obsolete').touch()
                return project
            def run(project, *args, success=True):
                proc = subprocess.run(['bash', str(SCRIPT), *args], cwd=project.parent,
                                      env=env, capture_output=True, text=True)
                self.assertEqual(proc.returncode == 0, success, proc.stderr)
            project = runner('first')
            run(project, 'restore')
            (project/'Library/SourceAssetDB').write_bytes(os.urandom(2048))
            (project/'Library/ArtifactDB').write_bytes(b'db')
            (project/'mistrzowie-import-gotowy.txt').write_text(env['SOURCE_SHA'])
            run(project, 'save', 'import')
            scene = Path('Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Explore.unity')
            (project/scene).parent.mkdir(parents=True)
            (project/scene).with_suffix('.unity.meta').write_text('meta')
            (project/'Assets/obsolete').unlink()
            for phase in ('gracz','2a','2b'):
                (project/scene).write_text(phase)
                marker = project/f'mistrzowie-{phase}.json'
                marker.write_text(json.dumps(dict(sourceCommit=env['SOURCE_SHA'], status=marker.name, unity='6000.0.85f2')))
                run(project, 'save', phase)
                if phase == 'gracz':
                    directory = project/'mistrzowie-shadow-progress'
                    directory.mkdir()
                    (directory/'000000512.bin').write_bytes(b'finished batch')
                    (root/'state/mm-phases/shadow-stop').touch()
                    run(project, 'watch')
                    env['RUNNER_TEMP'] = str(root/'resume-state')
                    (root/'resume-state').mkdir()
                    shutil.copy(root/'state/mm-part1-digest', root/'resume-state')
                    resumed = runner('shadow')
                    run(resumed, 'restore')
                    self.assertEqual((resumed/'mistrzowie-shadow-progress/resume.bin').read_bytes(), b'finished batch')
                    # A repaired workflow can reuse the player and import from #112.
                    # Its shadow indices and all later outputs have a separate namespace.
                    old_sha = env['GITHUB_SHA']
                    env['GITHUB_SHA'] = 'e'*40
                    shutil.rmtree(root/'resume-state/mm-phases')
                    migrated = runner('migrated')
                    run(migrated, 'restore')
                    self.assertEqual((migrated/scene).read_text(), 'gracz')
                    self.assertFalse((migrated/'mistrzowie-shadow-progress/resume.bin').exists())
                    self.assertEqual((migrated/'Library/SourceAssetDB').read_bytes(), (project/'Library/SourceAssetDB').read_bytes())
                    # Write under the new workflow only; restore its 2A delta on top of the old player.
                    (migrated/scene).write_text('new shadows')
                    (migrated/'mistrzowie-2a.json').write_text(json.dumps(dict(
                        sourceCommit=env['SOURCE_SHA'], status='mistrzowie-2a.json', unity='6000.0.85f2')))
                    run(migrated, 'save', '2a')
                    shutil.rmtree(root/'resume-state/mm-phases')
                    following = runner('following')
                    run(following, 'restore')
                    self.assertEqual((following/scene).read_text(), 'new shadows')
                    env['GITHUB_SHA'] = old_sha
                    env['RUNNER_TEMP'] = str(root/'state')
            other = runner('second')
            shutil.rmtree(root/'state/mm-phases')
            run(other, 'restore')
            self.assertEqual((other/scene).read_text(), '2b')
            self.assertFalse((other/'Assets/obsolete').exists())
            self.assertEqual((other/'Library/SourceAssetDB').read_bytes(), (project/'Library/SourceAssetDB').read_bytes())
            part = next((root/'release').glob('*-gracz-*.part000'))
            part.write_bytes(b'corrupt')
            shutil.rmtree(root/'state/mm-phases')
            run(runner('third'), 'restore', success=False)
