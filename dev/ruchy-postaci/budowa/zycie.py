import sys; sys.path[:0]=['/home/claude/work','/home/claude/brax/py']
from build import *; from nagr import gra as doGry; import pickle,json,scan
# nazwa|opis|dzial|nagranie|od|do|P petla, R raz, C chod w petli|zacisk L|zacisk P|komu
L='''MyjeZeby|Myje zęby|Dom|79_81|3.3|6.1|P|.2|.85|dom
Goli|Goli się|Dom|79_83|4.2|8.3|P|.2|.7|domM
Czesze|Czesze włosy|Dom|79_84|1.6|5.9|P|.3|.8|dom
MyjeSie|Myje się|Dom|79_90|2.0|8.0|P|.3|.4|dom
PoprawiaWlosy|Poprawia włosy|Dom|81_01|1.0|5.7|P|.2|.3|K
UbieraKurtke|Zakłada kurtkę|Dom|80_15|1.2|9.3|R|.5|.5|dom
ZakladaCzapke|Zakłada czapkę|Dom|80_22|1.0|8.0|R|.5|.5|domM
Kroi|Kroi na desce|Dom|80_32|2.9|10.8|P|.6|.85|kuchnia
Miesza|Miesza w misce|Dom|80_16|3.0|9.2|P|.6|.8|kuchnia
ParzyKawe|Parzy kawę|Dom|80_31|1.7|12.2|R|.5|.5|kuchnia
Odkurza|Odkurza|Dom|80_18|2.6|10.8|P|.3|.85|sprzata
Zamiata|Zamiata|Dom|13_23|11.0|27.0|P|.85|.85|sprzata
Mopuje|Mopuje podłogę|Dom|14_13|2.0|14.0|P|.85|.85|sprzata
MyjeSzybe|Myje szybę|Dom|13_20|3.5|16.5|P|.3|.5|sprzata
OgladaTV|Przełącza kanały pilotem|Dom|80_37|4.4|20.5|P|.5|.6|dom
TrzymaDziecko|Kołysze dziecko|Dom|79_89|1.0|6.6|P|.4|.4|K
Szyje|Szyje|Dom|79_05|1.7|6.6|P|.6|.7|K
WieszaObraz|Wiesza obraz|Dom|80_07|1.8|12.2|R|.5|.6|dom
MalujeSciane|Maluje ścianę|Dom|80_69|11.0|31.5|P|.3|.8|remont
GraPianino|Gra na pianinie|Dom|80_70|4.0|13.0|P|.25|.25|hobby
GraSkrzypce|Gra na skrzypcach|Dom|79_17|1.6|5.9|P|.7|.7|hobby
GraPerkusja|Gra na perkusji|Dom|79_18|1.5|5.9|P|.8|.8|hobby
JeObiad|Je widelcem|Jedzenie i picie|80_24|2.3|13.9|P|.6|.75|je
JeZupe|Je zupę|Jedzenie i picie|80_33|2.2|12.8|P|.5|.75|je
JeKanapke|Je kanapkę|Jedzenie i picie|79_15|1.2|6.4|P|.5|.6|je
PijeKawe|Popija gorącą kawę|Jedzenie i picie|79_41|1.8|8.0|P|.2|.75|je
PijeButelka|Pije z butelki|Jedzenie i picie|80_40|2.2|7.5|P|.3|.8|je
PijePali|Pije i pali papierosa|Jedzenie i picie|80_28|1.6|9.4|P|.7|.5|impreza
CzekaBus|Czeka na autobus|Ulica|40_10|18.0|48.0|P|.3|.3|kazdy
CzekaBus2|Czeka, ręka na biodrze|Ulica|40_11|19.0|45.0|P|.3|.4|kazdy
PiszeTelefon|Pisze na telefonie|Ulica|79_80|1.5|6.6|P|.7|.4|kazdy
RobiZdjecia|Robi zdjęcia telefonem|Ulica|79_78|1.3|9.3|P|.7|.7|turysta
Sluchawki|Zakłada słuchawki|Ulica|79_79|.9|6.6|R|.5|.5|mlody
Placi|Wyjmuje portfel i płaci|Ulica|80_06|1.3|7.3|R|.5|.6|kazdy
PodnosiZiemi|Kuca i podnosi coś z ziemi|Ulica|111_18|.65|3.95|R|.6|.6|kazdy
SchylaSie|Schyla się po coś|Ulica|69_73|2.05|4.3|R|.6|.6|kazdy
PodnosiKarton|Podnosi karton z ziemi|Praca|115_01|.3|3.75|R|.4|.4|fizyczna
OtwieraParasol|Otwiera parasol|Ulica|62_14|.2|5.4|R|.8|.8|turysta
OtwieraKarton|Otwiera karton|Praca|62_19|1.0|5.0|R|.5|.5|sklep
Walizka|Idzie z walizką|Ulica|70_06|3.4|7.0|C|.3|.95|podroz
Pcha|Pcha ciężką rzecz|Praca|81_05|3.0|10.2|C|.2|.2|fizyczna
OdganiaMuche|Odgania muchę|Ulica|79_88|1.3|6.2|R|.2|.2|kazdy
Rozciaga|Rozciąga się|Ulica|77_21|.4|10.6|R|.3|.3|sport
Zatrzymuje_sie|Zwalnia i staje|Ulica|16_33|.1|2.35|R|.3|.3|kazdy
ObracaSie|Obraca się w miejscu|Ulica|69_16|.3|9.2|R|.3|.3|kazdy
SkrecaL|Idzie i skręca w lewo|Ulica|69_24|.2|3.5|R|.3|.3|kazdy
SkrecaP|Idzie i skręca w prawo|Ulica|69_20|.1|4.4|R|.3|.3|kazdy
Opowiada|Opowiada z gestami|Ludzie razem|19_08|1.0|16.2|P|.25|.25|kazdy
Slucha|Słucha rozmówcy|Ludzie razem|18_08|1.6|9.2|P|.3|.3|kazdy
KlociSie|Kłóci się|Ludzie razem|80_48|2.0|8.2|P|.3|.3|kazdy
KlociSieChodzi|Kłóci się i chodzi|Ludzie razem|19_10|1.0|14.0|R|.3|.3|nerwowy
Pociesza|Kładzie ręce na ramionach|Ludzie razem|22_05|1.0|4.1|P|.2|.2|para
Masuje|Masuje ramiona|Ludzie razem|22_09|.1|4.4|P|.4|.4|para
SmiejeSie|Śmieje się|Emocje|79_70|1.0|5.6|R|.3|.3|kazdy
Placze|Płacze|Emocje|80_45|1.8|12.4|P|.3|.3|K
Marznie|Trzęsie się z zimna|Emocje|79_68|1.4|8.8|P|.6|.6|kazdy
SiedziZiemia|Siedzi na ziemi|Siedzenie|82_05|1.0|12.5|P|.3|.3|luz
SiedziZamyslony|Siedzi zamyślony na schodku|Siedzenie|13_04|23.9|26.7|P|.4|.5|luz
SiedziNogaNaNoge|Siedzi z nogą na nodze|Siedzenie|14_30|18.2|20.1|P|.3|.4|kazdy
SiedziStolek|Siedzi na niskim stołku|Siedzenie|14_27|3.7|8.8|P|.3|.3|impreza
Klucz|Dokręca kluczem|Praca|62_01|2.2|8.0|P|.4|.9|mechanik
Wkreca|Wkręca śrubokrętem|Praca|62_04|3.6|9.3|P|.5|.85|mechanik
Mlotek|Wbija młotkiem|Praca|62_07|2.2|7.4|P|.5|.95|mechanik
Piluje|Piłuje|Praca|62_03|3.4|10.0|P|.4|.95|mechanik
Kopie|Kopie łopatą|Praca|79_04|1.0|6.7|P|.9|.9|fizyczna
Grabi|Grabi liście|Praca|80_34|2.3|13.0|P|.9|.9|ogrod
Sadzi|Sadzi kwiaty|Praca|80_09|6.0|12.0|P|.4|.4|ogrod
PiszeTablica|Pisze na tablicy|Praca|79_31|1.0|4.0|P|.3|.7|uczy
Wyklada|Tłumaczy grupie|Praca|80_14|1.8|13.6|P|.3|.3|uczy
KierujeRuchem|Kieruje ruchem|Praca|13_26|1.2|21.0|P|.1|.1|policja
LowiRyby|Łowi ryby|Ulica|80_12|1.2|12.4|P|.8|.8|morze
Drabina|Wchodzi po drabinie|Praca|13_33|1.0|8.0|R|.8|.8|fizyczna
Wiosluje|Wiosłuje|Sport|79_95|1.0|9.0|P|.9|.9|morze
PodajeReke|Podaje rękę|Ludzie razem|79_06|.3|4.7|R|.3|.45|kazdy
IdzieZaRekeK|Idzie za rękę (ona)|Ludzie razem|20_02|0|1.9|C|.25|.5|paraK
IdzieZaRekeM|Idzie za rękę (on)|Ludzie razem|20_02|0|1.9|C|.5|.25|paraM
IdziePodRekeK|Idzie pod rękę (ona)|Ludzie razem|20_02|0|1.9|C|.25|.35|paraK
IdziePodRekeM|Idzie pod rękę (on)|Ludzie razem|20_02|0|1.9|C|.5|.25|paraM'''.split('\n')
HIPS=IX['Hips']
def reka(W,s,kier,prz): # ramie i przedramie w stalym kierunku wzgledem tulowia, z lekkim ruchem ciala
    g=1 if s=='Left' else -1; T=W[:,IX['Spine2']]; o=np.array([g*1.,0,0]); w=np.array([g*.34,-.94,.05]); w/=np.linalg.norm(w)
    def do(k):
        k=np.array([g*k[0],k[1],k[2]],float); k/=np.linalg.norm(k); return qmul(qbetween(w,k),qbetween(o,w))
    A=nlerp(np.broadcast_to(np.array([1.,0,0,0]),T.shape),T,.6); m=[(1,kier),(2,prz)]
    for j,k in((s+'Arm',kier),(s+'ForeArm',prz),(s+'Hand',prz)): W[:,IX[j]]=qmul(A,np.broadcast_to(do(k),A.shape))
