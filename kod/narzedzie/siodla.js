// POJAZDY BEZ DRZWI: motor, skuter, quad, rower, hulajnoga. Całe ciało z nagrań prawdziwych ludzi; liczone jest tylko to, żeby dłonie i stopy trafiły w ten pojazd i tę postać.
// Miejsca w metrach: x przód, y góra, z prawa strona (lewa -z). Zero na ziemi pod siedzeniem.
(function(w){
const T=w.Pojazd||(typeof require!=='undefined'&&require('./pojazd.js')),{sub,dod,il,dl,nrm,krz,mi,mi3,cl,S,inv,osR,od,nlq,mul,rot,qs,qu,obr,poza,dlon,gl,silnik,wczyt,sch,nadg,poch,ust,udo,obw,miejsca,miejsceNaDrzwi,LH,PH,LS,PS,NK}=T._,RD=Math.PI/180,PI2=Math.PI*2;
const G=w.Gra;
T.SIODLA={
 motor:{nazwa:'Motor',typ:'motor',opY:[.87,1.0],siedz:[-.03,.80],chwyt:[.56,1.01,.35],os:12,pod:[.06,.335,.215],zies:[.06,.33],tyl:.99,oparcie:[.27,.99,-.06],stojak:-9,ster:{p:[.66,.86],kat:25},lean:20,sk:.16,kolo:.305,v:14,cel:.90},
 skuter:{nazwa:'Skuter',typ:'motor',opY:[.82,.82],siedz:[-.06,.77],chwyt:[.44,1.06,.31],os:10,pod:[.36,.30,.13],zies:[.10,.31],tyl:.93,oparcie:null,stojak:-7,ster:{p:[.58,.80],kat:26},lean:16,sk:.3,kolo:.215,v:11,cel:.86},
 rower:{nazwa:'Rower',typ:'rower',opY:[.93,.99],siedz:[-.03,.98],korba:[.19,.285],ramie:.17,pedal:.135,chwyt:[.60,1.06,.30],os:6,zies:[.16,.27],tyl:1.02,oparcie:null,stojak:-6,ster:{p:[.58,.90],kat:19},lean:10,sk:.5,kolo:.345,v:5.5,cel:.93},
 hulajnoga:{nazwa:'Hulajnoga elektryczna',typ:'hulajnoga',pokl:.165,szer:.17,sl:[-.21,-.005],sp:[.08,.02],zies:[-.27,.25],chwyt:[.345,1.20,.235],os:4,stojak:0,ster:{p:[.47,.5],kat:10.5},lean:7,sk:.6,kolo:.11,v:5,cel:.90}};
const Y90=osR([0,1,0],Math.PI/2),RZ=a=>osR([0,0,1],a),RXa=a=>osR([1,0,0],a),RY=a=>osR([0,1,0],a);
// pochylenie z przechyłem miednicy do kierownicy
const OPZ={0:.45,1:.68,2:.88,3:1,4:.62,5:.25};
// wysokość krocza poniżej stawu biodrowego: z siatki postaci, w metrach
function krocze(sz,m){if(!sz.m)return .10;if(sz.krocze)return sz.krocze;const P=sz.m.pos,H=sz.rest[sz.k[0]],b=sz.biodraY;let lo=9;for(let i=0;i<P.length;i+=3)if(Math.abs(P[i]-H[0])<.016/m&&P[i+1]>b*.62&&P[i+1]<b&&Math.abs(P[i+2]-H[2])<.10/m)lo=Math.min(lo,P[i+1]);return sz.krocze=cl(lo>8?.10:(b-lo)*m,.075,.135)}
// punkt pojazdu po skręcie kierownicy (fi) i przechyle całości (te), w stopniach
const ster=(V,p,fi)=>{if(!fi)return p;const a=V.ster.kat*RD,os=[-Math.sin(a),Math.cos(a),0],q=osR(os,-fi*RD),c=[V.ster.p[0],V.ster.p[1],0];return dod(c,rot(q,sub(p,c)))},przech=(p,te)=>{const c=Math.cos(te*RD),s=Math.sin(te*RD);return[p[0],p[1]*c-p[2]*s,p[1]*s+p[2]*c]};
function uklad(V,u){const sw=V.os*RD;return{
 pkt:(p,te)=>przech(p,te).map(x=>x*u),
 // manetka: sd 0 lewa, 1 prawa; be: obrót nadgarstka w stopniach
 man:(sd,te,fi,be,wag)=>{const z=sd?1:-1,p=przech(ster(V,[V.chwyt[0],V.chwyt[1],V.chwyt[2]*z],fi),te),b=be*RD,a=V.ster.kat*RD,qo=mul(RXa(te*RD),osR([-Math.sin(a),Math.cos(a),0],-fi*RD)),fw=[Math.cos(sw),0,z*Math.sin(sw)],F=dod(fw.map(x=>x*Math.cos(b)),[0,1,0],Math.sin(b)),N=dod(fw.map(x=>x*Math.sin(b)),[0,1,0],-Math.cos(b));return[wag,p.map(x=>x*u),.95,rot(qo,F),rot(qo,N),'kier']}}}
const nlqR=(a,b,t,ref)=>{const z=q=>q[0]*ref[0]+q[1]*ref[1]+q[2]*ref[2]+q[3]*ref[3]<0?q.map(x=>-x):q;a=z(a);b=z(b);const r=[0,1,2,3].map(i=>a[i]+(b[i]-a[i])*t),l=Math.hypot(...r)||1;return r.map(x=>x/l)};
const stopaQ=(sd,na,pi,te)=>mul(RXa((te||0)*RD),mul(RY((sd?-1:1)*na*RD),mul(RZ(pi*RD),Y90)));
// kostka nad punktem podparcia: pr metrów za punktem
const kostka=(sz,u,p,pi,pr,te)=>dod(p,rot(mul(RXa((te||0)*RD),RZ(pi*RD)),[-pr*u,sz.stopaY,0]));
// ---------- nagrania ----------
// numery nagrań w bibliotece ruchów
const NR={kWsiada:2269,kJedzie:2270,kStoj:2271,kZsiada:2272,p2:2278,poza:1900,dStart:2273,dStop:2274,dPcha:2275,stopien:2277,kierowca:2084,stoi:1987,siedzi:2155};T.NR=NR;
const J8=[0,1,2,3,4,5,6,14],kat_=(q,j)=>{const f=rot(qs(q,j),[0,0,1]);return Math.atan2(f[2],f[0])};
// nagranie w układzie pojazdu: x przód, y góra, z prawo, w jednostkach modelu
const nag=(c,sz,t0=0,t1=1e9)=>{const r=G.przygotuj(c,{petla:false,stopy:false,F:30});if(sz.m)G.podeszwa(sz.m,sz);G.dlonie(r,sz);const a=Math.max(0,Math.round(t0*30)),e=Math.min(r.n-1,Math.round(t1*30)),F=[],dp=dlon(sz,1),dlw=dlon(sz,0);
 for(let i=a;i<=e;i++){const q=Array.from(r.q.subarray(i*208,i*208+208));for(let j=0;j<NK;j++)obr(q,j,Y90);const p=poza(sz,q,rot(Y90,[r.h[i*3],r.h[i*3+1],r.h[i*3+2]]));F.push({q,H:p(0),L:p(LS),R:p(PS),fL:qs(q,LS),fR:qs(q,PS),dP:dod(p(PH),rot(qs(q,PH),dp.f),dp.d*.95),dL:dod(p(LH),rot(qs(q,LH),dlw.f),dlw.d*.95)})}
 const mia=(A,B,k)=>{if(k<1e-4)return A;const q=new Array(NK*4);for(let j=0;j<NK;j++)qu(q,j,nlq(qs(A.q,j),qs(B.q,j),k));return{q,H:mi3(A.H,B.H,k),L:mi3(A.L,B.L,k),R:mi3(A.R,B.R,k),fL:nlq(A.fL,B.fL,k),fR:nlq(A.fR,B.fR,k),dP:mi3(A.dP,B.dP,k),dL:mi3(A.dL,B.dL,k)}};
 return{F,n:F.length,T:(F.length-1)/30,mia,at:s=>{const x=cl(s*30,0,F.length-1.0001),i=x|0;return mia(F[i],F[Math.min(F.length-1,i+1)],x-i)}}};
// żywe ciało: odchylenia człowieka od jego średniej pozy, sklejone w pętlę długości C. Dokładane do pozy na pojeździe
const zywo=(N,C)=>{const n=Math.round(C*30)+1,m=Math.min(30,Math.max(8,N.n-n-2));let s0=0,bst=1e9;for(let a=0;a+n-1+m<N.n;a+=4){let e=0;for(const j of J8){const A=N.F[a].q,B=N.F[a+n-1].q;e+=1-Math.abs(A[j*4]*B[j*4]+A[j*4+1]*B[j*4+1]+A[j*4+2]*B[j*4+2]+A[j*4+3]*B[j*4+3])}e+=4*dl(sub(N.F[a].H,N.F[a+n-1].H));if(e<bst){bst=e;s0=a}}
 const sr=J8.map(j=>{const s=[0,0,0,0],r=qs(N.F[s0].q,j);for(let i=0;i<n;i++){const x=qs(N.F[s0+i].q,j),z=x[0]*r[0]+x[1]*r[1]+x[2]*r[2]+x[3]*r[3]<0?-1:1;for(let k=0;k<4;k++)s[k]+=z*x[k]}const l=Math.hypot(...s);return s.map(x=>x/l)}),Hs=[0,0,0];for(let i=0;i<n;i++)for(let k=0;k<3;k++)Hs[k]+=N.F[s0+i].H[k]/n;
 const D=[];for(let i=0;i<n;i++){const k=i<m?S(0,m,i):1,f=j=>{const a=qs(N.F[s0+i].q,j);return k<1?nlq(qs(N.F[s0+i+n-1].q,j),a,k):a};D.push({d:J8.map((j,x)=>mul(f(j),inv(sr[x]))),h:sub(k<1?mi3(N.F[s0+i+n-1].H,N.F[s0+i].H,k):N.F[s0+i].H,Hs)})}
 return s=>D[Math.round(((s/C)%1+1)%1*(n-1))]};
const ID=[0,0,0,1],naloz=(z,D,k=1,kh=1,gl_=1)=>{J8.forEach((j,x)=>obr(z.q,j,nlq(ID,D.d[x],j>3&&j<6?k*gl_:k)));const d3=nlq(ID,D.d[3],k);for(let j=7;j<NK;j++)if(j<10||(j>14&&j<18)||j>21)obr(z.q,j,d3);z.h=dod(z.h,D.h,kh);return z};
// ---------- pozycje wzorcowe ----------
function wzor(N,sz,m,V){const u=1/m,b=sz.biodraY,U=uklad(V,u),kr=krocze(sz,m),dz=[dlon(sz,0),dlon(sz,1)],noga=(()=>{const R=j=>sz.rest[sz.k[j]].slice(0,3);return dl(sub(R(11),R(10)))+dl(sub(R(12),R(11)))})(),stop=(()=>{const a=sz.rest[sz.k[12]],b_=sz.k[13]>=0?sz.rest[sz.k[13]]:null;return b_?Math.hypot(b_[0]-a[0],b_[2]-a[2]):.13*u})(),bio=sz.biodraY-sz.rest[sz.k[10]][1];
 // ile trzeba pochylić tułów z nagrania, żeby ręce tej postaci sięgnęły kierownicy
 const ile=(q0,H,cel)=>{const k0=poch(sz,q0,[H[0]/b,H[1]/b-1,H[2]/b]);let o=Math.max(.16,k0);for(;o>-1.05;o-=.02){const q=q0.slice();sch(q,[0,0,1],o-k0,OPZ);const P=poza(sz,q,[H[0]/b,H[1]/b-1,H[2]/b]);let mx=0;[[7,8,9],[15,16,17]].forEach((a,i)=>{const M=U.man(i,0,0,8,1),qh=q.slice();ust(qh,i,M[3],M[4],1,dz);const W=nadg(dz[i],qh,a[2],M[1],M[2],u),l=dl(sub(P(a[1]),P(a[0])))+dl(sub(P(a[2]),P(a[1])));mx=Math.max(mx,dl(sub(W,P(a[0])))/l)});if(mx<=cel)break}return o-k0};
 const tulow=(q0,H,cel,dod_=0)=>{const q=q0.slice();sch(q,[0,0,1],ile(q0,H,cel)+dod_,OPZ);return q};
 return{N,u,b,U,kr,dz,noga,stop,bio,hst:noga*.972+bio+sz.stopaY,tulow,ile,ak:sz.stopaY}}
T._wzor=wzor;
// stan: q, h (biodra w jednostkach), L,R (kostki), fL,fR (obrót stóp), te przechył, fi skręt, ga gaz, rl,rp wagi rąk, ko kierunki kolan
const mieszaj=(a,b,k)=>{const q=new Array(NK*4);for(let j=0;j<NK;j++)qu(q,j,nlq(qs(a.q,j),qs(b.q,j),k));const o={q};for(const x of['h','L','R','kL','kR'])o[x]=mi3(a[x],b[x],k);for(const x of['fL','fR'])o[x]=nlq(a[x],b[x],k);for(const x of['te','fi','ga','rl','rp','op','sy'])o[x]=mi(a[x]||0,b[x]||0,k);return o};
// ---------- SILNIK WIERNY: ciało dokładnie jak w nagraniu, ruszają się tylko ręce i nogi, i tylko tyle, ile brakuje do uchwytu ----------
// zgięcie kończyny najmniejszym obrotem: najpierw zawias o brakujący kąt, potem cała kończyna do celu. Skręt kości zostaje z nagrania
function ikMin(sz,q,h,[a,b,c],cel,osL){const P=poza(sz,q,h),A=P(a),B=P(b),C=P(c),v1=sub(B,A),v2=sub(C,B),l1=dl(v1),l2=dl(v2),d=sub(cel,A),D=cl(dl(d),Math.abs(l1-l2)*1.02,(l1+l2)*.9995);let ax=krz(v1,v2),s=dl(ax)/(l1*l2);const reka=a===7||a===15,za=rot(qs(q,a),reka?[0,a===7?-1:1,0]:[1,0,0]);{/* prawie prosta kończyna: oś zgięcia z sąsiednich klatek nagrania, w których staw był wyraźnie zgięty */const z_=osL?nrm(rot(qs(q,a),osL)):nrm(za),a_=s>1e-4?nrm(ax):z_,g=osL?S(.10,.35,s):s>.04?1:0;ax=nrm([0,1,2].map(i=>a_[i]*g+z_[i]*(1-g)));if(!osL&&s<=.15&&il(ax,za)<0)ax=ax.map(x=>-x)}
 {const v_=nrm(dod(v1.map(x=>x/l1),v2,1/l2)),w_=dod(ax,v_,-il(ax,v_));if(dl(w_)>.2)ax=nrm(w_)}
 const f0=Math.acos(cl(il(v1,v2)/(l1*l2),-1,1)),f1=Math.PI-Math.acos(cl((l1*l1+l2*l2-D*D)/(2*l1*l2),-1,1)),zg=(()=>{/* dokładny kąt wokół tej osi, przy którym kończyna ma żądaną długość */const a1=v1.map(x=>x/l1),a2=v2.map(x=>x/l2),pq=il(ax,a1)*il(ax,a2),X=il(a1,a2)-pq,Y=il(krz(ax,a2),a1),R_=Math.hypot(X,Y)||1e-9;return osR(ax,Math.atan2(Y,X)+Math.acos(cl((Math.cos(f1)-pq)/R_,-1,1)))})(),C1=dod(B,rot(zg,v2)),R=od(nrm(sub(C1,A)),nrm(d));obr(q,a,R);obr(q,b,mul(R,zg));return dl(sub(poza(sz,q,h)(c),cel))}
// oś łokcia i kolana w układzie ramienia albo uda, klatka po klatce; gdy kończyna jest prosta, oś bierze się z najbliższych klatek, w których była zgięta
const osieZ=(sz,Q,H,[a,b,c],petla)=>{const n=Q.length,A=[],g=[];for(let i=0;i<n;i++){const P=poza(sz,Q[i],H[i]),v1=sub(P(b),P(a)),v2=sub(P(c),P(b)),x=krz(v1,v2),s=dl(x)/(dl(v1)*dl(v2)||1);A.push(s>1e-4?rot(inv(qs(Q[i],a)),x.map(t=>t/dl(x))):[0,0,0]);g.push(S(.08,.30,s))}const za=a===7?[0,-1,0]:a===15?[0,1,0]:[1,0,0],o=[];for(let i=0;i<n;i++){let w=[0,0,0],su=0;for(let W=6;W<=n&&su<.5;W*=3){w=[0,0,0];su=0;for(let k=-W;k<=W;k++){const j=petla?((i+k)%(n-1)+n-1)%(n-1):i+k;if(j<0||j>=n||!g[j])continue;const z=g[j]*(1-Math.abs(k)/(W+1));w=dod(w,A[j],z);su+=z}}o.push(dl(w)>.2*su&&su>.05?nrm(w):za)}return[0,1,2].map(x=>glp(o.map(v=>v[x]),3,petla)).reduce((r,c)=>c.map((v,i)=>[...(r[i]||[]),v]),[])};
// palce z nagrania dłoni, która nic nie trzyma: kolarze i CMU palców nie mieli nagranych
const LUZ=new WeakMap(),luzne=(sz,q,sd)=>{const L=LUZ.get(sz);if(!L)return;const H=qs(q,sd?PH:LH),b=sd?37:22;for(let k=0;k<15;k++)qu(q,b+k,mul(H,L[sd][k]))};
// stany -> ruch. z={q,h(jedn.),L:{p,w,fq,wf}|null,R, rl:[chwyty],rp, te,fi,al,ga}; chwyt={p,g,F,N,ch,w}
const OJC=[-1,0,1,2,3,4,3,6,7,8,0,10,11,12,3,14,15,16,0,18,19,20];
// wygładzenie w czasie; w pętli koniec styka się z początkiem
const glp=(x,w,pt)=>{if(!pt)return gl(x,w);const n=x.length-1,o=[];for(let i=0;i<=n;i++){let s=0,z=0;for(let k=-w;k<=w;k++){const g=1-Math.abs(k)/(w+1);s+=x[((i+k)%n+n)%n]*g;z+=g}o.push(s/z)}return o};
function wierny(W,V,sz,m,st,f,petla,nazwa,o={}){const n=st.length,b=W.b,u=W.u,r={q:new Float32Array(n*208),h:new Float32Array(n*3),st:new Float32Array(n).fill(NaN),n,fps:f,czas:petla?(n-1)/f:n/f,petla:!!petla},dz=W.dz,ro=Array.from({length:22},()=>[0,0]);let bR=0,bS=0;const zm=st.map(()=>({L:0,R:0,l:0,p:0}));
 // wagi chwytu wygładzone w czasie: dłoń i stopa nie doskakują
 if(!petla&&!o.ostro)for(const k of['rl','rp','L','R']){if(!st.every(z=>z[k]))continue;const T_=k.length>1,d=T_?st[0][k].length:1;for(let x=0;x<d;x++){const g=i=>T_?st[i][k][x]:st[i][k],w=gl(st.map((_,i)=>g(i).w||0),5);w.forEach((v,i)=>g(i).w=v<.004?0:v>.996?1:v)}}
 const QQ=st.map(z=>z.q.slice()),HH=st.map(z=>[z.h[0]/b,z.h[1]/b-1,z.h[2]/b]);r.brak=st.map(()=>[0,0]);if(T.surowe){r.sur=st.map((z,i)=>{const P=poza(sz,z.q,HH[i]);return Array.from({length:22},(_,j)=>P(j).map(x=>x*m))})}if(st[0].x!==undefined)r.dr=st.map(z=>(z.x-st[0].x)*m);
 // nogi. Gdy noga nie dosięga, stopa odrywa się płynnie, a nie szarpnięciem
 for(const[k,a,ft]of[['L',[10,11,12],[12,13]],['R',[18,19,20],[20,21]]]){if(!st.some(z=>z[k]&&z[k].w>0))continue;const R_=j=>sz.rest[sz.k[j]].slice(0,3),lg=dl(sub(R_(a[1]),R_(a[0])))+dl(sub(R_(a[2]),R_(a[1]))),T_=[],DV=[];for(let i=0;i<n;i++){const c=st[i][k],P=poza(sz,QQ[i],HH[i]),A=P(a[2]);if(!c||!(c.w>0)){T_.push(null);DV.push([0,0,0]);continue}const t=mi3(A,c.p,c.w),hp=P(a[0]),d=sub(t,hp),e=dl(d)-lg*.992;T_.push(t);DV.push(e>0?nrm(d).map(x=>-x*e):[0,0,0])}
  const OL=osieZ(sz,QQ,HH,a,petla),mag=DV.map(dl);if(mag.some(x=>x>1e-5)){const mg=glp(petla?mag:obw(mag,4),5,petla),kd=[0,1,2].map(q=>glp(DV.map(v=>v[q]),10,petla));DV.forEach((_,i)=>{const d=[kd[0][i],kd[1][i],kd[2][i]],l=dl(d);DV[i]=l>1e-7?d.map(x=>x/l*mg[i]):[0,0,0]})}
  for(let i=0;i<n;i++){const c=st[i][k],t=T_[i];if(!t)continue;const A=poza(sz,QQ[i],HH[i])(a[2]),t1=dod(t,DV[i]),e=ikMin(sz,QQ[i],HH[i],a,t1,OL[i]);if(c.w>.98)bS=Math.max(bS,e+dl(DV[i]));zm[i][k]=dl(sub(t1,A));if(c.fq)for(const j of ft)qu(QQ[i],j,nlq(qs(QQ[i],j),c.fq,c.wf===undefined?c.w:c.wf))}}
 // ręce
 [['rl',[7,8,9],0],['rp',[15,16,17],1]].forEach(([k,a,sd])=>{const J=a[2],b0=sd?37:22,nx=Math.max(...st.map(z=>(z[k]||[]).length)),D_=QQ.map(()=>null);if(!o.palce)for(let i=0;i<n;i++)luzne(sz,QQ[i],sd);if(!nx)return;
  const OA=osieZ(sz,QQ,HH,a,petla),daj=(i,x)=>{const c=(st[i][k]||[])[x];return c&&c.w>0?c:null},os_=(c,kt)=>{const K=nrm(krz(c.N,c.F)),R=osR(K,kt);return[rot(R,c.F),rot(R,c.N)]},kat=(c,v)=>{const K=nrm(krz(c.N,c.F)),fp=dod(v,K,-il(v,K)),l=dl(fp);return l<1e-4?[0,0]:[cl(Math.atan2(il(krz(c.F,fp),K),il(c.F,fp)),-1,1),l]};
  const dlonQ=(i,c,kt)=>{let F=c.F,N=c.N;if(c.ch==='kier')[F,N]=os_(c,kt);const qh=QQ[i].slice();ust(qh,sd,F,N,1,dz);return qs(qh,J)},cel=(i,Hx,Wn)=>{const qt=QQ[i].slice();qu(qt,J,Hx);let t=Wn.slice(),sw=0;for(let x=0;x<nx;x++){const c=daj(i,x);if(!c)continue;t=dod(t,c.F?sub(nadg(dz[sd],qt,J,c.p,c.g,u),Wn):sub(c.p,c.od),c.w);sw+=c.w}return[t,sw]};
  // dwa przejścia: chwyt obraca się wokół manetki albo wieńca tak, żeby dłoń była przedłużeniem przedramienia; kąt wygładzony w czasie
  const KT=Array.from({length:nx},()=>new Array(n).fill(0));for(let prz=0;prz<2;prz++){const Y=Array.from({length:nx},()=>[]),Kn=Array.from({length:nx},()=>[new Array(n).fill(0),new Array(n).fill(0)]);for(let i=0;i<n;i++){const P=poza(sz,QQ[i],HH[i]),Wn=P(J),x0=qs(QQ[i],J);let Hq=x0;for(let x=0;x<nx;x++){const c=daj(i,x);if(!c||!c.F)continue;if(!prz&&c.ch==='kier')KT[x][i]=kat(c,rot(x0,dz[sd].f))[0];Hq=nlq(Hq,dlonQ(i,c,KT[x][i]),c.w)}
    const qp=QQ[i].slice();ikMin(sz,qp,HH[i],a,cel(i,Hq,Wn)[0],OA[i]);const pp=poza(sz,qp,HH[i]),fo=nrm(sub(pp(a[2]),pp(a[1])));for(let x=0;x<nx;x++){const c=daj(i,x);if(c&&c.F&&c.ch==='kier'){const[t,l]=kat(c,fo);Kn[x][0][i]=t*l;Kn[x][1][i]=l}}}
   for(let x=0;x<nx;x++){const A=glp(Kn[x][0],6,petla),B=glp(Kn[x][1],6,petla);KT[x]=A.map((v,i)=>B[i]>1e-5?v/B[i]:0)}}
  // ułożenie dłoni ciągłe w czasie: bez przeskoku na drugą stronę
  const DO=(a_,b_)=>a_[0]*b_[0]+a_[1]*b_[1]+a_[2]*b_[2]+a_[3]*b_[3],YW=[];{let pr=null;for(let i=0;i<n;i++){let su=0,all=0,y=null,ref=pr;const L_=[];for(let x=0;x<nx;x++){const c=daj(i,x);if(!c)continue;all+=c.w;if(c.F){L_.push([dlonQ(i,c,KT[x][i]),c.w]);su+=c.w}}if(!L_.length){YW.push(null);pr=null;continue}if(!ref)ref=L_.reduce((p_,q_)=>q_[1]>p_[1]?q_:p_)[0];y=[0,0,0,0];for(const[q,w_]of L_){const z=DO(q,ref)<0?-1:1;for(let c=0;c<4;c++)y[c]+=z*w_*q[c]}const l=Math.hypot(...y)||1;y=y.map(v=>v/l);pr=y;YW.push([null,y,su/Math.max(1,all)])}
   let i=0;while(i<n){if(!YW[i]){i++;continue}let e=i;while(e+1<n&&YW[e+1])e++;let bst=-1,zn=1,px=null;for(let j=i;j<=e;j++){let x0=qs(QQ[j],J);if(px&&DO(x0,px)<0)x0=x0.map(v=>-v);YW[j][0]=px=x0;const d=DO(x0,YW[j][1]),wg=Math.abs(d)+.3*(1-Math.abs(YW[j][2]-.5)*2);if(wg>bst){bst=wg;zn=d<0?-1:1}}for(let j=i;j<=e;j++)YW[j][1]=YW[j][1].map(v=>v*zn);i=e+1}}
  const zlacz=(A,B,w)=>{const c=A[0]*B[0]+A[1]*B[1]+A[2]*B[2]+A[3]*B[3],t=Math.acos(cl(c,-1,1)),s=Math.sin(t);if(s<1e-3)return A.map((v,i)=>v+(B[i]-v)*w);const p=Math.sin((1-w)*t)/s,q=Math.sin(w*t)/s;return A.map((v,i)=>v*p+B[i]*q)},HQ=[],TW=[];
  for(let i=0;i<n;i++){const P=poza(sz,QQ[i],HH[i]),Wn=P(J),x0=qs(QQ[i],J);let Hq=x0;if(YW[i]){const[X0,y,w_]=YW[i],z=zlacz(X0,y,w_),l=Math.hypot(...z);Hq=z.map(v=>v/l)}
   const[T_,sw]=cel(i,Hq,Wn);if(sw<=0){HQ.push(null);TW.push(0);continue}const e=ikMin(sz,QQ[i],HH[i],a,T_,OA[i]);r.brak[i][sd]=e*m*Math.min(1,sw);if(sw>.98)bR=Math.max(bR,e);zm[i][sd?'p':'l']=dl(sub(T_,Wn));
   /* skręt dłoni oddany w połowie przedramieniu */const Dh=sz.D[J],d=[sd?-1:1,0,0],t0=G.tws(mul(inv(qs(st[i].q,a[1])),mul(qs(st[i].q,J),Dh)),d)[1];let t1=G.tws(mul(inv(qs(QQ[i],a[1])),mul(Hq,Dh)),d)[1]-t0;t1-=PI2*Math.round(t1/PI2);HQ.push(Hq);TW.push(t1)}
  for(let i=1;i<n;i++)if(HQ[i]&&HQ[i-1])TW[i]-=PI2*Math.round((TW[i]-TW[i-1])/PI2);{let i=0;while(i<n){if(!HQ[i]){i++;continue}let e=i;while(e+1<n&&HQ[e+1])e++;const sr_=TW.slice(i,e+1).reduce((p,q)=>p+q,0)/(e-i+1),k0=PI2*Math.round(sr_/PI2);for(let j=i;j<=e;j++)TW[j]-=k0;i=e+1}}
  for(let i=0;i<n;i++){if(!HQ[i])continue;const q=QQ[i],d=[sd?-1:1,0,0];qu(q,a[1],mul(qs(q,a[1]),osR(d,cl(TW[i],-2.6,2.6)*.5)));const dq=mul(HQ[i],inv(qs(q,J)));obr(q,J,dq);for(let j=b0;j<b0+15;j++)obr(q,j,dq);for(let x=0;x<nx;x++){const c=daj(i,x);if(c&&c.ch)T.palce(q,sd,c.w,c.ch,sz)}}});
 for(let i=0;i<n;i++){const q=QQ[i],z=st[i];for(let j=0;j<22;j++){const a=j?mul(inv(qs(z.q,OJC[j])),qs(z.q,j)):qs(z.q,0),c=j?mul(inv(qs(q,OJC[j])),qs(q,j)):qs(q,0),d=2*Math.acos(Math.min(1,Math.abs(a[0]*c[0]+a[1]*c[1]+a[2]*c[2]+a[3]*c[3])))/RD;ro[j][0]+=d/n;ro[j][1]=Math.max(ro[j][1],d)}r.q.set(q,i*208);r.h.set(HH[i],i*3)}
 const mx=k=>Math.max(...zm.map(x=>x[k]))*m;r.blad={reka:bR*m,stopa:bS*m,pocz:0,kon:0};r.stawy=ro;r.zmiana={stopaL:mx('L'),stopaP:mx('R'),dlonL:mx('l'),dlonP:mx('p')};
 r.przechyl=st.map(s=>s.te||0);r.skret=st.map(s=>s.fi||0);r.korba=st[0].al===undefined?null:st.map(s=>s.al);r.siodlo=V.siedz?V.siedz[1]:0;r.ruchNazwa=nazwa;r.pojazd=2;r.v=o.v||0;r.V=V;return r}
T.wierny=wierny;

const czas=(t,f)=>Array.from({length:Math.round(t*f)+1},(_,i)=>i/f);
// sztywny obrót całej postaci wokół pionu przez punkt c, o kąt a (+ w prawo); przechył wokół osi jazdy
const obrot=(z,a,c)=>{const R=RY(-a),p=x=>dod(c,rot(R,sub(x,c))),q=z.q.slice();for(let j=0;j<NK;j++)obr(q,j,R);return{...z,q,H:p(z.H),L:p(z.L),R:p(z.R),fL:mul(R,z.fL),fR:mul(R,z.fR),dP:p(z.dP),dL:p(z.dL)}};
const przes=(z,o)=>({...z,H:dod(z.H,o),L:dod(z.L,o),R:dod(z.R,o),dP:dod(z.dP,o),dL:dod(z.dL,o)});
const przech_=(z,te)=>{if(!te)return z;const R=RXa(te*RD),p=x=>rot(R,x),q=z.q.slice();for(let j=0;j<NK;j++)obr(q,j,R);return{...z,q,H:p(z.H),L:p(z.L),R:p(z.R),fL:mul(R,z.fL),fR:mul(R,z.fR),dP:p(z.dP),dL:p(z.dL)}};
// nagranie tam i z powrotem: długi postój z krótkiego kawałka, bez żadnego skoku
const wahadlo=(a,b,s,T_)=>a+(b-a)*(.5-.5*Math.cos(PI2*s/T_));
// chwyt manetki: waga z odległości dłoni w nagraniu od manetki
const manetka=(W,V,sd,te,fi,w)=>{const[x,p,g,F,N]=W.U.man(sd,te,fi,8,w);return{w:x,p,g,F,N,ch:'kier'}};
const blisko=(d,a,b)=>1-S(a,b,d);
const wsp=N=>{const s=[0,0,0];for(const z of N)for(let k=0;k<3;k++)s[k]+=z[k]/N.length;return s};
// średnie miejsca bioder, kostek i dłoni w kawałku nagrania
const sr=(N,a=0,b=1e9)=>{const X=N.F.filter((_,i)=>{const t=i/30+(N.od||0);return t>=a&&t<=b}),o={};for(const k of['H','L','R','dL','dP'])o[k]=wsp(X.map(z=>z[k]));o.zs=((o.L[2]+o.R[2])/2+(o.dL[2]+o.dP[2])/2)/2;return o};
const kula=(W,fq,A)=>dod(A,rot(fq,[0,-W.ak,W.stop*.92]));
// ---------- ROWER: prawdziwy kolarz 7 wsiada, stoi i rusza, kolarz 2 jedzie, kolarz 10 staje i zsiada. Rower zbudowany z ich dłoni, bioder i stóp ----------
function rowerG(W,V,sz){if(W.rg)return W.rg;const{u,ak}=W,J=W.N.kJedzie,K=W.N.kWsiada,Z=W.N.kZsiada,x0=V.siedz[0]*u,k1=sr(K,7.6,10.2),k2=sr(K,13.2,15.4),j=sr(J),z1=sr(Z,5.6,6.5),OK=[x0-k2.H[0],ak-k1.L[1],-k2.zs],hy=k2.H[1]+OK[1],OJ=[x0-j.H[0],hy-j.H[1],-j.zs],po=(o,x)=>(x.L[o]+x.R[o])/2,OZ=[po(0,k1)+OK[0]-po(0,z1),ak-z1.L[1],po(2,k1)+OK[2]-po(2,z1)];
 const bl=J.F.map(z=>dod(kula(W,z.fL,z.L),OJ)),bp=J.F.map(z=>dod(kula(W,z.fR,z.R),OJ)),C=wsp([...bl,...bp]),ra=wsp(bl.map((x,i)=>[Math.hypot(x[0]-bp[i][0],x[1]-bp[i][1])/2,0,0]))[0];
 const dl3=[[k1,OK],[k2,OK],[j,OJ]].map(([x,o])=>[(x.dL[0]+x.dP[0])/2+o[0],(x.dL[1]+x.dP[1])/2+o[1],(x.dP[2]-x.dL[2])/2]),ch=wsp(dl3);
 V.siedz=[V.siedz[0],hy/u-W.kr];V.korba=[C[0]/u,C[1]/u];V.ramie=ra/u;V.pedal=(wsp(bp)[2]-wsp(bl)[2])/2/u;V.chwyt=ch.map(x=>x/u);V.ster={p:[V.chwyt[0]-.04,V.chwyt[1]-.12],kat:V.ster.kat};
 const Cv=[C[0],C[1],0],kat=z=>{const a=kula(W,z.fR,z.R),b=kula(W,z.fL,z.L);return Math.atan2(a[1]-b[1],a[0]-b[0])},AJ=(()=>{let p=0;return J.F.map((z,i)=>{let a=kat(z);if(i){while(a-p>Math.PI)a-=PI2;while(a-p<-Math.PI)a+=PI2}return p=a})})();
 const ped=(sd,al)=>{const a=al+(sd?0:Math.PI);return[Cv[0]+ra*Math.cos(a),Cv[1]+ra*Math.sin(a),(sd?V.pedal:-V.pedal)*u]},odst=[bl,bp].map((B,sd)=>wsp(B.map((x,i)=>sub(x,ped(sd,AJ[i])))));
 // kąt korby prosto z prawej stopy, która stoi na pedale
 const alR=(N,O,t)=>{const z=N.at(t),k=sub(dod(kula(W,z.fR,z.R),O),dod(Cv,odst[1]));return Math.atan2(k[1],k[0])},tor_=(N,O,a,b)=>{const T_=[];let p=null;for(let t=a;t<=b+1e-6;t+=1/30){let x=alR(N,O,t);if(p!==null){while(x-p>Math.PI)x-=PI2;while(x-p<-Math.PI)x+=PI2}T_.push(p=x)}const G_=gl(T_,4);return t=>{const x=cl((t-a)*30,0,G_.length-1.001),i=x|0;return mi(G_[i],G_[i+1],x-i)}};
 const aK=tor_(K,OK,7.0,12.8),aZ=tor_(Z,OZ,3.2,6.4);
 const naP=(z,sd,al,w)=>({p:dod(dod(ped(sd,al),odst[sd]),rot(sd?z.fR:z.fL,[0,-ak,W.stop*.92]),-1),w});
 const stan=(z0,O,al,te,fi,o={})=>{const zz=przes(z0,O),z=przech_(zz,te),r_=p=>rot(RXa(te*RD),p),s={q:z.q,h:z.H,te,fi,al,ga:0},g=sd=>{const M=manetka(W,V,sd,te,fi,1),d=dl(sub(sd?z.dP:z.dL,M.p))/u;return{p:M.p,od:sd?z.dP:z.dL,ch:'kier',w:o.pelne?1:blisko(d,o.zas||.17,(o.zas||.17)+.16)}},f=sd=>{const c=naP(zz,sd,al,1);c.p=r_(c.p);const d=dl(sub(sd?z.R:z.L,c.p))/u;c.w=o.pelne?1:blisko(d,.075,.16);if(o.nogi)c.w*=o.nogi[sd];return c};s.rl=[g(0)];s.rp=[g(1)];s.L=f(0);s.R=f(1);return s};
 return W.rg={J,K,Z,OK,OJ,OZ,AJ,aK,aZ,stan}}
const RO={};
// cięcie: kawałek, w którym człowiek tylko czeka, wyjęty; poza po obu stronach ta sama
const zCieciem=(N,t,a,b,d=.28)=>t<a-d?N.at(t):t>a+d?N.at(t+b-a):N.mia(N.at(t),N.at(t+b-a),S(a-d,a+d,t));
RO.wsiada=(W,V,sz,m)=>{const P=rowerG(W,V,sz),f=30,a=1.45,c=5.55,d=6.25,C=8.25-(d-c)-a;return wierny(W,V,sz,m,czas(C,f).map(s=>{const t=a+s,tr=t<c?t:t+d-c;return P.stan(zCieciem(P.K,t,c,d),P.OK,P.aK(tr),0,0,{nogi:[0,S(6.7,6.95,tr)]})}),f,0,'wsiada')};
RO.stoi=(W,V,sz,m)=>{const P=rowerG(W,V,sz),f=30,C=6;return wierny(W,V,sz,m,czas(C,f).map(s=>{const t=wahadlo(9.55,10.45,s,C);return P.stan(P.K.at(t),P.OK,P.aK(t),0,0,{nogi:[0,1]})}),f,1,'stoi')};
// pętla jazdy: równo 9 obrotów korby prosto z nagrania
const petlaR=P=>{if(P.pt)return P.pt;const OB=9,A=P.AJ,i0=10,g0=A[i0],cz=g=>{let i=i0-2;while(i<P.J.n-2&&A[i+1]>g)i++;return(i+(A[i]-g)/(A[i]-A[i+1]))/30},ta=i0/30,tb=cz(g0-PI2*OB);
 // poza jadącego przy danym kącie korby
 const przy=al=>{const c=g0-((((g0-al)%PI2)+PI2)%PI2);let i=8;while(i<P.J.n-2&&A[i+1]>c)i++;const k=cl((A[i]-c)/Math.max(1e-4,A[i]-A[i+1]),0,1);return P.J.mia(P.J.F[i],P.J.F[i+1],k)};
 return P.pt={OB,ta,tb,g0,przy,w:PI2*OB/(tb-ta),kat:t=>{const x=cl(t*30,0,P.J.n-1.001),i=x|0;return mi(A[i],A[i+1],x-i)}}};
RO.jedzie=(W,V,sz,m)=>{const P=rowerG(W,V,sz),L=petlaR(P),f=30,C=L.tb-L.ta;return wierny(W,V,sz,m,czas(C,f).map((s,i,T_)=>{const x=i/(T_.length-1)*C,t=L.ta+x,k=S(0,.6,x);let z=P.J.at(t),g=L.kat(t);if(k<1){z=P.J.mia(P.J.at(t+C),z,k);g=mi(L.kat(t+C)+PI2*L.OB,g,k)}const a=tor(C,x);return P.stan(z,P.OJ,g,V.lean*a,V.lean*a*V.sk,{pelne:1})}),f,1,'jedzie',{v:V.v})};
const faza=x=>((x%PI2)+PI2)%PI2;
// ruszanie: odbicie nogą od ziemi i siadanie na siodło z nagrania, potem nogi kręcą korbą aż do równej jazdy
RO.rusza=(W,V,sz,m)=>{const P=rowerG(W,V,sz),L=petlaR(P),f=30,t0=10.0,t1=13.25,a1=P.aK(t1),dr=faza(a1-L.g0)+PI2,tp=2*dr/L.w,C=t1-t0+tp,przO=sub(P.OJ,P.OK),st=czas(C,f).map(s=>{const t=t0+s,e=Math.max(0,t-t1),al=t<t1?P.aK(t):a1-L.w*e*e/(2*tp),k=S(t1-.1,t1+.8,t),z=P.K.at(Math.min(t,15.5));return P.stan(k>0?P.K.mia(z,przes(L.przy(al),przO),k):z,P.OK,al,0,0,{nogi:[S(12.7,13.1,t),1],pelne:t>13.15})}),r=wierny(W,V,sz,m,st,f,0,'rusza');r.vk=czas(C,f).map(s=>V.v*S(.55,C,s));return r};
// zatrzymanie: korba zwalnia, kolarz 10 zdejmuje lewą nogę, zsuwa się z siodła i staje na ziemi
RO.staje=(W,V,sz,m)=>{const P=rowerG(W,V,sz),L=petlaR(P),f=30,z0=3.25,z1=5.75,a1=P.aZ(z0),dr=faza(L.g0-a1)+PI2,tp=2*dr/L.w,C=tp+z1-z0,przO=sub(P.OJ,P.OZ),st=czas(C,f).map(s=>{const e=Math.min(s,tp),al=s<tp?L.g0-(L.w*e-L.w*e*e/(2*tp)):P.aZ(z0+s-tp)+(L.g0-dr-a1),k=S(tp-.55,tp+.25,s),z=P.Z.at(Math.max(2.9,z0+s-tp));return P.stan(k<1?P.Z.mia(przes(L.przy(al),przO),z,k):z,P.OZ,al,0,0,{nogi:[1-S(3.35,3.6,z0+s-tp),1],pelne:s<tp})}),r=wierny(W,V,sz,m,st,f,0,'staje');r.vk=czas(C,f).map(s=>V.v*(1-S(0,tp+1.2,s)));return r};
RO.wysiada=(W,V,sz,m)=>{const P=rowerG(W,V,sz),f=30;return wierny(W,V,sz,m,czas(4.15,f).map(s=>{const t=5.75+s;return P.stan(P.Z.at(t),P.OZ,P.aZ(Math.min(t,6.3)),0,0,{nogi:[0,1-S(6.35,6.6,t)],zas:.27})}),f,0,'wysiada')};
const tor=(C,x)=>{const y=((x/C)%1+1)%1;return S(.06,.18,y)-S(.27,.41,y)-S(.52,.64,y)+S(.76,.90,y)};
const odwroc=(r,naz)=>{const n=r.n,q=r.q.slice(),h=r.h.slice();for(let i=0;i<n;i++){r.q.set(q.subarray((n-1-i)*208,(n-i)*208),i*208);r.h.set(h.subarray((n-1-i)*3,(n-i)*3),i*3)}for(const k of['przechyl','skret','korba','vk'])if(r[k])r[k].reverse();r.ruchNazwa=naz;return r};
// ---------- MOTOR I SKUTER: kolarz 7 wsiada okrakiem, motocyklista siedzi na postoju, kierowca wyścigowy jedzie, kolarz 10 zsiada ----------
function motorG(W,V,sz){if(W.mg)return W.mg;const{u,ak}=W,Q=W.N.poza,K=W.N.kWsiada,Z=W.N.kZsiada,J=W.N.kierowca,x0=V.siedz[0]*u,p=sr(Q),a=sr(K,5.6,6.1),z=sr(Z,5.6,6.5),j0=sr(J,8,16),po=(o,x)=>(x.L[o]+x.R[o])/2,OP=[x0-p.H[0],ak-Math.min(p.L[1],p.R[1]),-p.zs],hy=p.H[1]+OP[1],OK=[po(0,p)+OP[0]-po(0,a),ak-Math.min(a.L[1],a.R[1]),-po(2,a)],FL=dod(a.L,OK),FR=dod(a.R,OK),OZ=sub(FL,z.L);FL[1]=ak;FR[1]=ak;
 // kierowca siedział trochę bokiem do kamery: cały obrócony o jeden stały kąt, tak żeby dłonie i stopy były równo po obu stronach
 const c=wsp([j0.L,j0.R,j0.dL,j0.dP]),fi=Math.atan2(c[2]-j0.H[2],c[0]-j0.H[0]),OJ=[x0-j0.H[0],hy-j0.H[1],-j0.H[2]],jaz=t=>przes(obrot(J.at(t),-fi,j0.H),OJ);V.obrot=fi/RD;
 const X=czas(8,5).map(s=>jaz(8+s)),j={};for(const k of['L','R','dL','dP'])j[k]=wsp(X.map(q=>q[k]));const kl_=wsp(X.map(q=>kula(W,q.fL,q.L))),kp_=wsp(X.map(q=>kula(W,q.fR,q.R)));
 const ch=wsp([dod(p.dL,OP),dod(p.dP,OP),j.dL,j.dP].map(x=>[x[0],x[1],Math.abs(x[2])]));V.chwyt=[ch[0]/u,ch[1]/u,Math.max(.24,ch[2]/u)];V.siedz=[V.siedz[0],hy/u-W.kr];V.pod=[(kl_[0]+kp_[0])/2/u,(kl_[1]+kp_[1])/2/u,(kp_[2]-kl_[2])/2/u];V.ster={p:[V.chwyt[0]+.13,V.chwyt[1]-.17],kat:V.ster.kat};
 const stan=(z,te,fi,o={})=>{const y=przech_(z,te),g=sd=>{const M=manetka(W,V,sd,te,fi,1),d=dl(sub(sd?y.dP:y.dL,M.p))/u;M.w=o.pelne?1:blisko(d,.22,.42);return M};return{q:y.q,h:y.H,te,fi,ga:0,rl:[g(0)],rp:[g(1)],L:o.L||null,R:o.R||null}};
 return W.mg={FL,FR,jaz,stan,K:t=>przes(K.at(t),OK),Q:t=>przes(Q.at(t),OP),Z:t=>przes(Z.at(t),OZ),mia:K.mia}}
const RU={},stoiM=s=>wahadlo(.1,1.5,s,6);
RU.wsiada=(W,V,sz,m)=>{const P=motorG(W,V,sz),f=30,a=1.45;return wierny(W,V,sz,m,czas(5.1,f).map(s=>{const t=a+s,k=S(5.55,6.5,t);return P.stan(P.mia(P.K(t),P.Q(stoiM(0)),k),0,0,{L:{p:P.FL,w:S(4.85,5.6,t)},R:{p:P.FR,w:S(5.0,5.45,t)},pelne:t>5.2})}),f,0,'wsiada')};
RU.stoi=(W,V,sz,m)=>{const P=motorG(W,V,sz),f=30;return wierny(W,V,sz,m,czas(6,f).map(s=>P.stan(P.Q(stoiM(s)),0,0,{L:{p:P.FL,w:1},R:{p:P.FR,w:1},pelne:1})),f,1,'stoi')};
RU.jedzie=(W,V,sz,m)=>{const P=motorG(W,V,sz),f=30,C=8;return wierny(W,V,sz,m,czas(C,f).map(s=>{const k=S(C-.7,C,s),a=tor(C,s),te=V.lean*a,z=P.jaz(8+s);return P.stan(k>0?P.mia(z,P.jaz(8+s-C),k):z,te,te*V.sk,{pelne:1})}),f,1,'jedzie',{v:V.v})};
RU.rusza=(W,V,sz,m)=>{const P=motorG(W,V,sz),f=30,C=1.7,r=wierny(W,V,sz,m,czas(C,f).map(s=>{const A=P.Q(stoiM(0)),B=P.jaz(8+s-C),z=P.mia(A,B,S(.1,1.4,s)),no=(F,fa,fb,x,k)=>({p:dod(mi3(F,x,k),[0,.05*Math.sin(Math.PI*k)/m,0]),w:1,fq:nlq(fa,fb,k)});return P.stan(z,0,0,{pelne:1,L:no(P.FL,A.fL,B.fL,B.L,S(.6,1.45,s)),R:no(P.FR,A.fR,B.fR,B.R,S(.2,1.0,s))})}),f,0,'rusza');r.vk=czas(C,f).map(s=>V.v*S(.15,C+.6,s));return r};
RU.staje=(W,V,sz,m)=>odwroc(RU.rusza(W,V,sz,m),'staje');
RU.wysiada=(W,V,sz,m)=>{const P=motorG(W,V,sz),f=30;return wierny(W,V,sz,m,czas(4.05,f).map(s=>{const t=5.9+s,k=S(.05,.95,s),z=P.mia(P.Q(stoiM(0)),P.Z(t),k),kr_=S(.35,1.0,s);return P.stan(z,0,0,{pelne:t<6.4,L:{p:P.FL,w:1-S(9.2,9.6,t)},R:{p:mi3(P.FR,z.R,kr_),w:1-S(.9,1.1,s)}})}),f,0,'wysiada')};
// ---------- HULAJNOGA: człowiek na desce ----------
function hulG(W,V,sz){if(W.hg)return W.hg;const{u,ak}=W,D=W.N.dStop,y0=Math.min(...D.F.map(z=>z.L[1])),des=Math.min(...D.F.map(z=>z.R[1]))-y0;V.pokl=des/u;
 // cała postać obrócona na sztywno o jeden stały kąt: tak, żeby obie stopy z jazdy mieściły się na podeście, a klatka patrzyła jak najbardziej do przodu. Nic poza tym
 const kL=N_=>{let x=0,z=0;for(let i=0;i<=4;i++){const q=N_.at(i*.03);x+=q.R[0]-q.L[0];z+=q.R[2]-q.L[2]}/* podest ma V.szer, but 9,5 cm: o tyle stopy mogą się rozejść na boki */return Math.atan2(z,x)-Math.asin(Math.min(.5,(V.szer-.095)*u/(Math.hypot(x,z)/5)))},fi=kL(D),fq=kL(W.N.dPcha);V.obrot=-fi/RD;
 const sx0=V.sp[0];let cof=0;const ukl=(z,f=fi)=>{const c=z.R.slice(),y=obrot(z,-f,c);return przes(y,[(sx0-cof)*u-c[0],ak-y0,(V.szer-.095)/2*u-c[2]])};
 const stan=(z,te,fi,x)=>{const y=przech_(z,te),g=sd=>manetka(W,V,sd,te,fi,1);return{q:y.q,h:y.H,te,fi,ga:0,x,rl:[g(0)],rp:[g(1)],L:null,R:null}};
 // jak daleko od kierownicy stoi: tyle, żeby przy najmocniejszym odepchnięciu łokcie miały miejsce, a w staniu ręce sięgały
 {const M=[0,1].map(sd=>manetka(W,V,sd,0,0,1).p),L_=[[7,8,9],[15,16,17]],poz=[];for(let t=1.55;t<=3.4;t+=.15)poz.push(ukl(D.at(t)));for(let t=.1;t<1.2;t+=.15)poz.push(przes(ukl(W.N.dPcha.at(t),fq),[0,y0-Math.min(...W.N.dPcha.F.map(q=>q.L[1])),0]));const dn=poz.map(z=>{const P=poza(sz,z.q,[z.H[0]/W.b,z.H[1]/W.b-1,z.H[2]/W.b]);return L_.map((a,sd)=>[sub(M[sd],P(a[0])),dl(sub(P(a[1]),P(a[0])))+dl(sub(P(a[2]),P(a[1])))])});let bst=1e9,bc=0;for(let c=0;c<=.14;c+=.01){let k=0;for(const x of dn)for(const[d,l]of x){const q=Math.hypot(d[0]+c*u,d[1],d[2])/l;k+=Math.max(0,.56-q)**2*6+Math.max(0,q-1.06)**2*10}k+=c*c*.15;if(k<bst){bst=k;bc=c}}cof=bc;V.sp=[V.sp[0]-bc,(V.szer-.095)/2]}
 return W.hg={D,Q:W.N.dPcha,ukl,stan,y0,des,fi,fq}}
const RH={},pred=(st,f)=>gl(st.map((z,i)=>(st[Math.min(st.length-1,i+1)].x-st[Math.max(0,i-1)].x)/2*f),3);
RH.stoi=(W,V,sz,m)=>{const P=hulG(W,V,sz),f=30,C=6;return wierny(W,V,sz,m,czas(C,f).map(s=>P.stan(P.ukl(P.D.at(wahadlo(1.55,2.15,s,C))),0,0)),f,1,'stoi')};
RH.staje=(W,V,sz,m)=>{const P=hulG(W,V,sz),f=30;return wierny(W,V,sz,m,czas(1.55,f).map(s=>P.stan(P.ukl(P.D.at(s)),0,0,P.D.at(s).R[0])),f,0,'staje')};
// ruszanie: prawdziwe odepchnięcie z miejsca; gdy noga wraca na podest, przechodzi w postawę z jazdy tego samego człowieka
RH.rusza=(W,V,sz,m)=>{const P=hulG(W,V,sz),f=30,E=P.ukl(P.D.at(.02));return wierny(W,V,sz,m,czas(2.25,f).map(s=>{const z=P.D.at(1.55+s),y=P.ukl(z),k=S(3.22,3.62,1.55+s);return P.stan(k>0?P.D.mia(y,E,k):y,0,0,z.R[0])}),f,0,'rusza')};
RH.odpycha=(W,V,sz,m)=>{const P=hulG(W,V,sz),f=30,N=P.Q,a=.0,C=1.25,U=t=>{const z=P.ukl(N.at(t),P.fq);return przes(z,[0,P.y0-Math.min(...N.F.map(q=>q.L[1])),0])};const st=czas(C,f).map(s=>{const k=S(C-.30,C,s),z=N.at(a+s),y=k>0?N.mia(U(a+s),U(a+s-C<0?Math.max(0,a+s-C):0),k):U(a+s);return P.stan(y,0,0,z.R[0])}),v=pred(st,f).map(x=>x/W.u);return wierny(W,V,sz,m,st,f,1,'odpycha',{v:v.reduce((p,q)=>p+q)/v.length})};
RH.jedzie=(W,V,sz,m)=>{const P=hulG(W,V,sz),f=30,C=8;return wierny(W,V,sz,m,czas(C,f).map(s=>{const k=tor(C,s),te=V.lean*k;return P.stan(P.ukl(P.D.at(wahadlo(.0,.10,s,C/2))),te,te*V.sk)}),f,1,'jedzie',{v:V.v})};
// wchodzenie: człowiek robi krok na podwyższenie; stopa na ziemi nie rusza się z miejsca, podest jest tam, gdzie postawił drugą
RH.wsiada=(W,V,sz,m)=>{const P=hulG(W,V,sz),f=30,{u,ak}=W,K=W.N.stopien,E=P.ukl(P.D.at(1.55)),L0=wsp([0,.1,.2,.3].map(t=>K.at(t).L)),O=[E.L[0]-L0[0],ak-L0[1],E.L[2]-L0[2]],k1=przes(K.at(1.2),O),dR=sub(E.R,k1.R);V.krok=dl(dR);return wierny(W,V,sz,m,czas(1.9,f).map(s=>{const t=Math.min(1.2,s),z=przes(K.at(t),O),k=S(1.0,1.85,s),y=K.mia(z,E,k),c=P.stan(y,0,0),d=S(.2,1.0,t);c.rl[0].w=S(.3,1.0,s);c.rp[0].w=S(.55,1.25,s);c.R={p:dod(mi3(dod(z.R,dR,d),E.R,k),[0,0,0]),w:1};c.L={p:mi3(dod(z.L,[0,0,0]),E.L,k),w:1};return c}),f,0,'wsiada')};
RH.wysiada=(W,V,sz,m)=>odwroc(RH.wsiada(W,V,sz,m),'wysiada');
T.RUCHYS={wsiada:'Wsiada',stoi:'Siedzi na postoju',rusza:'Rusza',jedzie:'Jedzie',staje:'Zatrzymuje się',wysiada:'Zsiada',odpycha:'Odpycha się nogą'};
T.RUCHYH={wsiada:'Wchodzi na hulajnogę',stoi:'Stoi z nogą na ziemi',rusza:'Rusza, odpycha się',odpycha:'Odpycha się nogą',jedzie:'Jedzie',staje:'Zatrzymuje się',wysiada:'Schodzi'};
// które kawałki nagrań są potrzebne
const OKNA={kWsiada:[0,16.6],kJedzie:[0,11],kZsiada:[0,13.4],dStop:[0,4],poza:[0,1.63],dPcha:[0,2.2],stopien:[0,2],kierowca:[5,25.5],siedzi:[3,18]},TYP={motor:['kWsiada','kZsiada','poza','kierowca'],rower:['kJedzie','kWsiada','kZsiada'],hulajnoga:['dStop','dPcha','stopien']};
const PN=new WeakMap();
T.nagranie=async(k,sz,klip)=>{let M=PN.get(sz);if(!M)PN.set(sz,M={});if(!M[k])M[k]=(async()=>{const[a,b]=OKNA[k],N=nag(await klip(NR[k]),sz,a,b),at=N.at;N.at=s=>at(s-a);N.od=a;return N})().catch(e=>{delete M[k];throw e});return M[k]};
T._.zywo=zywo;T._.naloz=naloz;T._.nag=nag;
T.luz=async(sz,klip)=>{if(!LUZ.get(sz)){const q=nag(await klip(873),sz,0,.1).F[0].q;LUZ.set(sz,[[LH,22],[PH,37]].map(([h,b])=>Array.from({length:15},(_,k)=>mul(inv(qs(q,h)),qs(q,b+k)))))}};T._.nag=nag;T._.glp=glp;T._.luzPalce=sz=>LUZ.get(sz);
T.siodlo=async(ak,sz,m,V0,klip)=>{const V=JSON.parse(JSON.stringify(V0)),N={};for(const k of TYP[V.typ])N[k]=await T.nagranie(k,sz,klip);await T.luz(sz,klip);const W=wzor(N,sz,m,V),R=V.typ==='rower'?RO:V.typ==='hulajnoga'?RH:RU;if(!R[ak])throw new Error(ak);const r=R[ak](W,V,sz,m);r.V=V;if(r.vk){let x=0;r.dr=r.vk.map((v,i)=>{const y=x;x+=v/r.fps;return y})}return r};
// ---------- AUTO: człowiek z nagrania wchodzi do auta. Ciało przesuwane jest w całości, drzwi otwiera jego dłoń, stopy omijają próg ----------
// zero okna czasu nagrania kierowcy: prawdziwe skręty kierownicą
const KA=16.6,KC=8;
function autoG(sz,m,V,N){const u=1/m,b=sz.biodraY,ak=sz.stopaY,J=miejsca(V,u),M=J.M,zh=M([V.zawias[0],0,V.zawias[1]]),dz=[dlon(sz,0),dlon(sz,1)],mxY=(()=>{const P=sz.m.pos;let y=0;for(let i=1;i<P.length;i+=3)y=Math.max(y,P[i]);return y})(),H5=sz.rest[sz.k[5]],cz=mxY-H5[1],fo=M(V.fotel);
 const dlo=(q,P,s)=>dod(P(s?PH:LH),rot(qs(q,s?PH:LH),dz[s].f),dz[s].d*.9);
 // wysokość podłoża pod stopą: ziemia, próg, podłoga auta
 const zP=V.klamka[2],grunt=z=>{z/=u;return z<zP-.03?0:z<zP+.06?mi(0,V.prog,(z-zP+.03)/.09):z<zP+.27?V.prog:mi(V.prog,V.podl,cl((z-zP-.27)/.07,0,1))};
 const stopa=(X,wn)=>{/* wn(i): 0..1, stopa już w środku, nie stoi na progu */if(wn)X=X.map((p,i)=>{const z0=(V.wew_z+.085)*u,w=wn(i);return p[2]<z0&&w>0?[p[0],p[1],mi(p[2],z0,w)]:p});/* X: [x,y,z] kostki po klatkach; y podniesione tam, gdzie próg albo podłoga są wyżej niż w nagraniu */const nd=X.map(p=>{const g=grunt(p[2]);return g>0?g*u+ak+(g>=V.prog-.001&&V.prog>V.podl?.035*u:0):-1e3}),hi=nd.map(x=>Math.max(x,ak)),g=gl(obw(hi,5),5),k=gl(nd.map(x=>x>0?1:0),5);return X.map((p,i)=>[p[0],Math.max(p[1],k[i]>.001?mi(ak,g[i],Math.min(1,k[i]*1.6)):p[1],nd[i]),p[2]])};
 // dach: o ile całe ciało musi się przechylić wokół bioder, żeby głowa przeszła. Zwykle zero
 const dach=(Q,H,sied,staly)=>{const th=[],os=[];for(let i=0;i<Q.length;i++){const P=poza(sz,Q[i],H[i]),c=P(0),g=P(5),t=dod(g,rot(qs(Q[i],5),[0,1,0]),cz),d=sub(t,c),z=t[2]/u,lim=(z<V.dach[1]-.16?9:z<V.dach[1]+.06?V.dach[0]:V.sufit-.005)*u;let hz=[d[0],0,d[2]];if(staly||(sied&&sied(i))||dl(hz)<.16*dl(d))hz=[-1,0,0];hz=nrm(hz);const ax=krz([0,1,0],hz);let a=0;while(a<.7&&c[1]+rot(osR(ax,a),d)[1]>lim)a+=.01;th.push(a);os.push(ax)}if(staly){const a=Math.max(...th);return th.map(()=>a<.002?null:osR(krz([0,1,0],[-1,0,0]),a))}const A=obw(th,5),X=[0,1,2].map(k=>gl(gl(os.map((o,i)=>{let j=i;for(let d=0;d<=5;d++){if(th[i-d]>=A[i]-1e-9){j=i-d;break}if(th[i+d]>=A[i]-1e-9){j=i+d;break}}return os[j][k]*A[i]}),5),4));return A.map((_,i)=>{const v=[X[0][i],X[1][i],X[2][i]],a=dl(v);return a<.002?null:osR(v.map(x=>x/a),a)})};
 // wysoki człowiek: fotel w dół do 6 cm, reszta oparcie, a potem fotel do przodu, aż ręce sięgną kierownicy
 const fotel=(qs_,ds0,pas)=>{let dy=0,a=0,ds=ds0;const ax=krz([0,1,0],[-1,0,0]),wy=(q,a_)=>{const P=poza(sz,q,[0,0,0]),c=P(0),d=sub(dod(P(5),rot(qs(q,5),[0,1,0]),cz),c);return rot(osR(ax,a_),d)[1]};const e=Math.max(...qs_.map(q=>fo[1]+wy(q,0)))-(V.sufit-.006)*u;if(e>0){dy=Math.min(e,.06*u);while(a<.6&&Math.max(...qs_.map(q=>fo[1]-dy+wy(q,a)))>(V.sufit-.006)*u)a+=.01}
  if(!pas)for(let k=0;k<30;k++){let br=0;for(const q0 of qs_){const q=q0.slice();if(a)for(let j=0;j<NK;j++)obr(q,j,osR(ax,a));const P=poza(sz,q,[(fo[0]+ds)/b,(fo[1]-dy)/b-1,fo[2]/b]);[[7,8,9,0,-78],[15,16,17,1,78]].forEach(([A,B,C,w,g])=>{const l=(dl(sub(P(B),P(A)))+dl(sub(P(C),P(B))))*.985+dz[w].d*.62;br=Math.max(br,dl(sub(J.rim(g),P(A)))-l)})}if(br<=0||ds>=.34*u)break;ds+=Math.max(.004*u,br*.8)}
  return{fo:[fo[0],fo[1]-dy,fo[2]],ds,dy,a}};
 return{u,b,ak,J,M,zh,dz,dlo,stopa,dach,fotel,cz,grunt}}
// wspólne wykończenie: stan po stanie do silnika wiernego
function autoS(W0,V,sz,m,X,nazwa,o){const W={b:W0.b,u:W0.u,dz:W0.dz};const r=wierny(W,V,sz,m,X,o.f||30,!!o.petla,nazwa,o);r.pojazd=1;if(T.dbg&&T.dbg.n===nazwa)T.dbg.X=X;r.drzwi=o.drzwi||X.map(()=>0);r.skret=o.skret||X.map(()=>0);delete r.korba;delete r.siodlo;r.dachKat=o.kat||0;return r}
const obokDrzwi=(G_,V,P0,f,al,a,b,off,kier)=>{const{u}=G_,L=V.zawias[0]-V.klamka[0]+.12,z0=[V.zawias[0],V.zawias[1]];let s=0;const zle=()=>{for(let i=Math.round(a*f);i<=Math.min(P0.length-1,Math.round(b*f));i+=2){const k=al(i/f)*RD;if(k<.03)continue;const e=[-Math.cos(k),-Math.sin(k)],p=P0[i];for(const[A,B,ra]of[[p.bl,p.kl,.085],[p.kl,p.l,.06],[p.bp,p.kp,.085],[p.kp,p.p,.06]])for(let t=0;t<=1;t+=.2){const x=mi(A[0],B[0],t)/u+off[0]/u+kier[0]*s-z0[0],z=mi(A[2],B[2],t)/u+off[2]/u+kier[2]*s-z0[1],w=x*e[0]+z*e[1],c=cl(w,0,L),d=Math.hypot(x-c*e[0],z-c*e[1]);if(d<ra+.045)return true}}return false};while(s<.6&&zle())s+=.01;return[kier[0]*s*u,0,kier[2]*s*u]};
const katD=(G_,p,gr)=>{const x=-(p[0]-G_.zh[0]),z=-(p[2]-G_.zh[2]),ro=Math.hypot(x,z);return{ro,a:Math.atan2(z,x)/RD+Math.asin(cl(gr*G_.u/ro,-.6,.6))/RD}};
// punkt na drzwiach najbliżej dłoni z nagrania
const naDrzwiach=(G_,V,p,a,gr,lo,hi)=>{const{ro}=katD(G_,p,gr);return G_.J.na(a,cl(ro/G_.u,.28,V.zawias[0]-V.klamka[0]+.10),cl(p[1]/G_.u,lo,hi),gr)};
const siega=(G_,sz,Qi,Hi,cel,wg)=>{const{u,b}=G_,V3=Hi.map((h,i)=>{const w=wg(i);if(w<=0)return[0,0,0];const P=poza(sz,Qi[i],h),A=P(7),dl_=dl(sub(P(8),A))+dl(sub(P(9),P(8)))+dl(sub(G_.dlo(Qi[i],P,0),P(9)))*.80,d=sub(cel(i),A),e=dl(d)-dl_*.97;if(e<=0)return[0,0,0];const k=nrm([d[0],Math.min(0,d[1])*1.5,d[2]]);return k.map(x=>x*Math.min(e*1.15,.36*u)*w)}),mg=gl(obw(V3.map(dl),9),7),kd_=[0,1,2].map(k=>gl(V3.map(v=>v[k]),14)),X=[0,1,2].map(k=>mg.map((x,i)=>{const d=[kd_[0][i],kd_[1][i],kd_[2][i]],l=dl(d);return l>1e-6?d[k]/l*x:0}));Hi.forEach((h,i)=>{h[0]+=X[0][i]/b;h[1]+=Math.max(X[1][i],-.17*u)/b;h[2]+=X[2][i]/b});return X};
// drzwi nie mogą wejść w nogę: najmniejszy kąt, przy którym noga jest po wewnętrznej stronie
const wNoge=(G_,V,Ps)=>{let a=0;for(const[p,r]of Ps){const x=-(p[0]-G_.zh[0])/G_.u,z=-(p[2]-G_.zh[2])/G_.u+r;if(x<.12||x>V.zawias[0]-V.klamka[0]+.14||z<=0)continue;a=Math.max(a,Math.atan2(z,x)/RD)}return a};
T.wsiada=async function(c,sz,m,V,o={}){const N=wczyt(c,sz,[[0,'l'],[.35,'l'],[.95,'p'],[2.3,'p'],[2.75,'l'],[3.45,'l']]),{Q,H,P0,kl,n}=N,G_=autoG(sz,m,V),{u,b,ak,J,M,dlo}=G_,f0=M(V.fotel),K=V.kat||50,f=N.f,ko=P0[n-1],pas=!!o.pasazer,t=i=>i/f;
 const pl=i=>{const P=poza(sz,Q[i],H[i]);return[dlo(Q[i],P,0),dlo(Q[i],P,1)]},PL=P0.map((_,i)=>pl(i)),ke=PL[n-1];
 // fotel dosunięty tak, jak siedział człowiek: tyle, ile miał od bioder do kierownicy
 const{fo,ds}=G_.fotel([Q[pas?kl(5.15):n-1]],pas?0:cl((J.rim(-78)[0]+J.rim(78)[0])/2-((ke[0][0]+ke[1][0])/2-ko.H[0])-f0[0],0,.17*u),pas),C=[fo[0]+ds-ko.H[0],fo[1]-ko.H[1],fo[2]-ko.H[2]];
 const ht=kl(1.25),oA=sub(M(V.klamka),PL[ht][0]),al0=s=>K*S(1.38,2.1,s),CF=obokDrzwi(G_,V,P0,f,al0,1.35,2.35,oA,[-.75,0,-.66]),A=[oA[0]+CF[0],0,oA[2]+CF[2]];
 const ko_=pas?kl(5.15):n-1,nn=ko_+1,yk=s=>S(2.8,3.95,s),off=(s,a,e)=>{const k=S(a,e,s);return[mi(A[0],C[0],k),0,mi(A[2],C[2],k)]};
 const Hi=[],Qi=[];for(let i=0;i<nn;i++){const s=t(i),d=off(s,2.05,2.75);Hi.push([H[i][0]+d[0]/b,H[i][1]+C[1]*yk(s)/b,H[i][2]+d[2]/b]);Qi.push(Q[i].slice())}
 const LR=['l','p'].map((k,w)=>G_.stopa(Hi.map((_,i)=>{const s=t(i),d=w?off(s,2.5,3.05):off(s,2.12,2.64),p=P0[i][k];return[p[0]+d[0],p[1],p[2]+d[2]]}),i=>w?S(2.7,3.1,t(i)):S(3.75,4.15,t(i))));
 {const K0=(()=>{let z=0,k=0;Hi.forEach((h,i)=>{if(t(i)>2.6&&t(i)<3.2){z+=katD(G_,dlo(Qi[i],poza(sz,Qi[i],h),0),0).a;k++}});return cl(z/k,38,K)})(),a1=s=>K0*S(1.38,2.3,s);for(let k=0;k<2;k++)siega(G_,sz,Qi,Hi,i=>{const s=t(i);if(s<1.75)return J.na(a1(s),J.roK,V.klamka[1],J.grK);return naDrzwiach(G_,V,dlo(Qi[i],poza(sz,Qi[i],Hi[i]),0),a1(s),0,.62,V.pas+.02)},i=>S(.7,1.0,t(i))*(1-S(3.2,3.5,t(i))))}
 const tl=G_.dach(Qi,Hi,i=>t(i)>4.95);tl.forEach((R,i)=>{if(R)for(let j=0;j<NK;j++)obr(Qi[i],j,R)});
 const PP=Hi.map((h,i)=>{const P=poza(sz,Qi[i],h);return{d:[dlo(Qi[i],P,0),dlo(Qi[i],P,1)],P}}),nog=Hi.map((h,i)=>{const P=poza(sz,Qi[i],h),s=t(i);return s>3.3?[[LR[0][i],.07],[mi3(P(10),LR[0][i],.5),.09],[dod(LR[0][i],[.10*u,0,0]),.06]]:[[LR[0][i],.07]]});
 // kąt drzwi prosto z dłoni, która je ciągnie
 const gZ=J.grK,gB=0,gW=J.grW*.55;const K2=(()=>{const X=PP.filter((_,i)=>t(i)>2.6&&t(i)<3.2).map(x=>katD(G_,x.d[0],0).a);return cl(X.reduce((p,q)=>p+q,0)/X.length,38,K)})();let mo=0;const ot=PP.map((x,i)=>{const s=t(i);if(s<1.36)return 0;if(s>2.55)return K2;const g=mi(gZ,gB,S(1.55,1.85,s));return mo=Math.max(mo,cl(katD(G_,x.d[0],g).a-katD(G_,PP[kl(1.34)].d[0],gZ).a*(1-S(1.36,2.2,s)),0,K2))});
 let mn=K2;const zam=PP.map((x,i)=>{const s=t(i);if(s<3.25)return K2;if(s>5.25)return 0;const g=mi(gB,gW,S(3.6,3.95,s));mn=Math.min(mn,cl(katD(G_,x.d[0],g).a,0,K2));return mn*(1-S(4.7,5.2,s))}),ng=gl(obw(nog.map((x,i)=>t(i)>3.2&&t(i)<5.2?wNoge(G_,V,x)*1:0),3),3),dr=gl(ot.map((a,i)=>Math.min(mi(0,K,S(1.38,2.5,t(i))*.0+1)*1,t(i)<2.9?mi(a,K2,S(2.1,2.55,t(i))):Math.max(zam[i],ng[i]))),4).map((x,i)=>t(i)<1.3?0:x);
 const X=Hi.map((h,i)=>{const s=t(i),x=PP[i],a=dr[i],P=x.d,w=(p,q0,lo,hi)=>q0*(1-S(lo,hi,dl(sub(p,P[0]))/u)),k1=naDrzwiach(G_,V,P[0],a,J.grW*(1-S(V.pas-.12,V.pas,P[0][1]/u)),.62,V.pas+.03),k2=naDrzwiach(G_,V,P[0],a,J.grW+.035,.5,V.pas-.06),pK=J.na(a,J.roK,V.klamka[1],gZ);
  return{q:Qi[i],h:h.map(y=>y*b+0),H:0,L:{p:LR[0][i],w:1},R:{p:LR[1][i],w:1},rl:[{p:pK,od:P[0],w:S(.72,1.12,s)*(1-S(1.55,1.9,s)),ch:'klamka'},{p:k1,od:P[0],w:S(1.6,1.95,s)*(1-S(3.2,3.85,s)),ch:'rama'},{p:k2,od:P[0],w:S(3.2,3.85,s)*(1-S(5.4,5.9,s)),ch:'klamka'},pas?{w:0,p:P[0],od:P[0]}:(()=>{const[F,N_]=J.trz(-78);return{p:J.rim(-78),g:.9,F,N:N_,w:S(5.4,5.9,s),ch:'kier'}})()],rp:[pas?{w:0,p:P[1],od:P[1]}:(()=>{const[F,N_]=J.trz(78);return{p:J.rim(78),g:.9,F,N:N_,w:S(5.45,6.0,s),ch:'kier'}})()]}});
 X.forEach((z,i)=>z.h=[Hi[i][0]*b,(Hi[i][1]+1)*b,Hi[i][2]*b]);
 const r=autoS(G_,V,sz,m,X,'wsiada',{f,drzwi:dr,kat:Math.max(...tl.map(R=>R?2*Math.acos(Math.min(1,Math.abs(R[3])))/RD:0))});r.dosuniecie=ds/u;r.tl=tl;return r};
T.wysiada=async function(c,sz,m,V,o={}){const N=wczyt(c,sz,[[2.5,'l'],[3.4,'l'],[3.7,'p'],[4.4,'l'],[5.9,'l'],[6.3,'p'],[7.1,'l']],90),{Q,H,P0,kl,n}=N,G_=autoG(sz,m,V),{u,b,ak,J,M,dlo}=G_,f0=M(V.fotel),K=V.kat||50,f=N.f,pas=!!o.pasazer,t=i=>i/f,p0=P0[0];
 const PL=P0.map((_,i)=>{const P=poza(sz,Q[i],H[i]);return[dlo(Q[i],P,0),dlo(Q[i],P,1)]}),ke=PL[0],{fo,ds}=G_.fotel([Q[0]],pas?0:cl((J.rim(-78)[0]+J.rim(78)[0])/2-((ke[0][0]+ke[1][0])/2-p0.H[0])-f0[0],0,.17*u),pas),C=[fo[0]+ds-p0.H[0],fo[1]-p0.H[1],fo[2]-p0.H[2]];
 // przy domykaniu dłoń pcha drzwi: człowiek stoi tak, żeby leżała na zamkniętych drzwiach
 const ht=kl(5.45),cel=[V.klamka[0]*u,0,(V.klamka[2]-.01)*u],oA=[cel[0]-PL[ht][0][0],0,cel[2]-PL[ht][0][2]],al0=s=>K*(1-S(4.5,5.4,s)),A=dod(oA,obokDrzwi(G_,V,P0,f,al0,3.9,5.4,oA,[-.94,0,-.34]));
 const off=(s,a,e)=>{const k=S(a,e,s);return[mi(C[0],A[0],k),0,mi(C[2],A[2],k)]},Hi=[],Qi=[];for(let i=0;i<n;i++){const s=t(i),d=off(s,2.95,3.75);Hi.push([H[i][0]+d[0]/b,H[i][1]+C[1]*(1-S(2.3,3.1,s))/b,H[i][2]+d[2]/b]);Qi.push(Q[i].slice())}
 const LR=['l','p'].map((k,w)=>G_.stopa(Hi.map((_,i)=>{const s=t(i),d=w?off(s,3.02,3.55):off(s,3.6,4.2),p=P0[i][k];return[p[0]+d[0],p[1],p[2]+d[2]]}),i=>w?1-S(3.0,3.3,t(i)):1-S(1.85,2.15,t(i))));
 for(let k=0;k<2;k++)siega(G_,sz,Qi,Hi,i=>naDrzwiach(G_,V,dlo(Qi[i],poza(sz,Qi[i],Hi[i]),0),al0(t(i)),J.grK*.6,.6,V.pas-.02),i=>S(4.3,4.7,t(i))*(1-S(5.5,5.9,t(i))));
 const tl=G_.dach(Qi,Hi,i=>t(i)<1.1);tl.forEach((R,i)=>{if(R)for(let j=0;j<NK;j++)obr(Qi[i],j,R)});
 const PP=Hi.map((h,i)=>{const P=poza(sz,Qi[i],h);return{d:[dlo(Qi[i],P,0),dlo(Qi[i],P,1)],P}}),nog=Hi.map((h,i)=>{const P=poza(sz,Qi[i],h);return[[LR[0][i],.07],[dod(LR[0][i],[.10*u,0,0]),.06],[mi3(P(10),LR[0][i],.5),.09]]});
 const gW=J.grW*.55;let mo=0;const ot=PP.map((x,i)=>{const s=t(i);if(s<.95)return 0;if(s>2.5)return K;return mo=Math.max(mo,cl(katD(G_,x.d[0],gW).a*S(.95,1.35,s),0,K))}),ng=gl(obw(nog.map((x,i)=>t(i)>1.2&&t(i)<3?wNoge(G_,V,x):0),4),4);
 let mn=K;const zam=PP.map((x,i)=>{const s=t(i);if(s<4.3)return K;if(s>5.45)return 0;mn=Math.min(mn,cl(katD(G_,x.d[0],J.grK*.6).a,0,K));return mn*(1-S(5.0,5.45,s))}),dr=gl(ot.map((a,i)=>t(i)<3.4?Math.min(K,Math.max(a,ng[i],K*S(1.7,2.6,t(i)))):zam[i]),4).map((x,i)=>t(i)<.9?0:x);
 const X=Hi.map((h,i)=>{const s=t(i),P=PP[i].d,a=dr[i],k2=naDrzwiach(G_,V,P[0],a,J.grW+.035,.5,V.pas-.06),k3=naDrzwiach(G_,V,P[0],a,J.grK*.6,.6,V.pas-.02),[F0,N0]=J.trz(-78),[F1,N1]=J.trz(78);
  return{q:Qi[i],h:[Hi[i][0]*b,(Hi[i][1]+1)*b,Hi[i][2]*b],L:{p:LR[0][i],w:1},R:{p:LR[1][i],w:1},rl:[pas?{w:0,p:P[0],od:P[0]}:{p:J.rim(-78),g:.9,F:F0,N:N0,w:1-S(.3,.8,s),ch:'kier'},{p:k2,od:P[0],w:S(.3,.8,s)*(1-S(1.9,2.35,s)),ch:'klamka'},{p:k3,od:P[0],w:S(4.35,4.85,s)*(1-S(5.45,5.8,s)),ch:'plask'}],rp:[pas?{w:0,p:P[1],od:P[1]}:{p:J.rim(78),g:.9,F:F1,N:N1,w:1-S(.45,1.0,s),ch:'kier'}]}});
 const r=autoS(G_,V,sz,m,X,'wysiada',{f,drzwi:dr,kat:Math.max(...tl.map(R=>R?2*Math.acos(Math.min(1,Math.abs(R[3])))/RD:0))});r.dosuniecie=ds/u;r.tl=tl;return r};
// jazda: kierowca wyścigowy naprawdę skręca, kierownica idzie za jego dłońmi. Pasażer: człowiek nagrany na krześle
T.jedzie=async function(Nk,sz,m,V,o={}){const pas=!!o.pasazer,G_=autoG(sz,m,V),{u,b,ak,J,M}=G_,f0=M(V.fotel),a=pas?4:KA,C=KC,f=30,X0=(o.probka?[.5,1.7,2.9,4.1,5.3,6.5]:czas(C,f)).map(s=>{const k=S(C-.7,C,s),z=Nk.at(a+s);return k>0?Nk.mia(z,Nk.at(a+s-C),k):z}),sr_=wsp(X0.map(z=>z.H)),j={};for(const k of['L','R','dL','dP'])j[k]=wsp(X0.map(z=>z[k]));
 const{fo,ds}=G_.fotel([0,.2,.4,.6,.8].map(k=>X0[Math.round(k*(X0.length-1))].q),pas?0:cl((J.rim(-78)[0]+J.rim(78)[0])/2-((j.dL[0]+j.dP[0])/2-sr_[0])-f0[0],0,.17*u),pas),O=[fo[0]+ds-sr_[0],fo[1]-sr_[1],fo[2]-sr_[2]],nx=M([V.noga,0,0])[0]+fo[0]-(j.L[0]+j.R[0])/2-O[0];
 // skręt kierownicy: kąt linii między dłońmi
 const kd=X0.map(z=>Math.atan2(z.dP[1]-z.dL[1],z.dP[2]-z.dL[2])/RD),ks=kd.reduce((p,q)=>p+q)/kd.length,fi=pas?X0.map(()=>0):gl(kd.map(x=>-(x-ks)*(o.kat||1.6)),3);fi[fi.length-1]=fi[0];
 const Hi=X0.map(z=>dod(z.H,O)),hh=Hi.map(p=>[p[0]/b,p[1]/b-1,p[2]/b]),Qi=X0.map(z=>z.q.slice()),tl=G_.dach(Qi,hh,null,1);tl.forEach((R,i)=>{if(R)for(let j=0;j<NK;j++)obr(Qi[i],j,R)});
 const ng=o.nogi||[0,0,0,0],LR=['L','R'].map((k,w)=>G_.stopa(X0.map(z=>[z[k][0]+O[0]+nx+ng[w*2]*u,z[k][1]+O[1],z[k][2]+O[2]+ng[w*2+1]*u]),()=>1));
 const X=X0.map((z,i)=>({q:Qi[i],h:Hi[i],L:{p:LR[0][i],w:1},R:{p:LR[1][i],w:1},rl:[pas?{w:0,p:z.dL,od:z.dL}:(()=>{const[F,N]=J.trz(-78+fi[i]);return{p:J.rim(-78+fi[i]),g:.9,F,N,w:1,ch:'kier'}})()],rp:[pas?{w:0,p:z.dP,od:z.dP}:(()=>{const[F,N]=J.trz(78+fi[i]);return{p:J.rim(78+fi[i]),g:.9,F,N,w:1,ch:'kier'}})()]}));
 const r=autoS(G_,V,sz,m,X,'jedzie',{f,petla:1,skret:fi,kat:Math.max(...tl.map(R=>R?2*Math.acos(Math.min(1,Math.abs(R[3])))/RD:0))});r.dosuniecie=ds/u;r.tl=tl;return r};
T._.auto={autoG,autoS,obokDrzwi,katD,naDrzwiach,siega,wNoge};
T.zrob=async(ak,sz,m,V,klip)=>{if(V.typ)return T.siodlo(ak,sz,m,V,klip);await T.luz(sz,klip);const p=ak.endsWith('P'),a=p?ak.slice(0,-1):ak,o={pasazer:p};let r;if(a!=='jedzie')o.jazda=await T.jedzie(await T.nagranie(p?'siedzi':'kierowca',sz,klip),sz,m,V,o);if(a==='wsiada')r=await T.wsiada(await klip(873),sz,m,V,o);else if(a==='wysiada')r=await T.wysiada(await klip(874),sz,m,V,o);else if(a==='jedzie')r=await T.jedzie(await T.nagranie(p?'siedzi':'kierowca',sz,klip),sz,m,V,o);else throw new Error(ak);return p?T.odbij(r):r};
if(typeof module!=='undefined')module.exports=T;
})(typeof window!=='undefined'?window:globalThis);
