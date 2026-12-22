import sys; sys.path.insert(0,'/home/claude/blend/premium')
from bibl import *; import bibl
from PIL import Image,ImageDraw,ImageFilter
tryb=sys.argv[1]; szer,spp=int(sys.argv[2]),int(sys.argv[3]); widoki=sys.argv[4].split(',')
sc=otworz(BAZA+'oboz.blend','PREMIUM · oktagon'); C=Vector((0,-5,0)); R=5.3; W=lambda k:C+Vector((math.cos(math.radians(45*k)),math.sin(math.radians(45*k)),0))*R
if tryb=='po':
    # grafiki: byk z muralu właściciela na chorągwie i matę
    zr=Image.open(BAZA+'exp/tekstury/t0217.jpg').convert('RGB'); w,h=zr.size; byk=zr.crop((int(w*.315),0,int(w*.685),int(h*.31)))
    A=np.asarray(byk).astype(np.float32); yy,xx=np.mgrid[0:A.shape[0],0:A.shape[1]]; e=np.clip(1.25-np.maximum(np.abs(xx/A.shape[1]*2-1)**3,np.abs(yy/A.shape[0]*2-1.0)**4)*1.25,0,1)
    def tlo(W_,H_,c): t=np.zeros((H_,W_,3),np.float32)+np.array(c,np.float32); t*=np.random.uniform(.92,1.06,(H_,W_,1)); return t
    ch=tlo(512,1536,(84,14,18)); bw=440; b=np.asarray(byk.resize((bw,int(bw*A.shape[0]/A.shape[1])),Image.LANCZOS)).astype(np.float32); eb=np.asarray(Image.fromarray((e*255).astype('uint8')).resize((bw,b.shape[0])))[...,None]/255; y0=330; jas=np.clip((b.max(2,keepdims=True)-34)/60,0,1)*eb; ch[y0:y0+b.shape[0],36:36+bw]=ch[y0:y0+b.shape[0],36:36+bw]*(1-jas)+b*jas
    im=Image.fromarray(ch.clip(0,255).astype('uint8')); d=ImageDraw.Draw(im); zl=(190,146,70)
    for o_,g in ((16,8),(34,3)): d.rectangle((o_,o_,511-o_,1535-o_),outline=zl,width=g)
    for cy_ in (180,980,1180): d.polygon([(256,cy_-46),(286,cy_),(256,cy_+46),(226,cy_)],outline=zl,width=5)
    im=im.point(lambda v:int(v*.72)); im.save(T+'choragiew.png')
    N=2048; m=tlo(N,N,(92,20,22)); yy,xx=np.mgrid[0:N,0:N]; pl=np.asarray(Image.fromarray(np.random.randint(0,255,(24,24),'uint8')).resize((N,N),Image.BICUBIC)).astype(np.float32)/255; m*=(.74+.42*pl)[...,None]; im=Image.fromarray(m.clip(0,255).astype('uint8')); d=ImageDraw.Draw(im); P=lambda r:[(N/2+r*math.cos(math.radians(45*k)),N/2-r*math.sin(math.radians(45*k))) for k in range(8)]
    d.polygon(P(985),outline=(18,16,16),width=70); d.polygon(P(905),outline=zl,width=9); d.ellipse((N/2-430,N/2-430,N/2+430,N/2+430),fill=(24,20,20),outline=zl,width=12); d.ellipse((N/2-395,N/2-395,N/2+395,N/2+395),outline=zl,width=4)
    b2=byk.resize((700,int(700*A.shape[0]/A.shape[1])),Image.LANCZOS); ms=Image.fromarray((np.clip((np.asarray(b2).astype(np.float32).max(2)-40)/60,0,1)*np.asarray(Image.fromarray((e*255).astype('uint8')).resize(b2.size))).astype('uint8')); im.paste(b2,(N//2-350,N//2-b2.height//2-30),ms)
    na=Image.open(T+'nadruk.png').convert('RGB'); na=na.crop((0,0,1024,232)).resize((520,118)); im.paste(na,(N//2-260,N//2+190),Image.fromarray((np.clip((np.asarray(na).astype(np.float32).max(2)-60)/60,0,1)*255).astype('uint8'))); im.save(T+'mata.png')
    print('stare części',usun(lambda p:'/Oktagon/' in p and any(k in p for k in ('oświetlenia areny','Górny profil','Słupek klatki','Dolny profil','Ława widowni','Schody wejścia','Geometria · bordo','Geometria · Obóz / wood','Miękka osłona','bark_brown'))),flush=True)
    kam=mat('ciosany kamień','#5E5C57',.86,plamy=.55,plskala=5,szum=.75,skala=26,glebia=.012); kam2=mat('ciosany kamień jasny','#77736A',.86,plamy=.5,plskala=5,szum=.7,skala=26,glebia=.012); kam3=mat('kamień z mchem','#525945',.93,plamy=.6,plskala=6,szum=.8,skala=30,glebia=.012)
    zel=mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70); zlo=mat('stare złoto','#A07A38',.38,1,plamy=.35,plskala=12); obic=mat('obicie bordo','#5A1418',.5,szum=.35,skala=90); dab=drewno('dąb ciemny',(.34,.24,.18))
    def rd(k,da=0): a=math.radians(45*k+da); return Vector((math.cos(a),math.sin(a),0)),a
    # 1. cokół: ośmiokątny mur z ciosów + gzyms, posadzka na tej samej wysokości co teraz (0,30 m)
    for w_,(ro,z0,hh,ma) in enumerate(((R+.62,.0,.12,kam3),(R+.42,.12,.165,kam))):
        for k in range(8):
            a,b=[C+rd(k+j)[0]*ro for j in (0,1)]; d=(b-a); n=max(4,int(d.length/.52)); kat=math.atan2(d.y,d.x); bm=bmesh.new()
            for i in range(n): c=a.lerp(b,(i+.5)/n); ciosana(bm,c+Vector((0,0,z0+hh/2))-Vector((math.cos(kat-math.pi/2),math.sin(kat-math.pi/2),0))*.17,(d.length/n-.012,.42,hh-.008),Matrix.Rotation(kat,4,'Z'),.018,.007)
            kon(bm,'Cokół oktagonu',ma)
    bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); f=bm.faces.new([bm.verts.new(C+rd(k)[0]*(R+.18)+Vector((0,0,.305))) for k in range(8)])
    for l in f.loops: q=(l.vert.co-C)/(R+.18)/2.08; l[uv].uv=(q.x+.5,q.y+.5)
    kon(bm,'Mata',mat('mata oktagonu',r=.8,img=T+'mata.png',szum=.5,skala=160))
    # 2. filary: masywny kamień, płaska czapa, ogień na co drugim; bez sterczyn, kopuły i żyrandola (właściciel 22.12, 01:27)
    bal=[drewno('bal ciemny',(.46,.31,.21)),mat('czoło bala ciemne','#7A5A3A',.88,plamy=.4,plskala=9,szum=.5,skala=40)]
    def bele(p,q,r):
        bm=bmesh.new(); walec(bm,p,q,r,20); [setattr(f,'material_index',1 if len(f.verts)>4 else 0) for f in bm.faces]; kon(bm,'Bal',bal)
    top={}
    for k in range(8):
        n,a=rd(k); O=Matrix.Rotation(a,4,'Z'); p=C+n*(R+.40); bm=bmesh.new(); z=0; brama=k in (6,7); wys_=3.15 if brama else 2.35; sz=.74 if brama else .64
        ciosana(bm,p+Vector((0,0,.16)),(sz+.22,sz+.22,.34),O,.05,.014); z=.33; w=0
        while z<wys_-.05:
            hh=min(random.uniform(.24,.33),wys_-z); q=random.uniform(.36,.62); l=sz*.985
            if w%2: ciosana(bm,p+O.to_3x3()@Vector((0,-l/2+l*q/2,0))+Vector((0,0,z+hh/2)),(l,l*q-.012,hh-.012),O,.035,.012); ciosana(bm,p+O.to_3x3()@Vector((0,l/2-l*(1-q)/2,0))+Vector((0,0,z+hh/2)),(l,l*(1-q)-.012,hh-.012),O,.035,.012)
            else: ciosana(bm,p+O.to_3x3()@Vector((-l/2+l*q/2,0,0))+Vector((0,0,z+hh/2)),(l*q-.012,l,hh-.012),O,.035,.012); ciosana(bm,p+O.to_3x3()@Vector((l/2-l*(1-q)/2,0,0))+Vector((0,0,z+hh/2)),(l*(1-q)-.012,l,hh-.012),O,.035,.012)
            z+=hh; w+=1
        ciosana(bm,p+Vector((0,0,wys_+.09)),(sz+.20,sz+.20,.2),O,.05,.01); 
        for f in bm.faces: c=f.calc_center_median(); f.material_index=int(abs(math.floor(c.z*3.7)+math.floor(c.x*3)))%3
        kon(bm,'Filar z głazów',[kam,kam2,kam]); top[k]=p+Vector((0,0,wys_+.19))
        bm=bmesh.new(); deska(bm,C+n*(R+.03)+Vector((0,0,1.33)),(.17,.36,1.95),O,.06,1,0,4); kon(bm,'Osłona narożnika',obic,True)
        if k%2==0 or brama:
            bm=bmesh.new(); q=top[k]; [rura(bm,okrag(q+Vector((0,0,z_)),r_,22),.014,6,True) for z_,r_ in ((.05,.17),(.17,.25),(.29,.29))]
            for j in range(12): t=j*math.pi/6; d=Vector((math.cos(t),math.sin(t),0)); rura(bm,[q+d*.15,q+d*.24+Vector((0,0,.14)),q+d*.30+Vector((0,0,.33))],.010,5)
            kon(bm,'Misa ogniowa',zel); b2=bmesh.new()
            for j in range(7): t=j*2.4; v=q+Vector((.10*math.cos(t),.10*math.sin(t),.07+.02*j)); walec(b2,v-Vector((.12*math.cos(t+1),.12*math.sin(t+1),0)),v+Vector((.12*math.cos(t+1),.12*math.sin(t+1),.03)),.03,8)
            kon(b2,'Żar',mat('polano w ogniu','#1E120B',.95,0,'#FF7000',.07)); plomien(q+Vector((0,0,.1)),.62,150)
    # 3. klatka: grube bale góra–dół, ciemna rama i siatka; nad wejściem belka z godłem
    for k in range(8):
        a,b=[C+rd(k+j)[0]*(R+.16) for j in (0,1)]; e=(b-a).normalized(); a,b=a+e*.22,b-e*.22; no=((a+b)/2-C); no.z=0; no.normalize()
        if k==6: continue
        bele(a-e*.10+Vector((0,0,2.18)),b+e*.10+Vector((0,0,2.18)),.105); bele(a-e*.05+Vector((0,0,.42)),b+e*.05+Vector((0,0,.42)),.085); bm=bmesh.new()
        for i in range(1,4): p=a.lerp(b,i/4); walec(bm,p+Vector((0,0,.42)),p+Vector((0,0,2.18)),.024,10); [walec(bm,p+Vector((0,0,z_-.05)),p+Vector((0,0,z_+.05)),.12*0+.034,10) for z_ in (.56,1.98)]
        for z_ in (.56,1.30,2.02): rura(bm,[a+Vector((0,0,z_)),b+Vector((0,0,z_))],.018,8)
        # oplot liną na końcach bali
        kon(bm,'Rama klatki',zel); bm=bmesh.new()
        for p in (a+e*.05,b-e*.05):
            for i in range(6): t=p+e*(i-2.5)*.026; rura(bm,okrag(t+Vector((0,0,2.18)),.118,14,(no,Vector((0,0,1)))),.014,6,True)
        kon(bm,'Wiązanie liną',mat('lina','#A98A5A',.9,szum=.8,skala=120))
    a,b=[C+rd(k)[0]*(R+.40) for k in (6,7)]; e=(b-a).normalized(); no=((a+b)/2-C); no.z=0; no.normalize(); m=(a+b)/2
    for z_,r_ in ((2.98,.14),(2.40,.10)): bele(a-e*.25+Vector((0,0,z_)),b+e*.25+Vector((0,0,z_)),r_)
    # godło: deska z bykiem z muralu właściciela
    OB=Matrix.Rotation(math.atan2(e.y,e.x),4,'Z'); bm=bmesh.new(); deska(bm,m+no*.13+Vector((0,0,2.70)),(2.5,.08,.62),OB,.02); kon(bm,'Deska godła',drewno('bal ciemny',(.46,.31,.21)))
    gd=Image.open(BAZA+'exp/tekstury/t0235.jpg').convert('RGB'); w,h=gd.size; g1=np.asarray(Image.open(T+'nadruk.png').convert('RGB').resize((1000,248))).astype(np.float32); pl=np.asarray(Image.open(BAZA+'exp/tekstury/t0063.jpg').convert('RGB').resize((1024,1024)).crop((0,0,1000,248))).astype(np.float32)*np.array([.42,.33,.27]); ms=np.clip((g1.max(2,keepdims=True)-60)/60,0,1); Image.fromarray((pl*(1-ms)+g1*ms).clip(0,255).astype('uint8')).save(T+'godlo.png')
    bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); q=m+no*.175+Vector((0,0,2.70)); f=bm.faces.new([bm.verts.new(q+e*x+Vector((0,0,z_))) for x,z_ in ((-1.2,-.29),(1.2,-.29),(1.2,.29),(-1.2,.29))])
    for l,u in zip(f.loops,((0,0),(1,0),(1,1),(0,1))): l[uv].uv=u
    kon(bm,'Godło',mat('godło',r=.75,img=T+'godlo.png'))
    for sx in (-.72,.72):
        w0=m+e*sx; bm=bmesh.new(); rura(bm,[w0+no*.10+Vector((0,0,3.20)),w0+no*.55+Vector((0,0,3.50)),w0+no*.95+Vector((0,0,3.46)),w0+no*1.02+Vector((0,0,3.30))],.016,8); kon(bm,'Wysięgnik lampy',mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70)); klosz(w0+no*1.02+Vector((0,0,3.18)),w0+no*.17+Vector((0,0,2.62)),95,105,.55)
    # 5. schody i kosze ogniowe przy wejściu
    n,a=rd(6,22.5); O=Matrix.Rotation(a,4,'Z'); ap=R*math.cos(math.radians(22.5)); bm=bmesh.new()
    for i,(z,s) in enumerate(((.20,.0),(.10,.36))):
        for j in range(3): ciosana(bm,C+n*(ap+.85+s)+O.to_3x3()@Vector((0,(j-1)*.68,0))+Vector((0,0,z/2)),(.40 if i else .5,.665,z),O,.022,.006)
    kon(bm,'Stopnie kamienne',kam2)
    def kosz(p,h=1.05):
        bm=bmesh.new()
        for j in range(3): t=j*2.094; d=Vector((math.cos(t),math.sin(t),0)); rura(bm,[p+d*.30,p+d*.12+Vector((0,0,h*.5)),p+d*.22+Vector((0,0,h))],.018,6)
        for z,r in ((h,.24),(h+.13,.29),(h+.26,.31)): rura(bm,okrag(p+Vector((0,0,z)),r,24),.013,6,True)
        for j in range(12): t=j*math.pi/6; d=Vector((math.cos(t),math.sin(t),0)); rura(bm,[p+d*.1+Vector((0,0,h-.03)),p+d*.24+Vector((0,0,h)),p+d*.32+Vector((0,0,h+.31))],.009,5)
        rura(bm,okrag(p+Vector((0,0,h*.5)),.12,16),.012,6,True); kon(bm,'Kosz ogniowy',zel); b2=bmesh.new()
        for j in range(7): t=j*2.4; q=p+Vector((.12*math.cos(t),.12*math.sin(t),h+.08+.02*j)); walec(b2,q-Vector((.13*math.cos(t+1),.13*math.sin(t+1),0)),q+Vector((.13*math.cos(t+1),.13*math.sin(t+1),.03)),.032,8)
        kon(b2,'Żar',mat('polano w ogniu','#1E120B',.95,0,'#FF7000',.07)); plomien(p+Vector((0,0,h+.1)),.62,170)
    # 6. chorągwie na filarach (od zewnątrz)
    for k in range(8):
        n,a=rd(k); O=Matrix.Rotation(a,4,'Z').to_3x3(); p=C+n*(R+.40+(.47 if k in (6,7) else .42)); H0=2.72 if k in (6,7) else 2.02; DL=1.75 if k in (6,7) else 1.25; SZ=.30 if k in (6,7) else .26; bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); G=[]
        for j in range(29):
            t=j/28; zz=H0-DL*t; G.append([bm.verts.new(p+O@Vector((.03*math.sin(t*5+k)*t+.012*math.sin(i*1.2+t*4),-SZ+2*SZ*i/10,0))+Vector((0,0,zz-(.0 if t<1 else .16*(1-abs(i/10*2-1)))))) for i in range(11)])
        for j in range(28):
            for i in range(10):
                f=bm.faces.new((G[j][i],G[j][i+1],G[j+1][i+1],G[j+1][i])); f.smooth=True
                for l,(jj,ii) in zip(f.loops,((j,i),(j,i+1),(j+1,i+1),(j+1,i))): l[uv].uv=(ii/10,1-jj/28)
        kon(bm,'Chorągiew',mat('chorągiew',r=.9,img=T+'choragiew.png',szum=.7,skala=240,sheen=.3),True); bm=bmesh.new(); q=Vector((0,0,H0+.01)); walec(bm,p+O@Vector((0,-.33,0))+q,p+O@Vector((0,.33,0))+q,.016,8); walec(bm,p-n*.14+q,p+q,.014,8); kon(bm,'Drążek chorągwi',zel); [kulka(p+O@Vector((0,s*.34,0))+q,.028,zlo,seg=10) for s in (-1,1)]
    # 7. bruk dookoła i ławy z dębu na kamiennych nogach
    def wolno(p): d=p-C; return (d.length>R+.95)
    bm=[bmesh.new() for _ in range(3)]; r=R+1.02
    while r<R+3.1:
        n_=int(2*math.pi*r/.31)
        for i in range(n_):
            t=(i+.5*(int(r*10)%2))/n_*2*math.pi+random.uniform(-.004,.004); q=C+Vector((math.cos(t),math.sin(t),0))*(r+random.uniform(-.02,.02))
            if r>R+2.6 and random.random()<.35: continue
            z=ziemia(q.x,q.y); ciosana(random.choice(bm),q+Vector((0,0,z-.015+random.uniform(-.008,.008))),(random.uniform(.24,.27),random.uniform(.26,.29),.09),Matrix.Rotation(t+random.uniform(-.05,.05),4,'Z'),.03,.008)
        r+=.285
    n,a=rd(6,22.5); O=Matrix.Rotation(a,4,'Z')
    for i in range(12):
        for j in range(7): q=C+n*(R+3.1+i*.285)+O.to_3x3()@Vector((0,(j-3)*.31+random.uniform(-.02,.02),0)); (j in (0,6) and random.random()<.4) or ciosana(random.choice(bm),q+Vector((0,0,ziemia(q.x,q.y)-.015)),(.26,.285,.09),O,.03,.008)
    for b_,ma in zip(bm,(kam,kam2,kam3)): kon(b_,'Bruk',ma)
    for k in range(8):
        if k==6: continue
        n,a=rd(k,22.5); O=Matrix.Rotation(a,4,'Z'); p=C+n*(R*.924+2.35); z=ziemia(p.x,p.y); bm=bmesh.new()
        for s in (-1,1): ciosana(bm,p+O.to_3x3()@Vector((0,s*.95,0))+Vector((0,0,z+.19)),(.36,.24,.38),O,.03,.008)
        kon(bm,'Noga ławy',kam); bm=bmesh.new(); [deska(bm,p+O.to_3x3()@Vector((dx,0,0))+Vector((0,0,z+.42)),(.19,2.5,.075),O,.014) for dx in (-.1,.1)]; kon(bm,'Ława dębowa',dab)
    for k in (0,2,4,5): n,_=rd(k); q=C+n*(R+2.05); maszt(q,C,5.3,1500,.5,2,.95,80)
    # 8. zieleń dookoła bruku i trawa w szczelinach
    def sz(x,y):
        d=math.hypot(x-C.x,y-C.y); g=noise.noise(Vector((x*.3,y*.3,9)))*.5+.5; a_=math.degrees(math.atan2(y-C.y,x-C.x))
        if d<R+.7 or (abs((a_+67.5+180)%360-180)<9 and d<R+7): return 0
        return .10 if d<R+2.7 else min(1,max(0,(g-.24)*2.4))*max(0,1-(d-R-3)/14)+.35*math.exp(-abs(d-R-3.2)/.5)
    print('trawa',trawnik(46000,(-20,20,-25,15),sz,(.13,.27)),flush=True)
    maska(lambda x,y,k:(k[0],max(k[1],min(.8,1.5*max(0,noise.noise(Vector((x*.3,y*.3,9)))*.5+.18)))*1.0,k[2]) if math.hypot(x,y+5)<21 else None)
    S=kamienie()
    for _ in range(26):
        t=random.uniform(0,6.28); d=R+3.1+random.uniform(0,2.5); q=C+Vector((math.cos(t)*d,math.sin(t)*d,0)); o=dodaj('Kamień',random.choice(S)); s=random.uniform(.14,.42); o.location=(q.x,q.y,ziemia(q.x,q.y)+.02); o.rotation_euler=(0,0,t*3); o.scale=(s,s*.8,s*.6)
    bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_oktagon.blend',compress=True)
