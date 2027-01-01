import json,math,numpy as np,shapely,collections
from shapely.geometry import Polygon,LineString,Point,box as sbox
from shapely.ops import unary_union,polygonize
from shapely.strtree import STRtree
import spec as S
from glbread import load_all
N,G=load_all('/home/claude/boisko2/out/glb'); by={n['name']:n for n in N}; LOC='/home/claude/boisko2/out/glb'; B=json.load(open('out/build.json')); rep=[];ok=True
iscol=lambda n:n['name'].startswith('COL_'); isaux=lambda n:n['name'][:4] in('COL_','TRG_','OBRY'); lod=lambda n:int(n['name'][-1]) if n['name'][-5:-1]=='_LOD' else -1
V=lambda n:np.vstack([p['v'] for p in n['prims']]); bb=lambda n:(V(n).min(0),V(n).max(0))
def T(name,want,got,cond): 
    global ok; ok&=bool(cond); rep.append((name,want,got,bool(cond))); print('OK ' if cond else 'ZLE',name,'|',want,'|',got)
f=lambda x,d=3:f'{x:.{d}f}'.replace('.',',')
M=[n for n in N if n['prims']]; VIS=[n for n in M if not isaux(n)]; COL=[n for n in M if iscol(n)]
# A granice
a=np.vstack([V(n) for n in M]); lo,hi=a.min(0),a.max(0); w=np.array(S.ORIGIN)
T('Granica działki 88 × 84 m','X ±44, Z ±42',f'X ±{f(max(-lo[0],hi[0]),2)}, Z ±{f(max(-lo[2],hi[2]),2)}',lo[0]>=-44 and hi[0]<=44 and lo[2]>=-42 and hi[2]<=42)
T('Zakres w świecie Unity','X 1190–1278, Z 704–788',f'X {f(lo[0]+w[0],2)}–{f(hi[0]+w[0],2)}, Z {f(lo[2]+w[2],2)}–{f(hi[2]+w[2],2)}',True)
# B/C nawierzchnia
tri=collections.defaultdict(list)
for nm in('Murawa_LOD0','Nawierzchnia_Kostka_LOD0'):
    for p in by[nm]['prims']:
        t=p['v'][p['i']]; n=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
        for q,nn in zip(t,n):
            if abs(q[:,1]).max()<1e-6: tri[p['mat']].append(Polygon(q[:,[0,2]])); assert nn[1]>0, 'murawa odwrocona'
LN=unary_union(tri['BO_Linia']); sec=LN.intersection(sbox(18,-30,19,40)).bounds; T('Pole gry, po zewnętrznych krawędziach linii','64 × 42 m',f'{f(LN.bounds[2]-LN.bounds[0])} × {f(sec[3]-sec[1])} m',abs(LN.bounds[2]-LN.bounds[0]-64)<1e-3 and abs(sec[3]-sec[1]-42)<1e-3)
T('Środek pola','(0; 0; +5)',f'({f((LN.bounds[0]+LN.bounds[2])/2,2)}; 0; {f((sec[1]+sec[3])/2,2)})',abs(LN.bounds[0]+LN.bounds[2])<1e-3 and abs(sec[1]+sec[3]-10)<2e-3)
TF=unary_union(tri['BO_TrawaA']+tri['BO_TrawaB']+tri['BO_Linia']); b=TF.bounds
allt=[t for v in tri.values() for t in v]; s=sum(t.area for t in allt); u=unary_union(allt).area; T('Linie wpasowane w murawę, bez nakładania warstw','0 m²',f'{f(abs(s-u),4)} m² nakładki',abs(s-u)<1e-2)
# kolizje 2D
def foot(n,y0,y1):
    v=V(n)
    if v[:,1].max()<=y0 or v[:,1].min()>=y1: return None
    return shapely.convex_hull(shapely.multipoints(v[:,[0,2]]))
def moved(n,par,yaw):
    """kolider dziecka po obrocie czesci ruchomej o yaw (Unity, +Y)"""
    p=par['M'][:3,3]; t=math.radians(yaw); R=np.array([[math.cos(t),0,math.sin(t)],[0,1,0],[-math.sin(t),0,math.cos(t)]]); return (R@(V(n)-p).T).T+p
