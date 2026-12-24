#!/usr/bin/env python3
"""Oryginalne postacie właściciela z wydania „Postacie” (szkic, widoczny tylko z uprawnieniami): FBX z jego animacjami dla BraxWindowsRuchy.

    postacie_wlasciciela.py <projekt Unity>      pobierz paczki, sprawdź sumy, wypakuj po jednym FBX na postać

Lista i sumy: postacie_wlasciciela.json. Repozytorium jest publiczne, więc plików tu nie ma. Niczego nie zmienia w wydaniu."""
import hashlib
import json
import os
import subprocess as sp
import sys
import tempfile
import zipfile
from pathlib import Path

LISTA = Path(__file__).with_name('postacie_wlasciciela.json')
CEL = 'Assets/PlayableGenerated/Mistrzowie/Wlasciciel'


def suma(p):
    with open(p, 'rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()


def meta(rel):
    return 'fileFormatVersion: 2\nguid: ' + hashlib.md5(('BRAXHORN Windows ' + rel).encode()).hexdigest() + '\n'


def pobierz(paczka, cel):
    repo = os.environ['GITHUB_REPOSITORY']
    for proba in range(4):
        with open(cel, 'wb') as f:
            r = sp.run(['gh', 'api', '-H', 'Accept: application/octet-stream', f'repos/{repo}/releases/assets/{paczka["id"]}'], stdout=f, stderr=sp.PIPE)
        if r.returncode == 0 and Path(cel).stat().st_size == paczka['bajty'] and suma(cel) == paczka['sha256']:
            return
        print('BRAX_POSTACIE ponawiam', paczka['nazwa'], r.stderr.decode(errors='replace')[:200], flush=True)
    raise SystemExit('BRAX_POSTACIE nie pobrano: ' + paczka['nazwa'])


def wypakuj(plik, paczka, postacie, kat):
    n = 0
    with zipfile.ZipFile(plik) as z:
        for i, p in postacie.items():
            if p['paczka'] != paczka:
                continue
            b = z.read(p['plik'])
            if hashlib.sha256(b).hexdigest() != p['sha256']:
                raise SystemExit('BRAX_POSTACIE inny plik: ' + i)
            (kat / (i + '.fbx')).write_bytes(b)
            (kat / (i + '.fbx.meta')).write_text(meta(f'{CEL}/{i}.fbx'))
            n += 1
    return n


def main(projekt):
    d = json.loads(LISTA.read_text(encoding='utf-8'))
    kat = Path(projekt) / CEL
    kat.mkdir(parents=True, exist_ok=True)
    razem = 0
    for p in d['paczki']:
        with tempfile.TemporaryDirectory() as tmp:
            plik = Path(tmp) / 'p.zip'
            pobierz(p, plik)
            razem += wypakuj(plik, p['nazwa'], d['postacie'], kat)
        print('BRAX_POSTACIE', p['nazwa'], 'razem', razem, flush=True)
    if razem != len(d['postacie']):
        raise SystemExit(f'BRAX_POSTACIE jest {razem}, miało być {len(d["postacie"])}')


if __name__ == '__main__':
    main(sys.argv[1])
