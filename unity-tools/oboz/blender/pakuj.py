"""Eksport sceny obozu do Blendera (właściciel 21.12.2026: „przenieś cały obóz do blendera”) — pakowanie w CI.

Repo jest publiczne, a scena zawiera modele i grafiki właściciela, więc artefakt GitHuba dostaje wyłącznie szyfrogram
(CMS AES-256-GCM, RSA-OAEP-SHA256) dla odbiorcy odbiorca.crt; klucz prywatny jest tylko w sesji wykonawcy."""
from __future__ import annotations

import hashlib
import json
import subprocess
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
CERT = Path(__file__).with_name('odbiorca.crt')
CZESC = 400 * 1024 * 1024


def sha(path):
    h = hashlib.sha256()
    with Path(path).open('rb') as f:
        while chunk := f.read(1 << 20):
            h.update(chunk)
    return h.hexdigest()


def pakuj(zrodlo: Path, wynik: Path) -> dict:
    from transfer import encrypt_cms
    zdjecia = any((zrodlo / 'zdjecia').glob('*.jpg'))   # sam przegląd wyglądu: zdjęcia bez siatek
    if not (zrodlo / 'scena.json').is_file() or not ((zrodlo / 'siatki.bin').is_file() or zdjecia):
        raise ValueError('Brak kompletnego eksportu sceny')
    wynik.mkdir(parents=True, exist_ok=False)
    jawne = wynik / 'jawne'
    jawne.mkdir()
    # Podział jawnego archiwum na części przed szyfrowaniem: openssl cms czyta całą wiadomość do pamięci.
    tar = subprocess.Popen(['tar', '--gzip', '-cf', '-', '-C', str(zrodlo), '.'], stdout=subprocess.PIPE)
    subprocess.run(['split', '-b', str(CZESC), '-d', '-a', '3', '-', str(jawne / 'oboz.tar.gz.')], stdin=tar.stdout, check=True)
    tar.stdout.close()
    if tar.wait():
        raise ValueError('tar nie spakował eksportu')
    czesci = []
    for part in sorted(jawne.iterdir()):
        cipher = wynik / (part.name + '.cms')
        encrypt_cms(part, cipher, CERT)
        czesci.append(dict(plik=cipher.name, bajty=cipher.stat().st_size, sha256=sha(cipher), jawnyBajty=part.stat().st_size, jawnySha256=sha(part)))
        part.unlink()
    jawne.rmdir()
    opis = dict(schema=1, odbiorcaSha256=sha(CERT), czesci=czesci)
    (wynik / 'manifest.json').write_text(json.dumps(opis, indent=1) + '\n')
    print('OBOZ_BLENDER_PAKIET części=' + str(len(czesci)) + ' bajty=' + str(sum(c['bajty'] for c in czesci)))
    return opis


def odpakuj(paczka: Path, klucz: Path, cel: Path) -> None:
    from transfer import decrypt_cms
    opis = json.loads((paczka / 'manifest.json').read_text())
    if opis['schema'] != 1 or opis['odbiorcaSha256'] != sha(CERT):
        raise ValueError('Paczka dla innego odbiorcy')
    cel.mkdir(parents=True, exist_ok=False)
    calosc = cel / 'oboz.tar.gz'
    with calosc.open('xb') as out:
        for c in opis['czesci']:
            if Path(c['plik']).name != c['plik'] or sha(paczka / c['plik']) != c['sha256']:
                raise ValueError('Uszkodzona część paczki')
            jawna = cel / 'czesc'
            decrypt_cms(paczka / c['plik'], jawna, CERT, klucz)
            if sha(jawna) != c['jawnySha256']:
                raise ValueError('Zła suma części po odszyfrowaniu')
            with jawna.open('rb') as f:
                while chunk := f.read(1 << 20):
                    out.write(chunk)
            jawna.unlink()
    subprocess.run(['tar', '--gzip', '-xf', str(calosc), '-C', str(cel)], check=True)
    calosc.unlink()


if __name__ == '__main__':
    if sys.argv[1] == 'pakuj':
        pakuj(Path(sys.argv[2]), Path(sys.argv[3]))
    elif sys.argv[1] == 'odpakuj':
        odpakuj(Path(sys.argv[2]), Path(sys.argv[3]), Path(sys.argv[4]))
    else:
        raise SystemExit('pakuj ŹRÓDŁO WYNIK | odpakuj PACZKA KLUCZ CEL')
