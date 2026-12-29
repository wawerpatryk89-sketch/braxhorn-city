// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
// BRAXHORN MIASTO MISTRZÓW — morze przy plaży (właściciel 23.11 19:12, zdjęcia plaży z GTA: "chcę taki piasek i fale na
// morzu i woda jak prawdziwa"; 19:27 "fale niech się wylewają na plażę jak normalnie").
// Wszystko z pola brzegu (BraxChampionsMorzeBrzeg, tekstura RGHalf): R = odległość od linii wody (+ nad morzem, - nad
// piaskiem), G = wysokość dna (piasek tam, gdzie jest; dalej spadek plaży, coraz głębiej).
// - fale idą do brzegu wzdłuż linii wody (co 20 j., co 7 s), łamią się w pianę w strefie przyboju (do ~50 j. od brzegu),
//   każda inaczej i w kawałkach; za grzbietem piana rozpada się w koronkę; przy brzegu przechodzi w spieniony wał;
// - fala wbiega na piasek: woda przy brzegu podnosi się do 0,27 j. i opada (wierzchołki morza i płycizny nad mokrym
//   piaskiem), linia wody sama przesuwa się po plaży o ok. 10 j.; na czele biała, poszarpana warga piany;
// - woda jest przezroczysta: przez płyciznę widać piasek dna (z załamaniem i światłem tańczącym po dnie), z głębokością
//   czerwień ginie - turkus, potem błękit, daleko granat; płytka woda nad piaskiem ma kolor piasku, więc linia wody nie
//   migocze (zasada 16.11);
// - powierzchnia: niebo z sondy odbicia (Fresnel), słońce na zmarszczkach (zmarszczki drobniejsze od piksela gasną).
// Jeden przebieg, nieprzezroczyste (bez sortowania, bez przezroczystości), mgła jak reszta świata.
// To samo morze wokół wyspy z willą (23.11, BraxChampionsWyspaMorze): jej własne pole brzegu, fale ze wszystkich stron.
// Kołysanie otwartej wody gaśnie przy brzegu prostokąta pola: tam morze tego pola styka się z płaskim dalekim morzem
// (BraxChampionsHorizon) krawędź w krawędź, bez schodka.
// 24.11 morze przy prywatnej plaży willi nad morzem (BraxChampionsNabrzezeMorze): jego pole kończy się po obu bokach na
// brzegu dalekiego lądu, więc przybój i wbieganie gasną w pasie _Boki przy bokach x pola (0 = bez: plaża, wyspa).
// 30.11 (właściciel: "co można jeszcze przy morzu, przy tej wodzie w morzu polepszyć"): w wodzie odbija się prawdziwe
// niebo regionu (panorama skyboxa, ostre chmury blisko), sześć fal wiatru o różnych kierunkach i długościach zamiast trzech
// (koniec regularnej kratki błysków, jak w basenach), a z odległością morze staje się matowe tak jak prawdziwe: fale
// drobniejsze od piksela znikają, więc ich szorstkość przechodzi w rozmyte odbicie nieba i szeroką, srebrną drogę słońca
// (zamiast płaskiego lustra z jedną kropką słońca).
// 5.12 (właściciel po APK 88: "woda, fale są w kwadraty, jak te fale na plażę wlatują"): poziom wody przy brzegu (wbieganie)
// liczony dla każdego piksela, nie z rogów trójkątów (czoło fali ma 2 j., rogi siatki były co 3 j. - kwadraty i trójkąty);
// płycizna (_PLYCIZNA, BraxChampionsPlaza.WodaWbiegania: gęsta siatka nad całym zasięgiem wbiegania) stoi rogami na
// najwyższej wodzie w swojej kratce i odcina wodę piksel po pikselu tam, gdzie piasek jest wyżej niż fala - brzeg wody
// i warga piany idą za falą.
Shader "Braxhorn/ChampionsMorze"
{
    Properties
    {
        _Brzeg ("Brzeg: odległość od linii wody, dno (RGHalf)", 2D) = "black" {}
        _BrzegRect ("Brzeg: x0, z0, 1/szer., 1/dł. (j.)", Vector) = (0,0,1,1)
        _Poziom ("Poziom morza (y)", Float) = -2.589
        _Szum ("Szum: koronka (R), gładki (G), płaty (B)", 2D) = "gray" {}
        _Dno ("Dno: mokry piasek", 2D) = "gray" {}
        _DnoTint ("Dno: mnożnik (liniowo)", Vector) = (3,3.3,4,1)
        _DnoKafel ("Dno: j. na kafel", Float) = 2.589
        _Plytka ("Płycizna (liniowo)", Vector) = (.22,.74,.62,1)
        _Srednia ("Średnia głębia (liniowo)", Vector) = (.04,.46,.46,1)
        _Gleboka ("Głębia (liniowo)", Vector) = (.02,.16,.27,1)
        _Pochlanianie ("Pochłanianie na j. głębi (RGB)", Vector) = (1.7,.38,.34,0)
        _Metnosc ("Mętność na j. głębi", Float) = .9
        _Odbicie ("Odbicie nieba", Range(0,1)) = .55
        _Fala ("Fala: długość, okres, wbieganie, zasięg wbiegania", Vector) = (20,7,.27,22)
        _Przyboj ("Przybój: od, do (j. od brzegu)", Vector) = (52,36,0,0)
        _WzdluzZ ("Fale różne wzdłuż z (wyspa: brzeg z każdej strony)", Float) = 0
        _Boki ("Przybój gaśnie przy bokach x pola (j.; 0 = bez)", Float) = 0
        _Krata ("Płycizna: krok jej siatki (j.; 0 = morze)", Float) = 0
        _SkyHorizon ("Niebo przy horyzoncie bez sondy", Color) = (0.62,0.70,0.78,1)
        _SkyZenith ("Niebo w zenicie bez sondy", Color) = (0.36,0.52,0.72,1)
        _SkyPanorama ("Niebo: panorama regionu (szer.-dł., HDR, jak skybox)", 2D) = "black" {}
        _SkyRotation ("Niebo: obrót panoramy (stopnie, jak skybox)", Float) = 0
        _SkyExposure ("Niebo: ekspozycja (jak skybox)", Float) = 1
        _HasSky ("1: odbijaj panoramę", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "IgnoreProjector"="True" }
        LOD 150
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Off      // (2.12) seen from below too: the sheet's underside (VFACE in frag)
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma shader_feature_local _PLYCIZNA
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _Brzeg, _Szum, _Dno;
            float4 _BrzegRect, _DnoTint, _Plytka, _Srednia, _Gleboka, _Pochlanianie, _Fala, _Przyboj;
            float _Poziom, _DnoKafel, _Metnosc, _Odbicie, _WzdluzZ, _Boki, _Krata;
            half4 _SkyHorizon, _SkyZenith;
            sampler2D _SkyPanorama; float _SkyRotation, _SkyExposure, _HasSky;

            #define MM127_ODBICIE
            #include "MM127Doba.cginc"
            #include "BraxSucho.cginc"

            float4 _BraxFaleRect, _BraxOtoczenie, _BraxMorze, _BraxWiatrT;

            // MORZE DOOKOŁA CAŁEJ WYSPY (właściciel 29.12.2026, 00:31–01:43: z góry wygląda sztucznie, „wszędzie, kurwa”, „real”). Te same policzone fale wiatru co przy pomoście (suma 72 fal w trzech wielkościach, Fale.compute) leżą na całym morzu,
            // połysk słońca bierze się z ich rozrzutu, barwa z głębokości i dna, a piana z tego samego rysunku co na plaży: gęsta na załamaniu, dalej rozpada się w koronkę.
            #if defined(SHADER_API_D3D11) || defined(SHADER_API_D3D12) || defined(SHADER_API_VULKAN)
            #define BRAX_FALE72
            Texture2DArray<float4> _BraxZm; Texture2D<float> _BraxPianaT; SamplerState sampler_trilinear_repeat;
            #endif
            float _BraxZmJest;
            #ifdef BRAX_FALE72
            // xy nachylenie, z rozrzut nachyleń (mniejszych od piksela), w wysokość
            float4 Fale72(float2 w, float sila)
            {
                float2 p = w / 1.2944444, q = float2(.81 * p.x - .59 * p.y, .59 * p.x + .81 * p.y); float a = lerp(.55, 2.05, saturate(sila));
                float4 z0 = _BraxZm.Sample(sampler_trilinear_repeat, float3(q / 118. + .17, 0)), z1 = _BraxZm.Sample(sampler_trilinear_repeat, float3(p / 27., 0)), z2 = _BraxZm.Sample(sampler_trilinear_repeat, float3(p.yx * float2(-1, 1) / 7.3 + .3, 1)), z3 = _BraxZm.Sample(sampler_trilinear_repeat, float3(q / 1.9 + .1, 2));
                float2 s0 = float2(.81 * z0.y + .59 * z0.z, -.59 * z0.y + .81 * z0.z), s2 = float2(z2.z, -z2.y), s3 = float2(.81 * z3.y + .59 * z3.z, -.59 * z3.y + .81 * z3.z);
                float a0 = a * .62, a2 = a * .85, a3 = .62 * a; float4 o; o.xy = s0 * a0 + z1.yz * a + s2 * a2 + s3 * a3;
                o.z = max(z0.w - dot(z0.yz, z0.yz), 0) * a0 * a0 + max(z1.w - dot(z1.yz, z1.yz), 0) * a * a + max(z2.w - dot(z2.yz, z2.yz), 0) * a2 * a2 + max(z3.w - dot(z3.yz, z3.yz), 0) * a3 * a3; o.w = z0.x * a0 * 4.4 + z1.x * a; return o;
            }
            // pokrycie pianą F (0..1,2) → rysunek piany: próg z obrazu, dwie wielkości
            float Koronka(float2 w, float F, float2 pl)
            {
                float2 p = w / 1.2944444 + pl; float t1 = _BraxPianaT.Sample(sampler_trilinear_repeat, p / 5.1), t2 = _BraxPianaT.Sample(sampler_trilinear_repeat, p.yx * float2(1, -1) / 2.1 + .37), t3 = _BraxPianaT.Sample(sampler_trilinear_repeat, p / 17. + .61); float sz = .15 + .10 * saturate(fwidth(p.x) * 6.);
                float c = smoothstep(t1 - sz, t1 + sz, F * 1.02 - .03), d = smoothstep(t2 - sz, t2 + sz, F * 1.05 - .02); return saturate(c * (.35 + .75 * d)) * smoothstep(.02, .16, F) * lerp(.72, 1.1, smoothstep(.25, .7, t3));
            }
            #endif

            // LAGUNA NA WYSPIE (zdjęcie właściciela 28.12.2026, 17:32): woda osłonięta, stoi jak lustro, bez fal i piany; odbijają się w niej drzewa, łodzie i pomost
            float Laguna(float2 w)
            {
                if (_BraxWyspa.x < .5) return 0; float2 q = (w - float2(700, -6500)) / 1.2944444; float2 a = smoothstep(float2(-560, 165), float2(-535, 185), q) * (1 - smoothstep(float2(-150, 384), float2(-130, 400), q)); return a.x * a.y;
            }
            sampler2D_float _CameraDepthTexture; sampler2D _BraxPoprz; float4x4 _BraxPoprzVP; float _BraxPoprzJest;      // obraz poprzedniej klatki: z niego bierze się odbicie
            float4 Odbij(float3 ws, float3 r, float2 piksel)
            {
                float szum = frac(52.9829189 * frac(dot(piksel + frac(_Time.y * .9375) * 64 * 5.588238, float2(.06711056, .00583715)))), t = .25 + szum * .35, tp = 0; float2 traf = 0; float jest = 0; float3 h = ws;
                [loop] for (int i = 0; i < 26; i++)
                {
                    float3 p = ws + r * t; float4 c = mul(UNITY_MATRIX_VP, float4(p, 1)); if (c.w < .1) break; float2 uv = c.xy / c.w * float2(.5, -.5) + .5; if (any(uv < .002) || any(uv > .998)) break;
                    float z = LinearEyeDepth(tex2Dlod(_CameraDepthTexture, float4(uv, 0, 0)).r), dz = c.w - z;
                    if (dz > 0 && dz < .8 + (t - tp) * 1.6)
                    {
                        float a = tp, b = t; for (int k = 0; k < 4; k++) { float m = (a + b) * .5; float4 e = mul(UNITY_MATRIX_VP, float4(ws + r * m, 1)); float2 ue = e.xy / e.w * float2(.5, -.5) + .5; if (e.w > LinearEyeDepth(tex2Dlod(_CameraDepthTexture, float4(ue, 0, 0)).r)) b = m; else a = m; }
                        h = ws + r * b; jest = 1; break;
                    }
                    tp = t; t = t * 1.22 + .22;
                }
                if (jest < .5) return 0; float4 q = mul(_BraxPoprzVP, float4(h, 1)); if (q.w < .1) return 0; traf = q.xy / q.w * float2(.5, -.5) + .5; float2 kr = min(traf, 1 - traf); float w = smoothstep(0, .07, min(kr.x, kr.y)); return float4(min(tex2Dlod(_BraxPoprz, float4(traf, 0, 0)).rgb, 6), w);
            }

            struct appdata { float4 vertex : POSITION; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float run : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            // the field: distance to the waterline and the bed; outside the field's rectangle (the far sea round the
            // region) the distance grows on by the way out, so the open sea is deep there
            float2 Pole(float2 w, float lod)
            {
                float2 uv = (w - _BrzegRect.xy) * _BrzegRect.zw;
                float2 f = tex2Dlod(_Brzeg, float4(uv, 0, lod)).rg;
                float2 out2 = max(abs(uv - .5) - .5, 0) / _BrzegRect.zw;
                f.x += max(out2.x, out2.y);
                return f;
            }
            float Wzdluz(float x) { return sin(x * .0131) * .35 + sin(x * .0047 + 1.7) * .55; }
            // each wave different along the shore: the beach runs along x; an island's shore runs every way
            float Faza(float2 w) { return Wzdluz(w.x) + _WzdluzZ * Wzdluz(w.y * 1.13 + 77); }
            // how far inside the field's rectangle (world units, negative outside): the open water's swell dies out at its
            // rim, so where this sea meets the flat far sea (or the island's water the far sea) the edge stays flat
            float Rant(float2 w)
            {
                float2 uv = (w - _BrzegRect.xy) * _BrzegRect.zw;
                float2 r = min(uv, 1 - uv) / _BrzegRect.zw;
                return smoothstep(9, 60, min(r.x, r.y));
            }
            // the surf and the run-up die out toward the field's two x sides over _Boki units (a shore field that ends on
            // land either side: the seafront villa's); 1 everywhere when _Boki is 0
            float Boki(float2 w)
            {
                float u = (w.x - _BrzegRect.x) * _BrzegRect.z;
                return _Boki > 0 ? smoothstep(0, _Boki, min(u, 1 - u) / _BrzegRect.z) : 1;
            }
            // the run-up at a point (0..1 of _Fala.z over the sea): the water at the shore rises fast after a wave comes in
            // and drains slowly; full over the sand (the sand's height stops it), fading out to the open sea
            float Wbieg(float d, float2 w)
            {
                float p = frac(d / _Fala.x + _Time.y / _Fala.y + Faza(w));
                float run = smoothstep(0, .10, p) * (1 - smoothstep(.10, .80, p));
                return run * (1 - smoothstep(0, _Fala.w, d)) * Boki(w) * (1 - .97 * Laguna(w));
            }

            v2f vert(appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float d = Pole(w.xz, 0).x;
                float run = Wbieg(d, w.xz);
                #ifdef _PLYCIZNA
                // the shallows' corners at the highest water within one cell of them (the pixels cut the water off below),
                // 1.5 cm over it (the islands' own 2 m water, _Krata 0, only cut: its rim meets the far sea edge to edge)
                run = max(run, max(Wbieg(d - _Krata, w.xz), Wbieg(d + _Krata, w.xz)));
                w.y += _Krata > 0 ? .015 : 0;
                #endif
                float swell = (sin(dot(w.xz, float2(.034, .021)) - _Time.y * .65) * .06
                             + sin(dot(w.xz, float2(-.013, .041)) - _Time.y * .92) * .04) * smoothstep(15, 60, d) * Rant(w.xz) * lerp(.7, 3.2, saturate(_BraxMorze.x));
                if (_BraxWyspa.x > .5 && _BraxFaleRect.z > 0) { float2 fq = float2(w.x - _BraxFaleRect.x, _BraxFaleRect.y - w.z) * _BraxFaleRect.zw, fr = smoothstep(.02, .12, fq) * (1 - smoothstep(.88, .98, fq)); float wsr = fr.x * fr.y; swell = swell * (1 - .8 * wsr) - .85 * wsr * smoothstep(8, 30, d); }      // pod wodą z plaży otwarte morze leży trochę niżej, inaczej jego fale wychodziły ciemnymi plamami o ostrych brzegach (29.12.2026)
                w.y += _Fala.z * run + swell;
                o.world = w;
                o.run = run;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            // the sky in direction r: the region's panorama (as Skybox/Panoramic: turned, exposed), blurred by lod (the
            // rough far sea); without it the reflection probe or a gradient
            half3 Niebo(float3 r, float lod)
            {
                if (_HasSky > .5)
                {
                    float3 rd = normalize(r); rd.y = max(rd.y, .02);
                    float sa, ca; sincos(radians(_SkyRotation - _MM127Faza), sa, ca);
                    float3 rr = float3(ca * rd.x - sa * rd.z, rd.y, sa * rd.x + ca * rd.z);
                    float2 pano = float2(.5 - atan2(rr.z, rr.x) * (.5 / UNITY_PI), 1 - acos(clamp(rr.y, -1, 1)) / UNITY_PI);
                    if (_MM127Slonce.w > .5) return MM127Odbicie(rd,rr,pano,lod,8);
                    return min(tex2Dlod(_SkyPanorama, float4(pano, 0, lod)).rgb * _SkyExposure, 8);
                }
                half4 enc = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, r, 2.5);
                half3 probe = DecodeHDR(enc, unity_SpecCube0_HDR);
                half3 grad = lerp(_SkyHorizon.rgb, _SkyZenith.rgb, saturate(r.y));
                half ok = step(0.0001h, dot(probe, half3(.2126h, .7152h, .0722h)));
                return lerp(grad, probe, ok);
            }

            half4 frag(v2f i, float facing : VFACE) : SV_Target
            {
                // full precision for world positions, time and derivatives on GLES3
                float2 w = i.world.xz;
                if (BraxSucho(w)) discard;
                if (_BraxFaleRect.z > 0) { float2 fp = float2(w.x - _BraxFaleRect.x, _BraxFaleRect.y - w.y) * _BraxFaleRect.zw; float pasB = _BraxWyspa.x > .5 ? 64 * _BraxFaleRect.z : 0, pasM = _BraxWyspa.x > .5 ? 96 * _BraxFaleRect.w : 0; if (all(fp > float2(.0004 + pasB, .0004)) && all(fp < float2(.9996 - pasB, .9996 - pasM))) discard;
                    // DWIE WODY NA SOBIE (właściciel 29.12.2026, 17:13, film: „nałożyłeś dobrą na złą chyba?”). Tam, gdzie brzeg skręca w morze, płycizna wypadała w pasie, w którym obie wody leżą razem, i gdy fala się cofała, spod piany wychodziła stara tafla o prostych krawędziach.
                    // Przy samym brzegu zostaje jedna woda, ta liczona. Stara jest dopiero od 34 m od brzegu, już schowana głębiej, i na skraju pasa, gdzie fale z filmu gasną do zera.
                    if (_BraxWyspa.x > .5) { float2 mrg = 36 * _BraxFaleRect.zw; if (all(fp > float2(mrg.x, .0004)) && all(fp < float2(1 - mrg.x, 1 - mrg.y)) && Pole(w, 0).x < 34) discard; } }      // przy wyspie na bokach pasa oba morza zachodzą na siebie, przejście robi woda z filmu
                float3 eye = _WorldSpaceCameraPos.xyz - i.world;
                float dist = max(length(eye), .001);
                float3 V = eye / dist;
                // (owner 2.12 04:05 "jest tafla, taka kurwa pasek ... A pod spodem nie ma nic?") the sheet seen FROM BELOW
                // (a swimmer's or a diver's camera under the water, BraxChampionsDnoMorza): the sky only in the bright window
                // straight up (Snell's window, 48.6 degrees round the vertical, its rim trembling with the ripples), past it
                // the surface mirrors the deep water - never the empty sky through the sea
                if (facing < 0)
                {
                    float cz = saturate(-V.y);
                    float rip = tex2D(_Szum, w / 9 + _Time.y * float2(.013, .008)).g;
                    float okno = smoothstep(.62, .70, cz + (rip - .5) * .06);
                    float3 amb0 = _BraxOtoczenie.rgb, sun0 = _LightColor0.rgb * saturate(_MM127Slonce.w > .5 ? _MM127Slonce.y : normalize(_WorldSpaceLightPos0.xyz).y);
                    float3 spod = _Gleboka.rgb * (sun0 + amb0) * .55;
                    float3 okienko = Niebo(float3(-V.x * .35, 1, -V.z * .35), 2) * float3(.75, .92, .98);
                    half4 u = half4(lerp(spod, okienko, okno), 1);
                    UNITY_APPLY_FOG(i.fogCoord, u);
                    return u;
                }
                float lag = Laguna(w);
                float2 f = Pole(w, 0);
                float d = f.x;
                // the water's level at this pixel (the run-up worked out here, not between the mesh's corners)
                float runPx = Wbieg(d, w);
                float lvl = _Poziom + _Fala.z * runPx;
                #ifdef _PLYCIZNA
                clip(lvl - f.y);                       // the sand stands higher than the wave here: the sand
                #endif
                float depth = max(lvl - f.y, 0);
                float3 L = _MM127Slonce.w > .5 ? _MM127Slonce.xyz : normalize(_WorldSpaceLightPos0.xyz);
                float3 sun = _LightColor0.rgb * (_BraxWyspa.x > .5 ? .60 : 1), amb = _BraxOtoczenie.rgb * (_BraxWyspa.x > .5 ? .85 : 1);
                float ndl = saturate(L.y);
                // toward the open sea: the field's slope (the waves' fronts are across it)
                float e = 1.5;
                float2 g = float2(Pole(w + float2(e, 0), 0).x - Pole(w - float2(e, 0), 0).x, Pole(w + float2(0, e), 0).x - Pole(w - float2(0, e), 0).x);
                float2 toSea = normalize(g + 1e-5);
                float4 n38 = tex2D(_Szum, w / 38), n13 = tex2D(_Szum, w / 13 + .5);
                float wig = (n38.g - .5) * .10 + (n13.g - .5) * .05;
                float ph0 = d / _Fala.x + _Time.y / _Fala.y + Faza(w) + wig;
                float p = frac(ph0), idx = floor(ph0);
                // the surface: the breaking waves' faces in the surf zone and ripples (finer than a pixel: gone)
                float surf = smoothstep(55, 30, d) * smoothstep(-2, 6, d);
                float boki = Boki(w) * (1 - lag); surf *= boki;
                float face = smoothstep(0, .08, p) - smoothstep(.08, .55, p) * .85;
                float2 slope = -toSea * (face * surf * .18) * (.7 + .3 * n38.g);
                // the wind's waves: six, their directions and lengths spread (30.11; three made a regular net of glints).
                // The short ones near, the long ones on to the far sea; finer than a pixel: gone (their roughness: rough)
                float3 ph = float3(dot(w, float2(.6, .8)) * 2.1, dot(w, float2(.958, -.287)) * 1.6, dot(w, float2(-.21, .978)) * 1.15)
                          - _Time.y * float3(1.73, 1.21, .87);
                float3 ph2 = float3(dot(w, float2(-.83, .557)) * .62, dot(w, float2(.29, .957)) * .41, dot(w, float2(.995, .1)) * 3.3)
                           - _Time.y * float3(.79, .64, 1.82);
                float3 filt = 1 - smoothstep(1, 2.8, fwidth(ph));
                float3 filt2 = 1 - smoothstep(1, 2.8, fwidth(ph2));
                float3 sm = cos(ph) * float3(.035, .03, .026) * filt * (1 - smoothstep(40, 160, dist));
                float3 sm2 = cos(ph2) * float3(.045, .040, .022) * filt2 * (1 - smoothstep(float3(120, 160, 25), float3(450, 600, 90), dist));
                // groups: the wind roughens the sea in drifting patches (stronger and calmer), not an even corduroy
                float g1 = tex2D(_Szum, w / 160 + _Time.y * float2(.0021, .0013)).g, g2 = tex2D(_Szum, w / 130 + float2(.5, .21) - _Time.y * float2(.0017, -.0009)).g;
                float m1 = .3 + 1.4 * g1, m2 = .3 + 1.4 * g2;
                sm *= m1; sm2 *= float3(m2, m1, m2); float wzb = saturate(_BraxMorze.x); sm *= lerp(.6, 2.3, wzb); sm2 *= lerp(.6, 2.9, wzb); sm *= 1 - .55 * lag; sm2 *= 1 - .72 * lag;
                slope += sm.x * float2(.6, .8) + sm.y * float2(.958, -.287) + sm.z * float2(-.21, .978)
                       + sm2.x * float2(-.83, .557) + sm2.y * float2(.29, .957) + sm2.z * float2(.995, .1);
                float war = 0; bool nowe = false;
                #ifdef BRAX_FALE72
                nowe = _BraxWyspa.x > .5 && _BraxZmJest > .5;
                {   // próbki poza warunkiem, żeby karta dobrała ostrość z sąsiednich pikseli
                    float4 f72 = Fale72(w, _BraxMorze.x); float spok = lerp(1, .22, lag) * smoothstep(0, .9, depth) * (.55 + .45 * smoothstep(8, 60, d));
                    if (nowe) { slope = f72.xy * spok - toSea * (face * surf * .22) * (.7 + .3 * n38.g); war = f72.z * spok * spok; }
                }
                #endif
                float3 N = normalize(float3(-slope.x, 1, -slope.y));
                // the far sea: the waves too small to see still roughen it - a blurred sky and a broad path of the sun
                float rough = smoothstep(30, 350, dist);
                // the bed through the water: wet sand, bent by the surface, the light dancing on it, red lost with depth
                float2 refr = w + N.xz * depth * 1.2;
                float3 bed = tex2D(_Dno, refr / _DnoKafel).rgb * _DnoTint.rgb;
                float c1 = tex2D(_Szum, refr / 3.1 + _Time.y * float2(.021, .013)).r;
                float c2 = tex2D(_Szum, refr / 3.7 - _Time.y * float2(.017, -.019)).r;
                float caus = min(c1, c2) * smoothstep(0, .05, depth) * exp(-depth * 1.1) * (1 - smoothstep(30, 90, dist));
                bed *= (sun * ndl + amb) * (1 + caus * 1.6) * lerp(1, .52, lag);
                float3 sc = lerp(_Plytka.rgb, _Srednia.rgb, smoothstep(.6, 3, depth));
                sc = lerp(sc, _Gleboka.rgb, smoothstep(3, 16, depth)) * (sun * ndl + amb) * .87;      // ta sama barwa wody w całej grze (właściciel 28.12, 17:38)
                sc = lerp(sc, dot(sc, float3(.3, .5, .2)) * float3(.80, .98, 1.0), _BraxMorze.y * .6);
                sc *= lerp(float3(1, 1, 1), float3(.74, .74, .80), lag);
                float3 T = exp(-depth * _Pochlanianie.rgb);
                float murk = 1 - exp(-depth * _Metnosc);
                [branch] if (nowe)
                {
                    // barwa z fizyki: czysta tropikalna woda najpierw gubi czerwień, na płyciźnie prześwituje piasek, na głębi zostaje ciemny granat; żadnego świecącego turkusu
                    float dr = depth * lerp(1.15, 1.9, 1 - saturate(V.y)); T = exp(-dr * float3(.40, .085, .062)); murk = 1 - exp(-dr * lerp(.17, .42, lag)); float3 sw = sun * ndl + amb;
                    sc = lerp(float3(.030, .118, .108), float3(.0085, .056, .072), smoothstep(1.2, 7, depth)); sc = lerp(sc, float3(.0035, .021, .038), smoothstep(6, 26, depth)); sc *= 1 + .10 * (n38.g - .5); sc = lerp(sc, dot(sc, float3(.3, .5, .2)) * float3(.85, .98, 1.02), _BraxMorze.y * .65); sc = lerp(sc, float3(.012, .036, .025), lag * .94); T = lerp(T, exp(-dr * float3(.62, .24, .34)), lag); sc *= sw * .95;
                }
                float3 water = lerp(bed * T, sc, murk);
                water *= 1 - max(face, 0) * surf * .12;
                float F = .02 + .98 * pow(1 - saturate(dot(N, V)), 5);
                F *= 1 - .25 * rough;
                if (nowe) { float szor = sqrt(war * 2 + .0009), nv0 = dot(N, V), aa = .05 + szor * .9, nvf = min(.5 * (nv0 + sqrt(nv0 * nv0 + aa * aa)), 1); F = (.02 + .98 * pow(1 - nvf, 5)) * lerp(1, .80, smoothstep(.03, .16, szor)); rough = saturate(szor * 3.2); }
                float3 R = reflect(-V, N); float3 odb = min(Niebo(R, lerp(1, 5.5, rough)), 1.3); float moc = F * (nowe ? .96 : _Odbicie);
                [branch] if (lag > .02 && _BraxPoprzJest > .5 && dist < 190)
                {
                    float3 Nl = normalize(float3(N.x * .55, 1, N.z * .55)), Rl = reflect(-V, Nl); Rl.y = max(Rl.y, .01); float4 lu = Odbij(i.world, normalize(Rl), i.pos.xy); lu.a *= lag * (1 - smoothstep(130, 190, dist));
                    odb = lerp(odb, lu.rgb, lu.a); moc = lerp(moc, saturate(F * 1.25 + .05), lag);
                }
                float3 col = lerp(water, odb, moc);
                [branch] if (nowe)
                {   // droga słońca: tym szersza i słabsza, im większy rozrzut fal w pikselu
                    float3 H = normalize(L + V); float nh = max(dot(N, H), 0), al = max(war * 2, .0016), c2 = nh * nh, Dg = exp(-(1 - c2) / max(c2 * al, 1e-5)) / (3.14159 * al * c2 * c2 + 1e-5), Fh = .02 + .98 * pow(1 - max(dot(H, V), 0), 5); col += sun * min(Dg * Fh / (4 * max(dot(N, V), .12)) * max(dot(N, L), 0), 5) * .55 * (1 - .6 * lag);
                }
                else col += sun * pow(saturate(dot(normalize(L + V), N)), lerp(260, 38, rough)) * lerp(1.7, .30, rough) * (1 - .6 * lag);
                // foam: the breaking crests running to the shore, the whitewash behind them, the run-up's sheet and lip
                float4 n23 = tex2D(_Szum, w / 2.3), n51 = tex2D(_Szum, w / 5.1 + float2(.37, .11)), n11 = tex2D(_Szum, w / 11);
                float lace = n23.r, lace2 = n51.r, blob = n11.b;
                // (a fixed mip: idx jumps at each crest, a derivative there would pick the wrong mip on a one-pixel line)
                float seg = tex2Dlod(_Szum, float4(w.x / 70 + idx * .37, idx * .61 + w.y / 90, 0, 2)).g;
                float power = smoothstep(.30, .62, seg);
                float zone = smoothstep(_Przyboj.x, _Przyboj.y, d) * smoothstep(-1, 3, d);
                zone *= boki;
                float crest = smoothstep(0, .02, p) * (1 - smoothstep(.07, .24, p)) * (.75 + .25 * smoothstep(.2, .6, lace + blob * .5));
                float pat = lace * .55 + lace2 * .45 + blob * .35;
                float near = 1 - smoothstep(4, 18, d);
                float th = .22 + p * (1.1 - near * .45);
                float wash = (1 - smoothstep(.05, .7, p)) * smoothstep(th, th + .25, pat);
                float foam = zone * max(power, near * .85) * (crest * (.70 + .30 * blob) + wash * .95);
                float edge = (1 - smoothstep(0, .03, depth)) * smoothstep(-.001, .004, depth);
                float edgeLace = edge * smoothstep(.15, .6, lace + blob * .5);
                float thin = (1 - smoothstep(0, .07, depth)) * runPx;
                float lipW = .010 + .022 * n51.g;
                float front = (1 - smoothstep(0, lipW, depth)) * smoothstep(.15, .5, runPx) * smoothstep(.05, .45, lace * .7 + blob * .6);
                foam = saturate(foam + edgeLace + thin * smoothstep(.15, .6, lace * .8 + blob * .5) * .85 + front * .9) * (1 - smoothstep(120, 260, dist));
                #ifdef BRAX_FALE72
                {
                    // PRZYBÓJ: grzbiety nie są równymi pierścieniami. Każdy łamie się kawałkami, w innym miejscu i z inną siłą, a za nim zostaje rozciągnięta, rozpadająca się piana
                    float n90 = tex2D(_Szum, w / 90 + .23).g, n27 = tex2D(_Szum, w / 27 + _Time.y * .006).g, ph9 = ph0 + (n90 - .5) * .95 + (n27 - .5) * .22, p9 = frac(ph9), i9 = floor(ph9);
                    float s9 = tex2Dlod(_Szum, float4(w / 44 + float2(i9 * .37, i9 * .61), 0, 1)).g, s8 = tex2Dlod(_Szum, float4(w / 17 + float2(i9 * .71, -i9 * .29), 0, 1)).g, moc9 = smoothstep(.40, .66, s9 * .72 + s8 * .28 + near * .16);
                    float st = smoothstep(46, 24, d) * smoothstep(-2, 2.5, d) * boki, F9 = st * moc9 * (exp(-p9 * 15) * 1.15 + exp(-p9 * 3.4) * .62) * smoothstep(0, .035, p9) + near * st * .30 * (.4 + n27) + thin * .62 + front * .9 + edge * .55; F9 = min(F9, 1.15);
                    float ko = Koronka(w, F9, float2(_Time.y * .05, -_Time.y * .035)); if (nowe) foam = saturate(ko) * lerp(1, .62, smoothstep(180, 900, dist));
                }
                #endif
                foam *= 1 - lag * .94;
                // białe grzywy na otwartym morzu: rwane, wydłużone w poprzek wiatru, płyną z wiatrem; przy ciszy nie ma żadnej
                if (_BraxMorze.x > .45 && lag < .5)
                {
                    float2 k = _BraxWiatr.zw, bk = float2(-k.y, k.x); float2 q = float2(dot(w, k) - _BraxWiatrT.y * .42, dot(w, bk)); float mo = saturate((_BraxMorze.x - .45) * 1.3);
                    float ga = tex2D(_Szum, q / float2(31, 74)).g * .62 + tex2D(_Szum, q / float2(11, 23) + .31).g * .38, gb = tex2D(_Szum, q / float2(4.3, 7.1) + .7).r, gp = tex2D(_Szum, w / 210 + _Time.y * .004).g;
                    float prog = lerp(.70, .55, mo) - (gp - .5) * .10, gr = smoothstep(prog, prog + .07, ga) * smoothstep(.12, .5, gb + (ga - prog) * 2.2); float sl = smoothstep(prog - .07, prog + .02, ga) * smoothstep(.45, .8, gb) * .35;
                    foam = max(foam, saturate(gr + sl) * mo * smoothstep(1100, 300, dist) * smoothstep(20, 60, d));
                }
                float3 foamC = float3(.96, .97, .95) * (sun * (.6 + .4 * ndl) + amb * .8);
                col = lerp(col, foamC, foam);
                half4 result = half4(col, 1);
                float4 mgl = unity_FogColor; mgl.rgb = lerp(mgl.rgb, odb, (nowe ? 1. : 0.) * saturate(1 - _BraxMorze.y * 1.1));      // daleka woda rozpływa się w barwie nieba nad horyzontem, bez szarego pasa
                UNITY_APPLY_FOG_COLOR(i.fogCoord, result, mgl);
                return result;
            }
            ENDCG
        }
    }
    Fallback Off
}
