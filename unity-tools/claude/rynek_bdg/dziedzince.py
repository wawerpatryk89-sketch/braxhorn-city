"""Podwórza budynków z relacji OSM. Zapisuje osobny BYD2, chroni źródło.
Geometria © autorzy OpenStreetMap, ODbL, dane/rynek_osm.json.
"""
import gzip
import hashlib
import json
import struct
from pathlib import Path

import numpy as np
import shapely as sh
from shapely import LineString, Polygon

TU = Path(__file__).resolve().parent
DOMY = {"1807846": "Mostowa 1", "12128244": "Jana Kazimierza 5",
        "15461959": "Hotel Mercure Bydgoszcz Sepia", "19438137": "Jezuicka 2"}


def obrysy(tu):
    dane = json.loads((tu/'dane/rynek_osm.json').read_text(encoding='utf-8'))
    pola = {p["rel"]: sh.orient_polygons(Polygon(p["linia"])) for p in dane["tereny"]
            if p.get("rel") in DOMY and p.get("rola") == "inner"}
    dom = {b["osm"][1:]: Polygon(b["obrys"]) for b in dane["budynki"] if b["osm"].startswith("r")}
    if pola.keys() != DOMY.keys() or not all(q.is_valid and dom[k].covers(q) for k, q in pola.items()):
        raise ValueError("Zmiana relacji OSM")
    return pola


def trojkaty(q):
    for p in sh.get_parts(q):
        if p.area < 1e-9:
            continue
        for t in sh.get_parts(sh.constrained_delaunay_triangles(p)):
            yield np.array(t.exterior.coords[:3])


def przytnij(v, i, q, dachy, dach):
    """Zachowaj ściany i UV na zewnątrz. Dla trójkątów pionowych rzut wzdłuż ściany."""
    a, b, c, d = q.bounds
    X = v[i][:, :, [0, 2]]
    traf = (X[:, :, 0].min(1) <= c) & (X[:, :, 0].max(1) >= a) & (X[:, :, 1].min(1) <= d) & (X[:, :, 1].max(1) >= b)
    wynik = []
    for j in np.flatnonzero(traf):
        w = v[i[j]].astype(float)
        x = w[:, [0, 2]]
        p = Polygon(x)
        if p.area > 1e-6:
            if not q.intersects(p):
                traf[j] = False
                continue
            A = np.linalg.solve(np.c_[x, np.ones(3)], w)
            if dach and np.mean(w[:, 4]) > .01:
                dachy.append((p, A[:, 1]))
            fragment = p.difference(q)
        else:
            # Pionowe szczyty między skrzydłami domu mogą przecinać podwórze.
            u = int(np.argmax(np.ptp(x, axis=0)))
            if np.ptp(x[:, u]) < 1e-6:
                traf[j] = False
                continue
            l = LineString([x[np.argmin(x[:, u])], x[np.argmax(x[:, u])]])
            if not l.intersects(q):
                traf[j] = False
                continue
            rzut = np.c_[x[:, u], w[:, 1]]
            fragment = Polygon(rzut)
            if fragment.area < 1e-9:
                continue
            A = np.linalg.solve(np.c_[rzut, np.ones(3)], w)
            for s in sh.get_parts(l.intersection(q)):
                if s.length > 1e-6:
                    fragment = fragment.difference(sh.box(s.bounds[u], -10, s.bounds[2+u], 100))
        for t in trojkaty(fragment):
            nowe = np.c_[t, np.ones(3)] @ A
            kl = nowe[:, :3]
            if np.dot(np.cross(kl[1]-kl[0], kl[2]-kl[0]), w[0, 3:6]) < 0:
                nowe = nowe[[0, 2, 1]]
            wynik.extend(nowe)
    if not traf.any():
        return v, i
    ids, idx = np.unique(i[~traf].ravel(), return_inverse=True)
    return (np.vstack([v[ids], np.asarray(wynik).reshape(-1, 14)]).astype('<f4'),
            np.r_[idx, len(ids)+np.arange(len(wynik))].reshape(-1, 3).astype('<u4'))


