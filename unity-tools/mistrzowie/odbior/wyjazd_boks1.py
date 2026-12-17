"""Niezależny test 2D BOKS1. Python 3 + NumPy. Na stdout wypisuje tylko JSON.

python wyjazd.py
python wyjazd.py --lot 17-old --car Revuelto
python wyjazd.py --car K6
python wyjazd.py --car K6 --shift .15
python wyjazd.py --car K6 --lot 18
python wyjazd.py --lot-width 17 --depth 5.6 --pitch 3.10 --left-start 2 --left-count 8 --right-start 8.2 --right-count 6
python wyjazd.py --length 4.95 --width 2.26823935 --radius 4.5 --overhang 1.2
"""
import argparse, json, math, numpy as np

cli=argparse.ArgumentParser(description=__doc__,formatter_class=argparse.RawDescriptionHelpFormatter)
cli.add_argument('--car',choices=['Mustang','Revuelto','Challenger','K6'],default='Mustang')
cli.add_argument('--lot',choices=['17','17-old','18'],default='17',help='profil parkingu (17, 17-old, 18)')
for key,default,about in [
    ('length',None,'długość auta'),('width',None,'szerokość łącznie z lusterkami'),
    ('radius',4.5,'promień toru środka tylnej osi'),('overhang',1.2,'tylny zwis'),
    ('shift',0,'przesunięcie wszystkich aut od środka kopert ku alejce'),
    ('step',.01,'maksymalny odstęp próbek wzdłuż toru tylnej osi')]:
    cli.add_argument('--'+key,type=float,default=default,help=about+' [m]')
for name,desc in [('lot-width','szerokość parkingu'),('depth','głębokość stanowiska'),
                  ('pitch','rozstaw linii'),('left-start','pierwsza linia po lewej od ulicy'),
                  ('right-start','pierwsza linia po prawej od ulicy')]:
    cli.add_argument('--'+name,type=float,help=desc+' [m]')
cli.add_argument('--left-count',type=int,help='liczba stanowisk po lewej')
cli.add_argument('--right-count',type=int,help='liczba stanowisk po prawej')
args=cli.parse_args()
K=2.33/1.8; W=args.lot_width if args.lot_width is not None else (18 if args.lot=='18' else 17); D=30.46867; CURB=.12/K; ENTRY=W-8/K; HALF=3/K
L,WIDTH={'Mustang':(4.61,1.95003),'Revuelto':(4.95,2.26823935),'Challenger':(5.,2.20694),'K6':(5.39,2.56)}[args.car]
if args.length is not None:L=args.length
if args.width is not None:WIDTH=args.width
OVER=args.overhang; R=args.radius; a=L/2; b=WIDTH/2; c=a-OVER
if not (0<OVER<L and 0<WIDTH and R>0 and .0001<=args.step<=.1 and 0<=args.shift<2):cli.error('Błędne parametry')
depth,pitch,nL,nP,yL,ystart={'17':(5.6,3.10,8,6,2.,8.2),'17-old':(5.5,3.5,7,5,1.75,8.75),'18':(5.90,4.,6,4,1.75,9.75)}[args.lot]
if args.depth is not None:depth=args.depth
if args.pitch is not None:pitch=args.pitch
if args.left_count is not None:nL=args.left_count
if args.right_count is not None:nP=args.right_count
if args.left_start is not None:yL=args.left_start
if args.right_start is not None:ystart=args.right_start
if not (0<depth<W*.5 and W>11.64/K and pitch>.1/K and nL>0 and nP>0 and min(yL,ystart)>=CURB
        and max(yL+nL*pitch,ystart+nP*pitch)<D-CURB and L<7 and args.shift<depth/2):
    cli.error('Niepoprawna geometria parkingu albo auto dłuższe od wyjazdu')
sign=(W-11.6/K,.8/K,.04/K)
X=depth/2+args.shift
PARK={**{f'L{k+1}':(X,yL+pitch*(k+.5),1) for k in range(nL)},
      **{f'P{k+1}':(W-X,ystart+pitch*(k+.5),-1) for k in range(nP)}}
# Gdy przód dochodzi do ulicy, całe auto jest już w korytarzu zjazdu.
END=-7+(L-OVER)
# Dla każdego punktu obrysu V/Vosi <= hypot(R + b, najdłuższy zwis od tylnej osi)/R.
# W przedziale między próbkami najbliższa próbka jest oddalona o najwyżej krok/2.
ERROR=.5*args.step*math.hypot(R+b,max(OVER,L-OVER))/R

