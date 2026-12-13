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
                if phase == '2b':
                    # Reproduce a scene update in the same clock tick as the snapshot.
                    tick = (project/scene).stat().st_ctime_ns
                    os.utime(root/'state/mm-phases/start', ns=(tick, tick))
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
                    # Exercise the exact checkpoint migration in a sandbox with matching test digests.
                    import hashlib
                    import gzip
                    import re
                    script = SCRIPT.read_text().replace(
                        '33d88084bcc5886d0d93f85ea70284b90a8c6a96', 'e' * 40).replace(
                        '52740aba1b704a1e8ca283a3a5177a6fffe429b50c4a10774975b7979a67828c', 'd' * 64)
                    for key in ('import', 'gracz', '2a'):
                        f = next((root/'release').glob('*-' + key + '.sha256'))
                        checksum = hashlib.sha256(f.read_bytes()).hexdigest()
                        script, changes = re.subn(key + r'\) expected=[0-9a-f]{64}', key + ') expected=' + checksum, script)
                        self.assertEqual(changes, 1)
                    fix = root/'migration.sh'
                    fix.write_text(script)
                    def migration(name, bad=False):
                        work = root/('temp-' + name)
                        work.mkdir()
                        shutil.copy(root/'state/mm-part1-digest', work)
                        config = dict(env, GITHUB_SHA='a'*40, MM_RESTORE_113='true',
                                      GITHUB_OUTPUT=str(work/'outputs'), RUNNER_TEMP=str(work))
                        proj = runner(name)
                        def call(mode, ok=True):
                            result = subprocess.run(['bash', str(fix), mode], cwd=proj.parent,
                                env=config, capture_output=True, text=True)
                            self.assertEqual(result.returncode == 0, ok, result.stderr)
                        call('restore', not bad)
                        return proj, call
                    new, call = migration('new')
                    self.assertEqual((new/scene).read_text(), 'new shadows')
                    grass = new/'mistrzowie-grass-progress'
                    grass.mkdir()
                    for number in (1, 2):
                        (grass/f'{number:09}.bin').write_bytes(gzip.compress(bytes([number])))
                        call('grass-save')
                    call('grass-save')
                    self.assertEqual(len(list((root/'release').glob('*-grass-*.enc'))), 2)
                    again, _ = migration('newer')
                    restored = again/'mistrzowie-grass-progress'/'000000002.bin'
                    self.assertEqual(gzip.decompress(restored.read_bytes()), b'\x02')
                    bad = next((root/'release').glob('*-grass-000000002-*.enc'))
                    bad.write_bytes(b'truncated')
                    migration('corrupt', True)
                    manifest = next((root/'release').glob('*-2a.sha256'))
                    data = manifest.read_bytes()
                    manifest.write_bytes(data + b'\n')
                    migration('wrong-manifest', True)
                    manifest.write_bytes(data)
                    manifest.rename(manifest.with_suffix('.missing'))
                    migration('missing-2a', True)
                    manifest.with_suffix('.missing').rename(manifest)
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
