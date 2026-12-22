import sys; sys.path.insert(0,'/home/claude/blend/premium')
from bibl import *
tryb,szer,spp=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); widoki=sys.argv[4].split(',')
sc=otworz(BAZA+'oboz.blend','PREMIUM · arena z bali'); C=Vector((-54,5,0)); G0=.0
print('stare',usun(lambda p:p.split('/')[1]=='OBÓZ NOWE · arena3' and 'bloto' not in p),flush=True)
kamM=[mat('głaz ciemny','#5B5954',.88,plamy=.55,plskala=6,szum=.75,skala=24,glebia=.012),mat('głaz jasny','#7D776C',.88,plamy=.5,plskala=6,szum=.7,skala=24,glebia=.012),mat('głaz z mchem','#605F52',.93,plamy=.6,plskala=6,szum=.8,skala=30,glebia=.012)]; zel=mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70); lina=mat('lina','#A98A5A',.9,szum=.8,skala=120)
bal=[drewno('bal ciemny',(.40,.29,.21)),przekroj()]; sied=drewno('siedzisko ciosane',(.62,.47,.34)); kora=bpy.data.materials['polyhaven-bark_brown_01']; prz=przekroj()
W=lambda a,r,z=0:C+Vector((math.cos(a)*r,math.sin(a)*r,z)); S0=-math.pi/2; POL=lambda r:1.45/r   # przejście od południa, 2,9 m
# 1. piasek: grabione kręgi, naturalny kolor
bm=bmesh.new(); cl=bm.loops.layers.color.new('Kolor'); nr,na=190,140; Gd=[[bm.verts.new(W(2*math.pi*j/na,5.25*i/nr,.05+.0075*math.sin(5.25*i/nr*2*math.pi/.115)*(.35+.65*max(0,min(1,.5+1.6*noise.noise(Vector((i*.05*math.cos(j/22.28),i*.05*math.sin(j/22.28),9))))))+.035*noise.noise(Vector((i*.028*math.cos(j/22.28),i*.028*math.sin(j/22.28),5))))) for j in range(na)] for i in range(1,nr+1)]; c0=bm.verts.new(C+Vector((0,0,.06)))
for j in range(na): bm.faces.new((c0,Gd[0][j],Gd[0][(j+1)%na])).smooth=True
for i in range(nr-1):
    for j in range(na): bm.faces.new((Gd[i][j],Gd[i+1][j],Gd[i+1][(j+1)%na],Gd[i][(j+1)%na])).smooth=True
kon(bm,'Piasek areny',mat('piasek areny','#8A6E49',.97,plamy=.4,plskala=2.2,szum=1,skala=130,glebia=.012))
# 2. krąg z bali i lin wokół piasku
n=20
for i in range(n):
    a=S0+POL(5.5)+(2*math.pi-2*POL(5.5))*i/n; b=S0+POL(5.5)+(2*math.pi-2*POL(5.5))*(i+1)/n; bele(W(a+.012,5.5,.16),W(b-.012,5.5,.16),.14); bele(W(a,5.5,0),W(a,5.5,.98),.085,.08); wiazanie(W(a,5.5,.80),(0,0,1),.085,4)
    bm=bmesh.new(); [rura(bm,[W(a+(b-a)*t,5.5,z-.05*math.sin(math.pi*t)) for t in np.linspace(0,1,9)],.018,7) for z in (.56,.82)]; kon(bm,'Lina kręgu',lina)
bele(W(b,5.5,0),W(b,5.5,.98),.085,.08)
# 3. trybuny: murki z kamienia polnego, ubita ziemia, ciosane siedziska w tych samych miejscach
ziem=mat('ubita ziemia','#4B3C2C',.96,plamy=.45,plskala=2.5,szum=.9,skala=45,glebia=.015)
def pas(r0,r1,z,ma,nn=96):
    bm=bmesh.new(); A=[S0+POL(r1)+(2*math.pi-2*POL(r1))*i/nn for i in range(nn+1)]; I=[bm.verts.new(W(a,r0,z+.012*noise.noise(Vector((a*6,r0,z))))) for a in A]; O_=[bm.verts.new(W(a,r1,z+.012*noise.noise(Vector((a*6,r1,z))))) for a in A]
    for i in range(nn): bm.faces.new((I[i],O_[i],O_[i+1],I[i+1])).smooth=True
    kon(bm,'Stopień trybuny',ma)
