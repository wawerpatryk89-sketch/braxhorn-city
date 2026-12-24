// PRÓBA URP: przebieg obrazu bez zmian (sam świeci), dołożone głębia i normalne dla zacienienia zakamarków w URP.
// GALERIA GŁÓWNA (Miasto Mistrzów): zakrzywiony sufit LED w atrium, sufit w holu kina i szklana podłoga (właściciel 23.12.2026 02:30-02:33:
// „kawałek sufitu w 3D, tak jak na statku MSC World Europa”, „ocean, jakby ryby pływały”, „w kinie też, tylko wtedy inny”, „szklaną podłogę
// 3D”). Jeden ekran, kilka obrazów: 0 niebo z obrazka (Droga Mleczna albo kosmos z planetami), 1 ocean od spodu ze słońcem i zwierzętami,
// 2 niebo z chmurami, 3 kolejno 0-1-2, 4 głębia pod szklaną podłogą, 5 kosmos z obracającymi się planetami (kino). Głębia jest prawdziwa: każda warstwa leży za ekranem w innej
// odległości i przesuwa się inaczej, gdy gracz idzie. UV w metrach planu; ekran sam świeci, nie zależy od pory dnia.
Shader "Braxhorn/SufitLED"
{
    Properties
    {
        _Niebo("Obraz nieba (bezszwowy)", 2D) = "black" {}
        _Gwiazdy("Gwiazdy na czarnym", 2D) = "black" {}
        _Maski("R siatka światła, G chmury, B cień chmur", 2D) = "black" {}
        _Ryby("R kształt, G światło: manta, rekin, żółw, ławica", 2D) = "black" {}
        _Kafel("Bok obrazu nieba (m)", Float) = 48
        _Scena("0 niebo, 1 ocean, 2 chmury, 3 kolejno, 4 głębia pod podłogą, 5 planety", Float) = 3
        _Slonce("Słońce: x, y na ekranie (m)", Vector) = (0,8,0,0)
        _Moc("Jasność", Range(0,3)) = 1.15
        _Zwierzat("Ile zwierząt naraz", Range(0,7)) = 7
        _Szklo("Odbicie szkła (podłoga)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _Niebo, _Gwiazdy, _Maski, _Ryby;
            float _Kafel, _Scena, _Moc, _Zwierzat, _Szklo; float4 _Slonce;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 wp:TEXCOORD1; float3 n:TEXCOORD2; UNITY_FOG_COORDS(3) };
            v2f vert(appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_FOG(o, o.pos); return o;
            }

            // zwierzę nr i na głębokości z tabeli: płynie w swoim kierunku, macha ogonem albo skrzydłami, wraca po długiej przerwie
            float3 Zwierze(int i, float3 kol, float2 p, float2 k, float skala, float3 woda, float lodp, float t)
            {
                //            pole, długość m, głębokość m, prędkość m/s        kierunek (rad), przesunięcie w bok, start, machanie
                float4 a, b;
                if (i == 0) { a = float4(1, 13.0, 11.0, .95); b = float4(1.45, -4.0, 6, 1.5); }
                else if (i == 1) { a = float4(0, 6.4, 6.5, .80); b = float4(1.80, 5.5, 21, 1.1); }
                else if (i == 2) { a = float4(3, 6.0, 4.0, 1.25); b = float4(1.15, 1.5, 34, 5.0); }
                else if (i == 3) { a = float4(2, 2.6, 3.0, .45); b = float4(-1.35, 6.5, 14, 1.6); }
                else if (i == 4) { a = float4(3, 7.5, 7.5, 1.05); b = float4(-1.75, -6.5, 47, 5.6); }
                else if (i == 5) { a = float4(0, 4.6, 9.0, .70); b = float4(-1.50, -1.0, 40, 1.3); }
                else { a = float4(2, 2.1, 5.0, .40); b = float4(1.62, -7.5, 29, 1.8); }
                a.yz *= skala; b.yz *= skala;
                float2 d = float2(cos(b.x), sin(b.x)); float2 g = p + k * a.z; float tor = 48 * skala;
                float2 q = float2(dot(g, d), dot(g, float2(-d.y, d.x)) - b.y - sin(t * .11 + i * 2.1) * 1.6 * skala);
                q.x -= t * a.w * skala + b.z; q.x = (frac(q.x / tor + .5) - .5) * tor;
                float2 l = q / a.y * 2;                                                          // pole 2 x 1: x -1..1, y -.5..5
                float mach = t * b.w;
                if (a.x < .5) l.y /= .84 + .16 * cos(mach * 2);                                     // manta składa skrzydła
                else if (a.x < 1.5) l.y += sin(l.x * 2.6 + mach * 2) * .045 * (1 - l.x);             // rekin: fala idzie ku ogonowi
                else if (a.x < 2.5) l.y /= .90 + .10 * cos(mach * 2);                              // żółw wiosłuje
                else l.y += sin(l.x * 9 + mach) * .012;
                float2 c = float2(l.x * .5 + .5, l.y + .5);
                if (c.x <= .004 || c.x >= .996 || c.y <= .008 || c.y >= .992) return kol;
                float2 pole = float2(a.x == 1 || a.x == 3 ? 1 : 0, a.x < 1.5 ? 1 : 0);
                float4 s = tex2Dlod(_Ryby, float4((pole + c) * .5, 0, max(0, log2(lodp * 1024 / a.y))));
                float mgla = exp(-a.z * .055);
                float3 cialo = woda * .16 + s.g * s.g * float3(.10, .30, .42) * mgla;
                return lerp(kol, cialo, s.r * (.45 + .55 * mgla));
            }
            float3 Kosmos(float2 p, float2 k, float t)
            {
                float2 dryf = t * float2(.085, .032);                                          // mgławica płynie ok. 9 cm na sekundę
                float3 c = tex2D(_Niebo, (p + k * 14 + dryf) / _Kafel).rgb; c *= c * .55 + .75;
                float mig = tex2D(_Maski, p / 5.3 + t * float2(.021, .013)).b;
                c += tex2D(_Gwiazdy, (p + k * 9 + dryf * 1.5) / 23).rgb * (.65 + .9 * mig);
                c += tex2D(_Gwiazdy, (p.yx + k.yx * 4.5 + dryf.yx * 2.2) / 34 + .37).rgb * (.35 + .8 * (1 - mig));
                // spadająca gwiazda co 6,5 s, za każdym razem w innym miejscu i kierunku
                float n = floor(t / 6.5), f = frac(t / 6.5) * 6.5; float3 h = frac(sin(float3(n * 12.99, n * 78.23, n * 37.72)) * 43758.5);
                float2 g = p + k * 6, s0 = (h.xy - .5) * float2(16, 34) + _Slonce.zw, kr = float2(cos(h.z * 6.28), sin(h.z * 6.28)), d = g - s0 - kr * f * 13;
                float wz = dot(d, kr), bok = abs(dot(d, float2(-kr.y, kr.x))); c += float3(.75, .88, 1) * 2.2 * exp(-bok * bok * 260) * exp(wz * .55) * step(wz, 0) * saturate(1.15 - f);
                return c;
            }
            // planeta liczona jako kula: obraca się, ma światło z boku, poświatę i (Saturn) pierścień przed i za sobą
            float3 Planeta(float3 kol, float2 p, float2 k, float2 c, float R, float gl, float3 a, float3 b, float obr, float pier, float t)
            {
                float2 q = (p + k * gl - c) / R; float r2 = dot(q, q), r = sqrt(r2); float3 L = float3(-.60, .55, .58);
                kol += a * .55 * exp(-max(0, r - 1) * 7) * step(1, r) * saturate(.35 + .6 * dot(q / max(r, .001), L.xy));
                if (r2 < 1)
                {
                    float z = sqrt(1 - r2); float2 o = float2(q.x * .94 - q.y * .34, q.x * .34 + q.y * .94); float lon = atan2(o.x, z) / 6.2832 + t * obr, sz = asin(clamp(o.y, -1, 1)) / 3.1416;
                    float n = tex2Dlod(_Maski, float4(lon * 2, sz * 1.5 + c.x * .13, 0, 1)).g, pas = .5 + .5 * sin(sz * 36 + n * 3.4);
                    kol = lerp(kol, lerp(a, b, pas) * (.70 + .55 * n) * pow(saturate(dot(float3(q, z), L) * .88 + .12), 1.15) * 1.6 + a * .02, saturate((1 - r) * R * 14));
                }
                if (pier > .5)
                {
                    float2 u = float2(q.x * .94 + q.y * .34, (q.y * .94 - q.x * .34) / .28); float e = length(u), s = sin(e * 34);
                    float w = smoothstep(1.35, 1.42, e) * (1 - smoothstep(2.2, 2.3, e)) * (.45 + .55 * s * s) * (abs(e - 1.86) < .03 ? .15 : 1) * ((u.y < 0 || r2 > 1) ? .85 : 0);
                    kol = lerp(kol, float3(.98, .76, .54) * (.55 + .45 * saturate(-u.x * .5 + .5)), w);
                }
                return kol;
            }
            float3 Planety(float2 p, float2 k, float t)
            {
                float3 c = Kosmos(p, k, t); float2 g = p - _Slonce.zw; float s = t * .035;
                c = Planeta(c, g, k, float2(12.5 + sin(s) * .8, -6.5), 1.5, 6.0, float3(.95, .42, .12), float3(.40, .10, .05), .010, 0, t);
                c = Planeta(c, g, k, float2(1.5, -8.0 + sin(s + 1) * .9), 1.9, 4.6, float3(.90, .12, .10), float3(.30, .03, .05), .014, 0, t);
                c = Planeta(c, g, k, float2(-8.0 + sin(s + 2), -1.5), 3.5, 3.6, float3(1.0, .56, .28), float3(.55, .20, .12), .008, 1, t);
                c = Planeta(c, g, k, float2(8.5, 5.0 + sin(s + 3)), 2.7, 2.4, float3(.16, .46, 1.10), float3(.05, .14, .62), .012, 0, t);
                return Planeta(c, g, k, float2(-1.5 + sin(s * 1.7) * 2, 7.6), .95, 1.4, float3(.78, .82, .90), float3(.42, .45, .52), .020, 0, t);
            }
            float3 Ocean(float2 p, float2 k, float t, float lodp)
            {
                float2 g = p + k * 5; float r = length((p + k * 18) - _Slonce.xy);
                float s = exp(-r * r / 120), s2 = exp(-r * r / 9);
                float2 fala = float2(sin(g.y * .31 + t * .5), cos(g.x * .27 + t * .43)) * .035;
                float a = tex2D(_Maski, g / 11 + fala + t * float2(.011, .007)).r, b = tex2D(_Maski, g / 7.3 - fala - t * float2(.009, .013)).r, d = tex2D(_Maski, (p + k * 9) / 26 + t * .004).g;
                float3 woda = lerp(float3(.004, .055, .19), float3(.015, .30, .58), saturate(s * 1.1 + d * .28));
                float3 c = woda + float3(.22, .62, .80) * min(a, b) * (.30 + .95 * s) + float3(1, .98, .88) * (s2 * .95 + s * .13);
                for (int i = 0; i < 7; i++) if (i < _Zwierzat) c = Zwierze(i, c, p, k, 1, woda, lodp, t);
                return c;
            }
            float3 Chmury(float2 p, float2 k, float t)
            {
                float r = length((p + k * 24) - _Slonce.xy); float3 c = lerp(float3(.018, .13, .60), float3(.10, .40, .92), saturate(exp(-r * r / 300) + .15));
                float2 a = tex2D(_Maski, (p + k * 20) / 46 + t * float2(.0022, .0009)).gb, b = tex2D(_Maski, (p + k * 11) / 29 + .41 + t * float2(.0041, .0014)).gb;
                c = lerp(c, lerp(float3(.42, .55, .74), float3(1, 1, 1), a.y), smoothstep(.10, .85, a.x) * .85);
                c = lerp(c, lerp(float3(.50, .60, .76), float3(1.05, 1.04, 1.02), b.y), smoothstep(.35, .95, b.x) * .9);
                return c + float3(1, .93, .75) * (exp(-r * r / 9) * 1.1 + exp(-r * r / 90) * .28);
            }
            float3 Glebia(float2 p, float2 k, float t, float lodp)
            {
                float2 g = p + k * 9; float r = length(p + k * 6 - _Slonce.xy); float3 woda = lerp(float3(.002, .035, .11), float3(.008, .20, .36), exp(-r * r / 40));
                float raf = tex2D(_Maski, g / 17 + .2).g, cie = tex2D(_Maski, g / 17 + .2).b;
                float3 c = lerp(woda, float3(.03, .30, .33) * (.35 + cie), smoothstep(.45, .95, raf) * .55);
                c += float3(.16, .55, .66) * min(tex2D(_Maski, g / 6 + t * .010).r, tex2D(_Maski, g / 4.4 - t * .013).r) * (.55 + .5 * raf);
                for (int i = 0; i < 7; i++) if (i < _Zwierzat) c = Zwierze(i, c, p, k, .42, woda * 1.6, lodp, t);
                return c + tex2D(_Gwiazdy, (p + k * 1.2) / 9 + t * float2(.004, .006)).r * .22;       // drobiny w wodzie
            }
            float3 Obraz(float nr, float2 p, float2 k, float t, float lodp)
            {
                if (nr < .5) return Kosmos(p, k, t);
                if (nr < 1.5) return Ocean(p, k, t, lodp);
                return Chmury(p, k, t);
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 V = normalize(i.wp - _WorldSpaceCameraPos), N = normalize(i.n), B = float3(0, 0, 1), T = normalize(cross(B, N));
                float2 k = float2(dot(V, T), dot(V, B)) / max(.24, -dot(V, N)); k *= min(1, 2.2 / max(.001, length(k)));
                float2 p = i.uv; float t = _Time.y, lodp = length(fwidth(p)); float3 c;
                if (_Scena > 4.5) c = Planety(p, k, t);
                else if (_Scena > 3.5) c = Glebia(p, k, t, lodp);
                else if (_Scena < 2.5) c = Obraz(_Scena, p, k, t, lodp);
                else
                {
                    float f = t / 38, nr = fmod(floor(f), 3), m = smoothstep(.90, 1, frac(f));             // 38 s na obraz, 4 s przenikania
                    c = Obraz(nr, p, k, t, lodp); if (m > .001) c = lerp(c, Obraz(fmod(nr + 1, 3), p, k, t, lodp), m);
                }
                c *= _Moc;
                if (_Szklo > .001)
                {
                    float fr = .04 + .96 * pow(1 - saturate(-dot(V, N)), 5); float4 o = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflect(V, N), 1);
                    c += DecodeHDR(o, unity_SpecCube0_HDR) * fr * _Szklo;
                }
                float4 w = float4(c, 1); UNITY_APPLY_FOG(i.fogCoord, w); return w;
            }
            ENDCG
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Do { float4 pos : SV_POSITION; half3 n : TEXCOORD0; };
            Do v(float4 p : POSITION, float3 n : NORMAL) { Do o; o.pos = TransformObjectToHClip(p.xyz); o.n = half3(TransformObjectToWorldNormal(n)); return o; }
            half4 f(Do i) : SV_Target { return half4(i.pos.z, 0, 0, 0); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Do { float4 pos : SV_POSITION; half3 n : TEXCOORD0; };
            Do v(float4 p : POSITION, float3 n : NORMAL) { Do o; o.pos = TransformObjectToHClip(p.xyz); o.n = half3(TransformObjectToWorldNormal(n)); return o; }
            half4 f(Do i) : SV_Target { return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