def zwez(W,P,g,cel): # stopy blizej siebie: cala noga obrocona w biodrze, stopa zostaje plasko
    l,p=P[:,IX['LeftFoot']],P[:,IX['RightFoot']]; o=np.median(l-p,0); o[1]=0; d=np.linalg.norm(o); o/=d; sk=cel/d; sr=np.median((l+p)/2,0); dy=[]
    for s in('Left','Right'):
        h,f=P[:,IX[s+'UpLeg']],P[:,IX[s+'Foot']]; a=((f-sr)@o); v=f-h; t=v+np.outer(a*(sk-1),o); n=np.linalg.norm(v,axis=1); b=np.sqrt(np.maximum(.05,n**2-t[:,0]**2-t[:,2]**2)); t[:,1]=-b; dy.append(b+v[:,1])
        r=np.stack([qbetween(x/np.linalg.norm(x),y/np.linalg.norm(y)) for x,y in zip(v,t)])
        for j in('UpLeg','Leg'): W[:,IX[s+j]]=qmul(r,W[:,IX[s+j]])
        fz=qrot(W[:,IX[s+'Foot']],np.broadcast_to(np.array([0,0,1.]),(len(W),3))); wy=np.arctan2(fz[:,0],fz[:,2]); m=np.median(wy); c=np.clip(m,-.3,.3)-m; W[:,IX[s+'Foot']]=qmul(qax(1,np.array(c)),W[:,IX[s+'Foot']]); W[:,IX[s+'ToeBase']]=qmul(qax(1,np.array(c)),W[:,IX[s+'ToeBase']])
    return float(np.median(np.mean(dy,0)))