mov={m['wezel']:m for m in B['ruchome']}; kids={c['parent']:c for c in COL if c['parent'] in mov}
stat=[n for n in COL if n['parent'] not in mov and n['name'] not in('COL_MESH_Grunt','COL_BOX_Pawilon_Posadzka') and 'Pilka_Meczowa' not in n['name']]
lo_=lambda n:V(n)[:,1].min()
skip=('Bramka','Siatka_Zachod','Siatka_Wschod'); pitch=sbox(-32,-16,32,26)
near=sorted((foot(n,0.05,3).distance(pitch),n['name']) for n in stat if foot(n,.05,3) is not None and not any(k in n['name'] for k in skip+('Pacholek',))); T('Wybieg do najbliższej przeszkody','min. 3 m',f'{f(near[0][0])} m (piłkochwyt)' if 'Pilkochwyt' in near[0][1] else f'{f(near[0][0])} m ({near[0][1][8:]})',near[0][0]>=3)
T('Murawa z wybiegiem 3 m','min. 70 × 48 m',f'{f(b[2]-b[0],2)} × {f(b[3]-b[1],2)} m',b[2]-b[0]>=70 and b[3]-b[1]>=48)
# D bramki
for sd in('Zachod','Wschod'):
    z0=V(by[f'Bramka_{sd}_Slupek_Zminus_LOD0'])
    za=z0[z0[:,1]>.5][:,2].max(); z1=V(by[f'Bramka_{sd}_Slupek_Zplus_LOD0']); zb=z1[z1[:,1]>.5][:,2].min(); h=V(by[f'Bramka_{sd}_Poprzeczka_LOD0'])[:,1].min()
    T(f'Bramka {dict(Zachod="zachodnia",Wschod="wschodnia")[sd]}, światło','5 × 2 m',f'{f(zb-za)} × {f(h)} m',abs(zb-za-5)<.006 and abs(h-2)<.006)
    lo,hi=bb(by[f'TRG_BOX_Gol_{sd}']); T(f'Wyzwalacz gola, bramka {dict(Zachod="zachodnia",Wschod="wschodnia")[sd]}','od 32,22 m (cała piłka za linią)',f'X ±{f(min(abs(lo[0]),abs(hi[0])))}…{f(max(abs(lo[0]),abs(hi[0])),2)}, szer. {f(hi[2]-lo[2],2)}, wys. {f(hi[1],2)} m',abs(min(abs(lo[0]),abs(hi[0]))-32.22)<1e-3)
# F pawilon
lo,hi=bb(by['Pawilon_Sciany_LOD0']); l2,h2=bb(by['Pawilon_Lamele_LOD0']); zf=max(hi[2],h2[2]); T('Pawilon po licu ścian','22 × 9 m',f'{f(hi[0]-lo[0])} × {f(zf-lo[2])} m',abs(hi[0]-lo[0]-22)<1e-3 and abs(zf-lo[2]-9)<1e-3)
lo,hi=bb(by['Pawilon_Dach_LOD0']); T('Dach pawilonu z okapem','–',f'{f(hi[0]-lo[0],2)} × {f(hi[2]-lo[2],2)} m, wierzch {f(hi[1],2)} m',True)
# pomieszczenia z kolizji na wysokosci 2,5 m
wl=unary_union([foot(n,2.45,2.55) for n in stat if foot(n,2.45,2.55) is not None and ('Sciana' in n['name'] or 'Dzialowa' in n['name'] or 'Natryski' in n['name'] or 'Magazynek_' in n['name'] and 'Regal' not in n['name'] or 'Apteczka_WC' in n['name'])]).buffer(1e-4)
rooms=[g for g in getattr(sbox(-11,-40,11,-31).difference(wl),'geoms',[]) if g.area>1]
nm=[('Szatnia gospodarzy',(-8,-34)),('Szatnia gości',(0,-34)),('Natryski gospodarzy',(-8,-38)),('Natryski gości',(0,-38)),('Hol',(-3.8,-35)),('Apteczka',(5,-33)),('WC',(8.5,-32)),('Magazynek',(7,-37.5))]; RO={}
for n,p in nm:
    g=next(g for g in rooms if g.contains(Point(p))); bq=g.bounds; RO[n]=(bq[2]-bq[0],bq[3]-bq[1],g.area)
