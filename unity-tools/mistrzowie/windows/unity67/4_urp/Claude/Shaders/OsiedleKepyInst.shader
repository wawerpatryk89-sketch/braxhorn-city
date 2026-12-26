// Kępy trawy. Pola materiału bez zmian.
Shader "Braxhorn/OsiedleKepyInst"
{
    Properties
    {
        _MainTex ("Atlas kęp (RGBA)", 2D) = "white" {}
        _Cutoff ("Próg alfy", Range(0,1)) = .45
        _TipTint ("Odcień kart (mnożnik liniowy)", Vector) = (1,1,1,1)
        _GroundTex ("Trawnik: albedo", 2D) = "white" {}
        _GroundTint ("Trawnik: odcień (liniowo)", Vector) = (1,1,1,1)
        _Tile ("Trawnik: metry na kafel", Float) = 2
        _MacroTile ("Trawnik: metry na plamę", Float) = 29
        _MacroMix ("Trawnik: siła plam", Float) = .45
        _MacroMean ("Trawnik: średnia jasność", Float) = .1387
        _Dry ("Trawnik: odcień suchszy (liniowo)", Vector) = (1.12,1.02,.78,1)
        _DryMix ("Trawnik: siła przebarwień", Float) = .35
        _DryMean ("Trawnik: średnia zieleń", Float) = .1631
        _DryThr ("Trawnik: próg suchszych plam", Float) = 1.45
        _DryGain ("Trawnik: narastanie plam", Float) = 2.5
        _Stripe ("Trawnik: pas koszenia (m)", Float) = 1.8
        _StripeMix ("Trawnik: siła pasów", Float) = .045
        _BaseAO ("Cień u nasady", Range(0,1)) = .55
        _Wind ("Wiatr (m)", Float) = .04
        _Near ("Murawa: pełna gęstość do (m)", Float) = 10
        _Mid ("Murawa: połowa gęstości do (m)", Float) = 18
        _Far ("Murawa: koniec kęp (m)", Float) = 22
        _NearL ("Łąka: pełna gęstość do (m)", Float) = 12
        _MidL ("Łąka: połowa gęstości do (m)", Float) = 25
        _FarL ("Łąka: koniec kęp (m)", Float) = 30
        _LakaH ("Granica wysokości łąka/murawa (m)", Float) = .15
        _C0 ("Karta 0 (u, v, w, h)", Vector) = (0,0,1,1)
        _C1 ("Karta 1", Vector) = (0,0,1,1)
        _C2 ("Karta 2", Vector) = (0,0,1,1)
        _C3 ("Karta 3", Vector) = (0,0,1,1)
        _C4 ("Karta 4", Vector) = (0,0,1,1)
        _Cells ("Liczba kart", Float) = 5
        _AtlasAspect ("Atlas: szerokość / wysokość", Float) = 2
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
            #include "Assets/Windows/URP/Powierzchnie/P_Shaders_OsiedleKepyInst.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Shaders_OsiedleKepyInst.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Shaders_OsiedleKepyInst.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Shaders_OsiedleKepyInst.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Shaders_OsiedleKepyInst.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
