"""Odczyt i kontrola oryginałów R1. Bez uruchamiania Unity lub Blendera."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / 'dev/source-assets/r1-blender'
SETS = ('bydgoszcz', 'centrum', 'lokale', 'sportowa', 'studio',
        'ulice', 'warsztat', 'wyspa', 'kontrola', 'proby')


def sha(path):
    digest = hashlib.sha256()
    with path.open('rb') as f:
        for block in iter(lambda: f.read(1048576), b''):
            digest.update(block)
    return digest.hexdigest()


def verify(groups):
    files = {}
    count = size = 0
    for group in groups:
        folder = SOURCE / group
        data = json.loads((folder / 'manifest.json').read_text(encoding='utf-8'))
        if sha(folder / 'recipient.crt') != data['recipientCertificateSha256']:
            raise ValueError(group + ' – inny certyfikat')
        for file in ('recipient.crt', 'recipient.pem.enc'):
            if sha(folder / file) != sha(ROOT / 'unity-city/Prywatne/braxhorn-sklep-walka-01' / file):
                raise ValueError(group + ' – inny odbiorca projektu')
        digest = hashlib.sha256()
        for i, part in enumerate(data['parts']):
            name = f'part-{i:03d}.cms'
            p = folder / name
            if (part['name'] != name or p.stat().st_size != part['bytes']
                    or sha(p) != part['sha256']):
                raise ValueError(f'{group}/{name} – uszkodzona część')
            digest.update(p.read_bytes())
            size += part['bytes']
            count += 1
        if digest.hexdigest() != data['cmsSha256']:
            raise ValueError(group + ' – błędna kolejność części')
        for name, h in data['files'].items():
            if Path(name).is_absolute() or '..' in Path(name).parts or name in files:
                raise ValueError('Nieprawidłowa lub powtórzona ścieżka ' + name)
            files[name] = h
        print(group, len(data['files']), 'plików,', len(data['parts']), 'części')
    print('R1 – sprawdzono', count, 'części,', size, 'bajtów,', len(files), 'plików w wykazach.')
    return files


def restore(groups, target, files):
    # Używa sprawdzonego instalatora tego repozytorium. Wynik zostaje poza Assets.
    if not os.environ.get('KLUCZ', '').strip():
        raise SystemExit('Odtworzenie wymaga zmiennej środowiskowej KLUCZ projektu.')
    sys.path.insert(0, str(ROOT / 'unity-tools/wideo'))
    from install_braxhorn_wideo import open_pack
    target = target.resolve()
    if target == ROOT or ROOT in target.parents or target.exists():
        raise SystemExit('Wybierz nowy katalog poza repozytorium.')
    with tempfile.TemporaryDirectory(dir=target.parent) as t:
        staged = Path(t) / 'R1'
        staged.mkdir()
        for group in groups:
            with tempfile.TemporaryDirectory(dir=t) as tmp:
                source = open_pack(SOURCE / group, tmp)
                if not source:
                    raise ValueError('Nie otwarto zestawu ' + group)
                for p in source.rglob('*'):
                    if p.is_symlink():
                        raise ValueError('Nieoczekiwane dowiązanie')
                    if not p.is_file():
                        continue
                    name = p.relative_to(source).as_posix()
                    if name not in files or sha(p) != files[name] or (staged / name).exists():
                        raise ValueError('Nieprawidłowy plik ' + name)
                    (staged / name).parent.mkdir(exist_ok=True, parents=True)
                    shutil.move(str(p), staged / name)
        if {p.relative_to(staged).as_posix() for p in staged.rglob('*') if p.is_file()} != set(files):
            raise ValueError('Brak pliku źródłowego')
        staged.rename(target)
    print('Odtworzono', target)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--zestaw', choices=SETS, action='append')
    parser.add_argument('--odtworz', type=Path)
    opt = parser.parse_args()
    chosen = opt.zestaw or SETS
    manifest = verify(chosen)
    if opt.odtworz:
        restore(chosen, opt.odtworz, manifest)

