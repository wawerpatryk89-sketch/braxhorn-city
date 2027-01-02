// Poświata świateł przeszkodowych. Trzyma minimalny rozmiar kątowy, więc lampy widać z kilku kilometrów.
Shader "Elektrocieplownia/Glow"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Poświata", 2D) = "white" {}
        _MinAngle ("Minimalny rozmiar kątowy", Range(0, 0.08)) = 0.022
        _Pull ("Przesunięcie do kamery [m]", Float) = 1.2
    }
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex; float _MinAngle, _Pull; float4 _ECFogParams;
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 c = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                float3 e = _WorldSpaceCameraPos - c; float d = max(length(e), 0.01);
                float s = max(v.uv.z, d * _MinAngle * v.uv.w);
                c += e / d * min(_Pull, d * 0.5);
                float2 k = (v.uv.xy - 0.5) * s;
                float3 w = c + UNITY_MATRIX_V[0].xyz * k.x + UNITY_MATRIX_V[1].xyz * k.y;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                float f = _ECFogParams.x > 2.5 ? exp(-pow(d * _ECFogParams.y, 2)) : _ECFogParams.x > 1.5 ? exp(-d * _ECFogParams.y) : 1;
                o.uv = v.uv.xy; o.color = v.color * max(f, 0.25) ;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float g = tex2D(_MainTex, i.uv).r;
                float3 c = i.color.rgb * g + dot(i.color.rgb, 0.33) * pow(g, 6);          // jasny środek, czerwona otoczka
                return float4(c, 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
