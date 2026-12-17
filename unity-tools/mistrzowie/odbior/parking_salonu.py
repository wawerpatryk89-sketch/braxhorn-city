"""Salon, test geometryczny SAT. Zasady pomiaru identyczne jak BOKS1."""
import math,numpy as np
import re,sys
from pathlib import Path as P
s=(P(__file__).resolve().parents[3]/'unity-city/Assets/Editor/Mistrzowie/BraxChampionsSalonAuto.cs').read_text()
def val(k):return float(re.search(r'\b'+k+r' = ([.0-9]+)f',s)[1])
W=val("EastBaysX1")-val("HedgeX1");depth=val("BayD")
D=val("Z1")-val("Z0")
pitch=val('BayW')
CURB=0.
ENTRY=W/2;HALF=W/2-depth
sys.path.insert(0,str(P(__file__).resolve().parents[1]))
import layout
assert abs(val("AisleX0")-val('HedgeX1')-depth)<.001 and abs(val("AisleX1")-val("AisleX0")-2*HALF)<.001
assert np.allclose(layout.SALON_DRIVE_STRIPS[0],(val('AisleX0'),val('Z1'),HALF*2,val('RoadZEdge')-val('Z1')))
L,WIDTH=4.61,1.95003
assert pitch-val('linia')>=1.5*WIDTH
R,OVER=4.5,1.2
a=L*.5;b=WIDTH*.5;c=a-OVER
X=depth/2
sign=(1036.5-1016,313-309.6,1.55)
step=.01
ERROR=.5*step*math.hypot(R+b,max(OVER,L-OVER))/R
END=-7+(L-OVER)
nL=int((D-6-1.5)//pitch)
nP=int((val('Z1')-6-val('EastBaysZ0')-.5)//pitch)
assert nL==16 and nP==9 and nL>=len(re.findall("new Auto { plik",s))+1
PARK={**{f'L{k+1}':(X,D-1.5-pitch*(k+.5),1) for k in range(nL)},
      **{f'P{k+1}':(W-X,val('Z1')-val('EastBaysZ0')-.5-pitch*(k+.5),-1) for k in range(nP)}}
def obstacles(key):
    rows=[];names=[]
    def box(name,x,y,X,Y):
        names.append(name);rows.append(((x+X)*.5,(y+Y)*.5,(X-x)*.5,(Y-y)*.5))
    box('krawężnik lewy',0,0,CURB,D);box('granica prawa z zapasem',W-CURB,0,W,D)
    box('krawężnik tylny',0,D-CURB,W,D)
    box('lewy brzeg zjazdu',-10,-7,ENTRY-HALF,CURB)
    box('prawy brzeg zjazdu',ENTRY+HALF,-7,W+10,CURB)
    for name,(x,y,d) in PARK.items():
        if name!=key:
            rows.append((x,y,a,b));names.append(name)
    return np.array(rows).T,names+['słupek P']

def sample(key,params,step):
    x,y,d=PARK[key];x-=c*d
    ang=0 if d>0 else -math.pi
    lane,out,ye=params
    ds=out-lane
    if abs(ds)>2*R:return None
    beta=math.acos(1-abs(ds)/(2*R))
    A=(lane-d*R-x)*d
    B=y-R-ye-2*R*math.sin(beta)
    T=ye-END
    if min(A,B,T)<-1.e-7:return None
    k=math.copysign(1/R,ds)
    segments=[(A,0),(math.pi/2*R,-d/R),(B,0),(beta*R,k),(beta*R,-k),(T,0)]
    v=[np.array([[x,y,ang]])]; path=[];sums=[np.array([0.])]
    for length,kappa in segments:
        if length<1e-8:continue
        s=np.linspace(0,length,math.ceil(length/step)+1)[1:]
        u=ang+kappa*s
        if kappa:
            xx=x+(np.sin(u)-math.sin(ang))/kappa; yy=y+(math.cos(ang)-np.cos(u))/kappa
        else:xx=x+s*math.cos(ang);yy=y+s*math.sin(ang)
        v.append(np.stack((xx,yy,u),-1))
        sums.append(s+sums[-1][-1])
        x,y,ang=xx[-1],yy[-1],u[-1]
        path.append([round(length,8),round(kappa,10)])
    assert abs(x-out)<1.e-6 and abs(y-END)<1.e-6 and abs(ang+math.pi/2)<1.e-6
    return np.concatenate(v).T,path,np.concatenate(sums)

def clear(p,obs):
    # SAT. Największa dodatnia szczelina na osiach obu prostokątów jest dolną granicą odległości.
    x,y,h=p
    u=np.cos(h);v=np.sin(h);x=x+c*u;y=y+c*v
    dx=x-sign[0];dy=y-sign[1]
    pole=np.hypot(np.maximum(0,np.abs(u*dx+v*dy)-a),np.maximum(0,np.abs(u*dy-v*dx)-b))-sign[2]
    X,Y,A,B=obs[:,:,None];dx=x-X;dy=y-Y;U=np.abs(u);V=np.abs(v)
    sep=np.maximum(np.maximum(np.abs(dx)-a*U-b*V-A,np.abs(dy)-a*V-b*U-B),
        np.maximum(np.abs(u*dx+v*dy)-a-A*U-B*V,np.abs(u*dy-v*dx)-b-A*V-B*U))
    return np.vstack((sep,pole))

def search(key,obs):
    # Od pierwszeństwa dla środka zjazdu do odchylenia o 55 cm.
    # Ruch przodem, ewentualna zmiana skrętu po zatrzymaniu.
    best=-1e9;pick=None
    for out in [ENTRY,ENTRY-.25,ENTRY-.45,ENTRY-.55,ENTRY+.15,ENTRY+.30]:
        for lane in [out]+[W/2+t for t in (0,.3,-.3,.6,-.6,.9,1.2,1.5)]:
            for ye in ([END] if out==lane else (4,3.5,3,2.5,2,1.5,1,.5,0,-.5,-1)):
                params=(lane,out,ye)
                coarse=sample(key,params,.16)
                if coarse is None:continue
                sep=clear(coarse[0],obs)
                # Optymalizuj po wyjeździe z pierwszych 40 cm, bo tył auta na postoju
                # jest zwykle najbliższym punktem niezależnie od wyboru dalszego łuku.
                sc=sep[:,coarse[2]>.40].min()
                if sc>best:best=sc;pick=params
                if sc>.35:return pick
    return pick


count=0;lists=[]
for key in PARK:
    obs,names=obstacles(key)
    best=search(key,obs)
    assert best is not None,key
    p,path,travel=sample(key,best,step)
    sep=clear(p,obs)
    assert abs(p[1,-1]-END)<.0001 and abs(p[0,-1]-ENTRY)+b<HALF
    count+=len(p[0])
    lists.append((round(float(sep.min()-ERROR),5),key))
print(len(lists),'miejsc',count,'próbek, minimalne odstępy',sorted(lists)[:5])
assert min(lists)[0]>0
