"""Single, metre-based civil layout shared by terrain, transit and validation."""
X_ROADS=[70,400,800,1130]
Z_ROADS=[-70,70,330,650,935]
TRAM_CORNERS=[(400,330),(1130,330),(1130,935),(70,935),(70,650),(400,650)]
TRAM_STOPS=[('TR01',460,330,'x'),('TR02',400,500,'z'),('TR03',125,650,'x'),('TR04',70,800,'z'),('TR05',220,935,'x'),('TR06',620,935,'x'),('TR07',1130,800,'z'),('TR08',1130,510,'z'),('TR09',960,330,'x'),('TR10',650,330,'x')]
BUS_STOPS=[('U01',70,240,'z'),('U02',70,500,'z'),('U03',70,845,'z'),('U04',685,935,'x'),('U05',1130,845,'z'),('U06',1130,555,'z'),('U07',1130,180,'z'),('U08',650,70,'x'),('U09',455,70,'x'),('U10',400,594,'z'),('U11',855,650,'x'),('U12',705,330,'x'),('U13',170,-70,'x'),('U14',470,-70,'x'),('U15',780,-70,'x'),('U16',1080,-70,'x')]
# Existing city station dimensions are already world units; never multiply its root by K.
import numpy as np
K=float(np.float32(2.33)/np.float32(1.80))
PAVING_Y=.16
# Six accessible station destinations. Keep the original three stations
# exactly where the successful Champions APK placed them.
METRO=[
 dict(id='M1',name='DWORZEC',x=400,z=359,axis='x'),
 dict(id='M2',name='CENTRUM',x=765,z=545,axis='z'),
 dict(id='M3',name='ARENY / HOTELE',x=765,z=800,axis='z'),
 dict(id='M4',name='SPORT ZACHÓD',x=235,z=645,axis='z'),
 dict(id='M5',name='GALERIA WSCHODNIA',x=965,z=245,axis='x'),
 dict(id='M6',name='PLAŻA / PROMENADA',x=634.38/K,z=-130.2/K,axis='x',reverse=True),
]
# Physically continuous single route, not a claim of operating train service.
# Platform tangents match all six reused station prefabs; no level crossings.
# Order in the line: M6 -> M5 -> M1 -> M4 -> M3 -> M2.
# Authored return curve. Centre lines are in plan metres, with the track
# offset applied once by build_infrastructure. Preserve the tangent at M5.
_m6_z=-130.2/K
_mid=(245+_m6_z)*.5
_radius=(245-_m6_z)*.5
METRO_LINE_WAYPOINTS=[
 (396,_m6_z),
 *((1487/K+_radius*np.cos(t),_mid+_radius*np.sin(t))
   for t in np.linspace(-np.pi/2,np.pi/2,201)),
 # M5 gallery -> M1 dworzec: cross east-west via X800, outside G2, P1,
 # T11 and their ground/basement reservations. Avoid the prior line through
 # the underground casino garage at T11 (x=495,z=465).
 (1130,245),(800,245),(800,359),(235,359),
 # M4 west sports -> M3 and M2 north-east: all 90deg curves have
 # clearance before each actual source metro portal.
 (235,975),(765,975),(765,380),
]
METRO_ROUTE_ORDER=('M6','M5','M1','M4','M3','M2')
def station_point(m,x,z):
 u,v=(x-22.5)/K,(z-28.5)/K
 if m.get('reverse'): u,v=-u,-v
 return (m['x']+u,m['z']+v) if m['axis']=='x' else (m['x']-v,m['z']+u)
ENTRANCE_HOLES=[];ENTRANCE_PATHS=[]
for m in METRO:
 m['hallX'],m['hallZ']=m['x'],m['z']
 m['entryX'],m['entryZ']=station_point(m,66.5,34.3)
 pts=[station_point(m,x,z) for x in (66.5,76.7) for z in (32.6,36.0)]
 a,b=min(p[0] for p in pts),min(p[1] for p in pts)
 w,d=max(p[0] for p in pts)-a,max(p[1] for p in pts)-b
 ENTRANCE_HOLES.append((a,b,w,d));ENTRANCE_PATHS.append((a-3,b-3,w+6,d+6))
 # Connect the new stations to a nearby real street, not a 500m strip of
 # paving through unrelated property reservations.
 if m['id']=='M6':
  # The mirrored M6 entrance has its top landing to the east of the opening.
  # Connect that side directly to the promenade and sidewalk near U14.
  ENTRANCE_PATHS.append((a+w,-120,3.,33.))
 elif m['id']=='M4':
  ENTRANCE_PATHS.append((a-1,667,w+2,b-667+4))  # road Z650, north sidewalk
 elif m['id']=='M5':
  ENTRANCE_PATHS.append((a+w-1,b-.5,1113-(a+w-1),d+1))  # road X1130
 elif m['axis']=='x':
  ENTRANCE_PATHS.append((417,b-3,a-417+1,d+6))
 else:
  ENTRANCE_PATHS.append((a-1,b-3,783-a+1,3))
METRO_PLATFORM_Y=(-11.2+PAVING_Y*K-.15)/K
METRO_RAIL_Y=METRO_PLATFORM_Y-1.1
METRO_TRACK_OFFSET=7.6/K
TRAM_TRACK_OFFSET=3.0
GAUGE=1.435
# Ground-level approaches to the first two finished exterior plots. No paving in tree beds.
# Owner 10.11 08:36 ("tam gdzie są palmy, nie lepiej trawnik? to wejście dla ludzi, nie dla samochodu"): the A1 walk
# from the Z650 sidewalk to the doors is a 10 m pedestrian boulevard (was 30 m of paving that read as a road); lawn either side.
BUILDING_ACCESS=[(595,667,10,58),(817,805,8,20),(710,790,73,12)]
# Owner 16.11 14:50 (downtown towers, BraxChampionsWiezowce): a 6 m walk from the sidewalk to every tower door across the
# city lawn - T08/T09/T10 face road Z650 (sidewalk edge z633, plot edge z597.5), T12/T13 face road Z330 (sidewalk edge
# z347, plot edge z437.5). T09 has two doors: BRAXHORN BET (world x620.5) and the lobby (x605.5).
TOWER_WALKS=[(492,597.5,6,35.5),(602.5,597.5,6,35.5),(617.5,597.5,6,35.5),(722,597.5,6,35.5),(607,347,6,90.5),(722,347,6,90.5),(87,447,8,6),(87,552,8,6),(147,347,6,13)]
BUILDING_ACCESS+=TOWER_WALKS
# A1 side car parks are centred at world X535/X665. Their 6.4m vehicle lanes
# must cross ONLY the north sidewalk of Z650 (world z660..667). These two
# rectangles are cut out of foundation paving and replaced by graded asphalt
# meshes from the city-road surface to the arena parking level.
# 9.11 owner ("parking mały dla zawodników"): the private athletes' car park
# behind A1 gets one 6.4m driveway across the SOUTH sidewalk of Z935
# (world z918..925) at world x577.8..584.2 (A1 local x -22.2..-15.8), clear
# of reserved tram stop TR06 (x620) and bus stop U04 (x685).
A1_PARKING_ENTRANCES=[(531.8,660.0,6.4,7.0),(661.8,660.0,6.4,7.0),(577.8,918.0,6.4,7.0)]
EXTRA_CROSSINGS=[(800,815,'z')]