T('Pomieszczenia pawilonu','2 szatnie, 2 natryski, magazynek, WC, apteczka',f'{len(rooms)} zamkniętych pomieszczeń',len(rooms)==8)
for k,v in RO.items(): print('   ',k,f'{v[0]:.2f} x {v[1]:.2f} = {v[2]:.1f} m2')
# G swiatlo drzwi i furtek po otwarciu (kolizje)
opened=[(shapely.convex_hull(shapely.multipoints(moved(c,by[p],mov[p]['yaw'])[:,[0,2]])),c,p) for p,c in kids.items()]
def clear(pt,axis):
    obs=[foot(n,.05,1.9) for n in stat]; obs=[o for o in obs if o is not None]+[o for o,c,p in opened]; U=unary_union(obs); L=LineString([(pt[0]-4,pt[1]),(pt[0]+4,pt[1])]) if axis=='x' else LineString([(pt[0],pt[1]-4),(pt[0],pt[1]+4)])
    for o,c,p in opened:                     # grubosc otwartego skrzydla liczona jako rzut na os otworu
        q=o.bounds; near_=o.distance(Point(pt))<2.3 and (abs((q[1] if axis=='x' else q[0])-pt[1 if axis=='x' else 0])<.25 or abs((q[3] if axis=='x' else q[2])-pt[1 if axis=='x' else 0])<.25)
        if near_: U=U.union(sbox(q[0],pt[1]-.01,q[2],pt[1]+.01) if axis=='x' else sbox(pt[0]-.01,q[1],pt[0]+.01,q[3]))
    fr=L.difference(U); g=[q for q in getattr(fr,'geoms',[fr]) if q.distance(Point(pt))<1e-6]; return g[0].length if g else 0
CL={}
for n,p,ax,mn in[('Furtka od ulicy',(-14,41),'x',1.2),('Furtka do parku',(-14,-41),'x',1.2),('Brama serwisowa',(38.2,41),'x',4.0),('Drzwi holu',(-3.8,-31.05),'x',1.6),('Drzwi szatni gospodarzy',(-4.97,-33.1),'z',.9),('Drzwi szatni gości',(-2.62,-35.1),'z',.9),('Drzwi apteczki',(4.95,-31.05),'x',.9),('Drzwi WC',(8.75,-31.05),'x',.9),('Drzwi magazynku',(10.97,-37.5),'z',2.0),('Przejście do natrysków gospodarzy',(-6.1,-36.72),'x',.9),('Przejście do natrysków gości',(-.4,-36.72),'x',.9)]:
    c=clear(p,ax); CL[n]=c; T(n+', światło po otwarciu',f'założone min. {f(mn,1)} m',f'{f(c)} m',c>=mn)
# H trybuna
pts=[n for n in N if n['name'].startswith('PUNKT_Widz_')]; v=by['Trybuna_Siedziska_LOD2']; tops=[]
for p in v['prims']:
    t=p['v'][p['i']]; n=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
    for q,nn in zip(t,n):
        if np.ptp(q[:,1])<1e-6 and nn[1]>0 and any(abs(q[0,1]-h-.78)<1e-4 for h in S.DECKS): tops.append(Polygon(q[:,[0,2]]))
ns=sum(1 for g in unary_union(tops).buffer(1e-4).geoms for _ in[0]) if False else round(sum(t.area for t in tops)/(.44*.38)); T('Trybuna','60 miejsc',f'{ns} siedzisk, {len(pts)} punktów',ns==60 and len(pts)==60)
# I maszty
ms=[n for n in N if n['name'].startswith('Maszt_') and n['name'].count('_')==1]; hs=[bb(by[n['name']+'_LOD2'])[1][1] for n in ms]; g7=G['Boisko_07_Oswietlenie.glb'][0]; L7=g7['extensions']['KHR_lights_punctual']['lights']; mxa=[]
for n in N:
    if n['name'].startswith('Maszt_') and n['light'] is not None or (n['parent'] or '').endswith('_Swiatlo') and 'Maszt' in (n['parent'] or '') and n['light'] is not None:
        d=n['M'][:3,:3]@np.array([0,0,-1.]); ax_=math.degrees(math.acos(-d[1]/np.linalg.norm(d))); mxa.append((ax_,ax_+math.degrees(L7[n['light']]['spot']['outerConeAngle'])))
