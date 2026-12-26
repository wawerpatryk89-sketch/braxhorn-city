#ifndef MM_WINDOWS_SAMOLOT_RESOURCES_SAMOLOTMM_BANER_SHADER
#define MM_WINDOWS_SAMOLOT_RESOURCES_SAMOLOTMM_BANER_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#define MM_WLASNE
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST, _MainTex_TexelSize;
CBUFFER_END
half4 _Color; half _Fala, _Przeswit;
        struct Input { float2 uv_MainTex; } ;
        float wys(float d, float y, float t) { float a = saturate((d - .2) / 11.0); return _Fala * a * (sin(d * 1.05 - t * 5.2 + y * .35) + .45 * sin(d * 2.3 - t * 8.1 - y * .8)); } 
        void fala(inout appdata_full v)
        {
            float d = -v.vertex.x - 4.0, t = _Time.y; if (d < -.05) return;
            float z = wys(d, v.vertex.y, t), dz = (wys(d + .1, v.vertex.y, t) - z) / .1;
            v.vertex.z += z; v.vertex.y += .07 * saturate(d / 12) * sin(d * .6 - t * 2.1);
            float s = v.normal.z >= 0 ? 1 : -1; float3 n = v.normal / max(.2, abs(v.normal.z)); n.x += dz * s; v.normal = normalize(n);
        } 
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb; o.Metallic = 0; o.Smoothness = .12; o.Alpha = 1;
            o.Emission = c.rgb * _MainLightColor.rgb * _Przeswit * .5;            
        }
void MMWierzcholek(inout MMWierz w, out float4 wl1, out float4 wl2)
{
    wl1 = wl2 = 0.; appdata_full v; v.vertex = float4(w.pos.xyz, 1.); v.tangent = w.tangent; v.normal = w.normal; v.texcoord = float4(w.uv0, 0., 0.); v.texcoord1 = float4(w.uv1, 0., 0.); v.texcoord2 = float4(w.uv2, 0., 0.); v.texcoord3 = w.zap3; v.color = w.kol;
    fala(v); 
    w.pos = v.vertex; w.tangent = v.tangent; w.normal = v.normal; w.uv0 = v.texcoord.xy; w.uv1 = v.texcoord1.xy; w.kol = v.color;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = normalize(d.n);
}
#endif
