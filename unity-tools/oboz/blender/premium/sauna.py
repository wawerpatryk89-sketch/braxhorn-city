import sys; sys.path.insert(0,'/home/claude/blend/premium')
from bibl import *
tryb=sys.argv[1]; szer,spp=int(sys.argv[2]),int(sys.argv[3]); widoki=sys.argv[4].split(',')
sc=otworz(BAZA+'oboz.blend','PREMIUM · sauna'); X0,X1,Y0,Y1=-50.75,-43.25,-88.05,-81.95; ZF=.16; EA,RI=2.75,4.45; DX=-47.0
KAM={'zewn':((-41.3,-95.6,2.0),(-47.4,-86.0,1.75),50),'srodek':((-49.7,-87.35,1.8),(-45.9,-83.9,1.0),66)}
print('stare',usun(lambda p:p.split('/')[1] in ('Sauna','Sauna — nowy dach')),flush=True)
kamM=[mat('głaz ciemny','#5B5954',.88,plamy=.55,plskala=6,szum=.75,skala=24,glebia=.012),mat('głaz jasny','#7D776C',.88,plamy=.5,plskala=6,szum=.7,skala=24,glebia=.012),mat('głaz brąz','#66594B',.9,plamy=.5,plskala=6,szum=.7,skala=24,glebia=.012)]; zel=mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70); jasne=drewno('świerk saunowy',(1.12,.86,.60)); ciemne=drewno('belka ciemna',(.40,.28,.20)); miedz=mat('miedź','#A85A32',.3,1,plamy=.35,plskala=9)
# podmurówka i ściany z bali
bm=bmesh.new()
for a,b in (((X0,Y0),(X1,Y0)),((X1,Y0),(X1,Y1)),((X1,Y1),(X0,Y1)),((X0,Y1),(X0,Y0))):
    a,b=Vector((*a,0)),Vector((*b,0)); n=int((b-a).length/.36); k=math.atan2((b-a).y,(b-a).x)
    for i in range(n):
        c=a.lerp(b,(i+.5)/n); c.z=.08; ciosana(bm,c,((b-a).length/n+.01,random.uniform(.40,.5),random.uniform(.24,.32)),Matrix.Rotation(k,4,'Z'),.07,.03)
