"""Miejsca przy krawężniku (P oś c a strona), przystanki (S x z oś) i pętla autobusu (B węzły) z planu miasta -> Resources/ZycieMM/ulice.txt"""
import os, sys
TU = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(TU, '..', 'test_ulice'), os.path.join(TU, '..', '..')]
import miejsca, layout as L
W = os.path.join(TU, *['..'] * 4, 'unity-city', 'Assets', 'Windows', 'Zycie', 'Resources', 'ZycieMM', 'ulice.txt'); m = miejsca.miejsca()
with open(W, 'w') as f:
    f.write('# zapisuje unity-tools/mistrzowie/windows/zycie/ulice.py\n' + ''.join('P %d %g %g %d\n' % q for q in m) + ''.join('S %g %g %d\n' % (x, z, 0 if o == 'x' else 1) for _, x, z, o in L.BUS_STOPS) + 'B 16 17 18 19 15 11 7 6 5 4 8 12\n')
print(len(m), 'miejsc,', len(L.BUS_STOPS), 'przystanków')
