// SIŁOWNIA I OBÓZ: każde ćwiczenie to nagranie prawdziwego człowieka. Ciało zostaje takie, jak nagrane.
// Liczony jest sprzęt: drążek, sztanga, ławka i skrzynia stają dokładnie tam, gdzie ta postać ma dłonie, plecy i stopy.
// Układ: x przód, y góra, z prawa; metry. Sprzęt idzie razem z ruchem w r.sprzet (rodzaj, wymiary, tor).
(function(w){
const T=w.Pojazd||(typeof require!=='undefined'&&require('./siodla.js')),G=w.Gra,{sub,dod,il,dl,nrm,krz,mi,mi3,cl,S,inv,osR,od,nlq,mul,rot,qs,qu,obr,poza,dlon,LH,PH,LS,PS,NK,glp}=T._,RD=Math.PI/180,Y90=osR([0,1,0],Math.PI/2);
const E={
 // --- drążek i poręcze ---
 podciaganie:{nazwa:'Podciąga się na drążku',nr:2293,petla:1,sur:1,typ:'drazek',zr:'film'},
 rozbujanie:{nazwa:'Podciąga się z rozbujaniem',nr:2287,petla:1,sur:1,typ:'drazek',reka:'przed',zr:'CMU'},
 hustanie:{nazwa:'Huśta się na drążku',nr:2285,petla:1,sur:1,typ:'drazek',reka:'przed',zr:'CMU'},
 porecze:{nazwa:'Trzyma się na poręczach',nr:2288,petla:1,sur:1,typ:'porecze',zr:'CMU'},
 // --- sztanga ---
 wyciskanie:{nazwa:'Wyciska na ławce',nr:2292,petla:1,sur:1,stopy:1,typ:'sztanga',lawka:1,pchaj:'gora',zr:'film'},
 nadglowe:{nazwa:'Wyciska nad głowę',nr:2296,petla:1,sur:1,stopy:1,typ:'sztanga',pchaj:'przod',zr:'film'},
 martwy:{nazwa:'Martwy ciąg',nr:2294,petla:1,sur:1,stopy:1,typ:'sztanga',pchaj:'przod',zr:'film'},
 wioslowanie:{nazwa:'Wiosłuje sztangą',nr:2295,petla:1,sur:1,stopy:1,typ:'sztanga',pchaj:'przod',zr:'film'},
 przysiad:{nazwa:'Przysiady ze sztangą',nr:2,petla:1,typ:'sztanga',kark:1},
 rwanie:{nazwa:'Rwanie sztangi',nr:150,petla:1,typ:'sztanga',pchaj:'przod'},
 sumo:{nazwa:'Podciąga sztangę pod brodę',nr:163,petla:1,typ:'sztanga',pchaj:'przod'},
 // --- hantle, kettlebell ---
 biceps:{nazwa:'Biceps z hantlami',nr:5,petla:1,typ:'hantle'},
 barki:{nazwa:'Unosi hantle przed siebie',nr:51,petla:1,typ:'hantle'},
 kettlebell:{nazwa:'Huśta kettlebell',nr:84,petla:1,typ:'kettel'},
 // --- bez sprzętu ---
 pompki:{nazwa:'Pompki',nr:2289,petla:1,sur:1,typ:'mata',plask:1,zr:'CMU'},
 burpee:{nazwa:'Burpee',nr:18,petla:1,typ:'mata'},
 pajacyki:{nazwa:'Pajacyki',nr:83,petla:1,typ:null},
 skakanka:{nazwa:'Skacze na skakance',nr:1953,petla:1,typ:'skakanka'},
 pistolet:{nazwa:'Przysiad na jednej nodze',nr:599,petla:1,typ:null},
 wykroki:{nazwa:'Wykroki',nr:2291,cz:[0,12.3],petla:1,typ:null,zr:'CMU'},
 joga:{nazwa:'Joga: powitanie słońca',nr:2290,petla:1,typ:'mata',zr:'CMU'},
 // --- skrzynia, sanie ---
 skoki:{nazwa:'Skacze po kwadracie',nr:2284,cz:[1.2,3.6],petla:0,typ:null,zr:'CMU'},
 sanie:{nazwa:'Pcha ciężkie sanie',nr:2280,cz:[1.5,9.2],petla:0,prosto:1,typ:'sanie',zr:'CMU'}
};
const wytnij=(c,a,b)=>{const f=(c.m-1)/c.T,i=Math.round(a*f),e=Math.min(c.m,Math.round(b*f)+1),r={...c,m:e-i,T:(e-i-1)/f};for(const[k,n]of[['q',NK*4],['h',3],['L',3],['P',3]])if(c[k])r[k]=c[k].subarray(i*n,e*n);delete r.skos;delete r._sz;return r};
// --- skóra postaci: gdzie naprawdę jest ciało, żeby sztanga nie przechodziła przez pierś ani uda ---
const TUL=new Set([0,1,2,3,4,5,6,14,10,11,18,19]),SK=new WeakMap();
const skora=sz=>{let s=SK.get(sz);if(s)return s;const m=sz.m,nv=m.pos.length/3,ri=m.rest.map(r=>inv(r.slice(3))),kosc={};sz.k.forEach((b,j)=>{if(b>=0&&kosc[b]===undefined)kosc[b]=j});const o=[];for(let i=0;i<nv;i++){let w=-1,k=0,su=0;for(let a=0;a<4;a++){su+=m.W[i*4+a];if(m.W[i*4+a]>w){w=m.W[i*4+a];k=m.J[i*4+a]}}let b=k;while(b>=0&&kosc[b]===undefined)b=m.par[b];if(!TUL.has(kosc[b]))continue;const g=[];for(let a=0;a<4;a++){const x=m.W[i*4+a]/su;if(x<.06)continue;const j=m.J[i*4+a],r=m.rest[j];g.push([j,x,rot(ri[j],[m.pos[i*3]-r[0],m.pos[i*3+1]-r[1],m.pos[i*3+2]-r[2]])])}o.push([kosc[b],g])}
 const kr=Math.max(1,Math.floor(o.length/5200));s=o.filter((_,i)=>i%kr===0);SK.set(sz,s);return s};
const punktyS=(sz,q,h)=>{sz.poza(q,0,h,NaN);return skora(sz).map(([j,g])=>{let x=0,y=0,z=0,s=0;for(const[b,w_,v]of g){const p=rot(sz.W[b],v),P=sz.Pz[b];x+=w_*(P[0]+p[0]);y+=w_*(P[1]+p[1]);z+=w_*(P[2]+p[2]);s+=w_}return[x/s,y/s,z/s,j]})};
// ---------- jedno ćwiczenie ----------
async function zrob(ak,sz,m,klip){const e=E[ak];if(!e)throw new Error(ak);await T.luz(sz,klip);let c=await klip(e.nr);if(e.cz)c=wytnij(c,...e.cz);
 const u=1/m,b=sz.biodraY,dz=[0,1].map(i=>{const d=dlon(sz,i);/* rękawice: kości palców leżą inaczej, wtedy dłoń liczona z samej ręki */return d.n[1]<-.7?d:{d:Math.max(d.d,.055*(1/m)),f:[i?-1:1,0,0],n:[0,-1,0],k:[0,0,1]}}),ak_=sz.stopaY,R_=j=>sz.rest[sz.k[j]].slice(0,3),F=[];
 const punkt=(q,sd,P)=>{const j=sd?PH:LH,x=qs(q,j),d=dz[sd];return dod(dod(P(j),rot(x,d.f),d.d*.95),rot(x,d.n),.026*u)};
 const dopisz=(q,H)=>{const P=poza(sz,q,[H[0]/b,H[1]/b-1,H[2]/b]);F.push({q,H,L:P(LS),R:P(PS),dL:punkt(q,0,P),dP:punkt(q,1,P),J:Array.from({length:22},(_,j)=>P(j))})};
 // surowe: ciało prosto z nagrania. Reszta przechodzi przez zwykły przepis narzędzia (stopy bez ślizgania)
 const Nh=[];let f=30;if(e.sur){const N=T._.nag(c,sz);for(const z of N.F)Nh.push([z.q,z.H])}
 else{const r=G.gotowy(c,{petla:!!e.petla,stopy:true},sz,null);f=r.fps;for(let i=0;i<r.n;i++){const dy=sz.poza(r.q,i*208,[r.h[i*3],r.h[i*3+1],r.h[i*3+2]],r.st[i]),p=sz.Pz[sz.k[0]],H=rot(Y90,[p[0],p[1]+(dy||0),p[2]]),q=Array.from(r.q.subarray(i*208,i*208+208));for(let j=0;j<NK;j++)obr(q,j,Y90);Nh.push([q,H])}if(e.petla)Nh.push([Nh[0][0].slice(),Nh[0][1].slice()])}
 // droga w nagraniu szła trochę na ukos: całość obrócona o jeden kąt, zmierzony z drogi bioder
 if(e.prosto){const A=Nh[0][1],B=Nh[Nh.length-1][1],R=osR([0,1,0],Math.atan2(B[2]-A[2],B[0]-A[0]));for(const z of Nh){for(let j=0;j<NK;j++)obr(z[0],j,R);z[1]=rot(R,z[1])}}
 // pętla: gdy koniec nagrania nie schodzi się z początkiem, różnica rozłożona jest równo na ostatnie pół sekundy
 const n=Nh.length;let szew=0;if(e.petla&&e.sur){const A=Nh[0],B=Nh[n-1],K=Math.min(n>>1,Math.round(f*.5)),D=[];for(let j=0;j<NK;j++){const d=mul(qs(A[0],j),inv(qs(B[0],j)));D.push(d[3]<0?d.map(x=>-x):d);if(j<22)szew=Math.max(szew,2*Math.acos(Math.min(1,Math.abs(d[3])))/RD)}const dh=sub(A[1],B[1]);for(let k=0;k<=K;k++){const i=n-1-k,g=1-k/K,s=g*g*(3-2*g),q=Nh[i][0]=Nh[i][0].slice();for(let j=0;j<NK;j++)obr(q,j,nlq([0,0,0,1],D[j],s));Nh[i][1]=dod(Nh[i][1],dh,s)}}
 // środek ćwiczenia w zerze
 const sx=Nh.reduce((s,x)=>s+x[1][0],0)/n,sz0=Nh.reduce((s,x)=>s+x[1][2],0)/n;for(const[q,H]of Nh)dopisz(q,[H[0]-sx,H[1],H[2]-sz0]);
 const med=a=>{a=[...a].sort((x,y)=>x-y);return a[a.length>>1]},ruszaj=(i,d)=>{const z=F[i];for(const k of['H','L','R','dL','dP'])z[k]=dod(z[k],d);z.J=z.J.map(p=>dod(p,d))},wsz=d=>{for(let i=0;i<n;i++)ruszaj(i,d)};
 const sprz=[],rl=F.map(()=>[]),rp=F.map(()=>[]),nogi=F.map(()=>[null,null]),pom={szew},M=v=>v.map(x=>x*m);
 // stopy stoją cały czas w jednym miejscu: miejsce = środek z nagrania
 if(e.stopy){wsz([0,ak_-med(F.flatMap(z=>[z.L[1],z.R[1]])),0]);const L=[0,1,2].map(k=>med(F.map(z=>z.L[k]))),R=[0,1,2].map(k=>med(F.map(z=>z.R[k])));L[1]=R[1]=ak_;for(let i=0;i<n;i++)nogi[i]=[{p:L,w:1},{p:R,w:1}];
  // inne proporcje nóg niż u nagranego: biodra schodzą o tyle, żeby obie stopy zostały na ziemi
  const br=F.map(z=>{let g=0;for(const[a,p]of[[10,L],[18,R]]){const l=(dl(sub(R_(a+1),R_(a)))+dl(sub(R_(a+2),R_(a+1))))*.990,d=sub(z.J[a],p);g=Math.max(g,d[1]-Math.sqrt(Math.max(0,l*l-d[0]*d[0]-d[2]*d[2])))}return g}),ob=br.map((_,i)=>{let x=0;for(let k=-4;k<=4;k++)x=Math.max(x,br[e.petla?((i+k)%(n-1)+n-1)%(n-1):cl(i+k,0,n-1)]);return x}),w_=glp(ob,5,!!e.petla);for(let i=0;i<n;i++)ruszaj(i,[0,-w_[i],0]);pom.biodra=Math.max(...w_)*m}
 const sr=i=>mi3(F[i].dL,F[i].dP,.5),pol=()=>med(F.map(z=>Math.abs(z.dP[2]-z.dL[2])/2));
 // kciuk po której stronie: jeden znak na całe ćwiczenie
 const znak=[0,1].map(sd=>F.reduce((a,z)=>{const x=qs(z.q,sd?PH:LH),d=dz[sd];return a+krz(rot(x,d.n),rot(x,d.f))[2]},0));
 // dłoń zamknięta na drążku: palce w poprzek drążka, kierunek dłoni z nagrania albo z przedramienia
 const naDrazku=(i,sd,p,os_,tryb)=>{const z=F[i],q=z.q,j=sd?PH:LH,x=qs(q,j),d=dz[sd];let f0=rot(x,d.f);if(tryb==='przed'){f0=nrm(sub(z.J[j],z.J[j-1]))}const k=znak[sd]<0?os_.map(v=>-v):os_;const kk=tryb==='przed'?[0,0,1]:k;let Fk=nrm(dod(f0,kk,-il(f0,kk)));
  // nadgarstek zgięty najwyżej o 55 stopni: dłoń obraca się wokół drążka w stronę przedramienia
  const fa=sub(z.J[j],z.J[j-1]),fp=dod(fa,kk,-il(fa,kk)),lf=dl(fp)/(dl(fa)||1);if(lf>.3){const t=Math.atan2(il(krz(nrm(fp),Fk),kk),il(nrm(fp),Fk)),G_=55*RD;if(Math.abs(t)>G_)Fk=rot(osR(kk,(Math.abs(t)-G_)*-Math.sign(t)*Math.min(1,(lf-.3)/.3)),Fk)}return{p,g:.95,F:Fk,N:krz(Fk,kk),ch:'drazek',w:1}};
 if(e.typ==='drazek'){// drążek wisi nieruchomo, całe ciało jedzie sztywno tak, żeby dłonie były na nim
  const s0=pol();for(let i=0;i<n;i++)ruszaj(i,sr(i).map(x=>-x));let lo=9;for(let i=0;i<n;i+=2){const P=poza(sz,F[i].q,[F[i].H[0]/b,F[i].H[1]/b-1,F[i].H[2]/b]);for(const j of[12,13,20,21])lo=Math.min(lo,P(j)[1])}const hb=-lo+ak_+.05*u;wsz([0,hb,0]);
  for(let i=0;i<n;i++){rl[i]=[naDrazku(i,0,[0,hb,-s0],[0,0,1],e.reka)];rp[i]=[naDrazku(i,1,[0,hb,s0],[0,0,1],e.reka)]}sprz.push({typ:'drazek',y:hb*m,sz:Math.max(1.1,s0*m*2+.5)})}
 if(e.typ==='porecze'){const s0=pol();for(let i=0;i<n;i++)ruszaj(i,sr(i).map(x=>-x));let lo=9;for(let i=0;i<n;i+=2){const P=poza(sz,F[i].q,[F[i].H[0]/b,F[i].H[1]/b-1,F[i].H[2]/b]);for(const j of[12,13,20,21])lo=Math.min(lo,P(j)[1])}const hb=-lo+ak_+.05*u;wsz([0,hb,0]);
  for(let i=0;i<n;i++)for(const sd of[0,1]){const z=sd?1:-1;(sd?rp:rl)[i]=[{p:[0,hb,z*s0],g:.62,F:nrm([.10,-.38,z*.92]),N:nrm([.05,-.92,-z*.38]),ch:'drazek',w:1}]}sprz.push({typ:'porecze',y:hb*m,z:s0*m})}
 if(e.typ==='sztanga'){const s0=pol(),ro=.020*u;let X=F.map((_,i)=>sr(i)[0]),Y=F.map((_,i)=>sr(i)[1]);const pt=!!e.petla;X=glp(X,2,pt);Y=glp(Y,2,pt);X[n-1]=pt?X[0]:X[n-1];Y[n-1]=pt?Y[0]:Y[n-1];
  // sztanga leży na karku: z miejsca dłoni zsuwa się w dół i do przodu, aż oprze się na plecach i karku, i dalej jedzie razem z klatką
  if(e.kark&&sz.m){const inK=(i,p)=>{const P=F[i].J[3];return rot(inv(qs(F[i].q,3)),sub(p,P))},z=inK(0,[X[0],Y[0],0]),sr_=F.map((_,i)=>inK(i,[X[i],Y[i],0]));let yy=med(sr_.map(v=>v[1])),zz=med(sr_.map(v=>v[2]));const V=punktyS(sz,F[0].q,[F[0].H[0]/b,F[0].H[1]/b-1,F[0].H[2]/b]).filter(v=>[2,3,4,5,6,14].includes(v[3])).map(v=>inK(0,v)).filter(v=>Math.abs(v[0])<.11*u);/* zarys pleców dla toczącego się drążka; drążek zsuwa się tam, gdzie plecy są strome, staje tam, gdzie robi się półka (spadek poniżej 45 stopni) */const k=.004*u,y0=inK(0,F[0].J[4])[1]+.05*u,zar=y=>{let z_=.10*u;for(const v of V){const d=Math.abs(v[1]-y);if(d<ro)z_=Math.min(z_,v[2]-Math.sqrt(ro*ro-d*d))}return z_};const yb=(inK(0,F[0].J[7])[1]+inK(0,F[0].J[15])[1])/2+.01*u;let y_=y0;for(;y_-k>yb;y_-=k)if(zar(y_)-zar(y_-4*k)>4*k)break;yy=y_;/* włosy: drążek wchodzi we włosy, a nie odjeżdża od pleców */zz=Math.max(zar(y_),zz-.07*u);for(let i=0;i<n;i++){const p=dod(F[i].J[3],rot(qs(F[i].q,3),[0,yy,zz]));X[i]=p[0];Y[i]=p[1]}pom.kark=[yy*m,zz*m,med(F.map((z,i)=>Math.hypot(X[i]-sr(i)[0],Y[i]-sr(i)[1])))*m]}
  // ile sztanga musi się odsunąć, żeby nie wchodzić w ciało
  const P=new Array(n).fill(0),pl=.030*u,kr=Math.max(1,Math.floor(n/60)),licz=(x,y,i)=>{const V=punktyS(sz,F[i].q,[F[i].H[0]/b,F[i].H[1]/b-1,F[i].H[2]/b]);let g=0;for(const v of V){if(e.pchaj==='gora'){if(Math.abs(v[0]-x)<pl)g=Math.max(g,v[1]+ro-y)}else if(Math.abs(v[1]-y)<pl)g=Math.max(g,e.pchaj==='tyl'?x-(v[0]-ro):v[0]+ro-x)}return g};
  if(sz.m&&e.pchaj){for(let i=0;i<n;i+=kr)P[i]=licz(X[i],Y[i],i);for(let i=0;i<n;i++)if(i%kr){const a=i-i%kr,c_=Math.min(n-1,a+kr);P[i]=mi(P[a],P[c_]||P[a],(i-a)/kr)}if(pt)P[n-1]=P[0];const ob=P.map((_,i)=>{let x=0;for(let k=-3;k<=3;k++){const j=pt?((i+k)%(n-1)+n-1)%(n-1):cl(i+k,0,n-1);x=Math.max(x,P[j])}return x}),W=glp(ob,4,pt);pom.odsun=Math.max(...W)*m;for(let i=0;i<n;i++){if(e.pchaj==='gora')Y[i]+=W[i];else X[i]+=W[i]}
   // odsunięta sztanga jedzie po łuku wokół barków: łokcie zostają tak wyprostowane, jak w nagraniu
   if(e.pchaj==='przod')for(let i=0;i<n;i++){const B=mi3(F[i].J[7],F[i].J[15],.5),x0=X[i]-W[i]-B[0],y0=Y[i]-B[1],x1=X[i]-B[0],r2=x0*x0+y0*y0;if(x1*x1+y0*y0>r2)Y[i]=B[1]+Math.sign(y0)*Math.sqrt(Math.max(0,r2-x1*x1))}}
  for(let i=0;i<n;i++){rl[i]=[naDrazku(i,0,[X[i],Y[i],-s0],[0,0,1])];rp[i]=[naDrazku(i,1,[X[i],Y[i],s0],[0,0,1])]}const mn=Math.min(...Y)*m;sprz.push({typ:'sztanga',tor:X.map((x,i)=>[x*m,Y[i]*m,0]),r:Math.min(.225,mn-.004)});pom.sztanga=[mn,Math.max(...Y)*m,s0*m]}
 if(e.typ==='sanie'){const s0=pol(),y=med(F.map((_,i)=>sr(i)[1])),z0=med(F.map((_,i)=>sr(i)[2])),X=glp(F.map((_,i)=>sr(i)[0]),3,false);for(let i=0;i<n;i++){ruszaj(i,[0,0,-z0]);rl[i]=[naDrazku(i,0,[X[i],y,-s0],[0,0,1])];rp[i]=[naDrazku(i,1,[X[i],y,s0],[0,0,1])]}sprz.push({typ:'sanie',y:y*m,z:s0*m,tor:X.map(x=>x*m)});pom.sanie=[y*m,(X[n-1]-X[0])*m]}
 if(e.lawka){let lo=9,x0=9,x1=-9;for(let i=0;i<n;i+=3){for(const v of punktyS(sz,F[i].q,[F[i].H[0]/b,F[i].H[1]/b-1,F[i].H[2]/b]))if(v[3]<4||v[3]===5){if(v[3]<4)lo=Math.min(lo,v[1]);if(Math.abs(v[2])<.14*u){x0=Math.min(x0,v[0]);if(v[3]===0)x1=Math.max(x1,v[0])}}}const t=sprz[0].tor,g=t.reduce((a,x)=>x[1]>a[1]?x:a,t[0]);sprz.push({typ:'lawka',y:lo*m,x0:x0*m-.06,x1:(F[0].H[0]+.02*u)*m,stojak:[g[0]-.22,g[1]-.10]});pom.lawka=lo*m}
 if(e.typ==='hantle'||e.typ==='kettel'){const tor=[[],[]];if(e.typ==='hantle')for(let i=0;i<n;i++)for(const sd of[0,1]){const z=F[i],p=sd?z.dP:z.dL;(sd?rp:rl)[i]=[{p,od:p,ch:'drazek',w:1}]}
  else{const s0=Math.min(pol(),.055*u);for(let i=0;i<n;i++){const c_=sr(i);rl[i]=[naDrazku(i,0,[c_[0],c_[1],c_[2]-s0],[0,0,1])];rp[i]=[naDrazku(i,1,[c_[0],c_[1],c_[2]+s0],[0,0,1])]}}
  sprz.push({typ:e.typ,tor})}
 if(e.plask){const A=[0,1].map(sd=>[0,1,2].map(k=>med(F.map(z=>(sd?z.dP:z.dL)[k]))));const mn=A.map(a=>a[1]);wsz([0,0,0]);pom.dlonie=mn.map(x=>x*m)}
 // ---------- ciało dokładnie z nagrania, ręce i nogi dosunięte tylko tyle, ile brakuje ----------
 const st=F.map((z,i)=>({q:z.q,h:z.H,L:nogi[i][0],R:nogi[i][1],rl:rl[i],rp:rp[i]})),W={b,u,dz};let r=T.wierny(W,{},sz,m,st,f,!!e.petla,ak,{palce:!e.sur&&!e.zr});
 // drążek i poręcze stoją: gdy ręka nie dosięga, całe ciało zsuwa się do nich sztywno
 if(e.typ==='porecze'||e.typ==='drazek')for(let t=0;t<4;t++){const br=Math.max(...r.brak.map(x=>Math.max(x[0],x[1])));if(br<.004)break;const d=br*u*1.05*(e.typ==='drazek'?1:-1);wsz([0,d,0]);r=T.wierny(W,{},sz,m,F.map((z,i)=>({q:z.q,h:z.H,rl:rl[i].map(x=>({...x,w:1})),rp:rp[i].map(x=>({...x,w:1}))})),f,!!e.petla,ak,{});pom.dosun=(pom.dosun||0)+br}
 // ręka za krótka na to miejsce: sprzęt podjeżdża do dłoni, ciało się nie nagina
 if(e.typ==='sztanga'||e.typ==='sanie'||e.typ==='kettel')for(let t=0;t<4;t++){const br=r.brak.map(x=>Math.max(x[0],x[1]));if(Math.max(...br)<.006)break;const o=br.map((_,i)=>{let x=0;for(let k=-6;k<=6;k++){const j=e.petla?((i+k)%(n-1)+n-1)%(n-1):cl(i+k,0,n-1);x=Math.max(x,br[j])}return x}),w_=glp(o,6,!!e.petla);if(e.typ==='sanie'){const mx=Math.max(...w_)*u*1.1;for(let i=0;i<n;i++)for(const c_ of[rl[i][0],rp[i][0]])c_.p[1]+=mx;sprz[0].y+=mx*m}else for(let i=0;i<n;i++){const B=mi3(F[i].J[7],F[i].J[15],.5),c0=rl[i][0].p,v=nrm([B[0]-c0[0],B[1]-c0[1],0]),g=w_[i]*u;for(const c_ of[rl[i][0],rp[i][0]])c_.p=dod(c_.p,v,g);if(e.typ==='sztanga'){sprz[0].tor[i][0]+=v[0]*g*m;sprz[0].tor[i][1]+=v[1]*g*m}}r=T.wierny(W,{},sz,m,F.map((z,i)=>({q:z.q,h:z.H,L:nogi[i][0]&&{...nogi[i][0]},R:nogi[i][1]&&{...nogi[i][1]},rl:rl[i].map(x=>({...x,w:1})),rp:rp[i].map(x=>({...x,w:1}))})),f,!!e.petla,ak,{palce:!e.sur&&!e.zr});pom.podjazd=Math.max(...w_)+(pom.podjazd||0)}
 // sprzęt idący za dłonią: liczony z gotowej ręki
 const go=i=>{const q=Array.from(r.q.subarray(i*208,i*208+208)),P=poza(sz,q,[r.h[i*3],r.h[i*3+1],r.h[i*3+2]]);return{q,P,d:[punkt(q,0,P),punkt(q,1,P)]}};
 for(const s of sprz){if(s.typ==='hantle')for(let i=0;i<n;i++){const g=go(i);for(const sd of[0,1]){const x=qs(g.q,sd?PH:LH),d=dz[sd],K=nrm(krz(rot(x,d.n),rot(x,d.f)));s.tor[sd].push([...M(g.d[sd]),...od([0,0,1],K)])}}
  if(s.typ==='kettel'){s.tor=[];for(let i=0;i<n;i++){const g=go(i),c_=mi3(g.d[0],g.d[1],.5),k=nrm(sub(c_,mi3(g.P(8),g.P(16),.5)));s.tor.push([...M(c_),k[0],k[1]])}}}
 const zas=(()=>{let a=9,c_=-9;for(let i=0;i<n;i+=3){const g=go(i);for(const j of[0,5,9,13,17,21]){const p=g.P(j);a=Math.min(a,p[0]);c_=Math.max(c_,p[0])}}return[a*m,c_*m]})();pom.zasieg=zas;pom.gora=(()=>{let y=0;for(let i=0;i<n;i+=3){const g=go(i);for(const j of[5,9,17])y=Math.max(y,g.P(j)[1]+(j===5?.17*u:.08*u))}return y*m})();
 if(e.typ==='mata')sprz.push({typ:'mata',x0:zas[0]-.22,x1:zas[1]+.22});
 if(e.typ==='skakanka')sprz.push(linka(r,n,go,m,f));
 r.sprzet=sprz;r.pojazd=3;r.v=0;r.pomiar=pom;r.ruchNazwa=ak;return r}
// skakanka: dolny punkt dokładnie wtedy, gdy stopy są najwyżej; końce w dłoniach
function linka(r,n,go,m,f){const Y=[],D=[];for(let i=0;i<n;i++){const g=go(i);Y.push(Math.min(g.P(13)[1],g.P(21)[1])*m);D.push(g.d.map(v=>v.map(x=>x*m)))}const N=n-1,sr=Y.reduce((a,x)=>a+x,0)/n,sz_=[];for(let i=0;i<N;i++){const a=Y[(i+N-1)%N],c=Y[(i+1)%N];let ok=Y[i]>=a&&Y[i]>c&&Y[i]>sr;if(ok&&sz_.length&&i-sz_[sz_.length-1]<f*.25){if(Y[i]>Y[sz_[sz_.length-1]])sz_[sz_.length-1]=i;ok=0}if(ok)sz_.push(i)}
 const kat=[];for(let i=0;i<n;i++){if(!sz_.length){kat.push(i/N*Math.PI*4);continue}let k=sz_.findIndex(x=>x>i);const a=k<0?sz_[sz_.length-1]:k?sz_[k-1]:sz_[sz_.length-1]-N,b_=k<0?sz_[0]+N:sz_[k],nr=k<0?sz_.length-1:k-1;kat.push((nr+(i-a)/(b_-a))*Math.PI*2)}return{typ:'skakanka',dl:D,kat,skoki:sz_.length}}
T.SILOWNIA=E;T.silownia=zrob;
const pop=T.zrob;
// styki: koniec jednego ruchu to dokładnie pierwsza klatka następnego, dochodzi do niej przez pół sekundy
const PAM=new WeakMap(),raz=(ak,sz,m,V,klip)=>{let M=PAM.get(sz);if(!M)PAM.set(sz,M=new Map());let Z=M.get(V);if(!Z)M.set(V,Z={});if(!Z[ak]){Z[ak]=pop(ak,sz,m,V,klip);Z[ak].catch(()=>{delete Z[ak]})}return Z[ak]};
const dociag=(r,w,konc)=>{const n=r.n,K=Math.min(n-1,Math.round(r.fps*.55)),NQ=r.q.length/n/4;for(let k=0;k<=K;k++){const i=konc?n-1-k:k,x=1-k/K,g=x*x*(3-2*x);for(let j=0;j<NQ;j++){const a=(i*NQ+j)*4,b=j*4;let d=0;for(let c=0;c<4;c++)d+=r.q[a+c]*w.q[b+c];const z=d<0?-1:1;let l=0;for(let c=0;c<4;c++){r.q[a+c]=r.q[a+c]*(1-g)+w.q[b+c]*z*g;l+=r.q[a+c]**2}l=Math.sqrt(l)||1;for(let c=0;c<4;c++)r.q[a+c]/=l}for(let c=0;c<3;c++)r.h[i*3+c]+=(w.h[c]-r.h[i*3+c])*g}return r};
T.zrob=async(ak,sz,m,V,klip)=>{if(V&&V.typ==='silownia')return T.silownia(ak,sz,m,klip);const P=ak.endsWith('P')?'P':'',a=P?ak.slice(0,-1):ak,st=V.typ?{wsiada:[0,'stoi'],rusza:['stoi','jedzie'],staje:['jedzie','stoi'],wysiada:['stoi',0]}:{wsiada:[0,'jedzie'],wysiada:['jedzie',0]},s=st[a];if(!s)return raz(ak,sz,m,V,klip);
 const r=await pop(ak,sz,m,V,klip);if(s[0])dociag(r,await raz(s[0]+P,sz,m,V,klip),false);if(s[1])dociag(r,await raz(s[1]+P,sz,m,V,klip),true);return r};
if(typeof module!=='undefined')module.exports=T;
})(typeof window!=='undefined'?window:globalThis);
