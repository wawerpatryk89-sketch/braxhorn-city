# PARK WIEŻOWCÓW: chodniki, krawężniki, fontanna, lampy, ławki, kosze i miejsca drzew. Układ: metry planu od środka kwartału (x na wschód, z na północ). Wynik: park.json dla BraxParkWiez.cs
import math, json, random, numpy as np, shapely
from shapely.geometry import Polygon, LineString, Point, box, MultiPolygon
from shapely.ops import unary_union
from shapely import affinity
R=random.Random(29)
W={}      # nazwa: x z szer głęb
rozm={'Wieza_ATLANTA_212m':(60.44,96.85),'Wieza_LONDON_skrecona_166m':(44.17,44.07),'Wieza_bezowa_piramida_108m':(31.93,30.86),'Wieza_bezowa_szeroka_105m':(41.78,31.94),'Wieza_z_ladowiskiem_118m':(39.6,31.93),'Wieza_jasna_smukla_93m':(31.93,31.93),'Wieza_biala_smukla_105m':(31.93,31.93),'Wieza_biala_105m':(45.66,36.32),'Wieza_bezowa_piramida_111m':(31.93,31.93),'Wieza_szklana_96m':(25.89,20.87),'Wieza_szklana_125m':(28.98,20.87),'Wieza_szklana_111m':(25.51,20.87),'Wieza_szklana_183m':(25.89,23.72),'Wieza_szklana_212m':(25.51,23.72),'Wieza_szklana_154m':(25.51,23.72),'Muzeum_BRAXHORN':(42.95,32.15)}
for l in open('pilot/wieze_plan.txt',encoding='utf-8').read().split('\n')[2:]:
    if l.strip(): n,x,z,o=l.split(); W[n]=(float(x),float(z),*rozm[n])
X0,X1,Z0,Z1=-150,150,-128,129
teren=box(X0,Z0,X1,Z1); bud={n:box(x-w/2,z-d/2,x+w/2,z+d/2) for n,(x,z,w,d) in W.items()}; B=unary_union(list(bud.values()))
metro=box(-5.6,-130,3.6,-104)      # wyjście z metra M4 stoi już w kwartale
PAL=[]; import re
for l in open('pilot/obiekty_nw.txt',encoding='utf-8-sig'):
    m=re.search(r'(V\d+) Palma .*LOD0 \| środek ([-\d.]+) [-\d.]+ ([-\d.]+)',l)
    if m: x,z=(float(m[2])-302.9)/1.2944,(float(m[3])-1025.2)/1.2944; (PAL.append((x,z)) if X0-3<x<X1+3 and Z0-3<z<Z1+3 else None)
def luk(p,s): return LineString(p).buffer(s/2,join_style='round',cap_style='flat',quad_segs=12)
def gladka(p,n=14):      # krzywa Catmulla-Roma przez punkty
    p=[p[0]]+list(p)+[p[-1]]; o=[]
    for i in range(1,len(p)-2):
        for k in range(n):
            t=k/n; a,b,c,d=[np.array(q,float) for q in p[i-1:i+3]]; o.append(tuple(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)))
    return o+[tuple(p[-2])]
