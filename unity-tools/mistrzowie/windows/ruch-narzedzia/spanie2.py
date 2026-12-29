from spanie import *
from PIL import Image
kolory(z,'','Tygrys_LOD2')
def miara(a,g=None): T,R,S,cz=klip('Spi',1/30.,a,N=1); return glowa_min(T,R,S)
# SEN: broda na ziemi między łapami; szukam kąta szyi, przy którym broda jest 1 cm nad ziemią
def szuk(f,lo,hi,cel):
    for _ in range(14):
        m=(lo+hi)/2; h=miara(f(m))[2]; lo,hi=(m,hi) if h>cel else (lo,m)
    return m
fs=lambda m:(m,m*1.02,6.); mS=szuk(fs,40,85,1.2); print('sen: szyja',round(mS,1),miara(fs(mS))[2])
# JEDZENIE: dawny rytm głowy (rwie, unosi, żuje), dodany kąt szyi tak, żeby najniżej pysk był tam, gdzie był
czJ=np.linspace(0,6,181); g=z.g; _,T,R,S,_=g.klip('Je',czasy=czJ); Mo=g.swiat(T,R,S)
nz=np.array([g.naz[z.jo[z.J[a,b]]] for a,b in zip(range(len(z.W)),z.W.argmax(1))]); gm=np.isin(nz,('Glowa','Zuchwa')); st=[float(z.skora(Mo[f])[gm,1].min())*100 for f in range(0,181,6)]; print('dawne Je: pysk najniżej',round(min(st),1),'najwyżej',round(max(st),1))
WJ={k:np.array([Mo[f,i[k],:3,:3]@sz.Q0[i[k]].T for f in range(181)]) for k in KG}
def je(dod,f):   # obroty głowy w świecie z dawnego klipu + kąt
    return {k:Rx(dod*(.6 if k=='Szyja1' else 1. if k=='Szyja2' else .25))@WJ[k][f] for k in KG}
def poza_je(dod,f,odd=0.):
    D,prz,zz=LEZY(dict(LZ,my=x0[0]-.004*odd,mp=x0[1],lp=x0[2],kp=x0[3])); prz['Brzuch']=np.array([0,x0[4]+.003*odd,0.]); D['Brzuch']=D['Ledzwie']; ogon(D,prz); D.update(je(dod,f)); return D,prz,[]
def pmin(dod,f): T,R,S,_=do_klatek(sz,lambda q:poza_je(dod,f),1); return glowa_min(T,R,S)[2]
fn=int(np.argmin(st))*6; lo,hi=0,70
for _ in range(12):
    m=(lo+hi)/2; h=pmin(m,fn); lo,hi=(m,hi) if h>1.5 else (lo,m)
print('Je: dodany kąt',round(m,1),'pysk najniżej',round(pmin(m,fn),1)); np.savez('/tmp/kat.npz',mS=mS,mJ=m)
import sys
if __name__!="__main__": pass
ob=[]
T,R,S,cz=klip('Spi',6.,fs(mS),glowa_z='Spi',odd=1.,okr=3.,ogA=6.); Ms=g.swiat(T,R,S); np.savez('/tmp/SPI.npz',T=T,R=R,S=S,cz=cz); ob.append(Ms[0]); print('sen: łapy ruch cm',round(float(np.ptp(Ms[:,i['Palce_P_L'],:3,3],0).max())*100,3),round(float(np.ptp(Ms[:,i['Palce_T_L'],:3,3],0).max())*100,3),'klatka unosi cm',round(float(np.ptp(Ms[:,i['Klatka'],1,3]))*100,2))
N=180; T,R,S,_=do_klatek(sz,lambda f:poza_je(m,int(round(f*N)),.5-.5*np.cos(2*np.pi*2*f)),N); 
_,T1,R1,S1,_=g.klip('Je',czasy=czJ)
for n in KG[3:]: S[:,i[n]]=S1[:,i[n]]; T[:,i[n]]=T1[:,i[n]]
Mj=g.swiat(T,R,S); np.savez('/tmp/JE.npz',T=T,R=R,S=S,cz=czJ); ob+=[Mj[fn],Mj[60]]
T,R,S,cz=klip('Lezy',8.,lambda f:(16+1.2*np.sin(2*np.pi*f),10+1.*np.sin(2*np.pi*f+.5),0.+1.*np.sin(4*np.pi*f),14*np.sin(2*np.pi*f)*abs(np.sin(2*np.pi*f)),0),odd=1.,okr=4.,ogA=10.); Ml=g.swiat(T,R,S); np.savez('/tmp/LEZY.npz',T=T,R=R,S=S,cz=cz); ob.append(Ml[0])
for n,M in zip(('sen','je dół','je góra','leży'),ob): o=z.skora(M); L=np.linalg.norm(o[z.E[:,0]]-o[z.E[:,1]],axis=1); ok=z.L0>.004; r=L[ok]/z.L0[ok]; print(n,'cała najniżej cm',round(float(o[:,1].min())*100,1),'głowa',round(float(o[gm,1].min())*100,1),f'skóra>1,5: {(r>1.5).mean()*100:.2f}%')
pasek(z,ob,[0]*4,'../kl/lezy.jpg',kol=4); I=Image.open('../kl/lezy.jpg'); J=Image.new('RGB',(I.width,I.height*2)); J.paste(I,(0,0)); [J.paste(rysuj(z,M,0,'skos'),(640*k,I.height)) for k,M in enumerate(ob)]; J.save('../kl/lezy.jpg',quality=90)
