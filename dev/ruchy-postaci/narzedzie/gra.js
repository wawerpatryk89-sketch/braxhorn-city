// Zapis ruchu taki sam jak w grze (BraxRuchy / BraxCialo): obrót każdej kości względem pozy T w osiach postaci.
// Tutaj układ prawoskrętny (x w lewo postaci, y góra, z przód); przy zapisie do gry zamieniany na układ Unity.
(function(g){
const G=g.Gra={};
const K=G.K=['Hips','Spine','Spine1','Spine2','Neck','Head'];
for(const s of['Left','Right'])for(const x of['Shoulder','Arm','ForeArm','Hand','UpLeg','Leg','Foot','ToeBase'])K.push(s+x);
for(const s of['Left','Right'])for(const f of['Thumb','Index','Middle','Ring','Pinky'])for(const k of[1,2,3])K.push(s+'Hand'+f+k);
const NK=G.NK=52,CIALO=22,LS=12,LP=13,RS=20,RP=21;G.nr={};K.forEach((k,i)=>G.nr[k]=i);
const HL=K.map((k,i)=>k.startsWith('LeftHand')?i:-1).filter(i=>i>=0),HR=K.map((k,i)=>k.startsWith('RightHand')?i:-1).filter(i=>i>=0);
const clamp=(x,a,b)=>x<a?a:x>b?b:x,lerp=(a,b,t)=>a+(b-a)*t;
// --- kwaterniony w tablicach płaskich ---
const mul=(a,b)=>{const ax=a[0],ay=a[1],az=a[2],aw=a[3],bx=b[0],by=b[1],bz=b[2],bw=b[3];return[ax*bw+aw*bx+ay*bz-az*by,ay*bw+aw*by+az*bx-ax*bz,az*bw+aw*bz+ax*by-ay*bx,aw*bw-ax*bx-ay*by-az*bz]};
const inv=a=>[-a[0],-a[1],-a[2],a[3]];const rot=(q,v)=>{const x=q[0],y=q[1],z=q[2],w=q[3],tx=2*(y*v[2]-z*v[1]),ty=2*(z*v[0]-x*v[2]),tz=2*(x*v[1]-y*v[0]);return[v[0]+w*tx+y*tz-z*ty,v[1]+w*ty+z*tx-x*tz,v[2]+w*tz+x*ty-y*tx]};
const sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]],nrm=v=>{const l=Math.hypot(...v)||1;return v.map(x=>x/l)};
const od=(a,b)=>{a=nrm(a);b=nrm(b);const w=1+a[0]*b[0]+a[1]*b[1]+a[2]*b[2];if(w<1e-6)return[0,1,0,0];return nrm([a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0],w])};
Object.assign(G,{mul,inv,rot,od,nrm,sub});
// --- paczki: BXM1 (model) i klipy; dane ściśnięte deflate bez nagłówka ---
G.inflate=async function(u8){if(g.DecompressionStream){try{const s=new Blob([u8]).stream().pipeThrough(new DecompressionStream('deflate-raw'));return new Uint8Array(await new Response(s).arrayBuffer())}catch(e){if(!g.fflate)throw e}}return g.fflate.inflateSync(u8)};
const unzz=z=>(z>>>1)^-(z&1);
G.klipZ=function(b,meta){ // meta:{m,T}
 const m=meta.m,NC=NK*3+9,N=m*NC,v=new Int16Array(N);for(let i=0;i<N;i++)v[i]=unzz(b[i]|b[N+i]<<8);
 const q=new Float32Array(m*NK*4),h=new Float32Array(m*3),L=new Float32Array(m*3),P=new Float32Array(m*3);
 for(let c=0;c<NC;c++){let a=0;const o=c*m;for(let i=0;i<m;i++){a=(a+v[o+i])<<16>>16;if(c<NK*3){const j=c/3|0,k=c%3;q[(i*NK+j)*4+k]=a/(j<CIALO?4095:1023)}else{const r=c-NK*3;(r<3?h:r<6?L:P)[i*3+r%3]=a/4000}}}
 for(let i=0;i<m*NK;i++){const x=q[i*4],y=q[i*4+1],z=q[i*4+2],s=x*x+y*y+z*z;if(s>1){const l=Math.sqrt(s);q[i*4]/=l;q[i*4+1]/=l;q[i*4+2]/=l}q[i*4+3]=Math.sqrt(Math.max(0,1-s))}
 return{q,h,L,P,m,T:meta.T}};
G.modelZ=function(u8){const dv=new DataView(u8.buffer,u8.byteOffset),hl=dv.getUint32(0,true),hd=JSON.parse(new TextDecoder().decode(u8.subarray(4,4+hl)));let p=4+hl;const n=hd.nv;
 const d16=(k)=>{const N=n*k,o=new Int32Array(N);for(let c=0;c<k;c++){let a=0;for(let i=0;i<n;i++){const x=c*n+i;a=(a+unzz(u8[p+x]|u8[p+N+x]<<8))<<16>>16;o[i*k+c]=a}}p+=N*2;return o};
 const a=d16(3),pos=new Float32Array(n*3);for(let i=0;i<n*3;i++)pos[i]=hd.lo[i%3]+(a[i]+32768)/65535*(hd.hi[i%3]-hd.lo[i%3]);const b=d16(3),nor=new Float32Array(n*3);for(let i=0;i<n*3;i++)nor[i]=b[i]/127;const c=d16(2),uv=new Float32Array(n*2);for(let i=0;i<n*2;i++)uv[i]=c[i]/32767;
 const by=(k)=>{const o=new Uint8Array(n*k);for(let c=0;c<k;c++)for(let i=0;i<n;i++)o[i*k+c]=u8[p+c*n+i];p+=n*k;return o};const J=by(4),W=by(4);const I=new Uint32Array(hd.ni);let s=0;for(let i=0;i<hd.ni;i++){s+=unzz(u8[p+i]|u8[p+hd.ni+i]<<8|u8[p+2*hd.ni+i]<<16);I[i]=s}
 return Object.assign(hd,{pos,nor,uv,J,W,I})};
