"""Latarnie uliczne Miasta Mistrzów - gdzie stoją (jednostki planu; świat = plan x K).

Właściciel 8.12.2026 22:03: "Na pewno trzeba uwzględnić tak, latarnie światła, znaki na ulicach." i 22:07: "Tak działające
latarnie bo noc potem też zrobimy tak samo w lesie przy ścieżkach".

Każda ulica siatki (X_ROADS wzdłuż z, Z_ROADS wzdłuż x) dostaje latarnie na chodniku po obu stronach, na zmianę (raz jedna
strona, raz druga) co LAMP_HALF_STEP, czyli co LAMP_STEP po jednej stronie. Stopa stoi LAMP_OFF od osi drogi (krawężnik
10..10.18, więc 0.7 od niego, przechodnie mają wolny chodnik za słupem), wysięgnik idzie nad jezdnię. Bez latarni:
  - bliżej LAMP_JUNCTION osi drogi poprzecznej (skrzyżowanie oświetlają latarnie narożne, gdzie narożnik jest zwykłym
    chodnikiem z łukiem krawężnika - legacy_foundation.JUNCTION_CORNERS);
  - bliżej CROSS_CLEAR środka przejścia dla pieszych (rampa 2.5, znak D-6 przy niej);
  - bliżej BUS_CLEAR przystanku autobusowego (wiata 14.6 od osi) i bliżej MOUTH_CLEAR zjazdu na posesję (DRIVE_MOUTHS);
  - gdzie grunt pod stopą (cały krążek FOOT_R) nie jest chodnikiem miasta (zone == 'paving'): wejścia metra, wjazdy,
    działki, które kładą swój grunt - tam nic nie stawiamy na cudzym.
Pozycja zajęta przesuwa się o 1..SHIFT_MAX wzdłuż ulicy, a jak nadal się nie da - latarni tam nie ma.
"""
import math

from layout import X_ROADS, Z_ROADS, BUS_STOPS, DRIVE_MOUTHS

LAMP_OFF = 10.9
LAMP_STEP = 26.0
LAMP_HALF_STEP = LAMP_STEP / 2
LAMP_JUNCTION = 20.0
CROSS_CLEAR = 5.0
BUS_CLEAR = 6.0
MOUTH_CLEAR = 3.0
FOOT_R = .6
SHIFT_MAX = 4
CORNER_IN = 3.3          # latarnia narożna: tyle od środka łuku (R 6) w stronę skrzyżowania - 2.7 od krawężnika łuku
ROAD_X = (70, 1130)      # zasięg dróg Z_ROADS
ROAD_Z = (-70, 935)      # zasięg dróg X_ROADS


def _segment_distance(px, pz, ax, az, bx, bz):
    dx, dz = bx - ax, bz - az
    L = dx * dx + dz * dz
    t = 0.0 if L < 1e-12 else max(0.0, min(1.0, ((px - ax) * dx + (pz - az) * dz) / L))
    return math.hypot(px - (ax + t * dx), pz - (az + t * dz))


def _clear(x, z, axis, fixed, crossings, zone):
    """Wolne miejsce na stopę latarni przy ulicy (axis, fixed)."""
    along = x if axis == 'x' else z
    for a, b, ax in crossings:
        if ax == axis and abs((b if axis == 'x' else a) - fixed) < 1e-6 and abs((a if axis == 'x' else b) - along) < CROSS_CLEAR:
            return False
    for _, a, b, ax in BUS_STOPS:
        if ax == axis and abs((b if axis == 'x' else a) - fixed) < 1e-6 and abs((a if axis == 'x' else b) - along) < BUS_CLEAR:
            return False
    for _, a, b, c, d in DRIVE_MOUTHS:
        if _segment_distance(x, z, a, b, c, d) < MOUTH_CLEAR:
            return False
    if zone is not None:
        for k in range(9):
            r = 0.0 if k == 0 else FOOT_R
            ang = k * math.pi / 4
            if zone(x + r * math.cos(ang), z + r * math.sin(ang)) != 'paving':
                return False
    return True


def street_lamps(crossings, corners=(), zone=None):
    """Lista latarni: dict(x, z, dx, dz, kind) - stopa i kierunek wysięgnika (do osi jezdni)."""
    out = []
    roads = [('z', x, ROAD_Z, Z_ROADS) for x in X_ROADS] + [('x', z, ROAD_X, X_ROADS) for z in Z_ROADS]
    for axis, fixed, (lo, hi), cross in roads:
        stops = sorted(set([lo, hi] + [c for c in cross if lo <= c <= hi]))
        for a, b in zip(stops, stops[1:]):
            u0, u1 = a + LAMP_JUNCTION, b - LAMP_JUNCTION
            if u1 - u0 < 1:
                continue
            n = max(1, round((u1 - u0) / LAMP_HALF_STEP))
            h = (u1 - u0) / n
            for i in range(n + 1):
                side = 1 if i % 2 == 0 else -1
                for s in [0] + [k * sg for k in range(1, SHIFT_MAX + 1) for sg in (1, -1)]:
                    u = u0 + i * h + s
                    if not (u0 - .01 <= u <= u1 + .01):
                        continue
                    if axis == 'z':
                        x, z, dx, dz = fixed + side * LAMP_OFF, u, -side, 0
                    else:
                        x, z, dx, dz = u, fixed + side * LAMP_OFF, 0, -side
                    if _clear(x, z, axis, fixed, crossings, zone):
                        out.append(dict(x=round(x, 3), z=round(z, 3), dx=dx, dz=dz, kind='ulica'))
                        break
    for X, Z, sx, sz, _ in corners:
        cx, cz = X + sx * 16.0, Z + sz * 16.0
        x, z = cx - sx * CORNER_IN / math.sqrt(2), cz - sz * CORNER_IN / math.sqrt(2)
        # bez zone(): kwadrat narożnika jest w fundamencie asfaltem, chodnik w ćwiartce koła za łukiem kładzie
        # build_infrastructure (corner_polys) - punkt CORNER_IN od środka łuku leży w nim z definicji
        out.append(dict(x=round(x, 3), z=round(z, 3), dx=round(-sx / math.sqrt(2), 4), dz=round(-sz / math.sqrt(2), 4), kind='naroznik'))
    return out


def crossings_from_layout():
    """Te same przejścia co build_infrastructure (skrzyżowania +-22, perony +25, dodatkowe) - dla testów i mapy."""
    from layout import TRAM_STOPS, EXTRA_CROSSINGS
    c = []
    for x in X_ROADS:
        for z in Z_ROADS:
            if z == -70 and x in [70, 1130]:
                continue
            for along, axis in [(x - 22, 'x'), (x + 22, 'x'), (z - 22, 'z'), (z + 22, 'z')]:
                xx, zz = (along, z) if axis == 'x' else (x, along)
                if 70 <= xx <= 1130 and -70 <= zz <= 935:
                    c.append((xx, zz, axis))
    for _, x, z, axis in TRAM_STOPS:
        c.append((x + 25 if axis == 'x' else x, z + 25 if axis == 'z' else z, axis))
    c.extend(EXTRA_CROSSINGS)
    return c
