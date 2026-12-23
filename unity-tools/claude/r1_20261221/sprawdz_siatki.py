"""Niezależny czytnik danych sceny R1 przed zaszyfrowaniem lub po instalacji."""
import gzip
import io
import struct
import sys
from pathlib import Path
import numpy as np

EXPECTED = {'rynek': (509,6), 'osiedle': (164,5), 'pawilon': (172,4),
            'piwnice': (26,4), 'brzegi': (2,0)}


STUDIO = {'zaulek': (91, 2, ['k242','pierzeja_z1']), 'jurasza': (617, 13, ['o97']),
          'pasaz': (1646, 20, []), 'start': (124, 0, ['stadion_tasma']), 'kasy': (932, 28, [])}


def check(folder, name, shared=None):
    stream = io.BytesIO(gzip.decompress((folder / (name+'.bytes')).read_bytes()))
    def integer():
        return struct.unpack('<i', stream.read(4))[0]
    def string():
        n=integer()
        assert 0<=n<=4096
        return stream.read(n).decode('utf-8')
    def floats(n):
        a=np.frombuffer(stream.read(4*n),'<f4')
        assert a.size==n and np.isfinite(a).all()
        return a
    assert stream.read(4)==(b'R1B2' if name in STUDIO else b'R1B1')
    replaces=[string() for _ in range(integer())]
    assert len(set(replaces))==len(replaces)
    mats=[]
    for _ in range(integer()):
        label,base,image=string(),string(),string()
        if image:
            assert Path(image).name==image and any((p/image).is_file() and (p/image).stat().st_size>0 for p in (folder,shared) if p)
        mats.append((label,base,image,floats(7)))
    models=[]
    faces=0
    for _ in range(integer()):
        label=string()
        blocks=integer()
        assert blocks>0
        peak=0
        for _ in range(blocks):
            n=integer()
            v=floats(10*n).reshape(n,10)
            assert n>0 and np.abs(v[:,:3]).max()<3000
            pieces=integer()
            assert pieces>0
            for _ in range(pieces):
                m=integer()
                assert 0<=m<len(mats)
                count=integer()
                i=np.frombuffer(stream.read(count*4),'<i4')
                assert i.size==count and count%3==0 and count>0 and i.min()>=0 and i.max()<n
                faces+=count//3
            peak=max(n,peak)
            assert n<=65000
        models.append((label,peak))
    records=integer()
    groups=set()
    names=set()
    doors=0
    for _ in range(records):
        group,label,idx=string(),string(),integer()
        assert 0<=idx<len(models) and label not in names
        names.add(label)
        groups.add(group)
        tr=floats(11)
        assert abs(np.linalg.norm(tr[3:7])-1)<1e-4 and np.min(np.abs(tr[7:10]))>0
        if tr[10]!=0:
            assert abs(tr[10])<=180
            doors+=1
    if name in STUDIO:
        obj,lights,old = STUDIO[name]
        assert (records,doors,replaces,integer())==(obj,0,old,lights)
        for _ in range(lights):
            assert string() and min(floats(8)[-2:])>0
        if name=='start':assert 'stadion_tasma' in groups
        if name=='kasy':assert {'Kasa 01','Kasa 02','Kasa 03'}<=groups
    assert stream.read()==b''
    if name=='rynek':
        assert len([g for g in groups if 'Ogródek' in g])==24
        for part in ('Pizzeria','Retro Bar','Kawiarnia','Cukiernia','Bar azjatycki'):
            assert any(part in g for g in groups)
    print(name, 'zastąpione',replaces,'obiekty',records,'drzwi',doors,'siatki',len(models),'trójkąty',faces,'największa',max(n for _,n in models))
    if name in EXPECTED:assert (records,doors)==EXPECTED[name], (name,records,doors)


if __name__=='__main__':
    if not __debug__:
        raise SystemExit('Kontrola wymaga aktywnych instrukcji assert.')
    for part in EXPECTED:
        check(Path(sys.argv[1]), part)
    if len(sys.argv)>2:
        for part in STUDIO:
            check(Path(sys.argv[2]), part, Path(sys.argv[1]))