def obstacles(key):
    rows=[];names=[]
    def box(name,x,y,X,Y):
        names.append(name);rows.append(((x+X)*.5,(y+Y)*.5,(X-x)*.5,(Y-y)*.5))
    box('krawężnik lewy',0,0,CURB,D);box('granica prawa z zapasem',W-CURB,0,W,D)
    box('krawężnik tylny',0,D-CURB,W,D)
    box('lewy brzeg zjazdu',-10,-7,ENTRY-HALF,CURB)
    box('prawy brzeg zjazdu',ENTRY+HALF,-7,W+10,CURB)
    for name,(x,y,d) in PARK.items():
        if name!=key:
            rows.append((x,y,a,b));names.append(name)
    return np.array(rows).T,names+['słupek P']

def sample(key,params,step):
    x,y,d=PARK[key];x-=c*d
    ang=0 if d>0 else -math.pi
    lane,out,ye=params
    ds=out-lane
    if abs(ds)>2*R:return None
    beta=math.acos(1-abs(ds)/(2*R))
    A=(lane-d*R-x)*d
    B=y-R-ye-2*R*math.sin(beta)
    T=ye-END
    if min(A,B,T)<-1.e-7:return None
    k=math.copysign(1/R,ds)
    segments=[(A,0),(math.pi/2*R,-d/R),(B,0),(beta*R,k),(beta*R,-k),(T,0)]
    v=[np.array([[x,y,ang]])]; path=[];sums=[np.array([0.])]
    for length,kappa in segments:
        if length<1e-8:continue
        s=np.linspace(0,length,math.ceil(length/step)+1)[1:]
        u=ang+kappa*s
        if kappa:
            xx=x+(np.sin(u)-math.sin(ang))/kappa; yy=y+(math.cos(ang)-np.cos(u))/kappa
        else:xx=x+s*math.cos(ang);yy=y+s*math.sin(ang)
        v.append(np.stack((xx,yy,u),-1))
        sums.append(s+sums[-1][-1])
        x,y,ang=xx[-1],yy[-1],u[-1]
        path.append([round(length,8),round(kappa,10)])
    assert abs(x-out)<1.e-6 and abs(y-END)<1.e-6 and abs(ang+math.pi/2)<1.e-6
    return np.concatenate(v).T,path,np.concatenate(sums)

def clear(p,obs):
    # SAT. Największa dodatnia szczelina na osiach obu prostokątów jest dolną granicą odległości.
    x,y,h=p
    u=np.cos(h);v=np.sin(h);x=x+c*u;y=y+c*v
    dx=x-sign[0];dy=y-sign[1]
    pole=np.hypot(np.maximum(0,np.abs(u*dx+v*dy)-a),np.maximum(0,np.abs(u*dy-v*dx)-b))-sign[2]
    X,Y,A,B=obs[:,:,None];dx=x-X;dy=y-Y;U=np.abs(u);V=np.abs(v)
    sep=np.maximum(np.maximum(np.abs(dx)-a*U-b*V-A,np.abs(dy)-a*V-b*U-B),
        np.maximum(np.abs(u*dx+v*dy)-a-A*U-B*V,np.abs(u*dy-v*dx)-b-A*V-B*U))
    return np.vstack((sep,pole))

def search(key,obs):
    # Od pierwszeństwa dla środka zjazdu do odchylenia o 55 cm.
    # Ruch przodem, ewentualna zmiana skrętu po zatrzymaniu.
    best=-1e9;pick=None
    for out in [ENTRY,ENTRY-.25,ENTRY-.45,ENTRY-.55,ENTRY+.15,ENTRY+.30]:
        for lane in [out]+[W/2+t for t in (0,.3,-.3,.6,-.6,.9,1.2,1.5)]:
            for ye in ([END] if out==lane else (4,3.5,3,2.5,2,1.5,1,.5,0,-.5,-1)):
                params=(lane,out,ye)
                coarse=sample(key,params,.16)
                if coarse is None:continue
                sep=clear(coarse[0],obs)
                # Optymalizuj po wyjeździe z pierwszych 40 cm, bo tył auta na postoju
                # jest zwykle najbliższym punktem niezależnie od wyboru dalszego łuku.
                sc=sep[:,coarse[2]>.40].min()
                if sc>best:best=sc;pick=params
                if sc>.35:return pick
    return pick

