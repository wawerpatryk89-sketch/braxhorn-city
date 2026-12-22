"""Brama z wieżami, przystanek z bali, tablica planu dnia z masztem, ognisko; przestawione lampy i drzewo z drogi."""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
from chata import *
import wiaty as W, arena_glowna as A
def wieza(x,y,kat):
    """Drewniana wieża strażnicza 6 m z daszkiem, drabiną i reflektorem."""
    m=S.m_; k=bibl.kol; st=set(k.objects); h=3.9
    for a in (-1,1):
        for b in (-1,1): bele((a*1.05,b*1.05,-.1),(a*.92,b*.92,h+2.15),.14,.115); cegly_kamienne((a*1.05,b*1.05,0),.25,.25,.40,m['kam'],.17,.25)
    for i in range(4):
        O=Matrix.Rotation(i*math.pi/2,4,'Z'); bele(O@Vector((-1.02,-1.03,.55)),O@Vector((1.0,-.98,2.95)),.06); i%2 and bele(O@Vector((1.02,-1.03,.55)),O@Vector((-1.0,-.98,2.95)),.06); bele(O@Vector((-1.35,-.97,h-.12)),O@Vector((1.35,-.97,h-.12)),.105)
        bm=bmesh.new(); [deska(bm,O@Vector((-1.12+.187*j,-1.22,h+.52)),(.17,.045,.98),O.to_3x3().to_4x4(),.010) for j in range(13)]; kon(bm,'Balustrada wieży',m['des']); bele(O@Vector((-1.3,-1.22,h+1.05)),O@Vector((1.3,-1.22,h+1.05)),.055,ma=m['jasny'])
    bm=bmesh.new(); [deska(bm,(-1.2+.20*j,0,h),(.193,2.6,.06),None,.008) for j in range(13)]; kon(bm,'Podest wieży',m['des']); dach(-1.55,1.55,-1.55,1.55,h+2.1,h+3.0,'gont',.22,os='x'); [bele((1.30,s*.24,0),(1.34,s*.24,h+1.0),.035,ma=m['jasny']) for s in (-1,1)]; [bele((1.30+.003*q,-.26,q*.33+.3),(1.30+.003*q,.26,q*.33+.3),.022,ma=m['jasny']) for q in range(12)]
    klosz((0,-1.55,h+1.75),(0,-9,0),900,64,.9); bm=bmesh.new(); rura(bm,[(0,-1.0,h+2.05),(0,-1.4,h+2.0),(0,-1.52,h+1.92)],.02,8); kon(bm,'Uchwyt reflektora',m['zel']); lampa_naft((.5,.4,h+.03),10); choragiew((0,-1.28,h-.18),0,.95,2.3); nowe=[o for o in k.objects if o not in st]; bpy.context.view_layer.update()
    for o in nowe: o.matrix_world=Matrix.Scale(.84,4)@o.matrix_world
    przestaw(nowe,(x,y,ziemia(x,y)),kat)
