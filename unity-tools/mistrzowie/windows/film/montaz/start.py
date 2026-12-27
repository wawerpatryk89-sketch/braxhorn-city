# Początek reklamy: obraz startowy gry ożywiony (plany z głębią, blask logo, iskry, wlot w miasto). Wyjście: klatki prosto do ffmpeg.
import cv2, numpy as np, subprocess, sys
W,H=(1080,1920) if len(sys.argv)<2 else tuple(int(x) for x in sys.argv[1].split('x')); OUT=sys.argv[2] if len(sys.argv)>2 else 'start.mp4'
PROBA=[float(x) for x in sys.argv[3].split(',')] if len(sys.argv)>3 else None
I='/home/claude/ui/Interfejs/'; U='/mnt/user-data/uploads/BRAXHORN/ProjektURP/Assets/Windows/Interfejs/Resources/Interfejs/'
im=cv2.imread(I+'tlo.jpg'); h,w=im.shape[:2]; ma=cv2.imread(I+'maska.png',cv2.IMREAD_UNCHANGED); fig=cv2.resize(ma[...,2],(w,h),interpolation=cv2.INTER_CUBIC); al=cv2.resize(ma[...,3],(w,h),interpolation=cv2.INTER_CUBIC); al[:, int(w*.7):]=0
ply=cv2.resize(cv2.imread(U+'miasto.jpg'),(w,h),interpolation=cv2.INTER_CUBIC)
# krawędź postaci dokładnie po obrazie: filtr prowadzony na szarości
g=cv2.cvtColor(im,cv2.COLOR_BGR2GRAY).astype(np.float32)/255; f=fig.astype(np.float32)/255; r=9; e=2e-4; B=lambda x:cv2.boxFilter(x,-1,(2*r+1,2*r+1)); mg,mf=B(g),B(f); a=(B(g*f)-mg*mf)/(B(g*g)-mg*mg+e); b=mf-a*mg; f=np.clip(B(a)*g+B(b),0,1); f=np.clip((f-.12)/.76,0,1)
# tło bez postaci: oryginał poza postaciami, płyta miasta tylko tuż przy krawędzi
fd=cv2.GaussianBlur(cv2.dilate((f>.02).astype(np.float32),np.ones((25,25))),(0,0),8)[...,None]; tlo=(im*(1-fd)+ply*fd).astype(np.uint8)
# zapas u góry i dołu na szerszy kadr
P=620; roz=lambda x: cv2.copyMakeBorder(x,P,P,0,0,cv2.BORDER_REFLECT_101)
def ciemniej(x):
    x=x.astype(np.float32); k=np.ones((x.shape[0],1,1),np.float32); k[:P,0,0]=np.linspace(.35,1,P); k[-P:,0,0]=np.linspace(1,0,P)**7*.9+.01; return (x*k).astype(np.uint8)
