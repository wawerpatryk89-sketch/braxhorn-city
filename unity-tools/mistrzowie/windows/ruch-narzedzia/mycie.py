from spanie2 import *
g=z.g; dz={}
for k in range(len(g.N)): dz.setdefault(g.par[k],[]).append(k)
def pod(n):
    r=[];st=[i[n]]
    while st: k=st.pop(); r.append(g.naz[k]); st+=dz.get(k,[])
    return r
def obroc(D,n,Rm):
    for m in pod(n):
        if m in D: D[m]=Rm@D[m]
def poza(w,prz_,fala,nr,sen=(16.,10.,0.)):
    D,prz,zz=LEZY(dict(LZ,my=x0[0],mp=x0[1],lp=x0[2],kp=x0[3])); prz['Brzuch']=np.array([0,x0[4],0.]); D['Brzuch']=D['Ledzwie']; ogon(D,prz); D['Szyja1']=Rx(sen[0]); D['Szyja2']=Rx(sen[1]); D['Glowa']=Rx(sen[2]); D['Zuchwa']=Rx(sen[2])
    for n in KG[4:]: D[n]=D['Glowa']
    s='L' if nr==0 else 'P'; zn=-1. if nr==0 else 1.; X=np.array([-1.,0,0]); Y=np.array([0,1.,0]); Zf=np.array([0,0,1.])  # prawo w Unity = -x w pliku
    le=lambda a,b,t:a+(b-a)*t; sz.poza(D,prz)
    obroc(D,'Szyja2',Rx(w*le(16.,20.,prz_))@Ry(-zn*8.*w)); obroc(D,'Glowa',Rx(w*le(14+13*fala,10-6*fala,prz_))@Rz(-zn*w*le(6.,16-10*fala,prz_)))
    P=sz.poza(D,prz); pysk=P[i['Zuchwa']]+Zf*.14
    lize=pysk+Zf*(.035-.07*fala)-Y*(.150-.012*fala); trze=le(P[i['Glowa']]+X*(zn*.16)+Y*.06+Zf*.12,pysk+X*(zn*.085)-Y*.0+Zf*.03,fala); cel=le(lize,trze,prz_)
    D[f'Srodrecze_{s}']=Rx(-le(NAD[0],NAD[1],prz_)*w)@Rz(zn*le(8,46,prz_)*w)@D[f'Srodrecze_{s}']; D[f'Palce_P_{s}']=Rx(-le(NAD[0],NAD[1],prz_)*w)@Rz(zn*le(8,46,prz_)*w)@D[f'Palce_P_{s}']
    ii=[i[f'{q}_{s}'] for q in ('Ramie','Przedramie','Srodrecze','Palce_P')]; P=sz.poza(D,prz); d=P[ii[3]]; c=P[ii[2]]+(cel-d)*w; A=P[ii[0]]; B=P[ii[1]]; C=P[ii[2]]; l1=np.linalg.norm(B-A); l2=np.linalg.norm(C-B); k=c-A; L=np.clip(np.linalg.norm(k),abs(l1-l2)*1.03,(l1+l2)*.997); zas=np.linalg.norm(k)/(l1+l2); k=n1(k)
    from scipy.spatial.transform import Rotation as Ro
    def ft(a,b): a,b=n1(a),n1(b); ax=np.cross(a,b); sn=np.linalg.norm(ax); return np.eye(3) if sn<1e-9 else os_kat(ax,np.arctan2(sn,a@b))
    n=ft(C-A,k)@(B-A-(B-A)@n1(C-A)*n1(C-A)); n=n-(n@k)*k; n=n1(n); x=(l1*l1+L*L-l2*l2)/(2*L); y=np.sqrt(max(0,l1*l1-x*x)); B2=A+k*x+n*y; R1=ft(B-A,B2-A); D[f'Ramie_{s}']=R1@D[f'Ramie_{s}']; D[f'Przedramie_{s}']=R1@D[f'Przedramie_{s}']; P=sz.poza(D,prz); B=P[ii[1]]; C=P[ii[2]]; R2=ft(C-B,A+k*L-B); D[f'Przedramie_{s}']=R2@D[f'Przedramie_{s}']
    if prz_<.5: D['Zuchwa']=Rx(w*9*(1-fala))@D['Zuchwa']
    return D,prz,zas
NAD=(-24.,-48.)
if __name__=='__main__':
    ob=[]
    for p,f in ((0,0.),(0,1.),(1,0.),(1,1.)):
        D,prz,zas=poza(1.,p,f,1); T,R,S,_=do_klatek(sz,lambda q:(dict(D),prz,[]),1); M=g.swiat(T,R,S)[0]; o=z.skora(M); L=np.linalg.norm(o[z.E[:,0]]-o[z.E[:,1]],axis=1); ok=z.L0>.004; r=L[ok]/z.L0[ok]; print('trze' if p else 'liże',f,'sięga',round(zas,2),f'skóra>1,5: {(r>1.5).mean()*100:.2f}%  >2,5: {(r>2.5).mean()*100:.2f}%'); ob.append(M)
    J=Image.new('RGB',(2560,840)); [J.paste(rysuj(z,M,0,'przod').crop((180,150,460,400)).resize((640,420)),(640*k,0)) for k,M in enumerate(ob)]; [J.paste(rysuj(z,M,0,'skos'),(640*k,420)) for k,M in enumerate(ob)]; J.save('../kl/mycie.jpg',quality=90)
