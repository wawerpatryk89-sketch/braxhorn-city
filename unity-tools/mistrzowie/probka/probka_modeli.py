"""Próbka modeli MM127: otwiera paczki na maszynie GitHuba i opisuje budowę plików .glb (bez geometrii i bez obrazów).
probka_modeli.py KATALOG_PROJEKTU. Nie uruchamia Unity ani budowy, niczego nie wysyła."""
import collections
import json
import shutil
import struct
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
ROOT = HERE.parents[2]
PACZKI = ['braxhorn-mistrzowie-aquaparkv10-20261221', 'braxhorn-mistrzowie-stacjav5-20261221',
          'braxhorn-mistrzowie-falabar-20261221']
# Rozszerzenia, które glTFast 6.20.0 z pakietami tego projektu (KTX, meshopt, bez Draco) umie wczytać.
UMIE = {'KHR_texture_basisu', 'EXT_meshopt_compression', 'KHR_materials_pbrSpecularGlossiness', 'KHR_materials_unlit',
        'KHR_materials_variants', 'KHR_texture_transform', 'KHR_mesh_quantization', 'KHR_materials_transmission',
        'EXT_mesh_gpu_instancing', 'KHR_lights_punctual', 'KHR_materials_clearcoat'}

MAPY = 'braxhorn-mistrzowie-apartamenty-20261220'
PRZEGLAD = [MAPY] + ['braxhorn-mistrzowie-'+n+'-20261221' for n in (
    'promenada12', 'biurawawer', 'maksilena', 'panoramav2', 'ekipaplaza', 'wiezev10', 'deby', 'aquawidok', 'wlewyv3')]


def czytaj(path):
    data = path.read_bytes()
    magic, version, size = struct.unpack_from('<4sII', data)
    assert magic == b'glTF', 'to nie jest .glb'
    off, kawalki = 12, []
    while off + 8 <= len(data):
        n, typ = struct.unpack_from('<I4s', data, off)
        kawalki.append((typ, n))
        if typ == b'JSON':
            js = json.loads(data[off+8:off+8+n])
        off += 8 + n
    return js, dict(wersja=version, rozmiar=size, plik=len(data), kawalki=[(t.decode('latin1').strip('\0'), n) for t, n in kawalki])


