# GENERATOR CHODU CZWORONOGA: podparcie zablokowane w świecie, nogi liczone odwrotną kinematyką, kąty śródręcza i śródstopia z pomiarów tygrysów
# (Day i Jayne 2007, J. Exp. Biol. 210:642–654: tygrys, 5 osobników; dotknięcie ziemi / połowa podparcia: śródręcze 38°/18°, śródstopie 46°/21°, podparcie 67% i 66% kroku)
from miary import *; from scipy.interpolate import PchipInterpolator, CubicSpline
RAD=np.pi/180
def Rx(a): c,s=np.cos(a*RAD),np.sin(a*RAD); return np.array([[1,0,0],[0,c,-s],[0,s,c]])
def Ry(a): c,s=np.cos(a*RAD),np.sin(a*RAD); return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def Rz(a): c,s=np.cos(a*RAD),np.sin(a*RAD); return np.array([[c,-s,0],[s,c,0],[0,0,1]])
def n1(v): return v/np.linalg.norm(v)
def os_kat(u,a): u=n1(u); K=np.array([[0,-u[2],u[1]],[u[2],0,-u[0]],[-u[1],u[0],0]]); return np.eye(3)+np.sin(a)*K+(1-np.cos(a))*K@K
def mq(M):  # macierz -> kwaternion x,y,z,w
    from scipy.spatial.transform import Rotation as Ro; return Ro.from_matrix(M).as_quat()
def okres(k,v):  # gładka krzywa okresowa przez punkty
    k=list(k); v=list(v); k=[x for x in k]+[k[0]+1]; v=v+[v[0]]; K=np.array([x-1 for x in k[:-1]]+k+[x+1 for x in k[1:]]); V=np.array(v[:-1]+v+v[1:]); f=PchipInterpolator(K,V); g=lambda p:f(np.mod(p,1.)); 
    # lekkie wygładzenie, żeby prędkość kątowa nie miała załamań
    s=np.linspace(-.5,1.5,2001); y=g(s); w=np.exp(-.5*(np.arange(-30,31)/11.)**2); w/=w.sum(); ys=np.convolve(np.pad(y,30,mode='wrap'),w,'valid'); h=CubicSpline(s,ys); return lambda p:float(h(np.mod(p,1.)))
class Szk:
    def __init__(s,z):
        s.z=z; g=z.g; s.g=g; s.id=z.id; s.M0=g.swiat(g.T0[None],g.R0[None],g.S0[None])[0]; s.P0=s.M0[:,:3,3]; s.Q0=s.M0[:,:3,:3]; s.kol=[i for i in g.kol if i in set(z.jo)|{s.id['Szkielet'],s.id['Tygrys']}]
    def poza(s,D,prz={}):   # D: obroty względem spoczynku w układzie modelu; prz: przesunięcia lokalne w układzie modelu (dodawane do spoczynku)
        P={}; 
        for i in s.kol:
            n=s.g.naz[i]; p=s.g.par[i]
            if p<0: P[i]=s.P0[i].copy(); D.setdefault(n,np.eye(3)); continue
            pn=s.g.naz[p]; D.setdefault(n,D[pn]); P[i]=P[p]+D[pn]@(s.P0[i]-s.P0[p]+prz.get(n,0))
        return P
def noga(A,E,mt,A0,B0,C0,E0,skret,znak):
    """A biodro, E staw palców; mt: obrót śródstopia; zwraca obroty trzech kości"""
    C=E-mt@(E0-C0); a=np.linalg.norm(B0-A0); b=np.linalg.norm(C0-B0); d=np.linalg.norm(C-A); zas=d/(a+b); dd=min(d,(a+b)*.9985); u=n1(C-A); u0=n1(C0-A0); x=np.array([1.,0,0])
    nx=lambda u,x: n1(x-(x@u)*u); np0=n1(np.cross(u0,B0-A0)); np0=np0 if np0[0]>0 else -np0; f0=np.arctan2(np.cross(nx(u0,x),np0)@u0,nx(u0,x)@np0); x1=skret@x; n=os_kat(u,f0)@nx(u,x1)
    ca=(a*a+dd*dd-b*b)/(2*a*dd); h=a*np.sqrt(max(0,1-ca*ca)); s0=np.sign(np.cross(np0,u0)@(B0-A0)); B=A+u*a*ca+np.cross(n,u)*h*s0; C1=B+n1(C-B)*b
    def ra(d0,n0,d1,n1_): F=lambda d,n:np.stack([n1(d),n1(n-(n@n1(d))*n1(d)),np.cross(n1(d),n1(n-(n@n1(d))*n1(d)))],1); return F(d1,n1_)@F(d0,n0).T
    return ra(B0-A0,np0,B-A,n),ra(C0-B0,np0,C1-B,n),zas,B,C1
