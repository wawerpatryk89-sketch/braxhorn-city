"""Miasto Mistrzów - only the APK, on the saved data of the last game version (owner 19.12.2026 20:06-20:08: a fix of
the game must not mean another 20 hours of building).

A full build saves every stage under the game commit (MM_ZAPISY, ci_machines.chain). A fix of code that only runs on
the phone - an existing script directly in unity-city/Assets/Claude or unity-city/Assets/Mistrzowie, modified, never added,
removed or renamed - changes neither the world nor the data built from it. So the APK is rebuilt on the saved data stage:
nothing of the world is built again, and the data files already on the phone stay valid (the same base). Anything else
(models, scenes, editor code, project settings, new or removed files) is refused here and needs the normal build.

    ci_tylko_apk.py baza     (mm-zapisy)  the newest first-parent ancestor of GITHUB_SHA with a saved data stage;
                                          every changed file checked; prints that commit
    ci_tylko_apk.py naloz    (mm-android, after the restore)  writes the changed scripts of POPRAWKI into unity-city

Never starts Unity, a build or a workflow."""
import hashlib
import json
import os
import re
import subprocess
import sys
from pathlib import Path

# The pipeline's own files (as tylko_workflow in mistrzowie-apk.yml): they never change the game.
PIPELINE = {'.github/workflows/mistrzowie-apk.yml', 'unity-tools/mistrzowie/ci_czesc2.patch',
            'unity-tools/mistrzowie/ci_phase_store.sh', 'unity-tools/mistrzowie/ci_checkpoint.py',
            'unity-tools/mistrzowie/ci_machines.py', 'unity-tools/mistrzowie/ci_tylko_apk.py',
            'unity-tools/mistrzowie/ci_dane_pamiec.cs', 'unity-tools/mistrzowie/ci_straznik.sh', 'AGENTS.md', 'CLAUDE.md', 'ZASADA-1-BUDOWA-I-WAGA.md'}
DOKUMENT = re.compile(r'docs/.+\.md')
TEST = re.compile(r'unity-tools/mistrzowie/test_[a-z0-9_]+\.py')
# Code that runs on the phone only: scripts directly in these folders (the editor's code lives in Assets/Editor).
KOD = re.compile(r'unity-city/Assets/(?:Claude|Mistrzowie)/[A-Za-z0-9_]+\.cs')
GLEBOKOSC = 40
# the save of the data stage (ci_machines.index_name('data')); this file also runs alone, without ci_machines beside it
DANE = 'data-r2.json'
PROJEKT = Path('unity-city')


def gh(*args, raw=False):
    r = subprocess.run(['gh', *args], capture_output=True, text=not raw)
    if r.returncode != 0:
        err = r.stderr if isinstance(r.stderr, str) else r.stderr.decode(errors='replace')
        raise RuntimeError('gh ' + ' '.join(args[:2]) + ': ' + err.strip()[-300:])
    return r.stdout


def rodzaj(name, status):
    """'ci' - the pipeline's own file; 'kod' - a modified script that runs on the phone; None - needs the full build"""
    if name in PIPELINE or TEST.fullmatch(name) or DOKUMENT.fullmatch(name):
        return 'ci'
    if status == 'modified' and KOD.fullmatch(name):
        return 'kod'
    return None


def zapisane(repo, sha):
    """names of the uploaded assets of sha's save chain; empty when it has none (404); any other error stops"""
    r = subprocess.run(['gh', 'api', f'repos/{repo}/releases/tags/mistrzowie-etapy-{sha}', '--jq', '.id'],
                       capture_output=True, text=True)
    if r.returncode != 0:
        if 'HTTP 404' in r.stderr:
            return set()
        raise RuntimeError('BRAX_MM_TYLKO_APK no answer from GitHub about ' + sha + ': ' + r.stderr.strip()[-300:])
    rid = r.stdout.strip()
    if not rid.isdigit():
        raise RuntimeError('BRAX_MM_TYLKO_APK bad release id ' + rid)
    rows = gh('api', '--paginate', f'repos/{repo}/releases/{rid}/assets?per_page=100',
              '--jq', '.[] | select(.state=="uploaded") | .name')
    return set(rows.split())


