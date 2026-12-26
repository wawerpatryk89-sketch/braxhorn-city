"""Składa GLOSY_ZAPOWIADAJACY.md: kwestie zapowiadającego na galach, po polsku i po angielsku. Bilans zmienia się w grze co walkę, więc liczby nagrywa się osobno. python3 glosy_zapowiadajacy.py plik.md"""
import sys
J="zero jeden dwa trzy cztery pięć sześć siedem osiem dziewięć dziesięć jedenaście dwanaście trzynaście czternaście piętnaście szesnaście siedemnaście osiemnaście dziewiętnaście".split(); D={2:'dwadzieścia',3:'trzydzieści'}
E="zero one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen".split(); ED={2:'twenty',3:'thirty'}
def pl(n,f):   # f: (jedna wygrana, wygrane, wygranych)
    if n==1: return 'jedna '+f[0]
    s=(J[n] if n<20 else D[n//10]+(' '+J[n%10] if n%10 else '')); k=n%10
    if k in (2,3,4) and not 12<=n%100<=14: return (s[:-3]+'dwie' if s.endswith('dwa') else s)+' '+f[1]
    return s+' '+f[2]
def en(n,a,b): s=E[n] if n<20 else ED[n//10]+('-'+E[n%10] if n%10 else ''); return s+' '+(a if n==1 else b)
# id, imię, biernik (pokonał …), narzędnik (przegrał z …), płeć, wzrost po polsku, waga po polsku, wzrost/waga po angielsku, przydomek
Z=[('brax','Brax','Braxa','Braxem','m','metr dziewięćdziesiąt','sto dwa kilogramy','six foot three','two hundred twenty-five pounds','mistrz tego miasta','the king of this city'),
('nyxa','Nyxa','Nyxę','Nyxą','k','metr osiemdziesiąt','siedemdziesiąt kilogramów','five foot eleven','one hundred fifty-four pounds','królowa nocy','the queen of the night'),
('krov','Krov','Krova','Krovem','m','metr dziewięćdziesiąt dwa','sto sześć kilogramów','six foot four','two hundred thirty-four pounds','lew, którego nikt nie zatrzymał','the lion nobody could stop'),
('vexa','Vexa','Vexę','Vexą','k','metr siedemdziesiąt sześć','sześćdziesiąt pięć kilogramów','five foot nine','one hundred forty-three pounds','najszybsze nogi w lidze','the fastest legs in the league'),
('danny','Danny','Danny’ego','Dannym','m','metr osiemdziesiąt cztery','osiemdziesiąt cztery kilogramy','six foot even','one hundred eighty-five pounds','człowiek, który nie opuszcza treningu','the man who never misses a session'),
('nina','Nina','Ninę','Niną','k','metr siedemdziesiąt','sześćdziesiąt kilogramów','five foot seven','one hundred thirty-two pounds','cicha, aż do pierwszego gongu','quiet until the first bell'),
('bokser','Bokser','Boksera','Bokserem','m','metr osiemdziesiąt','osiemdziesiąt kilogramów','five foot eleven','one hundred seventy-six pounds','obiecuje nokaut w pierwszej rundzie','promising a first round knockout'),
('pitbull','Pitbull','Pitbulla','Pitbullem','m','metr osiemdziesiąt sześć','dziewięćdziesiąt pięć kilogramów','six foot one','two hundred nine pounds','rzuca się od pierwszego gongu','he charges from the first bell'),
('goryl','Goryl','Goryla','Gorylem','m','metr dziewięćdziesiąt pięć','sto dwadzieścia osiem kilogramów','six foot five','two hundred eighty-two pounds','najsilniejszy człowiek w lidze','the strongest man in the league'),
('bulldog','Bulldog','Bulldoga','Bulldogiem','m','metr siedemdziesiąt cztery','osiemdziesiąt osiem kilogramów','five foot eight','one hundred ninety-four pounds','zawsze idzie do przodu','he only moves forward')]
w=[]; p=w.append; t=lambda i,a,b,u='': p('| `%s` | %s | %s | %s |'%(i,a,b,u)); g=lambda: p('| Numer | Po polsku | Po angielsku | Jak |\n|---|---|---|---|')
p('# Głos zapowiadającego na galach\n'); p('> **PILNE, robić przed resztą głosów.** Właściciel (26.12.2026, 15:32) chce zobaczyć próbę wejścia zawodników na arenę: „to musi być jak w filmie”.\n')
p('Zasady plików, praw i oddania są w `GLOSY_LISTA.md`. Nazwa głosu: `zap`, na przykład `zap_wstep1.wav` i `zap_wstep1_en.wav`. Jeden człowiek w obu językach.\n')
p('## Jak ma brzmieć\nZawodowy ring announcer: niski, potężny, ciepły męski głos, 40–55 lat. Mówi powoli, z pauzami, buduje napięcie, a ksywę zawodnika **wykrzykuje i przeciąga**. Nagranie suche, bez pogłosu i tłumu, bo halę dodaje gra. Kawałki będą sklejane w jedno zdanie, więc wszystkie w tym samym tempie, głośności i odległości od mikrofonu.\n')
p('## 1. Początek'); g()
for i,a,b,u in [('wstep1','Panie i panowie! Witamy w Champion Arenie!','Ladies and gentlemen! Welcome to the Champion Arena!','mocno, z pauzą po pierwszym zdaniu'),('wstep2','Panie i panowie! Witamy w Arenie Dwa!','Ladies and gentlemen! Welcome to Arena Two!','jak wyżej'),('wieczor','Przed państwem walka wieczoru!','It is time for our main event!','narasta'),('liga','Liga Braxhorn! Trzy rundy. Jeden zwycięzca.','The Braxhorn League! Three rounds. One winner.','twardo, krótko'),('pierwszy','Do klatki wychodzi…','Making his way to the cage…','cicho, tajemniczo'),('pierwsza','Do klatki wychodzi ona…','Making her way to the cage…','cicho, tajemniczo'),('rywal','A naprzeciw niego…','And his opponent…','groźnie'),('rywalka','A naprzeciw niej…','And her opponent…','groźnie'),('halas','Zróbcie hałas!','Make some noise!','krzyk do trybun'),('gotowi','Czy jesteście gotowi?','Are you ready?','pytanie do całej hali, przeciągnięte'),('zaczynamy','Zaczynamy!','Let’s get it on!','krzyk')]: t(i,a,b,u)
p('\n## 2. Zawodnicy\nWzrost jest z gry, wagi to propozycja (właściciel może zmienić, więc nagrywać osobno).\n'); g()
for i,im,bi,na,s,wz,wa,ewz,ewa,o,eo in Z:
    t(i+'_wzrost','Wzrost: %s.'%wz,'Standing %s.'%ewz,'spokojnie'); t(i+'_waga','Waga: %s.'%wa,'Weighing in at %s.'%ewa,'spokojnie'); t(i+'_opis',o[0].upper()+o[1:]+'!',eo[0].upper()+eo[1:]+'!','z podziwem, głośniej'); t(i+'_ksywa',im.upper()+'!!!',im.upper()+'!!!','najgłośniej, przeciągnięte 2–4 sekundy; trzy wersje')
p('\n## 3. Bilans\nGra skleja: „Bilans w lidze: dwanaście wygranych, dwie porażki, siedem przez nokaut”.\n'); g()
t('bilans','Bilans w lidze:','League record:','zapowiada liczby'); t('debiut','To pierwsza walka w tym sezonie!','First fight of the season!','z ekscytacją'); t('niepokonany','Niepokonany!','Undefeated!','krzyk'); t('niepokonana','Niepokonana!','Undefeated!','krzyk')
for n in range(0,31): t('wyg_%d'%n,pl(n,('wygrana','wygrane','wygranych')),en(n,'win','wins'))
for n in range(0,31): t('por_%d'%n,pl(n,('porażka','porażki','porażek')),en(n,'loss','losses'))
for n in range(1,26): t('ko_%d'%n,pl(n,('przez nokaut',)*3).replace('jedna','jedną') if n!=1 else 'jedna przez nokaut',en(n,'by knockout','by knockout'))
p('\n## 4. Ostatnia walka'); g()
for i,im,bi,na,s,*_ in Z:
    t('pokonal_'+i,'W ostatniej walce pokonał %s.'%bi,'Coming off a win over %s.'%im); t('pokonala_'+i,'W ostatniej walce pokonała %s.'%bi,'Coming off a win over %s.'%im); t('nokaut_'+i,'W ostatniej walce znokautował %s!'%bi,'Coming off a knockout of %s!'%im,'mocniej'); t('nokautk_'+i,'W ostatniej walce znokautowała %s!'%bi,'Coming off a knockout of %s!'%im,'mocniej'); t('przegral_'+i,'Ostatnio przegrał z %s. Dziś chce się odkuć.'%na,'He lost his last one to %s. Tonight he wants payback.'%im,'z napięciem'); t('przegrala_'+i,'Ostatnio przegrała z %s. Dziś chce się odkuć.'%na,'She lost her last one to %s. Tonight she wants payback.'%im,'z napięciem')
p('\n## 5. Po walce'); g(); t('zwyciezca','Zwycięża…','The winner is…','długa pauza przed ksywą'); t('przeznokaut','Przez nokaut!','By knockout!','krzyk'); t('przezdecyzje','Decyzją sędziów!','By decision!','mocno'); t('mistrz','I nowy mistrz ligi…','And the new league champion…','najbardziej uroczyście'); t('brawa','Wielkie brawa dla obu zawodników!','Give it up for both fighters!','ciepło')
open(sys.argv[1],'w',encoding='utf-8').write('\n'.join(w)+'\n'); print(sum(l.startswith('| `') for l in w),'kwestii')
