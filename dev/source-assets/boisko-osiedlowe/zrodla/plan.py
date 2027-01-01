import json,math,numpy as np,matplotlib; matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.patches import Polygon as MP,Circle,Arc,Wedge,Rectangle,PathPatch
from matplotlib.path import Path
from matplotlib.backends.backend_pdf import PdfPages
from matplotlib import font_manager as fm
from shapely.geometry import box as sbox
import shapely, spec as S
from glbread import load_all
for w in('Regular','Bold','Medium','SemiBold'): fm.fontManager.addfont(f'/usr/share/fonts/opentype/inter/Inter-{w}.otf')
plt.rcParams.update({'font.family':'Inter','pdf.fonttype':42})
INK='#1b2326';DIM='#8a2b1d';CUTC='#c2187a';N_,G=load_all('/home/claude/boisko2/out/glb'); by={n['name']:n for n in N_}; VR=json.load(open('out/verify.json'))
def gp(ax,g,fc,ec='none',lw=.5,z=1,al=1,hatch=None):
    for p in getattr(g,'geoms',[g]):
        if p.geom_type!='Polygon' or p.area<1e-6: continue
        vs=[];cs=[]
        for r in [p.exterior]+list(p.interiors):
            q=list(r.coords); vs+=q; cs+=[Path.MOVETO]+[Path.LINETO]*(len(q)-2)+[Path.CLOSEPOLY]
        ax.add_patch(PathPatch(Path(vs,cs),fc=fc,ec=ec,lw=lw,zorder=z,alpha=al,hatch=hatch))
def foot(n): 
    v=np.vstack([p['v'] for p in by[n]['prims']]); return shapely.convex_hull(shapely.multipoints(v[:,[0,2]]))
def dim(ax,a,b,off,txt,fs=7.5,side=1,c=DIM,ext=True,tb=1):
    a=np.array(a,float);b=np.array(b,float);d=(b-a)/np.linalg.norm(b-a);n=np.array([-d[1],d[0]])*side;p,q=a+n*off,b+n*off; T=.32*tb
    if ext:
        for u,v in((a,p),(b,q)): ax.plot([u[0]+n[0]*.3*tb,v[0]+n[0]*.5*tb],[u[1]+n[1]*.3*tb,v[1]+n[1]*.5*tb],c=c,lw=.45,zorder=9)
    ax.plot([p[0],q[0]],[p[1],q[1]],c=c,lw=.7,zorder=9); k=(d+np.array([-d[1],d[0]]))/math.sqrt(2)*T*1.4
    for u in(p,q): ax.plot([u[0]-k[0],u[0]+k[0]],[u[1]-k[1],u[1]+k[1]],c=c,lw=1.1,zorder=9)
    an=math.degrees(math.atan2(d[1],d[0])); an=an-180 if an>90 else an+180 if an<=-90 else an
    m=(p+q)/2; ax.text(m[0],m[1],txt,rotation=an,ha='center',va='center',fontsize=fs,color=c,zorder=10,fontweight='semibold',bbox=dict(fc='white',ec='none',pad=.8))
def lab(ax,x,y,t,fs=7,c=INK,w='medium',ha='center',va='center',bg=None,z=11,rot=0): ax.text(x,y,t,fontsize=fs,color=c,ha=ha,va=va,fontweight=w,zorder=z,rotation=rot,linespacing=1.3,bbox=dict(fc=bg,ec='none',pad=1.2) if bg else None)
def arrow(ax,a,b,c,lw=1.6): ax.annotate('',xy=b,xytext=a,arrowprops=dict(arrowstyle='-|>',color=c,lw=lw,mutation_scale=11),zorder=12)
def leaf(ax,nm,z=8,c=INK,lw=1.3):
    o=next(o for o in VR['osie'] if o['wezel']==nm); p=np.array([o['os'][0],o['os'][2]]); v=np.vstack([q['v'] for q in by[nm+'_LOD0']['prims']])[:,[0,2]]; e=v[np.argmax(np.linalg.norm(v-p,axis=1))]; r=np.linalg.norm(e-p); t=math.radians(o['yaw']); R=lambda u,a:np.array([u[0]*math.cos(a)+u[1]*math.sin(a),-u[0]*math.sin(a)+u[1]*math.cos(a)])
    d=e-p; ax.plot(*zip(p,p+R(d,t)),c=c,lw=lw,zorder=z); arc=np.array([p+R(d,a) for a in np.linspace(0,t,24)]); ax.plot(arc[:,0],arc[:,1],c=c,lw=.5,ls=(0,(3,2)),zorder=z); ax.plot(*p,'o',c=c,ms=2.2,zorder=z)