def opis(path):
    js, info = czytaj(path)
    acc = js.get('accessors', [])
    nodes = js.get('nodes', [])
    print('\n##', path.name, json.dumps(info))
    print('generator', js.get('asset'))
    used, req = js.get('extensionsUsed', []), js.get('extensionsRequired', [])
    print('extensionsUsed', used, 'extensionsRequired', req)
    print('WYMAGANE, KTÓRYCH glTFast NIE UMIE:', [e for e in req if e not in UMIE] or 'brak')
    print({k: len(js.get(k, [])) for k in ('scenes', 'nodes', 'meshes', 'materials', 'textures', 'images', 'accessors',
                                          'bufferViews', 'buffers', 'animations', 'skins', 'cameras')})
    print('buffers', [(b['byteLength'], 'uri' in b) for b in js.get('buffers', [])])
    print('obrazy', collections.Counter(i.get('mimeType', i.get('uri', '?')) for i in js.get('images', [])))
    for i, s in enumerate(js.get('scenes', [])):
        korzenie = s.get('nodes', [])
        print('scena', i, s.get('name'), 'korzeni', len(korzenie), [
            {k: nodes[n].get(k) for k in ('name', 'translation', 'rotation', 'scale') if k in nodes[n]} for n in korzenie[:4]])
    tryby = collections.Counter(p.get('mode', 4) for m in js.get('meshes', []) for p in m['primitives'])
    print('tryby prymitywów', tryby, 'bez POSITION', sum('POSITION' not in p['attributes'] for m in js.get('meshes', []) for p in m['primitives']))
    print('atrybuty', collections.Counter((k, acc[v]['type'], acc[v]['componentType']) for m in js.get('meshes', [])
                                         for p in m['primitives'] for k, v in p['attributes'].items()))
    print('rozszerzenia prymitywów', collections.Counter(e for m in js.get('meshes', []) for p in m['primitives'] for e in p.get('extensions', {})))
    print('indeksy', collections.Counter(acc[p['indices']]['componentType'] if 'indices' in p else 'brak' for m in js.get('meshes', []) for p in m['primitives']))
    print('sparse', sum('sparse' in a for a in acc), 'accessor bez bufferView', sum('bufferView' not in a for a in acc),
          'pustych', sum(a['count'] == 0 for a in acc))
    # Ten sam accessor w dwóch rolach: glTFast 6.20 zapisuje to jako błąd (AccessorInconsistentUsage).
    rola = collections.defaultdict(set)
    for a in js.get('animations', []):
        kanaly = collections.Counter(c['target'].get('path') for c in a['channels'])
        czasy = [acc[s['input']] for s in a['samplers']]
        print('animacja', a.get('name'), 'kanały', dict(kanaly), 'interpolacja', collections.Counter(s.get('interpolation', 'LINEAR') for s in a['samplers']),
              'koniec', max(c.get('max', [0])[0] for c in czasy), 'rozszerzenia', collections.Counter(e for c in a['channels'] for e in c['target'].get('extensions', {})),
              'bez węzła', sum('node' not in c['target'] for c in a['channels']))
        for c in a['channels']:
            s = a['samplers'][c['sampler']]
            rola[s['input']].add('czas')
            rola[s['output']].add(c['target'].get('path'))
            t = acc[s['output']]
            rola[('typ', c['target'].get('path'))].add((t['type'], t['componentType']))
    for m in js.get('meshes', []):
        for p in m['primitives']:
            if 'indices' in p:
                rola[p['indices']].add('indeksy')
            for k, v in p['attributes'].items():
                rola[v].add('siatka')
            for t in p.get('targets', []):
                for v in t.values():
                    rola[v].add('mimika')
    for s in js.get('skins', []):
        if 'inverseBindMatrices' in s:
            rola[s['inverseBindMatrices']].add('kości')
    dwa = {k: v for k, v in rola.items() if isinstance(k, int) and len(v) > 1}
    print('accessor w kilku rolach', len(dwa), collections.Counter(tuple(sorted(map(str, v))) for v in dwa.values()))
    print('typy kanałów', {k[1]: sorted(v) for k, v in rola.items() if isinstance(k, tuple)})
    print('cele mimiki', collections.Counter(len(p.get('targets', [])) for m in js.get('meshes', []) for p in m['primitives']))
    zakres = [i for i, v in enumerate(js.get('bufferViews', [])) if v.get('byteOffset', 0) + v['byteLength'] > js['buffers'][v['buffer']]['byteLength']]
    print('bufferView poza plikiem', len(zakres), 'materiały z rozszerzeniami', collections.Counter(e for m in js.get('materials', []) for e in m.get('extensions', {})))
    puste = [n.get('name') for n in nodes if not n.get('name')]
    print('węzły bez nazwy', len(puste), 'z siatką poza zakresem', sum(n.get('mesh', 0) >= max(1, len(js.get('meshes', []))) for n in nodes))
    return {n.get('name') for n in nodes}


