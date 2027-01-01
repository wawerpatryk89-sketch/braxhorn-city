import sys; sys.path.insert(0,'/home/claude/brax/py')
import re,glob,json,pickle,csv,collections,numpy as np,gra
b=pickle.load(open('/home/claude/brax/baza.pkl','rb')); C=b['clips']; W=b['wsp']; OWN=b['own']
Kk,WSP=gra.bxr()
src=open('/tmp/zy/BraxWindowsRuchy.cs').read(); MAPA={}
for m in re.finditer(r'"([A-Za-z0-9]+)\|([PR])\|([SL])\|([A-Za-z,0-9]+)"',src): MAPA[m[1]]=(m[2],m[3],m[4].split(','))
kod=''.join(open(f).read() for f in glob.glob('/tmp/zy/*.cs') if 'WindowsRuchy' not in f); uzyte={n for n in WSP if '"'+n+'"' in kod}
# nazwa|opis|dzial|dodatkowe nazwy stanow wlasciciela
OP='''Stoi1|Stoi spokojnie 1|Stanie|Idle
Stoi2|Stoi spokojnie 2|Stanie|Idle
Stoi3|Stoi spokojnie 3|Stanie|Idle
Stoi4|Stoi na służbie|Stanie|GuardStance,HoldGround,Idle
Stoi5|Stoi spokojnie 5|Stanie|Idle
StoiLuz|Stoi na luzie|Stanie|Idle
StoiK1|Stoi, kobieta 1|Stanie|Idle
StoiK2|Stoi, kobieta 2|Stanie|Idle
StoiK3|Stoi, kobieta 3|Stanie|Idle
StoiTwardo|Stoi twardo|Stanie|Idle
StoiTwardo2|Stoi twardo 2|Stanie|Idle
Pilnuje|Pilnuje|Stanie|HoldGround,GuardStance,Idle
Oglada|Ogląda, rozgląda się|Stanie|Inspect,Idle
PijanyStoi|Pijany stoi|Stanie|DrunkIdle
Chod1|Chód zwykły|Chód i bieg|Walk
Chod2|Chód zwykły 2|Chód i bieg|Walk
ChodCiezki|Chód ciężki|Chód i bieg|Walk
ChodTwardy|Chód twardy|Chód i bieg|Walk
ChodLuz|Chód luzacki|Chód i bieg|Walk,CityStroll
ChodMlody|Chód młodego|Chód i bieg|Walk
ChodStarszy|Chód starszego|Chód i bieg|Walk
ChodPan|Chód eleganta|Chód i bieg|LobbyWalk,Walk
ChodVip|Chód VIP|Chód i bieg|VipStroll,Walk
ChodStraz|Chód strażnika|Chód i bieg|Patrol,Walk
ChodSklep|Chód po sklepie|Chód i bieg|AisleWalk,ShopWalk,Walk
ChodPoklad|Chód po pokładzie|Chód i bieg|DeckWalk,Walk
ChodPlaza|Chód po plaży|Chód i bieg|BeachWalk,BeachStroll,Walk
ChodK1|Chód kobiety 1|Chód i bieg|Walk
ChodK2|Chód kobiety 2|Chód i bieg|Walk
ChodK3|Chód kobiety 3|Chód i bieg|Walk
ChodK4|Chód kobiety 4|Chód i bieg|Walk
ChodK5|Chód kobiety 5|Chód i bieg|Walk
SpacerK|Spacer kobiety|Chód i bieg|CityStroll,Walk
SpacerPlaza|Spacer plażą|Chód i bieg|BeachStroll,BeachWalk,Walk
SpacerPlazaK|Spacer plażą, kobieta|Chód i bieg|BeachStroll,BeachWalk,Walk
Prowadzi|Prowadzi gościa|Chód i bieg|EscortWalk,Escort,LobbyWalk,Walk
Prowadzi2|Prowadzi, stoi przy sterze|Chód i bieg|Helm
PijanyChod|Pijany idzie|Chód i bieg|DrunkWalk
IdzieTelefon|Idzie i rozmawia przez telefon|Chód i bieg|CallOnMove
Trucht|Trucht|Chód i bieg|TrainingJog,Run
BiegT|Bieg|Chód i bieg|Run
BiegK|Bieg kobiety|Chód i bieg|Run
Mowi1|Mówi 1|Rozmowa|Talk
Mowi2|Mówi 2|Rozmowa|Talk
Mowi3|Mówi 3|Rozmowa|Talk
Mowi4|Mówi do zespołu|Rozmowa|BriefStaff,AddressCrowd,Talk
Mowi5|Mówi spokojnie, wyjaśnia|Rozmowa|ExplainCare,Talk
MowiK1|Mówi, kobieta 1|Rozmowa|Talk
MowiK2|Mówi, kobieta 2|Rozmowa|Talk
MowiTwardo|Mówi twardo|Rozmowa|Talk
MowiTwardo2|Mówi twardo 2|Rozmowa|Talk
MowiGosc|Rozmawia z gościem|Rozmowa|TalkToGuest,Talk
Tlumaczy|Tłumaczy|Rozmowa|Explain,ExplainTable,ExplainStay,Present,Talk
Doradza|Doradza klientowi|Rozmowa|ExplainProduct,ExplainItem,PresentDocuments,Talk
Pokazuje|Pokazuje ręką|Rozmowa|Point
Wita|Wita|Rozmowa|GreetGuest,GreetVisitor,GreetClient,GreetFriends,GreetVIP,Welcome,Wave
WitaSklep|Wita w sklepie|Rozmowa|GreetShopper,GreetCustomer,Wave
WitaKlienta|Wita klienta|Rozmowa|GreetCustomer,GreetShopper,GreetClient,Wave
WitaPetenta|Wita petenta|Rozmowa|GreetVisitor,CheckIn,Wave
Uklon|Ukłon|Rozmowa|Bow,GreetGuest
Macha|Macha, daje znak|Rozmowa|Signal,Wave
Sygnal|Sygnał ręką|Rozmowa|HandGesture,Signal
Klaszcze|Klaszcze|Rozmowa|Clap,Applaud,Applause
Klaszcze2|Klaszcze 2|Rozmowa|Applause,Applaud,Clap
Wiwat|Wiwatuje|Rozmowa|Cheer,Celebrate,Applaud
Swietuje|Świętuje|Rozmowa|Celebrate,Cheer,Victory
Prowokuje|Prowokuje|Rozmowa|Taunt
Telefon|Pisze i patrzy w telefon|Rozmowa|Phone,TalkOnPhone
Dzwoni|Rozmawia przez telefon|Rozmowa|TalkOnPhone,Phone,Call
Krotkofalowka|Mówi przez krótkofalówkę|Rozmowa|Call
Pije|Pije na stojąco|Jedzenie i picie|Drink,BreakDrink
Siada|Siada|Siedzenie|SitDown
Siedzi|Siedzi|Siedzenie|SeatedIdle
Wstaje2|Wstaje z krzesła|Siedzenie|StandUp
SiedziMowi|Siedzi i mówi|Siedzenie|SeatedTalk,SeatedIdle
SiedziPije|Siedzi i pije|Siedzenie|SeatedDrink,DeskDrink,SeatedIdle
SiedziKibic|Siedzi i kibicuje|Siedzenie|SeatedCheer,CheerSeated,SeatedIdle
SiedziZebranie|Siedzi na zebraniu|Siedzenie|AttendMeeting,SeatedTalk
SiedziPlaza|Siedzi na piasku|Plaża i woda|SeatedBeach
BiurkoTelefon|Telefon przy biurku|Praca|DeskPhone
Laptop|Pisze na komputerze|Praca|UseComputer,UseLaptop,UseDiagnosticComputer
Kasa|Obsługuje kasę|Praca|UseRegister
Polki|Układa na półkach|Praca|ShelfStock
Niesie|Niesie|Praca|CarrySupplies,OfficeCarry,Carry
NiesieKarton|Niesie karton|Praca|CarryBox,CarryCargo,Carry
Nalewa|Nalewa przy barze|Praca|ServeBar,ServeBarAlt
Karty|Rozdaje karty|Praca|DealCards,HandleCards,PlayCards
Bada|Bada pacjenta|Praca|PatientExam
Puls|Mierzy puls|Praca|PulseCheck
Wpuszcza|Wpuszcza, wskazuje drogę|Praca|DirectVisitor,AssistVisitor
Ostrzega|Ostrzega|Praca|Warn
Zatrzymuje|Zatrzymuje ręką|Praca|HoldGround
Cofa|Cofa się|Praca|StepBack
Warsztat|Pracuje w warsztacie|Praca|WorkshopSaw
Ster|Steruje statkiem|Praca|Helm,CarIdle
Garda|Garda|Walka|CombatIdle
Garda2|Garda 2|Walka|CombatIdle
GardaPrzod|Garda, krok w przód|Walka|CombatForward,GuardStepForward
GardaTyl|Garda, krok w tył|Walka|CombatBackward,GuardStepBack
GardaBok|Garda, krok w bok|Walka|SideStep,CombatLeft
KrokPrzod|Krok w przód|Walka|GuardStepForward
KrokTyl|Krok w tył|Walka|GuardStepBack
Jab|Cios prosty (jab)|Walka|Jab,Punch
Cross|Cios krzyżowy|Walka|Cross,Punch2
Sierp|Sierpowy|Walka|Hook,Punch3
SierpL|Sierpowy lewy|Walka|HookReverse,Hook
SierpK|Sierpowy krótki|Walka|HookShort,Hook
Podbrodkowy|Podbródkowy|Walka|Uppercut
Cios2|Mocny cios|Walka|Cross
Kombo|Kombinacja ciosów|Walka|PunchCombo,JabCross
Seria|Seria na worku|Walka|PunchCombo,JabCross
Boks|Boksuje|Walka|PunchCombo
Kop|Kopnięcie|Walka|Kick
Kop2|Kopnięcie 2|Walka|Kick2,SideKick
KopBok|Kopnięcie boczne|Walka|SideKick,Kick2
KopObrot|Kopnięcie z obrotu|Walka|RoundhouseKick,Kick3
Kolano|Kolano|Walka|Knee
Blok|Blok|Walka|Block
Blok2|Blok 2|Walka|Block
Unik|Unik|Walka|Dodge
TrafGlowa|Dostaje w głowę|Walka|HitHead
TrafGlowa2|Dostaje w głowę 2|Walka|HitHead
TrafCialo|Dostaje w korpus|Walka|HitBody
TrafPodbrodek|Dostaje podbródkowym|Walka|HitUppercut
Pchniety|Popchnięty|Walka|ReactShove
Nokaut|Nokaut|Walka|Knockdown
Pada|Pada|Walka|Knockdown
Ugina|Ugina się, słabnie|Walka|Defeat
Wstaje|Wstaje z ziemi|Walka|GetUp
WstajeZ|Wstaje po nokaucie|Walka|GetUp
Wygrana|Wygrana|Walka|Victory,Celebrate,Cheer
Przegrana|Przegrana|Walka|Defeat
Rozgrzewka|Rozgrzewka|Siłownia|WarmUp
Biceps|Biceps|Siłownia|GymBicepCurl
Barki|Barki|Siłownia|GymFrontRaises
Pajacyki|Pajacyki|Siłownia|GymJumpingJacks
Kettle|Kettlebell|Siłownia|GymKettlebellSwing
Burpee|Burpee|Siłownia|GymBurpee
Przysiad|Przysiad ze sztangą|Siłownia|GymBackSquat,GymPistolSquat
PrzysiadJ|Przysiad na jednej nodze|Siłownia|GymPistolSquat
Napina|Napina mięśnie|Siłownia|FrontDoubleBiceps
Gruszka|Gruszka bokserska|Siłownia|Speedbag
Tanczy1|Tańczy 1|Taniec|DanceMain,DanceHipHop,DanceHouse,Dance,DanceSwing,DanceSilly,DanceSalsa
Tanczy2|Tańczy 2|Taniec|DanceAlt,DanceFreestyle,DanceHouse,DanceHipHop
TanczyHip|Tańczy hip-hop|Taniec|DanceHipHop,DanceMain
TanczyHouse|Tańczy house|Taniec|DanceHouse,DanceAlt
Plywa|Pływa|Plaża i woda|Swim
DoBrzegu|Płynie do brzegu|Plaża i woda|SwimToEdge
WWodzie|Stoi w wodzie, unosi się|Plaża i woda|TreadWater
Skuter|Jedzie skuterem wodnym|Plaża i woda|JetSkiRide
LezyPlecy|Leży na plecach|Plaża i woda|BeachRestBack,RestBack
LezyPlecyK|Leży na plecach, kobieta|Plaża i woda|BeachRestBack,RestBack
LezyBrzuch|Leży na brzuchu|Plaża i woda|BeachRestProne,RestProne
LezyBrzuchK|Leży na brzuchu, kobieta|Plaża i woda|BeachRestProne,RestProne
LezyBok|Leży na boku|Plaża i woda|BeachRestSide,RestSide
LezyBokK|Leży na boku, kobieta|Plaża i woda|BeachRestSide,RestSide
LezyChory|Leży chory|Plaża i woda|DiscomfortLying,SeizureLying
Lezak|Leży na leżaku|Plaża i woda|LoungerRest
LezakK|Leży na leżaku, kobieta|Plaża i woda|LoungerRest
Spi|Śpi|Plaża i woda|BeachSleep,Sleep
SkokPlaza|Skok|Plaża i woda|BeachJump,Jump
Lapie|Łapie|Sport|BeachCatch,PlayCatch
Frisbee|Rzuca frisbee|Sport|ThrowFrisbee,Frisbee
SiatkaGora|Siatkówka, odbicie górą|Sport|VolleySet
SiatkaGoraK|Siatkówka, odbicie górą, kobieta|Sport|VolleySet
SiatkaDol|Siatkówka, odbicie dołem|Sport|VolleyBump
SiatkaDolK|Siatkówka, odbicie dołem, kobieta|Sport|VolleyBump
KopiePilke|Kopie piłkę|Sport|KickBall,FootballShot
WsiadaAuto|Wsiada do auta|Auto i pojazdy|EnteringCar
WysiadaAuto|Wysiada z auta|Auto i pojazdy|ExitingCar
Kierowca|Siedzi za kierownicą|Auto i pojazdy|CarIdle,Drive'''.split('\n')
NOWE='''Skok|Skacze|Sport|Jump|R|S
Je|Je|Jedzenie i picie|Eat|P|S
SkuterWsiada|Wsiada na skuter wodny|Atrakcje gracza|JetSkiMount|R|L
SkuterZsiada|Zsiada ze skutera wodnego|Atrakcje gracza|JetSkiDismount|R|L
LodzWsiada|Wchodzi na łódź|Atrakcje gracza|BoatBoard|R|S
LodzWysiada|Schodzi z łodzi|Atrakcje gracza|BoatExit|R|S
GolfZamach|Golf, uderzenie|Atrakcje gracza|GolfDrive|R|S
GolfPutt|Golf, dobicie|Atrakcje gracza|GolfPutt|R|S
Kostki|Rzuca kostkami|Atrakcje gracza|ShakeDice,CasinoDice|R|S
KoszKozluje|Koszykówka, kozłuje|Atrakcje gracza||P|S
KoszRzut|Koszykówka, rzut do kosza|Atrakcje gracza||R|S
TenisForhend|Tenis, forhend|Atrakcje gracza||R|S
TenisBekhend|Tenis, bekhend|Atrakcje gracza||R|S
TenisSerwis|Tenis, serwis|Atrakcje gracza||R|S
Bilard|Bilard, uderzenie kijem|Atrakcje gracza||R|S
Kregle|Kręgle, rzut kulą|Atrakcje gracza||R|S
MotocyklWsiada|Wsiada na motocykl|Atrakcje gracza||R|L
MotocyklJazda|Jedzie motocyklem|Atrakcje gracza||P|L
MotocyklZsiada|Zsiada z motocykla|Atrakcje gracza||R|L
HulajnogaJazda|Jedzie hulajnogą|Atrakcje gracza||P|S
Zjezdzalnia|Zjeżdża na zjeżdżalni|Atrakcje gracza||P|L'''.split('\n')
S=[]; seen=set()
for l in OP:
    n,o,d,a=l.split('|'); x=WSP[n]; assert n in WSP,n; al=[q for q in a.split(',') if q]
    m=MAPA.get(n); 
    if m: al=m[2]+[q for q in al if q not in m[2]]
    st=C[W[n]['id']]['st']; lezy=bool(np.isnan(WSP[n]['st']).any())
    S.append(dict(n=n,o=o,d=d,a=al,p=int(m[0]=='P' if m else x['petla']),s=int(m[1]=='S' if m else not lezy),mapa=int(n in MAPA),kod=int(n in uzyte),w=W[n]['id'],t=round(len(x['h'])/30,3))); seen.add(n)