# Owner 10.11 15:25-15:31 ("apartamentowce mają parkingi zrobione?" -> chose "Parking naziemny"): every apartment plot
# T04-T07 gets a residents' car park beside the building (BraxChampionsApartments.Parking: 20 bays 2.5 x 4.75 m along a
# 5.8 m aisle) and a two-way drive straight to its road. Plot-local metres, front = -z, x mirrored by `side`
# (the side away from bus stops: T04 east, because bus stop U11 stands at x 852-859 on its west). The drive crosses the
# city lawn and the sidewalk; at the road its kerbs turn in 3 m arcs (ZASADA-DROGI-NAROZNIKI-ZAOKRAGLONE 10.11) and the
# city kerb is open across the mouth. Must match the C# constants (test_apartment_parking_20261110.py).
APT_PARKING={'T04':dict(x=870,z=570,yaw=180,walk=-63.2,side=-1),'T05':dict(x=1040,z=570,yaw=180,walk=-63.2,side=1),
             'T06':dict(x=870,z=450,yaw=90,walk=-53.2,side=1),'T07':dict(x=1040,z=450,yaw=270,walk=-73.2,side=1)}
import math
APT_PARK_KERB,APT_AISLE_X0,APT_AISLE_X1,APT_DRIVE_R=.25,19.0,24.8,3.0
APT_PLOT_HALF=30.0
def apt_world(p,x,z):
 """plot-local (x mirrored by side, z) -> world, Unity yaw (x cos + z sin, -x sin + z cos)."""
 x*=p['side'];a=math.radians(p['yaw']);c,s=round(math.cos(a)),round(math.sin(a))
 return (p['x']+x*c+z*s,p['z']-x*s+z*c)
def apt_rect(p,x0,x1,z0,z1):
 pts=[apt_world(p,x,z) for x in (x0,x1) for z in (z0,z1)]
 a,b=min(q[0] for q in pts),min(q[1] for q in pts)
 return (a,b,max(q[0] for q in pts)-a,max(q[1] for q in pts)-b)
APT_DRIVE_CUTS=[];APT_DRIVE_MOUTHS=[]
for _id,_p in APT_PARKING.items():
 _inner,_road=_p['walk']+.2,_p['walk']-6.8          # sidewalk inner edge / road edge (plot-local z)
 # city lawn between the plot and the sidewalk (kerbs + asphalt), then the whole sidewalk across the mouth
 APT_DRIVE_CUTS.append(apt_rect(_p,APT_AISLE_X0-APT_PARK_KERB,APT_AISLE_X1+APT_PARK_KERB,_inner,-APT_PLOT_HALF))
 APT_DRIVE_CUTS.append(apt_rect(_p,APT_AISLE_X0-APT_DRIVE_R,APT_AISLE_X1+APT_DRIVE_R,_road,_inner))
 _a,_b=apt_world(_p,APT_AISLE_X0-APT_DRIVE_R,_road),apt_world(_p,APT_AISLE_X1+APT_DRIVE_R,_road)
 APT_DRIVE_MOUTHS.append((_id,min(_a[0],_b[0]),min(_a[1],_b[1]),max(_a[0],_b[0]),max(_a[1],_b[1])))

# Owner 10.11 15:25-15:26 (Hotel Sobczak: "do teraz parkingu nie ma ... nie ma nic na później"): the B1 garage of T03
# (BraxChampionsHotelSobczakT03.Garage, 60 bays). Hotel-local rects (centre 1030,710, no rotation) opened in the
# foundation: the ramp trench beside the podium, the drop-off lane extended to the ramp, the stair + lift core under the
# pavilion. Must match the C# constants (test_hotel_garage_20261110.py).
HOTEL_CENTRE=(1030.0,710.0)
HOTEL_RAMP_WALLS=(21.9,29.5)
HOTEL_GARAGE_PORTAL_Z=.5
HOTEL_CORE_OUTER=(-29.5,-23.4,-8.3,1.1)
def _hotel_rect(x0,x1,z0,z1):
 return (HOTEL_CENTRE[0]+x0,HOTEL_CENTRE[1]+z0,x1-x0,z1-z0)
HOTEL_GARAGE_CUTS=[_hotel_rect(HOTEL_RAMP_WALLS[0],HOTEL_RAMP_WALLS[1],-30.0,HOTEL_GARAGE_PORTAL_Z),   # ramp trench
                   _hotel_rect(16.0,HOTEL_RAMP_WALLS[1]+.18,-34.18,-30.0),                            # lane + kerbs
                   _hotel_rect(*HOTEL_CORE_OUTER)]                                                    # stair + lift core

# Owner 10.11 17:15 ("Kasyno nie ma dojazdu z ulicy, już wspominałem"): both T11 drives (west from road X400 across its
# east sidewalk x 410..417, south from road Z330 across its south sidewalk z 340..347) had the city kerb running
# straight across the mouth and square corners. Now the city kerb is open over the drive plus a 3.5 m kerb arc each
# side (ZASADA-DROGI-NAROZNIKI-ZAOKRAGLONE), the corner squares are cut from the sidewalk and BraxChampionsCasinoT11
# StreetMouth builds them (asphalt fan, granite arc, sidewalk inside it). R 3.5 keeps the south mouth clear of the TR01
# zebra (dropped kerb x 482.5..487.5).
T11_MOUTH_R=3.5
T11_DRIVE_MOUTHS=[('T11_west',410.0,417.0-T11_MOUTH_R,410.0,428.0+T11_MOUTH_R),
                  ('T11_south',471.5-T11_MOUTH_R,340.0,478.5+T11_MOUTH_R,340.0)]
T11_MOUTH_CORNERS=[(410.0,417.0-T11_MOUTH_R,T11_MOUTH_R,T11_MOUTH_R),(410.0,428.0,T11_MOUTH_R,T11_MOUTH_R),
                   (471.5-T11_MOUTH_R,340.0,T11_MOUTH_R,T11_MOUTH_R),(478.5,340.0,T11_MOUTH_R,T11_MOUTH_R)]

