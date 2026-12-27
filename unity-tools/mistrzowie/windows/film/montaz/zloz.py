# Montaż reklamy: lista ujęć na siatce werbla piosenki z menu, korekcja filmowa, dźwięk z prawdziwych nagrań. python3 zloz.py lista.txt wynik.mp4 [1080x1920]
import sys,subprocess,os,re,json
L,OUT=sys.argv[1],sys.argv[2]; W,H=(sys.argv[3] if len(sys.argv)>3 else '1080x1920').split('x'); U=.5755; T0=5.04; FPS=30; K='/mnt/user-data/uploads/BRAXHORN/pilot/'; KAT='/home/claude/film/montaz/cz/'; os.makedirs(KAT,exist_ok=True)
sh=lambda a: subprocess.run(a,check=True)
un=[]; 
for l in open(L):
    l=l.split('#')[0].strip()
    if l: f=l.split(); un.append((f[0],float(f[1]),float(f[2]),dict(x.split('=') for x in f[3:])))
lista=['start.mp4']; kl=round(T0*FPS); t=T0; ruch=[]
for i,(n,j,od,p) in enumerate(un):
    t2=t+j*U; k2=round(t2*FPS); ile=k2-round(t*FPS); src=K+f'film_{n}_4k.mp4'; obr=True
    if not os.path.exists(src): src=f'/home/claude/film/ok/film_{n}.mp4'; obr=False
    if not os.path.exists(src): print('BRAK',n); src=None
    cel=KAT+f'{i:02d}_{n}.mp4'; v=float(p.get('v',1)); eks=float(p.get('eks',0)); ko=float(p.get('ko',1.05)); na=float(p.get('na',1.06)); zoom=float(p.get('zoom',1)); sig=f'{src} {od} {ile} {p} {W}x{H} {os.path.getmtime(src) if src else 0}'
    if os.path.exists(cel) and os.path.exists(cel+'.sig') and open(cel+'.sig').read()==sig: pass
    else:
        vf=[]
        if src:
            if obr: vf.append('transpose=%s'%p.get('tr','2'))
            if v!=1: vf.append(f'setpts=PTS/{v},fps={FPS}')
            if zoom!=1: vf.append(f'crop=iw/{zoom}:ih/{zoom}')
            vf+= [f'scale={W}:{H}:flags=lanczos',f'eq=contrast={ko}:saturation={na}:brightness={eks}',"curves=r='0/0 0.25/0.235 0.75/0.775 1/1':b='0/0.012 0.25/0.262 0.75/0.735 1/0.985'",'unsharp=5:5:0.35:5:5:0','noise=alls=4:allf=t','tpad=stop_mode=clone:stop_duration=2',f'trim=end_frame={ile}','setpts=PTS-STARTPTS','format=yuv420p']
            a=['ffmpeg','-y','-v','error','-ss',str(od),'-i',src,'-vf',','.join(vf),'-an']
        else: a=['ffmpeg','-y','-v','error','-f','lavfi','-i',f'color=c=0x101010:s={W}x{H}:r={FPS}','-vf',f"drawtext=text='{n}':fontcolor=white:fontsize=90:x=(w-tw)/2:y=(h-th)/2",'-frames:v',str(ile)]
        sh(a+['-frames:v',str(ile),'-r',str(FPS),'-c:v','libx264','-crf','16','-preset','veryfast','-pix_fmt','yuv420p',cel]); open(cel+'.sig','w').write(sig)
    lista.append(cel); ruch.append((n,t,t2)); t=t2
print(*(f'{a:7.2f}-{b:6.2f} {n}' for n,a,b in ruch),sep='\n'); print('razem',round(t,2),'s')
lista.append('koniec.mp4'); KN=float(subprocess.run(['ffprobe','-v','error','-show_entries','format=duration','-of','csv=p=0','koniec.mp4'],capture_output=True,text=True).stdout); kon=round(t*FPS)/FPS; ruch.append(('koniec',kon,kon+KN))
od=[('gong.ogg','a2',.45,1.5,0,2.4),('wiwat1.ogg','a0',.1,.9,0,2.6),('wiwat4.ogg','a3',.35,1.1,0,2.4),('wiwat1.ogg','a5',.25,1.0,1.5,2.4),('wiwat2.ogg','a4',.45,1.6,0,3.4),('wiwat4.ogg','m9',-.2,.8,2,2.4),('wiwat1.ogg','z1',.2,.7,0,2.2),('wiwat1.ogg','m12',0,.8,3,2.2),('wiwat4.ogg','a6',0,1.0,0,1.8),('wiwat2.ogg','a7',.4,1.7,0,3.2)]
json.dump({'ruch':ruch,'koniec':kon+KN,'odglosy':od},open('ruch.json','w')); print('z końcem',round(kon+KN,2),'s')
open('spis.txt','w').write(''.join(f"file '{os.path.abspath(x)}'\n" for x in lista)); sh(['ffmpeg','-y','-v','error','-f','concat','-safe','0','-i','spis.txt','-c','copy','obraz.mp4'])
sh(['python3','dzwiek.py','ruch.json','dzwiek.wav']); sh(['ffmpeg','-y','-v','error','-i','obraz.mp4','-i','dzwiek.wav','-map','0:v','-map','1:a','-c:v','copy','-c:a','aac','-b:a','256k','-shortest','-movflags','+faststart',OUT])
