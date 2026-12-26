#ifndef MM_WINDOWS_RESTAURACJA_RESOURCES_RESTAURACJAV3_MATERIAL_SHADER
#define MM_WINDOWS_RESTAURACJA_RESOURCES_RESTAURACJAV3_MATERIAL_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#define MM_CIECIE
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_MR); SAMPLER(sampler_MR);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
TEXTURE2D(_Swiatlo); SAMPLER(sampler_Swiatlo);
CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float _Szorst;
    float _Metal;
    float _BumpScale;
    float _Swiecenie;
    float _Lampy;
    float4 _Meszek;
    float _Cutoff;
    float _Cull;
    float _A2C;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _MR_ST, _MR_TexelSize;
    float4 _BumpMap_ST, _BumpMap_TexelSize;
    float4 _Swiatlo_ST, _Swiatlo_TexelSize;
CBUFFER_END
half4 _MM127Doba;                                              
        struct Input { float2 uv_MainTex; float4 color; float3 viewDir; half facing; } ;
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex) * _Color;
            #if _LISCIE
                clip(c.a - _Cutoff * .5);
                o.Alpha = saturate((c.a - _Cutoff) / max(fwidth(c.a), 1e-3) + .5);
            #else
                o.Alpha = 1;
            #endif
            half3 m = SAMPLE_TEXTURE2D(_MR, sampler_MR, IN.uv_MainTex).rgb;
            half3 n = half3(0,0,1);
            #if _WYPUKLE
                n = UnpackScaleNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv_MainTex), _BumpScale);
            #endif
            n.z *= IN.facing > 0 ? 1 : -1;
            o.Normal = n;
            half metal = m.b * _Metal;
            half3 lampy = IN.color.rgb * IN.color.rgb * _Lampy * lerp(.72, 1.1, saturate(max(_MM127Doba.z, _MM127Doba.w)));
            lampy = lampy * (1 + lampy * .06) / (1 + lampy * .42);     
            half3 baza = c.rgb;
            #if _TKANINA
                half brzeg = 1 - saturate(dot(normalize(IN.viewDir), n)); baza += _Meszek.rgb * brzeg * brzeg * brzeg;
            #endif
            o.Albedo = c.rgb;
            o.Metallic = metal;
            o.Smoothness = 1 - saturate(m.g * _Szorst);
            o.Occlusion = lerp(.22, 1, IN.color.a);
            o.Emission = baza * lampy * lerp(1, .8, metal) + SAMPLE_TEXTURE2D(_Swiatlo, sampler_Swiatlo, IN.uv_MainTex).rgb * _Swiecenie;
        }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; IN.color = d.kol; IN.viewDir = MMWidTS(d); IN.facing = d.przod ? 1. : -1.;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
float MMCiecie(MMDane d) { MMPow p = MMPusta(d); MMPowierzchnia(d, p); return p.ciecie; }
#endif