# Owner 10.11 17:38-17:40 (rounded kerbs everywhere): the arena A1 car-park drives (two across the Z650 north sidewalk,
# the athletes' one across the Z935 south sidewalk) and the two Hotel Sobczak T03 drop-off lanes (in x 1014..1020, out
# x 1040..1046, across the Z650 north sidewalk z 660..666.8 up to the hotel's own lanes at local z -43.2) get street
# mouths like the casino: city kerb open, R 3 m arcs (BraxChampionsDriveMouth).
DRIVE_MOUTH_R=3.0
def _mouth(id,x0,x1,road_z,into):
 # (id, x0, z, x1, z) on the road edge, the city kerb open R beyond both sides; corner squares on the sidewalk side
 m=(id,x0-DRIVE_MOUTH_R,road_z,x1+DRIVE_MOUTH_R,road_z)
 zc=road_z if into>0 else road_z-DRIVE_MOUTH_R
 return m,[(x0-DRIVE_MOUTH_R,zc,DRIVE_MOUTH_R,DRIVE_MOUTH_R),(x1,zc,DRIVE_MOUTH_R,DRIVE_MOUTH_R)]
A1_DRIVE_MOUTHS=[];A1_MOUTH_CORNERS=[]
for _id,(_x,_z,_w,_d),_into in zip(('A1_west','A1_east','A1_athletes'),A1_PARKING_ENTRANCES,(1,1,-1)):
 _m,_c=_mouth(_id,_x,_x+_w,_z if _into>0 else _z+_d,_into);A1_DRIVE_MOUTHS.append(_m);A1_MOUTH_CORNERS+=_c
HOTEL_DRIVE_STRIPS=[(1014.0,660.0,6.0,6.8),(1040.0,660.0,6.0,6.8)]
HOTEL_DRIVE_MOUTHS=[];HOTEL_MOUTH_CORNERS=[]
for _id,(_x,_z,_w,_d) in zip(('T03_in','T03_out'),HOTEL_DRIVE_STRIPS):
 _m,_c=_mouth(_id,_x,_x+_w,_z,1);HOTEL_DRIVE_MOUTHS.append(_m);HOTEL_MOUTH_CORNERS+=_c
# Owner 10.11 18:31: the two public car parks behind the promenade (promenade_layout.PARKINGS) are reached across the
# south sidewalk of road Z-70 (road edge z -80, sidewalk to z -87) by the same street mouth
from promenade_layout import PARKINGS as _PARKINGS
PARKING_DRIVE_STRIPS=[(p["driveX0"],-87.0,p["driveX1"]-p["driveX0"],7.0) for p in _PARKINGS]
PARKING_DRIVE_MOUTHS=[];PARKING_MOUTH_CORNERS=[]
for _p in _PARKINGS:
 _m,_c=_mouth(_p["id"],_p["driveX0"],_p["driveX1"],-80.0,-1);PARKING_DRIVE_MOUTHS.append(_m);PARKING_MOUTH_CORNERS+=_c
DRIVE_MOUTHS=APT_DRIVE_MOUTHS+T11_DRIVE_MOUTHS+A1_DRIVE_MOUTHS+HOTEL_DRIVE_MOUTHS+PARKING_DRIVE_MOUTHS
MOUTH_CUTS=T11_MOUTH_CORNERS+A1_MOUTH_CORNERS+HOTEL_MOUTH_CORNERS+HOTEL_DRIVE_STRIPS+PARKING_MOUTH_CORNERS+PARKING_DRIVE_STRIPS
# Owner 10.11 19:18-20:12 (board "E1 CENTRUM ROZRYWKI", 19:40 "parking podziemny najlepiej", 19:40 "na taksówki przed E1"):
# E1 (BraxChampionsE1) builds its whole site - the plot, the forecourt to the Z-70 sidewalk (world z -53) and the service
# yard to the Z70 sidewalk (z 53) - plus a TAXI LAY-BY cut into the Z-70 north sidewalk (bay 3 m + kerb .18, straight
# x 517..553, S-tapers 7.94 m of R 6 m each end; the city kerb is open along it) and the B1 garage drive across the Z70
# south sidewalk (x 571..578, street mouth R 3 m). Must match the C# constants (test_e1_20261110.py).
E1_CENTRE=(530.0,-13.0)
E1_SITE=(466.0,-53.0,128.0,106.0)
E1_TAXI_X0,E1_TAXI_X1=530.0-13.0-7.94,530.0+23.0+7.94
E1_TAXI_CUT=(E1_TAXI_X0,-60.0,E1_TAXI_X1-E1_TAXI_X0,3.18)
E1_TAXI_MOUTH=('E1_taxi',E1_TAXI_X0,-60.0,E1_TAXI_X1,-60.0)
E1_GARAGE_DRIVE=(571.0,53.0,7.0,7.0)
E1_GARAGE_MOUTH,E1_GARAGE_CORNERS=_mouth('E1_garage',571.0,578.0,60.0,-1)
DRIVE_MOUTHS=DRIVE_MOUTHS+[E1_TAXI_MOUTH,E1_GARAGE_MOUTH]
MOUTH_CUTS=MOUTH_CUTS+[E1_SITE,E1_TAXI_CUT,E1_GARAGE_DRIVE]+E1_GARAGE_CORNERS
# Owner 11.11 12:56 (board "D2 DWORZEC KOLEJOWO-AUTOBUSOWY": plot 160 x 110 m, building 80 x 36 m, platforms 2 x 260 m,
# bus terminal 8 stands, parking 140, TAXI 6, Kiss&Ride 4) and 13:08-13:09 ("tory ... żeby za miasto uciekały", "ulic nie
# trzeba było zmieniać, albo jakiś wiadukt", the plan D2_plan_tory.png): the station (BraxChampionsD2) builds its whole site
# in the south part of the block X70..X400 / Z70..Z330 (the register's D1 / DB reservations): world x 95..375, z 87 (the Z70
# north sidewalk) .. 204; the railway runs on a viaduct along world z 186.5 (rail +6.5 m) west over road X70 (steel arch,
# clearance 5.25 m: the street and its trees untouched) out of the region into a tunnel. Street mouths across the Z70 north
# sidewalk (road edge z 80): the one-way loop (in west, out east), the car park's two-way drive, the bus drives in / out.
# Must match the C# constants (BraxChampionsD2, test_d2_20261111.py).
D2_CENTRE=(235.0,135.0)
D2_SITE=(95.0,87.0,280.0,117.0)
D2_MOUTHS_X=[('D2_in',173.0,180.0),('D2_out',290.0,297.0),('D2_park',108.5,115.5),('D2_bus_in',344.0,351.0),('D2_bus_out',360.0,367.0)]
D2_DRIVE_STRIPS=[(_x0,80.0,_x1-_x0,7.0) for _,_x0,_x1 in D2_MOUTHS_X]
D2_DRIVE_MOUTHS=[];D2_MOUTH_CORNERS=[]
for _id,_x0,_x1 in D2_MOUTHS_X:
 _m,_c=_mouth(_id,_x0,_x1,80.0,1);D2_DRIVE_MOUTHS.append(_m);D2_MOUTH_CORNERS+=_c
