// Przeniesione na URP. Pola materiału bez zmian.
Shader "Braxhorn/ChampionsRyba"
{
    Properties
    {
        _MainTex ("Kolor (z modelu)", 2D) = "white" {}
        _Color ("Odcień (z modelu)", Color) = (1,1,1,1)
        _Gloss ("Gładkość", Range(0,1)) = .45
        _Metal ("Metaliczność", Range(0,1)) = 0
        _Cutoff ("Próg alfa (0 = bez)", Range(0,1)) = 0
        _Tryb ("0 ryba (ogon), 1 płaszczka (skrzydła)", Float) = 0
        _Dl ("Długość ciała wzdłuż z (j.)", Float) = 1
        _Szer ("Pół rozpiętości (j.)", Float) = .5
        _Amp ("Wychylenie (część długości / rozpiętości)", Float) = .1
        _Czest ("Uderzenia (rad/s)", Float) = 9
        _Fale ("Fale na długości ciała", Float) = .9
        [PerRendererData] _FazaRuchu ("Faza ogona", Float) = 0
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsRyba.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsRyba.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsRyba.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsRyba.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsRyba.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsRyba.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
