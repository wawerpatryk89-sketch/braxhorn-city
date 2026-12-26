// Woda na ludziach (właściciel 26.12, 03:48: „Brax musi być mokry, ludzie muszą być też mokrzy, spływać woda po nich”). Drugi rysunek tej samej postaci na dowolnym materiale:
// ściemnia ubranie i skórę, dodaje połysk nieba i lamp, drobne krople i strużki spływające w dół. Ile kto ma wody, liczy BraxMokrzyMM (_BraxMokrosc na postaci).
Shader "Hidden/Braxhorn/Mokry"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Woda" Tags { "LightMode"="UniversalForward" }
            Blend One SrcAlpha ZWrite Off ZTest Equal Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Windows/Niebo/BraxNoc.cginc"
            CBUFFER_START(UnityPerMaterial)
                float _BraxMokrosc;
            CBUFFER_END
            struct we { float4 v : POSITION; float3 n : NORMAL; };
            struct wy { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 l : TEXCOORD2; float3 ln : TEXCOORD3; };
            wy vert(we i)
            {
                wy o; o.w = TransformObjectToWorld(i.v.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); float4x4 m = GetObjectToWorldMatrix(); o.l = o.w - float3(m._m03, m._m13, m._m23);
                float2 bok = normalize(float2(m._m00, m._m20) + 1e-5); o.l.xz = float2(dot(o.l.xz, bok), dot(o.l.xz, float2(-bok.y, bok.x))); o.ln = float3(dot(o.n.xz, bok), o.n.y, dot(o.n.xz, float2(-bok.y, bok.x))); return o;      // układ postaci: strużki nie pływają, gdy się obraca
            }
            // wysokość warstwy wody: strużki co ok. 3 cm z kroplą na czele i drobne krople stojące
            float Woda(float2 p, float ziarno, float ile)
            {
                float k = p.x / .031 + ziarno + .55 * BraxSzum(float2(p.x * 9, p.y * 7 + ziarno)) + .22 * sin(p.y * 38 + ziarno), kol = floor(k), x = frac(k) - .5; float h = BraxHasz(float2(kol, ziarno)), h2 = BraxHasz(float2(kol + 17.3, ziarno));
                float jest = step(h, ile * .62), v = p.y / lerp(.42, .75, h2) + _Time.y * lerp(.16, .42, h) + h2 * 9, f = frac(v), glowa = smoothstep(.030, 0, abs(f - .05)) * smoothstep(.34, .05, abs(x)), slad = smoothstep(.05, .10, f) * smoothstep(.95, .30, f) * smoothstep(.17, .02, abs(x));
                float2 q = p / .0105 + ziarno, c = floor(q); float hk = BraxHasz(c), r = length(frac(q) - .5 - (float2(BraxHasz(c + 3.3), hk) - .5) * .5), kr = step(hk, ile * .5) * smoothstep(.30 * (.4 + hk), 0, r);
                return max(jest * (glowa + slad * .38), kr * .42);
            }
            half4 frag(wy i) : SV_Target
            {
                float w = saturate(_BraxMokrosc); if (w < .01) discard; float3 n = normalize(i.n), ln = normalize(i.ln), v = normalize(_WorldSpaceCameraPos - i.w); if (dot(n, v) < 0) { n = -n; ln = -ln; } float d = distance(_WorldSpaceCameraPos, i.w), blisko = smoothstep(16, 5, d);
                float bz = abs(ln.z) / (abs(ln.x) + abs(ln.z) + 1e-4); bz = smoothstep(.35, .65, bz); float h = blisko > .01 ? lerp(Woda(i.l.zy, 3.1, w), Woda(i.l.xy, 0, w), bz) * smoothstep(.93, .75, abs(ln.y)) * blisko : 0;
                float3 dx = ddx(i.w), dy = ddy(i.w), r1 = cross(dy, n), r2 = cross(n, dx); float det = dot(dx, r1), hx = ddx(h), hy = ddy(h); float3 g = sign(det) * (hx * r1 + hy * r2) * .0035; float3 nb = normalize(abs(det) * n - g + 1e-9);
                if (n.y > .35 && _BraxPogoda.y > .05 && blisko > .01) nb.xz += BraxKregi(i.w.xz * 26, _Time.y * 3) * .35 * _BraxPogoda.y * blisko; nb = normalize(nb);
                float glad = lerp(.55, .92, saturate(h * 3)), f = .025 + glad * .62 * pow(1 - saturate(dot(nb, v)), 5); float3 r = reflect(-v, nb); float gora = saturate(r.y * .7 + .45);
                float3 niebo = lerp(lerp(float3(.10, .10, .10), float3(.56, .61, .67), gora) * _BraxNiebo.x, lerp(float3(.010, .012, .018), float3(.030, .042, .075), gora), _BraxNiebo.y) + _BraxBlysk.x * float3(.6, .62, .85) * gora;
                float3 c = niebo * f * 1.5 + niebo * saturate(h) * .10 + BraxLampyMiasta(i.w, nb, v, 0, .03, lerp(.34, .14, saturate(h * 3)));
                return half4(min(c * w, 8), lerp(1, .70, w));
            }
            ENDHLSL
        }
    }
}
