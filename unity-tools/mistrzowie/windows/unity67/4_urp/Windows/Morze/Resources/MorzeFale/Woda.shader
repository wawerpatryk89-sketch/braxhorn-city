// WODA PRZY PLAŻY (Windows): wygląd z filmu zaakceptowanego 24.12.2026 (unity-tools/mistrzowie/windows/fale/gl.py), światło i niebo z gry. Liczenie wody: Fale.compute.
Shader "Hidden/Braxhorn/MorzeFale"
{
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Lighting.cginc"
    Texture2D<float4> tS, tM, tD, tN; Texture2D<float2> tF; Texture2D<float> tB, tP, tK; Texture2DArray<float4> tZ; SamplerState sampler_trilinear_repeat, sampler_linear_clamp;
    float4 _BraxMorze, _BraxOtoczenie, _FRect, _FKam, _BrzegRect; float _FPoziom, _FPx, T, WG, _FSuw, _FDx; sampler2D _Brzeg, _SkyPanorama; float _SkyRotation, _SkyExposure;
    #define MM127_ODBICIE
    #include "Assets/Mistrzowie/MM127Doba.cginc"
    static const float KJ = 1.2944444; static const float2 _FL = _FRect.zw / KJ, _FN = round(_FL / max(_FDx, .01));
    float4 SL(Texture2D<float4> t, float2 uv, float l) { return t.SampleLevel(sampler_trilinear_repeat, uv, l); }
    float2 SL(Texture2D<float2> t, float2 uv, float l) { return t.SampleLevel(sampler_linear_clamp, uv, l); }
    float2 SL(Texture2D<float> t, float2 uv, float l) { return t.SampleLevel(sampler_trilinear_repeat, uv, l).xx; }
    float4 ZL(int k, float2 uv, float l) { return tZ.SampleLevel(sampler_trilinear_repeat, float3(uv, k), l); }
    // p = metry wzdłuż plaży liczone od stałego punktu; _FSuw = o ile przesunęło się okno liczenia fal, które idzie za graczem
    float2 uvS(float2 p) { return saturate(float2(p.x - _FSuw, p.y) / _FL); }
float4 bs(Texture2D<float4> t,float2 r,float2 uv){float2 s=r,p=uv*s-.5,f=frac(p);p-=f;float2 f2=f*f,f3=f2*f;
 float2 w0=(1.0-3.0*f+3.0*f2-f3)/6.0,w1=(4.0-6.0*f2+3.0*f3)/6.0,w3=f3/6.0,w2=1.0-w0-w1-w3,g0=w0+w1,g1=w2+w3,a=p-.5+w1/g0,b=p+1.5+w3/g1;a/=s;b/=s;
 return (SL(t,a,0.0)*g0.x+SL(t,float2(b.x,a.y),0.0)*g1.x)*g0.y+(SL(t,float2(a.x,b.y),0.0)*g0.x+SL(t,b,0.0)*g1.x)*g1.y;}

    float2 bs2(float2 p) { float2 u = uvS(p) * _FN - .5, f = frac(u); u -= f; float2 f2 = f * f, f3 = f2 * f, w0 = (1 - 3 * f + 3 * f2 - f3) / 6, w1 = (4 - 6 * f2 + 3 * f3) / 6, w3 = f3 / 6, w2 = 1 - w0 - w1 - w3, g0 = w0 + w1, g1 = w2 + w3, a = (u - .5 + w1 / g0) / _FN, b = (u + 1.5 + w3 / g1) / _FN; return (SL(tF, a, 0) * g0.x + SL(tF, float2(b.x, a.y), 0) * g1.x) * g0.y + (SL(tF, float2(a.x, b.y), 0) * g0.x + SL(tF, b, 0) * g1.x) * g1.y; }
    float poziom(float2 p) { return bs(tS, _FN, uvS(p)).x; }
    float poziomS(float2 p) { return tS.SampleLevel(sampler_linear_clamp, uvS(p), 0).x; }
    float bed(float2 p) { return tB.SampleLevel(sampler_linear_clamp, uvS(p), 0); }
    float bedS(float2 p) { return bed(p); }
    float2 pianaS(float2 p) { return bs2(p); }
// zmarszczki: wysokosc, dwa nachylenia, wariancja nachylen
float4 zm(float2 p,float gl,float lod){float a=smoothstep(.02,1.1,gl);a=.10+.90*a;a*=smoothstep(0.0,.10,gl);float wz=lerp(.50,2.05,saturate(_BraxMorze.x));a*=wz;
 float4 z1=ZL(0,p/27.0,max(lod-log2(27.0/512.0),0.0)),z2=ZL(1,p.yx*float2(-1.0,1.0)/7.3+.3,max(lod-log2(7.3/512.0),0.0)),z3=ZL(2,p/1.9+.1,max(lod-log2(1.9/512.0),0.0));
 float a2=a*.85,a3=(.20+.45*a)*lerp(.8,1.35,saturate(_BraxMorze.x));a3*=smoothstep(0.0,.05,gl);float2 s2=float2(z2.z,-z2.y);
 return float4(z1.x*a+z2.x*a2,z1.yz*a+s2*a2+z3.yz*a3,(z1.w-dot(z1.yz,z1.yz))*a*a+(z2.w-dot(z2.yz,z2.yz))*a2*a2+(z3.w-dot(z3.yz,z3.yz))*a3*a3);}
float4 off(float2 p){return SL(tD,uvS(p),0.0);}
float2 wal(float2 p){float4 m=bs(tM,_FN,uvS(p));float s=smoothstep(.15,1.05,m.w);
 float n=SL(tN,float2(p.x/2.7,p.y/2.7),0.0).y*.10+SL(tN,float2(p.x/.8,p.y/.8+T*.05),0.0).x*.05;float prog=lerp(.97,.50,s*s)+n;
 return float2(m.z,m.w*smoothstep(prog-.10,prog+.16,m.x)*(.25+.75*s));}
// wypuklosc grubej piany na grzywie: kleby, ktore jada z woda i sie przewracaja
float2 szarp(float2 p,float y){float2 q=float2(p.x,p.y+y*2.2);float4 a=SL(tN,q/5.1+T*float2(0.0,.03),0.0),b=SL(tN,q/1.45,0.0);return float2(a.x*.30+b.y*.13,a.y*.16);}
float kl(float2 q,float t,float s){return SL(tK,q/t,max(s+log2(1024.0/t),0.0)).x;}
float kleby(float2 p,float4 d,float B,float s,float y){p.y+=y*1.6;float2 a=p+d.zw,b=p+d.xy;float2 t1=float2(0.0,T*.10),t2=float2(0.0,T*.06);
 float D=lerp(kl(a+t1,4.6,s),kl(b+1.7+t1,4.6,s),WG),M=lerp(kl(a.yx-t2,1.5,s),kl(b.yx+.9-t2,1.5,s),WG);
 float n=lerp(SL(tN,a/7.5,0.0).y,SL(tN,b/7.5+.2,0.0).y,WG);
 return smoothstep(.05,.85,B)*max(.02+.17*(D-.42)*(1.0+.30*n)*1.6+.05*(M-.45),-.02);}

    float3 niebo(float3 r, float lod)
    {
        r = normalize(float3(r.x, max(r.y, .015), -r.z)); float sa, ca; sincos(radians(_SkyRotation - _MM127Faza), sa, ca); float3 rr = float3(ca * r.x - sa * r.z, r.y, sa * r.x + ca * r.z);
        float2 pano = float2(.5 - atan2(rr.z, rr.x) * (.5 / UNITY_PI), 1 - acos(clamp(rr.y, -1, 1)) / UNITY_PI); return MM127Odbicie(r, rr, pano, lod, 8);
    }
    float Brzeg(float2 w) { return tex2Dlod(_Brzeg, float4((w - _BrzegRect.xy) * _BrzegRect.zw, 0, 0)).r; }
float3 piasekA(float2 p,float lod){float a=SL(tN,p/9.0,0.0).x*.5+SL(tN,p/2.3,max(lod-log2(2.3/512.0),0.0)).y*.35,g=SL(tN,p/.43,max(lod-log2(.43/512.0),0.0)).w;
 return float3(.60,.50,.365)*(1.0+.055*a+.075*g);}
float smuga(float2 p,float4 d,float F,float lod,float sz,float2 ob){ // pokrycie piana: prog z tekstury, jedzie z pradem
 float l=max(lod-log2(sz/2048.0),0.0);float t1=SL(tP,(p+d.zw)/sz+ob,l).x,t2=SL(tP,(p+d.xy)/sz+ob+.43,l).x;float w=.15+.05*l;
 float c1=smoothstep(t1-w,t1+w,F),c2=smoothstep(t2-w,t2+w,F);return lerp(c1,c2,WG);}

    ENDCG
    SubShader
    {
        Tags { "Queue"="Transparent-80" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite On Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_fog
            struct v2f { float4 pos : SV_POSITION; float4 P : TEXCOORD0; float3 w : TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert(float4 a : POSITION)
            {
                v2f o; float s, c; sincos(a.x, s, c); float2 wx = _FKam.xz + a.y * KJ * float2(s, c), p = float2(wx.x - _FRect.x, _FRect.y - wx.y) / KJ; float2 q = clamp(p, 0, _FL);
                // wierzchołki spoza pasa zwijają się na jego krawędź
                wx = float2(_FRect.x + q.x * KJ, _FRect.y - q.y * KJ); p = q; p.x += _FSuw; float e = poziom(p), b = bed(p), gl = max(e - b, 0), lod = log2(max(.05, a.y * .0025)), y = e; float bokP = min(q.x, _FL.x - q.x), rant = smoothstep(0, 5, min(bokP, _FL.y - q.y)); float mP = _FL.y - q.y; if (_BraxWyspa.x > .5) rant = min(rant, smoothstep(0, 27, min(bokP, mP)));
                if (gl > .004) { y += zm(p, gl, lod).x; float2 wb = wal(p); wb.y = wal(p + szarp(p, e)).y; float B = wb.y; if (B > .03) { float w = wb.x; y += max(w - e, 0); y += kleby(p, off(p), B, lod, w) * smoothstep(.02, 1.1, gl) * .85; } }
                else y = b + .012;
                y *= lerp(1, rant, step(b, 0)); o.P = float4(p.x, y, p.y, gl); o.w = float3(wx.x, _FPoziom + y * KJ, wx.y); o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1)); if (_BraxWyspa.x > .5 && (bokP < 30 || mP < 46)) { float3 kd = o.w + normalize(_WorldSpaceCameraPos - o.w) * min(.9, distance(_WorldSpaceCameraPos, o.w) * .4); float4 pb = mul(UNITY_MATRIX_VP, float4(kd, 1)); o.pos.z = pb.z / pb.w * o.pos.w; } UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            float4 frag(v2f IN) : SV_Target
            {
                float2 p = IN.P.xz; float lx = p.x - _FSuw; if (lx <= .02 || p.y <= .02 || lx >= _FL.x - .02 || p.y >= _FL.y - .02) discard; float3 P = IN.P.xyz; float Gl = IN.P.w, Px = _FPx; float3 Cam = float3((_FKam.x - _FRect.x) / KJ + _FSuw, (_FKam.y - _FPoziom) / KJ, (_FRect.y - _FKam.z) / KJ), E = Cam - P; float s = length(E); float3 V = E / s; float st = s * Px, lod = log2(max(st, 1e-4)), grz = max(V.y, .03);
                float3 L = _MM127Slonce.w > .5 ? _MM127Slonce.xyz : normalize(_WorldSpaceLightPos0.xyz); L.z = -L.z; L.y = max(L.y, .05); L = normalize(L); float3 SL_ = _LightColor0.rgb * 2.75 * (_BraxWyspa.x > .5 ? .60 : 1), AMB = max(_BraxOtoczenie.rgb, 0) * 1.55 * (_BraxWyspa.x > .5 ? .85 : 1); float db = Brzeg(IN.w.xz) / KJ, c = 0;
 float lodn=log2(max(st/sqrt(grz),1e-4)); // slad piksela na wodzie, usredniony
 float e=max(.05,st*.7),gl=Gl;float bb=bed(p);
 float h0=poziom(p),hx=poziom(p+float2(e,0.0)),hz=poziom(p+float2(0.0,e)),hx1=poziom(p-float2(e,0.0)),hz1=poziom(p-float2(0.0,e));gl=max(h0-bb,0.0);
 float2 sG=float2(hx-hx1,hz-hz1)/(2.0*e);float4 z=zm(p,gl,lodn);
 float2 f=pianaS(p);float2 wb=wal(p),sz=szarp(p,h0);wb.y=wal(p+sz).y;f=lerp(f,pianaS(p+sz),1.0);float gbk=bs(tM,_FN,uvS(p)).x;f.y=max(f.y*.35*smoothstep(.55,.95,gbk),wb.y);f.x*=lerp(1.0,smoothstep(.45,.95,gbk)*.75+.25,smoothstep(.10,.30,length(sG)));float4 d=off(p);float yw=f.y>.03?max(wb.x,h0):h0;f.x=max(f.x,f.y*1.25);
 float mok=SL(tM,uvS(p),0.0).y;
 // --- piasek ---
 float bx=bed(p+float2(.1,0.0))-bed(p-float2(.1,0.0)),bz=bed(p+float2(0.0,.1))-bed(p-float2(0.0,.1));
 float3 Nb=normalize(float3(-bx/.2,1.0,-bz/.2));float gr=smoothstep(.02,1.0,mok);
 float2 zi=(SL(tN,p/.31,max(lod-log2(.31/512.0),0.0)).wy)*.10*(1.0-.85*gr);Nb=normalize(Nb+float3(zi.x,0.0,zi.y));
 float3 pa=piasekA(p,lod);pa*=1.12;pa=lerp(pa,pa*float3(.62,.60,.57),gr);
 float3 cP=pa*(SL_*max(dot(Nb,L),0.0)+AMB)*.318*1.9;
 {float F=.02+.98*pow(1.0-max(dot(Nb,V),0.0),5.0);float3 r=reflect(-V,Nb);r.y=abs(r.y);cP=lerp(cP,niebo(r,3.0),F*gr*.75);}
 float woda=smoothstep(.003,.016,gl);float3 col=cP;
 if(woda>0.0){
  float2 sl=sG+z.yz;float war=clamp(z.w+.0008+.012*smoothstep(.18,.45,length(sG)),0.0,.12);
  float3 N=normalize(float3(-sl.x,1.0,-sl.y));float3 Ng=normalize(float3(-sG.x-z.y*.35,1.0,-sG.y-z.z*.35));
  float nv0=dot(N,V),plam=SL(tN,p/float2(95.0,34.0)+T*.002,0.0).x;war*=clamp(1.0+.45*plam,.4,2.0);float szor=sqrt(war*2.0),aa=.05+szor*.9;float nvf=.5*(nv0+sqrt(nv0*nv0+aa*aa));float nv=max(nvf,.02);
  // --- swiatlo w wodzie: marsz po promieniu zalamanym ---
  float3 R=refract(-V,Ng,.752);if(dot(R,R)<.1)R=normalize(-V-float3(0.0,.4,0.0));float3 Ls=refract(-L,float3(0.0,1.0,0.0),.752);Ls=-Ls;
  float brud=clamp(f.y*.9+f.x*.10,0.0,1.0);float plyt=smoothstep(9.0,0.0,db);
  float3 sa=float3(.30,.050,.095),ss=float3(.190,.290,.205)+smoothstep(14.0,3.0,db)*float3(.10,.17,.09)+brud*float3(.55,.66,.62)+plyt*float3(.045,.05,.03);ss*=lerp(((float3)(1.0)),float3(.45,.42,.62),smoothstep(26.0,75.0,db));float bz=_BraxMorze.y;ss=lerp(ss,float3(.25,.31,.28),bz*.75);sa=lerp(sa,float3(.33,.17,.18),bz*.75);if(_BraxWyspa.x>.5){float gm=smoothstep(3.0,26.0,db);ss*=lerp(.58,.20,gm)*float3(.86,.90,1.22);sa=float3(.36,.072,.050)+float3(.16,.050,.024)*gm;}float3 stt=sa+ss; // wyspa: czystsza woda, ku morzu ciemnieje tak jak otwarte morze; pod chmurami woda szarzeje, bez neonowego turkusu
  float3 Lw=((float3)(0.0)),Tr=((float3)(1.0));float t=0.0,tk=min(gl/max(-R.y,.12)*1.6+1.0,14.0);bool kon=false;float dt=tk/12.0;
  float3 q0=float3(P.x,h0,P.z);
  [loop]for(int i=0;i<12;i++){float u=(float(i)+.5)*dt;float3 q=q0+R*u;float hh=s<24.0?wal(q.xz).x:poziomS(q.xz),b2=s<24.0?bed(q.xz):bedS(q.xz);
   if(q.y>hh+.02&&i>0&&dt*float(i)>.10){Lw+=Tr*lerp(float3(.30,.62,.46),niebo(float3(R.x,abs(R.y)+.25,R.z),5.0),smoothstep(.8,2.5,u)*.0+.18);kon=true;break;}
   if(q.y<b2){float cof=clamp((b2-q.y)/max(-R.y*dt,1e-3),0.0,1.0);float3 q2=q+R*(-cof*dt);{float tb=(q0.y+(-bed(q2.xz)))/max(-R.y,.05);tb=clamp(tb,float(i)*dt-dt,float(i)*dt+2.0*dt);Tr*=exp(-stt*(tb-float(i)*dt));q2=q0+R*tb;}
     float g2=max(wal(q2.xz).x-bed(q2.xz),0.0);float mk=max(-log2(1.0/(1.0+s*.05)),0.0)*0.0;float2 cq=q2.xz+Ls.xz/Ls.y*g2;
     float k1=ZL(1,cq.yx*float2(-1.0,1.0)/7.3+.3,max(lodn+4.0,0.0)).x,ka;
     float lz=max(lodn-log2(3.7/512.0),.6);float2 ca=cq/3.7+.1,cb=float2(.8*cq.x-.6*cq.y,.6*cq.x+.8*cq.y)/5.9+.4,eb=float2(.0075,.0);
     float d1=ZL(2,ca+eb.xy,lz).y-ZL(2,ca-eb.xy,lz).y+ZL(2,ca+eb.yx,lz).z-ZL(2,ca-eb.yx,lz).z,d2=ZL(2,cb+eb.xy,lz).y-ZL(2,cb-eb.xy,lz).y+ZL(2,cb+eb.yx,lz).z-ZL(2,cb-eb.yx,lz).z;
     ka=clamp(1.0-(d1+d2)*1.1*smoothstep(.02,.4,g2)*exp(-g2*1.6),.75,1.8);
     float3 sun=SL_*Ls.y*exp(-stt*g2/Ls.y)*.92*ka,am=AMB*exp(-stt*g2*1.1);float3 a=piasekA(q2.xz,lodn)*lerp(float3(.72,.70,.66),float3(.90,.95,.84),smoothstep(.01,.30,g2));
     Lw+=Tr*a*(sun+am)*.318*1.9;kon=true;break;}
   float2 sq=q.xz+Ls.xz/Ls.y*max(hh-q.y,0.0);float gs=max(poziomS(sq)-q.y,0.0)/Ls.y;
   float3 J=SL_*exp(-(sa+ss*.35)*gs)*.150+AMB*exp(-(sa+ss*.3)*max(hh-q.y,0.0)*1.2)*.225;
   float3 dT=exp(-stt*dt);Lw+=Tr*ss/stt*(1.0-dT)*J*2.1;Tr*=dT;}
  if(!kon)Lw+=Tr*float3(.018,.105,.115)*(SL_.g*.55+.4);
  Lw=lerp(Lw,dot(Lw,float3(.3,.5,.2))*float3(.84,1.0,.95),bz*.55);
  // --- odbicie nieba ---
  float Fr=.02+.98*pow(1.0-min(nvf,1.0),5.0);Fr*=lerp(1.0,.80,smoothstep(.02,.12,szor));float3 r=reflect(-V,N);float up=r.y,dolem=smoothstep(.06,-.40,up),am=.05+szor*.7;r.y=.5*(up+sqrt(up*up+am*am))+szor*1.1;
  float3 od=niebo(r,clamp(1.5+szor*18.0,1.5,6.0));od=lerp(od,Lw*.9,dolem);
  col=lerp(Lw,od,clamp(Fr,0.0,1.0));
  // --- blask slonca ---
  float3 H=normalize(L+V);float nh=max(dot(N,H),0.0),al=max(war*2.0,.0011);float c2h=nh*nh;float D=exp(-(1.0-c2h)/(c2h*al))/(3.14159*al*c2h*c2h);
  float Fh=.02+.98*pow(1.0-max(dot(H,V),0.0),5.0);col+=SL_*min(D*Fh/(4.0*max(nv,.12))*max(dot(N,L),0.0),9.0)*.55*(1.0-clamp(f.x,0.0,1.0)*.8);
  // --- piana ---
  float Fg=clamp(f.x*.92,0.0,1.25);float dal=smoothstep(1.0,4.5,lodn+8.0);
  c=smuga(p,d,Fg*1.02-.03,lodn,3.7,((float2)(0.0))) ;float c2=smuga(p.yx*float2(1.0,-1.0),d.yxwz*float4(1.0,-1.0,1.0,-1.0),Fg*1.05-.02,lodn,1.45,float2(.2,.6));
  c=clamp(c*(.35+.75*c2)+.0,0.0,1.0);c*=smoothstep(.02,.16,f.x);
  float gr2=smoothstep(.06,.75,f.y);float tpg=lerp(SL(tP,(p+float2(0.0,yw*1.1)+d.zw)/2.3+.7,max(lodn-log2(2.3/2048.0),0.0)).x,SL(tP,(p+float2(0.0,yw*1.1)+d.xy)/2.3+.21,max(lodn-log2(2.3/2048.0),0.0)).x,WG);c=max(c*(1.0-.5*gr2),smoothstep(tpg-.30,tpg+.30,gr2*1.45-.12)*smoothstep(.05,.35,gr2));
  // brzeg wody: cienka linia piany
  float gg=length(float2(poziom(p+float2(.1,0.0))-bed(p+float2(.1,0.0))-gl,poziom(p+float2(0.0,.1))-bed(p+float2(0.0,.1))-gl))*10.0;
  float lin=(1.0-smoothstep(.010,.060,gl))*smoothstep(.003,.010,gl)*smoothstep(.02,.09,gg)*smoothstep(-.5,.9,SL(tN,p/1.1,0.0).y+2.2*f.x);c=max(c,lin*.8);
  if(c>.003){
   float eg=max(.022,st*.9);float B=f.y;float4 dx=off(p+float2(eg,0.0)),dz=off(p+float2(0.0,eg));float ll=log2(eg*.7),hk=smoothstep(.02,1.1,gl);
   float k0=kleby(p,d,B,ll,yw),yx=max(wal(p+float2(eg,0.0)).x,poziom(p+float2(eg,0.0))),yz=max(wal(p+float2(0.0,eg)).x,poziom(p+float2(0.0,eg))),kx=kleby(p+float2(eg,0.0),dx,B,ll,yx),kz=kleby(p+float2(0.0,eg),dz,B,ll,yz);float2 sW=clamp(float2(yx-yw,yz-yw)/eg,-2.5,2.5);
   float l3=max(lodn-log2(3.7/2048.0),1.0);float2 pw=p+float2(0.0,yw*1.25);float2 u1=(pw+d.zw)/3.7,u2=(pw+d.xy)/3.7+.43;float dd=exp2(l3)/2048.0;
   
#define TP(o) lerp(SL(tP,u1+o,l3).x,SL(tP,u2+o,l3).x,WG)
   float kd=max(st*1.2,.006);float2 kq=float2(pw+lerp(d.zw,d.xy,step(.5,WG)))/.62;float ld=max(log2(max(st,1e-4))-log2(.62/1024.0),0.0);float q0k=SL(tK,kq,ld).x,qx=SL(tK,kq+float2(kd/.62,0.0),ld).x,qz=SL(tK,kq+float2(0.0,kd/.62),ld).x;float2 dk=float2(qx-q0k,qz-q0k)*.013/kd*smoothstep(.25,.8,B);float m0=TP(((float2)(0.0))),mx=TP(float2(dd,0.0)),mz=TP(float2(0.0,dd));float ws=.0035/(dd*3.7);
   float3 Nf=normalize(float3(-sW.x*.8-clamp((kx-k0)/eg,-3.0,3.0)*.50*hk+(mx-m0)*ws-dk.x,1.0,-sW.y*.8-clamp((kz-k0)/eg,-3.0,3.0)*.50*hk+(mz-m0)*ws-dk.y));
   float dif=clamp((dot(Nf,L)+.75)/1.75,0.0,1.0);
   // cien od grzywy
   float cie=1.0;float y0=P.y+.03;for(int i=1;i<=6;i++){float u=.11*float(i)*float(i)*.45+.04;float2 q=p+L.xz*u;float hh=poziomS(q)+smoothstep(.05,.9,SL(tF,uvS(q),0.0).y)*.16;cie=min(cie,1.0-clamp((hh-y0-L.y*u-.03)/(.20+u*.30),0.0,1.0));}
   float gB=smoothstep(.2,.8,B);float wys=clamp((yw-SL(tS,uvS(p-float2(0.0,1.4)),0.0).x)/.55,0.0,1.0);float wn=clamp(1.0+gB*(-.26+wys*.24+k0*.9+(q0k-.5)*.42)-(m0-.45)*.14*smoothstep(.3,1.0,f.x),.55,1.15);
   float3 bi=float3(.93,.95,.945)*(SL_*dif*lerp(.46,1.0,cie)*1.02+AMB*(.75+.25*Nf.y)*1.45+SL_*float3(.24,.27,.25))*.318*wn;
   bi*=1.30*lerp(float3(.74,.88,.95),((float3)(1.0)),smoothstep(.55,.9,wn));float gest=lerp(.55,.97,smoothstep(.2,1.1,f.y+f.x*.6));
   col=lerp(col,bi,clamp(c*gest,0.0,1.0));}
  }

                float alfa = max(smoothstep(.003, .055, gl), saturate(c));
                float4 wy = woda > 0 ? float4(col * .68, alfa) : float4(cP * .10 + niebo(reflect(-V, Nb), 3) * .18, mok * .42); if (wy.a < .004) discard;
                float rantA = smoothstep(.02, 2.5, min(min(lx, _FL.x - lx), _FL.y - p.y)); wy.a *= woda > 0 && bb < -.3 ? 1 : rantA; if (_BraxWyspa.x > .5) { float bk = min(lx, _FL.x - lx); wy.a *= smoothstep(1, 27, bk + (SL(tN, p / 9.1, 0).x) * 5); float mk = _FL.y - p.y; wy.a *= smoothstep(1.5, 40, mk + (SL(tN, p / 61, 0).x * 6 + SL(tN, p / 17, 0).x * 2.5) * smoothstep(2, 12, mk)); }      // ku otwartemu morzu płycizna przechodzi w głębię szerokim, nierównym pasem, bez prostej kreski (właściciel 28.12, 17:38); barwa wody taka sama jak w mieście
                { float2 sz = SL(tN, p / 6.3, 0).xy, s2 = SL(tN, p / 1.7, 0).xy; wy.a *= smoothstep(.2, 2.6, p.y - 1.2 + sz.x * 1.6 + s2.y * .5); }      // przy lądzie mokry piasek kończy się nierówno, nigdy linią prostą (właściciel 26.12, 04:24)
                if (wy.a < .004) discard; UNITY_APPLY_FOG(IN.fogCoord, wy); return wy;
            }
            ENDCG
        }
        Pass // dno z pola brzegu → metry względem poziomu morza
        {
            ZTest Always ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 4.5
            float4 frag(v2f_img i) : SV_Target
            {
                float2 w = float2(_FRect.x + i.uv.x * _FRect.z, _FRect.y - i.uv.y * _FRect.w), uv = (w - _BrzegRect.xy) * _BrzegRect.zw; float b = 0, sw = 0; [loop] for (int a = -2; a <= 2; a++) [loop] for (int c = -2; c <= 2; c++) { float v = exp(-.4 * (a * a + c * c)); b += v * tex2Dlod(_Brzeg, float4(uv + float2(a, c) * .35 * KJ * _BrzegRect.zw, 0, 0)).g; sw += v; }
                b = (b / sw - _FPoziom) / KJ; float y = i.uv.y * _FRect.w / KJ, dal = y - (_FRect.w / KJ - 34); b = lerp(b, -2.3, smoothstep(0, 14, dal)); b = max(b, -2.6);
                b += .30 * exp(-pow((tex2Dlod(_Brzeg, float4(uv, 0, 0)).r / KJ - 24 - 2.2 * sin(w.x * .021) - 1.4 * sin(w.x * .047 + 2)) / 4.6, 2)) * step(b, 0); return b;
            }
            ENDCG
        }
    }
    Fallback Off
}
