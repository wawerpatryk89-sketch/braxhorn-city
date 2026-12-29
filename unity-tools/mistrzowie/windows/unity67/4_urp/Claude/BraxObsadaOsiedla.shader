// Ludzie na mieście. Pola materiału bez zmian.
Shader "Braxhorn/Obsada Osiedla"
{
    Properties
    {
        _MainTex ("Kolor źródłowy", 2D) = "white" {}
        _BumpMap ("Normalne", 2D) = "bump" {}
        _MetalSmooth ("Metal w R, gładkość w A", 2D) = "black" {}
        _FaceTex ("Fazy powiek i warg", 2D) = "black" {}
        _Blink ("Powieki", Range(0,1)) = 0
        _Speech ("Usta", Range(0,1)) = 0
        // Mnożnik gładkości. 1 = dokładnie to, co jest w mapie (zachowanie bez zmian).
        // Zmierzone 16.11: u Patryka 52 % powierzchni ma gładkość 0,4–0,5, a odchylenie w całej
        // mapie to 0,11 — czyli skóra, koszula, spodnie i buty odbijają światło prawie tak samo.
        // Oko czyta jeden połysk na wszystkim jako plastik. Ten mnożnik ścina poziom, zachowując
        // różnice tam, gdzie w mapie są. Metaliczności NIE rusza.
        _Gladkosc ("Mnożnik gładkości (1 = jak w mapie)", Range(0,1)) = 1
        // Metaliczność. Zmierzone 16.11: imprezowiczka ma 0,60 na CAŁEJ postaci — skóra
        // i tkanina nie są metalem, a przy takiej wartości materiał traci własny kolor
        // i staje się ciemnym lustrem. To znany artefakt generatorów 3D (Tripo).
        // 0 = metaliczność wyłączona, 1 = dokładnie to, co w mapie.
        _MetalMnoznik ("Mnożnik metaliczności", Range(0,1)) = 1
        // Siła mapy normalnych. Zmierzone: u Ewy 74 % pikseli nie ma żadnej faktury
        // (odchylenie 0,021), u Patryka, bramkarza i imprezowiczki niewiele lepiej.
        // Płaska mapa normalnych nie rozbija odblasku, więc skóra odbija jak lakier.
        // Podbicie XY zwiększa mikrofakturę bez ruszania map.
        _SilaNormalnych ("Siła mapy normalnych", Range(0.5,3)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "RenderType"="Opaque" }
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
            #include "Assets/Windows/URP/Powierzchnie/P_Claude_BraxObsadaOsiedla.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Claude_BraxObsadaOsiedla.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Claude_BraxObsadaOsiedla.hlsl"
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
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #define MM_WEKTORY
            #include "Assets/Windows/URP/Powierzchnie/P_Claude_BraxObsadaOsiedla.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Claude_BraxObsadaOsiedla.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Claude_BraxObsadaOsiedla.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
