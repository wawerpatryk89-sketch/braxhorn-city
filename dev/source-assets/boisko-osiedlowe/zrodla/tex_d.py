import sys; from texlib import *; import spec as S; from atlas import DEK
W=sys.argv[1]
if W=='dekale':
    B=np.zeros((N,N,3),np.float32)+hexc('5d564a'); A=np.zeros((N,N),np.float32); Hh=np.zeros((N,N),np.float32); R=np.full((N,N),.9,np.float32); g=np.random.default_rng(44)
    nA=noise(301,300,1500,.15); nB=noise(302,20,260,.9); nC=noise(303,3,26,1.2); nD=noise(304,400,1100,0.)
    def reg(n):                      # wycinki z osia 0 w dol (jak obraz); calosc zapisana bez odwracania
        x,y,w,h=DEK[n]; s=(slice(y,y+h),slice(x,x+w)); uu,vv=np.meshgrid((np.arange(w)+.5)/w,(np.arange(h)+.5)/h); return s,uu.astype(np.float32),vv.astype(np.float32),w,h
    def put(s,c,a,h=None,r=None):
        B[s]=c; A[s]=np.clip(a,0,1)
        if h is not None: Hh[s]=h
        if r is not None: R[s]=r
    for n,px in(('WYDEPT_A',3./2048),('WYDEPT_B',2./1024)):   # splaszczona trawa, odsloniety granulat
        s,u,v,w,h=reg(n); e=np.sqrt(((u-.5)/.5)**2+((v-.5)/.5)**2); m=ss(1.02-e+.17*nC[s]+.07*nB[s],.10,.72); gr=ss(nD[s],.25,1.2); str_=ss(nB[s]+.5*nA[s],-.2,1.3)
        c=mix(hexc('6f7350')*np.ones((h,w,1),np.float32),hexc('857b5d'),str_); c=mix(c,hexc('35332e')*(1+.15*nA[s][...,None]),gr*.75*ss(m,.3,1)); m=m*ss(.5-np.maximum(abs(u-.5),abs(v-.5)),.0,.05); put(s,c*(1+.07*nA[s][...,None]),m*(.45+.30*str_+.25*gr),(gr*.0016+nA[s]*.0004)*m,.90+.03*nA[s])
    for n in('KORKI_A','KORKI_B'):    # 1,5 m: odciski korkow, buty 28 cm
        s,u,v,w,h=reg(n); px=1.5/w; D=np.zeros((h,w),np.float32); Sm=np.zeros((h,w),np.float32); stud=[(-.032,.10),(.032,.10),(-.040,.055),(.040,.055),(-.036,.01),(.034,.01),(0,.08),(-.026,-.085),(.026,-.085),(-.024,-.125),(.024,-.125)]
        for q in range(12 if n=='KORKI_A' else 8):
            cx,cy=g.uniform(.15,.85,2)*w; an=g.normal(.6 if n=='KORKI_A' else -.4,.5)+(np.pi if g.random()<.3 else 0); k=g.uniform(.6,1); sl=g.random()<.3
            for a,b in stud:
                x=cx+(a*np.cos(an)-b*np.sin(an))/px; y=cy+(a*np.sin(an)+b*np.cos(an))/px
                if sl: cv2.line(D,(int(x),int(y)),(int(x-np.sin(an)*g.uniform(20,55)),int(y+np.cos(an)*g.uniform(20,55))),float(k),9,cv2.LINE_AA)
                else: cv2.circle(D,(int(x),int(y)),8,float(k),-1,cv2.LINE_AA)
            cv2.ellipse(Sm,(int(cx),int(cy)),(int(.05/px),int(.14/px)),np.degrees(an),0,360,float(k*.35),-1,cv2.LINE_AA)
        D=cv2.GaussianBlur(D,(0,0),1.6); Sm=cv2.GaussianBlur(Sm,(0,0),9)*(1+.4*nB[s]); fr=ss(.5-np.maximum(abs(u-.5),abs(v-.5)),0,.05); c=mix(hexc('5c6446')*np.ones((h,w,1),np.float32),hexc('262521'),D); put(s,c*(1+.10*nA[s][...,None]),np.clip(D*.66+Sm*.38,0,1)*fr,-D*.0045+ss(cv2.GaussianBlur(D,(0,0),5)-D*.7,.02,.35)*.0012,.92)
    s,u,v,w,h=reg('GRANULAT'); px=6./w; prof=np.exp(-((1-v)/.30)**1.5)*(1+.42*blur(nC,1)[s]); gr=ss(nD[s]+1.9*(prof-.62),.05,.75); big=ss(noise(305,260,620,0.)[s]+1.5*(prof-.8),.9,1.5); a=np.clip(gr*.96+big,0,1)*ss(np.minimum(v,1)*1.,.02,.12)*ss(1-v,.0,.03); c=hexc('23221f')*(1+.35*nA[s][...,None]); c=mix(c,hexc('5a5240'),ss(nA[s],.9,1.8)*.7); put(s,c,a,a*(.0022+.0012*nA[s]),.95)   # V na dole = krawedz przy odplywie
    s,u,v,w,h=reg('KALUZA'); e=np.sqrt(((u-.5)/.5)**2+((v-.5)/.5)**2); m=1.0-e+.22*nC[s]+.05*nB[s]; ed=ss(.5-np.maximum(abs(u-.5),abs(v-.5)),.0,.07); m=m*ed-.3*(1-ed); wet=ss(m,.05,.38); pud=ss(m+.18*nC[s],.52,.66); put(s,hexc('0d0e0d')*np.ones((h,w,1),np.float32),wet*.34+pud*.30,np.zeros((h,w)),np.clip(.34-.30*pud,.03,1))
    s,u,v,w,h=reg('STOPY'); px=1.8/w; M=np.zeros((h,w),np.float32)
    for q in range(7):
        sd=1 if q%2 else -1; cx,cy=(.5+sd*.055+g.normal(0,.012))*w,(.94-q*.145)*h; an=sd*.12+g.normal(0,.06); k=1-q*.10
        def el(a,b,ra,rb): cv2.ellipse(M,(int(cx+(a*np.cos(an)+b*np.sin(an))/px),int(cy+(a*np.sin(an)-b*np.cos(an))/px)),(int(ra/px),int(rb/px)),np.degrees(an),0,360,float(k),-1,cv2.LINE_AA)
        el(0,.075,.042,.058); el(sd*.012,.0,.022,.07); el(0,-.085,.031,.036)
        for t in range(5): el(sd*(-.034+t*.017),.15-abs(t-.6)*.007,.010-.0012*t,.012-.001*t)
    M=ss(cv2.GaussianBlur(M,(0,0),2.5)+.10*nB[s],.25,.6)*M.max(); M=np.minimum(M,cv2.GaussianBlur(M,(0,0),1)); put(s,hexc('0e0f0f')*np.ones((h,w,1),np.float32),M*.42,np.zeros((h,w)),.10)
    s,u,v,w,h=reg('OPONA'); a=0
    for x0 in(.30,.72): t=1-ss(abs(u-x0),.085,.115); tread=.55+.45*np.sign(np.sin((v*34+abs(u-x0)*40)*2*np.pi)); a=a+t*(.35+.35*tread)*ss(nC[s]+.6*nB[s],-1.1,1.1)
    put(s,hexc('2f2c28')*np.ones((h,w,1),np.float32),a*.62*ss(.5-abs(v-.5),0,.16),None,.93)
    s,u,v,w,h=reg('ZACIEK'); dr=ss(noise(306,10,420,.5,ax=1.,ay=16.)[s],.2,2.4); put(s,mix(hexc('5b5347')*np.ones((h,w,1),np.float32),hexc('7b5b3a'),ss(nC[s],0,2)),dr*(1-v)**1.3*.62*ss(.5-abs(u-.5),0,.10)*ss(v,0,.03),None,.85)
    from PIL import Image,ImageDraw,ImageFont
    s,u,v,w,h=reg('ZMIANA'); im=Image.new('L',(w,h),0); d=ImageDraw.Draw(im); F=ImageFont.truetype('/usr/share/fonts/opentype/inter/Inter-Black.otf',236); tw=d.textlength('ZMIANA',font=F); d.text(((w-tw)/2,38),'ZMIANA',font=F,fill=255); t=np.asarray(im,np.float32)/255; put(s,hexc('eceee8')*np.ones((h,w,1),np.float32)*(1+.03*nA[s][...,None]),t*(1-ss(nB[s]+.7*nA[s],1.0,2.1)*.85)*.95,t*.0006,.70)
    s,u,v,w,h=reg('BRUD'); put(s,hexc('4f493d')*(1+.1*nA[s][...,None]),ss(np.exp(-((1-v)/.38)**1.4)+.30*nC[s]+.16*nB[s],.22,1.1)*.46*ss(.5-abs(u-.5),0,.07)*ss(1-v,-.01,.01)*ss(v,0,.1),None,.93)
    s,u,v,w,h=reg('PLAMA'); e=np.sqrt(((u-.5)/.5)**2+((v-.5)/.5)**2); put(s,hexc('211f1c')*np.ones((h,w,1),np.float32),ss(1-e+.25*nC[s]+.05*nB[s],.15,.6)*.42*ss(.5-np.maximum(abs(u-.5),abs(v-.5)),.0,.07),None,.42)
    png('BO_Dekale_BaseColorAlpha_4K',np.concatenate([B,A[...,None]],-1)[::-1]); Hh=blur(Hh,.8)[::-1]; png('BO_Dekale_Normal_4K',normal(Hh,3.,3.)*.5+.5); o=np.ones((N,N,3),np.float32); o[...,1]=R[::-1]; o[...,2]=0; png('BO_Dekale_ORM_4K',o,True)
