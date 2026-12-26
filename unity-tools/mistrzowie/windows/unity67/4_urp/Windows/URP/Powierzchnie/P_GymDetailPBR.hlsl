#ifndef MM_GYMDETAILPBR_SHADER
#define MM_GYMDETAILPBR_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
TEXTURE2D(_RoughnessMap); SAMPLER(sampler_RoughnessMap);
CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float _BumpScale;
    float _Smoothness;
    float _Metallic;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _BumpMap_ST, _BumpMap_TexelSize;
    float4 _RoughnessMap_ST, _RoughnessMap_TexelSize;
CBUFFER_END
struct Input {float2 uv_MainTex;float2 uv_BumpMap;float2 uv_RoughnessMap;} ;
  void surf(Input IN,inout SurfaceOutputStandard o)
  {
   o.Albedo=SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex,IN.uv_MainTex).rgb*_Color.rgb;
   half3 normal=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap,IN.uv_BumpMap));
   normal.xy*=_BumpScale;o.Normal=normalize(normal);
   half roughness=SAMPLE_TEXTURE2D(_RoughnessMap, sampler_RoughnessMap,IN.uv_RoughnessMap).r;
   o.Smoothness=saturate(_Smoothness*(1+(.75-roughness)*.8));
   o.Metallic=_Metallic;o.Occlusion=1;o.Emission=0;o.Alpha=1;
  }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; IN.uv_BumpMap = d.uv.xy * _BumpMap_ST.xy + _BumpMap_ST.zw; IN.uv_RoughnessMap = d.uv.xy * _RoughnessMap_ST.xy + _RoughnessMap_ST.zw;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
#endif
