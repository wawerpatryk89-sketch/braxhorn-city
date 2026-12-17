"""Deterministic foundation geometry for the existing Unity game. Nominal metres -> K once."""
from pathlib import Path
import json, math, hashlib, os
import numpy as np
from shapely import constrained_delaunay_triangles
from shapely.geometry import box,Point,LineString,Polygon
from shapely.ops import unary_union
ROOT=Path(__file__).resolve().parents[2]
REPORT=ROOT/'mistrzowie-evidence';REPORT.mkdir(exist_ok=True)
from layout import ENTRANCE_HOLES,ENTRANCE_PATHS,BUILDING_ACCESS,A1_PARKING_ENTRANCES,PAVING_Y,TRAM_STOPS,BUS_STOPS,METRO,APT_DRIVE_CUTS,HOTEL_GARAGE_CUTS,T11_MOUTH_CORNERS,MOUTH_CUTS,PARK_REPLACES,LAS_DWORCA_REPLACES,BANK_REPLACES,STACJA_REPLACES,ARENA2_REPLACES
from port_layout import PIERS,BERTHS,SHORE_BACK,SEA_LEVEL,PROMENADE_OPENINGS,JETSKI_RAMP,QUAY_APRONS,QUAY_BEDS,QUAY_BED_RECTS,QUAY_FURNITURE,shoreline,beach_height,validate as validate_port
from promenade_layout import PAVILIONS,PAVILION_PADS,PAVILION_FOOTPRINTS,CYCLE_Z0,CYCLE_Z1,CYCLE_WIDTH,X0 as PROM_X0,X1 as PROM_X1,PALM_BEDS,PALM_BED_RECTS,FURNITURE,DINING,DINING_W,DINING_D,DINING_BEDS,DINING_BED_RECTS,validate as validate_promenade
from promenade_layout import ZONES,ZONE_RECTS,ZONE_PATHS,LINE_FURNITURE,PARKINGS,PARKING_RECTS,PARKING_DRIVES,PARKING_PATHS,PARK_Z0,PARK_Z1,PARK_SIDEWALK_Z,DZIALKI_ZA_BUDKAMI
SRC=ROOT/'unity-city/Assets/Source/Mistrzowie'
K=float(np.float32(2.33)/np.float32(1.80))  # exact existing Unity float expression
base=json.loads((Path(__file__).with_name('plan_inventory.json')).read_text())
buildings=base['buildings']
# Surface rectangles are disjoint after priority subdivision. x,z,width,depth.
# 7.12 (owner: the estate's park in the station's block, its petrol station under Arena 2): the never-built plots G2 and T20
# get no sunken base - lawn (layout.PARK_REPLACES, STACJA_REPLACES, ARENA2_REPLACES); 8.12 DB: the forest by the station
plots=[(b['x']-b['w']/2,b['z']-b['d']/2,b['w'],b['d']) for b in buildings if b['id'] not in PARK_REPLACES+STACJA_REPLACES+ARENA2_REPLACES+LAS_DWORCA_REPLACES+BANK_REPLACES]
plots += list(DZIALKI_ZA_BUDKAMI)                                   # the four reserved plots behind the kiosks (promenade_layout)
# T11 casino underground garage: a true hole in the existing terrain's
# plot_base collider, not a visual ramp hidden beneath an unbroken ground mesh.
# Actual subterranean ramp AND LEVEL left-turn chamber: local X39.15..49.30,
# Z=-22..29. The former 46m opening stopped at Z24 and left the next
# 5m of turning space covered by the foundation's solid plot_base collider.
# New 51m opening matches the casino prefab and does not reach the fire lane
# (the lane starts at local X49.5); the roof is a separate deliberate slab.
# World x=534.15..544.30, z=443..494, on the existing T11 plot (495,465).
T11_GARAGE_RAMP=(534.15,443.0,10.15,51.0)
# Owner 13.12: the VIP bar opens onto a stairwell OUTSIDE the existing B1 garage.
# Casino-local x=-32..-28.6, z=29.25..36.93. No plot_base triangle may seal its descent.
T11_PRIVATE_STAIRS=(463.0,494.25,3.4,7.68)
# Left STREET approach: remove only the 7m sidewalk strip at the old
# X400 city road edge. The casino generator bridges this exact opening with
# a single graded drivable mesh (city road y=.16 -> casino apron y=.2485).
# Preserve the city road itself and all sidewalk outside z=417..428.
T11_STREET_ENTRANCE=(410.0,417.0,7.0,11.0)
# 10.11 (owner 13:01-13:06 "zakaz nakładania", "nie ma dojazdu z ulicy"): the graded connector runs from x 410 to the plot
# line x 435 over what was lawn - the lawn under it is cut too, nothing lies under the asphalt.
T11_STREET_ENTRANCE_LAWN=(417.0,417.0,18.0,11.0)
# South drive from road Z330 to the drop-off loop (BraxChampionsCasinoT11 'south_street_road_connection', local x
# -23.5..-16.5): across the Z330 south sidewalk (z 340..347) and the lawn to the plot line z 415.
T11_SOUTH_DRIVE=(471.5,340.0,7.0,75.0)
# 9.11 owner: pool P1 removed completely - no excavations, the lot is ordinary ground.
# 12.11 owner (02:47-02:56 "zrób basen ... zajebisty", his aquapark picture): AQUAPARK BRAXHORN on the old P1 lot between road
# X400 and the park. The whole lot is cut out of the region's ground: BraxChampionsAquapark lays every surface inside (deck,
# lawns, pools, the pavilion), flush with the sidewalks at .16 - the Z70 sidewalk ends at z 87, the Z330 one at 313, the
# street trees at x 421 stay outside, the park's trees start at x 640. Must match BraxChampionsAquapark.X0/X1/Z0/Z1.
AQUAPARK_SITE=(426.0,87.0,206.0,226.0)
XROAD=[70,400,800,1130];ZROAD=[-70,70,330,650,935]
walks=[(x-4,-180,8,93) for x in (230,530,700,1080)]
# Preserve the original seafront promenade and its inland planting.
# Move only the seaward grass border to the back of the renewed crescent beach.
greens=[(50,-120,1100,10),(50,-161,650,11)]
# Reuse one deterministic harbour geometry contract for ground, berth markers,
# imported original boats, gangways and preflight. No more 80-slot old marina.
piers=[(p['x'],p['z'],p['w'],p['d'],p['role']) for p in PIERS]
berths=BERTHS
validate_port(PIERS,berths)
validate_promenade()

