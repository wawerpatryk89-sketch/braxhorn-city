#ifndef MM_MISTRZOWIE_CHAMPIONSTRAWAKARTA_SHADER
#define MM_MISTRZOWIE_CHAMPIONSTRAWAKARTA_SHADER
// Trawa (wzory ze starego shadera, światło liczy URP).
#define MM_PRZESWIT
#define MM_CIECIE
#define MM_WLASNE
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_LawnTex); SAMPLER(sampler_LawnTex);
CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float _Cutoff;
    float _Zasieg;
    float _Blisko;
    float _Pas;
    float _Nasada;
    float _NasadaPas;
    float _Wiatr;
    float _Gloss;
    float4 _Dry;
    float _MacroTile;
    float _MacroMix;
    float _MacroMean;
    float _DryMix;
    float _DryMean;
    float _DryThr;
    float _DryGain;
    float _Stripe;
    float _StripeMix;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _LawnTex_ST, _LawnTex_TexelSize;
CBUFFER_END
float4 _GrassDistanceOrigin;
        UNITY_INSTANCING_BUFFER_START(TrawaDane)
            UNITY_DEFINE_INSTANCED_PROP(float, _Gotowosc)
        UNITY_INSTANCING_BUFFER_END(TrawaDane)
        struct Input { float2 uv_MainTex; float3 trawnik; float krycie; } ;
        float Los(float2 p)
        {
            float3 p3 = frac(float3(p.xyx) * .1031);
            p3 += dot(p3, p3.yzx + 33.33);
            return frac((p3.x + p3.y) * p3.z);
        } 
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 root = mul(UNITY_MATRIX_M, float4(0, 0, 0, 1)).xyz;
            float los = Los(root.xz);
            float d = distance(root, lerp(_WorldSpaceCameraPos.xyz, _GrassDistanceOrigin.xyz, _GrassDistanceOrigin.w));
            float szerokosc = max(.01, _Zasieg - _Blisko);
            float poczatek = _Blisko + .20 * szerokosc * los;
            float koniec = _Zasieg - .15 * szerokosc * (1.0 - los);
            o.krycie = UNITY_ACCESS_INSTANCED_PROP(TrawaDane, _Gotowosc) * (1.0 - smoothstep(poczatek, koniec, d));
            float t = v.texcoord.y * v.texcoord.y;
            float faza = _Time.y * 1.6 + los * 6.2832 + root.x * .21 + root.z * .17;
            v.vertex.xz += float2(sin(faza), sin(faza * .83 + 1.3)) * _Wiatr * t;
            float2 w = root.xz;
            float lum = dot(MMLod(_LawnTex, sampler_LawnTex, float4(w / _MacroTile + float2(.37, .11), 0, 5)).rgb, float3(.3, .59, .11));
            float k = 1 + (min(lum / _MacroMean, 2.5) - 1) * _MacroMix;
            float dry = saturate((MMLod(_LawnTex, sampler_LawnTex, float4(w / (_MacroTile * 2.3) + float2(.71, .29), 0, 5)).g / _DryMean - _DryThr) * _DryGain);
            float3 c = k * lerp(float3(1, 1, 1), _Dry.rgb, dry * _DryMix);
            float stripe = step(.5, frac(w.x / (_Stripe * 2)));
            o.trawnik = c * (1 + (stripe - .5) * 2 * _StripeMix);
        } 
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 k = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex);
            float nasada = lerp(_Nasada, 1, saturate(IN.uv_MainTex.y * _NasadaPas));
            o.Albedo = k.rgb * _Color.rgb * IN.trawnik * nasada;
            float2 komorka = floor(IN.uv_MainTex * 192.0);
            float prog = frac(komorka.x * .754877666 + komorka.y * .569840296);
            o.Alpha = k.a * step(prog + .0001, IN.krycie);
            o.Metallic = 0;
            o.Smoothness = _Gloss;
            o.Occlusion = 1;
        }
void MMWierzcholek(inout MMWierz w, out float4 wl1, out float4 wl2)
{
    wl1 = wl2 = 0.; appdata_full v; v.vertex = float4(w.pos.xyz, 1.); v.tangent = w.tangent; v.normal = w.normal; v.texcoord = float4(w.uv0, 0., 0.); v.texcoord1 = float4(w.uv1, 0., 0.); v.texcoord2 = float4(w.uv2, 0., 0.); v.texcoord3 = w.zap3; v.color = w.kol;
    Input o = (Input)0; vert(v, o); wl1.xyz = o.trawnik; wl1.w = o.krycie;
    w.pos = v.vertex; w.tangent = v.tangent; w.normal = v.normal; w.uv0 = v.texcoord.xy; w.uv1 = v.texcoord1.xy; w.kol = v.color;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; IN.trawnik = d.wl1.xyz; IN.krycie = d.wl1.w;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = normalize(d.n); s.ciecie = o.Alpha - _Cutoff;
    s.przeswit = .4; s.owiniecie = .3;
}
float MMCiecie(MMDane d) { MMPow p = MMPusta(d); MMPowierzchnia(d, p); return p.ciecie; }
#endif
