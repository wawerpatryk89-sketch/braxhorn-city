import sys,subprocess,os;from rys import *
t0,dl,W,H,ss,fps,wyj=float(sys.argv[1]),float(sys.argv[2]),int(sys.argv[3]),int(sys.argv[4]),float(sys.argv[5]),int(sys.argv[6]),sys.argv[7]
w=Swiat();st=f'/tmp/fala/stan-{t0:g}.bin';kr=int(round(30*(t0-1.6)))
if os.path.exists(st) and w.l.sim_stan(st.encode(),0):w.t=kr/30.;w.klatka=kr
else:
    if os.path.exists('/tmp/fala/stan-40.5.bin') and t0>42 and w.l.sim_stan(b'/tmp/fala/stan-40.5.bin',0):w.klatka=int(round(30*38.9));w.t=w.klatka/30.
    while w.klatka<kr:w.krok(piana=w.klatka>kr-30*14)
    w.l.sim_stan(st.encode(),1)
print('rozbieg gotowy',w.t,flush=True)
r=Rys(W,H,ss);ff=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r',str(fps),'-i','-','-c:v','libx264','-preset','slow' if W>1300 else 'veryfast','-crf','16','-pix_fmt','yuv420p','-movflags','+faststart','-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709','-vf','scale=out_color_matrix=bt709:out_range=tv',wyj],stdin=subprocess.PIPE)
while w.klatka<round(30*t0):w.krok(krople=True)
N=int(dl*fps);co=30//fps if fps<=30 else 1;glos=[];t=time.time()
for i in range(N):
    for _ in range(co):w.krok(krople=True)
    q=i/fps;b=w.brk;zz=np.arange(NZ)*DX+Z0;sel=b[:,np.r_[0:250,NX-250:NX]].sum(1);glos.append([float((sel/(1+np.abs(zz-3))).sum()),float(sel.sum()),float((sel*(zz<8)).sum())])
    r.ustaw(w);PLAZA=os.environ.get('PLAZA');a=r.klatka(w,cam=(-.3+.05*q,2.3+.015*np.sin(q*1.7),-9.6+.04*q),kat=.08-.004*q+.005*np.sin(q*.7),poch=-.215+.004*np.sin(q*1.1)) if PLAZA else r.klatka(w,cam=(-.9+.13*q+.05*np.sin(q*.9),1.72+.02*np.sin(q*1.7),-3.2+.03*q),kat=.05-.008*q+.006*np.sin(q*.7),poch=-.085+.004*np.sin(q*1.1))
    ff.stdin.write(a.tobytes())
    if i%30==0:print(i,N,round(time.time()-t),w.nk,flush=True);cv2.imwrite(f'/tmp/fala/f{i:03d}.jpg',a[...,::-1],[1,90])
ff.stdin.close();ff.wait();np.save(wyj+'.npy',np.array(glos));print('film gotowy',flush=True)