def murek(r,z0,z1,gr=.24,a0=None,a1=None):
    bm=bmesh.new(); z=z0; a0=a0 if a0 is not None else S0+POL(r); a1=a1 if a1 is not None else S0+2*math.pi-POL(r)
    while z<z1-.03:
        hh=min(random.uniform(.15,.22),z1-z); a=a0
        while a<a1-.004: d=min(random.uniform(.26,.46)/r,a1-a); m=a+d/2; ciosana(bm,W(m,r+random.uniform(-.012,.012),z+hh/2),(gr,d*r-.014,hh-.014),Matrix.Rotation(m,4,'Z'),.04,.016); a+=d
        z+=hh
    for f in bm.faces: c=f.calc_center_median(); f.material_index=int(abs(math.floor(c.x*2.1)+math.floor(c.y*2.7)+math.floor(c.z*5)))%3
    kon(bm,'Murek trybuny',kamM)
T_=((5.95,7.15,.34),(7.15,8.40,.67),(8.40,10.10,1.0)); z=0
for r0,r1,zz in T_: murek(r0+.1,z,zz-.005); pas(r0+.02,r1+.1,zz-.02,ziem); z=zz
murek(10.15,-.05,1.12,.34)
for s in (-1,1):   # boki przejścia
    z=0
    for r0,r1,zz in T_:
        bm=bmesh.new(); y=0
        while y<zz-.03:
            hh=min(random.uniform(.15,.21),zz-y); q=r0
            while q<r1+.02: d=min(random.uniform(.28,.46),r1+.06-q); ciosana(bm,C+Vector((s*1.52,-(q+d/2),y+hh/2)),(.24,d-.014,hh-.014),None,.04,.014); q+=d
            y+=hh
        for f in bm.faces: f.material_index=int(abs(math.floor(f.calc_center_median().y*2.7)+math.floor(f.calc_center_median().z*5)))%3
        kon(bm,'Murek przejścia',kamM)
for r,zz in ((6.35,.34),(7.65,.67),(8.90,1.0)):
    for k in range(12):
        a=S0+math.pi/6*k
        if k==0: continue
        w=math.pi/12*.86; p,q=W(a-w,r*1.0,zz+.32),W(a+w,r*1.0,zz+.32); d=(q-p); O=Matrix.Rotation(math.atan2(d.y,d.x),4,'Z'); bm=bmesh.new(); walec(bm,p,q,.17,18); czola(bm)
        kon(bm,'Bal siedziska',[kora,prz]); bm=bmesh.new(); deska(bm,(p+q)/2+Vector((0,0,.135)),(d.length-.02,.30,.075),O,.03); kon(bm,'Siedzisko ciosane',sied)
        for t in (.16,.84): c=p.lerp(q,t); bm=bmesh.new(); ciosana(bm,Vector((c.x,c.y,zz+.09)),(.26,.36,.2),O,.05,.02); kon(bm,'Podpora',kamM[k%3])
# 4. palisada z zaostrzonych pali za ostatnim rzędem
a=S0+POL(10.5)+.03; bmP=bmesh.new()
while a<S0+2*math.pi-POL(10.5)-.02:
    r=random.uniform(.085,.115); h=random.uniform(1.75,2.05); q=W(a,10.5+random.uniform(-.02,.02)); walec(bmP,q-Vector((0,0,.1)),q+Vector((0,0,h)),r,11,r*.95); walec(bmP,q+Vector((0,0,h)),q+Vector((0,0,h+.26)),r*.95,11,.012); a+=(2*r+.004)/10.5
kon(bmP,'Palisada',kloda('bal palisady ciemny',(.44,.36,.29)))
for z in (.55,1.45): bm=bmesh.new(); rura(bm,[W(S0+POL(10.5)+(2*math.pi-2*POL(10.5))*i/90,10.375,z) for i in range(91)],.05,8); kon(bm,'Żerdź palisady',bal[0])
# 5. brama: dwa ostrołuki z krzyżujących się bali, godło byka, chorągwie i ogień
for y,rr,h,sp in ((-10.75,.21,5.1,2.35),(-9.3,.15,4.2,2.05)):
    c=C+Vector((0,y,0)); wz=.55
    for s in (-1,1): P0=c+Vector((s*sp,0,-.1)); P1=c+Vector((-s*wz,s*.12,h)); bele(P0,P1,rr,rr*.72); ciosana(bm:=bmesh.new(),P0+Vector((0,0,.28)),(.72,.72,.6),Matrix.Rotation(random.random(),4,'Z'),.12,.05); kon(bm,'Głaz bramy',kamM[0])
    kz=h*sp/(sp+wz); wiazanie(c+Vector((0,0,kz)),(1,0,0),rr*1.5,7); wiazanie(c+Vector((0,.05,kz)),(0,0,1),rr*1.5,7)
    zb=2.95 if y<-10 else 2.75; xb=sp*(1-zb/kz)*1.0; bele(c+Vector((-xb-.65,0,zb)),c+Vector((xb+.65,0,zb)),rr*.62); [wiazanie(c+Vector((s*(xb+.02),0,zb)),(1,0,0),rr*.95,5) for s in (-1,1)]
