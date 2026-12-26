#ifndef MM_WAWER_FLORA_INCLUDED
#define MM_WAWER_FLORA_INCLUDED
// Drzewa Wawra: _Leaf 1 = liście (prześwit), 0 = kora.
#define MM_CIECIE
#define MM_PRZESWIT
#define MM_WIATR
#include "Assets/Windows/URP/MMPodstawa.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST; float _Cutoff, _Leaf, _Cull;
CBUFFER_END
float MMCiecie(MMDane d) { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, d.uv.xy).a - _Cutoff; }
void MMPowierzchnia(MMDane d, inout MMPow s) { float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, d.uv.xy); s.albedo = t.rgb; s.ciecie = t.a - _Cutoff; float3 n = normalize(d.n); s.n = normalize(float3(n.x, lerp(n.y, abs(n.y) + .25, _Leaf), n.z)); s.gladkosc = lerp(.12, .28, _Leaf); s.przeswit = .4 * _Leaf; s.owiniecie = .35 * _Leaf; }
#endif