// --- szkielet: rest[i]=[x,y,z,qx,qy,qz,qw] w osiach postaci, stopy na y=0, biodra nad środkiem ---
const kr=n=>{n=n.split('|').pop();const i=n.lastIndexOf(':');n=i>=0?n.slice(i+1):n;return n.replace(/^mixamorig\d*_?/i,'')};G.krotka=kr;
G.Szkielet=class{
 constructor(bones,par,rest,mapa){this.bones=bones;this.par=par;this.rest=rest;const ix={};bones.forEach((b,i)=>{const k=mapa?mapa[i]:kr(b);if(k&&ix[k]===undefined)ix[k]=i});this.ix=ix;this.k=K.map(k=>ix[k]===undefined?-1:ix[k]);
  const brak=K.slice(0,CIALO).filter((k,i)=>this.k[i]<0&&!/Spine[12]|Shoulder|ToeBase|Neck/.test(k));this.brak=brak;
  const P=k=>ix[k]===undefined?null:rest[ix[k]].slice(0,3);this.P=P;this.C=K.map(k=>{const s=k.startsWith('Left')?'Left':k.startsWith('Right')?'Right':'',r=k.slice(s.length);if(!s||/^Hand[TIMRP]/.test(r)||!P(k))return[0,0,0,1];
   const doo={Arm:'ForeArm',ForeArm:'Hand',Hand:'HandMiddle1',UpLeg:'Leg',Leg:'Foot',Foot:'ToeBase',ToeBase:'ToeBase'}[r],o=r==='ToeBase'?'Foot':r;if(!doo||!P(s+doo)||!P(s+o))return[0,0,0,1];
   const d=sub(P(s+doo),P(s+o)),st=doo==='ToeBase';if(st)d[1]=0;return od(st?[0,0,1]:r.endsWith('Leg')?[0,-1,0]:[s==='Left'?1:-1,0,0],d)});
  // dłoń: o ile model ma ją obróconą wokół własnej osi względem dłoni wewnętrzną stroną w dół
  this.dl=['Left','Right'].map((s,i)=>{const a=P(s+'HandMiddle1'),b=P(s+'Hand'),x=P(s+'HandIndex1'),y=P(s+'HandPinky1');if(!a||!b||!x||!y)return 0;const q=od(sub(a,b),[i?-1:1,0,0]),d=rot(q,sub(x,y));return Math.atan2(-d[1],d[2])});
  if(Math.abs(this.dl[0]-this.dl[1])>1.2)this.dl=[0,0];
  this.biodraY=P('Hips')[1];const y=k=>P(k)?P(k)[1]:null;this.stopaY=Math.min(y('LeftFoot'),y('RightFoot'));this.palceY=P('LeftToeBase')&&P('RightToeBase')?Math.min(y('LeftToeBase'),y('RightToeBase')):this.stopaY;
  // stała część mnożenia: świat = X * D * C^-1 * spoczynek
  const D=[this.dl[0],this.dl[1]].map(r=>[-Math.sin(r/2),0,0,Math.cos(r/2)]);this.D=K.map((k,j)=>HL.includes(j)?D[0]:HR.includes(j)?D[1]:[0,0,0,1]);this.B=K.map((k,j)=>this.k[j]<0?null:mul(mul(this.D[j],inv(this.C[j])),rest[this.k[j]].slice(3)));
  this.loc=bones.map((b,i)=>{const p=par[i],r=rest[i];if(p<0)return{p:r.slice(0,3),q:r.slice(3)};const pr=rest[p],iq=inv(pr.slice(3));return{p:rot(iq,sub(r,pr)),q:mul(iq,r.slice(3))}});
  const jk={};this.k.forEach((i,j)=>{if(i>=0)jk[i]=j});this.jk=jk;
 }
 // X: Float32Array 52*4, h: przesunięcie bioder w wysokościach bioder, st: wysokość najniższej stopy (NaN = nie stawiaj na ziemi)
 poza(X,o,h,st){const n=this.bones.length,W=this.W||(this.W=[]),Pz=this.Pz||(this.Pz=[]),lq=this.lq||(this.lq=[]);
  for(let i=0;i<n;i++){const p=this.par[i],j=this.jk[i];let w;if(j!==undefined)w=mul([X[o+j*4],X[o+j*4+1],X[o+j*4+2],X[o+j*4+3]],this.B[j]);else w=p<0?this.loc[i].q:mul(W[p],this.loc[i].q);W[i]=w;lq[i]=p<0?w:mul(inv(W[p]),w);
   if(i===this.k[0])Pz[i]=[h[0]*this.biodraY,(1+h[1])*this.biodraY,h[2]*this.biodraY];else if(p<0)Pz[i]=this.loc[i].p;else{const d=rot(W[p],this.loc[i].p);Pz[i]=[Pz[p][0]+d[0],Pz[p][1]+d[1],Pz[p][2]+d[2]]}}
  let dy=0;if(st===st){let m=Math.min(Pz[this.k[LS]][1],Pz[this.k[RS]][1])-this.stopaY;if(this.k[LP]>=0&&this.k[RP]>=0)m=Math.min(m,Math.min(Pz[this.k[LP]][1],Pz[this.k[RP]][1])-this.palceY);dy=clamp(st*this.biodraY-m,-.4*this.biodraY,.4*this.biodraY)}
  this.dy=dy;return dy}
};
// --- przygotowanie klipu do nazwy w grze: ten sam przepis co BraxWindowsRuchy.Pobierz ---
const kat=(a,ao,b,bo)=>{const d=Math.abs(a[ao]*b[bo]+a[ao+1]*b[bo+1]+a[ao+2]*b[bo+2]+a[ao+3]*b[bo+3]);return 2*Math.acos(Math.min(1,d))*180/Math.PI};
const nl=(o,oi,a,ai,b,bi,u)=>{const s=a[ai]*b[bi]+a[ai+1]*b[bi+1]+a[ai+2]*b[bi+2]+a[ai+3]*b[bi+3]<0?-u:u,t=1-u;const x=a[ai]*t+b[bi]*s,y=a[ai+1]*t+b[bi+1]*s,z=a[ai+2]*t+b[bi+2]*s,w=a[ai+3]*t+b[bi+3]*s,l=1/(Math.hypot(x,y,z,w)||1);o[oi]=x*l;o[oi+1]=y*l;o[oi+2]=z*l;o[oi+3]=w*l};G.nl=nl;
G.probka=function(c,t,o){const x=clamp(t/c.T,0,1)*(c.m-1),i=Math.min(c.m-2,Math.floor(x)),u=x-i;for(let j=0;j<NK;j++)nl(o.q,j*4,c.q,(i*NK+j)*4,c.q,((i+1)*NK+j)*4,u);for(const k of['h','L','P'])for(let a=0;a<3;a++)o[k][a]=lerp(c[k][i*3+a],c[k][(i+1)*3+a],u);return o};
const nowa=()=>({q:new Float32Array(NK*4),h:[0,0,0],L:[0,0,0],P:[0,0,0]});
G.lustro=function(c){const q=new Float32Array(c.q.length),M=K.map(k=>G.nr[k.startsWith('Left')?'Right'+k.slice(4):k.startsWith('Right')?'Left'+k.slice(5):k]);for(let i=0;i<c.m;i++)for(let j=0;j<NK;j++){const a=(i*NK+M[j])*4,b=(i*NK+j)*4;q[b]=c.q[a];q[b+1]=-c.q[a+1];q[b+2]=-c.q[a+2];q[b+3]=c.q[a+3]}const f=x=>{const o=x.slice();for(let i=0;i<o.length;i+=3)o[i]=-o[i];return o};return{...c,q,h:f(c.h),L:f(c.P),P:f(c.L)}};
G.przygotuj=function(c,o){ // o:{petla,stopy,tempo,czas:[momentWlasny,momentGry,dlugoscGry]}
 const petla=o.petla,stopy=o.stopy;let dl=c.T/(o.tempo||1),w=t=>t*(o.tempo||1);if(o.czas&&!petla){const[a,b,L]=o.czas;dl=L;w=t=>t<b?t/b*a:a+(t-b)/Math.max(.01,L-b)*(c.T-a)}
 const F=o.F||(dl>30?15:30);let n=Math.max(2,petla?Math.round(dl*F):Math.floor(dl*F+1e-4)+1);const r={petla:!!petla,v:0,fps:petla?n/Math.max(.05,dl):F,od:0,doo:dl,skok:0};
 let Z=[];for(let i=0;i<=n;i++)Z.push(G.probka(c,w(i===n?dl:Math.min(dl,i/r.fps)),nowa()));let kon=Z.pop();Z.forEach(z=>z.st=Math.min(z.L[1],z.P[1]));
 if(o.glowa!==undefined&&G.wzor){const sz=c._sz||(c._sz=new G.Szkielet(...G.wzor));sz.poza(Z[0].q,0,Z[0].h,NaN);const H=sz.Pz[sz.k[5]],b=sz.Pz[sz.k[0]],a=o.glowa*Math.PI/180-Math.atan2(H[0]-b[0],H[2]-b[2]),R=[0,Math.sin(a/2),0,Math.cos(a/2)];for(const z of[...Z,kon]){for(let j=0;j<NK;j++)z.q.set(mul(R,z.q.subarray(j*4,j*4+4)),j*4);for(const k of['h','L','P'])z[k]=rot(R,z[k])}}
 const Skok=(a,b)=>{let m=0;for(let j=0;j<CIALO;j++)m=Math.max(m,kat(a.q,j*4,b.q,j*4));return m};
 if(petla&&n>45&&Skok(kon,Z[0])>20){const k=Math.max(1,Math.floor(n/160));let na=0,nb=n,naj=Skok(kon,Z[0]);for(let a=0;a<n/3;a+=k)for(let b=Math.max(a+Math.floor(n/2),a+30);b<n;b+=k){const d=Skok(Z[a],Z[b])+12*(1-(b-a)/n);if(d<naj){naj=d;na=a;nb=b}}
  if(nb<n){kon=Z[nb];r.od=na/r.fps;r.doo=nb/r.fps;Z=Z.slice(na,nb);n=nb-na;dl=n/r.fps}}
 const dx=kon.h[0]-Z[0].h[0],dz=kon.h[2]-Z[0].h[2],dm=Math.hypot(dx,dz);
 if(petla&&stopy&&dm>.35){r.v=dm/dl;for(let i=0;i<n;i++)for(const k of['h','L','P']){Z[i][k][0]-=dx*i/n;Z[i][k][2]-=dz*i/n}}
 else if(petla&&!stopy&&dm>.35){for(let i=0;i<n;i++)for(const k of['h','L','P']){Z[i][k][0]-=dx*i/n;Z[i][k][2]-=dz*i/n}}
 else if(petla&&stopy){let zm=1e9;Z.forEach(z=>zm=Math.min(zm,z.L[1],z.P[1]));const v=[];for(let i=0;i<n;i++){const k=(i+1)%n,s=Z[i].L[1]<Z[i].P[1]?'L':'P';if(Z[i][s][1]-zm>.05||Z[k][s][1]-zm>.05)continue;v.push((Z[i][s][2]-Z[k][s][2])*r.fps)}v.sort((a,b)=>a-b);const m=v.length?v[v.length>>1]:0;r.v=m<.15?0:m}
 if(stopy){let m=1e9;Z.forEach(z=>m=Math.min(m,z.st));Z.forEach(z=>{z.st-=m;z.h[1]-=m})}else Z.forEach(z=>z.st=NaN);
 if(petla){r.skok=Skok(kon,Z[0]);const hq=Z[n-1].h,od1=Math.hypot(hq[0]-Z[0].h[0],hq[1]-Z[0].h[1],hq[2]-Z[0].h[2])*(r.v?0:1);if(r.skok>6||od1>.05){const m=clamp(Math.round(lerp(.35,1.5,Math.min(1,Math.max(r.skok/70,od1/.5)))*r.fps),2,Math.max(2,Math.floor(n/4)));for(let i=n-m;i<n;i++){let u=(i-(n-m)+1)/(m+1);u=u*u*(3-2*u);for(let j=0;j<NK;j++)nl(Z[i].q,j*4,Z[i].q,j*4,Z[0].q,j*4,u);for(let a=0;a<3;a++)Z[i].h[a]=lerp(Z[i].h[a],Z[0].h[a],u);if(stopy)Z[i].st=lerp(Z[i].st,Z[0].st,u)}}}
 r.n=n;r.q=new Float32Array(n*NK*4);r.h=new Float32Array(n*3);r.st=new Float32Array(n);Z.forEach((z,i)=>{r.q.set(z.q,i*NK*4);r.h.set(z.h,i*3);r.st[i]=z.st});r.czas=(petla?n:n-1)/r.fps;return r};
