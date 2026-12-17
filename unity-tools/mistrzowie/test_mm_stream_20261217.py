"""Local encrypted round trips with simulated GitHub storage. No network calls."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'updates'))
import content_snapshot as snap
from durable_cache import validate_snapshot


class Transfers(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.project = self.root / 'unity-city'
        self.remote = self.root / 'remote'
        self.remote.mkdir()
        self.raw = os.urandom(290000)
        self.manifest = dict(baseId='mistrzowie-' + 'a'*32, zone='mistrzowie', runtimeId='b'*64)
        self.expected = snap.identity(self.manifest)
        self.tag = 'content-base-' + self.manifest['baseId']
        for name, value in {
            'Assets/PlayableGenerated/ok.unity': self.raw,
            'Assets/PlayableGenerated/ok.unity.meta': b'guid: abc',
            'BraxContentBuild/base/scene-guids.txt': b'guid: abc',
            'Assets/Resources/BraxContentBase.json': json.dumps(self.manifest).encode(),
            'ProjectSettings/ProjectSettings.asset': b'test',
            'BraxContentBuild/base/manifest.json': json.dumps(self.manifest).encode(),
            'BraxContentBuild/base/addressables_content_state.bin': b'state',
        }.items():
            f = self.project / name
            f.parent.mkdir(exist_ok=True, parents=True)
            f.write_bytes(value)
        self.env = patch.dict(os.environ, KLUCZ='test-only', GITHUB_RUN_ID='111',
            GITHUB_RUN_ATTEMPT='1', GITHUB_SHA='a'*40, GITHUB_REPOSITORY='local/test',
            GH_TOKEN='test-only', REMOTE=str(self.remote), RUNNER_TEMP=str(self.root),
            WORLD_PART_SIZE='65536', PATH=str(self.root)+os.pathsep+os.environ['PATH'])
        self.env.start()
        self.addCleanup(self.env.stop)
        self.body = dict(schema=1, profile=self.expected, current=None, previous=None)
        self.uploaded = {}
        self.failure = None

    def gh(self, *args):
        self.assertEqual(args[0], 'release')
        if args[1] == 'upload':
            path = Path(args[3])
            self.assertEqual([path], list(path.parent.glob('*.enc')))
            self.assertLessEqual(path.stat().st_size, 65536)
            if self.failure == 'transfer' and self.uploaded:
                raise IOError('interrupted')
            self.uploaded[path.name] = path.read_bytes()
        else:
            self.assertEqual(args[1], 'edit')
            self.body = json.loads(Path(args[-1]).read_text())

    def view(self, repo, tag):
        return dict(isDraft=True, body=json.dumps(self.body),
            assets=[dict(name=n, size=len(b), digest='sha256:'+hashlib.sha256(
                b if self.failure != 'digest' else b'bad').hexdigest()) for n,b in self.uploaded.items()])

    def deliver(self):
        with patch.object(snap, 'gh', self.gh), patch.object(snap, 'view', self.view):
            snap.stream_champions(self.project, 'local/test', self.tag, self.expected, {}, 65536)

    def test_snapshot_reassembles_in_the_original_reader(self):
        self.deliver()
        cur = self.body['current']
        validate_snapshot(cur)
        self.assertGreater(len(cur['parts']), 1)
        data = b''.join(self.uploaded[p['name']] for p in cur['parts'])
        self.assertEqual(hashlib.sha256(data).hexdigest(), cur['sha256'])
        archive = self.root / 'encrypted'
        archive.write_bytes(data)
        dst = self.root/'new'
        dst.mkdir()
        snap.restore(dst, archive, self.expected)
        self.assertEqual((dst/'Assets/PlayableGenerated/ok.unity').read_bytes(), self.raw)

    def test_broken_upload_never_commits_index(self):
        self.failure = 'transfer'
        with self.assertRaisesRegex(IOError, 'interrupted'):
            self.deliver()
        self.assertIsNone(self.body['current'])

    def test_corrupt_upload_never_commits_index(self):
        self.failure = 'digest'
        with self.assertRaisesRegex(ValueError, 'Remote part'):
            self.deliver()
        self.assertIsNone(self.body['current'])

    def test_previous_baseline_cannot_be_replaced(self):
        self.body['current'] = {'previous':'verified'}
        with self.assertRaisesRegex(ValueError, 'overwrite'):
            self.deliver()
        self.assertFalse(self.uploaded)

    def world(self, mode, target, fault='', runner=False):
        gh = self.root/'gh'
        gh.write_text("""#!/bin/bash
