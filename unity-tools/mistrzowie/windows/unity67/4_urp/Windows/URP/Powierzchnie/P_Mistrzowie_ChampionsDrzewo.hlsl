#ifndef MM_MISTRZOWIE_CHAMPIONSDRZEWO_SHADER
#define MM_MISTRZOWIE_CHAMPIONSDRZEWO_SHADER
// Drzewa (wzory ze starego shadera, światło liczy URP).
#define MM_PRZESWIT
#define MM_CIECIE
#define MM_WIATR
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float _Cutoff;
    float _Glossiness;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _BumpMap_ST, _BumpMap_TexelSize;
CBUFFER_END
struct Input { float2 uv_MainTex; half facing; } ;
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb; o.Alpha = c.a;
            fixed3 n = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv_MainTex));
            n.z *= IN.facing > 0 ? 1 : -1;                 
            o.Normal = n; o.Metallic = 0; o.Smoothness = _Glossiness;
        }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; IN.facing = d.przod ? 1. : -1.;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal); s.ciecie = o.Alpha - _Cutoff;
    s.przeswit = .35; s.owiniecie = .3;
}
float MMCiecie(MMDane d) { MMPow p = MMPusta(d); MMPowierzchnia(d, p); return p.ciecie; }
#endif
