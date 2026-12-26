#ifndef BRAX_MORZE_WSPOLNE
#define BRAX_MORZE_WSPOLNE
// wspólne dla wody i pyłu znad fal: odczyt symulacji (Fale.compute), kłęby piany, niebo
    #include "UnityCG.cginc"
    #include "Lighting.cginc"
    Texture2D<float4> tS, tM, tD, tN; Texture2D<float2> tF; Texture2D<float> tB, tP, tK; Texture2DArray<float4> tZ; SamplerState sampler_trilinear_repeat, sampler_linear_clamp;
    float4 _BraxMorze, _BraxOtoczenie, _FRect, _FKam, _BrzegRect; float _FPoziom, _FPx, T, WG, _FSuw; sampler2D _Brzeg, _SkyPanorama; float _SkyRotation, _SkyExposure;
    #define MM127_ODBICIE
    #include "Assets/Mistrzowie/MM127Doba.cginc"
    static const float KJ = 1.2944444; static const float2 _FL = _FRect.zw / KJ, _FN = round(_FL / .125);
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
// kłęby piany mają być miękkie jak wata, a nie jak pognieciony papier: najdrobniejszy szczegół bryły to ok. 9 cm, resztę robi rysunek piany
float kl(float2 q,float t,float s){return SL(tK,q/t,max(max(s,-3.5)+log2(1024.0/t),0.0)).x;}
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

#endif
