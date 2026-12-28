// SKAŁY WYSPY na URP: kamień układany z trzech stron w metrach świata, więc nigdzie się nie rozciąga; z bliska pęknięcia i ziarno, na wierzchu mech (właściciel 28.12.2026, 18:32).
Shader "Braxhorn/WyspaSkala"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Skała", 2D) = "gray" {}
        [NoScaleOffset] _BumpMap ("Relief", 2D) = "bump" {}
        [NoScaleOffset] _ARM ("Zaciemnienie, szorstkość", 2D) = "white" {}
        _Color ("Odcień", Color) = (1,1,1,1)
        _Kafel ("Metry gry na kafel", Float) = 8
        _Mech ("Mech", Range(0,1)) = .7
        _Relief ("Siła reliefu", Range(0,3)) = 1.5
        _Mokro ("Wilgoć w grocie", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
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
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Skala.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Skala.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Skala.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Skala.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
