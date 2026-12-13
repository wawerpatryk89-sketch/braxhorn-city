Shader "Braxhorn/CityStaticPBR"
{
    Properties
    {
        [MainTexture] _MainTex("Base colour (sRGB)", 2D) = "white" {}
        [HideInInspector] _R1Modul("R1 panel dimensions, half gap, depth", Vector) = (1,1,0,0)
        [HideInInspector] _R1Parametr("Facade colour curve", Vector) = (1,1,1,0)
        [NoScaleOffset] _R1Panorama("R1 glass panorama", 2D) = "grey" {}
        [HideInInspector] _R1MaJPG("R1 glass panorama available", Float) = 1
        [HideInInspector] _R1Obrot("R1 glass rotation", Float) = -1.5707963
        [HideInInspector] _R1Bryly("R1 mixed glass geometry", Float) = 0
        [MainColor] _Color("Base colour factor", Color) = (1,1,1,1)
        _MainTex_Rotation("Base UV off-diagonal terms", Vector) = (0,0,0,0)
        _MainTex_texCoord("Base UV set", Float) = 0
        _BumpMap("Normal (linear RGB or Unity packed)", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0,2)) = 1
        _BumpMap_Rotation("Normal UV off-diagonal terms", Vector) = (0,0,0,0)
        _BumpMap_texCoord("Normal UV set", Float) = 0
        _NormalEncoding("0 RGB XYZ / 1 Unity packed", Float) = 0
        _ARM("Linear AO / Roughness / Metallic", 2D) = "white" {}
        _ARM_Rotation("ARM UV off-diagonal terms", Vector) = (0,0,0,0)
        _ARM_texCoord("ARM UV set", Float) = 0
        _Roughness("Roughness factor", Range(0,1)) = .85
        _Metallic("Metallic factor", Range(0,1)) = 0
        _UseARMForAO("Use ARM red for AO", Float) = 0
        _OcclusionMap("Linear occlusion", 2D) = "white" {}
        _OcclusionMap_Rotation("AO UV off-diagonal terms", Vector) = (0,0,0,0)
        _OcclusionMap_texCoord("AO UV set", Float) = 0
        _OcclusionStrength("Texture AO strength", Range(0,1)) = 1
        _EmissionMap("Actual emissive surface texture", 2D) = "white" {}
        _EmissionMap_Rotation("Emission UV off-diagonal terms", Vector) = (0,0,0,0)
        _EmissionMap_texCoord("Emission UV set", Float) = 0
        [HDR] _EmissionColor("Actual emissive surface factor", Color) = (0,0,0,1)
        _VertexTint("Preserved glTF vertex colour", Float) = 1
        _Cutoff("Alpha cutoff (zero = opaque/blend)", Range(0,1)) = 0
        _AlphaClip("Alpha mask enabled", Float) = 0
        _Cull("Cull mode", Float) = 2
        [HideInInspector] _SrcBlend("Source blend", Float) = 1
        [HideInInspector] _DstBlend("Destination blend", Float) = 0
        [HideInInspector] _ZWrite("Depth write", Float) = 1
        [HideInInspector] _Transparent("Preserve blend alpha", Float) = 0
        // Przesunięcie głębi (polygon offset): nowe elewacje wygrywają ze starą ścianą
        // w tym samym miejscu, więc nie migoczą (z-fighting). 0 = bez zmian.
        _OffsetFactor("Depth offset factor", Float) = 0
        _OffsetUnits("Depth offset units", Float) = 0
        _SunDirection("Surface towards city sun", Vector) = (-.45,.78,-.42,0)
        _SunColor("City daylight colour", Color) = (1,.98,.94,1)
        _SunIntensity("City sun irradiance", Range(0,5)) = 2.4
        _SkyColor("City sky irradiance", Color) = (.60,.68,.78,1)
        _GroundColor("City ground irradiance", Color) = (.42,.40,.36,1)
        _AmbientIntensity("City ambient irradiance", Range(0,2)) = .65
        _ReflectionStrength("Broad sky reflection", Range(0,1)) = .4
        // 16.11 13:57 (właściciel: „linie węższe niż 25 cm — w teksturę, nie w geometrię”): oznakowanie poziome w nawierzchni.
        // Słowo _BRAX_ZNAKI, UV2 (TEXCOORD2): x — w poprzek linii biegnącej wzdłuż X świata (0..1 w pasie), y — wzdłuż Z.
        [Toggle(_BRAX_ZNAKI)] _Znaki("Road markings in texture (UV2)", Float) = 0
        // 9.12 (właściciel: „ma być widać upływ czasu”, Długa 76): mapa zabrudzeń fasady na UV2 (rynek_bdg/brud.py) — mnoży barwę
        // (zacieki pod parapetami, cokół, pas pod gzymsem); słowo _BRAX_BRUD tylko w materiałach z mapą, reszta bez zmian
        [Toggle(_BRAX_BRUD)] _Brud("Facade grime multiplier on UV2", Float) = 0
        _BrudTex("Grime multiplier (sRGB, white = clean)", 2D) = "white" {}
        _ZnakiTex("Line mask across the strip (linear, mipmapped, clamp)", 2D) = "black" {}
        _ZnakiKolor("Road paint colour", Color) = (.86,.86,.82,1)
        _ZnakiSzorstkosc("Road paint roughness", Range(0,1)) = .62
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]
        Offset [_OffsetFactor], [_OffsetUnits]
        Pass
        {
            Name "CITY_STATIC_PBR"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            // Lampy wnętrz: światła punktowe w trybie ForceVertex trafiają do 4 slotów
            // unity_4LightPos*; liczymy je tu PER PIKSEL (bez dodatkowych przebiegów ForwardAdd).
            #pragma multi_compile _ VERTEXLIGHT_ON
            // 9.11 (zasada 1 D, właściciel: „na średnim cieni nie ma”): cienie słońca W CZASIE RZECZYWISTYM — odbiór mapy cieni
            // światła kierunkowego sceny (zasięg i kaskady wg trybu grafiki, wygaszanie na końcu zasięgu), łączony z cieniem
            // zapisanym w wierzchołkach. Miasto R1 stosuje iloczyn jak BraxChampionsPBR. Bez lightmap.
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            // 16.11: oznakowanie poziome w teksturze (tylko materiały nawierzchni z liniami — wariant powstaje, gdy go używa materiał)
            #pragma shader_feature_local _ _BRAX_ZNAKI
            #pragma shader_feature_local _ _BRAX_BRUD
            #pragma shader_feature_local _ _BRAX_R1_TYNK _BRAX_R1_SZKLO _BRAX_R1_MODUL
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            // 18.11 (nurkowanie): kamera pod lustrem strefy kąpieli — światło w wodzie od kamery (globalne z BraxMiastoNurek; nad wodą nic)
            #include "Assets/Claude/Shaders/MiastoPodWoda.cginc"

            #ifdef _BRAX_R1_SZKLO
            #include "Assets/Claude/Shaders/BraxR1Szklo.cginc"
            sampler2D _R1Panorama;
            float _R1Obrot, _R1Bryly, _R1MaJPG;
            #endif
            sampler2D _MainTex, _BumpMap, _ARM, _OcclusionMap, _EmissionMap;
            float4 _MainTex_ST, _BumpMap_ST, _ARM_ST, _OcclusionMap_ST, _EmissionMap_ST;
            float4 _MainTex_Rotation, _BumpMap_Rotation, _ARM_Rotation;
            float4 _OcclusionMap_Rotation, _EmissionMap_Rotation;
            float _MainTex_texCoord, _BumpMap_texCoord, _ARM_texCoord;
            float _OcclusionMap_texCoord, _EmissionMap_texCoord;
            #ifdef _BRAX_R1_MODUL
            float4 _R1Modul;
            #endif
            #if defined(_BRAX_R1_TYNK) || defined(_BRAX_R1_MODUL)
            half4 _R1Parametr;
            #endif
            half4 _Color, _SunColor, _SkyColor, _GroundColor, _EmissionColor;
            float4 _SunDirection;
            half _BumpScale, _NormalEncoding, _Roughness, _Metallic, _UseARMForAO;
            half _OcclusionStrength, _Cutoff, _AlphaClip, _Transparent, _VertexTint;
            half _SunIntensity, _AmbientIntensity, _ReflectionStrength;
            // 9.11: perspektywa powietrzna (mgiełka z odległością) — globalne, ustawiane w grze (BraxGrafika); 0 = wyłączona.
            // To samo prawo i kolor co tło nieba i teren za miastem (MiastoTlo: 1 − e^(−d·gęstość)).
            half4 _BraxMgielkaKolor;
            float _BraxMgielkaGestosc;
            // 16.11 (zasada OBRAZ — minimum Osiedle): ekspozycja światła dziennego rejonu (słońce + otoczenie + odbicie nieba),
            // globalna, ustawiana w grze przez BraxObrazRejonu sceny; 0 / nieustawiona = 1 (bez zmian). Lampy wnętrz bez zmian.
            float _BraxEkspozycja;
            // 7.12 (właściciel: „światło, kontrasty… to wszystko z Miasta Mistrzów trzeba brać”): JEDNO ŚWIATŁO jak Miasto Mistrzów
            // (BraxChampionsSwiatlo / ChampionsPBR 5.12): x mnoży słońce tego shadera, y jego niebo i ziemię tak, żeby dawały dokładnie
            // słońce i otoczenie sceny, którymi świecą wszystkie inne shadery; 0 = nieustawione (jak dawniej, ×1)
            float4 _ChampionsSwiatlo;
            #ifdef _BRAX_BRUD
            sampler2D _BrudTex;
            #endif
            #ifdef _BRAX_ZNAKI
            // maska linii: środek pasa biały (udział = BraxZnakiPoziome.Wypelnienie), brzegi czarne; mipmapy uśredniają ją
            // w oddali do tylu farby, ile linia ma naprawdę — cienka linia nie migocze jak cienki wielokąt
            sampler2D _ZnakiTex;
            half4 _ZnakiKolor;
            half _ZnakiSzorstkosc;
            #endif

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float4 bake3 : TEXCOORD3;
                float4 bake7 : TEXCOORD7;
                #ifdef _BRAX_ZNAKI
                float2 znaki : TEXCOORD2;
                #endif
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 tangent : TEXCOORD3;
                half2 baked : TEXCOORD4;
                UNITY_SHADOW_COORDS(5)
                #ifdef _BRAX_ZNAKI
                float2 znaki : TEXCOORD6;
                #endif
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            float2 MapUV(float4 uv, float4 st, float2 rotation, float set)
            {
                float2 p = lerp(uv.xy, uv.zw, saturate(set));
                return float2(p.x * st.x + p.y * rotation.y,
                              p.x * rotation.x + p.y * st.y) + st.zw;
            }
            half3 WorkingColour(half3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return GammaToLinearSpace(c);
                #else
                return c;
                #endif
            }
            half Pow5(half v) { half s=v*v; return s*s*v; }
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                float3 worldTangent = mul((float3x3)unity_ObjectToWorld,v.tangent.xyz);
                worldTangent *= rsqrt(max(dot(worldTangent,worldTangent),1e-12));
                o.tangent = half4(worldTangent,
                                 v.tangent.w * unity_WorldTransformParams.w);
                o.uv = float4(v.uv, v.uv1);
                o.color = v.color;
                #ifdef _BRAX_ZNAKI
                o.znaki = v.znaki;
                #endif
                // No global/material bake toggle: unbaked instances can share a material.
                // A reserved marker distinguishes lighting from an existing model UV set.
                float has3 = step(abs(v.bake3.w - 2718.0), .1) * step(.99, v.bake3.z);
                float has7 = step(abs(v.bake7.w - 2718.0), .1) * step(.99, v.bake7.z);
                o.baked = lerp(half2(1,1), v.bake3.xy, has3);
                o.baked = lerp(o.baked, v.bake7.xy, has7);
                UNITY_TRANSFER_SHADOW(o, v.uv1);
                return o;
            }
            half4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                #ifdef _BRAX_R1_SZKLO
                // Tylko mieszana siatka BYD2 oznacza zamknięte bryły zerem w kanale A.
                if (_R1Bryly > .5 && i.color.a < .5 && facing < 0) clip(-1);
                float3 deltaV = _WorldSpaceCameraPos.xyz - i.worldPos;
                float odl = max(length(deltaV), .001);
                float3 V = deltaV / odl;
                float3 N = normalize((float3)i.normal);
                if (dot(N, V) < 0) N = -N;
                float3 R = reflect(-V, N);
                float rough = R1Szorstkosc(_Roughness, odl);
                half nv = saturate(dot(N, V));
                // Powłoka fasady MM i bezbarwne szkło z widocznym wnętrzem.
                half3 f0 = lerp(half3(.19, .21, .23), half3(.04, .04, .04), _Transparent);
                half3 F = f0 + (1.0h - f0) * Pow5(1.0h - nv);
                // Jeden poziom rozmycia dla odbicia, bliku i szorstkości w oddali.
                // Nie wymagaj panoramy źródłowej JPG, gdy aktywne jest niebo HDR.
                float mip = R1MipSzkla(R, rough);
                half3 niebo;
                if (_BraxR1Horyzont.x > .5) niebo = R1NieboHDR(R,mip);
                else if (_R1MaJPG > .5)
                {
                    float2 kier = dot(R.xz,R.xz) > 1e-12 ? R.xz : float2(1,0);
                    float lon = atan2(kier.y, kier.x) - _R1Obrot;
                    float2 uvPano = float2(frac(.5 - lon / (2.0 * UNITY_PI)), .5 + asin(clamp(R.y, -1.0, 1.0)) / UNITY_PI);
                    niebo = WorkingColour(tex2Dlod(_R1Panorama, float4(uvPano, 0, mip)).rgb);
                }
                else niebo = WorkingColour(_SkyColor.rgb) * _AmbientIntensity;
                half3 dol = WorkingColour(_GroundColor.rgb) * (_AmbientIntensity * 1.4h);
                half3 panorama = BraxDoba(lerp(niebo, dol, saturate(-R.y * 12.0)));
                half ao = lerp(.4h, 1.0h, saturate(i.baked.y));
                half ekspozycja = _BraxEkspozycja > 0 ? _BraxEkspozycja : 1;
                UNITY_LIGHT_ATTENUATION(cienSzkla, i, i.worldPos);
                half widocznosc = R1Widocznosc(i.baked.x, cienSzkla);
                // Premultiplied alpha. Odbicia nie mnożymy po raz drugi przez absorpcję szyby.
                half pochlanianie = saturate(_Color.a);
                half alpha = lerp(1.0h, 1.0h - (1.0h - pochlanianie) * (1.0h - F.g), _Transparent);
                half3 podklad = WorkingColour(_Color.rgb) * lerp(.24h, .035h * pochlanianie, _Transparent);
                // BraxDoba zawiera poziom doby, tak jak globalna ekspozycja.
                half3 colour = (panorama * F * (1.0h - .65h * saturate(rough)) + BraxDoba(podklad) * (1 - F)) * (ao * ekspozycja / max(BraxSwiatloPoziom(),.001h));
                colour += R1Blik(R, N, rough, widocznosc, F);
                #ifdef VERTEXLIGHT_ON
                // Światła punktowe wnętrza. Na szkle pozostaje niewielki odblask oprawy.
                [unroll]
                for (int li = 0; li < 4; li++)
                {
                    float3 lampPos = float3(unity_4LightPosX0[li], unity_4LightPosY0[li], unity_4LightPosZ0[li]);
                    float3 doLampy = lampPos - i.worldPos;
                    float d2 = max(dot(doLampy, doLampy), .0001);
                    float3 ld = doLampy * rsqrt(d2);
                    float k = d2 * unity_4LightAtten0[li];
                    float att = saturate(1.0 - k * k / 625.0) / (1.0 + k);
                    colour += WorkingColour(unity_LightColor[li].rgb) * F *
                              (16.0 * R1Lob(R, ld, max(rough, .14)) * att * saturate(dot(N, ld) * 8.0));
                }
                #endif
                if (_BraxMgielkaGestosc > 0)
                    colour = lerp(colour, WorkingColour(_BraxMgielkaKolor.rgb) * alpha, saturate(1.0 - exp(-odl * _BraxMgielkaGestosc)));
                half bezpiecznaAlfa = max(alpha, .001h);
                colour = BraxPodWoda(i.worldPos, colour / bezpiecznaAlfa, true);
                #ifdef UNITY_COLORSPACE_GAMMA
                colour = LinearToGammaSpace(max(colour, 0));
                #endif
                return half4(colour * bezpiecznaAlfa, alpha);
                #else
                float2 uvBase = MapUV(i.uv, _MainTex_ST, _MainTex_Rotation.xy, _MainTex_texCoord);
                half4 baseSample = tex2D(_MainTex, uvBase);
                half4 vertexTint = lerp(half4(1,1,1,1), i.color, _VertexTint);
                half alpha = baseSample.a * _Color.a * vertexTint.a;
                // OPAQUE deliberately ignores texture alpha; MASK keeps its true threshold.
                clip(lerp(1, alpha - _Cutoff, _AlphaClip));
                #if defined(_BRAX_R1_TYNK) || defined(_BRAX_R1_MODUL)
                // Zostawiamy skrajne wartości i strukturę skanu, bez obcinania jasnych partii.
                half3 tynk = WorkingColour(baseSample.rgb);
                half3 albedo = (tynk / (tynk + _R1Parametr.rgb * (1.0h - tynk))) * WorkingColour(_Color.rgb) * vertexTint.rgb;
                #else
                half3 albedo = WorkingColour(baseSample.rgb) * WorkingColour(_Color.rgb) * vertexTint.rgb;
                #endif
                #ifdef _BRAX_BRUD
                albedo *= WorkingColour(tex2D(_BrudTex, i.uv.zw).rgb);
                #endif
                half znak = 0;
                #ifdef _BRAX_ZNAKI
                // dwie próbki 1-wymiarowe (linia wzdłuż X i wzdłuż Z — skrzyżowanie = obie); poza pasem UV2 = 0 → czarny brzeg maski.
                // Farba przykrywa ziarno nawierzchni, ale jasność kruszywa lekko przebija (kilka %), a kurz i ślady kół
                // (kolor wierzchołków nawierzchni, np. jezdnie faweli) brudzą ją tak samo jak asfalt obok.
                znak = max(tex2D(_ZnakiTex, float2(i.znaki.x, .5)).r, tex2D(_ZnakiTex, float2(i.znaki.y, .5)).r) * _ZnakiKolor.a;
                half jasnosc = dot(WorkingColour(baseSample.rgb), half3(.2126, .7152, .0722));
                albedo = lerp(albedo, WorkingColour(_ZnakiKolor.rgb) * vertexTint.rgb * (.95 + .5 * saturate(jasnosc)), znak);
                #endif
                float2 uvNormal = MapUV(i.uv, _BumpMap_ST, _BumpMap_Rotation.xy, _BumpMap_texCoord);
                half4 packed = tex2D(_BumpMap, uvNormal);
                half3 normalTS = lerp(packed.xyz * 2 - 1, UnpackNormal(packed), _NormalEncoding);
                normalTS.xy *= _BumpScale * (1 - .6 * znak);   // farba wypełnia drobne pory nawierzchni
                #ifdef _BRAX_R1_MODUL
                // Powierzchnia szczeliny w obrębie piksela. Gdy cały moduł mieści się
                // w pikselu, przejdź do średniej bez rysowania ciemnej siatki w oddali.
                float2 modul = max(_R1Modul.xy, .01);
                float2 odOsi = (frac(i.uv.xy / modul + .5) - .5) * modul;
                float2 piksel = max(fwidth(i.uv.xy), .0001);
                float2 pol = piksel * .5;
                float2 czesc = max(0.0, min(odOsi + pol, _R1Modul.z) - max(odOsi - pol, -_R1Modul.z)) / piksel;
                float2 blisko = 1.0 - smoothstep(.2, .75, piksel / modul);
                czesc = lerp(2.0 * _R1Modul.z / modul, czesc, blisko);
                float szczelina = saturate(czesc.x + czesc.y - czesc.x * czesc.y);
                albedo *= 1.0 - szczelina * _R1Modul.w;
                float2 skos = saturate(1.0 - abs(abs(odOsi) - _R1Modul.z) / max(.002, piksel));
                normalTS.xy -= sign(odOsi) * skos * min(1.0, .003 / piksel) * blisko * .24;
                #endif
                normalTS = normalize(normalTS);
                half3 n = normalize(i.normal);
                half3 t = i.tangent.xyz;
                half3 b;
                // Supplied tangents describe UV0 before its material transform.
                // Rotated/mirrored UVs, UV1 or absent tangents need the transformed
                // cotangent frame; no source mesh or UV is rewritten.
                bool plainNormalUV = dot(_BumpMap_Rotation.xy,_BumpMap_Rotation.xy) < 1e-12
                                     && _BumpMap_ST.x > 0 && _BumpMap_ST.y > 0;
                float3 prostopadla = (float3)t - (float3)n * dot((float3)n,(float3)t);
                if (dot(prostopadla,prostopadla) > .00001 && abs(i.tangent.w) > .1 && _BumpMap_texCoord < .5 && plainNormalUV)
                {
                    t = (half3)normalize(prostopadla);
                    b = cross(n,t) * i.tangent.w;
                }
                else
                {
                    // Na GPU telefonu 1e-4 do kwadratu w half może już być zerem.
                    // Jak w ChampionsPBR, najpierw przeskaluj ramę w float.
                    float3 nF = normalize((float3)n);
                    float3 dx = ddx(i.worldPos), dy = ddy(i.worldPos);
                    float2 ux = ddx(uvNormal), uy = ddy(uvNormal);
                    float3 dyPerp = cross(dy,nF), dxPerp = cross(nF,dx);
                    float3 tF = dyPerp * ux.x + dxPerp * uy.x;
                    float3 bF = dyPerp * ux.y + dxPerp * uy.y;
                    float3 aT = abs(tF), aB = abs(bF);
                    float largest = max(max(max(aT.x,aT.y),max(aT.z,aB.x)),max(aB.y,aB.z));
                    float inv = largest > 0.0 ? 1.0 / largest : 0.0;
                    tF *= inv; bF *= inv;                                   // largest component 1 (or all 0)
                    float frameScale = rsqrt(max(max(dot(tF,tF),dot(bF,bF)), 1.0));
                    t = (half3)(tF * frameScale); b = (half3)(bF * frameScale);
                }
                // Flip the complete perturbed normal on a two-sided back face.
                // Flipping only N beforehand would leave tangent-space X unflipped.
                n = normalize(t * normalTS.x + b * normalTS.y + n * normalTS.z)
                    * (facing >= 0 ? 1 : -1);
                half3 arm = tex2D(_ARM, MapUV(i.uv,_ARM_ST,_ARM_Rotation.xy,_ARM_texCoord)).rgb;
                // glTF metallic-roughness channels: G roughness, B metallic.
                half roughness = clamp(arm.g * _Roughness, .085, 1);
                #ifdef _BRAX_ZNAKI
                roughness = lerp(roughness, _ZnakiSzorstkosc, znak);
                #endif
                half metallic = saturate(arm.b * _Metallic);
                half aoMap = tex2D(_OcclusionMap, MapUV(i.uv,_OcclusionMap_ST,
                                      _OcclusionMap_Rotation.xy,_OcclusionMap_texCoord)).r;
                half textureAO = lerp(1, lerp(aoMap,arm.r,_UseARMForAO), _OcclusionStrength);
                half ambientAO = lerp(.4,1,saturate(i.baked.y)) * textureAO;
                float3 view = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                half3 light = normalize(_SunDirection.xyz);
                half3 h = normalize(view + light);
                half nl = saturate(dot(n,light)), nv = max(saturate(dot(n,view)), .001);
                half nh = saturate(dot(n,h)), vh = saturate(dot(view,h));
                half3 f0 = lerp(half3(.04,.04,.04), albedo, metallic);
                half3 fresnel = f0 + (1-f0) * Pow5(1-vh);
                float a = roughness*roughness, a2 = a*a;
                float denom = nh*nh*(a2-1)+1;
                float distribution = a2 / max(UNITY_PI*denom*denom, 1e-6);
                half k = (roughness+1)*(roughness+1)*.125;
                float geometry = (nv/(nv*(1-k)+k)) * (nl/(nl*(1-k)+k));
                half3 specular = fresnel * (distribution*geometry/max(4*nv*nl,.001));
                half3 diffuse = (1-fresnel)*(1-metallic)*albedo/UNITY_PI;
                UNITY_LIGHT_ATTENUATION(cienSlonca, i, i.worldPos);
                half2 swiatlo = _ChampionsSwiatlo.x > 0 ? (half2)_ChampionsSwiatlo.xy : half2(1,1);
                // Tylko główna scena R1 ustawia w = 1 poza siłownią. Pozostałe
                // rejony i materiały sali zachowują dotychczasową regułę cieniowania.
                half przepuszczanie = _ChampionsSwiatlo.w > .5h
                    ? saturate(i.baked.x) * saturate(cienSlonca)
                    : min(saturate(i.baked.x), cienSlonca);
                half3 direct = (diffuse+specular) * WorkingColour(_SunColor.rgb)
                             * (_SunIntensity * swiatlo.x * nl * przepuszczanie);
                half3 sky = WorkingColour(_SkyColor.rgb) * swiatlo.y, ground = WorkingColour(_GroundColor.rgb) * swiatlo.y;
                half3 ambient = lerp(ground,sky,n.y*.5+.5) * _AmbientIntensity;
                // R1: odbicie nieba rozjaśnia przede wszystkim zacienione ściany.
                // Składowa z jest zerowa w sali siłowni i poza R1. AO działa nadal.
                half cienR1 = 1.0h - saturate(nl * przepuszczanie);
                ambient += sky * (_AmbientIntensity * _ChampionsSwiatlo.z * cienR1 * (1.0h - .65h * abs(n.y)));
                half ekspozycja = _BraxEkspozycja > 0 ? _BraxEkspozycja : 1;
                half3 colour = (direct + albedo*(1-metallic)*ambient*ambientAO) * ekspozycja;
                #ifdef VERTEXLIGHT_ON
                // Lampy wnętrz (hol, klub, pawilon, metro): do 4 świateł punktowych na obiekt,
                // ten sam BRDF co słońce, tłumienie Unity (atten0 = 25/zasięg²) z miękkim końcem.
                [unroll]
                for (int li = 0; li < 4; li++)
                {
                    float3 lampPos = float3(unity_4LightPosX0[li], unity_4LightPosY0[li], unity_4LightPosZ0[li]);
                    float3 toLamp = lampPos - i.worldPos;
                    float d2 = max(dot(toLamp, toLamp), 1e-4);
                    float3 ld = toLamp * rsqrt(d2);
                    float r2 = d2 * unity_4LightAtten0[li] / 25.0;
                    float att = saturate(1.0 - r2 * r2) / (1.0 + d2 * unity_4LightAtten0[li]);
                    half nlL = saturate(dot(n, ld));
                    half3 hL = normalize(view + ld);
                    half nhL = saturate(dot(n, hL)), vhL = saturate(dot(view, hL));
                    half3 fL = f0 + (1-f0) * Pow5(1-vhL);
                    float denomL = nhL*nhL*(a2-1)+1;
                    float distL = a2 / max(UNITY_PI*denomL*denomL, 1e-6);
                    float geomL = (nv/(nv*(1-k)+k)) * (nlL/(nlL*(1-k)+k));
                    half3 specL = fL * (distL*geomL/max(4*nv*nlL,.001));
                    half3 diffL = (1-fL)*(1-metallic)*albedo/UNITY_PI;
                    colour += (diffL+specL) * WorkingColour(unity_LightColor[li].rgb) * (UNITY_PI*att*nlL) * textureAO;
                }
                #endif
                // Broad, roughness-filtered sky/ground reflection; no camera render,
                // screen-space reflection, real-time probe, or extra light is involved.
                half3 reflected = reflect(-view,n);
                half3 environment = lerp(ground,sky,reflected.y*.5+.5);
                half3 viewFresnel = f0 + (1-f0)*Pow5(1-nv);
                colour += environment*viewFresnel*(1-.65*roughness)*_ReflectionStrength*ambientAO*ekspozycja;
                if (dot(_EmissionColor.rgb,_EmissionColor.rgb) > 0)
                    colour += WorkingColour(tex2D(_EmissionMap, MapUV(i.uv,_EmissionMap_ST,
                                      _EmissionMap_Rotation.xy,_EmissionMap_texCoord)).rgb)
                              * WorkingColour(_EmissionColor.rgb);
                if (_BraxMgielkaGestosc > 0)
                {
                    float odl = distance(_WorldSpaceCameraPos.xyz, i.worldPos);
                    colour = lerp(colour, WorkingColour(_BraxMgielkaKolor.rgb), saturate(1.0 - exp(-odl * _BraxMgielkaGestosc)));
                }
                colour = BraxPodWoda(i.worldPos, colour, true);
                #ifdef UNITY_COLORSPACE_GAMMA
                colour = LinearToGammaSpace(max(colour,0));
                #endif
                return half4(colour, lerp(1,alpha,_Transparent));
                #endif
            }
            ENDCG
        }
        // 9.11 (zasada 1 D): miasto RZUCA cienie słońca (dotąd brak przebiegu ShadowCaster — budynki, drzewa z kodu i meble
        // nie rzucały cieni w czasie rzeczywistym). Maska alfa jak w przebiegu głównym; szkło/przezroczyste nie rzuca.
        Pass
        {
            Name "SHADOWCASTER"
            Tags { "LightMode"="ShadowCaster" }
            Cull [_Cull]
            ZWrite On
            Blend Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertCien
            #pragma fragment fragCien
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST, _MainTex_Rotation;
            float _MainTex_texCoord;
            half4 _Color;
            half _Cutoff, _AlphaClip, _Transparent;
            struct appdataCien
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2fCien
            {
                V2F_SHADOW_CASTER;
                float2 uv : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            v2fCien vertCien(appdataCien v)
            {
                v2fCien o;
                UNITY_INITIALIZE_OUTPUT(v2fCien, o);
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                float2 p = lerp(v.uv, v.uv1, saturate(_MainTex_texCoord));
                o.uv = float2(p.x * _MainTex_ST.x + p.y * _MainTex_Rotation.y, p.x * _MainTex_Rotation.x + p.y * _MainTex_ST.y) + _MainTex_ST.zw;
                return o;
            }
            float4 fragCien(v2fCien i) : SV_Target
            {
                clip(0.5 - _Transparent);
                if (_AlphaClip > 0.5) clip(tex2D(_MainTex, i.uv).a * _Color.a - _Cutoff);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
