#ifndef MM_CLAUDE_BRAXOBSADAOSIEDLA_SHADER
#define MM_CLAUDE_BRAXOBSADAOSIEDLA_SHADER
// Ludzie na mieście (wzory ze starego shadera, światło liczy URP).
#define MM_BEZ_POGODY
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
TEXTURE2D(_MetalSmooth); SAMPLER(sampler_MetalSmooth);
TEXTURE2D(_FaceTex); SAMPLER(sampler_FaceTex);
CBUFFER_START(UnityPerMaterial)
    float _Blink;
    float _Speech;
    float _Gladkosc;
    float _MetalMnoznik;
    float _SilaNormalnych;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _BumpMap_ST, _BumpMap_TexelSize;
    float4 _MetalSmooth_ST, _MetalSmooth_TexelSize;
    float4 _FaceTex_ST, _FaceTex_TexelSize;
CBUFFER_END
struct Input { float2 uv_MainTex; float2 uv2_FaceTex; } ;
        half4 phase(float2 coord, float n)
        {
            float2 tile = float2(fmod(n,4.0),1.0-floor(n/4.0));
            return SAMPLE_TEXTURE2D(_FaceTex, sampler_FaceTex,(tile+clamp(coord,.002,.998))/float2(4,2));
        } 
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_MainTex;
            half4 packedMap = SAMPLE_TEXTURE2D(_MetalSmooth, sampler_MetalSmooth,uv);
            half3 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex,uv).rgb;
            float2 face = IN.uv2_FaceTex;
            half weight = face.y>.5 ? _Blink : _Speech;
            if (all(face>=0) && all(face<=1))
            {
                float f=saturate(weight)*7;
                half4 a=phase(face,floor(f)), b=phase(face,min(7.0,floor(f)+1.0));
                color=lerp(lerp(color,a.rgb,a.a),lerp(color,b.rgb,b.a),frac(f));
            }
            o.Albedo=color;
            half3 nrm = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap,uv));
            nrm.xy *= _SilaNormalnych;
            o.Normal = normalize(nrm);
            o.Metallic=packedMap.r*_MetalMnoznik;
            o.Smoothness=packedMap.a*_Gladkosc;
            o.Occlusion=1;
            o.Alpha=1;
        }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; IN.uv2_FaceTex = d.uv.zw * _FaceTex_ST.xy + _FaceTex_ST.zw;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
#endif