for f in bm.faces: f.material_index=int(abs(f.calc_center_median().x*3+f.calc_center_median().y*2))%3
kon(bm,'Podmurówka',kamM)
W=X1-X0; H=Y1-Y0; dr=(DX-X0-.52,DX-X0+.52,.0,2.28); ok=(H/2-.55,H/2+.55,1.18,1.98)
sciana_bali((X0,Y0),(X1,Y0),.2,EA,otwory=(dr,)); sciana_bali((X0,Y1),(X1,Y1),.2,EA); sciana_bali((X1,Y0),(X1,Y1),.2,EA+.1,otwory=(ok,),faza=1); sciana_bali((X0,Y0),(X0,Y1),.2,EA+.1,otwory=(ok,),faza=1)
for y in (Y0,Y1): szczyt_bali((X0,y),(X1,y),EA+.02,RI,otwory=((W/2-.3,W/2+.3,3.28,3.72),) if y==Y0 else ())
okno((DX,Y0,3.5),0,.5,.36,1.6)
for x,k in ((X0,-math.pi/2),(X1,math.pi/2)): okno((x,(Y0+Y1)/2,1.58),k,.98,.7,1.3 if 'zewn' in widoki else .8)
drzwi((DX,Y0,ZF+.02),0,.96,2.1,(.42,.20,.12))
dach(X0-.15,X1+.15,Y0-1.55,Y1+.45,EA+.12,RI+.18,'darń',.38)
# ganek: dwa słupy, belka, pomost z desek
bm=bmesh.new()
for x in (X0+.35,X1-.35): walec(bm,(x,Y0-1.35,0),(x,Y0-1.35,EA+.16),.11,18); [walec(bm,(x,Y0-1.35,EA-.5),(x+s*.5,Y0-1.35,EA+.05),.055,10) for s in ((1,) if x<DX else (-1,))]
walec(bm,(X0-.25,Y0-1.35,EA+.1),(X1+.25,Y0-1.35,EA+.1),.11,18); kon(bm,'Słupy ganku',drewno('bal miodowy',(.86,.58,.37)))
bm=bmesh.new(); n=int((W-.3)/.155)
for i in range(n): deska(bm,Vector((X0+.15+(i+.5)*(W-.3)/n,Y0-.85,.115)),((W-.3)/n-.008,1.35,.045),None,.008)
kon(bm,'Pomost ganku',ciemne)
# szyld wypalony w desce
bm=bmesh.new(); deska(bm,Vector((DX,Y0-1.50,EA-.06)),(1.7,.05,.36),None,.02); kon(bm,'Szyld',drewno('szyld jasny',(1.0,.74,.5))); napis('SAUNA',(DX,Y0-1.528,EA-.065),(math.pi/2,0,0),.27,mat('wypalone','#1C100A',.95)); bm=bmesh.new()
for x in (-.7,.7): rura(bm,[Vector((DX+x,Y0-1.42,EA+.12)),Vector((DX+x,Y0-1.5,EA+.1))],.008,6)
kon(bm,'Zawiesia',zel)
for x in (DX-1.25,DX+1.25): lampa_naft((x,Y0-1.35,EA-.52),16,.28)
# komin z kamieni
kx,ky=X1-.95,-85.9; cegly_kamienne((kx,ky,3.2),.42,.42,1.95,kamM); bm=bmesh.new(); deska(bm,Vector((kx,ky,5.18)),(1.0,1.0,.08),None,.02); kon(bm,'Czapa komina',kamM[0])
# kosze na zewnątrz: balia z gorącą wodą, sąg, wiadra
bx,by=X0-.05,Y0-2.55; zb=ziemia(bx,by); bm=bmesh.new(); n=30
for i in range(n): a=i*2*math.pi/n; deska(bm,Vector((bx+.95*math.cos(a),by+.95*math.sin(a),zb+.5)),(.05,2*math.pi*.95/n-.005,1.0),Matrix.Rotation(a,4,'Z'),.01)
kon(bm,'Balia',drewno('klepka',(.78,.50,.32))); bm=bmesh.new()
for z in (.18,.55,.88): rura(bm,okrag((bx,by,zb+z),.985,48),.014,6,True)
kon(bm,'Obręcze',zel); bm=bmesh.new(); bmesh.ops.create_circle(bm,cap_ends=True,segments=40,radius=.93,matrix=Matrix.Translation((bx,by,zb+.86))); wo=mat('woda','#0F2A2C',.04,szum=.35,skala=7,glebia=.02); kon(bm,'Woda',wo); bm=bmesh.new(); [ (deska(bm,Vector((bx+1.18+.24*i,by,zb+.52-.24*i)),(.26,.7,.05)),[deska(bm,Vector((bx+1.18+.24*i,by+s*.3,(zb+.5-.24*i)/2)),(.05,.05,zb+.5-.24*i)) for s in (-1,1)]) for i in range(2)]; kon(bm,'Schodki balii',ciemne)
if 'zewn' in widoki: para((bx,by,zb+.85),1.9,1.7,KAM['zewn'][0],.55,4); para((kx,ky,5.2),1.3,2.4,KAM['zewn'][0],.45,3)
def wiadro(x,y,z,r=.15,h=.28,ma=None):
    bm=bmesh.new()
    for i in range(14): a=i*2*math.pi/14; deska(bm,Vector((x+r*math.cos(a),y+r*math.sin(a),z+h/2)),(.018,2*math.pi*r/14-.002,h),Matrix.Rotation(a,4,'Z'),.004)
    bmesh.ops.create_circle(bm,cap_ends=True,segments=14,radius=r,matrix=Matrix.Translation((x,y,z+.02))); kon(bm,'Wiadro',ma or drewno('klepka',(.78,.50,.32))); bm=bmesh.new(); [rura(bm,okrag((x,y,z+h*t),r+.012,22),.006,6,True) for t in (.2,.78)]; rura(bm,[Vector((x+(r+.01)*math.cos(a),y,z+h+(r*.95)*math.sin(a))) for a in np.linspace(0,math.pi,15)],.006,6); kon(bm,'Obręcz wiadra',miedz)
