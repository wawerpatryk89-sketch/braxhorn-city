// Para: billboardy rozkładane w shaderze, oświetlane słońcem, niebem, łuną placu i czerwonymi lampami.
// Jeden przebieg bez LightMode, więc ten sam shader działa w Built-in i w URP.
Shader "Elektrocieplownia/Steam"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Atlas (RG normalna, B cień, A gęstość)", 2D) = "white" {}
        _Albedo ("Kolor pary", Color) = (0.94, 0.95, 0.97, 1)
        _Density ("Gęstość", Range(0, 2)) = 1
        _Wrap ("Miękkość światła", Range(0, 1)) = 0.55
        _Back ("Prześwietlenie pod słońce", Range(0, 3)) = 1.1
        _BeaconColor ("Czerwony blask lamp", Color) = (1, 0.05, 0.03, 1)
        _BeaconStrength ("Siła czerwonego blasku", Range(0, 0.5)) = 0.05
        _YardColor ("Łuna placu", Color) = (1, 0.84, 0.66, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Albedo, _BeaconColor, _YardColor;
            float _Density, _Wrap, _Back, _BeaconStrength;
            float4 _ECSunDir, _ECSunColor, _ECSkyUp, _ECSkySide, _ECFogColor, _ECFogParams;

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float2 rot : TEXCOORD1; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 rot : TEXCOORD1; float4 color : COLOR; float4 world : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 c = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                float3 w = c + UNITY_MATRIX_V[0].xyz * v.uv.z + UNITY_MATRIX_V[1].xyz * v.uv.w;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                o.uv = v.uv.xy; o.rot = v.rot; o.color = v.color;
                o.world = float4(w, -mul(UNITY_MATRIX_V, float4(w, 1)).z);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 s = tex2D(_MainTex, i.uv);
                float2 m = s.rg * 2 - 1;
                float3 n = float3(m.x * i.rot.x - m.y * i.rot.y, m.x * i.rot.y + m.y * i.rot.x, 0);
                n.z = sqrt(saturate(1 - dot(n.xy, n.xy)));

                float3 L = mul((float3x3)UNITY_MATRIX_V, _ECSunDir.xyz);
                float wrapped = saturate((dot(n, L) + _Wrap) / (1 + _Wrap));
                float back = pow(saturate(-L.z), 5) * (1 - s.a * 0.75) * _Back;
                float upness = mul(n, (float3x3)UNITY_MATRIX_V).y;                         // normalna wróci do świata

                float3 light = _ECSunColor.rgb * (wrapped * wrapped * i.color.r * s.b + back);
                light += lerp(_ECSkySide.rgb, _ECSkyUp.rgb, upness * 0.5 + 0.5) * (0.55 + 0.45 * s.b) * lerp(0.75, 1, i.color.r);
                light += _BeaconColor.rgb * (i.color.g * 4 * _BeaconStrength) * (0.35 + 0.65 * s.b);
                light += _YardColor.rgb * i.color.b * saturate(0.6 - 0.4 * upness);

                float a = saturate(s.a * i.color.a * _Density) * saturate((i.world.w - 0.4) / 5);
                float3 c = _Albedo.rgb * light;

                float d = distance(i.world.xyz, _WorldSpaceCameraPos), f = 1;
                if (_ECFogParams.x > 2.5) f = exp(-pow(d * _ECFogParams.y, 2));
                else if (_ECFogParams.x > 1.5) f = exp(-d * _ECFogParams.y);
                else if (_ECFogParams.x > 0.5) f = saturate((_ECFogParams.w - d) / max(0.01, _ECFogParams.w - _ECFogParams.z));
                c = lerp(_ECFogColor.rgb, c, f);
                return float4(c * a, a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
