"""Wymiary z generatora Unity i planu miasta. Wszystkie pozostałe pola zajęte."""
import re
import sys
from pathlib import Path
from manewr import sprawdz
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import layout as L

src = (Path(__file__).resolve().parents[3] / 'unity-city/Assets/Editor/Mistrzowie/BraxChampionsHale.cs').read_text()
def metry(n):
    return float(re.search(r'\b'+n+r' = ([\d.]+)f',src)[1])/L.K

pitch = metry("ParkingMiejsce")
assert pitch-.10/L.K >= 1.5*1.95003
depth = metry("ParkingGleb")
for tag,site,expected,approach in [('A2',L.ARENA2_PARKING,34, L.ARENA2_DROGA[3]),('BOKS2',L.BOKS2_PARKING,18,0.)]:
    W,D = site[2:]
    assert abs(W-2*depth-metry('ParkingJezdnia')) < 1e-5
    n = int((D-2/L.K)//pitch)
    stalls = {(side,k):(x,D-1/L.K-pitch*(k+.5),side)
              for k in range(n) for side,x in [(1,depth/2),(-1,W-depth/2)]}
    assert len(stalls)==expected
    sign = (W-depth+.6/L.K, .8/L.K-approach, .05/L.K)
    print(tag,'szerokość bez linii',round(pitch-.1/L.K,4))
    sprawdz(stalls,W,D,depth,sign,.12/L.K,approach+7.)