osie=[]      # (linia, szerokość)
for x in (-96,96): osie.append(([(x,Z0-1.2),(x,Z1+1.2)],5.0))
for x in (-35.6,35.6): osie.append(([(x,Z0-1.2),(x,Z1+1.2)],6.0))
osie.append(([(X0-1.2,-1.1),(X1+1.2,-1.1)],5.6))
for s in (-1,1): osie.append(([(s*(X1+1.2),-64.5),(s*24,-64.5)],5.0)); osie.append(([(s*(X1+1.2),72),(s*33,72)],5.0))
# ogrody w dwóch wolnych rogach: kręta ścieżka
for s in (-1,1): osie.append((gladka([(s*96,-122),(s*110,-116),(s*124,-108),(s*136,-96),(s*132,-82),(s*118,-78),(s*108,-86),(s*106,-98),(s*114,-108)]),2.6)); osie.append((gladka([(s*(X1+1.2),-104),(s*143,-101),(s*136,-96)]),2.6)); osie.append((gladka([(s*118,-78),(s*116,-71),(s*114,-64.5)]),2.6))
sciezki=unary_union([luk(p,w) for p,w in osie])
plac=Point(0,-26).buffer(25.5,quad_segs=40); przed=box(-27,-129.2,27,-88).buffer(-5,join_style='round').buffer(5,quad_segs=14); przed=unary_union([przed,box(-27,-129.2,27,-120)])
opaski=unary_union([b.buffer(3.6,quad_segs=10) for b in bud.values()])
# dojścia od alejek do prawdziwych drzwi (przekroje parterów z modeli, 29.12): wieża, przesunięcie drzwi od środka, strona, szerokość, dokąd
WEJ=[('Wieza_bezowa_szeroka_105m',7.6,1,3.4,-63),('Wieza_biala_105m',-11.5,1,3.4,-3),('Wieza_biala_105m',13.5,1,3.4,-3),('Wieza_z_ladowiskiem_118m',-2.2,-1,4.4,-63),('Wieza_z_ladowiskiem_118m',-10.6,-1,3.0,-63),('Wieza_szklana_183m',0,-1,4.4,74),('Wieza_szklana_212m',0,-1,4.4,74),('Wieza_szklana_154m',0,-1,4.4,1),('Wieza_szklana_125m',0,-1,4.4,74),('Wieza_szklana_111m',0,-1,4.4,74),('Wieza_szklana_96m',0,-1,4.4,-63),('Wieza_bezowa_piramida_108m',0,-1,4.4,-129.2),('Wieza_bezowa_piramida_108m',5.2,-1,3.0,-129.2),('Wieza_jasna_smukla_93m',0,-1,4.0,1),('Wieza_biala_smukla_105m',0,-1,4.0,1),('Wieza_bezowa_piramida_111m',0,1,4.0,-3)]
wejscia=[box(W[n][0]+dx-sz/2,min(W[n][1],do),W[n][0]+dx+sz/2,max(W[n][1],do)) for n,dx,st,sz,do in WEJ]
dojscia=unary_union([box(-15,-60,15,-40),box(-24,-6,24,8),box(-22,-92,22,-86)]+wejscia)
calosc=unary_union([sciezki,plac,przed,opaski,dojscia])
# zaokrąglone wewnętrzne rogi, żaden trawnik nie kończy się szpicem
calosc=calosc.buffer(3.2,quad_segs=10).buffer(-6.0,quad_segs=10).buffer(2.8,quad_segs=10) if False else calosc.buffer(2.6,quad_segs=10).buffer(-2.6,quad_segs=10)
doly=[box(x-1.0,z-1.0,x+1.0,z+1.0) for x,z in PAL if metro.distance(Point(x,z))>1.2 and calosc.buffer(.9).contains(Point(x,z))]; calosc=calosc.difference(unary_union(doly)) if doly else calosc
calosc=calosc.intersection(box(X0-1.2,Z0-1.2,X1+1.2,Z1+1.2)); trawniki=teren.difference(calosc); male=[g for g in getattr(trawniki,'geoms',[trawniki]) if g.area<14 and not any(d.buffer(.3).contains(g) for d in doly)]; calosc=unary_union([calosc]+[g.buffer(.02) for g in male]).buffer(0)
pod=calosc.union(B.buffer(-.2)).difference(metro)      # posadzka idzie też pod wieżami: ich podłogi leżą 6–10 cm wyżej, więc nic nie prześwituje, a wieże o okrągłym dole nie stoją w dziurze
FX,FZ=0,-26; kolo=lambda r: Point(FX,FZ).buffer(r,quad_segs=48); RW=5.98      # brzeg wody
pier=lambda a,b: kolo(b).difference(kolo(a)); jasne=unary_union([pier(RW,7.6),pier(10.7,12.1),pier(16.2,17.7),pier(23.6,25.5)]+[LineString([(FX,FZ),(FX+30*math.cos(k*math.pi/6),FZ+30*math.sin(k*math.pi/6))]).buffer(.72,cap_style='flat') for k in range(12)]).intersection(plac).difference(kolo(RW)); pas=jasne; plac_c=plac.difference(kolo(RW)).difference(jasne); reszta=pod.difference(plac)
S=[]      # siatki
def tri(g):
    o=[]
    for q in getattr(g,'geoms',[g]):
        if q.geom_type!='Polygon' or q.area<1e-4: continue
        for t in shapely.constrained_delaunay_triangles(q).geoms: o.append(list(t.exterior.coords)[:3])
    return o
