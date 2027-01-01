import numpy as np,math,spec as S
xs,zs=np.meshgrid(np.linspace(-31.5,31.5,22),np.linspace(-15.5,25.5,15)); P=np.stack([xs,0*xs,zs],-1)
def E(fx,mz,ang,bl,en=(1,1)):
    o=0
    for x,z in S.MASTS:
        d=-1 if z>0 else 1; L=np.array((x,11.8,z+d*.38)); A=np.array((x*fx,0,z+d*mz))-L; A/=np.linalg.norm(A); v=P-L; r=np.linalg.norm(v,axis=-1); u=v/r[...,None]; c=(u*A).sum(-1); co=math.cos(math.radians(ang/2)); ci=math.cos(math.radians(ang/2*(1-bl))) ; t=np.clip((c-co)/(1/1-co)/(bl if bl else 1),0,1); t=t*t*(3-2*t); o=o+414*(en[0] if x==0 else en[1])*t*(-u[...,1])/r**2
    return o
best=[]
for fx in(.86,1,1.1,1.2,1.3):
    for mz in(8,10.5,13,15):
        for en in((1,1),(.75,1.1),(.6,1.2)):
            tilt=math.degrees(math.atan(math.hypot(24*(fx-1),mz-.4)/11.8)); ang=min(2*(88-tilt),130); e=E(fx,mz,ang,.75,en); best.append((e.min()/e.mean(),e.min()/e.max(),e.mean(),fx,mz,round(ang),en,round(tilt)))
e=E(.86,10.5,92,.75); print('teraz min/sr',round(e.min()/e.mean(),2),'sr',round(e.mean(),2)); 
for b in sorted(best,reverse=True)[:6]: print([round(x,2) if isinstance(x,float) else x for x in b])
