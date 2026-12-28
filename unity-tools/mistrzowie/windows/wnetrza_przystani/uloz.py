# UKŁAD WNĘTRZ PRZYSTANI (metry wyspy). Zapisuje wnetrza.txt dla Unity: R;model;x;y;z;obrót;pochylenie;skala;bryła(0/1);zasięg  |  U;budynek;materiały;pudło  |  L;x;y;z;moc;zasięg  |  O;…  osoby
import json,math,numpy as np
D=json.load(open('/home/claude/ph/katalog.json')); rg=np.random.default_rng(12); W=[]; T=np.load('/tmp/ter_nowy.npy')
def zie(x,z): return float(T[int(round((z+1024)*2)),int(round((x+1024)*2))])
def P(n,x,y,z,yaw=0.,s=1.,br=0,pi=0.,zas=0.,los=0.):
    if n not in D: raise Exception('nie ma '+n)
    r=max(D[n][1:]); zas=zas or min(120.,14.+r*s*70.); W.append(('R',n,x,y,z,(yaw+float(rg.uniform(-los,los)))%360,pi,s,br,zas))
def rzad(lista,x0,x1,y,z,yaw=180.,odst=1.12,rz=1,dz=.13,los=7.,s=1.):
    # lista: [(model, ile)] układana od lewej, równo na całą długość
    m=[n for n,i in lista for _ in range(i)]; sz=[D[n][1]*s*odst for n in m]; wol=(x1-x0)-sum(sz); od=wol/max(1,len(m)); x=x0+od/2
    for n,w in zip(m,sz):
        for r in range(rz): P(n,x+w/2+float(rg.normal(0,.006)),y,z+(r-(rz-1)/2)*dz+float(rg.normal(0,.006)),yaw,s,los=los)
        x+=w+od
