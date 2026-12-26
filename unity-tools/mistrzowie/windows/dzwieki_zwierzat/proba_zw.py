import numpy as np,wave,subprocess
D='/home/claude/zwierzeta/dzwieki/Zwierzeta/'; SR=44100
src=open('zwierzeta.py').read().split('G=wcz(')[0].replace("shutil.rmtree(CEL,ignore_errors=True)","pass"); exec(src)
def w(p): q=wave.open(D+p+'.wav'); return np.frombuffer(q.readframes(q.getnframes()),'<i2')/32768.
c0=lambda s:np.zeros(int(s*SR)); t=0; o=[]
g=czysc(wcz('437933'),[(7.2,8.2),(12.5,14.5)]); g2=czysc(wcz('272408'),[(12.5,14.8)],26,2.2); n=lambda x:x*.7/abs(x).max()
for nm,L in (('tygrys',[w('Tygrys/Dzwieki/Tygrys_Ryk_%d'%i) for i in (1,2,3,4)]),('słoń',[w('Slon/Dzwieki/Slon_Trabienie_%d'%i) for i in (1,2,3,4)]+[w('Slon/Dzwieki/Slon_Pomruk_1')]),('krokodyl',[n(c(g,8.6,12,.5)),n(c(g,15.3,18.3,.5)),n(c(g2,15.3,17.8,.4))]),('hiena',[w('Hiena/Dzwieki/Hiena_Lup_%d'%i) for i in (1,2,3)]+[w('Hiena/Dzwieki/Hiena_Chichot_%d'%i) for i in (1,2)]),('zebra',[w('Zebra/Dzwieki/Zebra_Szczek_1'),w('Zebra/Dzwieki/Zebra_Parskniecie_1')]),('żyrafa',[w('Zyrafa/Dzwieki/Zyrafa_Liscie_1'),w('Zyrafa/Dzwieki/Zyrafa_Zucie_1'),w('Zyrafa/Dzwieki/Zyrafa_Zucie_2'),w('Zyrafa/Dzwieki/Zyrafa_Parskniecie_1')]),('małpa',[w('Malpa/Dzwieki/Malpa_%s_%d'%(q,i)) for q in ('Cwierkanie','Szczebiot','Zew') for i in (1,2)])):
    x=np.concatenate([y for q in L for y in (q,c0(.4))]+[c0(1.4)]); print('%s %.0f–%.0f s'%(nm,t,t+len(x)/SR-1.8)); t+=len(x)/SR; o.append(x)
x=np.concatenate(o); f0=wave.open('/tmp/z.wav','wb'); f0.setnchannels(1); f0.setsampwidth(2); f0.setframerate(SR); f0.writeframes((np.clip(x,-1,1)*32767).astype('<i2').tobytes()); f0.close()
subprocess.run(['ffmpeg','-v','error','-y','-i','/tmp/z.wav','-b:a','192k','/mnt/user-data/outputs/dzwieki/zwierzeta_do_posluchania.mp3'])
