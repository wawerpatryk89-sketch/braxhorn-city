"""Spójna siatka na wysokości chodnika. Ten sam plan służy do montażu w Blenderze i w Unity."""
from pathlib import Path
import json

import shapely as geo
from shapely.geometry import box, LineString
from shapely.ops import unary_union

from layout import RS_DOMY, RS_TEREN, RS_ZATOKI, PAVING_Y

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
    # Oddzielne pasy dla pieszych i kierowców. Otwarte garaże są po przeciwnych
    # stronach w lustrzanych budynkach. Wjazdy rozszerzają się przy asfalcie.
    wjazdy, wejscia, obnizone, linie = [], [], [pas], []
    for nazwa, x, z in RS_DOMY:
        znak = -1 if nazwa in ('Perla', 'Ravello') else 1
        front = z + 10.95
        skraj = 2 if z < 0 else 32
        cx = x + znak * 4.85
        wjazdy.append(geo.Polygon([(cx-3.42, front), (cx+3.42, front), (cx+3.42, skraj-2),
                                   (cx+5.95, skraj), (cx-5.95, skraj), (cx-3.42, skraj-2)]))
        wejscia.append(box(x-1.35, front, x+1.35, skraj))
        obnizone.append(box(cx-6.15, skraj-.5, cx+6.15, skraj))
    # Główny chodnik zachowuje ciągłość przez podjazdy i prowadzi za zatokami.
    zatoki = unary_union([box(x, z-5.6, x+6.2, z+2) for x,z in RS_ZATOKI])
    obejscia = unary_union([box(x-1.8,z-7.6,x+8,z+.5) for x,z in RS_ZATOKI])
    for x,z in RS_ZATOKI:
        for u in (.055, 3.1, 6.145):
            linie.append(box(x+u-.045,z-5.43,x+u+.045,z-.12))
        linie.append(box(x+.01,z-5.51,x+6.19,z-5.4))
    for z in (5, 35):
        for i in range(7):
            y = z-2.62+i*.8
            linie.append(box(708.8,y,711.2,y+.44))
    # Znakowanie w jednej siatce z wycięciami, bez powierzchni nałożonych na asfalt.
    paint = unary_union(linie)
    podesty = unary_union([box(x-9.6, z-4.8, x+9.6, z+10.95) for _, x, z in RS_DOMY])
    calosc = jezdnia.union(zatoki)
    chodnik = jezdnia.buffer(2, quad_segs=6).intersection(plac).union(obejscia).union(pas)
    przerwy = unary_union(obnizone).union(zatoki.buffer(.05)).union(box(779,1.5,783.1,8.5))
    ramka = jezdnia.buffer(.22, quad_segs=6).difference(jezdnia).difference(przerwy).intersection(plac)
    ramka = ramka.difference(podesty)
    droga = calosc.union(ramka)
    sciezki = chodnik.union(unary_union(wejscia)).difference(droga).difference(podesty)
    wjazd = unary_union(wjazdy).intersection(plac).difference(chodnik).difference(droga).difference(podesty)
    pozostale = plac.difference(unary_union([droga, sciezki, wjazd, podesty]))
    return {'asphalt': jezdnia.difference(paint), 'kerb': ramka, 'paving': sciezki,
            'grass': pozostale, 'base': podesty, 'drive': wjazd, 'parking': zatoki.difference(paint), 'paint': paint}


def siatka(rodzaj, pole):
    pole = geo.set_precision(pole, .001)
    indeks = {}
    trojkaty = []
    if rodzaj == 'kerb':
        # Dwa skosy tworzą wypukły krawężnik. Na przejściach i przy wjazdach brak progu.
        grzbiet = pole.buffer(-.055, quad_segs=2, join_style='mitre')
        grzbiet = geo.set_precision(grzbiet, .001)
        fragmenty = (grzbiet, pole.difference(grzbiet))
    else:
        fragmenty = (pole,)
    for t in (t for g in fragmenty for t in geo.constrained_delaunay_triangles(g).geoms):
        p = list(t.exterior.coords)[:3]
        # W Unity XZ mają normalną do góry przy obiegu zgodnym z ruchem wskazówek.
        if t.exterior.is_ccw:
            p.reverse()
        for x, z in p:
            a = (round(x, 3), round(z, 3))
            trojkaty.append(indeks.setdefault(a, len(indeks)))
    wynik = dict(role=rodzaj, y=PAVING_Y-(.035 if rodzaj == 'base' else 0),
                xz=[v for a in indeks for v in a], triangles=trojkaty)
    if rodzaj == "kerb":
        wynik['lift'] = [.065 if pole.boundary.distance(geo.Point(*v)) > .03 else 0 for v in indeks]
    return wynik


def garaze():
    # Każda para ma dwa pola o osiowym rozstawie 2,90 m pod piętrem.
    pasy = []
    for nazwa,x,z in RS_DOMY:
        znak = -1 if nazwa in ('Perla','Ravello') else 1
        for t in (1.95,4.85,7.75):
            u = x+znak*t
            pasy.append(box(u-.042,z+2.95,u+.042,z+8.65))
        u = x+znak*4.85
        pasy.append(box(u-2.94,z+2.95,u+2.94,z+3.034))
    farba = siatka('carport', unary_union(pasy))
    # Podest stanowi część modelu, lakier nie otrzymuje osobnej kolizji.
    farba['y'] = PAVING_Y + .006
    return farba


def projekt():
    return dict(homes=[dict(model=n, x=x, z=z) for n, x, z in RS_DOMY],
                parts=[siatka(k, v) for k, v in powierzchnie().items()] + [garaze()])


if __name__ == '__main__':
    CEL.write_text(json.dumps(projekt(), ensure_ascii=False, separators=(',', ':'))+'\n',
                   encoding='utf-8')
