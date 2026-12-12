"""Obóz: install only the owner's equipped BX 10006 from the private estate pack."""
import hashlib
import json
import os
from pathlib import Path
import struct
import subprocess
import sys
import tempfile
from zipfile import ZipFile

DESTINATION = Path('unity-city/Assets/Source/Prywatne/Oboz/environment/vehicles')
FILE = 'Braxhorn_Autobus_BX10006.glb'
ARCHIVE = 'Osiedle_14_pojazdow_z_tablicami.zip'
ZIP_SHA = '70c78d9bfffd4f2617be29504993edb9dd7b83a5b8570f1e2fa264392f4aae65'
GLB_SHA = '38251fe47700bed6bcd0aeafb206e53a45930d60a9428f72353a4d463ae4e544'


def digest(path):
    with path.open('rb') as stream:
        h = hashlib.sha256()
        for block in iter(lambda: stream.read(1024*1024), b''):
            h.update(block)
        return h.hexdigest()


def check_glb(raw):
    magic, version, total, size, kind = struct.unpack_from('<4sIIII', raw)
    if (magic, version, total, kind) != (b'glTF', 2, len(raw), 0x4e4f534a):
        raise ValueError('Invalid BX 10006 header')
    scene = json.loads(raw[20:20+size])
    if any('uri' in t for t in scene['images'] + scene['buffers']):
        raise ValueError('External bus resource')
    names = {n.get('name', '') for n in scene['nodes']}
    required = {'Driver seat | Driver', 'Cab | console', 'Saloon | grab rails',
                'Door Front A', 'Door Front B', 'Door Centre A', 'Door Centre B',
                'BX 10006 A', 'BX 10006 B', 'Glass | panorama', 'Saloon | floor'}
    if not required.issubset(names) or sum(n.startswith('Seat ') for n in names) != 33:
        raise ValueError('Missing seats, cab, plates or doors')
    if hashlib.sha256(raw).hexdigest() != GLB_SHA:
        raise ValueError('Wrong vehicle revision')


def install(archive, dest=DESTINATION):
    if digest(archive) != ZIP_SHA:
        raise ValueError('Wrong private estate pack')
    with ZipFile(archive) as source:
        member, = [m for m in source.infolist() if m.filename == FILE]
        if member.file_size != 19445724:
            raise ValueError('Wrong vehicle size')
        raw = source.read(member)
    check_glb(raw)
    dest.mkdir(parents=True, exist_ok=True)
    target = dest / FILE
    with tempfile.NamedTemporaryFile(dir=dest, delete=False) as out:
        out.write(raw)
    pending = Path(out.name)
    try:
        pending.replace(target)
    finally:
        pending.unlink(missing_ok=True)
    report = dict(archive=ARCHIVE, sourceSha256=ZIP_SHA, parkedOnly=True,
                  passengerSeats=33, files=[dict(path=FILE, bytes=len(raw), sha256=GLB_SHA)])
    (dest/'bus-source-receipt.json').write_text(json.dumps(report, indent=2)+'\n')


def fetch(folder):
    api = 'repos/' + os.environ['GITHUB_REPOSITORY'] + '/releases/'
    release = json.loads(subprocess.check_output(['gh','api',api+'443180649']))
    if not release['draft'] or release['tag_name'] != 'postacie-globalne-20261112':
        raise ValueError('Wrong vehicle repository')
    items = release['assets']
    if not any(x['name'] == ARCHIVE for x in items):
        for page in range(1, 51):
            rows = json.loads(subprocess.check_output(
                ['gh','api',api+f'443180649/assets?per_page=100&page={page}']))
            items.extend(rows)
            if len(rows) < 100 or any(x['name'] == ARCHIVE for x in rows):
                break
    item, = [x for x in items if x['name'] == ARCHIVE and x['state']=='uploaded'
             and x['size']==172925098]
    path = folder / ARCHIVE
    with path.open('wb') as out:
        subprocess.run(['gh','api',api+'assets/'+str(item['id']),
                        '-H','Accept: application/octet-stream'], stdout=out, check=True)
    return path


if __name__ == '__main__':
    if len(sys.argv) == 2:
        install(Path(sys.argv[1]))
    elif (DESTINATION/FILE).is_file() and digest(DESTINATION/FILE) == GLB_SHA:
        check_glb((DESTINATION/FILE).read_bytes())
    else:
        with tempfile.TemporaryDirectory(prefix='camp-bx10006-') as tmp:
            install(fetch(Path(tmp)))
    print('CAMP_SHARED_BUS BX10006 verified=true passenger_seats=33 parked_only=true')
