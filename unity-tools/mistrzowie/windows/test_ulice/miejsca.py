"""Wolne miejsca przy krawężniku z planu miasta: z dala od skrzyżowań, zebr, przystanków i wjazdów. Zapis: oś c a strona (metry planu)."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
from layout import X_ROADS, Z_ROADS, BUS_STOPS, TRAM_STOPS, DRIVE_MOUTHS, EXTRA_CROSSINGS

def miejsca(krok=7.5):
    zebry = [(x + 25 if o == 'x' else x, z + 25 if o == 'z' else z, o) for _, x, z, o in TRAM_STOPS] + list(EXTRA_CROSSINGS)
    zebry += [(x - 25 if o == 'x' else x, z - 25 if o == 'z' else z, o) for _, x, z, o in TRAM_STOPS]
    wynik = []
    for os_, linie, wzdluz in ((0, Z_ROADS, X_ROADS), (1, X_ROADS, Z_ROADS)):
        for c in linie:
            for a0, a1 in zip(wzdluz, wzdluz[1:]):
                a = a0 + 48.
                while a <= a1 - 48.:
                    for s in (1, -1):
                        # prawy krawężnik w kierunku jazdy: os x -> z = c - s*8.7; os z -> x = c + s*8.7
                        px, pz = (a, c - s * 10.) if os_ == 0 else (c + s * 10., a)
                        ok = True
                        for _, x, z, o in BUS_STOPS:
                            if (o == 'x') == (os_ == 0) and abs((z if os_ == 0 else x) - c) < 1 and abs((x if os_ == 0 else z) - a) < 40: ok = False
                        for x, z, o in zebry:
                            if (o == 'x') == (os_ == 0) and abs((z if os_ == 0 else x) - c) < 1 and abs((x if os_ == 0 else z) - a) < 9: ok = False
                        for m in DRIVE_MOUTHS:
                            _, x0, z0, x1, z1 = m; x0, x1 = min(x0, x1), max(x0, x1); z0, z1 = min(z0, z1), max(z0, z1)
                            if os_ == 0 and abs(z0 - pz) < 2 and abs(z1 - z0) < 1 and x0 - 5 < px < x1 + 5: ok = False
                            if os_ == 1 and abs(x0 - px) < 2 and abs(x1 - x0) < 1 and z0 - 5 < pz < z1 + 5: ok = False
                        if ok: wynik.append((os_, c, round(a, 1), s))
                    a += krok
    return wynik

if __name__ == '__main__':
    for m in miejsca(): print(*m)