g=C+Vector((0,-10.98,0)); glowa_byka(g+Vector((0,-.80,3.72)),(0,-1,0),1.28)
bm=bmesh.new(); deska(bm,g+Vector((0,.02,2.62)),(2.0,.07,.42),None,.03); kon(bm,'Szyld areny',drewno('szyld jasny',(1.0,.74,.5))); napis('BRAXHORN',g+Vector((0,-.022,2.61)),(math.pi/2,0,0),.27,mat('wypalone','#1C100A',.95)); bm=bmesh.new(); [rura(bm,[g+Vector((x,.05,2.95)),g+Vector((x,.02,2.82))],.012,6) for x in (-.8,.8)]; kon(bm,'Zawiesia',zel)
for s in (-1,1):
    q=C+Vector((s*3.05,-10.95,0)); cegly_kamienne((q.x,q.y,0),.36,.36,1.0,kamM); bm=bmesh.new(); ciosana(bm,Vector((q.x,q.y,1.06)),(.95,.95,.13),None,.04,.01); kon(bm,'Czapa',kamM[1]); misa((q.x,q.y,1.12),1.15,190)
for k in range(1,12):
    if k in (2,4,6,8,10): a=S0+math.pi/6*k; q=W(a,10.66,2.12); choragiew(q,a+math.pi/2,.62,1.35)
for k in (1.5,4.5,7.5,10.5): a=S0+math.pi/6*k; q=W(a,5.95+.10,0); cegly_kamienne((q.x,q.y,0),.27,.27,.62,kamM,.18,.28); misa((q.x,q.y,.62),.9,95)
# 6. światło na wieczorne walki: cztery maszty jak przy oktagonie
for k in (1.5,4.5,7.5,10.5): a=S0+math.pi/6*k; maszt(W(a,11.6),C,6.6,2600,.4,2,1.0,74)
# 7. dojście z głazów i zieleń
bm=bmesh.new()
y=-14.4
while y<-5.95:
    d=random.uniform(.40,.58); x=-1.28+random.uniform(-.12,.05)
    while x<1.22: w=random.uniform(.42,.78); q=C+Vector((x+w/2,y+d/2,0)); ciosana(bm,q+Vector((0,0,.015+random.uniform(-.008,.008))),(w-.05,d-.05,.08),Matrix.Rotation(random.uniform(-.05,.05),4,'Z'),.055,.02); x+=w
    y+=d
for f in bm.faces: f.material_index=int(abs(math.floor(f.calc_center_median().x*3)))%3
kon(bm,'Dojście z płaskich kamieni',kamM)
for o in bpy.data.objects:
    if 'arena3' in o.get('unity_sciezka','') and 'bloto' in o['unity_sciezka']: bpy.data.objects.remove(o); break
def sz(x,y):
    d=math.hypot(x-C.x,y-C.y)
    if d<10.75 or (abs(x-C.x)<1.5 and y<C.y and y>C.y-15): return 0
    if math.hypot(x+67,y+7)<4.5: return 0
    g=noise.noise(Vector((x*.28,y*.28,21)))*.5+.5; return min(1,.8*math.exp(-abs(d-11.1)/.6)+max(0,(g-.26)*2.2)*max(0,1-(d-11)/10))
print('trawa',trawnik(60000,(-76,-32,-16,27),sz,(.16,.34)),flush=True); S=kamienie()
for _ in range(70):
    a=random.uniform(0,6.28); d=random.uniform(10.9,13.5); q=W(a,d)
    if sz(q.x,q.y)>.2: o=dodaj('Kamień',random.choice(S)); s=random.uniform(.15,.55); o.location=(q.x,q.y,ziemia(q.x,q.y)+.02); o.scale=(s,s*.85,s*.65); o.rotation_euler=(0,0,a*5)
maska(lambda x,y,k:(k[0],max(k[1],min(.85,1.6*max(0,noise.noise(Vector((x*.28,y*.28,21)))*.5+.24))),k[2]) if math.hypot(x+54,y-5)<22 else None)
bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_arena_lesna.blend',compress=True)
KAM={'zewn':((-51.0,-14.6,1.8),(-54.6,-5.0,2.0),62),'srodek':((-53.5,-3.3,2.1),(-54.3,7,.7),68)}
for w in widoki:
    pora=sys.argv[5] if len(sys.argv)>5 else 'dzien'
    if pora=='noc': e=noc(.9); widoki_n='_noc'
    else: slonce(-125,16,3.4,(1,.76,.50)); e=-.25; widoki_n=''
    render(BAZA+f'v/al_po_{w}{widoki_n}.jpg',*KAM[w],szer,spp,.56,e)