def inside(p,r):
 x,z=p;a,b,w,d=r;return a<=x<a+w and b<=z<b+d

# Owner 10.11 17:38-17:40 ("A drogi też zrobiłeś wszędzie zaokrąglone zakręty?", picture of rounded kerbs, "łatwiej się
# wtedy jeździ i autobus będzie miał lepiej") - ZASADA-DROGI-NAROZNIKI-ZAOKRAGLONE: every street junction turns in kerb
# arcs R 6 m. The R x R square in each sidewalk corner becomes road asphalt here; build_infrastructure cuts the quarter
# disc behind the arc back out of it and lays the granite arc kerb and the sidewalk inside it (JUNCTION_CORNERS).
JUNCTION_R=6.0
JUNCTION_CORNERS=[]          # (X, Z, sx, sz, rect): filled below from the plain street layout
def junction_rect(X,Z,sx,sz):
 x0,x1=sorted((X+sx*10.0,X+sx*(10.0+JUNCTION_R)));z0,z1=sorted((Z+sz*10.0,Z+sz*(10.0+JUNCTION_R)))
 return (x0,z0,x1-x0,z1-z0)

# Podstawy dostarczonych budynków oraz wejścia. Poza nimi odsłonięta działka jest na poziomie trawy.
PROM_BASE=[(138.55,-108,30.5,17.3),(294.5,-108,24,18),(324.83,-105.36,21.34,11.76),
           (565,-108,70,18),(913,-108,28,18)]
PROM_LINKS=[(152.30,-120,3,12),(304.70,-120,3.6,12),(601.75,-120,3.5,12),(926,-120,3,12)]
PROM_MED=[(326.83,-108.25,17.93,2.89),(341.82,-120,2.94,11.75)]
# WAWER na wschód od placu zabaw. Front podestu styka się z promenadą.
# Rzeczywisty obrys płyt z WawerSalonEditor, bez wycinania trawnika pod okapem.
WAWER_BASE=[(795.385,-117.261,12.23,26.25),(795.16,-120.0,12.68,2.914)]
PROM_EDGES=PROM_BASE+PROM_LINKS+PROM_MED+WAWER_BASE

def zone(x,z):
 if -120<z<-90 and 135<x<960:
  if any(inside((x,z),p) for p in WAWER_BASE):return 'plot_base'
  if any(inside((x,z),p) for p in PROM_LINKS):return None
  if any(inside((x,z),p) for p in PROM_MED):return 'paving'
  if any(inside((x,z),p) for p in DZIALKI_ZA_BUDKAMI):
   return 'plot_base' if any(inside((x,z),p) for p in PROM_BASE) else 'grass'

 if JUNCTION_CORNERS and any(inside((x,z),c[4]) for c in JUNCTION_CORNERS):return 'asphalt'
 if inside((x,z),T11_GARAGE_RAMP):return None
 if inside((x,z),T11_PRIVATE_STAIRS):return None
 if inside((x,z),T11_STREET_ENTRANCE):return None
 if inside((x,z),T11_STREET_ENTRANCE_LAWN) or inside((x,z),T11_SOUTH_DRIVE):return None
 if any(inside((x,z),r) for r in MOUTH_CUTS):return None            # street mouths: casino, arena, hotel
 if inside((x,z),AQUAPARK_SITE):return None                       # the aquapark lays its own ground
 # owner 10.11 18:12 (promenade board): recreation zones and their paths (BraxChampionsPromenadeZones builds them)
 if any(inside((x,z),r) for r in ZONE_RECTS+ZONE_PATHS):return None
 # owner 10.11 18:31: public car parks by the marina and the beach (BraxChampionsPromenadeParking builds them)
 if any(inside((x,z),r) for r in PARKING_RECTS+PARKING_DRIVES+PARKING_PATHS):return None
 if any(inside((x,z),r) for r in A1_PARKING_ENTRANCES):return None
 # apartment car-park drives (BraxChampionsApartments.Parking builds the asphalt, kerbs, arcs and sidewalk round them)
 if any(inside((x,z),r) for r in APT_DRIVE_CUTS):return None
 # Hotel Sobczak B1 garage: ramp trench, lane to it, stair + lift core (BraxChampionsHotelSobczakT03.Garage)
 if any(inside((x,z),r) for r in HOTEL_GARAGE_CUTS):return None
 if any(inside((x,z),r) for r in ENTRANCE_HOLES):return None
 if any(inside((x,z),r) for r in ENTRANCE_PATHS+BUILDING_ACCESS):return 'paving'
 if any(inside((x,z),p) for p in plots):return 'plot_base'
 # Cut the 3.0m cycling corridor completely out of the existing paving.
 # The cycle lane + its white markings are separately triangulated
 # DISJOINTLY below; no surfaces are stacked, even by one millimetre.
 if PROM_X0<=x<PROM_X1 and CYCLE_Z0<=z<CYCLE_Z1:return None
 # Inland pavilion pads replace grass only in 12 footprint rectangles;
 # green palm beds and the entire pedestrian promenade stay intact.
 if any(inside((x,z),r) for r in PAVILION_FOOTPRINTS):return None
 if any(inside((x,z),r) for r in PAVILION_PADS):return 'prom_paving'
 # Owner 10.11: the city walks stop at the sand (grass border z -161) - no grey tongues into the beach or the sea;
 # the beach is reached over timber boardwalks (BraxChampionsBeachFurnishings).
 if any(inside((x,z),r) for r in walks) and (z>=-150 or (x<690 and z>=-161)):return 'paving'
 if z>=-110:
  v=min(abs(x-a) for a in XROAD) if -70<=z<=935 else 1e6
  h=min(abs(z-a) for a in ZROAD) if 70<=x<=1130 else 1e6
  if 0<=x<70 and abs(z-330)<17:h=abs(z-330)
  dist=min(v,h)
  if dist<10:return 'asphalt'
  if dist<17:return 'paving'
  return 'grass'
 if any(inside((x,z),r) for r in greens):return 'grass'
 # palm beds of the seaside row (owner 10.11 09:06 "palmy posadzić"): planted ground flush with the paving
 if any(inside((x,z),r) for r in PALM_BED_RECTS):return 'grass'
 # owner 10.11 10:28: the thick palms at both ends of every dining island between the kiosks
 if any(inside((x,z),r) for r in DINING_BED_RECTS):return 'grass'
 # owner 10.11 "promenady ładne, ekskluzywne": the promenade gets its own premium stone (BraxChampionsFoundation prom_paving)
 if 50<=x<=1150 and -150<=z<-120:return 'prom_paving'
 # Premium beach is one hand-laid curved geometric grid, not a stepped
 # rectangle independently classified from the 25m city tile grid.
 if 50<=x<700 and z<SHORE_BACK:return None
 # owner 10.11 14:56 "pomost ... nie tylko beton wylany": the fixed passenger quays - palm beds and the dark granite berth
 # aprons are cut out of the quay deck (one surface each, edge to edge; port_layout.quay_fit)
 if any(inside((x,z),r) for r in QUAY_BED_RECTS):return 'grass'
 if any(inside((x,z),r) for r in QUAY_APRONS):return 'quay_apron'
 for a,b,w,d,role in piers:
  if inside((x,z),(a,b,w,d)):return role
 return None

