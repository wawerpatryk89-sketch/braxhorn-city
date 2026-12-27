# Wejście Braxa na arenę: montaż i dźwięk. Piosenka z menu gry + prawdziwe nagrania publiczności (CC0). python3 zloz.py wynik.mp4
import sys,subprocess,os,numpy as np
from scipy.signal import butter,sosfilt
OUT=sys.argv[1]; U=.5755; FPS=30; OK='/home/claude/film/ok/'; R=48000; D='/mnt/user-data/uploads/BRAXHORN/ProjektURP/Assets/Windows/Zycie/Resources/Arena/Dzwiek/'
#     ujęcie, od, długość, jasność
L=[('he0',.2,4.2,.0),('he1',.1,4.2,.0),('he2',.0,3.2,.0),('he3',.0,9*U,.0),('he4',.75,8*U,.0),('ha8',1.2,2*U,.0),('hb4',.1,5*U,.02),('hb5',.15,4*U,.0),('he5',.05,8*U,.0),('he6',.05,7*U,.0),('he7',.1,7*U,.0),('he8',.1,6*U,.0),('he9',.1,7*U,.0),
 ('he10',.1,3.0,.0),('hb11',.2,3.6,.0),('hb12',.05,3.2,.0),('hg1',.1,5.0,.0),('hg2',.1,2.2,.0),('hg5',.1,2.2,.0),('hg3',.0,2.5,.0),('hg4',.0,3.4,.0)]
SAM='sam' in sys.argv
if SAM: L=[x for x in L if x[0] not in('he10','hb11','hb12','hg1','hg2','hg5','hg3','hg4')]
t=0; R_={}; pl=[]
os.makedirs('cz',exist_ok=True)
for i,(n,od,dl,e) in enumerate(L):
    k=round((t+dl)*FPS)-round(t*FPS); s=OK+f'film_{n}.mp4'; c=f'cz/{i:02d}_{n}.mp4'; sig=f'{od} {k} {e} {os.path.getmtime(s)}'
    if not(os.path.exists(c) and os.path.exists(c+'.sig') and open(c+'.sig').read()==sig):
        vf=[f'eq=contrast=1.05:saturation=1.06:brightness={e}',"curves=r='0/0 0.25/0.235 0.75/0.775 1/1':b='0/0.012 0.25/0.262 0.75/0.735 1/0.985'",'unsharp=5:5:0.35:5:5:0','noise=alls=4:allf=t','tpad=stop_mode=clone:stop_duration=2',f'trim=end_frame={k}','setpts=PTS-STARTPTS']
        if n=='he0': vf.append('fade=in:0:14')
        if n=='he10': vf.append(f'fade=out:{k-5}:5')
        if n in('he3','hb11'): vf.append('fade=in:0:10')
        if i==len(L)-1: vf.append(f'fade=out:{k-24}:24')
        subprocess.run(['ffmpeg','-y','-v','error','-ss',str(od),'-i',s,'-vf',','.join(vf+['format=yuv420p']),'-an','-frames:v',str(k),'-r','30','-c:v','libx264','-crf','15','-preset','veryfast',c],check=True); open(c+'.sig','w').write(sig)
    pl.append(c); R_[n]=(t,t+dl); t+=dl
K=round(t*FPS)/FPS; N=int(K*R)
def wez(p,od=0,ile=None):
    a=['ffmpeg','-v','error','-ss',str(od)]+(['-t',str(ile)] if ile else [])+['-i',p,'-f','f32le','-ac','2','-ar',str(R),'-']; return np.frombuffer(subprocess.run(a,capture_output=True,check=True).stdout,np.float32).reshape(-1,2).copy()
def flt(x,f,typ,r=4): return sosfilt(butter(r,f,typ,fs=R,output='sos'),x,axis=0).astype(np.float32)
def obw(p): return np.interp(np.arange(N)/R,[a for a,_ in p],[b for _,b in p]).astype(np.float32)[:,None]
S=lambda n:R_[n][0]; m=wez('/home/claude/piosenka/dluga.wav',.24); mus=np.zeros((N,2),np.float32); i=int(S('he3')*R); mus[i:]=m[:N-i]; mus*=1 if SAM else obw([(0,1),(S('he9')+2.6,1),(S('he10')-.05,0),(K,0)])
riw=np.zeros((N,2),np.float32)
if not SAM:
    rw=wez(D+'rywal.ogg'); rw=np.concatenate([rw,rw]); ri=int(S('hb11')*R); nn=min(len(rw),N-ri); riw[ri:ri+nn]=rw[:nn]*(np.sqrt((m**2).mean())/max(1e-4,np.sqrt((rw**2).mean())))
    tr=obw([(0,1),(S('hb12')-.12,1),(S('hb12')+.01,0),(K,0)]); riw=(riw*(1-tr)+flt(riw,480,'low')*1.3*tr)*obw([(0,1),(S('hg1'),1),(S('hg1')+1.5,.30),(S('hg4'),.25),(K,.25)])