def plasko(naz,mat,g,y,skala):
    v=[];t=[];ix={}
    for a in tri(g):
        p=[(round(x,4),round(z,4)) for x,z in a]; ar=(p[1][0]-p[0][0])*(p[2][1]-p[0][1])-(p[2][0]-p[0][0])*(p[1][1]-p[0][1])
        if abs(ar)<1e-7: continue
        if ar>0: p=[p[0],p[2],p[1]]      # Unity: z góry zgodnie z zegarem
        for q in p:
            if q not in ix: ix[q]=len(v); v.append(q)
            t.append(ix[q])
    S.append(dict(nazwa=naz,mat=mat,v=[c for x,z in v for c in (x,y,z)],n=[0,1,0]*len(v),uv=[c for x,z in v for c in (round(x/skala,5),round(z/skala,5))],t=t))
Y=.035
plasko('chodnik','chodnik',reszta,Y,2.4); plasko('plac ciemny','plac_ciemny',plac_c,Y,1.5); plasko('plac jasny','trawertyn',pas,Y,2.4)
# krawężnik: pas 14 cm dookoła trawników, 5 cm nad chodnikiem, z ukośnym brzegiem
def krawez(naz,g,sz=.14,gora=Y+.05,dol=-.02):
    v=[];n=[];uv=[];t=[]
    def pasek(a,b,ya,yb,nr):      # czworokąty między dwiema łamanymi o tej samej liczbie punktów
        o=len(v); d=0
        for i,(p,q) in enumerate(zip(a,b)):
            if i: d+=math.dist(a[i-1],p)
            v.extend([(p[0],ya,p[1]),(q[0],yb,q[1])]); n.extend([nr[i]]*2); uv.extend([(d/1.0,ya*2),(d/1.0,ya*2+math.dist(p,q)+abs(ya-yb))])
        for i in range(len(a)-1): k=o+i*2; t.extend([k,k+1,k+2,k+2,k+1,k+3])
    for q in getattr(g,'geoms',[g]):
        for ring in [q.exterior]+list(q.interiors):
            c=np.array(ring.coords)[:-1]; keep=[i for i in range(len(c)) if math.dist(c[i],c[i-1])>.02]; c=c[keep]
            if len(c)<4: continue
            ccw=sum((c[i][0]*c[(i+1)%len(c)][1]-c[(i+1)%len(c)][0]*c[i][1]) for i in range(len(c)))>0; m=len(c); nn=[]
            for i in range(m):
                e1=c[i]-c[i-1]; e2=c[(i+1)%m]-c[i]; e1/=np.hypot(*e1); e2/=np.hypot(*e2); a=np.array([e1[1],-e1[0]]); b=np.array([e2[1],-e2[0]]); w=a+b; l=np.hypot(*w); w=w/l if l>1e-6 else a; f=1/max(.45,float(np.dot(w,a))); nn.append((w*f if ccw else -w*f, w if ccw else -w))
            # nn wskazuje na zewnątrz wielokąta (dla dziury trzeba odwrócić, bo obiegana jest zgodnie z zegarem)
            zew=1 if ring is q.exterior else -1; zam=list(range(m))+[0]; P=[tuple(c[i]) for i in zam]; O=[tuple(c[i]-zew*nn[i][0]*sz) for i in zam]; F=[tuple(c[i]-zew*nn[i][0]*.02) for i in zam]; w3=[(zew*nn[i][1][0],0,zew*nn[i][1][1]) for i in zam]; up=[(0,1,0)]*len(zam); wew=[(-a,0,-b) for a,_,b in w3]
            odw=(ccw if zew==1 else not ccw)
            for a,b,ya,yb,no in ((P,F,dol,gora-.015,w3),(F,O,gora,gora,up),(O,O,gora,-.02,wew)):
                if odw: pasek(a,b,ya,yb,no)
                else: pasek(a[::-1],b[::-1],ya,yb,no[::-1])
    # kierunek ścian poprawiony na normalnych
    for i in range(0,len(t),3):
        a,b,c=[np.array(v[k]) for k in t[i:i+3]]; k=np.cross(b-a,c-a)
        if np.dot(k,np.array(n[t[i]],float))<0: t[i+1],t[i+2]=t[i+2],t[i+1]
    S.append(dict(nazwa=naz,mat='kraweznik',v=[round(c,4) for p in v for c in p],n=[round(float(c),3) for p in n for c in p],uv=[round(c,4) for p in uv for c in p],t=t))
