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
    float _MainTex_texCoord, _BumpMap_texCoord, _ARM_texCoord, _OcclusionMap_texCoord, _EmissionMap_texCoord, _SalonLakierAktywny, _BraxWarstwa, _BraxLisc, _BraxKaluze;
    float _BumpScale, _NormalEncoding, _Roughness, _Metallic, _UseARMForAO, _OcclusionStrength, _VertexTint, _Cutoff, _AlphaClip, _Cull, _SrcBlend, _DstBlend, _ZWrite, _Transparent, _OffsetFactor, _OffsetUnits;
    float _SunIntensity, _AmbientIntensity, _ReflectionStrength, _SkyGlass, _SkyRotation, _SkyExposure;
CBUFFER_END
// liście palm i drzew z materiałów miasta: wiatr tylko tam, gdzie BraxMaterialyURP oznaczył liść
float3 MMRuch(float3 ws, MMWierz v) { if (_BraxLisc < .01) return ws; float4x4 m = GetObjectToWorldMatrix(); return ws + BraxUgiecie(ws, float3(m._m03, m._m13, m._m23)) * _BraxLisc; }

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
    float tafla = baza.a; szorst = lerp(.42, min(szorst, .06), tafla); s.metal = 0.; s.f0 = lerp(float3(.035, .035, .04), _GlassF0.rgb, tafla);
    #else
    #endif
    s.gladkosc = 1. - szorst;
    // KAŁUŻE NA DRODZE WYSPY (właściciel 28.12.2026, 23:48: białe obwódki na drodze). Woda stoi równo, więc w kałuży liczy się płaska droga, a nie odcisk opony pod wodą; brzeg kałuży jest matowy jak ziemia, a nie półbłyszczący.
    // Tylko materiały drogi (BraxWyspaGra ustawia _BraxKaluze), reszta miasta bez zmian.
    if (_BraxKaluze > .5) { float wod = smoothstep(.62, .76, s.gladkosc); s.gladkosc = lerp(min(s.gladkosc, .2), s.gladkosc, wod); s.n = normalize(lerp(s.n, normalize(d.n), wod)); }
    float ao = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, MMUV(d.uv, _OcclusionMap_ST, _OcclusionMap_Rotation.xy, _OcclusionMap_texCoord)).r; s.zaciem = lerp(1., lerp(ao, arm.r, _UseARMForAO), _OcclusionStrength) * lerp(.35, 1., saturate(d.zap.y));
    if (dot(_EmissionColor.rgb, _EmissionColor.rgb) > 0.) s.emisja = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, MMUV(d.uv, _EmissionMap_ST, _EmissionMap_Rotation.xy, _EmissionMap_texCoord)).rgb * _EmissionColor.rgb;
}
#endif
