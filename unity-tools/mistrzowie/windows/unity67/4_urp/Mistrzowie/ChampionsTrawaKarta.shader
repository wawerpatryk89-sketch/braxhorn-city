// Trawa. Pola materiału bez zmian.
Shader "Braxhorn/ChampionsTrawaKarta"
{
    Properties
    {
        _MainTex ("Karta (RGBA)", 2D) = "white" {}
        _Color ("Odcień (do zieleni trawnika)", Color) = (1,1,1,1)
        _Cutoff ("Próg alfa", Range(0,1)) = .5
        _Zasieg ("Zasięg (j. gry)", Float) = 15
        _Blisko ("Pełna gęstość do (j. gry)", Float) = 7
        _Pas ("Pas zaniku (j. gry)", Float) = 3
        [HideInInspector] _Gotowosc ("Pokrycie po starcie", Range(0,1)) = 1
        _Nasada ("Cień przy nasadzie", Range(0,1)) = .55
        _NasadaPas ("Wysokość cienia (1 / część karty)", Float) = 1.6
        _Wiatr ("Wiatr: wychylenie czubka (j. gry)", Float) = .025
        _Gloss ("Gładkość", Range(0,1)) = .12
        _LawnTex ("Trawnik: zdjęcie (plamy)", 2D) = "gray" {}
        _Dry ("Odcień suchszy", Vector) = (1.12,1.02,.78,1)
        _MacroTile ("Metry na dużą plamę", Float) = 29
        _MacroMix ("Siła plam", Range(0,1)) = .45
        _MacroMean ("Średnia jasność zdjęcia", Float) = .1387
        _DryMix ("Siła przebarwień", Range(0,1)) = .35
        _DryMean ("Średnia zieleń zdjęcia", Float) = .1631
        _DryThr ("Próg suchszych plam", Float) = 1.45
        _DryGain ("Narastanie suchszych plam", Float) = 2.5
        _Stripe ("Szerokość pasa koszenia", Float) = 1.8
        _StripeMix ("Siła pasów", Range(0,.5)) = .045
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsTrawaKarta.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsTrawaKarta.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsTrawaKarta.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsTrawaKarta.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsTrawaKarta.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