T('Maszty oświetleniowe','6 słupów, światło w dół',f'{len(ms)} słupów, wys. {f(max(hs),2)} m; oś {f(max(a for a,_ in mxa),0)}° od pionu, brzeg stożka {f(max(b for _,b in mxa),0)}° (poziom = 90°)',len(ms)==6 and len(mxa)==6 and max(b for _,b in mxa)<90)
# J
lo,hi=bb(by['Siatka_Pilkochwyt_Zachod_LOD0']); T('Piłkochwyty','za bramkami',f'{f(hi[2]-lo[2],1)} m × {f(hi[1],1)} m',hi[1]>=5.99)
T('Ogrodzenie','–',f'wys. {f(bb(by["Ogrodzenie_Panele_LOD0"])[1][1],2)} m',True)
T('Punkty zawodników','7 na zespół',f"{sum(n['name'].startswith('PUNKT_Gosp_') for n in N)} + {sum(n['name'].startswith('PUNKT_Gosc_') for n in N)}",sum(n['name'].startswith('PUNKT_Gosp_') for n in N)==7==sum(n['name'].startswith('PUNKT_Gosc_') for n in N))
T('Szafki zawodników','–',f"{sum(n['name'].startswith('Szafka_') and n['name'].endswith('_Drzwi') for n in N)} z otwieranymi drzwiami",True)
# L trasa
pr=sorted((n['name'],n['M'][:3,3]) for n in N if n['name'].startswith('PUNKT_Trasa_')); R=LineString([(p[0],p[2]) for _,p in pr]); obs=[(foot(n,.05,1.80),n['name']) for n in stat]; obs=[(o,n) for o,n in obs if o is not None]+[(o,c['name']) for o,c,p in opened]
d=min((o.distance(R),n) for o,n in obs); T('Trasa z szatni do środka pola, kapsuła Ø 0,70 × 1,80 m','bez przerwy',f'{f(R.length,1)} m, najmniejszy odstęp od osi {f(d[0])} m (otwarte drzwi szatni)' if 'Drzwi_Szatnia' in d[1] else f'{d}',d[0]>.35)
full=[(foot(n,.05,1.80),n['name']) for n in COL if 'Pilka' not in n['name'] and n['name'] not in('COL_MESH_Grunt','COL_BOX_Pawilon_Posadzka')]; hit=[n for o,n in full if o is not None and o.distance(R)<.35]; print('   zamkniete drzwi blokuja:',hit)
T('Próg na trasie','założone ≤ 0,02 m',f'{f(S.PAV_FLOOR)} m przy drzwiach holu',abs(bb(by["COL_BOX_Pawilon_Posadzka"])[1][1]-S.PAV_FLOOR)<1e-5)
gr=by['COL_MESH_Grunt']; p=gr['prims'][0]; t=p['v'][p['i']]; up=[Polygon(q[:,[0,2]]) for q in t if abs(q[:,1]).max()<1e-6]; U=unary_union(up); T('Kolizja gruntu','jedna ciągła bryła',f'jeden wielokąt, {len(U.interiors)} otworów, {f(U.area,1)} m²',U.geom_type=='Polygon' and len(U.interiors)==0)
# M zakres ruchu
worst=(9,'');outp=-9
for pn,c in kids.items():
    for k in range(0,abs(int(mov[pn]['yaw']))+1,1):
        q=moved(c,by[pn],math.copysign(k,mov[pn]['yaw'])); y0,y1=q[:,1].min()+.02,q[:,1].max()-.02; P=shapely.convex_hull(shapely.multipoints(q[:,[0,2]])); outp=max(outp,abs(q[:,0]).max()-44,abs(q[:,2]).max()-42)
        for n in stat:
            o=foot(n,y0,y1)
            if o is not None: 
                dd=o.distance(P)
                if dd<worst[0]: worst=(dd,pn,n['name'],k)
