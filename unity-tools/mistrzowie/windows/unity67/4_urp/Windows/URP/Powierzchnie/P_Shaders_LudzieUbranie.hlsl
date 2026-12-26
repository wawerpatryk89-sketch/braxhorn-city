#ifndef MM_CLAUDE_SHADERS_LUDZIEUBRANIE_SHADER
#define MM_CLAUDE_SHADERS_LUDZIEUBRANIE_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#define MM_BEZ_POGODY
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
CBUFFER_START(UnityPerMaterial)
    float _Glossiness;
    float4 _Odcien;
    float _OdcienSila;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _BumpMap_ST, _BumpMap_TexelSize;
CBUFFER_END
struct Input { float2 uv_MainTex; } ;
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex);
            half y = dot(c.rgb, half3(.299, .587, .114));
            half3 nowy = saturate(_Odcien.rgb * y * 1.7);
            o.Albedo = lerp(c.rgb, nowy, saturate(c.a * _OdcienSila));
            o.Normal = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv_MainTex));
            o.Smoothness = _Glossiness;
            o.Metallic = 0;
            o.Alpha = 1;
        }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
#endif
