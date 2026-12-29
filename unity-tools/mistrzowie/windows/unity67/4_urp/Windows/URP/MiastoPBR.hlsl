#ifndef MM_MIASTO_PBR_INCLUDED
#define MM_MIASTO_PBR_INCLUDED
// Główna powierzchnia miasta (ChampionsPBR i CityStaticPBR, 5644 materiały): te same nazwy pól co przed URP, więc materiały zostają bez zmian.
#ifdef _SKY_GLASS
#define MM_SPECULAR
#endif
#define MM_CIECIE
#define MM_WLASNY_RUCH
#define MM_PRZEZROCZYSTE (_Transparent > .5)
#include "Assets/Windows/URP/MMPodstawa.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_ARM); SAMPLER(sampler_ARM); TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap); TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST, _BumpMap_ST, _ARM_ST, _OcclusionMap_ST, _EmissionMap_ST, _MainTex_Rotation, _BumpMap_Rotation, _ARM_Rotation, _OcclusionMap_Rotation, _EmissionMap_Rotation;
    float4 _Color, _EmissionColor, _GlassF0, _SalonProfilLakieru, _SalonKolor, _SunDirection, _SunColor, _SkyColor, _GroundColor;
    float _MainTex_texCoord, _BumpMap_texCoord, _ARM_texCoord, _OcclusionMap_texCoord, _EmissionMap_texCoord, _SalonLakierAktywny, _BraxWarstwa, _BraxLisc;
    float _BumpScale, _NormalEncoding, _Roughness, _Metallic, _UseARMForAO, _OcclusionStrength, _VertexTint, _Cutoff, _AlphaClip, _Cull, _SrcBlend, _DstBlend, _ZWrite, _Transparent, _OffsetFactor, _OffsetUnits;
    float _SunIntensity, _AmbientIntensity, _ReflectionStrength, _SkyGlass, _SkyRotation, _SkyExposure;
CBUFFER_END
// liście palm i drzew z materiałów miasta: wiatr tylko tam, gdzie BraxMaterialyURP oznaczył liść
float3 MMRuch(float3 ws, MMWierz v) { if (_BraxLisc < .01) return ws; float4x4 m = GetObjectToWorldMatrix(); return ws + BraxUgiecie(ws, float3(m._m03, m._m13, m._m23)) * _BraxLisc; }

