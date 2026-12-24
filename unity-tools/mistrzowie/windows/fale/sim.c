// Fale przy brzegu: równania płytkiej wody (rząd 2, hydrostatyczna rekonstrukcja, HLL) + piana unoszona prądem + krople
#include <math.h>
#include <stdlib.h>
#include <string.h>
#include <omp.h>
#define G 9.81f
#define P 2
static int NX,NZ; static float DX,Z0;            // okresowo wzdłuż brzegu
static float *h,*qu,*qw,*b,*hn,*qun,*qwn,*et,*u,*w,*R[3],*et0,*brk,*mok;
#define A(p,j,i) p[(size_t)(j)*NX+(i)]
static float *al(size_t n){float*p=aligned_alloc(64,(n*4+63)/64*64);memset(p,0,n*4);return p;}
void sim_init(int nx,int nz,float dx,float z0,const float*bed,const float*eta){
 NX=nx;NZ=nz;DX=dx;Z0=z0;size_t n=(size_t)nx*nz;
 float**v[]={&h,&qu,&qw,&b,&hn,&qun,&qwn,&et,&u,&w,&R[0],&R[1],&R[2],&et0,&brk,&mok};
 for(int i=0;i<16;i++)*v[i]=al(n);
 memcpy(b,bed,n*4);for(size_t i=0;i<n;i++){h[i]=fmaxf(eta[i]-b[i],0.f);et0[i]=b[i]+h[i];mok[i]=h[i]>.01f;}
}
static inline float mc(float a,float c){float s=.5f*(a+c),l=2.f*fminf(fabsf(a),fabsf(c));float m=fminf(fabsf(s),l);return a*c>0.f?copysignf(m,s):0.f;}
static void prym(const float*H,const float*QU,const float*QW){
 size_t n=(size_t)NX*NZ;
 #pragma omp parallel for simd schedule(static)
 for(size_t i=0;i<n;i++){float a=H[i],a4=a*a*a*a,e=1e-7f;float f=1.41421356f*a/sqrtf(a4+fmaxf(a4,e));et[i]=a+b[i];u[i]=f*QU[i];w[i]=f*QW[i];}
}
// strumień na ściankach jednego rzędu: H,E,Un(normalna),Ut(styczna); 4 rzędy wejściowe: ll,l,r,rr
static void sciany(int n,const float*restrict hll,const float*restrict hl,const float*restrict hr,const float*restrict hrr,
 const float*restrict ell,const float*restrict el,const float*restrict er,const float*restrict err_,
 const float*restrict nll,const float*restrict nl,const float*restrict nr,const float*restrict nrr,
 const float*restrict tll,const float*restrict tl,const float*restrict tr,const float*restrict trr,
 float*restrict f0,float*restrict fL,float*restrict fR,float*restrict f2,float*restrict HL,float*restrict BL,float*restrict HR,float*restrict BR){
 #pragma omp simd
 for(int i=0;i<n;i++){
  float hL=fmaxf(hl[i]+.5f*mc(hl[i]-hll[i],hr[i]-hl[i]),0.f),hR=fmaxf(hr[i]-.5f*mc(hr[i]-hl[i],hrr[i]-hr[i]),0.f);
  float eL=el[i]+.5f*mc(el[i]-ell[i],er[i]-el[i]),eR=er[i]-.5f*mc(er[i]-el[i],err_[i]-er[i]);
  float uL=nl[i]+.5f*mc(nl[i]-nll[i],nr[i]-nl[i]),uR=nr[i]-.5f*mc(nr[i]-nl[i],nrr[i]-nr[i]);
  float vL=tl[i]+.5f*mc(tl[i]-tll[i],tr[i]-tl[i]),vR=tr[i]-.5f*mc(tr[i]-tl[i],trr[i]-tr[i]);
  float bL=eL-hL,bR=eR-hR,bs=fmaxf(bL,bR);
  float a=fmaxf(eL-bs,0.f),c=fmaxf(eR-bs,0.f);
  float ca=sqrtf(G*a),cc=sqrtf(G*c);
  float sL=fminf(fminf(uL-ca,uR-cc),0.f),sR=fmaxf(fmaxf(uL+ca,uR+cc),0.f);
  float id=1.f/(sR-sL+1e-6f);
  float qL=a*uL,qR=c*uR;
  float m0=(sR*qL-sL*qR+sL*sR*(c-a))*id;
  float m1=(sR*(qL*uL+.5f*G*a*a)-sL*(qR*uR+.5f*G*c*c)+sL*sR*(qR-qL))*id;
  f0[i]=m0;fL[i]=m1+.5f*G*(hL*hL-a*a);fR[i]=m1+.5f*G*(hR*hR-c*c);f2[i]=m0>0.f?m0*vL:m0*vR;
  HL[i]=hL;BL[i]=bL;HR[i]=hR;BR[i]=bR;
 }}