def brama():
    m=S.m_; W.czysc(lambda p:p[16:].startswith('Brama przesuwna') and 'oryginalny szyld' not in p,-1,-1,0,0)
    for o in bpy.data.objects:
        if 'oryginalny szyld 3D' in o.get('unity_sciezka',''): o.matrix_world=Matrix.Translation((0,0,.42))@o.matrix_world
    for s in (-1,1):
        x=s*4.75; cegly_kamienne((x,-124.7,-.02),.82,.82,1.15,m['kam'],.22,.38); bm=bmesh.new(); ciosana(bm,(x,-124.7,1.18),(1.95,1.95,.16),None,.05,.012); kon(bm,'Czapa filaru',m['kam'][1])
        for a in (-1,1):
            for b in (-1,1): bele((x+a*.27,-124.7+b*.27,1.2),(x+a*.27,-124.7+b*.27,4.55),.255,.235,seg=22)
        for z in (1.75,3.0,4.15): bm=bmesh.new(); deska(bm,(x,-124.7,z),(1.10,1.10,.12),None,.05,seg=3); kon(bm,'Obręcz filaru',m['zel']); 
        misa((x+s*0,-124.7-1.25 if False else -124.7,-9),.1,0) if False else None
        glowa_byka((x,-124.7+.98,3.45),(0,1,-.05),1.12); glowa_byka((x,-124.7-.98,3.45),(0,-1,-.05),1.12)
        bele((x-s*.35,-124.7,3.2),(x-s*1.9,-124.7,4.62),.15); cegly_kamienne((s*6.35 if s<0 else 8.55,-123.3,0),.38,.38,1.05,m['kam'],.19,.3); misa((s*6.35 if s<0 else 8.55,-123.3,1.06),1.15,240)
    for b in (-1,1): bele((-5.9,-124.7+b*.25,4.80),(5.9,-124.7+b*.25,4.80),.26,seg=22)
    [wiazanie((s*4.75,-124.7+b*.25,4.80),(1,0,0),.265,12) for s in (-1,1) for b in (-1,1)]
    bm=bmesh.new(); n=36; [deska(bm,(-4.02+8.05*(i+.5)/n,-125.05,1.16),(8.05/n-.008,.07,2.16),None,.012) for i in range(n)]; kon(bm,'Skrzydło bramy',m['des']); bm=bmesh.new(); [deska(bm,(0,-125.05+s*.05,z),(8.15,.03,.16),None,.010) for z in (.45,1.16,1.95) for s in (-1,1)]; [walec(bm,(-3.8+.69*i,-125.13,z),(-3.8+.69*i,-124.97,z),.026,10) for i in range(12) for z in (.45,1.16,1.95)]; [walec(bm,(a,-125.09,.09),(a,-125.01,.09),.10,20) for a in (-3.4,0,3.4)]; kon(bm,'Okucie bramy',m['zel']); znak_=S.znak_byka((0,-124.955,1.18),math.pi,1.55,m['zel'],.03); S.znak_byka((0,-125.145,1.18),0,1.55,m['zel'],.03)
    wieza(-9.4,-123.45,0); wieza(10.4,-123.63,0)
    for s in (-1,1):   # lampy na belce: jedne w górę na szyld, drugie w dół na skrzydło, z obu stron bramy
        for x in (-2.7,0,2.7): bm=bmesh.new(); rura(bm,[(x,-124.7+s*.35,4.95),(x,-124.7+s*1.1,4.85),(x,-124.7+s*1.55,4.70)],.022,8); kon(bm,'Wysięgnik lampy',m['zel']); klosz((x,-124.7+s*1.55,4.62),(x*.9,-124.7+s*.15,5.95),170,100,.55)
        for x in (-2.0,2.0): bm=bmesh.new(); rura(bm,[(x,-124.7+s*.35,4.62),(x,-124.7+s*1.2,4.60),(x,-124.7+s*1.6,4.42)],.022,8); kon(bm,'Wysięgnik lampy',m['zel']); klosz((x,-124.7+s*1.6,4.28),(x*.8,-124.7+s*.6,.6),420,96,.62)
