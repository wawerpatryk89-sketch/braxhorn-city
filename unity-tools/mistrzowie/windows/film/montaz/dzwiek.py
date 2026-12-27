# Dźwięk reklamy: piosenka z menu gry + prawdziwe nagrania publiczności i gongu (CC0). Żadnych sztucznych odgłosów. python3 dzwiek.py ruch.json wynik.wav
import sys,json,subprocess,numpy as np
from scipy.signal import butter,sosfilt
R=48000; D='/mnt/user-data/uploads/BRAXHORN/ProjektURP/Assets/Windows/Zycie/Resources/Arena/Dzwiek/'
def wez(p,od=0,ile=None):
    a=['ffmpeg','-v','error','-ss',str(od)]+(['-t',str(ile)] if ile else [])+['-i',p,'-f','f32le','-ac','2','-ar',str(R),'-']; return np.frombuffer(subprocess.run(a,capture_output=True,check=True).stdout,np.float32).reshape(-1,2).copy()
j=json.load(open(sys.argv[1])); ruch={n:(a,b) for n,a,b in j['ruch']}; KON=j['koniec']; N=int(KON*R)
def os_(p): t=np.arange(N)/R; return np.interp(t,[x for x,_ in p],[y for _,y in p]).astype(np.float32)[:,None]
mus=wez('/home/claude/piosenka/dluga.wav'); mus=np.pad(mus,((0,max(0,N-len(mus))),(0,0)))[:N]
def low(x,f): return sosfilt(butter(4,f,'low',fs=R,output='sos'),x,axis=0).astype(np.float32)
def high(x,f): return sosfilt(butter(2,f,'high',fs=R,output='sos'),x,axis=0).astype(np.float32)
f26=ruch['f26'][0]; f30=ruch['f30'][0]; f31=ruch['f31'][0]; kk=ruch['koniec'][0]
# finał: piosenka schodzi pod spód, wraca pełna, gdy stoją twarzą w twarz
tl=os_([(0,0),(f26-.02,0),(f26+.35,1),(f31-.05,1),(f31+.02,0),(KON,0)]); g=os_([(0,1),(f26,1),(f26+.4,.62),(f30,.50),(f31-.06,.42),(f31,1.),(KON-1.1,1),(KON-.05,0)]); w=(mus*(1-tl)+low(mus,420)*1.15*tl)*g*.92
def dodaj(p,t,glos,od=0.,ile=None,wej=.05,wyj=.6,hp=0):
    x=wez(D+p,od,ile); 
    if hp: x=high(x,hp)
    n=len(x); o=np.minimum(1,np.minimum(np.arange(n)/(wej*R),(n-1-np.arange(n))/(wyj*R)))[:,None].astype(np.float32); x*=o*glos/max(1e-4,np.sqrt((x**2).mean()))*.1; i=int(t*R)
    if i<0: x=x[-i:]; i=0
    k=min(len(x),N-i)
    if k>0: w[i:i+k]+=x[:k]
S=lambda n: ruch[n][0]
# hala: szum trybun pod walkami, ryk przy ciosach i nokautach
ar=[n for n in ruch if n[0]=='a']; a0=S('a1'); a1=ruch['a8'][1] if 'a8' in ruch else ruch['a4'][1]
dodaj('wiwat3.ogg',a0-.5,.55,0,a1-a0+1.1,.5,.7,120)
for p,n,dt,gl,od,il in j['odglosy']: 
    if n in ruch: dodaj(p,S(n)+dt,gl,od,il,.06,min(.9,il*.4),100)
# finał: cisza hali, potem owacja
dodaj('szmer.ogg',f26-.2,.42,1,f31-f26+.5,.4,.5,120); dodaj('wiwat2.ogg',f31-.05,1.0,.2,min(9,KON-f31),.12,2.2,100)
m=np.abs(w).max(); w=np.tanh(w*1.15)/np.tanh(1.15) if m>.98 else w; w/=max(1.,np.abs(w).max()/.97)
p=subprocess.Popen(['ffmpeg','-y','-v','error','-f','f32le','-ac','2','-ar',str(R),'-i','-','-af','alimiter=limit=.95:level=false','-c:a','pcm_s16le',sys.argv[2]],stdin=subprocess.PIPE); p.stdin.write(w.astype(np.float32).tobytes()); p.stdin.close(); p.wait(); print('dźwięk',KON,'s, szczyt',round(float(np.abs(w).max()),2))
