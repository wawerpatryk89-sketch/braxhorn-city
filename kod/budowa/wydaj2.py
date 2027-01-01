import sys; sys.path[:0]=['/home/claude/brax/py','/home/claude/work']
import pickle,json,zlib,os,glob,csv,re,collections,numpy as np,pakuj,gra
from nagr import gra as doGry
from build import action
b=pickle.load(open('/home/claude/brax/baza.pkl','rb')); C=b['clips']; PUB='/home/claude/brax/pub/'
for c in C: c.pop('s',None)
SL=json.load(open('/home/claude/brax/sloty.json')); S=SL['S']; LU=SL['L']; CH=json.load(open('/home/claude/brax/postacie.json'))
C=[c for c in C if 'nagr' not in c]
PL=dict(angry='zły',swag='luzacki',march='marsz',hurtleg='boli noga',drag='powłóczy nogą',back='tyłem')
for o in json.load(open('/tmp/nagr.json')):
    n=o['n']; n=n if n.split(': ')[-1] not in PL else 'Chód: '+PL[n.split(': ')[-1]]; m=o['m']
    C.append(dict(id=len(C),nazwa=n,zr='nagr',nagr=o['id'],q=np.array(o['q']).reshape(m,52,4),h=np.array(o['h']).reshape(m,3),L=np.array(o['L']).reshape(m,3),P=np.array(o['P']).reshape(m,3),T=o['T'],n=m))
for nz,c,a,e,z in[('Koszykówka: kozłuje','06_02',1.5,5.6,.1),('Koszykówka: rzut z wyskoku','06_15',1.45,3.9,.1),('Jedzie motocyklem','111_15',.1,2.2,.8)]:
    fps=120; g=doGry(action(c,int(a*fps),int(e*fps)),z); C.append(dict(id=len(C),nazwa=nz,zr='nagr',nagr=c,n=len(g['q']),**g))
ZY=pickle.load(open('/home/claude/brax/zycie.pkl','rb')); S=[s for s in S if not s.get('zycie')]
SX={s['n']:s for s in S}
for z in ZY:
    c=dict(id=len(C),nazwa=z['nazwa'],zr='rokoko' if z.get('rk') else 'nagr',nagr=z['take'],kat=z['d'] if z['d']!='Atrakcje gracza' else 'Sport',n=len(z['q']),**{k:z[k] for k in('q','h','L','P','T')}); f=dict(p=int(z['typ']!='R'),s=int(z['slot']!='Drabina'),idz=int(z['typ']=='C'),sied=z.get('sied',0),src=len(C),kto=z['kto'],zycie=1)
    if z['slot'] in SX: SX[z['slot']].update(f)
    else: S.append(dict(n=z['slot'],o=z['nazwa'],d=z['d'],a=[],mapa=0,kod=0,w=None,nowy=1,**f))
    C.append(c)
CZ={}
for z in pickle.load(open('/home/claude/brax/rkcz.pkl','rb')): kt=z.pop('kat_','') or 'Stanie'; CZ.setdefault(z.pop('gr'),[]).append(len(C)); C.append(dict(id=len(C),zr='rokoko',n=len(z['q']),kat=kt,**z))
for z in ([] if os.environ.get('BEZ_RK') else pickle.load(open('/home/claude/brax/rkbib.pkl','rb'))): kt=z.pop('kat_','') or 'Ulica'; C.append(dict(id=len(C),zr='rokoko',n=len(z['q']),kat=kt,**z))
# kategorie biblioteki
KAT=[('Walka','Kick|Punch|Hook|Jab|Cross|Uppercut|Boxing|Block|Dodg|Duck|Hit|Knee|Elbow|Headbutt|Armada|Bencao|Chapa|Pontera|Martelo|Queshada|Sweep|Flip|Fight|Takedown|Throw,|Slammer|Shackle|Fall|Death|Dying|Knocked|Kip|Getting Up|Stand Up|Taunt|Defeat|Victory|Loser|Entry|Smash|Slash|Attack|Disarm|Threat|Pivot|Side Step|Step |Stumble|Shoved|Flair|Rib|Kidney|Gunplay|Rifle|Reloading|Defender|Combat|Guard|React|GetUp|Knockdown|Garda|Cios|Kop |Upadek|Celuje|Wstaje z|SideStep'),
('Taniec','Danc|dance|Taniec'),('Siłownia','Squat|Curl|Raises|Kettle|Burpee|Jacks|Snatch|Clean|Sumo|Pistol|Sit Up|Speedbag|Warm|Gym|Biceps'),('Golf','Golf'),('Sport','Soccer|Goal|Ball|Frisbee|Koszyk|Volley|Header|Catch|Throwing|Kick Soccer|Jump|Skok|Łowi|Wiosł'),
('Auto i pojazdy','Car|Driv|JetSki|Helm|Boat|motocykl'),('Siedzenie','Sit|Seated|Cards|Sitting|Meeting|Stand Up|StandUp'),('Plaża i woda','Swim|Tread|Lay|Beach|Lounger|Rest|Sleep|Lying'),('Pijany','[Dd]runk|pijany'),
('Chód i bieg','Walk|Run|Sprint|Stroll|Jog|Patrol|Escort|Chód|Bieg|Trucht|Pacing|Rolling|Przewrót|turn|Hamuje|Rusza'),('Rozmowa','Talk|Wav|Point|Clap|Cheer|Yell|Argu|Bow|Greet|Shaking Hands|Explain|Present|Phone|Call|Welcome|Applau|Celebr|Sign|Gesture|Rally|Macha|Telefon|Śmieje|Płacze|Boi|Disappoint|Address|Brief|Kieruje|Kneeling'),
('Praca','Bartend|Carry|Water|Wheel|Opening|Removing|Laptop|Computer|Register|Shelf|Patient|Pulse|Bed|Operating|Serve|Deal|Workshop|Inspect|Warn|Hold|Direct|Assist|Chart|Mouse|Check|Hand|Zamiata|Myje|Mopuje|młotk|drabin|Podnosi|Bar '),('Jedzenie i picie','Drink|Eat|Pije'),('Stanie','Idle|Stoi|Czeka|Rozgl|Regular')]
def kat(n):
    for k,r in KAT:
        if re.search(r,n): return k
    return 'Inne'
