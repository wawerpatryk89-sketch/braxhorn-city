// Skóra, ubrania, oczy, zęby, buty i naszywki pracowników. Skóra: światło wchodzi pod powierzchnię, czerwień rozchodzi się najdalej. (URP)
Shader "Braxhorn/ObsadaG/Cialo"
{
    Properties
    {
        _MainTex ("Kolor", 2D) = "white" {}
        _Color ("Barwa", Color) = (1,1,1,1)
        [Normal] _BumpMap ("Wypukłość", 2D) = "bump" {}
        _Wypukle ("Siła wypukłości", Float) = 0
        _PolyskTex ("Szorstkość", 2D) = "white" {}
        _MaPolysk ("Szorstkość z mapy", Range(0,1)) = 0
        _Szorst ("Szorstkość", Range(0,1)) = .7
        _Metal ("Metal", Range(0,1)) = 0
        _Odbicie ("Odbicia", Range(0,1)) = .5
        _Skora ("Skóra", Range(0,1)) = 0
        _Meszek ("Meszek tkaniny", Range(0,1)) = 0
        _Cutoff ("Próg przezroczystości", Range(-1,1)) = -1
        _CienOd ("Cień powieki od", Float) = 9
        _CienDo ("Cień powieki do", Float) = 10
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Strony", Float) = 2
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_PolyskTex); SAMPLER(sampler_PolyskTex);
    CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST; half4 _Color; half _Wypukle, _Szorst, _MaPolysk, _Metal, _Odbicie, _Skora, _Meszek, _Cutoff; float _CienOd, _CienDo;
    CBUFFER_END
    #include "ObsadaUrp.hlsl"
    half3 Skora(Light l, half3 n, half3 v, half3 dyf, half3 f0, half s, inout half3 suma)
    {
        half3 sw = l.color * (l.distanceAttenuation * l.shadowAttenuation); half nl = dot(n, l.direction);
        half3 zaw = _Skora * half3(.34, .12, .05) + .02; half3 lam = saturate((nl + zaw) / (1 + zaw)); lam = lerp(saturate(nl).xxx, lam, saturate(_Skora + .1));
        half fre = half(pow(1 - saturate(dot(v, SafeNormalize(l.direction + v))), 5));
        suma += dyf * sw * lam + (f0 + (1 - f0) * fre) * Ggx(n, v, l.direction, s) * saturate(nl) * sw * (_Odbicie * 2);
        return sw;
    }
    half4 Obraz(Dalej i, FRONT_FACE_TYPE przod : FRONT_FACE_SEMANTIC) : SV_Target
    {
        UNITY_SETUP_INSTANCE_ID(i);
        half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); clip(c.a - _Cutoff); half3 a = c.rgb * _Color.rgb; a *= half(lerp(1, .42, smoothstep(_CienOd, _CienDo, i.uv.y)));
        half3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _Wypukle); half3 ng = normalize(i.n) * IS_FRONT_VFACE(przod, 1, -1);
        half3 n = _Wypukle < .001h ? ng : half3(normalize(i.t * nt.x + i.b * nt.y + ng * max(nt.z, .001h)));
        half3 v = half3(GetWorldSpaceNormalizeViewDir(i.w)); half s = lerp(_Szorst, SAMPLE_TEXTURE2D(_PolyskTex, sampler_PolyskTex, i.uv).r, _MaPolysk);
        float2 ekran = GetNormalizedScreenSpaceUV(i.pos); half ao = GetScreenSpaceAmbientOcclusion(ekran).indirectAmbientOcclusion;
        half3 f0 = lerp(half3(.04, .04, .04) * (1 - .3h * _Skora), a, _Metal), dyf = a * (1 - _Metal), wyn = 0;
        half3 sw = Skora(BraxSlonce(i.w, BraxWnetrze(i.w)), n, v, dyf, f0, s, wyn);
        #if defined(_ADDITIONAL_LIGHTS)
            InputData inputData = (InputData)0; inputData.positionWS = i.w; inputData.normalizedScreenSpaceUV = ekran; uint ile = GetAdditionalLightsCount(); half3 lampy = 0;
            LIGHT_LOOP_BEGIN(ile)
                Skora(GetAdditionalLight(lightIndex, i.w, half4(1, 1, 1, 1)), n, v, dyf, f0, s, lampy);
            LIGHT_LOOP_END
            wyn += lampy * _BraxSila.y;
        #endif
        half brzeg = 1 - saturate(dot(n, v)), mesz = brzeg * brzeg * brzeg * _Meszek; half3 ns = half3(normalize(lerp(n, ng, .55h * _Skora))), oto = Otoczenie(ns, i.w) * ao;
        wyn += dyf * oto * lerp(half3(1, 1, 1), half3(1.06, .99, .95), _Skora) + a * half3(1, .34, .2) * oto * (brzeg * brzeg * .22h * _Skora);
        half3 fr = f0 + (max(1 - s, f0) - f0) * half(pow(brzeg, 5));
        wyn += GlossyEnvironmentReflection(reflect(-v, n), i.w, s, ao, ekran) * fr * (_Odbicie * _BraxSila.z) + (oto + sw * .3h) * mesz * (a * .6h + .03h);
        return half4(max(wyn, 0), 1);
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+5" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Wierzcholek
            #pragma fragment Obraz
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull [_Cull] ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex WierzcholekCien
            #pragma fragment Wytnij
            #pragma multi_compile_instancing
            half4 Wytnij(Dalej i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull [_Cull] ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Wierzcholek
            #pragma fragment Wytnij
            #pragma multi_compile_instancing
            half4 Wytnij(Dalej i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff); return half4(i.pos.z, 0, 0, 0); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull [_Cull] ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Wierzcholek
            #pragma fragment Wytnij
            #pragma multi_compile_instancing
            half4 Wytnij(Dalej i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff); return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
