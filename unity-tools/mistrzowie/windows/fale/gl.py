import moderngl,numpy as np
f32=np.float32
WSP='''#version 430
precision highp float;
uniform float T,WG;uniform vec3 Cam;uniform mat4 VP;
uniform sampler2D tS,tB,tM,tF,tD,tZ1,tZ2,tZ3,tP,tK,tN,tNiebo,tTab;
const float DX=.1,Z0=-8.,LX=128.;const vec2 SR=vec2(1280.,620.);
const vec3 L=normalize(vec3(-.58,.70,.16));
const vec3 SL=vec3(1.0,.93,.82)*3.05,AMB=vec3(.50,.60,.74)*.92;
vec2 uvS(vec2 p){return vec2(p.x/LX,(p.y-Z0)/62.);}
vec4 bs(sampler2D t,vec2 uv){vec2 s=vec2(textureSize(t,0)),p=uv*s-.5,f=fract(p);p-=f;vec2 f2=f*f,f3=f2*f;
 vec2 w0=(1.-3.*f+3.*f2-f3)/6.,w1=(4.-6.*f2+3.*f3)/6.,w3=f3/6.,w2=1.-w0-w1-w3,g0=w0+w1,g1=w2+w3,a=p-.5+w1/g0,b=p+1.5+w3/g1;a/=s;b/=s;
 return (textureLod(t,a,0.)*g0.x+textureLod(t,vec2(b.x,a.y),0.)*g1.x)*g0.y+(textureLod(t,vec2(a.x,b.y),0.)*g0.x+textureLod(t,b,0.)*g1.x)*g1.y;}
float otw(vec2 p){float q=0.,s=0.;float v=(p.y/.5+.5)/1024.;for(int m=0;m<8;m++){vec4 a=textureLod(tTab,vec2(v,(float(m)+.5)/8.),0.);q+=a.y*cos(a.x+a.z*T+a.w*p.x);}
 q/=SIGMA;return SIGMA*(exp(BETA*q)-exp(BETA*BETA*.5))/BETA;}
float poziom(vec2 p){float w=smoothstep(45.5,51.,p.y);float e=0.;if(w<1.)e=bs(tS,uvS(p)).x;if(w>0.)e=mix(e,otw(p),w);return e;}
float poziomS(vec2 p){float w=smoothstep(45.5,51.,p.y);return w>.5?otw(p):textureLod(tS,uvS(p),0.).x;}
float bed(vec2 p){return p.y>46.?-min(.05*p.y,9.):bs(tB,uvS(p)).x;}
float bedS(vec2 p){return p.y>46.?-min(.05*p.y,9.):textureLod(tB,uvS(p),0.).x;}
vec2 uvF(vec2 p){return vec2((p.x+43.)/86.,(p.y+5.)/50.);}
vec2 pianaS(vec2 p){vec2 u=uvF(p);vec2 g=smoothstep(vec2(0.),vec2(.02),u)*smoothstep(vec2(1.),vec2(.98),u);return bs(tF,u).xy*g.x*g.y;}
// zmarszczki: wysokosc, dwa nachylenia, wariancja nachylen
vec4 zm(vec2 p,float gl,float lod){float a=smoothstep(.02,1.1,gl);a=.10+.90*a;a*=smoothstep(0.,.10,gl);
 vec4 z1=textureLod(tZ1,p/27.,max(lod-log2(27./512.),0.)),z2=textureLod(tZ2,p.yx*vec2(-1.,1.)/7.3+.3,max(lod-log2(7.3/512.),0.)),z3=textureLod(tZ3,p/1.9+.1,max(lod-log2(1.9/512.),0.));
 float a2=a*.85,a3=.20+.45*a;a3*=smoothstep(0.,.05,gl);vec2 s2=vec2(z2.z,-z2.y);
 return vec4(z1.x*a+z2.x*a2,z1.yz*a+s2*a2+z3.yz*a3,(z1.w-dot(z1.yz,z1.yz))*a*a+(z2.w-dot(z2.yz,z2.yz))*a2*a2+(z3.w-dot(z3.yz,z3.yz))*a3*a3);}
vec4 off(vec2 p){return textureLod(tD,uvS(p),0.);}
vec2 wal(vec2 p){if(p.y>45.)return vec2(poziomS(p),0.);vec4 m=bs(tM,uvS(p));float s=smoothstep(.15,1.05,m.w);
 float n=textureLod(tN,vec2(p.x/2.7,p.y/2.7),0.).y*.10+textureLod(tN,vec2(p.x/.8,p.y/.8+T*.05),0.).x*.05;float prog=mix(.97,.50,s*s)+n;
 return vec2(m.z,m.w*smoothstep(prog-.10,prog+.16,m.x)*(.25+.75*s));}
// wypuklosc grubej piany na grzywie: kleby, ktore jada z woda i sie przewracaja
vec2 szarp(vec2 p,float y){vec2 q=vec2(p.x,p.y+y*2.2);vec4 a=textureLod(tN,q/5.1+T*vec2(0.,.03),0.),b=textureLod(tN,q/1.45,0.);return vec2(a.x*.30+b.y*.13,a.y*.16);}
float kl(vec2 q,float t,float s){return textureLod(tK,q/t,max(s+log2(1024./t),0.)).x;}
float kleby(vec2 p,vec4 d,float B,float s,float y){p.y+=y*1.6;vec2 a=p+d.zw,b=p+d.xy;vec2 t1=vec2(0.,T*.10),t2=vec2(0.,T*.06);
 float D=mix(kl(a+t1,4.6,s),kl(b+1.7+t1,4.6,s),WG),M=mix(kl(a.yx-t2,1.5,s),kl(b.yx+.9-t2,1.5,s),WG);
 float n=mix(textureLod(tN,a/7.5,0.).y,textureLod(tN,b/7.5+.2,0.).y,WG);
 return smoothstep(.05,.85,B)*max(.02+.17*(D-.42)*(1.+.30*n)*1.6+.05*(M-.45),-.02);}
'''
VS=WSP+'''layout(location=0)in vec2 a;out vec3 P;out float Gl;uniform float Kat;
void main(){vec2 p=Cam.xz+a.y*vec2(sin(a.x+Kat),cos(a.x+Kat));float e=poziom(p),b=bed(p),gl=max(e-b,0.);float lod=log2(max(.05,a.y*.0025));
 float y=e;if(gl>.004){y+=zm(p,gl,lod).x;if(p.y<44.&&p.y>-5.){vec2 wb=wal(p);wb.y=wal(p+szarp(p,e)).y;float B=wb.y;if(B>.03){float w=wb.x;y+=max(w-e,0.);y+=kleby(p,off(p),B,lod,w)*smoothstep(.02,1.1,gl)*.85;}}}
 P=vec3(p.x,y,p.y);Gl=gl;gl_Position=VP*vec4(P,1.);}'''
