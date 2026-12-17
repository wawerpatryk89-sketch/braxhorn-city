"""Świeży teren MM i położenie biura Wawer z paczki właściciela."""
import json
from pathlib import Path

from shapely.geometry import box, Point

from boks1 import read, area_by_role

assets = Path(__file__).resolve().parents[3] / 'unity-city/Assets'
data = read(assets / 'Source/Mistrzowie/Foundation.json')
layers = area_by_role(data, box(791, -124, 812, -88))
# Obrys obu rzeczywistych płyt, po obrocie o 180°, przed przeskalowaniem miasta.
base = box(795.385, -117.261, 807.615, -91.011).union(box(795.16, -120, 807.84, -117.086))
entrance = box(800.35, -122.8, 802.65, -120)
assert layers['plot_base'].symmetric_difference(base).area < .01
assert layers['grass'].intersection(base).area < .01
assert layers['prom_paving'].buffer(.0002).covers(entrance)
assert base.intersection(entrance).length >= 2.299
lot = box(794.9, -120, 808.1, -90.45).union(entrance)
def clearance(items):
    return min(Point(p['x'], p['z']).distance(lot) for p in items)

flora = json.loads((assets / 'Braxhorn/Flora32/Promenada.json').read_text())['plants']
assert clearance(flora) > 2.25 and clearance(data['plants']) > 3.5
assert clearance(data['furniture']) > .65
assert clearance(data['promenade']) > 2.4
source = (assets / 'Editor/Mistrzowie/BraxPromenadaMontaz.cs').read_text()
assert 'new Vector3(801.5f,.185f,-104.136f)' in source
model = 'Assets/WawerSalon/WAWER_Salon_Premium.glb'
manifest = assets.parent / 'Prywatne/braxhorn-mistrzowie-wawer-biuro-1712/manifest.json'
assert model in source and model in json.loads(manifest.read_text())['files']
assert (assets.parent / (model+'.meta')).is_file()
print(f"Wawer • podest {base.area:.3f} m², dostęp 2,30 m, odległość od roślin {clearance(flora+data['plants']):.2f} m, wyposażenia promenady {clearance(data['furniture']):.2f} m")
