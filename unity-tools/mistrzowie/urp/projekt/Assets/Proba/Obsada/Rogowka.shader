// Rogówka: cienka mokra powłoka na oku. Odbicie otoczenia i jeden żywy błysk lampy, bez którego oko wygląda na martwe. (URP)
Shader "Braxhorn/ObsadaG/Rogowka"
{
    Properties { _MainTex ("", 2D) = "white" {} _Blysk ("Błysk", Range(0,2)) = .9 _Odbicie ("Odbicia", Range(0,1)) = .8 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="AlphaTest+20" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Wierzcholek
            #pragma fragment Obraz
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; half _Blysk, _Odbicie;
            CBUFFER_END
            #include "ObsadaUrp.hlsl"
            half4 Obraz(Dalej i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 n = normalize(i.n), v = half3(GetWorldSpaceNormalizeViewDir(i.w)); half f = .03h + .97h * half(pow(1 - saturate(dot(n, v)), 5)); half3 oto = Otoczenie(half3(0, 1, 0), i.w);
                half3 bok = half3(normalize(cross(half3(0, 1, 0), v))), h = half3(normalize(v + half3(0, .75, 0) + bok * .42h)); half b = smoothstep(.9925h, .9965h, dot(n, h));
                half3 c = GlossyEnvironmentReflection(reflect(-v, n), i.w, .06h, 1, GetNormalizedScreenSpaceUV(i.pos)) * (f * _Odbicie * _BraxSila.z) + oto * (b * _Blysk);
                return half4(c, saturate(f * .5h));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
