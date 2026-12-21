"""MM127. Reconstruct only the three verified close-up Prestige models before Unity import."""
from pathlib import Path
import gzip
import hashlib
import json
import os
import struct

GARAGE = ('E7', 'GT4', 'S9')


def glb(data):
    magic, version, size, n, kind = struct.unpack_from('<4sIII4s', data)
    if (magic, version, size, kind) != (b'glTF', 2, len(data), b'JSON'):
        raise ValueError('Nieprawidłowy nagłówek modelu')
    pos = 28 + n
    if struct.unpack_from('<I4s', data, pos - 8) != (len(data)-pos, b'BIN\0'):
        raise ValueError('Nieprawidłowe dane siatki')
    return json.loads(data[20:20+n]), pos


def reconstruct(source, packet):
    patch = gzip.decompress(packet)
    kind, before, after, prefix, length = struct.unpack_from('<4s32s32sII', patch)
    if kind != b'BXG3' or hashlib.sha256(source).digest() != before:
        raise ValueError('Niezgodna wersja bazowa auta')
    old, pos = glb(source)
    if length != len(source)-pos or not 28 <= prefix <= len(patch)-76:
        raise ValueError('Nieprawidłowy zakres danych V3')
    result = patch[76:76+prefix] + source[pos:] + patch[76+prefix:]
    if hashlib.sha256(result).digest() != after:
        raise ValueError('Błąd weryfikacji wlewu V3')
    doc, start = glb(result)
    names = [n.get('name') for n in doc['nodes']]
    if (start != prefix or names[:len(old['nodes'])] != [n.get('name') for n in old['nodes']]
            or len(doc.get('animations', [])) != len(old.get('animations', [])) + 2
            or doc['animations'][:-2] != old.get('animations', [])
            or any(names.count(n) != 1 for n in ('BX_FuelPort', 'BX_FuelSocket', 'BX_FuelFlap', 'BX_NozzleSeat'))):
        raise ValueError('Utracone węzły lub animacje modelu')
    return result


def prepare(project):
    base = Path(project) / 'Assets/Braxhorn'
    folder = base / 'WlewyV3'
    for car in GARAGE:
        path = folder / (car+'.glb')
        if not path.with_suffix('.glb.meta').is_file():
            raise FileNotFoundError('Brak GUID dla ' + car)
        data = reconstruct((base / 'Prestige' / path.name).read_bytes(), path.with_suffix('.bytes').read_bytes())
        if path.is_file() and path.read_bytes() == data:
            continue
        temp = path.with_suffix('.glb.tmp')
        temp.write_bytes(data)
        os.replace(temp, path)
