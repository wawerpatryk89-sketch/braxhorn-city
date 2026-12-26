// Snop reflektora w lekkim dymie: jaśniejszy tam, gdzie patrzy się przez więcej powietrza, gaśnie z odległością i miękko wchodzi w ściany.
Shader "Braxhorn/Snop"
{
    Properties { [HDR] _Kolor("Kolor", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" } Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _Kolor;
            struct We { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct Wy { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float3 n : TEXCOORD2; };
            float Los(float3 q) { q = frac(q * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float Szum(float3 q) { float3 i = floor(q), f = frac(q); f = f * f * (3. - 2. * f); return lerp(lerp(lerp(Los(i), Los(i + float3(1,0,0)), f.x), lerp(Los(i + float3(0,1,0)), Los(i + float3(1,1,0)), f.x), f.y), lerp(lerp(Los(i + float3(0,0,1)), Los(i + float3(1,0,1)), f.x), lerp(Los(i + float3(0,1,1)), Los(i + float3(1,1,1)), f.x), f.y), f.z); }
            Wy vert(We v) { Wy o; o.w = TransformObjectToWorld(v.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv; return o; }
            half4 frag(Wy i) : SV_Target
            {
                float3 v = GetWorldSpaceNormalizeViewDir(i.w); float brzeg = abs(dot(normalize(i.n), v)); brzeg = brzeg * brzeg * brzeg;
                float dal = i.uv.y, gasnie = pow(saturate(1. - dal), 1.7) * saturate(dal * 30.), ja = i.p.w;
                float2 e = i.p.xy / _ScaledScreenParams.xy; float glebia = LinearEyeDepth(SampleSceneDepth(e), _ZBufferParams);
                float miekko = saturate((glebia - ja) / 1.2) * saturate((ja - .4) / 2.5);
                float dym = .55 + .75 * Szum(i.w * .9 + float3(_Time.y * .16, -_Time.y * .07, _Time.y * .11));
                return half4(_Kolor.rgb * (brzeg * gasnie * miekko * dym * .34), 0);
            }
            ENDHLSL
        }
    }
}
