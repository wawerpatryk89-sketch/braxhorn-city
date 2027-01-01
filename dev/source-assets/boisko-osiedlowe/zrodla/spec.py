"""Jedno zrodlo wymiarow. Uklad Unity, lokalny: +X wschod, +Y gora, +Z ulica. 1 = 1 m."""
from shapely.geometry import box, Polygon, Point, LineString, MultiPolygon
from shapely.ops import unary_union, polygonize
import shapely, math

ORIGIN=(1234.0,0.2071,746.0)
PLOT=(-44.0,-42.0,44.0,42.0)          # x0,z0,x1,z1
CZ=5.0; L=64.0; W=42.0; LW=0.10       # boisko
PX=L/2; PZ0=CZ-W/2; PZ1=CZ+W/2
TURF=(-35.2,-19.2,35.2,29.2)          # wybieg 3,2 m
PAD=(-35.3,-19.5,35.3,29.5)
DR_S=(-35.2,-19.4,35.2,-19.2); DR_N=(-35.2,29.2,35.2,29.4)
ROLL=4.0
PAV=(-11.0,-40.0,11.0,-31.0)
PAV_FLOOR=0.015; WALL_H=2.95; ROOF_T=0.40
ROOF=(-11.3,-40.3,11.3,-29.4)
FENCE=41.0; FENCE_H=2.05
GATE_STREET=(-14.65,-13.35); GATE_PARK=(-14.65,-13.35); GATE_SERV=(36.1,40.3)
CATCH_X=35.55; CATCH_H=6.0
MASTS=[(-24,35),(0,35),(24,35),(-24,-25),(0,-25),(24,-25)]; MAST_H=12.0
STAND_X=5.75; STAND_Z=31.6; ROW_D=0.85; DECKS=(0.45,0.85,1.25)
DUG_C=11.5; DUG_L=5.0; DUG_F=-19.75; DUG_B=-21.25
SUB=(3.0,9.0)
RAIL_Z=29.62; RAIL_GAP=(-15.0,-13.0); RAIL_END=31.0
GOAL_W=5.0; GOAL_H=2.0; POST_R=0.05; GOAL_D=1.5
BALL_R=0.11
PA_D=10.0; PA_W=GOAL_W+2*PA_D; GA_D=4.0; GA_W=GOAL_W+2*GA_D; PEN=8.0; CR=6.0; CORNER=1.0

def R(t): return box(t[0],t[1],t[2],t[3])

PAVING_PARTS=dict(
  promenada_polnoc=(-38.3,29.5,40.5,32.0), plac_trybuny=(-17.0,29.5,9.0,36.5), dojscie_ulica=(-16.0,36.5,-12.0,41.5),
  sciezka_zachod=(-38.3,-22.0,-35.3,32.0), droga_serwisowa=(35.3,-23.5,40.5,41.5),
  lacznik_zachod=(-38.3,-22.0,-17.0,-19.5), lacznik_wschod=(17.0,-23.5,40.5,-19.5),
  plac_pawilonu=(-17.0,-31.0,17.0,-19.5), dziedziniec_magazynku=(11.0,-39.5,17.0,-31.0),
  dojscie_park=(-15.5,-41.5,-12.5,-31.0), opaska_zachod=(-15.5,-40.0,-11.0,-31.0))
paving_all=unary_union([R(v) for v in PAVING_PARTS.values()])
CUT=unary_union([paving_all,R(PAD),R(PAV)])
assert CUT.geom_type=='Polygon' and not CUT.interiors, (CUT.geom_type,len(CUT.interiors))
CUT=CUT.simplify(0); CUT=shapely.remove_repeated_points(CUT)
turf=R(TURF); drains=unary_union([R(DR_S),R(DR_N)]); kerb=R(PAD).difference(turf).difference(drains)
zoneH=box(-SUB[1],-20.6,-SUB[0],-19.5); zoneA=box(SUB[0],-20.6,SUB[1],-19.5)
paving=paving_all.difference(R(PAD)).difference(R(PAV)).difference(zoneH).difference(zoneA)

def frame(x0,z0,x1,z1,w=LW): return box(x0,z0,x1,z1).difference(box(x0+w,z0+w,x1-w,z1-w))
def ring(cx,cz,r,w=LW,n=32): return Point(cx,cz).buffer(r,quad_segs=n).difference(Point(cx,cz).buffer(r-w,quad_segs=n))
def lines():
    f=box(-PX,PZ0,PX,PZ1); g=[frame(-PX,PZ0,PX,PZ1), box(-LW/2,PZ0,LW/2,PZ1), ring(0,CZ,CR), Point(0,CZ).buffer(0.11,quad_segs=8)]
    for s in(-1,1):
        def bx(d,w): 
            a,b=sorted((s*PX,s*(PX-d))); return frame(a,CZ-w/2,b,CZ+w/2)
        g+=[bx(PA_D,PA_W),bx(GA_D,GA_W),Point(s*(PX-PEN),CZ).buffer(0.11,quad_segs=8)]
        a,b=sorted((s*(PX-PA_D),s*(PX-PA_D-CR))); g.append(ring(s*(PX-PEN),CZ,CR).intersection(box(a,CZ-CR,b,CZ+CR)))
        for z in(PZ0,PZ1): g.append(ring(s*PX,z,CORNER,n=16).intersection(f))
        g.append(box(s*SUB[0]-LW/2,PZ0-0.4,s*SUB[0]+LW/2,PZ0+0.4)); g.append(box(s*SUB[1]-LW/2,PZ0-0.4,s*SUB[1]+LW/2,PZ0+0.4))
    return unary_union(g).buffer(0)
LINES=lines()
def rolls():
    out=[]; x=-36.0; i=0
    while x<36:
        p=box(x,TURF[1],x+ROLL,TURF[3]).intersection(turf)
        if p.area>0: out.append((i%2,p)); i+=1
        x+=ROLL
    return out
def partition():
    """Wspolny podzial plaszczyzny: kazdy trojkat nalezy do jednej warstwy, krawedzie wspolne."""
    reg=[('Linie',LINES)]+[('TrawaA' if a==0 else 'TrawaB',p.difference(LINES)) for a,p in rolls()]
    reg+=[('Kraweznik',kerb),('StrefaGosp',zoneH),('StrefaGosc',zoneA),('Kostka',paving),('_odwodnienie',drains),('_pawilon',R(PAV))]
    net=shapely.node(shapely.unary_union([g.boundary for _,g in reg])); net=shapely.set_precision(net,1e-5)
    faces=list(polygonize(shapely.node(net))); out={}
    for f in faces:
        p=f.representative_point()
        for n,g in reg:
            if g.contains(p): out.setdefault(n,[]).append(f); break
    return out

def players():
    f=[(-30.5,0),(-22,-11),(-22,0),(-22,11),(-11,-9),(-11,9),(-3.5,-1.2)]
    h=[(x,CZ+z,90) for x,z in f]; a=[(-x if i<6 else 7.2,CZ-z,-90) for i,(x,z) in enumerate(f)]
    return h,a
ROUTE=[(-7.0,-33.125),(-3.8,-33.125),(-3.8,-31.0),(-3.8,-26.0),(-3.8,-19.35),(-3.8,-16.0),(0.0,5.0)]
if __name__=='__main__':
    print('wyciecie m2',round(CUT.area,1),'z',88*84,'punkty',len(CUT.exterior.coords)-1, CUT.bounds)
    p=partition(); print({k:(len(v),round(sum(f.area for f in v),2)) for k,v in p.items()}, 'suma',round(sum(f.area for v in p.values() for f in v),2))
