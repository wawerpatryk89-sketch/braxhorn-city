"""Co stoi na środku ścieżki albo w innym przedmiocie: lampy, tablice, słupy."""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
from bibl import *
import bibl
sc=otworz(BAZA+'oboz.blend','PRZEGLĄD')
def na(x,y): return na_sciezce(x,y)
grupy={}
for o in bpy.data.objects:
    p=o.get('unity_sciezka','')
    if o.type!='MESH' or not p: continue
    P=[o.matrix_world@Vector(c) for c in o.bound_box]; mn=Vector([min(v[i] for v in P) for i in range(3)]); mx=Vector([max(v[i] for v in P) for i in range(3)]); d=mx-mn; c=(mn+mx)/2
    if mn.z<ziemia(c.x,c.y)+.5 and d.z>.9 and max(d.x,d.y)<4.5 and 'tripo' not in p: grupy[(round(c.x,2),round(c.y,2))]=(d,p,mn)
zle=[]
for (x,y),(d,p,mn) in sorted(grupy.items()):
    k=[(x+dx*max(.05,d.x*.4),y+dy*max(.05,d.y*.4)) for dx in (-1,0,1) for dy in (-1,0,1)]; n=sum(na(*q) for q in k)
    if n>=3: zle.append(((x,y),n,[round(v,2) for v in d],p.split('/',1)[1][:95]))
print('NA SCIEZCE',len(zle),'z',len(grupy))
for z in zle: print(z)
