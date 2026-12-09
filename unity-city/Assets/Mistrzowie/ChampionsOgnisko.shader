// MIASTO MISTRZÓW — the beach fire's flames (owner 9.12.2026: "Ognisko z kłodami" - "ogień wieczorem"; BraxChampionsOgnisko).
// Three crossed planes (u across 0..1, v up 0..1), on only at night. The flame is worked out here, no picture: rising
// turbulence (value noise, three octaves, climbing faster than the flame) bends and tears a body wide at the embers and
// narrowing to tongues; its colour from a deep red edge through orange to a yellow-white core; added light (Blend One One),
// no depth write, both faces. Each plane's own phase from where it stands, so the three never move together.
Shader "Braxhorn/Ognisko"
{
    Properties
    {
        _Moc("Jasność", Range(0,4)) = 1.6
        _Predkosc("Prędkość wznoszenia", Range(0,4)) = 1.9
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Moc, _Predkosc;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float faza:TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv;
                float3 n = UnityObjectToWorldNormal(v.normal);
                o.faza = frac(sin(dot(n.xz, float2(12.9898, 78.233))) * 43758.5453) * 17.0;
                return o;
            }
            float H(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float N(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + float2(1, 1)), f.x), f.y);
            }
            float F(float2 p) { return .5 * N(p) + .25 * N(p * 2.03) + .125 * N(p * 4.01); }
            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _Predkosc;
                float2 uv = i.uv;
                float n = F(float2(uv.x * 3.0 + i.faza, uv.y * 2.2 - t));
                float x = (uv.x - .5) * 2.0 + (n - .45) * .55 * uv.y;
                float szer = lerp(.85, .05, pow(uv.y, .8));
                float ksztalt = saturate(1.0 - abs(x) / max(szer, .001));
                float plom = saturate(ksztalt * 1.6 - uv.y * .9 + (n - .45) * 1.1);
                plom *= smoothstep(0.0, .06, uv.y);
                float3 kol = lerp(float3(.55, .06, .0), float3(1.0, .42, .05), smoothstep(.05, .45, plom));
                kol = lerp(kol, float3(1.0, .86, .45), smoothstep(.55, .95, plom));
                return fixed4(kol * plom * _Moc, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