def walec_hak(p,q,ma): bm=bmesh.new(); walec(bm,p,q,.012,8); kon(bm,'Hak lampy',ma)
def przystanek():
    m=S.m_; W.czysc(lambda p:'Wlascicielska wiata 3D' in p or (p[16:].startswith('Dojazd') and 'Słupek ochronny' in p) or 'OBÓZ NOWE · szyldy' in p,24.5,29.5,-95.5,-83); x0,x1,y0,y1=27.75,30.35,-94.7,-89.3
    bm=bmesh.new(); [deska(bm,((x0+x1)/2,y0+.27*(i+.5),.10),(x1-x0,.262,.07),None,.008) for i in range(20)]; kon(bm,'Podest przystanku',m['des'])
    for x,h in ((x0+.1,2.75),(x1-.1,2.45)):
        for y in (y0+.15,(y0+y1)/2,y1-.15): bele((x,y,0),(x,y,h),.105); cegly_kamienne((x,y,0),.21,.21,.36,m['kam'],.16,.24)
        bele((x,y0-.3,h+.05),(x,y1+.3,h+.05),.10)
    bm=bmesh.new(); [deska(bm,(x1-.1,(y0+y1)/2,.32+.262*i),(.06,y1-y0-.2,.255),None,.010) for i in range(8)]; [deska(bm,((x0+x1)/2+.35,y,.32+.262*i),(1.75,.06,.255),None,.010) for y in (y0+.15,y1-.15) for i in range(6)]; kon(bm,'Ściany przystanku',m['des'])
    a=math.atan2(.30,2.6); bm=bmesh.new(); [deska(bm,((x0+x1)/2,y0-.45+.21*(i+.5),2.74),(3.5,.203,.04),Matrix.Rotation(a,4,'Y'),.007) for i in range(30)]; kon(bm,'Dach przystanku',m['bal'][0]); V,F_=[],[]
    for r in range(18):
        xx=(x0+x1)/2-1.68+.196*r; y=y0-.48
        while y<y1+.45: w=random.uniform(.09,.16); M4=Matrix.Translation((xx,y+w/2,2.79-(xx-(x0+x1)/2)*math.tan(a)+random.uniform(0,.007)))@Matrix.Rotation(a-.05,4,'Y'); n=len(V); [V.append(M4@Vector((dx,dy,dz))) for dx in (-.15,.15) for dy in (-w/2+.003,w/2-.003) for dz in (-.008,.008)]; F_+=[tuple(n+q for q in t) for t in ((0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3))]; y+=w
    me=bpy.data.meshes.new('Gont'); me.from_pydata(V,[],F_); me.materials.append(mat('gont',**GONT)); me.update(); dodaj('Gont',me)
    bm=bmesh.new(); ciosana(bm,(x1-.48,(y0+y1)/2,.60),(.42,4.4,.09),None,.02,.006); kon(bm,'Ławka przystanku',m['sied']); [bele((x1-.62,y,.32),(x1-.34,y,.32),.17) for y in (y0+.8,(y0+y1)/2,y1-.8)]
    bm=bmesh.new(); deska(bm,(x0+.02,(y0+y1)/2,2.46),(.07,3.0,.46),None,.025); kon(bm,'Szyld przystanku',m['des']); napis('PRZYJAZDY',(x0-.018,(y0+y1)/2,2.45),(math.pi/2,0,-math.pi/2),.42,mat('litery szyldu','#D8C79C',.8,szum=.3,skala=90),.008,ANT); [lampa_naft((x0+.35,y,2.02),14,.35) for y in (y0+.9,y1-.9)]; S.beczka(x0+.4,y0+.55); S.skrzynia((x0+.55,y1-.55),.7,.5,.42)
    for y in (-99,-93,-86): bele((24.05,y,-.1),(24.05,y,.92),.10,.09); bm=bmesh.new(); walec(bm,(24.05,y,.62),(24.05,y,.72),.103,20); kon(bm,'Opaska słupka',m['skbi'] if 'skbi' in m else mat('emalia biała','#E4E0D4',.35,szum=.1,skala=40))
