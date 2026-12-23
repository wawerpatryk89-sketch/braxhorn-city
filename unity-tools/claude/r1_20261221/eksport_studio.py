"""Oryginalne zmiany lokalne z R1_Studio i linie kas z R1_sklepy.

blender -b -Y --factory-startup -P eksport_studio.py -- WYNIK ZRODLA
ZRODLA to katalog z odtworzonymi oryginałami. Nie wczytujemy całego miasta.
"""
import sys
from pathlib import Path
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from eksport import export

folder = Path(sys.argv[sys.argv.index('--')+2]).resolve()


def odczyt(nazwa, wybierz):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(str(folder/nazwa), link=True) as (src, dest):
        dest.collections = [x for x in src.collections if wybierz(x)]
    for c in dest.collections:
        if not c or c.is_missing:
            raise ValueError(nazwa)
        bpy.context.scene.collection.children.link(c)
    bpy.context.view_layer.update()
    return dest.collections


def zapisz(nazwa, lista, do_zamiany, n, lampy):
    obiekty = [o for o in lista if not o.hide_render]
    if (sum(o.type=='MESH' for o in obiekty), sum(o.type=='LIGHT' for o in obiekty)) != (n, lampy):
        raise ValueError('Inna wersja źródła '+nazwa)
    if sorted(x.get('Grupa BYD2') for x in obiekty if x.get('Grupa BYD2')) != sorted(do_zamiany):
        raise ValueError('Niezgodny zakres wymiany '+nazwa)
    export(nazwa, obiekty, do_zamiany, studio=True)


zmiany, = odczyt('R1_Studio.blend', lambda x: x.startswith('11  /  Zmiany'))
sr, bd, st = [next(c for c in zmiany.children if c.name.startswith(k+'  /')) for k in ('SR','BD','ST')]
pasaz = next(c for c in bd.children if c.name.startswith('PW5'))
lokale = set(pasaz.all_objects)
zapisz('zaulek', sr.all_objects, ['k242','pierzeja_z1'], 91, 2)
zapisz('jurasza', [o for o in bd.all_objects if o not in lokale], ['o97'], 617, 13)
zapisz('pasaz', lokale, [], 1646, 20)
zapisz('start', st.all_objects, ['stadion_tasma'], 124, 0)
kasy = odczyt('R1_sklepy.blend', lambda x: x in ('Kasa 01','Kasa 02','Kasa 03','R1  /  Linie kas i wykończenie','R1  /  Oświetlenie wnętrza'))
zapisz('kasy', {o for col in kasy for o in col.all_objects}, [], 932, 28)
