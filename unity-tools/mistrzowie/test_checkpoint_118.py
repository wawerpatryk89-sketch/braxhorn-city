"""Exercise #118 checkpoint validation and the actual workflow decision expressions."""
import importlib.util
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import unittest

import yaml


ROOT = Path(__file__).resolve().parents[2]
HELPER = Path(__file__).with_name('ci_checkpoint.py')
SOURCE = '3b21b16c199a5ba8517770c68b175808e327173c'
spec = importlib.util.spec_from_file_location('checkpoint', HELPER)
checkpoint = importlib.util.module_from_spec(spec)
spec.loader.exec_module(checkpoint)
WORKFLOW = yaml.safe_load((ROOT / '.github/workflows/mistrzowie-apk.yml').read_text())


def fixture(project, complete=False):
    scene = project / checkpoint.SCENE
    scene.parent.mkdir(parents=True, exist_ok=True)
    scene.write_text('%YAML 1.1\n--- !u!1 &1\nGameObject:\n  m_Name: saved world\n')
    scene.with_suffix('.unity.meta').write_text('fileFormatVersion: 2\nguid: ' + 'a' * 32 + '\n')
    report = {'sourceCommit': SOURCE, 'unity': checkpoint.UNITY,
              'status': checkpoint.COMPLETE if complete else checkpoint.PARTIAL}
    saved = {'commit': SOURCE, 'raport': json.dumps(report), 'niedokonczona': not complete}
    progress = {'commit': SOURCE, 'raport': json.dumps(report),
                'kroki': ['fundament', 'infrastruktura'], 'czesc1Gotowa': complete,
                'klucze': ['buildings'], 'wartosci': [16]}
    (project / 'mistrzowie-czesc-1.json').write_text(json.dumps(saved))
    (project / 'mistrzowie-postep.json').write_text(json.dumps(progress))
    (project / 'mistrzowie-swiat-czesciowy-przywrocony.txt').write_text(SOURCE + '\n')


def decision(expression, values):
    """Evaluate these workflow predicates, using GitHub's empty missing outputs."""
    def replace(match):
        current = values
        for key in match.group().split('.'):
            current = current.get(key, '') if isinstance(current, dict) else ''
        return repr(current)
    expression = expression.strip().removeprefix('${{').removesuffix('}}').strip()
    expression = re.sub(r'\b(?:steps|needs|inputs|github)(?:\.[A-Za-z0-9_-]+)+', replace, expression)
    expression = expression.replace('&&', ' and ').replace('||', ' or ')
    expression = re.sub(r'!(?!=)', ' not ', expression)
    return bool(eval(expression, {'__builtins__': {}},
                     {'success': lambda: True, 'cancelled': lambda: False,
                      'contains': lambda collection, value: value in collection,
                      'fromJSON': json.loads, 'true': True, 'false': False}))


