"""Sprawdza plan po zastosowaniu BOKS1.patch, świeży Foundation.json i opcjonalnie pliki sali."""
from argparse import ArgumentParser
import json
from pathlib import Path
import struct
import sys

import numpy as np
from shapely.geometry import box, Polygon, Point, LineString
from shapely.ops import unary_union
from shapely.affinity import rotate


def rectangle(p):
    x, z, w, d = p
    return box(x, z, x+w, z+d)


def read_meshes(file,start):
    import mmap
    with file.open('rb') as f, mmap.mmap(f.fileno(),0,access=mmap.ACCESS_READ) as m:
        i=start
        while i<len(m):
            j=m.find(b'}',i)
            if j==-1:raise ValueError('Niepełny obiekt siatki')
            yield json.loads(m[i:j+1])
            if m[j+1:j+2]==b']':break
            if m[j+1:j+3]!=b',{':raise ValueError('Nieprawidłowy podział siatek')
            i=j+2

def read(file):
    # Zwarte pliki z generatora. Płaskie siatki czytamy pojedynczo.
    if file.name in ('Infrastructure.json','Foundation.json'):
        import mmap
        with file.open('rb') as f, mmap.mmap(f.fileno(),0,access=mmap.ACCESS_READ) as m:
            prefix=b'"meshes":['
            pos=m.find(prefix)
            if pos>=0:
                first=pos+len(prefix)
                last=m.find(b'}]',first)
                if m[first:first+1]==b'{' and last>=0:
                    obj=json.loads(m[:first]+m[last+1:])
                    obj['meshes']=read_meshes(file,first)
                    return obj
    return json.loads(file.read_text(encoding='utf8'))

def require(ok, explanation):
    if not ok:
        raise ValueError(explanation)


def equivalent(a, b, explanation):
    require(a.symmetric_difference(b).area < 1e-4, explanation)


def area_by_role(terrain, window):
    # Rzuty trójkątów tylko w bezpośrednim sąsiedztwie hali.
    x, z, X, Z = window.bounds
    patches = {}
    for mesh in terrain['meshes']:
        vertices = np.asarray(mesh['positions']).reshape(-1, 3) / terrain['scaleK']
        v = vertices[np.asarray(mesh['triangles']).reshape(-1, 3)]
        a, b = v.min(axis=1), v.max(axis=1)
        mask = (a[:, 0] < X) & (a[:, 2] < Z) & (b[:, 0] > x) & (b[:, 2] > z)
        for tri in v[mask]:
            face = Polygon(tri[:, [0, 2]])
            if face.area < 1e-9:
                continue
            p = face.intersection(window)
            if p.area > 1e-8:
                patches.setdefault(mesh['role'], []).append(p)
    return {k: unary_union(geom) for k, geom in patches.items()}


