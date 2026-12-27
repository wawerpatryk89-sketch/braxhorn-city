// ZIEMIA WYSPY ZWIERZĄT na URP: własny shader terenu Unity (jeden przebieg na osiem gruntów).
Shader "Braxhorn/WyspaTeren"
{
    Properties
    {
        [NoScaleOffset] _Kolory ("Kolory gruntów", 2DArray) = "" {}
        [NoScaleOffset] _Reliefy ("Reliefy gruntów", 2DArray) = "" {}
        [NoScaleOffset] _Ormy ("Zaciemnienie i szorstkość", 2DArray) = "" {}
        [NoScaleOffset] _Maski1 ("Maski: piasek, trawa, ściółka, sucha trawa", 2D) = "red" {}
        [NoScaleOffset] _Maski2 ("Maski: sucha ziemia, skała, droga, mokry piasek", 2D) = "black" {}
        [NoScaleOffset] _Dziury ("Dziury", 2D) = "white" {}
        _MaDziury ("Dziury włączone", Float) = 0
        _Obszar ("Obszar", Vector) = (0,0,1,1)
        _Kafle1 ("Kafle 1", Vector) = (3.4,2.8,3.1,3.2)
        _Kafle2 ("Kafle 2", Vector) = (3.9,23,3.1,2.8)
        _O0 ("Trawa", Color) = (1,1,1,1)
        _O1 ("Piasek", Color) = (1,1,1,1)
        _O2 ("Ściółka", Color) = (1,1,1,1)
        _O3 ("Sucha trawa", Color) = (1,1,1,1)
        _O4 ("Sucha ziemia", Color) = (1,1,1,1)
        _O5 ("Skała", Color) = (1,1,1,1)
        _O6 ("Droga", Color) = (1,1,1,1)
        _O7 ("Mokry piasek", Color) = (1,1,1,1)
        _Poziom ("Poziom morza", Float) = -2.59
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "RenderType"="Opaque" "Queue"="Geometry-100" "TerrainCompatible"="True" }
        Cull Back
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
            #include_with_pragmas "Assets/Windows/URP/MMPragmyTeren.hlsl"
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #define MM_FORWARD
            #ifndef UNITY_DONT_INSTANCE_OBJECT_MATRICES
            #define UNITY_DONT_INSTANCE_OBJECT_MATRICES
            #endif
            #ifndef UNITY_ASSUME_UNIFORM_SCALING
            #define UNITY_ASSUME_UNIFORM_SCALING
            #endif
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Teren.hlsl"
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
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define MM_CIEN
            #ifndef UNITY_DONT_INSTANCE_OBJECT_MATRICES
            #define UNITY_DONT_INSTANCE_OBJECT_MATRICES
            #endif
            #ifndef UNITY_ASSUME_UNIFORM_SCALING
            #define UNITY_ASSUME_UNIFORM_SCALING
            #endif
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Teren.hlsl"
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
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #define MM_GLEBIA
            #ifndef UNITY_DONT_INSTANCE_OBJECT_MATRICES
            #define UNITY_DONT_INSTANCE_OBJECT_MATRICES
            #endif
            #ifndef UNITY_ASSUME_UNIFORM_SCALING
            #define UNITY_ASSUME_UNIFORM_SCALING
            #endif
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Teren.hlsl"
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
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #define MM_NORMALNE
            #ifndef UNITY_DONT_INSTANCE_OBJECT_MATRICES
            #define UNITY_DONT_INSTANCE_OBJECT_MATRICES
            #endif
            #ifndef UNITY_ASSUME_UNIFORM_SCALING
            #define UNITY_ASSUME_UNIFORM_SCALING
            #endif
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Teren.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
