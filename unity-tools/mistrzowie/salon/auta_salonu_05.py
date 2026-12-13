"""Przygotowanie 5 oryginalnych paczek Unity6. Argument to folder z ZIP-ami właściciela."""
import hashlib
import io
import json
import sys
import tempfile
import zipfile
from pathlib import Path

from PIL import Image, ImageOps
import przygotuj_auta_salonu as pak

AUTA = {'B69': 'b69_bx10022', 'V77': 'v77_bx10023', 'K88': 'k88_bx10024',
        'S62': 's62_bx10025', 'GT_V5': 'gt_bx10026'}


def zestaw(src, d):
    tekstury = d / '_tekstury'
    tekstury.mkdir(parents=True, exist_ok=True)
    pochodzenie = {}
    for kod, model in AUTA.items():
        auto = kod.split('_')[0]
        plik = src / ('Braxhorn_' + kod + '_Unity6.zip')
        indeks = []
        pochodzenie[plik.name] = pak.sha256(plik)
        with zipfile.ZipFile(plik) as z:
            folder = 'Assets/Braxhorn' + auto + '/'
            for ext in ['.bytes', 'Motion.bytes'] if auto in ('K88', 'V77') else ['.bytes']:
                (d / (model + ext)).write_bytes(z.read(folder + 'Editor/' + auto + ext))
            for sc in sorted(z.namelist()):
                if not sc.startswith(folder + 'Textures/') or not sc.endswith('.png'):
                    continue
                dane = z.read(sc)
                key = Path(sc).stem
                linear = key.endswith(('_Mask', '_Normal'))
                with Image.open(io.BytesIO(dane)) as im:
                    w, h = im.size
                    if key.endswith('_Mask'):
                        # Unity Standard metallic/smoothness R,A -> city AO,roughness,metallic R,G,B
                        if 'A' not in im.getbands():
                            raise ValueError(sc)
                        out = io.BytesIO()
                        Image.merge('RGB', (Image.new('L', im.size, 255), ImageOps.invert(im.getchannel('A')),
                                            im.getchannel('R'))).save(out, format='PNG')
                        dane = out.getvalue()
                sha = hashlib.sha256(dane).hexdigest()
                nazwa = sha[:24] + ('__lin' if linear else '') + '.png'
                (tekstury / nazwa).write_bytes(dane)
                indeks.append(dict(key=key, file=nazwa, linear=linear, sha256=sha, width=w, height=h))
        if not indeks:
            raise ValueError(plik)
        (d / (model + '.json')).write_text(json.dumps(dict(maps=indeks), indent=1) + '\n')
        print(model, len(indeks), flush=True)
    return pochodzenie


if __name__ == '__main__':
    pak.PACK = 'braxhorn-sklep-salon-auta-05'
    pak.TARGET = 'pojazdy_salon_05'
    pak.ORYGINALY = None
    pak.ZRODLO = 'BRAXHORN Unity 6 właściciela. B69, V77, K88, S62, GT V5. Trzy oryginalne LOD, ruch V77 i K88.'
    with tempfile.TemporaryDirectory() as tmp:
        folder = Path(tmp) / pak.TARGET
        dane = zestaw(Path(sys.argv[1]), folder)
        pak.ZRODLO_TXT = pak.ZRODLO + '\n' + json.dumps(dane, indent=2) + '\n'
        pak.spakuj(folder)
