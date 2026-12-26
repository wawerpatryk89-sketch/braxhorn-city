#ifndef MM_CLAUDE_SHADERS_CLAUDEWORLDGROUND_SHADER
#define MM_CLAUDE_SHADERS_CLAUDEWORLDGROUND_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
TEXTURE2D(_ARM); SAMPLER(sampler_ARM);
CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float _Tile;
    float _MacroTile;
    float _MacroMix;
    float _BumpScale;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _BumpMap_ST, _BumpMap_TexelSize;
    float4 _ARM_ST, _ARM_TexelSize;
CBUFFER_END
struct Input { float3 worldPos; } ;
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.worldPos.xz / _Tile;
            float2 uvM = IN.worldPos.xz / _MacroTile + float2(.37, .11);
            fixed4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
            fixed3 m = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvM).rgb;
            c.rgb = lerp(c.rgb, c.rgb * (m * 1.6), _MacroMix);
            fixed3 arm = SAMPLE_TEXTURE2D(_ARM, sampler_ARM, uv).rgb;
            o.Albedo = c.rgb * _Color.rgb;
            o.Normal = UnpackScaleNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
            o.Metallic = 0;
            o.Smoothness = saturate(1 - arm.g);
            o.Occlusion = arm.r;
            o.Alpha = 1;
        }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.worldPos = d.ws;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
#endif
