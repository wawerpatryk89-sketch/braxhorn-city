"""Mały projekt dla ProbkaKonca: cały kod gry, wieża ratownika i paczki obiektów z twardym sprawdzeniem w etapie gracza.
konca_projekt.py KATALOG. Najpierw sprawdza na miejscu ten sam zabieg na skryptach, który zrobi etap miasta."""
import shutil
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
ROOT = HERE.parents[2]
PACZKI = ['braxhorn-mistrzowie-ratownictwo-1712', 'braxhorn-mistrzowie-fauna-20261217', 'braxhorn-mistrzowie-deby-20261221',
          'braxhorn-mistrzowie-patrolp4-20261221', 'braxhorn-mistrzowie-x400-z650-20261220']
WIEZA = 'Assets/Source/HarborBeach/Models/lifeguard_tower.glb'
POMIN = ('Assets/Braxhorn/Szpital/',)
KOD = {'.cs', '.shader', '.cginc', '.hlsl', '.compute', '.asmdef', '.asmref', '.json', '.rsp'}


def main(projekt):
    import ci_machines as m
    from install_owner_media import open_pack
    unity = ROOT / 'unity-city'
    projekt.mkdir(parents=True)
    for katalog in ('Packages', 'ProjectSettings'):
        shutil.copytree(unity / katalog, projekt / katalog)
    def kopiuj(plik):
        cel = projekt / plik.relative_to(unity)
        cel.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(plik, cel)
        meta = Path(str(plik) + '.meta')
        if meta.is_file():
            shutil.copy2(meta, str(cel) + '.meta')
    ile = 0
    for plik in sorted((unity / 'Assets').rglob('*')):
        if plik.is_file() and plik.suffix.lower() in KOD:
            kopiuj(plik)
            ile += 1
    kopiuj(unity / WIEZA)
    print('kod i opisy', ile)
    for paczka in PACZKI:
        with tempfile.TemporaryDirectory() as tmp:
            out = open_pack(paczka, Path(tmp))
            if out is None:
                raise SystemExit('nie otwarto ' + paczka)
            n = 0
            for plik in sorted(p for p in out.rglob('*') if p.is_file()):
                nazwa = plik.relative_to(out).as_posix()
                if not nazwa.startswith('Assets/') or nazwa.startswith(POMIN):
                    continue
                cel = projekt / nazwa
                cel.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(plik, cel)
                shutil.copy2(str(unity / nazwa) + '.meta', str(cel) + '.meta')
                n += 1
            print('paczka', paczka, n)
    m.edit(projekt, m.FIXES)
    m.edit(projekt, m.COLLECT)
    shutil.copy2(HERE / 'ProbkaKonca.cs', projekt / 'Assets/Editor/ProbkaKonca.cs')


if __name__ == '__main__':
    main(Path(sys.argv[1]).resolve())
