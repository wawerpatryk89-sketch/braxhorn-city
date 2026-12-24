"""18.12.2026: a full APK build continues from the last saved stage after a pipeline fix, and no
stage after a skipped optional one is silently skipped (#124: green, no APK, everything after the
player skipped because mm-city4 was not needed)."""
import contextlib
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import tempfile
import unittest
from unittest.mock import patch

import yaml
import ci_machines as m
from test_checkpoint_118 import fixture, SOURCE
from test_ci_machines import LocalStore

ROOT = Path(__file__).resolve().parents[2]
WORKFLOW = (ROOT/'.github/workflows/mistrzowie-apk.yml').read_text()
JOBS = yaml.safe_load(WORKFLOW)['jobs']
VALUES = {'inputs': dict(etap='apk', pelne_zapisy=True, wznow_po_110=False, recovery_run='', commit='f'*40),
          'github': dict(event_name='workflow_dispatch', ref='refs/heads/gpt/miasto-mistrzow-kasyno-t11-20261105')}
STAGE_JOBS = ['mm-import', 'mm-city', 'mm-city2', 'mm-city3', 'mm-city4', 'mm-player', 'mm-shadows',
              'mm-grass', 'mm-world', 'mm-data', 'mm-delivery', 'mm-android']
AFTER_PLAYER = ['mm-shadows', 'mm-grass', 'mm-world', 'mm-data', 'mm-delivery', 'mm-android']


def needs(job):
    n = job.get('needs', [])
    return [n] if isinstance(n, str) else list(n)


def evaluate(expression, context, ok, failed):
    def replace(match):
        current = context
        for key in match.group().split('.'):
            current = current.get(key, '') if isinstance(current, dict) else ''
        return repr(current)
    e = ' '.join(str(expression).split()).strip().removeprefix('${{').removesuffix('}}').strip()
    e = re.sub(r'\b(?:needs|inputs|github)(?:\.[A-Za-z0-9_-]+)+', replace, e)
    e = e.replace('&&', ' and ').replace('||', ' or ')
    e = re.sub(r'!(?!=)', ' not ', e)
    return bool(eval(e, {'__builtins__': {}}, {'success': lambda: ok, 'failure': lambda: failed,
                                              'cancelled': lambda: False, 'always': lambda: True,
                                              'startsWith': lambda a, b: str(a).startswith(b),
                                              'true': True, 'false': False}))


def simulate(jobs, forced, outcome, outputs):
    """GitHub's job rules: without a status function, `if` is `success() && (...)`, and success()
    is false when ANY job earlier in the chain (also indirectly) was skipped or failed."""
    state = {j: dict(result=r, outputs={}) for j, r in forced.items()}
    pending = [j for j in jobs if j not in state]

    def ancestors(j, seen=None):
        seen = set() if seen is None else seen
        for n in needs(jobs[j]) if j in jobs else []:
            if n not in seen:
                seen.add(n)
                ancestors(n, seen)
        return seen

    while pending:
        j = next(j for j in pending if all(n in state for n in needs(jobs[j])))
        pending.remove(j)
        chain = ancestors(j)
        ok = all(state[a]['result'] == 'success' for a in chain)
        failed = any(state[a]['result'] == 'failure' for a in chain)
        context = dict(VALUES, needs={n: state[n] for n in needs(jobs[j])})
        condition = jobs[j].get('if')
        if condition is None:
            run = ok
        else:
            explicit = re.search(r'\b(success|failure|cancelled|always)\(\)', str(condition))
            run = evaluate(condition, context, ok, failed) and (bool(explicit) or ok)
        state[j] = dict(result=outcome.get(j, 'success'), outputs=outputs.get(j, {})) if run else dict(result='skipped', outputs={})
    return {j: s['result'] for j, s in state.items()}


FORCED = {'source-tests': 'success', 'exploration-apk': 'skipped', 'prepare-part1': 'skipped', 'prepare-player': 'skipped'}
SIMULATED = {j: JOBS[j] for j in ['mm-zapisy', *STAGE_JOBS, 'package-exported-android', 'mm-wynik']}
CITY_IN_THREE_PARTS = {'mm-city': {'complete': 'false'}, 'mm-city2': {'complete': 'false'},
                       'mm-city3': {'complete': 'true'}, 'mm-android': {'gradle_uploaded': '1'}}


