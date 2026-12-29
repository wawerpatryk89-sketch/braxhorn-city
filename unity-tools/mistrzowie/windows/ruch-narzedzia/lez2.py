from pozy import *
from scipy.optimize import minimize
Og=[f'Ogon0{k}' for k in range(1,9)]
def ogon(D,prz,luk=14.,ziem=.055,opad=24.):   # ogon opada od nasady i dalej leży na ziemi, skręcając łukiem w bok; każda kość liczona z położenia poprzedniej
    P=sz.poza(dict(D),prz); p=P[i['Ogon01']].copy(); kat=0.; D[Og[0]]=D['Miednica']
    for k in range(8):
        a=P0[i[Og[k]]]; b=P0[i[Og[k+1]]] if k<7 else a+(a-P0[i[Og[k-1]]]); d0=b-a; L=np.linalg.norm(d0); r0=np.degrees(np.arctan2(-d0[1],-d0[2])) # kąt opadania w spoczynku
        zi=max(ziem*(1-.35*k/7),.03); s=np.clip((p[1]-zi)/L,-.35,.93); r1=np.degrees(np.arcsin(s)); r1=min(r1,opad+k*22.) if k<3 else r1; kat+=luk*(k/7)**.8 if k>1 else 0.
        D[Og[k]]=Ry(kat)@Rx(r0-r1); v=D[Og[k]]@d0; p=p+v
    return D
def zbuduj(x,p=LZ):
    q=dict(p,my=x[0],mp=x[1],lp=x[2],kp=x[3]); D,prz,zz=LEZY(q); prz['Brzuch']=np.array([0,x[4],0.]); D['Brzuch']=D['Ledzwie']; return ogon(D,prz),prz,zz
gr={'tulow':('Miednica','Ledzwie','Brzuch','Klatka'),'uda':('Udo_L','Udo_P','Podudzie_L','Podudzie_P'),'ram':('Ramie_L','Ramie_P','Przedramie_L','Przedramie_P','Lopatka_L','Lopatka_P'),'lapy':('Srodrecze_L','Srodrecze_P','Srodstopie_L','Srodstopie_P','Palce_P_L','Palce_T_L'),'ogon':tuple(Og)}
def min_gr(D,prz):
    T,R,S,_=do_klatek(sz,lambda f:(dict(D),prz,[]),1); M=z.g.swiat(T,R,S)[0]; o=z.skora(M); nz=np.array([z.g.naz[z.jo[z.J[a,b]]] for a,b in zip(range(len(z.W)),z.W.argmax(1))]); return M,o,{k:float(o[np.isin(nz,v),1].min())*100 for k,v in gr.items()},nz
def kara(x):
    D,prz,zz=zbuduj(x); M,o,m,nz=min_gr(D,prz); P=sz.poza(dict(D),prz); f=0
    f+=(m['tulow']+.2)**2+(m['ram']+.2)**2+.4*(m['uda']-.0)**2+.02*x[1]**2+.02*x[2]**2+.05*x[3]**2+(max(0,x[4]-.06)*200)**2+(x[4]*30)**2*.3
    return f
if __name__=='__main__':
    kolory(z,'','Tygrys_LOD2'); print(sorted(set(z.g.naz[a] for a in z.jo))); r=minimize(kara,[.42,-6,-4,2,.03],method='Nelder-Mead',options=dict(maxiter=160,initial_simplex=[[.42,-6,-4,2,.03],[.46,-6,-4,2,.03],[.42,-14,-4,2,.03],[.42,-6,-12,2,.03],[.42,-6,-4,8,.03],[.42,-6,-4,2,.07]])); print(r.x.round(3),round(r.fun,2)); np.save('/tmp/lezx.npy',r.x)
    D,prz,zz=zbuduj(r.x); M,o,m,nz=min_gr(D,prz); print(m,{k:round(float(v[0]),2) for k,v in zz.items()}); dotyk(D,prz)
    pasek(z,[M]*4,[0]*4,'../kl/lezy.jpg',kol=4); from PIL import Image; I=Image.open('../kl/lezy.jpg'); I.paste(rysuj(z,M,0,'przod'),(640,0)); I.paste(rysuj(z,M,0,'skos'),(1280,0)); I.paste(rysuj(z,M,0,'gora'),(1920,0)); I.save('../kl/lezy.jpg')
