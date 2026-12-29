// Nocny blask fontanny na posadzce dookoła: rozjaśnia to, co już narysowane (kamień zostaje kamieniem), w kolorze lamp z tej chwili.
Shader "Braxhorn/FontannaBlask"
{
    Properties { _Pokaz ("Pokaz", Float) = 0 [HideInInspector] _Stoi ("Chwila do zdjęcia (s), 0 = płynie", Float) = 0 _Od ("Brzeg wody (m)", Float) = 5.98 _Do ("Zasięg (m)", Float) = 17 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-30" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Blend DstColor One ZWrite Off Cull Back Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex W
            #pragma fragment P
            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"
            #define MM_FORWARD
            #include "Assets/Windows/URP/MMPodstawa.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Stoi, _Pokaz, _Od, _Do; CBUFFER_END
            #include "Assets/Windows/Fontanna/FontannaPokaz.hlsl"
            struct We { float3 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct Wy { float4 cs : SV_POSITION; float3 lp : TEXCOORD0; };
            Wy W(We v) { Wy o = (Wy)0; UNITY_SETUP_INSTANCE_ID(v); o.lp = v.p; o.cs = TransformWorldToHClip(TransformObjectToWorld(v.p)); return o; }
            float4 P(Wy i) : SV_Target
            {
                float r = length(i.lp.xz), t = FCzas(), k = saturate((_Do - r) / (_Do - _Od)); float3 c = BarwaLamp(1, t) * max(Zawor(0, t - .6), Zawor(1, t - .8)) * .5 + BarwaLamp(2, t) * Zawor(2, t - 1) * .45 + BarwaLamp(3, t) * Zawor(3, t - 1.2) * .3; return float4(c * (k * k * 3.2 * saturate(_BraxLampyMoc)), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
