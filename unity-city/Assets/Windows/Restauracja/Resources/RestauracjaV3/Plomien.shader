// Ogień w misach na tarasie. Kolor wierzchołka = wysokość w płomieniu (0 dół, 1 czubek).
Shader "Braxhorn/Restauracja/Plomien"
{
    Properties { _Moc ("Moc", Float) = 1.6 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off Cull Off Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            half _Moc;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; half h : TEXCOORD2; };
            float los(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float szum(float3 x) { float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(los(i), los(i + float3(1,0,0)), f.x), lerp(los(i + float3(0,1,0)), los(i + float3(1,1,0)), f.x), f.y), lerp(lerp(los(i + float3(0,0,1)), los(i + float3(1,0,1)), f.x), lerp(los(i + float3(0,1,1)), los(i + float3(1,1,1)), f.x), f.y), f.z); }
            v2f vert(appdata_full v)
            {
                v2f o; o.h = v.color.r; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz; float t = _Time.y;
                float3 q = float3(w.x * 3, w.y * 2.2 - t * 3.4, w.z * 3); float a = o.h * o.h * .22;
                w.x += (szum(q) - .5) * a * 2; w.z += (szum(q + 7.7) - .5) * a * 2; w.y += (szum(q + 3.1) - .45) * o.h * .22;
                o.w = w; o.n = UnityObjectToWorldNormal(v.normal); o.pos = mul(UNITY_MATRIX_VP, float4(w, 1)); return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                half3 v = normalize(_WorldSpaceCameraPos.xyz - i.w); half srodek = abs(dot(normalize(i.n), v)); float t = _Time.y;
                half s = szum(float3(i.w.x * 7, i.w.y * 4 - t * 5, i.w.z * 7)) * .65 + szum(float3(i.w.x * 15, i.w.y * 8 - t * 8, i.w.z * 15)) * .35;
                half a = smoothstep(.05, .75, srodek) * saturate(1.25 - i.h * 1.1 - s * .75 * i.h) * (.55 + s * .7);
                half3 c = lerp(half3(1, .62, .16), half3(1, .26, .03), saturate(i.h * 1.3)); c = lerp(half3(.12, .2, .9), c, smoothstep(0, .12, i.h));
                return half4(c * a * a * _Moc, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
