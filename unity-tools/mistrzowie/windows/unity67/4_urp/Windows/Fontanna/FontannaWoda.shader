// Woda w misie: ciemna, z odbiciem nieba, kręgami i pianą tam, gdzie spadają strugi, i ze światłem lamp spod wody. _Kregi: dwa promienie (m), na których spada woda, i promień środka; _Zasieg: brzeg wody (m).
Shader "Braxhorn/FontannaWoda"
{
    Properties { [NoScaleOffset] _Fale ("Fale (normalna)", 2D) = "bump" {} _Pokaz ("Pokaz", Float) = 0 [HideInInspector] _Stoi ("Chwila do zdjęcia (s), 0 = płynie", Float) = 0 _Kregi ("Kręgi piany (m), szerokość", Vector) = (.95, 2.3, 3.3, .35) _Zasieg ("Brzeg wody (m)", Float) = 5.98 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Blend Off ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex W
            #pragma fragment P
            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"
            #define MM_FORWARD
            #include "Assets/Windows/URP/MMPodstawa.hlsl"
            TEXTURE2D(_Fale); SAMPLER(sampler_Fale); CBUFFER_START(UnityPerMaterial) float4 _Kregi; float _Stoi, _Pokaz, _Zasieg; CBUFFER_END
            #include "Assets/Windows/Fontanna/FontannaPokaz.hlsl"
            struct We { float3 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct Wy { float4 cs : SV_POSITION; float3 lp : TEXCOORD0; float3 ws : TEXCOORD1; };
            Wy W(We v) { Wy o = (Wy)0; UNITY_SETUP_INSTANCE_ID(v); o.lp = v.p; o.ws = TransformObjectToWorld(v.p); o.cs = TransformWorldToHClip(o.ws); return o; }
            float Pas(float r, float s) { return exp(-(r - s) * (r - s) / (_Kregi.w * _Kregi.w)); }
            float4 P(Wy i) : SV_Target
            {
                float2 q = i.lp.xz, os; float r = length(q), t = FCzas(); os = q / max(r, .05); float z0 = Zawor(0, t - 1.3), z1 = Zawor(1, t - 1.5), z2 = Zawor(2, t - 2.1), z3 = Zawor(3, t - 2.6), sila = saturate(.12 + .35 * z0 + .55 * z1 + .45 * z2 + .25 * z3);
                float2 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_Fale, sampler_Fale, q * .55 + float2(.05, .03) * t)).xy, n2 = UnpackNormal(SAMPLE_TEXTURE2D(_Fale, sampler_Fale, q * 1.3 - float2(.04, .09) * t)).xy;
                float kreg = cos(r * 15 - t * 9.5 + FSzum(q * 1.6) * 3) * exp(-max(r - _Kregi.y, 0) * .8) * sila; float3 N = normalize(float3((n1 + n2) * (.10 + .24 * sila) + os * kreg * .16, 1).xzy);
                float3 V = GetWorldSpaceNormalizeViewDir(i.ws), R = reflect(-V, N); R.y = abs(R.y); float F = .02 + .98 * pow(1 - saturate(dot(N, V)), 5); Light s = GetMainLight(TransformWorldToShadowCoord(i.ws)); float3 niebo = GlossyEnvironmentReflection(R, i.ws, .06, 1, GetNormalizedScreenSpaceUV(i.cs)), sh = SampleSH(float3(0, 1, 0));
                float3 c = float3(.012, .022, .024) * (s.color * s.shadowAttenuation * saturate(s.direction.y) + sh) + niebo * F + s.color * s.shadowAttenuation * (F * 60 * pow(saturate(dot(N, normalize(V + s.direction))), 700));
                float gdzie = saturate(Pas(r, _Kregi.x) * max(z1, z2) + smoothstep(_Kregi.x, 0, r) * max(z2, z3) + Pas(r, _Kregi.y) * z1 * .5 + Pas(r, _Kregi.z) * z0 * .45), pian = gdzie * smoothstep(.38, .70, FSzum(q * 7 + os * (-t * 1.3)) * .55 + FSzum(q * 19 - t * .9) * .45 + gdzie * .16); c = lerp(c, (s.color * lerp(.25, 1, s.shadowAttenuation) * .45 + sh * .85) * .9, saturate(pian) * .85);
                float3 lam = BarwaLamp(1, t) * max(z0, max(z1, .25)) * .5 + BarwaLamp(2, t) * z2 * .35 + BarwaLamp(3, t) * z3 * .25; c += lam * MocLamp() * ((.10 + .55 * exp(-r * .42)) * (.55 + .9 * saturate(.5 + (n1.x + n2.y) * 1.2 + kreg * .5)) + pian * .7);
                return float4(BlendDistanceFog(c, i.cs) * GetPreExposureMultiplier(), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
