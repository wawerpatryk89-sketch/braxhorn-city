import sys; from texlib import *; from PIL import Image,ImageDraw,ImageFont; import spec as S
W=sys.argv[1]; F=lambda s,w='Bold':ImageFont.truetype(f'/usr/share/fonts/opentype/inter/Inter-{w}.otf',s)
if W=='detale':
    from atlas import DET
    im=Image.new('RGB',(N,N),'#8a8d8c'); H=Image.new('L',(N,N),128); RG=Image.new('L',(N,N),150); MT=Image.new('L',(N,N),0); d=ImageDraw.Draw(im); h=ImageDraw.Draw(H); r=ImageDraw.Draw(RG); m=ImageDraw.Draw(MT)
    def box(n): x,y,w,hh=DET[n]; return x,y,x+w-1,y+hh-1
    def plate(n,fill,rad=0,rough=110,metal=0,bev=10,edge=None):
        b=box(n); d.rectangle(b,fill=fill); r.rectangle(b,fill=rough); m.rectangle(b,fill=metal); h.rectangle(b,fill=128)
        if bev: h.rounded_rectangle((b[0]+bev,b[1]+bev,b[2]-bev,b[3]-bev),rad,fill=170)
        if edge: d.rectangle(b,outline=edge,width=max(4,bev))
        return b
    def ctext(b,y,t,f,fill,emb=False):
        w=d.textlength(t,font=f); p=((b[0]+b[2])/2-w/2,y); d.text(p,t,font=f,fill=fill); 
        if emb: h.text(p,t,font=f,fill=205)
    # pilka: 32 pola, rzut walcowy
    x,y,w,hh=DET['PILKA']; lo,la=np.meshgrid((np.arange(w)+.5)/w*2*np.pi,np.pi/2-(np.arange(hh)+.5)/hh*np.pi); P=np.stack([np.cos(la)*np.cos(lo),np.sin(la),np.cos(la)*np.sin(lo)],-1); g=(1+5**.5)/2
    V=np.array([(0,a,b*g) for a in(-1,1) for b in(-1,1)]+[(a,b*g,0) for a in(-1,1) for b in(-1,1)]+[(b*g,0,a) for a in(-1,1) for b in(-1,1)],float); V/=np.linalg.norm(V[0]); import itertools
    T=[V[list(c)].sum(0) for c in itertools.combinations(range(12),3) if all(abs(V[a]@V[b]-.447)<.01 for a,b in itertools.combinations(c,2))]; T=np.array(T); T/=np.linalg.norm(T,axis=1)[:,None]; C=np.concatenate([V,T]); wg=np.r_[np.full(12,np.cos(np.arccos(.9393))*0+.0),np.full(20,.0)]
    D=P@C.T; D[...,:12]+=.0142; o=np.argsort(-D,-1)[...,:2]; a=np.take_along_axis(D,o,-1); seam=(a[...,0]-a[...,1]); pen=o[...,0]<12; col=np.where(pen[...,None],hexc('3f6f33'),hexc('eceeea')); tri=(~pen)&(a[...,0]>.985); col=np.where(tri[...,None],hexc('2a2e30'),col); col=mix(col,hexc('2c2f2f'),1-ss(seam,.0015,.0045))
    im.paste(Image.fromarray((col*255).astype(np.uint8)),(x,y)); H.paste(Image.fromarray((90+80*ss(seam,.0,.012)).astype(np.uint8)),(x,y)); r.rectangle(box('PILKA'),fill=95)
    b=plate('RUSZT','#56595a',rough=120,metal=235,bev=0); h.rectangle(b,fill=170); x0,y0,x1,y1=b
    for k in range(40):
        cx=x0+(k+.5)*(x1-x0)/40
        for cy in(y0+.28*(y1-y0),y0+.72*(y1-y0)): q=(cx-15,cy-52,cx+15,cy+52); d.rounded_rectangle(q,15,fill='#0c0d0d'); h.rounded_rectangle((q[0]-5,q[1]-5,q[2]+5,q[3]+5),19,fill=140); h.rounded_rectangle(q,15,fill=8); m.rounded_rectangle(q,15,fill=0); r.rounded_rectangle(q,15,fill=235)
    b=plate('TAKTYKA','#f1f3f1',rough=60,bev=0); x0,y0,x1,y1=b; pw,ph=x1-x0,y1-y0; gl='#3f7f39'
    d.rectangle((x0+60,y0+60,x1-60,y1-60),outline=gl,width=6); d.line((x0+pw/2,y0+60,x0+pw/2,y1-60),fill=gl,width=6); d.ellipse((x0+pw/2-95,y0+ph/2-95,x0+pw/2+95,y0+ph/2+95),outline=gl,width=6)
    for s in(0,1): q=(x0+60,y0+ph/2-190,x0+220,y0+ph/2+190) if s==0 else (x1-220,y0+ph/2-190,x1-60,y0+ph/2+190); d.rectangle(q,outline=gl,width=6)
    for px_,py in((.09,.5),(.25,.25),(.25,.5),(.25,.75),(.40,.3),(.40,.7),(.47,.5)): cx,cy=x0+pw*px_,y0+ph*py; d.ellipse((cx-24,cy-24,cx+24,cy+24),fill='#b3322b')
    for px_,py in((.91,.5),(.74,.3),(.74,.7),(.62,.5)): cx,cy=x0+pw*px_,y0+ph*py; d.line((cx-20,cy-20,cx+20,cy+20),fill='#27466e',width=9); d.line((cx-20,cy+20,cx+20,cy-20),fill='#27466e',width=9)
    for p in([(.42,.7),(.55,.62),(.66,.72)],[(.49,.5),(.58,.36),(.70,.42)]): q=[(x0+pw*a_,y0+ph*b_) for a_,b_ in p]; d.line(q,fill='#222',width=7,joint='curve'); e=q[-1]; d.polygon([(e[0]+18,e[1]),(e[0]-12,e[1]-14),(e[0]-12,e[1]+14)],fill='#222')
    b=plate('PLAKAT','#20262a',rough=150,bev=0); x0,y0,x1,y1=b; d.rectangle((x0,y0,x1,y0+150),fill='#4f7f38'); ctext(b,y0+30,'LIGA',F(84),'white'); ctext(b,y0+190,'OSIEDLOWA',F(64),'white'); d.ellipse((x0+150,y0+320,x1-150,y0+320+(x1-x0-300)),outline='#eef0ea',width=12); ctext(b,y0+400,'7×7',F(104),'#eef0ea'); ctext(b,y0+640,'FINAŁ',F(72),'#8fc46a'); ctext(b,y0+730,'PIĄTEK 20:00',F(44,'SemiBold'),'white')
    b=plate('BANER','#1f2427',rough=165,bev=0); d.rectangle((b[0],b[3]-70,b[2],b[3]),fill='#4f7f38'); ctext(b,b[1]+95,'BRAXHORN',F(210,'Black'),'#eef0ea'); ctext(b,b[1]+340,'LIGA OSIEDLOWA',F(96,'SemiBold'),'#a9cf8b')
    x,y,w,hh=DET['NUMERY']
    for k in range(14): q=(x+(k%7)*256,y+(k//7)*128); d.rectangle((*q,q[0]+255,q[1]+127),fill='#e7e9e6'); h.rounded_rectangle((q[0]+6,q[1]+6,q[0]+249,q[1]+121),14,fill=165); t=str(k+1); tw=d.textlength(t,font=F(96)); d.text((q[0]+128-tw/2,q[1]+4),t,font=F(96),fill='#22282a'); h.text((q[0]+128-tw/2,q[1]+4),t,font=F(96),fill=205)
    def pict(n,bg,draw): b=plate(n,bg,26,rough=95,bev=8); draw(*b)
    def cross(a,b,c,e): cx,cy=(a+c)/2,(b+e)/2; d.rectangle((cx-38,cy-120,cx+38,cy+120),fill='white'); d.rectangle((cx-120,cy-38,cx+120,cy+38),fill='white')
    def man(cx,y0,s,f='white',skirt=False):
        d.ellipse((cx-24*s,y0,cx+24*s,y0+48*s),fill=f); d.rounded_rectangle((cx-34*s,y0+58*s,cx+34*s,y0+160*s),12*s,fill=f)
        if skirt: d.polygon([(cx-30*s,y0+90*s),(cx+30*s,y0+90*s),(cx+62*s,y0+180*s),(cx-62*s,y0+180*s)],fill=f)
        d.rectangle((cx-30*s,y0+150*s,cx-5*s,y0+255*s),fill=f); d.rectangle((cx+5*s,y0+150*s,cx+30*s,y0+255*s),fill=f)
    pict('P_APTECZKA','#2f7a3b',cross); pict('P_WC','#2b3236',lambda a,b,c,e:(man(a+110,b+62,1),man(a+274,b+62,1,skirt=True),d.line(((a+c)/2,b+60,(a+c)/2,e-60),fill='white',width=6)))
    def dusz(a,b,c,e):
        cx=(a+c)/2; d.line((cx-90,b+70,cx+40,b+70),fill='white',width=16); d.polygon([(cx+10,b+70),(cx+70,b+70),(cx+110,b+130),(cx-30,b+130)],fill='white')
        for i in range(5):
            for j in range(4): d.line((cx-20+i*28,b+155+j*42,cx-26+i*30,b+178+j*42),fill='white',width=9)
    pict('P_NATRYSK','#2b4a63',dusz)
    def exitp(a,b,c,e): man(a+130,b+66,.95); d.polygon([(c-50,(b+e)/2),(c-130,(b+e)/2-60),(c-130,(b+e)/2-22),(c-185,(b+e)/2-22),(c-185,(b+e)/2+22),(c-130,(b+e)/2+22),(c-130,(b+e)/2+60)],fill='white')
    pict('P_WYJSCIE','#2f7a3b',exitp); pict('P_SZATNIA','#4f7f38',lambda a,b,c,e:(d.arc(((a+c)/2-34,b+56,(a+c)/2+34,b+124),150,60,fill='white',width=14),d.line([((a+c)/2,b+124),((a+c)/2,b+150),(a+60,e-120),(c-60,e-120),((a+c)/2,b+150)],fill='white',width=16,joint='curve')))
    pict('P_MAGAZYN','#3a3f42',lambda a,b,c,e:(d.ellipse((a+92,b+92,c-92,e-92),outline='white',width=14),d.line((a+92,(b+e)/2,c-92,(b+e)/2),fill='white',width=10),d.line(((a+c)/2,b+92,(a+c)/2,e-92),fill='white',width=10)))
    b=plate('KAPITAN','#d9a520',40,rough=90,bev=10); ctext(b,b[1]+14,'C',F(190,'Black'),'#1c2022',True)
    b=plate('PROTOKOL','#f4f3ec',rough=215,bev=0); ctext(b,b[1]+28,'PROTOKÓŁ MECZU',F(44),'#222'); 
    for k in range(15):
        yy=b[1]+110+k*38; d.line((b[0]+30,yy,b[2]-30,yy),fill='#9aa0a0',width=2); d.text((b[0]+36,yy+6),str(k) if k else 'nr',font=F(22,'Regular'),fill='#444')
        if 0<k<11: g_=np.random.default_rng(k); xs=np.cumsum(g_.uniform(6,13,int(g_.integers(10,20)))); d.line([(b[0]+110+x_,yy+20+6*np.sin(x_*.7+k)+g_.normal(0,2)) for x_ in xs],fill='#27406e',width=3)
    for xx in(90,300,400): d.line((b[0]+xx,b[1]+110,b[0]+xx,b[1]+110+14*38),fill='#9aa0a0',width=2)
    b=plate('APTECZKA_FRONT','#eef0ee',30,rough=80,bev=14); d.rectangle((b[0]+206,b[1]+130,b[0]+306,b[1]+382),fill='#2f8a43'); d.rectangle((b[0]+130,b[1]+206,b[0]+382,b[1]+306),fill='#2f8a43'); h.rectangle((b[0]+440,b[1]+220,b[0]+470,b[1]+292),fill=220)
    b=plate('ROZDZIELNIA','#9fa5a6',18,rough=120,bev=16); cx=(b[0]+b[2])/2; d.polygon([(cx,b[1]+190),(cx-130,b[1]+415),(cx+130,b[1]+415)],fill='#e2b71f',outline='#1d1d1d',width=12); d.polygon([(cx+14,b[1]+250),(cx-38,b[1]+335),(cx-4,b[1]+335),(cx-16,b[1]+398),(cx+38,b[1]+312),(cx+2,b[1]+312)],fill='#1d1d1d'); ctext(b,b[1]+470,'OŚWIETLENIE',F(44),'#23282a'); ctext(b,b[1]+524,'BOISKA',F(44),'#23282a')
    for k in range(6): h.rectangle((b[0]+120,b[3]-150+k*18,b[2]-120,b[3]-142+k*18),fill=90)
    b=plate('REGULAMIN','#f0f1ec',20,rough=100,bev=12,edge='#4f7f38'); ctext(b,b[1]+60,'REGULAMIN BOISKA',F(64),'#22282a'); yy=b[1]+190
    for t in('1. Boisko jest otwarte od 8:00 do 22:00.','2. Grasz w butach z miękkimi korkami.','3. Nie wieszaj się na bramkach','    ani na siatkach.','4. Szkło zostaw poza ogrodzeniem.','5. W czasie ligi pierwszeństwo','    mają drużyny z terminarza.','6. Po grze zamknij furtkę','    i zabierz śmieci.','7. Usterkę zgłoś gospodarzowi.'): d.text((b[0]+58,yy),t,font=F(35,'Medium'),fill='#2a3033'); yy+=74
    b=plate('ETYKIETA','#4f7f38',rough=90,bev=0); d.rectangle((b[0],b[1]+70,b[2],b[1]+186),fill='#f2f4ef'); ctext(b,b[1]+84,'WODA',F(76),'#28506e')
    x,y,w,hh=DET['MASZTY_NR']
    for k in range(6): q=(x+k*256,y); d.rectangle((*q,q[0]+255,q[1]+255),fill='#e2b71f'); t=f'M{k+1}'; tw=d.textlength(t,font=F(120)); d.text((q[0]+128-tw/2,q[1]+48),t,font=F(120),fill='#1d1d1d')
    x,y,w,hh=DET['PROBKI']
    from atlas import SW
    for k,(n,(c,ro,me)) in enumerate(SW.items()): q=(x+(k%8)*128,y+(k//8)*128); q=(*q,q[0]+127,q[1]+127); d.rectangle(q,fill=c); r.rectangle(q,fill=int(ro*255)); m.rectangle(q,fill=int(me*255))
    A=np.asarray(im,np.float32)[::-1]/255; hh_=np.asarray(H,np.float32)[::-1]/255; n1=noise(201,4,60,1.); n2=noise(202,200,900,.3); dirt=ss(n1+.3*n2,1.1,3.); A=mix(A,hexc('6e695e'),dirt*.22)*(1+.01*n2)[...,None]
    hm=blur(hh_,1.2)*.004+n2*.000004; save('Detale',A,hm,2.,2.,np.clip(np.asarray(RG,np.float32)[::-1]/255+.10*dirt+.015*n2,.05,1),np.asarray(MT,np.float32)[::-1]/255,np.clip(aoh(hm,8,160),.3,1))
