// Wypalenie światła lamp do wierzchołków: lampy z cieniem + odbicia rozproszone (radiosity na wierzchołkach) + widoczność nieba.
// swiatlo <wejscie.bin> <wyjscie.bin> <promienie>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <math.h>
#include <pthread.h>
#include <stdint.h>
typedef struct{float x,y,z;}V; 
static inline V v(float a,float b,float c){V r={a,b,c};return r;} static inline V add(V a,V b){return v(a.x+b.x,a.y+b.y,a.z+b.z);} static inline V sub(V a,V b){return v(a.x-b.x,a.y-b.y,a.z-b.z);} static inline V mul(V a,float s){return v(a.x*s,a.y*s,a.z*s);} static inline float dot(V a,V b){return a.x*b.x+a.y*b.y+a.z*b.z;} static inline V cross(V a,V b){return v(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);} static inline V had(V a,V b){return v(a.x*b.x,a.y*b.y,a.z*b.z);} static inline V norm(V a){float l=sqrtf(dot(a,a));return l>1e-12f?mul(a,1/l):v(0,0,1);}
static int nv,nt,nl,nm; static V *P,*N; static int (*T)[3]; static int *TM; static float (*MT)[8]; // material: albedo3, emisja3, rzuca cien, dwustronny
static float (*LA)[22]; static V *E0,*E1,*EO; static float *SKY; static int PR=64;
// ---- BVH ----
typedef struct{float mn[3];int l;float mx[3];int n;}B; static B*bv; static int nb; static int*ix; static V*C; 
static float (*TB)[6];
static void bud(int id,int a,int n){ B*b=&bv[id]; float mn[3]={1e30,1e30,1e30},mx[3]={-1e30,-1e30,-1e30},cn[3]={1e30,1e30,1e30},cx[3]={-1e30,-1e30,-1e30};
 for(int i=a;i<a+n;i++){float*t=TB[ix[i]];float*c=&C[ix[i]].x;for(int k=0;k<3;k++){if(t[k]<mn[k])mn[k]=t[k];if(t[k+3]>mx[k])mx[k]=t[k+3];if(c[k]<cn[k])cn[k]=c[k];if(c[k]>cx[k])cx[k]=c[k];}}
 memcpy(b->mn,mn,12);memcpy(b->mx,mx,12); if(n<=4){b->l=a;b->n=n;return;}
 int bk=-1,bs=0;float bc=1e30; enum{NB=16};
 for(int k=0;k<3;k++){float w=cx[k]-cn[k];if(w<1e-6f)continue;int ct[NB]={0};float lo[NB][3],hi[NB][3];for(int q=0;q<NB;q++)for(int d=0;d<3;d++){lo[q][d]=1e30;hi[q][d]=-1e30;}
  for(int i=a;i<a+n;i++){int q=(int)((&C[ix[i]].x)[k]*0+NB*(((&C[ix[i]].x)[k]-cn[k])/w));if(q>=NB)q=NB-1;ct[q]++;float*t=TB[ix[i]];for(int d=0;d<3;d++){if(t[d]<lo[q][d])lo[q][d]=t[d];if(t[d+3]>hi[q][d])hi[q][d]=t[d+3];}}
  float ar[NB];int cr[NB];float l[3]={1e30,1e30,1e30},h[3]={-1e30,-1e30,-1e30};int c=0;for(int q=NB-1;q>0;q--){c+=ct[q];for(int d=0;d<3;d++){if(lo[q][d]<l[d])l[d]=lo[q][d];if(hi[q][d]>h[d])h[d]=hi[q][d];}float x=h[0]-l[0],y=h[1]-l[1],z=h[2]-l[2];ar[q]=c?x*y+y*z+z*x:0;cr[q]=c;}
  for(int d=0;d<3;d++){l[d]=1e30;h[d]=-1e30;}c=0;for(int q=0;q<NB-1;q++){c+=ct[q];for(int d=0;d<3;d++){if(lo[q][d]<l[d])l[d]=lo[q][d];if(hi[q][d]>h[d])h[d]=hi[q][d];}if(!c||!cr[q+1])continue;float x=h[0]-l[0],y=h[1]-l[1],z=h[2]-l[2];float co=(x*y+y*z+z*x)*c+ar[q+1]*cr[q+1];if(co<bc){bc=co;bk=k;bs=q;}}}
 int m; if(bk<0)m=n/2; else{float w=cx[bk]-cn[bk];int i=a,j=a+n-1;while(i<=j){int q=(int)(NB*(((&C[ix[i]].x)[bk]-cn[bk])/w));if(q>=NB)q=NB-1;if(q<=bs)i++;else{int t=ix[i];ix[i]=ix[j];ix[j]=t;j--;}}m=i-a;if(m==0||m==n)m=n/2;}
 int c=nb;nb+=2;b->l=c;b->n=0;bud(c,a,m);bud(c+1,a+m,n-m);}
