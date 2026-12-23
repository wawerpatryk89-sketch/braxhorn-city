"""Etap B: dane pośrednie z Blendera -> paczki miasta czytane wprost przez grę (bez Unity).

python3 paczki.py WYNIK KATALOG_A [KATALOG_A ...]
Sektor = kwadrat BOK jednostek. Warstwy: d (z daleka, całe miasto), z (z zewnątrz), w (wnętrza i drobne rzeczy), k (kolizje).
Obiekt bez miejsca, materiału albo tekstury zatrzymuje pracę i trafia na listę. Nic nie jest zastępowane.
"""
import collections
import hashlib
import json
import math
import struct
import sys
import zlib
from pathlib import Path

import cv2
import meshoptimizer as mo
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from grupy import postac  # noqa: E402

K = 1.294
BOK = 64.0
VER = 3
# Błąd uproszczenia w jednostkach gry i najmniejszy obiekt danej warstwy
BLAD = {'z': .02, 'w': .008, 'd': .45, 'k': .04}
MIN_D, MIN_K, MAX_W = 3.2, .30, 1.9
TEX = 1024
# Nowsza wersja z osobnego pliku wypiera poprzednią w tym samym miejscu (tak samo jak w scenie zbiorczej R1_Studio)
WYPARTE_GRUPY = {'k242', 'pierzeja_z1', 'o97', 'stadion_tasma'}
WYPARTE_KOLEKCJE = ('03  /  Stadion przy Sportowej',)          # pełny stadion jest w R1_BDG_Stadion
POMIN_TYP = {'lod1', 'lod2', 'bill', 'far', 'off', 'skin'}


def lin2srgb(x):
    x = np.clip(np.asarray(x, np.float64), 0, 1)
    return np.where(x <= .0031308, 12.92 * x, 1.055 * x ** (1 / 2.4) - .055)


class Zrodlo:
    def __init__(self, kat):
        self.kat = Path(kat)
        self.d = json.loads((self.kat / 'dane.json').read_text(encoding='utf-8'))
        self.b = np.memmap(self.kat / 'siatki.bin', np.uint8, 'r')
        self.lod = {}; self.odc = {}

    def siatka(self, i):
        s = self.d['siatki'][i]
        w = np.frombuffer(self.b[s['poz']:s['poz'] + s['wierzcholki'] * 40].tobytes(), '<f4').reshape(-1, 10)
        return w, [(m, np.frombuffer(self.b[p:p + n * 12].tobytes(), '<i4').reshape(-1, 3)) for m, p, n in s['czesci']]

    def odcisk(self, i):
        if i not in self.odc:
            w, cz = self.siatka(i)
            self.odc[i] = hashlib.md5(np.round(w[:, :3] * 200).astype(np.int32).tobytes()).digest()[:10] + str(sum(len(t) for _, t in cz)).encode()
        return self.odc[i]

    def uproszczona(self, i, skala, blad, klucz):
        """Część siatki po częściach materiałowych; błąd podany w jednostkach gry po przeskalowaniu obiektu."""
        k = (i, klucz, round(math.log2(max(skala, 1e-6)) * 2))
        if k in self.lod:
            return self.lod[k]
        w, cz = self.siatka(i)
        wynik = []
        poz = np.ascontiguousarray(w[:, :3], np.float32)
        # ile trójkątów telefon ma dostać na obiekt tej wielkości; kształt trzyma błąd, limit działa dopiero na obiektach bardzo gęstych
        gra = float((poz.max(0) - poz.min(0)).max()) * skala; razem = max(1, sum(len(t) for _, t in cz))
        limit = {'z': 1200 + 900 * gra, 'w': 260 + 900 * gra, 'k': 200 + 220 * gra, 'd': 60 + 25 * gra}[klucz] if gra < 1.5 * BOK else 1e12
        for m, t in cz:
            t = np.ascontiguousarray(t.ravel(), np.uint32); lim = max(40, limit * len(t) / 3 / razem)
            if self.wyc[m] and len(t) / 3 > lim and klucz != 'k':
                w, t = liscie(w, t, lim)
            elif len(t) >= 36:
                t = self.zmniejsz(w, poz, t, skala, blad, klucz, self.d['siatki'][i]['nazwa'], self.bez_uv[m])
                for r in (3, 9, 27):
                    if len(t) / 3 <= lim:
                        break
                    t = self.zmniejsz(w, poz, np.ascontiguousarray(t, np.uint32), skala, blad * r, klucz, self.d['siatki'][i]['nazwa'], self.bez_uv[m])
            if len(t):
                wynik.append((m, np.asarray(t).reshape(-1, 3)))
        self.lod[k] = (w, wynik)
        return self.lod[k]


