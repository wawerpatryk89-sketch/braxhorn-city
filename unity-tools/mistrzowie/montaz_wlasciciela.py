"""Przywróć zatwierdzone modele i audio do dokładnych ścieżek Unity. Błąd zatrzymuje przygotowanie świata."""
from pathlib import Path
import json
import os
import shutil
import tempfile
from install_owner_media import PACKS, open_pack, sha256

PACKAGES = {
    'braxhorn-mistrzowie-aquawidok-20261221': ('Assets/Braxhorn/AquaWidok/',),
    'braxhorn-mistrzowie-wlewyv3-20261221': ('Assets/Braxhorn/WlewyV3/',),
    'braxhorn-mistrzowie-wiezev10-20261221': ('Assets/Braxhorn/WiezeV10/',),
    'braxhorn-mistrzowie-deby-20261221': ('Assets/Braxhorn/DebyMM/',),
    'braxhorn-mistrzowie-patrolp4-20261221': ('Assets/Braxhorn/P4/',),
    'braxhorn-mistrzowie-stacjav5-20261221': ('Assets/Braxhorn/StacjaV5/',),
    'braxhorn-mistrzowie-ekipaplaza-20261221': ('Assets/Braxhorn/EkipaPlaza/',),
    'braxhorn-mistrzowie-falabar-20261221': ('Assets/Braxhorn/BarFala/',),
    'braxhorn-mistrzowie-maksilena-20261221': ('Assets/Braxhorn/ObslugaK01K02/',),
    'braxhorn-mistrzowie-biurawawer-20261221': ('Assets/Braxhorn/BiuraMM127/',),
    'braxhorn-mistrzowie-aquaparkv10-20261221': ('Assets/Braxhorn/AquaparkV10/',),
    'braxhorn-mistrzowie-panoramav2-20261221': ('Assets/Braxhorn/PanoramaV2/',),
    'braxhorn-mistrzowie-promenada12-20261221': ('Assets/Mistrzowie/Promenada12/GLB/',),
    'braxhorn-mistrzowie-x400-z650-20261220': ('Assets/Braxhorn/Komisariat/', 'Assets/Braxhorn/Szpital/'),
    'braxhorn-mistrzowie-h4-z935-20261220': ('Assets/Braxhorn/H4/Model/', 'Assets/Braxhorn/H4/Audio/'),
    'braxhorn-mistrzowie-poklady-v71-20261220': ('Assets/Braxhorn/FlotaV6/MM127/',),
    'braxhorn-mistrzowie-rosliny-32-20261220': ('Assets/Braxhorn/Flora32/Models/', 'Assets/Braxhorn/Flora32/Textures/'),
    'braxhorn-mistrzowie-apartamenty-20261220': ('Assets/Braxhorn/RS_Play/',),
    'braxhorn-mistrzowie-mma-z70-20261220': ('Assets/Mistrzowie/MMA/',),
    'braxhorn-mistrzowie-wawer-obsada-20261220': (
        'Assets/Editor/Mistrzowie/Wawer/Zespol/', 'Assets/Mistrzowie/Wawer/Zespol/'),
    'braxhorn-mistrzowie-wawer-v15-20261220': (
        'Assets/Editor/Mistrzowie/Wawer/Modele/', 'Assets/Editor/Mistrzowie/Apex16/Modele/',
        'Assets/Editor/Mistrzowie/Wymiana/Model/', 'Assets/Editor/Mistrzowie/BarWawer/Model/',
        'Assets/Mistrzowie/BarWawer/', 'Assets/Mistrzowie/Wawer/Resources/Wawer/'),
    'braxhorn-mistrzowie-fauna-20261217': ('Assets/Source/Mistrzowie/Fauna/',),
    'braxhorn-mistrzowie-wawer-biuro-1712': ('Assets/WawerSalon/',),
    'braxhorn-mistrzowie-areny-tv-1712': ('Assets/Source/Mistrzowie/Sedziowie/', 'Assets/Source/Mistrzowie/KameryAren/'),
    'braxhorn-mistrzowie-wawer-t11-1712': ('Assets/Source/Mistrzowie/CasinoT11/Salon/',),
    'braxhorn-mistrzowie-rancho10-1712': ('Assets/Source/Mistrzowie/RodeoByki/', 'Assets/Source/Mistrzowie/WawerFlora/'),
    'braxhorn-mistrzowie-quadpark04-1712': ('Assets/Source/Mistrzowie/QuadPark/', 'Assets/Source/Mistrzowie/Audio/Klad/qp_', 'Assets/Source/Mistrzowie/Audio/Komentator/'),
    'braxhorn-mistrzowie-a2-z935-1712': ('Assets/Source/Mistrzowie/Arena2Flora/', 'Assets/Source/Mistrzowie/Arena2Premium/'),
    'braxhorn-mistrzowie-prestige-1712': ('Assets/Braxhorn/Prestige/',),
    'braxhorn-mistrzowie-isola-v2-1712': ('Assets/Braxhorn/IsolaV2/',),
    'braxhorn-mistrzowie-plaza-v3-1712': ('Assets/Braxhorn/PlazaV3/',),
    'braxhorn-mistrzowie-promenada-1712': ('Assets/Braxhorn/Boxer/', 'Assets/Braxhorn/Pawilon/'),
    'braxhorn-mistrzowie-ratownictwo-1712': ('Assets/Braxhorn/Ratownictwo/',),
    'braxhorn-mistrzowie-beachbar-1712': ('Assets/Braxhorn/BeachBar/',),
    'braxhorn-mistrzowie-yachtclub-1712': ('Assets/Braxhorn/YachtClub/',),
    'braxhorn-mistrzowie-riva-1712': ('Assets/Braxhorn/Riva/',),
    'braxhorn-mistrzowie-montaz-1712': ('Assets/Braxhorn/FlotaV6/', 'Assets/Braxhorn/Boks1/', 'Assets/Braxhorn/WilleNabrzeze/',
                                         'Assets/Braxhorn/Flora32/', 'Assets/Source/Mistrzowie/Polnoc/'),
    'braxhorn-mistrzowie-p01-1712': ('Assets/Braxhorn/P01/',),
}