print('brak opisu:',set(WSP)-seen,'| nieuzywane w kodzie:',[s['n'] for s in S if not s['kod']])
for l in NOWE:
    n,o,d,a,p,s=l.split('|'); S.append(dict(n=n,o=o,d=d,a=[q for q in a.split(',') if q],p=int(p=='P'),s=int(s=='S'),mapa=0,kod=0,w=None,nowy=1))
# czynnosci
zj=open('/tmp/zy/BraxZajecia.cs').read(); ZJ={m[1]:re.findall(r'"([A-Za-z0-9]+)"',m[2]) for m in re.finditer(r'\["(\w+)"\] = new Z \{ ruchy = new\[\] \{([^}]*)\}',zj)}
plan=open(glob.glob(gra.T+'plan__*')[0]).read().split('\n'); L=[]; cur=None
for l in plan:
    if l.startswith('O|'):
        p=l.split('|'); cur=dict(id=p[1],im=p[2],modele=[x for x in p[3:6] if x],wz=float(p[6]),glos=p[7],char=p[9],rola=p[10],dom=p[11],auto=p[12],chod=p[13],o=p[14] if len(p)>14 else '',co=collections.Counter()); L.append(cur)
    elif l.startswith('D|'):
        for x in l[2:].split(';'): t=x.split(); cur['co'][t[-1]]+=1
