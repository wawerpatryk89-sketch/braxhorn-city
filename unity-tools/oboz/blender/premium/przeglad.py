"""Jeden widok całego przebudowanego obozu z oboz_premium.blend (jeden widok = jeden proces, mało pamięci)."""
import sys,time,resource,bpy; bpy._bez_pamieci=True; sys.path.insert(0,'/home/claude/blend/premium')
from bibl import *
from mathutils import Vector
import math
W=int(sys.argv[1]); SPP=int(sys.argv[2]); w=sys.argv[3]; pora=sys.argv[4] if len(sys.argv)>4 else 'dzien'; T0=time.time()
def ile(t): print('ETAP',t,round(time.time()-T0),'s',resource.getrusage(resource.RUSAGE_SELF).ru_maxrss//1024,'MB',flush=True)
KAM={'lot_tor':((100,-104,50),(56,-24,0),50),'lot_brama':((18,-168,46),(-4,-60,0),50),'lot_polnoc':((-72,74,44),(-8,-18,0),52),'lot_zadania':((92,-30,26),(30,-12,0),50),'lot_domki':((-92,-62,24),(-46,-34,0),52),'aleja':((-2.4,-60,1.8),(-8,-20,2.2),62)}
bpy.ops.wm.open_mainfile(filepath=BAZA+'oboz_premium.blend'); ile('otwarte')
p,c,fov=KAM[w]; p=Vector(p); c=Vector(c); f=(c-p).normalized(); lot=w.startswith('lot'); pol=math.atan(math.tan(math.radians(fov)/2)*math.hypot(1,1/.56))+.03; px=2*math.tan(math.radians(fov)/2)/W; MIN=2.0 if lot else 1.0
out=[]; zost=0; pr={}
for o in bpy.data.objects:
    if o.type in ('LIGHT','CAMERA','EMPTY'): continue
    if o.hide_render or (lot and o.name.startswith(('Trawa','Paproć','Zrębki','Sierść','Szew','Szwy','Owijka','Frędzle'))): out.append(o); continue
    m=o.matrix_world; bb=[m@Vector(b) for b in o.bound_box]; s=sum(bb,Vector())/8; r=max((b-s).length for b in bb); d=(s-p).length
    if d<=r*1.05: zost+=1; continue
    kat=math.acos(max(-1,min(1,(s-p).normalized().dot(f))))-math.asin(min(1,r/d))
    if kat>pol or r/(d*px)<MIN: out.append(o); continue
    zost+=1
bpy.data.batch_remove(out)
for _ in range(3): bpy.data.orphans_purge(do_recursive=True)
ile(f'odcięte {len(out)}, zostaje {zost}, siatki {len(bpy.data.meshes)}, obrazy {len(bpy.data.images)}')
import bibl,podloze; bibl.gr=next(o for o in bpy.data.objects if 'Podłoże — trawnik' in o.get('unity_sciezka','')); bibl.bvh=BVHTree.FromPolygons([bibl.gr.matrix_world@v.co for v in bibl.gr.data.vertices],[tuple(p.vertices) for p in bibl.gr.data.polygons]); bibl.kol=bpy.data.collections.new('PREMIUM · grunt'); bpy.context.scene.collection.children.link(bibl.kol); podloze.nowy_grunt(); ile('grunt')
sc_=bpy.context.scene; sc_.render.use_simplify=True; sc_.cycles.texture_limit_render='512' if lot else '1024'; sc_.render.use_persistent_data=False
for a,v in (('debug_use_compact_bvh',True),('debug_use_spatial_splits',False)):
    try: setattr(sc_.cycles,a,v)
    except Exception as e: print(e)
j={}
for o in bpy.data.objects:
    if o.type=='MESH': j[o.data.name_full]=len(o.data.polygons)
print('ETAP unikalne ściany',sum(j.values()),sorted(((v,k) for k,v in j.items()),reverse=True)[:12],flush=True)
if pora=='noc': noc(1.0); niebo(3.2 if lot else 1.6); e=1.9 if lot else 1.5
else: slonce(-125,34,3.8,(1,.86,.68)); e=-.1
render(BAZA+f"v/ob_{w}{'_noc' if pora=='noc' else ''}.jpg",*KAM[w],W,SPP,.56,e); ile('gotowe')