class Chod:
    """parametry w metrach, sekundach i stopniach; faza 0 = lewa tylna dotyka ziemi"""
    def __init__(s,sz,**k):
        s.sz=sz; d=dict(v=1.30,T=1.0,Dp=.64,Dt=.63,przod=.27,obn=.0,obn_p=.0,uniesP=.060,uniesT=.048,szP=.0,szT=.0,srP=.02,srT=-.015,yaw=4.,yawP=3.5,roll=3.,rollP=2.2,bok=.012,bokP=.010,gora=.013,goraP=.006,glowa=(-16.,-12.,-3.),kiw=1.5,ogon=0.,ogonS=(3.,9.),lop=(12.,-2.,-18.,-4.,13.),slizg=(.010,-.012),mcp=(38,18,-38,-88,-60,20,40),mtt=(46,22,-28,-14,28,46),lapaP=(48,95,72,4,-9),lapaT=(46,58,22,-8),pochyl=0.,pieta=.70,fazG=.04,fazGP=.04,glY=1.2,rozst=0.)
        d.update(k); s.__dict__.update(d); i=sz.id; P0=sz.P0
        s.E0={'P':P0[i['Palce_P_L']],'T':P0[i['Palce_T_L']]}; s.czub={'P':np.array([0,-.055,.088]),'T':np.array([0,-.055,.092])}
        def sw(D,x): return D+(1-D)*x
        D=s.Dp; m=s.mcp; s.fmcp=okres((0,D/2,D,sw(D,.28),sw(D,.52),sw(D,.78),sw(D,.93)),m); l=s.lop; s.flop=okres((0,D/2,D,sw(D,.5),sw(D,.86)),l); s.fsl=okres((0,D*.45,D,sw(D,.5)),(s.slizg[0]*.4,s.slizg[0],s.slizg[0]*.3,s.slizg[1]))
        D=s.Dt; m=s.mtt; s.fmtt=okres((0,D/2,D,sw(D,.3),sw(D,.6),sw(D,.86)),m)
        s.lapy=sz.lapy if hasattr(sz,'lapy') else None
        if s.lapy is None: from lapa import Lapa; sz.lapy=s.lapy={'P':Lapa(sz,'Palce_P_L'),'T':Lapa(sz,'Palce_T_L')}
        s.lap={k:s.sciezka(k) for k in 'PT'}
    def sciezka(s,k):
        D=s.Dp if k=='P' else s.Dt; h=s.uniesP if k=='P' else s.uniesT; sr=s.srP if k=='P' else s.srT; L=s.v*s.T; E0=s.E0[k]; c=s.czub[k]; mx=s.lapaP if k=='P' else s.lapaT; pi=s.pieta*D
        # kąt łapy: płasko, od „pieta” wznosi się pięta; w wymachu palce podwinięte, przed ziemią lekko do góry
        def rho(p):
            p=p%1.
            if p<=pi: return 0.
            if p<=D: x=(p-pi)/(D-pi); return mx[0]*x*x*(1.6-.6*x)
            return None
        dr=mx[0]*(2*1.6-3*.6)/(D-pi)*1.; w=[D+(1-D)*x for x in ((.26,.5,.80,.92) if k=='P' else (.28,.58,.86))]; kk=[D]+w+[1.]; vv=[mx[0]]+list(mx[1:])+[0.]; from scipy.interpolate import CubicHermiteSpline
        pc=PchipInterpolator(kk,vv); dv=pc(kk,1); dv[0]=min(dr,3*(vv[1]-vv[0])/(kk[1]-kk[0])); dv[-1]=0; fr=CubicHermiteSpline(kk,vv,dv)
        def R(p): r=rho(p); return r if r is not None else float(fr(p%1.))
        la=s.lapy[k]; z0=E0[2]+sr; zst=lambda p:z0+L*(D/2-p); st=lambda p:zst(p)+float(la.przod(R(p)))     # podparcie: łapa stoi w miejscu, przy odrywaniu toczy się po palcach
        e=1e-4; a0=st(D); va=(a0-st(D-e))/e; b0=zst(0); T=1-D; uni=lambda x:h*(np.sin(np.pi*min(1.,max(0.,x))**.85)**2 if 0<x<1 else 0.)
        def poz(p):
            p=p%1.; y=float(la.wys(R(p)))+(E0[1]-float(la.wys(0.)))
            if p<=D: return np.array([y,st(p)])
            x=(p-D)/T; return np.array([y+uni(x),hermite5(x,a0,va*T,b0,-L*T)])
        return poz,R
    def klatka(s,f):
        sz=s.sz; i=sz.id; P0=sz.P0; c=np.cos; pi=np.pi; D={}; fl=f%1.; ff=(f-s.przod)%1.
        mT=s.Dt/2; mP=s.Dp/2; prz={}
        mied=Ry(-s.yaw*c(2*pi*(fl-.02)))@Rz(s.roll*c(2*pi*(fl-mT)))@Rx(s.pochyl+1.0*c(4*pi*(fl-.12))); D['Miednica']=mied
        dy=-s.obn-s.gora*c(4*pi*(fl-s.fazG)); prz['Miednica']=np.array([s.bok*c(2*pi*(fl-mT)),dy,0.]) 
        kl=Ry(-s.yawP*c(2*pi*(ff-.02)))@Rz(s.rollP*c(2*pi*(ff-mP)))@Rx(s.pochyl*.6+.8*c(4*pi*(ff-.1))); D['Klatka']=kl
        # wysokość i bok klatki: lędźwie obracają się tak, żeby klatka szła swoim torem
        yk=-s.obn_p-s.goraP*c(4*pi*(ff-s.fazGP)); xk=s.bokP*c(2*pi*(ff-mP)); m=P0[i['Miednica']]+prz['Miednica']; le=m+mied@(P0[i['Ledzwie']]-P0[i['Miednica']]); cel=P0[i['Klatka']]+np.array([xk,yk,0]); d0=P0[i['Klatka']]-P0[i['Ledzwie']]; d1=cel-le; L=np.linalg.norm(d0); d1[2]=np.sqrt(max(L*L-d1[0]**2-d1[1]**2,.01)); u0,u1=n1(d0),n1(d1); ax=np.cross(u0,u1); an=np.arctan2(np.linalg.norm(ax),u0@u1); D['Ledzwie']=(os_kat(ax,an) if an>1e-6 else np.eye(3))@Rz(.5*(s.roll*c(2*pi*(fl-mT))+s.rollP*c(2*pi*(ff-mP))))
        kv=s.kiw*c(4*pi*(ff-.33)); yb=1.2*np.sin(2*pi*(ff-.1)); D['Szyja1']=Ry(yb*.6)@Rx(-s.glowa[0]+kv); D['Szyja2']=Ry(yb*.4)@Rx(-s.glowa[1]+kv*.6); D['Glowa']=Ry(yb*.15)@Rx(-s.glowa[2]-kv*.35)
        for n in ('Ucho_L','Ucho_P','Oko_L','Oko_P','Powieka_L','Powieka_P'): D[n]=D['Glowa']
        D['Zuchwa']=D['Glowa']@Rx(1.5)
        prz['Brzuch']=np.array([0,-.004*c(4*pi*(fl-.16)),0]); D['Brzuch']=D['Ledzwie']
        for k in range(8): op=k*.035/s.T; a=s.ogonS[0]+(s.ogonS[1]-s.ogonS[0])*k/7; D[f'Ogon0{k+1}']=Ry(a*c(2*pi*(fl-.25-op)))@Rx(-s.ogon*(1-.3*k/7)+1.6*c(4*pi*(fl-.1-op)))
        for st,sg,fo in (('L',1,0.),('P',-1,.5)):
            pf=(ff-fo)%1.; r=s.flop(pf); D[f'Lopatka_{st}']=kl@Rx(-r); prz[f'Lopatka_{st}']=np.array([0,s.fsl(pf),0])
        P=sz.poza(dict(D),prz); zas=[]
        for st,sg,fo in (('L',1,0.),('P',-1,.5)):
            for k,ko,ph,fm in (('P',('Ramie','Przedramie','Srodrecze','Palce_P'),(ff-fo)%1.,s.fmcp),('T',('Udo','Podudzie','Srodstopie','Palce_T'),(fl-fo)%1.,s.fmtt)):
                ii=[i[f'{q}_{st}'] for q in ko]; A0,B0,C0,E0=[P0[q] for q in ii]; po,R=s.lap[k]; yz=po(ph); sx=s.szP if k=='P' else s.szT; E=np.array([E0[0]-sg*sx,yz[0],yz[1]]); kat0=np.degrees(np.arctan2(E0[2]-C0[2],C0[1]-E0[1])); mt=Rx(-(fm(ph)-kat0)); a,b,zs,_,_=noga(P[ii[0]],E,mt,A0,B0,C0,E0,Ry(0),1); D[f'{ko[0]}_{st}']=a; D[f'{ko[1]}_{st}']=b; D[f'{ko[2]}_{st}']=mt; D[f'{ko[3]}_{st}']=Rx(R(ph)); zas.append(zs)
        return D,prz,zas