G.klatka=function(r,t,o){let f;if(r.petla){t=((t%r.czas)+r.czas)%r.czas}else t=clamp(t,0,r.czas);f=t*r.fps;const a=Math.min(Math.floor(f),r.n-1),b=r.petla?(a+1)%r.n:Math.min(a+1,r.n-1),u=clamp(f-a,0,1);for(let j=0;j<NK;j++)nl(o.q,j*4,r.q,(a*NK+j)*4,r.q,(b*NK+j)*4,u);for(let k=0;k<3;k++)o.h[k]=lerp(r.h[a*3+k],r.h[b*3+k],u);o.st=lerp(r.st[a],r.st[b],u);return o};
// --- stopa przypięta do podłogi: podczas podparcia punkt styku (pięta albo śródstopie) stoi w miejscu ---
// r: przygotowany ruch, sz: szkielet tej postaci. Poprawia nogi (dwie kości + kolano), biodra i prędkość chodu.
// stopa, która stoi, leży na podłodze całą podeszwą
G.plasko=function(r,sz){if(!(r.st[0]===r.st[0])||r.pla||sz.k[LS]<0||r.n<4)return r;r.pla=1;const n=r.n,b=sz.biodraY,cyk=r.petla,ix=k=>cyk?((k%n)+n)%n:clamp(k,0,n-1),kl=[];for(let i=0;i<n;i++){const dy=sz.poza(r.q,i*NK*4,[r.h[i*3],r.h[i*3+1],r.h[i*3+2]],r.st[i]);kl.push([[LS,11],[RS,19]].map(([j,g])=>{const p=sz.Pz[sz.k[j]],N=sub(p,sz.Pz[sz.k[g]]),e=(i*NK+j)*4;return[p[0]/b,(p[1]+dy-sz.stopaY)/b,p[2]/b,-N[1]/Math.hypot(...N),...kSt([r.q[e],r.q[e+1],r.q[e+2],r.q[e+3]])]}))}
 const st=(x,a,c)=>{const u=clamp((c-x)/(c-a),0,1);return u*u*(3-2*u)};
 [0,1].forEach(s=>{const w=new Float32Array(n),W=Math.max(1,Math.round(r.fps*.1));for(let i=0;i<n;i++){const a=kl[ix(i-1)][s],c=kl[ix(i+1)][s],k=kl[i][s],f=r.fps/2,v=Math.hypot(c[0]-a[0],c[1]-a[1],c[2]-a[2]+2*r.v/r.fps)*f,o=Math.hypot(c[4]-a[4],c[5]-a[5])*f;w[i]=st(k[1],.03,.055)*st(v,.18,.4)*st(o,.5,1.1)*st(Math.hypot(k[4],k[5]),.24,.4)*(k[3]>.7?1:0)}
  const m=w.map((_,i)=>{let q=0,z=0;for(let k=-W;k<=W;k++){const g=1-Math.abs(k)/(W+1);q+=w[ix(i+k)]*g;z+=g}return q/z});const[a,t]=s?[RS,RP]:[LS,LP];for(let i=0;i<n;i++){if(m[i]<.01)continue;for(const j of[a,t]){const e=(i*NK+j)*4,q=[r.q[e],r.q[e+1],r.q[e+2],r.q[e+3]],[p,h]=kSt(q);if(Math.hypot(p,h)>.6)continue;r.q.set(mul(q,mul(prz(h*m[i]),wzn(-p*m[i]))),e)}}});return r};