def restore():
    project = PACKS.parent
    seen = set()
    for pack, folders in PACKAGES.items():
        manifest = json.loads((PACKS / pack / 'manifest.json').read_text(encoding='utf-8'))
        files = manifest['files']
        # Paczka A2 jest wspólna ze starszym eksportem. Do projektu trafia już tylko arena.
        if pack == 'braxhorn-mistrzowie-a2-z935-1712':
            files = {n: h for n, h in files.items() if not n.startswith('Assets/Source/Mistrzowie/Z935/')}
        if not files:
            raise ValueError('Pusta paczka ' + pack)
        for name in files:
            dest = project / name
            if (name in seen or not name.startswith(folders) or '..' in Path(name).parts
                    or not dest.resolve().is_relative_to(project.resolve()) or
                    (name not in ('Assets/Braxhorn/Komisariat/Surfaces.json',
                                  'Assets/Braxhorn/Szpital/Surfaces.json',
                                  'Assets/Mistrzowie/MMA/BRAXHORN.bxmma',
                                  'Assets/Mistrzowie/MMA/Resources/BraxMMA/dialogue.json')
                     and name != 'Assets/Braxhorn/H4/Model/BRAXHORN_H4.bxh4'
                     and name != 'Assets/Braxhorn/P4/BRAXHORN_P4.bxp4'
                     and dest.suffix.lower() not in {'.bytes', '.glb', '.fbx', '.jpg', '.png', '.wav', '.mp3', '.mp4', '.ogg', '.jpeg', '.tga'})):
                raise ValueError('Nieprawidłowa ścieżka ' + name)
            seen.add(name)
            if not Path(str(dest)+'.meta').is_file():
                raise FileNotFoundError('Brak GUID ' + name)
        if all((project / n).is_file() and sha256(project / n) == h for n, h in files.items()):
            print('MM pakiet zgodny', pack, len(files))
            continue
        with tempfile.TemporaryDirectory() as tmp:
            out = open_pack(pack, Path(tmp))
            if out is None:
                raise RuntimeError('Nie udało się przywrócić ' + pack)
            for name, digest in files.items():
                source, dest = out / name, project / name
                if source.is_symlink() or sha256(source) != digest:
                    raise ValueError(name)
                dest.parent.mkdir(parents=True, exist_ok=True)
                temp = dest.with_suffix(dest.suffix + '.tmp')
                shutil.copyfile(source, temp)
                if sha256(temp) != digest:
                    raise IOError(name)
                os.replace(temp, dest)
        print('MM przywrócono', pack, len(files))


    from prestige_animacje import bake
    bake(project / "Assets/Braxhorn/Prestige")
    from wlewy_v3 import prepare
    prepare(project)
    import modele_mm127
    modele_mm127.prepare(project)

if __name__ == '__main__':
    restore()
