// PRÓBA URP: ten sam shader co w grze (nazwa, właściwości, identyfikator pliku), światło liczone w Unity 6 URP.
// Gra używa dalej swojego pliku; ten trafia tylko do małego projektu galerii (unity-tools/mistrzowie/urp).
Shader "Braxhorn/CityStaticPBR"
{
    Properties
    {
        [MainTexture] _MainTex("Base colour (sRGB)", 2D) = "white" {}
        [MainColor] _Color("Base colour factor", Color) = (1,1,1,1)
        [HideInInspector] _SalonProfilLakieru("Showroom paint surface", Vector) = (0,0,1,0)
        [HideInInspector] _SalonKolor("Showroom paint colour", Color) = (1,1,1,1)
        [HideInInspector] _SalonLakierAktywny("Custom showroom paint", Float) = 0
        _MainTex_Rotation("Base UV off-diagonal terms", Vector) = (0,0,0,0)
        _MainTex_texCoord("Base UV set", Float) = 0
        _BumpMap("Normal (linear RGB or Unity packed)", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0,2)) = 1
        _BumpMap_Rotation("Normal UV off-diagonal terms", Vector) = (0,0,0,0)
        _BumpMap_texCoord("Normal UV set", Float) = 0
        _NormalEncoding("0 RGB XYZ / 1 Unity packed", Float) = 0
        _ARM("Linear AO / Roughness / Metallic", 2D) = "white" {}
        _ARM_Rotation("ARM UV off-diagonal terms", Vector) = (0,0,0,0)
        _ARM_texCoord("ARM UV set", Float) = 0
        _Roughness("Roughness factor", Range(0,1)) = .85
        _Metallic("Metallic factor", Range(0,1)) = 0
        _UseARMForAO("Use ARM red for AO", Float) = 0
        _OcclusionMap("Linear occlusion", 2D) = "white" {}
        _OcclusionMap_Rotation("AO UV off-diagonal terms", Vector) = (0,0,0,0)
        _OcclusionMap_texCoord("AO UV set", Float) = 0
        _OcclusionStrength("Texture AO strength", Range(0,1)) = 1
        _EmissionMap("Actual emissive surface texture", 2D) = "white" {}
        _EmissionMap_Rotation("Emission UV off-diagonal terms", Vector) = (0,0,0,0)
        _EmissionMap_texCoord("Emission UV set", Float) = 0
        [HDR] _EmissionColor("Actual emissive surface factor", Color) = (0,0,0,1)
        _VertexTint("Preserved glTF vertex colour", Float) = 1
        _Cutoff("Alpha cutoff (zero = opaque/blend)", Range(0,1)) = 0
        _AlphaClip("Alpha mask enabled", Float) = 0
        _Cull("Cull mode", Float) = 2
        [HideInInspector] _SrcBlend("Source blend", Float) = 1
        [HideInInspector] _DstBlend("Destination blend", Float) = 0
        [HideInInspector] _ZWrite("Depth write", Float) = 1
        [HideInInspector] _Transparent("Preserve blend alpha", Float) = 0
        _OffsetFactor("Depth offset factor", Float) = 0
        _OffsetUnits("Depth offset units", Float) = 0
        _SunDirection("Surface towards city sun", Vector) = (-.45,.78,-.42,0)
        _SunColor("City daylight colour", Color) = (1,.98,.94,1)
        _SunIntensity("City sun irradiance", Range(0,5)) = 2.4
        _SkyColor("City sky irradiance", Color) = (.60,.68,.78,1)
        _GroundColor("City ground irradiance", Color) = (.42,.40,.36,1)
        _AmbientIntensity("City ambient irradiance", Range(0,2)) = .65
        _ReflectionStrength("Broad sky reflection", Range(0,1)) = .4
        [Toggle(_SKY_GLASS)] _SkyGlass("Real sky panorama in the glass", Float) = 0
        _SkyPanorama("Sky panorama (latitude-longitude, HDR)", 2D) = "black" {}
        _SkyRotation("Sky panorama rotation (degrees, as the skybox)", Float) = 0
        _SkyExposure("Sky panorama exposure (as the skybox)", Float) = 1
        _GlassF0("Glass reflectance at normal incidence (linear)", Vector) = (.20,.22,.25,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Cull [_Cull]
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Offset [_OffsetFactor], [_OffsetUnits]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Wierzcholek
            #pragma fragment Obraz
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "../../Proba/Shadery/BraxPowierzchnia.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex WierzcholekCien
            #pragma fragment ObrazCien
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "../../Proba/Shadery/BraxPowierzchnia.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Offset [_OffsetFactor], [_OffsetUnits]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Wierzcholek
            #pragma fragment ObrazGlebia
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "../../Proba/Shadery/BraxPowierzchnia.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Offset [_OffsetFactor], [_OffsetUnits]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Wierzcholek
            #pragma fragment ObrazNormalne
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "../../Proba/Shadery/BraxPowierzchnia.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