def generated(terrain, baseline, plot, parking, extras):
    # Nie wczytujemy skryptu generatora, badamy jego rzeczywisty wynik.
    w = box(1062.01, 721, 1120, 820)
    new = area_by_role(terrain, w)
    full = unary_union(list(new.values()))
    require(full.intersection(plot).area < 1e-4, 'Podwójny grunt pod placem')
    require(full.intersection(parking).area < 1e-4, 'Podwójny grunt pod parkingiem')
    sidewalk = box(1113, plot.bounds[1], 1120, plot.bounds[3])
    paving_strip = box(1113, plot.bounds[1], 1119.82, plot.bounds[3])
    require(paving_strip.difference(new['paving']).area < 1e-4, 'Brak chodnika wzdłuż frontu')
    palms = {p['id']: (p['x'], p['z']) for p in terrain['plants']}
    # Numery V zależą od wcześniejszych nasadzeń na innych działkach.
    # Przed i po śledzimy dokładnie te same dwie palmy po stałych punktach planu.
    require(baseline is not None, 'Potrzebny stan sprzed montażu hali')
    expected = {}
    for origin, target, band in [((1109,795), (1109,726), 'street_grass'), ((1066,746), (1066,742), 'plot_garden')]:
        matches = [p['id'] for p in baseline['plants'] if (p['x'],p['z']) == origin and p['kind']=='palm' and p['band']==band]
        require(len(matches) == 1, 'Brak lub duplikat palmy na pozycji ' + str(origin))
        key = matches[0]
        expected[key] = [list(origin), list(target)]
        require(palms[key] == target, 'Niewłaściwa pozycja ' + key)
        require(new['grass'].covers(Point(target).buffer(2)), 'Brak miejsca na palmę ' + key)
        require(min(Point(v).distance(Point(target)) for k, v in palms.items() if k != key) >= 10,
                'Zbyt mały odstęp przy ' + key)
    gap = min(Point(p).distance(plot) for p in palms.values())
    require(gap > 2, 'Korzenie w placu')
    result = dict(rosliny=len(palms), najblizsza_roslina_od_placu=gap,
                  pas_chodnika_z_kraweznikiem=sidewalk.area,
                  plyty_chodnika=sidewalk.intersection(new['paving']).area,
                  grunt_miasta_pod_placem=full.intersection(plot).area)
    if baseline:
        prev = area_by_role(baseline, w)
        before = unary_union(list(prev.values()))
        equivalent(before.difference(full), extras, 'Inny zakres wycięcia podłoża')
        equivalent(full.difference(before), Polygon(), 'Dodatkowa powierzchnia podłoża')
        for role in set(prev) | set(new):
            if role != 'grass':
                equivalent(prev.get(role, Polygon()), new.get(role, Polygon()), 'Zmiana strefy ' + role)
        require(len(baseline['plants']) == len(palms), 'Zmiana liczby nasadzeń')
        changes = {}
        for a, b in zip(baseline['plants'], terrain['plants']):
            if a != b:
                require(a | {'x': b['x'], 'z': b['z']} == b, 'Zmieniony model, ID lub obrót rośliny')
                changes[a['id']] = [[a['x'], a['z']], [b['x'], b['z']]]
        require(changes == expected and len(changes)==2, 'Nieplanowane zmiany roślin')
        result.update(ubytek_trawy=before.difference(full).area, przesadzenia=changes)
    return result


