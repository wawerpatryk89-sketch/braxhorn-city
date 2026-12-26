// Szkło na URP. Pola materiału bez zmian.
Shader "Braxhorn/FitnessV5/Glass"
{
    Properties {
  _Body ("Transmission tint (A = absorption)", Color) = (0.46,0.64,0.71,0.113)
  _MainTex ("Glass microtexture", 2D) = "white" {}
  [Normal] _BumpMap ("Normal", 2D) = "bump" {}
  _Surface ("Roughness G", 2D) = "white" {}
  _UseRoughness ("Read map", Float) = 0
  _F0 ("Front reflection", Range(0.042,0.35)) = 0.089
  _Reflection ("Environment intensity", Range(0,2)) = 1
 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"
            #define MM_FORWARD
            #include "Assets/Windows/URP/Powierzchnie/SzkloTafle.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
