// Plama krwi na ziemi pod zdobyczą (właściciel 27.12.2026, 00:29: „hieny zjadły zebrę, a ona leży jak niezaatakowana, nie ma krwi”).
// Kształt liczy sam shader (nieregularny brzeg, jęzory), bez obrazu. Świeża jest ciemnoczerwona i błyszczy w słońcu, zaschnięta brunatnieje i matowieje.
Shader "Braxhorn/WyspaKrew"
{
    Properties { _Kolor ("Krew świeża", Color) = (.20,.010,.010,1) _Suchy ("Krew zaschnięta", Color) = (.075,.022,.016,1) _Alfa ("Krycie", Range(0,1)) = .93 _Rozlana ("Jak daleko się rozlała", Range(.05,1)) = 1 _Mokro ("Świeżość", Range(0,1)) = 1 _Ziarno ("Ziarno kształtu", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-70" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex W
            #pragma fragment P
            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"
            #define MM_FORWARD
            #include "Assets/Windows/URP/MMPodstawa.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Kolor, _Suchy; float _Alfa, _Rozlana, _Mokro, _Ziarno; CBUFFER_END
            struct We { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Wy { float4 cs : SV_POSITION; float2 uv : TEXCOORD1; float3 ws : TEXCOORD2; };
            Wy W(We v) { Wy o = (Wy)0; UNITY_SETUP_INSTANCE_ID(v); o.ws = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = v.uv; return o; }
            float Los(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Szum(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3. - 2. * f); return lerp(lerp(Los(i), Los(i + float2(1., 0.)), f.x), lerp(Los(i + float2(0., 1.)), Los(i + float2(1., 1.)), f.x), f.y); }
            float4 P(Wy i) : SV_Target
            {
                float2 q = i.uv * 2. - 1.; float2 s = q * 2.6 + _Ziarno * 17.3; float n = Szum(s) * .6 + Szum(s * 2.3 + 4.1) * .3 + Szum(s * 5.7 + 9.2) * .1;
                float r = length(q) / max(_Rozlana, .05) + (n - .5) * .85; float a = smoothstep(.92, .62, r) * _Alfa; if (a < .01) discard;
                float gesto = smoothstep(.75, .2, r);      // w środku gęstsza i ciemniejsza
                Light sl = GetMainLight(TransformWorldToShadowCoord(i.ws)); float3 V = GetWorldSpaceNormalizeViewDir(i.ws); float3 Hh = normalize(V + sl.direction);
                float3 barwa = lerp(_Suchy.rgb, _Kolor.rgb, _Mokro) * lerp(1.25, .8, gesto);
                float3 c = barwa * (sl.color * lerp(.3, 1., sl.shadowAttenuation) * saturate(sl.direction.y * .9 + .15) + SampleSH(float3(0, 1, 0)));
                c += sl.color * sl.shadowAttenuation * pow(saturate(Hh.y), 120.) * .4 * _Mokro * gesto;      // błysk świeżej krwi w słońcu
                return float4(BlendDistanceFog(c, i.cs) * GetPreExposureMultiplier(), a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
