"""Wycina z całego obozu małe sceny do szybkich zdjęć z poziomu człowieka: lekkie/w_<widok>.blend"""
import bpy,sys,time,math
from mathutils import Vector
B='/home/claude/blend/'; t0=time.time(); W=1300
KAM={'aleja':((.7,-63,1.7),(-.5,-24,1.5),58),'domki':((-31.5,-22.6,1.75),(-47,-21.5,1.3),60),'polana':((-41.5,-10,1.75),(-56,0,1.4),62),'stanowiska':((44.6,-50,1.75),(45.4,-10,1.2),60),'wjazd':((7.6,-141,1.8),(1.5,-112,2.4),62),'kadra':((-17,-90.5,1.75),(-34,-83,1.6),62)}
bpy.ops.wm.open_mainfile(filepath=B+'oboz_premium.blend'); print('otwarte',round(time.time()-t0),'s',flush=True)
O=[(o,[o.matrix_world@Vector(b) for b in o.bound_box]) for o in bpy.data.objects if o.type not in ('CAMERA','EMPTY') and not o.hide_render]; O=[(o,sum(b,Vector())/8,b) for o,b in O]; O=[(o,s,max((x-s).length for x in b)) for o,s,b in O]; ze={}
for w in (sys.argv[1].split(',') if len(sys.argv)>1 else KAM):
    p,c,fov=KAM[w]; p=Vector(p); f=(Vector(c)-p).normalized(); pol=math.atan(math.tan(math.radians(fov)/2)*math.hypot(1,1/.56))+.03; px=2*math.tan(math.radians(fov)/2)/W; Z=set()
    for o,s,r in O:
        d=(s-p).length
        if d<=r+(9 if o.name.startswith('Trawa') else 16) or (o.type=='LIGHT' and (d<60 or o.data.type=='SUN')): Z.add(o); continue
        if d>1 and r/(d*px)>1.6 and math.acos(max(-1,min(1,(s-p).normalized().dot(f))))-math.asin(min(1,r/d))<pol: Z.add(o)
    ze[w]=Z; print(w,len(Z),flush=True)
lok={}
def kop(o):
    if not o.library: return o
    m=o.matrix_world.copy(); q=o.copy(); q.parent=None; q.matrix_world=m; return q
for o in set().union(*ze.values()):
    if not (o.name.startswith(('Trawa','Paproć')) and 'trawa' not in sys.argv): lok[o]=kop(o)
print('miejscowe',len(lok),sum(1 for v in lok.values() if v.library),flush=True)
import re
skl={}
for o,q in lok.items():
    m=re.match(r'(premium_\w+) · (reszta|bale)',o.name)
    if m: skl.setdefault(m[1],{}).setdefault(m[0],[]).append(q)
for c,d in skl.items():   # sklejone bryły w pełnej jakości
    n=list(d)
    with bpy.data.libraries.load(B+f'lekkie_pelne/{c}.blend',link=True) as (z,do): do.objects=[x for x in n if x in z.objects]
    for x in do.objects:
        for q in d[x.name]: q.data=x.data
for l in bpy.data.libraries: l.filepath=l.filepath.replace('/lekkie/','/lekkie_pelne/')
print('sklejone',{c:len(d) for c,d in skl.items()},flush=True)
for w,Z in ze.items(): L={lok[o] for o in Z if o in lok}|{bpy.context.scene.world}; bpy.data.libraries.write(B+f'lekkie/w_{w}.blend',L,compress=True); print('zapisane',w,round(time.time()-t0),'s',flush=True)