static void prawa(void){
 float ix=1.f/DX;
 #pragma omp parallel
 {
  int n=NX;float*B=al((size_t)(n+8)*40);int S=n+8;
  #define L(k) (B+(size_t)(k)*S)
  #pragma omp for schedule(static)
  for(int j=0;j<NZ;j++){   // wzdłuż brzegu, okresowo
   const float*src[4]={h+(size_t)j*n,et+(size_t)j*n,u+(size_t)j*n,w+(size_t)j*n};
   for(int k=0;k<4;k++){float*d=L(k);memcpy(d+3,src[k],n*4);for(int q=0;q<3;q++){d[q]=src[k][n-3+q];d[n+3+q]=src[k][q];}}
   #define Q(k) L(k)+1,L(k)+2,L(k)+3,L(k)+4
   sciany(n+1,Q(0),Q(1),Q(2),Q(3),L(4),L(5),L(6),L(7),L(8),L(9),L(10),L(11));
   float*f0=L(4),*fL=L(5),*fR=L(6),*f2=L(7),*HL=L(8),*BL=L(9),*HR=L(10),*BR=L(11);
   float*r0=R[0]+(size_t)j*n,*r1=R[1]+(size_t)j*n,*r2=R[2]+(size_t)j*n;
   #pragma omp simd
   for(int i=0;i<n;i++){r0[i]=-(f0[i+1]-f0[i])*ix;r1[i]=-(fL[i+1]-fR[i])*ix-G*.5f*(HL[i+1]+HR[i])*(BL[i+1]-BR[i])*ix;r2[i]=-(f2[i+1]-f2[i])*ix;}
  }
  #pragma omp for schedule(static)
  for(int blok=0;blok<omp_get_num_threads();blok++){ // w poprzek brzegu
   int T=omp_get_num_threads(),j0=NZ*blok/T,j1=NZ*(blok+1)/T;
   #define C(p,j) (p+(size_t)((j)<0?0:(j)>=NZ?NZ-1:(j))*n)
   float*a[8],*c[8];for(int k=0;k<8;k++){a[k]=L(12+k);c[k]=L(20+k);}
   for(int j=j0;j<=j1;j++){
    #define W(p) C(p,j-2),C(p,j-1),C(p,j),C(p,j+1)
    sciany(n,W(h),W(et),W(w),W(u),c[0],c[1],c[2],c[3],c[4],c[5],c[6],c[7]);
    if(j==0||j==NZ)for(int i=0;i<n;i++)c[0][i]=c[3][i]=0.f;
    if(j>j0){int k=j-1;float*r0=R[0]+(size_t)k*n,*r1=R[1]+(size_t)k*n,*r2=R[2]+(size_t)k*n;
     #pragma omp simd
     for(int i=0;i<n;i++){r0[i]-=(c[0][i]-a[0][i])*ix;r2[i]-=(c[1][i]-a[2][i])*ix+G*.5f*(c[4][i]+a[6][i])*(c[5][i]-a[7][i])*ix;r1[i]-=(c[3][i]-a[3][i])*ix;}}
    for(int k=0;k<8;k++){float*t=a[k];a[k]=c[k];c[k]=t;}
   }}
  free(B);
 }}