im2,tlo2,f2=ciemniej(roz(im)),ciemniej(roz(tlo)),roz((f*255).astype(np.uint8)); hh=h+2*P
zi=im.astype(np.float32); ziel=np.clip((zi[...,1]-np.maximum(zi[...,0],zi[...,2])*1.12)/90,0,1); xx=np.abs(np.arange(w)/w-.5117); ziel*=np.exp(-(xx*5.2)**4)[None,:]; ziel=np.maximum(ziel,al.astype(np.float32)/255*.55); zp=(np.clip(ziel,0,1)*255).astype(np.uint8); swiat=roz(cv2.cvtColor(zp,cv2.COLOR_GRAY2BGR)); swiat=(im2.astype(np.float32)*swiat/255).astype(np.uint8); m4=cv2.resize(swiat,(w//4,hh//4),interpolation=cv2.INTER_AREA); blask=cv2.resize(cv2.addWeighted(cv2.GaussianBlur(m4,(0,0),9),.9,cv2.GaussianBlur(m4,(0,0),34),1.1,0),(w,hh))
U=.5755; C1,C2,KON=1.56,2.73,5.04; FPS=30; N=round(KON*FPS)  # cięcia na werblu piosenki z menu (0.41, 2.73, 5.04 s)
def gl(t): t=np.clip(t,0,1); return t*t*(3-2*t)
def kadr(cx,cy,szer,warstwa,rol=0.):
    s=W/szer; M=cv2.getRotationMatrix2D((cx,cy+P),rol,s); M[0,2]+=W/2-cx; M[1,2]+=H/2-(cy+P); return cv2.warpAffine(warstwa,M,(W,H),flags=cv2.INTER_CUBIC if s>1 else cv2.INTER_AREA,borderMode=cv2.BORDER_REFLECT_101)
rs=np.random.RandomState(4); isk=[(rs.rand(),rs.rand(),rs.uniform(.03,.13),rs.uniform(.5,1.6),rs.rand()*6.28,rs.uniform(.6,2.4)) for _ in range(110)]
def iskry(o,t,moc=1.):
    s=W/1080.; w0=np.zeros((H//2,W//2,3),np.uint8)
    for x,y,v,k,fa,r0 in isk:
        yy=(y-v*t)%1.; xx=(x+.03*np.sin(t*k+fa))%1.; j=(.45+.55*np.sin(t*3*k+fa))*moc
        if j>0: cv2.circle(w0,(int(xx*W/2*8),int(yy*H/2*8)),int(r0*s/2*8),(int(70*j),int(255*j),int(120*j)),-1,cv2.LINE_AA,3)
    q=cv2.GaussianBlur(w0,(0,0),2.2*s); q=cv2.addWeighted(w0,.8,q,1.6,0); return cv2.add(o,cv2.resize(q,(W,H)))
def uderz(t,od,sz=.35): return float(np.exp(-(t-od)/sz)) if t>=od else 0.
def scena(t):
    if t<C1:            # Brax
        u=t/C1; q=u+ .25*gl(u); szT=1180-60*q; szF=1120-150*q; cx,cy=735+14*u,1052-70*u; ox=-14*u; bl=.35+.2*np.sin(t*4)+1.2*uderz(t,.41,.3)
    elif t<C2:        # Nyxa
        u=(t-C1)/(C2-C1); q=u+.25*gl(u); szT=1180-60*q; szF=1120-150*q; cx,cy=3110-10*u,1052-60*u; ox=16*u; bl=.35+.2*np.sin(t*4)
    else:                # logo i wlot między nich
        u=(t-C2)/(KON-C2); d=gl((u-.66)/.34)**2.0; s0=1560-150*gl(u/.62); szT=s0*(1-.72*d); szF=s0*(1-.90*d); cx,cy=1952.,1290+30*(1-gl(u/.5))-300*d; ox=0.; bl=.5+1.7*uderz(t,C2,.34)+.6*uderz(t,C2+2*U,.25)+2.6*d
    o=kadr(cx,cy,szT,tlo2); fg=kadr(cx+ox,cy,szF,im2); m=kadr(cx+ox,cy,szF,f2)
    if t>=C2:         # napis leży w tle razem z miastem, blask rośnie w rytmie
        pass
    m3=cv2.merge([m,m,m]); o=cv2.add(cv2.multiply(fg,m3,scale=1/255.),cv2.multiply(o,255-m3,scale=1/255.)); o=cv2.addWeighted(o,1.,kadr(cx,cy,szT,blask),min(3.,bl)*.55,0); return o
def klatka(i):
    t=i/FPS; n=1 if t<C2+.62*(KON-C2) else 9
    if n==1: o=scena(t)
    else:
        s=np.zeros((H,W,3),np.float32)
        for k in range(n): cv2.accumulate(scena(t+(k/n)*.75/FPS),s)
        o=(s/n).astype(np.uint8)
    o=iskry(o,t,.9)
    for od in (0.,C1,C2):   # błysk na cięciu
        b=uderz(t,od,.07)
        if b>.02 and od>0: o=cv2.addWeighted(o,1+.5*b,np.full_like(o,(150,255,190)),.42*b,0)
    if t<.22: o=(o*gl(t/.22)).astype(np.uint8)
    k=t-(KON-.17)
    if k>0: b=min(1.,k/.17)**1.6; o=cv2.addWeighted(o,1+.25*b,np.full_like(o,(205,255,222)),.8*b,0)
    return cv2.LUT(cv2.multiply(o,WI,scale=1/255.),KR)
yy,xx2=np.mgrid[0:H,0:W].astype(np.float32); d=np.sqrt(((xx2-W/2)/(W*.75))**2+((yy-H/2)/(H*.72))**2); WI=cv2.merge([(255*np.clip(1.06-.42*np.clip(d-.35,0,None)**1.5,0,1)).astype(np.uint8)]*3)
x=np.arange(256)/255.; KR=(255*np.clip(x+.055*np.sin(2*np.pi*(x-.5))*1.0,0,1)).astype(np.uint8)
if PROBA:
    ar=np.hstack([cv2.resize(klatka(round(p*FPS)),(360,640),interpolation=cv2.INTER_AREA) for p in PROBA]); cv2.imwrite(OUT,ar,[cv2.IMWRITE_JPEG_QUALITY,90]); sys.exit()
p=subprocess.Popen(['ffmpeg','-y','-v','error','-f','rawvideo','-pix_fmt','bgr24','-s',f'{W}x{H}','-r','30','-i','-','-c:v','libx264','-crf','14','-preset','veryfast','-pix_fmt','yuv420p',OUT],stdin=subprocess.PIPE)
for i in range(N): p.stdin.write(klatka(i).tobytes())
p.stdin.close(); p.wait(); print('klatek',N)