wiadro(DX+1.05,Y0-.55,.14); wiadro(DX+1.42,Y0-.42,.14,.13,.25); sag(X1-1.0,Y0-.48,.14,0,1.5,8)
# ---- ŚRODEK ----
bm=bmesh.new(); deska(bm,Vector(((X0+X1)/2,(Y0+Y1)/2,.07)),(W+.1,H+.1,.15),None,.01)
for a in (Y0+.13,Y1-.13): deska(bm,Vector(((X0+X1)/2,a,.24)),(W-.1,.05,.2),None,.012)
for a in (X0+.13,X1-.13): deska(bm,Vector((a,(Y0+Y1)/2,.24)),(.05,H-.1,.2),None,.012)
kon(bm,'Podwalina',ciemne)
for x,y,m in ((-48.6,-85.6,70),(-45.8,-84.2,60)):
    pole((x,y,EA-.05),m)
bm=bmesh.new(); n=int((H-.2)/.12)
for i in range(n): deska(bm,Vector(((X0+X1)/2,Y0+.1+(i+.5)*(H-.2)/n,ZF)),(W-.24,(H-.2)/n-.012,.03),None,.008)
kon(bm,'Podłoga ryflowana',drewno('podłoga sauny',(.66,.47,.33)))
bm=bmesh.new(); n=int(H/.14)
for i in range(n): deska(bm,Vector(((X0+X1)/2,Y0+(i+.5)*H/n,EA+.06)),(W-.1,H/n-.004,.025),None,.005)
kon(bm,'Sufit sauny',jasne)
# ławy trzypoziomowe w tych samych miejscach, gdzie siadają teraz zawodnicy
bm=bmesh.new(); bc=bmesh.new(); xa,xb=-49.95,-44.9
for (y,z) in ((-84.0,.58),(-83.3,.98),(-82.6,1.38)):
    for j in range(5): deska(bm,Vector(((xa+xb)/2,y-.26+j*.13,z)),(xb-xa,.115,.034),None,.012)
    deska(bm,Vector(((xa+xb)/2,y-.33,z-.045)),(xb-xa,.03,.12),None,.01)
    for i in range(6): x=xa+.06+i*(xb-xa-.12)/5; deska(bc,Vector((x,y-.28,(z+ZF)/2)),(.07,.07,z-ZF-.03),None,.008); deska(bc,Vector((x,y,z-.07)),(.05,.6,.08),None,.008)
