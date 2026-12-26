#ifndef MM_ARENA_WIDZ_SHADER
#define MM_ARENA_WIDZ_SHADER
// Publiczność na trybunach: setki osób rysowanych razem. Pozy są zapisane w teksturze (macierze kości z nagranych ruchów właściciela), karta graficzna sama układa ciało.
#define MM_BEZ_POGODY
#define MM_WLASNE
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
Texture2D<float4> _Kosci;
CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST, _Kolor;
    float _Ciecie, _Gladkosc, _MaNormalne;
CBUFFER_END
UNITY_INSTANCING_BUFFER_START(Widz)
    UNITY_DEFINE_INSTANCED_PROP(float4, _Ruch)      // klatka początkowa, ile klatek, klatek na sekundę, przesunięcie w pętli
    UNITY_DEFINE_INSTANCED_PROP(float4, _Stary)     // poprzedni ruch
    UNITY_DEFINE_INSTANCED_PROP(float4, _Barwa)     // rgb: odcień, a: ile nowego ruchu (przejście)
UNITY_INSTANCING_BUFFER_END(Widz)
void Kosc(float4 kto, float4 ile, int kl, inout float4 a, inout float4 b, inout float4 c, float w)
{
    [unroll] for (int i = 0; i < 4; i++) { int k = (int)(kto[i] + .5) * 3; float s = ile[i] * w; a += _Kosci.Load(int3(k, kl, 0)) * s; b += _Kosci.Load(int3(k + 1, kl, 0)) * s; c += _Kosci.Load(int3(k + 2, kl, 0)) * s; }
}
void Poza(float4 kto, float4 ile, float4 r, inout float4 a, inout float4 b, inout float4 c, float w)
{
    float f = frac(_Time.y * r.z / max(r.y, 1.) + r.w) * r.y, f0 = floor(f); int k0 = (int)(r.x + f0), k1 = (int)(r.x + fmod(f0 + 1., r.y)); Kosc(kto, ile, k0, a, b, c, w * (1. - (f - f0))); Kosc(kto, ile, k1, a, b, c, w * (f - f0));
}
void MMWierzcholek(inout MMWierz v, out float4 w1, out float4 w2)
{
    float4 br = UNITY_ACCESS_INSTANCED_PROP(Widz, _Barwa), a = 0., b = 0., c = 0.; Poza(v.zap3, v.zap7, UNITY_ACCESS_INSTANCED_PROP(Widz, _Ruch), a, b, c, br.a); if (br.a < .999) Poza(v.zap3, v.zap7, UNITY_ACCESS_INSTANCED_PROP(Widz, _Stary), a, b, c, 1. - br.a);
    float4 p = float4(v.pos.xyz, 1.); v.pos = float4(dot(a, p), dot(b, p), dot(c, p), 1.); v.normal = normalize(float3(dot(a.xyz, v.normal), dot(b.xyz, v.normal), dot(c.xyz, v.normal))); v.tangent.xyz = float3(dot(a.xyz, v.tangent.xyz), dot(b.xyz, v.tangent.xyz), dot(c.xyz, v.tangent.xyz)); v.zap3 = 0.; v.zap7 = 0.; w1 = float4(br.rgb, 1.); w2 = 0.;
}
#ifdef _ALPHATEST_ON
#define MM_CIECIE
float MMCiecie(MMDane d) { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw).a - _Ciecie; }
#endif
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    float2 uv = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; half4 k = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * _Kolor; s.albedo = k.rgb * d.wl1.rgb; s.gladkosc = _Gladkosc; s.zaciem = 1.;
    if (_MaNormalne > .5) s.n = MMNormalna(d, UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv)), uv, false);
    #ifdef _ALPHATEST_ON
    s.ciecie = k.a - _Ciecie;
    #endif
}
#endif