class JobGraph(unittest.TestCase):
    def test_simulator_reproduces_the_124_skip(self):
        old = {'mm-city3': {'needs': 'mm-city2'}, 'mm-city4': {'needs': 'mm-city3', 'if': "${{ needs.mm-city3.outputs.complete == 'false' }}"},
               'mm-player': {'needs': ['mm-city3', 'mm-city4'], 'if': "${{ !cancelled() && !failure() && needs.mm-city3.outputs.complete == 'true' }}"},
               'mm-shadows': {'needs': 'mm-player'}}
        result = simulate(old, {'mm-city2': 'success'}, {}, {'mm-city3': {'complete': 'true'}})
        self.assertEqual((result['mm-city4'], result['mm-player'], result['mm-shadows']), ('skipped', 'success', 'skipped'))

    def test_resume_after_124_reaches_the_apk(self):
        outputs = dict(CITY_IN_THREE_PARTS, **{'mm-zapisy': {'baza': SOURCE, 'import': 'true'}})
        result = simulate(SIMULATED, FORCED, {}, outputs)
        self.assertEqual(result['mm-import'], 'skipped')
        self.assertEqual(result['mm-city4'], 'skipped')
        for job in ['mm-city', 'mm-city2', 'mm-city3', 'mm-player', *AFTER_PLAYER, 'package-exported-android', 'mm-wynik']:
            self.assertEqual(result[job], 'success', job)

    def test_fresh_game_version_builds_every_stage(self):
        outputs = dict(CITY_IN_THREE_PARTS, **{'mm-zapisy': {'baza': SOURCE, 'import': 'false'}})
        result = simulate(SIMULATED, FORCED, {}, outputs)
        for job in ['mm-import', 'mm-city', 'mm-player', *AFTER_PLAYER, 'package-exported-android']:
            self.assertEqual(result[job], 'success', job)

    def test_failed_stage_stops_the_chain_and_turns_the_run_red(self):
        outputs = dict(CITY_IN_THREE_PARTS, **{'mm-zapisy': {'baza': SOURCE, 'import': 'true'}})
        result = simulate(SIMULATED, FORCED, {'mm-grass': 'failure'}, outputs)
        for job in ['mm-world', 'mm-data', 'mm-delivery', 'mm-android', 'package-exported-android']:
            self.assertEqual(result[job], 'skipped', job)
        self.assertEqual(result['mm-wynik'], 'success')  # runs, and its check fails the run

    def test_every_stage_gets_the_chain_from_one_decision(self):
        for job in STAGE_JOBS:
            self.assertIn('mm-zapisy', needs(JOBS[job]), job)
            self.assertEqual(JOBS[job]['env']['MM_ZAPISY'], '${{ needs.mm-zapisy.outputs.baza }}', job)
        ids = [s.get('id') for s in JOBS['mm-zapisy']['steps']]
        self.assertEqual(ids, ['selected', 'zapisy'])
        flat = lambda s: ' '.join(s.split())
        self.assertEqual(flat(JOBS['mm-zapisy']['if']),
                         flat(JOBS['mm-import']['if']).replace(" && needs.mm-zapisy.outputs.import != 'true'", ''))
        # The save tool is pipeline, not game: a fix of it keeps the saved chain.
        self.assertTrue("'unity-tools/mistrzowie/ci_machines.py'," in WORKFLOW)
        for name in ('unity-tools/mistrzowie/ci_tylko_apk.py', 'unity-tools/mistrzowie/ci_dane_pamiec.cs', 'AGENTS.md', 'CLAUDE.md'):
            self.assertTrue("'"+name+"'," in WORKFLOW, name)
        self.assertFalse('test "$SOURCE_SHA" = "$GITHUB_SHA"' in WORKFLOW)
        wynik = JOBS['mm-wynik']['steps'][0]['run']
        self.assertIn('test "$APK" = success', wynik)


