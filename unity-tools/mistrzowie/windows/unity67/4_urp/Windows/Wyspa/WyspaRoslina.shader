// ROŚLINY WYSPY na URP: drzewa, palmy, krzewy, trawa. Ruch na wietrze, światło prześwitujące przez liście.
Shader "Braxhorn/WyspaRoslina"
{
    Properties
    {
        [MainTexture] _MainTex ("Kolor", 2D) = "white" {}
        [MainColor] _Color ("Odcień", Color) = (1,1,1,1)
        _BumpMap ("Relief (RGB)", 2D) = "gray" {}
        _Orm ("Zaciemnienie, szorstkość, metal", 2D) = "white" {}
        _Relief ("Jest relief", Float) = 0
        _Cutoff ("Próg wycięcia", Range(0,1)) = .4
        _AlphaClip ("Wycinanie", Float) = 0
        _Szorstkosc ("Szorstkość", Range(0,1)) = .8
        _Przeswit ("Światło przez liść", Range(0,2)) = .6
        _Kula ("Korona jak bryła", Range(0,1)) = 0
        _Srodek ("Środek korony (xyz), promień (w)", Vector) = (0,1,0,1)
        _Wiatr ("Pień, gałęzie, liść, wysokość", Vector) = (.02,.03,.02,5)
        _Trawa ("Trawa", Float) = 0
        _Pien ("Gruby pień: promień, który się nie rusza (m)", Float) = 0
        _Mech ("Mech na korze i skale", Range(0,1)) = 0
        [NoScaleOffset] _DetalK ("Ziarno skały: kolor", 2D) = "gray" {}
        [NoScaleOffset] _DetalN ("Ziarno skały: relief", 2D) = "gray" {}
        _Detal ("Ziarno skały z bliska", Range(0,1)) = 0
        _Cull ("Strony", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull [_Cull]
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
            #pragma multi_compile_local _ BRAX_POSREDNIO
            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"
            #define MM_FORWARD
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Roslina.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex RVert
            #pragma fragment RFrag
            #pragma multi_compile_local _ BRAX_POSREDNIO
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define MM_CIEN
            #define MM_CHUDE
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Roslina.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex RVert
            #pragma fragment RFrag
            #pragma multi_compile_local _ BRAX_POSREDNIO
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #define MM_GLEBIA
            #define MM_CHUDE
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Roslina.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex RVert
            #pragma fragment RFrag
            #pragma multi_compile_local _ BRAX_POSREDNIO
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #define MM_NORMALNE
            #define MM_CHUDE
            #include "Assets/Windows/URP/Powierzchnie/P_Wyspa_Roslina.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
