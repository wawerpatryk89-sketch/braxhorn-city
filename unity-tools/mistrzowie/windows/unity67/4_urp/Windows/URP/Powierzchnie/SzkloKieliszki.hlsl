#ifndef MM_SZKLOKIELISZKI_INCLUDED
#define MM_SZKLOKIELISZKI_INCLUDED
// Szkło: pełne odbicie otoczenia i słońca, wnętrze szyby przezroczyste.
#define MM_PRZEZROCZYSTE true
#define MM_SPECULAR
#define MM_SZKLO
#include "Assets/Windows/URP/MMPodstawa.hlsl"
CBUFFER_START(UnityPerMaterial)
    float4 _Color; float _Odbicie, _Lampy;
CBUFFER_END
void MMPowierzchnia(MMDane d, inout MMPow s) { s.n = normalize(d.n); s.n = dot(s.n, d.wid) < 0. ? -s.n : s.n; float g = 1. - saturate(dot(s.n, d.wid)); s.albedo = _Color.rgb; s.alfa = saturate(_Color.a + g * g * g * .16); s.f0 = .05 * _Odbicie; s.gladkosc = .97; float3 l = d.kol.rgb * d.kol.rgb * _Lampy; s.emisja = l / (1. + l * .4) * (g * g * g * .16 + _Color.rgb * _Color.a); }
#endif