# a corner gets its arc only where it is plain sidewalk between two real roads (no metro entrance, stop, drive or plot in
# the square) - sampled from the street layout itself
for _X in XROAD:
 for _Z in ZROAD:
  for _sx in (-1,1):
   for _sz in (-1,1):
    _r=junction_rect(_X,_Z,_sx,_sz)
    if zone(_X+_sx*5,_Z+_sz*(10+JUNCTION_R*.5))!='asphalt' or zone(_X+_sx*(10+JUNCTION_R*.5),_Z+_sz*5)!='asphalt':continue
    if all(zone(_r[0]+_r[2]*(i+.5)/12,_r[1]+_r[3]*(j+.5)/12)=='paving' for i in range(12) for j in range(12)):
     JUNCTION_CORNERS.append((_X,_Z,_sx,_sz,_r))
JUNCTION_CORNER_RECTS=[c[4] for c in JUNCTION_CORNERS]

def height(role,x,z):
 if role in ('sand_dry','sand_wet'):
  return beach_height(x,z)
 if role in ('quay_wood','quay_stone'):
  return -1.08
 if role=='quay_jetski':
  return -1.37
 if role in ('quay_cruise','quay_ferry','quay_apron'):
  return .16
 if role=='grass' and any(r[0]-1e-6<=x<=r[0]+r[2]+1e-6 and r[1]-1e-6<=z<=r[1]+r[3]+1e-6 for r in QUAY_BED_RECTS):
  return .16
 if role=='quay_ramp':
  return .16-1.24*max(0,min(1,(-z-150)/20))
 if role=='quay_ramp_along':
  # jetski ramp along the promenade quay wall: promenade level at its west end down to the low pontoon
  return .16-1.53*max(0,min(1,(x-JETSKI_RAMP[0]-2)/(JETSKI_RAMP[1]-JETSKI_RAMP[0]-2)))
 if role=='quay_ramp_jetski':
  return .16-1.53*max(0,min(1,(-z-150)/20))
 if role in ('paving','prom_paving','grass','cycle_lane') and z>=-170:return PAVING_Y
 if role=='cycle_mark':return PAVING_Y
 if role=='plot_base':return -.25
 if role=='sea':return SEA_LEVEL
 return 0

# Exact boundaries + grid make holes, sidewalks and planting beds have one owner.
xs=set([0.,1200.]+[float(x) for x in range(0,1201,25)])
zs=set([-500.,1000.]+[float(z) for z in range(-500,1001,25)])
for a in XROAD:
 xs.update([a-17,a-10,a,a+10,a+17])
for a in ZROAD:
 zs.update([a-17,a-10,a,a+10,a+17])
