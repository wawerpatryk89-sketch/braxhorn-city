"""A1 arena: exterior construction, same approved plot and K.
Owner 8.12.2026 22:03-22:10 ("Ten hotel Braxton to w ogóle nam potrzebny jest? Za dużo tych hoteli", "Usuń hotel"): the T01
HOTEL BRAXHORN shell (a 150 m tower with no inside) is gone - its plot is the bank's (owner 22:10 "Bank").
Produces reviewable mesh source, NOT proof of Unity rendering or premium acceptance.
No interiors, hotel gameplay, moving vehicles or invented brand sculpture.
"""
from pathlib import Path
import json,math,gzip
import numpy as np
from shapely.geometry import Polygon,box,LineString
from meshkit import Meshes,K,ribbon

ROOT=Path(__file__).resolve().parents[2]
SRC=ROOT/'unity-city/Assets/Source/Mistrzowie'
INVENTORY=json.loads(Path(__file__).with_name('plan_inventory.json').read_text())['buildings']

def ellipse(rx,rz,n):
 return np.array([(rx*math.cos(a),rz*math.sin(a)) for a in np.linspace(0,2*math.pi,n+1)])

def wall(m,role,path,bottom,top):
 """CCW footprint: outside faces, cumulative metre UVs, no stretched wall projections."""
 along=0
 for a,b in zip(path,path[1:]):
  ll=np.linalg.norm(b-a)
  m.quad(role,(a[0],top,a[1]),(b[0],top,b[1]),(b[0],bottom,b[1]),(a[0],bottom,a[1]),
   [(along,top),(along+ll,top),(along+ll,bottom),(along,bottom)])
  along+=ll

def glazing(m,path,y0,y1,detail=True):
 wall(m,'facade_glass',path,y0,y1)
 wall(m,'spandrel',path,y0,y0+.55)
 for y in [y0,y1]:ribbon(m,'bronze',path,0,.13,y,.12)
 if detail:
  for a in path[:-1]:m.box('bronze',(a[0],(y0+y1)/2,a[1]),(.10,y1-y0,.10))

def arena_entry_panels(path):
 """Split lower facade at +/-4.70m exactly, independent of tessellation.

 Yields (start, end, is_opening). Only two entrances: south public,
 north athletes. Used for both render LODs and permanent collision.
 """
 for a,b in zip(path,path[1:]):
  cuts=[0.0,1.0]
  if abs(a[1])>57.5 and abs(b[1])>57.5 and a[1]*b[1]>0 and abs(b[0]-a[0])>1e-9:
   for edge in (-4.70,4.70):
    t=(edge-a[0])/(b[0]-a[0])
    if 1e-9<t<1-1e-9:cuts.append(t)
  cuts=sorted(cuts)
  for t0,t1 in zip(cuts,cuts[1:]):
   p=a*(1-t0)+b*t0;q=a*(1-t1)+b*t1
   mid=(p+q)*.5
   opening=abs(mid[0])<4.70 and abs(mid[1])>57.5
   yield p,q,opening

def door(m,x,z,yaw,detail,open_entry=False):
 # Closed exterior double doors at ground level; no false claim of a finished lobby.
 a=math.radians(yaw);right=np.array([math.cos(a),0,-math.sin(a)]);normal=np.array([math.sin(a),0,math.cos(a)])
 centre=np.array([x,.16,z]);a0=centre-right*1.7;a1=centre+right*1.7
 if not open_entry:m.quad('facade_glass',a0,a1,a1+[0,3.5,0],a0+[0,3.5,0])
 for u in ([-1.7,1.7] if open_entry else [-1.7,0,1.7]):m.bar('bronze',centre+right*u,centre+right*u+[0,3.5,0],.055,8)
 m.bar('bronze',a0+[0,3.5,0],a1+[0,3.5,0],.07,8)
 if detail and not open_entry:
  for u in [-.18,.18]:m.bar('bronze',centre+right*u+normal*.14+[0,.9,0],centre+right*u+normal*.14+[0,1.8,0],.028,8)

def services(m,x,z,y,w,d,detail):
 # A screen with actual louvres, capped plant room, roof drains and ventilation boxes.
 m.box('spandrel',(x,y+1.1,z),(w,2.2,d));m.box('roof',(x,y+2.25,z),(w+.2,.10,d+.2))
 if detail:
  for yy in np.arange(y+.2,y+2.2,.20):
   m.box('bronze',(x,yy,z-d/2-.06),(w,.055,.10))
   m.box('bronze',(x,yy,z+d/2+.06),(w,.055,.10))
  for xx in [x-w*.25,x+w*.25]:
   m.box('steel',(xx,y+2.45,z),(1.6,.3,1.6))
   for zz in np.linspace(z-.6,z+.6,6):m.box('spandrel',(xx,y+2.61,zz),(1.3,.04,.07))

