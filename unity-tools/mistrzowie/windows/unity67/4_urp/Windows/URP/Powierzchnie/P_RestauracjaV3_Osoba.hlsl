#ifndef MM_WINDOWS_RESTAURACJA_RESOURCES_RESTAURACJAV3_OSOBA_SHADER
#define MM_WINDOWS_RESTAURACJA_RESOURCES_RESTAURACJAV3_OSOBA_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#define MM_CIECIE
#define MM_BEZ_POGODY
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_MR); SAMPLER(sampler_MR);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float _Szorst;
    float _Metal;
    float _BumpScale;
    float _Skora;
    float _Lampy;
    float _Cutoff;
    float _Cull;
    float _A2C;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _MR_ST, _MR_TexelSize;
    float4 _BumpMap_ST, _BumpMap_TexelSize;
CBUFFER_END
half4 _L0, _L1, _L2, _L3, _L4, _L5;                             
        half4 _MM127Doba;
        struct Input { float2 uv_MainTex; float4 color; float3 worldNormal; float3 viewDir; INTERNAL_DATA } ;
        half4 kostka(half3 n) { half3 q = n * n; return q.x * (n.x > 0 ? _L0 : _L1) + q.z * (n.z > 0 ? _L2 : _L3) + q.y * (n.y > 0 ? _L4 : _L5); } 
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex);
            #if _WLOSY
                clip(c.a - _Cutoff * .5); o.Alpha = saturate((c.a - _Cutoff) / max(fwidth(c.a), 1e-3) + .5);
                c.rgb *= _Color.rgb * (.55 + IN.color.r * .9);
            #elif _LISCIE
                clip(c.a - _Cutoff * .5); o.Alpha = saturate((c.a - _Cutoff) / max(fwidth(c.a), 1e-3) + .5); c.rgb *= _Color.rgb;
            #else
                c.rgb *= _Color.rgb; o.Alpha = 1;
            #endif
            half3 nt = half3(0,0,1);
            #if _WYPUKLE
                nt = UnpackScaleNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv_MainTex), _BumpScale);
            #endif
            o.Normal = nt;
            half3 n = WorldNormalVector(IN, nt), ng = WorldNormalVector(IN, half3(0,0,1));
            half4 k = kostka(n), g = kostka(ng);
            half3 lampy = lerp(k.rgb, half3(lerp(k.r, g.r, .75), lerp(k.g, g.g, .4), k.b), _Skora) * _Lampy;
            lampy *= lerp(.8, 1.1, saturate(max(_MM127Doba.z, _MM127Doba.w))); lampy = lampy * (1 + lampy * .06) / (1 + lampy * .42);
            half3 m = SAMPLE_TEXTURE2D(_MR, sampler_MR, IN.uv_MainTex).rgb; half metal = m.b * _Metal;
            half brzeg = 1 - saturate(dot(normalize(IN.viewDir), nt));
            half3 e = c.rgb * lampy * lerp(1, .8, metal);      
            #if _WLOSY
                e += lampy * pow(1 - abs(dot(normalize(IN.viewDir), nt)), 2) * _Color.rgb * .9 + lampy * .018 * pow(saturate(1 - brzeg), 8);
            #endif
            o.Albedo = c.rgb; o.Metallic = metal; o.Smoothness = 1 - saturate(m.g * _Szorst); o.Occlusion = lerp(.22, 1, g.a); o.Emission = e;
        }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; IN.color = d.kol; IN.worldNormal = normalize(d.n); IN.viewDir = MMWidTS(d); IN.mmD = d;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
float MMCiecie(MMDane d) { MMPow p = MMPusta(d); MMPowierzchnia(d, p); return p.ciecie; }
#endif
