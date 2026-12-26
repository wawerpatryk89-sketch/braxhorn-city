// Miejsce postoju w myjni: białe, gdy nikogo nie ma; bursztynowe i pulsuje, gdy auto stoi źle; zielone, gdy dobrze.
Shader "Braxhorn/Myjnia/Znak"
{
    Properties { _Dobrze ("Dobrze", Range(0,1)) = 0 _Mryga ("Szuka miejsca", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Name "Znak" Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Offset -2, -2
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Dobrze, _Mryga;
            CBUFFER_END
            struct we { float4 v : POSITION; float2 u : TEXCOORD0; }; struct wy { float4 p : SV_POSITION; float2 u : TEXCOORD0; };
            wy vert(we i) { wy o; o.p = TransformObjectToHClip(i.v.xyz); o.u = i.u; return o; }
            half4 frag(wy i) : SV_Target
            {
                float puls = .62 + .38 * sin(_Time.y * 6.5); float3 c = float3(.62, .64, .66) * .9; c = lerp(c, float3(1.9, .95, .10) * puls, _Mryga); c = lerp(c, float3(.12, 1.9, .42), _Dobrze); return half4(c, lerp(.78, .95, max(_Mryga, _Dobrze)));
            }
            ENDHLSL
        }
    }
}
