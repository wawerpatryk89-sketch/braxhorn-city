"""One existing estate chef and two same-rig clips at the estate's pinned revision."""
from hashlib import sha256
from io import BytesIO
from pathlib import Path
import time
from urllib.request import urlopen

BASE = 'https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/0943055db6ec570bcef9f2c8b41c9e5467c808f9/'
ASSETS = Path('unity-city/Assets')
FILES = {
    'LICENSE.md':
        '17474e386e0b9e1a700cc3d06b2b0882a2c376d9c6b49c7f8274409b8f8d2352',
    'Assets/Animations/all_animations_max_motextr_static/f_idle_neutral_01.max.fbx':
        'fd68b33ea9e290dc734ca8c3a71ef5842bb2dfe719853ff84f6336d06d39fdcb',
    'Assets/Animations/all_animations_max_motextr_xy/f_walk_neutral_01.max.fbx':
        '20238709c689d46f5864aebaa58918cc1233cb9045b24aa4d58cf2752786a73b',
    'Assets/Avatars/Professions/Chef_Female_01/Export/Chef_Female_01.fbx':
        'b21b7d289e1eac379b3fd62aa06603013d8460f625874a276d0a548be533ece7',
    'Assets/Avatars/Professions/Chef_Female_01/Textures/f110_body_color.tga':
        '1569cfef7176687409b8fe037110a18a760bdc093b355bd577adc71e7cecd0ab',
    'Assets/Avatars/Professions/Chef_Female_01/Textures/f110_body_normal.tga':
        'f2a3f0b7e1616b4ca6e14c03011d19899dc20a75ecdc51f3695070ed490b0bca',
    'Assets/Avatars/Professions/Chef_Female_01/Textures/f110_head_color_a.tga':
        '92030fb20c5e64469883a41bfcf249a221af48d0e35c1dcc68655a932b478e17',
    'Assets/Avatars/Professions/Chef_Female_01/Textures/f110_head_normal_a.tga':
        '6d32fca8c908c5bad7d6be7ff0b5ec5da043243ed3fc0b29247533d6597f764a',
}

def read(rel, local):
    if local:
        return (local/rel).read_bytes()
    for retry in range(3):
        try:
            with urlopen(BASE+rel, timeout=70) as r:
                return r.read(16*1024*1024)
        except OSError:
            if retry==2:
                raise
            time.sleep(1+retry)


def restore(local=None, assets=ASSETS):
    try:
        from PIL import Image
    except ImportError:
        Image = None
    dest = assets/'Source/Rocketbox'
    avatar = dest/'Avatars/Chef_Female_01'
    for key, expected in FILES.items():
        data = read(key, local)
        if sha256(data).hexdigest() != expected:
            raise ValueError('Chef file mismatch: '+key)
        name = Path(key).name
        if key=='LICENSE.md':
            credits=assets/'Claude/Resources/braxhorn_autorzy.txt'
            credits.parent.mkdir(parents=True, exist_ok=True)
            old=credits.read_text(encoding='utf8') if credits.exists() else 'BRAXHORN CITY — AUTORZY\nTekstury obozu: Poly Haven, ambientCG — CC0.\n'
            if 'Microsoft Rocketbox — Chef_Female_01' not in old:
                credits.write_text(old.rstrip()+'\n\nMicrosoft Rocketbox — Chef_Female_01\n'+data.decode().rstrip()+'\n',encoding='utf8')
            continue
        if name.endswith('.tga'):
            target = avatar/'Textures'/(Path(name).stem+'.png')
            if Image:
                image = Image.open(BytesIO(data))
                out = BytesIO()
                # Preserve the pinned source's dimensions and pixel values.
                # Texture import is separate from irreversible offline resizing.
                image.save(out,'PNG')
                data = out.getvalue()
            else:
                import subprocess
                data = subprocess.check_output(['convert','tga:-','png:-'],input=data)
        elif '/Animations/' in key:
            target = dest/'Animations'/name.replace('.max.fbx','.fbx')
        else:
            target = avatar/name
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(data)
        meta=Path(str(target)+'.meta')
        if not meta.exists():
            guid=sha256(('camp/chef/'+key).encode()).hexdigest()[:32]
            meta.write_text('fileFormatVersion: 2\nguid: '+guid+'\n')
    print('CAMP_CHEF verified=8 walk=1 idle=1')
