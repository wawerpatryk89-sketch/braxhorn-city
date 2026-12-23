"""Uruchom z katalogu głównego repozytorium po zastosowaniu poprawki."""
import sys, json
from pathlib import Path
import numpy as np

tools = Path("unity-tools/claude")
sys.path.insert(0, str(tools / "osiedle_bdg"))
from kit import Siatka
import golden_dragon as G
import sklodowskiej_16_24 as B

def sala():
    s = Siatka()
    modele, lampy = G.zbuduj(s)
    obiekty = {}
    for (gr, mat), item in s.dane().items():
        a = np.array(item["v"])[np.unique(item["i"])]
        sw = (a[:, (0,2)] - B.O2) @ np.stack([B.T2, B.M2]).T
        obiekty[gr,mat] = sw
    podloga = obiekty["gd_aneks", "gd_podloga"]
    left, right, front, back = G.ANEKS_WN
    wand = np.concatenate([v for (gr,_),v in obiekty.items() if gr=="gd_aneks"])
    print("Aneks", np.round(wand[:,0].min(), 3), np.round(wand[:,0].max(), 3), "drzwi", B.DRZWI16)
    assert wand[:,0].max() < B.DRZWI16[0], "Aneks wchodzi w światło wejścia"
    np.testing.assert_allclose([podloga[:,0].min(),podloga[:,0].max(),podloga[:,1].min()], [left,right,front], atol=.001)
    worki = [B.SW(row[2:4]) for row in modele if row[1]=="worek_wiszacy_czarno_zloty" and B.SW(row[2:4])[1]<0]
    assert len(worki)==3 and all(left<x<right and front<w<back for x,w in worki)
    ring = np.concatenate([v for (_,m),v in obiekty.items() if m=="gd_ring_mata"])
    np.testing.assert_allclose(np.ptp(ring,axis=0),[6,6],atol=.001)
    print("OK, 3 worki w aneksie, wejście poza ścianą, podest 6 × 6 m")

def figury():
    p = json.loads((tools/"rynek_bdg/gen/rynek_punkty.json").read_text())
    m = [r for r in p["modele"] if r[0]=="bydgoszcz_rynek_figury"]
    xy = {r[1]: tuple(r[2:4]) for r in m}
    assert xy["pomnik_walki"] == (-210.1,-227.02)
    assert xy["studzienka"] == (-159.74,-303.85)
    print("OK, obydwie oryginalne lokalizacje figur")

if __name__=="__main__":
    sala()
    figury()
