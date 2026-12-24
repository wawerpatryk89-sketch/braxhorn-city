// PRÓBA URP (24.12.2026, właściciel: „całą galerię puścić na URP, na Android"). Wspólne światło galerii i postaci w Unity 6 URP 17:
// słońce z cieniem, lampy (Forward+), odbicia z sond, zacienienie zakamarków (SSAO). Materiały i ich nazwy zostają z gry.
#ifndef BRAX_URP_INCLUDED
#define BRAX_URP_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _BraxWnetrzeMin, _BraxWnetrzeMax;    // budynek w świecie; w środku słońce wpada tylko tam, gdzie nie ma cienia dachu
half4 _BraxSila;                            // x stałe światło wnętrza, y lampy, z odbicia, w słońce

half BraxWnetrze(float3 p)
{
    float3 a = step(_BraxWnetrzeMin.xyz, p) * step(p, _BraxWnetrzeMax.xyz);
    return half(a.x * a.y * a.z);
}

Light BraxSlonce(float3 p, half wnetrze)
{
    Light l = GetMainLight();
    // Za zasięgiem cieni wnętrze jest w cieniu dachu, a plac w słońcu. Bez cieni (niska jakość) tak samo.
    half daleko = 1.0h - wnetrze;
    #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
        half cien = MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
        l.shadowAttenuation = lerp(cien, daleko, GetMainLightShadowFade(p));
    #else
        l.shadowAttenuation = daleko;
    #endif
    l.color *= _BraxSila.w;
    return l;
}

// Lampy: ta sama funkcja światła co URP Lit. inputData musi mieć tę nazwę (makro pętli Forward+ z niej czyta).
half3 BraxLampy(BRDFData brdf, float3 p, half3 n, half3 v, float2 ekran)
{
    half3 suma = 0;
    #if defined(_ADDITIONAL_LIGHTS)
        InputData inputData = (InputData)0;
        inputData.positionWS = p;
        inputData.normalizedScreenSpaceUV = ekran;
        uint ile = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(ile)
            Light l = GetAdditionalLight(lightIndex, p, half4(1, 1, 1, 1));
            suma += LightingPhysicallyBased(brdf, l, n, v);
        LIGHT_LOOP_END
        suma *= _BraxSila.y;
    #endif
    return suma;
}

half3 BraxOdbicie(BRDFData brdf, float3 p, half3 n, half3 v, half zakamarek, float2 ekran)
{
    half f = Pow4(1.0h - saturate(dot(n, v)));
    half3 o = GlossyEnvironmentReflection(reflect(-v, n), p, brdf.perceptualRoughness, 1.0h, ekran);
    return EnvironmentBRDFSpecular(brdf, f) * o * (zakamarek * _BraxSila.z);
}
#endif
