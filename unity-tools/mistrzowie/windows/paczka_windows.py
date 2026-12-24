#!/usr/bin/env python3
"""Modele wersji Windows: zaszyfrowane paczki (repozytorium jest publiczne).

    paczka_windows.py spakuj <nazwa> <katalog z plikami> <Assets/…>   szyfruje certyfikatem projektu (bez sekretu) -> unity-city/Prywatne/<nazwa>
    paczka_windows.py rozpakuj <projekt Unity>                        w Actions (sekret KLUCZ): wszystkie paczki braxhorn-windows-* z kontrolą SHA-256

Ten sam format i ten sam klucz co paczki wykonawcy (install_owner_media.open_pack), osobne nazwy. Pliki .meta mają stałe GUID-y z nazwy pliku."""
import hashlib
import json
import os
import shutil
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from install_owner_media import PACKS, open_pack, sha256  # noqa: E402

WZOR = 'braxhorn-mistrzowie-falabar-20261221'      # stąd certyfikat odbiorcy i jego zaszyfrowany klucz (te same we wszystkich paczkach)
CZESC = 45 * 1024 * 1024
ROZSZERZENIA = {'.glb', '.json', '.jpg', '.jpeg', '.png', '.wav', '.ogg', '.mp3', '.bytes', '.fbx'}


def meta(sciezka):
    return 'fileFormatVersion: 2\nguid: ' + hashlib.md5(('BRAXHORN Windows ' + sciezka).encode()).hexdigest() + '\n'


def poloz(z, cel, rel):
    """plik z paczki na swoje miejsce; ustawienia importu, które Unity już zapisało w tym mieście, zostają (24.12.2026: sam GUID w .meta kazał Unity wczytać
    każdy obraz od nowa jako kostkę, więc w wydaniu 16 postacie i restauracja nie miały tekstur, a ekran startowy obrazu)"""
    m = Path(str(cel) + '.meta')
    nowe = meta(rel)
    stare = m.read_text(encoding='utf-8') if m.is_file() else ''
    zostaje = len(stare.splitlines()) > 2 and nowe.splitlines()[1] in stare.splitlines()
    cel.parent.mkdir(parents=True, exist_ok=True)
    if not (cel.is_file() and sha256(cel) == sha256(z)):
        shutil.copyfile(z, cel)
    if not zostaje:
        m.write_text(nowe, encoding='utf-8')
    return zostaje


def spakuj(nazwa, katalog, cel):
    assert nazwa.startswith('braxhorn-windows-') and cel.startswith('Assets/Windows/Modele/')
    katalog, pack = Path(katalog), PACKS / nazwa
    pliki = sorted(p for p in katalog.rglob('*') if p.is_file())
    zle = [p.name for p in pliki if p.suffix.lower() not in ROZSZERZENIA]
    assert pliki and not zle, zle
    if pack.exists():
        shutil.rmtree(pack)
    pack.mkdir(parents=True)
    for f in ('recipient.crt', 'recipient.pem.enc'):
        dane = subprocess.run(['git', 'show', f'HEAD:unity-city/Prywatne/{WZOR}/{f}'], cwd=PACKS.parent.parent, check=True, capture_output=True).stdout
        (pack / f).write_bytes(dane)
    spis = {cel.rstrip('/') + '/' + p.relative_to(katalog).as_posix(): sha256(p) for p in pliki}
    with tempfile.TemporaryDirectory() as tmp:
        tar = Path(tmp) / 't.tar.gz'
        with tarfile.open(tar, 'w:gz', compresslevel=1) as t:
            for p, rel in zip(pliki, spis):
                i = t.gettarinfo(p, rel)
                i.uid = i.gid = i.mtime = 0
                i.uname = i.gname = ''
                with p.open('rb') as f:
                    t.addfile(i, f)
        cms = Path(tmp) / 't.cms'
        subprocess.run(['openssl', 'cms', '-encrypt', '-binary', '-aes256', '-outform', 'DER', '-in', tar, '-out', cms, pack / 'recipient.crt'], check=True)
        czesci = []
        with cms.open('rb') as f:
            while True:
                b = f.read(CZESC)
                if not b:
                    break
                n = f'part-{len(czesci):03d}.cms'
                (pack / n).write_bytes(b)
                czesci.append(dict(name=n, size=len(b), sha256=hashlib.sha256(b).hexdigest()))
        opis = dict(source='wersja Windows, ' + nazwa, format='tar.gz -> OpenSSL CMS AES-256 DER, recipient.crt -> parts', files=spis, parts=czesci, tarSha256=sha256(tar))
    (pack / 'manifest.json').write_text(json.dumps(opis, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    print('BRAX_WINDOWS_PACZKA', nazwa, 'plików', len(spis), 'części', len(czesci), 'MB', round(sum(c['size'] for c in czesci) / 1e6, 1))


def rozpakuj(projekt):
    projekt = Path(projekt).resolve()
    assert os.environ.get('KLUCZ'), 'brak KLUCZ'
    paczki = sorted(p.name for p in PACKS.glob('braxhorn-windows-*') if (p / 'manifest.json').is_file())
    assert paczki, 'brak paczek braxhorn-windows-*'
    obrazy = {}
    for nazwa in paczki:
        spis, gotowe = json.loads((PACKS / nazwa / 'manifest.json').read_text(encoding='utf-8'))['files'], 0
        with tempfile.TemporaryDirectory() as tmp:
            out = open_pack(nazwa, Path(tmp))
            if out is None:
                raise SystemExit('BRAX_WINDOWS_PACZKA nie otwiera się: ' + nazwa)
            for rel, sha in spis.items():
                cel = projekt / rel
                if not rel.startswith('Assets/Windows/Modele/') or '..' in Path(rel).parts or not cel.resolve().is_relative_to(projekt):
                    raise SystemExit('BRAX_WINDOWS_PACZKA zła ścieżka ' + rel)
                z = out / rel
                if z.is_symlink() or sha256(z) != sha:
                    raise SystemExit('BRAX_WINDOWS_PACZKA uszkodzony ' + rel)
                gotowe += poloz(z, cel, rel)
                if '/_tekstury_glb_m/' in rel:
                    m = rel.split('/_tekstury_glb_m/')
                    k = m[0].removeprefix('Assets/') + '/' + m[1].split('/')[0]
                    obrazy[k] = obrazy.get(k, 0) + 1
        print('BRAX_WINDOWS_PACZKA rozpakowana', nazwa, len(spis), 'z zapisanymi ustawieniami', gotowe)
    print('BRAX_WINDOWS_OBRAZY', obrazy)


if __name__ == '__main__':
    if len(sys.argv) == 5 and sys.argv[1] == 'spakuj':
        spakuj(*sys.argv[2:])
    elif len(sys.argv) == 3 and sys.argv[1] == 'rozpakuj':
        rozpakuj(sys.argv[2])
    else:
        raise SystemExit(__doc__)
