# ruchy codzienne z pelnej paczki Rokoko: najlepsza petla albo wybrany fragment, bez zadnego recznego ustawiania cial
import json,numpy as np,rokoko2,glob
from cialo import *
TAB='''GraPianino|Gra na pianinie|Dom|M_PlayingPiano|1|-4|P|hobby
GraKeyboard|Gra na keyboardzie|Dom|H_Music_PlayingKeyboard|2|-3|P|hobby
GraPerkusja|Gra na perkusji|Dom|H_Music_PlayingDrums|3|-3|P|hobby|1
GraGitara|Gra na gitarze|Dom|M_PlayingGuitar|1|-2|P|hobby
GraSaksofon|Gra na saksofonie|Dom|M_PlayingSaxophone|1|-4|P|hobby
GraTrabka|Gra na trąbce|Dom|M_PlayingTrumpet|2.5|-6|P|hobby
Spiewa|Śpiewa do mikrofonu|Ludzie razem|M_Singer|1|-8|P|hobby
Rapuje|Rapuje|Ludzie razem|H_Music_Rapping|2|-5|P|mlody
Zongluje|Żongluje|Ulica|H_Juggling|3|-4|P|hobby
MowiMikrofon|Komik na scenie|Praca|M_StandUpComedian|1|-3|P|uczy
Gotuje|Gotuje|Dom|M_ChefCooking|1|-3|P|kuchnia
ProbujeJedzenie|Próbuje i ocenia jedzenie|Jedzenie i picie|M_Judges|2|-3|P|je
PatrzyLustro|Przegląda się w lustrze|Dom|H_LookingTouchingMirrorReflection|2|-3|P|dom
TrzymaDziecko|Kołysze dziecko na rękach|Dom|H_CradlingBaby|1.5|-4|P|K
WiazeButa|Wiąże but|Ulica|H_BalletTyingShoe_02|1.2|23.6|R|kazdy
PiszeTelefon|Przegląda telefon|Ulica|H_ScrollingPhone|2|-3|P|kazdy
GadaTelefon|Rozmawia przez telefon na wideo|Ulica|M_OnCellPhone|1|-3|P|kazdy
OpieraSie|Oparty o ścianę|Ulica|H_Leaning_Idle01|7.6|15.4|P|kazdy
PaliOparty|Oparty o ścianę, pali|Ulica|H_Leaning_Idle02_Smoking|3.6|31|P|impreza
RozgladaSie|Rozgląda się|Ulica|H_Idle_LookingAround|3|-4|P|kazdy
RozgladaDlon|Wypatruje kogoś w oddali|Ulica|H_Idle_LookingAround02|3|-4|P|turysta
Rozmawia|Rozmawia na stojąco|Ludzie razem|H_Idle_Conversation|2.5|-3|P|kazdy
RozmawiaSpokojnie|Słucha i przytakuje|Ludzie razem|H_Idle_Conversation_Loop_seg|1|-1|P|kazdy
ZDrinkiem1|Stoi z drinkiem|Ludzie razem|H_PartyIdle_01|2|-3|P|impreza
ZDrinkiem2|Stoi z drinkiem i gada|Ludzie razem|H_PartyIdle_02|2|-3|P|impreza
ZDrinkiem3|Popija drinka i się rozgląda|Ludzie razem|H_PartyIdle_03|2|-3|P|impreza
WitaDlonia|Wita się i podaje rękę|Ludzie razem|H_Greeting_Handshakes|16.2|20.2|R|kazdy
ZdjecieGrupy|Robi zdjęcie grupie|Ludzie razem|M_TakingAGroupPhoto|64.5|76.5|R|turysta
Flirtuje|Flirtuje|Ludzie razem|M_Flirty|2|-4|P|para
SiedziSpokojnie|Siedzi spokojnie|Siedzenie|H_Sitting_Idle01|3|-4|P|kazdy|1
SiedziStolek|Siedzi rozparty|Siedzenie|H_Sitting_Idle02|3|-8|P|kazdy|1
Plotkuje|Plotkuje na siedząco|Siedzenie|M_SittingTalking_Gossip|1|23.5|P|kazdy|1
OpowiadaSiedzac|Opowiada na siedząco|Siedzenie|M_TalkingHead_Intv|1|-6|P|kazdy|1
GraKartySiedzi|Gra w karty przy stole|Siedzenie|H_Destiny_SittingPlayingCards|6|-8|P|kazdy|1
PracaKomputer|Pisze na komputerze|Praca|M_Typing_UsingMouse|1|-4|P|uczy|1
NotatkiPrzyrzady|Sprawdza notatki i przyrządy|Praca|M_Clipboard_Lever_Computer|1|-3|P|uczy
KasaSklep|Obsługuje kasę|Praca|H_Robbery_WorkingCashRegister|20.5|37.8|P|sklep
ZachwalaTowar|Zachwala towar|Praca|M_Shamwow_Guy|1|-3|P|sklep
PokazujeTowar|Prezentuje towar klientom|Praca|M_HomeShopping_TwoHosts|1|-3|P|sklep
Mlotek|Wbija gwoździe|Praca|H_Smearballs_Hammer|1.3|12.6|P|remont
MlotekSciana|Wbija gwoździe w ścianę|Praca|H_Smearballs_hammer_150_bpm_wall|1.8|26|P|remont
Piluje|Tnie piłą|Praca|H_Smearballs_saw|2.4|14.8|P|remont
PilaElektryczna|Tnie piłą elektryczną|Praca|H_sawzall|2|-4|P|remont
Gwozdziarka|Strzela gwoździarką|Praca|H_Smearballs_nail_gun1|5|-6|P|remont
Kowal|Kuje młotem|Praca|H_BlackSmithHammering|20.6|27.5|P|mechanik
SprawdzaPapiery|Ochroniarz sprawdza dokumenty|Praca|H_StarWars_TrooperCheckingPapers|2|-3|P|policja
SprawdzaRadio|Ochroniarz sprawdza radio|Praca|H_StarWars_TrooperCheckComms|2|-4|P|policja
PatrolTamISam|Ochroniarz chodzi tam i z powrotem|Praca|H_StarWars_TrooperPatrol|3|-4|R|policja
Przesluchiwany|Tłumaczy się na przesłuchaniu|Siedzenie|M_Interogation_Suspect|1|-3|P||1
Skakanka|Skacze na skakance|Sport|H_Jump_Rope|10.4|19|P|sport
PingPong|Gra w ping-ponga|Sport|H_Sports_PlayingPingPong|8|29|P|sport
BiegWMiejscu|Biegnie w miejscu|Sport|H_JogginginPlace|4.4|9.9|P|sport
TenisForhend|Tenis, forhend|Atrakcje gracza|M_Tennis|3.9|6.05|R|
TenisBekhend|Tenis, bekhend|Atrakcje gracza|M_Tennis|6.05|8.5|R|
TenisSerwis|Tenis, serwis|Atrakcje gracza|M_Tennis|11.3|15.1|R|
LowiRyby|Łowi ryby na siedząco|Sport|H_Fishing|2|-4|P|morze|1
Wiosluje|Wiosłuje|Sport|H_RowingSlowly|4|-4|P|morze|1
Kibicuje|Kibicuje i świętuje|Emocje|H_SportsFan_Celebrating|1.5|-3|P|sport
NiedowierzaCieszy|Nie wierzy, potem się cieszy|Emocje|H_Sports_NoNoNoYesYesYes|2|-3|R|sport
BoliBrzuch|Boli go brzuch|Emocje|M_StomacheIssue|1.5|-4|P|nerwowy
BlagaNaKolanach|Błaga na kolanach|Emocje|H_PrayingforMercy|3|-3|P|
TanczyDrink|Tańczy z drinkiem|Taniec|M_DancingwithDrink|1|-3|P|impreza
TanczySzalenie|Tańczy szalenie|Taniec|M_DancingMedium|1|-4|P|impreza
TanczyRobot|Tańczy robota|Taniec|M_DoTheRobot|2|-5|P|impreza
TanczyTwist|Tańczy twista|Taniec|M_DoTheTwist|2|-4|P|impreza
TanczyMakarena|Tańczy makarenę|Taniec|H_MacarenaDance|9.1|18.8|P|impreza
TanczyWyglupy|Tańczy na wygłupy|Taniec|H_SillyDance_LongTake|3|-4|P|mlody'''
GO=[I[k] for k in('Hips','Spine2','Head','LeftArm','LeftForeArm','LeftHand','RightArm','RightForeArm','RightHand','LeftUpLeg','LeftLeg','RightUpLeg','RightLeg')]
def petla(q,h,a,b,mn,mx): # dwie klatki o tej samej pozie i predkosci; dluzej = lepiej
    st=max(1,(b-a)//420); t=np.arange(a,b,st); D=np.concatenate([np.concatenate([rot(q[t][:,GO],[1.,0,0]).reshape(len(t),-1),rot(q[t][:,GO],[0,1.,0]).reshape(len(t),-1)],1)/np.sqrt(26),h[t]*2.2],1); v=np.gradient(D,st/30,axis=0)*.16; F=np.concatenate([D,v],1); G2=(F**2).sum(1); E=np.sqrt(np.maximum(G2[:,None]+G2[None]-2*F@F.T,0)); dl=(t[None]-t[:,None])/30; E=E+.3*np.clip(1-dl/mx,0,1); E[(dl<mn)|(dl>mx)]=9; i,j=np.unravel_index(E.argmin(),E.shape); return E[i,j],int(t[i]),int(t[j])
def zrob(zapis,zszyj):
    Z={}; o=[]; ZR=rokoko2.klipy('npz30')
    for w in TAB.split('\n'):
        p=w.split('|'); slot,naz,kat,src,a,b,typ,kto=p[:8]; sied=len(p)>8; c=ZR[src]; q=ciag(np.asarray(c['q'],float)); h=np.asarray(c['h'],float).copy(); f=(c['n']-1)/c['T']; assert abs(f-30)<.5,(slot,f)
        if src[:2]=='M_': h[:,1]+=.05
        d=27; a,b=float(a),float(b); i0=int(a*30)+d; i1=int(b*30)+(d if b>0 else len(q)); L,P=np.asarray(c['L'],float),np.asarray(c['P'],float); e=0; i1=min(i1,len(q)-1)
        if typ=='P':
            mn=dict(TanczyMakarena=8.6,Kowal=4.2,Skakanka=1.2,Mlotek=3.5,Piluje=3.5,BiegWMiejscu=1.9).get(slot,min(7.5,(i1-i0)/30*.42)); j0,j1=i0,i1
            while True: # im dluzej, tym lepiej, ale szew musi byc niewidoczny
                e,i0,i1=petla(q,h,j0,j1,mn,24)
                if e-.3*(1-(i1-i0)/30/24)<.27 or mn<6.2 or slot=='TanczyMakarena': break
                mn*=.8
        q,h,L,P=q[i0:i1+1],h[i0:i1+1],L[i0:i1+1],P[i0:i1+1]; y=-(np.angle(np.exp(1j*yaw(q[:,3])).mean()) if typ=='P' else yaw(q[:12,3]).mean()); r=np.broadcast_to(os_(1,np.array(y)),(len(q),4)); q=qm(r[:,None].repeat(52,1),q); h,L,P=[rot(r,v) for v in(h,L,P)]; m=np.array([np.median(h[:,0]),0,np.median(h[:,2])]) if typ=='P' else h[0]*[1,0,1]; h,L,P=h-m,L-m,P-m
        if typ=='P': w_=max(6,min(15,len(q)//6)); q,h2=zszyj(q,h,w_); _,L=zszyj(q,L,w_); _,P=zszyj(q,P,w_); h=h2
        print('R2',slot,round((len(q)-1)/30,1),round(float(e),2),end=' | '); o.append(dict(slot=slot,q=q.astype(np.float32),h=h.astype(np.float32),L=L.astype(np.float32),P=P.astype(np.float32),T=(len(q)-1)/30,fps=30.,nazwa=naz,d=kat,typ=typ,kto=kto,take='Rokoko '+src,sied=int(sied),rk=1))
    return o
