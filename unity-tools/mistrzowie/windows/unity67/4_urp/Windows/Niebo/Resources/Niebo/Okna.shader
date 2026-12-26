// Światło w oknach fasad (właściciel 26.12, 04:13: „zwykłe szkło i normalne światło, żeby się tam paliło”). Za szybą liczony jest prawdziwy pokój: podłoga, sufit z lampami, ściany, tylna ściana,
// zasłony i meble w cieniu, więc przy ruchu widać głębię. Piętra bierze z pomiaru budynku (_Pietra: wysokość → dół okna, góra okna, numer piętra), a nie ze stałej kratki.
Shader "Hidden/Braxhorn/Okna"
{
    Properties { _Pietra ("Piętra", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One ZWrite Off Cull Back Offset -1,-1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Assets/Windows/Niebo/BraxNoc.cginc"
            float _Moc; Texture2D<float4> _Pietra; float4 _PietraPar;      // wiersz budynku, kroków na metr, liczba kroków, szerokość pokoju (m)
            struct wy { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            wy vert(appdata_base v) { wy o; UNITY_SETUP_INSTANCE_ID(v); o.p = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); return o; }
            half4 frag(wy i) : SV_Target
            {
                float noc = smoothstep(.25, .9, _BraxNiebo.y); if (noc <= .002) discard;      // w dzień, także w burzy, okna zostają zwykłym szkłem
                float3 n = normalize(i.n); if (abs(n.y) > .6 || _PietraPar.z < 1) discard; n = normalize(float3(n.x, 0, n.z)); float3 bok = float3(-n.z, 0, n.x), dk = i.w - _WorldSpaceCameraPos; float dal = length(dk); dk /= dal;
                float4 pt = _Pietra.Load(int3(clamp((int)(i.w.y * _PietraPar.y), 0, (int)_PietraPar.z - 1), (int)_PietraPar.x, 0)); float dol = pt.x, gora = pt.y, H = gora - dol; if (H < .5) discard;      // tu nie ma okna (pas między piętrami)
                float szer = _PietraPar.w, u = dot(i.w, bok), kol = floor(u / szer), x = u - kol * szer, y = i.w.y - dol; float2 id = float2(kol, pt.z + floor(dot(i.w, n) / 9) * 17); float h = BraxHasz(id), h2 = BraxHasz(id * 1.7 + 31.7), h3 = BraxHasz(id.yy * 3.1 + 5.3), h4 = BraxHasz(id + 91.3);
                // świeci się mniej więcej co trzeci pokój; czasem całe piętro biurowe
                float cale = step(.88, h3), pali = max(step(h, lerp(.16, .42, h3)), cale * step(h, .86)); pali = max(pali, pt.w); float px = fwidth(u) / szer, py = fwidth(i.w.y) / H, daleko = saturate(max(px, py) * 1.6 - .35);
                float3 cieple = lerp(float3(1, .72, .44), float3(1, .84, .66), h2), b = cale > .5 ? float3(.93, .96, 1) : h2 > .9 ? float3(.60, .74, 1) : cieple;
                // promień w pokoju: x wzdłuż ściany, y w górę, z w głąb
                float3 o = float3(x, y, 0), r = float3(dot(dk, bok), dk.y, max(-dot(dk, n), .05)); float gl = pt.w > .5 ? 11 : lerp(4.2, 7.5, h4); float3 t3 = float3(r.x > 0 ? (szer - o.x) / r.x : -o.x / min(r.x, -1e-4), r.y > 0 ? (H - o.y) / r.y : -o.y / min(r.y, -1e-4), gl / r.z); float t = min(t3.x, min(t3.y, t3.z)); float3 q = o + r * t, qn = float3(q.x / szer, q.y / H, q.z / gl);
                float3 c; float lampa = 0;
                if (t == t3.y && r.y > 0) { float2 l = abs(frac(float2(qn.x * 2, qn.z * 2.5)) - .5); lampa = smoothstep(.17, .14, l.x) * smoothstep(.34, .31, l.y); c = .62; }                       // sufit z oprawami
                else if (t == t3.y) c = lerp(float3(.20, .15, .11), float3(.24, .25, .27), step(.5, h2)) * (.8 + .2 * BraxSzum(q.xz * 3));                                                  // podłoga
                else if (t == t3.z) { c = lerp(float3(.62, .57, .50), float3(.52, .56, .60), h4); float2 ob = abs(qn.xy - float2(.3 + .4 * h, .58)); c = lerp(c, float3(.16, .15, .15) + .25 * h3, step(ob.x, .13) * step(ob.y, .13)); c *= 1 - .75 * step(abs(qn.x - .86), .07) * step(qn.y, .72); }   // tylna ściana, obraz, drzwi
                else c = lerp(float3(.66, .62, .56), float3(.58, .60, .62), h4) * .82;
                float swiatlo = .35 + .65 * qn.y * lerp(1, .8, qn.z); swiatlo *= lerp(1, .55, smoothstep(.55, 1, abs(qn.x * 2 - 1)) * .5);
                // meble i człowiek w cieniu na 1/3 głębokości
                float tm = gl * .38 / r.z; if (tm < t) { float3 m = o + r * tm; float mx = m.x / szer, mh = BraxHasz(float2(floor(mx * 4), h * 71)); float meb = step(m.y, H * (.12 + .20 * mh)) * step(.35, mh); c = lerp(c, .05, meb * .85); lampa *= 1 - meb; }
                // zasłony i rolety tuż za szybą
                float3 z = o + r * (.22 / r.z); float zx = z.x / szer, zy = z.y / H, zas = step(.52, h4) * (1 - smoothstep(.10, .13, min(zx, 1 - zx) - .10 * h2)), rol = step(.72, frac(h4 * 7.7)) * step(1 - .55 * frac(h4 * 13.1), zy); float tk = max(zas, rol) * (1 - pt.w);
                c = lerp(c * swiatlo + lampa * 5.5, float3(.55, .50, .44) * (.50 + .18 * sin(z.x * 46)) * (zas > rol ? 1 : .8), tk);
                float jas = lerp(pali, .30, daleko); c = lerp(c, .46, daleko) * b * jas * (.6 + .7 * frac(h * 37.7)); if (h2 > .95) c *= .75 + .25 * BraxSzum(float2(_Time.y * 3, h * 50));                                     // telewizor
                float fr = pow(1 - saturate(-dot(dk, n)), 4), rama = smoothstep(0, .035, min(y, gora - i.w.y));
                return half4(min(c, 6) * rama * (1 - fr) * noc * _Moc * .85 * exp(-dal * lerp(.0004, .003, _BraxPogoda.y)), 0);
            }
            ENDCG
        }
    }
}