for z in (1.62,1.76,1.90): deska(bm,Vector(((xa+xb)/2,-82.13,z)),(xb-xa,.03,.10),None,.012)
for i in range(3): x=xa+.9+i*1.65; [deska(bm,Vector((x+dx,-82.62,1.45)),(.06,.5,.02),Matrix.Rotation(0,4,'X'),.006) for dx in (-.16,-.08,0,.08,.16)]
kon(bm,'Ławy sauny',jasne); kon(bc,'Nogi ław',ciemne)
# piec: kamienny korpus, żeliwne palenisko, kosz z kamieniami, miedziany kocioł
px,py=X1-.95,-85.9; cegly_kamienne((px,py,ZF),.62,.62,.92,kamM); bm=bmesh.new(); deska(bm,Vector((px,py,ZF+.95)),(1.36,1.36,.08),None,.02); kon(bm,'Płyta pieca',kamM[0]); bm=bmesh.new(); deska(bm,Vector((X1-.17,py,1.45)),(.1,1.9,2.55),None,.02); kon(bm,'Ekran',kamM[0]); cegly_kamienne((X1-.22,py,ZF),.09,.95,2.55,kamM,.2,.36)
bm=bmesh.new(); d=Vector((-1,0,0)); fx=px-.60; deska(bm,Vector((fx-.03,py,ZF+.48)),(.06,.56,.52),None,.015); [walec(bm,(fx-.075,py+.27,ZF+z),(fx-.075,py+.27,ZF+z+.08),.018,10) for z in (.3,.58)]; rura(bm,[Vector((fx-.06,py-.2,ZF+.44)),Vector((fx-.12,py-.2,ZF+.46)),Vector((fx-.12,py-.2,ZF+.56)),Vector((fx-.06,py-.2,ZF+.58))],.012,8); kon(bm,'Drzwiczki pieca',zel); bm=bmesh.new(); deska(bm,Vector((fx-.066,py+.02,ZF+.48)),(.012,.36,.3),None,.004); kon(bm,'Szyba paleniska',mat('żar pieca','#000000',.4,0,'#FF9A10',.9)); swiatlo((fx-.35,py,ZF+.5),30,(1,.62,.32),.12); swiatlo((px,py,ZF+1.95),22,(1,.72,.45),.2)
bm=bmesh.new()
for s in (-1,1):
    for z in (1.06,1.24,1.42): deska(bm,Vector((px+s*.44,py,ZF+z)),(.02,.9,.022),None,.004); deska(bm,Vector((px,py+s*.44,ZF+z)),(.9,.02,.022),None,.004)
    for t in np.linspace(-.44,.44,7): deska(bm,Vector((px+s*.44,py+t,ZF+1.22)),(.018,.018,.46),None,.004); deska(bm,Vector((px+t,py+s*.44,ZF+1.22)),(.018,.018,.46),None,.004)
walec(bm,(px,py,ZF+1.0),(px,py,EA+.05),.10,20); kon(bm,'Kosz na kamienie',zel); S=kamienie(8,('#7B7770','#8A857B','#6C675F','#98917F'))
for z in range(4):
    for i in range(16): a=random.uniform(0,6.28); r=.36*math.sqrt(random.random()); o=dodaj('Kamień sauny',random.choice(S)); o.location=(px+r*math.cos(a)*1.05,py+r*math.sin(a)*1.05,ZF+1.05+z*.13); s=random.uniform(.2,.28); o.scale=(s,s,s*.85); o.rotation_euler=(random.random()*6,random.random()*6,random.random()*6)
walc=bmesh.new(); walec(walc,(px+.05,py-.98,ZF+.75),(px+.05,py-.98,ZF+1.35),.23,28); walec(walc,(px+.05,py-.98,ZF+1.35),(px+.05,py-.98,ZF+1.42),.23,28,.08); walec(walc,(px+.05,py-.98,ZF+1.42),(px+.05,py-.98,ZF+1.47),.03,12); walec(walc,(px-.17,py-.98,ZF+.85),(px-.27,py-.98,ZF+.85),.018,10); kon(walc,'Kocioł miedziany',miedz); cegly_kamienne((px+.05,py-.98,ZF),.30,.30,.74,kamM)
# drobiazgi: wiadra z chochlą, witki brzozowe, ręczniki, klepsydra, termometr, tabliczka
wiadro(px-1.15,py+.55,ZF+.02,.16,.27); wiadro(-49.4,-84.0,.60,.12,.2); bm=bmesh.new(); rura(bm,[Vector((-49.45,-84.0,.70)),Vector((-49.2,-84.02,.86)),Vector((-48.95,-84.05,.9))],.011,8); kon(bm,'Chochla',jasne)
def witka(p,k):
    bm=bmesh.new(); O=Matrix.Translation(p)@Matrix.Rotation(k,4,'Z')
    for i in range(9): a=random.uniform(-.25,.25); b=random.uniform(-.25,.25); rura(bm,[O@Vector((0,0,0)),O@Vector((.02,0,-.18)),O@Vector((.03+a*.35,b*.35,-.55))],.004,5)
    walec(bm,O@Vector((0,0,-.02)),O@Vector((0,0,-.20)),.022,10); kon(bm,'Gałązki',ciemne); bm=bmesh.new()
    for i in range(150): z=random.uniform(-.62,-.2); w=.04+.16*min(1,(-z-.18)*3); q=O@Vector((random.uniform(-w,w),random.uniform(-w,w),z)); e=Matrix.Rotation(random.random()*6.28,3,'Z')@Matrix.Rotation(random.uniform(.6,1.4),3,'X'); s=random.uniform(.02,.034); bm.faces.new([bm.verts.new(q+e@Vector(v)*s) for v in ((0,-1,0),(.65,0,.1),(0,1.1,0),(-.65,0,.1))])
    kon(bm,'Liście brzozy',mat('liść brzozy','#58702E',.75,plamy=.4,plskala=20))