WALKA=['Garda','GardaPrzod','GardaTyl','GardaBok','Jab','Cross','Sierp','Podbrodkowy','KopBok','KopObrot','Kop','Kolano','Blok','Unik','TrafGlowa','TrafGlowa2','TrafCialo','TrafPodbrodek','Nokaut','Pada','WstajeZ','Prowokuje','Wygrana']
AUTO=['WsiadaAuto','Kierowca','WysiadaAuto']; ATR=[s['n'] for s in S if s.get('nowy')]
def potrzeby(o):
    k=o['glos']=='k1'; N=collections.OrderedDict()
    def d(n,po): 
        if n not in N: N[n]=po
    base=['StoiK1','StoiK2','StoiK3'] if k else ['Stoi1','Stoi2','StoiLuz']
    if o['rola']=='zadymiarz': base=['StoiTwardo','StoiTwardo2','StoiLuz']
    if o['rola'] in('ochrona','policja'): base=['Stoi4','Pilnuje']
    for n in base+[o['chod'],'BiegT']+(['MowiK1','MowiK2'] if k else ['Mowi1','Mowi2'])+['Siada','Siedzi','SiedziMowi','Wstaje2','TrafGlowa2']: d(n,'zawsze')
    if o['rola']=='zadymiarz': d('MowiTwardo','rola')
    for a in o['co']:
        if a in('spi','dom','rozmawia'): continue
        r=ZJ.get(a,[])
        if a=='plywa': r=['Plywa','WWodzie','DoBrzegu']
        if a=='siatka': r=['SiatkaGoraK','SiatkaDolK','Wygrana'] if k else ['SiatkaGora','SiatkaDol','Wygrana']
        if a=='sparing': r=WALKA
        if a=='opala': r=['LezyPlecyK','LezyBrzuchK','LezyBokK','SiedziPlaza','LezakK'] if k else ['LezyPlecy','LezyBrzuch','LezyBok','Lezak']
        for n in r:
            if k:
                if n in('Stoi1','Stoi2','Stoi3','StoiLuz'): continue
                n={'Mowi1':'MowiK1','Mowi2':'MowiK2'}.get(n,n)
            d(n,a)
    if o['rola'] in('zawodnik','zadymiarz','ochrona') or o['id'] in('patryk','gitara','kiler','mateusz','michal','artur','kamil'):
        for n in WALKA: d(n,'walka')
    if o['auto'] or o['rola'] in('taxi','autobus','kurier'): 
        for n in AUTO: d(n,'auto')
    if o['id'] in('patryk','brax'):
        for n in ['Plywa','DoBrzegu','WWodzie','Skuter','Pije','TanczyHip','TanczyHouse','Rozgrzewka','Przysiad','Biceps','Barki','KopiePilke','Frisbee','Lapie']+ATR: d(n,'gracz')
    return dict(N)
json.dump(dict(S=S,L=[{**o,'co':dict(o['co']),'need':potrzeby(o)} for o in L],ZJ=ZJ),open('/home/claude/brax/sloty.json','w'),ensure_ascii=False)
print(len(S),len(L),{o['im']:len(potrzeby(o)) for o in L[:40]})
