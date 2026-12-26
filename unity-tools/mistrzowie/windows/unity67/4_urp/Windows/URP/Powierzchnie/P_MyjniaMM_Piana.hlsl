#ifndef MM_WINDOWS_MYJNIA_PIANA
#define MM_WINDOWS_MYJNIA_PIANA
// Piana i woda na mytym aucie. Mapa (długość × wysokość auta) mówi, gdzie jest już piana (R) i woda (G); liczy ją BraxMyjniaMM.
#define MM_PRZEZROCZYSTE true
#define MM_WLASNE
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_Mapa); SAMPLER(sampler_Mapa);
CBUFFER_START(UnityPerMaterial)
    float4x4 _Auto; float4 _Bryla; float _Skala;
CBUFFER_END
float PLos(float3 p) { p = frac(p * .3183099 + .1); p *= 17.; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float PSzum(float3 x) { float3 i = floor(x), f = frac(x); f = f * f * (3. - 2. * f); return lerp(lerp(lerp(PLos(i), PLos(i + float3(1,0,0)), f.x), lerp(PLos(i + float3(0,1,0)), PLos(i + float3(1,1,0)), f.x), f.y), lerp(lerp(PLos(i + float3(0,0,1)), PLos(i + float3(1,0,1)), f.x), lerp(PLos(i + float3(0,1,1)), PLos(i + float3(1,1,1)), f.x), f.y), f.z); }
float2 PMiejsce(float3 a) { return float2((a.z - _Bryla.x) * _Bryla.y, (a.y - _Bryla.z) * _Bryla.w); }
float3 PUklad(float3 a) { return a * _Skala + 40. + float3(0., _Time.y * .012, 0.); }      // piana powoli zjeżdża
void MMWierzcholek(inout MMWierz w, out float4 wl1, out float4 wl2)
{
    float3 ws = TransformObjectToWorld(w.pos.xyz), n = TransformObjectToWorldNormal(w.normal), a = mul(_Auto, float4(ws, 1.)).xyz, p = PUklad(a); float m = SAMPLE_TEXTURE2D_LOD(_Mapa, sampler_Mapa, PMiejsce(a), 0).r;
    float gr = m * (.003 + .020 * PSzum(p * 6.) + .010 * PSzum(p * 17.)) * lerp(.65, 1.15, saturate(n.y + .4)); ws += n * (gr + .0012); w.pos = float4(TransformWorldToObject(ws), 1.); wl1 = float4(a, gr); wl2 = 0.;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    float3 a = d.wl1.xyz, p = PUklad(a), n = normalize(d.n); float2 m = SAMPLE_TEXTURE2D(_Mapa, sampler_Mapa, PMiejsce(a)).rg; clip(max(m.r, m.g) - .012);
    float dal = distance(_WorldSpaceCameraPos, d.ws), blisko = smoothstep(9., 2., dal), n1 = PSzum(p * float3(7., 5., 7.)), n2 = PSzum(p * 24.), n3 = lerp(.5, PSzum(p * 95.), blisko);
    float piana = smoothstep(.34, .60, m.r * 1.30 + (n1 - .5) * .80 + (n2 - .5) * .28) * step(.01, m.r);
    // woda: strużki spływające i krople
    float3 q = a * _Skala + 40.; float str = PSzum(float3(q.x * 34., q.y * 3.2 + _Time.y * 1.1, q.z * 34.)); str = smoothstep(.58, .74, str) * saturate(1. - n.y * 1.3); float kr = smoothstep(.70, .80, PSzum(q * 120.)) * blisko; float woda = m.g * saturate(.10 + .55 * str + .40 * kr);
    // wypukłość z pochodnych ekranu
    float h = lerp((str * .0016 + kr * .0010) * m.g, n1 * .014 + n2 * .0055 + n3 * .0016, piana); float3 dx = ddx(d.ws), dy = ddy(d.ws), r1 = cross(dy, n), r2 = cross(n, dx); float det = dot(dx, r1); float3 g = sign(det) * (ddx(h) * r1 + ddy(h) * r2); n = normalize(abs(det) * n - g + 1e-9);
    s.albedo = lerp(float3(.03, .035, .04), float3(.90, .92, .94) * (.74 + .20 * n1 + .08 * n3), piana); s.gladkosc = lerp(.95, .52, piana); s.metal = 0.; s.alfa = saturate(lerp(woda, .985, piana)); s.zaciem = lerp(.6, 1., n1) * lerp(.35, 1., saturate(d.zap.y)); s.n = n; s.emisja = 0.;
}
#endif
