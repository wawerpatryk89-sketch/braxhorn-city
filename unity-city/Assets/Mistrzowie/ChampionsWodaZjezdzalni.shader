// MIASTO MISTRZÓW 8.12.2026 (owner 00:01: "w aquaparku w tych rurach nie będzie woda"): the running water of the
// aquapark's slides. Until now a slide's water was a still, flat strip of the pool's surface material laid on the tube's
// round floor - all but its middle 24 cm lay UNDER the tube's wall, and nothing in it moved: the tubes looked dry.
// This is a film of water that RUNS: white streaks of foam carried down the slide over a clear blue-white sheet,
// thinning out to nothing at its two edges. uv.x = across the stream (0..1, .5 = its middle),
// uv.y = metres down the slide (the streaks travel toward a greater uv.y at _Predkosc metres a second).
Shader "Braxhorn/ChampionsWodaZjezdzalni"
{
    Properties
    {
        _Kolor ("Water (rgb), its cover of the slide (a)", Color) = (0.56,0.86,0.98,0.30)
        _Piana ("Foam", Color) = (1,1,1,1)
        _Predkosc ("Speed down the slide (uv.y a second)", Float) = 3.5
        _Pasma ("Streaks across the stream", Float) = 9
        _Dlugosc ("A streak's length (uv.y)", Float) = 1.6
        _Sila ("Foam strength", Range(0,1)) = 0.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        LOD 100
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Kolor, _Piana;
            float _Predkosc, _Pasma, _Dlugosc;
            half _Sila;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 n : TEXCOORD2; };
            float Los(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Szum(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Los(i), b = Los(i + float2(1.0, 0.0)), c = Los(i + float2(0.0, 1.0)), d = Los(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                // the pattern is carried down the slide; the time is wrapped so the numbers stay small on a phone
                float czas = fmod(_Time.y, 600.0);
                float s = i.uv.y - czas * _Predkosc;
                float a = Szum(float2(i.uv.x * _Pasma, s / _Dlugosc));
                float b = Szum(float2(i.uv.x * _Pasma * 2.3 + 7.1, s / (_Dlugosc * 0.45) + 3.7));
                float pasma = smoothstep(0.52, 0.86, a * 0.62 + b * 0.38);
                float brzeg = smoothstep(0.0, 0.2, i.uv.x) * smoothstep(1.0, 0.8, i.uv.x);
                float3 v = normalize(_WorldSpaceCameraPos.xyz - i.world);
                float blask = pow(1.0 - saturate(abs(dot(v, normalize(i.n)))), 4.0);
                float piana = pasma * _Sila;
                fixed4 c;
                c.rgb = lerp(_Kolor.rgb, _Piana.rgb, saturate(piana + blask * 0.35));
                c.a = saturate(_Kolor.a + piana * 0.6 + blask * 0.3) * brzeg;
                return c;
            }
            ENDCG
        }
    }
    FallBack Off
}
