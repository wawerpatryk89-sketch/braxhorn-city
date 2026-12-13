"""Fetch selected CC0 sources only; keep a byte/provenance receipt.

No Unity packages are installed. Poly Haven maps are fetched individually and
checked against its official API digest; original models are never executed.
"""
import hashlib
import io
import json
import pathlib
import os
import urllib.request
from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parents[2]
ASSETS = ROOT / 'unity-city/Assets/Kickboxing'
TEXTURES = ASSETS / 'Textures'
MODELS = ASSETS / 'Models'
RECEIPT = []
HEADERS = {'User-Agent': 'Braxhorn-asset-review/1.0'}


def fetch(url):
    # 24.11.2026 (build 45461640064 padł na „Connection reset by peer” z Poly Haven): do 6 prób z narastającą przerwą,
    # jak w fetch_region.py / fetch_osiedle.py; pliki i tak sprawdza dalej SHA-256 z recenzji, więc wynik bez zmian
    import time
    for proba in range(6):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=HEADERS), timeout=120) as response:
                return response.read()
        except Exception as exc:  # noqa: BLE001 — sieć: reset, przerwany odczyt, 5xx, 429
            if proba == 5: raise
            print('retry', proba + 1, url, exc, flush=True); time.sleep(5 * (proba + 1))


def save_source(spec, destination, source, author, license_url):
    data = fetch(spec['url'])
    if spec.get('size') is not None and len(data) != spec['size']:
        raise RuntimeError('Official source size mismatch: ' + str(destination))
    if spec.get('md5') and hashlib.md5(data).hexdigest() != spec['md5']:
        raise RuntimeError('Official source digest mismatch: ' + str(destination))
    if spec.get('sha256') and hashlib.sha256(data).hexdigest() != spec['sha256']:
        raise RuntimeError('Reviewed source was changed upstream: ' + str(destination))
    dimensions = spec.get('dimensions')
    if dimensions:
        with Image.open(io.BytesIO(data)) as image:
            if list(image.size) != dimensions or min(image.size) < 2048:
                raise RuntimeError('Reviewed original is not the expected 2K image: ' + str(destination))
            image.verify()
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_bytes(data)
    RECEIPT.append({'file': str(destination.relative_to(ROOT)), 'bytes': len(data),
                    'sha256': hashlib.sha256(data).hexdigest(), 'source': source,
                    'download': spec['url'], 'author': author, 'license': 'CC0-1.0',
                    'license_url': license_url})
    if dimensions:
        RECEIPT[-1]['source_dimensions'] = dimensions


def source_profile():
    # This script is shared by several regions and WebGL. Only the Android R1
    # preparation step opts into the reviewed original 2K maps.
    if os.environ.get('BRAXHORN_R1_SOURCE_2K') == '1':
        review = json.loads(pathlib.Path(__file__).with_name('r1-polyhaven-2k.json').read_text())
        return '2k', review
    return '1k', None


def reviewed_polyhaven_spec(asset_id, name, spec, review):
    if review is None:
        return spec
    expected = review['assets'][asset_id]['files'][name]
    if any(spec.get(key) != expected[key] for key in ('url', 'md5', 'size')):
        raise RuntimeError('Reviewed Poly Haven source changed: ' + asset_id + '/' + name)
    return {**spec, **expected}


def polyhaven_maps(asset_id, label, size, author, review=None):
    data = json.loads(fetch('https://api.polyhaven.com/files/' + asset_id))
    diffuse = next(k for k in data if k.lower() in ('diff', 'diffuse'))
    for channel, suffix, ext in [(diffuse, 'Albedo', 'jpg'), ('nor_gl', 'Normal', 'png'), ('arm', 'ARM', 'jpg')]:
        name = label + suffix + '.' + ext
        spec = reviewed_polyhaven_spec(asset_id, name, data[channel][size][ext], review)
        save_source(spec, TEXTURES / name,
                    'https://polyhaven.com/a/' + asset_id, author, 'https://polyhaven.com/license')


def polyhaven_lamp(size, review=None):
    # The reviewed 2K glTF differs only in image URIs; its binary geometry and
    # all material/transform values are identical to the original 1K glTF.
    asset_id = 'hanging_industrial_lamp'
    lamp = json.loads(fetch('https://api.polyhaven.com/files/' + asset_id))['gltf'][size]['gltf']
    lamp_root = MODELS / 'PendantLamp'
    source = 'https://polyhaven.com/a/' + asset_id
    files = {'PendantLamp.gltf': lamp, **lamp['include']}
    if review is not None and set(files) != set(review['assets'][asset_id]['files']):
        raise RuntimeError('Reviewed Poly Haven lamp dependencies changed')
    for name, spec in files.items():
        path = pathlib.PurePosixPath(name)
        if path.is_absolute() or '..' in path.parts:
            raise RuntimeError('Unsafe source path')
        spec = reviewed_polyhaven_spec(asset_id, name, spec, review)
        save_source(spec, lamp_root / path, source, 'Kuutti Siitonen / Poly Haven', 'https://polyhaven.com/license')


