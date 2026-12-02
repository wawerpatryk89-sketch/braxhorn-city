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
  const kciukStrona=i1.clone().sub(p1).normalize()                                                // od małego palca do wskazującego
  const srodek=i1.clone().add(kciukStrona.clone().multiplyScalar(.016)).add(wn.clone().multiplyScalar(.016)), srodekL=H.worldToLocal(srodek.clone()), srodR=doLok(srodek.clone().sub(nad))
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
  // --- ręka do ust
  const A=C.m.RightArm, F=C.m.RightForeArm, plynnie=x=>x<=0?0:x>=1?1:x*x*(3-2*x)
  const NACHYL=+(Q.get('nachyl')||0), LOKIEC=+(Q.get('lokiec')||1.4), LOKIEC_P=+(Q.get('lokiecp')||.5), ODSTEP=+(Q.get('odstep')||.003), CZAS={w:.55,trzyma:1.25,z:.6}; let START=Q.get('gwizd')!=null?+Q.get('gwizd'):null
  const waga=t=>{ if(START==null) return 0; const x=t-START; return x<0?0:x<CZAS.w?plynnie(x/CZAS.w):x<CZAS.w+CZAS.trzyma?1:plynnie(1-(x-CZAS.w-CZAS.trzyma)/CZAS.z) }
  function doUst(w){ if(w<=0) return
    const Dh=wq(C.m.Head).multiply(TH.clone().invert()), przod=V(0,0,1).applyQuaternion(Dh), gora=V(0,1,0).applyQuaternion(Dh), lewo=V(1,0,0).applyQuaternion(Dh)
    const usta=C.m.Head.localToWorld(ustaL.clone()).add(przod.clone().multiplyScalar(ODSTEP))
    // docelowy obrót dłoni: wnętrze dłoni do twarzy, palce w górę i do środka; ustnik (strona kciuka) celuje w usta
    const qH=wq(H), osTeraz=V(0,0,1).applyQuaternion(qH.clone().multiply(qGwL))
    // ustnik w usta lekko od dołu (NACHYL stopni), żeby pięść została przed brodą i pod ustami, a nie w brodzie
    const nach=NACHYL*Math.PI/180, osChce=przod.clone().multiplyScalar(-Math.cos(nach)).add(gora.clone().multiplyScalar(Math.sin(nach))).normalize()
    let qCel=K4().setFromUnitVectors(osTeraz,osChce).multiply(qH)
    const wnTeraz=wnL.clone().applyQuaternion(qCel), wnChce=gora.clone().multiplyScalar(-.35).add(lewo.clone().multiplyScalar(.9)).normalize()
    const rzut=v=>v.clone().sub(osChce.clone().multiplyScalar(v.dot(osChce))).normalize(), a1=rzut(wnTeraz), a2=rzut(wnChce)
    qCel=K4().setFromAxisAngle(osChce,Math.atan2(a1.clone().cross(a2).dot(osChce),a1.dot(a2))).multiply(qCel)   // skręt wokół osi ustnika
    const ustnikS=ustnikL.clone().applyQuaternion(qCel.clone().multiply(qGwL)), srodS=srodR.clone().applyQuaternion(qCel)
    // ręka idzie łukiem przed klatką (nie po tułowiu): cel nadgarstka i obrót dłoni przechodzą płynnie od pozy klipu do ust
    const W00=wp(H), nadCel=W00.clone().lerp(usta.clone().sub(ustnikS).sub(srodS),w).add(przod.clone().multiplyScalar(.13*Math.sin(Math.PI*w))).add(lewo.clone().multiplyScalar(-.05*Math.sin(Math.PI*w)))
    qCel=qH.clone().slerp(qCel,w)
    // IK: bark S, łokieć w dół i na zewnątrz
    const S=wp(A), E0=wp(F), W0=wp(H), L1=S.distanceTo(E0), L2=E0.distanceTo(W0); let d=nadCel.clone().sub(S); const D=Math.min(d.length(),(L1+L2)*.995); d.normalize()
    const a=(L1*L1-L2*L2+D*D)/(2*D), h=Math.sqrt(Math.max(0,L1*L1-a*a)), biegun=gora.clone().multiplyScalar(-.8).add(lewo.clone().multiplyScalar(-LOKIEC)).add(przod.clone().multiplyScalar(LOKIEC_P))
    const pb=biegun.sub(d.clone().multiplyScalar(biegun.dot(d))).normalize(), E=S.clone().add(d.clone().multiplyScalar(a)).add(pb.multiplyScalar(h)), Wt=S.clone().add(d.clone().multiplyScalar(D))
    ustawSwiat(A, K4().setFromUnitVectors(E0.clone().sub(S).normalize(),E.clone().sub(S).normalize()).multiply(wq(A)))
    const E1=wp(F), W1=wp(H); ustawSwiat(F, K4().setFromUnitVectors(W1.sub(E1).normalize(),Wt.clone().sub(E1).normalize()).multiply(wq(F)))
    ustawSwiat(H,qCel) }
  K.poPozie((k,t)=>{ doUst(waga(t)); zacisnij(); os.updateMatrixWorld(true)
    gw.position.copy(H.localToWorld(srodekL.clone())); gw.quaternion.copy(wq(H).multiply(qGwL)); gw.updateMatrixWorld(true)
    if(znacznik) znacznik.position.copy(C.m.Head.localToWorld(ustaL.clone())) })
  window.GWIZD_START=t=>{ START=t; return CZAS }
  window.GWIZD_POMIAR=async(sciezka,od,doo,krok)=>{ const k=await K.klip(sciezka); let L=0,Pp=0,tn=0,odl=1e9; for(let t=od;t<=doo+1e-6;t+=krok){ K.ustaw(k,t); const [l,p]=K.wCiele(); if(p>Pp) tn=t; L=Math.max(L,l); Pp=Math.max(Pp,p)
      if(waga(t)>=1){ const u=C.m.Head.localToWorld(ustaL.clone()), tip=gw.localToWorld(ustnikL.clone()); odl=Math.min(odl,u.distanceTo(tip)) } }
    return {lewaCm:+(L*100).toFixed(1),prawaCm:+(Pp*100).toFixed(1),najgorszaS:+tn.toFixed(2),ustnikOdUstMm:+(odl*1000).toFixed(1)} } }
