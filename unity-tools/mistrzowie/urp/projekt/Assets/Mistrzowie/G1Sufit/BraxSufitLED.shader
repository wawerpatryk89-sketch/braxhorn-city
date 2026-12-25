// PRÓBA URP: dołożone głębia i normalne dla zacienienia zakamarków w URP. Obraz poprawiony po zdjęciu właściciela z telefonu (24.12.2026 21:29:
// „to miała być panorama LED… droga mleczna, która miała się ruszać", 21:29 „w kinie miały być planety, miały się ruszać tak samo"):
// prawdziwa panorama Drogi Mlecznej na całą długość ekranu, płynie 75 cm na sekundę (było 9 cm), bez smug; w kinie układ planet wokół słońca.
// GALERIA GŁÓWNA (Miasto Mistrzów): zakrzywiony sufit LED w atrium, sufit w holu kina i szklana podłoga (właściciel 23.12.2026 02:30-02:33:
// „kawałek sufitu w 3D, tak jak na statku MSC World Europa”, „ocean, jakby ryby pływały”, „w kinie też, tylko wtedy inny”, „szklaną podłogę
// 3D”). Jeden ekran, kilka obrazów: 0 niebo z obrazka (Droga Mleczna albo kosmos z planetami), 1 ocean od spodu ze słońcem i zwierzętami,
// 2 niebo z chmurami, 3 kolejno 0-1-2, 4 głębia pod szklaną podłogą, 5 kosmos z obracającymi się planetami (kino). Głębia jest prawdziwa: każda warstwa leży za ekranem w innej
// odległości i przesuwa się inaczej, gdy gracz idzie. UV w metrach planu; ekran sam świeci, nie zależy od pory dnia.
Shader "Braxhorn/SufitLED"
{
    Properties
    {
        _Niebo("Panorama Drogi Mlecznej (bezszwowa, pas wzdłuż osi U), w kinie obraz kosmosu", 2D) = "black" {}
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
            // OBRAZ-KOSMOS (początek; ten sam kod rysuje podgląd w unity-tools/mistrzowie/urp/podglad)
            float4 Los(float2 a) { float3 b = frac(float3(a.xyx) * float3(.1031, .1030, .0973)); b += dot(b, b.yzx + 33.33); return frac(float4(b.x + b.y, b.x + b.z, b.y + b.z, b.z + b.x * 1.7) * float4(b.z, b.y, b.x, b.y)); }
            // spadająca gwiazda nr: nowa co „okres" sekund, w innym miejscu; pole 26 x 40 m powtarza się wzdłuż pasaży
            float3 Spadajaca(float2 g, float t, float nr, float okres)
            {
                t += nr * okres * .37; float n = floor(t / okres), f = frac(t / okres) * okres; float4 h = Los(float2(n + nr * 17, nr * 31 + 5)); g = (frac(g / float2(26, 40) + .5) - .5) * float2(26, 40);
                float2 s0 = (h.xy - .5) * float2(16, 26), kr = float2(cos(h.z * 6.28), sin(h.z * 6.28)), d = g - s0 - kr * f * 19;
                float wz = dot(d, kr), bok = abs(dot(d, float2(-kr.y, kr.x))); return float3(.72, .88, 1) * exp(-bok * bok * 150) * (3.4 * exp(wz * .42) + 5 * exp(-wz * wz * 30)) * step(wz, .12) * saturate(1.3 - f) * saturate(f * 8);
            }
            // duże gwiazdy z ośmioma promieniami: jedna na pole, każda błyska we własnym rytmie
            float3 Blyski(float2 p, float t, float pole, float ile)
            {
                float2 g = p / pole, id = floor(g); float4 h = Los(id + 7); float2 d = (g - id - .5 - (h.xy - .5) * .46) * pole, a = abs(d); float r = length(d), m = .5 + .5 * sin(t * (1.6 + 2.8 * h.w) + h.x * 40);
                m = .22 + .78 * m * m * m; float2 u = float2(abs(d.x + d.y), abs(d.x - d.y)) * .707;
                float s = 2.6 * exp(-r * r * 70) + .30 * exp(-r * 4.2) + 1.25 * (exp(-a.y * 42 - a.x * 2.3) + exp(-a.x * 42 - a.y * 2.3)) + .55 * (exp(-u.x * 48 - u.y * 4.2) + exp(-u.y * 48 - u.x * 4.2));
                return lerp(float3(.55, .78, 1.25), float3(1.05, 1.0, .95), h.z) * s * m * (.55 + .9 * h.y) * step(h.z * .6 + h.w * .4, ile) * saturate((pole * .27 - r) * 3);
            }
            float3 Migotanie(float2 p, float2 k, float t, float sila)
            {
                float mig = tex2D(_Maski, p / 5.3 + t * float2(.09, .06)).b;
                float3 c = tex2D(_Gwiazdy, (p + k * 1.1 + t * float2(.10, 2.6)) / 23).rgb * (.25 + 1.35 * mig);          // bliższe gwiazdy płyną szybciej: głębia
                return (c + tex2D(_Gwiazdy, (p.yx + k.yx * .6 + t * float2(1.5, .05)) / 34 + .37).rgb * (.20 + 1.1 * (1 - mig))) * sila;
            }
            float3 Mglawica(float2 p, float2 k, float t)
            {
                float2 q = p + k * 1.8, r = p + k * 3.4, w = (tex2D(_Maski, q / 41 + t * float2(.013, .021)).rg - .5) * 1.5;          // kłęby falują, dwie warstwy płyną z różną prędkością
                float3 a = tex2D(_Niebo, float2((q.y + t * 2.1 + w.x) / 54, (q.x + w.y) / 27 + .5)).rgb, b = tex2D(_Niebo, float2((r.y + t * 3.6 + w.y) / 37 + .43, (r.x - w.x) / 18.5 + .21)).rgb;
                return a * (.62 + 1.5 * a) * (1 + .38 * sin(q.y * .31 + t * 1.5)) + b * b * .85;
            }
            // planeta liczona jako kula: obraca się, oświetla ją słońce ze środka układu; rodzaj: 0 Jowisz, 1 Saturn z pierścieniem, 2 Ziemia, 3 Mars, 4 lodowa
            float3 Planeta(float3 kol, float2 p, float2 k, float2 c, float R, float gl, float rodzaj, float obr, float t)
            {
                float2 q = (p + k * gl - c) / R; float r2 = dot(q, q), r = sqrt(r2); float3 L = normalize(float3(-c / max(1, length(c)) * .92, .50));
                float3 at = rodzaj < .5 ? float3(1.0, .70, .42) : rodzaj < 1.5 ? float3(1.0, .82, .52) : rodzaj < 2.5 ? float3(.32, .62, 1.25) : rodzaj < 3.5 ? float3(1.0, .42, .22) : float3(.35, .80, 1.15);
                kol += at * .50 * exp(-max(0, r - 1) * 9) * saturate(.30 + .8 * dot(q / max(r, .001), L.xy));
                if (r2 < 1)
                {
                    float z = sqrt(1 - r2); float2 o = float2(q.x * .94 - q.y * .34, q.x * .34 + q.y * .94); float lon = atan2(o.x, z) / 6.2832 + t * obr, sz = asin(clamp(o.y, -1, 1)) / 3.1416;
                    float3 a = tex2Dlod(_Maski, float4(lon * 2, sz * 1.5 + rodzaj * .23, 0, 1)).rgb, b = tex2Dlod(_Maski, float4(lon * 5 + .3, sz * 4 + rodzaj * .41, 0, 1)).rgb; float3 pow_;
                    if (rodzaj < 1.5)
                    {
                        float pas = .5 + .5 * sin(sz * (rodzaj < .5 ? 44 : 34) + a.g * 2.6 + b.g * .9); pow_ = rodzaj < .5 ? lerp(float3(.46, .22, .11), float3(.98, .84, .66), pas) : lerp(float3(.70, .50, .28), float3(1.0, .88, .62), pas * .8 + .2);
                        float2 pl = float2((frac(lon * 1 + .5) - .5) * 6.2832 * cos(sz * 3.1416), (sz + .11) * 3.1416) / float2(.34, .17); if (rodzaj < .5) pow_ = lerp(pow_, float3(.86, .24, .12), 1 - smoothstep(.55, 1, length(pl)));       // Wielka Czerwona Plama
                        pow_ *= .82 + .30 * b.g;
                    }
                    else if (rodzaj < 2.5)
                    {
                        float lad = smoothstep(.42, .52, a.g * .75 + b.g * .35), chm = smoothstep(.45, .85, tex2Dlod(_Maski, float4(lon * 3 + t * .006, sz * 2.4 + .6, 0, 1)).b); pow_ = lerp(float3(.015, .10, .34), lerp(float3(.10, .30, .08), float3(.52, .42, .24), b.b), lad);
                        pow_ = lerp(pow_, float3(.92, .95, 1.0), max(chm * .85, smoothstep(.40, .46, abs(sz))));
                    }
                    else if (rodzaj < 3.5) pow_ = lerp(float3(.36, .11, .05), float3(.96, .44, .20), saturate(a.g * .8 + b.g * .45)); else pow_ = lerp(float3(.08, .30, .62), float3(.55, .88, 1.0), saturate(.35 + .5 * sin(sz * 22 + a.g * 3) * .5 + b.g * .4));
                    float sw = pow(saturate(dot(float3(q, z), L) * .90 + .10), 1.1); float3 kul = pow_ * (sw * 1.45 + .03) + at * pow(1 - z, 3) * .55 * saturate(sw + .15);
                    kol = lerp(kol, kul, saturate((1 - r) * R * 16));
                }
                if (rodzaj > .5 && rodzaj < 1.5)
                {
                    float2 u = float2(q.x * .94 + q.y * .34, (q.y * .94 - q.x * .34) / .30); float e = length(u), s = sin(e * 34);
                    float w = smoothstep(1.30, 1.38, e) * (1 - smoothstep(2.25, 2.34, e)) * (.50 + .50 * s * s) * (abs(e - 1.90) < .035 ? .12 : 1) * ((u.y < 0 || r2 > 1) ? .90 : 0);
                    kol = lerp(kol, float3(1.0, .84, .60) * .95, w);
                }
                return kol;
            }
            float3 Kosmos(float2 p, float2 k, float t)
            {
                float3 c = Mglawica(p, k, t) + Migotanie(p, k, t, .75) + Blyski(p + k * 1.5 + t * float2(.08, 1.5), t, 5.2, .62) + Blyski(p.yx + k.yx * 2.4 + t * float2(2.4, .1), t * 1.3, 3.1, .34) * .6;
                if (_Zwierzat > .5)                                                                     // atrium: co pół minuty przelatuje ogromna planeta, na zmianę Saturn, Ziemia, Jowisz
                {
                    float n = floor(t / 30), f = frac(t / 30), m = fmod(n, 3), typ = m < .5 ? 1 : m < 1.5 ? 2 : 0; c = Planeta(c, p, k, float2(4.2 * sin(n * 2.4 + 1.1), 46 - f * 78), typ > .5 && typ < 1.5 ? 2.9 : 3.7, 3.0, typ, .035, t);
                }
                return c + Spadajaca(p + k * 1.5, t, 0, 2.3) + Spadajaca(p + k * 1.5, t, 1, 3.1) + Spadajaca(p + k * 1.5, t, 2, 4.3);
            }
            float2 Orbita(float r, float okres, float faza, float t) { float a = 6.2832 * (t / okres + faza); return float2(cos(a) * r, sin(a) * r * .66); }
            float3 Planety(float2 p, float2 k, float t)
            {
                float2 g = p - _Slonce.zw, q = p + k * 1.8 + t * float2(1.15, .45); float3 c = tex2D(_Niebo, q / _Kafel).rgb; c = lerp(c, c.bgr * float3(.55, .95, 1.25), .8); c = c * (.55 + 1.3 * c) + Migotanie(p, k, t * .8, .8) + Blyski(p + k * 1.5 + t * float2(1.3, .5), t, 4.4, .5) * .8;
                c += Spadajaca(g + k * 1.5, t, 0, 2.7) + Spadajaca(g + k * 1.5, t, 1, 3.9);
                float2 s = g + k * 1.2; float r = length(s); float zar = tex2D(_Maski, s / 3.1 + t * float2(.05, -.04)).g + tex2D(_Maski, s / 1.7 - t * float2(.07, .03)).g, kat = atan2(s.y, s.x);
                c += float3(1.0, .52, .16) * (1.25 * exp(-r * .75) * (1 + .22 * sin(kat * 7 + t * 1.7) * sin(kat * 4 - t * 1.1)) + .012 * exp(-r * .20)); c = lerp(c, float3(1.9, 1.02, .34) * (.72 + .38 * zar), saturate((1.75 - r) * 9));       // słońce w środku układu, promienie tańczą
                c = Planeta(c, g, k, Orbita(12.0, 54, .62, t), 1.45, 2.6, 4, .10, t);
                c = Planeta(c, g, k, Orbita(9.4, 38, .17, t), 2.05, 2.2, 1, .11, t);
                c = Planeta(c, g, k, Orbita(6.9, 27, .80, t), 1.95, 1.8, 0, .13, t);
                float2 zi = Orbita(4.8, 19, .40, t); c = Planeta(c, g, k, zi, 1.10, 1.5, 2, .12, t); c = Planeta(c, g, k, zi + Orbita(1.75, 5, .1, t), .30, 1.4, 4, .0, t);          // Ziemia z księżycem
                c = Planeta(c, g, k, Orbita(3.1, 12, .05, t), .62, 1.3, 3, .13, t);
                // kometa na długiej orbicie: ogon zawsze od słońca
                float a = 6.2832 * t / 23; float2 o = float2(cos(a) * 11 - 3, sin(a) * 5.4), kr = normalize(o), d = g + k * 2.0 - o; float wz = dot(d, kr), bok = abs(dot(d, float2(-kr.y, kr.x)));
                return c + float3(.45, .85, 1.2) * (step(0, wz) * exp(-max(0, wz) * .42) * exp(-bok * bok * 9 / (.25 + max(0, wz) * .5)) * .9 + 3.2 * exp(-dot(d, d) * 16));
            }
            // OBRAZ-KOSMOS (koniec)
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
