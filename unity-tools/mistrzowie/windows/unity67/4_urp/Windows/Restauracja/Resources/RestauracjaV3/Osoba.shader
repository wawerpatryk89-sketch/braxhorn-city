// Przeniesione na URP. Pola materiału bez zmian.
Shader "Braxhorn/Restauracja/Osoba"
{
    Properties
    {
        _MainTex ("Kolor", 2D) = "white" {}
        _Color ("Barwa", Color) = (1,1,1,1)
        _MR ("Szorstkość G, metal B", 2D) = "white" {}
        _Szorst ("Szorstkość", Range(0,1)) = 1
        _Metal ("Metal", Range(0,1)) = 0
        [Normal] _BumpMap ("Wypukłość", 2D) = "bump" {}
        _BumpScale ("Siła wypukłości", Float) = 1
        _Skora ("Skóra", Range(0,1)) = 0
        _Lampy ("Moc lamp", Float) = .28
        _Cutoff ("Próg", Range(0,1)) = .4
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Strony", Float) = 2
        [Toggle] _A2C ("Miękkie krawędzie", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "RenderType"="Opaque" "Queue"="Geometry+5" }
        Cull [_Cull]
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
            #pragma shader_feature_local _WYPUKLE
            #pragma shader_feature_local _WLOSY
            #pragma shader_feature_local _LISCIE
            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"
            #define MM_FORWARD
            #include "Assets/Windows/URP/Powierzchnie/P_RestauracjaV3_Osoba.hlsl"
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
            #pragma shader_feature_local _WYPUKLE
            #pragma shader_feature_local _WLOSY
            #pragma shader_feature_local _LISCIE
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define MM_CIEN
            #include "Assets/Windows/URP/Powierzchnie/P_RestauracjaV3_Osoba.hlsl"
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
            #pragma shader_feature_local _WYPUKLE
            #pragma shader_feature_local _WLOSY
            #pragma shader_feature_local _LISCIE
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #define MM_GLEBIA
            #include "Assets/Windows/URP/Powierzchnie/P_RestauracjaV3_Osoba.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors" Tags { "LightMode"="MotionVectors" }
            ZWrite On ColorMask RG
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
            #pragma shader_feature_local _WYPUKLE
            #pragma shader_feature_local _WLOSY
            #pragma shader_feature_local _LISCIE
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #define MM_WEKTORY
            #include "Assets/Windows/URP/Powierzchnie/P_RestauracjaV3_Osoba.hlsl"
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
            #pragma shader_feature_local _WYPUKLE
            #pragma shader_feature_local _WLOSY
            #pragma shader_feature_local _LISCIE
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #define MM_NORMALNE
            #include "Assets/Windows/URP/Powierzchnie/P_RestauracjaV3_Osoba.hlsl"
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
            #pragma shader_feature_local _WYPUKLE
            #pragma shader_feature_local _WLOSY
            #pragma shader_feature_local _LISCIE
            #pragma shader_feature EDITOR_VISUALIZATION
            #define MM_META
            #include "Assets/Windows/URP/Powierzchnie/P_RestauracjaV3_Osoba.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