tr2=teren.difference(calosc); tr2=[g for g in getattr(tr2,'geoms',[tr2]) if g.geom_type=='Polygon' and (g.area>14 or any(d.buffer(.3).contains(g) for d in doly))]; wn=MultiPolygon([g for g in tr2]); krawez('krawężniki',wn)
# ---------- rzeczy do postawienia: wzory
WZ={}
def nowy(): return dict(v=[],n=[],uv=[],m={})
def dodaj(w,mat,v,n,uv,t):
    o=len(w['v']); w['v']+=v; w['n']+=n; w['uv']+=uv; w['m'].setdefault(mat,[]); l=w['m'][mat]
    for i in range(0,len(t),3):
        a,b,c=[np.array(v[k]) for k in t[i:i+3]]; k=np.cross(b-a,c-a)
        if np.dot(k,k)<1e-14: continue
        s=np.array(n[t[i]],float)+np.array(n[t[i+1]],float)+np.array(n[t[i+2]],float); q=list(t[i:i+3]); q=q if np.dot(k,s)>=0 else [q[0],q[2],q[1]]; l+= [o+x for x in q]
def tocz(w,mat,prof,seg=28,cx=0,cz=0,skala=1.):      # bryła obrotowa: profil (promień, wysokość) od dołu na zewnątrz do góry
    v=[];n=[];uv=[];t=[]; m=len(prof); L=[0]
    for i in range(1,m): L.append(L[-1]+math.dist(prof[i-1],prof[i]))
    for i in range(m-1):      # każdy odcinek ma własne normalne, chyba że załamanie jest łagodne
        for j,(r,y) in enumerate((prof[i],prof[i+1])):
            def nor(k):
                k=min(max(k,0),m-2); a,b=prof[k],prof[k+1]; d=math.hypot(b[0]-a[0],b[1]-a[1]) or 1; return np.array([(b[1]-a[1])/d,-(b[0]-a[0])/d])
            q=nor(i); s=nor(i-1 if j==0 else i+1); q2=(q+s)/2 if np.dot(q,s)>.72 else q; q2=q2/(np.hypot(*q2) or 1)
            for k in range(seg+1): f=2*math.pi*k/seg; v.append((cx+r*math.cos(f),y,cz+r*math.sin(f))); n.append((q2[0]*math.cos(f),q2[1],q2[0]*math.sin(f))); uv.append((k/seg*max(1,round(2*math.pi*max(p[0] for p in prof)/skala)),L[i+j]/skala))
        o=i*2*(seg+1)
        for k in range(seg): a=o+k; b=a+seg+1; t+=[a,b,a+1,a+1,b,b+1]
    dodaj(w,mat,v,n,uv,t)
def rura(w,mat,pkt,r,seg=12):
    v=[];n=[];uv=[];t=[]; p=[np.array(q,float) for q in pkt]; L=0
    for i,c in enumerate(p):
        d=(p[min(i+1,len(p)-1)]-p[max(i-1,0)]); d/=np.linalg.norm(d); a=np.cross(d,[0,0,1.]) if abs(d[2])<.9 else np.cross(d,[1.,0,0]); a/=np.linalg.norm(a); b=np.cross(d,a); rr=r[i] if isinstance(r,(list,tuple)) else r
        if i: L+=float(np.linalg.norm(c-p[i-1]))
        for k in range(seg+1): f=2*math.pi*k/seg; e=a*math.cos(f)+b*math.sin(f); v.append(tuple(c+e*rr)); n.append(tuple(e)); uv.append((k/seg,L))
    for i in range(len(p)-1):
        for k in range(seg): a=i*(seg+1)+k; b=a+seg+1; t+=[a,b,a+1,a+1,b,b+1]
    dodaj(w,mat,v,n,uv,t)