rects=plots+walks+greens+[p[:4] for p in piers]+PAVILION_PADS+PAVILION_FOOTPRINTS+[(PROM_X0,CYCLE_Z0,PROM_X1-PROM_X0,CYCLE_WIDTH)]+[T11_GARAGE_RAMP,T11_STREET_ENTRANCE,T11_STREET_ENTRANCE_LAWN,T11_SOUTH_DRIVE]+[T11_PRIVATE_STAIRS]+MOUTH_CUTS+A1_PARKING_ENTRANCES+APT_DRIVE_CUTS+HOTEL_GARAGE_CUTS+JUNCTION_CORNER_RECTS+ENTRANCE_HOLES+ENTRANCE_PATHS+BUILDING_ACCESS+[(50,-150,1100,30)]+PALM_BED_RECTS+DINING_BED_RECTS+QUAY_APRONS+QUAY_BED_RECTS
# owner 10.11 18:12 / 18:31: the promenade's recreation zones, their paths and the two public car parks
rects+=ZONE_RECTS+ZONE_PATHS+PARKING_RECTS+PARKING_DRIVES+PARKING_PATHS
rects+=[AQUAPARK_SITE]
# Lokalna korekta BOKS1. Nie przecinaj wszystkich ulic miasta nową granicą trawnika.
from layout import BOKS1_DODATKI,BOKS1_OBRYS,BOKS1_PAS
rects=[r for r in rects if r not in BOKS1_DODATKI+[BOKS1_PAS]]
_px,_pz,_pw,_pd=BOKS1_PAS
_px,_pX,_pz,_pZ=(round(v,6) for v in (_px,_px+_pw,_pz,_pz+_pd))
_bx,_bz,_bw,_bd=BOKS1_OBRYS
_bz,_bZ=round(_bz,6),round(_bz+_bd,6)
# rounded: 4.4 / 3.6 m beds gave -219.8+3.6 = -216.20000000000002 next to -216.2 -> zero-length quay-wall edges
for x,z,w,d in rects:xs.update([round(x,6),round(x+w,6)]);zs.update([round(z,6),round(z+d,6)])
xs=sorted(x for x in xs if 0<=x<=1200);zs=sorted(z for z in zs if -500<=z<=1000)
meshes={};cells=[]
def quad(role,x0,z0,x1,z1):
 if x1-x0<1e-5 or z1-z0<1e-5:return
 key=f'x{int((x0+x1)/2)//300:02}_z{int(((z0+z1)/2+500)//250):02}_{role}'
 m=meshes.setdefault(key,dict(id=key,role=role,positions=[],uv=[],triangles=[]))
 i=len(m['positions'])//3
 for x,z in [(x0,z0),(x0,z1),(x1,z1),(x1,z0)]:
  m['positions'] += [round(x*K,6),round(height(role,x,z)*K,6),round(z*K,6)]
  m['uv'] += [round(x,6),round(z,6)]
 m['triangles'] += [i,i+1,i+2,i,i+2,i+3]
def warped_quad(role,x0,z_lo0,z_hi0,x1,z_lo1,z_hi1,foam=False):
 # Real edge follows a smooth x-dependent coastline; two triangles per 2.5m.
 if x1-x0<1e-6 or min(z_hi0-z_lo0,z_hi1-z_lo1)<1e-6:return
 key=f'x{int((x0+x1)/2)//300:02}_z{int(((z_lo0+z_hi0+z_lo1+z_hi1)/4+500)//250):02}_{role}'
 m=meshes.setdefault(key,dict(id=key,role=role,positions=[],uv=[],triangles=[]))
 i=len(m['positions'])//3
 corners=[(x0,z_lo0),(x0,z_hi0),(x1,z_hi1),(x1,z_lo1)]
 for x,z in corners:
  yy=(max(SEA_LEVEL,beach_height(x,z))+.035) if foam else height(role,x,z)
  m['positions'] += [round(x*K,6),round(yy*K,6),round(z*K,6)]
  if foam:
   m['uv'] += [round(x*.0667,6),round((z-shoreline(x)+4)/9.0,6)]
  else:
   m['uv'] += [round(x,6),round(z,6)]
 m['triangles'] += [i,i+1,i+2,i,i+2,i+3]

for i in range(len(xs)-1):
 for j in range(len(zs)-1):
  a,b,c,d=xs[i],zs[j],xs[i+1],zs[j+1]
  if a<_pX and c>_px and b<_pZ and d>_pz:
   # Tylko południowa krawędź poszerzenia jest nową linią siatki.
   assert a>=_px and c<=_pX and d<=_pZ
   if b<_pz:
    assert zone((a+c)/2,(b+_pz)/2)=='grass'
    quad('grass',a,b,c,_pz)
    cells.append((a,b,c,_pz,'grass'))
   assert zone((a+c)/2,(max(b,_pz)+d)/2) is None
   continue
  if a<_bx+_bw and c>_bx and b<_bZ and d>_bz:
   # Południe i wschód już należą do siatki. Dzielimy tylko zachodni i północny brzeg placu.
   xx=[a]+([_bx] if a<_bx<c else [])+[c]
   zz=[b]+([_bZ] if b<_bZ<d else [])+[d]
   for x0,x1 in zip(xx,xx[1:]):
    for z0,z1 in zip(zz,zz[1:]):
     r=zone((x0+x1)/2,(z0+z1)/2)
     if r:
      assert r=='grass', 'BOKS1 zmieniłby inną nawierzchnię'
      quad(r,x0,z0,x1,z1)
      cells.append((x0,z0,x1,z1,r))
   continue
  if b < -90 and d > -120 and a < 960 and c > 135:
   clips=[(x,z,x+w,z+h) for x,z,w,h in PROM_EDGES if a<x+w and c>x and b<z+h and d>z]
   if clips:
    xx=sorted({a,c}|{round(v,6) for r in clips for v in (r[0],r[2]) if a<v<c})
    zz=sorted({b,d}|{round(v,6) for r in clips for v in (r[1],r[3]) if b<v<d})
    for x0,x1 in zip(xx,xx[1:]):
     for z0,z1 in zip(zz,zz[1:]):
      r=zone((x0+x1)/2,(z0+z1)/2)
      if r:
       quad(r,x0,z0,x1,z1)
       cells.append((x0,z0,x1,z1,r))
    continue
  role=zone((a+c)/2,(b+d)/2)
  if role:
   # Beach relief subdivided at <=5m; the rest is planar.
   nx=max(1,math.ceil((c-a)/5)) if role.startswith('sand') else 1
   nz=max(1,math.ceil((d-b)/5)) if role.startswith('sand') else 1
   for ix in range(nx):
    for iz in range(nz):quad(role,a+(c-a)*ix/nx,b+(d-b)*iz/nz,a+(c-a)*(ix+1)/nx,b+(d-b)*(iz+1)/nz)
   cells.append((a,b,c,d,role))