FG='''#version 430
in vec3 P;in float Gl;out vec4 o;void main(){o=vec4(P,Gl);}'''
FS=WSP+'''vec3 P;float Gl;out vec4 o;uniform float Px;uniform int Tryb;uniform sampler2D tG;uniform mat4 Inv;in vec2 v;
const float OBR=.150;vec3 niebo(vec3 r,float lod){r=normalize(r);return textureLod(tNiebo,vec2(atan(r.x,r.z)/6.2831853+.5+OBR,asin(clamp(r.y,0.,1.))/1.5707963),lod).rgb;}
vec3 ton(vec3 c){c*=.67;mat3 m=mat3(.59719,.07600,.02840,.35458,.90834,.13383,.04823,.01566,.83777),n=mat3(1.60475,-.10208,-.00327,-.53108,1.10813,-.07276,-.07367,-.00605,1.07602);
 c=m*c;c=(c*(c+.0245786)-.000090537)/(c*(.983729*c+.4329510)+.238081);c=clamp(n*c,0.,1.);c=pow(c,vec3(1./2.2));c=mix(c,c*c*(3.-2.*c),.80);float lu=dot(c,vec3(.25,.6,.15));return clamp(mix(vec3(lu),c,1.16),0.,1.);}
vec3 mgla(vec3 c,float s,vec3 V){vec3 h=niebo(vec3(-V.x,.012,-V.z),3.);return mix(c,h,1.-exp(-s*.00085));}
vec3 piasekA(vec2 p,float lod){float a=textureLod(tN,p/9.,0.).x*.5+textureLod(tN,p/2.3,max(lod-log2(2.3/512.),0.)).y*.35,g=textureLod(tN,p/.43,max(lod-log2(.43/512.),0.)).w;
 return vec3(.60,.50,.365)*(1.+.055*a+.075*g);}
float smuga(vec2 p,vec4 d,float F,float lod,float sz,vec2 ob){ // pokrycie piana: prog z tekstury, jedzie z pradem
 float l=max(lod-log2(sz/2048.),0.);float t1=textureLod(tP,(p+d.zw)/sz+ob,l).x,t2=textureLod(tP,(p+d.xy)/sz+ob+.43,l).x;float w=.15+.05*l;
 float c1=smoothstep(t1-w,t1+w,F),c2=smoothstep(t2-w,t2+w,F);return mix(c1,c2,WG);}
void main(){vec4 gb=texelFetch(tG,ivec2(gl_FragCoord.xy),0);if(gb.w<-.5){vec4 q=Inv*vec4(v,1.,1.);o=vec4(ton(niebo(normalize(q.xyz/q.w-Cam),0.)),1.);return;}P=gb.xyz;Gl=gb.w;vec3 E=Cam-P;float s=length(E);vec3 V=E/s;vec2 p=P.xz;float st=s*Px;float lod=log2(max(st,1e-4));float grz=max(V.y,.03);
 float lodn=log2(max(st/sqrt(grz),1e-4)); // slad piksela na wodzie, usredniony
 float e=max(.05,st*.7),gl=Gl;float bb=bed(p);
 float h0=poziom(p),hx=poziom(p+vec2(e,0.)),hz=poziom(p+vec2(0.,e)),hx1=poziom(p-vec2(e,0.)),hz1=poziom(p-vec2(0.,e));gl=max(h0-bb,0.);
 vec2 sG=vec2(hx-hx1,hz-hz1)/(2.*e);vec4 z=zm(p,gl,lodn);
 vec2 f=p.y<45.?pianaS(p):vec2(0.);vec2 wb=wal(p),sz=szarp(p,h0);wb.y=wal(p+sz).y;f=mix(f,pianaS(p+sz),step(p.y,45.));float gbk=bs(tM,uvS(p)).x;f.y=max(f.y*.35*smoothstep(.55,.95,gbk),wb.y);f.x*=mix(1.,smoothstep(.45,.95,gbk)*.75+.25,smoothstep(.10,.30,length(sG)));vec4 d=off(p);float yw=f.y>.03?max(wb.x,h0):h0;f.x=max(f.x,f.y*1.25);
 float mok=p.y<46.?textureLod(tM,uvS(p),0.).y:1.;
 // --- piasek ---
 float bx=bed(p+vec2(.1,0.))-bed(p-vec2(.1,0.)),bz=bed(p+vec2(0.,.1))-bed(p-vec2(0.,.1));
 vec3 Nb=normalize(vec3(-bx/.2,1.,-bz/.2));float gr=smoothstep(.02,1.,mok);
 vec2 zi=(textureLod(tN,p/.31,max(lod-log2(.31/512.),0.)).wy)*.10*(1.-.85*gr);Nb=normalize(Nb+vec3(zi.x,0.,zi.y));
 vec3 pa=piasekA(p,lod);pa*=1.12;pa=mix(pa,pa*vec3(.62,.60,.57),gr);
 vec3 cP=pa*(SL*max(dot(Nb,L),0.)+AMB)*.318*1.9;
 {float F=.02+.98*pow(1.-max(dot(Nb,V),0.),5.);vec3 r=reflect(-V,Nb);r.y=abs(r.y);cP=mix(cP,niebo(r,3.),F*gr*.75);}
 float woda=smoothstep(.003,.016,gl);vec3 col=cP;
 if(woda>0.){
  vec2 sl=sG+z.yz;float war=clamp(z.w+.0008+.012*smoothstep(.18,.45,length(sG)),0.,.12);
  vec3 N=normalize(vec3(-sl.x,1.,-sl.y));vec3 Ng=normalize(vec3(-sG.x-z.y*.35,1.,-sG.y-z.z*.35));
  float nv0=dot(N,V),plam=textureLod(tN,p/vec2(95.,34.)+T*.002,0.).x;war*=clamp(1.+.45*plam,.4,2.);float szor=sqrt(war*2.),aa=.05+szor*.9;float nvf=.5*(nv0+sqrt(nv0*nv0+aa*aa));float nv=max(nvf,.02);
  // --- swiatlo w wodzie: marsz po promieniu zalamanym ---
  vec3 R=refract(-V,Ng,.752);if(dot(R,R)<.1)R=normalize(-V-vec3(0.,.4,0.));vec3 Ls=refract(-L,vec3(0.,1.,0.),.752);Ls=-Ls;
  float brud=p.y<45.?clamp(f.y*.9+f.x*.10,0.,1.):0.;float plyt=smoothstep(9.,0.,p.y);
  vec3 sa=vec3(.30,.050,.095),ss=vec3(.190,.290,.205)+smoothstep(14.,3.,p.y)*vec3(.10,.17,.09)+brud*vec3(.55,.66,.62)+plyt*vec3(.045,.05,.03);ss*=mix(vec3(1.),vec3(.45,.42,.62),smoothstep(26.,75.,p.y));vec3 stt=sa+ss;
  vec3 Lw=vec3(0.),Tr=vec3(1.);float t=0.,tk=min(gl/max(-R.y,.12)*1.6+1.0,14.);const int M=12;bool kon=false;float dt=tk/float(M);
  vec3 q0=vec3(P.x,h0,P.z);
  for(int i=0;i<M;i++){float u=(float(i)+.5)*dt;vec3 q=q0+R*u;float hh=s<24.?wal(q.xz).x:poziomS(q.xz),b2=s<24.?bed(q.xz):bedS(q.xz);
   if(q.y>hh+.02&&i>0&&dt*float(i)>.10){Lw+=Tr*mix(vec3(.30,.62,.46),niebo(vec3(R.x,abs(R.y)+.25,R.z),5.),smoothstep(.8,2.5,u)*.0+.18);kon=true;break;}
   if(q.y<b2){float cof=clamp((b2-q.y)/max(-R.y*dt,1e-3),0.,1.);vec3 q2=q+R*(-cof*dt);{float tb=(q0.y+(-bed(q2.xz)))/max(-R.y,.05);tb=clamp(tb,float(i)*dt-dt,float(i)*dt+2.*dt);Tr*=exp(-stt*(tb-float(i)*dt));q2=q0+R*tb;}
     float g2=max(wal(q2.xz).x-bed(q2.xz),0.);float mk=max(-log2(1./(1.+s*.05)),0.)*0.;vec2 cq=q2.xz+Ls.xz/Ls.y*g2;
     float k1=textureLod(tZ2,cq.yx*vec2(-1.,1.)/7.3+.3,max(lodn+4.,0.)).x,ka;
     float lz=max(lodn-log2(3.7/512.),.6);vec2 ca=cq/3.7+.1,cb=mat2(.8,.6,-.6,.8)*cq/5.9+.4,eb=vec2(.0075,.0);
     float d1=textureLod(tZ3,ca+eb.xy,lz).y-textureLod(tZ3,ca-eb.xy,lz).y+textureLod(tZ3,ca+eb.yx,lz).z-textureLod(tZ3,ca-eb.yx,lz).z,d2=textureLod(tZ3,cb+eb.xy,lz).y-textureLod(tZ3,cb-eb.xy,lz).y+textureLod(tZ3,cb+eb.yx,lz).z-textureLod(tZ3,cb-eb.yx,lz).z;
     ka=clamp(1.-(d1+d2)*1.1*smoothstep(.02,.4,g2)*exp(-g2*1.6),.75,1.8);
     vec3 sun=SL*Ls.y*exp(-stt*g2/Ls.y)*.92*ka,am=AMB*exp(-stt*g2*1.1);vec3 a=piasekA(q2.xz,lodn)*mix(vec3(.72,.70,.66),vec3(.90,.95,.84),smoothstep(.01,.30,g2));
     Lw+=Tr*a*(sun+am)*.318*1.9;kon=true;break;}
   vec2 sq=q.xz+Ls.xz/Ls.y*max(hh-q.y,0.);float gs=max(poziomS(sq)-q.y,0.)/Ls.y;
   vec3 J=SL*exp(-(sa+ss*.35)*gs)*.150+AMB*exp(-(sa+ss*.3)*max(hh-q.y,0.)*1.2)*.225;
   vec3 dT=exp(-stt*dt);Lw+=Tr*ss/stt*(1.-dT)*J*2.1;Tr*=dT;}
  if(!kon)Lw+=Tr*vec3(.018,.105,.115)*(SL.g*.55+.4);
  // --- odbicie nieba ---
  float Fr=.02+.98*pow(1.-min(nvf,1.),5.);Fr*=mix(1.,.80,smoothstep(.02,.12,szor));vec3 r=reflect(-V,N);float up=r.y,dolem=smoothstep(.06,-.40,up),am=.05+szor*.7;r.y=.5*(up+sqrt(up*up+am*am))+szor*1.1;
  vec3 od=niebo(r,clamp(1.5+szor*18.,1.5,6.));od=mix(od,Lw*.9,dolem);
  col=mix(Lw,od,clamp(Fr,0.,1.));
  // --- blask slonca ---
  vec3 H=normalize(L+V);float nh=max(dot(N,H),0.),al=max(war*2.,.0011);float c2h=nh*nh;float D=exp(-(1.-c2h)/(c2h*al))/(3.14159*al*c2h*c2h);
  float Fh=.02+.98*pow(1.-max(dot(H,V),0.),5.);col+=SL*min(D*Fh/(4.*max(nv,.12))*max(dot(N,L),0.),9.)*.55*(1.-clamp(f.x,0.,1.)*.8);
  // --- piana ---
  float Fg=clamp(f.x*.92,0.,1.25);float dal=smoothstep(1.,4.5,lodn+8.);
  float c=smuga(p,d,Fg*1.02-.03,lodn,3.7,vec2(0.)) ;float c2=smuga(p.yx*vec2(1.,-1.),d.yxwz*vec4(1.,-1.,1.,-1.),Fg*1.05-.02,lodn,1.45,vec2(.2,.6));
  c=clamp(c*(.35+.75*c2)+.0,0.,1.);c*=smoothstep(.02,.16,f.x);
  float gr2=smoothstep(.06,.75,f.y);float tpg=mix(textureLod(tP,(p+vec2(0.,yw*1.1)+d.zw)/2.3+.7,max(lodn-log2(2.3/2048.),0.)).x,textureLod(tP,(p+vec2(0.,yw*1.1)+d.xy)/2.3+.21,max(lodn-log2(2.3/2048.),0.)).x,WG);c=max(c*(1.-.5*gr2),smoothstep(tpg-.30,tpg+.30,gr2*1.45-.12)*smoothstep(.05,.35,gr2));
  // brzeg wody: cienka linia piany
  float gg=length(vec2(poziom(p+vec2(.1,0.))-bed(p+vec2(.1,0.))-gl,poziom(p+vec2(0.,.1))-bed(p+vec2(0.,.1))-gl))*10.;
  float lin=(1.-smoothstep(.010,.060,gl))*smoothstep(.003,.010,gl)*smoothstep(.02,.09,gg)*smoothstep(-.5,.9,textureLod(tN,p/1.1,0.).y+2.2*f.x);c=max(c,lin*.8);
  if(c>.003){
   float eg=max(.022,st*.9);float B=f.y;vec4 dx=off(p+vec2(eg,0.)),dz=off(p+vec2(0.,eg));float ll=log2(eg*.7),hk=smoothstep(.02,1.1,gl);
   float k0=kleby(p,d,B,ll,yw),yx=max(wal(p+vec2(eg,0.)).x,poziom(p+vec2(eg,0.))),yz=max(wal(p+vec2(0.,eg)).x,poziom(p+vec2(0.,eg))),kx=kleby(p+vec2(eg,0.),dx,B,ll,yx),kz=kleby(p+vec2(0.,eg),dz,B,ll,yz);vec2 sW=clamp(vec2(yx-yw,yz-yw)/eg,-2.5,2.5);
   float l3=max(lodn-log2(3.7/2048.),1.);vec2 pw=p+vec2(0.,yw*1.25);vec2 u1=(pw+d.zw)/3.7,u2=(pw+d.xy)/3.7+.43;float dd=exp2(l3)/2048.;
   #define TP(o) mix(textureLod(tP,u1+o,l3).x,textureLod(tP,u2+o,l3).x,WG)
   float kd=max(st*1.2,.006);vec2 kq=vec2(pw+mix(d.zw,d.xy,step(.5,WG)))/.62;float ld=max(log2(max(st,1e-4))-log2(.62/1024.),0.);float q0k=textureLod(tK,kq,ld).x,qx=textureLod(tK,kq+vec2(kd/.62,0.),ld).x,qz=textureLod(tK,kq+vec2(0.,kd/.62),ld).x;vec2 dk=vec2(qx-q0k,qz-q0k)*.013/kd*smoothstep(.25,.8,B);float m0=TP(vec2(0.)),mx=TP(vec2(dd,0.)),mz=TP(vec2(0.,dd));float ws=.0035/(dd*3.7);
   vec3 Nf=normalize(vec3(-sW.x*.8-clamp((kx-k0)/eg,-3.,3.)*.50*hk+(mx-m0)*ws-dk.x,1.,-sW.y*.8-clamp((kz-k0)/eg,-3.,3.)*.50*hk+(mz-m0)*ws-dk.y));
   float dif=clamp((dot(Nf,L)+.75)/1.75,0.,1.);
   // cien od grzywy
   float cie=1.;float y0=P.y+.03;for(int i=1;i<=6;i++){float u=.11*float(i)*float(i)*.45+.04;vec2 q=p+L.xz*u;float hh=poziomS(q)+smoothstep(.05,.9,textureLod(tF,uvF(q),0.).y)*.16;cie=min(cie,1.-clamp((hh-y0-L.y*u-.03)/(.20+u*.30),0.,1.));}
   float gB=smoothstep(.2,.8,B);float wys=clamp((yw-textureLod(tS,uvS(p-vec2(0.,1.4)),0.).x)/.55,0.,1.);float wn=clamp(1.+gB*(-.26+wys*.24+k0*.9+(q0k-.5)*.42)-(m0-.45)*.14*smoothstep(.3,1.,f.x),.55,1.15);
   vec3 bi=vec3(.93,.95,.945)*(SL*dif*mix(.46,1.,cie)*1.02+AMB*(.75+.25*Nf.y)*1.45+SL*vec3(.24,.27,.25))*.318*wn;
   bi*=1.30*mix(vec3(.74,.88,.95),vec3(1.),smoothstep(.55,.9,wn));float gest=mix(.55,.97,smoothstep(.2,1.1,f.y+f.x*.6));
   col=mix(col,bi,clamp(c*gest,0.,1.));}
  col=mix(cP,col,woda);}
 col=mgla(col,s,V);if(Tryb==1)col=vec3(Gl);o=vec4(ton(col),1.);}'''