typedef struct{float t,u,v;int i;}H; static V *TA,*TE1,*TE2;
static int traf(V o,V d,float tm,H*h,int cien){ float id[3]={1/d.x,1/d.y,1/d.z};int st[64],sp=0;st[sp++]=0;h->t=tm;h->i=-1;float*op=&o.x;
 while(sp){B*b=&bv[st[--sp]];float t0=0,t1=h->t;for(int k=0;k<3;k++){float a=(b->mn[k]-op[k])*id[k],c=(b->mx[k]-op[k])*id[k];float lo=a<c?a:c,hi=a<c?c:a;if(lo>t0)t0=lo;if(hi<t1)t1=hi;}if(!(t0<=t1))continue;
  if(b->n){for(int i=b->l;i<b->l+b->n;i++){int q=ix[i];V p=cross(d,TE2[q]);float de=dot(TE1[q],p);if(fabsf(de)<1e-12f)continue;float f=1/de;V s=sub(o,TA[q]);float u=f*dot(s,p);if(u<0||u>1)continue;V r=cross(s,TE1[q]);float w=f*dot(d,r);if(w<0||u+w>1)continue;float t=f*dot(TE2[q],r);if(t>1e-4f&&t<h->t){h->t=t;h->u=u;h->v=w;h->i=q;if(cien)return 1;}}}
  else{int l=b->l;B*x=&bv[l],*y=&bv[l+1];float dx=0,dy=0;for(int k=0;k<3;k++){dx+=((x->mn[k]+x->mx[k])*.5f-op[k])*(&d.x)[k];dy+=((y->mn[k]+y->mx[k])*.5f-op[k])*(&d.x)[k];}if(dx<dy){st[sp++]=l+1;st[sp++]=l;}else{st[sp++]=l;st[sp++]=l+1;}}}
 return h->i>=0;}
static inline float rnd(uint32_t*s){*s^=*s<<13;*s^=*s>>17;*s^=*s<<5;return (*s>>8)*(1.f/16777216.f);}
static V dolampy(V p,V n,uint32_t*s){ V E=v(0,0,0);
 for(int i=0;i<nl;i++){float*L=LA[i];int t=(int)L[0];V lp=v(L[1],L[2],L[3]),z=v(L[4],L[5],L[6]),c=v(L[13],L[14],L[15]);int k=t==2?6:3;V sum=v(0,0,0);V r0=sub(lp,p);float d20=dot(r0,r0);float mc=fmaxf(c.x,fmaxf(c.y,c.z));if(mc/(12.6f*d20)<.004f)continue;
  for(int j=0;j<k;j++){V q=lp;if(t==2){float a=2*((j%3+rnd(s))/3)-1,b=2*((j/3+rnd(s))/2)-1;q=add(q,add(mul(v(L[7],L[8],L[9]),a),mul(v(L[10],L[11],L[12]),b)));}else{float r=fmaxf(L[18],.03f);q=add(q,v((rnd(s)*2-1)*r*.7f,(rnd(s)*2-1)*r*.7f,(rnd(s)*2-1)*r*.7f));}
   V d=sub(q,p);float d2=dot(d,d),di=sqrtf(d2);d=mul(d,1/di);float cs=dot(d,n);if(cs<=0)continue;float cl=-dot(d,z);float f;if(t==2){if(cl<=0)continue;f=cl*.25f/d2;if(L[19]>0&&L[19]<3.1f){float ca=cosf(L[19]*.5f);if(cl<ca)continue;}}else{f=1/(4*3.14159f*d2);if(t==1){float ca=cosf(L[16]);if(cl<=ca)continue;float w=(cl-ca)/(1-ca);float bl=L[17];f*=bl>1e-3f?(w/bl<1?(w/bl)*(w/bl)*(3-2*w/bl):1):1;}}
   if(d2<.0025f)f*=d2/.0025f; H h;if(traf(p,d,di-.02f,&h,1))continue;sum=add(sum,mul(c,f*cs));}
  E=add(E,mul(sum,1.f/k));}
 return E;}
