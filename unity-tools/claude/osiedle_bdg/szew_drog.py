"""Połączenia osiedla ze Starówką. Obie dzielnice używają tej samej osi w metrach Rynku."""
from shapely import affinity
from shapely.geometry import LineString
from shapely.ops import unary_union

K = 1.294
DX = (-145.9+328.5)/K
DZ = (508.8-1481.35)/K
Z = 300 + DZ
# Trzy zachodnie dojazdy (dwa z nich mają wspólny wlot) oraz dwa wschodnie.
# Między nimi pozostaje istniejący przejazd x=130.83. Odcinki 5,4 m omijają zabudowę.
OSIE = (
    ((-266.34,Z-1),(-269,Z+3.1),(-281,Z+8.8),(-297,Z+12),(-309,-434.2)),
    ((-206.94,Z-2),(-203.6,Z),(-198,Z+.6),(-189,Z+.6),(-186,Z+1),(-181.8,-444.3)),
    ((-192.09,Z-1.6),(-190.5,Z),(-187,Z+.65),(-184.8,Z+2.6),(-181.8,-444.3)),
    ((10.76,Z-2),(9.8,Z),(7.7,Z+1.6),(1,-445.4)),
    ((195,-446.5),(203,-445.9),(214,-446.8),(225,-449),(234,Z),(230,Z-2),
     (218,Z-5),(206,Z-6),(200,Z-7),(194,Z-7.5)),
)


def pas(osiedle=False):
    p = unary_union([LineString(x).buffer(2.7, quad_segs=12) for x in OSIE])
    return affinity.translate(p,-DX,-DZ) if osiedle else p