DRIVE_MOUTHS=DRIVE_MOUTHS+D2_DRIVE_MOUTHS
MOUTH_CUTS=MOUTH_CUTS+[D2_SITE]+D2_DRIVE_STRIPS+D2_MOUTH_CORNERS
# the railway corridor (world): rail top, track centre line z, the bridge over X70, the region edge, the tunnel portal
D2_RAIL_TOP=6.5
D2_LINE_Z=186.5
D2_BRIDGE_X=(49.0,93.0)
D2_PORTAL_X=-185.0

# Owner 11.11 16:33 (board "G1 GALERIA GŁÓWNA + KINO": 170 x 110 x 24 m, 2 storeys, grid 10 x 10, facade module 5 m,
# main square >= 8000 m2, 600-800 parking spaces, taxi / drop-off, deliveries at the back / side; 16:33-16:36 "kino ...
# funkcjonalne, żeby leciały nasze filmy ... recepcja ... wybór repertuaru", "galerię na gotowo ... zadbaj o detale"): the
# gallery (BraxChampionsG1) builds its whole site in the block X800..X1130 / Z70..Z330 round the register's G1 plot
# (centre 940,175), leaving T14 to the showroom and two open lawns to the foundation. The front (main entrances, the square with
# the M5 metro entrance and the tram stop TR09) faces north to road Z330; car parks west (with a deck) and south, the
# delivery yard south-east, the taxi / drop-off lay-by north-west. Street mouths: three across the Z70 north sidewalk
# (road edge z 80; the west and east car-park drives, the delivery drive), two across the X800 east sidewalk (road edge
# x 810; the west car park, the drop-off). Must match the C# constants (BraxChampionsG1, test_g1_20261111.py).
G1_CENTRE=(940.0,175.0)
G1_SITE_RECTS=[(817.0,87.0,233.0,168.0),(1050.0,87.0,63.0,51.0),(1050.0,212.0,63.0,43.0),(910.0,255.0,105.0,58.0),(817.0,255.0,43.0,58.0)]
G1_MOUTHS_Z70=[('G1_park_w',862.0,869.0),('G1_park_e',960.0,967.0),('G1_dostawy',1062.0,1070.0)]
G1_MOUTHS_X800=[('G1_west',175.0,182.0),('G1_taxi',270.0,277.0)]
G1_DRIVE_STRIPS=[(_x0,80.0,_x1-_x0,7.0) for _,_x0,_x1 in G1_MOUTHS_Z70]+[(810.0,_z0,7.0,_z1-_z0) for _,_z0,_z1 in G1_MOUTHS_X800]
G1_DRIVE_MOUTHS=[];G1_MOUTH_CORNERS=[]
for _id,_x0,_x1 in G1_MOUTHS_Z70:
 _m,_c=_mouth(_id,_x0,_x1,80.0,1);G1_DRIVE_MOUTHS.append(_m);G1_MOUTH_CORNERS+=_c
for _id,_z0,_z1 in G1_MOUTHS_X800:
 G1_DRIVE_MOUTHS.append((_id,810.0,_z0-DRIVE_MOUTH_R,810.0,_z1+DRIVE_MOUTH_R))
 G1_MOUTH_CORNERS+=[(810.0,_z0-DRIVE_MOUTH_R,DRIVE_MOUTH_R,DRIVE_MOUTH_R),(810.0,_z1,DRIVE_MOUTH_R,DRIVE_MOUTH_R)]
DRIVE_MOUTHS=DRIVE_MOUTHS+G1_DRIVE_MOUTHS
MOUTH_CUTS=MOUTH_CUTS+G1_SITE_RECTS+G1_DRIVE_STRIPS+G1_MOUTH_CORNERS

# Owner 17.11 ("Na wzgórzu jedna, druga mała wyspa z willą. Trzecia gdzieś tam"): the villas' private roads leave the city by
# street mouths like the casino's (city kerb open, R 3 m arcs, BraxChampionsDriveMouth) - WILLA 1 (the hill north of A1)
# across the Z935 north sidewalk (road edge z 945) at x 597..604 and on through the grass to the region's edge (z 1000);
# WILLA 3 (the seafront east of the promenade) across the X1130 east sidewalk (road edge x 1140) at z 0..7 and on through
# the grass to the region's edge (x 1200). WILLA 2 is on the island: no road. BraxChampionsWilleDzialki lays the drives and
# the roads over these cuts. Must match the C# (BraxChampionsWilleDzialki.Mouth, test_wille_dzialki_20261117.py).
WILLE_MOUTH_HILL=('WILLA1',597.0,604.0)
WILLE_MOUTH_SHORE=('WILLA3',0.0,7.0)
WILLE_DRIVE_STRIPS=[(597.0,945.0,7.0,7.0),(597.0,952.0,7.0,48.0),(1140.0,0.0,7.0,7.0),(1147.0,0.0,53.0,7.0)]
_m,_c=_mouth('WILLA1',597.0,604.0,945.0,1)
WILLE_DRIVE_MOUTHS=[_m,('WILLA3',1140.0,0.0-DRIVE_MOUTH_R,1140.0,7.0+DRIVE_MOUTH_R)]
WILLE_MOUTH_CORNERS=_c+[(1140.0,0.0-DRIVE_MOUTH_R,DRIVE_MOUTH_R,DRIVE_MOUTH_R),(1140.0,7.0,DRIVE_MOUTH_R,DRIVE_MOUTH_R)]
DRIVE_MOUTHS=DRIVE_MOUTHS+WILLE_DRIVE_MOUTHS
MOUTH_CUTS=MOUTH_CUTS+WILLE_DRIVE_STRIPS+WILLE_MOUTH_CORNERS