SLOTD={s['n']:s['d'] for s in S}
def slr(a,b,u):
    s=np.sign((a*b).sum(-1,keepdims=True)); s[s==0]=1; x=a*(1-u)+b*s*u; return x/np.maximum(1e-9,np.linalg.norm(x,axis=-1,keepdims=True))
LIC=[0,0,[]]
def czysc(c): # poza T w pierwszej klatce i pojedyncze szarpniecia
    q,h,n=c['q'],c['h'],len(c['q'])
    if n<12: return
    st=lambda a,b:2*np.degrees(np.arccos(np.clip(np.abs((a[:22]*b[:22]).sum(-1)),0,1)))
    k=0
    for i in(1,2):
        if (st(q[i-1],q[i]).max()>38 and st(q[i],q[i+1]).max()<.45*st(q[i-1],q[i]).max()) or (i==1 and np.linalg.norm(h[1]-h[0])>.12 and np.linalg.norm(h[2]-h[1])<.5*np.linalg.norm(h[1]-h[0])): k=i
    if k and not c.get('petla') and c['zr'] not in('wspolna',):
        for x in('q','h','L','P'): c[x]=c[x][k:]
        c['T']=c['T']*(n-1-k)/(n-1); c['n']=n-k; LIC[0]+=1; LIC[2].append(c['nazwa'])
    q=c['q']; n=len(q); kt=SLOTD.get(c['nazwa']) or c.get('kat') or kat(c['nazwa'])
    if kt in('Walka','Sport','Siłownia','Taniec','Golf') or re.search('Jump|Kick|Roll|Run|Skok|Bieg|Kop',c['nazwa']): return
    d=2*np.degrees(np.arccos(np.clip(np.abs((q[1:,:22]*q[:-1,:22]).sum(-1)),0,1)))*(n-1)/c['T']/30; J=np.argwhere(d>55)
    if len(J):
        q=q.copy(); LIC[1]+=1
        for i,j in J:
            a,b=max(0,i-3),min(n-1,i+4)
            for t in range(a+1,b): u=(t-a)/(b-a); q[t,j]=slr(q[a,j][None],q[b,j][None],u*u*(3-2*u))[0]
        c['q']=q
for c in C: c['q']=np.asarray(c['q'],np.float32); czysc(c)
print('ucieta poza T:',LIC[0],sorted(set(LIC[2])),'wygladzone:',LIC[1])
# postacie
os_={}; 
for o in LU:
    for m in o['modele']: os_.setdefault(m.split('@')[0],[]).append(o)
