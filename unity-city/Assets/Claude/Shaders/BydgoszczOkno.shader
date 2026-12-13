// BRAXHORN MIASTO R1 — okna osiedla bydgoskiego (23.11): „pokój za szybą” jak Braxhorn/UliceOkno, ale pokój liczony z UV2
// (siatka z generatora unity-tools/claude/osiedle_bdg: część całkowita UV2.x = numer pokoju, ułamek = położenie w pokoju,
// UV2.y = kondygnacja + położenie w pionie) — każde okno ma swój pokój, bez ściany działowej w szybie przy dowolnym rozstawie.
// Część okien ma firanki, zasłony boczne lub żaluzje.
// Jeden przebieg łączy pokój z odbiciem panoramy R1. Ramy i parapety zachowują swoje materiały.
Shader "Braxhorn/BydgoszczOkno"
{
    Properties
    {
        _Rooms ("Atlas tylnych ścian (4 x 2)", 2D) = "white" {}
        [NoScaleOffset] _NieboTex ("Panorama R1", 2D) = "grey" {}
        [HideInInspector] _MaPanorame ("Dostępna panorama", Float) = 0
        [HideInInspector] _NieboObrot ("Obrót panoramy", Float) = -1.5707963
        [HideInInspector] _Ulica ("Siatka w metrach zamiast UV2", Float) = 0
        [HideInInspector] _Floor0 ("Poziom pierwszej kondygnacji", Float) = 0
        [HideInInspector] _OffsetU ("Początek modułu", Float) = 0
        [HideInInspector] _Variant ("Pierwsza komórka atlasu", Float) = 0
        _Variants ("Liczba wariantów mieszkań", Float) = 5
        _Meble ("Meble na tylnej ścianie (0 = klatka schodowa)", Range(0,1)) = 1
        _CellW ("Szerokość pokoju (m)", Float) = 2.6
        _CellH ("Wysokość kondygnacji (m)", Float) = 2.7
        _Depth ("Głębokość pokoju (m)", Float) = 3.6
        _RoomLight ("Jasność wnętrza", Range(0,1)) = .42
        _Tint ("Odcień szyby", Color) = (.86,.92,.95,1)
        _Gloss ("Gładkość szyby", Range(0,1)) = .95
        _Curtains ("Udział zasłon bocznych", Range(0,1)) = .55
        _Firanki ("Udział firanek na całej szybie", Range(0,1)) = .68
        _Odbicie ("Siła odbicia", Range(0,1)) = 1
        _F0 ("Odbicie szkła na wprost", Range(0,1)) = .04
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "BraxR1Szklo.cginc"
            #include "MiastoTlo.cginc"
            #include "BraxSwiatlo.cginc"

            sampler2D _Rooms;
            float4 _Rooms_TexelSize;
            float _Ulica, _Floor0, _OffsetU, _Variant;
            float _Variants, _Meble, _CellW, _CellH, _Depth, _RoomLight, _Gloss;
            float _Curtains, _Firanki, _Odbicie, _F0, _MaPanorame;
            half4 _Tint;

            struct OknoVertex
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 roomUV : TEXCOORD1;
                float4 bake3 : TEXCOORD3;
                float4 bake7 : TEXCOORD7;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct OknoVaryings
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float2 roomUV : TEXCOORD2;
                UNITY_SHADOW_COORDS(3)
                half2 baked : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            OknoVaryings vert(OknoVertex v)
            {
                OknoVaryings o;
                UNITY_INITIALIZE_OUTPUT(OknoVaryings, o);
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.roomUV = v.roomUV;
                o.baked = R1CienWierzcholka(v.bake3, v.bake7);
                UNITY_TRANSFER_SHADOW(o, v.roomUV);
                return o;
            }

            float Hash(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); }

            half3 OdbicieR1(float3 R, float rough)
            {
                if (_BraxR1Horyzont.x > .5)
                    return BraxDoba(R1BarwaHDR(R1NieboHDR(R, R1MipSzkla(R, rough))));
                if (_MaPanorame < .5)
                    return lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, R.y * .5 + .5);

                // Układ sferyczny i kąt piksela z MiastoNiebo. Jawny gradient nie rozmywa szwu 360°.
                if (dot(R.xz, R.xz) < 1e-12) R.x = 1e-6;
                float2 uv = MT_NieboUV(R, _NieboObrot);
                float kat = MT_KatPiksela() * (1 + 8 * rough);
                float cosLat = max(length(R.xz), .03);
                return BraxDoba(tex2Dgrad(_NieboTex, uv, float2(kat / (MT_2PI * cosLat), 0), float2(0, kat / MT_PI)).rgb);
            }

            half4 frag(OknoVaryings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                float3 N = normalize(IN.worldNormal);
                float3 T = abs(N.y) < .999 ? normalize(cross(N, float3(0, 1, 0))) : float3(1, 0, 0);
                float3 V = normalize(IN.worldPos - _WorldSpaceCameraPos);
                float2 u = IN.roomUV;
                float3 os = N;
                if (_Ulica > .5)
                {
                    // Moduły UliceOkno mają przeciwny zwrot osi wzdłuż fasady.
                    // Tylko wnętrze używa tej osi. Szkło zachowuje normalną siatki.
                    os = abs(N.x) > abs(N.z) ? float3(sign(N.x), 0, 0) : float3(0, 0, sign(N.z));
                    T = float3(os.z, 0, -os.x);
                    u = float2((dot(IN.worldPos, T) - _OffsetU) / _CellW, (IN.worldPos.y - _Floor0) / _CellH);
                }
                float2 rozmiarPiksela = fwidth(u);
                float2 c = floor(u);
                float3 p = float3(frac(u), 0);
                float3 rd = float3(dot(V, T) / _CellW, V.y / _CellH, max(dot(V, -os) / _Depth, 1e-3));
                float tx = rd.x > 0 ? (1 - p.x) / rd.x : -p.x / min(rd.x, -1e-5);
                float ty = rd.y > 0 ? (1 - p.y) / rd.y : -p.y / min(rd.y, -1e-5);
                float tz = 1 / rd.z;
                float t = min(min(tx, ty), tz);
                float3 h = saturate(p + rd * t);
                float id = Hash(float3(c, _Ulica > .5 ? floor(dot(IN.worldPos, os) * 2) : 7));
                float3 wallC = lerp(float3(.87, .84, .79), float3(.80, .84, .87), frac(id * 7.31));
                wallC = lerp(wallC, float3(.89, .83, .74), step(.72, frac(id * 13.7)));
                float odleglosc = distance(IN.worldPos, _WorldSpaceCameraPos);
                float3 col;
                if (t == tz)
                {
                    float k = clamp(_Variant + floor(id * _Variants * .9999), 0, 7);
                    float2 tile = float2(fmod(k, 4), floor(k / 4));
                    // fetch_osiedle.py tworzy 4 × 2 pokoje po 512 px. Przelicz
                    // dawny LOD 0..6 na szerokość filtra w oryginalnych pikselach.
                    // GPU dobiera mip od faktycznie załadowanej rozdzielczości.
                    float2 cell = float2(.25, .5);
                    float szer = clamp(odleglosc * .3, 1.0, 64.0);
                    float2 px = cell / 512.0;
                    float2 krok = szer * px;
                    // Dolny próg to pół teksela po redukcji 1 + 2 poziomy.
                    // Płynna osłona obejmuje także grubszy mip trójliniowy.
                    float2 margines = max(clamp(szer, 4.0, 32.0) * px, .5 * _Rooms_TexelSize.xy);
                    float2 edge = min(cell * .5, margines);
                    float2 uv = float2(tile.x, 1 - tile.y) * cell + clamp(h.xy * cell, edge, cell - edge);
                    float4 a;
                    UNITY_BRANCH
                    if (szer <= 1.0) a = tex2Dlod(_Rooms, float4(uv, 0, 0));
                    else a = tex2Dgrad(_Rooms, uv, float2(krok.x,0), float2(0,krok.y));
                    col = lerp(wallC, a.rgb, a.a * _Meble) * .93;
                }
                else if (t == tx) col = wallC * .8;
                else if (rd.y < 0)
                {
                    float row = floor(h.z * 3); float pk = h.x * 6 + row * .37;
                    float3 wood = lerp(float3(.52, .38, .26), float3(.64, .49, .33), Hash(float3(floor(pk), row, c.x + c.y * 17)));
                    col = wood * (frac(pk) < .04 ? .72 : 1);
                }
                else
                {
                    col = float3(.93, .93, .92);
                    col = lerp(col, float3(.74, .73, .71), step(length(float2(h.x - .5, (h.z - .5) * 1.2)), .07));
                }
                col *= lerp(1, .55, h.z);
                float cur = step(id, _Curtains) * lerp(.08, .22, frac(id * 3.7));
                // Kiedy odstęp w tkaninie lub żaluzji jest mniejszy od dwóch pikseli,
                // filtruj do średniej jasności zamiast wyświetlać ruchome prążki.
                float tkanina = 1.0 - smoothstep(.2, .5, rozmiarPiksela.x * 22.3);
                float zaluzje = 1.0 - smoothstep(.2, .5, rozmiarPiksela.y * 40.0);
                float3 fabric = lerp(float3(.93, .91, .86), float3(.72, .68, .62), frac(id * 5.1)) * (.9 + .1 * tkanina * sin(p.x * 140));
                col = lerp(col, fabric, step(.001, cur) * saturate(step(p.x, cur) + step(1 - cur, p.x)));
                float fir = step(.001, _Firanki) * step(frac(id * 41.7), _Firanki); float fal = .86 + .14 * tkanina * sin(p.x * _CellW * 38 + id * 9);
                col = lerp(col, float3(.84, .83, .81) * fal, fir * .5);      // 9.12: firanka półprzezroczysta (widać pokój za nią)
                float blind = step(frac(id * 17.3), .3) * .35; float slat = lerp(.925, .85 + .15 * step(.5, frac(p.y * 40)), zaluzje);
                col = lerp(col, float3(.86, .86, .83) * slat, step(1 - blind, p.y) * step(.001, blind));
                // Fresnel Schlicka jak w materiale dielektrycznym Miasta Mistrzów.
                // Odbicie i obraz wnętrza dzielą energię, bez drugiego połysku z Unity Standard.
                float inv = 1 - saturate(dot(-V, N));
                float inv2 = inv * inv;
                float fres = saturate((_F0 + (1 - _F0) * inv2 * inv2 * inv) * _Odbicie);
                float3 R = reflect(V, N);
                UNITY_LIGHT_ATTENUATION(cienOkna, IN, IN.worldPos);
                half widocznosc = R1Widocznosc(IN.baked.x, cienOkna);
                half ao = lerp(.4h, 1.0h, IN.baked.y);
                half slonce = saturate(dot(N, R1DoSlonca())) * widocznosc;
                float rough = R1Szorstkosc(1.0 - _Gloss, odleglosc);
                half3 env = R1OtoczenieSzkla(OdbicieR1(R, rough), R, rough, ao);
                half3 pokoj = col * _RoomLight * _Tint.rgb;
                half3 dzien = BraxDoba(pokoj) * (.48h * ao + .52h * slonce);
                half lampa = _Ulica * step(.7, frac(id * 29.3));
                pokoj = dzien + pokoj * half3(.72, .53, .33) * lampa;
                half3 blik = R1Blik(R, N, rough, widocznosc, half3(fres, fres, fres));
                return half4(lerp(pokoj, env, fres) + blik, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
