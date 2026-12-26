# Dźwięki zwierząt z prawdziwych nagrań (źródła i licencje: Zwierzeta/DZWIEKI.txt)
import subprocess,numpy as np,wave,os,glob,shutil
from scipy.signal import butter,sosfiltfilt
SR=44100; CEL='/home/claude/zwierzeta/dzwieki/Zwierzeta'; shutil.rmtree(CEL,ignore_errors=True)
def wcz(p):
    p=(glob.glob('zwierz/'+p+'.*') or glob.glob('zwierz/inat_'+p+'.*'))[0]; r=subprocess.run(['ffmpeg','-v','error','-i',p,'-ac','1','-ar',str(SR),'-f','f32le','-'],capture_output=True).stdout; return np.frombuffer(r,np.float32).astype(float)
def f(x,lo=None,hi=None): return sosfiltfilt(butter(4,[lo,hi] if lo and hi else (lo or hi),'bandpass' if lo and hi else ('highpass' if lo else 'lowpass'),fs=SR,output='sos'),x)
from scipy.signal import stft,istft
from scipy.ndimage import uniform_filter,maximum_filter1d
def czysc(x,szum=None,ile=26,prog=2.2,q=.15):
    """Usuwa stałe tło (ludzie, wiatr, owady): profil szumu z podanych sekund albo z najcichszych chwil w każdym paśmie."""
    N=2048; F,T,Z=stft(x,SR,nperseg=N,noverlap=N*3//4); A=abs(Z)
    if szum: m=np.zeros(len(T),bool); [m.__ior__((T>=a)&(T<b)) for a,b in szum]; p=A[:,m].mean(1)*1.15
    else: p=np.quantile(uniform_filter(A,(3,9)),q,axis=1)*1.25
    p=np.convolve(np.pad(p,2,'edge'),np.ones(5)/5,'valid')[:,None]; s=uniform_filter(A,(5,5)); r=s/np.maximum(p*prog,1e-9); g=np.clip((r-.6)/.8,0,1)**1.5; g=uniform_filter(maximum_filter1d(g,5,axis=1),(3,5)); d=10**(-ile/20); y=istft(Z*(d+(1-d)*g),SR,nperseg=N,noverlap=N*3//4)[1][:len(x)]; return np.pad(y,(0,max(0,len(x)-len(y))))
def tempo(x,k): n=int(len(x)/k); return np.interp(np.arange(n)*k,np.arange(len(x)),x)   # k<1: niżej i wolniej
def obr(x,wej=.008,wyj=.08):
    x=x.copy(); a,b=int(wej*SR),min(int(wyj*SR),len(x)//2); x[:a]*=np.linspace(0,1,a); x[-b:]*=np.linspace(1,0,b)**1.5; return x
def zap(z,n,l,szczyt=-3):
    os.makedirs('%s/%s/Dzwieki'%(CEL,z),exist_ok=True)
    for i,x in enumerate(l): x=x*10**(szczyt/20)/max(abs(x).max(),1e-6); w=wave.open('%s/%s/Dzwieki/%s_%s_%d.wav'%(CEL,z,z,n,i+1),'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
    print(z,n,len(l),' '.join('%.2f'%(len(x)/SR) for x in l))
def c(x,a,b,wyj=.12,wej=.02): return obr(x[int(a*SR):int(b*SR)],wej,wyj)
def zdarz(x,ile,dl,odst=.35,przed=.03,maks=.97):
    e=np.sqrt(np.convolve(x**2,np.ones(441)/441,'same')); g=np.quantile(e,maks); e=e.copy(); out=[]
    e[:int(przed*SR)]=0; e[-int(dl*SR):]=0
    while len(out)<ile and e.max()>0:
        i=int(e.argmax()); s=max(0,i-int(odst*SR)); 
        if e[i]<=g*1.6: a=i-int(przed*SR); out.append(obr(x[a:a+int(dl*SR)],.006,dl*.45))   # pomija pojedyncze trzaski mikrofonu
        e[s:i+int(odst*SR)]=0
    return out
G=wcz('752136'); G=f(G,120,9000); H=f(wcz('365138'),150,11000); Z=czysc(f(wcz('35143'),180,10000),None,18,1.8,.2); L=f(wcz('445788'),200,12000); M=f(wcz('234237'),120,10000); B=f(wcz('854169'),150,10000); T=f(wcz('480668'),40,7000); W=f(wcz('543577'),80,9000); P=f(wcz('538697'),90,9000); P2=f(wcz('531429'),90,9000)
zuc=zdarz(G,6,.42); skub=zdarz(H,6,.5); kroki=zdarz(T,6,.55,.6); trawa=zdarz(W,6,.38,.35)
# słoń
S1,S2,S3,S4=czysc(wcz('885934'),[(0,.35),(2.95,3.06)]),czysc(wcz('437973'),q=.2),czysc(wcz('819668'),[(.95,1.45)],20,1.8),wcz('527845')
zap('Slon','Trabienie',[c(S1,.45,2.85),c(S2,2.0,3.9,.3),c(S2,6.4,9.3,.4),c(S4,0,1.25,.2)]); zap('Slon','Pomruk',[c(f(S3,30,900),4.6,7.0,.5,.25),c(f(S3,30,900),2.6,4.8,.5,.25)],-5); zap('Slon','Parskniecie',[tempo(c(P,5.0,5.75),.68),tempo(c(P,7.5,8.5,.3),.68)])
zap('Slon','Trawa',[tempo(x,.8) for x in skub[:5]]); zap('Slon','Zucie',[tempo(x,.72) for x in zuc[:5]]); zap('Slon','Krok',[f(tempo(x,.6),None,1400) for x in kroki[:5]])
# tygrys
T1,T2,T3,T4=czysc(wcz('149190'),[(2.2,2.9)],24,1.9),czysc(wcz('263115'),[(6.5,9.5)]),czysc(wcz('347258'),[(4.1,4.6),(6.6,6.9),(9.1,9.4)],24,2.0),czysc(wcz('194943'),q=.2); T4=f(T4,45,9000); T3=f(T3,45,9000)
zap('Tygrys','Ryk',[c(T1,5.35,6.98,.1),c(T2,.75,2.9,.4),c(T3,.35,2.0,.3),c(T3,4.8,6.6,.4)]); zap('Tygrys','Warczenie',[c(f(T1,45,None),2.7,5.3,.4,.1),c(T4,16.0,17.6,.3,.1),c(T4,19.3,20.6,.3,.1)]); zap('Tygrys','Pomruk',[c(f(T1,45,None),.1,2.4,.5,.2),c(T4,4.4,6.8,.5,.2)],-6)
k1,k2=wcz('146963'),wcz('725181'); zap('Tygrys','Syk',[tempo(obr(f(k1,150,12000)),.7)]+[tempo(x,.7) for x in zdarz(f(k2,200,12000),2,.9,1.5,.12)])
mie=zdarz(M,8,.42,.4); kos=zdarz(B,5,.4,.5); zap('Tygrys','Kes',[tempo(x,.85) for x in mie[:4]]); zap('Tygrys','Zucie',[tempo(x,.85) for x in mie[4:8]+kos[:2]]); lap=[f(x,None,900) for x in trawa]; zap('Tygrys','Krok',lap[:5],-9)
# hiena: dzikie hieny z Zimbabwe; cykady (4-5 kHz) wycięte
c7=lambda i:czysc(f(wcz(i),180,3300),None,28,2.4,.3); A,A2,A3,A4=c7('1557042'),c7('1557043'),c7('2229965'),c7('2229970')
zap('Hiena','Lup',[c(A,21.9,24.6,.4,.15),c(A,14.9,16.6,.3,.1),c(A2,7.9,9.5,.3,.1),c(A2,4.9,6.3,.3,.1)]); zap('Hiena','Chichot',[c(A3,1.4,3.1,.2,.05),c(A3,4.9,6.6,.2,.05)]); zap('Hiena','Jek',[c(A4,2.9,4.3,.3,.1),c(A4,6.9,8.2,.3,.1)],-5)
D=f(wcz('679954'),70,6000); zap('Hiena','Warczenie',[tempo(c(D,.1,1.6,.3),.75),tempo(c(D,1.4,2.8,.3),.75)],-5); zap('Hiena','Kes',mie[:4]); zap('Hiena','Zucie',kos[:5]); zap('Hiena','Krok',lap[1:6],-9)
# zebra i żyrafa
X=czysc(f(wcz('850661'),180,8000),None,20,1.8,.15); zap('Zebra','Szczek',[c(X,.05,3.2,.25)]); zap('Zebra','Parskniecie',[c(P,5.0,5.75),c(P2,0,1.0,.3),c(P,7.5,8.5,.3)]); zap('Zebra','Skubanie',skub[:5]); zap('Zebra','Zucie',zuc[:5]); zap('Zebra','Krok',[tempo(x,.8) for x in trawa[:5]],-5)
zz=zdarz(Z,6,.5,.4,.04); zap('Zyrafa','Zucie',zz[:5]); zap('Zyrafa','Liscie',zdarz(L,5,.9,1.1,.1)); zap('Zyrafa','Parskniecie',[tempo(c(P,5.0,5.75),.82),tempo(c(P,7.5,8.5,.3),.82)]); zap('Zyrafa','Krok',[f(tempo(x,.7),None,2500) for x in trawa[:5]],-4)
# małpa: rodzina dzikich kapucynek z Brazylii
K=czysc(wcz('795413'),None,24,2.2,.3); w=f(K,2300,7500); o=zdarz(w,14,.8,1.0,.12,.995); n=f(K,500,2000); m=zdarz(n,6,.7,1.2,.12,.995)
zap('Malpa','Cwierkanie',o[:4]); zap('Malpa','Szczebiot',o[4:8]); zap('Malpa','Ostrzezenie',o[8:11]); zap('Malpa','Zew',o[11:14]); zap('Malpa','Kes',[tempo(x,1.25) for x in skub[:3]]); zap('Malpa','Zucie',[tempo(x,1.3) for x in zuc[:4]]); zap('Malpa','Krok',[tempo(x,1.3) for x in lap[:4]],-12)