# Owner 30.11.2026 01:03 / 01:49 (the quad track: "Nie można wjechać, jest blokada … nie jest droga poprowadzona", "Ma być
# dojazd zrobiony z ulicy, idealny"): the track's asphalt road leaves the city at its north-west junction (road X70 x road
# Z935) straight on from road Z935 - across the X70 west sidewalk (road edge x 60, the walk to x 53) at z 925..932 by a
# dedicated street mouth (city kerb open, R 6 m arcs, BraxChampionsDriveMouth), then through the city's grass to the
# region's edge (x 0) and on up into the site (BraxChampionsTorKladow.DrogaZ / DrogaPol / DrogaX1: must match, the test
# test_tor_wjazd_parking_20261130.py).
TOR_R=6.0
TOR_MOUTH=('TOR_KLADOW',925.0,932.0)
TOR_DRIVE_STRIPS=[(53.0,925.0,7.0,7.0),(0.0,925.0,53.0,7.0)]
TOR_DRIVE_MOUTHS=[('TOR_KLADOW',60.0,925.0-TOR_R,60.0,932.0+TOR_R)]
TOR_MOUTH_CORNERS=[(60.0-TOR_R,925.0-TOR_R,TOR_R,TOR_R),(60.0-TOR_R,932.0,TOR_R,TOR_R)]
DRIVE_MOUTHS=DRIVE_MOUTHS+TOR_DRIVE_MOUTHS
MOUTH_CUTS=MOUTH_CUTS+TOR_DRIVE_STRIPS+TOR_MOUTH_CORNERS

# Owner 30.11 01:35 ("salon samochodowy Braxhorn Auto Premium piętrowy"): the showroom on the corner of roads X1130 / Z330, east
# of the gallery's square - the tower plot T14 and the lawn to both sidewalks (BraxChampionsSalonAuto lays all its ground: the
# foundation lays nothing there, the street palms of that stretch stand in its planters). Its customers' car park is entered
# straight from road Z330 across the south sidewalk (road edge z 320) into its 6.6 m aisle x 1021.6..1028.2. Must match the C#
# (BraxChampionsSalonAuto.X0/X1/Z0/Z1, AisleX0/AisleX1, RoadZEdge; test_salon_auto_20261130.py).
SALON_SITE=(1015.0,255.0,98.0,58.0)
SALON_DRIVE_STRIPS=[(1021.6,313.0,6.6,7.0)]
_m,_c=_mouth('SALON_AUTO',1021.6,1028.2,320.0,-1)
SALON_DRIVE_MOUTHS=[_m];SALON_MOUTH_CORNERS=_c
DRIVE_MOUTHS=DRIVE_MOUTHS+SALON_DRIVE_MOUTHS
MOUTH_CUTS=MOUTH_CUTS+[SALON_SITE]+SALON_DRIVE_STRIPS+SALON_MOUTH_CORNERS
# Osobny wyjazd i powrót szofera Imperial przez południowy chodnik Z330.
# Osie i szerokość muszą odpowiadać BraxImperialTrasa i WystawaPrestige.
for _id,_x in (('IMPERIAL_OUT',1062.9),('IMPERIAL_IN',1095.4)):
 _m,_c=_mouth(_id,_x-4.2,_x+4.2,320.0,-1)
 DRIVE_MOUTHS=DRIVE_MOUTHS+[_m]
 MOUTH_CUTS=MOUTH_CUTS+[(_x-4.2,313.0,8.4,7.0)]+_c

# Owner 1.12.2026 03:56 (his plan PULS_plan_budowy_Unity.pdf and his board; "plan budowy dyskoteki masz ... dyskotekę rób"):
# the discotheque PULS, a building of its own 60 x 48 m (his plan 40 x 32 units x 1.5 since 04:51 "za mały ten budynek") - on the free land east of the aquapark at the corner of roads Z70
# and X800 (BraxChampionsPuls lays all its ground: the foundation lays nothing there). Its front faces road Z70; the
# guests' car park east of it is entered straight from road Z70 across the north sidewalk (road edge z 80) into its 6 m
# aisle x 764..770. Must match the C# (BraxChampionsPuls.X0/X1/Z0/Z1, AisleX0/AisleX1, RoadZEdge; test_puls_20261201.py).
PULS_SITE=(683.0,87.0,100.0,78.0)
PULS_DRIVE_STRIPS=[(764.0,80.0,6.0,7.0)]
_m,_c=_mouth('PULS',764.0,770.0,80.0,1)   # (owner 1.12 04:51 'za mały ten budynek': 60 x 48 m, the car park's aisle moved east)
PULS_DRIVE_MOUTHS=[_m];PULS_MOUTH_CORNERS=_c
# (the site is cut out of the foundation and its mouth opened only once the discotheque is in the world -
# BraxChampionsPuls.WSwiecie; until then the land stays the city's lawn)
PULS_W_SWIECIE=True    # (owner 2.12 03:24 "dyskotekę do końca ... dopiero potem możesz bolid puścić", 04:47 "puszczaj": in the world)
if PULS_W_SWIECIE:
 DRIVE_MOUTHS=DRIVE_MOUTHS+PULS_DRIVE_MOUTHS
 MOUTH_CUTS=MOUTH_CUTS+[PULS_SITE]+PULS_DRIVE_STRIPS+PULS_MOUTH_CORNERS

# Owner 7.12.2026 17:56-18:03 ("te wszystkie domki ... masz z osiedla przenieść do miasta mistrzów ... osiedle będzie
# nieaktualne", "ten park ... jest zajebisty ... najpierw zrób na park miejsce, żeby nie był gdzieś z tyłu", the map
# plan_przenosin.png: "No, pasuje"): the estate's Park Centralny (228 x 48 m, built by the estate's own generator in its
# own metres - NOT multiplied by K) stands in the station's block, between the station D2 and road Z330, its three gates
# on the south sidewalk of Z330 (z 313). The site in plan units: 228.1 x 50.6 m of the world / K. BraxChampionsParkCentralny
# lays all its ground: the foundation lays nothing there. The plan's plot G2 (GALERIA MIEJSKA, never built: a paved base
# 0.25 under the lawn) lay under the park's south fence and gate - no base there any more, lawn (PARK_REPLACES).
# Must match the C# (BraxChampionsParkCentralny.SiteX0/SiteZ0/SiteW/SiteD; test_park_centralny_20261207.py).
PARK_SITE=(146.9,273.9,176.2,39.1)
PARK_REPLACES=('G2',)
MOUTH_CUTS=MOUTH_CUTS+[PARK_SITE]
# Owner 8.12.2026 21:40-21:43 ("Tu jak jest dworzec ... tam ma być las. Takie drzewa jak się na stajnie jedzie", "tą wolną
# działkę możesz usunąć już. Zrobić tam las kompletnie", "park ma być ... między parkiem a dworcem ma być las", "ma być wyjście
# z parku na dworzec, mają być ścieżki i gdzieś zrób miejsce na ustawki"): THE FOREST between the station D2 (its site ends at
# z 204) and Park Centralny (from z 273.9), the whole block's width between the sidewalks of X70 and X400 - the quad track's
# pines and firs (BraxChampionsLasDworca: its ground, paths, the clearing). The plan's plot DB (TERMINAL AUTOBUSÓW, never
# built) lay there: no base any more (LAS_DWORCA_REPLACES). Must match the C# (BraxChampionsLasDworca.X0/Z0/X1/Z1).
LAS_DWORCA_SITE=(87.0,204.0,296.0,69.9)
LAS_DWORCA_REPLACES=('DB',)
MOUTH_CUTS=MOUTH_CUTS+[LAS_DWORCA_SITE]