def deska(w,mat,c,rozm,kat=0,faza=.006):      # listwa wzdłuż x z zaokrąglonymi krawędziami; kat = pochylenie wokół x
    lx,h,d=rozm; f=min(faza,h*.45,d*.45); q=[]
    for sx,sy,a0 in ((1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)):
        for k in range(4): a=math.radians(a0+k*30); q.append((sx*(d/2-f)+f*math.cos(a),sy*(h/2-f)+f*math.sin(a),math.cos(a),math.sin(a)))
    ck,sk=math.cos(kat),math.sin(kat); T=lambda z,y:(z*ck-y*sk,z*sk+y*ck); v=[];n=[];uv=[];t=[]; m=len(q)
    for s in (-1,1):
        for i,(z,y,nz,ny) in enumerate(q+[q[0]]): zz,yy=T(z,y); a,b=T(nz,ny); v.append((c[0]+s*lx/2,c[1]+yy,c[2]+zz)); n.append((0,b,a)); uv.append((s*lx/2,i/m*.3))
    for i in range(m): a=i; b=i+m+1; t+=[a,b,a+1,a+1,b,b+1]
    for s in (-1,1):
        o=len(v); zz,yy=T(0,0); v.append((c[0]+s*lx/2,c[1]+yy,c[2]+zz)); n.append((s,0,0)); uv.append((0,0))
        for z,y,_,_ in q: zz,yy=T(z,y); v.append((c[0]+s*lx/2,c[1]+yy,c[2]+zz)); n.append((s,0,0)); uv.append((z,y))
        for i in range(m): t+=[o,o+1+i,o+1+(i+1)%m]
    dodaj(w,mat,v,n,uv,t)
# lampa parkowa 4,6 m: zwężany słup, łagodnie wygięte ramię, okrągła oprawa z mlecznym spodem
l=nowy(); tocz(l,'stal',[(0,0),(.13,0),(.13,.03),(.105,.05),(.075,.42),(.066,.46),(.058,.50)],28); rura(l,'stal',[(0,.48,0),(0,1.6,0),(0,3.0,0),(0,3.9,0),(.02,4.18,0),(.09,4.40,0),(.22,4.54,0),(.40,4.60,0),(.56,4.60,0)],[.058,.052,.045,.040,.038,.036,.034,.032,.030],16)
def przes(prof): return prof
tocz(l,'stal',[(.0,4.655),(.06,4.655),(.17,4.635),(.235,4.60),(.245,4.575),(.235,4.555),(.215,4.55)][::-1],32,.62,0); tocz(l,'klosz',[(.0,4.553),(.215,4.553)],32,.62,0); WZ['lampa']=l
# słupek oświetleniowy niski przy placu i ogrodach
s=nowy(); tocz(s,'stal',[(.075,0),(.075,.02),(.062,.03),(.062,.60)],24); tocz(s,'klosz',[(.056,.60),(.056,.76)],24); tocz(s,'stal',[(.068,.76),(.068,.79),(.05,.81),(0,.815)],24); WZ['slupek']=s
# ławka 1,9 m: siedzisko i oparcie z listew ułożonych w łuk, nogi z płaskownika
b=nowy()
for k,(z,y,a) in enumerate(((.20,.425,.02),(.135,.432,-.02),(.07,.434,-.03),(.005,.430,-.05),(-.06,.420,-.10),(-.125,.407,-.18))): deska(b,'drewno',(0,y,z),(1.9,.030,.055),a)
for z,y,a in ((-.215,.50,-1.28),(-.238,.575,-1.30),(-.258,.65,-1.33),(-.274,.725,-1.36),(-.288,.80,-1.40)): deska(b,'drewno',(0,y,z),(1.9,.028,.055),a)
for x in (-.78,.78):
    rura(b,'stal',[(x,0,.215),(x,.20,.225),(x,.36,.215),(x,.408,.16),(x,.412,.05),(x,.400,-.08),(x,.386,-.16)],.019,10); rura(b,'stal',[(x,0,-.26),(x,.18,-.225),(x,.36,-.195),(x,.46,-.222),(x,.62,-.268),(x,.80,-.304),(x,.835,-.306)],.019,10); rura(b,'stal',[(x,.40,.19),(x,.52,.205),(x,.615,.19),(x,.645,.13),(x,.645,0),(x,.635,-.12),(x,.625,-.255)],.016,10)