G.dopnij=function(r,sz,idzie=true){
 if(!idzie)r.v=0;if(!(r.st[0]===r.st[0])||sz.k[LS]<0||sz.k[RS]<0||sz.k[10]<0||sz.k[11]<0||r.n<4)return r;const n=r.n,b=sz.biodraY,cyk=r.petla,F=[[10,11,12,13],[18,19,20,21]],dt=1/r.fps,kl=[];
 const P0=j=>sz.rest[sz.k[j]],pal=sz.k[13]>=0&&sz.k[21]>=0;const lok=F.map(f=>{const a=P0(f[2]).slice(),t=pal?P0(f[3]):[a[0],0,a[2]+.09];if(sz.skos&&pal)a[1]=sz.anY[f[2]];const d=Math.hypot(t[0]-a[0],t[2]-a[2]);const cs=inv(sz.C[f[2]]),ct=pal?inv(sz.C[f[3]]):cs,k=nrm([t[0]-a[0],0,t[2]-a[2]]);return{piet:rot(cs,[-.42*d*k[0],-a[1],-.42*d*k[2]]),pod:[0,-t[1],0],czu:rot(ct,[.34*d*k[0],-t[1],.34*d*k[2]]),dt:rot(cs,sub(t,a))}});
 for(let i=0;i<n;i++){const dy=sz.poza(r.q,i*NK*4,[r.h[i*3],r.h[i*3+1],r.h[i*3+2]],r.st[i]);const g=j=>{const p=sz.Pz[sz.k[j]];return[p[0],p[1]+dy,p[2]]},X=j=>{const a=(i*NK+j)*4;return[r.q[a],r.q[a+1],r.q[a+2],r.q[a+3]]};
  kl.push({dy,n:F.map((f,s)=>{const H=g(f[0]),Kn=g(f[1]),A=g(f[2]),ax=X(f[2]),T=pal?g(f[3]):(d=>[A[0]+d[0],A[1]+d[1],A[2]+d[2]])(rot(ax,lok[s].dt)),h=rot(ax,lok[s].piet),xt=pal?X(f[3]):ax,t=rot(xt,lok[s].pod),c=rot(xt,lok[s].czu);return{H,K:Kn,A,pi:[A[0]+h[0],A[1]+h[1],A[2]+h[2]],po:[T[0]+t[0],T[1]+t[1],T[2]+t[2]],cz:[T[0]+c[0],T[1]+c[1],T[2]+c[2]]}})})}
 const nast=i=>cyk?(i+1)%n:Math.min(n-1,i+1);let V=r.v*b;const wag=y=>{const x=clamp((.024-y)/.02,0,1);return x*x*(3-2*x)},nis=q=>Math.min(q.pi[1],q.po[1],q.cz[1]);
 // prędkość punktu styku względem podłogi, która cofa się z prędkością chodu
 const vel=(i,s)=>{const a=kl[i].n[s],c=kl[nast(i)].n[s];const y=k=>Math.max(a[k][1],c[k][1]),m=Math.min(y('pi'),y('po'),y('cz'));const wp=wag(y('pi')-m)+1e-5,wo=wag(y('po')-m)+1e-5,wc=wag(y('cz')-m)+1e-5,q=wp+wo+wc;const f=k=>((c.pi[k]-a.pi[k])*wp+(c.po[k]-a.po[k])*wo+(c.cz[k]-a.cz[k])*wc)/q/dt;return[f(0),f(2)+V]};
 const sr=(x,w)=>{const o=new Float32Array(n);for(let i=0;i<n;i++){let s=0,q=0;for(let k=-w;k<=w;k++){const j=cyk?((i+k)%n+n)%n:clamp(i+k,0,n-1),g=1-Math.abs(k)/(w+1);s+=x[j]*g;q+=g}o[i]=s/q}return o};
 // każdy krok staje na podłodze: usuń opadanie i unoszenie całego ciała między krokami
 if(idzie&&cyk&&r.v>.4){let g=Float32Array.from(kl,k=>Math.min(nis(k.n[0]),nis(k.n[1])));if(r.v<2.6)g=sr(g,1);else{const w=Math.max(2,Math.floor(n/4)-1);const m=g.map((_,i)=>{let q=9;for(let k=-w;k<=w;k++)q=Math.min(q,g[((i+k)%n+n)%n]);return q});g=sr(m,w)}kl.forEach((k,i)=>{k.dy-=g[i];for(const q of k.n)for(const p of['H','K','A','pi','po','cz'])q[p][1]-=g[i]})}
 const podp=()=>[0,1].map(s=>{const c=[];const bg=r.v>=2.6,yT=bg?.03:.026,vT=bg?1.1*V:.22+.5*V;for(let i=0;i<n;i++){const a=kl[i].n[s],v=vel(i,s);c.push(nis(a)<yT&&Math.hypot(v[0],v[1])<vT?1:0)}
  const biegi=w=>{const o=[];let st=-1;const N=cyk?n*2:n;if(c.every(x=>x===w))return[[0,n]];for(let i=0;i<=N;i++){const x=i<N?c[i%n]:-1;if(x===w&&st<0)st=i;if(x!==w&&st>=0){if(st<n&&(!cyk||st>0||c[n-1]!==w))o.push([st,i-st]);st=-1}}return o};
  for(const[a,l]of biegi(0))if(l<=2)for(let i=a;i<a+l;i++)c[i%n]=1;for(const[a,l]of biegi(1))if(l<=(V>1.4?1:2))for(let i=a;i<a+l;i++)c[i%n]=0;return biegi(1)});
 let pd=podp();if(cyk&&r.v>0){for(let p=0;p<2;p++){let s=0,w=0;[0,1].forEach(q=>pd[q].forEach(([a,l])=>{const m=Math.max(1,Math.floor(l*.2));for(let i=a+m;i<a+l-m;i++){s+=vel(i%n,q)[1];w++}}));if(w>2){V-=s/w;if(V<.05)V=.05}pd=podp()}r.v=V/b}
 const of=[0,1].map(()=>Array.from({length:n},()=>null));
 [0,1].forEach(s=>{const B=pd[s];if(!B.length)return;const kon=[];for(const[a,l]of B){const o=[[0,0]];for(let i=0;i<l-1;i++){const v=vel((a+i)%n,s),p=o[i];o.push([p[0]-v[0]*dt,p[1]-v[1]*dt])}
   if(l>=n&&cyk){const v=vel(n-1,s),e=[o[n-1][0]-v[0]*dt,o[n-1][1]-v[1]*dt];o.forEach((x,i)=>{x[0]-=e[0]*i/n;x[1]-=e[1]*i/n})}
   const m=o.reduce((q,x)=>[q[0]+x[0]/l,q[1]+x[1]/l],[0,0]);o.forEach((x,i)=>{const j=(a+i)%n,y=nis(kl[j].n[s]);of[s][j]=[clamp(x[0]-m[0],-.13,.13),-y,clamp(x[1]-m[1],-.16,.16),1]});kon.push([a,l])}
  // w powietrzu: gładko od końca jednego podparcia do początku następnego
  if(kon[0][1]<n)for(let q=0;q<kon.length+(cyk?0:1);q++){let A,Z,od_,ile;if(cyk){const[a,l]=kon[q],[c]=kon[(q+1)%kon.length];od_=a+l;ile=((c-od_)%n+n)%n;if(kon.length===1)ile=n-l;A=of[s][(od_-1+n)%n];Z=of[s][(od_+ile)%n]}else{const l0=q?kon[q-1][0]+kon[q-1][1]:0,l1=q<kon.length?kon[q][0]:n;od_=l0;ile=l1-l0;A=q?of[s][l0-1]:of[s][l1];Z=q<kon.length?of[s][l1]:of[s][l0-1]}
   for(let i=0;i<ile;i++){const j=(od_+i)%n;const uu=(i+1)/(ile+1),u=uu*uu*(3-2*uu);const y=nis(kl[j].n[s]);const o=[0,1,2].map(k=>A[k]+(Z[k]-A[k])*u);const mn=ile>1&&(q||cyk)?Math.min(.017,.004*ile)*Math.sqrt(Math.sin(Math.PI*uu)):0;if(y+o[1]<mn)o[1]=mn-y;of[s][j]=[...o,0]}}});
 // biodra: gdy noga nie sięga, obniż je łagodnie
 const L=F.map(f=>[Math.hypot(...sub(P0(f[1]),P0(f[0]))),Math.hypot(...sub(P0(f[2]),P0(f[1])))]);let ob=new Float32Array(n);for(let i=0;i<n;i++)for(let s=0;s<2;s++){const o=of[s][i];if(!o)continue;const N=kl[i].n[s],T=[N.A[0]+o[0],N.A[1]+o[1],N.A[2]+o[2]],mx=(L[s][0]+L[s][1])*.9985,dx=T[0]-N.H[0],dz=T[2]-N.H[2],dy=N.H[1]-T[1],pion=Math.sqrt(Math.max(0,mx*mx-dx*dx-dz*dz));if(dy>pion)ob[i]=Math.max(ob[i],Math.min(.05,dy-pion))}
 const mxw=(x,w)=>x.map((_,i)=>{let m=0;for(let k=-w;k<=w;k++)m=Math.max(m,x[cyk?((i+k)%n+n)%n:clamp(i+k,0,n-1)]);return m});if(ob.some(x=>x>0))ob=sr(mxw(ob,2),2);
 for(let i=0;i<n;i++){const k=kl[i];let st=1e9;for(let s=0;s<2;s++){const f=F[s],N=k.n[s],o=of[s][i]||[0,0,0],H=[N.H[0],N.H[1]-ob[i],N.H[2]],K0=[N.K[0],N.K[1]-ob[i],N.K[2]];const T=[N.A[0]+o[0],N.A[1]+o[1],N.A[2]+o[2]];const[l1,l2]=L[s];let d=sub(T,H),D=Math.hypot(...d);const dn=nrm(d),mx=l1+l2;D=clamp(D,Math.abs(l1-l2)*1.02,mx*.9995);
   const A0=[N.A[0],N.A[1]-ob[i],N.A[2]],od0=sub(K0,H),kd=nrm(sub(A0,H)),t0=od0[0]*kd[0]+od0[1]*kd[1]+od0[2]*kd[2];let h=[od0[0]-kd[0]*t0,od0[1]-kd[1]*t0,od0[2]-kd[2]*t0];if(Math.hypot(...h)<.004){const fx=rot([r.q[(i*NK+f[0])*4],r.q[(i*NK+f[0])*4+1],r.q[(i*NK+f[0])*4+2],r.q[(i*NK+f[0])*4+3]],[0,0,1]);h=[h[0]+fx[0]*.01,h[1]+fx[1]*.01,h[2]+fx[2]*.01]}const hd=h[0]*dn[0]+h[1]*dn[1]+h[2]*dn[2];h=nrm([h[0]-dn[0]*hd,h[1]-dn[1]*hd,h[2]-dn[2]*hd]);
   const c=clamp((l1*l1+D*D-l2*l2)/(2*l1*D),-1,1),sn=Math.sqrt(1-c*c);const Kn=[0,1,2].map(a=>H[a]+dn[a]*l1*c+h[a]*l1*sn),An=[0,1,2].map(a=>H[a]+dn[a]*D);
   const ob1=od(sub(K0,H),sub(Kn,H)),ob2=od(sub(A0,K0),sub(An,Kn));for(const[j,q]of[[f[0],ob1],[f[1],ob2]]){const a=(i*NK+j)*4,x=mul(q,[r.q[a],r.q[a+1],r.q[a+2],r.q[a+3]]);r.q.set(x,a)}
   let y=An[1]-sz.stopaY;if(pal){const t=N.po[1]-N.A[1]+An[1];const ty=(sz.Pz,0);const a=(i*NK+f[2])*4,dT=rot([r.q[a],r.q[a+1],r.q[a+2],r.q[a+3]],lok[s].dt);y=Math.min(y,An[1]+dT[1]-sz.palceY)}st=Math.min(st,y)}
  r.h[i*3+1]+=(k.dy-ob[i])/b;r.st[i]=st/b}
 r.dop=1;return r};
