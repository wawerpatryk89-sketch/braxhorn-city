#ifndef MM_MISTRZOWIE_CHAMPIONSGRASS_SHADER
#define MM_MISTRZOWIE_CHAMPIONSGRASS_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#define MM_WLASNE
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
TEXTURE2D(_ARM); SAMPLER(sampler_ARM);
TEXTURE2D(_SoilTex); SAMPLER(sampler_SoilTex);
TEXTURE2D(_SoilBump); SAMPLER(sampler_SoilBump);
TEXTURE2D(_SoilARM); SAMPLER(sampler_SoilARM);
TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
CBUFFER_START(UnityPerMaterial)
    float _Blade;
    float _Cull;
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
    float4 _ARM_ST, _ARM_TexelSize;
    float4 _SoilTex_ST, _SoilTex_TexelSize;
    float4 _SoilBump_ST, _SoilBump_TexelSize;
    float4 _SoilARM_ST, _SoilARM_TexelSize;
    float4 _Mask_ST, _Mask_TexelSize;
CBUFFER_END
struct Input { float3 worldPos; } ;
        void vert(inout appdata_full v)
        {
            if (_Blade > .5)
            {
                float3 root = mul(UNITY_MATRIX_M, float4(0,0,0,1)).xyz;
                float fade = saturate((22.0-distance(root.xz,_WorldSpaceCameraPos.xz))/10.0);
                v.vertex.y *= fade;
            }
        } 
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
            float3 nGrass = normalize(float3((SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv).xy * 2 - 1) * _BumpScale, SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv).z * 2 - 1));
            nGrass.xy = float2(.825*nGrass.x+.565*nGrass.y,-.565*nGrass.x+.825*nGrass.y);
            float2 uvMaski = (w - _MaskRect.xy) * _MaskRect.zw;
            float m = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, uvMaski).r;
            m *= all(uvMaski >= 0.0) && all(uvMaski <= 1.0) ? 1.0 : 0.0;
            float soil = saturate((m * 1.25 + (lum / _MacroMean - 1) * .25 * saturate(m * 4) - .08) * _SoilMix);
            float2 su = r / _SoilTile;
            float3 dirt = SAMPLE_TEXTURE2D(_SoilTex, sampler_SoilTex, su).rgb * _SoilTint.rgb;
            o.Albedo = lerp(grass, dirt, soil);
            float3 nSoil = normalize(SAMPLE_TEXTURE2D(_SoilBump, sampler_SoilBump, su).xyz * 2 - 1);
            nSoil.xy = float2(.825*nSoil.x+.565*nSoil.y,-.565*nSoil.x+.825*nSoil.y);
            o.Normal = normalize(lerp(nGrass, nSoil, soil));
            if (_Blade > .5) o.Normal = float3(0,0,1);
            o.Metallic = 0;
            o.Smoothness = lerp((1-SAMPLE_TEXTURE2D(_ARM, sampler_ARM, uv).g) * _Gloss, .12, soil);
            o.Occlusion = lerp(SAMPLE_TEXTURE2D(_ARM, sampler_ARM, uv).r, SAMPLE_TEXTURE2D(_SoilARM, sampler_SoilARM, su).r, soil);
            o.Alpha = 1;
        }
void MMWierzcholek(inout MMWierz w, out float4 wl1, out float4 wl2)
{
    wl1 = wl2 = 0.; appdata_full v; v.vertex = float4(w.pos.xyz, 1.); v.tangent = w.tangent; v.normal = w.normal; v.texcoord = float4(w.uv0, 0., 0.); v.texcoord1 = float4(w.uv1, 0., 0.); v.texcoord2 = float4(w.uv2, 0., 0.); v.texcoord3 = w.zap3; v.color = w.kol;
    vert(v); 
    w.pos = v.vertex; w.tangent = v.tangent; w.normal = v.normal; w.uv0 = v.texcoord.xy; w.uv1 = v.texcoord1.xy; w.kol = v.color;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.worldPos = d.ws;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
#endif
