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


def save_source(spec, destination, source, author, license_url, *, local=None):
    data = local.read_bytes() if local is not None else fetch(spec['url'])
    if spec.get('md5') and hashlib.md5(data).hexdigest() != spec['md5']:
        raise RuntimeError('Official source digest mismatch: ' + str(destination))
    if spec.get('sha256') and hashlib.sha256(data).hexdigest() != spec['sha256']:
        raise RuntimeError(f"Reviewed source mismatch: {destination.name}, expected SHA-256={spec['sha256']}, "
                           f"received SHA-256={hashlib.sha256(data).hexdigest()}, bytes={len(data)}")
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_bytes(data)
    RECEIPT.append({'file': str(destination.relative_to(ROOT)), 'bytes': len(data),
                    'sha256': hashlib.sha256(data).hexdigest(), 'source': source,
                    'download': spec['url'], 'author': author, 'license': 'CC0-1.0',
                    'license_url': license_url})


def polyhaven_maps(asset_id, label, size, author):
    data = json.loads(fetch('https://api.polyhaven.com/files/' + asset_id))
    diffuse = next(k for k in data if k.lower() in ('diff', 'diffuse'))
    for channel, suffix, ext in [(diffuse, 'Albedo', 'jpg'), ('nor_gl', 'Normal', 'png'), ('arm', 'ARM', 'jpg')]:
        save_source(data[channel][size][ext], TEXTURES / (label + suffix + '.' + ext),
                    'https://polyhaven.com/a/' + asset_id, author, 'https://polyhaven.com/license')


def model(asset_id, filename):
    spec = {'url': 'https://www.innerscene.com/api/library/' + asset_id + '/download'}
    local = None
    if (os.environ.get('GITHUB_REF') == 'refs/heads/claude/miasto-opus-20261031'
            and os.environ.get('BRAXHORN_RESTORE_REVIEWED_BAG') == '1'):
        # The vendor can return a valid GLB containing only a notice (#225).
        # Match the pinned review archive before writing anything into Assets.
        receipt = ROOT / 'reviewed-gym-source/unity-city/Assets/Kickboxing/asset-provenance.json'
        relative = 'unity-city/Assets/Kickboxing/Models/' + filename
        matches = [item for item in json.loads(receipt.read_bytes())['assets']
                   if item.get('file') == relative]
        if len(matches) != 1 or not matches[0].get('sha256'):
            raise RuntimeError('Missing or ambiguous R1 reviewed digest: ' + filename)
        spec['sha256'] = matches[0]['sha256']
        local = ROOT / 'unity-tools/kickboxing/reviewed' / filename
        if not local.is_file():
            local = None
    save_source(spec,
                MODELS / filename, 'https://www.innerscene.com/tools/library/3d-parts/' + asset_id,
                'Innerscene', 'https://www.innerscene.com/tools/library/terms', local=local)


def fixtures():
    if os.environ.get('BRAX_R1_CERAMIKA') == 'true':
        if os.environ.get('GITHUB_REF') != 'refs/heads/claude/miasto-opus-20261031':
            raise RuntimeError("R1 fixtures outside the Miasto branch")
        print("BRAX_R1_CERAMIKA local BraxCeramika: WC + umywalka")
        return
    model('compact-wc-close-coupled-toilet-84214efd', 'Toilet.glb')
    model('basin-pedestal-sink-cabinet-81678fc4', 'Sink.glb')


def main():
    polyhaven_maps('brick_wall_10', 'Brick', '2k', 'Dimitrios Savva / Poly Haven')
    polyhaven_maps('fabric_leather_01', 'Leather', '1k', 'Rob Tuytel / Poly Haven')
    polyhaven_maps('fine_grained_wood', 'Wood', '1k', 'Rob Tuytel / Poly Haven')
    polyhaven_maps('rubber_tiles', 'Rubber', '1k', 'Amal Kumar / Poly Haven')
    fixtures()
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
    lamp = json.loads(fetch('https://api.polyhaven.com/files/hanging_industrial_lamp'))['gltf']['1k']['gltf']
    lamp_root = MODELS / 'PendantLamp'
    source = 'https://polyhaven.com/a/hanging_industrial_lamp'
    save_source(lamp, lamp_root / 'PendantLamp.gltf', source, 'Kuutti Siitonen / Poly Haven', 'https://polyhaven.com/license')
    for name, spec in lamp['include'].items():
        path = pathlib.PurePosixPath(name)
        if path.is_absolute() or '..' in path.parts:
            raise RuntimeError('Unsafe source path')
        save_source(spec, lamp_root / path, source, 'Kuutti Siitonen / Poly Haven', 'https://polyhaven.com/license')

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
