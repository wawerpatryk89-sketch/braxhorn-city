#!/usr/bin/env python3
"""Cały projekt Unity (miasto Windows z wczytanymi zasobami) dla komputera właściciela. Bez budowania gry.

    spakuj.py nazwy   <projekt>                nazwy plików, których Windows nie przyjmie (znaki, wielkość liter, długość)
    spakuj.py pakuj   <projekt> <klucz.pem> <folder|wydanie:tag>

Każda paczka jest osobnym archiwum: tar (nazwy UTF-8) -> zstd -> AES-256-CBC. Klucz AES jest losowy, zapisany pod kluczem publicznym (RSA-OAEP),
klucz prywatny ma tylko komputer właściciela. Repozytorium jest publiczne, modele i postacie nie."""
import hashlib, json, os, re, subprocess as sp, sys, tempfile, time, unicodedata
from pathlib import Path

KATALOGI = ['Assets', 'Packages', 'ProjectSettings', 'Library']
POMIN = ('Library/Bee', 'Library/Il2cppBuildCache', 'Library/BuildCache', 'Library/PlayerDataCache', 'Library/ScriptAssemblies', 'Library/EditorInstance.json',
         'Library/ilpp.pid', 'Library/BuildPlayerData', 'Library/TempArtifacts', 'Library/Search')
ZLE = re.compile(r'[<>:"|?*\x00-\x1f\\]')
ZAREZERWOWANE = re.compile(r'^(con|prn|aux|nul|com[1-9]|lpt[1-9])(\..*)?$', re.I)
KORZEN = len(r'C:\Users\Shadow\BRAXHORN\Projekt') + 1
PACZKA = int(os.environ.get('BRAX_PACZKA', 1850 * 1024 * 1024))


def nazwy(root):
    zmienione = 0
    for k in KATALOGI[:3]:
        for d, kat, pliki in os.walk(root / k, topdown=False):
            widziane = {}
            for n in sorted(kat + pliki, key=lambda x: (x.endswith('.meta'), x)):
                nowa = ZLE.sub('_', unicodedata.normalize('NFC', n))
                nowa = nowa.rstrip(' .') or '_'
                if ZAREZERWOWANE.match(nowa):
                    nowa = '_' + nowa
                rdzen = nowa
                i = 2
                while nowa.casefold() in widziane:
                    a, b = (rdzen[:-5], '.meta') if rdzen.endswith('.meta') else (rdzen, '')
                    s, e = os.path.splitext(a)
                    nowa = f'{s}~{i}{e}{b}'
                    i += 1
                widziane[nowa.casefold()] = n
                if nowa != n:
                    os.rename(os.path.join(d, n), os.path.join(d, nowa))
                    zmienione += 1
                    print('BRAX_NAZWA', os.path.relpath(os.path.join(d, n), root), '->', nowa, flush=True)
    dlugie = []
    for k in KATALOGI:
        for d, _, pliki in os.walk(root / k):
            for n in pliki:
                w = os.path.relpath(os.path.join(d, n), root)
                if len(w) + KORZEN > 255:
                    dlugie.append((len(w) + KORZEN, w))
    dlugie.sort(reverse=True)
    print('BRAX_NAZWY zmienione', zmienione, 'za długie', len(dlugie))
    for q in dlugie[:40]:
        print('BRAX_DLUGA', *q)


def lista(root):
    out = []
    for k in KATALOGI:
        for d, kat, pliki in os.walk(root / k):
            w = os.path.relpath(d, root)
            kat[:] = sorted(x for x in kat if not (w + '/' + x).startswith(POMIN))
            if not kat and not pliki:
                out.append((w, 0))
            for n in sorted(pliki):
                p = w + '/' + n
                if p in POMIN or n.endswith(('.keystore', '.jks', '.keystore.pass')):
                    continue
                out.append((p, os.lstat(root / p).st_size))
    for p in sorted(root.iterdir()):
        if p.is_file() and (p.name.startswith('mistrzowie') or p.name in ('braxhorn.versioncode',)) and p.suffix in ('.txt', '.json', '.source-commit', '.versioncode', '.commit') or p.name in ('mistrzowie.source-commit', 'braxhorn.versioncode'):
            out.append((p.name, p.stat().st_size))
    return out


