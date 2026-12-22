"""Modele MM127, których glTFast 6.20 nie wczytuje w całości. Poprawia zapis pliku .glb na maszynie budującej, nie wygląd:
siatki, animacje i obrazy zostają te same, oryginały w zaszyfrowanych paczkach też. Drugie uruchomienie niczego nie zmienia.

22.12.2026, próbka w Unity po #136:
  Aquapark.glb    sześć obrazów WebP. glTFast nie zna EXT_texture_webp i odrzuca cały model. Te same piksele jako PNG.
  Stacja.glb      jeden węzeł główny bez animacji. Unity nadaje mu nazwę pliku i znika BRAXHORN_Z330. Węzeł nad nim.
  Fala.glb        siedem obrazów to zaślepki 1x1, prawdziwe mapy są w grze w RS_Play/maps. Bar był bez tekstur.
  Sklep.glb, Tankowanie.glb   tekstury postaci w zestawie UV 3 i 4, glTFast czyta 0 i 1. Zamiana numerów zestawów.
"""
import importlib
import io
import json
import struct
import subprocess
import sys
from pathlib import Path

PLIKI = ['Assets/Braxhorn/AquaparkV10/Aquapark.glb', 'Assets/Braxhorn/BarFala/Fala.glb',
         'Assets/Braxhorn/StacjaV5/Stacja.glb', 'Assets/Braxhorn/StacjaV5/Sklep.glb',
         'Assets/Braxhorn/StacjaV5/Tankowanie.glb']
STACJA, KORZEN = PLIKI[2], 'BRAXHORN_Z330'
MAPY = '../RS_Play/maps/'
WEBP = 'EXT_texture_webp'
PILLOW = 'pillow==11.3.0'          # ta sama wersja co w mistrzowie-apk.yml


def czytaj(path):
    data = path.read_bytes()
    magic, wersja, dlugosc = struct.unpack_from('<4sII', data)
    njs, tjs = struct.unpack_from('<I4s', data, 12)
    nbin, tbin = struct.unpack_from('<I4s', data, 20+njs)
    if (magic, wersja, dlugosc, tjs, tbin) != (b'glTF', 2, len(data), b'JSON', b'BIN\0') or 28+njs+nbin != len(data):
        raise ValueError('nieznany układ pliku ' + str(path))
    return json.loads(data[20:20+njs]), bytearray(data[28+njs:])


def zapisz(path, js, dane):
    dane += b'\0' * (-len(dane) % 4)
    js['buffers'][0]['byteLength'] = len(dane)
    raw = json.dumps(js, ensure_ascii=False, separators=(',', ':')).encode('utf-8')
    raw += b' ' * (-len(raw) % 4)
    tmp = path.with_suffix('.glb.tmp')
    with open(tmp, 'wb') as f:
        f.write(struct.pack('<4sII', b'glTF', 2, 28+len(raw)+len(dane)))
        f.write(struct.pack('<I4s', len(raw), b'JSON') + raw)
        f.write(struct.pack('<I4s', len(dane), b'BIN\0'))
        f.write(dane)
    tmp.replace(path)


def pillow():
    # #137: maszyna testów i maszyna etapu miasta odtwarzają modele, zanim ktokolwiek zainstaluje tam Pillow.
    try:
        return importlib.import_module('PIL.Image')
    except ImportError:
        subprocess.run([sys.executable, '-m', 'pip', 'install', '--disable-pip-version-check', '--retries', '10', PILLOW], check=True)
        importlib.invalidate_caches()
        return importlib.import_module('PIL.Image')


def obrazy_webp(js, dane):
    ile = 0
    for t in js.get('textures', []):
        ext = t.get('extensions', {}).pop(WEBP, None)
        if ext is not None:
            t['source'] = ext['source']
            if not t['extensions']:
                del t['extensions']
    for obraz in js.get('images', []):
        if obraz.get('mimeType') != 'image/webp':
            continue
        Image = pillow()
        view = js['bufferViews'][obraz['bufferView']]
        start = view.get('byteOffset', 0)
        with Image.open(io.BytesIO(bytes(dane[start:start+view['byteLength']]))) as im:
            im.load()
            if im.format != 'WEBP' or im.mode not in ('RGB', 'RGBA') or getattr(im, 'n_frames', 1) != 1:
                raise ValueError('nieoczekiwany obraz WebP')
            out = io.BytesIO()
            im.save(out, 'PNG')
            with Image.open(io.BytesIO(out.getvalue())) as png:
                if png.size != im.size or png.mode != im.mode or png.tobytes() != im.tobytes():
                    raise ValueError('PNG różni się od obrazu WebP')
        dane += b'\0' * (-len(dane) % 4)
        # Dane siatek zostają na swoich miejscach. Nowy obraz trafia na koniec pliku.
        js['bufferViews'][obraz['bufferView']] = {'buffer': 0, 'byteOffset': len(dane), 'byteLength': len(out.getvalue())}
        dane += out.getvalue()
        obraz['mimeType'] = 'image/png'
        ile += 1
    for k in ('extensionsUsed', 'extensionsRequired'):
        if WEBP in js.get(k, []):
            js[k].remove(WEBP)
            if not js[k]:
                del js[k]
    return ile


