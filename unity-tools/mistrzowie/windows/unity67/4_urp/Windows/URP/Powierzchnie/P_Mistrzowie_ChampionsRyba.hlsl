#ifndef MM_MISTRZOWIE_CHAMPIONSRYBA_SHADER
#define MM_MISTRZOWIE_CHAMPIONSRYBA_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#define MM_CIECIE
#define MM_WLASNE
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float _Gloss;
    float _Metal;
    float _Cutoff;
    float _Tryb;
    float _Dl;
    float _Szer;
    float _Amp;
    float _Czest;
    float _Fale;
    float4 _MainTex_ST, _MainTex_TexelSize;
CBUFFER_END
UNITY_INSTANCING_BUFFER_START(Ryby)
            UNITY_DEFINE_INSTANCED_PROP(float, _FazaRuchu)
        UNITY_INSTANCING_BUFFER_END(Ryby)
        struct Input { float2 uv_MainTex; } ;
        void vert(inout appdata_full v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            float faza = UNITY_ACCESS_INSTANCED_PROP(Ryby, _FazaRuchu);
            float z = v.vertex.z / max(_Dl, 1e-4);                  
            float fala = sin(_Time.y * _Czest + faza - z * 6.2832 * _Fale);
            if (_Tryb < .5)
            {
                float t = saturate(.5 - z);                          
                v.vertex.x += fala * _Amp * _Dl * (.12 + .88 * t * t);
            }
            else
            {
                float s = saturate(abs(v.vertex.x) / max(_Szer, 1e-4));
                v.vertex.y += fala * _Amp * _Szer * s * s;
            }
        } 
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb; o.Alpha = c.a; o.Metallic = _Metal; o.Smoothness = _Gloss; o.Occlusion = 1;
        }
void MMWierzcholek(inout MMWierz w, out float4 wl1, out float4 wl2)
{
    wl1 = wl2 = 0.; appdata_full v; v.vertex = float4(w.pos.xyz, 1.); v.tangent = w.tangent; v.normal = w.normal; v.texcoord = float4(w.uv0, 0., 0.); v.texcoord1 = float4(w.uv1, 0., 0.); v.texcoord2 = float4(w.uv2, 0., 0.); v.texcoord3 = w.zap3; v.color = w.kol;
    vert(v); 
    w.pos = v.vertex; w.tangent = v.tangent; w.normal = v.normal; w.uv0 = v.texcoord.xy; w.uv1 = v.texcoord1.xy; w.kol = v.color;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = normalize(d.n); s.ciecie = o.Alpha - _Cutoff;
}
float MMCiecie(MMDane d) { MMPow p = MMPusta(d); MMPowierzchnia(d, p); return p.ciecie; }
#endif