# Owner 7.12.2026 17:56-18:05 ("te wszystkie domki ... z osiedla przenieść", "z tyłu gdzieś domki ... nie w środku", "trzeba
# poprowadzić drogi też do nich", "zrób dojazd i teren zrób ... tylko perfekcyjnie zrób drogi"): OSIEDLE PÓŁNOC, the estate's
# Tylko Północ. Każdy z dwóch pasów ma 1,5 szerokości osobówki TAXI BX 10005.
# Krawężnik, pas zieleni i chodnik mają wymiary świata. Otwór zjazdu ma dodatkowo obrzeża.
OSIEDLE_POLNOC_X=980.0
POLNOC_PAS=1.5*2.13
_j=POLNOC_PAS+.25;_u=POLNOC_PAS+(.2+.7+2.3)/K
OSIEDLE_POLNOC_STRIPS=[(OSIEDLE_POLNOC_X-_j,945.0,2*_j,7.0),(OSIEDLE_POLNOC_X-_u,952.0,2*_u,48.0)]
_m,_c=_mouth('OSIEDLE_POLNOC',OSIEDLE_POLNOC_X-_j,OSIEDLE_POLNOC_X+_j,945.0,1)
OSIEDLE_POLNOC_MOUTHS=[_m];OSIEDLE_POLNOC_CORNERS=_c
DRIVE_MOUTHS=DRIVE_MOUTHS+OSIEDLE_POLNOC_MOUTHS
MOUTH_CUTS=MOUTH_CUTS+OSIEDLE_POLNOC_STRIPS+OSIEDLE_POLNOC_CORNERS

# Owner 7.12.2026 17:56-18:56 ("stację benzynową z myjnią trzeba przenieść", "na środku tam daje arenę tą drugą i stację
# benzynową daje z myjnią", "Zrób to, co masz. Stację ..."): the estate's petrol station with its car wash on the north
# side of road Z330, under the plot of Arena 2 (BraxChampionsStacjaPaliw; the plan's plot T20, never built, is under it -
# no sunken base there any more, STACJA_REPLACES). Its plot 50 x 38.6 m of the world (/ K here), turned half a turn: its
# front on the sidewalk's far edge (z 347). Two street mouths in Z330's north kerb: the way in at the east (the estate's
# x -29.5..-23), the way out at the west (x 4.5..11) - each the 6.5 m driveway between the mouth's 0.25 edging stones.
# Must match the C# (BraxChampionsStacjaPaliw.SrodekX / Zjazd / Dzialka; test_stacja_paliw_20261207.py).
STACJA_X=275.0
STACJA_REPLACES=('T20',)
STACJA_SITE=(STACJA_X-25.0/K,347.0,50.0/K,38.6/K)
_sp=STACJA_X*K-12.0                                   # the world x of the estate's x 0 (the plot's middle is the estate's x -12)
_sh=3.25/K+.25
_si=(_sp+26.25)/K;_so=(_sp-7.75)/K                    # the way in, the way out (plan x of their middles)
STACJA_STRIPS=[(_si-_sh,340.0,2*_sh,7.0),(_so-_sh,340.0,2*_sh,7.0)]
_m1,_c1=_mouth('STACJA_WJAZD',_si-_sh,_si+_sh,340.0,1)
_m2,_c2=_mouth('STACJA_WYJAZD',_so-_sh,_so+_sh,340.0,1)
STACJA_MOUTHS=[_m1,_m2];STACJA_CORNERS=_c1+_c2
DRIVE_MOUTHS=DRIVE_MOUTHS+STACJA_MOUTHS
MOUTH_CUTS=MOUTH_CUTS+[STACJA_SITE]+STACJA_STRIPS+STACJA_CORNERS



# Owner 7.12.2026 17:59-20:12 ("dom rodziny Wawer tak samo przenieść ... bez działki ... działkę zaplanować nową", "gdzieś tam
# na wzgórzu", "przy drodze samej, bez podwórka, bez ogrodzenia?"): the family's house on a hill of its own north of road Z935
# (BraxChampionsDomWawerow). The way in: a street mouth in Z935's north kerb at x 300 - a 5 m drive (world metres, / K here)
# between the mouth's 0.25 edging stones - and the drive's strip across the city's lawn to the region's edge: the foundation
# lays nothing in those two. Must match the C# (BraxChampionsDomWawerow.DojazdX / PolWjazdu; test_dom_wawerow_20261207.py).
DOM_WAWEROW_X=300.0
_w=2.5/K+.25
DOM_WAWEROW_STRIPS=[(DOM_WAWEROW_X-_w,945.0,2*_w,7.0),(DOM_WAWEROW_X-_w,952.0,2*_w,48.0)]
_m,_c=_mouth('DOM_WAWEROW',DOM_WAWEROW_X-_w,DOM_WAWEROW_X+_w,945.0,1)
DOM_WAWEROW_MOUTHS=[_m];DOM_WAWEROW_CORNERS=_c
DRIVE_MOUTHS=DRIVE_MOUTHS+DOM_WAWEROW_MOUTHS
MOUTH_CUTS=MOUTH_CUTS+DOM_WAWEROW_STRIPS+DOM_WAWEROW_CORNERS

