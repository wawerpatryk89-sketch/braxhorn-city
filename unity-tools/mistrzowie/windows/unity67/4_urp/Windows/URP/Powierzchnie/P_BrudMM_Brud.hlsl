#ifndef MM_WINDOWS_ZYCIE_RESOURCES_BRUDMM_BRUD_SHADER
#define MM_WINDOWS_ZYCIE_RESOURCES_BRUDMM_BRUD_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#define MM_PRZEZROCZYSTE true
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
CBUFFER_START(UnityPerMaterial)
    float _Brud;
CBUFFER_END
float _Dol, _Wys; float4x4 _Auto;
        struct Input { float3 worldPos; float3 worldNormal; } ;
        float los(float3 p) { p = frac(p * .3183099 + .1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); } 
        float szum(float3 x)
        {
            float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(los(i), los(i + float3(1,0,0)), f.x), lerp(los(i + float3(0,1,0)), los(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(los(i + float3(0,0,1)), los(i + float3(1,0,1)), f.x), lerp(los(i + float3(0,1,1)), los(i + float3(1,1,1)), f.x), f.y), f.z);
        } 
        void surf(Input IN, inout SurfaceOutput o)
        {
            float3 p = mul(_Auto, float4(IN.worldPos, 1)).xyz + 40.0; float h = saturate((IN.worldPos.y - _Dol) / _Wys);
            float duzy = szum(p * 2.3), sr = szum(p * 8.0), maly = szum(p * float3(34, 21, 34)), n = duzy * .5 + sr * .32 + maly * .18;
            float kurz = _Brud * (.2 + .55 * n + .16 * saturate(IN.worldNormal.y)) * lerp(1, .6, h);          
            float bloto = saturate((_Brud * 1.15 - .25 - h * 1.7 + (n - .5) * 1.1) * 3.2);                    
            float krople = smoothstep(.74, .8, maly * .6 + sr * .4 + _Brud * .12 - h * .25) * _Brud;
            float m = saturate(bloto + krople * .7);
            o.Albedo = lerp(half3(.40, .345, .27), half3(.165, .118, .078), m) * (.8 + .4 * maly);
            o.Alpha = saturate(kurz * .8 + m * .82);
        }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.worldPos = d.ws; IN.worldNormal = normalize(d.n);
    SurfaceOutput o = (SurfaceOutput)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.gladkosc = .12; s.zaciem = lerp(.35, 1., saturate(d.zap.y)); s.n = normalize(d.n);
}
#endif
