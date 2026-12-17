"""35 wyjazdów przodem do drogi wschodniej. Prostokąty w metrach projektu."""
import math, re
from pathlib import Path
import numpy as np

src = (Path(__file__).resolve().parents[3]/'unity-city/Assets/Editor/Mistrzowie/BraxChampionsTorKladow.cs').read_text()
def val(name):
    return float(re.search(r"\b"+name+r" = (-?[.0-9]+)f",src)[1])
pitch,west,east = map(val,("RozstawAut","ParkingX0","ParkingX1"))
width,length,radius = 1.95003,4.61,4.5
assert pitch-.12 >= 1.5*width
rows = [(float(x),float(y)) for x,y in re.findall(r'\((\d+)f, (\d+)f\)',src.split('var rzedy = new[] {',1)[1].split(';')[0])]
assert len(rows)==5 and all(v-u>=length for u,v in rows)
x0=west+1.95
x1=x0+7*pitch
slots={(i,k):(x0+(k+.5)*pitch,(lo+hi)/2,width/2,length/2) for i,(lo,hi) in enumerate(rows) for k in range(7)}
blocks=[]
def rect(x,y,u,v):
    blocks.append(((x+u)/2,(y+v)/2,(u-x)/2,(v-y)/2))
for lo,hi in [(932.2,941.8),(948.2,957.8),(964.2,968.8)]:
    rect(west+.15,lo,x0-.15,hi)
    rect(x1+.15,lo,x1+1.95,hi)
rect(west-1,924,west,970)
rect(west,924,1,925)
rect(west,970,east,971)
rect(east,932,1,970)
step=.015
# Położenie względem tylnej osi Mustanga. Maksymalny błąd między próbkami.
overhang=1.2
offset=length/2-overhang
error=step/2*math.hypot(radius+width/2,length-overhang)/radius
def path(key,lane,side):
    x,z,_,_=slots[key]
    d=1 if key[0]%2 else -1
    z-=d*offset
    yaw=d*math.pi/2
    poses=[]
    def go(dist,turn=0):
        nonlocal x,z,yaw
        u=np.linspace(0,dist,math.ceil(abs(dist)/step)+1)
        h=yaw+u*turn/radius
        if turn:
            X=x+(np.sin(h)-math.sin(yaw))*radius/turn
            Z=z+(math.cos(yaw)-np.cos(h))*radius/turn
        else:
            X=x+u*math.cos(yaw)
            Z=z+u*math.sin(yaw)
        poses.append([X,Z,h])
        x,z,yaw=X[-1],Z[-1],h[-1]
    go((lane-z)*d-radius)
    go(radius*math.pi/2,-d)
    if key[0]:
        # W ostatnich kolumnach cofnięcie w osi wolnej alejki przed drugim skrętem.
        go(side-radius-x)
        go(radius*math.pi/2,-1)
        go(z-(val('DrogaZ')+radius))
        go(radius*math.pi/2,1)
    go(-15-x)
    return np.concatenate(poses,axis=1)
def gap(key,route):
    X,Z,A,B=np.array(blocks+[s for k,s in slots.items() if key!=k]).T[:,:,None]
    x,z,h=route
    u,v=np.cos(h),np.sin(h)
    dx=x+offset*u-X
    dz=z+offset*v-Z
    U,V=np.abs(u),np.abs(v)
    a,b=length/2,width/2
    sep=np.maximum(np.maximum(abs(dx)-a*U-b*V-A,abs(dz)-a*V-b*U-B),
                   np.maximum(abs(u*dx+v*dz)-a-A*U-B*V,abs(u*dz-v*dx)-b-A*V-B*U))
    return float(sep.min())-error
answers={}
for key in slots:
    lane=[928.5,945,945,961,961][key[0]]
    candidates=[]
    for adj in (0,.20,-.20,.45,-.45,.65,-.65):
        p=path(key,lane+adj,-29.10)
        candidates.append((gap(key,p),p.shape[1]))
        if candidates[-1][0]>.12:break
    answers[key]=max(candidates)
print('Wyjazdy',sum(g>0 for g,n in answers.values()),'/',len(slots),'próbki',sum(n for g,n in answers.values()),'odstęp',round(min(answers.values())[0],5))
assert len(answers)==35 and min(answers.values())[0]>0, {k:round(g,4) for k,(g,n) in answers.items() if g<=0}