def main(projekt):
    from install_owner_media import open_pack
    unity = ROOT / 'unity-city'
    projekt.mkdir(parents=True)
    for katalog in ('Packages', 'ProjectSettings'):
        shutil.copytree(unity / katalog, projekt / katalog)
    (projekt / 'Assets/Editor').mkdir(parents=True)
    shutil.copy2(HERE / 'ProbkaModeli.cs', projekt / 'Assets/Editor/ProbkaModeli.cs')
    nazwy = {}
    for paczka in PACZKI:
        with tempfile.TemporaryDirectory() as tmp:
            out = open_pack(paczka, Path(tmp))
            if out is None:
                raise SystemExit('nie otwarto ' + paczka)
            for src in sorted(p for p in out.rglob('*.glb')):
                rel = src.relative_to(out)
                dest = projekt / rel
                dest.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(src, dest)
                shutil.copy2(unity / (str(rel) + '.meta'), str(dest) + '.meta')
                nazwy[src.stem] = opis(src)
    for paczka in PACZKI[:1]:
        with tempfile.TemporaryDirectory() as tmp:
            for src in open_pack(paczka, Path(tmp)).rglob('*.bytes'):
                shutil.copy2(src, projekt / src.relative_to(Path(tmp) / paczka))
    # Szczegóły tego, co poprawia modele_mm127, potem sama poprawka i drugi opis.
    from PIL import Image
    import io
    for paczka in PRZEGLAD:
        with tempfile.TemporaryDirectory() as tmp:
            out = open_pack(paczka, Path(tmp))
            if out is None:
                raise SystemExit('nie otwarto ' + paczka)
            if paczka == MAPY:
                shutil.copytree(out / 'Assets/Braxhorn/RS_Play/maps', projekt / 'Assets/Braxhorn/RS_Play/maps')
                for meta in (unity / 'Assets/Braxhorn/RS_Play/maps').glob('*.meta'):
                    shutil.copy2(meta, projekt / 'Assets/Braxhorn/RS_Play/maps' / meta.name)
            for src in sorted(out.rglob('*.glb')):
                js, _ = czytaj(src)
                data = src.read_bytes()
                baza = 28 + struct.unpack_from('<I', data, 12)[0]
                obrazy = []
                for i in js.get('images', []):
                    if 'bufferView' in i:
                        v = js['bufferViews'][i['bufferView']]
                        kawalek = data[baza+v.get('byteOffset', 0):][:v['byteLength']]
                        try:
                            with Image.open(io.BytesIO(kawalek)) as im:
                                obrazy.append((im.size, im.format, i.get('uri')))
                        except Exception:
                            obrazy.append((None, i.get('mimeType'), i.get('name'), kawalek[:12].hex(), len(kawalek)))
                    else:
                        obrazy.append((None, None, i.get('uri')))
                male = [o for o in obrazy if o[0] is None or min(o[0]) < 16 or o[2] or o[1] == 'WEBP']
                uv = sum(t.get('texCoord', 0) > 1 for m in js.get('materials', []) for t in __import__('modele_mm127').tekstury_materialu(m))
                zle = [e for e in js.get('extensionsRequired', []) if e not in UMIE]
                print('PRZEGLĄD', paczka[21:-9], src.name, 'obrazów', len(obrazy), 'UWAGA' if male or uv or zle else 'ok', male[:8], 'uv', uv, zle)
    import modele_mm127
    for nazwa in modele_mm127.PLIKI:
        js, _ = czytaj(projekt / nazwa)
        print('\nPRZED', nazwa, 'obrazy', [(i.get('name'), i.get('uri'), 'bufferView' in i) for i in js.get('images', [])])
        for i, m in enumerate(js.get('materials', [])):
            uv = sorted({t.get('texCoord', 0) for t in modele_mm127.tekstury_materialu(m)})
            if max(uv, default=0) > 0:
                print('  materiał', i, m.get('name'), 'UV', uv, 'prymitywów', sum(p.get('material') == i for x in js['meshes'] for p in x['primitives']))
    for nazwa in ('Fala', 'LOD1'):
        js, _ = czytaj(projekt / f'Assets/Braxhorn/BarFala/{nazwa}.glb')
        for i, m in enumerate(js['materials']):
            pbr = m.get('pbrMetallicRoughness', {})
            t = pbr.get('baseColorTexture')
            print('MATERIAŁ', nazwa, i, m.get('name'), 'obraz', js['images'][js['textures'][t['index']]['source']]['name'] if t else None, t,
                  'kolor', [round(c, 3) for c in pbr.get('baseColorFactor', [])], 'rough', pbr.get('roughnessFactor'), 'metal', pbr.get('metallicFactor'))
            if t:
                for mesh in js['meshes']:
                    for p in mesh['primitives']:
                        if p.get('material') == i:
                            k = js['accessors'][p['attributes'][f"TEXCOORD_{t.get('texCoord', 0)}"]]
                            v = js['bufferViews'][k['bufferView']]
                            data = (projekt / f'Assets/Braxhorn/BarFala/{nazwa}.glb').read_bytes()
                            baza = 28 + struct.unpack_from('<I', data, 12)[0] + v.get('byteOffset', 0) + k.get('byteOffset', 0)
                            uv = struct.unpack_from('<%df' % (2*k['count']), data, baza)
                            q = js['accessors'][p['attributes']['POSITION']]
                            print('   ', mesh['name'], 'uv', [round(x, 2) for x in (min(uv[::2]), max(uv[::2]), min(uv[1::2]), max(uv[1::2]))], 'm', [round(b-a, 2) for a, b in zip(q['min'], q['max'])])
    modele_mm127.prepare(projekt)
    for nazwa in modele_mm127.PLIKI:
        js, info = czytaj(projekt / nazwa)
        print('PO', nazwa, info, js.get('extensionsRequired'), collections.Counter(i['mimeType'] for i in js.get('images', [])))
    import re
    dane = (unity / 'Assets/Mistrzowie/Z330/Z330Layout.cs').read_text(encoding='utf-8')
    trzeba = set(re.findall(r'new Zone\("([^"]+)"', dane)) | set(re.findall(r'Moving=\{(.*?)\}', dane)[0].strip('"').split('","'))
    trzeba |= set(re.findall(r',"([^",]+)"\),', dane.split('Services=')[0])) | {'BRAXHORN_Z330', 'Wjazd', 'Sensor_sklep'}
    klucz = lambda s: s.replace(' ', '_').replace('•', '_').replace('.', '_')
    ma = {klucz(n) for n in nazwy['Stacja'] if n}
    print('\nSTACJA: potrzebne', len(trzeba), 'brakuje w pliku', sorted(n for n in trzeba if klucz(n) not in ma) or 'nic')


if __name__ == '__main__':
    main(Path(sys.argv[1]).resolve())
