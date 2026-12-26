// Liście drzew i krzewów. Pola materiału bez zmian.
Shader "Braxhorn/OsiedleLiscie"
{
    Properties
    {
        _MainTex ("Liście (RGBA)", 2D) = "white" {}
        _Cutoff ("Próg alfy", Range(0,1)) = .42
        _Leaf ("Zieleń liści", Color) = (.30,.45,.15,1)
        _Leaf2 ("Druga zieleń (odmiana drzew)", Color) = (.38,.47,.16,1)
        _MeanGamma ("Średnia jasność tekstury (gamma)", Float) = .118
        _MeanLinear ("Średnia jasność tekstury (linear)", Float) = .0158
        _Recolor ("Przemalowanie (min)", Range(0,1)) = .85
        _Detail ("Siła detalu tekstury", Range(0,1)) = .65
        _Gain ("Rozjaśnienie bez przemalowania", Float) = 1.1
        _Center ("Środek korony (obiekt)", Vector) = (0,0,0,0)
        _Radius ("Promień korony (obiekt)", Vector) = (1,1,1,0)
        _Sphere ("Udział normalnej korony", Range(0,1)) = .75
        _Wrap ("Owinięcie światła", Range(0,1)) = .45
        _Trans ("Prześwit pod słońce", Range(0,1)) = .35
        _Wind ("Ruch liści", Float) = .02
        _NoRecolor ("Bez przemalowania (rośliny z własnym kolorem)", Float) = 0
        _Up ("Normalna w górę (kępy traw)", Range(0,1)) = 0
        _InnerDark ("Ciemniejsze wnętrze korony", Range(0,1)) = .5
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
            #include "Assets/Windows/URP/Powierzchnie/P_Shaders_OsiedleLiscie.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Shaders_OsiedleLiscie.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Shaders_OsiedleLiscie.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Shaders_OsiedleLiscie.hlsl"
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
            #include "Assets/Windows/URP/Powierzchnie/P_Shaders_OsiedleLiscie.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
