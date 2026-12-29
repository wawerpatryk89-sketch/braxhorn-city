#ifndef MM_PRZEBIEGI_INCLUDED
#define MM_PRZEBIEGI_INCLUDED
#ifdef MM_PO_CIECIU
#define MM_PRZEJSCIE(d, cs) MM_PO_CIECIU(d, cs)
#else
#define MM_PRZEJSCIE(d, cs)
#endif
// Przebiegi wspólne. Przed dołączeniem: MM_FORWARD, MM_CIEN, MM_GLEBIA, MM_NORMALNE, MM_WEKTORY albo MM_META.
// MM_WEKTORY (właściciel 29.12.2026, 15:09: „wszystko pomazane”): obiekt mówi wygładzaniu DLSS, skąd przyszedł. Bez tego za rogami Braxa zostawały 3–4 duchy z poprzednich klatek.
#if defined(MM_WEKTORY)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"
#endif
struct MMWyj
{
    precise float4 cs : SV_POSITION; float4 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float4 t : TEXCOORD3; float4 kol : TEXCOORD4; float2 zap : TEXCOORD5;
#ifdef MM_WLASNE
    float4 wl1 : TEXCOORD9; float4 wl2 : TEXCOORD10;
#endif
#if defined(MM_WEKTORY)
    float4 teraz : TEXCOORD11; float4 przed : TEXCOORD12;
#endif
#if defined(MM_FORWARD) && USE_VERTEX_SHADOW_COORD_INTERPOLATOR
    float4 cien : TEXCOORD6;
#endif
#if defined(MM_FORWARD) && USE_VERTEX_SH_INTERPOLATOR
    half3 sh : TEXCOORD7;
#endif
#if defined(MM_FORWARD) && defined(USE_APV_PROBE_OCCLUSION)
    float4 sonda : TEXCOORD8;
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};
#if defined(MM_CIEN)
float3 _LightDirection, _LightPosition;
#endif
#if defined(MM_META)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
#endif
#if defined(MM_NORMALNE)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
#endif

MMWyj MMVert(MMWierz v)
{
    MMWyj o = (MMWyj)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
#ifdef MM_WLASNE
    MMWierzcholek(v, o.wl1, o.wl2);
#endif
#ifdef MM_SWIAT      // wierzchołek już stoi na swoim miejscu w świecie: przy rysowaniu przez kartę Unity podaje w macierzy środek zasięgu, a nie jedynkę
    o.ws = MMRuch(v.pos.xyz, v); o.n = v.normal * rsqrt(max(dot(v.normal, v.normal), 1e-12)); float3 t = v.tangent.xyz; t *= rsqrt(max(dot(t, t), 1e-12)); o.t = float4(t, v.tangent.w);
#else
    o.ws = MMRuch(TransformObjectToWorld(v.pos.xyz), v); o.n = TransformObjectToWorldNormal(v.normal); float3 t = mul((float3x3)GetObjectToWorldMatrix(), v.tangent.xyz); t *= rsqrt(max(dot(t, t), 1e-12)); o.t = float4(t, v.tangent.w * GetOddNegativeScale());
#endif
    o.uv = float4(v.uv0, v.uv1); o.kol = v.kol; o.zap = MMZapis(v.zap3, v.zap7);
#if defined(MM_META)
    o.cs = UnityMetaVertexPosition(v.pos.xyz, v.uv1, v.uv2);
#elif defined(MM_CIEN)
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 L = normalize(_LightPosition - o.ws);
    #else
    float3 L = _LightDirection;
    #endif
    o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.ws, o.n, L)));
#else
    o.cs = TransformWorldToHClip(o.ws);
#endif
#if defined(MM_WEKTORY)      // wiatr przesuwa tak samo teraz i przedtem, więc liczy się tylko ruch samego obiektu i jego kości
    float3 st = unity_MotionVectorsParams.x == 1. ? v.stara : v.pos.xyz, wp = mul(UNITY_PREV_MATRIX_M, float4(st, 1.)).xyz + (o.ws - TransformObjectToWorld(v.pos.xyz));
    o.teraz = mul(_NonJitteredViewProjMatrix, float4(o.ws, 1.)); o.przed = mul(_PrevViewProjMatrix, float4(wp, 1.));
