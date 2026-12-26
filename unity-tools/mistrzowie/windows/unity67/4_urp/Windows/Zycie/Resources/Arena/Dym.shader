// Dym ze scenicznej wytwornicy i słupy CO2: miękkie kłęby bez ostrych przecięć z podłogą i ludźmi.
Shader "Braxhorn/Dym"
{
    Properties { _MainTex("Kłąb", 2D) = "white" {} [HDR] _Swiatlo("Światło", Color) = (1,1,1,1) _Tlo("Światło hali", Float) = .3 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float4 _Swiatlo; float _Tlo;
            struct We { float4 p : POSITION; float4 k : COLOR; float2 uv : TEXCOORD0; };
            struct Wy { float4 p : SV_POSITION; float4 k : COLOR; float2 uv : TEXCOORD0; };
            Wy vert(We v) { Wy o; o.p = TransformWorldToHClip(TransformObjectToWorld(v.p.xyz)); o.k = v.k; o.uv = v.uv; return o; }
            half4 frag(Wy i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); float ja = i.p.w; float2 e = i.p.xy / _ScaledScreenParams.xy;
                float glebia = LinearEyeDepth(SampleSceneDepth(e), _ZBufferParams), a = t.a * i.k.a * saturate((glebia - ja) / .9) * saturate((ja - .5) / 1.6);
                return half4(t.rgb * i.k.rgb * (_Swiatlo.rgb + _Tlo), a);
            }
            ENDHLSL
        }
    }
}