# Owner 7.12 ("Na środku tam daje arenę tą drugą", "trochę bardziej premium"; 18:03 "Tam są 2 salki bokserskie na osiedlu
# ... To może 2 weźmiemy ... Jedną gdzieś w drugim końcu miasta"): the estate's fight hall (the octagon) as ARENA 2 on the
# plan's plot A2 and its boxing hall twice (BraxChampionsHale: the estate's interiors, a new shell each). A boxing hall is
# 39.64 x 29.64 m inside, walls 0.4 m; its paved plot: 4 m either side, 3 m behind, a forecourt before the doors. Metres of
# the world / K here. The plots (and Arena 2's avenue from Z330's north sidewalk) are cut out of the foundation; plot A2
# gets no sunken base any more (ARENA2_REPLACES). The block the owner keeps free (x 87..383, z 667..918) is not touched.
HALA_W=105.82-66.18;HALA_D=78.82-49.18;HALA_SCIANA=0.4;HALA_BOK=4.0;HALA_TYL=3.0
def _hala_plac(front):return (HALA_W+2*HALA_SCIANA+2*HALA_BOK,HALA_TYL+HALA_D+2*HALA_SCIANA+front)
ARENA2_W=80.0;ARENA2_D=60.0
ARENA2_X=244.0;ARENA2_FRONT_Z=455.0;ARENA2_PLAC=10.0;ARENA2_ALEJA_POL=7.0
_w=ARENA2_W+2*(HALA_SCIANA+HALA_BOK)
_d=ARENA2_D+HALA_TYL+2*HALA_SCIANA+ARENA2_PLAC
ARENA2_SITE=(ARENA2_X-_w/2/K,ARENA2_FRONT_Z-ARENA2_PLAC/K,_w/K,_d/K)
ARENA2_ALEJA=(ARENA2_X-ARENA2_ALEJA_POL/K,347.0,2*ARENA2_ALEJA_POL/K,ARENA2_FRONT_Z-ARENA2_PLAC/K-347.0)
ARENA2_REPLACES=('A2',)
BOKS_PLAC=6.0
_w,_d=_hala_plac(BOKS_PLAC)
BOKS1_Z=765.0;BOKS1_SITE=(1113.0-_d/K,BOKS1_Z-_w/2/K,_d/K,_w/K)          # on X1130's west sidewalk, doors east
MMA_X=235.0;MMA_SITE=(MMA_X-_w/2/K,53.0-_d/K,_w/K,_d/K)            # on Z70's south sidewalk, doors north
HALE_SITES=[ARENA2_SITE,ARENA2_ALEJA,BOKS1_SITE,MMA_SITE]
MOUTH_CUTS=MOUTH_CUTS+HALE_SITES

# Owner 7.12 21:51 ("Dlaczego do hali nie ma podjazdu ani parkingu? To trzeba zrobić."): a car park along one side of each
# A2 and MMA (23.2 Unity units, 8.6 central lane) and a street mouth across the sidewalk into its lane - Arena 2 from
# Z330's north kerb by a 6 m road west of the avenue (east of plot T19; clear of the petrol station's mouths), boxing hall 1 from X1130's
# west kerb, boxing hall 2 from Z70's south kerb. Must match the C# (BraxChampionsHale.Parking* / *Wjazd* / DrogaAreny;
# test_hale_z_osiedla_20261207.py).
HALA_PARKING=23.2;HALA_JEZDNIA=8.6
_b1pw=16./K;_b1ph=3./K+.25
_pw=HALA_PARKING/K;_ph=HALA_JEZDNIA/2/K+.25
ARENA2_PARKING=(ARENA2_SITE[0]-_pw,ARENA2_SITE[1],_pw,ARENA2_SITE[3])
ARENA2_WJAZD_X=ARENA2_PARKING[0]+_pw/2
ARENA2_DROGA=(ARENA2_WJAZD_X-_ph,347.0,2*_ph,ARENA2_SITE[1]-347.0)
BOKS1_PARKING=(BOKS1_SITE[0],BOKS1_SITE[1]-_b1pw,BOKS1_SITE[2],_b1pw)
BOKS1_WJAZD_Z=BOKS1_PARKING[1]+_b1pw/2
MMA_PARKING=(MMA_SITE[0]+MMA_SITE[2],MMA_SITE[1],_pw,MMA_SITE[3])
MMA_WJAZD_X=MMA_PARKING[0]+_pw/2
HALE_STRIPS=[(ARENA2_WJAZD_X-_ph,340.0,2*_ph,7.0),(1113.0,BOKS1_WJAZD_Z-_b1ph,7.0,2*_b1ph),(MMA_WJAZD_X-_ph,53.0,2*_ph,7.0)]
_m1,_c1=_mouth('HALA_ARENA2',ARENA2_WJAZD_X-_ph,ARENA2_WJAZD_X+_ph,340.0,1)
_m3,_c3=_mouth('HALA_MMA',MMA_WJAZD_X-_ph,MMA_WJAZD_X+_ph,60.0,-1)
_m2=('HALA_BOKS1',1120.0,BOKS1_WJAZD_Z-_b1ph-DRIVE_MOUTH_R,1120.0,BOKS1_WJAZD_Z+_b1ph+DRIVE_MOUTH_R)
_c2=[(1120.0-DRIVE_MOUTH_R,BOKS1_WJAZD_Z-_b1ph-DRIVE_MOUTH_R,DRIVE_MOUTH_R,DRIVE_MOUTH_R),(1120.0-DRIVE_MOUTH_R,BOKS1_WJAZD_Z+_b1ph,DRIVE_MOUTH_R,DRIVE_MOUTH_R)]
HALE_PARKINGI=[ARENA2_PARKING,ARENA2_DROGA,BOKS1_PARKING,MMA_PARKING]
HALE_MOUTHS=[_m1,_m2,_m3];HALE_CORNERS=_c1+_c2+_c3
DRIVE_MOUTHS=DRIVE_MOUTHS+HALE_MOUTHS
MOUTH_CUTS=MOUTH_CUTS+HALE_PARKINGI+HALE_STRIPS+HALE_CORNERS
# BOKS1. Oryginalny BOKS1_SITE nadal wyznacza parking i zjazd.
# Dwa rozłączne pasy dopełniają jego wycięcie do 49 x 60.
BOKS1_OBRYS=(1064.0,BOKS1_SITE[1],49.0,60.0)
BOKS1_DODATKI=[(1064.0,BOKS1_SITE[1],BOKS1_SITE[0]-1064.0,60.0),
               (BOKS1_SITE[0],BOKS1_SITE[1]+BOKS1_SITE[3],BOKS1_SITE[2],60.0-BOKS1_SITE[3])]
# Oryginalna oś zjazdu pozostaje na miejscu. Nawierzchnia rośnie tylko w stronę -Z.
BOKS1_PARK17=(BOKS1_SITE[0],BOKS1_SITE[1]-17.,BOKS1_SITE[2],17.)
BOKS1_PAS=(BOKS1_PARK17[0],BOKS1_PARK17[1],BOKS1_PARK17[2],17.-_b1pw)
MOUTH_CUTS=MOUTH_CUTS+BOKS1_DODATKI+[BOKS1_PAS]