# w tunelu muzyka dudni zza ściany, po wyjściu do hali otwiera się na pierwszym uderzeniu
tl=obw([(0,0),(K,0)]); w=((mus*(1-tl)+flt(mus,520,'low')*1.25*tl)+riw)*obw([(0,.95),(K-1.4,.95),(K-.05,0)])   # muzyka uderza od razu, pełna, po nazwisku
def dodaj(p,t0,glos,od=0.,ile=None,wej=.05,wyj=.6,hp=110):
    x=flt(wez(D+p,od,ile),hp,'high',2); n=len(x); o=np.minimum(1,np.minimum(np.arange(n)/(wej*R),(n-1-np.arange(n))/(wyj*R)))[:,None].astype(np.float32); x*=o*glos/max(1e-4,np.sqrt((x**2).mean()))*.1; i=int(t0*R)
    if i<0: x=x[-i:]; i=0
    k=min(len(x),N-i)
    if k>0: w[i:i+k]+=x[:k]
b=S('he3'); dodaj('szmer.ogg',0,.55,1,b-.4,.5,.5); dodaj('wiwat1.ogg',.2,.35,0,2.6,.5,1.)
dodaj('wiwat2.ogg',b-.75,1.35,0,6.4,.18,2.2)                       # ryk hali po nazwisku
dodaj('wiwat3.ogg',S('he4')-.2,.85,0,8.0,.5,1.5); dodaj('wiwat4.ogg',S('ha8')-.1,.9,0,2.6,.1,1.)
dodaj('wiwat2.ogg',S('he5')-.2,.95,1,8,.4,1.6); dodaj('wiwat1.ogg',S('he7')+.35,1.15,0,3.0,.08,.9); dodaj('wiwat4.ogg',S('he9')+.35,1.25,0,3,.08,1.); dodaj('wiwat3.ogg',S('he9')+.8,1.0,1,6,.5,1.8)
if not SAM: dodaj('szmer.ogg',S('he10')-.4,.5,3,3.6,.4,.6); dodaj('buczenie.ogg',S('hb11')-.5,.7,0,5,.3,1.5); dodaj('wiwat2.ogg',S('hb11')-.45,1.0,0,7,.2,2.0); dodaj('wiwat3.ogg',S('hb12')-.2,.9,2,6,.3,1.5); dodaj('wiwat1.ogg',S('hg3')+.7,.9,0,3.0,.15,1.); dodaj('wiwat3.ogg',S('hg1')+.2,.6,2,8,.6,2.); dodaj('gong.ogg',S('hg4')+2.05,1.7,0,1.35,.005,.4); dodaj('wiwat4.ogg',S('hg4')+1.2,1.25,0,2.4,.3,.4)
# głos sędziego: prawdziwe nagranie właściciela, gdy jest (glos_sedzia.wav kończy się krzykiem BRAX tuż przed muzyką)
g='/home/claude/film/wejscie/glos_sedzia.wav'
if os.path.exists(g):
    x=flt(wez(g),120,'high',2); x*=1.0/max(1e-4,np.abs(x).max())*.9; echo=np.zeros((len(x)+R,2),np.float32); echo[:len(x)]=x
    for o_,gl in((.11,.32),(.23,.2),(.37,.12),(.55,.07)): q=int(o_*R); echo[q:q+len(x)]+=flt(x,3200,'low',2)*gl
    i=max(0,int((S('he3')-.15)*R)-len(x)); k=min(len(echo),N-i); w[i:i+k]=w[i:i+k]*(1-.55*np.clip(np.abs(echo[:k]).max(1,keepdims=True)*2,0,1))+echo[:k]*.95
w*=obw([(0,1),(K-.9,1),(K-.02,0)]); w=np.tanh(w*1.15)/np.tanh(1.15); w*=.94/np.abs(w).max()
open('spis.txt','w').write(''.join(f"file '{os.path.abspath(x)}'\n" for x in pl)); subprocess.run(['ffmpeg','-y','-v','error','-f','concat','-safe','0','-i','spis.txt','-c','copy','obraz.mp4'],check=True)
p=subprocess.Popen(['ffmpeg','-y','-v','error','-f','f32le','-ac','2','-ar',str(R),'-i','-','-c:a','pcm_s16le','dzwiek.wav'],stdin=subprocess.PIPE); p.stdin.write(w.astype(np.float32).tobytes()); p.stdin.close(); p.wait()
subprocess.run(['ffmpeg','-y','-v','error','-i','obraz.mp4','-i','dzwiek.wav','-c:v','libx264','-preset','medium','-crf','19','-maxrate','14M','-bufsize','20M','-pix_fmt','yuv420p','-c:a','aac','-b:a','224k','-shortest','-movflags','+faststart',OUT],check=True)
for n,(a,c) in R_.items(): print(f'{a:6.2f}-{c:6.2f} {n}')
print('razem',round(K,2),'s')