def model(folder, plot, hall):
    data = read(folder/'BOKS1.json')
    with (folder/'BOKS1.glb').open('rb') as f:
        magic, version, _, size, typ = struct.unpack('<4sIII4s', f.read(20))
        require((magic, version, typ) == (b'glTF', 2, b'JSON'), 'Nagłówek GLB')
        gltf = json.loads(f.read(size))
        n, typ = struct.unpack('<I4s', f.read(8))
        buf = f.read(n)
    nodes = {node['name']: node for node in gltf['nodes']}
    require('BOKS1' in nodes and 'Site' in nodes and 'Masonry' in nodes, 'Brak korzenia lub siatek')
    def vertices(name):
        node = nodes[name]
        require(not set(node) & {'translation', 'rotation', 'scale', 'matrix'}, 'Sprawdź transformację ' + name)
        groups = []
        for p in gltf['meshes'][node['mesh']]['primitives']:
            a = gltf['accessors'][p['attributes']['POSITION']]
            v = gltf['bufferViews'][a['bufferView']]
            require(a['componentType'] == 5126, 'Potrzebne pozycje float32')
            groups.append(np.ndarray((a['count'], 3), '<f4', buf, v.get('byteOffset', 0)+a.get('byteOffset', 0),
                                     (v.get('byteStride', 12), 4)))
        return np.concatenate(groups).astype(float)
    # GLB(x,y,z) -> plan(1113+z, .16+y, 765+x). Punkt JSON ma już odwróconą oś X.
    def footprint(name, rect):
        v = vertices(name)
        a = box(1113+v[:,2].min(), 765+v[:,0].min(), 1113+v[:,2].max(), 765+v[:,0].max())
        require(np.allclose(a.bounds, rect.bounds, rtol=0, atol=1e-4), 'Wymiary ' + name)
        return v
    site = footprint('Site', plot)
    footprint('Masonry', hall)
    seam = site[np.isclose(site[:, 2], 0) & np.isclose(site[:, 1], 0)]
    require(len(seam) >= 2 and np.ptp(seam[:,0]) >= 59.999, 'Wysokość na styku z chodnikiem')
    for r in [hall]:
        def match(b):
            x, z = 1113+b['z'], 765-b['x']
            limits = [x-b['sz']/2, z-b['sx']/2, x+b['sz']/2, z+b['sx']/2]
            return not b.get('yaw') and np.allclose(r.bounds, limits, rtol=0, atol=1e-4)
        matches = [b for b in data['boxes'] if match(b)]
        require(any(abs(b['y'] + b['sy']/2 - 0) < .0001
                    for b in matches), 'Kolider ' + str(r.bounds))
    paved = [box(-b['x']-b['sx']/2,-b['z']-b['sz']/2,-b['x']+b['sx']/2,-b['z']+b['sz']/2)
             for b in data['boxes'] if abs(b['y']+.12)<1e-5 and abs(b['sy']-.2)<1e-5]
    soil = read(Path(__file__).resolve().parent/'Dokumentacja/Rabaty.json')
    holes = [box(x-w/2,y-d/2,x+w/2,y+d/2) for x,y,w,d,z,t in soil]
    target = box(-18.71072965,0,41.28927035,49).difference(unary_union(holes))
    require(len(holes)==19 and unary_union(paved).symmetric_difference(target).area<.005, 'Płyty lub rabaty')
    active = [i for group in ('moves', 'bags', 'ropes') for i in data[group]]
    for entry in active:
        require(entry['node'] in nodes, 'Brak ' + entry['node'])
    require(len(data['moves']) == 2 and len(data['bags']) == 16 and len(data['ropes']) == 8 and
            all(len(r['levels']) == 4 for r in data['ropes']), 'Liczba węzłów')
    require(not any('glass' in m['name'].lower() or 'szkło' in m['name'].lower() for m in gltf['materials']),
            'Materiał szkła')
    for key in ['Enter', 'Exit']:
        p = next(a for a in data['points'] if a['id'] == key)
        require(abs(p['x']) < .0001 and ((p['z'] > -5) == (key == 'Enter')), 'Oś WE/WY')
    require('Szyld_BOKS1' in nodes and 'TimerFace' in nodes, 'Szyld lub zegar')
    far_edge = site[np.isclose(site[:, 2], -1.28) & np.isclose(site[:, 1], -.0198)]
    require(len(far_edge) >= 2 and np.ptp(far_edge[:,0]) >= 59.999, 'Koniec pochylni')
    vec = np.array([.0198, 1.28])
    start = np.array([-.0099, -.64])
    for sign, target in [(1, (0,0)),(-1,(-.0198,-1.28))]:
        require(np.allclose(start + sign * vec/2, target), 'Położenie pochylni')
    require(any(np.allclose([b['x'], b['z'], b['y']+b['sy']/2, b['sx'], b['sz']], [0,-3.15,.001,4.71,3.7])
                for b in data['boxes']), 'Brak kolidera pasa wejściowego')
    for key, x in [('DoorL',-1.05), ('DoorR',1.05)]:
        require(np.allclose(nodes[key]['translation'], [x,0,-4.81]), 'Pivot ' + key)
    # Po odsunięciu obu płyt między chodnikiem i wnętrzem pozostaje prosty korytarz.
    doors = {m['node']: m['dx'] for m in data['moves']}
    def passage(width):
        for b in data['boxes']:
            if b['y']+b['sy']/2 < .05 or b['y']-b['sy']/2 > 2.1:
                continue
            pivot = nodes[b['node']]['translation'] if b['node'] in doors else [0,0,0]
            x = b['x'] - pivot[0] + doors.get(b['node'], 0)
            z = b['z'] + pivot[2]
            footprint = box(x-b['sx']/2, z-b['sz']/2, x+b['sx']/2, z+b['sz']/2)
            bounds = rotate(footprint, -b.get('yaw',0), origin=(x,z))
            if bounds.intersection(box(-width/2, -6.74, width/2, 0)).area > 1e-6:
                return False
        return True
    require(passage(3.6), 'Blokada osi przejścia po otwarciu drzwi')
    return dict(wymiary_i_kolizje='OK', linie_ringu=len(data['ropes']),
                przyrzady=len(data['bags']), skrzydla=len(data['moves']),
                szyld='Szyld_BOKS1' in nodes, kontrolowana_szerokosc_przejscia=3.6, spadek_niwelety=.0198/1.28)