class Chain(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.r = LocalStore(self.root)
        self.project = self.root/'unity-city'
        self.out = self.root/'outputs'
        self.enterContext(contextlib.chdir(self.root))
        self.enterContext(patch.dict(os.environ, dict(GITHUB_SHA='f'*40, SOURCE_SHA=SOURCE, MM_ZAPISY=SOURCE,
            GITHUB_REPOSITORY=self.r.repo, KLUCZ='test-local-transport', GITHUB_RUN_ID='111',
            GITHUB_RUN_ATTEMPT='1', MM_PART_BYTES='384', GITHUB_OUTPUT=str(self.out), RUNNER_TEMP=str(self.root))))
        for name, value in {'mistrzowie.source-commit': SOURCE, 'mistrzowie-import-gotowy.txt': SOURCE,
                            'ProjectSettings/ProjectVersion.txt': 'm_EditorVersion: '+m.UNITY,
                            'Assets/start.cs': '//', 'Packages/manifest.json': '{}', 'Library/SourceAssetDB': '1',
                            'Library/ArtifactDB': '1', 'Library/Artifacts/a': '1', 'content-mode.txt': '1',
                            'content-patch.json': '1', 'braxhorn.versioncode': '1'}.items():
            p = self.project/name
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_text(value)

    def fresh(self):
        shutil.rmtree(self.project)
        shutil.rmtree(self.r.tmp)
        self.r.tmp.mkdir()
        self.out.unlink(missing_ok=True)

    def test_pipeline_fix_continues_the_last_saved_stage(self):
        m.save('import', self.r)
        fixture(self.project, True)
        m.save('city', self.r)
        self.fresh()
        # New workflow commit and run, same game: nothing saved is built again.
        with patch.dict(os.environ, GITHUB_SHA='e'*40, GITHUB_RUN_ID='222'):
            for stage in ('import', 'city'):
                m.prepare(stage, self.r)
            self.assertEqual(self.out.read_text().count('saved=true'), 2)
            self.assertFalse(self.project.exists())
            m.prepare('player', self.r)
            self.assertIn('saved=false', self.out.read_text())
            self.assertEqual((self.project/'mistrzowie.source-commit').read_text(), SOURCE)

    def test_other_game_version_never_reads_these_saves(self):
        m.save('import', self.r)
        with patch.dict(os.environ, SOURCE_SHA='1'*40, MM_ZAPISY='1'*40), self.assertRaisesRegex(RuntimeError, 'wrong index'):
            m.read_index(self.r.store/'import.json', 'import')
        with patch.dict(os.environ, GITHUB_SHA='e'*40):
            self.assertEqual(m.Remote().tag, 'mistrzowie-etapy-'+SOURCE)
        with patch.dict(os.environ, MM_ZAPISY='2'*40):
            self.assertEqual(m.Remote().tag, 'mistrzowie-etapy-'+'2'*40)

    def test_saves_signed_before_18_12_keep_their_identity(self):
        # #124 (and every save before 18.12) signed workflow=GITHUB_SHA, equal to the game commit.
        self.assertEqual(m.identity(), dict(source=SOURCE, workflow=SOURCE, unity=m.UNITY, repository=self.r.repo))

    def test_phase_batches_follow_the_chain_and_the_pinned_script_is_untouched(self):
        script = ROOT/'unity-tools/mistrzowie/ci_phase_store.sh'
        self.assertEqual(hashlib.sha256(script.read_bytes()).hexdigest(),
                         '1ae02a68faeb45fdebc24461cbb670ade7a1bc5ac1ac6729217b770007499585')
        self.assertIn('1ae02a68faeb45fdebc24461cbb670ade7a1bc5ac1ac6729217b770007499585  mm-phases.sh', WORKFLOW)
        m.save('import', self.r)
        fixture(self.project, True)
        m.save('city', self.r)
        self.fresh()
        m.prepare('player', self.r)
        for marker in ('gracz',):
            path = 'mistrzowie-'+marker+'.json'
            (self.project/path).write_text(json.dumps(dict(sourceCommit=SOURCE, unity=m.UNITY, status=path)))
        for name in ['Mistrzowie_Explore.unity', 'Mistrzowie_Explore.unity.meta']:
            p = self.project/m.SCENES/name
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_text(name)
        m.save('player', self.r)
        self.fresh()
        with patch.dict(os.environ, GITHUB_SHA='e'*40):
            m.prepare('shadows', self.r)
        copy = (self.root/'mm-phases.sh').read_text()
        self.assertIn('stem="mm-phase-'+SOURCE+'-$base"', copy)
        self.assertIn('tag='+self.r.tag+'\n', copy)


class DiskRoom(unittest.TestCase):
    """19.12.2026: #125 lost its data stage to a full disk (25 GiB free when Unity started)."""

    def steps(self, name):
        return [s.get('name', '') for s in JOBS[name]['steps']]

    def test_reserve_swap_is_released_after_restore_and_before_work(self):
        for job, work in [('mm-data', 'Unity · data'), ('mm-android', 'Unity · android'),
                          ('mm-delivery', 'Pliki danych gry obok APK - kontrola sum')]:
            names = self.steps(job)
            room = names.index('Zwolnij rezerwową pamięć wymiany i sprawdź miejsce przed pracą')
            self.assertEqual(names[room - 1], 'Sprawdź zapis i odtwórz poprzedni etap', job)
            self.assertLess(room, names.index(work), job)
        room = next(s for s in JOBS['mm-data']['steps'] if s.get('name', '').startswith('Zwolnij rezerwową'))
        self.assertEqual(room['if'], "${{ steps.phases.outputs.saved == 'false' }}")
        script = room['run']
        # The primary swap is never touched, only the reserve, and only after the primary is confirmed active.
        self.assertLess(script.index('grep -Fx /swapfile-mistrzowie'), script.index('swapoff /swapfile-mistrzowie-reserve'))
        self.assertNotIn('swapoff /swapfile-mistrzowie\n', script)
        self.assertNotIn('swapoff -a', script)
        self.assertIn('data) need=50', script)
        # 23.12 (#141): what no step uses goes before the measurement, and the tools of the later steps are checked at once.
        self.assertLess(script.index('/usr/lib/llvm-14'), script.index('command -v "$tool"'))
        self.assertLess(script.index('command -v "$tool"'), script.index('BRAX_MM_DISK_BEFORE_WORK'))
        for kept in ('/usr/lib/jvm', 'android/sdk', '/usr/bin'):
            self.assertNotIn(kept, script)
        self.assertIn('android) need=30', script)

    def test_unity_image_and_caches_go_before_the_save_and_the_export_pack(self):
        names = self.steps('mm-data')
        free = names.index('Zwolnij obraz Unity i pamięć podręczną budowania przed zapisem')
        self.assertEqual(names[free - 1], 'Unity · data')
        self.assertEqual(names[free + 1], 'Sprawdź sceny, zaszyfruj i potwierdź zapis poza maszyną')
        names = self.steps('mm-android')
        free = names.index('Zwolnij obraz Unity i pamięć podręczną budowania przed zapisem')
        self.assertEqual(names[free - 1], 'Unity · android')
        self.assertEqual(names[free + 1], 'Check and encrypt the exported Android project')
        step = next(s for s in JOBS['mm-data']['steps'] if s.get('name', '').startswith('Zwolnij obraz Unity'))
        self.assertIn("steps.unity_build.outcome == 'success'", step['if'])
        # Never the project's own data or the imported assets.
        for kept in ('Library/Artifacts', 'Library/ArtifactDB', 'Library/SourceAssetDB', 'Assets', 'ServerData'):
            self.assertNotIn(kept, step['run'])

    def test_build_cache_is_never_saved(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        root = Path(temp.name)
        store = LocalStore(root)
        project = root/'unity-city'
        self.enterContext(contextlib.chdir(root))
        self.enterContext(patch.dict(os.environ, dict(GITHUB_SHA='f'*40, SOURCE_SHA=SOURCE, MM_ZAPISY=SOURCE,
            GITHUB_REPOSITORY=store.repo, KLUCZ='test-local-transport', GITHUB_RUN_ID='111', GITHUB_RUN_ATTEMPT='1',
            MM_PART_BYTES='4096', GITHUB_OUTPUT=str(root/'out'), RUNNER_TEMP=str(root))))
        for name, value in {'mistrzowie.source-commit': SOURCE, 'mistrzowie-import-gotowy.txt': SOURCE,
                            'ProjectSettings/ProjectVersion.txt': 'm_EditorVersion: '+m.UNITY, 'Assets/start.cs': '//',
                            'Packages/manifest.json': '{}', 'Library/SourceAssetDB': '1', 'Library/ArtifactDB': '1',
                            'Library/Artifacts/a': '1', 'Library/BuildCache/big': 'x'*5000, 'content-mode.txt': '1',
                            'content-patch.json': '1', 'braxhorn.versioncode': '1'}.items():
            p = project/name
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_text(value)
        m.save('import', store)
        shutil.rmtree(project)
        shutil.rmtree(store.tmp)
        store.tmp.mkdir()
        m.prepare('city', store)
        self.assertEqual((project/'Library/Artifacts/a').read_text(), '1')
        self.assertFalse((project/'Library/BuildCache').exists())


if __name__ == '__main__':
    unittest.main()
