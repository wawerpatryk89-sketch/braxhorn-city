// Powierzchnie galerii: te same właściwości i to samo liczenie map co Braxhorn/ChampionsPBR w grze, światło z BraxUrp.hlsl.
#ifndef BRAX_POWIERZCHNIA_INCLUDED
#define BRAX_POWIERZCHNIA_INCLUDED
#include "BraxUrp.hlsl"

TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
TEXTURE2D(_ARM); SAMPLER(sampler_ARM);
TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);
TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST, _BumpMap_ST, _ARM_ST, _OcclusionMap_ST, _EmissionMap_ST;
    float4 _MainTex_Rotation, _BumpMap_Rotation, _ARM_Rotation, _OcclusionMap_Rotation, _EmissionMap_Rotation;
    half4 _Color, _SkyColor, _GroundColor, _EmissionColor;
    float4 _GlassF0;
    float _MainTex_texCoord, _BumpMap_texCoord, _ARM_texCoord, _OcclusionMap_texCoord, _EmissionMap_texCoord;
    half _BumpScale, _NormalEncoding, _Roughness, _Metallic, _UseARMForAO, _OcclusionStrength;
    half _Cutoff, _AlphaClip, _Transparent, _VertexTint, _AmbientIntensity, _SkyGlass;
CBUFFER_END

struct Wejscie
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 tangentOS : TANGENT;
    float2 uv : TEXCOORD0;
    float2 uv1 : TEXCOORD1;
    float4 bake3 : TEXCOORD3;
    half4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct Dalej
{
    float4 positionCS : SV_POSITION;
    float4 uv : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    half3 normalWS : TEXCOORD2;
    half4 tangentWS : TEXCOORD3;
    half2 baked : TEXCOORD4;
    half4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

float2 MapUV(float4 uv, float4 st, float2 rotation, float set)
{
    float2 p = lerp(uv.xy, uv.zw, saturate(set));
    return float2(p.x * st.x + p.y * rotation.y, p.x * rotation.x + p.y * st.y) + st.zw;
}

Dalej Wierzcholek(Wejscie i)
{
    Dalej o = (Dalej)0;
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_TRANSFER_INSTANCE_ID(i, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS = half3(TransformObjectToWorldNormal(i.normalOS));
    float3 t = TransformObjectToWorldDir(i.tangentOS.xyz, false);
    t *= rsqrt(max(dot(t, t), 1e-12));
    o.tangentWS = half4(t, i.tangentOS.w * GetOddNegativeScale());
    o.uv = float4(i.uv, i.uv1);
    o.color = i.color;
    half jest = half(step(abs(i.bake3.w - 2718.0), .1) * step(.99, i.bake3.z));     // zapieczony cień starego oświetlenia, jeśli siatka go ma
    o.baked = lerp(half2(1, 1), half2(i.bake3.xy), jest);
    return o;
}

half4 Kolor(Dalej i)
{
    half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, MapUV(i.uv, _MainTex_ST, _MainTex_Rotation.xy, _MainTex_texCoord));
    half4 w = lerp(half4(1, 1, 1, 1), i.color, _VertexTint);
    return half4(c.rgb * _Color.rgb * w.rgb, c.a * _Color.a * w.a);
}

half3 Normalna(Dalej i, half strona)
{
    float2 uv = MapUV(i.uv, _BumpMap_ST, _BumpMap_Rotation.xy, _BumpMap_texCoord);
    half4 q = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv);
    half3 m = lerp(q.xyz * 2 - 1, UnpackNormal(q), _NormalEncoding);
    m.xy *= _BumpScale;
    m = normalize(m);
    half3 n = normalize(i.normalWS), t = i.tangentWS.xyz, b;
    bool zwykle = dot(_BumpMap_Rotation.xy, _BumpMap_Rotation.xy) < 1e-12 && _BumpMap_ST.x > 0 && _BumpMap_ST.y > 0;
    if (dot(t, t) > .1 && abs(i.tangentWS.w) > .1 && _BumpMap_texCoord < .5 && zwykle)
    {
        t = normalize(t - n * dot(n, t));
        b = cross(n, t) * i.tangentWS.w;
    }
    else
    {
        // bez stycznych w siatce: układ z pochodnych, w pełnej dokładności (na telefonie half dawał czarne ściany)
        float3 nF = normalize(float3(n)), dx = ddx(i.positionWS), dy = ddy(i.positionWS);
        float2 ux = ddx(uv), uy = ddy(uv);
        float3 py = cross(dy, nF), px = cross(nF, dx);
        float3 tF = py * ux.x + px * uy.x, bF = py * ux.y + px * uy.y;
        float3 aT = abs(tF), aB = abs(bF);
        float naj = max(max(max(aT.x, aT.y), max(aT.z, aB.x)), max(aB.y, aB.z));
        float od = naj > 0.0 ? 1.0 / naj : 0.0;
        tF *= od; bF *= od;
        float sk = rsqrt(max(max(dot(tF, tF), dot(bF, bF)), 1.0));
        t = half3(tF * sk); b = half3(bF * sk);
    }
    return normalize(t * m.x + b * m.y + n * m.z) * strona;
}