WZ['lawka']=b
k=nowy(); tocz(k,'stal',[(0,0),(.16,0),(.175,.02),(.19,.70),(.20,.74),(.215,.76),(.215,.80),(.20,.82),(.15,.82),(.145,.80),(.14,.40),(0,.40)],28); WZ['kosz']=k
# FONTANNA: Revson Fountain, Lincoln Center (przebudowa 2009). Pierścień z czarnego granitu o średnicy 11,6 m (38 stóp), 46 cm nad ziemią, od góry płaski, od spodu ścięty do cienkiego brzegu, na sześciu smukłych podporach; woda równo z posadzką. Średnica i liczba dysz z opisów, proporcje ze zdjęć.
f=nowy(); tocz(f,'granit_czarny',[(5.10,.265),(5.62,.355),(5.79,.395),(5.80,.405),(5.80,.448),(5.79,.458),(4.36,.458),(4.35,.448),(4.35,.33),(4.36,.32),(4.62,.265),(5.10,.265)],128,skala=1.2)
for i in range(6):
    a=(i+.5)*math.pi/3; c,q=math.cos(a),math.sin(a)
    for w0 in (0,): # smukła blacha zwężona ku dołowi, ustawiona wzdłuż promienia
        v=[];n=[];t=[]; P=[(4.86,.27),(5.24,.27),(5.12,.03),(4.98,.03)]; g2=.022
        for s0 in (-1,1):
            o=len(v)
            for r,y in P: v.append((r*c-s0*g2*q,y,r*q+s0*g2*c)); n.append((-s0*q,0,s0*c))
            t+=[o,o+1,o+2,o,o+2,o+3]
        for j in range(4):
            (r1,y1),(r2,y2)=P[j],P[(j+1)%4]; e=np.array([y2-y1,-(r2-r1)]); e/=np.hypot(*e); e=e if np.dot(e,[(r1+r2)/2-5.05,(y1+y2)/2-.15])>0 else -e; o=len(v)
            for r,y,s0 in ((r1,y1,-1),(r2,y2,-1),(r2,y2,1),(r1,y1,1)): v.append((r*c-s0*g2*q,y,r*q+s0*g2*c)); n.append((e[0]*c,e[1],e[0]*q))
            t+=[o,o+1,o+2,o,o+2,o+3]
        dodaj(f,'stal_jasna',v,n,[(p[0],p[1]) for p in v],t)
tocz(f,'stal_jasna',[(5.99,.02),(5.99,.038),(5.93,.038),(5.93,.02)],128)      # cienka listwa przy brzegu wody
WZ['fontanna']=f
# ---------- rozstawienie
Mn=[]      # wzór, x, z, obrót w stopniach (oś z wzoru patrzy w kierunku yaw)
zajete=[]
def wolne(x,z,r,co=None):
    p=Point(x,z)
    if any(math.hypot(x-a,z-b)<r+1.1 for a,b in PAL): return False
    if any(q.distance(p)<r+.2 for q in wejscia) or B.distance(p)<r+.6 or metro.distance(p)<r+1.2: return False
    return all(math.hypot(x-a,z-b)>r+c for a,b,c in zajete)
def staw(co,x,z,yaw,r): Mn.append((co,round(x,3),round(z,3),round(yaw%360,1))); zajete.append((x,z,r))
staw('fontanna',0,-26,0,6.2)
def wzdluz(p,krok,start):
    L=LineString(p); d=start
    while d<L.length-1:
        a=L.interpolate(d); b=L.interpolate(min(d+.2,L.length)); t=np.array([b.x-a.x,b.y-a.y]); t/=np.hypot(*t); yield a.x,a.y,t; d+=krok
