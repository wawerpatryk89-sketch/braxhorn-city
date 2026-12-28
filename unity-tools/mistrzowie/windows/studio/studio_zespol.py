"""BRAXHORN Character Lab 71. Otwieranie przez dostęp do projektu na GitHubie."""
import hashlib
import json
import os
import shutil
import stat
import subprocess
import tempfile
import zipfile
from pathlib import Path

REPO = 'https://github.com/wawerpatryk89-sketch/braxhorn-control-center.git'
BRANCH = 'character-lab'
DIGEST = '07d0b10e39e0c6852cc5a5baa745d07babdc6cf0510c6818fbd6b3305f41c390'
CONTENTS = 'e53a6a1e7b88c8f66fca3d63bad208ab8c25971c9f3d37034f1c3f427ffd13fa'


def check_content(root):
    files = {}
    for p in sorted(root.rglob('*')):
        if p.is_symlink():
            raise SystemExit('Niedozwolone dowiązanie w paczce.')
        if p.is_file():
            digest = hashlib.sha256()
            with p.open('rb') as f:
                for block in iter(lambda: f.read(1024 * 1024), b''):
                    digest.update(block)
            files[p.relative_to(root).as_posix()] = digest.hexdigest()
    encoded = json.dumps(files, sort_keys=True, ensure_ascii=True, separators=(',', ':'))
    if len(files) != 1258 or hashlib.sha256(encoded.encode('ascii')).hexdigest() != CONTENTS:
        raise SystemExit('Pliki nie odpowiadają oryginałowi Character Lab 71. Przerwano.')
    return len(files)


def target(folder):
    path = Path(folder).expanduser().resolve()
    here = Path(__file__).resolve().parent
    repo = next((p for p in (here, *here.parents)
                 if (p / '.git').is_file() or (p / '.git' / 'HEAD').is_file()), here)
    if path == repo or repo in path.parents:
        raise SystemExit('Wybierz folder poza repozytorium, np. ~/CharacterLab71.')
    if path.exists() and (not path.is_dir() or any(path.iterdir())):
        raise SystemExit('Folder już zawiera dane. Podaj inny katalog.')
    path.parent.mkdir(mode=0o700, parents=True, exist_ok=True)
    return path


def finish(stage, dest):
    n = check_content(stage)
    if dest.exists():
        dest.rmdir()
    stage.rename(dest)
    print('GOTOWE', n, 'plików w', dest)
    print('Uruchom START.cmd albo python3 studio_dostep.py start', dest)


def registered(base, keydir, name=None):
    if not shutil.which('openssl') or not base.is_dir():
        return None
    entries = [base / (name + '.json')] if name else sorted(base.glob('*.json'))
    for entry in entries:
        key = keydir / (entry.stem + '.key')
        if not key.is_file() or not entry.is_file():
            continue
        grant = json.loads(entry.read_bytes())
        grant = grant.get('pelne', grant)
        pub = subprocess.run(['openssl', 'pkey', '-in', str(key), '-pubout', '-outform', 'DER'],
                             stdin=subprocess.DEVNULL, capture_output=True)
        if (pub.returncode == 0 and
                hashlib.sha256(pub.stdout).hexdigest() == grant.get('odbiorca_sha256')):
            return entry.stem
    return None


def fetch_original(root):
    # Git obsługuje autoryzację. Kod nie odczytuje ani nie przekazuje tokenu.
    if not shutil.which('git'):
        raise SystemExit('Brak Git. Podaj rozpakowaną gałąź przez polecenie zrodlo.')
    env = dict(os.environ, GIT_TERMINAL_PROMPT='0', GCM_INTERACTIVE='Never')
    args = ['git', 'clone', '--quiet', '--single-branch', '--depth', '1', '--no-tags',
            '--branch', BRANCH, '--', REPO, str(root)]
    run = subprocess.run(args, env=env, stdin=subprocess.DEVNULL, capture_output=True)
    if run.returncode != 0:
        raise SystemExit('Nie udało się pobrać braxhorn-control-center / character-lab. '
                         'Sprawdź połączenie i odczyt repozytorium w integracji GitHub. '
                         'Z gotową kopią gałęzi uruchom: python3 studio_dostep.py zrodlo KOPIA CEL.')


def open_team(folder, source=None):
    dest = target(folder)
    with tempfile.TemporaryDirectory(dir=dest.parent, prefix='.character-lab-') as tmp:
        tmp = Path(tmp)
        if source is None:
            root = tmp / 'source'
            fetch_original(root)
        else:
            root = Path(source).expanduser().resolve()
        stage = tmp / 'result'
        stage.mkdir()
        for name in ['.gitattributes', '.gitignore', '.vercelignore', 'README.md', 'START.cmd',
                     'THREE-LICENSE.txt', 'serwer.ps1', 'vercel.json', 'src']:
            p = root / name
            if p.is_symlink() or not p.exists():
                raise SystemExit('Niepełne źródło Character Lab 71: ' + name)
            if name == 'src':
                shutil.copytree(p, stage / name, symlinks=True,
                                ignore=shutil.ignore_patterns('node_modules', '.git'))
            else:
                shutil.copyfile(p, stage / name)
        archive = tmp / 'studio.zip'
        digest = hashlib.sha256()
        with archive.open('xb') as out:
            for number in range(1, 97):
                p = root / 'dane' / ('studio.%03d' % number)
                if p.is_symlink() or not p.is_file():
                    raise SystemExit('Brak części ' + p.name)
                with p.open('rb') as f:
                    for block in iter(lambda: f.read(1024 * 1024), b''):
                        digest.update(block)
                        out.write(block)
        if digest.hexdigest() != DIGEST:
            raise SystemExit('Błędna suma kontrolna archiwum Character Lab 71.')
        www = stage / 'www'
        www.mkdir()
        with zipfile.ZipFile(archive) as z:
            for member in z.infolist():
                p = (www / member.filename).resolve()
                if www not in p.parents or stat.S_ISLNK(member.external_attr >> 16):
                    raise SystemExit('Nieprawidłowa ścieżka archiwum.')
                if not member.is_dir():
                    p.parent.mkdir(parents=True, exist_ok=True)
                    with z.open(member) as src, p.open('xb') as out:
                        shutil.copyfileobj(src, out, 1024 * 1024)
        finish(stage, dest)
