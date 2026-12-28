// Ślady na piasku rysowane do mapy wokół gracza (BraxSladyMapa): R = jak głęboko, G = wypchnięty wałek piasku dookoła. Suchy piasek osypuje się do środka, mokry trzyma ostry odcisk podeszwy.
Shader "Hidden/Braxhorn/Slad"
{
    SubShader
    {
        ZTest Always ZWrite Off Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        struct we { float4 v : POSITION; float4 u : TEXCOORD0; }; struct wy { float4 p : SV_POSITION; float4 u : TEXCOORD0; };
        wy vert(we i)
        {
            wy o; o.p = float4(i.v.xy * 2 - 1, .5, 1);
            #if UNITY_UV_STARTS_AT_TOP
            o.p.y = -o.p.y;
            #endif
            o.u = i.u; return o;
        }
        float H(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
        ENDCG
        Pass // odcisk: u.xy = metry od środka stopy (y do przodu), u.z = mokry 0..1, u.w = lewa -1 / prawa 1 (0: koło)
        {
            Blend One One BlendOp Max
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(wy i) : SV_Target
            {
                float2 l = i.u.xy; float mok = i.u.z, str = i.u.w, w = 0;
                if (str > 1.5)      // opona jeepa: bieżnik w jodełkę, u.w - 2 = faza bieżnika
                {
                    float ax = abs(l.x), wz = l.y * 1.25 + (str - 2) * .15, c = frac((wz + ax * .62) / .15), kl = smoothstep(0, .10, c) * smoothstep(.62, .52, c) * smoothstep(.008, .020, abs(ax - .040)) * smoothstep(.006, .014, ax); float zi = (H(floor(l * 170)) - .5) * lerp(.20, .06, mok);
                    float br = smoothstep(.128, .112, ax + zi * .02) * smoothstep(.34, .30, abs(l.y)), g2 = br * saturate(lerp(.52, .40, mok) + kl * lerp(.34, .60, mok) + zi); float wa = smoothstep(.175, .135, ax) * smoothstep(.112, .130, ax) * smoothstep(.34, .30, abs(l.y)) * .8; return float4(g2, wa, 0, 0);
                }
                if (abs(str) < .5) w = length(l / float2(.16, .30)) - 1;      // rower, wózek
                else { l.x *= str; float wygiecie = .012 * sin((l.y + .15) * 9); float2 q = float2(l.x - wygiecie, l.y); float szer = lerp(.036, .052, smoothstep(-.10, .06, q.y)) * (1 - .55 * smoothstep(.10, .165, q.y)) * (1 - .22 * smoothstep(-.02, -.05, abs(q.y + .015) - .05)); w = max(abs(q.x) / szer, abs(q.y + .0) / .155) - 1; w = max(w, length(float2(q.x / (szer * 1.12), max(abs(q.y) - .115, 0) / .045)) - 1); }
                float ziarno = (H(floor(i.u.xy * 180)) - .5) * lerp(.30, .08, mok); float gl = smoothstep(lerp(.55, .10, mok), lerp(-.75, -.12, mok), w + ziarno); float biez = abs(str) < .5 ? 0 : step(.35, frac(l.y * 46 + abs(l.x) * 14)) * .30 * mok; gl *= 1 - biez;
                float walek = smoothstep(lerp(1.15, .55, mok), .15, w + ziarno) * smoothstep(-.25, .15, w) * lerp(.55, .85, mok); return float4(gl * lerp(.75, 1, mok), walek, 0, 0);
            }
            ENDCG
        }
        Pass // zacieranie
        {
            Blend Zero SrcColor
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(wy i) : SV_Target { return i.u.xxxx; }
            ENDCG
        }
        Pass // czyszczenie pasa, na który wchodzi okno
        {
            Blend One Zero
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(wy i) : SV_Target { return 0; }
            ENDCG
        }
    }
}
