// Poświata lampy / reflektora: kwadrat zawsze zwrócony do kamery, z daleka nie mniejszy niż kilka pikseli, więc miasto nocą świeci aż po horyzont.
Shader "Hidden/Braxhorn/Poswiata"
{
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Assets/Windows/Niebo/BraxNoc.cginc"
            float _Moc;
            struct we { float4 v : POSITION; float3 n : NORMAL; float4 c : COLOR; float4 u : TEXCOORD0; };
            struct wy { float4 p : SV_POSITION; float2 u : TEXCOORD0; half3 c : TEXCOORD1; };
            wy vert(we i)
            {
                wy o; float3 w = i.v.xyz, dk = _WorldSpaceCameraPos - w; float d = length(dk); dk /= max(d, .01);
                float widac = dot(i.n, i.n) > .1 ? smoothstep(-.05, .55, dot(dk, i.n)) : 1;            // reflektory świecą w swoją stronę
                float px = 2 * d / (UNITY_MATRIX_P._m11 * _ScreenParams.y), r = max(i.u.z, i.u.w * abs(px)); w += dk * min(.35, d * .1);
                float4 vp = mul(UNITY_MATRIX_V, float4(w, 1)); vp.xy += i.u.xy * r; o.p = mul(UNITY_MATRIX_P, vp); o.u = i.u.xy;
                float mgla = exp(-d * lerp(.00045, .004, _BraxPogoda.y)); o.c = i.c.rgb * widac * mgla * _Moc * lerp(1, .55, saturate(d / 700)) * smoothstep(.2, 2.0, d); return o;
            }
            half4 frag(wy i) : SV_Target { float r = dot(i.u, i.u); if (r > 1) discard; float a = 1 - sqrt(r); return half4(i.c * (a * a * .16 + pow(a, 7) * 1.1), 0); }
            ENDCG
        }
    }
}
