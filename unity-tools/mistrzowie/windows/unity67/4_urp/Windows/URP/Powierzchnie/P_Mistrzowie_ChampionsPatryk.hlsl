#ifndef MM_MISTRZOWIE_CHAMPIONSPATRYK_SHADER
#define MM_MISTRZOWIE_CHAMPIONSPATRYK_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#define MM_BEZ_POGODY
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
TEXTURE2D(_Orm); SAMPLER(sampler_Orm);
CBUFFER_START(UnityPerMaterial)
    float _BumpScale;
    float _RoughnessFloor;
    float _RoughnessCeiling;
    float _MetallicScale;
    float _OcclusionStrength;
    float4 _Color;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _BumpMap_ST, _BumpMap_TexelSize;
    float4 _Orm_ST, _Orm_TexelSize;
CBUFFER_END
struct Input{float2 uv_MainTex;float2 uv_BumpMap;} ;
  void surf(Input IN,inout SurfaceOutputStandard o){
   float3 c=SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex,IN.uv_MainTex).rgb*_Color.rgb;float3 orm=SAMPLE_TEXTURE2D(_Orm, sampler_Orm,IN.uv_MainTex).rgb;
   o.Albedo=c;float3 n=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap,IN.uv_BumpMap));n.xy*=_BumpScale;o.Normal=normalize(n);
   o.Metallic=saturate(orm.b*_MetallicScale);
   o.Smoothness=1-clamp(orm.g,_RoughnessFloor,_RoughnessCeiling);
   o.Occlusion=lerp(1,orm.r,_OcclusionStrength);
   o.Emission=0;o.Alpha=1;
  }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; IN.uv_BumpMap = d.uv.xy * _BumpMap_ST.xy + _BumpMap_ST.zw;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
#endif
