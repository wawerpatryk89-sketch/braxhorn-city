// Człowiek: prawdziwe nagrania ruchu + mieszanie prędkości + style nakładane różnicowo + stan ciała + IK stóp.
(function(){
const{Q,V,TAU,clamp,lerp,frac,smooth}=M,R=window.RUCH,NJ=22,ST=R.stride;
const raw=atob(R.data),u8=new Uint8Array(raw.length);for(let i=0;i<raw.length;i++)u8[i]=raw.charCodeAt(i);const D=new Int16Array(u8.buffer);R.data=null;
const pose=()=>({q:Array.from({length:NJ},()=>[0,0,0,1]),h:[0,0,0],c:[0,0]});
function frame(i,o){let k=i*ST;for(let j=0;j<NJ;j++){const x=D[k++]/32767,y=D[k++]/32767,z=D[k++]/32767;o.q[j]=[x,y,z,Math.sqrt(Math.max(0,1-x*x-y*y-z*z))]}o.h=[D[k++]/4000,D[k++]/4000,D[k++]/4000];o.c=[D[k++]/1000,D[k++]/1000];return o}
const A=pose(),B=pose();
function mix(a,b,t,o){for(let j=0;j<NJ;j++)o.q[j]=Q.nlerp(a.q[j],b.q[j],t);o.h=V.lerp(a.h,b.h,t);o.c=[lerp(a.c[0],b.c[0],t),lerp(a.c[1],b.c[1],t)];return o}
function sampLoop(m,ph,o){const n=m[1]-1,x=frac(ph)*n,i=Math.floor(x);return mix(frame(m[0]+i,A),frame(m[0]+i+1,B),x-i,o)}
function sampAct(m,t,o){const n=m[1]-1,x=clamp(t/m[2],0,1)*n,i=Math.min(n-1,Math.floor(x));return mix(frame(m[0]+i,A),frame(m[0]+i+1,B),x-i,o)}
const N=R.names,I={};N.forEach((s,i)=>I[s]=i);
const MIR=N.map(s=>s.startsWith('Left')?I['Right'+s.slice(4)]:s.startsWith('Right')?I['Left'+s.slice(5)]:I[s]);
function mirror(p){const o=pose();for(let j=0;j<NJ;j++){const q=p.q[MIR[j]];o.q[j]=[q[0],-q[1],-q[2],q[3]]}o.h=[-p.h[0],p.h[1],p.h[2]];o.c=[p.c[1],p.c[0]];return o}
const L=R.loco;
// środek fazy podparcia każdej stopy + długość podparcia zależna od prędkości (chód 62%, trucht 36%, sprint 22%)
const MID=L.map(m=>{const n=m[1]-1;return[0,1].map(f=>{let x=0,y=0;for(let i=0;i<n;i++){const c=D[(m[0]+i)*ST+NJ*3+3+f],a=i/n*TAU;x+=c*Math.cos(a);y+=c*Math.sin(a)}return Math.atan2(y,x)/TAU})});
const duty=v=>v<2.05?lerp(.68,.58,clamp((v-.5)/1.55,0,1)):v<3.4?lerp(.58,.36,(v-2.05)/1.35):v<4.4?lerp(.36,.30,v-3.4):lerp(.30,.21,clamp((v-4.4)/2.8,0,1));
const win=(ph,mid,d)=>{const x=Math.abs(ph-mid-Math.round(ph-mid));return 1-smooth(d/2-.035,d/2+.035,x)};
function locoAt(v,ph,o){const r=loco0(v,ph,o);const d=duty(v),c=o.c;for(let f=0;f<2;f++){const a=MID[r.k][f],b=a+M.wrap((MID[r.k+1][f]-a)*TAU)/TAU;c[f]=win(ph,lerp(a,b,r.u),d)}o.c=c;return r}
function loco0(v,ph,o){ // mieszanka sąsiednich nagrań wg prędkości
 let k=0;while(k<L.length-2&&v>L[k+1][3])k++;let u=(v-L[k][3])/(L[k+1][3]-L[k][3]);
 if(v>L[6][3]){ // sprint: wzmocnienie różnicy między truchtem a biegiem
  const e=clamp((v-L[6][3])/3.2,0,1)*.75;const a=sampLoop(L[4],ph,pose()),b=sampLoop(L[6],ph,pose());for(let j=0;j<NJ;j++)o.q[j]=Q.mul(b.q[j],Q.pow(Q.mul(Q.inv(a.q[j]),b.q[j]),e*(j<6?.12:1.2)));o.h=b.h.slice();o.h[1]-=.012*e;o.c=b.c.slice();
  return{k:5,u:1,T:L[6][2]*lerp(1,.76,clamp((v-L[6][3])/3.2,0,1))}}
 u=clamp(u,0,1);if(k===3)u=smooth(.12,.72,u);
 mix(sampLoop(L[k],ph,pose()),sampLoop(L[k+1],ph,pose()),u,o);const T=lerp(L[k][2],L[k+1][2],u);return{k,u,T:v<L[0][3]?T*Math.pow(L[0][3]/Math.max(v,.12),.45):T}}
const styleMean={};
function meanDelta(key){if(styleMean[key])return styleMean[key];const m=R.st[key],s=pose(),b=pose();const acc=Array.from({length:NJ},()=>[0,0,0,0]);let dy=0;for(let i=0;i<12;i++){sampLoop(m,i/12,s);locoAt(Math.abs(m[3]),i/12,b);dy+=(s.h[1]-b.h[1])/12;for(let j=0;j<NJ;j++){const d=Q.mul(Q.inv(b.q[j]),s.q[j]),g=d[3]<0?-1:1;for(let k=0;k<4;k++)acc[j][k]+=d[k]*g}}return styleMean[key]={q:acc.map(Q.norm),dy}}
const LEGS=[['LeftUpLeg','LeftLeg','LeftFoot','LeftToeBase'],['RightUpLeg','RightLeg','RightFoot','RightToeBase']].map(a=>a.map(s=>I[s]));
const BODY=[['Hips',0,-.01,.172,.12,.125],['Spine',0,.03,.155,.08,.118],['Spine1',0,.06,.168,.08,.122],['Spine2',0,.03,.178,.12,.118],['Head',0,.115,.088,.115,.108],['LeftArm',0,0,.064,.064,.064],['RightArm',0,0,.064,.064,.064],['LeftForeArm',0,0,.042,.042,.042],['RightForeArm',0,0,.042,.042,.042],['LeftHand',.095,-.004,.108,.030,.048],['RightHand',-.095,-.004,.108,.030,.048],['LeftLeg',0,0,.062,.062,.066],['RightLeg',0,0,.062,.062,.066]].map(b=>[I[b[0]],...b.slice(1)]);
const HEEL=[0,-.09,-.055],BALL=[0,-.025,0];
// but jako dwie kule (pięta, śródstopie): dokładna wysokość podeszwy przy każdym pochyleniu stopy
const HC=[0,-.050,-.026],HR=.0400,BC=[0,.014,-.010],BR=.0405,TL=.080;
// dopasowanie długości kroku (stride warping): ile razy wydłużyć krok z nagrania, żeby stopa podporowa stała w miejscu
const KV=[.4,.9,1.4,2,2.4,3,3.5,4.4,5.5,6.6,7],KK=[.89,1.12,1.04,1.03,1.14,1.02,1.08,1.06,1.19,1.30,1.34];
const kappa=v=>{let i=0;while(i<KV.length-2&&v>KV[i+1])i++;return lerp(KK[i],KK[i+1],clamp((v-KV[i])/(KV[i+1]-KV[i]),0,1))};
// palce: dodatkowe kości, sterowane proceduralnie
const names=N.slice(),par=R.par.slice(),off=R.off.map(o=>o.slice());const FING=[];
for(const s of['Left','Right']){const g=s==='Left'?1:-1,h=I[s+'Hand'];
 [['Thumb',.028,-.008,.032],['Index',.092,.002,.030],['Middle',.096,.003,.008],['Ring',.090,.002,-.014],['Pinky',.080,-.002,-.034]].forEach(([f,x,y,z],i)=>{const L1=[.036,.043,.047,.043,.034][i],L2=[.03,.028,.031,.028,.024][i];let p=h;[[x,y,z],i?[L1,0,0]:[L1*.75,-.004,L1*.6],i?[L2*.85,0,0]:[L2*.8,0,L2*.45]].forEach((o,k)=>{names.push(s+'Hand'+f+(k+1));par.push(p);off.push([o[0]*g,o[1],o[2]]);p=names.length-1;FING.push({j:p,f:i,k,g})})})}
window.Czlowiek=class{
 constructor(){this.rig=new M.Rig(names,par,off);this.osc=new M.Osc();this.kind='human';this.legNames=['L','P'];
  this.ctl={v:1.4,turn:0,style:'',styleW:1,act:'',fatigue:0,injury:0,load:0,cold:0,wind:0,life:1,fist:0,armOut:.06};this.reset()}
 reset(){this.ph=0;this.v=this.ctl.v;this.w=0;this.t=0;this.at=0;this.act='';this.base=[0,0,0];this.baseH=0;this.off=null;this.offT=9;this.offD=.4;this.slide=[[0,0],[0,0]];this.lift=[0,0];this.piv=[null,null];this.drop=M.S();this.lean=M.S();this.hit=N.map(()=>[M.S(),M.S()]);this.push=[M.S(),M.S()];this.contact=[1,1];this.style='';this.styleMix=0;this.idleT=0;this.prev=null;this.mod={};this.osc.t=0;this.osc.L=0;this.rig.root=[0,0,0];this.rig.head=0;this.fall=0;this.bodyUp=0}
 blend(d){ // przejście bezwładnościowe: zapamiętuje różnicę pozy i wygasza ją
  if(this.last){this.off={q:this.last.q.map(q=>q.slice()),h:this.last.h.slice(),head:this.last.head,fresh:true};this.offT=0;this.offD=d}}
 setAct(a){if(a===this.act&&a){this.at=0}else{if(this.act&&this.lastClip){const y=Q.yaw(this.lastClip.q[0]);this.rig.head+=y;this.baseH=this.rig.head}this.act=a;this.at=0}this.base=this.rig.root.slice();this.baseH=this.rig.head;this.blend(a?.32:.42);this.slide=[[0,0],[0,0]]}
 impulse(dx,dz,s=1){ // pchnięcie: impuls w sprężynach stawów (układ mięśnie + bezwładność)
  const c=Math.cos(this.rig.head),n=Math.sin(this.rig.head),lx=dx*c-dz*n,lz=dx*n+dz*c;const g={Hips:3,Spine:7,Spine1:9,Spine2:10,Neck:-8,Head:-13,LeftArm:-12,RightArm:-12,LeftForeArm:-9,RightForeArm:-9,LeftUpLeg:4,RightUpLeg:-3,LeftLeg:3,RightLeg:3};
  for(const k in g){this.hit[I[k]][0].v+=lz*g[k]*s;this.hit[I[k]][1].v+=-lx*g[k]*s}this.push[0].v+=dx*2.6*s;this.push[1].v+=dz*2.6*s}
 get actLen(){return this.act?R.act[this.act][2]:0}
 step(dt){
  const c=this.ctl,r=this.rig,o=this.osc,G=this.ground;this.t+=dt;o.t+=dt;
  for(const k of['fatigue','injury','load','cold','wind','life','fist','armOut'])this.mod[k]=o.L?c[k]:M.follow(this.mod[k]??c[k],c[k],5,dt);const m=this.mod;
  if(c.act!==this.act)this.setAct(c.act);
  this.v=o.L?c.v:M.follow(this.v,c.v,c.v>this.v?2.6:3.6,dt);this.w=o.L?c.turn:M.follow(this.w,this.act?0:c.turn,5,dt);
  if(c.style!==this.style){this.blend(.45);this.style=c.style}
  let p=pose(),speed=0;const Sm=this.style?R.st[this.style]:null,back=Sm&&Sm[3]<0;
  if(this.act){ // nagrana akcja
   const a=R.act[this.act];this.at+=dt;if(this.at>=a[2]-1e-6&&!this.hold){this.at-=a[2];const e=sampAct(a,a[2],pose()),y=Q.yaw(e.q[0]),y0=Q.yaw(sampAct(a,0,pose()).q[0]);this.baseH+=this.act==='fall'?0:y-y0;r.head=this.baseH;this.base=r.root.slice();this.blend(.38);this.wrapped=true}
   sampAct(a,this.at,p);const s0=sampAct(a,0,pose());const d=Q.rot(Q.Y(this.baseH),[p.h[0]-s0.h[0],0,p.h[2]-s0.h[2]]);r.root=[this.base[0]+d[0],0,this.base[2]+d[2]];p.h=[0,p.h[1],0];r.head=this.baseH;this.lastClip=p={q:p.q,h:p.h,c:p.c};p={q:p.q.map(q=>q.slice()),h:p.h.slice(),c:p.c.slice()};
   speed=0;
  }else{
   const v=Math.max(0,this.v);speed=v;const wm=smooth(.02,.38,v);let T=1.2;
   if(wm>0){
    if(back){sampLoop(Sm,this.ph,p);T=Sm[2]*clamp(Math.abs(Sm[3])/Math.max(v,.2),.55,1.6)}
    else{T=locoAt(Math.max(v,.2),this.ph,p).T;
     const addStyle=(key,w,mir)=>{const S=R.st[key],sv=Math.abs(S[3]),s0=sampLoop(S,mir?this.ph+.5:this.ph,pose()),s=mir?mirror(s0):s0,b=pose(),Tb=locoAt(sv,this.ph,b).T;for(let j=0;j<NJ;j++)p.q[j]=Q.mul(p.q[j],Q.pow(Q.mul(Q.inv(b.q[j]),s.q[j]),w));p.h=[p.h[0]+(s.h[0]-b.h[0])*w,p.h[1]+(s.h[1]-b.h[1])*w,p.h[2]+(s.h[2]-b.h[2])*w];const cw=clamp(w,0,1);p.c=[lerp(p.c[0],s.c[0],cw),lerp(p.c[1],s.c[1],cw)];T*=Math.pow(S[2]/Tb,clamp(w,0,1)*smooth(3.4,1.4,v)*.999)};
     if(Sm)addStyle(this.style,c.styleW*lerp(1,.62,smooth(1.8,4,v)));
     if(Math.abs(m.injury)>.01)addStyle('hurtleg',Math.abs(m.injury)*lerp(1,.6,smooth(1.5,4,v)),m.injury>0)}
    T*=1-.06*m.load+.05*m.fatigue}
   if(wm<1){ // stanie: nagranie spokojnego stania + średnia różnica stylu
    const a=R.act.stand,x=sampAct(a,1+(o.L?(Math.sin(TAU*o.t/o.L)*.5+.5):(Math.sin(this.t*.55)*.5+.5))*(a[2]-2),pose());x.h[0]=x.h[2]=0;
    if(Sm&&!back){const d=meanDelta(this.style);for(let j=0;j<14;j++)x.q[j]=Q.mul(x.q[j],Q.pow(d.q[j],c.styleW*.85))}x.c=[1,1];mix(x,p,wm,p)}
   this.T=T;this.ph=frac(this.ph+dt/T*(wm>0?1:0));
   r.head+=this.w*dt;const dir=back?-1:1;r.root[0]+=Math.sin(r.head)*v*dir*dt;r.root[2]+=Math.cos(r.head)*v*dir*dt;
  }
  this.speed=speed;
  // --- stan ciała (odpowiednik „tablicy stanu” silnika) ---
  const add=(j,q)=>{p.q[I[j]]=Q.mul(p.q[I[j]],q)},pre=(j,q)=>{p.q[I[j]]=Q.mul(q,p.q[I[j]])},rad=d=>d*Math.PI/180,X=Q.X,Y=Q.Y,Z=Q.Z,ph=this.ph*TAU,mv=this.act?0:smooth(.1,1,speed);
  const eff=clamp(m.fatigue+smooth(2.5,6.5,speed)*.55,0,1.3),brF=lerp(.24,.72,eff),brA=lerp(.9,4.2,eff);const br=o.s(brF)+.18*o.s(brF*2,.2);
  add('Spine1',X(rad(-br*brA*.35)));add('Spine2',X(rad(-br*brA*.55)));add('Neck',X(rad(br*brA*.5)));add('LeftShoulder',Z(rad(br*brA*.55)));add('RightShoulder',Z(rad(-br*brA*.55)));p.h[1]+=br*brA*.0006;
  if(m.fatigue>.005){const f=m.fatigue;add('Spine',X(rad(9*f)));add('Spine1',X(rad(7*f)));add('Spine2',X(rad(6*f)));add('Neck',X(rad(7*f)));add('Head',X(rad((4+3*Math.sin(ph*2)*mv)*f)));add('LeftShoulder',Z(rad(-7*f)));add('RightShoulder',Z(rad(7*f)));p.h[1]-=.028*f;add('Hips',Z(rad(2.4*f*Math.sin(ph)*mv)));p.h[0]+=.016*f*Math.sin(ph+.6)*mv}
  if(m.load>.005){const f=m.load;add('Hips',X(rad(6*f)));add('Spine',X(rad(8*f)));add('Spine1',X(rad(5*f)));add('Neck',X(rad(-7*f)));add('Head',X(rad(-6*f)));p.h[1]-=.045*f;p.h[0]*=1+.8*f;add('Spine1',Z(rad(2.5*f*Math.sin(ph)*mv)));for(const[s,g]of[['Left',1],['Right',-1]]){const w=f*.75,a=Q.mul(Q.Y(rad(-50*g)),Q.mul(Q.Z(rad(-52*g)),X(rad(-15))));p.q[I[s+'Arm']]=Q.nlerp(p.q[I[s+'Arm']],a,w*.8);p.q[I[s+'ForeArm']]=Q.nlerp(p.q[I[s+'ForeArm']],Q.Y(rad(-118*g)),w)}}
  if(m.cold>.005){const f=m.cold,sh=(k)=>o.s(8.7,k)*o.n(k+3,.9)*f;add('Spine1',X(rad(9*f+sh(.1)*1.3)));add('Spine2',X(rad(8*f)));add('Neck',X(rad(8*f)));add('Head',X(rad(2*f+sh(.4)*1.6)));add('Head',Y(rad(sh(.7)*1.4)));for(const[s,g]of[['Left',1],['Right',-1]]){add(s+'Shoulder',Z(rad(13*g*f)));add(s+'Shoulder',Y(rad(-9*g*f)));const a=Q.mul(Y(rad(-42*g)),Z(rad((-62+sh(g*.3)*1.5)*g)));p.q[I[s+'Arm']]=Q.nlerp(p.q[I[s+'Arm']],a,f*.75);p.q[I[s+'ForeArm']]=Q.nlerp(p.q[I[s+'ForeArm']],Y(rad((-112+sh(g*.6)*2)*g)),f*.85)}p.h[1]-=.014*f}
  if(m.wind>.005){const f=m.wind*(1+.35*o.n(41,.7));pre('Hips',X(rad(9*f)));add('Spine',X(rad(5*f)));add('Spine2',X(rad(4*f)));add('Neck',X(rad(5*f)));add('Head',X(rad(6*f)));add('Head',Y(rad(-9*f)));p.h[2]+=.03*f;p.h[1]-=.02*f;const a=Q.mul(Y(rad(62)),Z(rad(18)));p.q[I.RightArm]=Q.nlerp(p.q[I.RightArm],a,clamp(m.wind*1.1-.25,0,.8));p.q[I.RightForeArm]=Q.nlerp(p.q[I.RightForeArm],Y(rad(98)),clamp(m.wind*1.1-.25,0,.85))}
  // skręt: ciało kładzie się w zakręt, głowa go wyprzedza
  const lean=M.spring(this.lean,clamp(Math.atan(speed*this.w/9.81),-.5,.5),2.2,.9,dt);if(Math.abs(lean)>1e-4)pre('Hips',Z(-lean*.9));const lt=clamp(this.w*.22,-.5,.5);add('Spine2',Y(lt*.35));add('Neck',Y(lt*.4));add('Head',Y(lt*.6));
  if(G&&!this.act){const sl=Math.atan(Math.tan(G.slope)*Math.cos(r.head));if(Math.abs(sl)>.001){pre('Hips',X(sl*.38));add('Spine',X(sl*.22));add('Neck',X(-sl*.3));p.h[1]-=Math.abs(sl)*.09}}
  // mikroruch: nic żywego nie stoi idealnie nieruchomo
  if(m.life>0){const l=m.life;const nz=[['Hips',.5],['Spine',.5],['Spine1',.6],['Spine2',.7],['Neck',.9],['Head',1.7],['LeftArm',1.1],['RightArm',1.1],['LeftForeArm',1.4],['RightForeArm',1.4],['LeftHand',2.2],['RightHand',2.2]];nz.forEach(([j,a],i)=>{add(j,Q.vec(rad(a*l*o.n(i+1,.45)),rad(a*l*o.n(i+31,.38)),rad(a*.7*l*o.n(i+61,.42))))});
   const g=o.n(91,.16);const gz=Math.sign(g)*smooth(.42,.6,Math.abs(g))*l*(this.act?.25:1)*smooth(3.5,1,speed);add('Neck',Y(rad(9*gz)));add('Head',Y(rad(15*gz)));add('Head',X(rad(-3*gz*gz)))}
  if(m.armOut)for(const[s,g]of[['Left',1],['Right',-1]])pre(s+'Arm',Z(m.armOut*g));
  // reakcja na pchnięcie
  for(let j=0;j<NJ;j++){const h=this.hit[j];if(h[0].v||h[0].x||h[1].v||h[1].x){const f=j<4?1.5:1.9;M.spring(h[0],0,f,.42,dt);M.spring(h[1],0,f,.42,dt);p.q[j]=Q.mul(p.q[j],Q.vec(clamp(h[0].x,-1.1,1.1),0,clamp(h[1].x,-1.1,1.1)))}}
  const px=M.spring(this.push[0],0,1.1,.75,dt),pz=M.spring(this.push[1],0,1.1,.75,dt);if(px||pz){const l=Q.rot(Q.Y(-r.head),[px,0,pz]);p.h[0]+=l[0]*.55;p.h[2]+=l[2]*.55;p.h[1]-=Math.min(.12,Math.hypot(px,pz)*.22)}
  // --- wygaszanie różnicy po zmianie ruchu ---
  if(this.off){const O=this.off;if(O.fresh){const dh=Q.Y(O.head-r.head);O.q=O.q.map((q,j)=>j<NJ?Q.mul(j?q:Q.mul(dh,q),Q.inv(p.q[j])):q);O.h=V.sub(O.h,p.h);O.h[0]=O.h[2]=0;O.fresh=false}
   this.offT+=dt;const x=clamp(this.offT/this.offD,0,1),w=(1-x)*(1-x)*(1-x)*(1+3*x+6*x*x);if(x>=1)this.off=null;else{for(let j=0;j<NJ;j++)p.q[j]=Q.mul(Q.pow(O.q[j],w),p.q[j]);p.h[1]+=O.h[1]*w}}
  for(let j=0;j<NJ;j++)r.q[j]=p.q[j];
  // palce
  const fist=clamp(m.fist+(this.act==='guard'||this.act==='punch'||this.act==='kick'||this.act==='spin'?1:this.act==='aim'?.8:this.act==='phone'||this.act==='drink'?.62:0)+smooth(2.5,5,speed)*.45+m.cold*.6+m.load*.7,0,1);this.fistS=M.follow(this.fistS??fist,fist,9,dt);
  for(const F of FING){const l=.05*m.life*o.n(F.j,.35),a=F.f?lerp([.16,.36,.26][F.k]+F.f*.045,[1.35,1.6,1.05][F.k],this.fistS)+l:lerp([.12,.12,.1][F.k],[.35,.5,.6][F.k],this.fistS)+l;r.q[F.j]=F.f?Q.Z(-a*F.g):Q.mul(Q.Z(-a*.6*F.g),Q.Y(a*.8*F.g))}
  r.hip=p.h.slice();if(G)r.root[1]=G.h(r.root[0],r.root[2]);
  r.fk();
  // tułów, głowa i dłonie nie przenikają podłoża (elipsoidy kości)
  if(this.act){let dip=0;for(const[j,cx,cy,rx,ry,rz]of BODY){const W=r.W[j],a=Q.rot(Q.inv(W),[0,1,0]),c=V.add(r.P[j],Q.rot(W,[cx,cy,0]));const gy=G?G.h(c[0],c[2]):0;dip=Math.max(dip,gy-(c[1]-Math.hypot(a[0]*rx,a[1]*ry,a[2]*rz)))}
   this.bodyUp=Math.max(M.follow(this.bodyUp||0,dip,10,dt),dip)}else this.bodyUp=M.follow(this.bodyUp||0,0,10,dt);
  if(this.bodyUp>1e-4){for(let i=0;i<r.n;i++)r.P[i][1]+=this.bodyUp;r.hip[1]+=this.bodyUp}
  this.feet(dt,p);
  this.last={q:r.q.map(q=>q.slice()),h:p.h.slice(),head:r.head};
  this.contact=p.c;
 }
 feet(dt,p){ // blokada stóp: usuwa ślizganie i dopasowuje stopę do terenu
  const r=this.rig,G=this.ground,tg=[];let need=0;const lying=smooth(.62,.42,p.h[1]);
  const back=this.style&&R.st[this.style][3]<0,kp=this.act||this.v<.05?1:lerp(1,back?1.19:kappa(this.v),smooth(.05,.4,this.v)),fx=Math.sin(r.head),fz=Math.cos(r.head);this.kp=this.osc.L?kp:M.follow(this.kp??1,kp,6,dt);
  LEGS.forEach((L,i)=>{const F=L[2],TJ=L[3],W=r.W[F];const o0=V.sub(r.P[F],r.P[L[0]]),ff=(o0[0]*fx+o0[2]*fz)*(this.kp-1),wx=ff*fx,wz=ff*fz;let heel=V.add(r.P[F],Q.rot(W,HEEL)),ball=V.add(r.P[TJ],Q.rot(r.W[TJ],BALL));const gh=G?G.h(heel[0],heel[2]):0,gb=G?G.h(ball[0],ball[2]):0,flat=r.root[1];
   heel=V.add(heel,[wx,0,wz]);ball=V.add(ball,[wx,0,wz]);const hh=r.P[F][1]+Q.rot(W,HC)[1]-HR-flat,bh=r.P[TJ][1]+Q.rot(W,BC)[1]-BR-flat,useHeel=hh<bh,pv=useHeel?heel:ball,c=smooth(.3,.7,p.c[i])*(1-lying);const S=this.slide[i];
   if(c>.5&&this.piv[i]&&this.piv[i].k===useHeel){const dx=pv[0]-this.piv[i].x,dz=pv[2]-this.piv[i].z;if(Math.hypot(dx,dz)<.12){S[0]-=dx;S[1]-=dz}}
   else if(c<=.5){const k=Math.exp(-dt*11);S[0]*=k;S[1]*=k}
   const sl=Math.hypot(S[0],S[1]),mx=.2;if(sl>mx){S[0]*=mx/sl;S[1]*=mx/sl}
   if(c>.5&&this.act===''&&this.v<.1){const k=Math.exp(-dt*1.2);S[0]*=k;S[1]*=k}
   this.piv[i]={x:pv[0],z:pv[2],k:useHeel};
   const low=Math.min(hh,bh),gy=(useHeel?gh:gb)-flat;let want=lerp(gy+Math.max(0,-low),gy-low,c);if(lying>.5)want=Math.max(0,gy-low);
   this.lift[i]=Math.max(M.follow(this.lift[i],want,26,dt),gy-low);
   const A=V.add(r.P[F],[S[0]+wx,this.lift[i],S[1]+wz]);tg[i]={A,c};
   const H=r.P[L[0]],D=V.len(V.sub(A,H)),mxl=.849;if(D>mxl){const hz=Math.hypot(A[0]-H[0],A[2]-H[2]),dy=H[1]-A[1]-Math.sqrt(Math.max(0,mxl*mxl-hz*hz));need=Math.max(need,dy*(c>.3?1:.35)*(1-lying))}});
  const d=M.follow(this.drop.x,clamp(need,0,.35),need>this.drop.x?30:9,dt);this.drop.x=d;if(d>1e-4){const l=[0,-d,0];for(let i=0;i<r.n;i++)r.P[i]=V.add(r.P[i],l);r.hip[1]-=d}
  LEGS.forEach((L,i)=>{const[a,b,f,t]=L,foot=r.W[f],toe=r.W[t];const H=r.P[a],K=r.P[b],An=r.P[f];const md=V.lerp(H,An,V.dot(V.sub(K,H),V.sub(An,H))/(V.dot(V.sub(An,H),V.sub(An,H))||1)),of=V.sub(K,md),fw0=Q.rot(r.W[a],[0,0,1]),dl=V.len(of),wk=V.dot(of,fw0)>0?smooth(.008,.045,dl):0;const pole=V.add(V.mul(V.norm(of),wk),V.mul(fw0,1-wk));const s=M.ik2(H,K,An,tg[i].A,pole,.014);
   const q1=Q.mul(Q.between(V.sub(K,H),V.sub(s.b,H)),r.W[a]);r.setW(a,q1);const k2=V.sub(An,K);const cur=Q.rot(r.W[a],Q.rot(Q.inv(Q.mul(Q.inv(Q.between(V.sub(K,H),V.sub(s.b,H))),r.W[a])),k2));r.setW(b,Q.mul(Q.between(k2,V.sub(s.c,s.b)),r.W[b]));
   let fw=foot,tw=toe;if(G&&(G.slope||G.rough)){const n=G.n(tg[i].A[0],tg[i].A[2]),w=Math.max(tg[i].c,.35),al=Q.pow(Q.between([0,1,0],n),w);fw=Q.mul(al,foot);tw=Q.mul(al,toe)}r.setW(f,fw);
   // palce zginają się na ziemi zamiast w nią wchodzić
   const bl=V.add(s.c,Q.rot(fw,r.off[t])),tf=Q.rot(tw,[0,0,1]),gt=G?G.h(bl[0]+tf[0]*.06,bl[2]+tf[2]*.06):r.root[1],room=clamp((bl[1]-.025-gt+.004)/TL,-.3,1),pt=Math.asin(clamp(-tf[1],-1,1)),mxp=Math.asin(room);if(pt>mxp){const sd=V.norm(V.cross([0,1,0],tf)),a2=-(pt-mxp);tw=Q.mul(Q.vec(sd[0]*a2,sd[1]*a2,sd[2]*a2),tw)}
   r.setW(t,tw)});
  r.fk();
 }
};
window.Czlowiek.FING=FING;window.Czlowiek.locoT=v=>locoAt(v,0,pose()).T;
})();
