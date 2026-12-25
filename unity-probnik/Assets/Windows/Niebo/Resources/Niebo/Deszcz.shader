// Krople i rozbryzgi wokół kamery, liczone na karcie. Pod dachem nie pada (wysokości z _BraxDach), krople łapią światło nieba i latarni.
Shader "Hidden/Braxhorn/Deszcz"
{
    SubShader
    {
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ BRYZGI
            #include "UnityCG.cginc"
            #include "Assets/Windows/Niebo/BraxNoc.cginc"
            float _Udzial; half4 _MM127Doba;
            struct we { float4 v : POSITION; float4 u : TEXCOORD0; };
            struct wy { float4 p : SV_POSITION; float3 u : TEXCOORD0; half4 c : TEXCOORD1; };
            float3 Swiatlo(float3 w)
            {
                float3 s = lerp(float3(.62, .68, .76) * _MM127Doba.y, float3(.035, .05, .09), _MM127Doba.w) + _BraxBlysk.x * .8;
                #ifdef BRAX_SIATKA
                s += min(BraxLampyMiasta(w, float3(0, 1, 0), float3(0, 1, 0), 1, 0, 1) * .55, 1.6);
                #endif
                return s;
            }
            wy vert(we i)
            {
                wy o; o.p = float4(2, 2, 2, 1); o.u = 0; o.c = 0; if (i.u.z > _Udzial) return o; float3 kam = _WorldSpaceCameraPos;
                #ifdef BRYZGI
                float3 box = float3(30, 1, 30); float t = _Time.y * 2.6 + i.u.w * 11, cykl = floor(t), f = frac(t); float2 r = frac(i.v.xz + float2(BraxHasz(float2(cykl, i.u.w * 97)), BraxHasz(float2(i.u.w * 57, cykl))));
                float2 xz = kam.xz + (frac(r - kam.xz / box.xz + .5) - .5) * box.xz; if (BraxHasz(floor(xz * 2)) > .8) return o; float y = BraxDach(float3(xz.x, 0, xz.y)); if (y < -9e3 || y > kam.y + 8) return o;
                float s = lerp(.012, .055, f) * (.6 + .8 * i.u.z); float3 w = float3(xz.x, y + .025, xz.y) + float3(i.u.x, 0, i.u.y * 2 - 1) * s; o.u = float3(i.u.x, i.u.y * 2 - 1, f); o.p = mul(UNITY_MATRIX_VP, float4(w, 1));
                o.c = half4(Swiatlo(float3(xz.x, y + .1, xz.y)), .34 * (1 - f) * saturate(1.4 - distance(kam.xz, xz) / 11));
                #else
                float3 box = float3(40, 24, 40), pred = float3(_BraxWiatr.z, 0, _BraxWiatr.w) * lerp(.5, 9, _BraxPogoda.z) + float3(0, -lerp(8.5, 12.5, i.u.w), 0);
                float3 w = i.v.xyz * box + pred * _Time.y; w = kam + (frac((w - kam) / box + .5) - .5) * box; if (BraxDach(w) > w.y) return o;
                float3 dk = kam - w; float d = length(dk); if (d < 1.4) return o; float3 os = normalize(pred), bok = normalize(cross(os, dk)); float px = d / (UNITY_MATRIX_P._m11 * _ScreenParams.y) * 2, szer = max(.0042, abs(px) * .55);
                w += bok * i.u.x * szer + os * (i.u.y - .5) * lerp(.30, .62, i.u.w); o.u = float3(i.u.x, i.u.y, 0); o.p = mul(UNITY_MATRIX_VP, float4(w, 1));
                o.c = half4(Swiatlo(w) * 1.25, lerp(.34, .10, saturate(d / 20)) * .0042 / szer * 1.6);
                #endif
                return o;
            }
            half4 frag(wy i) : SV_Target
            {
                #ifdef BRYZGI
                float r = length(i.u.xy), a = smoothstep(.22, 0, abs(r - .75)) * step(r, 1); return half4(i.c.rgb, i.c.a * a);
                #else
                return half4(i.c.rgb, saturate(i.c.a * (1 - i.u.x * i.u.x) * smoothstep(0, .3, i.u.y) * smoothstep(1, .55, i.u.y)));
                #endif
            }
            ENDCG
        }
    }
}
