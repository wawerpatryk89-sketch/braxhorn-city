// Mimika dla każdej postaci: mruga, mówi, śmieje się, płacze (łzy spływają), złości się, dziwi, czuje ból.
// Twarz liczona jest w układzie twarzy: środek między oczami = (0,0), rozstaw oczu = 1. Te same wzory są w paczce dla Unity.
(function(){
const T=THREE,Tw=window.Twarz={};
const LW=256,RX=2,KW=3.8,PY=-.62; // tablica krzywych obejmuje x od -2 do 2; zdjęcie twarzy ma bok KW i środek na wysokości PY
// ---------- wzory wspólne dla wierzchołków i pikseli ----------
const WSP=`
uniform sampler2D uL;uniform vec3 uO;uniform float uD,uTyp;uniform vec4 uA1,uA2,uA3,uA4,uS2,uM,uC,uE;
vec4 lut(float x,float r){return texture2D(uL,vec2(clamp(x,-1.99,1.99)/4.+.5,(r+.5)/2.));}
// przesunięcie skóry: p = miejsce w spokojnej twarzy, g = 1 strona górnej wargi, 0 dolnej
vec3 ruchSkory(vec3 p,float g){
 vec3 d=vec3(0.);vec4 e=lut(p.x,0.),u=lut(p.x,1.);float dx=p.x-uM.x,sx=dx<0.?-1.:1.,ax=abs(dx),mx=ax/uM.y,lx=abs(p.x);
 float by=p.y-e.b,wb=(by>0.?exp(-by*by*(uS2.z>.5?26.:6.)):exp(-by*by*40.))*(1.-.9*uS2.y)*(uTyp<.5?1.-smoothstep(.16,.34,p.z)*step(.0,by):1.),wi=exp(-(lx-.2)*(lx-.2)*14.),wo=exp(-(lx-.8)*(lx-.8)*8.5);
 d.y+=wb*(uA2.x*.14*wi+uA2.z*.12*wo-uA2.y*(.11*wi+.035*wo));d.x-=(p.x<0.?-1.:1.)*wb*wi*uA2.y*.05;
 float sm=.5*(u.g+u.b),dy=p.y-sm,po=exp(-(mx-1.)*(mx-1.)*1.9),hx=mx<1.?mx:po,vy=mx<1.?mx*mx:po,fy=exp(-dy*dy*(dy>0.?5.:9.))*(1.-uS2.y*smoothstep(-.72,-.5,p.y));
 d.x+=sx*hx*fy*(uA1.y*.13-uA1.w*.24+uA1.z*.02-uA1.x*.05)*min(1.,uM.y/.42);d.y+=vy*fy*(uA1.y*.15-uA1.z*.14);
 d.z+=fy*exp(-mx*mx*1.1)*(uA1.w*.11-uA1.y*.04);
 float c=exp(-(lx-.64)*(lx-.64)*10.-(p.y+.62)*(p.y+.62)*10.);c*=1.-.92*uS2.y;d.y+=c*(.06*uA1.y+.09*uA2.w);d.z+=c*(.06*uA1.y+.07*uA2.w);
 float q=max(0.,1.-mx*mx),pr=pow(q,.6);
 if(g>.5){float k=1.-smoothstep(0.,max(.08,uM.w-sm),dy);d.y+=pr*k*(uA4.x*.15-uA4.z*(u.g-u.b)*.5);}
 else{float k=1.-smoothstep(0.,.3,-dy);d.y+=pr*k*(uA4.z*(u.g-u.b)*.5-uA4.y*.11);}
 if(uA1.x>.001){float t=clamp((uE.w-p.z)/max(.1,uE.w-uC.z),0.,1.),yl=mix(uM.z,uC.y,t),w;
  if(mx<1.)w=g>.5?0.:mix(pow(q,.4),1.,smoothstep(0.,.34,sm-p.y));else w=smoothstep(0.,.34+.35*t,yl-p.y);
  w*=smoothstep(uC.x-.8,uC.x-.08,p.y)*smoothstep(uC.z-.1,uC.z+.5,p.z);float a=uA1.x*uC.w*w,cs=cos(a),sn=sin(a);vec2 r=p.yz-uC.yz;d.yz+=vec2(r.x*cs-r.y*sn,r.y*cs+r.x*sn)-r;}
 return d;}
`;
const VERT=`
varying vec3 vF,vF0,vN0,vTx,vTy;
`+WSP;
const VERT2=`
vec3 transformed=vec3(position);vF0=(position-uO)/uD;vN0=normal;vF=vF0;
if(abs(vF0.x)<1.9&&vF0.y<1.3&&vF0.y>-3.&&vF0.z>-1.6){vec4 q0=lut(vF0.x,1.);vec3 dd=ruchSkory(vF0,vF0.y>.5*(q0.g+q0.b)?1.:0.);dd*=smoothstep(1.9,1.5,abs(vF0.x));vF+=dd;transformed+=dd*uD;}
`;
const FRAG=`
uniform sampler2D uP;uniform float uCz;uniform vec4 uS1;varying vec3 vF,vF0,vN0;
`+WSP+`
vec3 odwroc(vec3 f,vec3 s,float g){for(int i=0;i<8;i++)s+=(f-s-ruchSkory(s,g))*.5;return s;}
vec3 zdj(vec2 p){vec3 c=texture2D(uP,(p-vec2(0.,${PY.toFixed(2)}))/${KW.toFixed(1)}+.5,-.6).rgb;return c*c;}
float los(float n){return fract(sin(n*91.7)*43758.5);}
// przerwy między zębami; dol = zęby dolne
float zab(float x,float y,float dol){float ax=abs(x),n,w;if(dol>.5){w=.078;n=abs(fract(ax/w+.5)-.5)*w;n=w*.5-n;n=min(n,w*.5);n=abs(abs(fract(ax/w)-.5)*w-w*.5);}else{float a=ax<.125?0.:ax<.215?.125:ax<.31?.215:.31+floor((ax-.31)/.085)*.085;w=ax<.125?.125:ax<.215?.09:ax<.31?.095:.085;n=min(ax-a,a+w-ax);if(ax<.06)n=min(n,ax);}
 return 1.-.42*smoothstep(.011,.0,n);}
float kraw(float x){float ax=abs(x),a=ax<.125?.0625:ax<.215?.17:ax<.31?.262:.31+floor((ax-.31)/.085)*.085+.0425,w=ax<.125?.0625:ax<.215?.045:.045,t=(ax-a)/w;return .016*t*t*t*t+(ax>.125&&ax<.215?.010:0.)+(ax>.262&&ax<.31?.006:0.);}
vec3 wnetrze(vec2 s,vec2 j,float otw,float pod,float nad){ // s: miejsce względem czaszki, j: względem żuchwy, pod: ile pod górną wargą, nad: ile nad dolną
 vec4 us=lut(s.x,1.),uj=lut(j.x,1.);float cs=.5*(us.g+us.b),cj=.5*(uj.g+uj.b),x=s.x-uM.x,hw=uM.y,xr=x/hw,ys=s.y-cs,yj=j.y-cj,xj=j.x-uM.x;
 float cien=clamp(1.-.86*xr*xr,.10,1.),cg=.42+.58*smoothstep(.0,.085,pod),cd=.5+.5*smoothstep(0.,.05,nad);vec3 c=vec3(.040,.010,.010)*(.3+.7*cien);
 float jx=xj/(hw*.74),jy=(yj+.05)/(.06+.30*uA1.x),jz=1.-jx*jx-jy*jy;if(jz>0.)c=mix(c,vec3(.25,.070,.072)*(.35+.65*sqrt(jz))*(1.-.22*exp(-jx*jx*80.))*(.4+.6*cien),smoothstep(0.,.2,jz));
 if(uTyp<.5||uTyp>2.5){
  float luk=(.045+.12*uA1.y)*xr*xr,gy=-.030-.024*max(uA1.y,uA4.x*.6)+luk+kraw(x);
  float dy=-.005-.06*xr*xr,td=smoothstep(dy+.008,dy-.008,yj)*smoothstep(1.,.9,abs(xj)/(hw*.9));c=mix(c,vec3(.40,.35,.27)*zab(xj,yj,1.)*(.25+.55*cien)*cd,td);
  float t=smoothstep(gy-.007,gy+.007,ys);vec3 z=vec3(.57,.515,.415)*zab(x,ys,0.)*(.20+.80*cien)*cg*mix(.90,1.,smoothstep(.0,.05,ys-gy));float dz=.118+luk-.012*cos(x*50.);z=mix(z,vec3(.30,.085,.080)*(.3+.7*cien)*cg,smoothstep(dz-.006,dz+.014,ys));c=mix(c,z,t);
  if(uTyp>2.5){float kx=.055*(1.-clamp((gy-ys)/.20,0.,1.))-abs(abs(x)-hw*.60);c=mix(c,vec3(.52,.45,.33)*(.7+.3*smoothstep(0.,.03,kx)),smoothstep(0.,.014,kx)*step(ys,gy+.03)*step(gy-.20,ys));}
 }else if(uTyp<1.5){
  float ax=abs(x),in1=smoothstep(.0,.012,ys+.045)*step(ax,hw*.40);c=mix(c,vec3(.50,.45,.35)*zab(x*1.5,ys,1.)*cg,in1);
  float kd=.050*(1.-clamp(yj/.20,0.,1.))-abs(abs(xj)-hw*.42);c=mix(c,vec3(.50,.44,.34)*(.65+.35*smoothstep(0.,.03,kd)),smoothstep(0.,.014,kd)*step(-.06,yj)*step(yj,.20));
  float kl=.058*(1.-clamp((-ys)/.25,0.,1.))-abs(ax-hw*.55);c=mix(c,vec3(.56,.50,.39)*(.65+.35*smoothstep(0.,.03,kl))*cg,smoothstep(0.,.014,kl)*step(ys,.05)*step(-.25,ys));
 }else{float td=smoothstep(.055,.04,yj)*step(abs(xj),hw*.7);c=mix(c,vec3(.44,.39,.29)*zab(xj,yj,1.)*(.3+.6*cien)*cd,td);}
 return c*(.55+.45*smoothstep(0.,.07,otw));}
float mokro=0.,jama=0.,oko=0.;vec2 wgr=vec2(0.);varying vec3 vTx,vTy;
`;
// zamiast zwykłego odczytu koloru skóry
const MAPA=`
#ifdef USE_MAP
vec4 sampledDiffuseColor=texture2D(map,vUv,-1.6);
if(uCz>0.&&abs(vF0.x)<1.9&&vF0.y<1.3&&vF0.y>-3.&&vF0.z>-1.){
 float nz=smoothstep(.1,.4,vN0.z),mx=abs(vF0.x-uM.x)/uM.y,ust=smoothstep(1.55,1.2,mx)*smoothstep(uM.w+.02,uM.w-.06,vF0.y)*smoothstep(uC.x-.1,uC.x+.12,vF0.y);
 vec2 oa=(vF0.xy-vec2(uE.x,uE.z))/vec2(.47,.40),ob=(vF0.xy-vec2(uE.y,uE.z))/vec2(.47,.40);float okm=max(smoothstep(1.,.72,length(oa)),smoothstep(1.,.72,length(ob)))*(1.-uS2.w),M=max(ust,okm)*nz;
 vec3 s=vF0;vec3 kol=sampledDiffuseColor.rgb;
 if(ust*nz>.003){vec3 a=odwroc(vF,vF0,1.),b=odwroc(vF,vF0,0.);vec4 ua=lut(a.x,1.),ub=lut(b.x,1.);float aa=max(.008,fwidth(vF.y)*.9),otw=b.y-a.y-(.5*(ua.g+ua.b)-.5*(ub.g+ub.b))*0.;
  float g=smoothstep(-aa,aa,ua.g-a.y)*smoothstep(-aa,aa,b.y-ub.b)*step(abs(a.x-uM.x),uM.y*1.02);float dz=ua.g-ua.b;
  bool gora=a.y>=.5*(ua.g+ua.b)||b.y>.5*(ub.g+ub.b);s=gora?a:b;kol=zdj(s.xy);float og=smoothstep(.006,.03,otw);
  if(g>.0&&og>0.){vec3 w=wnetrze(vF.xy,b.xy,otw,ua.g-a.y,b.y-ub.b);if(dz>.03){vec4 uf=lut(vF.x,1.);float zs=smoothstep(uf.b+.0,uf.b+.03,vF.y)*smoothstep(uf.g+.03,uf.g,vF.y);w=mix(w,zdj(vF.xy),zs);}kol=mix(kol,w,g*og);jama=g*og;}
  else if(dz>.03&&og<=0.)kol=zdj(s.xy);}
 if(okm*nz>.003){vec4 e=lut(s.x,0.);float h=e.r-e.g,bl=s.x<0.?uA3.x:uA3.y;if(h>.004){float yU=e.r,yL=e.g,yB=min(e.b-.02,yU+.30);yB=uS2.y>.5?yU+.10:max(yB,yU+.06);
   float hz=smoothstep(.0,.05,h),E=mix(yU,yL-.014*hz,bl)+uA3.w*.045*smoothstep(0.,.1,h)*(1.-bl),F=yL+uA3.z*h*.42*(1.-bl)-bl*.020*hz,se=s.y,yC=yL-(uS2.y>.5?.12:.26);
   if(E<F+.004)E=F+.004;
   if(s.y>E&&s.y<yB){float t=(s.y-E)/(yB-E);s.y=yU+.006*bl+t*(yB-yU-.006*bl);}
   else if(s.y<F&&s.y>yC){float t=(F-s.y)/(F-yC);s.y=yL-.004-t*(yL-.004-yC);}
   else if(s.y<=E&&s.y>=F){oko=smoothstep(.0,.03,h);}
   kol=zdj(s.xy);kol*=1.-.55*bl*hz*exp(-pow((se-E-.004)/.011,2.));if(oko>0.){kol*=mix(1.,.62,smoothstep(.07,0.,E-vF0.y)*clamp(bl*1.5+uA3.z*.6,0.,1.));float sz=dot(kol,vec3(.33));kol=mix(kol,kol*vec3(1.12,.80,.78),uS1.y*smoothstep(.06,.25,sz));}
   float ry=min(abs(s.y-yU),abs(s.y-yL));kol*=mix(vec3(1.),vec3(1.06,.80,.78),uS1.y*.8*smoothstep(.13,.0,ry)*(1.-oko));
  }else if(ust*nz<=.003)kol=zdj(s.xy);}
 // zmarszczki i rumieniec, w miejscu skóry
 if(uTyp<.5||uTyp>2.5){float lx=abs(s.x),z=0.;vec4 e=lut(s.x,0.);
  vec2 n0=vec2(.27,uM.w+.16),n1=vec2(uM.y+.17,uM.z-.02),nn=n1-n0;float t=clamp(dot(vec2(lx-abs(uM.x)*0.,s.y)-n0,nn)/dot(nn,nn),0.,1.),bd=distance(vec2(lx,s.y),n0+nn*t+vec2(.05*sin(t*3.14),0.));z+=.30*max(uA1.y,uA4.x*.6)*smoothstep(.06,0.,bd)*(1.-.5*t);
  float py=s.y-e.b;z+=.34*uA2.y*smoothstep(.030,0.,abs(lx-.105-.05*py))*smoothstep(-.12,.02,py)*smoothstep(.34,.1,py);
  float cz=max(uA2.x,uA2.z);z+=.22*cz*smoothstep(.10,.16,py)*smoothstep(.60,.40,py)*smoothstep(.85,.5,lx)*smoothstep(.55,1.,cos((py+.03*cos(s.x*3.))*48.));
  vec2 kk=vec2(lx-(.5+uS2.x),s.y);float an=atan(kk.y,kk.x);z+=.24*uA3.z*max(uA1.y,.4)*smoothstep(.04,.09,length(kk))*smoothstep(.26,.14,length(kk))*step(0.,kk.x)*smoothstep(.55,1.,cos(an*9.));
  kol*=1.-z*(1.-oko)*(1.-jama);
  float ru=uS1.z*(exp(-(lx-.55)*(lx-.55)*9.-(s.y+.62)*(s.y+.62)*9.)*.7+exp(-s.x*s.x*22.-(s.y+.66)*(s.y+.66)*16.));kol*=mix(vec3(1.),vec3(1.10,.80,.78),clamp(ru,0.,1.)*(1.-oko)*(1.-jama));}
 sampledDiffuseColor.rgb=mix(sampledDiffuseColor.rgb,kol,max(M,0.));
 if(M<.999&&(uTyp<.5||uTyp>2.5)){}
 // łzy: mokry ślad i krople, trzymają się skóry
 float pn=smoothstep(.22,.48,vN0.z);if(uS1.x>.001&&jama<.5&&pn>0.){for(int k=0;k<4;k++){float fk=float(k),sg=k<2?-1.:1.,w=mod(fk,2.),ox=k<2?uE.x:uE.y,x0=ox+sg*(w<.5?-.13:.07);vec4 e0=lut(x0,0.);float y0=uS2.w>.5?-.52:e0.g+.012,dl=y0-s.y;if(dl<-.05||dl>1.8||s.y<uC.x-.02||s.z<uE.w-.75)continue;
   float sc=x0+sg*((w<.5?.05:.10)*smoothstep(0.,.9,dl)-.05*smoothstep(.9,1.7,dl))+.012*sin(s.y*7.+fk*2.1)+.005*sin(s.y*19.+fk),ddx=s.x-sc,kon=uS1.x*2.1-(w<.5?0.:.35)-los(fk)*.15;
   float sl=smoothstep(kon,kon-.14,dl)*smoothstep(-.02,.04,dl),sze=.027+.006*sin(s.y*11.+fk*3.),r=ddx/sze,m=exp(-r*r)*sl;mokro=max(mokro,m*.9);wgr.x-=2.*r*m*.34;
   for(int q=0;q<2;q++){float f=fract(uS1.w*(.15+.05*los(fk+7.))+float(q)*.5+los(fk*3.+1.)),yd=1.74*pow(f,1.7);if(yd>kon+.05)continue;float R=.050*smoothstep(0.,.07,f)*(1.-.35*smoothstep(.93,1.,f));vec2 v=vec2(ddx,-(dl-yd));v.y*=v.y>0.?.52:1.;float rr=length(v)/max(R,.001);if(rr<1.){float kr=smoothstep(1.,.82,rr);wgr+=v/max(R,.001)*1.15*kr;mokro=max(mokro,kr);sampledDiffuseColor.rgb*=1.+pn*kr*(.30*(dl-yd)/max(R,.001)-.06);}}}
  vec4 e=lut(s.x,0.);float h=e.r-e.g;if(h>.02&&okm>0.){float wl=smoothstep(.03,.0,abs(s.y-e.g-.012))*uS1.x;mokro=max(mokro,wl);wgr.y-=(s.y-e.g-.012)/.03*wl;}
  mokro*=pn;wgr*=pn;sampledDiffuseColor.rgb*=1.-.16*mokro;}
}
diffuseColor*=sampledDiffuseColor;
#endif
`;
const NORM=T.ShaderChunk.normal_fragment_maps+`
#ifdef USE_MAP
if(jama>0.)normal=normalize(mix(normal,normalize(vNormal),jama));
if(mokro>0.)normal=normalize(normal+normalize(vTx)*wgr.x+normalize(vTy)*wgr.y);
#endif
`;
const SZOR=T.ShaderChunk.roughnessmap_fragment+`
#ifdef USE_MAP
roughnessFactor=mix(roughnessFactor,.16,clamp(mokro,0.,1.));roughnessFactor=mix(roughnessFactor,.30,oko*.8);
#endif
`;
// ---------- dane jednej twarzy -> tablica krzywych i zdjęcie twarzy ----------
const ctr=l=>{const a=l[0],b=l[l.length-1];return[(a[0]+b[0])/2,(a[1]+b[1])/2]};
const li=(l,x,poza)=>{if(x<=l[0][0])return poza?l[0][1]:null;const n=l.length-1;if(x>=l[n][0])return poza?l[n][1]:null;for(let i=0;i<n;i++)if(x<=l[i+1][0]){const a=l[i],b=l[i+1],u=(x-a[0])/Math.max(1e-6,b[0]-a[0]);return a[1]+(b[1]-a[1])*u}return l[n][1]};
function zNa(m,x,y){let z=-1e9;const p=m.pos,I=m.I;for(let i=0;i<I.length;i+=3){const a=I[i]*3,b=I[i+1]*3,c=I[i+2]*3;const ax=p[a],ay=p[a+1],bx=p[b],by=p[b+1],cx=p[c],cy=p[c+1];if(ax<x&&bx<x&&cx<x||ax>x&&bx>x&&cx>x||ay<y&&by<y&&cy<y||ay>y&&by>y&&cy>y)continue;const d=(by-cy)*(ax-cx)+(cx-bx)*(ay-cy);if(Math.abs(d)<1e-12)continue;const u=((by-cy)*(x-cx)+(cx-bx)*(y-cy))/d,v=((cy-ay)*(x-cx)+(ax-cx)*(y-cy))/d,w=1-u-v;if(u<-1e-4||v<-1e-4||w<-1e-4)continue;const q=u*p[a+2]+v*p[b+2]+w*p[c+2];if(q>z)z=q}return z}
Tw.zNa=zNa;
Tw.opis=function(m,e){const A=ctr(e.a[0]),B=ctr(e.b[0]),D=Math.hypot(B[0]-A[0],B[1]-A[1]),o=[(A[0]+B[0])/2,(A[1]+B[1])/2],f=l=>l.map(q=>[(q[0]-o[0])/D,(q[1]-o[1])/D]);
 const t={D,o:[o[0],o[1],zNa(m,o[0],o[1])],a:e.a.map(f),b:e.b.map(f),ba:f(e.ba),bb:f(e.bb),u:e.u.map(f),nos:(e.nos-o[1])/D,br:(e.br-o[1])/D,typ:e.typ||0,bo:e.bo||0,ok:e.ok||0,cz:e.cz||0};
 const us=t.u,L=us[1][0],R=us[1][us[1].length-1];t.mcx=(L[0]+R[0])/2;t.mhw=(R[0]-L[0])/2;t.mky=(L[1]+R[1])/2;const zk=Math.max(zNa(m,o[0]+(L[0]+.06)*D,o[1]+L[1]*D),zNa(m,o[0]+(R[0]-.06)*D,o[1]+R[1]*D)),zs=zNa(m,o[0]+t.mcx*D,o[1]+us[3][us[3].length>>1][1]*D+.0);t.zk=(zk-t.o[2])/D;t.zs=(zs-t.o[2])/D;if(!(t.zk>-2&&t.zk<4))t.zk=0;if(!(t.zs>-2&&t.zs<4))t.zs=.1;
 // staw żuchwy: u człowieka pod uchem; u zwierząt dalej z tyłu pyska
 t.zaw=t.typ===0?[-.45,-1.3]:t.typ===3?[-.55,-1.4]:[t.mky*.55,-1.1];const prom=Math.hypot(t.zs-t.zaw[1],t.mky-t.zaw[0]);t.kat=(t.typ===0?.62:t.typ===3?.72:t.typ===2?.80:.55*Math.min(1.25,Math.max(.7,t.mhw/.42)))/prom;return t};
function tablica(t){const a=new Uint16Array(LW*2*4),h=T.DataUtils.toHalfFloat,eA=t.a,eB=t.b,kA=eA[0],kB=eB[0];
 for(let i=0;i<LW;i++){const x=((i+.5)/LW-.5)*2*RX;let g=li(eA[0],x),d=li(eA[1],x);if(g===null){g=li(eB[0],x);d=li(eB[1],x)}if(g===null||d===null){const s=x<kA[0][0]?kA[0][1]:x>kB[kB.length-1][0]?kB[kB.length-1][1]:x<0?kA[kA.length-1][1]:kB[0][1];g=d=s}if(g<d)g=d;
  const br=x<(t.ba[t.ba.length-1][0]+t.bb[0][0])/2?li(t.ba,x,1):li(t.bb,x,1);a.set([g,d,br,1].map(h),i*4);const u=t.u.map(l=>li(l,x,1));if(u[2]>u[1]){const s=(u[1]+u[2])/2;u[1]=u[2]=s}u[0]=Math.max(u[0],u[1]);u[3]=Math.min(u[3],u[2]);if(u[1]-u[2]<.035){const s=(u[1]+u[2])/2;u[1]=u[2]=s}a.set(u.map(h),(LW+i)*4)}
 const x=new T.DataTexture(a,LW,2,T.RGBAFormat,T.HalfFloatType);x.minFilter=x.magFilter=T.LinearFilter;x.wrapS=x.wrapT=T.ClampToEdgeWrapping;x.needsUpdate=true;return x}
function zdjecie(R,P,t,w=1024){const rt=new T.WebGLRenderTarget(w,w,{generateMipmaps:true,minFilter:T.LinearMipmapLinearFilter,magFilter:T.LinearFilter,depthBuffer:true});const g=P.mesh.geometry,src=[].concat(P.mesh.material),mt=src.map(x=>new T.ShaderMaterial({uniforms:{m:{value:x.map},k:{value:x.color},j:{value:x.map?1:0},c:{value:x.alphaTest||0}},side:T.DoubleSide,vertexShader:'varying vec2 u;void main(){u=uv;gl_Position=projectionMatrix*viewMatrix*vec4(position,1.);}',fragmentShader:'uniform sampler2D m;uniform vec3 k;uniform float j,c;varying vec2 u;void main(){vec4 t=j>.5?texture2D(m,u,-1.):vec4(1.);if(t.a<c)discard;gl_FragColor=vec4(sqrt(t.rgb*k),1.);}'}));
 const ms=new T.Mesh(g,Array.isArray(P.mesh.material)?mt:mt[0]);ms.frustumCulled=false;const s=new T.Scene();s.background=null;s.add(ms);const r=KW/2*t.D,cam=new T.OrthographicCamera(-r,r,r,-r,.001,20);cam.position.set(t.o[0],t.o[1]+PY*t.D,t.o[2]+6);cam.lookAt(t.o[0],t.o[1]+PY*t.D,0);cam.updateMatrixWorld(true);
 const st=R.getRenderTarget(),cc=new T.Color();R.getClearColor(cc);const ca=R.getClearAlpha(),sh=R.shadowMap.autoUpdate;R.shadowMap.autoUpdate=false;R.setRenderTarget(rt);R.setClearColor(0x40302a,1);R.clear();R.render(s,cam);R.setRenderTarget(st);R.setClearColor(cc,ca);R.shadowMap.autoUpdate=sh;mt.forEach(x=>x.dispose());return rt}
// zdjęcie głowy z przodu w spokojnej pozie: canvas, zamiana piksela na miejsce w modelu i ramka startowa dla szukania twarzy
Tw.glowa=function(R,P,w=768){const m=P.m,hj=P.sz.k[5],nj=P.sz.k[4],nv=m.pos.length/3;if(hj<0)return null;const pod=new Set([hj]);m.par.forEach((p,i)=>{if(pod.has(p))pod.add(i)});let lo=[1e9,1e9,1e9],hi=[-1e9,-1e9,-1e9],n=0;for(let i=0;i<nv;i++){let a=0,s=0;for(let k=0;k<4;k++){s+=m.W[i*4+k];if(pod.has(m.J[i*4+k]))a+=m.W[i*4+k]}if(a/s>.5){n++;for(let k=0;k<3;k++){const v=m.pos[i*3+k];if(v<lo[k])lo[k]=v;if(v>hi[k])hi[k]=v}}}if(n<40)return null;
 const H=hi[1]-lo[1],dol=lo[1]-.45*H,cx=m.rest[hj][0],cy=(dol+hi[1])/2,r=Math.max(hi[1]-dol,hi[0]-lo[0])*.52,t={D:2*r/KW,o:[cx,cy-PY*2*r/KW,hi[2]-.0]};const rt=zdjecie(R,P,t,w),b=new Uint8Array(w*w*4);R.readRenderTargetPixels(rt,0,0,w,w,b);rt.dispose();const c=document.createElement('canvas');c.width=c.height=w;const x=c.getContext('2d'),d=x.createImageData(w,w);for(let y=0;y<w;y++)d.data.set(b.subarray((w-1-y)*w*4,(w-y)*w*4),y*w*4);x.putImageData(d,0,0);
 const k=w/(2*r),px=(X,Y)=>[(X-cx)*k+w/2,w/2-(Y-cy)*k],f=q=>[cx+(q[0]-w/2)/k,cy-(q[1]-w/2)/k];const g=px(lo[0],hi[1]),W=Math.min((hi[0]-lo[0])*k,H*k);return{c,px,f,lo,hi,ram:[w/2,g[1]+H*k*.60,W*.92]}};
// czy to w ogóle wygląda na twarz (oczy na jednej wysokości, usta pod nimi, rozsądny rozstaw)
Tw.sens=function(e,g){const A=ctr(e.a[0]),B=ctr(e.b[0]),D=Math.hypot(B[0]-A[0],B[1]-A[1]),u=e.u[1],mx=(u[0][0]+u[u.length-1][0])/2,my=(u[0][1]+u[u.length-1][1])/2,W=g.hi[0]-g.lo[0],ox=(A[0]+B[0])/2,oy=(A[1]+B[1])/2;return D>.12*W&&D<.62*W&&Math.abs(A[1]-B[1])<.22*D&&oy-my>.6*D&&oy-my<1.9*D&&Math.abs(mx-ox)<.25*D&&e.br<my-.3*D};
const LK=(a,g,b,n=9)=>{const o=[];for(let i=0;i<n;i++){const u=i/(n-1),s=Math.pow(1-(2*u-1)**2,.75),my=(a[1]+b[1])/2;o.push([a[0]+(b[0]-a[0])*u,a[1]+(b[1]-a[1])*u+(g-my)*s])}return o};
// szablon do ręcznego ustawienia (zwierzę albo twarz, której nie znalazł)
Tw.szablon=function(g,typ){const W=g.hi[0]-g.lo[0],H=g.hi[1]-g.lo[1],cx=(g.hi[0]+g.lo[0])/2,y=g.lo[1]+H*.55,e=W*.17,s=W*.075,my=y-H*.34,h=W*.11,ok=x=>[LK([x-s,y],y+s*.45,[x+s,y]),LK([x-s,y],y-s*.35,[x+s,y])],br=x=>[-1,-.5,0,.5,1].map(k=>[x+k*s,y+s*1.5]),us=d=>LK([cx-h,my],my+d,[cx+h,my],11);return{a:ok(cx-e),b:ok(cx+e),ba:br(cx-e),bb:br(cx+e),u:[us(s*.3),us(0),us(0),us(-s*.4)],nos:my+H*.1,br:my-H*.13,typ}};
// szpilki: kąciki oczu, usta (lewy, środek, prawy), nos, broda; przesunięcie szpilki przesuwa całą część twarzy
Tw.szpilki=e=>{const n=e.a[0].length-1,u=e.u[1],d=e.u[2],k=u.length-1,mm=u.length>>1;const mx=(u[0][0]+u[k][0])/2;return[e.a[0][0],e.a[0][n],e.b[0][0],e.b[0][e.b[0].length-1],u[0],[u[mm][0],(u[mm][1]+d[d.length>>1][1])/2],u[k],[mx,e.nos],[mx,e.br]].map(q=>q.slice())};
Tw.przesun=function(e,S){const P0=Tw.szpilki(e),pod=(l,a,b,A,B)=>{const z=[b[0]-a[0],b[1]-a[1]],Z=[B[0]-A[0],B[1]-A[1]],q=z[0]*z[0]+z[1]*z[1]||1e-9,c=(z[0]*Z[0]+z[1]*Z[1])/q,s=(z[0]*Z[1]-z[1]*Z[0])/q;return l.map(p=>{const x=p[0]-a[0],y=p[1]-a[1];return[A[0]+c*x-s*y,A[1]+s*x+c*y]})};
 const ud=(x)=>{const u=Math.max(-1.3,Math.min(1.3,(x-P0[5][0])/((x<P0[5][0]?P0[5][0]-P0[4][0]:P0[6][0]-P0[5][0])||1e-9))),t=u<0?-u:u,K=u<0?4:6,w=t*t*.5+t*.5;return[0,1].map(a=>(S[5][a]-P0[5][a])*(1-w)+(S[K][a]-P0[K][a])*w)};
 return{...e,a:e.a.map(l=>pod(l,P0[0],P0[1],S[0],S[1])),b:e.b.map(l=>pod(l,P0[2],P0[3],S[2],S[3])),ba:pod(e.ba,P0[0],P0[1],S[0],S[1]),bb:pod(e.bb,P0[2],P0[3],S[2],S[3]),u:e.u.map(l=>l.map(p=>{const d=ud(p[0]);return[p[0]+d[0],p[1]+d[1]]})),nos:e.nos+S[7][1]-P0[7][1],br:e.br+S[8][1]-P0[8][1]}};
// ---------- podpięcie twarzy do postaci ----------
Tw.zaloz=function(R,P,e){if(!R.capabilities.isWebGL2)return null;const t=P.tw=Tw.opis(P.m,e);if(!(t.D>0))return null;const V=(...a)=>({value:new T.Vector4(...a)});const rt=zdjecie(R,P,t),lu=tablica(t);
 const u=P.twU={uL:{value:lu},uP:{value:rt.texture},uO:{value:new T.Vector3(...t.o)},uD:{value:t.D},uTyp:{value:t.typ},uCz:{value:1},uA1:V(0,0,0,0),uA2:V(0,0,0,0),uA3:V(0,0,0,0),uA4:V(0,0,0,0),uM:V(t.mcx,t.mhw,t.mky,t.nos),uC:V(t.br,t.zaw[0],t.zaw[1],t.kat),uE:V(ctr(t.a[0])[0],ctr(t.b[0])[0],0,t.zk),uS1:V(0,0,0,0),uS2:V((Math.abs(t.b[0][t.b[0].length-1][0])+Math.abs(t.a[0][0][0]))/2-.5,t.ok,t.cz,t.bo?1:0),uSk:{value:P.skala}};
 for(const m of[].concat(P.mesh.material)){m.onBeforeCompile=h=>{Object.assign(h.uniforms,u);h.vertexShader=h.vertexShader.replace('#include <common>','#include <common>\n'+VERT).replace('#include <begin_vertex>',VERT2).replace('#include <skinnormal_vertex>',T.ShaderChunk.skinnormal_vertex+'\n#ifdef USE_SKINNING\nvTx=normalMatrix*(skinMatrix*vec4(1.,0.,0.,0.)).xyz;vTy=normalMatrix*(skinMatrix*vec4(0.,1.,0.,0.)).xyz;\n#else\nvTx=normalMatrix*vec3(1.,0.,0.);vTy=normalMatrix*vec3(0.,1.,0.);\n#endif\n');h.fragmentShader=h.fragmentShader.replace('#include <common>','#include <common>\nuniform float uSk;\n#define vSk uSk\n'+FRAG).replace('#include <map_fragment>',MAPA).replace('#include <normal_fragment_maps>',NORM).replace('#include <roughnessmap_fragment>',SZOR)};m.customProgramCacheKey=()=>'twarz6';m.needsUpdate=true}
 P.twZ=new Mimika(P.tw);P.twRt=rt;return t};
Tw.zmien=(R,P,e)=>{const em=P.twZ&&P.twZ.em;Tw.zdejmij(P);P.twZ=null;P.twe=e;if(!e)return;Tw.zaloz(R,P,e);if(em&&P.twZ)P.twZ.ustaw(em)};
Tw.zdejmij=P=>{if(P.twRt){P.twRt.dispose();P.twU.uL.value.dispose();P.twRt=null}};
// ---------- emocje: ile czego w twarzy ----------
// zuch żuchwa, usm uśmiech, smu kąciki w dół, okr dziubek, bw brwi środek w górę, bd brwi w dół, bz brwi z boku w górę, pol policzki, zmr zmrużenie, sze oczy szeroko, gw górna warga, dw dolna warga, zam domknięcie ust, pow opadnięte powieki
const KL=['zuch','usm','smu','okr','bw','bd','bz','pol','zmr','sze','gw','dw','zam','pow'];
const EM=Tw.EM={
 spokoj:{n:'Spokój'},usmiech:{n:'Uśmiech',usm:.85,pol:.5,zmr:.3,gw:.34,zuch:.05,bz:.08},smiech:{n:'Śmiech',usm:1,pol:.85,zmr:.72,gw:.5,zuch:.34,bw:.18,bz:.1,r:'smiech'},radosc:{n:'Radość',usm:.9,pol:.6,zmr:.3,gw:.4,zuch:.45,bz:.4,r:'krzyk'},
 rozmowa:{n:'Rozmowa',usm:.1,r:'mowa'},zywo:{n:'Żywa rozmowa',usm:.28,pol:.2,bz:.15,r:'mowa',sila:1.25},klotnia:{n:'Kłótnia',bd:.85,smu:.15,zmr:.25,gw:.25,zam:.5,r:'mowa',sila:1.55},spiew:{n:'Śpiew',bw:.35,zmr:.3,usm:.1,r:'spiew'},
 smutek:{n:'Smutek',smu:.7,bw:.9,pow:.25,zam:1},placz:{n:'Płacz',smu:.95,bw:1,bd:.15,zmr:.6,zuch:.16,gw:.28,dw:.4,zam:.6,pol:.35,r:'placz',lzy:1,cz:1},zlosc:{n:'Złość',bd:1,smu:.4,zmr:.4,zam:.95},skupienie:{n:'Skupienie',bd:.38,zmr:.2,zam:.6},
 strach:{n:'Strach',bw:1,bz:.45,sze:.9,zuch:.2,smu:.25,dw:.3,zam:.3},zdziwienie:{n:'Zdziwienie',bw:.8,bz:1,sze:.9,zuch:.42,okr:.3},bol:{n:'Ból',bd:.75,bw:.45,zmr:.95,usm:.3,smu:.25,gw:.55,dw:.25,zuch:.18,pol:.6},wysilek:{n:'Wysiłek',bd:.65,zmr:.6,gw:.45,usm:.3,dw:.25,zuch:.05,pol:.5,r:'wysilek'},
 sen:{n:'Sen',pow:1,zuch:.03,zam:1,r:'sen'},nokaut:{n:'Nieprzytomny',pow:1,zuch:.2,zam:.6},jedzenie:{n:'Je',r:'je',zam:.9},picie:{n:'Pije',okr:.55,zuch:.06,zam:.9,pow:.15},bieg:{n:'Zmęczenie',zuch:.16,bw:.2,zam:.2,r:'oddech'},zimno:{n:'Zimno',bw:.5,smu:.3,zmr:.25,zam:.7,r:'zimno'},luz:{n:'Pogodnie',usm:.34,pol:.15,zmr:.1}};
Tw.PRZ=['auto','spokoj','usmiech','smiech','rozmowa','smutek','placz','zlosc','strach','zdziwienie','bol','spiew','sen'];
// ruch -> emocja; nazwa ruchu z gry albo nazwa nagrania z bazy
const RE=[[/^Placze$|płacz|cry|sob/i,'placz'],[/^SmiejeSie$|śmiej|laugh/i,'smiech'],[/^(Wygrana|Swietuje|Wiwat|Kibicuje|CieszySie|SiedziKibic)$|cheer|celebrat|victory|świętuj|cieszy/i,'radosc'],[/^NiedowierzaCieszy$/,'radosc'],[/^(Spiewa|Rapuje)$|sing|śpiewa|rapuj/i,'spiew'],[/^(KlociSie|KlociSieChodzi|MowiTwardo2?|Prowokuje|Ostrzega)$|argu|kłóci|angry|yell/i,'klotnia'],
 [/^(DlonNaTwarz|Przegrana|Pociesza|LezyChory)$|sad|defeat|załam/i,'smutek'],[/^BlagaNaKolanach$|plead|terrif|fear|scared/i,'strach'],[/^DziwiSie$|surpris|dziwi/i,'zdziwienie'],[/^(BoliBrzuch|Traf|Pchniety|Ugina|WstajeZ?$|Pada$)|hit|stomach|uppercut to|receiv|injur|boli/i,'bol'],[/^Nokaut$|death|knocked|unconsc/i,'nokaut'],[/^Spi$|sleep/i,'sen'],[/^Marznie$|shiver|cold/i,'zimno'],
 [/^(Je$|Je[A-Z]|ProbujeJedzenie)|eat/i,'jedzenie'],[/^(Pije$|PijeButelka|PijePali|SiedziPije|ZDrinkiem3)|drink/i,'picie'],[/^(Garda|Krok(Przod|Tyl)$|Jab|Cross|Sierp|Podbr|Cios|Kombo|Seria|Boks|Kop(\d|Bok|Obrot)?$|Kolano|Blok|Unik)|punch|kick|combat|fight|guard|jab|hook|block/i,'zlosc'],
 [/^(Przysiad|Biceps|Barki|Kettle|Burpee|Napina|Pcha|PodnosiKarton|Kopie$|Gruszka|Kowal|MotocyklWsiada)|squat|curl|gym|press|push|lift/i,'wysilek'],[/^(Bieg|Trucht|Skakanka|Pajacyki|Wiosluje|Plywa|DoBrzegu|Rozgrzewka)|run|jog/i,'bieg'],
 [/^(Opowiada|Przemawia|Wyklada|ZachwalaTowar|MowiMikrofon|ProwadziProgram|Plotkuje|Mowi4|Przesluchiwany|Flirtuje)/,'zywo'],[/^(Mowi|Tlumacz|Doradza|Rozmawia$|SiedziMowi|Dzwoni|GadaTelefon|BiurkoTelefon|IdzieTelefon|Krotkofal|ZDrinkiem2|Wita|PokazujeTowar|Prowadzi2?$|Wpuszcza)|talk|mówi|rozm|wywiad|telefon|opowiad|phone|speak|explain/i,'rozmowa'],
 [/^(Tanczy|BawiSie|KolyszeSie|ZdjecieGrupy|Macha|Klaszcze|BijeBrawo|TrzymaDziecko|Podaje|Idzie(Za|Pod)|Zjezdz|Skuter$|Kostki)|danc|tań|taniec|wave|clap/i,'usmiech'],[/^(Pilnuje|StoiTwardo|ChodTwardy|ChodStraz|Zatrzymuje$|KierujeRuchem|Sprawdza|Patrol|Laptop|PracaKomputer|Warsztat|Klucz|Wkreca|Szyje|Golf|Bilard|Tenis|PingPong|Piluje|Mlotek|Karty|GraKarty)/,'skupienie'],[/^(StoiLuz|ChodLuz|ChodMlody|Lezak|SiedziPlaza|ChodPlaza|Spacer|Slucha|RozmawiaSpok|StoiK|ChodK)/,'luz']];
Tw.emocja=(slot,nazwa)=>{for(const[r,e]of RE)if(slot&&r.test(slot))return e;if(!slot&&nazwa)for(const[r,e]of RE)if(r.test(nazwa))return e;return'spokoj'};
// ---------- życie twarzy ----------
const lz=()=>Math.random(),szum=(t,z)=>Math.sin(t*1.3+z)*.5+Math.sin(t*2.17+z*2.3)*.3+Math.sin(t*.71+z*4.1)*.2;
class Mimika{
 constructor(t){this.t=t;this.w=Object.fromEntries(KL.map(k=>[k,0]));this.cz=0;this.z=lz()*9;this.mr=0;this.nast=1.2+lz()*2;this.lzy=0;this.czer=0;this.rum=0;this.zeg=0;this.em='spokoj';this.mo={k:0,cel:0,okr:0,sz:0};this.og=null}
 ustaw(e){if(EM[e])this.em=e}
 krok(dt){const E=EM[this.em],w=this.w;this.cz+=dt;const c=this.cz,z=this.z,typ=this.t.typ,cel={};for(const k of KL)cel[k]=E[k]||0;let sz=7;
  // oddech i drobne ruchy, żeby twarz nigdy nie była martwa
  cel.bw+=.035+.035*szum(c*.6,z);cel.bz+=.03*Math.max(0,szum(c*.5,z+3));cel.zmr+=.03*Math.max(0,szum(c*.4,z+5));if(!E.r&&this.em!=='nokaut')cel.zuch+=.008*Math.max(0,Math.sin(c*1.6+z));
  if(E.r==='mowa')this.mowa(dt,cel,(E.sila||1)*(typ===2?1.7:typ===1?1.35:1));
  else if(E.r==='smiech'){const p=c%3.6,ha=p<2.5?Math.max(0,Math.sin(p*2*Math.PI*4.3))*Math.exp(-p*.35):0;cel.zuch=.16+.40*ha+(p>=2.5?.10:0);cel.zmr+=.15*ha;cel.pol+=.15*ha;sz=20}
  else if(E.r==='krzyk'){const p=c%2.6;cel.zuch=p<1.5?.42+.16*Math.sin(p*9):.12;sz=12}
  else if(E.r==='spiew'){const p=c*.62+z,o=.5+.5*Math.sin(p*2*Math.PI)*Math.sin(p*1.3);cel.zuch=.10+.52*Math.pow(Math.max(0,Math.sin(c*3.1)*.6+o*.6),1.3);cel.okr=.45*Math.max(0,Math.sin(c*1.7+1));cel.bw+=.25*o;sz=11}
  else if(E.r==='placz'){const p=c%2.9,sp=p<1.5?Math.max(0,Math.sin(p*2*Math.PI*2.6))*.9:0,wd=p>2.1?Math.sin((p-2.1)/.8*Math.PI):0;cel.zuch=.10+.14*sp+.20*wd;cel.dw+=.18*sp+.10*Math.sin(c*23)*.5;cel.smu+=.1*Math.sin(c*19)*.4;cel.zmr+=.2*sp;cel.pol+=.2*sp;cel.bw+=.1*sp;sz=14}
  else if(E.r==='wysilek'){const p=.5+.5*Math.sin(c*2.1);for(const k of['bd','zmr','gw','pol','usm'])cel[k]*=.45+.55*p;cel.zuch=.04+.16*(1-p)}
  else if(E.r==='oddech')cel.zuch=.10+.13*(.5+.5*Math.sin(c*5.2));else if(E.r==='sen')cel.zuch=.015+.03*(.5+.5*Math.sin(c*1.25));
  else if(E.r==='zimno'){cel.zuch=.035+.035*Math.sin(c*58);sz=40}
  else if(E.r==='je'){const p=c%6.5;if(p<.7){cel.zuch=.38*Math.sin(p/.7*Math.PI);sz=16}else if(p<5.6){const g=Math.sin(p*8.6);cel.zuch=.05+.09*Math.max(0,g);cel.okr=.18+.12*Math.sin(p*4.3);cel.usm=.12*Math.max(0,-g);cel.pol=.15;sz=18}}
  if(this.dzwiek!==undefined&&this.dzwiek!==null){cel.zuch=this.dzwiek*.5;sz=30}
  if(this.nad)Object.assign(cel,this.nad); // ręczne suwaki
  const k=1-Math.exp(-dt*sz),k2=1-Math.exp(-dt*6);for(const a of KL){const q=(a==='zuch'||a==='okr'||a==='dw')?k:k2;w[a]+=(cel[a]-w[a])*(this.odrazu?1:q)}
  // mruganie
  this.nast-=dt;if(this.nast<=0&&!this.mr){this.mr=1e-4;this.nast=(this.em==='placz'?1:this.em==='zlosc'||this.em==='skupienie'?4:2.2)+lz()*3.4;if(lz()<.16)this.nast=.28}let b=0;if(this.mr){this.mr+=dt;const a=this.mr;b=a<.07?a/.07:a<.11?1:a<.26?1-(a-.11)/.15:0;b=b*b*(3-2*b);if(a>=.26)this.mr=0}
  if(this.bezMr)b=0;const po=Math.min(1,Math.max(0,w.pow)),B=Math.max(b,po>=.97?1:po*.9);
  // łzy, zaczerwienione oczy, rumieniec
  const L=E.lzy?1:0;this.lzy+=(L-this.lzy)*(1-Math.exp(-dt*(L?.42:.9)));if(this.odrazu)this.lzy=L*.98;if(!L&&this.lzy<.02)this.lzy=0;this.czer+=((E.cz||0)-this.czer)*(this.odrazu?1:1-Math.exp(-dt*.7));this.rum+=(((E.cz||0)*.85+(this.em==='smiech'?.35:0)+(this.em==='wysilek'||this.em==='zlosc'?.3:0))-this.rum)*(this.odrazu?1:1-Math.exp(-dt*1.2));this.zeg+=dt;
  // zwierzęta mają mniej ruchliwe kąciki i brwi
  const zw=typ===1||typ===2?.55:typ===3?.8:1;this.o={A1:[Math.max(0,w.zuch),w.usm*zw,w.smu*zw,w.okr*(zw<.6?.4:1)],A2:[w.bw,w.bd,w.bz,w.pol*zw],A3:[B,B,Math.max(0,w.zmr),w.sze*(1-B)],A4:[w.gw*(zw<.6?.8:1),w.dw,w.zam,0],S1:[this.lzy,this.czer,this.rum,this.zeg]};return this.o}
 // mowa: sylaby 4-6 na sekundę, przerwy na oddech, samogłoski otwarte, okrągłe i szerokie, spółgłoski zamykają usta
 mowa(dt,cel,si){const m=this.mo;m.k-=dt;if(m.k<=0){if(!m.zd||m.zd<=0){if(!m.prz){m.prz=1;m.k=.35+lz()*.75;m.cel=0;m.okr=0;m.sz=0;m.akc=0}else{m.prz=0;m.zd=5+lz()*11|0}}if(m.zd>0){m.zd--;if(m.sp){m.sp=0;const r=lz();m.k=.085+lz()*.09;if(r<.4){m.cel=.30+lz()*.22;m.okr=0;m.sz=.1}else if(r<.65){m.cel=.17+lz()*.1;m.okr=.55+lz()*.35;m.sz=0}else{m.cel=.11+lz()*.10;m.okr=0;m.sz=.4}m.akc=lz()<.22?1:0}else{m.sp=1;m.k=.045+lz()*.045;m.cel=lz()<.4?0:.06;m.okr*=.5;m.sz*=.6}}}
  cel.zuch=m.cel*si;cel.okr+=m.okr*.8;cel.usm+=m.sz*.5;cel.gw+=.12*(m.cel>.1?1:0);cel.dw+=.18*(m.sz>.2?1:0);if(m.akc){cel.bz+=.35;cel.bw+=.25}}
 wpisz(u){const o=this.o;u.uA1.value.set(...o.A1);u.uA2.value.set(...o.A2);u.uA3.value.set(...o.A3);u.uA4.value.set(...o.A4);u.uS1.value.set(...o.S1)}
}
Tw.Mimika=Mimika;
// ---------- łzy, które spadają z brody ----------
Tw.krople=function(P,grupa){if(P.twK)return P.twK;const g=new T.SphereGeometry(1,10,8),m=new T.MeshStandardMaterial({color:0xcfd8da,roughness:.08,metalness:0,transparent:true,opacity:.62});const L=[];for(let i=0;i<4;i++){const s=new T.Mesh(g,m);s.visible=false;grupa.add(s);L.push({s,t:-1-i*.7,v:0})}P.twK=L;return L};
Tw.krok=function(P,dt,grupa,R){const z=P.twZ;if(!z)return;if(R&&P.twSpr!==2){P.twSpr=(P.twSpr||0)+1;if(P.twSpr===2){const zl=[].concat(P.mesh.material).some(m=>{const q=R.properties.get(m),d=q&&q.currentProgram&&q.currentProgram.diagnostics;return d&&!d.runnable});if(zl){for(const m of[].concat(P.mesh.material)){m.onBeforeCompile=()=>{};m.customProgramCacheKey=()=>'bez';m.needsUpdate=true}Tw.zdejmij(P);P.twZ=null;P.tw=null;Tw.blad=1;return}}}z.krok(dt);z.wpisz(P.twU);const t=P.tw;if(z.lzy>.75||P.twK){const L=Tw.krople(P,grupa);const hb=P.bones[P.sz.k[5]];for(let i=0;i<L.length;i++){const k=L[i];if(k.t<0){k.t+=dt;if(k.t>=0){if(z.lzy<.75||!hb){k.t=-1;k.s.visible=false;continue}hb.updateWorldMatrix(true,false);const sg=i%2?1:-1,x=(sg<0?P.twU.uE.value.x:P.twU.uE.value.y)*.72,y=t.br+.10;const r=P.m.rest[P.sz.k[5]];if(k.zp===undefined)k.zp=zNa(P.m,t.o[0]+x*t.D,t.o[1]+y*t.D);const v=new T.Vector3(t.o[0]+x*t.D-r[0],t.o[1]+y*t.D-r[1],k.zp-r[2]).applyQuaternion(new T.Quaternion(-r[3],-r[4],-r[5],r[6]));k.s.position.copy(v.applyMatrix4(hb.matrixWorld));grupa.worldToLocal(k.s.position);k.v=0;const R=.034*t.D*P.skala;k.s.scale.set(R,R*1.25,R);k.s.visible=true}continue}k.v+=9.81*dt;k.s.position.y-=k.v*dt;k.t+=dt;if(k.s.position.y<.004||k.t>1.2){k.s.visible=false;k.t=-.5-lz()*1.6}}}};
})();
