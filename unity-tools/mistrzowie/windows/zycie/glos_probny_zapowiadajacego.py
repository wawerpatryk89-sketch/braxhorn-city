import re,subprocess,os,numpy as np,soundfile as sf,sherpa_onnx as so
from concurrent.futures import ThreadPoolExecutor as T
d='vits-piper-pl_PL-darkman-medium'; cfg=lambda n,w:so.OfflineTtsConfig(model=so.OfflineTtsModelConfig(vits=so.OfflineTtsVitsModelConfig(model=d+'/pl_PL-darkman-medium.onnx',tokens=d+'/tokens.txt',data_dir=d+'/espeak-ng-data',noise_scale=n,noise_scale_w=w),num_threads=2))
t=so.OfflineTts(cfg(.78,.9)); md=open('/home/claude/braxhorn-city/unity-tools/mistrzowie/windows/GLOSY_ZAPOWIADAJACY.md',encoding='utf-8').read()
os.makedirs('out',exist_ok=True); spis=[]; sekcja=''
Z=[('Braxhorn','Brakshorn'),('BRAX','Braks'),('Brax','Braks'),('Nyxę','Niksę'),('Nyxą','Niksą'),('Nyxa','Niksa'),('Krov','Krow'),('Vexę','Weksę'),('Vexą','Weksą'),('Vexa','Weksa'),('Danny’ego','Deniego'),('Dannym','Denim'),('Danny','Deni'),('Pitbull','Pitbul'),('Bulldog','Buldog'),('Aren','Aren')]
K={'brax':'Braaaks!','nyxa':'Niiiksa!','krov':'Kroooow!','vexa':'Weeeksa!','danny':'Deeeeni!','nina':'Niiiina!','bokser':'Boookser!','pitbull':'Piiitbul!','goryl':'Goooryl!','bulldog':'Buuuldog!'}
zad=[]
for l in md.split('\n'):
    if l.startswith('## '): sekcja=l
    m=re.match(r'\| `(\w+)` \| (.*?) \| (.*?) \| (.*?) \|',l)
    if not m: continue
    i,pl,en,j=m.groups(); s='sedzia' if 'Sędzia' in sekcja else 'zap'; spis.append((s,i,pl,en)); x=pl
    for a,b in Z: x=x.replace(a,b)
    wolno=1.
    if i.endswith('_ksywa'): x=K[i[:-6]]; v=.27
    elif i.startswith(('wyg_','por_','ko_')): v=.98
    elif 'krzyk' in j or 'mocno' in j or 'głośniej' in j or s=='sedzia': v=.98 if s=='sedzia' else .88
    else: v=.92
    zad.append((s,i,x,v,'krzyk' in j or i.endswith(('_ksywa','_opis')) or s=='sedzia'))
def f(z):
    s,i,x,v,krzyk=z; a=t.generate(x,sid=0,speed=v); p='out/%s_%s.wav'%(s,i); y=np.array(a.samples); e=np.abs(y)>.012; q=np.where(e)[0]; y=y[max(0,q[0]-300):q[-1]+1600]; sf.write(p,y,a.sample_rate)
    r=.83 if s=='zap' else .88; g=11 if krzyk else 7
    af='asetrate=%d,aresample=44100,atempo=%.3f,highpass=f=70,equalizer=f=125:t=q:w=1:g=4,equalizer=f=420:t=q:w=1.2:g=-3,equalizer=f=2700:t=q:w=1:g=%d,volume=%ddB,asoftclip=type=tanh,acompressor=threshold=-18dB:ratio=5:attack=4:release=90:makeup=5dB,lowpass=f=9500,loudnorm=I=-13:TP=-1:LRA=7,aresample=32000'%(int(a.sample_rate*r),1/r*(1.0 if not i.endswith('_ksywa') else .92),6 if krzyk else 4,g)
    subprocess.run(['ffmpeg','-v','error','-y','-i',p,'-af',af,'-ac','1','-c:a','libvorbis','-q:a','4','out/%s_%s.ogg'%(s,i)],check=True); return len(y)/a.sample_rate
r=[f(z) for z in zad]
open('zapowiedzi.txt','w',encoding='utf-8').write('# numer|po polsku|po angielsku (GLOSY_ZAPOWIADAJACY.md)\n'+'\n'.join('|'.join((('s:' if s=='sedzia' else '')+i,pl,en)) for s,i,pl,en in spis)+'\n')
print(len(r),'kwestii, razem %.0f s'%sum(r))
