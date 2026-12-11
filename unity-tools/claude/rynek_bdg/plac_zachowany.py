"""Chroniona nawierzchnia Starego Rynku z wersji 985a5474. Zachowuje też UV, wysokości i czoła krawężników.
Po zmianie otoczenia tylko trójkąty przecinające obwód wymagają interpolacji. Odczyt bez pickla.
"""
from pathlib import Path
import numpy as np
import shapely
from shapely.geometry import Polygon, LineString

PLIK = Path(__file__).with_name("dane") / "plac_zachowany.npz"


def podziel(v, idx, strefa, wewnatrz):
    from shapely import constrained_delaunay_triangles
    if not len(idx):
        return v, idx
    bounds = strefa.bounds
    t = v[:, [0, 2]][idx]
    traf = ((t[:, :, 0].max(axis=1) >= bounds[0]) & (t[:, :, 0].min(axis=1) <= bounds[2]) &
            (t[:, :, 1].max(axis=1) >= bounds[1]) & (t[:, :, 1].min(axis=1) <= bounds[3]))
    if not traf.any() and not wewnatrz:
        return v, idx
    keep = ~traf if not wewnatrz else np.zeros(len(idx), dtype=bool)
    dod = []
    for j in np.flatnonzero(traf):
        p = t[j].astype(float)
        e, h = p[1]-p[0], p[2]-p[0]
        det = e[0]*h[1]-e[1]*h[0]
        pion = abs(det) < 1e-10
        vec = max((e, h, h-e), key=lambda a: a@a)
        if pion:
            if vec@vec < 1e-12:
                continue
            u = p@vec
            linia = LineString([p[u.argmin()], p[u.argmax()]])
            obrys = linia
        else:
            obrys = Polygon(p)
        if strefa.covers(obrys):
            keep[j] = wewnatrz
            continue
        if not strefa.intersects(obrys):
            keep[j] = not wewnatrz
            continue
        g = obrys.intersection(strefa) if wewnatrz else obrys.difference(strefa)
        src = v[idx[j]].astype(float)
        if pion:
            # Przekrój pionowej ściany przy kolejnych przedziałach na jej osi.
            for l in shapely.get_parts(g):
                if l.geom_type != "LineString" or l.length < 1e-7: continue
                ends = np.asarray(l.coords)@vec
                ring = list(src)
                for k, sign in ((ends.min(), 1), (ends.max(), -1)):
                    result = []
                    for a,b in zip(ring, ring[1:]+ring[:1]):
                        x=(a[[0,2]]@vec-k)*sign; y=(b[[0,2]]@vec-k)*sign
                        if x>=0: result.append(a)
                        if (x<0)!=(y<0): result.append(a+(b-a)*x/(x-y))
                    ring=result
                dod.extend([ring[0],ring[i],ring[i+1]] for i in range(1,len(ring)-1))
        else:
            for part in shapely.get_parts(g):
                if part.geom_type!='Polygon' or part.area < 1e-10: continue
                for tri in shapely.get_parts(constrained_delaunay_triangles(part)):
                    xy=np.asarray(tri.exterior.coords)[:3]; ab=xy-p[0]
                    s=(ab[:,0]*h[1]-ab[:,1]*h[0])/det; w=(e[0]*ab[:,1]-e[1]*ab[:,0])/det
                    new=src[0]+s[:,None]*(src[1]-src[0])+w[:,None]*(src[2]-src[0])
                    a,b=xy[1]-xy[0],xy[2]-xy[0]
                    if (a[0]*b[1]-a[1]*b[0])*det < 0: new=new[[0,2,1]]
                    dod.append(new)
    used, remap=np.unique(idx[keep].ravel(),return_inverse=True)
    extra=np.asarray(dod,dtype='<f4').reshape(-1,14)
    return (np.concatenate([v[used],extra]), np.concatenate([remap,np.arange(len(extra))+len(used)]).astype('<u4').reshape(-1,3))


def odczyt():
    with np.load(PLIK,allow_pickle=False) as f:
        return shapely.from_wkb(f['strefa'].tobytes()), {k[2:]:(f[k],f['i_'+k[2:]]) for k in f.files if k.startswith('v_')}


def zastosuj(siatka):
    strefa, wzor=odczyt()
    pola=('v','n','t','uv','uv1')
    def cz(v,i):
        return dict(zip(pola,[x.tolist() for x in np.split(v,[3,6,10,12],axis=1)]), i=i.ravel().tolist())
    for (g,m),c in list(siatka.cz.items()):
        if g.split('/')[0]!='teren' or not len(c['i']): continue
        v=np.hstack([np.asarray(c[k],dtype='<f4') for k in pola])
        i=np.asarray(c['i'],dtype='<u4').reshape(-1,3)
        vv,ii=podziel(v,i,strefa,False)
        if vv is not v:
            if len(ii): siatka.cz[g,m]=cz(vv,ii)
            else: del siatka.cz[g,m]
    for m,(v,i) in wzor.items():
        siatka.cz['teren_plac_chroniony',m]=cz(v,i)
