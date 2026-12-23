#!/usr/bin/env python3
"""NOWA GALERIA GŁÓWNA na zapisie „import” wykonawcy: podmienia pliki generatora galerii, zanim Unity zacznie budować miasto.

Tylko dla wariantu `galeria=N` w USTAWIENIA.txt (następna aktualizacja Windows). Wykonawcy ani jego zapisów to nie dotyka.
    naloz_galerie.py spisz <repo> <commit gry> <gałąź galerii>   lista plików z sumami -> galeria_pliki.json
    naloz_galerie.py naloz <katalog z plikami> <projekt Unity>   w Actions: sprawdza stare sumy i kopiuje nowe
Każdy plik jest sprawdzany: gdy w odtworzonym mieście jest inna wersja niż ta, na której galeria powstała, budowa staje z nazwą pliku."""
import hashlib
import json
import shutil
import subprocess as sp
import sys
from pathlib import Path

SPIS = Path(__file__).with_name('galeria_pliki.json')
BEZ = ('unity-city/Prywatne/', 'unity-tools/', '.github/', 'docs/')


def sha(b):
    return hashlib.sha256(b).hexdigest()


def git(repo, *a, tekst=True):
    return sp.run(['git', '-C', repo, *a], check=True, capture_output=True, text=tekst).stdout


def spisz(repo, gra, galeria):
    baza = git(repo, 'merge-base', gra, galeria).strip()
    assert baza == git(repo, 'rev-parse', gra).strip(), 'galeria nie wyrasta z tej gry'
    w = []
    for l in git(repo, '-c', 'core.quotepath=off', 'diff', '--no-renames', '--name-status', gra, galeria).splitlines():
        co, p = l.split('\t')
        if p.startswith(BEZ):
            continue
        assert co in 'AM' and p.startswith('unity-city/Assets/'), l
        w.append({'plik': p[len('unity-city/'):], 'stary': None if co == 'A' else sha(git(repo, 'show', f'{gra}:{p}', tekst=False)), 'nowy': sha(git(repo, 'show', f'{galeria}:{p}', tekst=False))})
    SPIS.write_text(json.dumps({'gra': git(repo, 'rev-parse', gra).strip(), 'galeria': git(repo, 'rev-parse', galeria).strip(), 'pliki': w}, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    print('BRAX_GALERIA plików', len(w), 'zmienionych', sum(1 for x in w if x['stary']))


def naloz(skad, projekt):
    skad, projekt = Path(skad), Path(projekt).resolve()
    S = json.loads(SPIS.read_text(encoding='utf-8'))
    zrodlo = projekt / 'mistrzowie.source-commit'
    assert zrodlo.read_text().strip() == S['gra'], 'miasto z innej wersji gry niż galeria'
    zle, nowe = [], 0
    for x in S['pliki']:
        a, b = skad / 'unity-city' / x['plik'], projekt / x['plik']
        assert b.resolve().is_relative_to(projekt), x['plik']
        if not a.is_file() or sha(a.read_bytes()) != x['nowy']:
            zle.append('brak nowej wersji ' + x['plik'])
        elif b.exists() and sha(b.read_bytes()) not in (x['stary'], x['nowy']):
            zle.append('w mieście inna wersja ' + x['plik'])
        elif x['stary'] and not b.exists():
            zle.append('w mieście brak ' + x['plik'])
    if zle:
        raise SystemExit('BRAX_GALERIA nie pasuje:\n' + '\n'.join(zle))
    for x in S['pliki']:
        b = projekt / x['plik']
        if not b.exists() or sha(b.read_bytes()) != x['nowy']:
            b.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(skad / 'unity-city' / x['plik'], b)
            nowe += 1
    print('BRAX_GALERIA nałożona: plików', len(S['pliki']), 'podmienionych', nowe)


if __name__ == '__main__':
    if len(sys.argv) == 5 and sys.argv[1] == 'spisz':
        spisz(*sys.argv[2:])
    elif len(sys.argv) == 4 and sys.argv[1] == 'naloz':
        naloz(*sys.argv[2:])
    else:
        raise SystemExit(__doc__)
