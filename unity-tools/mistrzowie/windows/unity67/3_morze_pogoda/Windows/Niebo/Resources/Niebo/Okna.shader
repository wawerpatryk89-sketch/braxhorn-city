// Światło pokoi za szkłem fasady: kratka okien w świecie (3,3 × 3,6 m), część ciemna, różne barwy i jasności, przy suficie jaśniej, firanki.
Shader "Hidden/Braxhorn/Okna"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One ZWrite Off Cull Back Offset -1,-1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Assets/Windows/Niebo/BraxNoc.cginc"
            float _Moc;
            struct wy { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            wy vert(appdata_base v) { wy o; UNITY_SETUP_INSTANCE_ID(v); o.p = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); return o; }
            half4 frag(wy i) : SV_Target
            {
                float3 n = normalize(i.n); if (abs(n.y) > .6) discard; float2 bok = normalize(float2(-n.z, n.x) + 1e-4); 
                float2 q = float2(dot(i.w.xz, bok) / 2.45, i.w.y / 4.35), c = floor(q), f = frac(q); float2 dom = floor(i.w.xz / 60); float h = BraxHasz(c + dom * 7.1), h2 = BraxHasz(c * 1.7 + 31.7 + dom), h3 = BraxHasz(c.yy * 3.1 + dom);
                float pali = step(h, lerp(.22, .50, h3)); float3 b = h2 < .62 ? float3(1, .70, .40) : h2 < .88 ? float3(1, .86, .66) : float3(.62, .78, 1);
                float mig = h2 > .94 ? .7 + .3 * BraxSzum(float2(_Time.y * 3, h * 50)) : 1;                                                   // telewizor
                float2 fw = fwidth(q); float rama = smoothstep(0, .02 + fw.x, f.x) * smoothstep(0, .02 + fw.x, 1 - f.x) * smoothstep(0, .05 + fw.y, f.y) * smoothstep(0, .24 + fw.y, 1 - f.y);
                float firana = h3 + h > 1.1 ? smoothstep(.50, .42, abs(f.x - .5)) * .5 + .5 : 1; float pokoj = firana * lerp(.40, 1.15, f.y) * (.75 + .25 * BraxSzum(float2(f.x * 6 + h * 90, c.y))) * (.55 + .9 * frac(h * 37.7)); float dal = saturate(max(fw.x, fw.y) * 1.2);
                float jas = lerp(pali * pokoj * rama * mig, .36, dal); float3 v = normalize(_WorldSpaceCameraPos - i.w); jas *= lerp(.35, 1, saturate(dot(n, v) * 2));
                return half4(b * jas * _Moc * .62 * exp(-length(_WorldSpaceCameraPos - i.w) * lerp(.0004, .003, _BraxPogoda.y)), 0);
            }
            ENDCG
        }
    }
}
