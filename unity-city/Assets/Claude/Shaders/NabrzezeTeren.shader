// BRAXHORN CITY — teren nabrzeża i wyspy (przebudowa 2.11): JEDNA siatka, warstwy mieszane płynnie kolorem wierzchołka
// (R = suchy piasek, G = mokry piasek, B = trawa / ściółka, A = skała) zamiast osobnych siatek z „zębami piły” na styku.
// Tekstury rzutowane w metrach świata (XZ); skała dodatkowo z boku (stromizna w UV2.x), żeby urwiska nie były rozciągnięte.
// Duża plama (makro) usuwa widoczne powtarzanie kafla. Mokry piasek ciemniejszy i gładszy (połysk). Nic nie świeci.
// MIASTO R1 18.11 (nurkowanie): gdy kamera jest POD lustrem wody strefy kąpieli, dno traci światło po drodze przez wodę od kamery
// (MiastoPodWoda.cginc, globalne z BraxMiastoNurek) — liczone w punkcie samego dna. Kamera nad wodą — bez zmian, żadnej mgły.
Shader "Braxhorn/NabrzezeTeren"
{
    Properties
    {
        _Piasek ("Suchy piasek", 2D) = "white" {}
        _PiasekN ("Suchy piasek normalna", 2D) = "bump" {}
        _Mokry ("Mokry piasek", 2D) = "white" {}
        _MokryBump ("Mokry: normalna (GL, RGB)", 2D) = "bump" {}
        _Szum ("Szum (G)", 2D) = "gray" {}
        _SuchyTint ("Suchy: mnożnik (liniowo)", Vector) = (1.86,2.55,2.16,1)
        _MokryTint ("Mokry: mnożnik (liniowo)", Vector) = (2.99,3.29,4.03,1)
        _Kafle ("j. na kafel: suchy, suchy obrócony, -, mokry", Vector) = (19.42,14.24,0,2.589)
        _Poziom ("Poziom morza (y)", Float) = -2.589
        _Mokro ("Mokry do, wilgotny do (j. nad morzem)", Vector) = (.29,.47,0,0)
        _MakroTex ("Original macro for grass and rock", 2D) = "white" {}
        _Trawa ("Trawa / ściółka", 2D) = "white" {}
        _TrawaN ("Trawa normalna", 2D) = "bump" {}
        _Skala ("Skała", 2D) = "white" {}
        _SkalaN ("Skała normalna", 2D) = "bump" {}
        _KPiasek ("Odcień piasku", Color) = (1,1,1,1)
        _KMokry ("Odcień mokrego", Color) = (.78,.74,.68,1)
        _KTrawa ("Odcień trawy", Color) = (1,1,1,1)
        _KSkala ("Odcień skały", Color) = (1,1,1,1)
        _TPiasek ("Metry na kafel piasku", Float) = 2.4
        _TTrawa ("Metry na kafel trawy", Float) = 2.2
        _TSkala ("Metry na kafel skały", Float) = 4
        _Makro ("Metry na dużą plamę", Float) = 29
        _MakroMix ("Siła dużej plamy", Range(0,1)) = .32
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert finalcolor:PodWoda
        #pragma target 3.0
        sampler2D _Piasek, _PiasekN, _Mokry, _Trawa, _TrawaN, _Skala, _SkalaN;
        fixed4 _KPiasek, _KMokry, _KTrawa, _KSkala;
        float _TPiasek, _TTrawa, _TSkala, _Makro, _MakroMix;
        sampler2D _MokryBump, _Szum, _MakroTex;
        float4 _SuchyTint, _MokryTint, _Kafle, _Mokro;
        float _Poziom;
        float3 Gl(float4 t) { return t.xyz * 2 - 1; }
        #include "MiastoPodWoda.cginc"
        float4 _BraxSlady[24]; float _BraxSladyN, _BraxSladyCzas;   // ślady stóp (BraxSladyPiasek): x, z, kąt, czas
        struct Input { float3 worldPos; float4 color : COLOR; float stromo; };
        // normalne zapisane jako zwykłe RGB (bez kompresji DXT5nm) — dekodowane ręcznie, tak samo na telefonie i w WebGL
        fixed3 Nrm(fixed4 c) { fixed3 n = c.xyz * 2 - 1; n.xy *= .8; return normalize(n); }

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.stromo = v.texcoord1.x;
        }

        // kamera pod lustrem strefy kąpieli: dno traci światło po drodze przez wodę (rozproszone dodaje tylko przebieg podstawowy)
        void PodWoda (Input IN, SurfaceOutputStandard o, inout fixed4 color)
        {
            #ifdef UNITY_PASS_FORWARDADD
            color.rgb = BraxPodWoda(IN.worldPos, color.rgb, false);
            #else
            color.rgb = BraxPodWoda(IN.worldPos, color.rgb, true);
            #endif
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float4 w = max(IN.color, 0);
            w /= max(dot(w, float4(1, 1, 1, 1)), .001);
            float2 xz = IN.worldPos.xz;
            float2 uT = xz / _TTrawa;
            float2 uS = lerp(xz, float2(IN.worldPos.x + IN.worldPos.z, IN.worldPos.y), saturate(IN.stromo)) / _TSkala;
            float2 swiat = IN.worldPos.xz;
            float h = IN.worldPos.y - _Poziom;
            // the dry beach: two turns of the 15 m map mixed by a large noise
            float2 u1 = swiat / _Kafle.x;
            float2 u2 = float2(dot(swiat, float2(.292, .956)), dot(swiat, float2(-.956, .292))) / _Kafle.y + float2(.31, .67);
            float mixk = smoothstep(.35, .65, tex2D(_Szum, swiat / 90).g);
            float2 uw = swiat / _Kafle.swiat;
            float3 dry = lerp(tex2D(_Piasek, u1).rgb, tex2D(_Piasek, u2).rgb, mixk) * _SuchyTint.rgb;
            float3 wet = tex2D(_Mokry, uw).rgb * _MokryTint.rgb;
            // normals: the photo's (the second turn turned back into the mesh's frame: u along +x, v along +z)
            float3 n1 = Gl(tex2D(_PiasekN, u1)), n2 = Gl(tex2D(_PiasekN, u2));
            n2.xy = float2(.292 * n2.x - .956 * n2.y, .956 * n2.x + .292 * n2.y);
            float3 nd = normalize(lerp(n1, n2, mixk));
            float3 nw = Gl(tex2D(_MokryBump, uw));
            // where the waves reach: wet, a frayed edge; above it a damp, slightly darker band
            float n = tex2D(_Szum, swiat / 9).g;
            float wk = 1 - smoothstep(_Mokro.x - .04, _Mokro.x + .04, h + (n - .5) * .10);
            float damp = 1 - smoothstep(_Mokro.x + .04, _Mokro.y + .13, h + (n - .5) * .16);
            // the wet beach keeps the footprints (softened), darker and greyer, with the damp sand's own fine texture
            float3 wetAlb = dry * float3(.60, .61, .65) * lerp(float3(1, 1, 1), wet / max(dot(wet, float3(.333, .333, .333)), .001), .35);
            float3 albPiasku = lerp(dry * lerp(1, .90, damp), lerp(wetAlb, wet, .25), wk);
            float3 nn = normalize(lerp(nd, normalize(lerp(nd, float3(0, 0, 1), .45) + nw * float3(.5, .5, 0)), wk));
            float3 normalnaPiasku = normalize(lerp(float3(0, 0, 1), nn, .8));

            fixed3 makro = tex2D(_MakroTex, xz / _Makro + float2(.37, .11)).rgb * 1.6;
            fixed3 t = tex2D(_Trawa, uT).rgb * _KTrawa.rgb;
            fixed3 s = tex2D(_Skala, uS).rgb * _KSkala.rgb;
            float3 c = albPiasku * (w.r + w.g) + (t * w.b + s * w.a) * lerp(1, makro, _MakroMix);
            // ślady stóp: dołek elipsy 0.17 × 0.39 m (stopa Braxa), ubity piasek ciemniejszy, brzegi dołka pochylają normalną
            float dolek = 0; float2 sp = 0;
            for (int i = 0; i < 24; i++)
            {
                if (i >= (int)_BraxSladyN) break;
                float4 sl = _BraxSlady[i];
                float2 d = xz - sl.xy;
                if (dot(d, d) > .3) continue;
                float cs = cos(sl.z), sn = sin(sl.z);
                float2 l = float2(d.x * cs - d.y * sn, d.x * sn + d.y * cs) / float2(.085, .195);
                float r2 = dot(l, l);
                float wiek = saturate(1 - (_BraxSladyCzas - sl.w) / 45.0);
                float m0 = saturate(1 - r2) * wiek;
                if (m0 > dolek) { dolek = m0; float2 g = l * 2.0; sp = float2(g.x * cs + g.y * sn, -g.x * sn + g.y * cs) * wiek * step(r2, 1.0); }
            }
            float piaskowo = saturate(w.r + w.g);
            c *= lerp(1, .78, dolek * piaskowo);
            fixed3 nT = Nrm(tex2D(_TrawaN, uT));
            fixed3 nS = Nrm(tex2D(_SkalaN, uS));
            o.Normal = normalize(normalnaPiasku * (w.r + w.g) + nT * w.b + nS * w.a + float3(-sp * .35 * piaskowo, 0));
            o.Albedo = c;
            o.Metallic = 0;
            o.Smoothness = lerp(.08, .62, wk) * (w.r + w.g) + .08 * w.b + .18 * w.a;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