bm=bmesh.new(); deska(bm,Vector((X0+.17,-86.6,1.95)),(.04,1.3,.12),None,.01); kon(bm,'Wieszak',ciemne); bm=bmesh.new(); [walec(bm,(X0+.17,-87.1+i*.25,1.95),(X0+.29,-87.1+i*.25,1.98),.012,10) for i in range(5)]; kon(bm,'Kołki',jasne)
for i in (1,3): witka((X0+.29,-87.1+i*.25,1.94),i)
for i,h in enumerate(('#D8CDB8','#2E5134','#8E1F1B')): bm=bmesh.new(); deska(bm,Vector((-45.35,-83.35,1.035+i*.075)),(.46,.34,.07),None,.028); kon(bm,'Ręcznik',mat('frotte'+h,h,.97,szum=1,skala=260,sheen=.4),True)
for p,m in (((-49.75,-82.6,1.42),22),((xb-.12,-82.6,1.42),20)): lampa_naft(p,m)
lampa_naft((-48.3,-85.5,2.12),26,.34)
bm=bmesh.new(); deska(bm,Vector((-47.4,-82.105,2.2)),(1.5,.04,.34),None,.015); kon(bm,'Tabliczka',jasne); napis('PARA · CISZA · REGENERACJA',(-47.4,-82.128,2.2),(math.pi/2,0,0),.085,mat('wypalone','#1C100A',.95))
if 'srodek' in widoki: para((px-.1,py,ZF+1.5),1.7,1.1,KAM['srodek'][0],.35,3)
# otoczenie
def sz(x,y):
    if X0-.5<x<X1+.5 and Y0-1.75<y<Y1+.4: return 0
    if math.hypot(x-bx,y-by)<1.25: return 0
    if -48.6<x<-23 and -91.6<y<Y0-1.7: return .0
    d=max(0,max(X0-x,x-X1,Y0-1.7-y,y-Y1)); g=noise.noise(Vector((x*.3,y*.3,4)))*.5+.5; return min(1,.75*math.exp(-abs(d-.55)/.5)+max(0,(g-.28)*2.1)*max(0,1-d/9))
print('trawa',trawnik(30000,(-60,-36,-99,-76),sz,(.15,.32)),flush=True); S=kamienie()
for _ in range(34):
    x,y=random.uniform(-54,-41),random.uniform(-93,-80)
    if sz(x,y)>.4: o=dodaj('Kamień',random.choice(S)); s=random.uniform(.12,.45); o.location=(x,y,ziemia(x,y)+.02); o.scale=(s,s*.85,s*.65); o.rotation_euler=(0,0,x*9)
maska(lambda x,y,k:(k[0],max(k[1],min(.85,1.6*max(0,noise.noise(Vector((x*.3,y*.3,4)))*.5+.22))),k[2]) if -60<x<-36 and -99<y<-76 else None)
bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_sauna.blend',compress=True)
if 'zewn' in widoki: slonce(-128,15,3.6,(1,.74,.48)); render(BAZA+'v/sa_po_zewn.jpg',*KAM['zewn'],szer,spp,.56,.55)
if 'srodek' in widoki: render(BAZA+'v/sa_po_srodek.jpg',*KAM['srodek'],szer,spp,.58,1.5)
