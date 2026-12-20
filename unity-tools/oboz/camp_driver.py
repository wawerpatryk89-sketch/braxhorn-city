"""Kierowca autokaru obozu (właściciel 19.12.2026: „kierowcę trzeba dać”, wybór: nr 2 — szara koszula,
„na koszuli kierowca Braxhorn napis”). Microsoft Rocketbox Male_Adult_14 (licencja MIT) z tego samego
przypiętego commitu co kucharka i ludzie osiedla, plus cztery klipy tego samego szkieletu Bip01:
postój, chód, siedzenie na krześle (za kierownicą), rozmowa przez telefon. Model z mimiką (_facial).

Na teksturę koszuli nakładany jest nadruk BRAXHORN (unity-tools/oboz/kierowca/nadruk_braxhorn_m012.png,
wygenerowany przez nadruk.py z byka właściciela i sprawdzony renderem w Blenderze: byk i napis na lewej
piersi, duży napis i byk na plecach). Każdy plik źródłowy ma przypiętą sumę SHA-256."""
from hashlib import sha256
from io import BytesIO
from pathlib import Path
import subprocess, time
from urllib.request import urlopen

BASE = 'https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/0943055db6ec570bcef9f2c8b41c9e5467c808f9/'
ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / 'unity-city' / 'Assets'
NADRUK = Path(__file__).resolve().parent / 'kierowca' / 'nadruk_braxhorn_m012.png'
NADRUK_SHA = 'ca1dbeb143f7a8b2c01c28aeb2a0042d5ee0ccaaf45183ff1ed0f6cba1b9b607'
AV = 'Assets/Avatars/Adults/Male_Adult_14/'
FILES = {
    'LICENSE.md': '17474e386e0b9e1a700cc3d06b2b0882a2c376d9c6b49c7f8274409b8f8d2352',
    # Wersja z mimiką (176 kształtów twarzy: mrugnięcia, szczęka, wizemy ust) — ten sam szkielet i UV.
    AV + 'Export/Male_Adult_14_facial.fbx': 'b6db6c4e264dcdb8735a91158c1d5f9f182d4a2f6a77f904a59e98c6af9d33bc',
    AV + 'Textures/m012_body_color.tga': '04b656f0f0119ca6b5a4aa00fdccc19918fd18976a446f2f192753a4e73f0147',
    AV + 'Textures/m012_body_normal.tga': '4d65bd9f3bfeaaf381a6cb7eeb4ed4afdf0b7c96cefda55a26334cf5114cb784',
    AV + 'Textures/m012_head_color.tga': '520e067d7c117af8471f32e6e66dd80b0e87717c1218f0a3759dfd6db504a729',
    AV + 'Textures/m012_head_normal.tga': '0b6a9318003c5485de34c0de36bf3ddf1a19bb06a431f6146d9f95534d3dc820',
    'Assets/Animations/all_animations_max_motextr_static/m_idle_neutral_01.max.fbx':
        '818cc185af21390575f7fbfdeb3012ba2ce5969fbcb220ea725a2617b339a6e2',
    'Assets/Animations/all_animations_max_motextr_xy/m_walk_neutral_01.max.fbx':
        'e6805ae6b6b49fe10f06c1b17b14ddde90d09b9fea689ac34793df252f44dcd0',
    'Assets/Animations/all_animations_max_motextr_static/m_sit_chair_idle_neutral_02.max.fbx':
        '9f611a6a71f7c17d60be01ff656a2848d57e80216b3e15119c0f0e0454bc2311',
    'Assets/Animations/all_animations_max_motextr_static/m_cell_phone_talk_01.max.fbx':
        '9501002826cec966b7e3abfb9e1dfb5a9c528760343b0d6509a3ce4e0f85a2d7',
}


def read(rel):
    for retry in range(3):
        try:
            with urlopen(BASE + rel, timeout=90) as r:
                return r.read(32 * 1024 * 1024)
        except OSError:
            if retry == 2:
                raise
            time.sleep(1 + retry)


def png(data, nadruk=None):
    try:
        from PIL import Image
    except ImportError:
        Image = None
    if Image:
        image = Image.open(BytesIO(data))
        if nadruk is not None:
            over = Image.open(nadruk).convert('RGBA')
            if over.size != image.size:
                raise ValueError('Nadruk ma inny rozmiar niż tekstura koszuli')
            image = image.convert('RGBA'); image.alpha_composite(over); image = image.convert('RGB')
        out = BytesIO(); image.save(out, 'PNG'); return out.getvalue()
    data = subprocess.check_output(['convert', 'tga:-', 'png:-'], input=data)
    if nadruk is not None:
        data = subprocess.check_output(['convert', 'png:-', str(nadruk), '-composite', 'png:-'], input=data)
    return data


def restore(assets=ASSETS):
    if sha256(NADRUK.read_bytes()).hexdigest() != NADRUK_SHA:
        raise ValueError('Kierowca: nadruk BRAXHORN nie zgadza się z przypiętą sumą')
    dest = assets / 'Source/Rocketbox'
    avatar = dest / 'Avatars/Male_Adult_14'
    for key, expected in FILES.items():
        data = read(key)
        if sha256(data).hexdigest() != expected:
            raise ValueError('Kierowca: plik źródłowy nie zgadza się: ' + key)
        name = Path(key).name
        if key == 'LICENSE.md':
            credits = assets / 'Claude/Resources/braxhorn_autorzy.txt'
            credits.parent.mkdir(parents=True, exist_ok=True)
            old = credits.read_text(encoding='utf8') if credits.exists() else 'BRAXHORN CITY — AUTORZY\n'
            if 'Microsoft Rocketbox — Male_Adult_14' not in old:
                credits.write_text(old.rstrip() + '\n\nMicrosoft Rocketbox — Male_Adult_14 (kierowca obozu)\n' + data.decode().rstrip() + '\n', encoding='utf8')
            continue
        if name.endswith('.tga'):
            target = avatar / 'Textures' / (Path(name).stem + '.png')
            data = png(data, NADRUK if name == 'm012_body_color.tga' else None)
        elif '/Animations/' in key:
            target = dest / 'Animations' / name.replace('.max.fbx', '.fbx')
        else:
            target = avatar / name
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(data)
        meta = Path(str(target) + '.meta')
        if not meta.exists():
            guid = sha256(('camp/driver/' + key).encode()).hexdigest()[:32]
            meta.write_text('fileFormatVersion: 2\nguid: ' + guid + '\n')
    print('CAMP_DRIVER verified=' + str(len(FILES)) + ' nadruk=BRAXHORN klipy=4')


if __name__ == '__main__':
    restore()
