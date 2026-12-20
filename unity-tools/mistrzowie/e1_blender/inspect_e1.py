"""Read the packed editor input independently of Unity. All coordinates are Unity axes in metres."""
from functools import lru_cache
import gzip
from pathlib import Path
import struct

@lru_cache(maxsize=1)
def inspect(path=Path(__file__).with_name('E1Fala.bytes')):
    raw=gzip.decompress(path.read_bytes())
    offset=0
    def take(size):
        nonlocal offset
        pos=offset
        offset+=size
        if offset>len(raw): raise ValueError('truncated E1 package')
        return memoryview(raw)[pos:offset]
    def fields(fmt):
        st=struct.Struct('<'+fmt)
        return st.unpack(take(st.size))
    def label():
        return bytes(take(fields('H')[0])).decode('utf8')
    if take(4)!=b'E1F2': raise ValueError('E1 version')
    palette=[(label(),fields('7f')) for _ in range(fields('B')[0])]
    zones={}
    for _ in range(fields('H')[0]):
        zone=label()
        if zone in zones: raise ValueError('duplicate zone')
        groups=zones[zone]={}
        for _ in range(fields('H')[0]):
            group=label()
            poses=[(label(),fields('10f')) for _ in range(fields('H')[0])]
            parts=[]
            for _ in range(fields('H')[0]):
                level,paint,nv,ni=fields('BBHI')
                vertices=take(nv*18)
                ix=take(ni*2)
                parts.append((level,palette[paint][0],vertices,ix))
            if group in groups or not poses or not parts: raise ValueError('invalid group')
            groups[group]=(poses,parts)
    if take(4)!=b'END!' or offset!=len(raw): raise ValueError('E1 footer')
    return zones


def vertices(zone, group, surface, tier=None):
    """Prototype positions before instancing, in metres."""
    parts=inspect()[zone][group][1]
    for level,paint,raw,_ in parts:
        if surface==paint and (tier is None or level==tier):
            for x,y,z in struct.iter_unpack('<iii6x',raw):
                yield (x/20000,y/20000,z/20000)