def arena(detail):
 # Owner reference 7.11: low two-storey premium glass arena, NOT the old 48m tower.
 # The detailed black stepped pillars, gold insets, warm crown and sign frames are
 # added by BraxChampionsArenaArrival.PremiumExterior on the same 28m shell.
 # Match the 360-sector, low-facet premium curtain-wall trims in Unity.
 # 360 segments (~1.3 m per chord) prevent visible faceting at walking range
 # without enlarging original 2K textures or changing footprint/plot scale.
 m=Meshes();n=360;path=ellipse(96,59,n);foot=Polygon(path)
 m.slab('stone',box(-110,-75,110,75),.16,.41)
 m.slab('dark_stone',foot,.18,.6)
 # Lower curtain wall. Only the two real door apertures start at 4.5m.
 for p,q,entry in arena_entry_panels(path):
  wall(m,'facade_glass',np.array([p,q]),4.5 if entry else .18,10.75)
 # Upper curtain wall remains glass; no pale stone belt across the owner's signs.
 wall(m,'facade_glass',path,10.75,27.15)
 # (10.11 zero flicker: the top band hangs UNDER the roof slab, 27.05 = slab underside; at 27.15 its bottom lay in the
 # slab's underside plane - 79 m2 of flicker)
 for yy in [10.75,18.20,27.05]:
  ribbon(m,'steel',path,0,.16,yy,.10)
 # Dark roof cap and parapet match the reference silhouette.
 m.slab('roof',foot.buffer(.55),27.35,.30)
 rim=np.asarray(foot.buffer(.65).exterior.coords)
 if not Polygon(rim).exterior.is_ccw:rim=rim[::-1]
 ribbon(m,'dark_stone',rim,0,.42,27.72,.18)
 # Exactly two real entrances; premium canopies are generated once in Unity by
 # BraxChampionsArenaArrival, so the obsolete 8.7m duplicate canopy is removed.
 door(m,0,-59.04,180,detail,open_entry=True)
 door(m,0,59.04,0,detail,open_entry=True)
 # Rear service kiosk remains low and outside the public reference facade.
 services(m,35,64,.16,12,5,detail)
 return m

def validate_meshes(meshes,plot):
 total=0
 for m in meshes:
  v=np.array(m['positions']).reshape(-1,3)/K;t=np.array(m['triangles']).reshape(-1,3)
  assert np.isfinite(v).all() and len(m['uv'])==len(v)*2
  assert np.max(np.abs(v[:,0]))<=plot['w']/2+1e-5 and np.max(np.abs(v[:,2]))<=plot['d']/2+1e-5,(plot['id'],m['id'])
  assert v[:,1].max()<=plot['height']+1e-5,(plot['id'],v[:,1].max())
  area=np.linalg.norm(np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]),axis=1)
  assert np.min(area)>1e-9,m['id'];total+=len(t)
 return total

def main():
 builds=[];checks=[]
 for id,builder,sign,anchor,yaw in [('A1',arena,'BRAXHORN_arena',[0,12.1,-59.16],180)]:
  plot=next(b for b in INVENTORY if b['id']==id)
  hi=builder(True).export();lo=builder(False).export()
  counts=[validate_meshes(a,plot) for a in [hi,lo]]
  assert counts[1]<counts[0]
  # Water and transparent decorations cannot seal the pool or become giant solid volumes.
  collision=[m for m in lo if m['role'] in ['stone','dark_stone','roof','teak','pool_tile','facade_glass','spandrel','bronze','clear_glass']]
  builds.append(dict(id=id,name=plot['name'],x=plot['x'],z=plot['z'],height=plot['height'],lod0=hi,lod1=lo,collision=collision,sign=sign,signAnchor=anchor,signYaw=yaw))
  checks.append(dict(id=id,nominalHeight=plot['height'],trianglesLOD0=counts[0],trianglesLOD1=counts[1],withinApprovedPlot=True))
 doc=dict(version='2.2',scaleK=K,buildings=builds,arenaInterior='adapted estate bowl generated by BraxChampionsArena')
 (SRC/'Exteriors.bytes').write_bytes(gzip.compress(json.dumps(doc,separators=(',',':')).encode(),compresslevel=9,mtime=0))
 report=dict(status='EXTERIOR_GEOMETRY_PASS_UNITY_PENDING',buildings=checks,missingAsset='BRAXHORN sculpted bull, exact approved design',unity='NOT_RUN',visualAccepted=False,deviceTested=False)
 (ROOT/'mistrzowie-evidence/exterior-checks.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))

if __name__=='__main__':main()
