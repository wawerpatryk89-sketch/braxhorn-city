import json,struct,math,sys
A='/mnt/user-data/uploads/BRAXHORN/paczki/miasto-r1/Assets/R1/rozstawienie_wzorow.json'
B='/mnt/user-data/uploads/BRAXHORN/paczki/miasto-r1-realizm/Assets/R1/rozstawienie_trawy.json'
P='/mnt/user-data/uploads/BRAXHORN/paczki/miasto-r1-realizm/Assets/R1/plan_ustawki.json'
Q='/mnt/user-data/uploads/BRAXHORN/paczki/miasto-r1-realizm/Assets/R1/plan_probka.json'
a=json.load(open(A))['wzory']; b=json.load(open(B))['wzory']; us=json.load(open(P))['usunac_z_rozstawienia']['lista']; li=json.load(open(Q))['lipy']['lista']
wyrz={(u['wzor'],u['numer']) for u in us}
rod={}
def dodaj(plik,l,pomin=()):
    n=plik.split('/')[-1][:-4]; ro=plik.split('/')[0]
    k=(ro,n); rod.setdefault(k,(plik,[]))[1].extend(l)
RO=('drzewo_miejskie','Conifer','las_','liscie')
for k,v in a.items():
    n=v['plik'].split('/')[-1][:-4]
    if not n.startswith(RO): continue
    l=[q for i,q in enumerate(v['lista']) if (n,i) not in wyrz]
    if n.startswith(('drzewo','Conifer')): l=[q for q in l if not any(math.hypot(q[0]-t['pozycja'][0],q[2]-t['pozycja'][2])<1 for t in li)]
    dodaj(v['plik'],l)
for k,v in b.items(): dodaj(v['plik'],v['lista'])
for t in li: dodaj('Bartodzieje/_wzory/%s/%s.glb'%(t['wzor'],t['wzor']),[[*t['pozycja'],0,math.sin(math.radians(t['obrot_y'])/2),0,math.cos(math.radians(t['obrot_y'])/2),t['skala']]])
o=bytearray(struct.pack('<i',len(rod)))
for (ro,n),(plik,l) in rod.items():
    s=plik.encode(); o+=struct.pack('<i',len(s))+s+struct.pack('<i',len(l))
    for q in l: o+=struct.pack('<5f',q[0],q[1],q[2],2*math.atan2(q[4],q[6]),q[7] if len(q)>7 else 1)
    print(ro,n,len(l),'skala',round(min(q[7] for q in l),2),round(max(q[7] for q in l),2),'pochylenie',round(max(abs(q[3])+abs(q[5]) for q in l),3))
open('/mnt/user-data/outputs/u/rosliny_r1.bytes','wb').write(o); print(len(o))
import numpy as np
g=np.zeros((65,60),int)
for k,v in b.items():
    for q in v['lista']:
        x=int((q[0]+200)//20); z=int((q[2]+1250)//20)
        if 0<=x<60 and 0<=z<65: g[z,x]+=1
for z in range(59,0,-1): print(''.join(' ' if s==0 else '.' if s<10 else 'o' if s<60 else '#' for s in g[z]))