// --- stopa stoi płasko: wiele plików ma stopę zapisaną pod stałym kątem (palce w górę albo w dół), przez co but się wygina ---
const wzn=t=>[-Math.sin(t/2),0,0,Math.cos(t/2)],prz=t=>[0,0,Math.sin(t/2),Math.cos(t/2)]; // uniesienie palców; przechył (o -t w mierze kSt)
const kSt=q=>{const f=rot(q,[0,0,1]),n=rot(q,[0,1,0]),l=Math.hypot(f[0],f[2])||1e-6;return[Math.atan2(f[1],l),Math.asin(clamp((n[0]*f[2]-n[2]*f[0])/l,-1,1))]};G.katStopy=kSt; // [uniesienie, przechył]
const mediana=a=>{const b=a.slice().sort((x,y)=>x-y);return b[b.length>>1]};
G.skosStopy=function(c){if(c.skos)return c.skos;const sz=G._wz||(G._wz=new G.Szkielet(...G.wzor)),b=sz.biodraY,kr=Math.max(1,Math.floor(c.m/260)),R=[[],[]];for(let i=0;i<c.m;i+=kr){sz.poza(c.q,i*NK*4,[c.h[i*3],c.h[i*3+1],c.h[i*3+2]],NaN);[[11,12,13],[19,20,21]].forEach(([k,a,t],s)=>{const A=sz.Pz[sz.k[a]],N=sub(A,sz.Pz[sz.k[k]]),x=j=>{const e=(i*NK+j)*4;return[c.q[e],c.q[e+1],c.q[e+2],c.q[e+3]]},F=kSt(x(a)),T=kSt(x(t));R[s].push([A[1]/b,-N[1]/Math.hypot(...N),F[0],F[1],T[0],T[1],A[0]/b,A[2]/b])})}
 const mn=Math.min(...R[0].map(x=>x[0]),...R[1].map(x=>x[0]));
 return c.skos=R.map(w=>{const m=Math.min(...w.map(x=>x[0]));if(m>mn+.09)return null;const fps=(c.m-1)/c.T/kr,wol=w.filter((x,i)=>{const p=w[Math.max(0,i-1)],n=w[Math.min(w.length-1,i+1)];return x[0]<mn+.05&&x[1]>.75&&Math.hypot(n[0]-p[0],n[6]-p[6],n[7]-p[7])*fps/2<.15});let z=wol.length>=5?wol:w.filter(x=>x[0]<m+.02&&x[1]>.8);if(z.length<3)z=w.filter(x=>x[0]<m+.035&&x[1]>.75);if(z.length<3)return null;const o=[2,3,4,5].map(k=>mediana(z.map(x=>x[k]))),roz=mediana(z.map(x=>Math.abs(x[2]-o[0])));if(Math.abs(o[0])>.75||Math.abs(o[1])>.45||roz>.1)return null;return o})};
// podeszwa w modelu: część postaci ma w pozie spoczynkowej palce w dół; m: siatka. Ustawia stopę modelu na płasko.
G.podeszwa=function(m,sz){if(sz.pod)return sz;sz.pod=1;const nb=sz.bones.length,doK=new Int8Array(nb).fill(-1);for(let i=0;i<nb;i++){let j=i;while(j>=0&&sz.jk[j]===undefined)j=sz.par[j];doK[i]=j<0?-1:sz.jk[j]}const nv=m.pos.length/3,V=[[],[]];
 for(let i=0;i<nv;i++){if(m.pos[i*3+1]>.25*sz.biodraY)continue;let w=-1,k=0;for(let a=0;a<4;a++)if(m.W[i*4+a]>w){w=m.W[i*4+a];k=m.J[i*4+a]}const d=doK[k],s=d===LS||d===LP?0:d===RS||d===RP?1:-1;if(s>=0)V[s].push(rot(inv(sz.C[s?RS:LS]),[m.pos[i*3],m.pos[i*3+1],m.pos[i*3+2]]))}
 const pi=V.map(v=>{if(v.length<20)return 0;const z=v.map(x=>x[2]).sort((a,b)=>a-b),z0=z[z.length*.02|0],L=z[z.length*.98|0]-z0,lo=(a,b)=>{let q=null;for(const x of v)if(x[2]>=z0+a*L&&x[2]<z0+b*L&&(!q||x[1]<q[1]))q=x;return q},h=lo(-.1,.3),f=lo(.5,.8);return h&&f?Math.atan2(f[1]-h[1],f[2]-h[2]):0});
 sz.skos=0;const p=(pi[0]+pi[1])/2;if(Math.abs(p)<.045||Math.abs(p)>.5||Math.abs(pi[0]-pi[1])>.12||sz.k[LP]<0||sz.k[RP]<0)return sz;sz.skos=p;const q=wzn(-p);let naj=1e9;
 [[LS,LP],[RS,RP]].forEach(([a,t])=>{sz.D[a]=q;sz.B[a]=mul(mul(q,inv(sz.C[a])),sz.rest[sz.k[a]].slice(3));const A=sz.rest[sz.k[a]],T=sz.rest[sz.k[t]],d=rot(q,rot(inv(sz.C[a]),sub(T,A)));sz.anY=sz.anY||{};sz.anY[a]=T[1]-d[1];naj=Math.min(naj,T[1]-d[1])});sz.stopaY=naj;return sz};