trawa=wn
for p,w in osie:
    s=1
    if w<3:
        for x,z,t in wzdluz(p,9,4):
            nx,nz=t[1]*s,-t[0]*s; q=(x+nx*(w/2+.35),z+nz*(w/2+.35)); s=-s
            if trawa.contains(Point(q)) and wolne(*q,.2): staw('slupek',*q,0,.3)
        continue
    for x,z,t in wzdluz(p,19,9):
        nx,nz=t[1]*s,-t[0]*s; q=(x+nx*(w/2+.55),z+nz*(w/2+.55)); s=-s
        if trawa.contains(Point(q)) and wolne(*q,.3): staw('lampa',*q,math.degrees(math.atan2(-nx,-nz))-90,.5)
for i in range(16):      # plac: lampy na obwodzie, ławki twarzą do fontanny
    a=(i+.5)*2*math.pi/16; x,z=24.2*math.cos(a),-26+24.2*math.sin(a)
    if i%2==0 and wolne(x,z,.3): staw('lampa',x,z,math.degrees(math.atan2(-math.cos(a),-math.sin(a)))-90,.5)
for i in range(12):
    a=(i+.5)*2*math.pi/12; x,z=20.6*math.cos(a),-26+20.6*math.sin(a)
    staw('lawka',x,z,math.degrees(math.atan2(-math.cos(a),-math.sin(a))),1.2)
for i in (0,1,2,3): a=i*math.pi/2+math.pi/24*1.0; staw('kosz',20.8*math.cos(a+.23),-26+20.8*math.sin(a+.23),0,.4)
for p,w in osie:
    s=-1
    for x,z,t in wzdluz(p,19 if w>3 else 13,18.5 if w>3 else 8):
        nx,nz=t[1]*s,-t[0]*s; q=(x+nx*(w/2-.55),z+nz*(w/2-.55)) if w>3 else (x+nx*(w/2+.45),z+nz*(w/2+.45)); s=-s
        if wolne(*q,1.0) and min(plac.distance(Point(q)),przed.distance(Point(q)))>2 and all(LineString(r).distance(Point(q))>rw/2+1.2 for r,rw in osie if r is not p): staw('lawka',*q,math.degrees(math.atan2(-nx,-nz)),1.1); staw('kosz',q[0]+t[0]*1.5,q[1]+t[1]*1.5,0,.3) if len(Mn)%3==0 else None
# drzewa: szpalery wzdłuż alejek i grupy w głębi trawników; 4 m od ściany, 1,3 m od krawężnika
dr=[]
def drz(x,z,r,kto,sk):
    p=Point(x,z)
    if not trawa.contains(p) or trawa.boundary.distance(p)<(1.2 if kto<4 else .7) or B.distance(p)<(4.2 if kto<4 else 1.0) or metro.distance(p)<4 or any(math.hypot(x-a,z-b)<(5.5 if kto<4 else 1.2) for a,b in PAL) or any(math.hypot(x-a,z-b)<r for a,b,k,_,_ in dr if (k<4)==(kto<4)) or any(math.hypot(x-a,z-b)<c+(1.0 if kto<4 else .5) for a,b,c in zajete): return
    dr.append((x,z,kto,R.random()*6.283,sk))
for p,w in osie:
    if w<3: continue
    for bok in (-1,1):
        for x,z,t in wzdluz(p,8.5,4.5): drz(x+t[1]*bok*(w/2+2.3),z-t[0]*bok*(w/2+2.3),6.6,(0,1)[int(abs(p[0][0])>90)] if R.random()<.85 else 2,R.uniform(.72,.98))
bx=trawa.bounds
for _ in range(9000): x,z=R.uniform(bx[0],bx[2]),R.uniform(bx[1],bx[3]); drz(x,z,R.uniform(6.4,9.5),R.choice((0,1,2,2,3)),R.uniform(.7,1.05))
for _ in range(5200):
    x,z=R.uniform(bx[0],bx[2]),R.uniform(bx[1],bx[3])
    if B.distance(Point(x,z))<9 or R.random()<.10: drz(x,z,1.5,R.choice((4,5)),R.uniform(.55,1.05))
