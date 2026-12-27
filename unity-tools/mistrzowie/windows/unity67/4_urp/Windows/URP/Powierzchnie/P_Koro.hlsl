#ifndef MM_KORO
#define MM_KORO
// GORYL KORO I KWIAT AURELIA (modele właściciela, V4): kolor z wierzchołków, na sierści i skórze zdjęcie z jego tekstury. Kształt i barwy bez zmian, dochodzi tylko światło gry.
#define MM_PRZESWIT
#define MM_WLASNY_RUCH
#include "Assets/Windows/URP/MMPodstawa.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST; float _Photo, _Smoothness, _Emission, _Surface, _Breeze, _Futro, _Przeswit;
CBUFFER_END
float3 MMRuch(float3 ws, MMWierz v)
{
    if (_Breeze < .5) return ws; float4x4 m = GetObjectToWorldMatrix(); float h = max(0., ws.y - m._m13), w = max(_BraxPogoda.z, .2); ws.x += (.5 + w) * .045 * sin(_Time.y * 1.3 + ws.z * 2.3) * h; ws.z += (.5 + w) * .03 * sin(_Time.y * 1.7 + ws.x * 2.1) * h; return ws;
}
float KSzum3(float3 p) { return BraxSzum(p.xy) * .34 + BraxSzum(p.yz + 7.3) * .33 + BraxSzum(p.zx + 3.1) * .33; }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    float3 pig = d.kol.rgb, tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, d.uv.xy).rgb; float lum = dot(tex, float3(.299, .587, .114)); pig = lerp(pig, tex, _Photo * d.kol.a * saturate((.65 - lum) / .34));
    float3 n = normalize(d.n) * (d.przod ? 1. : -1.);
    s.albedo = pig; s.metal = 0.; s.gladkosc = _Smoothness; s.f0 = .04; s.zaciem = 1.; s.emisja = pig * _Emission; s.przeswit = _Przeswit; s.owiniecie = max(_Przeswit * .6, _Futro * .35);
    if (_Futro > .5) { float o = pow(1. - saturate(dot(n, d.wid)), 3.); s.albedo *= 1. + o * .9; s.gladkosc = min(s.gladkosc, .32); }      // włosy pod światło mają jaśniejszy brzeg
    s.n = n;
}
#endif