def gh(*a):
    return sp.run(['gh', *a], check=True, text=True, capture_output=True).stdout


def pakuj(root, klucz, cel):
    repo = os.environ.get('GITHUB_REPOSITORY', '')
    tag = cel[8:] if cel.startswith('wydanie:') else None
    if tag:
        if sp.run(['gh', 'release', 'view', tag, '--repo', repo], capture_output=True).returncode:
            gh('release', 'create', tag, '--repo', repo, '--prerelease', '--title', os.environ.get('BRAX_TYTUL', 'Miasto Mistrzów · projekt Unity dla właściciela (zaszyfrowany)'),
               '--notes', 'Zaszyfrowane pliki techniczne projektu. To nie jest gra.')
    else:
        Path(cel).mkdir(parents=True, exist_ok=True)
    pliki = lista(root)
    grupy, g, r = [], [], 0
    for p, s in pliki:
        if g and r + s > PACZKA:
            grupy.append(g); g, r = [], 0
        g.append(p); r += s + 1024
    grupy.append(g)
    razem = sum(s for _, s in pliki)
    print('BRAX_PROJEKT plików', len(pliki), 'GB', round(razem / 1e9, 1), 'paczek', len(grupy), flush=True)
    aes = os.urandom(32)
    with tempfile.TemporaryDirectory(dir=os.environ.get('RUNNER_TEMP')) as t:
        t = Path(t)
        kp = sp.run(['openssl', 'pkeyutl', '-encrypt', '-pubin', '-inkey', klucz, '-pkeyopt', 'rsa_padding_mode:oaep', '-pkeyopt', 'rsa_oaep_md:sha1'], input=aes, capture_output=True, check=True).stdout
        spis = dict(wersja=1, klucz=kp.hex(), razem=razem, plikow=len(pliki), unity=(root / 'ProjectSettings/ProjectVersion.txt').read_text().split()[1], paczki=[])

        def wyslij(p):
            if not tag:
                os.replace(p, Path(cel) / p.name); return
            for proba in range(6):
                try:
                    gh('release', 'upload', tag, '--repo', repo, str(p), '--clobber'); p.unlink(); return
                except sp.CalledProcessError as e:
                    print('BRAX_PONAWIAM', p.name, proba, e.stderr[-200:], flush=True)
                    if proba == 5:
                        raise
                    time.sleep(20 * (proba + 1))
        for i, g in enumerate(grupy):
            nazwa = f'projekt-{i:03d}.bin'; iv = os.urandom(16); f = t / 'lista'; f.write_bytes(b'\0'.join(x.encode() for x in g) + b'\0'); w = t / nazwa
            sp.run(['bash', '-eo', 'pipefail', '-c', 'tar --format=posix --pax-option=delete=atime,delete=ctime --no-recursion --owner=0 --group=0 --null -T "$1" -cf - | zstd -q -T0 -3 | openssl enc -aes-256-cbc -K "$2" -iv "$3" > "$4"',
                    'x', str(f), aes.hex(), iv.hex(), str(w)], cwd=root, check=True)
            s = w.stat().st_size
            if s >= 2 ** 31 - 2 ** 20:
                raise SystemExit('paczka za duża: ' + nazwa + ' ' + str(g[:3]))
            h = hashlib.sha256()
            with w.open('rb') as q:
                while blok := q.read(4 << 20):
                    h.update(blok)
            h = h.hexdigest()
            spis['paczki'].append(dict(n=nazwa, b=s, h=h, iv=iv.hex(), p=len(g)))
            wyslij(w)
            print('BRAX_PACZKA', i + 1, 'z', len(grupy), round(s / 1e9, 2), 'GB', flush=True)
        j = t / 'projekt.json'; j.write_text(json.dumps(spis)); wyslij(j)
    print('BRAX_PROJEKT_GOTOWY paczek', len(spis['paczki']), 'GB', round(sum(x['b'] for x in spis['paczki']) / 1e9, 1), flush=True)


if __name__ == '__main__':
    if sys.argv[1] == 'nazwy':
        nazwy(Path(sys.argv[2]))
    else:
        pakuj(Path(sys.argv[2]), sys.argv[3], sys.argv[4])