VN='''#version 430
in vec2 a;out vec2 v;void main(){v=a;gl_Position=vec4(a,.999999,1.);}'''
VK=WSP+'''layout(location=0)in vec4 a;layout(location=1)in vec4 b;out float va;out vec2 kier;uniform float Sk;
void main(){vec3 p=a.xyz;vec4 c=VP*vec4(p,1.);gl_Position=c;float r=b.z*1.0,px=Sk*r/max(c.w,.1);float d=max(px*2.,2.2);va=clamp(px*2./d,0.,1.);va=va*va*.55*(1.-.6*smoothstep(3.,9.,px))*smoothstep(1.55,1.1,b.w);if(b.z>.05)va=.055*smoothstep(0.,.25,b.w)*smoothstep(2.5,9.,c.w)*smoothstep(0.,.4,c.w-.6);gl_PointSize=min(d,240.);}'''
FK='''#version 430
in float va;out vec4 o;void main(){float r=length(gl_PointCoord-.5)*2.;float a=va*smoothstep(1.,.35,r);o=vec4(vec3(.93,.95,.95)*a,a);}'''
# niebo: panorama z chmurami liczonymi w objetosci
FC='''#version 430
in vec2 v;out vec4 o;const vec3 L=normalize(vec3(-.58,.70,.16));uniform sampler2D tN;
float h1(vec3 p){p=fract(p*.3183099+.1);p*=17.;return fract(p.x*p.y*p.z*(p.x+p.y+p.z));}
float n3(vec3 x){vec3 p=floor(x),f=fract(x);f=f*f*f*(f*(f*6.-15.)+10.);return mix(mix(mix(h1(p),h1(p+vec3(1,0,0)),f.x),mix(h1(p+vec3(0,1,0)),h1(p+vec3(1,1,0)),f.x),f.y),mix(mix(h1(p+vec3(0,0,1)),h1(p+vec3(1,0,1)),f.x),mix(h1(p+vec3(0,1,1)),h1(p+vec3(1,1,1)),f.x),f.y),f.z);}
float fb(vec3 p){float a=.5,s=0.;for(int i=0;i<6;i++){s+=a*n3(p);p=p*2.03+vec3(7.1,3.3,5.7);a*=.5;}return s;}
float ges(vec3 p){float h=(p.y-1.05)/1.5;if(h<0.||h>1.)return 0.;float pok=fb(vec3(p.x*.20+3.,.0,p.z*.20+11.))*.75+fb(vec3(p.x*.55,1.,p.z*.55))*.25;float k=smoothstep(.585,.74,pok);
 float d=k*smoothstep(0.,.10,h)*smoothstep(1.,.25,h/max(k,.05))-(.62*(1.-fb(p*2.3))+.0)*.62;return clamp(d*3.2,0.,1.);}
void main(){float az=v.x*3.14159265,el=(v.y*.5+.5)*1.5707963;vec3 r=vec3(sin(az)*cos(el),sin(el),cos(az)*cos(el));
 float mu=max(dot(r,L),0.);float h=max(r.y,0.);
 vec3 c=mix(vec3(.62,.71,.80),vec3(.13,.31,.66),1.-exp(-h*3.6))*1.45;c+=vec3(1.,.90,.75)*(.42*pow(mu,9.)+.9*pow(mu,90.));
 float cir=fb(vec3(r.x/(h+.18)*1.1,3.,r.z/(h+.18)*2.6));c=mix(c,vec3(1.25,1.24,1.26),smoothstep(.50,.82,cir)*.42*smoothstep(.05,.3,h));
 float t0=1.05/max(r.y+.018,.018),t1=2.55/max(r.y+.018,.018);if(t0<70.){float dt=(t1-t0)/110.;dt=min(dt,.10);float Tr=1.;vec3 S=vec3(0.);float t=t0;
  for(int i=0;i<340&&t<t1&&Tr>.01;i++){vec3 p=r*t+vec3(0.,.018*t,0.);float d=ges(p);if(d>.002){float od=0.;for(int k=1;k<=6;k++){float q=.07*float(k)*float(k)*.55;od+=ges(p+L*q)*.07*float(k)*1.1;}
    float hh=clamp((p.y-1.05)/1.5,0.,1.);float pr=.35+.65*(1.-exp(-d*6.));vec3 l=vec3(1.,.95,.88)*2.6*(exp(-od*9.)*.72+exp(-od*2.2)*.28)*pr+mix(vec3(.52,.53,.63),vec3(.72,.80,.96),hh)*.72;
    float a=1.-exp(-d*dt*11.);float mg=exp(-t*.030);S+=Tr*a*mix(vec3(.80,.84,.92)*1.18,l,mg);Tr*=1.-a;}t+=dt;}
  c=c*Tr+S;}
 c=mix(c,vec3(.80,.86,.93)*1.12,exp(-h*22.)*.55);o=vec4(c,1.);}'''
