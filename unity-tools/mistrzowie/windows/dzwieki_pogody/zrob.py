import numpy as np, scipy.io.wavfile as w, scipy.signal as sg, subprocess
SR=44100
def wcz(i,a=0,d=None):
    subprocess.run(['ffmpeg','-v','error','-y','-ss',str(a)]+(['-t',str(d)] if d else [])+['-i','fs/%s.ogg'%i,'-ac','2','-ar','44100','t.wav']); r,x=w.read('t.wav'); return x.astype(float)/32768
def hp(x,f): return sg.sosfiltfilt(sg.butter(2,f,'hp',fs=SR,output='sos'),x,axis=0)
def polka(x,f,db,gora):   # prosta półka
    y=sg.sosfiltfilt(sg.butter(1,f,'hp' if gora else 'lp',fs=SR,output='sos'),x,axis=0); return x+y*(10**(db/20)-1)
def rms(x,db): return x*10**((db-20*np.log10(x.std()+1e-9))/20)
def lim(x,c=.92): return np.where(np.abs(x)>.6,np.sign(x)*(.6+(c-.6)*np.tanh((np.abs(x)-.6)/(c-.6))),x)
def petla(x,dl,na=3.0):
    N=int(dl*SR); z=int(na*SR); x=x[:N+z]; assert len(x)>=N+z,(len(x)/SR); f=np.linspace(0,1,z)[:,None]; y=x[:N].copy(); y[:z]=x[:z]*np.sqrt(f)+x[N:N+z]*np.sqrt(1-f); return y
def rowno(x,okno=1.5):   # wyrównanie głośności, żeby pętla nie pulsowała
    m=np.sqrt(sg.fftconvolve((x**2).mean(1),np.ones(int(okno*SR))/int(okno*SR),'same')+1e-9); return x*(np.median(m)/m)[:,None]
def zap(n,x,db=None):
    if db is not None: x=rms(x,db)
    x=lim(x); w.write('gotowe/%s.wav'%n,SR,(x*32767).astype(np.int16)); print(n,'%.1f s, %.1f dB, szczyt %.2f'%(len(x)/SR,20*np.log10(x.std()),np.abs(x).max()))
def dl(i): return float(subprocess.run(['ffprobe','-v','error','-show_entries','format=duration','-of','csv=p=0','fs/%s.ogg'%i],capture_output=True,text=True).stdout)
for i in ('826025','573622','528811','876000','212082','544539','434359','840628','161491','576041','264826'): print(i,round(dl(i),1))
A=wcz('826025',20,26); B=wcz('573622',1,26); n=min(len(A),len(B)); u=rowno(rms(hp(A[:n],60),-20))+rowno(rms(hp(B[:n],50),-19)); zap('ulewa',petla(polka(u,3500,1.5,True),20),-19)
C=wcz('528811',10,24); zap('mzawka',petla(rowno(rms(hp(C,90),-24)),20),-25)
W=wcz('212082',0,60); e=[W[i:i+SR*5].std() for i in range(0,len(W)-SR*30,SR*5)]; a=int(np.argmax([np.mean(e[i:i+5]) for i in range(len(e)-5)]))*5 if len(e)>6 else 0
V=wcz('876000',30,30); H=wcz('212082',a,30); n=min(len(V),len(H)); wi=rms(hp(H[:n],70),-21)*1.0+rms(hp(V[:n],45),-23); zap('wiatr',petla(wi,24),-20)
G=wcz('544539',4,30); zap('liscie',petla(rms(hp(G,120),-23),24),-23)
for k,(i) in enumerate(('434359','840628','576041','161491','264826')):
    x=wcz(i); m=np.abs(x).max(1); s=int(np.argmax(m>.25*m.max())); s=max(0,s-int(.02*SR)); x=x[s:s+int(13*SR)]; f=int(3*SR); x[-f:]*=np.linspace(1,0,f)[:,None]**1.5; x[:int(.004*SR)]*=np.linspace(0,1,int(.004*SR))[:,None]; x=hp(x,28)
    if k>=3: x=sg.sosfiltfilt(sg.butter(1,900 if k==3 else 1400,'lp',fs=SR,output='sos'),x,axis=0)     # daleki: samo dudnienie
    zap('grzmot%d'%(k+1),lim(x/np.abs(x).max()*1.35))
