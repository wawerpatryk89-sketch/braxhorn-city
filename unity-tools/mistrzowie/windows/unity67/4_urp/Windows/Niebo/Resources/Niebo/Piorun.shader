// Piorun: rozgałęziona wstęga światła (BraxPiorunMM), jasny rdzeń i fioletowa poświata. Budynki go zasłaniają.
Shader "Hidden/Braxhorn/Piorun"
{
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float _Sila;
            struct we { float4 v : POSITION; float3 n : NORMAL; float4 u : TEXCOORD0; };      // n: kierunek odcinka, u: strona, moc gałęzi, 0 rdzeń / 1 poświata, wysokość 0..1
            struct wy { float4 p : SV_POSITION; float3 u : TEXCOORD0; };
            wy vert(we i)
            {
                wy o; float3 w = i.v.xyz, dk = _WorldSpaceCameraPos - w; float d = length(dk), px = 2 * d / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y), s = i.u.z > .5 ? d * .046 * sqrt(i.u.y) : max(px * .9, d * .0019 * (.25 + .75 * i.u.y));
                w += normalize(cross(i.n, dk)) * i.u.x * s; o.p = mul(UNITY_MATRIX_VP, float4(w, 1)); o.u = float3(i.u.x, i.u.y, i.u.z); return o;
            }
            half4 frag(wy i) : SV_Target { float a = 1 - i.u.x * i.u.x; return i.u.z > .5 ? half4(float3(.36, .30, 1) * a * a * a * .30 * i.u.y * _Sila, 0) : half4(float3(.86, .84, 1) * a * 14 * (.25 + .75 * i.u.y) * _Sila, 0); }
            ENDCG
        }
    }
}
