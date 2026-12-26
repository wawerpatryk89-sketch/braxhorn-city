#!/usr/bin/env python3
"""Zamyka paczkę (wyspa, arena, postać) tak, żeby otworzył ją TYLKO komputer właściciela. Hasło niepotrzebne: wystarczy publiczny.pem obok tego pliku.

    python3 zamknij.py <folder> <nazwa>          np.  python3 zamknij.py ../do_unity wyspa

<folder> ma w środku to, co ma trafić do Assets, na przykład do_unity/WyspaZwierzat/... Nazwy plików zwykłe, bez : * ? " < > |
Wynik: folder pc, a w nim <nazwa>.json i <nazwa>-000.bin, -001.bin ... po najwyżej 90 MB. Folder pc wypchnij na swoją gałąź (miasto-wyspa, miasto-arena, postac-patryk ...).
Repozytorium jest publiczne: otwartych modeli i twarzy ludzi nie wypychać. Potrzebny jest Python 3.8+ i openssl."""
import hashlib, json, os, re, subprocess as sp, sys, tarfile
from pathlib import Path

KAWALEK = 90_000_000


class Dziel:
    """Zapisuje strumień w kawałkach po 90 MB i liczy ich skróty."""
    def __init__(self, kat, nazwa): self.kat, self.nazwa, self.lista, self.f, self.h, self.b = kat, nazwa, [], None, None, 0
    def write(self, d):
        d = memoryview(d)
        while len(d):
            if self.f is None: self.f = open(self.kat / f'{self.nazwa}-{len(self.lista):03d}.bin', 'wb'); self.h = hashlib.sha256(); self.b = 0
            k = d[:KAWALEK - self.b]; self.f.write(k); self.h.update(k); self.b += len(k); d = d[len(k):]
            if self.b == KAWALEK: self.zamknij()
    def zamknij(self):
        if self.f: self.f.close(); self.lista.append(dict(n=Path(self.f.name).name, b=self.b, h=self.h.hexdigest())); self.f = None


def main():
    if len(sys.argv) != 3 or not re.fullmatch(r'[a-z0-9-]{2,40}', sys.argv[2]): raise SystemExit(__doc__)
    zr, nazwa = Path(sys.argv[1]).resolve(), sys.argv[2]; pliki = sorted(p for p in zr.rglob('*') if p.is_file())
    if not pliki: raise SystemExit('Folder jest pusty: ' + str(zr))
    zle = [str(p.relative_to(zr)) for p in pliki if re.search(r'[<>:"|?*\\\x00-\x1f]', str(p.relative_to(zr))) or len(str(p.relative_to(zr))) > 180 or p.is_symlink()]
    if zle: raise SystemExit('Windows nie przyjmie tych nazw:\n' + '\n'.join(zle[:20]))
    cel = Path('pc'); cel.mkdir(exist_ok=True); [p.unlink() for p in cel.glob(nazwa + '-*.bin')]
    aes, iv = os.urandom(32), os.urandom(16); pem = Path(__file__).resolve().parent / 'publiczny.pem'
    klucz = sp.run(['openssl', 'pkeyutl', '-encrypt', '-pubin', '-inkey', str(pem), '-pkeyopt', 'rsa_padding_mode:oaep', '-pkeyopt', 'rsa_oaep_md:sha1'], input=aes, capture_output=True, check=True).stdout
    # klucz AES idzie do openssl jako parametr tylko na czas pracy i nigdzie nie jest zapisywany
    q = sp.Popen(['openssl', 'enc', '-aes-256-cbc', '-K', aes.hex(), '-iv', iv.hex()], stdin=sp.PIPE, stdout=sp.PIPE); d = Dziel(cel, nazwa)
    import threading
    def czytaj():
        while b := q.stdout.read(1 << 20): d.write(b)
        d.zamknij()
    w = threading.Thread(target=czytaj); w.start()
    with tarfile.open(fileobj=q.stdin, mode='w|gz', format=tarfile.PAX_FORMAT, compresslevel=1) as t:
        for p in pliki: t.add(p, arcname=p.relative_to(zr).as_posix(), recursive=False)
    q.stdin.close(); w.join()
    if q.wait(): raise SystemExit('openssl nie zadziałał')
    spis = dict(wersja=1, nazwa=nazwa, klucz=klucz.hex(), iv=iv.hex(), plikow=len(pliki), razem=sum(p.stat().st_size for p in pliki), kawalki=d.lista)
    (cel / (nazwa + '.json')).write_text(json.dumps(spis)); print('Gotowe:', len(pliki), 'plików, kawałków', len(d.lista), '->', cel.resolve())


if __name__ == '__main__': main()
