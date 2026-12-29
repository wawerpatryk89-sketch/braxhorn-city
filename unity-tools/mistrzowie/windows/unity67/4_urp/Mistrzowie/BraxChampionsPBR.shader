// Główna powierzchnia Miasta Mistrzów na URP: 4200 materiałów. Światło liczy URP, pola materiału bez zmian.
Shader "Braxhorn/ChampionsPBR"
{
    Properties
    {
        [HideInInspector] _BraxLisc ("Liść na wietrze", Float) = 0
        [MainTexture] _MainTex("Base colour (sRGB)", 2D) = "white" {}
        [MainColor] _Color("Base colour factor", Color) = (1,1,1,1)
        // 8.12 (owner 02:25 "co to są za testy, że padają? Trzeba to naprawić"): the showroom's atlas paint, as the city's
        // shader has had it since 6.12 (BRAX_SALON_LAKIER). The region's materials are moved from CityStaticPBR to this
        // shader (SunShadows) - without these the configurator's colour did nothing on the cars painted through an atlas.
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
        // Przesunięcie głębi (polygon offset): nowe elewacje wygrywają ze starą ścianą
        // w tym samym miejscu, więc nie migoczą (z-fighting). 0 = bez zmian.
        _OffsetFactor("Depth offset factor", Float) = 0
        _OffsetUnits("Depth offset units", Float) = 0
        _SunDirection("Surface towards city sun", Vector) = (-.45,.78,-.42,0)
        _SunColor("City daylight colour", Color) = (1,.98,.94,1)
        _SunIntensity("City sun irradiance", Range(0,5)) = 2.4
        _SkyColor("City sky irradiance", Color) = (.60,.68,.78,1)
        _GroundColor("City ground irradiance", Color) = (.42,.40,.36,1)
        _AmbientIntensity("City ambient irradiance", Range(0,2)) = .65
        _ReflectionStrength("Broad sky reflection", Range(0,1)) = .4
        // Tower glass (owner 16.11 17:37 "szkło to szkło"): coated curtain-wall glass reflects the region's REAL sky - the
        // same Poly Haven 360 HDR panorama as the skybox (BraxChampionsSky), turned and exposed the same way - instead of the
        // broad two-colour gradient; _GlassF0 is its reflectance, _Color the dark room seen through it.
        [Toggle(_SKY_GLASS)] _SkyGlass("Real sky panorama in the glass", Float) = 0
        _SkyPanorama("Sky panorama (latitude-longitude, HDR)", 2D) = "black" {}
        _SkyRotation("Sky panorama rotation (degrees, as the skybox)", Float) = 0
        _SkyExposure("Sky panorama exposure (as the skybox)", Float) = 1
        // a Vector, not a Color: a linear project would convert a Color as sRGB and the reflectance would fall to a fifth
        _GlassF0("Glass reflectance at normal incidence (linear)", Vector) = (.20,.22,.25,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        Offset [_OffsetFactor], [_OffsetUnits]
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha
            ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
            #pragma shader_feature_local _SKY_GLASS
            #pragma shader_feature_local_fragment _ BRAX_SALON_LAKIER
            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"
            #define MM_FORWARD
            #include "Assets/Windows/URP/MiastoPBR.hlsl"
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
            #pragma shader_feature_local _SKY_GLASS
            #pragma shader_feature_local_fragment _ BRAX_SALON_LAKIER
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define MM_CIEN
            #include "Assets/Windows/URP/MiastoPBR.hlsl"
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
            #pragma shader_feature_local _SKY_GLASS
            #pragma shader_feature_local_fragment _ BRAX_SALON_LAKIER
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #define MM_GLEBIA
            #include "Assets/Windows/URP/MiastoPBR.hlsl"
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
            #pragma shader_feature_local _SKY_GLASS
            #pragma shader_feature_local_fragment _ BRAX_SALON_LAKIER
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #define MM_WEKTORY
            #include "Assets/Windows/URP/MiastoPBR.hlsl"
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
            #pragma shader_feature_local _SKY_GLASS
            #pragma shader_feature_local_fragment _ BRAX_SALON_LAKIER
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #define MM_NORMALNE
            #include "Assets/Windows/URP/MiastoPBR.hlsl"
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
            #pragma shader_feature_local _SKY_GLASS
            #pragma shader_feature_local_fragment _ BRAX_SALON_LAKIER
            #pragma shader_feature EDITOR_VISUALIZATION
            #define MM_META
            #include "Assets/Windows/URP/MiastoPBR.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