# maska trawy miasta: kratki 25 cm (metry gry), w których ma nie rosnąć: posadzki, wieże, woda, metro i 15 cm zapasu za krawężnikiem
import base64
KM=.2; MX=int((X1-X0+3)/KM); MZ=int((Z1-Z0+3)/KM); zak=unary_union([pod,B,kolo(6.2)]+[calosc]).buffer(.16,quad_segs=4).buffer(0); shapely.prepare(zak); gx,gz=np.meshgrid(X0-1.5+(np.arange(MX)+.5)*KM,Z0-1.5+(np.arange(MZ)+.5)*KM); mk=shapely.contains_xy(zak,gx.ravel(),gz.ravel()).reshape(MZ,MX)
bity=np.packbits(mk.ravel(),bitorder='little').tobytes(); print('maska trawy',MX,'x',MZ,'zajęte %.0f%%'%(100*mk.mean()))
json.dump(dict(maska=base64.b64encode(bity).decode(),maskaX=MX,maskaZ=MZ,maskaOd=[X0-1.5,Z0-1.5],maskaKrok=KM,siatki=S,wzory=[dict(nazwa=n,v=[round(float(c),4) for p in w['v'] for c in p],n=[round(float(c),3) for p in w['n'] for c in p],uv=[round(float(c),4) for p in w['uv'] for c in p],maty=list(w['m']),t=[dict(l=w['m'][m]) for m in w['m']]) for n,w in WZ.items()],mebleNazwa=[m[0] for m in Mn],meble=[c for m in Mn for c in m[1:]],drzewa=[round(c,3) for d in dr for c in d]),open('park.json','w'),separators=(',',':'))
import collections,os
print('palmy',len(PAL),'w chodniku',len(doly)); print('siatki',[(s['nazwa'],len(s['t'])//3) for s in S]); print('wzory',{n:sum(len(q) for q in w['m'].values())//3 for n,w in WZ.items()}); print('meble',collections.Counter(m[0] for m in Mn)); print('drzewa',collections.Counter(d[2] for d in dr)); print('chodnik m2',round(pod.area),'trawa m2',round(trawa.area),'plik kB',os.path.getsize('park.json')//1024)
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
fig,ax=plt.subplots(figsize=(13,11.4)); ax.set_facecolor('#3f6b3a')
def rys(g,c,**k):
    for q in getattr(g,'geoms',[g]):
        if q.geom_type!='Polygon': continue
        from matplotlib.path import Path; from matplotlib.patches import PathPatch
        vs=[];cd=[]
        for r in [q.exterior]+list(q.interiors): c0=list(r.coords); vs+=c0; cd+=[Path.MOVETO]+[Path.LINETO]*(len(c0)-2)+[Path.CLOSEPOLY]
        ax.add_patch(PathPatch(Path(vs,cd),fc=c,ec='#555',lw=.4,**k))
rys(pod,'#b9b4a8'); rys(plac_c,'#4a4a4c'); rys(pas,'#d8c9a8'); rys(B,'#5c6b7a'); rys(metro,'#c33')
for x,z,k,_,s in dr: ax.add_patch(plt.Circle((x,z),(2.6 if k<4 else .55)*s,color='#1f4a22' if k<4 else '#79a04e',alpha=.85))
for x,z in PAL: ax.plot(x,z,'x',color='#fff')
for n,x,z,y in Mn: ax.plot(x,z,{'lampa':'o','slupek':'.','lawka':'s','kosz':'^','fontanna':'*'}[n],color={'lampa':'#ffe27a','slupek':'#ffe27a','lawka':'#6b3d1a','kosz':'#111','fontanna':'#3ad'}[n],ms={'fontanna':22}.get(n,4))
for n,(x,z,w,d) in W.items(): ax.text(x,z,n.replace('Wieza_','').replace('_',' '),ha='center',va='center',color='w',fontsize=7)
ax.set_xlim(-156,156); ax.set_ylim(-134,135); ax.set_aspect('equal'); plt.tight_layout(); plt.savefig('park.png',dpi=95)