half4 Obraz(Dalej i, FRONT_FACE_TYPE przod : FRONT_FACE_SEMANTIC) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half4 c = Kolor(i);
    clip(lerp(1, c.a - _Cutoff, _AlphaClip));
    half3 n = Normalna(i, IS_FRONT_VFACE(przod, 1, -1));
    half3 v = half3(GetWorldSpaceNormalizeViewDir(i.positionWS));
    float2 ekran = GetNormalizedScreenSpaceUV(i.positionCS);
    half3 arm = SAMPLE_TEXTURE2D(_ARM, sampler_ARM, MapUV(i.uv, _ARM_ST, _ARM_Rotation.xy, _ARM_texCoord)).rgb;
    half szorst = clamp(arm.g * _Roughness, .06, 1), metal = saturate(arm.b * _Metallic);
    half szyba = _SkyGlass * c.a;                                                       // szkło fasad: rama siedzi w kanale alfa
    szorst = lerp(szorst, lerp(.45h, szorst, c.a), _SkyGlass);
    half aoMapa = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, MapUV(i.uv, _OcclusionMap_ST, _OcclusionMap_Rotation.xy, _OcclusionMap_texCoord)).r;
    half ao = lerp(1, lerp(aoMapa, arm.r, _UseARMForAO), _OcclusionStrength);
    AmbientOcclusionFactor ekranAO = GetScreenSpaceAmbientOcclusion(ekran);
    half zakamarek = min(ao, ekranAO.indirectAmbientOcclusion) * lerp(.4h, 1, saturate(i.baked.y));

    half alfa = 1;
    BRDFData brdf;
    InitializeBRDFData(c.rgb, metal, half3(0, 0, 0), 1 - szorst, alfa, brdf);
    brdf.specular = lerp(brdf.specular, half3(_GlassF0.rgb), szyba);

    half wnetrze = BraxWnetrze(i.positionWS);
    // na dworze niebo i ziemia, w środku białe światło odbite od podłóg i ścian (sufity jaśniejsze niż pod niebem); .65 to zwykłe _AmbientIntensity materiałów
    half3 naDworze = lerp(_GroundColor.rgb, _SkyColor.rgb, n.y * .5h + .5h) * _AmbientIntensity;
    half3 wSrodku = lerp(half3(.50h, .475h, .445h), half3(.40h, .395h, .385h), n.y * .5h + .5h) * (_AmbientIntensity * 1.54h * _BraxSila.x);
    half3 stale = lerp(naDworze, wSrodku, wnetrze);
    half3 suma = brdf.diffuse * stale * zakamarek;
    Light slonce = BraxSlonce(i.positionWS, wnetrze);
    slonce.shadowAttenuation *= saturate(i.baked.x);
    slonce.color *= ekranAO.directAmbientOcclusion;
    suma += LightingPhysicallyBased(brdf, slonce, n, v);
    suma += BraxLampy(brdf, i.positionWS, n, v, ekran) * ekranAO.directAmbientOcclusion;
    half3 odbicie = BraxOdbicie(brdf, i.positionWS, n, v, zakamarek, ekran);
    suma += odbicie;
    suma += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, MapUV(i.uv, _EmissionMap_ST, _EmissionMap_Rotation.xy, _EmissionMap_texCoord)).rgb * _EmissionColor.rgb;

    // szkło: odbicie nie znika razem z przezroczystością
    half kryje = saturate(c.a + Max3(odbicie.r, odbicie.g, odbicie.b) * .6h);
    return half4(max(suma, 0), lerp(1, kryje, _Transparent));
}

// ---- cień, głębia i normalne (SSAO)
float3 _LightDirection;
Dalej WierzcholekCien(Wejscie i)
{
    Dalej o = Wierzcholek(i);
    float4 p = TransformWorldToHClip(ApplyShadowBias(o.positionWS, o.normalWS, _LightDirection));
    o.positionCS = ApplyShadowClamping(p);
    return o;
}
half4 ObrazCien(Dalej i) : SV_Target
{
    clip(lerp(1, Kolor(i).a - _Cutoff, _AlphaClip));
    clip(.5 - _Transparent);
    return 0;
}
half4 ObrazGlebia(Dalej i) : SV_Target
{
    clip(lerp(1, Kolor(i).a - _Cutoff, _AlphaClip));
    return half4(i.positionCS.z, 0, 0, 0);
}
half4 ObrazNormalne(Dalej i, FRONT_FACE_TYPE przod : FRONT_FACE_SEMANTIC) : SV_Target
{
    clip(lerp(1, Kolor(i).a - _Cutoff, _AlphaClip));
    return half4(NormalizeNormalPerPixel(i.normalWS * IS_FRONT_VFACE(przod, 1, -1)), 0);
}
#endif
