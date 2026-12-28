// KURZ SPOD KÓŁ I BUTÓW (właściciel 28.12.2026, 19:20: „jak z gry sprzed 30 lat”): kłęby z postrzępionym brzegiem, oświetlone słońcem i niebem jak bryła, w cieniu ciemne, miękko wchodzą w ziemię i auto.
Shader "Braxhorn/KurzMM"
{
    Properties { _Moc ("Krycie", Range(0,2)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" "IgnoreProjector"="True" }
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
            CBUFFER_START(UnityPerMaterial) float _Moc; CBUFFER_END
            // p = środek kłębu, n = (rozmiar, obrót, los), k = barwa ziemi i krycie, uv = róg -1..1, wiek w z
            struct We { float4 p : POSITION; float3 n : NORMAL; float4 k : COLOR; float3 uv : TEXCOORD0; };
            struct Wy { float4 cs : SV_POSITION; float4 k : TEXCOORD0; float4 uv : TEXCOORD1; float3 ws : TEXCOORD2; nointerpolation float3 pr : TEXCOORD3; nointerpolation float3 go : TEXCOORD4; nointerpolation float2 los : TEXCOORD5; float cien : TEXCOORD6; };
            Wy W(We v)
            {
                Wy o = (Wy)0; float3 c = v.p.xyz, dk = _WorldSpaceCameraPos - c; float d = max(length(dk), .01); dk /= d; float3 pr = normalize(cross(float3(0, 1, 0), dk) + 1e-5), go = cross(dk, pr); float s = v.n.x; float3 ws = c + pr * v.uv.x * s + go * v.uv.y * s * .82;
                o.ws = ws; o.cs = TransformWorldToHClip(ws); o.k = v.k; float a = v.n.y, sa, ca; sincos(a, sa, ca); o.uv = float4(v.uv.xy, v.uv.x * ca - v.uv.y * sa, v.uv.x * sa + v.uv.y * ca); o.pr = pr; o.go = go; o.los = float2(v.n.z, v.uv.z);
                Light sl = GetMainLight(TransformWorldToShadowCoord(c + float3(0, .25 * s, 0))); Light s2 = GetMainLight(TransformWorldToShadowCoord(c + pr * s * .5 + float3(0, .1, 0))); Light s3 = GetMainLight(TransformWorldToShadowCoord(c - pr * s * .5 + float3(0, .1, 0))); o.cien = (sl.shadowAttenuation + s2.shadowAttenuation + s3.shadowAttenuation) / 3.; return o;
            }
            float Klab(float2 q) { float a = 0., w = .52; for (int i = 0; i < 4; i++) { a += w * BraxSzum(q); q = q * 2.13 + float2(17.3, 5.1); w *= .5; } return a; }
            float4 P(Wy i) : SV_Target
            {
                float r2 = dot(i.uv.xy, i.uv.xy); if (r2 > 1.) discard; float wiek = i.los.y, los = i.los.x * 61.; float2 q = i.uv.zw * 1.55 + los + float2(0., -wiek * .55); float wir = Klab(q * .8 + 3.7); float n = Klab(q + (wir - .5) * 1.5);
                // brzeg zjada szum: im starszy kłąb, tym bardziej poszarpany i rzadszy
                float ksz = 1. - r2, g = saturate((ksz * 1.25 + (n - .52) * lerp(1.7, 1.15, smoothstep(0., .45, wiek)) - lerp(.12, .30, wiek)) * lerp(1.5, 1.05, wiek)); g *= g * (3. - 2. * g); float zd = LinearEyeDepth(SampleSceneDepth(i.cs.xy / _ScaledScreenParams.xy), _ZBufferParams); float a = g * i.k.a * _Moc * saturate((zd - i.cs.w) * 1.7) * smoothstep(.5, 1.9, i.cs.w); if (a < .004) discard;
                // bryła: normalna kuli pomarszczona szumem, słońce od swojej strony, a pod słońce prześwituje
                float e = .16; float2 gr = 0.; [branch] if (wiek < .55) gr = float2(Klab(q + float2(e, 0.) + (wir - .5) * 1.5) - n, Klab(q + float2(0., e) + (wir - .5) * 1.5) - n) / e * smoothstep(.55, .25, wiek); float3 V = GetWorldSpaceNormalizeViewDir(i.ws); float3 N = normalize(i.pr * (i.uv.x - gr.x * .75) + i.go * (i.uv.y - gr.y * .75) + V * sqrt(max(0., 1. - r2)) * .9);
                Light s = GetMainLight(); float nl = saturate(dot(N, s.direction) * .62 + .38), prz = pow(saturate(dot(V, -s.direction)), 5.) * (1. - g * .6); float gest = lerp(1., .72, g * saturate(1. - n) * (1. - .6 * wiek)); float jas = max(max(s.color.r, s.color.g), max(s.color.b, 1.)); float3 slo = s.color / jas * min(jas, 2.2);
                float3 c = i.k.rgb * (slo * i.cien * (nl * .78 + prz * .55) / 1.35 + SampleSH(float3(0, 1, 0)) * lerp(.62, 1., saturate(N.y * .5 + .5))) * gest; return float4(BlendDistanceFog(c, i.cs) * GetPreExposureMultiplier(), saturate(a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