def base(ax):
    gp(ax,S.R((-44,-42,44,42)),'#eef0e8',z=0); gp(ax,S.paving,'#dcdcd6',z=1); gp(ax,S.zoneH,'#a9c795',z=1.2); gp(ax,S.zoneA,'#f4f4f0','#b9b9b2',.4,1.2)
    for a,p in S.rolls(): gp(ax,p,'#9dbb8d' if a else '#93b283',z=1.5)
    gp(ax,S.kerb,'#b9b9b2',z=1.6); gp(ax,S.drains,'#4c565a',z=1.7); gp(ax,S.LINES,'white',z=2)
fig1=plt.figure(figsize=(16.54,11.69)); ax=fig1.add_axes([.015,.02,.70,.96]); ax.set_aspect('equal'); ax.axis('off'); ax.set_xlim(-56,55); ax.set_ylim(-52.5,52.5); base(ax)
gp(ax,S.CUT,'none',CUTC,1.6,5); ax.add_patch(Rectangle((-44,-42),88,84,fc='none',ec=INK,lw=1.3,ls=(0,(8,3,1.5,3)),zorder=6))
gp(ax,S.R(S.ROOF),'none',INK,.7,4); gp(ax,S.R(S.PAV),'#c9b199',INK,1.1,3)
for n in by:
    if n.startswith('COL_BOX_Ogrodzenie_'): gp(ax,foot(n),INK,z=6)
    if n.startswith('COL_BOX_Pilkochwyt') and 'Slup' in n: gp(ax,foot(n).buffer(.12),INK,z=6)
    if n.startswith('COL_BOX_Pilkochwyt') and n.endswith('Siatka'): gp(ax,foot(n).buffer(.05),'#33566b',z=5)
    if n.startswith('COL_BOX_Barierka_Widowni'): gp(ax,foot(n).buffer(.03),'#5b6669',z=5)
    if n.startswith('COL_BOX_Trybuna_Rzad'): gp(ax,foot(n),'#8f9699',INK,.5,4)
    if n.startswith('COL_BOX_Trybuna_Siedz'): gp(ax,foot(n),'#527f3a',z=4.5)
    if n in('COL_BOX_Lawka_Gosp_Dach','COL_BOX_Lawka_Gosc_Dach','COL_BOX_Stol_Sedziego'): gp(ax,foot(n).buffer(.15) if 'Dach' in n else foot(n),'#a8cfd2' if 'Dach' in n else '#a77c50',INK,.6,4)
for s in(-1,1): ax.add_patch(Rectangle((min(s*32,s*33.5),S.CZ-2.55),1.5,5.1,fc='#e8eef0',ec=INK,lw=.8,zorder=4,hatch='xxxx',alpha=.9))
for i,(x,z) in enumerate(S.MASTS): ax.add_patch(Circle((x,z),.55,fc='#f2b632',ec=INK,lw=.8,zorder=7)); lab(ax,x+1.0,z+.1,f'M{i+1}',6.5,ha='left')
for n in('Furtka_Ulica','Furtka_Park','Brama_Serwisowa_L','Brama_Serwisowa_P'): leaf(ax,n)
h,a=S.players()
for L_,c,e in((h,'#3c6a24','white'),(a,'white',INK)):
    for i,(x,z,_) in enumerate(L_): ax.add_patch(Circle((x,z),.62,fc=c,ec=INK,lw=.7,zorder=7)); lab(ax,x,z-.03,str(i+1),5.5,e,'bold')