// jeden krok; cel* = fala nadchodząca z otwartego morza, relaksowana w pasie [jr,NZ)
void sim_krok(float dt,int jr,const float*celE,const float*celW,const float*celU){
 size_t n=(size_t)NX*NZ;
 prym(h,qu,qw);prawa();
 #pragma omp parallel for simd
 for(size_t i=0;i<n;i++){hn[i]=fmaxf(h[i]+dt*R[0][i],0.f);qun[i]=qu[i]+dt*R[1][i];qwn[i]=qw[i]+dt*R[2][i];}
 prym(hn,qun,qwn);prawa();
 #pragma omp parallel for simd
 for(size_t i=0;i<n;i++){float a=fmaxf(.5f*(h[i]+hn[i]+dt*R[0][i]),0.f),x=.5f*(qu[i]+qun[i]+dt*R[1][i]),z=.5f*(qw[i]+qwn[i]+dt*R[2][i]);
  float s=sqrtf(x*x+z*z),hh=fmaxf(a,.004f);float f=1.f/(1.f+dt*G*.00055f*s/(hh*hh*cbrtf(hh)));   // tarcie o piasek
  f=a<.0015f?0.f:f;if(b[i]>-.05f&&a<.05f)a=fmaxf(a-dt*.0045f*(1.f-a*20.f),0.f);h[i]=a;qu[i]=x*f;qw[i]=z*f;}
 #pragma omp parallel for
 for(int j=jr;j<NZ;j++){float t=(float)(j-jr)/(NZ-1-jr),k=1.f-powf(1.f-t*t*t,dt*40.f);if(j>NZ-4)k=1;
  for(int i=0;i<NX;i++){size_t q=(size_t)j*NX+i,p=(size_t)(j-jr)*NX+i;float H=celE[p]-b[q];h[q]+=k*(H-h[q]);qw[q]+=k*(H*celW[p]-qw[q]);qu[q]+=k*(H*celU[p]-qu[q]);}}
}
// po klatce: pochodna czasowa powierzchni -> łamanie; wilgoć piasku
void sim_klatka(float dt,float*wy){ // wy: 4 pola: poziom, u, w, glebokosc ; osobno brk, mok
 prym(h,qu,qw);size_t n=(size_t)NX*NZ;
 #pragma omp parallel for simd
 for(size_t i=0;i<n;i++){float e=et[i],c=sqrtf(G*fmaxf(h[i],.05f)),r=(e-et0[i])/dt/c;float s=fminf(fmaxf((r-.30f)/.42f,0.f),1.f);brk[i]=h[i]>.03f?s:0.f;et0[i]=e;
  mok[i]=h[i]>.004f?1.f:mok[i]*(1.f-dt/16.f);wy[4*i]=e;wy[4*i+1]=u[i];wy[4*i+2]=w[i];wy[4*i+3]=h[i];}
}
float*sim_brk(void){return brk;} float*sim_mok(void){return mok;}
// ---------- piana ----------
static int FX,FZ,TN;static float FD,FX0,FZ0,*F,*Bb,*Fn,*Bn,*psi,TL;static float *D[2],*Dn;
void piana_init(int fx,int fz,float fd,float x0,float z0,int tn,float tl,const float*ps){FX=fx;FZ=fz;FD=fd;FX0=x0;FZ0=z0;TN=tn;TL=tl;size_t n=(size_t)fx*fz;
 F=al(n);Bb=al(n);Fn=al(n);Bn=al(n);psi=al((size_t)tn*tn*2);memcpy(psi,ps,(size_t)tn*tn*8);D[0]=al((size_t)NX*NZ*2);D[1]=al((size_t)NX*NZ*2);Dn=al((size_t)NX*NZ*2);}
static inline float bil(const float*p,float x,float z,int st,int of){ // siatka fali, x okresowe
 float fx=floorf(x),fz=floorf(z);int i=(int)fx,j=(int)fz;float a=x-fx,c=z-fz;i=((i%NX)+NX)%NX;int i1=i+1==NX?0:i+1;if(j<0){j=0;c=0;}if(j>NZ-2){j=NZ-2;c=1;}
 size_t q=(size_t)j*NX,r=q+NX;return ((p[(q+i)*st+of]*(1-a)+p[(q+i1)*st+of]*a)*(1-c)+(p[(r+i)*st+of]*(1-a)+p[(r+i1)*st+of]*a)*c);}
