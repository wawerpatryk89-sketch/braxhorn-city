#ifndef MM_SZKLOSZYBY_INCLUDED
#define MM_SZKLOSZYBY_INCLUDED
// Szkło: pełne odbicie otoczenia i słońca, wnętrze szyby przezroczyste.
#define MM_PRZEZROCZYSTE true
#define MM_SPECULAR
#define MM_SZKLO
#include "Assets/Windows/URP/MMPodstawa.hlsl"
CBUFFER_START(UnityPerMaterial)
    float4 _Color, _Srodek; float _Gotowa;
CBUFFER_END
void MMPowierzchnia(MMDane d, inout MMPow s) { s.n = normalize(d.n); s.n = dot(s.n, d.wid) < 0. ? -s.n : s.n; s.albedo = _Color.rgb; s.alfa = saturate((_Color.a - .0769) / .9231); s.f0 = .077; s.gladkosc = .975; }
#endif