def wnetrze(q, dachy):
    """Domknij pionowe powierzchnie dokładnie do górnej krawędzi przeciętych połaci."""
    from osiedle_bdg.kit import Siatka, UP
    s = Siatka()
    y = .12
    for tr in trojkaty(q):
        a = np.c_[tr[:, 0], [y]*3, tr[:, 1]]
        if np.cross(a[1]-a[0], a[2]-a[0])[1] < 0:
            a = a[[0,2,1]]
        s.tri_list('', 'kostka', a, UP, (1., 0., 0.), a[:,[0,2]], None, [0,1,2])
    ring = list(q.exterior.coords)
    for a,b in zip(ring, ring[1:]):
        ln = LineString([a,b])
        odc = []
        for p,h in dachy:
            for frag in sh.get_parts(ln.intersection(p)):
                if frag.length > 1e-7:
                    l,r = sorted(ln.project(sh.Point(w)) for w in [frag.coords[0], frag.coords[-1]])
                    odc.append((l,r,h))
        podzial = sorted({0., ln.length, *(x for l,r,_ in odc for x in (l,r))})
        for l,r in zip(podzial,podzial[1:]):
            if r-l < 1e-5:
                continue
            t = .5*(l+r)
            o = ln.interpolate(t)
            pas = [h for start,end,h in odc if start<=t<=end]
            if not pas:
                raise ValueError(f"Nieciągły dach przy {o}")
            h = max(pas, key=lambda a:a @ [o.x,o.y,1])
            u,w = ln.interpolate(l),ln.interpolate(r)
            g1,g2 = h @ [u.x,u.y,1], h @ [w.x,w.y,1]
            if min(g1,g2)<3 or max(g1,g2)>40:
                raise ValueError("Wysokość ściany")
            n = [u.y-w.y,0,w.x-u.x]
            s.quad('', 'rk_cokol', [u.x,y,u.y], [w.x,y,w.y], [w.x,.8,w.y], [u.x,.8,u.y], kier=n)
            s.quad('', 'k_krem', [u.x,.8,u.y], [w.x,.8,w.y], [w.x,g2,w.y], [u.x,g1,u.y], kier=n)
    for (_,m), c in s.dane().items():
        yield m,np.column_stack([c[n] for n in ('v','n','t','uv','uv1')]).astype('<f4'),np.array(c['i'],dtype='<u4')


def przygotuj(tu=TU, cel=None):
    import sys
    sys.path.insert(0,str(tu.parent))
    src = tu/'gen/rynek.bin'
    cel = cel or src.with_name('rynek_dziedzince.bin')
    if cel.resolve()==src.resolve():
        raise ValueError('Nie nadpisuj źródła')
    stamp = cel.with_suffix('.sha256')
    stamp.unlink(missing_ok=True)
    tmp = cel.with_suffix('.tmp')
    if src.stat().st_size < 256:
        raise ValueError("Brak BYD2, sprawdź Git LFS")
    pola = obrysy(tu)
    opis = json.loads((tu/'gen/rynek_opis.json').read_text(encoding='utf-8'))['budynki']
    grupy = {g:k for k,n in DOMY.items() for g,w in opis.items() if w['nazwa']==n}
    dachy = {k:[] for k in pola}
    def n(i): return struct.pack('<I',i)
    try:
        with gzip.open(src,'rb') as f, gzip.GzipFile(str(tmp),'wb',compresslevel=2,mtime=0) as out:
            def liczba(): return struct.unpack('<I',f.read(4))[0]
            def tekst(): return f.read(liczba())
            if f.read(4)!=b'BYD2':
                raise ValueError("Nagłówek BYD2")
            h=tekst()
            if not {'k_krem','kostka','rk_cokol'} <= json.loads(h)['materialy'].keys():
                raise ValueError('Brak materiałów dziedzińca')
            ns=liczba()
            out.write(b'BYD2'+n(len(h))+h+n(ns+3*len(pola)))
            for _ in range(ns):
                g,m=tekst(),tekst()
                k=grupy.get(g.decode().split('#')[0])
                nv,ni=liczba(),liczba()
                out.write(n(len(g))+g+n(len(m))+m)
                if not k:
                    out.write(n(nv)+n(ni)+f.read(nv*56+ni*4))
                    continue
                v=np.frombuffer(f.read(nv*56),'<f4').reshape(-1,14)
                i=np.frombuffer(f.read(ni*4),'<u4').reshape(-1,3)
                v,i=przytnij(v,i,pola[k],dachy[k],m.startswith((b'dachowka',b'lupek',b'papa')))
                out.write(n(len(v))+n(i.size)+v.tobytes()+i.tobytes())
            if f.read(1):
                raise ValueError('Nadmiar danych BYD2')
            for k,q in pola.items():
                g=('podworze_'+k+'#0').encode()
                for m,v,i in wnetrze(q,dachy[k]):
                    out.write(n(len(g))+g+n(len(m))+m.encode()+n(len(v))+n(i.size)+v.tobytes()+i.tobytes())
        tmp.replace(cel)
        stamp.write_text(hashlib.sha256(src.read_bytes()).hexdigest(),encoding='ascii')
        print("R1 podwórza", {DOMY[k]:round(q.area,2) for k,q in pola.items()})
    finally:
        tmp.unlink(missing_ok=True)


if __name__=='__main__':
    przygotuj()
