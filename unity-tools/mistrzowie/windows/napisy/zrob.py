# Nowe napisy na budynkach: bryły liter i lista poprawek dla Unity (BraxPoprawki.cs). Uruchom: python3 zrob.py
import sys, struct, os, numpy as np
sys.path.insert(0,'/home/claude/urp/napisy'); from litery import *
CEL='/home/claude/urp/A/Windows/Poprawki/'; os.makedirs(CEL,exist_ok=True)
KROJ='Montserrat-SemiBold'
def szer(t,cap,od): b=tekst(t,KROJ,cap,od).bounds; return b[2]-b[0]
def dopasuj(t,cap,w,mx=.45):
    a,b=0.,mx
    if szer(t,cap,a)>w: return cap*w/szer(t,cap,a),0.
    if szer(t,cap,b)<w: return cap,b
    for _ in range(30): c=(a+b)/2; a,b=(c,b) if szer(t,cap,c)<w else (a,c)
    return cap,a
class Siatka:
    def __init__(s): s.v=[]; s.n=[]; s.u=[]; s.g=[]
    def tr(s,g,a,b,c,n):
        x=np.cross(np.subtract(b,a),np.subtract(c,a)); 
        if np.dot(x,n)<0: b,c=c,b
        k=len(s.v); s.v+=[a,b,c]; s.n+=[n]*3; s.u+=[(p[0],p[1]) for p in(a,b,c)]
        while len(s.g)<=g: s.g.append([])
        s.g[g]+=[k,k+1,k+2]
    # lico w stronę −Z, tekst wzdłuż +X, tył na z=0
    def bryla(s,poly,gl,g=0,z=0.):
        for p in wiel(poly):
            r=[np.array(p.exterior.coords[:-1])]+[np.array(i.coords[:-1]) for i in p.interiors]; v=np.vstack(r); e=np.cumsum([len(q) for q in r]).astype(np.uint32); t=ec.triangulate_float64(v,e).reshape(-1,3); pole=0
            for a in t:
                A,B,C=v[a]; s.tr(g,(A[0],A[1],z-gl),(B[0],B[1],z-gl),(C[0],C[1],z-gl),(0,0,-1)); pole+=abs((B[0]-A[0])*(C[1]-A[1])-(B[1]-A[1])*(C[0]-A[0]))/2
            assert abs(pole-p.area)<1e-3*max(p.area,1e-6)+1e-6,'zła triangulacja'
            for k,ring in enumerate(r):
                n=len(ring)
                for i in range(n):
                    a,b=ring[i],ring[(i+1)%n]; d=b-a; L=np.hypot(*d)
                    if L<1e-9: continue
                    m=(a+b)/2; nn=np.array([d[1],-d[0]])/L
                    from shapely.geometry import Point
                    if p.contains(Point(*(m+nn*1e-4))): nn=-nn
                    N=(nn[0],nn[1],0); s.tr(g,(*a,z),(*b,z),(*b,z-gl),N); s.tr(g,(*a,z),(*b,z-gl),(*a,z-gl),N)
    def pudlo(s,x0,y0,z0,x1,y1,z1,g=0):
        P=lambda i:((x0,x1)[i&1],(y0,y1)[i>>1&1],(z0,z1)[i>>2&1])
        for q,n in(((0,2,6,4),(-1,0,0)),((1,3,7,5),(1,0,0)),((0,1,5,4),(0,-1,0)),((2,3,7,6),(0,1,0)),((0,1,3,2),(0,0,-1)),((4,5,7,6),(0,0,1))): s.tr(g,P(q[0]),P(q[1]),P(q[2]),n); s.tr(g,P(q[0]),P(q[2]),P(q[3]),n)
    def zapisz(s,n):
        with open(CEL+n+'.bytes','wb') as f:
            f.write(struct.pack('<i',len(s.v))); f.write(np.hstack([np.array(s.v),np.array(s.n),np.array(s.u)]).astype('<f4').tobytes()); f.write(struct.pack('<i',len(s.g)))
            for g in s.g: f.write(struct.pack('<i',len(g))); f.write(np.array(g,'<i4').tobytes())
