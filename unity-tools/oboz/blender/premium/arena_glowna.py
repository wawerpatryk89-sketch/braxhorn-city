"""Główna hala turniejowa: drewniana hala z ostrołukowych żeber, ring pod ramą z lampami, trybuny, podium, puchar na nogach, drabinka."""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
from bibl import *
import bibl
from PIL import Image,ImageDraw
ANT='/usr/share/fonts/truetype/google-fonts/ofl/anton/Anton-Regular.ttf'; ARCH='/usr/share/fonts/truetype/google-fonts/ofl/archivoblack/ArchivoBlack-Regular.ttf'
CX,CY=44.,-74.; X0,X1,Y0,Y1=32.,56.,-88.,-60.; ZP=.15; PN=(math.pi/2,0,0); PS=(math.pi/2,0,math.pi)   # PN: napis czytany od południa (przód −y), PS: od północy
def zebro(pkt,szer_,wys,ma,n='Żebro'):
    """Gięte żebro z klejonego drewna: przekrój prostokątny wzdłuż krzywej."""
    bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); P=[Vector(p) for p in pkt]; R=[]; dl=[0]
    for i,p in enumerate(P):
        t=(P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized(); b=Vector((0,1,0)); b=(b-t*b.dot(t)).normalized(); u=t.cross(b); R.append([bm.verts.new(p+b*sx*szer_/2+u*sz*wys/2) for sx,sz in ((-1,-1),(1,-1),(1,1),(-1,1))]); i and dl.append(dl[-1]+(P[i]-P[i-1]).length)
    for i in range(len(R)-1):
        for k in range(4):
            f=bm.faces.new((R[i][k],R[i][(k+1)%4],R[i+1][(k+1)%4],R[i+1][k]))
            for l,q in zip(f.loops,((dl[i],k*.3),(dl[i],k*.3+.28),(dl[i+1],k*.3+.28),(dl[i+1],k*.3))): l[uv].uv=(q[0]*.5,q[1])
    bm.faces.new(R[0]); bm.faces.new(R[-1]); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bmesh.ops.bevel(bm,geom=[e for e in bm.edges if len(e.link_faces)==2 and e.calc_face_angle(0)>1.2],offset=.018,segments=2,affect='EDGES'); return kon(bm,n,ma)
def krzywa(K,n=40):
    K=[Vector(k) for k in K]; o=[]
    for i in range(len(K)-1):
        p0,p1,p2,p3=K[max(i-1,0)],K[i],K[i+1],K[min(i+2,len(K)-1)]; m=max(2,n//(len(K)-1))
        for f in np.linspace(0,1,m,endpoint=False): f=float(f); o.append(.5*((2*p1)+(p2-p0)*f+(2*p0-5*p1+4*p2-p3)*f*f+(3*p1-p0-3*p2+p3)*f**3))
    return o+[K[-1]]
def grupa(n,pkt,kr,ma,co=40):
    for i in range(0,len(pkt),co): bm=bmesh.new(); [kr(bm,p) for p in pkt[i:i+co]]; kon(bm,n,ma)
def tekstury():
    # płótno ringu: grafit, złota ramka, byk BRAXHORN na środku
    N=2048; mt=Image.open(T+'mata.png').convert('RGB'); krag=mt.crop((N//2-432,N//2-432,N//2+432,N//2+432)).resize((1000,1000),Image.LANCZOS); m=np.zeros((N,N,3),np.float32)+np.array((58,56,54),np.float32); m*=np.random.uniform(.94,1.05,(N,N,1)); pl=np.asarray(Image.fromarray(np.random.randint(0,255,(20,20),'uint8')).resize((N,N),Image.BICUBIC)).astype(np.float32)/255; m*=(.86+.24*pl)[...,None]; im=Image.fromarray(m.clip(0,255).astype('uint8')); d=ImageDraw.Draw(im); zl=(190,146,70)
    d.rectangle((0,0,N-1,N-1),outline=(88,18,20),width=130); d.rectangle((150,150,N-151,N-151),outline=zl,width=9); ms=Image.new('L',(1000,1000),0); ImageDraw.Draw(ms).ellipse((2,2,997,997),fill=255); im.paste(krag,(N//2-500,N//2-500),ms)
    for a,(x,y) in ((0,(N//2,250)),(180,(N//2,N-250))):
        na=Image.open(T+'nadruk.png').convert('RGB').crop((0,0,1024,232)).resize((640,145)); k=Image.fromarray((np.clip((np.asarray(na).astype(np.float32).max(2)-60)/60,0,1)*235).astype('uint8')); na,k=na.rotate(a),k.rotate(a); im.paste(na,(x-320,y-72),k)
    im.save(T+'ring.png')
    g1=np.asarray(Image.open(T+'nadruk.png').convert('RGB').resize((1024,300))).astype(np.float32); ms=np.clip((g1.max(2,keepdims=True)-60)/60,0,1); f=np.zeros((264,3072,3),np.float32)+np.array((74,13,16),np.float32); f*=np.random.uniform(.92,1.06,(264,3072,1)); g=np.asarray(Image.fromarray(g1.clip(0,255).astype('uint8')).resize((820,240),Image.LANCZOS)).astype(np.float32); k=np.asarray(Image.fromarray((ms[...,0]*255).astype('uint8')).resize((820,240)))[...,None]/255; 
    for x_ in (420,1832): f[12:252,x_:x_+820]=f[12:252,x_:x_+820]*(1-k)+g*k
    im=Image.fromarray(f.clip(0,255).astype('uint8')); d=ImageDraw.Draw(im); d.rectangle((14,14,3057,249),outline=zl,width=5); im.save(T+'fartuch.png')
def buduj(noc_=False,zewn=True):
    print('stare',usun(lambda p:'OBÓZ NOWE · arena2' in p or 'Podświetlony postument pucharu' in p)); tekstury()
    for o in [o for o in bpy.data.objects if o.name.startswith('Napis · ') and 30<o.matrix_world.translation.x<58 and -90<o.matrix_world.translation.y<-58]: bpy.data.objects.remove(o)
    for o in [o for o in bpy.data.objects if o.type=='LIGHT' and o.data.type!='SUN' and 30<o.matrix_world.translation.x<58 and -90<o.matrix_world.translation.y<-58]: bpy.data.objects.remove(o)
    print('drzewo',przesun_obozowe('Las — ',(37.5,-52.3),3.0,(-6.2,2.2,-.10)))
    kamM=[mat('głaz ciemny','#5B5954',.88,plamy=.55,plskala=6,szum=.75,skala=24,glebia=.012),mat('głaz jasny','#7D776C',.88,plamy=.5,plskala=6,szum=.7,skala=24,glebia=.012),mat('głaz z mchem','#605F52',.93,plamy=.6,plskala=6,szum=.8,skala=30,glebia=.012)]
    zel=mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70); bal=[drewno('bal ciemny',(.40,.29,.21)),przekroj()]; sc_=[drewno('bal hali',(.66,.46,.31)),przekroj()]; zeb=drewno('żebro hali',(.50,.34,.22)); wyp=mat('wypalone','#1C100A',.95); mosi=mat('mosiądz','#B08A3C',.32,1,szum=.2,skala=60); krem=mat('farba kremowa','#EADFC2',.75,szum=.3,skala=90); sied=drewno('siedzisko ciosane',(.62,.47,.34)); lina=mat('lina','#A98A5A',.9,szum=.8,skala=120); skcz=mat('skóra czerwona','#6E1114',.42,szum=.35,skala=90); skni=mat('skóra niebieska','#12264F',.42,szum=.35,skala=90); skbi=mat('skóra jasna','#B9AE98',.48,szum=.35,skala=90)
    # 1. podłoga z szerokich desek, cokół z kamienia
    pod=[drewno(f'podłoga hali {i}',m) for i,m in enumerate(((.60,.44,.31),(.52,.38,.27),(.67,.49,.34)))]; pk=[[],[],[]]; x=X0
    while x<X1-.01:
        w=min(random.uniform(.24,.34),X1-x); y=Y0-random.uniform(0,3)
        while y<Y1: l=random.uniform(3.6,5.6); a,b=max(y,Y0),min(y+l,Y1); b-a>.1 and pk[random.randrange(3)].append((x+w/2,(a+b)/2,w-.006,b-a-.006)); y+=l
        x+=w
    for i in range(3): grupa('Podłoga hali',pk[i],lambda bm,p:deska(bm,(p[0],p[1],ZP-.03),(p[2],p[3],.06),None,.005,seg=1),pod[i],30)
    cegly_kamienne((CX,CY,-.05),12.28,14.28,.66,kamM,.22,.46,bez=[(41.5,46.5,Y1-.8,Y1+.8)])
    # 2. ściany z bali: brama od północy, pas okien z obu stron
    BR=(41.55,46.45); ok_b=[(1.55+3.86*i,3.35+3.86*i,2.75,4.0) for i in range(7)]
    sciana_bali((X0,Y1),(X1,Y1),.55,4.6,.15,[(BR[0]-X0,BR[1]-X0,0,3.75)],ma=sc_); sciana_bali((X0,Y0),(X1,Y0),.55,4.6,.15,ma=sc_); [sciana_bali((x,Y0),(x,Y1),.55,4.6,.15,ok_b,faza=1,ma=sc_) for x in (X0,X1)]
    for y in (Y0,Y1): szczyt_bali((X0-.45,y),(X1+.45,y),4.6,8.0,.15,ma=sc_[0])
    for y in (Y0,Y1):   # pełne deski za balami szczytu: bez szpar pod dachem
        bm=bmesh.new(); uv=bm.loops.layers.uv.verify()
        for i in range(85): a,b=CX-12.68+i*.2984,CX-12.68+(i+1)*.2984; zt=lambda x:7.99-.2698*abs(x-CX); f=bm.faces.new([bm.verts.new(v) for v in ((a,y,4.35),(b,y,4.35),(b,y,zt(b)),(a,y,zt(a)))]); [setattr(l[uv],'uv',(l.vert.co.z*.6,l.vert.co.x*.6)) for l in f.loops]
        kon(bm,'Deski szczytu',drewno('bal ciemny',(.40,.29,.21)))
    bm=bmesh.new(); [deska(bm,(x,CY,4.62),(.10,28.0,.42),None,.008) for x in (X0,X1)]; kon(bm,'Podbitka okapu',drewno('bal ciemny',(.40,.29,.21)))
    for x,k in ((X0,-math.pi/2),(X1,math.pi/2)):
        for a,b,za,zb in ok_b: okno((x,Y0+(a+b)/2,(za+zb)/2),k,b-a-.1,zb-za,.5 if not noc_ else 1.6,.36,(3,2))
        for a,b,za,zb in ok_b:
            if not noc_: l=bpy.data.lights.new('dzień z okna','AREA'); l.shape='RECTANGLE'; l.size=1.6; l.size_y=1.1; l.energy=70; l.color=(1,.90,.76); lo=bpy.data.objects.new('dzień z okna',l); lo.location=(x+(.32 if x<CX else -.32),Y0+(a+b)/2,(za+zb)/2); lo.rotation_euler=Vector((1 if x<CX else -1,0,-.42)).to_track_quat('-Z','Y').to_euler(); bibl.kol.objects.link(lo)
    # 3. ostrołukowe żebra, płatwie, dach
    for y in (-86.3,-82.2,-78.1,-74,-69.9,-65.8,-61.7):
        for s in (-1,1):
            K=krzywa([(CX+s*11.55,y,.15),(CX+s*11.45,y,1.8),(CX+s*11.0,y,3.4),(CX+s*9.7,y,4.72),(CX+s*7.2,y,5.72),(CX+s*3.8,y,6.68),(CX+s*.02,y,7.62)],48); zebro(K,.24,.36,zeb); cegly_kamienne((CX+s*11.5,y,ZP),.24,.30,.5,kamM,.17,.26); bele((CX+s*11.5,y,4.35),(CX+s*7.6,y,5.55),.09)
        bele((CX-3.2,y,6.55),(CX+3.2,y,6.55),.12); [wiazanie((CX+s*3.0,y,6.55),(1,0,0),.12,5) for s in (-1,1)]; bele((CX,y,6.55),(CX,y,7.5),.10)
    for u,z in ((9.9,5.18),(6.6,6.05),(3.3,6.95)): [bele((CX+s*u,Y0-.3,z),(CX+s*u,Y1+.3,z),.11) for s in (-1,1)]
    bele((CX,Y0-.8,7.72),(CX,Y1+.8,7.72),.14); dach(X0-.75,X1+.75,Y0-.8,Y1+.8,4.62,8.06,'gont' if zewn else 'gont',.35,os='y')
    ring_premium(1.0)
    # 5. rama z lampami nad ringiem
    Z=5.35; q=4.15
    for a in (-1,1): bele((CX-q-.5,CY+a*q,Z),(CX+q+.5,CY+a*q,Z),.14); bele((CX+a*q,CY-q-.5,Z+.24),(CX+a*q,CY+q+.5,Z+.24),.14); [wiazanie((CX+a*q,CY+b*q,Z+.12),(0,0,1),.24,8) for b in (-1,1)]
    for a in (-1,1):
        for b in (-1,1): bm=bmesh.new(); p0,p1=Vector((CX+a*q,CY+b*q,Z+.35)),Vector((CX+a*3.4,CY+(b*4.1),6.75)); n=int((p1-p0).length/.09); [bmesh.ops.transform(bm,matrix=Matrix.Translation(p0.lerp(p1,i/n))@(p1-p0).to_track_quat('Z','Y').to_matrix().to_4x4()@Matrix.Rotation(i%2*math.pi/2,4,'Z'),verts=[v for v in ogniwo(bm)]) for i in range(n+1)]; kon(bm,'Łańcuch',zel,True)
    for i in range(4):
        O=Matrix.Rotation(i*math.pi/2,3,'Z')
        for t in (-2.6,0,2.6): p=Vector((CX,CY,0))+O@Vector((t,-q,0)); bm=bmesh.new(); rura(bm,[p+Vector((0,0,Z-.1)),p+Vector((0,0,Z-.42))],.014,8); kon(bm,'Zawieszenie',zel); klosz(p+Vector((0,0,Z-.55)),(CX+(p.x-CX)*.25,CY+(p.y-CY)*.25,1.2),950 if noc_ else 800,86,.95)
    # 6. trybuny: stopnie z desek, ciosane siedziska, koce
    koc=[mat('koc bordo','#5C1518',.96,szum=.9,skala=200,sheen=.6),mat('koc zielony','#26382A',.96,szum=.9,skala=200,sheen=.6)]; stp=drewno('stopień trybuny',(.46,.33,.23))
    for s in (-1,1):
        for i,(u,y0,l,z0,zs) in enumerate(((6.24,-82,16,.15,.60),(7.18,-82.95,17.9,.63,1.02),(8.13,-83.9,19.8,1.05,1.44),(9.08,-84.85,21.7,1.47,1.86))):
            x=CX+s*(u+.0); 
            if i:
                bm=bmesh.new(); [deska(bm,(CX+s*(u-.36+k*.235),y0+l/2,z0-.02),(.225,l,.05),None,.008) for k in range(4)]; [deska(bm,(CX+s*(u-.47),y0+l/2,z),(.045,l,.19),None,.008) for z in np.arange(z0-.13,.2,-.2)]; kon(bm,'Stopień trybuny',stp)
            n=int(l//2.6); d=l/n
            for k in range(n):
                yc=y0+d*(k+.5); bm=bmesh.new(); vs=ciosana(bm,(x,yc,zs-.02),(.38,d-.05,.09),None,.02,.006); kon(bm,'Siedzisko ciosane',sied); [bele((x-s*.02,yc+t*(d/2-.35),z0),(x-s*.02,yc+t*(d/2-.35),zs-.06),.11,.105,seg=14) for t in (-1,1)]
                if random.random()<.34:
                    w=random.uniform(.5,.8); yk=yc+random.uniform(-.5,.5); bm=bmesh.new(); prof=[(-.215,-.22),(-.205,-.02),(-.19,.03),(0,.036),(.19,.03),(.207,-.03),(.214,-.27)]; G=[[bm.verts.new((x+a,yk+w*(j/8-.5),zs+b+.004*math.sin(j*2+a*20))) for a,b in prof] for j in range(9)]
                    for j in range(8):
                        for c in range(6): bm.faces.new((G[j][c],G[j][c+1],G[j+1][c+1],G[j+1][c])).smooth=True
                    kon(bm,'Koc',random.choice(koc),True)
        for yk in (-82.6,-65.4): bele((CX+s*5.75,yk,ZP),(CX+s*5.75,yk,1.15),.09)
        bm=bmesh.new(); [rura(bm,[(CX+s*5.75,-82.6+17.2*t,z-.06*math.sin(math.pi*((t*6)%1))) for t in np.linspace(0,1,61)],.022,8) for z in (1.0,.62)]; kon(bm,'Lina przed trybuną',lina)
        for yk in np.linspace(-82.6,-65.4,7)[1:-1]: bele((CX+s*5.75,float(yk),ZP),(CX+s*5.75,float(yk),1.12),.07)
    # 7. chodnik od bramy do ringu
    bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); f=bm.faces.new([bm.verts.new(v) for v in ((43.1,-69.35,ZP+.012),(44.9,-69.35,ZP+.012),(44.9,-60.2,ZP+.012),(43.1,-60.2,ZP+.012))]); [setattr(l[uv],'uv',u) for l,u in zip(f.loops,((0,0),(1,0),(1,5),(0,5)))]; im=Image.new('RGB',(512,512),(112,16,12)); d=ImageDraw.Draw(im); [d.rectangle((a,-9,b,520),outline=(170,128,62),width=w) for a,b,w in ((18,493,10),(44,467,3))]; [d.polygon([(256,y-42),(286,y),(256,y+42),(226,y)],outline=(170,128,62),width=4) for y in (128,384)]; im.save(T+'chodnik.png'); kon(bm,'Chodnik',mat('chodnik',r=.97,img=T+'chodnik.png',szum=.9,skala=260,sheen=.5))
    # 8. ściana zwycięzców: podium, byk, napis, ogień
    for x,w,h,t in ((44.0,1.24,.62,'1'),(45.3,1.24,.44,'2'),(42.7,1.24,.30,'3')):
        bm=bmesh.new(); ciosana(bm,(x,-86.2,ZP+h/2-.03),(w-.02,1.0,h-.06),None,.03,.014); kon(bm,'Podium',kamM[1]); bm=bmesh.new(); deska(bm,(x,-86.2,ZP+h-.02),(w+.03,1.06,.06),None,.012); kon(bm,'Blat podium',zeb); napis(t,(x,-85.685,ZP+h/2-.03),PS,min(.34,h*.75),mosi,.012,ANT)
    bm=bmesh.new(); [deska(bm,(CX,-87.66,z),(5.6,.07,.30),None,.012) for z in (2.55,2.86,3.17,3.48,3.79)]; [deska(bm,(CX+s*2.7,-87.62,3.17),(.16,.10,1.75),None,.015) for s in (-1,1)]; kon(bm,'Ściana zwycięzców',drewno('deska nagłówka',(.52,.36,.24))); napis('TURNIEJ OBOZU',(CX,-87.60,3.66),PS,.50,krem,.014,ANT); napis('BRAXHORN',(CX,-87.60,2.96),PS,1.06,mosi,.018,ANT)
    glowa_byka((CX,-86.55,5.45),(0,1,-.10),2.1)
    for s in (-1,1):
        cegly_kamienne((CX+s*3.55,-86.9,ZP),.34,.34,1.0,kamM,.18,.30); bm=bmesh.new(); ciosana(bm,(CX+s*3.55,-86.9,ZP+1.06),(.86,.86,.12),None,.03,.01); kon(bm,'Czapa',kamM[1]); misa((CX+s*3.55,-86.9,ZP+1.12),1.1,170); choragiew((CX+s*5.6,-87.62,5.0),math.pi,1.15,3.0)
        for y in (-82.2,-78.1,-69.9,-65.8): choragiew((CX+s*8.1,y+.22,5.30),math.pi,.85,1.7)
        for y in (-86.3,-78.1,-69.9,-61.7): lampa_naft((CX+s*11.05,y,2.55),70)
    for s in (-1,1): klosz((CX+s*2.2,-85.9,4.55),(CX+s*1.3,-87.6,3.1),150,100,.6); bm=bmesh.new(); rura(bm,[(CX+s*2.2,-87.6,4.6),(CX+s*2.2,-86.5,4.95),(CX+s*2.2,-85.95,4.75)],.016,8); kon(bm,'Wysięgnik lampy',zel)
    # 9. stół sędziów z gongiem
    bm=bmesh.new(); [deska(bm,(CX,-79.45+.24*i,.93),(3.0,.232,.06),None,.012) for i in range(3)]; kon(bm,'Stół sędziów',sied); [bele((CX+a,-79.2+b,ZP),(CX+a,-79.2+b,.90),.07) for a in (-1.25,1.25) for b in (-.22,.22)]; [bele((CX+a,-79.95,ZP),(CX+a,-79.95,.55),.17,seg=16) for a in (-.9,0,.9)]
    g=Vector((45.95,-79.2,0)); [bele(g+Vector((0,b,ZP)),g+Vector((0,b,1.75)),.05) for b in (-.42,.42)]; bele(g+Vector((0,-.52,1.72)),g+Vector((0,.52,1.72)),.05); bm=bmesh.new(); walec(bm,g+Vector((-.02,0,1.2)),g+Vector((.02,0,1.2)),.33,40,.33); walec(bm,g+Vector((-.04,0,1.2)),g+Vector((.04,0,1.2)),.09,24); kon(bm,'Gong',mat('mosiądz kuty','#A87A34',.30,1,szum=.7,skala=40)); bm=bmesh.new(); [rura(bm,[g+Vector((0,s*.2,1.45)),g+Vector((0,s*.2,1.70))],.008,6) for s in (-1,1)]; kon(bm,'Rzemień',lina)
    # 10. puchar właściciela: ten sam model, postawiony na nogach
    P=[o for o in bpy.data.objects if 'BRAXHORN CAMP Trophy' in o.get('unity_sciezka','')]; bpy.context.view_layer.update(); V=[o.matrix_world@Vector(c) for o in P for c in o.bound_box]; mn=Vector([min(v[i] for v in V) for i in range(3)]); mx=Vector([max(v[i] for v in V) for i in range(3)]); c=(mn+mx)/2; sk=1.45; cel=Vector((50.4,-62.3,ZP+1.16+(mx.z-mn.z)*sk/2)); byk_y=[o for o in P if 'Sculpted_Gold_Head' in o.name or 'Sculpted_Gold_Head' in o['unity_sciezka']]; y_b=(byk_y[0].matrix_world@Vector(byk_y[0].bound_box[0])).y if byk_y else c.y-1
    W_=Matrix.Translation(cel)@Matrix.Scale(sk,4)@Matrix.Rotation(math.pi,4,'X' if y_b>c.y else 'Y')@Matrix.Translation(-c)
    for o in P: o.matrix_world=W_@o.matrix_world
    print('puchar przód y względem środka',round(y_b-c.y,3)); zlo=mat('złoto pucharu','#D9A233',.20,1,szum=.08,skala=40)
    for o in P:
        for i in range(len(o.data.materials)): o.data.materials[i]=wyp if 'Lettering' in o['unity_sciezka'] else zlo
    p=Vector((50.4,-62.3,0)); cegly_kamienne((p.x,p.y,ZP),.46,.42,.42,kamM,.2,.3); bm=bmesh.new(); deska(bm,p+Vector((0,0,ZP+.70)),(.74,.66,.62),None,.03); kon(bm,'Postument dębowy',zeb); bm=bmesh.new(); deska(bm,p+Vector((0,0,ZP+.44)),(.96,.88,.06),None,.015); deska(bm,p+Vector((0,0,ZP+1.04)),(.90,.82,.07),None,.015); kon(bm,'Gzyms postumentu',bal[0]); bm=bmesh.new(); deska(bm,p+Vector((0,0,ZP+1.115)),(.70,.62,.09),None,.04,seg=5); kon(bm,'Poduszka pucharu',mat('aksamit','#3E090D',.95,szum=.5,skala=200,sheen=.25),True)
    bm=bmesh.new(); deska(bm,p+Vector((0,-.345,ZP+.72)),(.60,.02,.26),None,.006); kon(bm,'Tabliczka pucharu',bal[0]); napis('PUCHAR OBOZU',p+Vector((0,-.357,ZP+.77)),PN,.105,krem,.003,ANT); napis('CZEKA NA ZWYCIĘZCĘ',p+Vector((0,-.357,ZP+.66)),PN,.070,krem,.003,ANT)
    for s in (-1,1): bele(p+Vector((s*.95,.55,ZP)),p+Vector((s*.95,.55,3.0)),.085); 
    bele(p+Vector((-1.25,.55,2.95)),p+Vector((1.25,.55,2.95)),.08); choragiew(p+Vector((0,.50,2.85)),0,1.15,2.1); klosz(p+Vector((-.55,-.55,2.95)),p+Vector((0,0,1.6)),42,60,.55); klosz(p+Vector((.55,-.55,2.95)),p+Vector((0,0,1.6)),42,60,.55); bm=bmesh.new(); [rura(bm,[p+Vector((s*.55,.55,2.98)),p+Vector((s*.55,-.2,3.22)),p+Vector((s*.55,-.55,3.12))],.014,8) for s in (-1,1)]; kon(bm,'Wysięgnik lampy',zel)
    # 11. drabinka turnieju: deski z imionami spięte liną
    b0=Vector((37.6,-61.05,0)); [bele(b0+Vector((s*1.85,0,ZP)),b0+Vector((s*1.85,0,3.15)),.11) for s in (-1,1)]; bele(b0+Vector((-2.2,0,3.05)),b0+Vector((2.2,0,3.05)),.10); bm=bmesh.new(); x=-1.72
    while x<1.71: w=min(random.uniform(.18,.27),1.72-x); deska(bm,b0+Vector((x+w/2,0,1.72)),(w-.006,.05,2.3),None,.006); x+=w
    kon(bm,'Tło drabinki',drewno('tło tablicy',(.26,.19,.14))); y=-.05; bm=bmesh.new(); deska(bm,b0+Vector((0,y,2.62)),(3.3,.06,.38),None,.02); kon(bm,'Deska tytułu',drewno('deska nagłówka',(.52,.36,.24))); napis('TURNIEJ · DZIEŃ 7',b0+Vector((0,y-.035,2.61)),PN,.30,krem,.008,ANT)
    jas=drewno('deszczułka 0',(1.02,.84,.60)); zlo2=drewno('deszczułka finału',(1.15,.78,.36)); pl=((-1.12,2.16,'BRAX',jas,.86),(-1.12,1.80,'NYXA',jas,.86),(-1.12,1.30,'KROV',jas,.86),(-1.12,.94,'VEXA',jas,.86),(.08,1.98,'BRAX',jas,.80),(.08,1.12,'?',jas,.80),(1.22,1.55,'?',zlo2,.84))
    for x,z,t,ma,w in pl: bm=bmesh.new(); deska(bm,b0+Vector((x,y,z)),(w,.045,.27),None,.012); kon(bm,'Deska zawodnika',ma); napis(t,b0+Vector((x,y-.024,z-.004)),PN,.215,wyp,.002,ANT); [kulka(b0+Vector((x+s*(w/2-.05),y-.026,z)),.012,zel,seg=8) for s in (-1,1)]
    bm=bmesh.new(); L=lambda *q:rura(bm,[b0+Vector((a,y+.002,c)) for a,c in q],.014,7)
    for za,zb,zc,xa,xb in ((2.16,1.80,1.98,-.69,-.32),(1.30,.94,1.12,-.69,-.32),(1.98,1.12,1.55,.48,.80)): m=(xa+xb)/2; L((xa,za),(m,za),(m,zc),(xb,zc)); L((xa,zb),(m,zb),(m,zc))
    kon(bm,'Lina drabinki',lina); napis('FINAŁ',b0+Vector((1.22,y+.012,1.80)),PN,.16,krem,.004,ANT); [klosz(b0+Vector((s*.95,-.95,3.05)),b0+Vector((s*.7,0,1.7)),70,100,.5) for s in (-1,1)]; bm=bmesh.new(); [rura(bm,[b0+Vector((s*.95,0,3.12)),b0+Vector((s*.95,-.6,3.30)),b0+Vector((s*.95,-.95,3.2))],.013,8) for s in (-1,1)]; kon(bm,'Wysięgnik lampy',zel)
    # 12. brama od północy: wrota, ganek z ostrołuku, byk, ogień
    for s,xk in ((-1,BR[0]-1.3),(1,BR[1]+1.3)):
        bm=bmesh.new(); [deska(bm,(xk+(i-4)*.29,Y1+.30,2.1),(.283,.08,3.4),None,.012) for i in range(9)]; kon(bm,'Wrota',drewno('wrota',(.34,.23,.15))); bm=bmesh.new(); [deska(bm,(xk,Y1+.355,z),(2.5,.02,.11),None,.005) for z in (.85,2.1,3.35)]; [bmesh.ops.create_uvsphere(bm,u_segments=10,v_segments=6,radius=.028,matrix=Matrix.Translation((xk+(i-4)*.29,Y1+.37,z))) for i in range(9) for z in (.85,2.1,3.35)]; deska(bm,(xk,Y1+.42,3.95),(3.0,.05,.09),None,.006); kon(bm,'Okucia wrót',zel)
    for s in (-1,1): K=krzywa([(CX+s*3.0,Y1+1.6,-.05),(CX+s*2.95,Y1+1.6,1.8),(CX+s*2.55,Y1+1.6,3.3),(CX+s*1.5,Y1+1.6,4.5),(CX,Y1+1.6,5.35)],36); zebro(K,.30,.34,zeb); cegly_kamienne((CX+s*3.0,Y1+1.6,-.05),.36,.36,.8,kamM,.19,.30); bele((CX+s*2.62,Y1+1.7,3.2),(CX+s*2.62,Y1-.1,3.2),.10); bele((CX+s*1.5,Y1+1.7,4.55),(CX+s*1.5,Y1-.1,4.55),.10)
    dach(CX-3.15,CX+3.15,Y1+.12,Y1+2.0,3.75,5.75,'gont',.25,os='y',krokwie=False); bm=bmesh.new(); deska(bm,(CX,Y1+1.72,3.55),(4.3,.10,.62),None,.03); kon(bm,'Szyld hali',drewno('deska nagłówka',(.52,.36,.24))); napis('HALA TURNIEJOWA',(CX,Y1+1.775,3.54),PS,.66,krem,.014,ANT); glowa_byka((CX,Y1+.95,6.55),(0,1,-.08),1.55); 
    for s in (-1,1): bm=bmesh.new(); rura(bm,[(CX+s*1.4,Y1+1.75,3.95),(CX+s*1.4,Y1+2.3,4.2),(CX+s*1.4,Y1+2.65,4.05)],.016,8); kon(bm,'Wysięgnik lampy',zel); klosz((CX+s*1.4,Y1+2.65,3.92),(CX+s*1.1,Y1+1.7,3.3),60,112,.55); cegly_kamienne((CX+s*4.6,Y1+2.4,-.05),.40,.40,1.25,kamM,.2,.32); bm=bmesh.new(); ciosana(bm,(CX+s*4.6,Y1+2.4,1.26),(1.02,1.02,.14),None,.04,.012); kon(bm,'Czapa',kamM[1]); misa((CX+s*4.6,Y1+2.4,1.33),1.25,220); choragiew((CX+s*7.6,Y1+.24,4.3),math.pi,1.15,3.0); choragiew((CX+s*10.2,Y1+.24,4.3),math.pi,1.15,3.0)
    # 13. plac przed bramą i zieleń
    bm=bmesh.new(); yy=Y1+.15
    while yy<Y1+7.6:
        d=random.uniform(.45,.65); L_=5.6-.25*max(0,yy-Y1-4); xx=CX-L_+random.uniform(-.15,.1)
        while xx<CX+L_: w=random.uniform(.5,.95); ciosana(bm,(xx+w/2,yy+d/2,.0+random.uniform(-.008,.008)),(w-.05,d-.05,.10),Matrix.Rotation(random.uniform(-.035,.035),4,'Z'),.055,.02); xx+=w
        yy+=d
        if len(bm.verts)>9000: [setattr(f,'material_index',int(abs(math.floor(f.calc_center_median().x*2.3)+math.floor(f.calc_center_median().y*2.1)))%3) for f in bm.faces]; kon(bm,'Plac przed halą',kamM); bm=bmesh.new()
    [setattr(f,'material_index',int(abs(math.floor(f.calc_center_median().x*2.3)+math.floor(f.calc_center_median().y*2.1)))%3) for f in bm.faces]; kon(bm,'Plac przed halą',kamM)
    if zewn:
        def sz(x,y):
            if X0-.5<x<X1+.5 and Y0-.5<y<Y1+.5 or abs(x-CX)<5.9 and Y1<y<Y1+8.2: return 0
            g=noise.noise(Vector((x*.24,y*.24,61)))*.5+.5; kr=max(X0-.5-x,x-X1-.5,Y0-.5-y,y-Y1-.5); return min(1,.85*math.exp(-max(0,kr)/.6)+max(0,(g-.34)*2.0)*max(0,1-kr/16))
        print('trawa',trawnik(30000,(24,64,-66,-44),sz,(.14,.32)))
        maska(lambda x,y,k:(k[0],max(k[1],min(.8,1.5*max(0,noise.noise(Vector((x*.24,y*.24,61)))*.5+.16))),k[2]) if 24<x<64 and -96<y<-44 else None)
def ring_premium(otw=0.0,boczne=True):
    """Ring wokół (CX,CY): furtka od północy, płótno na wysokości 1,12."""
    kamM=[mat('głaz ciemny','#5B5954',.88,plamy=.55,plskala=6,szum=.75,skala=24,glebia=.012),mat('głaz jasny','#7D776C',.88,plamy=.5,plskala=6,szum=.7,skala=24,glebia=.012),mat('głaz z mchem','#605F52',.93,plamy=.6,plskala=6,szum=.8,skala=30,glebia=.012)]; zel=mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70); bal=[drewno('bal ciemny',(.40,.29,.21)),przekroj()]; zeb=drewno('żebro hali',(.50,.34,.22)); mosi=mat('mosiądz','#B08A3C',.32,1,szum=.2,skala=60); sied=drewno('siedzisko ciosane',(.62,.47,.34)); lina=mat('lina','#A98A5A',.9,szum=.8,skala=120); skcz=mat('skóra czerwona','#6E1114',.42,szum=.35,skala=90); skni=mat('skóra niebieska','#12264F',.42,szum=.35,skala=90); skbi=mat('skóra jasna','#B9AE98',.48,szum=.35,skala=90)
    # 4. ring: kamienny fundament, fartuch, płótno, słupy z bali, liny w skórze
    R=3.65; zt=1.12; bm=bmesh.new(); deska(bm,(CX,CY,.64),(2*R-.12,2*R-.12,.94),None,.02); kon(bm,'Korpus ringu',drewno('tło tablicy',(.26,.19,.14)))
    bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); ng=72; Gp=[[bm.verts.new((CX+R*(2*a/ng-1),CY+R*(2*b/ng-1),zt+.012+(.010*noise.noise(Vector((a*.16,b*.16,3)))+.006*abs(noise.noise(Vector((a*.35+b*.12,b*.05,8)))))*min(1,min(a,ng-a,b,ng-b)/5))) for b in range(ng+1)] for a in range(ng+1)]
    for a in range(ng):
        for b in range(ng): f=bm.faces.new((Gp[a][b],Gp[a+1][b],Gp[a+1][b+1],Gp[a][b+1])); f.smooth=True; [setattr(l[uv],'uv',(1-u,1-v)) for l,(u,v) in zip(f.loops,((a/ng,b/ng),((a+1)/ng,b/ng),((a+1)/ng,(b+1)/ng),(a/ng,(b+1)/ng)))]
    kon(bm,'Płótno ringu',mat('płótno ringu',r=.86,img=T+'ring.png',szum=.35,skala=300)); bm=bmesh.new(); r_=R-.05; [walec(bm,(CX+a*r_*x0,CY+b*r_*x1,zt+.02),(CX+c*r_*x0,CY+d_*r_*x1,zt+.02),.055,14) for a,b,c,d_,x0,x1 in ((-1,-1,1,-1,1,1),(-1,1,1,1,1,1),(-1,-1,-1,1,1,1),(1,-1,1,1,1,1))]; kon(bm,'Wałek krawędzi',skcz,True); bm=bmesh.new()
    for t in np.linspace(-.97,.97,34):
        for q in ((t*R,-R+.05),(t*R,R-.05)): rura(bm,okrag((CX+q[0],CY+q[1],zt+.02),.058,12,(Vector((0,1,0)),Vector((0,0,1)))),.006,5,True)
        for q in ((-R+.05,t*R),(R-.05,t*R)): rura(bm,okrag((CX+q[0],CY+q[1],zt+.02),.058,12,(Vector((1,0,0)),Vector((0,0,1)))),.006,5,True)
    kon(bm,'Sznurowanie krawędzi',lina)
    for i in range(4):
        O=Matrix.Translation((CX,CY,0))@Matrix.Rotation(i*math.pi/2,4,'Z'); bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); f=bm.faces.new([bm.verts.new(O@Vector(v)) for v in ((-R,-R-.005,.30),(R,-R-.005,.30),(R,-R-.005,1.0),(-R,-R-.005,1.0))]); [setattr(l[uv],'uv',u) for l,u in zip(f.loops,((0,0),(1,0),(1,1),(0,1)))]; kon(bm,'Fartuch ringu',mat('fartuch ringu',r=.88,img=T+'fartuch.png',szum=.6,skala=240,sheen=.3))
        rm=O.to_3x3(); bm=bmesh.new(); deska(bm,O@Vector((0,-R-.02,1.06)),(2*R+.20,.20,.15),rm.to_4x4(),.02); kon(bm,'Krawędź ringu',zeb); bm=bmesh.new(); q=-R-.1
        while q<R+.05: d=min(random.uniform(.34,.6),R+.1-q); ciosana(bm,O@Vector((q+d/2,-R-.02,.21)),(d-.015,.26,.24),rm.to_4x4(),.03,.012); q+=d
        for f in bm.faces: f.material_index=int(abs(math.floor(f.calc_center_median().x*3)+math.floor(f.calc_center_median().y*3)))%3
        kon(bm,'Fundament ringu',kamM); [kulka(O@Vector((xx,-R-.125,1.06)),.022,mosi,seg=10) for xx in np.linspace(-R+.25,R-.25,13)]
    S=3.10; naroz={(-1,-1):skcz,(1,1):skni,(1,-1):skbi,(-1,1):skbi}
    for (a,b),ma in naroz.items():
        p=Vector((CX+a*(S+.10),CY+b*(S+.10),0)); bele(p+Vector((0,0,.95)),p+Vector((0,0,2.92)),.105,.10); bm=bmesh.new(); walec(bm,p+Vector((0,0,2.86)),p+Vector((0,0,2.95)),.125,20); [walec(bm,p+Vector((0,0,z)),p+Vector((0,0,z+.05)),.114,20) for z in (1.2,2.78)]; kon(bm,'Okucie słupa',zel); kulka(p+Vector((0,0,2.99)),.07,mosi,(1,1,.8)); tocz_=bmesh.new(); walec(tocz_,p+Vector((0,0,1.30)),p+Vector((0,0,1.46)),.110,24); kon(tocz_,'Barwa narożnika',ma)
        dd=Vector((-a,-b,0)).normalized(); obr=Matrix.Rotation(math.atan2(dd.y,dd.x),4,'Z')
        for z in ZL:   # osobna poduszka na każdym ściągaczu, jak w prawdziwym ringu
            bm=bmesh.new(); deska(bm,p+dd*.215+Vector((0,0,z)),(.15,.30,.255),obr,.055,seg=5); kon(bm,'Poduszka ściągacza',ma,True); bm=bmesh.new(); [deska(bm,p+dd*.292+obr.to_3x3()@Vector((0,sy*.105,0))+Vector((0,0,z)),(.008,.006,.20),obr,.002) for sy in (-1,1)]; [deska(bm,p+dd*.13+obr.to_3x3()@Vector((0,sy*.155,0))+Vector((0,0,z)),(.16,.012,.05),obr,.004) for sy in (-1,1)]; kon(bm,'Pasek poduszki',zel)
        q=p+dd*.62   # taboret sekundanta
        if (a,b) in ((-1,-1),(1,1)):
            bm=bmesh.new(); [walec(bm,q+Vector((.15*math.cos(t),.15*math.sin(t),zt+.015)),q+Vector((.09*math.cos(t),.09*math.sin(t),zt+.44)),.018,10,.016) for t in (0,2.094,4.189)]; kon(bm,'Nogi taboretu',bal[0]); bm=bmesh.new(); walec(bm,q+Vector((0,0,zt+.43)),q+Vector((0,0,zt+.47)),.165,30); kon(bm,'Siedzisko taboretu',sied); bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=28,v_segments=12,radius=.158,matrix=Matrix.Translation(q+Vector((0,0,zt+.47)))@Matrix.Diagonal((1,1,.24,1))); kon(bm,'Poducha taboretu',ma,True)
            w_=p-dd*.62; w_.z=ZP; bm=bmesh.new(); n=16
            for t in range(n): an=2*math.pi*t/n; deska(bm,w_+Vector((.155*math.cos(an),.155*math.sin(an),.16)),(.018,.058,.32),Matrix.Rotation(an,4,'Z'),.004,seg=1)
            walec(bm,w_+Vector((0,0,.01)),w_+Vector((0,0,.03)),.15,24); kon(bm,'Wiadro',drewno('klepka',(.62,.42,.28))); bm=bmesh.new(); [rura(bm,okrag(w_+Vector((0,0,z)),.168,30),.008,6,True) for z in (.07,.26)]; rura(bm,[w_+Vector((.165*math.cos(t),0,.30+.16*math.sin(t))) for t in np.linspace(0,math.pi,13)],.007,6); kon(bm,'Obręcz wiadra',zel); bm=bmesh.new(); walec(bm,w_+Vector((0,0,.26)),w_+Vector((0,0,.262)),.148,24); kon(bm,'Woda',mat('woda beczki','#0E1A1C',.04))
    for sx in (-1,1):   # słupki wejścia po obu stronach schodów
        p=Vector((CX+sx*.65,CY+S,0)); bele(p+Vector((0,0,1.0)),p+Vector((0,0,2.86)),.058,.052); bm=bmesh.new(); walec(bm,p+Vector((0,0,2.82)),p+Vector((0,0,2.88)),.068,18); walec(bm,p+Vector((0,0,1.10)),p+Vector((0,0,1.18)),.075,18); [walec(bm,p+Vector((0,0,z-.03)),p+Vector((0,0,z+.03)),.064,18) for z in ZL]; kon(bm,'Okucie słupka wejścia',zel); kulka(p+Vector((0,0,2.92)),.045,mosi,(1,1,.85))
    liny_ringu(otw)
    for (x,y,s) in ((CX,CY+R,1),)+(((CX-2.3,CY-R,-1),) if boczne else ()):   # schody do ringu
        bm=bmesh.new(); [ciosana(bm,(x,y+s*(.92-.30*i),ZP+.10+.2*i),(1.62,.36,.21),None,.03,.01) for i in range(3)]; [ciosana(bm,(x,y+s*(.92-.30*i)-s*.0,ZP+.04+.1*i),(1.54,.32,.10+.2*i),None,.02,.008) for i in range(1,3)]; kon(bm,'Schody ringu',sied)
        for t in (-.90,.90): bele((x+t,y+s*1.12,ZP),(x+t,y+s*1.12,1.20),.06); kulka((x+t,y+s*1.12,1.23),.055,mosi,(1,1,.8)); bm=bmesh.new(); rura(bm,[(x+t,y+s*1.12,1.05),(x+t*.93,y+s*.62,1.22),(x+t*.80,y+s*.02,1.62),(x+t*.72,y-s*.52,1.92)],.024,10); kon(bm,'Poręcz z liny',lina)
ZL=(1.60,1.95,2.30,2.65); FURTKA=.65
def liny_ringu(otw=0.0,ug=()):
    """Sprężyste liny jak w grze (BraxLina): ug = [(strona 0–3, miejsce, wychylenie 0–0.2 m, wysokość)], otw 0–1: furtka lin nad schodami."""
    S=3.10; zel=mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70); bi,cz=mat('skóra jasna','#B9AE98',.48,szum=.35,skala=90),mat('skóra czerwona','#6E1114',.42,szum=.35,skala=90); mosi=mat('mosiądz','#B08A3C',.32,1,szum=.2,skala=60); wyn=[]
    def lin(P,ma,n='Lina ringu'):
        bm=bmesh.new(); rura(bm,P,.028,12); wyn.append(kon(bm,n,ma,True)); bm=bmesh.new(); dl=0   # szew skórzanej owijki
        for a,b in zip(P,P[1:]):
            dl+=(b-a).length
            if dl>.16: dl=0; t=(b-a).normalized(); u=t.orthogonal().normalized(); w=t.cross(u); rura(bm,okrag(a,.0285,12,(u,w)),.0028,4,True)
        wyn.append(kon(bm,'Owijka liny',mat('szew owijki','#2A1A12',.8)))
    for i in range(4):
        O=Matrix.Translation((CX,CY,0))@Matrix.Rotation(i*math.pi/2,4,'Z'); od=[(-S+.02,S-.02)] if i!=2 else [(-S+.02,-FURTKA),(FURTKA,S-.02)]
        def pt(x,z):
            y=-S; dz=-.018*(1-(x/S)**2)
            for st,x0,w,zz in ug:
                if st==i: k=w*math.exp(-((x-x0)/.85)**2)*(1-(abs(x)/S)**4)*math.exp(-((z-zz)/.55)**2); y-=k; dz-=.12*k
            return O@Vector((x,y,z+dz))
        for k,z in enumerate(ZL):
            for a,b in od: lin([pt(float(x),z) for x in np.linspace(a,b,max(8,int((b-a)/.11)))],cz if k==3 else bi)
            bm=bmesh.new(); [walec(bm,O@Vector((s*(S-.20),-S,z)),O@Vector((s*(S+.04),-S-.02,z)),.019,10) for s in (-1,1)]; [walec(bm,O@Vector((s*(S-.13),-S,z-.028)),O@Vector((s*(S-.13),-S,z+.028)),.012,8) for s in (-1,1)]; wyn.append(kon(bm,'Ściągacz liny',zel))
        for x in ((-1.05,1.05) if i!=2 else (-1.85,1.85)): bm=bmesh.new(); rura(bm,[pt(x,z) for z in (1.56,1.72,1.95,2.12,2.30,2.48,2.69)],.013,7); wyn.append(kon(bm,'Spinka lin',cz))
    # furtka: cztery krótkie liny na wspólnej skórzanej listwie, obrót na lewym słupku
    H=Vector((CX-FURTKA,CY+S,0)); kat=-math.radians(82)*otw; R_=Matrix.Rotation(kat,3,'Z'); dl=2*FURTKA-.06
    for k,z in enumerate(ZL): lin([H+R_@Vector((x,0,0))+Vector((0,0,z-.05*otw*math.sin(math.pi*x/dl)-.012*math.sin(math.pi*x/dl))) for x in np.linspace(.04,dl,12)],cz if k==3 else bi,'Lina furtki')
    e=H+R_@Vector((dl,0,0)); bm=bmesh.new(); deska(bm,e+Vector((0,0,2.125)),(.07,.05,1.20),R_.to_4x4(),.018); wyn.append(kon(bm,'Listwa furtki',cz,True)); bm=bmesh.new()
    for z in ZL: rura(bm,[e+R_@Vector((.03,0,0))+Vector((0,0,z)),e+R_@Vector((.075,.03,0))+Vector((0,0,z+.02)),e+R_@Vector((.10,0,0))+Vector((0,0,z)),e+R_@Vector((.075,-.02,0))+Vector((0,0,z-.02))],.008,6)
    wyn.append(kon(bm,'Hak mosiężny',mosi)); return wyn
def ogniwo(bm):
    n=len(bm.verts); g=[bm.verts.new((.030*math.cos(a)*1.0+.010*math.cos(b)*math.cos(a),.010*math.sin(b),.055*math.sin(a)+.010*math.cos(b)*math.sin(a))) for a in np.linspace(0,2*math.pi,13)[:-1] for b in np.linspace(0,2*math.pi,7)[:-1]]
    for i in range(12):
        for j in range(6): bm.faces.new((g[i*6+j],g[((i+1)%12)*6+j],g[((i+1)%12)*6+(j+1)%6],g[i*6+(j+1)%6]))
    return g
if __name__=='__main__':
    tryb,szer,spp,widoki=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),sys.argv[4].split(','); pora=sys.argv[5] if len(sys.argv)>5 else 'dzien'; t0=time.time(); sc=otworz(BAZA+'oboz.blend','PREMIUM · hala turniejowa'); buduj(pora=='noc','zewn' in widoki); print('budowa',round(time.time()-t0),'s, trójkątów',sum(len(o.data.polygons) for o in bibl.kol.objects if o.type=='MESH'),flush=True)
    bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_arena_glowna.blend',compress=True)
    KAM={'zewn':((36.6,-46.6,2.0),(44.4,-60,3.5),62),'srodek':((46.3,-61.6,2.2),(43.6,-76,2.75),72),'ring':((38.4,-67.4,2.5),(44.6,-75.2,1.9),62),'puchar':((49.5,-65.3,1.75),(50.35,-62.3,1.62),44),'drabinka':((38.3,-64.6,1.75),(37.6,-61,1.85),50),'wejscie':((46.1,-66.2,2.45),(43.9,-71.4,1.62),56),'podium':((45.2,-80.7,2.0),(44,-87.5,3.15),70)}
    if pora=='noc': noc(1.0); e=.55
    else: slonce(-38,30,3.6,(1,.82,.60)); e=.0 if widoki==['zewn'] else .30
    if any(w!='zewn' for w in widoki):
        for y in (-83,-65): pole((CX,y,6.0),260 if pora=='noc' else 420,6.0,(1,.80,.58))
    for w in widoki: render(BAZA+f"v/a2_po_{w}{'_noc' if pora=='noc' else ''}.jpg",*KAM[w],szer,spp,.56,e if w!='zewn' else (-.1 if pora!='noc' else 1.0))
