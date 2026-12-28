# dźwięki wyspy i kroki całej gry: same prawdziwe nagrania CC0 (freesound), pocięte i wyrównane
import numpy as np, subprocess, os, scipy.signal as sg, sys
from ana import wcz
SR=44100; W='/home/claude/dzwieki/mm/Windows/Dzwiek/Resources/DzwiekMM/'; os.makedirs(W,exist_ok=True); meta=[]
def hp(x,f): return sg.sosfiltfilt(sg.butter(2,f,'hp',fs=SR,output='sos'),x,axis=0)
def rms(x,db): return x*10**((db-20*np.log10(x.std()+1e-9))/20)
def lim(x,c=.92): return np.where(np.abs(x)>.6,np.sign(x)*(.6+(c-.6)*np.tanh((np.abs(x)-.6)/(c-.6))),x)
def petla(x,na=3.):
    z=int(na*SR); N=len(x)-z; f=np.linspace(0,1,z)[:,None]; y=x[:N].copy(); y[:z]=x[:z]*np.sqrt(f)+x[N:]*np.sqrt(1-f); return y
def rowno(x,okno=2.5,ile=.7):
    m=np.sqrt(sg.fftconvolve((x**2).mean(1),np.ones(int(okno*SR))/int(okno*SR),'same')+1e-12); return x*((np.median(m)/m)**ile)[:,None]
def zap(n,x,q,strum):
    x=lim(x).astype('<f4'); ch=x.shape[1] if x.ndim>1 else 1; p=W+n+'.ogg'; subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(SR),'-ac',str(ch),'-i','-','-c:a','libvorbis','-q:a',str(q),p],input=x.tobytes(),check=True); meta.append((n,strum)); print(n,'%.2f s kan %d rms %.1f szczyt %.2f'%(len(x)/SR,ch,20*np.log10(x.std()+1e-9),np.abs(x).max()),os.path.getsize(p)//1024,'kB')
def tlo(n,i,a,d,db,ch=2,f=45,ile=.7):
    x=wcz(i,2)[int(a*SR):int((a+d)*SR)]; x=petla(rowno(hp(x,f),ile=ile)); 
    if ch==1: x=x.mean(1,keepdims=True)
    zap(n,rms(x,db),4,1)
tlo('wodospad_blisko','411813',1,40,-17,1,35); tlo('wodospad_srodek','564196',2,60,-18,1,35); tlo('wodospad_daleko','516298',1,45,-19,1,30)
tlo('dzungla1','424763',0,60,-25,2,120,.4); tlo('dzungla2','737513',10,95,-25,2,150,.4); tlo('dzungla3','333225',0,63,-26,2,150,.4)
tlo('noc','466955',5,90,-26,2,120,.5); tlo('sawanna','139337',10,95,-25,2,140,.6); tlo('drzewa','523389',5,70,-25,2,90,.6); tlo('fale','463249',10,100,-20,2,40,.25); tlo('brzeg','318064',2,55,-24,1,120,.3)
def kroki(nazwa,zr,ile,mins=.13,maks=.42,dol=70,cel=.8,prog=3.,na_zr=4,odst=.28):
    kand=[]
    for i in zr:
        x=wcz(i); x=hp(x,dol); e=np.sqrt(np.convolve(x**2,np.ones(662)/662,'same')); m=np.median(e); p,_=sg.find_peaks(e,height=max(m*prog,.18*np.percentile(e,99.7)),distance=int(odst*SR)); med=np.median(e[p]) if len(p) else 0
        for q in p:
            if not .45*med<e[q]<2.2*med: continue
            a=q
            while a>0 and e[a]>.10*e[q] and q-a<.10*SR: a-=1
            b=q
            while b<len(x)-1 and e[b]>.07*e[q] and b-q<maks*SR: b+=1
            y=x[max(0,a-150):b].copy()
            if len(y)<mins*SR or np.abs(y).max()>.985: continue
            # czystość: ile ciszej jest tuż przed krokiem
            pr=e[max(0,a-int(.05*SR)):max(1,a)]; cz=e[q]/(pr.mean()+1e-6) if len(pr) else 1; kand.append((cz,i,y))
    kand.sort(key=lambda t:-t[0]); wyb=[]; z={}
    for c,i,y in kand:
        if z.get(i,0)>=na_zr: continue
        z[i]=z.get(i,0)+1; wyb.append((c,i,y)); 
        if len(wyb)==ile: break
    # ta sama głośność energii, żeby żaden krok nie strzelał
    for n,(c,i,y) in enumerate(wyb,1):
        f=min(len(y)//3,int(.07*SR)); y[-f:]*=np.linspace(1,0,f); y[:80]*=np.linspace(0,1,80); en=np.sqrt(np.sort(y**2)[-int(.05*SR):].mean()); y=y/en*.22; mx=np.abs(y).max(); y=y*(cel/mx if mx>cel else 1.); zap(nazwa+str(n),y[:,None],5,0)
    print('==',nazwa,len(wyb),'z',z)
kroki('trawa',['395564','556042'],8,.15,.40,90)
kroki('liscie',['264470','274833','395562'],8,.15,.42,90,na_zr=3)
kroki('piasek',['383490','384082'],8,.13,.40,60)
kroki('ziemia',['352870','411206'],8,.12,.38,70)
kroki('drewno',['459970','235718'],8,.12,.40,45)
kroki('kamien',['677069','244592'],8,.09,.32,70)
kroki('woda',['539175'],6,.15,.45,90,na_zr=6)
# szelest krzaka: krótkie szarpnięcia z nagrań potrząsanych krzaków
ns=0
for i,ile in (('117884',5),('347557',3),('106114',2),('362253',2)):
    x=hp(wcz(i),200); e=np.sqrt(np.convolve(x**2,np.ones(4410)/4410,'same')); uz=np.zeros(len(x),bool)
    for _ in range(ile):
        g=np.where(uz,0,e); g[:int(.2*SR)]=0; g[-int(.6*SR):]=0; q=int(np.argmax(g)); 
        if g[q]<=0: break
        a=max(0,q-int(.22*SR)); b=min(len(x),q+int(.42*SR)); uz[max(0,q-int(.55*SR)):q+int(.55*SR)]=True; y=x[a:b].copy(); L=len(y); en=np.sin(np.linspace(0,np.pi,L))**.8; y*=en; r=np.sqrt((y**2).mean()); y=y/r*.13; mx=np.abs(y).max(); y*=min(1,.8/mx); ns+=1; zap('szelest%d'%ns,y[:,None],5,0)
import hashlib
for n,st in meta:
    p='Windows/Dzwiek/Resources/DzwiekMM/%s.ogg'%n
    open(W+n+'.ogg.meta','w').write('''fileFormatVersion: 2
guid: %s
AudioImporter:
  externalObjects: {}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: %d
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: %s
    conversionMode: 0
    preloadAudioData: %d
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 0
  loadInBackground: %d
  ambisonic: 0
  3D: 1
  userData: 
  assetBundleName: 
  assetBundleVariant: 
'''%(hashlib.md5(p.encode()).hexdigest(),2 if st else 0,'.62' if st else '.8',0 if st else 1,1 if st else 0))
print('plików',len(meta))