OP=[]
def napis(plik,t,cap,w,gl,grub=0.,mx=.45):
    cap,od=dopasuj(t,cap,w,mx); p=tekst(t,KROJ,cap,od)
    if grub: p=p.buffer(grub*cap,join_style=2,mitre_limit=2.5)
    s=Siatka(); s.bryla(p,gl); s.zapisz(plik); b=p.bounds; print('%-22s cap %.2f odstęp %.2f szer %.2f (cel %.2f) trójkątów %d'%(t,cap,od,b[2]-b[0],w,len(s.v)//3)); return cap
def op(*a): OP.append(' ;; '.join(str(x) for x in a))
def B(*a): return ' '.join('%.3f'%x for x in a)
# ---------------- Akademia MMA
A='AKADEMIA MMA | Z70/ex/MMA  /  Emblemat • mosiądz'; SC='Mistrzowie_Akademia_MMA'
napis('aka_mma','MMA ACADEMY',.68,8.25,.15,.012)
op('aka_mma_stary',SC,'wytnij',A,'*',B(299.0,5.40,63.6,306.6,6.25,64.1)); op('aka_mma_nowy',SC,'wstaw','AKADEMIA MMA | Z70/ex','Napis MMA ACADEMY','aka_mma',B(302.765,5.465,63.775),180,A,'*')
# ---------------- siłownia
F='Budynek i sprzęt/'; SC='Mistrzowie_H4_Fitness'; E=F+'Entrance'
c=napis('fit_braxhorn','BRAXHORN',1.60,13.2,.15,.03); napis('fit_studio','FITNESS STUDIO',.44,9.6,.06,.012)
op('fit_szyld_stary',SC,'wytnij',E,'led',B(1326.0,12.0,466.5,1340.6,14.0,467.2)); op('fit_szyld_nowy',SC,'wstaw','CENTRUM FITNESS H4/Budynek i sprzęt','Napis BRAXHORN','fit_braxhorn',B(1333.278,12.24,467.065),0,E,'led')
op('fit_studio_stary',SC,'wytnij',E,'tube',B(1328.0,10.95,466.5,1338.5,11.7,467.2)); op('fit_studio_nowy',SC,'wstaw','CENTRUM FITNESS H4/Budynek i sprzęt','Napis FITNESS STUDIO','fit_studio',B(1333.278,11.105,467.0),0,E,'tube')
op('fit_pletwy',SC,'wytnij',F+'Masonry_Front','black',B(1322,14.45,465.5,1344.5,15.6,468.5))
s=Siatka()
for x in (1323.712,1342.844): s.pudlo(x-.95-1333.278,0,-1.10,x+.95-1333.278,.14,1.10)
s.zapisz('fit_czapki'); op('fit_czapki',SC,'wstaw','CENTRUM FITNESS H4/Budynek i sprzęt','Czapki słupów wejścia','fit_czapki',B(1333.278,14.475,466.99),0,F+'Masonry_Front','black')
# ---------------- stacja paliw
SC='Mistrzowie_Stacja_Paliw'; Z='BRAXHORN_Z330/'; R='Stacja(Clone)/BRAXHORN_Z330'; W=Z+'Wiata • powłoka łukowa i mosiężne krawędzie'
napis('sta_braxhorn','BRAXHORN',.76,8.3,.05,.03); napis('sta_paliw','STACJA PALIW',.27,4.9,.03,.012)
op('sta_wiata_przod1',SC,'wytnij',W,'litgold',B(352.2,6.03,452.9,361.6,6.90,453.2)); op('sta_wiata_przod2',SC,'wytnij',W,'digits',B(354.2,5.60,452.9,359.6,5.95,453.2)); op('sta_wiata_tyl1',SC,'wytnij',W,'litgold',B(350.4,6.03,465.6,359.75,6.90,465.95)); op('sta_wiata_tyl2',SC,'wytnij',W,'digits',B(352.3,5.60,465.6,357.8,5.95,465.95))
op('sta_wiata_n1',SC,'wstaw',R,'Napis BRAXHORN przód','sta_braxhorn',B(356.892,6.075,453.087),0,W,'litgold'); op('sta_wiata_n2',SC,'wstaw',R,'Napis STACJA PALIW przód','sta_paliw',B(356.892,5.640,453.077),0,W,'digits')
op('sta_wiata_n3',SC,'wstaw',R,'Napis BRAXHORN tył','sta_braxhorn',B(355.052,6.075,465.757),180,W,'litgold'); op('sta_wiata_n4',SC,'wstaw',R,'Napis STACJA PALIW tył','sta_paliw',B(355.052,5.640,465.767),180,W,'digits')
D=Z+'Dach • AUTOMATYCZNA'; napis('sta_myjnia','MYJNIA',.44,4.05,.03,.02); napis('sta_autom','AUTOMATYCZNA',.17,4.1,.02,.012,.6)
op('sta_auto1',SC,'wytnij',D,'digits',B(341.0,4.85,470.7,345.5,5.40,470.95)); op('sta_auto2',SC,'wytnij',D,'litgold',B(341.0,4.60,470.7,345.5,4.84,470.95)); op('sta_auto_n1',SC,'wstaw',R,'Napis MYJNIA','sta_myjnia',B(343.22,4.89,470.86),0,D,'digits'); op('sta_auto_n2',SC,'wstaw',R,'Napis AUTOMATYCZNA','sta_autom',B(343.22,4.635,470.86),0,D,'litgold')
D=Z+'Dach • BEZDOTYKOWA'; napis('sta_bezdot','MYJNIA BEZDOTYKOWA',.44,9.6,.03,.02)
op('sta_bez',SC,'wytnij',D,'digits',B(349.9,4.48,470.7,361.2,5.0,470.95)); op('sta_bez_n',SC,'wstaw',R,'Napis MYJNIA BEZDOTYKOWA','sta_bezdot',B(355.54,4.52,470.85),0,D,'digits')
D=Z+'Pawilon • dach i markiza'; napis('sta_sklep','SKLEP',.46,3.1,.03,.02); napis('sta_kawa','KAWA',.46,3.0,.03,.02)
op('sta_paw',SC,'wytnij',D,'digits',B(366.6,4.5,470.3,378.9,5.1,470.6)); op('sta_paw_n1',SC,'wstaw',R,'Napis SKLEP','sta_sklep',B(368.4,4.57,470.49),0,D,'digits'); op('sta_paw_n2',SC,'wstaw',R,'Napis KAWA','sta_kawa',B(377.05,4.57,470.49),0,D,'digits')
napis('sta_p_brax','BRAXHORN',.24,2.15,.03,.03); napis('sta_p_paliw','STACJA PALIW',.13,1.75,.01,.012); napis('sta_p_myj','MYJNIA 24 H',.22,2.0,.02,.015); napis('sta_p_sklep','SKLEP + KAWA',.18,1.95,.02,.015)
for bok,PB,PC,z0,z1,zb,zc,zd,ze,yaw in(('p','Pylon • fundament i korpus','Cena ON • wjazd',450.4,450.65,450.606,450.612,450.60,450.59,0),('t','Cena ON • wjazd','Cena ON • tył',451.44,451.7,451.488,451.482,451.46,451.50,180)):
    P=Z+PB; C=Z+PC
    op('sta_pyl_%s1'%bok,SC,'wytnij',P,'litgold',B(376.9,5.95,z0,379.4,6.40,z1)); op('sta_pyl_%s2'%bok,SC,'wytnij',P,'digits',B(377.1,5.66,z0,379.2,5.87,z1)); op('sta_pyl_%s3'%bok,SC,'wytnij',C,'litgold',B(376.9,1.50,z0,379.4,1.90,z1)); op('sta_pyl_%s4'%bok,SC,'wytnij',C,'digits',B(376.9,.95,z0,379.4,1.30,z1))
    op('sta_pyl_%sn1'%bok,SC,'wstaw',R,'Napis pylonu BRAXHORN '+bok,'sta_p_brax',B(378.135,6.03,zb),yaw,P,'litgold'); op('sta_pyl_%sn2'%bok,SC,'wstaw',R,'Napis pylonu STACJA PALIW '+bok,'sta_p_paliw',B(378.135,5.70,zc),yaw,P,'digits'); op('sta_pyl_%sn3'%bok,SC,'wstaw',R,'Napis pylonu MYJNIA 24 H '+bok,'sta_p_myj',B(378.135,1.59,zd),yaw,C,'litgold'); op('sta_pyl_%sn4'%bok,SC,'wstaw',R,'Napis pylonu SKLEP KAWA '+bok,'sta_p_sklep',B(378.135,1.02,ze),yaw,C,'digits')
# ---------------- Arena 2: każdy napis to osobna bryła, więc wymiana jeden do jednego (podmien samo znajduje lico)
KROJ='BebasNeue'; SC='Mistrzowie_Arena_2'; Q='Arena 2 • Blender/'
napis('ar2_front','BRAXHORN',1.85,11.50,.125,.01); napis('ar2_wejscie','ARENA  2',1.50,8.15,.20,.01); napis('ar2_baner','ARENA  2',.60,2.94,.041,.01)
napis('ar2_klatka','BRAXHORN',.505,3.27,.036,.01); napis('ar2_sciana','BRAXHORN',.55,2.76,.034,.01); [napis('ar2_sektor%d'%i,'SEKTOR  0%d'%i,1.0,5.55,.064,.01) for i in (5,6,7,8)]
for a,b in [('BRAXHORN','ar2_front'),('ARENA  2.020','ar2_wejscie')]+[('ARENA  2'+x,'ar2_baner') for x in ('','.001','.002','.003','.014','.015')]+[('BRAXHORN.00%d'%i,'ar2_klatka') for i in (5,6,7,8)]+[('BRAXHORN.0%d'%i,'ar2_sciana') for i in (13,14,15,16)]+[('SEKTOR  0%d'%i,'ar2_sektor%d'%i) for i in (5,6,7,8)]:
    op('ar2_'+a.replace('  ','').replace(' ','').replace('.','_').lower(),SC,'podmien',Q+a,b)
KROJ='Montserrat-SemiBold'
# ---------------- przed siłownią: posągi byków mają być widoczne z ulicy
SC='Mistrzowie_Explore'; op('fit_palma1',SC,'przesun','V0597 Palma street_grass',B(13.4,0,0)); op('fit_palma2',SC,'przesun','V0598 Palma street_grass',B(5.6,0,0)); op('rafa_koral',SC,'przesunz','rafa 4/Kolonia | koral_thesea',B(258.86,0,727.09),-900)
open(CEL+'poprawki.txt','w').write('\n'.join(OP)+'\n'); print(len(OP),'poprawek')