static int faza,kol; static pthread_mutex_t mx=PTHREAD_MUTEX_INITIALIZER; static V *OP;
static void baza(V n,V*a,V*b){*a=fabsf(n.x)>.5f?norm(cross(n,v(0,1,0))):norm(cross(n,v(1,0,0)));*b=cross(n,*a);}
static void*rob(void*x){ (void)x; for(;;){pthread_mutex_lock(&mx);int a=kol;kol+=512;pthread_mutex_unlock(&mx);if(a>=nv)break;int e=a+512<nv?a+512:nv;
  for(int i=a;i<e;i++){uint32_t s=(uint32_t)i*2654435761u+77u*(faza+1);if(!s)s=1;rnd(&s);rnd(&s);V n=N[i],p=OP[i];
   if(faza==0){E0[i]=dolampy(p,n,&s);continue;}
   V t,b;baza(n,&t,&b);V sum=v(0,0,0);int nieb=0;float r0=rnd(&s),r1=rnd(&s);int ile=faza==1?PR/2:PR;
   for(int j=0;j<ile;j++){float u1=(j+r0)/ile,u2=j*.61803399f+r1;u2-=(int)u2;float r=sqrtf(u1),ph=6.2831853f*u2;V d=add(add(mul(t,r*cosf(ph)),mul(b,r*sinf(ph))),mul(n,sqrtf(1-u1)));H h;
    if(!traf(p,d,200,&h,0)){if(d.z>0)nieb++;continue;}int q=h.i;float*m=MT[TM[q]];V al=v(m[0],m[1],m[2]),em=v(m[3],m[4],m[5]);float w=1-h.u-h.v;V*S=faza==1?E0:E1;V En=add(add(mul(S[T[q][0]],w),mul(S[T[q][1]],h.u)),mul(S[T[q][2]],h.v));V fn=cross(TE1[q],TE2[q]);float zg=dot(add(add(mul(N[T[q][0]],w),mul(N[T[q][1]],h.u)),mul(N[T[q][2]],h.v)),d);(void)fn;if(zg>0)En=mul(En,.25f);
    V L=add(em,mul(had(al,En),1/3.14159f));float mm=fmaxf(L.x,fmaxf(L.y,L.z));if(mm>12)L=mul(L,12/mm);sum=add(sum,L);}
   V G=mul(sum,3.14159f/ile);EO[i]=add(E0[i],G);SKY[i]=(float)nieb/ile;}}
 return 0;}
static void przebieg(int f){faza=f;kol=0;pthread_t t[2];for(int i=0;i<2;i++)pthread_create(&t[i],0,rob,0);for(int i=0;i<2;i++)pthread_join(t[i],0);fprintf(stderr,"faza %d gotowa\n",f);}
int main(int c,char**a){FILE*f=fopen(a[1],"rb");int h[4];if(fread(h,4,4,f)!=4)return 1;nv=h[0];nt=h[1];nl=h[2];nm=h[3];PR=atoi(a[3]);P=malloc(12L*nv);N=malloc(12L*nv);T=malloc(12L*nt);TM=malloc(4L*nt);MT=malloc(32L*nm);LA=malloc(88L*nl);
 size_t ok=fread(P,12,nv,f)+fread(N,12,nv,f)+fread(T,12,nt,f)+fread(TM,4,nt,f)+fread(MT,32,nm,f);for(int i=0;i<nl;i++)ok+=fread(LA[i],4,20,f);fclose(f);
 int m=0;ix=malloc(4L*nt);C=malloc(12L*nt);TB=malloc(24L*nt);TA=malloc(12L*nt);TE1=malloc(12L*nt);TE2=malloc(12L*nt);OP=malloc(12L*nv);V*sr=calloc(nv,12);float*il=calloc(nv,4);
 for(int i=0;i<nt;i++){V p=P[T[i][0]],q=P[T[i][1]],r=P[T[i][2]];TA[i]=p;TE1[i]=sub(q,p);TE2[i]=sub(r,p);V g=mul(add(add(p,q),r),1/3.f);C[i]=g;float*t=TB[i];for(int k=0;k<3;k++){float x=(&p.x)[k],y=(&q.x)[k],z=(&r.x)[k];t[k]=fminf(x,fminf(y,z))-1e-5f;t[k+3]=fmaxf(x,fmaxf(y,z))+1e-5f;}for(int k=0;k<3;k++){int w=T[i][k];sr[w]=add(sr[w],g);il[w]++;}if(MT[TM[i]][6]>.5f)ix[m++]=i;}
 for(int i=0;i<nv;i++){V d=sub(mul(sr[i],1/fmaxf(il[i],1)),P[i]);float l=sqrtf(dot(d,d));float k=l>1e-6f?fminf(.02f,l*.12f)/l:0;OP[i]=add(add(P[i],mul(d,k)),mul(N[i],.004f));}
 bv=malloc(sizeof(B)*(2L*m+4));nb=1;bud(0,0,m);fprintf(stderr,"bvh %d z %d\n",nb,m);
 E0=calloc(nv,12);E1=calloc(nv,12);EO=E1;SKY=calloc(nv,4);przebieg(0);przebieg(1);V*E2=calloc(nv,12);EO=E2;przebieg(2);memcpy(E1,E2,12L*nv);V*E3=calloc(nv,12);EO=E3;przebieg(3);
 f=fopen(a[2],"wb");fwrite(E3,12,nv,f);fwrite(SKY,4,nv,f);fwrite(E0,12,nv,f);fclose(f);return ok?0:1;}