KAM={'glowny':((9.4,-17.6,2.15),(-.3,-5.2,1.95),52),'blisko':((3.9,-14.2,1.55),(-.1,-5,1.75),58)}
if tryb=='po':
    if 'wieczor' in sys.argv: slonce(-150,5,1.1,(1,.50,.26),1.8); niebo(.085); eks=2.15; bg=next(n for n in sc.world.node_tree.nodes if n.type=='BACKGROUND'); nt=sc.world.node_tree; mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['Factor'].default_value=1; mx.inputs[7].default_value=(.55,.72,1.15,1); nt.links.new(bg.inputs['Color'].links[0].from_socket,mx.inputs[6]); nt.links.new(mx.outputs[2],bg.inputs['Color'])
    elif 'noc' in sys.argv: slonce(-150,20,.10,(.55,.70,1.0),1.8); niebo(.012); eks=1.0; bg=next(n for n in sc.world.node_tree.nodes if n.type=='BACKGROUND'); nt=sc.world.node_tree; mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['Factor'].default_value=1; mx.inputs[7].default_value=(.30,.48,1.0,1); nt.links.new(bg.inputs['Color'].links[0].from_socket,mx.inputs[6]); nt.links.new(mx.outputs[2],bg.inputs['Color'])
    else: slonce(-120,24,4.0,(1,.84,.64)); eks=.3
else: eks=None
for w_ in widoki: render(BAZA+f"v/ok_{tryb}_{w_}{'_wieczor' if 'wieczor' in sys.argv else '_noc' if 'noc' in sys.argv else ''}.jpg",*KAM[w_],szer,spp,.56,eks)
