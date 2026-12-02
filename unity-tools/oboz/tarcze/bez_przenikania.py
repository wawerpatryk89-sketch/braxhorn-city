#!/usr/bin/env python3
"""OBÓZ — kontrola ZASADY BEZ PRZENIKANIA dla treningu na tarczach (właściciel 1.12, 23:02).

„Jeżeli dojdzie ręka … to nie wejdzie w ciało, tylko dojdzie do niej i dalej nie przejdzie.”
Sprawdza zapisane ułożenie (tarcze_liczby.json) na PEŁNYCH SIATKACH postaci z eksportu Areny, klatka po klatce:
  • ciało Braxa w poduszce którejkolwiek tarczy — przed trafieniem i po nim (po trafieniu tarcza ustępuje o tabelę
    „ugiecie”, tak jak w grze; cios kończy się w klatce „koniec”),
  • czy tarcza w klatce trafienia DOTYKA pięści / stopy (szczelina do 15 mm),
  • całe ciało Braxa w ciele Nyxy (z rękami i tarczami w ułożeniu z danych),
  • ciało Nyxy (bez dłoni i przedramion, które trzymają tarcze) w poduszkach jej tarcz,
  • dwie tarcze Nyxy w sobie nawzajem.
Niczego nie zmienia. Użycie: python3 bez_przenikania.py <SourceData Areny>   (kod wyjścia 1, gdy coś przenika > PROG)
"""
import json
import os
import sys

import numpy as np

PROG = .005                      # 5 mm — dokładność siatek i próbkowania klatek
PODUSZKA = (.105, -.31, .09, .035, .145)     # pół szerokości, y od–do, z tył–przód w osiach tarczy (oboz_nowe.tarcza_tajska)


def w_poduszce(V, M):
    L = (V - M[:3, 3]) @ M[:3, :3]; px, y0, y1, z0, z1 = PODUSZKA
    wsr = (np.abs(L[:, 0]) < px) & (L[:, 1] > y0) & (L[:, 1] < y1) & (L[:, 2] > z0) & (L[:, 2] < z1)
    return float((z1 - L[wsr, 2]).max()) if wsr.any() else 0.


def w_ciele(V, VN):
    """Głębokość [m] punktów V pod skórą siatki VN (pozycje + normalne): najbliższy wierzchołek do 8 cm i strona normalnej."""
    from scipy.spatial import cKDTree
    d, i = cKDTree(VN[:, :3]).query(V, distance_upper_bound=.08); ok = np.isfinite(d)
    if not ok.any(): return 0.
    return float(max(0., (-np.einsum('ij,ij->i', V[ok] - VN[i[ok], :3], VN[i[ok], 3:6])).max()))


def odstep(V, M):
    """Szczelina [m] między przodem poduszki a najbliższym punktem V nad poduszką (None = nic nad poduszką)."""
    L = (V - M[:3, 3]) @ M[:3, :3]; px, y0, y1, z0, z1 = PODUSZKA
    nad = (np.abs(L[:, 0]) < px) & (L[:, 1] > y0) & (L[:, 1] < y1) & (L[:, 2] >= z1) & (L[:, 2] < z1 + .5)
    return float((L[nad, 2] - z1).min()) if nad.any() else None