G.prostuj=function(c){if(c.pro||!G.wzor)return c;c.pro=1;const S=G.skosStopy(c).slice();if(!S[0]!==!S[1]){const o=S[0]||S[1],n=[o[0],-o[1],o[2],-o[3]];if(Math.abs(o[0])>.1){if(S[0])S[1]=n;else S[0]=n}}[[12,13],[20,21]].forEach(([a,t],s)=>{const o=S[s];if(!o)return;const f=mul(prz(o[1]),wzn(-o[0])),g=mul(prz(clamp(o[3],-.45,.45)),wzn(-clamp(o[2],-.5,.5)));for(let i=0;i<c.m;i++)for(const[j,k]of[[a,f],[t,g]]){const e=(i*NK+j)*4;c.q.set(mul([c.q[e],c.q[e+1],c.q[e+2],c.q[e+3]],k),e)}});return c};
// --- ręka nie wchodzi w ciało: kształt tułowia i ud liczony z siatki tej postaci, ramię odsuwane o tyle, ile trzeba (do 35°) ---
G.cialo=function(m,sz){ // m: siatka (pos,J,W), sz: szkielet
 if(sz.cia!==undefined)return sz.cia;sz.cia=null;const nb=sz.bones.length,doK=new Int8Array(nb).fill(-1);for(let i=0;i<nb;i++){let j=i;while(j>=0&&sz.jk[j]===undefined)j=sz.par[j];doK[i]=j<0?-1:sz.jk[j]}
 if([0,3,7,8,9,10,11,15,16,17,18,19].some(j=>sz.k[j]<0))return null;
 const nv=m.pos.length/3,dom=new Int8Array(nv);for(let i=0;i<nv;i++){let w=-1,k=0;for(let a=0;a<4;a++)if(m.W[i*4+a]>w){w=m.W[i*4+a];k=m.J[i*4+a]}dom[i]=doK[k]}
 const P=j=>sz.rest[sz.k[j]].slice(0,3),b=sz.biodraY,NA=24,tul=[];const T=[0,1,2,3].filter(j=>sz.k[j]>=0),szy=sz.k[4]>=0?P(4)[1]:P(3)[1]+.2*b;
 const prof=(pk,os,lo,hi,NH)=>{const R=new Float32Array(NH*NA),B=Array.from({length:NH*NA},()=>[]);for(const p of pk){const u=(p[1]-lo)/(hi-lo)*NH;if(u<0||u>=NH)continue;const a=(Math.atan2(p[0]-os[0],p[2]-os[1])/(2*Math.PI)+1)%1*NA;B[(u|0)*NA+(Math.floor(a)%NA)].push(Math.hypot(p[0]-os[0],p[2]-os[1]))}
  for(let i=0;i<NH*NA;i++){const x=B[i].sort((a,c)=>a-c);R[i]=x.length?x[Math.floor((x.length-1)*.85)]:0}
  for(let h=0;h<NH;h++)for(let p=0;p<8;p++){const q=R.slice(h*NA,h*NA+NA);let z=0;for(let a=0;a<NA;a++)if(!q[a]){const l=q[(a+NA-1)%NA],r=q[(a+1)%NA];if(l||r){R[h*NA+a]=l&&r?(l+r)/2:l||r;z=1}}if(!z)break}
  const Q=R.slice();for(let h=0;h<NH;h++)for(let a=0;a<NA;a++)Q[h*NA+a]=.5*R[h*NA+a]+.25*(R[h*NA+(a+1)%NA]+R[h*NA+(a+NA-1)%NA]);return{R:Q,lo,hi,NH,os}};
 const tv=[];for(let i=0;i<nv;i++)if(dom[i]>=0&&(dom[i]<=3||dom[i]===10||dom[i]===18))tv.push([m.pos[i*3],m.pos[i*3+1],m.pos[i*3+2],dom[i]]);
 T.forEach((j,x)=>{const p=P(j),lo=x?0:-.22*b,hi=(x+1<T.length?P(T[x+1])[1]:szy)-p[1];const pk=[];for(const v of tv)if(v[3]<=3)pk.push([v[0]-p[0],v[1]-p[1],v[2]-p[2]]);const w=pk.filter(v=>v[1]>=lo&&v[1]<hi);if(w.length<12)return;w.sort((a,c)=>a[2]-c[2]);const os=[0,(w[w.length*.04|0][2]+w[w.length*.96|0][2])/2];tul.push({j,...prof(pk,os,lo,hi,x?3:4)})});
 for(const j of[10,18]){const p=P(j),ic=inv(sz.C[j]),d=Math.hypot(...sub(P(j+1),p)),pk=[];for(const v of tv)if(v[3]===j)pk.push(rot(ic,[v[0]-p[0],v[1]-p[1],v[2]-p[2]]));if(pk.length>20)tul.push({j,...prof(pk,[0,0],-d*1.02,-.12*d,5)})}
 const rece=[[7,8,9],[15,16,17]].map(([ar,fo,ha],s)=>{const g=s?-1:1,p=P(fo),d=Math.hypot(...sub(P(ha),p)),ic=inv(sz.C[fo]),B=[[],[],[],[]];const ih=inv(sz.C[ha]),ph=P(ha),gr=[];let dlg=0;for(let i=0;i<nv;i++){if(dom[i]===fo){const q=rot(ic,[m.pos[i*3]-p[0],m.pos[i*3+1]-p[1],m.pos[i*3+2]-p[2]]),u=q[0]*g/d;if(u>=0&&u<1.05)B[Math.min(3,u*4|0)].push(Math.hypot(q[1],q[2]))}else if(dom[i]===ha){const q=rot(ih,[m.pos[i*3]-ph[0],m.pos[i*3+1]-ph[1],m.pos[i*3+2]-ph[2]]);const dl=sz.dl[s],y=q[1]*Math.cos(dl)-q[2]*Math.sin(dl);gr.push(Math.abs(y));dlg=Math.max(dlg,q[0]*g)}}
  const r=B.map(x=>{x.sort((a,c)=>a-c);return x.length?x[x.length*.6|0]:0});for(let i=0;i<4;i++)if(!r[i])r[i]=r.find(x=>x)||.03*b;gr.sort((a,c)=>a-c);const gd=gr.length?gr[gr.length*.6|0]:.012*b;const sr=sz.k[G.nr[(s?'Right':'Left')+'HandMiddle1']]>=0?Math.hypot(...sub(P(G.nr[(s?'Right':'Left')+'HandMiddle1']),ph)):dlg*.5;
  return{ar,fo,ha,g,la:0,lf:d,pkt:[[0,.02,r[0]],[0,.2,r[0]],[0,.4,r[1]],[0,.6,r[2]],[0,.8,r[3]],[0,1,r[3]*.9],[1,.5*sr,gd],[1,sr,gd],[1,sr*1.45,gd*.8]],pal:(s?HR:HL).filter(j=>sz.k[j]>=0&&/[23]$/.test(K[j])).map(j=>[sz.k[j],/3$/.test(K[j])?Math.min(.024*b,.8*Math.hypot(...sub(P(j),P(j-1)))):0,j]),rp:.006*b}});
 return sz.cia={tul,rece,nt:tul.filter(t=>t.j<=3).length}};
