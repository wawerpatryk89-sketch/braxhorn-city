"""Otwiera zaszyfrowaną Champion Arenę. Potrzebny jest KLUCZ projektu (ten sam co do R1) w zmiennej środowiskowej.

Użycie w folderze tej gałęzi:  python otworz.py FOLDER_DOCELOWY
Folder docelowy ma być nowy i leżeć poza projektem Unity. Potem skopiuj z niego ChampionArena do Assets.
"""
import hashlib, json, os, shutil, subprocess, sys, tarfile, tempfile, urllib.request
from pathlib import Path

TU = Path(__file__).resolve().parent
PACZKA = TU / 'champion-arena'
R1 = 'claude/miasto-r1-nowe-20261223'
PEM = f'https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/{R1}/dev/source-assets/r1-blender/wyspa/recipient.pem.enc'
PEM_SHA = 'c4aa29e1dc2b9a991808c8de8ed7a2c12b656c22edaa848944e0d48e597462e2'


def sha(p):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        while b := f.read(1 << 20):
            h.update(b)
    return h.hexdigest()


def openssl():
    for k in (shutil.which('openssl'), r'C:\Program Files\Git\usr\bin\openssl.exe', r'C:\Program Files\Git\mingw64\bin\openssl.exe'):
        if k and Path(k).exists():
            return k
    raise SystemExit('Nie ma programu openssl. Na Windows jest razem z Git for Windows.')


def main():
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    if not os.environ.get('KLUCZ', '').strip():
        raise SystemExit('Ustaw zmienną środowiskową KLUCZ (sekret projektu, ten sam co do R1).')
    cel = Path(sys.argv[1]).resolve()
    if cel.exists():
        raise SystemExit('Podaj nowy folder, ten już istnieje: ' + str(cel))
    ssl = openssl()
    m = json.loads((PACZKA / 'manifest.json').read_text(encoding='utf-8'))
    for p in m['parts']:
        f = PACZKA / p['name']
        if not f.exists() or sha(f) != p['sha256']:
            raise SystemExit('Brak lub uszkodzona część: ' + p['name'])
    cel.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=cel.parent) as t:
        t = Path(t)
        enc = PACZKA / 'recipient.pem.enc'
        if not enc.exists():
            enc = t / 'recipient.pem.enc'
            try:
                with urllib.request.urlopen(PEM, timeout=60) as r:
                    enc.write_bytes(r.read())
            except OSError as e:
                raise SystemExit(f'Nie pobrano recipient.pem.enc ({e}). Skopiuj go z gałęzi {R1} z folderu dev/source-assets/r1-blender/wyspa do folderu champion-arena.')
            if sha(enc) != PEM_SHA:
                raise SystemExit('recipient.pem.enc jest inny niż w R1.')
        pem = t / 'klucz.pem'
        for opcje in (['-pbkdf2', '-iter', '200000'], ['-pbkdf2', '-iter', '100000'], ['-pbkdf2'], []):
            r = subprocess.run([ssl, 'enc', '-d', '-aes-256-cbc', *opcje, '-md', 'sha256', '-in', str(enc), '-out', str(pem), '-pass', 'env:KLUCZ'], capture_output=True)
            if r.returncode == 0 and b'PRIVATE KEY' in pem.read_bytes()[:64]:
                break
        else:
            raise SystemExit('KLUCZ nie pasuje.')
        cms, tar = t / 'p.cms', t / 'p.tar'
        with open(cms, 'wb') as o:
            for p in m['parts']:
                with open(PACZKA / p['name'], 'rb') as f:
                    shutil.copyfileobj(f, o)
        r = subprocess.run([ssl, 'cms', '-decrypt', '-binary', '-inform', 'DER', '-in', str(cms), '-out', str(tar), '-inkey', str(pem), '-recip', str(PACZKA / 'recipient.crt')], capture_output=True)
        pem.unlink()
        cms.unlink()
        if r.returncode or sha(tar) != m['tarSha256']:
            raise SystemExit('Nie udało się odszyfrować: ' + r.stderr.decode(errors='replace')[:200])
        with tarfile.open(tar) as a:
            a.extractall(t / 'w', filter='data')
        for n, h in m['files'].items():
            if sha(t / 'w' / n) != h:
                raise SystemExit('Uszkodzony plik: ' + n)
        shutil.move(str(t / 'w'), str(cel))
    print('Gotowe,', len(m['files']), 'plików:', cel / 'ChampionArena')


if __name__ == '__main__':
    main()