def hermite5(x,a,va,b,vb):  # przyspieszenia na końcach zerowe: łapa odrywa się i ląduje bez szarpnięcia
    x=np.clip(x,0,1); return a+va*x+(b-a)*(10*x**3-15*x**4+6*x**5)-va*(6*x**3-8*x**4+3*x**5)-vb*(4*x**3-7*x**4+3*x**5)
def do_klatek(sz,fn,N):
    """N+1 klatek; zwraca T,R,S lokalne"""
    g=sz.g; T=np.repeat(g.T0[None],N+1,0); R=np.repeat(g.R0[None],N+1,0); S=np.repeat(g.S0[None],N+1,0); mz=0
    for f in range(N+1):
        D,prz,zas=fn(f/N); mz=max(mz,max(zas) if zas else 0)
        for i in sz.kol:
            n=g.naz[i]; p=g.par[i]
            if p<0: D.setdefault(n,np.eye(3)); continue
            pn=g.naz[p]; 
            if n not in D: D[n]=D[pn]
        for i in sz.kol:
            n=g.naz[i]; p=g.par[i]
            if p<0: continue
            pn=g.naz[p]; G=D[pn]@sz.Q0[p]; W=D[n]@sz.Q0[i]
            if n in prz: T[f,i]=g.T0[i]+sz.Q0[p].T@prz[n]
            if '_pom' in n: continue
            q=mq(G.T@W); q=-q if (f and q@R[f-1,i]<0) or (not f and q@g.R0[i]<0) else q; R[f,i]=q
        for i in sz.kol:
            n=g.naz[i]
            if '_pom' in n: q=slerp(g.R0[sz.id[n.replace('_pom','')]][None],R[f,sz.id[n.replace('_pom','')]][None],.5)[0]; R[f,i]=q if not f or q@R[f-1,i]>=0 else -q
    return T,R,S,mz
def slerp(a,b,u):
    d=(a*b).sum(-1,keepdims=True); b=np.where(d<0,-b,b); d=np.abs(d).clip(0,1); th=np.arccos(d); s=np.sin(th); return np.where(s>1e-6,(np.sin((1-u)*th)*a+np.sin(u*th)*b)/np.maximum(s,1e-9),a*(1-u)+b*u)
