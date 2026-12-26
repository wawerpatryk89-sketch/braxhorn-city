// Liście flory areny. Pola materiału bez zmian.
Shader "Braxhorn/Flora32/Leaves"
{
    Properties
    {
        _MainTex ("Albedo (alpha mask)", 2D) = "white" {}
        [NoScaleOffset] [Normal] _BumpMap ("Normals", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Cutoff", Range(0,1)) = 0.41
        _Glossiness ("Smoothness", Range(0,1)) = 0.08
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull Off
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"
            #define MM_FORWARD
            #include "Assets/Windows/URP/Powierzchnie/P_Arena2Flora_FloraLeaves.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define MM_CIEN
            #include "Assets/Windows/URP/Powierzchnie/P_Arena2Flora_FloraLeaves.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #define MM_GLEBIA
            #include "Assets/Windows/URP/Powierzchnie/P_Arena2Flora_FloraLeaves.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #define MM_NORMALNE
            #include "Assets/Windows/URP/Powierzchnie/P_Arena2Flora_FloraLeaves.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Meta" Tags { "LightMode"="Meta" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
            #pragma shader_feature EDITOR_VISUALIZATION
            #define MM_META
            #include "Assets/Windows/URP/Powierzchnie/P_Arena2Flora_FloraLeaves.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