# Owner 8.12.2026 22:03-22:10 ("Ten hotel Braxton ... Za dużo tych hoteli", "Usuń hotel", "Bank" with his picture of a bank):
# THE BANK BRAXHORN WITH ITS EXCHANGE OFFICE on the plot of the removed T01 HOTEL BRAXHORN shell (x 825..945, z 760..870):
# the bank's forecourt, building and lawn lay their own ground over the whole plot (BraxChampionsBank) - no plot base under
# it any more (BANK_REPLACES). Its front faces road X800 and the zebra to the arena (EXTRA_CROSSINGS 800,815) over the
# existing access path (BUILDING_ACCESS 817,805). Must match the C# (BraxChampionsBank.SiteX0/SiteZ0/SiteX1/SiteZ1).
BANK_SITE=(825.0,760.0,120.0,110.0)
BANK_REPLACES=('T01',)
MOUTH_CUTS=MOUTH_CUTS+[BANK_SITE]

# Owner 8.12.2026 22:23 ("Pod mostem kolejowym też mogło by być miejsce na ustawki fajne"), 22:44-22:45 ("ustawki są bez
# kibiców ... tajne", "Ma to być realistycznie", "nie przesadzać") and 9.12 04:24 ("Takiej jakości wymagam wszędzie"): THE
# PLACE UNDER THE RAILWAY VIADUCT west of road X70 - from the viaduct pier's face (x 25.1) to the bridge's west pier's face
# (x 47.9), under the box girder (its soffit 5 m up), the line's axis z 186.5: bare earth under the deck (no rain reaches it),
# a ring of worn grass, the lawn beyond; Poly Haven props; one lamp on the pier. Cut out of the foundation:
# BraxChampionsPodMostem lays its ground (the city's grass at the edges). Must match the C# (BraxChampionsPodMostem.X0/Z0/X1/Z1).
POD_MOSTEM_SITE=(25.1,177.0,22.8,19.0)
MOUTH_CUTS=MOUTH_CUTS+[POD_MOSTEM_SITE]


# Sześć niezależnych posesji nad morzem. Droga Nabrzeża i Północ bez zmian.
from wille_x1130 import wykroje
DRIVE_MOUTHS, MOUTH_CUTS = wykroje(DRIVE_MOUTHS, MOUTH_CUTS)

# MM127. Chodniki osiedla kończą się na krawędzi ciągów miejskich.
# Wjazd przecina zachodni chodnik X800 między dwiema palmami.
RS_DOMY = [('Perla', 676, -15), ('Onice', 723, -15), ('Ravello', 698, 16), ('Sora', 745, 16)]
# Wycięcia gruntu są rozłączne. Pas X710 kończy się na każdym chodniku
# poprzecznym. Dojścia do budynków dochodzą do krawędzi pasów Z0 i Z30.
RS_PASY = [(645, 0, 128, 10), (645, 30, 128, 10), (645, 10, 13, 20),
           (760, 10, 13, 20), (773, 0, 10, 10), (708.8, -53, 2.4, 53),
           (708.8, 10, 2.4, 20), (708.8, 40, 2.4, 13)]
RS_TEREN = RS_PASY + [(x-10, z-5.5, 20, (0 if z < 0 else 30) - (z-5.5)) for _, x, z in RS_DOMY]
# Dwie zatoki po 2 miejsca 3,1 x 5,6 m. Chodnik przechodzi za zaparkowanymi autami.
RS_ZATOKI = [(690, 0), (674, 30)]
RS_TEREN += [(x-1.8, z-7.6, 9.8, 7.6) for x, z in RS_ZATOKI]
RS_WJAZD = [(783, 1.75, 7, 6.5), (787, -1.25, 3, 3), (787, 8.25, 3, 3)]
DRIVE_MOUTHS = DRIVE_MOUTHS + [('RS_X800', 790., -1.25, 790., 11.25)]
MOUTH_CUTS = MOUTH_CUTS + RS_TEREN + RS_WJAZD

# Oryginalny komisariat MM127. X = 358 - y, Z = 425 + x. Model kończy się na
# X383, czyli na skraju chodnika. Przy dojściu Z422..428 krawężnik zostaje.
POLICJA_SITE = (287., 387., 88., 136.)
POL_X400_WALK = (375., 422., 8., 6.)
POL_X400_DRIVES = [('POL_X400_A', 400., 410.), ('POL_X400_B', 441., 449.),
                   ('POL_X400_H4_IN', 460., 470.), ('POL_X400_H4_OUT', 500., 510.)]
POL_X400_CUTS = [POLICJA_SITE, POL_X400_WALK]
POL_X400_MOUTHS = []
for _id, _z0, _z1 in POL_X400_DRIVES:
 # Przedłużenie asfaltu modelu (8 m) i zjazd przez chodnik (7 m).
 # Kwadraty przy jezdni wypełnia BraxChampionsDriveMouth, promień 3 m.
 POL_X400_CUTS.extend([(375., _z0, 15., _z1-_z0),
                       (387., _z0-3., 3., 3.), (387., _z1, 3., 3.)])
 POL_X400_MOUTHS.append((_id, 390., _z0-3., 390., _z1+3.))
MOUTH_CUTS += POL_X400_CUTS
DRIVE_MOUTHS += POL_X400_MOUTHS

# Oryginalny szpital MM127. X = 285 - x, Z = 598 - y. Zjazdy łączą
# końce jezdni z Blendera z Z650 i X400. U10 stoi za wylotem dla karetek.
SZPITAL_SITE = (213., 535., 152., 88.)
SZP_Z650_WALK = (281.2, 623., 7.6, 10.)
SZP_Z650_DRIVES = [('SZP_Z650_A', 221., 229.), ('SZP_Z650_B', 241., 249.),
                   ('SZP_Z650_C', 261., 269.), ('SZP_Z650_D', 301., 309.),
                   ('SZP_Z650_SOR', 340., 350.)]
SZP_X400_DRIVE = ('SZP_X400_SOR', 560., 570.)
SZP_CUTS = [SZPITAL_SITE, SZP_Z650_WALK, (365., 560., 25., 10.),
            (387., 557., 3., 3.), (387., 570., 3., 3.)]
SZP_MOUTHS = [(SZP_X400_DRIVE[0], 390., 557., 390., 573.)]
for _id, _x0, _x1 in SZP_Z650_DRIVES:
 _m, _c = _mouth(_id, _x0, _x1, 640., -1)
 SZP_CUTS.extend([(_x0, 623., _x1-_x0, 17.)] + _c)
 SZP_MOUTHS.append(_m)
MOUTH_CUTS += SZP_CUTS
DRIVE_MOUTHS += SZP_MOUTHS