set -eu
case "$1 $2" in
 'release view') exit 0 ;;
 'release upload')
    file=${!#}
    if [[ $FAULT = lose_manifest && $file == *.sha256 ]]; then
        rm -f "$REMOTE/${file##*/}"
        exit 3
    fi
    if [[ $file == *.part* ]]; then
        test "$(find . -name '*.part*' | wc -l)" = 1
        test "$(stat -c %s "$file")" -le "$WORLD_PART_SIZE"
        if [[ $FAULT = stop && $file == *.part001 ]]; then exit 2; fi
    fi
    cp "$file" "$REMOTE/" ;;
 'release download') cp "$REMOTE/$7" "$9/" ;;
 'api --paginate')
    if [[ ${!#} == '.[].name' ]]; then
        find "$REMOTE" -type f -printf '%f\\n'
        exit 0
    fi
    if [[ ${!#} == '.[] | [.id, .name] | @tsv' ]]; then
        find "$REMOTE" -type f -printf '%f\\n' | nl -ba
        exit 0
    fi
    for f in "$REMOTE"/*.part*; do
        sha=$(sha256sum "$f" | cut -d' ' -f1)
        if [[ $FAULT = corrupt ]]; then sha=bad; fi
        printf '%s\\t%s\\tsha256:%s\\n' "${f##*/}" "$(stat -c %s "$f")" "$sha"
    done ;;
 api*) echo 12 ;;
 *) exit 77 ;;
esac
""")
        gh.chmod(0o755)
        before = self.root/'before'
        before.touch()
        store = HERE/'world_store.sh'
        if runner and 'name="$name-full"' not in store.read_text():
            # Exercise the actual restore step, in a disposable runner folder.
            import textwrap
            workflow = (HERE.parents[1]/'.github/workflows/mistrzowie-apk.yml').read_text()
            script = workflow.split("<<'PY_RESTORE'\n", 1)[1].split('\n          PY_RESTORE', 1)[0]
            store_copy = self.root/'unity-tools/mistrzowie/world_store.sh'
            store_copy.parent.mkdir(parents=True, exist_ok=True)
            store_copy.write_bytes(store.read_bytes())
            subprocess.run([sys.executable, '-c', textwrap.dedent(script)], cwd=self.root,
                           capture_output=True, text=True, check=True)
            store = store_copy
        return subprocess.run(['bash', str(store), mode, str(target), 'b'*32],
            cwd=self.root, text=True, capture_output=True, timeout=30,
            env=dict(os.environ, WORLD_BEFORE=str(before), WORLD_START=str(before), FAULT=fault))

    def test_world_keeps_last_index_on_two_failures_and_restores(self):
        (self.project/'mistrzowie-czesc-1.json').write_text('{}')
        result = self.world('save', self.project)
        self.assertEqual(result.returncode, 0, result.stderr)
        manifest, = self.remote.glob('*.sha256')
        good = manifest.read_bytes()
        self.assertGreater(len(good.splitlines()), 4)
        for fault in ('stop', 'corrupt'):
            result = self.world('save', self.project, fault)
            self.assertNotEqual(result.returncode, 0)
            self.assertEqual(manifest.read_bytes(), good)
        dest = self.root/'restored'
        dest.mkdir()
        result = self.world('restore', dest)
        self.assertIn('restored PARTIAL', result.stdout, result.stderr)
        self.assertEqual((dest/'Assets/PlayableGenerated/ok.unity').read_bytes(), self.raw)

    def test_full_world_verifies_pbr_and_rejects_a_damaged_download(self):
        tex = 'Assets/PlayableGenerated/Mistrzowie/Textures/floor.png'
        (self.project/tex).parent.mkdir(parents=True)
        (self.project/tex).write_bytes(self.raw[:90000])
        (self.project/(tex+'.meta')).write_text('guid: ' + 'a'*32 + '\n')
        (self.project/'mistrzowie-swiat-pbr-expected.txt').write_text(tex+'\n')
        (self.project/'mistrzowie-swiat-gotowy.txt').write_text('d'*40+'\n')
        result = self.world('save', self.project)
        self.assertEqual(result.returncode, 0, result.stderr)
        part = next(self.remote.glob('*.part001'))
        saved = part.read_bytes()
        part.write_bytes(bytes([saved[0] ^ 1]) + saved[1:])
        dest = self.root/'restored'
        dest.mkdir()
        bad = self.world('restore', dest)
        self.assertIn('failed its SHA-256', bad.stdout, bad.stderr)
        self.assertFalse(list(dest.iterdir()))
        part.write_bytes(saved)
        ok = self.world('restore', dest)
        self.assertEqual(ok.returncode, 0, ok.stderr)
        self.assertIn('BRAX_PBR_INTEGRITY checkpoint verified', ok.stdout)
        self.assertEqual((dest/tex).read_bytes(), self.raw[:90000])
        self.assertEqual((dest/'mistrzowie-swiat-przywrocony.txt').read_text().strip(), 'd'*40)

    def test_recovers_lost_pointer_only_from_same_key(self):
        (self.project/'mistrzowie-czesc-1.json').write_text('{}')
        result = self.world('save', self.project, 'lose_manifest')
        self.assertNotEqual(result.returncode, 0)
        self.assertFalse(list(self.remote.glob('*.sha256')))
        backup, = self.remote.glob('*.index')
        other = backup.with_name(backup.name.replace('b'*32, 'a'*32))
        backup.rename(other)
        dest = self.root/'restored'
        dest.mkdir()
        self.assertIn('no saved world', self.world('restore', dest).stdout)
        self.assertFalse(list(dest.iterdir()))
        backup.write_bytes(other.read_bytes())
        result = self.world('restore', dest)
        self.assertIn('recovered manifest', result.stdout, result.stderr)
        self.assertIn('restored PARTIAL', result.stdout)
        self.assertEqual((dest/'Assets/PlayableGenerated/ok.unity').read_bytes(), self.raw)


    def test_full_index_survives_lost_pointer_on_runner(self):
        tex = 'Assets/PlayableGenerated/Mistrzowie/Textures/floor.png'
        (self.project/tex).parent.mkdir(parents=True)
        (self.project/tex).write_bytes(self.raw[:90000])
        (self.project/(tex+'.meta')).write_text('guid: ' + 'a'*32 + '\n')
        (self.project/'mistrzowie-swiat-pbr-expected.txt').write_text(tex+'\n')
        (self.project/'mistrzowie-swiat-gotowy.txt').write_text('d'*40+'\n')
        result = self.world('save', self.project, 'lose_manifest', runner=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertFalse(list(self.remote.glob('*.sha256')))
        backup, = self.remote.glob('*-full-*.index')
        dest = self.root/'restored'
        dest.mkdir()
        other = backup.with_name(backup.name.replace('b'*32, 'a'*32))
        backup.rename(other)
        self.assertIn('no saved world', self.world('restore', dest, runner=True).stdout)
        self.assertFalse(list(dest.iterdir()))
        backup.write_bytes(other.read_bytes())
        result = self.world('restore', dest, runner=True)
        self.assertIn('recovered manifest', result.stdout, result.stderr)
        self.assertIn('BRAX_PBR_INTEGRITY checkpoint verified', result.stdout)
        self.assertEqual((dest/tex).read_bytes(), self.raw[:90000])
        self.assertFalse((dest/'mistrzowie-swiat-czesciowy-przywrocony.txt').exists())

    def test_runner_prefers_completed_full_index_to_earlier_partial(self):
        (self.project/'mistrzowie-czesc-1.json').write_text('{}')
        initial = self.world('save', self.project, runner=True)
        self.assertEqual(initial.returncode, 0, initial.stderr)
        old, = self.remote.glob('*.sha256')
        saved = old.read_bytes()
        tex = 'Assets/PlayableGenerated/Mistrzowie/Textures/final.png'
        (self.project/tex).parent.mkdir(parents=True)
        (self.project/tex).write_bytes(self.raw[:90000])
        (self.project/(tex+'.meta')).write_text('guid: ' + 'c'*32 + '\n')
        (self.project/'mistrzowie-swiat-pbr-expected.txt').write_text(tex+'\n')
        (self.project/'mistrzowie-swiat-gotowy.txt').write_text('d'*40+'\n')
        self.assertNotEqual(self.world('save', self.project, 'lose_manifest', runner=True).returncode, 0)
        dest = self.root/'restored'
        dest.mkdir()
        result = self.world('restore', dest, runner=True)
        self.assertIn('BRAX_PBR_INTEGRITY checkpoint verified', result.stdout, result.stderr)
        self.assertEqual((dest/tex).read_bytes(), self.raw[:90000])
        self.assertEqual(old.read_bytes(), saved)

    def test_partial_replays_deletions_without_removing_unrelated_files(self):
        (self.project/'mistrzowie-czesc-1.json').write_text('{}')
        (self.root/'before').write_text('Assets/../outside.txt\nAssets/link/preserved.txt\nAssets/old.txt\n')
        r = self.world('save', self.project, runner=True)
        self.assertEqual(r.returncode, 0, r.stderr)
        dest = self.root/'restored'
        (dest/'Assets').mkdir(parents=True)
        (dest/'outside.txt').write_text('outside')
        (self.root/'preserved.txt').write_text('untouched')
        (dest/'Assets/link').symlink_to(self.root, target_is_directory=True)
        (dest/'Assets/old.txt').write_text('removed in the first step')
        (dest/'Assets/keep.txt').write_text('keep')
        restored = self.world('restore', dest, runner=True)
        self.assertIn('restored PARTIAL', restored.stdout, restored.stderr)
        self.assertEqual((dest/'Assets/keep.txt').read_text(), 'keep')
        self.assertFalse((dest/'Assets/old.txt').exists())
        self.assertEqual((dest/'outside.txt').read_text(), 'outside')
        self.assertEqual((self.root/'preserved.txt').read_text(), 'untouched')
