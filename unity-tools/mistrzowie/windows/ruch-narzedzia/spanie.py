from lez2 import *
KG=('Szyja1','Szyja2','Glowa','Zuchwa','Ucho_L','Ucho_P','Oko_L','Oko_P','Powieka_L','Powieka_P')
x0=np.load('/tmp/lezx.npy').copy(); x0[0]-=.010
from scipy.spatial.transform import Rotation as Ro
def lokalne(nazwa,czasy):   # obroty kości głowy ze starego klipu, względem spoczynku, w układzie rodzica
    cz,T,R,S,tm=z.g.klip(nazwa,czasy=np.asarray(czasy)); return R,S,T,tm
def klip(nazwa,sek,szyja,glowa_z=None,odd=.0,okr=4.,ogA=0.,kiw=0.,N=None,patrz=0.):
    """leżenie: oddech unosi klatkę i brzuch, łapy stoją; głowa z podanych kątów (szyja1, szyja2, głowa) albo z dawnego klipu"""
    N=N or int(round(sek*30)); s2=lambda f,k=1,fa=0.: np.sin(2*np.pi*(k*f+fa)); no=max(1,int(round(sek/okr)))
    def fn(f):
        o=(1-np.cos(2*np.pi*((no*f)%1.)**.85))*.5; D,prz,zz=LEZY(dict(LZ,my=x0[0]-.006*odd*o,mp=x0[1],lp=x0[2]-1.0*odd*o,kp=x0[3]+.5*odd*o)); prz['Brzuch']=np.array([0,x0[4]+.004*odd*o,0.]); D['Brzuch']=D['Ledzwie']; ogon(D,prz,luk=14.)
        a=szyja(f) if callable(szyja) else szyja; D['Szyja1']=Ry(a[3]*.4 if len(a)>3 else 0)@Rx(a[0]); D['Szyja2']=Ry(a[3]*.7 if len(a)>3 else 0)@Rx(a[1]); D['Glowa']=Ry(a[3] if len(a)>3 else 0)@Rz(a[4] if len(a)>4 else 0)@Rx(a[2]); D['Zuchwa']=D['Glowa']@Rx(1.)
        for n in KG[4:]: D[n]=D['Glowa']
        for k in (5,6,7): D[Og[k]]=Ry(ogA*s2(f,1,.1*k)*(k-4)/3)@D[Og[k]]
        return D,prz,[]
    T,R,S,_=do_klatek(sz,fn,N); cz=np.linspace(0,sek,N+1)
    if glowa_z:
        R0,S0,T0,tm=lokalne(glowa_z,cz%z.g.klip(glowa_z)[4] if sek>z.g.klip(glowa_z)[4]+.01 else cz)
        for n in KG[4:]: R[:,i[n]]=R0[:,i[n]]; S[:,i[n]]=S0[:,i[n]]; T[:,i[n]]=T0[:,i[n]]
    return T,R,S,cz
def glowa_min(T,R,S):
    M=z.g.swiat(T,R,S)[0]; o=z.skora(M); nz=np.array([z.g.naz[z.jo[z.J[a,b]]] for a,b in zip(range(len(z.W)),z.W.argmax(1))]); return M,o,float(o[np.isin(nz,('Glowa','Zuchwa')),1].min())*100
if __name__=='__main__':
    kolory(z,'','Tygrys_LOD2'); from PIL import Image
    for a in ((40,34,8),(48,40,6),(54,44,4),(60,50,2)):
        T,R,S,cz=klip('Spi',1/30.,a,N=1); M,o,h=glowa_min(T,R,S); print(a,'pysk najniżej cm',round(h,1),'głowa',M[i['Glowa']][:3,3].round(3))
