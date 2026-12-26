import numpy as np, scipy.io.wavfile as w, scipy.signal as sg, subprocess
SR=44100
def wcz(i):
    subprocess.run(['ffmpeg','-v','error','-y','-i','fs/%s.ogg'%i,'-ac','1','-ar','44100','t.wav']); return w.read('t.wav')[1].astype(float)/32768
kand=[]
for i in ('531566','861369','787465','553241'):
    try: x=wcz(i)
    except Exception as e: print(i,e); continue
    e=np.sqrt(np.convolve(x**2,np.ones(441)/441,'same')); m=np.median(e); p,_=sg.find_peaks(e,height=max(m*4,.25*e.max()),distance=int(.30*SR)); print(i,'%.1f s'%(len(x)/SR),'kroków',len(p),'odstęp %.2f'%(np.median(np.diff(p))/SR if len(p)>1 else 0))
    for q in p:
        a=q
        while a>0 and e[a]>.12*e[q] and q-a<.12*SR: a-=1
        b=q
        while b<len(x)-1 and e[b]>.05*e[q] and b-q<.42*SR: b+=1
        y=x[max(0,a-200):b].copy(); 
        if len(y)<.12*SR or np.abs(y).max()>.995: continue
        f=np.abs(np.fft.rfft(y)); fr=np.fft.rfftfreq(len(y),1/SR); jas=(f**2)[(fr>1500)&(fr<9000)].sum()/(f**2).sum(); kand.append((jas,i,y,e[q]))
kand.sort(key=lambda t:-t[0]); wyb=[]; ile={}
for j,i,y,h in kand:
    if ile.get(i,0)>=3: continue
    ile[i]=ile.get(i,0)+1; wyb.append((j,i,y))
    if len(wyb)==8: break
for n,(j,i,y) in enumerate(wyb,1):
    y=sg.sosfiltfilt(sg.butter(2,90,'hp',fs=SR,output='sos'),y); f=min(len(y)//3,int(.08*SR)); y[-f:]*=np.linspace(1,0,f); y[:60]*=np.linspace(0,1,60); y=y/np.abs(y).max()*.85; w.write('gotowe/krok%d.wav'%n,SR,(y*32767).astype(np.int16)); print('krok%d z %s, %.2f s, jasność %.2f'%(n,i,len(y)/SR,j))