def main():
    sys.argv = [sys.argv[0]] + sys.argv[1:2]
    import tarcze_dane as T
    B, N = T.B, T.N
    L = json.load(open(os.path.join(T.TU, 'tarcze_liczby.json'), encoding='utf-8'))
    dB, dN = B.dominujace(), N.dominujace()
    bez_rak = np.ones(len(dN), bool)
    for s in ('Left', 'Right'): bez_rak &= ~(np.char.startswith(dN, 'mixamorig' + s + 'Hand') | (dN == 'mixamorig' + s + 'ForeArm'))
    zle = 0
    print('%-9s %-13s | w tarczy przed trafieniem | szczelina przy trafieniu | w tarczy po (tarcza ustępuje) | ustąpienie | Brax w Nyxie | Nyxa w tarczy | tarcza w tarczy | brzeg dołka w Braxie (dołek)   [cm]'
          % ('cios', 'akcja'))
    for r in L['ciosy']:
        c, akcja, fr, koniec = r['cios'], r['akcja'], r['klatka'], L['koniec'][r['cios']]
        ust = T.Ust(r['D'], r.get('z')); lok = N.lokal(*T.BAZA_NYXY)
        if T.CIOSY[c].get('przysiad'): N.przysiad(lok, T.CIOSY[c]['przysiad'], np.array([1., 0, 0]))
        Ms = []; celowe = []
        for reka, t in r['tarcze'].items():
            W, E, U, Nn = (np.array(t[k]) for k in ('nadgarstek', 'lokiec', 'U', 'N'))
            N.ik_zawias(lok, reka, ust.do(W), ust.do(E)); Ms.append(T.macierz_tarczy(W, U, Nn)); celowe.append(t['rola'] != 'garda')
        VN = N.skin(N.swiat(lok)); VN[:, :3] = VN[:, :3] @ ust.R.T + ust.p; VN[:, 3:6] = VN[:, 3:6] @ ust.R.T
        strona = 'Left' if r['kosc'].startswith('Left') else 'Right'
        if 'Hand' in r['kosc']: maska = np.char.startswith(dB, 'mixamorig' + strona + 'Hand') | (dB == 'mixamorig' + strona + 'ForeArm')
        else: maska = np.isin(dB, ['mixamorig' + strona + k for k in ('Foot', 'ToeBase', 'Toe_End', 'Leg')])
        ug = r.get('ugiecie', [0.])
        def tarcze_w(f):                                   # tarcze w klatce f: celowe cofnięte o ugięcie z tabeli (jak w grze)
            u = ug[min(max(f - fr, 0), len(ug) - 1)] if f >= fr else 0.
            wyn = []
            for M, cel in zip(Ms, celowe):
                M2 = M.copy()
                if cel: M2[:3, 3] = M[:3, 3] - M[:3, 2] * u
                wyn.append(M2)
            return wyn
        przed = po = cialo = sama = 0.; szcz = None
        for f in range(max(0, fr - 10), koniec + 1):
            V = B.skin(B.swiat(B.lokal(akcja, f)))[:, :3]; Mf = tarcze_w(f)
            g = max(w_poduszce(V, M) for M in Mf)
            if f < fr: przed = max(przed, g)
            else: po = max(po, g)
            if f == fr:
                o = [x for x in (odstep(V[maska], M) for M, cel in zip(Mf, celowe) if cel) if x is not None]
                szcz = min(o) if o else None
            cialo = max(cialo, w_ciele(V, VN))                 # CAŁY Brax (nie tylko kończyna bijąca) kontra ciało Nyxy
            sama = max(sama, max(w_poduszce(VN[bez_rak, :3], M) for M in Mf))
        dwie = T.tarcza_w_tarczy(Ms[0], Ms[1])
        # wgniecenie poduszki: tarcza wysunięta o głębokość dołka × faza; czy brzeg dołka wchodzi w Braxa (klatki styku…końca)
        g_ = r.get('wgniecenie') or {}; dolek = 0.
        if g_.get('glebokosc', 0) > 0:
            Mw = Ms[list(r['tarcze']).index(g_['reka'])]; px, y0, y1, z0, z1 = PODUSZKA
            for f in range(fr, min(koniec, fr + 16) + 1):
                a = max(T.faza_wgniecenia((f - fr) / 60.), 1. if f == fr else 0.)
                if a <= 0: continue
                M2 = Mw.copy(); M2[:3, 3] = Mw[:3, 3] - Mw[:3, 2] * (ug[min(f - fr, len(ug) - 1)] - a * g_['glebokosc'])
                Lw = (B.skin(B.swiat(B.lokal(akcja, f)))[:, :3] - M2[:3, 3]) @ M2[:3, :3]
                nad = (np.abs(Lw[:, 0]) < px) & (Lw[:, 1] > y0) & (Lw[:, 1] < y1) & (Lw[:, 2] > z1 - .1) & (Lw[:, 2] < z1 + .05)
                if not nad.any(): continue
                rr = np.maximum(0., np.hypot(Lw[nad, 0] - g_['srodek'][0], Lw[nad, 1] - g_['srodek'][1]) - g_['r0'])
                powierzchnia = z1 - a * g_['glebokosc'] * np.exp(-rr ** 2 / (2 * T.WGN_SIGMA ** 2))      # lico poduszki z dołkiem
                dolek = max(dolek, float((powierzchnia - Lw[nad, 2]).max()))
        wynik = (przed, po, cialo, sama, dwie, dolek); zle += sum(x > PROG for x in wynik) + (szcz is None or szcz > .015)
        print('%-9s %-13s | %24.1f | %24s | %29.1f | %10.1f | %12.1f | %13.1f | %15.1f | %10.1f (%.1f)' % (
            c, akcja, przed * 100, '-' if szcz is None else '%.1f' % (szcz * 100), po * 100, max(ug) * 100, cialo * 100, sama * 100, dwie * 100, max(0., dolek) * 100, g_.get('glebokosc', 0) * 100))
    print('PRZENIKANIE: %d pomiarów poza normą (próg %.0f mm, szczelina do 15 mm)' % (zle, PROG * 1000) if zle else 'BEZ PRZENIKANIA: wszystko w normie (próg %.0f mm, tarcza dotyka pięści / stopy)' % (PROG * 1000))
    return 1 if zle else 0


if __name__ == '__main__':
    sys.exit(main())
