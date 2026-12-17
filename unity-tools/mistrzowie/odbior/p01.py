"""P-01. Kontrola materiału wykonawcy, dwóch wejść na pomost i prostego wyjścia z portu."""
from pathlib import Path
import hashlib, json, sys, wave
from shapely.geometry import box, Point
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from port_layout import BERTHS, PIERS, hull
a=Path(__file__).resolve().parents[3]/'unity-city/Assets'
p=a/'Braxhorn/P01'
f=p/'BRAXHORN_P01.fbx'
assert hashlib.sha256(f.read_bytes()).hexdigest()=='43e7ceb40f7be2a890d1d965435650752852dd555f30b9a8783351f59a206353'
for n in ['P01_Syrena','P01_Motors','P01_Motors_Patrol']:
 with wave.open(str(p/(n+'.wav'))) as w:
  assert w.getnchannels()==1 and w.getnframes()>=w.getframerate()
  print(n,round(w.getnframes()/w.getframerate(),3),'s',w.getframerate(),'Hz')
docks={t['id']:box(t['x'],t['z'],t['x']+t['w'],t['z']+t['d']) for t in PIERS}
dock=docks['MOTOR_E_FINGER_6']
x,z,r,t=dock.bounds
assert (r-x,round(t-z,3))==(9.,1.2)
cx,cz=x+6.10,z-2.10
access=Point(cx-.975,z+.59)
assert dock.contains(access.buffer(.45))
assert docks['MOTOR_MAIN_PONTOON'].touches(dock)
obs={**docks,**{s['id']:hull(s) for s in BERTHS}}
for dx in [1.92,7.7]:
 obs[str(dx)]=Point(x+dx,z-.137).buffer(.109)
def obrys(offset):
 return box(cx+offset-5.259,cz-1.4255,cx+offset+4.526,cz+1.4255)
# Ciągły obrys, od rufy do dziobu w czasie wyjścia o 36 metrów na wschód.
pas=obrys(0).union(obrys(36)).convex_hull
clearance=min((pas.distance(o),key) for key,o in obs.items())
assert clearance[0]>.42,clearance
assert abs(obrys(0).distance(dock)-.6745)<.001
assert .149<.495<.846 and -1.338<-.973<-.684
assert len([s for s in BERTHS if s['kind']=='yacht' and not s['model']])==4
src=(a/'Editor/Mistrzowie/BraxChampionsP01.cs').read_text()
for token in ('d.x+6.10f','d.z-2.10f','d.z-.137f','P01Assembler.Build(true,true)','vessel.patrolP01=rig','POLICJA WODNA'):
 assert token in src,token
print('P-01',cx,cz,'m, do krawędzi pomostu 0.6745 m; minimalny odstęp na wyjściu',clearance,'m; wolne miejsca jachtów 4')