def floor6(x):return math.floor(x*1e6)/1e6
report=dict(auto=args.car,dlugosc_m=L,szerokosc_obrysu_m=WIDTH,parking_m=[W,D],profil=args.lot,pierwsza_linia_m=[yL,ystart],ostatnia_linia_m=[round(yL+nL*pitch,6),round(ystart+nP*pitch,6)],rzedy=[nL,nP],alejka_m=round(W-2*depth,6),bez_linii_m=round(pitch-.1/K,8),
            skala_miasta=K,kraweznik_m=CURB,zjazd_x=[ENTRY-HALF,ENTRY+HALF],
            slupek_x_y_r=sign,koperta_m=[pitch,depth],przesuniecie_ku_alejce_m=args.shift,
            promien_tylnej_osi_m=R,tylny_zwis_m=OVER,krok_m=args.step,
            limit_bledu_m=math.ceil(ERROR*1e6)/1e6,
            osie='X od zewnętrznego boku do działki. Y od ulicy w głąb. Kąt od +X w stronę +Y.',
            tor='Start [x, y, kąt w radianach] środka tylnej osi. Kolejne odcinki [długość osi w m, krzywizna w 1/m]. Dopuszczalna zmiana skrętu po zatrzymaniu.',
            zalozenia=[
              'Dla każdej próby wszystkie pozostałe miejsca zajmują identyczne auta. Wszystkie stoją tyłem do krawędzi.',
              'Pełna szerokość wskazanego obrysu obowiązuje na całej długości auta. Słupek jest kołem. Krawężniki są nieprzejezdne. Po prawej stronie dodano taki sam zapas jak przy lewym krawężniku.',
              'Promień tylnej osi i zwis są parametrami modelu niskiej prędkości. Brak potwierdzenia ich wartości w kontrolerze samochodu.',
              'Ograniczenie SAT na 4 znormalizowanych osiach i odległość od słupka. Między próbkami odjęto pół kroku pomnożone przez maksymalną prędkość narożnika względem tylnej osi.',
              'Przód auta dochodzi do y=-7 m, całe auto w zjeździe. Test nie obejmuje włączania do ruchu za tą linią.'],
            liczba_miejsc=len(PARK),pozostale_zajete=len(PARK)-1)
initial={}
for key,(x,y,d) in PARK.items():
    obs,names=obstacles(key)
    sep=clear(np.array([[x-c*d],[y],[0 if d>0 else -math.pi]]),obs)
    if sep.min()<=0: initial[key]=[names[sep.argmin()],floor6(sep.min())]
report['kolizje_przed_startem']=initial
results={}
if not initial:
    for key in PARK:
        obs,names=obstacles(key); pick=search(key,obs)
        if not pick:
            results[key]={'ok':False};continue
        p,path,s=sample(key,pick,args.step)
        sep=clear(p,obs)
        idx=np.unravel_index(sep.argmin(),sep.shape)
        results[key]=dict(ok=bool(sep.min()>ERROR and abs(p[1,-1]-END)<.00001 and abs(p[0,-1]-ENTRY)+b<HALF),start=p[:,0].tolist(),koniec=p[:,-1].tolist(),
                          odcinki=path,probki=len(s),dlugosc_toru_m=round(s[-1],5),
                          minimum_w_probkach_m=floor6(sep.min()),najblizej=names[idx[0]],
                          min_ciagly_m=floor6(sep.min()-ERROR),
                          min_do_aut_m=floor6(sep[5:-1].min()-ERROR),
                          min_do_slupka_m=floor6(sep[-1].min()-ERROR),
                          min_do_brzegow_zjazdu_m=floor6(sep[3:5].min()-ERROR))
report['tory']=results
report['potwierdzone']=sum(row['ok'] for row in results.values())
report['probki_razem']=sum(row.get('probki',0)for row in results.values())
report['ok']=report['potwierdzone']==len(PARK)
if report['ok']:
    for name in ('minimum_w_probkach_m','min_ciagly_m','min_do_aut_m','min_do_slupka_m','min_do_brzegow_zjazdu_m'):
        report[name]=min(row[name]for row in results.values())
print(json.dumps(report,ensure_ascii=False,indent=2,allow_nan=False))