static inline void wir(float x,float z,float*a,float*c){x*=TN/TL;z*=TN/TL;float fx=floorf(x),fz=floorf(z);int i=(int)fx&(TN-1),j=(int)fz&(TN-1);float s=x-fx,t=z-fz;int i1=(i+1)&(TN-1),j1=(j+1)&(TN-1);
 for(int k=0;k<2;k++){float v=(psi[2*(j*TN+i)+k]*(1-s)+psi[2*(j*TN+i1)+k]*s)*(1-t)+(psi[2*(j1*TN+i)+k]*(1-s)+psi[2*(j1*TN+i1)+k]*s)*t;if(k)*c=v;else*a=v;}}
static inline float kub(const float*p,float x,float z,int*ok){ // Catmull-Rom z ograniczeniem
 float fx=floorf(x),fz=floorf(z);int i=(int)fx,j=(int)fz;if(i<1||j<1||i>FX-3||j>FZ-3){*ok=0;return 0;}float a=x-fx,c=z-fz;
 float wx[4]={-.5f*a+a*a-.5f*a*a*a,1-2.5f*a*a+1.5f*a*a*a,.5f*a+2*a*a-1.5f*a*a*a,-.5f*a*a+.5f*a*a*a},wz[4]={-.5f*c+c*c-.5f*c*c*c,1-2.5f*c*c+1.5f*c*c*c,.5f*c+2*c*c-1.5f*c*c*c,-.5f*c*c+.5f*c*c*c};
 float s=0;for(int m=0;m<4;m++){const float*q=p+(size_t)(j-1+m)*FX+i-1;s+=wz[m]*(wx[0]*q[0]+wx[1]*q[1]+wx[2]*q[2]+wx[3]*q[3]);}
 const float*q=p+(size_t)j*FX+i;float lo=fminf(fminf(q[0],q[1]),fminf(q[FX],q[FX+1])),hi=fmaxf(fmaxf(q[0],q[1]),fmaxf(q[FX],q[FX+1]));*ok=1;return fminf(fmaxf(s,lo),hi);}
void piana_krok(float dt,float t,int reset0,int reset1){
 float id=1.f/DX;
 #pragma omp parallel for schedule(dynamic,16)
 for(int j=0;j<FZ;j++)for(int i=0;i<FX;i++){
  float x=FX0+(i+.5f)*FD,z=FZ0+(j+.5f)*FD;size_t q=(size_t)j*FX+i;float gx=(x)*id-.5f,gz=(z-Z0)*id-.5f;
  float H=bil(h,gx,gz,1,0);if(H<.003f){Fn[q]=F[q]*(1-dt*.9f);Bn[q]=0;continue;}
  float uu=bil(u,gx,gz,1,0),ww=bil(w,gx,gz,1,0),B0=Bb[q];
  float a1,c1,a2,c2;wir(x+.23f*t,z-.31f*t,&a1,&c1);wir(z*.93f-.27f*t+5,x*.93f+.19f*t,&a2,&c2);
  float am=(.05f+.95f*sqrtf(fminf(B0,1.4f))+.16f*fminf(F[q],1.f))*fminf(H*3.f,1.f);
  uu+=am*(a1+c2);ww+=am*(c1+a2);
  int ok;float px=i-uu*dt/FD,pz=j-ww*dt/FD;float f=kub(F,px,pz,&ok);if(!ok)f=0;float B=kub(Bb,px,pz,&ok);if(!ok)B=0;
  float s=bil(brk,gx,gz,1,0);float n1,n2,n0,n3;wir(x*.61f+1.7f,z*.61f+.4f*t,&n1,&n2);wir(x*.115f+4.1f,.035f*t+z*.012f,&n0,&n3);
  float sr=s*fminf(H*2.2f,1.f)*fminf(fmaxf((.10f+1.05f*n0)*(1.f+.55f*n1),0.f),1.7f);
  B+=dt*(14.f*sr*(1.5f-B>0?1.5f-B:0)) ; B*=expf(-dt/.85f);
  float zr=fminf(B*1.7f,1.9f);f+= (zr>f)?(zr-f)*fminf(dt*7.f,1.f):0;
  f*=expf(-dt/3.6f);f=fmaxf(f-dt*.026f,0.f);
  Fn[q]=f;Bn[q]=B;}
 float*T=F;F=Fn;Fn=T;T=Bb;Bb=Bn;Bn=T;
 for(int k=0;k<2;k++){if(k?reset1:reset0){memset(D[k],0,(size_t)NX*NZ*8);continue;}
  #pragma omp parallel for
  for(int j=0;j<NZ;j++)for(int i=0;i<NX;i++){size_t q=(size_t)j*NX+i;float dx=u[q]*dt,dz=w[q]*dt;float x=i-dx*id,z=j-dz*id;Dn[2*q]=bil(D[k],x,z,2,0)-dx;Dn[2*q+1]=bil(D[k],x,z,2,1)-dz;}
  float*t2=D[k];D[k]=Dn;Dn=t2;}
}
void piana_wez(float*o,float*d){size_t n=(size_t)FX*FZ;
 #pragma omp parallel for simd
 for(size_t i=0;i<n;i++){o[2*i]=F[i];o[2*i+1]=Bb[i];}
 n=(size_t)NX*NZ;
 #pragma omp parallel for simd
 for(size_t i=0;i<n;i++){d[4*i]=D[0][2*i];d[4*i+1]=D[0][2*i+1];d[4*i+2]=D[1][2*i];d[4*i+3]=D[1][2*i+1];}}
