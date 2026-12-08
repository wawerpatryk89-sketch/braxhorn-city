"""Sygnalizacja świetlna skrzyżowań Miasta Mistrzów (jednostki planu; świat = plan x K).

Właściciel 8.12.2026 22:03: "Na pewno trzeba uwzględnić tak, latarnie światła, znaki na ulicach."

Każde skrzyżowanie siatki z co najmniej trzema wlotami (16: sześć czterowlotowych w środku, dziesięć T na brzegach; cztery
narożniki miasta to zakręty bez świateł). Na każdym wlocie, przed zebrą (zebra 20..24 od środka skrzyżowania):
  - linia zatrzymania P-14 (0.5 m) w STOP_ALONG od środka, na pasach wlotu (prawa połowa jezdni, od osi STOP_FROM do STOP_TO:
    nie na podwójnej osiowej i nie na krawędziowej; przecięta na rowkach szyn tramwaju jak zebry) - build_infrastructure;
  - słup z sygnalizatorem po prawej stronie wlotu (POLE_ALONG od środka, POLE_SIDE od osi jezdni - za krawężnikiem, przed latarniami,
    które zaczynają się 27 od środka): sygnalizator na słupie i drugi nad jezdnią na wysięgniku, oba do nadjeżdżających;
    na tym słupie sygnalizator dla pieszych patrzący przez jezdnię;
  - po lewej stronie tego wlotu (strona wyjazdu) niski słup z sygnalizatorem dla pieszych, patrzący na drugi koniec zebry.
Fazy: BraxSwiatloDrogowe (BraxTrafficCycle miasta: osie na zmianę, potem piesi).
"""
from layout import X_ROADS, Z_ROADS, DRIVE_MOUTHS

STOP_ALONG = 26.0
STOP_W = .39             # P-14: 0.5 m
STOP_FROM, STOP_TO = .3, 9.6
POLE_ALONG = 25.3
POLE_SIDE = 10.55
ROAD_X = (70, 1130)
ROAD_Z = (-70, 935)


def legs(X, Z):
    """Kierunki jazdy DO skrzyżowania (dx, dz) wlotów, które istnieją."""
    out = []
    if X - 30 >= ROAD_X[0]:
        out.append((1, 0))       # from the west, driving east
    if X + 30 <= ROAD_X[1]:
        out.append((-1, 0))      # from the east
    if Z - 30 >= ROAD_Z[0]:
        out.append((0, 1))       # from the south, driving north
    if Z + 30 <= ROAD_Z[1]:
        out.append((0, -1))      # from the north
    return out


def right(d):
    """Prawa strona jadącego w kierunku d (x na wschód, z na północ)."""
    return (d[1], -d[0])


def junctions(crossings):
    """Skrzyżowania ze światłami: dict(x, z, approaches=[dict(dx, dz)]) - każdy wlot ma swoją zebrę 22 od środka."""
    cr = set((float(a), float(b), ax) for a, b, ax in crossings)
    out = []
    for X in X_ROADS:
        for Z in Z_ROADS:
            ap = []
            for d in legs(X, Z):
                along_axis = 'x' if d[0] else 'z'
                zebra = (float(X - d[0] * 22), float(Z - d[1] * 22), along_axis)
                if zebra in cr:
                    ap.append(dict(dx=d[0], dz=d[1]))
            if len(ap) >= 3:
                out.append(dict(x=X, z=Z, approaches=ap))
    return out


def pole_points(j, a):
    """Stopy obu słupów wlotu: (słup kierowców po prawej, słup pieszych po lewej)."""
    d = (a['dx'], a['dz'])
    r = right(d)
    bx, bz = j['x'] - d[0] * POLE_ALONG, j['z'] - d[1] * POLE_ALONG
    return (bx + r[0] * POLE_SIDE, bz + r[1] * POLE_SIDE), (bx - r[0] * POLE_SIDE, bz - r[1] * POLE_SIDE)


def stop_line(j, a):
    """Prostokąt linii zatrzymania (x0, z0, x1, z1) na pasach wlotu."""
    d = (a['dx'], a['dz'])
    r = right(d)
    cx, cz = j['x'] - d[0] * STOP_ALONG, j['z'] - d[1] * STOP_ALONG
    if d[0]:      # a road along x: the line runs across it (along z)
        zs = sorted((cz + r[1] * STOP_FROM, cz + r[1] * STOP_TO))
        return (cx - STOP_W / 2, zs[0], cx + STOP_W / 2, zs[1])
    xs = sorted((cx + r[0] * STOP_FROM, cx + r[0] * STOP_TO))
    return (xs[0], cz - STOP_W / 2, xs[1], cz + STOP_W / 2)


def poles_clear(js, zone):
    """Słupy, których stopa nie stoi na chodniku miasta albo na zjeździe (do raportu; plan ma je mieć wszystkie wolne)."""
    bad = []
    for j in js:
        for a in j['approaches']:
            for p in pole_points(j, a):
                if zone is not None and zone(*p) != 'paving':
                    bad.append((j['x'], j['z'], a['dx'], a['dz'], p))
                for _, x0, z0, x1, z1 in DRIVE_MOUTHS:
                    if min(x0, x1) - 1.5 <= p[0] <= max(x0, x1) + 1.5 and min(z0, z1) - 1.5 <= p[1] <= max(z0, z1) + 1.5:
                        bad.append((j['x'], j['z'], a['dx'], a['dz'], p))
    return bad
