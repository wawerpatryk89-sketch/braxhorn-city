from cialo import *; import re,os
Cw=pickle.load(open('/home/claude/brax/baza.pkl','rb'))['clips']; T_={}
for c in Cw:
    if c['zr'] in('T','A'): T_.setdefault(c['nazwa'],c)
Q=lambda c:np.asarray(c['q'],float)
CH=dict(relaks=(T_['Talking (4)'],.05),kubek=(T_['Drinking'],.45),chwyt=(T_['Golf Drive (1)'],.08),telefon=(T_['Talking On Phone'],.5),plaska=(T_['Standing Clap'],.02),pudlo=(T_['Carrying'],.4),karta=(T_['Cards'],.3))
def dlon(n,s):
    if n=='pisak': return slerp(dlon('relaks',s),dlon('chwyt',s),np.full(15,.55))
    if n=='lekko': return slerp(dlon('relaks',s),dlon('chwyt',s),np.full(15,.3))
    c,t=CH[n]; z={'kubek':'Right','telefon':'Right'}.get(n)
    if z and z!=s: return LU(chwyt(c,t,z)).reshape(15,4)
    return chwyt(c,t,s).reshape(15,4)
# slot: (sposob, dlonL, dlonR)   S=stoi na bazie, D=siedzi na bazie, R=ruch calego ciala z nagrania, C=chod
SP=dict(SchylaSie='R relaks lekko',PodnosiKarton='R pudlo pudlo',MyjeZeby='S relaks pisak',Goli='S relaks pisak',Czesze='S lekko pisak',MyjeSie='S plaska plaska',PoprawiaWlosy='S relaks relaks',UbieraKurtke='R lekko lekko',ZakladaCzapke='S lekko lekko',Kroi='S lekko chwyt',Miesza='S pudlo pisak',ParzyKawe='S lekko kubek',Odkurza='S relaks chwyt',Zamiata='R chwyt chwyt',Mopuje='R chwyt chwyt',MyjeSzybe='R relaks plaska',OgladaTV='D relaks telefon',TrzymaDziecko='S pudlo pudlo',Szyje='D pisak pisak',WieszaObraz='S pudlo pudlo',MalujeSciane='R relaks chwyt',GraPianino='D relaks relaks',GraSkrzypce='S chwyt pisak',GraPerkusja='D chwyt chwyt',JeObiad='D pisak pisak',JeZupe='D lekko pisak',JeKanapke='S pudlo pudlo',PijeKawe='S relaks kubek',PijeButelka='S relaks kubek',PijePali='S kubek pisak',CzekaBus='R relaks relaks',CzekaBus2='R relaks relaks',PiszeTelefon='S telefon relaks',RobiZdjecia='S lekko telefon',Sluchawki='S lekko lekko',Placi='S lekko pisak',PodnosiZiemi='R lekko lekko',OtwieraParasol='S chwyt chwyt',OtwieraKarton='R lekko lekko',Pcha='R plaska plaska',OdganiaMuche='S relaks relaks',Rozciaga='R relaks relaks',Zatrzymuje_sie='R relaks relaks',ObracaSie='R relaks relaks',SkrecaL='R relaks relaks',SkrecaP='R relaks relaks',PodajeReke='S relaks lekko',Opowiada='S relaks relaks',Slucha='S relaks relaks',KlociSie='S relaks relaks',KlociSieChodzi='R relaks relaks',Pociesza='S relaks relaks',Masuje='S lekko lekko',SmiejeSie='S relaks relaks',Placze='S relaks relaks',Marznie='S lekko lekko',SiedziZiemia='R relaks relaks',SiedziZamyslony='R relaks lekko',SiedziNogaNaNoge='R relaks lekko',SiedziStolek='R relaks relaks',Klucz='S lekko chwyt',Wkreca='S lekko chwyt',Mlotek='S lekko chwyt',Piluje='S lekko chwyt',Kopie='R chwyt chwyt',Grabi='R chwyt chwyt',Sadzi='R lekko lekko',PiszeTablica='S relaks pisak',Wyklada='S relaks relaks',KierujeRuchem='R plaska plaska',LowiRyby='S chwyt chwyt',Drabina='R chwyt chwyt',Wiosluje='D chwyt chwyt')
STALA={'80':(9.,.125),'79':(0,.03)} # osoba: poprawka plecow w stopniach, miednica za daleko z przodu
ld=[c for c in Cw if c['nazwa']=='Idle' and c['zr']=='postac' and c['T']>30]; print('dlugie stanie',len(ld),[round(c['T']) for c in ld][:12])
SI_=[T_[n] for n in('Seated Idle','Sitting Talking','Sitting (1)')]
IDX=[I[k] for k in('Hips','LeftUpLeg','LeftLeg','LeftFoot','RightUpLeg','RightLeg','RightFoot')]
def okna():
    W=[]; sd=set()
    for c in ld:
        q=Q(c); k=(round(c['T']),); 
        if k in sd: continue
        sd.add(k); h=np.asarray(c['h'],float); fps=(len(q)-1)/c['T']; W.append((q,h,fps))
    return W