def plac_apelowy():
    m=S.m_; W.czysc(lambda p:p[16:].startswith('Plac apelowy'),-15,-5,-71,-67); k=bibl.kol; st=set(k.objects)
    for s in (-1,1): bele((s*1.75,0,.1),(s*1.75,0,3.15),.13,.115); cegly_kamienne((s*1.75,0,0),.29,.29,.5,m['kam'],.18,.26); bele((s*1.75,-.5,3.0),(s*1.75,.5,3.0),.075); wiazanie((s*1.75,0,2.75),(0,0,1),.118,6)
    bele((-2.05,0,3.14),(2.05,0,3.14),.095); dach(-2.2,2.2,-.55,.55,3.06,3.48,'gont',.15,os='x',krokwie=False); bm=bmesh.new(); [deska(bm,(0,-.02,.98+.262*i),(3.26-.03*(i%2),.075,.255),None,.012) for i in range(8)]; kon(bm,'Tablica planu',m['des']); bm=bmesh.new(); [deska(bm,(s*1.45,-.064,1.9),(.08,.012,1.98),None,.004) for s in (-1,1)]; kon(bm,'Okucie tablicy',m['zel']); lit=mat('litery szyldu','#D8C79C',.8,szum=.3,skala=90)
    napis('PLAN DNIA',(.18,-.066,2.66),ROT,.36,lit,.008,ANT); S.znak_byka((-1.02,-.075,2.66),0,.42,m['zel'])
    for i,t in enumerate(('ROZGRZEWKA','TRENING','STOŁÓWKA','SPARING')): z=2.18-.36*i; bm=bmesh.new(); deska(bm,(.0,-.085,z),(2.55,.035,.30),Matrix.Rotation(random.uniform(-.006,.006),4,'Y'),.010); kon(bm,'Deszczułka planu',m['jas'] if i%2 else m['jas2']); napis(str(i+1),(-1.08,-.106,z-.004),ROT,.22,m['wyp'],.002,ANT); q=napis(t,(-.86,-.106,z-.004),ROT,.225,m['wyp'],.002,ANT); q.data.align_x='LEFT'; [kulka((s*1.2,-.108,z),.014,m['zel'],seg=8) for s in (-1,1)]
    for s in (-.7,.7): bm=bmesh.new(); rura(bm,[(s,-.35,3.05),(s,-.75,3.15),(s,-.95,3.05)],.012,7); kon(bm,'Wysięgnik lampy',m['zel']); klosz((s,-.95,2.94),(s*.9,0,1.9),30,112,.42)
    nowe=[o for o in k.objects if o not in st]; miejsce=next(((x,y) for y in (-67.6,-67.2,-70.6,-71.0,-66.6) for x in (-12,-11.4,-12.8) if not any(na_sciezce(x+a,y+b) for a in (-2.1,-1,0,1,2.1) for b in (-.5,0,.5))),(-12,-69)); print('tablica planu dnia',miejsce); przestaw(nowe,(miejsce[0],miejsce[1],0),0)
    fx=next(((x,y) for y in (-68.0,-67.4,-70.4,-66.8) for x in (-7,-7.6,-6.4,-8.2) if not any(na_sciezce(x+a,y+b) for a in (-.6,0,.6) for b in (-.6,0,.6))),(-7,-69)); print('maszt flagowy',fx); x,y=fx; bele((x,y,-.2),(x,y,9.2),.13,.07,seg=22,ma=m['jasny']); cegly_kamienne((x,y,0),.62,.62,.42,m['kam'],.2,.32); cegly_kamienne((x,y,.40),.40,.40,.34,m['kam'],.17,.27); kulka((x,y,9.26),.12,m['mosi']); bm=bmesh.new(); [rura(bm,[(x+.10+d,y,1.2),(x+.09+d*.6,y,5),(x+.08,y,9.0)],.007,6) for d in (0,.05)]; rura(bm,[(x+.02,y-.08,1.15),(x+.16,y-.05,1.25),(x+.16,y+.05,1.35)],.014,7); kon(bm,'Lina masztu',m['lina'])
    bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); G=[[bm.verts.new((x+.09+2.5*(i/22),y+.16*math.sin(i*.55+j*.12)*(i/22)**.7,8.75-1.55*(j/12)-.10*(i/22)**2)) for j in range(13)] for i in range(23)]
    for i in range(22):
        for j in range(12): f=bm.faces.new((G[i][j],G[i+1][j],G[i+1][j+1],G[i][j+1])); f.smooth=True; [setattr(l[uv],'uv',(u,1-v)) for l,(u,v) in zip(f.loops,((i/22,j/12),((i+1)/22,j/12),((i+1)/22,(j+1)/12),(i/22,(j+1)/12)))]
    from PIL import Image,ImageDraw
    mt=Image.open(T+'mata.png').convert('RGB'); N=2048; kr=mt.crop((N//2-432,N//2-432,N//2+432,N//2+432)).resize((560,560),Image.LANCZOS); fl=Image.new('RGB',(1024,640),(74,13,16)); d=ImageDraw.Draw(fl); d.rectangle((14,14,1009,625),outline=(190,146,70),width=7); ms=Image.new('L',(560,560),0); ImageDraw.Draw(ms).ellipse((2,2,557,557),fill=255); fl.paste(kr,(232,40),ms); fl.save(T+'flaga.png'); kon(bm,'Flaga obozu',mat('flaga obozu',r=.9,img=T+'flaga.png',szum=.5,skala=260),True)
def ognisko(noc_=False):
    m=S.m_; W.czysc(lambda p:p[16:].startswith('Ognisko leśne'),-74,-60,-14,0); x,y=-67.,-7.; bm=bmesh.new(); nr,na=26,90; Gd=[[bm.verts.new((x+5.9*i/nr*math.cos(2*math.pi*j/na),y+5.9*i/nr*math.sin(2*math.pi*j/na),.035*(1-(i/nr)**4)+.02*noise.noise(Vector((i*.4*math.cos(j/14.3),i*.4*math.sin(j/14.3),3))))) for j in range(na)] for i in range(1,nr+1)]; c0=bm.verts.new((x,y,.04)); [setattr(bm.faces.new((c0,Gd[0][j],Gd[0][(j+1)%na])),'smooth',True) for j in range(na)]
    for i in range(nr-1):
        for j in range(na): bm.faces.new((Gd[i][j],Gd[i+1][j],Gd[i+1][(j+1)%na],Gd[i][(j+1)%na])).smooth=True
    kon(bm,'Polana ogniska',m['zie']); S_=kamienie(8)
    for ro,n,sk in ((1.18,17,.44),(1.42,20,.30)):
        for i in range(n): a=2*math.pi*(i+.5*(ro>1.3))/n; o=dodaj('Głaz ogniska',random.choice(S_)); q=sk*random.uniform(.85,1.15); o.location=(x+ro*math.cos(a),y+ro*math.sin(a),.10 if ro<1.3 else .05); o.scale=(q,q*.85,q*.8); o.rotation_euler=(0,0,a*3)
    bm=bmesh.new(); bmesh.ops.create_circle(bm,cap_ends=True,segments=40,radius=1.08,matrix=Matrix.Translation((x,y,.055))); kon(bm,'Popiół',mat('popiół','#26221F',.98,plamy=.6,plskala=9,szum=1,skala=40))
    for i in range(9): a=2*math.pi*i/9; bele((x+.78*math.cos(a),y+.78*math.sin(a),.10),(x+.05*math.cos(a+.5),y+.05*math.sin(a+.5),1.02+.05*(i%3)),.075,.055,ma=[mat('polano w ognisku','#0E0805',.98,0,'#FF5A00',.03,szum=.8,skala=30),przekroj()])
    [bele((x-.6+.3*i,y-.55,.10),(x-.55+.28*i,y+.6,.13),.085,ma=[mat('polano w ognisku'),przekroj()]) for i in range(5)]; plomien((x,y,.18),1.75,800 if noc_ else 260); plomien((x+.22,y-.18,.15),1.05,60); plomien((x-.24,y+.16,.15),1.1,60)
    for i in range(3): a=.5+i*2.094; bele((x+1.55*math.cos(a),y+1.55*math.sin(a),0),(x+.03*math.cos(a+3.1),y+.03*math.sin(a+3.1),2.75),.05,.04)
    wiazanie((x,y,2.62),(0,0,1),.10,7); bm=bmesh.new(); rura(bm,[(x,y,2.55),(x,y,2.02)],.008,6); kon(bm,'Łańcuch kotła',m['zel'])
    for i in range(8):   # ciosane ławy z oparciem w tych samych miejscach
        a=math.pi/4*i; px,py=x+5.0*math.cos(a),y+5.0*math.sin(a); O=Matrix.Translation((px,py,0))@Matrix.Rotation(a+math.pi/2,4,'Z'); R3=O.to_3x3().to_4x4(); bm=bmesh.new(); ciosana(bm,O@Vector((0,0,.45)),(2.25,.42,.10),R3,.025,.007); kon(bm,'Ława ogniska',m['sied']); [bele(O@Vector((s*.75,-.2,.23)),O@Vector((s*.75,.2,.23)),.19,seg=22,ma=[bpy.data.materials['polyhaven-bark_brown_01'],przekroj()]) for s in (-1,1)]
        if i%2==0: bm=bmesh.new(); prof=[(-.225,.28),(-.215,.47),(-.19,.505),(0,.512),(.19,.505),(.215,.47),(.222,.22)]; G=[[bm.verts.new(O@Vector((.55+.6*(j/7-.5),q,z+.004*math.sin(j*2+q*20)))) for q,z in prof] for j in range(8)]; [setattr(bm.faces.new((G[j][c],G[j][c+1],G[j+1][c+1],G[j+1][c])),'smooth',True) for j in range(7) for c in range(6)]; kon(bm,'Koc przy ognisku',random.choice((m['bordo'],mat('koc zielony','#26382A',.96,szum=.9,skala=200,sheen=.3))),True)
    sag(x-5.6,y+3.6,0,.8,2.4,5); S.beczka(x+3.4,y+4.9); [bele((x+5.9*math.cos(a),y+5.9*math.sin(a),0),(x+5.9*math.cos(a),y+5.9*math.sin(a),2.35),.07) for a in (.39,1.96,3.53,5.1)]; [(lampa_naft((x+5.72*math.cos(a),y+5.72*math.sin(a),1.75),26,.1),walec_hak((x+5.92*math.cos(a),y+5.92*math.sin(a),2.19),(x+5.70*math.cos(a),y+5.70*math.sin(a),2.19),S.m_['zel'])) for a in (.39,1.96,3.53,5.1)]
def przesuniecia():
    W_=[o for o in bpy.data.objects if 'światła dojścia' in o.get('unity_sciezka','') and o.type=='MESH']; W_=[o for o in W_ if (lambda c:math.hypot(c.x-9.3,c.y+123.2)<1.6)(sum((o.matrix_world@Vector(b) for b in o.bound_box),Vector())/8)]; print('latarnia w wieży — usunięta',len(W_))
    for o in W_: ob.pop(o['unity_id'],None); bpy.data.objects.remove(o)
    for f,xy,pr,w in (('światła dojścia',(0,-114.5),1.4,(5.3,0,0)),('Las — ',(-31.06,-27.07),2.2,(0,3.4,-.05)),('światła dojścia',(28,-110),1.4,(1.5,3.4,0)),('światła dojścia',(28,-100),1.4,(.7,0,0)),('światła dojścia',(28,-90),1.4,(.7,4.0-.6+1.8,0)),('światła dojścia',(28,-80),1.4,(.7,0,0)),('światła dojścia',(-4,-74.6),1.3,(0,2.7,0)),('światła dojścia',(6,-74.6),1.3,(0,2.7,0))): print('przesunięte',f,xy,przesun_obozowe(f,xy,pr,w))
def buduj(noc_=False):
    S.materialy(); przesuniecia(); brama(); przystanek(); plac_apelowy(); ognisko(noc_)
    def sz(x,y):
        if math.hypot(x+67,y+7)<6: return 0
        d=min(math.hypot(x+67,y+7)-6 if x<-50 else 99, max(-15.5-x,x+5,-72-y,y+66) if -25<x<4 and y>-80 else 99, abs(y+122.8)-.3 if y<-115 and 5<abs(x)<20 else 99); g=noise.noise(Vector((x*.25,y*.25,411)))*.5+.5; return min(1,.7*math.exp(-max(0,d)/.6)+max(0,(g-.36)*1.9)*max(0,1-max(0,d)/8)) if d<9 else 0
    print('trawa',trawnik(26000,(-80,-54,-20,6),sz,(.13,.30)),trawnik(9000,(-22,0,-78,-62),sz,(.13,.28)),trawnik(9000,(-20,22,-127,-117),sz,(.13,.30)))
if __name__=='__main__':
    szer,spp,widoki=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3].split(','); pora=sys.argv[4] if len(sys.argv)>4 else 'dzien'; t0=time.time(); otworz(BAZA+'oboz.blend','PREMIUM · brama, plac, ognisko'); buduj(pora=='noc'); print('budowa',round(time.time()-t0),'s',flush=True); bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_brama.blend',compress=True)
    KAM={'brama':((-3.4,-108.6,2.2),(.4,-124.5,3.6),62),'brama_zewn':((3.0,-141.5,2.2),(-.2,-124.7,3.4),58),'przystanek':((23.5,-84.4,2.1),(26.6,-91.6,1.35),62),'plan':((-13.6,-75.2,2.0),(-9.4,-68,2.6),58),'ognisko':((-59.8,-13.6,2.1),(-67.2,-6.6,.8),60)}
    if pora=='noc': noc(1.0); e=.9
    else: slonce(-125,30,3.6,(1,.87,.70)); e=-.1
    for w in widoki: render(BAZA+f"v/br_{w}{'_noc' if pora=='noc' else ''}.jpg",*KAM[w],szer,spp,.56,e)
