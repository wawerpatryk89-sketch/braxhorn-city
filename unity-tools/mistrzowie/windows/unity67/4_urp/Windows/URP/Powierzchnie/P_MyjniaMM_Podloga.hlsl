#ifndef MM_WINDOWS_MYJNIA_PODLOGA
#define MM_WINDOWS_MYJNIA_PODLOGA
// Mokra posadzka w myjni: woda i piana spływające do kratki na środku stanowiska.
#define MM_PRZEZROCZYSTE true
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
CBUFFER_START(UnityPerMaterial)
    float _Mokro, _Pianka;
CBUFFER_END
float QH(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
float QS(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3. - 2. * f); return lerp(lerp(QH(i), QH(i + float2(1,0)), f.x), lerp(QH(i + float2(0,1)), QH(i + float2(1,1)), f.x), f.y); }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    float2 u = d.uv.xy, k = min(u, 1. - u), w = d.ws.xz; float bok = u.x * 2. - 1., brzeg = smoothstep(.0, .16, min(k.x * 1.1, k.y * 1.9) + (QS(w * 2.1) - .5) * .10); float2 q = w * 3.1 + float2(0., 0.) - sign(bok) * float2(ddx(u.x) > 0. ? 1. : 1., 0.) * _Time.y * .10;
    float zalane = saturate(_Mokro * 1.35 - (1. - brzeg) * .9 - (QS(w * 1.3) - .5) * .5 * (1. - _Mokro)), n1 = QS(q) * .6 + QS(q * 2.7 + 3.) * .4, n2 = QS(q * 9.);
    float pian = smoothstep(.60, .74, n1 * .75 + n2 * .22 + _Pianka * .34 - .10) * brzeg * saturate(_Pianka * 2.) * smoothstep(0., .25, _Mokro);
    float3 n = normalize(d.n); float t = _Time.y; n.xz += (float2(QS(w * 26. + t * 3.), QS(w * 26. - t * 3.3 + 7.)) - .5) * .10 * _Mokro * (1. - pian); n = normalize(n);
    s.albedo = lerp(float3(.022, .026, .030), float3(.86, .89, .92) * (.78 + .22 * n2), pian); s.gladkosc = lerp(.94, .45, pian); s.metal = 0.; s.alfa = saturate(lerp(.60 * zalane, .93, pian)); s.n = n; s.emisja = 0.; s.zaciem = lerp(.35, 1., saturate(d.zap.y)); clip(s.alfa - .004);
}
#endif
