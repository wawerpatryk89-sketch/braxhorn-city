// WODOSPAD Z PRAWDZIWYCH TORÓW (28.12.2026): kolega policzył lot 1–1,7 mln cząsteczek; karta odtwarza 4096 kłębów, kropel i obłoków mgły na wodospad. Pętla 8 s, 160 chwil.
Shader "Braxhorn/WyspaTory"
{
    Properties { [NoScaleOffset] _Tory ("Położenia", 2D) = "black" {} [NoScaleOffset] _Wyglad ("Wygląd", 2D) = "black" {} [NoScaleOffset] _Kleby ("Kłęby 4×4", 2D) = "white" {} [NoScaleOffset] _Krople ("Krople 4×4", 2D) = "white" {} [NoScaleOffset] _Mgla ("Mgła 4×4", 2D) = "white" {} _Skala ("j. na metr", Float) = 1.2944 _Alfa ("Krycie", Range(0,2)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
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
            Texture2D<float4> _Tory, _Wyglad; TEXTURE2D(_Kleby); SAMPLER(sampler_Kleby); TEXTURE2D(_Krople); SAMPLER(sampler_Krople); TEXTURE2D(_Mgla); SAMPLER(sampler_Mgla);
            CBUFFER_START(UnityPerMaterial) float _Skala, _Alfa; CBUFFER_END
            struct We { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct Wy { float4 cs : SV_POSITION; float4 uv : TEXCOORD0; float4 ws : TEXCOORD1; float nr : TEXCOORD2; };      // uv: miejsce na arkuszu, rodzaj (0 kłąb, 1 kropla, 2 mgła), miękkość; ws.w: krycie
            Wy W(We v)
            {
                Wy o = (Wy)0; int k = (int)(v.uv.y + .5); float f = frac(_Time.y / 8.) * 160.; int a = (int)floor(f) % 160, b = (a + 1) % 160;
                float4 A = _Tory.Load(int3(k, 159 - a, 0)), B = _Tory.Load(int3(k, 159 - b, 0)), g = _Wyglad.Load(int3(k, 159 - a, 0)); float t = frac(f); float3 dr = B.xyz - A.xyz; bool skok = dot(dr, dr) > 36.;      // sztuka zaczyna lot od nowa: nie przeciągać jej przez pół wodospadu
                if (skok) { B.xyz = A.xyz; B.a = 0.; dr = float3(0, -1, 0); } float4 q = lerp(A, B, t); float ro = g.r * 8. * _Skala, wy = 1. + g.g * 2.; float rodz = g.a < .25 ? 0. : g.a < .75 ? 1. : 2.;
                float3 ws = GetObjectToWorldMatrix()._m03_m13_m23 + q.xyz * _Skala, V = normalize(_WorldSpaceCameraPos - ws), gora;
                if (rodz > 1.5 || dot(dr, dr) < 1e-6) { gora = float3(0, 1, 0); wy = 1.; } else gora = normalize(dr);
                float3 bok = cross(gora, V); bok = dot(bok, bok) < 1e-4 ? UNITY_MATRIX_V[0].xyz : normalize(bok); gora = rodz > 1.5 ? normalize(cross(V, bok)) : normalize(cross(V, bok)) ; ws += (bok * v.p.x + gora * v.p.y * wy) * ro;
                o.ws = float4(ws, q.a * _Alfa); o.cs = TransformWorldToHClip(ws); int nr = min((int)floor(g.b * 16.), 15); float2 r = v.p.xy + .5; o.uv = float4((float2(nr % 4, 3 - nr / 4) + r) * .25, rodz, max(ro * .22, .25)); o.nr = r.y; if (q.a < .004) o.cs = float4(0, 0, -2, 1); return o;
            }
            float4 P(Wy i) : SV_Target
            {
                float4 t = i.uv.z < .5 ? SAMPLE_TEXTURE2D(_Kleby, sampler_Kleby, i.uv.xy) : i.uv.z < 1.5 ? SAMPLE_TEXTURE2D(_Krople, sampler_Krople, i.uv.xy) : SAMPLE_TEXTURE2D(_Mgla, sampler_Mgla, i.uv.xy);
                float zd = LinearEyeDepth(SampleSceneDepth(i.cs.xy / _ScaledScreenParams.xy), _ZBufferParams), a = saturate(t.a * i.ws.w) * saturate((zd - i.cs.w) / i.uv.w) * smoothstep(.6, 2.5, i.cs.w); if (a < .003) discard;
                Light s = GetMainLight(TransformWorldToShadowCoord(i.ws.xyz)); float3 V = GetWorldSpaceNormalizeViewDir(i.ws.xyz); float pr = pow(saturate(dot(V, -s.direction)), 6.);
                float3 c = lerp(.72, 1., dot(t.rgb, .333)) * (s.color * lerp(.30, 1., s.shadowAttenuation) * (.27 + pr * .7) + SampleSH(float3(0, 1, 0)) * .85); return float4(BlendDistanceFog(c, i.cs) * GetPreExposureMultiplier(), a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
