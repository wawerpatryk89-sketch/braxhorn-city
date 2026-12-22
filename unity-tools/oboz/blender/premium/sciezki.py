"""Poprawki układu ścieżek po przeglądzie 22.12: odcinek przy bramie szedł przez płot, plac przed stołówką był zastawiony schodami, brakowało narożnika przy tablicy."""
import numpy as np,math
AX,AY,CY=81.2,94.2,-22.0
def luk(d,x0,x1,n=60): return [(x,CY-(AY+d)*math.sqrt(1-(x/(AX+d))**2)) for x in np.linspace(x0,x1,n)]
USUN_PL=[(7.45,27.6,-123.6,-116.95),(-12.0,12.0,-78.6,-75.5),(-1.3,1.3,-75.7,-73.0)]                                   # płyty do zdjęcia (x0,x1,y0,y1)
USUN_OB=[(-12.0,12.0,-78.6,-75.45),(-1.4,1.4,-75.8,-73.0),(7.3,27.8,-123.7,-116.9),(-47.25,-32.6,-78.2,-77.9),(-32.85,-32.6,-79.6,-77.9),(17.6,18.0,-25.6,-24.2),(17.7,18.95,-24.7,-24.2)]
D0,D1=5.12,7.50
def rondo(n=61):
    """Chodnik omija rondo łukiem współśrodkowym (środek ronda 0,−94, promień 18) i łagodnie wraca do prostej."""
    X=np.linspace(-12,12,n); r=-94+np.sqrt(19.65**2-X**2); k=.55; y=-76.88+k*np.log1p(np.exp((r+76.88)/k)); dy=np.gradient(y,X); N=np.stack([-dy,np.ones(n)],1)/np.hypot(1,dy)[:,None]; C=np.stack([X,y],1); dol=1.2+np.clip((X-6)/6,0,1)*.3; g=C+N*1.2; d=C-N*dol[:,None]; g[0,0]=d[0,0]=-12; g[-1,0]=d[-1,0]=12; return g,d
def nowe():
    """Trójkąty nowych kawałków: łuk wzdłuż toru wewnątrz płotu, plac przed stołówką, narożnik."""
    T=[]; q=lambda a,b,c,d,z: T.extend([[(*a,z),(*b,z),(*c,z)],[(*a,z),(*c,z),(*d,z)]]); A,B=luk(D1,7.40,27.3),luk(D0,7.40,27.3)
    for i in range(len(A)-1): q(A[i],A[i+1],B[i+1],B[i],.078)
    g,d=rondo()
    for i in range(len(g)-1): q(d[i],d[i+1],g[i+1],g[i],.066)
    for x0,x1,y0,y1 in ((-1.2,1.2,-73.6,-72.98),(-47.3,-32.66,-79.55,-77.98),(17.75,19.05,-25.38,-24.35)): q((x0,y0),(x1,y0),(x1,y1),(x0,y1),.063)
    return np.array(T,np.float32)
def nowe_obrzeza():
    A=luk(D1+.05,7.55,27.3,9); K=[(a,b) for a,b in zip(A,A[1:])]+[((27.36,luk(D1,27.2,27.3,2)[1][1]),(27.36,luk(D0,27.2,27.3,2)[1][1]))]
    K+=[((-47.3+2.38*i,-79.6),(-47.3+2.38*(i+1),-79.6)) for i in range(6)]+[((-47.36,-79.55),(-47.36,-78.2)),((17.8,-25.42),(19.05,-25.42)),((19.1,-25.38),(19.1,-24.4))]
    g,d=rondo(61); L=[tuple(p) for p in g[::5]]; K+=[(a,b) for a,b in zip(L,L[1:]) if not(a[0]<1.3 and b[0]>-1.3)]; j=[p for p in L if abs(p[0])<1.7]; K+=[((-1.9,float(np.interp(-1.9,g[:,0],g[:,1]))+.03),(-1.28,-73.05)),((1.9,float(np.interp(1.9,g[:,0],g[:,1]))+.03),(1.28,-73.05))]; L=[tuple(p) for p in d[::5]]; K+=list(zip(L,L[1:])); return K
def poza(T,R):
    c=T.mean(1); k=np.ones(len(T),bool)
    for x0,x1,y0,y1 in R: k&=~((c[:,0]>x0)&(c[:,0]<x1)&(c[:,1]>y0)&(c[:,1]<y1))
    return k
def popraw(z): s=z['sciezka']; o=z['obrzeze']; return np.concatenate([s[poza(s,USUN_PL)],nowe()]),o[poza(o,USUN_OB)]
