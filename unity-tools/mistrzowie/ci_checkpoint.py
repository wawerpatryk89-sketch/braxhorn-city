#!/usr/bin/env python3
"""Validate a serialized part-1 checkpoint without opening or changing Unity assets."""
import argparse
import json
import os
from pathlib import Path
import re
import sys


UNITY = '6000.0.85f2'
SCENE = Path('Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Foundation.unity')
COMPLETE = 'STAGE_1_PART_1_OF_2_CITY_THROUGH_T03_SAVED_PART_2_IN_THE_NEXT_UNITY_PROCESS'
PARTIAL = 'STAGE_1_PART_1_STOPPED_BY_THE_MEMORY_GUARD_WORLD_SAVED_PART_2_FINISHES_IT'


class InvalidCheckpoint(ValueError):
    pass


def require(condition, reason):
    if not condition:
        raise InvalidCheckpoint(reason)


def read_object(path):
    try:
        value = json.loads(path.read_text(encoding='utf-8-sig'))
    except (OSError, ValueError) as error:
        raise InvalidCheckpoint(f'{path.name}: unreadable JSON ({type(error).__name__})') from error
    require(isinstance(value, dict), f'{path.name}: expected object')
    return value


def report(value, source, name):
    require(isinstance(value, str) and bool(value), f'{name}: missing serialized report')
    try:
        result = json.loads(value)
    except ValueError as error:
        raise InvalidCheckpoint(f'{name}: invalid serialized report') from error
    require(isinstance(result, dict), f'{name}: report is not an object')
    require(result.get('sourceCommit') == source, f'{name}: report source mismatch')
    require(result.get('unity') == UNITY, f'{name}: report Unity mismatch')
    require(not result.get('errors'), f'{name}: report contains errors')
    return result


def validate(project, source, require_restored=False, require_complete=False):
    project = Path(project)
    require(re.fullmatch(r'[0-9a-f]{40}', source) is not None, 'invalid expected source SHA')
    if require_restored:
        marker = project / 'mistrzowie-swiat-czesciowy-przywrocony.txt'
        try:
            actual = marker.read_text(encoding='utf-8-sig').strip()
        except OSError as error:
            raise InvalidCheckpoint('missing restored partial-world marker') from error
        require(actual == source, 'restored partial-world source mismatch')

    checkpoint = read_object(project / 'mistrzowie-czesc-1.json')
    require(checkpoint.get('commit') == source, 'part-1 source mismatch')
    partial = checkpoint.get('niedokonczona')
    require(type(partial) is bool, 'missing or invalid niedokonczona flag')
    saved_report = report(checkpoint.get('raport'), source, 'part-1')
    require(saved_report.get('status') == (PARTIAL if partial else COMPLETE), 'part-1 status/flag mismatch')

    scene = project / SCENE
    require(scene.is_file() and scene.stat().st_size > 0, 'missing saved Foundation scene')
    meta = scene.with_suffix('.unity.meta')
    require(meta.is_file(), 'missing Foundation scene GUID')
    require(re.search(r'^guid: [0-9a-f]{32}\s*$', meta.read_text(), re.M) is not None,
            'invalid Foundation scene GUID')

    progress_file = project / 'mistrzowie-postep.json'
    # Older complete checkpoints do not require the resume journal; an unfinished
    # checkpoint must satisfy the same conditions as BraxChampionsPostep.Wczytaj.
    steps = []
    if partial or progress_file.exists() or source == '3b21b16c199a5ba8517770c68b175808e327173c':
        progress = read_object(progress_file)
        require(progress.get('commit') == source, 'progress source mismatch')
        steps = progress.get('kroki')
        require(isinstance(steps, list) and len(steps) > 0, 'no completed progress steps')
        require(all(isinstance(step, str) and bool(step.strip()) for step in steps), 'invalid progress steps')
        require(len(set(steps)) == len(steps), 'duplicate progress steps')
        require(progress.get('czesc1Gotowa') is (not partial), 'progress and part-1 completion disagree')
        report(progress.get('raport'), source, 'progress')
        keys, values = progress.get('klucze'), progress.get('wartosci')
        require(isinstance(keys, list) and isinstance(values, list) and len(keys) == len(values),
                'progress counter arrays disagree')
        require(all(isinstance(key, str) for key in keys) and len(set(keys)) == len(keys),
                'invalid progress counter keys')
        require(all(type(value) is int for value in values), 'invalid progress counter values')

    require(not require_complete or not partial,
            'BRAX_PART1_NOT_COMPLETE: saved progress is resumable; player must wait')
    return {'source': source, 'complete': not partial, 'completed_steps': len(steps),
            'scene': str(SCENE), 'status': saved_report['status']}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--project', type=Path, default=Path('unity-city'))
    parser.add_argument('--source', default=os.environ.get('SOURCE_SHA', ''))
    parser.add_argument('--require-restored', action='store_true')
    parser.add_argument('--require-complete', action='store_true')
    parser.add_argument('--github-output', type=Path)
    args = parser.parse_args()
    try:
        result = validate(args.project, args.source, args.require_restored, args.require_complete)
    except (InvalidCheckpoint, OSError, UnicodeError) as error:
        print(f'BRAX_PART1_CHECKPOINT_INVALID: {error}', file=sys.stderr)
        return 1
    if args.github_output:
        with args.github_output.open('a', encoding='utf-8') as output:
            output.write('czesc1_zapisana=true\n')
            output.write('czesc1_gotowa=' + str(result['complete']).lower() + '\n')
            output.write(f"czesc1_kroki={result['completed_steps']}\n")
    print('BRAX_PART1_CHECKPOINT_VERIFIED ' + json.dumps(result, sort_keys=True))
    return 0


if __name__ == '__main__':
    sys.exit(main())