ax.add_patch(Circle((1.8,9.2),.5,fc=INK,zorder=7)); lab(ax,1.8,10.4,'sędzia',6)
r=np.array(S.ROUTE); ax.plot(r[:,0],r[:,1],c='#0a63b0',lw=2,zorder=8); arrow(ax,r[-2],r[-1],'#0a63b0',2); ax.plot(*r[0],'o',c='#0a63b0',ms=5,zorder=8); lab(ax,-1.1,-8.0,'trasa z szatni 41,7 m',6.5,'#0a63b0','semibold',rot=79.5)
dim(ax,(-44,42),(44,42),8.1,'88,00  działka'); dim(ax,(-44,-42),(-44,42),9.6,'84,00  działka')
dim(ax,(-32,26),(32,26),-3.0,'64,00  pole gry',side=1,ext=False); dim(ax,(-32,-16),(-32,26),-20.5,'42,00  pole gry',ext=False,side=1)
dim(ax,(-35.2,-14),(-32,-14),0,'3,20',6.5,ext=False); dim(ax,(32,-14),(35.2,-14),0,'3,20',6.5,ext=False); dim(ax,(28.5,26),(28.5,29.2),0,'3,20',6.5,ext=False); dim(ax,(-28.5,-19.2),(-28.5,-16),0,'3,20',6.5,ext=False)
dim(ax,(-11,-40),(11,-40),6.9,'22,00  pawilon',side=-1); dim(ax,(11,-40),(11,-31),-9.0,'9,00',side=1)
dim(ax,(-38.3,-41.5),(40.5,-41.5),8.9,'78,80  wycięcie gruntu',c=CUTC,side=-1); dim(ax,(40.5,-41.5),(40.5,41.5),7.4,'83,00  wycięcie gruntu',c=CUTC,side=-1)
dim(ax,(-5.75,34.15),(5.75,34.15),3.3,'11,50  trybuna',6.5); dim(ax,(32,2.5),(32,7.5),3.0,'5,00',6.5,side=1); dim(ax,(22,-7.5),(22,17.5),2.1,'25,00',6.5,ext=False); dim(ax,(22,-10),(32,-10),0,'10,00',6.5,ext=False)
dim(ax,(35.3,20),(40.5,20),0,'5,20',6.5,ext=False); dim(ax,(-38.3,20),(-35.3,20),0,'3,00',6.5,ext=False); dim(ax,(35.55,-19.2),(35.55,29.2),-1.2,'48,40 × h 6,00  piłkochwyt',6.5,ext=False)
GR='#2c6e2f'
for p,q,t,x,y,ha in(((-14,47.2),(-14,42.4),'WEJŚCIE OD ULICY  ±0,000\nfurtka 1,22 w świetle',-15.2,46.2,'right'),((38.2,47.2),(38.2,42.4),'BRAMA SERWISOWA  ±0,000\n4,04 w świetle',37.0,46.2,'right'),((-14,-47.2),(-14,-42.4),'WEJŚCIE Z PARKU  ±0,000\nfurtka 1,22 w świetle',-15.2,-46.2,'right')): arrow(ax,p,q,GR,2.4); lab(ax,x,y,t,7,GR,'bold',ha)
ax.plot(-12.9,-39.6,'*',c='#d2691e',ms=11,zorder=12); lab(ax,-19.8,-39.0,'spóźniony\nzawodnik',6.5,'#a54c10','semibold')
ax.plot(0,0,'+',c=INK,ms=12,mew=1.4,zorder=12); lab(ax,.8,-1.0,'(0; 0; 0)',6.5,ha='left')
for x,z,t,f in((0,37.9,'',0),(16.3,34.9,'TRYBUNA  60 miejsc\n2 miejsca dla wózków',7),(-22.8,31.0,'PROMENADA',6),(5.5,-28.4,'PLAC PRZED PAWILONEM',6.5),(-11.5,-22.7,'ławka gospodarzy',6),(11.5,-22.7,'ławka gości',6),(-5.7,-20.1,'zmiany',5.5),(5.7,-20.1,'zmiany',5.5),(0,-22.2,'stolik',5.5),(28.5,-21.5,'DROGA SERWISOWA',6.5),(14,-36.2,'dziedziniec\nmagazynku',6),(0,-35.6,'PAWILON\nrys. 2',9),(-28,-32,'grunt miasta',6.5),(28,-33,'grunt miasta',6.5),(-29,37,'grunt miasta',6.5),(24,38.6,'grunt miasta',6.5)): lab(ax,x,z,t,f or 1,w='medium' if 'grunt' in t else 'semibold',c='#6a7466' if 'grunt' in t else INK)
lab(ax,8,45.6,'+Z   ULICA',10,w='bold'); lab(ax,24,-45.6,'−Z   PARK',10,w='bold'); lab(ax,-47.4,20,'apartamenty (T04 / T05)',8,rot=90,w='semibold'); lab(ax,45.9,20,'apartamenty (T04 / T05)',8,rot=90,w='semibold')
ax=fig1.add_axes([.725,.02,.265,.96]); ax.axis('off'); ax.set_xlim(0,1); ax.set_ylim(0,1)
def t(y,s,fs=9,w='regular',c=INK,x=0): ax.text(x,y,s,fontsize=fs,fontweight=w,color=c,va='top',linespacing=1.5)
t(.985,'BRAXHORN CITY',8.5,'bold','#527f3a'); t(.964,'Osiedlowe boisko z szatniami',15,'bold'); t(.928,'Rysunek 1. Zagospodarowanie, format A3, bez skali.\nModel kompletny, etap 2. Wymiary w metrach, zmierzone\nw GLB po ponownym imporcie.',8)
t(.855,'Początek układu',10,'bold'); t(.833,'lokalnie (0; 0; 0) = środek działki, poziom terenu\nw świecie (1234; 0,2071; 746)\n1 jednostka = 1 m, +Y w górę, skala węzłów 1',8)
t(.765,'Wysokości',10,'bold'); rows=[('Furtki i brama','±0,000','0,2071'),('Nawierzchnia, murawa, place','±0,000','0,2071'),('Posadzka pawilonu, progi','+0,015','0,2221'),('Rzędy trybuny','+0,45 / +0,85 / +1,25',''),('Strop w pomieszczeniach','+2,944',''),('Dach / kominki wentylacyjne','+3,44 / +3,83',''),('Wierzch tablicy wyników','+5,15',''),('Piłkochwyty','+6,00',''),('Maszty','+12,00','')]
t(.744,'lokalnie',7,c='#5c686b',x=.58); t(.744,'świat Y',7,c='#5c686b',x=.88)
for i,(p_,q,w_) in enumerate(rows): y=.729-.0195*i; t(y,p_,8); t(y,q,8,'semibold',x=.58); t(y,w_,8,'semibold',x=.88)
t(.535,'Obrys wycięcia gruntu',10,'bold',CUTC); t(.513,f'{S.CUT.area:.1f} m² z 7392 m², 24 punkty (X; Z) lokalnie, kolejno:'.replace('.',','),8)
c=[(x,z) for x,z in list(S.CUT.exterior.coords)[:-1]]
for i,(x,z) in enumerate(c): t(.492-.0165*(i%8),f'{i+1}. ({x:.1f}; {z:.1f})'.replace('.0;',',0;').replace(';','#').replace('.',',',9).replace('#',';').replace(',',' ',0) if 0 else f'{i+1:>2}  ({x:.1f}; {z:.1f})'.replace('.',','),7.2,x=.335*(i//8))
t(.345,'Poza obrysem grunt, trawnik, chodnik i jezdnia zostają miejskie.\nModuł nie zawiera zieleni. Opaska schodzi 0,30 m pod grunt.',8)
t(.285,'Legenda',10,'bold'); lg=[('#9dbb8d','murawa, pasy = rolki 4 m'),('#dcdcd6','kostka'),('#4c565a','odwodnienie liniowe 0,20 m'),('#f2b632','maszt M1–M6, 12 m'),('#33566b','piłkochwyt h 6 m'),('#0a63b0','ciągła trasa szatnia – środek pola')]
for i,(cc,tt) in enumerate(lg): y=.258-.0205*i; ax.add_patch(Rectangle((0,y-.012),.05,.012,fc=cc,ec=INK,lw=.4)); t(y,tt,8,x=.07)
ax.plot([0,.05],[.129,.129],c=CUTC,lw=1.8); t(.135,'obrys wycięcia gruntu',8,x=.07); ax.plot([0,.05],[.1085,.1085],c=INK,lw=1.3,ls=(0,(6,2,1.5,2))); t(.1145,'granica działki',8,x=.07)
# rysunek 2
fig2=plt.figure(figsize=(16.54,11.69)); ax=fig2.add_axes([.02,.09,.96,.82]); ax.set_aspect('equal',anchor='N'); ax.axis('off'); ax.set_xlim(-13.6,14.2); ax.set_ylim(-42.9,-27.6)
fig2.text(.03,.965,'Osiedlowe boisko z szatniami: pawilon 22 × 9 m',fontsize=16,fontweight='bold',va='top'); fig2.text(.03,.935,'Rysunek 2. Rzut przyziemia. Wymiary w metrach, powierzchnie i światła drzwi zmierzone w kolizjach po ponownym imporcie GLB. Góra rysunku = boisko i ulica (+Z).',fontsize=8.5,va='top')
gp(ax,S.R((-13.4,-41.5,14,-27.8)),'#eceee6',z=0); gp(ax,S.paving.intersection(sbox(-13.4,-41.5,14,-27.8)),'#e2e2dc',z=1); gp(ax,S.R(S.PAV),'#f6f5f0',z=2)
cols={'Szatnia gospodarzy':'#dfead6','Szatnia gości':'#f1f1ec','Natryski gospodarzy':'#d9e7ea','Natryski gości':'#d9e7ea','Hol':'#f3ead9','Apteczka':'#f6dfdb','WC':'#e3dff0','Magazynek':'#e6e3da'}
for n in by:
    if not n.startswith('COL_BOX_'): continue
    v=np.vstack([p['v'] for p in by[n]['prims']]); y0,y1=v[:,1].min(),v[:,1].max(); nm=n[8:]; 
    if nm.startswith(('Sciana_','Dzialowa','Natryski_','Apteczka_WC')) or nm.startswith('Magazynek_') and 'Regal' not in nm and 'Kosz' not in nm:
        if y0<1: gp(ax,foot(n),'#2f3538',z=5)
    elif nm.startswith('Kabina_'): gp(ax,foot(n),'#6b7174',z=5)
    elif nm.startswith(('Szafki_','Lawka_Szatnia','Apteczka_K','Apteczka_S','Apteczka_B','Magazynek_Regal','Magazynek_Kosz','WC_')): gp(ax,foot(n),{'Sz':'#8fb277' if 'Gosp' in nm else '#cfd6d6','La':'#c79c6b'}.get(nm[:2],'#c5cbcb'),'#4a5356',.6,4)
for i in range(7):
    for x0_,z0_ in((-10.65,-36.4),(2.55,-36.4)): ax.plot([x0_,x0_+.5],[z0_+.5*i]*2,c='#4a5356',lw=.5,zorder=4.5)
    for x0_ in(-10.0,-1.6): ax.plot([x0_+.5*i]*2,[-31.85,-31.35],c='#4a5356',lw=.5,zorder=4.5)
for a,b in((-10.65,-5.05),(-2.55,3.05)):
    for i in range(5): ax.add_patch(Circle((a+(b-a)*(i+.5)/5,-39.38),.09,fc='white',ec='#33566b',lw=.9,zorder=6))
for a,b in((-10.2,-5.5),(-2.1,2.6),(5.75,6.45),(7.1,7.95)): gp(ax,sbox(a,-31.24,b,-31.12),'#9cc7cd',z=6)
for a,b in((-10.2,-5.5),(-2.1,2.6),(4.2,9.8)): gp(ax,sbox(a,-39.88,b,-39.76),'#9cc7cd',z=6)
gp(ax,sbox(-10.88,-36,-10.76,-32.2),'#9cc7cd',z=6); gp(ax,sbox(10.76,-34.9,10.88,-33.3),'#9cc7cd',z=6)
for o in VR['osie']:
    if o['wezel'].startswith('Drzwi_'): leaf(ax,o['wezel'],7,'#2c6e2f',1.8)
ax.plot([-11.3,11.3],[-29.4,-29.4],c=INK,lw=.9,ls=(0,(6,3)),zorder=4); lab(ax,0.6,-29.62,'krawędź okapu, spód +2,95',7.5,va='top')
fig2.text(.03,.075,'Wysokości: posadzka +0,015, strop +2,944, krawędź dachu +3,44. Otwory drzwiowe 2,12 (hol 2,25, magazynek 2,35). Okna szatni od +1,95, natrysków i magazynku od +2,15, apteczki od +1,20.\nZielone skrzydła pokazane po otwarciu. Niebieska linia: trasa z szatni do środka pola, sprawdzona kapsułą Ø 0,70 × 1,80 m.',fontsize=9,va='top',linespacing=1.6); RO=VR['pokoje']; f=lambda x,d=2:f'{x:.{d}f}'.replace('.',',')
P={'Szatnia gospodarzy':(-7.9,-35.95),'Szatnia gości':(.2,-33.0),'Natryski gospodarzy':(-7.9,-38.3),'Natryski gości':(.2,-38.3),'Hol':(-3.8,-37.2),'Apteczka':(5.45,-34.25),'WC':(7.95,-33.85),'Magazynek':(8.9,-37.3)}
for k,(x,z) in P.items(): w_,d_,a_=RO[k]; lab(ax,x,z,f'{k}\n{f(a_,1)} m²   {f(w_)} × {f(d_)}' if k not in('Hol','Apteczka','WC') else f'{k}\n{f(a_,1)} m²\n{f(w_)} × {f(d_)}',9 if k not in('Apteczka','WC','Hol') else 8,w='semibold',z=12)
L_=VR['swiatlo']
for k,x,z,tt in(('Drzwi holu',-3.8,-30.55,'hol'),('Drzwi apteczki',4.95,-30.55,'apteczka'),('Drzwi WC',8.75,-30.55,'WC')): x+=(.45 if tt=='hol' else 0); arrow(ax,(x,-28.5),(x,-29.85),'#2c6e2f',2.2); lab(ax,x+.25,-28.75,f'{tt}  {f(L_[k])} w świetle\npróg +0,015',8,'#2c6e2f','bold',ha='left')
arrow(ax,(13.6,-37.5),(12.3,-37.5),'#2c6e2f',2.2); lab(ax,13.75,-38.15,f'magazynek\n{f(L_["Drzwi magazynku"])} w świetle',8,'#2c6e2f','bold',ha='right',va='top')
lab(ax,-6.3,-34.98,'torba kapitana',7.5,'#a54c10','bold'); ax.plot(-6.95,-34.35,'*',c='#d2691e',ms=12,zorder=12)
lab(ax,-10.4,-34.65,'szafki 1–7',6.5,rot=90); lab(ax,-8.25,-31.6,'szafki 8–14',6.5); lab(ax,2.8,-34.65,'szafki 1–7',6.5,rot=90); lab(ax,.15,-31.6,'szafki 8–14',6.5); lab(ax,4.3,-39.38,'regał',6.5); lab(ax,6.5,-39.38,'regał',6.5); lab(ax,3.95,-35.95,'kosz',6.5); lab(ax,7.95,-34.75,'',6)
r=np.array(S.ROUTE); ax.plot(r[:4,0],r[:4,1],c='#0a63b0',lw=2.4,zorder=9); arrow(ax,(-3.8,-30),(-3.8,-28.0),'#0a63b0',2.4); ax.plot(*r[0],'o',c='#0a63b0',ms=6,zorder=9)
dim(ax,(-11,-40),(11,-40),1.55,'22,00',10,side=-1,tb=.35); xs=[-11,-10.65,-5.05,-4.9,-2.7,-2.55,3.05,3.2,10.65,11]; 
for a,b in zip(xs[:-1],xs[1:]):
    if b-a>.4: dim(ax,(a,-40),(b,-40),.75,f(b-a),8,side=-1,tb=.3,ext=False)
dim(ax,(-11,-40),(-11,-31),1.6,'9,00',10,tb=.35); zs=[-39.65,-36.8,-36.65,-31.35]
for a,b in zip(zs[:-1],zs[1:]):
    if b-a>.4: dim(ax,(-11,a),(-11,b),.75,f(b-a),8,tb=.3,ext=False)
for a,b in((-39.65,-35.4),(-35.25,-31.35)): dim(ax,(11,a),(11,b),.55,f(b-a),8,side=-1,tb=.3,ext=False)
fig1.savefig('/tmp/plan1.png',dpi=130); fig2.savefig('/tmp/plan2.png',dpi=130)
with PdfPages('out/Boisko_Rzut_wymiary.pdf') as p: p.savefig(fig1); p.savefig(fig2)
fig1.savefig('out/widoki/Rzut_1_dzialka.png',dpi=170); fig2.savefig('out/widoki/Rzut_2_pawilon.png',dpi=170)
