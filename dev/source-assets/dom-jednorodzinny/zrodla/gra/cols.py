"""Bryły kolizji mebli, posadzek, ogrodzenia i szyb z rzeczywistych obrysów obiektów."""
import bpy,re,json,numpy as np
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath='/home/claude/dom/out/Dom.blend'); sc=bpy.context.scene; base=lambda n:re.sub(r'\.\d+$','',n)
def bb(objs):
    p=np.array([o.matrix_world@Vector(c) for o in objs for c in o.bound_box]); return p.min(0),p.max(0)
B=[];GL=[]; add=lambda n,lo,hi:B.append([n,[float(x) for x in lo],[float(x) for x in hi]])
C={c.name:list(c.all_objects) for c in sc.collection.children}
for o in C['01_Bryla']:
    n=base(o.name); lo,hi=bb([o])
    if n.startswith('Podloga_'): lo[2]-=.10; add('Podloga',lo,hi)
    elif n.startswith(('Strop','Sufit')): add(n,lo,hi)
for n,lo,hi in (('Grunt',(-13,-12.5,-.63),(17,17.5,-.33)),('Podjazd',(-11.16,-12.5,-.6),(.26,5.0,-.30)),('Podest_wejscia',(-2.58,.42,-.5),(0,5.6,-.16)),('Stopien_wejscia',(-2.4,4.55,-.4),(0,5.66,-.03)),('Opaska_front',(.1,-2.25,-.6),(9,.75,-.30)),('Opaska_tyl',(-10.72,12.5,-.6),(4.5,14.72,-.30)),('Opaska_lewa',(-10.72,5,-.6),(-10,14.72,-.30)),('Taras',(7.35,.75,-.6),(14.55,9.55,-.03)),('Taras_ogrod',(4.45,12.0,-.6),(12.85,15.45,-.03)),('Spocznik',(-2.4,11.13,1.46),(-.34,12.1,1.70)),('Slup_1',(9.45,1.8,-.06),(9.85,2.2,2.97)),('Slup_2',(13.4,1.8,-.06),(13.8,2.2,2.97)),('Komin',(4.6,9.6,8.2),(5.25,10.5,10.8)),
 ('Ogrodzenie_front_L',(-13,-12.55,-.3),(-9.25,-12.45,1.25)),('Ogrodzenie_front_P',(.35,-12.55,-.3),(17,-12.45,1.25)),('Slup_murowany',(-3.4,-12.7,-.3),(-1.35,-12.3,1.38)),('Ogrodzenie_lewe',(-13.05,-12.5,-.3),(-12.95,17.5,1.35)),('Ogrodzenie_prawe',(16.95,-12.5,-.3),(17.05,17.5,1.35)),('Ogrodzenie_tyl',(-13,17.45,-.3),(17,17.55,1.35)),('Zywoplot_L',(-12.9,-12.1,-.33),(-12.15,17.4,1.5)),('Zywoplot_P',(16.15,-12.1,-.33),(16.9,17.4,1.5)),('Zywoplot_tyl',(-12.1,16.65,-.33),(16.1,17.4,1.5)),('Drzewo_1',(13.18,-5.72,-.33),(13.42,-5.48,1.8)),('Drzewo_2',(-11.42,15.18,-.33),(-11.18,15.42,1.6)),
 ('Balustrada_pietro',(-1.42,8.63,3.4),(-.32,8.69,4.4)),('Balustrada_schody',(-1.42,8.7,0),(-1.32,11.13,2.6)),('Stopien_garaz',(-3.5,6.5,-.28),(-2.82,7.6,-.14)),('Naroznik_kanapa',(8.25,8.8,0),(9.25,11.9,.62)),('Naroznik_szezlong',(7.5,10.85,0),(8.3,11.9,.5))): add(n,np.array(lo,float),np.array(hi,float))
for o in C['03_Okna_drzwi']:
    if base(o.name) in ('Szyba','Szyba_boczna') and o.type=='MESH':
        lo,hi=bb([o]); a=int(np.argmin((hi-lo)[:2])); lo[a]-=.02; hi[a]+=.02; GL.append([base(o.name),lo.tolist(),hi.tolist()])
NO=('Naroznik','Obraz','Lampa','Bateria','Koszul','Zyrandol','Mis','Ubrania','Ksiazki','Albumy','Lustro','Papier','Monitor','Laptop','Deszcz','Polka_wanna','Czajnik','Ekspres','Noze','Lampka','Gitara','Roslina_mala')
FL=('Firana','Zaslona','Runo','Dywan','Chodnik','Oprawa','LED','Lamele','Panel','Podklad','Trawertyn','Okladzina','Farba','Listwa','Recznik','Ubranie','Bieg','Stopien','Spocznik','Porecz','Balustrada','Szyna','Blenda','Prog','Wycieraczka','Tuj','Kabina','Profil','Swiatlo','Sztucce','Szyba_loft','Rama_loft')
for c,ol in C.items():
    if not (c[:2].isdigit() and 20<=int(c[:2])<=35 or c.startswith('16')): continue
    fl=3.4 if int(c[:2])>=30 else (-.28 if c.startswith('26') else (-.03 if c.startswith('16') else 0)); done=set()
    for e in ol:
        if e.type=='EMPTY' and e.parent is None:
            ms=[o for o in e.children_recursive if o.type=='MESH' and not base(o.name).startswith(('pachira','calathea','anthurium','fern','pine','Kold','Narz'))]; done|={o.name for o in e.children_recursive}
            if not ms or base(e.name).startswith(NO): continue
            lo,hi=bb(ms); d=hi-lo
            if d[2]>.30 and max(d[:2])>.28 and lo[2]<fl+1.25: add(base(e.name),lo,hi)
    for o in ol:
        if o.type!='MESH' or o.name in done or base(o.name).startswith(FL): continue
        lo,hi=bb([o]); d=hi-lo
        if d[2]>.30 and max(d[:2])>.35 and min(d[:2])>.03 and lo[2]<fl+1.25: add(base(o.name),lo,hi)
json.dump(dict(boxes=B,glass=GL),open('/home/claude/game/objs.json','w')); print(len(B),len(GL)); from collections import Counter; print(Counter(b[0] for b in B))
