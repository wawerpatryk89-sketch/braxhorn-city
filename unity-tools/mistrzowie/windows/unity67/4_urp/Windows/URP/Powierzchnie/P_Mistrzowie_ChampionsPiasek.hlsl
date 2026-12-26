#ifndef MM_MISTRZOWIE_CHAMPIONSPIASEK_SHADER
#define MM_MISTRZOWIE_CHAMPIONSPIASEK_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
TEXTURE2D(_Mokry); SAMPLER(sampler_Mokry);
TEXTURE2D(_MokryBump); SAMPLER(sampler_MokryBump);
TEXTURE2D(_Szum); SAMPLER(sampler_Szum);
CBUFFER_START(UnityPerMaterial)
    float4 _SuchyTint;
    float4 _MokryTint;
    float4 _Kafle;
    float _Poziom;
    float4 _Mokro;
    float4 _Ubity;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _BumpMap_ST, _BumpMap_TexelSize;
    float4 _Mokry_ST, _Mokry_TexelSize;
    float4 _MokryBump_ST, _MokryBump_TexelSize;
    float4 _Szum_ST, _Szum_TexelSize;
CBUFFER_END
struct Input { float3 worldPos; } ;
        float3 Gl(float4 t) { return t.xyz * 2 - 1; } 
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 w = IN.worldPos.xz;
            float h = IN.worldPos.y - _Poziom;
            float2 u1 = w / _Kafle.x;
            float2 u2 = float2(dot(w, float2(.292, .956)), dot(w, float2(-.956, .292))) / _Kafle.y + float2(.31, .67);
            float mixk = smoothstep(.35, .65, SAMPLE_TEXTURE2D(_Szum, sampler_Szum, w / 90).g);
            float2 uw = w / _Kafle.w;
            float3 dry = lerp(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, u1).rgb, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, u2).rgb, mixk) * _SuchyTint.rgb;
            float3 wet = SAMPLE_TEXTURE2D(_Mokry, sampler_Mokry, uw).rgb * _MokryTint.rgb;
            float3 n1 = Gl(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, u1)), n2 = Gl(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, u2));
            n2.xy = float2(.292 * n2.x - .956 * n2.y, .956 * n2.x + .292 * n2.y);
            float3 nd = normalize(lerp(n1, n2, mixk));
            float3 nw = Gl(SAMPLE_TEXTURE2D(_MokryBump, sampler_MokryBump, uw));
            float n = SAMPLE_TEXTURE2D(_Szum, sampler_Szum, w / 9).g;
            float wk = 1 - smoothstep(_Mokro.x - .04, _Mokro.x + .04, h + (n - .5) * .10);
            float damp = 1 - smoothstep(_Mokro.x + .04, _Mokro.y + .13, h + (n - .5) * .16);
            float3 wetAlb = dry * float3(.60, .61, .65) * lerp(float3(1, 1, 1), wet / max(dot(wet, float3(.333, .333, .333)), .001), .35);
            o.Albedo = lerp(dry * lerp(1, .90, damp), lerp(wetAlb, wet, .25), wk);
            float3 nn = normalize(lerp(nd, normalize(lerp(nd, float3(0, 0, 1), .45) + nw * float3(.5, .5, 0)), wk));
            o.Normal = normalize(lerp(float3(0, 0, 1), nn, .8));
            o.Metallic = 0;
            o.Albedo *= _Ubity.x;
            float gl = max(-h, 0);
            if (gl > 0)
            {
                float podW = saturate(gl / .08);
                float3 T = exp(-gl * float3(.30, .085, .055));
                float c1 = SAMPLE_TEXTURE2D(_Szum, sampler_Szum, w / 3.1 + _Time.y * float2(.021, .013)).r;
                float c2 = SAMPLE_TEXTURE2D(_Szum, sampler_Szum, w / 3.7 - _Time.y * float2(.017, -.019)).r;
                float caus = smoothstep(.45, .8, min(c1, c2)) * exp(-gl * .12);
                o.Albedo = lerp(o.Albedo, o.Albedo * T, podW);
                o.Emission = o.Albedo * caus * 1.3 * podW;
            }
            o.Smoothness = saturate(lerp(.08, .62, wk) + _Ubity.y);
            o.Occlusion = 1;
            o.Alpha = 1;
        }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.worldPos = d.ws;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
#endif
