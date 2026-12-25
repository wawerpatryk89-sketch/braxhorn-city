// ŻYWY EKRAN STARTOWY (właściciel 26.12.2026: „ożywić interfejs”, „słońce zachodzi, jak się ładuje”, koniec ma „płynnie przygasać”, bez napisów i bez błysku).
// Przebieg 0: tlo.jpg z ruchem: morze, chmury, oddech Braxa i Nyxy, włosy, światła miasta, puls logo, iskry.
// Przebiegi 1 i 2: LOT, czyli koniec wczytywania: kamera wlatuje między Braxem a Nyxą w nocne miasto (1 = plany z głębią, 2 = rozmycie ruchu).
// Przebiegi 3, 4, 5: ROZPAD: całe miasto rozsypuje się na cząsteczki (960 x 540 sztuk), a zza nich wyłania się gra (3 = to, co się jeszcze trzyma, 4 = cząsteczki, 5 = oddanie z przezroczystością).
// _Zachod 0-1 = postęp wczytywania (słońce schodzi, potem noc i księżyc), _Lot = droga kamery, _Ped = prędkość, _Blysk 0-1 = przygasanie, _Bas = muzyka.
// maska.png (liniowa): R postacie, G niebo, B morze, A włosy (prawa strona) i logo (środek). miasto.jpg: to samo miasto bez postaci i logo, miasto_maska.png: G niebo, B morze.
Shader "Hidden/BRAX/ZywyEkran"
{
    Properties { _MainTex ("Obraz", 2D) = "black" {} _Maska ("Maska", 2D) = "black" {} _Miasto ("Miasto bez postaci", 2D) = "black" {} _MiastoMaska ("Maska miasta", 2D) = "black" {} }
    CGINCLUDE
            #include "UnityCG.cginc"
            #define STAT static
            sampler2D _MainTex, _Maska, _Miasto, _MiastoMaska; float _Czas, _Zachod, _Blysk, _Bas, _Lod, _Lot, _Ped, _Rozpad; float4 _Siatka; sampler2D _Kadr;
            static float W;
            float3 OBRAZ(float2 p) { return W > .5 ? tex2Dlod(_Miasto, float4(p.x, 1. - p.y, 0., max(0., _Lod - .58))).rgb : tex2Dlod(_MainTex, float4(p.x, 1. - p.y, 0., _Lod)).rgb; }
            float3 OTOCZENIE(float2 p) { return W > .5 ? tex2Dlod(_Miasto, float4(p.x, 1. - p.y, 0., 4.4)).rgb : tex2Dlod(_MainTex, float4(p.x, 1. - p.y, 0., 5.)).rgb; }
            float4 MASKA(float2 p) { if (W > .5) { float4 a = tex2Dlod(_MiastoMaska, float4(p.x, 1. - p.y, 0., 0.)); return float4(0., a.g, a.b, 0.); } return tex2Dlod(_Maska, float4(p.x, 1. - p.y, 0., 0.)); }
            float4 PIERWSZY(float2 p) { return tex2Dlod(_MainTex, float4(p.x, 1. - p.y, 0., 0.)); }
            // p: x 0..1 w prawo, y 0..1 w dół (jak w obrazie). Obraz w przestrzeni liniowej.
            float sq(float x) { return x * x; }
            float hash1(float2 a) { float3 q = frac(float3(a.x, a.y, a.x) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float szum(float2 a) { float2 i = floor(a), f = frac(a); f = f * f * (3. - 2. * f); return lerp(lerp(hash1(i), hash1(i + float2(1., 0.)), f.x), lerp(hash1(i + float2(0., 1.)), hash1(i + float2(1., 1.)), f.x), f.y); }
            float gau(float2 d, float2 r) { d /= r; return exp(-dot(d, d)); }
            float2 oddech(float2 p, float2 c, float2 r, float s) { float g = gau(p - c, r); return float2((p.x - c.x) * -.010 * s, .0034 * s - (p.y - c.y) * .006 * s) * g; }

            static float gFig, gSw;   // W = 1: czysta płyta miasta bez postaci i logo; gFig, gSw: co wyszło w tym punkcie (postać, świecenie logo)
            float3 Zywy(float2 p)
            {
                const float X = .5117; float T = _Czas; float Zc = _Zachod, N = smoothstep(.66, .99, Zc), L = saturate(_Lot * 9.);
                // słońce: startuje wysoko między Braxem a logo, schodzi za horyzont, przy ziemi rośnie i czerwienieje; potem wschodzi księżyc
                float zd = saturate(Zc / .86); float2 sp = float2(.3300 - .0060 * zd, lerp(.0700, .2620, zd)); float sR = lerp(.0400, .0600, zd), swiat = 1. - smoothstep(.76, .94, Zc); float3 sK = lerp(float3(1., .66, .28), float3(1., .24, .05), smoothstep(.10, .92, zd));
                // kamera: bardzo wolny najazd
                float z = .986 + .012 * cos(T * .055); p = float2(X, .46) + (p - float2(X, .46)) * z;
                float2 p0 = p; float4 m0 = MASKA(p);
                // oddech obojga, włosy na wietrze, ciepłe drganie powietrza nad miastem
                float b1 = sin(T * 1.05), b2 = sin(T * 1.22 + 1.7); b1 = b1 * .8 + .2 * sin(T * .43); b2 = b2 * .85 + .15 * sin(T * .39);
                p += oddech(p0, float2(.15, .52), float2(.17, .30), b1) + oddech(p0, float2(.815, .54), float2(.13, .27), b2);
                p += float2(sin(T * .31), sin(T * .27 + 1.)) * float2(.0011, .0007) * (gau(p0 - float2(.20, .22), float2(.10, .15)) - gau(p0 - float2(.80, .25), float2(.08, .16)));
                float wl = p0.x > .7 ? m0.a : 0., por = .65 + .55 * szum(float2(T * .35, 3.));
                p += wl * por * float2(.0062 * sin(p0.y * 19. - T * 1.55 + p0.x * 14.) + .0024 * sin(p0.y * 47. - T * 2.6 + p0.x * 60.), .0018 * sin(p0.x * 55. - T * 1.3));
                // morze: im bliżej, tym większe fale
                float bl = saturate((p0.y - .212) / .30); float2 fl = float2(szum(float2(p0.x * 46. - T * .25, p0.y * 520. / (.35 + 2.2 * bl) - T * 1.5)), szum(float2(p0.x * 90. + T * .3, p0.y * 700. / (.35 + 2.2 * bl) + T * 1.1))) - .5;
                p += m0.b * fl * float2(.0052, .0030) * (.25 + bl);
                float3 c;
                if (m0.g > .02)
                {
                    // chmury płyną (dwie fazy, bez skoku), słońce chowa się za horyzontem
                            float f1 = frac(T / 34.), f2 = frac(T / 34. + .5), w = abs(f1 * 2. - 1.); float2 v = float2(.024, .0015) * smoothstep(.012, .045, abs(p0.x - X));
                    float2 a1 = p + v * (f1 - .5), a2 = p + v * (f2 - .5); float n1 = MASKA(a1).g, n2 = MASKA(a2).g;
                    float3 st = OBRAZ(p); c = lerp(lerp(st, OBRAZ(a1), n1), lerp(st, OBRAZ(a2), n2), w); c = lerp(OBRAZ(p), c, m0.g);
                }
                else c = OBRAZ(p);
                float4 m = MASKA(p); float fig = m.r, niebo = m.g * (1. - fig), morze = m.b * (1. - fig), logo = p.x < .7 ? m.a : 0.;
                float miasto = saturate(1. - fig - niebo - morze - logo);
                float zielen = saturate((c.g - max(c.r, c.b) * 1.15) * 5.); float srodek = exp(-pow(abs(p.x - X) * 5.2, 4.)); zielen *= srodek * (1. - W); float swieci = saturate(logo + zielen);
                float mx = max(c.r, max(c.g, c.b)), lum = dot(c, float3(.25, .6, .15));

                // ---- słońce ----
                float2 sd = (p0 - sp) * float2(1.7778, 1.); sd.y *= 1. + .12 * smoothstep(.6, 1., zd); float sod = length(sd); float smugi = .72 + .28 * smoothstep(.30, .62, szum(float2(p0.x * 16. + T * .012, p0.y * 120.))); smugi = lerp(1., smugi, smoothstep(.35, .9, zd));
                float tar = 1. - smoothstep(sR - .0022, sR + .0012, sod); float brz = 1. - .28 * sq(saturate(sod / sR));
                float3 zar = sK * (exp(-max(0., sod - sR) * 26.) * .34 + exp(-sod * 5.4) * .30 + exp(-abs(p0.y - .20) * 24.) * exp(-abs(p0.x - sp.x) * 3.2) * .22 * zd) * swiat;
                float3 cd = lerp(c * lerp(float3(.92, .84, .80), float3(.66, .42, .42), smoothstep(.15, .85, zd)), c, 1. - swiat);
                float3 noc = lerp(c, cd + zar * (1. - .55 * cd), niebo); noc = lerp(noc, lerp(float3(1.9, 1.35, .74), float3(1.75, .62, .115), smoothstep(.05, .85, zd)) * brz * smugi, tar * niebo * saturate(swiat * 3.));
                // poświata słońca na mgle nad zatoką, na wodzie i na krawędziach postaci
                noc += zar * (1. - niebo) * (1. - fig) * (1. - logo) * .30 * smoothstep(.62, .16, p0.y); noc += fig * saturate((lum - .010) * 7.) * exp(-abs(p0.x - .285) * 13.) * smoothstep(.70, .12, p0.y) * sK * lum * 1.6 * swiat;
                float3 nb = lum * float3(.16, .22, .50) + float3(.0020, .0040, .0130) * (1.2 - p0.y * 2.); 
                float2 gk = p0 * float2(230., 130.); float2 id = floor(gk); float h = hash1(id + 7.), h2 = hash1(id + 91.); float2 sr = float2(.25 + .5 * hash1(id + 13.), .25 + .5 * hash1(id + 29.));
                float gw = step(.90, h) * exp(-dot(frac(gk) - sr, frac(gk) - sr) * 85.) * (.25 + 1.6 * pow(h2, 6.)) * (.65 + .35 * sin(T * (1. + 3. * h2) + h * 60.)); gw *= smoothstep(.55, 1., N) * smoothstep(.20, .06, p0.y) * saturate(1. - lum * 5.);
                nb += gw * float3(.75, .85, 1.);
                // księżyc wschodzi nad miastem
                float ks = smoothstep(.70, 1., Zc); float2 kp = float2(.6720, lerp(.185, .078, ks)); float2 kd = (p0 - kp) * float2(1.7778, 1.); float kr = length(kd); float kt = 1. - smoothstep(.0215, .0232, kr); float kpl = .80 + .20 * szum(kd * 120. + 5.) - .16 * smoothstep(.45, .75, szum(kd * 62. + 1.7)); float kp1 = smoothstep(.74, .90, Zc);
                nb += (exp(-kr * 26.) * .10 + exp(-kr * 7.) * .035) * float3(.62, .76, 1.); nb = lerp(nb, float3(.80, .86, .94) * kpl, kt * kp1);
                noc = lerp(noc, nb, niebo * N);
                float isk = pow(szum(float2(p0.x * 260. + T * .5, p0.y * 900. / (.4 + 2. * bl) - T * 2.2)), 9.);
                float slad = exp(-sq((p0.x - sp.x) / (.016 + .050 * bl))) * smoothstep(.56, .24, p0.y) * swiat * smoothstep(-.1, .6, zd + .25); float slk = exp(-sq((p0.x - .30) / .10)) * smoothstep(.55, .24, p0.y) * N;
                float3 mr = lum * float3(.10, .21, .40) + float3(.0010, .0035, .0080) + isk * .10 * float3(.25, .55, .75); noc = lerp(noc, mr, morze * N); noc += morze * slad * (.10 + isk * 2.6 + .35 * szum(float2(p0.x * 60., p0.y * 420. / (.35 + 2.2 * bl) - T * 1.4))) * sK * lerp(1.1, 2.6, smoothstep(.1, .8, zd)); noc += morze * slk * isk * float3(.40, .52, .70) * .9;
                noc += morze * isk * .05 * (1. - N) * c;
                // miasto: tło ciemnieje, światła rosną i migoczą
                float3 ot = OTOCZENIE(p); float omx = max(ot.r, max(ot.g, ot.b)); float sw = saturate((mx - omx * 1.22 - .012) * 5.); float2 k = floor(p0 * float2(210., 118.)); float hk = hash1(k), hm = hash1(k + 41.);
                float mig = 1. + (.30 * sin(T * (.6 + 3.2 * hk) + hk * 50.) + .35 * (hm > .93 ? sin(T * 7. * hk + hm * 9.) : 0.)) * smoothstep(.05, .30, mx);
                float3 ms = lerp(c, lerp(c, float3(lum, lum, lum), .55) * float3(.17, .22, .40), N) + c * sw * mig * lerp(.20, 3.4, N);
                noc = lerp(noc, ms, miasto * (1. - swieci));
                // postacie: pomarańczowe światło zachodu odchodzi, zostaje chłodna noc i zieleń logo
                float3 fg = lum * float3(.30, .42, .66) * .95 + c * float3(.12, .22, .22) + saturate(c.g - max(c.r, c.b)) * float3(.2, 1., .3) * 1.1; float rm = saturate((lum - .015) * 9.) * exp(-abs(abs(p0.x - X) - .24) * 9.); fg += rm * lum * float3(.05, .85, .28) * .8;
                noc = lerp(noc, lerp(c, fg, N * .86), fig);

                // ---- logo i promień: puls w rytm muzyki ----
                float pul = .5 + .5 * sin(T * 1.9); float moc = 1. + .16 * pul + .55 * _Bas; float3 lg = c * moc; float bieg = exp(-sq((frac(T * .16) * 1.5 - .25 - p0.y) * 9.)); lg += c * zielen * bieg * 1.6;
                float2 lp = p0 - float2(X, .455); float polysk = exp(-sq((lp.x + lp.y * .45 - (frac(T / 7.5) * 1.9 - .75)) * 26.)); lg += logo * polysk * lum * 1.1;
                noc = lerp(noc, lg, swieci);
                // oczy: czasem mocniejszy błysk, a tuż przed odlotem kamery rozpalają się na dobre
                float oko = .10 * (.5 + .5 * sin(T * .8)) + smoothstep(.93, 1., sin(T * .62)) * .9 + L * 1.9;
                float2 as = float2(1.7778, 1.); float2 e1 = (p - float2(.2478, .2872)) * as, e2 = (p - float2(.7712, .3088)) * as;
                e1.y += e1.x * .35; e2.y -= e2.x * .35; e1.y *= 1.7; e2.y *= 1.7; float o1 = exp(-dot(e1, e1) * 42000.) + .06 * exp(-dot(e1, e1) * 3400.), o2 = exp(-dot(e2, e2) * 42000.) + .06 * exp(-dot(e2, e2) * 3400.); noc += (o1 + o2) * oko * float3(.10, 1., .20) * .9 * (1. - W);
                // iskry unoszą się wokół logo
                for (int i = 0; i < 3; i++)
                {
                    float s = 15. + 9. * float(i); float2 q = p0 * float2(1.7778, 1.) * s + float2(.35 * sin(T * .5 + p0.y * 7. + float(i)), T * (.42 + .16 * float(i))); float2 qi = floor(q); float r = hash1(qi + float(i) * 57.); float2 qs = float2(.2 + .6 * hash1(qi + 3.1), .2 + .6 * hash1(qi + 8.7));
                    float d = dot(frac(q) - qs, frac(q) - qs); float zy = .5 + .5 * sin(T * (1.5 + 2. * r) + r * 40.); float gdzie = exp(-pow(abs(p0.x - X) * 4.4, 2.)) * smoothstep(1.02, .75, p0.y) * smoothstep(.02, .22, p0.y);
                    noc += step(.90, r) * exp(-d * (2600. - 500. * float(i)) * (.6 + r)) * zy * gdzie * lerp(float3(.25, 1., .38), float3(1., .72, .28), step(.93, r)) * 1.25 * (1. - W) * (1. - L);
                }
                gFig = fig; gSw = swieci; return noc;
            }

            // ---- LOT: kamera rusza między Braxem a Nyxą w nocne miasto. Trzy plany z osobną głębią: miasto (czysta płyta bez postaci), logo, postacie; do tego światła miasta mijane po drodze.
            float4 Lec(float2 p)
            {
                float d = _Lot; const float2 C = float2(.5117, .245); float2 q = p - C; W = 0.;
                if (d <= .0001) return float4(Zywy(p), 0.);
                // przechył jak w locie dronem i drgnięcie, gdy kamera mija postacie, a logo pęka
                float kat = -.155 * smoothstep(.06, .75, d) + .010 * sin(d * 46.) * exp(-sq((d - .19) * 11.)); float2 qa = q * float2(1.7778, 1.); qa = float2(qa.x * cos(kat) - qa.y * sin(kat), qa.x * sin(kat) + qa.y * cos(kat)); q = qa * float2(.5625, 1.) + float2(.0045 * sin(d * 97.), .0060 * sin(d * 131. + 1.)) * exp(-sq((d - .19) * 10.));
                float u = saturate(q.y / .75);
                // miasto: im bliżej kamery (niżej), tym szybciej ucieka
                float2 pb = C + q * exp(-d * (.95 + .75 * u)); W = 1.; float3 tlo = Zywy(pb); W = 0.;
                float sr = exp(-pow(abs(pb.x - .5117) * 7.2, 4.)) * (1. - smoothstep(0., .10, d)); if (sr > .004) { float3 st = Zywy(pb); tlo = lerp(tlo, st, sr * (1. - gFig)); }
                tlo *= 1. + .5 * smoothstep(.05, .5, d);
                // mijane światła: 16 warstw głębi, każda nadlatuje, rośnie i przelatuje obok
                float3 sw = float3(0., 0., 0.);
                for (int i = 0; i < 16; i++)
                {
                    float f = frac((float(i) + .5) / 16. - d * 1.15), zz = .10 + 2.6 * f; float2 w = q * float2(1.7778, 1.) * zz * 5. + float2(float(i) * 7.31, float(i) * 3.77); float2 id = floor(w), fr = frac(w); float h = hash1(id + float(i) * 13.), h2 = hash1(id + 31. + float(i));
                    float2 o = fr - (.3 + .4 * float2(hash1(id + 5.), hash1(id + 17.))); float nisko = smoothstep(.00, .16, q.y * zz) * smoothstep(.02, .10, length(q)); float rr = .0022 + .0060 * h2;
                    float g = exp(-dot(o, o) / rr) + .10 * exp(-dot(o, o) / (rr * 9.)); float3 kol = h2 < .55 ? float3(1., .58, .22) : (h2 < .78 ? float3(.20, .85, .95) : (h2 < .92 ? float3(.62, .30, 1.) : float3(.25, 1., .40)));
                    sw += step(.72, h) * g * kol * nisko * smoothstep(1., .75, f) * smoothstep(0., .10, f) * (.45 + 1.1 * (1. - f));
                }
                tlo += sw * smoothstep(.06, .30, d) * .85;
                // logo: rozpala się i rozsypuje w iskry, które lecą na kamerę
                float dl = smoothstep(.0, .40, d); if (dl < 1.)
                {
                    float2 pl = C + q * exp(-d * 2.6); float3 l = Zywy(pl); float al = gSw; float n = .55 * szum(pl * float2(150., 90.)) + .30 * szum(pl * float2(420., 260.)) + .15 * szum(pl * float2(38., 24.)); float pr = dl * 1.25 - .12, trw = smoothstep(pr, pr + .05, n), zar = exp(-abs(n - pr - .02) * 34.) * smoothstep(0., .08, dl);
                    tlo = lerp(tlo, l * (1. + 1.2 * smoothstep(0., .25, dl)), al * trw); tlo += al * zar * float3(.35, 2.6, .60) * (1. - .6 * dl);
                }
                // postacie: najbliżej kamery, rozjeżdżają się na boki
                float a = 0.; float2 pf = C + q * exp(-d * 3.1); float3 fo = Zywy(pf); a = smoothstep(.35, .8, gFig);
                float blask = exp(-pow(abs(d - .10) * 9., 2.)); fo += a * fo * float3(.35, 1.1, .45) * blask * .9; fo *= lerp(1., .45, smoothstep(.15, .5, d));
                return float4(lerp(tlo, fo, a), a);
            }

            // drugi przebieg: rozmycie ruchu od środka lotu, winieta prędkości i płynne przygaszenie (najpierw brzegi, środek na końcu)
            float4 Ped(float2 p)
            {
                const float2 C = float2(.5117, .245); float2 q = p - C; float r = length(q * float2(1.7778, 1.)); float3 s = float3(0., 0., 0.); float wg = 0.; float j = hash1(p * float2(1913., 1077.) + frac(_Czas) * 61.);
                float bl = PIERWSZY(p).a; for (int i = 0; i < 20; i++) { float t = (float(i) + j) / 20.; float4 a = PIERWSZY(C + q * (1. - _Ped * (.15 + .05 * bl) * t)); float w = 1. - .45 * t; s += a.rgb * w; wg += w; }
                s /= wg; float wn = smoothstep(.15, 1.05, r); s *= 1. - _Ped * .45 * wn;
                float g = saturate(_Blysk * 1.6 - (1. - saturate(r * 1.05)) * .6); s *= sq(1. - smoothstep(0., 1., g));
                return float4(s, 1.);
            }

            float4 KADR(float2 p) { return tex2Dlod(_Kadr, float4(p.x, 1. - p.y, 0., 0.)); }
            // ---- ROZPAD: całe miasto rozsypuje się na świecące cząsteczki, a zza nich wyłania się gra. _Rozpad = sekundy od początku rozpadu.
            float KiedyPusci(float2 h)
            {
                float r = length((h - float2(.5117, .245)) * float2(1.7778, 1.)); float a = hash1(floor(h * _Siatka.xy) + 3.); return .42 * smoothstep(0., 1.10, r) + .34 * szum(h * float2(17., 9.5) + 3.) + .62 * sqrt(a) - .10;
            }
            float2 Wir(float2 a)
            {
                const float e = .12; return float2(szum(a + float2(0., e)) - szum(a - float2(0., e)), szum(a - float2(e, 0.)) - szum(a + float2(e, 0.))) / (2. * e);
            }
            // obraz, który jeszcze się trzyma
            float4 Trzyma(float2 p)
            {
                float2 h = (floor(p * _Siatka.xy) + .5) / _Siatka.xy; float ost = KiedyPusci(h) - _Rozpad; float a = 1. - smoothstep(0., .26, -ost); return float4(KADR(p).rgb * a, a);
            }
            // jedna cząsteczka: nr -> miejsce, rozmiar, kolor. rog: -1..1
            void Czastka(float nr, float2 rog, out float2 p, out float4 kol)
            {
                float2 id = float2(fmod(nr, _Siatka.x), floor(nr / _Siatka.x)); float2 h = (id + .5) / _Siatka.xy; float wiek = _Rozpad - KiedyPusci(h); float h1 = hash1(id + 11.), h2 = hash1(id + 47.), h3 = hash1(id + 83.); float zycie = .75 + 1.15 * h1 * h1 + .35 * h2;
                p = float2(-9., -9.); kol = float4(0., 0., 0., 0.); if (wiek <= 0. || wiek >= zycie) return; float w = wiek / zycie;
                const float2 C = float2(.5117, .245); float2 q = (h - C) * float2(1.7778, 1.); float gl = .25 + 1.7 * h2 * h2;
                // lecą obok kamery, każda na swojej głębokości, i zawirowują jak pył w podmuchu
                float2 m = q * exp(gl * wiek * 1.15); float roz = wiek * wiek / (wiek + .30);
                m += (Wir(q * 2.6 + float2(_Czas * .10, 7.)) * .090 + Wir(q * 8.5 + float2(3., _Czas * .22)) * .034) * roz * 2.; m += (float2(h3, hash1(id + 131.)) - .5) * .14 * roz; m.y -= .050 * roz * h1;
                float duza = step(.982, h3); float rozm = (1. / _Siatka.y) * lerp(lerp(1.35, .62, smoothstep(0., .8, w)), 2.2 + 2.6 * h1, duza * smoothstep(0., .15, w)) * (.95 + .45 * gl * wiek);
                // smuga w kierunku lotu
                float2 v = m * gl; float pr = length(v); float2 kier = pr > .001 ? v / pr : float2(1., 0.); float dl = 1. + min(3.2, pr * 2.4) * smoothstep(0., .25, wiek) * (1. - .7 * duza); float2 o = kier * rog.x * rozm * dl + float2(-kier.y, kier.x) * rog.y * rozm; p = C + (m + o) * float2(.5625, 1.);
                float3 c = KADR(h).rgb; float l = max(c.r, max(c.g, c.b)); float h4 = hash1(id + 171.); float3 zar = h4 < .58 ? float3(1., .58, .24) : (h4 < .78 ? float3(.25, .80, 1.) : (h4 < .90 ? float3(.66, .34, 1.) : float3(.30, 1., .42)));
                float odp = smoothstep(0., .22, wiek); c = c * (1. + odp * 1.5) + odp * zar * (step(.88, h2) * (.16 + .8 * l) + duza * .30); c *= 1. - odp * .25 * (1. - sin(_Czas * (6. + 9. * h1) + h2 * 40.));
                float g = 1. - smoothstep(.40, 1., w); kol = float4(c * g, g * lerp(lerp(1., .55, odp), .20, duza) * lerp(1., smoothstep(0., .08, l), odp));
            }

            float4 fragEkran(v2f_img i) : SV_Target { W = 0.; return float4(saturate(Zywy(float2(i.uv.x, 1. - i.uv.y))) * sq(1. - _Blysk), 1.); }
            float4 fragLot(v2f_img i) : SV_Target { W = 0.; return Lec(float2(i.uv.x, 1. - i.uv.y)); }
            float4 fragPed(v2f_img i) : SV_Target { W = 0.; return float4(saturate(Ped(float2(i.uv.x, 1. - i.uv.y)).rgb), 1.); }
            float4 fragTrzyma(v2f_img i) : SV_Target { return Trzyma(float2(i.uv.x, 1. - i.uv.y)); }
            float4 fragOddaj(v2f_img i) : SV_Target { float4 a = tex2Dlod(_MainTex, float4(i.uv, 0., 0.)); return float4(saturate(a.rgb / max(a.a, .001)), saturate(a.a)); }
            struct v2c { float4 pos : SV_POSITION; float2 rog : TEXCOORD0; nointerpolation float4 kol : COLOR0; };
            v2c vertPyl(uint nr : SV_VertexID)
            {
                static const float2 R[6] = { float2(-1., -1.), float2(1., -1.), float2(-1., 1.), float2(-1., 1.), float2(1., -1.), float2(1., 1.) };
                v2c o; float2 p; float2 r = R[nr % 6]; Czastka((float)(nr / 6), r, p, o.kol); o.rog = r; o.pos = float4(p.x * 2. - 1., 1. - p.y * 2., .5, 1.);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y;
                #endif
                return o;
            }
            float4 fragPyl(v2c i) : SV_Target { float d = dot(i.rog, i.rog); clip(1. - d); float a = exp(-d * 2.2) * (1. - d * d); return i.kol * a; }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragEkran
            #pragma target 4.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragLot
            #pragma target 4.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragPed
            #pragma target 4.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragTrzyma
            #pragma target 4.0
            ENDCG }
        Pass { Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vertPyl
            #pragma fragment fragPyl
            #pragma target 4.5
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragOddaj
            #pragma target 4.0
            ENDCG }
    }
}
