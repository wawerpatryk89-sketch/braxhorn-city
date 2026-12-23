// Postacie nowego Miasta R1: barwa z tekstury, światło jak miasto.
Shader "R1/Postac"
{
    Properties { _MainTex("tekstura", 2D) = "white" {} _Color("barwa", Color) = (1,1,1,1) _Wyc("wycinanie", Float) = 0 _Pol("połysk", Float) = .2 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; half4 _Color, _R1Slonce, _R1Niebo, _R1Ziemia, _R1Lampa; half _Wyc, _Pol; float4 _R1Kier, _R1LampaPoz;
            struct wy { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half3 n : TEXCOORD1; float3 ws : TEXCOORD2; };
            wy vert(appdata_base v) { wy o; o.p = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; o.n = UnityObjectToWorldNormal(v.normal); o.ws = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            half4 frag(wy i, fixed front : VFACE) : SV_Target
            {
                half4 t = tex2D(_MainTex, i.uv) * _Color; clip(t.a - _Wyc);
                half3 n = normalize(i.n) * (front > 0 ? 1 : -1); half nl = saturate(dot(n, _R1Kier.xyz) * .85 + .15);
                half3 V = normalize(_WorldSpaceCameraPos - i.ws), H = normalize(V + _R1Kier.xyz);
                half3 sw = _R1Slonce.rgb * nl + lerp(_R1Ziemia.rgb, _R1Niebo.rgb, n.y * .5 + .5);
                float3 dl = _R1LampaPoz.xyz - i.ws; sw += _R1Lampa.rgb * saturate(1 - dot(dl, dl) * _R1LampaPoz.w) * .7;
                half r = pow(1 - saturate(dot(n, V)), 3) * .12;
                return half4(t.rgb * sw + pow(saturate(dot(n, H)), 24) * _Pol * nl * _R1Slonce.rgb + r * _R1Niebo.rgb, 1);
            }
            ENDCG
        }
    }
}
