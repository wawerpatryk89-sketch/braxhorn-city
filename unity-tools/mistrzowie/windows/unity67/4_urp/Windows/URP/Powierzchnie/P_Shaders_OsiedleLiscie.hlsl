#ifndef MM_CLAUDE_SHADERS_OSIEDLELISCIE_SHADER
#define MM_CLAUDE_SHADERS_OSIEDLELISCIE_SHADER
// Liście drzew i krzewów (wzory ze starego shadera, światło liczy URP).
#define MM_PRZESWIT
#define MM_CIECIE
#define MM_WLASNE
#define MM_WIATR
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
CBUFFER_START(UnityPerMaterial)
    float _Cutoff;
    float4 _Leaf;
    float4 _Leaf2;
    float _MeanGamma;
    float _MeanLinear;
    float _Recolor;
    float _Detail;
    float _Gain;
    float4 _Center;
    float4 _Radius;
    float _Sphere;
    float _Wrap;
    float _Trans;
    float _Wind;
    float _NoRecolor;
    float _Up;
    float _InnerDark;
    float4 _MainTex_ST, _MainTex_TexelSize;
CBUFFER_END
struct Input { float2 uv_MainTex; float inner; float hue; } ;
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 d = (v.vertex.xyz - _Center.xyz) / max(_Radius.xyz, 1e-3);
            float r = length(d);
            float3 sph = d / max(r, 1e-3);
            v.normal = normalize(lerp(v.normal, sph * max(_Radius.xyz, 1e-3), _Sphere));
            float3 upObj = normalize(mul((float3x3)UNITY_MATRIX_I_M, float3(0, 1, 0)));
            v.normal = normalize(lerp(v.normal, upObj, _Up));
            o.inner = saturate(r) * saturate(sph.y * .35 + .75);
            float3 root = float3(UNITY_MATRIX_M[0].w, UNITY_MATRIX_M[1].w, UNITY_MATRIX_M[2].w);
            o.hue = frac(sin(dot(root.xz, float2(12.9898, 78.233))) * 43758.5453);
            float t = _Time.y;
            float3 wp = mul(UNITY_MATRIX_M, v.vertex).xyz;
            float sway = sin(t * 1.6 + wp.x * .45 + wp.z * .31) + .5 * sin(t * 3.7 + wp.y * 1.3 + wp.x * .8);
            v.vertex.xyz += float3(.8, .25, .6) * sway * _Wind * saturate(r);
        } 
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex);
            #ifdef UNITY_COLORSPACE_GAMMA
                float mean = _MeanGamma;
            #else
                float mean = _MeanLinear;
            #endif
            float lum = dot(c.rgb, float3(.3, .59, .11));
            float k = lerp(1, lum / max(mean, 1e-4), _Detail);
            float leafy = saturate((c.g - c.r) * 6 + .5);
            float rec = max(_Recolor, leafy * step(_Recolor, .5) * .9) * (1 - _NoRecolor);
            fixed3 green = lerp(_Leaf.rgb, _Leaf2.rgb, IN.hue) * lerp(.85, 1.12, frac(IN.hue * 7.13));
            fixed3 col = lerp(c.rgb * _Gain, green * k, rec);
            o.Albedo = col * lerp(1 - _InnerDark, 1, IN.inner);
            o.Alpha = c.a;
        } 
        
void MMWierzcholek(inout MMWierz w, out float4 wl1, out float4 wl2)
{
    wl1 = wl2 = 0.; appdata_full v; v.vertex = float4(w.pos.xyz, 1.); v.tangent = w.tangent; v.normal = w.normal; v.texcoord = float4(w.uv0, 0., 0.); v.texcoord1 = float4(w.uv1, 0., 0.); v.texcoord2 = float4(w.uv2, 0., 0.); v.texcoord3 = w.zap3; v.color = w.kol;
    Input o = (Input)0; vert(v, o); wl1.x = o.inner; wl1.y = o.hue;
    w.pos = v.vertex; w.tangent = v.tangent; w.normal = v.normal; w.uv0 = v.texcoord.xy; w.uv1 = v.texcoord1.xy; w.kol = v.color;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; IN.inner = d.wl1.x; IN.hue = d.wl1.y;
    SurfaceOutput o = (SurfaceOutput)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.gladkosc = .12; s.zaciem = lerp(.35, 1., saturate(d.zap.y)); s.n = normalize(d.n); s.ciecie = o.Alpha - _Cutoff;
    s.przeswit = _Trans; s.owiniecie = _Wrap;
}
float MMCiecie(MMDane d) { MMPow p = MMPusta(d); MMPowierzchnia(d, p); return p.ciecie; }
#endif
