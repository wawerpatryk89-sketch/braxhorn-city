// Przeniesione na URP. Pola materiału bez zmian.
Shader "Braxhorn/ChampionsGrass"
{
    Properties
    {
        _MainTex ("Kolor", 2D) = "white" {}
        _BumpMap ("Normalna (GL)", 2D) = "bump" {}
        _ARM ("AO / Roughness / Metal", 2D) = "white" {}
        _Blade ("Geometry blades only", Float) = 0
        _Cull ("Cull mode", Float) = 2
        _Color ("Odcień", Color) = (1,1,1,1)
        _Dry ("Odcień suchszy (mnożnik liniowy, bez konwersji sRGB)", Vector) = (1.12,1.02,.78,1)
        _Tile ("Metry na kafel", Float) = 2
        _MacroTile ("Metry na dużą plamę", Float) = 29
        _MacroMix ("Siła plam", Range(0,1)) = .45
        _DryMix ("Siła przebarwień", Range(0,1)) = .35
        _Stripe ("Szerokość pasa koszenia (m)", Float) = 1.8
        _StripeMix ("Siła pasów", Range(0,.5)) = .045
        _BumpScale ("Siła wypukłości", Range(0,2)) = 1.1
        _Gloss ("Gładkość (mnożnik)", Range(0,1)) = .14
        _MacroMean ("Średnia jasność tekstury (liniowa, .3/.59/.11)", Float) = .1387
        _DryMean ("Średnia zieleń tekstury (liniowa)", Float) = .1631
        _DryThr ("Próg suchszych plam (× średnia)", Float) = 1.45
        _DryGain ("Narastanie suchszych plam", Float) = 2.5
        _SoilTex ("Ziemia: albedo", 2D) = "gray" {}
        _SoilBump ("Ziemia: normalna", 2D) = "bump" {}
        _SoilARM ("Ziemia: AO / roughness / metal", 2D) = "white" {}
        _SoilTile ("Ziemia: metry na kafel", Float) = 1.3
        _SoilTint ("Ziemia: mnożnik (liniowo)", Vector) = (1,1,1,1)
        _Mask ("Maska ziemi (R)", 2D) = "black" {}
        _MaskRect ("Maska: x0, z0, 1/szer., 1/dł. (m)", Vector) = (0,0,1,1)
        _SoilMix ("Udział ziemi", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsGrass.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsGrass.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsGrass.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsGrass.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Mistrzowie_ChampionsGrass.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
