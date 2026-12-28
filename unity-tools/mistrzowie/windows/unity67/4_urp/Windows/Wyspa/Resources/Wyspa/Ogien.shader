// OGIEN I DYM OGNISKA, liczone na karcie, bez obrazow. Czworokaty stoja pionowo przodem do kamery; u.z = numer jezyka ognia, u.w = rodzaj (0 plomien, 1 dym, 2 iskry).
Shader "Hidden/Braxhorn/Ogien"
{
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "UnityCG.cginc"
            float4 _LightColor0; float4 _Ogien; // x moc 0-1, y skala, z wiatr x, w wiatr z
            sampler2D_float _CameraDepthTexture;
            struct we { float4 v : POSITION; float4 u : TEXCOORD0; };
            struct wy { float4 p : SV_POSITION; float4 u : TEXCOORD0; float4 e : TEXCOORD1; float w : TEXCOORD2; };
            float H(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float S(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + float2(1, 1)), f.x), f.y); }
            float F(float2 p) { float s = 0, a = .5; for (int i = 0; i < 4; i++) { s += a * S(p); p = p * 2.03 + 17.1; a *= .5; } return s; }
            wy vert(we i)
            {
                wy o; float3 sr = mul(unity_ObjectToWorld, float4(i.v.xyz, 1)).xyz, dk = _WorldSpaceCameraPos - sr; dk.y = 0; float3 bok = normalize(cross(float3(0, 1, 0), dk) + 1e-5); float sk = _Ogien.y, ro = i.u.w, n = i.u.z; float x = i.u.x, y = i.u.y; float3 w = sr;
                if (ro < .5) { float wys = lerp(.75, 1.25, H(float2(n, 3))) * lerp(.8, 1.15, S(float2(_Time.y * 1.7, n * 9))); w += bok * x * .42 * sk + float3(0, 1, 0) * y * wys * sk + float3(_Ogien.z, 0, _Ogien.w) * y * y * .22 * sk; }
                else if (ro < 1.5) { float t = frac(_Time.y * .075 + n), h = t * 7.5; float s = lerp(.35, 2.3, t); float2 wi = _Ogien.zw * h * .30 + float2(sin(n * 40 + t * 5), cos(n * 23 + t * 4)) * .25 * h * .3; w += (bok * x * s + float3(0, 1, 0) * (h + .9 + (y - .5) * s * 2)) * sk + float3(wi.x, 0, wi.y) * sk; o.w = t; }
                else { float t = frac(_Time.y * lerp(.45, .8, H(float2(n, 7))) + n * 7.3), c = floor(_Time.y * lerp(.45, .8, H(float2(n, 7))) + n * 7.3); float2 r = float2(H(float2(n * 31, c)), H(float2(c, n * 57))) - .5; w += float3(r.x * (.4 + 1.3 * t) + sin(t * 9 + n * 40) * .06, .25 + t * 2.4, r.y * (.4 + 1.3 * t) + cos(t * 8 + n * 31) * .06) * sk + (bok * x + float3(0, 1, 0) * (y - .5) * 2) * .008 * sk; o.w = t; }
                if (ro < .5) o.w = 0; o.u = float4(x, y, n, ro); o.p = mul(UNITY_MATRIX_VP, float4(w, 1)); o.e = ComputeScreenPos(o.p); o.e.z = -mul(UNITY_MATRIX_V, float4(w, 1)).z; return o;
            }
            float4 frag(wy i) : SV_Target
            {
                float dz = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.e))) - i.e.z; float n = i.u.z, ro = i.u.w, moc = _Ogien.x;
                if (ro < .5)
                {
                    // jezyk ognia: zwezony ku gorze, szarpany szumem ktory idzie w gore; w srodku prawie bialy, na koncach czerwony
                    float y = i.u.y, t = _Time.y * 1.9 + n * 13; float2 q = float2(i.u.x * 1.6 + n * 5, y * 1.7 - t); float zn = F(q) - .47, x = i.u.x + zn * (.25 + 1.3 * y); float szer = .74 * pow(saturate(1 - y), .62) * smoothstep(-.05, .16, y) + .02; float k = saturate(1 - abs(x) / szer), g = F(float2(i.u.x * 3.1 + n, y * 2.3 - t * 1.6)); float f = saturate(k * 1.5 - (1 - g) * (.35 + 1.15 * y)) * smoothstep(1, .72, y) * moc;
                    float3 kol = lerp(float3(1.6, .16, .015), float3(3.4, 1.05, .16), smoothstep(.03, .38, f)); kol = lerp(kol, float3(4.6, 3.0, 1.25), smoothstep(.42, .95, f)); float a = smoothstep(.0, .30, f) * saturate(dz * 6 + .15); return float4(kol * a, a * .32);
                }
                if (ro < 1.5)
                {
                    float2 q = float2(i.u.x, i.u.y * 2 - 1); float r = length(q), t = i.w; float d = F(q * 1.4 + n * 19 + float2(0, -_Time.y * .12)) * 1.25 + F(q * 3.3 - n * 7) * .5 - .42; float a = saturate(d) * smoothstep(1, .25, r) * smoothstep(0, .10, t) * (1 - t) * (1 - t) * .38 * moc * saturate(dz * 1.5); float3 niebo = ShadeSH9(float4(0, 1, 0, 1)); return float4((niebo * .42 + _LightColor0.rgb * .10 + float3(.30, .10, .02) * (1 - smoothstep(0, .18, t))) * a, a);
                }
                float2 q2 = float2(i.u.x, i.u.y * 2 - 1); float is = smoothstep(1, .2, length(q2)) * smoothstep(0, .05, i.w) * (1 - i.w) * moc * step(0, dz); return float4(float3(5, 1.7, .35) * is, 0);
            }
            ENDCG
        }
    }
}
