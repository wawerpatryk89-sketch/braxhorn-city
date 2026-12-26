// Przeniesione na URP. Pola materiału bez zmian.
Shader "Braxhorn/Zycie/Brud"
{
    Properties { _Brud ("Brud", Range(0,1)) = 0 _Dol ("Wysokość ziemi", Float) = 0 _Wys ("Wysokość auta", Float) = 1.5 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "RenderType"="Opaque" "Queue"="Geometry+20" "IgnoreProjector"="True" "ForceNoShadowCasting"="True" }
        Cull Back
        Offset -1, -1
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"
            #define MM_FORWARD
            #include "Assets/Windows/URP/Powierzchnie/P_BrudMM_Brud.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