def baza(repo, head):
    """the newest first-parent ancestor of head (head itself excluded) whose save chain holds the data stage"""
    c = head
    for _ in range(GLEBOKOSC):
        parents = [p['sha'] for p in json.loads(gh('api', f'repos/{repo}/commits/{c}'))['parents']]
        if len(parents) != 1:
            raise SystemExit('BRAX_MM_TYLKO_APK a merge commit on the way back: ' + c)
        c = parents[0]
        if DANE in zapisane(repo, c):
            return c
    raise SystemExit('BRAX_MM_TYLKO_APK no saved data stage within %d commits before %s - use the normal build' % (GLEBOKOSC, head))


def zmiany(repo, base, head):
    """the phone scripts changed from base to head; stops on anything that needs the full build"""
    cmp = json.loads(gh('api', f'repos/{repo}/compare/{base}...{head}'))
    if cmp.get('status') != 'ahead' or cmp.get('behind_by') != 0:
        raise SystemExit('BRAX_MM_TYLKO_APK %s is not a plain continuation of %s' % (head, base))
    files = cmp.get('files') or []
    if len(files) >= 300:
        raise SystemExit('BRAX_MM_TYLKO_APK too many changes to check - use the normal build')
    kod, zle = [], []
    for f in files:
        k = rodzaj(f['filename'], f['status'])
        if k == 'kod':
            kod.append(f['filename'])
        elif k is None:
            zle.append('%s (%s)' % (f['filename'], f['status']))
    if zle:
        raise SystemExit('BRAX_MM_TYLKO_APK these changes need the full build (world / data): ' + ', '.join(zle))
    return sorted(kod)


def sha_bytes(b):
    return hashlib.sha256(b).hexdigest()


def naloz(repo, base, head, projekt=PROJEKT):
    """writes the changed phone scripts of head into the restored project of base; returns them"""
    import ci_machines
    kod = zmiany(repo, base, head)
    for name in kod:
        rel = Path(name).relative_to('unity-city')
        cel = projekt / rel
        if not cel.is_file():
            raise SystemExit('BRAX_MM_TYLKO_APK not in the restored project: ' + name)
        nowy = gh('api', '-H', 'Accept: application/vnd.github.raw+json', f'repos/{repo}/contents/{name}?ref={head}', raw=True)
        if not nowy:
            raise SystemExit('BRAX_MM_TYLKO_APK empty file from GitHub: ' + name)
        stary = cel.read_bytes()
        cel.write_bytes(nowy)
        print('BRAX_MM_TYLKO_APK', name, sha_bytes(stary)[:12], '->', sha_bytes(nowy)[:12], flush=True)
        # the script of the repository has not got the changes the data stage makes to it (memory, 24.12.2026)
        ci_machines.edit(projekt, [x for x in ci_machines.FIXES_PHONE if x[0] == rel])
    return kod


def main(argv):
    repo = os.environ['GITHUB_REPOSITORY']
    head = os.environ['GITHUB_SHA']
    if argv[1:] == ['baza']:
        base = baza(repo, head)
        kod = zmiany(repo, base, head)
        print('BRAX_MM_TYLKO_APK base', base, 'scripts', ','.join(kod) or 'none', file=sys.stderr, flush=True)
        print(base)
    elif argv[1:] == ['naloz']:
        base, poprawki = os.environ['MM_ZAPISY'], os.environ['POPRAWKI']
        if poprawki != head:
            raise SystemExit('BRAX_MM_TYLKO_APK the fix must be this run\'s commit')
        kod = naloz(repo, base, head)
        if 'GITHUB_STEP_SUMMARY' in os.environ:
            with open(os.environ['GITHUB_STEP_SUMMARY'], 'a') as f:
                print('### Tylko APK: poprawka kodu gry na zapisanych danych `%s`\n' % base, file=f)
                for name in kod:
                    print('- `%s`' % name, file=f)
    else:
        raise SystemExit(__doc__)


if __name__ == '__main__':
    main(sys.argv)
