#!/usr/bin/env python3
"""OBÓZ — kontrola ZASADY BEZ PRZENIKANIA dla treningu na tarczach (właściciel 1.12, 23:02).

„Jeżeli dojdzie ręka … to nie wejdzie w ciało, tylko dojdzie do niej i dalej nie przejdzie.”
Sprawdza zapisane ułożenie (tarcze_liczby.json) na PEŁNYCH SIATKACH postaci z eksportu Areny, klatka po klatce:
  • ciało Braxa w poduszce którejkolwiek tarczy — przed trafieniem i po nim,
  • kończyna uderzająca Braxa w ciele Nyxy,
  • ciało Nyxy (bez dłoni i przedramion, które trzymają tarcze) w poduszkach jej tarcz.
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


def main():
    sys.argv = [sys.argv[0]] + sys.argv[1:2]
    import tarcze_dane as T
    B, N = T.B, T.N
    L = json.load(open(os.path.join(T.TU, 'tarcze_liczby.json'), encoding='utf-8'))
    dB, dN = B.dominujace(), N.dominujace()
    bez_rak = np.ones(len(dN), bool)
    for s in ('Left', 'Right'): bez_rak &= ~(np.char.startswith(dN, 'mixamorig' + s + 'Hand') | (dN == 'mixamorig' + s + 'ForeArm'))
    zle = 0
    print('%-9s %-13s | Brax w poduszce: przed trafieniem / po | kończyna w ciele Nyxy | ciało Nyxy w tarczy   [cm]' % ('cios', 'akcja'))
    for r in L['ciosy']:
        c, akcja, fr, koniec = r['cios'], r['akcja'], r['klatka'], L['koniec'][r['cios']]
        ust = T.Ust(r['D']); lok = N.lokal(*T.BAZA_NYXY)
        if T.CIOSY[c].get('przysiad'): N.przysiad(lok, T.CIOSY[c]['przysiad'], np.array([1., 0, 0]))
        Ms = []
        for reka, t in r['tarcze'].items():
            W, E, U, Nn = (np.array(t[k]) for k in ('nadgarstek', 'lokiec', 'U', 'N'))
            N.ik_zawias(lok, reka, ust.do(W), ust.do(E)); Ms.append(T.macierz_tarczy(W, U, Nn))
        VN = N.skin(N.swiat(lok)); VN[:, :3] = VN[:, :3] @ ust.R.T + ust.p; VN[:, 3:6] = VN[:, 3:6] @ ust.R.T
        strona = 'Left' if r['kosc'].startswith('Left') else 'Right'
        if 'Hand' in r['kosc']: maska = np.char.startswith(dB, 'mixamorig' + strona + 'Hand') | (dB == 'mixamorig' + strona + 'ForeArm')
        else: maska = np.isin(dB, ['mixamorig' + strona + k for k in ('Foot', 'ToeBase', 'Toe_End', 'Leg')])
        przed = po = cialo = 0.
        for f in range(max(0, fr - 10), koniec + 1):
            V = B.skin(B.swiat(B.lokal(akcja, f)))[:, :3]
            g = max(w_poduszce(V, M) for M in Ms)
            if f <= fr: przed = max(przed, g)
            else: po = max(po, g)
            cialo = max(cialo, w_ciele(V[maska], VN))
        sama = max(w_poduszce(VN[bez_rak, :3], M) for M in Ms)
        wynik = (przed, po, cialo, sama); zle += sum(x > PROG for x in wynik)
        print('%-9s %-13s | %19.1f / %-4.1f | %21.1f | %19.1f' % ((c, akcja) + tuple(x * 100 for x in wynik)))
    print('PRZENIKANIE: %d pomiarów ponad %.0f mm' % (zle, PROG * 1000) if zle else 'BEZ PRZENIKANIA: wszystko w normie')
    return 1 if zle else 0


if __name__ == '__main__':
    sys.exit(main())
