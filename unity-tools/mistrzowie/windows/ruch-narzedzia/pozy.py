from zestaw import *
i=sz.id; P0=sz.P0
def kon(D,prz,wer):   # wer: dla każdej nogi (E, obrót łapy, kąt śródręcza/śródstopia, skręt nogi na bok)
    P=sz.poza(dict(D),prz); zz={}
    for st,sg in (('L',1),('P',-1)):
        for k,ko in (('P',('Ramie','Przedramie','Srodrecze','Palce_P')),('T',('Udo','Podudzie','Srodstopie','Palce_T'))):
            E,lap,mt,boc=wer[(k,st)]; ii=[i[f'{q}_{st}'] for q in ko]; A0,B0,C0,E0=[P0[q] for q in ii]; k0=np.degrees(np.arctan2(E0[2]-C0[2],C0[1]-E0[1])); M=Ry(boc)@Rx(-(mt-k0)); a,b,z_,B,C=noga(P[ii[0]],np.array(E),M,A0,B0,C0,E0,Ry(boc),1); D[f'{ko[0]}_{st}']=a; D[f'{ko[1]}_{st}']=b; D[f'{ko[2]}_{st}']=M; D[f'{ko[3]}_{st}']=lap; zz[(k,st)]=(z_,B,C)
    return D,prz,zz
def LEZY(p):  # sfinks: przedramiona płasko przed sobą, tylne nogi złożone, śródstopie na ziemi
    D={}; prz={'Miednica':np.array([0,-p['my'],p['mz']])}; D['Miednica']=Rx(p['mp']); D['Ledzwie']=Rx(p['lp']); D['Klatka']=Rx(p['kp'])
    for st,sg in (('L',1),('P',-1)): D[f'Lopatka_{st}']=D['Klatka']@Rx(-p['lop']); prz[f'Lopatka_{st}']=np.array([0,p['lopy'],0])
    w={}; 
    for st,sg in (('L',1),('P',-1)): w[('P',st)]=((sg*p['px'],p['py'],p['pz']+(0 if sg>0 else p['roz'])),Ry(sg*p['pr'])@Rx(p['pl']),p['pm'],sg*p['pb']); w[('T',st)]=((sg*p['tx'],p['ty'],p['tz']),Ry(sg*p['tr'])@Rx(p['tl']),p['tm'],sg*p['tb'])
    return kon(D,prz,w)
def dotyk(D,prz,wypisz=True):
    T,R,S,_=do_klatek(sz,lambda f:(dict(D),prz,[]),1); M=z.g.swiat(T,R,S)[0]; o=z.skora(M); dom=z.jo[z.J[np.arange(len(z.W)),z.W.argmax(1)]]; l=sorted((round(float(o[dom==n,1].min())*100,1),z.g.naz[n]) for n in np.unique(dom)); L=np.linalg.norm(o[z.E[:,0]]-o[z.E[:,1]],axis=1); ok=z.L0>.004; r=L[ok]/z.L0[ok]
    if wypisz: print('najniżej cm:',', '.join(f'{n} {y}' for y,n in l[:16]),f'| skóra >1,5×: {(r>1.5).mean()*100:.2f}% <0,5×: {(r<.5).mean()*100:.2f}%')
    return M,l
LZ=dict(my=.335,mz=0.,mp=0.,lp=1.,kp=2.,lop=8.,lopy=.02,px=.15,py=.050,pz=.80,pr=2.,pl=0.,pm=80.,pb=2.,roz=.0,tx=.27,ty=.050,tz=-.26,tr=12.,tl=0.,tm=84.,tb=14.)
if __name__=='__main__':
    kolory(z,'','Tygrys_LOD2'); D,prz,zz=LEZY(LZ); print({k:round(v[0],2) for k,v in zz.items()},'łokieć',zz[('P','L')][1].round(3),'nadg',zz[('P','L')][2].round(3),'kolano',zz[('T','L')][1].round(3),'skok',zz[('T','L')][2].round(3)); M,l=dotyk(D,prz)
    cz,T0,R0,S0,tm=z.g.klip('Je',czasy=np.array([1.])); M0=z.g.swiat(T0,R0,S0)[0]
    pasek(z,[M0,M,M,M],[0]*4,'../kl/lezy.jpg',kol=4); a=rysuj(z,M,0,'przod'); b=rysuj(z,M,0,'skos'); c=rysuj(z,M,0,'gora'); from PIL import Image; I=Image.open('../kl/lezy.jpg'); I.paste(a,(1280,0)); I.paste(b,(1920,0)); I.save('../kl/lezy.jpg')