def para(W,hip,a,b,fps,ruch=False): # najlepszy poczatek i koniec petli
    n=b-a; F=W[a:b,[0,2,3,5,7,8,11,12,15,16,19,20][:12]]; H=hip[a:b]*(np.array([0,1,0]) if ruch else 1); st=max(1,int(fps/30)); q=F[::st]; h=H[::st]; m=len(q); k=max(2,int(m*(.4 if ruch else .3))); v=np.gradient(q,axis=0); best=(1e9,0,m-1)
    for i in range(0,k):
        for j in range(m-k,m):
            d=np.degrees(2*np.arccos(np.clip(np.abs((q[i]*q[j]).sum(-1)),0,1))); s=np.sign((q[i]*q[j]).sum(-1))[:,None]; e=d.mean()+.35*d.max()+90*np.linalg.norm(h[i]-h[j])+260*np.abs(v[i]-v[j]*s).mean()+(8 if ruch else 26)*(1-(j-i)/m)
            if e<best[0]: best=(e,i,j)
    return a+best[1]*st,a+best[2]*st,best[0]
WASKO=dict(MyjeZeby=.27,Goli=.29,Czesze=.26,Szyje=.24,GraSkrzypce=.3,GraPerkusja=.4,JeKanapke=.28,PijeKawe=.27,PiszeTelefon=.26,RobiZdjecia=.32,PiszeTablica=.33,PodajeReke=.3)
RECE=dict(IdzieZaRekeK=[('Right',(.36,-.93,.06),(.42,-.88,.2))],IdzieZaRekeM=[('Left',(.36,-.93,.04),(.42,-.88,.16))],IdziePodRekeM=[('Left',(.3,-.95,.1),(-.35,.12,.93))],IdziePodRekeK=[('Right',(.42,-.88,.22),(.25,.05,.97))])
wyn=[]; INFO=[]; PING={'SiedziNogaNaNoge','SiedziZamyslony','Masuje','Pociesza','Slucha'}
for l in L:
    n,o,d,c,t0,t1,typ,zl,zp,kto=l.split('|'); fps=rate(c); a,b=int(float(t0)*fps),int(float(t1)*fps); W,hip,_=prep(c,0,10**9); b=min(b,len(W)-2); e=0
    if typ=='P': a,b,e=para(W,hip,a,b,fps)
    if typ=='C': a,b,e=para(W,hip,a,b,fps,True)
    r=action(c,a,b)
    if n in PING: # spokojna poza: tam i z powrotem, bez szwu
        r=dict(r,L=np.concatenate([r['L'],r['L'][-2::-1]]),hip=np.concatenate([r['hip'],r['hip'][-2::-1]]),C=np.concatenate([r['C'],r['C'][-2::-1]]),T=r['T']*2*{'SiedziNogaNaNoge':2.6,'SiedziZamyslony':2.,'Pociesza':1.6,'Masuje':1.2}.get(n,1.2))
    W0,P0=fk(r['L'],r['hip']); zm=0
    if typ=='P': # przodem: sredni kierunek bioder
        q0=W0[:,0]; f=np.stack([2*(q0[:,1]*q0[:,3]+q0[:,0]*q0[:,2]),1-2*(q0[:,1]**2+q0[:,2]**2)],1).mean(0); y=-np.arctan2(f[0],f[1])
        if abs(y)>.07: W0=qmul(qax(1,np.array(y)),W0); r['hip']=np.stack([qrot(qax(1,np.array(y)),v) for v in r['hip']]); zm=1; r['L']=toLocal(W0); W0,P0=fk(r['L'],r['hip'])
    ds=np.linalg.norm(np.median(P0[:,IX['LeftFoot']]-P0[:,IX['RightFoot']],0)[[0,2]])
    if n in WASKO: up=zwez(W0,P0,None,WASKO[n]); r['hip']=r['hip']+np.array([0,up,0]); zm=1
    if n in RECE: 
        for s_,k_,p_ in RECE[n]: reka(W0,s_,k_,p_)
        zm=1
    if zm: r['L']=toLocal(W0)
    g=doGry(r,0.); q=g['q'].astype(float)
    # zacisk dloni osobno
    W1,_=fk(r['L'],r['hip']); i=0
    for s,z in(('Left',float(zl)),('Right',float(zp))):
        gz=1 if s=='Left' else -1
        for f in range(5):
            for k in(1,2,3):
                kat=(.16+1.25*z)*k*(1 if f else .3); h=W1[:,IX[s+'Hand']]; x=qmul(h,np.broadcast_to(qax(2,np.array(-gz*kat)),h.shape)); 
                if f==0: x=qmul(h,qmul(np.broadcast_to(qax(1,np.array(-gz*.35*(1+z))),h.shape),np.broadcast_to(qax(2,np.array(-gz*kat)),h.shape)))
                q[:,22+i]=x[:,[1,2,3,0]]; i+=1
    g['q']=q.astype(np.float32); wyn.append(dict(nazwa=o,slot=n,d=d,typ=typ,kto=kto,take=c,**g)); INFO.append(f"{n}:{(b-a)/fps:.1f}s"+(f"/{e:.0f}" if typ=='P' else typ))
pickle.dump(wyn,open('/home/claude/brax/zycie.pkl','wb')); print(len(wyn),' '.join(INFO))