#ifdef _SKY_GLASS
// SZKŁO WIEŻ JAK NA TELEFONIE (właściciel 29.12.2026, 20:22: „te budynki wyglądały 2 razy lepiej na telefonie”). Tam w szybach odbijało się zdjęcie nieba z chmurami;
// po przejściu na URP zostało tylko rozmyte tło, więc szkło było płaskie i niebieskie. Tutaj w szybie jest dokładnie to samo niebo, które widać nad miastem: pora dnia, chmury, zachód, noc.
#define MM_SZYBA
half4 _MM127Doba;
float3 MMNieboMiasta(float3 r)
{
    float3 sl = _BraxZorza.xyz; float bok = saturate(dot(r, sl)), zorza = (1. - smoothstep(0., .46, abs(r.y))) * (.12 + .88 * bok * bok * bok) * _MM127Doba.z;
    float3 c = BraxCzysteNiebo(r, sl) * lerp(float3(.40, .49, .74), float3(1., 1., 1.), smoothstep(.44, 1., (float)_MM127Doba.y));
    c = lerp(c, float3(.42, .46, .52) * _MM127Doba.y, saturate(_BraxPogoda.x * 1.25 - .2) * .85) * (1. - .52 * zorza) + float3(.80, .225, .053) * zorza * (1. - .7 * _BraxPogoda.x);
    c = lerp(c, BraxNocneNiebo(r), (float)_MM127Doba.w); float4 ch = BraxChmury(r, _MM127Doba.w, sl, lerp(float3(1., 1., 1.), float3(1., .55, .30), (float)_MM127Doba.z), saturate(_MM127Doba.x * 1.2 + .1), _MM127Doba.y); return lerp(c, ch.rgb, ch.a);
}
// w górę odbija się niebo, w dół (ulica, inne domy) zostaje zwykłe odbicie otoczenia
float MMSzybaIle(MMDane d, MMPow p) { return p.tafla * smoothstep(-.06, .04, reflect(-d.wid, p.n).y); }
float3 MMSzyba(MMDane d, MMPow p) { float3 r = reflect(-d.wid, p.n); r = normalize(float3(r.x, max(r.y, .006), r.z)); float3 f = p.f0 + (1. - p.f0) * MMPow5(1. - saturate(dot(p.n, d.wid))); return MMNieboMiasta(r) * f; }
#endif
float MMCiecie(MMDane d)
{
    float a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, MMUV(d.uv, _MainTex_ST, _MainTex_Rotation.xy, _MainTex_texCoord)).a * _Color.a * lerp(1., d.kol.a, _VertexTint);
    #ifdef MM_CIEN
    if (_Transparent > .5) return -1.;   // szkło nie rzuca pełnego cienia
    #endif
    return lerp(1., a - _Cutoff, _AlphaClip);
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    float4 baza = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, MMUV(d.uv, _MainTex_ST, _MainTex_Rotation.xy, _MainTex_texCoord)), odc = lerp(float4(1., 1., 1., 1.), d.kol, _VertexTint);
    s.alfa = baza.a * _Color.a * odc.a; s.ciecie = lerp(1., s.alfa - _Cutoff, _AlphaClip); s.albedo = baza.rgb * _Color.rgb * odc.rgb;
    float2 uvN = MMUV(d.uv, _BumpMap_ST, _BumpMap_Rotation.xy, _BumpMap_texCoord); float4 pn = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvN); float3 nTS = _NormalEncoding > .5 ? UnpackNormal(pn) : pn.xyz * 2. - 1.; nTS.xy *= _BumpScale; nTS = normalize(nTS);
    s.n = MMNormalna(d, nTS, uvN, _BumpMap_texCoord < .5 && dot(_BumpMap_Rotation.xy, _BumpMap_Rotation.xy) < 1e-12 && _BumpMap_ST.x > 0. && _BumpMap_ST.y > 0.);
    float3 arm = SAMPLE_TEXTURE2D(_ARM, sampler_ARM, MMUV(d.uv, _ARM_ST, _ARM_Rotation.xy, _ARM_texCoord)).rgb;
    #if defined(BRAX_SALON_LAKIER)
    { float2 r = abs(arm.gb - _SalonProfilLakieru.xy); float m = (1. - smoothstep(.018, .060, max(r.x, r.y))) * _SalonLakierAktywny, det = clamp(dot(s.albedo, float3(.2126, .7152, .0722)) / max(.001, _SalonProfilLakieru.z), 0., 2.); s.albedo = lerp(s.albedo, _SalonKolor.rgb * det, m); }
    #endif
    float szorst = clamp(arm.g * _Roughness, .045, 1.); s.metal = saturate(arm.b * _Metallic);
    #ifdef _SKY_GLASS
    // szkło wież: alfa tekstury to rama (0) albo tafla (1); w tafli odbija się prawdziwe otoczenie
    float tafla = baza.a; szorst = lerp(.42, min(szorst, .06), tafla); s.metal = 0.; s.f0 = lerp(float3(.035, .035, .04), _GlassF0.rgb, tafla); s.tafla = tafla;
    // prawdziwe tafle nigdy nie są ustawione idealnie równo: każda odbija niebo odrobinę inaczej (do 0,3 stopnia), z daleka różnica znika
    { float2 uvT = MMUV(d.uv, _MainTex_ST, _MainTex_Rotation.xy, _MainTex_texCoord), id = floor(uvT), po = fwidth(uvT); float bl = saturate(1. - 2.5 * max(po.x, po.y)) * tafla; float3 bokT = normalize(cross(s.n, float3(0., 1., 0.)) + float3(1e-4, 0., 0.)); s.n = normalize(s.n + (bokT * (BraxHasz(id) - .5) + float3(0., 1., 0.) * (BraxHasz(id + 17.3) - .5)) * (.011 * bl)); }
    #else
    #endif
    s.gladkosc = 1. - szorst;
    float ao = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, MMUV(d.uv, _OcclusionMap_ST, _OcclusionMap_Rotation.xy, _OcclusionMap_texCoord)).r; s.zaciem = lerp(1., lerp(ao, arm.r, _UseARMForAO), _OcclusionStrength) * lerp(.35, 1., saturate(d.zap.y));
    if (dot(_EmissionColor.rgb, _EmissionColor.rgb) > 0.) s.emisja = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, MMUV(d.uv, _EmissionMap_ST, _EmissionMap_Rotation.xy, _EmissionMap_texCoord)).rgb * _EmissionColor.rgb;
}
#endif
