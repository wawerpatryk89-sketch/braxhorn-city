"""Two owner-supplied security staff. Stage only verified files in the private import tree."""
from hashlib import sha256, md5
from io import BytesIO
import json
from pathlib import Path
import re
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[2] / 'unity-city/Assets/Source/Prywatne/Oboz'
STAFF = {
    '56f0f236': ('Postac_56f0f236_T_20261115.zip', 22927022,
                 'f2f736560e6ea0d522c379aac7f9d478a5e30b37a89c8dcaa2719bdd4cb6e720'),
    '1c96d333': ('Postac_1c96d333_T_20261115_v3.zip', 15950142,
                 'd31dea30024b8904dedb076e3c763ed0e9a38eecd8f9bf1ff42fe9d1118c74ff'),
}
IDLE = 'animations/trener/TrainerCamp_Idle_fb2ab37c561a.fbx'
PNG = b'\x89PNG\r\n\x1a\n'


def maps(name, raw, out):
    key = re.sub('[^a-z0-9]', '', Path(name).stem.lower())
    if any(x in key for x in ('thumbnail', 'preview', 'podglad')):
        return
    if 'normal' in key:
        role = 'normal'
    elif any(x in key for x in ('metallicroughness', 'ormmap')) or key.endswith(('orm', 'arm', 'rm')):
        role = 'orm'
    elif any(x in key for x in ('metallicsmoothness', 'metalsmooth')):
        role = 'metallicsmoothness'
    elif 'rough' in key:
        role = 'roughness'
    elif 'metal' in key:
        role = 'metallic'
    elif any(x in key for x in ('basecolor', 'albedo', 'diffuse', 'kolor')) or key.endswith(('color', 'colour')):
        role = 'basecolor'
    else:
        return
    if role not in out or len(raw) > len(out[role]):
        out[role] = raw


def unpack(data, digest):
    if sha256(data).hexdigest() != digest:
        raise ValueError('SHA-256')
    with zipfile.ZipFile(BytesIO(data)) as z:
        entries = [x for x in z.infolist() if not x.filename.startswith('__MACOSX/')]
        if sum(x.file_size for x in entries) > 512 << 20:
            raise ValueError('archive size')
        files = sorted((x for x in entries if x.filename.lower().endswith('.fbx')),
                       key=lambda x: -x.file_size)
        model = next((raw for x in files if b'Geometry' in (raw := z.read(x))
                      and b'mixamorig' in raw and b'Vertices' in raw), None)
        if not model:
            raise ValueError('FBX / Mixamo')
        idle = next((z.read(x) for x in files if re.search(r'(^|[^a-z])idle([^a-z]|$)', Path(x.filename).stem.lower())), None)
        textures = {}
        for x in entries:
            if x.filename.lower().endswith(('.png', '.jpg', '.jpeg')):
                maps(x.filename, z.read(x), textures)
        pos = model.find(PNG)
        while pos >= 0:
            end = model.find(b'IEND\xaeB\x60\x82', pos)
            if end == -1:
                raise ValueError('embedded PNG')
            names = re.findall(rb'[A-Za-z0-9_. -]+\.png', model[max(0, pos-800):pos], re.I)
            if names:
                maps(names[-1].decode(), model[pos:end+8], textures)
            pos = model.find(PNG, end+8)
    from PIL import Image, ImageOps
    files = {'model.fbx': model}
    for role in ('basecolor', 'normal', 'roughness', 'metallic'):
        channel = None
        invert = False
        raw = textures.get(role)
        if not raw and role in ('metallic', 'roughness'):
            raw = textures.get('orm')
            if raw:
                channel = 'G' if role == 'roughness' else 'B'
            else:
                # The owner's v3 guard stores metallic in R and smoothness
                # in A. Recover roughness exactly; do not invent a flat map.
                raw = textures.get('metallicsmoothness')
                channel = 'A' if role == 'roughness' else 'R'
                invert = role == 'roughness'
        if not raw:
            raise ValueError('PBR / '+role)
        with Image.open(BytesIO(raw)) as image:
            image.load()
            if channel and channel not in image.getbands():
                raise ValueError('PBR / '+role+' missing channel '+channel)
            if channel or image.format != 'PNG':
                buf = BytesIO()
                source = image.getchannel(channel) if channel else image
                if invert:
                    source = ImageOps.invert(source)
                source.save(buf, 'PNG')
                raw = buf.getvalue()
            files[role+'.png'] = raw
    return files, idle


def stage(root, key, files, idle):
    folder = 'ochrona_'+key
    output = {Path('characters')/folder/name:raw for name,raw in files.items()}
    if idle:
        output[Path('animations')/folder/'Idle.fbx'] = idle
    elif not (root/IDLE).is_file():
        raise ValueError('Idle')
    for path, data in output.items():
        target = root/path
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(data)
        guid = md5(('camp-security/'+path.as_posix()).encode()).hexdigest()
        Path(str(target)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid+'\n')


def restore(repo):
    api = 'repos/'+repo+'/releases/'
    def get(path):
        return json.loads(subprocess.check_output(['gh','api',api+path]))
    try:
        release = get('443180649')
        if not release['draft'] or release['tag_name'] != 'postacie-globalne-20261112':
            raise ValueError('wrong release')
        items = {x['name']:x for x in release['assets']}
        for page in range(1, 51):
            if all(name in items for name,_,_ in STAFF.values()):
                break
            rows = get(f'443180649/assets?per_page=100&page={page}')
            items.update({x['name']:x for x in rows})
            if len(rows) < 100:
                break
    except (KeyError, ValueError, OSError, subprocess.CalledProcessError) as exc:
        print('::warning::OBOZ_OCHRONA brak zweryfikowanego wydania', type(exc).__name__)
        return
    for key, (name, size, digest) in STAFF.items():
        try:
            item = items[name]
            if item['state'] != 'uploaded' or item['size'] != size:
                raise ValueError('file metadata')
            raw = subprocess.check_output(['gh','api',api+'assets/'+str(item['id']),
                                           '-H','Accept: application/octet-stream'])
            stage(ROOT, key, *unpack(raw, digest))
            print('OBOZ_OCHRONA', key, 'FBX + PBR verified')
        except (KeyError, ValueError, OSError, ImportError, zipfile.BadZipFile, subprocess.CalledProcessError) as exc:
            print('::warning::OBOZ_OCHRONA pominięto', key, type(exc).__name__, str(exc)[:120])
