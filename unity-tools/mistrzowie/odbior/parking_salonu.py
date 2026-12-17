"""Salon, test geometryczny SAT. Zasady pomiaru identyczne jak BOKS1."""
import math,numpy as np
import re,sys
from pathlib import Path as P
s=(P(__file__).resolve().parents[3]/'unity-city/Assets/Editor/Mistrzowie/BraxChampionsSalonAuto.cs').read_text()
def val(k):return float(re.search(r'\b'+k+r' = ([.0-9]+)f',s)[1])
W=val("EastBaysX1")-val("HedgeX1");depth=val("BayD")
D=val("Z1")-val("Z0")
pitch=val('BayW')
CURB=0.
ENTRY=W/2;HALF=W/2-depth
sys.path.insert(0,str(P(__file__).resolve().parents[1]))
import layout
assert abs(val("AisleX0")-val('HedgeX1')-depth)<.001 and abs(val("AisleX1")-val("AisleX0")-2*HALF)<.001
assert np.allclose(layout.SALON_DRIVE_STRIPS[0],(val('AisleX0'),val('Z1'),HALF*2,val('RoadZEdge')-val('Z1')))
L,WIDTH=4.61,1.95003
assert pitch-val('linia')>=1.5*WIDTH
from manewr import sprawdz
X=depth/2
sign=(1036.5-1016,313-309.6,1.55)
nL=int((D-6-1.5)//pitch)
nP=int((val('Z1')-6-val('EastBaysZ0')-.5)//pitch)
assert nL==16 and nP==9 and nL>=len(re.findall("new Auto { plik",s))+1
PARK={**{f'L{k+1}':(X,D-1.5-pitch*(k+.5),1) for k in range(nL)},
      **{f'P{k+1}':(W-X,val('Z1')-val('EastBaysZ0')-.5-pitch*(k+.5),-1) for k in range(nP)}}
sprawdz(PARK,W,D,depth,sign)
