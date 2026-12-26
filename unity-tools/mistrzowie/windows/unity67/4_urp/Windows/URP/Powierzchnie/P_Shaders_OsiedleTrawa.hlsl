#ifndef MM_CLAUDE_SHADERS_OSIEDLETRAWA_SHADER
#define MM_CLAUDE_SHADERS_OSIEDLETRAWA_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);
TEXTURE2D(_SoilTex); SAMPLER(sampler_SoilTex);
TEXTURE2D(_SoilBump); SAMPLER(sampler_SoilBump);
TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float4 _Dry;
    float _Tile;
    float _MacroTile;
    float _MacroMix;
    float _DryMix;
    float _Stripe;
    float _StripeMix;
    float _BumpScale;
    float _Gloss;
    float _MacroMean;
    float _DryMean;
    float _DryThr;
    float _DryGain;
    float _SoilTile;
    float4 _SoilTint;
    float4 _MaskRect;
    float _SoilMix;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _BumpMap_ST, _BumpMap_TexelSize;
    float4 _MetallicGlossMap_ST, _MetallicGlossMap_TexelSize;
    float4 _OcclusionMap_ST, _OcclusionMap_TexelSize;
    float4 _SoilTex_ST, _SoilTex_TexelSize;
    float4 _SoilBump_ST, _SoilBump_TexelSize;
    float4 _Mask_ST, _Mask_TexelSize;
CBUFFER_END
struct Input { float3 worldPos; } ;
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 w = IN.worldPos.xz;
            float2 r = float2(w.x * .825 - w.y * .565, w.x * .565 + w.y * .825);
            float2 uv = r / _Tile;
            fixed4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
            fixed3 c2 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, w / (_Tile * 2.7) + float2(.31, .77)).rgb;
            c.rgb = lerp(c.rgb, (c.rgb + c2) * .5, .35);
            fixed3 macro = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, w / _MacroTile + float2(.37, .11)).rgb;
            float lum = dot(macro, float3(.3, .59, .11));
            c.rgb *= 1 + (min(lum / _MacroMean, 2.5) - 1) * _MacroMix;
            float dry = saturate((SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, w / (_MacroTile * 2.3) + float2(.71, .29)).g / _DryMean - _DryThr) * _DryGain);
            c.rgb = lerp(c.rgb, c.rgb * _Dry.rgb, dry * _DryMix);
            float stripe = step(.5, frac(w.x / (_Stripe * 2)));
            c.rgb *= 1 + (stripe - .5) * 2 * _StripeMix;
            float3 grass = c.rgb * _Color.rgb;
            float3 nGrass = UnpackScaleNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
            float m = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, (w - _MaskRect.xy) * _MaskRect.zw).r;
            float soil = saturate((m * 1.25 + (lum / _MacroMean - 1) * .25 * saturate(m * 4) - .08) * _SoilMix);
            float2 su = r / _SoilTile;
            float3 dirt = SAMPLE_TEXTURE2D(_SoilTex, sampler_SoilTex, su).rgb * _SoilTint.rgb;
            o.Albedo = lerp(grass, dirt, soil);
            o.Normal = normalize(lerp(nGrass, UnpackNormal(SAMPLE_TEXTURE2D(_SoilBump, sampler_SoilBump, su)), soil));
            o.Metallic = 0;
            o.Smoothness = lerp(SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uv).a * _Gloss, .12, soil);
            o.Occlusion = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, uv).r;
            o.Alpha = 1;
        }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.worldPos = d.ws;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
#endif
