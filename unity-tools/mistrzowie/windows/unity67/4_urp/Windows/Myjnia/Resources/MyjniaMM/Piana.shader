Shader "Braxhorn/Myjnia/Piana"
{
    Properties { _Mapa ("Piana i woda", 2D) = "black" {} _Bryla ("Pudełko auta", Vector) = (0,1,0,1) _Skala ("Skala", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "RenderType"="Transparent" "Queue"="Transparent+10" "IgnoreProjector"="True" "ForceNoShadowCasting"="True" }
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
            #include "Assets/Windows/URP/Powierzchnie/P_MyjniaMM_Piana.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