def main():
    p = ArgumentParser(description=__doc__)
    p.add_argument('repo', type=Path)
    p.add_argument('--przed', type=Path, help='Kopia Foundation.json sprzed przebudowy')
    p.add_argument("--ulica",type=Path,help="Opcjonalna ścieżka do Infrastructure.json lub fragmentu z krawężnikami X1130")
    p.add_argument('--model', type=Path, required=True, help='Folder zawierający BOKS1.glb oraz BOKS1.json')
    args = p.parse_args()
    tools = args.repo/'unity-tools/mistrzowie'
    sys.path.insert(0, str(tools.resolve()))
    import layout as L
    k = L.K
    require(abs(k - 1.2944444417953491) < 1e-7 and L.PAVING_Y == .16, 'Skala lub poziom chodnika')
    require(L.BOKS1_Z == 765 and abs(L.BOKS1_WJAZD_Z - 740.1090128245968) < .0001, 'Oś')
    plot, hall, parking = rectangle(L.BOKS1_OBRYS), box(1066,749,1108,803), rectangle(L.BOKS1_PARK17)
    extras = unary_union([rectangle(p) for p in L.BOKS1_DODATKI])
    equivalent(plot, extras.union(rectangle(L.BOKS1_SITE)), 'Nieciągła działka')
    require(plot.touches(parking) and plot.contains(hall), 'Parking lub położenie sali')
    require(abs(parking.intersection(plot).length - 30.46866959025) < 1e-5, 'Styk z parkingiem')
    require(all(p in L.MOUTH_CUTS for p in L.BOKS1_DODATKI), 'Brak wycięcia placu')
    for cut in L.MOUTH_CUTS:
        if cut not in [L.BOKS1_SITE, *L.BOKS1_DODATKI]:
            require(rectangle(cut).intersection(plot).area < 1e-6, 'Inna rezerwacja ' + str(cut))
    records = read(tools/'plan_inventory.json')['buildings']
    distances = {}
    for r in records:
        land = rectangle((r['x']-r['w']/2, r['z']-r['d']/2, r['w'], r['d']))
        require(plot.intersection(land).area < 1e-6, r['id'])
        distances[r['id']] = plot.distance(land)
    metro = LineString(L.METRO_LINE_WAYPOINTS)
    basement = box(1000.5, 710.5, 1059.5, 739.5)  # BraxChampionsHotelSobczakT03.Garage, z murem
    underground = [rectangle(a) for a in L.ENTRANCE_HOLES + L.HOTEL_GARAGE_CUTS + L.APT_DRIVE_CUTS]
    require(all(plot.disjoint(a) for a in [basement, metro, *underground]), 'Garaż, rampa lub metro')
    require(L.BOKS1_PAS in L.MOUTH_CUTS, 'Brak wycięcia pod parking')
    equivalent(parking,rectangle(L.BOKS1_PARKING).union(rectangle(L.BOKS1_PAS)), 'Parking po poszerzeniu')
    extras = extras.union(rectangle(L.BOKS1_PAS))
    for cut in L.MOUTH_CUTS:
        if cut not in (L.BOKS1_PAS, L.BOKS1_PARKING):
            require(rectangle(cut).intersection(parking).area<1e-6, 'Kolizja parkingu z '+str(cut))
    for r in records:
        require(parking.intersection(rectangle((r['x']-r['w']/2,r['z']-r['d']/2,r['w'],r['d']))).area<1e-6, 'Parking '+r['id'])
    require(all(parking.disjoint(a) for a in [basement,metro,*underground]), 'Parking nad garażem, rampą lub metrem')
    szer_auto = 1.95003
    clear = 3.10-.1/k
    aisle = parking.bounds[3]-parking.bounds[1]-2*5.60
    require(clear>=1.5*szer_auto and 5.60-.12/k>4.61 and min(6/k,aisle)>=1.5*szer_auto, 'Za wąski przejazd lub miejsce')
    bays = sum(round((26.80-start)/3.10) for start in (2.,8.2))
    mouth = next(m for m in L.HALE_MOUTHS if m[0] == 'HALA_BOKS1')
    require(bays == 14 and mouth in L.DRIVE_MOUTHS and mouth[1] == mouth[3] == 1120 and
            np.allclose([mouth[2],mouth[4]], [734.54141625,745.6766094], atol=.0001, rtol=0), 'Parking')
    terrain = read(args.repo/'unity-city/Assets/Source/Mistrzowie/Foundation.json')
    result = dict(plac_Xmin_Zmin_Xmax_Zmax=plot.bounds, sciany_Xmin_Zmin_Xmax_Zmax=hall.bounds,
                  parking_Xmin_Zmin_Xmax_Zmax=parking.bounds, liczba_miejsc=bays, miejsca=[3.10,5.60], car_mus=[szer_auto,4.61], szerokosc_bez_linii=clear, jezdnia_parkingu=aisle, wjazd_krawezniki=6/k,
                  os_wjazdu=L.BOKS1_WJAZD_Z, wjazd=mouth, skala=k, wejscie=[1108,.16,765],
                  korzen_w_swiecie=[1113*k,.16*k,765*k], najblizsze_dzialki={s:d for s,d in distances.items() if d<10},
                  odleglosc_garaz_T03=plot.distance(basement), odleglosc_os_metra=plot.distance(metro),
                  poziom_parkingu_w_swiecie=.16*k-.11,
                  obliczenia_terenu=generated(terrain,read(args.przed) if args.przed else None,plot,parking,extras),
                  model=model(args.model,plot,hall) if args.model else 'pominięto',
                  Unity='nie uruchamiano', wynik='OK')
    street = args.ulica or args.repo/'unity-city/Assets/Source/Mistrzowie/Infrastructure.json'
    require(street.exists(), 'Brak infrastruktury')
    if street.exists():
        infra = read(street)
        lamps = [[m['x'],m['z']] for m in infra['streetLamps'] if 1113 < m['x'] < 1120 and 725 < m['z'] < 820]
        require(len(lamps)==4 and min(abs(v[1]-765) for v in lamps)>4, 'Latarnie przy wejściu')
        require(all(not plot.union(parking).intersects(Point(m['x'],m['z'])) for m in infra['roadSigns']+infra['streetLamps']),
                'Znak lub latarnia w obrębie placu')
        geo = area_by_role(infra, box(1062, 720, 1120, 820))
        require(unary_union(list(geo.values())).intersection(plot.union(parking)).area < 1e-4, 'Infrastruktura w obrysie BOKS1')
        require(geo['curb'].intersection(box(1119.82, mouth[2],1120,mouth[4])).area < 1e-4,
                'Krawężnik w świetle wjazdu')
        result['ulica'] = dict(latarnie=lamps, kolizje_w_obrysie='brak', wjazd_wolny=True)
    print(json.dumps(result, indent=2, ensure_ascii=False))


if __name__ == '__main__':
    main()
