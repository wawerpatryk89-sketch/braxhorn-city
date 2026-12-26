// Szkło na URP. Pola materiału bez zmian.
Shader "Braxhorn/WawerSzyby"
{
    Properties
    {
        _Color ("Odcień i krycie szkła", Color) = (0.62,0.74,0.78,0.28)
        [HideInInspector] _Srodek ("Środek budynku", Vector) = (0,0,0,0)
        [HideInInspector] _Gotowa ("Odbicie lokalne", Float) = 0
        [NoScaleOffset] _Okolica ("Otoczenie szyb", Cube) = "" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Back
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
            #include "Assets/Windows/URP/Powierzchnie/SzkloSzyby.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