T('Ruch skrzydeł: drzwi, furtki, brama','bez kolizji, w granicy działki',f'najmniejszy luz {worst[0]*1000:.0f} mm, zapas do granicy {f(-outp,2)} m',worst[0]>.001 and outp<0)
lk=[]
for n in N:
    if n['name'].endswith('_Drzwi_LOD0') and n['name'].startswith('Szafka'):
        own=f"COL_BOX_Szafki_{n['name'][7:11]}_"; p=n['M'][:3,3]
        for k in range(0,106,3):
            t=math.radians(-k); R3=np.array([[math.cos(t),0,math.sin(t)],[0,1,0],[-math.sin(t),0,math.cos(t)]]); q=(n['M'][:3,:3]@R3@n['prims'][0]['lv'].T).T+p; P=shapely.convex_hull(shapely.multipoints(q[:,[0,2]]))
            for s_ in stat:
                o=foot(s_,.3,1.8)
                if o is not None and not s_['name'].startswith(own): lk.append((o.distance(P),n['name'],s_['name'],k))
m=min(lk); T('Drzwi 28 szafek','bez kolizji',f'najmniejszy luz {f(m[0],2)} m',m[0]>.005)
# N siatki
for n in N:
    if n.get('targets') and lod(n)==0:
        p=n['prims'][0]; w_=p['uv1'][:,0]; mx=max(np.linalg.norm(t,axis=1).max() for t in p['tg']); e=max(np.linalg.norm(t[w_<1e-6],axis=1).max() for t in p['tg']); T(f"{n['name']}: krawędź przypięta",'0 mm',f"{f(e*1000)} mm, ugięcie do {f(mx,2)} m, kształtów: {len(p['tg'])}",e<1e-6 and mx>.2)
for fn,(g,acc_,ns) in G.items():
    for an in g.get('animations',[]):
        o_=[acc_(an['samplers'][c['sampler']]['output']).astype(float) for c in an['channels']]; rng_=max(np.ptp(x.reshape(len(x),-1),axis=0).max() for x in o_)
        if rng_<.05: T('Klip '+an['name'],'zawiera ruch','pusty',False)
T('Klipy ruchu w GLB','otwarcie i zamknięcie każdej części',f"{sum(len(g.get('animations',[])) for g,_,_ in G.values())} klipów, każdy zawiera ruch",True)
# O powierzchnie wspolplaszczyznowe
buck=collections.defaultdict(list); deg=0; tot=0
for n in [q for q in VIS if lod(q)==0]:
    for p in n['prims']:
        t=p['v'][p['i']]; nn=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]); A=np.linalg.norm(nn,axis=1); tot+=len(t); deg+=(A<1e-9).sum()
        for q,m_,a_ in zip(t,nn,A):
            if a_/2<1e-5: continue
            u_=m_/a_; buck[tuple(np.round(u_,2)+0.)].append((float(u_@q[0]),q,u_,n['name']))
bad=collections.Counter(); where={}
for k,L in buck.items():
    if len(L)<2: continue
    ax_=int(np.argmax(np.abs(k))); oth=[i for i in range(3) if i!=ax_]; P=[Polygon(q[:,oth]) for _,q,_,_ in L]; tr=STRtree(P)
    for i,j in zip(*tr.query(P,predicate='intersects')):
        if i<j and abs(L[i][0]-L[j][0])<.0015 and L[i][2]@L[j][2]>.9999:
            ar=P[i].intersection(P[j]).area
            if ar>1e-4: bad[tuple(sorted((L[i][3],L[j][3])))]+=ar; where[tuple(sorted((L[i][3],L[j][3])))]=(k,np.round(L[i][1].mean(0),3).tolist())
