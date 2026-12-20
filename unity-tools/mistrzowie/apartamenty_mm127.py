"""Spójna siatka na wysokości chodnika. Ten sam plan służy do montażu w Blenderze i w Unity."""
from pathlib import Path
import json

import shapely as geo
from shapely.geometry import box, LineString
from shapely.ops import unary_union

from layout import RS_DOMY, RS_TEREN, PAVING_Y

CEL = Path(__file__).resolve().parents[2] / 'unity-city/Assets/Braxhorn/RS_Play/Editor/Osiedle.json'


def teren():
    return unary_union([box(x, z, x+w, z+d) for x, z, w, d in RS_TEREN])


def powierzchnie():
    # Łuki R7 w osi jezdni. Na wschodzie oba kierunki łączą się z dojazdem z X800.
    ring = box(657, 12, 761, 28).buffer(7, quad_segs=12).exterior
    jezdnia = unary_union([LineString(ring).buffer(3, quad_segs=8), box(761, 2, 783, 8)])
    zakret = box(768, 5, 775, 12).difference(geo.Point(775, 12).buffer(4, quad_segs=12))
    jezdnia = unary_union([jezdnia, zakret]).buffer(0)
    plac = teren()
    pas = box(708.8, -53, 711.2, 53)
    dojscia = unary_union([box(x-9.6, z+10.95, x+9.6, (5 if z < 0 else 35)-3) for _, x, z in RS_DOMY])
    podesty = unary_union([box(x-9.6, z-4.8, x+9.6, z+10.95) for _, x, z in RS_DOMY])
    # Wszystkie obrzeża są zlicowane: wjazd na dwa miejsca bez pionowego progu.
    ramka = jezdnia.buffer(.18, quad_segs=4).difference(jezdnia)
    ramka = ramka.difference(pas.union(dojscia)).intersection(plac)
    chodnik = jezdnia.buffer(1.8, quad_segs=4).union(pas).union(dojscia)
    chodnik = chodnik.intersection(plac).difference(jezdnia.union(ramka).union(podesty))
    # Miejski trawnik zostaje poza wykrojem. Obniżenie pod podestami zapobiega migotaniu.
    trawa = plac.difference(unary_union([jezdnia, ramka, chodnik, podesty]))
    return {'asphalt': jezdnia, 'kerb': ramka, 'paving': chodnik, 'grass': trawa, 'base': podesty}


def siatka(rodzaj, pole):
    pole = geo.set_precision(pole, .001)
    indeks = {}
    trojkaty = []
    for t in geo.constrained_delaunay_triangles(pole).geoms:
        p = list(t.exterior.coords)[:3]
        # W Unity XZ mają normalną do góry przy obiegu zgodnym z ruchem wskazówek.
        if t.exterior.is_ccw:
            p.reverse()
        for x, z in p:
            a = (round(x, 3), round(z, 3))
            trojkaty.append(indeks.setdefault(a, len(indeks)))
    return dict(role=rodzaj, y=PAVING_Y-(.035 if rodzaj == 'base' else 0),
                xz=[v for a in indeks for v in a], triangles=trojkaty)


def projekt():
    return dict(homes=[dict(model=n, x=x, z=z) for n, x, z in RS_DOMY],
                parts=[siatka(k, v) for k, v in powierzchnie().items()])


if __name__ == '__main__':
    CEL.write_text(json.dumps(projekt(), ensure_ascii=False, separators=(',', ':'))+'\n',
                   encoding='utf-8')
