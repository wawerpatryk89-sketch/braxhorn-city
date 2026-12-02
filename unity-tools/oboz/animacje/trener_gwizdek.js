// OBÓZ — TRENER: GWIZDEK DO UST (właściciel 2.12.2026, 02:04: „żeby brał do buzi… realistyczne… żeby gwizdał”;
// 02:21: „gwizdek zostaw u niego… stwórz inny gwizdek, niech ma 2 gwizdki… lepiej 2 gwizdki niż jeden chujowy”).
// Model trenera NIE jest zmieniany — gwizdek na piersi zostaje. Trener trzyma DRUGI gwizdek w prawej dłoni:
//   • gwizdek = osobna bryła z kodu (korpus z komorą, ustnik, szczelina, uchwyt na palec), przypięta do kości dłoni,
//   • palce prawej dłoni zaciśnięte na gwizdku (obrót każdego członu w stronę wnętrza dłoni),
//   • gwizd: ręka idzie do ust (dwuczłonowe IK bark–łokieć–nadgarstek w świecie), ustnik staje na wargach, ręka wraca;
//     usta = punkt na twarzy 4,7 cm pod czubkiem nosa, znaleziony na siatce i przypięty do kości głowy,
//   • GWIZD_POMIAR(): ręka w ciele (tułów, głowa) w czasie całego ruchu — zasada bez przenikania.
// Parametry adresu: gwizd=<sekunda startu ruchu w klipie>, znacznik=1 (kulka w punkcie ust, do kontroli).
export default async function(K){ const {THREE,Q,C,sc,os,wp,wq,ustawSwiat,skora,grupy,siatki,nm}=K, V=(x,y,z)=>new THREE.Vector3(x||0,y||0,z||0), K4=()=>new THREE.Quaternion()
  os.updateMatrixWorld(true); const s=siatki[0], g=s.geometry, n=g.attributes.position.count, {P}=skora(grupy[0],true)      // poza T
  // --- usta: wierzchołki głowy przy osi twarzy; czubek nosa = najdalej z przodu w pasie 0,5–7 cm nad stawem głowy
  //     (wyżej najdalej z przodu jest daszek czapki), usta 4,7 cm niżej
  const si=g.attributes.skinIndex, sw=g.attributes.skinWeight, glowa=wp(C.m.Head), wGlowie=[]
  for(let i=0;i<n;i++){ let b=0,w=-1; for(let j=0;j<4;j++){ const x=sw.getComponent(i,j); if(x>w){w=x;b=si.getComponent(i,j)} } if(/^(Head|Neck)/.test(nm(s.skeleton.bones[b]))) wGlowie.push(i) }
  let nos=-1; for(const i of wGlowie) if(Math.abs(P[i*3]-glowa.x)<.03&&P[i*3+1]>glowa.y+.005&&P[i*3+1]<glowa.y+.07&&(nos<0||P[i*3+2]>P[nos*3+2])) nos=i   // pod daszkiem czapki
  const yU=P[nos*3+1]-.047; let zU=-1e9; for(const i of wGlowie) if(Math.abs(P[i*3]-P[nos*3])<.012&&Math.abs(P[i*3+1]-yU)<.006) zU=Math.max(zU,P[i*3+2])
  const ustaT=V(P[nos*3],yU,zU), ustaL=C.m.Head.worldToLocal(ustaT.clone()), TH=C.T.Head.clone()
  console.log('MODEL usta (poza T): nos',[P[nos*3],P[nos*3+1],P[nos*3+2]].map(v=>v.toFixed(3)).join(','),'usta',ustaT.toArray().map(v=>v.toFixed(3)).join(','))
  // --- dłoń: układ dłoni w pozie T (prawa ręka wzdłuż −X, wnętrze dłoni w dół)
  const H=C.m.RightHand, kn=x=>C.m['RightHand'+x], nad=wp(H), i1=wp(kn('Index1')), p1=wp(kn('Pinky1')), m1=wp(kn('Middle1')), k1=wp(kn('Thumb1'))
  let wn=i1.clone().sub(nad).cross(p1.clone().sub(nad)).normalize(); if(wn.y>0) wn.negate()                       // wnętrze dłoni
  const qH0=wq(H), doLok=q=>q.clone().applyQuaternion(qH0.clone().invert())
  const wnL=doLok(wn), palceL=doLok(m1.clone().sub(nad).normalize())
  // --- gwizdek z kodu (metry): korpus z komorą, ustnik, szczelina, uchwyt na palec
  const metalM=new THREE.MeshStandardMaterial({color:0xd4d7db,metalness:.35,roughness:.32}), ciemny=new THREE.MeshStandardMaterial({color:0x111214,roughness:.6})
  const gw=new THREE.Group(); const dodaj=(geo,m,x,y,z,rx,rz)=>{ const o=new THREE.Mesh(geo,m); o.position.set(x,y,z); if(rx) o.rotation.x=rx; if(rz) o.rotation.z=rz; o.castShadow=true; gw.add(o); return o }
  // oś +Z gwizdka = ustnik (do ust); komora z tyłu
  dodaj(new THREE.CylinderGeometry(.0105,.0105,.019,20),metalM,0,0,-.012,0,Math.PI/2)          // komora (walec w poprzek)
  dodaj(new THREE.BoxGeometry(.019,.0125,.026),metalM,0,.004,.004)                               // kanał
  dodaj(new THREE.BoxGeometry(.017,.0075,.012),metalM,0,.0055,.022)                              // ustnik
  dodaj(new THREE.BoxGeometry(.012,.0006,.006),ciemny,0,.0105,-.004)                             // szczelina
  dodaj(new THREE.TorusGeometry(.0085,.0016,8,20),metalM,0,-.016,-.012,0,0).rotation.y=Math.PI/2 // uchwyt na palec
  sc.add(gw)
  // położenie gwizdka w dłoni: między kciukiem a palcem wskazującym, ustnik w stronę „od wnętrza dłoni ku górze kciuka”
  // gwizdek siedzi 2,8 cm za kostką palca wskazującego po stronie kciuka: ustnik wystaje z pięści, pięść nie dochodzi do brody
  const kciukStrona=i1.clone().sub(p1).normalize()                                                // od małego palca do wskazującego
  const srodek=i1.clone().add(kciukStrona.clone().multiplyScalar(.028)).add(wn.clone().multiplyScalar(.016)), srodekL=H.worldToLocal(srodek.clone()), srodR=doLok(srodek.clone().sub(nad))
  const osGw=kciukStrona.clone().multiplyScalar(.95).add(m1.clone().sub(nad).normalize().multiplyScalar(.2)).normalize()   // ustnik wystaje po stronie kciuka
  const mGw=new THREE.Matrix4().lookAt(V(),osGw.clone().negate(),wn.clone().negate()), qGwL=qH0.clone().invert().multiply(K4().setFromRotationMatrix(mGw))
  const ustnikL=V(0,.0055,.028)                                                                    // koniec ustnika w układzie gwizdka
  const znacznik=Q.get('znacznik')?new THREE.Mesh(new THREE.SphereGeometry(.006),new THREE.MeshBasicMaterial({color:0xff2020})):null; if(znacznik) sc.add(znacznik)
  // --- palce: człony zaciśnięte w stronę wnętrza dłoni
  // (oś zgięcia palca liczona RAZ, z pierwszego członu: kierunek palca × wnętrze dłoni — ta sama dla trzech członów;
  //  liczona osobno dla każdego członu odwracała się, gdy palec minął kierunek wnętrza dłoni, i palec się prostował)
  const ZGIECIA={Index:[42,68,48],Middle:[52,78,52],Ring:[58,80,54],Pinky:[62,80,54],Thumb:[16,26,18]}
  function zacisnij(){ const wnS=wnL.clone().applyQuaternion(wq(H)), wsk=wp(kn('Index1'))
    for(const pal in ZGIECIA){ const a1=kn(pal+'1'), a2=kn(pal+'2'); if(!a1||!a2) continue
      const d=wp(a2).sub(wp(a1)).normalize(), cel=pal==='Thumb'?wsk.clone().sub(wp(a1)).normalize():wnS, os_=d.clone().cross(cel); if(os_.lengthSq()<1e-8) continue; os_.normalize()
      for(let j=1;j<=3;j++){ const a=kn(pal+j); if(a) ustawSwiat(a, K4().setFromAxisAngle(os_,ZGIECIA[pal][j-1]*Math.PI/180).multiply(wq(a))) } } }
  // --- ręka do ust — RUCH CZŁOWIEKA, NIE ROBOTA (właściciel 2.12, 02:33: „ręka mu jak robot idzie”):
  //   • start bez skoku: łokieć zaczyna dokładnie tam, gdzie był w klipie, i dopiero przechodzi na zewnątrz,
  //   • zamach: 60 ms lekkiego cofnięcia przed podniesieniem; podniesienie szybkie na początku i wolne przy ustach,
  //   • kolejność stawów: bark i łokieć prowadzą, dłoń obraca się 70 ms później,
  //   • ciało pomaga: bark idzie w górę, klatka lekko skręca i pochyla się do ręki, głowa pochyla się do gwizdka,
  //   • wdech tuż przed gwizdem (klatka w górę), w czasie gwizdu klatka powoli opada,
  //   • opuszczenie: ręka puszcza wolno, przyspiesza jak pod własnym ciężarem i kołysze się przy udzie, zanim stanie.
  const A=C.m.RightArm, F=C.m.RightForeArm, BARK=C.m.RightShoulder, KL=C.m.Spine2, GL=C.m.Head, SZ=C.m.Neck
  const NACHYL=+(Q.get('nachyl')||0), LOKIEC=+(Q.get('lokiec')||1.4), LOKIEC_P=+(Q.get('lokiecp')||.5), ODSTEP=+(Q.get('odstep')||.003), GLOWA=Q.get('glowa')!=null?+Q.get('glowa'):1, KLATKA=Q.get('klatka')!=null?+Q.get('klatka'):1
  const CZAS={w:.52,trzyma:1.30,z:.80,kolysanie:.9}; let START=Q.get('gwizd')!=null?+Q.get('gwizd'):null
  const gl=x=>x<=0?0:x>=1?1:x*x*(3-2*x)
  // waga położenia ręki 0–1 w sekundzie x od startu
  const wPoz=x=>{ if(x<=0) return 0; if(x<CZAS.w){ const u=x/CZAS.w; if(u<.12) return -.035*Math.sin(Math.PI*u/.12); return 1-Math.pow(1-(u-.12)/.88,2.6) }
    if(x<CZAS.w+CZAS.trzyma) return 1; const u=(x-CZAS.w-CZAS.trzyma)/CZAS.z; if(u>=1) return 0; return 1-gl(Math.pow(u,1.6)) }
  const kolys=x=>{ const t=x-(CZAS.w+CZAS.trzyma+CZAS.z*.85); return t<=0||t>CZAS.kolysanie?0:.028*Math.exp(-4.2*t)*Math.sin(2*Math.PI*1.7*t) }
  const wdech=x=>{ const a=x-(CZAS.w-.22); if(a<=0) return 0; if(a<.22) return gl(a/.22); const b=(x-CZAS.w)/CZAS.trzyma; return b>=1?gl(1-(x-CZAS.w-CZAS.trzyma)/.3)*.0:1-.85*gl(Math.min(1,b)) }
  const obroc=(b,os_,st)=>{ if(Math.abs(st)>1e-4) ustawSwiat(b, K4().setFromAxisAngle(os_,st*Math.PI/180).multiply(wq(b))) }
  const aktywny=t=>START!=null&&t>START&&t<START+CZAS.w+CZAS.trzyma+CZAS.z+CZAS.kolysanie
  function doUst(t){ if(!aktywny(t)) return
    const x=t-START, w=wPoz(x), wr=wPoz(x-.07), wc=gl(Math.max(0,Math.min(1,wPoz(x-.03)))), wd=wdech(x)
    const Dk=wq(KL).multiply(C.T.Spine2.clone().invert()), gK=V(0,1,0).applyQuaternion(Dk), pK=V(0,0,1).applyQuaternion(Dk), lK=V(1,0,0).applyQuaternion(Dk)
    // ciało: klatka skręca do prawej ręki i lekko się pochyla, wdech unosi ją; bark w górę; głowa do gwizdka
    obroc(KL,gK,-4*KLATKA*wc); obroc(KL,lK,(2.2*wc-2.4*wd)*KLATKA)
    obroc(BARK,pK,-9*wc-2.5*wd)
    obroc(SZ,lK,3*GLOWA*wc); obroc(GL,lK,6.5*GLOWA*wc); obroc(GL,gK,-3*GLOWA*wc)
    const Dh=wq(GL).multiply(TH.clone().invert()), przod=V(0,0,1).applyQuaternion(Dh), gora=V(0,1,0).applyQuaternion(Dh), lewo=V(1,0,0).applyQuaternion(Dh)
    const usta=GL.localToWorld(ustaL.clone()).add(przod.clone().multiplyScalar(ODSTEP))
    const qH=wq(H), osTeraz=V(0,0,1).applyQuaternion(qH.clone().multiply(qGwL))
    const nach=NACHYL*Math.PI/180, osChce=przod.clone().multiplyScalar(-Math.cos(nach)).add(gora.clone().multiplyScalar(Math.sin(nach))).normalize()
    let qCel=K4().setFromUnitVectors(osTeraz,osChce).multiply(qH)
    const wnTeraz=wnL.clone().applyQuaternion(qCel), wnChce=gora.clone().multiplyScalar(-.35).add(lewo.clone().multiplyScalar(.9)).normalize()
    const rzut=v=>v.clone().sub(osChce.clone().multiplyScalar(v.dot(osChce))).normalize(), a1=rzut(wnTeraz), a2=rzut(wnChce)
    qCel=K4().setFromAxisAngle(osChce,Math.atan2(a1.clone().cross(a2).dot(osChce),a1.dot(a2))).multiply(qCel)
    const ustnikS=ustnikL.clone().applyQuaternion(qCel.clone().multiply(qGwL)), srodS=srodR.clone().applyQuaternion(qCel)
    const S=wp(A), E0=wp(F), W0=wp(H), L1=S.distanceTo(E0), L2=E0.distanceTo(W0), luk=Math.sin(Math.PI*Math.max(0,Math.min(1,w)))
    // tor nadgarstka: od pozy klipu do ust łukiem przed klatką; po opuszczeniu kołysanie przód–tył
    const nadCel=W0.clone().lerp(usta.clone().sub(ustnikS).sub(srodS),w).add(pK.clone().multiplyScalar(.12*luk+kolys(x))).add(lK.clone().multiplyScalar(-.045*luk))
    // biegun łokcia: na starcie kierunek z klipu, przy ustach — w dół i na zewnątrz
    const b0=E0.clone().sub(S).normalize(), b1=gora.clone().multiplyScalar(-.8).add(lewo.clone().multiplyScalar(-LOKIEC)).add(przod.clone().multiplyScalar(LOKIEC_P)).normalize()
    const biegun0=b0.lerp(b1,gl(Math.max(0,Math.min(1,w*1.25)))), qA0=A.quaternion.clone(), qF0=F.quaternion.clone(), qHc=qH.clone().slerp(qCel,Math.max(0,Math.min(1,wr)))
    const rozwiaz=cel=>{ A.quaternion.copy(qA0); F.quaternion.copy(qF0); A.updateMatrixWorld(true)
      let d=cel.clone().sub(S); const D=Math.min(d.length(),(L1+L2)*.995); d.normalize()
      const a=(L1*L1-L2*L2+D*D)/(2*D), h=Math.sqrt(Math.max(0,L1*L1-a*a)), pb=biegun0.clone().sub(d.clone().multiplyScalar(biegun0.dot(d))).normalize()
      const E=S.clone().add(d.clone().multiplyScalar(a)).add(pb.multiplyScalar(h)), Wt=S.clone().add(d.clone().multiplyScalar(D))
      ustawSwiat(A, K4().setFromUnitVectors(E0.clone().sub(S).normalize(),E.clone().sub(S).normalize()).multiply(wq(A)))
      // łokieć jest zawiasem: przedramię trafia w cel przez OBRÓT RAMIENIA WOKÓŁ WŁASNEJ OSI (rotacja kości ramiennej)
      // i samo zgięcie, a nie przez skręcanie w łokciu — inaczej bark i biceps „uciekają”
      const u=wp(F).sub(wp(A)).normalize(), f=wp(H).sub(wp(F)), gg=Wt.clone().sub(wp(F)), fp=f.clone().sub(u.clone().multiplyScalar(f.dot(u))), gp=gg.clone().sub(u.clone().multiplyScalar(gg.dot(u)))
      if(fp.length()>1e-4&&gp.length()>1e-4){ const sila=Math.min(1,Math.min(fp.length(),gp.length())/(.3*L2)); ustawSwiat(A, K4().setFromAxisAngle(u,sila*Math.atan2(fp.clone().cross(gp).dot(u),fp.dot(gp))).multiply(wq(A))) }
      const E1=wp(F), W1=wp(H); ustawSwiat(F, K4().setFromUnitVectors(W1.sub(E1).normalize(),Wt.clone().sub(E1).normalize()).multiply(wq(F)))
      ustawSwiat(H,qHc) }
    rozwiaz(nadCel)
    // BLOKADA CIAŁA w ruchu: jeśli dłoń albo przedramię wchodzi w tułów lub głowę, ręka jest ustawiana od nowa:
    if(K.cialo&&w>.02){ os.updateMatrixWorld(true); K.cialo(); const cel=nadCel.clone()
      // najpierw łokieć na zewnątrz i w górę (ustnik zostaje na wargach), dopiero potem odsunięcie nadgarstka
      for(let it=0;it<9;it++){ K.skin(K.iR[2]); const g=K.najglebiej(2); if(!(g.gl>.0008)) break
        if(it<4) biegun0.add(lewo.clone().multiplyScalar(-.3)).add(gora.clone().multiplyScalar(.12)).normalize(); else cel.add(g.n.clone().multiplyScalar(g.gl+.003))
        rozwiaz(cel); os.updateMatrixWorld(true) } } }

  const waga=t=>START==null?0:wPoz(t-START)
  K.poPozie((k,t)=>{ doUst(t); zacisnij(); os.updateMatrixWorld(true)
    gw.position.copy(H.localToWorld(srodekL.clone())); gw.quaternion.copy(wq(H).multiply(qGwL)); gw.updateMatrixWorld(true)
    if(znacznik) znacznik.position.copy(C.m.Head.localToWorld(ustaL.clone())) })
  window.GWIZD_START=t=>{ START=t; return CZAS }
  window.GWIZD_POMIAR=async(sciezka,od,doo,krok)=>{ const k=await K.klip(sciezka); let L=0,Pp=0,tn=0,odl=1e9; for(let t=od;t<=doo+1e-6;t+=krok){ K.ustaw(k,t); const [l,p]=K.wCiele(); if(p>Pp) tn=t; L=Math.max(L,l); Pp=Math.max(Pp,p)
      if(waga(t)>=1){ const u=C.m.Head.localToWorld(ustaL.clone()), tip=gw.localToWorld(ustnikL.clone()); odl=Math.min(odl,u.distanceTo(tip)) } }
    return {lewaCm:+(L*100).toFixed(1),prawaCm:+(Pp*100).toFixed(1),najgorszaS:+tn.toFixed(2),ustnikOdUstMm:+(odl*1000).toFixed(1)} } }