// ---------- krople ----------
static int KM;static float*K;static int kk;static unsigned long long rs=88172645463325252ULL;static inline float rn(void){rs^=rs<<13;rs^=rs>>7;rs^=rs<<17;return (rs>>40)*(1.f/16777216.f);}
void krople_init(int m){KM=m;K=al((size_t)m*8);}
static float czk;int krople_krok(float dt,float x0,float x1,float gest,float*o){ // K: x y z  vx vy vz  r zycie
 for(int j=0;j<NZ;j++){for(int i=0;i<NX;i++){float s=A(brk,j,i);if(s<.25f)continue;float x=(i+.5f)*DX;if(x>NX*DX*.5f)x-=NX*DX;if(x<x0||x>x1)continue;
  float H=A(h,j,i);float bz=(x-FX0)/FD-.5f,bw=(Z0+(j+3.5f)*DX-FZ0)/FD-.5f;int bi=(int)bz,bj=(int)bw;float BB=(bi>0&&bj>0&&bi<FX&&bj<FZ)?Bb[(size_t)bj*FX+bi]:0;if(BB<.12f)continue;float p1,p2;wir(x*1.9f+3.f*czk,czk*.8f+j*.05f,&p1,&p2);float zryw=fmaxf(p1+.1f,0.f);float e=gest*s*(.25f+2.2f*zryw*zryw)*fminf(BB,1.f)*fminf(H*1.6f,1.4f);int m=(int)e;if(rn()<e-m)m++;
  for(int q=0;q<m;q++){float*k=K+8*(size_t)kk;kk=(kk+1)%KM;float c=sqrtf(G*H),v=rn(),up=.35f+(1.1f*v+2.1f*zryw*v)*fminf(H*1.4f,1.15f);
   k[0]=x+(rn()-.5f)*DX;k[2]=Z0+(j+rn())*DX;k[1]=A(et,j,i)+.03f+.1f*rn();k[3]=(rn()-.5f)*1.2f+A(u,j,i);k[4]=up;k[5]=-c*(.55f+.65f*rn());float r=rn();k[6]=.0022f+.011f*r*r*r*r+.003f*r;k[7]=1.6f;if(rn()<.05f){k[6]=.10f+.16f*rn();k[4]=.5f+1.1f*rn();k[1]+=.05f;k[7]=.55f+.4f*rn();}}}}
 czk+=dt;int n=0;for(int q=0;q<KM;q++){float*k=K+8*(size_t)q;if(k[7]<=0)continue;int mg=k[6]>.05f;float dr=mg?expf(-dt*1.6f):expf(-dt*.012f/k[6]*.35f);if(mg)k[4]+=dt*(G-1.2f);k[3]*=dr;k[5]*=dr;k[4]=k[4]*dr-G*dt;for(int c=0;c<3;c++)k[c]+=k[3+c]*dt;k[7]-=dt;
  float gx=k[0]/DX-.5f,gz=(k[2]-Z0)/DX-.5f;if(k[1]<bil(et,gx,gz,1,0)-.05f){k[7]=0;continue;}memcpy(o+8*(size_t)n,k,32);n++;}
 return n;}
