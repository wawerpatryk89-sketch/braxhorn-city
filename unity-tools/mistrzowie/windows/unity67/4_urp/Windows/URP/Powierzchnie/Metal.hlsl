#ifndef MM_METAL_INCLUDED
#define MM_METAL_INCLUDED
// Urządzenia z metalu, szkła i ekranów: uv1 = (metal, połysk), kolor wierzchołka = barwa (alfa = świecenie). _Mode 0 metal, 1 szkło, 2+ ekran.
#define MM_PRZEZROCZYSTE (_Mode > .5 && _Mode < 1.5)
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST; float _Mode, _Live, _Src, _Dst, _WriteZ;
CBUFFER_END
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    s.n = normalize(d.n); float3 b = GammaToLinearSpace(d.kol.rgb);
    if (_Mode > 1.5)
    {
        float2 t = d.uv.xy; s.albedo = .02; s.gladkosc = .82; float3 e;
        if (_Mode < 2.5 && _Live > .5)
        {
            t.x = (t.x - .5) * 1.9775 + .5; float a = abs(t.x - .5) - .5, brzeg = 1. - smoothstep(.001, .014, abs(a - .04)), sk = pow(saturate(cos(125. * a - 3. * t.y)), 10.);
            e = t.x < 0. || t.x > 1. ? float3(.018, .026, .074) + float3(.04, .8, .83) * brzeg + float3(.20, .035, .37) * sk : SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, t).rgb * 1.05;
        }
        else e = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, t).rgb * 1.05;
        s.emisja = e; return;
    }
    s.metal = d.uv.z; s.gladkosc = saturate(d.uv.w * .92); s.albedo = b; s.emisja = b * d.kol.a * 5.31;
    if (_Mode > .5) { s.metal = 0.; s.gladkosc = .96; s.albedo = float3(.26, .43, .57); s.emisja = 0.; float g = 1. - saturate(dot(s.n, d.wid)); s.alfa = .10 + g * g * g * .55; }
}
#endif