LIGA=dict(nyxa='nyxa',krov='krov',vexa='vexa',danny='danny',nina='nina',bokser='bokser',pitbull='pitbull',goryl='goryl',bulldog='bulldog'); byid={o['id']:o for o in LU}
rola={}
for r in csv.DictReader(open('/home/claude/brax/post/p24/Kontrola_rol/Braxhorn_kontrola_rol_90_postaci.csv',encoding='utf-8-sig'),delimiter=';'): rola[r['ID']]=r['Postać lub rola']
KAR={}
for f in glob.glob('/home/claude/brax/karty/osiedle-postacie-globalne-20261114/Postacie/**/karta.json',recursive=True): d=json.load(open(f)); KAR[d['id']]=d
WL=gra.wszystkie(); FR={'patryk':'Patryk','monika':'Monika','aneta':'Aneta','kamil':'Kamil','gitara':'Gitara','kiler':'Kiler','michal':'Michał','mateusz':'Mateusz','artur':'Artur'}
KOB=re.compile('imprezowiczka|plazowiczka|lekarka|pielegniarka|sprzedawczyni|doradczyni|recepcjonistka|pracownica|hotel_|obsluga|mechaniczka|animatorka|fitness|biuro|ewa|martyna|aqua|zaloga|gosc_vip|uslugi_5fc|nyxa|nina|vexa')
G=dict(zawodnik='Liga',zadymiarz='Zadymiarze',ochrona='Ochrona',policja='Ochrona',plazowicz='Plaża',ratownik='Plaża',impreza='Dyskoteka',trener='Siłownia',mieszkaniec='Mieszkańcy',szef='Mieszkańcy',taxi='Praca',autobus='Praca',kurier='Praca',kapitan='Praca',obsluga='Praca')
def need0(k): # postac spoza planu dnia
    return {n:'zawsze' for n in (['StoiK1','StoiK2','StoiK3','ChodK1','BiegT','MowiK1','MowiK2'] if k else ['Stoi1','Stoi2','StoiLuz','Chod1','BiegT','Mowi1','Mowi2'])+['Siada','Siedzi','SiedziMowi','Wstaje2','Pokazuje','Wita']}
P=[]
def zycie(id_,o,k):
    r=o['rola'] if o else ('dziecko' if id_.startswith(('dziecko','junior')) else 'mieszkaniec'); T=set(['kazdy']); dz=r=='dziecko'
    if not dz: T|={'je','dom'}|({'K'} if k else {'domM'})
    else: T|={'je','luz'}
    if r in('mieszkaniec','szef','impreza','obsluga') and not dz: T|={'kuchnia'}
    if re.search('hotel_|pracownica|sprzedawczyni|obsluga|barman|kelner|recepcj|zaloga|fitness|biuro',id_) or r in('mieszkaniec','szef'): T|={'sprzata'}
    if re.search('pracownica|sprzedawczyni|kurier|uslugi',id_): T|={'sklep'}
    if re.search('mechaniczka|a9954ebe|cutman',id_): T|={'mechanik','fizyczna'}
    if r=='kurier' or re.search('marynarz|2ec8cc09|50269b85',id_): T|={'fizyczna','podroz'}
    if re.search('wiechu|ewa|martyna|2e5a5505|50269b85|29e53e84',id_): T|={'ogrod'}
    if re.search('wiechu|kamil|2e5a5505|50269b85|a9954ebe|michal|patryk',id_): T|={'remont'}
    if re.search('lekar|dyrektor|trener|kulturysta|fitness|doradcz|animator',id_): T|={'uczy'}
    if re.search('kapitan|marynarz|zaloga|wiechu|ratownik|plazowicz_|2b111236',id_): T|={'morze'}
    if re.search('ochron|bramkarz',id_): T|={'policja'}
    if r in('impreza','plazowicz') : T|={'turysta','impreza','para'}
    if r in('impreza','zadymiarz','szef') : T|={'impreza'}
    if r=='zadymiarz' or re.search('kiler|artur|michal|mateusz',id_): T|={'nerwowy','luz'}
    if re.search('vip|kapitan|dyrektor|szofer|67991d47',id_): T|={'podroz'}
    if r in('zawodnik','trener','ratownik'): T|={'sport'}
    if r in('szef','mieszkaniec') and not dz: T|={'para'}
    if 'para' in T: T|={'paraK' if k else 'paraM'}
    if re.search('mlody|junior|5d28|4347|b17f|b672|4835|52120|martyna',id_): T|={'mlody','luz'}
    if re.search('ewa|gitara|martyna|vip_|52120|a9954|be2e3b1f',id_): T|={'hobby'}
    if r in('plazowicz',): T|={'luz'}
    N=[s['n'] for s in S if s.get('zycie') and s['kto'] in T]
    if dz: N=[n for n in N if n not in('Placi','KlociSie','PijePali','PijeKawe')]
    if k: N=[n for n in N if n!='KlociSieChodzi']
    return N