def usun(b,mat,pud): W.append(('U',b,','.join(mat))+pud)
def lampa(x,y,z,moc,zas): W.append(('L',x,y,z,moc,zas))
KOL=['turkus','bialy','zolty','limonka','pomarancz','czern_mat','czerwony','but_nieb']
# ---------------- KASA BILETOWA ----------------
F=4.32; usun('kasa',KOL,(32.3,4.3,-284.2,37.1,6.36,-283.6)); usun('kasa',['lisc_dom'],(38.5,4.5,-285.2,40.3,5.5,-283.6)); a,b,z=32.52,34.28,-283.87
rzad([('kapelusz',4)],a,b,5.903,z); rzad([('lornetka',5),('aparat',3)],a,b,5.407,z-.04); rzad([('kubek',11)],a,b,4.912,z,rz=2,dz=.12,los=30); rzad([('stos_koszulek_czarna',2),('stos_koszulek_oliwka',2),('stos_koszulek_biala',1)],a,b,4.418,z,los=3)
a,b=35.12,36.88; rzad([('ksiazki',2),('kompas',2),('kon',2),('slon',3)],a,b,5.903,z,los=10); rzad([('woda',15)],a,b,5.407,z,rz=3,dz=.085,los=180); rzad([('termos',5),('latarka',4)],a,b,4.912,z,los=12); rzad([('stos_koszulek_piasek',2),('stos_koszulek_czarna',1),('recznik_zielony',2)],a,b,4.418,z,los=3)
P('kosz_plaski',33.0,6.398,z,20); P('lampion',34.0,6.398,z,40); P('karton',35.6,6.398,z,12,.85); P('muszla',36.5,6.398,z,200,1.6)
P('kasa_fiskalna',34.62,5.10,-287.28,0,.78,0); P('radio_morskie',33.36,5.10,-287.30,14,.8); P('stojak_ulotek',36.42,5.385,-288.46,180,.62); P('ulotki_stos',34.0,5.39,-288.55,180); P('podkladka',35.85,5.10,-287.25,25); P('kubek',36.0,5.10,-287.5,300); P('woda',33.75,5.385,-288.35,0)
P('zegar',37.05,6.62,-283.62,180,1.25); P('gasnica',37.75,F,-288.15,0,1.); P('pachira',39.5,4.74,-284.4,130,.9,zas=60); P('plakat_4',32.12,6.05,-284.45,90); P('plakat_1',32.12,6.05,-287.65,90); P('plakat_2',39.86,6.05,-287.55,270); P('kosz',38.62,5.22,-283.92,0); P('kwiatek',39.05,5.22,-283.92,70); P('cennik',37.2,6.02,-288.64,180,.80,zas=70); P('apteczka',38.55,5.33,-283.9,0,.7) if False else None
g=lambda x,z:zie(x,z)
P('kreda_program',36.9,g(36.9,-291.6),-291.6,172,1.,1,zas=70); P('karton',32.45,F,-287.75,30,1.,0); P('karton',32.40,F+.34,-287.72,8,.8); P('kolo',31.86,6.05,-287.6,270,1.,0,zas=90); P('lawka',30.4,g(30.4,-286.2),-286.2,270,1.,1,zas=80); P('donica_dluga',30.5,g(30.5,-288.2),-288.2,90,1.,1); P('kalatea',30.5,g(30.5,-288.2)+.38,-287.95,40,.8); P('anturium',30.5,g(30.5,-288.2)+.38,-288.5,200,.7)
lampa(35.0,6.0,-286.1,1.1,7.5); lampa(38.0,6.0,-285.6,.8,6.)
W.append(('O','hotel_obsluga_cf969232',1.68,'kasa',34.65,F,-286.15,180,'Kasa,StoiK3,MowiGosc,Laptop','WitaKlienta','ChodSklep',34.5,-284.65,0)) 
# ---------------- BUDYNEK POWITALNY ----------------
F=4.42; b_='budynek_powitalny'; usun(b_,KOL+['lina'],(-20.1,4.45,-272.4,4.3,6.45,-271.4))
for x in (-19,-15,-1,3): usun(b_,['deska','drewno'],(x-1.1,4.40,-271.9,x+1.1,5.46,-271.42))
usun(b_,['lisc_dom'],(-21,4.5,-283.4,5,5.8,-277)); 
for x,z in ((-20.1,-282.6),(-20.1,-277.8),(4.1,-282.6),(4.1,-277.8)): P('pachira',x,4.92,z,float(rg.uniform(0,360)),1.15,zas=90)
# regały za ladą
z=-272.07; a,b=-12.16,-10.24; rzad([('wazon_1',2),('wazon_mosiezny',1),('wazon_2',3),('wazon_1',2)],a,b,6.002,z); rzad([('slon',5),('kon',4)],a,b,5.508,z,los=12); rzad([('lornetka',4),('aparat',4)],a,b,5.012,z-.03); rzad([('recznik_bialy',2),('recznik_zielony',2)],a,b,4.517,z,los=2); rzad([('recznik_bialy',2),('recznik_zielony',2)],a,b,4.63,z,los=2); P('plaszczka',-11.7,6.497,z,190,.8); P('lampion',-10.7,6.497,z,20)
a,b=-5.76,-3.84; rzad([('kapelusz',4)],a,b,6.002,z); rzad([('kubek',12)],a,b,5.508,z,rz=2,dz=.12,los=30); rzad([('woda',16)],a,b,5.012,z,rz=3,dz=.085,los=180); rzad([('stos_koszulek_czarna',2),('stos_koszulek_oliwka',2),('stos_koszulek_piasek',1)],a,b,4.517,z,los=3); P('rekin',-5.2,6.497,z,170,.75); P('kosz',-4.3,6.497,z,20)
# lada
y=5.475; P('stojak_ulotek',-11.85,y,-275.95,180,.85); P('kasa_fiskalna',-4.4,y,-275.72,0,.85); P('kwiatek',-12.05,y,-275.6,30,1.3); P('ulotki_stos',-8.0,y,-276.05,180); P('podkladka',-6.6,y,-275.7,10); P('kubek',-9.0,y,-275.6,60); P('banany',-7.2,y,-275.85,30) if False else None; P('miska',-7.0,y,-276.0,0); 
for dx,dz in ((-.06,0),(.05,.04),(0,-.06),(.02,.02)): P('limonka',-7.0+dx,y+.035+(.04 if dx==.02 else 0),-276.0+dz,float(rg.uniform(0,360)))
# stoły wystawowe pod oknami
tz=-271.92; top=F+.832; dol=F+.232
for x in (-19.,-15.,-1.,3.): P('lada_wystawowa',x,F,tz,180,1.,1)
x=-19.; rzad([('stos_koszulek_czarna',2),('stos_koszulek_biala',2),('stos_koszulek_oliwka',2)],x-.9,x+.9,top,tz-.20,los=3); rzad([('stos_koszulek_piasek',2),('stos_koszulek_czarna',2),('stos_koszulek_biala',2)],x-.9,x+.9,top,tz+.18,los=3); rzad([('karton',3)],x-.8,x+.8,dol,tz)
x=-15.; rzad([('kapelusz',5)],x-.92,x+.92,top,tz-.2,los=14); rzad([('kosz_plaski',2),('kosz',2)],x-.9,x+.9,top,tz+.18); rzad([('recznik_zielony',2),('recznik_bialy',2)],x-.8,x+.8,dol,tz-.1,los=2); rzad([('recznik_szary',4)],x-.8,x+.8,dol,tz+.12,los=2)
for k in range(7): P('muszla',x-.60+.09*(k%4)+.02*k,top+.05+.02*(k//4),tz+.12+.09*(k//4),float(rg.uniform(0,360)))
x=-1.; rzad([('kubek',12)],x-.9,x+.9,top,tz-.24,rz=2,dz=.13,los=40); rzad([('talerz',3),('miska',3)],x-.9,x+.9,top,tz+.16,los=30); rzad([('ksiazki',5)],x-.8,x+.8,dol,tz)
x=3.; rzad([('slon',4),('kon',4)],x-.85,x+.85,top,tz-.25,los=16,s=1.25); rzad([('wazon_2',2),('wazon_1',2),('wazon_mosiezny',2)],x-.85,x+.85,top,tz+.16); rzad([('kosz',4)],x-.8,x+.8,dol,tz)
# makieta wyspy na środku i goście dookoła
P('makieta',-8.,F,-280.7,180,1.,1,zas=110)
P('wieloryb',-13.0,F,-283.3,205,1.15,1,zas=110); P('kufer',-2.9,F,-283.5,150,1.,1); P('ukulele',-2.45,F+.62,-283.55,120,1.,0,pi=70)
# narożnik z fotelami, kawa
P('fotel',-20.7,F,-274.6,60,1.,1); P('fotel',-20.5,F,-276.4,110,1.,1); P('stolik_boczny',-20.9,F,-275.5,90,1.,1); P('filizanki',-20.9,F+.551,-275.5,40); P('wozek_kawowy',4.7,F,-275.9,270,1.,1,zas=90); P('kwiat_1',-21.1,F,-271.95,20,1.25,1,zas=80); P('kwiat_1',5.2,F,-271.95,200,1.25,1,zas=80); P('kwiat_2',-13.0,F,-275.75,40,1.15,1,zas=70); P('kwiat_2',-3.0,F,-275.75,260,1.15,1,zas=70)
P('poduszki',-17.4,4.90,-281.65,0,.85); P('poduszki',-16.3,4.90,-278.75,180,.85); P('poduszki',1.0,4.90,-281.65,0,.85); P('poduszki',2.0,4.90,-278.75,180,.85); P('walizki',-15.2,F,-283.2,20,1.,1); P('walizka',.0,F,-283.2,330,1.,1)
P('filizanki',-17.0,4.86,-280.3,0); P('ksiazki',-17.3,4.86,-280.0,10,.8) ; P('ulotki_stos',1.1,4.86,-280.2,200)
for i,(x,z,ya) in enumerate(((5.81,-275.1,270),(5.81,-276.35,270),(5.81,-279.6,270),(5.81,-280.85,270),(-18.0,-271.36,180),(-16.7,-271.36,180),(.8,-271.36,180),(2.1,-271.36,180))): P('plakat_%d'%(i%6+1),x,6.15,z,ya,zas=75)
P('kreda_program',-5.2,F,-284.2,176,1.,1,zas=80); P('gasnica',-13.75,F,-271.55,180); P('zegar',-8.0,7.55,-271.36,180,1.6) 
for x in (-15.6,-8.,-.4): lampa(x,6.6,-277.7,1.5,10.)
lampa(-8.,6.3,-273.6,1.1,7.); lampa(-17.,6.2,-272.9,.8,6.); lampa(1.,6.2,-272.9,.8,6.)
W+= [('O','doradczyni_6793f1b2',1.72,'recepcja',-9.6,F,-274.65,180,'Laptop,Stoi3,Mowi5','WitaKlienta','ChodSklep',-11.2,-272.75,0,-8.6,-274.7,180),('O','biuro_592f7e58',1.80,'recepcja',-6.2,F,-274.65,180,'Stoi5,Telefon,Kasa','WitaKlienta','Chod1',-4.8,-272.8,0,-4.5,-274.6,180),
 ('O','plazowicz_fd5367ad',1.82,'gosc',-9.95,F,-280.5,90,'Oglada,Pokazuje,Mowi2','','Chod1',-7.9,-278.95,180,-18.0,-272.9,0),('O','fitness_c14fe9ef',1.70,'gosc',-6.05,F,-280.3,270,'Oglada,MowiK1,StoiK2','','ChodK2',.8,-273.0,0),('O','mlody_mieszkaniec_be2e3b1f',1.78,'gosc',-19.2,F,-272.85,0,'Polki,Oglada',''),('O','ms_female_adult_05',1.68,'gosc',2.6,F,-272.85,0,'Polki,Oglada','')]
# ---------------- WYPOŻYCZALNIA JEEPÓW ----------------
F=4.52; b_='wypozyczalnia_jeepow'; usun(b_,KOL,(117.3,4.55,-263.35,119.5,6.5,-262.92)); usun(b_,['lisc_dom'],(107,4.8,-271.6,137.2,5.8,-269.8)); z=-263.12; a,b=117.44,119.36
rzad([('kapelusz',5)],a,b,6.102,z); rzad([('termos',5),('woda',7)],a,b,5.608,z,los=20); rzad([('apteczka',2),('latarka',3),('szperacz',2)],a,b,5.113,z,los=8); rzad([('kalosze',5)],a,b,4.617,z,los=5); P('karton',117.8,6.597,z,10); P('kosz',118.6,6.597,z,40); P('megafon',119.1,6.597+.08,z,200)
for x,zz in ((108.,-270.6),(136.,-270.6)): P('pachira',x,4.98,zz,float(rg.uniform(0,360)),1.1,zas=90)
y=5.44; P('skrzynka_narzedzi',113.85,y,-263.25,170,1.); P('rekawice',114.4,y,-263.35,200); P('plyn',115.75,y,-263.1,150); P('boombox',115.2,y,-263.08,176,.85); P('latarka',114.75,y,-263.45,60)
for i in range(5): P('opona',108.0+.02*i,F+.09+.17*i,-264.9,30*i,1.25,0,pi=90)
P('beczka',-999,0,0) if False else None
for i in range(4): P('opona',109.6+.72*i,F+.375,-263.86 if False else -264.35,180+float(rg.uniform(-4,4)),1.25,0,pi=-9)
P('szafka_narzedzi',112.6,F,-263.35,180,1.25,1); P('wozek_narzedzi',110.6,F,-266.2,75,1.,1); P('agregat',108.0,F,-267.0,90,1.,1)
for i in range(5): P('kanister',120.15+.40*i if i<3 else 120.35+.4*(i-3),F+(0 if i<3 else .0),-263.2 if i<3 else -263.45,180+float(rg.uniform(-8,8)))
P('skrzynia',122.9,F,-263.35,90,1.,1); P('skrzynia',122.95,F+.455,-263.35,97,1.); P('skrzynka',123.0,F+.92,-263.35,4,1.); P('gasnica',127.5,F,-263.15,180); P('kolo',126.0,7.35,-262.93,180) if False else None
P('kasa_fiskalna',132.4,5.575,-266.35,0,.8); P('stojak_ulotek',128.3,5.575,-266.55,180,.8); P('podkladka',131.0,5.575,-266.4,20); P('notesy',130.2,5.575,-266.45,10,.6); P('kwiatek',133.0,5.575,-266.6,50,1.3); P('kubek',129.2,5.575,-266.2,20)
P('mapa_scienna',136.58,6.35,-267.0,270,.86,zas=90); P('plakat_3',107.40,6.2,-267.0,90,zas=75); P('plakat_6',131.9,6.3,-262.92,180) if False else None; P('plakat_5',132.6,6.35,-262.92,180,zas=75)
P('fotel',134.6,F,-269.4,215,1.,1); P('fotel',132.7,F,-269.6,150,1.,1); P('lawa',133.7,F,-270.3,90,1.,1); P('ulotki_stos',133.5,F+.391,-270.3,190); P('filizanki',134.1,F+.391,-270.25,40); P('kreda_jeepy',122.6,F,-270.6,180,1.,1,zas=80); P('kwiat_1',136.2,F,-263.4,40,1.25,1,zas=80); P('walizka',131.6,F,-270.6,60,1.,1)
for x in (112.,122.,130.5): lampa(x,6.7,-267.,1.4,10.)
lampa(116.5,6.2,-264.2,.9,6.5)
W+=[('O','obsluga_61174851',1.72,'jeepy',130.4,F,-265.35,180,'Doradza,Stoi4,Laptop','WitaKlienta','ChodSklep',132.2,-265.3,180,129.2,-264.5,20),('O','mechaniczka_b4c73190',1.70,'warsztat',114.5,F,-264.15,0,'Warsztat,Polki','Wita','ChodSklep',112.5,-264.2,0,118.4,-264.0,0),('O','kulturysta_6e9de514',1.86,'gosc',124.2,F,-267.6,270,'Oglada,Stoi1,Mowi1','','Chod1',134.9,-267.0,90,125.9,-263.9,0)]
# ---------------- TOALETY ----------------
F=4.22
for s_,x,ya in ((1,62.45,90),(-1,69.55,270)):
    P('plyn',66-.30*s_,F,-291.5,ya,1.); P('kwiatek',x-.10*s_,5.06,-291.95,40,1.); P('recznik_bialy',x-.12*s_,5.06,-293.95,90,.8); P('smietnik',x+.0*s_,F,-294.45,ya,.75,1); P('mokro',66-2.3*s_,F,-292.3,30,1.); P('miotla',66-.35*s_,F,-291.0,ya+180,1.); lampa(66-2.0*s_,6.1,-292.4,1.0,6.)
P('kwiat_2',65.4,F,-294.4,40,1.,1); P('kwiat_2',66.6,F,-294.4,220,1.,1)
P('donica_dluga',66.0,g(66.,-297.6),-297.6,0,1.1,1); P('anturium',65.7,g(66.,-297.6)+.42,-297.6,30,.8); P('anturium',66.35,g(66.,-297.6)+.42,-297.6,200,.8)
# ---------------- BAR NA PLAŻY ----------------
F=3.61; y=4.82; P('kosz_plaski',-59.6,y,-306.78,10,1.1,zas=50); P('kosz_plaski',-64.9,y,-306.78,100,1.1,zas=50); P('banany',-65.3 if False else -60.25,y+.04,-306.8,70,1.1,zas=50)
for bx in (-59.6,-64.9):
    for i,(n,dx,dz,dy) in enumerate((('awokado',-.10,.04,.03),('kiwi',.02,.07,.03),('granat_owoc',.10,-.02,.03),('limonka',-.02,-.07,.03),('limonka',.06,.05,.04),('awokado',.0,-.01,.10),('kiwi',-.06,-.04,.09),('granat_owoc',-.12,-.06,.03))): P(n,bx+dx,y+dy,-306.78+dz,float(rg.uniform(0,360)),1.1,zas=35)
P('skrzynka',-57.6,F,-304.0,95,1.); P('skrzynka',-57.6,F+.345,-304.0,88,1.); P('recznik_bialy',-61.9,y,-306.72,90,.8); P('lampion',-63.4,4.50,-310.4,20,.7); P('lampion',-57.4,4.50,-310.2,80,.7); P('lampion',-67.2,4.50,-310.1,140,.7)
W+=[('O','barman_bffd0461',1.80,'bar',-62.0,F,-304.75,180,'Nalewa,Stoi3,Mowi3','Wita','Chod1',-60.0,-304.4,0,-64.2,-304.7,180),('O','bywalec_baru_ec697965',1.80,'siedzi',-62.62,4.28,-310.07,247,'SiedziPije,SiedziMowi',''),('O','plazowicz_0493f781',1.80,'siedzi',-64.08,4.28,-309.89,127,'SiedziMowi,SiedziPije',''),('O','plazowiczka_790a1e43',1.70,'siedzi',-56.62,4.28,-309.87,247,'SiedziPije,Siedzi','')]
lampa(-62.,5.9,-305.4,.9,6.)
# ---------------- STACJA RATOWNICZA ----------------
F=4.32; b_='stacja_ratownicza'; usun(b_,KOL,(-169.0,4.41,-277.8,-167.0,6.36,-277.4)); usun(b_,['czerwony','zolty','bialy'],(-175.7,5.4,-270.6,-172.9,6.35,-270.1)); usun(b_,['lisc_dom'],(-171,4.6,-278,-169.6,5.4,-276.7)); a,b,z=-168.88,-167.12,-277.59
rzad([('recznik_bialy',2),('recznik_zielony',2)],a,b,5.903,z,0,los=2); rzad([('woda',14)],a,b,5.407,z,0,rz=3,dz=.085,los=180); rzad([('apteczka',2),('termos',3)],a,b,4.912,z,0); rzad([('recznik_szary',3),('karton',1)],a,b,4.418,z,0,los=3); P('karton',-168.4,6.398,z,10); P('kosz',-167.5,6.398,z,30)
for i,x in enumerate((-175.15,-174.27,-173.39)): P('kolo',x,5.90,-270.16,180,1.,0,zas=80)
for i,zz in enumerate((-274.6,-275.5,-276.4)): P('kamizelka',-169.56,6.05,zz,270,1.,0,zas=60)
P('radio_morskie',-174.6,5.07,-276.72,180+12,.9); P('lornetka',-173.75,5.07,-276.45,200); P('megafon',-176.15,5.16,-276.6,150); P('podkladka',-174.95,5.07,-276.35,190); P('kubek',-175.2,5.07,-276.8,30); P('mapa_scienna',-178.86,6.0,-274.0,90,1.,0,zas=90); P('pachira',-170.3,4.74,-277.3,40,.95,zas=60); P('gasnica',-171.0,F,-277.6,0); P('kwiat_1',-178.4,F,-270.6,30,1.2,1,zas=70); P('zegar',-170.4,6.5,-270.14,180,1.2); P('apteczka',-166.9,4.93 if False else F,-275.9,90) if False else None
P('szafka_narzedzi',-178.45,F,-277.2,90,1.2,1); P('skrzynia',-177.6,F,-270.55,90,1.,1); P('szperacz',-177.6,F+.555,-270.55,190,1.2); P('stolik_boczny',-165.55,F,-272.35,270,1.,0); P('kwiatek',-165.5,F+.55,-272.4,20); P('plakat_5',-165.12,6.1,-271.7,270); P('plakat_1',-172.0 if False else -178.86,6.1,-270.6,90) if False else None; P('kreda_program',-173.4,zie(-173.4,-280.9),-280.9,186,1.,1,zas=70)
lampa(-174.5,6.1,-274.,1.2,8.); lampa(-167.2,6.1,-274.,1.,7.)
W+=[('O','ms_sports_male_01',1.84,'ratownik',-175.6,F,-275.4,180,'Krotkofalowka,Stoi3,Laptop','Wita','Chod1',-177.4,-271.6,0,-173.2,-272.2,0),('O','lekarka_45b3c59b',1.72,'ratownik',-167.9,F,-276.7,180,'Polki,Stoi5,Bada','Wita','ChodK1',-168.2,-273.4,90)]
# ---------------- BAR PRZY PLAŻY ----------------
F=3.73; b_='bar_przy_plazy'; usun(b_,['turkus','pomarancz','zolty'],(-353.2,4.3,-207.0,-350.8,5.6,-205.0)); cx,cz=-352.,-206.
def kolo_(n,ile,r,y,od=0.,s=1.,zas=0.,do=360.):
    for i in range(ile): al=math.radians(od+do*i/ile); P(n,cx+math.sin(al)*r,y,cz+math.cos(al)*r,math.degrees(al),s,zas=zas,los=12)
kolo_('butelki',4,.52,5.18,20,.95,45); kolo_('butelki',4,.52,4.40,65,.95,45); kolo_('puchary',2,.45,5.18,110,.8,40); y=4.92+.01
g_=lambda al,r=3.1:(cx+math.sin(math.radians(al))*r,cz+math.cos(math.radians(al))*r)
for al,n,sk in ((60,'kosz_plaski',1.1),(150,'banany',1.1),(200,'kosz_plaski',1.1),(265,'dzbanek',1.),(300,'lampion',.8),(100,'lampion',.8),(180,'puchary',.8)): x,z=g_(al); P(n,x,5.18 if False else 4.93,z,al,sk,zas=45)
for al in (60,200):
    x,z=g_(al)
    for n,dx,dz,dy in (('awokado',-.10,.04,.03),('kiwi',.02,.07,.03),('granat_owoc',.10,-.02,.03),('limonka',-.02,-.07,.03),('awokado',.0,-.01,.10),('granat_owoc',-.12,-.06,.03)): P(n,x+dx,4.93+dy,z+dz,float(rg.uniform(0,360)),1.1,zas=35)
W+=[('O','kelner_de8be122',1.80,'bar',-352.,F,-208.1,180,'Nalewa,Stoi3,Mowi3','Wita','Chod1',-349.9,-206.6,110,-354.1,-206.6,250),('O','plazowicz_54de18b5',1.82,'siedzi',-352.0,4.50,-210.3,0,'SiedziPije,SiedziMowi',''),('O','aqua_c2165bf6',1.68,'siedzi',-349.85,4.50,-209.72,330,'SiedziMowi,SiedziPije',''),('O','ms_male_adult_05',1.80,'siedzi',-355.72,4.50,-208.15,60,'SiedziPije,Siedzi','')]
lampa(-352.,6.4,-206.,1.,8.)
# ---------------- LEŻAKI I SPACER PO PLAŻY ----------------
KO=['aqua_c2165bf6','plazowiczka_790a1e43','plazowiczka_b287094c','plazowiczka_b7c96761']; ME=['plazowicz_0493f781','plazowicz_54de18b5','plazowicz_fd5367ad']
LZ=[(-384.12,1.8,-231.1,357),(-377.31,1.89,-231.46,4),(-362.84,2.12,-230.9,359),(-354.72,1.76,-237.91,6),(-340.29,2.12,-231.2,355),(-333.2,1.68,-237.79,2),(-318.12,2.07,-235.5,5),(-310.71,1.99,-244.95,11),(-296.17,2.47,-247.65,4),(-280.75,2.88,-251.2,357),(-266.72,3.66,-253.63,1),(-251.35,4.23,-257.13,358),(-244.26,4.18,-259.86,2),(-221.85,4.06,-263.88,0),(-214.46,3.8,-265.33,1),(-206.51,4.28,-267.37,3)]
for i,(x,y,z,ya) in enumerate(LZ):
    k=i%5 in(0,2,3); m=(KO[i%4] if k else ME[i%3]); W.append(('O',m,1.70 if k else 1.82,'lezy',x,y,z,ya,'LezakK,LezyPlecyK' if k else 'Lezak',''))
def spacer(m,wz,chod,pk):
    x0,z0=pk[0]; l=['O',m,wz,'spacer',x0,zie(x0,z0),z0,90,'Oglada,Stoi1','',chod]
    for (xa,za),(xb,zb) in zip(pk[1:],pk[:-1]): l+=[xa,za,round(math.degrees(math.atan2(xa-xb,za-zb))%360)]
    W.append(tuple(l))
spacer('plazowiczka_b287094c',1.69,'SpacerPlazaK',[(-110.,-333.),(-75.,-338.),(-42.,-336.)]); spacer('plazowicz_0493f781',1.82,'SpacerPlaza',[(-150.,-318.),(-185.,-306.),(-215.,-292.)]); spacer('fitness_c14fe9ef',1.70,'BiegK',[(-250.,-280.),(-190.,-303.),(-120.,-328.)]); spacer('ms_male_adult_07',1.80,'Chod1',[(12.,-333.),(45.,-330.),(80.,-322.)])
if __name__=='__main__':
    with open('/home/claude/ph/wnetrza.txt','w') as f:
        for w in W: f.write(';'.join(('%.3f'%q if isinstance(q,float) else str(q)) for q in w)+'\n')
    from collections import Counter; print(Counter(w[0] for w in W)); print('trójkątów',sum(D[w[1]][0] for w in W if w[0]=='R'))