def srednia(dane):
    Image = pillow()
    with Image.open(io.BytesIO(dane)) as im:
        return im.size, im.convert('RGB').resize((1, 1), Image.Resampling.BOX).getpixel((0, 0))


def wspolne_mapy(js, dane, plik):
    """W pliku zostały zaślepki 1x1 i odnośnik do wspólnego folderu map autora, w grze to RS_Play/maps."""
    ile = 0
    for obraz in js.get('images', []):
        uri = obraz.get('uri')
        if uri is None:
            continue
        nazwa = uri.rsplit('/', 1)[-1]
        mapa = plik.parent/MAPY/nazwa
        if uri not in ('../../maps/'+nazwa, MAPY+nazwa) or not mapa.is_file():
            raise ValueError('brak wspólnej mapy ' + uri[:80])
        if uri == MAPY+nazwa:
            continue
        view = js['bufferViews'][obraz.pop('bufferView')]
        start = view.get('byteOffset', 0)
        rozmiar, zaslepka = srednia(bytes(dane[start:start+view['byteLength']]))
        prawdziwy, kolor = srednia(mapa.read_bytes())
        print('BRAX_MM127_MAPA', nazwa, prawdziwy, 'kolor', kolor, 'zaślepka', rozmiar, zaslepka, flush=True)
        if rozmiar != (1, 1) or min(prawdziwy) < 256:
            raise ValueError('mapa '+nazwa+' nie pasuje do modelu')
        obraz['uri'] = MAPY+nazwa
        ile += 1
    return ile


def tekstury_materialu(m):
    pbr = m.get('pbrMetallicRoughness', {})
    opisy = [pbr.get('baseColorTexture'), pbr.get('metallicRoughnessTexture'), m.get('normalTexture'),
             m.get('occlusionTexture'), m.get('emissiveTexture')]
    for ext in m.get('extensions', {}).values():
        opisy += [v for k, v in ext.items() if k.endswith('Texture')]
    return [t for t in opisy if t]


def zestawy_uv(js):
    zamiany = {}
    for i, m in enumerate(js.get('materials', [])):
        opisy = tekstury_materialu(m)
        uzyte = {t.get('texCoord', 0) for t in opisy}
        if max(uzyte, default=0) < 2:
            continue
        if any('texCoord' in e for t in opisy for e in t.get('extensions', {}).values()) or len(uzyte) > 2:
            raise ValueError('materiał z więcej niż dwoma zestawami UV')
        wolne = [n for n in (0, 1) if n not in uzyte]
        zamiany[i] = {n: wolne.pop(0) for n in sorted(uzyte) if n > 1}
        for t in opisy:
            if t.get('texCoord', 0) > 1:
                t['texCoord'] = zamiany[i][t['texCoord']]
    for mesh in js.get('meshes', []):
        for p in mesh['primitives']:
            for z, na in zamiany.get(p.get('material'), {}).items():
                a = p['attributes']
                a[f'TEXCOORD_{na}'], a[f'TEXCOORD_{z}'] = a[f'TEXCOORD_{z}'], a[f'TEXCOORD_{na}']
    return len(zamiany)


def wezel_glowny(js):
    scena = js['scenes'][js.get('scene', 0)]
    if len(scena['nodes']) != 1 or js['nodes'][scena['nodes'][0]].get('name') != KORZEN or js.get('animations'):
        return 0
    js['nodes'].append({'name': 'Stacja', 'children': scena['nodes']})
    scena['nodes'] = [len(js['nodes'])-1]
    return 1


def popraw(path, nazwa):
    js, dane = czytaj(path)
    if len(js['buffers']) != 1 or 'uri' in js['buffers'][0]:
        raise ValueError('dane poza plikiem ' + nazwa)
    wynik = dict(webp=obrazy_webp(js, dane), mapy=wspolne_mapy(js, dane, path), uv=zestawy_uv(js),
                 korzen=wezel_glowny(js) if nazwa == STACJA else 0)
    if any(wynik.values()):
        zapisz(path, js, dane)
    print('BRAX_MM127_MODEL', nazwa, json.dumps(wynik), flush=True)
    return wynik


def prepare(project):
    return {nazwa: popraw(Path(project)/nazwa, nazwa) for nazwa in PLIKI}


if __name__ == '__main__':
    prepare(Path(sys.argv[1]))
