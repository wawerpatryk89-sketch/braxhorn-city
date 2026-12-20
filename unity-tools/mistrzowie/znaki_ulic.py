"""Znaki drogowe Miasta Mistrzów (jednostki planu; świat = plan x K).

Właściciel 8.12.2026 22:03: "Na pewno trzeba uwzględnić tak, latarnie światła, znaki na ulicach."

Polskie wzory urzędowe (BraxZnakiPL - ten sam słupek ocynkowany i tarcze co w mieście R1; wzory PNG z Wikimedia Commons, domena
publiczna, pobiera je znaki_pl.py przed Unity):
  - D-6 "przejście dla pieszych" przy każdej zebrze BEZ świateł (przejścia do peronów tramwaju i przy Arenie): po prawej
    stronie każdego kierunku, SIGN_BEFORE przed środkiem zebry (za końcem rampy), SIGN_SIDE od osi jezdni, licem do
    nadjeżdżających. Zebry na wlotach skrzyżowań ze światłami mają sygnalizatory (sygnalizacja_ulic.py), nie D-6;
  - D-18 "parking" przy wjeździe na oba parkingi promenady (z ulicy Z-70), licem do jadących na wschód.
Znak stoi tylko na chodniku miasta (zone == 'paving'); inaczej go nie ma (raport w teście).
"""
from layout import Z_ROADS, POL_X400_DRIVES, SZP_Z650_DRIVES

SIGN_BEFORE = 3.2
SIGN_SIDE = 10.6
D18_BEFORE = 4.0


def _right(d):
    return (d[1], -d[0])


def signs(crossings, signal_junctions, parkings=(), zone=None):
    """Lista znaków: dict(x, z, fx, fz, typy=[...]) - stopa słupka i kierunek lica (do nadjeżdżających)."""
    signal_zebras = set()
    for j in signal_junctions:
        for a in j['approaches']:
            signal_zebras.add((float(j['x'] - a['dx'] * 22), float(j['z'] - a['dz'] * 22)))
    out = []
    for a, b, axis in crossings:
        if (float(a), float(b)) in signal_zebras:
            continue
        for s in (1, -1):
            d = (s, 0) if axis == 'x' else (0, s)             # the traffic towards the zebra
            r = _right(d)
            x = a - d[0] * SIGN_BEFORE + r[0] * SIGN_SIDE
            z = b - d[1] * SIGN_BEFORE + r[1] * SIGN_SIDE
            if zone is not None and zone(x, z) != 'paving':
                continue
            out.append(dict(x=round(x, 3), z=round(z, 3), fx=-d[0], fz=-d[1], typy=['D-6']))
    road = Z_ROADS[0]
    for p in parkings:
        x, z = p['driveX0'] - D18_BEFORE, road - SIGN_SIDE
        if zone is not None and zone(x, z) != 'paving':
            continue
        out.append(dict(x=round(x, 3), z=round(z, 3), fx=-1, fz=0, typy=['D-18']))
    # D-18 po prawej stronie, wyłącznie przy parkingach dla odwiedzających.
    for x, z, fx, fz in ((SZP_Z650_DRIVES[0][1] - D18_BEFORE, 650 - SIGN_SIDE, -1, 0),
                         (400 - SIGN_SIDE, POL_X400_DRIVES[0][2] + D18_BEFORE, 0, 1)):
        if zone is None or zone(x, z) == 'paving':
            out.append(dict(x=round(x, 3), z=round(z, 3), fx=fx, fz=fz, typy=['D-18']))
    return out