// przód łamiącej się fali: woda spada z grzywy, więc zbocze ma skończony spadek; liczone raz na klatkę dla całej siatki
void walec_licz(float*o){size_t n=(size_t)NX*NZ;static float*g,*g2,*y,*y2;if(!g){g=al(n);g2=al(n);y=al(n);y2=al(n);}
 #pragma omp parallel for
 for(int j=0;j<NZ;j++)for(int i=0;i<NX;i++){float x=(i+.5f)*DX;if(x>NX*DX*.5f)x-=NX*DX;float z=Z0+(j+.5f)*DX,fx=(x-FX0)/FD-.5f,fz=(z-FZ0)/FD-.5f;int a=(int)floorf(fx),c=(int)floorf(fz);float s=0;
   if(a>1&&c>1&&a<FX-3&&c<FZ-3)for(int m=-1;m<3;m++)for(int k=-1;k<3;k++)s+=Bb[(size_t)(c+m)*FX+a+k];A(g,j,i)=s*.0625f;}
 #pragma omp parallel for
 for(int j=0;j<NZ;j++)for(int i=0;i<NX;i++){float m=0,q=A(et,j,i);for(int k=0;k<11&&j+k<NZ;k++){float d=k*DX;m=fmaxf(m,A(g,j+k,i)*(1.f-.085f*k));q=fmaxf(q,A(et,j+k,i)-d*1.0f-d*d*.55f);}A(g2,j,i)=m;A(y,j,i)=q;}
 for(int r=0;r<2;r++){float*G1=r?y:g2,*O=r?y2:g;
  #pragma omp parallel for
  for(int j=0;j<NZ;j++)for(int i=0;i<NX;i++){float s=0,ws=0;for(int k=-3;k<=3;k++){int q=j+k;if(q<0||q>=NZ)continue;static const float w[4]={1.f,.80f,.41f,.135f};float v=w[abs(k)];int ip=i+1==NX?0:i+1,im=i?i-1:NX-1;s+=v*(.5f*A(G1,q,i)+.25f*A(G1,q,ip)+.25f*A(G1,q,im));ws+=v;}A(O,j,i)=s/ws;}}
 #pragma omp parallel for
 for(size_t i=0;i<n;i++){float k=(g[i]-.10f)/.40f;k=k<0?0:k>1?1:k;k=k*k*(3-2*k);o[4*i]=brk[i];o[4*i+1]=mok[i];o[4*i+2]=et[i]+k*(fmaxf(y2[i],et[i])-et[i]);o[4*i+3]=g[i];}
}
#include <stdio.h>
int sim_stan(const char*p,int zap){FILE*f=fopen(p,zap?"wb":"rb");if(!f)return 0;size_t n=(size_t)NX*NZ,m=(size_t)FX*FZ;void*a[]={h,qu,qw,et0,mok,F,Bb,D[0],D[1],K,&kk,&rs};size_t s[]={n*4,n*4,n*4,n*4,n*4,m*4,m*4,n*8,n*8,(size_t)KM*32,sizeof kk,sizeof rs};
 for(int i=0;i<12;i++)if((zap?fwrite(a[i],1,s[i],f):fread(a[i],1,s[i],f))!=s[i]){fclose(f);return 0;}fclose(f);return 1;}
