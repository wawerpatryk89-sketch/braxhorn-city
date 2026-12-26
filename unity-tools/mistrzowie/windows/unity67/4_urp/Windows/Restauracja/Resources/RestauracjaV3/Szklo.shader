// Szkło na URP. Pola materiału bez zmian.
Shader "Braxhorn/Restauracja/Szklo"
{
    Properties { _Color ("Barwa i krycie", Color) = (.92,.95,.97,.05) _Odbicie ("Odbicie", Float) = 1 _Lampy ("Moc wypalonych lamp", Float) = 17 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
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
            #include "Assets/Windows/URP/Powierzchnie/SzkloKieliszki.hlsl"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