const gleb=(t,l,ra)=>{const u=(l[1]-t.lo)/(t.hi-t.lo);if(u<0||u>=1)return-1;const x=l[0]-t.os[0],z=l[2]-t.os[1],d=Math.hypot(x,z),NA=24;const h=clamp(u*t.NH-.5,0,t.NH-1),h0=Math.floor(h),h1=Math.min(t.NH-1,h0+1),fh=h-h0,a=((Math.atan2(x,z)/(2*Math.PI)+1)%1*NA-.5+NA)%NA,a0=Math.floor(a)%NA,a1=(a0+1)%NA,fa=a-Math.floor(a);const R=(t.R[h0*NA+a0]*(1-fa)+t.R[h0*NA+a1]*fa)*(1-fh)+(t.R[h1*NA+a0]*(1-fa)+t.R[h1*NA+a1]*fa)*fh;return R?R+ra-d:-1};
// dłoń modelu obrócona względem ruchu: połowę skrętu bierze przedramię, żeby skóra na nadgarstku się nie skręcała
G.skret=function(r,sz){if(r.skr||!sz.dl)return r;r.skr=1;[8,16].forEach((j,s)=>{const d=sz.dl[s];if(Math.abs(d)<.12||sz.k[j]<0)return;const Q=[-Math.sin(d/4),0,0,Math.cos(d/4)];for(let i=0;i<r.n;i++){const a=(i*NK+j)*4;r.q.set(mul([r.q[a],r.q[a+1],r.q[a+2],r.q[a+3]],Q),a)}});return r};
G.odsun=function(r,sz,m){const c=G.cialo(m,sz);if(!c||r.ods)return r;r.ods=1;const n=r.n,b=sz.biodraY,X=(i,j)=>{const a=(i*NK+j)*4;return[r.q[a],r.q[a+1],r.q[a+2],r.q[a+3]]},cyk=r.petla;
 const dod=(a,v,k)=>[a[0]+v[0]*k,a[1]+v[1]*k,a[2]+v[2]*k],il=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2],dlu=v=>Math.hypot(v[0],v[1],v[2]);
 // łokieć i nadgarstek po przesunięciu: długości kości zostają, łokieć trzyma swoją stronę
 const ik=(S,E,W,l1,l2)=>{let d=sub(W,S),D=dlu(d)||1e-6;const u=d.map(x=>x/D);D=clamp(D,Math.abs(l1-l2)*1.05+.02*b,(l1+l2)*.997);const co=clamp((l1*l1+D*D-l2*l2)/(2*l1*D),-1,1),sn=Math.sqrt(1-co*co);let h=sub(E,S);h=dod(h,u,-il(h,u));h=nrm(h);return[dod(dod(S,u,l1*co),h,l1*sn),dod(S,u,D)]};
 let mx=0;const PO=[[],[]],LIM=1.35,Q0=r.q.slice();
 // z której strony ciała ręka była u nagranego człowieka: tam ją odsuwamy, nigdy na drugą stronę
 const w0=G._wz||(G._wz=new G.Szkielet(...G.wzor)),bw=w0.biodraY,NT=c.tul.length,KIE=new Float32Array(n*2*2*NT*3),sr=[G.nr.LeftHandMiddle1,G.nr.RightHandMiddle1];
 for(let i=0;i<n;i++){w0.poza(r.q,i*NK*4,[0,0,0],NaN);c.tul.forEach((t,ti)=>{const tp=w0.Pz[w0.k[t.j]],x=X(i,t.j),iq=inv(x);c.rece.forEach((e,s)=>{const L=[e.fo,sr[s]].map(j=>rot(iq,sub(w0.Pz[w0.k[j]],tp))),pr=L[1][2]>-.07*bw;L.forEach((l,k)=>{let X0=l[0],Z0=l[2];if(ti<c.nt){Z0+=.045*bw;if(!k&&pr)Z0=Math.max(Z0,.3*Math.abs(X0))}else X0+=(t.j===10?1:-1)*.07*bw;const q=Math.hypot(X0,Z0);if(q<.02*bw)return;KIE.set(rot(x,[X0/q,0,Z0/q]),(((i*2+s)*2+k)*NT+ti)*3)})})})}
 const kier=(i,s,w,u,ti,N)=>{const f=w?1:clamp(u,0,1),A=((i*2+s)*2*NT+ti)*3,C=(((i*2+s)*2+1)*NT+ti)*3,v=[0,1,2].map(k=>KIE[A+k]*(1-f)+KIE[C+k]*f+.3*N[k]);return dlu(v)>.2?nrm(v):N};
 // poprawka nie może szarpnąć: gdzie zmienia się za szybko, rozkładamy ją na sąsiednie klatki
 const lag=(W,prog)=>{const ix=k=>cyk?((k%n)+n)%n:clamp(k,0,n-1);for(const j of c.rece.flatMap(e=>[e.ar,e.fo])){const d=[];let p=null;for(let i=0;i<n;i++){const a=(i*NK+j)*4,q=mul([r.q[a],r.q[a+1],r.q[a+2],r.q[a+3]],inv([Q0[a],Q0[a+1],Q0[a+2],Q0[a+3]]));if(p&&q[0]*p[0]+q[1]*p[1]+q[2]*p[2]+q[3]*p[3]<0)for(let k=0;k<4;k++)q[k]*=-1;d.push(p=q)}
   const zn=new Uint8Array(n);let jest=0;for(let i=0;i<n;i++){const A=d[i],C=d[ix(i+1)],x=2*Math.acos(Math.min(1,Math.abs(A[0]*C[0]+A[1]*C[1]+A[2]*C[2]+A[3]*C[3])))*r.fps;if(x>prog&&(cyk||i<n-1)){jest=1;for(let k=-W;k<=W+1;k++)zn[ix(i+k)]=1}}if(!jest)continue;
   for(let i=0;i<n;i++){if(!zn[i])continue;const o=[0,0,0,0];for(let k=-W;k<=W;k++){const q=d[ix(i+k)],g=(1-Math.abs(k)/(W+1))*(q[0]*d[i][0]+q[1]*d[i][1]+q[2]*d[i][2]+q[3]*d[i][3]<0?-1:1);for(let m=0;m<4;m++)o[m]+=q[m]*g}const l=Math.hypot(...o)||1,a=(i*NK+j)*4;r.q.set(mul(o.map(x=>x/l),[Q0[a],Q0[a+1],Q0[a+2],Q0[a+3]]),a)}}};
 for(let prz=0;prz<12;prz++){if(prz===5||prz===8)lag(Math.max(2,Math.round(r.fps*.13)),6);if(prz===10)lag(Math.max(1,Math.round(r.fps*.07)),9);let coś=0;const V=[0,1].map(()=>new Float32Array(n*6)),Poz=[];
  for(let i=0;i<n;i++){sz.poza(r.q,i*NK*4,[r.h[i*3],r.h[i*3+1],r.h[i*3+2]],NaN);const Tl=c.tul.map(t=>({t,p:sz.Pz[sz.k[t.j]],iq:inv(X(i,t.j))}));
   Poz.push(c.rece.map((e,s)=>{const S=sz.Pz[sz.k[e.ar]].slice(),E0=sz.Pz[sz.k[e.fo]].slice(),W0=sz.Pz[sz.k[e.ha]].slice(),hx=rot(X(i,e.ha),[e.g,0,0]),l1=dlu(sub(E0,S)),l2=dlu(sub(W0,E0));let E=E0,W=W0;
    const pk=e.pkt.map(([w,u,ra])=>w?[1,[hx[0]*u,hx[1]*u,hx[2]*u],ra*.8]:[0,u,ra*.8]);for(const[k,t,j]of e.pal){const p=sub(sz.Pz[k],W0);pk.push([1,t?dod(p,rot(X(i,j),[e.g,0,0]),t):p,e.rp])}
    for(let it=0;it<26;it++){let na=.0025*b,kt=null;for(const[w,u,ra]of pk){const p=w?dod(W,u,1):dod(E,sub(W,E),u);for(let ti=0;ti<NT;ti++){const{t,p:tp,iq}=Tl[ti],l=rot(iq,sub(p,tp)),g=gleb(t,l,ra);if(g>na){na=g;const x=l[0]-t.os[0],z=l[2]-t.os[1],q=Math.hypot(x,z)||1,R0=rot([-iq[0],-iq[1],-iq[2],iq[3]],[x/q,0,z/q]),N=kier(i,s,w,u,ti,R0);kt=[N,w?1:u,clamp(1/Math.max(.35,il(N,R0)),1,2.5)]}}}
     if(!kt)break;if(!prz&&!it)mx=Math.max(mx,na/b);const k=Math.min((na+.001*b)*kt[2],.05*b),[N,u]=kt,q=u*u+(1-u)*(1-u);[E,W]=ik(S,dod(E,N,u<1?k*(1-u)/q:k*.35),dod(W,N,u<1?Math.max(k*u/q,it>5?.6*k:0):k),l1,l2)}
    if(E!==E0){V[s].set([...sub(E,E0),...sub(W,W0)],i*6);coś=1}return[S,E0,W0,l1,l2]}))}
  if(!coś)break;const ix=k=>cyk?((k%n)+n)%n:clamp(k,0,n-1);
  c.rece.forEach((e,s)=>{const v=V[s],W=Math.max(2,Math.round(r.fps*(prz<2?.22:prz<4?.1:prz<9?.05:.02)));if(!v.some(x=>x))return;const wy=new Float32Array(n*6);
   // najpierw obwiednia, potem wygładzenie: poprawka narasta i schodzi miękko
   for(const f of[0,3]){const len=i=>Math.hypot(v[i*6+f],v[i*6+f+1],v[i*6+f+2]),ob=new Float32Array(n),wo=Math.max(1,W>>1);for(let i=0;i<n;i++){let q=0;for(let k=-wo;k<=wo;k++)q=Math.max(q,len(ix(i+k)));ob[i]=q}
    for(let i=0;i<n;i++){let x=0,y=0,z=0,w=0,l=0,lw=0;for(let k=-W;k<=W;k++){const j=ix(i+k),g=1-Math.abs(k)/(W+1);if(len(j)>0){x+=v[j*6+f]*g;y+=v[j*6+f+1]*g;z+=v[j*6+f+2]*g;w=1}l+=ob[j]*g;lw+=g}if(!w)continue;l/=lw;const q=Math.hypot(x,y,z)||1;wy.set([x/q*l,y/q*l,z/q*l],i*6+f)}}
   for(let i=0;i<n;i++){const o=wy.subarray(i*6,i*6+6);if(!o.some(x=>x))continue;const[S,E0,W0,l1,l2]=Poz[i][s];const o0=PO[s][i]||(PO[s][i]=nrm(sub(E0,S)));let k=1;const kat=E=>Math.acos(clamp(il(o0,nrm(sub(E,S))),-1,1));let[E,Wn]=ik(S,dod(E0,o,1),[W0[0]+o[3],W0[1]+o[4],W0[2]+o[5]],l1,l2);const k0=kat(E0);while(kat(E)>Math.max(LIM,k0+1e-3)&&k>.05){k*=.7;[E,Wn]=ik(S,dod(E0,o,k),[W0[0]+o[3]*k,W0[1]+o[4]*k,W0[2]+o[5]*k],l1,l2)}if(k<=.05)continue;
    for(const[j,a0,a1]of[[e.ar,sub(E0,S),sub(E,S)],[e.fo,sub(W0,E0),sub(Wn,E)]])r.q.set(mul(od(a0,a1),X(i,j)),(i*NK+j)*4)}})}
 lag(Math.max(1,Math.round(r.fps*.07)),10);r.wej=mx;return r};
// cały przepis: klip -> gotowy ruch dla tej postaci; s: nazwa ruchu w grze (walki nie ruszamy)
G.gotowy=(c,o,sz,s)=>{const r=G.przygotuj(c,o);if(sz.m)G.podeszwa(sz.m,sz);if(s&&s.d==='Walka'&&!/^Garda2?$/.test(s.n))return r;if(o.stopy){G.plasko(r,sz);G.dopnij(r,sz,o.idzie===undefined?r.petla&&r.v>.5:o.idzie)}if(sz.m)G.odsun(r,sz,sz.m);return G.skret(r,sz)};
// pomiar: ile ręki zostało w ciele (część wysokości bioder) i w ilu klatkach
G.resztka=function(r,sz,m){const c=G.cialo(m,sz);if(!c)return null;const b=sz.biodraY,X=(i,j)=>{const a=(i*NK+j)*4;return[r.q[a],r.q[a+1],r.q[a+2],r.q[a+3]]};let mx=0,ile=0,kt=null;const og=[];
 for(let i=0;i<r.n;i++){sz.poza(r.q,i*NK*4,[r.h[i*3],r.h[i*3+1],r.h[i*3+2]],NaN);const Tl=c.tul.map(t=>({t,p:sz.Pz[sz.k[t.j]].slice(),iq:inv(X(i,t.j))}));let g1=0;
  c.rece.forEach((e,s)=>{const E=sz.Pz[sz.k[e.fo]],W=sz.Pz[sz.k[e.ha]],hx=rot(X(i,e.ha),[e.g,0,0]),d=(a,v,k)=>[a[0]+v[0]*k,a[1]+v[1]*k,a[2]+v[2]*k];const pk=e.pkt.map(([w,u,ra])=>[w?d(W,hx,u):d(E,sub(W,E),u),ra*.8,w?'d'+u:'p'+u]);for(const[k,t,j]of e.pal){const p=sz.Pz[k];pk.push([t?d(p,rot(X(i,j),[e.g,0,0]),t):p,e.rp,'palec'])}
   for(const[p,ra,co]of pk)for(const{t,p:tp,iq}of Tl){const g=gleb(t,rot(iq,sub(p,tp)),ra)/b;if(g>g1)g1=g;if(g>mx){mx=g;kt=[i/r.n,s,co,K[t.j]]}}});if(g1>.03)ile++;og.push(g1)}
 return{mx,ud:ile/r.n,kt,og}};
