// Włosy, brwi, broda i rzęsy: kosmyki na kartach. Dwa odblaski wzdłuż pasma (jasny i zabarwiony), miękkie krawędzie z wygładzania MSAA. (URP)
Shader "Braxhorn/ObsadaG/Wlosy"
{
    Properties
    {
        _MainTex ("Kosmyki", 2D) = "white" {}
        _Color ("Barwa", Color) = (1,1,1,1)
        _Cutoff ("Próg", Range(0,1)) = .36
        _Polysk ("Siła odblasku", Range(0,1)) = .35
        _Gestosc ("Zagęszczenie z daleka", Range(0,1)) = .25
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float4 _MainTex_TexelSize;
    CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST; half4 _Color; half _Cutoff, _Polysk, _Gestosc;
    CBUFFER_END
    #include "ObsadaUrp.hlsl"
    half Krycie(float2 uv) { float2 d = max(abs(ddx(uv)), abs(ddy(uv))) * _MainTex_TexelSize.zw; float mip = max(0, log2(max(max(d.x, d.y), 1e-5))); return half(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a * (1 + mip * _Gestosc)); }
    half Pasmo(half3 t, half3 h, half ostrosc) { float th = dot(t, h); return half(smoothstep(-1, 0, th) * pow(sqrt(max(1e-5, 1 - th * th)), ostrosc)); }
    half3 Wlos(Light q, half3 a, half3 n, half3 t, half3 v, half szum)
    {
        half3 sw = q.color * (q.distanceAttenuation * q.shadowAttenuation), l = q.direction, h = half3(SafeNormalize(l + v)); half nl = dot(n, l);
        half p1 = Pasmo(half3(normalize(t + n * (-.10h + szum * .22h))), h, 95), p2 = Pasmo(half3(normalize(t + n * (.16h + szum * .22h))), h, 26);
        half3 w = a * sw * saturate(nl * .68h + .32h) + sw * (saturate(nl * .8h + .3h) * _Polysk) * (p1 * .28h + p2 * .85h * (a * 2.2h + .015h));
        half tyl = half(pow(saturate(dot(-v, l)), 4)) * saturate(1 - abs(dot(n, v))); return w + a * sw * (tyl * 1.2h);
    }
    half4 Obraz(Dalej i) : SV_Target
    {
        UNITY_SETUP_INSTANCE_ID(i);
        half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); half al = Krycie(i.uv), kr = saturate((al - _Cutoff) / max(fwidth(al), 1e-3h) + .5h); clip(kr - .02h);
        half3 a = c.rgb * _Color.rgb, n = normalize(i.n), t = normalize(i.b), v = half3(GetWorldSpaceNormalizeViewDir(i.w)); half szum = c.g * 1.6h - .25h; float2 ekran = GetNormalizedScreenSpaceUV(i.pos);
        half3 wyn = Wlos(BraxSlonce(i.w, BraxWnetrze(i.w)), a, n, t, v, szum);
        #if defined(_ADDITIONAL_LIGHTS)
            InputData inputData = (InputData)0; inputData.positionWS = i.w; inputData.normalizedScreenSpaceUV = ekran; uint ile = GetAdditionalLightsCount(); half3 lampy = 0;
            LIGHT_LOOP_BEGIN(ile)
                lampy += Wlos(GetAdditionalLight(lightIndex, i.w, half4(1, 1, 1, 1)), a, n, t, v, szum);
            LIGHT_LOOP_END
            wyn += lampy * _BraxSila.y;
        #endif
        half3 oto = Otoczenie(n, i.w) * GetScreenSpaceAmbientOcclusion(ekran).indirectAmbientOcclusion, hg = half3(normalize(half3(0, 1, 0) + v));
        wyn += a * oto + oto * (_Polysk * Pasmo(half3(normalize(t + n * (.05h + szum * .2h))), hg, 34)) * (a * 1.8h + .012h);
        return half4(max(wyn, 0), kr);
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest+10" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off AlphaToMask On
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
            Cull Off ZWrite On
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
            Cull Off ZWrite On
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
            Cull Off ZWrite On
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
