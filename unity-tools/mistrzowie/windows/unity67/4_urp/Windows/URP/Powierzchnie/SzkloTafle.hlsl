#ifndef MM_SZKLOTAFLE_INCLUDED
#define MM_SZKLOTAFLE_INCLUDED
// Szkło: pełne odbicie otoczenia i słońca, wnętrze szyby przezroczyste.
#define MM_PRZEZROCZYSTE true
#define MM_SPECULAR
#define MM_SZKLO
#include "Assets/Windows/URP/MMPodstawa.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_Surface); SAMPLER(sampler_Surface);
CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST, _BumpMap_ST, _Surface_ST, _Body; float _UseRoughness, _F0, _Reflection;
CBUFFER_END
void MMPowierzchnia(MMDane d, inout MMPow s) { s.n = normalize(d.n); s.n = dot(s.n, d.wid) < 0. ? -s.n : s.n; float2 uv = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; float2 b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv)).xy; s.n = normalize(s.n + .28 * (d.t.xyz * b.x + cross(s.n, d.t.xyz) * d.t.w * b.y)); s.albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb * _Body.rgb; s.alfa = _Body.a; s.f0 = _F0 * _Reflection; s.gladkosc = 1. - lerp(.05, SAMPLE_TEXTURE2D(_Surface, sampler_Surface, uv).g, _UseRoughness); }
#endif
