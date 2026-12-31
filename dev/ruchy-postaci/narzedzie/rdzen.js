// Rdzeń: kwaterniony na płaskich tablicach, szkielet (rig), IK, szum, sprężyny.
(function(){
const M={};
const TAU=Math.PI*2, clamp=(x,a,b)=>x<a?a:x>b?b:x, lerp=(a,b,t)=>a+(b-a)*t, frac=x=>x-Math.floor(x);
const smooth=(a,b,x)=>{x=clamp((x-a)/(b-a),0,1);return x*x*(3-2*x)}, quint=x=>x*x*x*(x*(x*6-15)+10);
M.TAU=TAU;M.clamp=clamp;M.lerp=lerp;M.frac=frac;M.smooth=smooth;M.quint=quint;
// --- kwaterniony [x,y,z,w] ---
const Q=M.Q={
 mul(a,b){const ax=a[0],ay=a[1],az=a[2],aw=a[3],bx=b[0],by=b[1],bz=b[2],bw=b[3];return[ax*bw+aw*bx+ay*bz-az*by,ay*bw+aw*by+az*bx-ax*bz,az*bw+aw*bz+ax*by-ay*bx,aw*bw-ax*bx-ay*by-az*bz]},
 inv(a){return[-a[0],-a[1],-a[2],a[3]]},
 rot(q,v){const x=q[0],y=q[1],z=q[2],w=q[3],tx=2*(y*v[2]-z*v[1]),ty=2*(z*v[0]-x*v[2]),tz=2*(x*v[1]-y*v[0]);return[v[0]+w*tx+y*tz-z*ty,v[1]+w*ty+z*tx-x*tz,v[2]+w*tz+x*ty-y*tx]},
 X(a){return[Math.sin(a/2),0,0,Math.cos(a/2)]},Y(a){return[0,Math.sin(a/2),0,Math.cos(a/2)]},Z(a){return[0,0,Math.sin(a/2),Math.cos(a/2)]},
 vec(x,y,z){const a=Math.hypot(x,y,z);if(a<1e-9)return[0,0,0,1];const s=Math.sin(a/2)/a;return[x*s,y*s,z*s,Math.cos(a/2)]},
 nlerp(a,b,t){const s=a[0]*b[0]+a[1]*b[1]+a[2]*b[2]+a[3]*b[3]<0?-t:t,u=1-t;return Q.norm([a[0]*u+b[0]*s,a[1]*u+b[1]*s,a[2]*u+b[2]*s,a[3]*u+b[3]*s])},
 norm(a){const l=Math.hypot(a[0],a[1],a[2],a[3])||1;return[a[0]/l,a[1]/l,a[2]/l,a[3]/l]},
 pow(q,t){let w=clamp(q[3],-1,1),s=1;if(w<0){w=-w;s=-1}const a=Math.acos(w),n=Math.sin(a);if(n<1e-6)return[0,0,0,1];const k=s*Math.sin(a*t)/n;return[q[0]*k,q[1]*k,q[2]*k,Math.cos(a*t)]},
 between(a,b){const la=Math.hypot(a[0],a[1],a[2]),lb=Math.hypot(b[0],b[1],b[2]);const d=a[0]*b[0]+a[1]*b[1]+a[2]*b[2];const w=la*lb+d;if(w<1e-8*la*lb)return[1,0,0,0];return Q.norm([a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0],w])},
 angle(q){return 2*Math.acos(clamp(Math.abs(q[3]),0,1))},
 yaw(q){const f=Q.rot(q,[0,0,1]);return Math.atan2(f[0],f[2])}
};
const V=M.V={add:(a,b)=>[a[0]+b[0],a[1]+b[1],a[2]+b[2]],sub:(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]],mul:(a,s)=>[a[0]*s,a[1]*s,a[2]*s],len:a=>Math.hypot(a[0],a[1],a[2]),dot:(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2],
 norm:a=>{const l=Math.hypot(a[0],a[1],a[2])||1;return[a[0]/l,a[1]/l,a[2]/l]},lerp:(a,b,t)=>[a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t],cross:(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]]};
