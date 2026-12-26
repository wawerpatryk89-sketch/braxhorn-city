#ifndef MM_FLAGI_INCLUDED
#define MM_FLAGI_INCLUDED
// Flagi: fala z wierzchołków (uv1 = odległość od masztu i od górnej listwy), tkanina prześwieca pod słońce.
#define MM_CIECIE
#define MM_WLASNE
#define MM_PRZESWIT
#include "Assets/Windows/URP/MMPodstawa.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST, _SunDirection, _SunColor, _Ambient; float _Cutoff, _WaveAmp, _WaveLen, _WaveSpeed, _Emission, _TwoSidedPrint;
CBUFFER_END
void MMWierzcholek(inout MMWierz w, out float4 wl1, out float4 wl2)
{
    wl1 = wl2 = 0.; float u = w.uv1.x, t = w.uv1.y, si = u * sqrt(max(t, 0.)); float3 wp = TransformObjectToWorld(float3(0., 0., 0.));
    float ph = _Time.y * _WaveSpeed - (u * .8 + t * .6) * _WaveLen * 6.2832 + (wp.x + wp.z) * .37, d = (sin(ph) + .35 * sin(ph * 2.3 + 1.7)) * _WaveAmp * si, sl = (cos(ph) + .8 * cos(ph * 2.3 + 1.7)) * _WaveAmp * si * _WaveLen * 3.3;
    w.pos.xyz += w.normal * d; w.normal = normalize(w.normal - float3(sl, 0., 0.) * sign(w.normal.z));
}
float4 Material(MMDane d) { float2 uv = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; if (_TwoSidedPrint > .5 && !d.przod) uv.x = _MainTex_ST.x + 2. * _MainTex_ST.z - uv.x; return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv); }
float MMCiecie(MMDane d) { return Material(d).a - _Cutoff; }
void MMPowierzchnia(MMDane d, inout MMPow s) { float4 c = Material(d); s.albedo = c.rgb; s.ciecie = c.a - _Cutoff; s.n = normalize(d.n) * (d.przod ? 1. : -1.); s.gladkosc = .22; s.przeswit = .45; s.owiniecie = .35; }
#endif
