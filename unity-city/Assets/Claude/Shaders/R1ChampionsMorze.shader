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
Shader "Braxhorn/R1ChampionsMorze"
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
        _R1FineIslandRect ("R1 fine island water bounds", Vector) = (0,0,0,0)
        _SkyHorizon ("Niebo przy horyzoncie bez sondy", Color) = (0.62,0.70,0.78,1)
        _SkyZenith ("Niebo w zenicie bez sondy", Color) = (0.36,0.52,0.72,1)
        _DeepColor ("Light scattered by deep water (linear)", Color) = (0.010,0.052,0.070,1)
        _R1PodSkyHorizon ("Sky horizon if no panorama and no reflection", Color) = (0.43,0.49,0.52,1)
        _R1PodSkyZenith ("Sky zenith if no panorama and no reflection", Color) = (0.28,0.40,0.53,1)
        _SunDirection ("Direction towards daylight if no realtime light", Vector) = (-0.45,0.78,-0.42,0)
        _NearRectangle ("Moving mesh x0 z0 x1 z1", Vector) = (84,-120,560,260)
        _ReflectionStrength ("Reflection contribution", Range(0,1)) = 1
        _ReflectionMip ("Cubemap reflection softness (no panorama)", Range(0,6)) = 1.5
        _RippleStrength ("Wind wave slope", Range(0,1.5)) = 1
        _SwellStrength ("Broad wave amplitude scale", Range(0,1)) = 1
        [NoScaleOffset] _NieboTex ("Sky panorama (equirectangular, as the city sky)", 2D) = "black" {}
        _NieboObrot ("Sky panorama rotation (radians)", Float) = 0
        _NieboEkspozycja ("Sky panorama exposure", Float) = 1
        _NieboJest ("Sky panorama bound (0/1)", Float) = 0
        [NoScaleOffset] _FaleNormal ("Wind wave normals (R=x G=z B=up)", 2D) = "bump" {}
        _FaleSkala ("Wind wave tile (m)", Float) = 10
        [NoScaleOffset] _Kaustyki ("Seabed caustics (sqrt(I/4))", 2D) = "gray" {}
        _KaustykiSkala ("Caustics tile (m)", Float) = 3
        [NoScaleOffset] _DnoTex ("Water depth (sqrt(depth/max))", 2D) = "white" {}
        _DnoProstokat ("Depth texture x0 z0 x1 z1", Vector) = (60,-452,1468,572)
        _DnoMax ("Depth texture max (m)", Float) = 20
        [NoScaleOffset] _DnoAlbedo ("Seabed sand", 2D) = "gray" {}
        _DnoSkala ("Seabed sand tile (m)", Float) = 2.4
        _DnoKolor ("Seabed sand tint", Color) = (0.80,0.75,0.67,1)
        _R1PodWodaPochlanianie ("Light attenuation per metre (RGB)", Vector) = (0.45,0.09,0.075,0)
        _SlonceKolor ("Sun colour x intensity if no realtime light", Color) = (1.24,1.184,1.085,1)
        _Otoczenie ("Sky ambient if the scene has none", Color) = (0.60,0.68,0.80,1)
        _DalekoKolor ("Far sea of the sky shader (photo mode)", Color) = (0.64,0.70,0.75,1)
        _DalekoOd ("Far sea blend start (m)", Float) = 700
        _DalekoDo ("Far sea blend end (m, 0 = off)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "IgnoreProjector"="True" }
        LOD 150
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            ZWrite On
            Cull Back
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Assets/Claude/Shaders/BraxR1HDR.cginc"
            #include "Assets/Claude/Shaders/BraxSwiatlo.cginc"
            #include "Lighting.cginc"

            sampler2D _Brzeg, _Szum, _Dno;
            float4 _BrzegRect, _DnoTint, _Plytka, _Srednia, _Gleboka, _Pochlanianie, _Fala, _Przyboj;
            float _Poziom, _DnoKafel, _Metnosc, _Odbicie, _WzdluzZ, _Boki;
            half4 _SkyHorizon, _SkyZenith;
            float4 _R1FineIslandRect;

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

            v2f vert(appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float d = Pole(w.xz, 0).x;
                float p = frac(d / _Fala.x + _Time.y / _Fala.y + Faza(w.xz));
                // the run-up: the water at the shore rises fast after a wave comes in and drains slowly
                float run = smoothstep(0, .10, p) * (1 - smoothstep(.10, .80, p));
                float env = 1 - smoothstep(0, _Fala.w, d);
                env *= Boki(w.xz);
                float swell = (sin(dot(w.xz, float2(.034, .021)) - _Time.y * .65) * .06
                             + sin(dot(w.xz, float2(-.013, .041)) - _Time.y * .92) * .04) * smoothstep(15, 60, d) * Rant(w.xz);
                // Match the 2 m island mesh and 100 m ocean at their common edges.
                float2 lo = _R1FineIslandRect.xy, hi = _R1FineIslandRect.zw;
                float2 delta = max(lo - w.xz, w.xz - hi);
                float edgeDist = max(delta.x, delta.y);
                float seam = hi.x > lo.x ? smoothstep(0, 12, abs(edgeDist)) : 1;
                w.y += (_Fala.z * env * run + swell) * seam;
                o.world = w;
                o.run = run * env;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            half3 Niebo(float3 r)
            {
                if (_BraxR1Horyzont.x > .5) return BraxDoba(R1NieboHDR(normalize(float3(r.x,max(.004,r.y),r.z)),2.5));
                half4 enc = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, r, 2.5);
                half3 probe = DecodeHDR(enc, unity_SpecCube0_HDR);
                half3 grad = lerp(_SkyHorizon.rgb, _SkyZenith.rgb, saturate(r.y));
                half ok = step(0.0001h, dot(probe, half3(.2126h, .7152h, .0722h)));
                return lerp(grad, probe, ok);
            }

            half4 frag(v2f i) : SV_Target
            {
                // full precision for world positions, time and derivatives on GLES3
                float2 w = i.world.xz;
                float3 eye = _WorldSpaceCameraPos.xyz - i.world;
                float dist = max(length(eye), .001);
                float3 V = eye / dist;
                float2 f = Pole(w, 0);
                float d = f.x;
                float depth = max(i.world.y - f.y, 0);
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 sun = _LightColor0.rgb, amb = ShadeSH9(float4(0, 1, 0, 1));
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
                float boki = Boki(w); surf *= boki;
                float face = smoothstep(0, .08, p) - smoothstep(.08, .55, p) * .85;
                float2 slope = -toSea * (face * surf * .18) * (.7 + .3 * n38.g);
                float3 ph = float3(dot(w, float2(.6, .8)) * 2.1, dot(w, float2(.958, -.287)) * 1.6, dot(w, float2(-.21, .978)) * 1.15)
                          - _Time.y * float3(1.73, 1.21, .87);
                float3 filt = 1 - smoothstep(1, 2.8, fwidth(ph));
                float3 sm = cos(ph) * float3(.035, .03, .026) * filt * (1 - smoothstep(40, 160, dist));
                slope += sm.x * float2(.6, .8) + sm.y * float2(.958, -.287) + sm.z * float2(-.21, .978);
                float3 N = normalize(float3(-slope.x, 1, -slope.y));
                // the bed through the water: wet sand, bent by the surface, the light dancing on it, red lost with depth
                float2 refr = w + N.xz * depth * 1.2;
                float3 bed = tex2D(_Dno, refr / _DnoKafel).rgb * _DnoTint.rgb;
                float c1 = tex2D(_Szum, refr / 3.1 + _Time.y * float2(.021, .013)).r;
                float c2 = tex2D(_Szum, refr / 3.7 - _Time.y * float2(.017, -.019)).r;
                float caus = min(c1, c2) * smoothstep(0, .05, depth) * exp(-depth * 1.1) * (1 - smoothstep(30, 90, dist));
                bed *= (sun * ndl + amb) * (1 + caus * 1.6);
                float3 sc = lerp(_Plytka.rgb, _Srednia.rgb, smoothstep(.6, 3, depth));
                sc = lerp(sc, _Gleboka.rgb, smoothstep(3, 16, depth)) * (sun * ndl + amb) * .87;
                float3 T = exp(-depth * _Pochlanianie.rgb);
                float murk = 1 - exp(-depth * _Metnosc);
                float3 water = lerp(bed * T, sc, murk);
                water *= 1 - max(face, 0) * surf * .12;
                float F = .02 + .98 * pow(1 - saturate(dot(N, V)), 5);
                float3 col = lerp(water, min(Niebo(reflect(-V, N)), 1.3), F * _Odbicie);
                col += sun * pow(saturate(dot(normalize(L + V), N)), 220) * 1.5;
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
                float thin = (1 - smoothstep(0, .07, depth)) * i.run;
                float lipW = .010 + .022 * n51.g;
                float front = (1 - smoothstep(0, lipW, depth)) * smoothstep(.15, .5, i.run) * smoothstep(.05, .45, lace * .7 + blob * .6);
                foam = saturate(foam + edgeLace + thin * smoothstep(.15, .6, lace * .8 + blob * .5) * .85 + front * .9) * (1 - smoothstep(120, 260, dist));
                float3 foamC = float3(.96, .97, .95) * (sun * (.6 + .4 * ndl) + amb * .8);
                col = lerp(col, foamC, foam);
                half4 result = half4(col, 1);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }
        // R1 original underside for diving; topside above is from Champions.
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            ZWrite On
            Cull Front
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment fragPod
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "Assets/Claude/Shaders/BraxR1HDR.cginc"
            #include "UnityLightingCommon.cginc"
            // MIASTO R1 — doba (24.11, właściciel: „noc i dzień”): poziom i barwa światła dnia z BraxObrazRejonu (jak
            // Assets/Claude/Shaders/BraxSwiatlo.cginc — tu wpisane, bo shader jest kopiowany do PlayableGenerated); 0 = dzień
            float _BraxSwiatlo; half4 _BraxSwiatloKolor;
            inline half3 BraxDobaWody(half3 c) { half s = _BraxSwiatlo > 0 ? _BraxSwiatlo : 1; return c * (_BraxSwiatloKolor.a > 0 ? _BraxSwiatloKolor.rgb : half3(1, 1, 1)) * s; }

            #define W_PI 3.14159265
            #define W_2PI 6.28318531

            half4 _DeepColor, _R1PodSkyHorizon, _R1PodSkyZenith, _DnoKolor, _R1PodWodaPochlanianie, _SlonceKolor, _Otoczenie, _DalekoKolor;
            float _DalekoOd, _DalekoDo;
            float4 _SunDirection, _NearRectangle, _DnoProstokat;
            half _ReflectionStrength, _ReflectionMip, _RippleStrength, _SwellStrength, _NieboEkspozycja, _NieboJest;
            float _NieboObrot, _FaleSkala, _KaustykiSkala, _DnoMax, _DnoSkala;
            sampler2D _NieboTex, _FaleNormal, _Kaustyki, _DnoTex, _DnoAlbedo;

            struct appdata { float4 vertex : POSITION; };
            struct v2f
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };

            // The mean surface remains at -1.7 m. Displacement fades to zero
            // at every edge of the fine mesh, so adjoining flat patches meet.
            float3 SwellEnvelope(float2 p)
            {
                float4 widths = float4(1.5,16.0,16.0,16.0);
                float4 t = saturate((float4(p.x,p.x,p.y,p.y)
                         - float4(_NearRectangle.x,_NearRectangle.z-16.0,
                                  _NearRectangle.y,_NearRectangle.w-16.0))/widths);
                float4 a = t*t*(3.0-2.0*t);
                float4 d = 6.0*t*(1.0-t)/widths;
                float value = a.x*(1.0-a.y)*a.z*(1.0-a.w);
                float dx = (d.x*(1.0-a.y)-a.x*d.y)*a.z*(1.0-a.w);
                float dz = a.x*(1.0-a.y)*(d.z*(1.0-a.w)-a.z*d.w);
                return float3(value,dx,dz)*_SwellStrength;
            }

            float2 SwellPhase(float2 p)
            {
                float2 q = p - float2(84.0,60.0);
                return float2(dot(q,float2(0.84,0.5426))*0.84,
                              dot(q,float2(-0.4191,0.9079))*1.46)
                       - _Time.y * float2(0.65,0.92);
            }

            // Odbite niebo: to samo zdjęcie 360° i ten sam obrót co niebo miasta (MiastoTlo.cginc, MT_NieboUV), z rozmiarem
            // piksela odbicia (tex2Dgrad, bez szwu atan2). Bez panoramy: dawna mapa odbić sceny albo gradient nieba.
            half3 Zdjecie(float3 r, float kat)
            {
                float lon = atan2(r.z, r.x) - _NieboObrot;
                float lat = asin(clamp(r.y, -1.0, 1.0));
                float2 uv = float2(frac(0.5 - lon / W_2PI), 0.5 + lat / W_PI);
                float c = max(sqrt(saturate(1.0 - r.y * r.y)), 0.03);
                return tex2Dgrad(_NieboTex, uv, float2(kat / (W_2PI * c), 0.0), float2(0.0, kat / W_PI)).rgb * _NieboEkspozycja;
            }

            half3 Niebo(float3 r, float kat)
            {
                r.y = max(r.y, 0.004);
                r = normalize(r);
                if (_BraxR1Horyzont.x > .5) return R1NieboHDR(r,clamp(_ReflectionMip,0.0,6.0));
                if (_NieboJest > 0.5) return Zdjecie(r, kat);
                half4 encodedSky = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, r, _ReflectionMip);
                half3 probeSky = DecodeHDR(encodedSky, unity_SpecCube0_HDR);
                half3 skyGradient = lerp(_R1PodSkyHorizon.rgb, _R1PodSkyZenith.rgb, saturate(r.y));
                half skyAvailable = step(0.0001h, dot(probeSky, half3(0.2126h,0.7152h,0.0722h)));
                return lerp(skyGradient, probeSky, skyAvailable);
            }

            // głębokość wody (m) z tekstury dna (BraxWodaDno); poza prostokątem — wartość krawędzi (clamp)
            float Glebokosc(float2 xz)
            {
                float2 uv = (xz - _DnoProstokat.xy) / (_DnoProstokat.zw - _DnoProstokat.xy);
                float e = tex2Dlod(_DnoTex, float4(uv, 0.0, 0.0)).r;
                return e * e * _DnoMax;
            }

            v2f vert(appdata v)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld,v.vertex).xyz;
                float2 phase = SwellPhase(world.xz);
                world.y += dot(sin(phase),float2(0.10,0.06)) * SwellEnvelope(world.xz).x;   // delikatne fale ok. 10 cm (31.10)
                o.world = world;
                o.position = mul(UNITY_MATRIX_VP,float4(world,1));
                UNITY_TRANSFER_FOG(o,o.position);
                return o;
            }

            // normalna lustra wody (w górę): długa fala + dwa kafle fal wiatrowych
            float3 NormalnaWody(float2 xz, float t)
            {
                // 1) długa fala (jak dotąd: te same fazy co łodzie, BraxVessel)
                float2 broadPhase = SwellPhase(xz);
                float3 envelope = SwellEnvelope(xz);
                float2 broad = cos(broadPhase) * float2(0.10*0.84,0.06*1.46);
                float height = dot(sin(broadPhase),float2(0.10,0.06));
                float2 slope = (broad.x * float2(0.84,0.5426)
                              + broad.y * float2(-0.4191,0.9079)) * envelope.x + height*envelope.yz;
                // 2) fale wiatrowe: dwa kafle mapy normalnych z widma (10 m i 23 m, obrót 36.9°), każdy płynie w swoją stronę;
                //    mipmapy wygładzają je z daleka (daleka woda = gładkie lustro nieba, jak na prawdziwym morzu)
                float2 uvA = xz / _FaleSkala + t * float2(0.031, 0.019);
                float2 xzB = float2(dot(xz, float2(0.8, 0.6)), dot(xz, float2(-0.6, 0.8)));
                float2 uvB = xzB / (_FaleSkala * 2.3) + t * float2(-0.012, 0.021);
                half3 nA = tex2D(_FaleNormal, uvA).rgb * 2.0h - 1.0h;
                half3 nB = tex2D(_FaleNormal, uvB).rgb * 2.0h - 1.0h;
                float2 sA = -nA.xy / max(nA.z, 0.25h);
                float2 sB = -nB.xy / max(nB.z, 0.25h);
                sB = float2(0.8 * sB.x - 0.6 * sB.y, 0.6 * sB.x + 0.8 * sB.y);
                slope += (sA * 0.7 + sB * 0.55) * _RippleStrength;
                return normalize(float3(-slope.x, 1.0, -slope.y));
            }


            // OD SPODU (kamera pod wodą — nurkowanie, BraxMiastoNurek): okno Snella — w stożku 48.8° od pionu (n = 1.33) niebo załamane na
            // falującej powierzchni, dalej całkowite odbicie wewnętrzne (światło rozproszone w głębi); po drodze od lustra do kamery
            // woda pochłania światło (te same współczynniki co z góry). Z góry ten przebieg nic nie rysuje (Cull Front).
            half4 fragPod(v2f i) : SV_Target
            {
                float2 xz = i.world.xz;
                float3 N = -NormalnaWody(xz, _Time.y);                  // normalna lustra od strony wody (w dół)
                float3 eye = _WorldSpaceCameraPos.xyz - i.world;
                float dist = max(length(eye), 0.001);
                float3 V = eye / dist;                                    // od lustra do kamery (w dół)
                float kat = max(length(fwidth(V)) * 4.0, 0.002);
                float3 T = refract(-V, N, 1.33);                          // promień z wody w powietrze (0 = całkowite odbicie)
                half3 k = _R1PodWodaPochlanianie.rgb;
                half3 glebia = _DeepColor.rgb * 1.6h;
                half3 color = glebia;
                UNITY_BRANCH
                if (dot(T, T) > 1e-4)
                {
                    half F = 0.02h + 0.98h * pow(1.0h - saturate(dot(-N, normalize(T))), 5.0h);
                    color = lerp(Niebo(T, kat), glebia, saturate(F));
                }
                half3 Tv = exp(-k * dist);
                color = color * Tv + glebia * (1.0h - Tv);
                half4 result = half4(BraxDobaWody(color), 1);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }
    }
    Fallback Off
}
