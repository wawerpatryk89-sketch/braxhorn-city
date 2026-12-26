#ifndef MM_KICKBOXING_PAINTEDBRICKMURAL_SHADER
#define MM_KICKBOXING_PAINTEDBRICKMURAL_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_BrickTex); SAMPLER(sampler_BrickTex);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
CBUFFER_START(UnityPerMaterial)
    float _PaintOpacity;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _BrickTex_ST, _BrickTex_TexelSize;
    float4 _BumpMap_ST, _BumpMap_TexelSize;
CBUFFER_END
struct Input { float2 uv_MainTex; float2 uv2_BrickTex; } ;
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            half3 pigment = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex,IN.uv_MainTex).rgb;
            half3 brick = SAMPLE_TEXTURE2D(_BrickTex, sampler_BrickTex,IN.uv2_BrickTex).rgb;
            float2 edgeUv = min(IN.uv_MainTex,1.0-IN.uv_MainTex);
            float physicalEdge = min(edgeUv.x*2.5016287,edgeUv.y);
            float hashSeed=dot(floor(IN.uv2_BrickTex*83.0),float2(12.9898,78.233));
            half noise=frac(sin(hashSeed)*43758.5453);
            half roughEdge=saturate((physicalEdge+noise*.014-.028)*31.0);
            half coat=saturate(_PaintOpacity*roughEdge);
            o.Albedo=lerp(brick,pigment,coat);
            o.Normal=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap,IN.uv2_BrickTex));
            o.Metallic=0;
            o.Smoothness=.12;
            o.Occlusion=1.0;
            o.Emission=pigment*(.10*coat);
            o.Alpha=1;
        }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; IN.uv2_BrickTex = d.uv.zw * _BrickTex_ST.xy + _BrickTex_ST.zw;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
#endif