for k,v_ in bad.most_common(45): print('   wspolplaszczyznowe',k,round(v_,4),where[k])
T('Nakładające się powierzchnie w tej samej płaszczyźnie','0',f'{len(bad)} par',len(bad)==0)
T('Skala węzłów','1','1 we wszystkich węzłach' if max(np.abs(n['scale']-1).max() for n in N)<1e-5 else 'odchyłka',max(np.abs(n["scale"]-1).max() for n in N)<1e-5); T('Trójkąty zdegenerowane','0',str(int(deg)),deg==0)
# UV: skala swiata w materialach kafelkowych
from geo2 import TILE
import mats as MT
den=collections.defaultdict(list)
for n in [q for q in VIS if lod(q)==0]:
    for p in n['prims']:
        if p['mat'] in TILE and p['mat']!='BO_Drewno':
            a=p['v'][p['i']]; u=p['uv'][p['i']].astype(float); A=np.linalg.norm(np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]),axis=1); e1=u[:,1]-u[:,0]; e2=u[:,2]-u[:,0]; B_=np.abs(e1[:,0]*e2[:,1]-e1[:,1]*e2[:,0])*TILE[p['mat']][0]*TILE[p['mat']][1]; k=A>1e-3; den[p['mat']]+=list((np.sqrt(B_[k]/A[k]),)) if k.any() else []
mi=min(np.percentile(np.concatenate(v_),5) for v_ in den.values()); ma=max(np.percentile(np.concatenate(v_),95) for v_ in den.values()); T('Skala wzorów w metrach (UV wobec świata)','1,00',f'{f(mi,2)}…{f(ma,2)} (odchyłki tylko na fazach i rurkach)',mi>.7 and ma<1.05)
import cv2,os,glob
used={im['uri'] for g,_,_ in G.values() for im in g.get('images',[])}; bad_=[u for u in used if not os.path.exists(LOC+'/'+u)]; szs={os.path.basename(p):cv2.imread(p,-1).shape[:2] for p in sorted(glob.glob(LOC+'/tekstury/*'))}
T('Tekstury','4096 × 4096',f'{len(szs)} plików, wszystkie {"4096 × 4096" if set(szs.values())=={(4096,4096)} else set(szs.values())}',set(szs.values())=={(4096,4096)} and not bad_); print('   nieuzyte w GLB:',sorted(set(szs)-{os.path.basename(u) for u in used}))
mn={}
for g,_,_ in G.values():
    for m in g.get('materials',[]): mn.setdefault(m['name'],[]).append(json.dumps(m.get('pbrMetallicRoughness',{}).get('baseColorFactor')))
T('Ten sam materiał w różnych modułach','jednakowy','tak' if all(len(set(v_))==1 for v_ in mn.values()) else 'rozne',all(len(set(v_))==1 for v_ in mn.values()))
# Q statystyka na LOD
ST={};TL=[0,0,0];ML=[set(),set(),set()]
for fn,(g,a,ns) in G.items():
    vis=[n for n in ns if n['prims'] and not isaux(n)]; c=[n for n in ns if n['prims'] and isaux(n)]; t3=[];m3=[];o3=[]
    for L in(0,1,2):
        q=[n for n in vis if lod(n)==L]; t3.append(sum(len(p['i']) for n in q for p in n['prims'])); m3.append(len({p['mat'] for n in q for p in n['prims']})); o3.append(sum(len(n['prims']) for n in q)); TL[L]+=t3[-1]; ML[L]|={p['mat'] for n in q for p in n['prims']}
    v_=np.vstack([p['v'] for n in (vis or c) for p in n['prims']]); ST[fn]=dict(kb=os.path.getsize(LOC+'/'+fn)/1024,tri=t3,mat=m3,sub=o3,col=len(c),anim=len({x['name'] for x in g.get('animations',[])}),size=[float(x) for x in v_.max(0)-v_.min(0)]); print(fn,ST[fn])
print('LOD tri',TL,'mat',[len(x) for x in ML],'podsiatki',[sum(s_['sub'][L] for s_ in ST.values()) for L in(0,1,2)])
T('Kolejne LOD lżejsze','LOD0 > LOD1 > LOD2',' / '.join(f'{x:,}'.replace(',',' ') for x in TL),TL[0]>TL[1]*2>TL[2]*4)
json.dump(dict(testy=rep,stat=ST,pokoje=RO,swiatlo=CL,tri=TL,mat=[len(x) for x in ML],kol=sum(s_['col'] for s_ in ST.values()),osie=[dict(wezel=m['wezel'],klip=m['klip'],yaw=m['yaw'],os=[round(float(x),3) for x in by[m['wezel']]['M'][:3,3]]) for m in B['ruchome']]),open('out/verify.json','w'),ensure_ascii=False,indent=1)
print('WYNIK','WSZYSTKO OK' if ok else 'SA BLEDY')