def liscie(w, t, lim):
    """Korona z tysięcy kart liści: zostaje równomierna część kart, powiększona tak, żeby korona była tak samo gęsta."""
    t3 = t.reshape(-1, 3).astype(np.int64); n = int(t3.max()) + 1; rod = np.arange(n)
    for _ in range(40):
        m = rod[t3].min(1); nowy = rod.copy(); np.minimum.at(nowy, t3.ravel(), np.repeat(m, 3)); nowy = nowy[nowy]
        if (nowy == rod).all():
            break
        rod = nowy
    kom = rod[t3[:, 0]]; u, kom, ile = np.unique(kom, return_inverse=True, return_counts=True); f = lim / len(t3)
    if len(u) < 8:
        return w, t
    zost = (np.arange(len(u)) * .6180339887 % 1) < f; tr = t3[zost[kom]]; kt = kom[zost[kom]]
    if not len(tr):
        return w, t
    uz, nowe = np.unique(tr, return_inverse=True); v = w[uz].copy(); kv = np.zeros(len(uz), np.int64); kv[nowe.ravel()] = np.repeat(kt, 3)
    su = np.zeros((len(u), 3)); np.add.at(su, kv, v[:, :3]); li = np.bincount(kv, minlength=len(u))[:, None]; sr = su / np.maximum(1, li)
    v[:, :3] = sr[kv] + (v[:, :3] - sr[kv]) * min(1.9, f ** -.5)
    return np.concatenate([w, v.astype(np.float32)]), (nowe.reshape(-1, 3) + len(w)).ravel().astype(np.uint32)


