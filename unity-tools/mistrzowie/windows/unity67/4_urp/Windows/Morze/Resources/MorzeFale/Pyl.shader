// Pył wodny i krople zrywane z grzbietów fal przy wietrze (film właściciela 26.12, 04:35)
Shader "Hidden/Braxhorn/MorzePyl"
{
    SubShader
    {
        Tags { "Queue"="Transparent-70" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass // pył i krople znad łamiącej się fali: każda cząstka sama sprawdza w symulacji, czy pod nią jest gruba piana
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vp
            #pragma fragment fp
            #pragma target 4.5
            #include "Assets/Windows/Morze/MorzeWspolne.cginc"
            
            struct vy { float4 pos : SV_POSITION; float4 u : TEXCOORD0; float3 c : TEXCOORD1; };
            vy vp(uint id : SV_VertexID)
            {
                vy o; o.pos = float4(2, 2, 2, 1); o.u = 0; o.c = 0; uint nr = id / 6, k = id % 6; float2 r = float2(k == 1 || k == 3 || k == 4 ? 1 : -1, k == 2 || k == 4 || k == 5 ? 1 : -1); bool kropla = nr % 3 == 0;
                float dl = kropla ? .75 : 1.7, t = T / dl + BraxHasz(float2(nr, 3.1)) * 9, cy = floor(t), w = frac(t); float2 h = float2(BraxHasz(float2(nr, cy)), BraxHasz(float2(cy + 7.7, nr * .37))); float h2 = BraxHasz(float2(nr * 1.3, cy + 2.2));
                float2 q = float2(h.x, h.y * .86 + .04) * _FL, p = q; p.x += _FSuw; float gr = SL(tF, uvS(p), 0).y; float moc = smoothstep(.45, 1.1, gr) * smoothstep(.35, .9, _BraxMorze.x); if (moc < .05 || h2 > moc + .15) return o;
                float y = poziom(p) + wal(p).x * 0 + .10; float2 wi = _BraxWiatr.zw * lerp(1.2, 6.5, saturate(_BraxMorze.x)); float vz = kropla ? lerp(1.6, 4.2, h2) : lerp(.5, 1.5, h2), tt = w * dl; float3 c = float3(_FRect.x + q.x * KJ, _FPoziom + y * KJ, _FRect.y - q.y * KJ);
                c.xz += wi * tt * (kropla ? .6 : .85); c.z += (kropla ? 1.6 : .9) * tt; c.y += vz * tt - (kropla ? 4.9 : .55) * tt * tt; if (c.y < _FPoziom - .3) return o;
                float s = kropla ? lerp(.012, .035, h.x) : lerp(.35, 1.0, h.y) * (1 + 1.6 * w); float4 vq = mul(UNITY_MATRIX_V, float4(c, 1)); float d = -vq.z; if (kropla) s = max(s, d * _FPx * .7); vq.xy += r * s; o.pos = mul(UNITY_MATRIX_P, vq);
                float3 sw = _LightColor0.rgb * .30 + max(_BraxOtoczenie.rgb, 0) * .95; o.c = sw; o.u = float4(r, kropla ? .75 : .17 * moc * smoothstep(0, .12, w) * (1 - w) * (1 - w), kropla ? 1 : 0); o.u.z *= smoothstep(140, 60, d) * smoothstep(.6, 1.6, d); if (kropla) o.u.z *= 1 - w; return o;
            }
            float4 fp(vy i) : SV_Target { float r = dot(i.u.xy, i.u.xy); if (r > 1) discard; float a = i.u.w > .5 ? saturate((1 - r) * 2) : (1 - r) * (1 - r); return float4(i.c, a * i.u.z); }
            ENDCG
        }
    }
}
