import sys; sys.path[:0]=['/home/claude/nagr/py','/home/claude/brax/py']
import numpy as np,json,zlib,os,glob,shutil; import zrob as Z; from zrob import qm,rot; import pakuj
def obr(q,h,st):
    a=np.radians(st); r=np.array([0,np.sin(a/2),0,np.cos(a/2)]); return qm(r,q),rot(np.broadcast_to(r,(len(h),4)),h)
def deska(t,a,b):
    q,h,T=Z.cmu(t,0,99); d=h[-3]-h[len(h)//3]; k=np.degrees(np.arctan2(d[0],d[2])); i,j=int(a*30),min(len(q)-1,int(b*30)); q,h=obr(q[i:j+1],h[i:j+1],-k); h=h-[h[0,0],0,h[0,2]]; return q,h,(len(q)-1)/30
def prosto(t,a,b,przod=None): # przodem: kierunek bioder ze srodka ujecia
    q,h,T=Z.cmu(t,0,99); i,j=int(a*30),min(len(q)-1,int(b*30)); q,h=q[i:j+1],h[i:j+1]; f=rot(q[:,0],[0,0,1.]); k=np.degrees(np.arctan2(f[:,0].mean(),f[:,2].mean())) if przod is None else przod; q,h=obr(q,h,-k); h=h-[np.median(h[:,0]),0,np.median(h[:,2])]; return q,h,(len(q)-1)/30
def lustro(x):
    q,h,T=x; q=q.copy(); M=list(range(52)); nz=Z.K
    for i,k in enumerate(nz[:22]):
        if k.startswith('Left'): M[i]=list(nz[:22]).index('Right'+k[4:])
        elif k.startswith('Right'): M[i]=list(nz[:22]).index('Left'+k[5:])
    for m in range(15): M[22+m]=37+m; M[37+m]=22+m
    q=q[:,M]*np.array([1,-1,-1,1]); return q,h*np.array([-1,1,1]),T
def krok(t,a,b): return prosto(t,a,b)
L=[]; dd=lambda n,k,x:L.append(Z.wpis(n,k,*x))
A='Auto i pojazdy'; S='Siłownia'
dd('Rowerzysta wsiada, stoi i rusza',A,Z.kolarz(7,102.3,119.0,(430,470)))
dd('Rowerzysta jedzie spokojnie',A,Z.kolarz(2,60,100,(60,100)))
dd('Rowerzysta jedzie na stojąco',A,Z.kolarz(2,694,712,(60,100)))
dd('Rowerzysta staje i zsiada',A,Z.kolarz(10,569.5,583.0,(190,230)))
dd('Deskorolka: rozbieg i jazda',A,deska('134_11',.15,2.8))
dd('Deskorolka: hamuje, stoi, rusza',A,deska('134_14',.05,3.9))
dd('Deskorolka: odpycha się',A,deska('134_02',.05,2.15))
dd('Deskorolka: jedzie i skręca',A,deska('134_03',.05,2.5))
dd('Wchodzi na stopień',A,lustro(krok('14_21',.3,2.3)))
dd('Rowerzysta 2 wsiada i rusza',A,Z.kolarz(2,7.2,17.5,(60,100)))
dd('Wyciska nad głowę',S,prosto('79_93',.6,9.0))
dd('Pcha ciężki przedmiot',S,prosto('81_05',.9,11.0))
dd('Ciągnie ciężki przedmiot',S,prosto('81_07',.5,99))
dd('Ciągnie ciężki przedmiot tyłem',S,prosto('81_08',.5,99))
dd('Podnosi skrzynię z przysiadu',S,prosto('115_06',.3,99))
dd('Skacze po kwadracie',S,prosto('75_12',.2,99))
import film2q as F
dd('Huśta się na drążku',S,F.petla(prosto('43_02',.3,min(7.3,.3+5.4)),.4))
dd('Przenosi ciężką skrzynię',S,prosto('79_25',.3,99))
# --- siłownia: reszta prawdziwych ludzi ---

def tamizpowrotem(x,pa=(.10,.06)): # ruch w dol z nagrania, w gore ten sam ruch od tylu; krotkie zatrzymania na koncach
    q,h,T=x; n=len(q); v=lambda a:a*a*(3-2*a)
    t=np.concatenate([v(np.linspace(0,1,n))*(n-1),np.full(int(pa[0]*30),n-1.),v(np.linspace(1,0,n))*(n-1),np.full(int(pa[1]*30),0.)]); i=np.minimum(t.astype(int),n-2); u=(t-i); import cialo as C
    Q=C.slerp(q[i],q[i+1],u[:,None]); H=h[i]*(1-u)[:,None]+h[i+1]*u[:,None]; return Q,H,(len(Q)-1)/30
def lezac(t,a,b): # leżący: kierunek brany z tułowia, głowa w stronę przodu
    q,h,T=Z.cmu(t,0,99); i,j=int(a*30),min(len(q)-1,int(b*30)); q,h=q[i:j+1],h[i:j+1]; f=rot(q[:,2],[0,1.,0]); k=np.degrees(np.arctan2(f[:,0].mean(),f[:,2].mean())); q,h=obr(q,h,-k); h=h-[np.median(h[:,0]),0,np.median(h[:,2])]; return q,h,(len(q)-1)/30
dd('Podciąga się z rozbujaniem',S,F.petla(prosto('01_12',3.0,7.6),.4))
dd('Trzyma się na poręczach',S,F.petla(prosto('01_09',27.3,31.7),.5))
dd('Pompka',S,tamizpowrotem(lezac('144_30',22.35,23.5)))
dd('Joga: powitanie słońca',S,prosto('144_30',.6,48.4))
dd('Wykroki',S,prosto('144_17',.2,46.5))
W_='/home/claude/nagr/wideo/'; g=np.radians
dd('Wyciska na ławce',S,F.petla(F.zamien(W_+'Bench_press.pkl',g(-6),0,7.1,lezy=True)))
dd('Podciąga się na drążku',S,F.petla(F.zamien(W_+'Pull-ups.pkl',g(-3.8),.2,5.9,ziemia=.25,nogi=F.nogi_zwis(W_+'Pull-ups.npz'))))
dd('Martwy ciąg',S,F.petla(F.zamien(W_+'Deadlift.pkl',g(7.5),.2,7.2)))
dd('Wiosłuje sztangą',S,F.petla(F.zamien(W_+'Bent-over_row.pkl',g(-1.5),0,5.1)))
NG=F.nogi_z(W_+'Deadlift.pkl',g(7.5))
dd('Wyciska sztangę nad głowę',S,F.petla(F.zamien(W_+'Shoulder_press.pkl',F.pion_z_rownowagi(W_+'Shoulder_press.pkl',NG,40),.1,6.7,nogi=NG)))
P='/home/claude/brax/pub/'; B=2269
if not os.path.exists('/home/claude/nagr/dane_baza.json'): shutil.copy(P+'dane.json','/home/claude/nagr/dane_baza.json')
D=json.load(open('/home/claude/nagr/dane_baza.json')); K=D['K'][:B]; pn=max(k[4] for k in K)+1; buf=b'\0\0\0\0'
for c in L:
    m,x=pakuj.zapis(c); co=zlib.compressobj(9,zlib.DEFLATED,-15); z=co.compress(x)+co.flush(); K.append([c['nazwa'],'N','',round(c['T'],3),pn,len(buf),len(z),m,c['kat']]); buf+=z
    print(len(K)-1,c['nazwa'],round(c['T'],1),'h',np.round(c['h'].min(0),2),np.round(c['h'].max(0),2),len(z))
D['K']=K; open(P+f'k/{pn:03d}.bin','wb').write(buf); json.dump(D,open(P+'dane.json','w'),ensure_ascii=False,separators=(',',':')); print('paczka',pn,len(buf))
