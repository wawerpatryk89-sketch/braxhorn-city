#ifndef BRAX_WIATR_INCLUDED
#define BRAX_WIATR_INCLUDED
// WIATR DLA ROŚLIN (Windows): jeden dla całego miasta (BraxPogodaMM). Im wyżej nad ziemią, tym mocniejsze ugięcie w stronę, w którą niesie deszcz; w porywach fala ugięcia idzie przez miasto.
#ifndef BRAX_NOC_INCLUDED
float4 _BraxPogoda, _BraxWiatr;
#endif
inline float3 BraxUgiecie(float3 wp, float podstawa)
{
    float w = _BraxPogoda.z; if (w < .01) return 0; float h = max(wp.y - podstawa, 0), t = _Time.y; float2 k = _BraxWiatr.zw;
    float faza = dot(wp.xz, k) * .045 - t * (1.1 + w * 1.6), poryw = .55 + .45 * sin(faza) * sin(faza * .37 + 1.3), g = pow(min(h, 16) * .1, 1.6);
    float2 bok = k * (w * w * poryw * g * 1.15) + float2(sin(t * 2.3 + wp.x * .7 + wp.z * .3), cos(t * 1.9 + wp.z * .8)) * (.05 * w * g) + float2(sin(t * 9 + dot(wp, 3.1)), cos(t * 8.1 + dot(wp, 2.7))) * (.030 * w * w * saturate(h * .5));
    return float3(bok.x, -dot(bok, bok) * .5 / max(h, 1), bok.y);
}
#ifndef MM_PODSTAWA_INCLUDED
inline void BraxGnij(inout float4 v)
{
    float3 wp = mul(unity_ObjectToWorld, v).xyz, root = float3(unity_ObjectToWorld[0].w, unity_ObjectToWorld[1].w, unity_ObjectToWorld[2].w); float3 o = BraxUgiecie(wp, max(root.y, 0)); v.xyz += mul((float3x3)unity_WorldToObject, o);
}
#endif
#endif