def model(asset_id, filename):
    save_source({'url': 'https://www.innerscene.com/api/library/' + asset_id + '/download'},
                MODELS / filename, 'https://www.innerscene.com/tools/library/3d-parts/' + asset_id,
                'Innerscene', 'https://www.innerscene.com/tools/library/terms')


def main():
    size, review = source_profile()
    polyhaven_maps('brick_wall_10', 'Brick', '2k', 'Dimitrios Savva / Poly Haven')
    polyhaven_maps('fabric_leather_01', 'Leather', size, 'Rob Tuytel / Poly Haven', review)
    polyhaven_maps('fine_grained_wood', 'Wood', size, 'Rob Tuytel / Poly Haven', review)
    polyhaven_maps('rubber_tiles', 'Rubber', size, 'Amal Kumar / Poly Haven', review)
    model('compact-wc-close-coupled-toilet-84214efd', 'Toilet.glb')
    model('basin-pedestal-sink-cabinet-81678fc4', 'Sink.glb')
    if os.environ.get('BRAXHORN_RESTORE_REVIEWED_BAG') == '1':
        blend = ROOT / 'reviewed-gym-source/kickboxing-review/bag-source/bag-refined-before-export.blend'
        if hashlib.sha256(blend.read_bytes()).hexdigest() != '37b70dbd08cd1966e2add2e71b24b96b14e001133f40ce2661648eb608a12e9f':
            raise RuntimeError('Exact reviewed packed bag derivative is missing or changed')
        RECEIPT.append({'file': str(blend.relative_to(ROOT)), 'bytes': blend.stat().st_size,
            'sha256': hashlib.sha256(blend.read_bytes()).hexdigest(),
            'source': 'GitHub Actions run 40897925601, unity-kickboxing-review-b2279bd24f7ce1660160c6fc3af119e9820a32f9',
            'originalSourceSha256': '70676b234ba42882e05f1dc31c42b5c248c046904b586eab18991080b016df8b',
            'license': 'CC0-1.0; original project branding',
            'validation': 'exact output GLB byte checks run after Blender export'})
    else:
        save_source({'url': 'https://www.innerscene.com/api/library/boxing-gloves-and-bag-e3d766bc/download',
                     'sha256': '70676b234ba42882e05f1dc31c42b5c248c046904b586eab18991080b016df8b'},
                    ROOT / 'build-source/BoxingBagSource.glb',
                    'https://www.innerscene.com/tools/library/3d-parts/boxing-gloves-and-bag-e3d766bc',
                    'Innerscene', 'https://www.innerscene.com/tools/library/terms')
    # Exact project-owned pixels, losslessly re-encoded for Unity's importer.
    for source_name, target_name in [('mark.webp', 'Mark.png'), ('wide_a.webp', 'Wordmark.png')]:
        source_path = ROOT / 'public/assets/logo' / source_name
        with Image.open(source_path) as image:
            image.convert('RGBA').save(TEXTURES / target_name)
    # Keep the original separate glTF dependencies: no Blender round trip or
    # texture re-encoding is needed to import the real Poly Haven mesh in Unity.
    polyhaven_lamp(size, review)

    # Pinned owner-approved original composition. Static Unity JPEG, no web
    # request during gameplay; only resizing and JPEG compression was applied.
    mural_source = TEXTURES / 'MuralPaint.jpg'
    mural_bytes = mural_source.read_bytes()
    mural_digest = hashlib.sha256(mural_bytes).hexdigest()
    if mural_digest != 'e714741664dbedddc379a97a87f7d8757856c73438eeb34af10df058846628e8':
        raise RuntimeError('Original approved mural file digest mismatch')
    with Image.open(io.BytesIO(mural_bytes)) as painted:
        if painted.size != (1536, 614):
            raise RuntimeError('Original approved mural image ratio or resolution changed')
    RECEIPT.append({'file': str(mural_source.relative_to(ROOT)),
        'source': 'User-approved original BRAXHORN STREET FIGHTER graphic',
        'approved_original_png_sha256': 'c84fbc33ea871834a403a80169f09fa0db562254c0d2f082e655cbf4dafc73ef',
        'original_resolution_px': [1983, 793],
        'unity_resolution_px': [1536, 614],
        'source_encoding': 'JPEG q80 4:4:4, resize only; original composition fully preserved',
        'sha256': mural_digest,
        'bytes': len(mural_bytes),
        'author': 'BRAXHORN project artwork',
        'usage': 'Paint directly on existing rear-wall brick, without frame or panel',
        'license': 'project artwork, not a third-party CC0 material'})

    (ASSETS / 'asset-provenance.json').write_text(json.dumps({'assets': RECEIPT,
        'api_credit': 'Powered by Poly Haven', 'scope': 'Kickboxing room and annex only',
        'brand': {'owner': 'BRAXHORN', 'source': 'Existing public/assets/logo', 'pixelEdits': False}}, indent=2))
    print(json.dumps({'files': len(RECEIPT), 'bytes': sum(x['bytes'] for x in RECEIPT), 'receipt': str(ASSETS / 'asset-provenance.json')}))


if __name__ == '__main__':
    main()