// pomiar: jak szybko ślizga się stopa podporowa (jednostki wysokości postaci na sekundę)
G.slizg=function(r,sz){const n=r.n,b=sz.biodraY,o=[];const F=[[12,13],[20,21]],P0=j=>{const p=sz.rest[sz.k[j]];return sz.skos&&sz.anY[j]!==undefined?[p[0],sz.anY[j],p[2]]:p};let p=null;const kl=[];for(let i=0;i<n;i++){const dy=sz.poza(r.q,i*NK*4,[r.h[i*3],r.h[i*3+1],r.h[i*3+2]],r.st[i]);kl.push(F.map(([a,t])=>{const A=sz.Pz[sz.k[a]],T=sz.Pz[sz.k[t]],x=j=>{const q=(i*NK+j)*4;return[r.q[q],r.q[q+1],r.q[q+2],r.q[q+3]]},q3=sub(P0(t),P0(a)),cs=inv(sz.C[a]),ct=inv(sz.C[t]),h=rot(x(a),rot(cs,[-.42*q3[0],-P0(a)[1],-.42*q3[2]])),u=rot(x(t),[0,-P0(t)[1],0]),w=rot(x(t),rot(ct,[.34*q3[0],-P0(t)[1],.34*q3[2]]));return[[A[0]+h[0],A[1]+h[1]+dy,A[2]+h[2]],[T[0]+u[0],T[1]+u[1]+dy,T[2]+u[2]],[T[0]+w[0],T[1]+w[1]+dy,T[2]+w[2]]]}))}
 let pod=1e9;const pk=[];for(let i=0;i<n-1+(r.petla?1:0);i++){const j=(i+1)%n;let mn=1e9;for(let s=0;s<2;s++){const a=kl[i][s],c=kl[j][s];const y=[0,1,2].map(k=>Math.max(a[k][1],c[k][1]));pod=Math.min(pod,a[0][1],a[1][1]);const k=y.indexOf(Math.min(...y));if(y[k]>.006)continue;const w=Math.hypot(c[k][0]-a[k][0],c[k][2]-a[k][2]+r.v*b/r.fps)*r.fps;o.push(w);mn=Math.min(mn,w)}if(mn<1e8)pk.push(mn)}return{v:o,pod,pk}};
// najdalszy zasięg pięści albo stopy od bioder = moment trafienia
G.moment=function(c,noga){const R=noga?['L','P']:null;let best=0,bt=0;const sz=c._sz||(c._sz=new G.Szkielet(...G.wzor));const z=nowa();let p0=null;for(let i=0;i<=60;i++){const t=c.T*i/60;G.probka(c,t,z);sz.poza(z.q,0,z.h,NaN);const H=sz.Pz[sz.k[3]],b=sz.Pz[sz.k[0]];for(const j of noga?[LS,RS]:[9,17]){const p=sz.Pz[sz.k[j]],o=noga?b:H;if(noga==='kolano'){const y=sz.Pz[sz.k[j-1]],w=y[1]+.5*Math.hypot(y[0]-b[0],y[2]-b[2]);if(w>best){best=w;bt=t}continue}const d=noga?Math.hypot(p[0]-o[0],p[2]-o[2])+.6*Math.max(0,p[1]-b[1]*.55):Math.hypot(p[0]-o[0],p[1]-o[1],p[2]-o[2])*(.5+.5*Math.max(0,(p[2]-o[2])/.6));if(d>best){best=d;bt=t}}}return bt};
// --- zapis plików gry ---
class Pis{constructor(){this.a=[];this.n=0;this.te=new TextEncoder()}w(u){this.a.push(u);this.n+=u.length}S(s){const x=this.te.encode(s);this.w(new Uint8Array([x.length,...x]))}B(b){this.w(new Uint8Array([b]))}I(v){this.w(new Uint8Array(new Int32Array([v]).buffer))}F(v){this.w(new Uint8Array(new Float32Array([v]).buffer))}A(x){this.w(new Uint8Array(x.buffer.slice(x.byteOffset,x.byteOffset+x.byteLength)))}out(){const o=new Uint8Array(this.n);let p=0;for(const x of this.a){o.set(x,p);p+=x.length}return o}}
const doGry=(r,D)=>{const q=new Int16Array(r.n*NK*4),K1=x=>Math.round(clamp(x,-1,1)*32767);for(let i=0;i<r.n;i++)for(let j=0;j<NK;j++){const a=(i*NK+j)*4;let x=[r.q[a],r.q[a+1],r.q[a+2],r.q[a+3]];if(D&&D[j][3]<.99999)x=mul(x,D[j]);q[a]=K1(x[0]);q[a+1]=K1(-x[1]);q[a+2]=K1(-x[2]);q[a+3]=K1(x[3])}const h=new Float32Array(r.n*3);for(let i=0;i<r.n;i++){h[i*3]=-r.h[i*3];h[i*3+1]=r.h[i*3+1];h[i*3+2]=r.h[i*3+2]}return{q,h}};
G.brw=function(klipy,alias,sz){const p=new Pis();p.w(new Uint8Array([66,82,87,49]));p.I(NK);K.forEach(k=>p.S(k));p.I(klipy.length);for(const c of klipy){p.S(c.nazwa);p.B(c.r.petla?1:0);p.F(c.r.v);p.F(c.r.fps);p.I(c.r.n);const x=doGry(c.r,sz&&sz.D);p.A(x.h);p.A(c.r.st);p.A(x.q)}p.I(alias.length);for(const[n,i]of alias){p.S(n);p.I(i)}return p.out()};
G.bxr=function(klipy){const p=new Pis();p.w(new Uint8Array([66,88,82,49]));p.I(NK);K.forEach(k=>p.S(k));p.I(klipy.length);for(const c of klipy){p.S(c.nazwa);p.B(c.r.petla?1:0);p.F(c.r.v);p.I(c.r.n);const x=doGry(c.r,null);p.A(x.h);p.A(c.r.st);p.A(x.q)}return p.out()};
G.czytaj=function(u8){const dv=new DataView(u8.buffer,u8.byteOffset,u8.byteLength),td=new TextDecoder(),wl=u8[2]===87;let p=4;const S=()=>{const k=u8[p],s=td.decode(u8.subarray(p+1,p+1+k));p+=1+k;return s},I=()=>{p+=4;return dv.getInt32(p-4,true)},F=()=>{p+=4;return dv.getFloat32(p-4,true)};const nk=I(),kosci=[];for(let i=0;i<nk;i++)kosci.push(S());const L=[],m=I();
 for(let i=0;i<m;i++){const r={nazwa:S(),petla:u8[p++]!==0};r.v=F();r.fps=wl?F():30;r.n=I();r.h=new Float32Array(u8.slice(p,p+=r.n*12).buffer);r.st=new Float32Array(u8.slice(p,p+=r.n*4).buffer);const q=new Int16Array(u8.slice(p,p+=r.n*nk*8).buffer);r.q=new Float32Array(q.length);for(let k=0;k<q.length;k++)r.q[k]=q[k]/32767*(k%4===1||k%4===2?-1:1);for(let k=0;k<r.n;k++)r.h[k*3]*=-1;L.push(r)}
 const a={};if(wl){const n=I();for(let i=0;i<n;i++){const s=S();a[s]=I()}}return{kosci,klipy:L,alias:a,koniec:p===u8.length}};
})(typeof globalThis!=='undefined'?globalThis:window);