def osoba(id_,mod,lst,fr=False):
    k=(lst[0]['glos']=='k1') if lst else bool(KOB.search(id_)); need={}
    for o in lst: 
        for n,p in o['need'].items(): need.setdefault(n,p)
    if not lst: need=need0(k)
    own=b['own'].get(mod,{}) if mod else {}
    if not lst: # wlasne stany mowia o roli
        for s in S:
            if any(a in own for a in s['a'] if a not in('Idle','Walk','Talk','Run','Wave','SeatedIdle')) and (not s['n'].endswith('K') or k): need.setdefault(s['n'],'rola')
    for n in zycie(id_,lst[0] if lst else None,k): need.setdefault(n,'zycie')
    r=lst[0]['rola'] if lst else ''; im=' / '.join(o['im'] for o in lst) if lst else ''
    ro=(KAR.get(id_,{}).get('nazwa') or rola.get(id_) or (lst[0]['o'] if lst else ''))
    te={}
    if mod in WL: _,L,a=WL[mod]; te={n:L[i]['nazwa'] for n,i in a.items()}
    return dict(id=id_,im=im,ro=ro,g=G.get(r,'Mieszkańcy'),k=int(k),wz=lst[0]['wz'] if lst else 1.75,need=need,own=own,teraz=te,gra=mod in WL or id_ in LIGA)
for id_ in CH:
    lst=os_.get(id_,[]); 
    if id_ in LIGA: lst=[byid[LIGA[id_]]]
    p=osoba(id_,id_,lst)
    if id_=='brax': 
        base=byid['patryk']['need']; p['im']='Brax'; p['ro']='Postać gracza'; p['g']='Liga'; p['wz']=1.85; w={n:x for n,x in byid['krov']['need'].items()}; w.update({n:'gracz' for n in base if n not in w}); p['need']=w; p['gra']=True
    if id_ in LIGA: p['ro']='Zawodnik ligi. '+byid[LIGA[id_]]['o']
    if p['g']=='Mieszkańcy' and id_.startswith(('dziecko','junior')): p['g']='Dzieci'
    P.append(p)
for f,im in FR.items():
    lst=[byid[f]] if f in byid else []; p=osoba(f,None,lst); p.update(im=im,g='Znajomi',zn=1,own={},teraz={}); 
    if not lst: p['need']={**need0(False),**{n:'walka' for n in byid['kiler']['need']}}
    p['ro']={'patryk':'Właściciel, postać gracza','monika':'Właścicielka biura nieruchomości','aneta':'Recepcja Centrum Fitness'}.get(f) or (byid[f]['o'] if f in byid else 'Ekipa'); P.append(p)
b['C2']=C; pickle.dump(dict(P=P,S=S,n=len(C)),open('/home/claude/brax/p.pkl','wb'))
# paczki
O=PUB+'k/'; os.makedirs(O,exist_ok=True)
for f in glob.glob(O+'*'): os.remove(f)
buf=b'';pk=0;res={}
def zrzut():
    global buf,pk
    if buf: open(f'{O}{pk:03d}.bin','wb').write(b'BXK1'+buf); pk+=1; buf=b''
RZ={'T':0,'A':0,'gra www':0,'bar':0,'nagr':1,'rokoko':1,'postac':2,'wspolna':3}; pop=None
for i in sorted(range(len(C)),key=lambda i:(RZ[C[i]['zr']],C[i].get('od',''),i)):
    c=C[i]; m,x=pakuj.zapis(c); co=zlib.compressobj(9,zlib.DEFLATED,-15); z=co.compress(x)+co.flush(); g=(RZ[c['zr']],c.get('od'))
    if len(buf)+len(z)>900000 or (g!=pop and len(buf)>350000): zrzut()
    pop=g; res[i]=(pk,len(buf)+4,len(z),m); buf+=z
zrzut()
own=set(x for v in b['own'].values() for x in v.values()); STAN=json.load(open('/home/claude/brax/stany.json')) if os.path.exists('/home/claude/brax/stany.json') else {}
KL=[]
for i,c in enumerate(C):
    z={'T':'T','A':'A','gra www':'W','bar':'T','nagr':'N','rokoko':'R','postac':'P','wspolna':'G'}[c['zr']]
    KL.append([c['nazwa'],z,c.get('od',''),round(float(c['T']),3),*res[i],SLOTD.get(c['nazwa']) if z=='G' else c.get('kat') or kat(c['nazwa'])])
json.dump(dict(S=S,P=P,K=KL,CZ=CZ,wsp={n:w['id'] for n,w in b['wsp'].items()},src={n:w['src'][0] for n,w in b['wsp'].items() if w.get('src')}),open('/home/claude/brax/dane0.json','w'),ensure_ascii=False)
print(len(P),len(KL),pk,'paczek',round(sum(os.path.getsize(f) for f in glob.glob(O+'*'))/1e6,1),'MB'); print(collections.Counter(k[8] for k in KL)); print([k[0] for k in KL if k[8]=='Inne'])