class Checkpoint118(unittest.TestCase):
    def test_partial_bom_is_resumable_and_outputs_do_not_claim_completion(self):
        with tempfile.TemporaryDirectory() as tmp:
            project = Path(tmp)
            fixture(project)
            state = project / 'mistrzowie-czesc-1.json'
            state.write_bytes(b'\xef\xbb\xbf' + state.read_bytes())
            output = project / 'output'
            result = subprocess.run(['python3', str(HELPER), '--project', str(project),
                '--source', SOURCE, '--require-restored', '--github-output', str(output)],
                capture_output=True, text=True)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertEqual(output.read_text(), 'czesc1_zapisana=true\nczesc1_gotowa=false\nczesc1_kroki=2\n')

    def test_complete_checkpoint_is_accepted_without_changing_any_source(self):
        with tempfile.TemporaryDirectory() as tmp:
            project = Path(tmp)
            fixture(project, True)
            before = {str(p): p.read_bytes() for p in project.rglob('*') if p.is_file()}
            result = checkpoint.validate(project, SOURCE, True, True)
            self.assertTrue(result['complete'])
            self.assertEqual(before, {str(p): p.read_bytes() for p in project.rglob('*') if p.is_file()})

    def test_partial_cannot_start_player_even_if_unity_returned_success(self):
        with tempfile.TemporaryDirectory() as tmp:
            project = Path(tmp)
            fixture(project)
            output = project / 'output'
            result = subprocess.run(['python3', str(HELPER), '--project', str(project),
                '--source', SOURCE, '--require-complete', '--github-output', str(output)],
                capture_output=True, text=True)
            self.assertNotEqual(result.returncode, 0)
            self.assertIn('BRAX_PART1_NOT_COMPLETE', result.stderr)
            self.assertFalse(output.exists())

    def test_wrong_missing_and_inconsistent_state_fail_before_unity(self):
        cases = [
            ('mistrzowie-czesc-1.json', 'commit', 'b' * 40),
            ('mistrzowie-czesc-1.json', 'niedokonczona', 'false'),
            ('mistrzowie-czesc-1.json', 'raport', json.dumps({'sourceCommit': 'b' * 40, 'unity': checkpoint.UNITY})),
            ('mistrzowie-postep.json', 'commit', 'b' * 40),
            ('mistrzowie-postep.json', 'czesc1Gotowa', True),
            ('mistrzowie-postep.json', 'kroki', []),
            ('mistrzowie-postep.json', 'kroki', ['fundament', 'fundament']),
            ('mistrzowie-postep.json', 'wartosci', []),
            ('mistrzowie-postep.json', 'raport', '{'),
        ]
        for name, field, value in cases:
            with self.subTest(file=name, field=field), tempfile.TemporaryDirectory() as tmp:
                project = Path(tmp)
                fixture(project)
                path = project / name
                data = json.loads(path.read_text()); data[field] = value
                path.write_text(json.dumps(data))
                with self.assertRaises(checkpoint.InvalidCheckpoint):
                    checkpoint.validate(project, SOURCE, True)
        for missing in ['mistrzowie-postep.json', str(checkpoint.SCENE), str(checkpoint.SCENE) + '.meta']:
            with self.subTest(missing=missing), tempfile.TemporaryDirectory() as tmp:
                project = Path(tmp)
                fixture(project)
                (project / missing).unlink()
                with self.assertRaises(checkpoint.InvalidCheckpoint):
                    checkpoint.validate(project, SOURCE, True)

    def test_applied_part1_and_player_deltas_never_restart_the_world(self):
        steps = WORKFLOW['jobs']['exploration-apk']['steps']
        condition = next(step['if'] for step in steps if step.get('id') == 'unity_build')
        base = {'world_restore': {'outputs': {'czesc1_gotowa': 'false', 'czesc1_zapisana': 'true'}}}
        for step, output in [('phases', 'czesc1'), ('phases', 'gracz'), ('part1_ready', 'ready')]:
            with self.subTest(step=step, output=output):
                context = {'steps': dict(base, **{step: {'outputs': {output: 'true'}}})}
                self.assertFalse(decision(condition, context))
        # A full restored world still runs the existing APK-only entrypoint.
        self.assertTrue(decision(condition, {'steps': {'world_restore': {'outputs': {'restored': 'true'}}}}))

    def test_failed_part1_job_cannot_fall_through_a_skipped_player(self):
        condition = WORKFLOW['jobs']['exploration-apk']['if']
        for part1, player, allowed in [('failure', 'skipped', False), ('cancelled', 'skipped', False),
                                     ('success', 'success', True), ('skipped', 'skipped', True)]:
            with self.subTest(part1=part1, player=player):
                context = {'needs': {'source-tests': {'result': 'success'}, 'prepare-part1': {'result': part1}, 'prepare-player': {'result': player}},
                           'github': {'event_name': 'workflow_dispatch'}, 'inputs': {'etap': 'apk'}}
                self.assertEqual(decision(condition, context), allowed)

    def test_initial_partial_state_does_not_block_verified_full_world_handoff(self):
        condition = WORKFLOW['jobs']['exploration-apk']['outputs']['full_world_saved']
        values = {'steps': {'world_restore': {'outputs': {'czesc1_gotowa': 'false'}},
            'verify_world': {'outcome': 'success'}, 'etap': {'outputs': {'etap1': 'true'}},
            'world_save': {'outcome': 'success'}, 'library_store': {'outcome': 'success'}}}
        self.assertTrue(decision(condition, values))
        values['steps']['world_save']['outcome'] = 'failure'
        self.assertFalse(decision(condition, values))


if __name__ == '__main__':
    unittest.main()
