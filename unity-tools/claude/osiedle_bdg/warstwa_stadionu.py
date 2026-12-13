"""Odczyt osiedla używanego przez BraxR1StadionDane. Tylko narzędzia i testy."""
from contextlib import contextmanager
import gzip
import hashlib
from pathlib import Path
import struct
from tempfile import TemporaryFile

BAZA = 'f7cf627463729d187fc58221e98a8ffb0c3b2b850c77c2b1641bfaba8a40a9ca'
STADION = '3290fbe7d534f57d10c2395c2b320c2808ca5b60e34aed838676c09b76f009c5'


def suma(path):
    h = hashlib.sha256()
    with path.open('rb') as f:
        for b in iter(lambda: f.read(1024*1024), b''):
            h.update(b)
    return h.hexdigest()


def liczba(f):
    return struct.unpack('<I', f.read(4))[0]


def naglowek(f):
    if f.read(4) != b'BYD2':
        raise ValueError('nieprawidłowe dane osiedla')
    return f.read(liczba(f)), liczba(f)


def siatki(f, n):
    for _ in range(n):
        g = f.read(liczba(f))
        m = f.read(liczba(f))
        nv, ni = liczba(f), liczba(f)
        ile = nv*56 + ni*4
        dane = f.read(ile)
        if len(dane) != ile:
            raise EOFError('niepełna siatka BYD2')
        yield g, m, nv, ni, dane


def stadion(g):
    return g.partition(b'#')[0] in (b'stadion', b'stadion_tasma', b'stadion_sygnaly')


@contextmanager
def otworz_byd2(path, mode='rb'):
    """Zachowaj możliwość seek w analizach, bez trzymania całego świata w RAM."""
    path = Path(path)
    if mode != 'rb':
        raise ValueError('tylko odczyt')
    with gzip.open(path, 'rb') as f:
        if path.name != 'osiedle.bin' or suma(path) != BAZA:
            yield f
            return
        plik = path.with_name('stadion_r1.bin')
        if suma(plik) != STADION:
            raise ValueError('niewłaściwa wersja stadionu')
        with gzip.open(plik, 'rb') as st, TemporaryFile() as cel:
            h, n = naglowek(f)
            _, nowe = naglowek(st)
            pack = lambda i: struct.pack('<I', i)
            cel.write(b'BYD2' + pack(len(h)) + h)
            pole = cel.tell()
            cel.write(pack(0))
            ile = 0

            def zapisz(g, m, nv, ni, dane):
                nonlocal ile
                cel.write(pack(len(g)) + g + pack(len(m)) + m + pack(nv) + pack(ni))
                cel.write(dane)
                ile += 1

            podstawiono = False
            for rekord in siatki(f, n):
                if not stadion(rekord[0]):
                    zapisz(*rekord)
                elif not podstawiono:
                    for nowy in siatki(st, nowe):
                        if not stadion(nowy[0]):
                            raise ValueError('obiekt spoza stadionu')
                        zapisz(*nowy)
                    podstawiono = True
            if not podstawiono or f.read(1) or st.read(1):
                raise ValueError('niezgodna liczba rekordów')
            cel.seek(pole)
            cel.write(pack(ile))
            cel.seek(0)
            yield cel