if W=='maska':                       # rzut z gory: u=(X+44)/88, v=(Z+44)/88; 46,5 px/m
    px=88/N; c=(np.arange(N,dtype=np.float32)+.5)*px-44; X,Z=np.meshgrid(c,c)
    def rast(p):
        im=np.zeros((N,N),np.uint8); k=16
        for q in getattr(p,'geoms',[p]): cv2.fillPoly(im,[np.round((np.array(r.coords)+44)/px*k-k/2).astype(np.int32) for r in [q.exterior]+list(q.interiors)],255,cv2.LINE_AA,4)
        return im.astype(np.float32)/255
    cut=rast(S.CUT); pav=rast(S.R(S.PAV)); roof=rast(S.R(S.ROOF)); turf=rast(S.turf); dug=rast(shapely.box(-14,-21.25,-9,-19.8).union(shapely.box(9,-21.25,14,-19.8))) if 0 else None
    import shapely; dug=rast(shapely.unary_union([shapely.box(a,-21.2,a+5,-19.95) for a in(-14,9)])); stand=rast(shapely.box(-5.75,31.6,5.75,34.15))
    dry=np.clip(blur(roof,9)+blur(dug,4)*.9+blur(stand,5)*.6,0,1); nb=noise(401,2,22,1.1); nf=noise(402,20,400,.8); hard=np.clip(cut-turf-pav,0,1)
    wet=np.clip(.82+.10*nb+.04*nf,0,1)*cut*(1-dry); low=sum(np.exp(-((Z-z)/w_)**2) for z,w_ in((-19.9,.5),(29.9,.45)))*.55+np.exp(-((X-37.9)/1.6)**2)*.25
    pud=ss(nb+.07*nf+low,1.02,1.16)*hard*(1-ss(dry,.15,.6)); pud=np.maximum(pud,ss(nb+.2*nf,1.75,2.0)*turf*.35)
    use=np.zeros((N,N),np.float32)
    def blob(x,z,rx,rz,a): global use; e=((X-x)/rx)**2+((Z-z)/rz)**2; use=np.maximum(use,ss(1-e+.07*nf+.25*nb,.05,.6)*a)
    for a in(-11.5,11.5): blob(a,-20.75,2.6,.75,.95)
    for a,b in((-8,-38.3),(.2,-38.3)): blob(a,b,2.7,1.3,.9)
    for p,q in(((-6.1,-36.9),(-6.1,-34.6)),((-.4,-36.9),(-.4,-35.)),((-4.9,-33.1),(-3.8,-33.1)),((-3.8,-33.1),(-3.8,-28.5))):
        t=np.clip(((X-p[0])*(q[0]-p[0])+(Z-p[1])*(q[1]-p[1]))/((q[0]-p[0])**2+(q[1]-p[1])**2),0,1); d=np.hypot(X-p[0]-t*(q[0]-p[0]),Z-p[1]-t*(q[1]-p[1])); use=np.maximum(use,ss(.35-d+.10*nf,.0,.25)*.55*(1-.4*t))
    png('BO_Zwilzenie_Maska_4K',np.stack([wet,pud,use],-1))
    a=np.clip(hard*(wet*.30+pud*.34),0,.8); png('BO_Deszcz_BaseColorAlpha_4K',np.concatenate([np.ones((N,N,3),np.float32)*hexc('14171a'),a[...,None]],-1)); o=np.ones((N,N,3),np.float32); o[...,1]=np.clip(.36-.33*pud+.04*nf*(1-pud),.03,1); o[...,2]=0; png('BO_Deszcz_ORM_4K',o,True)
