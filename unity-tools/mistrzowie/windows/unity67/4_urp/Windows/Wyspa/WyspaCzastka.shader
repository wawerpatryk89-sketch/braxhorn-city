// Krople, pluski i mgiełka przy wodospadach: światło słońca i nieba, miękkie wejście w skałę i wodę.
Shader "Braxhorn/WyspaCzastka"
{
    Properties { [NoScaleOffset] _MainTex ("Obraz 4×4", 2D) = "white" {} _Alfa ("Krycie", Range(0,1)) = .6 _Miekko ("Miękkie wejście (j.)", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex W
            #pragma fragment P
            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"
            #define MM_FORWARD
            #include "Assets/Windows/URP/MMPodstawa.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); CBUFFER_START(UnityPerMaterial) float _Alfa, _Miekko; CBUFFER_END
            struct We { float4 p : POSITION; float4 k : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Wy { float4 cs : SV_POSITION; float4 k : TEXCOORD0; float2 uv : TEXCOORD1; float3 ws : TEXCOORD2; };
            Wy W(We v) { Wy o = (Wy)0; UNITY_SETUP_INSTANCE_ID(v); o.ws = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.k = v.k; o.uv = v.uv; return o; }
            float4 P(Wy i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); float zd = LinearEyeDepth(SampleSceneDepth(i.cs.xy / _ScaledScreenParams.xy), _ZBufferParams), a = t.a * i.k.a * _Alfa * saturate((zd - i.cs.w) / _Miekko) * smoothstep(.6, 2.5, i.cs.w); if (a < .003) discard;
                Light s = GetMainLight(TransformWorldToShadowCoord(i.ws)); float3 V = GetWorldSpaceNormalizeViewDir(i.ws); float pr = pow(saturate(dot(V, -s.direction)), 6.); float3 c = lerp(.8, 1., dot(t.rgb, .333)) * (s.color * lerp(.35, 1., s.shadowAttenuation) * (.30 + pr * .8) + SampleSH(float3(0, 1, 0)) * .9);
                return float4(BlendDistanceFog(c, i.cs) * GetPreExposureMultiplier(), a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