# Lane symbols and white boundary lines are PHYSICALLY INLAID.
# Original paving was removed by the same zone() cutout above. The
# red cycle asphalt is a polygon MINUS all the white marking polygons:
# the flat surfaces meet edge-to-edge in exactly the same y plane.
# This prevents z-fighting and duplicate colliders at every viewport.
lane_full=box(PROM_X0,CYCLE_Z0,PROM_X1,CYCLE_Z1)
white=[]
white.append(box(PROM_X0,CYCLE_Z0+.07,PROM_X1,CYCLE_Z0+.12))
white.append(box(PROM_X0,CYCLE_Z1-.12,PROM_X1,CYCLE_Z1-.07))
# Two-way centre divider: short dashes. No fake raised paint on cobbles.
for xx in np.arange(PROM_X0+4,PROM_X1-3,12.):
 x0=float(xx)
 if any(abs(x0-c)<6 for c in (230,530,700,1080)):continue
 white.append(box(x0,-147.04,min(x0+2.8,PROM_X1),-146.96))
# Bike symbols as intersecting filled wheel-annuli and slender frame strokes.
# The union operation removes intersections within each symbol as well.
for x in range(105,1140,95):
 z=-147.
 for cx in (x-.48,x+.48):
  ring=Point(cx,z).buffer(.31,12).difference(Point(cx,z).buffer(.25,12))
  white.append(ring)
 for ax,az,bx,bz in [(x-.48,z,x-.06,z+.35),
                     (x-.06,z+.35,x+.48,z),
                     (x+.48,z,x-.48,z),
                     (x-.06,z+.35,x+.17,z+.35)]:
  white.append(LineString([(ax,az),(bx,bz)]).buffer(.027,cap_style=2,join_style=2))
# Exactly four marked zebra crossings at existing perpendicular approaches.
for cross in (230,530,700,1080):
 for d in range(-5,6,2):
  white.append(box(cross+d,CYCLE_Z0+.35,cross+d+.75,CYCLE_Z1-.35))
# Trim a single union to the approved lane before triangulating.
mark_union=unary_union(white).intersection(lane_full)
assert mark_union.is_valid and mark_union.area>1.0
assert lane_full.contains(mark_union) or lane_full.covers(mark_union)

def inlay_polygon(role,geom):
 if geom.is_empty:return
 polygons=[geom] if geom.geom_type=='Polygon' else [
    p for p in geom.geoms if p.geom_type=='Polygon']
 for poly in polygons:
  for face in constrained_delaunay_triangles(poly).geoms:
   if face.area<=1e-8:continue
   corners=list(face.exterior.coords)[:3]
   # Shapely does not guarantee the same triangle winding for constrained
   # Delaunay output. Force upward-facing Unity mesh normals deterministically.
   dx1=corners[1][0]-corners[0][0];dz1=corners[1][1]-corners[0][1]
   dx2=corners[2][0]-corners[0][0];dz2=corners[2][1]-corners[0][1]
   cross_y=dz1*dx2-dx1*dz2
   if abs(cross_y)<1e-7:continue
   if cross_y<0:corners=[corners[0],corners[2],corners[1]]
   mid=face.centroid
   key=f'x{int(mid.x)//300:02}_z{int((mid.y+500)//250):02}_{role}'
   m=meshes.setdefault(key,dict(id=key,role=role,positions=[],uv=[],triangles=[]))
   start=len(m['positions'])//3
   for x,z in corners:
    m['positions'] += [round(x*K,6),round(PAVING_Y*K,6),round(z*K,6)]
    m['uv'] += [round(x,6),round(z,6)]
   m['triangles'] += [start,start+1,start+2]

# 50m chunks permit correct culling and a modest triangle budget on phones.
cycle_area=0.;mark_area=0.
for segment in range(int((PROM_X1-PROM_X0)/50)):
 x0=PROM_X0+segment*50.;x1=min(PROM_X1,x0+50.)
 clip=box(x0,CYCLE_Z0,x1,CYCLE_Z1)
 marked=mark_union.intersection(clip)
 asphalt=clip.difference(marked)
 if not marked.is_valid or not asphalt.is_valid or marked.intersection(asphalt).area>1e-8:
  raise RuntimeError("Red cycle asphalt and white inlays overlap")
 inlay_polygon('cycle_lane',asphalt)
 inlay_polygon('cycle_mark',marked)
 cycle_area+=asphalt.area;mark_area+=marked.area
assert abs(cycle_area+mark_area-3300.0)<.01
assert cycle_area>3000. and mark_area>1.


# CURVED golden sand: a continuous 2.5m grid across the whole 650m
# recreational coast. The original promenade/plan remain unchanged.
for xx in np.arange(50,700,2.5):
 x0=float(xx);x1=min(700.,x0+2.5)
 s0=shoreline(x0);s1=shoreline(x1)
 for i in range(32):
  t0=i/32;t1=(i+1)/32
  z00=SHORE_BACK+(s0-SHORE_BACK)*t0
  z10=SHORE_BACK+(s1-SHORE_BACK)*t0
  z01=SHORE_BACK+(s0-SHORE_BACK)*t1
  z11=SHORE_BACK+(s1-SHORE_BACK)*t1
  if min(z00-z01,z10-z11)<.00001:continue
  # owner 10.11 09:01 "plaża ... kawałek jest chujowy, wygląda niby mokra": one golden sand to the water, only the
  # last ~7 m at the waterline is wet (same sand, darker in BraxChampionsFoundation), the foam ribbon over it
  role='sand_wet' if (i+.5)/32>.94 else 'sand_dry'
  warped_quad(role,x0,z01,z00,x1,z11,z10)
  # Record walkable sand faces for analytics but keep the base grid isolated.
# Shore foam is a separate uncollidable ribbon. No particles/flat bitmap.
for xx in np.arange(50,700,2.5):
 x0=float(xx);x1=min(700.,x0+2.5)
 s0=shoreline(x0);s1=shoreline(x1)
 for j in range(5):
  off0=-4+9*j/5;off1=-4+9*(j+1)/5
  warped_quad('foam',x0,s0+off0,s0+off1,x1,s1+off0,s1+off1,True)

