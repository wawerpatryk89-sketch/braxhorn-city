"""Adapter układu ulicy X1130. Sam import nie zmienia projektu.
W kopii projektu, na końcu layout.py po wszystkich innych rejestracjach:
    from wille_x1130 import wykroje
    DRIVE_MOUTHS, MOUTH_CUTS = wykroje(DRIVE_MOUTHS, MOUTH_CUTS)
Każda para współrzędnych w metrach planu. K stosuje generator sceny.
"""
from math import isclose

# Środek posesji Z, oś wjazdu Z, oś ścieżki Z. Front od zachodu.
POSESJE = (
    (116.0, 128.0, 120.0),
    (241.0, 229.0, 240.0),
    (428.5, 441.5, 430.5),
    (602.0, 589.0, 601.0),
    (750.0, 763.0, 750.0),
    (900.0, 886.0, 900.0),
)

def elementy():
    for i, (c, w, p) in enumerate(POSESJE, 1):
        # Krawężnik otwarty na 7 + 2 * 3. Fartuch na chodniku i oba narożniki R3.
        mouth = ('WILLE_X1130_%02d' % i, 1140., w - 6.5, 1140., w + 6.5)
        strips = [(1140., w - 3.5, 7., 7.), (1140., w - 6.5, 3., 3.), (1140., w + 3.5, 3., 3.)]
        # Dokładnie do granic nawierzchni GLB. Wcięcia pozwalają też na nieckę basenu.
        strips += [(1147., w - 3.5, 7., 7.), (1147., p - .85, 7., 1.70), (1154., c - 38., 45.5, 76.)]
        yield mouth, strips

def wykroje(drive_mouths, mouth_cuts):
    """Zwraca nowe listy w pamięci. Sprawdza konflikt z aktualnym rejestrem i nie zapisuje plików."""
    mouths = list(drive_mouths)
    cuts = list(mouth_cuts)
    if any(m[0].startswith('WILLE_X1130_') for m in mouths):
        raise ValueError('Zjazdy X1130 są już dodane.')
    old = [m for m in mouths if m[0] == 'OSIEDLE_MORZE']
    if old:
        # Usunąć wyłącznie dawny wlot Z212.5. WILLA3 i OSIEDLE_POLNOC pozostają.
        if len(old) != 1 or not isclose(old[0][1],1140.) or not isclose(old[0][3],1140.) or not isclose(old[0][2] + old[0][4], 425.):
            raise ValueError('Zmiana parametrów wlotu OSIEDLE_MORZE. Ponownie sprawdź geometrię.')
        mouths.remove(old[0])
        j = (old[0][4] - old[0][2]) * .5 - 3.
        def match(r, ref):
            return len(r)==4 and all(isclose(a,b,rel_tol=0.,abs_tol=1.e-6) for a,b in zip(r,ref))
        expected = [(1140.,212.5-j,7.,2*j),(1140.,212.5-j-3.,3.,3.),(1140.,212.5+j,3.,3.)]
        for ref in expected:
            rows = [r for r in cuts if match(r,ref)]
            if len(rows)!=1: raise ValueError('Nieoczekiwany dawny wykroj chodnika Z212.5.')
            cuts.remove(rows[0])
        rows=[r for r in cuts if isclose(r[0],1147.) and isclose(r[2],53.) and isclose(r[1]+r[3]*.5,212.5) and 10.<r[3]<11.]
        if len(rows)!=1: raise ValueError('Nieoczekiwany dawny łącznik Z212.5.')
        cuts.remove(rows[0])
    for m, rects in elementy():
        for oid,x,z,x1,z1 in mouths:
            if min(x,x1)<=1140.<=max(x,x1) and max(min(z,z1),m[2]) < min(max(z,z1),m[4]):
                raise ValueError('Kolizja wjazdów %s i %s.' % (oid,m[0]))
        for a,b,w,h in rects:
            for x,z,u,v in cuts:
                if min(x+u,a+w)>max(a,x)+1e-6 and min(z+v,b+h)>max(z,b)+1e-6:
                    raise ValueError('Kolizja rezerwacji %s z %s.' % (m[0], (x,z,u,v)))
        mouths.append(m)
        cuts.extend(rects)
    return mouths, cuts
