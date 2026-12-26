#ifndef BRAX_WIATR_INCLUDED
#define BRAX_WIATR_INCLUDED
// WIATR DLA ROŚLIN (Windows): jeden dla całego miasta (BraxPogodaMM). Właściciel 26.12, 03:21: „trzęsące się drzewa, dziwnie to wygląda”.
// Pień stoi, gałęzie i liście palm kołyszą się wolno, każda w swoim rytmie, tym mocniej, im dalej od pnia; dopiero końce lekko drżą.
// Czas wiatru (_BraxWiatrT.x) jest sumowany w skrypcie: dawne „czas × siła” przy każdym podmuchu przeskakiwało, stąd szarpanie.
#ifndef BRAX_NOC_INCLUDED
float4 _BraxPogoda, _BraxWiatr;
inline float BraxHasz(float2 p) { float3 q = frac(float3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
inline float BraxSzum(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(BraxHasz(i), BraxHasz(i + float2(1,0)), f.x), lerp(BraxHasz(i + float2(0,1)), BraxHasz(i + 1), f.x), f.y); }
#endif
float4 _BraxWiatrT;      // czas wiatru (s), droga podmuchu (m), dryf deszczu x, z (m)
inline float3 BraxUgiecie(float3 wp, float3 pien)
{
    float w = _BraxPogoda.z; if (w < .01) return 0; float2 k = _BraxWiatr.zw, rel = wp.xz - pien.xz; float t = _BraxWiatrT.x, r = length(rel);
    float znany = 1 - smoothstep(7, 11, r), sila = w * w * (.30 + 1.0 * BraxSzum((wp.xz - k * _BraxWiatrT.y) * .035)); float s = saturate(r / 3.6); s = s * s * znany;
    float2 os = rel / max(r, .2), bok = float2(-os.y, os.x); float f = dot(os, float2(2.1, 3.3)) + dot(pien.xz, float2(.71, .37)), kol = sin(t * 1.55 + f) * .6 + sin(t * 2.35 + f * 1.7 + 1.3) * .4;
    float3 o = 0; o.xz = (k * (sila * .60) + bok * (kol * (.05 * w + .17 * sila))) * s; o.y = (sin(t * 1.9 + f * 1.3) * (.04 * w + .13 * sila) - .12 * sila) * s;
    return o + (.004 * w + .012 * sila) * lerp(1, smoothstep(.3, 1.4, r), znany) * float3(sin(t * 6.3 + dot(wp, float3(1.9, 2.3, 1.1))), .6 * sin(t * 7.1 + dot(wp, float3(-1.3, 1.7, 2.1))), cos(t * 5.7 + dot(wp, float3(1.2, -1.9, 1.6))));
}
#ifndef MM_PODSTAWA_INCLUDED
inline void BraxGnij(inout float4 v)
{
    float3 wp = mul(unity_ObjectToWorld, v).xyz, root = float3(unity_ObjectToWorld[0].w, unity_ObjectToWorld[1].w, unity_ObjectToWorld[2].w); v.xyz += mul((float3x3)unity_WorldToObject, BraxUgiecie(wp, root));
}
#endif
#endif