# Quay outer walls: cancel shared edges, so there are no internal coplanar walls.
edges={}
for a,b,c,d,role in cells:
 # the palm beds of the passenger quays are part of the quay slab (no wall round a bed)
 if not role.startswith('quay_') and not any(inside(((a+c)/2,(b+d)/2),r) for r in QUAY_BED_RECTS):continue
 ring=[(a,b),(a,d),(c,d),(c,b)]
 for u,v in zip(ring,ring[1:]+ring[:1]):
  key=tuple(sorted([u,v]))
  if key in edges:del edges[key]
  else:edges[key]=(u,v)
FLOATING=('quay_wood','quay_jetski','quay_ramp','quay_ramp_jetski','quay_ramp_along')
for (a,b),(c,d) in edges.values():
 # The cruise ship quay stays tall; floating pontoons meet water naturally.
 ra=zone(a+(c-a)*.02,b+(d-b)*.02)
 rb=zone(c-(c-a)*.02,d-(d-b)*.02)
 ya=height(ra,a,b) if ra and ra.startswith('quay_') else -1.08
 yb=height(rb,c,d) if rb and rb.startswith('quay_') else ya
 # owner 10.11: floating pontoons are dark floats down to just below the water, not concrete piers to the sea bed
 floating=(ra in FLOATING) or (rb in FLOATING)
 wrole='pontoon_side' if floating else 'quay_wall'
 bottom=SEA_LEVEL-.45 if floating else -4.5
 key=f'x{int((a+c)/2)//300:02}_z{int(((b+d)/2+500)//250):02}_{wrole}'
 m=meshes.setdefault(key,dict(id=key,role=wrole,positions=[],uv=[],triangles=[]))
 i=len(m['positions'])//3
 for x,y,z in [(a,ya,b),(a,bottom,b),(c,bottom,d),(c,yb,d)]:
  m['positions'] += [round(x*K,6),round(y*K,6),round(z*K,6)]
  m['uv'] += [round(x if abs(c-a)>.01 else z,6),y]
 m['triangles'] += [i,i+1,i+2,i,i+2,i+3]

# The promenade was a slab hovering over the harbour water with an open edge (owner photos 10.11): a real quay wall
# under its seaward edge from the end of the beach to the east end, facing the sea (Unity winding: east -> west).
for x in range(700,1150,25):
 x0=float(x+25);x1=float(x)
 key=f'x{int((x0+x1)/2)//300:02}_z{int((-150+500)//250):02}_quay_wall'
 m=meshes.setdefault(key,dict(id=key,role='quay_wall',positions=[],uv=[],triangles=[]))
 i=len(m['positions'])//3
 for xx,y in [(x0,PAVING_Y),(x0,-4.5),(x1,-4.5),(x1,PAVING_Y)]:
  m['positions'] += [round(xx*K,6),round(y*K,6),round(-150*K,6)]
  m['uv'] += [round(xx,6),y]
 m['triangles'] += [i,i+1,i+2,i,i+2,i+3]

# Water physically follows the curved beach, instead of ending on a
# straight 650m x-line. Full 5m mesh is kept away from the beach; the fine
# near-shore strip follows the EXACT sand shoreline at both x endpoints.
for x in range(0,1200,5):
 x0=float(x);x1=x0+5
 if 50<=x<700:
  for z in range(-500,-300,5):quad('sea',x0,z,x1,z+5)
  s0=shoreline(x0);s1=shoreline(x1)
  for j in range(12):
   t0=j/12;t1=(j+1)/12
   a0=-300+(s0+300)*t0;a1=-300+(s1+300)*t0
   b0=-300+(s0+300)*t1;b1=-300+(s1+300)*t1
   warped_quad('sea',x0,a0,b0,x1,a1,b1)
 else:
  for z in range(-500,-150,5):quad('sea',x0,z,x1,z+5)

plants=[]
# Owner 10.11 12:39 ("palma na chodniku", "palma w kostce rośnie"): no tree ever enters what a plot's own generator builds
# outside the plot line. Hotel Sobczak T03 has its drop-off loop, islands and fountains in the 13 m strip to road Z650
# (BraxChampionsHotelSobczakT03.Site: x +-16, local z -43.2..-30): two ring palms stood in the fountains.
GENERATOR_FRONTAGE=[(1030-16-2.5,710-43.2-2.5,32+5,13.2+5)]
DESIGNED_BEDS=('promenade_bed','dining_bed','quay_bed')
def plant(x,z,kind,source,band):
 # Tylko dwie palmy przy BOKS1. Zachowaj kolejność generatora i sprawdź nowy teren.
 if band=='street_grass' and (x,z)==(1109,795):z=726
 if band=='plot_garden' and (x,z)==(1066,746):z=742
 # A genuine grass patch is required, never pavement, never inside a plot generator's own frontage. Free planting: a 2.0 m
 # clear root disk in 8 directions (the thick palm's flared trunk base is ~1.3 m across in game); the designed beds of the
 # promenade and the dining islands keep their own 1.5 m disk (the bed is drawn round the palm).
 r=1.5 if band in DESIGNED_BEDS else 2.0
 ring=[(0,0)]+[(r*math.cos(k*math.pi/4),r*math.sin(k*math.pi/4)) for k in range(8)]
 if not all(zone(x+dx,z+dz)=='grass' for dx,dz in ring):return
 if any(inside((x,z),r) for r in GENERATOR_FRONTAGE):return
 if any((p['x']-x)**2+(p['z']-z)**2<100 for p in plants):return
 plants.append(dict(id=f'V{len(plants)+1:04}',x=x,z=z,kind=kind,variant=source,band=band,yaw=(len(plants)*137.508)%360))