def _zmniejsz(self, w, poz, t, skala, blad, klucz, nazwa, bez_uv):
    """Łączy wierzchołki rozdzielone samą normalną (płaskie cieniowanie), upraszcza, potem przywraca normalne z oryginału."""
    uz = np.unique(t)
    kl = np.round(poz[uz] / max(1e-6, .0005 / max(skala, 1e-6))).astype(np.int64)
    if not (bez_uv or klucz in 'dk'):
        kl = np.column_stack([kl, np.round(w[uz, 6:8] * 2048).astype(np.int64)])
    _, pierwszy, grupa = np.unique(kl, axis=0, return_index=True, return_inverse=True); grupa = grupa.ravel()
    p = np.ascontiguousarray(poz[uz][pierwszy], np.float32)
    mapa = np.zeros(int(uz.max()) + 1, np.int64); mapa[uz] = grupa
    idx = np.ascontiguousarray(mapa[t], np.uint32)
    roz = max(1e-9, float((p.max(0) - p.min(0)).max()))
    dst = np.zeros(len(idx), np.uint32); err = np.zeros(1, np.float32)
    e = float(min(.9, blad / max(skala, 1e-9) / roz)); cel = max(3, int(len(idx) * (.004 if klucz == 'd' else .01)) // 3 * 3)
    try:
        n = mo.simplify(dst, idx, p, target_index_count=cel, target_error=e, options=0, result_error=err)
        if klucz == 'd' and n > max(300, len(idx) * .08):
            n = mo.simplify_sloppy(dst, idx, p, target_index_count=max(300, int(len(idx) * .05) // 3 * 3), target_error=e, result_error=err)
    except Exception as x:
        raise RuntimeError(f'uproszczenie siatki {nazwa}: {x}')
    if n >= len(t) * .98 or n < 3:
        return t if n >= 3 else (t if klucz == 'z' or klucz == 'w' else t[:0])
    g = dst[:n].reshape(-1, 3).astype(np.int64)
    a, b, c = p[g[:, 0]], p[g[:, 1]], p[g[:, 2]]
    f = np.cross(b - a, c - a); dl = np.linalg.norm(f, axis=1); ok = dl > 1e-14
    g, f = g[ok], f[ok] / dl[ok, None]
    # kandydaci grupy posortowani; dla każdego rogu wierzchołek o normalnej najbliższej ścianie
    kol = np.argsort(grupa, kind='stable'); pocz = np.searchsorted(grupa[kol], np.arange(len(p) + 1))
    ile = np.diff(pocz); rog = g.ravel(); fn = np.repeat(f, 3, 0)
    # orientacja: siatki w układzie gry mają trójkąty odwrócone względem normalnych pliku
    znak = np.sign((np.cross(poz[t[1::3]] - poz[t[0::3]], poz[t[2::3]] - poz[t[0::3]]) * w[t[0::3], 3:6]).sum()) or 1.
    wyb = kol[pocz[rog]].copy(); naj = (w[uz[wyb], 3:6] * fn).sum(1) * znak
    for j in range(1, int(ile[rog].max()) if len(rog) else 0):
        ma = np.nonzero(ile[rog] > j)[0]
        kan = kol[pocz[rog[ma]] + j]; do = (w[uz[kan], 3:6] * fn[ma]).sum(1) * znak
        lep = do > naj[ma] + 1e-4; naj[ma[lep]] = do[lep]; wyb[ma[lep]] = kan[lep]
        if j > 40:
            break
    return uz[wyb]


Zrodlo.zmniejsz = _zmniejsz


def warstwa(o, roz):
    """Mieszkania i wnętrza osobno od brył, żeby telefon czytał je dopiero przy wejściu."""
    s = ' '.join(o['kolekcje']); d = o['dane']
    if 'Lokale  /  ' in s or 'Poziom' in d and 'dach' not in s:
        return 'w'
    if o['plik'] in ('R1_Wnetrza', 'R1_sklepy') or 'Towar' in s or 'Obsługa' in s:
        return 'w'
    return 'w' if roz < MAX_W else 'z'


def main():
    out = Path(sys.argv[1]); (out / 'sektory').mkdir(parents=True, exist_ok=True)
    zr = [Zrodlo(k) for k in sys.argv[2:]]
    bledy, stat = [], collections.Counter()
    # --- materiały: jeden wspólny spis, bez powtórzeń ---
    mat, mat_id, teks, teks_id = [], {}, [], {}

    def tekstura(z, n):
        if not n:
            return -1
        if n not in teks_id:
            f = z.kat / 'tekstury' / n
            if not f.is_file():
                bledy.append(['tekstura', n]); return -1
            teks_id[n] = len(teks); teks.append({'plik': n, 'zrodlo': str(f)})
        return teks_id[n]

    for z in zr:
        z.mapa = []
        for b in z.d['braki']:
            bledy.append([z.d['plik'], *b])
        for m in z.d['materialy']:
            if m.get('brak'):
                z.mapa.append(-1); continue
            kol = [round(float(x), 4) for x in lin2srgb(m['kolor'])]
            r = {'t': tekstura(z, m['tekstura']), 'n': tekstura(z, m['normalna']), 'e': tekstura(z, m['mapa_emisji']), 'kol': kol, 'alfa': round(m['alfa'], 3),
                 'wyc': m['wycinanie'], 'szor': round(m['szorstkosc'], 2), 'met': round(m['metal'], 2), 'emi': [round(x, 3) for x in m['emisja']],
                 'sk': round(m['skala'], 4), 'box': round(m['box'], 4)}
            k = json.dumps(r, sort_keys=True)
            if k not in mat_id:
                mat_id[k] = len(mat); mat.append(r)
            z.mapa.append(mat_id[k])
        z.wyc = [i >= 0 and bool(mat[i]['wyc']) for i in z.mapa]
        z.bez_uv = [i < 0 or (mat[i]['t'] < 0 and mat[i]['n'] < 0 and mat[i]['e'] < 0) or bool(mat[i]['box']) for i in z.mapa]
    # --- obiekty do sektorów ---
    sek = collections.defaultdict(lambda: collections.defaultdict(list)); juz = set(); wielkie = []; kawalki = collections.defaultdict(list)
    for z in zr:
        for o in z.d['obiekty']:
            o['plik'] = z.d['plik']
            if str(o['dane'].get('Typ', '')) in POMIN_TYP:
                stat['pominięte kopie LOD'] += 1; continue
            if o['plik'] != 'studio' and str(o['dane'].get('Grupa BYD2', '')) in WYPARTE_GRUPY or o['plik'] == 'R1_Bydgoszcz' and any(k.startswith(WYPARTE_KOLEKCJE) for k in o['kolekcje']):
                stat['wyparte nowszą wersją'] += 1; continue
            if any(postac(k) for k in o['kolekcje']):
                stat['części postaci (osobno)'] += 1; continue
            if o['skora']:
                stat['postacie ze szkieletem (osobno)'] += 1; continue
            w, cz = z.siatka(o['s'])
            m = np.array(o['m'])
            lo, hi = w[:, :3].min(0), w[:, :3].max(0)
            rogi = np.array([[(lo, hi)[i >> j & 1][j] for j in range(3)] for i in range(8)]) @ m[:3, :3].T + m[:3, 3]
            a, b = rogi.min(0), rogi.max(0); roz = float((b - a).max())
            if roz > 9000:
                stat['tło i płaszczyzny kontrolne'] += 1; continue
            if o['ruch']:
                stat['obiekty ruchome'] += 1
            odcisk = (z.odcisk(o['s']), tuple(np.round(m[:3].ravel() * 50).astype(int)))
            if odcisk in juz:
                stat['powtórzenia między plikami'] += 1; continue
            juz.add(odcisk)
            sr = (a + b) / 2
            s = (int(math.floor(sr[0] / BOK)), int(math.floor(sr[2] / BOK)))
            skala = float(np.linalg.norm(m[:3, :3], axis=0).max())
            war = warstwa(o, roz)
            if roz > 1.5 * BOK:
                wielkie.append((z, o['s'], m, skala, roz, war)); sek[s]
            else:
                sek[s][war].append((z, o['s'], m, skala, roz))
            stat['obiekty'] += 1; stat['trójkąty źródła'] += sum(len(t) for _, t in cz)
    if not stat['obiekty']:
        raise SystemExit('BRAK MIASTA: żaden obiekt nie trafił do gry')
    print('B', dict(stat), 'sektorów', len(sek), 'materiałów', len(mat), 'tekstur', len(teks), flush=True)
    # średnia barwa tekstury: wygląd z daleka bez czytania tekstur
    for t in teks:
        im = cv2.imread(t['zrodlo'], cv2.IMREAD_UNCHANGED)
        if im is None:
            bledy.append(['tekstura', t['plik'] + ' nieczytelna']); t['srednia'] = [.5, .5, .5]; continue
        t['w'], t['h'], t['alfa'] = im.shape[1], im.shape[0], bool(im.ndim == 3 and im.shape[2] == 4 and im[..., 3].min() < 250)
        im = im if im.ndim == 3 else cv2.cvtColor(im, cv2.COLOR_GRAY2BGR)
        t['srednia'] = [round(float(x) / 255, 4) for x in cv2.resize(im[..., :3], (1, 1), interpolation=cv2.INTER_AREA)[0, 0][::-1]]

    def czesci(wpis, klucz):
        """Części obiektu w układzie gry: (pozycje, normalne, uv, materiał, trójkąty)."""
        z, i, m, skala, roz = wpis[:5]
        if klucz == 'd' and roz < MIN_D or klucz == 'k' and roz < MIN_K:
            return
        w, cz = z.uproszczona(i, skala, BLAD[klucz], klucz)
        obr = np.linalg.det(m[:3, :3]) < 0
        nm = np.linalg.pinv(m[:3, :3]).T      # obiekt spłaszczony do zera w jednej osi (naklejka) też ma normalne
        for mm, t in cz:
            mi = z.mapa[mm]
            if mi < 0:
                bledy.append(['material', z.d['siatki'][i]['nazwa']]); continue
            x = mat[mi]
            if klucz == 'k' and (x['wyc'] or x['alfa'] < .5 and roz < 1.2) or klucz == 'd' and x['alfa'] < .5:
                continue
            uz, nowe = np.unique(t, return_inverse=True)
            v = w[uz]; p = v[:, :3] @ m[:3, :3].T + m[:3, 3]
            n = v[:, 3:6] @ nm.T; n /= np.maximum(1e-9, np.linalg.norm(n, axis=1, keepdims=True))
            if x['box']:
                # dokładnie jak rzut BOX w Blenderze (X = v0, Z = v1, Y = v2 po zamianie osi)
                c = v[:, :3] * x['box']; nn = v[:, 3:6]; os_ = np.abs(nn).argmax(1)
                r = np.stack([np.column_stack([np.where(nn[:, 0] < 0, 1 - c[:, 2], c[:, 2]), c[:, 1]]),
                              np.column_stack([np.where(nn[:, 1] > 0, 1 - c[:, 2], c[:, 2]), c[:, 0]]),
                              np.column_stack([np.where(nn[:, 2] > 0, 1 - c[:, 0], c[:, 0]), c[:, 1]])], 0)
                uv = r[os_, np.arange(len(v))]
            else:
                uv = v[:, 6:8] * x['sk']
            t2 = nowe.reshape(-1, 3)
            yield p, n, uv, mi, t2[:, [0, 2, 1]] if obr else t2

    def drobniej(p, n, uv, t):
        """Dzieli krawędzie dłuższe niż BOK w połowie. Kryterium zależy tylko od krawędzi, więc sąsiedzi pasują bez szczelin."""
        for _ in range(14):
            e = np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]); dl = np.linalg.norm((p[e[:, 0]] - p[e[:, 1]])[:, [0, 2]], axis=1) > BOK
            if not dl.any():
                break
            es = np.sort(e, 1); uz, rev = np.unique(es[dl], axis=0, return_inverse=True)
            nr = np.full(len(e), -1, np.int64); nr[dl] = len(p) + rev.ravel()
            p = np.concatenate([p, (p[uz[:, 0]] + p[uz[:, 1]]) / 2]); q = n[uz[:, 0]] + n[uz[:, 1]]
            n = np.concatenate([n, q / np.maximum(1e-9, np.linalg.norm(q, axis=1, keepdims=True))]); uv = np.concatenate([uv, (uv[uz[:, 0]] + uv[uz[:, 1]]) / 2])
            a, b, c = t.T; x, y, z_ = nr.reshape(3, -1); wy = []
            ile = (x >= 0).astype(int) * 1 + (y >= 0) * 2 + (z_ >= 0) * 4

            def d(maska, *tr):
                for q3 in tr:
                    wy.append(np.column_stack([k[maska] for k in q3]))
            d(ile == 0, (a, b, c)); d(ile == 1, (a, x, c), (x, b, c)); d(ile == 2, (a, b, y), (a, y, c)); d(ile == 4, (a, b, z_), (z_, b, c))
            d(ile == 3, (x, b, y), (a, x, y), (a, y, c)); d(ile == 6, (y, c, z_), (a, b, y), (a, y, z_)); d(ile == 5, (a, x, z_), (x, b, c), (x, c, z_))
            d(ile == 7, (a, x, z_), (x, b, y), (z_, y, c), (x, y, z_)); t = np.concatenate(wy)
        return p, n, uv, t

    # Wielkie obiekty (teren, jezdnie, całe pierzeje) pocięte na sektory, żeby grunt nigdy nie znikał razem z odległym środkiem
    for wp in wielkie:
        for klucz in ('d', 'z', 'k') if wp[5] == 'z' else ('w', 'k'):
            for p, n, uv, mi, t in czesci(wp, klucz):
                p, n, uv, t = drobniej(p, n, uv, t)
                c = p[t].mean(1); sx = np.floor(c[:, 0] / BOK).astype(int); sz = np.floor(c[:, 2] / BOK).astype(int)
                kod = sx * 100000 + sz; kol = np.argsort(kod, kind='stable'); u, od = np.unique(kod[kol], return_index=True)
                for j, k0 in enumerate(od):
                    tr = t[kol[k0:od[j + 1] if j + 1 < len(od) else None]]; uz, nowe = np.unique(tr, return_inverse=True)
                    s = (int(sx[kol[k0]]), int(sz[kol[k0]])); sek[s]
                    kawalki[s, klucz].append((p[uz], n[uz], uv[uz], mi, nowe.reshape(-1, 3)))
    stat['wielkie obiekty pocięte'] = len(wielkie)

    def zloz(lista, klucz, s):
        """Jedna siatka sektora: pozycje, normalne, uv i numer materiału na wierzchołek."""
        P, N, U, M, T, baza = [], [], [], [], [], 0
        for cz in [c for w in lista for c in czesci(w, klucz)] + kawalki[s, klucz]:
            p, n, uv, mi, t = cz
            P.append(p); N.append(n); U.append(uv); M.append(np.full(len(p), mi, np.uint16)); T.append(t + baza); baza += len(p)
        if not P:
            return None
        return np.concatenate(P), np.concatenate(N), np.concatenate(U), np.concatenate(M), np.concatenate(T)

    spis = {'wersja': VER, 'bok': BOK, 'materialy': mat, 'sektory': []}
    for s in sorted(sek):
        o = np.array([s[0] * BOK, 0., s[1] * BOK])
        wpis = {'x': s[0], 'z': s[1], 'warstwy': {}}
        for klucz, lista in (('d', sek[s]['z']), ('z', sek[s]['z']), ('w', sek[s]['w']), ('k', sek[s]['z'] + sek[s]['w'])):
            g = zloz(lista, klucz, s)
            if g is None:
                continue
            p, n, uv, m, t = g; p = p - o
            if klucz == 'k':
                q = np.round(p / .01).astype(np.int64); _, pick, rev = np.unique(q, axis=0, return_index=True, return_inverse=True)
                t = rev.ravel()[t]; t = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2])]; p = p[pick]
                dane = struct.pack('<4sII', b'R1K3', len(p), len(t)) + p.astype('<f4').tobytes() + t.astype('<u4').tobytes()
            else:
                # kolejność rysowania: nieprzezroczyste, wycinane, przezroczyste
                rodz = np.array([2 if mat[i]['alfa'] < .98 and not mat[i]['wyc'] else 1 if mat[i]['wyc'] else 0 for i in range(len(mat))], np.uint8)[m[t[:, 0]]]
                kol = np.argsort(rodz, kind='stable'); t = t[kol]; ile = np.bincount(rodz, minlength=3)
                w = np.zeros(len(p), dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('uv', '<f4', 2), ('m', '<u2', 2)])
                w['p'] = p; w['n'][:, :3] = np.clip(np.round(n * 127), -127, 127); w['uv'] = uv - np.floor(uv.mean(0)) if klucz == 'd' else uv; w['m'][:, 0] = m
                dane = struct.pack('<4s5I', b'R1S3', len(w), len(t), *[int(x) for x in ile]) + w.tobytes() + t.astype('<u4').tobytes()
            f = out / 'sektory' / f'{s[0]}_{s[1]}_{klucz}.bin'
            z_ = zlib.compress(dane, 6); f.write_bytes(struct.pack('<I', len(dane)) + z_)
            wpis['warstwy'][klucz] = {'b': len(z_) + 4, 'tr': int(len(t)), 'w': int(len(p)), 'lo': [round(float(x), 2) for x in p.min(0)], 'hi': [round(float(x), 2) for x in p.max(0)],
                                     'mat': sorted({int(x) for x in np.unique(m)}) if klucz in 'zw' else []}
            stat['trójkąty ' + klucz] += len(t); stat['MB ' + klucz] += len(z_) / 1e6
        for z in zr:
            z.lod.clear() if len(z.lod) > 6000 else None
        spis['sektory'].append(wpis)
    spis['tekstury'] = [{k: v for k, v in t.items() if k != 'zrodlo'} for t in teks]
    (out / 'miasto.json').write_text(json.dumps(spis, ensure_ascii=False, separators=(',', ':')), encoding='utf-8')
    (out / 'zrodla_tekstur.json').write_text(json.dumps([t['zrodlo'] for t in teks]), encoding='utf-8')
    print('B WYNIK', {k: round(v) for k, v in stat.items()}, flush=True)
    naj = sorted(spis['sektory'], key=lambda x: -x['warstwy'].get('z', {}).get('tr', 0))[:8]
    print('B TRÓJKĄTY NA SEKTOR z:', np.percentile([x['warstwy'].get('z', {}).get('tr', 0) for x in spis['sektory']], [50, 90, 98]).astype(int).tolist())
    print('B NAJCIĘŻSZE', [(x['x'], x['z'], x['warstwy'].get('z', {}).get('tr'), x['warstwy'].get('w', {}).get('tr')) for x in naj])
    rodz = collections.Counter(b[0] if b[0] in ('tekstura', 'material') else b[1] for b in bledy)
    (out / 'braki.json').write_text(json.dumps(bledy, ensure_ascii=False), encoding='utf-8')
    print('B BRAKI', dict(rodz), [' / '.join(map(str, b))[:90] for b in bledy[:25]])


if __name__ == '__main__':
    main()