#endif
#if defined(MM_FORWARD)
    #if USE_VERTEX_SHADOW_COORD_INTERPOLATOR
    o.cien = TransformWorldToShadowCoord(o.ws, false);
    #endif
    #if USE_VERTEX_SH_INTERPOLATOR
        #ifdef USE_APV_PROBE_OCCLUSION
    o.sh = SampleProbeSHVertex(o.ws, o.n, GetWorldSpaceNormalizeViewDir(o.ws), o.sonda);
        #else
    o.sh = SampleProbeSHVertex(o.ws, o.n, GetWorldSpaceNormalizeViewDir(o.ws));
        #endif
    #endif
#endif
    return o;
}
MMDane MMZbierz(MMWyj i, bool przod)
{
    MMDane d; d.uv = i.uv; d.ws = i.ws; d.wid = GetWorldSpaceNormalizeViewDir(i.ws); d.n = i.n; d.t = i.t; d.kol = i.kol; d.zap = i.zap; d.przod = przod;
#ifdef MM_WLASNE
    d.wl1 = i.wl1; d.wl2 = i.wl2;
#endif
    return d;
}

#if defined(MM_FORWARD)
void MMFrag(MMWyj i, bool przod : SV_IsFrontFace, out half4 kolor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint warstwy : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    #ifdef MM_ZASLONIETE
    MM_ZASLONIETE(i.cs);
    #endif
    MMDane d = MMZbierz(i, przod); MMPow p = MMPusta(d); MMPowierzchnia(d, p); clip(p.ciecie); LODFadeCrossFade(i.cs); MM_PRZEJSCIE(d, i.cs);
    #ifndef MM_PRZEZROCZYSTE
    #define MM_PRZEZROCZYSTE false
    #endif
    bool przezr = MM_PRZEZROCZYSTE;
    float mokro = 0.; 
    #ifndef MM_BEZ_POGODY   // ludzie mokną osobno (BraxMokrzyMM)
    if (!przezr) mokro = MMPogoda(d, p);
    #endif

    SurfaceData s = (SurfaceData)0; s.albedo = p.albedo; s.metallic = p.metal; s.specular = p.f0; s.smoothness = MMBezIskier(p.gladkosc, p.n); s.normalTS = half3(0, 0, 1); s.emission = p.emisja; s.occlusion = p.zaciem;
    #ifdef MM_SZYBA
    float szyba = MMSzybaIle(d, p); s.occlusion *= 1. - szyba;
    #endif
    s.alpha = p.alfa; s.clearCoatMask = p.lakier; s.clearCoatSmoothness = p.lakierGl;
    InputData w = (InputData)0; w.positionWS = i.ws; w.normalWS = p.n; w.viewDirectionWS = d.wid; w.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); w.preExposureMultiplier = GetPreExposureMultiplier();
    #if defined(DEBUG_DISPLAY)
    w.positionCS = i.cs;
    #endif
    #if USE_VERTEX_SHADOW_COORD_INTERPOLATOR
    w.shadowCoord = i.cien;
    #else
    w.shadowCoord = MainLightShadowsAvailable() ? BraxCienWsp(i.ws, przezr, i.cs.xy) : float4(0, 0, 0, 0);
    #endif
    GIParams g = (GIParams)0; g.positionWS = i.ws; g.normalWS = p.n; g.viewDirWS = d.wid; g.positionSS = i.cs.xy; g.isSurfaceTypeTransparent = przezr;
    #if USE_VERTEX_SH_INTERPOLATOR
    g.vertexSH = i.sh;
    #endif
    #ifdef USE_APV_PROBE_OCCLUSION
    g.vertexProbeOcclusion = i.sonda;
    #endif
    InitializeBakedGI(g, w.bakedGI, w.shadowMask);
    #ifdef MM_SPECULAR
    const bool spec = true;
    #else
    const bool spec = false;
    #endif
    #ifdef MM_SZKLO
    const bool premul = true;   // szkło: odbicie zostaje pełne, przezroczyste jest tylko samo wnętrze szyby
    #else
    const bool premul = false;
    #endif
    #ifdef MM_LAKIER
    const bool lakier = true;
    #else
    const bool lakier = false;
    #endif
    URP_LIGHT_ACCUM4 c = UniversalFragmentPBR(w, s, spec, true, premul, lakier, true, przezr, true);
    #ifdef MM_PRZESWIT
    {
        Light sl = GetMainLight(w.shadowCoord, i.ws, w.shadowMask); float nl = dot(p.n, sl.direction), pr = pow(saturate(dot(d.wid, -sl.direction)), 4.) * p.przeswit, miek = saturate((nl + p.owiniecie) / (1. + p.owiniecie)) - saturate(nl);
        c.rgb += p.albedo * sl.color * sl.shadowAttenuation * (pr + max(miek, 0.)) * p.zaciem;
    }
    #endif
    #ifdef MM_SZYBA
    c.rgb += MMSzyba(d, p) * (szyba * lerp(.35, 1., p.zaciem));
    #endif
    // latarnie całego miasta i reflektory aut z siatki (BraxNocMM); we wnętrzach gasną, bo tam nie ma nieba
    c.rgb += BraxLampyMiasta(i.ws, p.n, d.wid, p.albedo * (1. - p.metal), lerp(float3(.04, .04, .04), p.albedo, p.metal), max(1. - p.gladkosc, .06)) * (p.zaciem * smoothstep(.02, .35, d.zap.y));
    if (mokro > .01) c.rgb += MMNieboWodne(i.ws, d.wid, p.n, p.gladkosc) * (mokro * p.zaciem * _BraxPogoda.x);
    c.rgb = min(max(c.rgb, 0.), 24.);   // odblask słońca na małej gładkiej rzeczy nie może być gwiazdą (właściciel 26.12, 02:46), usuwa też błędne wartości
    c.rgb = ClampExposed(w.preExposureMultiplier * BlendDistanceFog(BraxMgielka(c.rgb, i.ws), i.cs)); kolor = half4(c.rgb, przezr ? p.alfa : 1.);
    #ifdef MM_SZKLO
    { float fr = p.f0.g + (1. - p.f0.g) * MMPow5(1. - saturate(dot(p.n, d.wid))); kolor.a = saturate(p.alfa * (1. - fr) + fr); }
    #endif
    #ifdef _WRITE_RENDERING_LAYERS
    warstwy = EncodeMeshRenderingLayer();
    #endif
}
#elif defined(MM_META)
half4 MMFrag(MMWyj i) : SV_Target
{
    MMDane d = MMZbierz(i, true); MMPow p = MMPusta(d); MMPowierzchnia(d, p); MetaInput m = (MetaInput)0; m.Albedo = p.albedo * (1. - p.metal * .5); m.Emission = p.emisja; return UnityMetaFragment(m);
}
#elif defined(MM_WEKTORY)
float4 MMFrag(MMWyj i, bool przod : SV_IsFrontFace) : SV_Target0
{
    UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); MMDane d = MMZbierz(i, przod); MMPow p = MMPusta(d); MMPowierzchnia(d, p); clip(p.ciecie); LODFadeCrossFade(i.cs); MM_PRZEJSCIE(d, i.cs);
    return float4(CalcNdcMotionVectorFromCsPositions(i.teraz, i.przed), 0., 0.);
}
#elif defined(MM_NORMALNE)
void MMFrag(MMWyj i, bool przod : SV_IsFrontFace, out half4 n : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint warstwy : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); MMDane d = MMZbierz(i, przod); MMPow p = MMPusta(d); MMPowierzchnia(d, p); clip(p.ciecie); LODFadeCrossFade(i.cs); MM_PRZEJSCIE(d, i.cs);
    #ifndef MM_BEZ_POGODY
    MMPogoda(d, p);
    #endif
    n = half4(PackNormalWSToTexture(normalize(p.n)), 0.);
    #if defined(_WRITE_SMOOTHNESS)
    n.a = p.gladkosc;
    #endif
    #ifdef _WRITE_RENDERING_LAYERS
    warstwy = EncodeMeshRenderingLayer();
    #endif
}
#else   // cień i głębia
half4 MMFrag(MMWyj i, bool przod : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    #ifdef MM_CIECIE
    MMDane d = MMZbierz(i, przod); clip(MMCiecie(d));
    #endif
    LODFadeCrossFade(i.cs); MM_PRZEJSCIE(d, i.cs);
    #if defined(MM_CIEN)
    return 0;
    #else
    return i.cs.z;
    #endif
}
#endif
#endif
