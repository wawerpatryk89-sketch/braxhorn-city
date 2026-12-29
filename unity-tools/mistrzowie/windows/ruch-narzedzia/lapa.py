# TOCZENIE ŁAPY: z siatki łapy liczony jest spód; przy odrywaniu pięty łapa toczy się po palcach bez poślizgu i bez wchodzenia w ziemię
from chod import *
class Lapa:
    def __init__(s,sz,ko,z=None):
        z=z or sz.z; P0=sz.P0[sz.id[ko]]; pom=ko[:-2]+'_pom'+ko[-2:]; W=z.W; J=z.jo[z.J]; w1=(W*(J==sz.id[ko])).sum(1); w2=(W*(J==sz.id[pom])).sum(1); k=(w1>.6); s.v=(z.V[k]-P0)[:,1:]; s.w=w1[k]; s.E0=P0
        s.kat=np.linspace(-30,130,641); h=[]; 
        for a in s.kat:
            c,q=np.cos(a*RAD),np.sin(a*RAD); y=c*s.v[:,0]-q*s.v[:,1]; h.append(-np.partition(y,2)[2])   # trzeci najniższy punkt: pojedynczy pazur nie podnosi łapy
        s.h=np.array(h); i0=np.argmin(np.abs(s.kat)); s.h0=s.h[i0]; dz=np.concatenate([[0],np.cumsum((s.h[1:]+s.h[:-1])/2*np.diff(s.kat)*RAD)]); s.dz=dz-dz[i0]
    def wys(s,a): return np.interp(a,s.kat,s.h)      # wysokość stawu palców nad ziemią przy kącie a
    def przod(s,a): return np.interp(a,s.kat,s.dz)   # o ile staw przesuwa się do przodu, gdy łapa toczy się bez poślizgu
if __name__=='__main__':
    z=Zw('/mnt/user-data/uploads/BRAXHORN/ProjektURP/Assets/Zwierzeta/Tygrys/Tygrys.glb'); sz=Szk(z)
    for k in ('Palce_P_L','Palce_T_L'): l=Lapa(sz,k); print(k,'wysokość stawu',[(a,round(float(l.wys(a)),3),round(float(l.przod(a)),3)) for a in (-10,0,10,20,30,45,60,80,100)],'spoczynek',sz.P0[sz.id[k]].round(3))