# Seaside palm row first (owner 10.11: thick palms along a walk): the owner's thick-trunk palma in every bed.
for x,z in PALM_BEDS:plant(x,z,'palm',0,'promenade_bed')
assert sum(p['band']=='promenade_bed' for p in plants)==len(PALM_BEDS),'every promenade bed gets its palm'
for x,z in DINING_BEDS:plant(x,z,'palm',0,'dining_bed')
assert sum(p['band']=='dining_bed' for p in plants)==len(DINING_BEDS),'every dining bed gets its thick palm'
for x,z in QUAY_BEDS:plant(x,z,'palm',0,'quay_bed')
assert sum(p['band']=='quay_bed' for p in plants)==len(QUAY_BEDS),'every quay bed gets its thick palm'
for x in range(65,1146,25):plant(x,-115,'palm',len(plants)%2,'promenade_soil')
# Owner 10.11 10:16: "wzdłuż plaży, jak się plaża kończy, mają być te grube palmy" - one row of the owner's
# THICK-trunk palma (variant 0) in the grass strip along the back edge of the sand, every 15 m (was 17 m, mixed);
# never on the city walks or the beach-club entry decks (plant() needs a genuine grass root disk).
for x in range(65,693,15):plant(x,-155.5,'palm',0,'beach_soil')
# Owner 24.11 00:50 ("w każdej drodze, przy drogach, jak są gwiazdy, te grube palmy ... tylko i wyłącznie grube palmy") and
# his answers (every street of the city; off the streets - aquapark, hotels, promenade - mixed as on 10.11 08:48): every
# street, both sides, lined with the owner's THICK-trunk palma (variant 0), as the palm-lined streets of Beverly Hills - on
# the grass 4 m past the sidewalk (its edge 17 m off the road's axis), every 20 m (a third fewer to draw than at 15 m),
# clear of the junctions (25 m from a cross street's axis); no trees and no thin palm along a street any more (plant()
# keeps the grass root disk and 10 m spacing).
STREET_PALM_STEP,STREET_PALM_OFF,STREET_PALM_JUNCTION=20,21,25
# Not on the lawns the plot generators take over in C#: the towers' granite forecourts from the plot to the sidewalk
# (BraxChampionsWiezowce.Forecourts: T08-T10 north to road Z650's sidewalk z 633.022, T12-T13 south to road Z330's z
# 347.012, the plot's width; their own palms stand there in planters) and the arena's front lawn on road Z650, where
# BraxChampionsArenaFront.LawnPalms plants its own row of thick palms along the street (arena x 600 +-173, z 671.5) and
# the walk's avenue (a palm on the granite or a second row beside the arena's would stand "w kostce" / doubled).
_TOWERS={b['id']:b for b in buildings if b['id'] in ('T08','T09','T10','T12','T13')}
STREET_PALM_SKIP=[(t['x']-27.5-2,t['z']+27.5,59,633.022-(t['z']+27.5)+2) for k,t in _TOWERS.items() if k in ('T08','T09','T10')]
STREET_PALM_SKIP+=[(t['x']-27.5-2,347.012-2,59,(t['z']-27.5)-347.012+2) for k,t in _TOWERS.items() if k in ('T12','T13')]
# T15 i T16 otwierają się na X70. T19 zachowuje dojście od Z330.
STREET_PALM_SKIP += [(85,423,12,54),(85,518,12,74),(123,345,54,17)]
# Przy G1 zostaje wolny teren. Zachowaj istniejące przerwy w rzędach palm.
G1_FREE_EDGE = [(858,303,54,12.1),(1103,138,12.1,74)]
STREET_PALM_SKIP+=[(600-185,655,370,70)]
assert len(STREET_PALM_SKIP)==9,'five central towers, three outer towers, the arena'
def street_palm(x,z):
 if any(inside((x,z),r) for r in STREET_PALM_SKIP):return
 if any(inside((x,z),r) for r in G1_FREE_EDGE):return
 plant(x,z,'palm',0,'street_grass')
for x in XROAD:
 for side in (-1,1):
  for z in range(-70+STREET_PALM_JUNCTION,936,STREET_PALM_STEP):
   if min(abs(z-a) for a in ZROAD)<STREET_PALM_JUNCTION:continue
   street_palm(x+side*STREET_PALM_OFF,z)
for zr in ZROAD:
 for side in (-1,1):
  for x in range(70+STREET_PALM_JUNCTION,1131,STREET_PALM_STEP):
   if min(abs(x-a) for a in XROAD)<STREET_PALM_JUNCTION:continue
   street_palm(x,zr+side*STREET_PALM_OFF)
for x in [640,670,700,730,760]:
 for z in [115,145,175,205,225]:plant(x,z,'tree',0,'park')
# Owner 10.11 08:40: "posadź drzewa jeszcze przy apartamentach, przy hotelach, przy kasynie". The owner's city palms
# straight into the lawn around the finished plots (apartments T04-T07, Hotel Sobczak T03): a ring 6 m
# outside each plot edge, one every ~15 m, only on genuine grass (plant() checks the root disk and 10 m spacing,
# so roads, sidewalks, driveways, ramps and the existing street palms are left alone). Only the broad-trunked model is loaded in Miasto Mistrzów.
# T11 owns its perimeter, two driveways and all courtyard planting in BraxChampionsWawerFlora.
GARDEN_PLOTS=('T03','T04','T05','T06','T07')
for b in buildings:
 if b['id'] not in GARDEN_PLOTS:continue
 x0,x1,z0,z1=b['x']-b['w']/2-6,b['x']+b['w']/2+6,b['z']-b['d']/2-6,b['z']+b['d']/2+6
 n=lambda a,c:max(1,round((c-a)/15))
 for i in range(n(x0,x1)+1):
  x=x0+(x1-x0)*i/n(x0,x1)
  plant(round(x,2),z0,'palm',len(plants)%2,'plot_garden');plant(round(x,2),z1,'palm',len(plants)%2,'plot_garden')
 for j in range(1,n(z0,z1)):
  z=z0+(z1-z0)*j/n(z0,z1)
  plant(x0,round(z,2),'palm',len(plants)%2,'plot_garden');plant(x1,round(z,2),'palm',len(plants)%2,'plot_garden')