OK=okna()
def baza(T,ziarno,siad=False,petla=True):
    n=int(round(T*30))+1; best=[]
    for w,(q,h,fps) in enumerate([(Q(c),np.asarray(c['h'],float),(len(c['q'])-1)/c['T']) for c in SI_] if siad else OK):
        m=int(T*fps)+1
        if m>=len(q)-2: 
            if not siad: continue
            m=len(q)-1
        for a in range(0,len(q)-m,max(1,int(fps*.8))):
            q1,h1=q[a:a+m],h[a:a+m]; st=max(1,m//24); o=[]; k=kostki(q1[::st].copy(),h1[::st]+[0,1,0]); ru=sum(np.ptp(k[s],0).max() for s in k); e=np.degrees(2*np.arccos(np.clip(np.abs((q1[0,IDX]*q1[-1,IDX]).sum(-1)),0,1))).max(); best.append((ru*60+(e if petla else 0),w,a,m))
    best.sort(); zr=[]; 
    for b in best: # rozne postawy
        if all(b[1]!=z[1] or abs(b[2]-z[2])>4*30 for z in zr): zr.append(b)
        if len(zr)>=(3 if siad else 9): break
    _,w,a,m=zr[ziarno%len(zr)]; q,h=((Q(SI_[w]),np.asarray(SI_[w]['h'],float)) if siad else OK[w][:2]); q,h=q[a:a+m],h[a:a+m]
    y=np.angle(np.exp(1j*yaw(q[:,0])).mean()); r=os_(1,np.array(-y)); q=qm(r,q); h=rot(np.broadcast_to(r,(len(h),4)),h); h=h-np.array([np.median(h[:,0]),0,np.median(h[:,2])]); return probki(q,n,True),probki(h,n),zr[ziarno%len(zr)][0]
def zszyj(q,h,m): # koniec petli plynnie w poczatek
    n=len(q); q=q.copy(); h=h.copy()
    for i in range(n-m,n): u=(i-(n-m)+1)/(m+1); u=u*u*(3-2*u); q[i]=slerp(q[i],q[0],np.full(q.shape[1],u)); h[i]=h[i]*(1-u)+h[0]*u
    return q,h
def najlepsza(q,h,wagi): # poczatek i koniec petli
    n=len(q); k=int(n*.3); st=max(1,n//220); v=np.gradient(q,axis=0); b=(1e9,0,n-1)
    for i in range(0,k,st):
        for j in range(max(i+30,n-k),n,st):
            d=np.degrees(2*np.arccos(np.clip(np.abs((q[i,wagi]*q[j,wagi]).sum(-1)),0,1))); sg=np.sign((q[i,wagi]*q[j,wagi]).sum(-1))[:,None]; e=d.mean()+.35*d.max()+80*np.linalg.norm(h[i]-h[j])+240*np.abs(v[i,wagi]-v[j,wagi]*sg).mean()+22*(1-(j-i)/n)
            if e<b[0]: b=(e,i,j)
    return b
def zloz(slot,take,t0,t1,typ,ziarno):
    sp,dl,dp=SP[slot].split(); os=take.split('_')[0]; dpl,mp=STALA.get(os,(0,None)); W,hip,T=cmu(take,t0,t1)
    y=(np.angle(np.exp(1j*yaw(W[:,0])).mean()) if typ=='P' else yaw(W[:3,0]).mean()); r=os_(1,np.array(-y)); W=qm(r,W); hip=rot(np.broadcast_to(r,(len(hip),4)),hip); hip[:,[0,2]]-=np.median(hip[:,[0,2]],0) if typ=='P' else hip[0,[0,2]]
    e=0; GO=[Bd.IX[k] for k in('Hips','Spine2','Head','LeftArm','LeftForeArm','LeftHand','RightArm','RightForeArm','RightHand','LeftUpLeg','LeftLeg','RightUpLeg','RightLeg')]
    if typ in'PC': e,a,b=najlepsza(W,hip*([1,1,1] if typ=='P' else [0,1,0]),GO); W,hip=W[a:b+1],hip[a:b+1]
    n=len(W); T=(n-1)/30; q=np.zeros((n,52,4)); q[...,3]=1; q[:,:22]=W[:,IB]
    yb=yaw(q[:,0]); ps=lambda st:qm(qm(os_(1,yb),os_(0,np.full(n,np.radians(st)))),os_(1,-yb)) # pochylenie w przod wzgledem ciala
    if dpl:
        c=ps(dpl); 
        for k in('Spine2','LeftShoulder','LeftArm','LeftForeArm','LeftHand','RightShoulder','RightArm','RightForeArm','RightHand'): q[:,I[k]]=qm(c,q[:,I[k]])
        q[:,I['Neck']]=qm(ps(dpl*.5),q[:,I['Neck']])
    plec=np.degrees(np.arctan2(rot(qm(os_(1,-yb),q[:,I['Spine2']]),[0,1,0])[:,2],rot(q[:,I['Spine2']],[0,1,0])[:,1]))
    if sp in'SD':
        B,Bh,eb=baza(T,ziarno,sp=='D',typ=='P'); lean=np.clip(gl(plec[:,None],15)[:,0]-(6 if sp=='S' else 14),0,60)*(.42 if sp=='S' else .3)
        med=nz(np.median(ciag(q[:,:1]),0)); od=qm(q[:,0],np.broadcast_to(qi(med[0]),(n,4))); od=pot(glq(od[:,None],9)[:,0],np.full(n,.35))
        P=qm(qm(od,os_(0,np.radians(lean))),B[:,0]); h=Bh+np.array([0,1,0]); k=kostki(B.copy(),h)
        if sp=='S': h=h+np.stack([0*lean,-.0009*lean,-.0042*lean],1); q[:,I['LeftUpLeg']:I['LeftToeBase']+1]=B[:,I['LeftUpLeg']:I['LeftToeBase']+1]; q[:,I['RightUpLeg']:I['RightToeBase']+1]=B[:,I['RightUpLeg']:I['RightToeBase']+1]; q[:,0]=P; q=nogi(q,h,k)
        else:
            for a_ in('Left','Right'): q[:,I[a_+'UpLeg']:I[a_+'ToeBase']+1]=B[:,I[a_+'UpLeg']:I[a_+'ToeBase']+1]
            q[:,0]=P
    else:
        h=hip.copy(); wy=float(np.median(kostki(q[:1].copy()*0+q[:1],h[:1])['Left'][:,1])); k=kostki(q,h)
        m=(k['Left']+k['Right'])/2; f=np.stack([np.sin(yb),0*yb,np.cos(yb)],1); pr=((h-m)*f).sum(1); stoi=(np.abs(plec)<26)&(h[:,1]-m[:,1]>.8)
        if stoi.sum()>10 and typ!='C':
            s_=np.median(pr[stoi])-.045; s_=np.clip(s_,-.05,.16) if mp is None else mp
            h=h-f*(s_*sst(h[:,1]-m[:,1],.6,.84))[:,None]; q[:,0]=qm(ps(-.6*max(0,dpl)),q[:,0]) if dpl else q[:,0]; q=nogi(q,h,k)
    # kregoslup miedzy miednica a klatka
    for k_,u in(('Spine',.3),('Spine1',.64)): q[:,I[k_]]=slerp(q[:,0],q[:,I['Spine2']],np.full(n,u))
    q[:,I['Neck']]=slerp(q[:,I['Spine2']],q[:,I['Head']],np.full(n,.5))
    q=rece(q); q=kostka(q); q[:,:22]=glq(q[:,:22],3); q=palce(q,dict(Left=dlon(dl,'Left'),Right=dlon(dp,'Right')))
    if typ=='P': q,h=zszyj(q,h,max(6,min(14,n//6)))
    return q,h,T,e
def zapis(slot,q,h,T,**kw):
    k=kostki(q,h); L={}
    for s in('Left','Right'):
        A=k[s]; pal=A+rot(q[:,I[s+'Foot']],[0,-.066,.131]); L[s]=np.stack([A[:,0],np.minimum(A[:,1]-KOST,pal[:,1]-.025),A[:,2]],1)
    return dict(slot=slot,q=q.astype(np.float32),h=(h-[0,1,0]).astype(np.float32),L=L['Left'].astype(np.float32),P=L['Right'].astype(np.float32),T=float(T),fps=30.,**kw)
def reka_ik(q,h,s,cel,lok,sila=1.): # dlon w punkcie cel [n,3] (wys. bioder), lokiec w strone lok
    g=1 if s=='Left' else -1; ch=h+rot(q[:,0],[0,.10,-.005])+rot(q[:,I['Spine']],[0,.12,-.005])+rot(q[:,I['Spine1']],[0,.13,-.005])+rot(q[:,3],np.array([g*.03,.115,.005])); S_=ch+rot(q[:,I[s+'Shoulder']],np.array([g*.15,-.005,-.012])); a,b=.288,.258
    d=cel-S_; D=np.linalg.norm(d,axis=1); u=np.clip(D,.12,(a+b)*.985); dn=d/D[:,None]; c=np.clip((a*a+u*u-b*b)/(2*a*u),-1,1); si=np.sqrt(1-c*c); p=np.broadcast_to(np.array([g*lok[0],lok[1],lok[2]],float),dn.shape); p=p-dn*(p*dn).sum(1,keepdims=True); p/=np.linalg.norm(p,axis=1,keepdims=True); E=S_+dn*(a*c)[:,None]+p*(a*si)[:,None]; H=S_+dn*u[:,None]
    ex=np.array([g,0,0.]); n=len(q); w=np.full(n,sila); a0=rot(q[:,I[s+'Arm']],ex); q[:,I[s+'Arm']]=slerp(q[:,I[s+'Arm']],qm(miedzy(a0,E-S_),q[:,I[s+'Arm']]),w); f0=rot(q[:,I[s+'ForeArm']],ex); q[:,I[s+'ForeArm']]=slerp(q[:,I[s+'ForeArm']],qm(miedzy(f0,H-E),q[:,I[s+'ForeArm']]),w); return q
def dlon_kier(q,s,wn): # grzbiet dloni: wn = kierunek wewnetrznej strony
    g=1 if s=='Left' else -1; f=rot(q[:,I[s+'ForeArm']],[g,0,0]); y=-np.broadcast_to(np.asarray(wn,float),f.shape); y=y-f*(y*f).sum(1,keepdims=True); y/=np.linalg.norm(y,axis=1,keepdims=True); x=f*g; z=np.cross(x,y); q[:,I[s+'Hand']]=zm(np.stack([x,y,z],-1)); return q
def glowa(q,cel): # srednie pochylenie glowy na cel (stopnie, + w gore), ruch glowy z nagrania zostaje
    f=rot(q[:,I['Head']],[0,0,1.]); m=np.degrees(np.arcsin(np.clip(np.median(f[:,1]),-1,1))); d=np.radians(cel-m)
    y=rot(q[:,I['Spine2']],[1.,0,0]); y=gl(y,9); y/=np.linalg.norm(y,axis=1,keepdims=True)
    for b,w in(('Neck',.45),('Head',1.)): a=-d*w/2; r=np.concatenate([y*np.sin(a),np.full((len(q),1),np.cos(a))],1); q[:,I[b]]=qm(r,q[:,I[b]])
    return q
def sport():
    o=[]; SP.update(Kregle='R relaks pisak',TenisSerwis='R relaks chwyt',TenisForhend='R chwyt chwyt',TenisBekhend='R relaks chwyt',Bilard='S plaska chwyt',HulajnogaJazda='R chwyt chwyt')
    for n,naz,c,a,b,typ in[('Kregle','Kręgle, rzut kulą','124_13',4.05,6.75,'R'),('TenisSerwis','Tenis, serwis','33_01',3.45,5.75,'R'),('TenisForhend','Tenis, forhend','124_07',2.0,4.3,'R'),('TenisBekhend','Tenis, bekhend','124_09',4.0,6.6,'R'),('Bilard','Bilard, uderzenie kijem','62_03',3.4,6.6,'R'),('HulajnogaJazda','Jedzie hulajnogą','134_02',.05,2.1,'P')]:
        q,h,T,e=zloz(n,c,a,b,typ,3); n_=len(q)
        if n=='Bilard': # lewa dlon oparta przed cialem, prawa prowadzi kij z nagrania pilowania
            q=glowa(q,-22); cel=h+np.array([.06,.22,.62]); q=reka_ik(q,h,'Left',cel,(1,-.4,-.2)); q=dlon_kier(q,'Left',(0,-1,0)); q=palce(q,dict(Left=dlon('plaska','Left'),Right=dlon('chwyt','Right')))
        if n=='HulajnogaJazda':
            yk=np.unwrap(yaw(q[:,I['Spine2']])); yk=np.median(yk)+.75*(gl(yk[:,None],7)[:,0]-np.median(yk)); Rk=os_(1,yk)
            for s_,g in(('Left',1),('Right',-1)): cel=np.median(h,0)+(h-np.median(h,0))*.5+rot(Rk,[g*.22,.17,.47]); q=reka_ik(q,h,s_,gl(cel,5),(.9,-.5,-.25)); q=dlon_kier(q,s_,(0,-1,0))
            q=palce(q,dict(Left=dlon('chwyt','Left'),Right=dlon('chwyt','Right'))); q=glowa(q,-6)
        o.append(zapis(n,q,h,T,nazwa=naz,d='Atrakcje gracza',typ=typ,kto='',take=c,sied=0))
    return o
RKS=[('SmiejeSie','Śmieje się','Emocje','RkSmiech','P','kazdy'),('WzruszaRamionami','Wzrusza ramionami','Emocje','RkWzruszenieRamion','P','kazdy'),('DlonNaTwarz','Załamuje się, dłoń na twarzy','Emocje','RkDlonNaTwarz','P','kazdy'),('DziwiSie','Dziwi się','Emocje','RkZdziwienieDwaRazy','P','kazdy'),('StukaNoga','Niecierpliwi się, stuka nogą','Ulica','RkStukanieStopa','P','kazdy'),('PatrzyWDal','Patrzy w dal','Ulica','RkObserwacja','P','kazdy'),('GadaTelefon','Rozmawia przez telefon na wideo','Ulica','RkTelefon','P','kazdy'),('MowiMikrofon','Mówi do mikrofonu','Praca','RkMonolog','P','uczy'),('BijeBrawo','Powoli bije brawo','Ludzie razem','RkBrawa','P','kazdy'),('Przemawia','Przemawia','Ludzie razem','RkAdwokat','P','uczy'),('ProwadziProgram','Prowadzi program','Praca','RkProwadzacy','P','uczy'),('KolyszeSie','Kołysze się do muzyki','Ludzie razem','RkKolysanie','P','impreza'),('BawiSie','Bawi się na imprezie','Ludzie razem','RkImpreza','P','impreza'),('CieszySie','Cieszy się i tańczy','Emocje','RkRadosc','P','mlody'),('SiedziPrzyStole','Siedzi przy stole i słucha','Siedzenie','RkSedzia','P','kazdy')]
LUS=[I[k.replace('Left','@').replace('Right','Left').replace('@','Right')] for k in list(I)[:22]]+list(range(37,52))+list(range(22,37))
def lustro(q,h): return q[:,LUS]*np.array([1,-1,-1,1.]),h*np.array([-1,1,1.])
def moje_(): # motocykl: krok bokiem przez przeszkode (nagranie 40_07) + pozycja na motocyklu (118_31); zjezdzalnia: Twoj LoungerRest na pochylni
    o=[]; SP.update(MotocyklJazda='R chwyt chwyt',MotocyklWsiada='R lekko lekko',MotocyklZsiada='R lekko lekko')
    qj,hj,T,e=zloz('MotocyklJazda','118_31',.05,1.68,'P',1); hj=hj-np.median(hj,0)*[1,0,1]; dj=zapis('MotocyklJazda',qj,hj,T,nazwa='Jedzie motocyklem',d='Atrakcje gracza',typ='P',kto='',take='118_31',sied=0); o.append(dj); print('jazda',round(e),round(T,1),hj[:,1].mean().round(2),end=' | ')
    for slot,naz,a,b_ in[('MotocyklWsiada','Wsiada na motocykl',28.12,29.42),('MotocyklZsiada','Zsiada z motocykla',29.28,30.62)]:
        q,h,T,e=zloz(slot,'40_07',a,b_,'R',1); ws=slot=='MotocyklWsiada'
        if ws: q,h=lustro(q,h)
        k=-1 if ws else 0; h=h-h[k]*[1,0,1]; m=26; N=8 # m klatek siadania, N wspolnych z nagraniem
        if not ws: q,h=q[::-1],h[::-1]
        Q0=np.concatenate([q,np.repeat(q[-1:],m-N,0)]); H0=np.concatenate([h,np.repeat(h[-1:],m-N,0)]); n=len(Q0); u=sst(np.arange(n),n-m,n-1); J=np.repeat(qj[:1],n,0); q=slerp(Q0,J,np.repeat(u[:,None],52,1)); h=H0*(1-u[:,None])+hj[0]*u[:,None]
        # stopy na siedzeniu schodza po luku, bez przecinania podlogi
        if not ws: q,h=q[::-1],h[::-1]
        q[:,:22]=glq(q[:,:22],3); h=gl(h,3); o.append(zapis(slot,q,h,(n-1)/30,nazwa=naz,d='Atrakcje gracza',typ='R',kto='',take='40_07 + 118_31',sied=0))
    c=next(c for c in Cw if c['nazwa']=='LoungerRest' and c['zr']=='postac'); t=np.linspace(0,c['n']-1.001,int(c['T']*30)+1); i=t.astype(int); u=t-i; q=slerp(Q(c)[i],Q(c)[i+1],np.repeat(u[:,None],52,1)); h=np.asarray(c['h'],float)[i]
    r=os_(0,np.array(np.radians(34.))); q=qm(np.broadcast_to(r,q.shape),q); q,h=zszyj(q,h,14); o.append(zapis('Zjezdzalnia',q,h*[0,1,0]+[0,1,0],(len(q)-1)/30,nazwa='Zjeżdża na zjeżdżalni',d='Atrakcje gracza',typ='P',kto='',take='Twoj LoungerRest',sied=0))
    return o
GL=dict(PatrzyWDal=1,KolyszeSie=3)
def rokoko_():
    import rokoko; K_=rokoko.klipy(); o=[]; GO=[I[k] for k in('Hips','Spine2','Head','LeftArm','LeftForeArm','LeftHand','RightArm','RightForeArm','RightHand','LeftUpLeg','LeftLeg','RightUpLeg','RightLeg')]
    def pol(q): # polowa skretu nadgarstka idzie w przedramie
        for s in('Left','Right'): R=qm(qi(q[:,I[s+'ForeArm']]),q[:,I[s+'Hand']]); t=np.unwrap(np.radians(skret(R,[1,0,0]))); t=np.clip(t,-2.6,2.6); q[:,I[s+'ForeArm']]=qm(q[:,I[s+'ForeArm']],os_(0,.45*t))
        return q
    for slot,naz,d,k,typ,kto in RKS:
        c=K_[k]; q=pol(ciag(np.asarray(c['q'],float))); q=glowa(q,GL[slot]) if slot in GL else q; h=np.asarray(c['h'],float); L,P=np.asarray(c['L'],float),np.asarray(c['P'],float); e=0; a,b=0,len(q)-1; y=-np.angle(np.exp(1j*yaw(q[:,0])).mean()); r=os_(1,np.array(y)); q=qm(r,q); h,L,P=[rot(np.broadcast_to(r,(len(v),4)),v) for v in(h,L,P)]
        if typ=='P':
            e,a,b=najlepsza(q[:,:22],h,GO)
            if e>60: typ,a,b='R',0,len(q)-1
        q,h,L,P=q[a:b+1],h[a:b+1],L[a:b+1],P[a:b+1]; m=np.array([np.median(h[:,0]),0,np.median(h[:,2])]); h,L,P=h-m,L-m,P-m; T=(len(q)-1)/(c['n']-1)*c['T']
        if typ=='P': 
            w=max(8,min(16,len(q)//6)); q,h2=zszyj(q,h,w); _,L=zszyj(q,L,w); _,P=zszyj(q,P,w); h=h2
        print('RK',slot,round(T,1),round(e),end=' | '); o.append(dict(slot=slot,q=q.astype(np.float32),h=h.astype(np.float32),L=L.astype(np.float32),P=P.astype(np.float32),T=T,fps=30.,nazwa=naz,d=d,typ=typ,kto=kto,take='Rokoko '+k[2:],sied=int(slot=='SiedziPrzyStole'),rk=1))
    bib=[dict(nazwa='Rokoko: '+k.replace('Rk','').replace('kobieta_bojowki','luzacki').replace('kobieta_czarna','wesoły').replace('kulturysta','kulturysta').replace('niedzwiedz','spokojny').replace('bokser2','bokser').replace('Idle','spoczynek').replace('Walk','chód'),q=pol(ciag(np.asarray(c['q'],float))).astype(np.float32),h=c['h'],L=c['L'],P=c['P'],T=c['T']) for k,c in K_.items() if k!='idle_medium Scene']
    return o
if __name__=='__main__':
    L=open('/home/claude/brax/py/zycie.py').read().split("L='''")[1].split("'''")[0].split('\n'); wyn=[]; 
    for j,l in enumerate(L):
        n,o,d,c,t0,t1,typ,zl,zp,kto=l.split('|')
        if n not in SP or n in('PijeKawe','SmiejeSie','SiedziZamyslony'): continue
        q,h,T,e=zloz(n,c,float(t0),float(t1),typ,j); wyn.append(zapis(n,q,h,T,nazwa=o,d=d,typ=typ,kto=kto,take=c,sied=int(SP[n][0]=='D' or n in('SiedziNogaNaNoge','SiedziStolek','SiedziZamyslony')))); print(n,round(T,1),round(e),end=' | ',flush=True)
    wyn+=sport(); wyn+=[] if __import__('os').environ.get('BEZ_RK') else rokoko_(); wyn+=moje_(); import rkslot; R2=[] if __import__('os').environ.get('BEZ_RK') else rkslot.zrob(zapis,zszyj); nz_={x['slot'] for x in R2}; __import__('pickle').dump([] if not R2 else __import__('rkcz').zrob(zszyj),open('/home/claude/brax/rkcz.pkl','wb')); wyn=[x for x in wyn if x['slot'] not in nz_]+R2
    # chody: Twoje zatwierdzone nagrania + ulozenie rak
    def reka(q,s,kr,pr):
        g=1 if s=='Left' else -1; ex=np.array([g,0,0.]); w=np.array([g*.2,-.98,.0]); f=lambda v:np.array([g*v[0],v[1],v[2]],float); tu=slerp(np.broadcast_to(np.array([0,0,0,1.]),(len(q),4)),q[:,3],np.full(len(q),.55)); a0=qm(miedzy(w,f(kr)),miedzy(ex,w)); a1=qm(miedzy(w,f(pr)),miedzy(ex,w))
        for k_,a in(('Arm',a0),('ForeArm',a1),('Hand',a1)): q[:,I[s+k_]]=qm(tu,np.broadcast_to(a,(len(q),4)))
        q[:,I[s+'Shoulder']]=q[:,3]; return q
    kob=[c for c in Cw if c['nazwa']=='Walk' and c['zr']=='postac' and re.search('ewa|imprezowiczka',c.get('od',''))]
    for n,o,d,cl,ra,dl,dp,kto in[('Walizka','Idzie z walizką','Ulica',T_['Walking (2)'],[('Right',(.17,-.98,-.04),(.13,-.99,.02))],'relaks','chwyt','podroz'),('IdzieZaRekeK','Idzie za rękę (ona)','Ludzie razem',kob[0],[('Right',(.33,-.94,.02),(.36,-.92,.14))],'relaks','lekko','paraK'),('IdzieZaRekeM','Idzie za rękę (on)','Ludzie razem',T_['Walking (1)'],[('Left',(.33,-.94,.0),(.36,-.92,.12))],'lekko','relaks','paraM'),('IdziePodRekeK','Idzie pod rękę (ona)','Ludzie razem',kob[-1],[('Right',(.36,-.92,.16),(.2,-.02,.98))],'relaks','relaks','paraK'),('IdziePodRekeM','Idzie pod rękę (on)','Ludzie razem',T_['Walking (4)'],[('Left',(.24,-.97,.05),(-.42,.05,.9))],'lekko','relaks','paraM')]:
        q=Q(cl).copy(); m=int(round(cl['T']*30))+1; q=probki(q,m,True); h=probki(np.asarray(cl['h'],float),m)
        for a in ra: q=reka(q,*a)
        P={s:dlon(x,s) for s,x in(('Left',dl),('Right',dp))}; 
        for s in {a[0] for a in ra}: j=0 if s=='Left' else 1; q[:,22+15*j:37+15*j]=qm(np.broadcast_to(q[:,I[s+'Hand']][:,None],(m,15,4)),np.broadcast_to(P[s],(m,15,4)))
        wyn.append(dict(slot=n,q=q.astype(np.float32),h=h.astype(np.float32),L=probki(np.asarray(cl['L'],float),m).astype(np.float32),P=probki(np.asarray(cl['P'],float),m).astype(np.float32),T=cl['T'],fps=30.,nazwa=o,d=d,typ='C',kto=kto,take=cl['nazwa'],sied=0))
    pickle.dump(wyn,open('/home/claude/brax/zycie.pkl','wb')); print('\n',len(wyn))
