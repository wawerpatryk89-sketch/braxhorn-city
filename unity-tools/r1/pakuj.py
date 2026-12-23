"""Etap C: tekstury ASTC 6x6 z mipmapami i pliki paczek dla telefonu.

python3 pakuj.py KATALOG_B KATALOG_PACZEK SCIEZKA_ASTCENC
Paczka: 'R1PK' + długość spisu + spis JSON (nazwa -> [przesunięcie, długość]) + dane. Gra czyta z niej wprost, bez rozpakowywania.
"""
import collections
import concurrent.futures as cf
import gzip
import hashlib
import json
import os
import struct
import subprocess
import sys
import tempfile
from pathlib import Path

import cv2
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from grupy import postac  # noqa: E402

LIMIT = 1_900_000_000
KLASY = (512, 1024)


def koduj(a):
    zrodlo, bok, normalna, enc = a
    im = cv2.imread(zrodlo, cv2.IMREAD_UNCHANGED)
    if im.dtype != np.uint8:
        im = (im / 257).astype(np.uint8)
    im = cv2.cvtColor(im, cv2.COLOR_GRAY2BGRA) if im.ndim == 2 else cv2.cvtColor(im, cv2.COLOR_BGR2BGRA) if im.shape[2] == 3 else im
    out = bytearray()
    with tempfile.TemporaryDirectory() as t:
        b = bok
        while True:
            m = cv2.resize(im, (b, b), interpolation=cv2.INTER_AREA if max(im.shape[:2]) >= b else cv2.INTER_CUBIC)
            cv2.imwrite(t + '/a.png', cv2.flip(m, 0), [cv2.IMWRITE_PNG_COMPRESSION, 1])
            r = subprocess.run([enc, '-cl' if normalna else '-cs', t + '/a.png', t + '/a.astc', '6x6', '-fast', '-silent', '-j', '1'], capture_output=True)
            if r.returncode:
                raise RuntimeError(zrodlo + ' ' + r.stderr.decode()[-200:])
            d = Path(t + '/a.astc').read_bytes()[16:]
            assert len(d) == ((b + 5) // 6) ** 2 * 16
            out += d
            if b == 1:
                break
            b //= 2
    return bytes(out)


def main():
    kat, out, enc = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3]
    out.mkdir(parents=True, exist_ok=True)
    m = json.loads((kat / 'miasto.json').read_text(encoding='utf-8')); zr = json.loads((kat / 'zrodla_tekstur.json').read_text())
    uzycie = collections.Counter()
    for s in m['sektory']:
        for t in {m['materialy'][i][k] for w in s['warstwy'].values() for i in w['mat'] for k in ('t', 'e')} - {-1}:
            uzycie[t] += 1
    prace = []
    for i, t in enumerate(m['tekstury']):
        if not uzycie[i]:
            continue
        t['bok'] = KLASY[1] if max(t['w'], t['h']) >= 700 else KLASY[0]
        t['wspolna'] = uzycie[i] >= 4
        prace.append((i, (zr[i], t['bok'], False, enc)))
    print(f'C tekstury: {len(prace)} używanych z {len(zr)}, wspólnych {sum(m["tekstury"][i].get("wspolna", False) for i, _ in prace)}', flush=True)
    pliki = {}
    with cf.ThreadPoolExecutor(os.cpu_count()) as ex:
        for (i, _), d in zip(prace, ex.map(lambda p: koduj(p[1]), prace)):
            pliki[f't{i}'] = d
    for f in sorted((kat / 'sektory').glob('*.bin')):
        pliki['s' + f.stem] = f.read_bytes()
    # postacie z Blendera, z ruchami zapisanymi w Blenderze
    ps, pmat, ptek, bylo = [], [], {}, set()
    for d in sorted(Path(x) for x in sys.argv[4:]):
        op = json.loads((d / 'materialy.json').read_text(encoding='utf-8')); baza = len(pmat)
        for x in op['materialy']:
            t = -1
            if x['tekstura']:
                t = ptek.setdefault(x['tekstura'], (len(ptek), str(d / 'tekstury' / x['tekstura'])))[0]
            kol = [12.92 * c if c <= .0031308 else 1.055 * min(1, c) ** (1 / 2.4) - .055 for c in x['kolor']]
            pmat.append({'t': t, 'kol': kol, 'alfa': x['alfa'], 'wyc': x['wycinanie'], 'szor': x['szorstkosc']})
        for f in op['postacie']:
            b = gzip.decompress((d / f).read_bytes()); n = struct.unpack('<I', b[4:8])[0]; h = json.loads(b[8:8 + n])
            if not postac(h['nazwa']):
                continue
            if h['wysokosc'] < 1.2 or abs(h['punkt'][0]) + abs(h['punkt'][2]) < 8:
                print('C POSTAĆ POZA MIASTEM w tym pliku:', h['nazwa'], h['punkt'], round(h['wysokosc'], 2)); continue
            if h['nazwa'] in bylo:
                continue
            bylo.add(h['nazwa']); h['material'] = [x + baza for x in h['material']]; nh = json.dumps(h, ensure_ascii=False).encode()
            pliki[f'p{len(ps)}'] = gzip.compress(b[:4] + struct.pack('<I', len(nh)) + nh + b[8 + n:], 5)
            ps.append({'plik': f, 'nazwa': h['nazwa'], 'x': h['punkt'][0], 'y': h['punkt'][1], 'z': h['punkt'][2]})
    boki = [0] * len(ptek)
    for i, zr1 in ptek.values():
        boki[i] = 512; pliki[f'pt{i}'] = koduj((zr1, 512, False, enc))
    pliki['postacie.json'] = json.dumps({'materialy': pmat, 'postacie': ps, 'boki': boki}, ensure_ascii=False).encode()
    print(f'C POSTACIE {len(ps)}:', [x['nazwa'] for x in ps], flush=True)
    wersja = hashlib.sha256(json.dumps(m, sort_keys=True).encode() + b''.join(hashlib.sha256(pliki[k]).digest() for k in sorted(pliki))).hexdigest()[:10]
    m['id'] = wersja
    # podział na paczki: najpierw spis, tekstury wspólne i widok z daleka, potem reszta
    kolej = sorted(pliki, key=lambda k: (0 if k.endswith('_d') or k[0] == 't' and k[1:].isdigit() and m['tekstury'][int(k[1:])]['wspolna'] else 1, k))
    grupy, r = [[]], 0
    for k in kolej:
        if r + len(pliki[k]) > LIMIT:
            grupy.append([]); r = 0
        grupy[-1].append(k); r += len(pliki[k])
    # układ czytany przez JsonUtility w grze (bez słowników)
    m = {'id': wersja, 'bok': m['bok'], 'materialy': m['materialy'],
         'tekstury': [{'bok': t.get('bok', 0), 'wspolna': bool(t.get('wspolna')), 'sr': t['srednia']} for t in m['tekstury']],
         'sektory': [{'x': s['x'], 'z': s['z'], 'w': [{'k': k, **v} for k, v in s['warstwy'].items()]} for s in m['sektory']]}
    pliki['miasto.json'] = json.dumps(m, ensure_ascii=False, separators=(',', ':')).encode('utf-8'); grupy[0].insert(0, 'miasto.json')
    for n, g in enumerate(grupy, 1):
        poz, sp = 0, {}
        for k in g:
            sp[k] = [poz, len(pliki[k])]; poz += len(pliki[k])
        nagl = json.dumps({'id': wersja, 'czesc': n, 'z': len(grupy), 'n': list(sp), 'p': [v[0] for v in sp.values()], 'd': [v[1] for v in sp.values()]}, separators=(',', ':')).encode()
        nagl += b' ' * (-(len(nagl) + 8) % 16)
        p = out / f'miasto-r1-{wersja}-{n}z{len(grupy)}.paczka'
        with p.open('wb') as f:
            f.write(b'R1PK' + struct.pack('<I', len(nagl)) + nagl)
            for k in g:
                f.write(pliki[k])
        print(f'C PACZKA {p.name} {p.stat().st_size / 1e6:.0f} MB plików {len(g)}', flush=True)
    print('C WAGA', {k: round(sum(len(v) for n, v in pliki.items() if n.startswith(k)) / 1e6) for k in ('t', 's')})


if __name__ == '__main__':
    main()