for x,z in [(850,890),(900,890),(950,890),(1000,890),(1080,890),(950,740)]:plant(x,z,'tree',0,'hotel_garden')
layout=dict(version='2.3-compact-premium-marina-curved-golden-beach',regionId='mistrzowie',sourceCommit=os.environ.get('GITHUB_SHA','local-source-uncommitted'),scaleK=K,coordinates='nominal metres; mesh positions already multiplied by K once',buildings=buildings,plots=[dict(x=x,z=z,w=w,d=d) for x,z,w,d in plots],plants=plants,berths=berths,piers=PIERS,promenade=PAVILIONS,palmBeds=[dict(x=x,z=z,w=r[2],d=r[3]) for (x,z),r in zip(PALM_BEDS+QUAY_BEDS,PALM_BED_RECTS+QUAY_BED_RECTS)],furniture=[dict(kind=k,x=x,z=z) for k,x,z in FURNITURE+QUAY_FURNITURE+LINE_FURNITURE],parkings=[dict(id=p['id'],x0=p['x0'],x1=p['x1'],z0=PARK_Z0,z1=PARK_Z1,sidewalkZ=PARK_SIDEWALK_Z,driveX0=p['driveX0'],driveX1=p['driveX1'],pathX0=p['pathX0'],pathX1=p['pathX1']) for p in PARKINGS],zones=[dict(id=z['id'],kind=z['kind'],x=z['x'],z=z['z'],w=z['w'],d=z['d'],pathX=pp[0],pathZ=pp[1],pathW=pp[2],pathD=pp[3]) for z,pp in zip(ZONES,ZONE_PATHS)],openings=[dict(x0=a,x1=b) for a,b in PROMENADE_OPENINGS],dining=[dict(x=x,z=z,w=DINING_W,d=DINING_D) for x,z in DINING],tramStops=[dict(x=x,z=z) for _,x,z,_ in TRAM_STOPS],metroStations=[dict(x=m['x'],z=m['z']) for m in METRO],busStops=[dict(x=x,z=z) for _,x,z,_ in BUS_STOPS],meshes=list(meshes.values()))
SRC.mkdir(parents=True,exist_ok=True)
(SRC/'Foundation.json').write_text(json.dumps(layout,separators=(',',':')))
# Geometric checks use the delivered vertices, not only planning rectangles.
tri=0
for m in meshes.values():
 v=np.asarray(m['positions']).reshape(-1,3);ix=np.asarray(m['triangles']).reshape(-1,3)
 cross=np.cross(v[ix[:,1]]-v[ix[:,0]],v[ix[:,2]]-v[ix[:,0]])
 assert np.isfinite(v).all() and (np.linalg.norm(cross,axis=1)>1e-7).all(),m['id']
 if m['role'] not in ('quay_wall','pontoon_side'):assert (cross[:,1]>0).all(),m['id']
 assert len(m['uv'])==len(v)*2
 tri+=len(ix)
assert len(berths)==38
assert len(PAVILIONS)==12
assert CYCLE_WIDTH==3.0
assert sum(p['kind']=='yacht' for p in berths)==15
assert sum(p['kind']=='motorboat' for p in berths)==10
assert sum(p['kind']=='jetski' for p in berths)==10
assert sum(p['kind']=='cruise_ship' for p in berths)==2
assert sum(p['kind']=='ferry' for p in berths)==1
# The port-layout module validates non-overlapping original hulls, gangways,
# the U-shaped motorboat basin, clear ferry and cruise-ship slots.
validate_port(PIERS,berths)
assert -241<shoreline(330)<-232  # middle beach ~72-78 m (owner 10.11 10:04: the 120 m desert is gone)
assert abs(beach_height(330,SHORE_BACK)-.16)<1e-6
assert beach_height(330,shoreline(330))<SEA_LEVEL
assert abs(max(max(m['positions'][0::3]) for m in meshes.values())-1200*K)<1e-5
for p in plants:
 assert zone(p['x'],p['z'])=='grass'
# Review OBJ: metre scale already baked, not used by Unity importer (axis conversion avoided).
with (REPORT/'Foundation_geometry.obj').open('w') as f:
 f.write('# Foundation geometry only, K applied once; not a premium visual preview\n')
 offset=1
 for m in meshes.values():
  f.write('o '+m['id']+'\n')
  for p in np.asarray(m['positions']).reshape(-1,3):f.write('v '+' '.join(map(str,p))+'\n')
  for face in np.asarray(m['triangles']).reshape(-1,3):f.write('f '+' '.join(str(int(i)+offset) for i in face)+'\n')
  offset+=len(m['positions'])//3
report=dict(status='STATIC_GEOMETRY_CHECKS_PASSED_UNITY_NOT_RUN',scaleK=K,meshes=len(meshes),triangles=tri,plants=len(plants),palms=sum(p['kind']=='palm' for p in plants),trees=sum(p['kind']=='tree' for p in plants),berths=len(berths),yachtBerths=15,yachts=11,freeYachtBerths=4,motorboats=10,jetskis=10,cruiseBerths=2,ferryBerths=1,checks=['finite vertices','upward nondegenerate winding','UV cardinality','38 berths with individual dock access and no hull overlap','continuous beach-water boundary with curved shallow shore and foam','existing promenade walk retained with 3m colour-mapped cycle lane and twelve inset kiosks','source-derived beach palms','K applied once','open marine fairways'],unityCompilation='NOT_RUN',visualAcceptance='NOT_RUN',deviceTest='NOT_RUN')
(REPORT/'geometry-checks.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