M.wrap=a=>{a%=TAU;return a>Math.PI?a-TAU:a<-Math.PI?a+TAU:a};
// --- szkielet: pozycja spoczynkowa ma zerowe obroty w świecie ---
M.Rig=class{
 constructor(names,par,off){this.names=names;this.par=par;this.off=off;this.n=names.length;this.ix={};names.forEach((s,i)=>this.ix[s]=i);
  this.q=names.map(()=>[0,0,0,1]);this.W=names.map(()=>[0,0,0,1]);this.P=names.map(()=>[0,0,0]);this.hip=off[0].slice();this.root=[0,0,0];this.head=0;
  this.rest=[];names.forEach((s,i)=>this.rest[i]=par[i]<0?off[i].slice():V.add(this.rest[par[i]],off[i]));}
 fk(from=0){for(let i=from;i<this.n;i++){const p=this.par[i];if(p<0){const r=Q.Y(this.head);this.W[i]=Q.mul(r,this.q[i]);this.P[i]=V.add(this.root,Q.rot(r,this.hip));}
  else{this.W[i]=Q.mul(this.W[p],this.q[i]);this.P[i]=V.add(this.P[p],Q.rot(this.W[p],this.off[i]));}}}
 setW(i,w){this.W[i]=w;this.q[i]=Q.mul(Q.inv(this.par[i]<0?Q.Y(this.head):this.W[this.par[i]]),w);}
 add(i,q){this.q[i]=Q.mul(this.q[i],q);}
};
// dwukostne IK: a-b-c, cel t; zachowuje płaszczyznę zgięcia; pole = wskazówka kierunku kolana
M.ik2=function(A,B,C,T,pole,soft=.03){
 const l1=V.len(V.sub(B,A)),l2=V.len(V.sub(C,B));let d=V.sub(T,A),D=V.len(d);const da=(l1+l2)*(1-soft),ds=(l1+l2)*soft;if(D>da)D=da+ds*(1-Math.exp(-(D-da)/ds));const mx=(l1+l2)*.9995,mn=Math.abs(l1-l2)*1.02+1e-4;const dn=V.norm(d);D=clamp(D,mn,mx);
 let h=pole||V.sub(B,V.mul(V.add(A,C),.5));h=V.sub(h,V.mul(dn,V.dot(h,dn)));if(V.len(h)<1e-5)h=[0,0,1];h=V.norm(h);
 const c=clamp((l1*l1+D*D-l2*l2)/(2*l1*D),-1,1),s=Math.sqrt(1-c*c);
 return{b:V.add(A,V.add(V.mul(dn,l1*c),V.mul(h,l1*s))),c:V.add(A,V.mul(dn,D))};
};
// --- gładki szum; w trybie pętli częstotliwości są całkowitą wielokrotnością 1/L ---
M.Osc=class{constructor(){this.t=0;this.L=0;}
 f(f){if(!this.L)return f;return Math.max(1,Math.round(f*this.L))/this.L}
 s(f,ph=0){return Math.sin(TAU*(this.f(f)*this.t+ph))}
 n(seed,f=.5){const a=frac(Math.sin(seed*12.9898)*43758.5453),b=frac(Math.sin(seed*78.233)*12543.123),c=frac(Math.sin(seed*37.719)*9341.77);return(this.s(f*.61,a)+.7*this.s(f*1.13,b)+.45*this.s(f*1.93,c))/1.6}
};
// tłumiona sprężyna (stabilna dla dużych dt)
M.spring=function(o,target,f,z,dt){const w=TAU*f;const n=Math.max(1,Math.ceil(dt*w/.4));const h=dt/n;for(let i=0;i<n;i++){o.v+=(w*w*(target-o.x)-2*z*w*o.v)*h;o.x+=o.v*h}return o.x};
M.S=(x=0)=>({x,v:0});
M.follow=(a,b,rate,dt)=>a+(b-a)*(1-Math.exp(-rate*dt));
// teren: pochylenie + nierówności
M.Ground=class{constructor(){this.slope=0;this.rough=0}
 h(x,z){let y=Math.tan(this.slope)*z;if(this.rough>0){const r=this.rough;y+=r*(.045*Math.sin(x*1.9+z*1.1)+.04*Math.sin(z*2.6-x*.7+1.3)+.03*Math.sin(x*3.7+2.1)*Math.sin(z*3.1)+.02*Math.sin(z*5.3+x*4.1))}return y}
 n(x,z){const e=.04;return V.norm([this.h(x-e,z)-this.h(x+e,z),2*e,this.h(x,z-e)-this.h(x,z+e)])}
};
window.M=M;
})();
